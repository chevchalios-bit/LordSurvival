"""Eigene PBR-Texturen (Albedo, Normal, ORM) fuer Eigenbau-Bloecke: gerichteter Abrieb, Kratzer, Dreck in Fugen, Rostlaeufer, Fliesen/Klinker/Holz/Beton/Blech.
Keine Wolkenrauschen-Texturen: Strukturen entstehen aus Fugen, Maserung, Kratzern und Verschmutzungsmasken. Kachelbar (1 m). Rueckgabe (albedo_jpg, normal_jpg, orm_jpg)."""
import io
import numpy as np
from PIL import Image, ImageDraw, ImageFilter


def _jpg(a, q=90):
    b = io.BytesIO(); Image.fromarray(np.clip(a, 0, 255).astype(np.uint8)).save(b, "JPEG", quality=q); return b.getvalue()


def _noise(rng, n, scale, tile=True):
    """Weiches Rauschen mit n x n Pixeln; scale = Zellenzahl (hoch = fein)."""
    g = rng.random((scale, scale)).astype(np.float32)
    im = Image.fromarray((g * 255).astype(np.uint8)).resize((n, n), Image.BICUBIC)
    return np.asarray(im, np.float32) / 255.0


def _fbm(rng, n, lo=8, hi=128):
    a = np.zeros((n, n), np.float32); s = lo; amp = 1.0; tot = 0
    while s <= hi:
        a += _noise(rng, n, s) * amp; tot += amp; s *= 2; amp *= 0.55
    return a / tot


def _blur(a, r):
    return np.asarray(Image.fromarray((np.clip(a, 0, 1) * 255).astype(np.uint8)).filter(ImageFilter.GaussianBlur(r)), np.float32) / 255.0


def _normal(h, strength=2.0):
    gx = np.roll(h, -1, 1) - np.roll(h, 1, 1); gy = np.roll(h, -1, 0) - np.roll(h, 1, 0)
    nx, ny = -gx * strength * 8, -gy * strength * 8; nz = np.ones_like(h)
    l = np.sqrt(nx * nx + ny * ny + nz * nz)
    return np.stack([(nx / l * 0.5 + 0.5) * 255, (ny / l * 0.5 + 0.5) * 255, (nz / l * 0.5 + 0.5) * 255], -1)


def _orm(h, rough, metal):
    ao = 1.0 - np.clip((_blur(h, 6) - h) * 6 + 0.0, 0, 0.6)
    return np.stack([ao * 255, np.clip(rough, 0, 1) * 255, np.full_like(h, metal) * 255], -1)


def _scratches(rng, n, cnt, horiz=0.8, length=(0.05, 0.3)):
    im = Image.new("L", (n, n), 0); d = ImageDraw.Draw(im)
    for _ in range(cnt):
        x, y = rng.integers(0, n, 2); l = rng.uniform(*length) * n
        a = rng.normal(0 if rng.random() < horiz else np.pi / 2, 0.08)
        x2, y2 = x + np.cos(a) * l, y + np.sin(a) * l
        d.line([(x, y), (x2, y2)], fill=int(rng.uniform(80, 255)), width=1 if rng.random() < 0.8 else 2)
    return np.asarray(im.filter(ImageFilter.GaussianBlur(0.6)), np.float32) / 255.0


