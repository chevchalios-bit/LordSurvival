# -*- coding: utf-8 -*-
"""Attika (6 bestehende IDs ls_block_attika_*_1x1), 4 Zustaende, Master v19 Kap. 04d.
Geputzte Aufkantung 0,28 m, gekantetes Abdeckblech 0,388 m mit Tropfkante, Stossblech/Gehrungsfalz, Endkappen,
dachseitig Dachbahn-Aufkantung + Anpressleiste mit Schrauben. Masse und Profile aus _neue_bloecke/dach_attika_k1 ausgemessen
(nur Masse, keine Geometrie/Texturen uebernommen). Materialnamen wie bisher.
Texturen: ambientCG CC0 Plaster001 (Putz), Concrete034 (Bruch), Metal063 (Zink, Blechstruktur). Keine Fab-/Megascans-Daten.
Aufruf: python p42_attika.py <ausgabe> [--varianten gerade,...] [--zustaende heil]"""
import io, os, math
import numpy as np
from PIL import Image
os.environ["LS_COLNAME"] = "-colonly"          # statische Bloecke: Kollisionsnetz unsichtbar (wie p40/p42_schranke)
from familie import Familie, Teil
from glbbau import Mesh, Mat
import cc0mat as C

# ------------------------------------------------------------------ Profile (s = quer zur Wand, + = aussen; y)
PUTZ = [(-0.132, 0.0), (0.132, 0.0), (0.14, 0.009), (0.14, 0.525), (0.127, 0.542), (-0.127, 0.542), (-0.14, 0.525), (-0.14, 0.009)]
BL_AUSSEN = [(0.178, 0.461), (0.187, 0.463), (0.194, 0.471), (0.190, 0.534), (0.184, 0.569), (0.169, 0.582),
             (-0.179, 0.567), (-0.192, 0.542), (-0.194, 0.472), (-0.190, 0.465), (-0.182, 0.468)]
BL_INNEN = [(-0.178, 0.539), (-0.169, 0.552), (0.167, 0.564), (0.176, 0.532)]
BLECH = BL_AUSSEN + BL_INNEN
BAHN = [(-0.138, 0.061), (-0.138, 0.094), (-0.150, 0.094), (-0.163, 0.088), (-0.162, 0.069), (-0.156, 0.063)]
LEISTE = [(-0.153, 0.087), (-0.153, 0.106), (-0.161, 0.106), (-0.166, 0.102), (-0.166, 0.091), (-0.164, 0.087)]

# Achsen in (x, z); aussen = (-tz, tx) der Laufrichtung
PFADE = {
    "gerade": [(-0.5, 0), (0.5, 0)], "gerade_b": [(-0.5, 0), (0.5, 0)],
    "aussenecke": [(-0.5, 0), (0, 0), (0, -0.5)], "innenecke": [(-0.5, 0), (0, 0), (0, 0.5)],
    "ende_links": [(-0.19, 0), (0.5, 0)], "ende_rechts": [(-0.5, 0), (0.19, 0)],
}
_M = {}


# ------------------------------------------------------------------ Texturen
def _jpg(a, n, q):
    im = Image.fromarray(np.clip(a, 0, 255).astype(np.uint8)).resize((n, n), Image.LANCZOS)
    b = io.BytesIO(); im.convert("RGB").save(b, "JPEG", quality=q, optimize=True); return b.getvalue()


def _scan(mid, k, n, mode="RGB"):
    p = C.ROOT + mid + "/" + mid + "_1K-JPG_" + k + ".jpg"
    return np.asarray(Image.open(p).convert(mode).resize((n, n), Image.LANCZOS), np.float32)


def _rauschen(seed, n, fx, fy):
    """Kachelbares Wertrauschen 0..1 (nur fuer die Verteilung von Schmutz, nie als Grundstruktur)."""
    rng = np.random.default_rng(seed); g = rng.random((fy, fx))
    x = np.arange(n) * fx / n; y = np.arange(n) * fy / n; x0 = x.astype(int); y0 = y.astype(int); tx = x - x0; ty = y - y0
    tx = tx * tx * (3 - 2 * tx); ty = ty * ty * (3 - 2 * ty)
    a = g[np.ix_(y0 % fy, x0 % fx)]; b = g[np.ix_(y0 % fy, (x0 + 1) % fx)]; c = g[np.ix_((y0 + 1) % fy, x0 % fx)]; d = g[np.ix_((y0 + 1) % fy, (x0 + 1) % fx)]
    return (a * (1 - tx) + b * tx) * (1 - ty[:, None]) + (c * (1 - tx) + d * tx) * ty[:, None]


