"""Paket P9 (Block-Bauer 15.12.2026): Tankstellen-Spezial TK-04/07/08/10/13, TKx-01/02/08/09/10/13/15/16/17/18/24 (Landtank, Zapfhaus).
Konvention wie P1-P8. Aufruf: python p9_tankstelle.py [ausgabeordner]"""
import math, sys, os, json
import numpy as np
from glbbau import Mat, Mesh, write_glb
import p8_fabersatz as p8
import p7_familien as p7
from p7_familien import farbe, CHROM, HOLZ, BETON, GLAS, KABEL, ST, ST_GRAU, DICHT, rot_x, rot_y, rot_z, alles
import p2_ausstattung as p2
OUT = next((a for a in sys.argv[1:] if os.sep in a or "/" in a), r"I:\LordSurvival\_neue_bloecke\welle19_p9_tankstelle\glb")
p7.OUT = OUT
fertig = p7.fertig; log = p7.log
GELB = farbe("ls_markierung_gelb", (210, 170, 30), rough=0.6, seed=51)
SCHWARZ = farbe("ls_kunststoff_schwarz", (35, 35, 38), rough=0.6, seed=52)
ROT = farbe("ls_lack_rot", (150, 35, 30), rough=0.5, metal=0.4, seed=53)
GRUEN = farbe("ls_lack_gruen", (45, 100, 60), rough=0.5, metal=0.4, seed=54)
BLAU = farbe("ls_lack_blau", (40, 75, 130), rough=0.5, metal=0.4, seed=55)
WEISS = farbe("ls_lack_weiss", (210, 210, 205), rough=0.5, metal=0.3, seed=56)
BRAUN = farbe("ls_lack_braun", (95, 60, 40), rough=0.5, metal=0.3, seed=57)
DISPLAY = farbe("ls_display_dunkel", (25, 40, 40), rough=0.3, seed=58, verw=False)
MARKEN = {"diesel": (SCHWARZ, GELB), "super": (GRUEN, WEISS), "propan": (BLAU, WEISS)}


def fin(m, name, zust, drehpunkt=(0, 0, 0), ang=1.5):
    if zust == "umgestuerzt": m.xform(alles(m), rot_z(ang), drehpunkt); m.auf_boden()
    fertig(name, m)


def alles_(m): return ({k: 0 for k in m.prims}, 0)


def zapfsaeule(name, typ, zust="intakt"):
    k, kappe = MARKEN[typ]; m = Mesh(); W, D, H = 0.6, 0.4, 1.6
    m.box(BETON, -W / 2 - 0.03, W / 2 + 0.03, 0.0, 0.1, -D / 2 - 0.03, D / 2 + 0.03, ch=0.004, col=False)
    m.box(k, -W / 2, W / 2, 0.1, H, -D / 2, D / 2, ch=0.012)
    m.box(kappe, -W / 2 - 0.01, W / 2 + 0.01, H - 0.06, H + 0.1, -D / 2 - 0.01, D / 2 + 0.01, ch=0.01, col=False)
    if zust != "aufgeplatzt":
        m.box(DISPLAY, -0.2, 0.2, 1.15, 1.4, D / 2, D / 2 + 0.01, ch=0.0, col=False)
        m.box(WEISS, -0.2, 0.2, 1.0, 1.1, D / 2, D / 2 + 0.008, ch=0.0, col=False)
    else:
        m.box(DICHT, -0.22, 0.22, 0.3, 1.2, D / 2 - 0.05, D / 2 + 0.01, ch=0.0, col=False)     # offene Front
        m.tube(KABEL, (-0.15, 0.4, D / 2), (0.1, 0.2, D / 2 + 0.2), 0.01, segs=5, col=False)
    m.box(ST_GRAU, W / 2, W / 2 + 0.07, 0.75, 1.0, -0.06, 0.06, ch=0.004, col=False)           # Holster
    m.box(ST_GRAU, -W / 2 - 0.07, -W / 2, 0.75, 1.0, -0.06, 0.06, ch=0.004, col=False)
    m.tube(KABEL, (W / 2 + 0.035, 0.9, 0.0), (W / 2 + 0.2, 0.5, 0.12), 0.015, segs=6, col=False)    # Schlauch
    m.tube(KABEL, (W / 2 + 0.2, 0.5, 0.12), (W / 2 + 0.1, 0.1, 0.2), 0.015, segs=6, col=False)
    m.tube(ST, (W / 2 + 0.035, 0.85, 0.0), (W / 2 + 0.035, 1.0, 0.0), 0.02, segs=6, col=False)    # Zapfpistole im Holster
    fin(m, name, zust, (0.0, 0.0, 0.0), 1.5)


