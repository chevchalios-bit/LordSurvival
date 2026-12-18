"""P88 Dachluke mit Aufstieg 1x1 alt (Remaster, Block-Bauer 2, 18.12.; Master v19 Kap. 04c/04d).
Merkmalliste Original ls_block_dachluke_aufstieg_1x1 (p10_bauteile.dachluke, 1,1 x 0,66 x 1,1):
- Form: gemauerter Aufsatzkranz (Klinker rotbraun, 0,9 im Quadrat, 0,5 hoch), darauf breite anthrazit Abdeckplatte (Ueberstand),
  darauf flacher Stahldeckel 0,96 mit Rundstab-Griff vorn.
- Farbe: Klinker rotbraun mit dunklen Brandsteinen, Platte dunkelanthrazit, Deckel blaugrau verzinkt mit orange-braunen Rostwolken.
- Funktion alt: statisch, kein Oeffnen.
Remaster: gleiche Bauart/Look, im Raster 1 x 1 (Abdeckblech 1,0 statt 1,1, Ueberstand <= 0,02), Texturen Original-CC0 aus der alten GLB
(industrie_klinker_rotbraun, ls_stahl_anthrazit, stahl_verzinkt_rostadern), Deckel NACH OBEN um die Hinterkante (Lord 16.12. 15:25),
innen dunkler Schacht mit Steigleiter (Aufstieg), Abdeckblech mit Tropfkante, Baender hinten, Zustaende heil/verwittert/beschaedigt/zerstoert
(zerstoert: Deckel aufgehebelt, verbogen, Griff abgerissen, Stein an der Ecke ausgebrochen, bleibt in der Zelle).
IDs: ls_block_dachluke_aufstieg_1x1[_verwittert|_beschaedigt|_zerstoert]. Aufruf: python p88_dachluke_alt.py <ausgabe>"""
import os, sys, math, zlib, io
import numpy as np
os.environ.setdefault("LS_COLNAME", "-col")
from glbbau import Mesh, write_glb, Mat
import phmat as PH

OUT = sys.argv[1] if len(sys.argv) > 1 else "/tmp/p88"
ZUST = ["heil", "verwittert", "beschaedigt", "zerstoert"]
K = 0.42           # Kranz halb (0,84)
KH = 0.50          # Kranzhoehe
WS = 0.115         # Wandstaerke Kranz
BL = 0.50          # Abdeckblech halb (1,0)
BY0, BY1 = KH, KH + 0.07
DL = 0.46          # Deckel halb (0,92)
DT = 0.075         # Deckelhoehe (Kasten mit Schuerze)
_R = {}


def rost_mat(zust):
    """Rostwolken wie alt (grosse weiche orange-braune Flecken) + kleine Hoefe an den Kanten; UV wie Deckeloberseite."""
    if zust in _R: return _R[zust]
    from PIL import Image, ImageDraw, ImageFilter
    st = ZUST.index(zust); rng = np.random.default_rng(880 + st)
    N = 512; q = N // 4; im = Image.new("RGBA", (N, N), (0, 0, 0, 0))
    for (u0, v0, r0) in ((0.22, 0.30, 0.16), (0.70, 0.22, 0.12), (0.45, 0.70, 0.15), (0.85, 0.75, 0.09), (0.12, 0.85, 0.08)):
        lay = Image.new("RGBA", (q, q), (0, 0, 0, 0)); d = ImageDraw.Draw(lay); r = r0 * (1 + 0.3 * st) * q
        for _ in range(14):
            cx, cy = u0 * q + rng.normal(0, r * 0.45), v0 * q + rng.normal(0, r * 0.45); rr = r * rng.uniform(0.3, 0.7)
            d.ellipse((cx - rr * rng.uniform(0.8, 1.4), cy - rr * rng.uniform(0.6, 1.1), cx + rr * rng.uniform(0.8, 1.4), cy + rr * rng.uniform(0.6, 1.1)),
                      fill=(132 - 14 * st, 72 - 8 * st, 38, int(rng.uniform(65, 110) + 20 * st)))
        im = Image.alpha_composite(im, lay.filter(ImageFilter.GaussianBlur(r * 0.28)).resize((N, N), Image.BICUBIC))
    lay = Image.new("RGBA", (q, q), (0, 0, 0, 0)); d = ImageDraw.Draw(lay)
    for _ in range(int(30 + 20 * st)):                # Kantenrost
        t = rng.random(); s = rng.integers(4); r = rng.uniform(1, 3.5) * (1 + 0.3 * st)
        u, v = [(t, 0.02), (t, 0.98), (0.02, t), (0.98, t)][s]
        d.ellipse((u * q - r, v * q - r, u * q + r, v * q + r), fill=(110, 62, 34, int(rng.uniform(90, 150))))
    im = Image.alpha_composite(im, lay.filter(ImageFilter.GaussianBlur(1.2)).resize((N, N), Image.BICUBIC))
    bio = io.BytesIO(); im.save(bio, "PNG")
    b0 = io.BytesIO(); Image.new("RGB", (8, 8), (128, 128, 255)).save(b0, "PNG")
    b1 = io.BytesIO(); Image.new("RGB", (8, 8), (255, 235, 0)).save(b1, "PNG")
    g = Mat("ls_dl_rost_%s" % zust, "x", custom=(bio.getvalue(), b0.getvalue(), b1.getvalue()), metal=0.0, rough=1.0, alpha=1.0); g.noatlas = True
    _R[zust] = g; return g


