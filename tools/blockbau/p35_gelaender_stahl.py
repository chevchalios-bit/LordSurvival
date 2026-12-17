"""P35 Stahlgelaender als eigene Bloecke (Block-Bauer 2, 16.12.; Tankstelle/Werkstatt: Rampe, Kellerabgang, Podest, Laderampe, Dach;
Lord-Regel 07:05 Gelaender in 3 Lagen, S-Anschluss Ecken geschlossen; Master v19 Kap. 04c/04d, S23).
Hoehe 1,00 m (Handlauf-Oberkante, Absturzsicherung < 12 m), Pfosten je Meter auf Fussplatte 120x120 mit 4 Duebeln, Knieleiste bzw. Fuellstaebe
(Abstand < 12 cm), Fussleiste 10 cm bei Blechfuellung. Rohre echt rund, verformbar (in 10-cm-Stuecken gebaut).
Formen: gerade_1x1, gerade_2x1, ende_1x1 (Abschlusspfosten + Handlaufbogen), wand_1x1 (Wandanschluss mit Rosette bei x = +0,5), ecke_1x1
(L: Arm -x bis Ecke, Arm -z ab Ecke; Ecke bei x = z = z_lage wie Zaun p31).
Lagen: mitte z=0, vorn z=+0,44, hinten z=-0,44. Zustaende heil, _verwittert, _beschaedigt (angefahren: verbogen), _zerstoert (Pfosten abgerissen, liegt).
Varianten: rohr_verzinkt, rohr_gelb, stab_anthrazit, stab_verzinkt, blech_verzinkt.
IDs: ls_block_gelaender_stahl_<variante>_<form>_<lage>[_zustand]
Aufruf: python p35_gelaender_stahl.py <ausgabe> [varianten] [formen] [lagen] [zustaende]"""
import zlib
import os, sys, math, json
import numpy as np
os.environ.setdefault("LS_COLNAME", "-colonly")
from glbbau import Mesh, write_glb
import phmat as PH

OUT = sys.argv[1] if len(sys.argv) > 1 else "/tmp/p35"
def _arg(i, alle): return sys.argv[i].split(",") if len(sys.argv) > i and sys.argv[i] else alle

VARIANTEN = {"rohr_verzinkt": ("rohr", None), "rohr_gelb": ("rohr", (206, 160, 24)), "stab_anthrazit": ("stab", (52, 56, 60)),
             "stab_verzinkt": ("stab", None), "blech_verzinkt": ("blech", None)}
FORMEN = {"gerade_1x1": 1, "gerade_2x1": 2, "ende_1x1": 1, "wand_1x1": 1, "ecke_1x1": 1}
LAGEN = {"mitte": 0.0, "vorn": 0.44, "hinten": -0.44}
ZUSTAENDE = ["heil", "verwittert", "beschaedigt", "zerstoert"]
HL = 1.0 - 0.021          # Handlauf-Mitte (Rohr 42,4)


def mats(v, zust):
    verw = zust != "heil"; art, tint = VARIANTEN[v]; r = 0.2 if zust == "verwittert" else 0.38
    if tint is not None:
        lack = PH.mat("blue_metal_plate", 2.5, name="ls_gelaender_lack_%s%s" % (v, "_alt" if verw else ""), tint=tint, ruhig=0.6 if not verw else 0.2, n=512, metal=0.0,
                      rough_add=0.2, rost_von="rusty_metal_02" if verw else None, rost=r, rost_fein=4, rost_ton=0.6)
    else:
        # Feuerverzinkt: Originalset der alten Stahlbloecke (CC0 stahl_verzinkt_rostadern), heil mit beruhigten Rostadern
        lack = PH.mat("stahl_verzinkt_rostadern", 1.0, name="ls_gelaender_zink%s" % ("_alt" if verw else ""), n=512, tint=(150, 152, 150), ruhig=0.55 if not verw else 0.15, metal=1.0,
                      dunkel=1.0 if not verw else 0.9, rough_add=0.05)
    return dict(lack=lack, art=art,
                blech=PH.mat("stahl_verzinkt_rostadern", 1.0, name="ls_gelaender_blech%s" % ("_alt" if verw else ""), n=1024, tint=(146, 148, 146), ruhig=0.45 if not verw else 0.1, metal=1.0,
                             dunkel=0.97 if not verw else 0.88, rough_add=0.05),
                duebel=PH.farbe("ls_duebel_zink", (150, 150, 146), rough=0.4, metal=1.0))


