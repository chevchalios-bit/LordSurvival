#!/usr/bin/env python3
"""P19 Gleis-Familie (BF-05): Block 3 m breit (X) x 1 m lang (Z) x ~0,45 m hoch, Spurweite 1,435 m, Gleisachse = Z.
Formen: schotter, gerade, ende (Prellbock), weiche_links, weiche_rechts, uebergang (Bohlenbelag). Schwellen: holz, beton.
Zustaende: heil, verwittert, ueberwuchert, beschaedigt (gebrochene Schwellen, verbogene Schiene), zerstoert (Schienenluecke, verstreute Schwellen).
Aufruf: python p19_gleis.py [ausgabeordner]"""
import sys, os, math, zlib
import numpy as np
from glbbau import Mesh, write_glb
import p2_ausstattung as p2
import cc0mat as C

OUT = next((a for a in sys.argv[1:] if os.sep in a or "/" in a), r"I:\LordSurvival\_neue_bloecke\welle35_gleis\glb")
os.makedirs(OUT, exist_ok=True)
LOG = []
ZUST = ["heil", "verwittert", "ueberwuchert", "beschaedigt", "zerstoert"]
G = 0.7175       # halbe Spurweite
SH = 0.30        # Schotterhoehe


def fertig(name, m):
    r = write_glb(os.path.join(OUT, name + ".glb"), name, m); LOG.append(r); print(r["name"], r["dreiecke"], flush=True)


def mats(z):
    v = "verwittert" if z != "heil" else "heil"
    st = 1.0 if z in ("verwittert", "ueberwuchert") else 1.3 if z in ("beschaedigt", "zerstoert") else 1.0
    return dict(
        SCH=C.mat("Ground110", 1.5, v, (150, 148, 146), name="ls_gleis_schotter_" + v, strength=0.6),
        STAHL=C.mat("Metal063", 0.6, v, (150, 154, 158) if v == "heil" else (120, 108, 98), name="ls_gleis_schiene_" + v, strength=0.8 * st),
        ROST=C.mat("Metal064", 0.6, "heil", None, name="ls_gleis_rost"),
        HOLZ=C.mat("Wood089", 0.45, v, (120, 86, 58), name="ls_gleis_schwelle_holz_" + v, strength=0.7 * st),
        BETON=C.mat("Concrete034", 1.0, v, (170, 168, 164), name="ls_gleis_schwelle_beton_" + v, strength=0.7 * st),
        BOHLE=C.mat("Planks037A", 0.6, v, (120, 92, 66), name="ls_gleis_bohle_" + v, strength=0.8 * st),
        GRAS=C.flach((76, 98, 44), "ls_gleis_gras", 0.9),
    )


def schiene(m, M, x, z0, z1, hoehe=SH + 0.29, dy=0.0, dx=0.0, rost=False):
    mt = M["ROST"] if rost else M["STAHL"]
    y0 = hoehe - 0.15 + dy
    m.box(mt, x - 0.075 + dx, x + 0.075 + dx, y0, y0 + 0.022, z0, z1, ch=0.004, col=False)        # Fuss
    m.box(mt, x - 0.022 + dx, x + 0.022 + dx, y0 + 0.02, y0 + 0.11, z0, z1, ch=0.0, col=True)    # Steg
    m.box(mt, x - 0.035 + dx, x + 0.035 + dx, y0 + 0.11, y0 + 0.15, z0, z1, ch=0.006, col=False)  # Kopf
    return


def schwelle(m, M, art, zc, rng, z, kaputt=False, lage=0.0, laenge=2.6):
    mt = M["HOLZ"] if art == "holz" else M["BETON"]
    w = 0.26 if art == "holz" else 0.24; h = 0.16 if art == "holz" else 0.19
    y0 = SH - 0.02
    if kaputt:
        for k in range(2):     # zwei Bruchstuecke, versetzt
            a = -laenge / 2 + k * laenge / 2 + (0.05 if k else 0.0); b = a + laenge / 2 - 0.05
            mk = m.mark(); m.box(mt, a, b, y0, y0 + h, zc - w / 2, zc + w / 2, ch=0.01, col=False)
            m.xform(mk, p2.rot_z((0.18 if k else -0.1)), (0.0, 0.0, 0.0))
        return
    m.box(mt, -laenge / 2, laenge / 2, y0, y0 + h, zc - w / 2 + lage, zc + w / 2 + lage, ch=0.012 if art == "holz" else 0.02, col=False)


