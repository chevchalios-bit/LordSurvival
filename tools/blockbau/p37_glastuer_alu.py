"""P37 Alu-Glastueren (Ladeneingang Tankstellen-Shop, Laeden, Praxen) als eigene Bloecke im Blockraster (Block-Bauer 2, 16.12.;
Planer TK Shop-Eingang, Master v19 Kap. 04d, S23). Der Block ist die Oeffnung (ganze Zellen), Laibung = Nachbar-Wandbloecke.
Bauarten:
  dreh_1x2    einfluegelige Rahmentuer, Ganzglas mit Sockelfeld, Stossgriff Edelstahl, Obentuerschliesser innen
  dreh_2x2    zweifluegelig (Stulp), beide Fluegel im selben Clip ("blatt", "blatt2")
  schiebe_3x2 automatische Schiebetuer: Seitenteile fest, zwei Fluegel laufen vor die Seitenteile (Translation), Antriebskasten oben
Knoten (Spielvertrag): Wurzel <id> + "<id>-col", Fluegel "blatt"/"blatt-col" (+ "blatt2"), Clips open/close, Ruhelage zu.
Aufschlag Drehtuer: vorn -> nach aussen (+z), mitte/hinten -> nach innen (-z); Schiebetuer haengt auf der Innenseite der Zarge.
Zustaende: heil, verwittert (Staub, matte Eloxal, Aufkleber verblichen), beschaedigt (Glas gesprungen, Sockelblech eingedrueckt),
zerstoert (Glas zerbrochen bis auf Scherben im Rahmen, Fluegel verkantet - bleibt in der Zelle, Lord 16.12. 14:07).
Varianten (Profilfarbe): eloxal_natur, anthrazit, weiss, bronze, rot (Markenfarbe frei waehlbar).
IDs: ls_block_glastuer_alu_<variante>_<bauart>_<lage>[_zustand]
Aufruf: python p37_glastuer_alu.py <ausgabe> [varianten] [bauarten] [lagen] [zustaende]"""
import zlib
import os, sys, math, json
import numpy as np
from PIL import Image, ImageDraw, ImageFont, ImageFilter
os.environ.setdefault("LS_COLNAME", "-col")
from glbbau import Mesh, write_glb, Mat
import phmat as PH

OUT = sys.argv[1] if len(sys.argv) > 1 else "/tmp/p37"
def _arg(i, alle): return sys.argv[i].split(",") if len(sys.argv) > i and sys.argv[i] else alle

VARIANTEN = {"eloxal_natur": None, "anthrazit": (56, 60, 64), "weiss": (226, 228, 224), "bronze": (92, 72, 50), "rot": (156, 30, 28)}
BAUARTEN = {"dreh_1x2": 1, "dreh_2x2": 2, "schiebe_3x2": 3}
LAGEN = {"mitte": 0.0, "vorn": 0.44, "hinten": -0.44}
ZUSTAENDE = ["heil", "verwittert", "beschaedigt", "zerstoert"]
ZB, ZT = 0.04, 0.10          # Zarge Ansicht / Tiefe (schmal: lichter Durchgang >= 0,80 m bei offenem Fluegel)
FB, FT = 0.085, 0.05         # Fluegelrahmen Ansicht / Tiefe
SOCKEL = 0.24                # Sockelfeld unten (Trittschutz)
GD = 0.010                   # Glasdicke (VSG)
AUS = (0.346, 0.196, 0.502, 0.352)   # fugenfreies Blechfeld aus metal_plate_02 (gespiegelt gekachelt, keine Plattenstoesse auf Profilen)


def _font(px):
    for f in ("/usr/share/fonts/truetype/dejavu/DejaVuSans-Bold.ttf", "/usr/share/fonts/dejavu/DejaVuSans-Bold.ttf"):
        if os.path.exists(f): return ImageFont.truetype(f, px)
    return ImageFont.load_default()


