"""Alter Look, neu auf AAA (Master v19 Kap. 04d): ls_block_eckpfeiler_ziegel_1x1 und ls_block_vordach_stahl_blende_*
(1x1, 2x1, 3x1, Ecke links/rechts), je 4 Zustaende, gleiche IDs und Masse. Alt: welle14 (Pfeiler), p1_vordach_stuetzen.py (Blende).
Pfeiler: glatter Schaft mit gerundeten Ecken und der ORIGINAL-Klinkertextur (1 m Kachel wie alt); Fehlstellen an deren echten
Steinen ausgeschnitten. Gesims und Stahl mit Originaltextur. Sockel: Fugenbild/Steingroesse wie alt, Stein aus CC0, Farbe angeglichen.
Blende: gekantetes Blech mit Deckfalz, Schrauben, Kratzern und Rost an den Kanten.
Texturen: industrie_klinker_rotbraun (Poly Haven CC0 brick_wall_001), amt_fassadenputz_hellgrau (Poly Haven CC0 white_stucco_02),
stahl_verzinkt_rostadern (selbst erzeugt, welle14), ambientCG CC0 (Concrete034, Metal063). Der alte Sockel enthielt Megascans-Moos:
seine Pixel werden NICHT uebernommen (nur Fugenlage und Farbstatistik).
Aufruf: python p43_pfeiler_blende.py <ausgabe>"""
import io, os, sys, math
import numpy as np
from PIL import Image
from scipy import ndimage as ndi
from scipy.spatial import cKDTree
os.environ["LS_COLNAME"] = "-colonly"
from familie import Familie, Teil
from glbbau import Mat
import cc0mat as C
from glatt import glaetten, runden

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


def _sockel_grund():
    """Albedo + Hoehe: Steinumrisse (Fugenlage) und Tonwert je Stein wie die alte Textur, Koernung aus CC0-Scans."""
    if "sg" in _M: return _M["sg"]
    n = 1024; alt = _orig(PBR, "altbau_sockel_bruchstein", "albedo", n); g = alt.mean(2)
    g1 = ndi.gaussian_filter(g, 1.2, mode="wrap")
    fuge = (g1 < ndi.gaussian_filter(g, 22, mode="wrap") * 0.80) | (g1 < 50)
    # Steinmitten = Stellen mit groesstem Abstand zur dunklen Fuge; daraus kantige Vielecke (periodisch, leicht verzogen)
    d = ndi.gaussian_filter(np.minimum(ndi.distance_transform_edt(~ndi.binary_opening(fuge, iterations=1)), 60), 11, mode="wrap")
    gross = _noise(83, n, n, 4, 4) > 0.5
    mitten = np.argwhere(np.where(gross, d == ndi.maximum_filter(d, 93, mode="wrap"), d == ndi.maximum_filter(d, 53, mode="wrap")) & (d > 6)).astype(float)
    alle = np.concatenate([mitten + (i * n, j * n) for i in (-1, 0, 1) for j in (-1, 0, 1)])
    yy, xx = np.mgrid[0:n, 0:n].astype(float)
    q = np.stack([yy + (_noise(84, n, n, 22, 22) - 0.5) * 18 + (_noise(85, n, n, 80, 80) - 0.5) * 7,
                  xx + (_noise(86, n, n, 22, 22) - 0.5) * 18 + (_noise(87, n, n, 80, 80) - 0.5) * 7], -1).reshape(-1, 2)
    dd, idx = cKDTree(alle).query(q, 2)
    p1, p2 = alle[idx[:, 0]], alle[idx[:, 1]]
    rand = ((dd[:, 1] ** 2 - dd[:, 0] ** 2) / (2 * np.maximum(np.linalg.norm(p2 - p1, axis=1), 1e-6))).reshape(n, n)    # Abstand zur Mittelsenkrechten
    stein = rand > 1.2 + 5.5 * _noise(88, n, n, 26, 26)
    stein = ndi.binary_opening(stein, iterations=3)
    lab, nr = ndi.label(stein)
    ton = np.stack([np.r_[0.0, ndi.mean(alt[..., c], lab, np.arange(1, nr + 1))] for c in range(3)], -1)
    l = _arr("Concrete034", "Color", n, n).mean(2); l /= l.mean(); korn = _arr("Granite002A", "Color", n, n).mean(2); korn /= korn.mean()
    fleck = _noise(90, n, n, 36, 36) + 0.6 * _noise(91, n, n, 110, 110)
    a = ton[lab] * (1 + (l - 1) * 1.4 + (korn - 1) * 0.35 + (fleck - 0.8) * 0.45)[..., None]
    a[~stein] = (l[~stein] * (0.55 + 0.9 * _noise(93, n, n, 170, 170)[~stein]))[:, None] * np.array([50, 42, 32])
    fugen_ziel = ndi.binary_erosion(fuge, iterations=1) if fuge.mean() > 0.1 else fuge
    a = _angleichen(a, alt, stein, ~fugen_ziel); a = _angleichen(a, alt, ~stein, fugen_ziel)
    a *= (0.86 + 0.14 * np.clip(ndi.distance_transform_edt(stein) / 9, 0, 1))[..., None] / 0.99            # Kantenschatten: Steine zeichnen sich ab
    dist = ndi.distance_transform_edt(stein)
    hoehe = np.clip(dist / 14, 0, 1) ** 0.5 * 9 + (l - 1) * 5 + fleck * 3 + (korn - 1) * 1.0 + _noise(94, n, n, 14, 14) * 6 * stein
    _M["sg"] = (a, ndi.gaussian_filter(hoehe, 0.8, mode="wrap"), ~stein)
    return _M["sg"]