def zapfinsel(name, form):
    m = Mesh()
    L = 2.0
    m.box(BETON, -1.0, 1.0, 0.0, 0.2, -0.5, 0.5, ch=0.01)
    for z in (-0.5, 0.49): m.box(GELB, -1.0, 1.0, 0.14, 0.2, z, z + 0.01, ch=0.0, col=False)
    if form == "ende": m.box(BETON, 0.9, 1.0, 0.2, 0.55, -0.5, 0.5, ch=0.01); m.box(GELB, 0.9, 1.0, 0.2, 0.55, 0.49, 0.5, ch=0.0, col=False)
    if form == "ecke": m.box(BETON, -1.0, 0.0, 0.0, 0.2, 0.5, 1.5, ch=0.01); m.box(GELB, -1.0, 0.0, 0.14, 0.2, 1.49, 1.5, ch=0.0, col=False)
    fertig(name, m)


def waschportal(name, zust="intakt"):
    m = Mesh()   # 5 breit, 4 hoch, 1 tief; Portalrahmen mit Buerstenwalzen
    for x in (-2.4, 2.3): m.box(ST_GRAU, x, x + 0.1, 0.0, 3.9, -0.4, 0.4, ch=0.006)
    m.box(ST_GRAU, -2.5, 2.5, 3.6, 4.0, -0.45, 0.45, ch=0.008)
    for x in (-1.5, 1.5):
        m.tube(BLAU, (x, 0.2, 0.0), (x, 3.4, 0.0), 0.28, segs=14, col=False)
        m.tube(DICHT, (x, 3.4, 0.0), (x, 3.6, 0.0), 0.06, segs=8, col=False)
    m.box(ST_GRAU, -2.0, 2.0, 0.0, 0.08, -0.45, 0.45, ch=0.004, col=False)
    m.box(GELB, -2.4, -2.3, 3.0, 3.6, 0.4, 0.42, ch=0.0, col=False)
    if zust == "verbogen":
        mk = m.mark(); m.xform(alles_(m), rot_z(0.07), (0, 0, 0)); m.auf_boden()
    m.cols.append(("box", (-2.5, 2.5, 3.6, 4.0, -0.45, 0.45)))
    fertig(name, m)


def domschacht(name, zust="zu"):
    m = Mesh()
    m.box(ST_GRAU, -0.5, 0.5, 0.0, 0.03, -0.5, 0.5, ch=0.004)
    if zust == "zu":
        m.box(ST, -0.42, 0.42, 0.03, 0.045, -0.42, 0.42, ch=0.003, col=False)
        for a in range(8): m.tube(ST_GRAU, (math.cos(a * 0.785) * 0.18, 0.045, math.sin(a * 0.785) * 0.18), (math.cos(a * 0.785) * 0.18, 0.06, math.sin(a * 0.785) * 0.18), 0.02, segs=6, col=False)
        m.tube(ST_GRAU, (0, 0.045, 0), (0, 0.07, 0), 0.07, segs=12, col=False)
    else:
        m.tube(DISPLAY, (0, 0.03, 0), (0, 0.032, 0), 0.34, segs=16, col=False)
        mk = m.mark(); m.box(ST, -0.42, 0.42, 0.0, 0.015, -0.42, 0.42, ch=0.003, col=False); m.xform(mk, rot_x(-0.25), (0.5, 0.03, 0.55)); m.auf_boden()
    fertig(name, m)


