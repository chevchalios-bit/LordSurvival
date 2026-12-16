"""P22 Fensterfamilie (Block-Bauer 16.12.2026): Holz- und Kunststofffenster 1x1 und 2x1, je 4 Bauarten x 6 Zustaende.
Aufruf: python p22_fenster.py [ausgabeordner]
Konvention: Ursprung unten Mitte, Fensterebene z=0, Front (Aussen) +Z, 1 m = 1 Einheit. Flaeche 1,0 x 1,0 bzw. 2,0 x 1,0 m, Tiefe -0,07..+0,14 (mit Fensterbank).
Bauarten 1x1: einfluegel, sprossen, oberlicht, fest. 2x1: zweifluegel, zweifluegel_sprossen, schiebe, fest.
Zustaende: heil, verschmutzt (beide mit Blatt-Knoten zum Oeffnen), gesprungen, zerbrochen, zugenagelt, ausgerissen (statisch).
Materialien: nur CC0 (ambientCG WoodFloor064/Planks040) oder prozedural. Je Block <= 6 Materialien, keine Emission.
ID: ls_block_fenster_<holz|pvc>_<bauart>_<w>x1[_<zustand>]"""
import math, os, sys
import numpy as np
from PIL import Image
from glbbau import Mat, Mesh, write_glb
import cc0mat as C

OUT = sys.argv[1] if len(sys.argv) > 1 else r"E:\LordSurvival\_arbeit\wsf1"
log = []
FW = 0.075        # Blendrahmen-Breite
SW = 0.052        # Fluegelrahmen-Breite
H = 1.0
YS = 0.04         # Oberkante Fensterbank


def rot_y(a): return np.array([[math.cos(a), 0, math.sin(a)], [0, 1, 0], [-math.sin(a), 0, math.cos(a)]])
def rot_z(a): return np.array([[math.cos(a), -math.sin(a), 0], [math.sin(a), math.cos(a), 0], [0, 0, 1]])
def rot_x(a): return np.array([[1, 0, 0], [0, math.cos(a), -math.sin(a)], [0, math.sin(a), math.cos(a)]])
def alles(m): return ({k: 0 for k in m.prims}, 0)


def _noise(rng, n, f):
    g = rng.random((f, f)).astype(np.float32)
    return np.asarray(Image.fromarray((g * 255).astype(np.uint8)).resize((n, n), Image.BICUBIC), np.float32) / 255.0


_gl = {}
def glas(schmutz, seed=0):
    """Glas: Albedo mit Schmutz (Laufspuren von oben, Randdreck, Flecken), ORM: sauber glatt/spiegelnd, schmutzig rauh. Alpha je Schmutz."""
    key = (round(schmutz, 2), seed)
    if key in _gl: return _gl[key]
    n = 256; rng = np.random.default_rng(300 + seed)
    blot = _noise(rng, n, 5) * 0.55 + _noise(rng, n, 17) * 0.45
    col = _noise(rng, n, 40)
    colv = np.asarray(Image.fromarray((rng.random((1, 26)) * 255).astype(np.uint8)).resize((n, 1), Image.BICUBIC), np.float32)[0] / 255.0
    runs = np.repeat(colv[None, :], n, 0) * (0.6 + 0.4 * _noise(rng, n, 6))
    ygrad = np.linspace(1, 0, n)[:, None]
    edge = np.zeros((n, n), np.float32); e = np.minimum.reduce([np.arange(n)[None, :] * np.ones((n, 1)), (n - 1 - np.arange(n))[None, :] * np.ones((n, 1)), np.arange(n)[:, None] * np.ones((1, n)), (n - 1 - np.arange(n))[:, None] * np.ones((1, n))])
    edge = np.clip(1 - e / 30.0, 0, 1)
    mask = np.clip((blot * 0.8 + np.clip((runs - 0.6) * 2.5, 0, 1) * (1 - ygrad) * 0.6 + edge * 0.7 + (1 - ygrad) * 0.25) * schmutz * 1.3 - 0.12, 0, 1) ** 0.8
    base = np.array([178, 208, 214], np.float32); dirt = np.array([88, 80, 64], np.float32)
    a = base[None, None] * (1 - mask[..., None]) + dirt[None, None] * mask[..., None] * (0.8 + 0.4 * col[..., None])
    nrm = np.zeros((n, n, 3), np.float32); nrm[..., 0] = 128; nrm[..., 1] = 128; nrm[..., 2] = 255
    orm = np.zeros((n, n, 3), np.float32); orm[..., 0] = 255; orm[..., 1] = 30 + mask * 200; orm[..., 2] = 0
    f = lambda arr: C._jpg(Image.fromarray(np.clip(arr, 0, 255).astype(np.uint8)), 90)
    m = Mat("ls_fensterglas_s%d" % int(schmutz * 100), "ls_fensterglas", custom=(f(a), f(nrm), f(orm)), metal=1.0, rough=1.0, alpha=0.16 + 0.40 * min(1.0, schmutz), double=True)
    _gl[key] = m; return m


