"""P63 Remaster Scheunentor doppel 3x3 (alte ID ls_block_scheunentor_doppel_3x3, Block-Bauer 2, 17.12.; Master v19 Kap. 04d).
Look des alten Blocks bleibt (Lord 16.12. 17:36): zwei Fluegel aus schmalen senkrechten Brettern, rotbraun gebeizt mit hellen
orangen Kratzern/Aesten, Rahmen und Sturz aus demselben Holz, vier lange VERZINKTE Langbaender (hell), Schubriegel mit Ring in
Tormitte, schmale helle Betonschwelle. Texturquelle: Poly Haven CC0 weathered_planks (= Original-Set holz_scheune der alten
Holztueren, kopiert in alt_referenz/holztueren) mit eigener Beize/Kratzern; Baender stahl_verzinkt_rostadern (Originalset alter
Stahlbloecke, CC0). Unterbau (Bretter/Riegel/Streben) aus p39.
Lagen: mitte/vorn/hinten; Zustaende heil, verwittert (Beize ausgeblichen, Baender rostig), beschaedigt (Bretter gebrochen),
zerstoert (rechter Fluegel aus dem oberen Band gerissen, verkantet, bleibt in der Zelle).
Knoten: Wurzel + "-col", Fluegel "blatt"/"blatt2" im selben Clip, Clips open/close, Ruhelage zu.
IDs: ls_block_scheunentor_doppel_3x3 (Grundform) und ls_block_scheunentor_doppel_3x3_<lage>[_zustand]
Aufruf: python p63_scheunentor_alt.py <ausgabe> [lagen] [zustaende]"""
import zlib, io
import os, sys, math, json
import numpy as np
os.environ.setdefault("LS_COLNAME", "-col")
from PIL import Image, ImageDraw, ImageFilter
from glbbau import Mesh, write_glb, Mat
import phmat as PH
import p39_fluegeltor_holz as P
import p60_holztuer_alt as P60

OUT = sys.argv[1] if len(sys.argv) > 1 else "/tmp/p63"
def _arg(i, alle): return sys.argv[i].split(",") if len(sys.argv) > i and sys.argv[i] else alle

LAGEN = {"mitte": 0.0, "vorn": 0.36, "hinten": -0.36}
ZUSTAENDE = ["heil", "verwittert", "beschaedigt", "zerstoert"]
W, Hh = 3, 3
P.KACHEL = 1.2; P.BB = P.KACHEL / 9.0          # alte Bretter schmal (~13 cm)
PF, PT = 0.10, 0.16                              # Rahmenpfosten Ansicht / Tiefe (alt T 0,28 inkl. Baender/Riegel)
BD = P.BD
_C = {}