def sockel(zust):
    key = ("so", zust)
    if key not in _M:
        st = ZNR[zust]; n = 1024; a, hoehe, fuge = _sockel_grund(); a = a.copy()
        y = (1 - (np.arange(n) + 0.5)[:, None] / n)
        dreck = np.clip(1 - y / 0.06, 0, 1) * (0.2 + 0.15 * st) * (0.4 + _noise(31, n, n, 30, 30))
        a = _misch(a, (68, 56, 42), np.clip(dreck, 0, 0.8))
        if st:
            moos = np.clip((_noise(37, n, n, 12, 12) + 0.6 * _noise(41, n, n, 100, 100) + 0.35 * fuge - (0.98 - 0.08 * st)) * 3, 0, 1)
            a = _misch(a, (62, 70, 34), moos * 0.6); a *= 1 - 0.04 * st
        fein = _noise(91, n, n, 300, 300)
        _M[key] = _mat(_name("ls_w14_sockel", zust), a, _normal(hoehe, 0.7), np.clip(214 + 30 * (fein - 0.5), 180, 248), qa=74, qn=60, size=(768, 768))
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
    if "br" not in _M:
        n = 256; a = _arr("Concrete034", "Color", n, n) * np.array([0.40, 0.34, 0.29], np.float32); korn = _noise(67, n, n, 60, 60)
        a *= (1 + (korn - 0.5) * 0.45)[..., None]
        _M["br"] = _mat("ls_w14_bruch", a, _normal(korn * 4 + a.mean(2) / 40, 0.8), np.full((n, n), 240.0), uv=2.0, qa=72, qn=62)
    return _M["br"]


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


