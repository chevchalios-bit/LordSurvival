"""Steckdosen und Schalter aus Fab "Outlets" als Wandanbauten (Master v19 Kap. 04d/13d). FAB = NUR LOKAL: Ausgabe nach
game/assets/neue_bloecke/bb1/elektro_lokal/ (in .git/info/exclude), nie committen. Schrift (Albedo, ORM, Normal) wird vorher entfernt.
Ursprung: Mitte des Teils in der Wandflaeche, Front +Z. _mitte (= ohne Zusatz) / _hinten / _vorn: gleiches Teil auf z = 0 / -0,5 / +0,5 der Zelle.
Aufruf: python p64_steckdosen_lokal.py [outlets.glb] [ausgabe] [zugaenge.json]"""
import io, json, math, os, struct, sys
import numpy as np
from PIL import Image

WURZEL = os.path.abspath(os.path.join(os.path.dirname(__file__), "..", ".."))
QUELLE = r"I:\LordSurvival\_quellen\texturen\fab_gratis\Outlets\outlets.glb"
AUS = os.path.join(WURZEL, "game", "assets", "neue_bloecke", "bb1", "elektro_lokal")
ZUG = os.path.join(WURZEL, "game", "assets", "neue_bloecke", "zugaenge_bb1.json")
TEILE = {"ElecOutlet_1": "ls_block_steckdose_1fach", "ElecOutlet_3": "ls_block_steckdose_3fach",
         "ElecOutlet_3+1": "ls_block_steckdose_4fach_netz", "LightSwitch": "ls_block_lichtschalter"}
ZUST = ["heil", "verwittert", "beschaedigt", "zerstoert"]
LAGEN = {"": 0.0, "_mitte": 0.0, "_hinten": -0.5, "_vorn": 0.5}
# Schrift in 2048er Texturkoordinaten (x0, y0, x1, y1) und Versatz der sauberen Ersatzflaeche (dx, dy)
SCHRIFT = [((1102, 1538, 1278, 1608), (-220, 0)), ((1096, 1746, 1154, 1788), (-220, 0)), ((842, 1362, 1310, 1474), (0, 428))]


def lies_glb(p):
    b = open(p, "rb").read(); n = struct.unpack("<I", b[12:16])[0]
    return json.loads(b[20:20 + n]), b[28 + n:]


def feld(j, bn, i):
    a = j["accessors"][i]; v = j["bufferViews"][a["bufferView"]]
    n = {"SCALAR": 1, "VEC2": 2, "VEC3": 3, "VEC4": 4}[a["type"]]; t = {5126: "<f4", 5125: "<u4", 5123: "<u2"}[a["componentType"]]
    gr = np.dtype(t).itemsize; st = v.get("byteStride", n * gr); o = v.get("byteOffset", 0) + a.get("byteOffset", 0)
    return np.array([np.frombuffer(bn, t, n, o + k * st) for k in range(a["count"])])


def schrift_weg(a, normal):
    for (x0, y0, x1, y1), (dx, dy) in SCHRIFT:
        if normal: neu = np.zeros((y1 - y0, x1 - x0, 3)) + (128, 128, 255)
        else:
            q = a[y0 + dy:y1 + dy, x0 + dx:x1 + dx].astype(float)
            rand = lambda f: np.concatenate([f[:4].reshape(-1, 3), f[-4:].reshape(-1, 3), f[:, :4].reshape(-1, 3), f[:, -4:].reshape(-1, 3)])
            zr = a[y0 - 4:y1 + 4, x0 - 4:x1 + 4].astype(float)
            neu = q + (np.median(rand(zr), 0) - np.median(rand(q), 0))
        w = np.minimum(1, np.minimum(np.minimum.outer(np.arange(y1 - y0), np.arange(x1 - x0)), np.minimum.outer(np.arange(y1 - y0)[::-1], np.arange(x1 - x0)[::-1])) / 3.0)[..., None]
        a[y0:y1, x0:x1] = np.clip(a[y0:y1, x0:x1] * (1 - w) + neu * w, 0, 255)
    return a


def rauschen(n, gitter, saat):
    r = np.random.default_rng(saat).random((gitter, gitter))
    return np.asarray(Image.fromarray((r * 255).astype(np.uint8)).resize((n, n), Image.BICUBIC), float) / 255.0


