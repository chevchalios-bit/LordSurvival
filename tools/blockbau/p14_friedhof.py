"""P14: Friedhof (AAA-Nachbesserung, Lord 15.12.): Grabsteine mit Inschrift-Relief (Normalmap), gebrochene Kanten, Moos, Flechten, Setzrisse, Verwitterung.
Formen: Kreuz, Stele, Liegestein, Urnenwand, Kindergrab, Doppelgrab, Stele mit Urnenaufsatz. Texturvarianten: hell, dunkel, moosig, zerstoert (+ Bruchformen)."""
import sys, os, math, io
sys.argv = [sys.argv[0]]
import numpy as np
from PIL import Image, ImageDraw, ImageFont
from glbbau import Mat, Mesh, write_glb
import p2_ausstattung as p2
OUT = r"I:\LordSurvival\_neue_bloecke\welle30_friedhof\glb"; p2.OUT = OUT; fertig = p2.fertig
W = 512


def font(sz):
    for f in ("C:/Windows/Fonts/times.ttf", "C:/Windows/Fonts/georgia.ttf"):
        try: return ImageFont.truetype(f, sz)
        except Exception: pass
    return ImageFont.load_default()


def _blur(n, r):
    f = np.fft.fft2(n); fx = np.fft.fftfreq(n.shape[0])[:, None]; fy = np.fft.fftfreq(n.shape[1])[None, :]
    return np.real(np.fft.ifft2(f * np.exp(-(fx ** 2 + fy ** 2) * (r * r) * 40)))


def _nm(x): return (x - x.min()) / (np.ptp(x) + 1e-9)


BASIS = {"hell": ((205, 204, 198), 0.55, 0.0, 0.1), "dunkel": ((66, 66, 70), 0.5, 0.0, 0.15), "moosig": ((150, 138, 112), 0.7, 0.9, 0.55), "zerstoert": ((78, 74, 70), 0.8, 0.2, 0.3)}


