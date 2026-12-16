"""P39 Holz-Fluegeltore (Werkstatt-Hinterhof WSx-16, Scheunentor WSx-15, Hoftor Holz) als eigene Bloecke im Blockraster
(Block-Bauer 2, 16.12.; Master v19 Kap. 04c/04d, S23). Der Block ist die Oeffnung (ganze Zellen), Laibung = Nachbar-Wandbloecke.
Aufbau je Fluegel: senkrechte Bretter (Poly-Haven-CC0 weathered_planks, Brettfugen der Geometrie liegen auf den Fugen des Scans,
Nagelreihen des Scans liegen auf den Riegeln), innen Riegel + Strebe (Z), aussen Langbaender aus Flachstahl, Ueberschlagleiste,
Ueberwurf mit Ring, Bodenriegel. Zarge: Holzpfosten an den Zellkanten + Sturzbalken.
Bauarten/Groessen: 3x2 (Hoftor), 3x3, 4x3 (Werkstatt), 5x3 (Scheune), 4x4.
Varianten (Anstrich): natur (Scan), scheunenrot, tannengruen, taubenblau, grau_verwittert.
Lagen: mitte/vorn/hinten (Torebene z 0 / +0,42 / -0,42); Aufschlag: vorn -> nach aussen (+z), sonst nach innen.
Zustaende: heil, verwittert (Farbe abgewittert), beschaedigt (Bretter fehlen/gebrochen, Fluegel haengt), zerstoert (ein Fluegel aus
dem oberen Band gerissen, abgesackt und verkantet, Bretter fehlen - bleibt in der Zelle, Lord 16.12. 14:07).
Knoten: Wurzel <id> + "<id>-col", Fluegel "blatt"/"blatt-col" und "blatt2"/"blatt2-col" im selben Clip, Clips open/close, Ruhelage zu.
IDs: ls_block_fluegeltor_holz_<variante>_<w>x<h>_<lage>[_zustand]
Aufruf: python p39_fluegeltor_holz.py <ausgabe> [varianten] [groessen] [lagen] [zustaende]"""
import zlib
import os, sys, math, json
import numpy as np
os.environ.setdefault("LS_COLNAME", "-col")
from glbbau import Mesh, write_glb
import phmat as PH

OUT = sys.argv[1] if len(sys.argv) > 1 else "/tmp/p39"
def _arg(i, alle): return sys.argv[i].split(",") if len(sys.argv) > i and sys.argv[i] else alle

VARIANTEN = {"natur": None, "scheunenrot": (128, 44, 32), "tannengruen": (46, 72, 52), "taubenblau": (82, 102, 118), "grau_verwittert": (118, 114, 106)}
GROESSEN = [(3, 2), (3, 3), (4, 3), (5, 3), (4, 4)]
LAGEN = {"mitte": 0.0, "vorn": 0.42, "hinten": -0.42}
ZUSTAENDE = ["heil", "verwittert", "beschaedigt", "zerstoert"]
KACHEL = 2.0                  # weathered_planks: 2,0 m, 9 Bretter je Kachel
BB = KACHEL / 9.0             # Brettbreite aus dem Scan
FUGE_U = 0.0535               # Lage der ersten Brettfuge in der Kachel (u), aus der Hoehenkarte bestimmt
NAGEL_Y = (0.6, 1.425)        # Nagelreihen des Scans (y mod 2 m) -> dort sitzen die Riegel
PF, PT = 0.10, 0.12           # Zargenpfosten Ansicht / Tiefe
BD = 0.028                    # Brettdicke


def mats(v, zust):
    verw = zust != "heil"; t = VARIANTEN[v]
    if t is None:
        holz = PH.mat("weathered_planks", KACHEL, name="ls_tor_holz_natur%s" % ("_alt" if verw else ""), n=1024, metal=0.0, dunkel=1.25 if not verw else 1.1)
    else:     # Anstrich auf Holz: Scan-Helligkeit bleibt, beim Verwittern scheint das graue Holz durch (weniger Deckung)
        holz = PH.mat("weathered_planks", KACHEL, name="ls_tor_holz_%s%s" % (v, "_alt" if verw else ""), n=1024, metal=0.0, tint=t if not verw else tuple(int(c * 0.7 + 100 * 0.3) for c in t),
                      flach=0.25 if not verw else 0.0, rough_add=0.05)
    riegel = PH.mat("weathered_planks", KACHEL, name="ls_tor_riegel%s" % ("_alt" if verw else ""), n=512, metal=0.0, dunkel=1.0 if not verw else 0.85)
    eisen = PH.mat("rusty_metal_02", 1.0, name="ls_tor_bandeisen%s" % ("_alt" if verw else ""), tint=(40, 38, 36), flach=0.5 if not verw else 0.2, n=256, metal=0.5, rough_add=0.2,
                   rost_von="rust_coarse_01" if verw else None, rost=0.3, rost_fein=3, rost_ton=0.7)
    return dict(holz=holz, riegel=riegel, eisen=eisen, zarge=riegel)


