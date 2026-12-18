"""P83 Remaster Tor-Handkurbel (alte IDs ls_block_tor_handkurbel_{gross,klein}[_verbogen]_1x1, Original p15_kurbel.py / Git 276c12ff),
Block-Bauer 2, 18.12.; Lord 16.12. 17:36 "alte Bloecke behalten, nur AAA auf 10"; Skill ls-block-remaster; Master v19 Kap. 04c/04d.
Merkmale Original: blaugrau lackierte Wandplatte mit 4 rostigen Bolzen, Getriebekasten, Lagerbuchse, rostiger Kurbelarm mit Griff parallel
zur Welle und Endscheibe, separater Haltegriff links (zweite Hand); gross zusaetzlich Zahnrad oben links und seitliche Flanschleisten;
verbogen = Arm 14 Grad abgeknickt, Getriebe 2 cm versetzt. Mittelpunkt 1,10 m, Griffkreis 0,25 m, Clip crank_turn (Rolltore nutzen die IDs).
Neu: echtes Zahnrad-Profil, Sechskantbolzen mit Scheibe, runder Haltebuegel mit Fuessen an der Wand (alt schwebte er), Schmierfett an der
Welle, Warnaufkleber "HANDBETRIEB", CC0-Lack (metal_plate_02, Ton gemessen am alten Bild), Rost/Laeufer je Zustand; neu _verwittert.
Aufruf: python3 p83_handkurbel_alt.py <ausgabe>"""
import os, sys, math, zlib
import numpy as np
from PIL import Image, ImageDraw, ImageFilter
os.environ["LS_COLNAME"] = "-col"
from glbbau import Mat, Mesh, write_glb
import phmat as PH
from p77_jva_sicherheitstuer_alt import jp

OUT = sys.argv[1] if len(sys.argv) > 1 else "/tmp/p83"
H = 1.10; R = 0.25
LACK = (50, 54, 60)            # Render-Messung Pruefstelle v2: alt 92/101/112, neu war 110/125/140 -> x0,83, Pruefstelle v1: neu war heller/himmelblauer


def rz(a): c, s = math.cos(a), math.sin(a); return np.array([[c, -s, 0], [s, c, 0], [0, 0, 1]])


_M = {}
def mats(zust):
    if zust in _M: return _M[zust]
    st = {"heil": 0, "verwittert": 1, "verbogen": 2}[zust]
    m = dict(
        lack=PH.mat("metal_plate_02", 0.35, name="ls_hk_lack_%d" % st, tint=LACK, metal=0.15 - 0.05 * min(st, 1), rough=0.62, flach=0.6, ruhig=0.7, ausschnitt=(0.52, 0.18, 0.66, 0.42), rough_add=0.16 * st,
                    grau=(0.0, 0.4, 0.35)[st], dunkel=(1.0, 1.06, 1.0)[st],   # verwittert: ausgeblichen, stumpf
                    saat=11 + st),                                                                # Rost nur als Aufleger an Kanten/Bolzen/Fuge
        rost=PH.mat("rusty_metal_02", 0.4, name="ls_hk_rost_%d" % st, tint=(88, 66, 52), metal=0.5, rough=0.8, dunkel=(1.0, 1.05, 1.1)[st]),   # dunkelbraun, kein Ocker
        stahl=PH.mat("metal_plate_02", 0.3, name="ls_hk_stahl_%d" % st, tint=(108, 110, 112), metal=0.95, rough=0.5 + 0.06 * st, flach=0.7, ruhig=0.8, ausschnitt=(0.52, 0.18, 0.66, 0.42),
                     rost_von="rusty_metal_02", rost=(0.0, 0.12, 0.22)[st], rost_flecken=(0.0, 0.1, 0.18)[st], saat=21 + st),
        zahn=PH.mat("metal_plate_02", 0.3, name="ls_hk_zahn_%d" % st, tint=(52, 52, 54), metal=0.7, rough=0.55, dunkel=0.75, ausschnitt=(0.52, 0.18, 0.66, 0.42),
                    rost_von="rusty_metal_02", rost=(0.25, 0.35, 0.45)[st], rost_farbe=(0.30, 0.21, 0.16), saat=31 + st),   # dunkles Stahlgrau, angerostet
        stumpf=PH.mat("metal_plate_02", 0.3, name="ls_hk_stumpf_%d" % st, tint=(86, 88, 90), metal=0.75, rough=0.68 + 0.05 * st, dunkel=0.85, flach=0.7, ruhig=0.8,
                      ausschnitt=(0.52, 0.18, 0.66, 0.42), rost_von="rusty_metal_02", rost=(0.05, 0.15, 0.22)[st], saat=41 + st),   # gebuersteter stumpfer Stahl
        auflage=auflage_mat(st), schmutz=schmutz_mat(st),
        fett=PH.farbe("ls_hk_fett_%d" % st, (24, 21, 16), 0.22 + 0.1 * st, 0.0),
        schild=schild_mat(st))
    _M[zust] = m
    return m


