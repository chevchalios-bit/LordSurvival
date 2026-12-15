"""Paket P10 (Block-Bauer 15.12.2026): Bauteile mit klarer Geometrie fuer Feuerwehr/Supermarkt/Baeckerei (FW-06/07/12/14, SM-01/10/11/15/18, BK-10/17).
Nur echte PBR-Materialsets (keine Flachfarben). Konvention wie P1-P9: 1 Einheit = 1 m, Ursprung unten Mitte, Wand bei z=0, Front +Z.
Aufruf: python p10_bauteile.py [ausgabeordner]"""
import math, sys, os
import numpy as np
from glbbau import Mat, Mesh
import p7_familien as p7
from p7_familien import GLAS, CHROM, KLINKER, PUTZ_G, PUTZ_L, BETON, HELLBLECH, DACH, rot_x, rot_y, rot_z, alles
from p1_vordach_stuetzen import ST, ST_GRAU, DICHT, ST_ROST
OUT = next((a for a in sys.argv[1:] if os.sep in a or "/" in a), r"I:\LordSurvival\_neue_bloecke\welle22_p10_bauteile\glb")
p7.OUT = OUT; fertig = p7.fertig
ROT = Mat("ls_stahl_feuerrot", "stahl_verzinkt_rostadern", tint=(0.72, 0.16, 0.12), tag="farbe", metal=0.6, rough=0.55)
ROT_VERW = Mat("ls_stahl_feuerrot_verw", "stahl_verzinkt_rostadern", tint=(0.62, 0.20, 0.14), tag="farbe", metal=0.5, rough=0.7)
ALU = ST_GRAU


