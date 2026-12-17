"""P72 Remaster alte Schranken (alte IDs ls_block_schranke_komplett_4x1_mitte, ls_block_schranke_sockel), Block-Bauer 2, 18.12.;
Lord 16.12. 17:36 "alte Bloecke behalten, nur AAA auf 10"; Skill ls-block-remaster; Master v19 Kap. 04c/04d.
Vorlagen alt_referenz/ls_block_schranke_komplett_4x1_mitte.jpg (alt 3,95 x 0,96 x 0,60, ls_r3_*) und ls_block_schranke_sockel.jpg
(alt 0,94 x 0,96 x 0,56, Beton/Rostrohr/Guss/Lack rot/weiss).
Komplett: schmales rotes Antriebsgehaeuse mit weissem Typenfeld auf heller Betonplatte, Alu-Lagerkopf oben, dahinter dunkles
geripptes Gegengewicht; Kastenbaum rot/weiss (~0,45 m Felder) mit Reflexlinie und schwarzer Gummileiste unten, Alu-Endkappe;
Auflagestuetze rot/weiss geringelt mit Alu-Gabel auf Fussplatte. Baum oeffnet nach oben (Knoten blatt, Clips open/close).
Sockel: Rohrpfosten rot/weiss (Rost), auf rostiger Fussplatte und Betonsockel, oben Gusskopf mit Sechskant, Querhebel:
Gegengewicht-Kasten auf der einen, rote Baumaufnahme auf der anderen Seite (Handschranke ohne Baum), statisch.
Zustaende heil (benutzt: Abplatzer), verwittert (ausgeblichen, Rost an Kanten), beschaedigt (Baum angefahren/verbogen, Stuetze schief),
zerstoert (Baum abgebrochen, Stumpf haengt, Reststueck liegt in der Zelle, Gehaeuse verbeult; statisch).
IDs: ls_block_schranke_komplett_4x1[_<lage>[_zustand]] (Grund = mitte heil), ls_block_schranke_sockel[_<lage>[_zustand]]
Aufruf: python p72_schranke_alt.py <ausgabe> [formen] [lagen] [zustaende]"""
import zlib, os, sys, math, io
import numpy as np
from PIL import Image, ImageDraw, ImageFilter
os.environ["LS_COLNAME"] = "-col"
from glbbau import Mesh, write_glb, Mat
import phmat as PH
from p46_stahltuer_alt import merge

OUT = sys.argv[1] if len(sys.argv) > 1 else "/tmp/p72"
def _arg(i, alle): return sys.argv[i].split(",") if len(sys.argv) > i and sys.argv[i] else alle

FORMEN = {"komplett": ("ls_block_schranke_komplett_4x1", 4), "sockel": ("ls_block_schranke_sockel", 1)}
ZUSTAENDE = ["heil", "verwittert", "beschaedigt", "zerstoert"]
ST = {"heil": 0, "verwittert": 1, "beschaedigt": 1, "zerstoert": 2}
HALB = {"komplett": 0.27, "sockel": 0.28}
YB = 0.91              # Baumachse/-mitte, Oberkante 0,96 wie alt
BH, BT = 0.09, 0.06    # Kastenbaum Hoehe/Breite
_C = {}


AUSGEBLICHEN = {(176, 30, 26): (196, 104, 96), (238, 238, 234): (214, 212, 204), (44, 46, 48): (78, 78, 76)}
def lack(name, rgb, st, scan="blue_metal_plate", k=2.5):
    return PH.mat(scan, k, name=name + ["", "_alt2", "_kaputt2"][st], tint=rgb if st == 0 else AUSGEBLICHEN.get(rgb, rgb), dunkel=1.12 if rgb[0] > 200 and st == 0 else 1.0,
                  ruhig=(0.55, 0.15, 0.1)[st], n=512, metal=0.0, flach=(0.3, 0.1, 0.05)[st], rough_add=0.15,
                  rost_von="rusty_metal_02", rost=(0.06, 0.25, 0.35)[st], rost_fein=4, rost_ton=0.6, rost_farbe=(0.3, 0.22, 0.18))


