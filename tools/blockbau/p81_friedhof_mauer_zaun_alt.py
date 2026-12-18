"""P81 Remaster Friedhofsmauer mit Schmiedeeisengitter 2x2 (alte ID ls_block_friedhof_mauer_zaun_2x2), Block-Bauer 2, 18.12.;
Lord 16.12. 17:36 "alte Bloecke behalten, nur AAA auf 10"; Skill ls-block-remaster; Master v19 Kap. 04c/04d.
Vorlage alt_referenz/ls_block_friedhof_mauer_zaun_2x2.jpg (B 2,00 x H 1,94 x T 0,40; Merkmale MERKMALE_friedhof_mauer_zaun.md):
  Sandsteinsockel ~0,66 m aus grossen Quadern (zwei Lagen, versetzte Fugen, warmes Beige 127/107/80), Abdeckplatte mit Ueberstand und
  heller Oberseite; darauf schwarzes Schmiedeeisengitter: Unterholm knapp ueber der Platte, Ringband (Kreise zwischen den Staeben),
  16 Rundstaebe mit Speerspitzen, zwei Oberholme mit Lanzett-/Spitzbogenband dazwischen, an beiden Enden schraege Stuetzstreben.
Texturen: Original mat_mauer_* (Herkunft unbelegt) -> CC0 Poly Haven sandstone_blocks_04 (fugenfreier Ausschnitt, Ton angeglichen),
  Eisen = metal_plate_02 schwarz + rusty_metal_02 (wie Eisen-Hoftor p48).
Zustaende: heil (benutzt: Rostpunkte am Eisen, Rostfahnen unter den Staeben auf der Platte, Schmutz am Fuss), verwittert (Flechten/Moos
  auf der Platte, gruenschwarze Feuchte, mehr Rost), beschaedigt (Staebe verbogen, Spitze fehlt, Plattenecke abgeschlagen, Riss im Quader),
  zerstoert (Gitter zur Zellmitte geneigt und verbogen, Staebe fehlen, Platte an einem Ende abgebrochen, Quaderecke fehlt; Brocken in der
  Zelle) - alles bleibt in der Zelle (Lord 16.12. 14:07).
IDs: ls_block_friedhof_mauer_zaun_2x2 (Grundform = mitte heil) und _<mitte|vorn|hinten>[_zustand]
Aufruf: python p81_friedhof_mauer_zaun_alt.py <ausgabe> [lagen] [zustaende]"""
import zlib, io, os, sys, math
import numpy as np
os.environ["LS_COLNAME"] = "-colonly"
from PIL import Image, ImageDraw, ImageFilter
from glbbau import Mesh, Mat, write_glb
import phmat as PH
from p48_hoftor_eisen_alt import spitze
from p77_jva_sicherheitstuer_alt import jp


def rohr(M, mat, pts, r, nv=8):
    """Glattes Rundprofil entlang einer ebenen Kurve (xy, z=0) als ein Flaechenraster: keine Segmentkappen/Kerben (Pruefstelle 18.12.)."""
    pts = np.asarray(pts, float); T = np.gradient(pts, axis=0); T /= np.maximum(np.linalg.norm(T, axis=1, keepdims=True), 1e-9)
    Nn = np.stack([-T[:, 1], T[:, 0]], 1); P = []; UV = []
    for j in range(nv + 1):
        b = -2 * math.pi * j / nv; P.append([(p[0] + r * math.cos(b) * n[0], p[1] + r * math.cos(b) * n[1], r * math.sin(b)) for p, n in zip(pts, Nn)])
        UV.append([(k / max(len(pts) - 1, 1) * 0.3, j / nv * 0.05) for k in range(len(pts))])
    M.gitter(mat, P, UV)


def ring(M, mat, cx, cy, R_, r, n=32):
    """Runder Schmiedering als Torus."""
    rohr(M, mat, [(cx + R_ * math.cos(2 * math.pi * k / n), cy + R_ * math.sin(2 * math.pi * k / n)) for k in range(n + 1)], r)

OUT = sys.argv[1] if len(sys.argv) > 1 else "/tmp/p81"
def _arg(i, alle): return sys.argv[i].split(",") if len(sys.argv) > i and sys.argv[i] else alle

