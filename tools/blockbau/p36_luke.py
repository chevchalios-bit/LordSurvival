"""P36 Bodenluken / Dachausstieg als eigene Bloecke im Blockraster (Block-Bauer 2, 16.12.; Werkstatt: Kellerluke, Montagegruben-Abdeckung,
Tankstelle: Tank-Domschacht/Kellerluke, Dachausstieg; Lord-Regel Luken eigene Bloecke in 3 Lagen; Master v19 Kap. 04d, S23).
Die Luke fuellt genau eine Zelle (1 x 1): Winkelrahmen 40x40 an den Zellkanten, Deckel 0,92 x 0,92 mit Scharnieren an der Hinterkante (-z),
oeffnet nach oben ueber 90 Grad hinaus (105 Grad, lehnt nach hinten). Lagen bei waagerechter Luke: vorn = oben buendig (Deckel-OK y = 1,0),
mitte (y = 0,5), hinten = unten buendig (y = 0,04).
Knoten (Spielvertrag): Wurzel <id> + "<id>-col" (Rahmen), "blatt" + "blatt-col" (Deckel, Drehung um x), Clips open/close, Ruhelage zu.
_zerstoert: Deckel aus den Scharnieren gerissen, liegt schraeg halb in der Oeffnung, statisch.
Varianten: riffel_verzinkt (Traenenblech), riffel_gelb (Warnanstrich mit schwarz-gelbem Rand), holz (Bohlen auf Querleisten, Bandeisen),
gitterrost (Pressrost 30x3, Masche 33x11), dach_isoliert (Dachausstieg: Kastendeckel mit Dichtung, grau).
IDs: ls_block_luke_<variante>_1x1_<lage>[_zustand]
Aufruf: python p36_luke.py <ausgabe> [varianten] [lagen] [zustaende]"""
import zlib
import os, sys, math, json
import numpy as np
from PIL import Image, ImageDraw
os.environ.setdefault("LS_COLNAME", "-col")
from glbbau import Mesh, write_glb, Mat
import phmat as PH

OUT = sys.argv[1] if len(sys.argv) > 1 else "/tmp/p36"
def _arg(i, alle): return sys.argv[i].split(",") if len(sys.argv) > i and sys.argv[i] else alle

VARIANTEN = ["riffel_verzinkt", "riffel_gelb", "holz", "gitterrost", "dach_isoliert"]
LAGEN = {"vorn": 1.0, "mitte": 0.5, "hinten": 0.04}      # Oberkante Deckel
ZUSTAENDE = ["heil", "verwittert", "beschaedigt", "zerstoert"]
DW = 0.92; RB = 0.04       # Deckel, Rahmenbreite


def warnrand():
    T = 256; im = Image.new("RGB", (T, T), (214, 170, 20)); d = ImageDraw.Draw(im)
    for k in range(-T, 2 * T, 48): d.polygon([(k, 0), (k + 24, 0), (k + 24 - T, T), (k - T, T)], fill=(24, 24, 22))
    nm = Image.new("RGB", (16, 16), (128, 128, 255)); o = Image.new("RGB", (16, 16), (255, 150, 0))
    m = Mat("ls_luke_warnrand", "ls_luke_warnrand", custom=(PH._jpg(im, 256), PH._jpg(nm, 16), PH._jpg(o, 16)), metal=1.0, rough=1.0, uv=4.0); m.noatlas = True
    return m


