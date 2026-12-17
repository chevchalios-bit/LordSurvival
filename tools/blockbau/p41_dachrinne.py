# -*- coding: utf-8 -*-
"""Dachrinnen und Fallrohre (27 bestehende IDs ls_block_dachrinne_* / ls_block_fallrohr_*), 4 Zustaende, Master v19 Kap. 04d.
Zink mit Wulst/Falz, Rinnenhalter, Muffen, Rohrschellen; Laub und Schmutz in der Rinne, Laufstreifen, Dellen, Rost nur fein.
Profile und Anschlusslagen sind aus den bisherigen Modellen ausgemessen (nur Masse, keine Geometrie/Texturen uebernommen).
Texturen: Zink aus ambientCG Metal027 (CC0), farblich/statistisch an das Vorbild angeglichen, extern in <ausgabe>/tex; Schlamm ambientCG Ground110 (CC0); Halter/Laub eigene. Keine Fab-/Megascans-Daten.
Aufruf: python p41_dachrinne.py <ausgabe> [--varianten fallrohr_gerade_vollwand,...] [--zustaende heil]"""
import io, json, math, os, struct
import glbbau
import numpy as np
from PIL import Image
from familie import Familie, Teil
from glbbau import Mesh, Mat
import cc0mat as C

UP = np.array([0.0, 1.0, 0.0])
STUFE = {"heil": 0, "verwittert": 1, "beschaedigt": 2, "zerstoert": 3}
_M = {}
LEICHT = False      # Stuecke mit Rinne: sparsame Netze (LOD0 hoechstens ca. 8000 Dreiecke je Meter); Fallrohre bleiben unveraendert
QUELLE = "fab-angeglichen:Metal027 (ambientCG CC0); cc0:Ground110 (Schlamm); Halter/Laub eigen"


# ------------------------------------------------------------------ Texturen
def _jpg(a, n=None, q=82):
    im = Image.fromarray(np.clip(a, 0, 255).astype(np.uint8))
    if n: im = im.resize((n, n), Image.LANCZOS)
    b = io.BytesIO(); im.convert("RGB").save(b, "JPEG", quality=q, optimize=True); return b.getvalue()


def _rauschen(rng, n, fx, fy):
    """Kachelbares Wertrauschen 0..1 mit fx Zellen in u und fy in v."""
    g = rng.random((fy, fx))
    x = np.arange(n) * fx / n; y = np.arange(n) * fy / n
    x0 = x.astype(int); y0 = y.astype(int); tx = x - x0; ty = y - y0
    tx = tx * tx * (3 - 2 * tx); ty = ty * ty * (3 - 2 * ty)
    a = g[np.ix_(y0 % fy, x0 % fx)]; b = g[np.ix_(y0 % fy, (x0 + 1) % fx)]
    c = g[np.ix_((y0 + 1) % fy, x0 % fx)]; d = g[np.ix_((y0 + 1) % fy, (x0 + 1) % fx)]
    return (a * (1 - tx) + b * tx) * (1 - ty[:, None]) + (c * (1 - tx) + d * tx) * ty[:, None]


SCAN = "Metal027"                                              # ambientCG CC0
ZINK_UV = 1.53                                                 # Kachel 0,65 m: Flecken so gross wie beim Vorbild
# Nur Kennzahlen des Vorbilds (keine Pixel): mittlere Farbe, Helligkeits-Perzentile 5/50/95, Rauheit, Metall, Normalen-Streuung
ZELLE_MM = 2.4; ZELLE_STD = 4.2; SCAN_STD = 1.5                  # Zinkblumen: Zellgroesse und Streuung am Vorbild gemessen
ZIEL_FARBE = (140.9, 151.9, 147.9); ZIEL_P = (139.3, 148.3, 157.3); ZIEL_RAU = (117.3, 5.2); ZIEL_METALL = (194.7, 12.3); ZIEL_NORMAL = 2.34


def zinkblumen(n, zellen):
    """Kachelbares Voronoi-Muster: je Zelle ein Zufallswert (Mittel 0, Streuung 1)."""
    rng = np.random.default_rng(47)
    px = rng.random((zellen, zellen)); py = rng.random((zellen, zellen)); wert = rng.standard_normal((zellen, zellen))
    g = (np.arange(n) + 0.5) * zellen / n; X, Y = np.meshgrid(g, g); ix = X.astype(int); iy = Y.astype(int)
    best = np.full((n, n), np.inf); out = np.zeros((n, n))
    for dy in (-1, 0, 1):
        for dx in (-1, 0, 1):
            cx = (ix + dx) % zellen; cy = (iy + dy) % zellen
            d = (X - (ix + dx + px[cy, cx])) ** 2 + (Y - (iy + dy + py[cy, cx])) ** 2
            k = d < best; best[k] = d[k]; out[k] = wert[cy[k], cx[k]]
    return out


def angeglichen():
    """Albedo/Normal/ORM aus dem CC0-Scan, an die Kennzahlen des Vorbilds angeglichen."""
    if "scan" not in _M:
        d = C.ROOT + SCAN + "/" + SCAN + "_1K-JPG_"
        n = 2048
        L = np.asarray(Image.open(d + "Color.jpg").convert("L").resize((n, n), Image.LANCZOS), np.float32)
        blume = zinkblumen(n, int(round(1000.0 / ZINK_UV / ZELLE_MM)))
        wolke = 10.0 * (_rauschen(np.random.default_rng(48), n, 9, 9) - 0.5) + 6.0 * (_rauschen(np.random.default_rng(49), n, 23, 23) - 0.5)
        grund = (L - L.mean()) * (SCAN_STD / float(L.std())) + ZELLE_STD * blume + wolke
        q = np.percentile(grund, [0, 5, 50, 95, 100])
        ziel = (ZIEL_P[0] - 8, ZIEL_P[0], ZIEL_P[1], ZIEL_P[2], ZIEL_P[2] + 8)
        L2 = np.interp(grund, q, ziel)
        farbe = np.array(ZIEL_FARBE, np.float32); farbe = farbe - float(farbe @ (0.299, 0.587, 0.114)) + ZIEL_P[1]
        a = farbe[None, None, :] + (L2 - ZIEL_P[1])[..., None]
        a = a + (np.array(ZIEL_FARBE) - a.mean((0, 1)))
        nm = np.asarray(Image.open(d + "NormalGL.jpg").convert("RGB"), np.float32)
        xy = nm[..., :2] - nm[..., :2].mean((0, 1)); xy = 127.5 + xy * (ZIEL_NORMAL / max(float(xy.std()), 1e-3))
        nrm = np.dstack([np.clip(xy, 0, 255), np.full(nm.shape[:2], 255.0)])
        ro = np.asarray(Image.open(d + "Roughness.jpg").convert("L").resize((n, n), Image.LANCZOS), np.float32)
        ro = ZIEL_RAU[0] + (ro - ro.mean()) * (ZIEL_RAU[1] / max(float(ro.std()), 1e-3)) + 4.0 * blume - 2.2 * wolke
        me = ZIEL_METALL[0] + (L - L.mean()) * (ZIEL_METALL[1] / max(float(L.std()), 1e-3)) + 2.5 * wolke
        orm = np.dstack([np.full(L.shape, 255.0), np.clip(ro, 0, 255), np.clip(me, 0, 255)])
        _M["scan"] = (_jpg(a, q=88), _jpg(nrm, q=92), _jpg(orm, 1024, 85))
    return _M["scan"]


def zink(st, patina=False):
    """Zink aus CC0-Scan; ab verwittert Laeufer/Flecken/feiner Rost darueber (v = Fallrichtung)."""
    key = ("zink", st, patina)
    if key in _M: return _M[key]
    al, nrm, orm = angeglichen()
    if st or patina:
        n = 1024; rng = np.random.default_rng(41)
        a = np.array(Image.open(io.BytesIO(al)).convert("RGB").resize((n, n), Image.LANCZOS), np.float32)
        o = np.array(Image.open(io.BytesIO(orm)).convert("RGB").resize((n, n), Image.LANCZOS), np.float32) / 255.0
        rau = o[..., 1]; metall = o[..., 2]; schmutz = np.array((92, 84, 70), np.float32)
        if st:
            streif = np.clip((_rauschen(rng, n, 58, 2) - 0.55) * 2.6, 0, 1) * (0.35 + 0.65 * _rauschen(rng, n, 20, 3))
            staerke = (0.0, 0.45, 0.62, 0.75)[st]
            a = a * (1 - (streif * staerke)[..., None]) + schmutz * (streif * staerke)[..., None]
            rau = rau + 0.25 * streif; metall = metall - 0.5 * streif * staerke
            fleck = np.clip((_rauschen(rng, n, 9, 9) * 0.65 + _rauschen(rng, n, 28, 28) * 0.35 - (0.62, 0.55, 0.50)[st - 1]) * 3.5, 0, 1)
            a = a * (1 - 0.06 * st) * (1 - 0.45 * fleck[..., None]) + schmutz * 0.45 * fleck[..., None]
            rau = rau + 0.1 * st + 0.2 * fleck; metall = metall - 0.08 * st - 0.3 * fleck
            fein = _rauschen(rng, n, 170, 170); nest = _rauschen(rng, n, 7, 7)        # Rost nur fein, in Nestern
            rost = np.clip((fein - (0.80, 0.74, 0.68)[st - 1]) * 9, 0, 1) * np.clip((nest - (0.60, 0.52, 0.45)[st - 1]) * 4, 0, 1)
            ton = np.array((112, 66, 38), np.float32) * (0.8 + 0.4 * _rauschen(rng, n, 128, 128))[..., None]
            a = a * (1 - rost[..., None]) + ton * rost[..., None]
            rau = rau * (1 - rost) + 0.85 * rost; metall = metall * (1 - rost)
        if patina:                                               # Wasserlaeufer unter dem Ablauf: dunkle Bahnen und helle Kalkraender
            pr = np.random.default_rng(44)
            dunkel = np.clip((_rauschen(pr, n, 52, 2) - 0.50) * 3.0, 0, 1) * (0.5 + 0.5 * _rauschen(pr, n, 26, 5))
            kalk = np.clip((_rauschen(pr, n, 78, 3) - 0.68) * 4.0, 0, 1) * (1 - dunkel)
            a = a * (1 - 0.42 * dunkel[..., None]) + np.array((62, 58, 44), np.float32) * (0.42 * dunkel[..., None])
            a = a * (1 - 0.35 * kalk[..., None]) + np.array((196, 199, 190), np.float32) * (0.35 * kalk[..., None])
            rau = rau + 0.2 * dunkel + 0.25 * kalk; metall = metall * (1 - 0.6 * dunkel) * (1 - 0.6 * kalk)
        al = _jpg(a, q=85)
        orm = _jpg(np.dstack([o[..., 0] * 255, np.clip(rau, 0, 1) * 255, np.clip(metall, 0, 1) * 255]), 512, 85)
    m = Mat(("ls_zink_ablauf%d" if patina else "ls_zink_rinne%d") % st, ("zinkab%d" if patina else "zink%d") % st, custom=(al, nrm, orm), metal=1.0, rough=1.0, uv=ZINK_UV)
    _M[key] = m; return m


def rund_u(anteil, umfang):
    """u fuer Ringe: ganze Kachelzahl je Umlauf, damit an der Naht kein Sprung entsteht (netz multipliziert mit ZINK_UV)."""
    return anteil * max(1, round(umfang * ZINK_UV)) / ZINK_UV


def halterblech(st):
    """Anthrazit beschichteter Flachstahl (Halter, Schellenfuss)."""
    key = ("halter", st)
    if key in _M: return _M[key]
    n = 256; rng = np.random.default_rng(42)
    a = np.array((32, 32, 35), np.float32) * (1 + 0.18 * (_rauschen(rng, n, 24, 24) - 0.5))[..., None]
    rau = 0.5 + 0.1 * st + 0.1 * _rauschen(rng, n, 40, 40); metall = np.full((n, n), 0.05)
    fleck = np.clip((_rauschen(rng, n, 36, 36) * 0.6 + _rauschen(rng, n, 90, 90) * 0.4 - 0.68) * 6, 0, 1) * 0.7       # nur feine runde Poren
    ton = np.array((86, 52, 30), np.float32) * (0.65 + 0.7 * _rauschen(rng, n, 80, 80))[..., None]
    a = a * (1 - fleck[..., None]) + ton * fleck[..., None]; rau = rau + 0.25 * fleck
    if st:
        rost = np.clip((_rauschen(rng, n, 48, 48) * 0.6 + _rauschen(rng, n, 9, 9) * 0.4 - (0.66, 0.60, 0.55)[st - 1]) * 6, 0, 1)
        a = a * (1 - rost[..., None]) + np.array((105, 64, 40), np.float32) * rost[..., None]; rau = rau + 0.25 * rost
    nrm = np.dstack([np.full((n, n), 128.0), np.full((n, n), 128.0), np.full((n, n), 255.0)])
    orm = np.dstack([np.full((n, n), 255.0), np.clip(rau, 0, 1) * 255, metall * 255])
    m = Mat("ls_halter_anthrazit%d" % st, "halter%d" % st, custom=(_jpg(a, 256, 80), _jpg(nrm, 8), _jpg(orm, 64)), metal=1.0, rough=1.0, uv=8.0)
    _M[key] = m; return m


def schlamm():
    if "schlamm" not in _M:
        d = C.ROOT + "Ground110/Ground110_1K-JPG_"
        a = np.asarray(Image.open(d + "Color.jpg").convert("RGB").resize((256, 256), Image.LANCZOS), np.float32) * np.array((0.62, 0.55, 0.45), np.float32)
        nm = np.asarray(Image.open(d + "NormalGL.jpg").convert("RGB"), np.float32)
        orm = np.zeros((32, 32, 3), np.float32); orm[..., 0] = 255; orm[..., 1] = 235
        _M["schlamm"] = Mat("ls_rinnenschlamm", "schlamm", custom=(_jpg(a, q=75), _jpg(nm, 128, 75), _jpg(orm)), metal=1.0, rough=1.0, uv=2.0)
    return _M["schlamm"]


def laub():
    """Vier Blaetter nebeneinander als Masken-Karten (weiche, unregelmaessige Kontur, Stiel, Adern, Flecken)."""
    if "laub" not in _M:
        rng = np.random.default_rng(7); n = 256
        x, y = np.meshgrid((np.arange(n) + 0.5) / n * 2 - 1, (np.arange(n) + 0.5) / n * 2 - 1)
        felder = []
        for i, f in enumerate(((132, 90, 38), (100, 68, 34), (152, 120, 44), (90, 86, 36))):
            rand = 0.6 * np.clip(1 - ((x - 0.05) / 0.85) ** 2, 0, 1) ** (0.75 + 0.12 * i) * (1 - 0.22 * x)
            rand = rand * (1 + 0.07 * np.sin(17 * x + i + 2 * (y > 0)) + 0.18 * (_rauschen(rng, n, 11, 11) - 0.5))
            drin = (np.abs(y - 0.05 * np.sin(2.4 * x + i)) < rand) | ((np.abs(y - 0.05 * np.sin(2.4 * x + i)) < 0.018) & (x > -0.97) & (x < 0))
            ader = np.maximum(np.exp(-(y / 0.022) ** 2), 0.7 * np.exp(-((((x * 3.6 - np.abs(y) * 3.2) % 1) - 0.5) / 0.06) ** 2))
            c = np.array(f, np.float32) * (0.72 + 0.45 * _rauschen(rng, n, 7, 7) + 0.22 * ader)[..., None]
            c = _misch(c, np.clip((_rauschen(rng, n, 22, 22) - 0.7) * 5, 0, 1) * 0.8, (52, 36, 22))
            c = _misch(c, np.clip(1 - (rand - np.abs(y)) / 0.09, 0, 1) * 0.45, (58, 40, 22))
            felder.append(np.dstack([c, drin * 255.0]))
        nrm = np.zeros((8, 8, 3), np.float32) + (128, 128, 255); orm = np.zeros((8, 8, 3), np.float32) + (255, 215, 0)
        m = Mat("ls_herbstlaub", "laub", custom=(_png(np.hstack(felder)), _jpg(nrm), _jpg(orm)), metal=1.0, rough=1.0, alpha="mask"); m.double = True
        _M["laub"] = m
    return _M["laub"]


