"""P86 Domschacht-Deckel alt (Remaster, Block-Bauer 2, 18.12.; Master v19 Kap. 04c/04d, S23 Tankstelle).
Original ls_block_domschacht_deckel_1x1 (+ _offen): Grundplatte Stahl anthrazit (Zelle 1 x 1, 3 cm), darauf quadratischer Deckel 0,84 m
(1,5 cm, Stahl verzinkt mit Rostadern = CC0-Set stahl_verzinkt_rostadern aus der alten GLB), mittiger runder Bolzenkopf + 8 Schrauben im Kreis;
_offen: runde dunkle Domoeffnung, Deckel daneben. Remaster: gleiche Bauart (bodenbuendig, keine Lagen: Platte liegt auf dem Boden), Texturen
wie alt, Deckel animiert NACH OBEN um die Hinterkante (Lord 16.12. 15:25), _offen statisch aufgeklappt, Zustaende heil/verwittert/beschaedigt/zerstoert
(zerstoert: Deckel aufgehebelt, verbogen, verkantet im Rahmen, bleibt in der Zelle).
IDs: ls_block_domschacht_deckel_1x1[_offen|_verwittert|_beschaedigt|_zerstoert].  Aufruf: python p86_domschacht_alt.py <ausgabe>"""
import os, sys, math, zlib
import numpy as np
os.environ.setdefault("LS_COLNAME", "-col")
from glbbau import Mesh, write_glb
import phmat as PH

OUT = sys.argv[1] if len(sys.argv) > 1 else "/tmp/p86"
ZUST = ["heil", "verwittert", "beschaedigt", "zerstoert"]
GP = 0.03          # Grundplatte
DL = 0.42          # Deckel Halbmass (0,84)
DT = 0.015         # Deckeldicke
RO = 0.30          # Domoeffnung Radius


def mats(zust):
    st = {"heil": 0, "verwittert": 1, "beschaedigt": 1, "zerstoert": 2}[zust]
    deckel = PH.mat("stahl_verzinkt_rostadern", 0.84, name="ls_ds_deckel_%d" % st, n=1024, tint=(92, 100, 108), metal=0.9, ruhig=0.15,
                    dunkel=0.62 - 0.05 * st, rost_von="rusty_metal_02", rost=0.3 + 0.15 * st, rost_fein=2, rost_ton=0.8, rost_flecken=0.12 + 0.06 * st, saat=86, rost_farbe=(1.15, 0.72, 0.5))
    platte = PH.mat("ls_stahl_anthrazit", 1.0, name="ls_ds_platte_%d" % st, n=1024, metal=0.8, rough_add=0.1 * st, dunkel=1.0 - 0.06 * st,
                    rost_von="rusty_metal_02" if st else None, rost=0.12 * st, rost_fein=2, rost_ton=0.6, saat=87)
    return dict(deckel=deckel, platte=platte, bolzen=PH.farbe("ls_ds_bolzen_%d" % st, (58 - 6 * st, 58 - 8 * st, 60 - 10 * st), rough=0.55, metal=0.8),
                loch=PH.farbe("ls_ds_loch", (10, 10, 9), rough=0.9), dichtung=PH.farbe("ls_ds_dichtung", (24, 24, 24), rough=0.85))


