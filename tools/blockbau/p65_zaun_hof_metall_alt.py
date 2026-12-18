"""P65 Remaster Hof-Metallzaun (Doppelstabmatte anthrazit), alte IDs ls_block_zaun_hof_metall_{gerade,ende,ecke}_1x2 (Block-Bauer 2, 17.12.;
Lord 16.12. 17:36 "alte Bloecke behalten, nur AAA auf 10"; Skill ls-block-remaster; Master v19 Kap. 04c/04d).
Vorlage alt_referenz/ls_block_zaun_hof_metall_*_1x2.jpg (alt 1,00 x 1,90 x 0,19): Doppelstabmatte anthrazit (Senkrechtstaebe 5 mm je 50 mm,
waagerechte Doppelstaebe je ~20 cm, Staebe ragen oben ~3 cm als Spitzen ueber), Flachpfosten 60x40 anthrazit mit Schrauben auf der Front,
schwarze Kunststoffklemmen, quadratische Fussplatte. gerade: Pfosten in der Mitte, Matte laeuft ueber die ganze Zellbreite (schliesst an
Nachbarn an); ende: Pfosten am rechten Ende; ecke: Eckpfosten bei x = z = z_lage, Arme nach -x und -z (wie p40/p31).
Texturen CC0: blue_metal_plate (Lack, Ton gemessen aus dem Original), rusty_metal_02 (Rost), stahl_verzinkt_rostadern (Schrauben).
Zustaende: heil, verwittert (Lack matt, Rost an Knoten/Fuss), beschaedigt (Matte eingedrueckt, einzelne Staebe verbogen),
zerstoert (Matte aufgerissen, Staebe abgeknickt, Pfosten am Fuss zur Zellmitte gebogen; bleibt in der Zelle, statisch).
IDs: <alt-id> (Grundform = mitte heil) und <alt-id>_<mitte|vorn|hinten>[_zustand]
Aufruf: python p65_zaun_hof_metall_alt.py <ausgabe> [formen] [lagen] [zustaende]"""
import zlib, os, sys, math
import numpy as np
os.environ["LS_COLNAME"] = "-colonly"
from glbbau import Mesh, write_glb
import phmat as PH
from p40_zaun_draht import Bau, NULL_D

OUT = sys.argv[1] if len(sys.argv) > 1 else "/tmp/p65"
def _arg(i, alle): return sys.argv[i].split(",") if len(sys.argv) > i and sys.argv[i] else alle

FORMEN = ["gerade", "ende", "ecke"]
LAGEN = {"mitte": 0.0, "vorn": 0.425, "hinten": -0.425}
ZUSTAENDE = ["heil", "verwittert", "beschaedigt", "zerstoert"]
H = 1.90                     # Mattenhoehe (alt 1,902)
ZM = 0.026                   # Mattenebene vor dem Pfosten
_C = {}


def mats(zust):
    st = {"heil": 0, "verwittert": 1, "beschaedigt": 1, "zerstoert": 2}[zust]
    if st in _C: return _C[st]
    sfx = ["", "_alt", "_kaputt"][st]
    kreide = (0, 12, 18)[st]                                                     # Pulverlack ausgekreidet: heller, matter
    lack = PH.mat("blue_metal_plate", 2.5, name="ls_zhm_anthrazit" + sfx, tint=(50 + kreide, 56 + kreide, 66 + kreide - 2), ruhig=0.6 if st == 0 else 0.3, n=512,
                  metal=0.0, dunkel=0.8, rough_add=0.1 + 0.15 * st, flach=0.3,
                  rost_von="rusty_metal_02" if st else None, rost=(0, 0.24, 0.34)[st], rost_ton=0.6, rost_flecken=(0, 0.14, 0.2)[st], saat=65)   # BB1 1812b: Zustaende deutlicher
    draht = PH.mat("blue_metal_plate", 1.0, name="ls_zhm_draht" + sfx, tint=(48 + kreide, 54 + kreide, 63 + kreide - 2), ruhig=0.7, n=256, metal=0.0, dunkel=0.8,
                   rough_add=0.15 * st, flach=0.4, rost_von="rusty_metal_02" if st else None, rost=(0, 0.18, 0.32)[st], rost_ton=0.6, rost_flecken=(0, 0.08, 0.14)[st], saat=651)
    staub = PH.mat("blue_metal_plate", 1.0, name="ls_zhm_staub" + sfx, tint=(112 + kreide, 108 + kreide, 98 + kreide), ruhig=0.7, n=256, metal=0.0, dunkel=0.8,
                   rough_add=0.3, flach=0.4)                                    # Staub/Kalkspritzer am unteren Mattenrand
    kunst = klemmen_mat()
    rost = PH.mat("rusty_metal_02", 0.5, name="ls_zhm_rost", n=256, tint=(70, 46, 32), metal=0.2, rough_add=0.3, ruhig=0.2)
    fuss = PH.mat("rusty_metal_02", 0.6, name="ls_zhm_fuss" + sfx, n=256, tint=(64, 58, 52) if st == 0 else (70, 52, 40), metal=0.1, rough_add=0.35, ruhig=0.1)
    stahl = PH.mat("stahl_verzinkt_rostadern", 1.0, name="ls_zhm_schraube", n=256, tint=(150, 152, 150), metal=1.0, ruhig=0.6)
    bruch = PH.farbe("ls_zhm_bruch", (176, 178, 176), rough=0.35, metal=1.0)    # frischer heller Stahl an Rissenden
    gras = PH.farbe("ls_zhm_gras", (88, 92, 48), rough=0.9); gras.double = True
    _C[st] = dict(lack=lack, draht=draht, staub=staub, kunst=kunst, stahl=stahl, rost=rost, fuss=fuss, bruch=bruch, gras=gras, st=st)
    return _C[st]


