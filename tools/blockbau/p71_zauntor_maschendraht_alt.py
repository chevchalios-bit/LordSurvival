"""P71 Remaster alte Maschendraht-Zauntore (alte IDs ls_block_zauntor_maschendraht_{1x1,2x1}_mitte), Block-Bauer 2, 18.12.;
Lord 16.12. 17:36 "alte Bloecke behalten, nur AAA auf 10"; Skill ls-block-remaster; Master v19 Kap. 04c/04d.
Vorlage alt_referenz/ls_block_zauntor_maschendraht_{1x1,2x1}_mitte.jpg (alt 1,06/2,06 x 1,00 x 0,12, ls_r3_verzinkt/ls_r3_stahl):
verzinkter Rohrrahmen mit gebogenen oberen Ecken, waagerechtes Mittelrohr, helles Maschendrahtgeflecht im Rahmen,
zwei runde verzinkte Pfosten mit Kappe auf kleiner Fussplatte, Bandschellen am Anschlagpfosten, Gabelfalle oben an der
Schlossseite; 2x1 zwei Fluegel, Falle in der Mitte, Bodenriegel am Standfluegel.
Materialien/Geflecht wie p68 Industriezaun (verzinkt matt, Rost nur an Schellen/Fuss, Geflecht mit Delle/Loch je Zustand).
Zustaende heil (benutzt), verwittert (Weissrost, Laeufer an Schellen, Geflecht leicht ausgebeult), beschaedigt (Geflecht
eingedrueckt + Loch unten, geht noch), zerstoert (oberes Band gebrochen, Fluegel haengt am unteren Band, Schlossseite am
Boden, Geflecht zerrissen, statisch in der Zelle).
IDs: <id> (Grundform = mitte heil) und <id>_<mitte|vorn|hinten>[_zustand]; animiert: blatt (+ blatt2), Clips open/close.
Aufruf: python p71_zauntor_maschendraht_alt.py <ausgabe> [formen] [lagen] [zustaende]"""
import zlib, os, sys, math
import numpy as np
os.environ["LS_COLNAME"] = "-col"
from glbbau import Mesh, write_glb
import phmat as PH
import p68_zaun_industrie_alt as P68
from p46_stahltuer_alt import merge

OUT = sys.argv[1] if len(sys.argv) > 1 else "/tmp/p71"
def _arg(i, alle): return sys.argv[i].split(",") if len(sys.argv) > i and sys.argv[i] else alle

FORMEN = {"1x1": ("ls_block_zauntor_maschendraht_1x1", 1), "2x1": ("ls_block_zauntor_maschendraht_2x1", 2)}
LAGEN = {"mitte": 0.0, "vorn": 0.44, "hinten": -0.44}
ZUSTAENDE = ["heil", "verwittert", "beschaedigt", "zerstoert"]
ST = {"heil": 0, "verwittert": 1, "beschaedigt": 1, "zerstoert": 2}
RP = 0.03                 # Pfostenrohr 60 mm
RR = 0.0165               # Rahmenrohr 33 mm
FP = 0.05                 # Fussplatte halbe Kante
Y0, Y1, YM = 0.06, 0.95, 0.50
RO, RU = 0.09, 0.04       # Biegeradius oben / unten


def rahmen_pfad(xa, xb):
    """Mittellinie des Rahmens (geschlossen): unten gerade, oben gebogen; xa < xb."""
    pts = []
    def bogen(cx, cy, r, a0, a1, n):
        for k in range(n + 1):
            a = a0 + (a1 - a0) * k / n; pts.append((cx + r * math.cos(a), cy + r * math.sin(a)))
    bogen(xa + RU, Y0 + RU, RU, math.pi, 1.5 * math.pi, 3)
    bogen(xb - RU, Y0 + RU, RU, 1.5 * math.pi, 2 * math.pi, 3)
    bogen(xb - RO, Y1 - RO, RO, 0.0, 0.5 * math.pi, 6)
    bogen(xa + RO, Y1 - RO, RO, 0.5 * math.pi, math.pi, 6)
    pts.append(pts[0])
    return pts