BASE = "ls_block_friedhof_mauer_zaun_2x2"
LAGEN = {"mitte": 0.0, "vorn": 0.3, "hinten": -0.3}
ZUSTAENDE = ["heil", "verwittert", "beschaedigt", "zerstoert"]
ST = {"heil": 0, "verwittert": 1, "beschaedigt": 1, "zerstoert": 2}
XM = 0.985                    # Mauerkoerper halbe Breite (Fuge zum Nachbarn)
TM, TP = 0.17, 0.2            # halbe Tiefe Koerper / Platte
YP0, YP1 = 0.56, 0.66         # Abdeckplatte
YU, YRG, YO1, YO2, YS = 0.76, 0.845, 1.53, 1.81, 1.81   # Unterholm, Ringband, Oberholme, Spitzenansatz
NS = 16; RS = 0.0085          # Staebe
_C = {}


def _sand_mat(var, st):
    """Sandstein: fugenfreier Ausschnitt aus sandstone_blocks_04 (Quaderfugen kommen aus der Geometrie), je Quader 3 Tonvarianten."""
    return PH.mat("sandstone_blocks_04", 3.0, name="ls_fmz_sand_%d_%d" % (var, st), n=1024, metal=0.0, tint=(136, 96, 54),
                  dunkel=(0.8, 0.74, 0.86)[var] * (1.0, 0.92, 0.84)[st], ausschnitt=(0.1, 0.43, 0.48, 0.57), rough_add=0.05)


def auflage(st, seite, rng):
    """Alpha-Aufleger fuer Mauerfront/-rueckseite (UV 0..1 ueber 2,0 x 0,66 m): Rostfahnen unter den Gitterstaeben (auf Platte und
    Plattenkante herunter), Spritzschmutz/Feuchte am Fuss, verwittert gruenschwarze Feuchte + Flechten."""
    key = ("ov", st, seite)
    if key in _C: return _C[key]
    W, H = 2048, 676
    def rr(cy, cx):
        return np.asarray(Image.fromarray((rng.random((cy, cx)) * 255).astype(np.uint8)).resize((W, H), Image.BICUBIC), np.float32) / 255
    ys = np.arange(H)[:, None] / H * 0.66; wolke = rr(6, 20) * 0.6 + rr(24, 70) * 0.4
    rgb = np.zeros((H, W, 3), np.float32); a = np.zeros((H, W), np.float32)
    def ueber(c, al):
        nonlocal rgb, a
        na = al + a * (1 - al); rgb = (c * al[..., None] + rgb * (a * (1 - al))[..., None]) / np.maximum(na, 1e-4)[..., None]; a = na
    fuss = np.clip((ys - (0.66 - 0.22 - 0.06 * st)) / 0.2 + 0.4 * (wolke - 0.5), 0, 1)
    ueber(np.broadcast_to(np.array((86, 74, 56), np.float32), rgb.shape), fuss * (0.24 + 0.08 * st))
    if st:
        feucht = np.clip((ys - 0.46) / 0.2, 0, 1) ** 1.5 * np.clip(wolke * 1.6 - 0.5, 0, 1)
        ueber(np.broadcast_to(np.array((46, 52, 36), np.float32), rgb.shape), feucht * 0.2 * st)
    lay = Image.new("RGBA", (W, H), (0, 0, 0, 0)); d = ImageDraw.Draw(lay)
    for i in range(NS):                                                                # Rostfahnen unter den Staeben ueber die Plattenkante
        if rng.random() < 0.35 - 0.1 * st: continue
        u = (-0.95 + (i + 0.5) * 1.9 / NS + 1.0) / 2.0 * W + rng.normal(0, 3); L = rng.uniform(0.04, 0.12 + 0.1 * st) / 0.66 * H
        w0 = rng.uniform(12, 22); du = 0.0
        for k in range(14):                                                            # weich auslaufende braune Fahne, oben breit
            t, t1 = k / 14, (k + 1) / 14; wa, wb = w0 * (1 - 0.8 * t), w0 * (1 - 0.8 * t1); du1 = du + rng.normal(0, 0.6)
            d.polygon([(u + du - wa / 2, L * t), (u + du + wa / 2, L * t), (u + du1 + wb / 2, L * t1), (u + du1 - wb / 2, L * t1)],
                      fill=(96, 62, 40, int(155 * (1 - t) ** 1.3))); du = du1
    for _ in range((4, 14, 22)[st]):                                                   # Flechtenpolster (graugruen) oben an der Platte, als Gruppen
        x, y = rng.uniform(0, W), rng.uniform(0, 0.12 / 0.66 * H); f = ((132, 134, 112), (104, 110, 72))[int(rng.random() < 0.5)]
        for _k in range(int(rng.integers(4, 10))):
            px, py, s = x + rng.normal(0, 9), y + rng.normal(0, 5), rng.uniform(1.5, 5)
            d.ellipse((px - s, py - s * 0.8, px + s, py + s * 0.8), fill=f + (int(rng.uniform(50, 100)),))
    la = np.asarray(lay, np.float32); a0 = la[..., 3:] / 255
    pm = np.asarray(Image.fromarray(np.clip(la[..., :3] * a0, 0, 255).astype(np.uint8)).filter(ImageFilter.GaussianBlur(3.5)), np.float32)
    am = np.asarray(Image.fromarray(la[..., 3].astype(np.uint8)).filter(ImageFilter.GaussianBlur(3.5)), np.float32) / 255
    ueber(np.clip(pm / np.maximum(am[..., None], 1e-3), 0, 255), am)
    img = Image.fromarray(np.dstack([np.clip(rgb, 0, 255), np.clip(a * 255, 0, 255)]).astype(np.uint8), "RGBA")
    hp = int(round(H * (YP1 - YP0) / 0.66)); out = []
    for teil, box in (("platte", (0, 0, W, hp)), ("koerper", (0, hp, W, H))):              # oben = Plattenkante, Rest = Mauerkoerper (je eigenes Bild)
        b0 = io.BytesIO(); img.crop(box).save(b0, "PNG")
        mm = Mat("ls_fmz_auflage_%d_%s_%s" % (st, seite, teil), "x", custom=(b0.getvalue(), jp(Image.new("RGB", (8, 8), (128, 128, 255))), jp(Image.new("RGB", (8, 8), (255, 240, 0)))),
                 metal=1.0, rough=1.0, alpha=1.0, uv=1.0)
        mm.fit = True; mm.noatlas = True; out.append(mm)
    _C[key] = out
    return out


