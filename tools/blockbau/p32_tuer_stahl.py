"""P32 Stahltueren 1x2 als eigene Bloecke im Blockraster (Block-Bauer 2, 16.12.; Planer TK-10 Lagertuer, TKx-10 WC-Tuer, TKx-21 Lieferantentuer,
Werkstatt-Nebentuer; Master v19 Kap. 04d, S23). Der Block ist die Oeffnung (1 x 2 Zellen): Stahl-Eckzarge an den Zellkanten, Blatt 0,90 x 1,95 m
(lichter Durchgang >= 0,80 x 1,875 wie 7 Days), Laibung = Nachbar-Wandbloecke. Alles aus Poly-Haven-CC0-Scans.
Knoten (Spielvertrag): Wurzel <id> mit "<id>-col" (Zarge), Blatt "blatt" mit "blatt-col" am Bandpunkt, Clips open/close (Drehung 90 Grad),
Ruhelage zu. Aufschlag: vorn -> nach aussen, mitte/hinten -> nach innen (Blatt schlaegt nie in die Wand). _zerstoert: Blatt aus den Baendern, statisch.
Varianten: lager (Lueftungsgitter), lieferant (Panikstange innen, Kopfblech), wc (Lueftungsschlitze, Schild), glas (Drahtglas oben), werkstatt (Spion, Schutzblech)
IDs: ls_block_tuer_stahl_<variante>_1x2_<lage>[_zustand]
Aufruf: python p32_tuer_stahl.py <ausgabe> [varianten] [lagen] [zustaende]"""
import zlib
import os, sys, math, json
import numpy as np
os.environ.setdefault("LS_COLNAME", "-col")
from glbbau import Mesh, write_glb
import phmat as PH

OUT = sys.argv[1] if len(sys.argv) > 1 else "/tmp/p32"
def _arg(i, alle): return sys.argv[i].split(",") if len(sys.argv) > i and sys.argv[i] else alle

VARIANTEN = {"lager": (58, 63, 68), "lieferant": (62, 92, 72), "wc": (205, 205, 198), "glas": (58, 82, 118), "werkstatt": (128, 46, 36), "torpaneel": (72, 78, 92)}     # torpaneel = Schlupftuer in Sektionaltor-Optik (WSx-14), eigene ID
LAGEN = {"mitte": 0.0, "vorn": 0.44, "hinten": -0.44}
ZUSTAENDE = ["heil", "verwittert", "beschaedigt", "zerstoert"]
BW, BH, BT = 0.86, 1.95, 0.042        # Blatt (Bandachse 0,085 von der Zellkante: Druecker/Schliesser bleiben beim Oeffnen in der Zelle, Spieltest 2)
ZB, ZT = 0.05, 0.11                   # Zargenbreite (Ansicht), Zargentiefe
ZBL = 0.085                           # Bandseite breiter: Bandachse x = -0,415, Blatt + Druecker (0,082) schwenken bis x >= -0,497


def mats(v, zust):
    verw = zust != "heil"; tint = VARIANTEN[v]
    # Lack = Dielektrikum (Pulverbeschichtung), Metall nur in Rostflecken nicht noetig: metal 0, Rauheit aus dem Scan + Zuschlag
    lack = PH.mat("blue_metal_plate", 2.5, name="ls_tuer_lack_%s%s" % (v, "_alt" if verw else ""), tint=tint, ruhig=0.55 if not verw else 0.15, n=1024, metal=0.0, rough_add=0.18,
                  rost_von="rusty_metal_02" if verw else None, rost=0.2 if zust == "verwittert" else 0.38, rost_fein=4, rost_ton=0.62, dunkel=1.0 if not verw else 0.9)
    zarge = PH.mat("blue_metal_plate", 2.5, name="ls_tuer_zarge%s" % ("_alt" if verw else ""), tint=(70, 72, 74), ruhig=0.5, n=512, metal=0.0, rough_add=0.15,
                   rost_von="rusty_metal_02" if verw else None, rost=0.3, rost_fein=4, rost_ton=0.6)
    return dict(lack=lack, zarge=zarge,
                edel=PH.farbe("ls_beschlag_edelstahl", (168, 170, 168), rough=0.28, metal=1.0),
                schwarz=PH.farbe("ls_kunststoff_schwarz", (22, 22, 22), rough=0.6),
                gummi=PH.farbe("ls_dichtung_schwarz", (16, 16, 16), rough=0.9),
                gitter=PH.mat("rusty_metal_grid" if os.path.exists(os.path.join(PH.ROOT, "rusty_metal_grid_diff_2k.jpg")) else "metal_plate_02", 0.5, name="ls_tuer_gitter", n=256, dunkel=0.6),
                glas=_glas(), rot=PH.farbe("ls_schild_rot", (150, 28, 26), rough=0.5), weiss=PH.farbe("ls_schild_weiss", (228, 228, 222), rough=0.5))


