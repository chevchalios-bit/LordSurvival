"""Vorabpruefung einer Block-Lieferung vor dem Spieltest (Thread "Block-Bau schneller machen", 16.12.; Master v19 Kap. 04d, S21).
Prueft ohne Blender/Godot in Sekunden (rekursiv alle *.glb eines Ordners):
- Zustaende je Grundform (heil/verwittert/beschaedigt/zerstoert), Lagen _mitte/_vorn/_hinten vollstaendig
- Namensregel Raster (BB1 16.12.): (a) Tiefe der Ruhelage <= 1 Zelle (Tueren, Zaeune, Gaskaefig, Zapfsaeule, Regal ...): Name = B x H;
  (b) Tiefe > 1 Zelle: Name = B x T (Grundflaeche, Hoehe frei);
  (c) liegend (Bodenluken, Schachtdeckel, Gullys): Name = B x T
- Ueberstand in Ruhelage (zu), auch zerstoert: Fehler > 0,05 m, Hinweis 0,02-0,05 m (erlaubt nur fuer Sohlbank, Tropfkante, Griffe, Beschlaege)
- Knotenvertrag: blatt -> blatt-col + Clips open/close + extras schwenkraum_m (Hinweis); zerstoert ohne Clips
- PBR je texturiertem Slot: Albedo + Normal + ORM (Lord 15.12. 22:10); Textur ohne UV; NaN
- Teilnetz ohne UVs; Texeldichte je Teilnetz (Hinweis unter DICHTE_MIN); optional gltf-transform validate (npx, je Grundform 1 Datei, bis N)
- Bestehende IDs (vorab_ausnahmen.json, Index 3ecd4e47): Raster aus masse_m statt Name; Ueberstand/Tiefe/PBR gelten trotzdem
Aufruf: python vorab_pruefung.py <glb-ordner> [--json befunde.json] [--ausnahmen datei.json] [--validate N]     Rueckgabe 1 bei Fehlern (Hinweise zaehlen nicht)."""
import sys, os, re, json, struct, glob, math, collections
import numpy as np
import io, subprocess
from PIL import Image
ZU = ("verwittert", "beschaedigt", "zerstoert"); LAGEN = ("mitte", "vorn", "hinten")
TOL, TOL_BESCHLAG = 0.02, 0.05
DICHTE_MIN = 200            # Richtwert Werkzeug-Recherche 16.12.: ~407 Texel/m bei 1024 px; darunter wirkt es aus 1-2 m matschig
FLACH = ("fenster", "tuer", "tor_", "rolltor", "hoftor", "fluegeltor", "bunker", "zaun", "gelaender", "schranke", "schild", "wandset", "gitter", "bruestung", "paneel")
LIEGEND = ("schachtdeckel", "gully", "luke")


def art(nm, tiefe):
    """BB1 16.12. 18:42: allein die Tiefe der Ruhelage zaehlt. Liegend -> c (B x T); Tiefe <= 1 Zelle -> a (B x H); sonst b (B x T, Hoehe frei)."""
    if any(w in nm for w in LIEGEND): return "c"
    return "a" if tiefe <= 1 + TOL_BESCHLAG else "b"


def lade(f):
    b = open(f, "rb").read(); n = struct.unpack("<I", b[12:16])[0]; g = json.loads(b[20:20 + n]); return g, b[20 + n + 8:]


def acc(g, bn, i):
    a = g["accessors"][i]; v = g["bufferViews"][a["bufferView"]]
    ct = {5126: np.float32, 5125: np.uint32, 5123: np.uint16}[a["componentType"]]; k = {"SCALAR": 1, "VEC2": 2, "VEC3": 3, "VEC4": 4}[a["type"]]
    return np.frombuffer(bn, ct, a["count"] * k, v.get("byteOffset", 0) + a.get("byteOffset", 0)).reshape(-1, k)


def qm(q):
    x, y, z, w = q
    return np.array([[1 - 2 * (y * y + z * z), 2 * (x * y - z * w), 2 * (x * z + y * w)], [2 * (x * y + z * w), 1 - 2 * (x * x + z * z), 2 * (y * z - x * w)],
                     [2 * (x * z - y * w), 2 * (y * z + x * w), 1 - 2 * (x * x + y * y)]])


def punkte(g, bn):
    """Sichtbare Netze in Weltlage (Ruhelage = Knotenlage im GLB), ohne -col-Huellen."""
    par = {c: i for i, n in enumerate(g["nodes"]) for c in n.get("children", [])}
    def M(i):
        n = g["nodes"][i]; m = np.eye(4); m[:3, :3] = qm(n.get("rotation", [0, 0, 0, 1])) @ np.diag(n.get("scale", [1, 1, 1])); m[:3, 3] = n.get("translation", [0, 0, 0])
        return M(par[i]) @ m if i in par else m
    pts = []
    for i, n in enumerate(g["nodes"]):
        if "mesh" not in n or "-col" in n.get("name", ""): continue
        m = M(i)
        for pr in g["meshes"][n["mesh"]]["primitives"]:
            P = acc(g, bn, pr["attributes"]["POSITION"]).astype(float); pts.append(P @ m[:3, :3].T + m[:3, 3])
    return np.vstack(pts) if pts else np.zeros((1, 3))