def mats(zust):
    st = ST[zust]; r = (0.32, 0.5, 0.6)[st]
    return dict(st=st, sand=[_sand_mat(v, st) for v in range(3)],
                platte=PH.mat("sandstone_blocks_04", 3.0, name="ls_fmz_platte_%d" % st, n=1024, metal=0.0, tint=(110, 78, 46),
                              dunkel=(1.0, 0.9, 0.82)[st], ausschnitt=(0.1, 0.43, 0.48, 0.57), rough_add=0.05),
                eisen_glatt=PH.farbe("ls_fmz_eisen_glatt_%d" % st, ((34, 32, 30), (40, 34, 30), (46, 36, 30))[st], rough=0.5 + 0.12 * st, metal=0.7),
                fuge=PH.farbe("ls_fmz_fuge", (80, 70, 54), rough=0.95, metal=0.0),
                eisen=PH.mat("metal_plate_02", 2.0, name="ls_fmz_eisen_%d" % st, grau=0.85, dunkel=0.26, n=1024, metal=0.3, rough_add=0.25,
                             rost_von="rusty_metal_02", rost=r, rost_fein=5, rost_ton=0.55),
                blei=PH.farbe("ls_fmz_blei", (74, 76, 78), rough=0.6, metal=0.6),
                ov_v=auflage(st, "v", np.random.default_rng(810 + st)), ov_h=auflage(st, "h", np.random.default_rng(820 + st)))


def quader(M, m, x0, x1, y0, y1, z0, z1, var, kerbe=None):
    """Quader mit Fase; kerbe = (ecke 'lo'|'ro'|'lu'|'ru', groesse): Ecke abgeschlagen (Ersatzstueck kleiner)."""
    M.box(m["sand"][var], x0, x1, y0, y1, z0, z1, ch=0.012, col=False)