def stein_tex(variante, seed, text=None, hoehe_rel=None):
    """Albedo, Normal, ORM (alles 512x512, JPEG). text: Liste (Zeile, Groesse) -> eingemeisselt (Normalmap + dunkler)."""
    rng = np.random.default_rng(seed); col, korn, moos, riss = BASIS[variante]
    yy, xx = np.mgrid[0:W, 0:W] / W
    wolke = _nm(_blur(rng.normal(size=(W, W)), 16)); fein = _nm(_blur(rng.normal(size=(W, W)), 1.6)); mittel = _nm(_blur(rng.normal(size=(W, W)), 5))
    a = np.array(col, float)[None, None, :] * (0.78 + 0.28 * fein[..., None] * korn + 0.2 * wolke[..., None])
    if variante == "hell":
        ader = np.abs(np.sin((xx * 3 + 1.4 * _blur(rng.normal(size=(W, W)), 30) * 40) * 6)); a *= (1 - 0.1 * (ader[..., None] > 0.97))
    # Tropfstreifen / Regenschmutz
    st = np.zeros((W, W))
    for x0 in rng.uniform(0, 1, 11):
        w = rng.uniform(0.004, 0.015); l = rng.uniform(0.3, 1.0); y0 = rng.uniform(0, 0.25)
        st += np.exp(-((xx - x0 - 0.008 * np.sin(yy * 18 + x0 * 7)) ** 2) / (w * w)) * np.clip((yy - y0) / 0.04, 0, 1) * np.clip((y0 + l - yy) / 0.3, 0, 1)
    a *= (1 - 0.3 * np.clip(st, 0, 1)[..., None] * (0.5 if variante == "dunkel" else 1))
    # Moos unten und in Mulden, Flechten als Kreise
    mgew = np.clip((mittel - 0.45) * 2.2 + (yy - 0.55) * 1.4, 0, 1) * moos * 0.8 * np.clip(0.4 + fein * 1.2, 0, 1)
    gruen = np.array([62, 78, 44.])[None, None, :] * (0.7 + 0.5 * fein[..., None])
    a = a * (1 - mgew[..., None]) + gruen * mgew[..., None]
    for _ in range(int(40 * (0.5 + moos))):
        px, py = rng.integers(0, W, 2); r = rng.integers(3, 9); yg, xg = np.ogrid[-r:r + 1, -r:r + 1]; mk = (xg ** 2 + yg ** 2) <= r * r
        sl = (slice(max(0, py - r), min(W, py + r + 1)), slice(max(0, px - r), min(W, px + r + 1)))
        c = np.array(rng.choice([[150, 150, 112], [128, 138, 100], [170, 166, 148]]), float)
        m2 = mk[:sl[0].stop - sl[0].start, :sl[1].stop - sl[1].start]
        a[sl][m2] = a[sl][m2] * 0.6 + c * 0.4
    # Setzrisse und Bruchrisse
    h = np.zeros((W, W))
    for _ in range(int(2 + 9 * riss)):
        x, y = rng.uniform(0, W), rng.uniform(0, W); ang = rng.uniform(0, 6.28)
        for _ in range(rng.integers(60, 220)):
            ang += rng.normal(0, 0.16); x += math.cos(ang) * 1.6; y += math.sin(ang) * 1.6
            if 0 <= int(x) < W and 0 <= int(y) < W: h[int(y), int(x)] = 1
    h = np.clip(_blur(h, 0.9) * 8, 0, 1); a *= (1 - 0.5 * h[..., None])
    hoehe = 0.5 * mittel + 0.5 * fein - 0.7 * h
    rau = np.clip(0.55 + 0.3 * fein + 0.3 * mgew, 0, 1)
    if text:
        im = Image.new("L", (W, W), 0); d = ImageDraw.Draw(im)
        y = int(W * (hoehe_rel if hoehe_rel is not None else 0.24))
        for zeile, sz in text:
            f = font(sz); tw = d.textlength(zeile, font=f); d.text(((W - tw) / 2, y), zeile, fill=255, font=f); y += int(sz * 1.35)
        t = _blur(np.asarray(im, float) / 255.0, 0.8)
        hoehe = hoehe - 1.1 * t; a *= (1 - 0.5 * np.clip(t * 1.5, 0, 1)[..., None]); a *= 1 - 0 * h[..., None]
    gy, gx = np.gradient(hoehe); s = 5.0
    nx, ny = -gx * s, gy * s; nl = np.sqrt(nx ** 2 + ny ** 2 + 1)
    nrm = np.stack([(nx / nl * 0.5 + 0.5), (ny / nl * 0.5 + 0.5), (1 / nl * 0.5 + 0.5)], -1) * 255
    orm = np.stack([np.full((W, W), 255.) * (1 - 0.35 * h), rau * 255, np.zeros((W, W))], -1)
    J = lambda arr: p2._jpg(Image.fromarray(np.clip(arr, 0, 255).astype(np.uint8)))
    return (J(a), J(nrm), J(orm))


_c = {}
def stein(variante, seed=1):
    k = (variante, seed)
    if k not in _c: _c[k] = Mat(f"ls_grab_{variante}", f"ls_grab_{variante}_{seed}", custom=stein_tex(variante, seed), metal=0.0, rough=0.8)
    return _c[k]


def tafel(variante, seed, text, hoehe_rel=None):
    m = Mat(f"ls_grab_inschrift_{variante}", f"ls_grab_inschrift_{variante}_{seed}", custom=stein_tex(variante, seed, text, hoehe_rel), metal=0.0, rough=0.8)
    m.fit = True; return m


def extrude_xy(m, mat, pts, z0, z1):
    """Konvexes Polygon in der XY-Ebene entlang Z extrudiert (Fasen ueber die kleinen Aussenpunkte)."""
    n = len(pts)
    for i in range(n):
        a = pts[i]; b = pts[(i + 1) % n]
        m.quad(mat, (a[0], a[1], z0), (b[0], b[1], z0), (b[0], b[1], z1), (a[0], a[1], z1), hint=(b[1] - a[1], -(b[0] - a[0]), 0))
    for k in range(1, n - 1):
        m.tri(mat, (pts[0][0], pts[0][1], z1), (pts[k][0], pts[k][1], z1), (pts[k + 1][0], pts[k + 1][1], z1), hint=(0, 0, 1))
        m.tri(mat, (pts[0][0], pts[0][1], z0), (pts[k][0], pts[k][1], z0), (pts[k + 1][0], pts[k + 1][1], z0), hint=(0, 0, -1))


