"""P22 Fensterfamilie (Block-Bauer 16.12.2026): Holz- und Kunststofffenster 1x1 und 2x1, je 4 Bauarten x 6 Zustaende.
Aufruf: python p22_fenster.py [ausgabeordner]
Konvention: Ursprung unten Mitte, Fensterebene z=0, Front (Aussen) +Z, 1 m = 1 Einheit. Flaeche 1,0 x 1,0 bzw. 2,0 x 1,0 m, Tiefe -0,07..+0,14 (mit Fensterbank).
Bauarten 1x1: einfluegel, sprossen, oberlicht, fest. 2x1: zweifluegel, zweifluegel_sprossen, schiebe, fest.
Zustaende: heil, verschmutzt (beide mit Blatt-Knoten zum Oeffnen), gesprungen, zerbrochen, zugenagelt, ausgerissen (statisch).
Materialien: nur CC0 (ambientCG WoodFloor064/Planks040) oder prozedural. Je Block <= 6 Materialien, keine Emission.
ID: ls_block_fenster_<holz|pvc>_<bauart>_<w>x1[_<zustand>]"""
import math, os, sys
import numpy as np
from PIL import Image
from glbbau import Mat, Mesh, write_glb
import cc0mat as C

OUT = sys.argv[1] if len(sys.argv) > 1 else r"E:\LordSurvival\_arbeit\wsf1"
log = []
FW = 0.058        # Blendrahmen-Breite (Ansicht <= 60-70 mm, Koordinator 16.12.)
SW = 0.043        # Fluegelrahmen-Breite
H = 1.0
YS = 0.04         # Oberkante Fensterbank


def rot_y(a): return np.array([[math.cos(a), 0, math.sin(a)], [0, 1, 0], [-math.sin(a), 0, math.cos(a)]])
def rot_z(a): return np.array([[math.cos(a), -math.sin(a), 0], [math.sin(a), math.cos(a), 0], [0, 0, 1]])
def rot_x(a): return np.array([[1, 0, 0], [0, math.cos(a), -math.sin(a)], [0, math.sin(a), math.cos(a)]])
def alles(m): return ({k: 0 for k in m.prims}, 0)


def _noise(rng, n, f):
    g = rng.random((f, f)).astype(np.float32)
    return np.asarray(Image.fromarray((g * 255).astype(np.uint8)).resize((n, n), Image.BICUBIC), np.float32) / 255.0


_gl = {}
def _f(arr): return C._jpg(Image.fromarray(np.clip(arr, 0, 255).astype(np.uint8)), 90)


def _streif(rng, n, zeilen, spalten):
    """Streifen laengs u (Zeilen = Faserdichte quer, Spalten = Variation laengs)."""
    g = rng.random((zeilen, spalten)).astype(np.float32)
    return np.asarray(Image.fromarray((g * 255).astype(np.uint8)).resize((n, n), Image.BICUBIC), np.float32) / 255.0


_hl = {}
def holzlack(verw, vertikal, farbe=None):
    """Deckend lackiertes Holzprofil: feine Maserung in Laengsrichtung (u horizontal; vertikal=True dreht um 90 Grad),
    verwittert: Lack blaettert in Flecken und kantennah ab (blankes graues Holz), Schmutz unten."""
    key = (verw, vertikal, farbe)
    if key in _hl: return _hl[key]
    n = 512; rng = np.random.default_rng(77 + int(verw) * 5)
    fein = _streif(rng, n, 150, 5) * 0.6 + _streif(rng, n, 60, 3) * 0.4
    grob = _streif(rng, n, 14, 2)
    jahr = _streif(rng, n, 7, 4)
    lack = np.array(farbe or ((206, 200, 186) if verw else (218, 215, 206)), np.float32)   # nicht reinweiss (Lord 12:46 grell)
    holz = np.array((142, 124, 100), np.float32)[None, None] * (0.7 + 0.5 * fein[..., None])
    a = lack[None, None] * (0.97 + 0.045 * fein[..., None] - 0.03 * grob[..., None])
    ab = np.zeros((n, n), np.float32)
    if verw:
        fl = _noise(rng, n, 7) * 0.55 + _noise(rng, n, 26) * 0.3 + _streif(rng, n, 80, 3) * 0.15
        ab = np.clip((fl - 0.60) * 6.0, 0, 1)
        a = a * (1 - ab[..., None]) + holz * ab[..., None]
        smutz = np.linspace(0.0, 1.0, n)[:, None] ** 3 * 0.25 + _noise(rng, n, 12) * 0.12
        a = a * (1 - smutz[..., None] * 0.9) + np.array((70, 62, 50), np.float32) * (smutz[..., None] * 0.9)
        a = a * np.array((1.0, 0.99, 0.94))[None, None]
    riss = np.zeros((n, n), np.float32)
    if not verw:
        u = np.linspace(0, 1, n)[None, :] * np.ones((n, 1))
        ecke = np.clip(1.0 - np.minimum(u, 1 - u) / 0.14, 0, 1)                      # Gehrungen
        for _ in range(26):                                                         # kurze Haarrisse im Lack, meist an den Ecken
            x = int((rng.random() ** 2 * 0.16 if rng.random() < 0.7 else rng.random() * 0.9) * n); x = x if rng.random() < 0.5 else n - 1 - x
            y = float(rng.integers(0, n))
            for q in range(int(rng.integers(12, 46))):
                y += rng.uniform(-0.35, 0.35); riss[int(y) % n, min(n - 1, max(0, x + q - 20))] = 1.0
        smutz = ecke ** 2 * (0.10 + 0.16 * _noise(rng, n, 22)) + np.linspace(0.0, 1.0, n)[:, None] ** 4 * 0.14 * _noise(rng, n, 11) + np.clip(_noise(rng, n, 34) - 0.72, 0, 1) * 0.35
        a = a * (1 - smutz[..., None]) + np.array((92, 82, 66), np.float32) * smutz[..., None]
        a = a * (1 - riss[..., None] * 0.30)
    h = fein * 0.5 + grob * 0.2 + ab * 0.4 + jahr * 0.15 - riss * 0.5
    dx = np.gradient(h, axis=1); dy = np.gradient(h, axis=0)
    nrm = np.stack([128 - dx * 160, 128 + dy * 160, np.full((n, n), 255.0)], -1)
    orm = np.stack([np.full((n, n), 255.0), 125 + 70 * ab, np.zeros((n, n))], -1)
    arrs = (a, nrm, orm)
    if vertikal: arrs = tuple(np.transpose(x, (1, 0, 2)) for x in arrs)
    nm = "ls_fensterlack_%s_%s" % ("alt" if verw else "neu", "v" if vertikal else "h")
    m = Mat(nm, nm, custom=(_f(arrs[0]), _f(arrs[1]), _f(arrs[2])), metal=1.0, rough=1.0)
    _hl[key] = m; return m


