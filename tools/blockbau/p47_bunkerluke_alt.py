"""P47 Bunker-Stahlluke 1x1 im ALTEN Look, aufgewertet (Lord 16.12. 17:36 "alte Bloecke behalten, nur AAA auf 10"; Skill ls-block-remaster;
Master v19 Kap. 04d). Vorlage alt_referenz/ls_block_bunker_luke_stahl_1x1.jpg (1,0 x 0,48 x 1,0): Betonsockel, runder Panzerdeckel auf
Stahlring mit 8 Riegelklauen, Handrad mit Kurbelgriff oben.
Deckel "blatt" klappt NACH OBEN um die Hinterkante (Lord 16.12. 15:25), auch zerstoert nach oben aufgehebelt.
Lagen (liegend, wie p36): Oberkante Handrad vorn ~0,98 / mitte ~0,5 (= alter Block) / hinten ~0,04 (Ring im Boden).
IDs: ls_block_bunker_luke_stahl_1x1 (= mitte, heil) und ..._<mitte|vorn|hinten>[_zustand]."""
import os, sys, math, json, zlib
import numpy as np
import phmat as PH
from glbbau import Mesh, write_glb
from p46_stahltuer_alt import merge

OUT = sys.argv[1] if len(sys.argv) > 1 else "/tmp/p47"
def _arg(i, alle): return sys.argv[i].split(",") if len(sys.argv) > i and sys.argv[i] else alle
ID = "ls_block_bunker_luke_stahl_1x1"
SOCKEL = {"vorn": 0.80, "mitte": 0.32, "hinten": -0.14}       # Oberkante Betonsockel (hinten: Ring sitzt im Boden)
ZUSTAENDE = ["heil", "verwittert", "beschaedigt", "zerstoert"]
RR, RL, RI = 0.44, 0.39, 0.30  # Ringradius aussen, Deckelradius, Ring innen (= halbe Schachtweite)
ZH = -0.41                   # Scharnierachse (Hinterkante)


def mats(zust):
    verw = zust != "heil"; r = {"heil": 0.35, "verwittert": 0.55, "beschaedigt": 0.6, "zerstoert": 0.75}[zust]
    return dict(beton=PH.mat("concrete", 4.0, name="ls_luke_alt_beton%s" % ("_alt" if verw else ""), n=1024, metal=0.0, dunkel=1.0 if not verw else 0.88),
                # Deckel im Militaer-Oliv wie alt (Lord 16.12. 19:20 "da fehlt noch das Gruen"), gleiche Werte wie Bunkertore (p44)
                deckel=PH.mat("green_metal_rust", 2.0, name="ls_luke_alt_deckel_%s" % zust, n=1024, metal=0.0, rough_add=0.3, tint=PH.MILITAER_OLIV,
                              dunkel=0.7, ruhig=0.0, rost_von="rusty_metal_02", rost=r, rost_fein=3, rost_ton=0.6),
                dunkel=PH.mat("metal_plate_02", 2.0, name="ls_luke_alt_ring%s" % ("_alt" if verw else ""), n=512, grau=0.7, dunkel=0.42,
                              rost_von="rusty_metal_02", rost=r * 0.8, rost_fein=3, rost_ton=0.6),
                # Alu-Handrad blank gebuerstet (Lord 19:20 "das schoene Alu-Rad oben drauf")
                blank=PH.mat("metal_plate_02", 1.0, name="ls_luke_alt_alu", n=512, grau=1.0, dunkel=1.9, metal=1.0, rough_add=-0.35, flach=0.6),
                gummi=PH.farbe("ls_luke_alt_dichtung", (20, 20, 20), rough=0.85),
                schacht=PH.farbe("ls_luke_alt_schacht", (14, 14, 13), rough=0.95))