def _runs(rng, n, cnt):
    """Vertikale Dreck-/Rostlaeufer."""
    m = np.zeros((n, n), np.float32)
    for _ in range(cnt):
        x = rng.integers(0, n); w = rng.integers(2, 9); y0 = rng.integers(0, n // 2); l = rng.integers(n // 8, n)
        prof = np.linspace(1, 0, l) ** 1.6 * rng.uniform(0.3, 1.0)
        for k in range(l):
            y = (y0 + k) % n; m[y, (x - w // 2) % n:(x + w // 2 + 1) % n or n] = np.maximum(m[y, (x - w // 2) % n:(x + w // 2 + 1) % n or n], prof[k]) if (x + w // 2 + 1) % n > (x - w // 2) % n else m[y, x % n] 
    return _blur(m, 1.2)


def _gradient_bottom(n, power=2.0):
    return (np.linspace(0, 1, n, dtype=np.float32)[:, None] ** power) * np.ones((1, n), np.float32)


def _speckles(rng, n, p, size=1):
    m = (rng.random((n, n)) < p).astype(np.float32)
    return _blur(m, size) * 3


def lackblech(rgb, n=512, seed=1, wear=0.6, rost=0.4, fugen=0.5, metal=0.5):
    """Lackiertes Stahlblech: Paneele mit Fugen, Kantenabrieb entlang der Fugen, Kratzer, Rostlaeufer unten, Fliegenpunkte."""
    rng = np.random.default_rng(seed); base = np.array(rgb, np.float32)
    h = np.zeros((n, n), np.float32)
    # Grundmaterial: feinkoerniger Orangenhaut-Lack, kein Wolkenrauschen
    fine = _noise(rng, n, n // 3)
    col = np.ones((n, n, 3), np.float32) * base
    col *= (0.96 + 0.08 * fine)[..., None]
    # Paneelfugen (horizontal 2 Teile, vertikal 2) mit Schweiss-/Schraubenreihe
    seams = np.zeros((n, n), np.float32)
    for pos in (0, n // 2):
        seams[(pos - 2) % n:(pos + 3) % n or n, :] = 1 if pos else seams[(pos - 2) % n:(pos + 3) % n or n, :]
    seams[:3, :] = 1; seams[n - 3:, :] = 1; seams[:, :3] = 1; seams[:, n - 3:] = 1; seams[n // 2 - 1:n // 2 + 2, :] = 1; seams[:, n // 2 - 1:n // 2 + 2] = 1
    sm = _blur(seams, 1.5)
    h -= sm * 0.5
    # Kantenabrieb: entlang der Fugen blankes Metall mit Rostansatz, unterbrochen durch Rauschen
    edge = _blur(seams, 5) * (_noise(rng, n, 24) > (1 - wear * 0.9)).astype(np.float32)
    edge = _blur(edge, 1.2)
    metal_col = np.array([150, 148, 142], np.float32); rust_col = np.array([128, 70, 34], np.float32)
    col = col * (1 - edge[..., None]) + metal_col * (edge * 0.6)[..., None] + rust_col * (edge * 0.4)[..., None]
    # Kratzer (hell) und Dellen (Hoehe)
    sc = _scratches(rng, n, int(180 * wear + 30)); col = col * (1 - sc[..., None] * 0.5) + metal_col * (sc * 0.5)[..., None]; h -= sc * 0.15
    # Rostlaeufer + Rostflecken konzentriert unten und an Fugen
    runs = _runs(rng, n, int(40 * rost) + 5) * (0.35 + _gradient_bottom(n, 1.5))
    spots = (_noise(rng, n, n // 5) > 0.9 - rost * 0.06).astype(np.float32) * (0.2 + _gradient_bottom(n, 2.2))
    rustm = np.clip(runs * 0.9 + _blur(spots, 1.0) * 0.9, 0, 1) * rost
    col = col * (1 - rustm[..., None] * 0.85) + rust_col * (rustm * 0.85)[..., None] * (0.8 + 0.4 * fine[..., None])
    # Dreck in Fugen + Staubfilm unten
    dirt = np.clip(_blur(seams, 3) * 1.4 + _gradient_bottom(n, 2.5) * 0.35, 0, 1) * 0.5
    col *= (1 - dirt[..., None] * 0.55)
    # Fliegenpunkte
    sp = _speckles(rng, n, 0.0012, 1); col *= (1 - sp[..., None] * 0.6)
    rough = 0.55 + 0.25 * fine + edge * -0.25 + rustm * 0.35 + dirt * 0.3
    return _jpg(col), _jpg(_normal(h + _blur(fine * 0.05, 0.5), 1.6)), _jpg(_orm(h, rough, metal * (1 - rustm) * (1 - dirt * 0.5)))


def fliesen(rgb, n=512, seed=2, kacheln=10, fuge=(120, 118, 105), schmutz=0.5, risse=0.4, rand_dunkler=True):
    """Wandfliesen: Raster mit Fugen, jede Kachel leicht anders, Glasurrisse, abgeplatzte Ecken, Schmutz in Fugen und unten."""
    rng = np.random.default_rng(seed); k = kacheln; cs = n // k
    col = np.zeros((n, n, 3), np.float32); h = np.zeros((n, n), np.float32); base = np.array(rgb, np.float32)
    for i in range(k):
        for j in range(k):
            t = base * rng.uniform(0.93, 1.05); y0, x0 = i * cs, j * cs
            col[y0:y0 + cs, x0:x0 + cs] = t
            gl = np.linspace(-1, 1, cs); gl = 1 - 0.1 * (gl[None, :] ** 2 + gl[:, None] ** 2)    # Glasurwoelbung
            col[y0:y0 + cs, x0:x0 + cs] *= gl[..., None]; h[y0:y0 + cs, x0:x0 + cs] = gl * 0.2
    g = max(2, cs // 18)
    fm = np.zeros((n, n), np.float32)
    for i in range(k): fm[max(0, i * cs - g // 2):i * cs + g // 2 + 1, :] = 1; fm[:, max(0, i * cs - g // 2):i * cs + g // 2 + 1] = 1
    fm = _blur(fm, 0.8); col = col * (1 - fm[..., None]) + np.array(fuge, np.float32) * fm[..., None]; h -= fm * 0.5
    # Risse (feine dunkle Linien durch einzelne Kacheln)
    cr = _scratches(rng, n, int(60 * risse), horiz=0.5, length=(0.03, 0.12)); col *= (1 - cr[..., None] * 0.5); h -= cr * 0.2
    # abgeplatzte Ecken: kleine dunkle Dreiecke
    ch = Image.new("L", (n, n), 0); d = ImageDraw.Draw(ch)
    for _ in range(int(30 * risse) + 4):
        i, j = rng.integers(0, k, 2); x, y = j * cs + rng.choice([0, cs]), i * cs + rng.choice([0, cs]); r = rng.integers(3, 12)
        d.polygon([(x, y), (x + r * rng.choice([-1, 1]), y), (x, y + r * rng.choice([-1, 1]))], fill=255)
    chm = _blur(np.asarray(ch, np.float32) / 255, 0.7); col = col * (1 - chm[..., None] * 0.6) + np.array([90, 85, 72], np.float32) * (chm * 0.6)[..., None]; h -= chm * 0.3
    # Dreck: Fugen, Laeufer, Bodenzone
    dirt = np.clip(fm * 0.9 + _runs(rng, n, 25) * 0.6 + _gradient_bottom(n, 3) * 0.45, 0, 1) * schmutz
    col *= (1 - dirt[..., None] * 0.5) ; col += dirt[..., None] * np.array([10, 7, 0], np.float32)
    sp = _speckles(rng, n, 0.001, 1); col *= (1 - sp[..., None] * 0.5)
    rough = 0.15 + fm * 0.7 + dirt * 0.4
    return _jpg(col), _jpg(_normal(h, 1.8)), _jpg(_orm(h, rough, 0.0))


def klinker(n=512, seed=3, schmutz=0.5):
    """Klinker im Laeuferverband: Steine mit eigener Farbe, Moertelfugen, Kantenabplatzer, Salzfahnen, Russ."""
    rng = np.random.default_rng(seed); rows = 16; bh = n // rows; bw = bh * 3
    col = np.zeros((n, n, 3), np.float32); h = np.zeros((n, n), np.float32)
    pal = [(128, 52, 38), (110, 42, 32), (140, 62, 44), (98, 40, 34), (150, 78, 52)]
    for r in range(rows):
        off = (bw // 2) * (r % 2); x = -off
        while x < n:
            t = np.array(pal[rng.integers(0, len(pal))], np.float32) * rng.uniform(0.9, 1.08)
            x0, x1 = max(0, x), min(n, x + bw); y0, y1 = r * bh, (r + 1) * bh
            if x1 > x0:
                blk = np.ones((y1 - y0, x1 - x0, 3), np.float32) * t
                blk *= (0.9 + 0.2 * rng.random((y1 - y0, x1 - x0)))[..., None]            # Kornstruktur
                col[y0:y1, x0:x1] = blk; h[y0:y1, x0:x1] = 0.5 + 0.1 * rng.random((y1 - y0, x1 - x0))
            x += bw
    mort = np.zeros((n, n), np.float32)
    for r in range(rows): mort[max(0, r * bh - 2):r * bh + 3, :] = 1
    for r in range(rows):
        off = (bw // 2) * (r % 2); x = -off
        while x < n:
            if 0 <= x < n: mort[r * bh:(r + 1) * bh, max(0, x - 2):x + 3] = 1
            x += bw
    mort = _blur(mort, 0.9); mcol = np.array([150, 144, 130], np.float32)
    col = col * (1 - mort[..., None]) + mcol * mort[..., None]; h -= mort * 0.45
    # Kantenabplatzer entlang der Steinkanten
    ch = (_blur(mort, 3) > 0.35).astype(np.float32) * (_noise(rng, n, 40) > 0.72); chm = _blur(ch, 1.2)
    col = col * (1 - chm[..., None] * 0.5) + np.array([70, 30, 24], np.float32) * (chm * 0.5)[..., None]; h -= chm * 0.15
    salt = np.clip(_runs(rng, n, 18) * 0.9, 0, 1); col = col * (1 - salt[..., None] * 0.3) + np.array([205, 200, 190], np.float32) * (salt * 0.3)[..., None]
    dirt = np.clip(_blur(mort, 4) * 0.8 + _gradient_bottom(n, 3) * 0.5, 0, 1) * schmutz; col *= (1 - dirt[..., None] * 0.55)
    return _jpg(col), _jpg(_normal(h, 2.2)), _jpg(_orm(h, 0.8 + 0.1 * rng.random((n, n)) - mort * 0.1, 0.0))


def holz(rgb, n=512, seed=4, planken=6, abrieb=0.5, lack=True):
    """Holz mit Planken: Maserung (gestreckte Ringe), Aeste, Fugen, Abrieb an Kanten und Griffzonen."""
    rng = np.random.default_rng(seed); base = np.array(rgb, np.float32)
    yy, xx = np.mgrid[0:n, 0:n].astype(np.float32)
    col = np.zeros((n, n, 3), np.float32); h = np.zeros((n, n), np.float32); pw = n // planken
    fm = np.zeros((n, n), np.float32)
    for p in range(planken):
        x0 = p * pw; w = pw
        ph = rng.uniform(0, 100); wob = _noise(rng, n, 6)[:, x0:x0 + w] * 18
        def streak(hh, ww):   # gerade Maserung: in y stark gestreckt, kein Sinus (kein Moire)
            g = rng.random((hh, ww)).astype(np.float32)
            return np.asarray(Image.fromarray((g * 255).astype(np.uint8)).resize((w, n), Image.BICUBIC), np.float32) / 255.0
        rings = 0.6 * streak(3, 14) + 0.4 * streak(5, 40)
        fine = streak(6, 110)
        t = 0.78 + 0.30 * (rings - 0.5) + 0.16 * (fine - 0.5)
        col[:, x0:x0 + w] = base * t[..., None] * rng.uniform(0.9, 1.1) * 1.18; h[:, x0:x0 + w] = 0.5 + 0.08 * rings + 0.04 * fine
        fm[:, x0:x0 + 3] = 1
    # Aeste
    for _ in range(5):
        cx, cy, r = rng.integers(0, n), rng.integers(0, n), rng.integers(10, 26)
        dd = np.sqrt(((xx - cx) / 1.0) ** 2 + ((yy - cy) / 1.7) ** 2); m = np.clip(1 - dd / r, 0, 1) ** 0.5 * (dd < r)
        col *= (1 - m[..., None] * 0.45); h -= m * 0.2
    fm = _blur(fm, 1.0); col *= (1 - fm[..., None] * 0.65); h -= fm * 0.4
    sc = _scratches(rng, n, int(120 * abrieb) + 20, horiz=0.15, length=(0.04, 0.2)); col = col * (1 - sc[..., None] * 0.25) + np.array([190, 160, 120], np.float32) * (sc * 0.25)[..., None]
    wear = _blur((_noise(rng, n, 80)[:, :1] * np.ones((1, n), np.float32) > 0.78).astype(np.float32) * (_noise(rng, n, 10) > 0.6), 0.8) * abrieb * 0.12; col = col * (1 - wear[..., None] * 0.35) + np.array([175, 140, 100], np.float32) * (wear * 0.35)[..., None]
    dirt = np.clip(fm * 0.9 + _gradient_bottom(n, 3) * 0.4 + _runs(rng, n, 10) * 0.3, 0, 1) * 0.5; col *= (1 - dirt[..., None] * 0.5)
    rough = (0.45 if lack else 0.75) + 0.2 * dirt - wear * 0.1
    return _jpg(col), _jpg(_normal(h, 1.5)), _jpg(_orm(h, rough, 0.0))


def beton(rgb=(140, 138, 132), n=512, seed=5, schalung=True, rost=0.5):
    """Sichtbeton: Schalungsbahnen mit Stoessen, Ankerloecher (Konen), Lunker, Rostfahnen, Absandungen. Keine Wolken."""
    rng = np.random.default_rng(seed); base = np.array(rgb, np.float32)
    col = np.ones((n, n, 3), np.float32) * base
    grain = _noise(rng, n, n // 2)  # sehr feines Korn
    col *= (0.93 + 0.12 * grain)[..., None]; h = grain * 0.1
    sh = np.zeros((n, n), np.float32)
    if schalung:
        bw = n // 4
        for i in range(4):
            col[:, i * bw:(i + 1) * bw] *= rng.uniform(0.95, 1.05); sh[:, max(0, i * bw - 1):i * bw + 2] = 1
        for i in range(2): sh[(i * n // 2) % n:(i * n // 2) % n + 2, :] = 1
    sh = _blur(sh, 1.0); col *= (1 - sh[..., None] * 0.35); h -= sh * 0.3
    # Ankerkonen
    for gx in (n // 8, 5 * n // 8):
        for gy in (n // 4, 3 * n // 4):
            yy, xx = np.mgrid[0:n, 0:n]; dd = np.sqrt((xx - gx) ** 2 + (yy - gy) ** 2); m = np.clip(1 - dd / 14, 0, 1)
            col *= (1 - m[..., None] * 0.55); h -= m * 0.35
    # Lunker
    lun = (_noise(rng, n, n // 4) > 0.985).astype(np.float32); lun = _blur(lun, 1.2) * 2; col *= (1 - np.clip(lun, 0, 1)[..., None] * 0.5); h -= lun * 0.2
    rustm = np.clip(_runs(rng, n, 14) * rost * 1.4, 0, 1); col = col * (1 - rustm[..., None] * 0.5) + np.array([120, 72, 40], np.float32) * (rustm * 0.5)[..., None]
    dirt = np.clip(_gradient_bottom(n, 2.2) * 0.5 + _runs(rng, n, 20) * 0.35, 0, 1); col *= (1 - dirt[..., None] * 0.35)
    return _jpg(col), _jpg(_normal(h, 2.0)), _jpg(_orm(h, 0.85 - sh * 0.05, 0.0))


def edelstahl(n=512, seed=6, schmutz=0.5):
    """Gebuerstetes Edelstahl: horizontale Buerstenstriche, Kratzer, Wasserflecken, Fingerabdruecke, Schmutz an der Kante."""
    rng = np.random.default_rng(seed)
    streak = _noise(rng, n, n)[:, :1] * np.ones((1, n), np.float32)                       # Zeilenrauschen -> Buerstenstriche
    streak = 0.5 * streak + 0.5 * _blur(_noise(rng, n, n // 2), 0.6)
    col = np.ones((n, n, 3), np.float32) * np.array([178, 180, 182], np.float32) * (0.9 + 0.2 * streak)[..., None]
    sc = _scratches(rng, n, 140, horiz=0.9); col = col * (1 - sc[..., None] * 0.25) + np.array([225, 225, 225], np.float32) * (sc * 0.25)[..., None]
    sp = (_noise(rng, n, n // 6) > 0.93).astype(np.float32); sp = _blur(sp, 1.2); col *= (1 - sp[..., None] * 0.07)
    dirt = np.clip(_gradient_bottom(n, 3) * 0.3 + _runs(rng, n, 15) * 0.2, 0, 1) * schmutz; col *= (1 - dirt[..., None] * 0.45)
    h = streak * 0.08 - sc * 0.08
    return _jpg(col), _jpg(_normal(h, 1.2)), _jpg(_orm(h, 0.32 + 0.25 * streak + dirt * 0.3, 1.0))


def terrazzo(rgb=(190, 186, 176), n=512, seed=7):
    """Terrazzo/Marmorplatte: Splitt in Bindemittel, polierte Flaeche mit Kratzern und Gebrauchsspuren."""
    rng = np.random.default_rng(seed); base = np.array(rgb, np.float32)
    col = np.ones((n, n, 3), np.float32) * base * (0.97 + 0.05 * _noise(rng, n, n // 3))[..., None]
    yy, xx = np.mgrid[0:n, 0:n].astype(np.float32); h = np.zeros((n, n), np.float32)
    pal = [(70, 70, 72), (150, 90, 70), (210, 205, 195), (100, 110, 100), (60, 50, 50)]
    for _ in range(1400):
        cx, cy, r = rng.integers(0, n, 2).tolist() + [rng.integers(2, 6)]
        dd = np.sqrt((xx - cx) ** 2 + (yy - cy) ** 2 * rng.uniform(0.8, 1.4)); m = (dd < r).astype(np.float32)
        if cx > r and cx < n - r and cy > r and cy < n - r:
            c = np.array(pal[rng.integers(0, len(pal))], np.float32) * rng.uniform(0.8, 1.15)
            sl = (slice(cy - r - 1, cy + r + 2), slice(cx - r - 1, cx + r + 2)); mm = m[sl][..., None]
            col[sl] = col[sl] * (1 - mm) + c * mm
    sc = _scratches(rng, n, 90, horiz=0.5); col = col * (1 - sc[..., None] * 0.1) + np.array([235, 232, 225], np.float32) * (sc * 0.1)[..., None]
    dirt = _runs(rng, n, 10) * 0.12; col *= (1 - dirt[..., None])
    return _jpg(col), _jpg(_normal(h - sc * 0.03, 1.0)), _jpg(_orm(h, 0.35 + dirt, 0.0))
