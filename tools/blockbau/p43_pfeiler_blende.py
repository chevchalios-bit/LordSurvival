"""Alter Look, neu auf AAA (Master v19 Kap. 04d): ls_block_eckpfeiler_ziegel_1x1 und ls_block_vordach_stahl_blende_*
(1x1, 2x1, 3x1, Ecke links/rechts), je 4 Zustaende, gleiche IDs und Masse. Alt: welle14 (Pfeiler), p1_vordach_stuetzen.py (Blende).
Pfeiler: glatter Schaft mit gerundeten Ecken und der ORIGINAL-Klinkertextur (1 m Kachel wie alt); Fehlstellen an deren echten
Steinen ausgeschnitten. Gesims und Stahl mit Originaltextur. Sockel: CC0-Bruchstein mit geometrisch tiefen Fugen und CC0-Moos, Farbverteilung wie alt.
Blende: gekantetes Blech mit Deckfalz, Schrauben, Kratzern und Rost an den Kanten.
Texturen: industrie_klinker_rotbraun (Poly Haven CC0 brick_wall_001), amt_fassadenputz_hellgrau (Poly Haven CC0 white_stucco_02),
stahl_verzinkt_rostadern (selbst erzeugt, welle14), ambientCG CC0 (Bricks102, Moss001, Concrete034, Metal063). Der alte Sockel enthielt
Megascans-Moos: seine Pixel werden NICHT uebernommen (nur Farbstatistik).
Aufruf: python p43_pfeiler_blende.py <ausgabe>"""
import io, os, sys, math
import numpy as np
from PIL import Image
from scipy import ndimage as ndi
os.environ["LS_COLNAME"] = "-colonly"
from familie import Familie, Teil
from glbbau import Mat
import cc0mat as C
from glatt import glaetten, runden
import bruch as BR
from bruch import rausch3 as _rausch3

PBR = "I:/LordSurvival/_neue_bloecke/gebaeude_texturen_pbr/"
W14 = "I:/LordSurvival/_neue_bloecke/welle14_fassade_vordach_markise/texturen/"
ZNR = {"heil": 0, "verwittert": 1, "beschaedigt": 2, "zerstoert": 3}
_M = {}


# ====================================================================== Texturen
def _scan(mid, k, mode="RGB"):
    return Image.open(C.ROOT + mid + "/" + mid + "_1K-JPG_" + k + ".jpg").convert(mode)


def _arr(mid, k, w, h, mode="RGB"):
    return np.asarray(_scan(mid, k, mode).resize((w, h), Image.LANCZOS), np.float32)


def _noise(seed, h, w, fx, fy):
    """Kachelbares Wertrauschen 0..1 (nur fuer Schmutz-/Rostverteilung)."""
    g = np.random.default_rng(seed).random((fy, fx))
    x = np.arange(w) * fx / w; y = np.arange(h) * fy / h; x0 = x.astype(int); y0 = y.astype(int); tx = x - x0; ty = y - y0
    tx = tx * tx * (3 - 2 * tx); ty = (ty * ty * (3 - 2 * ty))[:, None]
    f = lambda j, i: g[np.ix_(j % fy, i % fx)]
    return (f(y0, x0) * (1 - tx) + f(y0, x0 + 1) * tx) * (1 - ty) + (f(y0 + 1, x0) * (1 - tx) + f(y0 + 1, x0 + 1) * tx) * ty


def _jpg(a, q, size=None):
    im = Image.fromarray(np.clip(a, 0, 255).astype(np.uint8)).convert("RGB")
    if size: im = im.resize(size, Image.LANCZOS)
    b = io.BytesIO(); im.save(b, "JPEG", quality=q, optimize=True); return b.getvalue()


