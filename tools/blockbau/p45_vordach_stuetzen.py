"""Alter Look, neu auf AAA (Master v19 Kap. 04d): Wellblech-Vordach aus P1 (gerade 1x1/2x1/4x1, gruen/rost/blaugrau 3x1, Ecke innen/aussen,
Ende, Truemmer) und Stahlstuetzen (rohr, rund, ipe, gabel, konsole, rost, Koepfe, schief, abgeknickt). Gleiche IDs, gleiches Raster wie
p1_vordach_stuetzen.py: Wand bei z = 0, aussen = +Z, 1 m tief. Profile wie p44
(wellblech_gerade_3x1: U-Rinne mit Wulst), Texturen wie das P1-Original (selbst erzeugt); gerade_3x1 und die Stahl-Blende baut NICHT dieses Skript. Neu: C-Pfetten, U-Sparren, Wandkonsolen, Tropfkante, Kantenverschleiss.
Je Grundform heil/verwittert/beschaedigt/zerstoert; alte Zustands-IDs (truemmer, schief, abgeknickt) bleiben erhalten.
Texturquelle Original: selbst erzeugt (wbmat.wb_mat, cc0mat.flach). Keine Fab-/Megascans-Daten, nichts aus alten GLBs.
Aufruf: python p45_vordach_stuetzen.py <ausgabe> [--zugaenge <datei>]"""
import io, math, sys
import numpy as np
from PIL import Image
import p44_vordach as V4                # setzt LS_COLNAME=-colonly; Profilhelfer wie beim 3x1
import cc0mat as C
import wbmat as W
from familie import Familie, Teil
from glbbau import Mat, Mesh

P = V4.P
ZNR = P.ZNR
N = 256
_M = {}


# ====================================================================== Materialien
# Texturquelle Original (p1_vordach_stuetzen.py): selbst erzeugt - Wellblech wbmat.wb_mat (eigenes Rauschen), Stahl/Dichtung cc0mat.flach
# (einfarbig). Genau diese werden wiederverwendet (heil unveraendert); Alterungszustaende = gleiche Grundfarbe + eigenes Rauschen.
ST = C.flach((120, 124, 130), "ls_stahl_verz2", 0.45, 0.9)
ST_ROST = C.flach((118, 78, 52), "ls_stahl_rost2", 0.85, 0.3)
ST_GRAU = C.flach((62, 66, 72), "ls_stahl_anthrazit2", 0.5, 0.8)
DICHT = C.flach((28, 28, 30), "ls_dichtung2", 0.9, 0.0)
# art -> (Originalmaterial, Grundfarbe, Rauheit, Metall)
FLACH = {"stuetze": (ST, (120, 124, 130), 0.45, 0.9), "platte": (ST_GRAU, (62, 66, 72), 0.5, 0.8), "rost": (ST_ROST, (118, 78, 52), 0.85, 0.3),
         "dichtung": (DICHT, (28, 28, 30), 0.9, 0.0), "kante": (None, (164, 166, 168), 0.32, 0.95)}
for _a in ("alu", "stahl", "zink"): FLACH[_a] = FLACH["stuetze"]          # Wandprofil, Unterbau, Rinne: im Original alle ST
TINT = {"gruen": (64, 104, 78), "blaugrau": (96, 112, 132), "": None, "rost": None}


def mat(art, zust, fuss=False):
    """fuss: wie art, zusaetzlich Rostsaum an der Unterkante (v nahe 0 bzw. 1) - fuer das unterste Schaftstueck."""
    orig, farbe, rauh, metall = FLACH[art]; st = ZNR[zust]
    if art in ("alu", "stahl", "zink"): art = "stuetze"
    if st == 0 and orig is not None and not fuss: return orig
    key = (art, zust, fuss)
    if key in _M: return _M[key]
    s = 4500 + 40 * ["stuetze", "platte", "rost", "dichtung", "kante"].index(art)
    fein = P._noise(s, N, N, 64, 64) - 0.5
    a = np.array(farbe, np.float32) * (1 + fein * (0.035 * st))[..., None]
    ro = np.full((N, N), rauh * 255.0) + 5 * st; me = np.full((N, N), metall * 255.0); hoehe = fein * 0.15 * st
    if art == "kante" and st:
        a = np.array((100, 60, 38), np.float32) * (1 + fein * 0.7)[..., None]; me = me * 0.2; ro = ro + 130
    if st and art not in ("kante", "dichtung"):                                   # feine Laufspuren, keine Flecken
        lauf = np.clip((P._noise(s + 6, N, N, 90, 3) - 0.66) * 2.5, 0, 1)
        a = P._misch(a, (70, 56, 40), lauf * 0.10 * st); ro = ro + 14 * st
    if fuss:
        v = np.arange(N)[:, None] / N; d = np.minimum(v, 1 - v) * np.ones((1, N))
        h = (0.022 + 0.022 * st) + 0.055 * P._noise(s + 9, N, N, 40, 1) ** 2 + 0.03 * (P._noise(s + 10, N, N, 110, 3) - 0.5)
        rost = np.clip((h - d) / 0.018, 0, 1) * (0.8 + 0.4 * P._noise(s + 11, N, N, 90, 90))
        rost = np.clip(rost, 0, 1)
        a = P._misch(a, (92, 54, 34), rost * (0.45 + 0.75 * P._noise(s + 12, N, N, 56, 56))); hoehe = hoehe + rost * 0.8; ro = ro * (1 - rost) + 225 * rost; me = me * (1 - 0.85 * rost)
    name = "ls_p45_%s%s_%s" % (art, "_fuss" if fuss else "", zust)
    m = V4._fertig(("p45", name), name, a, hoehe, np.clip(ro, 0, 252).astype(np.float32), me.astype(np.float32), nstaerke=0.5)
    _M[key] = m; return m


STAERKE = {"heil": 0.3, "verwittert": 0.65, "beschaedigt": 0.85, "zerstoert": 1.0}
SCHRAUB_Z = (0.085, 0.52, 0.885)
SCHRAUB_J = (0, 3, 5, 8, 10)          # Wellenberge je Meter mit Schraube: Geometrie und Rost-Textur nutzen dieselben Stellen


def schraub_x(a, b):
    return [m_ + j / 13 for m_ in range(int(math.floor(a)) - 1, int(math.ceil(b)) + 1) for j in SCHRAUB_J if a + 0.015 < m_ + j / 13 < b - 0.015]


def schrauben_reihen(R, zust, Y, a, b, zmax):
    for x in schraub_x(a, b):
        for z in SCHRAUB_Z:
            if z < zmax(x) - 0.03: schraube(R, (x, Y(x, z) - 0.001, z), zust, 0.008)


