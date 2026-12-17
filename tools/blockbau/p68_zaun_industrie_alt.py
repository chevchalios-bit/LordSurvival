"""P68 Remaster Industrie-Maschendrahtzaun 2 m mit Stacheldraht (alte IDs ls_block_zaun_industrie_2m_{ende,ecke}_1x2,
ls_block_zaun_industrie_stacheldraht_{gerade,ecke}_1x2; neu dazu ls_block_zaun_industrie_2m_gerade_1x2 und
ls_block_zaun_industrie_stacheldraht_ende_1x2), Block-Bauer 2, 17.12.; Lord 16.12. 17:36 "alte Bloecke behalten, nur AAA auf 10";
Skill ls-block-remaster; Master v19 Kap. 04c/04d.
Vorlage alt_referenz/ls_block_zaun_industrie_*.jpg:
  2m: Rundpfosten verzinkt (fleckig hell, Zinkbluete) mit kleinem Betonkragen, Obergurt-Rohr durch die Pfostenkappe, Diagonalstrebe,
      Spanndraehte Mitte/unten, Drahtschellen, kurzer schraeg nach aussen stehender Ausleger mit 3 Stacheldraehten.
  stacheldraht: duennerer Pfosten auf rundem Betonfuss, Geflecht bis ~1,55 m, 45-Grad-Ausleger mit 3 Stacheldraehten, Spanndraht Mitte,
      gelbes Warnschild (Dreieck mit Ausrufezeichen) am Geflecht.
Geflecht = CC0-Scan Poly Haven modular_chainlink_fence (Drahttextur + Alpha, Material aus p58). Ausleger zeigen in vorn/hinten zur Zellmitte.
Zustaende heil (benutzt: Zinkbluete, Staub unten, Gras am Fuss), verwittert (Weissrost/Rostflecken an Schellen, Geflecht rostig, Moos am Fuss),
beschaedigt (Geflecht eingedrueckt + unten aufgebogen, ein Stacheldraht gerissen und haengt), zerstoert (Pfosten schief zur Zellmitte,
Geflecht abgesackt und aufgerissen, Stacheldraht durchhaengend, bleibt in der Zelle).
IDs: <id> (Grundform = mitte heil) und <id>_<mitte|vorn|hinten>[_zustand]
Aufruf: python p68_zaun_industrie_alt.py <ausgabe> [formen] [lagen] [zustaende]"""
import zlib, os, sys, math, io
import numpy as np
from PIL import Image, ImageDraw, ImageFilter
os.environ["LS_COLNAME"] = "-colonly"
from glbbau import Mesh, write_glb, Mat
import phmat as PH
import p58_zaun_kette as P58

OUT = sys.argv[1] if len(sys.argv) > 1 else "/tmp/p68"
def _arg(i, alle): return sys.argv[i].split(",") if len(sys.argv) > i and sys.argv[i] else alle

FORMEN = {"2m_gerade": "ls_block_zaun_industrie_2m_gerade_1x2", "2m_ende": "ls_block_zaun_industrie_2m_ende_1x2",
          "2m_ecke": "ls_block_zaun_industrie_2m_ecke_1x2", "sd_gerade": "ls_block_zaun_industrie_stacheldraht_gerade_1x2",
          "sd_ende": "ls_block_zaun_industrie_stacheldraht_ende_1x2", "sd_ecke": "ls_block_zaun_industrie_stacheldraht_ecke_1x2"}
ALT = {"2m_ende", "2m_ecke", "sd_gerade", "sd_ecke"}
LAGEN = {"mitte": 0.0, "vorn": 0.44, "hinten": -0.44}
ZUSTAENDE = ["heil", "verwittert", "beschaedigt", "zerstoert"]
ST = {"heil": 0, "verwittert": 1, "beschaedigt": 1, "zerstoert": 2}
ART = {"2m": dict(rp=0.038, hp=1.76, gy=(0.05, 1.73), arm_a=20, arm_l=0.24, rohr=True, strebe=True, fuss=(0.075, 0.045), span=(0.06, 0.92), binde=(0.06, 1.72)),
       "sd": dict(rp=0.03, hp=1.56, gy=(0.1, 1.55), arm_a=45, arm_l=0.52, rohr=False, strebe=False, fuss=(0.11, 0.075), span=(0.11, 0.82, 1.54), binde=(0.11, 1.54))}
