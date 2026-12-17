# -*- coding: utf-8 -*-
"""Attika (6 bestehende IDs ls_block_attika_*_1x1), 4 Zustaende, Master v19 Kap. 04d.
Geputzte Aufkantung 0,28 m, gekantetes Abdeckblech 0,388 m mit Tropfkante, Stossblech/Gehrungsfalz, Endkappen,
dachseitig Dachbahn-Aufkantung + Anpressleiste mit Schrauben. Masse und Profile aus _neue_bloecke/dach_attika_k1 ausgemessen
(nur Masse, keine Geometrie/Texturen uebernommen). Materialnamen wie bisher.
Texturen: ambientCG CC0 Plaster001 (Putz), Metal063 (Blech, Zink), Concrete034 (Bruch). Putz und Blech per Histogramm an die
Farbverteilung des alten Modells angeglichen (Herkunft der alten Bilder nicht belegt: keine Original-Pixel).
Aufruf: python p42_attika.py <ausgabe> [--varianten gerade,...] [--zustaende heil]"""
import io, os, math
import numpy as np
from PIL import Image
import json, struct
from scipy import ndimage as ndi
os.environ["LS_COLNAME"] = "-colonly"          # statische Bloecke: Kollisionsnetz unsichtbar (wie p40/p42_schranke)
from familie import Familie, Teil
from glbbau import Mesh, Mat
import cc0mat as C
from glatt import glaetten, runden
import bruch as BR

ALT_GLB = r"I:\LordSurvival\_neue_bloecke\dach_attika_k1\glb\ls_block_attika_gerade_1x1.glb"

# ------------------------------------------------------------------ Profile (s = quer zur Wand, + = aussen; y)
PUTZ = [(-0.132, 0.0), (0.132, 0.0), (0.14, 0.009), (0.14, 0.525), (0.127, 0.5627), (-0.127, 0.5537), (-0.14, 0.525), (-0.14, 0.009)]   # oben bis unters Blech
def _fasen(pts, c=0.0015):
    """Kantblech: jede Innenecke eines offenen Linienzugs mit einer 1,5-mm-Fase statt Rundung."""
    out = [pts[0]]
    for a, p, b in zip(pts, pts[1:], pts[2:]):
        for q in (a, b):
            l = math.dist(p, q); t = min(c, 0.4 * l) / l
            out.append((p[0] + (q[0] - p[0]) * t, p[1] + (q[1] - p[1]) * t))
    return out + [pts[-1]]


# gekantet: Tropfkante (steht 8 mm vor, scharfer Ruecksprung), gerade Schuerze, 3 mm Aufkantung an der Aussenkante, Gefaelle zum Dach
BL_AUSSEN = _fasen([(0.180, 0.461), (0.188, 0.461), (0.194, 0.468), (0.194, 0.4715), (0.186, 0.479), (0.186, 0.582), (0.179, 0.582), (0.1765, 0.5785),
                    (-0.186, 0.567), (-0.186, 0.479), (-0.194, 0.4715), (-0.194, 0.470), (-0.190, 0.465), (-0.182, 0.468)])
BL_INNEN = runden([(-0.178, 0.539), (-0.169, 0.552), (0.167, 0.564), (0.176, 0.532)], 0.006, 3, offen=True)
BLECH = BL_AUSSEN + BL_INNEN
# Dachseite, alles buendig an der Wand (s = -0.14): Bitumenbahn bis zur Dachflaeche, Kappleiste, Silikonfuge oben
BAHN = [(-0.139, 0.002), (-0.139, 0.095), (-0.1465, 0.095), (-0.147, 0.022), (-0.158, 0.006), (-0.158, 0.002)]
LEISTE = [(-0.139, 0.086), (-0.139, 0.108), (-0.155, 0.106), (-0.160, 0.101), (-0.160, 0.090), (-0.156, 0.086)]
SILIKON = [(-0.139, 0.1055), (-0.139, 0.119), (-0.1425, 0.113), (-0.151, 0.1062)]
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


# Statistik der alten Texturen (Werteverteilung und Korngroessen). Herkunft der alten Bilder nicht belegt -> keine Pixel uebernommen.
def _alt(mat, art="albedo", n=1024):
    if "glb" not in _M:
        d = open(ALT_GLB, "rb").read(); l = struct.unpack("<I", d[12:16])[0]; _M["glb"] = (json.loads(d[20:20 + l]), d[28 + l:])
    j, bin_ = _M["glb"]
    m = next(x for x in j["materials"] if x["name"] == mat)
    t = m["pbrMetallicRoughness"]["baseColorTexture"] if art == "albedo" else m["normalTexture"] if art == "normal" else m["pbrMetallicRoughness"]["metallicRoughnessTexture"]
    v = j["bufferViews"][j["images"][j["textures"][t["index"]]["source"]]["bufferView"]]
    roh = bin_[v.get("byteOffset", 0):v.get("byteOffset", 0) + v["byteLength"]]
    return np.asarray(Image.open(io.BytesIO(roh)).convert("RGB").resize((n, n), Image.LANCZOS), np.float32)


def _wie_alt(mid, mat, n, seed):
    """Albedo und Normalkarte: radiales Spektrum + Werteverteilung wie alt, Phase aus dem CC0-Scan."""
    a = _alt(mat, "albedo", n); lum = a.mean(2); ph = _scan(mid, "Color", n, "L")
    neu = BR.spektrum(lum, ph, seed)
    q = np.linspace(0, 100, 101); ql = np.percentile(lum, q)
    al = np.stack([np.interp(neu, ql, np.percentile(a[..., c], q)) for c in range(3)], -1).astype(np.float32)
    alt_nm = _alt(mat, "normal", n); scan = _scan(mid, "NormalGL", n)
    x, y = (BR.spektrum(alt_nm[..., c], scan[..., c], seed + 1 + c) / 127.5 - 1 for c in (0, 1))
    z = np.sqrt(np.clip(1 - x * x - y * y, 0.1, 1))
    return al, np.stack([x, y, z], -1) * 127.5 + 127.5


