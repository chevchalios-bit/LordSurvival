"""P54 MUSTER Wand-Lueftungsgitter 1x1 (Master v19 Kap. 04d/13d). Nicht im Spielindex, nicht ausgerollt.
Eigene Geometrie (Wetterschutzgitter: Rahmen mit Wulst und Schrauben, 12 schraege Lamellen mit Tropfnase, Vogelschutzdraht dahinter).
Keine fremde Vorlage, keine fremden Netzdaten. Texturen: ambientCG Metal009/Metal063/Metal064 und Poly Haven rusty_metal_02 (alle CC0, schon lokal), Rest selbst gerechnet.
Zelle 1x1x1, Ursprung unten Mitte, Front +Z. F = Vorderkante des Gitters; Lagen wie duenne Wandsets und Fenster:
ohne Suffix F=0,50, _vorn F=0,42, _mitte F=0,02, _hinten F=-0,40. Rahmentiefe 7 cm, dahinter Innenfutter (Innenputz) wie beim Fensterblock.
IDs: ls_block_lueftungsgitter_wand_<alu|verzinkt|lackiert>_1x1[_lage][_zustand]
Aufruf: python p54_gitter_muster.py <ausgabeordner>"""
import io, math, os, sys, zlib
import numpy as np
from PIL import Image, ImageDraw
import glbbau
from glbbau import Mesh, Mat, write_glb
import cc0mat as C
import phmat

VARIANTEN = ("alu", "verzinkt", "lackiert")
ZUST = ("heil", "verwittert", "beschaedigt", "zerstoert")
LAGEN = {"alt": 0.50, "vorn": 0.42, "mitte": 0.02, "hinten": -0.40}
TIEFE = 0.07
OX, OY0, OY1 = 0.44, 0.06, 0.94                 # lichte Oeffnung
NL = 12; PITCH = (OY1 - OY0) / NL
# Lamellenprofil (z relativ zu F, y relativ zur Lamellenmitte): hintere Aufkantung, Schraege, Tropfnase vorn. Hoehe 78 mm > Teilung 73 mm = kein Durchblick.
PROFIL = ((-0.060, 0.038), (-0.060, 0.029), (-0.012, -0.029), (-0.012, -0.040))
DICKE = 0.0025

# Atlas 1024 x 1024: Name -> (x0, y0, breite, hoehe) in Pixeln
REG = {"lam": (0, 0, 1024, 256), "lamr": (0, 264, 1024, 128), "rho": (0, 400, 1024, 112), "rhu": (0, 520, 1024, 112), "rhv": (0, 640, 1024, 112),
       "draht": (0, 760, 1024, 32), "blank": (0, 800, 1024, 32), "schraube": (0, 840, 128, 128), "zweig": (136, 840, 256, 64), "blatt": (400, 840, 128, 128),
       "loch": (536, 840, 64, 64)}


def rng_(*k):
    return np.random.default_rng(zlib.crc32("|".join(map(str, k)).encode()))


def rauschen(h, w, s, *k):
    r = rng_("n", h, w, s, *k)
    f = np.fft.rfft2(r.standard_normal((h, w)))
    sx, sy = s if isinstance(s, tuple) else (s, s)
    ky = np.fft.fftfreq(h)[:, None]; kx = np.fft.rfftfreq(w)[None, :]
    a = np.fft.irfft2(f * np.exp(-((kx * sx) ** 2 + (ky * sy) ** 2) * 8), s=(h, w))
    return np.clip(0.5 + (a - a.mean()) / (a.std() + 1e-9) * 0.18, 0, 1)


def stufe(x, a, b):
    t = np.clip((x - a) / (b - a), 0, 1); return t * t * (3 - 2 * t)


def mix(a, c, m):
    m = np.clip(m, 0, 1)[..., None]
    return a * (1 - m) + np.asarray(c, np.float32) * m


def _scan(mid, teil="Color"):
    return np.asarray(Image.open(C.ROOT + "%s/%s_1K-JPG_%s.jpg" % (mid, mid, teil)).convert("RGB"), np.float32)


_ROST = None
def rostscan():
    global _ROST
    if _ROST is None:
        _ROST = np.asarray(phmat.lade("rusty_metal_02")[0].resize((1024, 1024), Image.LANCZOS), np.float32) * 0.72
    return _ROST


