"""Alter Look, neu auf AAA (Master v19 Kap. 04d): ls_block_eckpfeiler_ziegel_1x1 und ls_block_vordach_stahl_blende_*
(1x1, 2x1, 3x1, Ecke links/rechts), je 4 Zustaende, gleiche IDs und Masse. Alt: welle14 (Pfeiler), p1_vordach_stuetzen.py (Blende).
Pfeiler: echte Einzelziegel mit Fuge, Eckverband (Laeufer/Binder je Lage versetzt), 10 Schichten a 8 cm, Bruchsteinsockel, Gesims.
Blende: gekantetes Blech mit Deckfalz, Schrauben, Kratzern und Rost an den Kanten.
Texturen: ambientCG CC0 (Bricks059, Bricks102, Plaster001, Concrete034, Metal063). Keine Fab-/Megascans-Daten.
Aufruf: python p43_pfeiler_blende.py <ausgabe>"""
import io, os, sys, math
import numpy as np
from PIL import Image
from scipy import ndimage as ndi
os.environ["LS_COLNAME"] = "-colonly"
from familie import Familie, Teil
from glbbau import Mat
import cc0mat as C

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


# ---------------------------------------------------------------------- Ziegel: 2,4 m Umfang x 0,8 m
KW, KH = 1536, 512
LAGE = 0.08


def fugen(j):
    """Stossfugen (Umfangsmass u) der Schicht j: je Seite zwei, Schichten im Wechsel 0,12 versetzt. Der Stein ueber die Ecke ist einer."""
    a, b = ((0.12, 0.36) if j % 2 == 0 else (0.24, 0.48))
    return [round(k * 0.6 + d, 3) for k in range(4) for d in (a, b)]


def _stein_quellen():
    al = np.asarray(_scan("Bricks059", "Color"), np.float32)
    sat = (al.max(2) - al.min(2)) / np.maximum(al.max(2), 1)
    lab, _ = ndi.label(ndi.binary_opening(sat > 0.30, iterations=3))
    out = []
    for i, sl in enumerate(ndi.find_objects(lab), 1):
        y0, y1, x0, x1 = sl[0].start, sl[0].stop, sl[1].start, sl[1].stop
        if y0 < 3 or x0 < 3 or y1 > al.shape[0] - 3 or x1 > al.shape[1] - 3: continue
        if (x1 - x0) < 2.6 * (y1 - y0) or (x1 - x0) < 100 or (y1 - y0) < 30 or (lab[sl] == i).mean() < 0.85: continue
        out.append((x0 + 5, y0 + 5, x1 - 5, y1 - 5))
    assert len(out) >= 8, "zu wenige Einzelsteine: %d" % len(out)
    return out