def mats(material, zust):
    verw = zust != "heil"
    M = {}
    if material == "holz":
        M["RAHMEN"] = C.mat("WoodFloor064", 1.2, "verwittert" if verw else "heil", tint=(196, 186, 166) if verw else (236, 232, 222), name="ls_fensterholz_" + ("verw" if verw else "heil"), strength=0.7 if verw else 1.0)
    else:
        M["RAHMEN"] = C.flach((212, 204, 182) if verw else (236, 236, 232), "ls_pvc_" + ("vergilbt" if verw else "weiss"), 0.58 if verw else 0.42)
    M["BESCHLAG"] = C.flach((74, 76, 80), "ls_beschlag", 0.45, 0.8)
    M["DICHT"] = C.flach((30, 30, 32), "ls_fensterdichtung", 0.8)
    M["SILL"] = C.flach((142, 140, 134) if verw else (156, 154, 148), "ls_fensterbank" + ("_v" if verw else ""), 0.75)
    M["BRETT"] = C.mat("Planks040", 0.5, "verwittert", tint=(150, 122, 92), name="ls_fenster_brett", strength=0.9)
    M["GLAS"] = glas({"heil": 0.12, "verschmutzt": 0.75, "gesprungen": 0.5, "zerbrochen": 0.6, "zugenagelt": 0.7, "ausgerissen": 0.7}[zust], seed=3)
    M["RISS"] = C.flach((214, 226, 230), "ls_glasriss", 0.2)
    return M


def rahmen(m, M, x0, x1, y0, y1, fw, rng, ausriss=False):
    z0, z1 = -0.07, 0.065
    R = M["RAHMEN"]
    m.box(R, x0, x0 + fw, y0, y1, z0, z1, ch=0.004) if not ausriss else _stile_kaputt(m, M, x0, x0 + fw, y0, y1, z0, z1, rng)
    m.box(R, x1 - fw, x1, y0, y1, z0, z1, ch=0.004)
    m.box(R, x0 + fw, x1 - fw, y0, y0 + fw, z0, z1, ch=0.004)
    if not ausriss: m.box(R, x0 + fw, x1 - fw, y1 - fw, y1, z0, z1, ch=0.004)
    else:       # Sturz teilweise herausgerissen: nur ein Reststueck rechts
        m.box(R, x1 - fw - 0.28, x1 - fw, y1 - fw, y1, z0, z1, ch=0.004)
        for k in range(4):
            xx = x1 - fw - 0.28 - 0.02 * k; ln = 0.05 + 0.06 * rng.random()
            m.tube(R, (xx, y1 - fw * 0.5, 0.0), (xx - ln * 0.7, y1 - fw * 0.5 + 0.03 * rng.random(), 0.02 * (rng.random() - 0.5)), 0.007, segs=5, r1=0.001, col=False)
    # Dichtungsnut + Anschlag innen
    m.box(M["DICHT"], x0 + fw, x1 - fw, y0 + fw, y0 + fw + 0.006, 0.0, 0.03, ch=0.0, col=False)


def _stile_kaputt(m, M, a, b, y0, y1, z0, z1, rng):
    """Linker Pfosten bis ca. 60 % vorhanden, oben abgesplittert."""
    top = y0 + (y1 - y0) * 0.6
    m.box(M["RAHMEN"], a, b, y0, top, z0, z1, ch=0.004)
    for k in range(6):
        xx = a + (b - a) * (k + 0.5) / 6; ln = 0.05 + 0.12 * rng.random()
        m.tube(M["RAHMEN"], (xx, top, rng.uniform(z0 + 0.02, z1 - 0.02)), (xx + 0.01 * (rng.random() - 0.5), top + ln, rng.uniform(z0 + 0.02, z1 - 0.02)), 0.007, segs=5, r1=0.0012, col=False)


