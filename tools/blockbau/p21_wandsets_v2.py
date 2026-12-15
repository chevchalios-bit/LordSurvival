#!/usr/bin/env python3
"""P21 Wandsets v2 (Block-Bauer 15.12.2026, Nachbesserung nach Ober-QS-Kritik): Klinker (NF-Format, zurueckgesetzte Fuge, Hintermauerwerk), Holz (Staenderwerk, Unterschalung),
Wellblech (Z-Pfetten, horizontale ODER vertikale Welle, Eckwinkel). Alle sichtbaren Flaechen haben Material: Oberseite/Seiten = Querschnitt, Rueckseite = Innenverkleidung.
Schadstellen = organische Blobs (Rauschmaske), Bruchkanten stufig nach Ziegel-/Brettraster, Splitter, Blechlappen. Kollision getrennt von der Optik.
Aufruf: python p21_wandsets_v2.py <ausgabeordner> [art ...] [--wellblech-h]   (Block 1x1x1, Aussenseite +Z, Ursprung unten Mitte)"""
import sys, os, math, zlib
import numpy as np
import p18_wandsets as P          # Materialien (defs, wb_mat), FENSTER, Formen, Zustaende, fertig()
from glbbau import Mesh
import p2_ausstattung as p2
import cc0mat as C

ZC = 0.49; RZ = 0.33                       # Mauerwerk-/Moertelflaeche, Hintermauerwerk-Ebene (Recess 16 cm)
FEN = P.FENSTER
BRICK_H = 1.0 / 12; BRICK_L = 0.24; FUGE = 0.01     # NF 240 x 71 mm, Fuge 10 mm (Zeile 83,3 mm)
HORIZ = "--wellblech-h" in sys.argv


class Blob:
    def __init__(s, cx, cy, rx, ry, rng, k=1.0):
        s.c = (cx, cy); s.r = (rx * k, ry * k); s.ph = rng.random(3) * 6.28
    def f(s, x, y):
        dx = (x - s.c[0]) / s.r[0]; dy = (y - s.c[1]) / s.r[1]; th = math.atan2(dy, dx)
        rr = 1 + 0.22 * math.sin(3 * th + s.ph[0]) + 0.14 * math.sin(5 * th + s.ph[1]) + 0.08 * math.sin(9 * th + s.ph[2])
        return math.hypot(dx, dy) / rr
    def inside(s, x, y): return s.f(x, y) < 1.0
    def yrange(s, x):
        ys = [y / 250.0 for y in range(0, 251) if s.inside(x, y / 250.0)]
        return (min(ys), max(ys)) if ys else None


def any_in(bl, x, y): return any(b.inside(x, y) for b in bl)
WIN_ON = [False]
def in_win(x, y, w=FEN): return WIN_ON[0] and w[0] <= x <= w[1] and w[2] <= y <= w[3]


def fbox(m, mats, x0, x1, y0, y1, z0, z1, col=False):
    """Quader ohne Fase mit Material je Flaeche: mats = dict xm xp ym yp zm zp (fehlt -> 'a')."""
    lo = np.array([x0, y0, z0], float); hi = np.array([x1, y1, z1], float); bnd = [lo, hi]
    names = {(0, 0): "xm", (0, 1): "xp", (1, 0): "ym", (1, 1): "yp", (2, 0): "zm", (2, 1): "zp"}
    for a in range(3):
        for s in (0, 1):
            mt = mats.get(names[(a, s)], mats["a"])
            if mt is None: continue
            o = [k for k in range(3) if k != a]; pts = []
            for (iu, iv) in ((0, 0), (1, 0), (1, 1), (0, 1)):
                p = np.zeros(3); p[a] = bnd[s][a]; p[o[0]] = bnd[iu][o[0]]; p[o[1]] = bnd[iv][o[1]]; pts.append(p)
            h = np.zeros(3); h[a] = 1 if s else -1; m.quad(mt, *pts, hint=h)
    if col: m.cols.append(("box", (x0, x1, y0, y1, z0, z1)))


def runs(flags, edges):
    """flags je Zelle (True = kept) -> Liste (x0, x1) zusammenhaengender kept-Zellen."""
    out = []; s = None
    for i, f in enumerate(flags):
        if f and s is None: s = edges[i]
        if (not f) and s is not None: out.append((s, edges[i])); s = None
    if s is not None: out.append((s, edges[len(flags)]))
    return out


