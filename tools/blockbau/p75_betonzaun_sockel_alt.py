"""P75 Remaster alter Betonzaun mit Sockel 2x1 (alte IDs ls_block_betonzaun_sockel_{gerade,ende,ecke}_2x1), Block-Bauer 2, 18.12.;
Lord 16.12. 17:36 "alte Bloecke behalten, nur AAA auf 10"; Skill ls-block-remaster; Master v19 Kap. 04c/04d.
Vorlage alt_referenz/ls_block_betonzaun_sockel_*.jpg (Merkmale: block_katalog/tore_bb2/MERKMALE_betonzaun_sockel.md):
  Betonfertigteilzaun 2,02 x 2,3 m: Sockelbalken 0,4 m hoch / 0,3 m dick (in ~0,5-m-Stuecke mit Fasen gegliedert), Wandplatte 0,2 m dick
  mit Schaltafelfugen + Ankerloechern (Textur ls_beton, CC0, Original), umlaufende Schattenfuge ~0,1 m innen, Abdeckkappe 0,3 m breit,
  drei Spanndraehte (anthrazit) ueber der Kappe bis 2,5 m; ende = Endpfeiler rechts; ecke = duenne Wandscheibe 0,1 m nach hinten (1 m).
Texturen: ls_beton = Original (CC0, aus alten GLBs), 1:1 im Weltmass 1 m wie alt; Verwitterung (Regenlaeufer unter der Kappe,
  Spritzsaum, Algen, Abplatzer, Risse, Rostfahnen) als eigene Tafeltextur je Seite/Zustand darueber. Draht ls_stahl_anthrazit (Original).
Ergaenzt (begruendet): zwei schmale Flachstahl-Halter an den Drahtenden (alt schwebten die Draehte frei).
Zustaende: heil (benutzt: Laeufer, Spritzsaum), verwittert (mehr/dunklere Laeufer, Algen, Moos auf Sockel, Draht rostig),
  beschaedigt (Kappe an einem Ende abgebrochen mit Bewehrung, Sockelecke ausgebrochen, Risse/Abplatzer, Draht gerissen haengt),
  zerstoert (Platte oben ausgebrochen mit gezackter Bruchkante, Bewehrungsmatte sichtbar und verbogen, Kappenstueck und Brocken
  liegen in der Zelle, Draehte gerissen) - nichts kippt, alles bleibt in der Zelle (Lord 16.12. 14:07).
IDs: alte <id> (Grundform = mitte heil) und neue Raster-IDs ..._gerade_2x3 / _ende_2x3 / _ecke_2x2 _<mitte|vorn|hinten>[_zustand]
Aufruf: python p75_betonzaun_sockel_alt.py <ausgabe> [formen] [lagen] [zustaende]"""
import zlib, os, sys, math
import numpy as np
os.environ["LS_COLNAME"] = "-colonly"
from glbbau import Mesh, Mat, write_glb
import phmat as PH
from PIL import Image, ImageDraw, ImageFilter
_C = {}

OUT = sys.argv[1] if len(sys.argv) > 1 else "/tmp/p75"
def _arg(i, alle): return sys.argv[i].split(",") if len(sys.argv) > i and sys.argv[i] else alle

FORMEN = {"gerade": "ls_block_betonzaun_sockel_gerade_2x1", "ende": "ls_block_betonzaun_sockel_ende_2x1",
          "ecke": "ls_block_betonzaun_sockel_ecke_2x1"}
NEU = {"gerade": "ls_block_betonzaun_sockel_gerade_2x3", "ende": "ls_block_betonzaun_sockel_ende_2x3",
       "ecke": "ls_block_betonzaun_sockel_ecke_2x2"}            # Lagen-/Zustands-IDs nach Rasterregel (flach B x H, Ecke B x T); alte IDs bleiben
