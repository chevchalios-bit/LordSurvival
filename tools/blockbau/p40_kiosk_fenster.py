# -*- coding: utf-8 -*-
"""Kiosk-/Nachtschalter-Schiebefenster 2x1 (Tankstelle, Master v19 Kap. 04d): Alu-Rahmen, fester Fluegel mit Sprechgitter,
Schiebefluegel auf vorderer Schiene (Clips open/close), Edelstahl-Zahlteller, 3 Lagen, 4 Zustaende. CC0, keine Fab-Texturen.
Aufruf: python p40_kiosk_fenster.py <ausgabe> [--muster] [--zugaenge ../../game/assets/neue_bloecke/zugaenge_bb1.json]"""
import math, copy
from familie import Familie, Teil, schiebe
from glbbau import Mesh
import cc0mat as C
import p22_fenster as F22

GLAS_ZUSTAND = {"heil": "heil", "verwittert": "verschmutzt", "beschaedigt": "gesprungen", "zerstoert": "zerbrochen"}
FAM = Familie("ls_block_kiosk", varianten=["schiebefenster"], groessen=["2x1"], tiefe=0.36,
              lage_z={"mitte": 0.0, "vorn": 0.32, "hinten": -0.44}, liefer="bb1/kiosk",
              quellen=["ambientCG CC0", "eigene Texturen"])


def _stahl(verw):
    m = copy.copy(C.flach((150, 152, 154) if not verw else (128, 120, 108), "ls_edelstahl_theke" + ("_v" if verw else ""), 0.34 if not verw else 0.6, 0.9))
    m.noatlas = True; return m


def _rahmen(m, M, x0, x1, y0, y1, z0, z1, b):
    """Vierteiliger Profilrahmen mit Fase und Dichtlippe nach innen."""
    m.box(M["RAHMEN"], x0, x1, y0, y0 + b, z0, z1, ch=0.006, col=False)
    m.box(M["RAHMEN"], x0, x1, y1 - b, y1, z0, z1, ch=0.006, col=False)
    m.box(M["RAHMEN"], x0, x0 + b, y0 + b, y1 - b, z0, z1, ch=0.006, col=False)
    m.box(M["RAHMEN"], x1 - b, x1, y0 + b, y1 - b, z0, z1, ch=0.006, col=False)
    zm = (z0 + z1) / 2
    for a, c, d, e in ((x0 + b, x1 - b, y0 + b, y0 + b + 0.008), (x0 + b, x1 - b, y1 - b - 0.008, y1 - b),
                       (x0 + b, x0 + b + 0.008, y0 + b, y1 - b), (x1 - b - 0.008, x1 - b, y0 + b, y1 - b)):
        m.box(M["DICHT"], a, c, d, e, zm - 0.008, zm + 0.008, ch=0.0, col=False)


def _scheibe(m, M, x0, x1, y0, y1, z, zust, rng):
    if zust == "zerstoert":                                   # nur Scherben im Falz
        for i in range(11):
            unten = i < 6
            x = rng.uniform(x0 + 0.02, x1 - 0.1); br = rng.uniform(0.05, 0.13); h = rng.uniform(0.05, 0.2) * (1.0 if unten else 0.7)
            sp = (x + br * rng.uniform(0.1, 0.9), y0 + h if unten else y1 - h, z)
            yb = y0 if unten else y1
            m.tri(M["SCHERBE"], (x, yb, z), (min(x + br, x1), yb, z), sp, hint=(0, 0, 1))
        return
    m.box(M["GLAS"], x0, x1, y0, y1, z - 0.004, z + 0.004, ch=0.0, col=False)
    if zust == "beschaedigt":                                 # Sprung mit Strahlen von einem Einschlag
        cx, cy = rng.uniform(x0 + 0.2, x1 - 0.2), rng.uniform(y0 + 0.2, y1 - 0.2)
        for i in range(9):
            a = i * math.tau / 9 + rng.uniform(-0.25, 0.25); p = (cx, cy, z + 0.0055)
            r = 0.0
            for _ in range(3):
                r += rng.uniform(0.05, 0.13); a += rng.uniform(-0.3, 0.3)
                q = (min(max(cx + math.cos(a) * r, x0), x1), min(max(cy + math.sin(a) * r, y0), y1), z + 0.0055)
                m.tube(M["RISS"], p, q, 0.0012, segs=3, caps=False, col=False); p = q


