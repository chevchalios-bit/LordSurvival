"""P66 Remaster Metall-Hofzaun 2 m mit Speerspitzen + Uebergang 1 m/2 m (alte IDs ls_block_zaun_metall_hof_2m_{ende,ecke}_1x2,
ls_block_zaun_uebergang_1m_2m_1x2; neu dazu ls_block_zaun_metall_hof_2m_gerade_1x2), Block-Bauer 2, 17.12.; Lord 16.12. 17:36
"alte Bloecke behalten, nur AAA auf 10"; Skill ls-block-remaster; Master v19 Kap. 04c/04d.
Vorlage alt_referenz/ls_block_zaun_metall_hof_2m_*.jpg, ls_block_zaun_uebergang_1m_2m_1x2.jpg (alt 1,0 x 1,99 x 0,26): anthrazit lackiert,
Vierkantpfosten 120 mm mit flacher Kappe und Schrauben, Gitterfeld aus Vierkantstaeben (~10 cm) mit Speerspitzen ueber dem Oberholm,
drei Flachholme. Uebergang: Pfosten in der Mitte, links 1-m-Zaun, rechts 2-m-Feld.
Materialien wie p65 (gemeinsame Sets, Rost dunkelbraun an Knoten, Staub unten, Gras an der Fussplatte).
Zustaende heil/verwittert/beschaedigt (oertliche Beule, ein Stab fehlt)/zerstoert (schief zur Zellmitte, Staebe gebrochen mit hellem Bruch).
IDs: <id> (Grundform = mitte heil) und <id>_<mitte|vorn|hinten>[_zustand]
Aufruf: python p66_zaun_metall_hof_2m_alt.py <ausgabe> [formen] [lagen] [zustaende]"""
import zlib, os, sys, math
import numpy as np
os.environ["LS_COLNAME"] = "-colonly"
from glbbau import Mesh, write_glb
import p65_zaun_hof_metall_alt as P65
from p48_hoftor_eisen_alt import spitze

OUT = sys.argv[1] if len(sys.argv) > 1 else "/tmp/p66"
def _arg(i, alle): return sys.argv[i].split(",") if len(sys.argv) > i and sys.argv[i] else alle

FORMEN = {"gerade": "ls_block_zaun_metall_hof_2m_gerade_1x2", "ende": "ls_block_zaun_metall_hof_2m_ende_1x2",
          "ecke": "ls_block_zaun_metall_hof_2m_ecke_1x2", "uebergang": "ls_block_zaun_uebergang_1m_2m_1x2"}
LAGEN = {"mitte": 0.0, "vorn": 0.385, "hinten": -0.385}
ZUSTAENDE = ["heil", "verwittert", "beschaedigt", "zerstoert"]
PF = 0.12                                      # Pfosten 120 mm
HOCH = dict(yu=0.10, ym=1.00, yo=1.76, ys=1.86, tip=0.07)      # 2-m-Feld
NIED = dict(yu=0.07, ym=None, yo=0.84, ys=0.93, tip=0.055)     # 1-m-Feld (Uebergang)
ST = 0.105                                     # Stababstand


class Def:
    """Punktverformung D (Beule) fuer Staebe/Holme."""
    def __init__(self, D=None): self.D = D
    def __call__(self, q):
        q = np.asarray(q, float)
        return tuple(q + (self.D(q) if self.D else 0.0))


def stab(M, mat, a, b, r, d, n=1, rost=None):
    a, b = np.asarray(a, float), np.asarray(b, float)
    pts = [d(a + (b - a) * k / n) for k in range(n + 1)]
    for k in range(n):
        M.tube(mat, pts[k], pts[k + 1], r, segs=6, col=False, caps=(k == 0 or k == n - 1))