ALT_M = {"gerade": [2.02, 2.506, 0.3], "ende": [2.02, 2.506, 0.3], "ecke": [2.02, 2.506, 1.15]}
LAGEN = {"mitte": 0.0, "vorn": 0.35, "hinten": -0.35}
ZUSTAENDE = ["heil", "verwittert", "beschaedigt", "zerstoert"]
ST = {"heil": 0, "verwittert": 1, "beschaedigt": 2, "zerstoert": 3}
XE = 1.01                                    # Aussenkante (alt 2,02 breit)
YS, YP, YK = 0.4, 2.2, 2.3                   # Sockel-OK, Platten-OK, Kappen-OK
TS, TP, TK = 0.15, 0.1, 0.15                 # halbe Dicken Sockel / Platte / Kappe
XF, FB, FT = 0.894, 0.008, 0.006             # Schattenfuge: Lage, Breite, Tiefe
YF = 2.12
DRAHT = (2.34, 2.42, 2.5)
PER = 3.0                                    # Tafeltextur deckt 3 x 3 m (ganzzahlig -> Scan kachelt nahtlos weiter)
NPX = 2048
TQ = "cc0:ls_beton (Original, Weltmass 1 m wie alt, Verwitterung eigene Tafeltextur), cc0:alu_profil_anthrazit_pulverlack (= ls_stahl_anthrazit)"


def _rausch(rng, c, n):
    return np.asarray(Image.fromarray((rng.random(c) * 255).astype(np.uint8)).resize((n, n), Image.BICUBIC), np.float32) / 255


def _remap():
    """Scan ls_beton (1 m Kachel) auf die 3-m-Tafel umrechnen: Zeile r <-> y = 3 (1 - r/N), Spalte c <-> x = 3 c/N."""
    if "remap" in _C: return _C["remap"]
    al, nm, arm = PH.lade("ls_beton"); S = al.size[0]
    idx = (np.floor(((np.arange(NPX) / NPX * PER) % 1.0) * S)).astype(int)
    out = [np.asarray(im, np.uint8)[idx][:, idx] for im in (al, nm, arm)]
    _C["remap"] = out
    return out