def blechfarbe(farbe, zust):
    """Original-Wellblech (wbmat, heil bzw. rost = verwitterte Zinktafel). Alterung darueber gebacken: Rost nur an Schrauben
    (Hof + Laeufer gefaelleabwaerts), Traufkante, Tropfkante (v 0..0,013) und Ueberlappungsstoss. UV: u = x, v = z in Metern."""
    key = ("wb", farbe, zust)
    if key in _M: return _M[key]
    h = W.wb_mat("heil", 0, tint=TINT[farbe], dach=True)
    A, Nm, O = (np.asarray(Image.open(io.BytesIO(h.custom[i])).convert("RGB"), np.float32).copy() for i in range(3))
    n = A.shape[0]; L = STAERKE[zust]; st = ZNR[zust]
    if farbe == "rost": L = min(1.0, L + 0.35); A = A * np.array((0.97, 0.93, 0.88), np.float32)     # die Rostfarbe altert am staerksten
    u = (np.arange(n)[None, :] + 0.5) / n; v = (np.arange(n)[:, None] + 0.5) / n
    fein = P._noise(8100, n, n, 160, 160); korn = P._noise(8101, n, n, 64, 64)
    lauf = P._noise(8102, n, n, 110, 4)
    A = A * (1 - 0.05 * st - 0.10 * st * np.clip((lauf - 0.55) * 2.5, 0, 1))[..., None]        # Schmutzfahnen gefaelleabwaerts
    rost = np.zeros((n, n), np.float32)
    rng = np.random.default_rng(8103)
    n1 = P._noise(8106, n, n, 90, 90) - 0.5; n2 = P._noise(8107, n, n, 34, 34) - 0.5
    riss = np.clip((P._noise(8115, n, n, 60, 26) - 0.18) * 2.2, 0, 1)                 # Fahnen koernig, stellenweise unterbrochen
    for j in SCHRAUB_J:
        for z in SCHRAUB_Z:
            du = (u - j / 13 + 0.5) % 1.0 - 0.5; dz = v - z
            stark = rng.uniform(0.45, 1.0)
            # Kranz eng um den Schraubenkopf, ausgefranst und hangabwaerts gezogen
            d_ = np.hypot(du + 0.007 * n2, (dz + 0.012 * n1) * np.where(dz > 0, 0.55, 1.35))
            hof = np.clip((0.0125 + 0.004 * L + 0.012 * n1 - d_) / 0.004, 0, 1) * stark
            # Fahne: vom Kopf ins Wellental, dann gefaelleabwaerts (+v)
            seite = 1 if rng.random() < 0.5 else -1
            ln = (0.08 + 0.34 * rng.random() ** 1.2) * (0.45 + 0.55 * L)
            t = np.clip(dz / ln, 0, 1); ein = np.clip(dz / 0.035, 0, 1); ein = ein * ein * (3 - 2 * ein)
            mitte = seite * (0.5 / 13) * ein + 0.006 * n2 * ein
            br = (0.0085 + 0.0085 * rng.random() * L) * (1 - 0.6 * t)
            fahne = np.clip((br - np.abs(du - mitte)) / 0.0045, 0, 1) * (dz > -0.004) * (dz < ln) * (1 - t) ** 0.35 * stark
            fahne = fahne * (0.6 + 0.4 * np.maximum(riss, 1 - ein))
            rost = np.maximum(rost, np.maximum(hof, fahne))
    lage = P._noise(8104, n, n, 11, 1); klein = P._noise(8108, n, n, 41, 1)          # entlang u: Nester und blanke Abschnitte
    da = np.clip((0.65 * lage + 0.35 * klein - (0.56 - 0.16 * L)) / 0.10, 0, 1)
    tal = 0.5 - 0.5 * np.cos(2 * math.pi * 13 * u)                                    # 1 im Wellental: dort sammelt sich Wasser
    saum = (0.003 + 0.045 * L * P._noise(8109, n, n, 57, 1) ** 2.2) * da * (0.35 + 1.1 * tal) + 0.022 * n1 * (da > 0.05)
    rost = np.maximum(rost, np.clip((v - (0.977 - saum)) / 0.005, 0, 1) * (v < 0.995) * da * np.clip(0.55 + 2.2 * (korn - 0.35), 0, 1))
    zunge = np.clip((P._noise(8110, n, n, 120, 1) - 0.72) / 0.12, 0, 1)                # einzelne Laeufer in die Traufe
    zl = 0.03 + 0.11 * L * P._noise(8111, n, n, 120, 1)
    rost = np.maximum(rost, zunge * da * np.clip(1 - (0.97 - v) / zl, 0, 1) * (v < 0.975) * 0.8)
    tda = np.clip((0.6 * P._noise(8112, n, n, 13, 1) + 0.4 * P._noise(8113, n, n, 47, 1) - (0.55 - 0.14 * L)) / 0.09, 0, 1)
    rost = np.maximum(rost, np.clip((0.017 - v) / 0.004, 0, 1) * tda * np.clip(0.5 + 2.5 * (korn - 0.35), 0, 1))  # Tropfkante
    stoss = (u - 0.014 + 0.5) % 1.0 - 0.5 + 0.006 * n2                              # Ueberlappstoss: ein Stoss je Meter, unterbrochen
    teil = np.clip((0.6 * P._noise(8105, n, n, 2, 9) + 0.4 * P._noise(8116, n, n, 3, 31) - (0.56 - 0.12 * L)) / 0.07, 0, 1)
    breit = 0.002 + 0.016 * L * P._noise(8117, n, n, 3, 23) ** 2
    rost = np.maximum(rost, np.clip((breit - np.abs(stoss + 0.3 * breit)) / 0.003, 0, 1) * teil * np.clip(0.6 + 2 * (korn - 0.35), 0, 1))
    rost = np.clip(rost * (0.62 + 0.55 * fein), 0, 0.92)
    ton = np.clip((P._noise(8114, n, n, 23, 23) - 0.5) * 2.4 + (korn - 0.5) * 0.9 + 0.45, 0, 1)[..., None]
    farb = (np.array((52, 32, 23), np.float32) * (1 - ton) + np.array((138, 74, 32), np.float32) * ton) * (0.8 + 0.4 * fein)[..., None]
    A = A * (1 - rost[..., None]) + farb * rost[..., None]
    O[..., 1] = (O[..., 1] + 18 * st) * (1 - rost) + 225 * rost; O[..., 2] = O[..., 2] * (1 - 0.3 * st / 3) * (1 - 0.85 * rost)
    Nm[..., 0] += (fein - 0.5) * 50 * rost; Nm[..., 1] += (korn - 0.5) * 40 * rost
    bild = []
    for arr, q in ((A, 80), (Nm, 62), (O, 66)):
        puf = io.BytesIO(); Image.fromarray(np.clip(arr, 0, 255).astype(np.uint8)).save(puf, "JPEG", quality=q, optimize=True); bild.append(puf.getvalue())
    name = "ls_p45_wb_%s_%s" % (farbe or "zink", zust)
    _M[key] = Mat(name, "ls_wb", custom=tuple(bild), metal=1.0, rough=1.0, uv=1.0, double=True)
    return _M[key]


# ====================================================================== Geometriehelfer
def ysh(z): return 0.92 - 0.04 * z                        # Blech-Mittellinie wie P1 (4 % Gefaelle)


AMP = 0.015


def zstrang(R, m, prof, z0, z1, yf=None, n=1, kappen=True):
    """Profil [(x, y)] entlang z ziehen; yf(z) = Hoehenversatz (Gefaelle)."""
    yf = yf or (lambda z: 0.0)
    fl = sum(prof[i - 1][0] * prof[i][1] - prof[i][0] * prof[i - 1][1] for i in range(len(prof))); sg = 1 if fl > 0 else -1
    V = lambda q, z: np.array([q[0], q[1] + yf(z), z], float)
    zs = np.linspace(z0, z1, n + 1); u = 0.0
    for i in range(len(prof)):
        a, b = prof[i], prof[(i + 1) % len(prof)]; L = math.dist(a, b); hint = ((b[1] - a[1]) * sg, -(b[0] - a[0]) * sg, 0.0)
        for za, zb in zip(zs, zs[1:]):
            q = [V(a, za), V(a, zb), V(b, zb), V(b, za)]; uv = [(za, u), (zb, u), (zb, u + L), (za, u + L)]
            for t in ((0, 1, 2), (0, 2, 3)): R.tri(m, *[q[k] for k in t], hint=hint, uvs=[uv[k] for k in t])
        u += L
    if kappen:
        for z, d in ((z0, -1), (z1, 1)):
            for t in P.ohren(prof):
                R.tri(m, *[V(prof[k], z) for k in t], hint=(0, 0, d), uvs=[prof[k] for k in t])


def rechteck(x0, x1, y0, y1): return [(x0, y0), (x1, y0), (x1, y1), (x0, y1)]


def schraube(R, p, zust, r=0.010, achse=(0, 1, 0)):
    """Flache Dichtscheibe (6 Dreiecke) + Sechskantkopf."""
    p = np.array(p, float); a = np.array(achse, float)
    u = np.cross(a, (1.0, 0.0, 0.0) if abs(a[0]) < 0.9 else (0.0, 1.0, 0.0)); u /= np.linalg.norm(u); v = np.cross(a, u)
    if ZNR[zust] and abs(a[2]) > 0.9:                                        # Rosthof + kurzer Laeufer unter Wandschrauben
        R.poly(mat("kante", zust), [p + a * 0.0012 + r * 1.9 * (math.cos(i * math.pi / 4) * u + math.sin(i * math.pi / 4) * v) for i in range(8)], hint=a)
        R.tri(mat("kante", zust), p + a * 0.0014 + (-r, -r, 0), p + a * 0.0014 + (r, -r, 0), p + a * 0.0014 + (0.002, -r - 0.012 * ZNR[zust] - 0.008, 0), hint=a)
    R.poly(mat("dichtung", zust), [p + a * 0.002 + r * 1.5 * (math.cos(i * math.pi / 3) * u + math.sin(i * math.pi / 3) * v) for i in range(6)], hint=a)
    V4.rohr(R, mat("stuetze", zust), p + a * 0.002, p + a * 0.011, r, 6)