def putz(st, b):
    """Putz-Beton, Kachel 1 m; Zeile r = Hoehe y = 1 - r/n (v = -y). Spritzschmutz am Fuss, Laeufer unter der Tropfkante."""
    key = ("putz", st, b)
    if key in _M: return _M[key]
    n = 1024
    if "putz_alt" not in _M: _M["putz_alt"] = _wie_alt("Plaster001", "Beton_Ortbeton", n, 7)
    a, nm = _M["putz_alt"]
    orm = _alt("Beton_Ortbeton", "orm", n)[..., 1]
    rau = BR.spektrum(orm, _scan("Plaster001", "Roughness", n, "L"), 9)
    if b: a, nm, rau = (np.roll(x, 217, axis=1) for x in (a, nm, rau))
    y = 1 - (np.arange(n) + 0.5)[:, None] / n
    wolke = _rauschen(11 + b, n, 9, 9); korn = _rauschen(13 + b, n, 170, 170); spr = _rauschen(17 + b, n, 110, 110)
    lauf = np.clip((_rauschen(23 + b, n, 90, 3) - 0.60) * 2.6, 0, 1) * _rauschen(29 + b, n, 9, 6)
    unter = np.clip(1 - (0.47 - y) / (0.16 + 0.08 * st), 0, 1) * (y < 0.48)
    hoehe = 0.055 + 0.03 * st + 0.07 * (wolke - 0.3)
    fuss = np.clip((hoehe - y) / 0.05, 0, 1) * (0.35 + 0.5 * korn)
    spritzer = np.clip((spr - 0.74) * 5, 0, 1) * np.clip(1 - y / (0.17 + 0.03 * st), 0, 1) * (0.12 + 0.14 * st)           # einzelne Regenspritzer
    schmutz = np.clip(lauf * unter * (0.10 + 0.20 * st) + fuss * (0.30 + 0.14 * st) + spritzer, 0, 0.75)
    a = a * (1 - schmutz[..., None]) + np.array([70, 60, 45], np.float32) * schmutz[..., None]
    # dunkle Schmutzlaeufer unter der Tropfkante (schmal, verschieden lang) + Schmutzsaum direkt darunter
    laenge = 0.07 + 0.30 * _rauschen(71 + b, n, 34, 1) ** 1.6
    strahl = np.clip((_rauschen(73 + b, n, 48, 2) + 0.35 * _rauschen(75 + b, n, 150, 5) - 0.66) * 3.2, 0, 1)
    nass = strahl * np.clip((y - (0.47 - laenge)) / (0.6 * laenge), 0, 1) * (y < 0.475) * (0.45 + 0.55 * _rauschen(77 + b, n, 60, 40))
    saum = np.clip((y - 0.418) / 0.045, 0, 1) * (y < 0.475) * (0.25 + 0.75 * _rauschen(79 + b, n, 30, 30))
    d2 = np.clip(nass * (0.62 + 0.07 * st) + saum * 0.38, 0, 0.75)
    a = a * (1 - d2[..., None]) + np.array([50, 46, 38], np.float32) * d2[..., None]
    gruen = np.clip((_rauschen(81 + b, n, 11, 11) + 0.6 * _rauschen(83 + b, n, 60, 60) - 0.72) * 2.4, 0, 1) * np.clip(1 - y / (0.13 + 0.05 * st), 0, 1) ** 0.6
    a = a * (1 - 0.5 * gruen[..., None]) + np.array([72, 86, 44], np.float32) * 0.5 * gruen[..., None]
    # Laeufer unter der Tropfkante: einzelne scharfe Fahnen (dunkler Schmutz mit hellem Zinkabtrag daneben)
    u = (np.arange(n) + 0.5)[None, :] / n; rl = np.random.default_rng(91 + b)
    for _ in range(9 + 2 * st):
        cx = rl.uniform(0.02, 0.98); br = rl.uniform(0.004, 0.012); ln = rl.uniform(0.09, 0.30)
        d = np.abs((u - cx - 0.006 * (_rauschen(93, n, 3, 30) - 0.5) * 2 + 0.5) % 1.0 - 0.5)
        t = np.clip((0.466 - y) / ln, 0, 1)
        f = np.clip(1 - d / (br * (1 - 0.6 * t)), 0, 1) * (1 - t) ** 0.7 * (y < 0.475)
        a = a * (1 - 0.6 * f[..., None]) + np.array([46, 42, 34], np.float32) * 0.6 * f[..., None]
        h = np.clip(1 - np.abs(d - br * 1.5) / (br * 0.6), 0, 1) * (1 - t) ** 1.5 * (y < 0.475) * 0.3
        a = a * (1 - h[..., None]) + np.array([200, 200, 192], np.float32) * h[..., None]
    if st:
        alge = np.clip((_rauschen(31 + b, n, 14, 14) - 0.5) * 2.5, 0, 1) * np.clip(1 - y / 0.3, 0, 1) * 0.25 * st
        a = a * (1 - alge[..., None]) + np.array([74, 84, 48], np.float32) * alge[..., None]
        a *= 1 - 0.035 * st
    _M[key] = _mat("Beton_Ortbeton", a, nm, np.clip(rau + 25 * schmutz, 0, 250), 0.0, 1.0, n, qa=76, qn=68)
    return _M[key]


