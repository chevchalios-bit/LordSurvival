# -*- coding: utf-8 -*-
"""Kiosk-/Nachtschalter-Schiebefenster 2x1 (Tankstelle, Master v19 Kap. 04d): Alu-Rahmen, fester Fluegel mit Sprechgitter,
Schiebefluegel auf vorderer Schiene (Clips open/close), Edelstahl-Zahlteller, 3 Lagen, 4 Zustaende. CC0, keine Fab-Texturen.
Aufruf: python p40_kiosk_fenster.py <ausgabe> [--muster] [--zugaenge ../../game/assets/neue_bloecke/zugaenge_bb1.json]"""
import io, math
import numpy as np
from PIL import Image, ImageFilter
from familie import Familie, Teil, schiebe
from glbbau import Mesh, Mat
import cc0mat as C
import p22_fenster as F22

GLAS_ZUSTAND = {"heil": "heil", "verwittert": "verschmutzt", "beschaedigt": "gesprungen", "zerstoert": "zerbrochen"}
FAM = Familie("ls_block_kiosk", varianten=["schiebefenster"], groessen=["2x1"], tiefe=0.36,
              lage_z={"mitte": 0.0, "vorn": 0.32, "hinten": -0.44}, liefer="bb1/kiosk",
              quellen=["ambientCG CC0", "eigene Texturen"])


def _jpg(a, q=90):
    return C._jpg(Image.fromarray(np.clip(a, 0, 255).astype(np.uint8)), q)


def _noise(seed, n, f, fy=None):
    g = np.random.default_rng(seed).random((fy or f, f))
    return np.asarray(Image.fromarray((g * 255).astype(np.uint8)).resize((n, n), Image.BICUBIC), np.float32) / 255.0


def _normal(h, k):
    dx = (np.roll(h, -1, 1) - np.roll(h, 1, 1)) * k; dy = (np.roll(h, -1, 0) - np.roll(h, 1, 0)) * k
    return np.stack([128 - dx, 128 + dy, np.full(h.shape, 255.0)], -1)


def _kratzer(seed, n, anzahl, laenge, kreis=False):
    """Feine Striche 0..1; kreis=True: Bogenkratzer (Muenzen/Lappen) um die Kachelmitte."""
    r = np.random.default_rng(seed); k = np.zeros((n, n), np.float32)
    for _ in range(anzahl):
        x, y = r.uniform(0, n, 2); a = r.uniform(-0.6, 0.6); L = int(r.integers(*laenge)); t = r.uniform(0.4, 1.0)
        if kreis: a = math.atan2(y - n / 2, x - n / 2) + math.pi / 2
        for s in range(L):
            if kreis: a += 2.0 / n
            x += math.cos(a); y += math.sin(a)
            k[int(y) % n, int(x) % n] = max(k[int(y) % n, int(x) % n], t * math.sin(math.pi * (s + 1) / (L + 1)) ** 0.5)
    return k