_pv = {}
def pvcprofil(verw, vertikal):
    """Weisses Kunststoffprofil: gerundete Kammerflaeche (heller Mittelstreifen, dunklere Raender), feine Dichtungs-/Glasleistenrille, leichte Vergilbung,
    in den Ecken (u-Enden) und unten Schmutz; verwittert: staerker gelb, Schlieren."""
    key = (verw, vertikal)
    if key in _pv: return _pv[key]
    n = 256; rng = np.random.default_rng(311 + int(verw) * 9)
    v = np.linspace(0, 1, n)[:, None] * np.ones((1, n)); u = np.linspace(0, 1, n)[None, :] * np.ones((n, 1))
    rund = 1.0 - 0.10 * (2 * np.abs(v - 0.5)) ** 2
    rille = np.exp(-((v - 0.2) / 0.012) ** 2) + np.exp(-((v - 0.8) / 0.012) ** 2)
    sp = _noise(rng, n, 40) * 0.5 + _noise(rng, n, 9) * 0.5
    ende = np.clip(1.0 - np.minimum(u, 1 - u) / 0.10, 0, 1) ** 2
    gelb = (0.10 if not verw else 0.25) * (_noise(rng, n, 6) * 0.6 + 0.4) + ende * (0.10 if not verw else 0.15)
    sm = ende * (0.12 + 0.10 * _noise(rng, n, 24)) + (np.linspace(0, 1, n)[:, None] ** 4) * (0.09 if not verw else 0.12) + _noise(rng, n, 14) * (0.03 if not verw else 0.05) + np.clip(_noise(rng, n, 30) - 0.74, 0, 1) * 0.30      # Gehrungen, unten, Flecken
    base = np.stack([np.full((n, n), 222.0), np.full((n, n), 220.0), np.full((n, n), 213.0)], -1) * rund[..., None]   # RAL 9016 gealtert, Albedo ~0,72 lin (Lord 12:46: Fenster weiss grell)
    base = base * (1 - gelb[..., None] * np.array((0.05, 0.12, 0.45))[None, None]) 
    base = base * (1 - sm[..., None] * 0.8) * (1 - rille[..., None] * 0.35) * (0.97 + 0.04 * sp[..., None])
    h = rund * 0.5 - rille * 0.8
    dx = np.gradient(h, axis=1); dy = np.gradient(h, axis=0)
    nrm = np.stack([128 - dx * 90, 128 + dy * 90, np.full((n, n), 255.0)], -1)
    orm = np.stack([np.full((n, n), 255.0) * (1 - rille * 0.5), np.full((n, n), 172.0 + 60 * sm), np.zeros((n, n))], -1)
    arrs = (base, nrm, orm)
    if vertikal: arrs = tuple(np.transpose(x, (1, 0, 2)) for x in arrs)
    nm = "ls_pvcprofil_%s_%s" % ("alt" if verw else "neu", "v" if vertikal else "h")
    m = Mat(nm, nm, custom=(_f(arrs[0]), _f(arrs[1]), _f(arrs[2])), metal=1.0, rough=1.0)
    _pv[key] = m; return m