def ringel(st):
    """Diagonale rot/weisse Ringel fuer die Auflagestuetze (Box-UV, 0,3 m Kachel)."""
    if ("ringel", st) in _C: return _C[("ringel", st)]
    N = 512; im = Image.new("RGB", (N, N), (226, 226, 220) if st == 0 else (204, 202, 194)); d = ImageDraw.Draw(im)
    rot = (176, 30, 26) if st == 0 else (150, 52, 44)
    for k in range(-4, 8):
        o = k * N // 3; d.polygon([(o, 0), (o + N // 6, 0), (o + N // 6 - N, N), (o - N, N)], fill=rot)
    a = np.asarray(im, np.float32); rng = np.random.default_rng(5 + st)
    n_ = np.asarray(Image.fromarray((rng.random((32, 32)) * 255).astype(np.uint8)).resize((N, N), Image.BICUBIC), np.float32)[..., None] / 255
    a = a * (0.92 + 0.12 * n_)
    if st:
        f = np.clip((n_ - 0.62) * 5, 0, 1) * 0.6; a = a * (1 - f) + np.array((84, 56, 40)) * f
    nb = io.BytesIO(); Image.new("RGB", (8, 8), (128, 128, 255)).save(nb, "JPEG"); ob = io.BytesIO(); Image.new("RGB", (8, 8), (255, 120 + 50 * st, 0)).save(ob, "JPEG")
    m = Mat("ls_schranke_ringel_%d" % st, "x", custom=(PH._jpg(Image.fromarray(np.clip(a, 0, 255).astype(np.uint8)), N, 88), nb.getvalue(), ob.getvalue()),
            metal=0.0, rough=1.0, uv=1.0 / 0.3)
    m.noatlas = True; _C[("ringel", st)] = m
    return m


def typenschild(st):
    """Weisses Typenfeld mit Pfeil/Schrift-Strichen und Rand (UV 0..1, v oben)."""
    if ("schild", st) in _C: return _C[("schild", st)]
    W, H = 128, 256; im = Image.new("RGB", (W, H), (232, 232, 226) if st == 0 else (210, 206, 194)); d = ImageDraw.Draw(im)
    d.rectangle((3, 3, W - 4, H - 4), outline=(150, 150, 146), width=2)
    d.rectangle((14, 18, 60, 30), fill=(40, 40, 44)); d.rectangle((14, 38, 104, 44), fill=(90, 90, 94)); d.rectangle((14, 50, 84, 56), fill=(90, 90, 94))
    d.polygon([(64, 110), (96, 140), (76, 140), (76, 190), (52, 190), (52, 140), (32, 140)], fill=(176, 30, 26))
    d.rectangle((14, 210, 110, 216), fill=(120, 120, 124)); d.rectangle((14, 224, 90, 230), fill=(120, 120, 124))
    a = np.asarray(im, np.float32)
    if st:
        rng = np.random.default_rng(9); n_ = np.asarray(Image.fromarray((rng.random((16, 8)) * 255).astype(np.uint8)).resize((W, H), Image.BICUBIC), np.float32)[..., None] / 255
        a = a * (0.85 + 0.2 * n_); y = np.linspace(0, 1, H)[:, None, None]; a = a * (1 - 0.25 * y ** 2) + np.array((90, 70, 50)) * 0.25 * y ** 2
    nb = io.BytesIO(); Image.new("RGB", (8, 8), (128, 128, 255)).save(nb, "JPEG"); ob = io.BytesIO(); Image.new("RGB", (8, 8), (255, 150, 0)).save(ob, "JPEG")
    m = Mat("ls_schranke_typenfeld_%d" % st, "x", custom=(PH._jpg(Image.fromarray(np.clip(a, 0, 255).astype(np.uint8)), 256, 90), nb.getvalue(), ob.getvalue()), metal=0.0, rough=1.0)
    m.noatlas = True; _C[("schild", st)] = m
    return m


def mats(zust):
    st = ST[zust]
    return dict(st=st, rot=lack("ls_schranke_alt_rot", (176, 30, 26), st), weiss=lack("ls_schranke_alt_weiss", (238, 238, 234), st),
                alu=PH.mat("metal_plate_02", 1.5, name="ls_schranke_alt_alu2" + ["", "_alt", "_kaputt"][st], n=512, tint=((178, 181, 183), (160, 162, 160), (146, 146, 142))[st],
                           metal=0.25, rough_add=0.1 + 0.1 * st, flach=0.2),
                anth=lack("ls_schranke_alt_anth", (44, 46, 48), st), gummi=PH.farbe("ls_schranke_gummi", (22, 22, 22), rough=0.85),
                reflex_w=PH.farbe("ls_schranke_reflex_w%d" % st, (246, 246, 240) if st == 0 else (172, 172, 166), rough=0.35 if st == 0 else 0.7),
                reflex_r=PH.farbe("ls_schranke_reflex_r%d" % st, (204, 36, 30) if st == 0 else (168, 120, 112), rough=0.35 if st == 0 else 0.7),
                beton=PH.mat("concrete_wall_006", 2.0, name="ls_schranke_alt_beton" + ["", "_alt", "_kaputt"][st], n=512, metal=0.0, dunkel=(1.15, 1.02, 0.95)[st]),
                stahl=PH.mat("rusty_metal_02", 1.0, name="ls_schranke_alt_rost", n=512, tint=(110, 58, 40), metal=0.5, rough_add=0.15),
                guss=PH.mat("rusty_metal_02", 1.0, name="ls_schranke_alt_guss", n=512, tint=(92, 52, 36), metal=0.5, rough_add=0.2, flach=0.2),
                rostrot=PH.mat("blue_metal_plate", 1.2, name="ls_schranke_sockel_rot%d" % st, n=512, tint=((168, 44, 30), (170, 74, 58), (160, 70, 56))[st], metal=0.0,
                               rough_add=0.15, rost_von="rusty_metal_02", rost=(0.35, 0.6, 0.7)[st], rost_flecken=(0.3, 0.5, 0.6)[st], saat=3 + st,
                               rost_farbe=(0.36, 0.2, 0.12)),
                sweiss=PH.mat("blue_metal_plate", 1.2, name="ls_schranke_sockel_weiss%d" % st, n=512, tint=((226, 224, 216), (206, 200, 186), (196, 190, 176))[st], metal=0.0,
                              rough_add=0.15, rost_von="rusty_metal_02", rost=(0.3, 0.55, 0.65)[st], rost_flecken=(0.25, 0.45, 0.55)[st], saat=7 + st,
                              rost_farbe=(0.36, 0.2, 0.12)),
                moos=PH.farbe("ls_zi_moos", (46, 54, 26), 1.0, 0.0), laeuf=PH.farbe("ls_schranke_laeufer", (84, 46, 28), 0.9, 0.1),
                ringel=ringel(st), schild=typenschild(st), gras=PH.farbe("ls_zaunholz_gras", (70, 88, 40), 0.9, 0.0))


