#!/usr/bin/env python3
"""P20 Boden-Familie (Familie 18): 1 x 1 m, Oberkante y = 0,12 m. Arten: asphalt, pflaster, schotter, bordstein_gerade, bordstein_ecke, bordstein_abgesenkt, gully.
Zustaende: heil, verwittert, ueberwuchert, beschaedigt, zerstoert. Aufruf: python p20_boden.py [ausgabeordner]"""
import sys, os, math, zlib
import numpy as np
from glbbau import Mesh, write_glb
import p2_ausstattung as p2
import cc0mat as C

OUT = next((a for a in sys.argv[1:] if os.sep in a or "/" in a), r"I:\LordSurvival\_neue_bloecke\welle36_boden\glb")
os.makedirs(OUT, exist_ok=True)
LOG = []
ZUST = ["heil", "verwittert", "ueberwuchert", "beschaedigt", "zerstoert"]
H = 0.12


def fertig(name, m):
    r = write_glb(os.path.join(OUT, name + ".glb"), name, m); LOG.append(r); print(r["name"], r["dreiecke"], flush=True)


def mats(z):
    v = "verwittert" if z != "heil" else "heil"
    return dict(
        ASP=C.mat("Asphalt033", 1.5, v, None, name="ls_boden_asphalt_" + v, strength=0.7),
        PFL=C.mat("PavingStones150", 1.0, v, None, name="ls_boden_pflaster_" + v, strength=0.7),
        SCH=C.mat("Ground110", 1.5, v, (150, 148, 146), name="ls_boden_schotter_" + v, strength=0.5),
        ERDE=C.mat("Ground110", 1.5, "heil", (90, 88, 86), name="ls_boden_erde"),
        BORD=C.mat("Granite002A", 1.0, v, (150, 148, 144), name="ls_boden_bord_" + v, strength=0.6),
        GITT=C.mat("Metal063", 0.5, v, (90, 94, 98), name="ls_boden_gully_" + v, strength=0.8),
        DUNKEL=C.flach((18, 18, 20), "ls_boden_tiefe", 0.9),
        GRAS=C.flach((78, 102, 46), "ls_boden_gras", 0.9),
        RISS=C.flach((20, 19, 18), "ls_boden_riss", 0.9),
        FLICK=C.mat("Road012A", 1.5, v, (60, 60, 62), name="ls_boden_flicken_" + v),
    )


def risse(m, M, rng, n, zoff=0.0):
    for k in range(n):
        px, pz, a = -0.4 + 0.8 * rng.random(), -0.4 + 0.8 * rng.random(), rng.random() * 6.28
        for s in range(7):
            a += rng.normal(0, 0.5); L = 0.08; qx, qz = px + math.cos(a) * L, pz + math.sin(a) * L
            if abs(qx) > 0.49 or abs(qz) > 0.49: break
            mk = m.mark(); m.box(M["RISS"], -L / 2, L / 2, 0, 0.002, -0.004, 0.004, ch=0.0, col=False)
            m.xform(mk, p2.rot_y(-a), ((px + qx) / 2, H + 0.0005 + zoff, (pz + qz) / 2)); px, pz = qx, qz


def gras(m, M, rng, n):
    for k in range(n):
        x, zz = -0.47 + 0.94 * rng.random(), -0.47 + 0.94 * rng.random()
        for b in range(3):
            mk = m.mark(); m.box(M["GRAS"], -0.004, 0.004, 0, 0.1 + 0.12 * rng.random(), -0.0015, 0.0015, ch=0.0, col=False)
            m.xform(mk, p2.rot_z(rng.normal(0, 0.4)) @ p2.rot_y(rng.random() * 6), (x, H - 0.01, zz))