def schlank(R):
    """Gleiche Eckpunkte (Lage, Normale, UV) je Material zusammenlegen - kleinere GLB, gleiches Bild."""
    for d in R.prims.values():
        idx, neu, ab = {}, [], []
        for i, (p, n, t) in enumerate(zip(d["P"], d["N"], d["T"])):
            key = tuple(round(float(x), 5) for x in (*p, *n, *t))
            if key not in idx: idx[key] = len(neu); neu.append(i)
            ab.append(idx[key])
        for k in ("P", "N", "T", "C", "S"):
            if k in d and len(d[k]) == len(ab): d[k] = [d[k][i] for i in neu]
        d["I"] = [ab[i] for i in d["I"]]


def verschleiss(R, zust, rng, x0, x1, y, z, hoch=0.006, dichte=1.0, fn=None):
    """Unregelmaessige blanke (heil) bzw. rostige Abschnitte an einer Vorderkante (z fest, Blickrichtung +Z)."""
    st = ZNR[zust]; m = mat("kante", zust); x = x0 + rng.uniform(0.02, 0.2)
    fn = fn or (lambda x_: y)
    while x < x1 - 0.03:
        L = rng.uniform(0.02, 0.07) * (1 + 0.5 * st); b = min(x + L, x1 - 0.01); h = hoch * rng.uniform(0.5, 1.0) * (1 + 0.4 * st)
        R.quad(m, (x, fn(x) - h, z), (b, fn(b) - h * 0.5, z), (b, fn(b), z), (x, fn(x), z), hint=(0, 0, 1))
        x = b + rng.uniform(0.10, 0.45) / (dichte * (1 + 0.6 * st))


# ====================================================================== Vordach
def blech(R, m, x0, x1, ze=None, dmg=None, z0=0.02, je=13 * 5, tropf=True):
    """Wellblech (zwei Haeute) mit echter Welle 13/m, Vorderkante ze(x), Tropfkante. dmg(x, z) = Hoehenversatz."""
    ze = ze or (lambda x: 0.975); dmg = dmg or (lambda x, z: 0.0)
    nx = max(4, int(round((x1 - x0) * je))); xs = np.linspace(x0, x1, nx + 1)
    Y = lambda x, z: ysh(z) + AMP * math.cos(2 * math.pi * 13 * x) + dmg(x, z)
    zz = [[z0 + (ze(x) - z0) * t for x in xs] for t in (0, 0.3, 0.6, 0.82, 1.0)]
    for d, h in ((0.0, 1), (-0.004, -1)):
        R.gitter(m, [[(x, Y(x, z) + d, z) for x, z in zip(xs, r)] for r in zz], [[(x, z) for x, z in zip(xs, r)] for r in zz], hint=(0, h, 0))
    a = [(x, Y(x, ze(x)), ze(x)) for x in xs]
    u = [(x, y - (0.013 if tropf else 0.004), z + (0.004 if tropf else 0.0)) for x, y, z in a]
    R.gitter(m, [u, a], [[(x, 0.0) for x in xs], [(x, 0.013) for x in xs]], hint=(0, 0, 1))
    for x in (x0, x1):                                                        # Seitenkante
        R.quad(m, (x, Y(x, z0), z0), (x, Y(x, ze(x)), ze(x)), (x, Y(x, ze(x)) - 0.004, ze(x)), (x, Y(x, z0) - 0.004, z0), hint=(1 if x > x0 else -1, 0, 0))
    return Y


def pfette(R, m, x0, x1, c, fn=None, n=1):
    t = ysh(c) - 0.023; b = t - 0.055; a, e = c - 0.025, c + 0.025
    V4.strang(R, m, x0, x1, [(a, b), (e, b), (e, b + 0.012), (e - 0.006, b + 0.012), (e - 0.006, b + 0.006), (a + 0.006, b + 0.006),
                             (a + 0.006, t - 0.006), (e - 0.006, t - 0.006), (e - 0.006, t - 0.012), (e, t - 0.012), (e, t), (a, t)], fn=fn, n=n)


def sparren(R, m, x, z0, z1):
    zstrang(R, m, [(x - 0.022, -0.125), (x + 0.022, -0.125), (x + 0.022, -0.072), (x + 0.015, -0.072), (x + 0.015, -0.117),
                   (x - 0.015, -0.117), (x - 0.015, -0.072), (x - 0.022, -0.072)], z0, z1, yf=ysh)


def konsole(R, zust, x, strebe=True, haengt=False):
    """Flache Wandplatte mit zwei Bolzen und Knotenblech mit Untergurt unter dem Sparren; Unterkante y = 0,755 (Bauhoehe wie P1)."""
    s, pl = mat("stahl", zust), mat("alu", zust)
    V4.quader(R, pl, x - 0.045, x + 0.045, 0.757, 0.893, 0.0, 0.012, 0.003)
    for y in (0.775, 0.868): schraube(R, (x + 0.028, y, 0.012), zust, 0.008, (0, 0, 1))
    if not strebe and not haengt: return
    mk = R.mark(); z1 = 0.36; y1 = ysh(z1) - 0.123
    a, b, c = (0.012, 0.764), (0.012, ysh(0.012) - 0.123), (z1, y1)                   # (z, y)
    for dx, h in ((-0.004, -1), (0.004, 1)):
        R.tri(pl, *[(x + dx, q[1], q[0]) for q in (a, b, c)], hint=(h, 0, 0))
    zstrang(R, s, rechteck(x - 0.018, x + 0.018, -0.008, 0.0), 0.012, z1, yf=lambda z: a[1] + (c[1] - a[1]) * (z - a[0]) / (c[0] - a[0]) + 0.001)
    V4.quader(R, s, x - 0.026, x + 0.026, y1 - 0.006, y1 + 0.004, z1 - 0.02, z1 + 0.05, 0.002)
    schraube(R, (x, y1 - 0.006, z1 + 0.025), zust, 0.007, (0, -1, 0))
    if haengt:                                                               # vom Sparren abgerissen, nach unten verbogen
        V4.drehen(R, mk, P.dreh_x(math.radians(11)), (x, 0.79, 0.012))


def rinne_vorn(R, m, x0, x1, fn=None, n=1, kappen=True):
    b, t = 0.792, 0.866
    V4.strang(R, m, x0, x1, [(0.926, b + 0.006), (0.932, b), (0.988, b), (0.994, b + 0.006), (0.994, t - 0.008), (0.988, t - 0.008),
                             (0.988, b + 0.006), (0.932, b + 0.006), (0.932, t - 0.004), (0.926, t - 0.004)], fn=fn, n=n)
    V4.strang(R, m, x0, x1, [(0.985, t - 0.012), (0.990, t - 0.017), (0.996, t - 0.017), (1.000, t - 0.012), (1.000, t - 0.006), (0.996, t - 0.001),
                             (0.990, t - 0.001), (0.985, t - 0.006)], fn=fn, n=n)
    if kappen:
        for a in (x0, x1 - 0.005):
            V4.strang(R, m, a, a + 0.005, V4.fase(0.928, 0.992, b + 0.002, t - 0.008, 0.008), fn=fn)


def rinne_seite(R, m, ax, sg, z0=0.02, z1=0.925):
    """Seitenrinne an der freien Kante (folgt dem Gefaelle); ax = Aussenkante, sg = +1 rechts."""
    X = lambda d: ax - sg * d
    prof = [(X(0.0), -0.085), (X(0.068), -0.085), (X(0.068), 0.012), (X(0.060), 0.012), (X(0.060), -0.077), (X(0.008), -0.077),
            (X(0.008), 0.026), (X(0.0), 0.026)]
    zstrang(R, m, prof, z0, z1, yf=ysh)
    zstrang(R, m, [(X(0.0), 0.022), (X(0.015), 0.022), (X(0.015), 0.031), (X(0.0), 0.031)], z0, z1, yf=ysh)


def wandprofil(R, zust, x0, x1):
    alu = mat("alu", zust)
    V4.quader(R, alu, x0, x1, 0.895, 0.985, 0.0, 0.036, 0.008)
    V4.quader(R, alu, x0, x1, 0.977, 0.985, 0.030, 0.058, 0.002)                  # Tropfnase
    V4.quader(R, mat("dichtung", zust), x0, x1, 0.899, 0.934, 0.036, 0.050, 0.003)
    k = max(2, int(round((x1 - x0) * 4)))
    for i in range(k): schraube(R, (x0 + (x1 - x0) * (i + 0.5) / k, 0.957, 0.036), zust, 0.009, (0, 0, 1))


def sparren_lage(w): return np.linspace(-w / 2 + 0.04, w / 2 - 0.04, max(2, int(round(w)) + 1))