def _png(a):
    b = io.BytesIO(); Image.fromarray(np.clip(a, 0, 255).astype(np.uint8), "RGBA").save(b, "PNG", optimize=True); return b.getvalue()


def _wert(rng, W, H, breite, hoehe, zelle):
    """Kachelbares Rauschen mit Zellgroesse in Metern auf einer Flaeche breite x hoehe (Bild W x H)."""
    fx = max(1, int(round(breite / zelle))); fy = max(1, int(round(hoehe / zelle)))
    g = rng.random((fy, fx))
    x = np.arange(W) * fx / W; y = np.arange(H) * fy / H
    x0 = x.astype(int); y0 = y.astype(int); tx = x - x0; ty = y - y0
    tx = tx * tx * (3 - 2 * tx); ty = (ty * ty * (3 - 2 * ty))[:, None]
    z = lambda j, i: g[np.ix_((y0 + j) % fy, (x0 + i) % fx)]
    return (z(0, 0) * (1 - tx) + z(0, 1) * tx) * (1 - ty) + (z(1, 0) * (1 - tx) + z(1, 1) * tx) * ty


def _blumen(W, H, breite, hoehe, seed):
    """Zinkblumen (Voronoi) auf einer Flaeche in Metern, kachelbar; je Zelle Wert mit Streuung 1."""
    rng = np.random.default_rng(seed); nx = max(2, int(round(breite / ZELLE_MM * 1000))); ny = max(2, int(round(hoehe / ZELLE_MM * 1000)))
    px = rng.random((ny, nx)); py = rng.random((ny, nx)); wert = rng.standard_normal((ny, nx))
    X, Y = np.meshgrid((np.arange(W) + 0.5) * nx / W, (np.arange(H) + 0.5) * ny / H); ix = X.astype(int); iy = Y.astype(int)
    best = np.full((H, W), np.inf); out = np.zeros((H, W))
    for dy in (-1, 0, 1):
        for dx in (-1, 0, 1):
            cx = (ix + dx) % nx; cy = (iy + dy) % ny
            d = (X - (ix + dx + px[cy, cx])) ** 2 + (Y - (iy + dy + py[cy, cx])) ** 2
            k = d < best; best[k] = d[k]; out[k] = wert[cy[k], cx[k]]
    return out


def _norm(a):
    return (a - a.mean()) / max(float(a.std()), 1e-6)


def _misch(a, maske, farbe):
    return a * (1 - maske[..., None]) + np.array(farbe, np.float32) * maske[..., None]


FLAECHEN = {   # Art: (Bild W, H, Breite m, Hoehe m, Ausgabe W, H)
    "aussen": (2048, 512, 1.0, 0.232, 2048, 512), "innen": (2048, 512, 1.0, 0.225, 2048, 512),
    "wulst": (2048, 128, 1.0, 0.040, 2048, 128), "rohr": (512, 2048, 0.283, 1.0, 512, 2048),
    "kasten": (2048, 512, 1.0, 0.370, 2048, 512),
    "rund": (1024, 1024, 1.0, 1.570, 1024, 1024),
    "rundaussen": (1024, 1024, 1.0, 1.570, 1024, 1024),          # am Ende anhaengen: die Reihenfolge bestimmt den Seed
}


