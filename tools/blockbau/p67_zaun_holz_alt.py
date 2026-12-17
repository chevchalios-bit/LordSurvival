"""P67 Remaster alter Holz-Staketenzaun 1 m (alte IDs ls_block_zaun_holz_{gerade,ende,ecke}_1x1), Block-Bauer 2, 17.12.;
Lord 16.12. 17:36 "alte Bloecke behalten, nur AAA auf 10"; Skill ls-block-remaster; Master v19 Kap. 04c/04d.
Vorlage alt_referenz/ls_block_zaun_holz_*_1x1.jpg (alt 1,00 x 0,99 x 0,15): verwittertes graues Holz (Pixelmittel alt 108/102/89),
8 Latten je Meter (~85 mm, Luecke ~40 mm) mit Dreieckspitze, ungleich hoch und leicht schief; zwei Querriegel hinten ueber die
volle Breite; Vierkantpfosten hinter den Riegeln mit verzinkter Pyramidenkappe und verzinkter Bodenhuelse; Naegel mit Rostspur.
Zustaende heil (benutzt: Risse, eine Latte schief), verwittert (dunkler, Moos/Feuchte unten, Rostlaeufer), beschaedigt (Latte fehlt,
Latte abgebrochen, Latte haengt am unteren Nagel), zerstoert (zur Zellmitte gedrueckt, viele Latten fehlen/gebrochen, bleibt in der Zelle).
IDs: <id> (Grundform = mitte heil) und <id>_<mitte|vorn|hinten>[_zustand]
Aufruf: python p67_zaun_holz_alt.py <ausgabe> [formen] [lagen] [zustaende]"""
import zlib, os, sys, math, io
import numpy as np
from PIL import Image, ImageDraw, ImageFilter
os.environ["LS_COLNAME"] = "-colonly"
from glbbau import Mesh, write_glb, Mat
import phmat as PH
from p39_fluegeltor_holz import balken, FUGE_U, KACHEL
from p60_holztuer_alt import aufleger

OUT = sys.argv[1] if len(sys.argv) > 1 else "/tmp/p67"
def _arg(i, alle): return sys.argv[i].split(",") if len(sys.argv) > i and sys.argv[i] else alle

FORMEN = {"gerade": "ls_block_zaun_holz_gerade_1x1", "ende": "ls_block_zaun_holz_ende_1x1", "ecke": "ls_block_zaun_holz_ecke_1x1"}
LAGEN = {"mitte": 0.0, "vorn": 0.42, "hinten": -0.42}
ZUSTAENDE = ["heil", "verwittert", "beschaedigt", "zerstoert"]
ST = {"heil": 0, "verwittert": 1, "beschaedigt": 1, "zerstoert": 2}
LT = 0.02                       # Lattendicke, Latten z 0..LT (aussen)
RZ = (-0.035, 0.0)              # Riegel 35 x 70 hinter den Latten
PFB = 0.08                      # Pfosten 80 x 80 hinter den Riegeln
ZM = 0.0575                     # Mitte der Tiefe (Latten vorn bis Pfosten hinten) auf z = 0 legen
RY = (0.24, 0.71)               # Riegelhoehen (Mitte)
_C = {}