def glas(schmutz, seed=0):
    """Glas je Seed anders: Randdreck in 1-2 Ecken, einzelne Regenlaufspuren, Fingerabdruecke, Flecken; ORM: sauber glatt, schmutzig rauh."""
    key = (round(schmutz, 2), seed)
    if key in _gl: return _gl[key]
    n = 256; rng = np.random.default_rng(300 + seed)
    yy, xx = np.mgrid[0:n, 0:n].astype(np.float32) / (n - 1)
    mask = _noise(rng, n, 6) * 0.25 * schmutz
    for k in range(int(rng.integers(1, 3))):             # Ecken
        cx, cy = float(rng.integers(0, 2)), float(rng.integers(0, 2))
        d = np.sqrt((xx - cx) ** 2 + (yy - cy) ** 2)
        mask += np.clip(1 - d / rng.uniform(0.25, 0.5), 0, 1) ** 1.5 * rng.uniform(0.5, 0.9) * (0.4 + schmutz)
    mask += np.clip(1 - np.minimum(np.minimum(xx, 1 - xx), np.minimum(yy, 1 - yy)) / 0.07, 0, 1) * 0.45 * (0.3 + schmutz)
    for k in range(int(rng.integers(2, 6 if schmutz > 0.3 else 3))):       # Laufspuren (nur einzelne)
        cx = rng.uniform(0.05, 0.95); wd = rng.uniform(0.006, 0.02); top = rng.uniform(0.0, 0.5); ln = rng.uniform(0.2, 0.7)
        wob = 0.01 * np.sin(yy * rng.uniform(8, 20) + rng.random() * 6)
        mask += np.clip(1 - np.abs(xx - cx - wob) / wd, 0, 1) * ((yy > top) & (yy < top + ln)) * (1 - (yy - top) / ln * 0.7) * rng.uniform(0.35, 0.8) * (0.4 + schmutz)
    for k in range(int(rng.integers(2, 6))):             # Fingerabdruecke
        cx = rng.uniform(0.15, 0.85); cy = rng.uniform(0.35, 0.65); r = rng.uniform(0.012, 0.025)
        e = ((xx - cx) / r) ** 2 + ((yy - cy) / (r * 1.4)) ** 2
        mask += np.clip(1 - e, 0, 1) * rng.uniform(0.2, 0.45) * (0.3 + schmutz) * (0.6 + 0.4 * np.sin(xx * 300))
    mask = np.clip(mask * (0.55 + 0.9 * schmutz), 0, 0.95)
    col = _noise(rng, n, 40)
    base = np.array([178, 208, 214], np.float32); dirt = np.array([88, 80, 64], np.float32)
    a = base[None, None] * (1 - mask[..., None]) + dirt[None, None] * mask[..., None] * (0.8 + 0.4 * col[..., None])
    nrm = np.zeros((n, n, 3), np.float32); nrm[..., 0] = 128; nrm[..., 1] = 128; nrm[..., 2] = 255
    orm = np.zeros((n, n, 3), np.float32); orm[..., 0] = 255; orm[..., 1] = 30 + mask * 200; orm[..., 2] = 0
    m = Mat("ls_fensterglas_s%d_%d" % (int(schmutz * 100), seed), "ls_fensterglas", custom=(_f(a), _f(nrm), _f(orm)), metal=1.0, rough=1.0, alpha=0.16 + 0.40 * min(1.0, schmutz), double=True)
    _gl[key] = m; return m


def mats(material, zust, seed=0):
    verw = zust != "heil"
    M = {}
    if material.startswith("alu"):
        base = (186, 190, 194) if material == "alu_silber" else (64, 68, 74)
        if verw: base = tuple(int(c * 0.82) for c in base)
        M["RAHMEN"] = C.flach(base, "ls_alu_%s%s" % (material[4:], "_v" if verw else ""), 0.38 if not verw else 0.58, 0.85)
    elif material == "holz":
        M["RAHMEN"] = holzlack(verw, False); M["RAHMEN_V"] = holzlack(verw, True)
    else:
        M["RAHMEN"] = pvcprofil(verw, False); M["RAHMEN_V"] = pvcprofil(verw, True)
    M["BESCHLAG"] = C.flach((188, 190, 194), "ls_griff_edelstahl", 0.32, 0.9) if material == "holz" else C.flach((212, 210, 204), "ls_griff_weiss", 0.45, 0.0)
    M["BESCHLAG_D"] = C.flach((92, 94, 98), "ls_beschlag_lager", 0.5, 0.6)
    M["DICHT"] = C.flach((30, 30, 32), "ls_fensterdichtung", 0.8)
    M["FUGE"] = M["DICHT"]
    M["SILL"] = C.flach((142, 140, 134) if verw else (156, 154, 148), "ls_fensterbank" + ("_v" if verw else ""), 0.75)
    M["BRETT"] = C.mat("Planks040", 0.5, "verwittert", tint=(176, 146, 112), name="ls_fenster_brett", strength=0.9)
    M["GLAS"] = glas({"heil": 0.12, "verschmutzt": 0.75, "gesprungen": 0.5, "zerbrochen": 0.6, "zugenagelt": 0.7, "ausgerissen": 0.7}[zust], seed=seed)
    M["RISS"] = C.flach((214, 226, 230), "ls_glasriss", 0.2)
    M["SCHERBE"] = C.flach((176, 206, 196), "ls_glasscherbe", 0.08); M["SCHERBE"].alpha = 0.42; M["SCHERBE"].double = True
    M["SKANTE"] = C.flach((96, 150, 128), "ls_glaskante", 0.12)
    import copy
    for k in list(M):
        c = copy.copy(M[k]); c.noatlas = True; M[k] = c      # Einbauteil: nicht in den Wandset-Atlas, nicht nach Seiten teilen
    return M


