#!/usr/bin/env python3
"""P58 MUSTER duenne Wandsets Holz / Wellblech: Halb- und Giebelformen nach Lords Regel oben/unten/links/rechts (Master v19 Kap. 04d/13d).
Noch KEIN Ausrollen. Giebel heissen nach der Ecke mit dem rechten Winkel des gefuellten Dreiecks (Blick von aussen).
Vorhanden aus p47: halb_unten, giebel_unten_links (y <= 0,5 - x), giebel_unten_rechts (y <= x + 0,5).
Neu: halb_oben, halb_links, halb_rechts, giebel_oben_links (y >= x + 0,5), giebel_oben_rechts (y >= 0,5 - x).
unten_links + oben_rechts = voller Block, ebenso unten_rechts + oben_links. Die Ortgangleiste an der Schraege traegt nur unten_*;
oben_* hat keine, damit sie zusammengesetzt nur einmal vorkommt. oben_* nimmt die Texturvariante seines Gegenstuecks (Bretter laufen durch).
Jede neue Form ist der Zuschnitt des vollen Blocks aus p47 (gleiche Haut, Unterkonstruktion, Materialnamen), bei den Halbformen mit Stirnleiste; nur heil, buendig.
p47 und seine 91 Muster bleiben unveraendert (eigener Texturatlas hier).
Aufruf: python p58_wandset_formen_muster.py <ausgabeordner>"""
import os, sys, zlib
import numpy as np
import glbbau
from glbbau import Mesh, write_glb
import p47_wandset_duenn_muster as W

# Form -> (Halbebene f(x, y) <= 0 bleibt, Texturvariante)
FORMEN = {"halb_oben": (lambda x, y: 0.5 - y, 3), "halb_links": (lambda x, y: x, 3), "halb_rechts": (lambda x, y: -x, 3),
          "giebel_oben_links": (lambda x, y: x + 0.5 - y, W.TEXVAR["giebel_unten_rechts"]),
          "giebel_oben_rechts": (lambda x, y: 0.5 - x - y, W.TEXVAR["giebel_unten_links"])}


def schneiden(m, f):
    """Alles mit f(x, y) > 0 abschneiden (f linear; Dreiecke werden geteilt, UV/Normale interpoliert)."""
    for d in m.prims.values():
        neu = dict(P=[], N=[], T=[], I=[], C=[], S=[])
        for t in range(0, len(d["I"]), 3):
            ecken = [(np.array(d["P"][i], float), np.array(d["N"][i], float), np.array(d["T"][i], float), d["C"][i], d["S"][i]) for i in d["I"][t:t + 3]]
            poly = []
            for j in range(3):
                p, q = ecken[j], ecken[(j + 1) % 3]; fp, fq = f(p[0][0], p[0][1]), f(q[0][0], q[0][1])
                if fp <= 1e-9: poly.append(p)
                if (fp <= 1e-9) != (fq <= 1e-9):
                    s = fp / (fp - fq)
                    poly.append((p[0] + (q[0] - p[0]) * s, p[1] + (q[1] - p[1]) * s, p[2] + (q[2] - p[2]) * s, p[3], p[4]))
            for j in range(1, len(poly) - 1):
                tri = (poly[0], poly[j], poly[j + 1])
                if np.linalg.norm(np.cross(tri[1][0] - tri[0][0], tri[2][0] - tri[0][0])) < 1e-9: continue
                for p, n, uv, c, sm in tri:
                    neu["I"].append(len(neu["P"])); neu["P"].append(tuple(float(v) for v in p)); neu["N"].append(tuple(float(v) for v in n))
                    neu["T"].append(tuple(float(v) for v in uv)); neu["C"].append(c); neu["S"].append(sm)
        d.update(neu)


def stirn_schraege(m, form):
    """Holz oben_*: offenen Schnitt der Bretter an der Schraege schliessen (Stirnflaeche hinter der Brettfront, von vorn unsichtbar, keine Leiste)."""
    s = 1.0 if form == "giebel_oben_links" else -1.0
    y0, y1 = (0.0, 1.0); x0, x1 = -0.5 * s, 0.5 * s
    mt = W.holz("heil", 2)
    m.quad(mt, (x0, y0, W.ZU), (x1, y1, W.ZU), (x1, y1, 0.491), (x0, y0, 0.491), hint=np.array((s, -1.0, 0.0)) / np.sqrt(2))


def bau(art, form):
    name = W.name_von(art, form, "heil")
    f, tv = FORMEN[form]; rng = np.random.default_rng(zlib.crc32(name.encode()))
    W._TV[0] = tv; W._PATCH[0] = 0
    m = Mesh()
    if art == "holz": W.holz_front(m, "voll", "heil", rng); W.holz_unterbau(m, "voll", "heil", rng)
    else: W.blech_front(m, "voll", "heil", rng); W.blech_riegel(m, "voll", "heil")
    schneiden(m, f)
    holz = art == "holz"
    if form.startswith("giebel"):
        if holz: stirn_schraege(m, form)          # keine Ortgangleiste: die bringt das untere Gegenstueck mit
    else:                       # Stirnseite der Haut schliessen: schmale Leiste in der Schnittkante (unter der Aussenflaeche, keine Fuge im Verbund)
        mt = W.holz("heil", 2) if holz else W.zink()
        a, b, c, d = {"halb_oben": (-0.5, 0.5, 0.5, 0.506), "halb_links": (-0.006, 0.0, 0.0, 1.0), "halb_rechts": (0.0, 0.006, 0.0, 1.0)}[form]
        W.kasten(m, mt, a, b, c, d, W.Z0, 0.487 if holz else 0.4765, ch=0.0)
    m.cols = []
    k = lambda a, b, c, d: m.cols.append(("box", (a, b, c, d, W.Z0, W.ZF)))
    if form == "halb_oben": k(-0.5, 0.5, 0.5, 1.0)
    elif form == "halb_links": k(-0.5, 0.0, 0.0, 1.0)
    elif form == "halb_rechts": k(0.0, 0.5, 0.0, 1.0)
    else:
        for i in range(8):
            u = (i + 0.5) / 8
            if form == "giebel_oben_links": k(-0.5, -0.5 + u, i / 8, (i + 1) / 8)
            else: k(0.5 - u, 0.5, i / 8, (i + 1) / 8)
    return name, m


def liefern(aus):
    os.makedirs(aus, exist_ok=True)
    glbbau.EXTERN_TEX["dir"] = os.path.join(aus, "tex")
    for art in ("holz", "wellblech"):
        for form, (f, tv) in FORMEN.items():
            name, m = bau(art, form)
            W.atlas("ls_wandduenn_%s_heil_f%d" % (art, tv), [m])
            P = np.vstack([np.array(d["P"]) for d in m.prims.values() if d["P"]]); lo, hi = P.min(0), P.max(0)
            assert lo[0] >= -0.5005 and hi[0] <= 0.5005 and lo[1] >= -0.0005 and hi[1] <= 1.0005, (name, lo, hi)
            tri = sum(len(d["I"]) // 3 for d in m.prims.values()); assert tri <= 8000, (name, tri)
            glbbau.SEITEN[0] = True
            write_glb(os.path.join(aus, name + ".glb"), name, m, extras=dict(masse_m=[round(float(hi[i] - lo[i]), 3) for i in range(3)], textur_quelle="eigen + ambientCG CC0", muster="p58"))
            print(name, tri, "Dreiecke x %.3f..%.3f y %.3f..%.3f" % (lo[0], hi[0], lo[1], hi[1]))


if __name__ == "__main__":
    liefern(sys.argv[1])
