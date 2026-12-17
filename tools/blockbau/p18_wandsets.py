#!/usr/bin/env python3
"""P18 Vollblock-Wandsets (Familie 2): Klinker (einzeln geformte Steine mit Fuge), Putz grau/ocker (Zellen, Sockelband, Risse, Abplatzer mit Mauerwerk darunter),
Beton (Schalungstafeln, Ankerloecher, Bewehrung bei Abplatzung), Holz (Stuelpschalung), Fliese (Einzelfliesen mit Fuge), Wellblech (Trapezprofil).
Formen: voll, sockel, ende, ecke, fenster. Zustaende: heil, verwittert, beschaedigt (Fehlstellen, Risse, versetzte Teile), zerstoert (Durchbruch, echte Luecke in der Kollision).
Block = 1 x 1 x 1 m, Aussenseite +Z, Ursprung unten Mitte. Aufruf: python p18_wandsets.py [ausgabeordner] [art ...]"""
import sys, os, math, zlib
import numpy as np
from glbbau import Mesh, write_glb
import p2_ausstattung as p2
import cc0mat as C

OUT = next((a for a in sys.argv[1:] if os.sep in a or "/" in a), r"I:\LordSurvival\_neue_bloecke\welle34_wandsets\glb")
os.makedirs(OUT, exist_ok=True)
ARTEN = [a for a in sys.argv[1:] if a.isalpha() or "_" in a and os.sep not in a and "/" not in a]
LOG = []
FORMEN = ["voll", "sockel", "ende", "ecke", "fenster"]
ZUST = ["heil", "verwittert", "beschaedigt", "zerstoert"]
ZC = 0.49      # Kernflaeche (Fugen/Mauergrund), Reliefschicht liegt davor bis 0.5
WBZ0, WBDEP = 0.462, 0.036    # Wellblech: Tal-Lage und Profiltiefe (Berg bei 0,498 m)
FENSTER = (-0.36, 0.36, 0.16, 0.84)     # Oeffnung x0,x1,y0,y1


def fertig(name, m):
    r = write_glb(os.path.join(OUT, name + ".glb"), name, m); LOG.append(r)
    print(r["name"], r["dreiecke"], "Dreiecke", round(r["bytes"] / 1e6, 2), "MB", flush=True)


def rect_in(x, y, r): return r[0] <= x <= r[2] and r[1] <= y <= r[3]
def hit(b, rects): return any(not (b[2] <= r[0] or b[0] >= r[2] or b[3] <= r[1] or b[1] >= r[3]) for r in rects)



from wbmat import _fbm, wb_mat, _WB


def putz_ausbruch(rng, n, gross):
    """Weiche, unregelmaessige Putz-Ausbrueche (Python, ohne Blender): n Flecken mit Rauschrand (Radius je Winkel durch 3 Harmonische verzogen),
    verschiedene Groesse und Streckung, einzelne Satelliten. Liefert (maske(x, y) -> bool, gross(x, y) -> bool fuer Ausbrueche mit Mauerwerk darunter)."""
    fl = []
    for k in range(n):
        r = 0.05 + 0.17 * rng.random() ** 1.6 if not gross else 0.12 + 0.12 * rng.random()
        fl.append(dict(cx=-0.34 + 0.68 * rng.random(), cy=0.18 + 0.64 * rng.random(), r=r, st=0.55 + 0.9 * rng.random(), a=rng.random() * math.pi,
                       h=[(rng.random() * 0.2, rng.random() * 6.283, 2 + int(rng.integers(0, 3))) for _ in range(3)]))
        if rng.random() < 0.5:        # Satellit: kleiner Fleck neben dem Hauptausbruch
            a = rng.random() * 6.283; f0 = fl[-1]
            fl.append(dict(cx=f0["cx"] + math.cos(a) * f0["r"] * 1.3, cy=f0["cy"] + math.sin(a) * f0["r"] * 1.3, r=0.03 + 0.04 * rng.random(), st=0.8 + 0.5 * rng.random(), a=rng.random() * 3.14,
                           h=[(0.3 * rng.random(), rng.random() * 6.283, 3)]))
    def wert(f, x, y):
        dx, dy = x - f["cx"], y - f["cy"]; ca, sa = math.cos(f["a"]), math.sin(f["a"])
        u, v = (dx * ca + dy * sa), (-dx * sa + dy * ca) * f["st"]; th = math.atan2(v, u)
        rr = f["r"] * (1 + sum(a_ * math.sin(k_ * th + p_) for a_, p_, k_ in f["h"]))
        return math.hypot(u, v) / max(rr, 1e-4)
    def maske(x, y): return any(wert(f, x, y) < 1.0 for f in fl)
    def mauerwerk(x, y): return any(f["r"] >= 0.10 and wert(f, x, y) < 0.92 for f in fl)      # Ziegel nur in groesseren Ausbruechen, mit Rand aus Grundputz
    return maske, mauerwerk