def kranz_mat(zust):
    """Spuren auf dem Klinker: Kalkausbluehungen, Schmutz von unten, ab verwittert Moos/Algen am Fuss und Rostlaeufer unter dem Blech."""
    key = "k" + zust
    if key in _R: return _R[key]
    from PIL import Image, ImageDraw, ImageFilter
    st = ZUST.index(zust); rng = np.random.default_rng(890 + st); W, Hh = 512, 300
    im = Image.new("RGBA", (W, Hh), (0, 0, 0, 0)); d = ImageDraw.Draw(im)
    yy = np.linspace(0, 1, Hh)[:, None]
    dr = np.zeros((Hh, W, 4), np.uint8); dr[..., :3] = (58, 52, 44)
    dr[..., 3] = (np.clip((yy - 0.7) / 0.3, 0, 1) ** 1.3 * (70 + 40 * st) * np.ones((1, W))).astype(np.uint8)
    im = Image.alpha_composite(im, Image.fromarray(dr))
    lay = Image.new("RGBA", (W, Hh), (0, 0, 0, 0)); d = ImageDraw.Draw(lay)
    for _ in range(int(3 + 3 * st)):                  # Kalkausbluehungen (zarte weisse Schleier, nach unten auslaufend)
        x, y = rng.uniform(0, W), rng.uniform(0.2, 0.6) * Hh; r = rng.uniform(8, 18)
        for k in range(6): d.ellipse((x - r * (1.4 - 0.15 * k), y + k * r * 0.5 - r * 0.4, x + r * (1.4 - 0.15 * k), y + k * r * 0.5 + r * 0.4), fill=(215, 212, 200, int(rng.uniform(18, 34))))
    if st:
        for _ in range(int(4 * st)):                  # Rostlaeufer vom Blech
            x = rng.uniform(0, W); L = rng.uniform(30, 90) * st; b0 = rng.uniform(8, 16)
            for k in range(10):
                f0, f1 = k / 10, (k + 1) / 10; w0, w1 = b0 * (1 - 0.5 * f0), b0 * (1 - 0.5 * f1)
                d.polygon([(x - w0 / 2, L * f0), (x + w0 / 2, L * f0), (x + w1 / 2, L * f1), (x - w1 / 2, L * f1)], fill=(104, 62, 36, int(110 * (1 - f0))))
        for _ in range(int(10 * st)):                 # Moos/Algen am Fuss
            x = rng.uniform(0, W); y = Hh * rng.uniform(0.82, 1.0); r = rng.uniform(6, 18)
            d.ellipse((x - r * 1.6, y - r * 0.6, x + r * 1.6, y + r * 0.6), fill=(62, 74, 38, int(rng.uniform(80, 150))))
    im = Image.alpha_composite(im, lay.filter(ImageFilter.GaussianBlur(5.0)))
    bio = io.BytesIO(); im.save(bio, "PNG")
    b0 = io.BytesIO(); Image.new("RGB", (8, 8), (128, 128, 255)).save(b0, "PNG")
    b1 = io.BytesIO(); Image.new("RGB", (8, 8), (255, 240, 0)).save(b1, "PNG")
    g = Mat("ls_dl_kranz_%s" % zust, "x", custom=(bio.getvalue(), b0.getvalue(), b1.getvalue()), metal=0.0, rough=1.0, alpha=1.0); g.noatlas = True
    _R[key] = g; return g