def holzbild(st):
    """Graues Altholz wie alt: Scan weathered_planks entfaerbt, Ton 108/102/89, Kontrast wie alt (p10/p90 ~0,75/1,24 vom Median),
    dunkle Risse laengs der Faser, helle ausgewaschene Stellen; verwittert dunkler und gruenstichig-grau."""
    if st in _C: return _C[st]
    al, nm, arm = PH.lade("weathered_planks"); N = 1024
    a = np.asarray(al.resize((N, N), Image.LANCZOS), np.float32); lum = a.mean(2); lum = lum / np.median(lum)
    k = math.log(0.75) / math.log(max(0.2, float(np.quantile(lum, 0.1)))); lum = np.clip(lum, 0.05, 3) ** k
    lum = np.where(lum > 1.2, 1.2 + (lum - 1.2) * 0.25, lum)                  # weisse Farbreste des Scans daempfen (alt ohne Farbe)
    rng = np.random.default_rng(zlib.crc32(("p67holz%d" % st).encode()))
    def rausch(c):
        return np.asarray(Image.fromarray((rng.random(c) * 255).astype(np.uint8)).resize((N, N), Image.BICUBIC), np.float32) / 255
    ton = np.array(((108, 102, 89), (128, 128, 124), (116, 117, 114))[st], np.float32)      # verwittert: silbergrau ausgebleicht
    col = ton * lum[..., None] * (1 + (rausch((4, 12)) - 0.5) * 0.16)[..., None]
    warm = rausch((6, 18)) ** 3 * (0.3, 0.15, 0.1)[st]                       # Reste des braunen Holzes
    col = col * (1 - warm[..., None]) + np.array((120, 96, 72), np.float32) * lum[..., None] * warm[..., None]
    lay = Image.new("RGBA", (N, N), (0, 0, 0, 0)); d = ImageDraw.Draw(lay)
    for _ in range(int(120 + 80 * st)):                                    # Trockenrisse laengs (v), dunkel, duenn, zum Ende spitz
        x, y = rng.uniform(0, N), rng.uniform(0, N); L = rng.uniform(20, 120)
        pts = [(x + rng.normal(0, 1.2) * j / 4, y + L * j / 4) for j in range(5)]
        d.line(pts, fill=(34, 30, 26, int(rng.uniform(110, 220))), width=int(rng.integers(1, 3)))
    for _ in range(int(25 + 20 * st)):                                     # ausgewaschene helle Flecken
        x, y, r = rng.uniform(0, N), rng.uniform(0, N), rng.uniform(6, 20)
        d.ellipse((x - r * 0.5, y - r * 2, x + r * 0.5, y + r * 2), fill=(136, 132, 122, int(rng.uniform(25, 60))))
    c = Image.fromarray(np.clip(col, 0, 255).astype(np.uint8)).convert("RGBA")
    c = Image.alpha_composite(c, lay.filter(ImageFilter.GaussianBlur(0.7))).convert("RGB")
    rough = np.asarray(arm.resize((N, N)), np.uint8).copy(); rough[..., 2] = 0; rough[..., 1] = np.clip(rough[..., 1].astype(int) + 25, 0, 255)
    m = Mat("ls_zaunholz_alt_%d" % st, "x", custom=(PH._jpg(c, N, 90), PH._jpg(nm.resize((N, N)), N, 90), PH._jpg(Image.fromarray(rough), N, 88)),
            metal=1.0, rough=1.0, uv=1.0 / KACHEL)
    m.noatlas = True; _C[st] = m
    return m


