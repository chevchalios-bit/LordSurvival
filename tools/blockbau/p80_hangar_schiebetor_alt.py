"""P80 Remaster Flugplatz-Hangar-Schiebetor 4x3 (alte IDs ls_block_flugplatz_hangar_schiebetor_4x3[_mitte|_vorn|_hinten]),
Block-Bauer 2, 18.12.; Lord 16.12. 17:36 "alte Bloecke behalten, nur AAA auf 10"; Skill ls-block-remaster; Master v19 Kap. 04c/04d.
Vorlage alt_referenz/ls_block_flugplatz_hangar_schiebetor_4x3_mitte.jpg (Merkmale: block_katalog/tore_bb2/MERKMALE_hangar_schiebetor.md):
  ein grosses Schiebeblatt aus senkrechtem Wellblech (~9,5 cm Teilung), blaugrau-beige mit orangen Rostflecken (Messwert 107/97/78),
  oben ein verzinkter Laufwerkskasten mit hellem Deckstreifen, seitlich verzinkte Kantenprofile; unten Trittblech mit Warnstreifen
  gelb/schwarz (0,3 m), Warnstreifen auch an beiden Kantenprofilen bis ~1,25 m (vorn und an der Stirnseite); gelbes Schild
  "ACHTUNG!" oben rechts; zwei dunkle senkrechte Griffstangen in der Mitte; orange Fuehrungsklotze unten an beiden Ecken.
Texturen: Original mat_rahmen_* (Herkunft unbelegt, nur Messwerte) -> CC0 Poly Haven rusty_metal_sheet (blaugrau + Ockerrost, gleicher
  Charakter, Ton per Messwert angeglichen), Kasten/Profile CC0 stahl_verzinkt_rostadern, Warnstreifen/Schild eigene Bilder.
Raster: Oeffnung 4x3 (alt 4,24 breit -> Blatt 3,96 in der Zelle, alt_masse_m in extras). Oeffnen = Blatt faehrt 4,0 m nach +x
  (Schiene im Hallensturz der Nachbarzellen), braucht_strom 400 W, Handkurbel-Fallback (ls_crank_mount).
Zustaende: heil (benutzt: Rost, Laeufer, Schmutz unten), verwittert (mehr Rost, Warnfarbe abgewittert, Schild verblichen),
  beschaedigt (Anprall-Beulen im Wellblech, Trittblech-Ecke verbogen, Schild schief), zerstoert (aus der Bodenfuehrung gesprungen,
  schief im Laufwerk, unten herausgedrueckt, Ecke aufgerissen und aufgebogen, Schild haengt an einer Schraube) - bleibt in der Zelle.
Aufruf: python p80_hangar_schiebetor_alt.py <ausgabe> [lagen] [zustaende]"""
import zlib, io, os, sys, math, copy
import numpy as np
os.environ.setdefault("LS_COLNAME", "-col")
from PIL import Image, ImageDraw, ImageFilter, ImageFont
from glbbau import Mesh, Mat, write_glb
import phmat as PH
import p44_bunker_alt as A
from p77_jva_sicherheitstuer_alt import jp, FONT

OUT = sys.argv[1] if len(sys.argv) > 1 else "/tmp/p80"
def _arg(i, alle): return sys.argv[i].split(",") if len(sys.argv) > i and sys.argv[i] else alle

BASE = "ls_block_flugplatz_hangar_schiebetor_4x3"
LAGEN = {"mitte": 0.0, "vorn": 0.33, "hinten": -0.3}
ZUSTAENDE = ["heil", "verwittert", "beschaedigt", "zerstoert"]
ST = {"heil": 0, "verwittert": 1, "beschaedigt": 1, "zerstoert": 2}
B0, B1 = -1.98, 1.98                     # Blatt in der 4-m-Zelle
Y0, Y1 = 0.025, 2.82                     # Blatt unten/oben (darueber Laufwerkskasten bis 2,99)
TW, AMP = 0.095, 0.016                   # Wellenteilung, Amplitude (Wellblech senkrecht)
KP = 0.05                                # Kantenprofil
YK = 0.3                                 # Trittblech-Hoehe
YW = 1.26                                # Warnstreifen an den Kanten bis
K = 1.5                                  # Scan-Kachel rusty_metal_sheet
TQ = ("fab-angeglichen:rusty_metal_sheet (Original mat_rahmen_* Herkunft unbelegt, Ton auf Messwert 107/97/78), "
      "cc0:stahl_verzinkt_rostadern (Kasten/Profile), eigen:warnstreifen+schild gezeichnet")