def texturen(j, bn):
    os.makedirs(os.path.join(AUS, "tex"), exist_ok=True); roh = []
    for im in j["images"]:
        v = j["bufferViews"][im["bufferView"]]; o = v.get("byteOffset", 0)
        roh.append(np.array(Image.open(io.BytesIO(bn[o:o + v["byteLength"]])).convert("RGB"), float))
    alb, orm, nrm = schrift_weg(roh[0], False), schrift_weg(roh[1], False), schrift_weg(roh[2], True)
    n = 1024
    klein = lambda a: np.asarray(Image.fromarray(a.astype(np.uint8)).resize((n, n), Image.LANCZOS), float)
    alb, orm, nrm = klein(alb), klein(orm), klein(nrm)
    fleck = np.clip((rauschen(n, 22, 1) + 0.6 * rauschen(n, 130, 2) - 0.78) * 1.8, 0, 1)[..., None]
    korn = rauschen(n, 420, 3)[..., None]
    gelb = alb * (0.93, 0.89, 0.74)
    alt = gelb * (1 - fleck * 0.28) + np.array((92, 76, 52)) * fleck * 0.28 * (0.7 + 0.6 * korn)
    alt = alt * (0.93 + 0.14 * korn)
    orm_alt = orm.copy(); orm_alt[..., 1] = np.clip(orm[..., 1] + 30 + 90 * fleck[..., 0], 0, 255)
    bild = lambda a, name: Image.fromarray(np.clip(a, 0, 255).astype(np.uint8)).save(os.path.join(AUS, "tex", name), quality=92)
    bild(alb, "alb.jpg"); bild(orm, "orm.jpg"); bild(nrm, "nrm.jpg"); bild(alt, "alb_alt.jpg"); bild(orm_alt, "orm_alt.jpg")


def importe():
    """.import mit Mipmaps/VRAM (sonst legt der Headless-Import JPG ohne Mipmaps an)."""
    for name in os.listdir(os.path.join(AUS, "tex")):
        if not name.endswith(".jpg"): continue
        open(os.path.join(AUS, "tex", name) + ".import", "w", encoding="utf-8", newline="\n").write(
            '[remap]\n\nimporter="texture"\ntype="CompressedTexture2D"\n\n[params]\n\ncompress/mode=2\ncompress/normal_map=%d\nmipmaps/generate=true\n' % (1 if name == "nrm.jpg" else 2))


def netz(j, bn, knoten):
    """Dreiecke als (N, 3, 8): Position, Normale, UV. Neu: x = Breite, y = Hoehe, z = Tiefe (Rueckseite 0, Front +Z)."""
    kind = next(n for n in j["nodes"] if n.get("name") == knoten)["children"][0]
    pr = j["meshes"][j["nodes"][kind]["mesh"]]["primitives"][0]
    P, N, T = feld(j, bn, pr["attributes"]["POSITION"]), feld(j, bn, pr["attributes"]["NORMAL"]), feld(j, bn, pr["attributes"]["TEXCOORD_0"])
    dreh = lambda a: np.stack([a[:, 0], a[:, 2], -a[:, 1]], 1)
    P, N = dreh(P), dreh(N)
    P -= ((P.min(0) + P.max(0)) / 2) * (1, 1, 0); P[:, 2] -= P[:, 2].min()
    I = feld(j, bn, pr["indices"]).ravel().astype(int)
    return np.concatenate([P, N, T], 1)[I].reshape(-1, 3, 8)


def schnitt(tris, n2, d, seite):
    """Nur den Teil auf einer Seite der Ebene n2 . (x, y) = d behalten (Sutherland-Hodgman, Attribute mit)."""
    aus = []
    for t in tris:
        s = (t[:, 0] * n2[0] + t[:, 1] * n2[1] - d) * seite; poly = []
        for i in range(3):
            a, b, sa, sb = t[i], t[(i + 1) % 3], s[i], s[(i + 1) % 3]
            if sa >= 0: poly.append(a)
            if (sa >= 0) != (sb >= 0): poly.append(a + (b - a) * (sa / (sa - sb)))
        aus += [np.array((poly[0], poly[i], poly[i + 1])) for i in range(1, len(poly) - 1)]
    return np.array(aus)