def feuchte(st):
    """Feuchte-/Moosrand unten an den Latten (Alpha), v 0 oben, 1 unten."""
    key = ("feucht", st)
    if key in _C: return _C[key]
    rng = np.random.default_rng(zlib.crc32(("p67feucht%d" % st).encode())); Wd, Hd = 256, 256
    def rausch(c):
        return np.asarray(Image.fromarray((rng.random(c) * 255).astype(np.uint8)).resize((Wd, Hd), Image.BICUBIC), np.float32) / 255
    yy = np.linspace(0, 1, Hd)[:, None] * np.ones((1, Wd)); n1, n2 = rausch((5, 6)), rausch((20, 24))
    feucht = np.clip(yy ** 1.5 * (0.8 + 0.6 * n1) - 0.05, 0, 1) * (0.85 if st == 1 else 0.95)
    moos = np.clip((yy ** 2.0 * (0.6 + 0.8 * n1) * (0.5 + n2)) - 0.25, 0, 1) * 2.0
    moos = np.asarray(Image.fromarray((np.clip(moos, 0, 1) * 255).astype(np.uint8)).filter(ImageFilter.GaussianBlur(2.0)), np.float32) / 255
    col = np.zeros((Hd, Wd, 3), np.float32) + np.array((22, 25, 17)); mc = np.array((48, 56, 26)) * (0.75 + 0.5 * n2[..., None])
    mo = np.clip(moos, 0, 1)[..., None]; col = col * (1 - mo) + mc * mo
    al = np.clip(np.maximum(feucht * 0.75, moos * 0.9), 0, 1)
    bio = io.BytesIO(); Image.fromarray(np.dstack([np.clip(col, 0, 255), al * 255]).astype(np.uint8), "RGBA").save(bio, "PNG")
    nb_ = io.BytesIO(); Image.new("RGB", (8, 8), (128, 128, 255)).save(nb_, "JPEG"); ob = io.BytesIO(); Image.new("RGB", (8, 8), (255, 240, 0)).save(ob, "JPEG")
    m = Mat("ls_zaunholz_feucht_%d" % st, "x", custom=(bio.getvalue(), nb_.getvalue(), ob.getvalue()), metal=0.0, rough=1.0, alpha=1.0); m.noatlas = True
    _C[key] = m
    return m


def laeufer():
    """Rostlaeufer unter einem Nagel (Alpha), v 0 oben (Nagel), schmal nach unten auslaufend."""
    if "laeufer" in _C: return _C["laeufer"]
    rng = np.random.default_rng(7); W_, H_ = 64, 256
    xx = (np.arange(W_)[None, :] / (W_ - 1) - 0.5) * np.ones((H_, 1)); yy = np.arange(H_)[:, None] / (H_ - 1) * np.ones((1, W_))
    breite = 0.35 * (1 - yy) ** 0.7 + 0.04; a = np.clip(1 - np.abs(xx + 0.05 * np.sin(yy * 9)) / breite, 0, 1) ** 1.5 * (1 - yy) ** 0.6
    a *= 0.75 + 0.25 * rng.random((H_, W_)); col = np.zeros((H_, W_, 3)) + np.array((74, 44, 26))
    bio = io.BytesIO(); Image.fromarray(np.dstack([col, np.clip(a, 0, 1) * 220]).astype(np.uint8), "RGBA").save(bio, "PNG")
    nb_ = io.BytesIO(); Image.new("RGB", (8, 8), (128, 128, 255)).save(nb_, "JPEG"); ob = io.BytesIO(); Image.new("RGB", (8, 8), (255, 230, 0)).save(ob, "JPEG")
    m = Mat("ls_zaunholz_rostlaeufer", "x", custom=(bio.getvalue(), nb_.getvalue(), ob.getvalue()), metal=0.0, rough=1.0, alpha=1.0); m.noatlas = True
    _C["laeufer"] = m
    return m


def mats(zust):
    st = ST[zust]; verw = st > 0
    zink = PH.mat("stahl_verzinkt_rostadern", 1.0, name="ls_zaunholz_zink%s" % ("_alt" if verw else ""), n=512, tint=(176, 179, 178), metal=0.7,
                  ruhig=0.5 if not verw else 0.15, dunkel=1.0 if not verw else 0.85, rost_von="rusty_metal_02" if verw else None, rost=0.22, rost_ton=0.6,
                  rost_farbe=(0.3, 0.22, 0.18) if verw else None)
    nagel = PH.farbe("ls_zaunholz_nagel", (46, 40, 36), 0.7, 0.6)
    frisch = PH.mat("weathered_planks", 0.6, name="ls_zaunholz_bruch", n=512, metal=0.0, tint=(150, 124, 96), flach=0.3)
    gras = PH.farbe("ls_zaunholz_gras", (70, 88, 40), 0.9, 0.0); gras.double = True
    return dict(st=st, holz=holzbild(st), zink=zink, nagel=nagel, frisch=frisch, laeufer=laeufer(), feucht=feuchte(st) if verw else None, gras=gras)