_C = {}


def _rauschen(rng, W, H, cy, cx, mode=Image.BICUBIC):
    return np.asarray(Image.fromarray((rng.random((cy, cx)) * 255).astype(np.uint8)).resize((W, H), mode), np.float32) / 255


def warn_mat(st):
    """Warnstreifen gelb/schwarz 45 Grad, Bild = 2 x 2 m Weltkachel (nahtlos, Periode 0,2 m), Abrieb/Schmutz je Zustand."""
    key = ("warn", st)
    if key in _C: return _C[key]
    W = 1024; rng = np.random.default_rng(80 + st)
    yy, xx = np.mgrid[0:W, 0:W] / W * 2.0
    band = ((xx + yy) % 0.2) < 0.1
    gelb, schw = np.array((212, 168, 38), np.float32), np.array((26, 25, 23), np.float32)
    a = np.where(band[..., None], gelb, schw)
    wolke = _rauschen(rng, W, W, 8, 8) * 0.6 + _rauschen(rng, W, W, 40, 40) * 0.4
    a *= (0.86 + 0.18 * wolke)[..., None]
    if st:                                                                             # gelb verblasst/verschmutzt
        a = np.where(band[..., None], a * (0.82 - 0.06 * st) + np.array((60, 52, 30)) * (0.18 + 0.06 * st), a)
    lay = Image.new("RGBA", (W, W), (0, 0, 0, 0)); d = ImageDraw.Draw(lay)
    for _ in range((60, 160, 260)[st]):                                               # Abplatzer: Grundierung grau, innen Rost
        x, y = rng.uniform(0, W), rng.uniform(0, W); s = rng.uniform(3, 10 + 6 * st)
        pts = [(x + s * math.cos(b) * rng.uniform(0.4, 1.4), y + s * 0.6 * math.sin(b) * rng.uniform(0.4, 1.4)) for b in np.linspace(0, 6.28, 9)[:-1]]
        d.polygon(pts, fill=(112, 108, 100, 230))
        if rng.random() < 0.5 + 0.2 * st: d.polygon([(x + (p[0] - x) * 0.45, y + (p[1] - y) * 0.45) for p in pts], fill=(92, 54, 32, 235))
    for _ in range((20, 60, 110)[st]):                                                # Kratzer (Anfahrspuren)
        x, y = rng.uniform(0, W), rng.uniform(0, W); L = rng.uniform(20, 90); w_ = rng.normal(0, 0.15)
        d.line([(x, y), (x + L * math.cos(w_), y + L * math.sin(w_))], fill=(150, 146, 136, int(rng.uniform(90, 180))), width=1)
    img = Image.alpha_composite(Image.fromarray(np.clip(a, 0, 255).astype(np.uint8)).convert("RGBA"), lay.filter(ImageFilter.GaussianBlur(0.6))).convert("RGB")
    orm = Image.new("RGB", (8, 8), (255, int(255 * (0.55 + 0.1 * st)), 40))
    m = Mat("ls_hgt_warn_%d" % st, "x", custom=(jp(img, 90), jp(Image.new("RGB", (8, 8), (128, 128, 255))), jp(orm)), metal=1.0, rough=1.0, uv=0.5)
    m.noatlas = True; _C[key] = m
    return m