def aufkleber(verw):
    """Tueraufkleber: Oeffnungszeiten + DRUECKEN, selbst gezeichnet (Lore: LANDTANK-Shop)."""
    n = 512; im = Image.new("RGB", (n, n), (240, 240, 236)); d = ImageDraw.Draw(im)
    d.rectangle((0, 0, n, 92), fill=(18, 92, 52)); d.text((24, 18), "LANDTANK", font=_font(52), fill=(250, 250, 245))
    d.text((24, 112), "Shop & Bistro", font=_font(40), fill=(30, 30, 30))
    y = 182
    for t in ("Mo–Fr  6–22 Uhr", "Sa       7–22 Uhr", "So       8–20 Uhr"):
        d.text((24, y), t, font=_font(36), fill=(40, 40, 40)); y += 52
    d.line((24, 392, n - 24, 392), fill=(170, 40, 36), width=3); d.text((110, 410), "DRÜCKEN", font=_font(56), fill=(170, 40, 36))   # dezent: rote Schrift statt Rotfeld (BB1-Spielbild)
    if verw:
        a = np.asarray(im, np.float32); rng = np.random.default_rng(7)
        a = a * 0.8 + 255 * 0.2 * np.array([0.95, 0.93, 0.85])                     # verblichen
        fl = Image.fromarray((rng.random((64, 64)) * 255).astype(np.uint8)).resize((n, n), Image.BILINEAR).filter(ImageFilter.GaussianBlur(6))
        a *= (0.86 + 0.14 * np.asarray(fl, np.float32)[..., None] / 255.0)
        im = Image.fromarray(np.clip(a, 0, 255).astype(np.uint8))
    nm = Image.new("RGB", (16, 16), (128, 128, 255)); o = Image.new("RGB", (16, 16), (255, 170, 0))
    m = Mat("ls_glastuer_aufkleber%s" % ("_alt" if verw else ""), "ls_glastuer_aufkleber", custom=(PH._jpg(im, 512), PH._jpg(nm, 16), PH._jpg(o, 16)), metal=0.0, rough=1.0, uv=1.0)
    m.noatlas = True
    return m


_GM = {}


def glasschmutz(zust):
    """Alphamaske fuer das Glasfeld (UV 0..1 ueber das Feld): Staubsaum unten, Fingerabdruecke/Wischer in Hand- und Ellbogenhoehe,
    eingetrocknete Regentropfen (verwittert). Eigene Textur, keine Fremdquelle."""
    if zust in _GM: return _GM[zust]
    import io
    W = 512; rng = np.random.default_rng(zlib.crc32(("glas" + zust).encode()))
    yy, xx = np.mgrid[0:W, 0:W].astype(np.float32) / W; Y = 1 - yy
    def rs(c, sd):
        r = np.random.default_rng(sd).random((c, c)).astype(np.float32)
        return np.asarray(Image.fromarray((r * 255).astype(np.uint8)).resize((W, W), Image.BICUBIC), np.float32) / 255
    st = {"heil": 0.25, "verwittert": 0.55, "beschaedigt": 0.7, "zerstoert": 0.8}[zust]
    v = np.clip((0.025 + 0.06 * st * (0.4 + rs(6, 1)) - Y) / 0.05, 0, 1.3)                       # Staub-/Spritzsaum unten
    for _ in range(int(8 * st) + 2):                                                           # Fingerabdruecke (kleine Ovale, gehaeuft)
        cx, cy = rng.uniform(0.05, 0.95), rng.uniform(0.15, 0.7)
        for _k in range(int(rng.integers(2, 5))):
            px, py = cx + rng.normal(0, 0.03), cy + rng.normal(0, 0.03)
            v += 0.9 * np.exp(-(((xx - px) / 0.012) ** 2 + ((Y - py) / 0.017) ** 2))
    if st >= 0.5:
        for _ in range(2):                                                                      # Wischer (Bogen)
            cx, cy, r = rng.uniform(0.2, 0.8), rng.uniform(0.3, 0.8), rng.uniform(0.15, 0.3)
            d = np.abs(np.hypot(xx - cx, Y - cy) - r); v += 0.6 * np.exp(-(d / 0.012) ** 2) * (rs(10, 5) > 0.45)
        v += 0.7 * (rs(160, 9) > 0.965) * (rs(4, 11) > 0.5)                                     # eingetrocknete Tropfen
    v *= 0.5 + 0.8 * rs(50, 3)
    alpha = (v > 0.55 + 0.7 * np.random.default_rng(4).random((W, W))).astype(np.uint8)
    rgb = np.zeros((W, W, 3), np.uint8); rgb[:] = (168, 166, 158)
    dunkel = Y < 0.15; rgb[dunkel] = (112, 104, 90)
    b = io.BytesIO(); Image.fromarray(np.concatenate([rgb, alpha[..., None] * 255], 2), "RGBA").save(b, "PNG")
    nm = Image.new("RGB", (8, 8), (128, 128, 255)); o = Image.new("RGB", (8, 8), (255, 210, 0))
    m = Mat("ls_glas_schmutz_%s" % zust, "x", custom=(b.getvalue(), PH._jpg(nm, 8), PH._jpg(o, 8)), metal=0.0, rough=1.0, alpha="mask", uv=1.0)
    m.noatlas = True; _GM[zust] = m
    return m


