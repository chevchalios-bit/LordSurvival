#!/usr/bin/env python3
"""P21 Wandsets v2 (Block-Bauer 15.12.2026, Nachbesserung nach Ober-QS-Kritik): Klinker (NF-Format, zurueckgesetzte Fuge, Hintermauerwerk), Holz (Staenderwerk, Unterschalung),
Wellblech (Z-Pfetten, horizontale ODER vertikale Welle, Eckwinkel). Alle sichtbaren Flaechen haben Material: Oberseite/Seiten = Querschnitt, Rueckseite = Innenverkleidung.
Schadstellen = organische Blobs (Rauschmaske), Bruchkanten stufig nach Ziegel-/Brettraster, Splitter, Blechlappen. Kollision getrennt von der Optik.
Aufruf: python p21_wandsets_v2.py <ausgabeordner> [art ...] [--wellblech-h]   (Block 1x1x1, Aussenseite +Z, Ursprung unten Mitte)"""
import os, sys, os, math, zlib
import numpy as np
import p18_wandsets as P          # Materialien (defs, wb_mat), FENSTER, Formen, Zustaende, fertig()
from glbbau import Mesh
import p2_ausstattung as p2
import cc0mat as C

import glbbau
glbbau.SEITEN[0] = True
NOSCH = [False]      # Krone/Halb/Viertel: kein Sockelschmutz (sonst rhythmische Dunkelsteine je Block)
ZS2 = [False]      # beidseitiger Stirnverband (Klinker: stirn, ecke, krone_ecke)
ENDK = [False]      # Klinker-Wandende: Stirnseite mit echtem Verband aus Koepfen/Laeufern wie die Aussenecke (Koordinator 16.12.)
ZC = 0.490; RZ = 0.33                       # Mauerwerk-/Moertelflaeche, Hintermauerwerk-Ebene (Recess 16 cm)
FEN = P.FENSTER
FORMEN = ["voll", "krone", "sockel", "ende", "ecke", "krone_ecke", "giebel_links", "giebel_rechts", "giebel_spitze"]     # Lord 15.12. 20:06: Fenster sind eigene Bloecke, nicht Teil des Wandsets
TEILE = ["halb_unten", "halb_oben", "halb_links", "halb_rechts", "viertel_ul", "viertel_ur", "viertel_ol", "viertel_or"]          # Halb-/Viertelbloecke (Lord 15.12. 21:07)
BRUCH = ["bruch_o_100_050", "bruch_o_050_100", "bruch_o_075_025", "bruch_o_025_075", "bruch_o_100_025", "bruch_o_025_100", "bruch_o_050_050", "bruch_o_075_075",
         "bruch_s_l_025_050", "bruch_s_l_050_025", "bruch_s_r_025_050", "bruch_s_r_050_025",
         "bruch_s_l_075_050", "bruch_s_l_050_075", "bruch_s_r_075_050", "bruch_s_r_050_075",
         "bruch_u_025_050", "bruch_u_050_025", "bruch_u_025_025", "bruch_u_050_050", "bruch_u_075_025", "bruch_u_025_075"]      # Bruchbloecke: Randhoehen 0,25/0,5/0,75/1,0 an den Blockgrenzen, Nachbarn schliessen an
SCHUTT = ["schutt_klein", "schutt_mittel", "schutt_gross"]
REGIONEN = {"halb_unten": (-0.5, 0.5, 0.0, 0.5), "halb_oben": (-0.5, 0.5, 0.5, 1.0), "halb_links": (-0.5, 0.0, 0.0, 1.0), "halb_rechts": (0.0, 0.5, 0.0, 1.0),
            "viertel_ul": (-0.5, 0.0, 0.0, 0.5), "viertel_ur": (0.0, 0.5, 0.0, 0.5), "viertel_ol": (-0.5, 0.0, 0.5, 1.0), "viertel_or": (0.0, 0.5, 0.5, 1.0)}
SHAPE = [None]      # Umriss-Test (x, y) -> True wenn ausserhalb (Giebel/Schraegabschluss/Bruchkante)
REG = [(-0.5, 0.5, 0.0, 1.0)]      # Bereich des Teilblocks (x0, x1, y0, y1): Halb-/Viertelbloecke
def outside(x, y):
    r = REG[0]
    if x < r[0] - 1e-6 or x > r[1] + 1e-6 or y < r[2] - 1e-6 or y > r[3] + 1e-6: return True
    return SHAPE[0] is not None and SHAPE[0](x, y)
class Outside:      # Pseudo-Blob fuer Umriss
    def inside(self, x, y): return outside(x, y)
import json as _json
_MD = os.path.join(os.path.dirname(os.path.abspath(__file__)), "..", "..", "game", "assets", "material_defs", "ziegel.json")
try:
    _Z = _json.load(open(_MD, encoding="utf-8"))
except OSError:
    _Z = {"lage": 1.0 / 12, "stein_l": 0.24, "fuge": 0.01}
BRICK_H = _Z["lage"]; BRICK_L = _Z["stein_l"]; FUGE = _Z["fuge"]     # gemeinsame Materialdatei (NF 240 x 71 mm, Lage 83,3 mm, Laeufer 0,25 m); Lord 15.12. 21:55
HORIZ = "--wellblech-h" in sys.argv


class Blob:
    def __init__(s, cx, cy, rx, ry, rng, k=1.0):
        s.c = (cx, cy); s.r = (rx * k, ry * k); s.ph = rng.random(3) * 6.28
    def f(s, x, y):
        dx = (x - s.c[0]) / s.r[0]; dy = (y - s.c[1]) / s.r[1]; th = math.atan2(dy, dx)
        rr = 1 + 0.26 * math.sin(3 * th + s.ph[0]) + 0.19 * math.sin(5 * th + s.ph[1]) + 0.12 * math.sin(9 * th + s.ph[2]) + 0.07 * math.sin(14 * th + s.ph[0] * 2.3)
        return math.hypot(dx, dy) / rr
    def inside(s, x, y): return s.f(x, y) < 1.0
    def yrange(s, x):
        ys = [y / 250.0 for y in range(0, 251) if s.inside(x, y / 250.0)]
        return (min(ys), max(ys)) if ys else None


def any_in(bl, x, y): return any(b.inside(x, y) for b in bl)
WIN_ON = [False]
def in_win(x, y, w=None):
    w = w or FEN
    return WIN_ON[0] and w[0] <= x <= w[1] and w[2] <= y <= w[3]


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


ZELLEN = bool(os.environ.get("LS_ZELLEN"))      # Kern je Zelle (Ziegel) statt zusammengefasst: Grundlage fuer den Hybrid-Bruch (Ziegel einzeln entfernbar)


def runs(flags, edges):
    """flags je Zelle (True = kept) -> Liste (x0, x1) zusammenhaengender kept-Zellen."""
    if ZELLEN: return [(edges[i], edges[i + 1]) for i, f in enumerate(flags) if f]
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
    ys = sorted(set([y for y in ys + [REG[0][2], REG[0][3]] if REG[0][2] - 1e-6 <= y <= min(y1, REG[0][3]) + 1e-6]))
    rows = []
    for a, b in zip(ys[:-1], ys[1:]):
        if art == "klinker":
            i = min(int(((a + b) / 2) / BRICK_H), 11); xe = brick_edges(i)
            xe = sorted(set(xe + wx + [REG[0][0], REG[0][1]]))
        else:
            st_ = 0.02 if art == 'wellblech' else 0.04; xe = sorted(set([round(-0.5 + k * st_, 5) for k in range(int(1 / st_) + 1)] + wx + [REG[0][0], REG[0][1]]))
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


