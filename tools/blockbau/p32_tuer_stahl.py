"""P32 Stahltueren 1x2 als eigene Bloecke im Blockraster (Block-Bauer 2, 16.12.; Planer TK-10 Lagertuer, TKx-10 WC-Tuer, TKx-21 Lieferantentuer,
Werkstatt-Nebentuer; Master v19 Kap. 04d, S23). Der Block ist die Oeffnung (1 x 2 Zellen): Stahl-Eckzarge an den Zellkanten, Blatt 0,90 x 1,95 m
(lichter Durchgang >= 0,80 x 1,875 wie 7 Days), Laibung = Nachbar-Wandbloecke. Alles aus Poly-Haven-CC0-Scans.
Knoten (Spielvertrag): Wurzel <id> mit "<id>-col" (Zarge), Blatt "blatt" mit "blatt-col" am Bandpunkt, Clips open/close (Drehung 90 Grad),
Ruhelage zu. Aufschlag: vorn -> nach aussen, mitte/hinten -> nach innen (Blatt schlaegt nie in die Wand). _zerstoert: Blatt aus den Baendern, statisch.
Varianten: lager (Lueftungsgitter), lieferant (Panikstange innen, Kopfblech), wc (Lueftungsschlitze, Schild), glas (Drahtglas oben), werkstatt (Spion, Schutzblech)
IDs: ls_block_tuer_stahl_<variante>_1x2_<lage>[_zustand]
Aufruf: python p32_tuer_stahl.py <ausgabe> [varianten] [lagen] [zustaende]"""
import zlib
import os, sys, math, json
import numpy as np
os.environ.setdefault("LS_COLNAME", "-col")
from glbbau import Mesh, write_glb
import phmat as PH

OUT = sys.argv[1] if len(sys.argv) > 1 else "/tmp/p32"
def _arg(i, alle): return sys.argv[i].split(",") if len(sys.argv) > i and sys.argv[i] else alle

VARIANTEN = {"lager": (58, 63, 68), "lieferant": (62, 92, 72), "wc": (205, 205, 198), "glas": (58, 82, 118), "werkstatt": (128, 46, 36)}
LAGEN = {"mitte": 0.0, "vorn": 0.44, "hinten": -0.44}
ZUSTAENDE = ["heil", "verwittert", "beschaedigt", "zerstoert"]
BW, BH, BT = 0.86, 1.95, 0.042        # Blatt (Bandachse 0,085 von der Zellkante: Druecker/Schliesser bleiben beim Oeffnen in der Zelle, Spieltest 2)
ZB, ZT = 0.05, 0.11                   # Zargenbreite (Ansicht), Zargentiefe
ZBL = 0.085                           # Bandseite breiter: Bandachse x = -0,415, Blatt + Druecker (0,082) schwenken bis x >= -0,497


def mats(v, zust):
    verw = zust != "heil"; tint = VARIANTEN[v]
    # Lack = Dielektrikum (Pulverbeschichtung), Metall nur in Rostflecken nicht noetig: metal 0, Rauheit aus dem Scan + Zuschlag
    lack = PH.mat("blue_metal_plate", 2.5, name="ls_tuer_lack_%s%s" % (v, "_alt" if verw else ""), tint=tint, ruhig=0.55 if not verw else 0.15, n=1024, metal=0.0, rough_add=0.18,
                  rost_von="rusty_metal_02" if verw else None, rost=0.2 if zust == "verwittert" else 0.38, rost_fein=4, rost_ton=0.62, dunkel=1.0 if not verw else 0.9)
    zarge = PH.mat("blue_metal_plate", 2.5, name="ls_tuer_zarge%s" % ("_alt" if verw else ""), tint=(70, 72, 74), ruhig=0.5, n=512, metal=0.0, rough_add=0.15,
                   rost_von="rusty_metal_02" if verw else None, rost=0.3, rost_fein=4, rost_ton=0.6)
    return dict(lack=lack, zarge=zarge,
                edel=PH.farbe("ls_beschlag_edelstahl", (168, 170, 168), rough=0.28, metal=1.0),
                schwarz=PH.farbe("ls_kunststoff_schwarz", (22, 22, 22), rough=0.6),
                gummi=PH.farbe("ls_dichtung_schwarz", (16, 16, 16), rough=0.9),
                gitter=PH.mat("rusty_metal_grid" if os.path.exists(os.path.join(PH.ROOT, "rusty_metal_grid_diff_2k.jpg")) else "metal_plate_02", 0.5, name="ls_tuer_gitter", n=256, dunkel=0.6),
                glas=_glas(), rot=PH.farbe("ls_schild_rot", (150, 28, 26), rough=0.5), weiss=PH.farbe("ls_schild_weiss", (228, 228, 222), rough=0.5))