def tafel_mat(form, seite, st):
    """Eigene Tafeltextur (Albedo) je Form/Seite/Zustand ueber dem Original-Scan; Normal/ORM geteilt."""
    key = ("tafel", form, seite, st)
    if key in _C: return _C[key]
    al, nm, arm = _remap(); N = NPX
    rng = np.random.default_rng(zlib.crc32(repr(("p75", form, seite, st)).encode()))
    col = al.astype(np.float32) * np.array((1.21, 1.17, 1.16), np.float32)                                # alt im Spielbild 138/131/109: Scan etwas heller, Laeufer dunkeln wieder ab
    ys = PER * (1 - (np.arange(N) + 0.5) / N); xs = (np.arange(N) + 0.5) / N * PER
    xs = np.where(xs > PER / 2, xs - PER, xs)                          # Spalte -> Welt-x (-1,5..1,5)
    Y = ys[:, None] * np.ones((1, N)); X = np.ones((N, 1)) * xs[None, :]
    px = N / PER
    # Makro-Fleckung
    mak = 1 + (_rausch(rng, (5, 5), N) - 0.5) * 0.10 + (_rausch(rng, (18, 18), N) - 0.5) * 0.06
    col *= mak[..., None]
    dunkel = np.zeros((N, N), np.float32); gruen = np.zeros((N, N), np.float32); rost = np.zeros((N, N), np.float32)
    # Regenlaeufer unter der Kappe (y 2,2) und unter der Sockeloberkante; mehr an Fugen/Enden
    lauf = Image.new("L", (N, N), 0); d = ImageDraw.Draw(lauf)
    nl = (26, 48, 52, 56)[st]
    for k in range(nl):
        x = rng.choice([rng.uniform(-1.0, 1.0), rng.choice([-0.94, 0.94, -0.45, 0.05, 0.55]) + rng.normal(0, 0.03)])
        L = rng.uniform(0.15, 1.5 if st else 1.0); w = rng.uniform(0.012, 0.05); a = rng.uniform(40, 110) * (1 + 0.35 * min(st, 2))
        for y0, Lm in ((YP, L), (YS, min(L, 0.38))):
            if y0 == YS and rng.random() < 0.55: continue
            steps = 16
            for j in range(steps):
                yy = y0 - Lm * j / steps; ww = w * (1 - 0.7 * j / steps); xx = x + rng.normal(0, 0.002) * j
                r = (1 - yy / PER) * N; c = (xx % PER) / PER * N
                d.ellipse((c - ww * px / 2, r - 0.5 * px * Lm / steps, c + ww * px / 2, r + 0.9 * px * Lm / steps), fill=int(min(255, a * (1 - 0.8 * j / steps))))
    lauf = np.asarray(lauf.filter(ImageFilter.GaussianBlur(6)), np.float32) / 255
    dunkel += lauf * 0.55 * (0.7 + 0.6 * _rausch(rng, (40, 8), N))
    # Spritzsaum am Fuss (Sockel) + Kante unter der Kappe
    spritz = np.clip(1 - Y / (0.28 + 0.12 * _rausch(rng, (1, 30), N)), 0, 1) ** 1.5
    dunkel += spritz * (0.28 + 0.1 * min(st, 2))
    dunkel += np.clip(1 - np.abs(Y - YP) / 0.05, 0, 1) * 0.18
    # Algen/Moos (verwittert+): unten an der Platte und auf dem Sockel, fleckig
    if st:
        fl = _rausch(rng, (14, 14), N) * 0.6 + _rausch(rng, (50, 50), N) * 0.4
        zone = np.clip(1 - np.abs(Y - 0.5) / 0.35, 0, 1) + np.clip(1 - np.abs(Y - YP + 0.1) / 0.12, 0, 1) * 0.5
        gruen += np.clip((fl - 0.5) * 3, 0, 1) * zone * (0.5 + 0.2 * min(st, 2))
    # Risse + Abplatzer mit Rostfahne (beschaedigt/zerstoert)
    riss = Image.new("L", (N, N), 0); dr = ImageDraw.Draw(riss); abpl = Image.new("L", (N, N), 0); da = ImageDraw.Draw(abpl)
    if st >= 2:
        for _ in range((3, 6)[st - 2]):
            x, y = rng.uniform(-0.9, 0.9), rng.uniform(0.6, 2.1); pts = []
            ang = rng.uniform(-2.2, -0.9)
            for j in range(int(rng.integers(10, 22))):
                pts.append((x / PER * N, (1 - y / PER) * N)); ang += rng.normal(0, 0.35)
                x += math.cos(ang) * 0.035; y += math.sin(ang) * 0.035
            for o in (0, N): dr.line([(a + o, b) for a, b in pts], fill=230, width=1)
        for _ in range((3, 6)[st - 2]):
            x, y = rng.uniform(-0.9, 0.9), rng.choice([rng.uniform(0.45, 0.7), rng.uniform(1.6, 2.15)]); rr = rng.uniform(0.03, 0.08)
            poly = [((x + math.cos(t) * rr * rng.uniform(0.6, 1.2)) / PER * N, (1 - (y + math.sin(t) * rr * rng.uniform(0.5, 1.0)) / PER) * N)
                    for t in np.linspace(0, 2 * math.pi, 14, endpoint=False)]
            for o in (0, N): da.polygon([(a + o, b) for a, b in poly], fill=255)
            if rng.random() < 0.7:                                        # Bewehrung rostet -> Fahne nach unten
                c = x / PER * N + (N if x < 0 else 0); r0 = (1 - y / PER) * N
                rl = Image.new("L", (N, N), 0); ImageDraw.Draw(rl).polygon([(c - rr * px * 0.4, r0), (c + rr * px * 0.4, r0), (c + 2, r0 + rng.uniform(0.2, 0.5) * px), (c - 2, r0 + rng.uniform(0.2, 0.5) * px)], fill=200)
                rost += np.asarray(rl.filter(ImageFilter.GaussianBlur(5)), np.float32) / 255
    riss = np.asarray(riss.filter(ImageFilter.GaussianBlur(0.8)), np.float32) / 255
    abpl = np.asarray(abpl.filter(ImageFilter.GaussianBlur(1.2)), np.float32) / 255
    # zusammensetzen
    col *= (1 - np.clip(dunkel, 0, 0.6))[..., None]
    col = col * (1 - gruen[..., None] * 0.45) + np.array((58, 70, 34), np.float32) * gruen[..., None] * 0.45
    rs = np.clip(rost, 0, 1)[..., None] * 0.6
    col = col * (1 - rs) + np.array((112, 64, 36), np.float32) * rs
    ab = abpl[..., None]
    rauh = 1 + (_rausch(rng, (300, 300), N) - 0.5) * 0.25
    col = col * (1 - ab) + np.array((150, 145, 128), np.float32) * rauh[..., None] * ab        # frischer Bruch heller, koernig
    col *= (1 - riss * 0.5)[..., None]
    img = Image.fromarray(np.clip(col, 0, 255).astype(np.uint8))
    if "nm" not in _C:
        _C["nm"] = PH._jpg(Image.fromarray(nm), N, 90)
        o = arm.copy(); o[..., 2] = 0
        _C["orm"] = PH._jpg(Image.fromarray(o), N, 88)
    m = Mat("ls_bzs_tafel_%s_%s_%d" % (form, seite, st), "x", custom=(PH._jpg(img, N, 90), _C["nm"], _C["orm"]), metal=1.0, rough=1.0, uv=1.0 / PER)
    m.noatlas = True; _C[key] = m
    return m


