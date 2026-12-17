"""P52 MUSTER Sturz-Bloecke je Material (Master v19 Kap. 04d/13d). Noch nicht ausgerollt: nicht im Index, Spielcode unveraendert.
Block w x 1 x 1 m (w = Fensterbreite wie p25/p46), Ursprung unten Mitte, Front +Z, alles in der Zelle. Unten 0,25 m Sturz,
darueber Wand im Slot ls_laibung_putz (das Spiel belegt ihn mit dem Nachbar-Wandmaterial), innen Innenputz.
klinker = Grenadierschicht (13 Steine je m, Einzelsteine) auf duenner Stahlwinkelkante, Auflager in eigenen Nachbarbloecken; beton = Fertigteilsturz; stahlbeton = Ortbeton mit Brettschalung und Tropfnut.
Texturen: Klinker-Steinpool der Wand (ambientCG, steinpool_cc0.json) und Poly Haven concrete_wall_006 / concrete_layers_02 (alle CC0), Alterung und Rost selbst gerechnet.
Aufruf: python p52_sturz_muster.py <ausgabeordner>"""
import io, json, math, os, sys, zlib
import numpy as np
from PIL import Image, ImageDraw

AUS = sys.argv[1] if len(sys.argv) > 1 else None
sys.argv = sys.argv[:1]                 # p18 (ueber p25 geladen) legt sonst argv[1] als Ordner an
import p22_fenster as F
import p25_fenster_block as B
import cc0mat as C
import glbbau
from glbbau import Mat, Mesh, write_glb

WURZEL = os.path.dirname(os.path.dirname(os.path.dirname(os.path.abspath(__file__))))
SCANS = os.path.join(WURZEL, "game", "assets", "materials", "beton")
ZUST = ("heil", "verwittert", "beschaedigt")
ARTEN = ("klinker", "beton", "stahlbeton")
H = 0.25                                # Sturzhoehe (wie die vorhandene Grenadierschicht)
PX = 1024                               # Texel je Meter


def rng_(*k):
    return np.random.default_rng(zlib.crc32("|".join(map(str, k)).encode()))


def rauschen(h, w, zelle, *k):
    """Weiches Rauschen 0..1 mit Merkmalsgroesse zelle (Pixel)."""
    r = rng_(*k)
    a = r.random((max(2, int(h / zelle) + 2), max(2, int(w / zelle) + 2))).astype(np.float32)
    return np.asarray(Image.fromarray((a * 255).astype(np.uint8)).resize((w, h), Image.BICUBIC), np.float32) / 255.0


def mix(a, c, m):
    m = np.clip(m, 0, 1)[..., None]
    return a * (1 - m) + np.asarray(c, np.float32) * m


def jpg(a, q=86):
    b = io.BytesIO(); Image.fromarray(np.clip(a, 0, 255).astype(np.uint8)).save(b, "JPEG", quality=q); return b.getvalue()


def normale(h, kraft):
    gx = np.gradient(h, axis=1) * kraft; gy = -np.gradient(h, axis=0) * kraft
    n = np.stack([-gx, -gy, np.ones_like(h)], -1)
    return (n / np.linalg.norm(n, axis=2, keepdims=True)) * 127.5 + 127.5


def material(name, alb, hoehe, rauh, metall=0.0, kraft=2.0):
    r = np.broadcast_to(rauh, alb.shape[:2]); me = np.broadcast_to(metall, alb.shape[:2])
    orm = np.stack([np.ones_like(r), r, me], -1) * 255
    m = Mat(name, name, custom=(jpg(alb), jpg(normale(hoehe, kraft), 90), jpg(orm[::2, ::2], 80)), metal=1.0, rough=1.0)
    m.noatlas = True
    return m


def laeufer(alb, x, y, breite, laenge, farbe, staerke, *k):
    """Fahne: beginnt bei (x, y) in Pixeln, laeuft nach unten, franst aus."""
    h, w = alb.shape[:2]
    yy, xx = np.mgrid[0:h, 0:w].astype(np.float32)
    t = (yy - y) / max(laenge, 1)
    wand = (rauschen(h, w, 14, "laeufer", *k) - 0.5) * breite * 0.9
    br = breite * (0.55 + 0.6 * np.clip(t, 0, 1))
    m = np.clip(1 - np.abs(xx - x - wand) / br, 0, 1) * np.clip(1 - t, 0, 1) ** 0.7 * (t > -0.02)
    m *= 0.55 + 0.9 * rauschen(h, w, 4, "korn", *k)
    return mix(alb, farbe, m * staerke)


ROST = (118, 58, 24); ROST_D = (62, 30, 16); SCHMUTZ = (52, 47, 36); SALZ = (196, 192, 180); MOOS = (60, 70, 30)


def altern(alb, zust, key, oben_kante=True):
    """Gebraucht schon bei heil; verwittert: Laeufer, Salzrand, Moos."""
    h, w = alb.shape[:2]
    yy = np.mgrid[0:h, 0:w][0].astype(np.float32)
    s = {"heil": 0.45, "verwittert": 1.0, "beschaedigt": 0.8}[zust]
    alb = mix(alb, SCHMUTZ, np.clip(rauschen(h, w, 90, key, "a") - 0.45, 0, 1) * 1.1 * s)
    if oben_kante:                                                    # Dreckfahnen von der Lagerfuge oben
        r = rng_(key, "faeden")
        for i in range(int(w / 1024 * (5 if zust == "heil" else 14))):
            alb = laeufer(alb, r.uniform(0, w), r.uniform(-8, 10), r.uniform(5, 18), r.uniform(50, 210), SCHMUTZ, 0.35 + 0.35 * s, key, i)
    if zust != "heil":
        salz = np.clip((rauschen(h, w, 38, key, "salz") - 0.6) * 3, 0, 1) * np.clip((yy - h * 0.45) / (h * 0.4), 0, 1)
        alb = mix(alb, SALZ, salz * rauschen(h, w, 3, key, "salzk") * 1.1)
        moos = np.clip((rauschen(h, w, 26, key, "moos") - 0.64) * 4, 0, 1) * np.clip(1 - yy / (h * 0.35), 0, 1)
        alb = mix(alb, MOOS, moos * (0.4 + rauschen(h, w, 3, key, "moosk")))
    return alb