def _glas():
    m = PH.farbe("ls_drahtglas", (52, 60, 60), rough=0.12); m.alpha = 0.7; m.double = True; return m


def blatt_bauen(B, m, v, zust, rng, auf):
    """Blatt in lokalen Koordinaten: Band bei x=0, Blatt bis x=BW, y 0..BH (Unterkante 0,01 ueber Boden), z -BT/2..BT/2.
    auf = +1: Bedienseite/Schliesser auf +z gesehen ... Griffe beidseitig."""
    y0 = 0.012
    d = (lambda x, y: 0.0)
    if zust in ("beschaedigt", "zerstoert"):
        cx, cy = rng.uniform(0.35, 0.65), rng.uniform(0.6, 1.2); tief = 0.028 if zust == "beschaedigt" else 0.06
        ka = rng.uniform(0.4, 1.1)
        def d(x, y):
            r = math.hypot((x - cx) / 0.30, (y - cy) / 0.38)
            kegel = -tief * max(0.0, 1 - r) ** 1.5                                              # Tritt-/Stossdelle, spitz
            lx = (x - cx) * math.cos(ka) + (y - cy) * math.sin(ka)
            knick = -0.35 * tief * math.exp(-abs(lx) / 0.025) * max(0.0, 1 - r / 1.6)              # Knickfalte durch die Delle
            ecke = (0.05 if zust == "beschaedigt" else 0.11) * max(0.0, 1 - math.hypot((x - BW) / 0.3, (y - y0) / 0.35)) ** 2   # Schlossecke aufgebogen
            return kegel + knick + ecke
    # Blattkoerper: bei Dellen glattes Raster mit geteilten Punkten (Mesh.gitter), sonst Vierecke (Glasausschnitt)
    loch = (0.2, BW - 0.2, y0 + 1.15, y0 + 1.75) if v == "glas" else None
    if zust in ("beschaedigt", "zerstoert") and loch is None:
        nx, ny = 24, 48
        xs = np.linspace(0.004, BW - 0.004, nx + 1); ys = np.linspace(y0 + 0.004, y0 + BH - 0.004, ny + 1)
        for side in (1, -1):
            P = [[(x, y, side * BT / 2 + d(x, y)) for x in xs] for y in ys]
            UV = [[(x * m["lack"].uv * (side), -y * m["lack"].uv) for x in xs] for y in ys]
            B.gitter(m["lack"], P, UV, hint=np.array([0, 0, side * 1.0]))
    else:
        for side in (1, -1):
            z = side * BT / 2
            a, b, c, e = 0.004, BW - 0.004, y0 + 0.004, y0 + BH - 0.004
            cells = [(a, b, c, e)]
            if loch:
                lx0, lx1, ly0, ly1 = loch
                cells = [(a, b, c, ly0), (a, b, ly1, e), (a, lx0, ly0, ly1), (lx1, b, ly0, ly1)]
            for (a_, b_, c_, e_) in cells:
                pts = [np.array([a_, c_, z + d(a_, c_)]), np.array([b_, c_, z + d(b_, c_)]), np.array([b_, e_, z + d(b_, e_)]), np.array([a_, e_, z + d(a_, e_)])]
                B.quad(m["lack"], *pts, hint=np.array([0, 0, side * 1.0]))
    for (a, b, c, e) in ((0, 0.004, y0, y0 + BH), (BW - 0.004, BW, y0, y0 + BH), (0, BW, y0, y0 + 0.004), (0, BW, y0 + BH - 0.004, y0 + BH)):
        B.box(m["lack"], a, b, c, e, -BT / 2 + d(a, c), BT / 2 + d(a, c), ch=0.0015, col=False)
    B.cols.append(("box", (0.0, BW, y0, y0 + BH, -BT / 2, BT / 2)))
    # Baender (3), Drueckergarnitur beidseitig, Schloss
    for yb_ in (0.25, 1.05, 1.80):
        B.tube(m["edel"], (-0.012, y0 + yb_, 0.0), (-0.012, y0 + yb_ + 0.13, 0.0), 0.011, segs=12, col=False)
    hy = y0 + 1.05
    for s in (1, -1):
        zz = s * BT / 2
        B.box(m["edel"], BW - 0.105, BW - 0.06, hy - 0.13, hy + 0.13, zz if s > 0 else zz - 0.008, zz + 0.008 if s > 0 else zz, ch=0.003, col=False)   # Langschild
        B.tube(m["edel"], (BW - 0.083, hy + 0.05, zz), (BW - 0.083, hy + 0.05, zz + s * 0.055), 0.0095, segs=10, col=False)
        B.tube(m["edel"], (BW - 0.083, hy + 0.05, zz + s * 0.055), (BW - 0.23, hy + 0.05, zz + s * 0.06), 0.0095, segs=10, col=False)              # Druecker
        B.tube(m["schwarz"], (BW - 0.083, hy - 0.07, zz), (BW - 0.083, hy - 0.07, zz + s * 0.011), 0.0085, segs=10, col=False)                 # Zylinder
    # Schliesser oben innen (-z)
    B.box(m["edel"], 0.08, 0.38, y0 + BH - 0.12, y0 + BH - 0.06, -BT / 2 - 0.05, -BT / 2, ch=0.006, col=False)
    # Variantenteile
    if v == "lager" or v == "wc":
        gy0 = y0 + 0.12; gy1 = gy0 + (0.32 if v == "lager" else 0.18)
        for s in (1, -1):
            zz = s * (BT / 2 + 0.002)
            B.box(m["zarge"], 0.2, BW - 0.2, gy0, gy1, zz - 0.002, zz + 0.002, ch=0.001, col=False)
            for k in range(int((gy1 - gy0) / 0.025)):
                yy = gy0 + 0.012 + k * 0.025
                B.box(m["schwarz"], 0.23, BW - 0.23, yy, yy + 0.011, zz + s * 0.002 - 0.0015, zz + s * 0.002 + 0.0015, ch=0.0, col=False)
    if v == "wc":
        B.box(m["weiss"], BW / 2 - 0.08, BW / 2 + 0.08, y0 + 1.45, y0 + 1.61, BT / 2, BT / 2 + 0.003, ch=0.002, col=False)
        B.box(m["rot"], BW / 2 - 0.06, BW / 2 + 0.06, y0 + 1.47, y0 + 1.49, BT / 2 + 0.003, BT / 2 + 0.004, ch=0.0, col=False)
    if v == "lieferant":
        B.box(m["edel"], 0.12, BW - 0.06, y0 + 0.98, y0 + 1.02, -BT / 2 - 0.058, -BT / 2 - 0.028, ch=0.006, col=False)                     # Panikstange innen (flach: bleibt beim Oeffnen in der Zelle)
        for px in (0.12, BW - 0.12):
            B.box(m["schwarz"], px, px + 0.03, y0 + 0.95, y0 + 1.05, -BT / 2 - 0.032, -BT / 2, ch=0.004, col=False)
        B.box(m["edel"], 0.02, BW - 0.02, y0 + 0.012, y0 + 0.30, BT / 2, BT / 2 + 0.0015, ch=0.0, col=False)                                 # Trittschutz
    if v == "glas":
        lx0, lx1, ly0, ly1 = loch
        B.quad(m["glas"], (lx0, ly0, 0), (lx1, ly0, 0), (lx1, ly1, 0), (lx0, ly1, 0), hint=np.array([0, 0, 1.0]))
        for s in (1, -1):
            zz = s * BT / 2
            for (a, b, c, e) in ((lx0 - 0.03, lx1 + 0.03, ly0 - 0.03, ly0), (lx0 - 0.03, lx1 + 0.03, ly1, ly1 + 0.03), (lx0 - 0.03, lx0, ly0, ly1), (lx1, lx1 + 0.03, ly0, ly1)):
                B.box(m["zarge"], a, b, c, e, zz - 0.006 if s > 0 else zz - 0.006, zz + 0.006, ch=0.002, col=False)
        for k in range(1, 12):                       # Drahtnetz (Punktschweissgitter 12,5 mm angedeutet als Linien)
            xx = lx0 + k * (lx1 - lx0) / 12; B.box(m["schwarz"], xx - 0.0006, xx + 0.0006, ly0, ly1, -0.0005, 0.0005, ch=0.0, col=False)
    if v == "werkstatt":
        B.tube(m["edel"], (BW / 2, y0 + 1.55, -BT / 2), (BW / 2, y0 + 1.55, BT / 2 + 0.004), 0.011, segs=10, col=False)                        # Spion
        B.box(m["edel"], 0.02, BW - 0.02, y0 + 0.012, y0 + 0.40, BT / 2, BT / 2 + 0.0015, ch=0.0, col=False)


