"""P47 Bunker-Stahlluke 1x1 im ALTEN Look, aufgewertet (Lord 16.12. 17:36 "alte Bloecke behalten, nur AAA auf 10"; Skill ls-block-remaster;
Master v19 Kap. 04d). Vorlage alt_referenz/ls_block_bunker_luke_stahl_1x1.jpg (1,0 x 0,48 x 1,0): Betonsockel, runder Panzerdeckel auf
Stahlring mit 8 Riegelklauen, Handrad mit Kurbelgriff oben.
Deckel "blatt" klappt NACH OBEN um die Hinterkante (Lord 16.12. 15:25), auch zerstoert nach oben aufgehebelt.
Lagen (liegend, wie p36): Oberkante Handrad vorn ~0,98 / mitte ~0,5 (= alter Block) / hinten ~0,04 (Ring im Boden).
IDs: ls_block_bunker_luke_stahl_1x1 (= mitte, heil) und ..._<mitte|vorn|hinten>[_zustand]."""
import os, sys, math, json, zlib
import numpy as np
import phmat as PH
from glbbau import Mesh, write_glb, Mat
from p46_stahltuer_alt import merge

OUT = sys.argv[1] if len(sys.argv) > 1 else "/tmp/p47"
def _arg(i, alle): return sys.argv[i].split(",") if len(sys.argv) > i and sys.argv[i] else alle
ID = "ls_block_bunker_luke_stahl_1x1"
SOCKEL = {"vorn": 0.80, "mitte": 0.32, "hinten": -0.045}      # Oberkante Betonsockel (hinten: Ring sitzt im Boden; Unterkante >= -0,07 = Ursprungstest BB1 17.12.)
ZUSTAENDE = ["heil", "verwittert", "beschaedigt", "zerstoert"]
RR, RL, RI = 0.47, 0.38, 0.30  # Flanschradius aussen (alt: fast zellbreit), Deckeltrommel, Ring innen (= halbe Schachtweite)
ZH = -0.41                   # Scharnierachse (Hinterkante)
# Stahl wie alt (ls_r3_stahlplatte): neutrales Graugruen/Geschuetzgrau, KEIN Oliv. Gemessen am alten Spielbild der Luke (Deckel ~RGB 80/83/80
# im Tageslicht, Lord 16.12. 19:44 "das Gruen ist nicht dasselbe wie beim Original").
STAHL = (70, 77, 72)


def mats(zust):
    verw = zust != "heil"; r = {"heil": 0.3, "verwittert": 0.5, "beschaedigt": 0.6, "zerstoert": 0.75}[zust]
    fl = {"heil": 0.08, "verwittert": 0.18, "beschaedigt": 0.25, "zerstoert": 0.35}[zust]   # runde Rostflecken je Zustand (Klauen/Riegel staerker)
    AUS = (0.06, 0.06, 0.3, 0.3)   # fugenfreier Ausschnitt aus metal_plate_02: keine Plattenstoesse/Streifen auf dem Stahl (Pruefstelle 19:13)
    return dict(beton=PH.mat("concrete_wall_006", 2.0, name="ls_luke_alt_sockelbeton%s" % ("_alt" if verw else ""), n=1024, metal=0.0, tint=(132, 126, 110), rough_add=0.1, dunkel=0.95 if not verw else 0.82),
                deckel=PH.mat("metal_plate_02", 1.2, name="ls_luke_alt_stahl_%s" % zust, n=1024, metal=0.0, rough_add=0.15, tint=STAHL, ausschnitt=AUS, ruhig=0.35,
                              dunkel=0.75, rost_von="rusty_metal_02", rost=r, rost_flecken=fl, saat=3, rost_farbe=(1.0, 0.75, 0.55), rost_fein=3, rost_ton=0.55),
                klemm=PH.mat("metal_plate_02", 1.2, name="ls_luke_alt_klemm", n=512, metal=0.0, rough_add=0.15, tint=STAHL, ausschnitt=AUS, ruhig=0.2,   # heil: grauer Stahl, nur leichter Rostschleier
                             dunkel=0.68, rost_von="rusty_metal_02", rost=0.3, rost_fein=3, rost_ton=0.45),
                dunkel=PH.mat("metal_plate_02", 1.2, name="ls_luke_alt_riegel_%s" % zust, n=512, metal=0.0, rough_add=0.1, tint=STAHL, ausschnitt=AUS,
                              dunkel=0.62, rost_von="rusty_metal_02", rost=min(0.8, r * 1.1), rost_flecken=min(0.5, max(0.1, fl * 1.5)), saat=5, rost_farbe=(0.85, 0.65, 0.5), rost_fein=3, rost_ton=0.55),
                # Warnstriche vergilbt/cremig (Original), drei Abnutzungsstufen; Pruefstelle 20:31 "wirkt wie Strassenmarkierung"
                warn=PH.farbe("ls_luke_alt_warnstrich", (150, 140, 110), rough=0.8), warn2=PH.farbe("ls_luke_alt_warnstrich_alt", (122, 112, 86), rough=0.85),
                warn3=PH.farbe("ls_luke_alt_warnstrich_ab", (90, 90, 80), rough=0.85),
                schmutz=PH.mat("rusty_metal_02", 0.6, name="ls_luke_alt_schmutz", n=512, metal=0.0, tint=(46, 40, 32), dunkel=0.45, rough_add=0.3),
                schild=PH.farbe("ls_luke_alt_schild", (66, 66, 58), rough=0.75, metal=0.4), schrift=PH.farbe("ls_luke_alt_schrift", (96, 94, 84), rough=0.8),
                moos=PH.mat("rusty_metal_02", 0.4, name="ls_luke_alt_moos", n=256, metal=0.0, tint=(52, 60, 30), dunkel=0.5, rough_add=0.4),
                # Alu-Handrad blank (Lord 19:20 "das schoene Alu-Rad oben drauf")
                blank=PH.mat("metal_plate_02", 1.0, name="ls_luke_alt_alu", n=512, grau=1.0, dunkel=1.9, metal=1.0, rough_add=-0.35, flach=0.6) if not verw else
                      PH.mat("metal_plate_02", 1.0, name="ls_luke_alt_alu_%s" % zust, n=512, grau=1.0, dunkel=1.5, metal=0.6, rough_add=0.0, flach=0.6,
                             rost_von="rusty_metal_02", rost=0.55, rost_flecken=0.35, saat=7, rost_farbe=(0.9, 0.65, 0.5)),   # verwittert: rostbraunes Handrad
                griff=PH.farbe("ls_luke_alt_griff", (22, 22, 22), rough=0.6) if not verw else PH.farbe("ls_luke_alt_griff_ab", (64, 60, 54), rough=0.5),   # abgegriffen
                schacht=PH.farbe("ls_luke_alt_schacht", (14, 14, 13), rough=0.95))


