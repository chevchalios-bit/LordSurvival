"""P87 Kuehlraumtuer 2x2 alt (Remaster, Block-Bauer 2, 18.12.; Master v19 Kap. 04c/04d).
Merkmalliste Original ls_block_kuehlraum_tuer_2x2 (+ _offen, p7_familien.kuehlraum_tuer):
- Form: EIN breites Drehblatt (1,8 x 2,0) fast ueber die ganze 2er-Zelle, dicke Isotuer, schmale dunkle Zarge links/rechts/oben.
- Farbe: hell grau-weisses Blatt mit vielen grau-braunen Schmutzflecken (Charakter), dunkle anthrazit Zarge.
- Details: schwarzer T-Hebelverschluss rechts auf Griffhoehe, dunkle Dichtung unten.
- _offen: Blatt aufgeschwenkt (statisch).
Remaster: gleiche Bauart (Drehblatt, Band links), echte Kuehlraumtuer-Details: Stufenfalz mit umlaufender Dichtung, 3 schwere Baender,
Hebelverschluss mit Gehaeuse, Notoeffner innen (rot), Edelstahl-Trittblech, Schild "Kuehlraum". Texturen: Zarge Original-CC0
ls_stahl_anthrazit, Beschlaege ls_chrom_matt (aus altem GLB, alt_texturen_cc0); Blatt = weisser Lack auf CC0 metal_plate_02 (Original war
Putzscan amt_fassadenputz_hellgrau, kein Kuehlraum-Material) + Schmutzflecken wie alt als RGBA-Aufleger.
IDs: alt ls_block_kuehlraum_tuer_2x2 (= mitte heil, animiert), ls_block_kuehlraum_tuer_2x2_offen (statisch); neu
ls_block_kuehlraum_tuer_2x2_<mitte|vorn|hinten>[_verwittert|_beschaedigt|_zerstoert].
Zerstoert: oberes Band ausgerissen, Blatt abgesackt und verkantet, bleibt in der Zelle (Lord 16.12. 14:07).
Aufruf: python p87_kuehlraumtuer_alt.py <ausgabe>"""
import os, sys, math, zlib, io
import numpy as np
os.environ.setdefault("LS_COLNAME", "-col")
from glbbau import Mesh, write_glb, Mat
import phmat as PH

OUT = sys.argv[1] if len(sys.argv) > 1 else "/tmp/p87"
LAGEN = {"mitte": 0.0, "vorn": 0.36, "hinten": -0.36}
ZUST = ["heil", "verwittert", "beschaedigt", "zerstoert"]
H = 2.0
ZB = 0.075                    # Zargenbreite
ZT = 0.16                     # Zargentiefe
FT = 0.10                     # Blattdicke (Isotuer)
X0, X1 = -1.0 + ZB, 1.0 - ZB  # lichte Oeffnung
BW = X1 - X0 - 0.01           # Blattbreite
Y0, Y1 = 0.012, H - ZB - 0.005
_A = {}
DELLE = (1.30, 0.84)          # Dellenmitte im Blatt (x ab Band, y)


def mats(zust):
    st = ZUST.index(zust)
    verw = st > 0
    return dict(
        blatt=blatt_mat(st),
        zarge=PH.mat("ls_stahl_anthrazit", 1.0, name="ls_kr_zarge_%d" % min(st, 2), n=512, metal=0.9, ausschnitt=(0.2, 0.2, 0.8, 0.8),
                     **(dict(rost_von="rusty_metal_02", rost=0.25 + 0.1 * st, rost_fein=2, rost_ton=0.5, rough_add=0.2) if verw else {})),
        chrom=PH.mat("ls_chrom_matt", 1.0, name="ls_kr_chrom_%d" % min(st, 2), n=256, metal=0.7, dunkel=1.5, rough_add=0.08 * st),
        tritt=tritt_mat(st),
        hebel=PH.farbe("ls_kr_hebel", (20, 20, 21), rough=0.45, metal=0.3),
        gummi=PH.farbe("ls_kr_dichtung", (18, 18, 18), rough=0.85),
        rot=PH.farbe("ls_kr_notoeffner", (150, 22, 18), rough=0.4),
        spuren=spuren_mat(zust))


_B = {}


