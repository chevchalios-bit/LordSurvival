"""Paket P11 (Block-Bauer 15.12.2026): Kirche/Friedhof KI-06/09/12, Depot DP-05/11, Autohaus AB-01/04, Aushang FW-04/KI-01.
Nur echte PBR-Sets, Konvention wie P1-P10 (1 Einheit = 1 m, Ursprung unten Mitte, Wand z=0, Front +Z). Aufruf: python p11_kirche_depot_autohaus.py"""
import math, sys, os
import numpy as np
from glbbau import Mat, Mesh
import p7_familien as p7
from p7_familien import GLAS, CHROM, KLINKER, PUTZ_G, KALK, BETON, HOLZ, DACH, rot_x, rot_y, rot_z, alles
from p1_vordach_stuetzen import ST, ST_GRAU, DICHT, ST_ROST
OUT = r"I:\LordSurvival\_neue_bloecke\welle25_p11\glb"
p7.OUT = OUT; fertig = p7.fertig
GRANIT = Mat("ls_granit_dunkel", "jva_sichtbeton_schalung", tint=(0.42, 0.42, 0.45), tag="farbe", metal=0.0, rough=0.8)
SANDSTEIN = Mat("ls_sandstein_hell", "altbau_fassade_putz_ocker", tint=(0.95, 0.9, 0.8), tag="farbe", metal=0.0)
HOLZ_ALT = Mat("ls_holz_wettergrau", "amt_holzvertaefelung_dunkel", tint=(1.2, 1.15, 1.1), tag="farbe", metal=0.0)


def grab(name, form):
    m = Mesh()
    m.box(GRANIT, -0.5, 0.5, 0.0, 0.08, -0.25, 0.25, ch=0.01)                                          # Fundament
    if form == "kreuz":
        m.box(GRANIT, -0.28, 0.28, 0.08, 0.3, -0.12, 0.12, ch=0.012)
        m.box(GRANIT, -0.1, 0.1, 0.3, 1.5, -0.06, 0.06, ch=0.008)
        m.box(GRANIT, -0.35, 0.35, 0.95, 1.15, -0.06, 0.06, ch=0.008)
    elif form == "stele":
        m.box(GRANIT, -0.3, 0.3, 0.08, 0.25, -0.15, 0.15, ch=0.01)
        m.box(GRANIT, -0.24, 0.24, 0.25, 1.25, -0.07, 0.07, ch=0.012)
        m.box(GRANIT, -0.27, 0.27, 1.25, 1.32, -0.09, 0.09, ch=0.008, col=False)
        m.box(SANDSTEIN, -0.16, 0.16, 0.8, 1.0, 0.07, 0.085, ch=0.004, col=False)                        # Inschriftfeld
    elif form == "liegestein":
        m.box(GRANIT, -0.45, 0.45, 0.08, 0.22, -0.22, 0.22, ch=0.01)
        m.box(SANDSTEIN, -0.34, 0.34, 0.22, 0.26, -0.12, 0.12, ch=0.004, col=False)
        m.box(GRANIT, -0.4, 0.4, 0.26, 0.4, 0.2, 0.25, ch=0.006, col=False)
    elif form == "kindergrab":
        m.box(GRANIT, -0.4, 0.4, 0.08, 0.14, -0.3, 0.3, ch=0.008)
        m.box(GRANIT, -0.18, 0.18, 0.14, 0.62, -0.05, 0.05, ch=0.01)
        m.prism_y(GRANIT, [(-0.18, 0.62), (0.18, 0.62), (0.0, 0.78)], -0.05, 0.05, ch=0.0) if False else m.box(GRANIT, -0.12, 0.12, 0.62, 0.72, -0.05, 0.05, ch=0.01)
    elif form == "urnenwand":
        m.box(GRANIT, -1.0, 1.0, 0.0, 0.1, -0.2, 0.2, ch=0.01)
        m.box(SANDSTEIN, -1.0, 1.0, 0.1, 2.0, -0.15, 0.15, ch=0.01)
        for i in range(4):
            for j in range(5):
                x = -0.78 + i * 0.52; y = 0.3 + j * 0.33
                m.box(GRANIT, x - 0.19, x + 0.19, y, y + 0.24, 0.15, 0.17, ch=0.004, col=False)
    fertig(name, m)