def brett(B, m, x0, x1, y0, y1, z0, z1, slot, rng, bruch=None):
    """Senkrechtes Brett: wird an der Scan-Stelle seines Brettes (slot) gebaut und dann verschoben -> UV zeigt genau ein Scan-Brett.
    bruch = (y_unten, y_oben): Brett fehlt dazwischen (gebrochen, Zackenkante)."""
    u0 = (FUGE_U + (slot % 9) / 9.0) * KACHEL + 0.004             # Weltlage dieses Scan-Brettes in der Kachel
    dx = u0 - x0; mk = B.mark()
    teile = [(y0, y1)] if bruch is None else [(y0, bruch[0]), (bruch[1], y1)]
    for (a, b) in teile:
        if b - a < 0.05: continue
        B.box(m["holz"], x0 + dx, x1 + dx, a, b, z0, z1, ch=0.002, col=False)
    if bruch is not None:                                         # Zacken an den Bruchkanten
        for yb, s in ((bruch[0], 1), (bruch[1], -1)):
            if (s > 0 and yb - y0 < 0.06) or (s < 0 and y1 - yb < 0.06): continue
            n = 3; w_ = (x1 - x0) / n
            for k in range(n):
                hh = rng.uniform(0.02, 0.09)
                B.prism_y(m["holz"], [(x0 + dx + k * w_, z0), (x0 + dx + (k + 1) * w_, z0), (x0 + dx + (k + 1) * w_, z1), (x0 + dx + k * w_, z1)],
                          yb if s > 0 else yb - hh, yb + hh if s > 0 else yb, col=False)
    B.xform(mk, None, (-dx, 0.0, 0.0))


def balken(B, mat, cx, cy, L, b, z0, z1, ang, slot, ch=0.004):
    """Waagerechter/schraeger Balken mit Maserung laengs: als senkrechtes Brett an der Scan-Stelle (slot) bauen, um 90 Grad (+ang) drehen, an (cx, cy) setzen."""
    u0 = (FUGE_U + (slot % 9) / 9.0) * KACHEL + 0.03 + b / 2; v0 = 0.3 + L / 2      # Brettmitte im Scan, Fugen bleiben ausserhalb
    mk = B.mark(); B.box(mat, u0 - b / 2, u0 + b / 2, v0 - L / 2, v0 + L / 2, z0, z1, ch=ch, col=False)
    B.xform(mk, None, (-u0, -v0, 0.0))
    a = ang + math.pi / 2
    Rz = np.array([[math.cos(a), -math.sin(a), 0], [math.sin(a), math.cos(a), 0], [0, 0, 1]])
    B.xform(mk, Rz, (cx, cy, 0.0))


