"""P84 Haustueren in Stilen (Planer FEHLLISTE_MASTER Zeile "Haustueren in 8 Stilen", Prioritaet 2), Block-Bauer 2, 18.12.;
Master v19 Kap. 04c/04d; Lord 15.12. "4-5 Varianten", 16.12. Charakter auch fuer neue Bloecke (Gebrauchsspuren, nie fabrikneu).
Stile: landhaus_gruen (Holz tannengruen lackiert, 2 Kassetten, 4-Feld-Fenster mit Sprossen, Messing), altbau_weiss (cremeweiss, hohe
Doppelscheibe mit Profilleisten, Kassetten, Messing-Briefschlitz), alu_anthrazit (glattes Alu-Paneel RAL 7016, seitlicher Milchglasstreifen,
Edelstahl-Stossgriff), stahl_grau (Sicherheitstuer mit zwei Sicken, Spion, Wechselgarnitur), siebziger_holz (Teak, drei Rautenfenster
Ornamentglas, Zierleisten). Zarge, Glas, Spuren, Splitter, Scherben aus p60 (FREI-Haustuer).
IDs: ls_block_haustuer_<stil>_1x2_<mitte|vorn|hinten>[_zustand]
Aufruf: python3 p84_haustuer_stile.py <ausgabe> [stile] [lagen] [zustaende]"""
import os, sys, math, zlib
import numpy as np
from glbbau import Mesh, write_glb
import phmat as PH
import p60_holztuer_alt as P60

OUT = sys.argv[1] if len(sys.argv) > 1 else "/tmp/p84"
def _arg(i, alle): return sys.argv[i].split(",") if len(sys.argv) > i and sys.argv[i] else alle
ZUSTAENDE = ["heil", "verwittert", "beschaedigt", "zerstoert"]
H = 2.0
B_ = dict(ZB=0.075, ZT=0.18, FT=0.056, schwelle=0.02, lagen={"mitte": 0.0, "vorn": 0.405, "hinten": -0.405})
AUS = (0.52, 0.18, 0.66, 0.42)          # metal_plate_02 ohne Plattenfugen

STILE = {
    "landhaus_gruen": dict(holz=True, farbe=(38, 64, 46), zarge=(196, 190, 176), beschlag="messing"),
    "altbau_weiss": dict(holz=True, farbe=(206, 200, 184), zarge=(206, 200, 184), beschlag="messing"),
    "alu_anthrazit": dict(holz=False, farbe=(50, 55, 58), zarge=(50, 55, 58), beschlag="edelstahl"),
    "stahl_grau": dict(griff_y1=1.40, holz=False, farbe=(100, 104, 106), zarge=(70, 72, 72), beschlag="edelstahl"),
    "siebziger_holz": dict(holz=True, farbe=(104, 66, 38), zarge=(92, 58, 34), beschlag="messing", natur=True),
}


_M = {}
def mats(stil, zust):
    key = (stil, zust)
    if key in _M: return _M[key]
    S = STILE[stil]; st = {"heil": 0, "verwittert": 1, "beschaedigt": 1, "zerstoert": 2}[zust]; sfx = "%s_%d" % (stil, st)
    if S["holz"]:
        if S.get("natur"):            # geoeltes Teak: Maserung sichtbar, verwittert vergraut
            t = [S["farbe"], (118, 92, 68), (124, 102, 82)][st]
            lack = PH.mat("oak_veneer_01", P60.INNEN_K, name="ls_hs_lack_" + sfx, tint=t, metal=0.0, rough_add=0.1 * st)
        else:                         # Lack auf Holz: Maserung schwach, verwittert ausgeblichen + stumpf
            f = [1.0, 1.12, 1.15][st]
            t = tuple(int(min(255, c * f + (14 if st else 0))) for c in S["farbe"])
            lack = PH.mat("oak_veneer_01", P60.INNEN_K, name="ls_hs_lack_" + sfx, tint=t, metal=0.0, flach=0.75, ruhig=0.6, rough_add=-0.25 + 0.2 * st, grau=0.25 * st)
        zt = tuple(int(c * [1, 0.96, 0.94][st]) for c in S["zarge"])
        zarge = PH.mat("oak_veneer_01", P60.INNEN_K, name="ls_hs_zarge_" + sfx, tint=zt, metal=0.0, flach=0.7, ruhig=0.6, rough_add=-0.15 + 0.2 * st)
    else:
        lack = PH.mat("metal_plate_02", 0.5, name="ls_hs_lack_" + sfx, tint=S["farbe"], metal=0.25, rough=0.55, flach=0.6, ruhig=0.7, ausschnitt=AUS,
                      rough_add=0.12 * st, grau=0.2 * st, rost_von="rusty_metal_02" if st else None, rost=(0, 0.06, 0.14)[st], rost_farbe=(0.30, 0.21, 0.16), saat=7 + st)
        zarge = PH.mat("metal_plate_02", 0.5, name="ls_hs_zarge_" + sfx, tint=S["zarge"], metal=0.3, rough=0.55, flach=0.6, ruhig=0.7, ausschnitt=AUS, rough_add=0.1 * st)
    if S["beschlag"] == "messing":
        besch = PH.mat("metal_plate_02", 0.3, name="ls_hs_messing_%d" % st, tint=[(176, 136, 66), (128, 104, 62), (110, 92, 60)][st], metal=1.0, rough=0.38 + 0.12 * st,
                       flach=0.7, ruhig=0.8, ausschnitt=AUS, dunkel=0.9)
    else:
        besch = PH.mat("metal_plate_02", 0.3, name="ls_hs_edelstahl_%d" % st, tint=(150, 152, 152), metal=1.0, rough=0.34 + 0.1 * st, flach=0.7, ruhig=0.8, ausschnitt=AUS)
    m = dict(holz=lack, quer=lack, zarge=zarge, eisen=besch, zink=besch,
             schwelle=PH.mat("metal_plate_02", 1.0, name="ls_ht_schwelle", n=256, metal=0.8, tint=(40, 40, 40)),
             dichtung=PH.farbe("ls_hs_dichtung", (30, 30, 30), 0.8))
    _M[key] = m
    return m