def mats(v, zust):
    verw = zust != "heil"; r = 0.2 if zust == "verwittert" else 0.38
    rost = dict(rost_von="rusty_metal_02" if verw else None, rost=r, rost_fein=4, rost_ton=0.6)
    zink = PH.mat("stahl_verzinkt_rostadern", 1.0, name="ls_luke_zink%s" % ("_alt" if verw else ""), n=512, tint=(150, 152, 150), metal=1.0, ruhig=0.55 if not verw else 0.15, dunkel=1.0 if not verw else 0.85,
                  **dict(rost, rost=r * 0.6))
    m = dict(zink=zink, scharnier=PH.farbe("ls_scharnier_stahl", (110, 110, 106), rough=0.45, metal=1.0),
             gummi=PH.farbe("ls_dichtung_schwarz", (16, 16, 16), rough=0.9))
    if v == "riffel_verzinkt":
        m["deckel"] = PH.mat("metal_plate", 1.0, name="ls_luke_riffel%s" % ("_alt" if verw else ""), n=1024, grau=0.7, dunkel=1.0 if not verw else 0.85, **dict(rost, rost=r * 0.7))
    elif v == "riffel_gelb":
        m["deckel"] = PH.mat("metal_plate", 1.0, name="ls_luke_riffel_gelb%s" % ("_alt" if verw else ""), n=1024, tint=(172, 132, 28), dunkel=0.88, metal=0.0, rough_add=0.2, **rost)
        m["warn"] = warnrand()
    elif v == "holz":
        m["deckel"] = PH.mat("weathered_planks", 2.0, name="ls_luke_holz%s" % ("_alt" if verw else ""), n=1024, metal=0.0, dunkel=1.0 if not verw else 0.8)
    elif v == "gitterrost":
        m["deckel"] = zink
    else:
        m["deckel"] = PH.mat("metal_plate_02", 1.5, name="ls_luke_dach%s" % ("_alt" if verw else ""), n=512, grau=0.9, dunkel=0.8, rough_add=0.1, **dict(rost, rost=r * 0.6))
    return m


def deckel(B, m, v, zust, rng):
    """Deckel lokal: Scharnierachse = x-Achse bei y = 0, z = 0; Deckel liegt in z 0..DW (nach vorn), Oberkante y = 0."""
    dz = lambda x, z: 0.0
    if zust in ("beschaedigt", "zerstoert"):
        cx, cz = rng.uniform(-0.2, 0.2), rng.uniform(0.35, 0.65); t = 0.035 if zust == "beschaedigt" else 0.06
        dz = lambda x, z: -t * max(0.0, 1 - math.hypot((x - cx) / 0.3, (z - cz) / 0.3)) ** 1.5
    x0, x1 = -DW / 2, DW / 2
    if v in ("riffel_verzinkt", "riffel_gelb", "dach_isoliert"):
        dick = 0.006 if v != "dach_isoliert" else 0.06
        n = 16 if zust in ("beschaedigt", "zerstoert") else 1
        xs = np.linspace(x0, x1, n + 1); zs = np.linspace(0.0, DW, n + 1)
        for s, yy in ((1, 0.0), (-1, -dick)):
            P = [[(x, yy + dz(x, z), z) for x in xs] for z in zs]
            UV = [[(x * m["deckel"].uv * s, z * m["deckel"].uv) for x in xs] for z in zs]
            B.gitter(m["deckel"], P, UV, hint=np.array([0, s * 1.0, 0]))
        for (a, b, c, e) in ((x0, x1, -0.001, 0.004), (x0, x1, DW - 0.004, DW + 0.001), (x0, x0 + 0.004, 0, DW), (x1 - 0.004, x1, 0, DW)):
            B.box(m["deckel"], a, b, -dick, 0.0, c, e, ch=0.001, col=False)
        if v != "dach_isoliert":
            for zz in (0.25, 0.5, 0.75):                                                   # Aussteifung unten (Flachstahl)
                B.box(m["zink"], x0 + 0.04, x1 - 0.04, -dick - 0.04, -dick, zz * DW - 0.004, zz * DW + 0.004, ch=0.001, col=False)
        else:
            B.box(m["gummi"], x0 + 0.01, x1 - 0.01, -dick - 0.012, -dick, 0.01, DW - 0.01, ch=0.002, col=False)
        if v == "riffel_gelb":
            for (a, b, c, e) in ((x0, x1, 0.0, 0.06), (x0, x1, DW - 0.06, DW), (x0, x0 + 0.06, 0.06, DW - 0.06), (x1 - 0.06, x1, 0.06, DW - 0.06)):
                B.box(m["warn"], a, b, 0.0, 0.0012, c, e, ch=0.0, col=False)
    elif v == "holz":
        nb = 6; bw = DW / nb
        for k in range(nb):
            xa = x0 + k * bw + 0.003; xb = xa + bw - 0.006
            B.box(m["deckel"], xa, xb, -0.04 + dz(xa, DW / 2), dz(xa, DW / 2), 0.0, DW, ch=0.003, col=False)
        for zz in (0.12, DW - 0.12):
            B.box(m["deckel"], x0 + 0.04, x1 - 0.04, -0.065, -0.04, zz - 0.04, zz + 0.04, ch=0.003, col=False)
        for xx in (-0.3, 0.3):                                                                  # Bandeisen oben
            B.box(m["scharnier"], xx - 0.02, xx + 0.02, 0.0, 0.004, 0.0, 0.42, ch=0.001, col=False)
    else:                                                                                       # Pressrost 30x3, Maschen 33 x 11 (vereinfachte Querstaebe alle 44)
        B.box(m["zink"], x0, x1, -0.03, 0.0, 0.0, 0.004, ch=0.0, col=False); B.box(m["zink"], x0, x1, -0.03, 0.0, DW - 0.004, DW, ch=0.0, col=False)
        B.box(m["zink"], x0, x0 + 0.004, -0.03, 0.0, 0.0, DW, ch=0.0, col=False); B.box(m["zink"], x1 - 0.004, x1, -0.03, 0.0, 0.0, DW, ch=0.0, col=False)
        k = 1
        while k * 0.033 < DW - 0.01:
            zz = k * 0.033; B.box(m["zink"], x0, x1, -0.03 + dz(0, zz), dz(0, zz), zz - 0.0015, zz + 0.0015, ch=0.0, col=False); k += 1
        k = 1
        while x0 + k * 0.044 < x1 - 0.01:
            xx = x0 + k * 0.044; B.box(m["zink"], xx - 0.0015, xx + 0.0015, -0.012 + dz(xx, DW / 2), dz(xx, DW / 2), 0.0, DW, ch=0.0, col=False); k += 1
    # Griff (Klappring versenkt) vorn, Scharniere hinten
    B.box(m["scharnier"], -0.07, 0.07, 0.0, 0.006, DW - 0.09, DW - 0.07, ch=0.002, col=False)
    B.tube(m["scharnier"], (-0.06, 0.008, DW - 0.08), (0.06, 0.008, DW - 0.08), 0.006, segs=8, col=False)
    for xx in (-0.32, 0.32):
        B.tube(m["scharnier"], (xx - 0.05, 0.0, 0.0), (xx + 0.05, 0.0, 0.0), 0.012, segs=10, col=False)
    B.cols.append(("box", (x0, x1, -0.04, 0.0, 0.0, DW)))