def fluegel(B, m, bw, H, sg, zust, rng, aussen):
    """Fluegel lokal: Bandachse x = 0, Fluegel nach sg*x (sg = +1 links angeschlagen), y 0.03..H, Bretter aussen (z = aussen*), Riegel innen."""
    y0, y1 = 0.02, H
    nb = max(2, int(round(bw / BB))); w_ = bw / nb
    zb0, zb1 = (0.0, BD) if aussen > 0 else (-BD, 0.0)
    fehlt = set()
    if zust in ("beschaedigt", "zerstoert"):
        for _ in range(1 if zust == "beschaedigt" else 3):
            fehlt.add(int(rng.integers(1, nb - 1)))
    for k in range(nb):
        xa, xb = k * w_ - 0.0005, (k + 1) * w_ + 0.0005          # Nut und Feder: dicht, Fuge zeigt der Scan
        if sg < 0: xa, xb = -xb, -xa
        br = None
        if k in fehlt:
            lo = rng.uniform(0.15, 0.6); br = (lo, min(y1 - 0.2, lo + rng.uniform(0.5, 1.2)))
        brett(B, m, xa, xb, y0, y1, zb0, zb1, int(rng.integers(0, 9)), rng, bruch=br)
    zr0, zr1 = (zb0 - 0.035, zb0) if aussen > 0 else (zb1, zb1 + 0.035)            # Riegel auf der Innenseite
    rys = [y for base in (0.0, 2.0) for y in (base + NAGEL_Y[0], base + NAGEL_Y[1]) if 0.1 < y < H - 0.1][:3]
    if H - rys[-1] > 0.5: rys.append(H - 0.18)
    xl, xr = (0.04, bw - 0.04) if sg > 0 else (-bw + 0.04, -0.04)
    for y in rys:
        balken(B, m["riegel"], (xl + xr) / 2, y, xr - xl, 0.14, zr0, zr1, 0.0, int(rng.integers(0, 9)))
    for i in range(len(rys) - 1):                                                      # Streben (Z), Fuss an der Bandseite
        ya, yb = rys[i] + 0.07, rys[i + 1] - 0.07
        xa, xb = (0.16, bw - 0.16) if sg > 0 else (-0.16, -bw + 0.16)
        L = math.hypot(xb - xa, yb - ya) - 0.06; a = math.atan2(yb - ya, xb - xa)
        balken(B, m["riegel"], (xa + xb) / 2, (ya + yb) / 2, L, 0.12, zr0, zr1, a, int(rng.integers(0, 9)))
    za = zb1 + 0.0015 if aussen > 0 else zb0 - 0.0055                               # Langbaender aussen (Flachstahl 50x5) mit Kloben-Rolle an x=0
    for y in (rys[0], rys[-1]):
        x_end = sg * min(bw * 0.75, 1.3)
        B.box(m["eisen"], min(0.0, x_end), max(0.0, x_end), y - 0.025, y + 0.025, za, za + 0.004, ch=0.001, col=False)
        B.tube(m["eisen"], (0.0, y - 0.05, za), (0.0, y + 0.05, za), 0.014, segs=10, col=False)
        for t in np.linspace(0.08, abs(x_end) - 0.04, 5):
            c = np.array([sg * t, y, za + 0.004]); B.tube(m["eisen"], c, c + np.array([0, 0, 0.004 if aussen > 0 else -0.004]), 0.007, segs=6, col=False)
    B.cols.append(("box", (min(0.0, sg * bw), max(0.0, sg * bw), y0, y1, min(zb0, zr0), max(zb1, zr1))))
    return rys