def _glas():
    m = PH.farbe("ls_drahtglas", (52, 60, 60), rough=0.12); m.alpha = 0.7; m.double = True; return m


# ---- Charakter (Lord 16.12. 20:08: auch neue Bloecke mit Gebrauchsspuren und markanten Details) ----
_TX = {}
FONT = "/usr/share/fonts/truetype/dejavu/DejaVuSans-Bold.ttf"
FONT_N = "/usr/share/fonts/truetype/dejavu/DejaVuSans.ttf"


def _tex_mat(name, rgb, alpha=None, rough=0.5, metal=0.0):
    """Eigene Textur (selbst gezeichnet, keine Fremdquelle) als Material; alpha (0/1-Feld) -> PNG mit Alphamaske."""
    import io
    from PIL import Image
    from glbbau import Mat
    h, w = rgb.shape[:2]
    if alpha is not None:
        b = io.BytesIO(); Image.fromarray(np.concatenate([rgb, (alpha[..., None] * 255).astype(np.uint8)], 2), "RGBA").save(b, "PNG"); alb = b.getvalue()
    else:
        alb = PH._jpg(Image.fromarray(rgb), max(w, h), 90)
    nm = np.full((8, 8, 3), (128, 128, 255), np.uint8); o = np.zeros((8, 8, 3), np.uint8); o[..., 0] = 255; o[..., 1] = int(rough * 255); o[..., 2] = int(metal * 255)
    m = Mat(name, "x", custom=(alb, PH._jpg(Image.fromarray(nm), 8, 95), PH._jpg(Image.fromarray(o), 8, 95)), metal=1.0, rough=1.0, alpha="mask" if alpha is not None else None, uv=1.0)
    m.noatlas = True
    return m


def _alterung(a, rng, zust, rand_px=10, innen=True):
    """Emailleschild altern: Vergilbung, Abplatzer am Rand (schwarzblau mit Rostkranz), Schmutzschleier unten."""
    from PIL import Image, ImageFilter
    a = a.astype(np.float32); h, w = a.shape[:2]
    if zust == "heil":
        return np.clip(a * 0.97, 0, 255).astype(np.uint8)
    a *= np.array((0.96, 0.93, 0.84))                                                  # Vergilbung
    n = {"verwittert": 7, "beschaedigt": 12, "zerstoert": 18}[zust]
    yy, xx = np.mgrid[0:h, 0:w]
    for _ in range(n):
        if rng.random() < 0.75 or not innen:                                           # meist am Rand/an Schraubloechern (innen=False: nie ueber Schrift)
            cx = rng.choice([rng.uniform(0, rand_px * 2), rng.uniform(w - rand_px * 2, w), rng.uniform(0, w)])
            cy = rng.uniform(0, h) if cx < rand_px * 2 or cx > w - rand_px * 2 else rng.choice([rng.uniform(0, rand_px * 2), rng.uniform(h - rand_px * 2, h)])
        else:
            cx, cy = rng.uniform(0, w), rng.uniform(0, h)
        r = rng.uniform(4, 13) * w / 512
        rr = np.hypot((xx - cx) / r, (yy - cy) / (r * rng.uniform(0.6, 1.3)))
        kern = rr < 1; kranz = (rr >= 1) & (rr < 1.35)
        a[kern] = np.array((26, 26, 32)) * rng.uniform(0.8, 1.2)
        a[kranz] = a[kranz] * 0.45 + np.array((96, 52, 30)) * 0.55
    sch = np.clip((yy / h - 0.55) / 0.45, 0, 1)[..., None] * 0.28                         # Schmutzschleier zur Unterkante
    a = a * (1 - sch) + np.array((70, 62, 50)) * sch
    return np.clip(a, 0, 255).astype(np.uint8)


