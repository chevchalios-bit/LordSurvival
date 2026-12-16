"""Bruch- und Schadensgeometrie fuer p42/p43 (Master v19 Kap. 04d): Abplatzer mit gerundetem Rand, Bruchstuecke,
rau gebrochene Quader, Bruchflaechen-Texturen (Beton grau, Ziegel rot) und statistische Texturangleichung.
Texturen: ambientCG CC0 (Concrete034, Granite002A)."""
import math
import numpy as np
from PIL import Image
from scipy import ndimage as ndi
from scipy.spatial import cKDTree
from glbbau import Mat
import cc0mat as C

_G = np.random.default_rng(977).random((16, 16, 16, 3)) * 2 - 1
_M = {}


def rausch3(p, zelle):
    """Glattes 3D-Wertrauschen (-1..1 je Achse), nur vom Ort abhaengig: gemeinsame Kanten bleiben dicht."""
    q = np.asarray(p, float) / zelle; i = np.floor(q).astype(int); f = q - i; f = f * f * (3 - 2 * f); out = np.zeros(3)
    for dx in (0, 1):
        for dy in (0, 1):
            for dz in (0, 1):
                w = (f[0] if dx else 1 - f[0]) * (f[1] if dy else 1 - f[1]) * (f[2] if dz else 1 - f[2])
                out += w * _G[(i[0] + dx) % 16, (i[1] + dy) % 16, (i[2] + dz) % 16]
    return out


def rau2(u, y, seed=0.0):
    """Zackiges 2D-Rauschen etwa -1..1 (zwei Oktaven, 5 und 1,8 cm)."""
    return float(rausch3((u, y, seed), 0.05)[0] + 0.55 * rausch3((u, y, seed + 0.37), 0.018)[1]) * 1.2


def fleck(uc, yc, a, b, seed=0.0, zack=0.38):
    """Feld fuer einen Abplatzer: < 0 = ausgebrochen. Superellipse a x b (halbe Masse) mit ausgefranstem Rand."""
    def f(u, y):
        r = (abs((u - uc) / a) ** 3 + abs((y - yc) / b) ** 3) ** (1 / 3)
        return r - 1 + zack * rau2(u, y, seed)
    return f


def flaeche(R, P, aus, us, ts, uy, feld, mat, uv, mat_i, uv_i, d0=0.007, d1=0.012, seed=0.0):
    """Wandflaeche als Raster mit Abplatzern. P(u, t) -> Punkt, uy(u, t) -> (u, y) fuer Feld und UV, aus = Aussennormale.
    feld(u, y) < 0: Flaeche liegt d0..d0+d1 tiefer (rau, mat_i); der Rand wird genau an der Nulllinie geschnitten und gerundet."""
    aus = np.asarray(aus, float)

    def ecke(u, t):
        a, y = uy(u, t); return np.array([u, t, feld(a, y) if feld else 1.0])

    def aussen(q):
        d = 0.0028 * max(0.0, 1 - q[2] / 0.22) ** 2 if q[2] < 0.22 else 0.0        # gerundete Abbruchkante
        return P(q[0], q[1]) - aus * d

    def innen(q):
        a, y = uy(q[0], q[1]); k = min(1.0, max(0.0, -q[2]) * 2.2)
        d = d0 + d1 * k + (rau2(a, y, seed + 3.1) * 0.0045 + rau2(a * 2.7, y * 2.7, seed + 5.3) * 0.0022) * (0.35 + 0.65 * k)
        return P(q[0], q[1]) - aus * max(d, 0.0045)

    def tri(m, pts, qs, uvf):
        R.tri(m, *pts, hint=aus, uvs=[uvf(*uy(q[0], q[1])) for q in qs])

    V = [[ecke(u, t) for u in us] for t in ts]
    for j in range(len(ts) - 1):
        for i in range(len(us) - 1):
            a, b, c, d = V[j][i], V[j][i + 1], V[j + 1][i + 1], V[j + 1][i]
            for t in ((a, b, c), (a, c, d)):
                vorn, hinten, schnitt = [], [], []
                for k in range(3):
                    p, q = t[k], t[(k + 1) % 3]
                    (vorn if p[2] >= 0 else hinten).append(p)
                    if (p[2] >= 0) != (q[2] >= 0):
                        s = p + (q - p) * (p[2] / (p[2] - q[2])); s[2] = 0.0
                        vorn.append(s); hinten.append(s); schnitt.append(s)
                for k in range(1, len(vorn) - 1):
                    qs = (vorn[0], vorn[k], vorn[k + 1]); tri(mat, [aussen(q) for q in qs], qs, uv)
                for k in range(1, len(hinten) - 1):
                    qs = (hinten[0], hinten[k], hinten[k + 1]); tri(mat_i, [innen(q) for q in qs], qs, uv_i)
                if len(schnitt) == 2:                                                   # Flanke der Ausbruchkante
                    s, e = schnitt
                    loch = np.mean([P(q[0], q[1]) for q in hinten], axis=0) - (P(s[0], s[1]) + P(e[0], e[1])) / 2
                    loch = loch - aus * float(loch @ aus)
                    Q = [aussen(s), aussen(e), innen(e), innen(s)]
                    uvs = [(float(q[0] + q[2]) * 4, float(-q[1]) * 4) for q in Q]
                    for k in ((0, 1, 2), (0, 2, 3)):
                        R.tri(mat_i, *[Q[n] for n in k], hint=loch + aus * 0.002, uvs=[uvs[n] for n in k])