def fluegel(m, M, x0, x1, y0, y1, spr, griff=None, z0=-0.03, z1=0.042, glas_ok=True, kol=True):
    """Fluegelrahmen + Glas + Sprossen. griff: 'r'/'l'/None Seite des Olive."""
    R = M["RAHMEN"]; sw = SW
    m.box(R, x0, x0 + sw, y0, y1, z0, z1, ch=0.003, col=kol)
    m.box(R, x1 - sw, x1, y0, y1, z0, z1, ch=0.003, col=kol)
    m.box(R, x0 + sw, x1 - sw, y0, y0 + sw, z0, z1, ch=0.003, col=kol)
    m.box(R, x0 + sw, x1 - sw, y1 - sw, y1, z0, z1, ch=0.003, col=kol)
    gx0, gx1, gy0, gy1 = x0 + sw - 0.006, x1 - sw + 0.006, y0 + sw - 0.006, y1 - sw + 0.006
    if glas_ok: m.box(M["GLAS"], gx0, gx1, gy0, gy1, 0.003, 0.009, ch=0.0, col=kol)
    m.box(M["DICHT"], x0 + sw - 0.006, x1 - sw + 0.006, y0 + sw - 0.006, y0 + sw + 0.004, 0.012, 0.02, ch=0.0, col=False)
    nx, ny = spr
    for i in range(1, nx): m.box(R, gx0 + (gx1 - gx0) * i / nx - 0.009, gx0 + (gx1 - gx0) * i / nx + 0.009, gy0, gy1, -0.005, 0.021, ch=0.002, col=False)
    for j in range(1, ny): m.box(R, gx0, gx1, gy0 + (gy1 - gy0) * j / ny - 0.009, gy0 + (gy1 - gy0) * j / ny + 0.009, -0.005, 0.021, ch=0.002, col=False)
    if griff:
        gx = (x1 - sw * 0.5) if griff == "r" else (x0 + sw * 0.5); gy = (y0 + y1) / 2
        m.box(M["BESCHLAG"], gx - 0.012, gx + 0.012, gy - 0.05, gy + 0.05, 0.042, 0.050, ch=0.002, col=False)
        m.box(M["BESCHLAG"], gx - 0.007, gx + 0.007, gy - 0.012, gy + 0.075, 0.050, 0.075, ch=0.003, col=False)


def risse(m, M, x0, x1, y0, y1, rng, z=0.012):
    _t = m.tube
    def tube(mat, a, b, r, **kw):
        if (a[0]-b[0])**2 + (a[1]-b[1])**2 + (a[2]-b[2])**2 > 1e-6: _t(mat, a, b, r, **kw)
    """Sprungbild: Sternriss aus Einschlagpunkt + konzentrische Bruchlinien (duenne helle Stege vor dem Glas)."""
    cx = rng.uniform(x0 + 0.3 * (x1 - x0), x1 - 0.3 * (x1 - x0)); cy = rng.uniform(y0 + 0.35 * (y1 - y0), y1 - 0.35 * (y1 - y0))
    n = 11; ang0 = rng.random() * 6.28
    for k in range(n):
        a = ang0 + 2 * math.pi * k / n + rng.normal(0, 0.12); L = rng.uniform(0.25, 0.7)
        p = np.array([cx, cy]); prev = p
        segs = 4
        for s in range(segs):
            a2 = a + rng.normal(0, 0.18); step = L / segs
            q = prev + step * np.array([math.cos(a2), math.sin(a2)])
            q[0] = min(max(q[0], x0), x1); q[1] = min(max(q[1], y0), y1)
            tube(M["RISS"], (prev[0], prev[1], z), (q[0], q[1], z), 0.0016 * (1.2 - 0.2 * s), segs=4, caps=False, col=False); prev = q
            if rng.random() < 0.35:
                b = a2 + rng.choice([-1, 1]) * rng.uniform(0.6, 1.1); q2 = prev + step * 0.6 * np.array([math.cos(b), math.sin(b)])
                q2[0] = min(max(q2[0], x0), x1); q2[1] = min(max(q2[1], y0), y1)
                tube(M["RISS"], (prev[0], prev[1], z), (q2[0], q2[1], z), 0.0012, segs=4, caps=False, col=False)
    for r in (0.07, 0.15, 0.27):
        for k in range(14):
            a = 2 * math.pi * k / 14 + rng.normal(0, 0.1); b = a + 2 * math.pi / 14
            p = (cx + r * math.cos(a), cy + r * math.sin(a)); q = (cx + r * math.cos(b), cy + r * math.sin(b))
            if x0 < p[0] < x1 and x0 < q[0] < x1 and y0 < p[1] < y1 and y0 < q[1] < y1 and rng.random() < 0.6:
                tube(M["RISS"], (p[0], p[1], z), (q[0], q[1], z), 0.001, segs=4, caps=False, col=False)