def grund(var, zust, name, w, h, versatz):
    """Grundmetall einer Atlasflaeche (1 px = 1 mm in u): Farbe, Hoehe, Rauheit, Metall. Noch ohne Zustandsspuren ausser Lackschaeden."""
    alt = zust != "heil"
    ys = (np.arange(h) + versatz) % 1024
    if var == "alu":
        d = _scan("Metal009")[ys][:, :w].mean(2); d = (d - d.mean()) / 255.0
        a = np.ones((h, w, 3), np.float32) * np.array((142, 145, 147), np.float32) * (1 + 1.3 * d)[..., None]
        hoehe = d * 2.0; rough = np.full((h, w), 0.38); metal = np.full((h, w), 0.9)
    elif var == "verzinkt":
        # Zinkblume: eigene Voronoi-Zellen (~22 mm) mit je eigenem Ton, darunter das Korn aus Metal063
        r = rng_("zink", name)
        n = max(8, w * h // 420)
        pts = np.stack([r.uniform(0, w, n), r.uniform(0, h, n)], 1); ton = r.uniform(-0.16, 0.18, n)
        yy, xx = np.mgrid[0:h, 0:w]
        from scipy.spatial import cKDTree
        idx = cKDTree(pts).query(np.stack([xx + 7 * (rauschen(h, w, 6, "zx") - 0.5), yy + 7 * (rauschen(h, w, 6, "zy") - 0.5)], -1))[1]
        d = _scan("Metal063")[ys][:, :w].mean(2); d = (d - d.mean()) / 255.0
        a = np.ones((h, w, 3), np.float32) * np.array((118, 124, 129), np.float32) * (1 + ton[idx] * (0.45 if alt else 0.75) + 0.9 * d)[..., None]
        hoehe = d * 1.5; rough = 0.46 + ton[idx] * 0.5; metal = np.full((h, w), 0.85)
    else:
        # alter Lack in ausgeblichenem Graugruen; Abplatzer nach dem Rost/Lack-Scan Metal064, darunter Zink und Rost
        farbe = (112, 124, 108) if alt else (86, 108, 92)
        a = np.ones((h, w, 3), np.float32) * np.array(farbe, np.float32)
        a *= (1 + 0.20 * (rauschen(h, w, (90, 40), "lk", name) - 0.5) + 0.06 * (rauschen(h, w, 2, "lk2", name) - 0.5))[..., None]
        s = _scan("Metal064")[ys][:, :w]
        rm = stufe(s[..., 0] - s[..., 2], 45, 75)
        schwelle = stufe(rauschen(h, w, 45, "chip", name), 0.66 if not alt else 0.52, 0.72 if not alt else 0.58)
        chip = np.clip(rm * schwelle, 0, 1)
        rand = np.clip(np.roll(chip, -3, 0) - chip, 0, 1)                      # helle Lichtkante unter dem Lackrand
        unter = mix(np.ones((h, w, 3), np.float32) * np.array((112, 114, 112), np.float32), (112, 62, 34), stufe(rauschen(h, w, 9, "cr", name), 0.45, 0.62) * (1.0 if alt else 0.4))
        a = a * (1 - chip[..., None]) + unter * chip[..., None]
        a = mix(a, (168, 172, 150), rand * 0.5)
        hoehe = -chip * 2.4 + rauschen(h, w, 2, "orange", name) * 0.25
        rough = 0.55 + 0.2 * chip + (0.15 if alt else 0.0); metal = chip * 0.5
        rough = np.broadcast_to(rough, (h, w)).copy()
    return np.ascontiguousarray(a, np.float32), np.asarray(hoehe, np.float32), np.asarray(rough, np.float32), np.asarray(metal, np.float32)


def alterung(var, zust, name, a, hoehe, rough, metal):
    h, w = a.shape[:2]
    yy, xx = np.mgrid[0:h, 0:w].astype(np.float32); v = yy / max(h - 1, 1)
    st = {"heil": 0.3, "verwittert": 0.85, "beschaedigt": 0.9, "zerstoert": 1.0}[zust]
    alt = zust != "heil"
    # Staub: auf den Lamellen liegt er hinten oben (v klein), am Rahmen als Wolken
    staub = stufe(rauschen(h, w, (60, 26), "st", name), 0.42, 0.72)
    if name == "lam": staub = staub * (0.35 + 0.65 * (1 - stufe(v, 0.15, 0.75)))
    a = mix(a, (112, 100, 80), staub * (0.20 + 0.35 * st)); rough = rough + 0.3 * staub * st; metal = metal * (1 - 0.5 * staub * st)
    # Laeufer: senkrecht = in v bei Lamellen und liegenden Riegeln, in u bei stehenden Rahmenteilen
    lq = (5, 120) if name != "rhv" else (120, 5)
    lauf = stufe(rauschen(h, w, lq, "lauf", name), 0.64, 0.86) * stufe(rauschen(h, w, (50, 60), "lauf2", name), 0.35, 0.65)
    a = mix(a, (62, 54, 42), lauf * (0.18 + 0.5 * st) * (0.45 if name in ("lam", "lamr") else 1.0))
    if name == "lam":                                                   # Schmutzsaum an der Tropfnase
        saum = stufe(v + 0.12 * (rauschen(h, w, 14, "sm", name) - 0.5), 0.84, 0.96)
        a = mix(a, (50, 44, 34), saum * (0.3 + 0.45 * st))
    if name in ("rhu", "rhv"):
        fuss = stufe(rauschen(h, w, 40, "fu", name), 0.35, 0.7) * (1.0 if name == "rhu" else stufe(1 - xx / w, 0.75, 0.98))
        a = mix(a, (58, 52, 38), fuss * (0.2 + 0.45 * st))
        if alt: a = mix(a, (66, 82, 40), fuss * stufe(rauschen(h, w, 6, "algen", name), 0.55, 0.7) * 0.8)
    if alt:
        if var == "alu":                                                # Weissoxid statt Rost
            ox = stufe(rauschen(h, w, 22, "ox", name) * 0.7 + rauschen(h, w, 4, "ox2", name) * 0.3, 0.60, 0.72)
            a = mix(a, (162, 162, 154), ox * 0.45); rough = rough + 0.4 * ox; metal = metal * (1 - 0.7 * ox); hoehe = hoehe + ox * rauschen(h, w, 3, "ox3") * 1.2
            a = a * 0.90
        rs = rostscan()[(np.arange(h) + zlib.crc32(name.encode()) % 700) % 1024][:, :w]
        grenze = {"alu": 0.74, "verzinkt": 0.62, "lackiert": 0.60}[var] - (0.05 if zust == "zerstoert" else 0.0)
        rm = stufe(rauschen(h, w, 30, "rost", name) * 0.65 + rauschen(h, w, 6, "rost2", name) * 0.35, grenze, grenze + 0.09)
        if var == "alu": rm = rm * 0.55                                 # Fremdrost von den Schrauben, keine Flaechenkorrosion
        a = a * (1 - rm[..., None]) + rs * rm[..., None]; rough = rough * (1 - rm) + 0.85 * rm; metal = metal * (1 - rm) + 0.15 * rm; hoehe = hoehe + rm * rauschen(h, w, 3, "rk") * 1.6
    # Kratzer
    im = Image.new("L", (w, h), 0); d = ImageDraw.Draw(im); r = rng_("kratz", name, zust, var)
    for _ in range(int((6 if not alt else 26 if zust == "verwittert" else 60) * w * h / (1024 * 256))):
        x, y, wi, L = r.uniform(0, w), r.uniform(0, h), r.uniform(-0.6, 0.6), r.uniform(12, 70)
        d.line((x, y, x + math.cos(wi) * L, y + math.sin(wi) * L), fill=int(r.uniform(90, 220)), width=1)
    k = np.asarray(im, np.float32) / 255.0
    a = mix(a, (190, 192, 190), k * 0.6); hoehe = hoehe - k * 0.8
    if name == "lam":                                                   # Vogelkot: wenige weisse Flecken mit kurzem Lauf
        for _ in range(2 if not alt else 4):
            x, y, s = r.uniform(80, w - 80), r.uniform(h * 0.15, h * 0.6), r.uniform(5, 10)
            fl = np.clip(1.6 - np.hypot((xx - x) / s, (yy - y) / (s * 1.4)) - rauschen(h, w, 4, "kot") * 0.9, 0, 1)
            lf = np.clip(1 - np.abs(xx - x - 3 * (rauschen(h, w, 12, "kl") - 0.5)) / (s * 0.3), 0, 1) * stufe(yy, y, y + 4) * (1 - stufe(yy, y + 30, y + 80))
            a = mix(a, (214, 210, 196), np.maximum(fl, lf * 0.6)); rough = np.maximum(rough, fl * 0.9); metal = metal * (1 - fl)
    return a, hoehe, rough, metal


_ATLAS = {}
def atlas(var, zust):
    key = (var, zust)
    if key in _ATLAS: return _ATLAS[key]
    A = np.full((1024, 1024, 3), 90, np.float32); Hh = np.zeros((1024, 1024), np.float32); R = np.full((1024, 1024), 0.6, np.float32); M = np.zeros((1024, 1024), np.float32)
    def put(n, a, hoehe, rough, metal):
        x, y, w, h = REG[n]
        for ziel, q in ((A, a), (Hh, hoehe), (R, rough), (M, metal)):
            ziel[y:y + h, x:x + w] = q
            ziel[max(y - 4, 0):y, x:x + w] = q[:1]; ziel[y + h:y + h + 4, x:x + w] = q[-1:]      # Polster gegen Mip-Bluten
    for i, n in enumerate(("lam", "lamr", "rho", "rhu", "rhv", "blank")):
        x, y, w, h = REG[n]
        a, hoehe, rough, metal = grund(var, zust, n, w, h, i * 173)
        if n == "blank":                                                # blankgerissenes Metall an Bruch- und Knickkanten
            a = np.ones_like(a) * np.array((150, 150, 146), np.float32) * (0.85 + 0.3 * rauschen(h, w, 3, "bl"))[..., None]
            rough = np.full((h, w), 0.35); metal = np.full((h, w), 0.9)
        else:
            a, hoehe, rough, metal = alterung(var, zust, n, a, hoehe, rough, metal)
        if n == "lamr":                                                 # Unterseite: dunkler, Spritzwasser und Spinnweb-Grau
            a = a * 0.62; rough = np.clip(rough + 0.15, 0, 1)
        put(n, a, hoehe, rough, metal)
    def voll(n, farbe, rauh, metall, korn=0.3, s=3):
        x, y, w, h = REG[n]
        a = np.ones((h, w, 3), np.float32) * np.array(farbe, np.float32) * (1 - korn / 2 + korn * rauschen(h, w, s, "v", n))[..., None]
        put(n, a, rauschen(h, w, s, "vh", n), np.full((h, w), rauh, np.float32), np.full((h, w), metall, np.float32))
    voll("draht", (66, 66, 62) if zust == "heil" else (78, 58, 44), 0.6, 0.7)
    voll("zweig", (118, 94, 60), 0.95, 0.0, 0.8, (12, 2))
    voll("blatt", (134, 92, 40), 0.9, 0.0, 0.7, 6)
    voll("loch", (12, 11, 10), 0.95, 0.0)
    # Schraubenkopf: Linsenkopf mit Kreuzschlitz
    x, y, w, h = REG["schraube"]
    yy, xx = np.mgrid[0:h, 0:w].astype(np.float32) - 64
    d = np.hypot(xx, yy)
    a = np.ones((h, w, 3), np.float32) * np.array((152, 150, 144), np.float32)
    kreuz = ((np.abs(xx * 0.94 + yy * 0.34) < 6) | (np.abs(-xx * 0.34 + yy * 0.94) < 6)) & (d < 34)
    hoehe = np.clip(1 - (d / 60.0) ** 2, 0, 1) * 9 - kreuz * 5.0
    rough = np.full((h, w), 0.42, np.float32); metal = np.full((h, w), 0.9, np.float32)
    a = mix(a, (38, 34, 28), kreuz * 0.9)
    rost = stufe(rauschen(h, w, 14, "sr", var, zust) + (d - 30) / 160, 0.56, 0.72) * {"heil": 0.25, "verwittert": 1.0, "beschaedigt": 1.0, "zerstoert": 1.0}[zust]
    a = mix(a, (112, 60, 30), rost); rough = rough + 0.4 * rost; metal = metal * (1 - 0.8 * rost)
    put("schraube", a, hoehe, rough, metal)
    gx = np.gradient(Hh, axis=1); gy = np.gradient(Hh, axis=0)
    nrm = np.stack([-gx * 0.7, gy * 0.7, np.ones_like(gx)], -1); nrm /= np.linalg.norm(nrm, axis=2, keepdims=True)
    def j(x_, q):
        b = io.BytesIO(); Image.fromarray(np.clip(x_, 0, 255).astype(np.uint8)).save(b, "JPEG", quality=q); return b.getvalue()
    orm = np.stack([np.ones_like(R), np.clip(R, 0.05, 1), np.clip(M, 0, 1)], -1) * 255
    m = Mat("ls_lgitter_%s_%s" % (var, zust), "eigen", custom=(j(A, 88), j(nrm * 127.5 + 127.5, 90), j(orm, 85)), metal=1.0, rough=1.0, uv=1.0)
    _ATLAS[key] = m; return m


# ------------------------------------------------------------------ Geometrie
def uvr(reg, u, v):
    """u, v in 0..1 innerhalb der Atlasflaeche (v = 0 oben), 1 px Rand."""
    x, y, w, h = REG[reg]
    return ((x + 1 + min(max(u, 0.0), 1.0) * (w - 2)) / 1024.0, (y + 1 + min(max(v, 0.0), 1.0) * (h - 2)) / 1024.0)


def fl(m, mat, pts, uvs, aussen):
    """Ebenes (oder fast ebenes) Vieleck mit eigener UV; Umlauf so, dass die Normale Richtung 'aussen' zeigt."""
    pts = [np.asarray(p, float) for p in pts]; uvs = list(uvs)
    n = np.zeros(3)
    for i in range(len(pts)): n += np.cross(pts[i], pts[(i + 1) % len(pts)])
    l = np.linalg.norm(n)
    if l < 1e-10: return
    n /= l
    if np.dot(n, aussen) < 0: pts = pts[::-1]; uvs = uvs[::-1]; n = -n
    m._add(mat, pts, [n] * len(pts), uvs)


def platte(m, mat, x0, x1, y0, y1, z0, z1, reg, achse, form=None, n=1, fase=0.0015, enden="blank"):
    """Gefaste Leiste laengs 'achse' (0 = x, 1 = y), in n Abschnitten verformbar (form: Punkt -> Punkt)."""
    form = form or (lambda p: p)
    a0, a1 = (x0, x1) if achse == 0 else (y0, y1)
    q0, q1 = (y0, y1) if achse == 0 else (x0, x1)
    b = min(fase, (q1 - q0) / 3, (z1 - z0) / 2)
    prof = [(q0, z0), (q0, z1 - b), (q0 + b, z1), (q1 - b, z1), (q1, z1 - b), (q1, z0)]      # (quer, z), geschlossen
    mitte = ((q0 + q1) / 2, (z0 + z1) / 2)
    P = lambda s, q, z: np.asarray(form(np.array((s, q, z) if achse == 0 else (q, s, z), float)), float)
    V = lambda q: (q1 - q) / max(q1 - q0, 1e-6)
    roh = lambda s, q, z: np.array((s, q, z) if achse == 0 else (q, s, z), float)
    if n > 1 and all(np.abs(P(s, q, z1) - roh(s, q, z1)).max() < 3e-4 for s in np.linspace(a0, a1, 41) for q in (q0, q1)): n = 1      # nur unterteilen, wo wirklich verformt wird
    ss = np.linspace(a0, a1, n + 1)
    for i in range(n):
        s, t = ss[i], ss[i + 1]
        for k in range(len(prof)):
            (qa, za), (qb, zb) = prof[k], prof[(k + 1) % len(prof)]
            rq, rz = (qa + qb) / 2 - mitte[0], (qa + qb) / 2 * 0 + (za + zb) / 2 - mitte[1]
            nq, nz = zb - za, -(qb - qa)
            if nq * rq + nz * rz < 0: nq, nz = -nq, -nz
            aus = np.array((0, nq, nz) if achse == 0 else (nq, 0, nz), float)
            va, vb = (V(qa), V(qb)) if abs(qb - qa) > 1e-6 else (V(qa) + (za - z0) * 9 * (1 if qa < mitte[0] else -1), V(qa) + (zb - z0) * 9 * (1 if qa < mitte[0] else -1))      # Seitenflaeche: v nach Tiefe, keine Streifen
            fl(m, mat, [P(s, qa, za), P(t, qa, za), P(t, qb, zb), P(s, qb, zb)], [uvr(reg, s + 0.5 if achse == 0 else s, va), uvr(reg, t + 0.5 if achse == 0 else t, va), uvr(reg, t + 0.5 if achse == 0 else t, vb), uvr(reg, s + 0.5 if achse == 0 else s, vb)], aus)
    for s, r in ((a0, -1.0), (a1, 1.0)):
        d = np.array((r, 0, 0) if achse == 0 else (0, r, 0), float)
        fl(m, mat, [P(s, q, z) for q, z in prof], [uvr(enden, 0.1 + 3 * (q - q0), 0.2 + 8 * (z - z0)) for q, z in prof], d)


def lamelle(m, mat, F, cy, xa, xb, biegung=None, n=1, ende_a=False, ende_b=False):
    """Lamelle von xa bis xb um die Hoehe cy. biegung: x -> (dy, dz). Oberseite 'lam', Unterseite 'lamr', Kanten Oberseite."""
    bg = biegung or (lambda x: (0.0, 0.0))
    pr = [np.array((z, y)) for z, y in PROFIL]
    norm = []
    for i in range(len(pr) - 1):
        t = pr[i + 1] - pr[i]; v = np.array((-t[1], t[0])); norm.append(v / np.linalg.norm(v))          # (z, y): zeigt nach vorn oben
    pn = [norm[0]] + [(norm[i - 1] + norm[i]) / np.linalg.norm(norm[i - 1] + norm[i]) for i in range(1, len(norm))] + [norm[-1]]
    innen = [p - v * DICKE for p, v in zip(pr, pn)]
    L = [0.0]
    for i in range(len(pr) - 1): L.append(L[-1] + float(np.linalg.norm(pr[i + 1] - pr[i])))
    def P(x, q):
        dy, dz = bg(x)
        return np.array((x, cy + q[1] + dy, F + q[0] + dz))
    xs = np.linspace(xa, xb, n + 1)
    for i in range(n):
        a, b = float(xs[i]), float(xs[i + 1])
        for k in range(len(pr) - 1):
            va, vb = L[k] / L[-1], L[k + 1] / L[-1]
            nz, ny = norm[k]
            fl(m, mat, [P(a, pr[k]), P(b, pr[k]), P(b, pr[k + 1]), P(a, pr[k + 1])], [uvr("lam", a + 0.5, va), uvr("lam", b + 0.5, va), uvr("lam", b + 0.5, vb), uvr("lam", a + 0.5, vb)], np.array((0, ny, nz)))
            fl(m, mat, [P(a, innen[k]), P(b, innen[k]), P(b, innen[k + 1]), P(a, innen[k + 1])], [uvr("lamr", a + 0.5, va), uvr("lamr", b + 0.5, va), uvr("lamr", b + 0.5, vb), uvr("lamr", a + 0.5, vb)], np.array((0, -ny, -nz)))
        for k, aus in ((0, (0, 1.0, 0)), (len(pr) - 1, (0, -1.0, 0))):
            vv = 0.02 if k == 0 else 0.98
            fl(m, mat, [P(a, pr[k]), P(b, pr[k]), P(b, innen[k]), P(a, innen[k])], [uvr("lam", a + 0.5, vv), uvr("lam", b + 0.5, vv), uvr("lam", b + 0.5, vv), uvr("lam", a + 0.5, vv)], np.array(aus))
    for x, r, an in ((xa, -1.0, ende_a), (xb, 1.0, ende_b)):
        if not an: continue
        for k in range(len(pr) - 1):
            fl(m, mat, [P(x, pr[k]), P(x, pr[k + 1]), P(x, innen[k + 1]), P(x, innen[k])], [uvr("blank", 0.1, 0.1), uvr("blank", 0.2, 0.1), uvr("blank", 0.2, 0.9), uvr("blank", 0.1, 0.9)], np.array((r, 0, 0.0)))


def scheibe(m, mat, cx, cy, z0, z1, r, reg, ecken=10, dreh=0.0):
    w = [dreh + 2 * math.pi * k / ecken for k in range(ecken)]
    vorn = [(cx + math.cos(t) * r, cy + math.sin(t) * r, z1) for t in w]
    fl(m, mat, vorn, [uvr(reg, 0.5 + 0.47 * math.cos(t - dreh), 0.5 - 0.47 * math.sin(t - dreh)) for t in w], np.array((0, 0, 1.0)))
    for k in range(ecken):
        a, b = w[k], w[(k + 1) % ecken]
        fl(m, mat, [(cx + math.cos(a) * r, cy + math.sin(a) * r, z0), (cx + math.cos(b) * r, cy + math.sin(b) * r, z0), (cx + math.cos(b) * r, cy + math.sin(b) * r, z1), (cx + math.cos(a) * r, cy + math.sin(a) * r, z1)],
           [uvr(reg, 0.1, 0.5), uvr(reg, 0.2, 0.5), uvr(reg, 0.2, 0.6), uvr(reg, 0.1, 0.6)], np.array((math.cos((a + b) / 2 if b > a else a), math.sin((a + b) / 2 if b > a else a), 0)))


def stab(m, mat, p0, p1, r, reg):
    """Dreikantstab (Zweig, Draht)."""
    p0, p1 = np.asarray(p0, float), np.asarray(p1, float)
    d = p1 - p0; L = np.linalg.norm(d); d /= L
    u = np.cross(d, (0, 0, 1.0) if abs(d[2]) < 0.9 else (0, 1.0, 0)); u /= np.linalg.norm(u); v = np.cross(d, u)
    ring = [u * math.cos(t) * r + v * math.sin(t) * r for t in (0.5, 0.5 + 2.094, 0.5 + 4.189)]
    for k in range(3):
        a, b = ring[k], ring[(k + 1) % 3]
        fl(m, mat, [p0 + a, p1 + a, p1 + b, p0 + b], [uvr(reg, 0, k / 3), uvr(reg, min(L * 4, 1), k / 3), uvr(reg, min(L * 4, 1), (k + 1) / 3), uvr(reg, 0, (k + 1) / 3)], a + b)


def rahmen(m, mat, F, zust):
    zerst = zust == "zerstoert"
    def form(p):
        x, y, z = p
        if zerst:                                                       # obere rechte Ecke nach innen geschlagen, Unterkante durchgebogen
            k = max(0.0, 1 - math.hypot(x - 0.5, y - 1.0) / 0.42)
            x -= 0.045 * k * k; y -= 0.075 * k * k; z -= 0.040 * k
            z -= 0.018 * math.exp(-((x + 0.15) / 0.14) ** 2) * max(0.0, 1 - y / 0.12)
        elif zust == "beschaedigt":                                     # Delle im unteren Riegel
            z -= 0.008 * math.exp(-(((x - 0.18) / 0.06) ** 2 + ((y - 0.03) / 0.04) ** 2))
        return np.array((x, y, z))
    n = 20 if zust in ("beschaedigt", "zerstoert") else 1
    z0, z1 = F - 0.014, F - 0.006
    platte(m, mat, -0.5, 0.5, OY1, 1.0, z0, z1, "rho", 0, form, n)
    platte(m, mat, -0.5, 0.5, 0.0, OY0, z0, z1, "rhu", 0, form, n)
    platte(m, mat, -0.5, -OX, OY0, OY1, z0, z1, "rhv", 1, form, n)
    platte(m, mat, OX, 0.5, OY0, OY1, z0, z1, "rhv", 1, form, n)
    # Wulst um die Oeffnung (steht 3 mm vor)
    platte(m, mat, -OX - 0.009, OX + 0.009, OY1, OY1 + 0.009, z1, F - 0.0025, "rho", 0, form, n, 0.003)
    platte(m, mat, -OX - 0.009, OX + 0.009, OY0 - 0.009, OY0, z1, F - 0.0025, "rhu", 0, form, n, 0.003)
    platte(m, mat, -OX - 0.009, -OX, OY0, OY1, z1, F - 0.0025, "rhv", 1, form, n, 0.003)
    platte(m, mat, OX, OX + 0.009, OY0, OY1, z1, F - 0.0025, "rhv", 1, form, n, 0.003)
    # Zarge nach hinten (7 cm), traegt die Lamellen
    zh = F - TIEFE
    platte(m, mat, -OX - 0.012, -OX, OY0, OY1, zh, z0, "rhv", 1, form, n)
    platte(m, mat, OX, OX + 0.012, OY0, OY1, zh, z0, "rhv", 1, form, n)
    platte(m, mat, -OX - 0.012, OX + 0.012, OY1, OY1 + 0.012, zh, z0, "rho", 0, form, n)
    platte(m, mat, -OX - 0.012, OX + 0.012, OY0 - 0.012, OY0, zh, z0, "rhu", 0, form, n)
    # Schrauben mit Scheibe: 4 Ecken und 4 Seitenmitten
    r = rng_("schrauben", zust)
    fehlt = {"beschaedigt": {5}, "zerstoert": {2, 5, 7}}.get(zust, set())
    punkte = [(-0.47, 0.03), (0.0, 0.03), (0.47, 0.03), (-0.47, 0.5), (0.47, 0.5), (-0.47, 0.97), (0.0, 0.97), (0.47, 0.97)]
    for i, (x, y) in enumerate(punkte):
        q = form(np.array((x, y, z1)))
        if i in fehlt:
            scheibe(m, mat, q[0], q[1], q[2] - 0.001, q[2] + 0.0004, 0.0065, "loch", 8)
            continue
        scheibe(m, mat, q[0], q[1], q[2] - 0.001, q[2] + 0.0015, 0.0145, "rhv" if i in (3, 4) else "rho", 10)
        scheibe(m, mat, q[0], q[1], q[2] + 0.0015, q[2] + 0.0055, 0.0095, "schraube", 10, float(r.uniform(0, 1.6)))


def lamellen(m, mat, F, zust):
    cy = [OY0 + (i + 0.5) * PITCH for i in range(NL)]
    xa, xb = -OX - 0.004, OX + 0.004
    for i in range(NL):
        if zust == "beschaedigt" and i == 6:
            # EINE Lamelle verbogen: rechtes Ende aus dem Sitz, haengt 5 cm durch und liegt vor der naechsten; Knick mit Delle links davon
            def bg(x):
                t = min(max((x - 0.0) / 0.40, 0.0), 1.0)
                delle = math.exp(-((x + 0.02) / 0.05) ** 2)
                return (-0.052 * t ** 1.3 - 0.010 * delle, 0.0062 * min(1.0, t * 3) - 0.016 * delle)
            lamelle(m, mat, F, cy[i], xa, 0.433, bg, 30, ende_b=True)
        elif zust == "zerstoert":
            r = rng_("lz", i)
            if i == 11:                                                 # oberste haengt noch, durchgedrueckt
                lamelle(m, mat, F, cy[i], xa, xb, lambda x: (-0.020 * math.exp(-((x - 0.12) / 0.18) ** 2), -0.014 * math.exp(-((x - 0.12) / 0.2) ** 2)), 16)
            elif i == 0:
                lamelle(m, mat, F, cy[i], xa, xb)
            elif i == 1:
                lamelle(m, mat, F, cy[i], xa, -0.02, lambda x: (-0.012 * max(0.0, (x + 0.3) / 0.28), -0.010 * max(0.0, (x + 0.3) / 0.28)), 8, ende_b=True)
            elif i in (7, 4):                                           # einseitig haengend
                L, fall = (0.62, 0.21) if i == 7 else (0.40, 0.17)
                lamelle(m, mat, F, cy[i], xa, xa + L, lambda x, L=L, fall=fall: (-fall * ((x - xa) / L) ** 1.15, -0.004 - 0.012 * ((x - xa) / L)), 14, ende_b=True)
            elif i in (3, 8, 9):                                        # abgerissene Stummel
                if i != 8: lamelle(m, mat, F, cy[i], xa, xa + float(r.uniform(0.05, 0.11)), ende_b=True)
                if i != 3: lamelle(m, mat, F, cy[i], xb - float(r.uniform(0.05, 0.10)), xb, ende_a=True)
        else:
            versatz = 0.0 if zust == "heil" else float(rng_("sitz", i).uniform(-0.0012, 0.0012))
            lamelle(m, mat, F, cy[i] + versatz, xa, xb)
    if zust == "zerstoert":
        # abgerissene Lamellen liegen in der Zelle: auf der Zargenunterkante und im Futter dahinter
        for k, (x, y, z, L, w) in enumerate(((0.10, OY0 + 0.034, F - 0.052, 0.55, 0.05), (-0.16, OY0 + 0.052, F - 0.040, 0.36, -0.12), (0.22, OY0 + 0.100, F - 0.046, 0.24, 0.45))):
            tmp = Mesh(); lamelle(tmp, mat, 0.036, 0.0, -L / 2, L / 2, lambda x, k=k: (0.008 * math.sin(11 * x + k), 0.0), 8, True, True)
            c, s = math.cos(w), math.sin(w)
            mk = tmp.mark(); tmp.xform(mk, np.array(((c, -s, 0), (s, c, 0), (0, 0, 1.0))), (x, y, z))
            d = tmp.prims[mat]
            tief = min(p[1] for p in d["P"])
            if tief < 0.062: d["P"] = [(p[0], p[1] + 0.062 - tief, p[2]) for p in d["P"]]
            _anhaengen(m, tmp)


def _anhaengen(ziel, quelle):
    for mt, d in quelle.prims.items():
        z = ziel._p(mt); o = len(z["P"])
        for k in ("P", "N", "T", "C", "S"): z[k].extend(d[k])
        z["I"].extend([i + o for i in d["I"]])


def gitter(m, mat, F, zust):
    """Vogelschutzgitter (Draht 2,4 mm, Masche 4 cm) hinter den Lamellen."""
    z = F - TIEFE + 0.004
    zerst = zust == "zerstoert"
    loch = lambda x, y: zerst and ((x + 0.02) / 0.30) ** 2 + ((y - 0.52) / 0.30) ** 2 < 1 + 0.25 * math.sin(9 * x + 13 * y)
    def draht(a, b):
        steps = 44
        pts = [(a[0] + (b[0] - a[0]) * i / steps, a[1] + (b[1] - a[1]) * i / steps) for i in range(steps + 1)]
        lauf = None
        for p in pts + [None]:
            if p is not None and not loch(*p):
                lauf = lauf or [p, p]; lauf[1] = p
            elif lauf:
                if math.dist(*lauf) > 0.01:
                    stab(m, mat, (*lauf[0], z), (*lauf[1], z), 0.0014, "draht")
                    if zerst and p is not None:                         # aufgebogenes Drahtende
                        r = rng_("de", round(p[0], 3), round(p[1], 3))
                        stab(m, mat, (*lauf[1], z), (lauf[1][0] + r.uniform(-0.03, 0.03), lauf[1][1] + r.uniform(-0.035, 0.02), z - r.uniform(0.005, 0.025)), 0.0012, "draht")
                lauf = None
    for k in range(1, 22): draht((-OX + k * 0.04, OY0), (-OX + k * 0.04, OY1))
    for k in range(1, 22): draht((-OX, OY0 + k * 0.04), (OX, OY0 + k * 0.04))


def bewuchs(m, mat, F, zust):
    """Charakter ab verwittert: Vogelnest-Reste (Halme) und Laub, zwischen den unteren Lamellen haengend. Nichts steht vor F."""
    if zust == "heil": return
    r = rng_("nest")
    cy = [OY0 + (i + 0.5) * PITCH for i in range(NL)]
    lage = 0 if zust != "zerstoert" else 1
    for _ in range(34):
        x = -0.34 + float(r.normal(0, 0.035)); y = cy[1] + PITCH * 0.42 + float(r.normal(0, 0.008)) - lage * 0.04
        L = float(r.uniform(0.04, 0.12)); w = float(r.normal(-0.1, 0.55))
        a = (x, y, F - float(r.uniform(0.016, 0.045)))
        b = (x + math.cos(w) * L * (1 if r.random() < 0.5 else -1), y + math.sin(w) * L * 0.5, F - float(r.uniform(0.004, 0.014)))
        stab(m, mat, a, b, float(r.uniform(0.0009, 0.0018)), "zweig")
    for k in range(5):
        x = float(r.uniform(0.05, 0.38)) if k else -0.30; y = OY0 + 0.012 + float(r.uniform(0, 0.02)) + (PITCH * 2 if k == 3 else 0)
        z = F - 0.010 - float(r.uniform(0, 0.006)); w = float(r.uniform(0, 6.3)); g = float(r.uniform(0.018, 0.032))
        pts = [(x + math.cos(w) * g, y + math.sin(w) * g * 0.6, z + 0.004), (x + math.cos(w + 1.9) * g * 0.55, y + math.sin(w + 1.9) * g * 0.45, z),
               (x + math.cos(w + 3.14) * g, y + math.sin(w + 3.14) * g * 0.6, z - 0.003), (x + math.cos(w - 1.9) * g * 0.55, y + math.sin(w - 1.9) * g * 0.45, z)]
        uv = [uvr("blatt", 0.95, 0.5), uvr("blatt", 0.5, 0.1), uvr("blatt", 0.05, 0.5), uvr("blatt", 0.5, 0.9)]
        for seite in (1.0, -1.0): fl(m, mat, pts, uv, np.array((0, 0, seite)))


def innen_mat(verw):
    """Innenfutter wie beim Fensterblock (p25.innenputz): Laibungsseiten tragen den Innenputz."""
    import copy
    m = copy.copy(C.mat("Plaster001", 2.0, "heil", tint=(222, 216, 204) if verw else (236, 234, 228), name="ls_innenputz_fenster" + ("_alt" if verw else ""), strength=0.35))
    m.name = "ls_laibung_innen" + ("_alt" if verw else ""); m.uv2y = -6.0; m.noatlas = True; m.laibung = False
    return m


def futter(m, F, zust):
    z1 = F - TIEFE
    if z1 < -0.485: return
    P = innen_mat(zust != "heil"); d = 0.012
    m.box(P, -0.5, -0.5 + d, 0.0, 1.0, -0.5, z1, ch=0.0, col=False)
    m.box(P, 0.5 - d, 0.5, 0.0, 1.0, -0.5, z1, ch=0.0, col=False)
    m.box(P, -0.5 + d, 0.5 - d, 1.0 - d, 1.0, -0.5, z1, ch=0.0, col=False)
    m.box(P, -0.5 + d, 0.5 - d, 0.0, d, -0.5, z1, ch=0.0, col=False)


def bauen(var, zust, lage="alt"):
    F = LAGEN[lage]; m = Mesh(); mat = atlas(var, zust)
    rahmen(m, mat, F, zust)
    lamellen(m, mat, F, zust)
    gitter(m, mat, F, zust)
    bewuchs(m, mat, F, zust)
    futter(m, F, zust)
    zh = F - TIEFE
    if zust == "zerstoert":                                             # Oeffnung frei: nur der Rahmen kollidiert
        m.cols = [("box", c) for c in ((-0.5, -OX, 0.0, 1.0, zh, F), (OX, 0.5, 0.0, 0.9, zh, F), (-OX, OX, 0.0, OY0, zh, F), (-OX, 0.3, OY1, 1.0, zh, F))]
    else:
        m.cols = [("box", (-0.5, 0.5, 0.0, 1.0, zh, F))]
    name = "ls_block_lueftungsgitter_wand_%s_1x1%s%s" % (var, "" if lage == "alt" else "_" + lage, "" if zust == "heil" else "_" + zust)
    return name, m


def liefern(aus):
    os.makedirs(aus, exist_ok=True)
    glbbau.EXTERN_TEX["dir"] = os.path.join(aus, "tex"); glbbau.SEITEN[0] = False
    plan = [(v, z, "alt") for v in VARIANTEN for z in ZUST] + [(v, "heil", l) for v in VARIANTEN for l in ("vorn", "mitte", "hinten")]
    for var, zust, lage in plan:
        name, m = bauen(var, zust, lage)
        P = np.vstack([np.array(d["P"]) for d in m.prims.values()]); lo, hi = P.min(0), P.max(0)
        assert lo[0] >= -0.5005 and hi[0] <= 0.5005 and lo[1] >= -0.0005 and hi[1] <= 1.0005 and lo[2] >= -0.5005 and hi[2] <= 0.5005, (name, lo, hi)
        tri = sum(len(d["I"]) // 3 for d in m.prims.values())
        assert tri <= 8000, (name, tri)
        mm = [round(float(hi[i] - lo[i]), 3) for i in range(3)]
        write_glb(os.path.join(aus, name + ".glb"), name, m, extras=dict(art="lueftungsgitter", lage=lage, raster=[1, 1], masse_m=mm,
                  textur_quelle="eigen + ambientCG Metal009/Metal063/Metal064/Plaster001, Poly Haven rusty_metal_02 (CC0)"))
        print(name, mm, tri, "Materialien", len(m.prims), "z %.3f..%.3f" % (lo[2], hi[2]))
    glbbau.EXTERN_TEX["dir"] = None


if __name__ == "__main__":
    liefern(sys.argv[1])