def baum(B, m, L, rng, knick=None, bruch=None, x_start=0.1):
    """Kastenbaum lokal: Achse x = 0, y = 0; Felder 0,45 m rot/weiss ab x_start bis L, Reflexlinie beidseitig, Gummileiste unten.
    knick = (x, Winkel) angefahren (nach unten + seitlich); bruch = x: Baum endet dort mit Blechfetzen."""
    Le = L if bruch is None else bruch
    def seg(mat, a, b, y0, y1, z0, z1):
        mk = B.mark(); B.box(mat, a, b, y0, y1, z0, z1, ch=0.004 if mat is not m["gummi"] else 0.002, col=False); return mk
    x = x_start; k = 0; marks = []
    while x < Le - 1e-3:
        x1 = min(Le, x + 0.45); mat = m["rot"] if k % 2 == 0 else m["weiss"]
        if knick is not None and x < knick[0] < x1:                       # Feld am Knick teilen, damit der Baum dort abknickt
            marks.append((seg(mat, x, knick[0], -BH / 2 + 0.012, BH / 2, -BT / 2, BT / 2), x, knick[0]))
            marks.append((seg(mat, knick[0], x1, -BH / 2 + 0.012, BH / 2, -BT / 2, BT / 2), knick[0], x1))
        else:
            marks.append((seg(mat, x, x1, -BH / 2 + 0.012, BH / 2, -BT / 2, BT / 2), x, x1))
        refl = m["reflex_w"] if k % 2 == 0 else m["reflex_r"]
        for s in (1, -1):
            marks.append((seg(refl, x + 0.02, x1 - 0.02, -0.004, 0.004, s * BT / 2, s * (BT / 2 + 0.0012)) if s > 0 else
                          seg(refl, x + 0.02, x1 - 0.02, -0.004, 0.004, -BT / 2 - 0.0012, -BT / 2), x, x1))
        x = x1; k += 1
    for xg in np.arange(x_start, Le - 1e-3, 0.15):                        # Gummileiste in Stuecken (folgt dem Knick)
        marks.append((seg(m["gummi"], xg, min(Le, xg + 0.15), -BH / 2, -BH / 2 + 0.012, -BT / 2 + 0.006, BT / 2 - 0.006), xg, Le))
    if bruch is None:
        marks.append((seg(m["alu"], Le, Le + 0.035, -BH / 2 - 0.004, BH / 2 + 0.004, -BT / 2 - 0.004, BT / 2 + 0.004), Le, Le))
    else:                                                                # Blechfetzen an der Bruchkante
        for j in range(6):
            yy = rng.uniform(-BH / 2, BH / 2); zz = rng.choice([-1, 1]) * BT / 2 * rng.uniform(0.6, 1.0)
            p0 = np.array([Le, yy, zz]); B.tri(m["weiss"], p0, p0 + np.array([rng.uniform(0.02, 0.07), rng.normal(0, 0.01), 0.0]), p0 + np.array([0.0, 0.02, 0.0]))
            B.tri(m["weiss"], p0 + np.array([0.0, 0.02, 0.0]), p0 + np.array([rng.uniform(0.02, 0.07), rng.normal(0, 0.01), 0.0]), p0)
    # Abplatzer (dunkle kleine Flecken) auf den Seiten
    for _ in range(int(Le * (2 + 3 * m["st"]))):
        xx = rng.uniform(x_start + 0.05, Le - 0.05); yy = rng.uniform(-BH / 2 + 0.015, BH / 2 - 0.01); s = rng.choice([-1, 1]); r = rng.uniform(0.004, 0.012)
        B.box(m["anth"], xx - r, xx + r, yy - r * 0.7, yy + r * 0.7, s * BT / 2 - 0.0007 * (s < 0) , s * BT / 2 + 0.0007 * (s > 0), ch=0.0, col=False)
    if knick is not None:                                                # angefahren: ab knick nach unten/seitlich gebogen
        xk, a = knick
        for d in B.prims.values():
            P_ = np.array(d["P"], float); N_ = np.array(d["N"], float); sel = P_[:, 0] > xk
            dx = P_[sel, 0] - xk
            P_[sel, 2] += dx * math.sin(a); P_[sel, 1] -= dx * abs(math.sin(a)) * 0.4; P_[sel, 0] = xk + dx * math.cos(a)
            d["P"] = [tuple(p) for p in P_]
    B.cols.append(("box", (-0.35, Le, -BH / 2, BH / 2, -BT / 2 - 0.01, BT / 2 + 0.01)))


