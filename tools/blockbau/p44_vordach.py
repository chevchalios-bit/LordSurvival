"""Alter Look, neu auf AAA (Master v19 Kap. 04d): Vordach Glas (gerade 3x1, Ecke 1x1), Vordach Wellblech (gerade 3x1) und Markise
(gerade 2x1, Ecke 1x1, Ende 1x1), je 4 Zustaende, gleiche IDs und Masse. Vorlage: remaster_w14_vordach_gefaelle / _glas_dichtungen /
_markise_stoff, sonst welle14. Farben = gemessene Mittelwerte der alten Texturen. Merkmalliste: E:/LordSurvival/_arbeit/p44/MERKMALE.md.
Lage: Wand bei z = 0, aussen = +Z (welle14 ragte nach -Z, hier um 180 Grad gedreht wie die Wellblech-Familie aus p1).
Texturen: ambientCG CC0 (Metal063, Carpet016) + eigenes Rauschen. Keine Fab-/Megascans-Daten.
Aufruf: python p44_vordach.py <ausgabe> [--zugaenge <datei>]"""
import math, sys
import numpy as np
import p43_pfeiler_blende as P          # setzt LS_COLNAME=-colonly; Rausch-/Textur-/Brockenhelfer
from familie import Familie, Teil
from glbbau import Mat, Mesh

ZNR = P.ZNR
N = 256                                 # 1 Kachel = 1 m -> 256 Texel/m
_M = {}


# ====================================================================== Materialien
def _scan_lum(mid):
    a = P._arr(mid, "Color", N, N).mean(2); return (a - a.mean()) / max(float(a.std()), 1.0)