def strebepfeiler(name):
    m = Mesh()
    m.box(SANDSTEIN, -0.4, 0.4, 0.0, 0.5, 0.0, 1.0, ch=0.012)
    for k in range(6):                                                                                    # abgetreppt
        y0 = 0.5 + k * 0.58; z1 = 1.0 - k * 0.15
        m.box(SANDSTEIN, -0.35 + k * 0.01, 0.35 - k * 0.01, y0, y0 + 0.58, 0.0, z1, ch=0.01)
        m.box(SANDSTEIN, -0.4 + k * 0.01, 0.4 - k * 0.01, y0 + 0.55, y0 + 0.6, 0.0, z1 + 0.04, ch=0.006, col=False)
    m.box(SANDSTEIN, -0.33, 0.33, 3.98, 4.0, 0.0, 0.2, ch=0.004, col=False)
    fertig(name, m)


def kirchenbank(name):
    m = Mesh(); L = 3.0
    for x in (-L / 2 + 0.05, L / 2 - 0.05):
        m.box(HOLZ, x - 0.05, x + 0.05, 0.0, 0.95, -0.45, 0.45, ch=0.008)                                # Wangen
        m.box(HOLZ, x - 0.06, x + 0.06, 0.92, 0.98, -0.47, 0.47, ch=0.006, col=False)
    m.box(HOLZ, -L / 2, L / 2, 0.42, 0.47, -0.3, 0.3, ch=0.008)                                          # Sitz
    m.box(HOLZ, -L / 2, L / 2, 0.47, 0.95, -0.42, -0.36, ch=0.01)                                        # Rueckenlehne
    m.box(HOLZ, -L / 2, L / 2, 0.85, 0.9, -0.44, -0.34, ch=0.006, col=False)
    m.box(HOLZ, -L / 2, L / 2, 0.55, 0.6, 0.3, 0.42, ch=0.006, col=False)                                # Kniebrett
    m.box(HOLZ, -L / 2, L / 2, 0.92, 0.98, 0.32, 0.4, ch=0.006, col=False)                               # Buchablage
    fertig(name, m)


def panzersperre(name):
    """Tschechenigel: drei gekreuzte Stahl-Doppel-T-Traeger (Winkelprofile) im Raumkreuz."""
    m = Mesh(); L = 1.9; w = 0.12
    def traeger(d):
        d = np.array(d, float); d /= np.linalg.norm(d); c = np.array([0, 0.7, 0.0])
        p0 = c - d * L / 2; p1 = c + d * L / 2
        m.tube(ST_ROST, tuple(p0), tuple(p1), 0.07, segs=4, col=True)
        for off in (-0.07, 0.07):
            n = np.cross(d, [0, 0, 1.0]); n = n / (np.linalg.norm(n) or 1.0)
            m.tube(ST_ROST, tuple(p0 + n * off), tuple(p1 + n * off), 0.03, segs=4, col=False)
    traeger((1, 0.35, 0.8)); traeger((-1, 0.35, 0.8)); traeger((0.0, 1.0, -0.8))
    m.box(BETON, -0.9, 0.9, 0.0, 0.06, -0.9, 0.9, ch=0.01, col=False)
    m.auf_boden()
    fertig(name, m)