def mauer(M, m, zust, rng, zc):
    """Sandsteinsockel: Fugenmoertel-Kern, zwei Quaderlagen mit versetzten Fugen, Abdeckplatte; Brueche je Zustand."""
    M.box(m["fuge"], -XM + 0.006, XM - 0.006, 0.0, YP0, zc - TM + 0.011, zc + TM - 0.011, ch=0.0, col=False)
    lagen = ((0.0, 0.18, (0.34, 0.4, 0.3, 0.36, 0.32, 0.28)), (0.183, 0.366, (0.2, 0.36, 0.3, 0.4, 0.34, 0.38)), (0.369, YP0 - 0.003, (0.3, 0.33, 0.38, 0.29, 0.36, 0.34)))
    for (y0, y1, ls) in lagen:
        L = np.array(ls); L = L / L.sum() * (2 * XM); x = -XM
        for k, l in enumerate(L):
            var = int(rng.integers(0, 3)); xa, xb = x + 0.003, x + l - 0.003
            if zust == "zerstoert" and y0 > 0.3 and k == len(L) - 1:                   # obere Endquader: Ecke fehlt (Bruch), Rest bleibt
                M.box(m["sand"][var], xa, xb - 0.16, y0 + 0.004, y1, zc - TM, zc + TM, ch=0.012, col=False)
                M.box(m["sand"][var], xb - 0.16, xb, y0 + 0.004, y1 - 0.12, zc - TM, zc + TM - 0.05, ch=0.02, col=False)
            else:
                M.box(m["sand"][var], xa, xb, y0 + 0.003, y1, zc - TM, zc + TM, ch=0.006, col=False)
            x += l
    # Abdeckplatte (zwei Stuecke, Fuge in der Mitte), Wassernase unten
    for (xa, xb) in ((-1.0, -0.003), (0.003, 1.0)):
        if zust == "zerstoert" and xa > 0:                                               # rechtes Stueck abgebrochen: Rest schraeg abgesackt
            M.box(m["platte"], xa, 0.80, YP0, YP1, zc - TP, zc + TP, ch=0.01, col=False)
            M.box(m["platte"], 0.80, 0.86, YP0, YP1 - 0.045, zc - TP + 0.05, zc + TP - 0.08, ch=0.012, col=False)
            M.box(m["platte"], 0.80, 0.835, YP1 - 0.045, YP1 - 0.015, zc - TP + 0.09, zc + TP - 0.12, ch=0.008, col=False); continue
        if zust == "beschaedigt" and xa < 0:                                             # Ecke vorn links abgeschlagen
            M.box(m["platte"], xa + 0.12, xb, YP0, YP1, zc - TP, zc + TP, ch=0.01, col=False)
            M.box(m["platte"], xa, xa + 0.12, YP0, YP1 - 0.035, zc - TP, zc + TP - 0.07, ch=0.015, col=False)
            continue
        M.box(m["platte"], xa, xb, YP0, YP1, zc - TP, zc + TP, ch=0.01, col=False)
    for s_, ov in ((1, m["ov_v"]), (-1, m["ov_h"])):                                     # Aufleger vorn/hinten ueber Koerper + Plattenkante
        z = zc + s_ * (TP + 0.0008)
        M.box(ov[0], -1.0, 0.80 if zust == "zerstoert" else 1.0, YP0, YP1, *(sorted((z, z + s_ * 0.0004))), ch=0.0, col=False)
        z = zc + s_ * (TM + 0.0008)
        M.box(ov[1], -XM, XM, 0.0, YP0, *(sorted((z, z + s_ * 0.0004))), ch=0.0, col=False)
    M.cols.append(("box", (-1.0, 1.0, 0.0, YP1, zc - TP, zc + TP)))


def lanzette(M, mat, cx, y0, y1, bw, r):
    """Spitzbogen-Oval (Vesica) um den Stab: zwei Kreisboegen von y0 nach y1."""
    h = y1 - y0
    for sg in (-1, 1):
        pts = [(cx + sg * bw / 2 * math.sin(math.pi * t) ** 0.8, y0 + h * t) for t in np.linspace(0, 1, 25)]
        rohr(M, mat, pts, r)