def holzbild(zust):
    """Beize rotbraun auf dem Scan: dunkle Fugen bleiben, helle Holzstellen/Aeste orange; Kratzer bis aufs helle Holz (orange),
    verwittert: Beize ausgeblichen, mehr Kratzer, Grauschleier unten."""
    if zust in _C: return _C[zust]
    st = {"heil": 0.0, "verwittert": 1.0, "beschaedigt": 1.2, "zerstoert": 1.5}[zust]
    al, nm, arm = PH.lade("weathered_planks"); N = 1024
    a = np.asarray(al.resize((N, N), Image.LANCZOS), np.float32)
    lum = a.mean(2); lum = lum / lum.mean()
    rng = np.random.default_rng(zlib.crc32(("scheune" + zust).encode()))
    def rausch(c):
        return np.asarray(Image.fromarray((rng.random(c) * 255).astype(np.uint8)).resize((N, N), Image.BICUBIC), np.float32) / 255
    fade = min(0.9, 0.6 * st)                                                         # verwittert: Beize ausgeblichen, grauer Schleier
    beize = np.array((116, 60, 47), np.float32) * (1 - fade) + np.array((122, 106, 94), np.float32) * fade
    col = beize * np.clip(lum, 0.25, 1.9)[..., None] ** 0.9
    hell = np.clip((lum - np.quantile(lum, 0.86 - 0.04 * st)) / 0.25, 0, 1) * (0.55 + 0.45 * rausch((6, 14)))
    col = col * (1 - hell[..., None] * 0.75) + np.array((178, 104, 58), np.float32) * lum[..., None] * hell[..., None] * 0.75
    col *= (1 + (rausch((5, 9)) - 0.5) * 0.12)[..., None]
    lay = Image.new("RGBA", (N, N), (0, 0, 0, 0)); d = ImageDraw.Draw(lay)
    for _ in range(int(90 + 90 * st)):                                    # Schrammen laengs der Maserung (hell orange, duenn, wie alt), wenige quer
        x, y = rng.uniform(0, N), rng.uniform(0, N); L = rng.uniform(12, 70) * (1 + 0.4 * st); ang = math.pi / 2 + rng.normal(0, 0.08) if rng.random() < 0.8 else rng.normal(0, 0.4)
        d.line((x, y, x + math.cos(ang) * L, y + math.sin(ang) * L), fill=(196, 122, 70, int(rng.uniform(90, 190))), width=int(rng.integers(1, 3)))
    for _ in range(int(18 + 20 * st)):                                    # Abplatzer der Beize (flaechig orange)
        x, y, r = rng.uniform(0, N), rng.uniform(0, N), rng.uniform(3, 9) * (1 + 0.3 * st)
        pg = [(x + math.cos(t) * r * rng.uniform(0.4, 1.3), y + math.sin(t) * r * rng.uniform(0.6, 2.2)) for t in np.linspace(0, 2 * math.pi, 8)[:-1]]
        d.polygon(pg, fill=(170, 98, 56, int(rng.uniform(110, 200))))
    c = Image.fromarray(np.clip(col, 0, 255).astype(np.uint8)).convert("RGBA")
    c = Image.alpha_composite(c, lay.filter(ImageFilter.GaussianBlur(0.6))).convert("RGB")
    rough = np.asarray(arm.resize((N, N)), np.uint8).copy(); rough[..., 2] = 0
    m = Mat("ls_scheunentor_holz_%s" % zust, "x", custom=(PH._jpg(c, N, 90), PH._jpg(nm.resize((N, N)), N, 90), PH._jpg(Image.fromarray(rough), N, 88)),
            metal=1.0, rough=1.0, uv=1.0 / P.KACHEL)
    m.noatlas = True
    _C[zust] = m
    return m


def moosrand(zust, nb):
    """Feuchtrand unten (schwarzgruen) + Moos dunkel oliv, weich, in den Brettfugen und an der Unterkante hochgewachsen. Eigen (prozedural)."""
    key = ("moos", zust, nb)
    if key in _C: return _C[key]
    st = {"verwittert": 1.0, "beschaedigt": 1.15, "zerstoert": 1.4}[zust]; rng = np.random.default_rng(zlib.crc32(("moos" + zust).encode()))
    Wd, Hd = 1024, 320
    def rausch(c):
        return np.asarray(Image.fromarray((rng.random(c) * 255).astype(np.uint8)).resize((Wd, Hd), Image.BICUBIC), np.float32) / 255
    yy = np.linspace(0, 1, Hd)[:, None] * np.ones((1, Wd)); hoch = 1 - yy                 # v 0 oben (0,45 m), 1 = Unterkante
    xx = np.ones((Hd, 1)) * np.linspace(0, 1, Wd)[None, :]
    fr = (xx * nb) % 1.0; fuge = np.exp(-(np.minimum(fr, 1 - fr) / 0.05) ** 2)
    n1, n2, n3 = rausch((4, 20)), rausch((10, 60)), rausch((30, 160))
    reich = np.clip(hoch ** 0.5 * 0 + (1 - hoch), 0, 1)                                   # 1 unten
    feucht = np.clip(reich ** 2.2 * (0.8 + 0.5 * n1) * 1.2 - 0.05, 0, 1) * min(1.0, 0.8 * st)
    wuchs = reich ** 1.6 * (0.55 + 0.6 * n1) + fuge * reich ** 0.8 * 0.7 * (0.5 + n2)
    moos = np.clip((wuchs * (0.6 + 0.5 * n2) - 0.24) * 2.2, 0, 1) * min(1.0, 0.85 * st)
    moos = np.asarray(Image.fromarray((moos * 255).astype(np.uint8)).filter(ImageFilter.GaussianBlur(2.2)), np.float32) / 255
    col = np.zeros((Hd, Wd, 3), np.float32) + np.array((20, 24, 16))
    mc = np.array((48, 56, 26)) * (0.75 + 0.45 * n3[..., None])
    col = col * (1 - moos[..., None]) + mc * moos[..., None]
    al = np.clip(np.maximum(feucht * 0.7, moos * 0.92), 0, 1)
    bio = io.BytesIO(); Image.fromarray(np.dstack([np.clip(col, 0, 255), al * 255]).astype(np.uint8), "RGBA").save(bio, "PNG")
    nb_ = io.BytesIO(); Image.new("RGB", (8, 8), (128, 128, 255)).save(nb_, "JPEG"); ob = io.BytesIO(); Image.new("RGB", (8, 8), (255, 240, 0)).save(ob, "JPEG")
    m = Mat("ls_scheunentor_moos_%s" % zust, "x", custom=(bio.getvalue(), nb_.getvalue(), ob.getvalue()), metal=0.0, rough=1.0, alpha=1.0); m.noatlas = True
    _C[key] = m
    return m


