#!/usr/bin/env python3
"""P48 MUSTER Beton- und Stahlbeton-Wandbloecke (Master v19 Kap. 04d/13d). Noch nicht ausgerollt: Index und Spielcode bleiben unveraendert.
Zelle 1 x 1 x 1 m, Ursprung unten Mitte, Front +Z, alles in der Zelle. IDs wie die vorhandenen Wandsets (ls_block_wandset_beton_*/_stahlbeton_*).
Sichtflaeche = Hoehenfeld: Fugenfase, Kantenabplatzer, Ankerkonen, Ausbrueche sind echte Geometrie; je Block ein gebackenes Bild (1024 Texel/m).
Texturen: Poly Haven concrete_wall_006 (Beton) und concrete_layers_02 (Stahlbeton), beide CC0 und schon im Spiel (Lords Wahl 16.12.), Alterung selbst gerechnet.
Aufruf: python p48_beton_muster.py <glb-ordner> [--tafel ziel.jpg arbeitsordner]"""
import io, json, math, os, subprocess, sys, zlib
import numpy as np
from PIL import Image, ImageDraw, ImageFont
import glbbau
from glbbau import Mesh, Mat, write_glb

WURZEL = os.path.dirname(os.path.dirname(os.path.dirname(os.path.abspath(__file__))))
SCANS = os.path.join(WURZEL, "game", "assets", "materials", "beton")
N = 1024
SCAN = {"beton": "concrete_wall_006", "stahlbeton": "concrete_layers_02"}
CHARAKTER = os.environ.get("LS_BETON_ALT") != "1"      # v2 18.12.: Fleckung, Regenlaeufer, mehr Ankerloecher, Kantenabplatzer auch an Vollbloecken, Spritzwasser an Ecke/Voll v3
ZUST = ("heil", "verwittert", "beschaedigt", "zerstoert")
FENSTER = (-0.36, 0.36, 0.16, 0.84)            # wie die vorhandenen Fensterbloecke (Oeffnung 0,72 x 0,68 m)
X = ((np.arange(N) + 0.5) / N - 0.5)[None, :].repeat(N, 0).astype(np.float32)
Y = (1.0 - (np.arange(N) + 0.5) / N)[:, None].repeat(N, 1).astype(np.float32)


# ------------------------------------------------------------------ Helfer
def rng_(*k):
    return np.random.default_rng(zlib.crc32("|".join(map(str, k)).encode()))


def rauschen(sx, sy, *k):
    """Kachelbares Rauschen 0..1 (Mittel 0,5); sx/sy = Merkmalsgroesse in Pixeln."""
    f = np.fft.rfft2(rng_(*k).standard_normal((N, N)))
    ky = np.fft.fftfreq(N)[:, None]; kx = np.fft.rfftfreq(N)[None, :]
    a = np.fft.irfft2(f * np.exp(-((kx * sx) ** 2 + (ky * sy) ** 2) * 8), s=(N, N)).astype(np.float32)
    a = (a - a.mean()) / (a.std() + 1e-9); return np.clip(0.5 + a * 0.18, 0, 1)


def weich(a, s):
    f = np.fft.rfft2(a); ky = np.fft.fftfreq(a.shape[0])[:, None]; kx = np.fft.rfftfreq(a.shape[1])[None, :]
    return np.fft.irfft2(f * np.exp(-2 * (math.pi * s) ** 2 * (kx ** 2 + ky ** 2)), s=a.shape).astype(np.float32)


def stufe(x, a, b):
    t = np.clip((x - a) / (b - a), 0, 1); return t * t * (3 - 2 * t)


def mix(a, c, m):
    m = np.clip(m, 0, 1)[..., None]; return a * (1 - m) + np.asarray(c, np.float32) * m


def jpg(a, q=82):
    b = io.BytesIO(); Image.fromarray(np.clip(a, 0, 255).astype(np.uint8)).save(b, "JPEG", quality=q); return b.getvalue()


def mat(name, farbe, normal, rough, metal=0.0, ao=None):
    r = np.broadcast_to(rough, farbe.shape[:2]); m = np.broadcast_to(metal, farbe.shape[:2]); o = np.ones_like(r) if ao is None else ao
    return Mat(name, name, custom=(jpg(farbe), jpg(normal * 127.5 + 127.5), jpg(np.stack([o, r, m], -1)[::2, ::2] * 255, 80)), metal=1.0, rough=1.0, uv=1.0)


def normale_aus(h, kraft):
    """Normalen (GL, y oben) aus Hoehenfeld in Metern, Bildzeile 0 = oben."""
    gx = np.gradient(h, axis=1) * N * kraft; gy = -np.gradient(h, axis=0) * N * kraft
    n = np.stack([-gx, -gy, np.ones_like(h)], -1); return n / np.linalg.norm(n, axis=2, keepdims=True)


def normalen_mischen(a, b):
    n = np.stack([a[..., 0] + b[..., 0], a[..., 1] + b[..., 1], a[..., 2] * b[..., 2]], -1)
    return n / np.linalg.norm(n, axis=2, keepdims=True)


# ------------------------------------------------------------------ Grundbild aus dem Scan
_scan = {}
def scan(art):
    if art not in _scan:
        p = os.path.join(SCANS, SCAN[art])
        d = {k: np.asarray(Image.open(p + "_%s_2k.jpg" % k).convert("RGB"), np.float32) for k in ("diff", "nor_gl", "arm")}
        if art == "stahlbeton":       # im Spiel dunkler und neutraler als Beton (gemessen im Spielbild v35: 118/118/119 gegen 135/131/129)
            d["diff"] = d["diff"] * (np.array((114.3, 114.3, 112.6), np.float32) / d["diff"].mean((0, 1)))
        _scan[art] = d
    return _scan[art]