def bruch():
    return BR.beton()


def blech(st, falz=False):
    """Anthrazitblech; Kratzer nur als feine Rillen (Normalkarte, leicht dunkler), ab verwittert Staub und wenig Rost."""
    key = ("blech", st, falz)
    if key in _M: return _M[key]
    n = 512
    if "blech_alt" not in _M: _M["blech_alt"] = _wie_alt("Metal063", "Blech_Anthrazit", n, 42)
    a, nm = _M["blech_alt"]
    rng = np.random.default_rng(43 + st); kr = np.zeros((n, n), np.float32)
    for _ in range(12 + 12 * st):
        x, yy = rng.integers(0, n, 2); w = rng.uniform(-0.5, 0.5); t = rng.uniform(0.45, 1.0); L = int(rng.integers(8, 55))
        for k in range(L): kr[int(yy + k * w) % n, (x + k) % n] = t * math.sin(math.pi * (k + 1) / (L + 1)) ** 0.4
    h = -ndi.gaussian_filter(kr, 0.6, mode="wrap")
    nm = nm.copy()
    nm[..., 0] = np.clip(nm[..., 0] - (np.roll(h, -1, 1) - np.roll(h, 1, 1)) * 65, 0, 255)
    nm[..., 1] = np.clip(nm[..., 1] + (np.roll(h, -1, 0) - np.roll(h, 1, 0)) * 65, 0, 255)
    a = a * (1 - 0.16 * kr[..., None])
    staub = np.clip((_rauschen(41, n, 7, 7) - 0.42) * 1.8, 0, 1) * (0.05 + 0.13 * st)
    a = a * (1 - staub[..., None]) + np.array([132, 124, 104], np.float32) * staub[..., None]
    streif = np.clip((_rauschen(51, n, 44, 9) + 0.45 * _rauschen(52, n, 150, 26) - 0.78) * 2.2, 0, 1) * (0.2 + 0.8 * _rauschen(53, n, 8, 8))
    wolke = np.clip((_rauschen(54, n, 6, 6) + 0.55 * _rauschen(55, n, 38, 38) - 0.78) * 2.2, 0, 1) * (0.5 + 0.5 * _rauschen(56, n, 200, 200))
    pat = np.clip(0.34 * streif + 0.34 * wolke + 0.06 * _rauschen(57, n, 140, 140), 0, 0.55)
    a = a * (1 - pat[..., None]) + np.array([168, 173, 175], np.float32) * pat[..., None]
    # Zinkblume (Kristallfelder) und leichter Glanz der Verzinkung; Farbton bleibt Anthrazit
    pkt = np.random.default_rng(59).uniform(0, n, (420, 2)); yy_, xx_ = np.mgrid[0:n, 0:n]
    from scipy.spatial import cKDTree
    q = np.stack([(xx_ + 14 * (_rauschen(58, n, 30, 30) - 0.5)) % n, (yy_ + 14 * (_rauschen(60, n, 30, 30) - 0.5)) % n], -1).reshape(-1, 2)
    zelle = cKDTree(pkt, boxsize=n).query(q)[1].reshape(n, n)
    blume = np.random.default_rng(62).uniform(-1, 1, 420)[zelle]
    a = a * (1 + 0.055 * blume)[..., None]
    ro = 88 + 14 * blume + 80 * staub / 0.3 + 14 * st + 25 * kr + 80 * pat
    me = (150.0 - 18 * st) * (1 - 0.55 * pat)
    if st >= 1:
        rost = np.clip((_rauschen(47, n, 96, 96) - (0.93 - 0.035 * st)) * 6, 0, 1) * 0.65
        a = a * (1 - rost[..., None]) + np.array([92, 54, 32], np.float32) * rost[..., None]; ro = ro + 90 * rost; me = me * (1 - rost)
    if falz: a = a * 1.09; ro = ro - 8                                   # Falz: eigener Zuschnitt, minimal heller
    _M[key] = _mat("Blech_Falz" if falz else "Blech_Anthrazit", a, nm, np.clip(ro, 0, 250), me, 1.0, n)
    return _M[key]


def bahn():
    """Bitumenbahn: dunkelgrau, koernig, unten angestaubt."""
    if "bahn" not in _M:
        n = 256; korn = _rauschen(61, n, 128, 128); y = 1 - (np.arange(n) + 0.5)[:, None] / n
        a = np.array([52, 50, 47], np.float32) * (1 + (korn - 0.5) * 0.5)[..., None]
        st = np.clip(1 - y / 0.04, 0, 1) * (0.35 + 0.5 * _rauschen(63, n, 20, 20))
        a = a * (1 - st[..., None]) + np.array([104, 94, 74], np.float32) * st[..., None]
        _M["bahn"] = _mat("Dichtung_Gummi", a, np.tile(np.array([128, 128, 255], np.float32), (n, n, 1)), np.full((n, n), 225.0), 0.0, 1.0, n)
    return _M["bahn"]


def silikon():
    if "sil" not in _M:
        n = 256; w = np.clip((_rauschen(67, n, 40, 40) - 0.45) * 2.2, 0, 1) * 0.6
        a = np.array([138, 136, 130], np.float32) * (1 + (_rauschen(69, n, 120, 120) - 0.5) * 0.12)[..., None]
        a = a * (1 - w[..., None]) + np.array([80, 72, 58], np.float32) * w[..., None]
        _M["sil"] = _mat("Fuge_Silikon", a, np.tile(np.array([128, 128, 255], np.float32), (n, n, 1)), 150 + 70 * w, 0.0, 1.0, n)
    return _M["sil"]