def sockel(M, m, yb):
    h = RI                                                                                        # Einstiegsschacht (quadratisch, vom Ring ueberdeckt)
    if yb > 0:
        M.box(m["beton"], -0.5, 0.5, 0.0, yb, -0.5, -h, ch=0.02); M.box(m["beton"], -0.5, 0.5, 0.0, yb, h, 0.5, ch=0.02)
        M.box(m["beton"], -0.5, -h, 0.0, yb, -h, h, ch=0.02); M.box(m["beton"], h, 0.5, 0.0, yb, -h, h, ch=0.02)
        M.box(m["schacht"], -h, h, 0.0, 0.004, -h, h, ch=0.0, col=False)                          # Schachtsohle dunkel (geht im Gebaeude tiefer)
    n = 36                                                                                         # Stahlring als Kreisring (offen)
    for k in range(n):
        a0, a1 = 2 * math.pi * k / n, 2 * math.pi * (k + 1) / n
        P = [(r * math.cos(a), r * math.sin(a)) for (r, a) in ((RI, a0), (RR, a0), (RR, a1), (RI, a1))]
        for yy, sgn in ((yb + 0.05, 1), (yb - 0.02, -1)):
            M.quad(m["dunkel"], *[(x, yy, z) for (x, z) in P], hint=np.array((0, sgn, 0.0)))
        for (r, sgn) in ((RR, 1), (RI, -1)):
            pa, pb = (r * math.cos(a0), r * math.sin(a0)), (r * math.cos(a1), r * math.sin(a1))
            mid = np.array(((pa[0] + pb[0]) / 2, 0, (pa[1] + pb[1]) / 2)) * sgn
            M.quad(m["dunkel"], (pa[0], yb - 0.02, pa[1]), (pb[0], yb - 0.02, pb[1]), (pb[0], yb + 0.05, pb[1]), (pa[0], yb + 0.05, pa[1]), hint=mid)
    for (x0, x1, z0, z1) in ((-RR, RR, -RR, -RI), (-RR, RR, RI, RR), (-RR, -RI, -RI, RI), (RI, RR, -RI, RI)):
        M.cols.append(("box", (x0, x1, yb - 0.02, yb + 0.05, z0, z1)))
    for k in range(8):                                                                            # Riegelklauen auf dem Ring
        a = 2 * math.pi * (k + 0.5) / 8; c, s = math.cos(a), math.sin(a)
        if abs(s * RR - ZH) < 0.06 and s < 0: continue                                            # nicht unter dem Scharnier
        mk = M.mark(); M.box(m["dunkel"], RL - 0.03, RR + 0.02, yb + 0.05, yb + 0.1, -0.035, 0.035, ch=0.006, col=False)
        M.xform(mk, np.array([[c, 0, -s], [0, 1, 0], [s, 0, c]]), (0, 0, 0))
    for x in (-0.14, 0.14):                                                                       # Scharnierboecke hinten
        M.box(m["dunkel"], x - 0.05, x + 0.05, yb + 0.03, yb + 0.12, ZH - 0.06, ZH + 0.02, ch=0.008, col=False)
    M.tube(m["blank"], (-0.2, yb + 0.09, ZH), (0.2, yb + 0.09, ZH), 0.016, segs=10, col=False)


def deckel(m, zust, rng):
    """Deckel lokal zur Scharnierachse (y=0 auf Achshoehe, z=0 = Achse; Deckelmitte bei z=-ZH)."""
    D = Mesh(); cz = -ZH; y0 = -0.035
    D.tube(m["deckel"], (0, y0, cz), (0, y0 + 0.06, cz), RL, segs=40)
    D.tube(m["deckel"], (0, y0 + 0.06, cz), (0, y0 + 0.085, cz), RL - 0.08, segs=36, col=False)         # Kuppe
    for k in range(8):                                                                                    # Riegelhebel auf dem Deckel
        a = 2 * math.pi * (k + 0.5) / 8; c, s = math.cos(a), math.sin(a)
        mk = D.mark(); D.box(m["dunkel"], 0.2, RL - 0.02, y0 + 0.06, y0 + 0.08, -0.018, 0.018, ch=0.004, col=False)
        D.xform(mk, np.array([[c, 0, -s], [0, 1, 0], [s, 0, c]]), (0, 0, cz))
    D.tube(m["dunkel"], (0, y0 + 0.085, cz), (0, y0 + 0.2, cz), 0.03, segs=14, col=False)               # Spindel
    D.tube(m["blank"], (0, y0 + 0.17, cz), (0, y0 + 0.21, cz), 0.045, segs=16, col=False)                 # Nabe Alu
    n = 32; yw = y0 + 0.2; rw = 0.21                                                                     # Handrad
    for k in range(n):
        a0, a1 = 2 * math.pi * k / n, 2 * math.pi * (k + 1) / n
        D.tube(m["blank"], (rw * math.cos(a0), yw, cz + rw * math.sin(a0)), (rw * math.cos(a1), yw, cz + rw * math.sin(a1)), 0.017, segs=10, col=False)
    for k in range(4):
        a = math.pi / 4 + k * math.pi / 2
        D.tube(m["blank"], (0, yw - 0.02, cz), (rw * math.cos(a), yw, cz + rw * math.sin(a)), 0.012, segs=8, col=False)
    D.tube(m["dunkel"], (rw, yw, cz), (rw, yw + 0.07, cz), 0.012, segs=8, col=False)                     # Kurbelgriff
    D.box(m["dunkel"], -0.08, 0.08, y0 - 0.0, y0 + 0.045, -0.045, 0.06, ch=0.006, col=False)              # Scharnierlasche
    if zust in ("beschaedigt", "zerstoert"):
        for _ in range(2 if zust == "beschaedigt" else 4):
            a = rng.uniform(0, 2 * math.pi); r = rng.uniform(0.18, 0.3)
            D.tube(m["dunkel"], (r * math.cos(a), y0 + 0.058, cz + r * math.sin(a)), (r * math.cos(a), y0 + 0.064, cz + r * math.sin(a)), rng.uniform(0.03, 0.05), segs=12, col=False)
    D.cols.append(("box", (-RL, RL, y0, y0 + 0.085, cz - RL, cz + RL)))
    return D