MASCHE = 1.6                    # Maschenweite wie alt (alt ~13 Maschen je Meter, Scan-Kachel ~8)
_C = {}


def mats(zust):
    st = ST[zust]
    if st in _C: return _C[st]
    k = ["", "_alt", "_kaputt"][st]
    zink = PH.mat("stahl_verzinkt_rostadern", 0.8, name="ls_zi_zink" + k, n=512, tint=((178, 182, 182), (164, 166, 164), (150, 151, 149))[st], metal=(0.75, 0.55, 0.45)[st],
                  ruhig=(0.0, 0.45, 0.4)[st], dunkel=(1.0, 0.92, 0.86)[st], rough_add=(0.0, 0.25, 0.32)[st], flach=(0.0, 0.2, 0.15)[st])   # alt: matt grau, Weissrost fein (kein Rost in der Flaeche)
    rost = PH.farbe("ls_zi_rost" + k, ((70, 48, 34), (66, 44, 32), (58, 40, 30))[st], 0.85, 0.2)
    beton = PH.mat("concrete", 1.5, name="ls_zi_beton" + k, n=512, metal=0.0, grau=0.7, dunkel=(0.95, 0.85, 0.8)[st])
    stahl = PH.farbe("ls_zi_stahl" + k, ((120, 124, 126), (96, 92, 86), (88, 76, 66))[st], 0.55 + 0.15 * st, 0.8)
    stachel = PH.farbe("ls_zi_stachel" + k, ((132, 134, 134), (98, 88, 78), (86, 70, 58))[st], 0.5 + 0.2 * st, 0.85)
    gras = PH.farbe("ls_zi_gras", (70, 88, 40), 0.9, 0.0); gras.double = True
    moos = PH.farbe("ls_zi_moos", (46, 54, 26), 1.0, 0.0)
    wire = wire_mat(st)
    _C[st] = dict(st=st, rost=rost, zink=zink, beton=beton, stahl=stahl, stachel=stachel, gras=gras, moos=moos, wire=wire, schild=schild_mat(st))
    return _C[st]


def wire_mat(st):
    """Geflecht: Scan-Draht (modular_chainlink_fence) entsaettigt und auf das helle Zinkgrau des alten Geflechts gehoben (alt ~150/154/156),
    gealtert mit dunklen Rostknoten-Flecken statt Gruenstich; Alpha wie p58 (dicker, cutoff 0,3)."""
    T = os.path.join(P58.KIT, "textures"); rng = np.random.default_rng(77 + st)
    def lade(n, size=1024):
        return np.asarray(Image.open(os.path.join(T, n)).convert("RGB").resize((size, size), Image.LANCZOS), np.float32)
    wd, wn, wa = lade("modular_chainlink_fence_wire_diff_2k.jpg"), lade("modular_chainlink_fence_wire_nor_gl_2k.jpg"), lade("modular_chainlink_fence_wire_arm_2k.jpg", 512)
    al = np.asarray(Image.open(os.path.join(T, "modular_chainlink_fence_wire_alpha_2k.png")).convert("L").resize((1024, 1024), Image.LANCZOS), np.float32)
    lum = wd.mean(2, keepdims=True); lum = lum / max(1.0, float(np.median(lum[al > 128]) if (al > 128).any() else lum.mean()))
    ton = np.array(((166, 170, 172), (146, 147, 145), (128, 124, 118))[st], np.float32)
    col = ton * np.clip(lum, 0.4, 1.6) ** 0.8
    if st:
        f = P58._rausch(rng, (14, 14), 1024)[..., None]; mk = np.clip((f - (0.62 - 0.08 * st)) * 4, 0, 1) * (0.5, 0.55)[st - 1]
        col = col * (1 - mk) + np.array((62, 46, 36)) * np.clip(lum, 0.4, 1.6) * mk          # dunkelbraun, Zinkgrau bleibt dazwischen
    wa = wa.copy(); wa[..., 1] = np.clip(wa[..., 1] + 25 * st, 0, 255); wa[..., 2] = np.clip(wa[..., 2] * (1 - 0.2 * st), 0, 255)
    al = np.asarray(Image.fromarray(al.astype(np.uint8)).filter(ImageFilter.MaxFilter(3)), np.float32)
    m = Mat("ls_zi_geflecht_%d" % st, "x", custom=(P58._png(np.dstack([col, al])), P58._jpg(wn, 92), P58._jpg(wa)), metal=1.0, rough=1.0, alpha="mask", double=True)
    m.noatlas = True; m.cutoff = 0.3; m.extras = {"alpha_ferne": "alpha_to_coverage"}
    return m