_ST = {}
def _stahl(art, verw):
    """Gebuersteter Edelstahl: 'flaeche' (Theke), 'rand' (blank gegriffen), 'mulde' (Muenzabrieb, Dreck am Rand, UV 0..1)."""
    key = (art, verw)
    if key in _ST: return _ST[key]
    n = 256
    strich = (_noise(5, n, 6, 200) - 0.5) * 0.45
    kr = _kratzer(11, n, 140 if art == "mulde" else 45, (14, 70), art == "mulde")
    basis = {"flaeche": (146, 148, 150), "rand": (206, 208, 208), "mulde": (112, 112, 110)}[art]
    a = np.array(basis, np.float32) * (1 + 0.22 * strich)[..., None] + (kr * (75 if art == "mulde" else 45))[..., None]
    ro = {"flaeche": 92.0, "rand": 55.0, "mulde": 105.0}[art] + 60 * strich - 30 * kr
    me = np.full((n, n), 225.0)
    y, x = np.mgrid[0:n, 0:n] / (n - 1)
    dreck = np.zeros((n, n))
    if art == "mulde":
        rand = np.clip(1 - np.minimum(np.minimum(x, 1 - x), np.minimum(y, 1 - y)) / (0.22 if verw else 0.13), 0, 1)
        dreck = np.clip(rand * (0.45 + 0.8 * _noise(13, n, 18)) * (0.95 if verw else 0.6), 0, 0.9)
        blank = np.clip(1 - np.hypot((x - 0.5) / 0.36, (y - 0.5) / 0.4), 0, 1) ** 0.7     # Abrieb: blanke Mitte
        a += (blank * (48 if not verw else 28))[..., None]; ro = ro - 45 * blank
    if verw:
        dreck = np.clip(dreck + np.clip((_noise(17, n, 9) * 0.6 + _noise(19, n, 46) * 0.4 - 0.5) * 3.2, 0, 1) * (0.35 if art == "rand" else 0.7), 0, 0.9)
        a = a * np.array((0.90, 0.86, 0.78) if art == "rand" else (0.84, 0.79, 0.70), np.float32)
    a = a * (1 - dreck[..., None]) + np.array((74, 60, 40), np.float32) * dreck[..., None]
    ro = ro * (1 - dreck) + 215 * dreck; me = me * (1 - 0.85 * dreck)
    orm = np.stack([np.full((n, n), 255.0), np.clip(ro, 20, 250), me], -1)
    nm = "ls_edelstahl_theke_%s%s" % (art, "_v" if verw else "")
    m = Mat(nm, nm, custom=(_jpg(a), _jpg(_normal(strich * 0.25 - kr * 0.6, 90)), _jpg(orm)), metal=1.0, rough=1.0, uv=2.0)
    m.noatlas = True; _ST[key] = m; return m


def _fleckmat(name, farbe, dunkel, rough, seed, metal=0.0):
    """Gefleckte Flaeche (Schmutz, Rost, vergilbte Dichtung)."""
    if name in _ST: return _ST[name]
    n = 64; f = np.clip(_noise(seed, n, 9) * 0.6 + _noise(seed + 1, n, 30) * 0.4, 0, 1)
    f = np.clip((f - 0.35) * 2.4, 0, 1)[..., None]
    a = np.array(farbe, np.float32) * (1 - f) + np.array(dunkel, np.float32) * f
    orm = np.stack([np.full((n, n), 255.0), np.full((n, n), rough * 255.0), np.full((n, n), metal * 255.0)], -1)
    m = Mat(name, name, custom=(_jpg(a), _jpg(_normal(f[..., 0], 40)), _jpg(orm)), metal=1.0, rough=1.0, uv=8.0)
    m.noatlas = True; _ST[name] = m; return m