def kleber_leiste(verw, art):
    """Kleine Aufkleber (selbst gezeichnet, erfundene Zeichen): art 'zahlung' = Kartenzahlung/Videoueberwachung, 'auto' = runder
    Hinweis Automatische Tuer."""
    k = ("kl", verw, art)
    if k in _GM: return _GM[k]
    if art == "zahlung":
        im = Image.new("RGB", (512, 256), (236, 236, 232)); d = ImageDraw.Draw(im)
        for i, (bg, fg, t) in enumerate((((24, 60, 140), (250, 250, 250), "KARTE"), ((200, 40, 36), (250, 250, 250), "PAY"), ((30, 30, 30), (250, 210, 40), "TANK+"))):
            x0 = 14 + i * 120; d.rounded_rectangle((x0, 20, x0 + 108, 110), 12, fill=bg); d.text((x0 + 10, 48), t, font=_font(28), fill=fg)
        d.rounded_rectangle((376, 20, 498, 236), 14, fill=(250, 200, 30)); d.ellipse((398, 40, 476, 118), outline=(20, 20, 20), width=8)
        d.rectangle((420, 70, 470, 92), fill=(20, 20, 20)); d.text((388, 140), "VIDEO", font=_font(28), fill=(20, 20, 20)); d.text((394, 176), "ÜBERW.", font=_font(24), fill=(20, 20, 20))
        d.text((16, 140), "Wir akzeptieren", font=_font(30), fill=(40, 40, 40)); d.text((16, 186), "alle Karten", font=_font(30), fill=(40, 40, 40))
    else:
        im = Image.new("RGB", (256, 256), (236, 236, 232)); d = ImageDraw.Draw(im)
        d.ellipse((4, 4, 252, 252), fill=(200, 40, 36)); d.ellipse((30, 30, 226, 226), fill=(240, 240, 236))
        d.text((44, 92), "AUTOMATIK", font=_font(28), fill=(200, 40, 36)); d.text((80, 132), "TÜR", font=_font(34), fill=(30, 30, 30))
    if verw:
        a = np.asarray(im, np.float32) * 0.82 + 255 * 0.18 * np.array([0.95, 0.92, 0.82]); im = Image.fromarray(np.clip(a, 0, 255).astype(np.uint8))
    nm = Image.new("RGB", (8, 8), (128, 128, 255)); o = Image.new("RGB", (8, 8), (255, 160, 0))
    m = Mat("ls_glastuer_kleber_%s%s" % (art, "_alt" if verw else ""), "x", custom=(PH._jpg(im, im.size[0], 90), PH._jpg(nm, 8), PH._jpg(o, 8)), metal=0.0, rough=1.0, uv=1.0)
    m.noatlas = True; _GM[k] = m
    return m


def _quad_uv(B, mat, x0, x1, y0, y1, z, s):
    A, Bp, C, D = (x0, y0, z), (x1, y0, z), (x1, y1, z), (x0, y1, z)
    u0, u1 = (0, 1) if s > 0 else (1, 0)
    B.tri(mat, A, Bp, C, hint=np.array([0, 0, float(s)]), uvs=[(u0, 1), (u1, 1), (u1, 0)])
    B.tri(mat, A, C, D, hint=np.array([0, 0, float(s)]), uvs=[(u0, 1), (u1, 0), (u0, 0)])


def mats(v, zust):
    verw = zust != "heil"; tint = VARIANTEN[v]
    t_ = (178, 181, 183) if tint is None else tint           # Eloxal natur = helles Silber, sonst Pulverlack
    # Profil: Originalset der alten Alu-Bloecke (CC0, alt_texturen_cc0), fleckenfreier Ausschnitt gespiegelt; Eloxal = gleiche Struktur, silbern, leicht metallisch
    profil = PH.mat("alu_profil_anthrazit_pulverlack", 0.5, ausschnitt=(0.1, 0.35, 0.9, 0.9), name="ls_alu_%s%s" % (v, "_alt" if verw else ""), tint=t_, n=512,
                    metal=0.75 if tint is None else 0.0, flach=(0.85 if tint is None else 0.55) if not verw else (0.7 if tint is None else 0.35), rough_add=(0.0 if tint is None else 0.1) + (0.1 if verw else 0.0), dunkel=1.0 if not verw else 0.9)
    glas = PH.farbe("ls_glas_klar%s" % ("_alt" if verw else ""), (150, 168, 162) if not verw else (128, 132, 124), rough=0.05 if not verw else 0.3)
    glas.alpha = 0.3 if not verw else 0.42; glas.double = True
    riss = PH.farbe("ls_glas_riss", (236, 240, 238), rough=0.3); riss.alpha = 0.75; riss.double = True
    sockel = PH.mat("alu_profil_anthrazit_pulverlack", 0.5, ausschnitt=(0.1, 0.35, 0.9, 0.9), name="ls_alu_sockel%s" % ("_alt" if verw else ""), n=512, tint=(168, 170, 169),
                    metal=0.7, flach=0.85 if not verw else 0.7, rough_add=0.05 if not verw else 0.15, dunkel=1.0 if not verw else 0.85)
    return dict(profil=profil, glas=glas, riss=riss, sockel=sockel,
                edel=PH.farbe("ls_beschlag_edelstahl", (168, 170, 168), rough=0.28, metal=1.0),
                schwarz=PH.farbe("ls_kunststoff_schwarz", (22, 22, 22), rough=0.6),
                gummi=PH.farbe("ls_dichtung_schwarz", (16, 16, 16), rough=0.9),
                kleber=aufkleber(verw), schmutz=glasschmutz(zust), zahlung=kleber_leiste(verw, "zahlung"), auto=kleber_leiste(verw, "auto"))