def schild_mat(st):
    """Gelbes Warnschild (Blech, Dreieck mit Ausrufezeichen), gealtert: Kantenrost, Schmutzschleier, Kratzer, ausgebleicht."""
    N = 256; rng = np.random.default_rng(31 + st)
    im = Image.new("RGB", (N, N), (226, 178, 28)); d = ImageDraw.Draw(im)
    d.rectangle((3, 3, N - 4, N - 4), outline=(20, 20, 18), width=7)
    tri = [(N / 2, 40), (N - 38, N - 46), (38, N - 46)]; d.polygon(tri, outline=(18, 18, 16)); d.line(tri + [tri[0]], fill=(18, 18, 16), width=12)
    d.rectangle((N / 2 - 8, 92, N / 2 + 8, 158), fill=(18, 18, 16)); d.ellipse((N / 2 - 9, 168, N / 2 + 9, 186), fill=(18, 18, 16))
    a = np.asarray(im, np.float32)
    n = np.asarray(Image.fromarray((rng.random((8, 8)) * 255).astype(np.uint8)).resize((N, N), Image.BICUBIC), np.float32)[..., None] / 255
    a = a * (0.9 + 0.12 * n) * (1, 0.94, 0.88)[st] + np.array((10, 8, 4)) * st
    yy = np.linspace(0, 1, N)[:, None, None]; a = a * (1 - 0.25 * yy ** 2 * (0.5 + st))                       # Schmutz von unten
    im = Image.fromarray(np.clip(a, 0, 255).astype(np.uint8)); d = ImageDraw.Draw(im)
    for _ in range(14 + 20 * st):                                                                             # Kratzer
        x, y = rng.uniform(0, N), rng.uniform(0, N); L = rng.uniform(6, 30); w_ = rng.uniform(-0.6, 0.6)
        d.line((x, y, x + L, y + L * w_), fill=(200, 196, 180), width=1)
    if st:                                                                                                    # Kantenrost
        for _ in range(30 * st):
            e = rng.integers(4); t = rng.uniform(0, N); r = rng.uniform(2, 7)
            x, y = [(t, 4), (N - 4, t), (t, N - 4), (4, t)][e]
            d.ellipse((x - r, y - r, x + r, y + r), fill=(92, 56, 32))
    im = im.filter(ImageFilter.GaussianBlur(0.5))
    nb = Image.new("RGB", (8, 8), (128, 128, 255)); ob = Image.new("RGB", (8, 8), (255, 120 + 30 * st, 20))
    m = Mat("ls_zi_warnschild_%d" % st, "x", custom=(PH._jpg(im, N, 90), PH._jpg(nb, 8), PH._jpg(ob, 8)), metal=1.0, rough=1.0); m.noatlas = True
    return m


_CU = []
def wire_uv():
    """affine Abbildung (x, y) -> (u, v) der Scan-Drahttextur (aus dem Bausatz-Feld)."""
    if not _CU:
        for (mn, P, N, UV, I) in P58.teil("modular_chainlink_fence"):
            if mn == "wire":
                A = np.c_[P[:, 0], P[:, 1], np.ones(len(P))]; cu, *_ = np.linalg.lstsq(A, UV, rcond=None); _CU.append(cu)
    return _CU[0]