def gegengewicht(B, m, x0, x1):
    """wie alt (Nahbild): kurzer grauer Kopfblock am Baumansatz, dahinter kurzes dunkles geripptes Gewicht."""
    B.box(m["alu"], x0 + 0.1, 0.1, -BH / 2 - 0.01, BH / 2 + 0.01, -BT / 2 - 0.012, BT / 2 + 0.012, ch=0.006, col=False)
    B.tube(m["anth"], (x0, 0.0, 0.0), (x0 + 0.1, 0.0, 0.0), 0.05, segs=18, caps=True, col=False)
    for xx in np.linspace(x0 + 0.012, x0 + 0.088, 4):
        B.tube(m["anth"], (xx - 0.005, 0.0, 0.0), (xx + 0.005, 0.0, 0.0), 0.056, segs=18, caps=True, col=False)


def gehaeuse(M, m, x, zf, rng, delle=False):
    """Schmales Antriebsgehaeuse rot mit Typenfeld auf heller Betonplatte; Alu-Lagerkopf oben (Achse bei YB)."""
    st = m["st"]
    M.box(m["beton"], x - 0.27, x + 0.27, 0.0, 0.05, zf - 0.27, zf + 0.27, ch=0.012, col=False)
    mk = M.mark()
    M.box(m["rot"], x - 0.15, x + 0.15, 0.05, 0.80, zf - 0.15, zf + 0.15, ch=0.01, col=False)
    M.box(m["alu"], x - 0.165, x + 0.165, 0.80, 0.83, zf - 0.165, zf + 0.165, ch=0.006, col=False)
    M.box(m["alu"], x - 0.09, x + 0.09, 0.83, YB - BH / 2 - 0.004, zf - 0.07, zf + 0.07, ch=0.006, col=False)     # Lagerbock
    for s in (1, -1): M.tube(m["alu"], (x, YB, zf + s * 0.05), (x, YB, zf + s * 0.085), 0.045, segs=16, col=False)
    sch = m["schild"]; z = zf + 0.1515                                    # Typenfeld vorn, Schlosszylinder darueber
    M.tri(sch, (x - 0.1, 0.22, z), (x + 0.1, 0.22, z), (x + 0.1, 0.62, z), hint=np.array([0, 0, 1.0]), uvs=[(0, 1), (1, 1), (1, 0)])
    M.tri(sch, (x - 0.1, 0.22, z), (x + 0.1, 0.62, z), (x - 0.1, 0.62, z), hint=np.array([0, 0, 1.0]), uvs=[(0, 1), (1, 0), (0, 0)])
    M.tube(m["alu"], (x - 0.07, 0.69, zf + 0.15), (x - 0.07, 0.69, zf + 0.162), 0.012, segs=10, col=False)
    M.box(m["anth"], x + 0.02, x + 0.09, 0.66, 0.72, zf + 0.15, zf + 0.158, ch=0.002, col=False)                   # Lueftungsgitter
    if st:                                                                # Rostlaeufer von Deckel/Schloss, Gruenbelag an der Platte
        for _ in range(4 + 3 * st):
            xx = x + rng.uniform(-0.13, 0.13); y0 = rng.choice([0.8, 0.69, 0.22]); L = rng.uniform(0.05, 0.18) * (1 + 0.5 * st)
            s_ = rng.choice([-1, 1]); M.box(m["laeuf"], xx - 0.004, xx + 0.004, y0 - L, y0, zf + s_ * 0.1506 - 0.0004, zf + s_ * 0.1506 + 0.0004, ch=0.0, col=False)
        for (nx_, nz_) in ((1, 0), (-1, 0), (0, 1), (0, -1)):
            if rng.random() < 0.85:
                w_ = rng.uniform(0.15, 0.4); hh = rng.uniform(0.02, 0.045); ox = rng.uniform(-0.27 + w_ / 2, 0.27 - w_ / 2)
                if nx_: M.box(m["moos"], x + nx_ * 0.2706 - 0.0005, x + nx_ * 0.2706 + 0.0005, 0.0, hh, zf + ox - w_ / 2, zf + ox + w_ / 2, ch=0.0, col=False)
                else: M.box(m["moos"], x + ox - w_ / 2, x + ox + w_ / 2, 0.0, hh, zf + nz_ * 0.2706 - 0.0005, zf + nz_ * 0.2706 + 0.0005, ch=0.0, col=False)
    for (dx, dz) in ((1, 1), (1, -1), (-1, 1), (-1, -1)):
        M.tube(m["stahl"], (x + dx * 0.2, 0.05, zf + dz * 0.2), (x + dx * 0.2, 0.065, zf + dz * 0.2), 0.012, segs=6, col=False)
    if delle:
        a = math.radians(rng.uniform(2, 4)) * (1 if rng.random() < 0.5 else -1)
        M.xform(mk, None, (-x, -0.05, -zf)); M.xform(mk, np.array([[1, 0, 0], [0, math.cos(a), -math.sin(a)], [0, math.sin(a), math.cos(a)]]), (x, 0.05, zf))
    for _ in range(2 + st):
        cx = x + rng.choice([-1, 1]) * rng.uniform(0.28, 0.33); cz = float(np.clip(zf + rng.uniform(-0.2, 0.2), -0.45, 0.45))
        for _k in range(int(rng.integers(4, 8))):
            aa = rng.uniform(0, 2 * math.pi); hh = rng.uniform(0.06, 0.15); w = 0.006
            M.tri(m["gras"], (cx + math.cos(aa) * w, 0, cz + math.sin(aa) * w), (cx - math.cos(aa) * w, 0, cz - math.sin(aa) * w),
                  (cx + math.cos(aa + 1.6) * hh * 0.35, hh, cz + math.sin(aa + 1.6) * hh * 0.35), hint=np.array([math.cos(aa + 1.6), 0, math.sin(aa + 1.6)]))
    M.cols.append(("box", (x - 0.27, x + 0.27, 0.0, 0.83, zf - 0.27, zf + 0.27)))