def stirnblech(R, zust, ax, sg):
    X = (ax - 0.007, ax) if sg > 0 else (ax, ax + 0.007)
    s = mat("stahl", zust)
    zstrang(R, s, rechteck(X[0], X[1], -0.127, -0.004), 0.0, 0.955, yf=ysh)
    zi = (ax - 0.011, ax - 0.006) if sg > 0 else (ax + 0.006, ax + 0.011)
    zstrang(R, mat("alu", zust), rechteck(zi[0], zi[1], -0.133, -0.122), 0.0, 0.955, yf=ysh)     # Umschlag unten


def fallrohr(R, zust, ax, sg):
    s = mat("stahl", zust)
    px = ax - 0.05 * sg
    V4.quader(R, s, px - 0.03, px + 0.03, ysh(1.0) - 0.40, ysh(1.0) - 0.085, 0.935, 0.992, 0.006)
    x = ax - 0.07 * sg
    V4.rohr(R, s, (x, 0.10, 0.93), (x, ysh(1.0) - 0.075, 0.93), 0.035, 32)
    V4.rohr(R, mat("dichtung", zust), (x, 0.098, 0.93), (x, 0.102, 0.93), 0.028, 32)
    for yy in (0.25, 0.55):
        V4.quader(R, mat("platte", zust), x - 0.045, x + 0.045, yy, yy + 0.04, 0.888, 0.972, 0.006)
        schraube(R, (x, yy + 0.02, 0.972), zust, 0.007, (0, 0, 1))


def baue_vordach(k, w, farbe, form, seite):
    zust = k.zust; st = ZNR[zust]; rng = k.rng; R = Mesh()
    x0, x1 = -w / 2, w / 2; sg = 1 if seite == "rechts" else -1
    ax = x1 if sg > 0 else x0                                                 # freie Kante / Schadensseite
    bm = blechfarbe(farbe, zust); rm = mat("zink", zust) if not farbe else bm
    frei = form in ("ecke_aussen", "ecke_innen", "ende")
    wandprofil(R, zust, x0, x1)
    if st == 3:
        ruine(R, k, w, bm, rm, form, ax, sg)
        return Teil(R)
    bx0, bx1 = x0, x1
    if frei:
        if sg > 0: bx1 = x1 - 0.058
        else: bx0 = x0 + 0.058
    xs_sp = sparren_lage(w)
    for i, x in enumerate(xs_sp):
        sparren(R, mat("stahl", zust), x, 0.014, 0.96)
        bruch = st == 2 and i == (len(xs_sp) - 1 if sg > 0 else 0)
        konsole(R, zust, x, haengt=bruch)
    for c in (0.085, 0.52, 0.885): pfette(R, mat("stahl", zust), x0 + 0.006, x1 - 0.006, c)

    def eck(x): return max(0.0, 1 - abs(ax - x) / 0.9) if st == 2 else 0.0
    def dmg(x, z):
        if st != 2: return 0.0
        t = (z - 0.02) / 0.955
        return -0.115 * eck(x) ** 1.5 * t ** 1.4 - 0.022 * max(0.0, 1 - math.hypot((x - ax + sg * 0.55 * min(w, 1.4)) / 0.2, (z - 0.34) / 0.17))
    zacken = [rng.uniform(0.0, 1.0) for _ in range(24)]
    def ze(x):
        if st != 2: return 0.975
        d = abs(ax - x)
        if d > 0.34: return 0.975
        t = d / 0.34 * 23; i = int(t); j = min(i + 1, 23)
        return 0.975 - (1 - d / 0.34) * (0.05 + 0.13 * (zacken[i] + (zacken[j] - zacken[i]) * (t - i)))
    Y = blech(R, bm, bx0, bx1, ze, dmg, je=13 * (4 if w > 3 else 5))
    # Laengsueberlappung der Tafeln (1 m)
    for x in [float(i_) for i_ in range(-2, 3) if x0 + 0.1 < i_ < x1 - 0.1]:     # Stoss bei ganzen Metern, passend zur Textur
        blech(R, bm, x - 0.04, x + 0.014, dmg=lambda xx, z: dmg(xx, z) + 0.0045, je=13 * 5, z0=0.022)
    # Blechschrauben auf den Wellenbergen
    for x in schraub_x(bx0, bx1):
        for z in SCHRAUB_Z:
            if st == 2 and eck(x) > 0.55 and z > 0.5: continue
            schraube(R, (x, Y(x, z) - 0.001, z), zust, 0.008)
    # Kantenverschleiss Blechkante
    teil = [(bx0, bx1)] if st != 2 else ([(bx0, ax - 0.36)] if sg > 0 else [(ax + 0.36, bx1)])
    for a, b in teil:
        if b - a > 0.1: verschleiss(R, zust, rng, a, b, 0.0, 0.9815, 0.007, fn=lambda x: Y(x, 0.975) - 0.001)
    # Rinne vorn
    if st < 2:
        rinne_vorn(R, rm, x0, x1)
        verschleiss(R, zust, rng, x0, x1, 0.8625, 1.0005, 0.006, 0.8)
    else:
        cut = ax - sg * min(0.46, w * 0.5)
        a, b = (x0, cut) if sg > 0 else (cut, x1)
        rinne_vorn(R, rm, a, b)
        verschleiss(R, zust, rng, a, b, 0.8625, 1.0005, 0.006)
        mk = R.mark(); a, b = (cut + 0.006, x1) if sg > 0 else (x0, cut - 0.006)
        rinne_vorn(R, rm, a, b)
        V4.drehen(R, mk, P.dreh_z(math.radians(-13 * sg)), (cut, 0.855, 0.96))
        P.in_breite(R, mk, x0, x1)
    if frei:
        rinne_seite(R, rm, ax, sg)
        for z in (0.16, 0.45, 0.74): schraube(R, (ax - sg * 0.008, ysh(z) + 0.031, z), zust, 0.006)
    if form == "ende": stirnblech(R, zust, ax, sg)
    if form == "ecke_innen":                                                  # Seitenwand gegenueber der freien Kante
        wx = x0 if sg > 0 else x1
        q = lambda a, b: (wx + a, wx + b) if sg > 0 else (wx - b, wx - a)
        V4.quader(R, mat("alu", zust), *q(0.0, 0.036), 0.862, 0.985, 0.0, 1.0, 0.006)
        V4.quader(R, mat("alu", zust), *q(0.03, 0.055), 0.977, 0.985, 0.0, 1.0, 0.002)
        V4.quader(R, mat("dichtung", zust), *q(0.036, 0.050), 0.870, 0.925, 0.0, 0.93, 0.003)
        for z in (0.2, 0.5, 0.8): schraube(R, (wx + sg * 0.036, 0.952, z), zust, 0.009, (sg, 0, 0))
    if form == "ecke_aussen":
        V4.quader(R, mat("alu", zust), *((ax - 0.085, ax) if sg > 0 else (ax, ax + 0.085)), 0.868, 0.918, 0.915, 1.0, 0.008)   # Gehrungsverbinder
        for d in (0.022, 0.058): schraube(R, (ax - sg * d, 0.918, 0.962), zust, 0.008)
        fallrohr(R, zust, ax, sg)
    if st:
        V4.laub(R, rng, x0 + 0.08, x1 - 0.12, int(2.5 * st * w), 0.930, 0.960, 0.800)
    R.cols = [("box", (x0, x1, 0.79, 0.945, 0.04, 1.0)), ("box", (x0, x1, 0.895, 0.985, 0.0, 0.05))]
    if form == "ecke_aussen":
        px = ax - 0.07 * sg
        R.cols.append(("box", (px - 0.04, px + 0.04, 0.10, 0.79, 0.89, 0.97)))
    return Teil(R)