def _mat(name, al, nm, ro, me, uv, n, qa=80, qn=72):
    ao = np.full_like(ro, 255)
    orm = np.stack([ao, ro, me if np.ndim(me) else np.full_like(ro, me)], -1)
    return Mat(name, name, custom=(_jpg(al, n, qa), _jpg(nm, n, qn), _jpg(orm, n // 2, 75)), metal=1.0, rough=1.0, uv=uv)


def putz(st, b):
    """Kachel 1 m; Zeile r entspricht Hoehe y = 1 - r/n (v = -y). Laeufer unter der Tropfkante, Spritzschmutz am Fuss."""
    key = ("putz", st, b)
    if key in _M: return _M[key]
    n = 512; al = _scan("Plaster001", "Color", n); lum = al.mean(2); lum /= lum.mean()
    a = (1 + (lum - 1) * 1.6)[..., None] * np.array([142, 140, 134], np.float32)
    def weich(seed, f): return _rauschen(seed, n, f, f)          # kachelbar (keine Naht am Blockrand)
    a = a * (1 + (weich(7 + b, 9) - 0.5) * 0.17 + (weich(8 + b, 40) - 0.5) * 0.13 + (weich(9 + b, 170) - 0.5) * 0.10)[..., None]      # wolkig-fleckig wie der alte Beton
    y = 1 - (np.arange(n) + 0.5)[:, None] / n
    wolke = _rauschen(11 + b, n, 5, 5); lauf = np.clip((_rauschen(23 + b, n, 90, 3) - 0.56) * 2.6, 0, 1) * _rauschen(29 + b, n, 9, 6)
    unter = np.clip(1 - (0.47 - y) / (0.18 + 0.08 * st), 0, 1) * (y < 0.48)
    fuss = np.clip(1 - y / (0.07 + 0.035 * st), 0, 1) * (0.5 + wolke)
    schmutz = np.clip(lauf * unter * (0.30 + 0.20 * st) + fuss * (0.20 + 0.11 * st) + np.clip(wolke - 0.45, 0, 1) * 0.16 * st, 0, 0.75)
    a = a * (1 - schmutz[..., None]) + np.array([66, 61, 49], np.float32) * schmutz[..., None]
    if st:
        alge = np.clip((_rauschen(31 + b, n, 14, 14) - 0.5) * 2.5, 0, 1) * np.clip(1 - y / 0.3, 0, 1) * 0.25 * st
        a = a * (1 - alge[..., None]) + np.array([74, 84, 48], np.float32) * alge[..., None]
        a *= 1 - 0.035 * st
    a = a * np.array([0.986, 0.971, 0.962], np.float32)            # Mittelwert am alten Ortbeton gemessen: (138,135,128)
    ro = np.clip(_scan("Plaster001", "Roughness", n, "L") + 40, 170, 250)
    _M[key] = _mat("Beton_Ortbeton", a, _scan("Plaster001", "NormalGL", n), ro, 0.0, 1.0, n)
    return _M[key]


def bruch():
    if "bruch" not in _M:
        n = 256; al = _scan("Concrete034", "Color", n) * np.array([0.60, 0.57, 0.52], np.float32)
        nm = _scan("Concrete034", "NormalGL", n); nm[..., :2] = np.clip(128 + (nm[..., :2] - 128) * 1.8, 0, 255)
        _M["bruch"] = _mat("Beton_Bruch", al, nm, np.full((n, n), 235.0), 0.0, 2.0, n)
    return _M["bruch"]


def blech(st):
    """Pulverbeschichtetes Blech anthrazit: ruhige Flaeche, Struktur aus dem Zinkscan; ab verwittert Staub, Kratzer, wenig Rost."""
    key = ("blech", st)
    if key in _M: return _M[key]
    n = 256; lum = _scan("Metal063", "Color", n, "L"); lum = (lum - lum.mean()) / max(float(lum.std()), 1.0)
    a = np.array([72, 79, 83], np.float32) * (1 + 0.022 * np.clip(lum, -2, 2))[..., None]
    a = a * (1 + (_rauschen(42, n, 11, 11) - 0.5) * 0.17 + (_rauschen(44, n, 36, 36) - 0.5) * 0.12)[..., None]      # wolkig wie das alte Blech
    a = a * np.array([0.88, 0.90, 0.915], np.float32)              # Mittelwert am alten Blech gemessen: (65,72,76)
    staub = np.clip((_rauschen(41, n, 7, 7) - 0.42) * 1.8, 0, 1) * (0.10 + 0.13 * st)
    a = a * (1 - staub[..., None]) + np.array([132, 124, 104], np.float32) * staub[..., None]
    rng = np.random.default_rng(43 + st); kr = np.zeros((n, n), np.float32)
    for _ in range(9 + 10 * st):
        x, yy = rng.integers(0, n, 2); w = rng.uniform(-0.35, 0.35)
        for k in range(int(rng.integers(6, 30))): kr[int(yy + k * w) % n, (x + k) % n] = rng.uniform(0.35, 0.8)
    a = a * (1 - 0.5 * kr[..., None]) + np.array([150, 155, 158], np.float32) * 0.5 * kr[..., None]
    ro = 112 + 45 * staub / 0.3 + 10 * st - 30 * kr
    me = np.full((n, n), 70.0)
    if st >= 1:
        rost = np.clip((_rauschen(47, n, 96, 96) - (0.905 - 0.035 * st)) * 7, 0, 1) * 0.8
        a = a * (1 - rost[..., None]) + np.array([104, 60, 34], np.float32) * rost[..., None]; ro = ro + 90 * rost; me = me * (1 - rost)
    nm = _scan("Metal063", "NormalGL", n); nm = np.array([128, 128, 255], np.float32) * 0.7 + nm * 0.3
    _M[key] = _mat("Blech_Anthrazit", a, nm, ro, me, 1.0, n)
    return _M[key]


def zink(st):
    key = ("zink", st)
    if key not in _M:
        n = 128
        al = _scan("Metal063", "Color", n); al = al / al.mean((0, 1)) * np.array([142, 145, 151], np.float32) * (1 - 0.1 * st)      # Zink wie alt
        _M[key] = _mat("Metall_Zink", al, _scan("Metal063", "NormalGL", n), np.clip(_scan("Metal063", "Roughness", n, "L") * 0.3 + 195 + 14 * st, 0, 250),
                       _scan("Metal063", "Metalness", n, "L") * (1 - 0.08 * st), 2.0, n)
    return _M[key]


def gummi():
    return C.flach((22, 22, 22), "Dichtung_Gummi", rough=0.82)


def rost():
    return C.flach((98, 55, 32), "Metall_Rost", rough=0.85, metal=0.3)


# ------------------------------------------------------------------ Geometrie
def _ohren(poly):
    """Dreiecke (Indizes) eines einfachen Polygons (Ear Clipping)."""
    P = np.array(poly, float); idx = list(range(len(P)))
    area = sum(P[i][0] * P[(i + 1) % len(P)][1] - P[(i + 1) % len(P)][0] * P[i][1] for i in range(len(P)))
    s = 1 if area > 0 else -1; out = []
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


class Bahn:
    """Laufachse mit Gehrung. pos(u, s, y): u = Weg entlang der Achse, s = quer (+ aussen)."""
    def __init__(self, pts):
        self.V = [np.array([x, 0.0, z]) for x, z in pts]; self.seg = []; u = 0.0
        for a, b in zip(self.V, self.V[1:]):
            l = float(np.linalg.norm(b - a)); t = (b - a) / l; self.seg.append((u, u + l, a, b, t, np.array([-t[2], 0.0, t[0]]))); u += l
        self.L = u
        self.m = [self.seg[0][5]]
        for p, q in zip(self.seg, self.seg[1:]): self.m.append((p[5] + q[5]) / (1 + float(p[5] @ q[5])))
        self.m.append(self.seg[-1][5])

    def segment(self, u):
        for i, g in enumerate(self.seg):
            if u <= g[1] + 1e-9: return i
        return len(self.seg) - 1

    def pos(self, i, u, s, y):
        u0, u1, a, b, t, n = self.seg[i]; f = (u - u0) / (u1 - u0)
        return (a + self.m[i] * s) * (1 - f) + (b + self.m[i + 1] * s) * f + np.array([0.0, y, 0.0])


def stationen(B, i, a, b, schritt):
    u0, u1 = B.seg[i][0], B.seg[i][1]; a, b = max(a, u0), min(b, u1)
    if b - a < 1e-6: return []
    if not isinstance(schritt, tuple):
        return list(np.linspace(a, b, max(2, int(math.ceil((b - a) / schritt)) + 1)))
    lo, hi, fein = schritt                                       # nur im Fenster lo..hi (Schadstelle) fein teilen
    k = [a] + [x for x in (lo, hi) if a < x < b] + [b]; out = [a]
    for x0, x1 in zip(k, k[1:]):
        m = int(math.ceil((x1 - x0) / fein)) if lo - 1e-9 <= x0 and x1 <= hi + 1e-9 else 1
        out += list(np.linspace(x0, x1, max(1, m) + 1)[1:])
    return out


def zieh(R, mat, B, profil, ua=0.0, ub=None, schritt=9.0, verform=None, deckel=(True, True), mat_fn=None, dicht=0.0):
    """Zieht ein Profil entlang der Achse von ua bis ub. verform(u, s, y) -> (s, y). mat_fn(u, s, y) -> Material je Dreieck.
    dicht > 0: Profilkanten auf hoechstens diese Laenge unterteilen (fuer Ausbrueche)."""
    ub = B.L if ub is None else ub
    if dicht:
        neu = []
        for k, p in enumerate(profil):
            q = profil[(k + 1) % len(profil)]
            m = max(1, int(math.ceil(math.dist(p, q) / dicht))) if abs(p[0] + q[0]) / 2 > 0.13 else 1      # nur die Putzschalen
            neu += [(p[0] + (q[0] - p[0]) * j / m, p[1] + (q[1] - p[1]) * j / m) for j in range(m)]
        profil = neu
    vf = verform or (lambda u, s, y: (s, y))
    area = sum(profil[k][0] * profil[(k + 1) % len(profil)][1] - profil[(k + 1) % len(profil)][0] * profil[k][1] for k in range(len(profil)))
    dreh_ = 1 if area > 0 else -1
    teile = [i for i in range(len(B.seg)) if stationen(B, i, ua, ub, schritt)]
    for i in teile:
        us = stationen(B, i, ua, ub, schritt); n = B.seg[i][5]; t = B.seg[i][4]
        for a, b in zip(us, us[1:]):
            for k, p in enumerate(profil):
                q = profil[(k + 1) % len(profil)]
                hs, hy = (q[1] - p[1]) * dreh_, -(q[0] - p[0]) * dreh_
                hint = n * hs + np.array([0.0, hy, 0.0])
                P = [B.pos(i, u, *vf(u, *pt)) for u, pt in ((a, p), (b, p), (b, q), (a, q))]
                for tri in ((0, 1, 2), (0, 2, 3)):
                    mt = mat_fn((a + b) / 2, (p[0] + q[0]) / 2, (p[1] + q[1]) / 2) if mat_fn else mat
                    R.tri(mt, *[P[j] for j in tri], hint=hint)
    for an, i, u, sign in ((deckel[0], teile[0], max(ua, 0.0), -1), (deckel[1], teile[-1], min(ub, B.L), 1)):
        if not an: continue
        t = B.seg[i][4]
        for tri in _ohren(profil):
            R.tri(mat_fn(u, 0, 0.3) if mat_fn else mat, *[B.pos(i, u, *vf(u, *profil[j])) for j in tri], hint=t * sign)


def schraube(R, mat_z, p, richtung):
    d = np.asarray(richtung, float)
    R.tube(gummi(), p, p + d * 0.0022, 0.0068, segs=8, col=False)
    R.tube(mat_z, p + d * 0.0022, p + d * 0.0062, 0.0046, segs=6, col=False)


def brocken(R, mat, rng, c, g, nur_unten=True):
    """Unregelmaessiger Betonbrocken (verzogener Wuerfel), Groesse g, Mitte c."""
    E = np.array([[x, y, z] for x in (-1, 1) for y in (-1, 1) for z in (-1, 1)], float) * rng.uniform(0.6, 1.0, (8, 3)) * g / 2
    a = rng.uniform(0, math.pi); ro = np.array([[math.cos(a), 0, math.sin(a)], [0, 1, 0], [-math.sin(a), 0, math.cos(a)]])
    E = E @ ro.T; E[:, 1] -= E[:, 1].min(); E += np.array([c[0], c[1], c[2]])
    m = E.mean(0)
    for f in ((0, 1, 3, 2), (4, 6, 7, 5), (0, 4, 5, 1), (2, 3, 7, 6), (0, 2, 6, 4), (1, 5, 7, 3)):
        for tri in ((f[0], f[1], f[2]), (f[0], f[2], f[3])):
            R.tri(mat, *E[list(tri)], hint=E[list(tri)].mean(0) - m)


def _glocke(u, uc, w):
    x = abs(u - uc) / w
    return 0.0 if x >= 1 else (1 - x * x) ** 2


# ------------------------------------------------------------------ Block
F = Familie("ls_block_attika", varianten=list(PFADE), groessen=["1x1"], lagen=(), tiefe=0.39,
            quellen=["ambientCG CC0: Plaster001, Concrete034, Metal063"])


@F.bauen
def baue(k):
    st = {"heil": 0, "verwittert": 1, "beschaedigt": 2, "zerstoert": 3}[k.zust]
    v = k.variante; B = Bahn(PFADE[v]); R = Mesh(); rng = k.rng
    b = 1 if v == "gerade_b" else 0
    MP, MB, MZ = putz(st, b), blech(st), zink(st)
    ecke = len(B.seg) > 1
    # Schadstelle: immer mit Abstand zu den Anschlussflaechen
    uc = {"gerade": 0.56, "gerade_b": 0.42, "aussenecke": 0.23, "innenecke": 0.23, "ende_links": 0.36, "ende_rechts": 0.33}[v]
    w = 0.20 if ecke else 0.25
    wb = 0.22 if ecke else 0.30                                 # Ecke: Schaden bleibt vor der Gehrung
    zack = rng.random(64)
    def rau(u, s=0.0): return float(np.interp((u * 17 + s * 9) % 63, np.arange(64), zack))

    def v_putz(u, s, y):
        if st == 3 and y > 0.15:
            tief = (0.19 if ecke else 0.25) * min(1.0, 1.6 * _glocke(u, uc, w * 0.95))
            if tief: y -= tief * min(1.0, (y - 0.15) / 0.392) * (0.55 + 0.75 * rau(u, s))
        if st >= 2 and abs(s) > 0.133:                                   # Ausbruch in der Putzschale (Aussenseite + Dachseite)
            zu = uc + (0.05 if s > 0 else -0.09)
            r = math.hypot((u - zu) / (0.13 + 0.03 * (st - 2)), (y - (0.29 if s > 0 else 0.34)) / 0.11) + 0.55 * (rau(u, y * 3) - 0.5)
            if r < 1 and 0.06 < u < B.L - 0.06: s -= math.copysign(0.019 * min(1.0, (1 - r) * 3.5), s)
        return s, y

    def m_putz(u, s, y):
        if st == 3 and y > 0.52 and _glocke(u, uc, w * 0.95) > 0.02: return bruch()
        if st >= 2 and 0.06 < u < B.L - 0.06:
            zu = uc + (0.05 if s > 0 else -0.09)
            if abs(s) > 0.12 and math.hypot((u - zu) / (0.13 + 0.03 * (st - 2)), (y - (0.29 if s > 0 else 0.34)) / 0.11) + 0.55 * (rau(u, y * 3) - 0.5) < 0.92:
                return bruch()
        return MP

    zieh(R, MP, B, PUTZ, schritt=(uc - 0.24, uc + 0.22, 0.042) if st >= 2 else 9.0, verform=v_putz if st >= 2 else None, mat_fn=m_putz if st >= 2 else None, dicht=0.045 if st >= 2 else 0.0)

    # Abdeckblech
    dz = rng.uniform(0.9, 1.1)

    def v_blech(u, s, y):
        if st == 2:
            y -= 0.038 * dz * _glocke(u, uc, 0.15) * (1.0 if s > 0 else 0.45)          # Delle
            y -= 0.012 * max(0.0, 1 - abs(u - uc - 0.02 - s * 0.25) / 0.022) * _glocke(u, uc, 0.2)    # Knickfalte
        elif st == 3:
            g = min(1.0, 1.5 * _glocke(u, uc, wb))
            y -= ((0.11 if ecke else 0.15) if s > 0 else 0.08) * g; s *= 1 - 0.10 * g
        return s, y

    luecke = (uc - 0.115, uc + 0.11) if st == 3 else None
    for a_, b_ in ([(0.0, luecke[0]), (luecke[1], B.L)] if luecke else [(0.0, B.L)]):
        zieh(R, MB, B, BLECH, a_, b_, schritt=(uc - 0.24, uc + 0.24, 0.045) if st >= 2 else 9.0, verform=v_blech if st >= 2 else None)

    def ober(i, ua, ub, hub, mat, schritt=9.0):
        """Aufgesetzter Blechstreifen (Stossblech/Fuge) dicht ueber der Aussenhaut."""
        O = BL_AUSSEN
        us = stationen(B, i, ua, ub, schritt); n = B.seg[i][5]
        def P(u, k_, h):
            s, y = O[k_]
            (ax, ay), (cx, cy) = O[max(k_ - 1, 0)], O[min(k_ + 1, len(O) - 1)]        # Profilnormale (nach aussen)
            dx, dy = cy - ay, ax - cx; l = math.hypot(dx, dy)
            s2, y2 = v_blech(u, s + h * dx / l, y + h * dy / l)
            return B.pos(i, u, s2, y2)
        for a_, b_ in zip(us, us[1:]):
            for k_ in range(len(O) - 1):
                s, y = O[k_]; q = O[k_ + 1]
                hint = n * ((s + q[0]) / 2) + np.array([0.0, (y + q[1]) / 2 - 0.515, 0.0])
                R.quad(mat, P(a_, k_, hub), P(b_, k_, hub), P(b_, k_ + 1, hub), P(a_, k_ + 1, hub), hint=hint)
        t = B.seg[i][4]
        for u, sg in ((us[0], -1), (us[-1], 1)):
            for k_ in range(len(O) - 1):
                R.quad(mat, P(u, k_, 0), P(u, k_, hub), P(u, k_ + 1, hub), P(u, k_ + 1, 0), hint=t * sg)

    if ecke:                                                    # Gehrungsfalz mit dunklen Dichtfugen beidseits der Diagonale
        c0, sch = B.seg[0][1], 9.0
        for i, sg in ((0, -1), (1, 1)):
            for a_, b_, hub, mat in ((0.0, 0.009, 0.0035, MB), (0.0095, 0.0130, 0.0024, gummi())):
                ober(i, min(c0 + sg * a_, c0 + sg * b_), max(c0 + sg * a_, c0 + sg * b_), hub, mat, sch)
    else:                                                       # Stossblech 6 cm mit dunklen Dichtfugen
        uj = {"gerade": 0.76, "gerade_b": 0.24, "ende_links": 0.58, "ende_rechts": 0.13}[v]
        if not (luecke and luecke[0] - 0.05 < uj < luecke[1] + 0.05):
            sch = 0.03 if st >= 2 else 9.0
            ober(0, uj - 0.03, uj + 0.03, 0.0035, MB, sch)
            for e in (-0.0335, 0.0305): ober(0, uj + e, uj + e + 0.003, 0.0012, gummi(), 9.0)

    # Endkappe
    ende = {"ende_links": 0.0, "ende_rechts": B.L}.get(v)
    if ende is not None:
        kappe = BL_AUSSEN
        sg = -1 if ende == 0.0 else 1
        t = B.seg[0][4]; x0 = B.pos(0, ende, 0, 0)
        for tri in _ohren(kappe):
            R.tri(MB, *[x0 + t * sg * 0.004 + B.seg[0][5] * kappe[j][0] + np.array([0, kappe[j][1], 0]) for j in tri], hint=t * sg)
        for j in range(len(kappe)):
            p, q = kappe[j], kappe[(j + 1) % len(kappe)]
            P = [x0 + t * sg * d + B.seg[0][5] * pt[0] + np.array([0, pt[1], 0]) for d, pt in ((-0.004, p), (0.004, p), (0.004, q), (-0.004, q))]
            R.quad(MB, *P, hint=B.seg[0][5] * (p[0] + q[0]) + np.array([0, p[1] + q[1] - 1.03, 0]))
        for s in (-0.142, 0.142):
            schraube(R, MZ, x0 + t * sg * 0.004 + B.seg[0][5] * s + np.array([0, 0.514, 0]), t * sg)

    # Dachbahn + Anpressleiste (Dachseite), ab beschaedigt loest sich die Leiste
    def v_leiste(u, s, y):
        if st >= 2: y -= (0.022 if st == 2 else 0.06) * _glocke(u, uc, 0.22); s -= (0.008 if st == 2 else 0.03) * _glocke(u, uc, 0.22)
        return s, y
    zieh(R, gummi(), B, BAHN, schritt=9.0)
    zieh(R, MZ, B, LEISTE, schritt=(uc - 0.22, uc + 0.22, 0.073) if st >= 2 else 9.0, verform=v_leiste if st >= 2 else None)

    # Schrauben: Leiste und Blechschenkel auf der Dachseite
    if ecke: stellen = [(0, 0.13), (1, B.seg[1][0] + 0.37)]
    else: stellen = [(0, 0.16 * B.L), (0, 0.85 * B.L)]
    for j, (i, u) in enumerate(stellen):
        n = B.seg[i][5]
        for s, y, vf in ((-0.166, 0.0965, v_leiste), (-0.1935, 0.492, v_blech)):
            if st >= 2 and j == 1 and y < 0.2: continue                 # Schraube fehlt
            if luecke and y > 0.2 and luecke[0] - 0.02 < u < luecke[1] + 0.02: continue
            s2, y2 = vf(u, s, y)
            schraube(R, MZ, B.pos(i, u, s2, y2), -n)

    if st == 3:
        n = B.seg[0][5]; t = B.seg[0][4]
        for s, l in ((-0.055, 0.13), (0.06, 0.10)):                      # freiliegende, verbogene Bewehrung
            p0 = B.pos(0, uc - 0.12, s, 0.27); p1 = B.pos(0, uc - 0.01, s * 1.1, 0.36); p2 = B.pos(0, uc + l - 0.04, s * 1.6, 0.33 + l * 0.3)
            R.tube(rost(), p0, p1, 0.0065, segs=6, col=False); R.tube(rost(), p1, p2, 0.0065, segs=6, col=False)
        for s, du, g in ((-0.25, -0.02, 0.12), (-0.37, 0.12, 0.08), (-0.20, 0.15, 0.05), (0.24, 0.03, 0.10), (0.33, -0.10, 0.055), (0.22, 0.14, 0.04)):
            c = B.pos(0, uc + du, 0, 0.0) + n * s
            brocken(R, bruch(), rng, c, g)
        # abgerissenes Blechstueck liegt kopfueber auf der Dachseite
        mk = R.mark()
        S = Bahn([(-0.11, 0), (0.11, 0)])
        zieh(R, MB, S, [(s, 0.582 - y) for s, y in BLECH], verform=lambda u, s, y: (s, y + 0.035 * _glocke(u, 0.16, 0.11)))
        c = B.pos(0, min(uc, 0.3), -0.30, 0.0)
        a = math.atan2(-t[2], t[0]) + math.radians(3.0)
        R.xform(mk, np.array([[math.cos(a), 0, math.sin(a)], [0, 1, 0], [-math.sin(a), 0, math.cos(a)]]), (c[0], 0.001, c[2]))

    # Kollision: je Schenkel Wand + Blech (zerstoert: Wand an der Bruchstelle niedriger)
    R.cols.clear()
    for u0, u1, a_, b_, t, n in B.seg:
        for s, y0, y1 in ((0.14, 0.0, 0.33 if st == 3 else 0.542), (0.194, 0.461, 0.582)):
            if st == 3 and y0 > 0.4: continue
            E = np.array([p + n * q for p in (a_, b_) for q in (-s, s)])
            R.cols.append(("box", (E[:, 0].min(), E[:, 0].max(), y0, y1, E[:, 2].min(), E[:, 2].max())))
    masse = dict(hoehe_m=0.582, wand_m=0.28, blech_m=0.388)
    return Teil(R, extras=masse)


if __name__ == "__main__":
    raise SystemExit(F.main())