def gehrung(m, M, x0, x1, y0, y1, fw, z):
    """Gehrungsfugen: duenne dunkle Diagonale in den vier Ecken (Frontflaeche)."""
    for (cx, cy, sx, sy) in ((x0, y0, 1, 1), (x1, y0, -1, 1), (x0, y1, 1, -1), (x1, y1, -1, -1)):
        m.tube(M["FUGE"], (cx + sx * 0.003, cy + sy * 0.003, z), (cx + sx * (fw - 0.003), cy + sy * (fw - 0.003), z), 0.0011, segs=4, caps=False, col=False)


def rahmen(m, M, x0, x1, y0, y1, fw, rng, ausriss=False):
    z0, z1 = -0.07, 0.065
    R = M["RAHMEN"]; RV = M.get("RAHMEN_V", R)
    m.box(RV, x0, x0 + fw, y0, y1, z0, z1, ch=0.004) if not ausriss else _stile_kaputt(m, M, x0, x0 + fw, y0, y1, z0, z1, rng)
    m.box(RV, x1 - fw, x1, y0, y1, z0, z1, ch=0.004)
    if not ausriss: gehrung(m, M, x0, x1, y0, y1, fw, z1 + 0.0005)
    m.box(R, x0 + fw, x1 - fw, y0, y0 + fw, z0, z1, ch=0.004)
    if not ausriss: m.box(R, x0 + fw, x1 - fw, y1 - fw, y1, z0, z1, ch=0.004)
    else:       # Sturz teilweise herausgerissen: nur ein Reststueck rechts
        m.box(R, x1 - fw - 0.28, x1 - fw, y1 - fw, y1, z0, z1, ch=0.004)
        for k in range(4):
            xx = x1 - fw - 0.28 - 0.02 * k; ln = 0.05 + 0.06 * rng.random()
            m.tube(R, (xx, y1 - fw * 0.5, 0.0), (xx - ln * 0.7, y1 - fw * 0.5 + 0.03 * rng.random(), 0.02 * (rng.random() - 0.5)), 0.007, segs=5, r1=0.001, col=False)
    # Dichtungsnut + Anschlag innen
    m.box(M["DICHT"], x0 + fw, x1 - fw, y0 + fw, y0 + fw + 0.006, 0.0, 0.03, ch=0.0, col=False)


def _stile_kaputt(m, M, a, b, y0, y1, z0, z1, rng):
    """Linker Pfosten bis ca. 60 % vorhanden, oben abgesplittert."""
    top = y0 + (y1 - y0) * 0.6
    m.box(M.get("RAHMEN_V", M["RAHMEN"]), a, b, y0, top, z0, z1, ch=0.004)
    for k in range(6):
        xx = a + (b - a) * (k + 0.5) / 6; ln = 0.05 + 0.12 * rng.random()
        m.tube(M["RAHMEN"], (xx, top, rng.uniform(z0 + 0.02, z1 - 0.02)), (xx + 0.01 * (rng.random() - 0.5), top + ln, rng.uniform(z0 + 0.02, z1 - 0.02)), 0.007, segs=5, r1=0.0012, col=False)


def fluegel(m, M, x0, x1, y0, y1, spr, griff=None, z0=-0.03, z1=0.042, glas_ok=True, kol=True):
    """Fluegelrahmen + Glas + Sprossen. griff: 'r'/'l'/None Seite des Olive."""
    R = M["RAHMEN"]; RV = M.get("RAHMEN_V", R); sw = SW
    m.box(RV, x0, x0 + sw, y0, y1, z0, z1, ch=0.003, col=kol)
    m.box(RV, x1 - sw, x1, y0, y1, z0, z1, ch=0.003, col=kol)
    gehrung(m, M, x0, x1, y0, y1, sw, z1 + 0.0005)
    m.box(R, x0 + sw, x1 - sw, y0, y0 + sw, z0, z1, ch=0.003, col=kol)
    m.box(R, x0 + sw, x1 - sw, y1 - sw, y1, z0, z1, ch=0.003, col=kol)
    gx0, gx1, gy0, gy1 = x0 + sw - 0.006, x1 - sw + 0.006, y0 + sw - 0.006, y1 - sw + 0.006
    if glas_ok: m.box(M["GLAS"], gx0, gx1, gy0, gy1, 0.003, 0.009, ch=0.0, col=kol)
    m.box(M["DICHT"], x0 + sw - 0.006, x1 - sw + 0.006, y0 + sw - 0.006, y0 + sw + 0.004, 0.012, 0.02, ch=0.0, col=False)
    nx, ny = spr
    for i in range(1, nx): m.box(RV, gx0 + (gx1 - gx0) * i / nx - 0.009, gx0 + (gx1 - gx0) * i / nx + 0.009, gy0, gy1, -0.005, 0.021, ch=0.002, col=False)
    for j in range(1, ny): m.box(R, gx0, gx1, gy0 + (gy1 - gy0) * j / ny - 0.009, gy0 + (gy1 - gy0) * j / ny + 0.009, -0.005, 0.021, ch=0.002, col=False)
    if griff:      # schlanker Olivengriff auf der INNENSEITE (z0, Fluegel oeffnet nach innen): flache Rosette, Hebel nach unten
        gx = (x1 - sw * 0.5) if griff == "r" else (x0 + sw * 0.5); gy = (y0 + y1) / 2 + 0.02
        m.box(M["BESCHLAG"], gx - 0.009, gx + 0.009, gy - 0.05, gy + 0.05, z0 - 0.005, z0, ch=0.0025, col=False)
        m.tube(M["BESCHLAG"], (gx, gy, z0 - 0.005), (gx, gy, z0 - 0.016), 0.0045, segs=8, col=False)
        m.tube(M["BESCHLAG"], (gx, gy, z0 - 0.016), (gx, gy - 0.072, z0 - 0.016), 0.0042, segs=8, col=False)
        # Drehkipp-Beschlag: Ecklager unten und Scherenlager oben an der Bandseite (innen sichtbar, dunkel)
        bx = (x0 + sw * 0.5) if griff == "r" else (x1 - sw * 0.5)
        for by in (y0 + 0.03, y1 - 0.03):
            m.box(M["BESCHLAG_D"], bx - 0.008, bx + 0.008, by - 0.025, by + 0.025, z0 - 0.004, z0, ch=0.002, col=False)