def rahmen(R, m, yt):
    """Winkelrahmen an den Zellkanten, Deckel liegt auf dem Winkel (Oberkante buendig yt)."""
    for (a, b, c, e) in ((-0.5, 0.5, -0.5, -0.5 + RB), (-0.5, 0.5, 0.5 - RB, 0.5), (-0.5, -0.5 + RB, -0.5 + RB, 0.5 - RB), (0.5 - RB, 0.5, -0.5 + RB, 0.5 - RB)):
        R.box(m["zink"], a, b, yt - 0.004, yt, c, e, ch=0.001)                                  # Schenkel waagerecht
    for (a, b, c, e) in ((-0.5 + RB - 0.004, -0.5 + RB, -0.5 + RB, 0.5 - RB), (0.5 - RB, 0.5 - RB + 0.004, -0.5 + RB, 0.5 - RB),
                         (-0.5 + RB, 0.5 - RB, -0.5 + RB - 0.004, -0.5 + RB), (-0.5 + RB, 0.5 - RB, 0.5 - RB, 0.5 - RB + 0.004)):
        R.box(m["zink"], a, b, yt - 0.044, yt - 0.004, c, e, ch=0.0, col=False)                # Schenkel senkrecht (Auflager)
    for xx in (-0.32, 0.32):
        R.box(m["scharnier"], xx - 0.05, xx + 0.05, yt - 0.02, yt, -0.5 + RB - 0.01, -0.5 + RB + 0.005, ch=0.002, col=False)