@FAM.bauen
def baue(k):
    M = F22.mats("alu_anthrazit", GLAS_ZUSTAND[k.zust], seed=int(k.rng.integers(0, 1000)))
    stahl = _stahl(k.alt); z = k.zc; R = Mesh(); B = Mesh()
    _rahmen(R, M, -1.0, 1.0, 0.0, 1.0, z - 0.05, z + 0.05, 0.06)
    for y in (0.06, 0.928):                                   # zwei Laufschienen unten und oben
        for dz in (-0.022, 0.018):
            R.box(M["BESCHLAG_D"], -0.94, 0.94, y, y + 0.012, z + dz - 0.003, z + dz + 0.003, ch=0.0, col=False)
    # fester Fluegel rechts (hintere Schiene) mit Sprechgitter
    _rahmen(R, M, -0.02, 0.94, 0.072, 0.928, z - 0.037, z - 0.007, 0.038)
    _scheibe(R, M, 0.018, 0.902, 0.11, 0.89, z - 0.022, k.zust, k.rng)
    if k.zust != "zerstoert":
        cx, cy = 0.46, 0.44
        for i in range(16):
            a, b = i * math.tau / 16, (i + 1) * math.tau / 16
            R.tube(stahl, (cx + 0.085 * math.cos(a), cy + 0.085 * math.sin(a), z - 0.014), (cx + 0.085 * math.cos(b), cy + 0.085 * math.sin(b), z - 0.014), 0.008, segs=6, caps=False, col=False)
        for i in range(-3, 4):
            h = math.sqrt(max(0.08 ** 2 - (i * 0.022) ** 2, 0.0))
            R.box(stahl, cx - h, cx + h, cy + i * 0.022 - 0.004, cy + i * 0.022 + 0.004, z - 0.018, z - 0.012, ch=0.0, col=False)
    # Schiebefluegel links, vordere Schiene; Koordinaten relativ zum Drehpunkt
    dp = (-0.47, 0.5, z + 0.018)
    t = Mesh()
    _rahmen(t, M, -0.94, 0.02, 0.072, 0.928, z + 0.003, z + 0.033, 0.042)
    _scheibe(t, M, -0.898, -0.022, 0.114, 0.886, z + 0.018, k.zust, k.rng)
    t.box(M["BESCHLAG"], -0.075, -0.045, 0.40, 0.60, z + 0.033, z + 0.046, ch=0.006, col=False)     # Griffleiste
    t.box(M["BESCHLAG_D"], -0.067, -0.053, 0.42, 0.58, z + 0.046, z + 0.048, ch=0.0, col=False)
    t.xform(({}, 0), None, (-dp[0], -dp[1], -dp[2])); t.cols.clear()
    # Theke aussen mit Zahlmulde, Ablage innen
    vz = min(z + 0.24, 0.5); hz = max(z - 0.17, -0.5)
    mx0, mx1, mz0, mz1 = -0.64, -0.3, z + 0.075, vz - 0.025
    for a, c, d, e in ((-0.98, mx0, z + 0.05, vz), (mx1, 0.98, z + 0.05, vz), (mx0, mx1, z + 0.05, mz0), (mx0, mx1, mz1, vz)):
        R.box(stahl, a, c, 0.012, 0.052, d, e, ch=0.004, col=False)
    R.box(stahl, mx0, mx1, 0.012, 0.022, mz0, mz1, ch=0.0, col=False)                                 # Muldenboden
    R.box(stahl, -0.98, 0.98, 0.0, 0.052, vz - 0.012, vz, ch=0.003, col=False)                        # Tropfkante
    R.box(M["RAHMEN"], -0.98, 0.98, 0.02, 0.05, hz, z - 0.05, ch=0.004, col=False)
    # Kollision: eine Wandplatte und die Theke (Fluegel zu)
    R.cols.append(("box", (-1.0, 1.0, 0.0, 1.0, z - 0.05, z + 0.05)))
    R.cols.append(("box", (-0.98, 0.98, 0.0, 0.052, z + 0.05, vz)))
    return Teil(R, teile={"fluegel": (t, dp)}, clips=[schiebe("fluegel", (0.86, 0.0, 0.0), dauer=1.0)])


if __name__ == "__main__":
    raise SystemExit(FAM.main())
