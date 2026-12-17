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


def klinker_schaft(zust):
    """Schaftklinker: die Originalkachel ueber den ganzen Umfang (2,4 m x 1 m), dazu Russschwaerze an den Ecken und oben wie alt."""
    key = ("ks", zust)
    if key in _M: return _M[key]
    st = ZNR[zust]; W, H = 2048, 1024; name = "industrie_klinker_rotbraun"
    def breit(art, mode="RGB"):
        a = _orig(PBR, name, art, 1024, mode).astype(np.uint8)
        b = np.asarray(Image.fromarray(a).resize((853, H), Image.LANCZOS))
        return np.concatenate([b, b, b], 1)[:, :W].astype(np.float32)
    al = breit("albedo"); nm = breit("normal"); ro = breit("roughness", "L")
    u = (np.arange(W) + 0.5) / W * 2.4; y = 1 - (np.arange(H) + 0.5)[:, None] / H
    ecke = np.abs((u + 0.3) % 0.6 - 0.3)[None, :]                            # Abstand zur naechsten Pfeilerkante
    w1 = _noise(301, H, W, 26, 13); w2 = _noise(303, H, W, 90, 45); w3 = _noise(305, H, W, 340, 170)
    fleck = np.clip((w1 * 0.7 + w2 * 0.6 + w3 * 0.3 - 0.55) * 1.9, 0, 1)
    kante = np.exp(-(ecke / 0.045) ** 2) * (0.35 + 0.65 * fleck)
    oben = np.clip((y - 0.74) / 0.24, 0, 1) ** 1.3 * (0.45 + 0.75 * fleck)
    lauf = np.clip((_noise(307, H, W, 130, 3) - 0.6) * 3.2, 0, 1) * np.clip((y - 0.45) / 0.5, 0, 1)
    russ = np.clip(0.72 * kante + 0.68 * oben + 0.5 * lauf + 0.22 * fleck * fleck, 0, 0.82)
    al = _misch(al, (17, 13, 11), russ)
    ro = np.clip(ro + 10 * russ, 0, 250)
    if st:
        yy = (y - 0.2) % 1.0 / 0.8
        wolke = _noise(11, H, W, 19, 8); l2 = np.clip((_noise(13, H, W, 170, 4) - 0.55) * 3, 0, 1)
        dreck = np.clip(np.clip(1 - yy / 0.25, 0, 1) * (0.2 + wolke) * 0.25 * st + l2 * np.clip((yy - 0.3) * 2, 0, 1) * 0.16 * st, 0, 0.7)
        al = _misch(al, (58, 50, 38), dreck)
        moos = np.clip((_noise(17, H, W, 48, 20) + 0.5 * _noise(19, H, W, 210, 90) - 0.97) * 3, 0, 1) * np.clip(1 - yy / (0.2 + 0.1 * st), 0, 1)
        al = _misch(al, (62, 70, 34), moos * 0.75)
        if st >= 2:
            bluete = np.clip((_noise(41, H, W, 14, 6) + 0.35 * _noise(43, H, W, 96, 40) - 0.85) * 3, 0, 1) * _noise(47, H, W, 480, 200)
            al = _misch(al, (170, 156, 140), bluete * 0.4)
    _M[key] = _mat(_name("ls_w14_klinkerschaft", zust), al, nm, ro, uv=1.0, qa=74, qn=60)
    return _M[key]


