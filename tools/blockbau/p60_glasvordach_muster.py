"""MUSTER Glasvordach mit Abhaengung (Master v19 Kap. 04d/13d): Geometrie und Material aus p44, aber ohne die Streben von unten,
Dach 20 cm tiefer in der Zelle, darueber zwei Zugstangen schraeg zur Wand mit Wandanker, Gabelkopf und Spannschloss.
Gleiche IDs, Breite und Ausladung. NICHT ausgerollt, nicht im Index.
Aufruf: python p60_glasvordach_muster.py <ausgabe>"""
import math, os, sys
import numpy as np
import p44_vordach as W
from familie import Familie, Teil
from glbbau import Mesh, EXTERN_TEX

SENKEN = 0.20
W.STUETZEN = False


def stange(R, a, b, art, rost):
    """Zugstange a (Wandoese) -> b (Oese vorn). art: heil | schlaff (Spannschloss gerissen) ."""
    st_m = W.mat("stahl", "heil" if rost == 0 else "verwittert"); alu = W.mat("alu", "heil")
    a, b = np.array(a, float), np.array(b, float); d = (b - a) / np.linalg.norm(b - a); L = float(np.linalg.norm(b - a))
    quer = np.array([1.0, 0.0, 0.0]); auf = np.cross(quer, d)

    def gabel(p, r):                                                       # Gabelkopf mit Bolzen quer
        for s in (-1, 1): W.rohr(R, st_m, p - r * 0.028 + quer * s * 0.011, p + r * 0.012 + quer * s * 0.011, 0.0065, 8)
        W.rohr(R, alu, p - quer * 0.022, p + quer * 0.022, 0.0065, 8)
        W.rohr(R, st_m, p - r * 0.040, p - r * 0.022, 0.013, 8)

    def schloss(m):                                                        # offenes Spannschloss: zwei Stege, zwei Muffen, Kontermuttern
        for s in (-1, 1): W.rohr(R, st_m, m - d * 0.055 + auf * s * 0.0135, m + d * 0.055 + auf * s * 0.0135, 0.0062, 6)
        for s in (-1, 1):
            W.rohr(R, st_m, m + d * s * 0.046, m + d * s * 0.072, 0.0185, 8)
            W.rohr(R, st_m, m + d * s * 0.078, m + d * s * 0.090, 0.0155, 6)
            W.rohr(R, alu, m + d * s * 0.020, m + d * s * 0.046, 0.0055, 6)   # Gewindeenden im Schloss

    gabel(a, -d)
    m = a + d * L * 0.42
    if art == "heil":
        gabel(b, d)
        W.rohr(R, st_m, a + d * 0.01, m - d * 0.07, 0.0105, 8); W.rohr(R, st_m, m + d * 0.07, b - d * 0.01, 0.0105, 8)
        schloss(m)
    else:                                                                  # rechte Haelfte fehlt: Schloss haengt an der oberen Stange
        k = a + np.array([0.02, -L * 0.40, 0.10])
        W.rohr(R, st_m, a, k, 0.0105, 8)
        d = (k - a) / np.linalg.norm(k - a); auf = np.cross(quer, d); schloss(k + d * 0.06)


def anker(R, x, y, st):
    """Wandanker: Platte buendig auf der Wand, zwei Sechskantanker, Lasche mit Oese."""
    stm = W.mat("stahl", "heil" if st == 0 else "verwittert")
    W.quader(R, stm, x - 0.04, x + 0.04, y - 0.055, y + 0.045, 0.0, 0.012, 0.004)
    W.quader(R, stm, x - 0.006, x + 0.006, y - 0.028, y + 0.016, 0.010, 0.046, 0.003)
    for dx in (-0.027, 0.027): W.schraube(R, x + dx, y + 0.022, 0.012, st, 0.008)
    W.schraube(R, x, y - 0.042, 0.012, st, 0.008)
    return (x, y - 0.008, 0.034)


def baue(k, ecke):
    st = W.ZNR[k.zust]
    t = W.baue_vordach(k, "glas", ecke); R = t.rahmen
    for d in R.prims.values():
        d["P"] = [np.array([p[0], max(p[1] - SENKEN, 0.004), p[2]]) for p in d["P"]]
    cols = [(a, (x0, x1, max(y0 - SENKEN, 0.0), y1 - SENKEN, z0, z1)) for a, (x0, x1, y0, y1, z0, z1) in R.cols]
    xs = 0.46 if ecke else 1.46
    vz = 0.56; vy = W.yd(vz) - SENKEN + 0.030
    ya = 0.952                                    # Ankerplatte endet bei y 0,997: in der Zelle
    piv = np.array([0.0, 0.985, 0.02]); M = W.P.dreh_x(math.radians(46 if ecke else 40))
    for x in (-xs, xs):
        a = anker(R, x, ya, st)
        oese = W.mat("stahl", "heil" if st == 0 else "verwittert")
        if st < 3:
            W.quader(R, oese, x - 0.006, x + 0.006, vy - 0.045, vy + 0.012, vz - 0.022, vz + 0.022, 0.003)
            stange(R, a, (x, vy, vz), "schlaff" if (st == 2 and x > 0) else "heil", st)
        elif x < 0:                                                        # traegt das abgeklappte Feld
            ziel = piv + M @ (np.array([x, vy + SENKEN, vz]) - piv); ziel[1] = max(ziel[1] - SENKEN, 0.03)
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