def fluegel(B, m, L, sg, zust, rng, mitte=False, steh=False):
    """Fluegel lokal: Bandachse x = 0 (z = 0), Rahmen von sg*0,035 bis sg*L, Geflecht in der Rahmenebene."""
    st = m["st"]; a, b = 0.035, L
    xa, xb = (a, b) if sg > 0 else (-b, -a)
    P_ = rahmen_pfad(xa, xb)
    for p, q in zip(P_, P_[1:]):
        B.tube(m["zink"], (p[0], p[1], 0.0), (q[0], q[1], 0.0), RR, segs=10, caps=False, col=False)
    for p in P_[1:-1:3]:                                                   # Stossstellen fuellen (kleine Kugelkappen)
        B.tube(m["zink"], (p[0], p[1], -0.0005), (p[0], p[1], 0.0005), RR + 0.0003, segs=10, caps=True, col=False)
    B.tube(m["zink"], (xa + RR * 0.6, YM, 0.0), (xb - RR * 0.6, YM, 0.0), RR * 0.85, segs=10, caps=False, col=False)       # Mittelrohr
    for xx in (xa, xb):                                                    # Schweisspunkte Mittelrohr (dunkler)
        B.tube(m["stahl"], (xx + (RR if xx == xa else -RR), YM - 0.012, 0.0), (xx + (RR if xx == xa else -RR), YM + 0.012, 0.0), RR * 0.95, segs=8, caps=False, col=False)
    gz = zust if zust in ("beschaedigt", "zerstoert") else ("verwittert" if st else "heil")
    P68.geflecht(B, m, xa + RR * 0.5, xb - RR * 0.5, Y0 + RR * 0.5, Y1 - RR * 0.5, 0.0, gz, rng)
    if zust == "zerstoert":                                               # abgerissene Fetzen oben am Rahmen + Drahtenden (kein "Vorhang")
        w_ = xb - xa; ytop = Y1 - RR * 0.5
        for (f0, f1) in ((0.05, rng.uniform(0.22, 0.32)), (rng.uniform(0.55, 0.62), rng.uniform(0.75, 0.85))):
            x0_, x1_ = xa + w_ * f0, xa + w_ * f1; hh = rng.uniform(0.07, 0.12)
            P68.geflecht(B, m, x0_, x1_, ytop - hh, ytop - 0.004, 0.003, "verwittert", rng)
            for xx in np.linspace(x0_ + 0.01, x1_ - 0.01, int((x1_ - x0_) / 0.03)):
                e0 = np.array([xx, ytop - hh + 0.002, 0.003]); e1 = e0 + np.array([rng.normal(0, 0.01), -rng.uniform(0.015, 0.05), rng.normal(0, 0.012)])
                B.tube(m["stachel"], e0, e1, 0.0012, segs=4, caps=False, col=False)
        for xx in np.linspace(xa + 0.06, xb - 0.06, 7):                     # Drahtreste an den Bindestellen oben
            if rng.random() < 0.7:
                e0 = np.array([xx, ytop - 0.005, 0.0]); e1 = e0 + np.array([rng.normal(0, 0.012), -rng.uniform(0.03, 0.09), rng.normal(0, 0.015)])
                B.tube(m["stachel"], e0, e1, 0.0012, segs=4, caps=False, col=False)
    for xx in np.linspace(xa + 0.08, xb - 0.08, max(3, int((xb - xa) / 0.16))):      # Bindedraht oben/unten/Mitte
        for yy in (Y0, YM, Y1):
            B.tube(m["rost"] if st else m["stahl"], (xx, yy - RR - 0.003, 0.0), (xx, yy + RR + 0.003, 0.0), 0.0012 + RR * 0.0, segs=4, caps=False, col=False)
    for yy in np.linspace(Y0 + 0.12, Y1 - 0.12, 5):
        for xx in (xa, xb):
            B.tube(m["rost"] if st else m["stahl"], (xx - RR - 0.003, yy, 0.0), (xx + RR + 0.003, yy, 0.0), 0.0012, segs=4, caps=False, col=False)
    # Bandoesen an der Achse (oben/unten), Achse x = 0
    for yb in (0.2, 0.8):
        B.tube(m["stahl"], (0.0, yb - 0.03, 0.0), (0.0, yb + 0.03, 0.0), 0.013, segs=10, caps=True, col=False)
        B.box(m["stahl"], min(0.0, sg * a), max(0.0, sg * a), yb - 0.012, yb + 0.012, -0.004, 0.004, ch=0.001, col=False)
        if st: P68.laeufer(B, m, 0.0, yb - 0.03, 0.0, 0.013, rng, n=st)
    xs_ = sg * b
    if not steh:                                                           # Gabelfalle oben an der Schlossseite (Rahmenrohr)
        yl = Y1 - RO - 0.05
        B.box(m["stahl"], xs_ - 0.022, xs_ + 0.022, yl - 0.035, yl + 0.035, -0.024, 0.024, ch=0.003, col=False)
        B.tube(m["stahl"], (xs_ + sg * 0.022, yl + 0.02, 0.0), (xs_ + sg * 0.045, yl + 0.02, 0.0), 0.006, segs=8, col=False)
        B.tube(m["stahl"], (xs_ + sg * 0.022, yl - 0.02, 0.0), (xs_ + sg * 0.045, yl - 0.02, 0.0), 0.006, segs=8, col=False)
        B.tube(m["stahl"], (xs_, yl + 0.035, 0.012), (xs_, yl + 0.09, 0.012), 0.005, segs=6, col=False)      # Fallenbuegel
        if st: P68.laeufer(B, m, xs_, yl - 0.036, 0.0, 0.02, rng, n=st)
    else:                                                                  # Bodenriegel am Standfluegel
        xr = xs_ - sg * 0.06
        for yy in (0.12, 0.35): B.box(m["stahl"], xr - 0.015, xr + 0.015, yy - 0.012, yy + 0.012, -0.03, -0.012, ch=0.001, col=False)
        B.tube(m["zink"], (xr, 0.015, -0.022), (xr, 0.42, -0.022), 0.008, segs=8, col=False)
        B.tube(m["zink"], (xr, 0.42, -0.022), (xr - sg * 0.04, 0.42, -0.022), 0.006, segs=6, col=False)
    B.cols.append(("box", (min(xa, xb) - RR, max(xa, xb) + RR, Y0 - RR, Y1 + RR, -0.025, 0.025)))