def zink(st):
    """Kappleiste/Schrauben: Zink mit Korn, Kontrast, Farbe und Rauheit wie alt (gleichmaessig metallisch)."""
    key = ("zink", st)
    if key not in _M:
        n = 512
        if "zink_alt" not in _M: _M["zink_alt"] = _wie_alt("Metal063", "Metall_Zink", n, 61)
        al, nm = _M["zink_alt"]; orm = _alt("Metall_Zink", "orm", n)
        al = al.mean((0, 1)) + (al - al.mean((0, 1))) * 0.7
        ro = orm[..., 1].mean() + (BR.spektrum(orm[..., 1], _scan("Metal063", "Roughness", n, "L"), 63) - orm[..., 1].mean()) * 0.5
        al = al * (1 - 0.07 * st)
        if st:
            d = np.clip((_rauschen(65, n, 9, 9) - 0.6 + 0.05 * st) * 2, 0, 1) * 0.12 * st
            al = al * (1 - d[..., None]) + np.array([96, 86, 66], np.float32) * d[..., None]
        _M[key] = _mat("Metall_Zink", al, nm, np.clip(ro + 14 * st, 0, 250), float(orm[..., 2].mean()) * (1 - 0.06 * st), 1.0, n)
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


def zieh(R, mat, B, profil, ua=0.0, ub=None, schritt=9.0, verform=None, deckel=(True, True), riss=(0, 0)):
    """Zieht ein Profil entlang der Achse von ua bis ub. verform(u, s, y) -> (s, y). riss[k] != 0: Ende k ist ausgerissen (Saat)."""
    ub = B.L if ub is None else ub
    aussen_n = 0
    if riss[0] or riss[1]:                                              # Profilkanten fein teilen, damit der Riss zackig laeuft
        neu = []
        grenz = len(profil) - len(BL_INNEN)
        for k, p in enumerate(profil):
            if k == grenz: aussen_n = len(neu)
            q = profil[(k + 1) % len(profil)]; m = max(1, int(math.ceil(math.dist(p, q) / 0.018)))
            neu += [(p[0] + (q[0] - p[0]) * j / m, p[1] + (q[1] - p[1]) * j / m) for j in range(m)]
        profil = neu
    vf = verform or (lambda u, s, y: (s, y))
    area = sum(profil[k][0] * profil[(k + 1) % len(profil)][1] - profil[(k + 1) % len(profil)][0] * profil[k][1] for k in range(len(profil)))
    dreh_ = 1 if area > 0 else -1
    teile = [i for i in range(len(B.seg)) if stationen(B, i, ua, ub, schritt)]

    def punkt(i, u, pt):
        for k, ende in enumerate((ua, ub)):
            if riss[k] and abs(u - ende) < 1e-6:
                v = BR.rausch3((pt[0], pt[1], riss[k] * 0.31), 0.05)[0] * 0.022 + BR.rausch3((pt[0], pt[1], riss[k]), 0.017)[1] * 0.006
                u = u + float(v)
        return B.pos(i, u, *vf(u, *pt))

    for i in teile:
        us = stationen(B, i, ua, ub, schritt); n = B.seg[i][5]
        for a, b in zip(us, us[1:]):
            for k, p in enumerate(profil):
                q = profil[(k + 1) % len(profil)]
                hs, hy = (q[1] - p[1]) * dreh_, -(q[0] - p[0]) * dreh_
                hint = n * hs + np.array([0.0, hy, 0.0])
                P = [punkt(i, u, pt) for u, pt in ((a, p), (b, p), (b, q), (a, q))]
                for tri in ((0, 1, 2), (0, 2, 3)):
                    R.tri(mat, *[P[j] for j in tri], hint=hint)
    for an, i, u, sign in ((deckel[0], teile[0], max(ua, 0.0), -1), (deckel[1], teile[-1], min(ub, B.L), 1)):
        if not an: continue
        t = B.seg[i][4]
        if riss[0 if sign < 0 else 1]:                                  # Rissflanke: Band zwischen Aussen- und Innenhaut (kein Faecher)
            A = list(range(aussen_n)); I_ = list(range(aussen_n, len(profil)))[::-1]; a = b = 0
            while a < len(A) - 1 or b < len(I_) - 1:
                weiter_a = b >= len(I_) - 1 or (a < len(A) - 1 and (a + 1) / (len(A) - 1) <= (b + 1) / (len(I_) - 1))
                drei = (A[a], A[a + 1] if weiter_a else I_[b + 1], I_[b])
                R.tri(mat, *[punkt(i, u, profil[j]) for j in drei], hint=t * sign)
                if weiter_a: a += 1
                else: b += 1
            continue
        for tri in _ohren(profil):
            R.tri(mat, *[punkt(i, u, profil[j]) for j in tri], hint=t * sign)