def kassette(B, mat, xa, xb, ya, yb, z0, z1, tief=0.012):
    """Kassettenfeld: vertieftes Feld mit aufgedoppelter, abgefaster Fuellung (Profil wie Landhaustuer)."""
    B.box(mat, xa, xb, ya, yb, z0 + tief, z1 - tief, ch=0.002, col=False)                                  # Grund
    r = 0.028
    B.box(mat, xa + r, xb - r, ya + r, yb - r, z0 + tief, z1 - 0.004, ch=0.011, col=False)                 # Spiegel mit breiter Fase
    for (p0, p1, q0, q1) in ((xa, xb, ya, ya + 0.008), (xa, xb, yb - 0.008, yb), (xa, xa + 0.008, ya, yb), (xb - 0.008, xb, ya, yb)):
        B.box(mat, p0, p1, q0, q1, z0 + tief, z1 - tief + 0.006, ch=0.002, col=False)                       # Profilleiste


def glasfeld(B, m, xa, xb, ya, yb, z1, glas_z, sprossen, zust, rng, kaputt, ton=None, web=False):
    """Fensterfeld im Blatt: Glasleisten vorn, Sprossen, Scheibe(n)."""
    nx, ny = sprossen; L = 0.018
    for (p0, p1, q0, q1) in ((xa, xb, ya, ya + 0.02), (xa, xb, yb - 0.02, yb), (xa, xa + 0.02, ya, yb), (xb - 0.02, xb, ya, yb)):
        B.box(m["holz"], p0, p1, q0, q1, 0.004, z1 - 0.006, ch=0.002, col=False)
    xs = [xa + (xb - xa) * k / nx for k in range(nx + 1)]; ys = [ya + (yb - ya) * k / ny for k in range(ny + 1)]
    for x in xs[1:-1]: B.box(m["holz"], x - L / 2, x + L / 2, ya, yb, -0.008, z1 - 0.008, ch=0.003, col=False)
    for y in ys[1:-1]: B.box(m["holz"], xa, xb, y - L / 2, y + L / 2, -0.008, z1 - 0.008, ch=0.003, col=False)
    i = 0
    for a, b in zip(xs, xs[1:]):
        for c, d in zip(ys, ys[1:]):
            g = zust if i in kaputt else ("verwittert" if zust != "heil" else "heil")
            P60.scheibe(B, P60.glas_mat(g, web=(web and i == 0), ton=ton), a + (0.012 if a == xa else L / 2), b - (0.012 if b == xb else L / 2),
                        c + (0.012 if c == ya else L / 2), d - (0.012 if d == yb else L / 2), glas_z, g, rng)
            i += 1
    return i


def raute(B, m, cx, cy, s, z1, zust, rng, kaputt, ton):
    """Rautenfenster (70er): Rahmen als 4 schraege Leisten, Ornamentglas als zwei Dreiecke (kein P60.scheibe: schraeg)."""
    gm = P60.glas_mat("heil" if zust == "heil" else "verwittert", web=False, ton=ton)
    pts = [(cx, cy + s), (cx + s, cy), (cx, cy - s), (cx - s, cy)]
    for p, q in zip(pts, pts[1:] + pts[:1]):
        mx, my = (p[0] + q[0]) / 2, (p[1] + q[1]) / 2; L = math.hypot(q[0] - p[0], q[1] - p[1]); a = math.atan2(q[1] - p[1], q[0] - p[0])
        mk = B.mark(); B.box(m["holz"], -L / 2 - 0.012, L / 2 + 0.012, -0.012, 0.012, 0.004, z1 - 0.004, ch=0.003, col=False)
        R = np.array([[math.cos(a), -math.sin(a), 0], [math.sin(a), math.cos(a), 0], [0, 0, 1]]); B.xform(mk, R, (mx, my, 0))
    if not kaputt:
        uv = lambda x, y: ((x - cx + s) / (2 * s), 1 - (y - cy + s) / (2 * s))
        for z, h in ((0.0015, 1.0), (-0.0015, -1.0)):
            B.tri(gm, (pts[3][0], pts[3][1], z), (pts[2][0], pts[2][1], z), (pts[1][0], pts[1][1], z), hint=np.array([0, 0, h]), uvs=[uv(*pts[3]), uv(*pts[2]), uv(*pts[1])])
            B.tri(gm, (pts[3][0], pts[3][1], z), (pts[1][0], pts[1][1], z), (pts[0][0], pts[0][1], z), hint=np.array([0, 0, h]), uvs=[uv(*pts[3]), uv(*pts[1]), uv(*pts[0])])