def bogen(x0, x1, ybase, rise, n=9):
    """Obere Kontur: Segmentbogen von x0 nach x1."""
    pts = []; cx = (x0 + x1) / 2; hw = (x1 - x0) / 2
    for k in range(n + 1):
        t = k / n; x = x1 - 2 * hw * t; pts.append((x, ybase + rise * math.sin(math.pi * t) ** 0.8))
    return pts


def sockel(m, S, w, d, h=0.1):
    m.box(S, -w / 2, w / 2, 0.0, h, -d / 2, d / 2, ch=0.012)


def stele_koerper(m, S, T, x0, x1, y0, y1, z, rund=True, rise=0.2, bruch=False):
    """Stele mit Rundbogen; T = Inschrift-Material, wird als duenne Tafel auf die Vorderseite gesetzt."""
    top = bogen(x0, x1, y1 - rise, rise) if rund else [(x1, y1), (x0, y1)]
    if bruch: top = [(x1, y1 - 0.45), (x0 + 0.1, y1 - 0.15), (x0, y1 - 0.5)]
    pts = [(x0, y0), (x1, y0)] + top
    extrude_xy(m, S, pts, -z, z)
    m.cols.append(("box", (x0, x1, y0, y1 - (0.45 if bruch else 0), -z, z)))
    return pts