def pfosten(M, m, x, zf, rng, band, falle, xr):
    """Runder Pfosten mit Kappe, quadratische Fussplatte mit 4 Duebeln, Bandschellen (band = Richtung zum Fluegel) bzw. Fallenblech."""
    st = m["st"]; hp = 0.985
    M.tube(m["zink"], (x, 0.008, zf), (x, hp, zf), RP, segs=16, caps=False, col=False)
    M.tube(m["zink"], (x, hp, zf), (x, hp + 0.012, zf), RP + 0.003, r1=RP * 0.6, segs=16, caps=True, col=False)
    M.box(m["zink"], x - FP, x + FP, 0.0, 0.008, zf - FP, zf + FP, ch=0.002, col=False)
    for (dx, dz) in ((1, 1), (1, -1), (-1, 1), (-1, -1)):
        M.tube(m["stahl"], (x + dx * FP * 0.72, 0.008, zf + dz * FP * 0.72), (x + dx * FP * 0.72, 0.016, zf + dz * FP * 0.72), 0.006, segs=6, caps=True, col=False)
    if st:
        M.tube(m["rost"], (x, 0.008, zf), (x, 0.008 + rng.uniform(0.015, 0.03) * st, zf), RP + 0.0008, segs=16, caps=False, col=False)
        M.box(m["rost"], x - FP * 0.95, x + FP * 0.95, 0.0081, 0.0085, zf - FP * 0.95, zf + FP * 0.95, ch=0.0, col=False)
    if band:
        for yb in (0.2, 0.8):
            M.tube(m["stahl"], (x, yb - 0.065, zf), (x, yb - 0.035, zf), RP + 0.004, segs=14, caps=False, col=False)      # Schelle
            xb_ = x + band * (RP + 0.004)
            M.box(m["stahl"], min(xb_, xb_ + band * 0.045), max(xb_, xb_ + band * 0.045), yb - 0.062, yb - 0.038, zf - 0.006, zf + 0.006, ch=0.001, col=False)
            M.tube(m["stahl"], (x + band * (RP + 0.045), yb - 0.06, zf), (x + band * (RP + 0.045), yb - 0.03, zf), 0.0055, segs=8, caps=False, col=False)   # Bandstift
            M.tube(m["stahl"], (x, yb - 0.05, zf - RP - 0.004), (x, yb - 0.05, zf - RP - 0.016), 0.005, segs=6, col=False)        # Klemmschraube
            if st: P68.laeufer(M, m, x, yb - 0.066, zf, RP, rng, n=1 + st)
    if falle:
        yl = Y1 - RO - 0.05
        M.tube(m["stahl"], (x, yl - 0.03, zf), (x, yl + 0.03, zf), RP + 0.004, segs=14, caps=False, col=False)
        xf = x + falle * (RP + 0.004)
        M.box(m["stahl"], min(xf, xf + falle * 0.035), max(xf, xf + falle * 0.035), yl - 0.008, yl + 0.008, zf - 0.008, zf + 0.008, ch=0.001, col=False)
        if st: P68.laeufer(M, m, x, yl - 0.031, zf, RP, rng, n=st)
    for _ in range(2 + st):
        cx = float(np.clip(x + rng.choice([-1, 1]) * rng.uniform(FP, FP + 0.04), -xr, xr)); cz = float(np.clip(zf + rng.uniform(-0.06, 0.06), -0.44, 0.44))
        for _k in range(int(rng.integers(4, 8))):
            aa = rng.uniform(0, 2 * math.pi); hh = rng.uniform(0.06, 0.16); w = 0.006
            M.tri(m["gras"], (cx + math.cos(aa) * w, 0, cz + math.sin(aa) * w), (cx - math.cos(aa) * w, 0, cz - math.sin(aa) * w),
                  (cx + math.cos(aa + 1.6) * hh * 0.35, hh, cz + math.sin(aa + 1.6) * hh * 0.35), hint=np.array([math.cos(aa + 1.6), 0, math.sin(aa + 1.6)]))