def mats(zust):
    verw = zust != "heil"
    holz = holzbild(zust); _C["holz_akt"] = holz
    zink = PH.mat("stahl_verzinkt_rostadern", 1.0, name="ls_scheunentor_zink%s" % ("_alt" if verw else ""), n=512, tint=(184, 187, 185), metal=0.65,
                  ruhig=0.6 if not verw else 0.15, dunkel=1.0 if not verw else 0.85, rost_von="rust_coarse_01" if verw else None, rost=0.25, rost_fein=3, rost_ton=0.7)
    beton = PH.mat("concrete", 4.0, name="ls_scheunentor_schwelle%s" % ("_alt" if verw else ""), n=512, metal=0.0, dunkel=0.95 if not verw else 0.8)
    return dict(holz=holz, riegel=holz, eisen=zink, zarge=holz, beton=beton)


def frischholz():
    if "frisch" not in _C:   # frische Bruchflaeche: helles Holz (Scan aufgehellt, warm)
        _C["frisch"] = PH.mat("weathered_planks", 0.6, name="ls_scheunentor_bruch", n=512, metal=0.0, tint=(166, 122, 84), flach=0.3)
    return _C["frisch"]


def splitter(B, xa, xb, yb, s, zb0, zb1, rng):
    """Laengs zur Faser gebrochene Kante: verschieden breite, spitz zulaufende Splitter (Keile), dazu duenne Fasern; frische helle Bruchfarbe."""
    frisch = frischholz(); alt = _C.get("holz_akt", frisch); w = xb - xa
    cuts = np.sort(rng.uniform(0, 1, int(rng.integers(3, 6)))); grenzen = [0.0] + list(cuts) + [1.0]
    def keil(x0, x1, z0, z1, L, xt, zt, kn, mat=None):
        mat = mat or frisch
        a = (x0, yb, z0); b = (x1, yb, z0); c = (x1, yb, z1); d = (x0, yb, z1)
        t = (xt, yb + s * L, zt + kn)
        hint_y = np.array([0, s, 0.0])
        for (p, q) in ((a, b), (b, c), (c, d), (d, a)):
            mid = (np.array(p) + np.array(q)) / 2; out = mid - np.array([(x0 + x1) / 2, yb, (z0 + z1) / 2])
            B.tri(mat, p, q, t, hint=out + hint_y * 0.3)
    for g0, g1 in zip(grenzen, grenzen[1:]):
        if g1 - g0 < 0.06: continue
        x0, x1 = xa + w * g0, xa + w * g1
        L = 0.015 + 0.12 * rng.random() ** 2.2 + (0.12 if rng.random() < 0.15 else 0.0)
        keil(x0, x1, zb0 + 0.001, zb1 - 0.001, L, rng.uniform(x0, x1), rng.uniform(zb0, zb1), rng.uniform(-0.012, 0.004), mat=alt if rng.random() < 0.45 else frisch)
    for _ in range(int(rng.integers(2, 5))):                                  # duenne Fasern
        xf = rng.uniform(xa + 0.005, xb - 0.005); zf = rng.uniform(zb0 + 0.004, zb1 - 0.004); L = rng.uniform(0.08, 0.26)
        keil(xf - 0.003, xf + 0.003, zf - 0.002, zf + 0.002, L * 0.7, xf + rng.normal(0, 0.006), zf, rng.uniform(-0.02, 0.006))
    B.box(frisch, xa + 0.001, xb - 0.001, yb - s * 0.004 if s < 0 else yb, yb if s < 0 else yb + 0.004, zb0 + 0.0015, zb1 - 0.0015, ch=0.0, col=False)   # Hirnholz frisch