def riss(d, r, x, y, dx, dy, n, br):
    for _ in range(n):
        x2, y2 = x + dx + r.uniform(-7, 7), y + dy + r.uniform(-7, 7)
        d.line([(x, y), (x2, y2)], fill=255, width=br); x, y = x2, y2


# ------------------------------------------------------------------ Geometrie
def platte(m, mat, pts, uvs, hint):
    """Viereck mit eigenen UVs."""
    a, b, c, d = pts
    m.tri(mat, a, b, c, hint=hint, uvs=[uvs[0], uvs[1], uvs[2]]); m.tri(mat, a, c, d, hint=hint, uvs=[uvs[0], uvs[2], uvs[3]])


def rumpf(m, w):
    """Wand ueber dem Sturz (Laibungs-Slot fuer das Nachbarmaterial), innen Putz."""
    L = B.laibung(False); PL = B.innenputz(False)
    x0, x1 = -w / 2, w / 2
    m.box(L, x0, x1, H, 1.0, 0.0, 0.5, ch=0.0, col=False)
    m.box(PL, x0, x1, 0.0, 1.0, -0.5, 0.0, ch=0.0, col=False)
    m.box(L, x0, x1, 0.02, H, 0.0, 0.2, ch=0.0, col=False)             # Hintermauerung hinter dem Sturz


# ------------------------------------------------------------------ Beton / Stahlbeton
_scan = {}


def scan(art, w, h, x0=0, y0=0):
    """Ausschnitt aus dem CC0-Scan (2K = 2 m), Massstab 1024 Texel je Meter."""
    if art not in _scan:
        p = os.path.join(SCANS, {"beton": "concrete_wall_006", "stahlbeton": "concrete_layers_02"}[art] + "_diff_2k.jpg")
        a = np.asarray(Image.open(p).convert("RGB"), np.float32)
        if a.shape[0] != 2048:
            a = np.asarray(Image.open(p).convert("RGB").resize((2048, 2048), Image.LANCZOS), np.float32)
        if art == "stahlbeton":
            a = a * (np.array((114.3, 114.3, 112.6), np.float32) / a.mean((0, 1)))
        else:
            a = a * (np.array((142.0, 138.0, 132.0), np.float32) / a.mean((0, 1)))
        _scan[art] = a
    a = _scan[art]
    return a[(np.arange(h) + y0) % 2048][:, (np.arange(w) + x0) % 2048].copy()


def beton_bild(art, w, zust):
    """Atlas w*1024 x 768: Zeilen 0..255 Front, 256..767 Unterseite (z 0,5 -> 0)."""
    key = (art, w, zust)
    W = int(w * PX); Hh = 768
    alb = scan(art, W, Hh, 300 * w, 700 if art == "beton" else 420)
    hoehe = alb.mean(2) / 255.0 * 0.6
    front = altern(alb[:256], zust, "%s%d%s" % key)
    r = rng_(*key, "details")
    if art == "stahlbeton":                                          # zwei Spannstellen mit Rosthof
        for i, fx in enumerate(np.arange(0.22, w, 0.56)):
            cx = fx * PX + r.uniform(-25, 25); cy = 112 + r.uniform(-14, 14)
            yy, xx = np.mgrid[0:256, 0:W].astype(np.float32)
            d = np.hypot(xx - cx, yy - cy)
            front = mix(front, (46, 42, 38), np.clip((17 - d) / 3, 0, 1)); hoehe[:256] -= np.clip((17 - d) / 6, 0, 1) * 2.5
            front = mix(front, ROST, np.clip(1 - np.abs(d - 21) / 9, 0, 1) * 0.55 * (i % 2 == 0 or zust != "heil"))
            front = laeufer(front, cx, cy + 14, 9, {"heil": 80, "verwittert": 170, "beschaedigt": 130}[zust], ROST, 0.7 if zust != "heil" else 0.45, key, "s", i)
    else:                                                            # Fertigteil: Luftporen, Stempel, einzelne Rostpunkte von Abstandhaltern
        im = Image.new("L", (W, 256), 0); d = ImageDraw.Draw(im)
        for _ in range(int(150 * w)):
            x, y, s = r.uniform(0, W), r.uniform(8, 250), r.uniform(0.8, 3.2)
            d.ellipse((x - s, y - s, x + s, y + s), fill=255)
        poren = np.asarray(im, np.float32) / 255.0
        front = mix(front, (58, 54, 48), poren * 0.75); hoehe[:256] -= poren * 1.6
        for i, fx in enumerate((0.17, w - 0.29)):
            x = fx * PX + r.uniform(-30, 30)
            front = laeufer(front, x, 196, 7, 60 if zust == "heil" else 75, ROST, 0.5 if zust == "heil" else 0.85, key, "b", i)
    # Lagerfuge oben und Stossfugen an den Auflagern
    yy, xx = np.mgrid[0:256, 0:W].astype(np.float32)
    fuge = np.clip((11 + 3 * rauschen(256, W, 20, key, "fk") - yy) / 2, 0, 1)
    fuge = np.maximum(fuge, np.clip((5 - np.minimum(xx, W - 1 - xx)) / 2, 0, 1))
    front = mix(front, (150, 140, 120), fuge * (0.55 + 0.45 * rauschen(256, W, 3, key, "fm"))); hoehe[:256] -= fuge * 1.2
    front = mix(front, SCHMUTZ, np.clip((yy - 226) / 30, 0, 1) * (0.25 if zust == "heil" else 0.5))       # Tropfkante
    if zust == "beschaedigt":
        im = Image.new("L", (W, 256), 0); d = ImageDraw.Draw(im)
        riss(d, r, W * 0.63, 250, -9, -23, 11, 3); riss(d, r, W * 0.63 - 30, 170, -20, -9, 4, 2)
        riss(d, r, W * 0.18, 4, 6, 22, 6, 2)
        rm = np.asarray(im, np.float32) / 255.0
        front = mix(front, (34, 31, 27), rm * 0.9); hoehe[:256] -= rm * 2.0
    alb[:256] = front
    # Unterseite: feucht und fleckig, vorn dunkler Tropfrand
    u = alb[256:]
    u = mix(u, SCHMUTZ, np.clip(rauschen(512, W, 70, key, "u") - 0.45, 0, 1) * (0.5 if zust == "heil" else 0.8) + 0.04)
    v = np.mgrid[0:512, 0:W][0].astype(np.float32)
    u = mix(u, (44, 40, 30), np.clip(1 - v / 30, 0, 1) * 0.55)
    if zust != "heil":
        u = mix(u, ROST, np.clip((rauschen(512, W, 30, key, "ur") - 0.74) * 4, 0, 1) * 0.35)
        u = mix(u, SALZ, np.clip((rauschen(512, W, 22, key, "us") - 0.68) * 4, 0, 1) * 0.5)
    alb[256:] = u
    return alb, hoehe