def scherben(m, M, x0, x1, y0, y1, rng, dichte=1.0):
    """Zackige Glasreste am Rahmen (Dreiecke ragen nach innen), einzelne liegen auf der Bank."""
    G = M["GLAS"]
    def zacken(p0, p1, nrm, n):
        for k in range(n):
            t = (k + rng.random() * 0.6) / n; t2 = min(1.0, t + (0.5 + rng.random()) / n)
            a = np.array(p0) + (np.array(p1) - np.array(p0)) * t; b = np.array(p0) + (np.array(p1) - np.array(p0)) * t2
            tip = (a + b) / 2 + np.array(nrm) * rng.uniform(0.03, 0.2) * dichte
            for z in (0.003, 0.009): pass
            m.tri(G, (a[0], a[1], 0.006), (b[0], b[1], 0.006), (tip[0], tip[1], 0.006 + 0.004 * rng.random()), hint=(0, 0, 1))
            m.tri(G, (a[0], a[1], 0.006), (tip[0], tip[1], 0.006), (b[0], b[1], 0.006), hint=(0, 0, -1))
    w = x1 - x0; h = y1 - y0
    zacken((x0, y0), (x1, y0), (0, 1), max(3, int(w * 9 * dichte)))
    zacken((x0, y0), (x0, y1), (1, 0), max(3, int(h * 6 * dichte)))
    zacken((x1, y0), (x1, y1), (-1, 0), max(3, int(h * 6 * dichte)))
    zacken((x0, y1), (x1, y1), (0, -1), max(3, int(w * 6 * dichte)))
    for k in range(5):      # Scherben auf der Bank (innen/aussen)
        cx = rng.uniform(x0, x1); a = rng.random() * 6.28; s = rng.uniform(0.02, 0.05)
        pts = [(cx + s * math.cos(a + q * 2.1), YS + 0.003, rng.uniform(0.02, 0.12) + s * math.sin(a + q * 2.1)) for q in range(3)]
        m.tri(G, pts[0], pts[1], pts[2], hint=(0, 1, 0)); m.tri(G, pts[0], pts[2], pts[1], hint=(0, -1, 0))


def bretter(m, M, x0, x1, y0, y1, rng):
    """3 Bretter quer (leicht verdreht, Naegel), eines schraeg."""
    B = M["BRETT"]; n = 3
    for k in range(n):
        yc = y0 + (y1 - y0) * (k + 0.5) / n + rng.normal(0, 0.02)
        ang = rng.normal(0, 0.035) + (0.28 if k == 1 and rng.random() < 0.5 else 0.0)
        L = (x1 - x0) + 0.18; h = 0.14
        mk = m.mark(); m.box(B, -L / 2, L / 2, -h / 2, h / 2, -0.012, 0.012, ch=0.004, col=True)
        m.xform(mk, rot_z(ang), ((x0 + x1) / 2 + rng.normal(0, 0.02), yc, 0.095))
        for side in (-1, 1):
            nx_ = side * (L / 2 - 0.05)
            mk = m.mark(); m.box(M["BESCHLAG"], nx_ - 0.007, nx_ + 0.007, -0.007, 0.007, 0.012, 0.022, ch=0.001, col=False)
            m.xform(mk, rot_z(ang), ((x0 + x1) / 2, yc, 0.095))


