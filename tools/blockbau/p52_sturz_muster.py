"""P52 MUSTER Sturz-Bloecke je Material (Master v19 Kap. 04d/13d). Noch nicht ausgerollt: nicht im Index, Spielcode unveraendert.
Block w x 1 x 1 m (w = Fensterbreite wie p25/p46), Ursprung unten Mitte, Front +Z, alles in der Zelle. Unten 0,25 m Sturz,
darueber Wand im Slot ls_laibung_putz (das Spiel belegt ihn mit dem Nachbar-Wandmaterial), innen Innenputz.
klinker = Grenadierschicht (12 Steine je m) auf Stahlwinkel; beton = Fertigteilsturz; stahlbeton = Ortbeton mit Brettschalung und Tropfnut.
Texturen: ambientCG Bricks097 und Poly Haven concrete_wall_006 / concrete_layers_02 (alle CC0), Alterung und Rost selbst gerechnet.
Aufruf: python p52_sturz_muster.py <ausgabeordner>"""
import io, math, os, sys, zlib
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
    u = mix(u, SCHMUTZ, np.clip(rauschen(512, W, 70, key, "u") - 0.35, 0, 1) * (0.9 if zust == "heil" else 1.4) + 0.12)
    v = np.mgrid[0:512, 0:W][0].astype(np.float32)
    u = mix(u, (44, 40, 30), np.clip(1 - v / 30, 0, 1) * 0.55)
    if zust != "heil":
        u = mix(u, ROST, np.clip((rauschen(512, W, 30, key, "ur") - 0.66) * 4, 0, 1) * 0.7)
        u = mix(u, SALZ, np.clip((rauschen(512, W, 22, key, "us") - 0.68) * 4, 0, 1) * 0.5)
    alb[256:] = u
    return alb, hoehe


def beton_bruch():
    a = scan("beton", 512, 512, 900, 100)
    korn = rauschen(512, 512, 9, "bruch") * 0.6 + rauschen(512, 512, 23, "bruch2") * 0.4
    a = mix(a * 0.88, (176, 164, 144), np.clip((korn - 0.56) * 5, 0, 1))
    a = mix(a, (74, 66, 56), np.clip((0.44 - korn) * 5, 0, 1))
    return material("ls_sturz_bruch", a, korn * 6, 0.95)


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
        za, zb = 0.5 - ch - ta, 0.5 - ch - tb
        if offen:                                     # Bruchflaeche: Frontkante -> Mitte -> Unterseite
            ma, mb = (a, ha * 0.55, 0.5 - ta * 1.05 - 0.002), (b, hb_ * 0.55, 0.5 - tb * 1.05 - 0.002)
            q = lambda p: (p[0] * 2.4, (p[1] + p[2]) * 2.4)
            for p in (([(a, ya, 0.5), (b, yb, 0.5), mb, ma], (0, -0.3, 1)), ([ma, mb, (b, 0.0, zb), (a, 0.0, za)], (0, -1, 0.5))):
                platte(m, bruch, p[0], [q(v) for v in p[0]], p[1])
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
    if zust == "beschaedigt":                        # freigelegte Bewehrung im grossen Ausbruch, Buegel dazu
        S = rostmat()
        cx, hb, hh, tt = weg[0]
        stab = lambda p0, p1, rad: m.tube(S, p0, p1, rad, segs=6, caps=False, col=False)
        if art == "stahlbeton":
            stab((cx - hb * 0.95, 0.030, 0.462), (cx, 0.024, 0.470), 0.007); stab((cx, 0.024, 0.470), (cx + hb * 0.95, 0.031, 0.462), 0.007)
            for dx in (-0.045, 0.05):
                stab((cx + dx, 0.012, 0.452), (cx + dx + 0.008, hh * 0.92, 0.474), 0.004)
        else:
            stab((cx - hb * 0.9, 0.034, 0.458), (cx + hb * 0.9, 0.028, 0.460), 0.005)
    return m


# ------------------------------------------------------------------ Klinker-Grenadiersturz
_ziegel = []


def ziegelbilder():
    """6 hochkant gestellte Steine aus Bricks097 (ambientCG, CC0) als Streifen 6 x (80 x 256)."""
    if not _ziegel:
        boxen = C.ziegel_steine("Bricks097", 12)
        im = Image.open(C.ROOT + "Bricks097/Bricks097_1K-JPG_Color.jpg").convert("RGB")
        for i in range(6):
            x, y, w, h = boxen[(i * 2 + 1) % len(boxen)]
            t = im.crop((x, y, x + w, y + h)).resize((256, 80), Image.LANCZOS).rotate(90, expand=True)
            _ziegel.append(np.asarray(t, np.float32))
    return _ziegel