def beton_bruch():
    """Frischer Bruch: heller Zementstein mit Kieskoernern (rund bis kantig) und Poren."""
    N = 512
    a = np.ones((N, N, 3), np.float32) * np.array((188, 178, 160), np.float32)
    a *= (0.86 + 0.26 * rauschen(N, N, 6, "br1"))[..., None] * (0.93 + 0.14 * rauschen(N, N, 60, "br2"))[..., None]
    h = rauschen(N, N, 14, "br3") * 3.0
    r = rng_("kies")
    farben = ((150, 140, 124), (206, 194, 170), (128, 122, 114), (172, 136, 104), (226, 218, 202), (112, 108, 104))
    for i in range(430):
        x, y = r.uniform(0, N, 2); g = r.uniform(3, 8) if i > 60 else r.uniform(9, 19)
        eck = int(r.integers(5, 9)); w = np.sort(r.uniform(0, 2 * math.pi, eck))
        pts = [(x + math.cos(t) * g * r.uniform(0.7, 1.25), y + math.sin(t) * g * r.uniform(0.6, 1.1)) for t in w]
        bx0, by0 = int(x - 26), int(y - 26)
        im = Image.new("L", (52, 52), 0); ImageDraw.Draw(im).polygon([(px - bx0, py - by0) for px, py in pts], fill=255)
        m = np.asarray(im, np.float32) / 255.0
        ys, xs = (np.arange(52) + by0) % N, (np.arange(52) + bx0) % N
        ix = np.ix_(ys, xs)
        schatten = np.clip(np.roll(m, (3, 2), (0, 1)) - m, 0, 1)
        a[ix] = mix(mix(a[ix], (96, 88, 76), schatten * 0.55), np.array(farben[int(r.integers(len(farben)))], np.float32) * r.uniform(0.92, 1.08), m)
        h[ix] += m * min(g, 8) * 0.35
    poren = np.clip((rauschen(N, N, 4, "br4") - 0.76) * 6, 0, 1)
    a = mix(a, (110, 100, 86), poren * 0.8); h -= poren * 2.0
    return material("ls_sturz_bruch", a, h, 0.95, kraft=1.2)


def kieskorn(m, mat, mitte, g, r):
    """Kleines vorstehendes Korn: unregelmaessiger Doppelkegel, Spitze nach vorn."""
    c = np.array(mitte, float)
    ring = [c + np.array((math.cos(t) * g * r.uniform(0.7, 1.3), math.sin(t) * g * r.uniform(0.6, 1.1), 0.0)) for t in np.linspace(0, 2 * math.pi, 6)[:-1]]
    spitze = c + np.array((r.uniform(-g, g) * 0.3, r.uniform(-g, g) * 0.3, g * 0.55))
    u0, v0 = r.uniform(0, 1, 2)
    for k in range(5):
        a, b = ring[k], ring[(k + 1) % 5]
        m.tri(mat, a, b, spitze, hint=(a + b) / 2 - c + np.array((0, 0, g)), uvs=[(u0, v0), (u0 + 0.03, v0), (u0 + 0.015, v0 + 0.03)])


def rostfrei():
    """Freiliegender Stab: durchgehend Flugrost, orange bis dunkelbraun."""
    a = np.ones((128, 512, 3), np.float32) * np.array((138, 74, 36), np.float32)
    a = mix(a, ROST_D, np.clip((rauschen(128, 512, 18, "rf1") - 0.45) * 3, 0, 1))
    a = mix(a, (182, 104, 46), np.clip((rauschen(128, 512, 7, "rf2") - 0.55) * 4, 0, 1))
    k = rauschen(128, 512, 3, "rf3"); a *= (0.82 + 0.36 * k)[..., None]
    return material("ls_sturz_bewehrung_rost", a, k * 2.5, 0.8, 0.15)


def bewehrung(m, S, x0, x1, y, z, rad, r):
    """Gerippter Stab: Kern plus Rippen alle 22 mm, leicht durchgebogen."""
    n = max(3, int((x1 - x0) / 0.022))
    pt = [np.array((x0 + (x1 - x0) * i / n, y - 0.004 * math.sin(math.pi * i / n) + float(r.uniform(-0.0006, 0.0006)), z)) for i in range(n + 1)]
    for i in range(n):
        m.tube(S, pt[i], pt[i + 1], rad, segs=6, caps=False, col=False)
        if i % 1 == 0 and 0 < i:
            d = (pt[i + 1] - pt[i]) / np.linalg.norm(pt[i + 1] - pt[i])
            m.tube(S, pt[i] - d * 0.0022 + 0, pt[i] + d * 0.0022, rad * 1.32, segs=6, caps=False, col=False)


def rostmat():
    a = np.ones((128, 512, 3), np.float32) * np.array((86, 82, 76), np.float32)
    f = rauschen(128, 512, 24, "rm"); k = rauschen(128, 512, 3, "rk")
    a = mix(a, ROST, np.clip((f - 0.34) * 3, 0, 1) * (0.7 + 0.5 * k)); a = mix(a, ROST_D, np.clip((k - 0.6) * 4, 0, 1))
    a = mix(a, (158, 90, 40), np.clip((rauschen(128, 512, 9, "rh") - 0.68) * 5, 0, 1))
    return material("ls_sturz_stahl_rost", a, k * 1.5 + f * 2, 0.75, 0.25)