def betonzaun(name, form):
    m = Mesh(); L = 2.0
    x0, x1 = -L / 2, L / 2
    m.box(BETON, x0, x1, 0.0, 0.4, -0.15, 0.15, ch=0.012)                                                # Sockelplatte
    m.box(BETON, x0 + 0.01, x1 - 0.01, 0.4, 2.2, -0.06, 0.06, ch=0.01)                                  # Wandplatte
    m.box(BETON, x0, x1, 2.2, 2.3, -0.1, 0.1, ch=0.008, col=False)                                       # Abdeckleiste
    for x in (x0 + 0.05, x1 - 0.05):
        m.box(BETON, x - 0.06, x + 0.06, 0.4, 2.3, -0.1, 0.1, ch=0.008, col=False)                      # Pfosten-Nut
    for k in range(3):
        m.tube(ST_GRAU, (x0 + 0.1, 2.3 + 0.1 * k, 0.0), (x1 - 0.1, 2.3 + 0.1 * k, 0.0), 0.006, segs=5, col=False)   # Stacheldraht-Reihen
    if form == "ecke": m.box(BETON, 0.9, 1.0, 0.4, 2.3, 0.0, 1.0, ch=0.01)
    if form == "ende": m.box(BETON, x1 - 0.15, x1, 0.4, 2.3, -0.15, 0.15, ch=0.01)
    fertig(name, m)


def glasfassade(name, form="gerade", zust="intakt"):
    """Pfosten-Riegel-Fassade 3x4: Alu-Profile, Isoliergla, Sockel."""
    m = Mesh(); B = 3.0; H = 4.0
    x0, x1 = -B / 2, B / 2
    m.box(BETON, x0, x1, 0.0, 0.35, -0.1, 0.1, ch=0.008)                                                  # Sockel
    for k in range(4):
        x = x0 + k * B / 3
        m.box(ST_GRAU, x - 0.04, x + 0.04, 0.35, H, -0.06, 0.08, ch=0.004)                                # Pfosten
    for y in (0.35, 1.2, 2.2, 3.2, H - 0.08):
        m.box(ST_GRAU, x0, x1, y, y + 0.08, -0.05, 0.07, ch=0.004, col=False)                              # Riegel
    for k in range(3):
        xa = x0 + k * B / 3 + 0.05; xb = x0 + (k + 1) * B / 3 - 0.05
        fehlt = (zust == "zerbrochen" and k == 1)
        for (ya, yb) in ((0.43, 1.2), (1.28, 2.2), (2.28, 3.2), (3.28, H - 0.08)):
            if fehlt and ya > 1.0: continue
            m.box(GLAS, xa, xb, ya, yb, -0.01, 0.01, ch=0.0, col=False)
    if form == "tuer":
        m.box(ST_GRAU, -0.55, 0.55, 0.0, 2.35, -0.06, 0.08, ch=0.004)
        m.box(GLAS, -0.47, 0.47, 0.1, 2.27, -0.01, 0.01, ch=0.0, col=False)
        m.tube(CHROM, (-0.35, 0.8, 0.1), (-0.35, 1.4, 0.1), 0.02, segs=8, col=False); m.tube(CHROM, (0.35, 0.8, 0.1), (0.35, 1.4, 0.1), 0.02, segs=8, col=False)
    fertig(name, m)


def pylon_autohaus(name):
    m = Mesh()
    m.box(BETON, -0.6, 0.6, 0.0, 0.4, -0.6, 0.6, ch=0.02)
    m.box(ST_GRAU, -0.15, 0.15, 0.4, 7.2, -0.15, 0.15, ch=0.01)
    m.box(ST_GRAU, -0.5, 0.5, 7.2, 10.0, -0.18, 0.18, ch=0.012)
    for z in (0.18, -0.2): m.box(CHROM, -0.46, 0.46, 7.3, 9.9, z, z + 0.02, ch=0.003, col=False)
    m.box(ST, -0.52, 0.52, 9.95, 10.05, -0.2, 0.2, ch=0.004, col=False)
    for y in (1.5, 3.5, 5.5): m.box(ST_GRAU, -0.17, 0.17, y, y + 0.06, -0.17, 0.17, ch=0.003, col=False)
    fertig(name, m)