def latte_bauen(M, m, xc, y0, y1, bw, rng, py=0.0, ang=0.0, bruch=None, slot=None, z=0.0):
    """Senkrechte Latte (Scan-Brett-genau), Spitze oben, gedreht um (xc, py) um ang (Rad, um z), optional oben abgebrochen bei bruch."""
    slot = int(rng.integers(0, 9)) if slot is None else slot
    u0 = (FUGE_U + (slot % 9) / 9.0) * KACHEL + 0.012 + rng.uniform(0, max(0.0, 2.0 / 9 - 0.03 - bw))
    mk = M.mark(); x0, x1 = u0, u0 + bw; ya, yb = y0 - py, (bruch if bruch is not None else y1) - py
    z = z + u0 + bw * 0.3                                                # Seitenflaechen (u = z) zeigen Brettinneres, nicht die Fuge
    M.box(m["holz"], x0, x1, ya, yb, z, z + LT, ch=0.002, col=False)
    if bruch is None:                                                   # Spitze: Dreiecke vorn/hinten + Dachflaechen
        sp = bw * rng.uniform(0.55, 0.7); xm = (x0 + x1) / 2 + rng.normal(0, 0.003)
        for zz, s in ((z + LT, 1), (z, -1)):
            M.tri(m["holz"], (x0, yb, zz), (x1, yb, zz), (xm, yb + sp, zz), hint=np.array([0, 0, s]))
        for (p, q) in (((x0, yb), (xm, yb + sp)), ((xm, yb + sp), (x1, yb))):
            n = np.array([q[1] - p[1], -(q[0] - p[0]), 0.0]); n = -n if n[1] < 0 else n
            M.quad(m["holz"], (p[0], p[1], z), (q[0], q[1], z), (q[0], q[1], z + LT), (p[0], p[1], z + LT), hint=n)
    else:                                                               # Bruch quer zur Faser: Keilsplitter + Fasern, helle Bruchfarbe
        splitter(M, m, x0, x1, yb, 1, z, z + LT, rng)
    if bruch is None and m["st"]:                                       # aufstehende Faserenden an den Spitzen
        for _ in range(int(rng.integers(1, 3 + m["st"]))):
            xf = rng.uniform(x0 + 0.01, x1 - 0.01); zf_ = rng.uniform(z + 0.003, z + LT - 0.003)
            yf = yb + sp * (1 - abs(xf - xm) / max(1e-3, (x1 - x0) / 2)) - 0.004
            keil(M, m["holz"], xf - 0.0025, xf + 0.0025, zf_ - 0.0015, zf_ + 0.0015, yf, 1, rng.uniform(0.008, 0.025), xf + rng.normal(0, 0.006), zf_ + rng.normal(0, 0.004))
    for yr in RY:                                                       # Naegel (2 je Riegel) + Rostlaeufer ab verwittert
        if not (ya + py < yr < yb + py): continue
        for dx in (-bw * 0.22, bw * 0.22):
            xn = (x0 + x1) / 2 + dx + rng.normal(0, 0.003); yn = yr - py + rng.normal(0, 0.006)
            M.tube(m["nagel"], (xn, yn, z + LT), (xn, yn, z + LT + 0.002), 0.0045, segs=8, col=False)
            if m["st"] and rng.random() < 0.55 + 0.2 * m["st"]:
                L = rng.uniform(0.03, 0.09) * (1 + 0.5 * m["st"]); bb = rng.uniform(0.007, 0.012)
                aufleger(M, m["laeufer"], xn - bb, xn + bb, yn - L, yn + 0.004, z + LT + 0.0006)
    if m["feucht"] is not None and ya + py < 0.06:
        aufleger(M, m["feucht"], x0 + 0.0005, x1 - 0.0005, ya, ya + rng.uniform(0.22, 0.36), z + LT + 0.0004)
        aufleger(M, m["feucht"], x1 - 0.0005, x0 + 0.0005, ya, ya + rng.uniform(0.22, 0.36), z - 0.0004)   # Rueckseite
    M.xform(mk, None, (-(x0 + x1) / 2, 0.0, -(u0 + bw * 0.3)))
    if ang: M.xform(mk, np.array([[math.cos(ang), -math.sin(ang), 0], [math.sin(ang), math.cos(ang), 0], [0, 0, 1]]), (0, 0, 0))
    M.xform(mk, None, (xc, py, 0.0))