def schild_mat(st):
    """Warnaufkleber gelb 'HANDBETRIEB' mit Drehpfeil (eigene Zeichnung), je Zustand verblasst, Ecken abgeloest, Kratzer."""
    W, Hh = 512, 256; rng = np.random.default_rng(83 + st)
    im = Image.new("RGB", (W, Hh), (228, 186, 38)); d = ImageDraw.Draw(im)
    d.rectangle((6, 6, W - 7, Hh - 7), outline=(20, 20, 20), width=8)
    d.arc((24, 40, 200, 216), 200, 500, fill=(20, 20, 20), width=16)
    d.polygon([(178, 92), (214, 136), (150, 140)], fill=(20, 20, 20))
    try:
        from PIL import ImageFont
        f = ImageFont.truetype("/usr/share/fonts/truetype/dejavu/DejaVuSans-Bold.ttf", 46)
    except Exception:
        f = None
    d.text((226, 70), "HAND-", fill=(20, 20, 20), font=f); d.text((226, 128), "BETRIEB", fill=(20, 20, 20), font=f)
    a = np.asarray(im, np.float32)
    k = (0.2, 0.32, 0.42)[st]                                                      # Ausbleichen + Schmutz (schon heil vergilbt)
    a = a * (1 - k) + np.array([180, 170, 140]) * k
    n = np.asarray(Image.fromarray((rng.random((16, 32)) * 255).astype(np.uint8)).resize((W, Hh), Image.BICUBIC), np.float32)[..., None] / 255
    a = a * (0.86 + 0.14 * n) * (1 - 0.1 * st)
    yy, xx = np.mgrid[0:Hh, 0:W].astype(np.float32); rd = np.minimum(np.minimum(xx, W - 1 - xx), np.minimum(yy, Hh - 1 - yy))
    ks = np.clip(1 - rd / 34.0, 0, 1)[..., None] * (0.45 + 0.15 * st) * (0.6 + 0.4 * n)               # Kantenschmutz
    a = a * (1 - ks) + np.array([70, 60, 44]) * ks
    im = Image.fromarray(np.clip(a, 0, 255).astype(np.uint8)); d = ImageDraw.Draw(im)
    for _ in range(4 + 8 * st):                                                    # Kratzer
        x, y = rng.uniform(0, W), rng.uniform(0, Hh); L = rng.uniform(20, 90); ang = rng.uniform(-0.4, 0.4)
        d.line((x, y, x + L * math.cos(ang), y + L * math.sin(ang)), fill=(150, 140, 118), width=int(rng.integers(1, 3)))
    if st:                                                                         # abgeloeste Ecke (helle Kleberflaeche)
        d.polygon([(W - 1, Hh - 1), (W - 1 - 120 * st, Hh - 1), (W - 1, Hh - 1 - 95 * st)], fill=(150, 146, 136))
    nm = Image.new("RGB", (8, 8), (128, 128, 255)); orm = Image.new("RGB", (8, 8), (255, 150, 0))
    m = Mat("ls_hk_schild_%d" % st, "x", custom=(jp(im), jp(nm), jp(orm)), metal=1.0, rough=1.0); m.noatlas = True
    return m


