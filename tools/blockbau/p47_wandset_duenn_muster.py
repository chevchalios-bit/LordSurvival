#!/usr/bin/env python3
"""P47 MUSTER duenne Hauswand-Sets Holz und Wellblech (Lord: 4 cm dick; Master v19 Kap. 04d/13d). Noch nicht ausgerollt, Index und Spiel bleiben unveraendert.
Aufbau (Zelle 1x1x1, Ursprung unten Mitte, Front +Z, Wand buendig an der Aussenflaeche): Unterkonstruktion z 0,460..0,478, Haut z 0,478..0,500.
Holz: Stuelpschalung (8 Bretter) auf Staendern, Riegeln und Strebe. Wellblech: 13 Wellen je Meter, 18 mm tief, auf drei Riegeln.
IDs wie die alten Wandsets (ls_block_wandset_holz_*/_wellblech_*). Texturen: eigen (periodisch, numpy), Holzmaserung mit Detail aus ambientCG Planks037A (CC0), Sockel Concrete034 (CC0).
Wiederholung, Brettstoesse, Naegel und Schaeden waehlt das Spiel nach WELTPOSITION (assets/materials/wandduenn.gdshader, WandsetStein).
Die Geometrie ist dafuer in allen Zustaenden voll; der Shader erkennt die Teile am AO-Wert der ORM-Textur (Klasse: Brett 0,9 / Blech 0,8 / Sockel 0,7).
Lagen wie bei den Fenstern: ohne Suffix (Haut buendig z 0,50), _vorn (Wandmitte z 0,40), _mitte (z 0,00), _hinten (z -0,42).
Aufruf: python p47_wandset_duenn_muster.py <glb-ordner> [--tafel ziel.jpg arbeitsordner]"""
import os, sys, math, json, zlib, subprocess
import numpy as np
from PIL import Image, ImageDraw, ImageFont
import glbbau
from glbbau import Mesh, Mat, write_glb
import cc0mat as C
import phmat
from p2_ausstattung import rot_x, rot_y, rot_z

Z0, ZU, ZF = 0.460, 0.478, 0.500          # Rueckseite, Grenze Unterkonstruktion/Haut, Aussenflaeche
ZUST = ("heil", "verwittert", "beschaedigt", "zerstoert")
STUFE = {"heil": 0.25, "verwittert": 0.95, "beschaedigt": 0.95, "zerstoert": 1.0}
FORMEN = ("voll", "halb_unten", "viertel_ul", "ecke", "ende", "sockel", "giebel_unten_links", "giebel_unten_rechts", "sturz")
BEREICH = {"voll": (-0.5, 0.5, 0.0, 1.0), "halb_unten": (-0.5, 0.5, 0.0, 0.5), "viertel_ul": (-0.5, 0.0, 0.0, 0.5), "ecke": (-0.5, 0.5, 0.0, 1.0),
           "ende": (-0.5, 0.5, 0.0, 0.945), "sockel": (-0.5, 0.5, 0.29, 1.0), "giebel_unten_links": (-0.5, 0.5, 0.0, 1.0), "giebel_unten_rechts": (-0.5, 0.5, 0.0, 1.0), "sturz": (-0.5, 0.5, 0.765, 1.0)}
NPF = 8; BH = 1.0 / NPF                   # Bretter je Meter
# Texturvariante je Form (voll: eigene Bloecke _v2.._v4). Alle Varianten sind an der Blockgrenze gleich (u = 0,5), damit sie beliebig nebeneinander passen.
TEXVAR = {"voll": 1, "sockel": 2, "halb_unten": 3, "sturz": 4, "ende": 2, "ecke": 3, "viertel_ul": 4, "giebel_unten_links": 4, "giebel_unten_rechts": 2}
_TV = [1]


# Vollbloecke: Grundform und _v2.._v4 sind ruhig (nur andere Maserung, Nagellage und Brettstoesse) und fuer die Flaeche gedacht.
# Auffaellige Einzelmerkmale haben nur die seltenen Varianten: Holz _v5 Ersatzbretter, _v6 dunkle, _v7 graue Bretter, _v8 Rest vom roten Anstrich;
# Wellblech _v5 Flickblech, _v6 Rostfeld, _v7 Rostlaeufer. Das Spiel waehlt Varianten nicht selbst: jede ist eine eigene ID, die man setzt.
RUHIG = (2, 3, 4)
MERKMAL = {"holz": (5, 6, 7, 8), "wellblech": (5, 6, 7)}
# Flickstuecke der seltenen Holzvarianten (nur voll heil): Reihe -> (x von, x bis, Sorte). Alle enden vor der Blockgrenze (|x| <= 0,36).
FLICKSTUECK = {5: {2: (-0.36, -0.03, "ersatz"), 5: (-0.08, 0.34, "ersatz")},
               6: {0: (-0.34, 0.27, "dunkel"), 1: (0.02, 0.36, "dunkel"), 3: (-0.31, -0.12, "dunkel")},
               7: {4: (0.04, 0.36, "grau"), 6: (-0.36, 0.13, "grau")}}
LAGEN = {"mitte": 0.0, "vorn": 0.40, "hinten": -0.42}       # Wandebene wie bei den Fenstern (p25); "alt" = ohne Suffix, buendig an der Aussenflaeche
_PATCH = [0]                                  # Merkmalsvariante 5..8 eines vollen heilen Blocks, sonst 0


def top_x(form, x):
    """Obergrenze an Schraegen (Giebel); sonst unbegrenzt."""
    return 0.5 - x if form == "giebel_unten_links" else x + 0.5 if form == "giebel_unten_rechts" else 9.0


def grenzblende(n, breite):
    """1 an der Blockgrenze (Bildspalte n/2, weil u = x), 0 ab 'breite' Pixeln Abstand."""
    return 1 - stufe(np.abs(np.arange(n) - n / 2), breite * 0.35, breite)[None, :]
AO_BRETT, AO_BLECH, AO_SOCKEL = 0.9, 0.8, 0.7   # Teilklasse fuer den Spiel-Shader (wandduenn.gdshader)
NW = 13; WL = 1.0 / NW; WD = 0.018; WZ = 0.4775; RIEGEL = (0.09, 0.50, 0.91)


# ------------------------------------------------------------------ Texturen (periodisch in u)
def rauschen(rng, h, w, sx, sy):
    """Kachelbares Rauschen 0..1; sx/sy = Merkmalsgroesse in Pixeln."""
    f = np.fft.rfft2(rng.standard_normal((h, w)))
    ky = np.fft.fftfreq(h)[:, None]; kx = np.fft.rfftfreq(w)[None, :]
    a = np.fft.irfft2(f * np.exp(-((kx * sx) ** 2 + (ky * sy) ** 2) * 8), s=(h, w))
    a = (a - a.mean()) / (a.std() + 1e-9); return np.clip(0.5 + a * 0.18, 0, 1)


def stufe(x, a, b):
    t = np.clip((x - a) / (b - a), 0, 1); return t * t * (3 - 2 * t)


def mix(a, c, m):
    return a * (1 - m[..., None]) + np.asarray(c, np.float32) * m[..., None]


def mat_aus(name, farbe, hoehe, rough, metal, kraft=1.0, ao=None):
    gx = (np.roll(hoehe, -1, 1) - np.roll(hoehe, 1, 1)) * kraft; gy = np.gradient(hoehe, axis=0) * 2 * kraft
    n = np.stack([-gx, gy, np.ones_like(gx)], -1); n /= np.linalg.norm(n, axis=2, keepdims=True)
    orm = np.stack([np.ones_like(rough) if ao is None else ao, rough, metal], -1)
    def j(a, q):
        import io
        b = io.BytesIO(); Image.fromarray(np.clip(a, 0, 255).astype(np.uint8)).save(b, "JPEG", quality=q); return b.getvalue()
    return Mat(name, name, custom=(j(farbe, 90), j(n * 127.5 + 127.5, 90), j(orm * 255, 88)), metal=1.0, rough=1.0, uv=1.0)