def keil(M, mat, x0, x1, z0, z1, yb, s, L, xt, zt):
    """Spitzer Keil von der Grundflaeche (x0..x1, z0..z1) auf Hoehe yb nach s*L."""
    a = (x0, yb, z0); b = (x1, yb, z0); c = (x1, yb, z1); d = (x0, yb, z1); t = (xt, yb + s * L, zt)
    for (p, q) in ((a, b), (b, c), (c, d), (d, a)):
        mid = (np.array(p) + np.array(q)) / 2; out = mid - np.array([(x0 + x1) / 2, yb, (z0 + z1) / 2])
        M.tri(mat, p, q, t, hint=out + np.array([0, s * 0.3, 0.0]))


def splitter(M, m, xa, xb, yb, s, zb0, zb1, rng):
    """Laengs zur Faser gebrochene Kante (wie Scheunentor p63): Keile verschiedener Breite/Laenge, duenne Fasern, Hirnholz frisch."""
    w = xb - xa; cuts = np.sort(rng.uniform(0, 1, int(rng.integers(2, 4)))); gr = [0.0] + list(cuts) + [1.0]
    hoch = rng.permutation([0.006, 0.02, 0.045, 0.09, 0.13]); erst = True
    for i, (g0, g1) in enumerate(zip(gr, gr[1:])):
        if g1 - g0 < 0.12: continue
        x0, x1 = xa + w * g0, xa + w * g1; L = hoch[i % 5] * rng.uniform(0.7, 1.3)              # ungleich hoch, keine Krone
        keil(M, m["holz"] if (erst or rng.random() < 0.35) else m["frisch"], x0, x1, zb0 + 0.001, zb1 - 0.001, yb, s, L, rng.uniform(x0, x1), rng.uniform(zb0, zb1) + rng.uniform(-0.008, 0.003)); erst = False
    for _ in range(int(rng.integers(2, 4))):
        xf = rng.uniform(xa + 0.004, xb - 0.004); zf = rng.uniform(zb0 + 0.004, zb1 - 0.004)
        keil(M, m["frisch"], xf - 0.0025, xf + 0.0025, zf - 0.0015, zf + 0.0015, yb, s, rng.uniform(0.04, 0.14), xf + rng.normal(0, 0.005), zf + rng.uniform(-0.012, 0.004))
    M.box(m["frisch"], xa + 0.001, xb - 0.001, yb if s > 0 else yb - 0.003, yb + 0.003 if s > 0 else yb, zb0 + 0.0015, zb1 - 0.0015, ch=0.0, col=False)


def bruchstuecke(M, m, n, rng, zc):
    """abgebrochene Lattenstuecke flach am Boden IN der Zelle (beide Enden gesplittert)."""
    for _ in range(n):
        B = Mesh(); L = rng.uniform(0.18, 0.42); bw = rng.uniform(0.078, 0.09)
        latte_bauen(B, m, 0.0, 0.0, L, bw, rng, bruch=L - 0.001)
        splitter(B, m, -bw / 2, bw / 2, 0.0, -1, 0.0, LT, rng)
        a = rng.uniform(0, 2 * math.pi); Rx = np.array([[1, 0, 0], [0, 0, -1.0], [0, 1.0, 0]])                # flach hinlegen
        Ry = np.array([[math.cos(a), 0, math.sin(a)], [0, 1, 0], [-math.sin(a), 0, math.cos(a)]])
        B.xform(({}, 0), Ry @ Rx, (0, 0, 0))
        lo, hi = bounds(B); cx = rng.uniform(-0.45 - lo[0], 0.45 - hi[0]) if hi[0] - lo[0] < 0.9 else -(lo[0] + hi[0]) / 2
        cz = float(np.clip(zc + rng.uniform(-0.25, 0.25), -0.45 - lo[2], 0.45 - hi[2])); B.xform(({}, 0), None, (cx, -lo[1] + 0.001, cz))
        from p46_stahltuer_alt import merge
        merge(M, B)