def ruine(R, k, w, bm, rm, form, ax, sg):
    """Zerstoert: nur noch an der Wand Haengendes (kein Schutt, der Block sitzt ueber Kopfhoehe)."""
    zust = k.zust; rng = k.rng; x0, x1 = -w / 2, w / 2; s = mat("stahl", zust)
    xs_sp = sparren_lage(w)
    for i, x in enumerate(xs_sp):
        konsole(R, zust, x, strebe=i % 2 == 0, haengt=i % 2 == 1)
        mk = R.mark(); L = rng.uniform(0.22, 0.5) if i % 2 == 0 else rng.uniform(0.16, 0.3)
        sparren(R, s, x, 0.014, L)
        V4.drehen(R, mk, P.dreh_x(math.radians(rng.uniform(3, 9) if i % 2 == 0 else rng.uniform(35, 55))), (x, 0.82, 0.014))
        V4.klemmen(R, mk, x0, x1, 0.02, 0.0)
    n = max(1, int(round(w)))
    for j in range(n):
        a, b = x0 + j * w / n, x0 + (j + 1) * w / n
        haengt = (j % 2 == 0) if sg < 0 else ((n - 1 - j) % 2 == 0)
        L = rng.uniform(0.74, 0.86) if haengt else rng.uniform(0.18, 0.34)
        zk = rng.uniform(0, 1, 9)
        ze = lambda x, L=L, a=a, b=b, zk=zk: L - 0.15 * min(L, 0.6) * float(np.interp((x - a) / (b - a), np.linspace(0, 1, 9), zk))
        mk = R.mark()
        Yb = blech(R, bm, a + 0.015, b - 0.015, ze, lambda x, z, a=a: -0.02 * math.sin(6 * z + 3 * x) * z, je=13 * 5, tropf=False)
        schrauben_reihen(R, zust, Yb, a + 0.015, b - 0.015, ze)
        if haengt and j == (0 if sg < 0 else n - 1):                              # Rest der Rinne haengt an der Tafel
            y, z = ysh(L - 0.17) - 0.045, L - 0.17
            rinne_vorn(R, rm, a + 0.03, a + 0.03 + 0.66 * (b - a), fn=lambda p, y=y, z=z: p + np.array([0, y - 0.83, z - 0.96]))
        winkel = math.radians(rng.uniform(68, 76) if haengt else rng.uniform(22, 40))
        V4.drehen(R, mk, P.dreh_x(winkel), (0, 0.915, 0.03))
        V4.drehen(R, mk, P.dreh_z(math.radians(rng.uniform(-4, 4))), ((a + b) / 2, 0.915, 0.05))
        P.in_breite(R, mk, a, b); V4.klemmen(R, mk, x0, x1, 0.02, 0.004)
    if form == "ende":
        mk = R.mark(); stirnblech(R, zust, ax, sg)
        V4.drehen(R, mk, P.dreh_x(math.radians(48)), (ax, 0.85, 0.0)); V4.klemmen(R, mk, x0, x1, 0.02, 0.0)
    if form == "ecke_aussen":
        x = ax - 0.09 * sg
        V4.rohr(R, mat("alu", zust), (x, 0.80, 0.05), (x, 0.66, 0.13), 0.008, 6)          # Draht/Lasche an der Konsole
        V4.rohr(R, s, (x, 0.70, 0.11), (x - sg * 0.03, 0.12, 0.20), 0.035, 32)
        V4.rohr(R, mat("alu", zust), (x - sg * 0.02, 0.33, 0.165), (x - sg * 0.022, 0.29, 0.171), 0.041, 32)
    if form == "ecke_innen":
        wx = x0 if sg > 0 else x1
        mk = R.mark(); V4.quader(R, mat("alu", zust), *((wx, wx + 0.036) if sg > 0 else (wx - 0.036, wx)), 0.862, 0.985, 0.0, 0.7, 0.006)
        V4.drehen(R, mk, P.dreh_x(math.radians(28)), (wx, 0.93, 0.0)); V4.klemmen(R, mk, x0, x1, 0.02, 0.0)
    R.cols = [("box", (x0, x1, 0.82, 0.985, 0.0, 0.08)), ("box", (x0, x1, 0.20, 0.82, 0.0, 0.30))]


def baue_truemmer(k, w):
    """Alte ID *_truemmer: Schutt am Boden, komplett in der Grundflaeche w x 1 m."""
    zust = "zerstoert"; rng = k.rng; R = Mesh(); s = mat("stahl", zust); hw = w / 2
    zink = blechfarbe("", "verwittert")
    bx = 0.48 if w == 1 else 0.50
    if w > 1: lagen = [(-hw + 0.56, 0.50, 5, 2), (hw - 0.56, 0.49, -6, -4)]
    else: lagen = [(0.0, 0.50, 3, 2), (0.0, 0.50, -3, -6)]
    for i, (cx, cz, dreh, kipp) in enumerate(lagen):
        mk = R.mark(); zk = rng.uniform(0, 1, 9)
        ze = lambda x, zk=zk: 0.95 - 0.05 * float(np.interp(x, np.linspace(-bx, bx, 9), zk))
        Yt = blech(R, zink, -bx, bx, ze, lambda x, z, i=i: -(ysh(z) - 0.9) + 0.07 * max(0.0, x - 0.1) ** 1.3 * (1 + 4 * z) * (0.4 + 0.6 * i)
              + 0.018 * math.sin(5 * z + i) * (x + bx), z0=0.02, tropf=False)
        schrauben_reihen(R, zust, Yt, -bx, bx, ze)
        R.xform(mk, None, (0, -0.9, -0.485))
        V4.drehen(R, mk, P.dreh_y(math.radians(dreh)) @ P.dreh_z(math.radians(kipp)), (0, 0, 0))
        R.xform(mk, None, (cx, 0.055 + 0.05 * i, cz))
        P.in_breite(R, mk, -hw, hw)
    def lege(fn, dreh, pos):
        mk = R.mark(); fn(); V4.drehen(R, mk, P.dreh_y(math.radians(dreh)), (0, 0, 0)); R.xform(mk, None, pos); P.in_breite(R, mk, -hw, hw)
    lege(lambda: (V4.quader(R, s, -0.40, 0.40, 0.0, 0.05, -0.025, 0.025, 0.006), V4.quader(R, mat("alu", zust), -0.40, -0.30, 0.05, 0.062, -0.025, 0.025)),
         -28, (hw - 0.47, 0.15, 0.55))
    lege(lambda: rinne_vorn(R, mat("zink", zust), -0.34, 0.34, fn=lambda p: p + np.array([0, -0.792, -0.96])), 9, (-hw + 0.42, 0.0, 0.86))
    lege(lambda: V4.quader(R, s, -0.22, 0.22, 0.0, 0.028, -0.011, 0.011, 0.004), 62, (hw - 0.22, 0.0, 0.74))
    lege(lambda: (V4.quader(R, mat("alu", zust), -0.035, 0.035, 0.0, 0.014, -0.11, 0.11), schraube(R, (0, 0.014, 0.05), zust)), -40, (-hw + 0.16, 0.0, 0.2))
    for _ in range(int(7 * w)):
        schraube(R, (rng.uniform(-hw + 0.03, hw - 0.03), 0.0, rng.uniform(0.05, 0.95)), zust, 0.008)
    R.auf_boden()
    P.in_breite(R, ({}, 0), -hw, hw)
    for d in R.prims.values():
        d["P"] = [(p[0], p[1], min(max(p[2], 0.0), 1.0)) for p in d["P"]]
    R.cols = [("box", (-hw, hw, 0.0, 0.18, 0.05, 0.95))]
    return Teil(R)


def rundprisma(R, m, hx, hy, r, a0, a1, mitte=(0.0, 0.0), achse=1, je=8, kappen=True):
    """Rechteckrohr mit runden Ecken (4 x je Segmente, glatte Normalen) entlang y (achse=1: Querschnitt x/z) oder z (achse=2: x/y)."""
    pts = []
    for q, (sx, sy) in enumerate(((1, 1), (-1, 1), (-1, -1), (1, -1))):
        for i in range(je + 1):
            w = math.pi / 2 * (q + i / je); n = (math.cos(w), math.sin(w))
            pts.append(((sx * (hx - r) + r * n[0] + mitte[0], sy * (hy - r) + r * n[1] + mitte[1]), n))
    def V(p, a): return (p[0], a, p[1]) if achse == 1 else (p[0], p[1], a)
    def Nn(n): return np.array((n[0], 0.0, n[1]) if achse == 1 else (n[0], n[1], 0.0))
    u = 0.0
    for i in range(len(pts)):
        (p, np_), (q_, nq) = pts[i], pts[(i + 1) % len(pts)]; L = math.dist(p, q_)
        ps = [V(p, a0), V(q_, a0), V(q_, a1), V(p, a1)]; ns = [Nn(np_), Nn(nq), Nn(nq), Nn(np_)]; uv = [(u, a0), (u + L, a0), (u + L, a1), (u, a1)]
        ps = [np.array(v, float) for v in ps]
        if np.dot(np.cross(ps[1] - ps[0], ps[2] - ps[0]), ns[0] + ns[1]) < 0: ps, ns, uv = ps[::-1], ns[::-1], uv[::-1]
        R._add(m, ps, ns, uv); u += L
    if kappen:
        for a, d in ((a0, -1), (a1, 1)):
            h = np.zeros(3); h[achse] = d
            for i in range(1, len(pts) - 1):
                t = [pts[0][0], pts[i][0], pts[i + 1][0]]; R.tri(m, *[V(p, a) for p in t], hint=h, uvs=[p for p in t])