def schotterbett(m, M, z, rng, laenge=3.0, z0=-0.5, z1=0.5):
    # Trapezprofil: Basis 3 m breit, Krone 2,6 m
    m.box(M["SCH"], -laenge / 2, laenge / 2, 0.0, 0.12, z0, z1, ch=0.0)
    m.box(M["SCH"], -1.4, 1.4, 0.12, 0.22, z0, z1, ch=0.04, col=False)
    m.box(M["SCH"], -1.3, 1.3, 0.22, SH - 0.02, z0, z1, ch=0.05, col=False)
    if z == "zerstoert":
        return
    for k in range(26):    # lose Steine
        x = -1.35 + 2.7 * rng.random(); zz = z0 + 0.04 + 0.92 * rng.random(); s = 0.03 + 0.03 * rng.random()
        mk = m.mark(); m.box(M["SCH"], -s, s, 0, s * 1.2, -s, s, ch=0.012, col=False)
        m.xform(mk, p2.rot_y(rng.random() * 3), (x, SH - 0.03, zz))


def gras(m, M, rng, n, zspan=(-0.5, 0.5)):
    for k in range(n):
        x = -1.2 + 2.4 * rng.random(); zz = zspan[0] + 0.05 + (zspan[1] - zspan[0] - 0.1) * rng.random()
        if abs(abs(x) - G) < 0.1: continue
        for b in range(4):
            a = rng.random() * 6.28; mk = m.mark()
            m.box(M["GRAS"], -0.004, 0.004, 0, 0.16 + 0.1 * rng.random(), -0.0015, 0.0015, ch=0.0, col=False)
            m.xform(mk, p2.rot_z(rng.normal(0, 0.35)) @ p2.rot_y(a), (x, SH - 0.02, zz))