def luftsaeule(name, zust="intakt"):
    m = Mesh()
    m.box(BETON, -0.25, 0.25, 0.0, 0.1, -0.25, 0.25, ch=0.01, col=False)
    m.box(BLAU, -0.18, 0.18, 0.1, 1.6, -0.14, 0.14, ch=0.01)
    m.box(DISPLAY, -0.12, 0.12, 1.2, 1.45, 0.14, 0.15, ch=0.0, col=False); m.box(WEISS, -0.1, 0.1, 0.9, 1.1, 0.14, 0.15, ch=0.0, col=False)
    m.tube(KABEL, (0.18, 1.0, 0.0), (0.3, 0.6, 0.1), 0.012, segs=5, col=False); m.tube(KABEL, (0.3, 0.6, 0.1), (0.22, 0.2, 0.2), 0.012, segs=5, col=False)
    fin(m, name, zust, (0, 0, 0), 1.5)


def automat(name, art, zust="intakt"):
    m = Mesh()
    farben = {"getraenke": ROT, "snack": GELB, "kaffee": BRAUN, "zigaretten": GRUEN}
    W, H = (0.9, 1.8) if art != "kaffee" else (0.6, 1.0)
    D = 0.8 if art != "kaffee" else 0.5
    h0 = 0.0
    m.box(farben[art], -W / 2, W / 2, 0.0, H, 0.0, D, ch=0.012)
    m.box(DISPLAY, -W / 2 + 0.05, W / 2 - 0.25 if art != "kaffee" else W / 2 - 0.05, H * 0.35, H * 0.88 if art != "kaffee" else H * 0.8, D, D + 0.01, ch=0.0, col=False)
    if art != "kaffee": m.box(ST_GRAU, W / 2 - 0.18, W / 2 - 0.04, H * 0.45, H * 0.8, D, D + 0.02, ch=0.003, col=False)
    m.box(DICHT, -0.2, 0.2, 0.1, 0.3, D, D + 0.01, ch=0.0, col=False)
    if zust == "zerschlagen": m.box(GLAS, -W / 2 + 0.05, -0.05, 0.1, 0.18, D, D + 0.2, ch=0.0, col=False)
    fin(m, name, zust, (0.45, 0, 0), 1.5)


def wc_tuer(name):
    m = Mesh(); sch = p2.schild_mat("ls_wc_motiv", (225, 225, 215), ("WC",), (40, 40, 60), rand=(40, 40, 60), seed=61, W=256, H=256)
    m.box(ST_GRAU, -0.5, 0.5, 0.0, 2.1, -0.05, 0.1, ch=0.004, col=False); m.box(BRAUN, -0.45, 0.45, 0.0, 2.0, 0.0, 0.05, ch=0.01)
    m.box(sch, -0.1, 0.1, 1.5, 1.7, 0.05, 0.055, ch=0.0, col=False); m.box(CHROM, 0.3, 0.4, 0.95, 1.0, 0.05, 0.12, ch=0.003, col=False)
    fertig(name, m)


def wc_waschtisch(name, zust="intakt"):
    m = Mesh()
    m.box(WEISS, -0.3, 0.3, 0.8, 0.88, 0.0, 0.45, ch=0.012); m.box(ST_GRAU, -0.02, 0.02, 0.0, 0.8, 0.12, 0.16, ch=0.0, col=True)
    m.tube(CHROM, (0, 0.88, 0.1), (0, 1.0, 0.1), 0.012, segs=6, col=False); m.box(GLAS, -0.3, 0.3, 1.1, 1.8, 0.0, 0.01, ch=0.0, col=False)
    m.box(CHROM, -0.31, 0.31, 1.08, 1.82, -0.005, 0.0, ch=0.0, col=False)
    if zust == "zerbrochen": m.box(KABEL, -0.3, 0.0, 1.1, 1.8, 0.012, 0.013, ch=0.0, col=False)
    fertig(name, m)


