"""P38 Schachtdeckel und Gullys als eigene Bodenbloecke 1x1 (Block-Bauer 2, 16.12.; Planer TKx-14 Bodenentwaesserung Tankstelle:
Gully-Gitter, Oelabscheider-Schacht; Master v19 Kap. 04d, S23). Gusseisen-Rahmen und -Deckel auf Betonkranz, darunter ein Schacht.
Varianten:
  gully_schlitz       Aufsatz 50x50, Schlitzrost (Stege laengs)
  gully_masche        Aufsatz 50x50, Maschenrost
  oelabscheider_rund  Schachtabdeckung D 625, geschlossen, Noppenmuster + Ring, zwei Aushebeschlitze (Oelabscheider-Schacht)
  kanal_rund          Schachtabdeckung D 625 mit Lueftungsloechern (Kanal)
  schacht_beton       Betondeckel 80x80 mit Stahlkante und zwei Aushebeoesen
Lagen = Oberkante: vorn 1,0 (Bodenblock mit Schacht 0,9 tief), mitte 0,5 (Schacht 0,4), hinten 0,04 (nur Kranz + Deckel auf dem Boden).
Zustaende: heil, verwittert (Rost, Schmutz in den Schlitzen), beschaedigt (Deckel versetzt/klappert),
zerstoert (Scharnier abgerissen, Deckel schraeg nach oben aufgehebelt, Schacht offen - nichts faellt, alles bleibt in der Zelle, Lord 16.12. 14:07).
Animiert wie Luken: Deckel "blatt" klappt um die Hinterkante NACH OBEN (Lord 16.12. 15:25), Clips open/close, Ruhelage zu; zerstoert statisch. IDs: ls_block_schachtdeckel_<variante>_1x1_<lage>[_zustand]
Aufruf: python p38_schachtdeckel.py <ausgabe> [varianten] [lagen] [zustaende]"""
import zlib
import os, sys, math, json
import numpy as np
os.environ.setdefault("LS_COLNAME", "-col")      # animiert: Wurzel "<id>-col", Deckel "blatt"/"blatt-col"
from glbbau import Mesh, write_glb
import phmat as PH

OUT = sys.argv[1] if len(sys.argv) > 1 else "/tmp/p38"
def _arg(i, alle): return sys.argv[i].split(",") if len(sys.argv) > i and sys.argv[i] else alle

VARIANTEN = {"gully_schlitz": ("q", 0.50), "gully_masche": ("q", 0.50), "oelabscheider_rund": ("r", 0.625), "kanal_rund": ("r", 0.625), "schacht_beton": ("q", 0.80)}
LAGEN = {"vorn": 1.0, "mitte": 0.5, "hinten": 0.04}
ZUSTAENDE = ["heil", "verwittert", "beschaedigt", "zerstoert"]
RF = 0.045        # Rahmenbreite Guss
NICHT_AUFHEBELN = set()   # Varianten, deren zerstoert-Deckel nicht aufgehebelt wird (p85 Kanaldeckel: gebrochen)


def mats(zust):
    verw = zust != "heil"
    guss = PH.mat("rusty_metal_02", 1.0, name="ls_guss%s" % ("_alt" if verw else ""), tint=(66, 63, 58), flach=0.35 if not verw else 0.1, dunkel=0.9 if not verw else 1.0,
                  n=512, metal=0.6, rough_add=0.15, rost_von="rust_coarse_01" if verw else None, rost=0.25 if zust == "verwittert" else 0.4, rost_fein=3, rost_ton=0.7)
    beton = PH.mat("concrete", 4.0, name="ls_schacht_beton%s" % ("_alt" if verw else ""), n=1024, metal=0.0, dunkel=1.0 if not verw else 0.85)
    innen = PH.mat("concrete", 4.0, name="ls_schacht_innen", n=512, metal=0.0, dunkel=0.32)
    wasser = PH.farbe("ls_schacht_wasser", (14, 15, 12), rough=0.05)
    return dict(guss=guss, beton=beton, innen=innen, wasser=wasser, stahl=PH.farbe("ls_stahl_kante", (92, 92, 88), rough=0.45, metal=1.0))


def kreis(r, n=40, cx=0.0, cz=0.0):
    return [(cx + r * math.cos(2 * math.pi * k / n), cz + r * math.sin(2 * math.pi * k / n)) for k in range(n)]


def ring_q(M, mat, a, b, y0, y1, col=True):
    """Quadratischer Ring: aussen Halbmass a, innen Halbmass b."""
    for (x0, x1, z0, z1) in ((-a, a, -a, -b), (-a, a, b, a), (-a, -b, -b, b), (b, a, -b, b)):
        M.box(mat, x0, x1, y0, y1, z0, z1, ch=0.003, col=col)