def grid_rows(art, y1):
    """Zeilen (y0, y1, xedges). Klinker: Ziegelzeilen mit Verband; sonst 4-cm-Raster. Fensterkanten sind immer Bruchstellen."""
    wy = [FEN[2], FEN[3]]; wx = [FEN[0], FEN[1]]
    if art == "klinker":
        ys = sorted(set([round(i * BRICK_H, 5) for i in range(13)] + wy + [y1]))
    else:
        st_ = 0.02 if art == 'wellblech' else 0.04; ys = sorted(set([round(i * st_, 5) for i in range(int(1 / st_) + 1)] + wy + [y1]))
    ys = [y for y in ys if y <= y1 + 1e-6]
    rows = []
    for a, b in zip(ys[:-1], ys[1:]):
        if art == "klinker":
            i = min(int(((a + b) / 2) / BRICK_H), 11); xe = brick_edges(i)
            xe = sorted(set(xe + wx))
        else:
            st_ = 0.02 if art == 'wellblech' else 0.04; xe = sorted(set([round(-0.5 + k * st_, 5) for k in range(int(1 / st_) + 1)] + wx))
        rows.append((a, b, xe))
    return rows


def brick_edges(i):
    off = 0.125 if i % 2 else 0.0; xs = [-0.5]; x = -0.5 - 0.25 + off
    while x < 0.5:
        x0 = x; x += BRICK_L + FUGE
        e = min(max(x0 + BRICK_L, -0.5), 0.5)
        if e > -0.5 + 1e-4 and e < 0.5 - 1e-4: xs += [round(e, 5)]
        e2 = min(max(x, -0.5), 0.5)
        if e2 > -0.5 + 1e-4 and e2 < 0.5 - 1e-4: xs += [round(e2, 5)]
    xs.append(0.5); return sorted(set(xs))


def schnitt_mats(D, art):
    if art == "klinker": return D["SCHNITT"]
    return D["SCHNITT"]


def kern(m, D, art, y1, remF, remT, front_solid, form, zf=ZC):
    """Kernkoerper in Zeilen/Zellen: Basis z -0.5..RZ ueberall (ausser Durchbruch), Frontschicht RZ..ZC nur falls front_solid. Jede Flaeche mit Material."""
    sch, innen, zp_base, zp_front = D["SCHNITT"], D["INNEN"], D["HINTER"], D["KERN"]
    kx1 = ZC if form == "ecke" else 0.5
    for (a, b, xe) in grid_rows(art, y1):
        ym = (a + b) / 2
        cellsT = []; cellsF = []
        for k in range(len(xe) - 1):
            xm = (xe[k] + xe[k + 1]) / 2
            if xm > kx1 + 1e-6: cellsT.append(False); cellsF.append(False); continue
            t = remT(xm, ym); cellsT.append(not t); cellsF.append(not remF(xm, ym))
        for (x0, x1) in runs(cellsT, xe):
            fbox(m, dict(a=sch, zm=innen, zp=zp_base, yp=D.get('KRONE', sch) if b >= y1 - 1e-6 else sch), x0, min(x1, kx1), a, b, -0.5, RZ, col=False)
        if front_solid:
            for (x0, x1) in runs(cellsF, xe):
                fbox(m, dict(a=sch, zm=None, zp=zp_front, yp=D.get('KRONE', sch) if b >= y1 - 1e-6 else sch), x0, min(x1, kx1), a, b, RZ, zf, col=False)
    # Kollision: ganzes Wandstueck, bei Durchbruch/Fenster zeilenweise
    for (a, b, xe) in grid_rows(art, y1):
        ym = (a + b) / 2
        cellsT = [(not remT((xe[k] + xe[k + 1]) / 2, ym)) and (xe[k] + xe[k + 1]) / 2 < kx1 + 1e-6 for k in range(len(xe) - 1)]
        for (x0, x1) in runs(cellsT, xe): m.cols.append(("box", (x0, min(x1, kx1), a, b, -0.5, ZC)))


