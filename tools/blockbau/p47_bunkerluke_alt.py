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
RR, RL, RI = 0.47, 0.38, 0.30  # Flanschradius aussen (alt: fast zellbreit), Deckeltrommel, Ring innen (= halbe Schachtweite)
ZH = -0.41                   # Scharnierachse (Hinterkante)
# Stahl wie alt (ls_r3_stahlplatte): neutrales Graugruen/Geschuetzgrau, KEIN Oliv. Gemessen am alten Spielbild der Luke (Deckel ~RGB 80/83/80
# im Tageslicht, Lord 16.12. 19:44 "das Gruen ist nicht dasselbe wie beim Original").
STAHL = (70, 77, 72)


def mats(zust):
    verw = zust != "heil"; r = {"heil": 0.3, "verwittert": 0.5, "beschaedigt": 0.55, "zerstoert": 0.7}[zust]
    return dict(beton=PH.mat("concrete_layers_02", 2.5, name="ls_luke_alt_bretterbeton%s" % ("_alt" if verw else ""), n=1024, metal=0.0, dunkel=1.0 if not verw else 0.88),
                deckel=PH.mat("metal_plate_02", 2.0, name="ls_luke_alt_stahl_%s" % zust, n=1024, metal=0.0, rough_add=0.15, tint=STAHL,
                              dunkel=0.75, rost_von="rusty_metal_02", rost=r, rost_fein=3, rost_ton=0.55),
                dunkel=PH.mat("metal_plate_02", 2.0, name="ls_luke_alt_riegel_%s" % zust, n=512, metal=0.0, rough_add=0.1, tint=STAHL,
                              dunkel=0.62, rost_von="rusty_metal_02", rost=r * 0.9, rost_fein=3, rost_ton=0.55),
                warn=PH.farbe("ls_luke_alt_warnstrich", (150, 147, 136), rough=0.75),
                # Alu-Handrad blank (Lord 19:20 "das schoene Alu-Rad oben drauf")
                blank=PH.mat("metal_plate_02", 1.0, name="ls_luke_alt_alu", n=512, grau=1.0, dunkel=1.9, metal=1.0, rough_add=-0.35, flach=0.6),
                griff=PH.farbe("ls_luke_alt_griff", (22, 22, 22), rough=0.6),
                schacht=PH.farbe("ls_luke_alt_schacht", (14, 14, 13), rough=0.95))


def ring_flach(M, mat, r0, r1, y0, y1, n=48, col=True):
    """Kreisring (oben, unten, aussen, innen) als Gitter mit glatten Mantelnormalen."""
    a = np.linspace(0, 2 * math.pi, n + 1)
    def kr(r, y): return [(r * math.cos(t), y, r * math.sin(t)) for t in a]
    uv = lambda k: [[(t / (2 * math.pi) * 2 * math.pi * r1, j * 0.05) for t in a] for j in range(k)]
    M.gitter(mat, [kr(r1, y1), kr(r1, y0)], uv(2), hint=None)                                                        # aussen
    M.gitter(mat, [kr(r0, y0), kr(r0, y1)], uv(2), hint=None)                                                        # innen
    for (y, sg) in ((y1, 1), (y0, -1)):
        P = [kr(r0, y), kr(r1, y)]; UV = [[(p[0], p[2]) for p in row] for row in P]
        M.gitter(mat, P, UV, hint=np.array((0, sg, 0.0)))
    if col and r0 > 0.01:
        for (x0, x1, z0, z1) in ((-r1, r1, -r1, -r0), (-r1, r1, r0, r1), (-r1, -r0, -r0, r0), (r0, r1, -r0, r0)):
            M.cols.append(("box", (x0, x1, y0, y1, z0, z1)))


def torus(M, mat, c, R, r, n=56, m=14):
    """Handradkranz als echter Torus mit glatten Normalen (kein Reifen aus Rohrstuecken)."""
    P = [[(c[0] + (R + r * math.cos(v)) * math.cos(u), c[1] + r * math.sin(v), c[2] + (R + r * math.cos(v)) * math.sin(u))
          for u in np.linspace(0, 2 * math.pi, n + 1)] for v in np.linspace(2 * math.pi, 0, m + 1)]
    UV = [[(u * R, v * r) for u in np.linspace(0, 2 * math.pi, n + 1)] for v in np.linspace(0, 2 * math.pi, m + 1)]
    M.gitter(mat, P, UV)                      # v laeuft rueckwaerts: Normalen zeigen nach aussen (geprueft)


def rot_y(a): c, s = math.cos(a), math.sin(a); return np.array([[c, 0, -s], [0, 1, 0], [s, 0, c]])