def schild_wc(zust, rng):
    """Emailleschild 160 x 200 mm: Frau/Mann-Piktogramm, darunter WC, blauer Rand."""
    k = ("wc", zust)
    if k in _TX: return _TX[k]
    from PIL import Image, ImageDraw, ImageFont
    W, Hh = 400, 500
    im = Image.new("RGB", (W, Hh), (236, 236, 228)); dr = ImageDraw.Draw(im)
    blau = (24, 52, 112)
    dr.rounded_rectangle((6, 6, W - 7, Hh - 7), 28, outline=blau, width=14)
    dr.line((W // 2, 50, W // 2, 300), fill=blau, width=8)                              # Trennstrich
    def figur(cx, rock):
        dr.ellipse((cx - 26, 52, cx + 26, 104), fill=blau)                               # Kopf
        if rock:
            dr.polygon([(cx - 30, 114), (cx + 30, 114), (cx + 58, 232), (cx - 58, 232)], fill=blau)
            dr.rectangle((cx - 22, 232, cx - 8, 296), fill=blau); dr.rectangle((cx + 8, 232, cx + 22, 296), fill=blau)
        else:
            dr.rounded_rectangle((cx - 38, 114, cx + 38, 214), 14, fill=blau)
            dr.rectangle((cx - 30, 210, cx - 6, 296), fill=blau); dr.rectangle((cx + 6, 210, cx + 30, 296), fill=blau)
        for sx in (-1, 1):                                                                # Arme
            dr.rounded_rectangle((cx + sx * 44 - 9, 120, cx + sx * 44 + 9, 206), 8, fill=blau) if not rock else dr.rounded_rectangle((cx + sx * 40 - 8, 116, cx + sx * 40 + 8, 196), 8, fill=blau)
    figur(W // 4 + 8, True); figur(3 * W // 4 - 8, False)
    f = ImageFont.truetype(FONT, 150); t = "WC"
    bb = dr.textbbox((0, 0), t, font=f); dr.text(((W - bb[2] - bb[0]) // 2, 318), t, font=f, fill=blau)
    for (sx, sy) in ((30, 30), (W - 30, 30), (30, Hh - 30), (W - 30, Hh - 30)):         # Schraubloecher
        dr.ellipse((sx - 9, sy - 9, sx + 9, sy + 9), fill=(150, 150, 146), outline=(60, 60, 60), width=3)
    a = _alterung(np.asarray(im), rng, zust, 18)
    _TX[k] = _tex_mat("ls_tuer_schild_wc_%s" % zust, a, rough=0.22)
    return _TX[k]


def schild_liefer(zust, rng):
    """Blechschild 300 x 150 mm: ANLIEFERUNG / Bitte klingeln -> / Mo-Fr 6-10 Uhr (erfundener Hinweis)."""
    k = ("liefer", zust)
    if k in _TX: return _TX[k]
    from PIL import Image, ImageDraw, ImageFont
    W, Hh = 600, 300
    im = Image.new("RGB", (W, Hh), (232, 190, 40)); dr = ImageDraw.Draw(im)
    sw = (24, 24, 22)
    dr.rectangle((0, 0, W - 1, Hh - 1), outline=sw, width=10)
    f1 = ImageFont.truetype(FONT, 66); f2 = ImageFont.truetype(FONT_N, 44); f3 = ImageFont.truetype(FONT_N, 38)
    for t, f, y in (("ANLIEFERUNG", f1, 34), ("Bitte klingeln", f2, 128), ("Mo-Fr 6-10 Uhr", f3, 200)):
        bb = dr.textbbox((0, 0), t, font=f); dr.text(((W - (bb[2] - bb[0])) // 2 - bb[0] - (30 if f is f2 else 0), y), t, font=f, fill=sw)
    dr.polygon([(470, 140), (530, 160), (470, 180)], fill=sw); dr.rectangle((440, 154, 472, 166), fill=sw)   # Pfeil zur Klingel
    for (sx, sy) in ((22, 22), (W - 22, 22), (22, Hh - 22), (W - 22, Hh - 22)):
        dr.ellipse((sx - 7, sy - 7, sx + 7, sy + 7), fill=(140, 140, 136), outline=(50, 50, 50), width=2)
    a = _alterung(np.asarray(im), rng, zust, 14)
    _TX[k] = _tex_mat("ls_tuer_schild_liefer_%s" % zust, a, rough=0.45)
    return _TX[k]


def schild_schlupf(zust, rng):
    """Aufkleber 180 x 90 mm: Warnstreifen + Hinweis, dass das Tor nur bei geschlossener Schlupftuer faehrt."""
    k = ("schlupf", zust)
    if k in _TX: return _TX[k]
    from PIL import Image, ImageDraw, ImageFont
    W, Hh = 480, 240
    im = Image.new("RGB", (W, Hh), (238, 238, 232)); dr = ImageDraw.Draw(im)
    for i in range(-4, 30):                                                        # Warnstreifen oben
        dr.polygon([(i * 32, 0), (i * 32 + 16, 0), (i * 32 + 16 + 40, 52), (i * 32 + 40, 52)], fill=(226, 178, 20))
    dr.rectangle((0, 0, W, 52), outline=None); dr.rectangle((0, 0, W - 1, 52), outline=(20, 20, 20), width=0)
    im2 = Image.new("RGB", (W, 52), (20, 20, 20)); im.paste(Image.composite(im.crop((0, 0, W, 52)), im2, im.crop((0, 0, W, 52)).convert("L").point(lambda q: 255 if q > 100 else 0)), (0, 0))
    f = ImageFont.truetype(FONT, 34); f2 = ImageFont.truetype(FONT_N, 28)
    for t, ff, y in (("ACHTUNG", f, 66), ("Tor nur bei geschlossener", f2, 116), ("Schlupftuer oeffnen!", f2, 156)):
        bb = dr.textbbox((0, 0), t, font=ff); dr.text(((W - (bb[2] - bb[0])) // 2 - bb[0], y), t, font=ff, fill=(20, 20, 20))
    a = _alterung(np.asarray(im), rng, zust, 10)
    _TX[k] = _tex_mat("ls_tuer_schild_schlupf_%s" % zust, a, rough=0.5)
    return _TX[k]


SPUR_GEBIET = (0.004, BW - 0.004, 0.016, 0.012 + BH - 0.004)     # Blattflaeche (x0, x1, y0, y1) der Spurenmaske


def spurmaske(zust, hy, glas, tint=(58, 52, 44)):
    """Gebrauchsspuren als Alphamaske ueber das ganze Blatt: Handabdruecke/Fett um den Druecker, Schuhabrieb und
    Tritte unten mittig, Spritzwassersaum an der Unterkante. heil nur ein Hauch am Druecker."""
    k = ("spur", zust, glas, tuple(tint))
    if k in _TX: return _TX[k]
    from PIL import Image, ImageFilter
    x0, x1, y0, y1 = SPUR_GEBIET; W, Hh = 360, 800
    rng = np.random.default_rng(zlib.crc32(repr(k).encode()))
    yy, xx = np.mgrid[0:Hh, 0:W].astype(np.float32)
    X = x0 + xx / W * (x1 - x0); Y = y1 - yy / Hh * (y1 - y0)
    def rausch(cells, sd):
        r = np.random.default_rng(sd).random(cells).astype(np.float32)
        return np.asarray(Image.fromarray((r * 255).astype(np.uint8)).resize((W, Hh), Image.BICUBIC), np.float32) / 255
    st = {"heil": 0.35, "verwittert": 1.0, "beschaedigt": 1.1, "zerstoert": 1.25}[zust]
    v = np.zeros((Hh, W), np.float32)
    n_hand = int(8 * st) + 2
    for _ in range(n_hand):                                                    # Finger-/Handflaechen um den Druecker und die Schlossseite
        cx = BW - rng.uniform(0.07, 0.24); cy = hy + rng.uniform(-0.18, 0.22)
        rx, ry = rng.uniform(0.012, 0.03), rng.uniform(0.015, 0.045)
        v += rng.uniform(0.5, 1.0) * np.exp(-(((X - cx) / rx) ** 2 + ((Y - cy) / ry) ** 2))
    v += 0.5 * st * np.exp(-(((X - (BW - 0.03)) / 0.04) ** 2)) * np.exp(-(((Y - hy) / 0.45) ** 2))   # Kante an der Schlossseite (Aufdruecken)
    if st > 0.5:
        for _ in range(int(7 * st)):                                           # Schuhabrieb/Tritte unten
            cx = rng.uniform(0.2, BW - 0.2); cy = rng.uniform(0.05, 0.32)
            v += rng.uniform(0.6, 1.1) * np.exp(-(((X - cx) / rng.uniform(0.04, 0.09)) ** 2 + ((Y - cy) / rng.uniform(0.012, 0.03)) ** 2))
        v += np.clip((0.06 + 0.12 * st * (0.5 + rausch((6, 30), 3)) - Y) / 0.06, 0, 1.4)   # Spritzwassersaum
    v *= 0.45 + 0.9 * rausch((40, 90), 7)
    alpha = (v > 0.35 + 0.6 * np.random.default_rng(17).random((Hh, W))).astype(np.float32)     # gestreut: Fett-/Fingerschleier statt Farbflaeche
    if glas:
        alpha[(X > 0.2) & (X < BW - 0.2) & (Y > 0.012 + 1.15) & (Y < 0.012 + 1.75)] = 0
    ton = (0.5 * np.array(tint, np.float32) + 0.5 * np.array((58, 52, 44), np.float32))[None, None] * (0.75 + 0.35 * rausch((60, 130), 13))[..., None]
    _TX[k] = _tex_mat("ls_tuer_spuren_%s%s_%d_%d_%d" % ((zust, "_g" if glas else "") + tuple(tint)), np.clip(ton, 0, 255).astype(np.uint8), alpha=alpha, rough=0.85)
    return _TX[k]


def streifen(B, mat, x0, x1, yy, hh, side, d, hoch, nx=96):
    """Waagerechte Rippe (hoch > 0) bzw. Fugenband (hoch <= 0: nur Farbband knapp ueber dem Blech), folgt den Dellen durchgehend."""
    xs = np.linspace(x0, x1, nx + 1); h = max(hoch, 0.0006)
    z = lambda x, y, o: side * (BT / 2 + o) + d(x, y)
    oben = [[(x, yy + hh, z(x, yy + hh, h)) for x in xs], [(x, yy, z(x, yy, h)) for x in xs]]
    B.gitter(mat, oben, [[(x * 2, 0.0) for x in xs], [(x * 2, hh * 2) for x in xs]], hint=np.array([0, 0, side * 1.0]))
    if hoch > 0:
        for yk, sg in ((yy + hh, 1), (yy, -1)):
            P = [[(x, yk, z(x, yk, h)) for x in xs], [(x, yk, z(x, yk, -0.0005)) for x in xs]]
            B.gitter(mat, P, [[(x * 2, 0.0) for x in xs], [(x * 2, 0.004) for x in xs]], hint=np.array([0, sg * 1.0, 0]))


def flaeche(B, mat, x0, x1, y0, y1, side, d, off, nx, ny, spiegel=False):
    """Aufgelegte Flaeche (Schild, Spurenmaske), folgt den Dellen d(x,y), UV 0..1 ueber das Rechteck."""
    xs = np.linspace(x0, x1, nx + 1); ys = np.linspace(y1, y0, ny + 1)
    P = [[(x, y, side * (BT / 2 + off) + d(x, y)) for x in xs] for y in ys]
    UV = [[(((x1 - x) if spiegel else (x - x0)) / (x1 - x0), (y1 - y) / (y1 - y0)) for x in xs] for y in ys]
    B.gitter(mat, P, UV, hint=np.array([0, 0, side * 1.0]))


def blatt_bauen(B, m, v, zust, rng, auf):
    """Blatt in lokalen Koordinaten: Band bei x=0, Blatt bis x=BW, y 0..BH (Unterkante 0,01 ueber Boden), z -BT/2..BT/2.
    auf = +1: Bedienseite/Schliesser auf +z gesehen ... Griffe beidseitig."""
    y0 = 0.012
    d = (lambda x, y: 0.0)
    if zust in ("beschaedigt", "zerstoert"):
        cx, cy = rng.uniform(0.35, 0.65), rng.uniform(0.6, 1.2); tief = 0.028 if zust == "beschaedigt" else 0.06
        ka = rng.uniform(0.4, 1.1)
        def d(x, y):
            r = math.hypot((x - cx) / 0.30, (y - cy) / 0.38)
            kegel = -tief * max(0.0, 1 - r) ** 1.5                                              # Tritt-/Stossdelle, spitz
            lx = (x - cx) * math.cos(ka) + (y - cy) * math.sin(ka)
            knick = -0.35 * tief * math.exp(-abs(lx) / 0.025) * max(0.0, 1 - r / 1.6)              # Knickfalte durch die Delle
            ecke = (0.05 if zust == "beschaedigt" else 0.11) * max(0.0, 1 - math.hypot((x - BW) / 0.3, (y - y0) / 0.35)) ** 2   # Schlossecke aufgebogen
            return kegel + knick + ecke
    # Blattkoerper: bei Dellen glattes Raster mit geteilten Punkten (Mesh.gitter), sonst Vierecke (Glasausschnitt)
    loch = (0.2, BW - 0.2, y0 + 1.15, y0 + 1.75) if v == "glas" else None
    if zust in ("beschaedigt", "zerstoert") and loch is None:
        nx, ny = 24, 48
        xs = np.linspace(0.004, BW - 0.004, nx + 1); ys = np.linspace(y0 + 0.004, y0 + BH - 0.004, ny + 1)
        for side in (1, -1):
            P = [[(x, y, side * BT / 2 + d(x, y)) for x in xs] for y in ys]
            UV = [[(x * m["lack"].uv * (side), -y * m["lack"].uv) for x in xs] for y in ys]
            B.gitter(m["lack"], P, UV, hint=np.array([0, 0, side * 1.0]))
    else:
        for side in (1, -1):
            z = side * BT / 2
            a, b, c, e = 0.004, BW - 0.004, y0 + 0.004, y0 + BH - 0.004
            cells = [(a, b, c, e)]
            if loch:
                lx0, lx1, ly0, ly1 = loch
                cells = [(a, b, c, ly0), (a, b, ly1, e), (a, lx0, ly0, ly1), (lx1, b, ly0, ly1)]
            for (a_, b_, c_, e_) in cells:
                pts = [np.array([a_, c_, z + d(a_, c_)]), np.array([b_, c_, z + d(b_, c_)]), np.array([b_, e_, z + d(b_, e_)]), np.array([a_, e_, z + d(a_, e_)])]
                B.quad(m["lack"], *pts, hint=np.array([0, 0, side * 1.0]))
    for (a, b, c, e) in ((0, 0.004, y0, y0 + BH), (BW - 0.004, BW, y0, y0 + BH), (0, BW, y0, y0 + 0.004), (0, BW, y0 + BH - 0.004, y0 + BH)):
        B.box(m["lack"], a, b, c, e, -BT / 2 + d(a, c), BT / 2 + d(a, c), ch=0.0015, col=False)
    B.cols.append(("box", (0.0, BW, y0, y0 + BH, -BT / 2, BT / 2)))
    # Baender (3), Drueckergarnitur beidseitig, Schloss
    for yb_ in (0.25, 1.05, 1.80):
        B.tube(m["edel"], (-0.012, y0 + yb_, 0.0), (-0.012, y0 + yb_ + 0.13, 0.0), 0.011, segs=12, col=False)
    hy = y0 + 1.05
    for s in (1, -1):
        zz = s * BT / 2
        B.box(m["edel"], BW - 0.105, BW - 0.06, hy - 0.13, hy + 0.13, zz if s > 0 else zz - 0.008, zz + 0.008 if s > 0 else zz, ch=0.003, col=False)   # Langschild
        B.tube(m["edel"], (BW - 0.083, hy + 0.05, zz), (BW - 0.083, hy + 0.05, zz + s * 0.055), 0.0095, segs=10, col=False)
        B.tube(m["edel"], (BW - 0.083, hy + 0.05, zz + s * 0.055), (BW - 0.23, hy + 0.05, zz + s * 0.06), 0.0095, segs=10, col=False)              # Druecker
        B.tube(m["schwarz"], (BW - 0.083, hy - 0.07, zz), (BW - 0.083, hy - 0.07, zz + s * 0.011), 0.0085, segs=10, col=False)                 # Zylinder
    # Schliesser oben innen (-z)
    B.box(m["edel"], 0.08, 0.38, y0 + BH - 0.12, y0 + BH - 0.06, -BT / 2 - 0.05, -BT / 2, ch=0.006, col=False)
    # Variantenteile
    if v == "lager" or v == "wc":
        gy0 = y0 + 0.12; gy1 = gy0 + (0.32 if v == "lager" else 0.18)
        for s in (1, -1):
            zz = s * (BT / 2 + 0.002)
            B.box(m["zarge"], 0.2, BW - 0.2, gy0, gy1, zz - 0.002, zz + 0.002, ch=0.001, col=False)
            for k in range(int((gy1 - gy0) / 0.025)):
                yy = gy0 + 0.012 + k * 0.025
                B.box(m["schwarz"], 0.23, BW - 0.23, yy, yy + 0.011, zz + s * 0.002 - 0.0015, zz + s * 0.002 + 0.0015, ch=0.0, col=False)
    if v == "wc":
        flaeche(B, schild_wc(zust, rng), BW / 2 - 0.08, BW / 2 + 0.08, y0 + 1.40, y0 + 1.60, 1, d, 0.0025, 6, 8)     # Emailleschild
        for s in (1, -1):                                                                                             # Besetzt-Anzeige ueber dem Zylinder / Drehknauf innen
            zz = s * BT / 2
            B.tube(m["edel"], (BW - 0.083, hy - 0.16, zz), (BW - 0.083, hy - 0.16, zz + s * 0.006), 0.024, segs=16, col=False)
            if s > 0:
                B.box(m["rot"], BW - 0.098, BW - 0.068, hy - 0.168, hy - 0.152, zz + 0.006, zz + 0.0075, ch=0.0, col=False)
            else:
                B.box(m["edel"], BW - 0.09, BW - 0.076, hy - 0.185, hy - 0.135, zz - 0.022, zz - 0.006, ch=0.004, col=False)
        B.box(m["edel"], 0.02, BW - 0.02, y0 + 0.012, y0 + 0.25, BT / 2, BT / 2 + 0.0015, ch=0.0, col=False)        # Trittblech
    if v == "lieferant":
        B.box(m["edel"], 0.12, BW - 0.06, y0 + 0.98, y0 + 1.02, -BT / 2 - 0.058, -BT / 2 - 0.028, ch=0.006, col=False)                     # Panikstange innen (flach: bleibt beim Oeffnen in der Zelle)
        for px in (0.12, BW - 0.12):
            B.box(m["schwarz"], px, px + 0.03, y0 + 0.95, y0 + 1.05, -BT / 2 - 0.032, -BT / 2, ch=0.004, col=False)
        B.box(m["edel"], 0.02, BW - 0.02, y0 + 0.012, y0 + 0.30, BT / 2, BT / 2 + 0.0015, ch=0.0, col=False)                                 # Trittschutz
        flaeche(B, schild_liefer(zust, rng), BW / 2 - 0.15, BW / 2 + 0.15, y0 + 1.30, y0 + 1.45, 1, d, 0.0025, 8, 4)   # Hinweisschild
        B.tube(m["edel"], (BW / 2, y0 + 1.58, -BT / 2), (BW / 2, y0 + 1.58, BT / 2 + 0.004), 0.011, segs=10, col=False)                        # Spion
    if v == "glas":
        lx0, lx1, ly0, ly1 = loch
        B.quad(m["glas"], (lx0, ly0, 0), (lx1, ly0, 0), (lx1, ly1, 0), (lx0, ly1, 0), hint=np.array([0, 0, 1.0]))
        for s in (1, -1):
            zz = s * BT / 2
            for (a, b, c, e) in ((lx0 - 0.03, lx1 + 0.03, ly0 - 0.03, ly0), (lx0 - 0.03, lx1 + 0.03, ly1, ly1 + 0.03), (lx0 - 0.03, lx0, ly0, ly1), (lx1, lx1 + 0.03, ly0, ly1)):
                B.box(m["zarge"], a, b, c, e, zz - 0.006 if s > 0 else zz - 0.006, zz + 0.006, ch=0.002, col=False)
        for k in range(1, 12):                       # Drahtnetz (Punktschweissgitter 12,5 mm angedeutet als Linien)
            xx = lx0 + k * (lx1 - lx0) / 12; B.box(m["schwarz"], xx - 0.0006, xx + 0.0006, ly0, ly1, -0.0005, 0.0005, ch=0.0, col=False)
    if v == "torpaneel":                                                   # Sektionaltor-Optik: Paneelfugen alle 0,49 m, je Paneel zwei Sicken; Rippen folgen den Dellen
        for side in (1, -1):
            zz = side * BT / 2
            xs_ = np.linspace(0.006, BW - 0.006, 19)
            for k in range(4):
                yb = y0 + 0.02 + k * 0.49
                fugen = [(yb, 0.008, m["gummi"], -0.0004)] if k else []
                for (yy, hh, mat, dz0) in fugen + [(yb + 0.163, 0.014, m["lack"], 0.0032), (yb + 0.326, 0.014, m["lack"], 0.0032)]:
                    if yy + hh > y0 + BH - 0.01: continue
                    streifen(B, mat, 0.006, BW - 0.006, yy, hh, side, d, dz0)
        flaeche(B, schild_schlupf(zust, rng), BW / 2 - 0.09, BW / 2 + 0.09, y0 + 1.47, y0 + 1.56, 1, d, 0.0042, 6, 3)
    if v == "werkstatt":
        B.tube(m["edel"], (BW / 2, y0 + 1.55, -BT / 2), (BW / 2, y0 + 1.55, BT / 2 + 0.004), 0.011, segs=10, col=False)                        # Spion
        B.box(m["edel"], 0.02, BW - 0.02, y0 + 0.012, y0 + 0.40, BT / 2, BT / 2 + 0.0015, ch=0.0, col=False)
    if not (loch and zust in ("beschaedigt", "zerstoert")):
        x0_, x1_, sy0, sy1 = SPUR_GEBIET
        for s in (1, -1):
            flaeche(B, spurmaske(zust, hy, loch is not None, tuple(int(c * 0.8) for c in VARIANTEN[v])), x0_, x1_, sy0, sy1, s, d, 0.0019, 24, 48)


def zarge(M, m, zc):
    """Stahl-Eckzarge an den Zellkanten (Spiegel 50 mm, Falz, Dichtung), Bodeneinstand ohne Schwelle."""
    x0, x1, yt = -0.5, 0.5, 2.0
    for (a, b, c, e) in ((x0, x0 + ZBL, 0.0, yt), (x1 - ZB, x1, 0.0, yt), (x0, x1, yt - ZB, yt)):
        M.box(m["zarge"], a, b, c, e, zc - ZT / 2, zc + ZT / 2, ch=0.0025)
    for (a, b, c, e) in ((x0 + ZBL, x0 + ZBL + 0.004, 0.0, yt - ZB), (x1 - ZB - 0.004, x1 - ZB, 0.0, yt - ZB), (x0 + ZBL, x1 - ZB, yt - ZB - 0.004, yt - ZB)):
        M.box(m["gummi"], a, b, c, e, zc - 0.012, zc + 0.012, ch=0.001, col=False)


def baue(v, lage, zust, out):
    zc = LAGEN[lage]
    nm = ("ls_block_tor_nebentuer_in_tor_1x2_%s%s" if v == "torpaneel" else "ls_block_tuer_stahl_" + v + "_1x2_%s%s") % (lage, "" if zust == "heil" else "_" + zust)
    rng = np.random.default_rng(zlib.crc32(repr((v, lage, zust)).encode()))
    m = mats(v, zust); R = Mesh(); B = Mesh()
    zarge(R, m, zc)
    if v == "lieferant":                                                  # Klingeltaster am Schlosspfosten, Aussenseite
        R.box(m["schwarz"], 0.455, 0.495, 1.30, 1.38, zc + ZT / 2, zc + ZT / 2 + 0.014, ch=0.004, col=False)
        R.tube(m["weiss"], (0.475, 1.335, zc + ZT / 2 + 0.014), (0.475, 1.335, zc + ZT / 2 + 0.019), 0.009, segs=12, col=False)
    auf = 1 if lage == "vorn" else -1          # Aufschlagrichtung: vorn nach aussen (+z), sonst nach innen
    blatt_bauen(B, m, v, zust, rng, auf)
    hx = -0.5 + ZBL                             # Bandachse
    extras = dict(block_masse=[1, 2, 1], lage=lage, zustand=zust, variante=v, oeffnung_licht=[round(1 - ZB - ZBL - BT, 3), round(2 - ZB, 3)], aufschlag="aussen" if auf > 0 else "innen",
                  quellen=["Poly Haven CC0: blue_metal_plate, rusty_metal_02, rusty_metal_grid/metal_plate_02"])
    if zust == "zerstoert":
        mk = ({}, 0)                                                  # alles am Blatt
        dz_ = -1 if zc >= 0 else 1                                    # eingetreten: Blatt zur Seite mit Platz, oberes Band ausgerissen, verkantet (bleibt in der Zelle, Lord 16.12. 14:07)
        oa = -dz_ * min(math.radians(rng.uniform(18, 32)), math.asin(min(0.95, (0.46 + abs(zc)) / BW)))
        sack = math.radians(rng.uniform(2.0, 3.5))
        Ry = np.array([[math.cos(oa), 0, math.sin(oa)], [0, 1, 0], [-math.sin(oa), 0, math.cos(oa)]])
        Rz = np.array([[math.cos(-sack), -math.sin(-sack), 0], [math.sin(-sack), math.cos(-sack), 0], [0, 0, 1]])   # Schlossseite sackt nach unten
        B.xform(mk, Ry @ Rz, (hx, 0.0, zc))
        P_ = np.array([pp for d_ in B.prims.values() for pp in d_["P"]])
        B.xform(mk, None, (min(0.0, 0.49 - P_[:, 0].max()) + max(0.0, -0.49 - P_[:, 0].min()), -P_[:, 1].min() + 0.002,
                           min(0.0, 0.49 - P_[:, 2].max()) + max(0.0, -0.49 - P_[:, 2].min())))
        R.prims.update({k: v_ for k, v_ in B.prims.items() if k not in R.prims})
        for k, v_ in B.prims.items():
            if R.prims[k] is not v_:
                o = len(R.prims[k]["P"])
                for key in ("P", "N", "T", "C", "S"): R.prims[k].setdefault(key, []).extend(v_.get(key, []))
                R.prims[k]["I"].extend([i + o for i in v_["I"]])
        R.cols.extend(B.cols)
        return write_glb(os.path.join(out, nm + ".glb"), nm, R, extras=dict(extras, funktion="statisch", clips=[]))
    T = 1.1
    ks = [0.0, 0.25, 0.5, 0.75, 1.0]
    ang = [auf * -math.pi / 2 * (1 - math.cos(math.pi * k)) / 2 for k in ks]       # sanft an- und auslaufend
    q = [(0.0, math.sin(a / 2), 0.0, math.cos(a / 2)) for a in ang]
    anims = [dict(name="open", node="blatt", path="rotation", times=[k * T for k in ks], values=q),
             dict(name="close", node="blatt", path="rotation", times=[k * T for k in ks], values=q[::-1])]
    return write_glb(os.path.join(out, nm + ".glb"), nm, R, parts={"blatt": B}, part_t={"blatt": [hx, 0.0, zc]}, anims=anims,
                     extras=dict(extras, funktion="animiert", clips=["open", "close"], ruhelage="zu", dauer_s=T))


if __name__ == "__main__":
    vs = _arg(2, list(VARIANTEN)); ls = _arg(3, list(LAGEN)); zs = _arg(4, ZUSTAENDE); log = []
    for v in vs:
        for l in ls:
            for z in zs:
                r = baue(v, l, z, OUT); log.append(r)
                print(r["name"], r["dreiecke"], "Dreiecke", round(r["bytes"] / 1e6, 2), "MB", flush=True)
    os.makedirs(OUT, exist_ok=True); json.dump(log, open(os.path.join(OUT, "p32_log.json"), "w"), indent=1)
