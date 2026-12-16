"""P44 Bunkertueren/-tore im ALTEN Look, aufgewertet (Lord 16.12. 17:36: "die waren sehr geil … so behalten, nur in AAA auf 10";
17:27 "Es ging mir mehr um die neue Version der Bunkertueren"). Vorlage: alte Bloecke (Vergleichstafel BB1 8a0901b8):
schwere dunkle Zarge, oliv/khaki lackierte Fluegel mit Nietreihen, Treibstangen mit Fuehrungen, Mittelleiste, schwere Langbaender,
Handrad (8 Speichen) + Hebelriegel, Querriegel ueber dem Stoss, beim Tor gelb/schwarze Warnstreifen und Diagonalsteifen;
Sicherheitstuer grau mit senkrechten Sicken, Handrad, Typenschild. Gleiche IDs wie alt (ohne Fab: Poly-Haven-CC0-Scans), dazu alle
Lagen und Zustaende (Lord 07:04, 14:07). Bauweise/Animation aus p43 (Haken NAME_FN, FLUEGEL, ZARGE_EXTRA).
IDs: ls_block_sicherheitstuer_bunker_1x2, ls_block_bunkertuer_doppel_2x2, ls_block_bunkertor_doppel_3x2, ls_block_bunkertor_doppel_3x3
     je _<mitte|vorn|hinten>[_zustand] und die alte Grund-ID (= mitte, heil)."""
import os, sys, math, json
import numpy as np
import p43_bunkertor as P
P.TEXTUR_QUELLE = "fab-angeglichen:blue_metal_plate (MILITAER_OLIV) + metal_plate_02 (Original ls_r3_*/mat_rahmen_* nur lokal, Lizenz offen; Ton am alten Spielbild), Rost cc0:rusty_metal_02"
import phmat as PH

OUT = sys.argv[1] if len(sys.argv) > 1 else "/tmp/p44"
def _arg(i, alle): return sys.argv[i].split(",") if len(sys.argv) > i and sys.argv[i] else alle

ALT = {"tuer_1x2": ("ls_block_sicherheitstuer_bunker_1x2", "stahlgrau"), "tuer_2x2": ("ls_block_bunkertuer_doppel_2x2", "oliv"),
       "tor_3x2": ("ls_block_bunkertor_doppel_3x2", "oliv"), "tor_3x3": ("ls_block_bunkertor_doppel_3x3", "oliv")}
P.VARIANTEN.update({"oliv": (70, 74, 52), "stahlgrau": (70, 78, 82)})
P.VORREIBER = False
P.ZW = 0.12
P.ZT = 0.40                                   # alte Zarge war 0,47-0,54 tief: wuchtig
P.LAGEN.update({"vorn": 0.25, "hinten": -0.25})     # Baender bleiben in der Zelle
GRUND = {}


def name_fn(bauart, v, lage, zust):
    base = ALT[bauart][0]
    if GRUND.get("an"): return base
    return "%s_%s%s" % (base, lage, "" if zust == "heil" else "_" + zust)


_mats0 = P.mats
def mats(v, zust):
    m = _mats0(v, zust); verw = zust != "heil"
    m["dunkel"] = PH.mat("metal_plate_02", 2.0, name="ls_bunker_zarge_dunkel%s" % ("_alt" if verw else ""), n=512, grau=0.7, dunkel=0.42,
                         rost_von="rusty_metal_02" if verw else None, rost=0.35, rost_fein=3, rost_ton=0.6)
    m["stahl"] = m["dunkel"]
    # Lack aus dem Scan green_metal_rust (Poly Haven CC0, echter Militaerlack mit Rostlaeufern/Abplatzern): oliv = Scan leicht entsaettigt,
    # stahlgrau = Scan grau; heil ruhiger, verwittert/zerstoert mit vollem Scan + zusaetzlichem Rost
    r = {"heil": 0.35, "verwittert": 0.5, "beschaedigt": 0.55, "zerstoert": 0.7}[zust]          # auch heil benutzt (Lord 18:35: Charakter, kein Neuzustand)
    m["lack"] = PH.mat("green_metal_rust", 2.0, name="ls_bunker_altlack_%s%s" % (v, "_" + zust if verw else ""), n=1024, metal=0.0, rough_add=0.3,
                       tint=PH.MILITAER_OLIV if v == "oliv" else None, grau=0.0 if v == "oliv" else 0.92, dunkel=0.7 if v == "oliv" else 0.8, ruhig=0.0,
                       rost_von="rusty_metal_02", rost=r, rost_fein=3, rost_ton=0.6)
    m["niet"] = PH.mat("metal_plate_02", 2.0, name="ls_bunker_niet", n=128, grau=0.8, dunkel=0.35)
    m["gelb"] = PH.mat("blue_metal_plate", 2.5, name="ls_bunker_warn_gelb_%s" % zust, tint=(184, 140, 34), dunkel=0.85, ruhig=0.0, n=512, metal=0.0, flach=0.1,
                       rost_von="rusty_metal_02", rost=r, rost_fein=3, rost_ton=0.6)          # auch heil verschmutzt wie alt
    m["schild"] = PH.farbe("ls_bunker_typenschild_rand", (118, 116, 108), rough=0.55, metal=0.6)
    m["schild_tex"] = typenschild()
    return m