def schild_mat(st):
    key = ("schild", st)
    if key in _C: return _C[key]
    W, H = 1360, 340; rng = np.random.default_rng(91 + st)
    im = Image.new("RGB", (W, H), ((226, 186, 50), (206, 178, 92), (196, 170, 96))[st]); d = ImageDraw.Draw(im)
    d.rectangle((10, 10, W - 11, H - 11), outline=(30, 26, 18), width=7)
    d.text((W / 2, H * 0.4), "ACHTUNG!", font=ImageFont.truetype(FONT, 150), fill=(30, 26, 18), anchor="mm")
    d.text((W / 2, H * 0.78), "Tor schliesst selbsttaetig - Fahrbereich freihalten", font=ImageFont.truetype(FONT.replace("-Bold", ""), 50), fill=(30, 26, 18), anchor="mm")
    a = np.asarray(im, np.float32); n = _rauschen(rng, W, H, 12, 40); yy = np.linspace(0, 1, H)[:, None]
    a *= (1 - (0.08 + 0.1 * st) * n - 0.12 * st * np.clip(yy - 0.6, 0, 1))[..., None]          # unten Schmutz
    lay = Image.new("RGBA", (W, H), (0, 0, 0, 0)); dl = ImageDraw.Draw(lay)
    for x in (34, W - 34):                                                                    # Nietkoepfe mit Rostlaeufer
        for y in (34, H - 34):
            dl.ellipse((x - 9, y - 9, x + 9, y + 9), fill=(120, 118, 112, 255))
            if st or y > H / 2: dl.line([(x, y + 9), (x + rng.uniform(-3, 3), y + 9 + rng.uniform(20, 60 + 40 * st))], fill=(110, 62, 30, 170), width=5)
    for _ in range(8 + 14 * st):
        x, y = rng.uniform(0, W), rng.uniform(0, H); s = rng.uniform(2, 4 + 3 * st)
        dl.ellipse((x - s, y - s * 0.7, x + s, y + s * 0.7), fill=(180, 176, 166, int(rng.uniform(120, 220))))
    img = Image.alpha_composite(Image.fromarray(np.clip(a, 0, 255).astype(np.uint8)).convert("RGBA"), lay).convert("RGB")
    m = Mat("ls_hgt_schild_%d" % st, "x", custom=(jp(img, 90), jp(Image.new("RGB", (8, 8), (128, 128, 255))), jp(Image.new("RGB", (8, 8), (255, 140, 60)))), metal=1.0, rough=1.0, uv=1.0)
    m.fit = True; m.noatlas = True; _C[key] = m
    return m