def grab(name, form, var, seed):
    m = Mesh(); S = stein(var, seed)
    namen = {"hell": ("MARTHA BECK", "1931 – 2019"), "dunkel": ("FAMILIE LORENZ", "IN LIEBE"), "moosig": ("WILHELM RAABE", "1894 – 1962"), "zerstoert": ("ERNA KRAUSE", "1922 – 1987")}[var]
    T = tafel(var, seed + 11, [("HIER RUHT", 40), (namen[0], 46), (namen[1], 38)], 0.18)
    if form == "kreuz":
        sockel(m, S, 1.0, 0.5)
        m.box(S, -0.3, 0.3, 0.1, 0.34, -0.14, 0.14, ch=0.02); m.box(S, -0.16, 0.16, 0.34, 0.5, -0.1, 0.1, ch=0.018)
        arm_l = 0.38 if var != "zerstoert" else 0.14
        m.box(S, -0.1, 0.1, 0.5, 1.55, -0.055, 0.055, ch=0.012)
        m.box(S, -0.36 if var != "zerstoert" else -0.1, 0.36 if var != "zerstoert" else 0.1, 1.0, 1.2, -0.055, 0.055, ch=0.012, col=False)
        if var == "zerstoert": m.box(S, 0.1, 0.34, 0.97, 1.17, -0.055, 0.0, ch=0.012, col=False)
        m.box(T, -0.085, 0.085, 0.55, 0.95, 0.055, 0.06, ch=0.0, col=False)
        m.box(S, -0.12, 0.12, 1.5, 1.58, -0.06, 0.06, ch=0.015, col=False)
    elif form in ("stele", "stele_urne"):
        sockel(m, S, 0.9, 0.5)
        m.box(S, -0.34, 0.34, 0.1, 0.3, -0.17, 0.17, ch=0.02)
        top = 1.3 if form == "stele" else 1.1
        stele_koerper(m, S, T, -0.27, 0.27, 0.3, top, 0.075, rise=0.2, bruch=(var == "zerstoert"))
        m.box(T, -0.22, 0.22, 0.45, 0.95, 0.075, 0.08, ch=0.0, col=False)
        if form == "stele_urne":
            m.box(S, -0.13, 0.13, 1.1, 1.16, -0.1, 0.1, ch=0.012, col=False)
            for (r0, r1, y0, y1) in ((0.07, 0.1, 1.16, 1.2), (0.1, 0.15, 1.2, 1.3), (0.15, 0.13, 1.3, 1.42), (0.13, 0.07, 1.42, 1.5), (0.07, 0.09, 1.5, 1.53)):
                m.tube(S, (0, y0, 0), (0, y1, 0), r0, segs=16, r1=r1, col=False)
            m.tube(S, (0, 1.53, 0), (0, 1.6, 0), 0.09, segs=16, r1=0.03, col=False)
        if var == "zerstoert": m.box(S, -0.34, 0.34, 0.1, 0.3, -0.17, 0.17, ch=0.02, col=False)
    elif form == "liegestein":
        sockel(m, S, 1.0, 0.6)
        m.box(S, -0.45, 0.45, 0.1, 0.24, -0.26, 0.26, ch=0.025)
        m.box(S, -0.4, 0.4, 0.24, 0.3, -0.22, 0.22, ch=0.01, col=False)
        m.box(S, -0.38, 0.38, 0.3, 0.42, 0.2, 0.26, ch=0.018, col=False)
        m.box(T, -0.3, 0.3, 0.3, 0.305, -0.2, 0.18, ch=0.0, col=False)
    elif form == "kindergrab":
        sockel(m, S, 0.8, 0.6, 0.08)
        m.box(S, -0.34, 0.34, 0.08, 0.14, -0.26, 0.26, ch=0.01)
        pts = bogen(-0.18, 0.18, 0.5, 0.16, n=8); extrude_xy(m, S, [(-0.18, 0.14), (0.18, 0.14)] + pts, -0.05, 0.05); m.cols.append(("box", (-0.18, 0.18, 0.14, 0.62, -0.05, 0.05)))
        m.box(T, -0.14, 0.14, 0.2, 0.48, 0.05, 0.055, ch=0.0, col=False)
        m.tube(S, (0, 0.14, 0.2), (0, 0.17, 0.2), 0.05, segs=10, r1=0.03, col=False)      # Plinthe fuer Figur
        m.box(S, -0.05, 0.05, 0.17, 0.26, 0.17, 0.23, ch=0.012, col=False)                # Lamm (Block)
    elif form == "doppelgrab":
        sockel(m, S, 1.9, 0.6)
        m.box(S, -0.9, 0.9, 0.1, 0.26, -0.28, 0.28, ch=0.02)
        for sx in (-0.45, 0.45):
            stele_koerper(m, S, T, sx - 0.3, sx + 0.3, 0.26, 1.05, 0.065, rise=0.14, bruch=False)
            m.box(T, sx - 0.24, sx + 0.24, 0.42, 0.9, 0.065, 0.07, ch=0.0, col=False)
        m.box(S, -0.1, 0.1, 0.26, 0.9, -0.05, 0.05, ch=0.01, col=False)
    elif form == "urnenwand":
        m.box(S, -1.0, 1.0, 0.0, 0.12, -0.22, 0.22, ch=0.012)
        m.box(S, -1.0, 1.0, 0.12, 2.0, -0.15, 0.15, ch=0.012)
        m.box(S, -1.04, 1.04, 2.0, 2.08, -0.19, 0.19, ch=0.012, col=False)
        for i in range(4):
            for j in range(5):
                x = -0.78 + i * 0.52; y = 0.3 + j * 0.33
                Tn = tafel(var, seed + 20 + i * 5 + j, [(("%d – %d" % (1920 + i * 7 + j, 1970 + i * 5 + j * 3)), 26), ("RUHE IN FRIEDEN", 22)], 0.30) if var != "zerstoert" or (i + j) % 3 else None
                m.box(Tn if Tn else S, x - 0.2, x + 0.2, y, y + 0.26, 0.15, 0.175, ch=0.006, col=False)
        if var == "zerstoert":
            for k, (x, y) in enumerate(((0.1, 0.7), (-0.5, 1.4))): m.box(S, x, x + 0.26, y, y + 0.2, 0.17, 0.2, ch=0.01, col=False)
    fertig(name, m)


FORMEN = ["kreuz", "stele", "liegestein", "kindergrab", "doppelgrab", "stele_urne", "urnenwand"]
for f in FORMEN:
    for k, var in enumerate(("hell", "dunkel", "moosig", "zerstoert")):
        nm = f"ls_block_grabstein_{f}_{var}_2x1" if f in ("urnenwand", "doppelgrab") else f"ls_block_grabstein_{f}_{var}_1x1"
        grab(nm, f, var, 3 + k * 17 + FORMEN.index(f))