def sprung(tris, winkel, grad, spalt):
    """Abdeckung entlang einer Geraden gebrochen: das kleinere Stueck um die Bruchlinie gekippt (bleibt an der Wand, z >= 0)."""
    br = np.ptp(tris[..., 0]); n2 = np.array((math.cos(winkel), math.sin(winkel))); d = br * 0.18 if br < 0.12 else br * 0.22
    d = min(d, 0.022 + 0.3 * max(br - 0.1, 0))
    fest, lose = schnitt(tris, n2, d, -1), schnitt(tris, n2, d, 1)
    achse = np.array((-n2[1], n2[0], 0.0)); a = math.radians(grad)
    K = np.array(((0, -achse[2], achse[1]), (achse[2], 0, -achse[0]), (-achse[1], achse[0], 0)))
    R = np.eye(3) + math.sin(a) * K + (1 - math.cos(a)) * K @ K
    if (R @ np.array((n2[0], n2[1], 0.0)))[2] < 0: R = R.T                    # Aussenkante hebt nach vorn ab
    piv = np.array((n2[0] * d, n2[1] * d, 0.0))
    lose[..., :3] = (lose[..., :3] - piv) @ R.T + piv; lose[..., 3:6] = lose[..., 3:6] @ R.T
    lose[..., 0] += n2[0] * spalt; lose[..., 1] += n2[1] * spalt
    lose[..., 2] += max(0.0, -lose[..., 2].min())
    return np.concatenate([fest, lose])


def grund(tris):
    """Dunkle Unterputzdose hinter dem Bruch (achteckig, 0,4 mm vor der Wand)."""
    w, h = np.ptp(tris[..., 0]) / 2 - 0.006, np.ptp(tris[..., 1]) / 2 - 0.006; c = 0.008
    e = [(-w + c, -h), (w - c, -h), (w, -h + c), (w, h - c), (w - c, h), (-w + c, h), (-w, h - c), (-w, -h + c)]
    v = [np.array((x, y, 0.0004, 0, 0, 1, 0, 0), float) for x, y in e]
    return np.array([(v[0], v[i], v[i + 1]) for i in range(1, 7)])


def schreibe(pfad, gruppen, extras):
    """gruppen: [(tris, material)]"""
    bn = bytearray(); views, accs, prims, mats, bilder = [], [], [], [], []
    def acc(a, typ):
        while len(bn) % 4: bn.append(0)
        d = np.asarray(a, "<f4").tobytes(); views.append(dict(buffer=0, byteOffset=len(bn), byteLength=len(d), target=34962)); bn.extend(d)
        e = dict(bufferView=len(views) - 1, componentType=5126, count=len(a), type=typ)
        if typ == "VEC3": e.update(min=[float(x) for x in np.asarray(a, np.float32).min(0)], max=[float(x) for x in np.asarray(a, np.float32).max(0)])
        accs.append(e); return len(accs) - 1
    def tex(name):
        bilder.append(dict(uri="tex/" + name, name=name.split(".")[0])); return dict(index=len(bilder) - 1)
    for tris, mt in gruppen:
        v = tris.reshape(-1, 8)
        if mt == "dose": mats.append(dict(name="ls_elektro_dose", pbrMetallicRoughness=dict(baseColorFactor=[0.012, 0.011, 0.01, 1], metallicFactor=0.0, roughnessFactor=0.95)))
        else:
            z = "_alt" if mt == "alt" else ""
            o = tex("orm%s.jpg" % z)
            mats.append(dict(name="ls_elektro_" + mt, doubleSided=True, normalTexture=tex("nrm.jpg"), occlusionTexture=o,
                             pbrMetallicRoughness=dict(baseColorTexture=tex("alb%s.jpg" % z), metallicRoughnessTexture=o)))
        prims.append(dict(attributes=dict(POSITION=acc(v[:, :3], "VEC3"), NORMAL=acc(v[:, 3:6], "VEC3"), TEXCOORD_0=acc(v[:, 6:8], "VEC2")), material=len(mats) - 1))
    name = os.path.basename(pfad)[:-4]
    # Kollision (Aufgabe 18.12.): Knoten '<id>-colonly' = Quader der AABB, Kind der Wurzel (Lader-Regel wie glbbau.py: -colonly legt StaticBody3D an, entfernt das Netz)
    alle = np.concatenate([a.reshape(-1, 8)[:, :3] for a, _ in gruppen]); lo, hi = alle.min(0), alle.max(0)
    ecken = np.array([(x, y, z) for x in (lo[0], hi[0]) for y in (lo[1], hi[1]) for z in (lo[2], hi[2])], np.float32)
    fl = ((0, 1, 3, 2), (4, 6, 7, 5), (0, 4, 5, 1), (2, 3, 7, 6), (0, 2, 6, 4), (1, 5, 7, 3)); ci = []
    for f in fl: ci.extend([f[0], f[1], f[2], f[0], f[2], f[3]])
    while len(bn) % 4: bn.append(0)
    d = ecken.tobytes(); views.append(dict(buffer=0, byteOffset=len(bn), byteLength=len(d), target=34962)); bn.extend(d)
    accs.append(dict(bufferView=len(views) - 1, componentType=5126, count=8, type="VEC3", min=[float(x) for x in lo], max=[float(x) for x in hi])); pa = len(accs) - 1
    d = np.array(ci, "<u4").tobytes(); views.append(dict(buffer=0, byteOffset=len(bn), byteLength=len(d), target=34963)); bn.extend(d)
    accs.append(dict(bufferView=len(views) - 1, componentType=5125, count=len(ci), type="SCALAR")); ia = len(accs) - 1
    j = dict(asset=dict(version="2.0", generator="p64"), scene=0, scenes=[dict(nodes=[0])],
             nodes=[dict(name=name, mesh=0, extras=extras, children=[1]), dict(name=name + "-colonly", mesh=1)],
             meshes=[dict(name=name, primitives=prims), dict(name=name + "-colonly", primitives=[dict(attributes=dict(POSITION=pa), indices=ia, mode=4)])], materials=mats, accessors=accs, bufferViews=views, buffers=[dict(byteLength=len(bn))])
    if bilder: j["images"] = bilder; j["textures"] = [dict(source=i) for i in range(len(bilder))]
    js = json.dumps(j, separators=(",", ":")).encode(); js += b" " * (-len(js) % 4)
    while len(bn) % 4: bn.append(0)
    open(pfad, "wb").write(struct.pack("<4sII", b"glTF", 2, 28 + len(js) + len(bn)) + struct.pack("<I4s", len(js), b"JSON") + js + struct.pack("<I4s", len(bn), b"BIN\0") + bytes(bn))


