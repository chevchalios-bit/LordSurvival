"""P40 Drahtzaeune als eigene Bloecke (Block-Bauer 2, 16.12.; Audit alte Bloecke: Maschendraht 6,5, Metall-Zauntor 5,5, Industrie-Ecke 2 m
nur 0,73 m -> Neubau; Lord-Regel 07:05 drei Lagen, S-Anschluss Ecken geschlossen, 14:07 zerstoert bleibt in der Zelle; Master v19 Kap. 04c/04d, S23).
Arten:
  maschendraht_verzinkt / maschendraht_gruen: Rundpfosten 42 mm mit Kappe, Geflecht 50 mm (Alpha-Maske, phmat.drahtmaske), 3 Spanndraehte,
      Streben an Ende/Ecke.
  doppelstab_verzinkt / doppelstab_anthrazit: Doppelstabmatte 6/5/6 (Senkrechtstaebe 5 mm je 50 mm, waagerechte Doppelstaebe 6 mm je 200 mm),
      Rechteckpfosten 60x40 mit Klemmleisten.
  industrie: Maschendraht verzinkt 2 m + Y-Ausleger mit 3 Reihen Stacheldraht (Werksgelaende, Depot).
Formen: gerade/ende/ecke je 1x1 (H 1 m) und 1x2 (H 2 m; industrie nur 1x2), Tore tor_1x1, tor_1x2 (Gehtuer 1 Fluegel), tor_2x2 (2 Fluegel).
Ecke wie p31/p35: Arm -x bis zur Ecke bei x = z = z_lage, Arm -z ab der Ecke; Eckpfosten geschlossen.
Lagen: mitte z=0, vorn z=+0,44, hinten z=-0,44. Zustaende heil, _verwittert, _beschaedigt (eingedrueckt), _zerstoert (umgedrueckt, schief zur
Zellmitte, Geflecht aufgerissen; bleibt in der Zelle).
IDs: ls_block_zaun_draht_<art>_<form>_<lage>[_zustand]
Aufruf: python p40_zaun_draht.py <ausgabe> [arten] [formen] [lagen] [zustaende]"""
import zlib, os, sys, math, json
import numpy as np
from glbbau import write_glb as _write_glb
from glbbau import Mesh, write_glb
import phmat as PH

OUT = sys.argv[1] if len(sys.argv) > 1 else "/tmp/p40"
def _arg(i, alle): return sys.argv[i].split(",") if len(sys.argv) > i and sys.argv[i] else alle

ARTEN = {"maschendraht_verzinkt": ("masch", None), "maschendraht_gruen": ("masch", (34, 60, 40)),
         "doppelstab_verzinkt": ("stab", None), "doppelstab_anthrazit": ("stab", (54, 60, 64)), "industrie": ("masch", None)}
FORMEN = {"gerade_1x1": (1, 1), "ende_1x1": (1, 1), "ecke_1x1": (1, 1), "gerade_1x2": (1, 2), "ende_1x2": (1, 2), "ecke_1x2": (1, 2),
          "tor_1x1": (1, 1), "tor_1x2": (1, 2), "tor_2x2": (2, 2)}
LAGEN = {"mitte": 0.0, "vorn": 0.427, "hinten": -0.427}     # Pfosten und Halter buendig, Ueberstand <= 0,02 m
ZUSTAENDE = ["heil", "verwittert", "beschaedigt", "zerstoert"]


def mats(art, zust):
    verw = zust != "heil"; typ, tint = ARTEN[art]; r = 0.22 if zust == "verwittert" else 0.4
    sfx = "_alt" if verw else ""
    if tint is not None:
        lack = PH.mat("blue_metal_plate", 2.5, name="ls_drahtzaun_lack_%s%s" % (art, sfx), tint=tint, ruhig=0.6 if not verw else 0.2, n=512, metal=0.0, dunkel=0.75,
                      rough_add=0.15, flach=0.3, rost_von="rusty_metal_02" if verw else None, rost=r * 0.6, rost_fein=4, rost_ton=0.6)
    else:
        lack = PH.mat("stahl_verzinkt_rostadern", 1.0, name="ls_drahtzaun_zink%s" % sfx, n=512, tint=(150, 152, 150), metal=1.0, ruhig=0.55 if not verw else 0.15, dunkel=1.0 if not verw else 0.85,
                      rost_von="rusty_metal_02" if verw else None, rost=r *  0.3, rost_fein=4, rost_ton=0.6)
    m = dict(lack=lack, typ=typ, tint=tint,
             kappe=PH.farbe("ls_drahtzaun_kappe", (28, 30, 30), rough=0.55),
             draht=lack)
    if typ == "masch":
        m["geflecht"] = PH.drahtmaske("ls_maschendraht_%s%s" % ("gruen" if tint else "zink", sfx), tint=tint, verw=verw,
                                       rough=0.45 if tint is None else 0.6, metal=1.0 if tint is None else 0.0)
    return m