def geflecht(M, m, x0, x1, y0, y1, z, zust, rng, R=np.eye(3), t=np.zeros(3), sicht=True):
    """Geflecht als Gitter (Scan-Textur mit Alpha) in der Ebene z; Delle/Loch/Absacken je Zustand."""
    cu = wire_uv() * MASCHE; nx = max(2, int((x1 - x0) / 0.08)); ny = max(2, int((y1 - y0) / 0.08))
    X, Y = np.meshgrid(np.linspace(x0, x1, nx + 1), np.linspace(y0, y1, ny + 1)); Z = np.full_like(X, z); loch = np.zeros((ny, nx), bool)
    U = np.c_[X.ravel(), Y.ravel(), np.ones(X.size)] @ cu
    fx = np.clip((X - x0) / (x1 - x0), 0, 1); fy = np.clip((Y - y0) / (y1 - y0), 0, 1)
    if zust == "verwittert": Z -= 0.03 * np.sin(np.pi * fx) * np.sin(np.pi * fy)
    if zust in ("beschaedigt", "zerstoert") and sicht:
        st = 1.0 if zust == "beschaedigt" else 1.6; sg = -1.0
        hs = (y1 - y0) / 1.68; cx = rng.uniform(x0 + 0.25, x1 - 0.25) if x1 - x0 > 0.6 else (x0 + x1) / 2; cy = y0 + (y1 - y0) * rng.uniform(0.33, 0.63)   # hs: 1-m-Zaun (p69) maßstäblich
        Z += sg * 0.13 * st * np.exp(-((X - cx) ** 2 + (Y - cy) ** 2) / (2 * (0.3 * st * max(hs, 0.6)) ** 2))
        bx = rng.uniform(x0 + 0.15, x1 - 0.15) if x1 - x0 > 0.4 else (x0 + x1) / 2
        f_ = np.exp(-((X - bx) / 0.22) ** 2) * np.clip(1 - (Y - y0) / 0.4, 0, 1) ** 2
        Z -= sg * 0.16 * f_; Y = Y + 0.07 * f_
        if zust == "zerstoert":
            Y = Y - 0.3 * hs * fy ** 2 * np.sin(np.pi * fx); Z += sg * 0.1 * fy ** 2
        xc, yc = (X[:-1, :-1] + X[1:, 1:]) / 2, (Y[:-1, :-1] + Y[1:, 1:]) / 2
        hx = rng.uniform(x0 + 0.12, x1 - 0.12) if x1 - x0 > 0.3 else (x0 + x1) / 2; hy = rng.uniform(0.15, 0.45); rad = 0.17 if zust == "beschaedigt" else 0.28
        loch = ((xc - hx) / rad) ** 2 + ((yc - hy) / (rad * 1.3)) ** 2 < 1 + 0.35 * rng.random(loch.shape)
    if loch.any():                                                       # Drahtenden am Lochrand: kurze, verbogene Drahtstuecke ragen ins Loch
        for j in range(ny):
            for i in range(nx):
                if not loch[j, i]: continue
                for (dj, di) in ((0, 1), (0, -1), (1, 0), (-1, 0)):
                    jj, ii = j + dj, i + di
                    if 0 <= jj < ny and 0 <= ii < nx and not loch[jj, ii] and rng.random() < 0.7:
                        q = np.array([(X[jj, ii] + X[jj + 1, ii + 1]) / 2, (Y[jj, ii] + Y[jj + 1, ii + 1]) / 2, (Z[jj, ii] + Z[jj + 1, ii + 1]) / 2])
                        c = np.array([(X[j, i] + X[j + 1, i + 1]) / 2, (Y[j, i] + Y[j + 1, i + 1]) / 2, (Z[j, i] + Z[j + 1, i + 1]) / 2])
                        e0 = q + (c - q) * 0.45; e1 = e0 + (c - q) * rng.uniform(0.25, 0.6) + np.array([rng.normal(0, 0.012), rng.normal(0, 0.012), rng.normal(0, 0.02)])
                        M.tube(m["stachel"], e0, e1, 0.0012, segs=4, caps=False, col=False)
    Pg = np.c_[X.ravel(), Y.ravel(), Z.ravel()]; Ng = np.tile([0.0, 0.0, 1.0], (len(Pg), 1)); idx = []
    for j in range(ny):
        for i in range(nx):
            if loch[j, i]: continue
            a = j * (nx + 1) + i; idx += [a, a + 1, a + nx + 2, a, a + nx + 2, a + nx + 1]
    P58.einfuegen(M, m["wire"], Pg, Ng, U, idx, R=R, t=t)


