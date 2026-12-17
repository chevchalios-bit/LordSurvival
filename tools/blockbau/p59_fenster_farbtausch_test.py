#!/usr/bin/env python3
"""P59 TEST Fensterfarben per Materialtausch (Master v19 Kap. 04d/13d). Muster, nicht im Spielindex, nichts ausgerollt.
Ein Fenster (p46 PVC einfluegel 1x1, Lage ohne Suffix): das Profil bleibt ausserhalb des Fensteratlas als EIN eigenes Material
(stehende Profile: UV gedreht statt zweiter Textur). Die Farbvarianten entstehen nur durch Aendern des glTF-Materials
(baseColorFactor und Name) - keine Textur wird neu erzeugt, alle GLBs verweisen auf dieselben Dateien in tex/.
Der Materialname MUSS je Farbe verschieden sein: WandsetStein.PvcProfil merkt sich das gedaempfte Material nach Namen.
Aufruf: python p59_fenster_farbtausch_test.py <ausgabeordner>"""
import json, os, struct, sys
import glbbau
import p46_fenster_muster as N

FARBEN = ("weiss", "braun", "anthrazit")


def lin(c):
    c /= 255.0
    return c / 12.92 if c <= 0.04045 else ((c + 0.055) / 1.055) ** 2.4


def faktor(farbe):
    """Linearer Faktor auf die weisse Grundtextur (Zielfarbe aus p46.FARBEN)."""
    basis, ziel = N.FARBEN["pvc"]["weiss"], N.FARBEN["pvc"][farbe]
    return [round(min(lin(float(z)) / lin(float(b)), 1.0), 4) for z, b in zip(ziel, basis)] + [1.0]


def grund(aus):
    """Weisses Fenster mit getrenntem Profilmaterial schreiben; liefert (Name, Pfad)."""
    name, m, blatts, part_t, anims, extras = N.bauen("pvc", "einfluegel", 1, "alt", "weiss", 1, 1)
    meshes = [m] + list(blatts.values())
    profil = N.pvc("weiss", "h"); eigen = []
    for ms in meshes:
        d = None
        for mt in [x for x in ms.prims if x.name.startswith("ls_pvcprofil")]:
            t = ms.prims.pop(mt)
            if mt.name.endswith("_v"): t["T"] = [(v, u) for u, v in t["T"]]           # Bild _v ist das gedrehte Bild _h
            if d is None: d = t
            else:
                o = len(d["P"]); d["I"] += [i + o for i in t["I"]]
                for k in ("P", "N", "T", "C", "S"): d[k] += t[k]
        eigen.append(d)
    N.atlasen(meshes)
    for ms, d in zip(meshes, eigen):
        if d: ms.prims[profil] = d
    glbbau.EXTERN_TEX["dir"] = os.path.join(aus, "tex")
    os.environ["LS_COLNAME"] = "-col" if blatts else "-colonly"
    pfad = os.path.join(aus, name + ".glb")
    glbbau.write_glb(pfad, name, m, parts=blatts or None, part_t=part_t or None, anims=anims or None, extras=dict(extras, muster="p59"),
                     empties=[dict(name="ls_fahnen", parent=name, t=(0, 0, 0))])
    print(name, sum(len(d["I"]) // 3 for ms in meshes for d in ms.prims.values()), "Dreiecke,", sum(len(ms.prims) for ms in meshes), "Flaechen")
    return name, pfad


def tauschen(quelle, ziel, name, farbe):
    """Nur JSON-Teil der GLB aendern: Profilmaterial umbenennen und einfaerben, Knotennamen auf die neue ID."""
    b = open(quelle, "rb").read(); n = struct.unpack("<I", b[12:16])[0]; j = json.loads(b[20:20 + n]); rest = b[20 + n:]
    for mt in j["materials"]:
        if mt["name"].startswith("ls_pvcprofil"):
            mt["name"] += "_" + farbe; mt["pbrMetallicRoughness"]["baseColorFactor"] = faktor(farbe)
    for nd in j["nodes"]:
        if nd["name"].startswith(name): nd["name"] = nd["name"].replace(name, name + "_" + farbe)
    j["nodes"][0].setdefault("extras", {})["farbe"] = farbe
    js = json.dumps(j, separators=(",", ":")).encode(); js += b" " * (-len(js) % 4)
    open(ziel, "wb").write(struct.pack("<4sII", b"glTF", 2, 20 + len(js) + len(rest)) + struct.pack("<I4s", len(js), b"JSON") + js + rest)


if __name__ == "__main__":
    aus = sys.argv[1]; os.makedirs(aus, exist_ok=True)
    name, pfad = grund(aus)                                  # ID ohne Farbzusatz = weiss
    for farbe in FARBEN[1:]:
        tauschen(pfad, os.path.join(aus, name + "_" + farbe + ".glb"), name, farbe)
        print(name + "_" + farbe, "baseColorFactor", faktor(farbe))