def feld(M, m, xa, xb, zust, rng, plan):
    """Latten und Riegel zwischen xa und xb (lokal, Latten z 0..LT)."""
    for y in RY:                                                         # Riegel volle Feldlaenge, Maserung laengs
        balken(M, m["holz"], (xa + xb) / 2, y, xb - xa, 0.07, RZ[0], RZ[1] - 0.0005, rng.normal(0, 0.004), int(rng.integers(0, 9)))
    n = max(1, int(round((xb - xa) / 0.125))); pitch = (xb - xa) / n
    for k in range(n):
        xc = xa + pitch * (k + 0.5) + rng.normal(0, 0.006); bw = rng.uniform(0.078, 0.092)
        top = rng.uniform(0.9, 0.935); y0 = rng.uniform(0.03, 0.06); ang = math.radians(float(np.clip(rng.normal(0, 0.4), -0.6, 0.6)))
        p = plan.get(k)
        if p == "fehlt":                                                 # Latte weg: nur Nagellöcher/Stummel am unteren Riegel
            if rng.random() < 0.6: latte_bauen(M, m, xc, y0, RY[0] + 0.06, bw, rng, bruch=RY[0] + 0.06)
            continue
        if p == "bruch": latte_bauen(M, m, xc, y0, top, bw, rng, ang=ang, bruch=rng.uniform(0.45, 0.78)); continue
        if p == "haengt":                                                # oberer Nagel raus: Latte dreht um den unteren Nagel
            a = math.radians(rng.uniform(9, 14)) * (1 if rng.random() < 0.5 else -1)
            latte_bauen(M, m, xc, y0 + 0.04, top, bw, rng, py=RY[0], ang=a, z=LT + 0.003); continue   # vor den Nachbarn (haengt vorn am Nagel)
        if p == "schief":                                                # schiefe Latte vor den Nachbarn, nie in sie hinein
            latte_bauen(M, m, xc, y0, top, bw, rng, ang=math.radians(rng.uniform(1.2, 1.6)) * (1 if rng.random() < 0.5 else -1), z=0.003); continue
        latte_bauen(M, m, xc, y0, top, bw, rng, ang=ang)


