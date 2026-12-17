"""P41 Holzzaeune als eigene Bloecke (Block-Bauer 2, 16.12.; Audit alte Bloecke: Holzzaun 7,5 als Muster, Zustaende/Varianten fehlen;
Lord-Regel 07:05 drei Lagen, S-Anschluss Ecken geschlossen, 14:07 zerstoert bleibt in der Zelle; Master v19 Kap. 04c/04d, S23).
Arten: latten_natur / latten_weiss (Staketenzaun, Latten 70 mm mit Spitze, Luecke 45 mm), jaeger_natur (Jaegerzaun, gekreuzte Latten),
       bretter_sicht / bretter_dunkel (Sichtschutz, Bretter 140 mm dicht, Abdeckleiste).
Holz: Poly Haven CC0 weathered_planks; jede Latte/jedes Brett zeigt genau ein Scan-Brett (Bau an der Scan-Stelle, dann verschoben, wie p39),
waagerechte/schraege Teile mit Laengsmaserung (p39.balken). Pfosten 90x90 mit Abdeckbrett.
Formen: gerade/ende/ecke 1x1 (H 0,95) und 1x2 (H 1,80), tor_1x1, tor_1x2 (Gartentor, Z-Strebe). Ecke bei x = z = z_lage (wie p31/p35/p40).
Lagen: mitte 0, vorn +0,44, hinten -0,44. Zustaende heil, _verwittert, _beschaedigt (Latten fehlen/gebrochen), _zerstoert (umgedrueckt,
schief zur Zellmitte, viele Latten fehlen; Tor: oberes Band ausgerissen, verkantet). Holz verbiegt sich nicht -> keine Beulen.
IDs: ls_block_zaun_holz_<art>_<form>_<lage>[_zustand]
Aufruf: python p41_zaun_holz.py <ausgabe> [arten] [formen] [lagen] [zustaende]"""
import zlib, os, sys, math, json
import numpy as np
from glbbau import write_glb as _write_glb
from glbbau import Mesh, write_glb
import phmat as PH
from p39_fluegeltor_holz import balken, FUGE_U, KACHEL

OUT = sys.argv[1] if len(sys.argv) > 1 else "/tmp/p41"
def _arg(i, alle): return sys.argv[i].split(",") if len(sys.argv) > i and sys.argv[i] else alle

ARTEN = {"latten_natur": ("latten", None), "latten_weiss": ("latten", (226, 222, 210)), "jaeger_natur": ("jaeger", None),
         "bretter_sicht": ("bretter", None), "bretter_dunkel": ("bretter", (74, 54, 40))}
FORMEN = {"gerade_1x1": (1, 1), "ende_1x1": (1, 1), "ecke_1x1": (1, 1), "gerade_1x2": (1, 2), "ende_1x2": (1, 2), "ecke_1x2": (1, 2),
          "tor_1x1": (1, 1), "tor_1x2": (1, 2)}
LAGEN = {"mitte": 0.0, "vorn": 0.427, "hinten": -0.427}     # Pfosten und Halter buendig, Ueberstand <= 0,02 m
ZUSTAENDE = ["heil", "verwittert", "beschaedigt", "zerstoert"]
PFB = 0.09


def mats(art, zust):
    verw = zust != "heil"; typ, t = ARTEN[art]; sfx = "_alt" if verw else ""
    if t is None:
        holz = PH.mat("weathered_planks", KACHEL, name="ls_zaun_holz_natur%s" % sfx, n=1024, metal=0.0, dunkel=1.2 if not verw else 1.05)
    else:
        holz = PH.mat("weathered_planks", KACHEL, name="ls_zaun_holz_%s%s" % (art, sfx), n=1024, metal=0.0,
                      tint=t if not verw else tuple(int(c * 0.72 + 110 * 0.28) for c in t), flach=0.3 if not verw else 0.05, rough_add=0.05)
    pf = PH.mat("weathered_planks", KACHEL, name="ls_zaun_pfosten%s" % sfx, n=512, metal=0.0, dunkel=1.0 if not verw else 0.85) if t is None or t[0] < 150 else holz
    eisen = PH.mat("rusty_metal_02", 1.0, name="ls_tor_bandeisen%s" % sfx, tint=(40, 38, 36), flach=0.5 if not verw else 0.2, n=256, metal=0.5, rough_add=0.2,
                   rost_von="rust_coarse_01" if verw else None, rost=0.3, rost_fein=3, rost_ton=0.7)
    return dict(holz=holz, pf=pf, eisen=eisen, typ=typ)