def mortel(zust):
    """Bruchflaechen in den Fehlstellen: Moertel im Fugenton der Originaltextur."""
    key = ("mo", zust)
    if key not in _M:
        n = 256; l = _arr("Concrete034", "Color", n, n).mean(2); l /= l.mean(); korn = _noise(7, n, n, 120, 120)
        al = np.array([118, 90, 74], np.float32) * (1 - 0.08 * ZNR[zust]) * (1 + (l - 1) * 1.3 + (korn - 0.5) * 0.5)[..., None]
        _M[key] = _mat(_name("ls_w14_moertel", zust), al, _normal(korn * 1.6 + l * 2, 0.35), np.full((n, n), 240.0), qa=75, qn=65)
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
    """Gespaltener Bruchstein (Kachel KU): eigenes Vieleck-Fugenbild mit geraden Kanten und schraegen Spaltflaechen, Korn aus CC0
    (Bricks102, Concrete034, Granite002A), Farbverteilung aufs Grau des alten Sockels. Rueckgabe Albedo, Hoehe 0..1, Fuge, Normalen."""
    if "sg" in _M: return _M["sg"]
    n = 1024; rng = np.random.default_rng(5)
    reihen, spalten = 8, 5                                            # Stein ca. 11 x 7,5 cm
    pts = []
    for j in range(reihen):
        x = rng.uniform(0, 1)
        sp = spalten + int(rng.integers(-1, 2))
        for i in range(sp):
            pts.append(((x + (i + rng.uniform(-0.46, 0.46)) / sp) % 1 * n, (j + 0.5 + rng.uniform(-0.48, 0.48)) / reihen * n))
    pts = np.array(pts); K = len(pts); streck = np.array([0.68, 1.0])
    alle = np.concatenate([pts + (a * n, b * n) for a in (-1, 0, 1) for b in (-1, 0, 1)]) * streck
    yy, xx = np.mgrid[0:n, 0:n].astype(float)
    xx = xx + (_noise(201, n, n, 40, 40) - 0.5) * 11 + (_noise(203, n, n, 130, 130) - 0.5) * 4      # leicht unruhige Bruchkanten
    yy = yy + (_noise(205, n, n, 40, 40) - 0.5) * 11 + (_noise(207, n, n, 130, 130) - 0.5) * 4
    q = np.stack([xx * streck[0], yy * streck[1]], -1)
    from scipy.spatial import cKDTree
    d, i = cKDTree(alle).query(q.reshape(-1, 2), k=2)
    p1, p2 = alle[i[:, 0]], alle[i[:, 1]]
    kante = ((d[:, 1] ** 2 - d[:, 0] ** 2) / (2 * np.maximum(np.linalg.norm(p2 - p1, axis=1), 1e-6))).reshape(n, n)
    st = (i[:, 0] % K).reshape(n, n); rel = (q.reshape(-1, 2) - p1).reshape(n, n, 2)
    breit = 2.0 + 6.0 * _noise(209, n, n, 16, 16) ** 2                        # Fugenbreite ungleich (halb)
    fuge = np.clip((breit + 2.0 - kante) / 3.0, 0, 1)
    anstieg = np.clip((kante - breit) / 4.0, 0, 1)
    # Spaltflaechen: je Stein 4 Ebenen, Hoehe = Minimum -> Grate und schraege Bruchflaechen
    flach = np.full((n, n), 1.0, np.float32); nr = np.zeros((n, n), int)
    for f in range(4):
        g = rng.normal(0, 0.0065, (K, 2)); o = rng.uniform(0.80, 1.12, K)
        e = o[st] + (g[st] * rel).sum(-1)
        nr = np.where(e < flach, f, nr); flach = np.minimum(flach, e)
    h = np.clip(flach + (_noise(211, n, n, 60, 60) - 0.5) * 0.05 + (_noise(213, n, n, 220, 220) - 0.5) * 0.025, 0.45, 1.1)
    h = h * (0.6 + 0.4 * anstieg) * (1 - fuge)
    korn = _arr("Concrete034", "Color", n, n, "L"); korn = (korn - korn.mean()) / korn.std()
    gran = _arr("Granite002A", "Color", n, n, "L"); gran = (gran - gran.mean()) / gran.std()
    br = _arr("Bricks102", "Color", n // 2, n // 2); br = np.tile(br, (2, 2, 1)); br = br - ndi.gaussian_filter(br, (24, 24, 0), mode="wrap")
    ton = rng.uniform(0.66, 1.34, K)[st]; warm = rng.uniform(-1, 1, K)[st]; facette = rng.uniform(0.86, 1.16, (K, 4))[st, nr]
    a = (ton * facette * (1 + 0.075 * korn + 0.06 * gran))[..., None] * np.array([100, 94, 86], np.float32) + br * 0.55
    a = a + warm[..., None] * np.array([7, 1, -6], np.float32)
    a = np.clip(a, 0, 255).astype(np.float32)
    alt = _orig(PBR, "altbau_sockel_bruchstein", "albedo", n)
    grau = alt * 0.62 + alt.mean(2, keepdims=True) * 0.38                       # dunkles Grau des Originals (nur Statistik)
    stein = fuge < 0.3
    a = _angleichen(a, grau, stein, np.ones((n, n), bool)) * 0.93
    a = a * (1 - fuge[..., None]) + np.array([17, 15, 13], np.float32) * fuge[..., None]
    a *= (0.6 + 0.4 * anstieg)[..., None]                # Schatten am Steinrand
    hn = ndi.gaussian_filter(h, 1.0, mode="wrap")
    nm = _normal(hn, 36.0) / 127.5 - 1
    nk = _arr("Concrete034", "NormalGL", n, n, "RGB") / 127.5 - 1
    nm[..., :2] += nk[..., :2] * 0.45; nm /= np.linalg.norm(nm, axis=2, keepdims=True)
    _M["sg"] = (a, ndi.gaussian_filter(h, 2.0, mode="wrap"), fuge, nm * 127.5 + 127.5)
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
        moos = np.clip((wolke + boden * 0.3 - 0.08 + 0.09 * st) * 3.2, 0, 1) * np.clip((fuge - 0.35) * 2.0, 0, 1)      # Moos nur in den Fugen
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


def bruchverband():
    """Senkrechte Bruchflaechen: gebrochene Ziegel im Verband, Moertelbaender auf den Lagerfugen des Schafts (1 m Kachel)."""
    if "bv" not in _M:
        n = 1024; y = 1 - (np.arange(n) + 0.5)[:, None] / n; u = (np.arange(n) + 0.5)[None, :] / n
        k = _arr("Concrete034", "Color", n, n, "L"); k = (k - k.mean()) / k.std()
        welle = (_noise(311, n, n, 40, 40) - 0.5) * 0.010
        fuge = np.zeros((n, n), np.float32); ton = np.ones((n, n), np.float32)
        for i, f in enumerate(FUGE[:-1]):
            fuge = np.maximum(fuge, np.clip((0.0085 - np.abs(y + welle - f)) / 0.003, 0, 1))
            lage = (y >= f) & (y < FUGE[i + 1])
            senk = np.clip((0.006 - np.abs((u + welle + 0.1 * (i % 2)) % 0.2 - 0.1)) / 0.002, 0, 1)
            fuge = np.maximum(fuge, senk * lage)
            t = np.random.default_rng(400 + i).uniform(0.72, 1.18, 11)[((u + 0.1 * (i % 2) + 0.1) / 0.2).astype(int) % 5]
            ton = np.where(lage, t, ton)
        grob = _noise(313, n, n, 30, 30)
        a = np.array([108, 50, 36], np.float32) * (ton * (1 + 0.11 * k + (grob - 0.5) * 0.5))[..., None]
        m = np.array([128, 112, 96], np.float32) * (1 + 0.10 * k + (_noise(315, n, n, 90, 90) - 0.5) * 0.35)[..., None]
        a = a * (1 - fuge[..., None]) + m * fuge[..., None]
        _M["bv"] = _mat("ls_w14_bruchverband", a, _normal(grob * 3 + k * 0.5 - fuge * 1.2, 0.9), np.full((n, n), 236.0), qa=76, qn=66, size=(512, 512))
    return _M["bv"]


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


KS = 1 / 2.4                                     # u-Massstab der Schaftkachel


def schaft(R, mat, mz, loecher, oben):
    """Aussenhaut des Schafts (0,6 x 0,6, Ecken 18 mm gerundet) bis zur Hoehe oben, u/v der Textur = Umfang/Hoehe in Metern.
    loecher: an Steinen abgeplatzt (ausgefranster, gerundeter Rand, innen Ziegelrot)."""
    h, r = 0.3, 0.018
    felder = [(u0, u1, y0, y1, BR.fleck((u0 + u1) / 2, (max(y0, 0.2) + y1) / 2, (u1 - u0) * 0.53, (y1 - y0) * 0.60, i * 1.37, 0.30)) for i, (u0, u1, y0, y1) in enumerate(loecher)]
    ys = _fein(0.2, oben, [(f[2] - 0.035, f[3] + 0.035) for f in felder], schritt=0.027)

    def p(u, y):
        q = umriss(u, h, r); return np.array([q[0], y, q[1]])

    for k in range(4):
        hier = [f for f in felder if int(((f[0] + f[1]) / 2) // FACE) % 4 == k]
        a0, a1 = k * FACE + r, (k + 1) * FACE - r
        us = _fein(a0, a1, [(f[0] - 0.04, f[1] + 0.04) for f in hier], schritt=0.027)
        feld = (lambda u, y, hier=hier: min(f[4](u, y) for f in hier)) if hier else None
        aus = (NORM[k][0], 0, NORM[k][1])
        BR.flaeche(R, p, aus, us, ys, lambda u, y: (u, y), feld, mat, lambda u, y: (u * KS, -y), mz, lambda u, y: (u * 2, -y * 2), d0=0.009, d1=0.018, seed=k)
        ecke = [a1 + 2 * r * i / 6 for i in range(7)]                 # Rundung zur naechsten Seite
        for a, b in zip(ecke, ecke[1:]):
            m = umriss((a + b) / 2, h, r, 1) - umriss((a + b) / 2, h, r, 0)
            for y0, y1 in zip(ys, ys[1:]):
                P = [p(a, y0), p(b, y0), p(b, y1), p(a, y1)]; U = [(a * KS, -y0), (b * KS, -y0), (b * KS, -y1), (a * KS, -y1)]
                for t in ((0, 1, 2), (0, 2, 3)):
                    R.tri(mat, *[P[i] for i in t], hint=(m[0], 0, m[1]), uvs=[U[i] for i in t])


def stumpfhoehe(x, z):
    """Grobe Bruchhoehe des zerstoerten Pfeilers: hinten links hoch, nach vorn rechts ausgebrochen."""
    t = (x + z) / 0.6 + 0.3 * BR.rau2(x * 0.9, z * 0.9, 2.2)
    return float(np.clip(0.62 - 0.21 * t, 0.43, 0.80))


def _steine_am_umfang(k):
    """Steingrenzen (Fugenmitten der Textur) der Schicht k ueber den Umfang 0..2,4 m, dazu die Ecken."""
    xs = _reihe_fuer(FUGE[k], FUGE[k + 1])[2]
    st = sorted((a + d, b + d) for d in range(-1, 4) for a, b in xs)
    g = [(b + a2) / 2 for (_, b), (a2, _) in zip(st, st[1:])]
    g = sorted(set([x for x in g if 0 < x < 2.4] + [0.0, 0.6, 1.2, 1.8, 2.4]))
    return [g[0]] + [x for i, x in enumerate(g[1:], 1) if x - g[i - 1] > 0.05]


def _quadrat(u):
    """Punkt (x, z) auf dem scharfkantigen Quadrat 0,6 x 0,6 beim Umfangsmass u."""
    k = int(u // FACE) % 4; d = u % FACE - 0.3
    return (NORM[k][0] * 0.3 + TANG[k][0] * d, NORM[k][1] * 0.3 + TANG[k][1] * d)


def _runde(x, z, h=0.3, r=0.018):
    if abs(x) > h - r and abs(z) > h - r:
        cx, cz = math.copysign(h - r, x), math.copysign(h - r, z); d = math.hypot(x - cx, z - cz)
        if d > r: x, z = cx + (x - cx) * r / d, cz + (z - cz) * r / d
    return x, z


def _randhoehe(u):
    """Bruchhoehe der Aussenschale: ganze bzw. gebrochene Steine im Verband der Textur, immer nur auf Aufliegendem."""
    u = u % 2.4; H = FUGE[3]
    for k in range(3, len(FUGE) - 2):
        g = _steine_am_umfang(k); i = max(0, min(len(g) - 2, int(np.searchsorted(g, u, side="right")) - 1))
        a, b = g[i], g[i + 1]; x, z = _quadrat((a + b) / 2)
        h = stumpfhoehe(x, z); y1 = FUGE[k + 1]
        if h < y1 - 0.035: break
        H = y1
        zufall = np.random.default_rng(int(a * 1000) * 31 + k).random()
        if h < y1 + 0.06 and zufall < 0.6:                          # oberster Stein schraeg durchgebrochen
            f = (u - a) / (b - a); f = f if zufall < 0.3 else 1 - f
            H = y1 - (y1 - FUGE[k]) * min(1.0, max(0.0, f - 0.25) * 1.5)
            break
    return H + 0.004 * BR.rau2(u * 1.7, H, 3.3)


def stumpf(R, MK, MZ, MM, rng):
    """Aussenhaut buendig im Verband (Originaltextur) bis zur Bruchlinie, obenauf die raue Bruchflaeche mit Moertelfugen."""
    n = 40; g = np.linspace(-0.3, 0.3, n + 1); y0 = FUGE[3]
    uu = [k * FACE + FACE * i / n for k in range(4) for i in range(n)]
    Hr = [_randhoehe(u) for u in uu]
    for i in range(len(uu)):
        j = (i + 1) % len(uu); ua, ub = uu[i], uu[i] + FACE / n
        a = _runde(*_quadrat(ua)); b = _runde(*_quadrat(uu[j])); nx, nz = NORM[int(ua // FACE) % 4]
        P = [(a[0], y0, a[1]), (b[0], y0, b[1]), (b[0], Hr[j], b[1]), (a[0], Hr[i], a[1])]
        U = [(ua * KS, -y0), (ub * KS, -y0), (ub * KS, -Hr[j]), (ua * KS, -Hr[i])]
        for t in ((0, 1, 2), (0, 2, 3)):
            R.tri(MK, *[P[q] for q in t], hint=(nx + (a[0] + b[0]) * 0.3, 0, nz + (a[1] + b[1]) * 0.3), uvs=[U[q] for q in t])
    rand = {}
    for i, u in enumerate(uu):
        x, z = _quadrat(u); rand[(int(round((x + 0.3) / 0.6 * n)), int(round((z + 0.3) / 0.6 * n)))] = Hr[i]
    stufen = FUGE[3:]

    def hoehe(i, j):
        """-> (Hoehe, in Moertelfuge)"""
        if (i, j) in rand: return rand[(i, j)], False
        x, z = float(g[i]), float(g[j])
        ab = {(0, j): 0.3 - abs(x) if x < 0 else 9, (n, j): 0.3 - x if x >= 0 else 9, (i, 0): 0.3 + z if z < 0 else 9, (i, n): 0.3 - z if z >= 0 else 9}
        kn, d = min(ab.items(), key=lambda t: t[1])
        reihe = int((z + 0.3) // 0.1); versatz = 0.1 if reihe % 2 else 0.0
        fx = (x + 0.3 + versatz) % 0.2; fz = (z + 0.3) % 0.1
        fuge = fx < 0.011 or fz < 0.011
        if d < 0.085:
            H = rand.get(kn, y0); fuge = d > 0.072
        else:
            cx = x - fx + 0.1; cz = z - fz + 0.05
            h = stumpfhoehe(cx, cz) + 0.05 * BR.rau2(cx * 3.1, cz * 3.1, 8.0)
            H = max([s_ for s_ in stufen if s_ <= min(h, 0.70) + 0.015] or [y0])
        rau = 0.006 * BR.rau2(x * 1.3, z * 1.3, 5.0) + 0.003 * BR.rau2(x * 3, z * 3, 7.0)
        return H + rau - (0.008 if fuge else 0.0), fuge

    V = [[hoehe(i, j) for i in range(n + 1)] for j in range(n + 1)]

    def punkt(i, j):
        x, z = _runde(float(g[i]), float(g[j])); return (x, V[j][i][0], z)

    for j in range(n):
        for i in range(n):
            ecken = ((i, j), (i + 1, j), (i + 1, j + 1), (i, j + 1))
            hs = [V[b][a][0] for a, b in ecken]; steil = max(hs) - min(hs) > 0.028
            fu = sum(V[b][a][1] for a, b in ecken) >= 2
            rest = BR.rau2(float(g[i]) * 1.2, float(g[j]) * 1.2, 11.0) > 0.42
            mat = bruchverband() if steil else MM if (fu or rest) else MZ
            P = [punkt(a, b) for a, b in ecken]
            for t in ((0, 1, 2), (0, 2, 3)):
                Q = [P[q] for q in t]
                e1, e2 = np.subtract(Q[1], Q[0]), np.subtract(Q[2], Q[0]); nn = np.cross(e1, e2)
                if nn[1] < 0: nn = -nn                                  # Hoehenfeld: Normale immer nach oben/aussen
                ax = int(np.argmax(np.abs(nn)))
                uv = [((q[2], q[1]) if ax == 0 else (q[0], q[1]) if ax == 2 else (q[0], q[2])) for q in Q]
                R.tri(mat, *Q, hint=nn, uvs=[(a_, -b_) if steil else (a_ * 2, -b_ * 2) for a_, b_ in uv])
    return lambda x, z: V[int(round((np.clip(z, -0.3, 0.3) + 0.3) / 0.6 * n))][int(round((np.clip(x, -0.3, 0.3) + 0.3) / 0.6 * n))][0]


def _reihe_fuer(y0, y1):
    return min(ZIEGEL.values(), key=lambda r: abs(((r[0] + r[1]) / 2 - (y0 + y1) / 2 + 0.5) % 1.0 - 0.5))


def sockelring(R, mat, grob=False):
    """Bruchsteinsockel: Aussenhaut dem Hoehenbild der CC0-Textur nach modelliert (Steine stehen vor, Fugen bis 18 mm tief)."""
    hoehe = _sockel_grund()[1]; n = hoehe.shape[0]; h, r = 0.34, 0.016
    us = sorted(set(np.round(np.r_[np.linspace(0, 8 * h, 129 if grob else 177), stuetzstellen(0, 8 * h, h, r)], 5)))
    prof = [(-0.004, 0.0)] + [(0.0, float(y)) for y in np.linspace(0.006, 0.186, 9 if grob else 13)] + [(-0.004, 0.196), (-0.012, 0.2), (-0.048, 0.2)]
    bogen = [0.0]
    for p, q in zip(prof, prof[1:]): bogen.append(bogen[-1] + math.dist(p, q))
    V, U = [], []
    for j, (o, y) in enumerate(prof):
        zv, zu = [], []
        for u in us:
            uu, vv = u / KU, -bogen[j] / KU
            t = float(hoehe[int((vv % 1.0) * n) % n, int((uu % 1.0) * n) % n])
            d = (t - 0.6) * 0.019
            oben = y > 0.195 and o < -0.008
            q = umriss(u, h, r, o if oben else o + max(-0.012, min(d, 0.001)))
            dy = (t - 0.6) * 0.008 * (1 if o > -0.045 else 0) if oben else 0.0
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
    KSM = klinker_schaft(k.zust)
    MZ = BR.ziegel()

    # Schaft
    L = []
    if st == 1: L = [steinloch(0, "G", halb=True, start=1)]
    if st == 2: L = [steinloch(0, "K", start=1), steinloch(0, "J", halb=True, start=0), steinloch(1, "H"), steinloch(0, "I", start=1), steinloch(1, "B", halb=True), steinloch(3, "C", halb=True), steinloch(0, "B", halb=True, start=2)]
    if st == 3: L = [steinloch(0, "B", start=0), steinloch(3, "C", halb=True)]
    schaft(R, KSM, MZ, L, 1.0 if st < 3 else FUGE[3])
    if st == 3: oberkante = stumpf(R, KSM, MZ, MM, rng)
    else: R.quad(MM, (-0.29, 0.999, -0.29), (0.29, 0.999, -0.29), (0.29, 0.999, 0.29), (-0.29, 0.999, 0.29), hint=(0, 1, 0))

    # Sockel
    sockelring(R, MS, grob=st >= 2)
    for t, y, hy in ((0, 0.2, 1), (1, 0.001, -1)):
        h = 0.292 if hy > 0 else 0.3
        R.quad(MS, (-h, y, -h), (h, y, -h), (h, y, h), (-h, y, h), hint=(0, hy, 0))

    if st:
        for i in range(6 + 2 * st):                               # Moospolster in der Kehle am Ziegelfuss
            u = rng.uniform(0, 2.4); x, z = umriss(u, 0.3, 0.014, 0.006 + rng.uniform(0, 0.012))
            BR.brocken(R, moos_mat(k.zust), rng, (x, 0.195, z), rng.uniform(0.014, 0.03), 1)

    # Gesims
    q = 0.38
    voll = [(-q, q), (q, q), (q, -q), (-q, -q)]
    if st < 2:
        platte(R, MP, voll, 1.0, 1.08)
    elif st == 2:                                              # Ecke vorn rechts abgeplatzt
        platte(R, MP, [(-q, q), (0.12, q), (0.17, 0.29), (0.25, 0.27), (0.28, 0.19), (q, 0.14), (q, -q), (-q, -q)], 1.0, 1.08, bruchkanten=(1, 2, 3, 4))
    else:                                                      # hinten links liegt noch ein Plattenrest, Bruchstuecke auf dem Stumpf
        ha = oberkante(-0.25, -0.25); hm = oberkante(0.0, 0.0)
        kip = math.atan2(max(0.05, ha - hm), 0.34)                         # liegt vom hinteren Eck schraeg in den Ausbruch
        mk = R.mark(); platte(R, MP, [(-0.19, 0.1), (-0.07, 0.07), (0.0, -0.01), (0.1, 0.0), (0.09, -0.12), (0.17, -0.18), (-0.19, -0.18)], -0.04, 0.035, bruchkanten=(0, 1, 2, 3, 4))
        R.xform(mk, dreh_x(kip * 0.72) @ dreh_z(-kip * 0.72), (-0.13, (ha + hm) / 2 - 0.005, -0.13))
        for poly, x, z, rx, rz, ry in (([(-0.13, -0.09), (0.1, -0.1), (0.13, 0.02), (0.01, 0.09), (-0.11, 0.06)], 0.1, 0.13, 0.42, -0.25, 0.3),
                                       ([(-0.08, -0.06), (0.07, -0.07), (0.02, 0.08)], -0.17, 0.16, -0.1, 0.5, 1.4)):
            mk = R.mark(); platte(R, MP, poly, -0.03, 0.03, bruchkanten=(1, 2, 3))
            R.xform(mk, dreh_y(ry) @ dreh_x(rx) @ dreh_z(rz), (x, oberkante(x, z) + 0.035, z))

    # Stahlleiste (Tropfkante hinten, wie alt) und vier Mutternkoepfe
    if st < 3:
        mk = R.mark(); R.box(MA, -0.38, 0.38 if st < 2 else 0.19, 0.98, 1.012, -0.38, -0.34, ch=0.003, col=False)
        if st == 2: R.box(MA, 0.19, 0.38, 0.952, 0.984, -0.38, -0.342, ch=0.003, col=False)
    else:
        mk = R.mark(); R.box(MA, -0.27, 0.27, -0.006, 0.006, -0.018, 0.018, ch=0.003, col=False)
        ya, yb = oberkante(0.18, -0.22), oberkante(-0.2, 0.24)
        R.xform(mk, dreh_y(0.86) @ dreh_z(math.atan2(ya - yb, 0.55)), (0.0, (ya + yb) / 2 + 0.03, 0.0))
    for i, (x, z) in enumerate(((-0.30, -0.30), (0.30, -0.30), (-0.30, 0.30), (0.30, 0.30))):
        if (st == 2 and i == 3) or st == 3: continue
        R.tube(MA, (x, 1.079, z), (x, 1.084, z), 0.02, segs=10, col=False)
        R.tube(MA, (x, 1.084, z), (x, 1.096, z), 0.015, segs=6, col=False)

    # Schutt und lose Steine: alles auf dem Stumpf bzw. dem Sockelabsatz
    if st >= 2:
        for i in range(5 * st):
            u = rng.uniform(0, 2.4); x, z = umriss(u, 0.3, 0.02, rng.uniform(0.008, 0.032))
            BR.brocken(R, (MZ, bruch(), MM)[i % 3], rng, (x, 0.19, z), rng.uniform(0.014, 0.032), 1)
    if st == 3:
        for reihe, i, x, z, ry, rx in (("A", 2, 0.11, -0.05, 0.5, 0.28), ("H", 0, -0.06, 0.18, -0.35, -0.2), ("E", 1, 0.17, 0.17, 1.2, 0.12)):
            y0, y1, xs = ZIEGEL[reihe]; x0, x1 = xs[i % len(xs)]; x1 = x0 + (x1 - x0) * 0.72
            y = max(oberkante(x + dx, z + dz) for dx in (-0.04, 0, 0.04) for dz in (-0.03, 0, 0.03))
            BR.quader(R, (x0, y0, 0.0), (x1, y1, 0.095), lambda m, n: MK if n[2] > 0.5 else MZ,
                      lambda p, n: (p[0], -p[1]) if n[2] > 0.5 else ((p[0] + p[2]) * 2, -(p[1] + p[2] * abs(n[1])) * 2),
                      amp=0.01, rund=0.009, zelle=0.04, seed=i * 0.7, dreh=(dreh_y(ry) @ dreh_x(rx), (x, y + 0.022, z)))
        for i in range(12):
            x, z = rng.uniform(-0.26, 0.26, 2)
            BR.brocken(R, (MZ, MM, MZ)[i % 3], rng, (x, oberkante(x, z) - 0.006, z), rng.uniform(0.02, 0.05), 1)

    in_breite(R, ({}, 0), -0.38, 0.38, achsen=(0, 2))
    glaetten(R, [KSM, MK, MP], 30.0)
    glaetten(R, [MS], 14.0)
    glaetten(R, [bruch(), MM], 45.0)
    R.cols.clear()
    R.cols.append(("box", (-0.34, 0.34, 0.0, 0.2, -0.34, 0.34)))
    R.cols.append(("box", (-0.3, 0.3, 0.2, 1.0 if st < 3 else 0.6, -0.3, 0.3)))
    if st < 3: R.cols.append(("box", (-0.38, 0.38, 1.0, 1.08, -0.38, 0.38)))
    return Teil(R, extras=dict(textur_quelle="cc0:brick_wall_001, cc0:white_stucco_02 (Originaltexturen); eigen:welle14 (Stahl); "
                                         "eigen:Fugenbild Sockel mit cc0:Bricks102+Concrete034+Granite002A (Farbe fab-angeglichen); cc0:Moss001, cc0:Concrete034+Granite002A (Bruch)"))


# ====================================================================== Blende
TW, TH = 1024, 384
# Querschnitt (s = nach aussen ab Blechrueckseite, y): gekantetes Blech mit oberer und unterer Abkantung
PROFIL = runden([(-0.02, 0.600), (0.022, 0.600), (0.022, 0.636), (0.012, 0.646), (0.012, 0.946), (0.022, 0.956), (0.022, 0.990), (-0.010, 0.990),
                 (-0.010, 0.976), (0.0, 0.962), (0.0, 0.630), (-0.02, 0.612)], 0.008, 5)
BOGEN = [0.0]
for _i in range(len(PROFIL)): BOGEN.append(BOGEN[-1] + math.dist(PROFIL[_i], PROFIL[(_i + 1) % len(PROFIL)]))


def blech(zust, falz=False):
    """Alter Look: dunkles Blau-Anthrazit, nur so weit aufgehellt, dass Lackstruktur, Staub und Laeufer lesbar sind. Heil = gebraucht
    mit kaum Rost; Abplatzer und Rostfahnen nehmen ab verwittert zu. u = Laenge / 2 m (kachelbar), v = Bogenlaenge. Alles deckend."""
    key = ("bl", zust, falz)
    if key in _M: return _M[key]
    st = ZNR[zust]; L = BOGEN[-1]
    a = np.array([40, 47, 62], np.float32) * (1 + (_noise(93, TH, TW, 11, 5) - 0.5) * 0.24 + (_noise(94, TH, TW, 46, 16) - 0.5) * 0.12
                                               + (_noise(95, TH, TW, 150, 3) - 0.5) * 0.10 + (_noise(96, TH, TW, 420, 170) - 0.5) * 0.09)[..., None]
    v = (np.arange(TH) + 0.5) / TH * L
    ecken = np.array(PROFIL + [PROFIL[0]])
    y_v = np.interp(v, BOGEN, ecken[:, 1])[:, None]
    fein = _noise(97, TH, TW, 260, 100); grob = _noise(98, TH, TW, 36, 14)
    # Staub: flaechig leicht, oben auf der Abkantung und als Spritzrand unten; Laeufer (helle Staubbahnen und dunkle Wasserspuren)
    lang = 0.05 + 0.34 * _noise(99, 1, TW, 90, 1) ** 2
    ab = np.clip(1 - (0.99 - y_v) / lang, 0, 1) ** 0.55 * (0.55 + 0.9 * _noise(102, TH, TW, 300, 24))
    hell = np.clip((_noise(100, 1, TW, 120, 1) + 0.35 * _noise(101, 1, TW, 330, 1) - 0.68) * 3.2, 0, 1) * ab
    dunkel = np.clip((_noise(108, 1, TW, 80, 1) + 0.35 * _noise(109, 1, TW, 260, 1) - 0.74) * 3.2, 0, 1) * ab
    a = _misch(a, (104, 102, 96), np.clip(hell * (0.34 + 0.06 * st), 0, 0.55))
    a = _misch(a, (26, 26, 26), np.clip(dunkel * (0.45 + 0.08 * st), 0, 0.7))
    staub = np.clip((_noise(106, TH, TW, 20, 8) - 0.42) * 2, 0, 1) * (0.11 + 0.035 * st)
    oben = np.clip((y_v - 0.962) / 0.022, 0, 1) * (0.35 + grob)
    unten = np.clip(1 - (y_v - 0.600) / 0.075, 0, 1) * (0.25 + 1.3 * grob) * (0.5 + fein)
    a = _misch(a, (100, 93, 78), np.clip(staub * 0.8 + oben * 0.25 + unten * (0.28 + 0.04 * st), 0, 0.55))
    # Abplatzer und Rost: heil nur vereinzelt an der Unterkante, ab verwittert zunehmend (v waechst mit y, nach unten = kleinere Zeile)
    feld = _noise(103, TH, TW, 56, 24) + 0.55 * _noise(104, TH, TW, 170, 70) + 0.25 * np.clip(1 - (y_v - 0.6) / 0.05, 0, 1)
    schwelle = (1.50, 1.22, 1.14, 1.08)[st]
    saum = np.clip((feld - schwelle + 0.035) * 14, 0, 1); kern = np.clip((feld - schwelle) * 14, 0, 1)
    fahne = np.zeros((TH, TW), np.float32)
    for n_ in range(2, 62, 3): fahne = np.maximum(fahne, np.roll(kern, -n_, 0) * (1 - n_ / 62))
    fahne *= 0.45 + 1.1 * _noise(105, TH, TW, 340, 9)
    a = _misch(a, (92, 62, 44), np.clip(fahne * (0.15, 0.4, 0.6, 0.75)[st], 0, 0.8))
    a = _misch(a, (112, 116, 120), saum * 0.8)
    a = _misch(a, (90, 56, 38), kern)
    a = _misch(a, (52, 32, 22), kern * np.clip((fein - 0.55) * 4, 0, 1))
    a *= 1 - 0.035 * st
    if st:                                                       # verwittert klar anders: ausgeblichener, kreidiger Lack in grossen Feldern, Rostsaum unten
        kreide = np.clip((_noise(110, TH, TW, 7, 3) * 0.7 + _noise(111, TH, TW, 30, 11) * 0.3 - 0.40) * 3.2, 0, 1)
        a = _misch(a, (112, 122, 138), kreide * 0.62)
        zahn = _noise(112, TH, TW, 44, 9) * 0.7 + _noise(113, TH, TW, 190, 60) * 0.3
        saumrost = np.clip((0.655 + 0.11 * (zahn - 0.5) - y_v) / 0.02, 0, 1) * np.clip((zahn - 0.36) * 5, 0, 1)
        a = _misch(a, (116, 66, 36), saumrost * 0.9)
    ro = 134 + 60 * np.clip(hell + unten, 0, 1) + 90 * kern + 70 * staub + 8 * st
    me = 30 * np.ones((TH, TW), np.float32) + 40 * kern
    hoehe = fein * 0.35 + _noise(107, TH, TW, 460, 190) * 0.3 + saum * 0.9 - kern * 1.3
    nm = _normal(hoehe, 0.8)
    if st: ro = ro + 45 * kreide + 60 * saumrost; me = me * (1 - saumrost)
    if falz: a = a * 1.35; ro = ro - 6
    _M[key] = _mat(_name("ls_stahl_falz_lack" if falz else "ls_stahl_lack", zust), a, nm, np.clip(ro, 0, 250) * np.ones((TH, TW)), me, qa=82, qn=68)
    return _M[key]


def verz(zust):
    key = ("vz", zust)
    if key not in _M:
        st = ZNR[zust]; n = 256; a = _arr("Metal063", "Color", n, n); a = a / a.mean() * np.array([120, 123, 130], np.float32)
        rost = np.clip((_noise(105, n, n, 9, 9) + 0.45 * _noise(109, n, n, 37, 37) + 0.2 * _noise(111, n, n, 110, 110) - (1.22 - 0.1 * st)) * 2.5, 0, 1)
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
    """Unregelmaessiger Rosthof um eine Schraube (hauchduenn auf der Sichtflaeche) mit spitz zulaufender Rostfahne darunter."""
    pts = [(x + math.cos(w) * r_, y + math.sin(w) * r_, z + 0.0005)
           for w, r_ in ((2 * math.pi * k / 16, rng.uniform(0.014, 0.019) if lauf > 0 else rng.uniform(0.0128, 0.0145)) for k in range(16))]
    R.poly(mat, pts, hint=(0, 0, 1))
    if lauf <= 0: return                                            # heil: nur der schmale Hof
    for dx, br, l in ((0.001, 0.008, 0.07 + 0.11 * lauf), (-0.009, 0.0035, 0.035 + 0.07 * lauf)):
        l *= rng.uniform(0.7, 1.15); versatz = rng.uniform(-0.004, 0.004)
        R.poly(mat, [(x + dx - br, y - 0.01, z + 0.0004), (x + dx + br, y - 0.01, z + 0.0004), (x + dx + br * 0.45 + versatz, y - l * 0.6, z + 0.0004),
                     (x + dx + versatz, max(0.615, y - l), z + 0.0004), (x + dx - br * 0.45 + versatz, y - l * 0.55, z + 0.0004)], hint=(0, 0, 1))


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
                u = u + 0.020 * BR.zack(riss[k], y + 0.6 * s, 0.045) + 0.008 * BR.zack(riss[k] + 7, y + s, 0.014)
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


def _falten(R, mk, punkt_xy, schraeg, winkel, richtung):
    """Starrer Knick ab Marke: alles jenseits der Linie x = x0 + schraeg*(y - y0) (Seite 'richtung') dreht um diese Linie;
    winkel > 0 = nach hinten (-z). Dreiecke werden an der Linie geschnitten: gerade, scharfe Kante, keine Dehnung."""
    if not winkel: return
    x0, y0 = punkt_xy; o = np.array([x0, y0, ZF + 0.022])
    a = np.array([schraeg, 1.0, 0.0]); a /= np.linalg.norm(a); quer = np.array([1.0, -schraeg, 0.0]) * richtung
    w = math.radians(abs(winkel)) * (1 if np.cross(a, quer)[2] < 0 else -1) * (1 if winkel > 0 else -1)
    rot = lambda v: v * math.cos(w) + np.cross(a, v) * math.sin(w) + a * float(a @ v) * (1 - math.cos(w))
    for m, d in R.prims.items():
        ab = mk[0].get(m, 0)
        if ab >= len(d["P"]): continue
        P = np.array(d["P"], float); N = np.array(d["N"], float); T = np.array(d["T"], float)
        alt, neu = [], []
        for t in np.array(d["I"]).reshape(-1, 3):
            (neu if t[0] >= ab else alt).append(t)
        ecken = []                                                    # (P, N, T, gedreht)
        for t in neu:
            V = [np.r_[P[i], N[i], T[i]] for i in t]
            f = [(v[0] - (x0 + schraeg * (v[1] - y0))) * richtung for v in V]
            for seite in (1, -1):
                poly = []
                for k in range(3):
                    u, v, fu, fv = V[k], V[(k + 1) % 3], f[k] * seite, f[(k + 1) % 3] * seite
                    if fu >= 0: poly.append(u)
                    if fu * fv < 0: poly.append(u + (v - u) * (fu / (fu - fv)))
                for k in range(1, len(poly) - 1):
                    tri = (poly[0], poly[k], poly[k + 1])
                    if np.linalg.norm(np.cross(tri[1][:3] - tri[0][:3], tri[2][:3] - tri[0][:3])) < 1e-10: continue
                    for q in tri:
                        if seite > 0: ecken.append((o + rot(q[:3] - o), rot(q[3:6]), q[6:8]))
                        else: ecken.append((q[:3], q[3:6], q[6:8]))
        bid = d["C"][ab]; stein = d["S"][ab]
        d["P"] = d["P"][:ab] + [tuple(map(float, e[0])) for e in ecken]; d["N"] = d["N"][:ab] + [tuple(map(float, e[1])) for e in ecken]
        d["T"] = d["T"][:ab] + [tuple(map(float, e[2])) for e in ecken]
        d["C"] = d["C"][:ab] + [bid] * len(ecken); d["S"] = d["S"][:ab] + [stein] * len(ecken)
        d["I"] = [int(i) for t in alt for i in t] + list(range(ab, ab + len(ecken)))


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
    MR = C.flach((88, 58, 40) if st else (52, 46, 44), "ls_rosthof", 0.95, 0.0); rng = np.random.default_rng(77 + st)
    ecke = None if k.variante == "gerade" else k.variante.split("_")[1]
    if ecke == "rechts": pfad = [(x0, ZF), (x1 - 0.022, ZF), (x1 - 0.022, 0.02)]; start = 0.0
    elif ecke == "links": pfad = [(x0 + 0.022, 0.02), (x0 + 0.022, ZF), (x1, ZF)]; start = ZF - 0.02       # u, bei dem die Front beginnt
    else: pfad = [(x0, ZF), (x1, ZF)]; start = 0.0
    lang = sum(math.dist(a, b) for a, b in zip(pfad, pfad[1:]))

    stellen = np.linspace(x0 + 0.12, x1 - 0.12, max(2, int(round(w * 2.0))))

    def halter(xs=None):
        for x in (stellen if xs is None else xs):
            R.box(MZ, x - 0.025, x + 0.025, 0.74, 0.975, ZF - 0.03, ZF - 0.002, ch=0.003, col=False)

    def traeger():
        """Tragschiene hinter dem Blech ueber die ganze Breite (laeuft im Nachbarblock weiter); an ihr haengen die Halter."""
        R.box(MZ, x0, x1 if ecke != "rechts" else x1 - 0.04, 0.925, 0.975, ZF - 0.06, ZF - 0.024, ch=0.004, col=False)
        if ecke:
            a, b = (x1 - 0.082, x1 - 0.046) if ecke == "rechts" else (x0 + 0.046, x0 + 0.082)
            R.box(MZ, a, b, 0.925, 0.975, 0.0, ZF - 0.024, ch=0.004, col=False)

    def arme():
        """Kragarme von der Wand (z = 0) zur Schiene: Wandplatte, Gurt, Schraegstrebe."""
        xs = [x0 + 0.075, x1 - 0.075] + ([0.0] if w == 3 else [])
        for x in xs:
            if ecke == "rechts" and x > x1 - 0.2: x = x1 - 0.064
            if ecke == "links" and x < x0 + 0.2: x = x0 + 0.064
            R.box(MZ, x - 0.035, x + 0.035, 0.63, 0.995, 0.0, 0.014, ch=0.003, col=False)
            R.box(MZ, x - 0.018, x + 0.018, 0.928, 0.968, 0.012, ZF - 0.05, ch=0.003, col=False)
            R.tube(MZ, (x, 0.66, 0.012), (x, 0.935, ZF - 0.3), 0.014, segs=8, col=False)
            for y in (0.66, 0.90): R.tube(MD, (x + 0.022, y, 0.012), (x + 0.022, y, 0.024), 0.009, segs=8, col=False)

    def zier(xa, xb):
        """Deckfalz je Meter und Schrauben auf der Frontflaeche zwischen xa und xb."""
        z = ZF + 0.012                                              # vertiefte Sichtflaeche zwischen den Kantfalzen
        for m in range(1, w):                                       # Stosse nur zwischen zwei Metern, sonst glatt wie alt
            x = x0 + m - 0.012
            if xa - 1e-6 <= x and x + 0.024 <= xb: falzleiste(R, MF, x, z)
        for i, x in enumerate(np.linspace(x0 + 0.12, x1 - 0.12, max(2, int(round(w * 2.0))))):
            if xa <= x <= xb and not (st >= 2 and i == 1):
                rostfleck(R, MR, x, 0.80, z, rng, min(0.7 * st, 1.4)); schraube(R, MZ, MD, (x, 0.80, z), (0, 0, 1))

    def seite(fehlt=False):
        sg = 1 if ecke == "rechts" else -1; x = (x1 if sg > 0 else x0)
        for i, (z, y) in enumerate(((0.12, 0.80), (0.45, 0.80), (0.79, 0.80))):
            if not (fehlt and i == 1): schraube(R, MZ, MD, (x, y, z), (sg, 0, 0))

    traeger()
    if st < 2:
        halter()
        blech_zug(R, MB, pfad)
        zier(x0, x1)
        if ecke: seite()
        cols = [("box", (x0, x1, 0.6, 0.99, ZF - 0.02, ZF + 0.022))]
    elif st == 2:
        # Endstueck (rechts bzw. bei rechter Ecke links) an der Oberkante nach aussen aufgebogen
        links_gebogen = ecke == "rechts"
        sl = 0.8 if w >= 2 else 0.45
        a, b = (x0, x0 + sl) if links_gebogen else (x1 - sl, x1)
        halter([x for x in stellen if not a - 0.04 < x < b + 0.04])       # unter dem weggebogenen Stueck ist der Halter mit abgerissen
        grenze = (start + a - x0, start + b - x0)
        def delle(u, s, y):
            beule = 0.0
            for uc_, yc, ra, tiefe in ((lang * 0.38, 0.74, 0.17, 0.028), (lang * 0.38 + 0.1, 0.86, 0.09, 0.012), (lang * 0.7, 0.66, 0.07, 0.011)):
                d = math.hypot((u - uc_) / ra, (y - yc) / (ra * 0.9))
                if d < 1: beule += tiefe * (1 - d * d) ** 2
            return (s - beule, y)
        for ua, ub in ((0.0, grenze[0]), (grenze[1], lang)):
            if ub - ua > 0.01: blech_zug(R, MB, pfad, ua, ub, verform=delle, schritt=0.03, fein=0.038,
                                         riss=(3 if ua > 0.01 else 0, 5 if ub < lang - 0.01 else 0))
        zier(x0 + (sl if links_gebogen else 0), x1 - (0 if links_gebogen else sl))
        mk = R.mark(); blech_zug(R, MB, pfad, grenze[0], grenze[1] - 0.004, schritt=0.03, fein=0.035,
                                 verform=lambda u, s, y: (s + 0.003 * BR.rau2(u * 0.5, y * 0.5, 9.0), y),
                                 riss=(7 if grenze[0] > 0.01 else 0, 9 if grenze[1] < lang - 0.01 else 0)); zier(a, b - 0.004)
        piv = np.array([(a + b) / 2, 0.99, ZF])
        kipp = dreh_x(0.19 if ecke else 0.34) @ dreh_z(0.07 if links_gebogen else -0.07)      # nach hinten: bleibt in der Zelle
        R.xform(mk, kipp, piv - kipp @ piv); in_breite(R, mk, x0, x1)
        if ecke: seite(fehlt=True)
        for d in R.prims.values(): d["P"] = [(x, min(y, 0.999), min(z, ZF + 0.022)) for x, y, z in d["P"]]
        cols = [("box", (x0, x1, 0.6, 0.99, ZF - 0.02, ZF + 0.022))]
    else:
        # nichts liegt unten: verbogene, eingerissene Stuecke haengen an den Haltern, dazwischen fehlt das Blech
        front = (start, start + w - (0.022 if ecke else 0.0))
        if ecke == "rechts":
            blech_zug(R, MB, pfad, front[1], lang, riss=(11, 0), fein=0.03, schritt=0.03); seite(fehlt=True)
        if ecke == "links":
            blech_zug(R, MB, pfad, 0.0, front[0], riss=(0, 13), fein=0.03, schritt=0.03); seite(fehlt=True)
        L = front[1] - front[0]
        # (Anfang, Ende als Anteil, gehalten links?, Neigung Grad, Knick: Abstand vom gehaltenen Ende, Winkel)
        stuecke = {1: [(0.0, 0.58, True, 15, 0.24, 46), (0.73, 1.0, False, 26, 0.09, 38)],
                   2: [(0.0, 0.36, True, 19, 0.36, 48), (0.66, 1.0, False, 11, 0.30, -0)],
                   3: [(0.0, 0.27, True, 17, 0.40, 50), (0.43, 0.55, True, 31, 0.16, 35), (0.71, 1.0, False, 12, 0.42, 42)]}[w]
        halter(); arme()
        for nr, (fa, fb, links, neig, kn, wk) in enumerate(stuecke):
            ua, ub = front[0] + fa * L, front[0] + fb * L
            xa, xb = x0 + ua - start, x0 + ub - start
            mk = R.mark()
            blech_zug(R, MB, pfad, ua, ub, schritt=0.022, fein=0.035,
                      verform=lambda u, s, y: (s - 0.022 * max(0.0, 1 - abs(u - (ua + ub) / 2 - (y - 0.8) * 0.4) / 0.07), y),     # scharfe Beule
                      riss=(15 + nr if ua > front[0] + 0.01 or ecke == "links" else 0, 25 + nr if ub < front[1] - 0.01 or ecke == "rechts" else 0))
            zier(xa, xb)
            r = 1 if links else -1; halt = xa if links else xb
            frei = xb if links else xa
            if wk:                                                   # Knick: schraege Linie, das freie Ende ist nach hinten gebogen
                kx = halt + r * min(kn, (xb - xa) * 0.62)
                _falten(R, mk, (kx, 0.80), r * 0.45, wk, r)
            _falten(R, mk, (frei - r * 0.07, 0.66), -r * 1.1, -0.0 if nr else -28, r)                        # umgebogene Ecke
            px = min(max(halt + r * min(0.11, kn * 0.6 if wk else 0.11), x0 + 0.04), x1 - 0.04)
            piv = np.array([px, 0.955, ZF])
            kipp = dreh_z(math.radians(-neig * r)) @ dreh_x(-0.05)
            R.xform(mk, kipp, piv - kipp @ piv)
            in_breite(R, mk, x0, x1)
            halter([px])                                             # das Stueck haengt sichtbar mit einer Schraube am Halter
            schraube(R, MZ, MD, (px, 0.955, ZF + 0.022), (0, 0, 1))
        for m_, d in R.prims.items():
            d["P"] = [(x, min(y, 0.999), min(z, ZF + 0.022)) for x, y, z in d["P"]]
        cols = [("box", (x0, x1, 0.6, 0.99, ZF - 0.02, ZF + 0.022))]
    if ecke:
        a, b = (x1 - 0.022, x1) if ecke == "rechts" else (x0, x0 + 0.022)
        cols.append(("box", (a, b, 0.6, 0.99, 0.02, ZF)))
    glaetten(R, [MB, MF], 24.0 if st == 3 else 50.0)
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