_SP = {}
def spuren_mat(stil, zust, bw, y0, y1, xd):
    """Gebrauchsspuren Haustuer aussen (Alpha-Bild ueber das Blatt, u = x/bw, v = 0 oben), alles lokal und weich auslaufend:
    speckiger Griffschmutz um Knauf/Schloss, Schlosskante abgegriffen, Fussabrieb/Schuhkicks, Spritzwasser unten; verwittert+ abgeplatzter
    Lack an Unterkante und Schlosskante (Holz/Grundierung sichtbar, scharfe Raender), Wasserrand. Kein Flaechenschleier (sonst Kastenkante)."""
    key = (stil, zust)
    if key in _SP: return _SP[key]
    from PIL import Image, ImageDraw, ImageFilter
    import io
    from glbbau import Mat
    S = STILE[stil]; st = {"heil": 0.55, "verwittert": 1.0, "beschaedigt": 1.2, "zerstoert": 1.45}[zust]
    rng = np.random.default_rng(zlib.crc32(("hsp" + stil + zust).encode()))
    W, Hh = 512, 1024; sx = W / bw; sy = Hh / (y1 - y0); P = lambda x, y: (x * sx, (y1 - y) * sy)
    col = np.zeros((Hh, W, 3), np.float32); al = np.zeros((Hh, W), np.float32); rau = np.full((Hh, W), 0.9, np.float32)
    yy, xx = np.mgrid[0:Hh, 0:W].astype(np.float32); X = xx / sx; Y = y1 - yy / sy
    def rausch(cells):
        r = rng.random(cells).astype(np.float32)
        return np.asarray(Image.fromarray((r * 255).astype(np.uint8)).resize((W, Hh), Image.BICUBIC), np.float32) / 255
    def leg(a, c, r=None):
        nonlocal col, al, rau
        a = np.clip(a, 0, 1); na = al + a * (1 - al); col = (col * al[..., None] * (1 - a[..., None]) + np.array(c, np.float32) * a[..., None]) / np.maximum(na[..., None], 1e-4)
        if r is not None: rau = rau * (1 - a) + r * a
        al = na
    n1, n2, n3 = rausch((8, 16)), rausch((40, 80)), rausch((90, 180))
    metall = not S["holz"]
    hell = sum(S["farbe"]) / 3 > 140
    dreck = (58, 48, 36) if hell else (30, 26, 20)
    # Griffzone: speckig (glaenzender), um Knauf/Stossgriff, laeuft bis x = bw-0,22 auf 0 aus
    speck = np.exp(-(((X - xd) / 0.055) ** 2 + ((Y - 1.06) / 0.13) ** 2)) * (0.5 + 0.2 * st) * (0.55 + 0.6 * n3)
    kante = np.clip(1 - (bw - X) / 0.035, 0, 1) ** 0.8 * np.exp(-((Y - 1.02) / 0.2) ** 2) * (0.42 + 0.2 * st) * (0.4 + 0.8 * n3)
    leg(speck, dreck, 0.35); leg(kante, dreck, 0.4)
    # Fusszone (Strip y0..y0+0,34): Schmutz von unten, Spritzwasser-Punkte, Schuhkicks
    fuss = np.clip(1 - (Y - y0) / 0.24, 0, 1) ** 1.6 * (0.16 + 0.2 * st) * (0.4 + 0.9 * n1)
    leg(fuss, (84, 74, 60) if hell else (64, 56, 46), 0.95)
    spr = Image.new("L", (W, Hh), 0); ds = ImageDraw.Draw(spr)
    for _ in range(int(120 * st)):
        x, y = rng.uniform(0.01, bw - 0.01), y0 + abs(rng.normal(0, 0.07)); r_ = rng.uniform(0.6, 2.2)
        q = P(x, y); ds.ellipse((q[0] - r_, q[1] - r_, q[0] + r_, q[1] + r_), fill=int(rng.uniform(60, 160)))
    leg(np.asarray(spr.filter(ImageFilter.GaussianBlur(0.8)), np.float32) / 255 * 0.8, (92, 80, 62), 0.95)
    sch = Image.new("L", (W, Hh), 0); ds = ImageDraw.Draw(sch)
    for _ in range(int(6 + 10 * st)):
        x, y = rng.uniform(0.08, bw - 0.08), rng.uniform(y0 + 0.03, y0 + 0.22); L_ = rng.uniform(0.02, 0.06)
        ds.line((P(x, y), P(x + L_, y + rng.uniform(-0.01, 0.01))), fill=int(rng.uniform(50, 120)), width=int(rng.integers(3, 6)))
    leg(np.asarray(sch.filter(ImageFilter.GaussianBlur(2.0)), np.float32) / 255 * (0.6 + 0.5 * n3), (34, 30, 28), 0.8)
    if zust != "heil":                                          # Wasserrand + Abplatzer (scharf) an Unterkante und Schlosskante
        rand = y0 + 0.12 + 0.04 * (n1 - 0.5)
        leg(np.clip((rand - Y) / 0.05, 0, 1) * 0.2 * st * (0.6 + 0.5 * n2), (96, 82, 60), 0.95)
        leg(np.exp(-((Y - rand) / 0.01) ** 2) * 0.16 * st, (70, 58, 42), 0.95)
        abpl = Image.new("L", (W, Hh), 0); da = ImageDraw.Draw(abpl)
        grund = (128, 120, 108) if metall else (150, 128, 98)
        for _ in range(int(14 * st)):
            if rng.random() < 0.6: x, y = rng.uniform(0.0, bw), y0 + abs(rng.normal(0, 0.05))
            else: x, y = bw - abs(rng.normal(0, 0.012)), rng.uniform(0.75, 1.3)
            pts = []; rr = rng.uniform(0.004, 0.014) * st
            for k in range(9):
                a = k / 9 * 2 * math.pi; r_ = rr * rng.uniform(0.5, 1.2); pts.append(P(x + math.cos(a) * r_ * 1.4, y + math.sin(a) * r_))
            da.polygon(pts, fill=255)
        am = np.asarray(abpl, np.float32) / 255
        leg(np.asarray(abpl.filter(ImageFilter.MaxFilter(3)), np.float32) / 255 * 0.5, (30, 26, 22), 0.9)   # dunkler Rand
        leg(am, grund, 0.85)
        if metall:
            leg(am * (0.5 + 0.4 * n3) * min(1, st - 0.4), (96, 56, 34), 0.9)                                   # Flugrost im Abplatzer
    im = Image.fromarray(np.dstack([np.clip(col, 0, 255), al * 255]).astype(np.uint8), "RGBA"); d = ImageDraw.Draw(im)
    for _ in range(int(20 + 40 * st)):                                                     # feine Kratzer in Griff- und Fusszone
        if rng.random() < 0.5: x, y = rng.uniform(bw - 0.22, bw - 0.02), rng.uniform(0.85, 1.25)
        else: x, y = rng.uniform(0.04, bw - 0.04), rng.uniform(y0 + 0.03, y0 + 0.28)
        a = rng.uniform(0, math.pi); L_ = rng.uniform(0.01, 0.05)
        c = (190, 184, 172) if metall else (196, 178, 146)
        d.line((P(x, y), P(x + math.cos(a) * L_, y + math.sin(a) * L_)), fill=c + (int(rng.uniform(40, 100)),), width=1)
    bio = io.BytesIO(); im.save(bio, "PNG")
    b0 = io.BytesIO(); Image.new("RGB", (8, 8), (128, 128, 255)).save(b0, "PNG")
    orm = np.dstack([np.full_like(rau, 255), rau * 255, np.zeros_like(rau)]); b1 = io.BytesIO(); Image.fromarray(orm[::2, ::2].astype(np.uint8)).save(b1, "JPEG")
    g = Mat("ls_hs_spuren_%s_%s" % (stil, zust), "x", custom=(bio.getvalue(), b0.getvalue(), b1.getvalue()), metal=0.0, rough=1.0, alpha=1.0); g.noatlas = True
    _SP[key] = g
    return g


