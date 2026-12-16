"""Einbaulagen _mitte/_vorn/_hinten fuer vorhandene Tueren, Tore, Luken und Rolltore (Master v19 Kap. 04d).

Verschiebt das fertige GLB entlang z: Zarge buendig vorne (+0,5), buendig hinten (-0,5) oder mittig. Scharniere und
Animations-Positionsspuren wandern mit, Texturen bleiben unveraendert. Die Quellen sind lokale Pakete
(I:/LordSurvival/_neue_bloecke), die Ergebnisse bleiben ebenfalls lokal.

Aufruf: python p27_lagen.py <ausgabeordner> [--index]
"""
import glob, json, os, re, struct, sys

WURZEL = "I:/LordSurvival/_neue_bloecke"
INDEX = os.path.join(os.path.dirname(__file__), "..", "..", "game", "assets", "neue_bloecke", "neue_bloecke.json")
MUSTER = re.compile(r"(tuer(?!z)|_tor_|_tor$|rolltor|schranke|zauntor|scheunentor|garagentor|schiebetor|doppeltor)")
LIEGEND = re.compile(r"(falltuer|bodenluke|dachluke|boden_|handkurbel|theke|sockel)")      # liegend, Moebel oder Anbauteil: keine Wandlage


def lies(pfad):
    b = open(pfad, "rb").read()
    n = struct.unpack("<I", b[12:16])[0]
    g = json.loads(b[20:20 + n])
    rest = b[20 + n:]
    daten = bytearray(rest[8:8 + struct.unpack("<I", rest[:4])[0]])
    return g, daten


def schreib(pfad, g, daten):
    while len(daten) % 4:
        daten.append(0)
    g["buffers"][0]["byteLength"] = len(daten)
    j = json.dumps(g, separators=(",", ":")).encode()
    j += b" " * (-len(j) % 4)
    kopf = struct.pack("<III", 0x46546C67, 2, 12 + 8 + len(j) + 8 + len(daten))
    open(pfad, "wb").write(kopf + struct.pack("<II", len(j), 0x4E4F534A) + j + struct.pack("<II", len(daten), 0x004E4942) + daten)


def grenzen(g, nur_zarge):
    """Ausdehnung in der Ruhelage; nur_zarge: nur die Zargenflaechen (ohne Griffe und Beschlaege)."""
    lo, hi = [9e9] * 3, [-9e9] * 3

    def lauf(i, o):
        k = g["nodes"][i]
        t = k.get("translation", [0, 0, 0])
        o = [o[a] + t[a] for a in range(3)]
        if "mesh" in k and not str(k.get("name", "")).endswith("-colonly"):
            for p in g["meshes"][k["mesh"]]["primitives"]:
                mat = g["materials"][p["material"]].get("name", "") if "material" in p else ""
                if nur_zarge and not re.match(r"mat_rahmen_(aussen|innen|seite)", mat):
                    continue
                acc = g["accessors"][p["attributes"]["POSITION"]]
                for a in range(3):
                    lo[a] = min(lo[a], acc["min"][a] + o[a])
                    hi[a] = max(hi[a], acc["max"][a] + o[a])
        for c in k.get("children", []):
            lauf(c, o)

    for r in g["scenes"][g.get("scene", 0)]["nodes"]:
        lauf(r, [0, 0, 0])
    return lo, hi