def ausbrueche(art, w, zust):
    """Ausbrueche an der Unterkante: (Mitte x, halbe Breite, Hoehe, Tiefe)."""
    if zust == "heil":
        return [(-w / 2 + 0.21, 0.03, 0.012, 0.010)] if art == "beton" else []
    if zust == "verwittert":
        return [(-w / 2 + 0.19, 0.045, 0.022, 0.016), (w / 2 - 0.13, 0.030, 0.016, 0.012)]
    return [(-w / 2 + 0.24, 0.11, 0.085, 0.055), (w / 2 - 0.10, 0.075, 0.050, 0.040), (w / 2 - 0.37, 0.028, 0.024, 0.018)]


def beton_sturz(art, w, zust):
    m = Mesh(); rumpf(m, w)
    alb, hoehe = beton_bild(art, w, zust)
    M = material("ls_sturz_%s_%dx1_%s" % (art, w, zust), alb, hoehe, 0.9 if art == "beton" else 0.86)
    W = w; x0, x1 = -W / 2, W / 2
    weg = ausbrueche(art, w, zust)
    xs = list(np.linspace(x0, x1, int(12 * w) + 1))
    for cx, hb, hh, _ in weg:
        xs += [cx + hb * t for t in (-1, -0.72, -0.4, -0.05, 0.3, 0.66, 1)]
    xs = sorted(set(round(float(x), 4) for x in xs if x0 <= x <= x1))
    r = rng_(art, w, zust, "rand")
    zahn = {x: float(r.uniform(0.6, 1.35)) for x in xs}
    tiefe = {x: float(r.uniform(0.78, 1.12)) for x in xs}

    def biss(x):
        hh = tt = 0.0
        for cx, hb, h_, t_ in weg:
            d = 1 - abs(x - cx) / hb
            if d > 0:
                f = min(1.0, d * 1.8) * zahn[x]
                hh, tt = max(hh, h_ * f), max(tt, t_ * f)
        return hh, tt

    ch = 0.008                                       # Fase an der Unterkante
    uf = lambda x, y: ((x - x0) / W, (1 - y / H) * 256 / 768)
    uu = lambda x, z: ((x - x0) / W, (256 + (0.5 - z) / 0.5 * 512) / 768)
    bruch = beton_bruch() if weg else None
    nut = art == "stahlbeton"
    for a, b in zip(xs, xs[1:]):
        (ha, ta), (hb_, tb) = biss(a), biss(b)
        offen = max(ha, hb_) > 0
        # Front: oberhalb des Ausbruchs
        ya, yb = ha + ch, hb_ + ch
        platte(m, M, [(a, ya, 0.5), (b, yb, 0.5), (b, H, 0.5), (a, H, 0.5)], [uf(a, ya), uf(b, yb), uf(b, H), uf(a, H)], (0, 0, 1))
        za, zb = 0.5 - ch - ta * 0.8, 0.5 - ch - tb * 0.8
        if offen:                                     # Bruch: kurze Abrisslippe, dann fast senkrechter, nach vorn gewandter Grund
            q = lambda p: (p[0] * 2.4, (p[1] + p[2]) * 2.4)
            def profil_(x, hh, tt, yv):
                j = tiefe[x]
                return [(x, yv, 0.5), (x, yv - min(0.009, hh * 0.2), 0.5 - tt * 0.6 * j), (x, hh * 0.42, 0.5 - tt * j), (x, 0.0, 0.5 - ch - tt * 0.8)]
            pa_, pb_ = profil_(a, ha, ta, ya), profil_(b, hb_, tb, yb)
            for k, hint in enumerate(((0, -0.6, 1), (0, -0.2, 1), (0, -0.5, 1))):
                viereck = [pa_[k], pb_[k], pb_[k + 1], pa_[k + 1]]
                platte(m, bruch, viereck, [q(v) for v in viereck], hint)
        else:
            platte(m, M, [(a, 0.0, za), (b, 0.0, zb), (b, yb, 0.5), (a, ya, 0.5)], [uu(a, 0.5), uu(b, 0.5), uf(b, yb), uf(a, ya)], (0, -1, 1))
        # Unterseite, beim Stahlbeton mit Tropfnut
        profil = [(None, 0.0), (0.452, 0.0), (0.448, 0.008), (0.436, 0.008), (0.432, 0.0), (0.2, 0.0)] if nut and min(za, zb) > 0.455 else [(None, 0.0), (0.2, 0.0)]
        for (z0_, y0_), (z1_, y1_) in zip(profil, profil[1:]):
            pa, pb = za if z0_ is None else z0_, zb if z0_ is None else z0_
            platte(m, M, [(a, y1_, z1_), (b, y1_, z1_), (b, y0_, pb), (a, y0_, pa)], [uu(a, z1_), uu(b, z1_), uu(b, pb), uu(a, pa)], (0, -1, 0))
    for x, h_ in ((x0, -1), (x1, 1)):                 # Stirnseiten
        platte(m, M, [(x, 0, 0.2), (x, 0, 0.5 - ch), (x, ch, 0.5), (x, H, 0.2)], [(0, 0.3), (0.3, 0.3), (0.3, 0.29), (0, 0.0)], (h_, 0, 0))
        m.tri(M, (x, ch, 0.5), (x, H, 0.5), (x, H, 0.2), hint=(h_, 0, 0), uvs=[(0.3, 0.29), (0.3, 0.0), (0, 0.0)])
    for cx, hb, hh, tt in weg:                        # Kieskoerner im Bruchgrund
        for _ in range(int(3 + hb * 90)):
            x = cx + float(r.uniform(-0.65, 0.65)) * hb; y = float(r.uniform(0.12, 0.6)) * hh * (1 - abs(x - cx) / hb * 0.5)
            kieskorn(m, bruch, (x, y, 0.5 - tt * float(r.uniform(0.82, 0.98))), float(r.uniform(0.004, 0.011)) * min(1.0, hh * 25), r)
    if zust == "beschaedigt" and art == "stahlbeton":  # freiliegende, rostige Bewehrung: zwei Staebe und Buegel im grossen, einer im zweiten Ausbruch
        S = rostfrei()
        for k, (cx, hb, hh, tt) in enumerate(weg[:2]):
            xa_, xb_ = max(x0 + 0.01, cx - hb * 0.96), min(x1 - 0.01, cx + hb * 0.96)
            z = 0.5 - tt * 0.42
            bewehrung(m, S, xa_, xb_, min(0.030, hh * 0.45), z, 0.0075 if k == 0 else 0.006, r)
            if k == 0:
                bewehrung(m, S, cx - hb * 0.55, cx + hb * 0.62, hh * 0.68, z - 0.006, 0.0055, r)
                for dx in (-0.042, 0.038):
                    m.tube(S, (cx + dx, 0.004, z - 0.012), (cx + dx + 0.007, hh * 0.9, z - 0.008), 0.0042, segs=6, caps=False, col=False)
    elif zust == "beschaedigt":                        # Fertigteil: ein duenner Transportdraht
        cx, hb, hh, tt = weg[0]
        bewehrung(m, rostfrei(), cx - hb * 0.8, cx + hb * 0.85, 0.034, 0.5 - tt * 0.5, 0.004, r)
    return m