_GD = {}
def gardine_mat(zust):
    """Scheibengardine innen (Landhaus/Altbau): Tuell mit Bluetenmuster als Alpha, senkrechte Falten hell/dunkel, verwittert vergilbt."""
    if zust in _GD: return _GD[zust]
    from PIL import Image, ImageDraw, ImageFilter
    import io
    from glbbau import Mat
    rng = np.random.default_rng(zlib.crc32(("gard" + zust).encode())); W, Hh = 256, 512
    x = np.arange(W, dtype=np.float32)[None, :] * np.ones((Hh, 1), np.float32)
    falte = 0.5 + 0.5 * np.sin(x / W * 2 * math.pi * 7 + 1.3 * np.sin(x / W * 11.0))
    al = 0.42 + 0.22 * falte
    mus = Image.new("L", (W, Hh), 0); d = ImageDraw.Draw(mus)
    for j in range(0, Hh, 32):
        for i in range(0, W, 32):
            cx, cy = i + 16 + (16 if (j // 32) % 2 else 0), j + 16
            for k in range(5):
                a = k / 5 * 2 * math.pi; d.ellipse((cx + 6 * math.cos(a) - 3, cy + 6 * math.sin(a) - 3, cx + 6 * math.cos(a) + 3, cy + 6 * math.sin(a) + 3), fill=255)
    m = np.asarray(mus.filter(ImageFilter.GaussianBlur(0.7)), np.float32) / 255
    al = np.clip(al + 0.3 * m, 0, 0.92)
    ton = {"heil": (232, 228, 214), "verwittert": (206, 192, 158), "beschaedigt": (200, 186, 150), "zerstoert": (186, 170, 136)}[zust]
    rgb = np.array(ton, np.float32)[None, None, :] * (0.82 + 0.18 * falte)[..., None]
    if zust != "heil":                                  # Stockflecken unten
        yy = np.arange(Hh, dtype=np.float32)[:, None] / Hh
        rgb *= (1 - 0.18 * np.clip((yy - 0.7) / 0.3, 0, 1) * (0.5 + 0.5 * rng.random((Hh, W)).astype(np.float32)))[..., None]
    im = Image.fromarray(np.dstack([np.clip(rgb, 0, 255), al * 255]).astype(np.uint8), "RGBA"); bio = io.BytesIO(); im.save(bio, "PNG")
    b0 = io.BytesIO(); Image.new("RGB", (8, 8), (128, 128, 255)).save(b0, "PNG")
    b1 = io.BytesIO(); Image.new("RGB", (8, 8), (255, 235, 0)).save(b1, "PNG")
    g = Mat("ls_hs_gardine_%s" % zust, "x", custom=(bio.getvalue(), b0.getvalue(), b1.getvalue()), metal=0.0, rough=1.0, alpha=1.0); g.noatlas = True
    _GD[zust] = g
    return g


def gardine(B, zust, xa, xb, ya, yb, z):
    """Gardine hinter dem Glas (Innenseite), mit Stangen oben/unten; Flaeche beidseitig."""
    g = gardine_mat(zust)
    for h in (1.0, -1.0):
        zz = z + (0.0003 if h > 0 else -0.0003)
        if h > 0:
            B.tri(g, (xa, ya, zz), (xb, ya, zz), (xb, yb, zz), hint=np.array([0, 0, h]), uvs=[(0, 1), (1, 1), (1, 0)])
            B.tri(g, (xa, ya, zz), (xb, yb, zz), (xa, yb, zz), hint=np.array([0, 0, h]), uvs=[(0, 1), (1, 0), (0, 0)])
        else:
            B.tri(g, (xa, ya, zz), (xb, yb, zz), (xb, ya, zz), hint=np.array([0, 0, h]), uvs=[(0, 1), (1, 0), (1, 1)])
            B.tri(g, (xa, ya, zz), (xa, yb, zz), (xb, yb, zz), hint=np.array([0, 0, h]), uvs=[(0, 1), (0, 0), (1, 0)])


_SCHILD = {}
def schild_mat(art, zust):
    """Kleine Schilder (selbst gezeichnet): "nummer" = Emaille-Hausnummer blau/weiss, "name" = Papierkaertchen im Halter, "werbung" = Aufkleber.
    Ab verwittert vergilbt, Emaille an Kante abgeplatzt."""
    key = (art, zust)
    if key in _SCHILD: return _SCHILD[key]
    import io
    from PIL import Image, ImageDraw, ImageFont, ImageFilter
    from glbbau import Mat
    st = {"heil": 0, "verwittert": 1, "beschaedigt": 1, "zerstoert": 2}[zust]; rng = np.random.default_rng(zlib.crc32(repr(key).encode()))
    fp = "/usr/share/fonts/truetype/dejavu/DejaVuSans-Bold.ttf"
    if art == "nummer":
        W, Hh = 240, 180; im = Image.new("RGB", (W, Hh), (28, 58, 120)); d = ImageDraw.Draw(im)
        d.rounded_rectangle((8, 8, W - 9, Hh - 9), 16, outline=(232, 232, 226), width=8)
        f = ImageFont.truetype(fp, 118); t = "12"; bb = d.textbbox((0, 0), t, font=f); d.text(((W - bb[2] + bb[0]) // 2 - bb[0], (Hh - bb[3] + bb[1]) // 2 - bb[1]), t, font=f, fill=(236, 236, 230))
        for _ in range(3 + 5 * st):                                                     # Emaille-Abplatzer: dunkles Eisen mit Rosthof
            x, y = (rng.uniform(0, W), rng.choice([rng.uniform(0, 14), rng.uniform(Hh - 14, Hh)])) if rng.random() < 0.7 else (rng.choice([rng.uniform(0, 14), rng.uniform(W - 14, W)]), rng.uniform(0, Hh))
            r_ = rng.uniform(3, 8 + 4 * st); d.ellipse((x - r_ * 1.4, y - r_, x + r_ * 1.4, y + r_), fill=(84, 58, 40)); d.ellipse((x - r_ * 0.7, y - r_ * 0.5, x + r_ * 0.7, y + r_ * 0.5), fill=(36, 34, 32))
    elif art == "name":
        W, Hh = 320, 80; im = Image.new("RGB", (W, Hh), (232, 228, 214)); d = ImageDraw.Draw(im)
        f = ImageFont.truetype("/usr/share/fonts/truetype/dejavu/DejaVuSans.ttf", 34); d.text((22, 18), "Kowalski", font=f, fill=(40, 44, 70))
    else:
        W, Hh = 260, 110; im = Image.new("RGB", (W, Hh), (238, 236, 228)); d = ImageDraw.Draw(im)
        d.rectangle((0, 0, W - 1, Hh - 1), outline=(180, 30, 30), width=8); f = ImageFont.truetype(fp, 30)
        for i, t in enumerate(("Bitte keine", "Werbung!")):
            bb = d.textbbox((0, 0), t, font=f); d.text(((W - bb[2] + bb[0]) // 2 - bb[0], 16 + i * 40), t, font=f, fill=(30, 30, 30))
    a = np.asarray(im, np.float32)
    if st and art != "nummer": a = a * np.array((0.96, 0.92, 0.80)) * (0.92 - 0.05 * st)             # vergilbt
    if st:
        n = np.asarray(Image.fromarray((rng.random((6, 8)) * 255).astype(np.uint8)).resize((a.shape[1], a.shape[0]), Image.BICUBIC), np.float32)[..., None] / 255
        a = a * (1 - 0.12 * st * n)
    bio = io.BytesIO(); Image.fromarray(np.clip(a, 0, 255).astype(np.uint8)).save(bio, "PNG")
    b0 = io.BytesIO(); Image.new("RGB", (8, 8), (128, 128, 255)).save(b0, "PNG")
    b1 = io.BytesIO(); Image.new("RGB", (8, 8), (255, 90 if art == "nummer" else 200, 0)).save(b1, "PNG")
    g = Mat("ls_hs_schild_%s_%s" % (art, zust), "x", custom=(bio.getvalue(), b0.getvalue(), b1.getvalue()), metal=0.0, rough=1.0); g.noatlas = True
    _SCHILD[key] = g
    return g


def drucker(B, m, xd, z0, z1, art, rng, zust):
    """Beschlag aussen und innen: messing = Langschild + Knauf aussen/Druecker innen, edelstahl = Stossgriff aussen + Rosette innen."""
    for sg in (1, -1):
        zz = z1 if sg > 0 else z0
        if art == "messing" or sg < 0:
            B.box(m["eisen"], xd - 0.022, xd + 0.022, 0.92, 1.18, zz if sg > 0 else zz - 0.006, zz + 0.006 if sg > 0 else zz, ch=0.004, col=False)
            if art == "messing" and sg > 0:
                B.tube(m["eisen"], (xd, 1.12, zz), (xd, 1.12, zz + 0.045), 0.012, segs=12, col=False)
                B.tube(m["eisen"], (xd, 1.12, zz + 0.045), (xd, 1.12, zz + 0.06), 0.03, r1=0.024, segs=16, col=False)     # Knauf
            else:
                B.tube(m["eisen"], (xd, 1.12, zz), (xd, 1.12, zz + sg * 0.05), 0.01, segs=10, col=False)
                B.tube(m["eisen"], (xd, 1.12, zz + sg * 0.05), (xd - 0.13, 1.12, zz + sg * 0.055), 0.0095, segs=10, col=False)
            B.tube(m["schwelle"], (xd, 0.99, zz + sg * 0.006), (xd, 0.99, zz + sg * 0.0068), 0.007, segs=8, col=False)   # Schliesszylinder
        else:                                                                                            # Edelstahl-Stossgriff 1,2 m
            for y in (0.55, 1.55):
                B.tube(m["eisen"], (xd - 0.02, y, zz), (xd - 0.02, y, zz + 0.06), 0.011, segs=12, col=False)
            B.tube(m["eisen"], (xd - 0.02, 0.5, zz + 0.068), (xd - 0.02, 1.6, zz + 0.068), 0.016, segs=16, col=False)
            B.tube(m["schwelle"], (xd, 0.99, zz), (xd, 0.99, zz + 0.006), 0.012, segs=14, col=False)


def blatt(stil, m, zust, rng):
    S = STILE[stil]; FT = B_["FT"]; bw = 1.0 - 2 * B_["ZB"] - 0.006; y0, y1 = B_["schwelle"] + 0.008, H - B_["ZB"] - 0.004
    B = Mesh(); h = m["holz"]; z0, z1 = -FT / 2, FT / 2; F = 0.1
    kaputt = set(); nfeld = 0
    def rahmen(fr):                                                                      # Friesrahmen + Querfriese (Liste y-Paare)
        B.box(h, 0.0, F, y0, y1, z0, z1, ch=0.004, col=False); B.box(h, bw - F, bw, y0, y1, z0, z1, ch=0.004, col=False)
        for (a, b) in fr: P60.quer(B, h, F, bw - F, a, b, z0, z1, ch=0.004)
    xd = bw - 0.06
    if stil == "landhaus_gruen":
        rahmen([(y0, y0 + 0.16), (0.98, 1.10), (y1 - F, y1)])
        kassette(B, h, F, bw / 2 - 0.03, y0 + 0.16, 0.98, z0, z1); kassette(B, h, bw / 2 + 0.03, bw - F, y0 + 0.16, 0.98, z0, z1)
        B.box(h, bw / 2 - 0.03, bw / 2 + 0.03, y0 + 0.16, 0.98, z0, z1, ch=0.003, col=False)                       # Mittelfries
        if zust == "beschaedigt": kaputt = {int(rng.integers(0, 4))}
        if zust == "zerstoert": kaputt = {0, 1, 2, 3}
        nfeld = glasfeld(B, m, F, bw - F, 1.10, y1 - F, z1, 0.0, (2, 2), zust, rng, kaputt, web=False)
        B.box(h, F - 0.01, bw - F + 0.01, 1.07, 1.10, z1 - 0.004, z1 + 0.022, ch=0.006, col=False)                  # Wetterschenkel-Gesims
        if zust != "zerstoert": gardine(B, zust, F + 0.01, bw - F - 0.01, 1.12, y1 - F - 0.01, z0 + 0.012)
    elif stil == "altbau_weiss":
        rahmen([(y0, y0 + 0.2), (0.88, 1.0), (y1 - 0.12, y1)])
        kassette(B, h, F, bw / 2 - 0.035, y0 + 0.2, 0.88, z0, z1); kassette(B, h, bw / 2 + 0.035, bw - F, y0 + 0.2, 0.88, z0, z1)
        B.box(h, bw / 2 - 0.035, bw / 2 + 0.035, y0 + 0.2, y1 - 0.12, z0, z1, ch=0.003, col=False)                  # Mittelfries
        if zust == "beschaedigt": kaputt = {int(rng.integers(0, 2))}
        if zust == "zerstoert": kaputt = {0, 1}
        nfeld = glasfeld(B, m, F, bw / 2 - 0.035, 1.0, y1 - 0.12, z1, 0.0, (1, 1), zust, rng, {0} & kaputt, web=False)
        glasfeld(B, m, bw / 2 + 0.035, bw - F, 1.0, y1 - 0.12, z1, 0.0, (1, 1), zust, rng, {0} if 1 in kaputt else set())
        if zust != "zerstoert": gardine(B, zust, F + 0.01, bw - F - 0.01, 1.02, y1 - 0.13, z0 + 0.012)
        for yb_ in (1.0, 0.88):                                                                                 # Zierprofile (Stab)
            B.tube(h, (F, yb_ + (0.004 if yb_ == 1.0 else -0.004), z1), (bw - F, yb_ + (0.004 if yb_ == 1.0 else -0.004), z1), 0.006, segs=8, col=False)
        xs, ys = bw / 2, 0.62                                                                                    # Briefschlitz Messing
        B.box(m["eisen"], xs - 0.12, xs + 0.12, ys - 0.03, ys + 0.03, z1 - 0.004, z1 + 0.003, ch=0.002, col=False)
        B.box(m["schwelle"], xs - 0.1, xs + 0.1, ys - 0.01, ys + 0.01, z1 + 0.0015, z1 + 0.0035, ch=0.0, col=False)
    elif stil == "alu_anthrazit":
        B.box(h, 0.0, bw, y0, y1, z0, z1, ch=0.004, col=False)
        gx0, gx1 = 0.09, 0.21                                                                                    # Milchglasstreifen
        B.box(m["dichtung"], gx0 - 0.006, gx1 + 0.006, 0.3, y1 - 0.2, z1 - 0.001, z1 + 0.0015, ch=0.0, col=False)
        if zust == "beschaedigt": kaputt = {0}
        if zust == "zerstoert": kaputt = {0}
        g = zust if kaputt else ("verwittert" if zust != "heil" else "heil")
        P60.scheibe(B, P60.glas_mat(g, web=False, ton=((150, 156, 156), 0.9), milch=True), gx0, gx1, 0.3, y1 - 0.2, z1 + 0.002, g, rng)
        for y in (0.18, y1 - 0.08): B.box(h, 0.02, bw - 0.02, y - 0.002, y + 0.002, z1 - 0.0015, z1 + 0.0005, ch=0.0, col=False)   # Zierfugen (dunkler Schatten)
        nfeld = 1
    elif stil == "stahl_grau":
        B.box(h, 0.0, bw, y0, y1, z0, z1, ch=0.005, col=False)
        for (a, b) in ((0.55, 0.62), (1.42, 1.49)):                                                               # zwei gepraegte Sicken
            B.box(h, 0.08, bw - 0.08, a, b, z1 - 0.001, z1 + 0.006, ch=0.0035, col=False)
        B.tube(m["eisen"], (bw / 2, 1.55, z1), (bw / 2, 1.55, z1 + 0.012), 0.014, segs=14, col=False)            # Spion
        B.tube(m["schwelle"], (bw / 2, 1.55, z1 + 0.012), (bw / 2, 1.55, z1 + 0.013), 0.007, segs=10, col=False)
        B.box(m["eisen"], bw / 2 - 0.08, bw / 2 + 0.08, 1.70, 1.74, z1, z1 + 0.003, ch=0.001, col=False)          # Namensschild-Halter
        P60.aufleger(B, schild_mat("name", zust), bw / 2 - 0.07, bw / 2 + 0.07, 1.7045, 1.7355, z1 + 0.0032)
        B.box(m["eisen"], 0.08, 0.24, 1.66, 1.78, z1, z1 + 0.004, ch=0.0015, col=False)                          # Emaille-Hausnummer
        P60.aufleger(B, schild_mat("nummer", zust), 0.083, 0.237, 1.663, 1.777, z1 + 0.0042)
        P60.aufleger(B, schild_mat("werbung", zust), bw / 2 - 0.09, bw / 2 + 0.03, 1.30, 1.35, z1 + 0.0062)       # Aufkleber
        B.box(m["eisen"], 0.03, bw - 0.03, y0 + 0.02, y0 + 0.2, z1, z1 + 0.0015, ch=0.0008, col=False)            # Trittblech Edelstahl
    elif stil == "siebziger_holz":
        rahmen([(y0, y0 + 0.14), (y1 - F, y1)])
        cx, sr, CY = bw / 2, 0.1, (1.20, 1.45, 1.70)
        fa, fb, za, zb = y0 + 0.14, y1 - F, z0 + 0.008, z1 - 0.008
        P60.quer(B, h, F, cx - sr, fa, fb, za, zb, ch=0.002); P60.quer(B, h, cx + sr, bw - F, fa, fb, za, zb, ch=0.002)   # Fuellung zurueckgesetzt,
        yk = [fa] + [v for cy in CY for v in (cy - sr, cy + sr)] + [fb]                                         # Mittelspalte mit Rautenloechern
        for a_, b_ in zip(yk[0::2], yk[1::2]):
            if b_ - a_ > 0.001: B.box(h, cx - sr, cx + sr, a_, b_, za, zb, ch=0.0, col=False)
        for cy in CY:                                                                                            # Eckdreiecke um die Raute
            ecken = [((cx - sr, cy - sr), (cx, cy - sr), (cx - sr, cy)), ((cx + sr, cy - sr), (cx + sr, cy), (cx, cy - sr)),
                     ((cx + sr, cy + sr), (cx, cy + sr), (cx + sr, cy)), ((cx - sr, cy + sr), (cx - sr, cy), (cx, cy + sr))]
            for (p_, q_, r_) in ecken:
                B.tri(h, (p_[0], p_[1], zb), (q_[0], q_[1], zb), (r_[0], r_[1], zb), hint=np.array([0, 0, 1.0]))
                B.tri(h, (p_[0], p_[1], za), (r_[0], r_[1], za), (q_[0], q_[1], za), hint=np.array([0, 0, -1.0]))
        for k in range(7):                                                                                       # senkrechte Zierleisten (Profilholz)
            x = F + (bw - 2 * F) * (k + 0.5) / 7
            if abs(x - cx) < sr + 0.012:
                for a_, b_ in zip(yk[0::2], yk[1::2]):
                    if b_ - a_ > 0.08: B.box(h, x - 0.012, x + 0.012, a_, b_, z1 - 0.008, z1 - 0.001, ch=0.004, col=False)
            else:
                B.box(h, x - 0.012, x + 0.012, fa, fb, z1 - 0.008, z1 - 0.001, ch=0.004, col=False)
        if zust == "beschaedigt": kaputt = {1}
        if zust == "zerstoert": kaputt = {0, 1, 2}
        for i, cy in enumerate(CY):
            raute(B, m, bw / 2, cy, 0.1, z1, zust, rng, i in kaputt, ((168, 150, 96), 0.88))
        nfeld = 3
        xs, ys = bw / 2, 0.78                                                                                    # Briefschlitz
        B.box(m["eisen"], xs - 0.12, xs + 0.12, ys - 0.03, ys + 0.03, z1 - 0.001, z1 + 0.005, ch=0.002, col=False)
        B.box(m["schwelle"], xs - 0.1, xs + 0.1, ys - 0.01, ys + 0.01, z1 + 0.0035, z1 + 0.0055, ch=0.0, col=False)
    drucker(B, m, xd, z0, z1, S["beschlag"], rng, zust)
    # Gebrauchsspuren (alle Zustaende, auch heil): eigenes Bild je Stil/Zustand, nur lokal (Griffzone, Fusszone), Raender laufen auf 0 aus
    sp = spuren_mat(stil, zust, bw, y0, y1, xd)
    gy1 = S.get("griff_y1", 1.36)
    P60.spur_flaeche(B, sp, bw, y0, y1, bw - 0.26, bw, 0.62, gy1, z1 + 0.0012)
    P60.spur_flaeche(B, sp, bw, y0, y1, 0.0, bw, y0, y0 + 0.34, z1 + 0.0012)
    if zust != "heil":
        lauf = P60.decal_mats("haustuer_" + stil, zust, fugen=0, hell=STILE[stil]["farbe"][0] < 120)[1]
        P60.aufleger(B, lauf, xd - 0.035, xd + 0.035, 0.6, 0.92, z1 + 0.0072)
    B.cols.append(("box", (0.0, bw, y0, y1, z0, z1)))
    return B, bw


def baue(stil, lage, zust, out):
    zc = B_["lagen"][lage]; nm = "ls_block_haustuer_%s_1x2_%s%s" % (stil, lage, "" if zust == "heil" else "_" + zust)
    rng = np.random.default_rng(zlib.crc32(repr(("p84", stil, lage, zust)).encode()))
    m = mats(stil, zust); M = Mesh()
    P60.zarge_haus(M, m, B_, zc)
    B, bw = blatt(stil, m, zust, rng)
    if zust == "zerstoert" and stil != "stahl_grau":
        d_ = 1.0 if zc < -0.01 else -1.0
        P60.scherben_boden(M, P60.glas_mat(zust), -0.35, 0.35, *sorted((zc + d_ * 0.05, zc + d_ * 0.3)), rng)
    zfl = zc; xb = -0.5 + B_["ZB"] + 0.003; auf = 1 if lage != "vorn" else -1
    extras = dict(block_masse=[1, 2, 1], lage=lage, zustand=zust, variante=stil, familie="haustuer_stile", bauart="haustuer_%s_1x2" % stil,
                  oeffnung_licht=[round(bw - 0.01, 3), round(H - B_["ZB"] - B_["schwelle"], 3)], aufschlag="aussen" if auf > 0 else "innen",
                  braucht_strom=False, strom_fallback="keiner", verbrauch_w=0,
                  textur_quelle="cc0:oak_veneer_01 (Lack/Teak) bzw. metal_plate_02 (Alu/Stahl, Ausschnitt ohne Fugen), Glas/Spuren eigen (p60)",
                  quellen=["Poly Haven CC0: oak_veneer_01, metal_plate_02, rusty_metal_02"])
    if zust == "zerstoert":
        a = math.radians(rng.uniform(3.5, 5.0)); R = np.array([[math.cos(-a), -math.sin(-a), 0], [math.sin(-a), math.cos(-a), 0], [0, 0, 1.0]])
        d = 1.0 if zc < -0.01 else -1.0
        yaw = -d * math.radians(rng.uniform(16, 22)); Ry = np.array([[math.cos(yaw), 0, math.sin(yaw)], [0, 1, 0], [-math.sin(yaw), 0, math.cos(yaw)]])
        B.xform(({}, 0), Ry @ R, (xb, -0.006, zfl))
        P60.merge(M, B); M.einpassen((-0.5, 0.0, -0.5), (0.5, 2.0, 0.5), rand=0.01)
        os.environ["LS_COLNAME"] = "-colonly"
        return write_glb(os.path.join(out, nm + ".glb"), nm, M, extras=dict(extras, funktion="statisch", clips=[],
                         zustand_info="oberes Band ausgerissen, Blatt abgesackt und verkantet, Glas zerbrochen (bleibt in der Zelle)"))
    os.environ["LS_COLNAME"] = "-col"
    T = 1.2; ks = [0.0, 0.25, 0.5, 0.75, 1.0]
    ang = [auf * math.radians(100) * (1 - math.cos(math.pi * k)) / 2 for k in ks]
    q = [(0.0, math.sin(a / 2), 0.0, math.cos(a / 2)) for a in ang]
    anims = [dict(name="open", kanaele=[dict(node="blatt", path="rotation", values=q)], times=[k * T for k in ks]),
             dict(name="close", kanaele=[dict(node="blatt", path="rotation", values=q[::-1])], times=[k * T for k in ks])]
    return write_glb(os.path.join(out, nm + ".glb"), nm, M, parts={"blatt": B}, part_t={"blatt": [xb, 0.0, zfl]}, anims=anims,
                     extras=dict(extras, funktion="animiert", clips=["open", "close"], ruhelage="zu", dauer_s=T, oeffnet="drehen"))


if __name__ == "__main__":
    os.makedirs(OUT, exist_ok=True)
    for s in _arg(2, list(STILE)):
        for l in _arg(3, list(B_["lagen"])):
            for z in _arg(4, ZUSTAENDE):
                r = baue(s, l, z, OUT); print(r["name"], r["dreiecke"], round(r["bytes"] / 1e6, 2), "MB", flush=True)