def XPD(form, x1, kx1, D, x0=9.0):
    """Aussenecke: Stirnflaeche an der Ecke bekommt Moertelfarbe statt Schnittmaterial (Fugen im Relief sonst braun)."""
    r = {"xp": D["KERN"]} if (form in ("ecke", "krone_ecke") or ENDK[0]) and x1 >= kx1 - 1e-6 else {}
    if ZS2[0] and x0 <= -kx1 + 1e-6: r["xm"] = D["KERN"]
    return r


def kern(m, D, art, y1, remF, remT, front_solid, form, zf=ZC):
    """Kernkoerper in Zeilen/Zellen: Basis z -0.5..RZ ueberall (ausser Durchbruch), Frontschicht RZ..ZC nur falls front_solid. Jede Flaeche mit Material."""
    sch, innen, zp_base, zp_front = D["SCHNITT"], D["INNEN"], D["HINTER"], D["KERN"]
    if ZELLEN:      # Hybrid-Bruch: Kernzellen = Hintermauerwerk-Ziegel, Ziegelinneres porös ohne Fugenzeichnung (Metallic 0, rau)
        kf = [C.flach(c, "ls_ziegelkern_%d" % i, 0.92, 0.0) for i, c in enumerate(((112, 64, 52), (98, 58, 48), (124, 74, 58), (88, 54, 46), (132, 118, 104)))]
        _kr = np.random.default_rng(7)
    kx1 = ZC if (form in ("ecke", "krone_ecke") or ENDK[0]) else 0.5
    for (a, b, xe) in grid_rows(art, y1):
        ym = (a + b) / 2
        cellsT = []; cellsF = []
        for k in range(len(xe) - 1):
            xm = (xe[k] + xe[k + 1]) / 2
            if xm > kx1 + 1e-6 or (ZS2[0] and xm < -kx1 - 1e-6): cellsT.append(False); cellsF.append(False); continue
            t = remT(xm, ym); fr = remF(xm, ym)
            if GIE[0] and SHAPE[0]:                      # Giebel: Kernzelle nie ueber die Schraege hinaus (untere Ecke der Zelle gilt)
                lo = xe[k] if "rechts" in FORM[0] else xe[k + 1] if "links" in FORM[0] else (xe[k] if xm < 0 else xe[k + 1])
                if SHAPE[0](lo, b): t = True; fr = True
            cellsT.append(not t); cellsF.append(not fr)
        for (x0, x1) in runs(cellsT, xe):
            fbox(m, dict(**XPD(form, x1, kx1, D, x0), a=(kf[int(_kr.integers(5))] if ZELLEN else sch), zm=(kf[int(_kr.integers(5))] if ZELLEN else innen), zp=(kf[int(_kr.integers(5))] if ZELLEN else zp_base), yp=D.get('KRONE', sch) if b >= y1 - 1e-6 else (kf[int(_kr.integers(5))] if ZELLEN else sch)), max(x0, -kx1 if ZS2[0] else -9), min(x1, kx1), a, b, -0.5, RZ, col=False)
        if front_solid:
            for (x0, x1) in runs(cellsF, xe):
                fbox(m, dict(**XPD(form, x1, kx1, D, x0), a=(kf[int(_kr.integers(5))] if ZELLEN else sch), zm=(kf[int(_kr.integers(5))] if ZELLEN else None), zp=zp_front, yp=D.get('KRONE', sch) if b >= y1 - 1e-6 else sch), max(x0, -kx1 if ZS2[0] else -9), min(x1, kx1), a, b, RZ, zf, col=False)
    # Kollision: ganzes Wandstueck, bei Durchbruch/Fenster zeilenweise
    for (a, b, xe) in grid_rows(art, y1):
        ym = (a + b) / 2
        cellsT = [(not remT((xe[k] + xe[k + 1]) / 2, ym)) and -kx1 - 1e-6 * (not ZS2[0]) - (9 if not ZS2[0] else 0) < (xe[k] + xe[k + 1]) / 2 < kx1 + 1e-6 for k in range(len(xe) - 1)]
        for (x0, x1) in runs(cellsT, xe): m.cols.append(("box", (max(x0, -kx1 if ZS2[0] else -9), min(x1, kx1), a, b, -0.5, ZC)))


# ---------------------------------------------------------------- Klinker
_POOL = []
def _steinpool():
    """Pool aus handgesichteten Einzelsteinen. Repo: CC0 (ambientCG) -> steinpool_cc0.json. Lokales Overlay (Megascans, nie ins Repo): LS_POOL=lokal."""
    if _POOL: return _POOL
    import json, glob
    H = os.path.dirname(os.path.abspath(__file__))
    if os.environ.get("LS_POOL") == "lokal":
        import steinquellen as SQ
        U = json.load(open(os.path.join(H, "steinpool_uck.json"), encoding="utf-8"))
        pre = glob.glob(SQ.Q + "brick_wall_uckneatfw/*BaseColor.jpg")[0][:-len("BaseColor.jpg")]
        for k, bx in enumerate(U["boxen_xywh_2k"]): _POOL.append(("uck%d" % k, tuple(bx) + (pre,), None, "normal"))
        SQ.SPITZE = 60.0; bl, f = SQ.steine("dark_brick_wall_ucmlbhgg", "dunkel", n=8); pre = f[:-len("BaseColor.jpg")]
        for k, bx in enumerate(bl): _POOL.append(("dark%d" % k, tuple(bx) + (pre,), None, "dunkel"))
    else:
        U = json.load(open(os.path.join(H, "steinpool_cc0.json"), encoding="utf-8"))
        for q in U["quellen"]:
            pre = C.ROOT + q["mid"] + "/" + q["mid"] + "_1K-JPG_"
            for k, bx in enumerate(q["boxen_xywh_1k"]):
                t = q["tints"][k % len(q["tints"])]; _POOL.append(("%s_%d" % (q["mid"], k), tuple(bx) + (pre,), tuple(t), q["gruppe"]))
    print("Steinpool", len(_POOL), os.environ.get("LS_POOL", "cc0")); return _POOL
_RECENT = []
def pickM(D, rng, i, xc):
    """Steinausschnitt waehlen: gleicher Ausschnitt nie innerhalb 2 Steinen (0,55 m) in derselben/Nachbarlage."""
    n = len(D["M"]); ok = [k for k in range(n) if not any(ki == k and abs(i - ci) <= 1 and abs(xc - xi) < 0.55 for ci, xi, ki in _RECENT[-60:])]
    dk = [k for k in ok if D["MG"][k] == "dunkel" and any(D["MG"][ki] == "dunkel" and abs(i - ci) <= 2 and abs(xc - xi) < 0.42 for ci, xi, ki in _RECENT[-120:])]      # keine Dunkelstein-Ketten (schraege Reihen)
    ok = [k for k in ok if k not in dk] or ok
    ok = ok if ok else list(range(n)); w = np.array([0.35 if D["MG"][k] == "dunkel" else 1.0 for k in ok]); k = int(rng.choice(ok, p=w / w.sum())); _RECENT.append((i, xc, k)); return D["M"][k]