def stuetze(M, m, x, zf, schief=0.0):
    mk = M.mark()
    M.box(m["alu"], x - 0.08, x + 0.08, 0.0, 0.008, zf - 0.08, zf + 0.08, ch=0.002, col=False)
    M.tube(m["ringel"], (x, 0.008, zf), (x, YB - BH / 2 - 0.05, zf), 0.025, segs=14, col=False)
    yg = YB - BH / 2 - 0.05
    M.box(m["alu"], x - 0.03, x + 0.03, yg, yg + 0.012, zf - BT / 2 - 0.02, zf + BT / 2 + 0.02, ch=0.002, col=False)    # Gabel
    for s in (1, -1): M.box(m["alu"], x - 0.03, x + 0.03, yg, YB + 0.01, zf + s * (BT / 2 + 0.008), zf + s * (BT / 2 + 0.02), ch=0.002, col=False)
    M.box(m["gummi"], x - 0.028, x + 0.028, yg + 0.012, yg + 0.022, zf - BT / 2, zf + BT / 2, ch=0.002, col=False)
    if schief:
        M.xform(mk, None, (-x, 0, -zf)); M.xform(mk, np.array([[1, 0, 0], [0, math.cos(schief), -math.sin(schief)], [0, math.sin(schief), math.cos(schief)]]), (x, 0, zf))
    M.cols.append(("box", (x - 0.08, x + 0.08, 0.0, YB, zf - 0.08, zf + 0.08)))