def platte(R, m):
    """Grundplatte mit runder Domoeffnung (Ring aus Segmenten), darunter dunkler Dom (Tankdom-Stutzen)."""
    n = 32
    for k in range(n):                                       # Platte als Faecher zwischen Kreis und Quadrat
        a0, a1 = 2 * math.pi * k / n, 2 * math.pi * (k + 1) / n
        def quad(a):
            c, s = math.cos(a), math.sin(a); t = 0.5 / max(abs(c), abs(s)); return (c * t, s * t)
        for y, h in ((GP, 1.0), (0.0, -1.0)):
            p0 = (RO * math.cos(a0), y, RO * math.sin(a0)); p1 = (RO * math.cos(a1), y, RO * math.sin(a1))
            q0, q1 = quad(a0), quad(a1)
            R.tri(m["platte"], p0, p1, (q1[0], y, q1[1]), hint=np.array([0, h, 0]))
            R.tri(m["platte"], p0, (q1[0], y, q1[1]), (q0[0], y, q0[1]), hint=np.array([0, h, 0]))
        x0, z0, x1, z1 = RO * math.cos(a0), RO * math.sin(a0), RO * math.cos(a1), RO * math.sin(a1)       # Lochleibung
        R.tri(m["platte"], (x0, 0, z0), (x1, 0, z1), (x1, GP, z1), hint=np.array([-(x0 + x1), 0, -(z0 + z1)]))
        R.tri(m["platte"], (x0, 0, z0), (x1, GP, z1), (x0, GP, z0), hint=np.array([-(x0 + x1), 0, -(z0 + z1)]))
    for (a, b, c, d) in ((-0.5, 0.5, -0.5, -0.497), (-0.5, 0.5, 0.497, 0.5), (-0.5, -0.497, -0.5, 0.5), (0.497, 0.5, -0.5, 0.5)):
        R.box(m["platte"], a, b, 0.0, GP, c, d, ch=0.0, col=False)
    R.box(m["loch"], -RO, RO, -0.004, -0.002, -RO, RO, ch=0.0, col=False)                                  # dunkler Dom unten
    R.box(m["dichtung"], -DL + 0.02, DL - 0.02, GP, GP + 0.003, -DL + 0.02, -DL + 0.035, ch=0.0, col=False)   # Dichtstreifen hinten
    R.cols.append(("box", (-0.5, 0.5, 0.0, GP, -0.5, 0.5)))


def deckel(D, m, zust, rng):
    """Deckel lokal: Scharnierachse im Ursprung (Hinterkante), Deckel in z 0..2*DL, Unterseite y = 0."""
    dz_ = lambda x, z: 0.0
    if zust in ("beschaedigt", "zerstoert"):                 # Ecke vorn hochgebogen (Hebelspur)
        ex = rng.choice([-1, 1]) * DL; tief = 0.025 if zust == "beschaedigt" else 0.06
        dz_ = lambda x, z: tief * max(0.0, 1 - math.hypot(x - ex, z - 2 * DL) / 0.35) ** 2
    n = 12; xs = np.linspace(-DL, DL, n + 1); zs = np.linspace(0, 2 * DL, n + 1)
    for (y, s) in ((DT, 1), (0.0, -1)):
        P = [[(x, y + dz_(x, z), z) for x in xs] for z in zs]; UV = [[((x + DL) / 0.84, z / 0.84) for x in xs] for z in zs]
        D.gitter(m["deckel"], P, UV, hint=np.array([0, s * 1.0, 0]))
    for (x0, x1, z0, z1) in ((-DL, DL, 0, 0.004), (-DL, DL, 2 * DL - 0.004, 2 * DL), (-DL, -DL + 0.004, 0, 2 * DL), (DL - 0.004, DL, 0, 2 * DL)):
        D.box(m["deckel"], x0, x1, 0.0, DT + dz_((x0 + x1) / 2, (z0 + z1) / 2), z0, z1, ch=0.0, col=False)
    cz = DL
    D.tube(m["bolzen"], (0, DT, cz), (0, DT + 0.018, cz), 0.045, segs=18, col=False)                            # mittiger Bolzenkopf
    D.tube(m["bolzen"], (0, DT + 0.018, cz), (0, DT + 0.022, cz), 0.045, r1=0.038, segs=18, col=False)
    fehlt = set(rng.choice(8, 2 if zust == "beschaedigt" else (4 if zust == "zerstoert" else 0), replace=False).tolist()) if zust in ("beschaedigt", "zerstoert") else set()
    for k in range(8):                                                                                           # 8 Schrauben im Kreis
        a = 2 * math.pi * k / 8 + math.pi / 8; x, z = 0.14 * math.cos(a), cz + 0.14 * math.sin(a)
        if k in fehlt:
            D.tube(m["loch"], (x, DT, z), (x, DT + 0.0008, z), 0.009, segs=8, col=False); continue
        D.tube(m["bolzen"], (x, DT, z), (x, DT + 0.011, z), 0.014, segs=6, col=False)
    for xx in (-DL * 0.6, DL * 0.6):                                                                             # Scharnierlappen
        D.box(m["bolzen"], xx - 0.04, xx + 0.04, 0.0, DT + 0.004, -0.01, 0.05, ch=0.002, col=False)
    D.cols.append(("box", (-DL, DL, 0.0, DT, 0.0, 2 * DL)))