def gitter(m, zust, rng):
    """Gitter lokal in der Ebene z=0, x -0,95..0,95."""
    G = Mesh(); e = m["eisen"]; xs = [-0.95 + (i + 0.5) * 1.9 / NS for i in range(NS)]
    for y, h in ((YU, 0.022), (YO1, 0.018), (YO2, 0.022)):
        G.box(e, -0.97, 0.97, y - h / 2, y + h / 2, -0.008, 0.008, ch=0.002, col=False)
    fehlt = set(); krumm = {}
    if zust == "beschaedigt":
        krumm = {int(rng.integers(2, 6)): 0.06, int(rng.integers(9, 13)): -0.05}; fehlt_spitze = {int(rng.integers(5, 10))}
    elif zust == "zerstoert":
        fehlt = {int(k) for k in rng.choice(np.arange(3, 13), 3, replace=False)}
        krumm = {int(k): rng.uniform(0.05, 0.1) * (1 if rng.random() < 0.5 else -1) for k in rng.choice(np.arange(1, 15), 4, replace=False) if int(k) not in fehlt}
        fehlt_spitze = set()
    else: fehlt_spitze = set()
    for i, x in enumerate(xs):
        if zust == "zerstoert" and i == NS - 1:                                           # ueber dem Plattenbruch: Stab ganz weg (Loch bleibt)
            continue
        if i in fehlt:                                                                    # Stab abgebrochen: Stummel unten, Rest oben, gezackte Bruchenden
            yu_, yo_ = YU + rng.uniform(0.04, 0.09), YO1 - rng.uniform(0.06, 0.12)
            G.tube(e, (x, YP1 - 0.04, 0), (x, yu_, 0), RS, segs=8, col=False); G.tube(e, (x, yo_, 0), (x, YS, 0), RS, segs=8, col=False)
            for (yb, sgn) in ((yu_, 1), (yo_, -1)):
                for q in range(3):
                    a = q * 2.1 + rng.uniform(0, 0.6); ox, oz = math.cos(a) * RS * 0.55, math.sin(a) * RS * 0.55
                    G.tube(e, (x + ox, yb, oz), (x + ox * 0.6, yb + sgn * rng.uniform(0.006, 0.016), oz * 0.6), RS * 0.42, segs=5, col=False)
            G.box(m["blei"], x - 0.016, x + 0.016, YP1 - 0.001, YP1 + 0.004, -0.016, 0.016, ch=0.002, col=False)
            if i < NS - 1 and i + 1 not in fehlt: pass
            continue
        dz = krumm.get(i, 0.0)
        if dz:                                                                            # verbogen: Knick zwischen Unter- und Oberholm
            ym = rng.uniform(1.0, 1.3)
            G.tube(e, (x, YP1 - 0.04, 0), (x, YU + 0.03, 0), RS, segs=8, col=False)
            G.tube(e, (x, YU + 0.03, 0), (x + dz * 0.3, ym, dz), RS, segs=8, col=False); G.tube(e, (x + dz * 0.3, ym, dz), (x, YO1 - 0.01, 0), RS, segs=8, col=False)
            G.tube(e, (x, YO1 - 0.01, 0), (x, YS, 0), RS, segs=8, col=False)
        else:
            G.tube(e, (x, YP1 - 0.04, 0), (x, YS, 0), RS, segs=8, col=False)
        if i not in fehlt_spitze: spitze(G, e, x, YS, 0.0, RS * 1.05, 0.11)
        lanzette(G, m["eisen_glatt"], x, YO1 + 0.012, YO2 - 0.014, 0.108, 0.0078)
        if i < NS - 1 and not (i in fehlt or i + 1 in fehlt): ring(G, m["eisen_glatt"], (x + xs[i + 1]) / 2, YRG, 0.042, 0.0062, n=24)
        G.box(m["blei"], x - 0.016, x + 0.016, YP1 - 0.001, YP1 + 0.004, -0.016, 0.016, ch=0.002, col=False)   # Bleiverguss im Stein
    for sg in (-1, 1):                                                                    # Stuetzstreben an den Enden (wie alt)
        yf = YP0 if (zust == "zerstoert" and sg > 0) else YP1                            # zerstoert rechts: Platte weg, Strebe steht auf der Krone
        G.tube(e, (sg * 0.965, yf, 0.0), (sg * 0.965, YO2, 0.0), 0.009, segs=8, col=False)
        G.tube(e, (sg * 0.965, YU, 0.0), (sg * 0.995, 1.24, 0.0), 0.007, segs=8, col=False)
        G.box(e, sg * 0.965 - 0.03, sg * 0.965 + 0.03, yf, yf + 0.006, -0.03, 0.03, ch=0.002, col=False)
    G.cols.append(("box", (-0.97, 0.97, YP1, YS + 0.12, -0.03, 0.03)))
    return G