def klinker(zust):
    key = ("kl", zust)
    if key in _M: return _M[key]
    st = ZNR[zust]; rng = np.random.default_rng(431)
    quellen = _stein_quellen()
    src = {k: _scan("Bricks059", k, m) for k, m in (("Color", "RGB"), ("NormalGL", "RGB"), ("Roughness", "L"))}
    mortel = _arr("Concrete034", "Color", KW, KH).mean(2); mortel = (mortel / mortel.mean())
    korn = _noise(5, KH, KW, 700, 240)
    al = np.array([80, 56, 44], np.float32) * (1 + (mortel - 1) * 1.2 + (korn - 0.5) * 0.45)[..., None]
    nm = _normal(korn * 0.8 + mortel * 2.0, 0.55); ro = np.full((KH, KW), 238.0)
    toene = [(118, 56, 42), (100, 44, 36), (128, 66, 46), (84, 36, 32), (112, 60, 50), (52, 32, 32), (96, 50, 40), (62, 30, 28), (158, 92, 72), (146, 76, 54)]
    px = KW / 2.4
    for j in range(10):
        f = fugen(j); y0 = KH - int(round((j + 1) * LAGE / 0.8 * KH)) + 3; y1 = KH - int(round(j * LAGE / 0.8 * KH)) - 3
        for i, a in enumerate(f):
            b = f[(i + 1) % len(f)] + (2.4 if i == len(f) - 1 else 0)
            x0 = int(round(a * px)) + 3; x1 = int(round(b * px)) - 3; w, h = x1 - x0, y1 - y0
            box = quellen[int(rng.integers(len(quellen)))]; flip = rng.random() < 0.5
            def cut(k):
                im = src[k].crop(box).resize((w, h), Image.LANCZOS)
                return np.asarray(im.transpose(Image.FLIP_LEFT_RIGHT) if flip else im, np.float32)
            c = cut("Color"); lum = c.mean(2); lum = lum / max(float(lum.mean()), 1)
            ton = np.array(toene[int(rng.integers(len(toene)))], np.float32) * rng.uniform(0.86, 1.08)
            c = ton * (1 + (lum - 1) * 1.15)[..., None] + (c - c.mean(2, keepdims=True)) * 0.15
            s1 = int(rng.integers(1, 10**6))
            sprung = _noise(s1, h, w, 5, 2); klein = _noise(s1 + 1, h, w, 24, 8); brandf = _noise(s1 + 2, h, w, 4, 2) + 0.5 * klein
            c = c * (1 + (sprung - 0.5) * 0.55 + (klein - 0.5) * 0.45)[..., None]                              # Farbsprung im Stein
            c = _misch(c, (176, 92, 52), np.clip((_noise(s1 + 3, h, w, 7, 3) - 0.62) * 4, 0, 1) * 0.55)          # helle Anrisse
            c = _misch(c, (30, 20, 22), np.clip((brandf - 0.88) * 4, 0, 1) * 0.85)                              # verbrannt
            c = _misch(c, (24, 16, 16), (_noise(s1 + 4, h, w, 60, 18) > 0.78) * 0.6)                            # Poren
            n = cut("NormalGL"); n[..., :2] += 128 - ndi.gaussian_filter(n[..., :2], (9, 9, 0)); r = np.clip(cut("Roughness") + 25, 175, 245)
            if flip: n[..., 0] = 255 - n[..., 0]
            xs = np.arange(x0, x1) % KW
            n[..., :2] = np.clip(n[..., :2] + (_normal(klein * 3 + _noise(s1 + 5, h, w, 50, 16) * 2, 0.8)[..., :2] - 127.5), 0, 255)
            al[y0:y1, xs] = c; nm[y0:y1, xs] = n; ro[y0:y1, xs] = r
    al *= np.array([0.95, 0.88, 0.84], np.float32)                                     # Mittelwert am alten Klinker (83,43,31)
    brand = np.clip((_noise(31, KH, KW, 70, 40) + 0.6 * _noise(37, KH, KW, 220, 120) - 0.92) * 3, 0, 1)      # Brandflecken wie im alten Klinker
    al = _misch(al, (38, 24, 24), brand * 0.6 * (al[..., 0] > al[..., 1] * 1.3))
    al *= (1 + (korn - 0.5) * 0.3)[..., None]
    y = 1 - (np.arange(KH) + 0.5)[:, None] / KH                       # 0 = Sockeloberkante, 1 = Gesims
    wolke = _noise(11, KH, KW, 18, 6); lauf = np.clip((_noise(13, KH, KW, 160, 3) - 0.55) * 3, 0, 1)
    dreck = np.clip(np.clip(1 - y / 0.22, 0, 1) * (0.25 + wolke) * (0.35 + 0.25 * st) + lauf * np.clip((y - 0.3) * 2, 0, 1) * (0.14 + 0.28 * st), 0, 0.85)
    al = _misch(al, (58, 52, 40), dreck)
    if st:
        moos = np.clip((_noise(17, KH, KW, 46, 16) + 0.5 * _noise(19, KH, KW, 200, 70) - 0.95) * 3, 0, 1) * np.clip(1 - y / (0.2 + 0.12 * st), 0, 1)
        al = _misch(al, (66, 78, 36), moos * 0.8)
        salz = np.clip((_noise(23, KH, KW, 30, 10) - 0.68) * 3.5, 0, 1) * _noise(29, KH, KW, 300, 100)
        al = _misch(al, (176, 166, 150), salz * 0.2 * st)
        bluete = np.clip((_noise(41, KH, KW, 14, 5) + 0.35 * _noise(43, KH, KW, 90, 30) - 0.72) * 3, 0, 1) * (0.5 + 0.5 * _noise(47, KH, KW, 400, 130))
        al = _misch(al, (196, 188, 174), np.clip(bluete * (0.55 if st == 1 else 0.45), 0, 0.6))               # Salzausbluehungen
        spur = np.clip((_noise(53, KH, KW, 110, 2) - 0.6) * 3.5, 0, 1) * np.clip(y * 1.6 - 0.2, 0, 1)
        al = _misch(al, (42, 40, 32), spur * 0.65)                                                            # Laufspuren unter dem Gesims
        al = al * (1 - 0.08 * st) + al.mean(2, keepdims=True) * 0.04 * st
        ro = np.clip(ro + 12 * dreck, 0, 250)
    _M[key] = _mat(_name("ls_w14_klinker", zust), al, nm, ro, uv=1.0, qa=68, qn=52, size=(1152, 384))
    return _M[key]