def risse(m, M, x0, x1, y0, y1, rng, z=0.012):
    """Sprungbild: Einschlag am Rand oder in einer Ecke (je Seed anders), Radialrisse nur ins Glas, dazu Bogenrisse; ggf. zweiter kleiner Einschlag."""
    _t = m.tube
    def tube(mat, a, b, r, **kw):
        if (a[0]-b[0])**2 + (a[1]-b[1])**2 + (a[2]-b[2])**2 > 1e-6: _t(mat, a, b, r, **kw)
    cl = lambda q: np.array([min(max(q[0], x0), x1), min(max(q[1], y0), y1)])
    def stern(cx, cy, n, lmin, lmax, ang0, spread):
        for k in range(n):
            a = ang0 + spread * (k + rng.uniform(-0.3, 0.3)) / max(1, n - 1) - spread / 2; L = rng.uniform(lmin, lmax)
            prev = np.array([cx, cy]); segs = 5
            for s_ in range(segs):
                a2 = a + rng.normal(0, 0.16); q = cl(prev + (L / segs) * np.array([math.cos(a2), math.sin(a2)]))
                tube(M["RISS"], (prev[0], prev[1], z), (q[0], q[1], z), 0.0016 * (1.25 - 0.2 * s_), segs=4, caps=False, col=False); prev = q
                if rng.random() < 0.3:
                    b = a2 + rng.choice([-1, 1]) * rng.uniform(0.5, 1.0); q2 = cl(prev + (L / segs) * 0.6 * np.array([math.cos(b), math.sin(b)]))
                    tube(M["RISS"], (prev[0], prev[1], z), (q2[0], q2[1], z), 0.0011, segs=4, caps=False, col=False)
    w, h = x1 - x0, y1 - y0
    mode = int(rng.integers(0, 3))
    if mode == 0:     # Ecke
        cxs = int(rng.integers(0, 2)); cys = int(rng.integers(0, 2)); cx = x0 if cxs == 0 else x1; cy = y0 if cys == 0 else y1
        base = math.atan2((0.5 * h) * (1 if cys == 0 else -1), (0.5 * w) * (1 if cxs == 0 else -1)); stern(cx, cy, int(rng.integers(6, 9)), 0.25 * min(w, h), 0.9 * min(w, h), base, math.pi * 0.55)
        cc = (cx, cy)
    else:             # Rand
        side = int(rng.integers(0, 4))
        if side in (0, 1): cy = y0 if side == 0 else y1; cx = rng.uniform(x0 + 0.2 * w, x1 - 0.2 * w); base = math.pi / 2 if side == 0 else -math.pi / 2
        else: cx = x0 if side == 2 else x1; cy = rng.uniform(y0 + 0.2 * h, y1 - 0.2 * h); base = 0.0 if side == 2 else math.pi
        stern(cx, cy, int(rng.integers(6, 10)), 0.2 * min(w, h), 0.8 * min(w, h), base, math.pi * 0.75); cc = (cx, cy)
    for r in (rng.uniform(0.05, 0.09), rng.uniform(0.12, 0.2)):          # Bogenrisse um den Einschlag
        a0 = rng.uniform(0, 6.28); n = 10
        for k in range(n):
            a = a0 + 0.35 * k; b = a + 0.35
            p = cl((cc[0] + r * math.cos(a), cc[1] + r * math.sin(a))); q = cl((cc[0] + r * math.cos(b), cc[1] + r * math.sin(b)))
            if rng.random() < 0.7: tube(M["RISS"], (p[0], p[1], z), (q[0], q[1], z), 0.001, segs=4, caps=False, col=False)
    if rng.random() < 0.4:        # zweiter kleiner Einschlag
        stern(rng.uniform(x0 + 0.2 * w, x1 - 0.2 * w), rng.uniform(y0 + 0.2 * h, y1 - 0.2 * h), 5, 0.04, 0.14, rng.uniform(0, 6.28), 6.28)


