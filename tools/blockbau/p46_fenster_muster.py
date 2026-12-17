"""P46 MUSTER Fensterfamilie heil = gebraucht (Lord: zu wenig Charakter; Master v19 Kap. 04d/13d). Noch KEIN Ausrollen.
Baut auf p22/p25 auf (gleiche Geometrie, IDs, Masse, Lagen) und ergaenzt nur beim Erzeugen:
- Standard vergilbt-weiss, dazu Farbvarianten braun und anthrazit; Dreck in den unteren Ecken, Sohlbank mit Schmutzkante
- PVC: glatte Kammerprofile mit Glasleiste und grauer Dichtung
- Holz: Maserung durch den Lack, profilierte Kanten, Wetterschenkel, Kittfase am Glas, abgeplatzter Lack
- Spinnwebe in einer oberen Laibungsecke (Maske/Scissor), in allen Lagen innerhalb der Zelle
- Variante _v2: Gardinenrest an der Stange am Fluegel und verblasster Aufkleber
- Glas-UV je Scheibe 0..1 (vorher planar in Metern: der Spiel-Shader hat das Scheibenbild nur am Rand geklemmt gelesen)
- Leerknoten ls_fahnen: das Spiel haengt dann die Schmutzfahnen (Decal) auch auf Klinker unter die Sohlbank
Aufruf: python p46_fenster_muster.py <ausgabeordner> [gross]   (gross = 2x1 und 2x2, Sohlbank/Laibung wie 1x1)
        python p46_fenster_muster.py <ausgabeordner> zustand   (2x1 und 2x2 verwittert und beschaedigt, alle Lagen, Texturen in tex/)
Zustaende (Muster): verwittert = vergraut, Algen, Laeufer, mehr Lack ab, blindes Glas; beschaedigt = dazu Spruenge in jeder Scheibe, Aussenbank und Fensterbrett verrutscht."""
import copy, io, math, os, sys, zlib
import numpy as np
from PIL import Image, ImageDraw, ImageFont
import p22_fenster as F
import p25_fenster_block as B
import cc0mat as C
import glbbau
from glbbau import Mat, Mesh, write_glb

MUSTER = (("pvc", "einfluegel", 1), ("pvc", "einfluegel", 2), ("holz", "sprossen", 1))
GROSS = (("pvc", "zweifluegel"), ("holz", "zweifluegel_sprossen"))
FARB_MUSTER = (("pvc", "einfluegel", "braun"), ("pvc", "einfluegel", "anthrazit"), ("holz", "sprossen", "braun"), ("holz", "sprossen", "anthrazit"))
# Texturfarbe; das Spiel daempft Profil/Lack noch mit 0,74 (WandsetStein.PvcProfil)
FARBEN = {"pvc": {"weiss": (172, 166, 140), "braun": (94, 66, 50), "anthrazit": (72, 77, 84)},
          "holz": {"weiss": (168, 150, 112), "braun": (120, 78, 46), "anthrazit": (74, 78, 80)}}
V = {"var": 1, "mat": "pvc", "farbe": "weiss", "zust": "heil"}
_mats0, _fluegel0 = F.mats, F.fluegel
_cache = {}


def png(arr):
    b = io.BytesIO(); Image.fromarray(np.clip(arr, 0, 255).astype(np.uint8)).save(b, "PNG", optimize=True); return b.getvalue()


def flachtex(rgb, n=8):
    return F._f(np.ones((n, n, 3), np.float32) * np.array(rgb, np.float32))


def tmat(name, albedo, rough=0.8, maske=False, double=False):
    """Material aus eigener Textur; maske=True: RGBA als PNG mit Alpha-Scissor (keine Blend-Auflage)."""
    alb = png(albedo) if maske else F._f(albedo)
    m = Mat(name, name, custom=(alb, flachtex((128, 128, 255)), flachtex((255, rough * 255, 0))), metal=1.0, rough=1.0, double=double)
    if maske: m.alpha = "mask"
    m.noatlas = True; m.fit = True
    return m


def profilmat(name, a, hoehe, rauh, staerke):
    """a/rauh in Laengsrichtung u; Namen auf _v werden gedreht (stehende Profile)."""
    dx = np.gradient(hoehe, axis=1); dy = np.gradient(hoehe, axis=0)
    n = np.stack([128 - dx * staerke, 128 + dy * staerke, np.full(hoehe.shape, 255.0)], -1)
    o = np.stack([np.full(hoehe.shape, 255.0), rauh, np.zeros(hoehe.shape)], -1)
    arrs = (a, n, o)
    if name.endswith("_v"): arrs = tuple(np.transpose(x, (1, 0, 2)) for x in arrs)
    m = Mat(name, name, custom=tuple(F._f(x) for x in arrs), metal=1.0, rough=1.0); m.noatlas = True
    return m


def pvc(farbe, richtung):
    """Glattes Kammerprofil aus p22 (Rillen, Rundung), getoent; nur weiche Vergrauung und wenige Laeufer, keine Sprenkel."""
    name = "ls_pvcprofil_geb_%s_%s" % (farbe, richtung)
    if name not in _cache:
        basis = F.pvcprofil(False, False)
        a, nm = (np.asarray(Image.open(io.BytesIO(b)).convert("RGB"), np.float32) for b in basis.custom[:2])
        h = a.shape[0]; rng = np.random.default_rng(61)
        hell = a.mean(2, keepdims=True) / 215.0                                                    # Kammern/Rillen der Vorlage
        a = np.array(FARBEN["pvc"][farbe], np.float32) * np.clip(hell, 0.5, 1.08)
        s = np.clip(F._noise(rng, h, 5) - 0.45, 0, 1) * 0.55 + np.clip(F._streif(rng, h, 3, 34) - 0.66, 0, 1) * 0.7
        staub = np.array((88, 80, 62) if farbe == "weiss" else (128, 118, 96), np.float32)
        a = a * (1 - s[..., None]) + staub * s[..., None]
        arrs = [a, nm, np.stack([np.full((h, h), 255.0), 110 + 110 * s, np.zeros((h, h))], -1)]
        if richtung == "v": arrs = [np.transpose(x, (1, 0, 2)) for x in arrs]
        m = Mat(name, name, custom=tuple(F._f(x) for x in arrs), metal=1.0, rough=1.0); m.noatlas = True
        _cache[name] = m
    return _cache[name]


