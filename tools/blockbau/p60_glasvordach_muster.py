"""MUSTER Glasvordach mit Abhaengung (Master v19 Kap. 04d/13d): Geometrie und Material aus p44, aber ohne die Streben von unten,
Dach 20 cm tiefer in der Zelle, darueber zwei Zugstangen schraeg zur Wand mit Wandanker, Gabelkopf und Spannschloss.
Gleiche IDs, Breite und Ausladung. NICHT ausgerollt, nicht im Index.
Aufruf: python p60_glasvordach_muster.py <ausgabe>"""
import math, os, sys
import numpy as np
import p44_vordach as W
from familie import Familie, Teil
from glbbau import Mesh, EXTERN_TEX

SENKEN = 0.0                                  # v2 (18.12.): Dach bleibt auf Originalhoehe, nichts wird abgesenkt
W.STUETZEN = False
K = 0.72                                      # Stangenstaerke gegenueber v1 (Zelle ist oben nur 1,0 m hoch)
YMAX = 1.0                                    # Wandprofil (Original bis 1,06) wird oberhalb 1,0 auf ein Viertel gestaucht -> max. 1,015


def rohr(R, m, p, q, r, n): W.rohr(R, m, p, q, r * K, n)


def stange(R, a, b, art, rost):
    """Zugstange a (Wandoese) -> b (Oese vorn), liegt flach ueber dem Glas. art: heil | schlaff (Spannschloss gerissen) ."""
    st_m = W.mat("stahl", "heil" if rost == 0 else "verwittert"); alu = W.mat("alu", "heil")
    a, b = np.array(a, float), np.array(b, float); d = (b - a) / np.linalg.norm(b - a); L = float(np.linalg.norm(b - a))
    quer = np.array([1.0, 0.0, 0.0]); auf = np.cross(quer, d)

    def gabel(p, r):                                                       # Gabelkopf mit Bolzen quer
        for s in (-1, 1): rohr(R, st_m, p - r * 0.028 + quer * s * 0.011, p + r * 0.012 + quer * s * 0.011, 0.0065, 8)
        rohr(R, alu, p - quer * 0.022, p + quer * 0.022, 0.0065, 8)
        rohr(R, st_m, p - r * 0.040, p - r * 0.022, 0.013, 8)

    def schloss(m):                                                        # offenes Spannschloss: zwei Stege, zwei Muffen, Kontermuttern
        for s in (-1, 1): rohr(R, st_m, m - d * 0.055 + auf * s * 0.0135 * K, m + d * 0.055 + auf * s * 0.0135 * K, 0.0062, 6)
        for s in (-1, 1):
            rohr(R, st_m, m + d * s * 0.046, m + d * s * 0.072, 0.0185, 8)
            rohr(R, st_m, m + d * s * 0.078, m + d * s * 0.090, 0.0155, 6)
            rohr(R, alu, m + d * s * 0.020, m + d * s * 0.046, 0.0055, 6)   # Gewindeenden im Schloss

    gabel(a, -d)
    m = a + d * L * 0.42
    if art == "heil":
        gabel(b, d)
        rohr(R, st_m, a + d * 0.01, m - d * 0.07, 0.0105, 8); rohr(R, st_m, m + d * 0.07, b - d * 0.01, 0.0105, 8)
        schloss(m)
    else:                                                                  # rechte Haelfte fehlt: Schloss haengt an der oberen Stange
        k = a + np.array([0.02, -L * 0.40, 0.10])
        rohr(R, st_m, a, k, 0.0105, 8)
        d = (k - a) / np.linalg.norm(k - a); auf = np.cross(quer, d); schloss(k + d * 0.06)


def anker(R, x, st):
    """Zuglasche auf der Vorderflaeche des Wandprofils (z 0,06): Platte, zwei Schrauben, Lasche mit Oese. Alles unter y 1,016."""
    stm = W.mat("stahl", "heil" if st == 0 else "verwittert")
    W.quader(R, stm, x - 0.036, x + 0.036, 0.962, 1.012, 0.060, 0.070, 0.004)
    W.quader(R, stm, x - 0.006, x + 0.006, 0.978, 1.002, 0.068, 0.094, 0.003)
    for dx in (-0.024, 0.024): W.schraube(R, x + dx, 0.997, 0.070, st, 0.0065)
    W.schraube(R, x, 0.972, 0.070, st, 0.0065)
    return (x, 0.990, 0.084)