_K = {}
def klemmen_mat():
    """Kunststoffklemme schwarz mit hellen Kratzern und Staub (prozedural, eigen)."""
    if "k" in _K: return _K["k"]
    import io
    from PIL import Image, ImageDraw
    from glbbau import Mat
    rng = np.random.default_rng(65); N = 128
    im = Image.new("RGB", (N, N), (24, 24, 26)); d = ImageDraw.Draw(im)
    for _ in range(14):
        x, y = rng.uniform(0, N, 2); a = rng.normal(0, 0.6); L = rng.uniform(6, 26)
        d.line((x, y, x + math.cos(a) * L, y + math.sin(a) * L), fill=tuple(int(v) for v in rng.uniform(70, 110, 3)), width=1)
    for _ in range(40):
        x, y = rng.uniform(0, N, 2); r = rng.uniform(1, 3); d.ellipse((x - r, y - r, x + r, y + r), fill=(52, 50, 46))
    a = io.BytesIO(); im.save(a, "JPEG", quality=90)
    nb = io.BytesIO(); Image.new("RGB", (8, 8), (128, 128, 255)).save(nb, "JPEG"); ob = io.BytesIO(); Image.new("RGB", (8, 8), (255, 150, 0)).save(ob, "JPEG")
    m = Mat("ls_zhm_kunststoff", "x", custom=(a.getvalue(), nb.getvalue(), ob.getvalue()), metal=1.0, rough=1.0, uv=8.0); m.noatlas = True
    _K["k"] = m
    return m


def grasbuesche(b, m, x, rng, n=3, r=(0.06, 0.1)):
    """ein paar Grashalme / Unkraut an der Fussplatte (doppelseitig)."""
    for _ in range(n):
        cx, cz = x + rng.choice([-1, 1]) * rng.uniform(*r), rng.uniform(-0.08, 0.08)
        cx = float(np.clip(cx, -0.41, 0.41)); cz = float(np.clip(cz, -0.41 - b.t[2], 0.41 - b.t[2]))         # in der Zelle bleiben
        for k in range(int(rng.integers(4, 8))):
            a = rng.uniform(0, 2 * math.pi); h = rng.uniform(0.07, 0.2); w = 0.006
            p0 = b.p((cx + math.cos(a) * w, 0.0, cz + math.sin(a) * w)); p1 = b.p((cx - math.cos(a) * w, 0.0, cz - math.sin(a) * w))
            tip = b.p((cx + math.cos(a + 1.6) * h * 0.35, h, cz + math.sin(a + 1.6) * h * 0.35))
            b.M.tri(m["gras"], tuple(p0), tuple(p1), tuple(tip), hint=np.array([math.cos(a + 1.6), 0, math.sin(a + 1.6)]))