def klinker_atlas(n, zust):
    """n Steine nebeneinander, je 96 x 256 (Front) und darunter 96 x 384 (Unterseite)."""
    bilder = ziegelbilder(); r = rng_("klinker", n, zust)
    alb = np.zeros((640, 96 * n, 3), np.float32)
    wahl = r.integers(0, len(bilder), n)
    for i in range(n):
        ton = r.uniform(0.82, 1.14)
        a = bilder[wahl[i]] * (0.80, 0.60, 0.53) * ton
        if r.random() < 0.18:
            a = a * (0.62, 0.64, 0.72)                                   # ueberbrannter Stein
        if r.random() < 0.5:
            a = a[::-1]
        a = np.asarray(Image.fromarray(np.clip(a, 0, 255).astype(np.uint8)).resize((96, 640), Image.LANCZOS), np.float32)
        a[:256] = np.asarray(Image.fromarray(a.astype(np.uint8)).resize((96, 256), Image.LANCZOS), np.float32)
        alb[:, i * 96:(i + 1) * 96] = a
    hoehe = alb.mean(2) / 255.0 * 3.0
    front = altern(alb[:256], zust, "kl%d%s" % (n, zust))
    for i in range(int(n / 4) + 1):                                      # Rost zieht vom Winkel in die Steine hoch
        front = laeufer(front[::-1], r.uniform(0, 96 * n), 0, r.uniform(8, 20), r.uniform(20, 55) * (1 if zust == "heil" else 2.2), ROST, 0.25 if zust == "heil" else 0.4, "kr", n, zust, i)[::-1]
    alb[:256] = front
    u = mix(alb[256:], SCHMUTZ, np.clip(rauschen(384, 96 * n, 60, "ku", n, zust) - 0.3, 0, 1) * 0.9 + 0.2)
    u = mix(u, ROST, np.clip(1 - np.mgrid[0:384, 0:96 * n][0] / (60.0 if zust == "heil" else 170.0), 0, 1) * rauschen(384, 96 * n, 17, "kur", n) * 1.1)
    alb[256:] = u
    return material("ls_sturz_klinker_%d_%s" % (n, zust), alb, hoehe, 0.85)


def moertel(zust):
    a = np.ones((256, 512, 3), np.float32) * np.array((104, 97, 84), np.float32)
    k = rauschen(256, 512, 4, "mo", zust)
    a *= (0.78 + 0.42 * k)[..., None]
    a = mix(a, SCHMUTZ, np.clip(rauschen(256, 512, 40, "mos", zust) - 0.35, 0, 1) * (0.9 if zust == "heil" else 1.5))
    if zust != "heil":
        a = mix(a, ROST, np.clip((rauschen(256, 512, 22, "mor", zust) - 0.68) * 4, 0, 1) * 0.35)
    return material("ls_sturz_moertel_" + zust, a, k * 2, 0.97)