class Bau:
    """Teile in Feld-Koordinaten (x entlang, y hoch, z quer), Verformung D, Platzierung (R, t)."""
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


def NULL_D(q): return np.zeros(3)
NULL_D.eben = True


def pfosten(b, x, H, typ, industrie=False):
    if typ == "stab":       # Rechteckrohr 60x40, Kappe, Fuss im Boden (Betonfundament buendig)
        b.kasten(x - 0.03, x + 0.03, -0.02, H + 0.02, -0.02, 0.02)
        b.kasten(x - 0.032, x + 0.032, H + 0.02, H + 0.03, -0.022, 0.022, mat=b.m["kappe"])
    else:
        top = H + 0.06 if not industrie else H
        b.rohr((x, -0.02, 0.0), (x, top, 0.0), 0.021, stueck=0.25, segs=12)
        if not industrie:
            b.rohr((x, top, 0.0), (x, top + 0.02, 0.0), 0.023, mat=b.m["kappe"], segs=12)
        else:               # Y-Ausleger 45 Grad nach beiden Seiten, 3 Stacheldraehte je Seite (Werkszaun)
            b.rohr((x, H - 0.05, 0.0), (x, H + 0.02, 0.0), 0.024, segs=12)
            for s in AUSL:
                b.rohr((x, H, 0.0), (x, H + 0.32, s * 0.32), 0.016, stueck=0.15, segs=8)
        for y in ([0.05, H / 2, H - 0.05] if not industrie else [0.05, H / 2, H - 0.05]):     # Spanndrahthalter
            b.kasten(x - 0.012, x + 0.012, y - 0.012, y + 0.012, -0.028, 0.028)


AUSL = (1, -1)          # Seiten des Auslegers: mitte Y (beide), vorn/hinten L-Ausleger nach innen (bleibt in der Zelle)


def stacheldraht(b, x0, x1, H):
    for s in AUSL:
        for k in range(1, 4):
            y = H + 0.32 * k / 3.2 + 0.02; z = s * 0.32 * k / 3.2
            b.rohr((x0, y, z), (x1, y, z), 0.0018, mat=b.m["draht"], stueck=0.5, segs=5)
            n = int((x1 - x0) / 0.1)
            for i in range(n):
                xx = x0 + 0.05 + i * 0.1
                for (dy, dz) in ((0.012, 0.012), (0.012, -0.012)):
                    b.rohr((xx - 0.008, y - dy, z - dz), (xx + 0.008, y + dy, z + dz), 0.0012, mat=b.m["draht"], segs=4)