def mortel(zust):
    key = ("mo", zust)
    if key not in _M:
        n = 256; l = _arr("Concrete034", "Color", n, n).mean(2); l /= l.mean(); korn = _noise(7, n, n, 120, 120)
        al = np.array([78, 57, 45], np.float32) * (1 - 0.08 * ZNR[zust]) * (1 + (l - 1) * 1.3 + (korn - 0.5) * 0.5)[..., None]
        _M[key] = _mat(_name("ls_w14_moertel", zust), al, _normal(korn * 1.6 + l * 2, 0.7), np.full((n, n), 240.0), qa=75, qn=65)
    return _M[key]


def _bruchsteine(w, h):
    """Kachelbares Mauerwerk aus kantigen Bruchsteinen in Lagen (Lage 32 px = 6,8 cm, 3 Lagen am 0,2-m-Sockel):
    (Stein-Nr, Fugenmass = doppelter Abstand zur Fuge in px)."""
    rng = np.random.default_rng(83); lage = 32; nl = h // lage
    yy, xx = np.mgrid[0:h, 0:w].astype(np.float32); xx += 0.5; yy += 0.5
    yw = yy + (_noise(86, h, w, 14, 10) - 0.5) * 13 + (_noise(87, h, w, 60, 40) - 0.5) * 2.5     # Lagerfugen leicht schief
    xw = xx + (_noise(84, h, w, 24, 20) - 0.5) * 5 + (_noise(85, h, w, 90, 60) - 0.5) * 2.5
    reihe = np.floor(yw / lage).astype(int) % nl; t = yw % lage
    nr = np.zeros((h, w), int); rand = np.minimum(t, lage - t); frei = 0
    for r in range(nl):
        breiten = []
        while sum(breiten) < w: breiten.append(float(rng.uniform(26, 72)))
        br = np.array(breiten) * (w / sum(breiten)); xs = (np.cumsum(br) + rng.uniform(0, w)) % w
        schraeg = rng.uniform(-0.75, 0.75, len(xs)); m = reihe == r
        ab = np.stack([(xw[m] - x - sr * (t[m] - lage / 2) + w / 2) % w - w / 2 for x, sr in zip(xs, schraeg)])
        naechste = np.abs(ab).argmin(0); d = ab[naechste, np.arange(ab.shape[1])]
        ordn = np.argsort(xs); rang = np.empty(len(xs), int); rang[ordn] = np.arange(len(xs))
        stein = (rang[naechste] + (d > 0)) % len(xs)
        nr[m] = frei + stein; rand[m] = np.minimum(rand[m], np.abs(d))
        for k in range(len(xs)):                                   # einzelne Steine quer geteilt (zwei flache)
            if rng.random() < 0.22:
                mk = np.zeros_like(m); mk[m] = stein == k
                teil = lage * rng.uniform(0.42, 0.58)
                rand[mk] = np.minimum(rand[mk], np.abs(t[mk] - teil))
                nr[mk & (t > teil)] = len(rng.permutation(1)) + frei + len(xs) + k
        frei += 2 * len(xs) + 2
    return nr, rand * 2