def stacheldraht(M, m, p0, p1, rng, durchhang=0.0, n_seg=None):
    """Zweidraehtiger Stacheldraht p0->p1 (2 verdrillte Draehte), alle ~11 cm ein Stachel-Kreuz; optional durchhaengend."""
    p0, p1 = np.asarray(p0, float), np.asarray(p1, float); L = np.linalg.norm(p1 - p0)
    n = n_seg or max(2, int(L / 0.11)); pts = []
    for k in range(n + 1):
        f = k / n; q = p0 + (p1 - p0) * f; q[1] -= durchhang * 4 * f * (1 - f); pts.append(q)
    d = (p1 - p0) / max(L, 1e-6); u = np.cross(d, [0, 1, 0]); u = u / (np.linalg.norm(u) + 1e-9); v = np.cross(d, u)
    for s in (0, 1):
        for k in range(n):
            ph0, ph1 = (k * 2.4 + s * math.pi), ((k + 1) * 2.4 + s * math.pi)
            a = pts[k] + 0.0016 * (math.cos(ph0) * u + math.sin(ph0) * v); b = pts[k + 1] + 0.0016 * (math.cos(ph1) * u + math.sin(ph1) * v)
            M.tube(m["stachel"], a, b, 0.0011, segs=4, caps=False, col=False)
    for k in range(1, n):
        c = pts[k]; ang = rng.uniform(0, math.pi)
        for a_ in (ang, ang + math.pi / 2):
            e = math.cos(a_) * u + math.sin(a_) * v
            M.tube(m["stachel"], c - e * 0.011, c + e * 0.011, 0.0009, segs=4, caps=False, col=False)


def laeufer(M, m, x, y, z, rp, rng, n=1):
    """kurze dunkelbraune Rostlaeufer unter einer Schelle, dicht auf der Rohroberflaeche."""
    for _ in range(n):
        aa = rng.uniform(-1.2, 1.2) + (math.pi / 2 if rng.random() < 0.7 else -math.pi / 2); L = rng.uniform(0.03, 0.09)
        q = np.array([x + math.cos(aa) * (rp + 0.0006), y, z + math.sin(aa) * (rp + 0.0006)])
        M.tube(m["rost"], q, q - np.array([0, L, 0]), 0.0035, r1=0.0012, segs=5, caps=False, col=False)