def pfosten(b, m, x, zust, rng, klemme_weg=None):
    """Flachpfosten 60x40 (x +-0,03, z -0,02..+0,02), Kappe, Fussplatte 150 mm (Erd-/Spritzschmutz), Schrauben, Klemmen in Mattenebene."""
    st = m["st"]
    b.kasten(x - 0.03, x + 0.03, 0.0, H + 0.04, -0.02, 0.02)
    if st: b.kasten(x - 0.0305, x + 0.0305, 0.008, rng.uniform(0.07, 0.13), -0.0205, 0.0205, mat=m["rost"])      # Pfostenfuss abgeplatzt, rostig
    b.kasten(x - 0.032, x + 0.032, H + 0.04, H + 0.05, -0.022, 0.022, mat=m["kunst"])
    b.kasten(x - 0.075, x + 0.075, 0.0, 0.008, -0.075, 0.075, mat=m["fuss"])
    for (dx, dz) in ((-0.055, -0.055), (0.055, -0.055), (-0.055, 0.055), (0.055, 0.055)):
        b.rohr((x + dx, 0.008, dz), (x + dx, 0.016, dz), 0.007, mat=m["rost"] if st else m["stahl"], segs=6)
    grasbuesche(b, m, x, rng, n=2 + st)
    for i, y in enumerate(np.arange(0.16, H, 0.4)):                     # Klemme (Kunststoff) + Schraube
        if klemme_weg is not None and i == klemme_weg:                 # abgerissen: nur Schraubloch + Bruchrest
            b.rohr((x, y, 0.02), (x, y, 0.024), 0.004, mat=m["stahl"], segs=6)
            b.kasten(x - 0.026, x - 0.012, y - 0.03, y - 0.01, 0.02, 0.028, mat=m["kunst"])
            continue
        b.kasten(x - 0.026, x + 0.026, y - 0.03, y + 0.03, 0.02, ZM + 0.013, mat=m["kunst"])
        b.rohr((x, y, ZM + 0.013), (x, y, ZM + 0.018), 0.007, mat=m["stahl"], segs=6)