def name(lage, zust, grund=False):
    return BASE if grund else "%s_%s%s" % (BASE, lage, "" if zust == "heil" else "_" + zust)


def baue(lage, zust, out, grund=False):
    zc = LAGEN[lage]; nm = name(lage, zust, grund); rng = np.random.default_rng(zlib.crc32(repr(("fmz", lage, zust)).encode()))
    m = mats(zust); M = Mesh(); mauer(M, m, zust, rng, zc)
    G = gitter(m, zust, rng)
    mk = ({}, 0)
    if zust == "zerstoert":                                                               # Gitter zur Zellmitte geneigt, um den Unterholm gedreht
        kipp = math.radians(8.0) * (-1 if zc > 0 else 1)
        Rx = np.array([[1, 0, 0], [0, math.cos(kipp), -math.sin(kipp)], [0, math.sin(kipp), math.cos(kipp)]])
        G.xform(mk, None, (0, -YP1, 0)); G.xform(mk, Rx, (0, YP1, 0))
        for k in range(7):                                                                 # Bruchstuecke am Fuss (verdreht, verschieden gross, in der Zelle)
            s = rng.uniform(0.02, 0.045) * (1.0 if k < 3 else 0.6); x = rng.uniform(0.87, 0.95) if k < 4 else rng.uniform(0.45, 0.76)
            z = zc + rng.uniform(-0.11, 0.11); yb = YP0 if k < 4 else YP1
            mk2 = M.mark(); M.box(m["platte" if k % 2 else "sand"][0] if k % 2 == 0 else m["platte"], -s, s, -s * 0.55, s * 0.55, -s * 0.8, s * 0.8, ch=0.008, col=False)
            ay, ax, az = rng.uniform(0, 6.28), rng.uniform(-0.5, 0.5), rng.uniform(-0.4, 0.4)
            cy_, sy_ = math.cos(ay), math.sin(ay); cx_, sx_ = math.cos(ax), math.sin(ax); cz_, sz_ = math.cos(az), math.sin(az)
            Ry = np.array([[cy_, 0, sy_], [0, 1, 0], [-sy_, 0, cy_]]); Rx2 = np.array([[1, 0, 0], [0, cx_, -sx_], [0, sx_, cx_]])
            Rz = np.array([[cz_, -sz_, 0], [sz_, cz_, 0], [0, 0, 1.0]])
            M.xform(mk2, Ry @ Rx2 @ Rz, (x, yb + s * 0.35, z))
    G.xform(mk, None, (0, 0, zc))
    from p46_stahltuer_alt import merge
    merge(M, G); M.cols.extend(G.cols)
    M.einpassen((-1.0, 0.0, -0.5), (1.0, 2.0, 0.5), rand=0.0)
    extras = dict(block_masse=[2, 2, 1], lage=lage, zustand=zust, form="gerade", remaster_von_alt=True, alt_masse_m=[2.0, 1.94, 0.4], funktion="statisch",
                  braucht_strom=False, strom_fallback="keiner", verbrauch_w=0,
                  textur_quelle="fab-angeglichen:sandstone_blocks_04 (Original mat_mauer_* Herkunft unbelegt, Ton auf Messwert 127/107/80), fab-angeglichen:metal_plate_02 + cc0:rusty_metal_02 (Eisen)",
                  quellen=["Poly Haven CC0: sandstone_blocks_04, metal_plate_02, rusty_metal_02"])
    if zust == "zerstoert": extras["zustand_info"] = "Gitter geneigt und verbogen, Staebe fehlen, Platte abgebrochen, Quaderecke fehlt"
    return write_glb(os.path.join(out, nm + ".glb"), nm, M, extras=extras)


if __name__ == "__main__":
    os.makedirs(OUT, exist_ok=True)
    for l in _arg(2, list(LAGEN)):
        for z in _arg(3, ZUSTAENDE):
            r = baue(l, z, OUT); print(r["name"], r["dreiecke"], round(r["bytes"] / 1e6, 2), "MB", flush=True)
    if not (len(sys.argv) > 2 and sys.argv[2]):
        r = baue("mitte", "heil", OUT, grund=True); print(r["name"])