def quader(R, lo, hi, mat_fn, uv_fn, fest=lambda p, n: False, amp=0.006, rund=0.007, zelle=0.022, seed=0.0, dreh=None):
    """Quader lo..hi mit gerundeten, rau gebrochenen Flaechen. mat_fn(mitte, normale) -> Material, uv_fn(p, normale) -> UV.
    fest(p, achse) = True: diese Koordinate bleibt exakt (Sichtflaeche). dreh: (Matrix, Ziel) fuer lose Stuecke."""
    lo, hi = np.asarray(lo, float), np.asarray(hi, float)
    r = min(rund, float((hi - lo).min()) * 0.3)
    n = [max(2, int(math.ceil((hi[a] - lo[a]) / zelle))) for a in range(3)]
    achse = []
    for a in range(3):
        x = np.linspace(lo[a], hi[a], n[a] + 1)
        achse.append(np.unique(np.r_[x, lo[a] + r, hi[a] - r]))

    def form(p):
        k = np.clip(p, lo + r, hi - r); d = p - k; l = float(np.linalg.norm(d))
        q = k + d / l * r if l > 1e-9 else p.copy()
        q = q + rausch3(p + seed, 0.045) * amp + rausch3(p + seed + 0.71, 0.017) * amp * 0.45
        for a in range(3):
            if fest(p, a): q[a] = p[a]
        return q

    mitte = (lo + hi) / 2
    for a in range(3):
        b, c = (a + 1) % 3, (a + 2) % 3
        for seite, sg in ((lo, -1), (hi, 1)):
            nn = np.zeros(3); nn[a] = sg
            for x0, x1 in zip(achse[b], achse[b][1:]):
                for y0, y1 in zip(achse[c], achse[c][1:]):
                    P = []
                    for x, y in ((x0, y0), (x1, y0), (x1, y1), (x0, y1)):
                        p = np.zeros(3); p[a] = seite[a]; p[b] = x; p[c] = y; P.append(p)
                    m = mat_fn(sum(P) / 4, nn); uvs = [uv_fn(p, nn) for p in P]; Q = [form(p) for p in P]
                    if dreh: Q = [dreh[0] @ (q - mitte) + np.asarray(dreh[1], float) for q in Q]
                    hint = dreh[0] @ nn if dreh else nn
                    for t in ((0, 1, 2), (0, 2, 3)):
                        R.tri(m, *[Q[k] for k in t], hint=hint, uvs=[uvs[k] for k in t])


def _ikosaeder(stufe):
    t = (1 + 5 ** 0.5) / 2
    V = [np.array(v, float) / math.hypot(1, t) for v in ((-1, t, 0), (1, t, 0), (-1, -t, 0), (1, -t, 0), (0, -1, t), (0, 1, t), (0, -1, -t), (0, 1, -t), (t, 0, -1), (t, 0, 1), (-t, 0, -1), (-t, 0, 1))]
    F = [(0, 11, 5), (0, 5, 1), (0, 1, 7), (0, 7, 10), (0, 10, 11), (1, 5, 9), (5, 11, 4), (11, 10, 2), (10, 7, 6), (7, 1, 8),
         (3, 9, 4), (3, 4, 2), (3, 2, 6), (3, 6, 8), (3, 8, 9), (4, 9, 5), (2, 4, 11), (6, 2, 10), (8, 6, 7), (9, 8, 1)]
    for _ in range(stufe):
        mitten = {}; neu = []

        def m(a, b):
            k = (min(a, b), max(a, b))
            if k not in mitten:
                v = V[a] + V[b]; mitten[k] = len(V); V.append(v / np.linalg.norm(v))
            return mitten[k]
        for a, b, c in F:
            x, y, z = m(a, b), m(b, c), m(c, a); neu += [(a, x, z), (b, y, x), (c, z, y), (x, y, z)]
        F = neu
    return V, F