def pfosten(M, m, a, x, z, zust, rng, arm_dir, haengt=None, sd_len=1.0, sd_dir=None):
    """Rundpfosten mit Betonfuss, Kappe, Schellen; Ausleger nach arm_dir (+1/-1 in z, lokal) mit 3 Stacheldraehten nach sd_dir (Feldrichtungen)."""
    st = m["st"]; rp = a["rp"]; hp = a["hp"]
    M.tube(m["zink"], (x, 0.0, z), (x, hp, z), rp, segs=14, caps=False, col=False)
    M.tube(m["zink"], (x, hp, z), (x, hp + 0.02, z), rp + 0.006, segs=14, caps=True, col=False)                    # Kappe
    fr, fh = a["fuss"]
    M.tube(m["beton"], (x, -0.01, z), (x, fh, z), fr, r1=fr * 0.86, segs=16, caps=True, col=False)                  # runder Betonfuss/-kragen
    if st:                                                                                                              # Moos/Schmutz am Fuss
        for _ in range(3):
            aa = rng.uniform(0, 2 * math.pi); M.tube(m["moos"], (x + math.cos(aa) * fr * 0.8, fh * 0.3, z + math.sin(aa) * fr * 0.8),
                                                    (x + math.cos(aa) * fr * 0.75, fh * 0.9, z + math.sin(aa) * fr * 0.75), 0.012, segs=5, col=False)
    for y in [0.3, 0.9, 1.45] if hp > 1.6 else [0.35, 0.9, 1.4]:                                                       # Drahtschellen
        M.tube(m["rost"] if st else m["stahl"], (x, y - 0.008, z), (x, y + 0.008, z), rp + 0.004, segs=12, caps=False, col=False)
        M.tube(m["rost"] if st else m["stahl"], (x, y, z + rp), (x, y, z + rp + 0.02), 0.004, segs=6, col=False)
        if st: laeufer(M, m, x, y - 0.009, z, rp, rng, n=1 + st)
    if st:                                                                                                             # brauner Rand am Fuss (Spritzwasser)
        M.tube(m["rost"], (x, a["fuss"][1], z), (x, a["fuss"][1] + rng.uniform(0.02, 0.04) * st, z), rp + 0.0008, segs=14, caps=False, col=False)
    for _ in range(2 + st):                                                                                             # Gras am Fuss
        cx = float(np.clip(x + rng.choice([-1, 1]) * rng.uniform(fr, fr + 0.05), -0.46, 0.46)); cz = float(np.clip(z + rng.uniform(-0.06, 0.06), -0.46, 0.46))
        for _k in range(int(rng.integers(4, 8))):
            aa = rng.uniform(0, 2 * math.pi); hh = rng.uniform(0.07, 0.2); w = 0.006
            M.tri(m["gras"], (cx + math.cos(aa) * w, 0, cz + math.sin(aa) * w), (cx - math.cos(aa) * w, 0, cz - math.sin(aa) * w),
                  (cx + math.cos(aa + 1.6) * hh * 0.35, hh, cz + math.sin(aa + 1.6) * hh * 0.35), hint=np.array([math.cos(aa + 1.6), 0, math.sin(aa + 1.6)]))
    an = math.radians(a["arm_a"]); y0 = hp - 0.02 if a["arm_a"] > 30 else hp + 0.02
    p0 = np.array([x, y0, z]); dvec = np.array([0, math.cos(an), arm_dir * math.sin(an)]); p1 = p0 + dvec * a["arm_l"]
    M.tube(m["zink"], p0, p1, 0.016 if a["arm_a"] > 30 else 0.014, segs=8, col=False)
    M.tube(m["stahl"], (x, y0 - 0.05, z), (x, y0 + 0.01, z), rp + 0.006, segs=12, col=False)                             # Auslegerschelle
    pts = [p0 + dvec * a["arm_l"] * f for f in (0.33, 0.66, 0.98)]
    for i, q in enumerate(pts):
        M.tube(m["stahl"], q - np.array([0.01, 0, 0]), q + np.array([0.01, 0, 0]), 0.004, segs=6, col=False)          # Drahthalter
        for sdir in (sd_dir or []):
            e = q + np.array([sdir[0], 0, sdir[1]]) * sdir[2]
            if haengt is not None and i == haengt[0] and sdir is haengt[1]:                                            # gerissen: Ende haengt herab
                m_ = q + (e - q) * 0.35; stacheldraht(M, m, q, m_, rng)
                stacheldraht(M, m, m_, m_ + np.array([sdir[0] * 0.08, -0.55 - 0.2 * rng.random(), sdir[1] * 0.08 + 0.03]), rng)
                continue
            stacheldraht(M, m, q, e, rng, durchhang=(0.004, 0.02, 0.12)[st] if zust == "zerstoert" or st else 0.004)
    return p1