def putzkoerper(R, B, MP, st, uc, wb, w, ecke):
    """Aufkantung mit Schaden: Abplatzer mit gerundetem Rand (beschaedigt/zerstoert), ab zerstoert ausgebrochene Krone."""
    MB = bruch()
    tief = 0.19 if ecke else 0.25

    def dep(u):
        return tief * min(1.0, 1.6 * _glocke(u, uc, w * 0.95)) if st == 3 else 0.0

    def decke(u, s):                                                    # so tief wie das Blech darueber heruntergebogen ist
        if st == 2: return 0.066 * _glocke(u, uc, 0.21)
        d = min(u - (uc - 0.27), (uc + 0.27) - u)              # linear: Klappen knicken 9-12 cm vor dem Riss ab
        return 0.085 * min(1.0, max(0.0, d / 0.13))

    def krone(u, s):
        oben_ = min(0.525, 0.552 - decke(u, s))
        d = dep(u)
        if st == 2 or not d: return oben_
        return max(0.14, min(oben_, 0.525 - d * (0.95 + 0.35 * BR.rau2(u, 0.3 + s, 1.7)) - 0.012 * BR.rau2(u * 2.5, s, 4.0) * min(1.0, d / 0.05)))

    lo, hi = uc - 0.27, uc + 0.27
    fein = 0.018
    vor = BR.fleck(uc + 0.05, 0.29, 0.13 + 0.03 * (st - 2), 0.105, 1.0)
    hin = BR.fleck(uc - 0.09, 0.33, 0.12 + 0.02 * (st - 2), 0.095, 2.0)
    klein = BR.fleck(uc - 0.11, 0.15, 0.045, 0.035, 3.0)
    for i in range(len(B.seg)):
        u0, u1, _, _, t, n = B.seg[i]
        us = stationen(B, i, u0, u1, (lo, hi, fein))
        ts = np.linspace(0, 1, 31)
        for sg, feld in ((1, lambda u, y: min(vor(u, y), klein(u, y)) if 0.05 < u < B.L - 0.05 else 1.0),
                         (-1, lambda u, y: hin(u, y) if 0.05 < u < B.L - 0.05 else 1.0)):
            s = 0.14 * sg
            BR.flaeche(R, lambda u, t_, s=s, i=i: B.pos(i, u, s, 0.009 + t_ * (krone(u, s) - 0.009)), n * sg, us, ts,
                       lambda u, t_, s=s: (u, 0.009 + t_ * (krone(u, s) - 0.009)), feld, MP, lambda a, y: (a * MP.uv, -y * MP.uv),
                       MB, lambda a, y: (a * 2.0, -y * 2.0), seed=sg)
        for a, b in zip(us, us[1:]):                                    # Fuss: Fasen und Unterseite
            for p, q, hint in (((0.14, 0.009), (0.132, 0.0), n - np.array([0, 1.0, 0])), ((0.132, 0.0), (-0.132, 0.0), np.array([0, -1.0, 0])),
                               ((-0.132, 0.0), (-0.14, 0.009), -n - np.array([0, 1.0, 0]))):
                R.quad(MP, B.pos(i, a, *p), B.pos(i, b, *p), B.pos(i, b, *q), B.pos(i, a, *q), hint=hint)
        # Krone: Profil oben, im Ausbruch raue Bruchflaeche quer durch die Wand
        ss = [0.14, 0.1335] + list(np.linspace(0.127, -0.127, 17)) + [-0.1335, -0.14]

        def oben(u, s):
            tf, tb = krone(u, 0.14), krone(u, -0.14); fr = (0.14 - s) / 0.28
            prof = float(np.interp(s, [-0.14, -0.127, 0.127, 0.14], [0.525, 0.5537, 0.5627, 0.525]))
            m = min(1.0, dep(u) / 0.035)
            rauh = (0.02 * BR.rau2(u * 1.4, s * 1.4, 6.0) + 0.009 * BR.rau2(u * 4, s * 4, 8.0)) * m * math.sin(math.pi * fr) ** 0.6
            y = tf + (tb - tf) * fr + (prof - 0.525) * (1 - m) + rauh
            return B.pos(i, u, s, min(y, prof - decke(u, s)))
        for a, b in zip(us, us[1:]):
            mat = MB if dep((a + b) / 2) > 0.012 else MP
            for p, q in zip(ss, ss[1:]):
                P = [oben(a, p), oben(b, p), oben(b, q), oben(a, q)]
                R.quad(mat, *P, hint=np.array([0, 1.0, 0]) + n * (p + q) * 1.5)
    for i, u, sg in ((0, 0.0, -1), (len(B.seg) - 1, B.L, 1)):
        for tri in _ohren(PUTZ):
            R.tri(MP, *[B.pos(i, u, *PUTZ[j]) for j in tri], hint=B.seg[i][4] * sg)


def _duenn(dicke=0.0025):
    """Aussenprofil fein geteilt und sein um 'dicke' nach innen versetzter Zwilling (gleiche Punktzahl)."""
    pts = []
    for p, q in zip(BL_AUSSEN, BL_AUSSEN[1:]):
        m = max(1, int(math.ceil(math.dist(p, q) / 0.012)))
        pts += [(p[0] + (q[0] - p[0]) * j / m, p[1] + (q[1] - p[1]) * j / m) for j in range(m)]
    pts.append(BL_AUSSEN[-1]); inn = []
    for k, (s, y) in enumerate(pts):
        a, b = pts[max(k - 1, 0)], pts[min(k + 1, len(pts) - 1)]
        dx, dy = b[1] - a[1], a[0] - b[0]; l = math.hypot(dx, dy) or 1.0
        inn.append((s - dicke * dx / l, y - dicke * dy / l))
    return pts, inn


def _knick(p, linie, winkel, richtung):
    """Starrer Knick: Punkte (u, y, s) jenseits der Linie u = u0 + k*s (in Richtung 'richtung' = Rissseite) drehen um diese
    Linie in Hoehe 0,575; winkel > 0 = nach unten."""
    u0, k = linie
    if (p[0] - (u0 + k * p[2])) * richtung <= 0: return p
    a = np.array([k, 0.0, 1.0]); a /= np.linalg.norm(a); o = np.array([u0, 0.575, 0.0])
    quer = np.array([1.0, 0.0, -k]) * richtung
    w = math.radians(winkel) * (1 if np.cross(a, quer)[1] < 0 else -1)
    r = p - o
    return o + r * math.cos(w) + np.cross(a, r) * math.sin(w) + a * float(a @ r) * (1 - math.cos(w))