# ------------------------------------------------------------------ Klinker-Grenadiersturz
# Einzelsteine aus dem Steinpool der Klinkerwand (steinpool_cc0.json), Grenadier etwas dunkler. Fuge 10 mm, 12 mm tief, Fase 5 mm.
PRO_M = 13                              # Grenadiere je Meter (Stein 67 mm + Fuge 10 mm)
TEIL = 1.0 / PRO_M
AUF = 2 * TEIL                          # Auflager: 2 Steine = 15,4 cm in die Laibung (liegt im Nachbarblock)
FUGE_G = 0.010
ZF, ZM, ZH = 0.5, 0.488, 0.385          # Steinvorderseite, Fugenmoertel, Steinrueckseite
Y0 = 0.007                              # Steine liegen auf der 6-mm-Kante des Winkels
CH = 0.005
_pool = []


def steinpool():
    """Kacheln (Albedo 80 x 256, hochkant) aller Steine des Wandpools; Faerbung wie cc0mat.crop_mat, ohne 'dunkel'."""
    if not _pool:
        with open(os.path.join(os.path.dirname(os.path.abspath(__file__)), "steinpool_cc0.json"), encoding="utf-8") as f:
            U = json.load(f)
        for q in U["quellen"]:
            if q["gruppe"] == "dunkel":
                continue
            pre = C.ROOT + q["mid"] + "/" + q["mid"] + "_1K-JPG_"
            for k, bx in enumerate(q["boxen_xywh_1k"]):
                m = C.crop_mat("Bricks097", tuple(bx) + (pre,), "ls_klinker_pool_%s_%d" % (q["mid"], k), 0.24, tint=tuple(q["tints"][k % len(q["tints"])]))
                t = Image.open(io.BytesIO(m.custom[0])).convert("RGB").rotate(90, expand=True)
                _pool.append(np.asarray(t, np.float32))
    return _pool


def kl(a, b, key):
    return np.asarray(Image.fromarray(np.clip(a, 0, 255).astype(np.uint8)).resize(key, Image.LANCZOS), np.float32)


def klinker_atlas(n, zust, key):
    """n Steine nebeneinander, je 80 x 288 (Front) und darunter 80 x 136 (Unterseite). Ausbluehungen nur als schmale Laeufer unter den Fugen."""
    pool = steinpool(); r = rng_("klinker", key, zust)
    BW, FH, UH = 80, 288, 136
    alb = np.zeros((FH + UH, BW * n, 3), np.float32)
    wahl = r.permutation(len(pool))
    for i in range(n):
        ton = r.uniform(0.76, 0.94) * (0.78 if r.random() < 0.12 else 1.0)
        f = pool[wahl[i % len(pool)]]
        u = pool[wahl[(i + n) % len(pool)]]
        alb[:FH, i * BW:(i + 1) * BW] = kl(f[::-1] if r.random() < 0.5 else f, None, (BW, FH)) * ton
        alb[FH:, i * BW:(i + 1) * BW] = kl(u[40:160], None, (BW, UH)) * ton * 0.9
    korn = rauschen(FH + UH, BW * n, 3, key, "korn")
    alb *= (0.9 + 0.2 * korn)[..., None]
    W = BW * n
    front = alb[:FH]
    for i in range(n):                                        # Schmutz am Fugenrand jedes Steins
        yy, xx = np.mgrid[0:FH, 0:BW].astype(np.float32)
        rand = np.clip(1 - np.minimum(np.minimum(xx, BW - 1 - xx), np.minimum(yy, FH - 1 - yy)) / 11.0, 0, 1)
        front[:, i * BW:(i + 1) * BW] = mix(front[:, i * BW:(i + 1) * BW], SCHMUTZ, rand * (0.35 if zust == "heil" else 0.55) * rauschen(FH, BW, 7, key, "rd", i))
    for i in range(int(n / 4) + 1):                           # duenne Dreckfahnen von der oberen Lagerfuge
        front = laeufer(front, r.uniform(0, W), 0, r.uniform(4, 9), r.uniform(60, 210), SCHMUTZ, 0.45 if zust == "heil" else 0.65, key, "d", i)
    if zust != "heil":                                        # wenige, schmale Kalklaeufer: beginnen unter einer Stossfuge oben
        anz = max(1, round(n / 5.0)) if zust == "verwittert" else max(1, round(n / 7.0))
        for i, fu in enumerate(r.choice(np.arange(1, n), anz, replace=False)):
            x = fu * BW + r.uniform(-7, 7)
            front = laeufer(front, x, 0, r.uniform(4, 8), r.uniform(110, 250), SALZ, r.uniform(0.7, 0.95), key, "s", i)
            front = laeufer(front, x + r.uniform(-9, 9), 0, r.uniform(2, 3.5), r.uniform(50, 140), SALZ, 0.7, key, "s2", i)
        moos = np.clip((rauschen(FH, W, 18, key, "moos") - 0.66) * 4, 0, 1) * np.clip(1 - np.mgrid[0:FH, 0:W][0] / 40.0, 0, 1)
        front = mix(front, MOOS, moos * 0.8)
    for i in range(int(n / 5) + 1):                           # Rost zieht vom Winkel wenig in die Steine
        front = laeufer(front[::-1], r.uniform(0, W), 0, r.uniform(6, 14), r.uniform(10, 26) * (1 if zust == "heil" else 2.2), ROST, 0.3 if zust == "heil" else 0.5, key, "kr", i)[::-1]
    alb[:FH] = front
    u = mix(alb[FH:], SCHMUTZ, np.clip(rauschen(UH, W, 40, key, "ku") - 0.35, 0, 1) * 0.8 + 0.08)
    u = mix(u, ROST, np.clip(1 - np.mgrid[0:UH, 0:W][0] / (22.0 if zust == "heil" else 50.0), 0, 1) * rauschen(UH, W, 11, key, "kur"))
    alb[FH:] = u
    return material("ls_sturz_klinker_%s_%s" % (key, zust), alb, alb.mean(2) / 255.0 * 2.2 + korn * 0.8, 0.85)