def risse(M, m, gx0, gx1, gy0, gy1, z, rng, stark=False):
    """Sprungbild: Einschlagpunkt mit radialen Rissen + zwei Ringen (duenne Streifen auf dem Glas, beidseitig sichtbar)."""
    cx, cy = rng.uniform(gx0 + 0.15, gx1 - 0.15), rng.uniform(gy0 + 0.25, min(gy1 - 0.2, gy0 + 1.2))
    def strich(a, b, w=0.0018):
        a, b = np.array(a), np.array(b); d = b - a; L = np.linalg.norm(d)
        if L < 1e-4: return
        nx = np.array([-d[1], d[0]]) / L * w
        for zz in (z + GD / 2 + 0.0004, z - GD / 2 - 0.0004):
            M.quad(m["riss"], (a[0] - nx[0], a[1] - nx[1], zz), (b[0] - nx[0], b[1] - nx[1], zz), (b[0] + nx[0], b[1] + nx[1], zz), (a[0] + nx[0], a[1] + nx[1], zz), hint=np.array([0, 0, 1.0 if zz > z else -1.0]))
    nr = int(rng.integers(9, 14)) if stark else int(rng.integers(6, 10))
    ends = []
    for k in range(nr):
        ang = 2 * math.pi * k / nr + rng.uniform(-0.25, 0.25); L = rng.uniform(0.25, 0.9 if stark else 0.6)
        p = np.array([cx, cy]); pts = [p.copy()]
        for s in range(5):
            ang += rng.uniform(-0.25, 0.25); q = p + L / 5 * np.array([math.cos(ang), math.sin(ang)])
            q[0] = min(max(q[0], gx0 + 0.003), gx1 - 0.003); q[1] = min(max(q[1], gy0 + 0.003), gy1 - 0.003)
            strich(p, q); p = q; pts.append(p.copy())
        ends.append(pts)
    for ring in (0.08, 0.2) if not stark else (0.07, 0.17, 0.33):
        for k in range(nr):
            a, b = ends[k], ends[(k + 1) % nr]
            i = min(len(a) - 1, max(1, int(ring / 0.12)))
            strich(a[i], b[i], 0.0014)


def scherben(M, m, gx0, gx1, gy0, gy1, z, rng):
    """Zerbrochenes Glas: nur zackige Scherben bleiben im Rahmen stecken (umlaufend), Mitte offen."""
    rand = []
    W, H = gx1 - gx0, gy1 - gy0
    per = 2 * (W + H)
    def pkt(t):
        t = t % per
        if t < W: return (gx0 + t, gy0), (0, 1)
        if t < W + H: return (gx1, gy0 + t - W), (-1, 0)
        if t < 2 * W + H: return (gx1 - (t - W - H), gy1), (0, -1)
        return (gx0, gy1 - (t - 2 * W - H)), (1, 0)
    ecken = [0.0, W, W + H, 2 * W + H]
    t = rng.uniform(0, 0.05)
    while t < per - 0.02:
        L = rng.uniform(0.04, 0.22); (p, inw) = pkt(t); (q, inw2) = pkt(t + L)
        if inw != inw2 or rng.random() < 0.18: t += L; continue          # Kante leer gebrochen
        nahe = min(abs(t - e) for e in ecken + [per])
        tief = rng.uniform(0.015, 0.07) * (1.0 + 2.5 * max(0.0, 1 - nahe / 0.35)) * (2.2 if rng.random() < 0.1 else 1.0)
        f = rng.uniform(0.15, 0.85); m1 = (p[0] + (q[0] - p[0]) * f + inw[0] * tief, p[1] + (q[1] - p[1]) * f + inw[1] * tief)
        pts = [p, m1, q]
        if rng.random() < 0.4:                                            # zweite Spitze, Bruchkante unruhig
            f2 = rng.uniform(0.1, 0.9); t2 = tief * rng.uniform(0.3, 0.8)
            m2 = (p[0] + (q[0] - p[0]) * f2 + inw[0] * t2, p[1] + (q[1] - p[1]) * f2 + inw[1] * t2)
            pts = [p, m1, m2, q] if f2 > f else [p, m2, m1, q]
        for zz, s_ in ((z + GD / 2, 1.0), (z - GD / 2, -1.0)):
            for i in range(1, len(pts) - 1):
                M.tri(m["glas"], (pts[0][0], pts[0][1], zz), (pts[i][0], pts[i][1], zz), (pts[i + 1][0], pts[i + 1][1], zz), hint=np.array([0, 0, s_]))
        t += L