def klappen(R, MB, MF, B, luecke, falzseite, v):
    """Zerrissene Abdeckung: links und rechts der Luecke je eine Klappe mit zwei scharfen Knicken (Ecke hochgebogen)."""
    aus, inn = _duenn()
    bogen = [0.0]
    for p, q in zip(aus, aus[1:]): bogen.append(bogen[-1] + math.dist(p, q))
    saat = sum(map(ord, v))
    for seite, (start, riss_u, r) in enumerate(((0.0, luecke[0], 1), (B.L, luecke[1], -1))):
        if (riss_u - start) * r < 0.03: continue
        am_falz = falzseite == seite
        laenge = (riss_u - start) * r
        d1 = min(0.11 if seite == 0 else 0.13, laenge * 0.85)
        k1 = (riss_u - r * d1, 0.28 * r if seite == 0 else -0.22 * r)
        k2 = (riss_u - r * min(0.04, laenge * 0.4) - r * 0.03, (1.0 if seite == 0 else -0.8) * r)

        def ende(j):
            if am_falz:                                            # gerade am Falz abgerissen, eine Ecke reisst schraeg aus
                z = 0.004 * BR.zack(saat + 5, bogen[j], 0.018) - max(0.0, 0.07 - abs(bogen[j] - 0.10)) * 1.1
            else:
                z = 0.024 * BR.zack(saat + 11 + seite, bogen[j], 0.026) + 0.007 * BR.zack(saat + 17, bogen[j], 0.009)
                z -= max(0.0, 0.075 - 2.6 * abs(bogen[j] - 0.27))            # tiefer Schlitz
            return riss_u + r * z

        def punkt(u, pt):
            p = np.array([u, pt[1], pt[0]])
            if not am_falz: p = _knick(p, k2, -34.0, r)
            p = _knick(p, k1, 27.0 if seite == 0 else 31.0, r)
            u_, y_, s_ = p; u_ = min(B.L, max(0.0, u_)); s_ = min(0.194, max(-0.194, s_))
            i = B.segment(u_); return B.pos(i, u_, s_, y_)

        def spalten(j):
            e = ende(j); s = aus[j][0]
            fest = [start] + [x for x in (B.seg[0][1],) if len(B.seg) > 1 and (x - start) * r > 0 and (riss_u - r * 0.2 - x) * r > 0]
            c1 = k1[0] + k1[1] * s; c2 = k2[0] + k2[1] * s
            letzte = fest[-1]
            c1 = letzte + r * min(max((c1 - letzte) * r, 0.002), max((e - letzte) * r - 0.004, 0.003))
            c2 = c1 + r * min(max((c2 - c1) * r, 0.001), max((e - c1) * r - 0.002, 0.002))
            out = list(fest)
            for a, b, m in ((letzte, c1, 1), (c1, c2, 3), (c2, e, 3)):
                out += [a + (b - a) * t / m for t in range(1, m + 1)]
            return out

        U = [spalten(j) for j in range(len(aus))]
        Pa = [[punkt(u, aus[j]) for u in U[j]] for j in range(len(aus))]
        Pi = [[punkt(u, inn[j]) for u in U[j]] for j in range(len(aus))]

        def viereck(mat, a, b, c, d, hint):
            R.tri(mat, a, b, c, hint=hint); R.tri(mat, a, c, d, hint=hint)

        nu = len(U[0])
        for j in range(len(aus) - 1):
            p, q = aus[j], aus[j + 1]
            hint = B.seg[0][5] * (q[1] - p[1]) + np.array([0.0, -(q[0] - p[0]), 0.0])
            for c in range(nu - 1):
                h = hint
                if len(B.seg) > 1 and min(U[j][c], U[j + 1][c]) >= B.seg[0][1] - 0.2:
                    h = B.seg[B.segment((U[j][c] + U[j][c + 1]) / 2)][5] * (q[1] - p[1]) + np.array([0.0, -(q[0] - p[0]), 0.0])
                viereck(MB, Pa[j][c], Pa[j][c + 1], Pa[j + 1][c + 1], Pa[j + 1][c], h)
                viereck(MB, Pi[j][c], Pi[j][c + 1], Pi[j + 1][c + 1], Pi[j + 1][c], -h)
            t = B.seg[0][4] * r
            viereck(MF, Pa[j][-1], Pa[j + 1][-1], Pi[j + 1][-1], Pi[j][-1], t)        # blanke Risskante
            viereck(MB, Pa[j][0], Pa[j + 1][0], Pi[j + 1][0], Pi[j][0], -t)
            if am_falz:                                            # aufgerissener Stehfalz an der Kante
                hoch = np.array([0.0, 0.005, 0.0]) + B.seg[0][5] * (0.004 * (aus[j][0] > 0.17) - 0.004 * (aus[j][0] < -0.17))
                hoch1 = np.array([0.0, 0.005, 0.0]) + B.seg[0][5] * (0.004 * (aus[j + 1][0] > 0.17) - 0.004 * (aus[j + 1][0] < -0.17))
                a, b = Pa[j][-1], Pa[j + 1][-1]; a0, b0 = Pa[j][-2], Pa[j + 1][-2]
                A, C = a + (a0 - a) * 0.25, b + (b0 - b) * 0.25
                for h_ in (t, -t): viereck(MF, a, b, b + hoch1, a + hoch, h_)
                viereck(MF, a + hoch, b + hoch1, C, A, np.array([0, 1.0, 0]) - t)
        for j in (0, len(aus) - 1):                                # Laengskanten an den Tropfkanten
            for c in range(nu - 1):
                viereck(MB, Pa[j][c], Pa[j][c + 1], Pi[j][c + 1], Pi[j][c], np.array([0.0, -1.0, 0.0]))