def sockel(M, m, zf, rng, zust):
    """Handschranken-Lagersockel: Betonsockel, rostige Fussplatte, Rohrpfosten rot/weiss, Gusskopf mit Querhebel."""
    st = m["st"]; x = 0.0
    M.box(m["beton"], -0.27, 0.27, 0.0, 0.1, zf - 0.27, zf + 0.27, ch=0.015, col=False)
    M.box(m["stahl"], -0.17, 0.17, 0.1, 0.112, zf - 0.17, zf + 0.17, ch=0.003, col=False)
    for (dx, dz) in ((1, 1), (1, -1), (-1, 1), (-1, -1)):
        M.tube(m["guss"], (dx * 0.13, 0.112, zf + dz * 0.13), (dx * 0.13, 0.13, zf + dz * 0.13), 0.014, segs=6, col=False)
    def rohr(T, y0, y1, k0):
        y = y0; k = k0
        while y < y1 - 1e-3:                                             # Rohr 0,1 m im Quadrat, Bandagen rot/weiss je 0,13 m
            yb = min(y1, (math.floor((y - 0.112) / 0.13 + 1e-6) + 1) * 0.13 + 0.112)
            T.box(m["rostrot"] if k % 2 == 0 else m["sweiss"], -0.05, 0.05, y, yb, zf - 0.05, zf + 0.05, ch=0.006, col=False); y = yb; k += 1
    yk = 0.74; YKN = 0.45
    rohr(M, 0.112, YKN, 0)
    O = Mesh(); rohr(O, YKN, yk, int((YKN - 0.112) / 0.13))
    H = Mesh(); A = Mesh()                                               # Kopf (H) und Baumarm (A)
    H.box(m["guss"], -0.07, 0.07, yk, yk + 0.14, zf - 0.07, zf + 0.07, ch=0.008, col=False)                      # Gusskopf
    H.tube(m["guss"], (0, yk + 0.07, zf + 0.07), (0, yk + 0.07, zf + 0.1), 0.032, segs=6, col=False)              # Sechskant-Achsmutter
    H.tube(m["stahl"], (0, yk + 0.07, zf + 0.1), (0, yk + 0.07, zf + 0.115), 0.012, segs=8, col=False)
    H.tube(m["stahl"], (-0.07, yk + 0.08, zf), (-0.25, yk + 0.08, zf), 0.016, segs=10, col=False)                # Hebel zum Gegengewicht
    H.box(m["rostrot"], -0.4, -0.25, yk + 0.01, yk + 0.15, zf - 0.07, zf + 0.07, ch=0.008, col=False)            # Gegengewicht
    A.box(m["rostrot"], 0.07, 0.3, yk + 0.025, yk + 0.135, zf - 0.055, zf + 0.055, ch=0.006, col=False)          # Baumaufnahme
    A.box(m["stahl"], 0.3, 0.42, yk + 0.01, yk + 0.15, zf - 0.07, zf + 0.07, ch=0.008, col=False)               # Klemmkasten (leer, Baum fehlt)
    for xx in (0.12, 0.25):
        A.tube(m["guss"], (xx, yk + 0.135, zf), (xx, yk + 0.15, zf), 0.01, segs=6, col=False)
    if st:                                                               # Rostlaeufer unter Kopf/Muttern, Gruenbelag am Beton
        for _ in range(3 + 3 * st):
            xx = rng.uniform(-0.04, 0.04); L = rng.uniform(0.06, 0.2) * (1 + 0.4 * st); sz = rng.choice([-1, 1])
            O.box(m["laeuf"], xx - 0.005, xx + 0.005, yk - L, yk, zf + sz * 0.0505 - 0.0004, zf + sz * 0.0505 + 0.0004, ch=0.0, col=False)
        for (nx_, nz_) in ((1, 0), (-1, 0), (0, 1), (0, -1)):
            w_ = rng.uniform(0.2, 0.45); hh = rng.uniform(0.03, 0.07); ox = rng.uniform(-0.27 + w_ / 2, 0.27 - w_ / 2)
            if nx_: M.box(m["moos"], nx_ * 0.2706 - 0.0005, nx_ * 0.2706 + 0.0005, 0.0, hh, zf + ox - w_ / 2, zf + ox + w_ / 2, ch=0.0, col=False)
            else: M.box(m["moos"], ox - w_ / 2, ox + w_ / 2, 0.0, hh, zf + nz_ * 0.2706 - 0.0005, zf + nz_ * 0.2706 + 0.0005, ch=0.0, col=False)
    def rot_z(T, a, px, py):
        T.xform(({}, 0), None, (-px, -py, 0)); T.xform(({}, 0), np.array([[math.cos(a), -math.sin(a), 0], [math.sin(a), math.cos(a), 0], [0, 0, 1]]), (px, py, 0))
    if zust == "beschaedigt":                                            # Arm nach unten verbogen, Kopf schief
        rot_z(A, -math.radians(rng.uniform(12, 16)), 0.07, yk + 0.08); merge(H, A); rot_z(H, math.radians(rng.uniform(4, 6)), 0.0, yk)
        merge(O, H)
    elif zust == "zerstoert":                                            # Pfosten bei 0,45 geknickt, Kopf abgebrochen liegt am Boden
        a = math.radians(rng.uniform(16, 22)) * (1 if rng.random() < 0.5 else -1)
        Rk = np.array([[math.cos(a), -math.sin(a), 0], [math.sin(a), math.cos(a), 0], [0, 0, 1]]) @ np.array([[1, 0, 0], [0, math.cos(0.12), -math.sin(0.12)], [0, math.sin(0.12), math.cos(0.12)]])
        O.xform(({}, 0), None, (0, -YKN, -zf)); O.xform(({}, 0), Rk, (0, YKN, zf))                       # seitlich geknickt
        for j in range(6):                                               # Knickfalte: gezackte Blechlappen
            xx = rng.uniform(-0.05, 0.05); zz = zf + rng.choice([-1, 1]) * 0.05
            p0 = np.array([xx, YKN, zz]); M.tri(m["rostrot"], p0, p0 + np.array([0.02, rng.uniform(0.01, 0.04), 0.0]), p0 + np.array([-0.02, rng.uniform(0.01, 0.03), 0.0]))
            M.tri(m["rostrot"], p0 + np.array([-0.02, rng.uniform(0.01, 0.03), 0.0]), p0 + np.array([0.02, rng.uniform(0.01, 0.04), 0.0]), p0)
        rot_z(A, -math.radians(rng.uniform(20, 30)), 0.07, yk + 0.08); merge(H, A)
        H.xform(({}, 0), None, (0, -(yk + 0.07), -zf))
        H.xform(({}, 0), np.array([[1.0, 0, 0], [0, 0, -1.0], [0, 1.0, 0]]), (0, 0, 0))          # auf die Seite gekippt (Hebel bleibt waagerecht)
        ga = math.radians(rng.uniform(10, 25)); H.xform(({}, 0), np.array([[math.cos(ga), 0, math.sin(ga)], [0, 1, 0], [-math.sin(ga), 0, math.cos(ga)]]), (0, 0, 0))
        lo, hi = bounds(H); dz = -0.37 if zf > 0.01 else 0.37
        H.xform(({}, 0), None, (-(lo[0] + hi[0]) / 2 + rng.uniform(-0.05, 0.05), -lo[1] + 0.1 + 0.002 if False else -lo[1] + 0.002, zf + dz - (lo[2] + hi[2]) / 2))
        merge(M, H)
    else:
        merge(H, A); merge(O, H)
    merge(M, O)
    for _ in range(2 + st):
        cx = rng.choice([-1, 1]) * rng.uniform(0.28, 0.4); cz = float(np.clip(zf + rng.uniform(-0.2, 0.2), -0.45, 0.45))
        for _k in range(int(rng.integers(4, 8))):
            aa = rng.uniform(0, 2 * math.pi); hh = rng.uniform(0.06, 0.15); w = 0.006
            M.tri(m["gras"], (cx + math.cos(aa) * w, 0, cz + math.sin(aa) * w), (cx - math.cos(aa) * w, 0, cz - math.sin(aa) * w),
                  (cx + math.cos(aa + 1.6) * hh * 0.35, hh, cz + math.sin(aa + 1.6) * hh * 0.35), hint=np.array([math.cos(aa + 1.6), 0, math.sin(aa + 1.6)]))
    M.cols.append(("box", (-0.27, 0.27, 0.0, 0.1, zf - 0.27, zf + 0.27))); M.cols.append(("box", (-0.42, 0.42, 0.1, 0.9, zf - 0.08, zf + 0.08)))