def bounds(M):
    P_ = np.array([q for d in M.prims.values() for q in d["P"]]); return P_.min(0), P_.max(0)


def baue(form, lage, zust, out, grund=False):
    idb, w = FORMEN[form]; zf = LAGEN[lage]
    nm = idb if grund else "%s_%s%s" % (idb, lage, "" if zust == "heil" else "_" + zust)
    rng = np.random.default_rng(zlib.crc32(repr(("p71", form, lage, zust)).encode()))
    m = P68.mats(zust); M = Mesh()
    xp = w / 2 - FP - 0.006                                                # Fussplatte in der Zelle
    xh = xp - RP - 0.05                                                    # Bandachse (Bandstift)
    if w == 1: fl = [("blatt", -xh, 1, 2 * xh - 0.02, False)]
    else: fl = [("blatt", -xh, 1, xh - 0.012, False), ("blatt2", xh, -1, xh - 0.012, True)]
    pfosten(M, m, -xp, zf, rng, band=1, falle=0, xr=w / 2 - 0.06)
    pfosten(M, m, xp, zf, rng, band=-1 if w == 2 else 0, falle=0 if w == 2 else -1, xr=w / 2 - 0.06)
    for sg in (-1, 1): M.cols.append(("box", (sg * xp - RP, sg * xp + RP, 0.0, 1.0, zf - RP, zf + RP)))
    auf = 1 if lage != "vorn" else -1
    extras = dict(block_masse=[w, 1, 1], lage=lage, zustand=zust, form=form, remaster_von_alt=True, alt_masse_m=[1.06, 1.0, 0.12] if w == 1 else [2.06, 1.0, 0.12],
                  braucht_strom=False, strom_fallback="keiner", verbrauch_w=0, aufschlag="aussen" if auf > 0 else "innen",
                  oeffnung_licht=[round(2 * xh - 0.06, 3), round(Y1 - Y0, 3)],
                  textur_quelle="fab-angeglichen:stahl_verzinkt_rostadern (Original ls_r3_verzinkt/ls_r3_stahl nur Messwert), cc0:modular_chainlink_fence (Geflecht wie p68)",
                  quellen=["CC0 stahl_verzinkt_rostadern, Poly Haven CC0 modular_chainlink_fence, concrete; Rost/Laeufer prozedural"])
    parts = {}; pt = {}
    for (n_, x0, sg, L, steh) in fl:
        B = Mesh(); fluegel(B, m, L, sg, zust, rng, mitte=(w == 2), steh=steh); parts[n_] = B; pt[n_] = [x0, 0.0, zf]
    if zust == "zerstoert":
        for (n_, x0, sg, L, steh) in fl:
            B = parts[n_]
            sack = math.radians(rng.uniform(9, 12) if w == 1 else rng.uniform(4, 6))       # oberes Band gebrochen: haengt am unteren Band
            Rz = np.array([[math.cos(-sg * sack), -math.sin(-sg * sack), 0], [math.sin(-sg * sack), math.cos(-sg * sack), 0], [0, 0, 1.0]])
            o = -sg * auf * math.radians(rng.uniform(15, 24) if w == 1 else rng.uniform(6, 14)); Ry = np.array([[math.cos(o), 0, math.sin(o)], [0, 1, 0], [-math.sin(o), 0, math.cos(o)]])
            mk = ({}, 0); B.xform(mk, None, (0, -0.2, 0)); B.xform(mk, Ry @ Rz, (0, 0.2, 0))
            lo, hi = bounds(B); B.xform(mk, None, (0, 0.003 - lo[1], 0))
            B.xform(mk, None, tuple(pt[n_])); merge(M, B)
        M.cols.append(("box", (-xh, xh, 0.0, 0.95, zf - 0.25, zf + 0.25)))
        M.einpassen((-w / 2, -0.02, -0.5), (w / 2, 1.0, 0.5), rand=0.0)
        os.environ["LS_COLNAME"] = "-colonly"
        return write_glb(os.path.join(out, nm + ".glb"), nm, M, extras=dict(extras, funktion="statisch", clips=[],
                         zustand_info="oberes Band gebrochen, Fluegel haengt am unteren Band, Schlossseite am Boden, Geflecht zerrissen"))
    os.environ["LS_COLNAME"] = "-col"
    T = 1.2 if w == 1 else 1.4; ks = [0.0, 0.25, 0.5, 0.75, 1.0]
    def kan(n_, sg, rev):
        ang = [-sg * auf * math.radians(95) * (1 - math.cos(math.pi * k)) / 2 for k in ks]
        q = [(0.0, math.sin(a / 2), 0.0, math.cos(a / 2)) for a in ang]
        return dict(node=n_, path="rotation", values=q[::-1] if rev else q)
    anims = [dict(name="open", times=[k * T for k in ks], kanaele=[kan(f[0], f[2], False) for f in fl]),
             dict(name="close", times=[k * T for k in ks], kanaele=[kan(f[0], f[2], True) for f in fl])]
    return write_glb(os.path.join(out, nm + ".glb"), nm, M, parts=parts, part_t=pt, anims=anims,
                     extras=dict(extras, funktion="animiert", clips=["open", "close"], ruhelage="zu", dauer_s=T, oeffnet="drehen"))


if __name__ == "__main__":
    os.makedirs(OUT, exist_ok=True)
    for f in _arg(2, list(FORMEN)):
        for l in _arg(3, list(LAGEN)):
            for z in _arg(4, ZUSTAENDE):
                r = baue(f, l, z, OUT); print(r["name"], r["dreiecke"], round(r["bytes"] / 1e6, 2), "MB", flush=True)
        if not (len(sys.argv) > 3 and sys.argv[3]):
            print(baue(f, "mitte", "heil", OUT, grund=True)["name"])