def sockel(zust):
    """Bruchstein: Kachel 1,36 x 0,68 m, verschieden geformte Steine, kuehles Graubraun."""
    key = ("so", zust)
    if key not in _M:
        st = ZNR[zust]; w, h = 640, 320; rng = np.random.default_rng(89)
        nr, rand = _bruchsteine(w, h)
        toene = np.array([(118, 108, 94), (98, 90, 80), (132, 121, 104), (86, 78, 70), (112, 98, 82), (122, 114, 104)], np.float32)
        anz = int(nr.max()) + 1
        ton = toene[rng.integers(len(toene), size=anz)] * rng.uniform(0.74, 1.24, anz)[:, None]
        korn = _arr("Granite002A", "Color", w, h).mean(2); korn = korn / korn.mean(); fleck = _noise(90, h, w, 40, 20); fein = _noise(91, h, w, 220, 110)
        stein_ = ton[nr] * (1 + (korn - 1) * 0.45 + (fleck - 0.5) * 0.5 + (fein - 0.5) * 0.25)[..., None]
        fuge = np.clip((5.0 - rand) / 1.8, 0, 1)
        a = _misch(stein_, (72, 64, 52), fuge)
        a = _misch(a, (52, 46, 38), np.clip((_noise(95, h, w, 24, 12) + 0.6 * _noise(96, h, w, 110, 55) - 1.0) * 3.5, 0, 1) * 0.65)   # dunkle Flecken wie am alten Stein
        hoehe = np.clip((rand - 4) / 16, 0, 1) ** 0.6 * 5 + fleck * 4 + fein * 1.2 + (korn - 1) * 2 + rng.uniform(-0.8, 0.8, anz)[nr] * (1 - fuge)
        a *= (0.78 + 0.22 * np.clip((rand - 4) / 14, 0, 1))[..., None]
        y = 1 - (np.arange(h) + 0.5)[:, None] / h          # v = y / 0,68
        dreck = np.clip(1 - y * 0.68 / 0.09, 0, 1) * (0.35 + 0.15 * st) * (0.4 + _noise(31, h, w, 30, 15))
        a = _misch(a, (68, 56, 42), np.clip(dreck, 0, 0.8))
        if st:
            moos = np.clip((_noise(37, h, w, 16, 8) + 0.6 * _noise(41, h, w, 130, 65) + 0.35 * fuge - (0.98 - 0.08 * st)) * 3, 0, 1)
            a = _misch(a, (60, 80, 28), moos * 0.85 * (0.7 + 0.6 * fein)); a *= 1 - 0.04 * st
        a *= np.array([1.131, 1.066, 0.965], np.float32)                  # Farbton und Kontrast wie altes Modell (Helligkeit: Streuung 17,7)
        m_ = a.mean((0, 1)); a = m_ + (a - m_) * 0.64
        _M[key] = _mat(_name("ls_w14_sockel", zust), a, _normal(hoehe, 0.9), np.clip(225 + 30 * (fein - 0.5), 180, 248), qa=78, qn=60, size=(512, 256))
    return _M[key]


def putz(zust):
    """Gesims: heller, fleckiger Beton-/Putzstein, Kachel 1,52 m."""
    key = ("pu", zust)
    if key not in _M:
        st = ZNR[zust]; n = 448
        lum = _arr("Plaster001", "Color", n, n).mean(2); lum /= lum.mean()
        a = np.array([150, 148, 141], np.float32) * (1 + (lum - 1) * 1.5 + (_noise(43, n, n, 12, 12) - 0.5) * 0.22 + (_noise(47, n, n, 180, 180) - 0.5) * 0.2)[..., None]
        poren = np.clip((_noise(53, n, n, 140, 140) - 0.78) * 6, 0, 1)
        a = _misch(a, (80, 76, 68), poren * 0.7)
        abplatz = np.clip((_noise(57, n, n, 28, 28) + 0.6 * _noise(58, n, n, 90, 90) - 1.13) * 7, 0, 1)      # dunkle Abplatzer wie alt
        a = _misch(a, (96, 90, 78), abplatz * 0.85)
        lauf = np.clip((_noise(59, n, n, 90, 6) - 0.58) * 3, 0, 1) * (0.08 + 0.32 * st)
        a = _misch(a, (74, 68, 56), lauf)
        a = _misch(a, (70, 66, 50), np.clip((_noise(61, n, n, 9, 9) - 0.55 + 0.05 * st) * 2.5, 0, 1) * (0.1 + 0.18 * st))
        a *= 1 - 0.035 * st
        nm = _arr("Plaster001", "NormalGL", n, n); ro = np.clip(_arr("Plaster001", "Roughness", n, n, "L") + 40, 180, 248)
        _M[key] = _mat(_name("ls_w14_putz", zust), a, nm, ro, qa=68, qn=55, size=(384, 384))
    return _M[key]


def bruch():
    if "br" not in _M:
        n = 256; a = _arr("Concrete034", "Color", n, n) * np.array([0.40, 0.34, 0.29], np.float32); korn = _noise(67, n, n, 60, 60)
        a *= (1 + (korn - 0.5) * 0.45)[..., None]
        _M["br"] = _mat("ls_w14_bruch", a, _normal(korn * 4 + a.mean(2) / 40, 0.8), np.full((n, n), 240.0), uv=2.0, qa=72, qn=62)
    return _M["br"]


