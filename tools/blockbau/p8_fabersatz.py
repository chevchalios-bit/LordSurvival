"""Paket P8 (Block-Bauer 15.12.2026): Fab-Ersatz durch eigene Bloecke (Lord-Regel 15.12.: eigene Bloecke vor Fab-Assets).
Ladenregal-Familie (SM-02/03, TKx-07, TK-11), Werkbank/Werkzeugwagen/Kompressor (WM-01..07, WSx-06/07/10), Faesser/Kanister/Reifen (WM-04..06, WSx-35, RB-02),
Hausnummer und Hauswandleuchte (WS-11, WH-01). Konvention wie P1-P7. Aufruf: python p8_fabersatz.py [ausgabeordner]"""
import math, sys, os, json
import numpy as np
from glbbau import Mat, Mesh, write_glb
import p7_familien as p7
from p7_familien import farbe, CHROM, HOLZ, BETON, GLAS, KABEL, ST, ST_GRAU, DICHT, rot_x, rot_y, rot_z, alles, anhaengen
import p2_ausstattung as p2
OUT = next((a for a in sys.argv[1:] if os.sep in a or "/" in a), r"I:\LordSurvival\_neue_bloecke\welle18_p8_fabersatz\glb")
p7.OUT = OUT
fertig = p7.fertig; log = p7.log

REGAL = farbe("ls_regal_laden_grau", (150, 155, 158), rough=0.55, metal=0.5, seed=21)
REGAL_ROT = farbe("ls_regal_laden_rot", (150, 45, 40), rough=0.55, metal=0.5, seed=22)
BLECH_BLAU = farbe("ls_fass_blau", (35, 70, 130), rough=0.5, metal=0.6, seed=23)
BLECH_ROT = farbe("ls_fass_rot", (150, 40, 32), rough=0.5, metal=0.6, seed=24)
BLECH_GRAU = farbe("ls_fass_grau", (110, 115, 118), rough=0.5, metal=0.6, seed=25)
BLECH_ROST = Mat("ls_fass_rost", "stahl_verzinkt_rostadern", tint=(0.80, 0.45, 0.28), tag="farbe", metal=0.8, rough=0.7)
KAN_GELB = farbe("ls_kanister_gelb", (205, 170, 40), rough=0.5, seed=26)
KAN_ROT = farbe("ls_kanister_rot", (160, 40, 35), rough=0.5, seed=27)
KAN_OLIV = farbe("ls_kanister_oliv", (85, 95, 60), rough=0.5, seed=28)
GUMMI = farbe("ls_gummi_reifen", (30, 30, 32), rough=0.9, seed=29)
DOSE = [farbe("ls_ware_dose_a", (180, 60, 40), seed=31), farbe("ls_ware_dose_b", (200, 170, 60), seed=32), farbe("ls_ware_dose_c", (60, 110, 80), seed=33)]
FLASCHE = [farbe("ls_ware_flasche_a", (60, 120, 60), seed=34), farbe("ls_ware_flasche_b", (70, 90, 140), seed=35), farbe("ls_ware_flasche_c", (170, 140, 80), seed=36)]
KARTON = farbe("ls_ware_karton", (150, 115, 75), seed=37)
EMAILLE_BLAU = p2.schild_mat("ls_hausnummer_motiv", (30, 70, 140), ("12",), (240, 240, 235), rand=(240, 240, 235), seed=41, W=384, H=320)


def torus(m, mat, c, R, r, achse="y", n=24, k=8):
    c = np.asarray(c, float)
    for i in range(n):
        for j in range(k):
            def P(ii, jj):
                a = 2 * math.pi * ii / n; b = 2 * math.pi * jj / k
                if achse == "y": ring = np.array([math.cos(a), 0, math.sin(a)]); up = np.array([0, 1, 0.])
                else: ring = np.array([math.cos(a), math.sin(a), 0]); up = np.array([0, 0, 1.])
                out = ring * math.cos(b) + up * math.sin(b)
                return c + ring * R + out * r, out
            (p00, n00), (p10, _), (p11, _), (p01, _) = P(i, j), P(i + 1, j), P(i + 1, j + 1), P(i, j + 1)
            m.quad(mat, p00, p10, p11, p01, hint=n00)