def wc_trockner(name):
    m = Mesh(); m.box(WEISS, -0.15, 0.15, 1.1, 1.4, 0.0, 0.2, ch=0.015); m.tube(ST_GRAU, (0, 1.15, 0.2), (0, 1.15, 0.26), 0.05, segs=10, col=False)
    fertig(name, m)


def wc_kabine(name, zust="intakt"):
    m = Mesh()
    m.box(WEISS, -0.5, 0.5, 0.15, 1.9, 0.0, 0.03, ch=0.006); m.box(WEISS, -0.5, -0.47, 0.15, 1.9, 0.0, 2.0, ch=0.006)
    m.box(WEISS, 0.47, 0.5, 0.15, 1.9, 0.0, 2.0, ch=0.006) if zust == "intakt" else None
    m.box(ST_GRAU, -0.5, 0.5, 0.0, 0.15, 0.0, 2.0, ch=0.0, col=False) if False else None
    m.box(WEISS, -0.45, 0.45, 0.0, 0.4, 1.0, 1.6, ch=0.03, col=True)             # WC-Becken
    m.box(WEISS, -0.3, 0.3, 0.4, 0.9, 1.5, 1.6, ch=0.02, col=False)
    fertig(name, m)


def entlueftungsrohr(name, zust="intakt"):
    m = Mesh()
    m.tube(ROT, (0, 0.0, 0), (0, 4.0, 0), 0.04, segs=10); m.tube(ST_GRAU, (0, 3.7, 0), (0, 4.0, 0), 0.07, segs=10, col=False)
    m.box(ST_GRAU, -0.1, 0.1, 0.0, 0.02, -0.1, 0.1, ch=0.003, col=False)
    m.tube(ST_GRAU, (0, 3.95, 0), (0.15, 3.98, 0.0), 0.05, segs=8, col=False)
    if zust == "geknickt": m.xform(alles_(m), rot_z(0.5), (0, 0, 0)); m.auf_boden()
    fertig(name, m)


def gasflaschen_rack(name, zust="voll"):
    m = Mesh()   # 2 x 0,5, 1,6 hoch, Gitterkaefig mit 6 Flaschen
    for x in (-1.0, 0.98): m.box(ST_GRAU, x, x + 0.02, 0.0, 1.6, 0.0, 0.6, ch=0.003, col=False)
    m.box(ST_GRAU, -1.0, 1.0, 1.58, 1.6, 0.0, 0.6, ch=0.003, col=True); m.box(ST_GRAU, -1.0, 1.0, 0.0, 0.05, 0.0, 0.6, ch=0.003, col=True)
    for y in (0.4, 0.8, 1.2): m.box(ST_GRAU, -1.0, 1.0, y, y + 0.015, 0.0, 0.02, ch=0.0, col=False)
    for z in (0.0, 0.59): m.box(ST_GRAU, -1.0, 1.0, 0.0, 1.6, z, z + 0.01, ch=0.0, col=False)
    if zust == "voll":
        for i in range(6):
            x = -0.85 + i * 0.34
            m.tube(BLAU, (x, 0.05, 0.3), (x, 0.7, 0.3), 0.15, segs=12, col=False); m.tube(BLAU, (x, 0.7, 0.3), (x, 0.82, 0.3), 0.06, segs=8, col=False)
            m.tube(CHROM, (x, 0.82, 0.3), (x, 0.9, 0.3), 0.03, segs=6, col=False)
    fertig(name, m)


