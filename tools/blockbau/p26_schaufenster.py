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


def bauen(material, w, h, zust, lage="alt"):
    zoff = P25.LAGEN[lage]
    gx = w / 2 - 0.25                                            # Oeffnungskante auf dem Raster, 25 cm Auflager
    y0, y1 = 0.5, h - 0.25                                       # Bruestung 6 Lagen, Sturz 0,25 m (Grenadierschicht)
    geo = (-gx, gx, y0, y1)
    name, wm, blatts, part_t, anims, extras = F.bauen(material, "glas", w, zust, geo=geo, zoff=zoff, tag="sf%dx%d_%s" % (w, h, zust), fw=0.075)
    name = "ls_block_schaufenster_%s_%dx%d%s%s" % (material, w, h, "" if lage == "alt" else "_" + lage, "" if zust == "heil" else "_" + zust)
    M = F.mats(material, zust, seed=3)
    m = Mesh(); L = P25.laibung(zust != "heil"); LS = P25.laibung(zust != "heil", sturz=True); e = 0.005
    x0, x1 = geo[0] - e, geo[1] + e; yb, yt = y0 - e, y1 + e
    zf0, zf1 = zoff - 0.05, zoff + 0.075
    PL = P25.innenputz(zust != "heil")
    P25.rumpf(m, L, LS, PL, w, h, gx, y0, y1, zoff)
    if lage in ("alt", "mitte", "hinten"): P25.sohlbank(m, L, x0, x1, yb, min(zf1 - 0.02, 0.44) if lage != "hinten" else zf1 - 0.01, 0.55)
    if lage == "vorn": P25.sohlbank(m, L, x0, x1, yb, 0.44, 0.55)
    if lage in ("alt", "mitte", "vorn"): m.box(PL, x0, x1, yb, yb + 0.03, -0.6, zf0 + 0.02, ch=0.004, col=False)
    WD.merge(m, wm)
    if zust != "ausgerissen":
        R = M["RAHMEN"]
        for k in range(1, w):                                                              # Pfosten mit Deckleiste je Blockgrenze (Profil 75 mm, Deckleiste 50 mm, 15 mm erhaben)
            xm = -w / 2 + k
            m.box(R, xm - 0.0375, xm + 0.0375, y0, y1, zf0 + zoff * 0 + (zoff - 0.05 - zf0), zf1 + 0.004 + zoff * 0, ch=0.003, col=False) if False else None
            m.box(R, xm - 0.0375, xm + 0.0375, y0, y1, zf0, zf1 + zoff * 0 + 0.0, ch=0.003, col=False)
            m.box(R, xm - 0.025, xm + 0.025, y0, y1, zf1, zf1 + 0.015, ch=0.002, col=False)
        if h >= 3:                                                                        # Riegel (Oberlicht) bei 70 % der Hoehe
            ym = y0 + (y1 - y0) * 0.72
            m.box(R, x0 + 0.075, x1 - 0.075, ym - 0.0375, ym + 0.0375, zf0, zf1, ch=0.003, col=False)
            m.box(R, x0 + 0.075, x1 - 0.075, ym - 0.025, ym + 0.025, zf1, zf1 + 0.015, ch=0.002, col=False)
        m.box(R, x0 + 0.075, x1 - 0.075, y0, y0 + 0.01, zf1, zf1 + 0.03, ch=0.0, col=False)                    # Wasserschenkel/Anschlagleiste unten
    extras = dict(extras, art="schaufenster", lage=lage, laibung_slot="ls_laibung", breite_m=w, hoehe_m=h)
    return name, m, extras


def lauf():
    os.makedirs(OUT, exist_ok=True); n = 0
    for mat in ("alu_silber", "alu_anthrazit"):
        for (w, h) in GROESSEN:
            for lg in ("alt", "mitte", "vorn", "hinten"):
              for z in F.ZUSTAENDE:
                if lg != "alt" and z not in ("heil", "gesprungen", "zerbrochen"): continue
                name, m, extras = bauen(mat, w, h, z, lg)
                os.environ["LS_COLNAME"] = "-colonly"
                r = write_glb(os.path.join(OUT, name + ".glb"), name, m, extras=extras); n += 1
                print(r["name"], r["dreiecke"], "Dreiecke", round(r["bytes"] / 1e3), "KB", flush=True)
    print(n, "Schaufenster")


if __name__ == "__main__":
    lauf()