def auflage_mat(st, beulen):
    """Alpha-Aufleger ueber das ganze Blatt (UV 0..1): Schmutz/Rost unten wolkig, Laeufer von Kasten und Querriegeln in den
    Wellentaelern, an Beulen Abrieb blank + Rostsaum. Auch heil (benutzt, Lord 16.12. 20:08)."""
    key = (st, tuple((round(b[0], 2), round(b[1], 2)) for b in beulen))
    if key in _C: return _C[key]
    bw, bh = B1 - B0, Y1 - Y0; W, H = 2048, 1448; rng = np.random.default_rng(zlib.crc32(repr(key).encode()))
    ys = np.arange(H)[:, None] / H * bh; xs = np.arange(W)[None, :] / W * bw           # ys = Abstand von oben
    wolke = _rauschen(rng, W, H, 8, 12) * 0.55 + _rauschen(rng, W, H, 24, 36) * 0.3 + _rauschen(rng, W, H, 110, 160) * 0.15
    unten = np.clip((ys - (bh - 0.5 - 0.12 * st) + 0.3 * (wolke - 0.5)) / 0.4, 0, 1) ** 1.3
    rgb = np.zeros((H, W, 3), np.float32); a = np.zeros((H, W), np.float32)
    def mix(c, al):
        nonlocal rgb, a
        ueber(np.broadcast_to(np.array(c, np.float32), rgb.shape), np.clip(al, 0, 1))
    def ueber(c, al):                                                                     # Alpha-'over' richtig (sonst dunkeln Teildeckungen ab)
        nonlocal rgb, a
        na = al + a * (1 - al); rgb = (c * al[..., None] + rgb * (a * (1 - al))[..., None]) / np.maximum(na, 1e-4)[..., None]; a = na
    mix((74, 64, 50), unten * (0.3 + 0.2 * st) * (0.6 + 0.4 * wolke))                    # Spritzschmutz
    mix((112, 66, 36), unten * np.clip(wolke * 1.4 - 0.3, 0, 1) ** 1.4 * (0.35 + 0.25 * st))  # Rost unten
    lay = Image.new("RGBA", (W, H), (0, 0, 0, 0)); d = ImageDraw.Draw(lay)
    tal = lambda x: (round((x - TW / 4) / TW) * TW + TW / 4)                                 # Lauefer folgen den Wellentaelern
    for _ in range((14, 34, 60)[st]):
        if rng.random() < 0.3:                                                            # unter dem Schild (Nietkoepfe)
            x = tal(rng.uniform(0.37 - B0, 1.73 - B0)); y0 = Y1 - 2.08
        else: x = tal(rng.uniform(0.05, bw - 0.05)); y0 = 0.0
        L = rng.uniform(0.12, 0.45 + 0.3 * st); w0 = rng.uniform(9, 18)
        u = x / bw * W; v0 = y0 / bh * H
        for k in range(12):
            t, t1 = k / 12, (k + 1) / 12
            d.line([(u + 1.5 * math.sin(t * 4), v0 + L / bh * H * t), (u + 1.5 * math.sin(t1 * 4), v0 + L / bh * H * t1)],
                   fill=(150, 86, 38, int(170 * (1 - t * 0.9))), width=max(2, int(w0 * (1 - 0.6 * t))))
    rr = Image.new("RGBA", (W, H), (0, 0, 0, 0)); dr = ImageDraw.Draw(rr)
    for yr in (0.78, 1.45, 2.05, 2.6):                                                       # Rostreihen wie alt (Nietreihen/Riegel dahinter)
        for x in np.arange(B0 + TW * 0.25, B1, TW):                                         # je Wellenberg ein weicher Fleck, mal mit kurzem Laeufer
            if rng.random() < 0.3: continue
            u = (x - B0) / bw * W + rng.normal(0, 4); v = (Y1 - yr) / bh * H + rng.normal(0, 10)
            for k in range(int(rng.integers(2, 5))):                                         # mehrere ueberlappende Tupfer = unregelmaessiger Rand
                ox, oy = rng.normal(0, 6), rng.normal(0, 10); s_ = rng.uniform(5, 12) * (1 + 0.25 * st)
                dr.ellipse((u + ox - s_ * 0.8, v + oy - s_, u + ox + s_ * 0.8, v + oy + s_), fill=(170, 98, 42, int(rng.uniform(150, 215))))
            if rng.random() < 0.45:
                L = rng.uniform(20, 70) * (1 + 0.4 * st)
                for k in range(8):
                    t, t1 = k / 8, (k + 1) / 8
                    dr.line([(u, v + L * t), (u + rng.normal(0, 0.6), v + L * t1)], fill=(164, 96, 44, int(100 * (1 - t))), width=max(2, int(6 * (1 - 0.6 * t))))
    ra = np.asarray(rr, np.float32); a0 = ra[..., 3:] / 255
    pm = np.asarray(Image.fromarray(np.clip(ra[..., :3] * a0, 0, 255).astype(np.uint8)).filter(ImageFilter.GaussianBlur(4)), np.float32)
    am = np.asarray(Image.fromarray(ra[..., 3].astype(np.uint8)).filter(ImageFilter.GaussianBlur(4)), np.float32) / 255
    ueber(np.clip(pm / np.maximum(am[..., None], 1e-3), 0, 255), am)
    for (cx, cy, rx, ry, t_, ang) in beulen:                                                 # Abrieb blank + Rostsaum an der Beule
        u, v = (cx - B0) / bw * W, (Y1 - cy) / bh * H; ex, ey = rx / bw * W, ry / bh * H
        for k in range(5):
            q = rng.uniform(0.1, 0.9) * math.pi; rr = rng.uniform(0.6, 0.95); x, y = u + math.cos(q) * ex * rr, v + math.sin(q) * ey * rr
            L = rng.uniform(25, 70); w_ = rng.normal(0.0, 0.12); p0, p1 = (x - L * math.cos(w_), y - L * math.sin(w_)), (x + L * math.cos(w_), y + L * math.sin(w_))
            d.line([p0, p1], fill=(120, 72, 38, 170), width=7); d.line([p0, p1], fill=(214, 212, 204, 235), width=3)
        for k in range(0):
            q = rng.uniform(0, 2 * math.pi); x, y = u + math.cos(q) * ex * rng.uniform(0.7, 1.0), v + math.sin(q) * ey * rng.uniform(0.7, 1.0)
            s = rng.uniform(6, 16); d.ellipse((x - s, y - s * 0.6, x + s, y + s * 0.6), fill=(104, 58, 30, int(rng.uniform(110, 190))))
    la = np.asarray(lay, np.float32); al0 = la[..., 3:] / 255                                # vormultipliziert weichzeichnen (sonst dunkle Raender)
    pm = Image.fromarray(np.clip(la[..., :3] * al0, 0, 255).astype(np.uint8)).filter(ImageFilter.GaussianBlur(1.4))
    am = Image.fromarray(la[..., 3].astype(np.uint8)).filter(ImageFilter.GaussianBlur(1.4))
    al2 = np.asarray(am, np.float32) / 255; c2 = np.asarray(pm, np.float32) / np.maximum(al2[..., None], 1e-3)
    ueber(np.clip(c2, 0, 255), al2)
    img = Image.fromarray(np.dstack([np.clip(rgb, 0, 255), np.clip(a * 255, 0, 255)]).astype(np.uint8), "RGBA")
    b0 = io.BytesIO(); img.save(b0, "PNG")
    m = Mat("ls_hgt_auflage_%d_%d" % (st, zlib.crc32(repr(key).encode()) % 10000), "x",
            custom=(b0.getvalue(), jp(Image.new("RGB", (8, 8), (128, 128, 255))), jp(Image.new("RGB", (8, 8), (255, 235, 20)))), metal=1.0, rough=1.0, alpha=1.0)
    m.noatlas = True; _C[key] = m
    return m