def propantank(name):
    m = Mesh(); m.tube(WEISS, (0, 0.3, 0), (0, 1.5, 0), 0.5, segs=20, col=True)
    for a in range(4): m.box(ST_GRAU, math.cos(a * 1.571) * 0.4 - 0.04, 0.0, math.sin(a * 1.571) * 0.4 - 0.04 + 0 * 1, 0.3, 0.0, 0.0, ch=0.0, col=False) if False else None
    for sx in (-0.35, 0.35):
        for sz in (-0.35, 0.35): m.box(ST_GRAU, sx - 0.04, sx + 0.04, 0.0, 0.32, sz - 0.04, sz + 0.04, ch=0.003, col=False)
    m.tube(ST_GRAU, (0, 1.5, 0), (0, 1.62, 0), 0.12, segs=10, col=False)
    fertig(name, m)


def notaus(name):
    m = Mesh(); m.tube(ST_GRAU, (0, 0.0, 0), (0, 1.4, 0), 0.04, segs=8); m.box(ROT, -0.12, 0.12, 1.3, 1.5, -0.04, 0.06, ch=0.01, col=False)
    m.tube(ROT, (0, 1.4, 0.06), (0, 1.4, 0.1), 0.04, segs=10, col=False); m.box(ST_GRAU, -0.15, 0.15, 0.0, 0.02, -0.15, 0.15, ch=0.003, col=False)
    fertig(name, m)


def feuerloescher_station(name, zust="intakt"):
    m = Mesh()
    m.box(ROT, -0.2, 0.2, 0.6, 1.4, 0.0, 0.25, ch=0.01)
    if zust == "intakt":
        m.tube(ROT, (0, 0.7, 0.12), (0, 1.15, 0.12), 0.075, segs=12, col=False); m.tube(ST_GRAU, (0, 1.15, 0.12), (0, 1.25, 0.12), 0.03, segs=8, col=False)
    m.box(WEISS, -0.15, 0.15, 1.3, 1.38, 0.25, 0.26, ch=0.0, col=False)
    fertig(name, m)


def flutlicht(name, zust="intakt"):
    m = Mesh()
    m.tube(ST_GRAU, (0, 0.0, 0), (0, 6.0, 0), 0.08, segs=10, r1=0.05); m.box(BETON, -0.2, 0.2, 0.0, 0.05, -0.2, 0.2, ch=0.004, col=False)
    m.box(ST_GRAU, -0.45, 0.45, 5.9, 6.0, -0.05, 0.05, ch=0.004, col=False)
    for x in (-0.3, 0.3): m.box(ST_GRAU, x - 0.14, x + 0.14, 5.7, 5.9, 0.0, 0.18, ch=0.008, col=False); m.box(GLAS, x - 0.12, x + 0.12, 5.72, 5.88, 0.18, 0.19, ch=0.0, col=False)
    m.cols.append(("box", (-0.45, 0.45, 5.7, 6.0, -0.05, 0.19)))
    if zust == "geknickt": m.xform(alles_(m), rot_x(-0.9), (0, 3.0, 0)); m.auf_boden()
    fertig(name, m)


def laterne_vordach(name, zust="intakt"):
    m = Mesh(); m.tube(KABEL, (0, 2.6, 0), (0, 2.3, 0), 0.008, segs=5, col=False)
    m.box(ST_GRAU, -0.12, 0.12, 2.0, 2.3, -0.12, 0.12, ch=0.01); m.box(GLAS, -0.1, 0.1, 2.02, 2.28, -0.1, 0.1, ch=0.0, col=False) if zust == "intakt" else None
    fertig(name, m)


def muelleimer(name):
    m = Mesh(); m.tube(ST_GRAU, (0, 0.0, 0), (0, 0.8, 0), 0.22, segs=14, col=True); m.tube(DICHT, (0, 0.8, 0), (0, 0.82, 0), 0.25, segs=14, col=False)
    m.box(KABEL, -0.14, 0.14, 0.6, 0.7, 0.2, 0.225, ch=0.0, col=False)
    fertig(name, m)