def schraube(R, mat_z, p, richtung):
    d = np.asarray(richtung, float)
    R.tube(gummi(), p, p + d * 0.0022, 0.0068, segs=12, col=False)
    R.tube(mat_z, p + d * 0.0022, p + d * 0.0062, 0.0046, segs=8, col=False)


def _glocke(u, uc, w):
    x = abs(u - uc) / w
    return 0.0 if x >= 1 else (1 - x * x) ** 2


# ------------------------------------------------------------------ Block
F = Familie("ls_block_attika", varianten=list(PFADE), groessen=["1x1"], lagen=(), tiefe=0.39,
            quellen=["ambientCG CC0: Plaster001, Metal063, Concrete034, Granite002A"])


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
    if st >= 2: putzkoerper(R, B, MP, st, uc, wb, w, ecke)
    else: zieh(R, MP, B, PUTZ)

    # Abdeckblech
    dz = rng.uniform(0.9, 1.1)

    def v_blech(u, s, y):
        if st == 2:
            y -= 0.036 * dz * max(0.0, 1 - abs(u - uc - 0.22 * s) / (0.11 if u < uc + 0.22 * s else 0.075)) * (1.0 if s > 0 else 0.5)   # gerade Knicke
            y -= 0.013 * max(0.0, 1 - abs(u - uc - 0.07 + 0.45 * s) / 0.03) * (1.0 if s > -0.02 else 0.0)                 # zweite Knickfalte
        return s, y

    uj = {"gerade": 0.76, "gerade_b": 0.24, "ende_links": 0.58, "ende_rechts": 0.13}.get(v)
    luecke = None
    if st == 3:                                                 # Riss: eine Seite am Falz, die andere ausgefranst
        uj_ = uj or 0.0
        luecke = {"gerade": (uc - 0.16, uj_ - 0.035), "gerade_b": (uj_ + 0.035, uc + 0.16),
                  "ende_links": (uc - 0.12, uj_ - 0.05), "ende_rechts": (uj_ + 0.06, uc + 0.12)}.get(v, (uc - 0.11, uc + 0.10))
        klappen(R, MB, blech(st, True), B, luecke, {"gerade": 1, "gerade_b": 0, "ende_links": 1, "ende_rechts": 0}.get(v), v)
    else:
        zieh(R, MB, B, BLECH, schritt=(uc - 0.24, uc + 0.24, 0.015) if st >= 2 else 9.0, verform=v_blech if st >= 2 else None)

    MF = blech(st, True)

    def falz(i, um, du, hub, schritt_v=False, dunkel=False):
        """Erhabener Blechstreifen mit geschlossenen Flanken auf der Aussenhaut: du = Versatz entlang der Achse, hub = Hoehe je Versatz
        (Raender 0,4 mm eingelassen, damit kein Spalt bleibt); die Enden an den Tropfkanten sind geschlossen."""
        O = BL_AUSSEN; n = B.seg[i][5]; u0, u1 = B.seg[i][0], B.seg[i][1]; fm = gummi() if dunkel else MF

        def P(u, k_, h):
            s, y = O[k_]
            (ax, ay), (cx, cy) = O[max(k_ - 1, 0)], O[min(k_ + 1, len(O) - 1)]        # Profilnormale (nach aussen)
            dx, dy = cy - ay, ax - cx; l = math.hypot(dx, dy)
            s2, y2 = v_blech(u, s + h * dx / l, y + h * dy / l)
            return B.pos(i, min(max(u, u0), u1), s2, y2)
        for (da, ha), (db, hb) in zip(zip(du, hub), zip(du[1:], hub[1:])):
            a_, b_ = um + da, um + db
            for k_ in range(len(O) - 1):
                s, y = O[k_]; q = O[k_ + 1]
                hint = n * (q[1] - y) + np.array([0.0, -(q[0] - s), 0.0])        # Profilnormale nach aussen (Profil laeuft von + nach -)
                R.quad(fm, P(a_, k_, ha), P(b_, k_, hb), P(b_, k_ + 1, hb), P(a_, k_ + 1, ha), hint=hint)
            for k_, sg in ((0, -1), (len(O) - 1, 1)):
                R.quad(fm, P(a_, k_, -0.0004), P(b_, k_, -0.0004), P(b_, k_, hb), P(a_, k_, ha), hint=np.array([0.0, -1.0, 0.0]))

    if ecke:                                                    # Gehrung: ein feiner Falz (2,8 mm) ueber die Diagonale, ohne Fuge
        c0 = B.seg[0][1]
        falz(0, c0, (-0.009, -0.005, 0.0), (-0.0004, 0.0021, 0.0028))
        falz(1, c0, (0.0, 0.005, 0.009), (0.0028, 0.0021, -0.0004))
    elif st < 3 and v != "gerade_b":                            # Stoss alle 2 m: gerade_b bleibt ohne Stehfalz (Wechsel gerade / gerade_b)
        # Stoss: Lasche + stehender Falz + dunkle Schattenfuge
        falz(0, uj, (-0.022, -0.020, -0.006, -0.004, 0.004, 0.006, 0.020, 0.022), (-0.0004, 0.0016, 0.002, 0.0095, 0.0095, 0.002, 0.0016, -0.0004))
        falz(0, uj + 0.0255, (-0.0025, 0.0, 0.0025), (-0.0002, 0.0007, -0.0002), dunkel=True)
    if not ecke:                                                # Haftbuegel: Blechlaschen um beide Tropfkanten
        for u in sorted({uj, {"gerade": 0.24, "gerade_b": 0.70, "ende_links": 0.30, "ende_rechts": 0.34}[v]}):
            if luecke and luecke[0] - 0.14 < u < luecke[1] + 0.14: continue
            x = B.pos(0, u, 0, 0)[0]
            for sg in (1, -1):
                za, zb = sorted((sg * 0.1935, sg * 0.1955)); R.box(MZ, x - 0.012, x + 0.012, 0.452, 0.4735, za, zb, ch=0.001, col=False)
                za, zb = sorted((sg * 0.168, sg * 0.1955)); R.box(MZ, x - 0.012, x + 0.012, 0.450, 0.454, za, zb, ch=0.001, col=False)
                R.tube(MZ, (x, 0.468, sg * 0.195), (x, 0.468, sg * 0.1975), 0.0036, segs=8, col=False)

    # Endkappe
    ende = {"ende_links": 0.0, "ende_rechts": B.L}.get(v)
    if ende is not None:
        kappe = BL_AUSSEN
        sg = -1 if ende == 0.0 else 1
        t = B.seg[0][4]; x0 = B.pos(0, ende, 0, 0)
        for tri in _ohren(kappe):                              # beide Seiten: von unten keine Durchsicht in die Kappe
            for d_ in (0.004, -0.004):
                R.tri(MB, *[x0 + t * sg * d_ + B.seg[0][5] * kappe[j][0] + np.array([0, kappe[j][1], 0]) for j in tri], hint=t * sg * d_)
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
    zieh(R, bahn(), B, BAHN, schritt=9.0)
    zieh(R, silikon(), B, SILIKON, schritt=9.0)
    zieh(R, MZ, B, LEISTE, schritt=(uc - 0.22, uc + 0.22, 0.073) if st >= 2 else 9.0, verform=v_leiste if st >= 2 else None)

    # Schrauben: Leiste und Blechschenkel auf der Dachseite
    if ecke: stellen = [(0, 0.13), (1, B.seg[1][0] + 0.37)]
    else: stellen = [(0, 0.16 * B.L), (0, 0.85 * B.L)]
    for j, (i, u) in enumerate(stellen):
        n = B.seg[i][5]
        for s, y, vf in ((-0.160, 0.0955, v_leiste), (-0.1855, 0.497, v_blech)):
            if st >= 2 and j == 1 and y < 0.2: continue                 # Schraube fehlt
            if luecke and y > 0.2 and luecke[0] - 0.02 < u < luecke[1] + 0.02: continue
            s2, y2 = vf(u, s, y)
            schraube(R, MZ, B.pos(i, u, s2, y2), -n)

    if st == 3:
        n = B.seg[0][5]; t = B.seg[0][4]
        for s, l in ((-0.055, 0.13), (0.06, 0.10)):                      # freiliegende, verbogene Bewehrung
            p0 = B.pos(0, uc - 0.12, s, 0.27); p1 = B.pos(0, uc - 0.01, s * 1.1, 0.36); p2 = B.pos(0, uc + l - 0.04, s * 1.6, 0.33 + l * 0.3)
            R.tube(rost(), p0, p1, 0.0065, segs=6, col=False); R.tube(rost(), p1, p2, 0.0065, segs=6, col=False)
        mk = R.mark()
        for s_, du, y, g in ((0.03, -0.05, 0.245, 0.085), (-0.05, 0.05, 0.24, 0.07), (0.01, 0.11, 0.27, 0.05), (0.06, 0.02, 0.22, 0.045)):
            BR.brocken(R, bruch(), rng, B.pos(0, uc + du, s_, y), g, 1)                        # liegen im Ausbruch auf dem Stumpf
        for _ in range(6):                                               # feiner Schutt im Ausbruch
            c = B.pos(0, uc + rng.uniform(-0.07, 0.07), rng.uniform(-0.07, 0.07), rng.uniform(0.2, 0.25))
            BR.brocken(R, bruch(), rng, c, rng.uniform(0.012, 0.03), 1)
    if st >= 2:                                                  # nichts breiter als die Attika selbst
        d = R.prims.get(bruch())
        if d: d["P"] = [(x if ecke else min(0.5, max(-0.5, x)), max(0.0, y), z if ecke else min(0.194, max(-0.194, z))) for x, y, z in d["P"]]

    # Kollision: je Schenkel Wand + Blech (zerstoert: Wand an der Bruchstelle niedriger)
    R.cols.clear()
    for u0, u1, a_, b_, t, n in B.seg:
        for s, y0, y1 in ((0.14, 0.0, 0.33 if st == 3 else 0.542), (0.194, 0.461, 0.582)):
            if st == 3 and y0 > 0.4: continue
            E = np.array([p + n * q for p in (a_, b_) for q in (-s, s)])
            R.cols.append(("box", (E[:, 0].min(), E[:, 0].max(), y0, y1, E[:, 2].min(), E[:, 2].max())))
    glaetten(R, [MB, MF], 20.0)                               # Kantungen und Schadensknicke bleiben hart
    glaetten(R, [MZ], 40.0)
    glaetten(R, [bruch()], 55.0)
    if st >= 2: glaetten(R, [MP], 40.0)
    masse = dict(hoehe_m=0.582, wand_m=0.28, blech_m=0.388, textur_quelle="fab-angeglichen:Plaster001 (Putz), fab-angeglichen:Metal063 (Blech, Zink); cc0:Concrete034+Granite002A (Bruch)")
    return Teil(R, extras=masse)


if __name__ == "__main__":
    raise SystemExit(F.main())