def bauen(material, stil, w, zust):
    """-> (name, mesh, parts, part_t, anims, empties, extras)"""
    name = "ls_block_fenster_%s_%s_%dx1%s" % (material, stil, w, "" if zust == "heil" else "_" + zust)
    import zlib
    rng = np.random.default_rng(zlib.crc32(name.encode()) & 0xFFFFFFF)
    M = mats(material, zust); m = Mesh()
    x0, x1 = -w / 2, w / 2
    y0, y1 = YS, H
    kaputt = zust in ("zerbrochen", "zugenagelt", "ausgerissen")
    # Bank
    m.box(M["SILL"], x0 - 0.02, x1 + 0.02, 0.0, YS, -0.07, 0.14, ch=0.004)
    rahmen(m, M, x0, x1, y0, y1, FW, rng, ausriss=(zust == "ausgerissen"))
    ix0, ix1, iy0, iy1 = x0 + FW + 0.004, x1 - FW - 0.004, y0 + FW + 0.004, y1 - FW - 0.004
    blatts = {}; part_t = {}; anims = []
    animiert = zust in ("heil", "verschmutzt")

    def sash_bauen(nm, a0, a1, b0, b1, spr, griff, hinge, sash_z=(-0.03, 0.042), offen=0.0, glas_ok=True):
        tgt = Mesh() if animiert else m
        mk = tgt.mark()
        fluegel(tgt, M, a0, a1, b0, b1, spr, griff, z0=sash_z[0], z1=sash_z[1], glas_ok=glas_ok, kol=(zust != "zerbrochen"))
        if animiert:
            hx = a0 if hinge == "l" else a1
            tgt.xform(alles(tgt), None, (-hx, 0, 0)); blatts[nm] = tgt; part_t[nm] = (hx, 0, 0)
        elif offen:
            hx = a0 if hinge == "l" else a1
            tgt.xform(mk, None, (-hx, 0, 0)); tgt.xform(mk, rot_y(offen if hinge == "l" else -offen) @ rot_z(0.06), (hx, 0, 0.0))
        return

    def anim_dreh(nm, hinge, ang=1.25):
        s = math.sin(ang / 2); c = math.cos(ang / 2); sg = 1 if hinge == "l" else -1
        anims.append(dict(name="open" if nm == "blatt" else "open_" + nm[6:], node=nm, path="rotation", times=[0, 1.0], values=[[0, 0, 0, 1], [0, sg * s, 0, c]]))
        anims.append(dict(name="close" if nm == "blatt" else "close_" + nm[6:], node=nm, path="rotation", times=[0, 1.0], values=[[0, sg * s, 0, c], [0, 0, 0, 1]]))

    ausoff = 0.9 if zust == "ausgerissen" else 0.0
    glas_ok = not kaputt
    if stil == "fest":
        sash_bauen("blatt_fest", ix0, ix1, iy0, iy1, (1, 1) if w == 2 else (1, 1), None, "l", glas_ok=glas_ok)
        # feststehend: nicht animiert -> in den Hauptkoerper
        if "blatt_fest" in blatts:
            fest = blatts.pop("blatt_fest"); part_t.pop("blatt_fest")
            from_ = fest; hx = ix0
            fest.xform(alles(fest), None, (hx, 0, 0))
            for mat_, d in fest.prims.items():
                dd = m._p(mat_); i0 = len(dd["P"]); dd["P"].extend(d["P"]); dd["N"].extend(d["N"]); dd["T"].extend(d["T"]); dd["I"].extend([i0 + k for k in d["I"]])
            m.cols.extend(fest.cols)
    elif stil in ("einfluegel", "sprossen"):
        sash_bauen("blatt", ix0, ix1, iy0, iy1, (2, 2) if stil == "sprossen" else (1, 1), "r", "l", offen=ausoff, glas_ok=glas_ok)
        if animiert: anim_dreh("blatt", "l")
    elif stil == "oberlicht":
        ym = iy0 + (iy1 - iy0) * 0.70
        m.box(M["RAHMEN"], ix0, ix1, ym - 0.03, ym + 0.03, -0.05, 0.05, ch=0.003)
        if glas_ok: m.box(M["GLAS"], ix0 + 0.004, ix1 - 0.004, ym + 0.03, iy1 - 0.004, 0.0, 0.006, ch=0.0, col=True)
        sash_bauen("blatt", ix0, ix1, iy0, ym - 0.03, (1, 1), "r", "l", offen=ausoff, glas_ok=glas_ok)
        if animiert: anim_dreh("blatt", "l")
    elif stil in ("zweifluegel", "zweifluegel_sprossen"):
        xm = 0.0; sp = (2, 2) if stil.endswith("sprossen") else (1, 1)
        m.box(M["RAHMEN"], xm - 0.03, xm + 0.03, iy0, iy1, -0.05, 0.05, ch=0.003)          # Setzholz/Pfosten
        sash_bauen("blatt", ix0, xm - 0.03, iy0, iy1, sp, "r", "l", offen=ausoff, glas_ok=glas_ok)
        sash_bauen("blatt_r", xm + 0.03, ix1, iy0, iy1, sp, "l", "r", offen=-ausoff * 0.4 if ausoff else 0.0, glas_ok=glas_ok)
        if animiert: anim_dreh("blatt", "l"); anim_dreh("blatt_r", "r")
    elif stil == "schiebe":
        xm = 0.0
        sash_bauen("blatt_fest", ix0, xm + 0.04, iy0, iy1, (1, 1), None, "l", sash_z=(-0.03, 0.04), glas_ok=glas_ok)
        if "blatt_fest" in blatts:
            fest = blatts.pop("blatt_fest"); part_t.pop("blatt_fest"); fest.xform(alles(fest), None, (ix0, 0, 0))
            for mat_, d in fest.prims.items():
                dd = m._p(mat_); i0 = len(dd["P"]); dd["P"].extend(d["P"]); dd["N"].extend(d["N"]); dd["T"].extend(d["T"]); dd["I"].extend([i0 + k for k in d["I"]])
            m.cols.extend(fest.cols)
        # Schiebefluegel (aussen vor dem festen): gleitet nach links
        tgt = Mesh() if animiert else m
        sx0, sx1 = xm - 0.04, ix1
        fluegel(tgt, M, sx0, sx1, iy0, iy1, (1, 1), "l", z0=0.043, z1=0.100, glas_ok=glas_ok, kol=(zust != "zerbrochen"))
        if animiert:
            tgt.xform(alles(tgt), None, (0, 0, 0)); blatts["blatt"] = tgt; part_t["blatt"] = (0, 0, 0)
            anims.append(dict(name="open", node="blatt", path="translation", times=[0, 1.2], values=[[0, 0, 0], [-0.88, 0, 0]]))
            anims.append(dict(name="close", node="blatt", path="translation", times=[0, 1.2], values=[[-0.88, 0, 0], [0, 0, 0]]))
        elif ausoff:
            pass
    # Zustandsdetails
    if zust == "gesprungen": risse(m, M, ix0 + 0.02, ix1 - 0.02, iy0 + 0.02, iy1 - 0.02, rng)
    if kaputt: scherben(m, M, ix0, ix1, iy0, iy1, rng, dichte=1.1 if zust != "zugenagelt" else 0.6)
    if zust == "zugenagelt": bretter(m, M, x0, x1, y0, y1, rng)
    extras = dict(art="fenster", material=material, bauart=stil, zustand=zust, breite_m=w, hoehe_m=H, oeffnungen=len(blatts), zerstoerbar=True,
                  atlas_materialien=len(m.prims) + len(set(k for b in blatts.values() for k in b.prims) - set(m.prims)))
    return name, m, blatts, part_t, anims, extras


