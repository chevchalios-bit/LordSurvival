"""Glaettung und Ausrundung fuer eigene Netze (glbbau.py bleibt unveraendert)."""
import math
import numpy as np


def glaetten(R, mats, winkel=45.0):
    """Vertex-Normalen der Materialien mats ueber gleiche Orte mitteln (flaechengewichtet); Kanten ueber 'winkel' Grad bleiben hart."""
    grenze = math.cos(math.radians(winkel))
    for m in mats:
        d = R.prims.get(m)
        if not d: continue
        P = np.array(d["P"], float); N = np.array(d["N"], float); I = np.array(d["I"]).reshape(-1, 3)
        fl = np.cross(P[I[:, 1]] - P[I[:, 0]], P[I[:, 2]] - P[I[:, 0]])
        gew = np.zeros(len(P))
        for k in range(3): np.add.at(gew, I[:, k], np.linalg.norm(fl, axis=1))
        orte = {}
        for i, p in enumerate(np.round(P, 4)): orte.setdefault(tuple(p), []).append(i)
        neu = N.copy()
        for ids in orte.values():
            if len(ids) < 2: continue
            n = N[ids]; w = (n @ n.T > grenze) * gew[ids]
            s = w @ n; l = np.linalg.norm(s, axis=1)
            neu[ids] = np.where(l[:, None] > 1e-12, s / np.maximum(l, 1e-12)[:, None], n)
        d["N"] = [tuple(map(float, x)) for x in neu]


def runden(punkte, r, teile=4, offen=False):
    """Ecken eines Linienzugs [(x, y)] ab 20 Grad Knick mit Radius ~r ausrunden (quadratische Bezierkurve)."""
    out = []; n = len(punkte)
    for i, p in enumerate(punkte):
        p = np.array(p, float)
        if offen and (i == 0 or i == n - 1): out.append(tuple(p)); continue
        a = np.array(punkte[i - 1], float) - p; b = np.array(punkte[(i + 1) % n], float) - p
        la, lb = float(np.linalg.norm(a)), float(np.linalg.norm(b))
        if float(-a @ b) / (la * lb) > math.cos(math.radians(20)): out.append(tuple(p)); continue
        q0 = p + a / la * min(r, 0.42 * la); q1 = p + b / lb * min(r, 0.42 * lb)
        for k in range(teile + 1):
            t = k / teile
            out.append(tuple(q0 * (1 - t) ** 2 + p * 2 * t * (1 - t) + q1 * t * t))
    return [(float(x), float(y)) for x, y in out]