# ===== Ladenregal-Familie =====
def regal_laden(name, form="gerade", fuell="leer", zust="steht"):
    m = Mesh(); H = 2.0; T = 0.5 if form != "doppelt" else 0.9
    z0, z1 = (0.0, T)
    for x in (-0.495, 0.485): m.box(REGAL, x, x + 0.01, 0.0, H, z0, z1, ch=0.002, col=False)        # Holme
    m.box(REGAL, -0.5, 0.5, 0.0, H, z0, z0 + 0.02, ch=0.002, col=(form != "doppelt"))                 # Rueckwand (Lochblech)
    if form == "doppelt": m.box(REGAL, -0.5, 0.5, 0.0, H, T / 2 - 0.01, T / 2 + 0.01, ch=0.002, col=True)
    for y in (0.12, 0.62, 1.12, 1.62):
        m.box(REGAL, -0.5, 0.5, y, y + 0.025, z0, z1, ch=0.003, col=(y == 0.12))
        m.box(REGAL_ROT, -0.5, 0.5, y + 0.02, y + 0.07, z1 - 0.015, z1, ch=0.0, col=False)           # Preisleiste
    m.box(REGAL, -0.5, 0.5, 1.96, H, z0, z1, ch=0.003, col=False)                                     # Kopfboden
    m.box(DICHT, -0.5, 0.5, 0.0, 0.1, z0, z1, ch=0.0, col=True)                                       # Sockel
    if form == "ende": m.box(REGAL_ROT, 0.5, 0.52, 0.0, H, z0, z1, ch=0.004, col=True)               # Stirnwand
    if fuell != "leer":
        rng = np.random.default_rng(7)
        seiten = (0.0, T / 2 + 0.02) if form == "doppelt" else (0.0,)
        tz = 0.23 if form != "doppelt" else 0.4
        for sz in seiten:
            for y in (0.14, 0.64, 1.14, 1.64):
                for i in range(9):
                    if fuell == "gepluendert" and rng.random() < 0.65: continue
                    x = -0.45 + i * 0.105 + rng.normal(0, 0.006)
                    if fuell in ("dosen", "gepluendert"):
                        mt = DOSE[int(rng.integers(0, 3))]; h = 0.12 + (0.03 if rng.random() < 0.3 else 0); zc = sz + 0.18 + float(rng.random()) * 0.05
                        m.tube(mt, (x, y + 0.02, zc), (x, y + 0.02 + h, zc), 0.038, segs=8, col=False)
                    elif fuell == "flaschen":
                        mt = FLASCHE[int(rng.integers(0, 3))]; zc = sz + 0.2
                        m.tube(mt, (x, y + 0.02, zc), (x, y + 0.26, zc), 0.036, segs=8, col=False); m.tube(mt, (x, y + 0.26, zc), (x, y + 0.34, zc), 0.014, segs=6, col=False)
                    else:   # kartons
                        if i % 3 == 0: m.box(KARTON, x - 0.14, x + 0.14, y + 0.02, y + 0.02 + 0.2 + 0.1 * (i % 2), sz + 0.05, sz + 0.05 + 0.38, ch=0.004, col=False)
    if zust == "umgekippt":
        m.xform(alles(m), rot_z(-1.5), (0.0, 0.0, 0.0)); m.auf_boden()
        mk = m.mark()
    fertig(name, m)