_scan = None
def scanmaserung(rng, h, w):
    """Helligkeitsdetail einer Brettzeile aus dem CC0-Scan, ueber die Naht ueberblendet."""
    global _scan
    if _scan is None:
        im = np.asarray(Image.open(C.ROOT + "Planks037A/Planks037A_1K-JPG_Color.jpg").convert("L"), np.float32); _scan = im
    y = int(rng.integers(0, 950)); x = int(rng.integers(0, 400))
    st = _scan[y:y + 56, x:x + 600]
    st = np.asarray(Image.fromarray(st.astype(np.uint8)).resize((w + w // 8, h), Image.BICUBIC), np.float32)
    n = w // 8; t = np.linspace(0, 1, n)[None, :]; out = st[:, :w].copy(); out[:, :n] = st[:, w:w + n] * (1 - t) + st[:, :n] * t
    return np.clip((out - out.mean()) / (out.std() + 1e-6), -2.5, 2.5)


_HC = {}
def _holz_felder(zust, k, sorte, tv):
    """Ein Brett 1,00 x 0,139 m (1024 x 144 px): Farbe, Hoehe, Rauheit. Ton nach den alten Wandsets (gedecktes Dunkelbraun)."""
    w, h = 1024, 144; rng = np.random.default_rng(zlib.crc32(("h%d%s%d" % (k, sorte, tv)).encode())); st = STUFE[zust]
    vg = 0                                                      # v2 18.12.: Vergrauung der untersten Bretter (lasur_g1 mild, lasur_g2 stark): Spritzwasser, UV
    if sorte.startswith("lasur_g"): vg = int(sorte[-1]); sorte = "lasur"; st = min(st + 0.45 * vg, 1.3)
    X, Y = np.meshgrid(np.arange(w), np.arange(h))
    warp = rauschen(rng, h, w, 420, 50)
    d2 = np.zeros((h, w)); ast = np.zeros((h, w))
    for _ in range(int(rng.integers(0, 3))):                    # Aeste: Maserung weicht leicht aus
        cx, cy, r = rng.uniform(0, w), rng.uniform(35, h - 35), rng.uniform(7, 13)
        dx = (X - cx + w / 2) % w - w / 2; q = np.hypot(dx / 1.9, Y - cy) / r
        d2 += np.exp(-q ** 2 / 3) * r * 0.45 * np.sign(Y - cy); ast = np.maximum(ast, 1 - stufe(q, 0.6, 1.05))
    faser = rauschen(rng, h, w, 150, 2.6); fein = rauschen(rng, h, w, 14, 2.0); scan = scanmaserung(rng, h, w)
    # Jahresringe: weit, laengs, mit lang gezogenen Boegen ("Fladern") statt enger Parallelstreifen
    phase = (Y - d2 + (warp - 0.5) * 34) / 27.0 + (rauschen(rng, h, w, 380, 30) - 0.5) * 3.2
    jahr = (0.5 + 0.5 * np.sin(phase * 2 * math.pi)) ** 6 * (0.25 + 1.5 * rauschen(rng, h, w, 220, 30))
    basis = {"lasur": [(104, 82, 62), (94, 74, 58), (114, 92, 72), (88, 72, 58), (108, 86, 68)][k % 5], "rot": (104, 82, 62), "ersatz": (142, 118, 90), "eck": (86, 68, 52),
             "dunkel": (92, 73, 58), "grau": (116, 110, 99)}[sorte]   # v3 18.12.: "dunkel" (_v6) ca. 35 % heller (vorher 68, 54, 43)
    a = np.ones((h, w, 3), np.float32) * np.array(basis, np.float32)
    ruhig = 0.35 if sorte == "eck" else 0.75                        # Eckbrett: kaum Streifen
    faser = 0.5 + (faser - 0.5) * ruhig
    a *= (1.0 - 0.24 * jahr + 0.22 * (faser - 0.5) + 0.10 * (fein - 0.5) + 0.03 * scan + 0.20 * (rauschen(rng, h, w, 200, 60) - 0.5))[..., None]
    a = mix(a, (46, 32, 22), ast * 0.85)
    silber = stufe(rauschen(rng, h, w, 260, 34) * 0.75 + faser * 0.25 + Y / h * 0.10, 0.80 - 0.40 * st, 0.98 - 0.30 * st) * (0.25 if sorte == "eck" else 1.0)
    grau = np.array((124, 121, 113), np.float32) * (1.0 - 0.14 * jahr + 0.5 * (faser - 0.5) + 0.2 * (fein - 0.5))[..., None]
    if zust == "heil" and sorte != "eck": silber = silber * (0.5 + 0.25 * vg)
    a = a * (1 - silber[..., None] * 0.85) + grau * silber[..., None] * 0.85
    if sorte == "rot":                                           # Handschrift: Rest vom alten Scheunenrot, blaettert ab
        lack = stufe(rauschen(rng, h, w, 70, 16) * 0.7 + rauschen(rng, h, w, 14, 5) * 0.3, 0.55 + 0.07 * st, 0.60 + 0.07 * st)
        a = mix(a, (112, 48, 38), lack * 0.82)
    riss = stufe(rauschen(rng, h, w, 110, 1.2), 0.79 - 0.09 * st, 0.88 - 0.09 * st)
    a = mix(a, (34, 26, 20), riss * 0.8)
    if sorte != "eck":
        schmutz = stufe(Y / h + 0.25 * (rauschen(rng, h, w, 25, 14) - 0.5), 0.80, 1.02)
        a = mix(a, (50, 45, 36), schmutz * (0.35 + 0.3 * st))
        a *= (1 - 0.30 * stufe(1 - Y / h, 0.87, 1.0))[..., None]      # Schattenfuge unter dem oberen Brett
    a = a * (1 - 0.10 * st)
    hoehe = jahr * 0.35 + faser * 0.9 + fein * 0.4 - riss * 2.2 - ast * 0.3
    return a, hoehe, 0.74 + 0.18 * silber + 0.05 * fein


def holz(zust, k, sorte="lasur", tv=None):
    tv = _TV[0] if tv is None else tv
    key = (zust, k, sorte, tv)
    if key in _HC: return _HC[key]
    a, hoehe, rough = _holz_felder(zust, k, sorte, tv)
    m = mat_aus("ls_brett_%s_%d_%s_t%d" % (sorte, k, zust, tv), a, hoehe, rough, np.zeros(a.shape[:2]), 0.55,
                np.full(a.shape[:2], 1.0 if sorte == "eck" else AO_BRETT))
    _HC[key] = m; return m


_WC = {}
FLICK = (0.04, 0.37, 0.06, 0.40)          # x0, x1, y0, y1 des Flickblechs


def blech(zust, flick=False, tv=None, flecken=0):
    """Verzinktes Wellblech 1 x 1 m (1024 px). heil: blaugrau, wenig Rost an den Schrauben; verwittert+: stumpf, dunkel, grosse Rostfelder."""
    tv = 1 if flick else (_TV[0] if tv is None else tv)
    key = (zust, flick, tv, flecken)
    if key in _WC: return _WC[key]
    a, hoehe, rough, metal = blech_bild(zust, flick, tv, flecken)
    m = mat_aus("ls_wellblech_%s%s_t%d_%d" % ("flick_" if flick else "", zust, tv, flecken), a, hoehe, np.clip(rough, 0, 1), np.clip(metal, 0, 1), 0.45, np.full((1024, 1024), 1.0 if flick else AO_BLECH))
    _WC[key] = m; return m


def blech_bild(zust, flick, tv, flecken=0):
    a, hoehe, rough, metal = _blech_felder(zust, flick, tv, flecken)
    if tv != 1:                                                   # an der Blockgrenze wie die Grundvariante
        b, hb, rb, mb = _blech_felder(zust, False, 1); g = grenzblende(1024, 100)
        g = np.maximum(g, grenzblende(1024, 80).T[(np.arange(1024) + 512) % 1024, :])     # auch oben/unten: keine Stufe zwischen den Reihen
        a = a * (1 - g[..., None]) + b * g[..., None]; hoehe = hoehe * (1 - g) + hb * g; rough = rough * (1 - g) + rb * g; metal = metal * (1 - g) + mb * g
    return a, hoehe, rough, metal


def _blech_felder(zust, flick, tv, flecken=0):
    n = 1024; st = STUFE[zust] + (0.0 if zust != "heil" else 0.05); alt = zust != "heil"; rng = np.random.default_rng(4711 + 97 * tv + flick)
    X, Y = np.meshgrid(np.arange(n), np.arange(n)); u = X / n; y = 1.0 - (Y + 0.5) / n
    blume = rauschen(rng, n, n, 26, 26) * 0.6 + rauschen(rng, n, n, 9, 9) * 0.4
    walz = rauschen(rng, n, n, 5, 500); gross = rauschen(rng, n, n, 260, 340); korn = rauschen(rng, n, n, 3, 3)
    a = np.ones((n, n, 3), np.float32) * np.array((78, 96, 72) if flick else (58, 62, 63) if alt else (84, 95, 99), np.float32)
    a *= (1 + 0.30 * (blume - 0.5) + 0.14 * (walz - 0.5) + (0.34 if alt else 0.20) * (gross - 0.5) + 0.08 * (korn - 0.5))[..., None]
    if not flick:
        a *= (1 - 0.07 * (u < 0.5))[..., None]
        naht = np.exp(-((u - 0.5) * 1000 / 5.0) ** 2); a *= (1 - 0.40 * naht)[..., None]
    rough = 0.40 + 0.22 * blume; metal = np.full((n, n), 0.55 if not flick else 0.2)
    weiss = stufe(rauschen(rng, n, n, 90, 130) * 0.7 + korn * 0.3, 0.80 - 0.16 * st, 0.97 - 0.12 * st)       # Weissrost / stumpf
    a = mix(a, (128, 132, 128), weiss * 0.35); rough = rough + 0.3 * weiss; metal = metal * (1 - 0.6 * weiss)
    lauf = stufe(rauschen(rng, n, n, 9, 260), 0.66, 0.90) * stufe(rauschen(rng, n, n, 120, 200), 0.40, 0.72)    # Schmutzlaeufer
    a = mix(a, (84, 74, 60), lauf * (0.30 + 0.35 * st))
    rost = np.zeros((n, n)); r1 = rauschen(rng, n, n, 7, 7); r2 = rauschen(rng, n, n, 3, 30)
    for k in range(0, NW, 2):
        sx = ((-0.5 + (k + 0.5) * WL) % 1.0)
        for sy in RIEGEL:
            sk = 0.25 + 1.6 * rng.random() ** 2
            dx = ((u - sx + 0.5) % 1.0 - 0.5) * 1000; dy = (sy - y) * 1000            # mm, dy>0 = unterhalb
            hof = 1 - stufe(np.hypot(dx, dy) / (9 + 9 * st * sk) + 0.7 * (r1 - 0.5), 0.5, 1.2)
            L = (25 + 220 * st * sk * rng.random())
            fahne = np.exp(-((dx + 14 * (r2 - 0.5)) / (3 + 3.5 * sk * st)) ** 2) * (dy > 0) * np.clip(1 - dy / L, 0, 1) ** 0.7
            rost = np.maximum(rost, np.clip(hof * 0.95 + fahne * 0.9, 0, 1) * min(1, 0.55 + 0.5 * sk * st))
    fleck = rauschen(rng, n, n, 70, 60) * 0.65 + r1 * 0.35
    rost = np.maximum(rost, stufe(fleck, 0.86 - 0.24 * st, 0.92 - 0.22 * st))                                     # Nester
    if alt and not flick:                                          # grosse Rostfelder: aus 5 m der Unterschied zu heil
        feld = stufe(rauschen(rng, n, n, 190, 300) * 0.62 + rauschen(rng, n, n, 45, 90) * 0.38 + 0.10 * (0.5 - y), 0.53, 0.62)
        rost = np.maximum(rost, feld * (0.78 + 0.22 * r1))
    if flick:                                                      # Rostrand um das Flickblech
        fx0, fx1, fy0, fy1 = FLICK
        rand = np.minimum(np.minimum(u - fx0, fx1 - u), np.minimum(y - fy0, fy1 - y)) * 1000
        rost = np.maximum(rost, (1 - stufe(rand + 34 * (r1 - 0.5), 8, 30)) * 0.95)
    fuss = 1 - stufe(y + 0.10 * (fleck - 0.5) + 0.03 * (r2 - 0.5), 0.01 + 0.07 * st, 0.04 + 0.16 * st)
    rost = np.maximum(rost, fuss * 0.9 * max(0.0, st - 0.7))
    if flick: rost = np.maximum(rost, stufe(r1 * 0.5 + rauschen(rng, n, n, 40, 40) * 0.5, 0.52, 0.66) * 0.85)
    mx = lambda cx: ((u - cx + 0.5) % 1.0 - 0.5)                  # Blockmitte liegt bei u = 0 (u = x)
    if flecken == 6:                                              # grosses Rostfeld in Blockmitte
        dd = np.hypot(mx(-0.04) / 0.27, (y - 0.45) / 0.31) + 1.5 * (rauschen(rng, n, n, 45, 70) - 0.5) + 0.5 * (r1 - 0.5)
        rost = np.maximum(rost, (1 - stufe(dd, 0.62, 1.05)) * (0.50 + 0.30 * r1))
    if flecken == 7:                                              # breite Rostlaeufer unter der oberen Schraubenreihe
        for cx, br, L in ((-0.23, 0.035, 0.62), (-0.08, 0.075, 0.80), (0.10, 0.028, 0.46), (0.25, 0.05, 0.70)):
            dy = 0.91 - y
            q = np.abs(mx(cx) + 0.018 * (r2 - 0.5)) / (br * (0.55 + 0.8 * np.clip(dy / L, 0, 1)))
            f = (1 - stufe(q, 0.5, 1.1)) * stufe(dy, -0.02, 0.02) * (1 - stufe(dy + 0.16 * (rauschen(rng, n, n, 14, 60) - 0.5), L * 0.55, L))
            rost = np.maximum(rost, f * (0.55 + 0.25 * r1))
    hell = np.clip(rauschen(rng, n, n, 18, 18) * 1.6 - 0.3, 0, 1)
    rfarbe = np.array((70, 44, 34), np.float32) + hell[..., None] * np.array((34, 20, 8), np.float32) + ((korn - 0.5) * 60)[..., None]
    a = a * (1 - rost[..., None]) + rfarbe * rost[..., None]
    rough = rough * (1 - rost) + 0.88 * rost; metal = metal * (1 - rost) + 0.08 * rost
    hoehe = blume * 0.25 + rost * (korn * 1.6) + walz * 0.15
    return a, hoehe, rough, metal


def bruchholz(): return C.flach((150, 116, 78), "ls_holz_bruch", 0.9)
def altholz(): return C.flach((104, 80, 56), "ls_holz_staender", 0.92)
def stahl(): return C.flach((92, 90, 88), "ls_riegel_stahl", 0.55, 0.85)
def zink(): return C.flach((96, 104, 108), "ls_zink_kante", 0.45, 0.8)
def schraube(): return C.flach((138, 132, 122), "ls_schraube", 0.4, 0.9)
_BC = {}
def spritzer(rng, a, staerke):
    """Spritzwasser am Fuss: feuchter dunkler Rand mit unruhiger Oberkante, Erdspritzer nach oben duenner werdend, Erdkruste ganz unten."""
    h, w = a.shape[:2]
    Y = np.mgrid[0:h, 0:w][0].astype(np.float32) / h                   # 0 oben, 1 unten
    kante = Y + 0.30 * (rauschen(rng, h, w, 40, h * 0.3) - 0.5) + 0.16 * (rauschen(rng, h, w, 9, 9) - 0.5)
    nass = stufe(kante, 0.52, 0.66); a = mix(a, (44, 38, 28), nass * 0.45 * min(1.0, staerke + 0.2))
    punkte = stufe(rauschen(rng, h, w, 3.0, 4.0), 0.70, 0.80) * stufe(Y + 0.2 * (rauschen(rng, h, w, 30, 30) - 0.5), 0.18, 0.85)
    grob = stufe(rauschen(rng, h, w, 7.0, 9.0), 0.76, 0.84) * stufe(Y, 0.40, 0.90)
    erde = np.clip(punkte + grob, 0, 1) * staerke
    a = mix(a, (92, 80, 60), erde * 0.8)
    kruste = stufe(kante + 0.10 * (rauschen(rng, h, w, 5, 5) - 0.5), 0.84, 0.92)
    a = mix(a, (74, 62, 45), kruste * 0.9)
    return a, np.clip(erde + kruste * 0.6, 0, 1)


def spritzzone(rng, a, tiefe):
    """Spritzwasserzone (Sockel und Schwelle, bis 29 cm): deutlich dunkler nach unten, nasse Flecken, heller Trockenrand."""
    h, w = a.shape[:2]
    Y = np.mgrid[0:h, 0:w][0].astype(np.float32) / h
    a = a * (1 - tiefe * (0.14 + 0.26 * stufe(Y + 0.25 * (rauschen(rng, h, w, 120, 50) - 0.5), 0.15, 0.85)))[..., None]
    fleck = stufe(rauschen(rng, h, w, 34, 26) * 0.7 + rauschen(rng, h, w, 9, 9) * 0.3, 0.56, 0.68)
    a = mix(a, (26, 22, 15), fleck * 0.55 * tiefe)
    salz = np.clip(1 - np.abs(Y - 0.14 - 0.30 * (rauschen(rng, h, w, 80, 40) - 0.5)) / 0.05, 0, 1) * stufe(rauschen(rng, h, w, 40, 20), 0.45, 0.75)
    return mix(a, (156, 148, 130), salz * 0.45 * tiefe)


FUSS_UNTEN, FUSS_OBEN = 0.282, 0.46      # Fussrand-Bild reicht von y 0,282 bis 0,46
FUSS_PX = 192
BLECH_UNTEN = 0.296                       # Oberkante Fussprofil
ROST_TON = 0.6                            # wie phmat rost_ton: Rost-Scan abgedunkelt = braun statt orange


def _rostkachel():
    """rusty_metal_02 (Poly Haven CC0), Kachel 0,5 m = 512 px, auf den Fussrand-Streifen (1 m x 0,178 m) gelegt."""
    im = phmat.lade("rusty_metal_02")[0].resize((512, 512), Image.LANCZOS)
    k = np.tile(np.asarray(im, np.float32), (1, 2, 1))[150:150 + 182]
    return np.asarray(Image.fromarray(k.astype(np.uint8)).resize((1024, FUSS_PX), Image.BICUBIC), np.float32)


def rost_maske(k):
    return np.clip((k[..., 0] - k[..., 2] - 25) / 70.0, 0, 1)


def fuss_kante(art, zust):
    """Oberkante der Haut am Fuss als Funktion von x (periodisch je Meter, also an der Blockgrenze gleich).
    Holz: vergraute Kante 3..5 cm in unterschiedlich langen Faserstuecken. Blech: Rost 2..15 cm, Laeufer in den Wellentaelern."""
    rng = np.random.default_rng(zlib.crc32(("fusskante%s%s" % (art, zust)).encode()))
    xs = np.arange(1024) / 1024.0
    welle_1d = lambda f: np.sin(2 * math.pi * f * xs + rng.uniform(0, 7))
    if art == "holz":
        h = np.zeros(1024); a = 0
        while a < 1024:                                              # Faserstuecke 3..14 cm, Enden laufen schraeg aus
            n = int(rng.integers(30, 140)); b = min(a + n, 1024)
            h[a:b] = 0.322 + rng.uniform(-0.006, 0.014) + rng.uniform(-0.006, 0.006) * np.linspace(-0.5, 0.5, b - a); a = b
        h = np.convolve(np.concatenate([h[-12:], h, h[:12]]), np.ones(13) / 13, "same")[12:-12]
        h += 0.0025 * welle_1d(29) + 0.0015 * welle_1d(71)
        h = np.clip(h, 0.318, 0.340)
    else:
        h = 0.032 + 0.010 * welle_1d(2) + 0.007 * welle_1d(5) + 0.004 * welle_1d(11)
        gross = dict(zip(rng.choice(NW, 3, replace=False).tolist(), (0.112, 0.070, 0.048)))
        for k in range(NW):                                          # Wellentaeler: x + 0,5 = k / NW
            d = ((xs - ((k / NW - 0.5) % 1.0) + 0.5) % 1.0) - 0.5
            e = gross.get(k, rng.uniform(0.0, 0.012)); br = rng.uniform(0.017, 0.026) if k in gross else rng.uniform(0.010, 0.020)
            h += e * np.exp(-np.abs(d / br) ** 2.6)
        km = rost_maske(_rostkachel())                                # ausgefranst nach dem Scan (zwei Zeilen: grob und fein)
        fr = (km[100] - 0.5) * 0.020 + (km[37] - 0.5) * 0.014
        h += np.convolve(np.concatenate([fr[-4:], fr, fr[:4]]), np.ones(5) / 5, "same")[4:-4]
        h = BLECH_UNTEN + np.clip(h, 0.020, 0.150)
    return lambda x: float(h[int(round((x % 1.0) * 1024)) % 1024])


def fussrand(art, zust):
    """Unterkante der Haut ueber der Schwelle (1024 x 192 px = 1 m x 0,178 m, u = x).
    Holz: Bild des untersten Bretts, nach unten vergraut und dunkler, ausgerissene Fasern. Blech: Rost aus dem CC0-Scan."""
    key = ("fussrand", art, zust)
    if key in _BC: return _BC[key]
    w, h = 1024, FUSS_PX; rng = np.random.default_rng(zlib.crc32(("fussrand%s%s" % (art, zust)).encode()))
    y = FUSS_OBEN - (np.arange(h) + 0.5) / h * (FUSS_OBEN - FUSS_UNTEN)                  # Welthoehe je Bildzeile
    Y = np.repeat(y[:, None], w, 1).astype(np.float32)
    kf = fuss_kante(art, zust); oben = np.array([kf(i / w) for i in range(w)], np.float32)[None, :]
    if art == "holz":
        voll = BH + 0.014
        ba, bh, _ = _holz_felder(zust, 2, "lasur_g2", TEXVAR["sockel"])                     # genau das Brett darunter (Reihe 2)
        zeile = np.clip(((2 * BH + voll - y) / voll * ba.shape[0]).astype(int), 0, ba.shape[0] - 1)
        a = ba[zeile].astype(np.float32); hoehe = bh[zeile].astype(np.float32)
        faser = rauschen(rng, h, w, 80, 2.6); zug = rauschen(rng, h, w, 45, 2.0); wolke = rauschen(rng, h, w, 40, 26)
        m = stufe(oben - Y + 0.022 * (faser - 0.5) + 0.006 * (wolke - 0.5), -0.002, 0.009)
        unten = 1 - stufe(Y, 0.292, 0.318)
        grau = np.ones((h, w, 3), np.float32) * np.array((76, 72, 63), np.float32)
        grau *= (1 + 0.75 * (faser - 0.5) + 0.35 * (wolke - 0.5) - 0.28 * unten)[..., None]
        a = a * (1 - (m * 0.92)[..., None]) + grau * (m * 0.92)[..., None]
        ausriss = stufe(zug, 0.74, 0.84) * (1 - stufe(Y + 0.02 * (wolke - 0.5), 0.296, 0.318))
        schatten = np.roll(ausriss, 3, axis=0) * (1 - ausriss)
        a = mix(a, (122, 104, 80), ausriss * 0.75); a = mix(a, (26, 20, 14), schatten * 0.8)
        hoehe = hoehe + faser * 0.8 * m + ausriss * 1.2 - schatten * 1.8
        rough = 0.82 + 0.08 * m; metal = np.zeros((h, w))
    else:
        k = _rostkachel(); sat = rost_maske(k); korn = k.mean(2) / 255.0
        a = k * ROST_TON
        a = (a * 0.55 + np.array((66, 41, 28), np.float32) * 0.45) * np.array((0.98, 0.93, 0.92), np.float32)
        x = np.arange(w)[None, :] / w
        tal = np.exp(-((((x * NW + 0.5 * NW) % 1.0 + 0.5) % 1.0 - 0.5) / (NW * 0.007)) ** 2)        # 1 im Wellental
        lauf = tal * stufe(rauschen(rng, h, w, 6, 60), 0.40, 0.75)
        a = a * (1 - 0.30 * lauf[..., None])
        d = oben - Y
        rand = np.where(d >= 0, 1 - stufe(d + 0.014 * (korn - 0.45), 0.0, 0.030), 0.0) * (1 - 0.45 * sat)                  # oben duenn: Zink scheint durch
        a = mix(a, (76, 72, 68), rand * 0.75)
        a = mix(a, (48, 36, 24), (1 - stufe(Y + 0.012 * (korn - 0.5), 0.298, 0.312)) * 0.6)       # Schmutz direkt am Profil
        hoehe = korn * 2.4 - lauf * 0.4; rough = 0.86 - 0.3 * rand; metal = 0.08 + 0.4 * rand
    m = mat_aus("ls_fussrand_%s_%s" % (art, zust), a, hoehe, np.clip(rough, 0, 1), metal, 0.55 if art == "holz" else 0.8, np.full((h, w), AO_SOCKEL))
    _BC[key] = m; return m


def fuss_haut(m, art, zust, rng):
    """Geometrie zum Fussrand, Umriss unregelmaessig (keine gerade Kante, auch nicht unter dem Spiel-Shader).
    Holz: ausgefranste Brettkante. Blech: Rost auf der Welle, dazu einzelne Rostflecken darueber."""
    mat = fussrand(art, zust); kf = fuss_kante(art, zust); uv = lambda p: (p[0], -p[1])
    if art == "holz":
        n = 160; xs = np.linspace(-0.5, 0.5, n + 1); voll = BH + 0.014
        oben = [kf(x) + 0.004 for x in xs]
        unten = [0.2815 + float(rng.uniform(-0.0025, 0.0035)) for x in xs]; unten[-1] = unten[0]
        brettz = lambda y: 0.4995 - 0.0085 * (y - 2 * BH) / voll          # Front des untersten Bretts
        z = lambda y, d: min(brettz(y) + d, ZF - 0.0001)
        for i in range(n):
            a, b = xs[i], xs[i + 1]; ya, yb, oa, ob = unten[i], unten[i + 1], oben[i], oben[i + 1]
            m.quad(mat, (a, ya, z(ya, 0.0009)), (b, yb, z(yb, 0.0009)), (b, ob, z(ob, 0.0002)), (a, oa, z(oa, 0.0002)), hint=np.array((0, 0, 1.0)))
            m.quad(mat, (a, ya, Z0 + 0.02), (b, yb, Z0 + 0.02), (b, yb, z(yb, 0.0009)), (a, ya, z(ya, 0.0009)), hint=np.array((0, -1.0, 0)))
        return
    knoten = [-0.5 + i * WL / 6 for i in range(NW * 6 + 1)]                  # Sehnen der Blechtafel: sonst Flimmern
    zk = [min(welle(x), ZF - 0.0015) for x in knoten]
    z = lambda x: float(np.interp(x, knoten, zk)) + 0.0007
    n = NW * 18; xs = [float(x) for x in np.linspace(-0.5, 0.5, n + 1)]
    for i in range(n):
        a, b = xs[i], xs[i + 1]
        q = [(a, BLECH_UNTEN), (b, BLECH_UNTEN), (b, kf(b)), (a, kf(a))]
        m._add(mat, [np.array((x, y, z(x))) for x, y in q], [welle_n(x) for x, y in q], [uv(p) for p in q])
    for _ in range(26):                                                      # Rostflecken ueber der Kante
        cx = float(rng.uniform(-0.48, 0.48)); r = float(rng.uniform(0.0025, 0.009)) * (1.0 if rng.random() < 0.85 else 1.6)
        cy = min(kf(cx) + float(rng.uniform(0.004, 0.028)), FUSS_OBEN - 2 * r)
        pts = [(cx + math.cos(t) * r * rng.uniform(0.4, 1.3), cy + math.sin(t) * r * rng.uniform(0.5, 1.6)) for t in np.linspace(0, 2 * math.pi, 8)[:-1]]
        for p, q in zip(pts, pts[1:] + pts[:1]):
            t = [(cx, cy), p, q]
            m._add(mat, [np.array((x, y, z(x) + 0.0001)) for x, y in t], [welle_n(x) for x, y in t], [uv(v) for v in t])


def schwelle(art, zust):
    """Fussabschluss 1 x 0,07 m (1024 x 96 px): Holz = Schwellbalken, Blech = verzinktes Fussprofil; beides nass, mit Spritzern."""
    key = ("schwelle", art, zust)
    if key in _BC: return _BC[key]
    w, h = 1024, 96; rng = np.random.default_rng(zlib.crc32(("schwelle%s%s" % (art, zust)).encode())); alt = zust != "heil"
    if art == "holz":
        faser = rauschen(rng, h, w, 120, 2.2); fein = rauschen(rng, h, w, 10, 2.0)
        a = np.ones((h, w, 3), np.float32) * np.array((66, 52, 40), np.float32)
        a *= (1 + 0.55 * (faser - 0.5) + 0.2 * (fein - 0.5) + 0.3 * (rauschen(rng, h, w, 200, 80) - 0.5))[..., None]
        riss = stufe(rauschen(rng, h, w, 90, 1.3), 0.74 if alt else 0.80, 0.86); a = mix(a, (24, 18, 12), riss * 0.85)
        a = mix(a, (118, 114, 104), stufe(rauschen(rng, h, w, 150, 14), 0.66, 0.9) * (0.5 if alt else 0.25))
        hoehe = faser * 1.2 - riss * 2.5; rough = 0.8 + 0.1 * fein; metal = np.zeros((h, w))
    else:
        blume = rauschen(rng, h, w, 20, 20)
        a = np.ones((h, w, 3), np.float32) * np.array((78, 86, 88), np.float32) * (1 + 0.3 * (blume - 0.5))[..., None]
        rost = stufe(rauschen(rng, h, w, 60, 26) * 0.7 + rauschen(rng, h, w, 7, 7) * 0.3, 0.56 if alt else 0.70, 0.70 if alt else 0.82)
        a = mix(a, (92, 52, 32), rost * 0.9)
        hoehe = blume * 0.3 + rost; rough = 0.45 + 0.4 * rost; metal = 0.6 * (1 - rost)
    a, erde = spritzer(rng, a, 1.0 if alt else 0.7)
    a = spritzzone(rng, a, 0.75)
    m = mat_aus("ls_schwelle_%s_%s" % (art, zust), a, hoehe + erde * 1.5, np.clip(rough + 0.15 * erde, 0, 1), metal * (1 - erde), 0.8, np.full((h, w), AO_SOCKEL))
    _BC[key] = m; return m


def beton(zust):
    """Sockelbeton 1 x 0,25 m (1024 x 256 px) aus Concrete031 (CC0): Poren, zwei Ankerloecher je Meter, Spritzschmutz und Moos am Fuss."""
    if zust in _BC: return _BC[zust]
    w, h = 1024, 256; rng = np.random.default_rng(31)
    q = Image.open(C.ROOT + "Concrete031/Concrete031_1K-JPG_Color.jpg").convert("RGB")
    a = np.asarray(q.crop((0, 300, 576, 428)).resize((1152, 256), Image.LANCZOS), np.float32)
    t = np.linspace(0, 1, 128)[None, :, None]; b = a[:, :w].copy(); b[:, :128] = a[:, w:] * (1 - t) + a[:, :128] * t; a = b * 1.22
    X, Y = np.meshgrid(np.arange(w), np.arange(h))
    a *= 0.70                                                        # gedeckt: kein heller Streifen unter der dunklen Wand
    poren = stufe(rauschen(rng, h, w, 3.5, 3.5), 0.78, 0.88); a = mix(a, (50, 48, 44), poren * 0.6)
    nass = stufe(Y / h + 0.25 * (rauschen(rng, h, w, 180, 60) - 0.5), 0.55, 1.0); a = mix(a, (64, 56, 42), nass * 0.5)
    moos = nass * stufe(rauschen(rng, h, w, 90, 40), 0.58, 0.76); a = mix(a, (62, 70, 40), moos * 0.45)
    hoehe = rauschen(rng, h, w, 6, 6) * 0.8 - poren * 1.6
    a, erde = spritzer(rng, a, 0.62 if zust == "heil" else 1.0)
    hoehe = hoehe + erde * 1.4; nass = np.maximum(nass, erde * 0.6)
    a = spritzzone(rng, a, 1.0)
    # Schmutzkante ganz unten: angetrocknete Erde mit unruhiger Oberkante und hellen Kruemeln
    kante = stufe(Y / h + 0.20 * (rauschen(rng, h, w, 45, 30) - 0.5) + 0.07 * (rauschen(rng, h, w, 8, 8) - 0.5), 0.78, 0.82)
    krume = stufe(rauschen(rng, h, w, 4, 4), 0.68, 0.80)
    a = mix(a, (46, 34, 21), kante * 0.95); a = mix(a, (122, 104, 76), kante * krume * 0.7)
    hoehe = hoehe + kante * (1.6 + 2.0 * krume); nass = np.maximum(nass, kante)
    m = mat_aus("ls_sockelbeton_" + zust, a, hoehe, np.clip(0.86 + 0.1 * nass, 0, 1), np.zeros((h, w)), 0.9, np.full((h, w), AO_SOCKEL))
    _BC[zust] = m; return m


# ------------------------------------------------------------------ Holz
def brett(m, mat, ys, xl, xr, zf, zb, v_u=None, kante=None, cap=(True, True), quer=False):
    """Brett als Streifenkoerper: je Hoehe ys[i] linke/rechte Kante xl[i]/xr[i], Front zf[i], Rueckseite zb[i]. Front mit Bretttextur."""
    y0, y1 = ys[0], ys[-1]; kante = kante or mat
    vv = lambda y: (y1 - y) / (y1 - y0) if v_u is None else (v_u[1] - y) / (v_u[1] - v_u[0])
    for i in range(len(ys) - 1):
        j = i + 1
        f = [(xl[i], ys[i], zf[i]), (xr[i], ys[i], zf[i]), (xr[j], ys[j], zf[j]), (xl[j], ys[j], zf[j])]
        b = [(xl[i], ys[i], zb[i]), (xr[i], ys[i], zb[i]), (xr[j], ys[j], zb[j]), (xl[j], ys[j], zb[j])]
        for pts, mt, n in ((f, mat, (0, 0, 1.0)), (b, mat, (0, 0, -1.0))):
            n = np.array(n); p = [np.array(q, float) for q in pts]; uv = [(q[1], 0.2 + 0.6 * (q[0] - min(xl)) / max(max(xr) - min(xl), 1e-3)) for q in pts] if quer else [(q[0], vv(q[1])) for q in pts]
            if n[2] < 0: p, uv = p[::-1], uv[::-1]
            m._add(mt, p, [n] * 4, uv)
        m.quad(kante, f[0], f[3], b[3], b[0], hint=np.array([-1.0, 0, 0]))
        m.quad(kante, f[1], f[2], b[2], b[1], hint=np.array([1.0, 0, 0]))
    for i, ny, an in ((0, -1.0, cap[0]), (len(ys) - 1, 1.0, cap[1])):
        if an: m.quad(mat, (xl[i], ys[i], zf[i]), (xr[i], ys[i], zf[i]), (xr[i], ys[i], zb[i]), (xl[i], ys[i], zb[i]), hint=np.array([0, ny, 0]))


def splitter(rng, x, richtung, n):
    """Gezackte Bruchkante: n x-Werte um x; richtung +1 = Brett endet rechts."""
    return [x + richtung * float((rng.random() * 0.055 if i % 2 else -rng.random() * 0.02)) for i in range(n)]


def holz_front(m, form, zust, rng):
    """Volle Bretter in allen Zustaenden: Stoesse, Naegel, Luecken und Bruchkanten zeichnet der Spiel-Shader nach Weltposition."""
    x0, x1, y0, y1 = BEREICH[form]
    xmax = 0.428 if form == "ecke" else x1                       # Eckbretter schliessen ab
    for i in range(NPF):
        ya, yb = max(i * BH, y0), min((i + 1) * BH + 0.014, y1)          # 14 mm Ueberdeckung
        if yb - ya < 0.02 or i * BH >= y1 - 0.005: continue
        k = (i * 3 + 1) % 5; sorte = "lasur"     # v3 18.12.: Brettreihe ohne Variantenterm (der Variantenmix je Zelle liess den Ton in jeder 1-m-Spalte springen; 5-m-Wiederholung bricht der Shader ueber Welt-U)
        # v2: Vergrauung nur am Wandfuss: Sockelform (Reihen ueber dem Steinsockel), halb_unten/viertel_ul und die Fussvariante voll _v4 (nicht in Mittel-/Obergeschossbloecken, sonst Streifen je Block)
        if form == "sockel" and i in (2, 3): sorte = "lasur_g2" if i == 2 else "lasur_g1"
        elif i < 2 and (form in ("halb_unten", "viertel_ul") or (form == "voll" and _TV[0] == 14)): sorte = "lasur_g2" if i == 0 else "lasur_g1"
        if form == "halb_unten" and i == 2: sorte = "ersatz"
        if _PATCH[0] == 8 and i == 4: sorte = "rot"            # Rest vom Scheunenrot nur in _v8
        mat = holz(zust, k, sorte)
        stueck = FLICKSTUECK.get(_PATCH[0], {}).get(i)
        if stueck:
            fa, fb, fs = stueck
            for ta, tb, ms in ((x0, fa - 0.002, mat), (fa + 0.002, fb - 0.002, holz(zust, k, fs)), (fb + 0.002, xmax, mat)):
                _brett_i(m, ms, ya, yb, ta, tb, x0, xmax, form, i)
            continue
        _brett_i(m, mat, ya, yb, x0, xmax, x0, xmax, form, i)


def _brett_i(m, mat, ya, yb, a, b, x0, xmax, form, i):
    voll_h = BH + 0.014
    ys = [ya, yb]; xl = [min(max(a, x0), xmax)] * 2; xr = [min(max(b, x0), xmax)] * 2
    if form == "giebel_unten_rechts":                                  # Schraege: y <= x + 0,5
        yb = min(yb, xr[-1] + 0.5)
        if yb - ya < 0.006: return
        ys = [ya, yb]; xl = [max(xl[0], ya - 0.5), max(xl[-1], yb - 0.5)]
        xl = [min(xl[0], xr[0]), min(xl[1], xr[1])]
    if form == "giebel_unten_links":                                   # Schraege: y <= 0,5 - x
        yb = min(yb, 0.5 - xl[0])
        if yb - ya < 0.006: return
        ys = [ya, yb]; xr = [min(xr[0], 0.5 - ya), min(xr[-1], 0.5 - yb)]
        xr = [max(xr[0], xl[0]), max(xr[1], xl[1])]
    zf = [0.4995 - 0.0085 * ((y - i * BH) / voll_h) for y in ys]       # Stuelpschalung: Unterkante steht vor
    zb = [max(z - 0.0125, ZU) for z in zf]
    brett(m, mat, ys, xl, xr, zf, zb, v_u=(i * BH, i * BH + voll_h), kante=mat)


def _klemmen(m, mk, x0, x1, y0, y1):
    for mt, d in m.prims.items():
        for k in range(mk[0].get(mt, 0), len(d["P"])):
            x, y, z = d["P"][k]; d["P"][k] = (min(max(x, x0), x1), min(max(y, y0), y1), min(z, ZF))


def kasten(m, mat, x0, x1, y0, y1, z0, z1, ch=0.002, col=False):
    if x1 - x0 > 0.004 and y1 - y0 > 0.004: m.box(mat, x0, x1, y0, y1, z0, z1, ch=ch, col=col)


def holz_unterbau(m, form, zust, rng):
    x0, x1, y0, y1 = BEREICH[form]
    if form == "sockel": y0 = 0.288
    if form == "ecke": x1 = 0.478
    top = lambda x: min(y1, top_x(form, x))
    for px in (-0.5, -0.03, 0.44):
        a, b = max(px, x0), min(px + (0.03 if px in (-0.5,) else 0.06), x1)
        if px == 0.44: a, b = max(0.47, x0), min(0.5, x1)          # Randstaender: zwei Haelften ergeben mit dem Nachbarn einen Pfosten
        if b - a < 0.01: continue
        oben = top(b if form == "giebel_unten_links" else a)
        if oben - y0 < 0.03: continue
        if zust == "zerstoert" and px == -0.03:
            kasten(m, altholz(), a, b, y0, y0 + 0.36, Z0, ZU); kasten(m, bruchholz(), a + 0.008, a + 0.024, y0 + 0.36, y0 + 0.43, Z0 + 0.003, ZU - 0.003)
            kasten(m, altholz(), a, b, 0.80, oben, Z0, ZU)
        else: kasten(m, altholz(), a, b, y0, oben, Z0, ZU)
    for ry in (y0, 0.47, y1 - 0.06):                                 # Riegel
        if ry < y0 - 0.001 or ry + 0.06 > y1 + 0.001: continue
        r = x1 if form != "giebel_unten_links" else min(x1, 0.5 - ry - 0.06)
        l = x0 if form != "giebel_unten_rechts" else max(x0, ry + 0.06 - 0.5)
        for a, b in ((-0.47, -0.03), (0.03, 0.47)):
            a, b = max(a, l), min(b, r)
            if zust == "zerstoert" and ry == 0.47 and a > 0: continue
            kasten(m, altholz(), a, b, ry, ry + 0.06, Z0, ZU - 0.001)
    if form in ("voll", "ecke", "ende", "sockel") and zust != "zerstoert":          # Strebe
        a, b = (0.035, max(y0, 0.0) + 0.06), (0.465, 0.47)
        w = 0.035
        brett(m, altholz(), [a[1], b[1]], [a[0], b[0] - w], [a[0] + w, b[0]], [ZU - 0.002] * 2, [Z0 + 0.001] * 2)


def holz_truemmer(m, zust, rng):
    if zust not in ("beschaedigt", "zerstoert"): return
    n = 2 if zust == "beschaedigt" else 7
    for k in range(n):                                               # Bruchstuecke am Boden, innerhalb der Zelle (vor der Unterkonstruktion innen)
        L = 0.18 + 0.30 * rng.random(); mt = holz(zust, int(rng.integers(5)), "lasur"); mk = m.mark()
        xs = [-L / 2, L / 2]; ys = list(np.linspace(-0.055, 0.055, 6))
        brett(m, mt, ys, splitter(rng, xs[0], -1, 6), splitter(rng, xs[1], 1, 6), [0.008] * 6, [-0.006] * 6, kante=bruchholz())
        m.xform(mk, rot_y((rng.random() - 0.5) * 0.9) @ rot_x(-math.pi / 2), (-0.2 + 0.4 * rng.random(), 0.008 + 0.014 * k * 0.5, 0.28 + 0.07 * rng.random()))

# ------------------------------------------------------------------ Wellblech
def schnitte(poly, x):
    ys = []
    for i in range(len(poly)):
        (ax, ay), (bx, by) = poly[i], poly[(i + 1) % len(poly)]
        if (ax - x) * (bx - x) <= 0 and abs(bx - ax) > 1e-9: ys.append(ay + (by - ay) * (x - ax) / (bx - ax))
    return (min(ys), max(ys)) if len(ys) >= 2 else None


def welle(x): return WZ + WD * 0.5 * (1 - math.cos(2 * math.pi * NW * (x + 0.5)))


def welle_n(x):
    d = WD * 0.5 * math.sin(2 * math.pi * NW * (x + 0.5)) * 2 * math.pi * NW
    v = np.array((-d, 0.0, 1.0)); return v / np.linalg.norm(v)


def tafel(m, mat, x0, x1, unten, oben, loecher, beule=None):
    """Wellblechtafel als Spalten. unten/oben: Funktionen y(x). loecher: Polygone. Vorder- und Rueckseite (1 mm)."""
    xs = sorted(set([x for x in (-0.5 + i * WL / 6 for i in range(NW * 6 + 1)) if x0 + 1e-6 < x < x1 - 1e-6] + [x0, x1]))
    bz = (lambda x, y: 0.0) if beule is None else beule
    for a, b in zip(xs[:-1], xs[1:]):
        iv = [((unten(a), unten(b)), (oben(a), oben(b)))]
        for poly in loecher:
            ca, cb = schnitte(poly, a), schnitte(poly, b)
            if not ca and not cb: continue
            ca = ca or ((cb[0] + cb[1]) / 2,) * 2; cb = cb or ((ca[0] + ca[1]) / 2,) * 2
            neu = []
            for (lo, hi) in iv:
                if max(ca[1], cb[1]) <= min(lo) or min(ca[0], cb[0]) >= max(hi): neu.append((lo, hi)); continue
                u1 = (min(max(ca[0], lo[0]), hi[0]), min(max(cb[0], lo[1]), hi[1]))
                o1 = (max(min(ca[1], hi[0]), lo[0]), max(min(cb[1], hi[1]), lo[1]))
                if max(u1[0] - lo[0], u1[1] - lo[1]) > 0.002: neu.append((lo, u1))
                if max(hi[0] - o1[0], hi[1] - o1[1]) > 0.002: neu.append((o1, hi))
            iv = neu
        for lo, hi in iv:
            if max(hi[0] - lo[0], hi[1] - lo[1]) < 0.003: continue
            teile = 1 if beule is None or max(abs(beule(a, lo[0] + (hi[0] - lo[0]) * i / 4)) for i in range(5)) < 0.0004 else 9
            for t in range(teile):
                f0, f1 = t / teile, (t + 1) / teile
                q = [(a, lo[0] + (hi[0] - lo[0]) * f0), (b, lo[1] + (hi[1] - lo[1]) * f0), (b, lo[1] + (hi[1] - lo[1]) * f1), (a, lo[0] + (hi[0] - lo[0]) * f1)]
                uv = [(p[0], -p[1]) for p in q]
                front = [np.array((p[0], p[1], min(welle(p[0]) - bz(*p), ZF - 0.0015))) for p in q]
                nn = [welle_n(p[0]) for p in q]
                m._add(mat, front, nn, uv)
                m._add(mat, [p - np.array((0, 0, 0.0009)) for p in front][::-1], [-n for n in nn][::-1], uv[::-1])


def schaeden(form, zust):
    """Geometrie immer voll (bis zur Zellenoberkante, kein Spalt zwischen den Reihen); Loecher und Rost waehlt der Shader je Block."""
    y1 = BEREICH[form][3]; y0 = BEREICH[form][2]
    return (lambda x: min(y1, max(y0, top_x(form, x)))), [], None


def flickblech(m, zust):
    """Aufgeschraubtes altes Lackblech: liegt 2,8 mm auf der Welle, mit sichtbarer Kante, dunklem Falzrand und Schrauben rundum."""
    fx0, fx1, fy0, fy1 = FLICK; fm = blech(zust, True); H = 0.0028
    xs = [fx0 + (fx1 - fx0) * i / 30 for i in range(31)]
    def flaeche(a, b, ya, yb, lift, mat, kanten=()):
        q = [(a, ya), (b, ya), (b, yb), (a, yb)]
        m._add(mat, [np.array((p[0], p[1], welle(p[0]) + lift)) for p in q], [welle_n(p[0]) for p in q], [(p[0], -p[1]) for p in q])
    for a, b in zip(xs[:-1], xs[1:]):
        flaeche(a, b, fy0, fy1, H, fm)
        flaeche(a, b, fy0, fy0 + 0.007, H + 0.0004, stahl()); flaeche(a, b, fy1 - 0.007, fy1, H + 0.0004, stahl())
        for yk, n in ((fy0, -1.0), (fy1, 1.0)):
            m.quad(stahl(), (a, yk, welle(a)), (b, yk, welle(b)), (b, yk, welle(b) + H), (a, yk, welle(a) + H), hint=np.array((0, n, 0)))
    for xk, n in ((fx0, -1.0), (fx1, 1.0)):
        m.quad(stahl(), (xk, fy0, welle(xk)), (xk, fy1, welle(xk)), (xk, fy1, welle(xk) + H), (xk, fy0, welle(xk) + H), hint=np.array((n, 0, 0)))
        a, b = sorted((xk, xk - n * 0.007)); flaeche(a, b, fy0, fy1, H + 0.0004, stahl())
    punkte = [(x, y) for x in (fx0 + 0.022, (fx0 + fx1) / 2, fx1 - 0.022) for y in (fy0 + 0.024, fy1 - 0.024)] + [(x, (fy0 + fy1) / 2) for x in (fx0 + 0.022, fx1 - 0.022)]
    for sx, sy in punkte:
        z = welle(sx) + H
        m.tube(zink(), (sx, sy, z - 0.0005), (sx, sy, min(z + 0.0012, ZF)), 0.0135, segs=10, col=False)
        m.tube(schraube(), (sx, sy, z), (sx, sy, ZF), 0.0075, segs=6, col=False)


def blech_front(m, form, zust, rng):
    x0, x1, y0, y1 = BEREICH[form]
    if form == "ecke": x1 = 0.478
    mat = blech(zust, flecken=_PATCH[0])
    unten = lambda x: y0
    oben, loecher, beule = schaeden(form, zust)
    tafel(m, mat, x0, x1, unten, oben, loecher, beule)
    if form == "halb_unten" or _PATCH[0] == 5: flickblech(m, zust)
    # Schrauben mit Dichtscheibe auf jedem zweiten Wellenberg
    for k in range(0, NW, 2):
        sx = -0.5 + (k + 0.5) * WL
        if not x0 + 0.008 < sx < x1 - 0.008: continue
        for sy in RIEGEL:
            if not y0 + 0.01 < sy < oben(sx) - 0.012: continue
            if any((lambda c: c and c[0] - 0.012 < sy < c[1] + 0.012)(schnitte(p, sx)) for p in loecher): continue
            bz = 0.0 if beule is None else beule(sx, sy); z = min(welle(sx) - bz, ZF - 0.0015)
            m.tube(zink(), (sx, sy, z), (sx, sy, z + 0.0018), 0.010, segs=8, col=False)
            m.tube(schraube(), (sx, sy, z + 0.0018), (sx, sy, min(z + 0.0045, ZF)), 0.0055, segs=6, col=False)
    # aufgebogene, spitze Blechzungen an den Lochraendern
    for li, poly in enumerate(loecher):
        for i in range(len(poly)):
            if rng.random() > 0.55: continue
            (ax, ay), (bx, by) = poly[i], poly[(i + 1) % len(poly)]
            cx, cy = sum(p[0] for p in poly) / len(poly), sum(p[1] for p in poly) / len(poly)
            tx, ty = (ax + bx) / 2 + (cx - (ax + bx) / 2) * 0.45 * rng.random(), (ay + by) / 2 + (cy - (ay + by) / 2) * 0.45 * rng.random()
            pts = [(ax, ay, welle(ax) - 0.001), (bx, by, welle(bx) - 0.001), (tx, ty, 0.462 if rng.random() < 0.7 else ZF)]
            if not all(x0 <= p[0] <= x1 and y0 <= p[1] <= min(oben(p[0]), 0.99) for p in pts): continue
            for seq in (pts, pts[::-1]):
                n = np.cross(np.subtract(seq[1], seq[0]), np.subtract(seq[2], seq[0]))
                if np.linalg.norm(n) > 1e-9: m._add(mat, [np.array(p) for p in seq], [n / np.linalg.norm(n)] * 3, [(p[0], -p[1]) for p in seq])


def blech_riegel(m, form, zust):
    x0, x1, y0, y1 = BEREICH[form]
    if form == "ecke": x1 = 0.478
    hs = [h for h in RIEGEL if y0 - 0.03 < h < y1 + 0.03]
    if form in ("halb_unten", "viertel_ul"): hs = [0.09, 0.45]
    if form == "sturz": hs = [0.91]
    oben, loecher, _ = schaeden(form, zust)
    for h in hs:
        a, b = x0, x1 if form != "giebel_unten_links" else min(x1, 0.5 - h - 0.03)
        if form == "giebel_unten_rechts": a = max(x0, h + 0.03 - 0.5)
        if b - a < 0.05: continue
        stuecke = [(a, b, 0.0)]
        if zust == "zerstoert":                                   # Riegel nur dort, wo noch Blech daran haengt (nichts steht frei)
            stuecke = []; anfang = None
            for x in [a + i * 0.005 for i in range(int((b - a) / 0.005) + 2)]:
                gedeckt = x <= b + 1e-6 and h + 0.02 < oben(x) and not any((lambda c: c and c[0] < h + 0.02 and c[1] > h - 0.02)(schnitte(p, x)) for p in loecher)
                if gedeckt and anfang is None: anfang = x
                if not gedeckt and anfang is not None:
                    if x - anfang > 0.03: stuecke.append((anfang, min(x, b), 0.0))
                    anfang = None
            if anfang is not None: stuecke.append((anfang, b, 0.0))
        for (p, q, knick) in stuecke:
            ya, yb = max(h - 0.028, y0), min(h + 0.028, y1)
            mk = m.mark()
            kasten(m, stahl(), p, q, ya, yb, 0.4735, 0.4773, ch=0.0)          # Gurt an der Haut
            kasten(m, stahl(), p, q, yb - 0.004, yb, Z0, 0.4735, ch=0.0)       # Steg
            kasten(m, stahl(), p, q, ya, ya + 0.004, Z0, 0.4735, ch=0.0)
            kasten(m, stahl(), p, q, ya, ya + 0.014, Z0, Z0 + 0.003, ch=0.0)
            if knick:
                c = np.array((q, h, 0.0)); R = rot_z(knick); m.xform(mk, R, c - R @ c)
    if form in ("voll", "ecke", "ende", "sockel") and x0 <= -0.5 + 1e-6:     # Windverband innen
        h = min(0.90, y1 - 0.06)
        if zust != "zerstoert" and form != "giebel_unten_links":
            brett(m, stahl(), [max(0.12, y0), h], [-0.47, 0.43], [-0.45, 0.45], [0.4638] * 2, [Z0] * 2)


def blech_truemmer(m, zust, rng):
    if zust != "zerstoert": return
    mk = m.mark(); kasten(m, stahl(), -0.22, 0.20, 0.0, 0.02, -0.025, 0.025, ch=0.0)        # herausgerissenes Riegelstueck, liegt am Boden
    m.xform(mk, rot_y(0.35), (0.04, 0.0, 0.22))
    for k, (w, h, x, z, a) in enumerate(((0.34, 0.20, -0.14, 0.27, 0.3), (0.22, 0.16, 0.19, 0.33, -0.5), (0.16, 0.10, 0.02, 0.13, 1.1))):
        mk = m.mark()
        tafel(m, blech(zust), -w / 2, w / 2, lambda x: -h / 2 + 0.02 * math.sin(31 * x), lambda x: h / 2 - 0.03 * abs(math.sin(19 * x + k)), [])
        m.xform(mk, np.eye(3), (0, 0, -0.4865))
        m.xform(mk, rot_y(a) @ rot_x(-math.pi / 2 + 0.06), (x, 0.022 + 0.012 * k, z))


# ------------------------------------------------------------------ Abschluesse je Form
def abschluss(m, art, form, zust, rng):
    trim = (lambda k: holz(zust, k)) if art == "holz" else (lambda k: zink())
    if form == "sockel":                                              # Betonsockel 4 cm mit Tropfblech
        if zust == "zerstoert":
            brett(m, beton(zust), [0.0, 0.09, 0.22], [-0.5] * 3, [0.5, 0.24, 0.12], [0.497] * 3, [Z0] * 3)
        else: kasten(m, beton(zust), -0.5, 0.5, 0.0, 0.222, Z0, 0.497, ch=0.004)
        if art == "holz":                                             # Schwellbalken auf Sperrbahn, oben Tropfleiste
            if zust == "zerstoert": brett(m, schwelle(art, zust), [0.222, 0.29], [-0.5, -0.5], [0.19, 0.04], [ZF] * 2, [Z0] * 2)
            else:
                kasten(m, schwelle(art, zust), -0.5, 0.5, 0.228, 0.284, Z0, ZF, ch=0.007)
                fuss_haut(m, art, zust, rng)
            kasten(m, stahl(), -0.5, 0.5, 0.222, 0.228, Z0, 0.492, ch=0.0)
        else:                                                         # Fussblech: Schenkel mit Tropfkante ueber dem Sockel
            x1_ = 0.14 if zust == "zerstoert" else 0.5
            kasten(m, schwelle(art, zust), -0.5, x1_, 0.214, 0.29, 0.4945, 0.498, ch=0.0)
            kasten(m, schwelle(art, zust), -0.5, x1_, 0.214, 0.224, 0.498, ZF, ch=0.001)
            kasten(m, schwelle(art, zust), -0.5, x1_, 0.29, 0.296, Z0, 0.498, ch=0.0)
            if zust != "zerstoert": fuss_haut(m, art, zust, rng)
    if form == "ende":                                                # oberer Abschluss: Abdeckblech mit Tropfkante
        if zust != "zerstoert": kasten(m, zink(), -0.5, 0.5, 0.945, 1.0, Z0, 0.478, ch=0.0)
        kasten(m, zink(), -0.5, 0.5, 0.988, 1.0, 0.478, ZF, ch=0.003); kasten(m, zink(), -0.5, 0.5, 0.945, 0.99, 0.4975, ZF, ch=0.0)
    if form == "sturz":                                               # Sturz ueber Oeffnung: Sturzbrett/-profil mit Tropfkante
        if art == "holz": brett(m, holz(zust, 3), [0.75, 0.802], [-0.5] * 2, [0.5] * 2, [0.4998] * 2, [Z0] * 2)
        else: kasten(m, zink(), -0.5, 0.5, 0.75, 0.79, Z0, ZF, ch=0.004)
        kasten(m, zink(), -0.5, 0.5, 0.802 if art == "holz" else 0.79, 0.810 if art == "holz" else 0.80, 0.49, ZF, ch=0.0)
    if form == "giebel_unten_rechts":
        mk = m.mark(); L = math.sqrt(2)
        if art == "holz": brett(m, holz(zust, 1), [-0.082, 0.0], [0.08, 0.04], [L - 0.04, L], [0.4998] * 2, [0.488] * 2)
        else: kasten(m, zink(), 0.05, L - 0.03, -0.065, 0.0, 0.4955, ZF, ch=0.0015)
        m.xform(mk, rot_z(math.pi / 4), (-0.5, 0.0, 0.0))
        _klemmen(m, mk, -0.5, 0.5, 0.0, 1.0)
    if form == "giebel_unten_links":                                        # Ortgangbrett / -blech entlang der Schraege
        mk = m.mark(); L = math.sqrt(2)
        if art == "holz": brett(m, holz(zust, 1), [-0.082, 0.0], [0.04, -0.0], [L - 0.04, L - 0.08 + 0.0], [0.4998] * 2, [0.488] * 2)
        else: kasten(m, zink(), 0.03, L - 0.05, -0.065, 0.0, 0.4955, ZF, ch=0.0015)
        R = rot_z(-math.pi / 4); m.xform(mk, R, (-0.5, 1.0, 0.0))
        _klemmen(m, mk, -0.5, 0.5, 0.0, 1.0)
    if form == "ecke":
        if art == "holz":                                             # Eckbretter auf beiden Seiten, Eckpfosten innen
            mt = holz(zust, 3, "eck", 1)
            for front in (True, False):
                mk = m.mark()
                brett(m, mt, [0.0, 1.0], [0.425] * 2, [0.5 if front else 0.4878] * 2, [ZF - 0.0002] * 2, [0.488] * 2, quer=True)
                if not front:
                    m.xform(mk, rot_y(math.pi / 2)); _spiegeln_z(m, mk)
            kasten(m, altholz(), Z0, ZU, 0.0, 1.0, Z0, ZU)
        else:                                                         # Eckwinkelblech 6 x 6 cm
            kasten(m, zink(), 0.438, 0.4998, 0.0, 1.0, 0.4968, 0.4993, ch=0.0)
            kasten(m, zink(), 0.4968, 0.4993, 0.0, 1.0, 0.438, 0.4968, ch=0.0)
            kasten(m, stahl(), Z0, 0.477, 0.0, 1.0, Z0, 0.477, ch=0.0)
            for y in (0.09, 0.3, 0.5, 0.7, 0.91):
                m.tube(schraube(), (0.456, y, 0.4993), (0.456, y, ZF), 0.006, segs=6, col=False)
                m.tube(schraube(), (0.4993, y, 0.456), (ZF, y, 0.456), 0.006, segs=6, col=False)


def _spiegeln_z(m, mk):
    """Seitenbrett nach Drehung so spiegeln, dass es an der Vorderecke (z = +0,5) sitzt: z -> -z (Wicklung wird gedreht)."""
    for mt, d in m.prims.items():
        i0 = mk[0].get(mt, 0)
        for k in range(i0, len(d["P"])):
            x, y, z = d["P"][k]; d["P"][k] = (x, y, -z)
            nx, ny, nz = d["N"][k]; d["N"][k] = (nx, ny, -nz)
        for t in range(0, len(d["I"]), 3):
            if d["I"][t] >= i0: d["I"][t + 1], d["I"][t + 2] = d["I"][t + 2], d["I"][t + 1]


# ------------------------------------------------------------------ Block
def name_von(art, form, zust, var=1, lage="alt"):
    return "ls_block_wandset_%s_%s_1x1%s%s%s" % (art, form, "" if var == 1 else "_v%d" % var, "" if lage == "alt" else "_" + lage, "" if zust == "heil" else "_" + zust)


def kollision(m, form, zust):
    m.cols = []
    x0, x1, y0, y1 = BEREICH[form]
    if form == "sockel": y0 = 0.0
    if form == "ende": y1 = 1.0
    if form == "sturz": y0 = 0.75
    def k(a, b, c, d): m.cols.append(("box", (a, b, c, d, Z0, ZF)))
    if form == "giebel_unten_links":
        for i in range(8): k(-0.5, 0.5 - (i + 0.5) / 8, i / 8, (i + 1) / 8)
    elif form == "giebel_unten_rechts":
        for i in range(8): k(-0.5 + (i + 0.5) / 8, 0.5, i / 8, (i + 1) / 8)
    elif zust == "zerstoert":
        k(-0.5, 0.5, 0.0, 0.18); k(-0.5, -0.3, 0.18, 1.0); k(0.34, 0.5, 0.45, 1.0)
    else: k(x0, x1, y0, y1)
    if form == "ecke": m.cols.append(("box", (Z0, ZF, 0.0, 1.0, -0.5, Z0)))
    if zust == "zerstoert": m.cols.append(("box", (-0.35, 0.35, 0.0, 0.05, 0.15, 0.42)))


def schieben(m, dx, dz):
    for d in m.prims.values(): d["P"] = [(x + dx, y, z + dz) for x, y, z in d["P"]]


def kappen(m, achse, grenze):
    """Alles mit Koordinate > grenze abschneiden (Dreiecke werden geteilt, UV/Normale interpoliert)."""
    for d in m.prims.values():
        neu = dict(P=[], N=[], T=[], I=[], C=[], S=[])
        for t in range(0, len(d["I"]), 3):
            ecken = [(np.array(d["P"][i], float), np.array(d["N"][i], float), np.array(d["T"][i], float), d["C"][i], d["S"][i]) for i in d["I"][t:t + 3]]
            poly = []
            for j in range(3):
                p, q = ecken[j], ecken[(j + 1) % 3]; ip, iq = p[0][achse] <= grenze, q[0][achse] <= grenze
                if ip: poly.append(p)
                if ip != iq:
                    s = (grenze - p[0][achse]) / (q[0][achse] - p[0][achse])
                    poly.append((p[0] + (q[0] - p[0]) * s, p[1] + (q[1] - p[1]) * s, p[2] + (q[2] - p[2]) * s, p[3], p[4]))
            for j in range(1, len(poly) - 1):
                tri = (poly[0], poly[j], poly[j + 1])
                if np.linalg.norm(np.cross(tri[1][0] - tri[0][0], tri[2][0] - tri[0][0])) < 1e-9: continue
                for p, n, uv, c, sm in tri:
                    neu["I"].append(len(neu["P"])); neu["P"].append(tuple(float(v) for v in p)); neu["N"].append(tuple(float(v) for v in n))
                    neu["T"].append(tuple(float(v) for v in uv)); neu["C"].append(c); neu["S"].append(sm)
        d.update(neu)


def bau(art, form, zust, var=1, lage="alt"):
    name = name_von(art, form, zust, var)
    rng = np.random.default_rng(zlib.crc32(name.encode()))
    _TV[0] = var if form == "voll" else TEXVAR[form]
    _PATCH[0] = var if form == "voll" and zust == "heil" and var >= 5 else 0
    dz = 0.0 if lage == "alt" else LAGEN[lage] - (Z0 + ZF) / 2
    m = Mesh()
    def haut(ziel):
        if art == "holz": holz_front(ziel, form, zust, rng); holz_unterbau(ziel, form, zust, rng)
        else: blech_front(ziel, form, zust, rng); blech_riegel(ziel, form, zust)
    haut(m)
    if form == "ecke":                                  # Seitenwand an +X: gespiegelte zweite Haut, um 90 Grad gedreht (Abschluss liegt an der Vorderecke)
        tmp = Mesh(); haut(tmp); _spiegeln_x(tmp)
        seite = Mesh(); mk = seite.mark(); _anhaengen(seite, tmp); seite.xform(mk, rot_y(math.pi / 2))
        if dz:                                            # innen liegende Ecke: Haeute an der neuen Ecke abschneiden
            ende = (0.428 if art == "holz" else 0.478) + dz
            schieben(m, 0.0, dz); kappen(m, 0, ende); schieben(seite, dz, 0.0); kappen(seite, 2, ende)
        _anhaengen(m, seite)
    if dz and form != "ecke": schieben(m, 0.0, dz)
    zier = Mesh(); abschluss(zier, art, form, zust, rng)
    if dz: schieben(zier, dz if form == "ecke" else 0.0, dz)
    _anhaengen(m, zier)
    if art == "holz": holz_truemmer(m, zust, rng)
    else: blech_truemmer(m, zust, rng)
    kollision(m, form, zust)
    if dz:
        if form == "ecke": m.cols = [("box", (-0.5, 0.5 + dz, 0.0, 1.0, Z0 + dz, ZF + dz)), ("box", (Z0 + dz, ZF + dz, 0.0, 1.0, -0.5, Z0 + dz))]
        else: m.cols = [(c[0], (*c[1][:4], c[1][4] + dz, c[1][5] + dz)) for c in m.cols]
    return name_von(art, form, zust, var, lage), m


def _spiegeln_x(m):
    """x -> -x (inkl. Wicklung): fuer die Seitenwand, damit deren Abschluss an der Vorderecke liegt."""
    for d in m.prims.values():
        d["P"] = [(-x, y, z) for x, y, z in d["P"]]; d["N"] = [(-x, y, z) for x, y, z in d["N"]]
        for t in range(0, len(d["I"]), 3): d["I"][t + 1], d["I"][t + 2] = d["I"][t + 2], d["I"][t + 1]


def _anhaengen(ziel, quelle, t=(0, 0, 0)):
    for mt, d in quelle.prims.items():
        z = ziel._p(mt); o = len(z["P"])
        z["P"].extend([(p[0] + t[0], p[1] + t[1], p[2] + t[2]) for p in d["P"]])
        for k in ("N", "T"): z[k].extend(d[k])
        z["C"].extend(d["C"]); z["S"].extend(d["S"]); z["I"].extend([i + o for i in d["I"]])


# ------------------------------------------------------------------ Atlas: je Art und Zustand EIN Material (Budget: <= 3 Materialien, 6 Seiten-Slots + Bruch)
def _bild(b):
    import io
    return Image.open(io.BytesIO(b)).convert("RGB")


def atlas(name, meshes):
    """Alle Materialien der Meshes in eine Textur (1024 breit, u kachelt) legen und die UVs umrechnen."""
    mats = {}
    for m in meshes:
        for mt in m.prims: mats[mt.name] = mt
    art_von = lambda n: ("brett" if n.startswith("ls_brett_") else "flick" if n.startswith("ls_wellblech_flick") else "blech" if n.startswith("ls_wellblech_")
                         else "beton" if n.startswith("ls_sockelbeton") else "schwelle" if n.startswith("ls_schwelle") else "fussrand" if n.startswith("ls_fussrand") else "flach")
    hoehe = {"brett": 144, "blech": 1024, "flick": 460, "beton": 256, "schwelle": 96, "fussrand": FUSS_PX}
    lage = {}; y = 0; flach_n = 0; reihen = []
    for n in sorted(mats):
        a = art_von(n)
        if a == "flach": continue
        lage[n] = (a, y, hoehe[a]); y += hoehe[a] + 8
    for n in sorted(mats):
        if art_von(n) == "flach": lage[n] = ("flach", y, 64); y += 72
    H = y
    kanal = [Image.new("RGB", (1024, H), c) for c in ((0, 0, 0), (128, 128, 255), (255, 220, 0))]
    for n, mt in mats.items():
        for k in range(3):
            im = _bild(mt.custom[k]); e = lage[n]; a = e[0]
            if a == "flach":
                kanal[k].paste(im.resize((1024, 72)), (0, max(e[1] - 4, 0))); continue
            if a == "flick": im = im.resize((1024, 1024)).crop((0, 564, 1024, 1024))
            else: im = im.resize((1024, e[2]), Image.LANCZOS)
            kanal[k].paste(im, (0, e[1]))
            kanal[k].paste(im.crop((0, 0, 1024, 1)).resize((1024, 4)), (0, max(e[1] - 4, 0)))           # Rand gegen Mip-Bluten
            kanal[k].paste(im.crop((0, e[2] - 1, 1024, e[2])).resize((1024, 4)), (0, e[1] + e[2]))
    def j(im, q):
        import io
        b = io.BytesIO(); im.save(b, "JPEG", quality=q); return b.getvalue()
    ziel = Mat(name, name, custom=(j(kanal[0], 90), j(kanal[1], 90), j(kanal[2], 88)), metal=1.0, rough=1.0, uv=1.0)
    ziel.atlas_h = H; ziel.farbstreifen_ab = min([e[1] - 4 for e in lage.values() if e[0] == "flach"] or [H]) / H
    for m in meshes:
        neu = dict(P=[], N=[], T=[], I=[], C=[], S=[])
        for mt, d in m.prims.items():
            e = lage[mt.name]; a = e[0]; o = len(neu["P"]); T = []
            for (u, v), P in zip(d["T"], d["P"]):
                if a == "flach":          # einfarbiger Streifen ueber die ganze Breite: u laeuft mit (keine Nullflaechen in der UV)
                    T.append((P[0] + P[1] + P[2], (e[1] + 32 + 24 * math.sin(7.0 * (P[1] - P[2] + P[0]))) / H)); continue
                if a == "fussrand": u, v = P[0], (FUSS_OBEN - P[1]) / (FUSS_OBEN - FUSS_UNTEN)
                elif a == "schwelle": u, v = P[0] + P[2], (0.296 - P[1]) / 0.082
                elif a == "beton": u, v = P[0] + P[2], 1.0 - P[1] / 0.236          # 1 Bild je Meter, ganze Sockelhoehe
                else:
                    if v < 0 or (a != "brett" and v <= 0): v += 1.0
                    if a == "flick": v = (v - 0.55) / 0.45
                v = min(max(v, 0.0), 1.0)
                T.append((u, (e[1] + 0.5 + v * (e[2] - 1)) / H))
            for k in ("P", "N", "C", "S"): neu[k].extend(d[k])
            neu["T"].extend(T); neu["I"].extend([i + o for i in d["I"]])
        m.prims = {ziel: neu}


def texelpruefung(alle):
    """Nachweis zu uv_pruefung 'Dichte schwankt': Texel je Meter (UV mal Bildgroesse) auf allen texturierten Front-/Rueckflaechen, getrennt u/v.
    uv_pruefung vergleicht UV-Einheiten; im nicht quadratischen Atlas ist 1 m in v = 1024/H, in u = 1."""
    for art in ("holz", "wellblech"):
        werte = [[], []]; gew = []; roh = []
        for key, m in alle.items():
            if key[0] != art: continue
            for mt, d in m.prims.items():
                P = np.array(d["P"]); T = np.array(d["T"]); I = np.array(d["I"]).reshape(-1, 3)
                for t in I:
                    A = np.array((P[t[1]] - P[t[0]], P[t[2]] - P[t[0]])); n = np.cross(A[0], A[1]); l = np.linalg.norm(n)
                    if l < 2e-4 or abs(n[2]) / l < 0.9 or T[t][:, 1].max() > mt.farbstreifen_ab: continue
                    J = np.linalg.solve(A[:, :2], np.array((T[t[1]] - T[t[0]], T[t[2]] - T[t[0]])) * (1024, mt.atlas_h))
                    du, dv = np.linalg.norm(J[:, 0]), np.linalg.norm(J[:, 1])
                    du, dv = (dv, du) if abs(J[0, 0]) < abs(J[0, 1]) else (du, dv)        # senkrechte Eckbretter: u laeuft in y
                    werte[0].append(du); werte[1].append(dv); gew.append(l); roh.append(dv / mt.atlas_h * mt.atlas_h / 1024)
        g = np.array(gew)
        for i, ax in enumerate("uv"):
            w = np.array(werte[i]); print("Texeldichte %s %s: Median %.0f Texel/m, Flaechenanteil innerhalb +-10 %%: %.1f %%" % (art, ax, np.median(w), 100 * g[np.abs(w - 1024) <= 102].sum() / g.sum()))


# ------------------------------------------------------------------ Lieferung und Tafel
def masse(m):
    P = np.vstack([np.array(d["P"]) for d in m.prims.values() if d["P"]]); return P.min(0), P.max(0)


def liefern(aus):
    os.makedirs(aus, exist_ok=True); alle = {}; zeilen = []
    glbbau.EXTERN_TEX["dir"] = os.path.join(aus, "tex")          # Texturen einmal ablegen, alle GLBs teilen sie
    plan = [(art, form, zust, 1) for art in ("holz", "wellblech") for form in FORMEN for zust in (ZUST if form == "voll" else ("heil",))]
    plan += [(art, "voll", "heil", v) for art in ("holz", "wellblech") for v in RUHIG + MERKMAL[art]]
    # Lagen: alle Formen heil (Ecke _hinten ist nur noch ein 8-cm-Winkel, damit die Familie vollstaendig ist)
    plan += [(art, form, "heil", 1, lage) for art in ("holz", "wellblech") for form in FORMEN for lage in LAGEN]
    gebaut = {p: bau(*p) for p in plan}
    tv = lambda p: (p[3] + 10 if p[3] > 1 else 1) if p[1] == "voll" else TEXVAR[p[1]]
    for art, zust, v in sorted({(p[0], p[2], tv(p)) for p in plan}):
        atlas("ls_wandduenn_%s_%s_t%d" % (art, zust, v), [gebaut[p][1] for p in plan if p[0] == art and p[2] == zust and tv(p) == v])
    for p_ in plan:
        art, form, zust, var = p_[:4]
        name, m = gebaut[p_]
        lo, hi = masse(m)
        assert lo[0] >= -0.5005 and hi[0] <= 0.5005 and lo[1] >= -0.0005 and hi[1] <= 1.0005 and lo[2] >= -0.5005 and hi[2] <= 0.5005, (name, lo, hi)
        tri = sum(len(d["I"]) // 3 for d in m.prims.values())
        assert tri <= 8000, (name, tri)
        mm = [round(float(hi[i] - lo[i]), 3) for i in range(3)]
        glbbau.SEITEN[0] = True
        write_glb(os.path.join(aus, name + ".glb"), name, m, extras=dict(masse_m=mm, textur_quelle="eigen + ambientCG CC0"))
        key = (art, form, zust) if var == 1 else (art, form, zust, var)
        if len(p_) > 4: key = (art, form, zust, p_[4])
        alle[key] = m; zeilen.append((name, mm, tri))
        print(name, mm, tri, "z %.3f..%.3f" % (lo[2], hi[2]))
    texelpruefung(alle)
    glbbau.EXTERN_TEX["dir"] = None
    return alle, zeilen


def szene(pfad, teile, boden=True):
    """teile: Liste (mesh, (x, y, z)). Schreibt eine Szenen-GLB nur fuer die Vorschau."""
    m = Mesh()
    for q, t in teile: _anhaengen(m, q, t)
    if boden:
        g = C.flach((92, 88, 74), "ls_vorschau_boden", 0.95)
        m.quad(g, (-8, -0.001, -6), (8, -0.001, -6), (8, -0.001, 8), (-8, -0.001, 8), hint=np.array((0, 1.0, 0)))
    glbbau.SEITEN[0] = False
    write_glb(pfad, "szene", m)


def tafel_bild(ziel, arbeit, alle):
    os.makedirs(arbeit, exist_ok=True); g = lambda *a: alle[a]
    jobs = []
    def job(key, titel, teile, kam, w, h, boden=True):
        p = os.path.join(arbeit, key + ".glb"); szene(p, teile, boden)
        jobs.append(dict(titel=titel, glb=p, kamera=kam, aus=os.path.join(arbeit, key + ".png"), w=w, h=h))
    for art, titel in (("holz", "Holz"), ("wellblech", "Wellblech")):
        h = lambda f: g(art, f, "heil")
        v = lambda n: g(art, "voll", "heil") if n == 1 else alle[(art, "voll", "heil", n)]
        teile = [(h("sockel"), (-2, 0, 0)), (h("sockel"), (0, 0, 0)), (h("sockel"), (1, 0, 0)), (h("ecke"), (2, 0, 0)),
                 (v(1), (-2, 1, 0)), (h("sturz"), (-1, 1, 0)), (v(5), (0, 1, 0)), (h("halb_unten"), (1, 1, 0)), (h("ecke"), (2, 1, 0)),
                 (v(2), (-2, 2, 0)), (v(4), (-1, 2, 0)), (v(1), (0, 2, 0)), (h("sturz"), (1, 2, 0)), (h("ecke"), (2, 2, 0)),
                 (h("giebel_unten_rechts"), (-2, 3, 0)), (v(3), (-1, 3, 0)), (h("giebel_unten_links"), (0, 3, 0)), (h("viertel_ul"), (1, 3, 0)), (h("ende"), (2, 3, 0))]
        job(art + "_wand", titel + ": 5 m Hauswand aus den Teilen, Blick aus 6 m (hinter den Oeffnungen nichts)", teile, [0.1, 1.9, 0.2, 26, 4, 5.8, 63], 1000, 760)
        job(art + "_nah", titel + ": nah (2,3 m), Ecke, Halbteil und Sockel", teile, [2.0, 0.9, 0.4, 36, 10, 2.3, 56], 1000, 640)
        for z in ZUST:
            job(art + "_" + z, {"heil": "heil (gebraucht)"}.get(z, z), [(g(art, "voll", z), (0, 0, 0))], [0.0, 0.48, 0.45, 26, 14, 1.75, 40], 500, 500)
        for n in RUHIG + MERKMAL[art]:
            job(art + "_v%d" % n, "Variante _v%d" % n, [(v(n), (0, 0, 0))], [0.0, 0.48, 0.45, 0, 4, 1.6, 40], 500, 500)
        wahl = ((1, 2, 4, 3, 1, 4, 2, 1), (3, 1, 5, 4, 2, 1, 3, 4), (2, 4, 1, 2, 3, 6, 4, 2))          # 22 ruhige, 2 seltene
        job(art + "_fern", titel + ": 8 x 3 m, ruhige Varianten, nur 2 von 24 selten (_v5, _v6), 10 m", [(v(n), (i - 3.5, j, 0)) for j, z_ in enumerate(wahl) for i, n in enumerate(z_)], [0.0, 1.5, 0.5, 10, 3, 10.0, 52], 1000, 460)
        job(art + "_ruhig", titel + ": 8 x 3 m, nur ruhige Varianten (Grundform, _v2.._v4)", [(v((1, 3, 2, 4)[(i * 1 + j * 2 + i // 4) % 4]), (i - 3.5, j, 0)) for j in range(3) for i in range(8)], [0.0, 1.5, 0.5, 10, 3, 10.0, 52], 1000, 460)
        rahmen = C.flach((235, 200, 40), "ls_vorschau_rahmen", 0.9); lg = Mesh()
        for cx in (-2.25, -0.75, 0.75, 2.25):
            for x0_, x1_, z0_, z1_ in ((-0.5, 0.5, -0.5, -0.49), (-0.5, 0.5, 0.49, 0.5), (-0.5, -0.49, -0.49, 0.49), (0.49, 0.5, -0.49, 0.49)):
                lg.box(rahmen, cx + x0_, cx + x1_, 0.0, 0.006, z0_, z1_, ch=0.0, col=False)
        job(art + "_lagen", titel + ": Lage ohne Suffix / _vorn / _mitte / _hinten, gelb = Zelle 1 m", [(lg, (0, 0, 0)), (h("voll"), (-2.25, 0, 0)), (alle[(art, "voll", "heil", "vorn")], (-0.75, 0, 0)), (alle[(art, "voll", "heil", "mitte")], (0.75, 0, 0)), (alle[(art, "voll", "heil", "hinten")], (2.25, 0, 0))],
            [0.0, 0.2, 0.0, 30, 52, 7.0, 50], 1000, 500)
        job(art + "_v1", "Grundform", [(v(1), (0, 0, 0))], [0.0, 0.48, 0.45, 0, 4, 1.6, 40], 500, 500)
        for z in ("heil", "verwittert"):                              # alte Wandsets (welle34, 1 m tief) als Charaktervorlage
            alt = r"I:\LordSurvival\_neue_bloecke\welle34_wandsets\glb\ls_block_wandset_%s_voll_1x1%s.glb" % (art, "" if z == "heil" else "_" + z)
            jobs.append(dict(titel="ALT " + z, glb=alt, kamera=[0.0, 0.48, 0.45, 26, 14, 1.9, 40], aus=os.path.join(arbeit, art + "_alt_" + z + ".png"), w=500, h=500))
        job(art + "_hinten", titel + ": Innenseite mit Unterkonstruktion", [(h("voll"), (-0.5, 0, 0)), (g(art, "voll", "beschaedigt"), (0.5, 0, 0))],
            [0.0, 0.5, 0.45, 160, 8, 2.0, 55], 1000, 500, False)
    # ein Blender-Prozess je Bildgroesse nacheinander, nie gleichzeitig
    vs = r"E:\LordSurvival\_arbeit\pbr_vorschau.py"
    for wh in sorted({(j["w"], j["h"]) for j in jobs}):
        jf = os.path.join(arbeit, "job_%dx%d.json" % wh)
        json.dump(dict(bilder=[j for j in jobs if (j["w"], j["h"]) == wh], samples=48, breite=wh[0], hoehe=wh[1]), open(jf, "w", encoding="utf-8"))
        sys.path.insert(0, os.path.dirname(vs)); import pbr_vorschau as V
        r = subprocess.run([V.BLENDER, "-b", "--factory-startup", "-t", "8", "--python-exit-code", "1", "-P", vs, "--", jf], capture_output=True, text=True, errors="ignore")
        if r.returncode: sys.exit(r.stdout[-4000:] + r.stderr[-2000:])
    F = ImageFont.truetype("arial.ttf", 22); FK = ImageFont.truetype("arial.ttf", 18)
    def lade(j):
        im = Image.open(j["aus"]).convert("RGBA"); bg = Image.new("RGBA", im.size, (150, 168, 188, 255)); bg.alpha_composite(im); return bg.convert("RGB")
    J = {os.path.basename(j["aus"])[:-4]: j for j in jobs}
    H = 14000
    Cv = Image.new("RGB", (1000, H), (22, 22, 22)); d = ImageDraw.Draw(Cv)
    d.text((10, 8), "MUSTER duenne Wandsets 4 cm - Vorschau, kein Spielbild (Blender Cycles) - nicht ausgerollt", font=F, fill=(255, 220, 80))
    y = 40
    for art in ("holz", "wellblech"):
        for key in (art + "_wand", art + "_nah"):
            d.text((10, y + 5), J[key]["titel"], font=F, fill=(255, 255, 255)); im = lade(J[key]); Cv.paste(im, (0, y + 34)); y += 34 + im.height
        d.text((10, y + 5), "Vollstueck 1 m:", font=F, fill=(255, 255, 255))
        for i, z in enumerate(ZUST):
            Cv.paste(lade(J[art + "_" + z]).resize((250, 250), Image.LANCZOS), (i * 250, y + 34)); d.text((i * 250 + 8, y + 38), J[art + "_" + z]["titel"], font=FK, fill=(0, 0, 0))
        y += 34 + 250
        for text, keys in (("Ruhige Varianten (Grundform, _v2, _v3, _v4):", [art + "_v%d" % n for n in (1,) + RUHIG]),
                           ("Seltene Varianten mit Merkmal (%s):" % ", ".join("_v%d" % n for n in MERKMAL[art]), [art + "_v%d" % n for n in MERKMAL[art]]),
                           ("Charaktervorlage: ALT heil / ALT verwittert  ->  NEU heil / NEU verwittert:", [art + "_alt_heil", art + "_alt_verwittert", art + "_heil", art + "_verwittert"])):
            d.text((10, y + 5), text, font=F, fill=(255, 255, 255))
            for i, k in enumerate(keys): Cv.paste(lade(J[k]).resize((250, 250), Image.LANCZOS), (i * 250, y + 34))
            y += 34 + 250
        for key in (art + "_ruhig", art + "_fern", art + "_lagen"):
            d.text((10, y + 5), J[key]["titel"], font=F, fill=(255, 255, 255)); im = lade(J[key]); Cv.paste(im, (0, y + 34)); y += 34 + im.height
        key = art + "_hinten"; d.text((10, y + 5), J[key]["titel"] + " (links heil, rechts beschaedigt)", font=F, fill=(255, 255, 255)); Cv.paste(lade(J[key]), (0, y + 34)); y += 34 + 500
    Cv.crop((0, 0, 1000, y)).save(ziel, quality=88)


def main():
    aus = sys.argv[1]
    alle, zeilen = liefern(aus)
    if "--tafel" in sys.argv:
        i = sys.argv.index("--tafel"); tafel_bild(sys.argv[i + 1], sys.argv[i + 2], alle)


if __name__ == "__main__":
    main()