def wachturm(name):
    m = Mesh(); h = 6.0
    for sx, sz in ((-1, -1), (1, -1), (-1, 1), (1, 1)):
        x = sx * 1.3; z = sz * 1.3; xt = sx * 1.0; zt = sz * 1.0
        m.tube(HOLZ_ALT, (x, 0.0, z), (xt, h, zt), 0.1, segs=8)                                         # Stuetzen (leicht geneigt)
    for y in (1.2, 2.6, 4.0, h - 0.2):
        k = 1.3 - (y / h) * 0.3
        for (a, b) in (((-k, y, -k), (k, y, -k)), ((k, y, -k), (k, y, k)), ((k, y, k), (-k, y, k)), ((-k, y, k), (-k, y, -k))):
            m.tube(HOLZ_ALT, a, b, 0.05, segs=6, col=False)
    for y0 in (0.0, 1.4, 2.8):                                                                           # Diagonalen vorn
        k0 = 1.3 - (y0 / h) * 0.3; k1 = 1.3 - ((y0 + 1.4) / h) * 0.3
        m.tube(HOLZ_ALT, (-k0, y0, k0), (k1, y0 + 1.4, k1), 0.04, segs=5, col=False)
    m.box(HOLZ_ALT, -1.2, 1.2, h, h + 0.1, -1.2, 1.2, ch=0.006)                                           # Plattform
    for (a0, a1, b0, b1) in ((-1.2, 1.2, -1.2, -1.1), (-1.2, 1.2, 1.1, 1.2), (-1.2, -1.1, -1.2, 1.2), (1.1, 1.2, -1.2, 1.2)):
        m.box(HOLZ_ALT, a0, a1, h + 0.1, h + 0.55, b0, b1, ch=0.004, col=False)                           # Bruestung
        m.box(HOLZ_ALT, a0, a1, h + 0.55, h + 0.62, b0, b1, ch=0.004, col=False)
    for (x, z) in ((-1.15, -1.15), (1.15, -1.15), (-1.15, 1.15), (1.15, 1.15)):
        m.tube(HOLZ_ALT, (x, h + 0.1, z), (x, h + 2.4, z), 0.06, segs=6, col=False)                     # Dachstuetzen
    for sg in (0, 1):                                                                                     # Pultdach aus Wellblech
        m.box(ST_ROST, -1.45, 1.45, h + 2.4 + sg * 0.1, h + 2.45 + sg * 0.1, -1.45, 1.45, ch=0.006, col=False) if sg == 0 else None
    m.box(ST_ROST, -1.45, 1.45, h + 2.4, h + 2.47, -1.45, 1.45, ch=0.008)
    m.box(ST_GRAU, 0.7, 1.0, h + 0.62, h + 1.0, 1.0, 1.2, ch=0.01, col=False)                          # Scheinwerferkasten
    m.tube(ST_GRAU, (0.85, h + 1.0, 1.1), (0.85, h + 1.3, 1.5), 0.12, segs=10, col=False, r1=0.16)
    for k in range(int(h / 0.3)):                                                                         # Leiter
        y = 0.3 + k * 0.3
        m.tube(HOLZ_ALT, (-0.3, y, 1.28 - y / h * 0.3), (0.3, y, 1.28 - y / h * 0.3), 0.025, segs=5, col=False)
    fertig(name, m)