def latte(M, mat, x0, x1, y0, y1, z0, z1, slot, spitze=0.0, bruch=None, rng=None):
    """Senkrechte Latte an der Scan-Stelle ihres Brettes gebaut, dann verschoben; optional Spitze (Dreieck oben) und Bruch (fehlt ab y)."""
    u0 = (FUGE_U + (slot % 9) / 9.0) * KACHEL + 0.012 + rng.uniform(0, max(0.0, 2.0 / 9 - 0.03 - (x1 - x0)))
    dx = u0 - x0; mk = M.mark()
    if bruch is not None:          # abgebrochen: Latte endet zackig bei bruch
        y1 = bruch; spitze = 0.0
    if y1 - y0 > 0.03:
        M.box(mat, x0 + dx, x1 + dx, y0, y1, z0, z1, ch=0.002, col=False)
    if spitze > 0:
        xm = (x0 + x1) / 2 + dx; a, b = x0 + dx, x1 + dx
        for z, s in ((z1, 1), (z0, -1)):
            M.tri(mat, (a, y1, z), (b, y1, z), (xm, y1 + spitze, z), hint=np.array([0, 0, s]))
        for (p, q) in (((a, y1), (xm, y1 + spitze)), ((xm, y1 + spitze), (b, y1))):
            n = np.array([q[1] - p[1], -(q[0] - p[0]), 0.0])
            if n[1] < 0: n = -n
            M.quad(mat, (p[0], p[1], z0), (q[0], q[1], z0), (q[0], q[1], z1), (p[0], p[1], z1), hint=n)
    elif bruch is not None and rng is not None:
        n = 3; w_ = (x1 - x0) / n
        for k in range(n):
            hh = rng.uniform(0.01, 0.06)
            M.box(mat, x0 + dx + k * w_, x0 + dx + (k + 1) * w_, y1, y1 + hh, z0, z1, ch=0.001, col=False)
    M.xform(mk, None, (-dx, 0.0, 0.0))


def lokal(M, R, t, fn):
    mk = M.mark(); fn(); M.xform(mk, np.asarray(R, float), tuple(t))


def pfosten(M, m, x, H, rng):
    latte(M, m["pf"], x - PFB / 2, x + PFB / 2, -0.02, H + 0.04, -PFB / 2, PFB / 2, int(rng.integers(0, 9)), rng=rng)
    M.box(m["pf"], x - PFB / 2 - 0.012, x + PFB / 2 + 0.012, H + 0.04, H + 0.062, -PFB / 2 - 0.012, PFB / 2 + 0.012, ch=0.003, col=False)


def feld(M, m, x0, x1, H, rng, fehlt=0.0):
    """Feld zwischen Pfostenmitten x0..x1 in Feldkoordinaten (Latten aussen z > 0, Riegel innen z < 0)."""
    typ = m["typ"]; xa, xb = x0 + PFB / 2, x1 - PFB / 2
    ry = [0.18, H - 0.2] if H < 1.2 else [0.2, H / 2 + 0.05, H - 0.22]
    for y in ry:                                                     # Riegel 45x70 zwischen den Pfosten
        balken(M, m["holz"], (xa + xb) / 2, y, xb - xa + 0.002, 0.07, -0.045, 0.0, 0.0, int(rng.integers(0, 9)))
    if typ == "latten":
        n = max(1, int((xb - xa + 0.045) / 0.115)); bw = 0.07; gap = (xb - xa - n * bw) / n
        for k in range(n):
            xl = xa + gap / 2 + k * (bw + gap)
            br = rng.uniform(0.25, 0.7) * H if rng.random() < fehlt else None
            if br is not None and rng.random() < 0.4: continue        # Latte fehlt ganz
            latte(M, m["holz"], xl, xl + bw, 0.05, H - 0.05, 0.0, 0.02, int(rng.integers(0, 9)), spitze=0.05, bruch=br, rng=rng)
    elif typ == "bretter":
        n = max(1, int(round((xb - xa) / 0.145))); bw = (xb - xa) / n
        for k in range(n):
            xl = xa + k * bw
            br = rng.uniform(0.2, 0.6) * H if rng.random() < fehlt else None
            if br is not None and rng.random() < 0.4: continue
            latte(M, m["holz"], xl + 0.004, xl + bw - 0.004, 0.04, H, 0.0, 0.022, int(rng.integers(0, 9)), bruch=br, rng=rng)
        if fehlt == 0.0 or rng.random() > 0.5:                       # Abdeckleiste
            balken(M, m["holz"], (xa + xb) / 2, H + 0.012, xb - xa + 0.004, 0.024, -0.03, 0.04, 0.0, int(rng.integers(0, 9)))
    else:                                                            # Jaegerzaun: gekreuzte Latten 45 mm, Teilung 0,2 m, oben/unten Halbriegel
        y0, y1 = 0.1, H - 0.06; Lh = y1 - y0
        for s, z0, z1 in ((1, 0.0, 0.018), (-1, 0.018, 0.036)):
            c = xa - Lh
            while c < xb:
                # Latte von (c, y0) nach (c + Lh, y1) bzw. gespiegelt, auf [xa, xb] beschnitten
                p0 = np.array([c, y0]) if s > 0 else np.array([c + Lh, y0]); p1 = np.array([c + Lh, y1]) if s > 0 else np.array([c, y1])
                d = p1 - p0; ta, tb = (xa - p0[0]) / d[0], (xb - p0[0]) / d[0]
                t0, t1 = max(0.0, min(ta, tb)), min(1.0, max(ta, tb))
                if t1 - t0 > 0.05 and not (rng.random() < fehlt * 0.5):
                    q0, q1 = p0 + d * t0, p0 + d * t1; L = float(np.linalg.norm(q1 - q0)); a = math.atan2(d[1], d[0])
                    balken(M, m["holz"], (q0[0] + q1[0]) / 2, (q0[1] + q1[1]) / 2, L, 0.045, z0, z1, a, int(rng.integers(0, 9)), ch=0.002)
                c += 0.2