def mats(form, zust):
    st = ST[zust]; v = st > 0
    m = dict(st=st,
             beton=PH.mat("ls_beton", 1.0, name="ls_bzs_beton_%d" % min(st, 2), n=1024, metal=0.0, dunkel=(1.0, 0.9, 0.88)[min(st, 2)]),
             bruch=PH.mat("ls_beton", 1.0, name="ls_bzs_bruch", n=512, metal=0.0, tint=(146, 142, 128), rough_add=0.1),
             draht=PH.mat("alu_profil_anthrazit_pulverlack", 1.0, name="ls_bzs_draht_%d" % min(st, 1), tint=(40, 42, 44), n=256, metal=0.6,
                          rost_von="rusty_metal_02" if v else None, rost=0.5, rost_fein=2, rost_ton=0.6),
             halter=PH.mat("alu_profil_anthrazit_pulverlack", 1.0, name="ls_bzs_halter_%d" % min(st, 1), tint=(44, 48, 52), n=512, metal=0.5,
                           rost_von="rusty_metal_02" if v else None, rost=0.35, rost_fein=2, rost_ton=0.6, rost_flecken=0.15 if v else 0.0, saat=5),
             fuge=PH.farbe("ls_bzs_fuge", (52, 50, 44), rough=0.95, metal=0.0),
             eisen=PH.farbe("ls_bzs_bewehrung", (92, 54, 34), rough=0.85, metal=0.4),
             moos=PH.farbe("ls_bzs_moos", (58, 72, 34), rough=0.95, metal=0.0))
    m["moos"].double = True
    m["vorn"] = tafel_mat(form, "v", st); m["hinten"] = tafel_mat(form, "h", st)
    return m


def fassade(M, mat, x0, x1, y0, y1, z, s):
    """Sichtflaeche (Tafeltextur) in Ebene z, Normale s*z."""
    M.quad(mat, (x0, y0, z), (x1, y0, z), (x1, y1, z), (x0, y1, z), hint=np.array([0, 0, s]))


def balken(M, m, x0, x1, y0, y1, t, zf, ch=0.012):
    """Quader (Kachel-Scan) mit Tafel-Ueberzug vorn/hinten (1 mm davor, innerhalb der Fase)."""
    M.box(m["beton"], x0, x1, y0, y1, zf - t, zf + t, ch=ch, col=False)
    for s, k in ((1, "vorn"), (-1, "hinten")):
        fassade(M, m[k], x0 + ch, x1 - ch, y0 + ch, y1 - ch, zf + s * (t + 0.001), s)