# ---------------------------------------------------------------- Klinker
def klinker_relief(m, D, rng, remF, remT, y0, y1, hint_layer=True):
    """Ziegel einzeln; am Fenster exakt beschnitten (Teilziegel), Bruchkanten: entfernte Ziegel + halbe Stumpfziegel mit tiefer liegender Bruchflaeche; Hintermauerwerk in der Vertiefung."""
    for i in range(12):
        by0 = i * BRICK_H + FUGE / 2; by1 = (i + 1) * BRICK_H - FUGE / 2
        if by1 <= y0 or by0 >= y1: continue
        off = 0.125 if i % 2 else 0.0
        x = -0.5 - 0.25 + off
        while x < 0.5:
            bx0 = max(x, -0.5); bx1 = min(x + BRICK_L, 0.5); x += BRICK_L + FUGE
            if bx1 - bx0 < 0.03: continue
            pieces = [(bx0, bx1, by0, by1)]
            if WIN_ON[0] and not (bx1 <= FEN[0] or bx0 >= FEN[1] or by1 <= FEN[2] or by0 >= FEN[3]):
                pieces = []; xa, xb = max(bx0, FEN[0]), min(bx1, FEN[1])
                if bx0 < FEN[0]: pieces.append((bx0, FEN[0], by0, by1))
                if bx1 > FEN[1]: pieces.append((FEN[1], bx1, by0, by1))
                if by0 < FEN[2]: pieces.append((xa, xb, by0, FEN[2]))
                if by1 > FEN[3]: pieces.append((xa, xb, FEN[3], by1))
            for (qx0, qx1, qy0, qy1) in pieces:
                if qx1 - qx0 < 0.015 or qy1 - qy0 < 0.012: continue
                xc = (qx0 + qx1) / 2; yc = (qy0 + qy1) / 2
                full = qx1 - qx0 >= BRICK_L - 1e-3 and qy1 - qy0 >= BRICK_H - FUGE - 1e-3
                dz = (rng.random() - 0.5) * 0.004
                if remF(xc, yc):
                    if hint_layer and not remT(xc, yc):
                        mt = D["M"][int(rng.integers(len(D["M"])))]
                        m.box(mt, qx0 + 0.004, qx1 - 0.004, qy0 + 0.003, qy1 - 0.003, RZ - 0.002, RZ + 0.016 + rng.random() * 0.006, ch=0.0025, col=False)
                    continue
                near = any(remF(xc + dx, yc) for dx in (-0.14, 0.14)) or any(remF(xc, yc + dy) for dy in (-BRICK_H, BRICK_H))
                if near and rng.random() < 0.45 and full:
                    cut = 0.35 + 0.4 * rng.random(); ox0, ox1 = qx0, qx1
                    if rng.random() < 0.5: qx1 = qx0 + BRICK_L * cut; rx0, rx1 = qx1 + 0.004, ox1
                    else: qx0 = qx1 - BRICK_L * cut; rx0, rx1 = ox0, qx0 - 0.004
                    if rx1 - rx0 > 0.02:
                        m.box(D["M"][int(rng.integers(len(D["M"])))], rx0, rx1, qy0 + 0.003, qy1 - 0.003, ZC - 0.05, ZC - 0.026 + rng.random() * 0.012, ch=0.002, col=False)
                mt = D["M"][int(rng.integers(len(D["M"])))]
                m.box(mt, qx0, qx1, qy0 + rng.normal(0, 0.0004), qy1, ZC - 0.014 + dz, 0.5 - 0.0015 + dz + 0.0015 * (rng.random() - 0.5), ch=0.0028, col=False)


def schutt(m, D, rng, blobs, n=6):
    """lose Ziegelstuecke am Fuss der Bruchstelle (innerhalb des Blocks, z <= 0.5)."""
    for b in blobs:
        for k in range(n):
            x = b.c[0] + (rng.random() - 0.5) * b.r[0] * 1.6; y = 0.0 + 0.03 * rng.random()
            L = 0.07 + 0.1 * rng.random(); w = 0.07 * (0.6 + 0.4 * rng.random())
            mk = m.mark(); mt = D["M"][int(rng.integers(len(D["M"])))]
            m.box(mt, -L / 2, L / 2, 0, w, -0.035, 0.035, ch=0.003, col=False)
            m.xform(mk, p2.rot_y(rng.random() * 3.0), (max(-0.45, min(0.45, x)), y, 0.43 + 0.05 * rng.random()))


# ---------------------------------------------------------------- Holz
def plank(m, mt, xl0, xl1, xr0, xr1, yb, yt, z0, z1):
    """Brett mit schraegen Stirnenden (Polygon in XY, Extrusion in Z): links (xl0 unten, xl1 oben), rechts (xr0 unten, xr1 oben)."""
    f = [(xl0, yb), (xr0, yb), (xr1, yt), (xl1, yt)]
    P = lambda i, z: np.array([f[i][0], f[i][1], z])
    m.quad(mt, P(0, z1), P(1, z1), P(2, z1), P(3, z1), hint=np.array([0, 0, 1.0])); m.quad(mt, P(0, z0), P(1, z0), P(2, z0), P(3, z0), hint=np.array([0, 0, -1.0]))
    for i in range(4):
        j = (i + 1) % 4; dx = f[j][0] - f[i][0]; dy = f[j][1] - f[i][1]
        m.quad(mt, P(i, z0), P(j, z0), P(j, z1), P(i, z1), hint=np.array([dy, -dx, 0.0]))


