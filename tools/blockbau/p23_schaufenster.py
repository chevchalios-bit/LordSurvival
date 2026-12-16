"""P23 Schaufenster (Block-Bauer 16.12.2026): Alu-Schaufenster fuer Tankstelle/Laden und Stahlsprossen-Werkstattfenster, je 6 Zustaende.
Aufruf: python p23_schaufenster.py [ausgabeordner]
ID: ls_block_schaufenster_<alu_silber|alu_anthrazit>_<w>x2[_<zustand>]   (Brüstungspaneel 0,4 m + Glas, Riegel bei 1,55 m)
    ls_block_fenster_werkstatt_stahl_<w>x1[_<zustand>]                    (Stahlsprossen 0,25 x 0,33 m, Drahtglas-Optik)
Alle statisch (feste Verglasung), Kollision '-colonly'. Front +Z, Ursprung unten Mitte."""
import os, sys, math, zlib
import numpy as np
sys.argv = [sys.argv[0]] + sys.argv[1:]
import p22_fenster as P
from glbbau import write_glb, Mesh
import cc0mat as C

OUT = sys.argv[1] if len(sys.argv) > 1 else r"E:\LordSurvival\_arbeit\wsf2"
P.OUT = OUT
ZUST = P.ZUSTAENDE


def mats(art, zust):
    verw = zust != "heil"
    M = P.mats("pvc", zust)
    if art.startswith("alu"):
        base = (184, 188, 192) if art == "alu_silber" else (62, 66, 72)
        if verw: base = tuple(int(c * 0.82) for c in base)
        M["RAHMEN"] = C.flach(base, "ls_alu_%s%s" % (art[4:], "_v" if verw else ""), 0.38 if not verw else 0.55, 0.85)
        M["PANEEL"] = C.flach((150, 154, 158) if art == "alu_silber" else (48, 52, 58), "ls_alupaneel_%s%s" % (art[4:], "_v" if verw else ""), 0.5, 0.6)
    else:
        M["RAHMEN"] = C.flach((70, 82, 74) if not verw else (92, 78, 62), "ls_stahlsprosse%s" % ("_rost" if verw else ""), 0.5, 0.7)
    return M


def bauen(art, w, zust):
    alu = art.startswith("alu")
    h = 2.0 if alu else 1.0
    name = ("ls_block_schaufenster_%s_%dx2" % (art, w)) if alu else ("ls_block_fenster_werkstatt_stahl_%dx1" % w)
    if zust != "heil": name += "_" + zust
    rng = np.random.default_rng(zlib.crc32(name.encode()) & 0xFFFFFFF)
    M = mats(art, zust); m = Mesh()
    x0, x1 = -w / 2, w / 2; y0, y1 = P.YS, h
    fw = 0.06 if alu else 0.045
    m.box(M["SILL"], x0 - 0.02, x1 + 0.02, 0.0, P.YS, -0.07, 0.14, ch=0.004)
    P.rahmen(m, M, x0, x1, y0, y1, fw, rng, ausriss=(zust == "ausgerissen"))
    ix0, ix1, iy0, iy1 = x0 + fw, x1 - fw, y0 + fw, y1 - fw
    gy0 = iy0
    kaputt = zust in ("zerbrochen", "zugenagelt", "ausgerissen")
    if alu:
        gy0 = iy0 + 0.4
        m.box(M["PANEEL"], ix0, ix1, iy0, gy0, -0.03, 0.035, ch=0.004)
        m.box(M["RAHMEN"], ix0, ix1, gy0 - 0.02, gy0 + 0.03, -0.05, 0.05, ch=0.003)
        ym = 1.55
        m.box(M["RAHMEN"], ix0, ix1, ym - 0.025, ym + 0.025, -0.05, 0.05, ch=0.003)
        n = max(1, round(w / 1.0))
        for i in range(1, n):
            xx = ix0 + (ix1 - ix0) * i / n
            m.box(M["RAHMEN"], xx - 0.03, xx + 0.03, gy0, iy1, -0.055, 0.055, ch=0.003)
    else:
        nx = max(3, round((ix1 - ix0) / 0.33)); ny = 4
        for i in range(1, nx):
            xx = ix0 + (ix1 - ix0) * i / nx
            m.box(M["RAHMEN"], xx - 0.011, xx + 0.011, iy0, iy1, -0.02, 0.03, ch=0.002, col=False)
        for j in range(1, ny):
            yy = iy0 + (iy1 - iy0) * j / ny
            m.box(M["RAHMEN"], ix0, ix1, yy - 0.011, yy + 0.011, -0.02, 0.03, ch=0.002, col=False)
    if not kaputt:
        m.box(M["GLAS"], ix0 + 0.004, ix1 - 0.004, gy0 + 0.004, iy1 - 0.004, 0.003, 0.009, ch=0.0)
    if zust == "gesprungen": P.risse(m, M, ix0 + 0.02, ix1 - 0.02, gy0 + 0.02, iy1 - 0.02, rng)
    if kaputt: P.scherben(m, M, ix0, ix1, gy0, iy1, rng, dichte=1.3 if zust != "zugenagelt" else 0.6)
    if zust == "zugenagelt": P.bretter(m, M, x0, x1, y0, y1, rng, n=5 if alu else 3)
    extras = dict(art="schaufenster" if alu else "werkstattfenster", material=art, breite_m=w, hoehe_m=h, zustand=zust, zerstoerbar=True)
    return name, m, extras


def schreiben(art, w, zust):
    name, m, extras = bauen(art, w, zust)
    os.environ["LS_COLNAME"] = "-colonly"
    return write_glb(os.path.join(OUT, name + ".glb"), name, m, extras=extras)


if __name__ == "__main__":
    os.makedirs(OUT, exist_ok=True); n = 0
    for art, ws in (("alu_silber", (2, 3)), ("alu_anthrazit", (2, 3)), ("werkstatt_stahl", (2, 3))):
        for w in ws:
            for z in ZUST:
                r = schreiben(art, w, z); n += 1
                print(r["name"], r["dreiecke"], r["bytes"] // 1000, "KB", flush=True)
    print(n, "Modelle")