def pfosten(M, m, x, z, rng):
    """Vierkantpfosten hinter den Riegeln, verzinkte Pyramidenkappe, verzinkte Bodenhuelse mit Schraube, Grasbueschel."""
    zc = RZ[0] - PFB / 2; slot = int(rng.integers(0, 9))
    u0 = (FUGE_U + (slot % 9) / 9.0) * KACHEL + 0.111; mk = M.mark()
    M.box(m["holz"], u0 - PFB / 2, u0 + PFB / 2, 0.0, 0.955, u0 - PFB / 2, u0 + PFB / 2, ch=0.004, col=False)
    M.xform(mk, None, (x - u0, 0.0, z + zc - u0))
    k = PFB / 2 + 0.006; yk = 0.955
    M.box(m["zink"], x - k, x + k, yk, yk + 0.012, z + zc - k, z + zc + k, ch=0.002, col=False)
    ap = (x, yk + 0.034, z + zc)
    for (a, b) in (((-k, -k), (k, -k)), ((k, -k), (k, k)), ((k, k), (-k, k)), ((-k, k), (-k, -k))):
        pa = (x + a[0], yk + 0.012, z + zc + a[1]); pb = (x + b[0], yk + 0.012, z + zc + b[1])
        mid = np.array([(a[0] + b[0]) / 2, 0.3, (a[1] + b[1]) / 2]); M.tri(m["zink"], pa, pb, ap, hint=mid)
    h = PFB / 2 + 0.004                                                   # Bodenhuelse (Einschlaghuelse) mit Klemmschraube
    M.box(m["zink"], x - h, x + h, 0.0, 0.13, z + zc - h, z + zc + h, ch=0.002, col=False)
    M.tube(m["nagel"], (x - h, 0.09, z + zc), (x - h - 0.008, 0.09, z + zc), 0.007, segs=6, col=False)
    M.tube(m["nagel"], (x + h, 0.09, z + zc), (x + h + 0.008, 0.09, z + zc), 0.007, segs=6, col=False)
    for _ in range(2 + m["st"]):                                          # Gras am Fuss (in der Zelle)
        cx = float(np.clip(x + rng.choice([-1, 1]) * rng.uniform(0.05, 0.09), -0.45, 0.45)); cz = float(np.clip(z + zc + rng.uniform(-0.06, 0.06), -0.45, 0.45))
        for _k in range(int(rng.integers(4, 8))):
            a = rng.uniform(0, 2 * math.pi); hh = rng.uniform(0.06, 0.17); w = 0.006
            M.tri(m["gras"], (cx + math.cos(a) * w, 0, cz + math.sin(a) * w), (cx - math.cos(a) * w, 0, cz - math.sin(a) * w),
                  (cx + math.cos(a + 1.6) * hh * 0.35, hh, cz + math.sin(a + 1.6) * hh * 0.35), hint=np.array([math.cos(a + 1.6), 0, math.sin(a + 1.6)]))


def plan_fuer(zust, n, rng):
    ks = list(rng.permutation(n)); p = {}
    wunsch = {"heil": ["schief"], "verwittert": ["schief", "schief"], "beschaedigt": ["fehlt", "bruch", "haengt"]}.get(zust)
    if wunsch is None: wunsch = [("fehlt", "bruch", "haengt", "bruch")[i % 4] for i in range(max(3, int(n * 0.55)))]
    if n < 4 and zust == "beschaedigt": wunsch = ["bruch"]                    # kurze Eckarme: nur eine Latte gebrochen
    for k, w in zip(ks, wunsch): p[k] = w
    return p


def bounds(M):
    P_ = np.array([q for d in M.prims.values() for q in d["P"]]); return P_.min(0), P_.max(0)


