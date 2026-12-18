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


def mats(zust):
    st = ZUST.index(zust)
    verw = st > 0
    return dict(
        blatt=PH.mat("metal_plate_02", 2.2, name="ls_kr_blatt_%d" % min(st, 2), n=1024, tint=(226, 228, 224), grau=0.85, ruhig=0.6, flach=0.85, ausschnitt=(0.31, 0.31, 0.37, 0.37),
                     dunkel=1.0 - 0.05 * st, metal=0.15, rough_add=0.15 + 0.05 * st),
        zarge=PH.mat("ls_stahl_anthrazit", 1.0, name="ls_kr_zarge_%d" % min(st, 2), n=512, metal=0.9, ausschnitt=(0.2, 0.2, 0.8, 0.8),
                     **(dict(rost_von="rusty_metal_02", rost=0.25 + 0.1 * st, rost_fein=2, rost_ton=0.5, rough_add=0.2) if verw else {})),
        chrom=PH.mat("ls_chrom_matt", 1.0, name="ls_kr_chrom_%d" % min(st, 2), n=256, metal=0.7, dunkel=1.5, rough_add=0.08 * st),
        tritt=PH.farbe("ls_kr_tritt_%d" % min(st, 2), (150 - 12 * st, 150 - 14 * st, 148 - 16 * st), rough=0.35 + 0.08 * st, metal=0.85),
        hebel=PH.farbe("ls_kr_hebel", (20, 20, 21), rough=0.45, metal=0.3),
        gummi=PH.farbe("ls_kr_dichtung", (18, 18, 18), rough=0.85),
        rot=PH.farbe("ls_kr_notoeffner", (150, 22, 18), rough=0.4),
        spuren=spuren_mat(zust))