def verschiebe(g, daten, dz):
    wurzeln = set(g["scenes"][g.get("scene", 0)]["nodes"])
    for i in wurzeln:
        k = g["nodes"][i]
        if "matrix" in k:
            raise ValueError("Knoten mit Matrix: " + str(k.get("name")))
        t = list(k.get("translation", [0, 0, 0]))
        t[2] += dz
        k["translation"] = t
    fertig = {}
    for an in g.get("animations", []):
        for c in an["channels"]:
            if c["target"].get("path") != "translation" or c["target"].get("node") not in wurzeln:
                continue
            s = an["samplers"][c["sampler"]]
            alt = s["output"]
            if alt not in fertig:
                acc = dict(g["accessors"][alt])
                bv = g["bufferViews"][acc["bufferView"]]
                start = bv.get("byteOffset", 0) + acc.get("byteOffset", 0)
                schritt = bv.get("byteStride", 12)
                werte = []
                for n in range(acc["count"]):
                    x, y, z = struct.unpack_from("<3f", daten, start + n * schritt)
                    werte += [x, y, z + dz]
                while len(daten) % 4:
                    daten.append(0)
                off = len(daten)
                daten.extend(struct.pack("<%df" % len(werte), *werte))
                g["bufferViews"].append({"buffer": 0, "byteOffset": off, "byteLength": len(werte) * 4})
                acc.update(bufferView=len(g["bufferViews"]) - 1, byteOffset=0)
                acc.pop("min", None)
                acc.pop("max", None)
                g["accessors"].append(acc)
                fertig[alt] = len(g["accessors"]) - 1
            s["output"] = fertig[alt]


def quellen():
    funde = {}
    for p in sorted(glob.glob(WURZEL + "/*/glb/ls_block_*.glb")):
        ordner = p.replace("\\", "/").split("/")[-3]
        name = os.path.basename(p)[:-4]
        if ordner.startswith("_") or "welle47" in ordner:
            continue
        if MUSTER.search(name) and not LIEGEND.search(name) and not re.search(r"_(mitte|vorn|hinten)(_|$)", name):
            funde.setdefault(name, []).append(p)
    return {n: max(ps, key=os.path.getmtime) for n, ps in funde.items()}


ZUSTAND = re.compile(r"(_(offen|halboffen|zerbrochen|beschaedigt|verrostet|ausgerissen|verwittert|zugenagelt|zerstoert|gesprungen|verschmutzt|alt))+$")


def main():
    aus = sys.argv[1]
    os.makedirs(aus, exist_ok=True)
    index = json.load(open(INDEX, encoding="utf-8"))
    teile = index["teile"]
    # --zaun: gerade Zaun- und Endstuecke (R2-Texturen Poly Haven CC0 bzw. prozedural). Ecken brauchen eigene Armlaengen und bleiben aus.
    alle = {os.path.basename(p)[:-4]: p for p in glob.glob(WURZEL + "/zaeune/glb/ls_block_zaun_*.glb") if "_ecke_" not in p} if "--zaun" in sys.argv else quellen()
    n = 0
    for name, pfad in sorted(alle.items()):
        m = ZUSTAND.search(name)
        stamm, zust = (name[:m.start()], m.group(0)) if m else (name, "")
        # Zargenlage kommt von der heilen Grundform, damit alle Zustaende deckungsgleich stehen
        g0, _ = lies(alle.get(stamm, pfad))
        lo, hi = grenzen(g0, True)
        if lo[2] > hi[2]:
            lo, hi = grenzen(g0, False)
        ziele = {"mitte": -(lo[2] + hi[2]) / 2, "vorn": 0.5 - hi[2], "hinten": -0.5 - lo[2]}
        for lage, dz in ziele.items():
            g, daten = lies(pfad)
            verschiebe(g, daten, round(dz, 4))
            neu = f"{stamm}_{lage}{zust}"
            schreib(os.path.join(aus, neu + ".glb"), g, daten)
            a, b = grenzen(g, False)
            teile[neu] = {"pfad": f"res://assets/neue_bloecke/{neu}.glb", "masse_m": [round(b[k] - a[k], 3) for k in range(3)]}
            n += 1
    if "--index" in sys.argv:
        open(INDEX, "w", encoding="utf-8").write(json.dumps(index, indent=1, ensure_ascii=False))
    print(len(alle), "Quellen,", n, "GLB")


if __name__ == "__main__":
    main()