def mats(zust):
    st = ZUST.index(zust); s2 = min(st, 2)
    return dict(
        klinker=PH.mat("industrie_klinker_rotbraun", 1.0, name="ls_dl_klinker_%d" % s2, n=1024, metal=0.0, dunkel=1.0 - 0.05 * s2, rough_add=0.05 * s2),
        blech=PH.mat("ls_stahl_anthrazit", 1.0, name="ls_dl_blech_%d" % s2, n=512, metal=0.85, rough_add=0.1 * s2,
                     **(dict(rost_von="rusty_metal_02", rost=0.2 + 0.1 * s2, rost_fein=2, rost_ton=0.5) if st else {})),
        deckel=PH.mat("stahl_verzinkt_rostadern", 0.9, name="ls_dl_deckel_%d" % s2, n=1024, tint=(96, 104, 112), metal=0.9, ruhig=0.15,
                      dunkel=0.72 - 0.05 * s2, rost_von="rusty_metal_02", rost=0.06 + 0.06 * s2, rost_fein=1, rost_ton=0.7, saat=88),
        rost=rost_mat(zust), kranz=kranz_mat(zust),
        dunkel=PH.farbe("ls_dl_schacht", (22, 20, 18), rough=0.95),
        leiter=PH.mat("stahl_verzinkt_rostadern", 1.0, name="ls_dl_leiter_%d" % s2, n=256, metal=0.8, dunkel=0.9,
                      **(dict(rost_von="rusty_metal_02", rost=0.3 * s2, rost_fein=3, rost_ton=0.6) if st else {})),
        gummi=PH.farbe("ls_dl_dichtung", (20, 20, 20), rough=0.85),
        griff=PH.mat("ls_stahl_anthrazit", 1.0, name="ls_dl_griff", n=256, metal=1.0))


def aufleger(B, mat, P0, P1, P2, P3, n):
    B.tri(mat, P0, P1, P2, hint=np.array(n, float), uvs=[(0, 1), (1, 1), (1, 0)]); B.tri(mat, P0, P2, P3, hint=np.array(n, float), uvs=[(0, 1), (1, 0), (0, 0)])


def kranz(R, m, zust, rng):
    ecke = zust == "zerstoert"
    for (x0, x1, z0, z1) in ((-K, K, K - WS, K), (-K, K, -K, -K + WS), (-K, -K + WS, -K + WS, K - WS), (K - WS, K, -K + WS, K - WS)):
        R.box(m["klinker"], x0, x1, 0.0, KH, z0, z1, ch=0.006)
    if ecke:                                          # Stein an der vorderen rechten Ecke ausgebrochen (dunkle Bruchtasche)
        R.box(m["dunkel"], K - 0.13, K + 0.002, KH - 0.16, KH - 0.07, K - 0.13, K + 0.002, ch=0.0, col=False)
    e = 0.002                                         # Spuren-Aufleger auf den vier Aussenseiten
    aufleger(R, m["kranz"], (-K, 0, K + e), (K, 0, K + e), (K, KH, K + e), (-K, KH, K + e), (0, 0, 1))
    aufleger(R, m["kranz"], (K, 0, -K - e), (-K, 0, -K - e), (-K, KH, -K - e), (K, KH, -K - e), (0, 0, -1))
    aufleger(R, m["kranz"], (K + e, 0, K), (K + e, 0, -K), (K + e, KH, -K), (K + e, KH, K), (1, 0, 0))
    aufleger(R, m["kranz"], (-K - e, 0, -K), (-K - e, 0, K), (-K - e, KH, K), (-K - e, KH, -K), (-1, 0, 0))
    R.box(m["dunkel"], -K + WS, K - WS, 0.0, 0.004, -K + WS, K - WS, ch=0.0, col=False)               # dunkler Schachtgrund
    for x in (-0.2, 0.2):                                                                             # Steigleiter innen (Holme ragen als Haltebuegel hoch)
        R.box(m["leiter"], x - 0.02, x + 0.02, 0.0, KH + 0.02, -K + WS + 0.005, -K + WS + 0.065, ch=0.004, col=False)
    for y in np.arange(0.1, KH, 0.14):
        R.tube(m["leiter"], (-0.2, y, -K + WS + 0.035), (0.2, y, -K + WS + 0.035), 0.012, segs=8, col=False)
    # Abdeckblech mit Loch (Rahmen) und Tropfkante
    o = DL - 0.06
    for (x0, x1, z0, z1) in ((-BL, BL, o, BL), (-BL, BL, -BL, -o), (-BL, -o, -o, o), (o, BL, -o, o)):
        R.box(m["blech"], x0, x1, BY0, BY1, z0, z1, ch=0.004)
    for (x0, x1, z0, z1) in ((-BL, BL, BL - 0.006, BL), (-BL, BL, -BL, -BL + 0.006), (-BL, -BL + 0.006, -BL, BL), (BL - 0.006, BL, -BL, BL)):
        R.box(m["blech"], x0, x1, BY0 - 0.045, BY0, z0, z1, ch=0.001, col=False)
    if zust in ("beschaedigt", "zerstoert"):          # Tropfkante vorn eingedrueckt
        R.box(m["dunkel"], 0.05, 0.3, BY0 - 0.045, BY0 - 0.02, BL - 0.004, BL + 0.001, ch=0.0, col=False)
    R.box(m["gummi"], -o, o, BY1, BY1 + 0.004, -o, -o + 0.015, ch=0.0, col=False)
    R.cols.append(("box", (-K, K, 0.0, KH, -K, K))); R.cols.append(("box", (-BL, BL, BY0, BY1, -BL, BL)))