# ---------------- Oberflaechen (lokale Koordinaten: Flaeche +Z bei z=0.5, x -0.5..0.5, y 0..1) ----------------
def klinker(m, M, rng, excl, amp, off0=0.0, x0=-0.5, x1=0.5, y0=0.0, y1=1.0, versetzt=0, rot=False, nur=None):
    pitch = 1.0 / 11; bl = 0.24; gap = 0.0065; bh = pitch - gap
    for i in range(11):
        by0 = i * pitch + gap / 2; by1 = by0 + bh
        off = (0.125 if (i + int(off0 * 100)) % 2 else 0.0)
        x = -0.5 - 0.25 + off
        while x < 0.5:
            bx0 = max(x, -0.5); bx1 = min(x + bl, 0.5); x += bl + gap
            if bx1 - bx0 < 0.04: continue
            b = (bx0, by0, bx1, by1)
            if b[2] <= x0 or b[0] >= x1 or b[3] <= y0 or b[1] >= y1: continue
            if hit(b, excl): continue
            if nur is not None and not nur((b[0] + b[2]) / 2, (b[1] + b[3]) / 2): continue      # nur Steine, deren Mitte im Ausbruch liegt (Putz-Ausbruch, Master 13d)
            dz = amp * rng.random(); mt = M[int(rng.integers(len(M)))]
            ch = 0.003
            m.box(mt, bx0, bx1, by0 + rng.normal(0, 0.0006), by1, ZC - 0.012 + dz * 0.4, 0.5 - 0.002 + dz, ch=ch, col=False)


def zellen(m, mt, excl, x0=-0.5, x1=0.5, y0=0.0, y1=1.0, n=8, z0=0.485, z1=0.5, dz=None, rng=None, maske=None, saum=None):
    c = 1.0 / n
    for i in range(n):
        for j in range(n):
            b = (-0.5 + i * c, j * c, -0.5 + (i + 1) * c, (j + 1) * c)
            if b[2] <= x0 + 1e-6 or b[0] >= x1 - 1e-6 or b[3] <= y0 + 1e-6 or b[1] >= y1 - 1e-6: continue
            if hit(b, excl): continue
            if maske is not None:      # weicher, unregelmaessiger Ausbruch: Zelle faellt weg; Randzellen tragen nur eine duenne, helle Grundputzschicht (Saum)
                cx_, cy_ = (b[0] + b[2]) / 2, (b[1] + b[3]) / 2
                if maske(cx_, cy_): continue
                if saum is not None and any(maske(cx_ + dx * c, cy_ + dy * c) for dx in (-1, 0, 1) for dy in (-1, 0, 1)):
                    m.box(saum, b[0], b[2], b[1], b[3], z0, z0 + 0.5 * (z1 - z0) + 0.0015, ch=0.0, col=False); continue
            m.box(mt, b[0], b[2], b[1], b[3], z0, z1 + (dz * rng.random() if dz else 0), ch=0.0, col=False)