def bounds(M):
    P_ = np.array([q for d in M.prims.values() for q in d["P"]]); return P_.min(0), P_.max(0)


def baue(form, lage, zust, out, grund=False):
    idb, w = FORMEN[form]
    zf = 0.0 if lage == "mitte" else (1 if lage == "vorn" else -1) * (0.5 - HALB[form] - 0.005)
    nm = idb if grund else "%s_%s%s" % (idb, lage, "" if zust == "heil" else "_" + zust)
    rng = np.random.default_rng(zlib.crc32(repr(("p72", form, lage, zust)).encode()))
    m = mats(zust); M = Mesh()
    extras = dict(block_masse=[w, 1, 1], lage=lage, zustand=zust, form=form, remaster_von_alt=True,
                  alt_masse_m=[3.952, 0.96, 0.6] if w == 4 else [0.935, 0.96, 0.56], braucht_strom=False, strom_fallback="keiner", verbrauch_w=0,
                  textur_quelle="fab-angeglichen:blue_metal_plate (Lack rot/weiss/anthrazit, Original ls_r3_* nur Messwert), cc0:metal_plate_02, cc0:rusty_metal_02, cc0:concrete_wall_006",
                  quellen=["Poly Haven CC0 blue_metal_plate, metal_plate_02, rusty_metal_02, concrete_wall_006; Ringel/Typenfeld prozedural"])
    if form == "sockel":
        sockel(M, m, zf, rng, zust)
        if zust in ("beschaedigt", "zerstoert"): M.einpassen((-0.5, -0.02, -0.5), (0.5, 1.0, 0.5), rand=0.0)
        os.environ["LS_COLNAME"] = "-colonly"
        return write_glb(os.path.join(out, nm + ".glb"), nm, M, extras=dict(extras, funktion="statisch",
                         zustand_info={"heil": "benutzt", "verwittert": "Rost, ausgeblichen", "beschaedigt": "Pfosten angefahren, leicht schief",
                                       "zerstoert": "Pfosten schief, Kopf verdreht"}[zust]))
    xa = -w / 2 + 0.4                                                    # Achse ueber dem Gehaeuse (alt: Gehaeuse ~0,4 vom linken Ende)
    gehaeuse(M, m, xa, zf, rng, delle=zust == "zerstoert")
    xs = w / 2 - 0.4
    L = w / 2 - 0.03 - xa
    stuetze(M, m, xs, zf, schief=math.radians(rng.uniform(5, 8)) * (1 if zf <= 0 else -1) if zust == "zerstoert" else (math.radians(2.5) if zust == "beschaedigt" else 0.0))
    B = Mesh()
    knick = (rng.uniform(0.55, 0.7) * L, math.radians(rng.uniform(11, 14)) * (1 if zf <= 0 else -1)) if zust == "beschaedigt" else None
    bruch = rng.uniform(0.38, 0.5) * L if zust == "zerstoert" else None
    baum(B, m, L, rng, knick=knick, bruch=bruch)
    gegengewicht(B, m, -0.3, -0.1)
    extras.update(schwenkraum_m=round(YB + L, 2))
    if zust == "zerstoert":                                              # Stumpf haengt, Reststueck liegt in der Zelle vor dem Gehaeuse
        a = math.radians(rng.uniform(5, 8)); Rz = np.array([[math.cos(-a), -math.sin(-a), 0], [math.sin(-a), math.cos(-a), 0], [0, 0, 1]])
        B.xform(({}, 0), Rz, (xa, YB, zf)); merge(M, B)
        R = Mesh(); Lr = L - bruch - 0.25; baum(R, m, Lr, rng, bruch=None, x_start=0.0)
        for j in range(5):                                               # Bruchkante am Reststueck (Anfang)
            yy = rng.uniform(-BH / 2, BH / 2); p0 = np.array([0.0, yy, rng.choice([-1, 1]) * BT / 2])
            R.tri(m["rot"], p0, p0 + np.array([-rng.uniform(0.02, 0.06), 0.01, 0.0]), p0 + np.array([0.0, 0.02, 0.0]))
            R.tri(m["rot"], p0 + np.array([0.0, 0.02, 0.0]), p0 + np.array([-rng.uniform(0.02, 0.06), 0.01, 0.0]), p0)
        R.cols[:] = []
        ga = math.radians(rng.uniform(3, 6)) * (1 if rng.random() < 0.5 else -1)
        R.xform(({}, 0), np.array([[math.cos(ga), 0, math.sin(ga)], [0, 1, 0], [-math.sin(ga), 0, math.cos(ga)]]), (0, 0, 0))
        R.xform(({}, 0), np.array([[1, 0, 0], [0, 0, -1.0], [0, 1.0, 0]]), (0, 0, 0))      # auf die Seite gekippt (liegt flach)
        lo, hi = bounds(R); dz = (-0.33 if zf >= 0 else 0.33) if abs(zf) > 0.01 else 0.33
        R.xform(({}, 0), None, (xa + 0.45 - lo[0], -lo[1] + 0.001, zf + dz - (lo[2] + hi[2]) / 2)); merge(M, R)
        M.cols.append(("box", (xa, xa + bruch, YB - 0.2, YB + 0.06, zf - 0.05, zf + 0.05)))
        lo, hi = bounds(M)
        M.einpassen((-w / 2, -0.02, -0.5), (w / 2, 1.0, 0.5), rand=0.0)
        os.environ["LS_COLNAME"] = "-colonly"
        return write_glb(os.path.join(out, nm + ".glb"), nm, M, extras=dict(extras, funktion="statisch", clips=[],
                         zustand_info="Baum abgebrochen, Stumpf haengt, Reststueck liegt in der Zelle, Gehaeuse verbeult, Stuetze schief"))
    os.environ["LS_COLNAME"] = "-col"
    T = 3.0; ks = [0.0, 0.25, 0.5, 0.75, 1.0]
    ang = [math.radians(85) * (1 - math.cos(math.pi * k)) / 2 for k in ks]
    q = [(0.0, 0.0, math.sin(a / 2), math.cos(a / 2)) for a in ang]
    anims = [dict(name="open", kanaele=[dict(node="blatt", path="rotation", values=q)], times=[k * T for k in ks]),
             dict(name="close", kanaele=[dict(node="blatt", path="rotation", values=q[::-1])], times=[k * T for k in ks])]
    return write_glb(os.path.join(out, nm + ".glb"), nm, M, parts={"blatt": B}, part_t={"blatt": [xa, YB, zf]}, anims=anims,
                     extras=dict(extras, funktion="animiert", clips=["open", "close"], ruhelage="zu", dauer_s=T, oeffnet="drehen_hoch",
                                 durchfahrt_m=round(xs - 0.08 - (xa + 0.27), 2)))


if __name__ == "__main__":
    os.makedirs(OUT, exist_ok=True)
    for f in _arg(2, list(FORMEN)):
        for l in _arg(3, ["mitte", "vorn", "hinten"]):
            for z in _arg(4, ZUSTAENDE):
                r = baue(f, l, z, OUT); print(r["name"], r["dreiecke"], round(r["bytes"] / 1e6, 2), "MB", flush=True)
        if not (len(sys.argv) > 3 and sys.argv[3]):
            print(baue(f, "mitte", "heil", OUT, grund=True)["name"])