def baue(v, w, h, lage, zust, out):
    zc = LAGEN[lage]
    nm = "ls_block_fluegeltor_holz_%s_%dx%d_%s%s" % (v, w, h, lage, "" if zust == "heil" else "_" + zust)
    rng = np.random.default_rng(zlib.crc32(repr((v, w, h, lage, zust)).encode()))
    m = mats(v, zust); R = Mesh()
    for x0 in (-w / 2, w / 2 - PF):                                                     # Zarge: Pfosten + Sturzbalken
        R.box(m["zarge"], x0, x0 + PF, 0.0, h, zc - PT / 2, zc + PT / 2, ch=0.006)
    balken(R, m["zarge"], 0.0, h - 0.07, w, 0.14, zc - PT / 2, zc + PT / 2, 0.0, 4, ch=0.006)
    R.cols.append(("box", (-w / 2, w / 2, h - 0.14, h, zc - PT / 2, zc + PT / 2)))
    R.box(m["eisen"], -0.06, 0.06, 0.0, 0.012, zc - 0.03, zc + 0.03, ch=0.002, col=False)            # Bodenanschlag Mitte
    auf = 1 if lage == "vorn" else -1                                                   # Aufschlagseite
    aussen = 1                                                                          # Bretter immer aussen (+z)
    H = h - 0.14 - 0.01; bw = (w - 2 * PF - 0.02) / 2
    zf = zc + (PT / 2 - BD if auf > 0 else -PT / 2 + 0.035)                            # Fluegel in der Zarge, Bretter buendig mit der Aussenkante (vorn) bzw. Anschlag innen
    zf = max(-0.49 + 0.04, min(0.49 - BD, zf))
    hl, hr = -w / 2 + PF + 0.004, w / 2 - PF - 0.004
    B1 = Mesh(); rys = fluegel(B1, m, bw, H, +1, zust, rng, aussen)
    B2 = Mesh(); fluegel(B2, m, bw, H, -1, zust, rng, aussen)
    B2.box(m["riegel"], -bw - 0.035, -bw + 0.045, 0.02, H, BD, BD + 0.022, ch=0.003, col=False)        # Ueberschlagleiste ueber dem Mittelspalt
    yr = 1.05; B2.box(m["eisen"], -bw - 0.02, -bw + 0.04, yr - 0.03, yr + 0.03, BD + 0.022, BD + 0.028, ch=0.001, col=False)        # Ueberwurf + Ring
    B2.tube(m["eisen"], (-bw + 0.01, yr - 0.03, BD + 0.04), (-bw + 0.01, yr - 0.12, BD + 0.04), 0.008, segs=8, col=False)
    fl = [("blatt", B1, hl, +1), ("blatt2", B2, hr, -1)]
    extras = dict(block_masse=[w, h, 1], lage=lage, zustand=zust, variante=v, oeffnung_licht=[round(w - 2 * PF - 2 * 0.07, 3), round(H, 3)], aufschlag="aussen" if auf > 0 else "innen",
                  quellen=["Poly Haven CC0: weathered_planks (Brettfugen/Nagelreihen auf Geometrie abgestimmt), rusty_metal_02, rust_coarse_01"])
    if zust == "zerstoert":       # rechter Fluegel: oberes Band ausgerissen, abgesackt, verkantet einen Spalt offen; linker zu, Bretter fehlen
        raum = 0.47 + abs(zc)
        for (n_, B_, x_, sg) in fl:
            mk = ({}, 0)
            if n_ == "blatt2":
                dz_ = -1 if zc >= 0 else 1
                oa = -dz_ * sg * min(math.radians(rng.uniform(10, 18)), math.asin(min(0.95, (raum - 0.06) / bw)))
                sack = math.radians(rng.uniform(2.5, 4.0)) * sg
            else: oa, sack = 0.0, 0.0
            Ry = np.array([[math.cos(oa), 0, math.sin(oa)], [0, 1, 0], [-math.sin(oa), 0, math.cos(oa)]])
            Rz = np.array([[math.cos(-sack), -math.sin(-sack), 0], [math.sin(-sack), math.cos(-sack), 0], [0, 0, 1]])
            B_.xform(mk, Ry @ Rz, (x_, 0.0, zf))
            P_ = np.array([p for d in B_.prims.values() for p in d["P"]])
            B_.xform(mk, None, (min(0.0, w / 2 - 0.01 - P_[:, 0].max()) + max(0.0, -w / 2 + 0.01 - P_[:, 0].min()), max(0.0, -P_[:, 1].min()),
                                min(0.0, 0.49 - P_[:, 2].max()) + max(0.0, -0.49 - P_[:, 2].min())))
            for k, d in B_.prims.items():
                if k in R.prims:
                    o = len(R.prims[k]["P"])
                    for key in ("P", "N", "T", "C", "S"): R.prims[k].setdefault(key, []).extend(d.get(key, []))
                    R.prims[k]["I"].extend([i + o for i in d["I"]])
                else: R.prims[k] = d
            R.cols.extend(B_.cols)
        return write_glb(os.path.join(out, nm + ".glb"), nm, R, extras=dict(extras, funktion="statisch", clips=[], zustand_info="Fluegel aus dem oberen Band gerissen, abgesackt und verkantet, Bretter fehlen"))
    T = 2.0; ks = [0.0, 0.25, 0.5, 0.75, 1.0]
    kan_o, kan_c, parts, pt = [], [], {}, {}
    for (n_, B_, x_, sg) in fl:
        ang = [auf * sg * -math.radians(95) * (1 - math.cos(math.pi * k)) / 2 for k in ks]
        q = [(0.0, math.sin(a / 2), 0.0, math.cos(a / 2)) for a in ang]
        kan_o.append(dict(node=n_, path="rotation", values=q)); kan_c.append(dict(node=n_, path="rotation", values=q[::-1]))
        parts[n_] = B_; pt[n_] = [x_, 0.0, zf]
    anims = [dict(name="open", kanaele=kan_o, times=[k * T for k in ks]), dict(name="close", kanaele=kan_c, times=[k * T for k in ks])]
    return write_glb(os.path.join(out, nm + ".glb"), nm, R, parts=parts, part_t=pt, anims=anims,
                     extras=dict(extras, funktion="animiert", clips=["open", "close"], ruhelage="zu", dauer_s=T, oeffnet="drehen"))


if __name__ == "__main__":
    vs = _arg(2, list(VARIANTEN)); gs = [tuple(map(int, g.split("x"))) for g in _arg(3, ["%dx%d" % g for g in GROESSEN])]
    ls = _arg(4, list(LAGEN)); zs = _arg(5, ZUSTAENDE); log = []
    for v in vs:
        for (w, h) in gs:
            for l in ls:
                for z in zs:
                    r = baue(v, w, h, l, z, OUT); log.append(r)
                    print(r["name"], r["dreiecke"], "Dreiecke", round(r["bytes"] / 1e6, 2), "MB", flush=True)
    os.makedirs(OUT, exist_ok=True); json.dump(log, open(os.path.join(OUT, "p39_log.json"), "w"), indent=1)