def feld(b, x0, x1, H, m, riss=None):
    """Feld zwischen den Pfostenmitten x0..x1."""
    if m["typ"] == "masch":
        g = m["geflecht"]; uv = g.uv
        for y in (0.05, H / 2, H - 0.05):                                               # Spanndraehte
            b.rohr((x0, y, -0.006), (x1, y, -0.006), 0.0018, mat=m["draht"], stueck=0.25, segs=5)
        eben = riss is None and getattr(b.D, "eben", False)
        st = 0.05 if riss is not None else (0.1 if not eben else 10.0)                  # ebenes Geflecht: ein Viereck (Budget 2 GB, BB1 16.12.)
        xs = np.arange(x0 + 0.025, x1 - 0.024, st); ys = np.arange(0.04, H - 0.02 + 1e-6, st)
        xs = np.append(xs, x1 - 0.025) if (len(xs) == 0 or xs[-1] < x1 - 0.03) else xs; ys = np.append(ys, H - 0.02) if ys[-1] < H - 0.025 else ys
        if len(xs) < 2: xs = np.array([x0 + 0.025, x1 - 0.025])
        P = [[tuple(b.p((x, y, 0.0))) for x in xs] for y in ys]
        UV = [[(x * uv, -y * uv) for x in xs] for y in ys]
        if riss is None:
            b.M.gitter(g, P, UV, hint=b.R @ np.array([0, 0, 1.0]))
        else:            # aufgerissen: Zellen im Riss fehlen, Rand bleibt zackig (Rasterzellen 5 cm)
            cx, cy, rx, ry, rng = riss
            for j in range(len(ys) - 1):
                for i in range(len(xs) - 1):
                    mx, my = (xs[i] + xs[i + 1]) / 2, (ys[j] + ys[j + 1]) / 2
                    if ((mx - cx) / rx) ** 2 + ((my - cy) / ry) ** 2 < 1 + rng.uniform(-0.35, 0.35): continue
                    b.M.gitter(g, [P[j][i:i + 2], P[j + 1][i:i + 2]], [UV[j][i:i + 2], UV[j + 1][i:i + 2]], hint=b.R @ np.array([0, 0, 1.0]))
    else:               # Doppelstabmatte: Matte endet 2 cm vor den Pfosten, Klemmleisten an den Pfosten
        xa, xb = x0 + 0.035, x1 - 0.035
        n = max(2, int(round((xb - xa) / 0.05)))
        for k in range(n + 1):
            x = xa + (xb - xa) * k / n
            if riss is not None:
                cx, cy, rx, ry, rng = riss
                if abs(x - cx) < rx * 0.7:          # Staebe im Riss abgeknickt: unteres Stueck bis kurz vor die Rissmitte
                    yk = cy - ry * rng.uniform(0.3, 0.8)
                    b.rohr((x, 0.04, 0.0), (x, max(0.06, yk), 0.0), 0.0025, stueck=0.3, segs=5)
                    b.rohr((x, cy + ry * rng.uniform(0.3, 0.8), 0.0), (x, H - 0.01, 0.0), 0.0025, stueck=0.3, segs=5)
                    continue
            b.rohr((x, 0.04, 0.0), (x, H - 0.01, 0.0), 0.0025, stueck=0.3, segs=5)
        ys = [y for y in np.arange(0.06, H - 0.04, 0.2)] + [H - 0.04]
        for y in ys:
            for s in (1, -1):
                b.rohr((xa - 0.01, y, s * 0.0055), (xb + 0.01, y, s * 0.0055), 0.003, stueck=0.25, segs=6)
        for x in (x0, x1):                          # Klemmleiste am Pfosten (halbe Breite je Feld)
            for y in ys[::2]:
                xm = x + (0.045 if x == x0 else -0.045)
                b.kasten(min(x, xm), max(x, xm), y - 0.02, y + 0.02, 0.01, 0.016)


def tor(b, x0, x1, H, m, sg):
    """Torfluegel: Rahmen Rohr 40 mm, Fuellung wie das Feld, Schloss am freien Ende. Lokal: Bandachse x = 0, Fluegel nach sg*x."""
    L = x1 - x0; y0, y1 = 0.06, H - 0.02
    xa, xb = (0.0, L) if sg > 0 else (-L, 0.0)
    for (a, c) in (((xa, y0, 0.0), (xb, y0, 0.0)), ((xa, y1, 0.0), (xb, y1, 0.0)), ((xa, y0, 0.0), (xa, y1, 0.0)), ((xb, y0, 0.0), (xb, y1, 0.0))):
        b.rohr(a, c, 0.02, stueck=0.25, segs=10)
    if H > 1.5: b.rohr((xa, (y0 + y1) / 2, 0.0), (xb, (y0 + y1) / 2, 0.0), 0.017, stueck=0.25, segs=8)
    sub = Bau(b.M, m, b.D, b.R, b.t)
    if m["typ"] == "masch":
        g = m["geflecht"]; uv = g.uv
        xs = np.array([xa + 0.02, xb - 0.02]); ys = np.array([y0 + 0.02, y1 - 0.02])          # Torfuellung eben: ein Viereck
        P = [[tuple(b.p((x, y, 0.0))) for x in xs] for y in ys]
        b.M.gitter(g, P, [[(x * uv, -y * uv) for x in xs] for y in ys], hint=b.R @ np.array([0, 0, 1.0]))
    else:
        n = max(2, int(round((xb - xa - 0.04) / 0.05)))
        for k in range(1, n):
            x = xa + (xb - xa) * k / n; b.rohr((x, y0, 0.0), (x, y1, 0.0), 0.0025, stueck=0.4, segs=5)
    xf = xb if sg > 0 else xa                                                       # freies Ende: Schlosskasten + Druecker
    b.kasten(xf - 0.03 * sg - 0.03, xf - 0.03 * sg + 0.03, 0.9, 1.08 if H > 1.5 else 0.95, -0.02, 0.02) if H > 1.1 else b.kasten(xf - 0.06 * sg - 0.025, xf - 0.06 * sg + 0.025, 0.8, 0.92, -0.02, 0.02)
    yd = 1.0 if H > 1.1 else 0.86
    for s in (1, -1):
        b.rohr((xf - 0.03 * sg, yd, s * 0.02), (xf - 0.03 * sg, yd, s * 0.06), 0.008, mat=m["kappe"], segs=8)
        b.rohr((xf - 0.03 * sg, yd, s * 0.06), (xf - 0.15 * sg, yd, s * 0.06), 0.008, mat=m["kappe"], segs=8)
    for y in (y0 + 0.12, y1 - 0.12):                                               # Bandrollen
        b.rohr((0.0, y - 0.04, 0.0), (0.0, y + 0.04, 0.0), 0.014, segs=10)