def ring_r(M, mat, ra, ri, y0, y1, n=40):
    """Runder Ring als Segmentprismen (konvex je Segment)."""
    for k in range(n):
        a0, a1 = 2 * math.pi * k / n, 2 * math.pi * (k + 1) / n
        pts = [(ri * math.cos(a0), ri * math.sin(a0)), (ra * math.cos(a0), ra * math.sin(a0)), (ra * math.cos(a1), ra * math.sin(a1)), (ri * math.cos(a1), ri * math.sin(a1))]
        M.prism_y(mat, pts, y0, y1, col=False)


def ring_qr(M, mat, half, ri, y0, y1, n=48):
    """Quadratische Platte (Halbmass half) mit runder Oeffnung ri; n Vielfaches von 8, damit die Ecken auf Segmentgrenzen liegen."""
    def aus(a):
        c, s_ = math.cos(a), math.sin(a); f = half / max(abs(c), abs(s_)); return (c * f, s_ * f)
    for k in range(n):
        a0, a1 = 2 * math.pi * k / n, 2 * math.pi * (k + 1) / n
        M.prism_y(mat, [(ri * math.cos(a0), ri * math.sin(a0)), aus(a0), aus(a1), (ri * math.cos(a1), ri * math.sin(a1))], y0, y1, col=False)


def deckel(D, m, v, form, L, zust, rng):
    """Deckel lokal, Oberkante y = 0, Mitte (0, 0)."""
    h = L / 2 - RF - 0.004
    if v == "schacht_beton":
        D.box(m["beton"], -h, h, -0.09, 0.0, -h, h, ch=0.006, col=False)
        for (x0, x1, z0, z1) in ((-h, h, -h, -h + 0.008), (-h, h, h - 0.008, h), (-h, -h + 0.008, -h, h), (h - 0.008, h, -h, h)):
            D.box(m["stahl"], x0, x1, -0.09, 0.0005, z0, z1, ch=0.0, col=False)
        for xx in (-0.22, 0.22):                                                              # Aushebeoesen versenkt
            D.box(m["innen"], xx - 0.04, xx + 0.04, -0.03, 0.0008, -0.02, 0.02, ch=0.0, col=False)
            D.tube(m["stahl"], (xx - 0.025, -0.012, 0.0), (xx + 0.025, -0.012, 0.0), 0.006, segs=8, col=False)
    elif form == "q":
        D.box(m["guss"], -h, h, -0.05, -0.04, -h, h, ch=0.0, col=False)                     # Boden des Aufsatzes (Schmutzfang, dunkel durch Schlitze sichtbar)
        ring_q(D, m["guss"], h, h - 0.02, -0.05, 0.0, col=False)
        if v == "gully_schlitz":
            n = 12; w_ = (2 * h - 0.04) / n
            for k in range(1, n):
                x = -h + 0.02 + k * w_; D.box(m["guss"], x - 0.006, x + 0.006, -0.045, 0.0, -h + 0.02, h - 0.02, ch=0.001, col=False)
            D.box(m["guss"], -h + 0.02, h - 0.02, -0.045, 0.0, -0.008, 0.008, ch=0.001, col=False)
        else:
            n = 9; w_ = (2 * h - 0.04) / n
            for k in range(1, n):
                t = -h + 0.02 + k * w_
                D.box(m["guss"], t - 0.005, t + 0.005, -0.045, 0.0, -h + 0.02, h - 0.02, ch=0.001, col=False)
                D.box(m["guss"], -h + 0.02, h - 0.02, -0.045, -0.002, t - 0.005, t + 0.005, ch=0.001, col=False)
        if zust != "heil":                                                                    # Laub/Schlamm im Schmutzfang
            D.box(m["innen"], -h + 0.02, h - 0.02, -0.04, -0.03, -h + 0.02, h - 0.02, ch=0.0, col=False)
    else:
        r = L / 2 - RF - 0.004
        D.prism_y(m["guss"], kreis(r, 48), -0.05, 0.0, col=False)
        ring_r(D, m["guss"], r - 0.03, r - 0.05, 0.0, 0.006, n=40)                            # erhabener Ring
        if v == "oelabscheider_rund":
            for i in range(-7, 8):
                for j in range(-7, 8):
                    x, z = i * 0.034, j * 0.034
                    if math.hypot(x, z) < r - 0.07 and not (abs(z) < 0.03 and 0.12 < abs(x) < 0.2):
                        D.prism_y(m["guss"], [(x - 0.008, z), (x, z - 0.008), (x + 0.008, z), (x, z + 0.008)], 0.0, 0.005, col=False)   # Rautennoppen
        else:
            for k in range(8):
                a = 2 * math.pi * k / 8; x, z = 0.17 * math.cos(a), 0.17 * math.sin(a)
                D.prism_y(m["wasser"], kreis(0.018, 10, x, z), 0.0, 0.0008, col=False)                                       # Lueftungsloecher (dunkel)
            for i in range(-5, 6):
                x = i * 0.04
                if abs(x) < r - 0.08: D.box(m["guss"], x - 0.006, x + 0.006, 0.0, 0.004, -math.sqrt(max(0.0, (r - 0.08) ** 2 - x * x)), math.sqrt(max(0.0, (r - 0.08) ** 2 - x * x)), ch=0.0, col=False)
        for xx in (-0.16, 0.16):                                                               # Aushebeschlitze
            D.box(m["wasser"], xx - 0.03, xx + 0.03, 0.0, 0.0008, -0.008, 0.008, ch=0.0, col=False)
    D.cols.append(("box", (-h, h, -0.05, 0.0, -h, h)))