def platte(M, m, zf, x0, x1, top, ende_l=True, ende_r=True):
    """Wandplatte als Flaechen: vorn/hinten Tafeltextur mit Schattenfugen (x=+-XF, y=YF), Stirnen, Bruchkante oben (top(x), stetig)."""
    xs = sorted(set([x0, x1] + [x for x in np.arange(-0.99, 0.991, 0.04)] + [-XF - FB / 2, -XF + FB / 2, XF - FB / 2, XF + FB / 2]))
    xs = [x for x in xs if x0 - 1e-6 <= x <= x1 + 1e-6]
    def flaeche(k, a, b, y0, ha, hb, z, s):
        if ha <= y0 + 1e-4 and hb <= y0 + 1e-4: return
        M.quad(m[k], (a, y0, z), (b, y0, z), (b, max(hb, y0), z), (a, max(ha, y0), z), hint=np.array([0, 0, s]))
    for s, k in ((1, "vorn"), (-1, "hinten")):
        z = zf + s * TP; zr = zf + s * (TP - FT)
        for a, b in zip(xs[:-1], xs[1:]):
            ha, hb = top(a), top(b)
            if max(ha, hb) <= YS + 0.01: continue
            xm = 0.5 * (a + b)
            if abs(abs(xm) - XF) < FB / 2 + 1e-6:
                flaeche(k, a, b, YS, ha, hb, zr, s)
                for xx, sx, hh in ((a, 1, ha), (b, -1, hb)):
                    M.quad(m["fuge"], (xx, YS, zr), (xx, YS, z), (xx, hh, z), (xx, hh, zr), hint=np.array([sx, 0, 0]))
            elif abs(xm) < XF and min(ha, hb) > YF + FB:
                flaeche(k, a, b, YS, YF, YF, z, s); flaeche(k, a, b, YF, YF + FB, YF + FB, zr, s); flaeche(k, a, b, YF + FB, ha, hb, z, s)
                M.quad(m["fuge"], (a, YF, zr), (b, YF, zr), (b, YF, z), (a, YF, z), hint=np.array([0, 1, 0]))
                M.quad(m["fuge"], (a, YF + FB, zr), (b, YF + FB, zr), (b, YF + FB, z), (a, YF + FB, z), hint=np.array([0, -1, 0]))
            else:
                flaeche(k, a, b, YS, ha, hb, z, s)
    for a, b in zip(xs[:-1], xs[1:]):                                            # Bruchkante (nur wo unter der Kappe frei)
        ha, hb = top(a), top(b)
        if min(ha, hb) < YP - 1e-3 and max(ha, hb) > YS + 0.01:
            M.quad(m["bruch"], (a, ha, zf - TP), (b, hb, zf - TP), (b, hb, zf + TP), (a, ha, zf + TP), hint=np.array([0, 1, 0]))
    for xx, sx, on in ((x0, -1, ende_l), (x1, 1, ende_r)):
        if on and top(xx) > YS + 0.01:
            M.quad(m["beton"], (xx, YS, zf - TP), (xx, YS, zf + TP), (xx, top(xx), zf + TP), (xx, top(xx), zf - TP), hint=np.array([sx, 0, 0]))


def bewehrung(M, m, zf, x0, x1, top, rng, verbogen=0.0):
    """Bewehrungsmatte (Stabstahl 8 mm, Raster 0,15) im ausgebrochenen Bereich, oben verbogen."""
    for x in np.arange(-0.9, 0.91, 0.15):
        if not (x0 < x < x1): continue
        h = top(x)
        if h > YP - 0.02: continue
        L = rng.uniform(0.06, 0.22); b = rng.uniform(-1, 1) * verbogen
        p0 = (x, h - 0.02, zf + 0.03); p1 = (x + b * 0.1, h + L * 0.6, zf + 0.03 + abs(b) * 0.06); p2 = (x + b * 0.25, h + L, zf + 0.03 + abs(b) * 0.2)
        M.tube(m["eisen"], p0, p1, 0.005, segs=6, caps=False, col=False); M.tube(m["eisen"], p1, p2, 0.005, segs=6, caps=True, col=False)
    for y in np.arange(0.55, YP, 0.15):
        xs = [x for x in np.linspace(x0, x1, 40) if top(x) < y - 0.03]
        if len(xs) > 3 and rng.random() < 0.45:
            xa_, xb_ = min(xs) - 0.02, max(xs) + 0.02; L = min(0.3, (xb_ - xa_) * rng.uniform(0.15, 0.35))
            for x_s, sx in ((xa_, 1),):
                l = L * rng.uniform(0.5, 1.0)
                M.tube(m["eisen"], (x_s, y, zf - 0.03), (x_s + sx * l * 0.6, y + rng.uniform(-0.02, 0.05), zf - 0.03 + rng.uniform(0.0, 0.05)), 0.004, segs=6, caps=False, col=False)
                M.tube(m["eisen"], (x_s + sx * l * 0.6, y + 0.01, zf - 0.03 + 0.02), (x_s + sx * l, y + rng.uniform(-0.08, 0.1), zf - 0.03 + rng.uniform(0.05, 0.16)), 0.004, segs=6, caps=True, col=False)