def scherben(m, M, x0, x1, y0, y1, rng, dichte=1.0, sill_y=None, sill_z=(0.25, 0.5)):
    """Wenige grosse, unregelmaessige Glasreste in 2-3 Ecken (gezackte Innenkante), kleine Splitter am Rand; Scherben liegen auf der Bank."""
    G = M["GLAS"]; z = 0.006
    w, h = x1 - x0, y1 - y0
    SC = M["SCHERBE"]; SK = M["SKANTE"]
    def fan(pts, zz, dick=0.0045):
        """Scherbe als dünne Platte: Vorder-/Rückfläche (leicht grünlich, durchscheinend) + Kantenstreifen mit grünlicher Bruchkante."""
        c = np.mean(pts, axis=0)
        for k in range(len(pts)):
            a = pts[k]; b = pts[(k + 1) % len(pts)]
            m.tri(SC, (a[0], a[1], zz), (b[0], b[1], zz), (c[0], c[1], zz), hint=(0, 0, 1)); m.tri(SC, (a[0], a[1], zz + dick), (c[0], c[1], zz + dick), (b[0], b[1], zz + dick), hint=(0, 0, -1))
            m.tri(SK, (a[0], a[1], zz), (b[0], b[1], zz), (b[0], b[1], zz + dick)); m.tri(SK, (a[0], a[1], zz), (b[0], b[1], zz + dick), (a[0], a[1], zz + dick))
    ecken = [(x0, y0, 1, 1), (x1, y0, -1, 1), (x0, y1, 1, -1), (x1, y1, -1, -1)]
    for k in rng.permutation(4)[:int(rng.integers(2, 4))]:
        cx, cy, sx, sy = ecken[k]; a = rng.uniform(0.12, 0.34) * min(w, h * 1.2) * dichte; b = rng.uniform(0.12, 0.34) * min(w, h * 1.2) * dichte
        pts = [np.array([cx, cy]), np.array([cx + sx * a, cy])]
        nz = int(rng.integers(3, 6))
        for q in range(1, nz):        # gezackte Innenkante von (a,0) nach (0,b)
            t = q / nz; px = a * (1 - t); py = b * t; j = rng.uniform(0.08, 0.35) * min(a, b)
            pts.append(np.array([cx + sx * (px + j * rng.uniform(-1, 1)), cy + sy * (py + j * rng.uniform(-1, 1))]))
        pts.append(np.array([cx, cy + sy * b]))
        pts = [np.array([min(max(p[0], x0), x1), min(max(p[1], y0), y1)]) for p in pts]
        fan(pts, z)
    for _ in range(int(3 * dichte)):  # einzelne Splitter am Rand
        side = int(rng.integers(0, 4)); t = rng.uniform(0.15, 0.85); L = rng.uniform(0.03, 0.09)
        if side == 0: p = (x0 + t * w, y0, 0, 1)
        elif side == 1: p = (x0 + t * w, y1, 0, -1)
        elif side == 2: p = (x0, y0 + t * h, 1, 0)
        else: p = (x1, y0 + t * h, -1, 0)
        q = [np.array([p[0], p[1]]), np.array([p[0] + p[3] * 0 + (p[2] == 0) * L * 0.8, p[1] + (p[3] == 0) * L * 0.8]), np.array([p[0] + p[2] * L * rng.uniform(0.6, 1.4), p[1] + p[3] * L * rng.uniform(0.6, 1.4)])]
        fan(q, z)
    sy_ = sill_y if sill_y is not None else y0
    for _ in range(int(7 * dichte)):  # Scherben auf der Fensterbank (aussen/innen)
        cx = rng.uniform(x0 + 0.03, x1 - 0.03); cz = rng.uniform(*sill_z) * rng.choice([1, 1, -0.6]); a = rng.random() * 6.28; s_ = rng.uniform(0.012, 0.05)
        pts = [(cx + s_ * math.cos(a + q * 2.2) * rng.uniform(0.6, 1.3), sy_ + 0.002, cz + s_ * math.sin(a + q * 2.2) * rng.uniform(0.6, 1.3)) for q in range(3)]
        up = (0, 0.004, 0)
        top = [tuple(np.add(q, up)) for q in pts]
        m.tri(SC, pts[0], pts[2], pts[1], hint=(0, -1, 0)); m.tri(SC, top[0], top[1], top[2], hint=(0, 1, 0))
        for k in range(3):
            a_, b_ = pts[k], pts[(k + 1) % 3]; at, bt = top[k], top[(k + 1) % 3]
            m.tri(SK, a_, b_, bt); m.tri(SK, a_, bt, at)


def bretter(m, M, x0, x1, y0, y1, rng, n=3):
    """n Bretter quer (leicht verdreht, Naegel), eines schraeg."""
    B = M["BRETT"]
    for k in range(n):
        yc = y0 + (y1 - y0) * (k + 0.5) / n + rng.normal(0, 0.02)
        ang = rng.normal(0, 0.035) + (0.28 if k == 1 and rng.random() < 0.5 else 0.0)
        L = (x1 - x0) + 0.18; h = 0.14
        mk = m.mark(); m.box(B, -L / 2, L / 2, -h / 2, h / 2, -0.012, 0.012, ch=0.004, col=True)
        m.xform(mk, rot_z(ang), ((x0 + x1) / 2 + rng.normal(0, 0.02), yc, 0.095))
        for side in (-1, 1):
            nx_ = side * (L / 2 - 0.05)
            mk = m.mark(); m.box(M["BESCHLAG"], nx_ - 0.007, nx_ + 0.007, -0.007, 0.007, 0.012, 0.022, ch=0.001, col=False)
            m.xform(mk, rot_z(ang), ((x0 + x1) / 2, yc, 0.095))