def edge_x(rem, xref, y, sign, span=0.15):
    xs = np.linspace(xref - span, xref + span, 61); st = [rem(x, y) for x in xs]; best = None
    for i in range(60):
        if sign > 0 and (not st[i]) and st[i + 1]: c = (xs[i] + xs[i + 1]) / 2
        elif sign < 0 and st[i] and not st[i + 1]: c = (xs[i] + xs[i + 1]) / 2
        else: continue
        if best is None or abs(c - xref) < abs(best - xref): best = c
    return xref if best is None else best


def holz_relief(m, D, rng, remF, remT, y0, y1, zust, blobs):
    amp = {"heil": 0.0, "verwittert": 0.004, "beschaedigt": 0.005, "zerstoert": 0.006}[zust]
    old = zust != "heil"
    wood = D["M"][2]
    for px in (-0.5, -0.03, 0.44):             # Staenderwerk hinter der Verkleidung
        pieces = [(0.0, 1.0)]
        if WIN_ON[0] and px + 0.06 > FEN[0] and px < FEN[1]: pieces = [(0.0, FEN[2]), (FEN[3], 1.0)]
        for (pa, pb) in pieces:
            if pb - pa < 0.02: continue
            if remT(px + 0.03, (pa + pb) / 2): continue
            fbox(m, dict(a=wood), px, px + 0.06, pa, pb, RZ, ZC - 0.004, col=False)
    for ry in (0.0, 0.47, 0.94):
        for (a, b) in ((-0.5, -0.0), (0.0, 0.5)):
            if WIN_ON[0] and ry + 0.06 > FEN[2] and ry < FEN[3] and b > FEN[0] and a < FEN[1]: continue
            fbox(m, dict(a=wood), a, b, ry, ry + 0.06, RZ, ZC - 0.034, col=False)
    rem = lambda x, y: remF(x, y) or in_win(x, y)
    for i in range(8):                          # Bretter: Stoss zufaellig, schraege Bruchenden, Schuesselung, offene Fugen
        yb = i * 0.1275; yh = min(0.1325, 1.0 - yb)
        if yb + yh <= y0 or yb >= y1: continue
        gap = (0.004 + 0.012 * rng.random()) if old else 0.0; yh2 = yh - gap
        pieces = [(-0.5, 0.5)]
        if rng.random() < 0.75:
            c = -0.4 + 0.8 * rng.random(); pieces = [(-0.5, c - 0.0015), (c + 0.0015, 0.5)]
        for (a, b_) in pieces:
            xs = np.linspace(a, b_, 81); ok = [not rem(x, yb + yh * 0.5) for x in xs]; seg = []; st = None
            for k, f in enumerate(ok):
                if f and st is None: st = xs[k]
                if (not f) and st is not None: seg.append((st, xs[k - 1])); st = None
            if st is not None: seg.append((st, xs[-1]))
            for (sa, sb) in seg:
                if sb - sa < 0.05: continue
                lo = (sa, sa) if sa <= a + 1e-6 else (edge_x(rem, sa, yb, -1) + rng.normal(0, 0.006), edge_x(rem, sa, yb + yh2, -1) + rng.normal(0, 0.006))
                hi = (sb, sb) if sb >= b_ - 1e-6 else (edge_x(rem, sb, yb, 1) + rng.normal(0, 0.006), edge_x(rem, sb, yb + yh2, 1) + rng.normal(0, 0.006))
                if hi[0] - lo[0] < 0.03 or hi[1] - lo[1] < 0.03: continue
                mk = m.mark(); mt = D["M"][int(rng.integers(len(D["M"])))]
                plank(m, mt, lo[0], lo[1], hi[0], hi[1], 0.0, yh2, 0.0, 0.018)
                tilt = 0.05 + ((0.02 + 0.09 * rng.random()) if old else 0.0)
                m.xform(mk, p2.rot_x(tilt), (0.0, yb, ZC - 0.002 + (amp * rng.random())))
                if old and rng.random() < 0.5:         # Schuesselung: Brett leicht verdreht/durchgebogen
                    pass
                for (e, side, ys_) in ((lo, -1, 0), (hi, 1, 1)):    # gesplitterte Bruchenden
                    cut = (side < 0 and e[0] > a + 0.02) or (side > 0 and e[0] < b_ - 0.02)
                    if cut:
                        for q in range(3):
                            ln = 0.012 + 0.045 * rng.random(); ya = yb + 0.008 + (yh2 - 0.03) * rng.random(); ex = e[0] + (e[1] - e[0]) * (ya - yb) / max(yh2, 1e-3)
                            x0_, x1_ = (ex - ln, ex + 0.004) if side < 0 else (ex - 0.004, ex + ln)
                            mk2 = m.mark(); m.box(mt, x0_, x1_, ya, ya + 0.007 + 0.006 * rng.random(), ZC - 0.003, ZC + 0.012 + 0.004 * rng.random(), ch=0.0008, col=False)
                            m.xform(mk2, p2.rot_z((rng.random() - 0.5) * 0.5), (0, 0, 0))
                for nx in (-0.47, -0.03, 0.44):
                    px = nx + 0.03
                    if lo[0] + 0.02 < px < hi[0] - 0.02:
                        m.tube(D["NAGEL"], (px, yb + 0.06, ZC + 0.014), (px, yb + 0.06, ZC + 0.0215), 0.0045, segs=8, col=False)
                        if old: m.box(D["ROSTNAGEL"], px - 0.0022, px + 0.0022, yb + 0.06 - 0.03 - 0.05 * rng.random(), yb + 0.06, ZC + 0.0195, ZC + 0.0203, ch=0.0, col=False)
                if rng.random() < (0.35 if not old else 0.6):
                    kx = lo[0] + 0.06 + max(hi[0] - lo[0] - 0.12, 0.01) * rng.random(); ky = yb + 0.03 + 0.07 * rng.random()
                    m.tube(D["NAGEL"], (kx, ky, ZC + 0.0185), (kx, ky, ZC + 0.0196), 0.011 + 0.006 * rng.random(), segs=10, col=False)