def stahl(zust):
    """Pfeiler: dunkler Stahl mit Rostflecken (wie alt)."""
    key = ("sa", zust)
    if key not in _M:
        st = ZNR[zust]; n = 256; l = _arr("Metal063", "Color", n, n).mean(2); l = (l - l.mean()) / max(float(l.std()), 1)
        a = np.array([76, 80, 86], np.float32) * (1 + 0.04 * np.clip(l, -2, 2))[..., None]
        rost = np.clip((_noise(71, n, n, 9, 9) + 0.5 * _noise(73, n, n, 60, 60) - (1.0 - 0.09 * st)) * 4, 0, 1)
        a = _misch(a, (108, 62, 34), rost * 0.85)
        ro = 120 + 100 * rost + 10 * st
        _M[key] = _mat(_name("ls_w14_stahl", zust), a, _arr("Metal063", "NormalGL", n, n) * 0.4 + np.array([128, 128, 255]) * 0.6, ro, 0.65 * (1 - rost), uv=4.0)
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


def stein(R, mat, j, a, b, tief=0.009, vor=0.0, rueck=False):
    """Ein Ziegel der Schicht j von Fuge a bis Fuge b (Umfangsmass), 5 mm halbe Fuge, gefaste Kanten."""
    g, c, h, r = 0.005, 0.004, 0.3, 0.014
    a, b = a + g, b - g; y0 = 0.2 + j * LAGE + 0.005; y1 = y0 + LAGE - 0.01
    spalten = [(a, -tief), (a, -c)] + [(x, 0.0) for x in stuetzstellen(a + c, b - c, h, r)] + [(b, -c), (b, -tief)]
    zeilen = [(y0, -tief), (y0, -c * 0.8), (y0 + c, 0.0), (y1 - c, 0.0), (y1, -c * 0.8), (y1, -tief)]
    P = []; UV = []
    for z, (y, oy) in enumerate(zeilen):
        zp = []; zu = []
        for s_, (u, ou) in enumerate(spalten):
            p = umriss(u, h, r, min(oy, ou) + vor)
            zp.append((p[0], y, p[1])); du = min(ou, 0.0) * (1 if s_ < 2 else -1) if s_ < 2 or s_ >= len(spalten) - 2 else 0.0      # Flanken nicht verschmiert
            dv = -min(oy, 0.0) * (1 if z < 2 else -1) if z < 2 or z >= 4 else 0.0
            zu.append(((u + du) / 2.4, (1.0 - y + dv) / 0.8))
        P.append(zp); UV.append(zu)
    m = umriss((a + b) / 2, h, r, 1.0) - umriss((a + b) / 2, h, r, 0.0)
    R.gitter(mat, P, UV, hint=(m[0], 0, m[1]))
    if rueck:
        e = [np.array(P[z][s]) for z, s in ((0, 0), (0, -1), (-1, -1), (-1, 0))]
        R.quad(mat, *e, hint=(-m[0], 0, -m[1]))


def kern(R, mat, deckmat, hoehe, rng):
    """Moertelkern hinter den Fugen; hoehe(u) = Oberkante (Bruch)."""
    h, r, o = 0.3, 0.014, -0.008
    us = sorted(set(stuetzstellen(0, 2.4, h, r)) | {round(float(x), 3) for x in np.arange(0, 2.4, 0.075)})
    top = [float(min(1.0, hoehe(u))) for u in us]
    P = [[(umriss(u, h, r, o)[0], y, umriss(u, h, r, o)[1]) for u, y in zip(us, ys)] for ys in ([0.2] * len(us), top)]
    for i in range(len(us) - 1):
        a, b = us[i], us[i + 1]; m = umriss((a + b) / 2, h, r, 1) - umriss((a + b) / 2, h, r, 0)
        ecken = [P[0][i], P[0][i + 1], P[1][i + 1], P[1][i]]; uvs = [(a / 0.6, -0.2 / 0.6), (b / 0.6, -0.2 / 0.6), (b / 0.6, -top[i + 1] / 0.6), (a / 0.6, -top[i] / 0.6)]
        for t in ((0, 1, 2), (0, 2, 3)):
            R.tri(mat, *[ecken[k] for k in t], hint=(m[0], 0, m[1]), uvs=[uvs[k] for k in t])
    if min(top) < 0.999:                                             # Bruchflaeche oben
        mitte = np.array([rng.uniform(-0.05, 0.05), float(np.mean(top)) + 0.02, rng.uniform(-0.05, 0.05)])
        ring = [np.array(p) for p in P[1]]
        innen = [mitte + (p - mitte) * 0.55 + np.array([0, rng.uniform(-0.035, 0.035), 0]) for p in ring]
        for i in range(len(us) - 1):
            for t in ((ring[i], ring[i + 1], innen[i + 1]), (ring[i], innen[i + 1], innen[i]), (innen[i], innen[i + 1], mitte)):
                fein_tri(R, deckmat, t, 3, lambda p: p if p[1] <= 0.2 else p + _rausch3(p, 0.045) * (0.005, 0.022, 0.005) * min(1.0, max(0.0, 0.285 - math.hypot(p[0], p[2])) * 9), (0, 1, 0))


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