def _altglas(seite):
    """Verwitterte Scheibe (UV 0..1 je Fluegel): Schmutzrand, Bodensatz, Regenlaeufe, Kratzer; Deckung je Pixel im Alphakanal."""
    key = ("glas", seite)
    if key in _ST: return _ST[key]
    n = 512; r = np.random.default_rng(900 + seite)
    y, x = np.mgrid[0:n, 0:n] / (n - 1)                                        # y = 0 oben
    wolke = _noise(31 + seite, n, 7) * 0.6 + _noise(33 + seite, n, 40) * 0.4
    rand = np.clip(1 - np.minimum(np.minimum(x, 1 - x), 1 - y) / 0.16, 0, 1) ** 1.3 * (0.35 + 1.0 * wolke)
    boden = np.clip((y - 0.62) / 0.38, 0, 1) ** 1.8 * (0.25 + 1.0 * _noise(35 + seite, n, 14))
    lauf = np.zeros((n, n))
    for _ in range(14):
        cx = r.uniform(0.03, 0.97); w = r.uniform(0.004, 0.014); oben = r.uniform(0, 0.25); ln = r.uniform(0.25, 0.75)
        d = np.abs(x - cx - 0.006 * np.sin(y * r.uniform(9, 24)))
        lauf = np.maximum(lauf, np.clip(1 - d / w, 0, 1) * ((y > oben) & (y < oben + ln)) * np.clip((y - oben) / ln, 0, 1) * r.uniform(0.55, 1.0))
    tropf = np.clip((_noise(37 + seite, n, 110) - 0.74) * 5, 0, 1) * 0.35
    dreck = np.clip(0.95 * rand + 0.8 * boden + lauf + tropf + 0.12 * wolke, 0, 1)
    kr = _kratzer(41 + seite, n, 34, (12, 90)) * 0.5
    zk = _kratzer(43 + seite, n, 3, (170, 330)) * 0.85                          # wenige lange Kratzer
    kr = np.maximum(kr, zk)
    kr = np.asarray(Image.fromarray((kr * 255).astype(np.uint8)).filter(ImageFilter.GaussianBlur(0.6)), np.float32) / 255.0 * 1.25
    kr = np.clip(kr, 0, 1)
    a = np.array((150, 170, 170), np.float32) * np.ones((n, n, 1))
    a = a * (1 - dreck[..., None]) + np.array((98, 90, 70), np.float32) * dreck[..., None]
    a = a * (1 - kr[..., None]) + np.array((214, 220, 218), np.float32) * kr[..., None]
    alpha = np.clip(0.30 + 0.55 * dreck + 0.42 * kr, 0, 0.9)
    b = io.BytesIO(); Image.fromarray(np.dstack([np.clip(a, 0, 255), alpha * 255]).astype(np.uint8), "RGBA").save(b, "PNG", optimize=True)
    orm = np.stack([np.full((n, n), 255.0), 30 + 190 * dreck + 120 * kr, np.zeros((n, n))], -1)
    nm = "ls_kioskglas_alt%d" % seite
    m = Mat(nm, nm, custom=(b.getvalue(), _jpg(_normal(-kr, 120), 88), _jpg(orm, 85)), metal=1.0, rough=1.0, alpha=1.0, double=True)
    m.noatlas = True; _ST[key] = m; return m


def _ring(m, mat, x0, x1, y0, y1, z0, z1, b=0.011):
    """Glasdichtung: Wulst rund um die Scheibe."""
    for a, c, d, e in ((x0, x1, y0, y0 + b), (x0, x1, y1 - b, y1), (x0, x0 + b, y0 + b, y1 - b), (x1 - b, x1, y0 + b, y1 - b)):
        m.box(mat, a, c, d, e, z0, z1, ch=0.0, col=False)


def _scheibe_pv(m, mat, p, hint=(0, 0, 1)):
    m.tri(mat, p[0], p[1], p[2], hint=hint, uvs=[(0, 1), (1, 1), (1, 0)])
    m.tri(mat, p[0], p[2], p[3], hint=hint, uvs=[(0, 1), (1, 0), (0, 0)])


def _schraube(m, k, x, y, z):
    """Schraubenkopf mit Schlitz; ab verwittert Rosthof und Rostfahne nach unten."""
    alt = k.alt
    kopf = _fleckmat("ls_schraube_rost", (112, 74, 48), (70, 42, 26), 0.75, 71, 0.5) if alt else _fleckmat("ls_schraube", (150, 152, 154), (112, 112, 110), 0.4, 73, 0.9)
    if alt:
        rost = _fleckmat("ls_rostansatz", (122, 74, 42), (80, 46, 26), 0.9, 75)
        n = 9; r = [k.rng.uniform(0.010, 0.017) for _ in range(n)]
        P = [(x + r[i] * math.cos(i * math.tau / n), y + r[i] * math.sin(i * math.tau / n), z + 0.0006) for i in range(n)]
        for i in range(n): m.tri(rost, (x, y, z + 0.0006), P[i], P[(i + 1) % n], hint=(0, 0, 1))
        L = min(k.rng.uniform(0.025, 0.06), y - 0.004); b = k.rng.uniform(0.0045, 0.008)
        m.tri(rost, (x - b, y - 0.004, z + 0.0008), (x + b, y - 0.004, z + 0.0008), (x + b * k.rng.uniform(-0.5, 0.5), y - L, z + 0.0008), hint=(0, 0, 1))
    m.tube(kopf, (x, y, z), (x, y, z + 0.0035), 0.0085, segs=8, col=False)
    a = k.rng.uniform(0, 3.14); dx, dy = 0.0065 * math.cos(a), 0.0065 * math.sin(a)
    m.tube(C.flach((28, 24, 20), "ls_schraubschlitz", 0.8), (x - dx, y - dy, z + 0.0037), (x + dx, y + dy, z + 0.0037), 0.0014, segs=4, caps=False, col=False)