def brett_bruch(B, m, xa, xb, y0, y1, zb0, zb1, slot, rng, teile):
    """Brett aus Stuecken (teile = [(a, b, splitter_unten, splitter_oben)]): Bruchenden laengs gesplittert (p60.splitter), volle Brettstaerke."""
    u0 = (P.FUGE_U + (slot % 9) / 9.0) * P.KACHEL + 0.004; dx = u0 - xa; mk = B.mark()
    for (a, b, su, so) in teile:
        if b - a < 0.04: continue
        B.box(m["holz"], xa + dx, xb + dx, a, b, zb0, zb1, ch=0.002, col=False)
        for yb, s_, on in ((a, -1, su), (b, 1, so)):
            if not on: continue
            splitter(B, xa + dx, xb + dx, yb, s_, zb0, zb1, rng)
    B.xform(mk, None, (-dx, 0.0, 0.0))


def bruchstuecke(R_, m, n, zc, rng, w):
    """abgebrochene Brettstuecke am Boden in der Zelle (Seite mit mehr Platz), flach liegend, Enden gesplittert."""
    seite = 1 if zc <= 0 else -1; za, zb = (zc + 0.12, 0.44) if seite > 0 else (-0.44, zc - 0.12)
    if zb - za < 0.12: za, zb = sorted((zc - 0.3 * seite, zc - 0.12 * seite))
    for _ in range(n):
        L = rng.uniform(0.25, 0.7); F = Mesh(); mk = F.mark()
        brett_bruch(F, m, -0.055, 0.055, -L / 2, L / 2, -BD / 2, BD / 2, int(rng.integers(0, 9)), rng, [(-L / 2, L / 2, rng.random() < 0.7, True)])
        a = rng.uniform(0, math.pi); Rx = np.array([[1, 0, 0], [0, 0, -1], [0, 1, 0]], float)
        Ry = np.array([[math.cos(a), 0, math.sin(a)], [0, 1, 0], [-math.sin(a), 0, math.cos(a)]])
        x = rng.uniform(-w / 2 + 0.4, w / 2 - 0.4); z = rng.uniform(za, zb)
        F.xform(mk, Ry @ Rx, (x, BD / 2 + 0.002 + rng.uniform(0, 0.01), z))
        Q = np.array([p for d in F.prims.values() for p in d["P"]])               # ganz in der Zelle halten
        F.xform(mk, None, (min(0.0, w / 2 - 0.02 - Q[:, 0].max()) + max(0.0, -w / 2 + 0.02 - Q[:, 0].min()), 0.0,
                           min(0.0, 0.48 - Q[:, 2].max()) + max(0.0, -0.48 - Q[:, 2].min())))
        for k, d in F.prims.items():
            if k in R_.prims:
                o = len(R_.prims[k]["P"])
                for key in ("P", "N", "T", "C", "S"): R_.prims[k].setdefault(key, []).extend(d.get(key, []))
                R_.prims[k]["I"].extend([i + o for i in d["I"]])
            else: R_.prims[k] = d