# ====================================================================== Stahlstuetzen
def schaft(R, m, profil, y0, y1):
    if profil == "rohr": rundprisma(R, m, 0.06, 0.06, 0.014, y0, y1)
    elif profil == "rund": R.tube(m, (0, y0, 0), (0, y1, 0), 0.057, segs=32, col=False)
    else:
        R.box(m, -0.05, 0.05, y0, y1, -0.0045, 0.0045, ch=0.003, col=False)              # Steg wie alt
        for a, b in ((-0.05, -0.039), (0.039, 0.05)): R.box(m, -0.05, 0.05, y0, y1, a, b, ch=0.003, col=False)


def naht(R, m, profil, y, h=0.010):
    """Schweissraupe rund um den Schaftfuss/-kopf."""
    if profil == "rund": R.tube(m, (0, y, 0), (0, y + h, 0), 0.064, segs=32, col=False, r1=0.058)
    elif profil == "rohr": rundprisma(R, m, 0.066, 0.066, 0.02, y, y + h)
    else:
        for a, b in ((-0.055, -0.035), (0.035, 0.055)): R.box(m, -0.055, 0.055, y, y + h, a, b, ch=0.004, col=False)
        R.box(m, -0.055, 0.055, y, y + h, -0.009, 0.009, ch=0.003, col=False)


def rippe(R, m, sx, biegung=0.0):
    """Dreieckiges Aussteifungsblech 6 mm an +-x (Silhouette wie alt)."""
    a, b, c = np.array([sx * 0.056, 0.016]), np.array([sx * 0.122, 0.016]), np.array([sx * 0.056, 0.285])
    for z, d in ((-0.003, -1), (0.003, 1)):
        R.tri(m, (a[0], a[1], z), (b[0], b[1], z), (c[0], c[1], z + biegung), hint=(0, 0, d))
    R.quad(m, (b[0], b[1], -0.003), (b[0], b[1], 0.003), (c[0], c[1], 0.003 + biegung), (c[0], c[1], -0.003 + biegung), hint=(sx, 0.3, 0))


def fuss(R, zust, profil, basis, rng, fehl=False):
    pl = mat("rost" if basis == "rost" else "platte", zust); m = mat(basis, zust)
    R.box(pl, -0.14, 0.14, 0.0, 0.016, -0.14, 0.14, ch=0.004, col=False)
    i = 0
    for sx in (-1, 1):
        for sz in (-1, 1):
            x, z = sx * 0.1, sz * 0.1; i += 1
            if fehl and i == 3:
                R.tube(mat("dichtung", zust), (x, 0.016, z), (x, 0.0175, z), 0.014, segs=10, col=False); continue
            R.box(m, x - 0.021, x + 0.021, 0.016, 0.024, z - 0.021, z + 0.021, ch=0.0025, col=False)
            w = rng.uniform(0, 1.0); r = 0.016
            R.tube(m, (x, 0.024, z), (x, 0.040, z), r, segs=6, col=False)
            R.tube(mat("stahl", zust), (x, 0.040, z), (x + 0.001 * w, 0.064, z), 0.0085, segs=8, col=False)
    for sx in (-1, 1): rippe(R, m, sx)
    naht(R, mat("stahl", zust), profil, 0.016)
    for a, b in ((-0.125, -0.06), (0.02, 0.11)):                                      # blanke/rostige Kanten der Fussplatte
        R.quad(mat("kante", zust), (a, 0.0165, 0.134), (b, 0.0165, 0.134), (b - 0.01, 0.0165, 0.139), (a + 0.006, 0.0165, 0.139), hint=(0, 1, 0))
        R.quad(mat("kante", zust), (-0.139, 0.0165, a), (-0.139, 0.0165, b), (-0.134, 0.0165, b - 0.01), (-0.134, 0.0165, a + 0.006), hint=(0, 1, 0))


def kopfteile(R, zust, basis, kopf, yt, fehl=False):
    """Kopfplatte ab Hoehe yt (12 mm) + Gabel/Konsole; Konsole reicht nach +Z."""
    m = mat(basis, zust); d = mat("rost" if basis == "rost" else "platte", zust)
    R.box(m, -0.1, 0.1, yt, yt + 0.012, -0.1, 0.1, ch=0.003, col=False)
    for sx in (-1, 1):
        for sz in (-1, 1):
            if not (fehl and sx > 0 and sz > 0):
                R.tube(d, (sx * 0.078, yt - 0.008, sz * 0.078), (sx * 0.078, yt, sz * 0.078), 0.011, segs=6, col=False)
    if kopf == "gabel":
        for a, b in ((-0.1, -0.088), (0.088, 0.1)): R.box(m, a, b, yt + 0.012, yt + 0.14, -0.1, 0.1, ch=0.003, col=False)
        R.tube(d, (-0.11, yt + 0.08, 0), (0.11, yt + 0.08, 0), 0.012, segs=32, col=False)
        for sx in (-1, 1): R.tube(mat("stahl", zust), (sx * 0.1, yt + 0.08, 0), (sx * 0.106, yt + 0.08, 0), 0.022, segs=32, col=False)
    if kopf == "konsole":
        rundprisma(R, m, 0.05, 0.024, 0.012, 0.0, 0.62, mitte=(0.0, yt + 0.036), achse=2)
        R.box(m, -0.051, 0.051, yt + 0.011, yt + 0.061, 0.610, 0.622, ch=0.003, col=False)
        R.tube(m, (0, yt - 0.30, 0.055), (0, yt + 0.014, 0.58), 0.02, segs=32, col=False)
        R.box(d, -0.03, 0.03, yt - 0.34, yt - 0.26, 0.045, 0.068, ch=0.003, col=False)
        for z in (0.14, 0.40): R.tube(mat("stahl", zust), (0, yt + 0.056, z), (0, yt + 0.0615, z), 0.011, segs=6, col=False)


def zacken(R, m, profil, y, rng, hoch):
    """Aufgerissene Bruchkante: Zacken rund um den Querschnitt, nach oben (hoch > 0) oder unten."""
    r = 0.056 if profil == "rund" else 0.058
    pts = [(r * math.cos(a), r * math.sin(a)) for a in np.linspace(0, 2 * math.pi, 9)]
    if profil == "ipe": pts = [(-0.05, -0.045), (0.0, -0.045), (0.05, -0.045), (0.0, 0.0), (0.05, 0.045), (0.0, 0.045), (-0.05, 0.045), (0.0, 0.0), (-0.05, -0.045)]
    for a, b in zip(pts, pts[1:]):
        t = ((a[0] + b[0]) / 2 * rng.uniform(1.0, 1.35), y + hoch * rng.uniform(0.3, 1.0), (a[1] + b[1]) / 2 * rng.uniform(1.0, 1.35))
        for h in (1, -1):
            R.tri(m, (a[0], y - 0.004 * np.sign(hoch), a[1]), (b[0], y - 0.004 * np.sign(hoch), b[1]), t, hint=(h * (a[0] + b[0]), 0, h * (a[1] + b[1]) + 1e-6))


def querschnitte(profil):
    """Umrisse (x, z) des Profils, Seiten unterteilt (fuer die Stauchfalte)."""
    def rund_eck(x0, x1, z0, z1, n=5):
        c = [(x0, z0), (x1, z0), (x1, z1), (x0, z1)]
        return [(a[0] + (b[0] - a[0]) * t, a[1] + (b[1] - a[1]) * t) for a, b in zip(c, c[1:] + c[:1]) for t in np.linspace(0.08, 0.92, n)]
    if profil == "rund": return [[(0.057 * math.cos(a), 0.057 * math.sin(a)) for a in np.linspace(0, 2 * math.pi, 24, endpoint=False)]]
    if profil == "rohr": return [rund_eck(-0.06, 0.06, -0.06, 0.06)]
    return [rund_eck(-0.05, 0.05, -0.0045, 0.0045, 3), rund_eck(-0.05, 0.05, -0.05, -0.039, 3), rund_eck(-0.05, 0.05, 0.039, 0.05, 3)]