def raster(nm):
    m = re.search(r"_(\d+)x(\d+)(?:_|$)", nm); return (int(m.group(1)), int(m.group(2))) if m else None


def zellen(x): return max(1, math.ceil(x - TOL_BESCHLAG))      # Ueberstand bis 0,05 m meldet die Ueberstandspruefung, nicht die Namenspruefung


def extras(g):
    for n in g["nodes"][:1]:
        if n.get("extras"): return n["extras"]
    return g.get("scenes", [{}])[0].get("extras", {}) or {}


def lade_ausnahmen(pfad=None):
    """Bestehende IDs (BB1 16.12.: alles, was bis 18:40 in neue_bloecke.json stand) -> Raster aus masse_m statt aus dem Namen."""
    pfad = pfad or os.path.join(os.path.dirname(os.path.abspath(__file__)), "vorab_ausnahmen.json")
    if not os.path.exists(pfad): return {}
    d = json.load(open(pfad)); return d.get("ids", d.get("teile", d))


_texw = {}


def tex_breite(g, bn, f, mt):
    """Breite der Albedo-Textur in Pixeln (eingebettet oder per uri), sonst None."""
    try:
        ti = mt["pbrMetallicRoughness"]["baseColorTexture"]["index"]; im = g["images"][g["textures"][ti]["source"]]
        if "uri" in im:
            p = os.path.normpath(os.path.join(os.path.dirname(f), im["uri"]))
            if p not in _texw: _texw[p] = Image.open(p).size[0] if os.path.exists(p) else None
            return _texw[p]
        v = g["bufferViews"][im["bufferView"]]; o = v.get("byteOffset", 0)
        return Image.open(io.BytesIO(bn[o:o + v["byteLength"]])).size[0]
    except Exception:
        return None


def texel_dichte(P, T, I, w):
    """Texel je Meter = sqrt(UV-Flaeche / 3D-Flaeche) * Texturbreite (wie Pruefstueck uv_texeldichte_pruefung.py)."""
    t = I.reshape(-1, 3); a3 = 0.5 * np.linalg.norm(np.cross(P[t[:, 1]] - P[t[:, 0]], P[t[:, 2]] - P[t[:, 0]]), axis=1).sum()
    u = T[t]; a2 = 0.5 * np.abs((u[:, 1, 0] - u[:, 0, 0]) * (u[:, 2, 1] - u[:, 0, 1]) - (u[:, 2, 0] - u[:, 0, 0]) * (u[:, 1, 1] - u[:, 0, 1])).sum()
    return math.sqrt(a2 / a3) * w if a2 > 0 and a3 > 1e-6 else 0.0


def gltf_validate(f):
    """gltf-transform validate (npm, MIT): nur Schwere 0 (Fehler) zaehlt; fehlende externe Texturen ausserhalb des Repos werden ignoriert."""
    try:
        r = subprocess.run(["npx", "-y", "@gltf-transform/cli", "validate", f, "--format", "csv"], capture_output=True, text=True, timeout=120)
    except Exception as e:
        return ["validate nicht ausfuehrbar: %s" % e]
    return [z.split(",")[0] + ": " + z.split(",")[1] for z in r.stdout.splitlines() if z.count(",") >= 3 and z.rsplit(",", 2)[-2] == "0" and not z.startswith("IO_ERROR")]