def _fugendreck(m, k, x0, x1, y0, y1, z, menge=1.0):
    """Schmutzkeile in den Ecken und eine unregelmaessige Kruste in der unteren Fuge einer Scheibe."""
    d = _fleckmat("ls_fugenschmutz", (76, 66, 48), (42, 36, 24), 0.95, 81)
    for cx, cy, sx, sy, g in ((x0, y0, 1, 1, 0.12), (x1, y0, -1, 1, 0.1), (x0, y1, 1, -1, 0.05), (x1, y1, -1, -1, 0.055)):
        g *= menge
        pts = [(cx + sx * g * k.rng.uniform(0.8, 1.3), cy), (cx + sx * g * 0.45, cy + sy * g * k.rng.uniform(0.15, 0.3)),
               (cx + sx * g * k.rng.uniform(0.15, 0.3), cy + sy * g * 0.4), (cx, cy + sy * g * k.rng.uniform(0.7, 1.1))]
        for a, b in zip(pts, pts[1:]): m.tri(d, (cx, cy, z), (a[0], a[1], z), (b[0], b[1], z), hint=(0, 0, 1))
    xs = np.linspace(x0, x1, 22); h = [k.rng.uniform(0.003, 0.014) * menge for _ in xs]
    for i in range(len(xs) - 1):
        m.quad(d, (xs[i], y0, z), (xs[i + 1], y0, z), (xs[i + 1], y0 + h[i + 1], z), (xs[i], y0 + h[i], z), hint=(0, 0, 1))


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