def matte(b, m, x0, x1, zust, rng, riss=None, rand_l=True, rand_r=True):
    """Doppelstabmatte von x0 bis x1 in der Ebene z = ZM. Senkrechtstaebe im 50-mm-Raster ab Zellkante (laeuft ueber Nachbarn weiter).
    Unten Staub/Kalkspritzer; ab verwittert Rost nur an Schweissknoten/Stabenden (dunkelbraun, kurze Laeufer); Rissenden hell (frischer Bruch)."""
    st = m["st"]; fein = 0.06 if not getattr(b.D, "eben", False) else 0.3
    xs = np.arange(math.ceil((x0 - 0.025) / 0.05 - 1e-6) * 0.05 + 0.025, x1 - 0.004, 0.05)
    yq = list(np.arange(0.05, H - 0.1, 0.2)) + [H]
    def ende(p, q):                                                      # heller Bruch am Stabende (Richtung p->q, Spitze bei q)
        p, q = np.asarray(p, float), np.asarray(q, float); d = q - p; d /= max(np.linalg.norm(d), 1e-6)
        b.rohr(tuple(q - d * 0.005), tuple(q), 0.0027, mat=m["bruch"], segs=5)
    for x in xs:
        hs = rng.uniform(0.12, 0.26)                                    # Staubhoehe
        if riss is not None:
            cx, cy, rx, ry = riss
            if abs(x - cx) < rx * (0.75 + 0.25 * rng.random()):                     # im Riss abgeknickt: Stuempfe mit Knick nach vorn/hinten
                yk = cy - ry * rng.uniform(0.25, 0.85); yo = cy + ry * rng.uniform(0.25, 0.85); s_ = 1 if rng.random() < 0.6 else -1
                a0 = (x, max(0.05, yk - 0.06), ZM); a1 = (x + rng.normal(0, 0.01), max(0.07, yk), ZM + s_ * rng.uniform(0.02, 0.07))
                b.rohr((x, 0.03, ZM), (x, hs, ZM), 0.0025, mat=m["staub"], segs=5)
                b.rohr((x, hs, ZM), a0, 0.0025, mat=m["draht"], stueck=0.3, segs=5); b.rohr(a0, a1, 0.0025, mat=m["draht"], segs=5); ende(a0, a1)
                c0 = (x, min(H - 0.06, yo + 0.06), ZM); c1 = (x + rng.normal(0, 0.01), yo, ZM - s_ * rng.uniform(0.02, 0.06))
                b.rohr(c0, (x, H + 0.03, ZM), 0.0025, mat=m["draht"], stueck=0.3, segs=5); b.rohr(c0, c1, 0.0025, mat=m["draht"], segs=5); ende(c0, c1)
                continue
        if zust == "zerstoert" and rng.random() < 0.2:
            bend = rng.uniform(0.02, 0.06) * (1 if rng.random() < 0.5 else -1); yb = rng.uniform(0.4, 1.4)
            b.rohr((x, 0.03, ZM), (x, hs, ZM), 0.0025, mat=m["staub"], segs=5)
            b.rohr((x, hs, ZM), (x, yb, ZM + bend), 0.0025, mat=m["draht"], stueck=0.3, segs=5)
            b.rohr((x, yb, ZM + bend), (x, H + 0.03, ZM), 0.0025, mat=m["draht"], stueck=0.3, segs=5)
        else:
            b.rohr((x, 0.03, ZM), (x, hs, ZM), 0.0025, mat=m["staub"], stueck=fein, segs=5)
            b.rohr((x, hs, ZM), (x, H + 0.03, ZM), 0.0025, mat=m["draht"], stueck=fein, segs=5)
        if st:
            if rng.random() < 0.3 * st: b.rohr((x, H + 0.012, ZM), (x, H + 0.031, ZM), 0.0027, mat=m["rost"], segs=5)       # Stabspitze
            if rng.random() < 0.25 * st: b.rohr((x, 0.03, ZM), (x, rng.uniform(0.04, 0.07), ZM), 0.0027, mat=m["rost"], segs=5)
            for y in yq:
                if rng.random() < 0.15 * st:                                           # Schweissknoten abgeplatzt + kurzer Laeufer
                    b.rohr((x - 0.009, y, ZM), (x + 0.009, y, ZM), 0.0062, mat=m["rost"], segs=6)
                    b.rohr((x, y, ZM + 0.003), (x, y - rng.uniform(0.04, 0.1), ZM + 0.003), 0.0018, mat=m["rost"], segs=4)
    xa = x0 - (0.0 if not rand_l else -0.006); xb = x1 + (0.0 if not rand_r else -0.006)
    for y in yq:
        mat = m["staub"] if y < 0.2 else m["draht"]
        for s in (1, -1):
            if riss is not None:
                cx, cy, rx, ry = riss
                if abs(y - cy) < ry * 0.8:                                          # Querstaebe im Riss durchgerissen, Enden aufgebogen, heller Bruch
                    g = rx * rng.uniform(0.5, 0.95)
                    if cx - g > xa + 0.02:
                        e = (cx - g, y, ZM + s * 0.0055 + rng.uniform(-0.03, 0.03)); b.rohr((xa, y, ZM + s * 0.0055), e, 0.003, mat=mat, stueck=0.25, segs=6); ende((xa, y, ZM), e)
                    if cx + g < xb - 0.02:
                        e = (cx + g, y, ZM + s * 0.0055 + rng.uniform(-0.03, 0.03)); b.rohr(e, (xb, y, ZM + s * 0.0055), 0.003, mat=mat, stueck=0.25, segs=6); ende((xb, y, ZM), e)
                    continue
            b.rohr((xa, y, ZM + s * 0.0055), (xb, y, ZM + s * 0.0055), 0.003, mat=mat, stueck=fein if fein < 0.1 else 0.25, segs=6)


def name(form, lage, zust, grund=False):
    base = "ls_block_zaun_hof_metall_%s_1x2" % form
    return base if grund else base + "_" + lage + ("" if zust == "heil" else "_" + zust)