def riss(m, R, rng, x, y, laenge=0.5, ang=1.2, z=0.5):
    """Zickzack-Riss aus schmalen Segmenten (dunkel, 3 mm breit, leicht eingelassen)."""
    px, py = x, y; a = ang
    for k in range(int(laenge / 0.07)):
        a += rng.normal(0, 0.55); L = 0.07 * (0.7 + 0.6 * rng.random()); qx, qy = px + math.cos(a) * L, py + math.sin(a) * L
        if not (-0.49 < qx < 0.49 and 0.02 < qy < 0.98): break
        mk = m.mark(); m.box(R, -L / 2, L / 2, -0.0016, 0.0016, z - 0.003, z + 0.0004, ch=0.0, col=False)
        m.xform(mk, p2.rot_z(a), ((px + qx) / 2, (py + qy) / 2, 0.0)); px, py = qx, qy


def rost_flaechen(m, Rb, n=6, z=0.47):
    for k in range(n):
        x = -0.4 + k * 0.16; m.tube(Rb, (x, 0.05, z), (x, 0.95, z), 0.007, segs=6, col=False)
    for k in range(n):
        y = 0.1 + k * 0.16; m.tube(Rb, (-0.48, y, z + 0.015), (0.48, y, z + 0.015), 0.007, segs=6, col=False)


# ---------------- Art-Definitionen ----------------
def defs(art, zust):
    v = "verwittert" if zust != "heil" else "heil"
    s = 0.9 if zust in ("verwittert",) else 1.0
    D = dict(R=C.flach((38, 33, 30), "ls_riss", 0.9), ROST=C.mat("Metal064" if False else "Concrete034", 2.0, v, (95, 60, 40), name="ls_rost_bewehrung"),
             KERN=C.mat("Concrete034", 2.0, v, (128, 124, 116), name="ls_mauergrund_" + v), ZINK=C.mat("Metal009", 0.3, "heil", (170, 176, 182)))
    if art == "klinker":
        boxes = C.ziegel_crops("Bricks097", n=6, fenster=(60, 20))
        D["M"] = [C.crop_mat("Bricks097", b, "ls_klinker_%d_%s" % (k, v), 0.24, zust=v) for k, b in enumerate(boxes)]
        D["KERN"] = C.flach((92, 85, 76) if v == "heil" else (70, 65, 58), "ls_moertel_" + v, 0.95)
    elif art in ("putz_grau", "putz_ocker"):
        t = (206, 204, 198) if art == "putz_grau" else (214, 182, 128)
        D["P"] = C.mat("Plaster001", 2.0, v, t, name="ls_%s_%s" % (art, v), strength=0.55); D["SOCKEL"] = C.mat("Concrete034", 2.0, v, (140, 138, 134), name="ls_putzsockel_" + v, strength=0.6)
        D["M"] = [C.mat("Concrete034", 0.5, v, t2, name="ls_unterbrick_%d" % k, seed=k) for k, t2 in enumerate([(140, 64, 44), (126, 56, 40), (152, 78, 54)])]
        D["SAUM"] = C.mat("Plaster001", 2.0, "heil", (236, 230, 216), name="ls_putzsaum")                      # heller Grundputz am Rand der Ausbrueche
        # Rueckseite -Z (Kernflaeche): warmer, deutlich hellerer Kalkputz statt dunklem Betongrau (Note 3 Spielbild 18.12.)
        D["KERN"] = C.mat("Plaster001", 2.0, v, (238, 226, 202), name="ls_innenputz_kalk_" + v, strength=0.3)
    elif art == "beton":
        _cid = os.environ.get("LS_BETON", "Concrete042A")      # neuer CC0-Pool 16.12. (Sichtbeton mit senkrechter Schalungsstruktur, Referenz Dingleton)
        D["P"] = C.mat(_cid, 2.0, v, (214, 212, 206) if _cid == "Concrete042A" else (176, 176, 172), name="ls_beton_" + v); D["DUNKEL"] = C.flach((40, 40, 42), "ls_ankerloch", 0.7)
    elif art == "holz":
        segs = C.plank_crops("Planks040", n=5)
        tints = [(176, 138, 98), (190, 150, 108), (160, 124, 90), (182, 140, 100), (150, 118, 84)] if v == "heil" else [(146, 128, 104), (118, 102, 82), (160, 142, 116), (100, 86, 68), (136, 120, 96)]
        D["M"] = [C.plank_mat("Planks040", sg, "ls_brett_%d_%s" % (k, v), tints[k % 5], v) for k, sg in enumerate(segs)]
        D["KERN"] = C.flach((54, 44, 36) if v == "heil" else (44, 38, 32), "ls_holzgrund_" + v, 0.9)
        D["NAGEL"] = C.flach((44, 44, 48), "ls_nagel", 0.5, 1.0)
    elif art == "fliese":
        tints = [(236, 234, 226), (228, 228, 220), (241, 239, 231)] if v == "heil" else [(190, 184, 166), (170, 164, 148), (200, 194, 176)]
        D["M"] = [C.flach(t, "ls_fliese_%d_%s" % (k, v), rough=0.12 if v == "heil" else 0.45) for k, t in enumerate(tints)]
        D["FUGE"] = C.flach((120, 116, 108), "ls_fuge", 0.9)
    elif art == "wellblech":
        D["PL"] = [wb_mat(zust, k) for k in range(3)]
        D["KERN"] = C.flach((60, 62, 64), "ls_unterkonstr", 0.6, 1.0); D["SCHR"] = C.flach((148, 150, 154), "ls_schraube", 0.35, 1.0)
    return D