def klinker_relief(m, D, rng, remF, remT, y0, y1, hint_layer=True):
    """Ziegel einzeln; am Fenster exakt beschnitten (Teilziegel), Bruchkanten: entfernte Ziegel + halbe Stumpfziegel mit tiefer liegender Bruchflaeche; Hintermauerwerk in der Vertiefung."""
    for i in range(12):
        by0 = i * BRICK_H + FUGE / 2; by1 = (i + 1) * BRICK_H - FUGE / 2
        if by1 <= y0 or by0 >= y1: continue
        off = 0.125 if i % 2 else 0.0
        x = -0.5 - 0.25 + off; lst = []
        while x < 0.5:
            b0 = max(x, -0.5); b1 = min(x + BRICK_L, 0.5); x += BRICK_L + FUGE
            if b1 - b0 >= 0.03: lst.append((b0, b1, b0 if b0 > -0.5 + 1e-9 and b1 < 0.5 - 1e-9 else x - (BRICK_L + FUGE)))
        if ECK[0] and len(lst) > 2:                      # Eckverband an der Stirnseite (x=-0,5 = Ecke): Kopf/Laeufer gegenlaeufig zur Vorderseite, danach Standardraster -> Anschluss an den Nachbarblock bleibt phasengleich
            lst = ([(-0.5, -0.385, -0.5), (-0.375, -0.26, -0.375)] + lst[1:]) if i % 2 == 0 else ([(-0.5, -0.26, -0.5), (-0.25, -0.135, -0.25)] + lst[2:])
        for (bx0, bx1, xo) in lst:
            R = REG[0]; pieces = [(max(bx0, R[0]), min(bx1, R[1]), max(by0, R[2]), min(by1, R[3]))]
            if pieces[0][1] - pieces[0][0] < 0.015 or pieces[0][3] - pieces[0][2] < 0.012: continue
            bx0, bx1, by0, by1 = pieces[0]
            if WIN_ON[0] and not (bx1 <= FEN[0] or bx0 >= FEN[1] or by1 <= FEN[2] or by0 >= FEN[3]):
                pieces = []; xa, xb = max(bx0, FEN[0]), min(bx1, FEN[1])
                if bx0 < FEN[0]: pieces.append((bx0, FEN[0], by0, by1))
                if bx1 > FEN[1]: pieces.append((FEN[1], bx1, by0, by1))
                if by0 < FEN[2]: pieces.append((xa, xb, by0, FEN[2]))
                if by1 > FEN[3]: pieces.append((xa, xb, FEN[3], by1))
            for (qx0, qx1, qy0, qy1) in pieces:
                if qx1 - qx0 < 0.015 or qy1 - qy0 < 0.012: continue
                xc = (qx0 + qx1) / 2; yc = (qy0 + qy1) / 2
                if GIE[0] and SHAPE[0] and (SHAPE[0](qx0, qy1) or SHAPE[0](qx1, qy1)): continue      # Giebel: Ziegel nie ueber die Schraege
                full = qx1 - qx0 >= BRICK_L - 1e-3 and qy1 - qy0 >= BRICK_H - FUGE - 1e-3
                dz = (rng.random() - 0.5) * 0.006
                if remF(xc, yc) or (not WIN_ON[0] and (remF(qx0 + 0.012, qy0 + 0.006) and remF(qx1 - 0.012, qy0 + 0.006) or remF(xc, qy0 + 0.006) and remF(xc, qy1 - 0.006) or remF(qx0 + 0.012, qy1 - 0.006) and remF(qx1 - 0.012, qy1 - 0.006))):
                    if hint_layer and not remT(xc, yc):
                        mt = D["M"][int(rng.integers(len(D["M"])))]
                        m.box(mt, qx0 + 0.004, qx1 - 0.004, qy0 + 0.003, qy1 - 0.003, RZ - 0.002, RZ + 0.016 + rng.random() * 0.006, ch=0.0025, col=False)
                    continue
                near = any(remF(xc + dx, yc) for dx in (-0.14, 0.14)) or any(remF(xc, yc + dy) for dy in (-BRICK_H, BRICK_H))
                if near and rng.random() < 0.45 and full:
                    cut = 0.35 + 0.4 * rng.random(); ox0, ox1 = qx0, qx1
                    if rng.random() < 0.5: qx1 = qx0 + BRICK_L * cut; rx0, rx1 = qx1 + 0.004, ox1
                    else: qx0 = qx1 - BRICK_L * cut; rx0, rx1 = ox0, qx0 - 0.004
                    rxc = (rx0 + rx1) / 2
                    if rx1 - rx0 > 0.02 and not remF(rxc, yc) and not remF(rx0 + 0.01, yc) and not remF(rx1 - 0.01, yc):
                        m.box(D["M"][int(rng.integers(len(D["M"])))], rx0, rx1, qy0 + 0.003, qy1 - 0.003, ZC - 0.004, ZC + 0.002 + rng.random() * 0.006, ch=0.0015, col=False)
                mt = pickM(D, rng, i, xc)
                if i < 2 and "MD" in D and not NOSCH[0] and rng.random() < D["SCHMUTZ"]: mt = D["MD"][int(rng.integers(len(D["MD"])))]
                gr_l = (not ECK[0]) and (not WIN_ON[0]) and (not ZS2[0]) and (not ENDK[0]) and xo < -0.5 - 1e-9 and abs(qx0 + 0.5) < 1e-9       # Stein laeuft ueber die linke Blockgrenze
                gr_r = (not ECK[0]) and (not WIN_ON[0]) and (not ZS2[0]) and (not ENDK[0]) and xo + BRICK_L > 0.5 + 1e-9 and abs(qx1 - 0.5) < 1e-9       # ... rechte Blockgrenze
                if gr_l or gr_r: mt = D["GR"][i]       # nur nach Lage gewaehlt (Nachbarlagen verschieden, keine Dunkelsteine -> keine senkrechten Ketten)
                ex0, ex1 = (qx0 - 0.003 if gr_l else max(qx0, -0.4994)), (qx1 + 0.003 if gr_r else min(qx1, 0.4994))       # Schnittseite ueber die Grenze hinaus: Fase liegt im Nachbarn, keine Kerbe an der Naht
                m._u0 = (ex0 - xo) / BRICK_L if (gr_l or gr_r) else 0.0
                m._stone = (int(round((xo + 0.75 - off) / 0.25)), i) if not WIN_ON[0] else None
                jy, jz, fase = rng.normal(0, 0.0004), 0.0015 * (rng.random() - 0.5), 0.0012 + 0.0022 * rng.random() ** 2
                if gr_l or gr_r: jy, jz, fase, dz = 0.0, 0.0, 0.0018, ((i * 7) % 5 - 2) * 0.001      # beide Haelften eines Grenzsteins exakt gleich tief (nur nach Lage): keine Stufe, keine Haarlinie
                m.box(mt, ex0, ex1, qy0 + jy, qy1, ZC - 0.014 + dz, 0.5 - 0.0015 + dz + jz, ch=fase, col=False)
                m._u0 = 0.0; m._stone = None