def gleis(form, art, z):
    nm = f"ls_block_gleis_{form}" + (f"_{art}" if form != "schotter" else "") + "_3x1" + ("" if z == "heil" else "_" + z)
    rng = np.random.default_rng(zlib.crc32(nm.encode()) & 0xFFFFFFF)
    M = mats(z); m = Mesh()
    z0, z1 = -0.5, 0.5
    if form == "ende": z0, z1 = -0.5, 0.5
    schotterbett(m, M, z, rng)
    if z in ("beschaedigt", "zerstoert"):     # Auswaschung / Mulde
        for k in range(2):
            cx, cz = -1.0 + 2.0 * rng.random(), -0.3 + 0.6 * rng.random()
            m.box(M["SCH"], cx - 0.2, cx + 0.2, SH - 0.06, SH - 0.02, cz - 0.15, cz + 0.15, ch=0.04, col=False)
    if form != "schotter":
        zs = [-0.25, 0.25] if form != "uebergang" else [-0.375, -0.125, 0.125, 0.375]
        for i, zc in enumerate(zs):
            kaputt = z == "beschaedigt" and (i == 0 or (form != "uebergang" and False))
            lage = 0.0
            if z == "zerstoert":
                lage = rng.normal(0, 0.12); kaputt = i == 1
            schwelle(m, M, art, zc, rng, z, kaputt=kaputt, lage=lage, laenge=2.6 if form != "weiche_links" and form != "weiche_rechts" else 2.9)
        # Schienen
        lueck = (-0.15, 0.2) if z == "zerstoert" else None
        for sx in (-G, G):
            if lueck and sx > 0:
                schiene(m, M, sx, z0, lueck[0]); schiene(m, M, sx, lueck[1], z1, dy=0.03, dx=0.01)
            else:
                dy = 0.0; dx = 0.0
                if z == "beschaedigt" and sx < 0:
                    dx = 0.0
                schiene(m, M, sx, z0, z1, dy=dy, dx=dx, rost=z in ("verwittert", "ueberwuchert", "beschaedigt") and False)
            for zc in zs:
                m.box(M["STAHL"], sx - 0.1, sx + 0.1, SH + 0.14, SH + 0.165, zc - 0.06, zc + 0.06, ch=0.006, col=False)      # Klemmplatte
                if z not in ("zerstoert",): m.tube(M["ROST"], (sx + 0.09, SH + 0.16, zc - 0.03), (sx + 0.09, SH + 0.2, zc - 0.03), 0.012, segs=6, col=False)
        # Verbindungsschwellen-Kollision: ein Gesamtquader fuer Bahnkoerper bereits im Schotterbett
    if form == "ende":    # Prellbock: Querbalken auf Pfosten
        m.box(M["STAHL"], -0.9, 0.9, SH + 0.1, SH + 0.55, 0.38, 0.46, ch=0.01)
        for sx in (-0.6, 0.6): m.box(M["STAHL"], sx - 0.06, sx + 0.06, SH, SH + 0.55, 0.3, 0.46, ch=0.006)
        m.box(M["ROST"] if z != "heil" else M["STAHL"], -0.7, 0.7, SH + 0.52, SH + 0.6, 0.36, 0.48, ch=0.006, col=False)
    if form in ("weiche_links", "weiche_rechts"):
        s = -1 if form == "weiche_links" else 1
        # Abzweig: Aussenschiene der Abzweigseite rueckt ab, Innenschiene kreuzt (Herzstueck), Zungenschiene mit Gelenk, Radlenker
        mk = m.mark(); schiene(m, M, 0.0, -0.5, 0.5); m.xform(mk, p2.rot_y(s * 0.16), (s * G + s * 0.12, 0.0, 0.0))
        mk = m.mark(); schiene(m, M, 0.0, -0.5, 0.5); m.xform(mk, p2.rot_y(s * 0.16), (s * (G - 0.45), 0.0, 0.0))
        for zc in (-0.25, 0.25):
            m.box(M["STAHL"], s * (G - 0.62), s * (G + 0.3), SH + 0.285, SH + 0.31, zc - 0.07, zc + 0.07, ch=0.004, col=False)
        m.box(M["STAHL"], s * (G - 0.24), s * (G - 0.08), SH + 0.44, SH + 0.5, -0.4, -0.1, ch=0.012, col=False)             # Zungenspitze
        m.box(M["ROST"], s * (G - 0.3), s * (G - 0.2), SH + 0.31, SH + 0.45, -0.44, -0.38, ch=0.004, col=False)             # Zungengelenk
        m.box(M["STAHL"], s * 0.1, s * 0.16, SH + 0.3, SH + 0.38, 0.05, 0.45, ch=0.004, col=False)                           # Radlenker
        m.box(M["BETON"] if art == "beton" else M["HOLZ"], s * 1.05, s * 1.3, SH, SH + 0.3, -0.45, -0.2, ch=0.01)             # Weichenantrieb
        m.box(M["STAHL"], s * 0.95, s * 1.4, SH + 0.3, SH + 0.34, -0.47, -0.17, ch=0.004, col=False)
        m.box(M["STAHL"], s * 0.7, s * 1.05, SH + 0.31, SH + 0.34, -0.36, -0.33, ch=0.004, col=False)                        # Stellstange
    if form == "uebergang":   # Bohlenbelag zwischen und neben den Schienen
        for i in range(8):
            zc = -0.4375 + i * 0.125
            for a, b in ((-G + 0.09, G - 0.09), (-1.3, -G - 0.09), (G + 0.09, 1.3)):
                if z == "zerstoert" and i % 3 == 0: continue
                hh = 0.1 if not (z == "beschaedigt" and i == 2) else 0.07
                mk = m.mark(); m.box(M["BOHLE"], a, b, SH + 0.1, SH + 0.1 + hh, zc - 0.058, zc + 0.058, ch=0.004, col=(i == 0))
                if z in ("beschaedigt", "zerstoert") and rng.random() < 0.5: m.xform(mk, p2.rot_z(rng.normal(0, 0.05)), (0, 0, 0))
    if z == "ueberwuchert":
        gras(m, M, rng, 110)
    elif z == "verwittert":
        gras(m, M, rng, 12)
    fertig(nm, m)


def main():
    gleis("schotter", None, "heil")
    for z in ZUST[1:]: gleis("schotter", None, z)
    for form in ("gerade", "ende", "weiche_links", "weiche_rechts", "uebergang"):
        for art in ("holz", "beton"):
            for z in ZUST:
                gleis(form, art, z)
    print(len(LOG), "Bloecke")


if __name__ == "__main__":
    main()