def moertel(zust):
    a = np.ones((256, 512, 3), np.float32) * np.array((116, 108, 96), np.float32)      # Farbton wie der Wandmoertel (p21 KERN)
    k = rauschen(256, 512, 4, "mo", zust)
    a *= (0.78 + 0.42 * k)[..., None]
    a = mix(a, SCHMUTZ, np.clip(rauschen(256, 512, 40, "mos", zust) - 0.4, 0, 1) * (0.9 if zust == "heil" else 1.5))
    if zust != "heil":
        a = mix(a, ROST, np.clip((rauschen(256, 512, 22, "mor", zust) - 0.68) * 4, 0, 1) * 0.35)
    return material("ls_sturz_moertel_" + zust, a, k * 2, 0.97)


def stein(m, K, i, n, a, b, y0, y1, r, versatz=0.0, bruch=None):
    """bruch=(links, rechts): unteres Ende schraeg und zackig weggebrochen (m ueber y0)."""
    # Ein Grenadier a..b x y0..y1: leicht unebene Front mit Kantenfase und kleinen Kantenschaeden, Seiten bis ZH, Unterseite sichtbar
    BW, FH, UH = 80, 288, 136
    nx, ny = 3, 6
    xs = np.linspace(a + CH, b - CH, nx + 1); ys = np.linspace(y0 + CH, y1 - CH, ny + 1)
    zf = ZF - float(r.uniform(0.0, 0.0025)) - versatz
    Z = zf + r.uniform(-0.0014, 0.0009, (ny + 1, nx + 1))
    P = [[np.array((xs[x], ys[y], min(Z[y, x], ZF)), float) for x in range(nx + 1)] for y in range(ny + 1)]
    ecke = [(0, 0), (0, nx), (ny, 0), (ny, nx)]
    for y, x in ecke:                                          # abgestossene Ecken, ungleich
        g = float(r.uniform(0.0, 0.0055))
        P[y][x] = P[y][x] + np.array((g if x == 0 else -g, g if y == 0 else -g, -g * 0.4))
    for y in range(1, ny):
        for x in (0, nx):
            P[y][x] = P[y][x] + np.array((float(r.uniform(-0.0016, 0.0016)), 0, 0))
    if bruch:
        for x in range(nx + 1):
            hoch = bruch[0] + (bruch[1] - bruch[0]) * x / nx + float(r.uniform(-0.012, 0.012))
            P[0][x] = P[0][x] + np.array((0, hoch, -0.004)); P[1][x] = P[1][x] + np.array((0, max(0.0, hoch - 0.025), 0))
    uv = lambda p: (((i * BW + 2) + np.clip((p[0] - a) / (b - a), 0, 1) * (BW - 4)) / (BW * n), float(np.clip((y1 - p[1]) / (y1 - y0), 0, 1)) * FH / (FH + UH))
    for y in range(ny):
        for x in range(nx):
            q = [P[y][x], P[y][x + 1], P[y + 1][x + 1], P[y + 1][x]]
            platte(m, K, q, [uv(p) for p in q], (0, 0, 1))
    rand = [P[0][x] for x in range(nx + 1)] + [P[y][nx] for y in range(1, ny + 1)] + [P[ny][x] for x in range(nx - 1, -1, -1)] + [P[y][0] for y in range(ny - 1, 0, -1)]
    hints = [(0, -1, 0)] * nx + [(1, 0, 0)] * ny + [(0, 1, 0)] * nx + [(-1, 0, 0)] * ny

    def aussen(p):                                             # Punkt auf der Huelle (hinter der Fase)
        return np.array((a if p[0] < a + CH + 0.006 and abs(p[0] - a) < abs(p[0] - b) else (b if p[0] > b - CH - 0.006 else p[0]),
                         y0 if p[1] < y0 + CH + 0.006 and abs(p[1] - y0) < abs(p[1] - y1) else (y1 if p[1] > y1 - CH - 0.006 else p[1]), zf - CH))

    uu = lambda x, z: (((i * BW + 2) + np.clip((x - a) / (b - a), 0, 1) * (BW - 4)) / (BW * n), (FH + float(np.clip((ZF - z) / (ZF - ZH), 0, 1)) * UH) / (FH + UH))
    if bruch:                                                  # Bruchgrund: Scherben knapp vor dem Moertel, bis zur Bruchlinie
        xx = np.linspace(a, b, nx + 1)
        for x in range(nx):
            q = [np.array((xx[x], y0 + 0.012, ZM + 0.004)), np.array((xx[x + 1], y0 + 0.012, ZM + 0.004)),
                 np.array((xx[x + 1], P[0][x + 1][1] + 0.004, ZM + float(r.uniform(0.001, 0.008)))), np.array((xx[x], P[0][x][1] + 0.004, ZM + float(r.uniform(0.001, 0.008))))]
            platte(m, scherben(), q, [(v[0] * 3, v[1] * 3) for v in q], (0, 0, 1))
    for k, h in enumerate(hints):
        p, q = rand[k], rand[(k + 1) % len(rand)]
        if bruch and h[1] < 0:                                 # Bruchflaeche: frischer, heller Scherben
            P2, Q2 = np.array((p[0], p[1] + 0.012, ZH + 0.06)), np.array((q[0], q[1] + 0.004, ZH + 0.06))
            B_ = scherben()
            platte(m, B_, [p, q, Q2, P2], [(v[0] * 3, v[2] * 3) for v in (p, q, Q2, P2)], (0, -1, 0.3))
            continue
        P1, Q1 = aussen(p), aussen(q)
        platte(m, K, [p, q, Q1, P1], [uv(p), uv(q), uv(q), uv(p)], (h[0], h[1], 1))
        P2, Q2 = P1.copy(), Q1.copy(); P2[2] = Q2[2] = ZH
        if h[1] < 0:                                           # Unterseite des Steins
            platte(m, K, [P1, Q1, Q2, P2], [uu(P1[0], P1[2]), uu(Q1[0], Q1[2]), uu(Q2[0], ZH), uu(P2[0], ZH)], h)
        else:
            d = 0.45 / n                                        # Seiten: Ausschnitt nach innen abgewickelt statt gestreckt
            if h[0]:
                s_ = -h[0] * d
                platte(m, K, [P1, Q1, Q2, P2], [uv(P1), uv(Q1), (uv(Q1)[0] + s_, uv(Q1)[1]), (uv(P1)[0] + s_, uv(P1)[1])], h)
            else:
                platte(m, K, [P1, Q1, Q2, P2], [(uv(P1)[0], 0.02), (uv(Q1)[0], 0.02), (uv(Q2)[0], 0.14), (uv(P2)[0], 0.14)], h)