def deckel(D, m, zust, rng):
    """Deckel lokal: Bandachse im Ursprung (Hinterkante), Deckel z 0..2*DL, Unterseite y=0."""
    dz_ = lambda x, z: 0.0
    if zust in ("beschaedigt", "zerstoert"):
        ex = rng.choice([-1, 1]) * DL; tief = 0.03 if zust == "beschaedigt" else 0.07
        dz_ = lambda x, z: tief * max(0.0, 1 - math.hypot(x - ex, z - 2 * DL) / 0.38) ** 2
    n = 14; xs = np.linspace(-DL, DL, n + 1); zs = np.linspace(0, 2 * DL, n + 1)
    P = [[(x, DT + dz_(x, z), z) for x in xs] for z in zs]; UV = [[((x + DL) / (2 * DL), z / (2 * DL)) for x in xs] for z in zs]
    D.gitter(m["deckel"], P, UV, hint=np.array([0, 1.0, 0]))
    D.gitter(m["rost"], [[(x, y + 0.0007, z) for (x, y, z) in r] for r in P], UV, hint=np.array([0, 1.0, 0]))
    for (x0, x1, z0, z1) in ((-DL, DL, 0, 0.012), (-DL, DL, 2 * DL - 0.012, 2 * DL), (-DL, -DL + 0.012, 0, 2 * DL), (DL - 0.012, DL, 0, 2 * DL)):   # Schuerze
        D.box(m["deckel"], x0, x1, 0.0, DT + dz_((x0 + x1) / 2, (z0 + z1) / 2) - 0.001, z0, z1, ch=0.002, col=False)
    D.box(m["dunkel"], -DL + 0.012, DL - 0.012, 0.004, 0.008, 0.012, 2 * DL - 0.012, ch=0.0, col=False)   # Daemmplatte unten
    if zust != "zerstoert":                                                                                 # Rundstab-Griff vorn wie alt
        for xx in (-0.36, 0.36): D.box(m["griff"], xx - 0.012, xx + 0.012, DT * 0.3, DT * 0.75, 2 * DL, 2 * DL + 0.02, ch=0.003, col=False)
        D.tube(m["griff"], (-0.38, DT * 0.55, 2 * DL + 0.022), (0.38, DT * 0.55, 2 * DL + 0.022), 0.014, segs=10, col=False)
    else:
        D.box(m["griff"], 0.34, 0.38, DT * 0.3, DT * 0.75, 2 * DL, 2 * DL + 0.02, ch=0.003, col=False)          # Stummel
        D.tube(m["griff"], (0.36, DT * 0.55, 2 * DL + 0.022), (0.22, DT * 0.5, 2 * DL + 0.05), 0.014, segs=10, col=False)
    for xx in (-0.28, 0.28):                                                                                  # Baender hinten
        D.tube(m["griff"], (xx - 0.04, -0.002, -0.006), (xx + 0.04, -0.002, -0.006), 0.012, segs=10, col=False)
        D.box(m["griff"], xx - 0.035, xx + 0.035, DT, DT + 0.004, 0.0, 0.12, ch=0.001, col=False)
    D.cols.append(("box", (-DL, DL, 0.0, DT, 0.0, 2 * DL)))