def periodisch(a, achse):
    """Kachelbar durch Ueberblendung mit der um die halbe Breite verschobenen Kopie, Kontrast bleibt."""
    n = a.shape[achse]; w = 1 - np.abs(np.arange(n) - (n - 1) / 2) / (n / 2); w = stufe(w, 0.05, 0.45)
    w = w.reshape([-1 if i == achse else 1 for i in range(a.ndim)]); b = np.roll(a, n // 2, achse); m = a.mean((0, 1))
    return m + ((a - m) * w + (b - m) * (1 - w)) / np.sqrt(w * w + (1 - w) * (1 - w))


_fugen = []
def brettfugen():
    """Zwei Brettfugen (dunkle Zeilen) im Abstand rund 1 m: oben und unten schneiden = senkrecht kachelbar."""
    if not _fugen:
        z = scan("stahlbeton")["diff"].mean((1, 2)); g = np.convolve(z, np.ones(5) / 5, "same") - np.convolve(z, np.ones(61) / 61, "same")
        y0 = 60 + int(np.argmin(g[60:940])); y1 = y0 + 940 + int(np.argmin(g[y0 + 940:min(y0 + 1110, 2040)])); _fugen.extend((y0, y1))
    return _fugen


AUSSCHNITT = {1: (520, 1000), 2: (1010, 1010), 3: (40, 990), 4: (760, 940)}       # wall_006: x, y (ohne die Ankerloecher des Scans)
def _ausschnitt(art, var, karte):
    a = scan(art)[karte]
    if art == "beton":
        x, y = AUSSCHNITT[var]; c = a[y:y + N, x:x + N]
        c = np.asarray(Image.fromarray(c.astype(np.uint8)).resize((N, N)), np.float32) if c.shape[:2] != (N, N) else c
        c = periodisch(periodisch(c, 1), 0)
    else:
        y0, y1 = brettfugen(); x = (0, 530, 960, 300)[var - 1]; c = a[y0:y1][:, (np.arange(N) + x) % a.shape[1]]
        c = np.asarray(Image.fromarray(c.astype(np.uint8)).resize((N, N), Image.LANCZOS), np.float32)
        c = periodisch(c, 1)
    if var in (2, 4):
        c = c[:, ::-1].copy()
        if karte == "nor_gl": c[..., 0] = 255 - c[..., 0]
    return c


_grund = {}
def grund(art, var):
    """(Farbe, Normale, Rauheit). Alle Varianten sind am Blockrand gleich wie Variante 1 und innen verschieden;
    grosse Helligkeitsflecken des Scans sind gedaempft, damit sich 1 m nicht wiederholt. Mittelton = Scan (= ALT)."""
    if (art, var) in _grund: return _grund[(art, var)]
    rand = np.minimum(0.5 - np.abs(X), np.minimum(Y, 1 - Y)) if art == "beton" else 0.5 - np.abs(X)
    innen = stufe(rand + 0.16 * (rauschen(70, 70, "innen", var) - 0.5), 0.025, 0.17)[..., None]
    k = {}
    for karte in ("diff", "nor_gl", "arm"):
        a = _ausschnitt(art, 1, karte)
        if var > 1: a = a * (1 - innen) + _ausschnitt(art, var, karte) * innen
        k[karte] = a
    c = k["diff"]; L = c.mean(2); c = c * (1 - 0.65 * (weich(L, 75) - L.mean()) / np.maximum(weich(L, 75), 1))[..., None]
    soll = scan(art)["diff"].mean((0, 1))
    c = c * (soll / c.mean((0, 1)))
    c = c * (1 + innen * (0.11 * (rauschen(230, 190, art, "wolke", var) - 0.5))[..., None])     # je Variante eigene Tonwolken, am Rand null
    n = k["nor_gl"] / 127.5 - 1; n /= np.linalg.norm(n, axis=2, keepdims=True)
    _grund[(art, var)] = (c.astype(np.float32), n.astype(np.float32), np.clip(k["arm"][..., 1] / 255, 0.55, 0.95).astype(np.float32))
    return _grund[(art, var)]


# ------------------------------------------------------------------ Schaeden (dasselbe Feld fuer Geometrie und Bild)
def abplatzer(cx, cy, rx, ry, tief, *k):
    """Tiefe in m und Maske eines ausgefransten Ausbruchs; flache Sohle, steiler Rand."""
    q = np.hypot((X - cx) / rx, (Y - cy) / ry) + 1.5 * (rauschen(45, 45, "rand", *k) - 0.5) + 0.5 * (rauschen(11, 11, "rand2", *k) - 0.5)
    m = 1 - stufe(q, 0.86, 1.02)
    return m * tief * (0.45 + 0.55 * stufe(1 - q, 0.0, 0.7) + 0.5 * (rauschen(30, 30, "sohle", *k) - 0.5)), m


ANKER = {"beton": ({1: [(-0.25, 0.72), (0.25, 0.72)], 2: [(-0.25, 0.28), (0.25, 0.28)], 3: [(0.25, 0.28), (-0.25, 0.72)], 4: [(0.0, 0.50)]} if CHARAKTER else {1: [(-0.25, 0.72), (0.25, 0.72)], 2: [], 3: [(0.25, 0.28)], 4: []}),
         "stahlbeton": {v: [(-0.25, 0.52), (0.25, 0.52)] for v in (1, 2, 3, 4)}}
AR = {"beton": 0.022, "stahlbeton": 0.027}


def schadensliste(art, form, zust, var):
    r = rng_("schaden", art, form, zust, var); L = []
    if zust in ("beschaedigt", "zerstoert"):
        if art == "beton":
            L = [(-0.22, 0.66, 0.15, 0.11, 0.045), (0.27, 0.22, 0.12, 0.15, 0.04), (0.40, 0.93, 0.13, 0.07, 0.035)]
        else:       # Bewehrung: groessere, flache Abplatzungen ueber den Staeben
            L = [(-0.14, 0.60, 0.24, 0.17, 0.055), (0.24, 0.23, 0.17, 0.12, 0.05)]
    elif zust == "verwittert":
        L = [(float(r.uniform(-0.3, 0.3)), float(r.uniform(0.15, 0.85)), 0.035, 0.028, 0.012) for _ in range(2)]
    return L


_bild = {}
def sichtflaeche(art, form, zust, var, fuge):
    """Backt die Sichtflaeche: (Mat, Tiefenfeld D in m)."""
    key = (art, form, zust, var, fuge)
    if key in _bild: return _bild[key]
    c, n, rough = grund(art, var); c = c.copy(); rough = rough.copy()
    D = np.zeros((N, N), np.float32); H = np.zeros((N, N), np.float32)        # D = Geometrie, H = Feinrelief nur im Bild
    alt = {"heil": 0.25, "verwittert": 1.0, "beschaedigt": 1.0, "zerstoert": 1.0}[zust]
    k = (art, form, zust, var)
    fein = rauschen(5, 5, "fein", *k); mittel = rauschen(38, 38, "mittel", *k); gross = rauschen(190, 190, "gross", *k)
    # Grundalterung: heil = gebraucht, ab verwittert deutlich
    flecken = stufe(gross * 0.6 + mittel * 0.4, 0.56, 0.74)
    c = mix(c, (70, 66, 58), flecken * (0.10 + 0.24 * alt))
    if alt > 0.5:
        c *= (0.95 + 0.06 * (fein - 0.5))[..., None]
        gruen = stufe(rauschen(120, 90, "algen", *k) * 0.7 + rauschen(14, 14, "algen2", *k) * 0.3 + 0.22 * (0.5 - Y), 0.60, 0.74)
        c = mix(c, (84, 90, 62), gruen * 0.45)
    # Regenspuren: senkrecht, ungleich lang, keine Wiederholung am Rand
    rand_x = stufe(0.5 - np.abs(X), 0.02, 0.09)
    spur = stufe(rauschen(19, 420, "spur", *k) + 0.45 * (rauschen(55, 260, "spur2", *k) - 0.5), 0.56, 0.86) * stufe(rauschen(220, 160, "spur3", *k), 0.35, 0.65) * stufe(rauschen(120, 140, "spur4", *k) + 0.5 * (Y - 0.5), 0.34, 0.62)
    c = mix(c, (58, 55, 48), spur * rand_x * (0.09 + 0.25 * alt))

    def fahne(x0, y0, laenge, breite, farbe, staerke, seed):
        nonlocal c
        wob = (rauschen(300, 45, "wob", seed, *k) - 0.5) * 0.035
        t = np.clip((y0 - Y) / laenge, 0, 1); b = breite * (0.6 + 0.8 * t)
        m = np.exp(-((X - x0 - wob * t) / b) ** 2) * (Y < y0) * (1 - t) ** 1.3 * (0.45 + 1.1 * rauschen(5, 90, "fahne", seed, *k))
        m += np.exp(-((X - x0) / (breite * 1.5)) ** 2 - ((Y - y0) / (breite * 1.1)) ** 2) * 0.7
        c = mix(c, farbe, m * staerke)

    r = rng_("fahnen", *k)
    # Ankerkonen: Schatten im Trichter, dunkler Ring; Stahlbeton mit Rost
    for i, (ax, ay) in enumerate(ANKER[art][var] if form != "fenster" else [(a, b) for a, b in ANKER[art][var] if abs(a) > 0.4]):
        rr = np.hypot(X - ax, Y - ay); R = AR[art]
        c = mix(c, (60, 57, 52), (1 - stufe(rr, R * 0.92, R * 1.05)) * 0.45)
        c *= (1 - 0.30 * (1 - stufe(rr, R * 0.4, R * 0.55)))[..., None]
        c *= (1 - 0.22 * np.exp(-((rr - R * 1.25) / (R * 0.22)) ** 2))[..., None]
        rostig = art == "stahlbeton" and (zust != "heil" and (var != 3 or i == 0) or zust == "heil" and var in (2, 4) and i == var // 4)
        if rostig:
            st = 0.45 if zust == "heil" else 0.85
            fahne(ax, ay - R * 0.6, float(r.uniform(0.09, 0.14) if zust == "heil" else r.uniform(0.18, min(0.42, ay))), 0.010 if zust == "heil" else 0.015, (128, 76, 40), st, i)
            c = mix(c, (110, 64, 34), np.exp(-((rr - R * 0.9) / (R * 0.45)) ** 2) * st * (0.4 + mittel))
        elif zust != "heil" or art == "beton":
            fahne(ax, ay - R * 0.7, float(r.uniform(0.12, 0.30)), 0.009, (62, 57, 48), 0.25 + 0.35 * alt, 10 + i)
    # Fugenfase (Arbeitsfuge) an der Oberkante
    if fuge:
        t = np.clip(1 - (1 - Y) / 0.010, 0, 1); D = np.maximum(D, 0.009 * t)
        c *= (1 - 0.24 * stufe(t, 0.35, 1.0))[..., None]
        fahne(float(r.uniform(-0.3, 0.3)), 0.99, float(r.uniform(0.2, 0.5)), 0.022, (66, 61, 50), 0.12 + 0.4 * alt, 30)
    if CHARAKTER:
        # Fleckung aus dem CC0-Scan: anderer Ausschnitt des Scans, tiefpassgefiltert, als grosse Tonflecken ueber die Flaeche
        L2 = _ausschnitt(art, var % 4 + 1, "diff").mean(2); bl = np.clip((weich(L2, 34) - L2.mean()) / max(float(L2.std()), 1.0), -2, 2)
        c = c * (1 + (0.09 + 0.11 * alt) * bl)[..., None]
        # Regenlaeufer unter der Oberkante: dunkle Bahnen mit hellem Auswaschungssaum (Kalk), ungleich lang
        for i in range(4 + int(3 * alt)):
            x0 = float(r.uniform(-0.42, 0.42)); ln = float(r.uniform(0.30, 0.85))
            fahne(x0 + 0.022, 0.996, ln * 0.8, 0.007, (178, 174, 162), 0.16 + 0.12 * alt, 60 + 2 * i)
            fahne(x0, 0.996, ln, float(r.uniform(0.012, 0.028)), (50, 47, 41), 0.26 + 0.30 * alt, 61 + 2 * i)
    # Haarrisse
    if zust != "heil":
        im = Image.new("L", (N, N), 0); d = ImageDraw.Draw(im); rr_ = rng_("riss", *k)
        for _ in range({"verwittert": 2, "beschaedigt": 5, "zerstoert": 7}[zust]):
            p = np.array((rr_.uniform(0.15, 0.85), rr_.uniform(0.1, 0.9))) * N; w = rr_.uniform(0, 2 * math.pi); pts = [tuple(p)]
            for _s in range(int(rr_.integers(10, 26))):
                w += rr_.normal(0, 0.45); p = p + 17 * np.array((math.cos(w), math.sin(w))); pts.append(tuple(np.clip(p, 30, N - 30)))
            d.line(pts, fill=255, width=2 if zust == "verwittert" else 3)
        riss = weich(np.asarray(im, np.float32) / 255, 0.8)
        c = mix(c, (38, 35, 31), riss * 0.9); H -= riss * 0.003
    # Ausbrueche: Zuschlagkorn sichtbar
    for i, (cx, cy, rx, ry, tief) in enumerate(schadensliste(art, form, zust, var)):
        d, m = abplatzer(cx, cy, rx, ry, tief, i, *k)
        D = np.maximum(D, d)
        korn = rauschen(15, 13, "korn", i, *k); korn2 = rauschen(6, 6, "korn2", i, *k)
        innen = np.zeros_like(c) + c.mean((0, 1)) * np.array((1.02, 0.98, 0.92), np.float32)
        innen *= (0.92 + 0.5 * (korn2 - 0.5))[..., None]
        innen = mix(innen, (168, 158, 140), stufe(korn, 0.66, 0.72) * 0.5)
        innen = mix(innen, (86, 76, 64), stufe(1 - korn, 0.68, 0.74) * 0.55)
        if art == "stahlbeton": innen = mix(innen, (126, 80, 48), stufe(rauschen(60, 90, "rostinnen", i, *k), 0.52, 0.72) * 0.65)
        c = mix(c, innen, stufe(m, 0.15, 0.6))
        kante = stufe(m, 0.05, 0.4) * (1 - stufe(m, 0.5, 0.95))
        c *= (1 - 0.16 * kante)[..., None]
        H += m * ((korn - 0.5) * 0.012 + (korn2 - 0.5) * 0.004); rough = rough * (1 - m) + 0.95 * m
        if art == "stahlbeton" and tief > 0.03:
            for dx in (-0.08, 0.05):
                fahne(cx + dx, cy - ry * 0.75, float(r.uniform(0.15, 0.35)), 0.016, (124, 72, 38), 0.8, 40 + i * 3 + int(dx > 0))
    if CHARAKTER:
        for i, (cx, cy, rx, ry, tief) in enumerate(schadensliste(art, form, zust, var)):
            if cy - ry > 0.12:
                for dx in (-0.4, 0.3): fahne(cx + dx * rx, cy - ry * 0.9, float(r.uniform(0.15, 0.40)), 0.018, (48, 45, 39), 0.5, 80 + 2 * i + int(dx > 0))
    # Kleine Kantenabplatzer an freien Kanten
    kanten = []
    if form == "sockel": kanten = [(-0.31, 0.0, 0.07, 0.030), (0.18, 0.0, 0.045, 0.022), (0.41, 0.005, 0.03, 0.018)]
    if form == "fenster": kanten = [(FENSTER[0], 0.52, 0.030, 0.055), (FENSTER[1], 0.40, 0.022, 0.05), (0.11, FENSTER[2], 0.055, 0.026)]
    if form == "voll" and CHARAKTER: kanten = [(-0.5 if var % 2 else 0.5, 0.25 + 0.12 * var, 0.035, 0.07), (-0.22 + 0.1 * var, 0.999, 0.07, 0.028)]
    if form == "ecke": kanten = [(0.5, 0.63, 0.05, 0.09), (0.5, 0.25, 0.04, 0.05), (0.49, 0.97, 0.06, 0.035)]
    for i, (cx, cy, rx, ry) in enumerate(kanten):
        d, m = abplatzer(cx, cy, rx * (1.0 + 0.5 * (zust != "heil")), ry * (1.0 + 0.5 * (zust != "heil")), 0.016 if zust == "heil" else 0.028, "k%d" % i, *k)
        D = np.maximum(D, d)
        korn = rauschen(10, 10, "kk", i, *k)
        c = mix(c, c.mean((0, 1)) * np.array((1.08, 1.04, 0.97), np.float32), m * 0.6); c *= (1 + m * (korn - 0.5) * 0.45)[..., None]
        H += m * (korn - 0.5) * 0.008
    # Poren (Lunker)
    lunker = stufe(rauschen(4, 4, "lunker", *k), 0.83, 0.90) * stufe(rauschen(90, 90, "lunker2", *k), 0.45, 0.7)
    c *= (1 - 0.30 * lunker)[..., None]; H -= lunker * 0.0022
    # Oeffnung: Schmutzfahnen unter den Sohlbankecken (innerhalb der Zelle; laengere Fahnen setzt das Spiel als Decal)
    if form == "fenster":
        for i, x0 in enumerate((FENSTER[0] + 0.015, FENSTER[1] - 0.02, -0.05)):
            fahne(x0, FENSTER[2] - 0.012, (0.16, 0.15, 0.09)[i], (0.024, 0.028, 0.060)[i], (46, 42, 34), (0.92, 0.9, 0.5)[i], 50 + i)
    # Spritzwassersockel
    if form == "sockel" or (form == "ecke" and var == 2) or (CHARAKTER and form == "ecke"):
        kante = 0.23 + 0.11 * (rauschen(150, 500, "sp", *k) - 0.5) + 0.07 * (rauschen(24, 24, "sp2", *k) - 0.5)
        nass = 1 - stufe(Y - kante, -0.025, 0.015)
        c = mix(c, c * np.array((0.66, 0.66, 0.56), np.float32), nass * (0.75 + 0.25 * mittel))
        dreck = nass * stufe(mittel + 0.9 * (0.14 - Y), 0.50, 0.75)
        c = mix(c, (88, 80, 62), dreck * 0.45)
        tropfen = stufe(rauschen(7, 9, "tr", *k), 0.73, 0.80) * stufe(kante + 0.17 - Y, 0.0, 0.14)
        c = mix(c, (80, 68, 50), tropfen * 0.7)
        moos = stufe(rauschen(45, 30, "moos", *k) + 1.6 * (0.07 - Y), 0.62, 0.74)
        c = mix(c, (76, 86, 50), moos * (0.45 + 0.4 * alt))
        salz = np.exp(-((Y - kante) / 0.012) ** 2) * stufe(rauschen(35, 20, "salz", *k), 0.45, 0.7)
        c = mix(c, (176, 172, 160), salz * (0.18 + 0.25 * alt))
    nn = normalen_mischen(n, normale_aus(H + 0.35 * weich(D, 3), 0.9))
    name = "ls_%sbild_%s_%s_v%d%s" % (art, form, zust, var, "_f" if fuge else "")       # nicht "ls_beton_*": sonst ersetzt der Spiel-Shader das Bild
    ao = np.clip(1 - D * 5.0, 0.55, 1)
    DG = weich(np.pad(D, 40, mode="edge"), 8)[40:-40, 40:-40]
    if fuge: DG = np.maximum(DG, 0.009 * np.clip(1 - (1 - Y) / 0.010, 0, 1))
    _bild[key] = (mat(name, c, nn, rough, 0.0, ao), np.maximum(DG, 0))
    return _bild[key]


_seite = {}
def seitenmat(art, zust):
    """Seiten, Ruecken, Deckflaeche und Laibung: ruhiges Grundbild ohne Einzelmerkmale."""
    if (art, zust) not in _seite:
        c, n, r = grund(art, 1); c = c.copy(); alt = 0.25 if zust == "heil" else 1.0
        c = mix(c, (70, 66, 58), stufe(rauschen(190, 190, art, "seite"), 0.55, 0.75) * (0.10 + 0.25 * alt))
        c = mix(c, (58, 55, 48), stufe(rauschen(13, 420, art, "seitespur"), 0.62, 0.85) * (0.06 + 0.25 * alt))
        _seite[(art, zust)] = mat("ls_%sbild_seite_%s" % (art, zust), c, n, r)
    return _seite[(art, zust)]


_bruch = {}
def bruchmat(art):
    if art not in _bruch:
        korn = rauschen(34, 30, art, "bk"); korn2 = rauschen(9, 9, art, "bk2")
        c = np.zeros((N, N, 3), np.float32) + scan(art)["diff"].mean((0, 1)) * np.array((1.0, 0.96, 0.9), np.float32)
        c *= (0.85 + 0.7 * (korn2 - 0.5))[..., None]
        c = mix(c, (160, 150, 132), stufe(korn, 0.66, 0.72) * 0.8); c = mix(c, (72, 62, 52), stufe(1 - korn, 0.66, 0.72) * 0.85)
        _bruch[art] = mat("ls_%sbild_bruch" % art, c, normale_aus((korn - 0.5) * 0.03 + (korn2 - 0.5) * 0.008, 0.8), 0.95)
    return _bruch[art]


_rost = []
def rostmat():
    if not _rost:
        a = rauschen(18, 18, "rost"); b = rauschen(4, 4, "rost2")
        c = np.zeros((N, N, 3), np.float32) + (92, 52, 30)
        c = mix(c, (140, 82, 42), stufe(a, 0.52, 0.7)); c = mix(c, (52, 38, 30), stufe(1 - a, 0.55, 0.72)); c *= (0.9 + 0.6 * (b - 0.5))[..., None]
        _rost.append(mat("ls_bewehrung_rost", c[::2, ::2], normale_aus((b - 0.5) * 0.004, 0.7)[::2, ::2], 0.75, 0.35))
    return _rost[0]


# ------------------------------------------------------------------ Geometrie
def wert(F, x, y):
    px = min(max((x + 0.5) * N - 0.5, 0), N - 1); py = min(max((1 - y) * N - 0.5, 0), N - 1)
    i, j = int(px), int(py); i1, j1 = min(i + 1, N - 1), min(j + 1, N - 1); fx, fy = px - i, py - j
    return float((F[j, i] * (1 - fx) + F[j, i1] * fx) * (1 - fy) + (F[j1, i] * (1 - fx) + F[j1, i1] * fx) * fy)


def linien(a, b, teile, extra=()):
    L = [a + (b - a) * i / teile for i in range(teile + 1)]
    for e in extra:
        L = [v for v in L if v in (a, b) or abs(v - e) > (b - a) / teile * 0.45]
        L.append(e)
    return sorted(set(round(v, 5) for v in L))


def tri(m, mt, p, uv, hint):
    a, b, c = (np.asarray(v, float) for v in p); n = np.cross(b - a, c - a); l = np.linalg.norm(n)
    if l < 1e-10: return
    n /= l
    if np.dot(n, hint) < 0: b, c = c, b; uv = [uv[0], uv[2], uv[1]]; n = -n
    m._add(mt, [a, b, c], [n] * 3, list(uv))


def viereck(m, mt, p, uv, hint):
    tri(m, mt, (p[0], p[1], p[2]), (uv[0], uv[1], uv[2]), hint); tri(m, mt, (p[0], p[2], p[3]), (uv[0], uv[2], uv[3]), hint)


def uv_front(p): return (p[0] + 0.5, 1 - p[1])
def uv_seite(p, n):
    ax = int(np.argmax(np.abs(n)))
    return (p[2], 1 - p[1]) if ax == 0 else (p[0], p[2]) if ax == 1 else (p[0], 1 - p[1])


def flach_viereck(m, mt, p, hint):
    viereck(m, mt, p, [uv_seite(q, hint) for q in p], hint)


def gitterflaeche(m, mf, D, xs, ys, frei, punkt, anker=(), R=0.022):
    """Sichtflaeche als Gitter. frei(i, j) = Zelle vorhanden; punkt(i, j) = Eckpunkt; anker = runde Trichter (30 mm tief)."""
    loecher = []
    for ax, ay in anker:
        i0 = max(i for i, v in enumerate(xs) if v <= ax - R * 1.25); i1 = min(i for i, v in enumerate(xs) if v >= ax + R * 1.25)
        j0 = max(j for j, v in enumerate(ys) if v <= ay - R * 1.25); j1 = min(j for j, v in enumerate(ys) if v >= ay + R * 1.25)
        if all(frei(i, j) for i in range(i0, i1) for j in range(j0, j1)): loecher.append((ax, ay, i0, i1, j0, j1))
    for j in range(len(ys) - 1):
        for i in range(len(xs) - 1):
            if not frei(i, j) or any(l[2] <= i < l[3] and l[4] <= j < l[5] for l in loecher): continue
            p = [punkt(i, j), punkt(i + 1, j), punkt(i + 1, j + 1), punkt(i, j + 1)]
            viereck(m, mf, p, [uv_front(q) for q in p], (0, 0, 1))
    for ax, ay, i0, i1, j0, j1 in loecher:
        rand = [(i, j0) for i in range(i0, i1)] + [(i1, j) for j in range(j0, j1)] + [(i, j1) for i in range(i1, i0, -1)] + [(i0, j) for j in range(j1, j0, -1)]
        aussen = [punkt(*r) for r in rand]; z0 = min(p[2] for p in aussen)
        ringe = [aussen]
        for r, tief in ((R, 0.0), (R * 0.62, 0.028), (0.0, 0.028)):
            ring = []
            for p in aussen:
                w = math.atan2(p[1] - ay, p[0] - ax); ring.append((ax + r * math.cos(w), ay + r * math.sin(w), z0 - tief))
            ringe.append(ring)
        for a, b in zip(ringe, ringe[1:]):
            for k in range(len(rand)):
                q = [a[k], a[(k + 1) % len(rand)], b[(k + 1) % len(rand)], b[k]]
                for t in ((0, 1, 2), (0, 2, 3)):
                    A, B, C = (np.asarray(q[v], float) for v in t); n = np.cross(B - A, C - A)
                    if np.linalg.norm(n) < 1e-10: continue
                    tri(m, mf, (A, B, C), [uv_front(v) for v in (A, B, C)], n if n[2] >= 0 else -n)


def stab(m, pts, r=0.008):
    mt = rostmat()
    for a, b in zip(pts, pts[1:]):
        m.tube(mt, a, b, r, segs=6, caps=True, col=False)


def brocken(m, mt, r, x0, x1, n, z0=0.05, z1=0.40):
    """Lose Bruchstuecke am Boden der Zelle: verzerrte, gedrehte Quader."""
    for _ in range(n):
        g = r.uniform(0.04, 0.11); c = np.array((r.uniform(x0 + g, x1 - g), 0.0, r.uniform(z0, z1)))
        ecken = np.array([[(i - 0.5) * g * 1.4, (j - 0.5) * g * 0.8, (k - 0.5) * g] for i in (0, 1) for j in (0, 1) for k in (0, 1)]) + r.uniform(-g * 0.25, g * 0.25, (8, 3))
        a = r.uniform(0, 6.3); b = r.uniform(-0.4, 0.4)
        Ry = np.array(((math.cos(a), 0, math.sin(a)), (0, 1, 0), (-math.sin(a), 0, math.cos(a)))); Rz = np.array(((math.cos(b), -math.sin(b), 0), (math.sin(b), math.cos(b), 0), (0, 0, 1)))
        e = ecken @ (Ry @ Rz).T; e[:, 1] -= e[:, 1].min(); e += c; e = np.clip(e, (-0.499, 0, -0.499), (0.499, 0.999, 0.499)); mitte = e.mean(0)
        for f in ((0, 1, 3, 2), (4, 6, 7, 5), (0, 4, 5, 1), (2, 3, 7, 6), (0, 2, 6, 4), (1, 5, 7, 3)):
            p = [e[i] for i in f]; h = np.mean(p, 0) - mitte
            flach_viereck(m, mt, p, h / np.linalg.norm(h))


def name_von(art, form, zust, var=1):
    return "ls_block_wandset_%s_%s%s_1x1%s" % (art, form, "" if var == 1 else "_v%d" % var, "" if zust == "heil" else "_" + zust)


def bau(art, form, zust, var=1, fuge=False):
    m = Mesh(); r = rng_("bau", art, form, zust, var)
    fuge = fuge or form == "sockel" or (form == "ecke" and var == 2)       # Arbeitsfuge ueber Sockel und Sockel-Ecke
    mf, D = sichtflaeche(art, form, zust, var, fuge); ms = seitenmat(art, zust)
    anker = ANKER[art][var] if form != "fenster" else []
    anker2 = ANKER[art][1 if var == 2 else 3]
    teile = 30 if zust == "zerstoert" else 30 if form in ("ecke", "fenster") else 46
    ex, ey = [], []
    for ax, ay in anker: ex += [ax - AR[art] * 1.3, ax + AR[art] * 1.3]; ey += [ay - AR[art] * 1.3, ay + AR[art] * 1.3]
    if form == "ecke":
        for ax, ay in ANKER[art][1 if var == 2 else 3]: ex += [ax - AR[art] * 1.3, ax + AR[art] * 1.3]; ey += [ay - AR[art] * 1.3, ay + AR[art] * 1.3]
    if fuge: ey.append(1 - 0.010)
    F = FENSTER; fase = 0.014
    if form == "fenster": ex += [F[0] - fase, F[1] + fase]; ey += [F[2] - fase - 0.006, F[3] + fase]
    xs = linien(-0.5, 0.5, teile, ex); ys = linien(0.0, 1.0, teile, ey)
    weg = set()
    if zust == "zerstoert":
        q = np.hypot((X - 0.09) / 0.31, (Y - 0.47) / 0.36) + 0.9 * (rauschen(80, 80, "loch", art) - 0.5) + 0.35 * (rauschen(22, 22, "loch2", art) - 0.5)
        for j in range(len(ys) - 1):
            for i in range(len(xs) - 1):
                cx, cy = (xs[i] + xs[i + 1]) / 2, (ys[j] + ys[j + 1]) / 2
                if wert(q, cx, cy) < 1.0: weg.add((i, j))
    if form == "fenster":
        for j in range(len(ys) - 1):
            for i in range(len(xs) - 1):
                if F[0] - fase - 1e-4 < (xs[i] + xs[i + 1]) / 2 < F[1] + fase and F[2] - fase - 0.0061 < (ys[j] + ys[j + 1]) / 2 < F[3] + fase: weg.add((i, j))
    nx, ny = len(xs) - 1, len(ys) - 1
    frei = lambda i, j: 0 <= i < nx and 0 <= j < ny and (i, j) not in weg
    if form == "ecke":
        mf2, D2 = sichtflaeche(art, "sockel" if var == 2 else "voll", zust, 1 if var == 2 else 3, fuge)
        # gemeinsame Kantenlinie beider Sichtflaechen: Fase plus ausgebrochene Stellen
        kante = lambda y: max(0.006 + wert(D, 0.498, y), 0.006)
    kontur = {}
    if zust == "zerstoert":       # Eckpunkte am Lochrand auf die Kontur q = 1 ziehen (keine Treppenstufen)
        for j in range(ny + 1):
            for i in range(nx + 1):
                z_ = [(a, b) in weg for a in (i - 1, i) for b in (j - 1, j) if 0 <= a < nx and 0 <= b < ny]
                if not (any(z_) and not all(z_)): continue
                x, y = xs[i], ys[j]
                for _ in range(4):
                    e = 0.012; gx = (wert(q, x + e, y) - wert(q, x - e, y)) / (2 * e); gy = (wert(q, x, y + e) - wert(q, x, y - e)) / (2 * e)
                    t = (wert(q, x, y) - 1.0) / (gx * gx + gy * gy + 1e-6)
                    x = min(max(x - t * gx, xs[i] - 0.7 / teile), xs[i] + 0.7 / teile); y = min(max(y - t * gy, ys[j] - 0.7 / teile), ys[j] + 0.7 / teile)
                if i in (0, nx): x = xs[i]
                if j in (0, ny): y = ys[j]
                kontur[(i, j)] = (min(max(x, -0.5), 0.5), min(max(y, 0.0), 1.0))
    def punkt(i, j):
        x, y = kontur.get((i, j), (xs[i], ys[j])); d = wert(D, x, y)
        if form == "ecke" and i == nx: k = kante(y); return (0.5 - k, y, 0.5 - k)
        if form == "ecke": x = min(x, 0.5 - kante(y))
        return (x, y, 0.5 - d)
    gitterflaeche(m, mf, D, xs, ys, frei, punkt, anker, AR[art])
    if form == "ecke":
        def punkt2(i, j):
            y = ys[j]
            if i == 0: k = kante(y); return (-0.5 + k, y, 0.5 - k)
            return (max(xs[i], -0.5 + kante(y)), y, 0.5 - wert(D2, xs[i], y))
        tmp = Mesh(); gitterflaeche(tmp, mf2, D2, xs, ys, lambda i, j: 0 <= i < nx and 0 <= j < ny, punkt2, anker2, AR[art])
        dreh = lambda p: (p[2], p[1], -p[0])              # +90 Grad um y: Front wird Seite +X
        for mt, d in tmp.prims.items():
            for t in range(0, len(d["I"]), 3):
                idx = d["I"][t:t + 3]
                m._add(mt, [dreh(d["P"][v]) for v in idx], [dreh(d["N"][v]) for v in idx], [d["T"][v] for v in idx])
    # Raender: von der Sichtflaeche nach hinten (dicht, auch wo Ecken ausgebrochen sind)
    hinten = -0.5
    def rand(pa, pb, mt, hint, tief=None):
        qa = (pa[0], pa[1], hinten); qb = (pb[0], pb[1], hinten)
        if tief is None: flach_viereck(m, mt, (pa, pb, qb, qa), hint)
        else:             # Bruchkante: drei unregelmaessige Schritte nach hinten; UV laeuft an der Kante entlang (keine Streifen)
            def mitte(p, z):
                h = zlib.crc32(("%.3f|%.3f|%.2f" % (p[0], p[1], z)).encode())
                return (min(max(p[0] + ((h % 101) / 100 - 0.5) * 0.09 * (abs(p[0]) < 0.49), -0.5), 0.5), min(max(p[1] + ((h // 101 % 101) / 100 - 0.5) * 0.09 * (0.01 < p[1] < 0.99), 0), 1), z + ((h // 10201 % 101) / 100 - 0.5) * 0.12)
            stufen = [(pa, pb), (mitte(pa, 0.27), mitte(pb, 0.27)), (mitte(pa, 0.0), mitte(pb, 0.0)), (mitte(pa, -0.27), mitte(pb, -0.27)), (qa, qb)]
            for (a0, b0), (a1, b1) in zip(stufen, stufen[1:]):
                p = (a0, b0, b1, a1)
                for t in ((0, 1, 2), (0, 2, 3)):
                    A, B, C = (np.asarray(p[v], float) for v in t); nf = np.cross(B - A, C - A)
                    tri(m, mt, (A, B, C), [uv_seite(v, nf) for v in (A, B, C)], hint)
    for i in range(nx):
        for j in range(ny):
            if not frei(i, j): continue
            for di, dj, e0, e1, hint in ((-1, 0, (i, j), (i, j + 1), (-1, 0, 0)), (1, 0, (i + 1, j), (i + 1, j + 1), (1, 0, 0)), (0, -1, (i, j), (i + 1, j), (0, -1, 0)), (0, 1, (i, j + 1), (i + 1, j + 1), (0, 1, 0))):
                if frei(i + di, j + dj): continue
                aussen = not (0 <= i + di < nx and 0 <= j + dj < ny)
                pa, pb = punkt(*e0), punkt(*e1)
                if form == "ecke" and aussen and hint[0] == 1: continue        # dort sitzt die zweite Sichtflaeche
                if aussen:
                    if form == "ecke" and hint[1] != 0:
                        yk = pa[1]; flach_viereck(m, ms, (pa, pb, (pb[0], yk, hinten), (pa[0], yk, hinten)), hint)
                    else: rand(pa, pb, ms, hint)
                elif zust == "zerstoert": rand(pa, pb, bruchmat(art), hint, tief=True)
    if form == "ecke":
        # Deckel/Boden an der Eckseite und Rueckseite
        for y, h in ((0.0, -1), (1.0, 1)):
            k = kante(y)
            tri(m, ms, ((0.5 - k, y, 0.5 - k), (0.5 - k, y, hinten), (0.5, y, hinten)), [(0.5 - k, 0.5 - k), (0.5 - k, hinten), (0.5, hinten)], (0, h, 0))
            tri(m, ms, ((0.5 - k, y, 0.5 - k), (0.5, y, hinten), (0.5 - wert(D2, 0.498, y) * 0, y, 0.5 - k)), [(0.5 - k, 0.5 - k), (0.5, hinten), (0.5, 0.5 - k)], (0, h, 0))
        flach_viereck(m, ms, ((0.5, 0, -0.5), (0.5, 1, -0.5), (-0.5, 1, -0.5), (-0.5, 0, -0.5)), (0, 0, -1))
    elif form == "fenster":
        # Laibung mit Fase, Sohlbank mit Gefaelle und Tropfkante, alles in der Zelle
        o = (F[0] - fase, F[1] + fase, F[2] - fase - 0.006, F[3] + fase)
        aussen = [(o[0], o[2], 0.5), (o[1], o[2], 0.5), (o[1], o[3], 0.5), (o[0], o[3], 0.5)]
        innen = [(F[0], F[2] - 0.018, 0.5 - fase), (F[1], F[2] - 0.018, 0.5 - fase), (F[1], F[3], 0.5 - fase), (F[0], F[3], 0.5 - fase)]
        tief = [(F[0], F[2], -0.5), (F[1], F[2], -0.5), (F[1], F[3], -0.5), (F[0], F[3], -0.5)]
        for a, b in ((0, 1), (1, 2), (2, 3), (3, 0)):
            h = [(0, 1, 0), (-1, 0, 0), (0, -1, 0), (1, 0, 0)][a]
            flach_viereck(m, ms, (aussen[a], aussen[b], innen[b], innen[a]), (h[0] * 0.7, h[1] * 0.7, 0.7))
            flach_viereck(m, ms, (innen[a], innen[b], tief[b], tief[a]), h)
        # Rueckseite als Rahmen um die Oeffnung
        for x0, x1, y0, y1 in ((-0.5, 0.5, 0, F[2]), (-0.5, 0.5, F[3], 1), (-0.5, F[0], F[2], F[3]), (F[1], 0.5, F[2], F[3])):
            flach_viereck(m, ms, ((x0, y0, -0.5), (x1, y0, -0.5), (x1, y1, -0.5), (x0, y1, -0.5)), (0, 0, -1))
    else:
        for i in range(nx):
            for j in range(ny):
                if not frei(i, j): continue
                p = [(punkt(a, b)[0], punkt(a, b)[1], -0.5) for a, b in ((i, j), (i + 1, j), (i + 1, j + 1), (i, j + 1))]
                if zust == "zerstoert": flach_viereck(m, ms, p, (0, 0, -1))
        if zust != "zerstoert": flach_viereck(m, ms, ((-0.5, 0, -0.5), (0.5, 0, -0.5), (0.5, 1, -0.5), (-0.5, 1, -0.5)), (0, 0, -1))
    # Bewehrung (nur Stahlbeton) und Bruchstuecke
    if art == "stahlbeton" and zust == "beschaedigt":
        for cx, cy, rx, ry, t in schadensliste(art, form, zust, var):
            z = 0.5 - t * 0.55
            def lauf(fest, a, b, quer):
                pts = []
                for u in np.linspace(a, b, 9):
                    x, y = (u, fest) if quer else (fest, u)
                    d = wert(D, x, y); pts.append((x, y, (z if d > t * 0.3 else 0.5 - d - 0.012) + (0.004 if quer else -0.004)))
                stab(m, pts, 0.0075)
            for yy in (cy - ry * 0.35, cy + ry * 0.35): lauf(yy, cx - rx * 0.95, cx + rx * 0.95, True)
            for xx in (cx - rx * 0.4, cx + rx * 0.3): lauf(xx, cy - ry * 0.95, cy + ry * 0.95, False)
    if art == "stahlbeton" and zust == "zerstoert":
        def q_(cx, cy): return math.hypot((cx - 0.09) / 0.31, (cy - 0.47) / 0.36)
        for quer, fest, von, bis in ((True, 0.31, -0.33, 0.47), (True, 0.60, -0.33, 0.47), (False, -0.04, 0.05, 0.90), (False, 0.24, 0.05, 0.90)):
            for seite, start in ((1, von), (-1, bis)):
                laenge = r.uniform(0.13, 0.30); pts = []
                biege = r.uniform(-0.09, 0.09); vor = r.uniform(-0.02, 0.09)
                for t in np.linspace(0, 1, 6):
                    u = start + seite * laenge * t * 1.3; v = fest + biege * t ** 2.2
                    x, y = (u, v) if quer else (v, u)
                    pts.append((min(max(x, -0.48), 0.48), min(max(y, 0.02), 0.98), min(0.42 + vor * t ** 2 + (0.006 if quer else -0.006), 0.492)))
                stab(m, pts, 0.008)
    if zust == "zerstoert":
        brocken(m, bruchmat(art), r, -0.3, 0.42, 11)
    elif zust == "beschaedigt" and form == "voll":
        pass
    # Kollision
    z = (-0.5, 0.5)
    if zust == "zerstoert":
        boxen = [(-0.5, 0.5, 0.0, 0.14), (-0.5, -0.24, 0.14, 1.0), (0.38, 0.5, 0.14, 0.8), (-0.24, 0.12, 0.82, 1.0)]
    elif form == "fenster":
        boxen = [(-0.5, 0.5, 0.0, F[2]), (-0.5, 0.5, F[3], 1.0), (-0.5, F[0], F[2], F[3]), (F[1], 0.5, F[2], F[3])]
    else: boxen = [(-0.5, 0.5, 0.0, 1.0)]
    m.cols = [("box", b + z) for b in boxen]
    return name_von(art, form, zust, var), m


def masse(m):
    P = np.vstack([np.array(d["P"]) for d in m.prims.values() if d["P"]]); return P.min(0), P.max(0)


PLAN = ([("voll", "heil", v) for v in (1, 2, 3, 4)] + [("voll", z, 1) for z in ZUST[1:]] + [("voll", "verwittert", v) for v in (2, 3)] +
        [(f, z, v) for f, v in (("sockel", 1), ("ecke", 1), ("ecke", 2), ("fenster", 1)) for z in ("heil", "verwittert")])


def liefern(aus):
    os.makedirs(aus, exist_ok=True); alle = {}; glbbau.EXTERN_TEX["dir"] = os.path.join(aus, "tex")
    for art in ("beton", "stahlbeton"):
        for form, zust, var in PLAN:
            name, m = bau(art, form, zust, var, fuge=(var == 4))
            lo, hi = masse(m)
            assert lo[0] >= -0.5005 and hi[0] <= 0.5005 and lo[1] >= -0.0005 and hi[1] <= 1.0005 and lo[2] >= -0.5005 and hi[2] <= 0.5005, (name, lo, hi)
            n = sum(len(d["I"]) // 3 for d in m.prims.values()); assert n <= 8000, (name, n)
            mm = [round(float(hi[i] - lo[i]), 3) for i in range(3)]
            write_glb(os.path.join(aus, name + ".glb"), name, m, extras=dict(masse_m=mm, textur_quelle="cc0:polyhaven %s + eigene Alterung" % SCAN[art]))
            alle[(art, form, zust, var)] = m
            print(name, mm, n, "Dreiecke", len(m.prims), "Materialien", flush=True)
    glbbau.EXTERN_TEX["dir"] = None
    return alle


if __name__ == "__main__":
    alle = liefern(sys.argv[1])
    if "--tafel" in sys.argv:
        import p48_beton_muster_tafel as T
        i = sys.argv.index("--tafel"); T.tafel(sys.argv[i + 1], sys.argv[i + 2], alle)