def torfluegel(M, m, L, H, sg, rng):
    """Gartentor lokal: Bandachse x = 0, Fluegel nach sg*x: Latten/Bretter auf Riegeln + Z-Strebe, Langbaender, Drueckergarnitur."""
    xa, xb = (0.0, L) if sg > 0 else (-L, 0.0)
    ry = [0.16, H - 0.18]
    for y in ry:
        balken(M, m["holz"], (xa + xb) / 2, y, L - 0.02, 0.09, -0.04, 0.0, 0.0, int(rng.integers(0, 9)))
    ya, yb = ry[0] + 0.045, ry[1] - 0.045; p0x, p1x = (xa + 0.06, xb - 0.06) if sg > 0 else (xb - 0.06, xa + 0.06)
    Ls = math.hypot(p1x - p0x, yb - ya) - 0.04; a = math.atan2(yb - ya, p1x - p0x)
    balken(M, m["holz"], (p0x + p1x) / 2, (ya + yb) / 2, Ls, 0.08, -0.04, 0.0, a, int(rng.integers(0, 9)))
    typ = m["typ"]
    if typ == "bretter":
        n = max(2, int(round(L / 0.145))); bw = L / n
        for k in range(n): latte(M, m["holz"], xa + k * bw + 0.004, xa + (k + 1) * bw - 0.004, 0.06, H, 0.0, 0.022, int(rng.integers(0, 9)), rng=rng)
    else:                    # Staketen auch beim Jaegerzaun-Tor (ueblich)
        n = max(2, int((L + 0.045) / 0.115)); bw = 0.07; gap = (L - n * bw) / n
        for k in range(n):
            xl = xa + gap / 2 + k * (bw + gap)
            latte(M, m["holz"], xl, xl + bw, 0.06, H - 0.05, 0.0, 0.02, int(rng.integers(0, 9)), spitze=0.05, rng=rng)
    for y in ry:             # Langbaender aussen + Rolle
        xe = sg * min(L * 0.7, 0.6)
        M.box(m["eisen"], min(0.0, xe), max(0.0, xe), y - 0.018, y + 0.018, 0.0215, 0.0255, ch=0.001, col=False)
        M.tube(m["eisen"], (0.0, y - 0.04, 0.012), (0.0, y + 0.04, 0.012), 0.011, segs=10, col=False)
    xf = xb - 0.05 if sg > 0 else xa + 0.05; yd = min(0.9, H - 0.3)
    M.box(m["eisen"], xf - 0.02, xf + 0.02, yd - 0.08, yd + 0.05, -0.052, -0.04, ch=0.001, col=False)          # Kastenschloss innen
    for s in (1, -1):
        zz = 0.035 if s > 0 else -0.062
        M.tube(m["eisen"], (xf, yd, zz), (xf, yd, zz + 0.03 * s), 0.007, segs=8, col=False)
        M.tube(m["eisen"], (xf, yd, zz + 0.03 * s), (xf - sg * 0.11, yd, zz + 0.03 * s), 0.007, segs=8, col=False)


