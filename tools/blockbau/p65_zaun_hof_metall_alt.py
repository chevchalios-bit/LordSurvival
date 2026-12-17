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
    lack = PH.mat("blue_metal_plate", 2.5, name="ls_zhm_anthrazit" + sfx, tint=(50, 56, 66), ruhig=0.6 if st == 0 else 0.25, n=512, metal=0.0,
                  dunkel=0.8, rough_add=0.1 + 0.12 * st, flach=0.3, rost_von="rusty_metal_02" if st else None, rost=0.16 * st, rost_fein=3, rost_ton=0.55)
    draht = PH.mat("blue_metal_plate", 1.0, name="ls_zhm_draht" + sfx, tint=(48, 54, 63), ruhig=0.7, n=256, metal=0.0, dunkel=0.8, rough_add=0.12 * st,
                   flach=0.4, rost_von="rusty_metal_02" if st else None, rost=0.22 * st, rost_fein=4, rost_ton=0.55)
    kunst = PH.farbe("ls_zhm_kunststoff", (22, 22, 24), rough=0.55)
    rost = PH.mat("rusty_metal_02", 0.5, name="ls_zhm_rost", n=256, tint=(128, 74, 40), metal=0.3, rough_add=0.2, ruhig=0.3)
    stahl = PH.mat("stahl_verzinkt_rostadern", 1.0, name="ls_zhm_schraube", n=256, tint=(150, 152, 150), metal=1.0, ruhig=0.6)
    _C[st] = dict(lack=lack, draht=draht, kunst=kunst, stahl=stahl, rost=rost, st=st)
    return _C[st]


def pfosten(b, m, x, zust, rng):
    """Flachpfosten 60x40 (x +-0,03, z -0,02..+0,02), Kappe, Fussplatte 150 mm, Schrauben auf der Front, Klemmen in Mattenebene."""
    b.kasten(x - 0.03, x + 0.03, 0.0, H + 0.04, -0.02, 0.02)
    b.kasten(x - 0.032, x + 0.032, H + 0.04, H + 0.05, -0.022, 0.022, mat=m["kunst"])
    b.kasten(x - 0.075, x + 0.075, 0.0, 0.008, -0.075, 0.075)
    for (dx, dz) in ((-0.055, -0.055), (0.055, -0.055), (-0.055, 0.055), (0.055, 0.055)):
        b.rohr((x + dx, 0.008, dz), (x + dx, 0.016, dz), 0.007, mat=m["stahl"], segs=6)
    for y in np.arange(0.16, H, 0.4):                      # Klemme (Kunststoff) + Schraube
        b.kasten(x - 0.026, x + 0.026, y - 0.03, y + 0.03, 0.02, ZM + 0.013, mat=m["kunst"])
        b.rohr((x, y, ZM + 0.013), (x, y, ZM + 0.018), 0.007, mat=m["stahl"], segs=6)