def mats(zust):
    st = ST[zust]
    return dict(st=st,
        blech=PH.mat("rusty_metal_sheet", K, name="ls_hgt_blech_%d" % st, n=1024, metal=0.3, rough_add=0.1, dunkel=(1.1, 1.0, 0.92)[st],
                     **(dict(rost_von="rusty_metal_02", rost=(0.0, 0.25, 0.4)[st], rost_fein=2, rost_ton=0.8, saat=80) if st else {})),
        zink=PH.mat("stahl_verzinkt_rostadern", 1.0, name="ls_hgt_zink_%d" % min(st, 1), tint=(146, 149, 150), n=512, metal=1.0,
                    **(dict(rost_von="rusty_metal_02", rost=0.22, rost_fein=2, rost_ton=0.5, rost_farbe=(0.32, 0.22, 0.17)) if st else {})),
        deck=PH.farbe("ls_hgt_deckstreifen", (204, 206, 202), rough=0.45, metal=0.3),
        griff=PH.farbe("ls_hgt_griff", (52, 54, 56), rough=0.5, metal=0.7),
        orange=PH.farbe("ls_hgt_fuehrung", (206, 112, 24), rough=0.6, metal=0.0),
        gummi=PH.farbe("ls_hgt_gummi", (24, 24, 24), rough=0.85, metal=0.0),
        niet=PH.farbe("ls_hgt_niet", (118, 120, 118), rough=0.5, metal=0.8),
        warn=warn_mat(st), schild=schild_mat(st))


def welle(x):
    return AMP * math.sin((x - B0) / TW * 2 * math.pi)