def baue(form, lage, zust, out, grund=False):
    from p46_stahltuer_alt import merge
    idb = FORMEN[form]; zf = LAGEN[lage]
    nm = idb if grund else "%s_%s%s" % (idb, lage, "" if zust == "heil" else "_" + zust)
    rng = np.random.default_rng(zlib.crc32(repr(("p67", form, lage, zust)).encode()))
    m = mats(zust); M = Mesh(); zl = zf + ZM                              # Lattenebene so, dass die Tiefe um zf zentriert ist
    if form in ("gerade", "ende"):
        xa, xb = -0.5, (0.5 if form == "gerade" else 0.5 - 0.005)
        xp = rng.uniform(-0.06, 0.0) if form == "gerade" else 0.5 - PFB / 2 - 0.006
        F = Mesh(); feld(F, m, xa, xb, zust, rng, plan_fuer(zust, int(round((xb - xa) / 0.125)), rng))
        F.xform(({}, 0), None, (0, 0, zl)); merge(M, F); pfosten(M, m, xp, zl, rng)
        M.cols.append(("box", (-0.5, 0.5, 0.0, 0.99, zl + RZ[0] - PFB, zl + LT)))
    else:                                                                # Ecke: Aussenflaechen bei z = c (Arm 1 nach -x) und x = c (Arm 2 nach -z), Pfosten innen in der Ecke
        c = zl + LT
        F = Mesh(); feld(F, m, -0.5, c, zust, rng, plan_fuer(zust, max(1, int(round((c + 0.5) / 0.125))), rng)); F.xform(({}, 0), None, (0, 0, zl)); merge(M, F)
        G = Mesh(); feld(G, m, -(c - LT), 0.5, zust, rng, plan_fuer(zust, max(1, int(round((c - LT + 0.5) / 0.125))), rng))
        G.xform(({}, 0), np.array([[0, 0, 1.0], [0, 1, 0], [-1.0, 0, 0]]), (c - LT, 0, 0)); merge(M, G)
        pfosten(M, m, c - LT + RZ[0] - PFB / 2, zl, rng)
        M.cols.append(("box", (-0.5, c, 0.0, 0.99, c - 0.135, c))); M.cols.append(("box", (c - 0.135, c, 0.0, 0.99, -0.5, c)))
    extras = dict(funktion="statisch", form=form, lage=lage, zustand=zust, block_masse=[1, 1, 1], remaster_von_alt=True, alt_masse_m=[1.0, 0.99, 0.145],
                  textur_quelle="fab-angeglichen:weathered_planks (alte Lattentextur unbelegt, Ton/Kontrast aus altem Spielbild 108/102/89), cc0:stahl_verzinkt_rostadern",
                  quellen=["Poly Haven CC0 weathered_planks, rusty_metal_02; CC0 stahl_verzinkt_rostadern; Feuchte/Rostlaeufer prozedural"])
    if zust == "zerstoert":                                              # zur Zellmitte gedrueckt, bleibt in der Zelle
        s = 1 if zf < -0.01 else (-1 if zf > 0.01 else (1 if rng.random() < 0.5 else -1))
        a = 0.0 if form == "ecke" else min(math.radians(rng.uniform(10, 15)), math.asin(min(0.95, (0.44 + abs(zf)) / 1.05)))
        roll = math.radians(rng.uniform(2, 4)) * (1 if rng.random() < 0.5 else -1)
        Rx = np.array([[1, 0, 0], [0, math.cos(a), -s * math.sin(a)], [0, s * math.sin(a), math.cos(a)]])
        Rz = np.array([[math.cos(roll), -math.sin(roll), 0], [math.sin(roll), math.cos(roll), 0], [0, 0, 1]])
        mk = ({k: 0 for k in M.prims}, 0); M.xform(mk, None, (0, 0, -zf)); M.xform(mk, Rx @ Rz, (0, 0, zf))
        lo, hi = bounds(M); M.xform(mk, None, (0, max(0.0, -lo[1]), 0))
        if form != "ecke": M.cols[:] = [("box", (-0.5, 0.5, 0.0, 0.85, -0.5, 0.5))]
        extras["zustand_info"] = "zur Zellmitte gedrueckt, Pfosten schief, viele Latten fehlen oder sind abgebrochen"
    if zust == "zerstoert": bruchstuecke(M, m, int(rng.integers(2, 4)), rng, (-s * 0.27) if abs(zf) < 0.01 else float(np.clip(zf + s * 0.72, -0.3, 0.3)))
    elif zust == "beschaedigt": bruchstuecke(M, m, 1, rng, 0.2 if zf <= 0 else -0.2)
    if zust in ("beschaedigt", "zerstoert"): M.einpassen((-0.5, 0.0, -0.5), (0.5, 1.0, 0.5), rand=-0.01)
    return write_glb(os.path.join(out, nm + ".glb"), nm, M, extras=extras)


if __name__ == "__main__":
    os.makedirs(OUT, exist_ok=True)
    for f in _arg(2, list(FORMEN)):
        for l in _arg(3, list(LAGEN)):
            for z in _arg(4, ZUSTAENDE):
                r = baue(f, l, z, OUT); print(r["name"], r["dreiecke"], round(r["bytes"] / 1e6, 2), "MB", flush=True)
        if not (len(sys.argv) > 3 and sys.argv[3]):
            print(baue(f, "mitte", "heil", OUT, grund=True)["name"])