def eimer_scheibenwischer(name):
    m = Mesh(); m.tube(BLAU, (0, 0.0, 0), (0, 0.4, 0), 0.2, segs=14, col=True, r1=0.25); m.tube(DISPLAY, (0, 0.39, 0), (0, 0.4, 0), 0.22, segs=14, col=False)
    m.tube(ST_GRAU, (-0.22, 0.4, 0), (0.22, 0.55, 0), 0.008, segs=5, col=False)
    m.tube(DICHT, (0.12, 0.38, 0.0), (0.26, 0.8, 0.0), 0.02, segs=6, col=False)
    fertig(name, m)


def sandbox(name):
    m = Mesh(); m.box(GELB, -0.5, 0.5, 0.0, 0.7, -0.3, 0.3, ch=0.01); m.box(BRAUN, -0.45, 0.45, 0.7, 0.78, -0.25, 0.25, ch=0.01, col=False)
    m.box(WEISS, -0.3, 0.3, 0.3, 0.5, 0.3, 0.305, ch=0.0, col=False)
    fertig(name, m)


def kiosk_fenster(name, zust="zu"):
    m = Mesh()
    m.box(ST_GRAU, -1.0, 1.0, 0.0, 1.0, 0.0, 0.12, ch=0.004, col=False); m.box(ST_GRAU, -1.0, 1.0, 0.0, 0.05, 0.0, 0.12, ch=0.0)
    m.box(ST_GRAU, -1.0, 1.0, 0.95, 1.0, 0.0, 0.12, ch=0.0, col=False); m.box(ST_GRAU, -1.0, -0.95, 0.0, 1.0, 0.0, 0.12, ch=0.0, col=False); m.box(ST_GRAU, 0.95, 1.0, 0.0, 1.0, 0.0, 0.12, ch=0.0, col=False)
    gx = (-0.95, 0.0) if zust == "zu" else (0.0, 0.95)
    m.box(GLAS, gx[0], gx[1], 0.05, 0.95, 0.04, 0.06, ch=0.0, col=False)
    m.box(ST_GRAU, gx[0], gx[1], 0.05, 0.1, 0.03, 0.07, ch=0.0, col=False)
    m.box(ST, -1.0, 1.0, 0.0, 0.08, 0.12, 0.35, ch=0.006, col=False)   # Ausgabe-Ablage
    fertig(name, m)


def zeitungsstaender(name, zust="intakt"):
    m = Mesh(); m.box(ST_GRAU, -0.25, 0.25, 0.0, 1.1, -0.15, 0.15, ch=0.01)
    m.box(GLAS, -0.2, 0.2, 0.6, 1.05, 0.15, 0.16, ch=0.0, col=False); m.box(WEISS, -0.2, 0.2, 0.7, 0.9, 0.16, 0.165, ch=0.0, col=False)
    m.box(DICHT, -0.22, 0.22, 0.4, 0.5, 0.15, 0.18, ch=0.0, col=False)
    fin(m, name, "umgestuerzt" if zust == "umgekippt" else zust, (0.25, 0, 0), 1.5)


def hinweisschild(name, zeilen, bg, fg, seed):
    t = p2.schild_mat("ls_schild_motiv", bg, zeilen, fg, rand=fg, seed=seed, W=384, H=512)
    m = Mesh(); m.box(ST_GRAU, -0.04, 0.04, 0.0, 1.0, -0.04, 0.04, ch=0.004)
    m.box(ST_GRAU, -0.25, 0.25, 0.3, 1.0, 0.04, 0.06, ch=0.005); m.box(t, -0.23, 0.23, 0.32, 0.98, 0.06, 0.062, ch=0.0, col=False)
    fertig(name, m)