def blatt(m, zust, rng):
    """Blatt lokal: x B0..B1, y Y0..Laufwerkskasten 2,99, Wellblech-Mitte z 0."""
    M = Mesh(); st = m["st"]
    beulen = []
    if zust in ("beschaedigt", "zerstoert"):
        for k in range(2 if zust == "beschaedigt" else 3):
            beulen.append(((rng.uniform(-0.9, 0.9) if k == 0 else rng.uniform(B0 + 0.6, B1 - 0.6)), rng.uniform(0.9, 1.5) if k == 0 else rng.uniform(0.5, 2.2),
                           rng.uniform(0.35, 0.6) if k == 0 else rng.uniform(0.18, 0.3), rng.uniform(0.3, 0.5) if k == 0 else rng.uniform(0.15, 0.25),
                           (0.075 if k == 0 else 0.04) * (1.1 if zust == "zerstoert" else 1.0), rng.uniform(0, math.pi)))
    riss = (B1 - 0.05, Y0 + 0.05, 0.75) if zust == "zerstoert" else None
    def dz(x, y, quetsch=False):
        z = 0.0; qf = 0.0
        for (cx, cy, rx, ry, t, a) in beulen:
            q0 = math.atan2((y - cy) / ry, (x - cx) / rx); d = math.hypot((x - cx) / rx, (y - cy) / ry) * (1 + 0.15 * math.sin(3 * q0 + a * 5) + 0.08 * math.sin(7 * q0 + a))
            f = min(1.0, max(0.0, (1 - d) / 0.6)); f = f * f * (3 - 2 * f); z -= t * f * (1 - 0.2 * d); qf = max(qf, min(1.0, max(0.0, (1.15 - d) / 0.5)) * (1 if t > 0.04 else 0.6))
        rand = min(x - B0, B1 - x, y - Y0, Y1 - y)
        return (z * min(1.0, rand / 0.08), qf) if quetsch else z * min(1.0, rand / 0.08)
    def biege(p):
        if riss is None: return p
        x, y, z = p; d = math.hypot(x - riss[0], y - riss[1]); f = max(0.0, 1 - d / riss[2]) ** 1.6
        return (x - f * 0.05, y + f * 0.02, z + f * 0.28)
    def wz(x, y):                                                                          # Wellen in der Beule plattgedrueckt
        z, q = dz(x, y, True); return welle(x) * (1 - 0.8 * q) + z
    # Wellblech vorn + hinten (1,2 mm), Sinus senkrecht, Raster 1/8 Welle; Hoehe 2 Reihen (Beulen: 4 cm)
    nx = int((B1 - B0) / TW * 8) + 1; xs = np.linspace(B0 + 0.004, B1 - 0.004, nx)
    ys = np.linspace(Y0, Y1, int((Y1 - Y0) / 0.04) + 1 if (beulen or riss) else 2)
    for s_, off in ((1, 0.0), (-1, -0.0012)):
        P = [[biege((x, y, wz(x, y) + off)) for x in xs] for y in ys]
        UV = [[(x / K, -y / (2 * K)) for x in xs] for y in ys]
        M.gitter(m["blech"], P, UV, hint=np.array([0, 0, s_], float))
    ov = auflage_mat(st, beulen)                                                            # Aufleger folgt der Flaeche (vorn)
    P = [[biege((x, y, wz(x, y) + 0.0009)) for x in xs] for y in ys]
    UV = [[((x - B0) / (B1 - B0), (Y1 - y) / (Y1 - Y0)) for x in xs] for y in ys]
    M.gitter(ov, P, UV, hint=np.array([0, 0, 1.0]))
    # Kantenprofile links/rechts (verzinkt, vorn ueber den Wellenbergen), Warnstreifen bis YW vorn + Stirnseite
    zf = AMP + 0.004
    for (xa, xb) in ((B0 - 0.02, B0 + KP - 0.02), (B1 - KP + 0.02, B1 + 0.02)):
        M.box(m["zink"], xa, xb, Y0, Y1, -0.15, zf, ch=0.003, col=False)
        M.box(m["warn"], xa + 0.004, xb - 0.004, YK, YW, zf, zf + 0.0012, ch=0.0, col=False)
        xs_ = xa if xa < 0 else xb; sg = -1 if xa < 0 else 1
        M.box(m["warn"], *(sorted((xs_, xs_ + sg * 0.0012))), YK, YW, -0.14, zf - 0.004, ch=0.0, col=False)
        for y in np.arange(Y0 + 0.4, Y1 - 0.1, 0.45):
            A.kalotte(M, m["niet"], (xa + xb) / 2, y, zf + (0.0012 if y < YW else 0.0), 0.007, 1)
    # Trittblech mit Warnstreifen unten (folgt der Beule/Riss nicht: eigenes Blech, beschaedigt Ecke verbogen)
    mk = M.mark()
    M.box(m["zink"], B0 + KP - 0.02, B1 - KP + 0.02, Y0, YK, AMP + 0.001, AMP + 0.004, ch=0.0, col=False)
    M.box(m["warn"], B0 + KP - 0.02, B1 - KP + 0.02, Y0 + 0.008, YK - 0.008, AMP + 0.004, AMP + 0.0052, ch=0.0, col=False)
    for x in np.linspace(B0 + 0.12, B1 - 0.12, 9): A.kalotte(M, m["niet"], x, YK - 0.03, AMP + 0.0052, 0.006, 1)
    # Querriegel hinten (Rahmen innen), Laufwerkskasten oben, Deckstreifen, Fuehrungsklotze, Griffe, Schild
    for y in (0.35, 1.45, 2.55):
        M.box(m["zink"], B0, B1, y - 0.03, y + 0.03, -0.145, -0.095, ch=0.003, col=False)
        for x in [x_ for x_ in np.arange(B0 + TW * 0.75, B1, TW * 4) if dz(x_, y) > -0.004]: M.box(m["zink"], x - 0.01, x + 0.01, y - 0.02, y + 0.02, -0.095, -AMP - 0.0015, ch=0.0, col=False)   # Abstandshalter
    M.box(m["zink"], B0 - 0.02, B1 + 0.02, Y1, 2.925, -0.17, 0.11, ch=0.006, col=False)                 # Laufwerkskasten (faehrt mit)
    M.box(m["zink"], B0 - 0.03, B0 + 0.06, Y1 - 0.02, 2.93, -0.175, 0.115, ch=0.004, col=False)
    M.box(m["zink"], B1 - 0.06, B1 + 0.03, Y1 - 0.02, 2.93, -0.175, 0.115, ch=0.004, col=False)
    M.box(m["deck"], -1.6, 1.6, 2.855, 2.905, 0.11, 0.1135, ch=0.0, col=False)
    for x in (B0 + 0.05, B1 - 0.05):
        M.box(m["orange"], x - 0.04, x + 0.04, 0.0, 0.075, -0.06, 0.035, ch=0.006, col=False)
    gx = (-0.18, 0.16)
    for i, x in enumerate(gx):
        if zust == "beschaedigt" and i == 1: continue                                      # Griff abgerissen, nur Halter
        g = dz(x, 1.22); M.tube(m["griff"], (x, 0.9, zf + 0.045 + g), (x, 1.54, zf + 0.045 + g), 0.015, segs=10, col=False)
    for x in gx:
        for y in (0.93, 1.51):
            g = dz(x, 1.22); M.tube(m["griff"], (x, y, zf - 0.02 + g), (x, y, zf + 0.045 + g), 0.009, segs=8, col=False)
    sk = M.mark()
    M.box(m["schild"], 0.37, 1.73, 2.08, 2.42, AMP + 0.004, AMP + 0.007, ch=0.0, col=False)
    if zust in ("beschaedigt", "zerstoert"):                                               # Schild schief (zerstoert: haengt an einer Schraube)
        a = math.radians(4 if zust == "beschaedigt" else 17); px, py = (0.43, 2.36)
        R = np.array([[math.cos(-a), -math.sin(-a), 0], [math.sin(-a), math.cos(-a), 0], [0, 0, 1.0]])
        M.xform(sk, None, (-px, -py, 0.0)); M.xform(sk, R, (px, py, 0.004))
    M.cols.append(("box", (B0, B1, Y0, 2.93, -0.15, AMP + 0.01)))
    return M, beulen