def feld(M, m, a, xa, xb, zust, rng, plan):
    """Feld entlang +x (lokal, Geflecht vor den Pfosten bei z = rp + 3 mm): Obergurt, Spanndraehte, Strebe, Warnschild."""
    rp = a["rp"]; zg = rp + 0.004; y0, y1 = a["gy"]
    geflecht(M, m, xa, xb, y0, y1, zg, zust, rng, sicht=plan.get("sicht", True))
    if a["rohr"]: M.tube(m["zink"], (xa, a["hp"] - 0.015, 0.0), (xb, a["hp"] - 0.015, 0.0), 0.021, segs=10, caps=False, col=False)
    for y in a["span"]:
        M.tube(m["stahl"], (xa, y, zg - 0.006), (xb, y, zg - 0.006), 0.0018, segs=5, caps=False, col=False)
    for y in a.get("binde", ()):                                                     # Bindedraht: Geflecht alle ~15 cm an den Spanndraht gebunden
        for xb_ in np.arange(xa + 0.07, xb - 0.03, 0.15):
            M.tube(m["rost"] if m["st"] else m["stahl"], (xb_, y - 0.006, zg - 0.008), (xb_, y + 0.006, zg + 0.003), 0.0012, segs=4, col=False)
    if a["strebe"] and plan.get("strebe") is not None:
        xs = plan["strebe"]; sgn = 1 if xb > xs + 0.1 else -1
        M.tube(m["zink"], (xs, 1.2, 0.0), (xs + sgn * 0.5, 0.06, 0.0), 0.017, segs=10, col=False)
        M.tube(m["beton"], (xs + sgn * 0.5, -0.01, 0.0), (xs + sgn * 0.5, 0.05, 0.0), 0.05, segs=10, col=False)
    if plan.get("schild"):
        sx = plan["schild"]; zs = zg + 0.004; w = 0.21; yc = 1.02
        M.tri(m["schild"], (sx - w / 2, yc - w / 2, zs), (sx + w / 2, yc - w / 2, zs), (sx + w / 2, yc + w / 2, zs), hint=np.array([0, 0, 1.0]), uvs=[(0, 1), (1, 1), (1, 0)])
        M.tri(m["schild"], (sx - w / 2, yc - w / 2, zs), (sx + w / 2, yc + w / 2, zs), (sx - w / 2, yc + w / 2, zs), hint=np.array([0, 0, 1.0]), uvs=[(0, 1), (1, 0), (0, 0)])
        M.box(m["zink"], sx - w / 2, sx + w / 2, yc - w / 2, yc + w / 2, zs - 0.0025, zs - 0.0005, ch=0.0, col=False)          # Blech
        for dx in (-w / 2 + 0.02, w / 2 - 0.02):                                                                         # Kabelbinder
            M.tube(m["stahl"], (sx + dx, yc + w / 2 - 0.02, zs + 0.001), (sx + dx, yc + w / 2 - 0.02, zg - 0.004), 0.003, segs=5, col=False)


def bounds(M):
    P_ = np.array([q for d in M.prims.values() for q in d["P"]]); return P_.min(0), P_.max(0)