class Bau:
    """Baut Teile in Feld-Koordinaten (x entlang, y hoch, z quer) mit Verformung D und Platzierung (R, t)."""
    def __init__(self, M, m, D, R=np.eye(3), t=(0, 0, 0)):
        self.M, self.m, self.D, self.R, self.t = M, m, D, np.asarray(R, float), np.asarray(t, float)
    def p(self, q):
        q = np.asarray(q, float); return self.R @ (q + self.D(q)) + self.t
    def rohr(self, a, b, r, mat=None, stueck=0.1, segs=10):
        a, b = np.asarray(a, float), np.asarray(b, float); n = max(1, int(np.linalg.norm(b - a) / stueck))
        pts = [self.p(a + (b - a) * k / n) for k in range(n + 1)]
        for k in range(n):
            self.M.tube(mat or self.m["lack"], pts[k], pts[k + 1], r, segs=segs, caps=(k == 0 or k == n - 1), col=False)
    def kasten(self, x0, x1, y0, y1, z0, z1, mat=None):
        c = np.array([(x0 + x1) / 2, (y0 + y1) / 2, (z0 + z1) / 2]); mk = self.M.mark()
        self.M.box(mat or self.m["lack"], x0 - c[0], x1 - c[0], y0 - c[1], y1 - c[1], z0 - c[2], z1 - c[2], ch=0.002, col=False)
        self.M.xform(mk, self.R, self.p(c))


def pfosten(b, x, kopf=True):
    """Pfosten D 48,3 auf Fussplatte, Handlauf-Anschluss."""
    b.kasten(x - 0.06, x + 0.06, 0.0, 0.01, -0.06, 0.06)
    for dx in (-0.042, 0.042):
        for dz in (-0.042, 0.042):
            b.rohr((x + dx, 0.0, dz), (x + dx, 0.018, dz), 0.007, mat=b.m["duebel"], segs=6)
    b.rohr((x, 0.01, 0.0), (x, HL - 0.02, 0.0), 0.024, stueck=0.25, segs=12)


def feld(b, x0, x1, art):
    """Feld zwischen x0 und x1 (Pfostenmitten): Handlauf, Fuellung."""
    b.rohr((x0, HL, 0.0), (x1, HL, 0.0), 0.0212, segs=12)
    if art == "rohr":
        b.rohr((x0 + 0.02, 0.52, 0.0), (x1 - 0.02, 0.52, 0.0), 0.0168, segs=10)
    elif art == "stab":
        b.kasten(x0 + 0.02, x1 - 0.02, 0.10, 0.14, -0.006, 0.006)              # Untergurt Flachstahl 40x12
        n = max(1, int((x1 - x0 - 0.06) / 0.11))
        for k in range(1, n + 1):
            xx = x0 + 0.03 + (x1 - x0 - 0.06) * k / (n + 1)
            b.rohr((xx, 0.14, 0.0), (xx, HL - 0.02, 0.0), 0.006, stueck=0.2, segs=6)
    else:                                                                       # Blechfuellung (Stahlblech 3 mm) mit Fussleiste
        b.rohr((x0 + 0.02, 0.12, 0.0), (x1 - 0.02, 0.12, 0.0), 0.0168, segs=10)
        n = max(2, int((x1 - x0) / 0.1)); xs = np.linspace(x0 + 0.04, x1 - 0.04, n + 1); ys = np.linspace(0.16, HL - 0.06, 8)
        for s in (1, -1):
            P = [[tuple(b.p((x, y, s * 0.0015))) for x in xs] for y in ys]
            UV = [[(x * b.m["blech"].uv * s, -y * b.m["blech"].uv) for x in xs] for y in ys]
            b.M.gitter(b.m["blech"], P, UV, hint=b.R @ np.array([0, 0, s * 1.0]))
        for x in (x0 + 0.04, x1 - 0.04):
            for y in (0.16, HL - 0.06):
                b.kasten(x - 0.015, x + 0.015, y - 0.01, y + 0.01, -0.006, 0.006)    # Blechhalter