# ===== Werkbank, Werkzeugwagen, Kompressor =====
def werkbank(name, zust="intakt"):
    m = Mesh()   # 2 m breit, 0,7 tief, 0,95 hoch
    for x in (-0.95, 0.9):
        for z in (0.05, 0.62):
            m.box(ST_GRAU, x, x + 0.05, 0.0, 0.88, z, z + 0.05, ch=0.003)
    m.box(ST_GRAU, -0.95, 0.95, 0.18, 0.22, 0.05, 0.67, ch=0.003, col=False)                          # Zwischenboden
    m.box(HOLZ, -1.0, 1.0, 0.88, 0.95, 0.0, 0.72, ch=0.006)                                           # Arbeitsplatte
    m.box(ST_GRAU, -1.0, 1.0, 0.3, 1.5, 0.0, 0.03, ch=0.003, col=False)                               # Rueckwand Lochplatte
    m.box(CHROM, 0.4, 0.7, 0.95, 1.1, 0.2, 0.5, ch=0.004, col=False)                                  # Schraubstock-Block
    m.box(ST, 0.4, 0.7, 1.05, 1.1, 0.5, 0.6, ch=0.003, col=False)
    m.tube(ST_GRAU, (0.55, 1.07, 0.6), (0.55, 1.07, 0.75), 0.012, segs=6, col=False)
    if zust == "verbrannt": m.box(KABEL, -0.9, 0.2, 0.951, 0.955, 0.05, 0.6, ch=0.0, col=False)
    if zust == "umgekippt": m.xform(alles(m), rot_x(1.5), (0, 0.72, 0)); m.auf_boden()
    fertig(name, m)


def werkzeugwagen(name, zust="intakt"):
    m = Mesh()   # 0,7 x 0,45, 0,9 hoch, rot, 5 Schubladen, Raeder
    mt = REGAL_ROT
    m.box(mt, -0.35, 0.35, 0.1, 0.85, 0.0, 0.45, ch=0.006)
    m.box(CHROM, -0.37, 0.37, 0.85, 0.88, -0.01, 0.47, ch=0.004, col=False)
    for i in range(5):
        y = 0.13 + i * 0.14
        m.box(DICHT, -0.33, 0.33, y, y + 0.012, 0.45, 0.455, ch=0.0, col=False)
        m.box(CHROM, -0.15, 0.15, y + 0.05, y + 0.065, 0.455, 0.475, ch=0.002, col=False)
    for x in (-0.3, 0.3):
        for z in (0.07, 0.38):
            m.tube(GUMMI, (x - 0.025, 0.06, z), (x + 0.025, 0.06, z), 0.06, segs=12, col=False)
    if zust == "umgekippt": m.xform(alles(m), rot_z(1.5), (0.45, 0, 0)); m.auf_boden()
    fertig(name, m)


def kompressor(name, zust="intakt"):
    m = Mesh()   # liegender Kessel 0,9 lang, Motor oben
    m.box(ST_GRAU, -0.45, 0.45, 0.0, 0.08, -0.2, 0.2, ch=0.004, col=False)
    m.tube(BLECH_GRAU, (-0.4, 0.3, 0.0), (0.4, 0.3, 0.0), 0.22, segs=18, col=True)
    for x in (-0.3, 0.3): m.box(ST_GRAU, x - 0.03, x + 0.03, 0.06, 0.3, -0.18, 0.18, ch=0.003, col=False)
    m.box(BLECH_ROT, -0.2, 0.2, 0.52, 0.78, -0.14, 0.14, ch=0.01); m.tube(CHROM, (0.2, 0.65, 0), (0.35, 0.65, 0), 0.06, segs=10, col=False)
    m.tube(CHROM, (0.0, 0.52, 0.22), (0.0, 0.3 + 0.12, 0.3), 0.012, segs=6, col=False)
    m.tube(ST_GRAU, (-0.3, 0.6, 0.14), (-0.3, 0.78, 0.2), 0.012, segs=6, col=False)
    m.tube(CHROM, (-0.38, 0.52, 0.0), (-0.38, 0.6, 0.0), 0.03, segs=8, col=False)                    # Manometer
    if zust == "umgekippt": m.xform(alles(m), rot_z(1.5), (0.0, 0, 0)); m.auf_boden()
    fertig(name, m)