def _rausch(rng, N, g):
    from PIL import Image
    return np.asarray(Image.fromarray((rng.random((g, g)) * 255).astype(np.uint8)).resize((N, N), Image.BICUBIC), np.float32) / 255 - 0.5


def _png(a):
    from PIL import Image
    b = io.BytesIO(); Image.fromarray(np.clip(a, 0, 255).astype(np.uint8)).save(b, "PNG"); return b.getvalue()


def _hoehe_normal(h, k):
    gy, gx = np.gradient(h); n = np.dstack([-gx * k, -gy * k, np.ones_like(h)]); n /= np.linalg.norm(n, axis=2, keepdims=True)
    return (n * 0.5 + 0.5) * 255


def blatt_mat(st):
    """Gebrochenes Grauweiss mit feiner Struktur (Orangenhaut-Lack auf Isopaneel, Pruefstelle 18.12.: nicht reinweiss/glatt),
    leichte Wolken; UV deckt das ganze Blatt einmal ab (keine Kachelfugen)."""
    if st in _B: return _B[st]
    rng = np.random.default_rng(870 + st); N = 1024
    wolke = _rausch(rng, N, 6) * 0.6 + _rausch(rng, N, 20) * 0.4
    korn = _rausch(rng, N, 360) * 0.6 + _rausch(rng, N, 160) * 0.4
    base = np.array([206, 206, 199], np.float32) - np.array([6, 8, 14], np.float32) * st
    a = base[None, None, :] * (1 + 0.07 * wolke[..., None] + 0.05 * korn[..., None])
    nm = _hoehe_normal(korn * 1.0 + wolke * 0.2, 2.6)
    orm = np.dstack([np.full((N, N), 255.0), np.clip(150 + 40 * korn + 20 * st, 0, 255), np.full((N, N), 10.0)])
    g = Mat("ls_kr_blatt_%d" % st, "x", custom=(_png(a), _png(nm), _png(orm)), metal=1.0, rough=1.0, uv=1.0); g.noatlas = True
    _B[st] = g; return g


def tritt_mat(st):
    """Edelstahl-Trittblech hell gebuerstet, Kratzer und Schuhabrieb (Pruefstelle 18.12.)."""
    key = ("t", st)
    if key in _B: return _B[key]
    from PIL import Image, ImageDraw, ImageFilter
    rng = np.random.default_rng(880 + st); W, Hh = 1024, 128
    gb = _rausch(rng, 1024, 512)[:Hh, :] * 0.5 + np.repeat(_rausch(rng, 1024, 600)[:1, :], Hh, 0) * 0.8     # Buerststrich waagerecht
    a = np.dstack([np.full((Hh, W), 178.0 - 8 * st)] * 3) * (1 + 0.06 * gb[..., None])
    im = Image.fromarray(np.clip(a, 0, 255).astype(np.uint8)).convert("RGBA"); d = ImageDraw.Draw(im)
    for _ in range(40 + 30 * st):                     # Kratzer hell/dunkel
        x = rng.uniform(0, W); y = rng.uniform(0, Hh); L = rng.uniform(15, 120); c = (218, 218, 215, 150) if rng.random() < 0.8 else (120, 118, 114, 90)
        d.line((x, y, x + L, y + rng.normal(0, 4)), fill=c, width=1)
    lay = Image.new("RGBA", (W, Hh), (0, 0, 0, 0)); dl = ImageDraw.Draw(lay)
    for _ in range(5 + 3 * st):                      # Schuhabrieb (dunkle Gummistreifen)
        x = rng.uniform(0, W); y = rng.uniform(Hh * 0.35, Hh); dl.ellipse((x - rng.uniform(15, 40), y - 5, x + rng.uniform(15, 40), y + 5), fill=(50, 48, 46, int(rng.uniform(40, 90))))
    im = Image.alpha_composite(im, lay.filter(ImageFilter.GaussianBlur(2.5)))
    nm = np.dstack([np.full((Hh, W), 128.0), 128 + 10 * gb, np.full((Hh, W), 255.0)])
    orm = np.dstack([np.full((Hh, W), 255.0), np.clip(85 + 40 * gb + 15 * st, 0, 255), np.full((Hh, W), 235.0)])
    g = Mat("ls_kr_tritt_%d" % st, "x", custom=(_png(np.asarray(im.convert("RGB"), np.float32)), _png(nm), _png(orm)), metal=1.0, rough=1.0, uv=1.0); g.noatlas = True
    _B[key] = g; return g