def glas2(zust):
    """v2: Scheibe heller und klarer (weniger Deckkraft, helle Schmutzfarbe), Schmutzrand an Traufe und Seiten, Laubflecken im Schmutz."""
    key = ("scheibe", zust)
    if key in W._M: return W._M[key]
    P = W.P; st = W.ZNR[zust]; n = 512; xx, yy = np.meshgrid((np.arange(n) + 0.5) / n, (np.arange(n) + 0.5) / n)
    r = lambda s, fx, fy: P._noise(700 + s, n, n, fx, fy)
    wolke = np.clip((r(1, 7, 7) + 0.5 * r(2, 28, 28) - 0.92) * 1.6, 0, 1)
    lauf = np.clip((r(3, 46, 3) - 0.66) * 3.0, 0, 1) * (0.4 + 0.9 * r(4, 90, 24))
    pocken = np.clip((r(5, 120, 120) - 0.74) * 5, 0, 1)
    rinnrand = np.clip((yy - 0.80) / 0.20, 0, 1) ** 1.3 * (0.45 + r(6, 20, 20))                     # Schmutzband an der Traufe (v = 1 vorn)
    seitrand = np.clip((np.abs(xx - 0.5) - 0.40) / 0.10, 0, 1) * (0.3 + r(8, 16, 16))                # Schmutz an den Seitenholmen
    wandrand = np.clip((0.07 - yy) / 0.07, 0, 1) * (0.3 + r(9, 30, 30))                              # Staub an der Wandschiene
    laubfleck = np.clip((r(10, 14, 14) + 0.5 * r(11, 50, 50) - 1.12) * 6, 0, 1) * np.clip(yy * 1.4, 0, 1)   # dunkle Blattabdruecke
    mask = np.clip((0.05 + 0.10 * st) * (wolke * 2.0 + lauf * 1.5) + 0.08 * pocken + rinnrand * (0.30 + 0.12 * st) + seitrand * 0.30 + wandrand * 0.18 + laubfleck * (0.25 + 0.15 * st), 0, 0.85)
    a = P._misch(np.array([208, 212, 212], np.float32) * np.ones((n, n, 1), np.float32), (150, 136, 104), np.clip(mask * 1.6, 0, 1))   # klares helles Glas, Schmutz nur in der Maske
    a = P._misch(a, (70, 55, 30), np.clip(laubfleck * 0.8, 0, 1))
    nrm = np.zeros((n, n), np.float32)
    orm = np.dstack([np.full((n, n), 255.0), 20 + mask * 210, np.zeros((n, n))])
    m = W.Mat("ls_fensterglas_vordach_%s" % zust, "ls_fensterglas", custom=(P._jpg(a, 85), P._jpg(P._normal(nrm, 0.0), 70), P._jpg(orm, 85)),
              metal=1.0, rough=1.0, alpha=0.14 + 0.05 * st, double=True)
    W._M[key] = m; return m


W.glas = glas2