def platte(R, mat, poly, y0, y1, bruchkanten=(), ch=0.007, kachel=1.52):
    """Prisma aus Grundriss poly [(x, z)] mit gefaster Ober-/Unterkante; Kanten in bruchkanten zeigen Bruchflaeche."""
    if bruchkanten:                                                 # Bruchkanten unterteilen und verrauschen (weniger kantig)
        neu, kanten = [], []
        for i in range(len(poly)):
            a, b = np.array(poly[i], float), np.array(poly[(i + 1) % len(poly)], float); L = float(np.linalg.norm(b - a))
            teile = max(1, int(L / 0.028)) if i in bruchkanten else 1
            for t in range(teile):
                q = a + (b - a) * (t / teile)
                if t:
                    r_ = _rausch3((q[0], y0, q[1]), 0.04)[[0, 2]] * 0.012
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


def loser_stein(R, mat, j, a, ziel, drehung):
    """Herausgefallener ganzer Ziegel (0,23 x 0,07 x 0,105) an Position ziel (Mitte unten)."""
    mk = R.mark(); stein(R, mat, j, a, a + 0.24, tief=0.105, rueck=True)
    pts = np.array([p for m, d in R.prims.items() for p in d["P"][mk[0].get(m, 0):]])
    mitte = (pts.min(0) + pts.max(0)) / 2
    R.xform(mk, None, -mitte)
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
              quellen=["ambientCG CC0: Bricks059, Bricks102, Plaster001, Concrete034, Metal063"])


@P_F.bauen
def baue_pfeiler(k):
    from glbbau import Mesh
    st = ZNR[k.zust]; R = Mesh(); rng = np.random.default_rng(4300 + st)
    MK, MM, MS, MP, MA = klinker(k.zust), mortel(k.zust), sockel(k.zust), putz(k.zust), stahl(k.zust)

    def hoehe(u):
        if st < 3: return 1.0
        x, z = umriss(u, 0.3, 0.014)
        t = (x + z) / 0.6 + 0.12 * math.sin(u * 9.0) + 0.07 * math.sin(u * 23.0)        # Ecke vorn rechts am tiefsten
        return 0.2 + LAGE * int(np.clip(round(6.4 - 3.0 * t), 3, 9))

    # Ziegel
    weg = {}                                                   # (Schicht, Fugenindex) -> "fehlt" | "halb"
    if st == 2: weg = {(9, 1): "fehlt", (9, 2): "halb", (8, 1): "fehlt", (6, 2): "fehlt", (3, 6): "halb", (1, 0): "halb"}
    if st == 3: weg = {(3, 2): "fehlt", (1, 3): "halb", (4, 5): "halb"}
    if st == 1: weg = {(5, 1): "halb"}
    for j in range(10):
        f = fugen(j)
        for i, a in enumerate(f):
            b = f[(i + 1) % len(f)] + (2.4 if i == len(f) - 1 else 0)
            if 0.2 + (j + 1) * LAGE > hoehe((a + b) / 2) + 0.01: continue
            vor = float(rng.uniform(-0.0016, 0.0012)) * (1 + st * 0.6)
            w = weg.get((j, i))
            if w == "fehlt": continue
            if w == "halb":
                stein(R, MK, j, a, a + (b - a) * 0.55, vor=vor); continue
            stein(R, MK, j, a, b, vor=vor)
    kern(R, MM, bruch(), hoehe, rng)

    # Sockel
    ring_band(R, MS, 0.34, 0.016, [(-0.004, 0.0), (0.0, 0.006), (0.0, 0.186), (-0.014, 0.2), (-0.048, 0.2)], 1.36, 0.68)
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
            brocken(R, bruch(), rng, (x, 0.0, z), g)
        loser_stein(R, MK, 2, 0.12, (0.2, 0.0, 0.42), dreh_y(0.4))
    if st == 3:
        loser_stein(R, MK, 4, 0.84, (0.41, 0.0, -0.3), dreh_y(1.9))
        loser_stein(R, MK, 6, 1.44, (-0.22, 0.0, 0.43), dreh_y(-0.25))
        for i in range(34):                                      # Bruchschutt auf dem Stumpf
            u = rng.uniform(0, 2.4); t = rng.uniform(0.3, 0.95); x, z = umriss(u, 0.3, 0.014) * t
            if x + z < -0.3: continue
            y = 0.2 + LAGE * float(np.clip(round(6.4 - 3.0 * (x + z) / 0.6), 3, 9)) - 0.02
            brocken(R, bruch() if i % 3 else MK, rng, (x, y, z), rng.uniform(0.045, 0.11))
        for x, z, g in ((0.38, 0.2, 0.09), (-0.42, -0.25, 0.06), (0.1, 0.45, 0.06), (0.44, -0.42, 0.05), (-0.4, 0.42, 0.04)):
            brocken(R, bruch(), rng, (x, 0.0, z), g)

    in_breite(R, ({}, 0), -0.5, 0.5, achsen=(0, 2))
    R.cols.clear()
    R.cols.append(("box", (-0.34, 0.34, 0.0, 0.2, -0.34, 0.34)))
    R.cols.append(("box", (-0.3, 0.3, 0.2, 1.0 if st < 3 else 0.6, -0.3, 0.3)))
    if st < 3: R.cols.append(("box", (-0.38, 0.38, 1.0, 1.08, -0.38, 0.38)))
    return Teil(R)