def name(lage, zust, grund=False):
    return BASE if grund else "%s_%s%s" % (BASE, lage, "" if zust == "heil" else "_" + zust)


def baue(lage, zust, out, grund=False):
    zc = LAGEN[lage]; nm = name(lage, zust, grund); rng = np.random.default_rng(zlib.crc32(repr(("hgt", lage, zust)).encode()))
    m = mats(zust); R = Mesh()
    for (y0_, y1_, z0_, z1_) in ((2.988, 2.995, zc - 0.15, zc + 0.09), (2.935, 2.995, zc - 0.15, zc - 0.142), (2.935, 2.995, zc + 0.082, zc + 0.09)):
        R.box(m["zink"], -1.995, 1.995, y0_, y1_, z0_, z1_, ch=0.001, col=False)                     # feste Laufschiene (C-Profil)
    for x in (-1.9, 0.0, 1.9): R.box(m["zink"], x - 0.04, x + 0.04, 2.935, 2.995, zc - 0.17, zc - 0.15, ch=0.002, col=False)   # Konsolen
    R.box(m["zink"], -1.995, 1.995, 0.0, 0.004, zc - 0.06, zc - 0.01, ch=0.0, col=False)               # Bodenfuehrung (Flachstahl)
    B, beulen = blatt(m, zust, rng)
    kd = dict(umdrehungen_gesamt=20, kurbel_sekunden_pro_umdrehung=2.1, drehrichtung_auf="uhrzeigersinn", wellen_achse="+Z",
              mittelpunkt_hoehe_m=1.1, griff_radius_m=0.25, modell="ls_block_tor_handkurbel_gross_1x1")
    extras = dict(block_masse=[4, 3, 1], raster_oeffnung=[4, 3], lage=lage, zustand=zust, remaster_von_alt=True, alt_masse_m=[4.24, 3.0, 0.37],
                  fahrweg_x=4.0, hinweis="Blatt faehrt beim Oeffnen um fahrweg_x nach +x vor die Nachbarzellen (Laufschiene im Hallensturz)",
                  textur_quelle=TQ, braucht_strom=True, strom_fallback="handkurbel", verbrauch_w=400, kurbel=kd,
                  quellen=["Poly Haven CC0 rusty_metal_sheet, rusty_metal_02; CC0 stahl_verzinkt_rostadern (alte Stahlbloecke)"])
    empties = [dict(name="ls_crank_mount", parent=nm, t=(1.9, 1.1, round(max(-0.49, min(0.49, zc - 0.2)), 3)), extras=dict(art="handkurbel"))]
    if zust == "zerstoert":       # aus der Bodenfuehrung gesprungen: unten nach vorn/hinten gedrueckt, schief im Laufwerk, in der Zelle
        mk = ({}, 0); kipp = math.radians(rng.uniform(5.0, 7.0)) * (1 if zc <= 0 else -1); a = math.radians(rng.uniform(1.6, 2.4))
        Rz = np.array([[math.cos(-a), -math.sin(-a), 0], [math.sin(-a), math.cos(-a), 0], [0, 0, 1]])
        Rx = np.array([[1, 0, 0], [0, math.cos(kipp), -math.sin(kipp)], [0, math.sin(kipp), math.cos(kipp)]])
        B.xform(mk, None, (1.8, -2.95, 0.0)); B.xform(mk, Rx @ Rz, (-1.8, 2.95, zc))
        Q = np.array([p for d in B.prims.values() for p in d["P"]])
        B.xform(mk, None, (min(0.0, 1.995 - Q[:, 0].max()) + max(0.0, -1.995 - Q[:, 0].min()), max(0.0, -Q[:, 1].min()) + min(0.0, 2.995 - Q[:, 1].max()),
                           min(0.0, 0.495 - Q[:, 2].max()) + max(0.0, -0.495 - Q[:, 2].min())))
        from p46_stahltuer_alt import merge
        merge(R, B); R.einpassen((-2.0, 0.0, -0.5), (2.0, 3.0, 0.5), rand=0.01); R.cols = list(B.cols) + [("box", (-1.995, 1.995, 2.935, 2.995, zc - 0.15, zc + 0.09))]
        os.environ["LS_COLNAME"] = "-colonly"
        r = write_glb(os.path.join(out, nm + ".glb"), nm, R, empties=empties, extras=dict(extras, funktion="statisch", clips=[], braucht_strom=False,
                      strom_fallback="keiner", verbrauch_w=0, zustand_info="aus der Bodenfuehrung gesprungen, schief, Ecke aufgerissen, Schild haengt"))
        os.environ["LS_COLNAME"] = "-col"; return r
    T = 5.0; ks = [0.0, 0.15, 0.5, 0.85, 1.0]
    vals = [(4.0 * (1 - math.cos(math.pi * k)) / 2, 0.0, zc) for k in ks]
    anims = [dict(name="open", node="blatt", path="translation", times=[k * T for k in ks], values=vals),
             dict(name="close", node="blatt", path="translation", times=[k * T for k in ks], values=vals[::-1])]
    R.cols.append(("box", (-1.995, 1.995, 2.935, 2.995, zc - 0.15, zc + 0.09)))
    return write_glb(os.path.join(out, nm + ".glb"), nm, R, parts={"blatt": B}, part_t={"blatt": [0.0, 0.0, zc]}, anims=anims, empties=empties,
                     extras=dict(extras, funktion="animiert", clips=["open", "close"], ruhelage="zu", dauer_s=T, oeffnet="schieben"))


if __name__ == "__main__":
    os.makedirs(OUT, exist_ok=True)
    for l in _arg(2, list(LAGEN)):
        for z in _arg(3, ZUSTAENDE):
            r = baue(l, z, OUT); print(r["name"], r["dreiecke"], round(r["bytes"] / 1e6, 2), "MB", flush=True)
    if not (len(sys.argv) > 2 and sys.argv[2]):
        r = baue("mitte", "heil", OUT, grund=True); print(r["name"])
