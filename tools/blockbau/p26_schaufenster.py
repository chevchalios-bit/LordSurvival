"""P26 Schaufenster (Tankstelle/Werkstatt/Laden) als EIGENE Bloecke (Lord 15.12.), Laibung als Slot `ls_laibung` wie p25 (Lader belegt sie mit dem Nachbar-Wandmaterial).
IDs: ls_block_schaufenster_<alu_silber|alu_anthrazit>_<w>x<h>[_<lage>][_<zustand>]; 2x2, 3x2, 3x3, 4x3, 5x3.
1-m-Raster (Lord 16.12.): Rahmen fuellt die Zellen, kein Mauerwerk; Laibung und Sturz kommen von den Nachbarbloecken.
Aufruf: python p26_schaufenster.py <ausgabeordner>"""
import os, sys, math
import numpy as np
import p22_fenster as F
import p24_fenster_wand as WD
import p25_fenster_block as P25
from glbbau import Mesh, write_glb

OUT = sys.argv[1] if len(sys.argv) > 1 else r"E:\LordSurvival\_arbeit\wsb2"
GROESSEN = ((2, 2), (3, 2), (3, 3), (4, 3), (5, 3))
ZOFF = 0.17


def bauen(material, w, h, zust, lage="alt"):
    zoff = P25.LAGEN[lage]
    y0, y1 = P25.YB, float(h)                                    # 1-m-Raster (Lord 16.12.): Rahmen fuellt w x h Zellen, kein Mauerwerk
    geo = (-w / 2, w / 2, y0, y1)
    name, wm, blatts, part_t, anims, extras = F.bauen(material, "glas", w, zust, geo=geo, zoff=zoff, tag="sf%dx%d_%s" % (w, h, zust), fw=0.075,
                                                      sill_z=(0.09, min(0.2, 0.54 - zoff)))
    name = "ls_block_schaufenster_%s_%dx%d%s%s" % (material, w, h, "" if lage == "alt" else "_" + lage, "" if zust == "heil" else "_" + zust)
    M = F.mats(material, zust, seed=3)
    m = Mesh(); x0, x1 = geo[0], geo[1]; yb = y0
    zf0, zf1 = zoff - 0.05, zoff + 0.075
    DI = M["DICHT"]
    if zust != "ausgerissen": P25.baenke(m, w, zoff, False)
    P25.futter(m, w, h, zoff, zust != "heil")
    WD.merge(m, wm)
    if zust != "ausgerissen":
        R = M["RAHMEN"]
        for k in range(1, w):                                                              # Pfosten mit Deckleiste je Blockgrenze (Profil 75 mm, Deckleiste 50 mm, 15 mm erhaben)
            xm = -w / 2 + k
            m.box(R, xm - 0.0375, xm + 0.0375, y0, y1, zf0, zf1 + zoff * 0 + 0.0, ch=0.003, col=False)
            m.box(R, xm - 0.025, xm + 0.025, y0, y1, zf1, zf1 + 0.015, ch=0.002, col=False)
        if h >= 3:                                                                        # Riegel (Oberlicht) bei 70 % der Hoehe
            ym = y0 + (y1 - y0) * 0.72
            m.box(R, x0 + 0.075, x1 - 0.075, ym - 0.0375, ym + 0.0375, zf0, zf1, ch=0.003, col=False)
            m.box(R, x0 + 0.075, x1 - 0.075, ym - 0.025, ym + 0.025, zf1, zf1 + 0.015, ch=0.002, col=False)
        m.box(R, x0 + 0.075, x1 - 0.075, y0, y0 + 0.01, zf1, zf1 + 0.03, ch=0.0, col=False)                    # Wasserschenkel/Anschlagleiste unten
    if zust != "ausgerissen":
        # sichtbare Glasleisten/Dichtung rund um jede Scheibe (Schattenfuge) und vorstehende Aussenlippe am Blendrahmen
        felder = [(x0 + 0.08 if k == 0 else -w / 2 + k + 0.04, x1 - 0.08 if k == w - 1 else -w / 2 + k + 1 - 0.04) for k in range(w)]
        for (a, b) in felder:
            for (yy0, yy1) in ((y0 + 0.078, y0 + 0.090), (y1 - 0.090, y1 - 0.078)): m.box(DI, a, b, yy0, yy1, zf1 - 0.004, zf1 + 0.006, ch=0.0, col=False)
            for (xx0, xx1) in ((a, a + 0.012), (b - 0.012, b)): m.box(DI, xx0, xx1, y0 + 0.078, y1 - 0.078, zf1 - 0.004, zf1 + 0.006, ch=0.0, col=False)
        for (xx0, xx1) in ((x0, x0 + 0.022), (x1 - 0.022, x1)): m.box(M["RAHMEN"], xx0, xx1, y0, y1, zf1, zf1 + 0.028, ch=0.004, col=False)
        m.box(M["RAHMEN"], x0, x1, y1 - 0.022, y1, zf1, zf1 + 0.028, ch=0.004, col=False)
    if zust in ("zerbrochen", "ausgerissen"):
        import zlib
        rng = np.random.default_rng(zlib.crc32(name.encode())); SC = M["SCHERBE"]; SK = M["SKANTE"]
        def tri(p, q, r):
            m.tri(SC, p, q, r); m.tri(SC, p, r, q)
            m.tri(SK, p, r, (r[0], r[1], r[2] + 0.005)); m.tri(SK, p, (r[0], r[1], r[2] + 0.005), (p[0], p[1], p[2] + 0.005))
        zg = zoff + 0.006
        if zust == "zerbrochen":                                             # Glasreste ringsum im Rahmen
            for t in np.arange(x0 + 0.1, x1 - 0.1, 0.11):
                for (yy, s_) in ((y0 + 0.075, 1), (y1 - 0.075, -1)):
                    hh = rng.uniform(0.02, 0.16) * s_; tri((t, yy, zg), (t + 0.105, yy, zg), (t + rng.uniform(0, 0.1), yy + hh, zg))
            for t in np.arange(y0 + 0.1, y1 - 0.15, 0.13):
                for (xx, s_) in ((x0 + 0.075, 1), (x1 - 0.075, -1)):
                    hh = rng.uniform(0.02, 0.13) * s_; tri((xx, t, zg), (xx, t + 0.12, zg), (xx + hh, t + rng.uniform(0, 0.12), zg))
        for _ in range(34):                                                  # Scherben auf der Sohlbank und am Boden davor/dahinter
            cx = rng.uniform(x0 + 0.1, x1 - 0.1)                                     # Scherben liegen auf Sohlbank und Fensterbank
            cz = rng.uniform(zf1 + 0.01, 0.52) if rng.random() < 0.65 or zf0 < -0.4 else rng.uniform(-0.46, zf0 - 0.01)
            yy = yb + 0.003; r_ = min(rng.uniform(0.012, 0.045), x1 - cx - 0.01, cx - x0 - 0.01); a0 = rng.random() * 6.28
            pts = [(cx + r_ * math.cos(a0 + k * 2.2) * rng.uniform(0.5, 1.3), yy, cz + r_ * math.sin(a0 + k * 2.2) * rng.uniform(0.5, 1.3)) for k in range(3)]
            m.tri(SC, pts[0], pts[2], pts[1]); m.tri(SC, pts[0], pts[1], pts[2])
    extras = dict(extras, art="schaufenster", lage=lage, raster=[w, h], breite_m=w, hoehe_m=h)
    return name, m, extras


def lauf():
    os.makedirs(OUT, exist_ok=True); n = 0
    for mat in ("alu_silber", "alu_anthrazit"):
        for (w, h) in GROESSEN:
            for lg in (("mitte", "vorn", "hinten") if (w, h) in ((3, 3), (5, 3)) else ("alt", "mitte", "vorn", "hinten")):
              for z in F.ZUSTAENDE:
                if lg != "alt" and z not in ("heil", "gesprungen", "zerbrochen"): continue
                name, m, extras = bauen(mat, w, h, z, lg)
                os.environ["LS_COLNAME"] = "-colonly"
                r = write_glb(os.path.join(OUT, name + ".glb"), name, m, extras=extras); n += 1
                print(r["name"], r["dreiecke"], "Dreiecke", round(r["bytes"] / 1e3), "KB", flush=True)
    print(n, "Schaufenster")


if __name__ == "__main__":
    lauf()