def fluegel(B, m, bw, H, sg, zust, rng):
    """wie p39.fluegel, aber Riegel/Baender auf alter Hoehe (0,35 / Mitte / H-0,3) und lange verzinkte Baender mit Kloben."""
    y0, y1 = 0.02, H
    nb = max(2, int(round(bw / P.BB))); w_ = bw / nb
    zb0, zb1 = 0.0, BD
    schad = {}                                               # Brett k -> "bruch" (Loch mit Splittern) | "weg" (fehlt ganz) | "haengt" (unten ab, haengt am oberen Nagel)
    if zust in ("beschaedigt", "zerstoert"):
        ks = list(rng.permutation(np.arange(1, nb - 1)))
        plan = ["bruch", "unten_ab"] if zust == "beschaedigt" else (["bruch", "bruch", "weg", "haengt"] if sg > 0 else ["bruch", "bruch", "unten_ab"])
        for art_, k in zip(plan, ks): schad[int(k)] = art_
    unten = []                                               # (xa, xb, ya, yb): vorhandene Brettflaeche im Fussbereich (fuer den Feuchtrand)
    for k in range(nb):
        xa, xb = k * w_ - 0.0005, (k + 1) * w_ + 0.0005
        if sg < 0: xa, xb = -xb, -xa
        slot = int(rng.integers(0, 9)); a_ = schad.get(k)
        if a_ is None: P.brett(B, m, xa, xb, y0, y1, zb0, zb1, slot, rng); unten.append((xa, xb, y0, y0 + 0.45)); continue
        if a_ == "weg": continue
        if a_ == "bruch":
            lo = rng.uniform(0.12, 0.55); hi = min(y1 - 0.3, lo + rng.uniform(0.35, 0.85))
            brett_bruch(B, m, xa, xb, y0, y1, zb0, zb1, slot, rng, [(y0, lo, False, True), (hi, y1, True, False)])
            unten.append((xa, xb, y0, min(lo - 0.03, y0 + 0.45))); unten.append((xa, xb, hi + 0.03, y0 + 0.45))
        elif a_ == "unten_ab":
            lo = rng.uniform(0.25, 0.6)
            brett_bruch(B, m, xa, xb, y0, y1, zb0, zb1, slot, rng, [(lo, y1, True, False)])
            unten.append((xa, xb, lo + 0.03, y0 + 0.45))
        elif a_ == "haengt":                                  # unteres Teil weg, oberes Stueck nur noch am oberen Riegelnagel, ausgeschwenkt
            lo = rng.uniform(0.7, 1.1); yp = H - 0.3; mk = B.mark()
            brett_bruch(B, m, xa, xb, y0, y1, zb0 + 0.006, zb1 + 0.006, slot, rng, [(lo, yp + 0.12, True, False)])
            a = math.radians(rng.uniform(9, 15)) * (1 if rng.random() < 0.5 else -1); xc = (xa + xb) / 2
            Rz = np.array([[math.cos(a), -math.sin(a), 0], [math.sin(a), math.cos(a), 0], [0, 0, 1]])
            B.xform(mk, None, (-xc, -yp, 0.0)); B.xform(mk, Rz, (xc, yp, 0.0))
            B.tube(m["eisen"], (xc, yp, zb1 + 0.006), (xc, yp, zb1 + 0.016), 0.005, segs=6, col=False)      # der eine Nagel
    zr0, zr1 = zb0 - 0.035, zb0
    rys = [0.35, round(H / 2, 3), round(H - 0.3, 3)]
    xl, xr = (0.04, bw - 0.04) if sg > 0 else (-bw + 0.04, -0.04)
    for y in rys: P.balken(B, m["riegel"], (xl + xr) / 2, y, xr - xl, 0.14, zr0, zr1, 0.0, int(rng.integers(0, 9)))
    for i in range(len(rys) - 1):
        ya, yb = rys[i] + 0.07, rys[i + 1] - 0.07
        xa, xb = (0.16, bw - 0.16) if sg > 0 else (-0.16, -bw + 0.16)
        L = math.hypot(xb - xa, yb - ya) - 0.06; a = math.atan2(yb - ya, xb - xa)
        P.balken(B, m["riegel"], (xa + xb) / 2, (ya + yb) / 2, L, 0.12, zr0, zr1, a, int(rng.integers(0, 9)))
    za = zb1 + 0.0015
    if zust != "heil":                                        # Feucht-/Moosrand unten, Rostlaeufer unter Baendern und Schrauben (Aufleger)
        _, lauf = P60.decal_mats("scheune", zust, fugen=nb, hell=True); fuss = moosrand(zust, nb)
        x0_, x1_ = (0.0, bw) if sg > 0 else (-bw, 0.0)
        for (xa, xb, ya, yb) in unten:                       # nur auf vorhandenen Brettern (kein Aufleger ueber Loechern), UV durchgehend ueber den Fluegel
            if yb - ya < 0.02: continue
            u = lambda x: (x - x0_) / (x1_ - x0_); v = lambda y: (y0 + 0.45 - y) / 0.45; z_ = zb1 + 0.0008
            B.tri(fuss, (xa, ya, z_), (xb, ya, z_), (xb, yb, z_), hint=np.array([0, 0, 1.0]), uvs=[(u(xa), v(ya)), (u(xb), v(ya)), (u(xb), v(yb))])
            B.tri(fuss, (xa, ya, z_), (xb, yb, z_), (xa, yb, z_), hint=np.array([0, 0, 1.0]), uvs=[(u(xa), v(ya)), (u(xb), v(yb)), (u(xa), v(yb))])
        for y in (rys[0], rys[-1]):
            for t in list(np.linspace(0.09, bw * 0.72 - 0.08, 6))[::2] + [0.0]:
                xl_ = sg * t; L = rng.uniform(0.12, 0.3)
                P60.aufleger(B, lauf, xl_ - 0.025, xl_ + 0.025, y - 0.026 - L, y - 0.02, zb1 + 0.0011)
    for y in (rys[0], rys[-1]):                                                           # Langband 50x5 verzinkt, ~0,72 Fluegelbreite, Spitze leicht verjuengt
        x_end = sg * bw * 0.72
        B.box(m["eisen"], min(0.0, x_end - sg * 0.05), max(0.0, x_end - sg * 0.05), y - 0.026, y + 0.026, za, za + 0.005, ch=0.0012, col=False)
        B.prism_y(m["eisen"], [(x_end - sg * 0.05, za), (x_end, za), (x_end, za + 0.005), (x_end - sg * 0.05, za + 0.005)], y - 0.016, y + 0.016, col=False)
        B.tube(m["eisen"], (0.0, y - 0.055, za + 0.006), (0.0, y + 0.055, za + 0.006), 0.013, segs=10, col=False)    # Kloben-Auge
        for t in np.linspace(0.09, bw * 0.72 - 0.08, 6):                                  # Schlossschrauben, flache Koepfe
            c = np.array([sg * t, y, za + 0.005]); B.tube(m["eisen"], c, c + np.array([0, 0, 0.003]), 0.008, segs=7, col=False)
    B.cols.append(("box", (min(0.0, sg * bw), max(0.0, sg * bw), y0, y1, zr0, zb1)))
    return rys