def bauen(material, stil, w, zust, geo=None, zoff=0.0, tag=None, fw=None, sill_z=None):
    """-> (name, mesh, parts, part_t, anims, empties, extras)"""
    name = "ls_block_fenster_%s_%s_%dx1%s" % (material, stil, w, "" if zust == "heil" else "_" + zust)
    import zlib
    rng = np.random.default_rng(zlib.crc32(name.encode()) & 0xFFFFFFF)
    M = mats(material, zust, seed=zlib.crc32((tag or name).encode()) % 997); m = Mesh()
    x0, x1 = -w / 2, w / 2
    y0, y1 = YS, H
    if geo: x0, x1, y0, y1 = geo
    kaputt = zust in ("zerbrochen", "zugenagelt", "ausgerissen")
    # Bank
    if not geo: m.box(M["SILL"], x0 - 0.02, x1 + 0.02, 0.0, YS, -0.07, 0.14, ch=0.004)
    rahmen(m, M, x0, x1, y0, y1, fw or FW, rng, ausriss=(zust == "ausgerissen"))
    FWx = fw or FW
    ix0, ix1, iy0, iy1 = x0 + FWx + 0.004, x1 - FWx - 0.004, y0 + FWx + 0.004, y1 - FWx - 0.004
    blatts = {}; part_t = {}; anims = []
    animiert = zust in ("heil", "verschmutzt")

    def sash_bauen(nm, a0, a1, b0, b1, spr, griff, hinge, sash_z=(-0.03, 0.042), offen=0.0, glas_ok=True):
        tgt = Mesh() if animiert else m
        mk = tgt.mark()
        fluegel(tgt, M, a0, a1, b0, b1, spr, griff, z0=sash_z[0], z1=sash_z[1], glas_ok=glas_ok, kol=(zust != "zerbrochen"))
        if animiert:
            hx = a0 if hinge == "l" else a1
            tgt.xform(alles(tgt), None, (-hx, 0, 0)); blatts[nm] = tgt; part_t[nm] = (hx, 0, 0)
        elif offen:
            hx = a0 if hinge == "l" else a1
            tgt.xform(mk, None, (-hx, 0, 0)); tgt.xform(mk, rot_y(offen if hinge == "l" else -offen) @ rot_z(0.06), (hx, 0, 0.0))
        return

    def anim_dreh(nm, hinge, ang=1.25):
        s = math.sin(ang / 2); c = math.cos(ang / 2); sg = 1 if hinge == "l" else -1
        anims.append(dict(name="open" if nm == "blatt" else "open_" + nm[6:], node=nm, path="rotation", times=[0, 1.0], values=[[0, 0, 0, 1], [0, sg * s, 0, c]]))
        anims.append(dict(name="close" if nm == "blatt" else "close_" + nm[6:], node=nm, path="rotation", times=[0, 1.0], values=[[0, sg * s, 0, c], [0, 0, 0, 1]]))

    ausoff = 0.9 if zust == "ausgerissen" else 0.0
    glas_ok = not kaputt
    if stil == "fest":
        sash_bauen("blatt_fest", ix0, ix1, iy0, iy1, (1, 1) if w == 2 else (1, 1), None, "l", glas_ok=glas_ok)
        # feststehend: nicht animiert -> in den Hauptkoerper
        if "blatt_fest" in blatts:
            fest = blatts.pop("blatt_fest"); part_t.pop("blatt_fest")
            from_ = fest; hx = ix0
            fest.xform(alles(fest), None, (hx, 0, 0))
            for mat_, d in fest.prims.items():
                dd = m._p(mat_); i0 = len(dd["P"]); dd["P"].extend(d["P"]); dd["N"].extend(d["N"]); dd["T"].extend(d["T"]); dd["I"].extend([i0 + k for k in d["I"]])
            m.cols.extend(fest.cols)
    elif stil == "glas":        # Schaufenster-Feld: nur Scheibe im Blendrahmen (Alu), starr
        if glas_ok: m.box(M["GLAS"], ix0, ix1, iy0, iy1, 0.003, 0.009, ch=0.0, col=True)
    elif stil in ("einfluegel", "sprossen"):
        sash_bauen("blatt", ix0, ix1, iy0, iy1, (2, 2) if stil == "sprossen" else (1, 1), "r", "l", offen=ausoff, glas_ok=glas_ok)
        if animiert: anim_dreh("blatt", "l")
    elif stil == "oberlicht":
        ym = iy0 + (iy1 - iy0) * 0.70
        m.box(M["RAHMEN"], ix0, ix1, ym - 0.03, ym + 0.03, -0.05, 0.05, ch=0.003)
        if glas_ok: m.box(M["GLAS"], ix0 + 0.004, ix1 - 0.004, ym + 0.03, iy1 - 0.004, 0.0, 0.006, ch=0.0, col=True)
        sash_bauen("blatt", ix0, ix1, iy0, ym - 0.03, (1, 1), "r", "l", offen=ausoff, glas_ok=glas_ok)
        if animiert: anim_dreh("blatt", "l")
    elif stil in ("zweifluegel", "zweifluegel_sprossen"):
        xm = 0.0; sp = (2, 2) if stil.endswith("sprossen") else (1, 1)
        m.box(M["RAHMEN"], xm - 0.03, xm + 0.03, iy0, iy1, -0.05, 0.05, ch=0.003)          # Setzholz/Pfosten
        sash_bauen("blatt", ix0, xm - 0.03, iy0, iy1, sp, "r", "l", offen=ausoff, glas_ok=glas_ok)
        sash_bauen("blatt_r", xm + 0.03, ix1, iy0, iy1, sp, "l", "r", offen=-ausoff * 0.4 if ausoff else 0.0, glas_ok=glas_ok)
        if animiert: anim_dreh("blatt", "l"); anim_dreh("blatt_r", "r")
    elif stil == "schiebe":
        xm = 0.0
        sash_bauen("blatt_fest", ix0, xm + 0.04, iy0, iy1, (1, 1), None, "l", sash_z=(0.043, 0.100), glas_ok=glas_ok)
        if "blatt_fest" in blatts:
            fest = blatts.pop("blatt_fest"); part_t.pop("blatt_fest"); fest.xform(alles(fest), None, (ix0, 0, 0))
            for mat_, d in fest.prims.items():
                dd = m._p(mat_); i0 = len(dd["P"]); dd["P"].extend(d["P"]); dd["N"].extend(d["N"]); dd["T"].extend(d["T"]); dd["I"].extend([i0 + k for k in d["I"]])
            m.cols.extend(fest.cols)
        # Schiebefluegel (innen hinter dem festen, Griff innen erreichbar): gleitet nach links
        tgt = Mesh() if animiert else m
        sx0, sx1 = xm - 0.04, ix1
        fluegel(tgt, M, sx0, sx1, iy0, iy1, (1, 1), "l", z0=-0.03, z1=0.04, glas_ok=glas_ok, kol=(zust != "zerbrochen"))
        if animiert:
            tgt.xform(alles(tgt), None, (0, 0, 0)); blatts["blatt"] = tgt; part_t["blatt"] = (0, 0, 0)
            anims.append(dict(name="open", node="blatt", path="translation", times=[0, 1.2], values=[[0, 0, 0], [-0.88, 0, 0]]))
            anims.append(dict(name="close", node="blatt", path="translation", times=[0, 1.2], values=[[-0.88, 0, 0], [0, 0, 0]]))
        elif ausoff:
            pass
    # Zustandsdetails
    if zust == "gesprungen": risse(m, M, ix0 + 0.02, ix1 - 0.02, iy0 + 0.02, iy1 - 0.02, rng)
    if kaputt: scherben(m, M, ix0, ix1, iy0, iy1, rng, dichte=1.0 if zust != "zugenagelt" else 0.6, sill_y=(y0 if geo else YS), sill_z=(sill_z or ((0.12, 0.36) if geo else (0.02, 0.12))))
    if zust == "zugenagelt": bretter(m, M, x0, x1, y0, y1, rng)
    if zoff:
        m.xform(alles(m), None, (0, 0, zoff)); part_t = {k: (v[0], v[1], v[2] + zoff) for k, v in part_t.items()}
    extras = dict(art="fenster", material=material, bauart=stil, zustand=zust, breite_m=w, hoehe_m=H, oeffnungen=len(blatts), zerstoerbar=True,
                  atlas_materialien=len(m.prims) + len(set(k for b in blatts.values() for k in b.prims) - set(m.prims)))
    return name, m, blatts, part_t, anims, extras