def fluegel(B, m, x0, x1, y0, y1, z, zust, rng, griff_x=None, kleber=False, riegel=False):
    """Rahmenfluegel: Profilrahmen, Sockelblech, Glasfeld; lokale Koordinaten, Fluegelebene z."""
    for (a, b, c, e) in ((x0, x0 + FB, y0, y1), (x1 - FB, x1, y0, y1), (x0 + FB, x1 - FB, y1 - FB, y1), (x0 + FB, x1 - FB, y0, y0 + 0.03), (x0 + FB, x1 - FB, y0 + SOCKEL - 0.03, y0 + SOCKEL)):
        B.box(m["profil"], a, b, c, e, z - FT / 2, z + FT / 2, ch=0.004, col=False)
    B.box(m["gummi"], x0 + FB, x1 - FB, y0 + 0.03, y0 + SOCKEL - 0.03, z - 0.005, z + 0.005, ch=0.0, col=False)     # Daemmkern zwischen den Sockelblechen
    sd = (lambda x, y: 0.0)
    if zust in ("beschaedigt", "zerstoert"):                 # Tritt ins Sockelblech
        cx = rng.uniform(x0 + 0.25, x1 - 0.25); tt = 0.011 if zust == "beschaedigt" else 0.017
        sd = lambda x, y: -tt * max(0.0, 1 - math.hypot((x - cx) / 0.16, (y - y0 - 0.12) / 0.09)) ** 1.4
    for s in (1, -1):                                         # Sockelbleche beidseitig (Riffelstruktur aus Scan)
        fein = zust in ("beschaedigt", "zerstoert"); xs = np.linspace(x0 + FB, x1 - FB, 40 if fein else 2); ys = np.linspace(y0 + 0.02, y0 + SOCKEL - 0.02, 14 if fein else 2)
        zz = z + s * (FT / 2 + 0.0015)
        P = [[(x, y, zz + s * sd(x, y)) for x in xs] for y in ys]
        UV = [[(x * m["sockel"].uv * s, y * m["sockel"].uv) for x in xs] for y in ys]
        B.gitter(m["sockel"], P, UV, hint=np.array([0, 0, s * 1.0]))
    gx0, gx1, gy0, gy1 = x0 + FB, x1 - FB, y0 + SOCKEL, y1 - FB
    felder = [(gy0, gy1)]
    if riegel:                                                 # Querriegel (Kaempfer) auf Griffhoehe: Ladentuer, Glas zweigeteilt
        ry0, ry1 = 0.96, 1.06
        B.box(m["profil"], gx0, gx1, ry0, ry1, z - FT / 2, z + FT / 2, ch=0.004, col=False)
        felder = [(gy0, ry0), (ry1, gy1)]
    for (fy0, fy1) in felder:
        for (a, b, c, e) in ((gx0, gx1, fy0, fy0 + 0.012), (gx0, gx1, fy1 - 0.012, fy1), (gx0, gx0 + 0.012, fy0, fy1), (gx1 - 0.012, gx1, fy0, fy1)):
            B.box(m["gummi"], a, b, c, e, z - GD / 2 - 0.004, z + GD / 2 + 0.004, ch=0.0, col=False)        # Glasleisten / Dichtung
        if zust == "zerstoert": scherben(B, m, gx0, gx1, fy0, fy1, z, rng)
        else:
            B.box(m["glas"], gx0, gx1, fy0, fy1, z - GD / 2, z + GD / 2, ch=0.0, col=False)
            for s_ in (1, -1):                                 # Fingerabdruecke, Staubsaum, Tropfen (Alphamaske) beidseitig
                _quad_uv(B, m["schmutz"], gx0 + 0.003, gx1 - 0.003, fy0 + 0.003, fy1 - 0.003, z + s_ * (GD / 2 + 0.0007), s_)
            if zust == "beschaedigt" and fy1 - fy0 > 0.6: risse(B, m, gx0, gx1, fy0, fy1, z, rng)
    if kleber is True and zust != "zerstoert":
        kx = (gx0 + gx1) / 2; ky = 1.36 if riegel else 1.28; zk = z + GD / 2 + 0.0006; h_ = 0.12
        A, Bp, C, D = (kx - h_, ky - h_, zk), (kx + h_, ky - h_, zk), (kx + h_, ky + h_, zk), (kx - h_, ky + h_, zk)
        B.tri(m["kleber"], A, Bp, C, hint=np.array([0, 0, 1.0]), uvs=[(0, 1), (1, 1), (1, 0)])
        B.tri(m["kleber"], A, C, D, hint=np.array([0, 0, 1.0]), uvs=[(0, 1), (1, 0), (0, 0)])
    if kleber == "auto" and zust != "zerstoert":              # Hinweis Automatiktuer, rund 120 mm, beidseitig
        kx = (gx0 + gx1) / 2
        for s_ in (1, -1): _quad_uv(B, m["auto"], kx - 0.06, kx + 0.06, 1.05, 1.17, z + s_ * (GD / 2 + 0.0012), s_)
    if griff_x is not None and zust != "zerstoert":           # Zahlungs-/Videoaufkleber neben dem Griff, aussen
        kx0 = gx0 + 0.03 if griff_x > (gx0 + gx1) / 2 else gx1 - 0.23
        _quad_uv(B, m["zahlung"], kx0, kx0 + 0.2, 1.1, 1.2, z + GD / 2 + 0.0012, 1)
    if griff_x is not None:                                   # Stossgriff Edelstahl beidseitig (Rohr 30 mm, 1,2 m lang, Stuetzen)
        for s in (1, -1):
            zg = z + s * (FT / 2 + 0.045)
            B.tube(m["edel"], (griff_x, 0.45, zg), (griff_x, 1.65, zg), 0.0125, segs=12, col=False)
            for yy in (0.6, 1.5):
                B.tube(m["edel"], (griff_x, yy, z + s * FT / 2), (griff_x, yy, zg), 0.009, segs=8, col=False)
    B.cols.append(("box", (x0, x1, y0, y1, z - FT / 2, z + FT / 2)))