# ===== Faesser, Kanister, Reifen =====
def fass(name, mt, zust="intakt"):
    m = Mesh(); r = 0.29; h = 0.88
    m.tube(mt, (0, 0.0, 0), (0, h, 0), r, segs=20, col=True)
    for y in (0.15, 0.44, 0.72): m.tube(mt, (0, y, 0), (0, y + 0.05, 0), r + 0.012, segs=20, col=False)    # Sicken
    m.tube(ST_GRAU, (0, h, 0), (0, h + 0.015, 0), r + 0.01, segs=20, col=False)
    if zust == "offen": m.tube(DICHT, (0, h - 0.01, 0), (0, h + 0.002, 0), r - 0.03, segs=20, col=False)
    else:
        m.tube(ST, (0.12, h + 0.01, 0.05), (0.12, h + 0.04, 0.05), 0.03, segs=8, col=False)
        m.tube(ST, (-0.1, h + 0.01, -0.1), (-0.1, h + 0.03, -0.1), 0.02, segs=8, col=False)
    if zust == "umgekippt": m.xform(alles(m), rot_z(1.5708), (0.0, 0.0, 0)); m.auf_boden()
    fertig(name, m)


def kanister(name, mt, zust="intakt"):
    m = Mesh()   # 20-l-Kanister 0,34 x 0,5 x 0,16
    m.box(mt, -0.17, 0.17, 0.0, 0.46, -0.08, 0.08, ch=0.015)
    m.box(mt, -0.17, -0.03, 0.46, 0.5, -0.08, 0.08, ch=0.01, col=False)                                # Griffbruecke
    m.box(mt, 0.0, 0.17, 0.46, 0.5, -0.08, 0.08, ch=0.01, col=False)
    m.tube(ST_GRAU, (0.11, 0.46, 0.0), (0.11, 0.52, 0.0), 0.028, segs=8, col=False)
    m.box(mt, -0.02, 0.0, 0.0, 0.5, -0.08, 0.08, ch=0.0, col=False)
    if zust == "umgekippt": m.xform(alles(m), rot_z(1.5), (0.1, 0, 0)); m.auf_boden()
    fertig(name, m)


def reifen(name, n, zust="stapel"):
    m = Mesh(); R = 0.27; r = 0.1
    for i in range(n):
        torus(m, GUMMI, (0, r + i * 2 * r * 0.95, 0), R, r, "y", n=32, k=12)
    h = r + (n - 1) * 2 * r * 0.95 + r
    m.cols.append(("box", (-(R + r), R + r, 0.0, h, -(R + r), R + r)))
    if zust == "schief":
        m.xform(alles(m), rot_z(0.2)); m.auf_boden()
    fertig(name, m)


def reifen_stehend(name):
    m = Mesh(); R = 0.27; r = 0.1
    torus(m, GUMMI, (0, R + r, 0), R, r, "z", n=32, k=12)
    m.cols.append(("box", (-(R + r), R + r, 0.0, 2 * (R + r), -r, r)))
    fertig(name, m)


# ===== Hausnummer, Wandleuchte Haus =====
def hausnummer(name, zust="intakt"):
    m = Mesh()
    m.box(ST_GRAU, -0.15, 0.15, 0.0, 0.25, 0.0, 0.02, ch=0.006)
    m.box(EMAILLE_BLAU, -0.14, 0.14, 0.01, 0.24, 0.02, 0.022, ch=0.0, col=False)
    for x in (-0.12, 0.12):
        for y in (0.03, 0.22): m.tube(ST, (x, y, 0.022), (x, y, 0.03), 0.008, segs=6, col=False)
    if zust == "schief": m.xform(alles(m), rot_z(0.3)); m.auf_boden()
    fertig(name, m)