def _sprung(m, M, x0, x1, y0, y1, z, rng):
    """Sprung mit Strahlen von einem Einschlag (wie in _scheibe, ohne die Glasplatte)."""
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
    stahl, blank, wanne = _stahl("flaeche", k.alt), _stahl("rand", k.alt), _stahl("mulde", k.alt); z = k.zc; R = Mesh()
    dicht = M["DICHT"]
    if k.alt:                                                  # vergilbte, ausgehaertete Dichtung
        M["DICHT"] = _fleckmat("ls_dichtung_vergilbt", (112, 100, 68), (66, 58, 40), 0.85, 61); dicht = M["DICHT"]
    _rahmen(R, M, -1.0, 1.0, 0.0, 1.0, z - 0.05, z + 0.05, 0.06)
    for y in (0.06, 0.928):                                   # zwei Laufschienen unten und oben
        for dz in (-0.022, 0.018):
            R.box(M["BESCHLAG_D"], -0.94, 0.94, y, y + 0.012, z + dz - 0.003, z + dz + 0.003, ch=0.0, col=False)
    # fester Fluegel rechts (hintere Schiene) mit Sprechgitter
    _rahmen(R, M, -0.02, 0.94, 0.072, 0.928, z - 0.037, z - 0.007, 0.038)
    if k.alt and k.zust != "zerstoert":
        _scheibe_pv(R, _altglas(1), [(0.018, 0.11, z - 0.018), (0.902, 0.11, z - 0.018), (0.902, 0.89, z - 0.018), (0.018, 0.89, z - 0.018)])
    if not (k.alt and k.zust != "zerstoert"):
        _scheibe(R, M, 0.018, 0.902, 0.11, 0.89, z - 0.022, k.zust, k.rng)
    elif k.zust == "beschaedigt":
        _sprung(R, M, 0.018, 0.902, 0.11, 0.89, z - 0.022, k.rng)
    if k.alt and k.zust != "zerstoert": _fugendreck(R, k, 0.02, 0.90, 0.112, 0.888, z - 0.0125)
    if k.zust != "zerstoert":
        _ring(R, dicht, 0.018, 0.902, 0.11, 0.89, z - 0.018, z - 0.014)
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
    if k.alt and k.zust != "zerstoert":
        _scheibe_pv(t, _altglas(0), [(-0.898, 0.114, z + 0.022), (-0.022, 0.114, z + 0.022), (-0.022, 0.886, z + 0.022), (-0.898, 0.886, z + 0.022)])
        if k.zust == "beschaedigt": _sprung(t, M, -0.898, -0.022, 0.114, 0.886, z + 0.0177, k.rng)
    else:
        _scheibe(t, M, -0.898, -0.022, 0.114, 0.886, z + 0.018, k.zust, k.rng)
    if k.zust != "zerstoert": _ring(t, dicht, -0.898, -0.022, 0.114, 0.886, z + 0.022, z + 0.026)
    if k.alt and k.zust != "zerstoert": _fugendreck(t, k, -0.896, -0.024, 0.116, 0.884, z + 0.0275)
    for x, y in ((-0.919, 0.093), (-0.001, 0.093), (-0.919, 0.907), (-0.001, 0.907)): _schraube(t, k, x, y, z + 0.033)
    t.box(M["BESCHLAG"], -0.075, -0.045, 0.40, 0.60, z + 0.033, z + 0.046, ch=0.006, col=False)     # Griffleiste
    t.box(M["BESCHLAG_D"], -0.067, -0.053, 0.42, 0.58, z + 0.046, z + 0.048, ch=0.0, col=False)
    if k.zust in ("beschaedigt", "zerstoert"):                  # v2: Schiebefluegel aus der Schiene gesprungen, schief
        ang = math.radians(2.4 if k.zust == "beschaedigt" else 6.0); dy_ = 0.0 if k.zust == "beschaedigt" else -0.02
        ca, sa = math.cos(ang), math.sin(ang)
        for d in t.prims.values():
            d["P"] = [np.array([dp[0] + (q[0] - dp[0]) * ca - (q[1] - dp[1]) * sa, min(max(dp[1] + (q[0] - dp[0]) * sa + (q[1] - dp[1]) * ca + dy_, 0.003), 0.998), q[2]]) for q in d["P"]]
    t.xform(({}, 0), None, (-dp[0], -dp[1], -dp[2])); t.cols.clear()
    # Theke aussen mit Zahlteller als kleine eigene Theke (v2 18.12.: erhabener Sockel mit Rand und Gummimatte statt Mulde)
    vz = min(z + 0.24, 0.5); hz = max(z - 0.17, -0.5)
    mx0, mx1, mz0, mz1 = -0.68, -0.24, z + 0.068, vz - 0.022
    zer, bes = k.zust == "zerstoert", k.zust == "beschaedigt"
    rechts = 0.45 if zer else 0.98                                           # zerstoert: rechtes Thekenblech weggerissen und nach unten gebogen
    for a_, c_, d_, e_ in ((-0.98, mx0, z + 0.05, vz), (mx1, rechts, z + 0.05, vz), (mx0, mx1, z + 0.05, mz0), (mx0, mx1, mz1, vz)):
        R.box(stahl, a_, c_, 0.012, 0.052, d_, e_, ch=0.004, col=False)
    R.box(stahl, mx0, mx1, 0.012, 0.052, mz0, mz1, ch=0.0, col=False)        # Fuellung unter dem Zahlteller
    if zer:
        R.quad(stahl, (0.45, 0.052, z + 0.05), (0.45, 0.052, vz), (0.64, 0.0, vz - 0.06), (0.64, 0.0, z + 0.09), hint=(0.4, 1, 0.3))
        R.quad(stahl, (0.45, 0.012, z + 0.05), (0.64, 0.0, z + 0.09), (0.64, 0.0, vz - 0.06), (0.45, 0.012, vz), hint=(0.4, -1, 0.3))
    gummi = C.flach((34, 33, 31), "ls_gummimatte", 0.9)
    px0, px1, pz0, pz1 = mx0 - 0.025, mx1 + 0.025, mz0 - 0.025, mz1 + 0.018
    if bes: px1 = mx1 - 0.07                                                  # beschaedigt: rechte Ecke des Sockels abgebrochen
    if not zer:
        R.box(stahl, px0, px1, 0.052, 0.090, pz0, pz1, ch=0.008, col=False)                      # der Sockel (Zahlteller-Theke), 3,8 cm hoch
        for a_, c_, d_, e_ in ((px0, px1, pz0, pz0 + 0.012), (px0, px1, pz1 - 0.012, pz1), (px0, px0 + 0.012, pz0, pz1), (px1 - 0.012, px1, pz0, pz1)):
            if bes and a_ > mx1 - 0.2 and d_ == pz0 and False: continue
            R.box(blank, a_, c_, 0.088, 0.096, d_, e_, ch=0.003, col=False)                       # erhabener, blank gegriffener Rand
        gx1 = px1 - 0.012
        R.box(gummi, px0 + 0.012, gx1, 0.088, 0.0915, pz0 + 0.012, pz1 - 0.012, ch=0.0, col=False)   # Gummimatte
        for i in range(1, 9):                                                                        # Rillen quer zur Entnahmerichtung
            zz = pz0 + 0.012 + (pz1 - pz0 - 0.024) * i / 9
            R.box(gummi, px0 + 0.012, gx1, 0.0915, 0.0932, zz - 0.003, zz + 0.003, ch=0.0, col=False)
        for q in range(2 + (2 if not k.alt else 0)):                                              # ein paar Muenzen
            cxm = k.rng.uniform(px0 + 0.05, gx1 - 0.04); czm = k.rng.uniform(pz0 + 0.04, pz1 - 0.04); w_ = k.rng.uniform(0, 3.1)
            R.tube(blank, (cxm, 0.0932, czm), (cxm + 0.0011 * math.cos(w_), 0.0948, czm + 0.0011 * math.sin(w_)), 0.011 + 0.003 * (q % 2), segs=10, col=False)
        if bes:                                                                                   # Bruchflaeche: gezackte Kante und Splitter
            for q in range(5):
                zq = pz0 + (pz1 - pz0) * (q + 0.5) / 5
                R.tri(stahl, (px1, 0.052, zq - 0.012), (px1, 0.090, zq), (px1 + 0.025 + 0.02 * (q % 2), 0.052, zq + 0.01), hint=(1, 0.3, 0))
    else:                                                                                         # nur der Stumpf mit aufgebogenem Rand
        R.box(stahl, px0, px0 + 0.20, 0.052, 0.060, pz0, pz1, ch=0.003, col=False)
        for q in range(3):
            x0_ = px0 + 0.02 + 0.07 * q; zq = pz0 + 0.02 * q
            R.quad(blank, (x0_, 0.058, zq), (x0_ + 0.05, 0.058, zq), (x0_ + 0.055, 0.12 + 0.02 * q, zq + 0.06), (x0_ + 0.005, 0.10 + 0.02 * q, zq + 0.07), hint=(0, 0.5, 1))
    if zer or bes:                                                                                # Glasscherben auf der Theke
        for q in range(9 if zer else 4):
            sx = k.rng.uniform(-0.9, 0.4); sz = k.rng.uniform(z + 0.06, vz - 0.03); g_ = k.rng.uniform(0.02, 0.06); w_ = k.rng.uniform(0, 6.28)
            R.tri(M["SCHERBE"], *[(sx + g_ * math.cos(w_ + t_ * 2.09), 0.0535 if sx < mx0 - 0.03 or sx > mx1 + 0.03 else 0.0975, sz + g_ * 0.7 * math.sin(w_ + t_ * 2.09)) for t_ in range(3)], hint=(0, 1, 0))
    ein = 0.0; o = u = None
    R.box(stahl, -0.98, 0.98, 0.0, 0.052, vz - 0.014, vz, ch=0.003, col=False)                        # Tropfkante
    R.box(blank, -0.979, 0.979, 0.049, 0.057, vz - 0.016, vz - 0.001, ch=0.003, col=False)            # Vorderkante (Abrieb)
    if k.alt:                                                  # Dreck am Fuss der Flaechen, Kruemel auf der Theke und in der Mulde
        d = _fleckmat("ls_fugenschmutz", (76, 66, 48), (42, 36, 24), 0.95, 81)
        for i in range(70):
            x = k.rng.uniform(-0.95, 0.95); zz = k.rng.uniform(z + 0.052, vz - 0.02); g = k.rng.uniform(0.004, 0.014)
            if i < 40: zz = z + 0.052 + k.rng.uniform(0, 0.014)
            yy = 0.0526
            if px0 - 0.01 < x < px1 + 0.01 and pz0 - 0.01 < zz < pz1 + 0.01 and not zer: continue
            w = k.rng.uniform(0, 6.28)
            R.tri(d, *[(x + g * math.cos(w + q * 2.09), yy, zz + g * 0.6 * math.sin(w + q * 2.09)) for q in range(3)], hint=(0, 1, 0))
    if k.alt:                                                   # v2: Rostfahnen und Wasserflecken auf der Theke
        rost = _fleckmat("ls_rostansatz", (122, 74, 42), (80, 46, 26), 0.9, 75)
        for q in range(6 if not zer else 3):
            x0_ = k.rng.uniform(-0.9, 0.4) if zer else k.rng.uniform(-0.9, 0.9)
            if not zer and px0 - 0.03 < x0_ < px1 + 0.03: x0_ = px1 + 0.08 + 0.1 * q * 0.1
            if x0_ > rechts - 0.03: continue
            z0_ = z + 0.056; ln = k.rng.uniform(0.07, 0.16); bq = k.rng.uniform(0.01, 0.03)
            R.tri(rost, (x0_ - bq, 0.0527, z0_), (x0_ + bq, 0.0527, z0_), (x0_ + bq * k.rng.uniform(-0.6, 0.6), 0.0527, min(z0_ + ln, vz - 0.02)), hint=(0, 1, 0))
    for x in (-0.97, -0.49, 0.0, 0.49, 0.97):
        for y in (0.03, 0.97): _schraube(R, k, x, y, z + 0.05)
    for y in (0.36, 0.64):
        for x in (-0.97, 0.97): _schraube(R, k, x, y, z + 0.05)
    for x, y in ((0.001, 0.091), (0.921, 0.091), (0.001, 0.909), (0.921, 0.909)): _schraube(R, k, x, y, z - 0.007)
    R.box(M["RAHMEN"], -0.98, 0.98, 0.02, 0.05, hz, z - 0.05, ch=0.004, col=False)
    # Kollision: eine Wandplatte und die Theke (Fluegel zu)
    R.cols.append(("box", (-1.0, 1.0, 0.0, 1.0, z - 0.05, z + 0.05)))
    R.cols.append(("box", (-0.98, 0.98, 0.0, 0.052, z + 0.05, vz)))
    return Teil(R, teile={"fluegel": (t, dp)}, clips=[schiebe("fluegel", (0.86, 0.0, 0.0), dauer=1.0)])


if __name__ == "__main__":
    raise SystemExit(FAM.main())