def zarge(R, m, w, zc, oben=0.0):
    for (a, b, c, e) in ((-w / 2, -w / 2 + ZB, 0.0, 2.0), (w / 2 - ZB, w / 2, 0.0, 2.0), (-w / 2, w / 2, 2.0 - ZB - oben, 2.0)):
        R.box(m["profil"], a, b, c, e, zc - ZT / 2, zc + ZT / 2, ch=0.003)
    R.box(m["edel"], -w / 2 + ZB, w / 2 - ZB, 0.0, 0.006, zc - ZT / 2, zc + ZT / 2, ch=0.001, col=False)      # Bodenschwelle


def _merge(R, B):
    for k, d in B.prims.items():
        if k in R.prims:
            o = len(R.prims[k]["P"])
            for key in ("P", "N", "T", "C", "S"): R.prims[k].setdefault(key, []).extend(d.get(key, []))
            R.prims[k]["I"].extend([i + o for i in d["I"]])
        else: R.prims[k] = d
    R.cols.extend(B.cols)


def _klemme(B, mk, w):
    """Haelt den Fluegel nach dem Verkanten in der Zelle (x, z) und auf dem Boden."""
    P_ = np.array([p for d in B.prims.values() for p in d["P"]])
    sx = min(0.0, w / 2 - 0.01 - P_[:, 0].max()) + max(0.0, -w / 2 + 0.01 - P_[:, 0].min())
    sz = min(0.0, 0.49 - P_[:, 2].max()) + max(0.0, -0.49 - P_[:, 2].min())
    B.xform(mk, None, (sx, max(0.0, -P_[:, 1].min()), sz))