# ====================================================================== Blende
TW, TH = 1024, 384
# Querschnitt (s = nach aussen ab Blechrueckseite, y): gekantetes Blech mit oberer und unterer Abkantung
PROFIL = [(-0.02, 0.600), (0.018, 0.600), (0.022, 0.605), (0.022, 0.985), (0.017, 0.990), (-0.010, 0.990),
          (-0.010, 0.976), (0.0, 0.962), (0.0, 0.630), (-0.02, 0.612)]
BOGEN = [0.0]
for _i in range(len(PROFIL)): BOGEN.append(BOGEN[-1] + math.dist(PROFIL[_i], PROFIL[(_i + 1) % len(PROFIL)]))


def blech(zust):
    """Anthrazit-Lack: u = Laenge / 2 m, v = Bogenlaenge des Profils. Kanten = Profilecken."""
    key = ("bl", zust)
    if key in _M: return _M[key]
    st = ZNR[zust]; L = BOGEN[-1]; rng = np.random.default_rng(91)
    l = np.asarray(_scan("Metal063", "Color", "L").resize((TW // 2, TW // 2)), np.float32)
    l = np.tile(l, (1, 2))[:TH]; l = (l - l.mean()) / max(float(l.std()), 1)
    a = np.array([63, 68, 75], np.float32) * (1 + 0.035 * np.clip(l, -2, 2) + (_noise(93, TH, TW, 14, 6) - 0.5) * 0.09)[..., None]
    v = (np.arange(TH) + 0.5)[:, None] / TH * L
    kante = np.zeros((TH, 1))
    for k in (1, 2, 3, 4, 5, 0): kante = np.maximum(kante, np.exp(-((v - BOGEN[k]) / 0.007) ** 2))
    kante = np.repeat(kante, TW, 1)
    fein = _noise(95, TH, TW, 260, 100); grob = _noise(97, TH, TW, 30, 8)
    abrieb = np.clip(kante * (fein + grob - 0.85) * 2.5, 0, 1)
    a = _misch(a, (142, 148, 156), abrieb * 0.75)
    kratz = np.zeros((TH, TW), np.float32)
    for _ in range(26 + 22 * st):
        x, y = rng.integers(0, TW), rng.integers(0, TH); s = rng.uniform(-0.5, 0.5); st_ = rng.uniform(0.3, 0.9)
        for i in range(int(rng.integers(8, 75))): kratz[int(y + i * s) % TH, (x + i) % TW] = st_
    a = _misch(a, (150, 156, 164), kratz * 0.6)
    rost = np.clip((kante * 0.75 + grob * 0.55 + fein * 0.45 - (1.32 - 0.13 * st)) * 3.2, 0, 1)
    flecken = np.clip((_noise(99, TH, TW, 44, 16) + 0.45 * fein - (1.22 - 0.09 * st)) * 4, 0, 1)
    rost = np.maximum(rost, flecken * (0.6 if st else 0.0))
    rton = np.array([92, 48, 26], np.float32) + (fein - 0.5)[..., None] * np.array([70, 40, 20], np.float32)
    a = a * (1 - rost[..., None]) + rton * rost[..., None]
    # Laeufer: senkrecht ueber die Sichtflaeche (Profilabschnitt 2 = Front)
    front = np.clip((v - BOGEN[2]) / (BOGEN[3] - BOGEN[2]), 0, 1); auf = ((v > BOGEN[2]) & (v < BOGEN[3]))
    lauf = np.clip((_noise(101, TH, TW, 190, 2) - 0.66) * 3.5, 0, 1) * auf * np.clip(1.2 - 1.3 * np.abs(front - 0.7), 0, 1)
    a = _misch(a, (104, 66, 40), lauf * 0.14 * st)
    staub = np.clip((_noise(103, TH, TW, 20, 8) - 0.45) * 2, 0, 1) * (0.05 + 0.1 * st)
    a = _misch(a, (128, 118, 98), staub); a *= 1 - 0.03 * st
    ro = 112 + 60 * staub / 0.3 + 115 * rost - 30 * abrieb - 25 * kratz + 8 * st
    me = 0.35 * (1 - rost) + 0.5 * np.maximum(abrieb, kratz) * (1 - rost)
    nm = _normal(rost * 2.2 + fein * rost * 2 - kratz * 1.0 + 0.12 * l, 0.6)
    _M[key] = _mat(_name("ls_stahl_anthrazit2", zust), a, nm, ro, me * 255, qa=78, qn=62)
    return _M[key]


def verz(zust):
    key = ("vz", zust)
    if key not in _M:
        st = ZNR[zust]; n = 128; a = _arr("Metal063", "Color", n, n); a = a / a.mean() * np.array([120, 123, 130], np.float32)
        rost = np.clip((_noise(105, n, n, 12, 12) - (0.86 - 0.11 * st)) * 4, 0, 1)
        a = _misch(a, (112, 68, 40), rost * 0.85); a *= 1 - 0.06 * st
        _M[key] = _mat(_name("ls_stahl_verz2", zust), a, _arr("Metal063", "NormalGL", n, n), 100 + 30 * st + 100 * rost, 230 * (1 - rost), uv=4.0)
    return _M[key]


def falz(zust):
    """Deckfalz: dunkler Zink, hebt sich leise vom Lack ab."""
    key = ("fa", zust)
    if key not in _M:
        st = ZNR[zust]; n = 128; a = _arr("Metal063", "Color", n, n); a = a / a.mean() * np.array([86, 91, 99], np.float32)
        rost = np.clip((_noise(107, n, n, 16, 16) - (0.86 - 0.1 * st)) * 4, 0, 1)
        a = _misch(a, (104, 60, 34), rost * 0.8)
        _M[key] = _mat(_name("ls_stahl_falz", zust), a, _arr("Metal063", "NormalGL", n, n), 115 + 20 * st + 100 * rost, 200 * (1 - rost), uv=4.0)
    return _M[key]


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
    R.tube(dicht, p, p + d * 0.003, 0.0125, segs=8, col=False)
    R.tube(mz, p + d * 0.003, p + d * 0.010, 0.0085, segs=6, col=False)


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
    MB, MZ, MF = blech(k.zust), verz(k.zust), falz(k.zust); MD = C.flach((28, 28, 30), "ls_dichtung2", 0.9, 0.0)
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
        for m in range(w):
            x = x0 + m
            if xa - 1e-6 <= x and x + 0.03 <= xb:
                if ecke == "links" and m == 0: x += 0.03
                R.box(MF, x + 0.001, x + 0.025, 0.606, 0.984, z - 0.002, z + 0.004, ch=0.0028, col=False)
                for y in (0.645, 0.945): schraube(R, MZ, MD, (x + 0.047, y, z), (0, 0, 1))
        for i, x in enumerate(np.linspace(x0 + 0.12, x1 - 0.12, max(2, int(round(w * 2.0))))):
            if xa <= x <= xb and not (st >= 2 and i == 1): schraube(R, MZ, MD, (x, 0.80, z), (0, 0, 1))
        ex = x1 - 0.05
        if xa <= ex <= xb:
            for y in (0.645, 0.945): schraube(R, MZ, MD, (ex, y, z), (0, 0, 1))

    def seite(fehlt=False):
        sg = 1 if ecke == "rechts" else -1; x = (x1 if sg > 0 else x0)
        for i, (z, y) in enumerate(((0.10, 0.645), (0.10, 0.945), (0.45, 0.80), (0.82, 0.645), (0.82, 0.945))):
            if not (fehlt and i == 2): schraube(R, MZ, MD, (x, y, z), (sg, 0, 0))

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
    R.cols.clear(); R.cols.extend(cols)
    return Teil(R)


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