def flaeche(art, st):
    """Eigene Textur je Bauteilflaeche: Zinkblumen, Wolken und Gebrauchsspuren eingebacken (Albedo, Normal, ORM).
    u laeuft laengs der Rinne (1 je Meter) bzw. um das Rohr, v quer zum Profil bzw. am Rohr nach unten (1 je Meter)."""
    key = ("flaeche", art, st)
    if key in _M: return _M[key]
    W, H, bm, hm, aw, ah = FLAECHEN[art]; seed = list(FLAECHEN).index(art) * 10 + 60
    rng = np.random.default_rng(seed)
    n = lambda zelle: _wert(rng, W, H, bm, hm, zelle)
    blume = _blumen(W, H, bm, hm, seed + 1)
    wolke = _norm(n(0.038) + 0.6 * n(0.017) + 0.35 * n(0.008)); gross = _norm(n(0.11))
    korn = n(0.0016) - 0.5
    ws = 4.6 if art == "rohr" else 3.6
    L = 4.2 * blume + ws * wolke + 1.6 * gross + 3.0 * korn
    a = np.array(ZIEL_FARBE, np.float32)[None, None, :] + L[..., None]
    rau = ZIEL_RAU[0] + 4.0 * blume - (9.0 if art == "rohr" else 6.5) * wolke
    metall = ZIEL_METALL[0] + (11.0 if art == "rohr" else 8.0) * _norm(n(0.016) + 0.5 * n(0.007))
    hoehe = np.zeros((H, W))
    u, v = np.meshgrid((np.arange(W) + 0.5) / W, (np.arange(H) + 0.5) / H)
    fein = n(0.004); mittel = n(0.014); grob = n(0.045)

    def patina(mask):                                            # weisslicher Zinkbelag
        nonlocal a, rau, metall
        m = np.clip(mask, 0, 1); a = _misch(a, m, (188, 193, 180)); rau = rau + 75 * m; metall = metall - 110 * m

    def schmutz(mask, farbe=(58, 52, 36)):
        nonlocal a, rau, metall
        m = np.clip(mask, 0, 1); a = _misch(a, m, farbe); rau = rau + 85 * m; metall = metall * (1 - 0.8 * m)

    def laeufer(q, weg, seite):
        """Weissliche Fahnen: q = Abstand entlang der Laufrichtung (0 = Quelle), weg = Laufstrecke in q, seite 0..1 quer."""
        verzug = seite + (mittel - 0.5) * 0.04
        streif = np.interp((verzug % 1.0) * 24, np.arange(25), np.r_[(g := np.random.default_rng(seed + 7).random(24)), g[0]])
        lang = weg * (0.35 + 0.9 * streif)
        return (np.clip((streif - 0.35) * 1.9, 0, 1) * np.clip(1 - q / lang, 0, 1) ** 0.6 * np.clip(q / 0.04 + 0.3, 0, 1) * (q >= 0)
                * np.clip(np.minimum(seite, 1 - seite) * 4, 0, 1) * (0.25 + 1.1 * grob) * (0.55 + 0.9 * fein))

    if art == "aussen":                                          # v: 0 Rueckkante, 1 Vorderkante
        for i, s in enumerate((0.215, 0.5, 0.815)):
            seite = (u - s) / 0.11 + 0.5
            patina(0.78 * laeufer((0.965 - v) * 0.232, 0.085, np.clip(seite, 0, 1)) * (np.abs(seite - 0.5) < 0.5))
        kante = np.clip(1 - np.abs(v - 0.925 - (mittel - 0.5) * 0.05) / 0.06, 0, 1)
        schmutz(kante * (0.25 + 1.0 * grob) * (0.5 + fein) * 0.9)
        schmutz(np.clip((n(0.006) - 0.72) * 4, 0, 1) * np.clip(1 - np.abs(v - 0.55) * 3, 0, 1) * 0.3)           # Tropfspritzer an der Sohle
    elif art == "innen":
        sohle = np.clip(1 - np.abs(v - 0.5 - (mittel - 0.5) * 0.1) / 0.24, 0, 1)
        schmutz(sohle * np.clip(grob * 1.6 + fein * 0.6 - 0.55, 0, 1) * 0.75, (84, 74, 50))                        # angetrockneter Schlamm
        rand = np.clip(1 - np.abs(np.abs(v - 0.5) - 0.2 - (grob - 0.5) * 0.08) / 0.018, 0, 1)
        schmutz(rand * (0.3 + 0.8 * mittel) * 0.5, (70, 62, 44))                                                   # Wasserstandsraender
        schmutz(np.clip((n(0.02) - 0.62) * 4, 0, 1) * sohle * np.clip(fein * 2 - 0.5, 0, 1), (68, 80, 34))        # Moosanflug
    elif art == "wulst":                                         # v = Winkel / 2 pi, unten liegt bei 0,75
        schmutz(np.clip(1 - np.abs(v - 0.76 - (mittel - 0.5) * 0.12) / 0.2, 0, 1) * (0.3 + grob) * (0.45 + fein))
    elif art == "rohr":
        for i, (v0, mitte) in enumerate(((0.012, 0.22), (0.012, 0.8), (0.5, 0.16), (0.5, 0.62))):
            seite = ((u - mitte + 0.5) % 1.0 - 0.5) / 0.3 + 0.5
            patina(0.38 * laeufer(((v - v0) % 1.0) * 1.0, 0.24, np.clip(seite, 0, 1)) * (np.abs(seite - 0.5) < 0.5))
        patina(np.clip((n(0.03) * 0.7 + fein * 0.3 - 0.6) * 2.6, 0, 1) * 0.33)                                     # Ausbluehungen (wolkig)
        schmutz(np.clip((n(0.05) * 0.6 + n(0.012) * 0.4 - 0.58) * 3, 0, 1) * 0.32, (78, 80, 58))                  # gruengraue Flecken
    elif art == "rund":                                          # grosse Rundrinne: v 0/1 = beide Oberkanten, 0,5 = Sohle
        rand_v = np.minimum(v, 1 - v)
        for i, s in enumerate((0.11, 0.36, 0.63, 0.9)):
            seite = (u - s) / 0.13 + 0.5
            schmutz(laeufer(rand_v * 1.57, 0.5, np.clip(seite, 0, 1)) * (np.abs(seite - 0.5) < 0.5) * 0.7, (66, 60, 46))     # Ablauffahnen
        schmutz(np.clip(1 - np.abs(v - 0.5 - (mittel - 0.5) * 0.1) / 0.14, 0, 1) * (0.3 + grob) * (0.5 + fein) * 0.8, (84, 74, 50))
        schmutz(np.clip(1 - rand_v / 0.025, 0, 1) * (0.3 + grob) * 0.7)
    elif art == "rundaussen":                                    # grosse Rinne aussen: Patina-Laeufer von beiden Wulstkanten
        rand_v = np.minimum(v, 1 - v)
        for i, s in enumerate((0.07, 0.19, 0.33, 0.43, 0.6, 0.69, 0.84, 0.94)):         # breite Fahnen statt Strichbuendel
            q = (rand_v - 0.02) * 1.57; lang = 0.26 + 0.12 * (i % 4)
            ab = np.abs((u - s + (grob - 0.5) * 0.016 + 0.5) % 1.0 - 0.5)
            breite = (0.016 + 0.007 * (i % 3)) * (1.0 - 0.6 * np.clip(q / lang, 0, 1))
            fahne = np.clip((1 - ab / breite) * 1.6, 0, 1) * np.clip(1 - q / lang, 0, 1) ** 0.7 * np.clip(q / 0.03 + 0.4, 0, 1) * (0.55 + 0.5 * grob + 0.4 * fein)
            if i % 2: patina(fahne * 0.85)
            else: schmutz(fahne * 0.8, (50, 58, 48))
        schmutz(np.clip(1 - rand_v / 0.05, 0, 1) * (0.3 + grob) * (0.5 + fein) * 0.8)                              # Schmutz unter der Wulst
        schmutz(np.clip(1 - np.abs(v - 0.5 - (mittel - 0.5) * 0.08) / 0.07, 0, 1) * (0.2 + grob) * 0.55)           # Tropfkante an der Sohle
    else:                                                        # Kasten: v entlang des Profils, 0 hinten oben .. 1 vorn oben
        for s in (0.22, 0.78):
            seite = (u - s - 0.02) / 0.09 + 0.5
            patina(0.55 * laeufer((0.97 - v) * 0.37, 0.09, np.clip(seite, 0, 1)) * (np.abs(seite - 0.5) < 0.5))
        schmutz(np.clip(1 - np.abs(v - 0.9 - (mittel - 0.5) * 0.04) / 0.05, 0, 1) * (0.25 + grob) * (0.5 + fein) * 0.8)
        schmutz(np.clip(1 - np.abs(v - 0.5) / 0.18, 0, 1) * np.clip(grob * 1.6 + fein * 0.6 - 0.6, 0, 1) * 0.7, (84, 74, 50))
    if st:                                                       # Verfall wie bei den gekachelten Zinkflaechen
        streif = np.clip((_wert(rng, W, H, bm, hm, 0.011) - 0.55) * 2.6, 0, 1) * (0.35 + 0.65 * n(0.03)); k = (0.0, 0.45, 0.62, 0.75)[st]
        a = _misch(a, streif * k, (92, 84, 70)); rau = rau + 60 * streif; metall = metall - 130 * streif * k
        fleck = np.clip((n(0.07) * 0.65 + n(0.023) * 0.35 - (0.62, 0.55, 0.50)[st - 1]) * 3.5, 0, 1)
        a = _misch(a * (1 - 0.06 * st), 0.45 * fleck, (92, 84, 70)); rau = rau + 25 * st + 50 * fleck; metall = metall - 20 * st - 75 * fleck
        rost = np.clip((n(0.0038) - (0.80, 0.74, 0.68)[st - 1]) * 9, 0, 1) * np.clip((n(0.09) - (0.60, 0.52, 0.45)[st - 1]) * 4, 0, 1)
        a = _misch(a, rost, (112, 66, 38)); rau = rau * (1 - rost) + 215 * rost; metall = metall * (1 - rost)
    if art != "rohr":                                            # Kontrast: dunkle Ablaufbahnen und helle Oxidflecken, je Stufe staerker
        k = (0.55, 0.75, 0.9, 1.0)[st]
        bahn = np.clip((_wert(rng, W, H, bm, hm, 0.028) - 0.52) * 3.2, 0, 1) * (0.35 + 0.65 * _wert(rng, W, H, bm, hm, 0.075)) * (0.6 + 0.6 * fein)
        a = _misch(a, np.clip(bahn * k, 0, 0.82), (50, 46, 36)); rau = rau + 70 * bahn * k; metall = metall * (1 - 0.6 * bahn * k)
        oxid = np.clip((_wert(rng, W, H, bm, hm, 0.05) * 0.7 + mittel * 0.3 - 0.62) * 4.5, 0, 1) * (0.55 + 0.7 * fein)
        patina(oxid * 0.7 * k)
        if st:
            dunkel = np.clip((_wert(rng, W, H, bm, hm, 0.09) * 0.65 + mittel * 0.35 - (0.66, 0.60, 0.56)[st - 1]) * 5, 0, 1)
            a = _misch(a, dunkel * 0.7, (62, 58, 48)); rau = rau + 60 * dunkel; metall = metall * (1 - 0.6 * dunkel)
    if st and art != "rohr":                                     # aus 5 m lesbar: wenige grosse Flecken (dunkel, weisslich, rostbraun)
        gf = lambda z: _wert(rng, W, H, bm, hm, z) * 0.75 + mittel * 0.25
        g1 = np.clip((gf(0.16) - (0.60, 0.56, 0.52)[st - 1]) * 6, 0, 1); a = _misch(a, g1 * 0.72, (50, 47, 40))
        rau = rau + 60 * g1; metall = metall * (1 - 0.6 * g1)
        patina(np.clip((gf(0.22) - 0.62) * 6, 0, 1) * (0.6 + 0.4 * fein) * 0.8)
        g2 = np.clip((gf(0.11) - (0.70, 0.62, 0.57)[st - 1]) * 7, 0, 1) * (0.55 + 0.6 * fein)
        a = _misch(a, np.clip(g2, 0, 0.92), (118, 64, 32)); rau = rau * (1 - g2 * 0.8) + 215 * g2 * 0.8; metall = metall * (1 - g2)
    hoehe = 0.35 * wolke + 0.25 * blume
    gx = np.roll(hoehe, -1, 1) - np.roll(hoehe, 1, 1); gy = np.roll(hoehe, -1, 0) - np.roll(hoehe, 1, 0)
    nrm = np.dstack([128 - gx * 14, 128 + gy * 14, np.full((H, W), 255.0)])
    bild = lambda x, g, q: _jpg_wh(x, g, q)
    orm = np.dstack([np.full((H, W), 255.0), np.clip(rau, 0, 255), np.clip(metall, 0, 255)])
    m = Mat("ls_zink_%s%d" % (art, st), "f_%s%d" % (art, st), custom=(bild(a, (aw, ah), 86), bild(nrm, (aw // 2, ah // 2), 90), bild(orm, (aw // 2, ah // 2), 86)), metal=1.0, rough=1.0, uv=1.0)
    _M[key] = m; return m


def _jpg_wh(a, groesse, q):
    im = Image.fromarray(np.clip(a, 0, 255).astype(np.uint8))
    if im.size != groesse: im = im.resize(groesse, Image.LANCZOS)
    b = io.BytesIO(); im.convert("RGB").save(b, "JPEG", quality=q, optimize=True); return b.getvalue()


def halter_rost(art, st):
    """Halterflaeche mit Rost an den Kanten und um das Schraubenloch, deckend (kein Alpha). art: band | platte."""
    key = ("hrost", art, st)
    if key in _M: return _M[key]
    n = 256; rng = np.random.default_rng(54 + st)
    u, v = np.meshgrid((np.arange(n) + 0.5) / n, (np.arange(n) + 0.5) / n)
    a = np.array((33, 32, 35), np.float32) * (1 + 0.2 * (_rauschen(rng, n, 24, 24) - 0.5))[..., None]
    fein = _rauschen(rng, n, 52, 52); grob = _rauschen(rng, n, 10, 10)
    if art == "band":                                            # u = Bogen (Niet bei 0,8), v quer
        rand = np.clip(1 - np.minimum(v, 1 - v) / 0.17, 0, 1); loch = np.clip(1 - np.hypot((u - 0.8) * 7, (v - 0.5) * 1.3) / 0.6, 0, 1)
    else:
        rand = np.clip(1 - np.minimum(np.minimum(u, 1 - u), np.minimum(v, 1 - v)) / 0.14, 0, 1)
        loch = np.clip(1 - np.abs(np.hypot(u - 0.5, v - 0.5) - 0.14) / 0.14, 0, 1)
    rost = np.clip((np.maximum(rand, loch) * 1.2 + (fein - 0.5) * 1.8 + (grob - 0.5) * 1.6 - 0.64 + 0.08 * st) * 1.8, 0, 1) * 0.92
    a = _misch(a, rost, (0, 0, 0)) + np.array((90, 50, 27), np.float32) * (0.55 + 0.9 * _rauschen(rng, n, 80, 80))[..., None] * rost[..., None]
    orm = np.dstack([np.full((n, n), 255.0), 140 + 75 * rost, 12 + 0 * rost])
    gx = np.roll(rost, -1, 1) - np.roll(rost, 1, 1); gy = np.roll(rost, -1, 0) - np.roll(rost, 1, 0)
    nrm = np.dstack([128 - gx * 60, 128 + gy * 60, np.full((n, n), 255.0)])
    m = Mat("ls_halter_rost_%s%d" % (art, st), "hr_%s%d" % (art, st), custom=(_jpg(a, q=85), _jpg(nrm, 128), _jpg(orm, 128)), metal=1.0, rough=1.0, uv=1.0)
    _M[key] = m; return m


def deckblatt(m, st, ecken, normale, art="platte"):
    """Deckende Flaeche (0,25 mm vor dem Blech) mit Rosttextur; ecken = [[unten links, unten rechts], [oben links, oben rechts]]."""
    netz(m, halter_rost(art, st), np.array(ecken, float), [[(0, 1), (1, 1)], [(0, 0), (1, 0)]], np.array([[normale] * 2] * 2, float))


def sediment_mat():
    if "sediment" not in _M:
        n = 512; rng = np.random.default_rng(53)
        korn = _rauschen(rng, n, 200, 200); klumpen = _rauschen(rng, n, 40, 40); moos = np.clip((_rauschen(rng, n, 14, 14) - 0.60) * 5, 0, 1)
        a = np.array((68, 57, 39), np.float32) * (0.45 + 0.7 * korn + 0.45 * klumpen)[..., None]
        a = _misch(a, moos * np.clip(0.3 + korn, 0, 1), (54, 68, 24))
        a = _misch(a, np.clip((_rauschen(rng, n, 90, 90) - 0.78) * 7, 0, 1), (150, 118, 60))                       # Halm- und Blattkruemel
        h = klumpen * 1.6 + korn * 0.8 + moos * 0.8
        gx = np.roll(h, -1, 1) - np.roll(h, 1, 1); gy = np.roll(h, -1, 0) - np.roll(h, 1, 0)
        nrm = np.dstack([128 - gx * 260, 128 + gy * 260, np.full((n, n), 255.0)])
        orm = np.zeros((8, 8, 3)) + (255, 232, 0)
        _M["sediment"] = Mat("ls_sediment", "sediment", custom=(_jpg(a, q=85), _jpg(nrm, 256), _jpg(orm)), metal=1.0, rough=1.0, uv=1.0)
    return _M["sediment"]


def sediment(m, R, boden_y, halb, frei=(), dick=0.0045, seed=5, raster=(0.022, 9)):
    """Sedimentkoerper mit Hoehe: gewoelbt, unregelmaessig, am Blech hochgezogen; Raender tauchen ins Blech (organische Kontur)."""
    rng = np.random.default_rng(seed)
    S = np.linspace(0.008, R.L - 0.008, max(4, int(R.L / raster[0]))); F = np.linspace(-1, 1, raster[1])
    nz = lambda z: _wert(rng, len(S), len(F), R.L, 2 * halb, z)
    n1 = nz(0.17); n2 = nz(0.05); n3 = nz(0.022)
    P = np.zeros((len(F), len(S), 3))
    for j, f in enumerate(F):
        for i, s in enumerate(S):
            breit = halb * (0.10 + 0.70 * n2[len(F) // 2, i] ** 2.0)
            d = f * breit
            menge = min(max((n1[len(F) // 2, i] - 0.48) * 3.5, 0.0), 1.0)          # stellenweise blankes Blech
            h = dick * menge * max(1.0 - abs(f) ** 2.5 + (n3[j, i] - 0.5) * 0.9 + (n2[j, i] - 0.5) * 0.5 - 0.12, 0.0)
            if abs(f) > 0.99 or any(abs(s - f0) < r0 for f0, r0 in frei): h = 0.0
            y = boden_y(d) + (h if h > 0.0002 else -0.0012)
            P[j, i] = R.p(s, d, y)
    UV = [[(s * 6.0, f * halb * 6.0) for s in S] for f in F]
    netz(m, sediment_mat(), P, UV, np.tile(UP, (len(F), len(S), 1)))


def gummi():
    return C.flach((22, 22, 23), "ls_epdm_schwarz", 0.85, 0.0, n=8)


# ------------------------------------------------------------------ Geometrie
def _ableitung(P, achse):
    """Zentrale Differenz; bei geschlossenem Ring ueber die Naht hinweg (sonst Knickkante an der Naht)."""
    g = np.gradient(P, axis=achse)
    Q = np.moveaxis(P, achse, 0)
    if len(Q) > 3 and np.allclose(Q[0], Q[-1], atol=1e-6):
        h = np.moveaxis(g, achse, 0); h[0] = h[-1] = (Q[1] - Q[-2]) / 2
    return g


def bruch_wulst(R):
    """Lochfunktion fuer den Vorderwulst: dort, wo ein Riss bis zur Oberkante geht."""
    return lambda s: any(abs(s - s0 - _zack(yb)) < br * 0.9 for s0, br, ya, yb in R.risse)


def netz(m, mat, P, UV, aussen, maske=None, N=None):
    """Raster P[nv][nu][3] mit glatten Normalen; aussen[nv][nu][3] gibt die Sichtrichtung vor; maske[nv-1][nu-1] False = Loch."""
    P = np.asarray(P, float); nv, nu = P.shape[:2]
    G = np.cross(_ableitung(P, 1), _ableitung(P, 0))
    G /= np.maximum(np.linalg.norm(G, axis=2, keepdims=True), 1e-12)
    flip = float((G * aussen).sum()) < 0
    if N is None: N = -G if flip else G
    else: N = np.asarray(N, float) / np.maximum(np.linalg.norm(N, axis=2, keepdims=True), 1e-12)
    d = m._p(mat); i0 = len(d["P"]); m._bid += 1
    d["P"].extend(map(tuple, P.reshape(-1, 3).tolist())); d["N"].extend(map(tuple, N.reshape(-1, 3).tolist()))
    d["T"].extend(map(tuple, (np.asarray(UV, float) * mat.uv).reshape(-1, 2).tolist()))
    d["C"].extend([m._bid] * (nu * nv)); d["S"].extend([None] * (nu * nv))
    for j in range(nv - 1):
        for i in range(nu - 1):
            if maske is not None and not maske[j][i]: continue
            a = i0 + j * nu + i; b = a + 1; e = a + nu; c = e + 1
            d["I"].extend([a, c, b, a, e, c] if flip else [a, b, c, a, c, e])


def gleich(p): return p


KOL = None                                                        # Sammelnetz Kollision des gerade gebauten Blocks
_KM = None


def kmat():
    global _KM
    if _KM is None: _KM = C.flach((128, 128, 128), "ls_kollision", 1.0, 0.0, n=8)
    return _KM


def kduenn(pfad):
    """Pfad fuer die Kollision ausduennen: Biegungen behalten, lange Geraden zusammenfassen."""
    P = [np.array(p, float) for p in pfad]; out = [P[0]]
    for i in range(1, len(P) - 1):
        a = P[i] - out[-1]; b = P[i + 1] - P[i]
        knick = float(a @ b) / max(np.linalg.norm(a) * np.linalg.norm(b), 1e-12) < math.cos(0.2)
        if knick or np.linalg.norm(a) > 0.24: out.append(P[i])
    return out + [P[-1]]


def schreibe_kollision(datei, netzmesh):
    """Ersetzt im GLB das Quader-Kollisionsnetz durch das Dreiecksnetz der Schale, Knotenname -colonly (Godot: ConcavePolygonShape3D)."""
    b = open(datei, "rb").read(); n = struct.unpack("<I", b[12:16])[0]; j = json.loads(b[20:20 + n]); bin_ = bytearray(b[28 + n:])
    d = netzmesh.prims[kmat()]; P = np.array(d["P"], np.float32); I = np.array(d["I"], np.uint32)
    kn = next(k for k in j["nodes"] if k.get("name", "").endswith(("-col", "-colonly")) and "mesh" in k)
    kn["name"] = kn["name"].rsplit("-", 1)[0] + "-colonly"; j["meshes"][kn["mesh"]]["name"] = kn["name"]
    pr = j["meshes"][kn["mesh"]]["primitives"][0]
    for idx, arr, typ, comp, ziel in ((pr["attributes"]["POSITION"], P, "VEC3", 5126, 34962), (pr["indices"], I, "SCALAR", 5125, 34963)):
        alt = j["bufferViews"][j["accessors"][idx]["bufferView"]]                       # alte Quaderdaten liegen am Ende und werden nicht mehr benutzt
        while len(bin_) % 4: bin_.append(0)
        j["bufferViews"].append(dict(buffer=0, byteOffset=len(bin_), byteLength=arr.nbytes, target=ziel)); bin_.extend(arr.tobytes())
        a = dict(bufferView=len(j["bufferViews"]) - 1, componentType=comp, count=len(arr), type=typ)
        if typ == "VEC3": a["min"] = arr.min(0).tolist(); a["max"] = arr.max(0).tolist()
        alt["byteLength"] = 4; j["accessors"][idx] = a
    while len(bin_) % 4: bin_.append(0)
    j["buffers"][0]["byteLength"] = len(bin_)
    js = json.dumps(j, separators=(",", ":")).encode(); js += b" " * (-len(js) % 4)
    open(datei, "wb").write(struct.pack("<4sII", b"glTF", 2, 28 + len(js) + len(bin_)) + struct.pack("<I4s", len(js), b"JSON") + js
                            + struct.pack("<I4s", len(bin_), b"BIN\0") + bytes(bin_))


class Rinne:
    """Blechprofil (Punkte (d, y): d = quer, + = Vorderseite) entlang gerader Schenkel; Ecken auf Gehrung."""
    def __init__(self, achse, seiten, dicke, form=gleich):
        self.achse = [np.array(p, float) for p in achse]          # Punkte (x, 0, z)
        self.seiten = [np.array(s, float) for s in seiten]        # Vorderrichtung je Schenkel
        self.t = dicke; self.form = form
        self.lang = [float(np.linalg.norm(b - a)) for a, b in zip(self.achse, self.achse[1:])]
        self.L = sum(self.lang)

    def quer(self, k, ende):
        """Quervektor am Anfang (0) / Ende (1) des Schenkels k (Gehrung an Innenpunkten)."""
        n = self.seiten[k]; j = k - 1 if ende == 0 else k + 1
        if 0 <= j < len(self.seiten):
            o = self.seiten[j]; return (n + o) / (1 + float(n @ o))
        return n

    def ort(self, s, d, y):
        k = 0
        while k < len(self.lang) - 1 and s > self.lang[k] + 1e-9: s -= self.lang[k]; k += 1
        f = min(max(s / self.lang[k], 0.0), 1.0)
        a = self.achse[k] + self.quer(k, 0) * d; b = self.achse[k + 1] + self.quer(k, 1) * d
        return a * (1 - f) + b * f + UP * y

    def p(self, s, d, y): return self.form(self.ort(s, d, y))

    def seite(self, s):
        """(Achspunkt, Vorderrichtung) rechtwinklig zum Schenkel an der Stelle s (fuer Halter, auch nahe der Gehrung)."""
        k = 0
        while k < len(self.lang) - 1 and s > self.lang[k] + 1e-9: s -= self.lang[k]; k += 1
        t = (self.achse[k + 1] - self.achse[k]) / self.lang[k]
        return self.achse[k] + t * s, self.seiten[k]

    def stationen(self, k, schritt, extra=()):
        a = sum(self.lang[:k]); b = a + self.lang[k]
        s = list(np.linspace(a, b, max(2, int(math.ceil(self.lang[k] / schritt)) + 1)))
        s += [e for e in extra if a < e < b]
        return sorted(set(round(float(v), 5) for v in s))

    def schale(self, m, mat, profil, glatt=True, schritt=0.05, extra=(), loch=None, flaechen=None):
        """profil = Mittellinie des Blechs [(d, y)]; erzeugt Aussen-, Innenhaut, Kanten und Stirnschnitte."""
        pr = np.array(profil, float)
        def normalen(q):
            e_ = np.diff(q, axis=0); e_ = e_ / np.linalg.norm(e_, axis=1, keepdims=True)
            tg = np.vstack([e_[:1], e_[:-1] + e_[1:], e_[-1:]]); tg /= np.linalg.norm(tg, axis=1, keepdims=True)
            return np.stack([tg[:, 1], -tg[:, 0]], 1)
        nn = normalen(pr)                                         # zeigt nach aussen (Profil laeuft hinten oben -> unten -> vorne oben)
        aus = pr + nn * self.t / 2; inn = pr - nn * self.t / 2
        bog = np.concatenate([[0], np.cumsum(np.linalg.norm(np.diff(pr, axis=0), axis=1))])
        teile = [slice(0, len(pr))] if glatt else [slice(i, i + 2) for i in range(len(pr) - 1)]
        for k in range(len(self.lang)):
            S = self.stationen(k, schritt, extra)
            for haut, vz in ((aus, 1), (inn, -1)):
                for sl in teile:
                    q = haut[sl]; r = nn[sl] if glatt else normalen(pr[sl])
                    P = np.array([[self.p(s, d, y) for s in S] for d, y in q])
                    A = np.array([[self.quer(k, 0) * 0 + self.seiten[k] * nd * vz + UP * ny * vz for s in S] for nd, ny in r])
                    UV = np.array([[(s, b) for s in S] for b in bog[sl]])
                    hm = mat
                    if flaechen:                                  # flaechen = (Mat aussen, Mat innen, u-Versatz)
                        hm = flaechen[0 if vz == 1 else 1]; UV = np.array([[(s + flaechen[2], b / bog[-1]) for s in S] for b in bog[sl]])
                    mk = None
                    if loch:
                        mk = [[not loch(0.5 * (S[i] + S[i + 1]), 0.5 * (q[j] + q[j + 1])) for i in range(len(S) - 1)] for j in range(len(q) - 1)]
                    netz(m, hm, P, UV, A, mk, N=A)
            for e, vz in ((0, -1), (-1, 1)):                      # obere Kanten
                P = np.array([[self.p(s, *aus[e]) for s in S], [self.p(s, *inn[e]) for s in S]])
                netz(m, mat, P, [[(s, 0) for s in S], [(s, self.t) for s in S]], np.tile(UP, (2, len(S), 1)))
        for s, vz, k in ((0.0, -1, 0), (self.L, 1, len(self.lang) - 1)):
            t_ = (self.achse[k + 1] - self.achse[k]); t_ /= np.linalg.norm(t_)
            P = np.array([[self.p(s, *q) for q in aus], [self.p(s, *q) for q in inn]])
            netz(m, mat, P, [[(b, 0) for b in bog], [(b, self.t) for b in bog]], np.tile(t_ * vz, (2, len(pr), 1)))

    def wulst(self, m, mat, d, y, r, segs=None, schritt=0.07, loch=None, uvf=None, extra=()):
        segs = segs or max(6, min(12, int(round(r * 2000))))      # 12 mm Wulst = 12 Segmente, Falze = 6
        for k in range(len(self.lang)):
            S = self.stationen(k, schritt, extra)
            ang = np.linspace(0, 2 * math.pi, segs + 1)
            P = np.array([[self.p(s, d + r * math.cos(a), y + r * math.sin(a)) for s in S] for a in ang])
            A = np.array([[self.seiten[k] * math.cos(a) + UP * math.sin(a) for s in S] for a in ang])
            mk = [[not loch(0.5 * (S[i] + S[i + 1])) for i in range(len(S) - 1)] for _ in range(segs)] if loch else None
            netz(m, mat, P, [[uvf(s, a) if uvf else (s, rund_u(a / (2 * math.pi), 2 * math.pi * r)) for s in S] for a in ang], A, mk)
        for s, vz, k in ((0.0, -1, 0), (self.L, 1, len(self.lang) - 1)):
            c = self.p(s, d, y); t_ = (self.achse[k + 1] - self.achse[k]); t_ = t_ / np.linalg.norm(t_) * vz
            ring = [self.p(s, d + r * math.cos(a), y + r * math.sin(a)) for a in np.linspace(0, 2 * math.pi, segs + 1)]
            for i in range(segs): m.tri(mat, c, ring[i], ring[i + 1], hint=t_)


def rohr(m, mat, pfad, r, t, form=gleich, segs=32, schnitt0=None, schnitt1=None, naht=True, loch=None, kappen=True, abw=None):
    """Rohr mit Wandstaerke entlang pfad [(x,y,z)]. schnitt0/1 = (Achse, Wert): Ende auf diese Ebene schraeg abschneiden."""
    P = np.array(pfad, float)
    e_ = np.diff(P, axis=0); e_ /= np.linalg.norm(e_, axis=1, keepdims=True)
    Tg = np.vstack([e_[:1], e_[:-1] + e_[1:], e_[-1:]]); Tg /= np.linalg.norm(Tg, axis=1, keepdims=True)
    U = []; u = np.array([1.0, 0, 0])
    for tg in Tg:
        u = u - tg * float(u @ tg); u /= np.linalg.norm(u); U.append(u.copy())
    bog = np.concatenate([[0], np.cumsum(np.linalg.norm(np.diff(P, axis=0), axis=1))])
    ang = np.linspace(0, 2 * math.pi, segs + 1) + math.pi / 2

    def punkt(i, a, rr):
        tg = Tg[i]; u = U[i]; v = np.cross(tg, u); q = P[i] + rr * (math.cos(a) * u + math.sin(a) * v)
        sch = schnitt0 if i == 0 else (schnitt1 if i == len(P) - 1 else None)
        if sch: ax, w = sch; q = q + tg * (w - q[ax]) / tg[ax]
        return q
    ringe = {}
    for rr, vz in ((r, 1), (r - t, -1)):
        Q = np.array([[form(punkt(i, a, rr)) for a in ang] for i in range(len(P))])
        A = np.array([[(math.cos(a) * U[i] + math.sin(a) * np.cross(Tg[i], U[i])) * vz for a in ang] for i in range(len(P))])
        mk = None
        if loch: mk = [[not loch(0.5 * (bog[j] + bog[j + 1]), i * 14.0 / segs) for i in range(segs)] for j in range(len(P) - 1)]
        if abw:                                                   # abw = (Mat, v-Funktion(Pfadpunkt, Bogenlaenge))
            netz(m, abw[0], Q, [[((a - math.pi / 2) / (2 * math.pi), abw[1](P[i], bog[i])) for a in ang] for i in range(len(P))], A, mk)
        else:
            netz(m, mat, Q, [[(rund_u((a - math.pi / 2) / (2 * math.pi), 2 * math.pi * r), bog[i]) for a in ang] for i in range(len(P))], A, mk)
        ringe[vz] = Q
    if kappen:
        for i, vz in ((0, -1), (-1, 1)):
            netz(m, mat, np.array([ringe[1][i], ringe[-1][i]]), [[(a * r, 0) for a in ang], [(a * r, t) for a in ang]], np.tile(Tg[i] * vz, (2, segs + 1, 1)))
    if naht:                                                     # Laengsfalz
        a = math.pi * 0.72
        Q = np.array([[form(punkt(i, a + da, r + h)) for i in range(len(P))] for da, h in ((-0.09, 0.0), (-0.03, 0.0011), (0.03, 0.0011), (0.09, 0.0))])
        A = np.array([[math.cos(a) * U[i] + math.sin(a) * np.cross(Tg[i], U[i]) for i in range(len(P))] for _ in range(4)])
        netz(m, mat, Q, [[(j * 0.004, b) for b in bog] for j in range(4)], A)


def drehkoerper(m, mat, x, z, ringe, segs=32, form=gleich):
    """Mantel aus Ringen [(y, r)] um die senkrechte Achse (x, z); weiche Uebergaenge glatt, harte Kante erst ab 50 Grad Knick."""
    if LEICHT: segs = min(segs, 16)
    ang = np.linspace(0, 2 * math.pi, segs + 1)
    Y = np.array(ringe, float)
    e = np.diff(Y, axis=0); ns = np.stack([-e[:, 1], e[:, 0]], 1)          # (radial, hoch) = (dy, -dr)
    ns = np.stack([e[:, 0], -e[:, 1]], 1); ns /= np.maximum(np.linalg.norm(ns, axis=1, keepdims=True), 1e-12)
    weich = lambda i: float(ns[i] @ ns[i + 1]) > math.cos(math.radians(50))
    lauf = 0
    for i in range(len(ns)):
        if i + 1 < len(ns) and weich(i): continue
        seg = ns[lauf:i + 1]; pts = Y[lauf:i + 2]
        pn = np.vstack([seg[:1], seg[:-1] + seg[1:], seg[-1:]]); pn /= np.linalg.norm(pn, axis=1, keepdims=True)
        Q = np.array([[form(np.array([x + rr * math.cos(a), y, z + rr * math.sin(a)])) for a in ang] for y, rr in pts])
        A = np.array([[(math.cos(a) * nr, ny, math.sin(a) * nr) for a in ang] for nr, ny in pn])
        netz(m, mat, Q, [[(rund_u(a / (2 * math.pi), 2 * math.pi * pts[0][1]), y) for a in ang] for y, rr in pts], A, N=A)
        lauf = i + 1


def schlauch(m, mat, pts, r, segs=32):
    """Rundstab entlang pts (Boerdel, Sicken), glatt durchlaufend."""
    P = np.array(pts, float)
    e_ = np.diff(P, axis=0); e_ /= np.linalg.norm(e_, axis=1, keepdims=True)
    Tg = np.vstack([e_[:1], e_[:-1] + e_[1:], e_[-1:]]); Tg /= np.linalg.norm(Tg, axis=1, keepdims=True)
    u = np.cross(Tg[0], np.array([0.3, 0.5, 0.81])); U = []
    for tg in Tg:
        u = u - tg * float(u @ tg); u /= np.linalg.norm(u); U.append(u.copy())
    ang = np.linspace(0, 2 * math.pi, segs + 1)
    A = np.array([[math.cos(a) * U[i] + math.sin(a) * np.cross(Tg[i], U[i]) for a in ang] for i in range(len(P))])
    netz(m, mat, P[:, None, :] + r * A, [[(a * r, i * 0.01) for a in ang] for i in range(len(P))], A)


def stoss(m, mat, R, s, profil, t, flaechen):
    """Stossfalz: 3 cm breite Ueberlappung quer durch die Rinne (aussen und innen)."""
    pr = np.array(profil, float); e_ = np.diff(pr, axis=0); e_ /= np.linalg.norm(e_, axis=1, keepdims=True)
    tg = np.vstack([e_[:1], e_[:-1] + e_[1:], e_[-1:]]); tg /= np.linalg.norm(tg, axis=1, keepdims=True)
    nn = np.stack([tg[:, 1], -tg[:, 0]], 1); n_ = R.seite(s)[1]
    fuge = C.flach((112, 120, 117), "ls_zink_fuge", 0.6, 0.7, n=8)
    for vz in (1, -1):
        def band(mat, lagen, dv):
            P = np.array([[R.p(s + ds, *(q + nk * vz * (t / 2 + 0.0002 + h))) for q, nk in zip(pr, nn)] for ds, h in lagen])
            A = np.array([[n_ * nk[0] * vz + UP * nk[1] * vz for nk in nn]] * len(lagen))
            if mat is fuge: uv = [[(s + ds, i * 0.01) for i in range(len(pr))] for ds, h in lagen]
            else:                                                 # gleiche Flaechentextur wie das Blech, leicht versetzt
                bog = np.concatenate([[0], np.cumsum(np.linalg.norm(np.diff(pr, axis=0), axis=1))])
                uv = [[(s + ds + flaechen[2] + dv, b_ / bog[-1]) for b_ in bog] for ds, h in lagen]
                mat = flaechen[0 if vz == 1 else 1]
            netz(m, mat, P, uv, A, N=A)      # Normalen wie das Blech: keine Glanzkante
        band(mat, [(-0.012, 0.0), (-0.0112, 0.00018), (0.0112, 0.00018), (0.012, 0.0)], 0.022)
        band(fuge, [(0.012, 0.00005), (0.0129, 0.00005)], 0.0)    # feine Schattenfuge an der Blechkante


def abrunden(profil, r=0.006, n=6, stub=0.0012):
    """Blechbiegungen mit Radius statt scharfer Kante (Endpunkte bleiben)."""
    pr = [np.array(p, float) for p in profil]; out = [pr[0]]
    for a, c, e in zip(pr, pr[1:], pr[2:]):
        u = (a - c) / np.linalg.norm(a - c); v = (e - c) / np.linalg.norm(e - c)
        w = math.acos(max(-1.0, min(1.0, float(-u @ v))))
        if w < 0.2: out.append(c); continue
        d = min(r * math.tan(w / 2), 0.4 * np.linalg.norm(a - c), 0.4 * np.linalg.norm(e - c))
        p0 = c + u * d; p1 = c + v * d
        out.append(p0 + u * stub)
        out += [(1 - f) ** 2 * p0 + 2 * f * (1 - f) * c + f * f * p1 for f in np.linspace(0, 1, n + 1)]
        out.append(p1 + v * stub)
    out.append(pr[-1])
    return [tuple(map(float, p)) for i, p in enumerate(out) if i == 0 or np.linalg.norm(p - out[i - 1]) > 1e-5]


def kurve(*teile, n=13):
    """Pfad aus Punkten und Biegungen: ('b', ecke, ende) = quadratische Biegung."""
    out = []
    for t in teile:
        if t[0] == "b":
            a = out[-1]; c = np.array(t[1], float); e = np.array(t[2], float)
            for f in np.linspace(0, 1, n)[1:]: out.append((1 - f) ** 2 * a + 2 * f * (1 - f) * c + f * f * e)
        else:
            p = np.array(t, float)
            if out:                                              # lange Geraden unterteilen (Dellen)
                a = out[-1]; k = max(1, int(np.linalg.norm(p - a) / 0.07))
                out += [a + (p - a) * i / k for i in range(1, k + 1)]
            else: out.append(p)
    return out


def kiste(m, mat, x0, x1, y0, y1, z0, z1, ch=0.0, form=gleich):
    mk = m.mark(); m.box(mat, x0, x1, y0, y1, z0, z1, ch=ch, col=False)
    if form is not gleich:
        for k, d in m.prims.items():
            i0 = mk[0].get(k, 0); d["P"][i0:] = [tuple(form(np.array(p))) for p in d["P"][i0:]]


def schraube(m, st, a, b, r=0.0052):
    a = np.array(a, float); b = np.array(b, float); d = b - a
    n = 8 if LEICHT else 32
    m.tube(gummi(), a, a + d * 0.35, r * 1.2, segs=n, col=False)
    m.tube(zink(st), a + d * 0.35, b, r, segs=n, col=False)


def niet(m, st, ort, normal, r=0.0055, form=gleich):
    """Halbrunder Nietkopf mit Unterlegrand auf der Flaeche (normal zeigt vom Blech weg)."""
    nn = np.array(normal, float); nn /= np.linalg.norm(nn)
    u = np.cross(nn, (0.31, 0.57, 0.76)); u /= np.linalg.norm(u); v = np.cross(nn, u)
    ang = np.linspace(0, 2 * math.pi, 11 if LEICHT else 33)
    lagen = [(1.3, 0.0), (1.25, 0.14), (1.0, 0.16), (0.93, 0.34), (0.76, 0.5), (0.53, 0.62), (0.27, 0.69), (0.02, 0.71)]
    if LEICHT: lagen = [(1.3, 0.0), (1.0, 0.16), (0.82, 0.45), (0.45, 0.65), (0.02, 0.71)]
    P = np.array([[form(np.array(ort, float) + nn * r * h + (u * math.cos(a) + v * math.sin(a)) * r * q) for a in ang] for q, h in lagen])
    A = np.array([[nn + (u * math.cos(a) + v * math.sin(a)) * (q * 0.8) for a in ang] for q, h in lagen])
    netz(m, C.flach((104, 110, 108), "ls_niet_verzinkt", 0.45, 0.8, n=8), P, [[(a * r, q * r) for a in ang] for q, h in lagen], A)


def blatt(m, rng, ort, gr, grund=None):
    """Ein welkes Blatt (leicht gewoelbt) um den Punkt ort."""
    mat = laub(); feld = int(rng.integers(0, 4)); w = rng.uniform(0, 2 * math.pi)
    a = np.array([math.cos(w), rng.uniform(-0.12, 0.12), math.sin(w)]); b = np.array([-math.sin(w), rng.uniform(-0.12, 0.12), math.cos(w)])
    mitte = np.array(ort, float); hoch = rng.uniform(0.15, 0.5)
    G = (-1.0, 0.15, 1.0) if LEICHT else (-1.0, -0.45, 0.15, 0.7, 1.0)
    H = (-0.62, 0.0, 0.62) if LEICHT else (-0.62, -0.25, 0.0, 0.25, 0.62)
    P = np.array([[mitte + a * x * gr * 1.1 + b * y * gr * 1.1 + UP * (gr * hoch * (y * y + 0.5 * x * x * x * x)) for x in G] for y in H])
    if grund:                                                    # Blatt liegt auf dem Rinnenboden, sticht nicht durch das Blech
        for q in P.reshape(-1, 3): q[1] = max(q[1], grund(q))
    netz(m, mat, P, [[((feld + 0.5 + 0.5 * x) / 4.0, 0.5 + 0.5 * y / 0.62) for x in G] for y in H], np.tile(UP, (len(H), len(G), 1)))


def dellen(rng, zst, orte, radius):
    """Verformung: orte = [(Mittelpunkt, Richtung, Tiefe)]."""
    def f(p):
        q = np.array(p, float)
        for c, v, tief in orte:
            w = 1.0 - np.linalg.norm(q - c) / radius
            if w > 0: q = q + v * tief * w * w * (3 - 2 * w)
        return q
    return f


# ------------------------------------------------------------------ Rinnen
def fuellung(m, rng, R, st, boden_y, halb, gr=0.022, menge=1.0, frei=()):
    """Schlamm und Laub in der Rinne. boden_y(d) = Innenhoehe an der Querlage d; frei = [(s, radius)] ohne Schlamm."""
    if st:
        hoehe = (0, 0.008, 0.013, 0.019)[st] * max(1.0, halb / 0.07)
        S = np.linspace(0.015, R.L - 0.015, max(3, int(R.L / 0.07)))
        roh = rng.random(len(S) + 2)                             # geglaettet: weiche Haeufchen statt Saegezahn
        dick = [float(hoehe * (0.35 + 1.1 * (roh[i] + 2 * roh[i + 1] + roh[i + 2]) / 4)) for i in range(len(S))]
        dick[0] *= 0.3; dick[-1] *= 0.3
        breite = []
        for h in dick:                                           # Spiegelbreite: wo der Boden unter dem Fuellstand liegt
            w = 0.0
            for d in np.linspace(0, halb, 40):
                if boden_y(d) - boden_y(0) < h: w = d
            breite.append(w)
        fr = np.linspace(-1, 1, 6)
        P = np.array([[R.p(s, f * w, max(boden_y(f * w) + 0.0012, boden_y(0) + h * (1 + 0.25 * math.sin(9 * s + 5 * f)))) for s, h, w in zip(S, dick, breite)] for f in fr])
        mk = [[not any(abs(0.5 * (S[i] + S[i + 1]) - s0) < r0 for s0, r0 in frei) for i in range(len(S) - 1)] for _ in range(5)]
        netz(m, schlamm(), P, [[(s, f * halb) for s in S] for f in fr], np.tile(UP, (6, len(S), 1)), mk)
    zahl = int(round((3, 14, 24, 34)[st] * R.L * menge))
    haufen = [rng.uniform(0.08, R.L - 0.08) for _ in range(3)]
    for i in range(zahl):
        s = haufen[i % 3] + rng.normal(0, 0.06) if i % 4 else rng.uniform(0.04, R.L - 0.04)
        s = min(max(s, 0.035), R.L - 0.035)
        d = rng.uniform(-0.6, 0.6) * halb
        y = boden_y(d) + (0.004, 0.012, 0.018, 0.025)[st] * rng.uniform(0.3, 1.1)
        o = R.p(s, d, y); o = np.array([min(max(o[0], -0.47), 0.47), o[1], min(max(o[2], -0.47), 0.47)])
        basis, seite = R.seite(s); hub = o[1] - R.ort(s, d, y)[1]      # hub = Durchhang/Delle an dieser Stelle
        blatt(m, rng, o, gr * rng.uniform(0.7, 1.25), lambda q: boden_y(min(max(float((q - basis) @ seite), -halb), halb)) + (0.0015 if st else 0.0105) + hub)


def rinnenform(k, R, st, tief, ydn, halb, anz=2, knick=None, stufe=None):
    """Verformt die Rinne ab beschaedigt: tiefe Dellen an der Vorderkante, ein scharfer Knick (V-foermig abgesackt), bei zerstoert
    zusaetzlich Durchhang. Enden bleiben passgenau. knick = (Tiefe, halbe Breite), stufe = (y0, y1): nur oberhalb y0 verformen."""
    R.risse = []
    if st < 2: return
    orte = []
    for i in range(anz if st == 3 else 1):
        s = R.L * ((0.27 + 0.48 * i) if anz > 1 else 0.3) + k.rng.uniform(-0.04, 0.04) * R.L
        c = R.ort(s, halb, ydn); n = R.ort(s, 1.0, 0) - R.ort(s, 0.0, 0); n = n / np.linalg.norm(n)
        orte.append((c, -(n * 0.75 + UP * 0.75), tief * (4.0 if st == 2 else 5.2)))
    dl = dellen(k.rng, st, orte, min(max(0.18, halb * 0.6), R.L * 0.35))
    kt, kb = knick or (0.04, 0.15)
    kt *= 1.0 if st == 2 else 1.6
    erster = R.lang[0]
    sk = erster * 0.52; kb = min(kb, erster * 0.4)
    ck = R.ort(sk, 0.0, ydn); tk = R.ort(erster, 0.0, 0) - R.ort(0.0, 0.0, 0); tk = tk / np.linalg.norm(tk)
    R.knick = [sk - kb, sk, sk + kb]

    def f(p):
        q = dl(p)
        d = p - ck; l = float(d @ tk); quer = float(np.linalg.norm(np.array([d[0], 0.0, d[2]]) - tk * l))
        if abs(l) < kb and quer < halb * 1.6 + 0.05:
            w = 1.0 - abs(l) / kb
            q = q - UP * kt * w
        if st == 3:
            rand = min(0.5 - abs(p[0]), 0.5 - abs(p[2])) if len(R.lang) > 1 else min(0.5 - abs(p[0]), R.L / 2)
            u = min(max(rand / 0.35, 0.0), 1.0)
            q = q - UP * 0.012 * u * u * (3 - 2 * u)
        if stufe:
            g = min(max((float(p[1]) - stufe[0]) / (stufe[1] - stufe[0]), 0.0), 1.0)
            q = p + (q - p) * g
        return q
    R.form = f


def schadensstellen(R, st, yoben, yunten, breite):
    """Risse an der Vorderseite: (s, halbe Oeffnung oben, y unten, y oben). Der Riss selbst ist nur eine Karte (risskarten);
    Zusatzstationen bekommen allein der Knick und die Luecke im Vorderwulst."""
    R.risse = []; R.wulststellen = []
    if st < 2: return []
    l = R.lang[0]
    for anteil, br, tief in ([(0.7, 1.0, 0.62)] if st == 2 else [(0.7, 1.6, 0.92), (0.2, 1.0, 0.6)]):
        R.risse.append((l * anteil, breite * br, yoben - (yoben - yunten) * tief, yoben))
    R.wulststellen = list(R.knick) + [float(s + v * br * 0.9) for s, br, _, _ in R.risse for v in (-1.0, 1.0)]
    return list(R.knick)


def _zack(y):
    return 0.007 * math.sin(y * 190.0) + 0.004 * math.sin(y * 431.0 + 1.3)


def riss_mat():
    """Gezackter V-Riss (oben offen, unten Haarriss): Albedo mit Maske, Normal-Map mit eingedruecktem Spalt und aufgebogenen Lippen."""
    if "riss" not in _M:
        W, H = 128, 256; rng = np.random.default_rng(71)
        x, v = np.meshgrid((np.arange(W) + 0.5) / W * 2 - 1, (np.arange(H) + 0.5) / H)
        r1 = _wert(rng, W, H, 1.0, 2.0, 0.12); r2 = _wert(rng, W, H, 1.0, 2.0, 0.045); r3 = _wert(rng, W, H, 1.0, 2.0, 0.02)
        g = _wert(rng, 1, H, 1.0, 1.0, 0.09)[:, 0]; k = _wert(rng, 1, H, 1.0, 1.0, 0.03)[:, 0]
        mitte = (0.55 * (g - 0.5) + 0.28 * (k - 0.5))[:, None]
        halb = 0.46 * np.clip(1 - v / 0.8, 0, 1) ** 0.9 + 0.035 * np.clip((0.99 - v) * 6, 0, 1)
        ab = np.abs(x - mitte) - halb + 0.10 * (r2 - 0.5) + 0.07 * (r3 - 0.5)              # < 0 = Spalt
        saum = 0.07 + 0.22 * r1 * np.clip(1 - v * 0.6, 0, 1)
        spalt = ab < 0; drin = ab < saum
        t = np.clip(ab / saum, 0, 1)[..., None]
        a = np.array((104, 62, 36), np.float32) * (1 - t) + np.array((100, 90, 74), np.float32) * t
        a = a * (1 + 0.5 * (r3 - 0.5))[..., None]
        a = _misch(a, spalt.astype(float), (16, 11, 8))
        hoehe = np.where(spalt, -1.0, np.clip(1 - ab / saum, 0, 1) * 0.8)
        for _ in range(3): hoehe = (hoehe + np.roll(hoehe, 1, 0) + np.roll(hoehe, -1, 0) + np.roll(hoehe, 1, 1) + np.roll(hoehe, -1, 1)) / 5
        gx = np.roll(hoehe, -1, 1) - np.roll(hoehe, 1, 1); gy = np.roll(hoehe, -1, 0) - np.roll(hoehe, 1, 0)
        nrm = np.dstack([np.clip(128 - gx * 340, 0, 255), np.clip(128 + gy * 340, 0, 255), np.full((H, W), 255.0)])
        orm = np.zeros((8, 8, 3), np.float32) + (255, 225, 20)
        _M["riss"] = Mat("ls_rissbild", "rissbild", custom=(_png(np.dstack([a, drin * 255.0])), _jpg(nrm, q=90), _jpg(orm)), metal=1.0, rough=1.0, uv=1.0, alpha="mask")
    return _M["riss"]


def risskarten(m, R, profil, t):
    """Risse als eine Karte je Riss (48 Dreiecke), dem verformten Blech nachgefuehrt."""
    if not R.risse: return
    pr = np.array(profil, float); vorn = pr[pr[:, 0] > 0.012]
    if len(vorn) < 2: return
    if vorn[0, 1] > vorn[-1, 1]: vorn = vorn[::-1]
    d_von_y = lambda y: float(np.interp(y, vorn[:, 1], vorn[:, 0]))
    for s0, br, ya, yb in R.risse:
        ys = np.linspace(yb - 0.0015, max(ya - 0.018, vorn[0, 1]), 7); xs = np.linspace(-1, 1, 5)
        P = []
        for y in ys:
            d = d_von_y(y); dy = d_von_y(y + 0.002) - d_von_y(y - 0.002)
            n = np.array([0.004, -dy]); n = n / np.linalg.norm(n)                   # Aussennormale im Querschnitt
            P.append([R.p(min(max(s0 + br * 1.5 * x, 0.004), R.L - 0.004), d + n[0] * (t / 2 + 0.0013), y + n[1] * (t / 2 + 0.0013)) for x in xs])
        A = np.array([[R.seite(s0)[1]] * len(xs)] * len(ys))
        netz(m, riss_mat(), P, [[((x + 1) / 2, j / (len(ys) - 1)) for x in xs] for j in range(len(ys))], A)


def rostplacke_mat():
    """Vier Fleckformen (2 x 2) als Masken-Karte: fbm-zerrissene Kontur, die in einzelne Sprenkel zerfaellt; gedecktes Braun, zum
    Rand hin ins Graubraun des verschmutzten Zinks. Nur MASK, keine Mischung."""
    if "placke" not in _M:
        n = 256; felder = []
        x, y = np.meshgrid((np.arange(n) + 0.5) / n * 2 - 1, (np.arange(n) + 0.5) / n * 2 - 1)
        for i in range(4):
            rng = np.random.default_rng(61 + i)
            gross = _rauschen(rng, n, 4, 4); mittel = _rauschen(rng, n, 11, 11); fein = _rauschen(rng, n, 32, 32); korn = _rauschen(rng, n, 96, 96)
            r = np.hypot(x * (1 + 0.3 * (gross - 0.5)), y)
            dichte = 1.05 - r * 1.25 + 1.5 * (gross - 0.5) + 1.0 * (mittel - 0.5) + 0.7 * (fein - 0.5) + 0.55 * (korn - 0.5)
            drin = (dichte > 0.22) & (r < 0.97)
            kern = np.clip((dichte - 0.25) / 0.6, 0, 1)
            a = np.array((118, 108, 92), np.float32) * (1 - kern[..., None]) + np.array((88, 62, 44), np.float32) * kern[..., None]
            a = a * (1 + 0.45 * (fein - 0.5) + 0.3 * (korn - 0.5))[..., None]
            a = _misch(a, np.clip((mittel - 0.6) * 5, 0, 1) * kern, (62, 44, 32))
            a = _misch(a, np.clip((korn - 0.7) * 5, 0, 1) * kern * 0.7, (124, 86, 56))
            felder.append(np.dstack([a, drin * 255.0]))
        atlas = np.vstack([np.hstack(felder[:2]), np.hstack(felder[2:])])
        nrm = np.zeros((8, 8, 3), np.float32) + (128, 128, 255); orm = np.zeros((8, 8, 3), np.float32) + (255, 225, 20)
        _M["placke"] = Mat("ls_rostplacke", "rostplacke", custom=(_png(atlas), _jpg(nrm), _jpg(orm)), metal=1.0, rough=1.0, uv=1.0, alpha="mask")
    return _M["placke"]


def rostplacken(k, m, R, st, profil, t, gr):
    """Rostflecken auf der Vorderseite: an den Dellen und dem Knick sowie laenglich entlang der Unterkante (folgen der Verformung)."""
    if st < 2: return
    pr = np.array(profil, float); bog = np.concatenate([[0], np.cumsum(np.linalg.norm(np.diff(pr, axis=0), axis=1))])
    vorn = [i for i in range(len(pr)) if pr[i, 0] > 0.012]
    b0, b1 = bog[vorn[0]], bog[-1]
    l = R.lang[0]
    # (Stelle s, Hoehe 0 = Unterkante .. 1 = Oberkante, Laenge, Breite) als Anteile von gr
    orte = [(l * 0.52, 0.55, 0.8, 0.6), (l * 0.30, 0.74, 0.65, 0.5), (l * 0.44, 0.14, 1.25, 0.32), (l * 0.62, 0.10, 0.8, 0.26), (l * 0.16, 0.12, 0.7, 0.22)]
    if st == 3: orte += [(l * 0.77, 0.7, 0.75, 0.55), (l * 0.86, 0.13, 1.1, 0.3), (l * 0.27, 0.45, 0.55, 0.45), (l * 0.06, 0.2, 0.55, 0.3)]
    for nr, (s0, hoch, lg, br) in enumerate(orte):
        s0 += k.rng.uniform(-0.03, 0.03) * l
        rs = gr * lg * (1.0 if st == 2 else 1.2); rb = min((b1 - b0) * 0.34, gr * br * (1.0 if st == 2 else 1.2))
        bm = b0 + max((b1 - b0) * hoch, rb * 0.7)
        feld = int(k.rng.integers(0, 4)); spiegel = 1 if k.rng.random() < 0.5 else -1
        xs = np.linspace(-1, 1, max(4, int(2 * rs / 0.022) + 1)); ys = np.linspace(-1, 1, 5)
        P, UV = [], []
        for j, fy in enumerate(ys):
            zeile, uz = [], []
            for fx in xs:
                s = min(max(s0 + rs * fx, 0.004), R.L - 0.004)
                b = min(max(bm + rb * fy, b0), b1 - 0.002)
                d = float(np.interp(b, bog, pr[:, 0])); y = float(np.interp(b, bog, pr[:, 1]))
                dd = float(np.interp(b + 0.003, bog, pr[:, 0]) - np.interp(b - 0.003, bog, pr[:, 0])); dy = float(np.interp(b + 0.003, bog, pr[:, 1]) - np.interp(b - 0.003, bog, pr[:, 1]))
                n = np.array([dy, -dd]); n = n / max(np.linalg.norm(n), 1e-9)
                if n[0] < 0: n = -n
                q = (d + n[0] * (t / 2 + 0.0009), y + n[1] * (t / 2 + 0.0009))
                zeile.append(R.p(s, *q))
                uz.append(((feld % 2 + 0.5 + 0.49 * fx * spiegel) / 2, (feld // 2 + 0.5 + 0.49 * fy) / 2))
            P.append(zeile); UV.append(uz)
        A = np.array([[R.seite(s0)[1]] * len(xs)] * len(ys))
        netz(m, rostplacke_mat(), P, UV, A)


def lochfunktion(k, R, st, mitte_d, mitte_y, extra=None):
    """Loecher: Ablaufbohrung (extra) und bei zerstoert ein ausgerissenes Rostloch."""
    s0 = R.L * k.rng.uniform(0.55, 0.75); ph = k.rng.uniform(0, 6)
    R.lochstellen = [float(v) for v in np.linspace(s0 - 0.1, s0 + 0.1, 9)] if st == 3 else []

    def f(s, q):
        if extra and extra(s, q): return True
        if st != 3: return False
        ds = (s - s0) / 0.1; dd = math.hypot(q[0] - mitte_d, q[1] - mitte_y) / 0.065
        return math.hypot(ds, dd) < 0.8 + 0.35 * math.sin(7 * math.atan2(dd, ds) + ph)
    return f


def halter_rund(m, R, st, s, kaputt=False):
    """Rinnenhalter halbrund mit Wandlasche und zwei Schrauben an der Stelle s."""
    mat = halterblech(st); basis, seite = R.seite(s)
    laengs = np.cross(UP, seite)
    absack = np.zeros(3)
    if kaputt: absack = -UP * 0.006

    def welt(q, d, y): return R.form(basis + laengs * q + seite * d + UP * y) + absack
    th = np.linspace(0, math.pi * (0.62 if kaputt else 1.0), 17)
    lagen = [(0.076, -0.018), (0.0806, -0.018), (0.082, -0.0166), (0.082, 0.0166), (0.0806, 0.018), (0.076, 0.018), (0.076, -0.018)]      # Flachstahl mit 1,4-mm-Fase
    for (r0, q0), (r1, q1) in zip(lagen, lagen[1:]):
        P = np.array([[welt(q, -r * math.cos(a), 0.467 - r * math.sin(a)) for a in th] for r, q in ((r0, q0), (r1, q1))])
        am = np.array([[seite * -math.cos(a) - UP * math.sin(a) for a in th]] * 2)
        quer_ = laengs * (1 if q0 + q1 > 0 else -1)
        nr, nq = abs(q1 - q0), abs(r1 - r0)                     # Anteil radial / seitlich der Kantenflaeche
        if r0 == r1 and r0 < 0.08: A = -am
        else: A = (am * nr + quer_ * nq) / math.hypot(nr, nq)
        if r0 > 0.08 and r1 > 0.08:                              # Aussenflaeche: Rost an den Kanten und um den Niet
            netz(m, halter_rost("band", st), P, [[(a / math.pi, v_) for a in th] for v_ in (0.0, 1.0)], A, N=A)
        else:
            netz(m, mat, P, [[(a * 0.08, q + r) for a in th] for r, q in ((r0, q0), (r1, q1))], A, N=A)

    if not kaputt:                                               # Niet im Band
        a_ = 0.8 * math.pi
        nv = seite * -math.cos(a_) - UP * math.sin(a_)
        niet(m, st, welt(0, -0.082 * math.cos(a_), 0.467 - 0.082 * math.sin(a_)), nv, 0.0044)

    def block(q0, q1, y0, y1, d0, d1):
        mk = m.mark(); m.box(mat, q0, q1, y0, y1, d0, d1, ch=0.003, col=False)
        for key, dd in m.prims.items():
            i0 = mk[0].get(key, 0)
            dd["N"][i0:] = [tuple(laengs * n[0] + UP * n[1] + seite * n[2]) for n in dd["N"][i0:]]
            dd["P"][i0:] = [tuple(welt(p[0], p[2], p[1])) for p in dd["P"][i0:]]
            if np.dot(np.cross(laengs, UP), seite) < 0:          # gespiegelte Basis: Umlaufsinn drehen
                neu = {i for i in range(i0, len(dd["P"]))}
                I = dd["I"]
                for t in range(0, len(I), 3):
                    if I[t] in neu: I[t + 1], I[t + 2] = I[t + 2], I[t + 1]
    block(-0.0195, 0.0195, 0.439, 0.521, -0.0945, -0.0795)       # Wandlasche
    if not kaputt:
        block(-0.018, 0.018, 0.461, 0.469, 0.074, 0.082)         # Federnase vorne
        block(-0.018, 0.018, 0.461, 0.468, -0.082, -0.073)
    schraube(m, st, welt(0, -0.099, 0.507), welt(0, -0.0944, 0.507))
    niet(m, st, welt(0, -0.0795, 0.506), seite, 0.0044)                # Schraubenkopf vorn auf der Lasche
    deckblatt(m, st, [[welt(q, -0.07925, y) for q in (-0.0165, 0.0165)] for y in (0.4895, 0.5195)], tuple(seite))


def halbrund(k, m, achse, seiten, halter_s, ende=False, ablauf=None):
    st = STUFE[k.zust]; zm = zink(st)
    R = Rinne(achse, seiten, 0.0033)
    rinnenform(k, R, st, 0.010, 0.468, 0.072, anz=2 if R.L > 0.7 else 1, knick=(0.036, 0.14))
    rm = 0.07335
    profil = [(-rm * math.cos(a), 0.467 - rm * math.sin(a)) for a in np.linspace(0, math.pi, 25)]
    extra = []; lf = None; frei = []
    if ablauf is not None:
        sa = ablauf - achse[0][0]; frei = [(sa, 0.05)]
        extra = [sa + d for d in np.linspace(-0.042, 0.042, 7)]
        lf = lambda s, q: math.hypot(s - sa, q[0]) < 0.043 and q[1] < 0.43
    off = 0.215 - halter_s[0]                                   # Laeufer der Textur sitzen an den Haltern
    fein = schadensstellen(R, st, 0.468, 0.394, 0.022)
    loch = lochfunktion(k, R, st, 0.045, 0.415, lf)
    R.schale(m, zm, profil, schritt=0.06 if ablauf is None else 0.09, extra=extra + fein + R.lochstellen, loch=loch, flaechen=(flaeche("aussen", st), flaeche("innen", st), off))
    R.schale(KOL, kmat(), profil[::3], schritt=0.25)
    R.wulst(m, flaeche("wulst", st), 0.071, 0.468, 0.006, uvf=lambda s, a: (s + off, a / (2 * math.pi)), extra=R.wulststellen, loch=bruch_wulst(R))   # Vorderwulst
    risskarten(m, R, profil, 0.0033)
    rostplacken(k, m, R, st, profil, 0.0033, 0.062)
    R.wulst(m, zm, -0.0718, 0.4785, 0.0033, extra=fein)          # hinterer Wasserfalz
    R.wulst(m, zm, -0.0732, 0.470, 0.0022, extra=fein)
    if len(R.lang) == 1 and R.L > 0.7: stoss(m, zm, R, R.L * 0.5, profil, 0.0033, (flaeche("aussen", st), flaeche("innen", st), 0.215 - halter_s[0]))
    for i, s in enumerate(halter_s):
        halter_rund(m, R, st, s, kaputt=(st == 3 and i == len(halter_s) - 1))
    boden = lambda d: 0.467 - math.sqrt(max(0.0717 ** 2 - d * d, 0.0))
    fuellung(m, k.rng, R, st, boden, 0.066, frei=frei, gr=0.021)
    if not st: sediment(m, R, boden, 0.05, frei=frei, seed=int(k.rng.integers(1, 1 << 30)))
    if ende:                                                     # Endboden mit Boerdelrand
        x1 = achse[-1][0]; zc = achse[-1][2]
        ring = [R.p(R.L, -0.0745 * math.cos(a), 0.4668 - 0.0745 * math.sin(a)) for a in np.linspace(0, math.pi, 17)]
        c = R.p(R.L, 0, 0.45)
        for dx, hint in ((0.0, (1, 0, 0)), (-0.002, (-1, 0, 0))):
            for a, b in zip(ring, ring[1:] + ring[:1]):
                m.tri(zm, c + (dx, 0, 0), a + (dx, 0, 0), b + (dx, 0, 0), hint=np.array(hint, float))
        schlauch(m, zm, [a - (0.0028, 0, 0) for a in ring], 0.0028, segs=6)
    if ablauf is not None:                                       # Stutzen mit Kragen und Wulst
        za = achse[0][2]; pm = zink(st, True)
        drehkoerper(m, pm, ablauf, za, [(0.004, 0.045), (0.010, 0.0462), (0.016, 0.045), (0.374, 0.045), (0.388, 0.049), (0.3945, 0.049)])
        drehkoerper(m, zm, ablauf, za, [(0.3945, 0.041), (0.004, 0.041)])
        drehkoerper(KOL, kmat(), ablauf, za, [(0.004, 0.045), (0.3945, 0.047)], segs=8)
        drehkoerper(m, zm, ablauf, za, [(0.004, 0.041), (0.004, 0.045)])
        flansch(m, zm, R.form, ablauf, za, 0.040, lambda dz: boden(dz) + 0.0009, 1)
        flansch(m, pm, R.form, ablauf, za, 0.045, lambda dz: 0.467 - math.sqrt(0.075 ** 2 - dz * dz) - 0.0009, -1)


def flansch(m, mat, form, x, z, r0, hoehe, oben):
    """Kragenblech um die Ablaufbohrung, schmiegt sich an die Schale (verdeckt die Schnittkanten)."""
    ang = np.linspace(0, 2 * math.pi, 17)
    P = np.array([[form(np.array([x + r * math.cos(a), hoehe(r * math.sin(a)), z + r * math.sin(a)])) for a in ang] for r in (r0, 0.049, 0.058)])
    netz(m, mat, P, [[(a * r, r) for a in ang] for r in (r0, 0.049, 0.058)], np.tile(UP * oben, (3, len(ang), 1)))


def _boxen(m, achse, seiten, halb, y0, y1):
    for a, b in zip(achse, achse[1:]):
        a = np.array(a, float); b = np.array(b, float); t = (b - a) / np.linalg.norm(b - a); n = np.cross(UP, t)
        P = np.array([a + n * halb, a - n * halb, b + n * halb, b - n * halb])
        lo = np.maximum(P.min(0), -0.5); hi = np.minimum(P.max(0), 0.5)
        m.cols.append(("box", (lo[0], hi[0], y0, y1, lo[2], hi[2])))


VORN, RECHTS, LINKS = (0, 0, 1), (1, 0, 0), (-1, 0, 0)
HALBRUND = {   # Name: (Achse, Vorderseiten, Halter-Stellen s, Endboden, Ablauf-x)
    "gerade_voll": ([(-0.5, 0, 0.105), (0.5, 0, 0.105)], [VORN], (0.2, 0.8), False, None),
    "gerade_halb_rand": ([(0.0, 0, 0.105), (0.5, 0, 0.105)], [VORN], (0.3,), False, None),
    "gerade_halb_mitte": ([(-0.25, 0, 0.105), (0.25, 0, 0.105)], [VORN], (0.3,), False, None),
    "ende_voll": ([(-0.5, 0, 0.105), (0.5, 0, 0.105)], [VORN], (0.2, 0.8), True, None),
    "ende_halb": ([(0.0, 0, 0.105), (0.5, 0, 0.105)], [VORN], (0.3,), True, None),
    "ablauf": ([(-0.5, 0, 0.105), (0.5, 0, 0.105)], [VORN], (0.2, 0.775), False, 0.35),
    "aussenecke": ([(-0.5, 0, 0.105), (0.105, 0, 0.105), (0.105, 0, -0.5)], [VORN, RECHTS], (0.363, 0.968), False, None),
    "innenecke": ([(-0.5, 0, 0.105), (-0.105, 0, 0.105), (-0.105, 0, 0.5)], [VORN, LINKS], (0.237, 0.632), False, None),
}


def baue_halbrund(k, m, name):
    achse, seiten, hs, ende, ab = HALBRUND[name]
    halbrund(k, m, [np.array(a, float) for a in achse], seiten, hs, ende, ab)
    _boxen(m, achse, seiten, 0.077, 0.392, 0.474)


# ------------------------------------------------------------------ Kastenrinne
def kasten(k, m, achse, seiten, halter_s, y0, y1, ende=False, ablauf=None, halter_h=(0.875, 0.965)):
    st = STUFE[k.zust]; zm = zink(st)
    R = Rinne(achse, seiten, 0.0055)
    rinnenform(k, R, st, 0.012, y1 - 0.01, 0.072, anz=2 if R.L > 0.7 else 1, knick=(0.04, 0.15))
    profil = [(-0.0715, y1 - 0.007), (-0.0715, y0 + 0.008), (-0.066, y0 + 0.003), (0.066, y0 + 0.003), (0.0715, y0 + 0.008), (0.0715, y1 - 0.007)]
    glattprofil = abrunden(profil, n=3)
    extra = []; lf = None; frei = []
    if ablauf is not None:
        sa = ablauf - achse[0][0]; frei = [(sa, 0.05)]; extra = [sa + d for d in np.linspace(-0.042, 0.042, 7)]
        fein = [(-0.0715, y1 - 0.007), (-0.0715, y0 + 0.008), (-0.066, y0 + 0.003)]
        profil = fein + [(float(d), y0 + 0.003) for d in np.linspace(-0.066, 0.066, 9)[1:]] + [(0.0715, y0 + 0.008), (0.0715, y1 - 0.007)]
        lf = lambda s, q: math.hypot(s - sa, q[0]) < 0.043 and q[1] < y0 + 0.02
        glattprofil = abrunden(fein + [(0.066, y0 + 0.003), (0.0715, y0 + 0.008), (0.0715, y1 - 0.007)], n=3)
        k0 = [i for i, q in enumerate(glattprofil) if abs(q[1] - (y0 + 0.003)) < 1e-6 and q[0] < 0][-1]
        glattprofil = glattprofil[:k0 + 1] + [(float(d), y0 + 0.003) for d in np.linspace(-0.055, 0.055, 9)] + glattprofil[k0 + 1:]
    fein = schadensstellen(R, st, y1 - 0.007, y0 + 0.008, 0.024)
    loch = lochfunktion(k, R, st, 0.07, y0 + 0.05, lf)
    if st >= 2:                                                  # gerade Blechfelder unterteilen, damit Riss und Dellen greifen
        neu = [glattprofil[0]]
        for a_, b_ in zip(glattprofil, glattprofil[1:]):
            n_ = max(1, int(math.ceil(math.dist(a_, b_) / 0.025))) if max(a_[0], b_[0]) > 0.06 else 1      # nur Vorderseite
            neu += [(a_[0] + (b_[0] - a_[0]) * j / n_, a_[1] + (b_[1] - a_[1]) * j / n_) for j in range(1, n_ + 1)]
        glattprofil = neu
    R.schale(m, zm, glattprofil, flaechen=(flaeche("kasten", st), flaeche("kasten", st), 0.0), schritt=0.07, extra=extra + fein + R.lochstellen, loch=loch)
    R.schale(KOL, kmat(), [(-0.0715, y1), (-0.0715, y0 + 0.003), (0.0715, y0 + 0.003), (0.0715, y1)], glatt=False, schritt=0.25)
    for d in (-0.069, 0.069): R.wulst(m, zm, d, y1 - 0.0055, 0.0055, extra=R.wulststellen if d > 0 else fein, loch=bruch_wulst(R) if d > 0 else None)
    for d in (-0.0737, 0.0737): R.wulst(m, zm, d, y0 + 0.052, 0.0016, extra=R.wulststellen if d > 0 else fein, loch=(lambda s: any(ya < y0 + 0.052 and abs(s - s0 - _zack(y0 + 0.052)) < br * 0.9 for s0, br, ya, _ in R.risse)) if d > 0 else None)   # Versteifungssicke
    risskarten(m, R, glattprofil, 0.0055)
    rostplacken(k, m, R, st, glattprofil, 0.0055, 0.066)
    if len(R.lang) == 1: stoss(m, zm, R, R.L * 0.5, glattprofil, 0.0055, (flaeche("kasten", st), flaeche("kasten", st), 0.0))
    hm = halterblech(st)
    for i, s in enumerate(halter_s):
        o, n = R.seite(s); t = np.cross(n, UP)
        kaputt = st == 3 and i == len(halter_s) - 1
        a0, a1 = halter_h

        def stueck(d0, d1, ya, yb):
            P = [o + t * q + n * d for q in (-0.013, 0.013) for d in (d0, d1)]
            lo = np.min(P, axis=0); hi = np.max(P, axis=0)
            kiste(m, hm, lo[0], hi[0], ya, yb, lo[2], hi[2], ch=0.0028, form=R.form)
        stueck(0.068, 0.0749, a0, a1)                            # hinten/aussen hochgezogen (Stirnbrettseite bei +Z)
        for yy in (a0 + 0.018, a1 - 0.014): niet(m, st, o + n * 0.0749 + UP * yy, n, 0.004, form=R.form)
        if not kaputt:
            stueck(-0.0749, 0.070, a0, a0 + 0.0058)
            stueck(-0.0749, -0.068, a0, a0 + 0.009)
        else:
            stueck(0.0, 0.070, a0, a0 + 0.0058)
    boden = lambda d: y0 + 0.006
    fuellung(m, k.rng, R, st, boden, 0.062, frei=frei, gr=0.02)
    if not st: sediment(m, R, boden, 0.056, frei=frei, seed=int(k.rng.integers(1, 1 << 30)))
    if ende:
        x1 = achse[-1][0]; zc = achse[-1][2]
        kiste(m, zm, x1 - 0.004, x1, y0 + 0.001, y1 - 0.006, zc - 0.073, zc + 0.073, ch=0.0)
        m.tube(zm, (x1 - 0.004, y1 - 0.0055, zc - 0.069), (x1 - 0.004, y1 - 0.0055, zc + 0.069), 0.004, segs=10, col=False)
    if ablauf is not None:
        za = achse[0][2]; pm = zink(st, True)
        drehkoerper(m, pm, ablauf, za, [(0.004, 0.045), (0.010, 0.0462), (0.016, 0.045), (y0 - 0.016, 0.045), (y0 - 0.004, 0.049), (y0 + 0.001, 0.049)])
        drehkoerper(m, zm, ablauf, za, [(y0 + 0.001, 0.041), (0.004, 0.041)])
        drehkoerper(KOL, kmat(), ablauf, za, [(0.004, 0.045), (y0, 0.047)], segs=8)
        drehkoerper(m, zm, ablauf, za, [(0.004, 0.041), (0.004, 0.045)])
        flansch(m, zm, R.form, ablauf, za, 0.040, lambda dz: y0 + 0.0068, 1)
        flansch(m, pm, R.form, ablauf, za, 0.045, lambda dz: y0 - 0.0008, -1)


GERADE_K = [(-0.5, 0, 0.425), (0.5, 0, 0.425)]
KASTEN = {     # Name: (Achse, Vorderseiten, Halter, y0, y1, Endboden, Halterhoehe)
    "gerade": (GERADE_K, [VORN], (0.22, 0.78), 0.880, 1.000, False, (0.875, 0.965)),
    "ende": (GERADE_K, [VORN], (0.22, 0.78), 0.880, 1.000, True, (0.875, 0.965)),
    "ecke": ([(-0.5, 0, 0.425), (0.425, 0, 0.425), (0.425, 0, -0.5)], [VORN, RECHTS], (0.204, 0.721, 1.129, 1.646), 0.880, 1.000, False, (0.875, 0.965)),
    "traufe_1": (GERADE_K, [VORN], (0.22, 0.78), 0.755, 0.895, False, (0.750, 0.860)),
    "traufe_2": (GERADE_K, [VORN], (0.22, 0.78), 0.630, 0.770, False, (0.625, 0.735)),
}


def baue_kasten(k, m, name):
    achse, seiten, hs, y0, y1, ende, hh = KASTEN[name]
    kasten(k, m, [np.array(a, float) for a in achse], seiten, hs, y0, y1, ende, halter_h=hh)
    _boxen(m, achse, seiten, 0.075, y0, y1)


# ------------------------------------------------------------------ grosse Rundrinnen
def traegerband(m, R, st, s, rad, kaputt=False, breit=0.02, wr=0.03):
    """Rinnenhalter der grossen Rinne: Flachstahl aussen um die Schale (folgt Dellen und Knick), Haken ueber die Vorderwulst, Spreize
    zwischen den Raendern, Sechskantschrauben; kaputt = Band halb, ohne Spreize und Haken."""
    th = np.linspace(0, math.pi * (0.55 if kaputt else 1.0), 25)
    ra = rad + 0.005
    def pkt(q, r, a): return R.p(s + q, -r * math.cos(a), rad - r * math.sin(a))
    def radial(a): return np.array(VORN) * -math.cos(a) - UP * math.sin(a)
    am = np.array([[radial(a) for a in th]] * 2)
    netz(m, halterblech(st), np.array([[pkt(q, ra, a) for a in th] for q in (-breit, breit)]), [[(a / math.pi, v_) for a in th] for v_ in (0.0, 1.0)], am, N=am)
    for q in (-breit, breit):
        seit = np.tile(np.array((1.0 if q > 0 else -1.0, 0, 0)), (2, len(th), 1))
        netz(m, halterblech(st), np.array([[pkt(q, r, a) for a in th] for r in (rad - 0.001, ra)]), [[(a * 0.5, r) for a in th] for r in (0.0, 0.05)], seit, N=seit)
    if not kaputt:
        d = rad - 0.012
        for y, n in ((rad - 0.004, UP), (rad - 0.016, -UP)):
            P = np.array([[R.p(s + q, x, y) for x in (-d, 0.0, d)] for q in (-breit * 0.6, breit * 0.6)])
            netz(m, halterblech(st), P, [[(x, v_) for x in (0, 2, 4)] for v_ in (0.0, 0.3)], np.tile(n, (2, 3, 1)), N=np.tile(n, (2, 3, 1)))
        for q, n in ((-breit * 0.6, -1.0), (breit * 0.6, 1.0)):
            P = np.array([[R.p(s + q, x, y) for x in (-d, 0.0, d)] for y in (rad - 0.016, rad - 0.004)])
            nn = np.tile(np.array((n, 0, 0)), (2, 3, 1))
            netz(m, halterblech(st), P, [[(x, v_) for x in (0, 2, 4)] for v_ in (0.0, 0.1)], nn, N=nn)
        for x in (-d + 0.022, d - 0.085): m.tube(zink(st), R.p(s, x, rad - 0.0045), R.p(s, x, rad + 0.0045), 0.0095, segs=6, col=False)   # Sechskantkopf
        cd, cy, rh = rad - wr, rad - (wr - 0.002), wr + 0.003        # Haken: liegt von oben um die Vorderwulst
        wi = np.linspace(-0.25, math.pi * 1.05, 11)
        am = np.array([[np.array(VORN) * math.cos(a) + UP * math.sin(a) for a in wi]] * 2)
        netz(m, halterblech(st), np.array([[R.p(s + q, cd + rh * math.cos(a), cy + rh * math.sin(a)) for a in wi] for q in (-breit, breit)]),
             [[(a / math.pi, v_) for a in wi] for v_ in (0.0, 1.0)], am, N=am)
        a = 1.0
        m.tube(zink(st), R.p(s, cd + rh * math.cos(a), cy + rh * math.sin(a)), R.p(s, cd + (rh + 0.006) * math.cos(a), cy + (rh + 0.006) * math.sin(a)), 0.0095, segs=6, col=False)


def baue_rund(k, m, name):
    st = STUFE[k.zust]; zm = zink(st)
    rad, t, rw = (0.5, 0.006, 0.014) if name == "gross" else (0.25, 0.0045, 0.005)
    R = Rinne([(-0.5, 0, 0), (0.5, 0, 0)], [VORN], t)
    rinnenform(k, R, st, 0.022 * rad / 0.5 + 0.006, rad - 0.01, rad - t, anz=2, knick=(0.17 * rad, 0.24), stufe=(rad * 0.12, rad * 0.9))
    rm = rad - t / 2
    profil = [(-rm * math.cos(a), rad - rm * math.sin(a)) for a in np.linspace(0, math.pi, 41)]
    fein = schadensstellen(R, st, rad, rad * 0.25, 0.05 * rad / 0.5 + 0.012)
    loch = lochfunktion(k, R, st, rad * 0.62, rad * 0.28)
    gross = rad > 0.3
    haut = (flaeche("rundaussen" if gross else "rund", st), flaeche("rund", st), 0.0)
    R.schale(m, zm, profil, schritt=0.07, extra=fein + R.lochstellen, loch=loch, flaechen=haut)
    R.schale(KOL, kmat(), profil[::4], schritt=0.34)
    wv = 0.03 if gross else rw                                    # grosse Rinne: kraeftige Wulst vorn, Aussenmass bleibt
    for d, r in ((-(rad - rw), rw), (rad - wv, wv)): R.wulst(m, zm, d, rad - (r - 0.002 if gross else 0.003), r, extra=R.wulststellen if d > 0 else fein, loch=bruch_wulst(R) if d > 0 else None)
    risskarten(m, R, profil, t)
    rostplacken(k, m, R, st, profil, t, 0.12 * rad / 0.5 + 0.02)
    for s in (0.012, 0.988):                                      # Stosssicken an den Anschluessen
        schlauch(m, zm, [R.p(s, a[0] * (1 - t / rad), a[1] + t * 0.5) for a in profil[::2]], 0.0028, segs=6)
    if gross:                                                     # Halter alle 0,5 m (auch ueber die Blockgrenze) und eine Loetnaht in der Mitte
        for i, s in enumerate((0.25, 0.75)):
            traegerband(m, R, st, s, rad, kaputt=st == 3 and i == 1, wr=wv)
        lot = C.flach((156, 160, 152), "ls_loetnaht", 0.55, 0.75, n=8)
        for vz in (1, -1):
            f = (rm + vz * (t / 2 + 0.0015)) / rm
            schlauch(m, lot, [R.p(0.5 + 0.0135, a[0] * f, rad + (a[1] - rad) * f) for a in profil[::2]], 0.0045, segs=6)
    ri = rad - t
    boden = lambda d: rad - math.sqrt(max(ri * ri - d * d, 0.0))
    fuellung(m, k.rng, R, st, boden, ri * 0.8, gr=0.035 if gross else 0.028, menge=(4.5 if st == 0 else 2.2) if gross else 1.4)
    if gross and not st: sediment(m, R, boden, 0.17, dick=0.008, seed=int(k.rng.integers(1, 1 << 30)), raster=(0.04, 7))
    n = 8
    for i in range(n):                                            # Kollision folgt der Schale stufenweise
        a, b = math.pi * i / n, math.pi * (i + 1) / n
        z = [-rad * math.cos(a), -rad * math.cos(b)]; y = [rad - rad * math.sin(a), rad - rad * math.sin(b)]
        m.cols.append(("box", (-0.5, 0.5, max(min(y) - 0.0, 0.0), max(max(y), min(y) + 0.02), min(z), max(z))))


# ------------------------------------------------------------------ Fallrohre
def rohrform(k, st, orte):
    """Dellen am Rohr (orte = [(punkt, richtung)]); bei zerstoert zusaetzlich tiefer."""
    if st < 2:                                                   # gebraucht: zwei flache Stossdellen unten
        p, v = min(orte, key=lambda o: o[0][1]); p = np.array(p, float)
        mitte = p + np.array(v, float) / np.linalg.norm(v) * 0.045             # von vorn/seitlich sichtbar eingedrueckt
        q = np.array((0.75, 0.0, 0.66)); p = mitte + q * 0.045
        f = dellen(k.rng, st, [(p, -q, 0.0055), (p + UP * 0.08, -q, 0.0042)], 0.03)
        f.orte = [p, p + UP * 0.08]; return f
    liste = [(np.array(p, float), np.array(v, float), 0.010 if st == 2 else 0.018) for p, v in (orte if st == 3 else orte[:1])]
    return dellen(k.rng, st, liste, 0.085)


def rissloch(k, st, s0):
    if st != 3: return None
    ph = k.rng.uniform(0, 6); i0 = int(k.rng.integers(2, 6))
    return lambda s, i: abs(s - s0) < 0.045 + 0.02 * math.sin(i * 2.3 + ph) and i0 <= i < i0 + 5


def schelle(m, k, st, z_achse, y, x=0.35):
    """Rohrschelle mit Wandplatte, zwei Schrauben und Spannlasche; z_achse = Rohrmitte, Wand bei z_achse - 0.06."""
    zm = zink(st); hm = halterblech(st); w = z_achse - 0.06
    offen = st == 3
    seg = 32
    ang = np.linspace(-math.pi / 2, math.pi * 1.5 - (2.0 if offen else 0.0), seg + 1)
    for r0, r1, y0, y1 in ((0.0478, 0.0490, -0.008, -0.005), (0.0490, 0.0478, -0.005, 0.0), (0.0478, 0.0490, 0.0, 0.005), (0.0490, 0.0478, 0.005, 0.008)):
        P = np.array([[(x + rr * math.cos(a), y + yy - (0.012 * i / seg if offen else 0), z_achse + rr * math.sin(a)) for i, a in enumerate(ang)] for rr, yy in ((r0, y0), (r1, y1))])
        netz(m, hm, P, [[(a * 0.05, yy) for a in ang] for yy in (y0, y1)], np.array([[(math.cos(a), 0, math.sin(a)) for a in ang]] * 2, float))
    kiste(m, zm, x - 0.06, x + 0.06, y - 0.017, y + 0.018, w + 0.001, w + 0.008, ch=0.003)
    for sx in (-0.052, 0.052):                                   # Duebelschrauben mit Rost und Rostfahne
        niet(m, st, (x + sx, y, w + 0.008), (0, 0, 1), 0.0045)
        deckblatt(m, st, [[(x + sx + dx, y + dy, w + 0.00825) for dx in (-0.008, 0.008)] for dy in (-0.0155, 0.0165)], (0, 0, 1))
    netz(m, halter_rost("band", st), np.array([[(x + 0.0492 * math.cos(a), y + dy, z_achse + 0.0492 * math.sin(a)) for a in np.linspace(0.15, 1.6, 9)] for dy in (-0.0052, 0.0052)]),
         [[(0.62 + 0.045 * i, v_) for i in range(9)] for v_ in (0.0, 1.0)], np.array([[(math.cos(a), 0, math.sin(a)) for a in np.linspace(0.15, 1.6, 9)]] * 2))
    if not offen: kiste(m, zm, x + 0.039, x + 0.052, y - 0.012, y + 0.012, z_achse - 0.004, z_achse + 0.009, ch=0.002)
    for dy in (-0.012, 0.012): schraube(m, st, (x, y + dy, w + 0.0115), (x, y + dy, w + 0.0075))


def loetwulst(m, pfad, punkt, form=gleich):
    """Leichter Loetwulst rund um das Rohr an der Pfadstelle nahe punkt."""
    P = np.array(pfad, float); i = int(np.argmin(np.linalg.norm(P - np.array(punkt, float), axis=1)))
    tg = P[min(i + 1, len(P) - 1)] - P[max(i - 1, 0)]; tg /= np.linalg.norm(tg)
    u = np.cross(tg, (0.0, 0.0, 1.0) if abs(tg[2]) < 0.9 else (1.0, 0.0, 0.0)); u /= np.linalg.norm(u); v = np.cross(tg, u)
    lot = C.flach((150, 156, 150), "ls_loetnaht", 0.55, 0.75, n=8)
    ring = [form(P[i] + 0.0453 * (math.cos(a) * u + math.sin(a) * v)) for a in np.linspace(0, 2 * math.pi, 33)]
    schlauch(m, lot, ring, 0.0017, segs=16)


def _rohrbox(m, pfad, r=0.047):
    P = np.array(pfad, float)
    n = max(1, min(len(P) - 1, int(np.linalg.norm(np.diff(P, axis=0), axis=1).sum() / 0.25)))
    for teil in np.array_split(np.arange(len(P)), n):
        Q = P[teil[0]:teil[-1] + 2]; lo = Q.min(0) - r; hi = Q.max(0) + r
        m.cols.append(("box", (max(lo[0], -0.5), min(hi[0], 0.5), max(Q[:, 1].min(), 0.0), min(Q[:, 1].max() + 0.001, 1.0), max(lo[2], -0.5), min(hi[2], 0.5))))


def muffe(m, st, x, z, y):
    """Einsteckmuffe oben (ragt 1,5 cm in die Zelle darueber)."""
    zm = zink(st)
    drehkoerper(m, zm, x, z, [(y, 0.0452), (y + 0.004, 0.0462), (y + 0.013, 0.049), (y + 0.022, 0.049), (y + 0.024, 0.047), (y + 0.028, 0.041), (y + 0.039, 0.0405), (y + 0.039, 0.037), (y, 0.037)])


def wulstring(m, st, x, z, y, r=0.045):
    drehkoerper(m, zink(st), x, z, [(y - 0.007 * math.cos(a), r + 0.0028 * math.sin(a) ** 0.6) for a in np.linspace(0, math.pi, 11)[:-1]] + [(y + 0.007, r)])


def verfeinern(pfad, orte, reich=0.06, schritt=0.006):
    """Pfadpunkte nahe den Dellen dichter setzen, damit sie sich im Netz abbilden."""
    P = [np.array(p, float) for p in pfad]; out = [P[0]]
    for a, b in zip(P, P[1:]):
        d = b - a; l2 = float(d @ d)
        nah = any(np.linalg.norm(a + d * min(max(float((o - a) @ d) / l2, 0.0), 1.0) - o) < reich + 0.045 for o in orte)
        n = max(1, int(math.ceil(math.sqrt(l2) / schritt))) if nah else 1
        out += [a + d * i / n for i in range(1, n + 1)]
    return out


def fallrohr(m, k, pfad, form=gleich, s_riss=None, ref=None, **kw):
    st = STUFE[k.zust]
    orte = getattr(form, "orte", [])
    if orte: pfad = verfeinern(pfad, orte)
    L = np.linalg.norm(np.diff(np.array(pfad), axis=0), axis=1).sum()
    rohr(m, zink(st), pfad, 0.045, 0.004, form=form, loch=rissloch(k, st, s_riss if s_riss is not None else L * 0.38), abw=(flaeche("rohr", st), lambda p, b: (ref - p[1]) if ref is not None else (0.62 - p[1])), **kw)
    rohr(KOL, kmat(), kduenn(pfad), 0.045, 0.004, form=form, segs=8, naht=False, kappen=False, **kw)
    _rohrbox(m, pfad)


def laubrest(m, k, x, z, y, zahl):
    for i in range(zahl):
        blatt(m, k.rng, (x + k.rng.uniform(-0.018, 0.018), y + k.rng.uniform(-0.006, 0.01), z + k.rng.uniform(-0.018, 0.018)), 0.018)


def baue_fallrohr(k, m, name):
    st = STUFE[k.zust]; zm = zink(st); X = 0.35

    def pt(y, z, x=X): return (x, y, z)
    wand = -0.44 if "vollwand" in name else 0.18
    if name in ("gerade_vollwand", "gerade_duennwand", "revision_vollwand"):
        form = rohrform(k, st, [(pt(0.8, wand + 0.045), (0, 0, -1)), (pt(0.18, wand, X + 0.045), (-1, 0, 0))])
        fallrohr(m, k, kurve(pt(0, wand), pt(1, wand)), form, s_riss=0.48 if name != "revision_vollwand" else 0.55, ref=(0.67 if name == "revision_vollwand" else 0.60) - 0.012)
        ys = 0.67 if name == "revision_vollwand" else 0.60
        schelle(m, k, st, wand, ys)
        drehkoerper(m, zm, X, wand, [(0.004, 0.045), (0.006, 0.0478), (0.062, 0.0478), (0.070, 0.045)])   # Steckmuffe
        wulstring(m, st, X, wand, 0.011, r=0.0468); wulstring(m, st, X, wand, 0.058, r=0.0468)
        if name == "revision_vollwand":
            f = wand + 0.04
            kiste(m, zm, 0.316, 0.384, 0.255, 0.445, f - 0.01, f + 0.01, ch=0.003)
            hm = halterblech(st)
            if st == 3:                                          # Deckel fehlt: dunkle Oeffnung, Laubpfropf
                kiste(m, gummi(), 0.328, 0.372, 0.270, 0.430, f + 0.009, f + 0.0108)
                laubrest(m, k, X, f + 0.008, 0.29, 4)
            else:
                kiste(m, zm, 0.322, 0.377, 0.264, 0.436, f + 0.008, f + 0.015, ch=0.003)
                schraube(m, st, (0.369, 0.35, f + 0.014), (0.369, 0.35, f + 0.02))
            kiste(m, hm, 0.319, 0.328, 0.307, 0.393, f + 0.011, f + 0.024, ch=0.004)
    elif name == "frei_dn100":
        z = 0.44
        form = rohrform(k, st, [(pt(0.6, z - 0.05, 0), (0, 0, 1)), (pt(0.25, z, 0.05), (-1, 0, 0))])
        rohr(m, zm, verfeinern(kurve(pt(0, z, 0), pt(1, z, 0)), getattr(form, "orte", [])), 0.05, 0.004, form=form, loch=rissloch(k, st, 0.45), abw=(flaeche("rohr", st), lambda p, b: 0.86 - p[1]))
        _rohrbox(m, [pt(0, z, 0), pt(0.5, z, 0), pt(1, z, 0)], 0.05)
        rohr(KOL, kmat(), kduenn(kurve(pt(0, z, 0), pt(1, z, 0))), 0.05, 0.004, form=form, segs=8, naht=False, kappen=False)
        wulstring(m, st, 0, z, 0.87, r=0.0502); wulstring(m, st, 0, z, 0.035, r=0.0502)
    elif name in ("auslauf_vollwand", "auslauf_duennwand"):
        o = wand + 0.44
        z = lambda v: v + o
        pfad = kurve(pt(1, wand), pt(0.30, wand), ("b", pt(0.232, z(-0.44)), pt(0.18, z(-0.405))), pt(0.09, z(-0.346)),
                     ("b", pt(0.055, z(-0.323)), pt(0.055, z(-0.297))), pt(0.055, z(-0.27)))
        form = rohrform(k, st, [(pt(0.78, wand + 0.045), (0, 0, -1)), (pt(0.12, z(-0.33)), (0, -0.7, -0.7))])
        fallrohr(m, k, pfad, form, s_riss=0.45, ref=0.578)
        schelle(m, k, st, wand, 0.59)
        for a, b in ((pfad[-3], pfad[-1]),):                      # Boerdel am Auslauf
            m.tube(zm, pt(0.055, z(-0.279)), pt(0.055, z(-0.2735)), 0.0465, segs=32, caps=False, col=False)
        laubrest(m, k, X, z(-0.30), 0.022, (0, 2, 3, 5)[st])
    elif name in ("knie_vollwand", "knie_kastenrinne"):
        if name == "knie_vollwand":
            pfad = kurve(pt(0, -0.44), pt(0.337, -0.44), ("b", pt(0.415, -0.44), pt(0.478, -0.377)), pt(0.906, 0.084),
                         ("b", pt(0.927, 0.105), pt(0.96, 0.105)), pt(1, 0.105))
            zo = 0.105; mitte = (0.69, -0.16)
        else:
            pfad = kurve(pt(0, -0.44), pt(0.337, -0.44), ("b", pt(0.419, -0.44), pt(0.4627, -0.366)), pt(0.911, 0.400),
                         ("b", pt(0.926, 0.425), pt(0.96, 0.425)), pt(1, 0.425))
            zo = 0.425; mitte = (0.69, 0.02)
        form = rohrform(k, st, [(pt(mitte[0] + 0.03, mitte[1] - 0.03), (0, -0.6, 0.6)), (pt(0.2, -0.395), (0, 0, -1))])
        fallrohr(m, k, pfad, form)
        muffe(m, st, X, zo, 0.976)
        wulstring(m, st, X, -0.44, 0.30); wulstring(m, st, X, -0.44, 0.035)
        for q_ in (pfad[0] + np.array((0, 0.337, 0)), np.array((X, 0.906 if name == "knie_vollwand" else 0.911, 0.084 if name == "knie_vollwand" else 0.400))):
            loetwulst(m, pfad, q_, form)
    elif name == "knie_duennwand_vorderzelle":
        pfad = kurve(pt(0.3768, -0.5), pt(0.871, 0.0746), ("b", pt(0.897, 0.105), pt(0.943, 0.105)), pt(1, 0.105))
        form = rohrform(k, st, [(pt(0.63, -0.24), (0, -0.65, 0.75)), (pt(0.78, -0.07), (-1, 0, 0))])
        fallrohr(m, k, pfad, form, schnitt0=(2, -0.5))
        muffe(m, st, X, 0.105, 0.976)
    elif name == "knie_duennwand_wandzelle":
        pfad = kurve(pt(0, 0.18), pt(0.057, 0.18), ("b", pt(0.097, 0.18), pt(0.126, 0.213)), pt(0.3768, 0.5))
        form = rohrform(k, st, [(pt(0.23, 0.33), (0, -0.65, 0.75)), (pt(0.15, 0.24), (-1, 0, 0))])
        fallrohr(m, k, pfad, form, schnitt1=(2, 0.5), s_riss=0.25)
        wulstring(m, st, X, 0.18, 0.03)
    elif name == "bodeneinlauf_dn110":
        z = -0.44
        form = rohrform(k, st, [(pt(0.25, z + 0.055), (0, 0, -1)), (pt(0.86, z, X + 0.045), (-1, 0, 0))])
        drehkoerper(m, zm, X, z, [(0.0, 0.055), (0.22, 0.055), (0.46, 0.055), (0.475, 0.0585), (0.524, 0.060), (0.53, 0.061), (0.546, 0.061), (0.548, 0.059),
                                  (0.61, 0.056), (0.77, 0.045), (0.94, 0.045), (1.0, 0.045)], segs=32, form=form)
        drehkoerper(m, zm, X, z, [(1.0, 0.041), (0.61, 0.041), (0.46, 0.050), (0.0, 0.050)], segs=32, form=form)
        drehkoerper(KOL, kmat(), X, z, [(0.0, 0.055), (0.46, 0.055), (0.53, 0.061), (0.77, 0.045), (1.0, 0.045)], segs=8, form=form)
        for y, a, b in ((0.0, 0.050, 0.055), (1.0, 0.041, 0.045)): drehkoerper(m, zm, X, z, [(y, a), (y, b)] if y else [(y, b), (y, a)], segs=32)
        wulstring(m, st, X, z, 0.035, r=0.055); wulstring(m, st, X, z, 0.77)
        if st: laubrest(m, k, X, z, 0.985, st + 1)
        m.cols.append(("box", (0.29, 0.41, 0.0, 1.0, z - 0.06, z + 0.06)))
    elif name == "kastenrinne_ablauf":
        kasten(k, m, [np.array(a, float) for a in GERADE_K], [VORN], (0.22, 0.55), 0.880, 1.000, ablauf=0.35, halter_h=(0.876, 0.939))
        _boxen(m, GERADE_K, [VORN], 0.075, 0.88, 1.0)
        m.cols.append(("box", (0.305, 0.395, 0.0, 0.88, 0.38, 0.47)))


# ------------------------------------------------------------------ Familie
NAMEN = (["dachrinne_halbrund_" + ("" if n.endswith("ecke") and n != "ecke" else "bestand_") + n for n in HALBRUND]
         + ["dachrinne_kasten_bestand_" + n for n in KASTEN]
         + ["dachrinne_rund_bestand_" + n for n in ("gross", "klein")]
         + ["fallrohr_" + n for n in ("auslauf_duennwand", "auslauf_vollwand", "bodeneinlauf_dn110", "frei_dn100", "gerade_duennwand", "gerade_vollwand",
                                      "kastenrinne_ablauf", "knie_duennwand_vorderzelle", "knie_duennwand_wandzelle", "knie_kastenrinne",
                                      "knie_vollwand", "revision_vollwand")])
FAM = Familie("ls_block", varianten=NAMEN, groessen=["1x1"], lagen=(), tiefe=1.0, id_muster="{praefix}_{variante}_{groesse}{_zust}",
              funktion="statisch", quellen=["ambientCG CC0 (Metal027, Ground110)", "eigene Texturen"])


_KOLL = {}


@FAM.bauen
def baue(k):
    global KOL, LEICHT
    KOL = _KOLL[k.id] = Mesh()
    m = Mesh(); v = k.variante
    LEICHT = v.startswith("dachrinne_") or v == "fallrohr_kastenrinne_ablauf"
    if v.startswith("dachrinne_halbrund_"): baue_halbrund(k, m, v.replace("dachrinne_halbrund_", "").replace("bestand_", ""))
    elif v.startswith("dachrinne_kasten_"): baue_kasten(k, m, v.replace("dachrinne_kasten_bestand_", ""))
    elif v.startswith("dachrinne_rund_"): baue_rund(k, m, v.replace("dachrinne_rund_bestand_", ""))
    else: baue_fallrohr(k, m, v.replace("fallrohr_", ""))
    return Teil(m, extras=dict(textur_quelle=QUELLE))


_block = FAM.block


def _block_mit_netz(variante, groesse, lage, zust, out):
    glbbau.EXTERN_TEX["dir"] = os.path.join(out, "tex")
    res = _block(variante, groesse, lage, zust, out)
    datei = os.path.join(out, res["name"] + ".glb")
    schreibe_kollision(datei, _KOLL.pop(res["name"])); res["bytes"] = os.path.getsize(datei)
    return res


FAM.block = _block_mit_netz

if __name__ == "__main__":
    raise SystemExit(FAM.main())