def drahtzug(M, m, zf, st, rng, xl=-0.92, xr=0.92, kappe_r=XE):
    """Flachstahl-Halter an den Enden + drei Spanndraehte; beschaedigt: oberer Draht gerissen und haengt; zerstoert: alle gerissen."""
    for x in (xl, xr):
        if x > kappe_r - 0.03: continue
        M.box(m["halter"], x - 0.02, x + 0.02, YK - 0.03, 2.506, zf - 0.004, zf + 0.004, ch=0.0, col=False)
    for i, y in enumerate(DRAHT):
        riss = (st == 2 and i == 2) or (st == 3)
        if not riss:
            sag = 0.006 + 0.01 * (st == 1)
            mid = (0.5 * (xl + xr), y - sag, zf)
            M.tube(m["draht"], (xl, y, zf), mid, 0.0035, segs=6, caps=False, col=False); M.tube(m["draht"], mid, (xr, y, zf), 0.0035, segs=6, caps=False, col=False)
            continue
        for x0, sx in ((xl, 1), (xr, -1)):                                   # zwei Enden haengen herab
            if x0 > kappe_r - 0.03: continue
            L = rng.uniform(0.3, 0.8); pts = [np.array([x0, y, zf])]
            for j in range(6):
                t = (j + 1) / 6
                pts.append(np.array([x0 + sx * L * 0.5 * t + rng.normal(0, 0.01), y - L * t ** 1.4 * 0.9, zf + 0.04 * t * (1 if i % 2 else -1)]))
            for a, b in zip(pts[:-1], pts[1:]):
                M.tube(m["draht"], tuple(a), tuple(b), 0.0035, segs=5, caps=False, col=False)


def brocken(M, m, x, z, rng, g=0.12):
    mk = M.mark()
    a, b, c = g * rng.uniform(0.6, 1.0), g * rng.uniform(0.35, 0.6), g * rng.uniform(0.5, 0.9)
    M.box(m["bruch"], -a / 2, a / 2, 0, b, -c / 2, c / 2, ch=0.01, col=False)
    w = rng.uniform(0, 2 * math.pi); t = rng.uniform(-0.25, 0.25)
    R = np.array([[math.cos(w), 0, math.sin(w)], [0, 1, 0], [-math.sin(w), 0, math.cos(w)]]) @ np.array([[1, 0, 0], [0, math.cos(t), -math.sin(t)], [0, math.sin(t), math.cos(t)]])
    M.xform(mk, R, (x, -0.01, z))