_SCHILD = {}
def typenschild():
    """Typenschild 2:1 mit eingeschlagener Schrift, Schmutz in den Kanten (eigene Textur, keine Fremdquelle)."""
    if "m" in _SCHILD: return _SCHILD["m"]
    import io
    from PIL import Image, ImageDraw, ImageFont, ImageFilter
    W, H = 512, 256; rng = np.random.default_rng(417)
    base = np.full((H, W, 3), (118, 116, 106), np.float32)
    base += rng.normal(0, 6, (H, W, 1))                                             # gebuersteter Grund
    base += np.repeat(rng.normal(0, 4, (1, W, 1)), H, axis=0)
    yy, xx = np.mgrid[0:H, 0:W]; rand = np.minimum.reduce([xx, W - 1 - xx, yy, H - 1 - yy]).astype(np.float32)
    dreck = np.clip(1 - rand / 40.0, 0, 1) ** 1.5 * 0.55                           # Schmutz zum Rand
    fleck = np.asarray(Image.fromarray((rng.random((16, 32)) * 255).astype(np.uint8)).resize((W, H), Image.BICUBIC), np.float32) / 255
    dreck = np.clip(dreck + (fleck - 0.6) * 0.5, 0, 0.75)
    base = base * (1 - dreck[..., None]) + np.array((52, 46, 36), np.float32) * dreck[..., None]
    im = Image.fromarray(np.clip(base, 0, 255).astype(np.uint8)); d = ImageDraw.Draw(im)
    fb = ImageFont.truetype("/usr/share/fonts/truetype/dejavu/DejaVuSansMono-Bold.ttf", 34)
    fn = ImageFont.truetype("/usr/share/fonts/truetype/dejavu/DejaVuSansMono.ttf", 22)
    d.rectangle((10, 10, W - 11, H - 11), outline=(60, 58, 52), width=3)
    d.text((W // 2, 46), "SCHUTZRAUMTUER", font=fb, fill=(38, 36, 32), anchor="mm")
    for i, t in enumerate(("TYP SR-12  DRUCKSTUFE 3 bar", "Nr. 0417 / 1972", "NUR VON INNEN VERRIEGELN")):
        d.text((W // 2, 104 + i * 40), t, font=fn, fill=(44, 42, 36), anchor="mm")
    for x, y in ((24, 24), (W - 24, 24), (24, H - 24), (W - 24, H - 24)):
        d.ellipse((x - 9, y - 9, x + 9, y + 9), fill=(88, 84, 76), outline=(40, 38, 34))
    a = np.asarray(im, np.float32)
    kratz = np.zeros((H, W), np.float32)
    for _ in range(40):
        x0, y0 = rng.integers(0, W), rng.integers(0, H); L = rng.integers(10, 60); ang = rng.uniform(0, np.pi)
        for t in np.linspace(0, 1, L):
            xi, yi = int(x0 + np.cos(ang) * L * t), int(y0 + np.sin(ang) * L * t)
            if 0 <= xi < W and 0 <= yi < H: kratz[yi, xi] = 1
    a = a * (1 - 0.25 * kratz[..., None]) + 200 * 0.25 * kratz[..., None]
    alb = Image.fromarray(np.clip(a, 0, 255).astype(np.uint8))
    hgt = np.asarray(alb.convert("L").filter(ImageFilter.GaussianBlur(1.2)), np.float32) / 255
    gx = np.gradient(hgt, axis=1) * 3; gy = np.gradient(hgt, axis=0) * 3
    nz = 1 / np.sqrt(1 + gx * gx + gy * gy)
    nm = np.stack([(-gx * nz * 0.5 + 0.5) * 255, (gy * nz * 0.5 + 0.5) * 255, nz * 255], 2).astype(np.uint8)
    o = np.stack([np.full((H, W), 255.0), 120 + 110 * dreck, 170 * (1 - dreck)], 2).astype(np.uint8)
    def jp(x):
        b = io.BytesIO(); Image.fromarray(x) if not isinstance(x, Image.Image) else x
        (x if isinstance(x, Image.Image) else Image.fromarray(x)).convert("RGB").save(b, "JPEG", quality=90); return b.getvalue()
    from glbbau import Mat
    m = Mat("ls_bunker_typenschild", "ls_bunker_typenschild", custom=(jp(alb), jp(nm), jp(o)), metal=1.0, rough=1.0, uv=1.0)
    m.noatlas = True; _SCHILD["m"] = m; return m


def schild(B, m, x0, x1, y0, y1, z):
    """Schildkoerper + Vorderseite mit voller Textur (UV 0..1)."""
    B.box(m["schild"], x0, x1, y0, y1, z, z + 0.004, ch=0.001, col=False)
    zf = z + 0.0041; a, b, c, d = (x0, y0, zf), (x1, y0, zf), (x1, y1, zf), (x0, y1, zf)
    B.tri(m["schild_tex"], a, b, c, hint=np.array((0, 0, 1.0)), uvs=[(0, 1), (1, 1), (1, 0)])
    B.tri(m["schild_tex"], a, c, d, hint=np.array((0, 0, 1.0)), uvs=[(0, 1), (1, 0), (0, 0)])


def niet(B, m, x, y, z, s, r=0.011):
    B.tube(m["niet"], (x, y, z), (x, y, z + s * 0.009), r, segs=8, col=False)


def nietreihe(B, m, a, b, z, s, abst=0.14):
    a, b = np.asarray(a, float), np.asarray(b, float); n = max(1, int(np.linalg.norm(b - a) / abst))
    for k in range(n + 1):
        p = a + (b - a) * k / n; niet(B, m, p[0], p[1], z, s)


def handrad(B, m, cx, cy, z, s, R=0.17, speichen=8):
    B.box(m["dunkel"], cx - 0.2, cx + 0.2, cy - 0.2, cy + 0.2, min(z, z + s * 0.025), max(z, z + s * 0.025), ch=0.006, col=False)     # Grundplatte
    zr = z + s * 0.1; n = 24
    for k in range(n):
        a0, a1 = 2 * math.pi * k / n, 2 * math.pi * (k + 1) / n
        B.tube(m["dunkel"], (cx + R * math.cos(a0), cy + R * math.sin(a0), zr), (cx + R * math.cos(a1), cy + R * math.sin(a1), zr), 0.017, segs=8, col=False)
    for k in range(speichen):
        a = 2 * math.pi * k / speichen + 0.2
        B.tube(m["dunkel"], (cx, cy, zr), (cx + R * math.cos(a), cy + R * math.sin(a), zr), 0.011, segs=6, col=False)
    B.tube(m["dunkel"], (cx, cy, z + s * 0.025), (cx, cy, zr + s * 0.02), 0.04, segs=14, col=False)
    for k in range(4):              # Riegelstangen vom Handrad nach oben/unten/seitlich (Zentralverschluss)
        pass


def treibstange(B, m, x, y0, y1, z, s):
    B.tube(m["dunkel"], (x, y0, z + s * 0.03), (x, y1, z + s * 0.03), 0.017, segs=10, col=False)
    for y in np.arange(y0 + 0.25, y1 - 0.1, 0.45):        # Fuehrungen
        B.box(m["dunkel"], x - 0.035, x + 0.035, y - 0.03, y + 0.03, min(z, z + s * 0.055), max(z, z + s * 0.055), ch=0.004, col=False)


_fl0 = P.fluegel
def fluegel(B, m, bw, H, sg, v, bauart, zust, rng, hs=1):
    _fl0(B, m, bw, H, sg, v, bauart, zust, rng, hs=hs)
    xa, xb = (0.0, bw) if sg > 0 else (-bw, 0.0); z = P.BD / 2 + 0.012; s = 1
    tor = bauart.startswith("tor"); einzel = bauart == "tuer_1x2"
    xfrei = xb if sg > 0 else xa; xband = xa if sg > 0 else xb
    if einzel:                                            # Sicherheitstuer: senkrechte Sicken, Handrad, Baender, Schild
        for x in np.arange(xa + 0.14, xb - 0.1, 0.11):
            B.box(m["lack"], x - 0.02, x + 0.02, 0.18, H - 0.18, z - 0.002, z + 0.012, ch=0.006, col=False)
        handrad(B, m, (xa + xb) / 2, H * 0.48, z + 0.012, s, R=0.14, speichen=4)
        schild(B, m, (xa + xb) / 2 - 0.15, (xa + xb) / 2 + 0.15, H * 0.66, H * 0.66 + 0.15, z + 0.012)
        for y in (0.3, H - 0.35):
            B.box(m["dunkel"], min(xband, xband + sg * 0.3), max(xband, xband + sg * 0.3), y - 0.05, y + 0.05, z, z + 0.022, ch=0.004, col=False)
        nietreihe(B, m, (xa + 0.04, 0.05, 0), (xb - 0.04, 0.05, 0), z, s, 0.12); nietreihe(B, m, (xa + 0.04, H - 0.05, 0), (xb - 0.04, H - 0.05, 0), z, s, 0.12)
        nietreihe(B, m, (xa + 0.035, 0.1, 0), (xa + 0.035, H - 0.1, 0), z, s, 0.16); nietreihe(B, m, (xb - 0.035, 0.1, 0), (xb - 0.035, H - 0.1, 0), z, s, 0.16)
        return
    # Doppelfluegel: Treibstange, Nietreihen an Rand und Feldern, Langbaender, Querriegel
    xt = xfrei - sg * min(0.28, bw * 0.35)
    treibstange(B, m, xt, 0.06, H - 0.06, z, s)
    for x in (xa + 0.035, xb - 0.035):
        nietreihe(B, m, (x, 0.08, 0), (x, H - 0.08, 0), z, s)
    for y in (0.035, H - 0.035) + ((H / 3, 2 * H / 3) if True else ()):
        nietreihe(B, m, (xa + 0.08, y, 0), (xb - 0.08, y, 0), z + (0.01 if y in (H / 3, 2 * H / 3) else 0), s)
    nb = 4 if H > 2.5 else 3
    for i in range(nb):                                   # schwere Langbaender (Flachstahl 120x20) aussen
        y = 0.28 + (H - 0.56) * i / (nb - 1)
        L = min(0.55, bw * 0.45)
        B.box(m["dunkel"], min(xband, xband + sg * L), max(xband, xband + sg * L), y - 0.055, y + 0.055, z, z + 0.028, ch=0.006, col=False)
        for k in range(3): niet(B, m, xband + sg * (0.12 + k * (L - 0.18) / 2), y, z + 0.028, s, 0.014)
    if tor:                                               # Diagonalsteifen (X) je Feld, flach
        for (y0, y1) in ((0.1, H / 3), (H / 3, 2 * H / 3), (2 * H / 3, H - 0.1)):
            for (p0, p1) in (((xa + 0.1, y0 + 0.05), (xb - 0.1, y1 - 0.05)), ((xa + 0.1, y1 - 0.05), (xb - 0.1, y0 + 0.05))):
                L = math.hypot(p1[0] - p0[0], p1[1] - p0[1]); a = math.atan2(p1[1] - p0[1], p1[0] - p0[0])
                mk = B.mark(); B.box(m["lack"], -L / 2, L / 2, -0.02, 0.02, z - 0.004, z + 0.004, ch=0.0, col=False)
                Rz = np.array([[math.cos(a), -math.sin(a), 0], [math.sin(a), math.cos(a), 0], [0, 0, 1]])
                B.xform(mk, Rz, ((p0[0] + p1[0]) / 2, (p0[1] + p1[1]) / 2, 0.0))
    if sg > 0:                                            # erster Fluegel: Typenschild im oberen Feld
        xm = (xa + xb) / 2; yb = H * 0.74
        schild(B, m, xm - 0.17, xm + 0.17, yb, yb + 0.17, z + 0.004)
    if sg < 0:                                            # zweiter Fluegel: Mittelleiste, Handrad, Querriegel ueber den Stoss
        B.box(m["dunkel"], xfrei - 0.06, xfrei + 0.07, 0.03, H - 0.03, z, z + 0.03, ch=0.006, col=False)
        nietreihe(B, m, (xfrei + 0.005, 0.1, 0), (xfrei + 0.005, H - 0.1, 0), z + 0.03, s, 0.16)
        handrad(B, m, (xa + xb) / 2 + 0.05, H * (0.52 if not tor else 0.6), z, s, R=0.18 if not tor else 0.22)
        for y in ((H * 0.35, H * 0.7) if tor else (H * 0.5,)):
            B.box(m["dunkel"], xfrei - 0.32, xfrei + 0.06, y - 0.035, y + 0.035, z + 0.03, z + 0.06, ch=0.005, col=False)
    else:                                                 # erster Fluegel: Hebelriegel
        cx, cy = (xa + xb) / 2 - 0.05, H * (0.5 if not tor else 0.6)
        B.box(m["dunkel"], cx - 0.12, cx + 0.12, cy - 0.12, cy + 0.12, z, z + 0.03, ch=0.006, col=False)
        B.box(m["dunkel"], cx - 0.04, cx + 0.04, cy - 0.04, cy + 0.04, z + 0.03, z + 0.07, ch=0.004, col=False)
        B.box(m["dunkel"], cx - 0.03, cx + 0.22, cy - 0.022, cy + 0.022, z + 0.06, z + 0.085, ch=0.004, col=False)
        if tor:
            B.box(m["dunkel"], cx - 0.2, cx + 0.2, H * 0.35 - 0.08, H * 0.35 + 0.08, z, z + 0.03, ch=0.006, col=False)


def zarge_extra(M, m, w, h, zc, auf, bauart, v):
    zf = zc + P.ZT / 2
    for x in (-w / 2 + P.ZW / 2, w / 2 - P.ZW / 2):                                   # Nietreihen auf der Zarge
        nietreihe(M, m, (x, 0.1, 0), (x, h - 0.1, 0), zf, 1, 0.2)
    if bauart.startswith("tor"):                                                     # Warnstreifen oben (Sturz) und unten (Schwelle) aussen
        for (y0, y1) in ((h - P.ZW, h), (0.0, 0.06)):
            M.box(m["gelb"], -w / 2 + 0.01, w / 2 - 0.01, y0, y1, zf, zf + 0.004, ch=0.0, col=False)
            x = -w / 2 + 0.01; k = 0
            while x < w / 2 - 0.12:
                a = (x, y0); b = (x + 0.08, y0); c = (x + 0.08 + (y1 - y0), y1); d = (x + (y1 - y0), y1)
                cl = lambda q: (min(w / 2 - 0.01, q[0]), q[1])
                M.quad(m["schwarz"], (*cl(a), zf + 0.005), (*cl(b), zf + 0.005), (*cl(c), zf + 0.005), (*cl(d), zf + 0.005), hint=np.array([0, 0, 1.0]))
                x += 0.16
        for x in (-w / 2, w / 2 - P.ZW):                                             # Warnstreifen auch an den Pfosten unten
            M.box(m["gelb"], x + 0.005, x + P.ZW - 0.005, 0.06, 0.5, zf, zf + 0.004, ch=0.0, col=False)


P.NAME_FN = name_fn; P.mats = mats; P.FLUEGEL = fluegel; P.ZARGE_EXTRA = zarge_extra


if __name__ == "__main__":
    bs = _arg(2, list(ALT)); ls = _arg(3, list(P.LAGEN)); zs = _arg(4, P.ZUSTAENDE); log = []
    for b in bs:
        v = ALT[b][1]
        for l in ls:
            for z in zs:
                r = P.baue(b, v, l, z, OUT); log.append(r); print(r["name"], r["dreiecke"], round(r["bytes"] / 1e6, 2), "MB", flush=True)
        GRUND["an"] = True; r = P.baue(b, v, "mitte", "heil", OUT); GRUND["an"] = False; log.append(r); print(r["name"])
    os.makedirs(OUT, exist_ok=True); json.dump(log, open(os.path.join(OUT, "p44_log.json"), "w"), indent=1)