def write_glb(path, name, M, **kw):
    """Statische beschaedigt/zerstoert-Bloecke in die Zelle einpassen (Vorabpruefung Ueberstand <= 0,02 m, BB1 16.12.)."""
    ex = kw.get("extras") or {}
    if not kw.get("parts") and ex.get("zustand") in ("beschaedigt", "zerstoert"):
        w, h, t = ex["block_masse"]; M.einpassen((-w / 2, -0.02, -t / 2), (w / 2, h, t / 2))
    return _write_glb(path, name, M, **kw)


def baue(art, form, lage, zust, out):
    zf = LAGEN[lage]; w, h = FORMEN[form]; H = float(h) - 0.08 if h == 2 else 1.0 - 0.05
    global AUSL; AUSL = {"mitte": (1, -1), "vorn": (-1,), "hinten": (1,)}[lage]
    if art == "industrie": H = 2.0 - 0.36       # Ausleger ragt bis 2,0 m
    nm = "ls_block_zaun_draht_%s_%s_%s%s" % (art, form, lage, "" if zust == "heil" else "_" + zust)
    rng = np.random.default_rng(zlib.crc32(repr((art, form, lage, zust)).encode()))
    m = mats(art, zust); M = Mesh(); typ = m["typ"]; ind = art == "industrie"
    D = NULL_D
    riss = None
    if zust == "beschaedigt":        # eingedrueckt (Anprall), Geflecht/Matte beult aus
        cx = rng.uniform(-w / 2 + 0.25, w / 2 - 0.25); cy = rng.uniform(0.35, H * 0.6); amp = rng.uniform(0.06, 0.1) * (1 if rng.random() < 0.5 else -1)
        D = lambda q: np.array([0.0, 0.0, amp * max(0.0, 1 - math.hypot((q[0] - cx) / 0.42, (q[1] - cy) / (0.55 * H))) ** 1.4])
    if zust == "zerstoert":
        riss = (rng.uniform(-w / 2 + 0.3, w / 2 - 0.3), rng.uniform(0.3, H * 0.55), rng.uniform(0.18, 0.3), rng.uniform(0.2, 0.35) * H, rng)
    extras = dict(funktion="statisch", form=form, lage=lage, zustand=zust, variante=art, block_masse=[w, h, 1], hoehe_m=round(H + (0.36 if ind else 0.0), 2),
                  quellen=["Poly Haven CC0: metal_plate_02, blue_metal_plate, rusty_metal_02; Maschendraht-Maske prozedural (Masche 50 mm, Draht 2,8 mm)"])
    parts, pt, anims = None, None, None
    if form.startswith("tor"):
        os.environ["LS_COLNAME"] = "-col"
        bx = Bau(M, m, NULL_D, t=(0, 0, zf))
        pfosten(bx, -w / 2 + 0.05, H, typ, ind); pfosten(bx, w / 2 - 0.05, H, typ, ind)
        if ind: stacheldraht(bx, -w / 2 + 0.05, w / 2 - 0.05, H)
        M.cols.append(("box", (-w / 2, -w / 2 + 0.09, 0.0, float(h), zf - 0.04, zf + 0.04))); M.cols.append(("box", (w / 2 - 0.09, w / 2, 0.0, float(h), zf - 0.04, zf + 0.04)))
        fl = []
        xh0, xh1 = -w / 2 + 0.05 + 0.045, w / 2 - 0.05 - 0.045
        if w == 1: fl = [("blatt", xh0, xh1, +1)]
        else: fl = [("blatt", xh0, -0.006, +1), ("blatt2", 0.006, xh1, -1)]
        auf = -1 if zf >= 0 else 1                     # Aufschlag zur Zellmitte/innen
        parts, pt, kan_o, kan_c = {}, {}, [], []
        T = 1.6; ks = [0.0, 0.25, 0.5, 0.75, 1.0]
        for (n_, a, c, sg) in fl:
            B = Mesh(); L = c - a
            bb = Bau(B, m, NULL_D)
            tor(bb, 0.0, L, H, m, sg)
            B.cols.append(("box", (min(0.0, sg * L), max(0.0, sg * L), 0.04, H, -0.025, 0.025)))
            x_ = a if sg > 0 else c
            if zust == "zerstoert":      # oberes Band ausgerissen: Fluegel haengt am unteren Band, abgesackt, verkantet, etwas aufgedrueckt (bleibt in der Zelle)
                sack = math.radians(rng.uniform(4, 7)) * sg; oa = -auf * sg * math.radians(rng.uniform(8, 15))
                Ry = np.array([[math.cos(oa), 0, math.sin(oa)], [0, 1, 0], [-math.sin(oa), 0, math.cos(oa)]])
                Rz = np.array([[math.cos(-sack), -math.sin(-sack), 0], [math.sin(-sack), math.cos(-sack), 0], [0, 0, 1]])
                mk = ({}, 0); B.xform(mk, Ry @ Rz, (x_, 0.0, zf))
                P_ = np.array([p for d in B.prims.values() for p in d["P"]])
                B.xform(mk, None, (min(0.0, w / 2 - 0.01 - P_[:, 0].max()) + max(0.0, -w / 2 + 0.01 - P_[:, 0].min()), max(0.0, -P_[:, 1].min()),
                                   min(0.0, 0.49 - P_[:, 2].max()) + max(0.0, -0.49 - P_[:, 2].min())))
                for k, d in B.prims.items():
                    if k in M.prims:
                        o = len(M.prims[k]["P"])
                        for key in ("P", "N", "T", "C", "S"): M.prims[k].setdefault(key, []).extend(d.get(key, []))
                        M.prims[k]["I"].extend([i + o for i in d["I"]])
                    else: M.prims[k] = d
                M.cols.append(("box", (a, c, 0.0, H, zf - 0.3, zf + 0.3)))
                continue
            parts[n_] = B; pt[n_] = [x_, 0.0, zf]
            ang = [auf * sg * -math.radians(100) * (1 - math.cos(math.pi * k)) / 2 for k in ks]
            q = [(0.0, math.sin(a_ / 2), 0.0, math.cos(a_ / 2)) for a_ in ang]
            kan_o.append(dict(node=n_, path="rotation", values=q)); kan_c.append(dict(node=n_, path="rotation", values=q[::-1]))
        if zust != "zerstoert":
            anims = [dict(name="open", kanaele=kan_o, times=[k * T for k in ks]), dict(name="close", kanaele=kan_c, times=[k * T for k in ks])]
            extras.update(funktion="animiert", clips=["open", "close"], ruhelage="zu", dauer_s=T, oeffnet="drehen", aufschlag="innen" if auf < 0 else "aussen",
                          oeffnung_licht=[round(xh1 - xh0 - 0.04, 3), round(H - 0.06, 3)])
        else:
            parts = None; extras.update(clips=[], zustand_info="oberes Band ausgerissen, Fluegel abgesackt und verkantet")
        return write_glb(os.path.join(out, nm + ".glb"), nm, M, parts=parts, part_t=pt, anims=anims, extras=extras) if parts else \
               write_glb(os.path.join(out, nm + ".glb"), nm, M, extras=extras)
    os.environ["LS_COLNAME"] = "-colonly"
    cols = []
    if not form.startswith("ecke"):
        x0, x1 = -w / 2, w / 2
        b = Bau(M, m, D, t=(0, 0, zf))
        pfosten(b, x0 + 0.05, H, typ, ind)
        xe = x1
        if form.startswith("ende"):
            pfosten(b, x1 - 0.05, H, typ, ind); xe = x1 - 0.05
            if typ == "masch": b.rohr((x1 - 0.05, H * 0.62, 0.0), (x1 - 0.05 - 0.55 * H / 1.92, 0.0, 0.0), 0.017, stueck=0.2, segs=8)     # Strebe am Endpfosten
        feld(b, x0 + 0.05, xe if form.startswith("ende") else x1 + 0.05, H, m, riss)
        if ind: stacheldraht(b, x0 + 0.05, xe if form.startswith("ende") else x1 + 0.05, H)
        cols.append((x0, x1, zf - 0.04, zf + 0.04))
    else:
        xc = zf
        b = Bau(M, m, D, t=(0, 0, zf))
        pfosten(b, xc, H, typ, ind)
        feld(b, -0.5 + 0.05, xc, H, m, riss)
        if ind: stacheldraht(b, -0.45, xc, H)
        if typ == "masch":
            b.rohr((xc, H * 0.62, 0.0), (xc - min(0.42, 0.5 * H / 1.92), 0.0, 0.0), 0.017, stueck=0.2, segs=8)
        L = zf + 0.5
        R = np.array([[0, 0, 1], [0, 1, 0], [-1, 0, 0]], float)                       # lokales x -> Welt -z
        b2 = Bau(M, m, NULL_D, R=R, t=(xc, 0.0, zf))
        if L > 0.1:
            feld(b2, 0.0, L + 0.05, H, m)
            if ind: stacheldraht(b2, 0.0, L + 0.05, H)
        cols.append((-0.5, xc + 0.04, zf - 0.04, zf + 0.04)); cols.append((xc - 0.04, xc + 0.04, -0.5, zf + 0.04))
    hc = float(h)
    for (a, c, z0, z1) in cols:
        M.cols.append(("box", (a, c, 0.0, hc, z0, z1)))
    if zust == "zerstoert":          # umgedrueckt: Pfosten am Fuss gebogen, schief zur Zellmitte (bleibt in der Zelle, Lord 16.12. 14:07)
        s = 1 if zf < -0.01 else (-1 if zf > 0.01 else (1 if rng.random() < 0.5 else -1))
        a = 0.0 if form.startswith("ecke") else min(math.radians(rng.uniform(9, 14)), math.asin(min(0.95, (0.47 + abs(zf)) / (H + (0.36 if ind else 0) + 0.05))))
        roll = math.radians(rng.uniform(3, 7)) * (1 if rng.random() < 0.5 else -1)
        Rx = np.array([[1, 0, 0], [0, math.cos(a), -s * math.sin(a)], [0, s * math.sin(a), math.cos(a)]])
        Rz = np.array([[math.cos(roll), -math.sin(roll), 0], [math.sin(roll), math.cos(roll), 0], [0, 0, 1]])
        mk = ({k: 0 for k in M.prims}, 0)
        M.xform(mk, None, (0, 0, -zf)); M.xform(mk, Rx @ Rz, (0, 0, zf))
        P_ = np.array([p for d in M.prims.values() for p in d["P"]])
        M.xform(mk, None, (min(0.0, w / 2 - P_[:, 0].max()) + max(0.0, -w / 2 - P_[:, 0].min()), max(0.0, -P_[:, 1].min()),
                           min(0.0, 0.5 - P_[:, 2].max()) + max(0.0, -0.5 - P_[:, 2].min())))
        M.cols[:] = [("box", (-w / 2, w / 2, 0.0, hc * 0.85, -0.5, 0.5))] if not form.startswith("ecke") else M.cols
        extras["zustand_info"] = "umgedrueckt, Pfosten am Fuss gebogen, Geflecht aufgerissen"
    return write_glb(os.path.join(out, nm + ".glb"), nm, M, extras=extras)


def gueltig(art, form):
    return not (art == "industrie" and form.endswith("1x1"))


if __name__ == "__main__":
    vs = _arg(2, list(ARTEN)); fs = _arg(3, list(FORMEN)); ls = _arg(4, list(LAGEN)); zs = _arg(5, ZUSTAENDE)
    log = []
    for v in vs:
        for f in fs:
            if not gueltig(v, f): continue
            for l in ls:
                for z in zs:
                    r = baue(v, f, l, z, OUT); log.append(r)
                    print(r["name"], r["dreiecke"], "Dreiecke", round(r["bytes"] / 1e6, 2), "MB", flush=True)
    os.makedirs(OUT, exist_ok=True); json.dump(log, open(os.path.join(OUT, "p40_log.json"), "w"), indent=1)