def schreiben(material, stil, w, zust):
    name, m, blatts, part_t, anims, extras = bauen(material, stil, w, zust)
    os.environ["LS_COLNAME"] = "-col" if blatts else "-colonly"
    r = write_glb(os.path.join(OUT, name + ".glb"), name, m, parts=blatts or None, part_t=part_t or None, anims=anims or None, extras=extras)
    log.append(r); return r


ZUSTAENDE = ("heil", "verschmutzt", "gesprungen", "zerbrochen", "zugenagelt", "ausgerissen")
STILE = {1: ("einfluegel", "sprossen", "oberlicht", "fest"), 2: ("zweifluegel", "zweifluegel_sprossen", "schiebe", "fest")}

if __name__ == "__main__":
    nur = [a for a in sys.argv[2:]]
    os.makedirs(OUT, exist_ok=True)
    for w in (1, 2):
        for mat_ in ("holz", "pvc"):
            for st in STILE[w]:
                for z in ZUSTAENDE:
                    if nur and not any(n in "%s_%s_%dx1_%s" % (mat_, st, w, z) for n in nur): continue
                    r = schreiben(mat_, st, w, z)
                    print(r["name"], r["dreiecke"], "Dreiecke", round(r["bytes"] / 1e3), "KB", flush=True)
    print(len(log), "Fenster")