def klinker_sturz(art, w, zust):
    m = Mesh(); rumpf(m, w)
    n = int(round(12 * w)); teil = w / n; fuge = 0.010
    K = klinker_atlas(n, zust); MO = moertel(zust); S = rostmat()
    x0, x1 = -w / 2, w / 2
    r = rng_("stein", w, zust)
    wy = 0.020                                            # Oberkante des Winkels
    # Moertelbett hinter den Steinen
    platte(m, MO, [(x0, wy, 0.495), (x1, wy, 0.495), (x1, H, 0.495), (x0, H, 0.495)], [(0, 1), (2 * w, 1), (2 * w, 0), (0, 0)], (0, 0, 1))
    platte(m, MO, [(x0, H, 0.495), (x1, H, 0.495), (x1, H, 0.5), (x0, H, 0.5)], [(0, 0.05), (2 * w, 0.05), (2 * w, 0), (0, 0)], (0, -1, 0))
    for x, h_ in ((x0, -1), (x1, 1)):
        platte(m, MO, [(x, wy, 0.2), (x, wy, 0.495), (x, H, 0.495), (x, H, 0.2)], [(0, 1), (0.6, 1), (0.6, 0), (0, 0)], (h_, 0, 0))
    halb = {int(n * 0.66)} if zust == "beschaedigt" else set()
    rutsch = {int(n * 0.25), int(n * 0.25) + 1} if zust == "beschaedigt" else set()
    for i in range(n):
        a, b = x0 + i * teil + fuge / 2, x0 + (i + 1) * teil - fuge / 2
        y0, y1 = wy + 0.003, H - 0.006
        z = 0.5 - float(r.uniform(0.0, 0.004))
        dy = 0.0 if i not in rutsch else -(0.014 if i == min(rutsch) else 0.009)
        kipp = float(r.uniform(-0.0015, 0.0015))
        y0, y1 = y0 + dy, y1 + dy
        ua, ub = (i * 96 + 2) / (96 * n), (i * 96 + 94) / (96 * n)
        vf = lambda y: (1 - (y - y0) / (y1 - y0)) * 256 / 640
        unten = y0
        if i in halb:                                    # unteres Drittel weggebrochen
            unten = y0 + 0.085
        c = 0.004
        sL, sR = unten + float(r.uniform(-0.004, 0.012) if i in halb else 0), unten + float(r.uniform(0.0, 0.03) if i in halb else 0)
        platte(m, K, [(a + c, sL + c, z), (b - c, sR + c, z), (b - c + kipp, y1 - c, z), (a + c + kipp, y1 - c, z)],
               [(ua, vf(sL)), (ub, vf(sR)), (ub, vf(y1)), (ua, vf(y1))], (0, 0, 1))
        hinten = 0.486
        for p, q, hint in (((a + c, sL + c), (b - c, sR + c), (0, -1, 0)), ((b - c, sR + c), (b - c + kipp, y1 - c), (1, 0, 0)),
                           ((b - c + kipp, y1 - c), (a + c + kipp, y1 - c), (0, 1, 0)), ((a + c + kipp, y1 - c), (a + c, sL + c), (-1, 0, 0))):
            ox, oy = hint[0] * c, hint[1] * c
            platte(m, K, [(p[0], p[1], z), (q[0], q[1], z), (q[0] + ox, q[1] + oy, z - c), (p[0] + ox, p[1] + oy, z - c)],
                   [(ua, 0.02), (ub, 0.02), (ub, 0.05), (ua, 0.05)], (hint[0], hint[1], 1))
            platte(m, K, [(p[0] + ox, p[1] + oy, z - c), (q[0] + ox, q[1] + oy, z - c), (q[0] + ox, q[1] + oy, hinten), (p[0] + ox, p[1] + oy, hinten)],
                   [(ua, 0.02), (ub, 0.02), (ub, 0.08), (ua, 0.08)], hint)
        # Unterseite (Laibung): sichtbar vom Winkelschenkel bis zur Hintermauerung
        ys = max(dy + wy + 0.003, 0.004)
        uz = lambda zz: (256 + (0.5 - zz) / 0.3 * 384) / 640
        platte(m, K, [(a, ys, 0.385), (b, ys, 0.385), (b, ys, 0.2), (a, ys, 0.2)], [(ua, uz(0.385)), (ub, uz(0.385)), (ub, uz(0.2)), (ua, uz(0.2))], (0, -1, 0))
    platte(m, MO, [(x0, wy + 0.008, 0.385), (x1, wy + 0.008, 0.385), (x1, wy + 0.008, 0.2), (x0, wy + 0.008, 0.2)], [(0, 0), (2 * w, 0), (2 * w, 0.7), (0, 0.7)], (0, -1, 0))
    # Stahlwinkel: sichtbarer Steg vorn, Schenkel unten; beschaedigt haengt er durch
    seg = 8 * w
    durch = {"heil": 0.0, "verwittert": 0.002, "beschaedigt": 0.007}[zust]
    bauch = lambda x: (wy - 0.008) - durch * math.sin(math.pi * (x - x0) / w)
    for k in range(int(seg)):
        a, b = x0 + k * w / seg, x0 + (k + 1) * w / seg
        la, lb = bauch(a), bauch(b)                     # Unterkante
        oa, ob = la + 0.018, lb + 0.018
        u0, u1 = a * 1.0, b * 1.0
        platte(m, S, [(a, la, 0.4995), (b, lb, 0.4995), (b, ob, 0.4995), (a, oa, 0.4995)], [(u0, 0.6), (u1, 0.6), (u1, 0.5), (u0, 0.5)], (0, 0, 1))
        platte(m, S, [(a, oa, 0.4995), (b, ob, 0.4995), (b, ob, 0.495), (a, oa, 0.495)], [(u0, 0.3), (u1, 0.3), (u1, 0.2), (u0, 0.2)], (0, 1, 0))
        platte(m, S, [(a, la, 0.385), (b, lb, 0.385), (b, lb, 0.4995), (a, la, 0.4995)], [(u0, 1.0), (u1, 1.0), (u1, 0.1), (u0, 0.1)], (0, -1, 0))
        platte(m, S, [(a, la, 0.385), (b, lb, 0.385), (b, lb + 0.008, 0.385), (a, la + 0.008, 0.385)], [(u0, 0.4), (u1, 0.4), (u1, 0.35), (u0, 0.35)], (0, 0, -1))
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


if __name__ == "__main__":
    main()