def pruefe(ordner, ausnahmen=None, validate=0):
    ausnahmen = lade_ausnahmen() if ausnahmen is None else ausnahmen
    fehler = collections.defaultdict(list); hinweise = collections.defaultdict(list); fam = collections.defaultdict(set); n = 0; validiert = set()
    for f in sorted(glob.glob(os.path.join(ordner, "**", "*.glb"), recursive=True)):
        nm = os.path.basename(f)[:-4]; n += 1
        try: g, bn = lade(f)
        except Exception: fehler["GLB nicht lesbar"].append(nm); continue
        z = next((s for s in ZU if nm.endswith("_" + s)), "heil"); basis = nm[:-len(z) - 1] if z != "heil" else nm
        lage = next((l for l in LAGEN if basis.endswith("_" + l)), None); fam[basis[:-len(lage) - 1] if lage else basis].add((lage, z))
        P = punkte(g, bn); ext = P.max(0) - P.min(0); a = art(nm, ext[2]); r = raster(nm)
        if not np.isfinite(P).all(): fehler["NaN in Geometrie"].append(nm)
        alt = nm in ausnahmen and ausnahmen[nm]
        if alt:     # bestehende ID: Raster aus masse_m (aufgerundet), Namensregel gilt nicht
            mm = ausnahmen[nm]; r = (zellen(mm[0]), zellen(mm[1])) if a == "a" else (zellen(mm[0]), zellen(mm[2]))
        if r and not alt:
            soll = (zellen(ext[0]), zellen(ext[1])) if a == "a" else (zellen(ext[0]), zellen(ext[2]))
            if soll != r: fehler["Name-Raster passt nicht (Regel %s)" % a].append("%s: Name %dx%d, Modell %dx%d" % (nm, r[0], r[1], soll[0], soll[1]))
            if any(w in nm for w in FLACH) and ext[2] > 1 + TOL_BESCHLAG: fehler["flaches Element tiefer als 1 Zelle"].append(nm)
            gx, gy = (r[0], r[1]) if a == "a" else (r[0], None); gz = 1 if a == "a" else (r[1] if a in "bc" else 1)
            ueber = max(ext[0] - gx, ext[2] - gz, (ext[1] - gy) if gy else 0.0)
            if ueber > TOL_BESCHLAG: fehler["Ueberstand > 0,05 m"].append("%s: %.3f m" % (nm, ueber))
            elif ueber > TOL: hinweise["Ueberstand 0,02-0,05 m (nur Sohlbank/Tropfkante/Griff/Beschlag erlaubt)"].append("%s: %.3f m" % (nm, ueber))
        names = [x.get("name", "") for x in g["nodes"]]; anims = [x.get("name") for x in g.get("animations", [])]
        if z == "zerstoert" and anims: fehler["zerstoert hat Clips (soll statisch)"].append(nm)
        if "blatt" in names and z != "zerstoert":
            if not {"open", "close"} <= set(anims): fehler["animiert ohne open/close"].append(nm)
            if "blatt-col" not in names: fehler["blatt ohne blatt-col"].append(nm)
            if "schwenkraum_m" not in extras(g): hinweise["animiert ohne extras.schwenkraum_m"].append(nm)
        for mt in g.get("materials", []):
            pb = mt.get("pbrMetallicRoughness", {})
            if "baseColorTexture" in pb and ("normalTexture" not in mt or "metallicRoughnessTexture" not in pb):
                fehler["PBR unvollstaendig (Normal/ORM fehlt)"].append("%s: %s" % (nm, mt.get("name"))); break
        for me in g["meshes"]:
            if "-col" in me.get("name", ""): continue
            for pr in me["primitives"]:
                if "material" not in pr: continue
                mt = g["materials"][pr["material"]]
                if "TEXCOORD_0" not in pr["attributes"]: fehler["Teilnetz ohne UVs"].append("%s: %s" % (nm, me.get("name"))); continue
                w = tex_breite(g, bn, f, mt)
                if w and "indices" in pr:
                    d = texel_dichte(acc(g, bn, pr["attributes"]["POSITION"]).astype(float), acc(g, bn, pr["attributes"]["TEXCOORD_0"]).astype(float), acc(g, bn, pr["indices"]).reshape(-1), w)
                    if 0 < d < DICHTE_MIN and w >= 256: hinweise["Texeldichte unter %d Texel/m (unscharf)" % DICHTE_MIN].append("%s: %s %.0f" % (nm, mt.get("name"), d))
        if validate and len(validiert) < validate and basis not in validiert:
            validiert.add(basis)
            for e in gltf_validate(f): fehler["gltf-validate"].append("%s: %s" % (nm, e))
    for k, s in fam.items():
        zs = {z for _, z in s}; ls = {l for l, _ in s if l}
        if len(zs) < 4: hinweise["Zustaende unvollstaendig im Ordner (heil evtl. alte ID)"].append("%s: %s" % (k, ",".join(sorted(zs))))
        if ls and ls != set(LAGEN): fehler["Lagen unvollstaendig"].append("%s: %s" % (k, ",".join(sorted(ls))))
    return n, len(fam), fehler, hinweise


if __name__ == "__main__":
    ordner = sys.argv[1]
    aus = lade_ausnahmen(sys.argv[sys.argv.index("--ausnahmen") + 1]) if "--ausnahmen" in sys.argv else None
    val = int(sys.argv[sys.argv.index("--validate") + 1]) if "--validate" in sys.argv else 0
    n, nf, fehler, hinweise = pruefe(ordner, aus, val)
    print("%d GLB, %d Grundformen, %d Fehler, %d Hinweise" % (n, nf, sum(map(len, fehler.values())), sum(map(len, hinweise.values()))))
    for titel, d in (("FEHLER", fehler), ("Hinweis", hinweise)):
        for k, v in sorted(d.items(), key=lambda kv: -len(kv[1])): print("  %s %5d  %s   z.B. %s" % (titel, len(v), k, v[0]))
    if "--json" in sys.argv: json.dump(dict(fehler=fehler, hinweise=hinweise), open(sys.argv[sys.argv.index("--json") + 1], "w"), indent=1, ensure_ascii=False)
    sys.exit(1 if fehler else 0)