def schaft(R, mat, mm, loecher, hoehe):
    """Aussenhaut des Schafts (0,6 x 0,6, Ecken 18 mm gerundet). u/v der Textur = Umfang/Hoehe in Metern.
    loecher: ausgebrochene Steine (25 mm tief, Flanken Moertel); hoehe(u): Bruchoberkante. Gibt die Oberkante als Ring zurueck."""
    h, r, tief = 0.3, 0.018, 0.045
    us = set(stuetzstellen(0, 2.4, h, r))
    for k in range(5):
        for d in (-r * 0.75, -r * 0.25, r * 0.25, r * 0.75):
            if 0 < k * 2 * h + d < 2.4: us.add(k * 2 * h + d)
    us |= {round(i * 0.15, 4) for i in range(17)}
    for u0, u1, _, _ in loecher: us |= {u0, u1}
    us = sorted(us)
    ys = {0.2, 1.0} | set(FUGE)
    for _, _, y0, y1 in loecher: ys |= {max(y0, 0.2), min(y1, 1.0)}
    ys = sorted(ys)
    spalten = []                                                    # (u0, u1, Oberkante)
    for a, b in zip(us, us[1:]):
        if b - a > 1e-5: spalten.append((a, b, float(hoehe((a + b) / 2))))

    def p(u, y, d=0.0):
        q = umriss(u, h, r, -d); return np.array([q[0], y, q[1]])

    def loch(u, y): return any(u0 < u < u1 and y0 < y < y1 for u0, u1, y0, y1 in loecher)

    def rechteck(m, P, U, hint):
        for t in ((0, 1, 2), (0, 2, 3)):
            R.tri(m, *[P[i] for i in t], hint=hint, uvs=[U[i] for i in t])

    for i, (a, b, top) in enumerate(spalten):
        n = umriss((a + b) / 2, h, r, 1) - umriss((a + b) / 2, h, r, 0); aus = np.array([n[0], 0, n[1]])
        for y0, y1 in zip(ys, ys[1:]):
            y1 = min(y1, top)
            if y1 - y0 < 1e-5: continue
            d = tief if loch((a + b) / 2, (y0 + y1) / 2) else 0.0
            rechteck(mm if d else mat, [p(a, y0, d), p(b, y0, d), p(b, y1, d), p(a, y1, d)], [(a, -y0), (b, -y0), (b, -y1), (a, -y1)], aus)
    for u0, u1, y0, y1 in loecher:                                  # Flanken der Fehlstellen
        y0, y1 = max(y0, 0.2), min(y1, hoehe((u0 + u1) / 2))
        if y1 <= y0: continue
        t = np.array([TANG[int(u0 // FACE) % 4][0], 0, TANG[int(u0 // FACE) % 4][1]], float)
        for u, sg in ((u0, 1), (u1, -1)):
            rechteck(mm, [p(u, y0), p(u, y0, tief), p(u, y1, tief), p(u, y1)], [(0, -y0), (tief, -y0), (tief, -y1), (0, -y1)], t * sg)
        for y, sg in ((y0, 1), (y1, -1)):
            rechteck(mm, [p(u0, y), p(u1, y), p(u1, y, tief), p(u0, y, tief)], [(u0, 0), (u1, 0), (u1, tief), (u0, tief)], np.array([0, sg, 0.0]))
    ring = []
    for a, b, top in spalten:
        ring += [p(a, top), p(b, top)]
    return ring


def deckel_bruch(R, deckmat, ring, rng):
    """Raue Bruchflaeche oben auf dem abgebrochenen Schaft (Stufen der Schichten bleiben sichtbar)."""
    mitte = np.array([rng.uniform(-0.05, 0.05), float(np.mean([q[1] for q in ring])) + 0.02, rng.uniform(-0.05, 0.05)])
    innen = [mitte + (q - mitte) * 0.55 + _rausch3(q, 0.06) * (0.0, 0.03, 0.0) for q in ring]
    for i in range(len(ring)):
        j = (i + 1) % len(ring)
        for t in ((ring[i], ring[j], innen[j]), (ring[i], innen[j], innen[i]), (innen[i], innen[j], mitte)):
            if np.linalg.norm(np.cross(t[1] - t[0], t[2] - t[0])) < 1e-9: continue
            fein_tri(R, deckmat, t, 2, lambda q: q + _rausch3(q, 0.045) * (0.0, 0.02, 0.0) * min(1.0, max(0.0, 0.285 - math.hypot(q[0], q[2])) * 9), (0, 1, 0))


def ring_band(R, mat, h, r, profil, kachel_u, kachel_v):
    """Profil [(o, y)] rund um ein Quadrat ziehen (flache Facetten, UV = Umfang / Bogenlaenge)."""
    us = stuetzstellen(0, 8 * h, h, r)
    bogen = [0.0]
    for p, q in zip(profil, profil[1:]): bogen.append(bogen[-1] + math.dist(p, q))
    for k in range(len(profil) - 1):
        (o0, y0), (o1, y1) = profil[k], profil[k + 1]
        for a, b in zip(us, us[1:]):
            m = umriss((a + b) / 2, h, r, 1) - umriss((a + b) / 2, h, r, 0)
            P = [np.array([umriss(u, h, r, o)[0], y, umriss(u, h, r, o)[1]]) for u, o, y in ((a, o0, y0), (b, o0, y0), (b, o1, y1), (a, o1, y1))]
            uv = [(u / kachel_u, -(profil[0][1] + s) / kachel_v) for u, s in ((a, bogen[k]), (b, bogen[k]), (b, bogen[k + 1]), (a, bogen[k + 1]))]
            n = (o1 - o0)
            hint = (m[0] * (y1 - y0), -n, m[1] * (y1 - y0))
            for t in ((0, 1, 2), (0, 2, 3)):
                R.tri(mat, *[P[i] for i in t], hint=hint, uvs=[uv[i] for i in t])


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
        for (A, B, ya), (D, E, yb), hy in (((P[i], P[j], y0 + ch), (P[i], P[j], y1 - ch), 0), ((P[i], P[j], y1 - ch), (I[i], I[j], y1), 1), ((P[i], P[j], y0 + ch), (I[i], I[j], y0), -1)):
            Q = [v3(A, ya), v3(B, ya), v3(E, yb), v3(D, yb)]
            uv = [(u * ka, -ya * ka), ((u + L) * ka, -ya * ka), ((u + L) * ka, -(yb + 0.01 * abs(hy)) * ka), (u * ka, -(yb + 0.01 * abs(hy)) * ka)]
            for t in ((0, 1, 2), (0, 2, 3)):
                R.tri(m, *[Q[k] for k in t], hint=(en[i][0], hy, en[i][1]), uvs=[uv[k] for k in t])
        u += L


_G = np.random.default_rng(977).random((16, 16, 16, 3)) * 2 - 1


def _rausch3(p, zelle):
    """Glattes 3D-Wertrauschen (-1..1 je Achse), nur vom Ort abhaengig: gemeinsame Kanten bleiben dicht."""
    q = np.asarray(p, float) / zelle; i = np.floor(q).astype(int); f = q - i; f = f * f * (3 - 2 * f); out = np.zeros(3)
    for dx in (0, 1):
        for dy in (0, 1):
            for dz in (0, 1):
                w = (f[0] if dx else 1 - f[0]) * (f[1] if dy else 1 - f[1]) * (f[2] if dz else 1 - f[2])
                out += w * _G[(i[0] + dx) % 16, (i[1] + dy) % 16, (i[2] + dz) % 16]
    return out


def fein_tri(R, mat, ecken, n, verschieb, hint):
    """Dreieck in n*n Teildreiecke, jeden Punkt durch verschieb(p) versetzen."""
    a, b, c = (np.asarray(x, float) for x in ecken)
    P = {(i, j): verschieb(a + (b - a) * (i / n) + (c - a) * (j / n)) for i in range(n + 1) for j in range(n + 1 - i)}
    for i in range(n):
        for j in range(n - i):
            R.tri(mat, P[i, j], P[i + 1, j], P[i, j + 1], hint=hint)
            if i + j < n - 1: R.tri(mat, P[i + 1, j], P[i + 1, j + 1], P[i, j + 1], hint=hint)


def brocken(R, mat, rng, c, g, n=2):
    E = np.array([[x, y, z] for x in (-1, 1) for y in (-1, 1) for z in (-1, 1)], float) * rng.uniform(0.55, 1.0, (8, 3)) * g / 2
    a = rng.uniform(0, math.pi); E = E @ np.array([[math.cos(a), 0, -math.sin(a)], [0, 1, 0], [math.sin(a), 0, math.cos(a)]])
    E[:, 1] -= E[:, 1].min(); E += np.asarray(c, float); m = E.mean(0); rad = float(np.linalg.norm(E - m, axis=1).mean()) * 0.78

    def form(p):                                                   # Kanten gerundet (halb zur Kugel) + Rauschen
        d = p - m; l = float(np.linalg.norm(d)) + 1e-9
        q = m + d * (0.6 + 0.4 * rad / l) + _rausch3(p, g * 0.3) * g * 0.11
        q[1] = max(q[1], float(c[1]))
        return q
    for f in ((0, 1, 3, 2), (4, 6, 7, 5), (0, 4, 5, 1), (2, 3, 7, 6), (0, 2, 6, 4), (1, 5, 7, 3)):
        for t in ((f[0], f[1], f[2]), (f[0], f[2], f[3])):
            if n == 1: R.tri(mat, *E[list(t)], hint=E[list(t)].mean(0) - m)
            else: fein_tri(R, mat, E[list(t)], n, form, E[list(t)].mean(0) - m)


def dreh_y(w): return np.array([[math.cos(w), 0, math.sin(w)], [0, 1, 0], [-math.sin(w), 0, math.cos(w)]])
def dreh_x(w): return np.array([[1, 0, 0], [0, math.cos(w), -math.sin(w)], [0, math.sin(w), math.cos(w)]])
def dreh_z(w): return np.array([[math.cos(w), -math.sin(w), 0], [math.sin(w), math.cos(w), 0], [0, 0, 1]])


def loser_stein(R, mat, reihe, i, ziel, drehung):
    """Herausgefallener ganzer Ziegel; die Sichtseite zeigt genau einen Stein der Originaltextur."""
    y0, y1, xs = ZIEGEL[reihe]; x0, x1 = xs[i % len(xs)]
    mk = R.mark(); R.box(mat, x0, x1, y0, y1, 0.0, 0.095, ch=0.006, col=False)
    R.xform(mk, None, (-(x0 + x1) / 2, -(y0 + y1) / 2, -0.0475))
    R.xform(mk, drehung)
    pts = np.array([p for m, d in R.prims.items() for p in d["P"][mk[0].get(m, 0):]])
    R.xform(mk, None, (ziel[0], ziel[1] - pts[:, 1].min(), ziel[2]))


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
              quellen=["Poly Haven CC0: brick_wall_001, white_stucco_02", "ambientCG CC0: Concrete034, Granite002A", "eigen: welle14 stahl_verzinkt_rostadern"])


@P_F.bauen
def baue_pfeiler(k):
    from glbbau import Mesh
    st = ZNR[k.zust]; R = Mesh(); rng = np.random.default_rng(4300 + st)
    MK, MM, MS, MP, MA = klinker(k.zust), mortel(k.zust), sockel(k.zust), putz(k.zust), stahl(k.zust)

    def hoehe(u):
        if st < 3: return 1.0
        ub = (math.floor(u / 0.15) + 0.5) * 0.15
        x, z = umriss(ub, 0.3, 0.018)
        t = (x + z) / 0.6 + 0.12 * math.sin(ub * 9.0) + 0.07 * math.sin(ub * 23.0)        # Ecke vorn rechts am tiefsten
        if x < 0.06 and z < 0.03: return FUGE[10]                    # hinten links traegt das restliche Gesimsstueck
        return FUGE[int(np.clip(round(6.4 - 3.0 * t), 3, 9))]

    # Schaft
    L = []
    if st == 1: L = [steinloch(0, "G", halb=True, start=1)]
    if st == 2: L = [steinloch(0, "K", start=1), steinloch(0, "J", halb=True, start=0), steinloch(1, "H"), steinloch(0, "I", start=1), steinloch(1, "B", halb=True), steinloch(3, "C", halb=True)]
    if st == 3: L = [steinloch(0, "B", start=0), steinloch(3, "C", halb=True), steinloch(0, "E", halb=True, start=1)]
    ring = schaft(R, MK, MM, L, hoehe)
    if st == 3: deckel_bruch(R, bruch(), ring, rng)

    # Sockel
    ring_band(R, MS, 0.34, 0.016, [(-0.004, 0.0), (0.0, 0.006), (0.0, 0.186), (-0.004, 0.196), (-0.012, 0.2), (-0.048, 0.2)], 1.0, 1.0)
    for t, y, hy in ((0, 0.2, 1), (1, 0.001, -1)):
        h = 0.292 if hy > 0 else 0.336
        R.quad(MS, (-h, y, -h), (h, y, -h), (h, y, h), (-h, y, h), hint=(0, hy, 0))

    if st:
        for i in range(18 + 8 * st):                              # Moospolster am Ziegelfuss
            u = rng.uniform(0, 2.4); x, z = umriss(u, 0.3, 0.014, 0.006 + rng.uniform(0, 0.016))
            brocken(R, C.flach((58, 76, 28), "ls_w14_moos", 0.95), rng, (x, 0.196, z), rng.uniform(0.01, 0.022), n=1)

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
        for x, z, g in ((0.42, 0.3, 0.07), (0.3, 0.44, 0.05), (0.45, 0.45, 0.035), (-0.1, 0.43, 0.04), (0.44, 0.05, 0.05)):
            brocken(R, bruch(), rng, (x, 0.0, z), g, n=3)
        loser_stein(R, MK, "C", 1, (0.2, 0.0, 0.42), dreh_y(0.4))
    if st == 3:
        loser_stein(R, MK, "A", 2, (0.41, 0.0, -0.3), dreh_y(1.9))
        loser_stein(R, MK, "H", 0, (-0.22, 0.0, 0.43), dreh_y(-0.25))
        for i in range(34):                                      # Bruchschutt auf dem Stumpf
            u = rng.uniform(0, 2.4); t = rng.uniform(0.3, 0.95); x, z = umriss(u, 0.3, 0.014) * t
            if x + z < -0.3: continue
            y = FUGE[int(np.clip(round(6.4 - 3.0 * (x + z) / 0.6), 3, 9))] - 0.02
            brocken(R, bruch() if i % 3 else MK, rng, (x, y, z), rng.uniform(0.045, 0.11))
        for x, z, g in ((0.38, 0.2, 0.09), (-0.42, -0.25, 0.06), (0.1, 0.45, 0.06), (0.44, -0.42, 0.05), (-0.4, 0.42, 0.04)):
            brocken(R, bruch(), rng, (x, 0.0, z), g)

    in_breite(R, ({}, 0), -0.5, 0.5, achsen=(0, 2))
    glaetten(R, [MK, MS, MP], 38.0)
    glaetten(R, [bruch()], 55.0)
    R.cols.clear()
    R.cols.append(("box", (-0.34, 0.34, 0.0, 0.2, -0.34, 0.34)))
    R.cols.append(("box", (-0.3, 0.3, 0.2, 1.0 if st < 3 else 0.6, -0.3, 0.3)))
    if st < 3: R.cols.append(("box", (-0.38, 0.38, 1.0, 1.08, -0.38, 0.38)))
    return Teil(R, extras=dict(textur_quelle="cc0:brick_wall_001, cc0:white_stucco_02 (Originaltexturen); eigen:welle14 (Stahl); "
                                         "fab-angeglichen:Concrete034+Granite002A (Sockel)"))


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
    a = np.array([62, 66, 72], np.float32) * (1 + (_noise(93, TH, TW, 14, 6) - 0.5) * 0.07 + (_noise(94, TH, TW, 300, 110) - 0.5) * 0.05)[..., None]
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
    staub = np.clip((_noise(103, TH, TW, 20, 8) - 0.45) * 2, 0, 1) * (0.05 + 0.09 * st)
    a = _misch(a, (122, 112, 94), staub); a *= 1 - 0.03 * st
    ro = 127 + 60 * staub / 0.3 + 100 * rost + 30 * kratz + 8 * st
    me = 204 * (1 - 0.8 * rost)
    nm = _normal(-ndi.gaussian_filter(kratz, 0.7, mode="wrap") + rost * fein * 0.8, 0.9)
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


def blech_zug(R, mat, pts, ua=0.0, ub=None, verform=None, schritt=9.0, u_tex=0.0):
    """PROFIL entlang der Achse pts [(x, z)] (Gehrung), von ua bis ub; aussen = (-tz, tx). verform(u, s, y) -> (s, y)."""
    V = [np.array([x, 0, z], float) for x, z in pts]
    seg = []; u = 0.0
    for a, b in zip(V, V[1:]):
        L = float(np.linalg.norm(b - a)); t = (b - a) / L; seg.append((u, u + L, a, b, t, np.array([-t[2], 0, t[0]]))); u += L
    ub = u if ub is None else ub
    mi = [seg[0][5]] + [(p[5] + q[5]) / (1 + float(p[5] @ q[5])) for p, q in zip(seg, seg[1:])] + [seg[-1][5]]
    vf = verform or (lambda u, s, y: (s, y))
    def pos(i, u, s, y):
        u0, u1, a, b, t, n = seg[i]; f = (u - u0) / (u1 - u0); s2, y2 = vf(u, s, y)
        return (a + mi[i] * s2) * (1 - f) + (b + mi[i + 1] * s2) * f + np.array([0, y2, 0])
    n = len(PROFIL); teile = [i for i, g in enumerate(seg) if min(g[1], ub) - max(g[0], ua) > 1e-6]
    for i in teile:
        a0, b0 = max(ua, seg[i][0]), min(ub, seg[i][1])
        us = np.linspace(a0, b0, max(2, int(math.ceil((b0 - a0) / schritt)) + 1))
        for a, b in zip(us, us[1:]):
            for k in range(n):
                p, q = PROFIL[k], PROFIL[(k + 1) % n]
                hint = seg[i][5] * (q[1] - p[1]) + np.array([0, -(q[0] - p[0]), 0])
                Q = [pos(i, a, *p), pos(i, b, *p), pos(i, b, *q), pos(i, a, *q)]
                uv = [((w + u_tex) / 2.0, BOGEN[j] / BOGEN[-1]) for w, j in ((a, k), (b, k), (b, k + 1), (a, k + 1))]
                for t in ((0, 1, 2), (0, 2, 3)):
                    R.tri(mat, *[Q[j] for j in t], hint=hint, uvs=[uv[j] for j in t])
    for i, u, sg in ((teile[0], ua, -1), (teile[-1], ub, 1)):
        for t in ohren(PROFIL):
            R.tri(mat, *[pos(i, u, *PROFIL[j]) for j in t], hint=seg[i][4] * sg, uvs=[(PROFIL[j][0] + 0.3, PROFIL[j][1]) for j in t])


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
            g = max(0.0, 1 - ((u - lang * 0.38) / 0.2) ** 2) if u > 0 else 0.0
            h = max(0.0, 1 - ((y - 0.75) / 0.17) ** 2)
            return (s - 0.022 * g * h, y)
        for ua, ub in ((0.0, grenze[0]), (grenze[1], lang)):
            if ub - ua > 0.01: blech_zug(R, MB, pfad, ua, ub, verform=delle, schritt=0.05)
        zier(x0 + (sl if links_gebogen else 0), x1 - (0 if links_gebogen else sl))
        mk = R.mark(); blech_zug(R, MB, pfad, grenze[0], grenze[1] - 0.004); zier(a, b - 0.004)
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
            blech_zug(R, MB, pfad, front[1], lang); seite(fehlt=True)
        if ecke == "links":
            blech_zug(R, MB, pfad, 0.0, front[0]); seite(fehlt=True)
        haengt_rechts = ecke == "rechts"
        L = front[1] - front[0]; lh = L * anteil
        h_ab = (front[1] - lh, front[1]) if haengt_rechts else (front[0], front[0] + lh)
        boden = (front[0], front[1] - lh - 0.03) if haengt_rechts else (front[0] + lh + 0.03, front[1])
        xa = x0 + h_ab[0] - start
        mk = R.mark(); blech_zug(R, MB, pfad, *h_ab); zier(xa, xa + lh)
        mit = [x for x in stellen if xa + 0.03 < x < xa + lh - 0.03]
        halter(mit)                                           # haengen hinter dem Blech und kippen mit
        piv = np.array([x0 + h_ab[1] - start if haengt_rechts else xa, 0.975, ZF])
        kipp = dreh_z(math.radians(16 if haengt_rechts else -16)) @ dreh_x(-0.06)
        R.xform(mk, kipp, piv - kipp @ piv)
        schieb_hinein(R, mk, x0, x1)
        mk = R.mark()
        blech_zug(R, MB, pfad, *boden, verform=lambda u, s, y: (s + 0.04 * max(0.0, 1 - ((u - sum(boden) / 2) / 0.18) ** 2) * (y - 0.6) / 0.39, y), schritt=0.06)
        pts = np.array([p for m, d in R.prims.items() for p in d["P"][mk[0].get(m, 0):]])
        mitte = (pts.min(0) + pts.max(0)) / 2
        R.xform(mk, None, -mitte)
        R.xform(mk, dreh_y(math.radians(-7 if haengt_rechts else 7) if w > 1 else 0.05) @ dreh_x(-math.pi / 2))
        pts = np.array([p for m, d in R.prims.items() for p in d["P"][mk[0].get(m, 0):]])
        R.xform(mk, None, (mitte[0], 0.001 - pts[:, 1].min(), 0.58))
        schieb_hinein(R, mk, x0, x1)
        for i, (dx, dz) in enumerate(((-0.3, 0.83), (0.1, 0.3), (0.34, 0.76))):
            R.tube(MZ, (dx * min(w, 2), 0.0, dz), (dx * min(w, 2) + 0.004 * i, 0.008, dz), 0.0085, segs=6, col=False)
        for i, x in enumerate([x for x in stellen if x not in mit]):                  # abgerissene Halter liegen am Boden
            mk = R.mark(); R.box(MZ, -0.025, 0.025, 0.0, 0.03, -0.06, 0.06, ch=0.003, col=False)
            R.xform(mk, dreh_y(0.7 + 1.9 * i), (float(np.clip(x, x0 + 0.08, x1 - 0.08)), 0.001, 0.2 + 0.07 * (i % 2)))
        cols = [("box", (x0, x1, 0.0, 0.05, 0.36, 0.8)), ("box", (x0, x1, 0.74, 0.99, ZF - 0.03, ZF + 0.022))]
    if ecke:
        a, b = (x1 - 0.022, x1) if ecke == "rechts" else (x0, x0 + 0.022)
        cols.append(("box", (a, b, 0.6, 0.99, 0.02, ZF)))
    glaetten(R, [MB, MF], 40.0)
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