def auflage_mat(st):
    """Rost-Aufleger (RGBA, Alpha-Blend): Hof um einen Bolzen oben + verjuengter Laeufer nach unten; Spalte 2: Kantenband (Rost unten dicht).
    Gezeichnet in RGB + separatem Alpha (PIL-Fuellung ueberschreibt sonst Alpha), vormultipliziert weichgezeichnet."""
    rng = np.random.default_rng(830 + st); W, Hh = 512, 512; s = (0.5, 1.0, 1.0)[st]     # BB1 1812e: Laeufer im Spiel kaum sichtbar → kraeftiger
    al = Image.new("L", (W, Hh), 0); da = ImageDraw.Draw(al)
    # linke Haelfte: Bolzenhof + Laeufer (u 0..0,5)
    cx, cy = W * 0.25, Hh * 0.1
    for r_, v in ((52, 70), (36, 140), (24, 210)): da.ellipse((cx - r_, cy - r_ * 0.9, cx + r_, cy + r_ * 0.9), fill=int(v * s))
    for k in range(3):
        x0 = cx + rng.uniform(-26, 26); L_ = Hh * rng.lognormal(math.log(0.28 + 0.1 * st), 0.4); b0 = rng.uniform(9, 18); a0 = rng.uniform(110, 190) * s
        for j in range(14):                                                                          # Segmente: schmaler und blasser nach unten
            f0, f1 = j / 14, (j + 1) / 14
            pts = []
            for f in (f0, f1):
                y = cy + f * L_; w = b0 * (1 - 0.8 * f) * (0.8 + 0.4 * rng.random()); x = x0 + 5 * math.sin(f * 6 + k)
                pts.append((x - w, y, x + w))
            da.polygon([(pts[0][0], pts[0][1]), (pts[0][2], pts[0][1]), (pts[1][2], pts[1][1]), (pts[1][0], pts[1][1])], fill=int(a0 * (1 - f0) ** 1.6))
    # rechte Haelfte: Kantenband (v 0 = Unterkante), dichter Rost unten, ausfransend nach oben
    for xx in range(W // 2, W, 3):
        h = Hh * rng.lognormal(math.log(0.12 + 0.08 * st), 0.5)
        da.rectangle((xx, Hh - h, xx + 3, Hh), fill=int(rng.uniform(70, 170) * s))
    al = al.filter(ImageFilter.GaussianBlur(3))
    n = np.asarray(Image.fromarray((rng.random((64, 64)) * 255).astype(np.uint8)).resize((W, Hh), Image.BICUBIC), np.float32)[..., None] / 255
    col = np.array([118, 70, 40], np.float32) * (0.75 + 0.45 * n)                                       # dunkelbraun, fleckig
    A = np.asarray(al, np.float32) * (0.75 + 0.35 * n[..., 0])
    rgba = np.dstack([np.clip(col, 0, 255), np.clip(A, 0, 255)]).astype(np.uint8)
    import io
    b = io.BytesIO(); Image.fromarray(rgba, "RGBA").save(b, "PNG")
    nm = Image.new("RGB", (8, 8), (128, 128, 255)); orm = Image.new("RGB", (8, 8), (255, 235, 30))
    m = Mat("ls_hk_auflage_%d" % st, "x", custom=(b.getvalue(), jp(nm), jp(orm)), metal=1.0, rough=1.0, alpha=1.0); m.noatlas = True
    return m


def schmutz_mat(st):
    """Schmutz in Ecken/Fugen (RGBA ueber eine ganze Flaeche, UV 0..1): dunkel an Raendern und unten, wolkig."""
    rng = np.random.default_rng(840 + st); N = 256
    yy, xx = np.mgrid[0:N, 0:N].astype(np.float32) / N
    rd = np.minimum(np.minimum(xx, 1 - xx), np.minimum(yy, 1 - yy))
    n = np.asarray(Image.fromarray((rng.random((12, 12)) * 255).astype(np.uint8)).resize((N, N), Image.BICUBIC), np.float32) / 255
    a = (np.clip(1 - rd / 0.1, 0, 1) ** 1.5 * 0.9 + 0.35 * yy ** 3) * (0.6 + 0.6 * n) * (0.22, 0.6, 0.7)[st]
    col = np.zeros((N, N, 3), np.float32) + np.array([48, 42, 34]) * (0.8 + 0.4 * n[..., None])
    import io
    b = io.BytesIO(); Image.fromarray(np.dstack([col, np.clip(a, 0, 1) * 255]).astype(np.uint8), "RGBA").save(b, "PNG")
    nm = Image.new("RGB", (8, 8), (128, 128, 255)); orm = Image.new("RGB", (8, 8), (255, 240, 0))
    m = Mat("ls_hk_schmutz_%d" % st, "x", custom=(b.getvalue(), jp(nm), jp(orm)), metal=1.0, rough=1.0, alpha=1.0); m.noatlas = True
    return m


def quad(M, mat, x0, x1, y0, y1, z, u0, u1, v0, v1):
    M.tri(mat, (x0, y0, z), (x1, y0, z), (x1, y1, z), hint=np.array([0, 0, 1.0]), uvs=[(u0, v1), (u1, v1), (u1, v0)])
    M.tri(mat, (x0, y0, z), (x1, y1, z), (x0, y1, z), hint=np.array([0, 0, 1.0]), uvs=[(u0, v1), (u1, v0), (u0, v0)])


def sweep(M, mat, pts, r, ref=(1, 0, 0), nv=12):
    """Rundprofil entlang einer 3D-Kurve (ohne Segmentkerben); ref steht senkrecht zur Kurvenebene."""
    pts = np.asarray(pts, float); T = np.gradient(pts, axis=0); T /= np.maximum(np.linalg.norm(T, axis=1, keepdims=True), 1e-9)
    ref = np.asarray(ref, float); P = []; UV = []
    for j in range(nv + 1):
        b = 2 * math.pi * j / nv; row = []
        for p, t in zip(pts, T):
            B = np.cross(t, ref); B /= max(np.linalg.norm(B), 1e-9); N = np.cross(B, t)
            row.append(p + r * (math.cos(b) * N + math.sin(b) * B))
        P.append(row); UV.append([(k / max(len(pts) - 1, 1) * 0.4, j / nv * 0.08) for k in range(len(pts))])
    M.gitter(mat, P, UV)


def zahnrad(M, mat, cx, cy, z0, z1, r_fuss, r_kopf, n):
    """Stirnrad als extrudiertes Profil (Trapezzaehne), Deckel als Faecher."""
    pts = []
    for k in range(n):
        a0 = 2 * math.pi * k / n; s = 2 * math.pi / n
        for (f, r) in ((0.0, r_fuss), (0.18, r_kopf), (0.5, r_kopf), (0.68, r_fuss)):
            a = a0 + f * s; pts.append((cx + r * math.cos(a), cy + r * math.sin(a)))
    pts.append(pts[0])
    for (a, b) in zip(pts, pts[1:]):
        M.tri(mat, (a[0], a[1], z0), (b[0], b[1], z0), (b[0], b[1], z1), hint=np.array([a[0] - cx, a[1] - cy, 0]), uvs=[(0, 0), (0.02, 0), (0.02, 0.02)])
        M.tri(mat, (a[0], a[1], z0), (b[0], b[1], z1), (a[0], a[1], z1), hint=np.array([a[0] - cx, a[1] - cy, 0]), uvs=[(0, 0), (0.02, 0.02), (0, 0.02)])
        uv = lambda p: ((p[0] - cx) * 2 + 0.5, (p[1] - cy) * 2 + 0.5)
        M.tri(mat, (cx, cy, z1), (a[0], a[1], z1), (b[0], b[1], z1), hint=np.array([0, 0, 1.0]), uvs=[uv((cx, cy)), uv(a), uv(b)])


def bolzen(M, m, x, y, z):
    M.tube(m["stumpf"], (x, y, z), (x, y, z + 0.003), 0.017, segs=16, col=False)                       # Scheibe
    M.tube(m["rost"], (x, y, z + 0.003), (x, y, z + 0.013), 0.012, segs=6, col=False)                   # Sechskant
    M.tube(m["rost"], (x, y, z + 0.013), (x, y, z + 0.02), 0.006, segs=8, col=False)                    # Gewindeende


def kurbel(name, gross, zust, out):
    verbogen = zust == "verbogen"; m = mats(zust); M = Mesh(); pv = Mesh(); rng = np.random.default_rng(zlib.crc32(name.encode()))
    pw, ph, gx, gz = (0.24, 0.50, 0.19, 0.16) if gross else (0.17, 0.40, 0.12, 0.09)
    zt = 0.19 if gross else 0.165; ox = 0.02 if verbogen else 0.0
    M.box(m["lack"], -pw, pw, H - ph / 2, H + ph / 2, 0.0, 0.03, ch=0.008)                                # Wandplatte
    for sx in (-1, 1):
        for sy in (-1, 1):
            bolzen(M, m, sx * (pw - 0.035), H + sy * (ph / 2 - 0.035), 0.03)
            bx_, by_ = sx * (pw - 0.035), H + sy * (ph / 2 - 0.035); lw = 0.07; lh = min(0.24, by_ - (H - ph / 2) + 0.01)
            quad(M, m["auflage"], bx_ - lw / 2, bx_ + lw / 2, by_ - lh + 0.01, by_ + 0.012, 0.0303, 0.0, 0.5, 0.0, min(1.0, lh / 0.24))   # Rosthof + Laeufer
    quad(M, m["auflage"], -pw + 0.004, pw - 0.004, H - ph / 2 + 0.004, H - ph / 2 + 0.06, 0.0304, 0.5, 1.0, 0.0, 1.0)                  # Rost an der Unterkante
    M.box(m["lack"], -gx + ox, gx + ox, H - gx * 0.95, H + gx * 0.95, 0.03, 0.03 + gz, ch=0.014)            # Getriebekasten
    M.box(m["lack"], -gx + ox - 0.006, gx + ox + 0.006, H - gx * 0.95 - 0.006, H + gx * 0.95 + 0.006, 0.03 + gz * 0.62, 0.03 + gz * 0.66, ch=0.002, col=False)   # Deckelfuge/Flansch
    zg = 0.03 + gz + 0.0006
    quad(M, m["schmutz"], -gx + ox + 0.004, gx + ox - 0.004, H - gx * 0.95 + 0.004, H + gx * 0.95 - 0.004, zg - 0.0002, 0.0, 1.0, 0.0, 1.0)
    quad(M, m["schmutz"], -pw + 0.004, pw - 0.004, H - ph / 2 + 0.004, H + ph / 2 - 0.004, 0.0301, 0.0, 1.0, 0.0, 1.0)
    quad(M, m["auflage"], -gx + ox + 0.006, gx + ox - 0.006, H - gx * 0.95 + 0.004, H - gx * 0.95 + 0.05, zg, 0.5, 1.0, 0.0, 1.0)       # Rost unten am Deckel
    for sx in (-1, 1):
        quad(M, m["auflage"], ox + sx * (gx - 0.02) - 0.025, ox + sx * (gx - 0.02) + 0.025, H + gx * 0.95 - 0.13, H + gx * 0.95 - 0.008, zg, 0.0, 0.5, 0.0, 0.8)   # Laeufer von Deckelschrauben
    for sx in (-1, 1):
        for sy in (-1, 1): M.tube(m["stumpf"], (ox + sx * (gx - 0.02), H + sy * (gx * 0.95 - 0.02), 0.03 + gz), (ox + sx * (gx - 0.02), H + sy * (gx * 0.95 - 0.02), 0.03 + gz + 0.005), 0.007, segs=6, col=False)
    M.tube(m["lack"], (ox, H, 0.03 + gz), (ox, H, zt - 0.03), 0.05, segs=24, col=False)                    # Lagerbuchse
    M.tube(m["lack"], (ox, H, zt - 0.03), (ox, H, zt - 0.02), 0.05, r1=0.042, segs=24, col=False)          # Fase
    M.tube(m["fett"], (ox, H, zt - 0.02), (ox, H, zt - 0.017), 0.039, segs=24, col=False)                   # Schmierfett-Kragen
    M.tube(m["stumpf"], (ox, H, zt - 0.02), (ox, H, zt), 0.032, segs=20, col=False)                        # Wellenstumpf
    # Warnaufkleber auf dem Getriebedeckel ueber der Buchse
    sy0, sy1 = (H + 0.095, H + 0.14) if gross else (H + 0.066, H + 0.093)                      # Pruefstelle: halb so gross
    sxo = ox - (0.06 if gross else 0.035)
    sw = (sy1 - sy0) * 2; zf = 0.03 + gz + 0.0008
    M.tri(m["schild"], (sxo - sw / 2, sy0, zf), (sxo + sw / 2, sy0, zf), (sxo + sw / 2, sy1, zf), hint=np.array([0, 0, 1.0]), uvs=[(0, 1), (1, 1), (1, 0)])
    M.tri(m["schild"], (sxo - sw / 2, sy0, zf), (sxo + sw / 2, sy1, zf), (sxo - sw / 2, sy1, zf), hint=np.array([0, 0, 1.0]), uvs=[(0, 1), (1, 0), (0, 0)])
    if gross:
        zahnrad(M, m["zahn"], -0.12, H + 0.22, 0.04, 0.07, 0.095, 0.118, 16)                          # Zahnrad oben links
        M.tube(m["rost"], (-0.12, H + 0.22, 0.07), (-0.12, H + 0.22, 0.082), 0.024, segs=6, col=False)   # Mutter
        M.tube(m["stumpf"], (-0.12, H + 0.22, 0.03), (-0.12, H + 0.22, 0.04), 0.03, segs=16, col=False)
        for sx in (-1, 1): M.box(m["lack"], sx * (pw - 0.03) - 0.012, sx * (pw - 0.03) + 0.012, H - ph / 2, H + ph / 2, 0.03, 0.12, ch=0.004, col=False)
    # Haltebuegel (zweite Hand): rund gebogen, mit zwei Fussplatten an der Wand (alt schwebte der Griff 3 cm vor der Wand)
    hx = -(gx + 0.1)
    bog = [(hx, H - 0.10, 0.008), (hx, H - 0.10, 0.09)]
    for a in np.linspace(0, math.pi / 2, 6)[1:]: bog.append((hx, H - 0.06 - 0.04 * math.cos(a), 0.09 + 0.04 * math.sin(a)))
    for a in np.linspace(math.pi / 2, math.pi, 6)[1:]: bog.append((hx, H + 0.06 - 0.04 * math.cos(a), 0.09 + 0.04 * math.sin(a)))
    bog.append((hx, H + 0.10, 0.008))
    feinb = []
    for p, q in zip(bog, bog[1:]):
        for t in np.linspace(0, 1, 4)[:-1]: feinb.append(tuple(np.asarray(p) * (1 - t) + np.asarray(q) * t))
    feinb.append(bog[-1])
    sweep(M, m["stumpf"], feinb, 0.013, ref=(1, 0, 0))
    for yy in (H - 0.10, H + 0.10):
        M.box(m["lack"], hx - 0.03, hx + 0.03, yy - 0.03, yy + 0.03, 0.0, 0.008, ch=0.002, col=False)
        for sx in (-1, 1): M.tube(m["rost"], (hx + sx * 0.02, yy, 0.008), (hx + sx * 0.02, yy, 0.014), 0.005, segs=6, col=False)
    M.cols.append(("box", (-pw, pw, H - ph / 2, H + ph / 2, 0.0, 0.03 + gz)))
    # drehender Teil (Ursprung = Wellenmittelpunkt)
    pv.tube(m["stumpf"], (0, 0, 0.0), (0, 0, 0.05), 0.04, segs=20, col=False)
    pv.tube(m["stumpf"], (0, 0, 0.05), (0, 0, 0.056), 0.04, r1=0.03, segs=20, col=False)
    pv.tube(m["rost"], (0, 0, 0.056), (0, 0, 0.062), 0.012, segs=6, col=False)                           # Sicherungsmutter
    mk = pv.mark()
    L = 0.17 if verbogen else R + 0.015
    sweep(pv, m["rost"], [(x, 0.0, 0.026) for x in np.linspace(0.02, L, 6)], 0.014, ref=(0, 0, 1), nv=10)   # Arm (Rundstahl)
    pv.tube(m["rost"], (0.0, 0, 0.012), (0.0, 0, 0.04), 0.022, segs=14, col=False)                        # Nabe des Arms
    gp = np.array([R, 0.0, 0.08])
    def griff(xg):
        pv.tube(m["rost"], (xg, 0, 0.012), (xg, 0, 0.026), 0.016, segs=12, col=False)
        pv.tube(m["stahl"], (xg, 0, 0.026), (xg, 0, 0.14), 0.016, segs=14, col=False)                     # Griffhuelse, blankgegriffen
        pv.tube(m["stumpf"], (xg, 0, 0.14), (xg, 0, 0.15), 0.022, r1=0.018, segs=14, col=False)            # Endscheibe
    if verbogen:
        mk2 = pv.mark()
        sweep(pv, m["rost"], [(x, 0.0, 0.026) for x in np.linspace(0.15, 0.27, 4)], 0.014, ref=(0, 0, 1), nv=10)
        griff(0.255)
        ang = math.radians(14); p = np.array([0.15, 0, 0]); Rm = rz(ang); pv.xform(mk2, Rm, tuple(p - Rm @ p))
        gp = Rm @ (np.array([0.255, 0, 0.08]) - p) + p
    else:
        griff(R)
    kw = []; n = 8
    for i in range(n + 1):
        a = -2 * math.pi * i / n; kw.append([0, 0, math.sin(a / 2), math.cos(a / 2)])
    empties = [dict(name="ls_crank_grip", parent="ls_crank_pivot", t=[round(float(v), 4) for v in gp], extras=dict(griff_radius_m=R, griff_laenge_m=0.12, griff_dicke_m=0.032)),
               dict(name="ls_crank_hold", parent=name, t=[hx, H, 0.13], extras=dict(art="zweite_hand"))]
    anims = [dict(name="crank_turn", node="ls_crank_pivot", path="rotation", times=[i / n for i in range(n + 1)], values=kw)]
    extras = dict(art="tor_handkurbel", wellen_achse="+Z", mittelpunkt_hoehe_m=H, griff_radius_m=R, drehrichtung_auf="uhrzeigersinn",
                  zustand={"heil": "intakt", "verwittert": "verwittert", "verbogen": "verbogen"}[zust], clip="crank_turn", clip_dauer_s=1.0,
                  braucht_strom=False, strom_fallback="keiner", verbrauch_w=0, funktion="animiert", clips=["crank_turn"], anbauteil=True,
                  remaster_von_alt=True, textur_quelle="cc0:polyhaven metal_plate_02 + rusty_metal_02 (Original: eigene Schmutztextur)",
                  quellen=["Poly Haven CC0 metal_plate_02, rusty_metal_02"])
    r = write_glb(os.path.join(out, name + ".glb"), name, M, parts={"ls_crank_pivot": pv}, part_t={"ls_crank_pivot": (ox, H, zt)}, anims=anims, empties=empties, extras=extras)
    print(r["name"], r["dreiecke"], round(r["bytes"] / 1e6, 2), "MB", flush=True)


if __name__ == "__main__":
    os.makedirs(OUT, exist_ok=True)
    for g in (False, True):
        gn = "gross" if g else "klein"
        kurbel("ls_block_tor_handkurbel_%s_1x1" % gn, g, "heil", OUT)
        kurbel("ls_block_tor_handkurbel_%s_verbogen_1x1" % gn, g, "verbogen", OUT)
        kurbel("ls_block_tor_handkurbel_%s_1x1_verwittert" % gn, g, "verwittert", OUT)