def wand(M, m, form, zf, st, rng, sz):
    """Gerade Wand (Sockel, Platte, Kappe, Draht) um zf; liefert Kollisionsquader."""
    # Sockel in vier Stuecke (~0,5 m) mit Fasen; beschaedigt: Ecke rechts oben ausgebrochen
    grenzen = [-XE, -0.5, 0.0, 0.5, 0.85 if form == "ende" else XE]
    for i, (a, b) in enumerate(zip(grenzen[:-1], grenzen[1:])):
        a2 = a + (0.002 if i else 0); b2 = b - (0.002 if i < 3 else 0)
        if st >= 2 and i == 3 and form != "ende":
            balken(M, m, a2, b2 - 0.14, 0.0, YS, TS, zf); balken(M, m, b2 - 0.14, b2, 0.0, YS - 0.13, TS, zf)
            M.box(m["bruch"], b2 - 0.135, b2 - 0.005, YS - 0.13, YS - 0.1, zf - TS + 0.02, zf + TS - 0.02, ch=0.01, col=False)
        else:
            balken(M, m, a2, b2, 0.0, YS, TS, zf)
    # Moos auf der Sockeloberseite (Nordseite)
    if st:
        for _ in range(8 + 6 * min(st, 2)):
            x = rng.uniform(-0.95, 0.95); s = rng.choice([-1, 1]); w = rng.uniform(0.04, 0.14); d = rng.uniform(0.02, 0.05)
            z0 = zf + s * TP; z1 = zf + s * min(TS - 0.012, TP + d)
            M.quad(m["moos"], (x, YS + 0.002, z0), (x + w, YS + 0.002, z0), (x + w * 0.8, YS + 0.002, z1), (x + w * 0.2, YS + 0.002, z1), hint=np.array([0, 1, 0]))
    # Platte (zerstoert: oben rechts gezackt ausgebrochen)
    xr = 0.85 if form == "ende" else 0.99
    if st == 3:
        xa = rng.uniform(-0.35, -0.1); xb = xr; tief = rng.uniform(1.0, 1.3)
        knoten = np.linspace(xa, xb, 9); hk = [YP] + [YP - tief * ((k - xa) / (xb - xa)) ** 0.55 + rng.normal(0, 0.05) for k in knoten[1:]]
        def top(x):
            if x <= xa: return YP
            return float(np.clip(np.interp(x, knoten, hk) + 0.025 * math.sin(x * 61.0), YS + 0.2, YP))
    else:
        def top(x): return YP
    platte(M, m, zf, -0.99, xr, top, ende_r=form != "ende")
    if st == 3: bewehrung(M, m, zf, -0.99, xr, top, rng, verbogen=1.0)
    # Kappe (beschaedigt: rechtes Ende abgebrochen; zerstoert: ueber dem Ausbruch fehlt sie, Stueck liegt im Feld)
    kr = 0.85 if form == "ende" else XE
    if st == 2: kr = 0.78 if form != "ende" else 0.6
    if st == 3: kr = xa + 0.05
    balken(M, m, -XE, kr, YP, YK, TK, zf, ch=0.01)
    if kr < (0.85 if form == "ende" else XE) - 0.01:
        M.quad(m["bruch"], (kr + 0.001, YP + 0.01, zf - TK + 0.01), (kr + 0.001, YP + 0.01, zf + TK - 0.01), (kr + 0.001, YK - 0.01, zf + TK - 0.01), (kr + 0.001, YK - 0.01, zf - TK + 0.01), hint=np.array([1, 0, 0]))
        for dz in (-0.06, 0.06):
            M.tube(m["eisen"], (kr - 0.05, YP + 0.05, zf + dz), (kr + rng.uniform(0.06, 0.12), YP + 0.05 + rng.uniform(-0.02, 0.05), zf + dz + rng.uniform(-0.02, 0.02)), 0.005, segs=6, caps=True, col=False)
        if st == 2:                                                          # Kappenrest auf der Platte bleibt nicht - Stueck liegt am Fuss
            brocken(M, m, 0.75, zf + sz * 0.3, rng, g=0.2)
    drahtzug(M, m, zf, st, rng, xr=0.8 if form == "ende" else 0.92, kappe_r=kr)
    if st == 3:
        mk = M.mark(); balken(M, m, -0.5, 0.0, 0, 0.1, TK, 0.0, ch=0.01)     # abgebrochenes Kappenstueck liegt flach im Feld
        w = rng.uniform(-0.25, 0.25); R = np.array([[math.cos(w), 0, math.sin(w)], [0, 1, 0], [-math.sin(w), 0, math.cos(w)]])
        M.xform(mk, R, (0.45, 0.0, zf + sz * 0.3))
        for _ in range(7): brocken(M, m, rng.uniform(-0.1, 0.9), zf + sz * rng.uniform(0.18, 0.32), rng, g=rng.uniform(0.07, 0.16))
    cols = [("box", (-XE, XE, 0.0, YS, zf - TS, zf + TS)), ("box", (-0.99, xr, YS, YP if st < 3 else YS + 0.9, zf - TP, zf + TP)),
            ("box", (-XE, kr, YP, YK, zf - TK, zf + TK))]
    return cols


def endpfeiler(M, m, zf, st):
    balken(M, m, 0.85, XE, 0.0, YK, 0.14, zf, ch=0.012)
    for sg in (1, -1):                                                          # Schattenfuge Pfeiler/Platte wie alt
        fassade(M, m["fuge"], 0.856, 0.864, 0.012, YK - 0.012, zf + sg * 0.1415, sg)