def beton_relief(m, D, rng, remF, remT, blobs, y0, y1, zust, armiert):
    """Schalungsbeton: Tafelfugen, Ankerloecher, Abplatzungen (Blobs) mit Bewehrung. Stahlbeton: Bewehrungsgitter (d 12 mm, Raster 15 x 20 cm) liegt im Bruch frei,
    verbogen und teils abgerissen (zerstoert), Rost an den Stegen, Betonkante rau; unarmiert (Betonstein) zeigt nur Zuschlag."""
    gk = D["P"]
    for yg in ():                                           # Tafelfuge (Schalung 1 x 0.5 m)
        if y0 < yg < y1 and not remF(0.0, yg): m.box(D["DUNKEL"], -0.5, 0.5, yg - 0.002, yg + 0.002, ZC - 0.0015, ZC + 0.0012, ch=0.0, col=False)
    for (ax, ay) in ():
        if y0 <= ay <= y1 and not remF(ax, ay) and REG[0][0] <= ax <= REG[0][1]:
            m.box(D["DUNKEL"], ax - 0.016, ax + 0.016, ay - 0.016, ay + 0.016, ZC - 0.0015, ZC + 0.0013, ch=0.003, col=False)
            if zust != "heil": m.box(D["BEW"] if armiert else D["DUNKEL"], ax - 0.006, ax + 0.006, ay - 0.05, ay - 0.016, ZC - 0.0015, ZC + 0.0011, ch=0.0, col=False)   # Rostfahne unter dem Anker
    if not blobs: return
    zb = RZ + 0.02
    for bl in blobs:
        cx, cy = bl.c; rx, ry = bl.r; strong = zust == "zerstoert"
        # Abplatz-Kante: unregelmaessige Absaetze am Rand (3 Betonplaettchen) statt glatter Kante
        for k in range(7):
            th = rng.random() * 6.283; rr = 1.0 + 0.1 * rng.random()
            px, py = cx + rx * rr * math.cos(th) * bl.f(cx + rx * math.cos(th), cy + ry * math.sin(th)) ** 0, cy + ry * rr * math.sin(th)
            if remF(px, py) or not (REG[0][0] < px < REG[0][1] and y0 < py < y1): continue
            w = 0.03 + 0.05 * rng.random(); h = 0.02 + 0.03 * rng.random()
            m.box(D["SCHNITT"], px - w, px + w, py - h, py + h, ZC - 0.018, ZC - 0.0005, ch=0.004, col=False)
        if not armiert: continue
        nbar = 0
        # Bewehrungsstaebe: horizontal alle 15 cm, vertikal alle 20 cm; sichtbar nur im Ausbruch, verbogen bzw. abgerissen
        for yy in np.arange(math.floor((cy - ry) / 0.15) * 0.15, cy + ry + 0.15, 0.15):
            xs = np.linspace(cx - rx * 1.05, cx + rx * 1.05, 61); on = [remF(x, yy + 0.0) and not remT(x, yy) or remF(x, yy) for x in xs]
            seg = []; st = None
            for q, f in enumerate(on):
                if f and st is None: st = xs[q]
                if (not f) and st is not None: seg.append((st, xs[q - 1])); st = None
            if st is not None: seg.append((st, xs[-1]))
            for (a, b) in seg:
                if b - a < 0.05 or not (y0 + 0.01 < yy < y1 - 0.01): continue
                a = max(a - 0.04, -0.5); b = min(b + 0.04, 0.5)
                pts = [np.array([a, yy, zb])]
                n = max(2, int((b - a) / 0.12))
                for q in range(1, n + 1):
                    t = q / n; pt = np.array([a + (b - a) * t, yy, zb])
                    pt[1] += (rng.random() - 0.5) * (0.04 if strong else 0.012); pt[2] += (rng.random() - 0.3) * (0.07 if strong else 0.012)
                    pts.append(pt)
                if strong and rng.random() < 0.5: pts = pts[:max(2, int(len(pts) * (0.5 + 0.4 * rng.random())))]       # abgerissen: Stab endet frei
                for (p0, p1) in zip(pts[:-1], pts[1:]):
                    if np.linalg.norm(p1 - p0) > 0.004: m.tube(D["BEW"] if rng.random() < 0.75 else D["BEWBLANK"], p0, p1, 0.006, segs=6, caps=True, col=False)
                nbar += 1
        for xx in np.arange(math.floor((cx - rx) / 0.2) * 0.2 + 0.05, cx + rx + 0.2, 0.2):
            ys = np.linspace(cy - ry * 1.05, cy + ry * 1.05, 61); on = [remF(xx, y) for y in ys]; seg = []; st = None
            for q, f in enumerate(on):
                if f and st is None: st = ys[q]
                if (not f) and st is not None: seg.append((st, ys[q - 1])); st = None
            if st is not None: seg.append((st, ys[-1]))
            for (a, b) in seg:
                if b - a < 0.05 or not (REG[0][0] + 0.01 < xx < REG[0][1] - 0.01): continue
                a = max(a - 0.04, y0 + 0.001); b = min(b + 0.04, y1 - 0.001)
                top = b - (rng.random() * 0.12 if strong else 0.0)
                bend = (rng.random() - 0.5) * (0.10 if strong else 0.0)
                m.tube(D["BEW"], np.array([xx, a, zb + 0.012]), np.array([xx + bend, top, zb + 0.012 + (0.04 * rng.random() if strong else 0.0)]), 0.006, segs=6, caps=True, col=False)
        # Betonbrocken im Ausbruch (lose Zuschlagkoerner auf dem Grund)
        for k in range(4):
            px, py = cx + (rng.random() - 0.5) * rx, cy + (rng.random() - 0.5) * ry
            if remF(px, py): m.box(D["SCHNITT"], px - 0.02, px + 0.02, py - 0.012, py + 0.012, zb - 0.012, zb + 0.012, ch=0.004, col=False)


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
            pa = max(pa, REG[0][2]); pb = min(pb, REG[0][3])
            if pb - pa < 0.02: continue
            if remT(px + 0.03, (pa + pb) / 2): continue
            fbox(m, dict(a=wood), px, px + 0.06, pa, pb, RZ, ZC - 0.004, col=False)
    for ry in (0.0, 0.47, 0.94):
        for (a, b) in ((-0.5, -0.0), (0.0, 0.5)):
            if WIN_ON[0] and ry + 0.06 > FEN[2] and ry < FEN[3] and b > FEN[0] and a < FEN[1]: continue
            a = max(a, REG[0][0]); b = min(b, REG[0][1])
            if b - a < 0.02 or ry + 0.06 > REG[0][3] or ry < REG[0][2] - 1e-6: continue
            fbox(m, dict(a=wood), a, b, ry, ry + 0.06, RZ, ZC - 0.034, col=False)
    rem = lambda x, y: remF(x, y) or in_win(x, y)
    for i in range(8):                          # Bretter: Stoss zufaellig, schraege Bruchenden, Schuesselung, offene Fugen
        yb = i * 0.1275; yh = min(0.1325, y1 - yb); R = REG[0]
        yt_ = min(yb + yh, R[3]); yb = max(yb, R[2]); yh = yt_ - yb
        if yh < 0.02 or yb + yh <= y0 or yb >= y1: continue
        gap = (0.004 + 0.012 * rng.random()) if old else 0.0; yh2 = yh - gap
        pieces = [(R[0], R[1])]
        if rng.random() < 0.75:
            c = -0.4 + 0.8 * rng.random(); pieces = [(a_, b_) for (a_, b_) in ((R[0], min(R[1], c - 0.0015)), (max(R[0], c + 0.0015), R[1])) if b_ - a_ > 0.03]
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
def wb_relief(m, D, rng, blobs, y0, y1, zust, x0=-0.5, x1=0.5, horiz=False, extra=()):
    wave = 1.0 / 13; dep = 0.038; zb = 0.458; nseg = 6       # 7,7 cm Teilung, 3,8 cm Profiltiefe, Berg bei 0,496 m
    # Z-Pfetten hinter dem Blech
    st = D["PF"]
    for py in (0.25, 0.72):
        if (WIN_ON[0] and py + 0.12 > FEN[2] and py < FEN[3]) or py < y0 - 0.001 or py + 0.06 > y1 + 0.001: continue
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
                    if in_win(cx, cy) or any_in(list(blobs) + list(extra), cx, cy): continue
                    P4 = [np.array(p, float) for p in ((c0, b0, zf(b0)), (c1, b0, zf(b0)), (c1, b1, zf(b1)), (c0, b1, zf(b1)))]
                    nn = lambda y: (lambda v: v / np.linalg.norm(v))(np.array([0.0, -dzf(y), 1.0]))
                    m._add(mt, P4, [nn(b0), nn(b0), nn(b1), nn(b1)], [m._uv(mt, p, np.array([0, 0, 1.0])) for p in P4])
            continue
        zf = lambda x: zb + lift + dep * 0.5 * (1 - math.cos(2 * math.pi * (x - xa) / wave))
        dzf = lambda x: dep * 0.5 * math.sin(2 * math.pi * (x - xa) / wave) * 2 * math.pi / wave
        pts = sorted(set([xa + (xb - xa) * k / (13 * nseg // 2 * 2) for k in range(13 * nseg // 2 * 2 + 1)] + [v for v in (REG[0][0], REG[0][1]) if xa < v < xb]))
        for k in range(len(pts) - 1):
            a0, a1 = pts[k], pts[k + 1]; xc = (a0 + a1) / 2
            if a1 <= x0 or a0 >= x1: continue
            # y-Intervalle ohne Fenster/Blobs: feine Abtastung (2 cm), Kanten folgen dem Blob organisch
            ysamp = np.linspace(y0, y1, int((y1 - y0) / 0.02) + 1); keep = [not (any_in(list(blobs) + list(extra), xc, (ysamp[j] + ysamp[j + 1]) / 2) or in_win(xc, (ysamp[j] + ysamp[j + 1]) / 2)) for j in range(len(ysamp) - 1)]
            for (ya, yb2) in runs(keep, list(ysamp)):
                if yb2 - ya < 0.005: continue
                P4 = [np.array(p, float) for p in ((a0, ya, zf(a0)), (a1, ya, zf(a1)), (a1, yb2, zf(a1)), (a0, yb2, zf(a0)))]
                nn = lambda x: (lambda v: v / np.linalg.norm(v))(np.array([-dzf(x), 0.0, 1.0]))
                m._add(mt, P4, [nn(a0), nn(a1), nn(a1), nn(a0)], [m._uv(mt, p, np.array([0, 0, 1.0])) for p in P4])
        for yy in (0.18, 0.5, 0.82):             # Schraubenreihen auf den Bergen, Dichtscheibe
            for k in range(6):
                sx = xa + k * wave + wave * 0.5
                if x0 < sx < x1 and y0 < yy < y1 and not in_win(sx, yy) and not any_in(list(blobs) + list(extra), sx, yy):
                    zt = zf(sx); m.tube(D["SCHR"], (sx, yy, zt - 0.001), (sx, yy, zt + 0.003), 0.0105, segs=12, col=False); m.tube(D["SCHR"], (sx, yy, zt + 0.003), (sx, yy, zt + 0.0075), 0.0055, segs=6, col=False)
    # Ueberlappungsstoss (Falz) mit doppelter Schraubenreihe, Randprofile
    if not horiz:
        for yy in (0.3, 0.7):
            pass
    if not horiz: fbox(m, dict(a=D["PL"][2]), -0.008, 0.008, y0, y1, zb - 0.004, zb + 0.012, col=False)      # Ueberlappungsstoss (Falzabdeckung)
    if y0 <= 0.0: fbox(m, dict(a=D["PL"][0]), -0.5, 0.5, 0.0, 0.016, zb - 0.002, zb + dep + 0.004, col=False)
    if y1 >= 1.0: fbox(m, dict(a=D["PL"][1]), -0.5, 0.5, 0.984, 1.0, zb - 0.002, zb + dep + 0.004, col=False)
    # aufgebogene, ausgefranste Blechlappen am Rand der Loecher (nach aussen/innen gebogen)
    for bi, b in enumerate(blobs):
        for t in range(7):
            th = rng.random() * 6.28; dx, dy = math.cos(th), math.sin(th)
            px = b.c[0] + dx * b.r[0] * 1.05; py = b.c[1] + dy * b.r[1] * 1.05
            if not (x0 < px < x1 and y0 < py < y1) or in_win(px, py) or any_in(list(blobs) + list(extra), px, py): continue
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
def schutt_block(art, form, zust):
    """Schutt-/Truemmerhaufen am Wandfuss (klein/mittel/gross), je Material aus echten Bruchstuecken. Pivot unten Mitte, Kollision eine Huellbox."""
    name = f"ls_block_wandset_{art}_{form}_1x1" + ("" if zust == "heil" else "_" + zust)
    rng = np.random.default_rng(zlib.crc32(name.encode()) & 0xFFFFFFF)
    D = P.defs("beton" if art == "stahlbeton" else art, zust); m = Mesh(); v = "verwittert" if zust != "heil" else "heil"
    W, H, N = {"schutt_klein": (0.5, 0.22, 16), "schutt_mittel": (0.8, 0.42, 36), "schutt_gross": (1.0, 0.7, 70)}[form]
    if art == "klinker":
        boxes = C.ziegel_crops("Bricks097", n=12, fenster=(60, 20)); tints = [None, (190, 86, 58), (124, 74, 56), (88, 56, 50), (168, 104, 78)]
        mats = [C.crop_mat("Bricks097", boxes[k % len(boxes)], "ls_klinker2_%d_%s" % (k, v), 0.24, tint=t, zust=v) for k, t in enumerate(tints)]
        staub = C.flach((112, 100, 92), "ls_ziegelstaub", 0.97)
    elif art == "holz":
        mats = [P.defs("holz", zust)["M"][k] for k in range(5)]; staub = C.flach((60, 48, 38), "ls_holzstaub", 0.9)
    else:
        mats = [P.wb_mat(v if v != "heil" else "verwittert", k, dach=True) for k in range(3)]; staub = C.flach((70, 66, 62), "ls_blechstaub", 0.9)
    Rr = W * 0.5; ph = rng.random(4) * 6.28
    def hf(x, z):
        r = math.hypot(x, z) / Rr
        if r >= 1.0: return 0.0
        return H * 0.55 * (1 - r) ** 1.6 * (0.85 + 0.15 * math.sin(3 * x / Rr + ph[0]) * math.cos(2.5 * z / Rr + ph[1]))
    G = 14
    for i in range(G):
        for j in range(G):
            xs = [(-1 + 2 * (i + di) / G) * Rr for di in (0, 1)]; zs = [(-1 + 2 * (j + dj) / G) * Rr for dj in (0, 1)]
            if min(math.hypot(x, z) for x in xs for z in zs) > Rr: continue
            q = [np.array([xs[a_], hf(xs[a_], zs[b_]), zs[b_]]) for a_, b_ in ((0, 0), (1, 0), (1, 1), (0, 1))]
            m.quad(staub, *q, hint=np.array([0, 1.0, 0]))
    for k in range(N):
        r = (rng.random() ** 0.9) * W * 0.46; th = rng.random() * 6.28; cx, cz = math.cos(th) * r, math.sin(th) * r
        hh = hf(cx, cz); y = max(0.0, hh - 0.012)
        mt = mats[int(rng.integers(len(mats)))]; mk = m.mark()
        if art == "klinker":
            L = BRICK_L * (1.0 if rng.random() < 0.35 else 0.3 + 0.5 * rng.random()); w = 0.115 * (0.8 + 0.3 * rng.random()); hgt = 0.071
            m.box(mt, -L / 2, L / 2, 0, hgt, -w / 2, w / 2, ch=0.003, col=False)
        elif art == "holz":
            L = 0.25 + 0.55 * rng.random() * (W / 1.0); m.box(mt, -L / 2, L / 2, 0, 0.018 + 0.01 * rng.random(), -0.06, 0.06, ch=0.0015, col=False)
            m.box(mt, L / 2, L / 2 + 0.02 + 0.04 * rng.random(), 0.002, 0.012, -0.03, 0.03, ch=0.001, col=False)       # Splitterende
        else:
            L = 0.3 + 0.5 * rng.random() * W; m.quad(mt, (-L / 2, 0.0, -0.2), (L / 2, 0.0, -0.2), (L / 2, 0.0, 0.2), (-L / 2, 0.0, 0.2), hint=np.array([0, 1.0, 0])); m.quad(mt, (-L / 2, 0.0, -0.2), (L / 2, 0.0, -0.2), (L / 2, 0.0, 0.2), (-L / 2, 0.0, 0.2), hint=np.array([0, -1.0, 0]))
            m.box(D["PF"] if "PF" in D else staub, -L / 2, L / 2, 0.0, 0.012, -0.02, 0.02, ch=0.0, col=False)
        R = p2.rot_y(rng.random() * 6.28)
        if rng.random() < 0.6: R = R @ p2.rot_z((rng.random() - 0.5) * 1.1)
        m.xform(mk, R, (cx, y, cz))
    m.cols.append(("box", (-W * 0.45, W * 0.45, 0.0, H * 0.8, -W * 0.45, W * 0.45)))
    P.fertig(name, m)


def prism(m, mt, f, z0, z1):
    """Prisma: Polygon f (4 Punkte, XY) extrudiert von z0 bis z1."""
    P_ = lambda i, z: np.array([f[i][0], f[i][1], z])
    m.quad(mt, P_(0, z1), P_(1, z1), P_(2, z1), P_(3, z1), hint=np.array([0, 0, 1.0])); m.quad(mt, P_(0, z0), P_(1, z0), P_(2, z0), P_(3, z0), hint=np.array([0, 0, -1.0]))
    for i in range(4):
        j = (i + 1) % 4; dx = f[j][0] - f[i][0]; dy = f[j][1] - f[i][1]
        m.quad(mt, P_(i, z0), P_(j, z0), P_(j, z1), P_(i, z1), hint=np.array([dy, -dx, 0.0]))


def poly_area(p):
    return abs(sum(p[i][0] * p[(i + 1) % len(p)][1] - p[(i + 1) % len(p)][0] * p[i][1] for i in range(len(p)))) / 2


def clip_poly(p, xa, xb, ya=0.0, yb=1.0):
    """Sutherland-Hodgman gegen das Rechteck [xa,xb] x [ya,yb]."""
    def cl(pts, inside, inter):
        out = []
        for i in range(len(pts)):
            a, b = pts[i], pts[(i + 1) % len(pts)]
            if inside(a):
                out.append(a)
                if not inside(b): out.append(inter(a, b))
            elif inside(b): out.append(inter(a, b))
        return out
    ix = lambda c: (lambda a, b: (c, a[1] + (b[1] - a[1]) * (c - a[0]) / (b[0] - a[0])))
    iy = lambda c: (lambda a, b: (a[0] + (b[0] - a[0]) * (c - a[1]) / (b[1] - a[1]), c))
    for ins, it in ((lambda q: q[0] >= xa - 1e-9, ix(xa)), (lambda q: q[0] <= xb + 1e-9, ix(xb)), (lambda q: q[1] >= ya - 1e-9, iy(ya)), (lambda q: q[1] <= yb + 1e-9, iy(yb))):
        if not p: return []
        p = cl(p, ins, it)
    return p


def prism_n(m, mt, f, z0, z1, ch=0.0, col=True):
    """Prisma aus beliebigem konvexem Polygon f (XY), extrudiert in z."""
    if len(f) < 3: return
    P_ = lambda i, z: np.array([f[i][0], f[i][1], z])
    m.poly(mt, [P_(i, z1) for i in range(len(f))], hint=np.array([0, 0, 1.0])); m.poly(mt, [P_(i, z0) for i in range(len(f))], hint=np.array([0, 0, -1.0]))
    cx = sum(q[0] for q in f) / len(f); cy = sum(q[1] for q in f) / len(f)
    for i in range(len(f)):
        j = (i + 1) % len(f)
        m.quad(mt, P_(i, z0), P_(j, z0), P_(j, z1), P_(i, z1), hint=np.array([(f[i][0] + f[j][0]) / 2 - cx, (f[i][1] + f[j][1]) / 2 - cy, 0.0]))
    if col:
        xs = [q[0] for q in f]; ys = [q[1] for q in f]; m.cols.append(("box", (min(xs), max(xs), min(ys), max(ys), z0, z1)))


GIE = [False]; FORM = [""]; ECK = [False]
VAR = [""]      # Geometrie-Variante (Lord 15.12.: je Familie 4-5 Varianten): "", "_v2", "_v3", "_v4"


FENSTER_MODE = [None]; FENSTER_HOOK = [None]; EXTRA_RUN = []


def block(art, form, zust):
    ENDK[0] = art == "klinker" and form in ("ende", "stirn")
    ZS2[0] = art == "klinker" and form in ("stirn", "ecke", "krone_ecke")
    NOSCH[0] = form.startswith(("krone", "halb_", "viertel_"))
    if form.startswith("schutt_"): return schutt_block(art, form, zust)
    name = f"ls_block_wandset_{art}_{form}{VAR[0]}_1x1" + ("" if zust == "heil" else "_" + zust)
    if form == "fenster" and FENSTER_MODE[0]:      # Fenster-in-Wand-Block: Laibung/Sturz/Bruestung = Wandmaterial, nur Rahmen+Fluegel sind Holz/PVC (Koordinator 16.12.)
        _mat, _stil, _gz = FENSTER_MODE[0]; name = f"ls_block_wandset_{art}_fenster_{_mat}_{_stil}_1x1" + ("" if _gz == "heil" else "_" + _gz)
    rng = np.random.default_rng(zlib.crc32(name.encode()) & 0xFFFFFFF)
    D = P.defs("beton" if art == "stahlbeton" else art, zust); m = Mesh(); v = "verwittert" if zust != "heil" else "heil"
    # Materialien fuer Querschnitt/Innen/Hintergrund
    if art == "klinker":
        D["SCHNITT"] = C.mat("Bricks097", 1.333, v, (150, 84, 62), name="ls_ziegelwand_" + v, strength=0.6); D["KRONE"] = C.mat("Concrete034", 1.0, v, (150, 146, 138), name="ls_mauerabdeckung_" + v, strength=0.6)
        D["INNEN"] = C.mat("Plaster001", 2.0, v, (214, 210, 200), name="ls_innenputz_" + v, strength=0.5)
        D["HINTER"] = D["SCHNITT"]                      # Recess-Boden = echtes Mauerwerk (Ziegel + Moertel) statt Platte
        pool = _steinpool(); boxes = [e[1] for e in pool][:6]
        sel = [pool[k] for k in rng.permutation(len(pool))[:24]]        # je Block 24 aus >= 30 fleckenfreien Einzelsteinen (GLB-Groesse)
        D["M"] = [C.crop_mat("Bricks097", bx, "ls_klinker2_%s_%s" % (nm_, v), 0.24, tint=tn, zust=v) for nm_, bx, tn, gr in sel]; D["MG"] = [gr for _, _, _, gr in sel]
        nd_ = [e for e in pool if e[3] != "dunkel" and (e[2] is None or sum(e[2]) >= 285)]      # Grenzsteine: feste Zuordnung Lage -> Stein, in ALLEN Bloecken gleich (Koordinator 16.12.: Steinmix je Block ist zufaellig, Grenzstein nicht)
        D["GR"] = [C.crop_mat("Bricks097", nd_[(k * 7 + 3) % len(nd_)][1], "ls_klinker2_%s_%s" % (nd_[(k * 7 + 3) % len(nd_)][0], v), 0.24, tint=nd_[(k * 7 + 3) % len(nd_)][2], zust=v) for k in range(12)]
        D["KERN"] = C.mat("Concrete034", 0.5, v, (116, 108, 96) if v == "heil" else (130, 122, 106), name="ls_moertel_pbr_" + v, rough_add=0.2, strength=0.7)     # eigenes PBR-Moertelmaterial: Korn, Farbstreuung, Schmutz (Bild-QS 15.12.)
        D["MD"] = [C.crop_mat("Bricks097", boxes[k % len(boxes)], "ls_klinker_dreck_%d_%s" % (k, v), 0.24, tint=t, zust="verwittert") for k, t in enumerate([(104, 66, 52), (82, 60, 52), (96, 72, 60), (70, 56, 50)])]
        for m_, g_ in zip(D["M"], D["MG"]): m_.grp = g_
        for m_ in D["MD"] + D["GR"]: m_.grp = "dunkel" if m_ in D["MD"] else "normal"
        D["SCHMUTZ"] = 0.25 if v == "heil" else 0.75
    elif art in ("beton", "stahlbeton"):
        D["SCHNITT"] = C.mat("Concrete034", 1.0, v, (140, 138, 132), name="ls_ziegelwand_beton_" + v, strength=0.7)       # Bruchflaeche: Beton mit Zuschlag
        D["KRONE"] = C.mat("Concrete034", 1.0, v, (150, 148, 142), name="ls_mauerabdeckung_beton_" + v, strength=0.6)
        D["INNEN"] = C.mat("Concrete034", 2.0, v, (156, 154, 148), name="ls_innenputz_beton_" + v, strength=0.5)
        D["HINTER"] = D["SCHNITT"]; D["KERN"] = D["P"]                                                                       # Vorderflaeche = Schalungsbeton (Textur)
        D["BEW"] = C.flach((92, 58, 40), "ls_bewehrung_rost", 0.75, 0.55); D["BEWBLANK"] = C.flach((110, 108, 106), "ls_bewehrung_blank", 0.45, 0.9)
    elif art == "holz":
        D["SCHNITT"] = D["M"][2]; D["INNEN"] = D["M"][4]; D["HINTER"] = D["KERN"]; D["ROSTNAGEL"] = C.flach((96, 56, 34), "ls_nagelrost", 0.9)
    else:
        D["SCHNITT"] = P.wb_mat(v, 1, dach=True); D["INNEN"] = C.flach((150, 154, 158), "ls_innenblech", 0.5, 1.0); D["HINTER"] = D["KERN"]; D["PF"] = C.flach((120, 124, 128), "ls_pfette", 0.55, 1.0)
        D["KERN"] = C.flach((44, 46, 50), "ls_unterkonstr2", 0.7, 0.6)
    WIN_ON[0] = (form == "fenster"); GIE[0] = form.startswith("giebel_"); FORM[0] = form
    REG[0] = REGIONEN.get(form, (-0.5, 0.5, 0.0, 1.0))
    sock = form == "sockel"; y0 = max(0.25 if sock else 0.0, REG[0][2]); y1 = min(0.94 if form == "ende" else 1.0, REG[0][3])
    if form.startswith("bruch_"):
        pr = form.split("_"); bn = np.random.default_rng(zlib.crc32(form.encode()) & 0xFFFFFFF)
        if pr[1] == "o":       # Oberkante: linear von Randhoehe a (links) nach b (rechts) mit Zacken; Randhoehen exakt an den Blockgrenzen
            a_, b_ = int(pr[2]) / 100.0, int(pr[3]) / 100.0; nodes = [(-0.5 + 0.2 * k, 0) for k in range(6)]
            jag = [0.0] + [(bn.random() - 0.5) * 0.26 for _ in range(4)] + [0.0]
            prof = lambda x, a_=a_, b_=b_, jag=jag: float(np.interp(x, [-0.5 + 0.2 * k for k in range(6)], [a_ + (b_ - a_) * (k / 5.0) + jag[k] for k in range(6)]))
            SHAPE[0] = lambda x, y, prof=prof: y > prof(x) + 1e-6
        elif pr[1] == "u":     # Unterkante: haengendes Restmauerwerk, Tiefe a (links) -> b (rechts), Zacken
            a_, b_ = int(pr[2]) / 100.0, int(pr[3]) / 100.0
            jag = [0.0] + [(bn.random() - 0.5) * 0.24 for _ in range(4)] + [0.0]
            prof = lambda x, a_=a_, b_=b_, jag=jag: 1.0 - float(np.interp(x, [-0.5 + 0.2 * k for k in range(6)], [a_ + (b_ - a_) * (k / 5.0) + jag[k] for k in range(6)]))
            SHAPE[0] = lambda x, y, prof=prof: y < prof(x) - 1e-6
        else:                  # Seitenkante: massiv auf der einen Seite, ausgebrochene Kante nach aussen
            a_, b_ = int(pr[3]) / 100.0, int(pr[4]) / 100.0; jag = [0.0] + [(bn.random() - 0.5) * 0.24 for _ in range(4)] + [0.0]
            prof = lambda y, a_=a_, b_=b_, jag=jag: float(np.interp(y, [0.2 * k for k in range(6)], [a_ + (b_ - a_) * (k / 5.0) + jag[k] for k in range(6)]))
            if pr[2] == "l": SHAPE[0] = lambda x, y, prof=prof: x < -0.5 + prof(y) - 1e-6
            else: SHAPE[0] = lambda x, y, prof=prof: x > 0.5 - prof(y) + 1e-6
    else:
        SHAPE[0] = {"giebel_rechts": lambda x, y: y > (x + 0.5) - 0.055, "giebel_links": lambda x, y: y > (0.5 - x) - 0.055, "giebel_spitze": lambda x, y: y > (0.5 - abs(x)) - 0.055}.get(form)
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
    if art == "klinker" and zust in ("beschaedigt", "zerstoert") and blobs:        # Lord 15.12. 22:20: Loecher zu ordentlich -> unregelmaessige Lappen, Steinzaehne, einzelne fehlende/stehende Steine am Rand
        for _ in range(3 if zust == "zerstoert" else 1):
            b0 = blobs[0] if blobs else None
            if b0 is None: break
            a_ = rng.random() * 6.28; rr_ = 0.6 + 0.5 * rng.random()
            blobs.append(Blob(b0.c[0] + math.cos(a_) * b0.r[0] * rr_, b0.c[1] + math.sin(a_) * b0.r[1] * rr_, b0.r[0] * (0.25 + 0.3 * rng.random()), b0.r[1] * (0.25 + 0.3 * rng.random()), rng))
        _bl = list(blobs); _seed = int(rng.integers(1 << 30))
        def _fmin(x, y): return min(b.f(x, y) for b in _bl)
        def _rag(x, y):
            f = _fmin(x, y)
            if f < 0.82: return True
            if f > 1.32: return False
            h = zlib.crc32(("%d_%d_%d" % (_seed, math.floor(x / 0.125 + 0.5), math.floor(y * 12))).encode()) / 4294967295.0
            return h < (1.32 - f) / 0.5 * 0.85
        remF = lambda x, y: _rag(x, y) or in_win(x, y) or outside(x, y)
    else:
        remF = lambda x, y: any_in(blobs, x, y) or in_win(x, y) or outside(x, y)
    remT = lambda x, y: in_win(x, y) or any_in(thr, x, y) or outside(x, y)
    # --- Kern (Optik + Kollision) ---
    if art == "klinker":
        kern(m, D, art, y1, remF, remT, True, form)
        klinker_relief(m, D, rng, remF, remT, y0, y1)
        if zust in ("beschaedigt", "zerstoert") and form in ("voll", "sockel", "ende", "krone", "stirn") and y0 <= 0.0: schutt(m, D, rng, blobs[:1], n=7)
        if form != "ecke" or True: pass
    elif art in ("beton", "stahlbeton"):
        kern(m, D, "klinker", y1, remF, remT, True, form, zf=0.5)      # Sichtflaeche buendig in der Blockflaeche (sonst 1-cm-Stufe zum Sturz/Fenster: Haarschatten)
        beton_relief(m, D, rng, remF, remT, blobs, y0, y1, zust, art == "stahlbeton")
    elif art == "holz":
        kern_h(m, D, art, y1, remF, remT, form)
        holz_relief(m, D, rng, remF, remT, y0, y1, zust, blobs)
    else:
        kern_h(m, D, art, y1, remF, remT, form)
        wb_relief(m, D, rng, blobs, y0, y1, zust, horiz=HORIZ, extra=[Outside()] if SHAPE[0] else [])
    # --- Sockel, Abschluss, Fenster ---
    if sock:
        m.box(D["KERN"] if art != "klinker" else D["SOCKELM"], -0.5, 0.5, 0.0, 0.25, ZC - 0.002, 0.502, ch=0.0, col=False) if False else m.box(C.mat("Concrete034", 2.0, v, (140, 136, 128), name="ls_sockel_" + v, strength=0.6), -0.5, 0.5, 0.0, 0.25, ZC - 0.002, 0.502, ch=0.002, col=False)
    if form == "ende":
        m.box(D["ZINK"], -0.5, 0.5, 0.94, 1.0, -0.5, 0.51, ch=0.004, col=False); m.box(D["ZINK"], -0.5, 0.5, 0.94, 0.955, 0.5, 0.515, ch=0.002, col=False)
    if form == "fenster":
        x0, x1, w0, w1 = FEN; lb = D["SCHNITT"] if art != "klinker" else D["KERN"]
        sims = D["ZINK"] if art in ("holz", "wellblech") else D["KERN"]
        if zust != "zerstoert":
            if w0 > 0.1: m.box(sims, x0 - 0.05, x1 + 0.05, w0 - 0.045, w0 - 0.002, 0.44, 0.545, ch=0.006, col=False)
            if art == "klinker" and w1 < 0.9:
                for k in range(6):
                    bx0 = x0 - 0.04 + k * ((x1 - x0 + 0.08) / 6); m.box(D["M"][k % len(D["M"])], bx0 + 0.003, bx0 + (x1 - x0 + 0.08) / 6 - 0.003, w1, w1 + 0.1, ZC - 0.005, 0.502, ch=0.003, col=False)
        else:   # Rahmen ausgerissen: Fensterbank abgebrochen, Rahmenreste schief
            mk = m.mark(); m.box(sims, x0 - 0.05, x1 * 0.2, w0 - 0.045, w0 - 0.002, 0.44, 0.545, ch=0.006, col=False)
            m.xform(mk, p2.rot_z(-0.12), (0.0, 0.03, 0.0))
    if form == "fenster" and FENSTER_HOOK[0]: FENSTER_HOOK[0](m, D, art, zust, name, rng)
    if form in ("ecke", "krone_ecke") or ENDK[0]:
        mk = m.mark(); rng2 = np.random.default_rng(zlib.crc32((name + "x").encode()) & 0xFFFFFFF)
        if art == "klinker":
            ECK[0] = True; klinker_relief(m, D, rng2, lambda x, y: False, lambda x, y: False, 0.0, 1.0); ECK[0] = False
        elif art == "holz": holz_relief(m, D, rng2, lambda x, y: False, lambda x, y: False, 0.0, 1.0, zust, [])
        elif art in ("beton", "stahlbeton"): beton_relief(m, D, rng2, lambda x, y: False, lambda x, y: False, [], 0.0, 1.0, zust, False)
        else: wb_ecke_winkel(m, D, zust)
        if art != "wellblech": m.xform(mk, p2.rot_y(math.pi / 2), (0.0, 0.0, 0.0))
        if ZS2[0]:          # freies Wandende: auch die Gegenseite (-X) bekommt Verband aus Koepfen/Laeufern
            mk = m.mark(); rng3 = np.random.default_rng(zlib.crc32((name + "y").encode()) & 0xFFFFFFF)
            ECK[0] = True; klinker_relief(m, D, rng3, lambda x, y: False, lambda x, y: False, 0.0, 1.0); ECK[0] = False
            m.xform(mk, p2.rot_y(-math.pi / 2), (0.0, 0.0, 0.0))
        elif False: pass
    # Ortgang: Rollschicht aus hochkant gestellten Ziegeln (Klinker) bzw. Abdeckplatten mit Stossfugen (andere), ueber Mauerstufen
    if form.startswith("giebel_"):
        t = 0.34; tp = t / math.sqrt(2)
        if form == "giebel_rechts": sl = [((-0.5, 0.0), (1, 1), (1, -1), 1.4143, -0.5, 0.5)]
        elif form == "giebel_links": sl = [((0.5, 0.0), (-1, 1), (-1, -1), 1.4143, -0.5, 0.5)]
        else: sl = [((-0.5, 0.0), (1, 1), (1, -1), 0.7072, -0.5, 0.0), ((0.5, 0.0), (-1, 1), (-1, -1), 0.7072, 0.0, 0.5)]
        k2 = 1 / math.sqrt(2)
        for (O, sv, iv, L, xa, xb) in sl:
            base = clip_poly([(O[0], O[1]), (O[0] + sv[0] * k2 * L, O[1] + sv[1] * k2 * L), (O[0] + sv[0] * k2 * L + iv[0] * k2 * tp, O[1] + sv[1] * k2 * L + iv[1] * k2 * tp), (O[0] + iv[0] * k2 * tp, O[1] + iv[1] * k2 * tp)], xa, xb)
            prism_n(m, D["KERN"], base, -0.5, 0.5, col=True)
            pitch = 0.085 if art == "klinker" else 0.5; wd = pitch - 0.011; a_ = 0.0
            while a_ < L - 0.02:
                a1 = min(a_ + wd, L)
                rect = [(O[0] + sv[0] * k2 * q + iv[0] * k2 * d, O[1] + sv[1] * k2 * q + iv[1] * k2 * d) for (q, d) in ((a_, -0.004), (a1, -0.004), (a1, tp), (a_, tp))]
                pg = clip_poly(rect, xa, xb)
                if pg and poly_area(pg) > 0.0015:
                    mt = D["M"][int(rng.integers(len(D["M"])))] if art == "klinker" and D.get("M") else (D.get("KRONE") or D["SCHNITT"])
                    prism_n(m, mt, pg, -0.5, 0.512, ch=0.0, col=False)
                a_ += pitch
    # Mauerkrone: Abdeckung mit Ueberstand/Tropfkante vorn (Klinker, flache Oberseite)
    if art == "klinker" and (form in ("krone", "krone_ecke") or form.startswith(("halb_", "viertel_"))) and not form.startswith("bruch"):
        yt = REG[0][3]
        if form == "ecke": pass
        xe = 0.514 if form == "krone_ecke" else 0.5       # Eckkrone: Ueberstand auch an der Stirnseite
        m.box(D["KRONE"], -0.5, xe, yt - 0.03, yt, -0.5, 0.514, ch=0.007, col=False)
        m.box(D["KERN"], -0.5, xe - 0.01, yt - 0.034, yt - 0.03, -0.5, 0.49, ch=0.0, col=False)
    P.fertig(name, m)


def kern_h(m, D, art, y1, remF, remT, form):
    """Holz/Wellblech: Basis-Kern (nur bis RZ) mit Durchbruch; Optik der Front liegt im Relief."""
    if art == 'wellblech': kern(m, D, art, y1, remF, remT, True, form, zf=0.452)
    else: kern(m, D, art, y1, remF, remT, False, form)


def main():
    glbbau.ATLAS["var"] = any(a in ("beton", "stahlbeton") for a in sys.argv[1:])
    if os.environ.get("LS_ATLAS", "1") == "1":
        glbbau.ATLAS["modus"] = "sammeln"; _main_lauf(); P.LOG.clear(); _RECENT.clear(); glbbau.ATLAS["modus"] = "nutzen"
    _main_lauf()


def _main_lauf():
    arten = [a for a in sys.argv[1:] if a in ("klinker", "holz", "wellblech", "beton", "stahlbeton")] or ["klinker", "holz", "wellblech"]
    for art in arten:
        for form in FORMEN + (["stirn"] if art == "klinker" else []):
            for z in P.ZUST: block(art, form, z)
        if os.environ.get("LS_VARIANTEN", "1") == "1":
            for v in ("_v2", "_v3", "_v4"):
                VAR[0] = v
                for form in FORMEN + (["stirn"] if art == "klinker" else []):
                    for z in P.ZUST: block(art, form, z)
            VAR[0] = ""
        for form in TEILE:
            for z in P.ZUST: block(art, form, z)
        for fn in EXTRA_RUN: fn(art)
        for form in BRUCH + SCHUTT:
            for z in ("verwittert", "beschaedigt", "zerstoert"): block(art, form, z)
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