def baue(zust, out, offen=False):
    nm = "ls_block_domschacht_deckel_1x1" + ("_offen" if offen else ("" if zust == "heil" else "_" + zust))
    rng = np.random.default_rng(zlib.crc32(nm.encode())); m = mats(zust); R = Mesh(); platte(R, m)
    D = Mesh(); deckel(D, m, zust, rng); hz = -DL
    for xx in (-DL * 0.6, DL * 0.6):                                                                             # Bandboecke auf der Platte
        R.box(m["bolzen"], xx - 0.055, xx - 0.042, GP, GP + 0.03, hz - 0.02, hz + 0.01, ch=0.002, col=False)
        R.box(m["bolzen"], xx + 0.042, xx + 0.055, GP, GP + 0.03, hz - 0.02, hz + 0.01, ch=0.002, col=False)
    ex = dict(block_masse=[1, 1, 1], ausrichtung="waagerecht", lage="boden", zustand=zust, variante="domschacht", familie="domschacht_alt",
              remaster_von_alt=True, alt_masse_m=[1.0, 0.045, 1.0], textur_quelle="cc0:stahl_verzinkt_rostadern (Deckel), cc0:ls_stahl_anthrazit (Platte), aus alter GLB",
              quellen=["CC0 stahl_verzinkt_rostadern, ls_stahl_anthrazit (alt_texturen_cc0), Poly Haven rusty_metal_02"], braucht_strom=False, strom_fallback="keiner", verbrauch_w=0)
    if offen or zust == "zerstoert":
        a_ = -math.radians(96 if offen else rng.uniform(28, 38)); roll = 0.0 if offen else math.radians(rng.uniform(3, 6))
        Rx = np.array([[1, 0, 0], [0, math.cos(a_), -math.sin(a_)], [0, math.sin(a_), math.cos(a_)]])
        Rz = np.array([[math.cos(roll), -math.sin(roll), 0], [math.sin(roll), math.cos(roll), 0], [0, 0, 1]])
        mk = ({}, 0); D.xform(mk, Rz @ Rx, (0.0, GP + 0.002, hz))
        P_ = np.array([p for d in D.prims.values() for p in d["P"]])
        D.xform(mk, None, (min(0.0, 0.495 - P_[:, 0].max()) + max(0.0, -0.495 - P_[:, 0].min()), max(0.0, GP - P_[:, 1].min()) if not offen else 0.0,
                           min(0.0, 0.495 - P_[:, 2].max()) + max(0.0, -0.495 - P_[:, 2].min())))
        for k, d in D.prims.items():
            if k in R.prims:
                o = len(R.prims[k]["P"])
                for key in ("P", "N", "T", "C", "S"): R.prims[k].setdefault(key, []).extend(d.get(key, []))
                R.prims[k]["I"].extend([i + o for i in d["I"]])
            else: R.prims[k] = d
        R.cols.extend(D.cols)
        os.environ["LS_COLNAME"] = "-colonly"
        info = "Deckel offen aufgeklappt (statisch, wie alt)" if offen else "Deckel aufgehebelt, Ecke verbogen, Schrauben fehlen, verkantet im Rahmen"
        r = write_glb(os.path.join(out, nm + ".glb"), nm, R, extras=dict(ex, funktion="statisch", clips=[], zustand_info=info))
        os.environ["LS_COLNAME"] = "-col"; return r
    T = 1.1; ks = [0.0, 0.3, 0.7, 1.0]
    ang = [-math.radians(100) * (1 - math.cos(math.pi * k)) / 2 for k in ks]
    q = [(math.sin(a / 2), 0.0, 0.0, math.cos(a / 2)) for a in ang]
    anims = [dict(name="open", node="blatt", path="rotation", times=[k * T for k in ks], values=q),
             dict(name="close", node="blatt", path="rotation", times=[k * T for k in ks], values=q[::-1])]
    return write_glb(os.path.join(out, nm + ".glb"), nm, R, parts={"blatt": D}, part_t={"blatt": [0.0, GP + 0.002, hz]}, anims=anims,
                     extras=dict(ex, funktion="animiert", clips=["open", "close"], ruhelage="zu", dauer_s=T, oeffnet="nach_oben"))


if __name__ == "__main__":
    os.makedirs(OUT, exist_ok=True)
    for z in ZUST:
        r = baue(z, OUT); print(r["name"], r["dreiecke"], flush=True)
    r = baue("heil", OUT, offen=True); print(r["name"], r["dreiecke"])