def scherben():
    a = np.ones((256, 256, 3), np.float32) * np.array((150, 82, 58), np.float32)
    k = rauschen(256, 256, 5, "sch"); g = rauschen(256, 256, 17, "sch2")
    a *= (0.7 + 0.45 * k + 0.2 * g)[..., None]
    a = mix(a, (186, 140, 110), np.clip((rauschen(256, 256, 3, "sch3") - 0.7) * 5, 0, 1))
    return material("ls_sturz_scherben", a, k * 5 + g * 4, 0.95)


def winkel(m, x0, x1, bauch):
    """Stahlwinkel: nur die 6 mm hohe Vorderkante und 25 mm Schenkel; dahinter sieht man die Steinunterseiten."""
    S = rostmat()
    seg = max(2, int(round(8 * (x1 - x0))))
    for k in range(seg):
        a, b = x0 + k * (x1 - x0) / seg, x0 + (k + 1) * (x1 - x0) / seg
        la, lb = bauch(a), bauch(b)
        platte(m, S, [(a, la, 0.5015), (b, lb, 0.5015), (b, lb + 0.006, 0.5015), (a, la + 0.006, 0.5015)], [(a, 0.6), (b, 0.6), (b, 0.55), (a, 0.55)], (0, 0, 1))
        platte(m, S, [(a, la + 0.006, 0.5015), (b, lb + 0.006, 0.5015), (b, lb + 0.006, 0.486), (a, la + 0.006, 0.486)], [(a, 0.3), (b, 0.3), (b, 0.2), (a, 0.2)], (0, 1, 0))
        platte(m, S, [(a, la, 0.475), (b, lb, 0.475), (b, lb, 0.5015), (a, la, 0.5015)], [(a, 0.9), (b, 0.9), (b, 0.7), (a, 0.7)], (0, -1, 0))
        platte(m, S, [(a, la, 0.475), (b, lb, 0.475), (b, lb + 0.006, 0.475), (a, la + 0.006, 0.475)], [(a, 0.4), (b, 0.4), (b, 0.35), (a, 0.35)], (0, 0, -1))


def bett(m, MO, x0, x1, zust, durch=None):
    """Moertel hinter den Fugen (12 mm zurueck), an der Unterseite 10 mm ueber den Steinunterkanten; dahinter zweite Steinreihe."""
    w = x1 - x0
    platte(m, MO, [(x0, 0.014, ZM), (x1, 0.014, ZM), (x1, H, ZM), (x0, H, ZM)], [(0, 1), (2 * w, 1), (2 * w, 0), (0, 0)], (0, 0, 1))
    platte(m, MO, [(x0, H, ZM), (x1, H, ZM), (x1, H, ZF), (x0, H, ZF)], [(0, 0.1), (2 * w, 0.1), (2 * w, 0), (0, 0)], (0, -1, 0))
    platte(m, MO, [(x0, 0.017, 0.27), (x1, 0.017, 0.27), (x1, 0.017, ZM), (x0, 0.017, ZM)], [(0, 1), (2 * w, 1), (2 * w, 0.1), (0, 0.1)], (0, -1, 0))


def reihe_hinten(m, K, n, x0, anz, r):
    """Unterseiten der Hintermauerung (zweite Steinreihe z 0,27..0,375), um einen halben Stein versetzt."""
    BW, FH, UH = 80, 288, 136
    for i in range(anz + 1):
        a, b = x0 + (i - 0.5) * TEIL + FUGE_G / 2, x0 + (i + 0.5) * TEIL - FUGE_G / 2
        a, b = max(a, x0), min(b, x0 + anz * TEIL)
        if b - a < 0.01:
            continue
        y = 0.008 + float(r.uniform(-0.0015, 0.0015))
        s = (i * 5 + 3) % n
        u0, u1 = (s * BW + 2) / (BW * n), (s * BW + 2 + (BW - 4) * (b - a) / TEIL) / (BW * n)
        v0, v1 = FH / (FH + UH), 1.0
        platte(m, K, [(a, y, 0.375), (b, y, 0.375), (b, y, 0.27), (a, y, 0.27)], [(u0, v0), (u1, v0), (u1, v1), (u0, v1)], (0, -1, 0))
        for x, h_ in ((a, -1), (b, 1)):
            platte(m, K, [(x, y, 0.27), (x, y, 0.375), (x, 0.017, 0.375), (x, 0.017, 0.27)], [(u0, v0), (u0, v1), (u1, v1), (u1, v0)], (h_, 0, 0))
        platte(m, K, [(a, y, 0.375), (b, y, 0.375), (b, 0.017, 0.375), (a, 0.017, 0.375)], [(u0, v0), (u1, v0), (u1, v1), (u0, v1)], (0, 0, 1))