def stauchfalte(R, m, rostm, dunkel, profil, yb, th, rb, ri):
    """Bogen um th (rad) in Richtung ri (x, z): Innenseite wirft zwei Falten, Flanken beulen aus. Rueckgabe: Endpunkt der Achse."""
    d = np.array((ri[0], 0.0, ri[1])); e = np.array((-ri[1], 0.0, ri[0])); up = np.array((0.0, 1.0, 0.0))
    def achse(phi): return up * yb + d * rb * (1 - math.cos(phi)) + up * rb * math.sin(phi)
    nt = 16
    for um in querschnitte(profil):
        amax = max(abs(x * d[0] + z * d[2]) for x, z in um)
        ringe = []
        for i in range(nt + 1):
            t = i / nt; phi = th * t; A = achse(phi); innen = d * math.cos(phi) - up * math.sin(phi); ring = []
            druck = math.sin(math.pi * t) ** 1.3                                     # Querschnitt eingedrueckt: flach und oval
            falte = 0.012 * math.exp(-((t - 0.28) / 0.12) ** 2) - 0.009 * math.exp(-((t - 0.50) / 0.10) ** 2) + 0.009 * math.exp(-((t - 0.72) / 0.12) ** 2)
            for x, z in um:
                p = np.array((x, 0.0, z)); a = float(p @ d); b = float(p @ e); an = (max(a, 0.0) / max(amax, 0.03)) ** 0.5
                r_ = math.hypot(a, b); rund = min(1.0, 0.062 / max(r_, 1e-6)); f_ = 1 - druck * (1 - rund)    # Ecken runden sich
                a2 = a * f_ * (1 - (0.27 if a > 0 else 0.30) * druck) + falte * an
                b2 = b * f_ * (1 + 0.50 * druck)
                ring.append(A + innen * a2 + e * b2)
            ringe.append(ring)
        for i in range(nt):
            for j in range(len(um)):
                k_ = (j + 1) % len(um); q = [ringe[i][j], ringe[i][k_], ringe[i + 1][k_], ringe[i + 1][j]]
                mitte = sum(q) / 4; t_ = (i + 0.5) / nt; h = mitte - achse(th * t_); innen_ = d * math.cos(th * t_) - up * math.sin(th * t_)
                stoff = rostm if abs(t_ - 0.5) < 0.08 and float(h @ innen_) > 0.012 else m
                for tri in ((0, 1, 2), (0, 2, 3)):
                    R.tri(stoff, *[q[n_] for n_ in tri], hint=h, uvs=[((j + (n_ in (1, 2))) * 0.026, yb + 0.013 * (i + (n_ in (2, 3)))) for n_ in tri])
    return achse(th)


def baue_stuetze(k, profil, basis, kopf, form):
    """form: normal (Zustand aus k), schief, abgeknickt (alte IDs)."""
    zust = k.zust; st = ZNR[zust]; rng = k.rng; R = Mesh(); H = 3.0
    m = mat(basis, zust); yt = H - 0.012
    mf = mat(basis, zust, fuss=True) if basis == "stuetze" else m
    fuss(R, zust, profil, basis, rng, fehl=st >= 2)
    def unten(y1):
        schaft(R, mf, profil, 0.016, 0.20); schaft(R, m, profil, 0.20, y1)
    def oben(y0):
        if y0 < 0.1: unten(yt)
        else: schaft(R, m, profil, y0, yt)
        naht(R, mat("stahl", zust), profil, yt - 0.010); kopfteile(R, zust, basis, kopf, yt, fehl=st >= 2)
    def abplatzer(y1):
        for i in range(10 if st == 0 else 16):
            y = rng.uniform(0.2, y1); L = rng.uniform(0.012, 0.05) * (1 + 0.5 * st)
            sx = rng.choice((-1, 1)); r = 0.0505 if profil == "ipe" else (0.0575 if profil == "rund" else 0.0605)
            z = 0.0 if profil == "rund" else rng.uniform(0.036, 0.046) if profil == "ipe" else rng.uniform(0.042, 0.05)
            R.quad(mat("kante", zust), (sx * r, y, z), (sx * r, y + L, z), (sx * r, y + L * 0.7, z + 0.006), (sx * r, y + L * 0.2, z + 0.005), hint=(sx, 0, 0))
    if form == "abgeknickt":
        yb = 2.16; th = math.radians(60); rb = 0.14; ri = (math.sqrt(0.5), math.sqrt(0.5))
        unten(yb); abplatzer(yb - 0.1)
        ende = stauchfalte(R, m, mat("kante", zust), mat("dichtung", zust), profil, yb, th, rb, ri)
        L = H - 0.012 - yb - rb * th
        mk = R.mark(); schaft(R, m, profil, 0.0, L); naht(R, mat("stahl", zust), profil, L - 0.010); kopfteile(R, zust, basis, kopf, L, fehl=True)
        M = P.dreh_y(math.radians(45)) @ P.dreh_x(th) @ P.dreh_y(math.radians(-45))
        V4.drehen(R, mk, M, (0, 0, 0)); R.xform(mk, None, tuple(ende))
        for d in R.prims.values():
            d["P"] = [(min(max(p[0], -0.495), 0.495), p[1], min(max(p[2], -0.495), 0.495)) for p in d["P"]]
        cols = [("box", (-0.14, 0.14, 0.0, 0.02, -0.14, 0.14)), ("box", (-0.07, 0.07, 0.02, yb, -0.07, 0.07))]
        rich = np.array((math.sin(th) * ri[0], math.cos(th), math.sin(th) * ri[1]))
        for i in range(3):
            c = ende + rich * L * (i + 0.5) / 3
            cols.append(("box", (c[0] - 0.09, min(c[0] + 0.09, 0.495), c[1] - 0.13, c[1] + 0.13, c[2] - 0.09, min(c[2] + 0.09, 0.495))))
    elif st == 3:
        h = rng.uniform(0.50, 0.72)
        mk = R.mark(); unten(h); zacken(R, m, profil, h, rng, 0.11)
        V4.drehen(R, mk, P.dreh_x(math.radians(rng.uniform(2, 4))), (0, 0.016, 0))
        def liegt(L, winkel, pos, extra=None):
            mk = R.mark(); schaft(R, m, profil, -L / 2, L / 2); zacken(R, m, profil, L / 2, rng, 0.07); zacken(R, m, profil, -L / 2, rng, -0.06)
            V4.drehen(R, mk, P.dreh_y(math.radians(winkel)) @ P.dreh_x(math.radians(90)), (0, 0, 0))
            R.xform(mk, None, (pos[0], 0.0, pos[1]))
            lo = min(p[1] for mm, d in R.prims.items() for p in d["P"][mk[0].get(mm, 0):]); R.xform(mk, None, (0, -lo, 0))
        liegt(0.62, rng.uniform(-6, 6), (0.30, -0.08))
        liegt(0.50, 78 + rng.uniform(-6, 6), (-0.08, 0.34))
        mk = R.mark(); kopfteile(R, zust, basis, kopf if kopf != "konsole" else "platte", 0.0, fehl=True)
        V4.drehen(R, mk, P.dreh_x(math.radians(8)) @ P.dreh_y(math.radians(25)), (0, 0, 0)); R.xform(mk, None, (-0.30, 0.022, -0.22))
        if kopf == "konsole":
            R.box(m, -0.42, 0.10, 0.0, 0.048, -0.41, -0.33, ch=0.004, col=False)
            R.tube(m, (-0.42, 0.022, -0.12), (-0.36, 0.022, -0.40), 0.02, segs=32, col=False)
        for d in R.prims.values():
            d["P"] = [(min(max(p[0], -0.49), 0.49), max(p[1], 0.0), min(max(p[2], -0.49), 0.49)) for p in d["P"]]
        cols = [("box", (-0.14, 0.14, 0.0, h, -0.14, 0.14)), ("box", (0.24, 0.37, 0.0, 0.12, -0.40, 0.24)), ("box", (-0.33, 0.17, 0.0, 0.12, 0.27, 0.42))]
    else:
        if form == "schief":
            mk = R.mark(); oben(0.016); abplatzer(2.8)
            V4.drehen(R, mk, P.dreh_x(math.radians(7)), (0, 0.03, 0)); ang, yk = 7, 0.03
        elif st == 2:                                                                 # leichter Knick in 1,1 m, Anprallstelle
            unten(1.10)
            mk = R.mark(); oben(1.09)
            V4.drehen(R, mk, P.dreh_x(math.radians(2.3)), (0, 1.10, 0)); ang, yk = 2.3, 1.10
            naht(R, m, profil, 1.085, 0.028); abplatzer(1.0)
            for j in range(5):
                y = 1.02 + 0.035 * j
                R.quad(mat("kante", zust), (-0.04, y, -0.0615), (0.025, y + 0.02, -0.0615), (0.025, y + 0.027, -0.0615), (-0.04, y + 0.006, -0.0615), hint=(0, 0, -1))
        else:
            oben(0.016); abplatzer(2.8); ang = 0
        oh = H + (0.14 if kopf == "gabel" else 0.0)
        zo = math.tan(math.radians(ang)) * (H - (0.03 if form == "schief" else 1.10)) if ang else 0.0
        cols = [("box", (-0.14, 0.14, 0.0, 0.03, -0.14, 0.14))]
        if ang:
            for i in range(3):
                a, b = i * H / 3, (i + 1) * H / 3
                c = zo * (i + 0.5) / 3
                cols.append(("box", (-0.065, 0.065, max(a, 0.02), b, -0.065 + c, 0.065 + c)))
        else:
            cols.append(("box", (-0.065, 0.065, 0.02, H, -0.065, 0.065)))
        if kopf == "konsole": cols.append(("box", (-0.052, 0.052, H - 0.10, H + 0.05, 0.05, 0.62)))
        if kopf == "gabel": cols.append(("box", (-0.11, 0.11, H - 0.012, oh, -0.1, 0.1)))
    R.cols = cols
    return Teil(R)