def baue(form, lage, zust, out, grund=False):
    from p46_stahltuer_alt import merge
    idb = FORMEN[form]; zf = LAGEN[lage]; a = ART[form.split("_")[0]]; typ = form.split("_")[1]
    nm = idb if grund else "%s_%s%s" % (idb, lage, "" if zust == "heil" else "_" + zust)
    rng = np.random.default_rng(zlib.crc32(repr(("p68", form, lage, zust)).encode()))
    m = mats(zust); M = Mesh(); rp = a["rp"]
    arm = 1 if zf <= 0.01 else -1                                       # Ausleger nach aussen (+z), in vorn zur Zellmitte
    zp = zf - (rp + 0.006) * (1 if zf > 0 else 0) + (rp + 0.006) * (1 if zf < 0 else 0)          # Pfostenachse in der Zelle
    haengt = None; sd_l = (-1, 0, 0.5); sd_r = (1, 0, 0.5)
    F = Mesh()
    if typ == "gerade":
        xp = 0.0; feld(F, m, a, -0.5, 0.5, zust, rng, dict(schild=-0.26 if form.startswith("sd") else None)); sds = [sd_l, sd_r]
    elif typ == "ende":
        xp = 0.5 - rp - 0.008; feld(F, m, a, -0.5, xp, zust, rng, dict(strebe=xp, schild=-0.2 if form.startswith("sd") else None)); sds = [(-1, 0, xp + 0.5)]
    else:
        xp = zp; c = zp
        feld(F, m, a, -0.5, c, zust, rng, dict(strebe=c))
        G = Mesh(); feld(G, m, a, -c, 0.5, zust, rng, dict(strebe=-c, sicht=False))
        G.xform(({}, 0), np.array([[0, 0, -1.0], [0, 1, 0], [1.0, 0, 0]]), (0, 0, 0))                 # lokal +x -> Welt +z, Geflecht nach -x
        G.xform(({}, 0), np.array([[-1.0, 0, 0], [0, 1, 0], [0, 0, -1.0]]), (0, 0, 0))                # Arm nach -z, Geflecht aussen (+x)
        G.xform(({}, 0), None, (c, 0, 0)); merge(M, G)
        sds = [(-1, 0, c + 0.5), "z"]
    F.xform(({}, 0), None, (0, 0, zp)); merge(M, F)
    if zust == "beschaedigt" or zust == "zerstoert": haengt = (int(rng.integers(0, 3)), None)
    sd_dir = [s for s in sds if s != "z"]
    if haengt is not None: haengt = (haengt[0], sd_dir[0])
    pfosten(M, m, a, xp, zp, zust, rng, arm, haengt=haengt, sd_dir=sd_dir)
    if "z" in sds:                                                       # Ecke: Stacheldraehte auch entlang -z (zweiter Ausleger gleicher Pfosten)
        an = math.radians(a["arm_a"]); y0 = a["hp"] - 0.02 if a["arm_a"] > 30 else a["hp"] + 0.02
        dv = np.array([math.sin(an) * arm, math.cos(an), 0.0]); p0 = np.array([xp, y0, zp])
        M.tube(m["zink"], p0, p0 + dv * a["arm_l"], 0.016 if a["arm_a"] > 30 else 0.014, segs=8, col=False)
        for f in (0.33, 0.66, 0.98):
            q = p0 + dv * a["arm_l"] * f; stacheldraht(M, m, q, q + np.array([0, 0, -(zp + 0.5)]), rng, durchhang=(0.004, 0.02, 0.12)[m["st"]])
    hmax = 1.99
    if typ != "ecke": M.cols.append(("box", (-0.5, 0.5, 0.0, a["gy"][1], zp - rp, zp + rp + 0.01)))
    else: M.cols.append(("box", (-0.5, zp + rp, 0.0, a["gy"][1], zp - rp, zp + rp + 0.01))); M.cols.append(("box", (zp - rp, zp + rp + 0.01, 0.0, a["gy"][1], -0.5, zp + rp)))
    alt_m = {"2m_ende": [1.0, 1.98, 0.32], "2m_ecke": [0.73, 1.99, 0.73], "sd_gerade": [1.0, 1.95, 0.45], "sd_ecke": [0.82, 1.95, 0.82]}.get(form)
    extras = dict(funktion="statisch", form=typ, lage=lage, zustand=zust, variante=form.split("_")[0], block_masse=[1, 2, 1], remaster_von_alt=form in ALT,
                  textur_quelle="cc0:modular_chainlink_fence (Geflecht), fab-angeglichen:stahl_verzinkt_rostadern (Zink wie mat_pfosten/R7_Zink, Ton aus altem Spielbild), cc0:concrete",
                  quellen=["Poly Haven CC0 modular_chainlink_fence, concrete, rusty_metal_02; CC0 stahl_verzinkt_rostadern; Warnschild eigen"])
    if alt_m: extras["alt_masse_m"] = alt_m
    if zust == "zerstoert":
        s = 1 if zf < -0.01 else (-1 if zf > 0.01 else (1 if rng.random() < 0.5 else -1))
        ang = 0.0 if typ == "ecke" else min(math.radians(rng.uniform(7, 10)), math.asin(min(0.95, (0.4 + abs(zf)) / 2.05)))
        Rx = np.array([[1, 0, 0], [0, math.cos(ang), -s * math.sin(ang)], [0, s * math.sin(ang), math.cos(ang)]])
        mk = ({k: 0 for k in M.prims}, 0); M.xform(mk, None, (0, 0, -zp)); M.xform(mk, Rx, (0, 0, zp))
        lo, hi = bounds(M); M.xform(mk, None, (0, max(0.0, -lo[1]), 0))
        if typ != "ecke": M.cols[:] = [("box", (-0.5, 0.5, 0.0, 1.6, -0.5, 0.5))]
        extras["zustand_info"] = "Pfosten schief zur Zellmitte, Geflecht abgesackt und aufgerissen, Stacheldraht durchhaengend/gerissen"
    M.einpassen((-0.5, -0.012, -0.5), (0.5, hmax, 0.5), rand=-0.005)
    return write_glb(os.path.join(out, nm + ".glb"), nm, M, extras=extras)


if __name__ == "__main__":
    os.makedirs(OUT, exist_ok=True)
    for f in _arg(2, list(FORMEN)):
        for l in _arg(3, list(LAGEN)):
            for z in _arg(4, ZUSTAENDE):
                r = baue(f, l, z, OUT); print(r["name"], r["dreiecke"], round(r["bytes"] / 1e6, 2), "MB", flush=True)
        if not (len(sys.argv) > 3 and sys.argv[3]):
            print(baue(f, "mitte", "heil", OUT, grund=True)["name"])