def baue(lage, zust, out, grund=False):
    yb = SOCKEL[lage]; nm = ID if grund else "%s_%s%s" % (ID, lage, "" if zust == "heil" else "_" + zust)
    rng = np.random.default_rng(zlib.crc32(repr((lage, zust)).encode()))
    m = mats(zust); M = Mesh(); sockel(M, m, yb)
    D = deckel(m, zust, rng); ya = yb + 0.09
    extras = dict(block_masse=[1, 1, 1], lage=lage, zustand=zust, variante="stahl", bauart="bunkerluke_1x1", remaster_von_alt=True,
                  alt_masse_m=[1.0, 0.479, 1.0], oeffnung_licht=[round(2 * RI, 3), round(2 * RI, 3)], oeffnet="klappen_hoch",
                  braucht_strom=False, strom_fallback="keiner", verbrauch_w=0, begehbar=True,
                  quellen=["Poly Haven CC0: metal_plate_02, rusty_metal_02, concrete"])
    if zust == "zerstoert":       # aufgehebelt: Deckel steht schraeg nach oben, verdreht, Kurbel verbogen (bleibt in der Zelle)
        a = math.radians(rng.uniform(28, 40)); tw = math.radians(rng.uniform(-6, 6))
        Rx = np.array([[1, 0, 0], [0, math.cos(a), math.sin(a)], [0, -math.sin(a), math.cos(a)]])
        Ry = np.array([[math.cos(tw), 0, math.sin(tw)], [0, 1, 0], [-math.sin(tw), 0, math.cos(tw)]])
        mk = ({}, 0); D.xform(mk, Ry @ Rx, (0.0, ya, ZH)); merge(M, D)
        M.einpassen((-0.5, min(0.0, yb - 0.02), -0.5), (0.5, 1.0 if lage != "hinten" else 1.0, 0.5))
        os.environ["LS_COLNAME"] = "-colonly"
        return write_glb(os.path.join(out, nm + ".glb"), nm, M, extras=dict(extras, funktion="statisch", clips=[], zustand_info="Deckel aufgehebelt, schraeg nach oben verkantet"))
    os.environ["LS_COLNAME"] = "-col"
    T = 1.6; ks = [0.0, 0.25, 0.5, 0.75, 1.0]
    ang = [math.radians(95) * (1 - math.cos(math.pi * k)) / 2 for k in ks]
    q = [(math.sin(-a / 2), 0.0, 0.0, math.cos(-a / 2)) for a in ang]        # -x-Drehung: Vorderkante (+z) hebt sich
    anims = [dict(name="open", kanaele=[dict(node="blatt", path="rotation", values=q)], times=[k * T for k in ks]),
             dict(name="close", kanaele=[dict(node="blatt", path="rotation", values=q[::-1])], times=[k * T for k in ks])]
    return write_glb(os.path.join(out, nm + ".glb"), nm, M, parts={"blatt": D}, part_t={"blatt": [0.0, ya, ZH]}, anims=anims,
                     extras=dict(extras, funktion="animiert", clips=["open", "close"], ruhelage="zu", dauer_s=T))


if __name__ == "__main__":
    os.makedirs(OUT, exist_ok=True); log = []
    for l in _arg(2, list(SOCKEL)):
        for z in _arg(3, ZUSTAENDE):
            r = baue(l, z, OUT); log.append(r); print(r["name"], r["dreiecke"], round(r["bytes"] / 1e6, 2), "MB", flush=True)
    log.append(baue("mitte", "heil", OUT, grund=True))
    json.dump(log, open(os.path.join(OUT, "p47_log.json"), "w"), indent=1)