def baue(v, lage, zust, out):
    form, L = VARIANTEN[v]; yt = LAGEN[lage]
    nm = "ls_block_schachtdeckel_%s_1x1_%s%s" % (v, lage, "" if zust == "heil" else "_" + zust)
    rng = np.random.default_rng(zlib.crc32(repr((v, lage, zust)).encode()))
    m = mats(zust); R = Mesh()
    oi = L / 2 - RF + 0.002 if form == "q" else L / 2 - RF + 0.002      # lichte Oeffnung (Halbmass bzw. Radius)
    # Betonkranz bis an die Zellkanten, Schacht darunter (vorn/mitte)
    yb = 0.0 if lage == "hinten" else yt - (0.9 if lage == "vorn" else 0.42)
    ring_q(R, m["beton"], 0.5, L / 2 + 0.002, yb if lage == "hinten" else 0.0, yt - 0.0)
    if lage != "hinten":
        if form == "q": ring_q(R, m["innen"], L / 2 + 0.002, oi, yb, yt - 0.10, col=False)
        else:
            for (x0, x1, z0, z1) in ((-L / 2, L / 2, -L / 2, -oi * 0.72), (-L / 2, L / 2, oi * 0.72, L / 2), (-L / 2, -oi * 0.72, -oi * 0.72, oi * 0.72), (oi * 0.72, L / 2, -oi * 0.72, oi * 0.72)):
                R.box(m["innen"], x0, x1, yb, yt - 0.10, z0, z1, ch=0.0, col=False)
        R.box(m["beton"], -0.5, 0.5, 0.0, yb, -0.5, 0.5, ch=0.0, col=True) if yb > 0.01 else None
        R.box(m["wasser"], -oi, oi, yb, yb + 0.004, -oi, oi, ch=0.0, col=False)                  # Schachtsohle mit Wasserfilm
    else:
        R.box(m["innen"], -oi, oi, 0.0, 0.004, -oi, oi, ch=0.0, col=False)
    # Gussrahmen buendig mit der Oberkante: oben Falz (Deckel liegt darin, 3 mm Fuge), unten Auflagerlippe
    hd = L / 2 - RF - 0.004; mg = m["guss" if v != "schacht_beton" else "stahl"]
    if form == "q":
        ring_q(R, mg, L / 2 + 0.002, hd + 0.003, yt - 0.05, yt, col=False)
        ring_q(R, mg, L / 2 + 0.002, oi - 0.02, yt - 0.10, yt - 0.05, col=False)
    else:
        ring_qr(R, mg, L / 2 + 0.002, hd + 0.003, yt - 0.05, yt)
        ring_qr(R, mg, L / 2 + 0.002, oi - 0.02, yt - 0.10, yt - 0.05)
    D = Mesh(); deckel(D, m, v, form, L, zust, rng); mk = ({}, 0)
    h = L / 2 - RF - 0.004; hz = -h - 0.002                     # Scharnierachse an der Hinterkante, Deckel klappt NACH OBEN auf (Lord 16.12. 15:25)
    for xx in (-h * 0.55, h * 0.55):                             # Scharnierlappen + Bolzen
        D.box(m["guss"], xx - 0.03, xx + 0.03, -0.03, 0.0, -h - 0.004, -h + 0.03, ch=0.003, col=False)
        D.tube(m["stahl"], (xx - 0.035, -0.012, -h - 0.004), (xx + 0.035, -0.012, -h - 0.004), 0.008, segs=8, col=False)
    for xx in (-h * 0.55, h * 0.55):
        R.box(m["guss"], xx - 0.045, xx - 0.032, yt - 0.03, yt, hz - 0.012, hz + 0.008, ch=0.002, col=False); R.box(m["guss"], xx + 0.032, xx + 0.045, yt - 0.03, yt, hz - 0.012, hz + 0.008, ch=0.002, col=False)
    D.xform(mk, None, (0.0, 0.0, -hz))                           # lokal: Achse im Ursprung, Deckel in z 0..2h
    info = None
    if zust == "beschaedigt":                                    # verzogen: eine Ecke steht 1-2 cm hoch (klappert), oeffnet noch
        a_ = math.radians(rng.uniform(1.0, 1.8)); Rz = np.array([[math.cos(a_), -math.sin(a_), 0], [math.sin(a_), math.cos(a_), 0], [0, 0, 1]])
        D.xform(mk, Rz, (0.0, 0.004, 0.0)); info = "Deckel verzogen, klappert"
    if zust == "zerstoert":                                      # ein Scharnier abgerissen: Deckel steht aufgehebelt schraeg nach OBEN, verdreht, Schacht offen
        a_ = -math.radians(rng.uniform(24, 36)); roll = math.radians(rng.uniform(3, 6)) * (1 if rng.random() < 0.5 else -1)
        if v in NICHT_AUFHEBELN: a_, roll = 0.0, 0.0           # Haken p85: Deckel bricht selbst (in deckel()), bleibt im Falz
        Rx = np.array([[1, 0, 0], [0, math.cos(a_), -math.sin(a_)], [0, math.sin(a_), math.cos(a_)]])
        Rz = np.array([[math.cos(roll), -math.sin(roll), 0], [math.sin(roll), math.cos(roll), 0], [0, 0, 1]])
        D.xform(mk, Rz @ Rx, (0.0, yt, hz))
        P_ = np.array([p for d in D.prims.values() for p in d["P"]])
        D.xform(mk, None, (min(0.0, 0.49 - P_[:, 0].max()) + max(0.0, -0.49 - P_[:, 0].min()), (0.0 if v in NICHT_AUFHEBELN else max(0.0, yt - 0.06 - P_[:, 1].min())), min(0.0, 0.49 - P_[:, 2].max()) + max(0.0, -0.49 - P_[:, 2].min())))
        for k, d in D.prims.items():
            if k in R.prims:
                o = len(R.prims[k]["P"])
                for key in ("P", "N", "T", "C", "S"): R.prims[k].setdefault(key, []).extend(d.get(key, []))
                R.prims[k]["I"].extend([i + o for i in d["I"]])
            else: R.prims[k] = d
        R.cols.extend(D.cols)
        info = "Scharnier abgerissen, Deckel aufgehebelt und verkantet (nach oben), Schacht offen"
    extras = dict(lage=lage, zustand=zust, variante=v, block_masse=[1, 1, 1], ausrichtung="waagerecht", deckel_m=L, schacht_tief_m=round(yt - yb, 2) if lage != "hinten" else 0.0,
                  quellen=["Poly Haven CC0: rusty_metal_02, rust_coarse_01, concrete"])
    if info: extras["zustand_info"] = info
    if zust == "zerstoert":
        return write_glb(os.path.join(out, nm + ".glb"), nm, R, extras=dict(extras, funktion="statisch", clips=[]))
    T = 0.9; ks = [0.0, 0.3, 0.7, 1.0]
    ang = [-math.radians(100) * (1 - math.cos(math.pi * k)) / 2 for k in ks]          # nach oben (+z-Kante steigt)
    q = [(math.sin(a_ / 2), 0.0, 0.0, math.cos(a_ / 2)) for a_ in ang]
    anims = [dict(name="open", node="blatt", path="rotation", times=[k * T for k in ks], values=q),
             dict(name="close", node="blatt", path="rotation", times=[k * T for k in ks], values=q[::-1])]
    return write_glb(os.path.join(out, nm + ".glb"), nm, R, parts={"blatt": D}, part_t={"blatt": [0.0, yt, hz]}, anims=anims,
                     extras=dict(extras, funktion="animiert", clips=["open", "close"], ruhelage="zu", dauer_s=T, oeffnet="nach_oben"))


if __name__ == "__main__":
    vs = _arg(2, list(VARIANTEN)); ls = _arg(3, list(LAGEN)); zs = _arg(4, ZUSTAENDE); log = []
    for v in vs:
        for l in ls:
            for z in zs:
                r = baue(v, l, z, OUT); log.append(r)
                print(r["name"], r["dreiecke"], "Dreiecke", round(r["bytes"] / 1e6, 2), "MB", flush=True)
    os.makedirs(OUT, exist_ok=True); json.dump(log, open(os.path.join(OUT, "p38_log.json"), "w"), indent=1)
