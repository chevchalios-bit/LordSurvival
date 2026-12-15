"""P13: Radleuchter, Peitschenlaterne, Kaefigleuchte, Sicherheitsleuchte als Eigenbau nach Lampenregel (Lord 15.12.): durchsichtiger verschmutzter Schirm, Birne/Roehre sichtbar."""
import sys, os, math
sys.argv = [sys.argv[0]]
import numpy as np
from glbbau import Mat, Mesh, write_glb
import p2_ausstattung as p2
from p2_ausstattung import ST, LGEH as ST_GRAU, GLAS_LAMPE, BIRNE, FASSUNG, ROEHRE, fertig
import p1_vordach_stuetzen as p1
OUT = r"I:\LordSurvival\_neue_bloecke\welle29_leuchten2\glb"; p2.OUT = OUT
ST_ROST = p1.ST_ROST
KETTE = ST_ROST


def kette(m, a, b, r=0.008):
    a = np.array(a, float); b = np.array(b, float); n = max(2, int(np.linalg.norm(b - a) / 0.045))
    for i in range(n):
        p0 = a + (b - a) * i / n; p1_ = a + (b - a) * (i + 0.62) / n
        m.tube(KETTE, p0, p1_, r * (1.0 if i % 2 == 0 else 1.5), segs=5, col=False)


def birne_d(m, p, d, h=0.12, r=0.035):
    d = np.array(d, float); d /= np.linalg.norm(d); p = np.array(p, float)
    m.tube(FASSUNG, p, p + d * 0.035, 0.017, segs=8, col=False)
    m.tube(BIRNE, p + d * 0.035, p + d * h, 0.017, segs=10, col=False, r1=r)
    m.tube(BIRNE, p + d * h, p + d * (h + 0.012), r, segs=10, col=False, r1=0.004)


def radleuchter(name, zustand="intakt"):
    m = Mesh(); R = 0.80; n = 12; hub = (0, 1.34, 0)
    for k in range(24):
        a0, a1 = 2 * math.pi * k / 24, 2 * math.pi * (k + 1) / 24
        m.tube(ST_GRAU, (R * math.cos(a0), 0.12, R * math.sin(a0)), (R * math.cos(a1), 0.12, R * math.sin(a1)), 0.022, segs=8, col=False)
    for k in range(4):
        a = k * math.pi / 2
        kette(m, (R * math.cos(a), 0.14, R * math.sin(a)), hub)
    m.tube(ST_GRAU, (0, 1.30, 0), (0, 1.34, 0), 0.05, segs=12, col=False)
    for k in range(n):
        a = 2 * math.pi * (k + 0.5) / n; x, z = R * math.cos(a), R * math.sin(a)
        if zustand == "zerbrochen" and k % 3 == 1: continue
        m.tube(FASSUNG, (x, 0.12, z), (x, 0.17, z), 0.045, segs=10, col=False)
        if zustand == "intakt" or k % 2 == 0:
            birne_d(m, (x, 0.17, z), (0, 1, 0), h=0.10, r=0.03)
            m.tube(GLAS_LAMPE, (x, 0.17, z), (x, 0.36, z), 0.052, segs=10, col=False, r1=0.04)
        else:
            m.tube(GLAS_LAMPE, (x, 0.17, z), (x + 0.03, 0.24, z), 0.05, segs=7, col=False, r1=0.03)
    m.cols.append(("box", (-0.8, 0.8, 0.12, 0.2, -0.8, 0.8)))
    fertig(name, m)


def peitsche(name, zustand="intakt"):
    m = Mesh()
    m.box(ST_GRAU, -0.2, 0.2, 0.0, 0.05, -0.2, 0.2, ch=0.01)
    m.tube(ST, (0, 0.05, 0), (0, 3.6, 0), 0.07, segs=16, r1=0.045)
    for k in range(10):
        t = k / 10.0; t2 = (k + 1) / 10.0
        f = lambda t: (0, 3.6 + 0.35 * math.sin(t * math.pi / 2), 1.25 * (1 - math.cos(t * math.pi / 2)) + 0.0)
        m.tube(ST, f(t), f(t2), 0.045 - 0.012 * t, segs=10, col=(k < 3))
    hx = (0, 3.93, 1.25)
    m.box(ST_GRAU, -0.17, 0.17, 3.86, 3.99, 1.0, 1.6, ch=0.015, col=False)
    m.box(ST_GRAU, -0.17, 0.17, 3.66, 3.88, 1.0, 1.02, ch=0.0, col=False); m.box(ST_GRAU, -0.17, 0.17, 3.66, 3.88, 1.58, 1.6, ch=0.0, col=False)
    for sx in (-0.17, 0.17): m.box(ST_GRAU, sx - 0.01 if sx < 0 else sx - 0.01, sx + 0.01, 3.66, 3.88, 1.0, 1.6, ch=0.0, col=False)
    m.tube(FASSUNG, (0, 3.86, 1.3), (0, 3.82, 1.3), 0.02, segs=8, col=False)
    if zustand == "intakt":
        birne_d(m, (0, 3.82, 1.3), (0, -1, 0), h=0.14, r=0.045)
        m.box(GLAS_LAMPE, -0.16, 0.16, 3.62, 3.86, 1.02, 1.58, ch=0.0, col=False)
    else:
        for k in range(3): m.box(GLAS_LAMPE, -0.15 + 0.1 * k, -0.08 + 0.1 * k, 3.66 + 0.05 * (k % 2), 3.86, 1.02, 1.06 + 0.02 * k, ch=0.0, col=False)
    fertig(name, m)