_SEITE = {}
def sockel_seite(k, yb, zust):
    """Eigene Seitentextur je Sockelseite k (0..3), aus dem CC0-Scan concrete_wall_006 (Lunker/Ankerloecher) beigegrau getoent;
    eingebacken wie beim Original: Wasserlaeufer von der Oberkante, eine senkrechte Fuge bzw. ein Riss, Abplatzung mit Bewehrung
    (eine Seite), Kiesnest, Lunker, Schmutz am Fuss. Je Zustand mehr Laeufer/Schmutz. UV 0..1 ueber die ganze Seite (fit)."""
    key = (k, round(yb, 3), zust)
    if key in _SEITE: return _SEITE[key]
    from PIL import Image, ImageFilter, ImageDraw
    rng = np.random.default_rng(zlib.crc32(repr(key).encode()))
    W = 1024; H = max(64, int(W * yb))
    al, nm, arm = PH.lade("concrete_wall_006")
    x0 = rng.uniform(0, 0.5); y0 = rng.uniform(0, 1 - min(1.0, yb) * 0.5)
    box = [int(x0 * al.size[0]), int(y0 * al.size[1]), int((x0 + 0.5) * al.size[0]), int((y0 + 0.5 * yb) * al.size[1])]
    a = np.asarray(al.crop(box).resize((W, H), Image.LANCZOS), np.float32)
    lum = a.mean(2, keepdims=True); lum = lum / max(float(lum.mean()), 1e-3)
    a = np.clip(lum * np.array((150, 137, 108), np.float32), 0, 255)                    # beigegrau wie altes Spielbild (dunkler, Pruefstelle 20:31)
    st = {"heil": 2.0, "verwittert": 2.8, "beschaedigt": 3.2, "zerstoert": 3.8}[zust]   # Laeufer doppelt so kraeftig
    dunkel = np.zeros((H, W), np.float32); braun = np.zeros((H, W), np.float32)
    for _ in range(int(rng.integers(6, 11) * st)):                                       # Wasserlaeufer von oben
        xc = rng.uniform(0.02, 0.98) * W; bw = rng.uniform(0.006, 0.025) * W; L = rng.uniform(0.4, 1.0) * H
        xs = np.arange(W)[None, :]; ys = np.arange(H)[:, None]
        wob = xc + 0.015 * W * np.sin(ys / H * rng.uniform(4, 9) + rng.uniform(0, 6))
        f = np.exp(-((xs - wob) ** 2) / (2 * (bw * (1 - 0.4 * ys / max(L, 1))) ** 2)) * np.clip(1 - ys / L, 0, 1) ** 0.7
        braun += f * rng.uniform(0.7, 1.0)
    ys = np.arange(H)[:, None] / H
    dunkel += 0.2 * np.clip((ys - 0.75) / 0.25, 0, 1) ** 1.5 * st                             # Schmutz/Spritzwasser am Fuss
    fl_img = Image.new("L", (W, H), 0); fd = ImageDraw.Draw(fl_img)                      # grosse dunkle, scharf begrenzte Wasserflecken (Original)
    for _ in range(int(rng.integers(2, 4))):
        cx, cy = rng.uniform(0.1, 0.9) * W, rng.uniform(0.0, 0.45) * H; rx, ry = rng.uniform(0.08, 0.2) * W, rng.uniform(0.3, 0.7) * H
        fd.polygon([(cx + math.cos(t) * rx * rng.uniform(0.6, 1.1), cy + math.sin(t) * ry * rng.uniform(0.6, 1.1)) for t in np.linspace(0, 2 * math.pi, 18)[:-1]], fill=int(rng.uniform(110, 170)))
    dunkel += np.asarray(fl_img.filter(ImageFilter.GaussianBlur(2.5)), np.float32) / 255 * 0.55
    img = Image.new("L", (W, H), 0); d = ImageDraw.Draw(img)
    for xr in (0.0, 1.0):                                                                 # Kantenausbruch an den oberen Ecken
        cx = xr * W; pts = [(cx, 0)] + [(cx + (1 - 2 * xr) * rng.uniform(0.02, 0.06) * W * math.cos(t), rng.uniform(0.1, 0.3) * H * math.sin(t)) for t in np.linspace(0, math.pi / 2, 6)]
        d.polygon(pts, fill=120)
    if k in (0, 2):                                                                       # senkrechte Fuge/Riss
        x = rng.uniform(0.15, 0.4) * W; pts = []
        for i in range(12):
            pts.append((x, i * H / 11)); x += rng.normal(0, 0.008 * W)
        d.line(pts, fill=255, width=max(4, W // 140))                                   # tiefe dunkle Fuge
    if k == 1:                                                                            # Abplatzung mit Bewehrung + Laeufer (wie Original rechts)
        cx, cy = rng.uniform(0.6, 0.8) * W, rng.uniform(0.35, 0.6) * H
        poly = [(cx + math.cos(t) * rng.uniform(0.06, 0.12) * W, cy + math.sin(t) * rng.uniform(0.15, 0.3) * H) for t in np.linspace(0, 2 * math.pi, 14)[:-1]]
        d.polygon(poly, fill=170)
    kn = np.asarray(img.filter(ImageFilter.GaussianBlur(1.2)), np.float32) / 255
    kn_w = np.asarray(img.filter(ImageFilter.GaussianBlur(7)), np.float32) / 255           # weicher Rand der Abplatzung
    # Kiesnest unten (koernig dunkel)
    gx, gy = rng.uniform(0.3, 0.6) * W, rng.uniform(0.7, 0.85) * H
    xs = np.arange(W)[None, :]; ysp = np.arange(H)[:, None]
    nest = np.exp(-(((xs - gx) / (0.07 * W)) ** 2 + ((ysp - gy) / (0.08 * H)) ** 2)) * (rng.random((H, W)) > 0.55)
    dunkel += 0.5 * nest
    rost = np.zeros((H, W), np.float32)
    if zust != "heil":                                                                    # Rostlaeufer vom Flansch auf den Sockel
        for _ in range(int(rng.integers(3, 6))):
            xc = rng.uniform(0.2, 0.8) * W; bw = rng.uniform(0.006, 0.014) * W; L = rng.uniform(0.25, 0.7) * H
            xs_ = np.arange(W)[None, :]; ys_ = np.arange(H)[:, None]
            rost += np.exp(-((xs_ - xc - 0.01 * W * np.sin(ys_ / H * 7)) ** 2) / (2 * bw ** 2)) * np.clip(1 - ys_ / L, 0, 1) ** 0.8
    rost = np.clip(rost, 0, 1)[..., None]
    braun = np.clip(braun, 0, 1)[..., None]; dunkel = np.clip(dunkel, 0, 0.8)[..., None]
    a = a * (1 - 0.9 * braun) + np.array((46, 38, 28), np.float32) * 0.9 * braun        # braune Wasserlaeufer (kraeftig)
    a = a * (1 - dunkel)
    a = a * (1 - 0.75 * rost) + np.array((112, 62, 30), np.float32) * 0.75 * rost
    a = a * (1 - 0.8 * np.clip(kn, 0, 1)[..., None]) * (1 - 0.35 * np.minimum(kn_w, 1)[..., None])           # Fuge/Riss dunkel, Abplatzung vertieft (weich)
    if k == 1: a = a * (1 - 0.25 * (kn_w[..., None] > 0.3)) + np.array((26, 22, 16), np.float32) * (kn_w[..., None] > 0.3)   # rauer Kernbeton
    if k == 1:                                                                            # Bewehrung im Abplatzungsfeld
        for i in range(3):
            yy = int(cy + (i - 1) * 0.08 * H); x0r = int(cx - 0.08 * W); x1r = int(cx + 0.08 * W)
            sel = kn[yy - 1:yy + 2, x0r:x1r] > 0.6
            a[yy - 1:yy + 2, x0r:x1r][sel] = (96, 52, 28)
    for _ in range(int(40 * st)):                                                          # Lunker
        x, y = rng.uniform(0, W), rng.uniform(0, H); r = rng.uniform(1.5, 4.0)
        y0_, y1_, x0_, x1_ = int(max(0, y - r - 1)), int(min(H, y + r + 2)), int(max(0, x - r - 1)), int(min(W, x + r + 2))
        yy_, xx_ = np.mgrid[y0_:y1_, x0_:x1_]; kr = np.clip(1 - np.hypot(yy_ - y, xx_ - x) / r, 0, 1)[..., None]
        a[y0_:y1_, x0_:x1_] *= (1 - 0.55 * kr)                                                       # runde Lunker
    o = np.asarray(arm.crop(box).resize((W, H)), np.float32).copy(); o[..., 1] = np.clip(o[..., 1] + 25, 0, 255); o[..., 2] = 0
    nmi = nm.crop(box).resize((W, H))
    m = Mat("ls_luke_alt_sockel_%d_%s_%d" % (k, zust, int(yb * 100)), "x", custom=(PH._jpg(Image.fromarray(np.clip(a, 0, 255).astype(np.uint8)), W),
            PH._jpg(nmi, W, 88), PH._jpg(Image.fromarray(o.astype(np.uint8)), 512)), metal=0.0, rough=1.0, uv=1.0)
    m.noatlas = True; _SEITE[key] = m
    return m


_OBEN = {}
def sockel_oben(yb, zust):
    """Oberseite 1x1 m (UV u=x+0.5, v=z+0.5): Scan getoent, Schmutz-/Moosrand rund um den Flansch, dunkle Fuge am Flansch,
    Kantenausbruch an den Ecken, Pfuetzenflecken (Original: dunkle Wasserraender)."""
    key = (round(yb, 3), zust)
    if key in _OBEN: return _OBEN[key]
    from PIL import Image, ImageFilter, ImageDraw
    rng = np.random.default_rng(zlib.crc32(repr(("oben",) + key).encode()))
    W = 1024; al, nm, arm = PH.lade("concrete_wall_006")
    x0 = rng.uniform(0, 0.5); y0 = rng.uniform(0, 0.5)
    box = [int(x0 * al.size[0]), int(y0 * al.size[1]), int((x0 + 0.5) * al.size[0]), int((y0 + 0.5) * al.size[1])]
    a = np.asarray(al.crop(box).resize((W, W), Image.LANCZOS), np.float32)
    lum = a.mean(2, keepdims=True); lum = lum / max(float(lum.mean()), 1e-3)
    a = np.clip(lum * np.array((146, 133, 105), np.float32), 0, 255)
    st = {"heil": 1.0, "verwittert": 1.3, "beschaedigt": 1.4, "zerstoert": 1.6}[zust]
    ys, xs = np.mgrid[0:W, 0:W].astype(np.float32) / W - 0.5; r = np.hypot(xs, ys)
    t = np.arctan2(ys, xs)
    wob = 0.025 * np.sin(t * 5 + rng.uniform(0, 6)) + 0.015 * np.sin(t * 11 + rng.uniform(0, 6))
    noise = np.asarray(Image.fromarray((rng.random((64, 64)) * 255).astype(np.uint8)).resize((W, W), Image.BICUBIC), np.float32) / 255
    rand = np.clip(1 - (r - RR) / (0.06 + wob + 0.04 * st), 0, 1) * (r > RR - 0.01)            # Schmutzrand um den Flansch
    moos = rand * np.clip((noise - 0.45) * 3, 0, 1) * (0.5 + 0.5 * (zust != "heil"))
    a = a * (1 - 0.55 * rand[..., None]) + np.array((44, 38, 30), np.float32) * 0.55 * rand[..., None]
    a = a * (1 - 0.6 * moos[..., None]) + np.array((58, 64, 34), np.float32) * 0.6 * moos[..., None]
    for _ in range(int(rng.integers(2, 4))):                                                  # dunkle Wasserflecken, scharf begrenzt
        cx, cy = rng.uniform(-0.45, 0.45), rng.uniform(-0.45, 0.45)
        if math.hypot(cx, cy) < RR + 0.05: continue
        img = Image.new("L", (W, W), 0); d = ImageDraw.Draw(img); rx = rng.uniform(0.04, 0.1)
        d.polygon([((cx + 0.5 + math.cos(q) * rx * rng.uniform(0.6, 1.2)) * W, (cy + 0.5 + math.sin(q) * rx * rng.uniform(0.6, 1.2)) * W) for q in np.linspace(0, 2 * math.pi, 16)[:-1]], fill=140)
        a *= 1 - (np.asarray(img.filter(ImageFilter.GaussianBlur(2)), np.float32) / 255 * 0.5)[..., None]
    for (ex, ey) in ((0, 0), (1, 0), (0, 1), (1, 1)):                                            # Kantenausbruch an den Ecken
        q = np.hypot(xs + 0.5 - ex, ys + 0.5 - ey); a *= 1 - (0.35 * np.clip(1 - q / rng.uniform(0.03, 0.07), 0, 1) * (noise > 0.35))[..., None]
    o = np.asarray(arm.crop(box).resize((W, W)), np.float32).copy(); o[..., 1] = np.clip(o[..., 1] + 25, 0, 255); o[..., 2] = 0
    m = Mat("ls_luke_alt_oben_%s_%d" % (zust, int(yb * 100)), "x", custom=(PH._jpg(Image.fromarray(np.clip(a, 0, 255).astype(np.uint8)), W),
            PH._jpg(nm.crop(box).resize((W, W)), W, 88), PH._jpg(Image.fromarray(o.astype(np.uint8)), 512)), metal=0.0, rough=1.0, uv=1.0)
    m.noatlas = True; _OBEN[key] = m
    return m


def flaeche(M, mat, a, b, c, d, hint):
    """Viereck mit UV 0..1 ueber die ganze Flaeche (a links oben, b rechts oben, c rechts unten, d links unten)."""
    a, b, c, d = map(np.asarray, (a, b, c, d))
    M.tri(mat, a, b, c, hint=hint, uvs=[(0, 0), (1, 0), (1, 1)]); M.tri(mat, a, c, d, hint=hint, uvs=[(0, 0), (1, 1), (0, 1)])


def ring_flach(M, mat, r0, r1, y0, y1, n=48, col=True):
    """Kreisring (oben, unten, aussen, innen) als Gitter mit glatten Mantelnormalen."""
    a = np.linspace(0, 2 * math.pi, n + 1)
    def kr(r, y): return [(r * math.cos(t), y, r * math.sin(t)) for t in a]
    uv = lambda k: [[(t / (2 * math.pi) * 2 * math.pi * r1, j * 0.05) for t in a] for j in range(k)]
    M.gitter(mat, [kr(r1, y1), kr(r1, y0)], uv(2), hint=None)                                                        # aussen
    M.gitter(mat, [kr(r0, y0), kr(r0, y1)], uv(2), hint=None)                                                        # innen
    for (y, sg) in ((y1, 1), (y0, -1)):
        P = [kr(r0, y), kr(r1, y)]; UV = [[(p[0], p[2]) for p in row] for row in P]
        M.gitter(mat, P, UV, hint=np.array((0, sg, 0.0)))
    if col and r0 > 0.01:
        for (x0, x1, z0, z1) in ((-r1, r1, -r1, -r0), (-r1, r1, r0, r1), (-r1, -r0, -r0, r0), (r0, r1, -r0, r0)):
            M.cols.append(("box", (x0, x1, y0, y1, z0, z1)))


def torus(M, mat, c, R, r, n=56, m=14):
    """Handradkranz als echter Torus mit glatten Normalen (kein Reifen aus Rohrstuecken)."""
    P = [[(c[0] + (R + r * math.cos(v)) * math.cos(u), c[1] + r * math.sin(v), c[2] + (R + r * math.cos(v)) * math.sin(u))
          for u in np.linspace(0, 2 * math.pi, n + 1)] for v in np.linspace(2 * math.pi, 0, m + 1)]
    UV = [[(u * R, v * r) for u in np.linspace(0, 2 * math.pi, n + 1)] for v in np.linspace(0, 2 * math.pi, m + 1)]
    M.gitter(mat, P, UV)                      # v laeuft rueckwaerts: Normalen zeigen nach aussen (geprueft)


def rot_y(a): c, s = math.cos(a), math.sin(a); return np.array([[c, 0, -s], [0, 1, 0], [s, 0, c]])


def sockel(M, m, yb, zust="heil"):
    h = RI                                                                                        # Einstiegsschacht (quadratisch, vom Flansch ueberdeckt)
    if yb > 0:                                                                                    # schlichter Kantblock (alt), Seiten mit eigener Charaktertextur
        E = 0.5; up = np.array((0, 1.0, 0))
        seiten = [((-E, yb, E), (E, yb, E), (E, 0, E), (-E, 0, E), (0, 0, 1.0)), ((E, yb, E), (E, yb, -E), (E, 0, -E), (E, 0, E), (1.0, 0, 0)),
                  ((E, yb, -E), (-E, yb, -E), (-E, 0, -E), (E, 0, -E), (0, 0, -1.0)), ((-E, yb, -E), (-E, yb, E), (-E, 0, E), (-E, 0, -E), (-1.0, 0, 0))]
        for k, (p0, p1, p2, p3, n) in enumerate(seiten):
            flaeche(M, sockel_seite(k, yb, zust), p0, p1, p2, p3, np.array(n))
        mo = sockel_oben(yb, zust)
        for (x0, x1, z0, z1) in ((-E, E, -E, -h), (-E, E, h, E), (-E, -h, -h, h), (h, E, -h, h)):  # Oberseite um den Schacht (eigene Textur)
            pa, pb, pc, pd = (x0, yb, z0), (x1, yb, z0), (x1, yb, z1), (x0, yb, z1); uv = lambda p: (p[0] + 0.5, p[2] + 0.5)
            M.tri(mo, pa, pc, pb, hint=up, uvs=[uv(pa), uv(pc), uv(pb)]); M.tri(mo, pa, pd, pc, hint=up, uvs=[uv(pa), uv(pd), uv(pc)])
            M.cols.append(("box", (x0, x1, 0.0, yb, z0, z1)))
        for (p0, p1, n) in (((-h, -h), (h, -h), (0, 0, 1.0)), ((h, h), (-h, h), (0, 0, -1.0)), ((h, -h), (h, h), (-1.0, 0, 0)), ((-h, h), (-h, -h), (1.0, 0, 0))):
            M.quad(m["beton"], (p0[0], yb, p0[1]), (p1[0], yb, p1[1]), (p1[0], 0.0, p1[1]), (p0[0], 0.0, p0[1]), hint=np.array(n))   # Schachtwaende
        M.box(m["schacht"], -h, h, 0.0, 0.004, -h, h, ch=0.0, col=False)                          # Schachtsohle dunkel
    ring_flach(M, m["deckel"], RI, RR, yb - 0.02, yb + 0.03)                                        # breiter Flansch (alt: grosse flache Scheibe)
    ring_flach(M, m["schmutz"], RL - 0.004, RL + 0.035, yb + 0.03, yb + 0.0315, col=False)          # Schmutz in der Fuge Deckel/Flansch (Original)
    ring_flach(M, m["schmutz"], RR - 0.022, RR + 0.002, yb + 0.03, yb + 0.0312, col=False)          # dunkler Flanschrand
    for k in range(8):                                                                            # Klemmbloecke aussen auf dem Flansch
        a = 2 * math.pi * k / 8
        if math.sin(a) * RR < ZH + 0.12: continue                                                 # nicht unter dem Scharnier
        mk = M.mark(); M.box(m["klemm"] if zust == "heil" else m["dunkel"], RL + 0.005, RR - 0.005, yb + 0.03, yb + 0.075, -0.05, 0.05, ch=0.006, col=False)
        M.xform(mk, rot_y(a), (0, 0, 0))
    for x in (-0.16, 0.16):                                                                       # Scharnierboecke hinten
        M.box(m["dunkel"], x - 0.05, x + 0.05, yb + 0.03, yb + 0.12, ZH - 0.05, ZH + 0.03, ch=0.008, col=False)
    M.tube(m["dunkel"], (-0.22, yb + 0.09, ZH), (0.22, yb + 0.09, ZH), 0.018, segs=12, col=False)


def deckel(m, zust, rng):
    """Deckel lokal zur Scharnierachse (y=0 auf Achshoehe, z=0 = Achse; Deckelmitte bei z=-ZH). Aufbau nach altem Spielbild:
    Trommel mit Warnstrich-Band, 8 radiale Riegelbalken mit Klauen ueber den Rand, Nabe, Spindel, Alu-Handrad (Torus, 4 Speichen, Kurbelknauf)."""
    D = Mesh(); cz = -ZH; y0 = -0.06; yt = y0 + 0.075
    D.tube(m["deckel"], (0, y0, cz), (0, yt, cz), RL, segs=48, col=False)                          # Trommel (voll, mit Boden/Deckel)
    D.tube(m["deckel"], (0, yt, cz), (0, yt + 0.012, cz), RL - 0.05, segs=44, col=False)           # Deckplatte leicht erhaben
    nw = 32                                                                                        # Warnstriche von Hand: Laenge/Abstand/Hoehe gestreut, vergilbt, teils abgerieben
    for k in range(nw):
        if rng.random() < (0.08 if zust == "heil" else 0.25): continue                             # abgeplatzt
        a = 2 * math.pi * (k + 0.5 + rng.uniform(-0.22, 0.22)) / nw; w = rng.uniform(0.03, 0.062)
        q = rng.random(); mw = m["warn"] if q < 0.5 else (m["warn2"] if q < 0.82 else m["warn3"])
        dy = rng.uniform(-0.003, 0.003); hh = rng.uniform(0.012, 0.017)
        mk = D.mark(); D.box(mw, RL - 0.001, RL + 0.0015, y0 + 0.03 + dy, y0 + 0.03 + dy + hh, -w / 2, w / 2, ch=0.0, col=False)
        D.xform(mk, rot_y(a), (0, 0, cz))
    mk = D.mark()                                                                                   # helles Typenschild, ausserhalb des Handrads zur Hauptansicht (Pruefstelle 20:31)
    D.box(m["schild"], -0.03, 0.03, yt + 0.012, yt + 0.015, -0.045, 0.045, ch=0.001, col=False)    # radial 6 cm, tangential 9 cm, dunkel/verblasst
    for i, zz in enumerate((-0.028, -0.01, 0.006, 0.022)):                                          # verblasste Praegung
        D.box(m["schrift"], -0.018 if i else -0.022, 0.018 if i else 0.022, yt + 0.015, yt + 0.0155, zz, zz + (0.005 if i else 0.008), ch=0.0, col=False)
    for (x, z) in ((-0.024, -0.038), (0.024, -0.038), (-0.024, 0.038), (0.024, 0.038)):
        D.tube(m["dunkel"], (x, yt + 0.015, z), (x, yt + 0.018, z), 0.003, segs=6, col=False)
    asch = math.radians(67.5)                                                                       # zwischen zwei Riegeln, vorne rechts
    D.xform(mk, rot_y(asch), (0.268 * math.cos(asch), 0, cz + 0.268 * math.sin(asch)))
    for k in range(8):                                                                             # radiale Riegelbalken + Klaue ueber den Rand
        a = 2 * math.pi * k / 8
        mk = D.mark()
        D.box(m["dunkel"], 0.075, RL + 0.02, yt + 0.012, yt + 0.045, -0.024, 0.024, ch=0.005, col=False)
        D.box(m["dunkel"], RL - 0.01, RL + 0.03, yt - 0.025, yt + 0.045, -0.03, 0.03, ch=0.005, col=False)   # flache Klaue ueber die Kante (alt: Balken liegen flach)
        if zust != "heil":                                                                         # Moos/Schmutz in den Riegelfugen
            for sz in (-1, 1):
                D.box(m["moos"], 0.09, RL - 0.02 - rng.uniform(0, 0.12), yt + 0.012, yt + 0.019, sz * 0.024, sz * (0.024 + rng.uniform(0.008, 0.016)), ch=0.0, col=False)
        D.xform(mk, rot_y(a), (0, 0, cz))
    D.tube(m["dunkel"], (0, yt, cz), (0, yt + 0.05, cz), 0.085, segs=28, col=False)                # Nabe/Getriebekopf
    D.tube(m["dunkel"], (0, yt + 0.05, cz), (0, yt + 0.11, cz), 0.024, segs=14, col=False)         # Spindel
    yw = yt + 0.12; rw = 0.2
    D.tube(m["blank"], (0, yw - 0.025, cz), (0, yw + 0.02, cz), 0.042, segs=20, col=False)         # Alu-Nabe
    torus(D, m["blank"], (0, yw, cz), rw, 0.019)                                                   # dicker Alu-Kranz
    for k in range(4):                                                                             # 4 klare Speichen, leicht abgesenkt zur Nabe
        a = math.pi / 4 + k * math.pi / 2
        D.tube(m["blank"], (0.04 * math.cos(a), yw - 0.012, cz + 0.04 * math.sin(a)), ((rw - 0.012) * math.cos(a), yw, cz + (rw - 0.012) * math.sin(a)), 0.012, segs=10, col=False)
    D.tube(m["blank"], (rw, yw + 0.015, cz), (rw, yw + 0.03, cz), 0.011, segs=10, col=False)       # Griffbolzen
    D.tube(m["griff"], (rw, yw + 0.03, cz), (rw, yw + 0.095, cz), 0.017, segs=12, col=False)       # schwarzer Kurbelknauf
    D.box(m["dunkel"], -0.1, 0.1, y0 - 0.005, y0 + 0.05, -0.04, 0.07, ch=0.006, col=False)         # Scharnierlasche
    if zust in ("beschaedigt", "zerstoert"):
        for _ in range(2 if zust == "beschaedigt" else 4):
            a = rng.uniform(0, 2 * math.pi); r = rng.uniform(0.15, 0.28)
            D.tube(m["dunkel"], (r * math.cos(a), yt + 0.012, cz + r * math.sin(a)), (r * math.cos(a), yt + 0.018, cz + r * math.sin(a)), rng.uniform(0.03, 0.05), segs=12, col=False)
    D.cols.append(("box", (-RL, RL, y0, yt + 0.045, cz - RL, cz + RL)))
    return D


def baue(lage, zust, out, grund=False):
    yb = SOCKEL[lage]; nm = ID if grund else "%s_%s%s" % (ID, lage, "" if zust == "heil" else "_" + zust)
    rng = np.random.default_rng(zlib.crc32(repr((lage, zust)).encode()))
    m = mats(zust); M = Mesh(); sockel(M, m, yb, zust)
    D = deckel(m, zust, rng); ya = yb + 0.09
    extras = dict(block_masse=[1, 1, 1], lage=lage, zustand=zust, variante="stahl", bauart="bunkerluke_1x1", remaster_von_alt=True,
                  alt_masse_m=[1.0, 0.479, 1.0], oeffnung_licht=[round(2 * RI, 3), round(2 * RI, 3)], oeffnet="klappen_hoch",
                  braucht_strom=False, strom_fallback="keiner", verbrauch_w=0, begehbar=True,
                  textur_quelle="fab-angeglichen:metal_plate_02+concrete_wall_006 (Original ls_r3_* lokal, Ton am alten Spielbild gemessen), Rost cc0:rusty_metal_02",
                  quellen=["Poly Haven CC0: metal_plate_02, rusty_metal_02, concrete_wall_006"])
    if zust == "zerstoert":       # aufgehebelt: Deckel steht schraeg nach oben, verdreht, Kurbel verbogen (bleibt in der Zelle)
        a = math.radians(rng.uniform(28, 40)); tw = math.radians(rng.uniform(-6, 6))
        Rx = np.array([[1, 0, 0], [0, math.cos(a), math.sin(a)], [0, -math.sin(a), math.cos(a)]])
        Ry = np.array([[math.cos(tw), 0, math.sin(tw)], [0, 1, 0], [-math.sin(tw), 0, math.cos(tw)]])
        mk = ({}, 0); D.xform(mk, Ry @ Rx, (0.0, ya, ZH)); merge(M, D)
        M.einpassen((-0.5, min(0.0, yb - 0.02), -0.5), (0.5, 1.0 if lage != "hinten" else 1.0, 0.5))
        os.environ["LS_COLNAME"] = "-colonly"
        return write_glb(os.path.join(out, nm + ".glb"), nm, M, extras=dict(extras, funktion="statisch", clips=[], zustand_info="Deckel aufgehebelt, schraeg nach oben verkantet"))
    os.environ["LS_COLNAME"] = "-col"
    T = 1.6; ks = [0.0, 0.25, 0.5, 0.75, 1.0]
    ang = [math.radians(95) * (1 - math.cos(math.pi * k)) / 2 for k in ks]
    q = [(math.sin(-a / 2), 0.0, 0.0, math.cos(-a / 2)) for a in ang]        # -x-Drehung: Vorderkante (+z) hebt sich
    anims = [dict(name="open", kanaele=[dict(node="blatt", path="rotation", values=q)], times=[k * T for k in ks]),
             dict(name="close", kanaele=[dict(node="blatt", path="rotation", values=q[::-1])], times=[k * T for k in ks])]
    return write_glb(os.path.join(out, nm + ".glb"), nm, M, parts={"blatt": D}, part_t={"blatt": [0.0, ya, ZH]}, anims=anims,
                     extras=dict(extras, funktion="animiert", clips=["open", "close"], ruhelage="zu", dauer_s=T))


if __name__ == "__main__":
    os.makedirs(OUT, exist_ok=True); log = []
    for l in _arg(2, list(SOCKEL)):
        for z in _arg(3, ZUSTAENDE):
            r = baue(l, z, OUT); log.append(r); print(r["name"], r["dreiecke"], round(r["bytes"] / 1e6, 2), "MB", flush=True)
    log.append(baue("mitte", "heil", OUT, grund=True))
    json.dump(log, open(os.path.join(OUT, "p47_log.json"), "w"), indent=1)