def name(lage, zust, grund=False):
    base = "ls_block_scheunentor_doppel_3x3"
    return base if grund else "%s_%s%s" % (base, lage, "" if zust == "heil" else "_" + zust)


def baue(lage, zust, out, grund=False):
    zc = LAGEN[lage]; nm = name(lage, zust, grund)
    rng = np.random.default_rng(zlib.crc32(repr(("sch", lage, zust)).encode()))
    m = mats(zust); R = Mesh(); w, h = W, Hh
    for x0 in (-w / 2, w / 2 - PF):                                                       # Rahmenpfosten aus Brettern (Maserung laengs)
        P.brett(R, m, x0, x0 + PF, 0.03, h - 0.16, zc - PT / 2, zc + PT / 2, int(rng.integers(0, 9)), rng)
        R.cols.append(("box", (x0, x0 + PF, 0.0, h, zc - PT / 2, zc + PT / 2)))
    P.balken(R, m["zarge"], 0.0, h - 0.08, w, 0.16, zc - PT / 2, zc + PT / 2, 0.0, 4, ch=0.006)    # Sturzbalken
    R.cols.append(("box", (-w / 2, w / 2, h - 0.16, h, zc - PT / 2, zc + PT / 2)))
    R.box(m["beton"], -w / 2, w / 2, 0.0, 0.03, zc - PT / 2 - 0.02, zc + PT / 2 + 0.02, ch=0.006, col=False)           # helle Betonschwelle
    auf = 1 if lage == "vorn" else -1
    H = h - 0.16 - 0.015; bw = (w - 2 * PF - 0.02) / 2
    zf = zc + (PT / 2 - BD if auf > 0 else -PT / 2 + 0.035)
    zf = max(-0.49 + 0.04, min(0.49 - BD, zf))
    hl, hr = -w / 2 + PF + 0.004, w / 2 - PF - 0.004
    B1 = Mesh(); fluegel(B1, m, bw, H, +1, zust, rng)
    B2 = Mesh(); fluegel(B2, m, bw, H, -1, zust, rng)
    yr = 1.12                                                                             # Schubriegel ueber den Mittelspalt + Ringgriff links
    za = BD + 0.0015
    B2.box(m["eisen"], -bw - 0.02, -bw + 0.11, yr - 0.03, yr + 0.03, za, za + 0.004, ch=0.001, col=False)               # Riegelplatte rechts
    B2.box(m["eisen"], -bw + 0.02, -bw + 0.06, yr - 0.022, yr + 0.022, za + 0.004, za + 0.02, ch=0.002, col=False)      # Fuehrung
    B2.tube(m["eisen"], (-bw - 0.06, yr, za + 0.014), (-bw + 0.09, yr, za + 0.014), 0.008, segs=10, col=False)          # Riegelstange
    B2.tube(m["eisen"], (-bw + 0.035, yr, za + 0.02), (-bw + 0.035, yr + 0.05, za + 0.03), 0.006, segs=8, col=False)    # Knebel
    B1.box(m["eisen"], bw - 0.09, bw - 0.01, yr - 0.025, yr + 0.025, za, za + 0.004, ch=0.001, col=False)                # Schliessblech links
    B1.box(m["eisen"], bw - 0.07, bw - 0.03, yr - 0.016, yr + 0.016, za + 0.004, za + 0.022, ch=0.002, col=False)        # Kloben
    rc = np.array([bw - 0.17, yr - 0.05, za + 0.012]); n = 12                                                           # Ringgriff
    pts = [rc + np.array([0.028 * math.sin(2 * math.pi * k / n), -0.028 * (1 - math.cos(2 * math.pi * k / n)), 0.0]) for k in range(n + 1)]
    for q0, q1 in zip(pts, pts[1:]): B1.tube(m["eisen"], tuple(q0), tuple(q1), 0.0045, segs=6, caps=False, col=False)
    B1.box(m["eisen"], bw - 0.185, bw - 0.155, yr - 0.06, yr - 0.03, za, za + 0.006, ch=0.001, col=False)
    if zust in ("beschaedigt", "zerstoert"): bruchstuecke(R, m, 2 if zust == "beschaedigt" else 4, zc, rng, w)
    fl = [("blatt", B1, hl, +1), ("blatt2", B2, hr, -1)]
    extras = dict(block_masse=[w, h, 1], lage=lage, zustand=zust, variante="rotbraun_gebeizt", aufschlag="aussen" if auf > 0 else "innen",
                  oeffnung_licht=[round(w - 2 * PF - 0.14, 3), round(H, 3)], remaster_von_alt=True, alt_masse_m=[3.0, 3.0, 0.277],
                  textur_quelle="cc0:weathered_planks (= Originalset holz_scheune) mit eigener Beize/Kratzern; cc0:stahl_verzinkt_rostadern (Baender); cc0:concrete (Schwelle)",
                  quellen=["Poly Haven CC0: weathered_planks, concrete, rust_coarse_01; CC0 stahl_verzinkt_rostadern (alte Stahlbloecke)"])
    if zust == "zerstoert":
        raum = 0.47 + abs(zc)
        for (n_, B_, x_, sg) in fl:
            mk = ({}, 0)
            if n_ == "blatt2":
                dz_ = -1 if zc >= 0 else 1
                oa = -dz_ * sg * min(math.radians(rng.uniform(10, 16)), math.asin(min(0.95, (raum - 0.08) / bw)))
                sack = math.radians(rng.uniform(2.5, 4.0)) * sg
            else: oa, sack = 0.0, 0.0
            Ry = np.array([[math.cos(oa), 0, math.sin(oa)], [0, 1, 0], [-math.sin(oa), 0, math.cos(oa)]])
            Rz = np.array([[math.cos(-sack), -math.sin(-sack), 0], [math.sin(-sack), math.cos(-sack), 0], [0, 0, 1]])
            B_.xform(mk, Ry @ Rz, (x_, 0.0, zf))
            P_ = np.array([p for d in B_.prims.values() for p in d["P"]])
            B_.xform(mk, None, (min(0.0, w / 2 - 0.01 - P_[:, 0].max()) + max(0.0, -w / 2 + 0.01 - P_[:, 0].min()), max(0.0, -P_[:, 1].min()),
                                min(0.0, 0.49 - P_[:, 2].max()) + max(0.0, -0.49 - P_[:, 2].min())))
            for k, d in B_.prims.items():
                if k in R.prims:
                    o = len(R.prims[k]["P"])
                    for key in ("P", "N", "T", "C", "S"): R.prims[k].setdefault(key, []).extend(d.get(key, []))
                    R.prims[k]["I"].extend([i + o for i in d["I"]])
                else: R.prims[k] = d
            R.cols.extend(B_.cols)
        R.einpassen((-w / 2, 0.0, -0.5), (w / 2, h, 0.5), rand=-0.01)
        return write_glb(os.path.join(out, nm + ".glb"), nm, R, extras=dict(extras, funktion="statisch", clips=[], zustand_info="Fluegel aus dem oberen Band gerissen, abgesackt und verkantet, Bretter fehlen"))
    T = 2.4; ks = [0.0, 0.25, 0.5, 0.75, 1.0]
    kan_o, kan_c, parts, pt = [], [], {}, {}
    for (n_, B_, x_, sg) in fl:
        ang = [auf * sg * -math.radians(95) * (1 - math.cos(math.pi * k)) / 2 for k in ks]
        q = [(0.0, math.sin(a / 2), 0.0, math.cos(a / 2)) for a in ang]
        kan_o.append(dict(node=n_, path="rotation", values=q)); kan_c.append(dict(node=n_, path="rotation", values=q[::-1]))
        parts[n_] = B_; pt[n_] = [x_, 0.0, zf]
    anims = [dict(name="open", kanaele=kan_o, times=[k * T for k in ks]), dict(name="close", kanaele=kan_c, times=[k * T for k in ks])]
    return write_glb(os.path.join(out, nm + ".glb"), nm, R, parts=parts, part_t=pt, anims=anims,
                     extras=dict(extras, funktion="animiert", clips=["open", "close"], ruhelage="zu", dauer_s=T, oeffnet="drehen",
                                 braucht_strom=False, strom_fallback="keiner", verbrauch_w=0))


if __name__ == "__main__":
    os.makedirs(OUT, exist_ok=True)
    for l in _arg(2, list(LAGEN)):
        for z in _arg(3, ZUSTAENDE):
            r = baue(l, z, OUT); print(r["name"], r["dreiecke"], round(r["bytes"] / 1e6, 2), "MB", flush=True)
    if not (len(sys.argv) > 2 and sys.argv[2]):
        r = baue("mitte", "heil", OUT, grund=True); print(r["name"])