def hallentor(name, B, H, zust="intakt"):
    """Sektionaltor Feuerwehr: Zarge, Fuellungs-Paneele mit Profilrahmen, Glasband, Laufschienen, Torsionsfeder-Welle, Dichtungen."""
    m = Mesh(); x0, x1 = -B / 2, B / 2; T = 0.22
    m.box(ST_GRAU, x0 - 0.2, x0, 0.0, H + 0.12, -0.12, T, ch=0.008)                 # Zarge links/rechts
    m.box(ST_GRAU, x1, x1 + 0.2, 0.0, H + 0.12, -0.12, T, ch=0.008)
    m.box(ST_GRAU, x0 - 0.2, x1 + 0.2, H, H + 0.12, -0.12, T, ch=0.008)               # Sturz
    pan = 0.5; n = int(round(H / pan)); h = H / n
    offen = {"verklemmt": 0.35}.get(zust, 0.0)
    for k in range(n):
        y0 = k * h + 0.01; y1 = (k + 1) * h - 0.01
        if zust == "verklemmt" and k >= n - 2: y0 += 0.35 + 0.0; y1 += 0.35; y1 = min(y1, H - 0.01) if k == n - 1 else y1
        glasband = (k == n - 2)
        m.box(ROT_VERW if zust != "intakt" else ROT, x0 + 0.02, x1 - 0.02, y0, y1, 0.0, 0.05, ch=0.01)
        if glasband:
            for i in range(4):
                gx0 = x0 + 0.12 + i * (B - 0.24) / 4; gx1 = gx0 + (B - 0.24) / 4 - 0.1
                m.box(GLAS, gx0, gx1, y0 + 0.08, y1 - 0.08, 0.02, 0.035, ch=0.0, col=False)
                m.box(ALU, gx0 - 0.015, gx1 + 0.015, y0 + 0.065, y0 + 0.085, 0.045, 0.06, ch=0.002, col=False)
                m.box(ALU, gx0 - 0.015, gx1 + 0.015, y1 - 0.085, y1 - 0.065, 0.045, 0.06, ch=0.002, col=False)
        else:
            for i in range(int(B // 1.0)):                                            # aufgesetzte Fuellungen
                fx0 = x0 + 0.1 + i * (B - 0.2) / int(B // 1.0); fx1 = fx0 + (B - 0.2) / int(B // 1.0) - 0.08
                for (a, b, c, d) in ((fx0, fx1, y0 + 0.07, y0 + 0.095), (fx0, fx1, y1 - 0.095, y1 - 0.07)):
                    m.box(ROT_VERW if zust != "intakt" else ROT, a, b, c, d, 0.05, 0.065, ch=0.003, col=False)
    for k in range(1, n):
        m.box(DICHT, x0 + 0.02, x1 - 0.02, k * h - 0.012, k * h + 0.012, 0.045, 0.06, ch=0.0, col=False)   # Sektionsfugen
    m.box(DICHT, x0 + 0.02, x1 - 0.02, 0.0, 0.05, 0.0, 0.08, ch=0.004, col=False)                          # Bodendichtung
    for sx in (x0 - 0.02, x1 + 0.02):                                                                        # Laufschiene hinten
        m.box(ST, sx - 0.03, sx + 0.03, 0.2, H - 0.1, -0.1, -0.02, ch=0.004, col=False)
    m.tube(ST, (x0, H + 0.04, -0.06), (x1, H + 0.04, -0.06), 0.035, segs=10, col=False)               # Torsionswelle
    m.box(ST_GRAU, B * 0.35 - B / 2, B * 0.65 - B / 2 + 0.05, H * 0.5 - 0.2, H * 0.5 + 0.2, 0.065, 0.08, ch=0.004, col=False)   # Griff-/Schlossleiste
    fertig(name, m)


def schlauchturm(name, zust="intakt"):
    m = Mesh(); a = 1.5
    m.box(BETON, -a - 0.04, a + 0.04, 0.0, 0.3, -3.0 - 0.04, 0.04, ch=0.012)               # Sockel (Turm 3x3 nach hinten, Front bei z=0 bis -3)
    m.box(KLINKER, -a, a, 0.3, 3.9, -3.0, 0.0, ch=0.01)
    for (x0, x1, z0, z1) in ((-a - 0.05, -a + 0.1, -3.05, 0.05), (a - 0.1, a + 0.05, -3.05, 0.05)):
        m.box(PUTZ_G, x0, x1, 0.3, 3.9, z0, z1, ch=0.01, col=False)                          # Eckpfeiler Putzband
    for y in (1.3, 2.6):
        m.box(PUTZ_G, -a - 0.04, a + 0.04, y, y + 0.1, -3.04, 0.04, ch=0.006, col=False)     # Gesimsband
    for (xx, yy) in ((-0.6, 1.75), (0.6, 1.75), (0.0, 3.1)):                                  # Schlitzfenster mit Sohlbank
        m.box(DICHT, xx - 0.14, xx + 0.14, yy, yy + 0.75, 0.0, 0.02, ch=0.0, col=False)
        m.box(GLAS, xx - 0.12, xx + 0.12, yy + 0.02, yy + 0.73, 0.005, 0.015, ch=0.0, col=False)
        m.box(PUTZ_G, xx - 0.2, xx + 0.2, yy - 0.05, yy, 0.0, 0.1, ch=0.004, col=False)
    m.box(PUTZ_G, -a - 0.06, a + 0.06, 3.9, 4.0, -3.06, 0.06, ch=0.01)                        # Abschlussplatte
    if zust == "zerstoert":
        m.box(DICHT, -0.4, 0.6, 3.2, 4.0, -0.02, 0.02, ch=0.0, col=False)
    fertig(name, m)


def pylon(name, zust="intakt"):
    m = Mesh()
    m.box(BETON, -0.5, 0.5, 0.0, 0.3, -0.5, 0.5, ch=0.02)
    m.box(ST_GRAU, -0.12, 0.12, 0.3, 6.2, -0.12, 0.12, ch=0.01)                               # Stahlmast
    m.box(ST_GRAU, -0.4, 0.4, 6.2, 8.0, -0.15, 0.15, ch=0.01)                                  # Schriftkasten
    m.box(HELLBLECH, -0.36, 0.36, 6.25, 7.95, 0.15, 0.17, ch=0.003, col=False)                 # Frontplatte (Textur austauschbar)
    m.box(HELLBLECH, -0.36, 0.36, 6.25, 7.95, -0.17, -0.15, ch=0.003, col=False)
    m.box(ST, -0.42, 0.42, 7.95, 8.04, -0.17, 0.17, ch=0.004, col=False)                       # Abdeckleiste oben
    for y in (1.2, 3.0, 4.8):
        m.box(ST_GRAU, -0.14, 0.14, y, y + 0.06, -0.14, 0.14, ch=0.003, col=False)             # Schellen
    fertig(name, m)


def leuchtband(name, zust="intakt"):
    m = Mesh()
    m.box(HELLBLECH, -1.0, 1.0, 0.0, 0.12, -0.15, 0.15, ch=0.01)                                # Wanne
    m.box(ST_GRAU, -1.0, 1.0, 0.1, 0.14, -0.17, 0.17, ch=0.004, col=False)
    m.box(GLAS, -0.96, 0.96, -0.005, 0.0, -0.11, 0.11, ch=0.0, col=False)                       # Diffusor
    for dx in (-0.45, 0.45): m.box(ST, dx - 0.02, dx + 0.02, 0.12, 0.14, -0.17, 0.17, ch=0.002, col=False)
    if zust == "zerbrochen": m.box(ST_ROST, 0.2, 0.96, -0.02, 0.0, -0.1, 0.1, ch=0.0, col=False)
    m.auf_boden() if zust != "intakt" else None
    fertig(name, m)


def windfang(name, zust="intakt"):
    m = Mesh(); W = 2.0; H = 2.6
    m.box(ALU, -W / 2 - 0.06, -W / 2 + 0.04, 0.0, H + 0.3, -0.12, 0.12, ch=0.006)
    m.box(ALU, W / 2 - 0.04, W / 2 + 0.06, 0.0, H + 0.3, -0.12, 0.12, ch=0.006)
    m.box(ALU, -W / 2 - 0.06, W / 2 + 0.06, H, H + 0.3, -0.14, 0.14, ch=0.008)                 # Antriebskasten
    m.box(ST_GRAU, -0.12, 0.12, H + 0.06, H + 0.22, 0.14, 0.16, ch=0.003, col=False)           # Sensor
    for i, (a, b) in enumerate(((-W / 2 + 0.04, 0.0), (0.0, W / 2 - 0.04))):
        zz = 0.02 if i == 0 else -0.04
        m.box(ALU, a, b, 0.0, H, zz - 0.02, zz + 0.02, ch=0.003, col=False)
        m.box(GLAS, a + 0.06, b - 0.06, 0.12, H - 0.06, zz - 0.005, zz + 0.005, ch=0.0, col=False)
        m.box(ALU, a, b, 0.0, 0.1, zz - 0.03, zz + 0.03, ch=0.003, col=False)                    # Sockelblech
        m.box(ALU, a + 0.0, b - 0.0, H - 0.06, H, zz - 0.03, zz + 0.03, ch=0.003, col=False)
    m.box(DICHT, -W / 2 - 0.04, W / 2 + 0.04, 0.0, 0.02, -0.14, 0.14, ch=0.0, col=False)       # Laufschiene
    fertig(name, m)


def arkade_pfeiler(name, mat):
    m = Mesh()
    m.box(BETON, -0.4, 0.4, 0.0, 0.25, -0.4, 0.4, ch=0.015)
    m.box(mat, -0.33, 0.33, 0.25, 3.6, -0.33, 0.33, ch=0.015)
    m.box(BETON, -0.4, 0.4, 3.6, 4.0, -0.4, 0.4, ch=0.015)
    m.box(PUTZ_G, -0.45, 0.45, 3.55, 3.6, -0.45, 0.45, ch=0.006, col=False)
    fertig(name, m)


def arkade_bogen(name, mat, B=3.0, H=4.0):
    """Rundbogen-Oeffnung in Wand 3 x 4 (Halbkreis-Laibung), Wand durch Ziegel/Putz, Bogenstein-Kranz."""
    m = Mesh(); a = B / 2; r = a - 0.15; ys = H - r - 0.2; seg = 14; T = 0.4
    pts = [(-a, 0.0), (-r, 0.0)]
    for k in range(seg + 1):
        t = math.pi - math.pi * k / seg; pts.append((r * math.cos(t), ys + r * math.sin(t)))
    pts += [(r, 0.0), (a, 0.0), (a, H), (-a, H)]
    # Wandscheibe links+rechts+ueber dem Bogen als Polygon-Prisma (z von -T/2 bis T/2)
    sb = [(-a, 0.0), (-r, 0.0), (-r, ys)] + [(r * math.cos(math.pi - math.pi * k / seg), ys + r * math.sin(math.pi - math.pi * k / seg)) for k in range(1, seg)] + [(r, ys), (r, 0.0), (a, 0.0), (a, H), (-a, H)]
    m.prism_y(mat, [(x, y) for x, y in sb], -T / 2, T / 2, ch=0.0) if False else None
    for sx0, sx1 in ((-a, -r), (r, a)): m.box(mat, sx0, sx1, 0.0, ys, -T / 2, T / 2, ch=0.01)
    for k in range(seg):                                                                          # Bogen-Keilsteine
        t0 = math.pi - math.pi * k / seg; t1 = math.pi - math.pi * (k + 1) / seg
        ri, ro = r, r + 0.34
        for z0, z1 in ((-T / 2, T / 2),):
            p = lambda rr, t, z: (rr * math.cos(t), ys + rr * math.sin(t), z)
            m.quad(mat, p(ri, t0, z1), p(ri, t1, z1), p(ro, t1, z1), p(ro, t0, z1))
            m.quad(mat, p(ri, t1, z0), p(ri, t0, z0), p(ro, t0, z0), p(ro, t1, z0))
            m.quad(mat, p(ro, t0, z0), p(ro, t1, z0), p(ro, t1, z1), p(ro, t0, z1))
            m.quad(mat, p(ri, t1, z0), p(ri, t0, z0), p(ri, t0, z1), p(ri, t1, z1))
    m.box(mat, -a, a, ys + r + 0.34 - 0.02, H, -T / 2, T / 2, ch=0.01)
    m.box(PUTZ_G, -a - 0.02, a + 0.02, H - 0.1, H, -T / 2 - 0.05, T / 2 + 0.05, ch=0.006, col=False)
    fertig(name, m)


def vordach_glas(name, form="gerade", zust="intakt"):
    m = Mesh(); L = 3.0; D = 1.4
    for x in (-L / 2 + 0.02, L / 2 - 0.02):
        m.box(ST_GRAU, x - 0.03, x + 0.03, 0.0, 0.0, 0.0, 0.0, ch=0.0, col=False) if False else None
    m.box(ST_GRAU, -L / 2, L / 2, 2.9, 3.0, 0.0, 0.08, ch=0.004)                                 # Wandprofil
    for k in range(5):
        x = -L / 2 + 0.05 + k * (L - 0.1) / 4
        m.tube(ST_GRAU, (x, 2.98, 0.04), (x, 2.84, D - 0.04), 0.018, segs=8, col=False)        # Sparren
    m.box(ST_GRAU, -L / 2, L / 2, 2.82, 2.9, D - 0.06, D, ch=0.004)                              # Frontprofil
    for k in range(4):
        x0 = -L / 2 + 0.07 + k * (L - 0.1) / 4; x1 = x0 + (L - 0.1) / 4 - 0.04
        gl = GLAS
        if zust == "zerbrochen" and k == 1: continue
        m.box(gl, x0, x1, 2.9, 2.93, 0.1, D - 0.08, ch=0.0, col=False)
        m.box(DICHT, x0 - 0.01, x0 + 0.01, 2.925, 2.94, 0.08, D - 0.06, ch=0.0, col=False)
    for x in (-L / 2 + 0.05, L / 2 - 0.05):
        m.tube(ST, (x, 2.8, D - 0.03), (x, 2.2, 0.03), 0.012, segs=6, col=False)                 # Zugstangen
    fertig(name, m)


def fahnenmast(name, zust="intakt"):
    m = Mesh()
    m.box(BETON, -0.35, 0.35, 0.0, 0.25, -0.35, 0.35, ch=0.015)
    m.tube(ST, (0, 0.25, 0), (0, 6.0, 0), 0.07, segs=12, r1=0.04)
    m.tube(ST_GRAU, (0, 5.9, 0), (0, 6.1, 0), 0.05, segs=10, col=False)
    m.tube(CHROM, (0, 6.12, 0), (0, 6.22, 0), 0.06, segs=10, col=False)
    m.tube(ST, (0.0, 5.5, 0), (0.25, 5.5, 0), 0.01, segs=5, col=False)
    m.tube(ST, (0.0, 3.0, 0), (0.22, 3.0, 0), 0.01, segs=5, col=False)
    m.box(ST_GRAU, -0.12, 0.12, 0.25, 0.28, -0.12, 0.12, ch=0.003, col=False)
    fertig(name, m)


def rampe(name, form="rampe"):
    m = Mesh()
    if form == "rampe":
        m.box(BETON, -1.5, 1.5, 0.0, 1.1, -1.5, 0.0, ch=0.015)                                  # Rampenkoerper (Ladehoehe 1,10 m)
        m.box(ST_GRAU, -1.5, 1.5, 1.1, 1.14, -0.06, 0.04, ch=0.004, col=False)                  # Kantenwinkel
        for x in (-1.2, 0.0, 1.2): m.box(DICHT, x - 0.12, x + 0.12, 0.5, 0.9, 0.0, 0.1, ch=0.01, col=False)   # Gummipuffer
    else:
        m.box(BETON, -0.5, 0.5, 0.0, 0.3, -0.25, 0.25, ch=0.012)
        m.box(ST_GRAU, -0.5, 0.5, 0.3, 0.38, -0.25, 0.0, ch=0.004, col=False)
        m.box(DICHT, -0.45, 0.45, 0.0, 0.3, 0.25, 0.3, ch=0.006, col=False)
    fertig(name, m)


def schornstein(name, zust="intakt"):
    m = Mesh()
    m.box(KLINKER, -0.4, 0.4, 0.0, 3.0, -0.4, 0.4, ch=0.012)
    m.box(BETON, -0.5, 0.5, 3.0, 3.12, -0.5, 0.5, ch=0.01)                                       # Abdeckplatte
    for (x, z) in ((-0.25, -0.25), (0.25, -0.25), (-0.25, 0.25), (0.25, 0.25)):
        m.box(BETON, x - 0.04, x + 0.04, 3.12, 3.3, z - 0.04, z + 0.04, ch=0.004, col=False)
    m.box(ST, -0.3, 0.3, 3.3, 3.34, -0.3, 0.3, ch=0.004, col=False)                              # Regenhaube
    m.box(KLINKER, -0.45, 0.45, 0.0, 0.15, -0.45, 0.45, ch=0.008, col=False)
    fertig(name, m)


def dachluke(name, zust="intakt"):
    m = Mesh()
    m.box(KLINKER, -0.45, 0.45, 0.0, 0.5, -0.45, 0.45, ch=0.008)
    m.box(ST_GRAU, -0.55, 0.55, 0.5, 0.58, -0.55, 0.55, ch=0.006)
    zz = 0.0 if zust == "intakt" else -0.1
    m.box(ST, -0.48, 0.48, 0.58, 0.66, -0.48, 0.48, ch=0.01)
    m.tube(ST, (-0.4, 0.62, 0.48), (0.4, 0.62, 0.48), 0.02, segs=8, col=False)
    fertig(name, m)


def main():
    os.makedirs(OUT, exist_ok=True)
    for (n, B, H) in (("ls_block_hallentor_feuerwehr_4x4", 4.0, 4.0), ("ls_block_hallentor_feuerwehr_5x4", 5.0, 4.0)):
        hallentor(n, B, H)
        hallentor(n + "_verklemmt", B, H, "verklemmt")
    schlauchturm("ls_block_schlauchturm_segment_3x3x4"); schlauchturm("ls_block_schlauchturm_segment_3x3x4_zerstoert", "zerstoert")
    pylon("ls_block_pylon_supermarkt_1x8")
    leuchtband("ls_block_decke_leuchtband_2x1"); leuchtband("ls_block_decke_leuchtband_2x1_zerbrochen", "zerbrochen")
    windfang("ls_block_automatiktuer_windfang_2x2")
    arkade_pfeiler("ls_block_arkade_pfeiler_klinker_1x4", KLINKER); arkade_pfeiler("ls_block_arkade_pfeiler_putz_1x4", PUTZ_L)
    arkade_bogen("ls_block_arkade_bogen_klinker_3x4", KLINKER); arkade_bogen("ls_block_arkade_bogen_putz_3x4", PUTZ_L)
    vordach_glas("ls_block_vordach_glasstahl_gerade_3x1"); vordach_glas("ls_block_vordach_glasstahl_gerade_3x1_zerbrochen", zust="zerbrochen")
    fahnenmast("ls_block_fahnenmast_1x6")
    rampe("ls_block_anlieferung_rampe_beton_3x1"); rampe("ls_block_prellbock_beton_1x1", "prellbock")
    schornstein("ls_block_schornstein_klinker_1x3"); dachluke("ls_block_dachluke_aufstieg_1x1")
    print(len(p7.log), "Bloecke")

if __name__ == "__main__": main()