def relief(m, art, zust, D, rng, excl, x0=-0.5, x1=0.5, y0=0.0, y1=1.0, faceseed=0, maske=None):
    """Reliefschicht der Aussenflaeche (ohne Kern); excl = Ausschnitte (Fenster, Durchbruch, Fehlstellen)."""
    amp = {"heil": 0.002, "verwittert": 0.004, "beschaedigt": 0.005, "zerstoert": 0.006}[zust]
    if art == "klinker":
        klinker(m, D["M"], rng, excl, amp, off0=faceseed, x0=x0, x1=x1, y0=y0, y1=y1)
    elif art in ("putz_grau", "putz_ocker"):
        zellen(m, D["P"], excl, x0, x1, y0, y1, n=16 if maske else 8, z0=ZC - 0.002, z1=0.5, dz=0.0006, rng=rng, maske=maske, saum=D.get("SAUM") if maske else None)
        for k in range(2 if zust == "heil" else 4):
            pass
    elif art == "beton":       # glatte Sichtflaeche ohne Fuge; Schaltafeln und Ankerloecher zeichnet beton_sicht.gdshader in Weltkoordinaten
        b = (-0.5, 0.0, 0.5, 1.0)
        if not (b[2] <= x0 or b[0] >= x1 or b[3] <= y0 or b[1] >= y1):
            teile = [b] if not hit(b, excl) else [(-0.5 + i * 0.25, j * 0.25, -0.5 + (i + 1) * 0.25, (j + 1) * 0.25) for i in range(4) for j in range(4)]
            for t in teile:
                if not hit(t, excl): m.box(D["P"], t[0], t[2], t[1], t[3], ZC - 0.004, 0.5, ch=0.0, col=False)
    elif art == "holz":
        for i in range(8):
            yb = i * 0.1275; yt = yb + 0.1325
            xs = [-0.5, 0.5]
            if rng.random() < 0.6: c = -0.45 + 0.9 * rng.random(); xs = [-0.5, c - 0.002, c + 0.002, 0.5]
            for a, b_ in zip(xs[::2], xs[1::2]) if len(xs) == 4 else [(xs[0], xs[1])]:
                bb = (a, yb, b_, min(yt, 1.0))
                if bb[2] <= x0 or bb[0] >= x1 or bb[3] <= y0 or bb[1] >= y1 or hit(bb, excl): continue
                mk = m.mark(); mt = D["M"][int(rng.integers(len(D["M"])))]
                m.box(mt, a, b_, 0.0, min(0.1325, 1.0 - yb), 0.0, 0.018, ch=0.0025, col=False)
                m.xform(mk, p2.rot_x(0.05 + (0.03 * rng.random() if zust != "heil" else 0)), (0.0, yb, ZC - 0.002 + (amp * rng.random() if zust != "heil" else 0)))
                if rng.random() < (0.35 if zust == "heil" else 0.6):       # Astloch / Riss im Brett
                    kx = a + 0.06 + (b_ - a - 0.12) * rng.random(); ky = yb + 0.025 + 0.08 * rng.random()
                    if not hit((kx - .02, ky - .02, kx + .02, ky + .02), excl):
                        m.tube(D["NAGEL"], (kx, ky, ZC + 0.0185), (kx, ky, ZC + 0.0195), 0.011 + 0.006 * rng.random(), segs=10, col=False)
                    if zust != "heil" and rng.random() < 0.5:
                        cx_ = a + 0.05 + (b_ - a - 0.1) * rng.random()
                        m.box(D["NAGEL"], cx_, cx_ + 0.004, yb + 0.012, yb + 0.12, ZC + 0.018, ZC + 0.0195, ch=0.0, col=False)
                for nx in (-0.42, -0.14, 0.14, 0.42):
                    if a + 0.02 < nx < b_ - 0.02 and not hit((nx - .01, yb + .05, nx + .01, yb + .09), excl):
                        m.tube(D["NAGEL"], (nx, yb + 0.066, ZC + 0.014), (nx, yb + 0.066, ZC + 0.0205), 0.0045, segs=8, col=False)
    elif art == "fliese":
        cw, chh = 0.2, 0.25
        for i in range(5):
            for j in range(4):
                b = (-0.5 + i * cw + 0.003, j * chh + 0.003, -0.5 + (i + 1) * cw - 0.003, (j + 1) * chh - 0.003)
                if b[2] <= x0 or b[0] >= x1 or b[3] <= y0 or b[1] >= y1 or hit(b, excl): continue
                mt = D["M"][int(rng.integers(len(D["M"])))]
                m.box(mt, b[0], b[2], b[1], b[3], ZC - 0.003, 0.5 - 0.0015 - (rng.random() * 0.002 if zust != "heil" else 0), ch=0.0015, col=False)
    elif art == "wellblech":
        wave = 1.0 / 12; zb = WBZ0; dep = WBDEP; nseg = 6
        for pn in range(2):                      # zwei Tafeln je 0,5 m; zweite Tafel ueberlappt mit Falz
            mt = D["PL"][int(rng.integers(len(D["PL"])))]
            xa, xb = (-0.5, 0.0) if pn == 0 else (0.0, 0.5)
            lift = 0.0015 if pn else 0.0
            zf = lambda x: zb + lift + dep * 0.5 * (1 - math.cos(2 * math.pi * (x - xa) / wave))
            pts = sorted(set([xa + (xb - xa) * k / (12 * nseg) for k in range(12 * nseg + 1)] + [round(v, 5) for r in excl for v in (r[0], r[2]) if xa < v < xb]))
            for k in range(len(pts) - 1):
                a0, a1 = pts[k], pts[k + 1]
                if a1 <= x0 or a0 >= x1: continue
                blk = sorted([(r[1], r[3]) for r in excl if not (a1 <= r[0] or a0 >= r[2])])
                segs = []; cur = y0
                for (b0, b1) in blk:
                    if b0 > cur: segs.append((cur, min(b0, y1)))
                    cur = max(cur, b1)
                if cur < y1: segs.append((cur, y1))
                for (ya, yb_) in segs:
                    if yb_ - ya < 0.01: continue
                    dz = lambda x: dep * 0.5 * math.sin(2 * math.pi * (x - xa) / wave) * 2 * math.pi / wave
                    nn = lambda x: (lambda v: v / np.linalg.norm(v))(np.array([-dz(x), 0.0, 1.0]))
                    P4 = [np.array(q, float) for q in ((a0, ya, zf(a0)), (a1, ya, zf(a1)), (a1, yb_, zf(a1)), (a0, yb_, zf(a0)))]
                    m._add(mt, P4, [nn(a0), nn(a1), nn(a1), nn(a0)], [m._uv(mt, q, np.array([0, 0, 1.0])) for q in P4])
            for yy in (0.18, 0.5, 0.82):         # Schrauben mit Dichtscheibe auf den Wellenbergen
                for k in range(6):
                    sx = xa + k * wave + wave * 0.5
                    if x0 < sx < x1 and y0 < yy < y1 and not hit((sx - .02, yy - .02, sx + .02, yy + .02), excl):
                        zt = zf(sx)
                        m.tube(D["SCHR"], (sx, yy, zt - 0.001), (sx, yy, zt + 0.003), 0.0105, segs=12, col=False)      # Dichtscheibe
                        m.tube(D["SCHR"], (sx, yy, zt + 0.003), (sx, yy, zt + 0.0075), 0.0055, segs=6, col=False)      # Sechskantkopf
        # Randprofile: Fusswinkel, Falzkante oben, Rippenabschluss
        if y0 <= 0.0: m.box(D["PL"][0], -0.5, 0.5, 0.0, 0.016, zb - 0.002, zb + dep + 0.004, ch=0.002, col=False)
        if y1 >= 1.0: m.box(D["PL"][1], -0.5, 0.5, 0.984, 1.0, zb - 0.002, zb + dep + 0.004, ch=0.002, col=False)
        if zust in ("beschaedigt", "zerstoert"):  # aufgebogene Blechlappen an den Fehlstellen
            for r in excl[:3]:
                w = r[2] - r[0]
                if w < 0.06 or r[3] > y1 - 0.05: continue
                zt = zb + dep
                m.quad(D["PL"][2], (r[0], r[3], zt), (r[2], r[3], zt), (r[2] - 0.01, r[3] + 0.05, zt + 0.045), (r[0] + 0.02, r[3] + 0.04, zt + 0.04), hint=np.array([0, 0.3, 1.0]))