def feld(M, m, x0, x1, f, zust, rng, d, riss=None, fehlt=()):
    """Gitterfeld in der Ebene z = 0 (lokal), Staebe ab x0 + ST/2 im Raster."""
    st = m["st"]; n = 8 if d.D else 1
    holme = [f["yu"], f["yo"]] + ([f["ym"]] if f["ym"] else [])
    xs = np.arange(x0 + ST / 2, x1 - 0.02, ST)
    for i, x in enumerate(xs):
        if i in fehlt: continue
        hs = rng.uniform(0.12, 0.24)
        if riss is not None:
            cx, cy, rx, ry = riss
            if abs(x - cx) < rx * (0.7 + 0.3 * rng.random()):                 # Stab gebrochen: Stumpf unten, oberes Stueck haengt am Oberholm, heller Bruch
                yk = cy - ry * rng.uniform(0.2, 0.8); yo = cy + ry * rng.uniform(0.2, 0.8); s_ = 1 if rng.random() < 0.6 else -1
                k1 = (x + rng.normal(0, 0.01), yk, s_ * rng.uniform(0.02, 0.08)); k2 = (x + rng.normal(0, 0.012), yo, -s_ * rng.uniform(0.02, 0.07))
                stab(M, m["staub"], (x, 0.0, 0), (x, hs, 0), 0.007, d); stab(M, m["draht"], (x, hs, 0), k1, 0.007, d, 3)
                stab(M, m["bruch"], np.array(k1) + (0, 0.004, 0), np.array(k1) + (0, 0.009, 0), 0.0072, d)
                stab(M, m["draht"], k2, (x, f["ys"], 0), 0.007, d, 3); spitze(M, m["draht"], x, f["ys"], 0.0, 0.008, f["tip"])
                stab(M, m["bruch"], np.array(k2) - (0, 0.009, 0), np.array(k2) - (0, 0.004, 0), 0.0072, d)
                continue
        stab(M, m["staub"], (x, 0.0, 0), (x, hs, 0), 0.007, d)
        stab(M, m["draht"], (x, hs, 0), (x, f["ys"], 0), 0.007, d, n)
        q = d((x, f["ys"], 0)); spitze(M, m["draht"], q[0], q[1], q[2], 0.008, f["tip"])
        if st:
            for y in holme:                                              # Lack an Knoten abgeplatzt: dunkler Rostfleck + kurzer Laeufer
                if rng.random() < (0.0, 0.34, 0.45)[st]: knotenrost(M, m, x, y, rng, d)
            if rng.random() < 0.3 * st: spitze(M, m["rost"], q[0], q[1] + 0.001, q[2], 0.0083, f["tip"] * 0.6)
    for y in holme:                                                       # Flachholme 40x8
        if riss is not None and abs(y - riss[1]) < riss[3] * 0.85:
            cx, rx = riss[0], riss[2] * rng.uniform(0.5, 0.9)
            for (a, b_) in ((x0, cx - rx), (cx + rx, x1)):
                if b_ - a > 0.03:
                    stab(M, m["lack"], (a, y, 0), (b_, y, rng.uniform(-0.03, 0.03)), 0.009, d, 3)
            continue
        nseg = max(1, int((x1 - x0) / 0.08)) if d.D else 1
        pts = [d((x0 + (x1 - x0) * k / nseg, y, 0)) for k in range(nseg + 1)]
        for k in range(nseg):
            p, q = np.array(pts[k]), np.array(pts[k + 1]); c = (p + q) / 2; L = np.linalg.norm(q - p)
            mk = M.mark(); M.box(m["lack"], -L / 2 - 0.001, L / 2 + 0.001, -0.02, 0.02, -0.0045, 0.0045, ch=0.0015, col=False)
            if st: M.box(m["staub"], -L / 2, L / 2, 0.0203, 0.0213, -0.0047, 0.0047, ch=0.0004, col=False)   # Oberseite ausgekreidet/matt
            ang = math.atan2(q[2] - p[2], q[0] - p[0]); R = np.array([[math.cos(ang), 0, -math.sin(ang)], [0, 1, 0], [math.sin(ang), 0, math.cos(ang)]])
            M.xform(mk, R, tuple(c))


def pfosten(M, m, x, z, h, rng, zust):
    st = m["st"]
    M.box(m["lack"], x - PF / 2, x + PF / 2, 0.0, h - 0.012, z - PF / 2, z + PF / 2, ch=0.004)
    M.box(m["lack"], x - PF / 2 - 0.006, x + PF / 2 + 0.006, h - 0.012, h, z - PF / 2 - 0.006, z + PF / 2 + 0.006, ch=0.003, col=False)    # Kappe
    if st: M.box(m["rost"], x - PF / 2 - 0.0008, x + PF / 2 + 0.0008, 0.068, rng.uniform(0.11, 0.17), z - PF / 2 - 0.0008, z + PF / 2 + 0.0008, ch=0.002, col=False)
    yb = 0.06                                                                 # Betonfuss (hellgrau, 200x200, 6 cm ueber Boden, Fase), Fussplatte darauf
    M.box(m["beton"], x - 0.1, x + 0.1, 0.0, yb, z - 0.1, z + 0.1, ch=0.012, col=False)
    M.box(m["fuss"], x - 0.075, x + 0.075, yb, yb + 0.008, z - 0.075, z + 0.075, ch=0.002, col=False)
    for (dx, dz) in ((-0.058, -0.058), (0.058, -0.058), (-0.058, 0.058), (0.058, 0.058)):
        M.tube(m["rost"] if st else m["stahl"], (x + dx, yb + 0.008, z + dz), (x + dx, yb + 0.017, z + dz), 0.008, segs=6, col=False)
    for y in (0.32, 1.0, h - 0.3):                                            # Schraubenpaare der Feldhalter vorn und hinten (Sechskant)
        for sx in (-0.032, 0.032):
            for sz in (1, -1):
                M.tube(m["stahl"], (x + sx, y, z + sz * PF / 2), (x + sx, y, z + sz * (PF / 2 + 0.006)), 0.0095, segs=6, col=False)
    for y in np.arange(0.2, h - 0.1, 0.36):                                   # Nietreihe auf den Seitenflaechen
        for sx in (1, -1):
            M.tube(m["stahl"], (x + sx * PF / 2, y, z), (x + sx * (PF / 2 + 0.004), y, z), 0.0065, segs=6, col=False)
    b = type("B", (), {})(); b.M = M; b.t = np.array([0.0, 0.0, z]); b.p = lambda q: np.asarray(q, float) + np.array([0, 0, z])
    P65.grasbuesche(b, m, x, rng, n=2 + st, r=(0.115, 0.15))