def sockel(M, m, yb):
    h = RI                                                                                        # Einstiegsschacht (quadratisch, vom Flansch ueberdeckt)
    if yb > 0:
        M.box(m["beton"], -0.5, 0.5, 0.0, yb, -0.5, -h, ch=0.02); M.box(m["beton"], -0.5, 0.5, 0.0, yb, h, 0.5, ch=0.02)
        M.box(m["beton"], -0.5, -h, 0.0, yb, -h, h, ch=0.02); M.box(m["beton"], h, 0.5, 0.0, yb, -h, h, ch=0.02)
        M.box(m["schacht"], -h, h, 0.0, 0.004, -h, h, ch=0.0, col=False)                          # Schachtsohle dunkel
    ring_flach(M, m["deckel"], RI, RR, yb - 0.02, yb + 0.03)                                        # breiter Flansch (alt: grosse flache Scheibe)
    for k in range(8):                                                                            # Klemmbloecke aussen auf dem Flansch
        a = 2 * math.pi * k / 8
        if math.sin(a) * RR < ZH + 0.12: continue                                                 # nicht unter dem Scharnier
        mk = M.mark(); M.box(m["dunkel"], RL + 0.005, RR - 0.005, yb + 0.03, yb + 0.075, -0.05, 0.05, ch=0.006, col=False)
        M.xform(mk, rot_y(a), (0, 0, 0))
    for x in (-0.16, 0.16):                                                                       # Scharnierboecke hinten
        M.box(m["dunkel"], x - 0.05, x + 0.05, yb + 0.03, yb + 0.12, ZH - 0.05, ZH + 0.03, ch=0.008, col=False)
    M.tube(m["dunkel"], (-0.22, yb + 0.09, ZH), (0.22, yb + 0.09, ZH), 0.018, segs=12, col=False)


def deckel(m, zust, rng):
    """Deckel lokal zur Scharnierachse (y=0 auf Achshoehe, z=0 = Achse; Deckelmitte bei z=-ZH). Aufbau nach altem Spielbild:
    Trommel mit Warnstrich-Band, 8 radiale Riegelbalken mit Klauen ueber den Rand, Nabe, Spindel, Alu-Handrad (Torus, 4 Speichen, Kurbelknauf)."""
    D = Mesh(); cz = -ZH; y0 = -0.06; yt = y0 + 0.075
    D.tube(m["deckel"], (0, y0, cz), (0, yt, cz), RL, segs=48, col=False)                          # Trommel (voll, mit Boden/Deckel)
    D.tube(m["deckel"], (0, yt, cz), (0, yt + 0.012, cz), RL - 0.05, segs=44, col=False)           # Deckplatte leicht erhaben
    for k in range(14):                                                                            # Warnstriche am Trommelmantel (alt: helle Striche)
        a = 2 * math.pi * (k + 0.25) / 14; w = 0.045
        mk = D.mark(); D.box(m["warn"], RL - 0.002, RL + 0.003, y0 + 0.028, y0 + 0.05, -w / 2, w / 2, ch=0.0, col=False)
        D.xform(mk, rot_y(a), (0, 0, cz))
    for k in range(8):                                                                             # radiale Riegelbalken + Klaue ueber den Rand
        a = 2 * math.pi * k / 8
        mk = D.mark()
        D.box(m["dunkel"], 0.075, RL + 0.02, yt + 0.012, yt + 0.045, -0.024, 0.024, ch=0.005, col=False)
        D.box(m["dunkel"], RL - 0.01, RL + 0.03, yt - 0.025, yt + 0.045, -0.03, 0.03, ch=0.005, col=False)   # flache Klaue ueber die Kante (alt: Balken liegen flach)
        D.xform(mk, rot_y(a), (0, 0, cz))
    D.tube(m["dunkel"], (0, yt, cz), (0, yt + 0.05, cz), 0.085, segs=28, col=False)                # Nabe/Getriebekopf
    D.tube(m["dunkel"], (0, yt + 0.05, cz), (0, yt + 0.11, cz), 0.024, segs=14, col=False)         # Spindel
    yw = yt + 0.12; rw = 0.2
    D.tube(m["blank"], (0, yw - 0.025, cz), (0, yw + 0.02, cz), 0.042, segs=20, col=False)         # Alu-Nabe
    torus(D, m["blank"], (0, yw, cz), rw, 0.019)                                                   # dicker Alu-Kranz
    for k in range(4):                                                                             # 4 klare Speichen, leicht abgesenkt zur Nabe
        a = math.pi / 4 + k * math.pi / 2
        D.tube(m["blank"], (0.04 * math.cos(a), yw - 0.012, cz + 0.04 * math.sin(a)), ((rw - 0.012) * math.cos(a), yw, cz + (rw - 0.012) * math.sin(a)), 0.012, segs=10, col=False)
    D.tube(m["blank"], (rw, yw + 0.015, cz), (rw, yw + 0.03, cz), 0.011, segs=10, col=False)       # Griffbolzen
    D.tube(m["griff"], (rw, yw + 0.03, cz), (rw, yw + 0.095, cz), 0.017, segs=12, col=False)       # schwarzer Kurbelknauf
    D.box(m["dunkel"], -0.1, 0.1, y0 - 0.005, y0 + 0.05, -0.04, 0.07, ch=0.006, col=False)         # Scharnierlasche
    if zust in ("beschaedigt", "zerstoert"):
        for _ in range(2 if zust == "beschaedigt" else 4):
            a = rng.uniform(0, 2 * math.pi); r = rng.uniform(0.15, 0.28)
            D.tube(m["dunkel"], (r * math.cos(a), yt + 0.012, cz + r * math.sin(a)), (r * math.cos(a), yt + 0.018, cz + r * math.sin(a)), rng.uniform(0.03, 0.05), segs=12, col=False)
    D.cols.append(("box", (-RL, RL, y0, yt + 0.045, cz - RL, cz + RL)))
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