def spuren_mat(zust):
    """Schmutz wie alt (viele weiche grau-braune Flecken), Griffhof, Fuss-/Schuhspuren, Schild "Kuehlraum"; ab verwittert vergilbt,
    Rostlaeufer unter den Baendern, Kratzer. UV: u 0..1 ueber BW von der Bandseite, v 0 oben."""
    if zust in _A: return _A[zust]
    from PIL import Image, ImageDraw, ImageFilter, ImageFont
    st = {"heil": 0.8, "verwittert": 1.3, "beschaedigt": 1.4, "zerstoert": 1.6}[zust]
    rng = np.random.default_rng(zlib.crc32(("kr" + zust).encode()))
    W, Hh = 900, 1000; im = Image.new("RGBA", (W, Hh), (0, 0, 0, 0))
    q = 4; lay = Image.new("RGBA", (W // q, Hh // q), (0, 0, 0, 0)); d = ImageDraw.Draw(lay)
    for _ in range(int(40 * st)):                     # Schmutzflecken wie alt (grau-braun, unregelmaessig)
        x, y = rng.uniform(0, W // q), rng.uniform(0, Hh // q); r = rng.uniform(1.5, 5) * (1 + 0.3 * (st - 0.8))
        for _k in range(int(rng.integers(3, 8))):           # Fleckengruppe wie alt: mehrere kleine, kraeftige braun-graue Tupfer
            cx, cy = x + rng.normal(0, r * 0.7), y + rng.normal(0, r * 0.7); rr = r * rng.uniform(0.2, 0.55)
            d.ellipse((cx - rr, cy - rr * rng.uniform(0.6, 1.2), cx + rr, cy + rr), fill=(104, 88, 64, int(rng.uniform(90, 160))))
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
    lay = lay.filter(ImageFilter.GaussianBlur(0.7)).resize((W, Hh), Image.BICUBIC); im = Image.alpha_composite(im, lay)
    if zust != "heil":                                # vergilbt + Rostlaeufer unter den Baendern
        gelb = Image.new("RGBA", (W, Hh), (150, 126, 76, int(34 * st))); im = Image.alpha_composite(gelb, im)
        d = ImageDraw.Draw(im)
        for yb in (0.25, 1.0, 1.75):
            v = int((1 - (yb - Y0) / (Y1 - Y0)) * Hh)
            for _ in range(3):
                x = rng.uniform(6, 30); L = rng.uniform(40, 130) * st
                d.line((x, v, x + rng.normal(0, 2), v + L), fill=(110, 62, 34, 120), width=int(rng.integers(2, 5)))
    if zust in ("beschaedigt", "zerstoert"):          # Kratzer (Hubwagen) mit hellem Grund
        d = ImageDraw.Draw(im)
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
    B.box(m["blatt"], 0.004, BW, Y0, Y1, -z1, z1 - 0.045, ch=0.006, col=False)   # Kasten duenner, Front als eigenes Raster (Dellen schneiden sonst durch)
    xs = np.linspace(0.006, BW - 0.002, 2); ys = np.linspace(Y0 + 0.002, Y1 - 0.002, 2)
    dz = (lambda x, y: 0.0)
    if zust in ("beschaedigt", "zerstoert"):            # Hubwagen-Delle unten
        cx, cy = rng.uniform(0.5, 1.3), rng.uniform(0.25, 0.45); t = 0.018 if zust == "beschaedigt" else 0.035
        dz = lambda x, y: -t * max(0.0, 1 - math.hypot((x - cx) / 0.32, (y - cy) / 0.18)) ** 1.5
        xs = np.linspace(0.006, BW - 0.002, 40); ys = np.linspace(Y0 + 0.002, Y1 - 0.002, 50)
    xs = [0.004] + list(xs) + [BW]; ys = [Y0] + list(ys) + [Y1]
    P = [[(x, y, (z1 - 0.045) if (i in (0, len(xs) - 1) or j in (0, len(ys) - 1)) else z1 + 0.0008 + dz(x, y)) for i, x in enumerate(xs)] for j, y in enumerate(ys)]
    UV = [[((x - 0.004) / (BW - 0.004), 1 - (y - Y0) / (Y1 - Y0)) for x in xs] for y in ys]
    B.gitter(m["blatt"], [[(x, y, z - 0.0006) for (x, y, z) in r] for r in P], UV, hint=np.array([0, 0, 1.0]))
    B.gitter(m["spuren"], P, UV, hint=np.array([0, 0, 1.0]))
    for (a, b, c, d) in ((0.0, BW, Y0 - 0.006, Y0 + 0.01), (0.0, BW, Y1 - 0.01, Y1 + 0.004), (0.0, 0.012, Y0, Y1), (BW - 0.012, BW + 0.004, Y0, Y1)):
        B.box(m["gummi"], a, b, c, d, -z1 - 0.004, -z1 + 0.02, ch=0.0, col=False)                  # umlaufende Dichtung (Stufenfalz hinten)
    B.box(m["tritt"], 0.03, BW - 0.03, Y0 + 0.02, 0.30, z1 + 0.0015, z1 + 0.0035, ch=0.001, col=False)   # Trittblech Edelstahl
    for y in (0.25, 1.0, 1.75):                                                                     # 3 schwere Baender
        B.tube(m["chrom"], (-0.012, y - 0.08, z1 - 0.01), (-0.012, y + 0.08, z1 - 0.01), 0.022, segs=14, col=False)
        B.box(m["chrom"], -0.004, 0.24, y - 0.035, y + 0.035, z1, z1 + 0.008, ch=0.003, col=False)
        for xx in (0.07, 0.19): B.tube(m["chrom"], (xx, y, z1 + 0.008), (xx, y, z1 + 0.013), 0.009, segs=6, col=False)
    gx = BW - 0.08                                                                                  # Hebelverschluss (Gehaeuse + schwarzer T-Hebel wie alt)
    B.box(m["chrom"], gx - 0.04, gx + 0.04, 0.95, 1.25, z1, z1 + 0.045, ch=0.008, col=False)
    B.tube(m["hebel"], (gx, 1.08, z1 + 0.045), (gx, 1.08, z1 + 0.07), 0.016, segs=10, col=False)
    B.box(m["hebel"], gx - 0.26, gx + 0.012, 1.065, 1.095, z1 + 0.062, z1 + 0.088, ch=0.008, col=False)
    B.tube(m["chrom"], (gx, 1.18, z1 + 0.045), (gx, 1.18, z1 + 0.052), 0.011, segs=8, col=False)   # Schliesszylinder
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
    if offen or zust == "zerstoert":
        mk = ({}, 0)
        if offen:
            frei = 0.5 - auf * zf - FT / 2 - 0.02
            a = auf * math.asin(min(1.0, frei / BW)); R = np.array([[math.cos(a), 0, math.sin(a)], [0, 1, 0], [-math.sin(a), 0, math.cos(a)]])
            B.xform(mk, R, (xb, 0.0, zf)); info = "offen %d Grad (statisch, so weit die Zelle erlaubt)" % round(abs(math.degrees(a)))
        else:
            a = math.radians(rng.uniform(1.2, 2.0)); R = np.array([[math.cos(-a), -math.sin(-a), 0], [math.sin(-a), math.cos(-a), 0], [0, 0, 1.0]])
            frei = 0.5 - auf * zf - FT / 2 - 0.03; yaw = auf * min(math.radians(rng.uniform(6, 10)), math.asin(max(0.02, frei / BW)))
            Ry = np.array([[math.cos(yaw), 0, math.sin(yaw)], [0, 1, 0], [-math.sin(yaw), 0, math.cos(yaw)]])
            B.xform(mk, Ry @ R, (xb, -0.012, zf)); info = "oberes Band ausgerissen, Blatt abgesackt und verkantet, Delle unten"
        merge(M, B); M.einpassen((-1.0, 0.0, -0.5), (1.0, 2.0, 0.5), rand=0.0 if offen else 0.01)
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
    for l, z, nm, of in jobs:
        if nur and nm not in nur: continue
        r = baue(l, z, OUT, nm, of); print(r["name"], r["dreiecke"], flush=True)