_M66 = {}
def mats66(zust):
    """P65-Saetze + eigener Eisenglimmer-Lack (blaeulich, leichter Glanz; Pixelmittel Pfosten alt 51/55/66 gegen neu angeglichen),
    dunkler Knotenrost, Betonfuss."""
    m = dict(P65.mats(zust)); st = m["st"]
    if st not in _M66:
        k = (0, 12, 18)[st]
        lack = P65.PH.mat("blue_metal_plate", 2.5, name="ls_zmh2_eisenglimmer" + ["", "_alt", "_kaputt"][st], tint=(64 + k, 69 + k, 80 + k), ruhig=0.55 if st == 0 else 0.3,
                          n=512, metal=0.15, rough=0.68 + 0.1 * st, dunkel=0.8, flach=0.25,   # BB1 1812b: Glanz spiegelte Himmel hellblau
                          rost_von="rusty_metal_02" if st else None, rost=(0, 0.24, 0.34)[st], rost_ton=0.6, rost_flecken=(0, 0.14, 0.2)[st], saat=66)
        rostd = P65.PH.mat("rusty_metal_02", 0.4, name="ls_zmh2_rost_dunkel", n=256, tint=(54, 38, 29), metal=0.15, rough_add=0.35, ruhig=0.15)
        beton = P65.PH.mat("concrete", 2.0, name="ls_zmh2_betonfuss" + ["", "_alt", "_kaputt"][st], n=512, metal=0.0, grau=0.75, dunkel=0.92 - 0.08 * st)
        staub = P65.PH.mat("blue_metal_plate", 1.0, name="ls_zmh2_staub" + ["", "_alt", "_kaputt"][st], tint=(98 + k, 102 + k, 108 + k), ruhig=0.6, n=256,
                           metal=0.2, rough=0.8, dunkel=0.8, flach=0.3)
        _M66[st] = dict(lack=lack, draht=lack, rost=rostd, beton=beton, staub=staub)
    m.update(_M66[st]); return m


def knotenrost(M, m, x, y, rng, d):
    """unregelmaessig aus dem Knoten wachsender dunkelbrauner Rost (kleine Ausbluehungen) + kurzer Laeufer nach unten."""
    for _ in range(int(rng.integers(2, 5))):
        a = rng.uniform(0, 2 * math.pi); L = rng.uniform(0.006, 0.016); ox, oy = rng.normal(0, 0.004), rng.normal(0, 0.006)
        stab(M, m["rost"], (x + ox, y + oy, 0.0), (x + ox + math.cos(a) * L, y + oy + math.sin(a) * L, rng.uniform(-0.003, 0.003)), rng.uniform(0.0074, 0.0088), d)
    stab(M, m["rost"], (x + rng.normal(0, 0.002), y - 0.008, 0.0068), (x + rng.normal(0, 0.003), y - rng.uniform(0.04, 0.1), 0.0068), rng.uniform(0.0014, 0.0022), d)