def _fertig(key, name, al, hoehe, ro, me, alpha=None, double=False, nstaerke=0.6):
    h, w = ro.shape; orm = np.stack([np.full_like(ro, 255), ro, me * np.ones_like(ro)], -1)
    m = Mat(name, name, custom=(P._jpg(al, 82), P._jpg(P._normal(hoehe, nstaerke), 68), P._jpg(orm, 68, (w // 2, h // 2))),
            metal=1.0, rough=1.0, uv=1.0, alpha=alpha, double=double)
    _M[key] = m; return m


def mat(art, zust):
    key = (art, zust)
    if key in _M: return _M[key]
    st = ZNR[zust]; s = {"alu": 1, "kunststoff": 2, "stahl": 3, "zink": 4, "dichtung": 5, "stoff": 6, "glas": 7}[art] * 100
    fein = P._noise(s, N, N, 128, 128) - 0.5; mittel = P._noise(s + 1, N, N, 24, 24) - 0.5; grob = P._noise(s + 2, N, N, 6, 6) - 0.5
    lum = _scan_lum("Metal063"); name = P._name("glas_vordach" if art == "glas" else "ls_w14_" + art, zust)
    alpha = None; double = False; nst = 0.5
    if art == "alu":            # anthrazit (32,34,36), einzelne blanke Abplatzer + feine Kratzer
        a = np.array([33, 35, 38], np.float32) * (1 + fein * 0.45 + mittel * 0.35 + lum * 0.05)[..., None]
        chip = np.clip((P._noise(s + 3, N, N, 30, 30) + 0.4 * P._noise(s + 4, N, N, 90, 90) - (1.20 - 0.05 * st)) * 8, 0, 1)
        a = P._misch(a, (135, 138, 142), chip * 0.7); hoehe = fein * 0.8 - chip; ro = 100 + 40 * chip + 20 * st + 30 * fein; me = 2 + 200 * chip
    elif art == "kunststoff":   # (68,70,71) matt
        a = np.array([68, 70, 71], np.float32) * (1 + fein * 0.14 + mittel * 0.08 + grob * 0.05)[..., None]
        hoehe = fein * 1.2; ro = 143 + 30 * fein + 15 * st; me = np.zeros((N, N))
    elif art == "stahl":        # (81,80,80), blaugraue Sprenkel und Rostnester wie alt
        a = np.array([78, 81, 86], np.float32) * (1 + mittel * 0.16 + fein * 0.12)[..., None]
        rost = np.clip((P._noise(s + 3, N, N, 7, 7) + 0.5 * P._noise(s + 4, N, N, 36, 36) - (1.08 - 0.11 * st)) * 4, 0, 1)
        a = P._misch(a, (108, 62, 36), rost * 0.85); hoehe = fein * 0.8 + rost * 1.5; ro = 116 + 100 * rost; me = 223 * (1 - rost)
    elif art == "zink":         # Dach-/Rinnenblech matt verzinkt (118,121,120), Zinkblume + dunkle Flecken
        blume = P._noise(s + 3, N, N, 40, 40) + 0.5 * P._noise(s + 4, N, N, 80, 80)
        a = np.array([118, 121, 120], np.float32) * (1 + np.clip((blume - 0.75) * 0.55, -0.11, 0.11) + fein * 0.06)[..., None]
        fleck = np.clip((P._noise(s + 5, N, N, 5, 5) + 0.5 * P._noise(s + 6, N, N, 22, 22) - 0.95) * 4, 0, 1)
        a = P._misch(a, (90, 94, 94), fleck * 0.8)
        rost = np.clip((P._noise(s + 7, N, N, 9, 9) + 0.6 * P._noise(s + 8, N, N, 50, 50) - (1.45 - 0.17 * st)) * 4, 0, 1) if st else np.zeros((N, N))
        a = P._misch(a, (110, 66, 38), rost * 0.85); hoehe = fein * 0.5 + rost * 1.5; ro = 116 + 40 * fleck + 100 * rost; me = 223 * (1 - rost)
    elif art == "dichtung":     # alt: helle Textur x Faktor 0,09 = sRGB ca. 81
        a = np.array([78, 78, 82], np.float32) * (1 + fein * 0.12 + mittel * 0.06)[..., None]; hoehe = fein; ro = 217 + 20 * fein; me = np.zeros((N, N))
    elif art == "stoff":        # Streifen 0,25 m, Farben aus der alten Streifentextur; Gewebe aus Carpet016
        farben = np.array([(62, 57, 50), (43, 27, 24), (69, 63, 53), (58, 43, 29)], np.float32)
        idx = (np.arange(N) * 4 // N) % 4; a = np.repeat(farben[idx][None], N, 0)
        web = _scan_lum("Carpet016"); xx, yy = np.meshgrid(np.arange(N), np.arange(N))
        koeper = ((xx // 3 + yy // 3) % 2).astype(np.float32) - 0.5
        a = a * (1 + koeper * 0.14 + np.clip(web, -2, 2) * 0.07 + grob * 0.14 + mittel * 0.08)[..., None]
        naht = ((xx % (N // 4)) < 2).astype(np.float32); a *= (1 - 0.22 * naht)[..., None]
        if st:
            lauf = np.clip((P._noise(s + 3, N, N, 48, 3) - 0.55) * 3, 0, 1)
            a = P._misch(a, (92, 84, 70), np.clip(grob + 0.5, 0, 1) * 0.12 * st)        # ausgeblichen
            a = P._misch(a, (30, 27, 20), lauf * 0.2 * st)
            moos = np.clip((P._noise(s + 4, N, N, 14, 14) + 0.5 * P._noise(s + 5, N, N, 60, 60) - (1.2 - 0.07 * st)) * 4, 0, 1)
            a = P._misch(a, (48, 56, 26), moos * 0.6)
        a = a * 0.92                                              # Mittelwert wie alte Streifentextur (53,44,35)
        hoehe = koeper * 0.8 + np.clip(web, -2, 2) * 0.4; ro = np.full((N, N), 250.0); me = np.zeros((N, N)); double = True
    else:                       # Acrylglas verblasst (192,193,193), Deckkraft 0,38
        a = np.array([192, 193, 193], np.float32) * (1 + fein * 0.015 + grob * 0.03)[..., None]
        lauf = np.clip((P._noise(s + 3, N, N, 56, 4) - 0.6) * 3, 0, 1)
        schmutz = np.clip((P._noise(s + 4, N, N, 8, 8) + 0.5 * P._noise(s + 5, N, N, 70, 70) - (1.05 - 0.1 * st)) * 2.5, 0, 1)
        a = P._misch(a, (128, 118, 96), np.clip(lauf * (0.12 + 0.2 * st) + schmutz * 0.2 * st, 0, 0.8))
        hoehe = fein * 0.1; ro = 24 + 25 * st + 120 * schmutz * (st > 0); me = np.zeros((N, N)); alpha = 0.38 + 0.05 * st; double = True; nst = 0.2
    if st and art not in ("stoff", "glas"):
        lauf = np.clip((P._noise(s + 9, N, N, 70, 4) - 0.6) * 3, 0, 1)
        dreck = np.clip((P._noise(s + 10, N, N, 9, 9) - 0.45) * 2, 0, 1)
        a = P._misch(a, (62, 52, 36), np.clip(lauf * 0.14 * st + dreck * 0.12 * st, 0, 0.7)); ro = np.clip(ro + 40 * dreck, 0, 252)
    return _fertig(key, name, a, hoehe, np.asarray(ro, np.float32) * np.ones((N, N), np.float32), me, alpha, double, nst)


def glas(zust):
    """Scheibe: Materialname ls_fensterglas* -> im Spiel durchsichtig mit Spiegelung (fensterglas.gdshader). Eine einzelne doppelseitige
    Flaeche je Feld, UV 0..1 je Scheibe; Rauheit (ORM.g ab 30) = Schmutzmaske, Albedo dort = Schmutzfarbe."""
    key = ("scheibe", zust)
    if key in _M: return _M[key]
    st = ZNR[zust]; n = 512; xx, yy = np.meshgrid((np.arange(n) + 0.5) / n, (np.arange(n) + 0.5) / n)
    r = lambda s, fx, fy: P._noise(700 + s, n, n, fx, fy)
    wolke = np.clip((r(1, 7, 7) + 0.5 * r(2, 28, 28) - 0.86) * 1.8, 0, 1)
    lauf = np.clip((r(3, 46, 3) - 0.62) * 3.2, 0, 1) * (0.4 + 0.9 * r(4, 90, 24))
    pocken = np.clip((r(5, 120, 120) - 0.72) * 5, 0, 1)
    rinnrand = np.clip((yy - 0.86) / 0.14, 0, 1) * (0.3 + r(6, 24, 24))                # Schmutz sammelt sich an der Traufe (v = 1 vorn)
    mask = np.clip((0.06 + 0.11 * st) * (wolke * 2.2 + lauf * 1.6) + 0.10 * pocken + rinnrand * (0.22 + 0.12 * st), 0, 0.82)
    a = np.array([96, 88, 66], np.float32) * (0.75 + 0.5 * r(7, 40, 40))[..., None]
    nrm = np.zeros((n, n), np.float32)
    orm = np.dstack([np.full((n, n), 255.0), 30 + mask * 200, np.zeros((n, n))])
    m = Mat("ls_fensterglas_vordach_%s" % zust, "ls_fensterglas", custom=(P._jpg(a, 85), P._jpg(P._normal(nrm, 0.0), 70), P._jpg(orm, 85)),
            metal=1.0, rough=1.0, alpha=0.2 + 0.07 * st, double=True)
    _M[key] = m; return m


# ====================================================================== Geometrie
def strang(R, m, x0, x1, prof, kappen=True, fn=None, n=1):
    """Profil [(z, y)] entlang x ziehen. fn(punkt) -> punkt verformt; n = Teilstuecke in x."""
    fn = fn or (lambda p: p)
    V = lambda x, q: np.asarray(fn(np.array([x, q[1], q[0]], float)), float)
    fl = sum(prof[i - 1][0] * prof[i][1] - prof[i][0] * prof[i - 1][1] for i in range(len(prof)))
    sg = 1 if fl > 0 else -1
    xs = np.linspace(x0, x1, n + 1); u = 0.0
    for i in range(len(prof)):
        a, b = prof[i], prof[(i + 1) % len(prof)]; L = math.dist(a, b)
        nz, ny = (b[1] - a[1]) * sg, -(b[0] - a[0]) * sg
        for xa, xb in zip(xs, xs[1:]):
            q = [V(xa, a), V(xb, a), V(xb, b), V(xa, b)]; uv = [(xa, u), (xb, u), (xb, u + L), (xa, u + L)]
            hint = np.asarray(fn(np.array([(xa + xb) / 2, (a[1] + b[1]) / 2 + ny, (a[0] + b[0]) / 2 + nz])), float) - (q[0] + q[1] + q[2] + q[3]) / 4
            for t in ((0, 1, 2), (0, 2, 3)): R.tri(m, *[q[k] for k in t], hint=hint, uvs=[uv[k] for k in t])
        u += L
    if not kappen: return
    for x, d in ((x0, -1), (x1, 1)):
        for t in P.ohren(prof):
            pts = [V(x, prof[k]) for k in t]
            hint = np.asarray(fn(np.array([x + d, prof[t[0]][1], prof[t[0]][0]])), float) - pts[0]
            R.tri(m, *pts, hint=hint, uvs=[prof[k] for k in t])


def fase(z0, z1, y0, y1, c=0.006):
    """Rechteckprofil mit gefasten Ecken."""
    return [(z0 + c, y0), (z1 - c, y0), (z1, y0 + c), (z1, y1 - c), (z1 - c, y1), (z0 + c, y1), (z0, y1 - c), (z0, y0 + c)]


def quader(R, m, x0, x1, y0, y1, z0, z1, c=0.005, fn=None, n=1):
    strang(R, m, x0, x1, fase(z0, z1, y0, y1, min(c, (y1 - y0) / 3, (z1 - z0) / 3)), fn=fn, n=n)


def rohr(R, m, p0, p1, r, segs=10):
    R.tube(m, p0, p1, r, segs=segs, col=False)


def schraube(R, x, y, z, st, r=0.011):
    """Linsenkopf mit Scheibe, Achse +Z."""
    rohr(R, mat("dichtung", "heil"), (x, y, z), (x, y, z + 0.0025), r * 1.35, 8)
    rohr(R, mat("stahl", "heil" if st == 0 else "beschaedigt"), (x, y, z + 0.0025), (x, y, z + 0.010), r, 6)


def drehen(R, mk, M, piv):
    piv = np.asarray(piv, float); R.xform(mk, M, piv - M @ piv)


def klemmen(R, mk, x0, x1, y0=0.004, z0=-0.02):
    """Alles ab Marke in die Zelle: x in [x0, x1], y >= y0, z >= z0."""
    P.in_breite(R, mk, x0, x1)
    for m, d in R.prims.items():
        for i in range(mk[0].get(m, 0), len(d["P"])):
            p = d["P"][i]
            if p[1] < y0 or p[2] < z0: d["P"][i] = np.array([p[0], max(p[1], y0), max(p[2], z0)])


# ====================================================================== Vordach
ZA, ZE = 0.02, 0.62


def yd(z): return 0.997 - (z - ZA) * 0.245          # Dachoberkante: 146 mm Gefaelle zur Rinne


def schraeg(z0, z1, unten, oben):
    return [(z0, yd(z0) + unten), (z1, yd(z1) + unten), (z1, yd(z1) + oben), (z0, yd(z0) + oben)]


RINNE = [(0.596, 0.812), (0.603, 0.805), (0.755, 0.805), (0.762, 0.813), (0.762, 0.951), (0.750, 0.951), (0.750, 0.818), (0.608, 0.818),
         (0.608, 0.905), (0.596, 0.905)]
WULST = [(0.741, 0.955), (0.747, 0.949), (0.778, 0.949), (0.784, 0.955), (0.784, 0.961), (0.778, 0.967), (0.747, 0.967), (0.741, 0.961)]


def rinne(R, m, x0, x1, fn=None, n=1):
    strang(R, m, x0, x1, RINNE, fn=fn, n=n); strang(R, m, x0 - (0.01 if x0 < -0.5 and x1 - x0 < 1.2 else 0), x1 + (0.01 if x1 - x0 < 1.2 and x1 > 0.5 else 0), WULST, fn=fn, n=n)


TRAUFE = [(0.612, 0.800), (0.770, 0.800), (0.784, 0.812), (0.784, 0.846), (0.772, 0.846), (0.768, 0.818), (0.612, 0.818)]


def traufe(R, m, x0, x1, fn=None, n=1):
    """Glasvordach: schlanke dunkle Traufschiene, bleibt unter der Scheibenkante (kein Wannenrand)."""
    strang(R, m, x0, x1, TRAUFE, fn=fn, n=n)


def scherben(R, m, rng, xa, xb, za, zb, st):
    """Zersplitterte Scheibe: Zacken haengen rundum im Rahmen, Mitte fehlt. Zacken liegen in der Dachebene."""
    V = lambda x, z: np.array([x, yd(z) - 0.004, z])
    ecken = [(xa, za), (xb, za), (xb, zb), (xa, zb)]
    mitte = np.array([(xa + xb) / 2, (za + zb) / 2])
    for i in range(4):
        a, b = np.array(ecken[i]), np.array(ecken[(i + 1) % 4])
        k = max(3, int(np.linalg.norm(b - a) / 0.11))
        for j in range(k):
            if rng.random() < (0.55 if st == 3 else 0.12): continue
            p, q = a + (b - a) * (j / k), a + (b - a) * ((j + 1) / k)
            t = p + (q - p) * rng.uniform(0.1, 0.9); t = t + (mitte - t) * rng.uniform(0.12, 0.55 if st == 2 else 0.35)
            R.tri(m, V(*p), V(*q), V(*t), hint=(0, 1, 0), uvs=[((c[0] - xa) / (xb - xa), (c[1] - za) / (zb - za)) for c in (p, q, t)])
            kante = P.C.flach((150, 168, 166), "ls_w14_glaskante", 0.3)
            for u, v in ((p, t), (t, q)):                          # Bruchkante glitzert: schmaler heller Streifen entlang der Zacke
                d = v - u; n = np.array([-d[1], d[0]]) / (np.linalg.norm(d) + 1e-9) * 0.003
                R.quad(kante, *[V(*c) + (0, 0.001, 0) for c in (u + n, u - n, v - n, v + n)], hint=(0, 1, 0))


def riss(R, rng, xa, xb, za, zb):
    """Spruenge: duenne helle Zickzacklinien auf der Scheibe."""
    m = P.C.flach((188, 194, 198), "ls_w14_sprung", 0.4)
    c = np.array([rng.uniform(xa + 0.2, xb - 0.2), rng.uniform(za + 0.15, zb - 0.15)])
    for k in range(6):
        w = k * math.pi / 3 + rng.uniform(-0.4, 0.4); p = c.copy()
        for _ in range(4):
            w += rng.uniform(-0.5, 0.5); q = p + np.array([math.cos(w), math.sin(w)]) * rng.uniform(0.04, 0.09)
            q = np.clip(q, (xa, za), (xb, zb)); d = q - p; n = np.array([-d[1], d[0]]) / (np.linalg.norm(d) + 1e-9) * 0.0022
            e = [np.array([v[0], yd(v[1]) + 0.0015, v[1]]) for v in (p + n, p - n, q - n * 0.5, q + n * 0.5)]
            R.quad(m, *e, hint=(0, 1, 0)); p = q


def laub(R, rng, x0, x1, n, z0, z1, y):
    """Flache welke Blaetter."""
    for i in range(n):
        farbe = ((86, 62, 30), (64, 70, 30), (104, 74, 34))[i % 3]
        c = np.array([rng.uniform(x0, x1), y + rng.uniform(0.003, 0.012), rng.uniform(z0, z1)])
        a = rng.uniform(0, 2 * math.pi); u = np.array([math.cos(a), 0, math.sin(a)]) * rng.uniform(0.018, 0.035)
        v = np.array([-u[2], 0, u[0]]) * 0.55
        R.quad(P.C.flach(farbe, "ls_w14_laub%d" % (i % 3), 0.95), c - u, c - v + (0, 0.006, 0), c + u, c + v, hint=(0, 1, 0))


def baue_vordach(k, deck, ecke):
    st = ZNR[k.zust]; R = Mesh(); rng = np.random.default_rng(4400 + st + (10 if ecke else 0) + (20 if deck == "glas" else 0))
    w = k.w; hw = w / 2.0
    alu, stahl, zink, dicht = (mat(a, k.zust) for a in ("alu", "stahl", "zink", "dichtung"))
    if deck == "glas": stahl = alu                                   # Glasvordach: alles dunkel lackiert, keine gesprenkelte Front
    rmat = stahl if ecke else zink; rw = 0.54 if ecke else hw
    if deck == "glas": rmat = alu
    # ---- bleibt immer an der Wand
    quader(R, alu, -hw, hw, 1.000, 1.060, -0.02, 0.06, 0.008)
    quader(R, alu, -hw, hw, 1.052, 1.060, 0.055, 0.07, 0.002)                     # Tropfnase
    quader(R, dicht, -hw, hw, 0.980, 1.001, -0.012, 0.042, 0.004)
    konsolen = (-0.15, 0.0, 0.15) if ecke else (-1.15, 0.0, 1.15)
    for x in konsolen:
        quader(R, stahl, x - (0.068 if ecke else 0.07), x + (0.068 if ecke else 0.07), 0.920, 1.020, -0.02, 0.10, 0.009)
        for dx in (-0.035, 0.035): schraube(R, x + dx, 0.945, 0.10, st, 0.008)
    for x in ((-0.19, -0.11, -0.04, 0.04, 0.11, 0.19) if ecke else (-1.19, -1.11, -0.04, 0.04, 1.11, 1.19)):
        if not (st >= 2 and abs(x - 0.04) < 0.01): schraube(R, x, 1.030, 0.06, st)

    felder = [(-0.5, 0.5)] if ecke else [(-1.5, -0.5), (-0.5, 0.5), (0.5, 1.5)]
    def deckteil(fl, gutter, traeger=True):
        """Dachflaeche, Rahmen, Traeger, Rinne fuer die Felder fl (Indexliste); gutter = (x0, x1)."""
        xa, xb = felder[fl[0]][0], felder[fl[-1]][1]
        for i in fl:
            a, b = felder[i]
            if deck == "glas":
                gm = glas(k.zust)
                if (st == 2 and i == len(felder) // 2) or st == 3:
                    scherben(R, gm, rng, a + 0.02, b - 0.02, ZA + 0.01, ZE - 0.015, st)
                else:
                    V = lambda x, z: np.array([x, yd(z) - 0.004, z])
                    q = [V(a + 0.012, ZA), V(b - 0.012, ZA), V(b - 0.012, ZE), V(a + 0.012, ZE)]; uv = [(0, 0), (1, 0), (1, 1), (0, 1)]
                    for tri_ in ((0, 1, 2), (0, 2, 3)): R.tri(gm, *[q[j] for j in tri_], hint=(0, 1, 0), uvs=[uv[j] for j in tri_])
                    strang(R, alu, a + 0.012, b - 0.012, [(ZE - 0.01, yd(ZE) - 0.016), (ZE + 0.004, yd(ZE) - 0.016), (ZE + 0.004, yd(ZE) + 0.001), (ZE - 0.01, yd(ZE) + 0.001)])
                    if st == 2: riss(R, rng, a + 0.04, b - 0.04, ZA + 0.04, ZE - 0.04)
            else:
                nx = int(round((b - a) * 13 * 5)); xs = np.linspace(a, b, nx + 1)
                zs = np.linspace(ZA, ZE, 5)

                def wy(x, z, i=i):
                    y = yd(z) + 0.011 * math.cos(2 * math.pi * 13 * x)
                    if st >= 2 and i == len(felder) - 1: y -= (0.11 if st == 2 else 0.05) * max(0.0, (x - 0.85) / 0.65) ** 1.5 * ((z - ZA) / 0.6) ** 2
                    if st >= 2 and i == 1: y -= 0.035 * max(0.0, 1 - math.hypot((x - 0.1) / 0.28, (z - 0.34) / 0.22))
                    return y
                # Blech als zwei Haeute (oben, unten) mit echter Welle, vorn mit sichtbarer Blechkante
                for d, hint in ((0.0, 1), (-0.004, -1)):
                    Pz = [[(x, wy(x, z) + d, z) for x in xs] for z in zs]
                    R.gitter(zink, Pz, [[(x, z) for x in xs] for z in zs], hint=(0, hint, 0))
                for x0_, x1_ in zip(xs, xs[1:]):
                    R.quad(zink, (x0_, wy(x0_, ZE) - 0.004, ZE), (x1_, wy(x1_, ZE) - 0.004, ZE), (x1_, wy(x1_, ZE), ZE), (x0_, wy(x0_, ZE), ZE), hint=(0, 0, 1))
                for x in np.arange(a + 1.0 / 13, b - 0.02, 3.0 / 13):                # Blechschrauben auf den Wellenbergen
                    for z in (0.10, 0.52):
                        xr = round(x * 13) / 13
                        rohr(R, dicht, (xr, wy(xr, z) - 0.001, z), (xr, wy(xr, z) + 0.003, z), 0.011, 8)
                        rohr(R, stahl, (xr, wy(xr, z) + 0.003, z), (xr, wy(xr, z) + 0.009, z), 0.006, 6)
        # Rahmen: Sparren je Feldgrenze, Klemmleisten beim Glas
        for x in sorted({v for i in fl for v in felder[i]}):
            x0_, x1_ = max(-hw, x - 0.018), min(hw, x + 0.018)
            strang(R, alu, x0_, x1_, schraeg(ZA - 0.014, ZE, -0.045, -0.013))
            if deck == "glas":
                x0_, x1_ = max(-hw, x - 0.029), min(hw, x + 0.029)
                strang(R, alu, x0_, x1_, schraeg(ZA, ZE, -0.001, 0.016))
                for z in (0.14, 0.32, 0.50):
                    xm = (x0_ + x1_) / 2
                    rohr(R, stahl, (xm, yd(z) + 0.015, z), (xm, yd(z) + 0.022, z), 0.009, 6)
            elif abs(abs(x) - hw) < 0.01:
                strang(R, alu, x0_, x1_, schraeg(ZA, ZE, 0.004, 0.018))
        if traeger:
            quader(R, stahl, xa, xb, 0.780, yd(0.62) - 0.008, 0.540, 0.620, 0.008)
            if deck == "glas": traufe(R, alu, *gutter)
            else: rinne(R, rmat, *gutter)

    if st < 3:
        if st < 2:
            deckteil(list(range(len(felder))), (-rw, rw))
            if ecke:
                for x in (-rw, rw - 0.008): quader(R, rmat, x, x + 0.008, 0.800, 0.848 if deck == "glas" else 0.951, 0.612 if deck == "glas" else 0.596, 0.784 if deck == "glas" else 0.762, 0.002)
        else:
            cut = -0.1 if ecke else 0.5
            deckteil(list(range(len(felder))), (-rw, cut))
            mk = R.mark(); (traufe if deck == "glas" else rinne)(R, rmat, cut + 0.004, rw)     # Rinnenende haengt an der Sparrenschraube
            drehen(R, mk, P.dreh_z(math.radians(-10 if ecke else -8)), (cut, 0.90, 0.68))
            P.in_breite(R, mk, -rw, rw)
        if deck == "glas" and STUETZEN:
            xs = 0.46 if ecke else 1.46
            strebe(R, -xs, st); strebe(R, xs, st, "geknickt" if st == 2 else "heil")
        if st:
            laub(R, rng, -hw + 0.05, hw - 0.3, (5 if ecke else 14) * st, 0.64, 0.73, 0.818)
        cols = [("box", (-hw, hw, 0.80, 1.06, -0.02, 0.78))]
    else:
        mk = R.mark()
        fl = [0]
        deckteil(fl, (-rw, rw) if ecke else (-1.5, -0.62))
        M = P.dreh_x(math.radians(46 if ecke else 40)); piv = np.array([0.0, 0.985, 0.02])
        drehen(R, mk, M, piv)
        klemmen(R, mk, -rw, rw)
        if deck == "glas" and STUETZEN:
            xs = 0.46 if ecke else 1.46
            ziel = piv + M @ (np.array([-xs, STREBE_VORN[0], STREBE_VORN[1]]) - piv)       # wo der Traeger jetzt haengt
            quader(R, alu, -xs - 0.028, -xs + 0.028, 0.20, 0.31, -0.02, 0.016, 0.004); quader(R, alu, -xs - 0.018, -xs + 0.018, 0.30, 1.01, -0.02, 0.006, 0.003)
            for y in (0.222, 0.288): schraube(R, -xs, y, 0.016, st, 0.008)
            rohr(R, mat("stahl", "verwittert"), (-xs, 0.26, 0.02), ziel, 0.016)
            strebe(R, xs, st, "ab")
        if not ecke:                                                                 # abgeknickte Sparren haengen an den Wandplatten
            for x, dx, l in ((0.0, 0.10, 0.50), (1.15, -0.08, 0.34)):
                rohr(R, alu, (x, 0.95, 0.085), (x + dx, 0.95 - l, 0.14), 0.018, 6)
                rohr(R, alu, (x + dx, 0.95 - l, 0.14), (x + dx * 1.6, 0.90 - l, 0.24), 0.018, 6)
        xr = (-hw, hw) if ecke else (-hw, -0.5)
        cols = [("box", (-hw, hw, 0.92, 1.06, -0.02, 0.10)), ("box", (xr[0], xr[1], 0.40, 0.95, 0.0, 0.62))]
    if deck == "glas":                                      # Wandebene z = 0: nichts ragt in die Wandzelle, Ankerplatten liegen buendig an
        for d in R.prims.values():
            for i, p in enumerate(d["P"]):
                if p[2] < 0.0: d["P"][i] = np.array([p[0], p[1], 0.0])
        cols = [(a, (x0, x1, y0, y1, max(z0, 0.0), z1)) for a, (x0, x1, y0, y1, z0, z1) in cols]
    R.cols = cols
    return Teil(R)


STUETZEN = True                                        # False: ohne Streben von unten (p60: Zugstangen von oben)
STREBE_Y, STREBE_VORN = 0.40, (0.795, 0.65)            # Wandpunkt (y), Anschluss unter dem vorderen Traeger (y, z)


def strebe(R, x, st, art="heil"):
    """art: heil | geknickt (Stange nach unten ausgebeult) | ab (nur der Stumpf haengt an der Wandplatte)."""
    stange = mat("stahl", "heil" if st == 0 else "verwittert"); alu = mat("alu", "heil")
    quader(R, alu, x - 0.028, x + 0.028, STREBE_Y - 0.06, STREBE_Y + 0.05, -0.02, 0.016, 0.004)          # Wandplatte
    quader(R, alu, x - 0.018, x + 0.018, STREBE_Y + 0.04, 1.01, -0.02, 0.006, 0.003)                      # Wandlasche hoch bis zum Wandprofil
    for y in (STREBE_Y - 0.038, STREBE_Y + 0.028): schraube(R, x, y, 0.016, st, 0.008)
    a = np.array([x, STREBE_Y, 0.03]); b = np.array([x, STREBE_VORN[0], STREBE_VORN[1]])
    quader(R, stange, x - 0.012, x + 0.012, STREBE_Y - 0.018, STREBE_Y + 0.018, 0.012, 0.045, 0.004)       # Gabel unten
    if art == "heil": rohr(R, stange, a, b, 0.016)
    elif art == "geknickt":
        k = a + (b - a) * 0.55 + np.array([0.0, -0.09, 0.05]); rohr(R, stange, a, k, 0.016); rohr(R, stange, k, b, 0.016)
    else:
        k = a + np.array([-0.012, -0.10, 0.19]); rohr(R, stange, a, k, 0.016); rohr(R, stange, k, k + (-0.02, -0.14, 0.05), 0.016); return
    quader(R, stange, x - 0.014, x + 0.014, STREBE_VORN[0] - 0.012, STREBE_VORN[0] + 0.022, STREBE_VORN[1] - 0.025, STREBE_VORN[1] + 0.025, 0.004)


# ====================================================================== Markise
def tuch(R, m, x0, x1, st, rng, sack=0.0, loecher=()):
    """Durchhaengende Stoffbahn von der Walze (z .08) zum Fallstab (z .62); Streifen laufen mit x."""
    fein = 1.5 if loecher else 1
    nx = int(max(8, int((x1 - x0) * 16)) * fein); nz = int(12 * fein)
    def V(i, j):
        x = x0 + (x1 - x0) * i / nx; t = j / nz
        ab = sack * (i / nx) * t
        y = 0.885 - (0.885 - 0.494) * t - 0.022 * math.sin(math.pi * t) * (1 + 0.5 * st / 3) - ab
        y -= 0.006 * math.sin(math.pi * ((x * 4) % 1.0)) * math.sin(math.pi * t)          # Stoff haengt je Bahn leicht durch
        if st: y += float(P._rausch3((x, t * 0.6, 0.3), 0.14)[1]) * 0.008 * st * math.sin(math.pi * t)
        return np.array([x, y, 0.09 + 0.53 * t])
    def uv(i, j): return (x0 + (x1 - x0) * i / nx + 10.0, j / nz * 0.66)
    for i in range(nx):
        for j in range(nz):
            cx = x0 + (x1 - x0) * (i + 0.5) / nx; ct = (j + 0.5) / nz
            if any(math.hypot((cx - a) / ra, (ct - b) / rb) + 0.55 * float(P._rausch3((cx, ct, 0.7), 0.07)[0]) + 0.35 * float(P._rausch3((cx, ct, 2.1), 0.03)[0]) < 1 for a, b, ra, rb in loecher): continue
            q = [(i, j), (i + 1, j), (i + 1, j + 1), (i, j + 1)]
            for t in ((0, 1, 2), (0, 2, 3)):
                R.tri(m, *[V(*q[n]) for n in t], hint=(0, 1, 0.4), uvs=[uv(*q[n]) for n in t])


def fetzen(R, m, rng, x0, x1, oben, z, breite=0.17, fehl=0.3):
    """Stofffetzen haengen senkrecht von der Walze; oben(x) = Hoehe der Aufhaengung. Unten ausgefranst, nie unter y 0,03."""
    xs = np.arange(x0, x1 - 0.04, breite)
    for n, a in enumerate(xs):
        b = min(x1, a + breite * rng.uniform(0.75, 0.98))
        if rng.random() < fehl: continue
        L = rng.uniform(0.12, 0.55); teile = 4
        zk = [L * rng.uniform(0.6, 1.0) for _ in range(teile + 1)]
        for i in range(teile):
            xa, xb = a + (b - a) * i / teile, a + (b - a) * (i + 1) / teile
            prev = None
            for j in range(4):
                t = j / 3
                row = []
                for x, l in ((xa, zk[i]), (xb, zk[i + 1])):
                    y = max(0.03, oben(x) - l * t)
                    row.append((np.array([x, y, z + 0.04 * math.sin(t * 3 + n) * t + 0.02 * t]), (x + 10.0, l * t)))
                if prev:
                    q = [prev[0], prev[1], row[1], row[0]]
                    for tr in ((0, 1, 2), (0, 2, 3)): R.tri(m, *[q[k_][0] for k_ in tr], hint=(0, 0, 1), uvs=[q[k_][1] for k_ in tr])
                prev = row


def walze(R, alu, plast, xa, xb):
    rohr(R, plast, (xa, 0.855, 0.075), (xb, 0.855, 0.075), 0.045, 14)
    for x, d in ((xa, 1), (xb, -1)): rohr(R, alu, (x, 0.855, 0.075), (x + 0.018 * d, 0.855, 0.075), 0.05, 14)


def gelenkarm(R, alu, stahl, a, e, b):
    """Zwei Armprofile mit Gelenkbolzen: Schulter a, Ellbogen e, Fallstab b."""
    rohr(R, alu, a, e, 0.022); rohr(R, alu, e, b, 0.019)
    for p, r in ((a, 0.030), (e, 0.028), (b, 0.024)):
        p = np.array(p, float); rohr(R, stahl, p - (0.024, 0, 0), p + (0.024, 0, 0), r, 10)


def fallstab(R, alu, plast, x0, x1):
    rohr(R, alu, (x0 + 0.012, 0.47, 0.62), (x1 - 0.012, 0.47, 0.62), 0.024, 14)
    for x in (x0, x1 - 0.018): rohr(R, plast, (x, 0.47, 0.62), (x + 0.018, 0.47, 0.62), 0.0245, 14)


def baue_markise(k, form):
    st = ZNR[k.zust]; R = Mesh(); rng = np.random.default_rng(4500 + st + {"gerade": 0, "ecke": 10, "ende": 20}[form])
    alu, stahl, plast, stoff = (mat(a, k.zust) for a in ("alu", "stahl", "kunststoff", "stoff"))
    hw = k.w / 2.0
    halter = (-0.8, 0.8) if form == "gerade" else (0.0,)
    # ---- Wandteile (bleiben immer)
    for x in halter:
        if form != "ende":
            quader(R, stahl, x - 0.05, x + 0.05, 0.72, 0.94, -0.02, 0.03, 0.006)
            for y in (0.735, 0.925 if form == "ecke" else 0.73): schraube(R, x, y, 0.03, st)
        if form != "ecke":
            quader(R, stahl, x - 0.06, x + 0.06, 0.80, 0.92, -0.02, 0.162, 0.008)
            for y in (0.828, 0.892): schraube(R, x, y, 0.162 if form == "gerade" else 0.16, st, 0.009)
    if form == "gerade": quader(R, alu, -1.02, 1.02, 0.94, 0.98, -0.03, 0.02, 0.004)
    if form == "ecke":
        quader(R, alu, -0.5, 0.5, 0.94, 0.98, -0.02, 0.06, 0.005)
        quader(R, stahl, -0.02, 0.02, 0.83, 0.90, 0.02, 0.09, 0.006)                  # Walzentraeger

    def kasten():
        prof = [(-0.02, 0.755), (0.0, 0.74), (0.12, 0.74), (0.148, 0.752), (0.16, 0.775), (0.16, 0.905), (0.148, 0.928), (0.12, 0.94), (-0.02, 0.94)]
        # Kasten ohne die Flaeche hinter den Haltern: Konsolen schauen wie alt als zwei dunkle Felder heraus
        strang(R, plast, -1.0, 1.0, prof)
        for a, b in ((-1.02, -1.0), (1.0, 1.02)): strang(R, plast, a, b, [(z * 1.0, y) for z, y in prof])
        for x in (-1.0, 1.0): quader(R, alu, x - 0.003, x + 0.003, 0.745, 0.935, -0.02, 0.163, 0.002)
        quader(R, alu, -1.0, 1.0, 0.902, 0.910, 0.156, 0.164, 0.002)                  # Zierfuge
        for x in (-0.8, 0.8):
            quader(R, alu, x - 0.05, x + 0.05, 0.800, 0.888, 0.155, 0.166, 0.003)
            for dx in (-0.03, 0.03): schraube(R, x + dx, 0.844, 0.166, st, 0.007)

    sx0, sx1 = (-hw, hw) if form != "gerade" else (-1.0, 1.0)
    if st < 3:
        sack = 0.0 if st < 2 else (0.09 if form == "gerade" else 0.07)
        if form == "gerade": kasten()
        else: walze(R, alu, plast, -0.5, 0.5)
        loch = []
        if st == 2: loch = [(0.35 if form == "gerade" else 0.12, 0.55, 0.16 if form == "gerade" else 0.13, 0.22), (-0.6 if form == "gerade" else -0.3, 1.0, 0.11, 0.3)]
        tuch(R, stoff, sx0, sx1, st, rng, sack, loch)
        if st == 2:
            a, b = (loch[0][0] - 0.09, loch[0][0] + 0.07)                             # Lappen haengt aus dem Riss
            oben = 0.885 - 0.391 * 0.5 - 0.06
            R.tri(stoff, (a, oben, 0.355), (b, oben - 0.01, 0.355), (a + 0.04, oben - 0.2, 0.39), hint=(0, 0, 1))
        # Fallstab + Arme folgen dem Durchhaengen der rechten Seite
        mk = R.mark()
        fallstab(R, alu, plast, sx0, sx1)
        if form == "ende":
            quader(R, plast, -0.52, 0.52, 0.42, 0.52, 0.600, 0.660, 0.014)
            quader(R, alu, -0.50, 0.50, 0.466, 0.474, 0.657, 0.662, 0.002)
            for x in (-0.46, 0.46): schraube(R, x, 0.47, 0.66, st, 0.008)
        if sack:
            winkel = math.atan2(sack, sx1 - sx0)
            drehen(R, mk, P.dreh_z(-winkel), (sx0, 0.47, 0.62)); P.in_breite(R, mk, min(sx0, -hw - 0.02), max(sx1, hw + 0.02))
        if form == "gerade":
            for x in (-0.8, 0.8):
                d = sack * (x - sx0) / (sx1 - sx0)
                gelenkarm(R, alu, stahl, (x, 0.755, 0.07), (x, 0.585 - d / 2, 0.29), (x, 0.47 - d, 0.595))
        elif form == "ecke":
            gelenkarm(R, alu, stahl, (0.0, 0.745, 0.045), (-0.21, 0.585 - sack / 3, 0.30), (-0.455, 0.47 - sack * 0.05, 0.60))
        else:
            gelenkarm(R, alu, stahl, (0.0, 0.81, 0.12), (0.0, 0.59 - sack / 4, 0.30), (0.0, 0.47 - sack / 2, 0.595))
        if st:
            laub(R, rng, sx0 + 0.1, sx1 - 0.1, 3 * st, 0.56, 0.60, 0.505 - sack / 2)
        cols = [("box", (-min(hw, 1.02) if form != "gerade" else -1.02, hw if form != "gerade" else 1.02, 0.74, 0.98, -0.02, 0.17)),
                ("box", (sx0, sx1, 0.44, 0.74, 0.17, 0.64))]
    else:
        mk = R.mark()
        if form == "gerade":
            kasten(); piv = (-0.8, 0.86, 0.02); ang = math.radians(-13)
        else:
            walze(R, alu, plast, -0.5, 0.5); piv = (0.0, 0.855, 0.075); ang = math.radians(-17 if form == "ecke" else 15)
        M = P.dreh_z(ang); drehen(R, mk, M, piv); klemmen(R, mk, -hw - (0.02 if form == "gerade" else 0.0), hw + (0.02 if form == "gerade" else 0.0))
        tief = 0.09 if form == "gerade" else 0.025
        oben = lambda x: piv[1] - tief + (x - piv[0]) * math.tan(ang)
        fetzen(R, stoff, rng, sx0 + 0.03, sx1 - 0.03, oben, 0.09 if form != "gerade" else 0.13)
        x = -0.8 if form == "gerade" else 0.0
        e = (x + 0.03, 0.52, 0.22)
        gelenkarm(R, alu, stahl, (x, 0.755 if form != "ende" else 0.81, 0.07), e, (x + 0.07, 0.34, 0.40))
        ende = {"gerade": (0.22, 0.05, 0.50), "ecke": (-0.46, 0.06, 0.45), "ende": (0.45, 0.07, 0.45)}[form]
        rohr(R, alu, (x + 0.07, 0.34, 0.40), ende, 0.024, 12)                          # abgebrochener Fallstab haengt am Arm
        rohr(R, plast, ende, tuple(np.array(ende) + (0.0, -0.012, 0.0)), 0.027, 12)
        cols = [("box", (-hw, hw, 0.70, 0.98, -0.02, 0.17))]
    R.cols = cols
    return Teil(R)


# ====================================================================== Familie
class Teile(Familie):
    LISTE = {"ls_block_vordach_glas_gerade_3x1": ("3x1", lambda k: baue_vordach(k, "glas", False)),
             "ls_block_vordach_glas_ecke_1x1": ("1x1", lambda k: baue_vordach(k, "glas", True)),
             "ls_block_vordach_wellblech_gerade_3x1": ("3x1", lambda k: baue_vordach(k, "wellblech", False)),
             "ls_block_markise_gerade_2x1": ("2x1", lambda k: baue_markise(k, "gerade")),
             "ls_block_markise_ecke_1x1": ("1x1", lambda k: baue_markise(k, "ecke")),
             "ls_block_markise_ende_1x1": ("1x1", lambda k: baue_markise(k, "ende"))}

    def id(self, variante, groesse, lage, zust):
        return variante + ("" if zust == "heil" else "_" + zust)

    def auftraege(self, *a, **k):
        return [(v, g, None, z) for v, (g, _) in self.LISTE.items() for z in self.zustaende]


F = Teile("ls_block_vordach", varianten=list(Teile.LISTE), lagen=(), tiefe=0.82, liefer="bb1/vordach_markise",
          quellen=["ambientCG CC0: Metal063, Carpet016"])


@F.bauen
def baue(k):
    return Teile.LISTE[k.variante][1](k)


if __name__ == "__main__":
    sys.exit(F.main())