def brocken(R, mat, rng, c, g, stufe=2):
    """Gebrochenes Stueck (Groesse g, liegt mit Unterseite auf c): Kugel, von zufaelligen Ebenen weich beschnitten, rau."""
    V, F = _ikosaeder(stufe)
    N = rng.normal(size=(9, 3)); N /= np.linalg.norm(N, axis=1)[:, None]
    N = np.vstack([N, [(0, -1, 0)]]); h = rng.uniform(0.55, 0.95, len(N)); h[-1] = 0.45
    streck = np.array([rng.uniform(0.85, 1.25), rng.uniform(0.6, 0.9), rng.uniform(0.8, 1.15)])
    a = rng.uniform(0, 6.28); ro = np.array([[math.cos(a), 0, math.sin(a)], [0, 1, 0], [-math.sin(a), 0, math.cos(a)]])
    off = rng.uniform(0, 5, 3); P = []
    for d in V:
        w = np.maximum(N @ d, 1e-3) / h
        r = min(1.15, float(np.sum(w ** 14)) ** (-1 / 14))                  # weiches Minimum: Kanten gerundet, nie scharf
        r *= 1 + 0.16 * float(rausch3(d + off, 0.55)[0]) + 0.08 * float(rausch3(d + off, 0.24)[1])
        P.append(ro @ (d * r * streck) * g * 0.6)
    P = np.array(P); P[:, 1] -= P[:, 1].min(); P += np.asarray(c, float); m = P.mean(0)
    for f in F:
        R.tri(mat, *P[list(f)], hint=P[list(f)].mean(0) - m)


# ---------------------------------------------------------------------- Texturen
def _wert(seed, n, zellen):
    g = np.random.default_rng(seed).random((zellen, zellen))
    x = np.arange(n) * zellen / n; i = x.astype(int); t = x - i; t = t * t * (3 - 2 * t); j = (i + 1) % zellen
    a = g[np.ix_(i, i)] * (1 - t) + g[np.ix_(i, j)] * t
    b = g[np.ix_(j, i)] * (1 - t) + g[np.ix_(j, j)] * t
    return a * (1 - t[:, None]) + b * t[:, None]


def _korn(mid, n):
    a = np.asarray(Image.open(C.ROOT + mid + "/" + mid + "_1K-JPG_Color.jpg").convert("L").resize((n, n), Image.LANCZOS), np.float32)
    return (a - a.mean()) / max(float(a.std()), 1.0)


def _zuschlag(seed, n, anzahl, r0, r1):
    """Koerner (periodisch): Maske, Kornnummer, Woelbung 0..1."""
    rng = np.random.default_rng(seed); p = rng.random((anzahl, 2)) * n; rad = rng.uniform(r0, r1, anzahl)
    alle = np.concatenate([p + (i * n, j * n) for i in (-1, 0, 1) for j in (-1, 0, 1)])
    yy, xx = np.mgrid[0:n, 0:n].astype(float)
    q = np.stack([yy + (_wert(seed + 1, n, 48) - 0.5) * 7, xx + (_wert(seed + 2, n, 48) - 0.5) * 7], -1).reshape(-1, 2)
    d, i = cKDTree(alle).query(q)
    i %= anzahl; h = np.clip(1 - (d / rad[i]) ** 2, 0, 1).reshape(n, n)
    return h > 0, i.reshape(n, n), h


def normal(hoehe, staerke):
    dx = (np.roll(hoehe, -1, 1) - np.roll(hoehe, 1, 1)) * staerke; dy = (np.roll(hoehe, -1, 0) - np.roll(hoehe, 1, 0)) * staerke
    n = np.stack([-dx, dy, np.ones_like(hoehe)], -1); n /= np.linalg.norm(n, axis=2, keepdims=True)
    return n * 127.5 + 127.5