def schreiben(material, stil, w, zust):
    name, m, blatts, part_t, anims, extras = bauen(material, stil, w, zust)
    os.environ["LS_COLNAME"] = "-col" if blatts else "-colonly"
    r = write_glb(os.path.join(OUT, name + ".glb"), name, m, parts=blatts or None, part_t=part_t or None, anims=anims or None, extras=extras)
    log.append(r); return r


ZUSTAENDE = ("heil", "verschmutzt", "gesprungen", "zerbrochen", "zugenagelt", "ausgerissen")
STILE = {1: ("einfluegel", "sprossen", "oberlicht", "fest"), 2: ("zweifluegel", "zweifluegel_sprossen", "schiebe", "fest")}

if __name__ == "__main__":
    nur = [a for a in sys.argv[2:]]
    os.makedirs(OUT, exist_ok=True)
    for w in (1, 2):
        for mat_ in ("holz", "pvc"):
            for st in STILE[w]:
                for z in ZUSTAENDE:
                    if nur and not any(n in "%s_%s_%dx1_%s" % (mat_, st, w, z) for n in nur): continue
                    r = schreiben(mat_, st, w, z)
                    print(r["name"], r["dreiecke"], "Dreiecke", round(r["bytes"] / 1e3), "KB", flush=True)
    print(len(log), "Fenster")