def kaefig(name, zustand="intakt"):
    m = Mesh()
    m.box(ST_GRAU, -0.60, 0.60, 0.20, 0.215, -0.20, 0.20, ch=0.004)
    for z in (-0.2, 0.2): m.box(ST_GRAU, -0.60, 0.60, 0.20, 0.34, z - 0.006, z + 0.006, ch=0.0, col=False)
    for x in (-0.6, 0.6): m.box(ST_GRAU, x - 0.006, x + 0.006, 0.20, 0.34, -0.2, 0.2, ch=0.0, col=False)
    for sx in (-0.52, 0.52):
        for tz in (-0.08, 0.08): m.box(FASSUNG, sx - 0.012, sx + 0.012, 0.215, 0.255, tz - 0.012, tz + 0.012, ch=0.0, col=False)
    for tz in (-0.08, 0.08):
        if zustand == "intakt" or tz < 0: m.tube(ROEHRE, (-0.52, 0.245, tz), (0.52, 0.245, tz), 0.014, segs=8, col=False)
    if zustand == "intakt": m.box(GLAS_LAMPE, -0.58, 0.58, 0.20, 0.33, -0.18, 0.18, ch=0.0, col=False)
    else:
        for k, x in enumerate((-0.5, -0.1, 0.3)): m.box(GLAS_LAMPE, x, x + 0.08, 0.20, 0.215, -0.17, -0.08 + 0.1 * k, ch=0.0, col=False)
    for x in np.arange(-0.58, 0.59, 0.12):
        if zustand != "intakt" and abs(x) < 0.2: continue
        pts = [(x, 0.2, -0.19), (x, 0.355, -0.19), (x, 0.355, 0.19), (x, 0.2, 0.19)]
        for a, b in zip(pts[:-1], pts[1:]): m.tube(ST, a, b, 0.0045, segs=5, col=False)
    for z in (-0.19, 0.0, 0.19): m.tube(ST, (-0.6, 0.355, z), (0.6, 0.355, z), 0.0055, segs=5, col=False)
    for sx in (-0.5, 0.5): kette(m, (sx, 0.355, 0.0), (sx, 0.90, 0.0), r=0.006); m.box(ST_GRAU, sx - 0.05, sx + 0.05, 0.9, 0.917, -0.04, 0.04, ch=0.003, col=False)
    m.cols.append(("box", (-0.6, 0.6, 0.2, 0.36, -0.2, 0.2)))
    fertig(name, m)


def sicherheit(name, zustand="intakt"):
    m = Mesh(); z0 = 0.03
    m.box(ST_GRAU, -0.14, 0.14, 0.04, 0.50, 0.0, z0, ch=0.006)
    m.tube(ST_GRAU, (0, 0.27, z0), (0, 0.27, 0.09), 0.14, segs=24)
    m.tube(FASSUNG, (0, 0.27, 0.09), (0, 0.27, 0.12), 0.02, segs=8, col=False)
    if zustand == "intakt":
        birne_d(m, (0, 0.27, 0.09), (0, 0, 1), h=0.14, r=0.045)
        m.tube(GLAS_LAMPE, (0, 0.27, 0.09), (0, 0.27, 0.30), 0.135, segs=24, col=False, r1=0.095)
        m.tube(GLAS_LAMPE, (0, 0.27, 0.30), (0, 0.27, 0.31), 0.095, segs=24, col=False, r1=0.0)
    else:
        m.tube(GLAS_LAMPE, (0.04, 0.2, 0.09), (0.06, 0.22, 0.16), 0.05, segs=6, col=False, r1=0.03)
    for k in range(4):
        a = k * math.pi / 2 + math.pi / 4; c, s = math.cos(a), math.sin(a)
        m.tube(ST_GRAU, (0.145 * c, 0.27 + 0.145 * s, 0.09), (0.10 * c, 0.27 + 0.10 * s, 0.33), 0.007, segs=6, col=False)
    for zz, r in ((0.21, 0.125), (0.33, 0.085)):
        for k in range(16):
            a0, a1 = 2 * math.pi * k / 16, 2 * math.pi * (k + 1) / 16
            m.tube(ST_GRAU, (r * math.cos(a0), 0.27 + r * math.sin(a0), zz), (r * math.cos(a1), 0.27 + r * math.sin(a1), zz), 0.006, segs=5, col=False)
    m.box(ST_GRAU, -0.15, 0.15, 0.43, 0.46, z0, 0.2, ch=0.004, col=False)       # Schirm oben
    fertig(name, m)


radleuchter("ls_block_kirche_radleuchter_2x2"); radleuchter("ls_block_kirche_radleuchter_2x2_zerbrochen", "zerbrochen")
peitsche("ls_block_strassenlaterne_peitsche_1x4"); peitsche("ls_block_strassenlaterne_peitsche_1x4_zerbrochen", "zerbrochen")
kaefig("ls_block_kaefigleuchte_industrie_1x1"); kaefig("ls_block_kaefigleuchte_industrie_1x1_zerbrochen", "zerbrochen")
sicherheit("ls_block_sicherheitsleuchte_wand_1x1"); sicherheit("ls_block_sicherheitsleuchte_wand_1x1_zerbrochen", "zerbrochen")