def schlagloch(m, M, rng, cx, cz, r):
    # Loch: dunkle Mulde mit Kragen aus Bruchstuecken (Asphalt ausgespart ueber excl)
    m.box(M["DUNKEL"], cx - r, cx + r, H - 0.09, H - 0.08, cz - r, cz + r, ch=0.0, col=False)
    for k in range(7):
        a = k / 7 * 6.28; bx, bz = cx + math.cos(a) * r * 1.05, cz + math.sin(a) * r * 1.05
        mk = m.mark(); m.box(M["ASP"], -0.05, 0.05, 0, 0.05 + 0.03 * rng.random(), -0.04, 0.04, ch=0.01, col=False)
        m.xform(mk, p2.rot_y(rng.random() * 3), (bx, H - 0.04, bz))


def boden(art, z):
    nm = f"ls_block_boden_{art}_1x1" + ("" if z == "heil" else "_" + z)
    rng = np.random.default_rng(zlib.crc32(nm.encode()) & 0xFFFFFFF)
    M = mats(z); m = Mesh()
    hole = None
    if z in ("beschaedigt", "zerstoert"):
        r = 0.16 if z == "beschaedigt" else 0.3
        hole = (-0.15 + 0.3 * rng.random(), -0.15 + 0.3 * rng.random(), r)
    if art in ("asphalt", "schotter"):
        mt = M["ASP"] if art == "asphalt" else M["SCH"]
        m.box(M["ERDE"], -0.5, 0.5, 0, 0.06, -0.5, 0.5, ch=0.0)
        if hole:
            cx, cz, r = hole
            m.box(mt, -0.5, 0.5, 0.06, H, -0.5, cz - r, ch=0.0); m.box(mt, -0.5, 0.5, 0.06, H, cz + r, 0.5, ch=0.0)
            m.box(mt, -0.5, cx - r, 0.06, H, cz - r, cz + r, ch=0.0); m.box(mt, cx + r, 0.5, 0.06, H, cz - r, cz + r, ch=0.0)
            schlagloch(m, M, rng, cx, cz, r)
        else:
            m.box(mt, -0.5, 0.5, 0.06, H, -0.5, 0.5, ch=0.0)
        if art == "asphalt":
            if z in ("verwittert", "ueberwuchert"): risse(m, M, rng, 2)
            if z in ("beschaedigt", "zerstoert"): risse(m, M, rng, 4)
            if z != "heil" and rng.random() < 0.7:    # Flicken
                fx, fz = -0.25 + 0.5 * rng.random(), -0.25 + 0.5 * rng.random()
                if not hole or abs(fx - hole[0]) > 0.4:
                    m.box(M["FLICK"], fx - 0.22, fx + 0.22, H, H + 0.006, fz - 0.15, fz + 0.15, ch=0.003, col=False)
        else:
            for k in range(30):
                x, zz = -0.47 + 0.94 * rng.random(), -0.47 + 0.94 * rng.random(); s = 0.02 + 0.03 * rng.random()
                if hole and math.hypot(x - hole[0], zz - hole[1]) < hole[2]: continue
                mk = m.mark(); m.box(mt, -s, s, 0, s * 1.2, -s, s, ch=0.01, col=False); m.xform(mk, p2.rot_y(rng.random() * 3), (x, H - 0.01, zz))
    elif art == "pflaster":
        m.box(M["ERDE"], -0.5, 0.5, 0, 0.07, -0.5, 0.5, ch=0.0)
        n = 8; c = 1.0 / n
        for i in range(n):
            for j in range(n):
                off = 0.5 * c if j % 2 else 0.0
                x0 = -0.5 + i * c + off; x1 = x0 + c - 0.008
                if x1 > 0.5: x1 = 0.5
                if x0 >= 0.5 or x1 - x0 < 0.03: continue
                zc = -0.5 + j * c
                if hole and math.hypot((x0 + x1) / 2 - hole[0], zc + c / 2 - hole[1]) < hole[2] * 1.1: continue
                if z == "beschaedigt" and rng.random() < 0.08: continue
                h = H - 0.012 * rng.random() - (0.02 * rng.random() if z != "heil" else 0)
                mk = m.mark(); m.box(M["PFL"], x0, x1, 0.07, h, zc + 0.004, zc + c - 0.004, ch=0.012, col=False)
                if z in ("verwittert", "ueberwuchert", "beschaedigt", "zerstoert") and rng.random() < 0.2:
                    m.xform(mk, p2.rot_x(rng.normal(0, 0.05)), (0, 0, 0))
        m.box(M["PFL"], -0.5, 0.5, 0.0, 0.1, -0.5, 0.5, ch=0.0)     # Tragschicht/Kollision
        if hole:
            schlagloch(m, M, rng, hole[0], hole[1], hole[2] * 0.8)
    elif art.startswith("bordstein"):
        m.box(M["ERDE"], -0.5, 0.5, 0, 0.1, -0.5, 0.5, ch=0.0)
        ab = art.endswith("abgesenkt")
        hh = 0.26 if not ab else 0.14
        if art.endswith("ecke"):
            for (a, b, c0, c1) in ((-0.5, 0.5, 0.35, 0.5), (0.35, 0.5, -0.5, 0.35)):
                m.box(M["BORD"], a, b, 0.0, hh, c0, c1, ch=0.012)
        else:
            m.box(M["BORD"], -0.5, 0.5, 0.0, hh, 0.35, 0.5, ch=0.012)
        m.box(M["PFL"], -0.5, 0.5, 0.1, 0.12, -0.5, 0.35, ch=0.0, col=False) if False else None
        m.box(M["ASP"], -0.5, 0.5, 0.1, 0.12, -0.5, 0.35, ch=0.0)
        if z in ("beschaedigt", "zerstoert"):
            # Eckabbruch
            mk = m.mark(); m.box(M["BORD"], -0.08, 0.08, 0, 0.1, -0.06, 0.06, ch=0.012, col=False); m.xform(mk, p2.rot_y(0.5), (-0.3, 0.0, 0.2))
            risse(m, M, rng, 2, zoff=0.0)
    elif art == "gully":
        m.box(M["ERDE"], -0.5, 0.5, 0, 0.06, -0.5, 0.5, ch=0.0)
        m.box(M["ASP"], -0.5, -0.25, 0.06, H, -0.5, 0.5, ch=0.0); m.box(M["ASP"], 0.25, 0.5, 0.06, H, -0.5, 0.5, ch=0.0)
        m.box(M["ASP"], -0.25, 0.25, 0.06, H, -0.5, -0.25, ch=0.0); m.box(M["ASP"], -0.25, 0.25, 0.06, H, 0.25, 0.5, ch=0.0)
        m.box(M["DUNKEL"], -0.25, 0.25, 0.0, 0.07, -0.25, 0.25, ch=0.0, col=False)
        m.box(M["GITT"], -0.27, 0.27, H - 0.03, H, -0.27, -0.23, ch=0.003); m.box(M["GITT"], -0.27, 0.27, H - 0.03, H, 0.23, 0.27, ch=0.003)
        m.box(M["GITT"], -0.27, -0.23, H - 0.03, H, -0.27, 0.27, ch=0.003); m.box(M["GITT"], 0.23, 0.27, H - 0.03, H, -0.27, 0.27, ch=0.003)
        stäbe = 7
        for k in range(stäbe):
            if z == "zerstoert" and k % 2: continue
            x = -0.2 + k * 0.4 / (stäbe - 1)
            m.box(M["GITT"], x - 0.012, x + 0.012, H - 0.03, H - 0.002, -0.25, 0.25, ch=0.002, col=False)
        if z in ("beschaedigt", "zerstoert"):
            mk = m.mark(); m.box(M["GITT"], -0.25, 0.25, 0, 0.02, -0.12, 0.12, ch=0.004, col=False); m.xform(mk, p2.rot_x(0.5), (0.0, H, 0.2))
        risse(m, M, rng, 1) if z != "heil" else None
    if z == "ueberwuchert": gras(m, M, rng, 90)
    elif z == "verwittert": gras(m, M, rng, 14)
    fertig(nm, m)


def main():
    for art in ("asphalt", "pflaster", "schotter", "bordstein_gerade", "bordstein_ecke", "bordstein_abgesenkt", "gully"):
        for z in ZUST: boden(art, z)
    print(len(LOG), "Bloecke")


if __name__ == "__main__":
    main()