def spuren_mat(zust):
    """Schmutz wie alt (viele weiche grau-braune Flecken), Griffhof, Fuss-/Schuhspuren, Schild "Kuehlraum"; ab verwittert vergilbt,
    Rostlaeufer unter den Baendern, Kratzer. UV: u 0..1 ueber BW von der Bandseite, v 0 oben."""
    if zust in _A: return _A[zust]
    from PIL import Image, ImageDraw, ImageFilter, ImageFont
    st = {"heil": 0.8, "verwittert": 1.3, "beschaedigt": 1.4, "zerstoert": 1.6}[zust]
    rng = np.random.default_rng(zlib.crc32(("kr" + zust).encode()))
    W, Hh = 900, 1000; im = Image.new("RGBA", (W, Hh), (0, 0, 0, 0))
    q = 4; lay = Image.new("RGBA", (W // q, Hh // q), (0, 0, 0, 0)); d = ImageDraw.Draw(lay)
    for _ in range(int(26 * st * (1.0 if zust == "heil" else 1.7))):   # Fleckengruppen wie alt (Schimmel-/Schmutzcharakter): Hof + viele Tupfer, braun-grau, unscharf
        x, y = rng.uniform(0, W // q), rng.uniform(0, Hh // q); r = rng.uniform(3, 9) * (1 + 0.3 * (st - 0.8))
        d.ellipse((x - r * 1.3, y - r, x + r * 1.3, y + r), fill=(120, 108, 84, int(rng.uniform(25, 45))))
        for _k in range(int(rng.integers(6, 16))):
            cx, cy = x + rng.normal(0, r * 0.6), y + rng.normal(0, r * 0.6); rr = rng.uniform(0.6, 2.2)
            d.polygon([(cx + math.cos(t) * rr * rng.uniform(0.5, 1.5), cy + math.sin(t) * rr * rng.uniform(0.5, 1.5)) for t in np.linspace(0, 6.28, 7, endpoint=False)],
                      fill=(int(rng.uniform(90, 120)), int(rng.uniform(80, 98)), int(rng.uniform(60, 76)), int(rng.uniform(80, 150))))
    for _ in range(int(6 * st)):                      # senkrechte Schlieren (abgelaufenes Wischwasser)
        x = rng.uniform(0, W // q); y = rng.uniform(0, Hh // q * 0.6); L = rng.uniform(20, 70)
        d.line((x, y, x + rng.normal(0, 1.5), y + L * 0.4), fill=(110, 100, 84, 22), width=1)
    yg = int((1 - (1.08 - Y0) / (Y1 - Y0)) * Hh // q)   # Griffhof rechts (Hebel bei u ~0,93, y 1,08)
    for _ in range(int(16 * st)):
        cx, cy = rng.normal(0.9 * W // q, 10), rng.normal(yg, 14); rr = rng.uniform(3, 9)
        d.ellipse((cx - rr, cy - rr, cx + rr, cy + rr), fill=(70, 64, 54, int(rng.uniform(40, 80))))
    for _ in range(int(14 * st)):                     # Fuss-/Wagenspuren unten (ueber dem Trittblech)
        cx, cy = rng.uniform(0.1, 0.9) * W // q, Hh // q * rng.uniform(0.80, 0.86); rr = rng.uniform(3, 8)
        d.ellipse((cx - rr * 1.6, cy - rr * 0.6, cx + rr * 1.6, cy + rr * 0.6), fill=(46, 42, 38, int(rng.uniform(50, 110))))
    lay = lay.filter(ImageFilter.GaussianBlur(0.9)).resize((W, Hh), Image.BICUBIC); im = Image.alpha_composite(im, lay)
    if zust != "heil":                                # vergilbt + Rostlaeufer unter den Baendern
        gelb = Image.new("RGBA", (W, Hh), (150, 124, 74, int(58 * st))); im = Image.alpha_composite(gelb, im)
        yy = np.linspace(0, 1, Hh)[:, None]; dr = np.zeros((Hh, W, 4), np.uint8); dr[..., :3] = (88, 74, 56)
        dr[..., 3] = (np.clip((yy - 0.55) / 0.45, 0, 1) ** 1.5 * 120 * (st - 0.8) * np.ones((1, W))).astype(np.uint8)   # Grauschleier von unten
        im = Image.alpha_composite(im, Image.fromarray(dr))
        d = ImageDraw.Draw(im)
        for yb in (0.25, 1.0, 1.75):
            v = int((1 - (yb - Y0) / (Y1 - Y0)) * Hh)
            lr = Image.new("RGBA", (W, Hh), (0, 0, 0, 0)); dr_ = ImageDraw.Draw(lr)
            x0 = rng.uniform(80, 150)                    # Rostwolke direkt am Band + weiche, ungleichmaessige Fahne (wie Wasserfleck)
            for _ in range(6):
                cx, cy = x0 + rng.normal(0, 22), v + rng.normal(0, 8); rr = rng.uniform(10, 22)
                dr_.ellipse((cx - rr * 1.4, cy - rr * 0.7, cx + rr * 1.4, cy + rr * 0.7), fill=(112, 74, 42, int(rng.uniform(100, 140))))
            for _ in range(int(rng.integers(1, 3))):
                x = x0 + rng.normal(0, 15); L = rng.uniform(90, 260) * st; b0 = rng.uniform(14, 24); dx = rng.normal(0, 6)
                for k in range(16):
                    f0, f1 = k / 16, (k + 1) / 16; w0 = b0 * (0.75 + 0.5 * rng.random()) * (1 - 0.5 * f0); w1 = b0 * (0.75 + 0.5 * rng.random()) * (1 - 0.5 * f1)
                    dr_.polygon([(x + dx * f0 - w0 / 2, v + L * f0), (x + dx * f0 + w0 / 2, v + L * f0), (x + dx * f1 + w1 / 2, v + L * f1), (x + dx * f1 - w1 / 2, v + L * f1)],
                                fill=(112, 76, 46, int(135 * (1 - f0) ** 1.0)))
            im = Image.alpha_composite(im, lr.filter(ImageFilter.GaussianBlur(5.0)))
    if zust in ("beschaedigt", "zerstoert"):          # Kratzer (Hubwagen) mit hellem Grund
        d = ImageDraw.Draw(im)
        U = lambda x: (x - 0.004) / (BW - 0.004) * W; V = lambda y: (1 - (y - Y0) / (Y1 - Y0)) * Hh
        cx, cy = DELLE; pts = [(U(cx + t), V(cy + 0.25 * t)) for t in np.linspace(-0.45, 0.45, 14)]
        d.line([(x, y + 3) for x, y in pts], fill=(60, 54, 46, 150), width=4)           # Schmutz in der Knickfalte
        d.line(pts, fill=(240, 238, 230, 200), width=2)                                   # Lack an der Knickkante abgeplatzt
        for _ in range(9):                                                                # Abplatzer auf der Delle
            x, y = U(cx + rng.normal(0, 0.15)), V(cy + rng.normal(0, 0.08)); r = rng.uniform(2, 5)
            d.ellipse((x - r * 1.5, y - r, x + r * 1.5, y + r), fill=(150, 148, 140, 200))
        for _ in range(int(18 * st)):
            x = rng.uniform(0.05, 0.95) * W; y = Hh * rng.uniform(0.55, 0.9); L = rng.uniform(30, 160)
            d.line((x, y, x + L, y + rng.normal(0, 6)), fill=(60, 58, 54, 140), width=1)
    # Schild "Kuehlraum" (blau-weiss, Ecken leicht vergilbt) oben mittig
    sx0, sy0, sw, sh = int(0.36 * W), int(0.12 * Hh), int(0.28 * W), int(0.07 * Hh)
    sch = Image.new("RGBA", (sw, sh), (232, 236, 238, 255)); ds = ImageDraw.Draw(sch)
    ds.rectangle((4, 4, sw - 5, sh - 5), outline=(28, 72, 150, 255), width=5)
    try: f = ImageFont.load_default(size=int(sh * 0.36))
    except TypeError: f = ImageFont.load_default()
    ds.text((sw / 2, sh / 2), "KUEHLRAUM  +4 C", font=f, fill=(28, 72, 150, 255), anchor="mm")
    if zust != "heil": sch = Image.alpha_composite(sch, Image.new("RGBA", (sw, sh), (160, 140, 90, int(40 * st))))
    if zust in ("beschaedigt", "zerstoert"):          # Ecke abgerissen
        dm = ImageDraw.Draw(sch); dm.polygon([(sw, 0), (sw - int(sw * 0.22), 0), (sw, int(sh * 0.7))], fill=(0, 0, 0, 0))
    im.alpha_composite(sch, (sx0, sy0))
    bio = io.BytesIO(); im.save(bio, "PNG")
    b0 = io.BytesIO(); Image.new("RGB", (8, 8), (128, 128, 255)).save(b0, "PNG")
    b1 = io.BytesIO(); Image.new("RGB", (8, 8), (255, 200, 0)).save(b1, "PNG")
    g = Mat("ls_kr_spuren_%s" % zust, "x", custom=(bio.getvalue(), b0.getvalue(), b1.getvalue()), metal=0.0, rough=1.0, alpha=1.0); g.noatlas = True
    _A[zust] = g; return g


def zarge(M, m, zf):
    zh, zv = zf - ZT / 2, zf + ZT / 2
    M.box(m["zarge"], -1.0, X0, 0.0, H, zh, zv, ch=0.006)
    M.box(m["zarge"], X1, 1.0, 0.0, H, zh, zv, ch=0.006)
    M.box(m["zarge"], -1.0, 1.0, H - ZB, H, zh, zv, ch=0.006)
    M.box(m["chrom"], X0, X1, 0.0, 0.01, zh, zv, ch=0.002)                                       # Edelstahlschwelle
    for x in (X0 + 0.004, X1 - 0.016):                                                            # Gegenlager Hebel/Band
        pass
    M.box(m["chrom"], X1 - 0.004, X1 + 0.01, 1.0, 1.16, zf + FT / 2 - 0.01, zf + FT / 2 + 0.03, ch=0.003, col=False)   # Schliesskeil


def blatt(m, zust, rng):
    """Blatt lokal: Bandachse x=0, Blatt x 0..BW, z=0 Blattmitte."""
    B = Mesh(); z1 = FT / 2
    B.box(m["blatt"], 0.004, BW, Y0, Y1, -z1, z1 - 0.09, ch=0.006, col=False)   # Kasten duenner, Front als eigenes Raster (Dellen schneiden sonst durch)
    xs = np.linspace(0.006, BW - 0.002, 2); ys = np.linspace(Y0 + 0.002, Y1 - 0.002, 2)
    dz = (lambda x, y: 0.0)
    if zust in ("beschaedigt", "zerstoert"):            # Hubwagen-Delle unten
        cx, cy = DELLE; t = 0.07 if zust == "beschaedigt" else 0.08   # nahe Griffhoehe (Hubwagen/Rollwagen), Lage fest = Kratzbild im Aufleger passt
        rng.random()
        def dz(x, y):
            r = math.hypot((x - cx) / 0.48, (y - cy) / 0.3)
            kn = 0.03 * max(0.0, 1 - abs((y - cy) - 0.25 * (x - cx)) / 0.045) * max(0.0, 1 - abs(x - cx) / 0.5)   # scharfe schraege Knickkante
            return -t * max(0.0, 1 - r) ** 0.6 - kn
        xs = np.linspace(0.006, BW - 0.002, 130); ys = np.linspace(Y0 + 0.002, Y1 - 0.002, 150)
    xs = [0.004] + list(xs) + [BW]; ys = [Y0] + list(ys) + [Y1]
    P = [[(x, y, (z1 - 0.09) if (i in (0, len(xs) - 1) or j in (0, len(ys) - 1)) else z1 + 0.0008 + dz(x, y)) for i, x in enumerate(xs)] for j, y in enumerate(ys)]
    UV = [[((x - 0.004) / (BW - 0.004), 1 - (y - Y0) / (Y1 - Y0)) for x in xs] for y in ys]
    B.gitter(m["blatt"], [[(x, y, z - 0.0006) for (x, y, z) in r] for r in P], UV, hint=np.array([0, 0, 1.0]))
    B.gitter(m["spuren"], P, UV, hint=np.array([0, 0, 1.0]))
    for (a, b, c, d) in ((0.0, BW, Y0 - 0.006, Y0 + 0.01), (0.0, BW, Y1 - 0.01, Y1 + 0.004), (0.0, 0.012, Y0, Y1), (BW - 0.012, BW + 0.004, Y0, Y1)):
        B.box(m["gummi"], a, b, c, d, -z1 - 0.004, -z1 + 0.02, ch=0.0, col=False)                  # umlaufende Dichtung (Stufenfalz hinten)
    B.box(m["tritt"], 0.03, BW - 0.03, Y0 + 0.02, 0.20, z1 + 0.0015, z1 + 0.0035, ch=0.001, col=False)   # Trittblech Edelstahl
    for y in (0.25, 1.0, 1.75):                                                                     # 3 schwere Baender
        B.tube(m["chrom"], (-0.012, y - 0.08, z1 - 0.01), (-0.012, y + 0.08, z1 - 0.01), 0.022, segs=14, col=False)
        B.box(m["chrom"], -0.004, 0.24, y - 0.035, y + 0.035, z1, z1 + 0.008, ch=0.003, col=False)
        for xx in (0.07, 0.19): B.tube(m["chrom"], (xx, y, z1 + 0.008), (xx, y, z1 + 0.013), 0.009, segs=6, col=False)
    gx = BW - 0.08                                                                                  # Hebelverschluss (Gehaeuse + schwarzer T-Hebel wie alt)
    B.box(m["hebel"], gx - 0.045, gx + 0.045, 0.80, 1.36, z1, z1 + 0.055, ch=0.01, col=False)          # grosse schwarze Platte (wie alt)
    B.box(m["hebel"], gx - 0.03, gx + 0.03, 1.02, 1.10, z1 + 0.05, z1 + 0.085, ch=0.008, col=False)    # Lagerbock
    B.box(m["hebel"], gx - 0.32, gx + 0.03, 1.03, 1.095, z1 + 0.07, z1 + 0.125, ch=0.014, col=False)  # dicker Quergriff nach links
    B.tube(m["chrom"], (gx, 1.22, z1 + 0.05), (gx, 1.22, z1 + 0.056), 0.012, segs=8, col=False)      # Schliesszylinder
    B.box(m["chrom"], gx - 0.035, gx + 0.035, 0.95, 1.2, -z1 - 0.03, -z1, ch=0.006, col=False)    # innen: Notoeffner (rot)
    B.tube(m["rot"], (gx, 1.08, -z1 - 0.03), (gx, 1.08, -z1 - 0.09), 0.012, segs=8, col=False)
    B.tube(m["rot"], (gx, 1.08, -z1 - 0.09), (gx, 1.08, -z1 - 0.11), 0.045, segs=16, col=False)
    B.cols.append(("box", (0.0, BW, Y0, Y1, -z1, z1)))
    return B


def merge(M, B):
    for k_, d in B.prims.items():
        if k_ in M.prims:
            o = len(M.prims[k_]["P"])
            for key in ("P", "N", "T", "C", "S"): M.prims[k_].setdefault(key, []).extend(d.get(key, []))
            M.prims[k_]["I"].extend([i + o for i in d["I"]])
        else: M.prims[k_] = d
    M.cols.extend(B.cols)


def baue(lage, zust, out, nm, offen=False):
    zf = LAGEN[lage]; rng = np.random.default_rng(zlib.crc32(nm.encode()))
    m = mats(zust); M = Mesh(); zarge(M, m, zf); B = blatt(m, zust, rng)
    xb = X0 + 0.005; auf = 1 if lage != "vorn" else -1
    ex = dict(block_masse=[2, 2, 1], lage=lage, zustand=zust, variante="kuehlraum", familie="kuehlraumtuer_alt", bauart="drehtuer_2x2", remaster_von_alt=True,
              oeffnung_licht=[round(X1 - X0, 3), round(H - ZB, 3)], aufschlag="aussen" if auf > 0 else "innen",
              braucht_strom=False, strom_fallback="keiner", verbrauch_w=0,
              textur_quelle="cc0:ls_stahl_anthrazit+ls_chrom_matt (Original aus altem GLB), Blatt cc0:metal_plate_02 weiss lackiert (Original Putzscan), Rost cc0:rusty_metal_02",
              quellen=["Poly Haven CC0 metal_plate_02, rusty_metal_02; alt_texturen_cc0 ls_stahl_anthrazit, ls_chrom_matt"])
    if nm.endswith("_2x2"): ex["alt_masse_m"] = [2.0, 2.1, 0.23]
    if nm.endswith("_offen"): ex["alt_masse_m"] = [2.0, 2.1, 1.721]
    if offen or zust == "zerstoert":
        mk = ({}, 0)
        if offen:
            a = auf * math.radians(90); R = np.array([[math.cos(a), 0, math.sin(a)], [0, 1, 0], [-math.sin(a), 0, math.cos(a)]])
            B.xform(mk, R, (xb, 0.0, zf))
            P_ = np.array([p for d in B.prims.values() for p in d["P"]]); B.xform(mk, None, (max(0.0, -0.998 - P_[:, 0].min()), 0.0, 0.0))   # Notoeffner nicht ueber die Zellkante
            info = "offen 90 Grad (statisch, schwenkt wie alt aus der Zelle)"
        else:
            a = math.radians(rng.uniform(1.2, 2.0)); R = np.array([[math.cos(-a), -math.sin(-a), 0], [math.sin(-a), math.cos(-a), 0], [0, 0, 1.0]])
            frei = 0.5 - auf * zf - FT / 2 - 0.03; yaw = auf * min(math.radians(rng.uniform(6, 10)), math.asin(max(0.02, frei / BW)))
            Ry = np.array([[math.cos(yaw), 0, math.sin(yaw)], [0, 1, 0], [-math.sin(yaw), 0, math.cos(yaw)]])
            B.xform(mk, Ry @ R, (xb, -0.012, zf)); info = "oberes Band ausgerissen, Blatt abgesackt und verkantet, Delle unten"
        merge(M, B)
        if not offen: M.einpassen((-1.0, 0.0, -0.5), (1.0, 2.0, 0.5), rand=0.01)
        os.environ["LS_COLNAME"] = "-colonly"
        r = write_glb(os.path.join(out, nm + ".glb"), nm, M, extras=dict(ex, funktion="statisch", clips=[], zustand_info=info, **({"ruhelage": "offen"} if offen else {})))
        os.environ["LS_COLNAME"] = "-col"; return r
    T = 1.6; ks = [0.0, 0.25, 0.5, 0.75, 1.0]
    ang = [auf * math.radians(95) * (1 - math.cos(math.pi * k)) / 2 for k in ks]
    q = [(0.0, math.sin(a / 2), 0.0, math.cos(a / 2)) for a in ang]
    anims = [dict(name="open", kanaele=[dict(node="blatt", path="rotation", values=q)], times=[k * T for k in ks]),
             dict(name="close", kanaele=[dict(node="blatt", path="rotation", values=q[::-1])], times=[k * T for k in ks])]
    return write_glb(os.path.join(out, nm + ".glb"), nm, M, parts={"blatt": B}, part_t={"blatt": [xb, 0.0, zf]}, anims=anims,
                     extras=dict(ex, funktion="animiert", clips=["open", "close"], ruhelage="zu", dauer_s=T, oeffnet="drehen"))


if __name__ == "__main__":
    os.makedirs(OUT, exist_ok=True)
    nur = sys.argv[2].split(",") if len(sys.argv) > 2 else None
    jobs = [("mitte", "heil", "ls_block_kuehlraum_tuer_2x2", False), ("mitte", "heil", "ls_block_kuehlraum_tuer_2x2_offen", True)]
    for l in LAGEN:
        for z in ZUST:
            jobs.append((l, z, "ls_block_kuehlraum_tuer_2x2_%s%s" % (l, "" if z == "heil" else "_" + z), False))
        jobs.append((l, "heil", "ls_block_kuehlraum_tuer_2x2_%s_offen" % l, True))         # Index-IDs <lage>_offen (BB1)
    for l, z, nm, of in jobs:
        if nur and nm not in nur: continue
        r = baue(l, z, OUT, nm, of); print(r["name"], r["dreiecke"], flush=True)