def abplatzer(rng, n):
    """Lack-Abplatzer (1 px = 1 mm): kantige Schollen laengs der Faser (u), teils versetzt aneinander; Laengsseiten gerade, Enden
    schraeg gebrochen oder gesplittert; harte Kante, kachelbar."""
    im = Image.new("L", (n, n), 0); d = ImageDraw.Draw(im)
    for _ in range(165):
        cx, cy = rng.uniform(0, n), rng.uniform(0, n)
        for j in range(int(rng.integers(1, 4))):
            L = rng.uniform(11, 54) / (1 + j * 0.45); h = L * rng.uniform(0.16, 0.34) + 3.0
            x = cx + rng.uniform(-0.45, 0.45) * L * (j > 0); y = cy + (h * 0.75 * (1 if j == 1 else -1) if j else 0.0)
            neig = rng.uniform(-0.04, 0.04)                                          # Faser fast waagerecht
            def ende(sx):                                                            # ein Ende: schraeger Bruch oder spitzer Splitter
                oben = (sx * L / 2 + rng.uniform(-0.22, 0.22) * L, -h / 2 * rng.uniform(0.7, 1.0))
                unten = (sx * L / 2 + rng.uniform(-0.22, 0.22) * L, h / 2 * rng.uniform(0.7, 1.0))
                if rng.random() < 0.45:                                              # Splitter: Zacke laeuft laengs der Faser aus / Kerbe
                    mitte = (sx * L / 2 + sx * rng.uniform(-0.28, 0.22) * L, rng.uniform(-0.2, 0.2) * h)
                    return [oben, mitte, unten]
                return [oben, unten]
            pts = ende(1) + ende(-1)[::-1]
            poly = [(x + px, y + py + neig * px) for px, py in pts]
            for ox in (-n, 0, n):
                for oy in (-n, 0, n): d.polygon([(px + ox, py + oy) for px, py in poly], fill=255)
    m = np.asarray(im, np.float32) / 255.0
    # nur feines Ausbrechen der Kante (1..2 px), die geraden Seiten bleiben
    iy, ix = np.mgrid[0:n, 0:n]
    dx = np.rint((F._noise(rng, n, 170) - 0.5) * 3.0).astype(int); dy = np.rint((F._noise(rng, n, 150) - 0.5) * 2.4).astype(int)
    return (m[(iy + dy) % n, (ix + dx) % n] > 0.5).astype(np.float32)


def holz(farbe, richtung):
    """Deckend gestrichenes Holz: Jahresringe druecken durch den Lack; Lack platzt in Schollen mit Kante ab (tiefer liegendes graues Holz)."""
    name = "ls_fensterlack_geb_%s_%s" % (farbe, richtung)
    if name not in _cache:
        n = 1024; rng = np.random.default_rng(73)
        yy = np.mgrid[0:n, 0:n][0].astype(np.float32)
        phase = yy * 2 * math.pi / 14.0 + 7.0 * F._streif(rng, n, 40, 3) + 5.0 * F._streif(rng, n, 9, 5)      # Ringabstand ca. 14 mm, geschwungen
        ring = np.clip(np.sin(phase), 0, 1) ** 2
        faser = F._streif(rng, n, 180, 6)
        a = np.array(FARBEN["holz"][farbe], np.float32) * (1.03 - 0.17 * ring - 0.13 * (faser - 0.5) - 0.18 * np.clip(F._noise(rng, n, 7) - 0.45, 0, 1))[..., None]
        chip = abplatzer(rng, n)
        ab = lambda m, k: np.roll(m, k, 0)
        rand = np.clip(sum(np.roll(chip, k, ax) for k in (-3, 3) for ax in (0, 1)), 0, 1) * (1 - chip)        # aufstehender Lackrand
        ader = F._streif(rng, n, 420, 12)
        blank = np.array((134, 118, 96), np.float32) * (1.02 - 0.22 * ring - 0.5 * (ader - 0.5))[..., None]
        a = a * (1 - chip[..., None]) + blank * chip[..., None]
        schatten = chip * (1 - ab(chip, 4)); licht = (1 - chip) * ab(chip, -3)                                     # Kante oben wirft Schatten, unten faengt sie Licht
        kontur = chip * (1 - np.roll(chip, 2, 1) * np.roll(chip, -2, 1) * ab(chip, 2) * ab(chip, -2))
        a *= (1.0 - 0.52 * schatten - 0.20 * kontur * (1 - schatten))[..., None]
        a = a + (np.array((226, 218, 196), np.float32) - a) * (0.42 * licht)[..., None]
        hoehe = -ring * 0.35 - (faser - 0.5) * 0.2 + (1 - chip) * 1.3 + rand * 0.45 - chip * (ader - 0.5) * 0.5
        _cache[name] = profilmat(name, a, hoehe, 140 + 90 * chip, 150)
    return _cache[name]


def dichtung():
    """PVC: graues Gummi."""
    rng = np.random.default_rng(12); n = 64
    a = np.ones((n, n, 3), np.float32) * np.array((112, 115, 114), np.float32)
    a *= (0.8 + 0.3 * F._noise(rng, n, 9))[..., None]
    m = tmat("ls_fensterdichtung_grau", a, 0.8); m.fit = False; m.uv = 3.0
    return m


def kitt(farbe):
    """Holz: alter Leinoelkitt, stumpf, mit wenigen Rissen; bei braun/anthrazit mitgestrichen."""
    rng = np.random.default_rng(19); n = 256
    a = np.ones((n, n, 3), np.float32) * np.array((136, 124, 96) if farbe == "weiss" else FARBEN["holz"][farbe], np.float32)
    a *= (0.80 + 0.3 * F._noise(rng, n, 40) + 0.1 * F._noise(rng, n, 120))[..., None]
    a *= np.where((np.abs(F._noise(rng, n, 30) - 0.5) < 0.006)[..., None], 0.6, 1.0)
    m = tmat("ls_fensterkitt_" + farbe, a, 0.95); m.fit = False; m.uv = 3.0
    return m


def merke(name, fn):
    if name not in _cache: _cache[name] = fn()
    return _cache[name]