def hauslaterne(name, zust="intakt"):
    m = Mesh()
    m.box(ST_GRAU, -0.05, 0.05, 0.1, 0.4, 0.0, 0.02, ch=0.003, col=False)
    m.box(ST_GRAU, -0.015, 0.015, 0.3, 0.33, 0.02, 0.16, ch=0.002, col=False)
    m.box(ST_GRAU, -0.07, 0.07, 0.12, 0.17, 0.12, 0.26, ch=0.004, col=False)
    for sx in (-0.06, 0.06):
        for sz in (0.13, 0.25): m.tube(ST_GRAU, (sx, 0.17, sz), (sx, 0.3, sz), 0.006, segs=5, col=False)
    if zust == "intakt": m.box(GLAS, -0.06, 0.06, 0.17, 0.3, 0.13, 0.25, ch=0.0, col=False)
    m.box(ST_GRAU, -0.08, 0.08, 0.3, 0.33, 0.1, 0.28, ch=0.004, col=False)
    m.cols.append(("box", (-0.08, 0.08, 0.1, 0.4, 0.0, 0.28)))
    fertig(name, m)


def pakete():
    for form in ("gerade", "ende", "doppelt"):
        for fu in ("leer", "dosen", "flaschen", "kartons", "gepluendert"):
            if form != "gerade" and fu in ("kartons", "gepluendert") and form == "ende": continue
            regal_laden(f"ls_block_regal_laden_{form}_1x2" + ("" if fu == "leer" else "_" + fu), form, fu)
    regal_laden("ls_block_regal_laden_gerade_1x2_umgekippt", "gerade", "dosen", "umgekippt")
    for z in ("intakt", "verbrannt", "umgekippt"): werkbank("ls_block_werkbank_2x1" + ("" if z == "intakt" else "_" + z), z)
    werkzeugwagen("ls_block_werkzeugwagen_1x1"); werkzeugwagen("ls_block_werkzeugwagen_1x1_umgekippt", "umgekippt")
    kompressor("ls_block_kompressor_1x1"); kompressor("ls_block_kompressor_1x1_umgekippt", "umgekippt")
    for nm, mt in (("blau", BLECH_BLAU), ("rot", BLECH_ROT), ("grau", BLECH_GRAU), ("rost", BLECH_ROST)):
        fass(f"ls_block_fass_{nm}_1x1", mt)
    fass("ls_block_fass_blau_1x1_offen", BLECH_BLAU, "offen"); fass("ls_block_fass_rost_1x1_umgekippt", BLECH_ROST, "umgekippt"); fass("ls_block_fass_rot_1x1_umgekippt", BLECH_ROT, "umgekippt")
    for nm, mt in (("gelb", KAN_GELB), ("rot", KAN_ROT), ("oliv", KAN_OLIV)):
        kanister(f"ls_block_kanister_{nm}_1x1", mt); kanister(f"ls_block_kanister_{nm}_1x1_umgekippt", mt, "umgekippt")
    for n in (1, 3, 5): reifen(f"ls_block_reifen_stapel{n}_1x1", n)
    reifen("ls_block_reifen_stapel3_1x1_schief", 3, "schief"); reifen_stehend("ls_block_reifen_stehend_1x1")
    hausnummer("ls_block_hausnummer_emaille_1x1"); hausnummer("ls_block_hausnummer_emaille_1x1_schief", "schief")
    hauslaterne("ls_block_wandleuchte_haus_laterne_1x1"); hauslaterne("ls_block_wandleuchte_haus_laterne_1x1_zerbrochen", "zerbrochen")


if __name__ == "__main__":
    os.makedirs(OUT, exist_ok=True)
    pakete()
    json.dump(log, open(os.path.join(os.path.dirname(OUT), "bauprotokoll_P8.json"), "w", encoding="utf-8"), indent=1)
    print(len(log), "Bloecke,", round(sum(r["bytes"] for r in log) / 1e6, 1), "MB")