# ---------------- Bloecke ----------------
# Variantenmuster (Master v19 Kap. 13d), Daten/Namen in varianten.py: je beschaedigter Putz-Form 4 GLB (_a bis _d), eine ID.
# Hauptdatei <id>.glb bleibt Pflichtfeld "pfad" und ist inhaltlich Variante a (gleicher Seed wie bisher, Bestand aendert sich nicht).
from varianten import VAR_SUFFIXE, hat_varianten, block_id, schreibe_varianten_zugang


def block(art, form, zust, var=None):
    """var None = Hauptdatei; 'a'-'d' = Variante (Seed 'a' = Hauptdatei, b-d eigener Seed). Variante a schreibt Haupt- und _a-Datei."""
    name = block_id(art, form, zust)
    stamm = name + ("_" + var if var in ("b", "c", "d") else "")      # Seed-Basis; a == Hauptdatei
    rng = np.random.default_rng(zlib.crc32(stamm.encode()) & 0xFFFFFFF)
    D = defs(art, zust); m = Mesh()
    excl = []; core_rects = None
    sock = form == "sockel"; y0 = 0.25 if sock else 0.0; y1 = 0.94 if form == "ende" else 1.0
    if form == "fenster": excl.append(FENSTER)
    # Fehlstellen / Durchbruch
    breach = None
    putz = art in ("putz_grau", "putz_ocker") and zust in ("beschaedigt", "zerstoert")
    pmaske = pmauer = None
    if putz:      # statt rechteckiger Zellfelder: wenige weiche Ausbrueche (beschaedigt 1-2, zerstoert 1 plus Durchbruch)
        pmaske, pmauer = putz_ausbruch(np.random.default_rng(zlib.crc32((stamm + "putz").encode()) & 0xFFFFFFF), 1 + int(rng.integers(0, 2)) if zust == "beschaedigt" else 1, zust == "zerstoert")
    if zust == "beschaedigt" and not putz:
        for _ in range(3):
            cx, cy = -0.35 + 0.7 * rng.random(), 0.15 + 0.7 * rng.random(); w = 0.1 + 0.12 * rng.random()
            r = (cx - w / 2, cy - w / 2, cx + w / 2, cy + w / 2)
            if form == "fenster" and hit(r, [(FENSTER[0] - 0.08, FENSTER[1] - 0.08, FENSTER[2] + 0.08, FENSTER[3] + 0.08)]): continue
            excl.append(r)
    elif zust == "zerstoert":
        breach = (0.02, 0.12, 0.46, 0.64) if form != "fenster" else (FENSTER[0] - 0.12, FENSTER[2] - 0.1, FENSTER[1] + 0.12, FENSTER[3] + 0.12)
        breach = tuple(breach); excl.append((breach[0] - 0.03, breach[1] - 0.03, breach[2] + 0.03, breach[3] + 0.03))
        for _ in range(0 if putz else 2):
            cx, cy = -0.4 + 0.5 * rng.random(), 0.1 + 0.8 * rng.random(); excl.append((cx - 0.05, cy - 0.05, cx + 0.05, cy + 0.05))
    holes = [r for r in excl]
    # --- Kern mit Kollision (Luecken fuer Fenster/Durchbruch) ---
    kz0, kz1 = -0.5, (WBZ0 - 0.004 if art == "wellblech" else ZC)
    cutouts = []
    if form == "fenster": cutouts.append(FENSTER)
    if breach: cutouts.append(breach)
    if form == "ecke" and False: pass
    kx1 = ZC if form == "ecke" else 0.5
    def kern_boxes():
        if not cutouts: m.box(D["KERN"], -0.5, kx1, 0.0, 1.0 if form != "ende" else 0.94, kz0, kz1, ch=0.0); return
        c = cutouts[0] if len(cutouts) == 1 else (min(r[0] for r in cutouts), min(r[1] for r in cutouts), max(r[2] for r in cutouts), max(r[3] for r in cutouts))
        top = 1.0 if form != "ende" else 0.94
        m.box(D["KERN"], -0.5, kx1, 0.0, max(c[1], 0.0), kz0, kz1, ch=0.0) if c[1] > 0.001 else None
        m.box(D["KERN"], -0.5, kx1, c[3], top, kz0, kz1, ch=0.0) if c[3] < top - 0.001 else None
        m.box(D["KERN"], -0.5, c[0], c[1], c[3], kz0, kz1, ch=0.0)
        m.box(D["KERN"], c[2], kx1, c[1], c[3], kz0, kz1, ch=0.0)
    kern_boxes()
    if form == "ecke":    # zweite Reliefflaeche an der +X-Seite
        pass
    relief(m, art, zust, D, rng, holes, y0=y0, y1=y1, maske=pmaske)
    # --- Sockel ---
    if sock:
        m.box(D["KERN"] if art not in ("putz_grau", "putz_ocker") else D["SOCKEL"], -0.5, 0.5, 0.0, 0.25, ZC - 0.002, 0.502, ch=0.0, col=False)
    # --- Abschlussprofil ---
    if form == "ende":
        m.box(D["ZINK"], -0.5, 0.5, 0.94, 1.0, kz0, 0.51, ch=0.004, col=False)
        m.box(D["ZINK"], -0.5, 0.5, 0.94, 0.955, 0.5, 0.515, ch=0.002, col=False)
    # --- Fenster: Laibung, Sims ---
    if form == "fenster":
        x0, x1, w0, w1 = FENSTER
        lb = D["KERN"]
        m.box(lb, x0, x1, w0 - 0.002, w0 + 0.012, kz0, 0.5, ch=0.0, col=False)
        m.box(lb, x0 - 0.012, x0 + 0.002, w0, w1, kz0, 0.5, ch=0.0, col=False); m.box(lb, x1 - 0.002, x1 + 0.012, w0, w1, kz0, 0.5, ch=0.0, col=False)
        m.box(lb, x0, x1, w1 - 0.012, w1 + 0.002, kz0, 0.5, ch=0.0, col=False)
        if art in ("putz_grau", "putz_ocker"):   # Fensterfasche (erhabene Putzeinfassung)
            for fa, fb, fc, fd in ((x0 - 0.075, x0 - 0.012, w0 - 0.075, w1 + 0.075), (x1 + 0.012, x1 + 0.075, w0 - 0.075, w1 + 0.075), (x0 - 0.075, x1 + 0.075, w1 + 0.012, w1 + 0.075)):
                m.box(D["P"], fa, fb, fc, fd, ZC - 0.002, 0.512, ch=0.003, col=False)
        sims = D["ZINK"] if art in ("holz", "wellblech") else D["KERN"]
        m.box(sims, x0 - 0.05, x1 + 0.05, w0 - 0.045, w0 - 0.002, 0.44, 0.545, ch=0.006, col=False)      # Fensterbank (ragt 4,5 cm vor)
        if art == "klinker":   # Rollschicht als Sturz: stehende Steine
            for k in range(6):
                bx0 = x0 - 0.04 + k * ((x1 - x0 + 0.08) / 6)
                m.box(D["M"][k % len(D["M"])], bx0 + 0.003, bx0 + (x1 - x0 + 0.08) / 6 - 0.003, w1 + 0.0, w1 + 0.1, ZC - 0.005, 0.502, ch=0.003, col=False)
    # --- Risse / Abplatzer / Bewehrung ---
    if zust in ("verwittert", "beschaedigt", "zerstoert") and art in ("putz_grau", "putz_ocker", "beton", "fliese", "holz", "klinker", "wellblech"):
        nr = {"verwittert": 2, "beschaedigt": 4, "zerstoert": 3}[zust]
        if art not in ("klinker",):
            for _ in range(nr): riss(m, D["R"], rng, -0.4 + 0.8 * rng.random(), 0.1 + 0.8 * rng.random(), laenge=0.3 + 0.4 * rng.random(), ang=1.2 + rng.normal(0, 0.5), z=0.5 if art != "putz_grau" else 0.5)
    if zust in ("beschaedigt", "zerstoert") and art in ("putz_grau", "putz_ocker"):
        if putz:
            klinker(m, D["M"], rng, holes, 0.001, nur=pmauer)       # Ziegel nur in den groesseren Ausbruechen
        for r in ([] if putz else (holes[1:] if zust == "zerstoert" else holes)):    # unter den Abplatzern liegt Mauerwerk (nicht im Durchbruch)
            klinker(m, D["M"], rng, [], 0.001, x0=r[0], x1=r[2], y0=r[1], y1=r[3])
    if zust in ("beschaedigt", "zerstoert") and art == "beton":
        for r in holes[:2]:
            rost_flaechen(m, D["ROST"], n=5, z=ZC - 0.012)
    if zust in ("beschaedigt", "zerstoert") and art == "holz":
        for r in holes: m.box(D["M"][0], r[0] + 0.01, r[2] - 0.01, r[1] + 0.02, r[3] - 0.02, ZC - 0.012, ZC + 0.002, ch=0.0, col=False)   # Konterlattung/Unterschalung sichtbar
    # --- Bruchstuecke im Durchbruch ---
    if breach:
        mat = D["M"][0] if "M" in D else (D["P"] if "P" in D else D["KERN"])
        for k in range(5):
            bx = breach[0] + (breach[2] - breach[0] - 0.1) * rng.random(); bw = 0.05 + 0.06 * rng.random(); bh = 0.03 + 0.04 * rng.random()
            by = breach[1] if k < 3 else breach[3] - bh
            m.box(mat, bx, bx + bw, by, by + bh, 0.2 + 0.25 * rng.random(), 0.48, ch=0.004, col=False)
    if form == "ecke":
        # Eckbereich: Reliefflaeche der +X-Seite (um 90 Grad gedreht angesetzt), Kern deckt die ganze Tiefe
        mk = m.mark(); rng2 = np.random.default_rng(zlib.crc32((stamm + "x").encode()) & 0xFFFFFFF)
        relief(m, art, zust, D, rng2, [], faceseed=1)
        m.xform(mk, p2.rot_y(math.pi / 2), (0.0, 0.0, 0.0))
    if var is None or var == "a": fertig(name, m)
    if var is not None: fertig(name + "_" + var, m)


def main():
    arten = [a for a in ("klinker", "putz_grau", "putz_ocker", "beton", "holz", "fliese", "wellblech") if not ARTEN or a in ARTEN]
    for art in arten:
        for form in FORMEN:
            for z in ZUST:
                block(art, form, z)
                if hat_varianten(art, form, z):
                    for v in VAR_SUFFIXE: block(art, form, z, v)
    print(len(LOG), "Bloecke")


if __name__ == "__main__":
    main()