def kuehlgeraet(name, art, zust="intakt"):
    m = Mesh()
    if art == "eistruhe":
        m.box(WEISS, -1.0, 1.0, 0.0, 0.9, 0.0, 0.8, ch=0.015); m.box(GLAS, -0.9, 0.9, 0.9, 0.95, 0.05, 0.75, ch=0.0, col=False); m.box(BLAU, -1.0, 1.0, 0.55, 0.7, 0.8, 0.81, ch=0.0, col=False)
    elif art == "tiefkuehl":
        m.box(WEISS, -0.5, 0.5, 0.0, 2.0, 0.0, 0.7, ch=0.015); m.box(GLAS, -0.4, 0.4, 0.2, 1.8, 0.7, 0.71, ch=0.0, col=False)
        for y in (0.6, 1.0, 1.4): m.box(CHROM, -0.4, 0.4, y, y + 0.015, 0.1, 0.7, ch=0.0, col=False)
    else:
        m.box(WEISS, -1.0, 1.0, 0.0, 2.0, 0.0, 0.8, ch=0.015)
        for i in range(2): m.box(GLAS, -0.95 + i * 0.95, -0.05 + i * 0.95, 0.15, 1.9, 0.8, 0.81, ch=0.0, col=False)
        for y in (0.5, 0.9, 1.3, 1.7):
            for x in np.linspace(-0.85, 0.85, 8): m.tube(p8.DOSE[int(abs(x * 10)) % 3], (x, y, 0.4), (x, y + 0.12, 0.4), 0.035, segs=8, col=False)
    if zust == "umgekippt": m.xform(alles_(m), rot_z(1.5), (0, 0, 0)); m.auf_boden()
    fertig(name, m)


def stahltuer_lager(name, zust="zu"):
    m = Mesh()
    m.box(ST_GRAU, -0.55, -0.5, 0.0, 2.1, -0.05, 0.12, ch=0.004); m.box(ST_GRAU, 0.5, 0.55, 0.0, 2.1, -0.05, 0.12, ch=0.004); m.box(ST_GRAU, -0.55, 0.55, 2.05, 2.1, -0.05, 0.12, ch=0.004)
    b = Mesh(); b.box(ST, -0.5, 0.5, 0.02, 2.05, 0.0, 0.05, ch=0.008); b.box(CHROM, 0.35, 0.45, 1.0, 1.05, 0.05, 0.12, ch=0.003, col=False)
    if zust == "zu": from p8_fabersatz import anhaengen as an; an(m, b)
    else: b.xform(alles_(b), rot_y(-1.3), (0, 0, 0)); p2.anhaengen(m, b)
    m.box(BETON, -0.6, 0.6, 0.0, 0.18, 0.12, 0.5, ch=0.008)     # Aussenstufe
    fertig(name, m)