def spitzbogenfenster(name):
    m = Mesh(); W = 1.0; H = 3.0; T = 0.5; a = W / 2 - 0.1
    m.box(SANDSTEIN, -0.5, -0.5 + 0.18, 0.0, H, -T / 2, T / 2, ch=0.01); m.box(SANDSTEIN, 0.5 - 0.18, 0.5, 0.0, H, -T / 2, T / 2, ch=0.01)   # Gewaende
    m.box(SANDSTEIN, -0.5, 0.5, 0.0, 0.1, -T / 2 - 0.05, T / 2 + 0.05, ch=0.006, col=False)                                                    # Sohlbank
    seg = 10
    for k in range(seg):
        t0 = k / seg; t1 = (k + 1) / seg
        for sgn in (-1, 1):
            def pt(t): return (sgn * (0.32 - 0.32 * math.sin(t * math.pi / 2)), 2.0 + 0.95 * math.sin(t * math.pi / 2) ** 1.0 * 0.0 + 0.9 * t)
            x0, y0 = pt(t0); x1, y1 = pt(t1)
            m.quad(SANDSTEIN, (sgn * 0.5, y0, T / 2), (sgn * 0.5, y1, T / 2), (x1, y1, T / 2), (x0, y0, T / 2)) if False else None
    m.box(SANDSTEIN, -0.5, 0.5, 2.55, H, -T / 2, T / 2, ch=0.01)                                                                                # Bogenfeld (vereinfacht, Dreieck folgt)
    m.box(GLAS, -0.32, 0.32, 0.15, 2.5, -0.01, 0.01, ch=0.0, col=False)
    m.box(SANDSTEIN, -0.03, 0.03, 0.15, 2.5, -0.04, 0.04, ch=0.003, col=False)                                                                # Mittelpfosten
    for y in (1.0, 1.9): m.box(SANDSTEIN, -0.32, 0.32, y, y + 0.05, -0.04, 0.04, ch=0.003, col=False)
    fertig(name, m)


def aushangkasten(name):
    m = Mesh()
    m.box(HOLZ, -0.45, 0.45, 1.0, 1.8, 0.0, 0.12, ch=0.008)
    m.box(HOLZ, -0.5, 0.5, 1.78, 1.84, -0.01, 0.15, ch=0.006, col=False)
    m.box(KALK, -0.38, 0.38, 1.08, 1.72, 0.1, 0.104, ch=0.0, col=False)                                  # Aushangflaeche (Textur austauschbar)
    m.box(GLAS, -0.4, 0.4, 1.06, 1.74, 0.115, 0.12, ch=0.0, col=False)
    for x in (-0.38, 0.38): m.box(CHROM, x - 0.012, x + 0.012, 1.06, 1.74, 0.11, 0.125, ch=0.0, col=False)
    m.box(ST_GRAU, 0.38, 0.44, 1.38, 1.42, 0.12, 0.14, ch=0.0, col=False)                                # Schloss
    m.tube(ST_GRAU, (-0.3, 1.0, 0.03), (-0.3, 0.0, 0.03), 0.03, segs=6, col=False); m.tube(ST_GRAU, (0.3, 1.0, 0.03), (0.3, 0.0, 0.03), 0.03, segs=6, col=False)
    fertig(name, m)


def main():
    os.makedirs(OUT, exist_ok=True)
    for f in ("kreuz", "stele", "liegestein", "kindergrab", "urnenwand"):
        grab(f"ls_block_grabstein_{f}_1x1" if f != "urnenwand" else "ls_block_grabstein_urnenwand_2x1", f)
    strebepfeiler("ls_block_kirche_strebepfeiler_1x4"); kirchenbank("ls_block_kirchenbank_3x1"); spitzbogenfenster("ls_block_kirche_spitzbogenfenster_1x3")
    panzersperre("ls_block_panzersperre_2x2")
    for f in ("gerade", "ecke", "ende"): betonzaun(f"ls_block_betonzaun_sockel_{f}_2x1", f)
    glasfassade("ls_block_glasfassade_showroom_gerade_3x4"); glasfassade("ls_block_glasfassade_showroom_tuer_3x4", "tuer"); glasfassade("ls_block_glasfassade_showroom_gerade_3x4_zerbrochen", zust="zerbrochen")
    pylon_autohaus("ls_block_pylon_autohaus_1x10"); wachturm("ls_block_wachturm_holz_3x3x9"); aushangkasten("ls_block_aushangkasten_1x1")
    print(len(p7.log), "Bloecke")

if __name__ == "__main__": main()
