"""P26 Schaufenster (Tankstelle/Werkstatt/Laden) als EIGENE Bloecke (Lord 15.12.), Laibung als Slot `ls_laibung` wie p25 (Lader belegt sie mit dem Nachbar-Wandmaterial).
IDs: ls_block_schaufenster_<alu_silber|alu_anthrazit>_<w>x<h>[_<zustand>]; 2x2, 3x2, 4x3; Zustaende heil, verschmutzt, gesprungen, zerbrochen, zugenagelt, ausgerissen.
Block 1 m dick, Oeffnung bis 0,12 m an den Seiten, Bruestung 0,45 m, oben 0,20 m Sturzstreifen; Alu-Blendrahmen bei z = 0,17, Pfosten je Blockgrenze.
Aufruf: python p26_schaufenster.py <ausgabeordner>"""
import os, sys, math
import numpy as np
import p22_fenster as F
import p24_fenster_wand as WD
import p25_fenster_block as P25
from glbbau import Mesh, write_glb

OUT = sys.argv[1] if len(sys.argv) > 1 else r"E:\LordSurvival\_arbeit\wsb2"
GROESSEN = ((2, 2), (3, 2), (4, 3))
ZOFF = 0.17


def bauen(material, w, h, zust):
    geo = (-w / 2 + 0.12, w / 2 - 0.12, 0.45, h - 0.20)
    name, wm, blatts, part_t, anims, extras = F.bauen(material, "glas", w, zust, geo=geo, zoff=ZOFF, tag="sf%dx%d_%s" % (w, h, zust), fw=0.05)
    name = "ls_block_schaufenster_%s_%dx%d%s" % (material, w, h, "" if zust == "heil" else "_" + zust)
    M = F.mats(material, zust, seed=3)
    m = Mesh(); L = P25.laibung(zust != "heil")
    x0, x1, y0, y1 = geo; e = 0.005
    m.box(L, -w / 2, x0 - e, 0.0, h, -0.5, 0.5, ch=0.0)
    m.box(L, x1 + e, w / 2, 0.0, h, -0.5, 0.5, ch=0.0)
    m.box(L, x0 - e, x1 + e, 0.0, y0 - e, -0.5, 0.5, ch=0.0)
    m.box(L, x0 - e, x1 + e, y1 + e, h, -0.5, 0.5, ch=0.0)
    m.box(L, x0 - 0.04, x1 + 0.04, y0 - 0.05, y0 - e, 0.44, 0.55, ch=0.004, col=False)       # Bank aussen
    m.box(L, x0 - e, x1 + e, y0 - e, y0 + 0.03, -0.6, 0.08, ch=0.004, col=False)             # Bank innen
    WD.merge(m, wm)
    if zust != "ausgerissen":
        for k in range(1, w):                                                                  # Pfosten je Blockgrenze
            xm = -w / 2 + k
            m.box(M["RAHMEN"], xm - 0.025, xm + 0.025, y0, y1, ZOFF - 0.03, ZOFF + 0.06, ch=0.003, col=False)
    extras = dict(extras, art="schaufenster", laibung_slot="ls_laibung", breite_m=w, hoehe_m=h)
    return name, m, extras


def lauf():
    os.makedirs(OUT, exist_ok=True); n = 0
    for mat in ("alu_silber", "alu_anthrazit"):
        for (w, h) in GROESSEN:
            for z in F.ZUSTAENDE:
                name, m, extras = bauen(mat, w, h, z)
                os.environ["LS_COLNAME"] = "-colonly"
                r = write_glb(os.path.join(OUT, name + ".glb"), name, m, extras=extras); n += 1
                print(r["name"], r["dreiecke"], "Dreiecke", round(r["bytes"] / 1e3), "KB", flush=True)
    print(n, "Schaufenster")


if __name__ == "__main__":
    lauf()