def zarge(M, m, zc):
    """Stahl-Eckzarge an den Zellkanten (Spiegel 50 mm, Falz, Dichtung), Bodeneinstand ohne Schwelle."""
    x0, x1, yt = -0.5, 0.5, 2.0
    for (a, b, c, e) in ((x0, x0 + ZBL, 0.0, yt), (x1 - ZB, x1, 0.0, yt), (x0, x1, yt - ZB, yt)):
        M.box(m["zarge"], a, b, c, e, zc - ZT / 2, zc + ZT / 2, ch=0.0025)
    for (a, b, c, e) in ((x0 + ZBL, x0 + ZBL + 0.004, 0.0, yt - ZB), (x1 - ZB - 0.004, x1 - ZB, 0.0, yt - ZB), (x0 + ZBL, x1 - ZB, yt - ZB - 0.004, yt - ZB)):
        M.box(m["gummi"], a, b, c, e, zc - 0.012, zc + 0.012, ch=0.001, col=False)


def baue(v, lage, zust, out):
    zc = LAGEN[lage]
    nm = "ls_block_tuer_stahl_%s_1x2_%s%s" % (v, lage, "" if zust == "heil" else "_" + zust)
    rng = np.random.default_rng(zlib.crc32(repr((v, lage, zust)).encode()))
    m = mats(v, zust); R = Mesh(); B = Mesh()
    zarge(R, m, zc)
    auf = 1 if lage == "vorn" else -1          # Aufschlagrichtung: vorn nach aussen (+z), sonst nach innen
    blatt_bauen(B, m, v, zust, rng, auf)
    hx = -0.5 + ZBL                             # Bandachse
    extras = dict(block_masse=[1, 2, 1], lage=lage, zustand=zust, variante=v, oeffnung_licht=[round(1 - ZB - ZBL - BT, 3), round(2 - ZB, 3)], aufschlag="aussen" if auf > 0 else "innen",
                  quellen=["Poly Haven CC0: blue_metal_plate, rusty_metal_02, rusty_metal_grid/metal_plate_02"])
    if zust == "zerstoert":
        mk = ({}, 0)                                                  # alles am Blatt
        dz_ = -1 if zc >= 0 else 1                                    # eingetreten: Blatt zur Seite mit Platz, oberes Band ausgerissen, verkantet (bleibt in der Zelle, Lord 16.12. 14:07)
        oa = -dz_ * min(math.radians(rng.uniform(18, 32)), math.asin(min(0.95, (0.46 + abs(zc)) / BW)))
        sack = math.radians(rng.uniform(2.0, 3.5))
        Ry = np.array([[math.cos(oa), 0, math.sin(oa)], [0, 1, 0], [-math.sin(oa), 0, math.cos(oa)]])
        Rz = np.array([[math.cos(-sack), -math.sin(-sack), 0], [math.sin(-sack), math.cos(-sack), 0], [0, 0, 1]])   # Schlossseite sackt nach unten
        B.xform(mk, Ry @ Rz, (hx, 0.0, zc))
        P_ = np.array([pp for d_ in B.prims.values() for pp in d_["P"]])
        B.xform(mk, None, (min(0.0, 0.49 - P_[:, 0].max()) + max(0.0, -0.49 - P_[:, 0].min()), -P_[:, 1].min() + 0.002,
                           min(0.0, 0.49 - P_[:, 2].max()) + max(0.0, -0.49 - P_[:, 2].min())))
        R.prims.update({k: v_ for k, v_ in B.prims.items() if k not in R.prims})
        for k, v_ in B.prims.items():
            if R.prims[k] is not v_:
                o = len(R.prims[k]["P"])
                for key in ("P", "N", "T", "C", "S"): R.prims[k].setdefault(key, []).extend(v_.get(key, []))
                R.prims[k]["I"].extend([i + o for i in v_["I"]])
        R.cols.extend(B.cols)
        return write_glb(os.path.join(out, nm + ".glb"), nm, R, extras=dict(extras, funktion="statisch", clips=[]))
    T = 1.1
    ks = [0.0, 0.25, 0.5, 0.75, 1.0]
    ang = [auf * -math.pi / 2 * (1 - math.cos(math.pi * k)) / 2 for k in ks]       # sanft an- und auslaufend
    q = [(0.0, math.sin(a / 2), 0.0, math.cos(a / 2)) for a in ang]
    anims = [dict(name="open", node="blatt", path="rotation", times=[k * T for k in ks], values=q),
             dict(name="close", node="blatt", path="rotation", times=[k * T for k in ks], values=q[::-1])]
    return write_glb(os.path.join(out, nm + ".glb"), nm, R, parts={"blatt": B}, part_t={"blatt": [hx, 0.0, zc]}, anims=anims,
                     extras=dict(extras, funktion="animiert", clips=["open", "close"], ruhelage="zu", dauer_s=T))


if __name__ == "__main__":
    vs = _arg(2, list(VARIANTEN)); ls = _arg(3, list(LAGEN)); zs = _arg(4, ZUSTAENDE); log = []
    for v in vs:
        for l in ls:
            for z in zs:
                r = baue(v, l, z, OUT); log.append(r)
                print(r["name"], r["dreiecke"], "Dreiecke", round(r["bytes"] / 1e6, 2), "MB", flush=True)
    os.makedirs(OUT, exist_ok=True); json.dump(log, open(os.path.join(OUT, "p32_log.json"), "w"), indent=1)