def baue(form, lage, zust, out, grund=False):
    idb = FORMEN[form]; zf = LAGEN[lage]
    nm = idb if grund else "%s_%s%s" % (idb, lage, "" if zust == "heil" else "_" + zust)
    rng = np.random.default_rng(zlib.crc32(repr(("p66", form, lage, zust)).encode()))
    m = mats66(zust); M = Mesh(); d = Def(); riss = None; fehlt = ()
    if zust == "beschaedigt":
        cx = rng.uniform(-0.3, 0.1); cy = rng.uniform(0.6, 1.1); amp = rng.uniform(0.09, 0.13) * (1 if zf <= 0 else -1)
        d = Def(lambda q: np.array([0.0, 0.0, amp * max(0.0, 1 - math.hypot((q[0] - cx) / 0.28, (q[1] - cy) / 0.45)) ** 0.85]))
        fehlt = (int(rng.integers(1, 6)),)
    if zust == "zerstoert":
        riss = (rng.uniform(-0.3, 0.0), rng.uniform(0.7, 1.1), rng.uniform(0.15, 0.25), rng.uniform(0.3, 0.45))
    P = Mesh()
    if form == "gerade":
        pfosten(M, m, 0.0, zf, 1.99, rng, zust); feld(P, m, -0.5, -PF / 2, HOCH, zust, rng, d, riss, fehlt); feld(P, m, PF / 2, 0.5, HOCH, zust, rng, d)
    elif form == "ende":
        xp = 0.5 - 0.105; pfosten(M, m, xp, zf, 1.99, rng, zust); feld(P, m, -0.5, xp - PF / 2, HOCH, zust, rng, d, riss, fehlt)
    elif form == "uebergang":
        pfosten(M, m, 0.0, zf, 1.99, rng, zust); feld(P, m, -0.5, -PF / 2, NIED, zust, rng, Def()); feld(P, m, PF / 2, 0.5, HOCH, zust, rng, d, riss, fehlt)
    else:
        xc = zf; pfosten(M, m, xc, zf, 1.99, rng, zust); feld(P, m, -0.5, xc - PF / 2, HOCH, zust, rng, d, riss, fehlt)
        Q = Mesh(); feld(Q, m, -0.5, zf - PF / 2, HOCH, zust, rng, Def())
        mk = ({}, 0); Q.xform(mk, np.array([[0, 0, -1.0], [0, 1, 0], [1.0, 0, 0]]), (zf, 0, 0))        # Arm 2 nach -z in der Ebene x = zf
    mk = ({}, 0); P.xform(mk, None, (0, 0, zf))
    from p46_stahltuer_alt import merge
    merge(M, P)
    if form == "ecke": merge(M, Q)
    cols = [(-0.5, 0.5, zf - 0.06, zf + 0.06)] if form != "ecke" else [(-0.5, zf + 0.06, zf - 0.06, zf + 0.06), (zf - 0.06, zf + 0.06, -0.5, zf + 0.06)]
    for (a, c, z0, z1) in cols: M.cols.append(("box", (a, c, 0.0, 2.0, z0, z1)))
    extras = dict(funktion="statisch", form=form, lage=lage, zustand=zust, block_masse=[1, 2, 1], remaster_von_alt=form != "gerade", alt_masse_m=[1.0, 1.99, 0.26],
                  textur_quelle="fab-angeglichen:blue_metal_plate (Lack anthrazit wie mat_pfosten/R7_Lackdunkel, Ton aus altem Spielbild), cc0:rusty_metal_02, cc0:stahl_verzinkt_rostadern",
                  quellen=["Poly Haven CC0 blue_metal_plate, rusty_metal_02; CC0 stahl_verzinkt_rostadern"])
    if zust == "zerstoert":
        s = 1 if zf < -0.01 else (-1 if zf > 0.01 else (1 if rng.random() < 0.5 else -1))
        a = 0.0 if form == "ecke" else min(math.radians(rng.uniform(7, 11)), math.asin(min(0.95, (0.42 + abs(zf)) / 2.05)))
        Rx = np.array([[1, 0, 0], [0, math.cos(a), -s * math.sin(a)], [0, s * math.sin(a), math.cos(a)]])
        mk = ({k: 0 for k in M.prims}, 0); M.xform(mk, None, (0, 0, -zf)); M.xform(mk, Rx, (0, 0, zf))
        M.cols[:] = [("box", (-0.5, 0.5, 0.0, 1.8, -0.5, 0.5))] if form != "ecke" else M.cols
        extras["zustand_info"] = "Feld eingedrueckt, Staebe gebrochen, Pfosten schief zur Zellmitte"
    if zust in ("beschaedigt", "zerstoert"): M.einpassen((-0.5, 0.0, -0.5), (0.5, 2.0, 0.5), rand=-0.01)
    return write_glb(os.path.join(out, nm + ".glb"), nm, M, extras=extras)


if __name__ == "__main__":
    os.makedirs(OUT, exist_ok=True)
    for f in _arg(2, list(FORMEN)):
        for l in _arg(3, list(LAGEN)):
            for z in _arg(4, ZUSTAENDE):
                r = baue(f, l, z, OUT); print(r["name"], r["dreiecke"], round(r["bytes"] / 1e6, 2), "MB", flush=True)
        if not (len(sys.argv) > 3 and sys.argv[3]):
            print(baue(f, "mitte", "heil", OUT, grund=True)["name"])