def matte(b, m, x0, x1, zust, rng, riss=None, rand_l=True, rand_r=True):
    """Doppelstabmatte von x0 bis x1 in der Ebene z = ZM. Senkrechtstaebe im 50-mm-Raster ab Zellkante (laeuft ueber Nachbarn weiter)."""
    xs = np.arange(math.ceil((x0 - 0.025) / 0.05 - 1e-6) * 0.05 + 0.025, x1 - 0.004, 0.05)
    for x in xs:
        bend = 0.0
        if zust in ("beschaedigt", "zerstoert") and rng.random() < (0.1 if zust == "beschaedigt" else 0.2):
            bend = rng.uniform(0.02, 0.06) * (1 if rng.random() < 0.5 else -1)
        if riss is not None:
            cx, cy, rx, ry = riss
            if abs(x - cx) < rx * (0.75 + 0.25 * rng.random()):                     # im Riss abgeknickt: Stuemmpfe mit Knick nach vorn/hinten
                yk = cy - ry * rng.uniform(0.25, 0.85); yo = cy + ry * rng.uniform(0.25, 0.85); s_ = 1 if rng.random() < 0.6 else -1
                b.rohr((x, 0.03, ZM), (x, max(0.05, yk - 0.06), ZM), 0.0025, mat=m["draht"], stueck=0.3, segs=5)
                b.rohr((x, max(0.05, yk - 0.06), ZM), (x + rng.normal(0, 0.01), max(0.07, yk), ZM + s_ * rng.uniform(0.02, 0.07)), 0.0025, mat=m["draht"], segs=5)
                b.rohr((x, min(H - 0.06, yo + 0.06), ZM), (x, H + 0.03, ZM), 0.0025, mat=m["draht"], stueck=0.3, segs=5)
                b.rohr((x, min(H - 0.06, yo + 0.06), ZM), (x + rng.normal(0, 0.01), yo, ZM - s_ * rng.uniform(0.02, 0.06)), 0.0025, mat=m["draht"], segs=5)
                continue
        if bend:
            yb = rng.uniform(0.4, 1.4)
            b.rohr((x, 0.03, ZM), (x, yb, ZM + bend), 0.0025, mat=m["draht"], stueck=0.3, segs=5)
            b.rohr((x, yb, ZM + bend), (x, H + 0.03, ZM), 0.0025, mat=m["draht"], stueck=0.3, segs=5)
        else:
            b.rohr((x, 0.03, ZM), (x, H + 0.03, ZM), 0.0025, mat=m["draht"], stueck=0.3, segs=5)
        if m["st"] and rng.random() < 0.35 + 0.3 * m["st"]:                       # Rost: Pulverlack am Fuss abgeplatzt (Spritzwasser), an Knoten
            b.rohr((x, 0.03, ZM), (x, rng.uniform(0.1, 0.22 + 0.12 * m["st"]), ZM), 0.0027, mat=m["rost"], segs=5)
        if m["st"]:
            for y in np.arange(0.05, H - 0.1, 0.2):
                if rng.random() < 0.06 * m["st"]: b.rohr((x, y - rng.uniform(0.01, 0.03), ZM), (x, y + 0.012, ZM), 0.0028, mat=m["rost"], segs=5)
    xa = x0 - (0.0 if not rand_l else -0.006); xb = x1 + (0.0 if not rand_r else -0.006)
    for y in list(np.arange(0.05, H - 0.1, 0.2)) + [H]:
        for s in (1, -1):
            if riss is not None:
                cx, cy, rx, ry = riss
                if abs(y - cy) < ry * 0.8:                                          # Querstaebe im Riss durchgerissen, Enden etwas aufgebogen
                    g = rx * rng.uniform(0.5, 0.95)
                    if cx - g > xa + 0.02: b.rohr((xa, y, ZM + s * 0.0055), (cx - g, y, ZM + s * 0.0055 + rng.uniform(-0.03, 0.03)), 0.003, mat=m["draht"], stueck=0.25, segs=6)
                    if cx + g < xb - 0.02: b.rohr((cx + g, y, ZM + s * 0.0055 + rng.uniform(-0.03, 0.03)), (xb, y, ZM + s * 0.0055), 0.003, mat=m["draht"], stueck=0.25, segs=6)
                    continue
            b.rohr((xa, y, ZM + s * 0.0055), (xb, y, ZM + s * 0.0055), 0.003, mat=m["draht"], stueck=0.25, segs=6)


def name(form, lage, zust, grund=False):
    base = "ls_block_zaun_hof_metall_%s_1x2" % form
    return base if grund else base + "_" + lage + ("" if zust == "heil" else "_" + zust)


def baue(form, lage, zust, out, grund=False):
    zf = LAGEN[lage]; nm = name(form, lage, zust, grund)
    rng = np.random.default_rng(zlib.crc32(repr(("zhm", form, lage, zust)).encode()))
    m = mats(zust); M = Mesh(); D = NULL_D; riss = None
    if zust == "beschaedigt":                     # Anprall: Matte eingedrueckt
        cx = rng.uniform(-0.25, 0.25); cy = rng.uniform(0.5, 1.1); amp = rng.uniform(0.12, 0.16) * (1 if zf <= 0 else -1)
        D = lambda q: np.array([0.0, 0.0, amp * max(0.0, 1 - math.hypot((q[0] - cx) / 0.45, (q[1] - cy) / 0.8)) ** 1.4 if q[2] > 0.021 else 0.0])
    if zust == "zerstoert":
        riss = (rng.uniform(-0.15, 0.15), rng.uniform(0.6, 0.95), rng.uniform(0.26, 0.36), rng.uniform(0.38, 0.52))
    b = Bau(M, m, D, t=(0, 0, zf))
    cols = []
    if form == "gerade":
        pfosten(b, m, 0.0, zust, rng); matte(b, m, -0.5, 0.5, zust, rng, riss, rand_l=False, rand_r=False)
        cols.append((-0.5, 0.5, zf - 0.03, zf + 0.04))
    elif form == "ende":
        pfosten(b, m, 0.42, zust, rng); matte(b, m, -0.5, 0.44, zust, rng, riss, rand_l=False)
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