def baue_kopf(k, kopf):
    zust = k.zust; st = ZNR[zust]; R = Mesh()
    s, d = mat("stuetze", zust), mat("platte", zust)
    def platte(x0, x1, fehl_x=None):
        R.box(s, x0, x1, 0.0, 0.012, -0.1, 0.1, ch=0.003, col=False)
    def bolzen(sx, sz): R.tube(d, (sx * 0.075, -0.02, sz * 0.075), (sx * 0.075, 0.0, sz * 0.075), 0.008, segs=6, col=False)
    for i, sx in enumerate((-1, 1)):
        for sz in (-1, 1):
            if not (st >= 2 and i == 1 and sz > 0): bolzen(sx, sz)
    if st < 3: platte(-0.1, 0.1)
    else:
        platte(-0.1, -0.008)
        mk = R.mark(); platte(0.006, 0.098); V4.drehen(R, mk, P.dreh_z(math.radians(11)), (0.006, 0.0, 0))
    for sx in (-1, 1):
        for sz in (-1, 1):
            if not (st >= 2 and sx > 0 and sz > 0): R.tube(mat("stahl", zust), (sx * 0.075, 0.012, sz * 0.075), (sx * 0.075, 0.019, sz * 0.075), 0.010, segs=6, col=False)
    cols = [("box", (-0.1, 0.1, 0.0, 0.06, -0.1, 0.1))]
    if kopf == "gabel":
        mk = R.mark(); R.box(s, -0.1, -0.088, 0.012, 0.16, -0.1, 0.1, ch=0.003, col=False)
        mk2 = R.mark(); R.box(s, 0.088, 0.1, 0.012, 0.16, -0.1, 0.1, ch=0.003, col=False)
        if st >= 2: V4.drehen(R, mk2, P.dreh_z(math.radians(-7 if st == 2 else -24)), (0.094, 0.012, 0))
        if st < 3:
            R.tube(d, (-0.11, 0.1, 0), (0.11, 0.1, 0), 0.012, segs=32, col=False)
            for sx in (-1, 1): R.tube(mat("stahl", zust), (sx * 0.1, 0.1, 0), (sx * 0.106, 0.1, 0), 0.022, segs=32, col=False)
        else:
            R.tube(d, (-0.108, 0.1, 0), (0.04, 0.022, 0.02), 0.012, segs=32, col=False)     # Bolzen haengt aus der linken Wange
        P.in_breite(R, mk, -0.11, 0.11)
        cols = [("box", (-0.11, 0.11, 0.0, 0.16, -0.1, 0.1))]
    elif kopf == "konsole":
        L = 0.62 if st < 3 else 0.34
        mk = R.mark(); rundprisma(R, s, 0.05, 0.024, 0.012, 0.0, L, mitte=(0.0, 0.036), achse=2)
        if st < 3:
            R.box(s, -0.051, 0.051, 0.011, 0.061, L - 0.010, L + 0.002, ch=0.003, col=False)
            for z in (0.16, 0.42): R.tube(mat("stahl", zust), (0, 0.06, z), (0, 0.068, z), 0.011, segs=6, col=False)
        R.tube(s, (0, 0.0, 0.06), (0, 0.04, 0.58 if st < 3 else 0.33), 0.02, segs=32, col=False)
        if st == 2: V4.drehen(R, mk, P.dreh_y(math.radians(5)), (0, 0, 0))
        if st == 3:
            mk = R.mark(); R.box(s, -0.05, 0.05, 0.0, 0.046, -0.13, 0.13, ch=0.004, col=False)
            V4.drehen(R, mk, P.dreh_y(math.radians(24)), (0, 0, 0)); R.xform(mk, None, (0.02, -0.02, 0.50))
        cols.append(("box", (-0.052, 0.052, 0.0, 0.062, 0.1, 0.62)))
    else:
        mk = R.mark(); rundprisma(R, s, 0.06, 0.06, 0.016, 0.012, 0.05)
        if st == 2: V4.drehen(R, mk, P.dreh_y(math.radians(9)) @ P.dreh_x(math.radians(-4)), (0, 0.012, 0))
        if st == 3: V4.drehen(R, mk, P.dreh_z(math.radians(16)), (0.06, 0.012, 0))
    for a, b in ((-0.085, -0.03), (0.03, 0.075)):
        R.quad(mat("kante", zust), (a, 0.0125, 0.095), (b, 0.0125, 0.095), (b - 0.008, 0.0125, 0.099), (a + 0.005, 0.0125, 0.099), hint=(0, 1, 0))
    R.cols = cols
    return Teil(R)


# ====================================================================== Familie
VD = "ls_block_vordach_wellblech_"
ST = "ls_block_stahlstuetze_"
GRUND = {}                                  # Grundform -> (groesse, fn): je 4 Zustaende
ALT = {}                                    # alte Zustands-ID -> (groesse, zustand, fn)
for n in (1, 2, 4): GRUND[VD + "gerade_%dx1" % n] = ("%dx1" % n, lambda k, n=n: baue_vordach(k, float(n), "", "gerade", "rechts"))
for f in ("gruen", "rost", "blaugrau"): GRUND[VD + f + "_gerade_3x1"] = ("3x1", lambda k, f=f: baue_vordach(k, 3.0, f, "gerade", "rechts"))
for s in ("links", "rechts"):
    for form in ("ecke_innen", "ecke_aussen", "ende"):
        GRUND[VD + "%s_1x1_%s" % (form, s)] = ("1x1", lambda k, form=form, s=s: baue_vordach(k, 1.0, "", form, s))
for n in (1, 3): ALT[VD + "gerade_%dx1_truemmer" % n] = ("%dx1" % n, "zerstoert", lambda k, n=n: baue_truemmer(k, float(n)))
for p in ("rohr", "rund", "ipe"):
    GRUND[ST + p + "_1x3"] = ("1x3", lambda k, p=p: baue_stuetze(k, p, "stuetze", "platte", "normal"))
    ALT[ST + p + "_1x3_schief"] = ("1x3", "beschaedigt", lambda k, p=p: baue_stuetze(k, p, "stuetze", "platte", "schief"))
    ALT[ST + p + "_1x3_abgeknickt"] = ("1x3", "zerstoert", lambda k, p=p: baue_stuetze(k, p, "stuetze", "platte", "abgeknickt"))
GRUND[ST + "rohr_1x3_rost"] = ("1x3", lambda k: baue_stuetze(k, "rohr", "rost", "platte", "normal"))
for kp in ("gabel", "konsole"): GRUND[ST + "rohr_%s_1x3" % kp] = ("1x3", lambda k, kp=kp: baue_stuetze(k, "rohr", "stuetze", kp, "normal"))
for kp in ("platte", "gabel", "konsole"): GRUND[ST + "kopf_%s_1x1" % kp] = ("1x1", lambda k, kp=kp: baue_kopf(k, kp))


class Teile(Familie):
    def id(self, variante, groesse, lage, zust):
        return variante if variante in ALT or zust == "heil" else variante + "_" + zust

    def auftraege(self, *a, **k):
        return [(v, g, None, z) for v, (g, _) in GRUND.items() for z in self.zustaende] + [(v, g, None, z) for v, (g, z, _) in ALT.items()]


TEXQ = "erzeugt:tools/blockbau/wbmat.py (Wellblech), cc0mat.py flach (Stahl/Dichtung), Rost/Schmutz eigenes Rauschen in p45_vordach_stuetzen.py"
F = Teile("ls_block_p45", varianten=list(GRUND), lagen=(), tiefe=1.0, liefer="bb1/vordach_p1", quellen=["selbst erzeugt: wbmat.wb_mat, cc0mat.flach (wie P1-Original), eigenes Rauschen"])


@F.bauen
def baue(k):
    t = (ALT[k.variante][2] if k.variante in ALT else GRUND[k.variante][1])(k)
    schlank(t.rahmen)
    t.extras["textur_quelle"] = TEXQ
    return t


if __name__ == "__main__":
    sys.exit(F.main())