def baue(form, lage, zust, out, grund=False):
    zf = LAGEN[lage]; nm = name(form, lage, zust, grund)
    rng = np.random.default_rng(zlib.crc32(repr(("zhm", form, lage, zust)).encode()))
    m = mats(zust); M = Mesh(); D = NULL_D; riss = None
    kw = None
    if zust == "beschaedigt":                     # Anprall: EINE oertliche Beule mit geknickten Staeben (Kegel), Rest gerade; Klemme abgerissen, Matte steht ab
        sgx = 1 if rng.random() < 0.5 else -1; cx = sgx * rng.uniform(0.2, 0.3); cy = rng.uniform(0.45, 0.85)
        amp = rng.uniform(0.13, 0.17) * (1 if zf <= 0 else -1); kw = int(np.argmin(np.abs(np.arange(0.16, H, 0.4) - cy)))
        yk = 0.16 + 0.4 * kw
        def D(q):
            if q[2] <= 0.021: return np.zeros(3)
            r = math.hypot((q[0] - cx) / 0.24, (q[1] - cy) / 0.34); dz = amp * max(0.0, 1 - r) ** 0.85
            ab = 0.035 * max(0.0, 1 - abs(q[0]) / 0.22) * max(0.0, 1 - abs(q[1] - yk) / 0.35) * (1 if zf <= 0 else -1)   # abstehend an der fehlenden Klemme
            return np.array([0.0, 0.0, dz + ab])
    if zust == "zerstoert":
        riss = (rng.uniform(-0.15, 0.15), rng.uniform(0.6, 0.95), rng.uniform(0.26, 0.36), rng.uniform(0.38, 0.52))
    b = Bau(M, m, D, t=(0, 0, zf))
    cols = []
    if form == "gerade":
        pfosten(b, m, 0.0, zust, rng, klemme_weg=kw); matte(b, m, -0.5, 0.5, zust, rng, riss, rand_l=False, rand_r=False)
        cols.append((-0.5, 0.5, zf - 0.03, zf + 0.04))
    elif form == "ende":
        pfosten(b, m, 0.42, zust, rng, klemme_weg=kw); matte(b, m, -0.5, 0.44, zust, rng, riss, rand_l=False)
        cols.append((-0.5, 0.45, zf - 0.03, zf + 0.04))
    else:
        xc = zf; pfosten(b, m, xc, zust, rng); matte(b, m, -0.5, xc + 0.02, zust, rng, riss, rand_l=False)
        R = np.array([[0, 0, 1], [0, 1, 0], [-1, 0, 0]], float)             # lokales x -> Welt -z, Matte auf der Aussenseite (+x)
        b2 = Bau(M, m, NULL_D, R=R, t=(xc, 0.0, zf)); L = zf + 0.5
        if L > 0.06: matte(b2, m, -0.02, L, zust if zust != "zerstoert" else "beschaedigt", rng, None, rand_r=False)
        cols.append((-0.5, xc + 0.04, zf - 0.03, zf + 0.04)); cols.append((xc - 0.03, xc + 0.04, -0.5, zf + 0.04))
    for (a, c, z0, z1) in cols: M.cols.append(("box", (a, c, 0.0, 2.0, z0, z1)))
    extras = dict(funktion="statisch", form=form, lage=lage, zustand=zust, block_masse=[1, 2, 1], remaster_von_alt=True, alt_masse_m=[1.0, 1.902, 0.19],
                  hoehe_m=H, textur_quelle="fab-angeglichen:blue_metal_plate (Lack anthrazit, Ton aus altem Spielbild), cc0:rusty_metal_02, cc0:stahl_verzinkt_rostadern",
                  quellen=["Poly Haven CC0 blue_metal_plate, rusty_metal_02; CC0 stahl_verzinkt_rostadern"])
    if zust == "zerstoert":                       # Pfosten am Fuss gebogen, Feld schief zur Zellmitte, in der Zelle
        s = 1 if zf < -0.01 else (-1 if zf > 0.01 else (1 if rng.random() < 0.5 else -1))
        a = 0.0 if form == "ecke" else min(math.radians(rng.uniform(8, 13)), math.asin(min(0.95, (0.45 + abs(zf)) / (H + 0.05))))
        roll = math.radians(rng.uniform(2, 5)) * (1 if rng.random() < 0.5 else -1)
        Rx = np.array([[1, 0, 0], [0, math.cos(a), -s * math.sin(a)], [0, s * math.sin(a), math.cos(a)]])
        Rz = np.array([[math.cos(roll), -math.sin(roll), 0], [math.sin(roll), math.cos(roll), 0], [0, 0, 1]])
        mk = ({k: 0 for k in M.prims}, 0)
        M.xform(mk, None, (0, 0, -zf)); M.xform(mk, Rx @ Rz, (0, 0, zf))
        M.cols[:] = [("box", (-0.5, 0.5, 0.0, 1.7, -0.5, 0.5))] if form != "ecke" else M.cols
        extras["zustand_info"] = "Matte aufgerissen, Staebe abgeknickt, Pfosten am Fuss gebogen"
    if zust in ("beschaedigt", "zerstoert"):
        M.einpassen((-0.5, 0.0, -0.5), (0.5, 2.0, 0.5), rand=-0.01)
    return write_glb(os.path.join(out, nm + ".glb"), nm, M, extras=extras)


if __name__ == "__main__":
    os.makedirs(OUT, exist_ok=True)
    for f in _arg(2, FORMEN):
        for l in _arg(3, list(LAGEN)):
            for z in _arg(4, ZUSTAENDE):
                r = baue(f, l, z, OUT); print(r["name"], r["dreiecke"], round(r["bytes"] / 1e6, 2), "MB", flush=True)
        if not (len(sys.argv) > 3 and sys.argv[3]):
            r = baue(f, "mitte", "heil", OUT, grund=True); print(r["name"])