def bauch_fn(zust, lx0, lx1):
    """Unterkante des Winkels ueber die Oeffnung lx0..lx1 (beschaedigt haengt er durch; in den Auflagern liegt er auf)."""
    durch = {"heil": 0.0, "verwittert": 0.002, "beschaedigt": 0.009}[zust]
    return lambda x: -durch * max(0.0, math.sin(math.pi * min(1.0, max(0.0, (x - lx0) / (lx1 - lx0)))))


def klinker_sturz(art, w, zust):
    m = Mesh(); L = B.laibung(False); PL = B.innenputz(False)
    x0, x1 = -w / 2, w / 2
    m.box(L, x0, x1, H, 1.0, 0.0, 0.5, ch=0.0, col=False)
    m.box(PL, x0, x1, 0.0, 1.0, -0.5, 0.0, ch=0.0, col=False)
    m.box(L, x0, x1, 0.012, H, 0.0, 0.27, ch=0.0, col=False)
    n = PRO_M * w
    K = klinker_atlas(n, zust, "%dx1" % w); MO = moertel(zust)
    r = rng_("stein", w, zust)
    bauch = bauch_fn(zust, x0, x1)
    kaputt = {int(n * 0.66)} if zust == "beschaedigt" else set()
    rutsch = {int(n * 0.3): 0.016, int(n * 0.3) + 1: 0.010} if zust == "beschaedigt" else {}
    bett(m, MO, x0, x1, zust)
    for i in range(n):
        a, b = x0 + i * TEIL + FUGE_G / 2, x0 + (i + 1) * TEIL - FUGE_G / 2
        dy = bauch((a + b) / 2) - rutsch.get(i, 0.0) * 0.5
        y0, y1 = Y0 + dy, H - 0.008 + dy * 0.8 + float(r.uniform(-0.002, 0.002))
        y0 = max(y0, -0.012)
        stein(m, K, i, n, a, b, y0, y1, r, versatz=0.008 if i in rutsch else 0.0, bruch=(0.095, 0.055) if i in kaputt else None)
    reihe_hinten(m, K, n, x0, n, r)
    winkel(m, x0, x1, bauch)
    return m


def klinker_auflager(zust, seiten):
    """Nachbarblock neben dem Sturz (1x1): Wandmaterial, unten 2 Grenadiere und der Winkel als Auflager (15,4 cm).
    seiten: "l" = Block steht links vom Sturz (Auflager an seiner rechten Kante), "r" = rechts davon, "lr" = zwischen zwei Stuerzen."""
    m = Mesh(); L = B.laibung(False); PL = B.innenputz(False)
    m.box(PL, -0.5, 0.5, 0.0, 1.0, -0.5, 0.0, ch=0.0, col=False)
    m.box(L, -0.5, 0.5, H, 1.0, 0.0, 0.5, ch=0.0, col=False)
    xa = -0.5 + (AUF if "r" in seiten else 0.0); xb = 0.5 - (AUF if "l" in seiten else 0.0)
    m.box(L, xa, xb, 0.0, H, 0.0, 0.5, ch=0.0, col=False)
    K = klinker_atlas(4, zust, "auflager"); MO = moertel(zust)
    r = rng_("auflager", zust, seiten)
    for s, x0 in (("l", 0.5 - AUF), ("r", -0.5)):
        if s not in seiten:
            continue
        m.box(L, x0, x0 + AUF, 0.012, H, 0.0, 0.27, ch=0.0, col=False)
        bett(m, MO, x0, x0 + AUF, zust)
        for i in range(2):
            stein(m, K, i + (2 if s == "r" else 0), 4, x0 + i * TEIL + FUGE_G / 2, x0 + (i + 1) * TEIL - FUGE_G / 2, Y0, H - 0.008, r)
        reihe_hinten(m, K, 4, x0, 2, r)
        winkel(m, x0, x0 + AUF, lambda x: 0.0)
    return m


# ------------------------------------------------------------------ Ausgabe
def bauen(art, w, zust):
    m = (klinker_sturz if art == "klinker" else beton_sturz)(art, w, zust)
    m.cols = [("box", (-w / 2, w / 2, 0.0, 1.0, -0.5, 0.5))]
    name = "ls_block_sturz_%s_%dx1%s" % (art, w, "" if zust == "heil" else "_" + zust)
    return name, m


def main():
    os.makedirs(AUS, exist_ok=True)
    glbbau.EXTERN_TEX["dir"] = os.path.join(AUS, "tex")
    for art in ARTEN:
        for w, zust in [(1, z) for z in ZUST] + [(2, "heil")]:
            name, m = bauen(art, w, zust)
            info = write_glb(os.path.join(AUS, name + ".glb"), name, m, extras=dict(art="sturz", breite_m=w, hoehe_m=1, raster=[w, 1]))
            tris = sum(len(d["I"]) // 3 for d in m.prims.values())
            print(name, tris, "Dreiecke", len(m.prims), "Materialien")
    for zust in ZUST:                                        # Auflagerbloecke zum Klinkersturz
        for seiten, sfx in (("l", "links"), ("r", "rechts"), ("lr", "beide")):
            m = klinker_auflager(zust, seiten)
            m.cols = [("box", (-0.5, 0.5, 0.0, 1.0, -0.5, 0.5))]
            name = "ls_block_sturz_klinker_auflager_%s_1x1%s" % (sfx, "" if zust == "heil" else "_" + zust)
            write_glb(os.path.join(AUS, name + ".glb"), name, m, extras=dict(art="sturz_auflager", breite_m=1, hoehe_m=1, raster=[1, 1]))
            print(name, sum(len(d["I"]) // 3 for d in m.prims.values()), "Dreiecke", len(m.prims), "Materialien")


if __name__ == "__main__":
    main()