def baue(v, bauart, lage, zust, out):
    w = BAUARTEN[bauart]; zc = LAGEN[lage]
    nm = "ls_block_glastuer_alu_%s_%s_%s%s" % (v, bauart, lage, "" if zust == "heil" else "_" + zust)
    rng = np.random.default_rng(zlib.crc32(repr((v, bauart, lage, zust)).encode()))
    m = mats(v, zust); R = Mesh()
    extras = dict(block_masse=[w, 2, 1], lage=lage, zustand=zust, variante=v, bauart=bauart,
                  textur_quelle="cc0:alu_profil_anthrazit_pulverlack", quellen=["CC0: alu_profil_anthrazit_pulverlack (Originalset alte Alu-Bloecke, alt_texturen_cc0); Aufkleber und Glasspuren selbst gezeichnet"])
    y0, y1 = 0.008, 2.0 - ZB - 0.004
    if bauart.startswith("dreh"):
        zarge(R, m, w, zc)
        auf = 1 if lage == "vorn" else -1
        zf = zc + (0.0 if lage == "mitte" else -auf * 0.0)      # Fluegel in der Zargenebene
        hx = -w / 2 + ZB + 0.004
        nf = 1 if w == 1 else 2
        bw = (w - 2 * ZB - 0.008 - (0.004 if nf == 2 else 0.0)) / nf
        fl = []
        B = Mesh(); fluegel(B, m, 0.0, bw, y0, y1, 0.0, zust, rng, griff_x=bw - 0.09, kleber=True, riegel=True); fl.append(("blatt", B, hx, 1))
        if nf == 2:
            B2 = Mesh(); fluegel(B2, m, -bw, 0.0, y0, y1, 0.0, zust, rng, griff_x=-bw + 0.09, kleber=False, riegel=True); fl.append(("blatt2", B2, w / 2 - ZB - 0.004, -1))
        for (n_, B_, x_, sg) in fl:                         # Obentuerschliesser innen (Gleitschiene)
            zi = -(FT / 2 + 0.03) if auf > 0 else (FT / 2 + 0.03)
            B_.box(m["profil"], sg * 0.05, sg * 0.32, y1 - 0.12, y1 - 0.06, zi - 0.025, zi + 0.025, ch=0.006, col=False)
        R.box(m["schwarz"], -w / 2 + ZB + 0.02, -w / 2 + ZB + 0.06, 2.0 - ZB - 0.012, 2.0 - ZB, zc - 0.01, zc + 0.01, ch=0.0, col=False)
        licht = round(w - 2 * ZB - 0.008 - nf * (FT + 0.045 + 0.0125), 3)          # offener Fluegel + Stossgriff stehen in der Oeffnung
        extras.update(oeffnung_licht=[licht, round(y1, 3)], aufschlag="aussen" if auf > 0 else "innen")
        if zust == "zerstoert":       # Band oben ausgerissen: Fluegel abgesackt, verkantet einen Spalt offen - in der Zelle
            dz_ = -1 if zc >= 0 else 1; raum = 0.49 + abs(zc)          # eingetreten: Fluegel zur Seite mit Platz gedrueckt (Baender ausgerissen)
            for (n_, B_, x_, sg) in fl:
                mk = ({}, 0); oa = -dz_ * sg * min(math.radians(rng.uniform(14, 30)), math.asin(min(0.95, max(0.05, raum - 0.03) / bw)))
                sack = math.radians(rng.uniform(1.5, 3.0)) * sg
                Ry = np.array([[math.cos(oa), 0, math.sin(oa)], [0, 1, 0], [-math.sin(oa), 0, math.cos(oa)]])
                Rz = np.array([[math.cos(-sack), -math.sin(-sack), 0], [math.sin(-sack), math.cos(-sack), 0], [0, 0, 1]])
                B_.xform(mk, Ry @ Rz, (x_, 0.0, zc)); _klemme(B_, mk, w); _merge(R, B_)
            return write_glb(os.path.join(out, nm + ".glb"), nm, R, extras=dict(extras, funktion="statisch", clips=[], zustand_info="Glas zerbrochen, Fluegel abgesackt und verkantet"))
        T = 1.2; ks = [0.0, 0.25, 0.5, 0.75, 1.0]
        kan_o, kan_c, parts, pt = [], [], {}, {}
        for (n_, B_, x_, sg) in fl:
            ang = [auf * sg * -math.pi / 2 * (1 - math.cos(math.pi * k)) / 2 for k in ks]
            q = [(0.0, math.sin(a / 2), 0.0, math.cos(a / 2)) for a in ang]
            kan_o.append(dict(node=n_, path="rotation", values=q)); kan_c.append(dict(node=n_, path="rotation", values=q[::-1]))
            parts[n_] = B_; pt[n_] = [x_, 0.0, zc]
        anims = [dict(name="open", kanaele=kan_o, times=[k * T for k in ks]), dict(name="close", kanaele=kan_c, times=[k * T for k in ks])]
        return write_glb(os.path.join(out, nm + ".glb"), nm, R, parts=parts, part_t=pt, anims=anims,
                         extras=dict(extras, funktion="animiert", clips=["open", "close"], ruhelage="zu", dauer_s=T, oeffnet="drehen"))
    # Schiebetuer 3x2: Flachantrieb oben (Hoehe 0,08), Seitenteile fest in der Zargenebene, Fluegel 2 cm davor (Innenseite)
    KH = 0.08                                                 # Flachantrieb: lichte Hoehe >= 1,875 m
    zarge(R, m, w, zc)
    s_in = -1 if zc >= 0 else 1                              # Fluegel zur Zellmitte hin versetzt (bleiben in der Zelle)
    zfl = zc + s_in * (FT / 2 + 0.012 + FT / 2)
    ky0 = 2.0 - ZB - KH
    R.box(m["profil"], -w / 2 + ZB, w / 2 - ZB, ky0, 2.0 - ZB, zfl - 0.06, zfl + 0.06, ch=0.006)                 # Antriebskasten
    R.box(m["schwarz"], -0.09, 0.09, ky0 - 0.03, ky0, zfl + s_in * 0.03, zfl + s_in * 0.06, ch=0.004, col=False)  # Radar-Bewegungsmelder
    R.box(m["schwarz"], -w / 2 + ZB, w / 2 - ZB, ky0 - 0.006, ky0, zfl - 0.03, zfl + 0.03, ch=0.0, col=False)        # Bodenfuehrung oben
    st = 0.75 - ZB                                           # Seitenteile
    sx0, sx1 = -w / 2 + ZB, -w / 2 + ZB + st
    for sg in (-1, 1):
        S = Mesh(); a, b = (sx0, sx1) if sg < 0 else (-sx1, -sx0)
        fluegel(S, m, a, b, y0, ky0, zc, "heil" if zust != "zerstoert" else "zerstoert", rng); _merge(R, S)
    lb = 0.75 + 0.02                                         # Fluegelbreite (2 cm Ueberdeckung in der Mitte zu 0)
    fl = []
    for n_, sg in (("blatt", -1), ("blatt2", 1)):
        B = Mesh(); a, b = (-lb, 0.0) if sg < 0 else (0.0, lb)
        fluegel(B, m, a + (0.002 if sg > 0 else 0.0), b - (0.002 if sg < 0 else 0.0), y0 + 0.01, ky0 - 0.004, 0.0, zust, rng, kleber=(True if sg < 0 else "auto"))
        fl.append((n_, B, sg))
    extras.update(oeffnung_licht=[round(2 * (lb - 0.02) - 0.04, 3), round(ky0, 3)], aufschlag="schiebend", braucht_strom=zust != "zerstoert",
                  strom_fallback="von_hand", verbrauch_w=150 if zust != "zerstoert" else 0,
                  strom_info="Automatik-Schiebetuer (Radar); ohne Strom per Notentriegelung von Hand aufschiebbar (Strom-Schema BB1 16.12. 18:47)")
    if zust == "zerstoert":          # Fluegel halb offen festgefahren, einer aus der Bodenfuehrung gedrueckt (unten 12 cm zur Zellmitte), Glas zerbrochen
        for (n_, B, sg) in fl:
            mk = ({}, 0); off = sg * rng.uniform(0.18, 0.5)
            if sg > 0:
                a_ = s_in * math.radians(rng.uniform(3.0, 4.5))           # Unterkante rausgedrueckt, um die obere Laufschiene gedreht
                Rx = np.array([[1, 0, 0], [0, math.cos(a_), -math.sin(a_)], [0, math.sin(a_), math.cos(a_)]])
                B.xform(mk, None, (0, -ky0, 0)); B.xform(mk, Rx, (off, ky0, zfl))
            else: B.xform(mk, None, (off, 0.0, zfl))
            _klemme(B, mk, w); _merge(R, B)
        return write_glb(os.path.join(out, nm + ".glb"), nm, R, extras=dict(extras, funktion="statisch", clips=[], zustand_info="Glas zerbrochen, Fluegel festgefahren, einer aus der Fuehrung"))
    T = 1.6; ks = [0.0, 0.25, 0.5, 0.75, 1.0]
    kan_o, kan_c, parts, pt = [], [], {}, {}
    for (n_, B, sg) in fl:
        tr = [(sg * (lb - 0.06) * (1 - math.cos(math.pi * k)) / 2, 0.0, zfl) for k in ks]
        kan_o.append(dict(node=n_, path="translation", values=tr)); kan_c.append(dict(node=n_, path="translation", values=tr[::-1]))
        parts[n_] = B; pt[n_] = [0.0, 0.0, zfl]
    anims = [dict(name="open", kanaele=kan_o, times=[k * T for k in ks]), dict(name="close", kanaele=kan_c, times=[k * T for k in ks])]
    return write_glb(os.path.join(out, nm + ".glb"), nm, R, parts=parts, part_t=pt, anims=anims,
                     extras=dict(extras, funktion="animiert", clips=["open", "close"], ruhelage="zu", dauer_s=T, oeffnet="schieben"))


if __name__ == "__main__":
    vs = _arg(2, list(VARIANTEN)); bs = _arg(3, list(BAUARTEN)); ls = _arg(4, list(LAGEN)); zs = _arg(5, ZUSTAENDE); log = []
    for v in vs:
        for b in bs:
            for l in ls:
                for z in zs:
                    r = baue(v, b, l, z, OUT); log.append(r)
                    print(r["name"], r["dreiecke"], "Dreiecke", round(r["bytes"] / 1e6, 2), "MB", flush=True)
    os.makedirs(OUT, exist_ok=True); json.dump(log, open(os.path.join(OUT, "p37_log.json"), "w"), indent=1)