def baue(form, lage, zust, out, grund=False):
    idb = FORMEN[form]; zf = LAGEN[lage]; st = ST[zust]
    nm = idb if grund else "%s_%s%s" % (NEU[form], lage, "" if zust == "heil" else "_" + zust)
    rng = np.random.default_rng(zlib.crc32(repr(("p75", form, lage, zust)).encode()))
    m = mats(form, zust); M = Mesh()
    sz = -1.0 if zf > 0.01 else 1.0                                              # Richtung Zellmitte / Innenseite
    if form == "ecke": sz = 1.0
    cols = wand(M, m, form, zf, st, rng, sz)
    if form == "ende": endpfeiler(M, m, zf, st); cols.append(("box", (0.85, XE, 0.0, YK, zf - 0.14, zf + 0.14)))
    bm = [2, 3, 1]; lo, hi = (-1.0, -0.02, -0.5), (1.0, 2.52, 0.5)
    if form == "ecke":                                                           # duenne Wandscheibe 0,1 m nach hinten (+z), 1 m lang wie alt
        mk = M.mark(); m2 = dict(m)
        z0 = zf + TP; L = 0.9                                                     # bis z = 1,0 wie alt (Tiefe gesamt 1,15)
        top = (lambda x: YK) if st < 3 else (lambda x: YK - 0.35 * max(0.0, x - 0.5) / 0.5 * (1 + 0.15 * math.sin(x * 40)))
        # lokal: Platte entlang x' in [0, L], Dicke +-0.05 um z'=0; danach x' -> Welt +z, z' -> Welt x
        xs = np.arange(0.0, L + 1e-6, 0.05)
        for s, k in ((1, "vorn"), (-1, "hinten")):
            for a, b in zip(xs[:-1], xs[1:]):
                fassade(M, m[k], a, b, 0.0, top(0.5 * (a + b)), s * 0.05, s)
        for a, b in zip(xs[:-1], xs[1:]):
            M.quad(m["beton"] if st < 3 else m["bruch"], (a, top(0.5 * (a + b)), -0.05), (b, top(0.5 * (a + b)), -0.05), (b, top(0.5 * (a + b)), 0.05), (a, top(0.5 * (a + b)), 0.05), hint=np.array([0, 1, 0]))
        M.quad(m["beton"], (L, 0, -0.05), (L, 0, 0.05), (L, top(L - 0.01), 0.05), (L, top(L - 0.01), -0.05), hint=np.array([1, 0, 0]))
        R = np.array([[0, 0, -1], [0, 1, 0], [1, 0, 0]], float)                 # lokal x -> Welt +z, lokal z -> Welt -x
        M.xform(mk, R, (0.95, 0.0, z0 - 0.0))
        cols.append(("box", (0.9, 1.0, 0.0, YK, z0, z0 + L)))
        bm = [2, 3, 2]; lo, hi = (-1.0, -0.02, -0.5), (1.0, 2.52, 1.5)
    M.cols[:] = cols
    extras = dict(funktion="statisch", form=form, variante="alt", lage=lage, zustand=zust, block_masse=bm, remaster_von_alt=True,
                  alt_masse_m=ALT_M[form], alt_id=idb, textur_quelle=TQ, material="beton", schaden_beim_beruehren=False,
                  quellen=["CC0 ls_beton, alu_profil_anthrazit_pulverlack (aus alten GLBs), Poly Haven CC0 rusty_metal_02"])
    if st == 3: extras["zustand_info"] = "Platte oben ausgebrochen (Bewehrung sichtbar), Kappenstueck und Brocken liegen in der Zelle, Draehte gerissen"
    M.einpassen(lo, hi, rand=-0.005)
    return write_glb(os.path.join(out, nm + ".glb"), nm, M, extras=extras)


if __name__ == "__main__":
    os.makedirs(OUT, exist_ok=True)
    for f in _arg(2, list(FORMEN)):
        for l in _arg(3, list(LAGEN)):
            for z in _arg(4, ZUSTAENDE):
                r = baue(f, l, z, OUT); print(r["name"], r["dreiecke"], round(r["bytes"] / 1e6, 2), "MB", flush=True)
        if not (len(sys.argv) > 3 and sys.argv[3]):
            print(baue(f, "mitte", "heil", OUT, grund=True)["name"])