def baue(v, form, lage, zust, out):
    zf = LAGEN[lage]; w = FORMEN[form]
    nm = "ls_block_gelaender_stahl_%s_%s_%s%s" % (v, form, lage, "" if zust == "heil" else "_" + zust)
    rng = np.random.default_rng(zlib.crc32(repr((v, form, lage, zust)).encode()))
    m = mats(v, zust); M = Mesh(); art = m["art"]
    D = lambda q: np.zeros(3)
    if zust == "beschaedigt":        # angefahren: Feld in Kniehoehe nach hinten gebogen, Handlauf mitgezogen
        cx = rng.uniform(-w / 2 + 0.3, w / 2 - 0.3); amp = rng.uniform(0.09, 0.14) * (1 if rng.random() < 0.5 else -1)
        if abs(zf) > 0.01: amp = -math.copysign(abs(amp), zf)                      # Einbaulage am Rand: nur zur Zellmitte biegen (Vorabpruefung)
        D = lambda q: np.array([0.0, -0.03 * max(0.0, 1 - abs(q[0] - cx) / 0.45) * (q[1] / HL), amp * max(0.0, 1 - abs(q[0] - cx) / 0.45) ** 1.5 * min(1.0, q[1] / 0.5)])
    cols = []
    if form != "ecke_1x1":
        x0, x1 = -w / 2, w / 2
        b = Bau(M, m, D, t=(0, 0, zf))
        px = [x0 + 0.05] + ([0.0] if w == 2 else []) + ([x1 - 0.05] if form == "ende_1x1" else [])
        for x in px: pfosten(b, x)
        xe = x1 - 0.05 if form == "ende_1x1" else x1
        if form == "wand_1x1":
            xe = x1 - 0.004
            b.kasten(x1 - 0.008, x1, HL - 0.05, HL + 0.05, -0.05, 0.05)            # Wandrosette
        feld(b, x0, xe, art)
        cols.append((x0, x1, zf - 0.05, zf + 0.05))
    else:
        xc = zf
        b = Bau(M, m, D, t=(0, 0, zf))
        pfosten(b, xc)
        feld(b, -0.5, xc, art)
        L = zf + 0.5
        R = np.array([[0, 0, 1], [0, 1, 0], [-1, 0, 0]], float)                     # lokales x -> Welt -z
        b2 = Bau(M, m, lambda q: np.zeros(3), R=R, t=(xc, 0.0, zf - 0.0))
        if L > 0.06: feld(b2, 0.0, L, art)
        cols.append((-0.5, xc + 0.05, zf - 0.05, zf + 0.05)); cols.append((xc - 0.05, xc + 0.05, -0.5, zf + 0.05))
    for (a, c, z0, z1) in cols:
        M.cols.append(("box", (a, c, 0.0, 1.0, z0, z1)))
    extras = dict(funktion="statisch", form=form, lage=lage, zustand=zust, variante=v, block_masse=[w, 1, 1], hoehe_m=1.0,
                  textur_quelle="cc0:stahl_verzinkt_rostadern+blue_metal_plate", quellen=["CC0: stahl_verzinkt_rostadern (Originalset alte Stahlbloecke), Poly Haven blue_metal_plate, rusty_metal_02"])
    if zust == "zerstoert":          # angefahren: Pfosten am Fuss umgebogen, steht schief zur Zellmitte (bleibt in der Zelle, Lord 16.12. 14:07)
        s = 1 if zf < -0.01 else (-1 if zf > 0.01 else (1 if rng.random() < 0.5 else -1)); a = 0.0 if form.startswith("ecke") else min(math.radians(rng.uniform(10, 16)), math.asin(min(0.95, (0.47 + abs(zf)) / 1.05))); roll = math.radians(rng.uniform(6, 12)) * (1 if rng.random() < 0.5 else -1)
        Rx = np.array([[1, 0, 0], [0, math.cos(a), -s * math.sin(a)], [0, s * math.sin(a), math.cos(a)]])
        Rz = np.array([[math.cos(roll), -math.sin(roll), 0], [math.sin(roll), math.cos(roll), 0], [0, 0, 1]])
        mk = ({k: 0 for k in M.prims}, 0)
        M.xform(mk, None, (0, 0, -zf)); M.xform(mk, Rx, (0, 0, zf))          # Pfosten am Fuss umgebogen (Drehpunkt Fussplatte), Platten bleiben am Boden
        M.cols[:] = [("box", (-w / 2, w / 2, 0.0, 0.8, -0.5, 0.5))]
        extras["zustand_info"] = "angefahren, Pfosten am Fuss umgebogen"
    return write_glb(os.path.join(out, nm + ".glb"), nm, M, extras=extras)


if __name__ == "__main__":
    vs = _arg(2, list(VARIANTEN)); fs = _arg(3, list(FORMEN)); ls = _arg(4, list(LAGEN)); zs = _arg(5, ZUSTAENDE)
    log = []
    for v in vs:
        for f in fs:
            for l in ls:
                for z in zs:
                    r = baue(v, f, l, z, OUT); log.append(r)
                    print(r["name"], r["dreiecke"], "Dreiecke", round(r["bytes"] / 1e6, 2), "MB", flush=True)
    os.makedirs(OUT, exist_ok=True); json.dump(log, open(os.path.join(OUT, "p35_log.json"), "w"), indent=1)