def merge(M, B):
    for k, d in B.prims.items():
        if k in M.prims:
            o = len(M.prims[k]["P"])
            for key in ("P", "N", "T", "C", "S"): M.prims[k].setdefault(key, []).extend(d.get(key, []))
            M.prims[k]["I"].extend([i + o for i in d["I"]])
        else: M.prims[k] = d


def bounds(M):
    P_ = np.array([p for d in M.prims.values() for p in d["P"]]); return P_.min(0), P_.max(0)


def write_glb(path, name, M, **kw):
    """Statische beschaedigt/zerstoert-Bloecke in die Zelle einpassen (Vorabpruefung Ueberstand <= 0,02 m, BB1 16.12.)."""
    ex = kw.get("extras") or {}
    if not kw.get("parts") and ex.get("zustand") in ("beschaedigt", "zerstoert"):
        w, h, t = ex["block_masse"]; M.einpassen((-w / 2, -0.02, -t / 2), (w / 2, h, t / 2))
    return _write_glb(path, name, M, **kw)


def baue(art, form, lage, zust, out):
    zf = LAGEN[lage]; w, h = FORMEN[form]; H = 0.95 if h == 1 else 1.8
    nm = "ls_block_zaun_holz_%s_%s_%s%s" % (art, form, lage, "" if zust == "heil" else "_" + zust)
    rng = np.random.default_rng(zlib.crc32(repr((art, form, lage, zust)).encode()))
    m = mats(art, zust); M = Mesh()
    fehlt = {"heil": 0.0, "verwittert": 0.0, "beschaedigt": 0.18, "zerstoert": 0.45}[zust]
    extras = dict(funktion="statisch", form=form, lage=lage, zustand=zust, variante=art, block_masse=[w, h, 1], hoehe_m=H,
                  quellen=["Poly Haven CC0: weathered_planks (Latten je ein Scan-Brett), rusty_metal_02, rust_coarse_01"])
    E = np.eye(3)
    if form.startswith("tor"):
        os.environ["LS_COLNAME"] = "-col"
        for x in (-w / 2 + PFB / 2, w / 2 - PFB / 2):
            lokal(M, E, (0, 0, zf), lambda x=x: pfosten(M, m, x, H, rng))
        M.cols.append(("box", (-w / 2, -w / 2 + PFB, 0.0, float(h), zf - PFB / 2, zf + PFB / 2))); M.cols.append(("box", (w / 2 - PFB, w / 2, 0.0, float(h), zf - PFB / 2, zf + PFB / 2)))
        xh0, xh1 = -w / 2 + PFB + 0.012, w / 2 - PFB - 0.008; L = xh1 - xh0
        auf = -1 if zf >= 0 else 1
        B = Mesh(); torfluegel(B, m, L, H - 0.04, 1, rng)
        B.cols.append(("box", (0.0, L, 0.04, H, -0.04, 0.026)))
        if zust == "zerstoert":
            sack = math.radians(rng.uniform(4, 7)); oa = -auf * math.radians(rng.uniform(8, 15))
            Ry = np.array([[math.cos(oa), 0, math.sin(oa)], [0, 1, 0], [-math.sin(oa), 0, math.cos(oa)]])
            Rz = np.array([[math.cos(-sack), -math.sin(-sack), 0], [math.sin(-sack), math.cos(-sack), 0], [0, 0, 1]])
            mk = ({}, 0); B.xform(mk, Ry @ Rz, (xh0, 0.0, zf))
            lo, hi = bounds(B)
            B.xform(mk, None, (min(0.0, w / 2 - 0.01 - hi[0]) + max(0.0, -w / 2 + 0.01 - lo[0]), max(0.0, -lo[1]), min(0.0, 0.49 - hi[2]) + max(0.0, -0.49 - lo[2])))
            merge(M, B); M.cols.append(("box", (xh0, xh1, 0.0, H, zf - 0.3, zf + 0.3)))
            extras.update(clips=[], zustand_info="oberes Band ausgerissen, Torfluegel abgesackt und verkantet")
            return write_glb(os.path.join(out, nm + ".glb"), nm, M, extras=extras)
        T = 1.4; ks = [0.0, 0.25, 0.5, 0.75, 1.0]
        ang = [auf * -math.radians(100) * (1 - math.cos(math.pi * k)) / 2 for k in ks]
        q = [(0.0, math.sin(a_ / 2), 0.0, math.cos(a_ / 2)) for a_ in ang]
        anims = [dict(name="open", kanaele=[dict(node="blatt", path="rotation", values=q)], times=[k * T for k in ks]),
                 dict(name="close", kanaele=[dict(node="blatt", path="rotation", values=q[::-1])], times=[k * T for k in ks])]
        extras.update(funktion="animiert", clips=["open", "close"], ruhelage="zu", dauer_s=T, oeffnet="drehen", aufschlag="innen" if auf < 0 else "aussen",
                      oeffnung_licht=[round(L - 0.01, 3), round(H - 0.06, 3)])
        return write_glb(os.path.join(out, nm + ".glb"), nm, M, parts={"blatt": B}, part_t={"blatt": [xh0, 0.0, zf]}, anims=anims, extras=extras)
    os.environ["LS_COLNAME"] = "-colonly"
    cols = []
    if not form.startswith("ecke"):
        x0, x1 = -w / 2, w / 2; ende = form.startswith("ende")
        def bau():
            pfosten(M, m, x0 + PFB / 2, H, rng)
            if ende: pfosten(M, m, x1 - PFB / 2, H, rng)
            feld(M, m, x0 + PFB / 2, (x1 - PFB / 2) if ende else (x1 + PFB / 2), H, rng, fehlt)
        lokal(M, E, (0, 0, zf), bau)
        cols.append((x0, x1, zf - 0.05, zf + 0.05))
    else:
        xc = zf
        def bau1():
            pfosten(M, m, xc, H, rng); feld(M, m, -0.5 + PFB / 2, xc, H, rng, fehlt)
        lokal(M, E, (0, 0, zf), bau1)
        Lr = zf + 0.5
        R = np.array([[0, 0, 1], [0, 1, 0], [-1, 0, 0]], float)
        if Lr > 0.1: lokal(M, R, (xc, 0.0, zf), lambda: feld(M, m, 0.0, Lr + PFB / 2, H, rng, fehlt))
        cols.append((-0.5, xc + 0.05, zf - 0.05, zf + 0.05)); cols.append((xc - 0.05, xc + 0.05, -0.5, zf + 0.05))
    for (a, c, z0, z1) in cols: M.cols.append(("box", (a, c, 0.0, float(h), z0, z1)))
    if zust == "zerstoert":
        s = 1 if zf < -0.01 else (-1 if zf > 0.01 else (1 if rng.random() < 0.5 else -1))
        a = 0.0 if form.startswith("ecke") else min(math.radians(rng.uniform(9, 14)), math.asin(min(0.95, (0.47 + abs(zf)) / (H + 0.1))))
        roll = math.radians(rng.uniform(2, 5)) * (1 if rng.random() < 0.5 else -1)
        Rx = np.array([[1, 0, 0], [0, math.cos(a), -s * math.sin(a)], [0, s * math.sin(a), math.cos(a)]])
        Rz = np.array([[math.cos(roll), -math.sin(roll), 0], [math.sin(roll), math.cos(roll), 0], [0, 0, 1]])
        mk = ({k: 0 for k in M.prims}, 0)
        M.xform(mk, None, (0, 0, -zf)); M.xform(mk, Rx @ Rz, (0, 0, zf))
        lo, hi = bounds(M)
        M.xform(mk, None, (min(0.0, w / 2 + 0.05 - hi[0]) + max(0.0, -w / 2 - lo[0]), max(0.0, -lo[1]), min(0.0, 0.5 - hi[2]) + max(0.0, -0.5 - lo[2])))
        if not form.startswith("ecke"): M.cols[:] = [("box", (-w / 2, w / 2, 0.0, h * 0.85, -0.5, 0.5))]
        extras["zustand_info"] = "umgedrueckt, Pfosten am Fuss gebrochen/schief, viele Latten fehlen"
    return write_glb(os.path.join(out, nm + ".glb"), nm, M, extras=extras)


if __name__ == "__main__":
    vs = _arg(2, list(ARTEN)); fs = _arg(3, list(FORMEN)); ls = _arg(4, list(LAGEN)); zs = _arg(5, ZUSTAENDE)
    log = []
    for v in vs:
        for f in fs:
            for l in ls:
                for z in zs:
                    r = baue(v, f, l, z, OUT); log.append(r)
                    print(r["name"], r["dreiecke"], "Dreiecke", round(r["bytes"] / 1e6, 2), "MB", flush=True)
    os.makedirs(OUT, exist_ok=True); json.dump(log, open(os.path.join(OUT, "p41_log.json"), "w"), indent=1)