def baue(v, lage, zust, out):
    yt = LAGEN[lage]
    nm = "ls_block_luke_%s_1x1_%s%s" % (v, lage, "" if zust == "heil" else "_" + zust)
    rng = np.random.default_rng(zlib.crc32(repr((v, lage, zust)).encode()))
    m = mats(v, zust); R = Mesh(); B = Mesh()
    rahmen(R, m, yt)
    deckel(B, m, v, zust, rng)
    hz = -DW / 2                       # Scharnierachse an der Hinterkante
    extras = dict(block_masse=[1, 1, 1], lage=lage, zustand=zust, variante=v, ausrichtung="waagerecht", oeffnung_licht=[round(1 - 2 * RB, 3), round(1 - 2 * RB, 3)],
                  quellen=["Poly Haven CC0: metal_plate, metal_plate_02, blue_metal_plate, weathered_planks, rusty_metal_02; Warnrand selbst gezeichnet"])
    if zust == "zerstoert":
        # ein Band abgerissen: Deckel bleibt im Rahmen, klemmt verkantet einen Spalt offen (Vorderkante hoch, Lord 16.12. "nichts klappt nach unten")
        a = -math.radians(rng.uniform(3.5, 5.5)); yaw = math.radians(rng.uniform(-3, 3)); roll = math.radians(rng.uniform(1.5, 3)) * (1 if rng.random() < 0.5 else -1)
        Rx = np.array([[1, 0, 0], [0, math.cos(a), -math.sin(a)], [0, math.sin(a), math.cos(a)]])
        Ry = np.array([[math.cos(yaw), 0, math.sin(yaw)], [0, 1, 0], [-math.sin(yaw), 0, math.cos(yaw)]])
        Rz = np.array([[math.cos(roll), -math.sin(roll), 0], [math.sin(roll), math.cos(roll), 0], [0, 0, 1]])
        mk = ({}, 0); B.xform(mk, Ry @ Rz @ Rx, (0.0, yt - 0.012, hz))
        P_ = np.array([p for d in B.prims.values() for p in d["P"]])                   # in der Zelle halten (Raster)
        sx = min(0.0, 0.49 - P_[:, 0].max()) + max(0.0, -0.49 - P_[:, 0].min()); sz = min(0.0, 0.49 - P_[:, 2].max()) + max(0.0, -0.49 - P_[:, 2].min())
        if sx or sz: B.xform(mk, None, (sx, 0.0, sz))
        for k_, d in B.prims.items():
            if k_ in R.prims:
                o = len(R.prims[k_]["P"])
                for key in ("P", "N", "T", "C", "S"): R.prims[k_].setdefault(key, []).extend(d.get(key, []))
                R.prims[k_]["I"].extend([i + o for i in d["I"]])
            else: R.prims[k_] = d
        return write_glb(os.path.join(out, nm + ".glb"), nm, R, extras=dict(extras, funktion="statisch", clips=[], zustand_info="ein Band abgerissen, Deckel verkantet im Rahmen, Spalt offen"))
    T = 1.0; ks = [0.0, 0.3, 0.7, 1.0]
    ang = [-math.radians(105) * (1 - math.cos(math.pi * k)) / 2 for k in ks]       # Vorderkante hoch (Drehung um x, negativ = +z nach +y)
    q = [(math.sin(a / 2), 0.0, 0.0, math.cos(a / 2)) for a in ang]
    anims = [dict(name="open", node="blatt", path="rotation", times=[k * T for k in ks], values=q),
             dict(name="close", node="blatt", path="rotation", times=[k * T for k in ks], values=q[::-1])]
    return write_glb(os.path.join(out, nm + ".glb"), nm, R, parts={"blatt": B}, part_t={"blatt": [0.0, yt, hz]}, anims=anims,
                     extras=dict(extras, funktion="animiert", clips=["open", "close"], ruhelage="zu", dauer_s=T))


if __name__ == "__main__":
    vs = _arg(2, VARIANTEN); ls = _arg(3, list(LAGEN)); zs = _arg(4, ZUSTAENDE); log = []
    for v in vs:
        for l in ls:
            for z in zs:
                r = baue(v, l, z, OUT); log.append(r)
                print(r["name"], r["dreiecke"], "Dreiecke", round(r["bytes"] / 1e6, 2), "MB", flush=True)
    os.makedirs(OUT, exist_ok=True); json.dump(log, open(os.path.join(OUT, "p36_log.json"), "w"), indent=1)