def laub_glas(R, st, rng, ecke):
    """Einzelne Blaetter auf der Scheibe (flache Faecher, 0,5 bis 1 cm ueber dem Glas), gehaeuft an Traufe und Seiten; nur in der Zelle."""
    if st == 3: return
    cols = [(104, 78, 36), (124, 92, 40), (80, 62, 32), (136, 112, 52), (64, 52, 30)]
    mats = [W.P.C.flach(c, "ls_laub_vordach_%d" % i, 0.9) for i, c in enumerate(cols)]
    hw = 0.54 if ecke else 1.5
    anz = {0: 5, 1: 16, 2: 20}[st] * (1 if not ecke else 1)
    if ecke: anz = max(3, anz // 3)
    n = 0
    while n < anz:
        z = 0.08 + 0.50 * (rng.random() ** 0.6)
        if rng.random() < 0.55: z = 0.46 + 0.14 * rng.random()                                       # Haeufung an der Traufe
        x = (rng.random() * 2 - 1) * (hw - 0.07)
        if st == 2 and not ecke and abs(x) < 0.52: continue                                          # nicht auf die Bruchstelle
        if abs(abs(x) - 0.5) < 0.04 and not ecke: continue                                           # nicht auf die Klemmleisten
        ang = rng.random() * 6.283; l = 0.05 + 0.04 * rng.random(); b = l * (0.35 + 0.15 * rng.random())
        y0 = W.yd(z) + 0.008; ts = 0.12 * (rng.random() - 0.5)
        pts = []
        for i in range(8):
            t = i / 8 * 6.283; u, v = math.cos(t) * l / 2, math.sin(t) * b / 2 * (1 - 0.25 * math.cos(t))
            lx, lz = u * math.cos(ang) - v * math.sin(ang), u * math.sin(ang) + v * math.cos(ang)
            pts.append(np.array([x + lx, y0 + 0.006 * math.sin(t * 2) * (1 if st else 0.5) + ts * lz, z + lz * 0.95]))
        c = np.array([x, y0 + 0.002, z]); m = mats[int(rng.integers(0, len(mats)))]
        for i in range(8): R.tri(m, c, pts[(i + 1) % 8], pts[i], hint=(0, 1, 0))
        n += 1


def baue(k, ecke):
    st = W.ZNR[k.zust]
    t = W.baue_vordach(k, "glas", ecke); R = t.rahmen
    for d in R.prims.values():                                             # Wandprofil und Schrauben ueber 1,0 stauchen (Ueberhang <= 0,02)
        d["P"] = [np.array([p[0], p[1] if p[1] <= YMAX else YMAX + (p[1] - YMAX) * 0.25, p[2]]) for p in d["P"]]
    cols = [(a, (x0, x1, y0, min(y1, 1.015), z0, z1)) for a, (x0, x1, y0, y1, z0, z1) in R.cols]
    laub_glas(R, st, np.random.default_rng(6001 + st + (10 if ecke else 0)), ecke)
    xs = 0.46 if ecke else 1.46
    vz = 0.56; vy = W.yd(vz) + 0.075                                       # vorn 7,5 cm ueber der Glasoberflaeche, Pfosten auf dem Rahmen
    piv = np.array([0.0, 0.985, 0.02]); M = W.P.dreh_x(math.radians(46 if ecke else 40))
    for x in (-xs, xs):
        a = anker(R, x, st)
        oese = W.mat("stahl", "heil" if st == 0 else "verwittert")
        if st < 3:
            W.quader(R, oese, x - 0.006, x + 0.006, W.yd(vz) - 0.004, vy + 0.010, vz - 0.014, vz + 0.014, 0.003)      # Pfosten mit Oese
            stange(R, a, (x, vy, vz), "schlaff" if (st == 2 and x > 0) else "heil", st)
        elif x < 0:                                                        # traegt das abgeklappte Feld
            ziel = piv + M @ (np.array([x, vy, vz]) - piv); ziel[1] = max(ziel[1], 0.03)
            stange(R, a, ziel, "heil", st)
        else:
            stange(R, a, (x, vy, vz), "schlaff", st)
    for d in R.prims.values():                                             # nichts hinter die Wandebene
        d["P"] = [np.array([p[0], p[1], max(p[2], 0.0)]) for p in d["P"]]
    R.cols = cols
    return Teil(R)


LISTE = {"ls_block_vordach_glas_gerade_3x1": ("3x1", False), "ls_block_vordach_glas_ecke_1x1": ("1x1", True)}


class Teile(Familie):
    def id(self, variante, groesse, lage, zust):
        return variante + ("" if zust == "heil" else "_" + zust)

    def auftraege(self, *a, **k):
        return [(v, g, None, z) for v, (g, _) in LISTE.items() for z in self.zustaende]


F = Teile("ls_block_vordach_glas", varianten=list(LISTE), lagen=(), tiefe=0.82, quellen=["ambientCG CC0: Metal063"])


@F.bauen
def bauen(k):
    return baue(k, LISTE[k.variante][1])


if __name__ == "__main__":
    EXTERN_TEX["dir"] = os.path.join(os.path.abspath(sys.argv[1]), "tex")
    os.makedirs(EXTERN_TEX["dir"], exist_ok=True)
    sys.exit(F.main())