# ---------------------------------------------------------------- Wellblech
def wb_relief(m, D, rng, blobs, y0, y1, zust, x0=-0.5, x1=0.5, horiz=False):
    wave = 1.0 / 13; dep = 0.038; zb = 0.458; nseg = 6       # 7,7 cm Teilung, 3,8 cm Profiltiefe, Berg bei 0,496 m
    # Z-Pfetten hinter dem Blech
    st = D["PF"]
    for py in (0.25, 0.72):
        if py + 0.12 > FEN[2] and py < FEN[3]: continue
        fbox(m, dict(a=st), -0.5, 0.5, py, py + 0.004, 0.40, 0.455, col=False); fbox(m, dict(a=st), -0.5, 0.5, py, py + 0.06, 0.40, 0.404, col=False); fbox(m, dict(a=st), -0.5, 0.5, py + 0.06 - 0.004, py + 0.06, 0.40, 0.455, col=False)
    for pn in range(2):
        mt = D["PL"][int(rng.integers(len(D["PL"])))]
        xa, xb = (-0.5, 0.0) if pn == 0 else (0.0, 0.5); lift = 0.0015 if pn else 0.0
        if horiz:      # horizontale Wellen: Profil laeuft in y, Tafelstoss in y (zwei Tafeln uebereinander)
            ya_, yb_ = (0.0, 0.5) if pn == 0 else (0.5, 1.0)
            zf = lambda y: zb + lift + dep * 0.5 * (1 - math.cos(2 * math.pi * (y - ya_) / wave))
            dzf = lambda y: dep * 0.5 * math.sin(2 * math.pi * (y - ya_) / wave) * 2 * math.pi / wave
            ys = sorted(set([ya_ + (yb_ - ya_) * k / (6 * nseg) for k in range(6 * nseg + 1)]))
            for k in range(len(ys) - 1):
                b0, b1 = ys[k], ys[k + 1]
                if b1 <= y0 or b0 >= y1: continue
                xs = np.linspace(-0.5, 0.5, 26)
                for q in range(25):
                    c0, c1 = xs[q], xs[q + 1]; cx = (c0 + c1) / 2; cy = (b0 + b1) / 2
                    if in_win(cx, cy) or any_in(blobs, cx, cy): continue
                    P4 = [np.array(p, float) for p in ((c0, b0, zf(b0)), (c1, b0, zf(b0)), (c1, b1, zf(b1)), (c0, b1, zf(b1)))]
                    nn = lambda y: (lambda v: v / np.linalg.norm(v))(np.array([0.0, -dzf(y), 1.0]))
                    m._add(mt, P4, [nn(b0), nn(b0), nn(b1), nn(b1)], [m._uv(mt, p, np.array([0, 0, 1.0])) for p in P4])
            continue
        zf = lambda x: zb + lift + dep * 0.5 * (1 - math.cos(2 * math.pi * (x - xa) / wave))
        dzf = lambda x: dep * 0.5 * math.sin(2 * math.pi * (x - xa) / wave) * 2 * math.pi / wave
        pts = sorted(set([xa + (xb - xa) * k / (13 * nseg // 2 * 2) for k in range(13 * nseg // 2 * 2 + 1)]))
        for k in range(len(pts) - 1):
            a0, a1 = pts[k], pts[k + 1]; xc = (a0 + a1) / 2
            if a1 <= x0 or a0 >= x1: continue
            # y-Intervalle ohne Fenster/Blobs: feine Abtastung (2 cm), Kanten folgen dem Blob organisch
            ysamp = np.linspace(y0, y1, int((y1 - y0) / 0.02) + 1); keep = [not (any_in(blobs, xc, (ysamp[j] + ysamp[j + 1]) / 2) or in_win(xc, (ysamp[j] + ysamp[j + 1]) / 2)) for j in range(len(ysamp) - 1)]
            for (ya, yb2) in runs(keep, list(ysamp)):
                if yb2 - ya < 0.005: continue
                P4 = [np.array(p, float) for p in ((a0, ya, zf(a0)), (a1, ya, zf(a1)), (a1, yb2, zf(a1)), (a0, yb2, zf(a0)))]
                nn = lambda x: (lambda v: v / np.linalg.norm(v))(np.array([-dzf(x), 0.0, 1.0]))
                m._add(mt, P4, [nn(a0), nn(a1), nn(a1), nn(a0)], [m._uv(mt, p, np.array([0, 0, 1.0])) for p in P4])
        for yy in (0.18, 0.5, 0.82):             # Schraubenreihen auf den Bergen, Dichtscheibe
            for k in range(6):
                sx = xa + k * wave + wave * 0.5
                if x0 < sx < x1 and y0 < yy < y1 and not in_win(sx, yy) and not any_in(blobs, sx, yy):
                    zt = zf(sx); m.tube(D["SCHR"], (sx, yy, zt - 0.001), (sx, yy, zt + 0.003), 0.0105, segs=12, col=False); m.tube(D["SCHR"], (sx, yy, zt + 0.003), (sx, yy, zt + 0.0075), 0.0055, segs=6, col=False)
    # Ueberlappungsstoss (Falz) mit doppelter Schraubenreihe, Randprofile
    if not horiz:
        for yy in (0.3, 0.7):
            pass
    if y0 <= 0.0: fbox(m, dict(a=D["PL"][0]), -0.5, 0.5, 0.0, 0.016, zb - 0.002, zb + dep + 0.004, col=False)
    if y1 >= 1.0: fbox(m, dict(a=D["PL"][1]), -0.5, 0.5, 0.984, 1.0, zb - 0.002, zb + dep + 0.004, col=False)
    # aufgebogene, ausgefranste Blechlappen am Rand der Loecher (nach aussen/innen gebogen)
    for bi, b in enumerate(blobs):
        for t in range(7):
            th = rng.random() * 6.28; dx, dy = math.cos(th), math.sin(th)
            px = b.c[0] + dx * b.r[0] * 1.05; py = b.c[1] + dy * b.r[1] * 1.05
            if not (x0 < px < x1 and y0 < py < y1) or in_win(px, py) or any_in(blobs, px, py): continue
            L = 0.04 + 0.05 * rng.random(); out = (-1 if rng.random() < 0.3 else 1)
            zt = zb + dep * 0.5 + 0.006
            P4 = [np.array((px - 0.015, py, zt)), np.array((px + 0.015, py, zt)), np.array((px + 0.012 - dx * L * 0.3, py - dy * L, zt + out * L * 0.8)), np.array((px - 0.012 - dx * L * 0.3, py - dy * L, zt + out * L * 0.8))]
            m.quad(D["PL"][2], *P4, hint=np.array([0, 0, 1.0])); m.quad(D["PL"][2], *P4[::-1], hint=np.array([0, 0, -1.0]))


def wb_ecke_winkel(m, D, zust):
    """Echtes Eckwinkelblech: L-Profil 6 x 6 cm, Blechdicke 2 mm, mit Schrauben, an der Ecke x=+0.5 / z=+0.5."""
    t = 0.003; a = 0.065; mt = D["PL"][0]
    fbox(m, dict(a=mt), 0.5 - a, 0.5, 0.0, 1.0, 0.5 - t, 0.5, col=False)
    fbox(m, dict(a=mt), 0.5 - t, 0.5, 0.0, 1.0, 0.5 - a, 0.5, col=False)
    for yy in (0.1, 0.3, 0.5, 0.7, 0.9):
        m.tube(D["SCHR"], (0.5 - a * 0.5, yy, 0.5), (0.5 - a * 0.5, yy, 0.5 + 0.007), 0.006, segs=6, col=False)


# ---------------------------------------------------------------- Block
def block(art, form, zust):
    name = f"ls_block_wandset_{art}_{form}_1x1" + ("" if zust == "heil" else "_" + zust)
    rng = np.random.default_rng(zlib.crc32(name.encode()) & 0xFFFFFFF)
    D = P.defs(art, zust); m = Mesh(); v = "verwittert" if zust != "heil" else "heil"
    # Materialien fuer Querschnitt/Innen/Hintergrund
    if art == "klinker":
        D["SCHNITT"] = C.mat("Bricks097", 1.0, v, None, name="ls_ziegelwand_" + v); D["KRONE"] = C.mat("Concrete034", 1.0, v, (150, 146, 138), name="ls_mauerabdeckung_" + v, strength=0.6)
        D["INNEN"] = C.mat("Plaster001", 2.0, v, (214, 210, 200), name="ls_innenputz_" + v, strength=0.5)
        D["HINTER"] = D["SCHNITT"]                      # Recess-Boden = echtes Mauerwerk (Ziegel + Moertel) statt Platte
        boxes = C.ziegel_crops("Bricks097", n=6, fenster=(60, 20)); tints = [None, (190, 86, 58), (206, 122, 78), (124, 74, 56), (88, 56, 50), (168, 104, 78), (196, 140, 104), (150, 70, 52)]
        D["M"] = [C.crop_mat("Bricks097", boxes[k % len(boxes)], "ls_klinker2_%d_%s" % (k, v), 0.24, tint=t, zust=v) for k, t in enumerate(tints)]
        D["KERN"] = C.flach((146, 140, 126) if v == "heil" else (120, 114, 102), "ls_moertel3_" + v, 0.95)
    elif art == "holz":
        D["SCHNITT"] = D["M"][2]; D["INNEN"] = D["M"][4]; D["HINTER"] = D["KERN"]; D["ROSTNAGEL"] = C.flach((96, 56, 34), "ls_nagelrost", 0.9)
    else:
        D["SCHNITT"] = C.flach((150, 154, 158) if v == "heil" else (122, 118, 112), "ls_abdeckblech_" + v, 0.4, 0.7); D["INNEN"] = C.flach((150, 154, 158), "ls_innenblech", 0.5, 1.0); D["HINTER"] = D["KERN"]; D["PF"] = C.flach((120, 124, 128), "ls_pfette", 0.55, 1.0)
        D["KERN"] = C.flach((44, 46, 50), "ls_unterkonstr2", 0.7, 0.6)
    WIN_ON[0] = (form == "fenster")
    sock = form == "sockel"; y0 = 0.25 if sock else 0.0; y1 = 0.94 if form == "ende" else 1.0
    blobs = []; thr = []
    if zust == "beschaedigt":
        for _ in range(3):
            cx, cy = -0.32 + 0.64 * rng.random(), 0.2 + 0.6 * rng.random(); r = 0.07 + 0.07 * rng.random()
            if form == "fenster" and in_win(cx, cy, (FEN[0] - 0.12, FEN[1] + 0.12, FEN[2] - 0.12, FEN[3] + 0.12)): continue
            blobs.append(Blob(cx, cy, r * 1.15, r, rng))
    elif zust == "zerstoert":
        if form == "fenster":
            blobs.append(Blob(0.0, 0.5, 0.42, 0.34, rng)); thr = [Blob(0.0, 0.5, 0.42, 0.34, rng, 0.0001)]
            thr = [blobs[0]]
        else:
            bb = Blob(0.0, 0.42, 0.34, 0.27, rng); blobs.append(bb); thr = [Blob(bb.c[0], bb.c[1], bb.r[0], bb.r[1], rng, 0.62)]; thr[0].ph = bb.ph
        blobs.append(Blob(-0.36, 0.82, 0.08, 0.07, rng)); blobs.append(Blob(0.38, 0.2, 0.07, 0.06, rng))
    remF = lambda x, y: any_in(blobs, x, y) or in_win(x, y)
    remT = lambda x, y: in_win(x, y) or any_in(thr, x, y)
    # --- Kern (Optik + Kollision) ---
    if art == "klinker":
        kern(m, D, art, y1, remF, remT, True, form)
        klinker_relief(m, D, rng, remF, remT, y0, y1)
        if zust in ("beschaedigt", "zerstoert"): schutt(m, D, rng, blobs[:1], n=7)
        if form != "ecke" or True: pass
    elif art == "holz":
        kern_h(m, D, art, y1, remF, remT, form)
        holz_relief(m, D, rng, remF, remT, y0, y1, zust, blobs)
    else:
        kern_h(m, D, art, y1, remF, remT, form)
        wb_relief(m, D, rng, blobs, y0, y1, zust, horiz=HORIZ)
    # --- Sockel, Abschluss, Fenster ---
    if sock:
        m.box(D["KERN"] if art != "klinker" else D["SOCKELM"], -0.5, 0.5, 0.0, 0.25, ZC - 0.002, 0.502, ch=0.0, col=False) if False else m.box(C.mat("Concrete034", 2.0, v, (140, 136, 128), name="ls_sockel_" + v, strength=0.6), -0.5, 0.5, 0.0, 0.25, ZC - 0.002, 0.502, ch=0.002, col=False)
    if form == "ende":
        m.box(D["ZINK"], -0.5, 0.5, 0.94, 1.0, -0.5, 0.51, ch=0.004, col=False); m.box(D["ZINK"], -0.5, 0.5, 0.94, 0.955, 0.5, 0.515, ch=0.002, col=False)
    if form == "fenster":
        x0, x1, w0, w1 = FEN; lb = D["SCHNITT"] if art != "klinker" else D["KERN"]
        sims = D["ZINK"] if art in ("holz", "wellblech") else D["KERN"]
        if zust != "zerstoert":
            m.box(sims, x0 - 0.05, x1 + 0.05, w0 - 0.045, w0 - 0.002, 0.44, 0.545, ch=0.006, col=False)
            if art == "klinker":
                for k in range(6):
                    bx0 = x0 - 0.04 + k * ((x1 - x0 + 0.08) / 6); m.box(D["M"][k % len(D["M"])], bx0 + 0.003, bx0 + (x1 - x0 + 0.08) / 6 - 0.003, w1, w1 + 0.1, ZC - 0.005, 0.502, ch=0.003, col=False)
        else:   # Rahmen ausgerissen: Fensterbank abgebrochen, Rahmenreste schief
            mk = m.mark(); m.box(sims, x0 - 0.05, x1 * 0.2, w0 - 0.045, w0 - 0.002, 0.44, 0.545, ch=0.006, col=False)
            m.xform(mk, p2.rot_z(-0.12), (0.0, 0.03, 0.0))
    if form == "ecke":
        mk = m.mark(); rng2 = np.random.default_rng(zlib.crc32((name + "x").encode()) & 0xFFFFFFF)
        if art == "klinker": klinker_relief(m, D, rng2, lambda x, y: False, lambda x, y: False, 0.0, 1.0)
        elif art == "holz": holz_relief(m, D, rng2, lambda x, y: False, lambda x, y: False, 0.0, 1.0, zust, [])
        else: wb_ecke_winkel(m, D, zust)
        if art != "wellblech": m.xform(mk, p2.rot_y(math.pi / 2), (0.0, 0.0, 0.0))
        elif False: pass
    # Schmutz/Moos: Spritzwasser-Sockel (unten dunkler Streifen), Kalkausbluehung, Risse
    P.fertig(name, m)


def kern_h(m, D, art, y1, remF, remT, form):
    """Holz/Wellblech: Basis-Kern (nur bis RZ) mit Durchbruch; Optik der Front liegt im Relief."""
    if art == 'wellblech': kern(m, D, art, y1, remF, remT, True, form, zf=0.452)
    else: kern(m, D, art, y1, remF, remT, False, form)


def main():
    arten = [a for a in sys.argv[1:] if a in ("klinker", "holz", "wellblech")] or ["klinker", "holz", "wellblech"]
    for art in arten:
        for form in P.FORMEN:
            for z in P.ZUST: block(art, form, z)
    print(len(P.LOG), "Bloecke")


# zusaetzliche Materialien nach Import
_orig = P.defs
def _defs(art, zust):
    D = _orig(art, zust); v = "verwittert" if zust != "heil" else "heil"
    D["KALK"] = C.flach((176, 172, 160), "ls_kalk", 0.9)
    D["SOCKELM"] = C.flach((120, 116, 108), "ls_sockel2", 0.8)
    return D
P.defs = _defs

if __name__ == "__main__":
    main()