def main():
    global AUS, ZUG
    quelle = sys.argv[1] if len(sys.argv) > 1 else QUELLE
    if len(sys.argv) > 2: AUS = os.path.abspath(sys.argv[2])
    if len(sys.argv) > 3: ZUG = os.path.abspath(sys.argv[3])
    j, bn = lies_glb(quelle); os.makedirs(AUS, exist_ok=True); texturen(j, bn); importe()
    zug = json.load(open(ZUG, encoding="utf-8"))
    for knoten, basis in TEILE.items():
        t = netz(j, bn, knoten)
        for zust in ZUST:
            if zust == "heil": g = [(t, "heil")]
            elif zust == "verwittert": g = [(t, "alt")]
            elif zust == "beschaedigt": g = [(sprung(t, 0.75, 2.0, 0.0006), "alt"), (grund(t), "dose")]
            else: g = [(sprung(sprung(t, 0.75, 12.0, 0.004), 3.9, 10.0, 0.003), "alt"), (grund(t), "dose")]
            for lage, z in LAGEN.items():
                name = basis + lage + ("" if zust == "heil" else "_" + zust)
                gg = [(a + np.array((0, 0, z, 0, 0, 0, 0, 0.0)), m) for a, m in g]
                schreibe(os.path.join(AUS, name + ".glb"), gg, dict(textur_quelle="fab:Outlets", nur_lokal=True))
                alle = np.concatenate([a.reshape(-1, 8)[:, :3] for a, _ in gg]); mass = [round(float(x), 4) for x in np.ptp(alle, axis=0)]
                zug["teile"][name] = dict(pfad="res://assets/neue_bloecke/bb1/elektro_lokal/%s.glb" % name, masse_m=mass, zustand=zust, textur_quelle="fab:Outlets")
                if lage == "": print(name, mass, sum(len(a) for a, _ in gg), "Dreiecke")
    with open(ZUG, "w", encoding="utf-8", newline="\n") as f: json.dump(zug, f, ensure_ascii=False, indent=1); f.write("\n")


if __name__ == "__main__":
    main()