def _mat(name, al, nm, ro, uv):
    import io

    def jpg(a, q, n=None):
        im = Image.fromarray(np.clip(a, 0, 255).astype(np.uint8)).convert("RGB")
        if n: im = im.resize((n, n), Image.LANCZOS)
        b = io.BytesIO(); im.save(b, "JPEG", quality=q, optimize=True); return b.getvalue()
    orm = np.stack([np.full_like(ro, 255), ro, np.zeros_like(ro)], -1)
    return Mat(name, name, custom=(jpg(al, 78), jpg(nm, 72), jpg(orm, 70, ro.shape[0] // 4)), metal=1.0, rough=1.0, uv=uv)


def beton(name="Beton_Bruch"):
    """Gebrochener Beton: grauer Moertel mit Kies (Kachel 0,5 m)."""
    if name not in _M:
        n = 512; k = _korn("Concrete034", n); g = _korn("Granite002A", n)
        a = np.array([112, 108, 100], np.float32) * (1 + k * 0.07 + g * 0.06 + (_wert(5, n, 9) - 0.5) * 0.24)[..., None]
        m, i, h = _zuschlag(11, n, 420, 4, 13)
        ton = np.array([[94, 92, 87], [128, 122, 110], [112, 101, 89], [136, 131, 121], [96, 93, 88]], np.float32)[np.random.default_rng(3).integers(0, 5, 700)]
        a = np.where(m[..., None], ton[i] * (1 + g * 0.09 + (h - 0.5) * 0.18)[..., None], a)
        a *= (1 - 0.35 * np.clip((_wert(7, n, 120) - 0.72) * 5, 0, 1))[..., None]                 # Poren
        hoehe = h ** 0.5 * 2.2 + k * 0.5 + _wert(9, n, 40) * 4 + _wert(13, n, 130) * 1.2
        _M[name] = _mat(name, a, normal(ndi.gaussian_filter(hoehe, 0.8, mode="wrap"), 0.55), np.full((n, n), 232.0), 2.0)
    return _M[name]


def ziegel(name="ls_w14_ziegelbruch"):
    """Bruchflaeche des Klinkers: ziegelrot mit Poren und hellen Einschluessen, etwas Moertelstaub (Kachel 0,5 m)."""
    if name not in _M:
        n = 512; k = _korn("Concrete034", n); g = _korn("Granite002A", n)
        a = np.array([106, 50, 36], np.float32) * (1 + k * 0.09 + g * 0.05 + (_wert(21, n, 11) - 0.5) * 0.40)[..., None]
        staub = np.clip((_wert(23, n, 14) + 0.4 * _wert(25, n, 70) - 0.82) * 3, 0, 1)
        a = a * (1 - 0.6 * staub[..., None]) + np.array([142, 118, 100], np.float32) * 0.6 * staub[..., None]
        m, i, h = _zuschlag(31, n, 170, 2, 5)
        a = np.where(m[..., None], np.where((i % 3 == 0)[..., None], np.array([132, 100, 80], np.float32), np.array([58, 28, 22], np.float32)), a)
        hoehe = _wert(27, n, 36) * 5 + _wert(29, n, 110) * 1.6 + k * 0.6 - h * 1.5
        _M[name] = _mat(name, a, normal(ndi.gaussian_filter(hoehe, 0.8, mode="wrap"), 0.55), np.full((n, n), 228.0), 2.0)
    return _M[name]


def spektrum(vorlage, phase, seed=0):
    """Neues kachelbares Feld mit dem radialen Amplitudenspektrum (Korngroessen, Kontrast) der Vorlage und der Phase der
    CC0-Quelle; die Werteverteilung wird an die der Vorlage angeglichen. Keine Pixel der Vorlage."""
    n = vorlage.shape[0]
    amp = np.abs(np.fft.fft2(vorlage - vorlage.mean()))
    fy, fx = np.meshgrid(np.fft.fftfreq(n) * n, np.fft.fftfreq(n) * n, indexing="ij")
    r = np.rint(np.hypot(fx, fy)).astype(int)
    radial = np.bincount(r.ravel(), amp.ravel()) / np.maximum(np.bincount(r.ravel()), 1)
    ph = np.angle(np.fft.fft2(phase - phase.mean() + (np.random.default_rng(seed).random(phase.shape) - 0.5) * 0.3 * max(float(phase.std()), 1e-3)))
    out = np.real(np.fft.ifft2(radial[r] * np.exp(1j * ph)))
    rang = np.empty(out.size); rang[np.argsort(out.ravel(), kind="stable")] = np.arange(out.size)
    return np.sort(vorlage.ravel())[rang.astype(int)].reshape(n, n).astype(np.float32)


def zack(seed, v, schritt=0.02):
    """Scharfzackige Risslinie etwa -1..1 ueber dem Weg v (m): Knoten alle 'schritt' Meter mit wechselnden Ausschlaegen, dazwischen gerade."""
    i = int(math.floor(v / schritt))
    def wert(k):
        r = np.random.default_rng((seed * 1009 + k) & 0x7fffffff).random()
        return (0.25 + 0.75 * r) * (1 if k % 2 else -1)
    t = v / schritt - i
    return wert(i) * (1 - t) + wert(i + 1) * t