def _mat(name, al, nm, ro, me=0.0, uv=1.0, qa=80, qn=74, size=None):
    h, w = size[::-1] if size else ro.shape
    orm = np.stack([np.full_like(ro, 255), ro, me * np.ones_like(ro)], -1)
    return Mat(name, name, custom=(_jpg(al, qa, size), _jpg(nm, qn, size), _jpg(orm, 70, (w // 2, h // 2))), metal=1.0, rough=1.0, uv=uv)


def _normal(hoehe, staerke):
    dx = (np.roll(hoehe, -1, 1) - np.roll(hoehe, 1, 1)) * staerke; dy = (np.roll(hoehe, -1, 0) - np.roll(hoehe, 1, 0)) * staerke
    n = np.stack([-dx, dy, np.ones_like(hoehe)], -1); n /= np.linalg.norm(n, axis=2, keepdims=True)
    return n * 127.5 + 127.5


def _misch(a, farbe, m):
    return a * (1 - m[..., None]) + np.array(farbe, np.float32) * m[..., None]


def _name(basis, zust):
    return basis if zust == "heil" else basis + "_" + zust


# ---------------------------------------------------------------------- Originaltexturen (Kachel 1 m wie im alten Modell)
def _orig(pfad, name, k, n, mode="RGB"):
    return np.asarray(Image.open(pfad + name + "/" + name + "_" + k + ".png").convert(mode).resize((n, n), Image.LANCZOS), np.float32)


# Steine der Originaltextur in Metern (x0, x1 innerhalb der Kachel; y0, y1 = Hoehe mod 1), am Bild ausgemessen
def _reihe(yo, yu, xs):
    return (1 - yu / 1024, 1 - yo / 1024, [(a / 1024, b / 1024) for a, b in xs])


ZIEGEL = dict(
    D=_reihe(748, 812, [(77, 265), (279, 473), (485, 675), (688, 879)]),
    C=_reihe(676, 737, [(0, 153), (166, 357), (371, 556), (571, 772), (783, 970)]),
    B=_reihe(600, 662, [(67, 253), (271, 456), (482, 680), (689, 875)]),
    A=_reihe(525, 593, [(0, 150), (160, 352), (371, 556), (572, 765), (783, 970)]),
    E=_reihe(455, 518, [(85, 272), (288, 473), (492, 698), (706, 897)]),
    G=_reihe(383, 443, [(0, 182), (193, 387), (399, 588), (603, 792), (809, 1003)]),
    I=_reihe(313, 368, [(73, 256), (273, 461), (483, 688), (693, 873)]),
    H=_reihe(240, 297, [(0, 190), (198, 388), (398, 600), (615, 806), (823, 1013)]),
    J=_reihe(165, 222, [(104, 286), (300, 490), (502, 705), (723, 897)]),
    K=_reihe(93, 150, [(0, 190), (210, 392), (410, 592), (610, 797), (813, 1006)]))
FUGE = [0.2, 0.2725, 0.346, 0.417, 0.4885, 0.559, 0.633, 0.704, 0.773, 0.849, 0.916, 1.0]      # Lagerfugen am Schaft


def klinker(zust):
    """Originalklinker; heil unveraendert, ab verwittert Schmutz, Moos, Ausbluehungen und Laufspuren darueber."""
    key = ("kl", zust)
    if key in _M: return _M[key]
    st = ZNR[zust]; n = 1024; name = "industrie_klinker_rotbraun"
    al = _orig(PBR, name, "albedo", n); nm = _orig(PBR, name, "normal", n); ro = _orig(PBR, name, "roughness", n, "L")
    if st:
        y = (1 - (np.arange(n) + 0.5)[:, None] / n - 0.2) % 1.0 / 0.8          # 0 = Sockeloberkante, 1 = Gesims
        wolke = _noise(11, n, n, 8, 8); lauf = np.clip((_noise(13, n, n, 70, 4) - 0.55) * 3, 0, 1)
        dreck = np.clip(np.clip(1 - y / 0.25, 0, 1) * (0.2 + wolke) * 0.25 * st + lauf * np.clip((y - 0.3) * 2, 0, 1) * 0.16 * st, 0, 0.7)
        al = _misch(al, (58, 50, 38), dreck)
        moos = np.clip((_noise(17, n, n, 20, 20) + 0.5 * _noise(19, n, n, 90, 90) - 0.97) * 3, 0, 1) * np.clip(1 - y / (0.2 + 0.1 * st), 0, 1)
        al = _misch(al, (62, 70, 34), moos * 0.75)
        if st >= 2:
            bluete = np.clip((_noise(41, n, n, 6, 6) + 0.35 * _noise(43, n, n, 40, 40) - 0.85) * 3, 0, 1) * _noise(47, n, n, 200, 200)
            al = _misch(al, (170, 156, 140), bluete * 0.4)
        ro = np.clip(ro + 12 * dreck, 0, 250)
    _M[key] = _mat(_name("ls_w14_klinker", zust), al, nm, ro, uv=1.0, qa=74, qn=62)
    return _M[key]


def mortel(zust):
    """Bruchflaechen in den Fehlstellen: Moertel im Fugenton der Originaltextur."""
    key = ("mo", zust)
    if key not in _M:
        n = 256; l = _arr("Concrete034", "Color", n, n).mean(2); l /= l.mean(); korn = _noise(7, n, n, 120, 120)
        al = np.array([66, 44, 32], np.float32) * (1 - 0.08 * ZNR[zust]) * (1 + (l - 1) * 1.3 + (korn - 0.5) * 0.5)[..., None]
        _M[key] = _mat(_name("ls_w14_moertel", zust), al, _normal(korn * 1.6 + l * 2, 0.7), np.full((n, n), 240.0), qa=75, qn=65)
    return _M[key]


def _angleichen(a, ziel, maske_a, maske_z):
    """Histogramm je Kanal: Pixel maske_a von a bekommen die Werteverteilung der Pixel maske_z von ziel."""
    for c in range(3):
        v = a[..., c][maske_a]; q = np.sort(ziel[..., c][maske_z])
        rang = np.empty(len(v)); rang[np.argsort(v, kind="stable")] = np.linspace(0, 1, len(v))
        a[..., c][maske_a] = np.interp(rang, np.linspace(0, 1, len(q)), q)
    return a


KU = 8 * 0.34 / 4                                # Kachel des Sockels: Umfang 2,72 m = 4 Kacheln, unregelmaessige Steine wie alt
MOOS = "I:/LordSurvival/_quellen/texturen/boden_cc0/Moss001/Moss001_2K-JPG_Color.jpg"


def _sockel_grund():
    """CC0-Bruchstein (Bricks102): Albedo mit Farbverteilung des alten Sockels, Hoehe 0..1 (0 = Fuge), Fugenmaske, Normalen."""
    if "sg" in _M: return _M["sg"]
    n = 1024; alt = _orig(PBR, "altbau_sockel_bruchstein", "albedo", n)
    a = _arr("Bricks102", "Color", n, n, "RGB").copy(); alle = np.ones((n, n), bool)
    a = _angleichen(a, alt, alle, alle)
    h = ndi.gaussian_filter(_arr("Bricks102", "Displacement", n, n, "L"), 2.0, mode="wrap")
    lo, hi = np.percentile(h, (10, 64)); h = np.clip((h - lo) / max(hi - lo, 1), 0, 1)
    fuge = np.clip((0.55 - h) / 0.4, 0, 1)
    a = a * 0.86 + a.mean(2, keepdims=True) * 0.14
    a *= (1 - 0.62 * fuge)[..., None]
    nm = _arr("Bricks102", "NormalGL", n, n, "RGB") / 127.5 - 1
    nm[..., :2] *= 1.5; nm /= np.linalg.norm(nm, axis=2, keepdims=True)
    _M["sg"] = (a, h, fuge, nm * 127.5 + 127.5)
    return _M["sg"]


def _moos(n):
    if "moos" not in _M:
        m = np.asarray(Image.open(MOOS).convert("RGB").resize((n // 2, n // 2), Image.LANCZOS), np.float32)
        m = np.tile(m, (2, 2, 1))
        _M["moos"] = m / np.maximum(m.mean((0, 1)), 1) * np.array([66, 74, 34], np.float32)
    return _M["moos"]


def moos_mat(zust):
    key = ("moos", zust)
    if key not in _M:
        _M[key] = _mat(_name("ls_w14_moos", zust), _moos(1024)[:256, :256], _normal(_moos(1024)[:256, :256].mean(2), 0.05), np.full((256, 256), 242.0), uv=2.0)
    return _M[key]


def sockel(zust):
    key = ("so", zust)
    if key not in _M:
        st = ZNR[zust]; n = 1024; a, h, fuge, nm = _sockel_grund(); a = a.copy()
        y = 1 - (np.arange(n) + 0.5)[:, None] / n
        unten = np.clip((y - 0.72) / 0.06, 0, 1) * np.clip((0.80 - y) / 0.08 + 1, 0, 1)        # Bildzeilen am Boden (v = -y / KU)
        boden = np.clip(1 - ((y - (1 - 0.0)) % 1.0) / 0.09, 0, 1) if False else np.clip((0.09 - ((y - (1 - 1e-6)) % 1.0)) / 0.09, 0, 1)
        dreck = boden * (0.3 + 0.15 * st) * (0.5 + _noise(31, n, n, 30, 30))
        a = _misch(a, (68, 56, 42), np.clip(dreck, 0, 0.8))
        wolke = _noise(37, n, n, 9, 9) + 0.5 * _noise(41, n, n, 40, 40) - 0.75
        moos = np.clip((fuge * 0.75 + wolke * 0.9 + boden * 0.35 - 0.58 + 0.07 * st) * 3.2, 0, 1)
        a = a * (1 - moos[..., None]) + _moos(n) * moos[..., None]
        a *= 1 - 0.04 * st
        nm = nm * (1 - 0.4 * moos[..., None]) + _normal(_moos(n).mean(2), 0.04) * 0.4 * moos[..., None]
        fein = _noise(91, n, n, 300, 300)
        _M[key] = _mat(_name("ls_w14_sockel", zust), a, nm, np.clip(214 + 30 * (fein - 0.5) + 24 * moos, 180, 248), qa=76, qn=64, size=(768, 768))
    return _M[key]


def putz(zust):
    """Gesims: Originalputz, Kachel 1 m; ab verwittert Laufspuren und Gruenbelag."""
    key = ("pu", zust)
    if key not in _M:
        st = ZNR[zust]; n = 512; name = "amt_fassadenputz_hellgrau"
        a = _orig(PBR, name, "albedo", n); nm = _orig(PBR, name, "normal", n); ro = _orig(PBR, name, "roughness", n, "L")
        if st:
            a = _misch(a, (74, 68, 56), np.clip((_noise(59, n, n, 90, 6) - 0.58) * 3, 0, 1) * 0.2 * st)
            a = _misch(a, (70, 66, 50), np.clip((_noise(61, n, n, 9, 9) - 0.55 + 0.05 * st) * 2.5, 0, 1) * 0.15 * st)
            a *= 1 - 0.035 * st
        _M[key] = _mat(_name("ls_w14_putz", zust), a, nm, ro, qa=74, qn=64)
    return _M[key]


def bruch():
    return BR.beton("ls_w14_betonbruch")


def stahl(zust):
    """Pfeiler: Originaltextur stahl_verzinkt_rostadern (selbst erzeugt, welle14)."""
    key = ("sa", zust)
    if key not in _M:
        st = ZNR[zust]; n = 256; name = "stahl_verzinkt_rostadern"
        a = _orig(W14, name, "albedo", n); ro = _orig(W14, name, "roughness", n, "L"); me = _orig(W14, name, "metallic", n, "L")
        rost = np.clip((_noise(71, n, n, 9, 9) + 0.5 * _noise(73, n, n, 60, 60) - (1.06 - 0.09 * st)) * 4, 0, 1) * (st > 0)
        a = _misch(a, (108, 62, 34), rost * 0.8)
        _M[key] = _mat(_name("ls_w14_stahl", zust), a, _orig(W14, name, "normal", n), np.clip(ro + 60 * rost, 0, 250), me * (1 - rost), uv=1.0)
    return _M[key]


# ====================================================================== Geometrie-Helfer
def ohren(poly):
    P = np.array(poly, float); idx = list(range(len(P)))
    s = 1 if sum(P[i - 1][0] * P[i][1] - P[i][0] * P[i - 1][1] for i in range(len(P))) > 0 else -1
    out = []
    def cr(a, b, c): return (b[0] - a[0]) * (c[1] - a[1]) - (b[1] - a[1]) * (c[0] - a[0])
    while len(idx) > 3:
        for k in range(len(idx)):
            i, j, l = idx[k - 1], idx[k], idx[(k + 1) % len(idx)]
            if cr(P[i], P[j], P[l]) * s <= 1e-12: continue
            if any(all(cr(a, b, P[m]) * s >= -1e-12 for a, b in ((P[i], P[j]), (P[j], P[l]), (P[l], P[i]))) for m in idx if m not in (i, j, l)): continue
            out.append((i, j, l)); idx.pop(k); break
        else:
            break
    out.append(tuple(idx[:3])); return out


NORM = [(0, 1), (1, 0), (0, -1), (-1, 0)]      # Aussennormalen (x, z): vorn, rechts, hinten, links
TANG = [(1, 0), (0, -1), (-1, 0), (0, 1)]


def umriss(u, h, r, o=0.0):
    """Punkt (x, z) eines Quadrats (halbe Seite h, Eckradius r) beim Umfangsmass u (Ecken bei k*2h), Versatz o nach aussen."""
    L = 8 * h; u = u % L; k = int(u // (2 * h)) % 4; d = u - k * 2 * h
    n = np.array(NORM[k], float); t = np.array(TANG[k], float)
    if d < r or d > 2 * h - r:
        vor = d < r
        n2 = np.array(NORM[(k - 1) % 4 if vor else (k + 1) % 4], float)
        w = (math.pi / 4) * (1 - (d if vor else 2 * h - d) / r)
        nn = n * math.cos(w) + n2 * math.sin(w)
        c = n * (h - r) + t * ((-h + r) if vor else (h - r))
        p = c + nn * (r + o)
        return np.array([p[0], p[1]])
    p = n * (h + o) + t * (-h + d)
    return np.array([p[0], p[1]])


def stuetzstellen(a, b, h, r):
    s = {a, b}
    for k in range(-1, 10):
        for d in (-r, -r / 2, 0, r / 2, r):
            x = k * 2 * h + d
            if a < x < b: s.add(x)
    return sorted(s)


FACE = 0.6


def steinloch(seite, reihe, halb=False, start=0):
    """Fehlstelle (u0, u1, y0, y1) an einem Stein der Textur, ganz auf der Seite (0 vorn, 1 rechts, 2 hinten, 3 links)."""
    y0, y1, xs = ZIEGEL[reihe]
    while y0 < 0.2: y0 += 1; y1 += 1
    k = [(a + d, b + d) for d in range(3) for a, b in xs if a + d >= seite * FACE + 0.02 and b + d <= (seite + 1) * FACE - 0.02]
    a, b = k[start % len(k)]
    return (a, a + (b - a) * 0.5 if halb else b, y0, y1)


def _fein(lo, hi, fenster, schritt=0.021, grob=0.2):
    """Rasterlinien lo..hi: grob, in den Fenstern fein."""
    s = set(np.round(np.arange(lo, hi, grob), 5)) | {hi}
    for a, b in fenster:
        a, b = max(a, lo), min(b, hi)
        if b > a: s |= set(np.round(np.linspace(a, b, int((b - a) / schritt) + 2), 5))
    out = [lo]
    for x in sorted(s):
        if x - out[-1] > 0.002: out.append(float(x))
    out[-1] = hi
    return out


def schaft(R, mat, mz, loecher, oben):
    """Aussenhaut des Schafts (0,6 x 0,6, Ecken 18 mm gerundet) bis zur Hoehe oben, u/v der Textur = Umfang/Hoehe in Metern.
    loecher: an Steinen abgeplatzt (ausgefranster, gerundeter Rand, innen Ziegelrot)."""
    h, r = 0.3, 0.018
    felder = [(u0, u1, y0, y1, BR.fleck((u0 + u1) / 2, (max(y0, 0.2) + y1) / 2, (u1 - u0) * 0.53, (y1 - y0) * 0.60, i * 1.37, 0.30)) for i, (u0, u1, y0, y1) in enumerate(loecher)]
    ys = _fein(0.2, oben, [(f[2] - 0.035, f[3] + 0.035) for f in felder])

    def p(u, y):
        q = umriss(u, h, r); return np.array([q[0], y, q[1]])

    for k in range(4):
        hier = [f for f in felder if int(((f[0] + f[1]) / 2) // FACE) % 4 == k]
        a0, a1 = k * FACE + r, (k + 1) * FACE - r
        us = _fein(a0, a1, [(f[0] - 0.04, f[1] + 0.04) for f in hier])
        feld = (lambda u, y, hier=hier: min(f[4](u, y) for f in hier)) if hier else None
        aus = (NORM[k][0], 0, NORM[k][1])
        BR.flaeche(R, p, aus, us, ys, lambda u, y: (u, y), feld, mat, lambda u, y: (u, -y), mz, lambda u, y: (u * 2, -y * 2), d0=0.009, d1=0.018, seed=k)
        ecke = [a1 + 2 * r * i / 6 for i in range(7)]                 # Rundung zur naechsten Seite
        for a, b in zip(ecke, ecke[1:]):
            m = umriss((a + b) / 2, h, r, 1) - umriss((a + b) / 2, h, r, 0)
            for y0, y1 in zip(ys, ys[1:]):
                P = [p(a, y0), p(b, y0), p(b, y1), p(a, y1)]; U = [(a, -y0), (b, -y0), (b, -y1), (a, -y1)]
                for t in ((0, 1, 2), (0, 2, 3)):
                    R.tri(mat, *[P[i] for i in t], hint=(m[0], 0, m[1]), uvs=[U[i] for i in t])


def stumpfhoehe(x, z):
    """Bruchoberkante des zerstoerten Pfeilers: hinten links traegt das Gesimsstueck, nach vorn rechts abgestuft."""
    if x < -0.03 and z < -0.03: return 0.93
    t = (x + z) / 0.6 + 0.35 * BR.rau2(x * 1.3, z * 1.3, 2.2)
    return float(np.clip(0.67 - 0.26 * t, 0.52, 0.87))


def _reihe_fuer(y0, y1):
    return min(ZIEGEL.values(), key=lambda r: abs(((r[0] + r[1]) / 2 - (y0 + y1) / 2 + 0.5) % 1.0 - 0.5))


def mauerwerk(R, MK, MZ, MM, rng):
    """Einzelne, rau gebrochene Ziegel ueber dem geschlossenen Sockelschaft; Aussenflaechen tragen die Originaltextur."""
    def aussen_uv(p, n):
        if abs(n[1]) > 0.5: return (p[0] * 2, p[2] * 2)
        for k, (nx, nz) in enumerate(NORM):
            if n[0] == nx and n[2] == nz:
                if p[0] * nx + p[2] * nz > 0.29: return (k * FACE + p[0] * TANG[k][0] + p[2] * TANG[k][1] + 0.3, -p[1])
        return ((p[0] + p[2]) * 2, -p[1] * 2)

    def mat_fn(m, n):
        if abs(n[1]) < 0.5 and m[0] * n[0] + m[2] * n[2] > 0.29: return MK
        return MZ

    def fest(p, a):
        return a != 1 and abs(abs(p[a]) - 0.3) < 1e-4

    MF_ = BR.beton("ls_w14_mauermoertel")
    unten = [(-0.3, 0.3, -0.3, 0.3)]                                 # Lage darunter: nur aufliegende Steine, nichts schwebt
    for k in range(3, len(FUGE) - 1):
        lage = []
        y0, y1 = FUGE[k], FUGE[k + 1]
        if y0 >= 0.916: break
        steine = []                                                  # (x0, x1, z0, z1)
        reihe = _reihe_fuer(y0, y1)
        for s in range(4):
            quer = (s % 2) == (k % 2)                                # diese Seiten laufen bis in die Ecke
            t0, t1 = (-0.3, 0.3) if quer else (-0.2, 0.2)
            fugen = []
            st_ = sorted((a + d - s * FACE - 0.3, b + d - s * FACE - 0.3) for d in range(-1, 4) for a, b in reihe[2])
            for (_, b), (a, _) in zip(st_, st_[1:]):
                m = (a + b) / 2
                if t0 + 0.06 < m < t1 - 0.06: fugen.append(m)
            g = [t0] + fugen + [t1]
            n, t = np.array(NORM[s], float), np.array(TANG[s], float)
            for a, b in zip(g, g[1:]):
                pts = np.array([n * 0.3 + t * a, n * 0.2 + t * b])
                steine.append((pts[:, 0].min(), pts[:, 0].max(), pts[:, 1].min(), pts[:, 1].max()))
        for ix in (-1, 1):
            for iz in (-1, 1):
                steine.append(tuple(sorted((0.004 * ix, 0.198 * ix))) + tuple(sorted((0.004 * iz, 0.198 * iz))))
        for x0, x1, z0, z1 in steine:
            x0, x1, z0, z1 = float(x0), float(x1), float(z0), float(z1)
            cx, cz = (x0 + x1) / 2, (z0 + z1) / 2; h = stumpfhoehe(cx, cz)
            if h < y1 - 0.02: continue
            auf = sum(max(0.0, min(x1, b1) - max(x0, a1)) * max(0.0, min(z1, d1) - max(z0, c1)) for a1, b1, c1, d1 in unten)
            if auf < 0.55 * (x1 - x0) * (z1 - z0): continue
            L = [x0 + 0.004, x1 - 0.004, z0 + 0.004, z1 - 0.004]
            if h < y1 + 0.075 and y0 < 0.91 and rng.random() < 0.55:      # oberste Lage: abgebrochene Enden
                i = 0 if (x1 - x0) > (z1 - z0) else 2
                weg = (L[i + 1] - L[i]) * rng.uniform(0.2, 0.45)
                if rng.random() < 0.5: L[i] += weg
                else: L[i + 1] -= weg
            for j in range(4):                                       # Sichtflaechen bleiben buendig
                v = (x0, x1, z0, z1)[j]
                if abs(abs(v) - 0.3) < 1e-4 and abs(L[j] - v) < 0.01: L[j] = v
            lage.append((L[0], L[1], L[2], L[3]))
            BR.quader(R, (L[0], y0 + 0.004, L[2]), (L[1], y1 - 0.004, L[3]), mat_fn, aussen_uv, fest, amp=0.006, rund=0.008, zelle=0.075 if max(abs(x0 + x1), abs(z0 + z1)) < 0.25 else 0.045, seed=k * 0.13)
            R.box(MF_, L[0] + 0.003, L[1] - 0.003, y0 - 0.006, y0 + 0.007, L[2] + 0.003, L[3] - 0.003, ch=0.002, col=False)
            if h < y1 + 0.075 and rng.random() < 0.6:                # Mortelreste und Splitter obenauf
                BR.brocken(R, MM if rng.random() < 0.5 else MZ, rng, (rng.uniform(L[0] + 0.02, L[1] - 0.02), y1 - 0.01, rng.uniform(L[2] + 0.02, L[3] - 0.02)), rng.uniform(0.02, 0.045), 1)
        unten = lage
    y = FUGE[3]
    R.quad(MF_, (-0.29, y - 0.002, -0.29), (0.29, y - 0.002, -0.29), (0.29, y - 0.002, 0.29), (-0.29, y - 0.002, 0.29), hint=(0, 1, 0))


def sockelring(R, mat):
    """Bruchsteinsockel: Aussenhaut dem Hoehenbild der CC0-Textur nach modelliert (Steine stehen vor, Fugen bis 18 mm tief)."""
    hoehe = _sockel_grund()[1]; n = hoehe.shape[0]; h, r = 0.34, 0.016
    us = sorted(set(np.round(np.r_[np.linspace(0, 8 * h, 129), stuetzstellen(0, 8 * h, h, r)], 5)))
    prof = [(-0.004, 0.0)] + [(0.0, float(y)) for y in np.linspace(0.006, 0.186, 10)] + [(-0.004, 0.196), (-0.012, 0.2), (-0.048, 0.2)]
    bogen = [0.0]
    for p, q in zip(prof, prof[1:]): bogen.append(bogen[-1] + math.dist(p, q))
    V, U = [], []
    for j, (o, y) in enumerate(prof):
        zv, zu = [], []
        for u in us:
            uu, vv = u / KU, -bogen[j] / KU
            t = float(hoehe[int((vv % 1.0) * n) % n, int((uu % 1.0) * n) % n])
            d = (t - 0.8) * 0.02
            oben = y > 0.195 and o < -0.008
            q = umriss(u, h, r, o if oben else o + min(d, 0.004))
            dy = (t - 0.6) * 0.012 * (1 if o > -0.045 else 0) if oben else 0.0
            zv.append(np.array([q[0], max(0.0, y + dy), q[1]])); zu.append((uu, vv))
        V.append(zv); U.append(zu)
    for j in range(len(prof) - 1):
        for i in range(len(us) - 1):
            m = umriss((us[i] + us[i + 1]) / 2, h, r, 1) - umriss((us[i] + us[i + 1]) / 2, h, r, 0)
            do, dy = prof[j + 1][0] - prof[j][0], prof[j + 1][1] - prof[j][1]
            hint = (m[0] * dy, -do, m[1] * dy)
            P = [V[j][i], V[j][i + 1], V[j + 1][i + 1], V[j + 1][i]]; Q = [U[j][i], U[j][i + 1], U[j + 1][i + 1], U[j + 1][i]]
            for t in ((0, 1, 2), (0, 2, 3)):
                R.tri(mat, *[P[k] for k in t], hint=hint, uvs=[Q[k] for k in t])


def platte(R, mat, poly, y0, y1, bruchkanten=(), ch=0.012, kachel=1.0):
    """Prisma aus Grundriss poly [(x, z)] mit gefaster Ober-/Unterkante; Kanten in bruchkanten zeigen Bruchflaeche."""
    if bruchkanten:                                                 # Bruchkanten unterteilen und verrauschen (weniger kantig)
        neu, kanten = [], []
        for i in range(len(poly)):
            a, b = np.array(poly[i], float), np.array(poly[(i + 1) % len(poly)], float); L = float(np.linalg.norm(b - a))
            teile = max(1, int(L / 0.018)) if i in bruchkanten else 1
            for t in range(teile):
                q = a + (b - a) * (t / teile)
                if t:
                    r_ = _rausch3((q[0], y0, q[1]), 0.05)[[0, 2]] * 0.011
                    q = q + r_
                if i in bruchkanten: kanten.append(len(neu))
                neu.append((float(q[0]), float(q[1])))
        poly, bruchkanten = neu, kanten
    P = np.array(poly, float); n = len(P)
    s = 1 if sum(P[i - 1][0] * P[i][1] - P[i][0] * P[i - 1][1] for i in range(n)) > 0 else -1
    en = []
    for i in range(n):
        d = P[(i + 1) % n] - P[i]; d /= np.linalg.norm(d); en.append(np.array([d[1], -d[0]]) * s)
    I = []                                                          # nach innen versetzter Ring (Fase)
    for i in range(n):
        a, b = en[i - 1], en[i]; I.append(P[i] - (a + b) / max(1 + float(a @ b), 0.3) * ch)
    v3 = lambda p, y: np.array([p[0], y, p[1]])
    for t in ohren([tuple(p) for p in I]):
        for y, hy in ((y1, 1), (y0, -1)):
            R.tri(mat, *[v3(I[k], y) for k in t], hint=(0, hy, 0), uvs=[(I[k][0] / kachel, I[k][1] / kachel) for k in t])
    u = 0.0
    for i in range(n):
        j = (i + 1) % n; L = float(np.linalg.norm(P[j] - P[i])); m = bruch() if i in bruchkanten else mat
        ka = 2.0 if i in bruchkanten else 1 / kachel
        if i in bruchkanten:                                        # raue, ausgebrochene Flanke
            def rand(q, f):
                y = y0 + ch + (y1 - y0 - 2 * ch) * f
                w = math.sin(math.pi * f) ** 0.6
                d = (0.006 + 0.011 * _rausch3((q[0], y, q[1]), 0.03)[0] + 0.005 * _rausch3((q[0], y, q[1]), 0.012)[1]) * w
                return np.array([q[0] - en[i][0] * d, y, q[1] - en[i][1] * d])
            for k in range(5):
                Q = [rand(P[i], k / 5), rand(P[j], k / 5), rand(P[j], (k + 1) / 5), rand(P[i], (k + 1) / 5)]
                uv = [(u * ka, -Q[0][1] * ka), ((u + L) * ka, -Q[1][1] * ka), ((u + L) * ka, -Q[2][1] * ka), (u * ka, -Q[3][1] * ka)]
                for t in ((0, 1, 2), (0, 2, 3)):
                    R.tri(m, *[Q[n_] for n_ in t], hint=(en[i][0], 0, en[i][1]), uvs=[uv[n_] for n_ in t])
        for (A, B, ya), (D, E, yb), hy in (((P[i], P[j], y0 + ch), (P[i], P[j], y1 - ch), 0), ((P[i], P[j], y1 - ch), (I[i], I[j], y1), 1), ((P[i], P[j], y0 + ch), (I[i], I[j], y0), -1)):
            if i in bruchkanten and hy == 0: continue
            Q = [v3(A, ya), v3(B, ya), v3(E, yb), v3(D, yb)]
            uv = [(u * ka, -ya * ka), ((u + L) * ka, -ya * ka), ((u + L) * ka, -(yb + 0.01 * abs(hy)) * ka), (u * ka, -(yb + 0.01 * abs(hy)) * ka)]
            for t in ((0, 1, 2), (0, 2, 3)):
                R.tri(m, *[Q[k] for k in t], hint=(en[i][0], hy, en[i][1]), uvs=[uv[k] for k in t])
        u += L


def dreh_y(w): return np.array([[math.cos(w), 0, math.sin(w)], [0, 1, 0], [-math.sin(w), 0, math.cos(w)]])
def dreh_x(w): return np.array([[1, 0, 0], [0, math.cos(w), -math.sin(w)], [0, math.sin(w), math.cos(w)]])
def dreh_z(w): return np.array([[math.cos(w), -math.sin(w), 0], [math.sin(w), math.cos(w), 0], [0, 0, 1]])


def loser_stein(R, mat, mz, reihe, i, ziel, drehung):
    """Herausgefallener Ziegel, rau gebrochen; die Sichtseite zeigt genau einen Stein der Originaltextur."""
    y0, y1, xs = ZIEGEL[reihe]; x0, x1 = xs[i % len(xs)]
    BR.quader(R, (x0, y0, 0.0), (x1, y1, 0.095), lambda m, n: mat if n[2] > 0.5 else mz,
              lambda p, n: (p[0], -p[1]) if n[2] > 0.5 else ((p[0] + p[2]) * 2, -(p[1] + p[2] * abs(n[1])) * 2),
              amp=0.008, rund=0.009, zelle=0.032, seed=i * 0.7, dreh=(drehung, (ziel[0], ziel[1] + (y1 - y0) / 2 + 0.006, ziel[2])))


def in_breite(R, mk, lo, hi, achsen=(0,)):
    """Punkte ab Marke, die aus der Zelle ragen, an die Zellgrenze zurueckholen (nur Schutt/Bruchstuecke betroffen)."""
    for m, d in R.prims.items():
        for i in range(mk[0].get(m, 0), len(d["P"])):
            p = list(d["P"][i])
            for a in achsen: p[a] = min(max(p[a], lo), hi)
            d["P"][i] = tuple(p)


def schieb_hinein(R, mk, lo, hi):
    """Ganzes Teil ab Marke in x nach [lo, hi] schieben."""
    pts = np.array([p for m, d in R.prims.items() for p in d["P"][mk[0].get(m, 0):]])
    R.xform(mk, None, (max(0.0, lo - pts[:, 0].min()) - max(0.0, pts[:, 0].max() - hi), 0, 0))


# ====================================================================== Eckpfeiler
class Pfeiler(Familie):
    def id(self, variante, groesse, lage, zust):
        return "ls_block_eckpfeiler_ziegel_1x1" + ("" if zust == "heil" else "_" + zust)


P_F = Pfeiler("ls_block_eckpfeiler_ziegel", varianten=["std"], groessen=["1x1"], lagen=(), tiefe=0.76,
              quellen=["Poly Haven CC0: brick_wall_001, white_stucco_02", "ambientCG CC0: Bricks102, Moss001, Concrete034, Granite002A", "eigen: welle14 stahl_verzinkt_rostadern"])


@P_F.bauen
def baue_pfeiler(k):
    from glbbau import Mesh
    st = ZNR[k.zust]; R = Mesh(); rng = np.random.default_rng(4300 + st)
    MK, MM, MS, MP, MA = klinker(k.zust), mortel(k.zust), sockel(k.zust), putz(k.zust), stahl(k.zust)

    MZ = BR.ziegel()

    # Schaft
    L = []
    if st == 1: L = [steinloch(0, "G", halb=True, start=1)]
    if st == 2: L = [steinloch(0, "K", start=1), steinloch(0, "J", halb=True, start=0), steinloch(1, "H"), steinloch(0, "I", start=1), steinloch(1, "B", halb=True), steinloch(3, "C", halb=True), steinloch(0, "B", halb=True, start=2)]
    if st == 3: L = [steinloch(0, "B", start=0), steinloch(3, "C", halb=True)]
    schaft(R, MK, MZ, L, 1.0 if st < 3 else FUGE[3])
    if st == 3: mauerwerk(R, MK, MZ, MM, rng)
    else: R.quad(MM, (-0.29, 0.999, -0.29), (0.29, 0.999, -0.29), (0.29, 0.999, 0.29), (-0.29, 0.999, 0.29), hint=(0, 1, 0))

    # Sockel
    sockelring(R, MS)
    for t, y, hy in ((0, 0.2, 1), (1, 0.001, -1)):
        h = 0.292 if hy > 0 else 0.336
        R.quad(MS, (-h, y, -h), (h, y, -h), (h, y, h), (-h, y, h), hint=(0, hy, 0))

    if st:
        for i in range(14 + 7 * st):                              # Moospolster am Ziegelfuss
            u = rng.uniform(0, 2.4); x, z = umriss(u, 0.3, 0.014, 0.006 + rng.uniform(0, 0.016))
            BR.brocken(R, moos_mat(k.zust), rng, (x, 0.195, z), rng.uniform(0.014, 0.032), 1)

    # Gesims
    q = 0.38
    voll = [(-q, q), (q, q), (q, -q), (-q, -q)]
    if st < 2:
        platte(R, MP, voll, 1.0, 1.08)
    elif st == 2:                                              # Ecke vorn rechts abgeplatzt
        platte(R, MP, [(-q, q), (0.12, q), (0.17, 0.29), (0.25, 0.27), (0.28, 0.19), (q, 0.14), (q, -q), (-q, -q)], 1.0, 1.08, bruchkanten=(1, 2, 3, 4))
        mk = R.mark(); platte(R, MP, [(-0.11, -0.07), (0.09, -0.09), (0.12, 0.04), (-0.02, 0.1)], 0.0, 0.08, bruchkanten=(0, 1, 2, 3))
        R.xform(mk, dreh_y(0.5), (0.38, 0.0, 0.39))
    else:                                                      # nur das hintere linke Stueck liegt noch, Rest abgestuerzt
        platte(R, MP, [(-q, 0.02), (-0.26, -0.03), (-0.19, -0.13), (-0.06, -0.12), (-0.02, -0.25), (0.08, -q), (-q, -q)], 0.92, 1.0, bruchkanten=(0, 1, 2, 3, 4))
        for poly, pos, rx, ry in (([(-0.17, -0.11), (0.14, -0.12), (0.17, 0.02), (0.02, 0.12), (-0.15, 0.08)], (0.27, 0.002, 0.38), 0.0, 0.2),
                                  ([(-0.12, -0.08), (0.1, -0.11), (0.12, 0.09), (-0.08, 0.07)], (-0.38, 0.05, 0.37), 0.3, 1.1),
                                  ([(-0.09, -0.06), (0.08, -0.08), (0.02, 0.1)], (0.4, 0.002, -0.12), 0.0, 2.3)):
            mk = R.mark(); platte(R, MP, poly, -0.0, 0.075, bruchkanten=(1, 2, 3))
            R.xform(mk, dreh_y(ry) @ dreh_x(rx), pos)

    # Stahlleiste (Tropfkante hinten, wie alt) und vier Mutternkoepfe
    if st < 3:
        mk = R.mark(); R.box(MA, -0.38, 0.38 if st < 2 else 0.19, 0.98, 1.012, -0.382, -0.34, ch=0.003, col=False)
        if st == 2: R.box(MA, 0.19, 0.38, 0.952, 0.984, -0.384, -0.342, ch=0.003, col=False)
    else:
        mk = R.mark(); R.box(MA, -0.3, 0.3, 0.0, 0.01, -0.02, 0.02, ch=0.003, col=False); R.xform(mk, dreh_y(1.35), (-0.43, 0.002, 0.02))
    for i, (x, z) in enumerate(((-0.30, -0.30), (0.30, -0.30), (-0.30, 0.30), (0.30, 0.30))):
        if (st == 2 and i == 3) or (st == 3 and i != 0): continue
        ym = 1.0 if st == 3 else 1.08
        R.tube(MA, (x, ym - 0.001, z), (x, ym + 0.004, z), 0.02, segs=10, col=False)
        R.tube(MA, (x, ym + 0.004, z), (x, ym + 0.016, z), 0.015, segs=6, col=False)

    # Schutt
    if st >= 2:
        for x, z, g in ((0.42, 0.3, 0.085), (0.3, 0.44, 0.06), (0.45, 0.45, 0.04), (-0.1, 0.43, 0.045), (0.44, 0.05, 0.055)):
            BR.brocken(R, bruch(), rng, (x, 0.0, z), g)
        loser_stein(R, MK, MZ, "C", 1, (0.2, 0.0, 0.42), dreh_y(0.4))
        for i in range(14 * st):
            u = rng.uniform(0, 2.4); x, z = umriss(u, 0.34, 0.02, rng.uniform(0.02, 0.13))
            if x < 0.05 and z < 0.05: continue
            BR.brocken(R, (MZ, bruch(), MM)[i % 3], rng, (x, 0.0, z), rng.uniform(0.012, 0.035), 1)
    if st == 3:
        loser_stein(R, MK, MZ, "A", 2, (0.41, 0.0, -0.3), dreh_y(1.9))
        loser_stein(R, MK, MZ, "H", 0, (-0.22, 0.0, 0.43), dreh_y(-0.25))
        loser_stein(R, MK, MZ, "E", 1, (0.43, 0.0, 0.17), dreh_y(1.3))
        for x, z, g in ((0.38, 0.28, 0.1), (-0.42, -0.25, 0.07), (0.05, 0.44, 0.075), (0.43, -0.42, 0.06), (-0.4, 0.42, 0.05)):
            BR.brocken(R, MZ if x > 0 else bruch(), rng, (x, 0.0, z), g)

    in_breite(R, ({}, 0), -0.5, 0.5, achsen=(0, 2))
    glaetten(R, [MK, MS, MP], 42.0)
    glaetten(R, [bruch(), MZ, MM], 55.0)
    R.cols.clear()
    R.cols.append(("box", (-0.34, 0.34, 0.0, 0.2, -0.34, 0.34)))
    R.cols.append(("box", (-0.3, 0.3, 0.2, 1.0 if st < 3 else 0.6, -0.3, 0.3)))
    if st < 3: R.cols.append(("box", (-0.38, 0.38, 1.0, 1.08, -0.38, 0.38)))
    return Teil(R, extras=dict(textur_quelle="cc0:brick_wall_001, cc0:white_stucco_02 (Originaltexturen); eigen:welle14 (Stahl); "
                                         "fab-angeglichen:Bricks102 (Sockel); cc0:Moss001, cc0:Concrete034+Granite002A (Bruch)"))


# ====================================================================== Blende
TW, TH = 1024, 384
# Querschnitt (s = nach aussen ab Blechrueckseite, y): gekantetes Blech mit oberer und unterer Abkantung
PROFIL = runden([(-0.02, 0.600), (0.022, 0.600), (0.022, 0.990), (-0.010, 0.990),
                 (-0.010, 0.976), (0.0, 0.962), (0.0, 0.630), (-0.02, 0.612)], 0.008, 5)
BOGEN = [0.0]
for _i in range(len(PROFIL)): BOGEN.append(BOGEN[-1] + math.dist(PROFIL[_i], PROFIL[(_i + 1) % len(PROFIL)]))


def blech(zust, falz=False):
    """Originales Anthrazit (einfarbig wie alt), u = Laenge / 2 m, v = Bogenlaenge. Kratzer als feine Rillen (Normalkarte,
    leicht dunkler), Rost nur an der Unterkante, Staub."""
    key = ("bl", zust, falz)
    if key in _M: return _M[key]
    st = ZNR[zust]; L = BOGEN[-1]; rng = np.random.default_rng(91)
    a = np.array([62, 66, 72], np.float32) * (1 + (_noise(93, TH, TW, 14, 6) - 0.5) * 0.045 + (_noise(94, TH, TW, 300, 110) - 0.5) * 0.05)[..., None]
    v = (np.arange(TH) + 0.5) / TH * L
    ecken = np.array(PROFIL + [PROFIL[0]])
    s_v = np.interp(v, BOGEN, ecken[:, 0])[:, None]; y_v = np.interp(v, BOGEN, ecken[:, 1])[:, None]
    fein = _noise(95, TH, TW, 260, 100); grob = _noise(97, TH, TW, 30, 8)
    unten = np.clip(1 - (y_v - 0.600) / 0.020, 0, 1) * (s_v > -0.005)
    kratz = np.zeros((TH, TW), np.float32)
    for _ in range(16 + 16 * st):
        x, y = rng.integers(0, TW), rng.integers(0, TH); s = rng.uniform(-0.6, 0.6); t = rng.uniform(0.45, 1.0); n_ = int(rng.integers(6, 40))
        for i in range(n_): kratz[int(y + i * s) % TH, (x + i) % TW] = t * math.sin(math.pi * (i + 1) / (n_ + 1)) ** 0.4
    a = a * (1 - 0.18 * kratz[..., None])
    rost = np.clip((unten * 0.8 + grob * 0.6 + fein * 0.5 - (1.34 - 0.12 * st)) * 2.6, 0, 1) * np.clip(unten * 2, 0, 1)
    rton = np.array([86, 50, 32], np.float32) + (fein - 0.5)[..., None] * np.array([60, 36, 20], np.float32)
    a = a * (1 - rost[..., None]) + rton * rost[..., None]
    lauf = np.clip((_noise(101, TH, TW, 190, 2) - 0.68) * 3.5, 0, 1) * np.clip(1 - (y_v - 0.6) / 0.22, 0, 1)
    a = _misch(a, (96, 64, 42), lauf * 0.1 * st)
    staub = np.clip((_noise(103, TH, TW, 20, 8) - 0.45) * 2, 0, 1) * (0.05 + 0.035 * st)
    a = _misch(a, (122, 112, 94), staub); a *= 1 - 0.03 * st
    ro = 132 + 14 * staub / 0.3 + 100 * rost + 30 * kratz + 8 * st
    me = 204 * (1 - 0.8 * rost)
    nm = _normal(-ndi.gaussian_filter(kratz, 0.7, mode="wrap") + rost * fein * 0.8, 0.9)
    a = a * 0.86                                                       # Ton wie das Original im Bild (dunkles Anthrazit)
    if falz: a = a * 1.08; ro = ro - 6
    _M[key] = _mat(_name("ls_stahl_falz" if falz else "ls_stahl_anthrazit2", zust), a, nm, ro, me, qa=80, qn=66)
    return _M[key]


def verz(zust):
    key = ("vz", zust)
    if key not in _M:
        st = ZNR[zust]; n = 128; a = _arr("Metal063", "Color", n, n); a = a / a.mean() * np.array([120, 123, 130], np.float32)
        rost = np.clip((_noise(105, n, n, 12, 12) - (0.86 - 0.11 * st)) * 4, 0, 1)
        a = _misch(a, (112, 68, 40), rost * 0.85); a *= 1 - 0.06 * st
        _M[key] = _mat(_name("ls_stahl_verz2", zust), a, _arr("Metal063", "NormalGL", n, n), 100 + 30 * st + 100 * rost, 230 * (1 - rost), uv=4.0)
    return _M[key]


def falzleiste(R, mat, x, z):
    """Deckfalz: flach gerundete Leiste (24 mm breit, 4,5 mm hoch) senkrecht auf der Sichtflaeche, Enden geschlossen."""
    q = [(x + 0.012 - 0.012 * math.cos(math.pi * k / 10), z - 0.0004 + 0.0049 * math.sin(math.pi * k / 10) ** 0.6) for k in range(11)]
    y0, y1 = 0.609, 0.981
    for (ax, az), (bx, bz) in zip(q, q[1:]):
        R.quad(mat, (ax, y0, az), (bx, y0, bz), (bx, y1, bz), (ax, y1, az), hint=((ax + bx) / 2 - x - 0.012, 0, 0.01))
    for y, sg in ((y0, -1), (y1, 1)):
        R.poly(mat, [(px, y, pz) for px, pz in q], hint=(0, sg, 0))


def rostfleck(R, mat, x, y, z, rng, lauf):
    """Unregelmaessiger Rosthof um eine Schraube (hauchduenn auf der Sichtflaeche), ab verwittert mit kurzer Fahne."""
    pts = [(x + math.cos(w) * r_, y + math.sin(w) * r_ * (1 if math.sin(w) > 0 else 1 + lauf), z + 0.0005)
           for w, r_ in ((2 * math.pi * k / 16, rng.uniform(0.0128, 0.0165)) for k in range(16))]
    R.poly(mat, pts, hint=(0, 0, 1))


def blech_zug(R, mat, pts, ua=0.0, ub=None, verform=None, schritt=9.0, u_tex=0.0, riss=(0, 0), fein=0.0):
    """PROFIL entlang der Achse pts [(x, z)] (Gehrung), von ua bis ub; aussen = (-tz, tx). verform(u, s, y) -> (s, y).
    riss[k] != 0: Ende k ausgerissen (Saat). fein > 0: Profilkanten auf diese Laenge unterteilen (fuer Beulen)."""
    prof, bog, grenz = PROFIL, BOGEN, None
    if fein or riss[0] or riss[1]:
        kante = fein or 0.02
        trenn = next(i for i in range(len(PROFIL) // 3, len(PROFIL)) if PROFIL[i][0] < -0.004 and PROFIL[i][1] < 0.981)
        prof, bog = [], []
        for k, p in enumerate(PROFIL):
            if k == trenn: grenz = len(prof)
            q = PROFIL[(k + 1) % len(PROFIL)]; m = max(1, int(math.ceil(math.dist(p, q) / kante)))
            for j in range(m):
                prof.append((p[0] + (q[0] - p[0]) * j / m, p[1] + (q[1] - p[1]) * j / m))
                bog.append(BOGEN[k] + (BOGEN[k + 1] - BOGEN[k]) * j / m)
        bog.append(BOGEN[-1])
    V = [np.array([x, 0, z], float) for x, z in pts]
    seg = []; u = 0.0
    for a, b in zip(V, V[1:]):
        L = float(np.linalg.norm(b - a)); t = (b - a) / L; seg.append((u, u + L, a, b, t, np.array([-t[2], 0, t[0]]))); u += L
    ub = u if ub is None else ub
    mi = [seg[0][5]] + [(p[5] + q[5]) / (1 + float(p[5] @ q[5])) for p, q in zip(seg, seg[1:])] + [seg[-1][5]]
    vf = verform or (lambda u, s, y: (s, y))

    def pos(i, u, s, y):
        u0, u1, a, b, t, n = seg[i]
        for k, ende in enumerate((ua, ub)):
            if riss[k] and abs(u - ende) < 1e-6:
                u = u + float(BR.rausch3((y, s, riss[k] * 0.37), 0.075)[0] * 0.028 + BR.rausch3((y, s, riss[k]), 0.022)[1] * 0.007)
        f = (u - u0) / (u1 - u0); s2, y2 = vf(u, s, y)
        return (a + mi[i] * s2) * (1 - f) + (b + mi[i + 1] * s2) * f + np.array([0, y2, 0])
    n = len(prof); teile = [i for i, g in enumerate(seg) if min(g[1], ub) - max(g[0], ua) > 1e-6]
    for i in teile:
        a0, b0 = max(ua, seg[i][0]), min(ub, seg[i][1])
        us = np.linspace(a0, b0, max(2, int(math.ceil((b0 - a0) / schritt)) + 1))
        for a, b in zip(us, us[1:]):
            for k in range(n):
                p, q = prof[k], prof[(k + 1) % n]
                hint = seg[i][5] * (q[1] - p[1]) + np.array([0, -(q[0] - p[0]), 0])
                Q = [pos(i, a, *p), pos(i, b, *p), pos(i, b, *q), pos(i, a, *q)]
                uv = [((w + u_tex) / 2.0, bog[j] / bog[-1]) for w, j in ((a, k), (b, k), (b, k + 1), (a, k + 1))]
                for t in ((0, 1, 2), (0, 2, 3)):
                    R.tri(mat, *[Q[j] for j in t], hint=hint, uvs=[uv[j] for j in t])
    for i, u, sg, k in ((teile[0], ua, -1, 0), (teile[-1], ub, 1, 1)):
        if riss[k]:                                                  # Rissflanke als Band (kein Faecher)
            A = list(range(grenz)); I_ = list(range(grenz, n))[::-1]; a = b = 0
            while a < len(A) - 1 or b < len(I_) - 1:
                wa = b >= len(I_) - 1 or (a < len(A) - 1 and (a + 1) / (len(A) - 1) <= (b + 1) / (len(I_) - 1))
                drei = (A[a], A[a + 1] if wa else I_[b + 1], I_[b])
                R.tri(mat, *[pos(i, u, *prof[j]) for j in drei], hint=seg[i][4] * sg, uvs=[(prof[j][0] + 0.3, prof[j][1]) for j in drei])
                if wa: a += 1
                else: b += 1
            continue
        for t in ohren(prof):
            R.tri(mat, *[pos(i, u, *prof[j]) for j in t], hint=seg[i][4] * sg, uvs=[(prof[j][0] + 0.3, prof[j][1]) for j in t])


def schraube(R, mz, dicht, p, richtung):
    p = np.asarray(p, float); d = np.asarray(richtung, float)
    R.tube(dicht, p, p + d * 0.003, 0.0125, segs=14, col=False)
    R.tube(mz, p + d * 0.003, p + d * 0.010, 0.0085, segs=6, col=False); R.tube(mz, p + d * 0.010, p + d * 0.012, 0.0052, segs=10, col=False)


class Blende(Familie):
    def id(self, variante, groesse, lage, zust):
        return "ls_block_vordach_stahl_blende_%s%s" % (self._form(variante, groesse), "" if zust == "heil" else "_" + zust)

    @staticmethod
    def _form(variante, groesse):
        return groesse if variante == "gerade" else "ecke_%s_%s" % (groesse, variante.split("_")[1])

    def auftraege(self, *a, **k):
        liste = [("gerade", g) for g in ("1x1", "2x1", "3x1")] + [("ecke_links", "1x1"), ("ecke_rechts", "1x1")]
        return [(v, g, None, z) for v, g in liste for z in self.zustaende]


B_F = Blende("ls_block_vordach_stahl_blende", varianten=["gerade"], lagen=(), tiefe=0.95,
             quellen=["ambientCG CC0: Metal063"])
ZF = 0.905


@B_F.bauen
def baue_blende(k):
    from glbbau import Mesh
    st = ZNR[k.zust]; R = Mesh(); w = k.w; x0, x1 = -w / 2, w / 2
    MB, MZ, MF = blech(k.zust), verz(k.zust), blech(k.zust, True); MD = C.flach((28, 28, 30), "ls_dichtung2", 0.9, 0.0)
    MR = C.flach((74, 46, 32), "ls_rosthof", 0.95, 0.0); rng = np.random.default_rng(77 + st)
    ecke = None if k.variante == "gerade" else k.variante.split("_")[1]
    if ecke == "rechts": pfad = [(x0, ZF), (x1 - 0.022, ZF), (x1 - 0.022, 0.02)]; start = 0.0
    elif ecke == "links": pfad = [(x0 + 0.022, 0.02), (x0 + 0.022, ZF), (x1, ZF)]; start = ZF - 0.02       # u, bei dem die Front beginnt
    else: pfad = [(x0, ZF), (x1, ZF)]; start = 0.0
    lang = sum(math.dist(a, b) for a, b in zip(pfad, pfad[1:]))

    stellen = np.linspace(x0 + 0.12, x1 - 0.12, max(2, int(round(w * 2.0))))

    def halter(xs=None):
        for x in (stellen if xs is None else xs):
            R.box(MZ, x - 0.025, x + 0.025, 0.74, 0.86, ZF - 0.03, ZF, ch=0.003, col=False)

    def zier(xa, xb):
        """Deckfalz je Meter und Schrauben auf der Frontflaeche zwischen xa und xb."""
        z = ZF + 0.022
        for m in range(1, w):                                       # Stosse nur zwischen zwei Metern, sonst glatt wie alt
            x = x0 + m - 0.012
            if xa - 1e-6 <= x and x + 0.024 <= xb: falzleiste(R, MF, x, z)
        for i, x in enumerate(np.linspace(x0 + 0.12, x1 - 0.12, max(2, int(round(w * 2.0))))):
            if xa <= x <= xb and not (st >= 2 and i == 1):
                rostfleck(R, MR, x, 0.80, z, rng, 0.35 * st); schraube(R, MZ, MD, (x, 0.80, z), (0, 0, 1))

    def seite(fehlt=False):
        sg = 1 if ecke == "rechts" else -1; x = (x1 if sg > 0 else x0)
        for i, (z, y) in enumerate(((0.12, 0.80), (0.45, 0.80), (0.79, 0.80))):
            if not (fehlt and i == 1): schraube(R, MZ, MD, (x, y, z), (sg, 0, 0))

    if st < 3: halter()
    if st < 2:
        blech_zug(R, MB, pfad)
        zier(x0, x1)
        if ecke: seite()
        cols = [("box", (x0, x1, 0.6, 0.99, ZF - 0.02, ZF + 0.022))]
    elif st == 2:
        # Endstueck (rechts bzw. bei rechter Ecke links) an der Oberkante nach aussen aufgebogen
        links_gebogen = ecke == "rechts"
        sl = 0.8 if w >= 2 else 0.45
        a, b = (x0, x0 + sl) if links_gebogen else (x1 - sl, x1)
        grenze = (start + a - x0, start + b - x0)
        def delle(u, s, y):
            beule = 0.0
            for uc_, yc, ra, tiefe in ((lang * 0.38, 0.74, 0.17, 0.028), (lang * 0.38 + 0.1, 0.86, 0.09, 0.012), (lang * 0.7, 0.66, 0.07, 0.011)):
                d = math.hypot((u - uc_) / ra, (y - yc) / (ra * 0.9))
                if d < 1: beule += tiefe * (1 - d * d) ** 2
            return (s - beule, y)
        for ua, ub in ((0.0, grenze[0]), (grenze[1], lang)):
            if ub - ua > 0.01: blech_zug(R, MB, pfad, ua, ub, verform=delle, schritt=0.022, fein=0.03,
                                         riss=(3 if ua > 0.01 else 0, 5 if ub < lang - 0.01 else 0))
        zier(x0 + (sl if links_gebogen else 0), x1 - (0 if links_gebogen else sl))
        mk = R.mark(); blech_zug(R, MB, pfad, grenze[0], grenze[1] - 0.004, schritt=0.03, fein=0.035,
                                 verform=lambda u, s, y: (s + 0.003 * BR.rau2(u * 0.5, y * 0.5, 9.0), y),
                                 riss=(7 if grenze[0] > 0.01 else 0, 9 if grenze[1] < lang - 0.01 else 0)); zier(a, b - 0.004)
        piv = np.array([(a + b) / 2, 0.99, ZF])
        kipp = dreh_x(-0.19 if ecke else -0.38) @ dreh_z(0.05 if links_gebogen else -0.05)
        R.xform(mk, kipp, piv - kipp @ piv)
        if ecke: seite(fehlt=True)
        cols = [("box", (x0, x1, 0.6, 0.99, ZF - 0.02, ZF + 0.022))]
    else:
        # ein Stueck haengt noch am ersten Halter, der Rest liegt am Boden; bei Ecken bleibt der Schenkel an der Wand
        front = (start, start + w - (0.022 if ecke else 0.0))
        anteil = 0.45
        if ecke == "rechts":
            blech_zug(R, MB, pfad, front[1], lang, riss=(11, 0)); seite(fehlt=True)
        if ecke == "links":
            blech_zug(R, MB, pfad, 0.0, front[0], riss=(0, 13)); seite(fehlt=True)
        haengt_rechts = ecke == "rechts"
        L = front[1] - front[0]; lh = L * anteil
        h_ab = (front[1] - lh, front[1]) if haengt_rechts else (front[0], front[0] + lh)
        boden = (front[0], front[1] - lh - 0.03) if haengt_rechts else (front[0] + lh + 0.03, front[1])
        xa = x0 + h_ab[0] - start
        def wellig(u, s, y):
            return (s + 0.005 * BR.rau2(u * 0.4, y * 0.4, 12.0), y)
        mk = R.mark(); blech_zug(R, MB, pfad, *h_ab, schritt=0.03, fein=0.035, verform=wellig, riss=(0, 15) if not haengt_rechts else (17, 0)); zier(xa, xa + lh)
        mit = [x for x in stellen if xa + 0.03 < x < xa + lh - 0.03]
        halter(mit)                                           # haengen hinter dem Blech und kippen mit
        piv = np.array([x0 + h_ab[1] - start if haengt_rechts else xa, 0.975, ZF])
        kipp = dreh_z(math.radians(16 if haengt_rechts else -16)) @ dreh_x(-0.06)
        R.xform(mk, kipp, piv - kipp @ piv)
        schieb_hinein(R, mk, x0, x1)
        mk = R.mark()
        blech_zug(R, MB, pfad, *boden, verform=lambda u, s, y: (s + 0.045 * max(0.0, 1 - ((u - sum(boden) / 2) / 0.2) ** 2) * (y - 0.6) / 0.39
                                                               + 0.0045 * BR.rau2(u * 0.5, y * 0.5, 14.0), y), schritt=0.025, fein=0.03,
                  riss=(19, 0) if not haengt_rechts else (0, 21))
        pts = np.array([p for m, d in R.prims.items() for p in d["P"][mk[0].get(m, 0):]])
        mitte = (pts.min(0) + pts.max(0)) / 2
        R.xform(mk, None, -mitte)
        R.xform(mk, dreh_y(math.radians(-7 if haengt_rechts else 7) if w > 1 else 0.05) @ dreh_x(-math.pi / 2))
        pts = np.array([p for m, d in R.prims.items() for p in d["P"][mk[0].get(m, 0):]])
        R.xform(mk, None, (mitte[0], 0.001 - pts[:, 1].min(), 0.58))
        schieb_hinein(R, mk, x0, x1)
        for i, (dx, dz) in enumerate(((-0.3, 0.83), (0.1, 0.3), (0.34, 0.76))):
            R.tube(MZ, (dx * min(w, 2), 0.009, dz), (dx * min(w, 2) + 0.004 * i, 0.017, dz), 0.0085, segs=6, col=False)
        for i, x in enumerate([x for x in stellen if x not in mit]):                  # abgerissene Halter liegen am Boden
            mk = R.mark(); R.box(MZ, -0.025, 0.025, 0.0, 0.03, -0.06, 0.06, ch=0.003, col=False)
            R.xform(mk, dreh_y(0.7 + 1.9 * i), (float(np.clip(x, x0 + 0.08, x1 - 0.08)), 0.001, 0.2 + 0.07 * (i % 2)))
        cols = [("box", (x0, x1, 0.0, 0.05, 0.36, 0.8)), ("box", (x0, x1, 0.74, 0.99, ZF - 0.03, ZF + 0.022))]
    if ecke:
        a, b = (x1 - 0.022, x1) if ecke == "rechts" else (x0, x0 + 0.022)
        cols.append(("box", (a, b, 0.6, 0.99, 0.02, ZF)))
    glaetten(R, [MB, MF], 50.0)
    R.cols.clear(); R.cols.extend(cols)
    return Teil(R, extras=dict(textur_quelle="eigen:p1_vordach_stuetzen.py (Anthrazit einfarbig wie alt); cc0:Metal063 (Schrauben)"))


# ======================================================================
if __name__ == "__main__":
    import vorab_pruefung as VP
    out = sys.argv[1]
    for F in (P_F, B_F): F.erzeugen(out, F.auftraege())
    n, nf, fehler, hinweise = VP.pruefe(out)
    print("Vorabpruefung: %d GLB, %d Fehler, %d Hinweise" % (n, sum(map(len, fehler.values())), sum(map(len, hinweise.values()))))
    for titel, d in (("FEHLER", fehler), ("Hinweis", hinweise)):
        for t_, v in d.items(): print("  %s %d %s z.B. %s" % (titel, len(v), t_, v[:4]))
    raise SystemExit(1 if fehler else 0)