def pakete():
    for t in MARKEN:
        zapfsaeule(f"ls_block_zapfsaeule_{t}_1x2", t); zapfsaeule(f"ls_block_zapfsaeule_{t}_1x2_umgestuerzt", t, "umgestuerzt"); zapfsaeule(f"ls_block_zapfsaeule_{t}_1x2_aufgeplatzt", t, "aufgeplatzt")
    for f in ("gerade", "ecke", "ende"): zapfinsel(f"ls_block_zapfinsel_sockel_2x1" + ("" if f == "gerade" else "_" + f), f)
    waschportal("ls_block_waschanlage_portal_5x4"); waschportal("ls_block_waschanlage_portal_5x4_verbogen", "verbogen")
    domschacht("ls_block_domschacht_deckel_1x1"); domschacht("ls_block_domschacht_deckel_1x1_offen", "offen")
    luftsaeule("ls_block_luftdruck_saeule_1x1"); luftsaeule("ls_block_luftdruck_saeule_1x1_umgestuerzt", "umgestuerzt")
    for a in ("getraenke", "snack", "kaffee", "zigaretten"):
        n = {"getraenke": "automat_getraenke_1x2", "snack": "automat_snack_1x2", "kaffee": "automat_kaffee_1x1", "zigaretten": "zigaretten_automat_1x2"}[a]
        automat(f"ls_block_{n}", a); automat(f"ls_block_{n}_zerschlagen", a, "zerschlagen"); automat(f"ls_block_{n}_umgestuerzt", a, "umgestuerzt")
    wc_tuer("ls_block_wc_tuer_beschildert_1x2"); wc_waschtisch("ls_block_wc_spiegel_waschtisch_1x1"); wc_waschtisch("ls_block_wc_spiegel_waschtisch_1x1_zerbrochen", "zerbrochen")
    wc_trockner("ls_block_wc_trockner_1x1"); wc_kabine("ls_block_wc_kabine_1x2")
    entlueftungsrohr("ls_block_entlueftungsrohr_tank_1x4"); entlueftungsrohr("ls_block_entlueftungsrohr_tank_1x4_geknickt", "geknickt")
    gasflaschen_rack("ls_block_gasflaschen_rack_2x1"); gasflaschen_rack("ls_block_gasflaschen_rack_2x1_leer", "leer"); propantank("ls_block_propan_tank_stehend_1x2")
    notaus("ls_block_notaus_saeule_1x1"); feuerloescher_station("ls_block_feuerloescher_station_1x1"); feuerloescher_station("ls_block_feuerloescher_station_1x1_leer", "leer")
    flutlicht("ls_block_flutlicht_mast_1x6"); flutlicht("ls_block_flutlicht_mast_1x6_geknickt", "geknickt")
    laterne_vordach("ls_block_laterne_vordach_1x1"); laterne_vordach("ls_block_laterne_vordach_1x1_zerbrochen", "zerbrochen")
    muelleimer("ls_block_muelleimer_zapfinsel_1x1"); eimer_scheibenwischer("ls_block_scheibenwaescher_eimer_1x1"); sandbox("ls_block_sandbox_streu_1x1")
    kiosk_fenster("ls_block_kiosk_schiebefenster_2x1"); kiosk_fenster("ls_block_kiosk_schiebefenster_2x1_offen", "offen")
    zeitungsstaender("ls_block_zeitungsstaender_1x1"); zeitungsstaender("ls_block_zeitungsstaender_1x1_umgekippt", "umgekippt")
    for nm, zl, bg, fg in (("rauchen_verboten", ("RAUCHEN", "VERBOTEN"), (225, 225, 215), (160, 30, 30)), ("motor_aus", ("MOTOR", "AUS"), (215, 175, 40), (30, 30, 30)),
                           ("einfahrt", ("EINFAHRT",), (40, 80, 130), (240, 240, 235)), ("ausfahrt", ("AUSFAHRT",), (40, 100, 60), (240, 240, 235)),
                           ("hausnummer", ("17",), (40, 80, 130), (240, 240, 235)), ("24h", ("24 H", "OFFEN"), (150, 40, 35), (240, 235, 225))):
        hinweisschild(f"ls_block_schild_hinweis_{nm}_1x1", zl, bg, fg, len(nm))
    kuehlgeraet("ls_block_eistruhe_2x1", "eistruhe"); kuehlgeraet("ls_block_tiefkuehl_1x2", "tiefkuehl"); kuehlgeraet("ls_block_kuehltheke_wand_getraenke_2x2", "kuehltheke")
    kuehlgeraet("ls_block_kuehltheke_wand_getraenke_2x2_umgekippt", "kuehltheke", "umgekippt")
    stahltuer_lager("ls_block_stahltuer_lager_1x2"); stahltuer_lager("ls_block_stahltuer_lager_1x2_offen", "offen")


if __name__ == "__main__":
    os.makedirs(OUT, exist_ok=True)
    pakete()
    json.dump(log, open(os.path.join(os.path.dirname(OUT), "bauprotokoll_P9.json"), "w", encoding="utf-8"), indent=1)
    print(len(log), "Bloecke,", round(sum(r["bytes"] for r in log) / 1e6, 1), "MB")