def merge(R, D):
    for k, d in D.prims.items():
        if k in R.prims:
            o = len(R.prims[k]["P"])
            for key in ("P", "N", "T", "C", "S"): R.prims[k].setdefault(key, []).extend(d.get(key, []))
            R.prims[k]["I"].extend([i + o for i in d["I"]])
        else: R.prims[k] = d
    R.cols.extend(D.cols)


def baue(zust, out):
    nm = "ls_block_dachluke_aufstieg_1x1" + ("" if zust == "heil" else "_" + zust)
    rng = np.random.default_rng(zlib.crc32(nm.encode())); m = mats(zust); R = Mesh(); kranz(R, m, zust, rng)
    D = Mesh(); deckel(D, m, zust, rng); hz = -DL; hy = BY1 + 0.004
    for xx in (-0.28, 0.28):
        for s_ in (-1, 1): R.tube(m["griff"], (xx + s_ * 0.042, hy - 0.002, hz - 0.006), (xx + s_ * 0.07, hy - 0.002, hz - 0.006), 0.012, segs=10, col=False)
        R.tube(m["griff"], (xx - 0.075, hy - 0.002, hz - 0.006), (xx + 0.075, hy - 0.002, hz - 0.006), 0.005, segs=8, col=False)
    ex = dict(block_masse=[1, 1, 1], ausrichtung="waagerecht", lage="dach", zustand=zust, variante="dachluke_aufstieg", familie="dachluke_alt",
              remaster_von_alt=True, alt_masse_m=[1.1, 0.66, 1.1], braucht_strom=False, strom_fallback="keiner", verbrauch_w=0,
              textur_quelle="cc0:industrie_klinker_rotbraun+ls_stahl_anthrazit+stahl_verzinkt_rostadern (Original aus altem GLB), Rost cc0:rusty_metal_02",
              quellen=["alt_texturen_cc0 (aus alter GLB, CC0 laut LIZENZEN.json), Poly Haven rusty_metal_02"])
    if zust == "zerstoert":
        a_ = -math.radians(rng.uniform(26, 34)); roll = math.radians(rng.uniform(3, 6))
        Rx = np.array([[1, 0, 0], [0, math.cos(a_), -math.sin(a_)], [0, math.sin(a_), math.cos(a_)]])
        Rz = np.array([[math.cos(roll), -math.sin(roll), 0], [math.sin(roll), math.cos(roll), 0], [0, 0, 1]])
        mk = ({}, 0); D.xform(mk, Rz @ Rx, (0.0, hy, hz)); merge(R, D)
        R.einpassen((-0.5, 0.0, -0.5), (0.5, 1.0, 0.5), rand=0.005)
        os.environ["LS_COLNAME"] = "-colonly"
        r = write_glb(os.path.join(out, nm + ".glb"), nm, R, extras=dict(ex, funktion="statisch", clips=[],
                      zustand_info="Deckel aufgehebelt, Ecke verbogen, Griff abgerissen, Stein an der Ecke ausgebrochen, bleibt in der Zelle"))
        os.environ["LS_COLNAME"] = "-col"; return r
    T = 1.2; ks = [0.0, 0.3, 0.7, 1.0]
    ang = [-math.radians(105) * (1 - math.cos(math.pi * k)) / 2 for k in ks]
    q = [(math.sin(a / 2), 0.0, 0.0, math.cos(a / 2)) for a in ang]
    anims = [dict(name="open", node="blatt", path="rotation", times=[k * T for k in ks], values=q),
             dict(name="close", node="blatt", path="rotation", times=[k * T for k in ks], values=q[::-1])]
    return write_glb(os.path.join(out, nm + ".glb"), nm, R, parts={"blatt": D}, part_t={"blatt": [0.0, hy, hz]}, anims=anims,
                     extras=dict(ex, funktion="animiert", clips=["open", "close"], ruhelage="zu", dauer_s=T, oeffnet="nach_oben"))


if __name__ == "__main__":
    os.makedirs(OUT, exist_ok=True)
    for z in ZUST:
        r = baue(z, OUT); print(r["name"], r["dreiecke"], flush=True)