def altprofil(mt, material, richtung):
    """Verwittertes Profil aus dem gebrauchten: vergraut/vergilbt, gruener Schimmer und Laeufer; Holz verliert dazu weitere Lackschollen.
    Name bleibt ls_pvcprofil_* / ls_fensterlack_* (Daempfung im Atlas und im Spiel)."""
    name = mt.name + "_verw"
    if name not in _cache:
        a, nm, orm = (np.asarray(Image.open(io.BytesIO(b)).convert("RGB"), np.float32) for b in mt.custom)
        a, orm = a.copy(), orm.copy(); n = a.shape[0]; rng = np.random.default_rng(97)
        dreh = lambda x: x.T if richtung == "v" else x                       # u laeuft bei stehenden Profilen senkrecht
        grau = a.mean(2, keepdims=True)
        a = (a * 0.45 + grau * 0.55) * np.array((0.86, 0.84, 0.74), np.float32)
        algen = np.clip((F._noise(rng, n, 5) * 0.6 + F._noise(rng, n, 23) * 0.4 - 0.48) * 3.0, 0, 1) * 0.55
        a = a * (1 - algen[..., None]) + np.array((74, 80, 52), np.float32) * algen[..., None]
        lauf = np.clip(dreh(F._streif(rng, n, 4, 46)) - 0.55, 0, 1) * 1.3
        a = a * (1 - lauf[..., None] * 0.55) + np.array((60, 52, 40), np.float32) * lauf[..., None] * 0.55
        schimmel = np.clip(F._noise(rng, n, min(n // 2, 110)) - 0.70, 0, 1) * 2.2
        a *= (1 - np.clip(schimmel, 0, 0.6))[..., None]
        rauh = np.clip(algen + lauf, 0, 1)
        if material == "holz":
            chip = dreh(abplatzer(rng, n))
            holzton = np.array((112, 102, 86), np.float32) * (0.75 + 0.5 * dreh(F._streif(rng, n, min(n, 420), 12)))[..., None]
            a = a * (1 - chip[..., None]) + holzton * chip[..., None]
            a *= (1 - 0.45 * chip * (1 - np.roll(chip, 4, 0)))[..., None]
            rauh = np.clip(rauh + chip, 0, 1)
        orm[..., 1] = np.clip(orm[..., 1] + 70 * rauh, 0, 255)
        m = Mat(name, name, custom=(F._f(a), mt.custom[1], F._f(orm)), metal=1.0, rough=1.0); m.noatlas = True
        _cache[name] = m
    return _cache[name]


def mats(material, zust, seed=0):
    M = _mats0(material, zust, seed)
    if zust != "heil" and V["zust"] == "heil": return M
    profil, farbe = (pvc, V["farbe"]) if material == "pvc" else (holz, V["farbe"])
    M["RAHMEN"] = profil(farbe, "h"); M["RAHMEN_V"] = profil(farbe, "v")
    if material == "pvc": M["DICHT"] = M["FUGE"] = merke("dicht", dichtung)
    else: M["DICHT"] = merke("kitt_" + farbe, lambda: kitt(farbe))                             # Gehrungsfugen bleiben dunkel
    if V["zust"] != "heil":
        M["RAHMEN"] = altprofil(M["RAHMEN"], material, "h"); M["RAHMEN_V"] = altprofil(M["RAHMEN_V"], material, "v")
    g = copy.copy(F.glas({"heil": 0.12 if V["var"] == 2 else 0.26, "verwittert": 0.80, "beschaedigt": 0.55}[V["zust"]], seed=seed)); g.fit = True; g.noatlas = True; M["GLAS"] = g
    return M


def dreck_tex():
    """Ein Schmutzbild fuer alle Stellen: linke Haelfte Keil (Ecke unten links), rechte Haelfte Saum; koernige Maske."""
    n = 128; bilder = []
    for seed, keil in ((1, True), (5, False)):
        rng = np.random.default_rng(900 + seed)
        yy, xx = np.mgrid[0:n, 0:n].astype(np.float32) / (n - 1)
        d = np.clip(1.0 - (xx * 0.9 + (1 - yy) * 1.5), 0, 1) if keil else np.clip((yy - 0.15) * 0.8, 0, 1) * (0.25 + 1.1 * F._noise(rng, n, 9))
        korn = F._noise(rng, n, 64) * 0.55 + F._noise(rng, n, 17) * 0.45
        farbe = np.array((62, 56, 40), np.float32) * (0.7 + 0.7 * F._noise(rng, n, 24))[..., None]
        bilder.append(np.dstack([farbe, ((korn < d * 1.05) * 255).astype(np.float32)]))
    m = tmat("ls_fensterdreck", np.concatenate(bilder, 1), 0.95, maske=True); m.fit = False
    return m


def viereck(m, mat, p0, p1, p2, p3, hint=(0, 0, 1), u=(0.0, 1.0)):
    """p0 unten links, p1 unten rechts, p2 oben rechts, p3 oben links; u = Ausschnitt quer (Bild steht aufrecht)."""
    uv = [(u[0], 1), (u[1], 1), (u[1], 0), (u[0], 0)]; p = [p0, p1, p2, p3]
    m.tri(mat, p[0], p[1], p[2], hint=hint, uvs=[uv[0], uv[1], uv[2]]); m.tri(mat, p[0], p[2], p[3], hint=hint, uvs=[uv[0], uv[2], uv[3]])


def ecke(m, x, y, z, sx, w, h):
    """Schmutzkeil in einer unteren Ecke, sx = Richtung zur Mitte."""
    viereck(m, merke("dreck", dreck_tex), (x, y, z), (x + sx * w, y, z), (x + sx * w, y + h, z), (x, y + h, z), u=(0.004, 0.496))


def gardine_tex():
    """Altes duennes Gewebe (Scissor): verzogene, ungleiche Maschen, Laufmaschen, Mottenloecher; die Risskanten fransen in einzelne
    haengende Faeden aus. Links eine lange Bahn, rechts eine kuerzere."""
    if "gardine" not in _cache:
        n = 512; rng = np.random.default_rng(41)
        iy, ix = np.mgrid[0:n, 0:n].astype(np.float32); yy, xx = iy / (n - 1), ix / (n - 1)
        r = lambda f: F._noise(rng, n, f) - 0.5
        falte = 0.5 + 0.5 * np.sin(xx * 52 + 2 * np.sin(xx * 9))
        a = np.array((255, 250, 232), np.float32) * (0.74 + 0.26 * falte)[..., None]
        a *= (1.0 - 0.16 * np.clip(yy - 0.55, 0, 1) - 0.30 * np.clip(r(8) - 0.1, 0, 1))[..., None]          # unten leicht vergraut, Stockflecken
        wx = ix + r(20) * 16 + r(70) * 7; wy = iy + r(24) * 16 + r(60) * 7                                   # verzogene Faeden
        a *= (1.0 + 0.16 * r(200) - 0.10 * ((wx % 9) < 2) - 0.07 * ((wy % 9) < 2))[..., None]
        zz = r(40) * 0.07 + r(13) * 0.09 + r(120) * 0.035
        kl = 0.50 - 0.20 * np.sin(np.clip(yy * 1.5, 0, 1) * math.pi / 2) ** 2 + 0.12 * np.clip(yy - 0.62, 0, 1) * 3 + zz * 0.6
        kr = 0.70 + 0.16 * np.sin(np.clip(yy * 2.0, 0, 1) * math.pi / 2) ** 2 + zz * 0.6
        ul = 0.90 - 0.14 * xx + zz; ur = 0.55 + 0.20 * (xx - 0.85) + zz * 1.6
        links = (xx < kl) & (yy < ul); rechts = (xx > kr) & (yy < ur)
        stoff = links | rechts
        weit = 3.1 + r(14) * 5.0 + r(55) * 3.0                                                               # Maschenweite je Stelle anders, teils verfilzt
        luecke = ((wx % 9) < weit) & ((wy % 9) < weit) & (r(90) > -0.02)
        for _ in range(5):                                                                                   # Laufmaschen
            x0, y0, L, br = rng.uniform(0.04, 0.96) * n, rng.uniform(0.08, 0.6) * n, rng.uniform(40, 170), rng.uniform(2.5, 5)
            luecke |= (np.abs(wx - x0) < br) & (iy > y0) & (iy < y0 + L) & ~((wy % 9) < 2)
        motten = np.zeros((n, n), bool)
        fleck = [(0.13, 0.38, 17), (0.21, 0.66, 9), (0.08, 0.72, 6), (0.89, 0.30, 12), (0.30, 0.17, 5), (0.94, 0.44, 7), (0.17, 0.52, 4)]
        zack = r(60) * 1.5 + r(150) * 0.9
        for cx, cy, rad in fleck:
            motten |= np.hypot((ix - cx * n) / rad, (iy - cy * n) / (rad * 1.35)) + zack < 1.0
        s0 = 0.10 + 0.55 * (yy - 0.30) + r(25) * 0.05                                                        # ein schraeger Riss in der linken Bahn
        motten |= (np.abs(xx - s0) < 0.022 * np.clip(1 - np.abs(yy - 0.47) / 0.17, 0, 1) * (1 + 2 * r(45))) & (np.abs(yy - 0.47) < 0.17)
        steg = motten & ((wy % 9) < 1.6) & (r(30) > 0.05)                                                    # einzelne Faeden spannen noch ueber die Loecher
        # Fransen: je Faden eine eigene Laenge, haengt durch
        def faeden(dist, quer, mittel):
            lang = rng.exponential(mittel * 0.7, 200).astype(np.float32)
            lage = quer - np.clip(dist, 0, None) ** 2 / 120.0
            idx = np.clip((lage // 9).astype(int), 0, 199)
            return (dist >= -2) & (dist < lang[idx]) & ((lage % 9) < 2.6)
        gx = ix + r(30) * 4; gy = iy + r(34) * 4                                            # Fransen ruhiger als die Maschen
        fr = faeden((ix - kl * n), gy, 22) & (yy < ul - 0.01)
        fr |= faeden((kr * n - ix), gy + 3, 18) & (yy < ur - 0.01)
        fr |= faeden((iy - ul * n), gx, 20) & (xx < kl - 0.01)
        fr |= faeden((iy - ur * n), gx + 4, 17) & (xx > kr + 0.01)
        schiene = yy < 0.07
        bordure = links & (np.abs(wy / n - (0.80 - 0.14 * xx)) < 0.030) & (((wx + wy) % 26) < 12) & (((wx - wy) % 26) < 12)
        a = np.where((np.abs(wy / n - (0.73 - 0.14 * xx)) < 0.008)[..., None], a * 0.78, a)                                     # Saumnaht
        alpha = ((stoff & ~bordure & ~luecke & ~motten) | (steg & stoff) | fr | schiene) * 255.0
        _cache["gardine"] = tmat("ls_gardine_rest", np.dstack([a, alpha]), 0.92, maske=True, double=True)
    return _cache["gardine"]


def gardine(m, stange, x0, x1, y0, y1):
    """Scheibengardine am Fluegel (hinter dem Glas, oeffnet mit): Stange sichtbar unter dem oberen Fluegelholz, Stoff in Falten."""
    nu, nv = 49, 6; u = np.linspace(0, 1, nu); v = np.linspace(0, 1, nv)
    top = y1 - 0.045; hoehe = (y1 - y0) * 0.92
    P = np.zeros((nv, nu, 3)); UV = np.zeros((nv, nu, 2))
    for j, t in enumerate(v):
        for i, s in enumerate(u):
            P[j, i] = (x0 + 0.004 + (x1 - x0 - 0.008) * s, top - hoehe * t - 0.012 * t * math.sin(s * 52), -0.015 + 0.012 * math.sin(s * 52 + 2 * math.sin(s * 9)) * (0.45 + 0.55 * t)); UV[j, i] = (s, t)
    m.gitter(gardine_tex(), P, UV, hint=(0, 0, 1))
    m.tube(stange, (x0, top - 0.004, -0.001), (x1, top - 0.004, -0.001), 0.007, segs=8, caps=False, col=False)


def aufkleber_tex():
    if "aufkleber" not in _cache:
        w, h = 256, 176; im = Image.new("RGBA", (w, h), (0, 0, 0, 0)); d = ImageDraw.Draw(im)
        d.rounded_rectangle((4, 4, w - 5, h - 5), 18, fill=(184, 160, 80, 255), outline=(62, 50, 34, 255), width=7)
        d.polygon([(128, 20), (90, 84), (166, 84)], fill=(58, 46, 32, 255)); d.rectangle((123, 40, 133, 64), fill=(184, 160, 80, 255)); d.rectangle((123, 70, 133, 78), fill=(184, 160, 80, 255))
        f = ImageFont.truetype("arialbd.ttf", 23); d.text((w / 2, 112), "OBJEKT", font=f, fill=(62, 34, 26, 255), anchor="mm"); d.text((w / 2, 146), "ALARMGESICHERT", font=f, fill=(62, 34, 26, 255), anchor="mm")
        a = np.asarray(im, np.float32).copy(); rng = np.random.default_rng(8)
        bleich = np.clip(F._noise(rng, 256, 10)[:h, :w] - 0.35, 0, 1)[..., None]                                       # ausgeblichen, abgekratzt
        a[..., :3] = a[..., :3] * (1 - bleich * 0.45) + np.array((176, 170, 150), np.float32) * bleich * 0.45
        yy, xx = np.mgrid[0:h, 0:w]
        a[..., 3] *= (xx - yy * 0.9 < w - 52) & (F._noise(rng, 256, 70)[:h, :w] < 0.96)                                # Ecke abgerissen, Kratzer
        _cache["aufkleber"] = tmat("ls_aufkleber_alt", a, 0.55, maske=True)
    return _cache["aufkleber"]


def schraege(m, waag, senk, x0, x1, y0, y1, br, za, zi):
    """Auf Gehrung geschnittene schraege Leiste: aussen am Rand auf Tiefe za, um br nach innen auf zi."""
    a, b, c, d = x0 + br, x1 - br, y0 + br, y1 - br
    m.quad(waag, (x0, y0, za), (x1, y0, za), (b, c, zi), (a, c, zi), hint=(0, 0, 1))
    m.quad(waag, (a, d, zi), (b, d, zi), (x1, y1, za), (x0, y1, za), hint=(0, 0, 1))
    m.quad(senk, (x0, y0, za), (a, c, zi), (a, d, zi), (x0, y1, za), hint=(0, 0, 1))
    m.quad(senk, (b, c, zi), (x1, y0, za), (x1, y1, za), (b, d, zi), hint=(0, 0, 1))


def rundstab(m, waag, senk, x0, x1, y0, y1, z, r):
    """Profilierte Holzkante: Rundstab entlang der Innenkante."""
    for p, q in (((x0, y0, z), (x1, y0, z)), ((x0, y1, z), (x1, y1, z)), ((x0, y0, z), (x0, y1, z)), ((x1, y0, z), (x1, y1, z))):
        m.tube(senk, p, q, r, segs=8, caps=False, col=False)


def wetterschenkel(m, mat, x0, x1, y, z):
    """Schraege Tropfleiste auf dem unteren Fluegelholz (nur Holz)."""
    o, u, v = y + 0.040, y + 0.012, z + 0.022
    m.quad(mat, (x0, u, v), (x1, u, v), (x1, o, z), (x0, o, z), hint=(0, 1, 1))
    m.quad(mat, (x0, u, z), (x1, u, z), (x1, u, v), (x0, u, v), hint=(0, -1, 0))
    for x, h in ((x0, -1), (x1, 1)): m.tri(mat, (x, u, z), (x, u, v), (x, o, z), hint=(h, 0, 0))


def rissglas():
    """Ein Material fuer Spruenge: dunkel, glatt, halb durchsichtig. Im Durchblick kaum da, im Gegenlicht und im Spiegelglanz sichtbar."""
    m = Mat("ls_glasriss", "ls_glasriss", custom=(flachtex((34, 46, 43)), flachtex((128, 128, 255)), flachtex((255, 0.05 * 255, 0))), metal=1.0, rough=1.0, alpha=0.55, double=True)
    m.noatlas = True
    return m


def splitter(m, mat, punkte, normalen):
    """Dreieck mit eigenen Normalen (Normal-Versatz an den Bruchflaechen); nach vorn (+z) gewickelt."""
    a, b, c = (np.asarray(p, float) for p in punkte)
    if np.linalg.norm(np.cross(b - a, c - a)) < 1e-9: return
    ecken = list(zip((a, b, c), normalen))
    if np.cross(b - a, c - a)[2] < 0: ecken[1], ecken[2] = ecken[2], ecken[1]
    d = m._p(mat); o = len(d["P"])
    for p, n in ecken:
        d["P"].append(tuple(float(v) for v in p)); d["N"].append(tuple(float(v) for v in n)); d["T"].append((0.5, 0.5)); d["C"].append(0); d["S"].append(None)
    d["I"] += [o, o + 1, o + 2]


def kipp(richtung, grad):
    """Normale +z, um grad in Richtung (x, y) gekippt."""
    s = math.sin(math.radians(grad))
    return (richtung[0] * s, richtung[1] * s, math.cos(math.radians(grad)))


def sprung(m, x0, x1, y0, y1, rng, z=0.0118):
    """Sprungbild: Splitterstern am Einschlag, duenne Radialrisse bis zum Rand, wenige Querbrueche. Baender mit gekippten Randnormalen."""
    mat = _cache.setdefault("riss", rissglas())
    w, h = x1 - x0, y1 - y0; k = min(w, h)
    cx = x0 + w * rng.uniform(0.22, 0.78); cy = y0 + h * rng.uniform(0.18, 0.62)

    def band(pfad, b0, b1):
        """Band entlang pfad, Breite b0 -> b1; die beiden Kanten kippen ihre Normale gegeneinander."""
        n = len(pfad) - 1
        for i in range(n):
            p, q = np.array(pfad[i]), np.array(pfad[i + 1]); t = q - p; L = np.linalg.norm(t)
            if L < 1e-4: continue
            s = np.array((-t[1], t[0])) / L
            wa, wb = (b0 + (b1 - b0) * i / n) / 2, (b0 + (b1 - b0) * (i + 1) / n) / 2
            pl, pr, ql, qr = p + s * wa, p - s * wa, q + s * wb, q - s * wb
            nl_, nr_ = kipp(s, 16), kipp(-s, 7)
            splitter(m, mat, ((*pl, z), (*pr, z), (*qr, z)), (nl_, nr_, nr_))
            splitter(m, mat, ((*pl, z), (*qr, z), (*ql, z)), (nl_, nr_, nl_))

    def bis_rand(ang, teile=7):
        d = np.array((math.cos(ang), math.sin(ang)))
        tx = ((x1 if d[0] > 0 else x0) - cx) / d[0] if abs(d[0]) > 1e-6 else 9.0
        ty = ((y1 if d[1] > 0 else y0) - cy) / d[1] if abs(d[1]) > 1e-6 else 9.0
        L = min(tx, ty); s = np.array((-d[1], d[0])); ab = 0.0; pfad = [(cx, cy)]
        for i in range(1, teile + 1):
            ab += rng.normal(0, 0.007)
            p = np.array((cx, cy)) + d * L * i / teile + s * ab * (1 - 0.5 * i / teile)
            pfad.append((float(min(max(p[0], x0), x1)), float(min(max(p[1], y0), y1))))
        return pfad

    zahl = int(rng.integers(6, 9)); start = rng.uniform(0, 6.28)
    radial = []
    for i in range(zahl):
        ang = start + 6.2832 * (i + rng.uniform(-0.32, 0.32)) / zahl
        pf = bis_rand(ang)
        if i % 3 == 2: pf = pf[:int(rng.integers(3, 6))]                  # manche Risse laufen aus
        band(pf, 0.0030, 0.0012); radial.append(pf)
    for stufe in (1, 2):                                                   # kurze Querbrueche zwischen Nachbarrissen
        for i in range(zahl):
            a, b = radial[i], radial[(i + 1) % zahl]
            if min(len(a), len(b)) > stufe and rng.random() < (0.6 if stufe == 1 else 0.3):
                p, q = np.array(a[stufe]), np.array(b[stufe])
                mi = (p + q) / 2; mi = mi + (mi - (cx, cy)) * rng.uniform(-0.18, 0.05)
                band([tuple(p), tuple(mi), tuple(q)], 0.0018, 0.0012)
    for i in range(int(rng.integers(55, 75))):                             # Splitterstern: unregelmaessige Bruchstuecke, zur Mitte dicht, je eigene Flaechenneigung
        ang = rng.uniform(0, 6.2832); d = np.array((math.cos(ang), math.sin(ang))); s = np.array((-d[1], d[0]))
        r0 = abs(rng.normal(0, k * 0.035)); L = rng.uniform(0.008, 0.028) * (2.2 if rng.random() < 0.08 else 1.0); br = rng.uniform(0.0025, 0.007)
        fuss = np.array((cx, cy)) + d * r0
        ecken = [fuss + s * br * rng.uniform(0.3, 1.0), fuss - s * br * rng.uniform(0.3, 1.0), fuss + d * L + s * rng.uniform(-br, br)]
        ecken = [(float(min(max(p[0], x0), x1)), float(min(max(p[1], y0), y1)), z + 0.0002 + 0.000004 * i) for p in ecken]
        nn = kipp((math.cos(rng.uniform(0, 6.28)), math.sin(rng.uniform(0, 6.28))), rng.uniform(4, 24))
        splitter(m, mat, ecken, (nn, nn, nn))
    loch = [(cx + r * math.cos(a), cy + r * math.sin(a)) for a, r in ((6.2832 * i / 9, rng.uniform(0.006, 0.014)) for i in range(9))]
    for i in range(9):                                                     # zermahlene Mitte, doppelt belegt = dichter
        for dz in (0.0004, 0.0006):
            splitter(m, mat, ((cx, cy, z + dz), (*loch[i], z + dz), (*loch[(i + 1) % 9], z + dz)), (kipp((1, 0), 0),) * 3)


def fluegel(m, M, x0, x1, y0, y1, spr, griff=None, z0=-0.03, z1=0.042, glas_ok=True, kol=True):
    _fluegel0(m, M, x0, x1, y0, y1, spr, griff, z0=z0, z1=z1, glas_ok=glas_ok, kol=kol)
    D = M["DICHT"]; R = M["RAHMEN"]; RV = M["RAHMEN_V"]; sw = F.SW
    a, b, c, d = x0 + sw, x1 - sw, y0 + sw, y1 - sw                   # lichte Glasflaeche
    if V["mat"] == "holz":
        schraege(m, D, D, a, b, c, d, 0.016, 0.031, 0.0095)            # Kittfase direkt am Glas
        rundstab(m, R, RV, a, b, c, d, z1 - 0.003, 0.0065)
        wetterschenkel(m, R, x0 + 0.006, x1 - 0.006, y0, z1)
        rand = 0.016
    else:
        schraege(m, R, RV, a, b, c, d, 0.013, z1, 0.0135)               # glatte Glasleiste
        schraege(m, D, D, a + 0.013, b - 0.013, c + 0.013, d - 0.013, 0.006, 0.0135, 0.0095)
        rand = 0.019
    a, b, c, d = a + rand, b - rand, c + rand, d - rand
    ecke(m, a, c, 0.0105, 1, 0.18, 0.11); ecke(m, b, c, 0.0105, -1, 0.12, 0.07)                      # Glasecken unten
    yf = y0 + 0.040 if V["mat"] == "holz" else y0
    ecke(m, x0, yf, z1 + 0.0011, 1, 0.15, 0.065); ecke(m, x1, yf, z1 + 0.0011, -1, 0.10, 0.05)         # Fluegelecken
    if V["zust"] != "heil":                                            # Dreck steht hoch in den Glasecken
        ecke(m, a - rand, c - rand, 0.0108, 1, 0.36, 0.24); ecke(m, b + rand, c - rand, 0.0108, -1, 0.30, 0.18)
    if V["zust"] == "beschaedigt":
        rng = np.random.default_rng(zlib.crc32(("riss%s%.2f%.2f%.2f" % (V["mat"], x0, x1, y1)).encode()))
        g0, g1, g2, g3 = x0 + sw + 0.004, x1 - sw - 0.004, y0 + sw + 0.004, y1 - sw - 0.004
        sprung(m, g0, g1, g2, g3, rng)                                   # ein Einschlag je Scheibe
    if V["var"] == 2:
        gardine(m, M["BESCHLAG_D"], a - 0.01, b + 0.01, c - 0.01, d + 0.01)
        aw, ah = 0.16, 0.11; ax, ay = b - aw - 0.012, c + 0.04
        viereck(m, aufkleber_tex(), (ax, ay, 0.0102), (ax + aw, ay - 0.008, 0.0102), (ax + aw + 0.008, ay + ah - 0.008, 0.0102), (ax + 0.008, ay + ah, 0.0102))


def baenke(m, w, zoff, stein):
    """Wie p25.baenke, aber Sohlbank mit eigener Gebrauchstextur (der Spiel-Austausch von ls_sohlbank_alu greift so nicht) und Schmutz obenauf."""
    YB = B.YB
    schief = V["zust"] == "beschaedigt"
    Bk = copy.copy(C.mat("Concrete034", 1.0, "heil", (188, 180, 160), name="ls_fensterbank_innen", strength=0.4)); Bk.name = "ls_fensterbank_innen"; Bk.noatlas = True
    zf0, zf1 = zoff - 0.07, zoff + 0.065; x0, x1 = -w / 2, w / 2
    def zelle(mk):                              # nach dem Schiefstellen nichts ueber die Zellenbreite hinaus
        for mt, d_ in m.prims.items():
            i0 = mk[0].get(mt, 0); d_["P"][i0:] = [(min(max(float(v[0]), x0), x1), float(v[1]), float(v[2])) for v in d_["P"][i0:]]
    mk = m.mark()
    m.box(Bk, x0, x1, YB - 0.032, YB, max(-0.5, min(zf0 - 0.04, -0.47)), zf0 + 0.01, ch=0.005, col=False)
    if schief:                                  # Fensterbrett innen: linkes Ende abgesackt (bleibt ueber der Zellenunterkante)
        R = F.rot_z(math.atan(0.012 / w)); p = np.array((x1, YB - 0.032, 0.0)); m.xform(mk, R, p - R @ p)
        zelle(mk)
    hub = F.rot_z(math.atan(0.05 / w)); dreh = np.array((x0, YB, 0.0))        # beschaedigt: rechtes Ende der Aussenbank 5 cm hochgehebelt
    def heben(mk):
        if not schief: return
        m.xform(mk, hub, dreh - hub @ dreh)
        zelle(mk)
    mk = m.mark()
    if stein:
        m.box(B.laibung(False, sturz=True), x0, x1, 0.0, YB, zf1 - 0.01, 0.5495, ch=0.004, col=False)
        heben(mk)                              # Stein ist ein Riegel: hebt als Ganzes, Spalt darunter
    else:
        if "bank" not in _cache:
            n = 512; rng = np.random.default_rng(23)
            a = np.ones((n, n, 3), np.float32) * np.array((92, 93, 88), np.float32) * (0.90 + 0.12 * F._noise(rng, n, 30) + 0.08 * F._noise(rng, n, 5))[..., None]
            yy, xx = np.mgrid[0:n, 0:n].astype(np.float32) / (n - 1)
            s = np.clip((F._noise(rng, n, 6) * 0.65 + F._noise(rng, n, 26) * 0.35 - 0.58) * 2.0, 0, 1) * 0.30               # Wasserflecken mit Rand
            for _ in range(5):                                                                                                    # einzelne Laufspuren vom Rahmen zur Kante
                x = rng.uniform(0.03, 0.97); br = rng.uniform(0.005, 0.022); lang = rng.uniform(0.35, 1.0)
                s += np.clip(1 - np.abs(xx - x - 0.012 * np.sin(yy * rng.uniform(5, 14))) / br, 0, 1) * np.clip((lang - (1 - yy)) / 0.3, 0, 1) * rng.uniform(0.18, 0.40)
            s += np.clip(F._noise(rng, n, 120) - 0.76, 0, 1) * 0.9
            s = np.clip(s, 0, 0.82)[..., None]
            a = a * (1 - s) + np.array((64, 56, 40), np.float32) * s
            A = tmat("ls_sohlbank_geb", a, 0.55); A.fit = False; A.uv = 1.0; _cache["bank"] = A
        A = _cache["bank"]
        if V["zust"] != "heil":                                     # verwittert: gruen-braun angelaufen
            if "bank_verw" not in _cache:
                al, rng = np.asarray(Image.open(io.BytesIO(A.custom[0])).convert("RGB"), np.float32), np.random.default_rng(29)
                t = np.clip((F._noise(rng, al.shape[0], 7) * 0.6 + F._noise(rng, al.shape[0], 40) * 0.4 - 0.42) * 2.6, 0, 1)[..., None] * 0.7
                V_ = tmat("ls_sohlbank_geb_verw", al * 0.85 * (1 - t) + np.array((58, 62, 36), np.float32) * t, 0.75); V_.fit = False; V_.uv = 1.0; _cache["bank_verw"] = V_
            A = _cache["bank_verw"]
        mk = m.mark()
        m.box(A, x0, x1, YB - 0.012, YB, zf1 - 0.01, 0.5495, ch=0.002, col=False)
        heben(mk)                              # Blech: nur das Deckblech, die Schuerze bleibt stehen
        m.box(A, x0, x1, 0.0, YB, 0.537, 0.5492, ch=0.002, col=False)
    mk = m.mark()
    y = YB + 0.0012; D = merke("dreck", dreck_tex); saum = (0.504, 0.996)
    za, zb = min(zf1 + 0.09, 0.5495), min(zf1 + 0.06, 0.5495)
    viereck(m, D, (x0, y, za), (x0 + 0.62, y, za), (x0 + 0.62, y, zf1), (x0, y, zf1), hint=(0, 1, 0), u=saum)       # Saum am Blendrahmen
    viereck(m, D, (x1 - 0.30, y, zb), (x1, y, zb), (x1, y, zf1), (x1 - 0.30, y, zf1), hint=(0, 1, 0), u=saum)
    if V["zust"] != "heil":                                          # Dreck ueber die ganze Bank
        for k in range(int(w / 0.5)):
            xa = x0 + 0.5 * k
            viereck(m, D, (xa, y + 0.0006, 0.5495), (xa + 0.5, y + 0.0006, 0.5495), (xa + 0.5, y + 0.0006, zf1), (xa, y + 0.0006, zf1), hint=(0, 1, 0), u=saum)
    heben(mk)
    if not stein: viereck(m, D, (x0, 0.0, 0.5498), (x0 + 0.34, 0.0, 0.5498), (x0 + 0.34, YB, 0.5498), (x0, YB, 0.5498), u=saum)


def netz_tex(seed):
    n = 512; rng = np.random.default_rng(seed)
    im = Image.new("RGBA", (n, n), (112, 108, 98, 0)); d = ImageDraw.Draw(im)
    winkel = [0.03, 0.20, 0.42, 0.66, 0.91, 1.14, 1.36, 1.54]
    for a in winkel:        # Speichen aus der Ecke (Bild oben links)
        L = n * rng.uniform(0.74, 1.0); d.line([(0, 0), (L * math.cos(a), L * math.sin(a))], fill=(124, 120, 110, 255), width=2)
    for r in (0.13, 0.20, 0.27, 0.35, 0.43, 0.52, 0.62, 0.72):
        for i in range(len(winkel) - 1):
            if rng.random() < 0.16: continue
            p = [(n * r * rng.uniform(0.93, 1.07) * math.cos(a), n * r * rng.uniform(0.93, 1.07) * math.sin(a)) for a in (winkel[i], winkel[i + 1])]
            mitte = ((p[0][0] + p[1][0]) * 0.46, (p[0][1] + p[1][1]) * 0.46)                                            # Durchhang zur Ecke
            d.line([p[0], mitte, p[1]], fill=(114, 110, 100, 255), width=1)
    for _ in range(500):    # verstaubte, dichte Ecke
        r = abs(rng.normal(0, 0.11)) * n; a = rng.uniform(0, 1.57); x, y = r * math.cos(a), r * math.sin(a); s = rng.uniform(0.8, 3.2)
        d.ellipse((x - s, y - s, x + s, y + s), fill=(96, 90, 78, 255))
    a = np.asarray(im, np.float32).copy()
    yy, xx = np.mgrid[0:n, 0:n].astype(np.float32) / (n - 1)
    a[..., 3] *= rng.random((n, n)) > 0.15 + 0.55 * np.clip(np.hypot(xx, yy), 0, 1)                    # weich: Faeden loesen sich nach aussen in Koernchen auf
    return tmat("ls_spinnwebe", a, 0.95, maske=True, double=True)


def spinnwebe(m, zoff, links, w=1, h=1):
    """Ecke aus Blendrahmen, Laibung (Zellenkante) und Sturz; Tiefe auf die Zelle begrenzt (Lage vorn: fast flach auf der Rahmenecke)."""
    s = -1 if links else 1
    zr = zoff + 0.068; xe = (w / 2 - 0.003) * s; L = 0.20; o = h - 0.003; zt = lambda dz: min(zr + dz, 0.499)
    viereck(m, netz_tex(5 if links else 6), (xe, o - L, zt(0.05)) if links else (xe - s * L, o - L, zr), (xe - s * L, o - L, zr) if links else (xe, o - L, zt(0.05)),
            (xe - s * L, o, zt(0.12)) if links else (xe, o, zt(0.16)), (xe, o, zt(0.16)) if links else (xe - s * L, o, zt(0.12)))


def bauen(material, stil, variante=1, lage="mitte", farbe="weiss", w=1, h=1, zust="heil"):
    """lage "alt" = Name ohne Suffix. farbe weiss = bisherige ID, sonst Suffix _braun / _anthrazit."""
    F.mats, F.fluegel, B.baenke = mats, fluegel, baenke
    V.update(var=variante, mat=material, farbe=farbe, zust=zust)
    basis = "heil" if zust == "heil" else "verschmutzt"                  # Blaetter bleiben beweglich, Innenputz gealtert
    name, m, blatts, part_t, anims, extras = B.bauen(material, stil, w, basis, lage, h)
    zoff = B.LAGEN[lage]
    M = F.mats(material, basis)
    x, y0, y1 = w / 2 - F.FW, B.YB + F.FW, h - F.FW; z1 = zoff + 0.065                        # Innenkante Blendrahmen
    if material == "holz": rundstab(m, M["RAHMEN"], M["RAHMEN_V"], -x, x, y0, y1, z1 - 0.002, 0.008)
    else: schraege(m, M["RAHMEN"], M["RAHMEN_V"], -x - 0.012, x + 0.012, y0 - 0.012, y1 + 0.012, 0.014, z1 + 0.0004, z1 - 0.014)
    spinnwebe(m, zoff, variante == 1 and material == "pvc", w, h)
    if zust != "heil":
        spinnwebe(m, zoff, not (variante == 1 and material == "pvc"), w, h)
        name = name.replace("_verschmutzt", "")
    if stil.startswith("zweifluegel"):                       # Setzholz: stehende Maserung / Profil davor (p22 legt dort das liegende Bild)
        m.box(M["RAHMEN_V"], -0.022, 0.022, B.YB + F.FW + 0.004, h - F.FW - 0.004, zoff + 0.0495, zoff + 0.056, ch=0.0025, col=False)
    zusatz = ("_v%d" % variante if variante != 1 else "") + ("_" + farbe if farbe != "weiss" else "")
    name = name.replace("_%dx%d" % (w, h), "_%dx%d" % (w, h) + zusatz) + ("" if zust == "heil" else "_" + zust)
    extras = dict(extras, textur_quelle="eigene (prozedural), cc0:Concrete034, cc0:Plaster001", muster="p46", farbe=farbe, zustand=zust)
    return name, m, blatts, part_t, anims, extras


def atlasen(meshes, kappe=1024):
    """Alle Fenstermaterialien ausser Glas und Laibungs-Slots in zwei Bilder packen (deckend JPEG, Maske PNG): je Knoten hoechstens
    zwei eigene Flaechen statt bis zu neun. Kachelnde UVs werden dabei ausgerollt, beidseitige Teile bekommen Rueckseiten-Dreiecke.
    Die 0,74-Daempfung, die das Spiel sonst auf ls_pvcprofil_*/ls_fensterlack_* legt, steckt hier im Bild."""
    fest = lambda mt: mt.name.startswith(("ls_fensterglas", "ls_glasriss", "ls_laibung")) or getattr(mt, "laibung", False) or getattr(mt, "uv2y", None) is not None
    for maske in (False, True):
        teile = {}                                              # Mat -> [(mesh, P, N, T je Dreiecksecke)]
        for m in meshes:
            for mt in [x for x in m.prims if not fest(x) and (x.alpha == "mask") == maske]:
                d = m.prims.pop(mt); I = np.array(d["I"]).reshape(-1, 3)
                P, N, T = (np.array(d[k], float)[I] for k in ("P", "N", "T"))
                T = T - np.floor(T.min(1, keepdims=True) + 1e-6)          # je Dreieck um ganze Kacheln an den Ursprung
                if mt.double: P, N, T = np.concatenate([P, P[:, ::-1]]), np.concatenate([N, -N[:, ::-1]]), np.concatenate([T, T[:, ::-1]])
                teile.setdefault(mt, []).append((m, P, N, T))
        if not teile: continue
        stuecke = []
        for mt, liste in teile.items():
            blobs = mt.custom if mt.custom else glbbau.material_set(mt.setname, mt.tint, tag=mt.tag)
            bilder = [np.asarray(Image.open(io.BytesIO(b)).convert("RGBA" if maske and k == 0 else "RGB")) for k, b in enumerate(blobs)]
            alle = np.concatenate([t.reshape(-1, 2) for _, _, _, t in liste]); lo, hi = alle.min(0), alle.max(0)
            H, W = bilder[0].shape[:2]
            if all(b.reshape(-1, b.shape[2]).std(0).max() < 1.5 for b in bilder): groesse, fest_uv = (8, 8), True      # einfarbig
            else: groesse, fest_uv = tuple(int(min(max(math.ceil((hi[i] - lo[i]) * n), 8), kappe)) for i, n in ((0, W), (1, H))), False
            stuecke.append(dict(mt=mt, liste=liste, bilder=bilder, lo=lo, span=np.maximum(hi - lo, 1e-6), groesse=groesse, fest=fest_uv))
        BREITE, R, mass = 2048, 6, 0.72
        stuecke.sort(key=lambda e: (-e["groesse"][1], e["mt"].name))
        while True:                                             # Regal-Packung; passt es nicht in 2048, alles etwas kleiner
            x = y = hoch = 0
            for e in stuecke:
                w, h = (max(8, int(v * mass)) for v in e["groesse"])
                if x + w + 2 * R > BREITE: x, y, hoch = 0, y + hoch, 0
                e["ort"] = (x + R, y + R, w, h); x += w + 2 * R; hoch = max(hoch, h + 2 * R)
            if y + hoch <= 2048: break
            mass *= 0.9
        hoehe = (y + hoch + 3) // 4 * 4
        breite = (max(e["ort"][0] + e["ort"][2] + R for e in stuecke) + 3) // 4 * 4
        atlas = [np.zeros((hoehe, breite, 4 if maske else 3), np.uint8), np.full((hoehe, breite, 3), (128, 128, 255), np.uint8), np.full((hoehe, breite, 3), (255, 200, 0), np.uint8)]
        for e in stuecke:
            x, y, w, h = e["ort"]; mt = e["mt"]
            for k, b in enumerate(e["bilder"]):
                H, W = b.shape[:2]
                nx, ny = (8, 8) if e["fest"] else (max(int(math.ceil(e["span"][0] * W)), 1), max(int(math.ceil(e["span"][1] * H)), 1))
                iu = (np.floor((e["lo"][0] + (np.arange(nx) + 0.5) / nx * (0 if e["fest"] else e["span"][0])) * W).astype(int)) % W
                iv = (np.floor((e["lo"][1] + (np.arange(ny) + 0.5) / ny * (0 if e["fest"] else e["span"][1])) * H).astype(int)) % H
                c = b[iv][:, iu]
                c = np.asarray(Image.fromarray(c, "RGBA" if c.shape[2] == 4 else "RGB").resize((w, h), Image.LANCZOS if c.shape[2] == 3 else Image.BILINEAR), np.float32)
                if k == 0 and mt.name.startswith(("ls_pvcprofil", "ls_fensterlack")): c[..., :3] *= 0.74
                if k == 2: c[..., 1] *= mt.rough; c[..., 2] *= mt.metal
                atlas[k][y - R:y + h + R, x - R:x + w + R] = np.pad(np.clip(c + 0.5, 0, 255).astype(np.uint8), ((R, R), (R, R), (0, 0)), mode="edge")
        def bild(a, art):
            b = io.BytesIO(); Image.fromarray(a).save(b, art, **(dict(optimize=True) if art == "PNG" else dict(quality=90))); return b.getvalue()
        name = "ls_fensteratlas_maske" if maske else "ls_fensteratlas"
        ziel = Mat(name, name, custom=(bild(atlas[0], "PNG" if maske else "JPEG"), bild(atlas[1], "JPEG"), bild(atlas[2], "JPEG")), metal=1.0, rough=1.0)
        ziel.noatlas = True
        if maske: ziel.alpha = "mask"
        for e in stuecke:
            x, y, w, h = e["ort"]
            for m, P, N, T in e["liste"]:
                uv = np.full(T.shape, 0.5) if e["fest"] else (T - e["lo"]) / e["span"]
                uv = (np.array((x, y)) + uv * (w, h)) / (breite, hoehe)
                d = m.prims.setdefault(ziel, dict(P=[], N=[], T=[], I=[], C=[], S=[]))
                ecken, um = np.unique(np.concatenate([P, N, uv], 2).reshape(-1, 8).round(6), axis=0, return_inverse=True)
                n0 = len(d["P"])
                d["P"] += ecken[:, :3].tolist(); d["N"] += ecken[:, 3:6].tolist(); d["T"] += ecken[:, 6:].tolist()
                d["C"] += [0] * len(ecken); d["S"] += [None] * len(ecken); d["I"] += (um.ravel() + n0).tolist()


def schreiben(out, material, stil, variante, lage="mitte", farbe="weiss", w=1, h=1, zust="heil"):
    name, m, blatts, part_t, anims, extras = bauen(material, stil, variante, lage, farbe, w, h, zust)
    atlasen([m] + list(blatts.values()), 1024 if w == h == 1 else 2048)
    os.environ["LS_COLNAME"] = "-col" if blatts else "-colonly"
    write_glb(os.path.join(out, name + ".glb"), name, m, parts=blatts or None, part_t=part_t or None, anims=anims or None, extras=extras,
              empties=[dict(name="ls_fahnen", parent=name, t=(0, 0, 0))])
    os.environ["LS_COLNAME"] = "-colonly"
    tris = sum(len(d["I"]) // 3 for ms in [m] + list(blatts.values()) for d in ms.prims.values())
    flaechen = sum(len(ms.prims) for ms in [m] + list(blatts.values()))
    print(name, tris, "Dreiecke,", flaechen, "Flaechen")
    assert tris <= 8000


if __name__ == "__main__":
    os.makedirs(sys.argv[1], exist_ok=True)
    if "zustand" in sys.argv[2:]:
        glbbau.EXTERN_TEX["dir"] = os.path.join(sys.argv[1], "tex")          # gemeinsame Texturen statt je GLB eingebettet
        for material, stil in GROSS:
            for h in (1, 2):
                for zust in ("verwittert", "beschaedigt"):
                    for lage in ("mitte", "vorn", "hinten") + (("alt",) if h == 1 else ()):
                        schreiben(sys.argv[1], material, stil, 1, lage=lage, w=2, h=h, zust=zust)
        sys.exit()
    if "gross" in sys.argv[2:]:                                 # nur die grossen Muster 2x1 / 2x2 (2x2 gibt es nur mit Einbaulage)
        for material, stil in GROSS:
            for h in (1, 2):
                for lage in ("mitte", "vorn", "hinten") + (("alt",) if h == 1 else ()):
                    schreiben(sys.argv[1], material, stil, 1, lage=lage, w=2, h=h)
        sys.exit()
    for muster in MUSTER:
        for lage in ("mitte", "vorn", "hinten", "alt"):
            schreiben(sys.argv[1], *muster, lage=lage)
    for material, stil, farbe in FARB_MUSTER:                  # Farbmuster nur in der Grundlage; alle Lagen beim Ausrollen
        schreiben(sys.argv[1], material, stil, 1, "alt", farbe)
