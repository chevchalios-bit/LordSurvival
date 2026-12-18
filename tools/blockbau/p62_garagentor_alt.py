"""P62 alte Garagentore im ALTEN Look, aufgewertet (Lord 16.12. 17:36 "alte Bloecke behalten, nur AAA auf 10";
Skill ls-block-remaster; Master v19 Kap. 04d). Vorlagen: block_katalog/tore_bb2/alt_referenz/ls_block_garagentor_*_3x2_mitte.jpg.

Original: altweisses Stahltor mit vielen kleinen orange-braunen Rostsprenkeln in Nestern und feinen grauen Laeufern, beige Zarge.
  sektional: 4 Sektionen mit je runden waagerechten Baendern (~12 Baender), oben 4 schmale Fenster mit schwarzem Rahmen,
             kleiner schwarzer Griff unten, Sturz mit Tropfblech; innen Laufschienen (alt T 2,20).
  schwingtor: senkrechte Sicken, schwarzer (anthrazit) Torblattrahmen, mittiger schwarzer Griff mit Schloss, beige Zarge mit
              Bodenschiene; innen Hebelarme/Federn, obere Laufschienen.
Texturquelle: Original mat_torblatt_*/mat_rahmen_* (Herkunft nicht CC0 belegt) -> fab-angeglichen: Grundlack aus CC0 metal_plate_02
(Korn), Sprenkel/Laeufer/Schmutz eigen gezeichnet (Torbild in Blockkoordinaten, 3 x 2 m), Rost-Flaechen zerstoert aus CC0 rust_coarse_01.

Gleiche IDs (ls_block_garagentor_<sektional|schwingtor>_3x2_<mitte|vorn|hinten>), Zustaende ..._<lage>_<zustand>.
Knoten: sektional "blatt" (untere Sektion) + "sektion_2..4" laufen in der Schiene (Translation + Drehung je Schluessel);
schwingtor "blatt" (Rollen oben in der Schiene, schwingt unten nach aussen hoch) + "hebel_l/hebel_r". Clips open/close, Ruhelage zu;
zerstoert statisch (verklemmt, in der Zelle)."""
import os, sys, math, zlib, io
import numpy as np
from PIL import Image, ImageDraw, ImageFilter
sys.path.insert(0, os.path.dirname(__file__))
import phmat as PH
from glbbau import Mesh, Mat, write_glb
import p60_holztuer_alt as P60

OUT = sys.argv[1] if len(sys.argv) > 1 else "/tmp/p62"
def _arg(i, alle): return sys.argv[i].split(",") if len(sys.argv) > i and sys.argv[i] else alle
ARTEN = ["sektional", "schwingtor", "sektional_glas_alu", "sektional_glas_schwarz", "sektional_glas_milch"]
ZUSTAENDE = ["heil", "verwittert", "beschaedigt", "zerstoert"]
LAGEN = {"mitte": 0.0, "vorn": 0.37, "hinten": -0.37}
BW, HB = 3.0, 2.0
ZW, ZS = 0.10, 0.10                 # Zarge Ansichtsbreite Pfosten / Sturz
ST = {"heil": 0.0, "verwittert": 1.0, "beschaedigt": 1.3, "zerstoert": 2.0}
GLAS_TON = ((70, 88, 96), 0.78)
QUELLE = dict(quellen=["Poly Haven CC0: metal_plate_02, rust_coarse_01; Sprenkel/Laeufer eigen gezeichnet"],
              textur_quelle="fab-angeglichen:metal_plate_02 (Grundlack, Original mat_torblatt_* ohne CC0-Beleg) + eigenes Torbild "
                            "(Rostsprenkel/Laeufer wie alt) + cc0:rust_coarse_01 (Rostflaechen zerstoert); Zarge/Beschlaege fab-angeglichen:metal_plate_02")
_CACHE = {}


# ---------------------------------------------------------------- Texturen
def _jpg(im, q=90):
    b = io.BytesIO(); im.save(b, "JPEG", quality=q); return b.getvalue()


def torbild(zust, art, rillen=(), dichte=1.0, laeufer=1.0, tint=None, alu=False):
    """Aussenbild des Torblatts ueber die ganze Blockflaeche (3 x 2 m, u = x/3, v = -y/2, Bild um W/2 gerollt -> Torkoordinaten).
    Grundlack altweiss mit CC0-Korn, Rostsprenkel in Nestern (unten/Raender dichter), graue Laeufer, Schmutz in Rillen und am Fuss;
    verwittert/beschaedigt mehr Rost + Rostlaeufer + Kratzer; zerstoert grosse Rostflaechen mit abgeplatztem Lack."""
    key = ("tb", zust, art, tuple(rillen), dichte, laeufer, tint, alu)
    if key in _CACHE: return _CACHE[key]
    st = ST[zust]; rng = np.random.default_rng(zlib.crc32(("gt" + art + zust).encode()))
    W, Hh = 2048, 1366; ppm = W / 3.0
    yy, xx = np.mgrid[0:Hh, 0:W].astype(np.float32); Ym = (1 - yy / Hh) * 2.0; Xm = xx / ppm   # Meter, Ym 0 unten
    al, nm_, arm = PH.lade("metal_plate_02")
    t = np.asarray(al.convert("L").resize((683, 683)), np.float32) / 255
    lum = np.tile(t, (2, 3))[:Hh, :W]; lum = np.asarray(Image.fromarray((np.clip(lum, 0, 1) * 255).astype(np.uint8)).filter(ImageFilter.GaussianBlur(1.5)), np.float32) / 255
    lum = 1 + (lum / lum.mean() - 1) * 0.09
    def rausch(cells, s=None):
        r = (s or rng).random(cells).astype(np.float32)
        return np.asarray(Image.fromarray((r * 255).astype(np.uint8)).resize((W, Hh), Image.BICUBIC), np.float32) / 255
    mott = 1 + (rausch((5, 7)) - 0.5) * 0.07
    zi = ["heil", "verwittert", "beschaedigt", "zerstoert"].index(zust)
    tint = np.array(tint[zi] if tint else [(180, 177, 169), (172, 167, 155), (170, 164, 151), (162, 155, 141)][zi], np.float32)
    col = tint * (lum * mott)[..., None]
    dunkel_ = float(tint.mean()) < 90                                                    # dunkler Lack: Laeufer/Staub heller als der Grund
    c_lauf = (150, 147, 140) if dunkel_ else (98, 100, 100)
    rau = np.full((Hh, W), 0.42 + 0.07 * st, np.float32); hgt = np.zeros((Hh, W), np.float32)
    def leg(a, c, r=None):
        nonlocal col, rau
        a = np.clip(a, 0, 1)[..., None]; col = col * (1 - a) + np.array(c, np.float32) * a
        if r is not None: rau[:] = rau * (1 - a[..., 0]) + r * a[..., 0]
    n1 = rausch((8, 12))
    leg(np.clip((rausch((7, 160)) - 0.45) * 2.2, 0, 1) * rausch((10, 16)) * (0.16 + 0.08 * st), (150, 150, 146), None)        # graue Schlieren senkrecht
    leg(np.clip(1 - Ym / 0.28, 0, 1) ** 1.6 * (0.22 + 0.16 * st) * (0.5 + 0.8 * n1), (118, 110, 96), 0.8)       # Fussschmutz
    if rillen:                                                                                                      # Schmutz in Rillen/Fugen
        m = np.zeros((Hh, W), np.float32)
        for yr in rillen:
            m = np.maximum(m, np.exp(-((Ym - yr) / 0.006) ** 2))
        leg(m * (0.28 + 0.12 * st) * (0.6 + 0.6 * n1), (112, 108, 100), 0.7)
    # Laeufer (grau, fein, von oben/aus Rillen), auf eigener Ebene gezeichnet
    lay = Image.new("RGBA", (W, Hh), (0, 0, 0, 0)); d = ImageDraw.Draw(lay)
    for _ in range(int((150 + 60 * st) * laeufer)):
        x = rng.uniform(4, W - 4); y0 = rng.uniform(0.02, 0.4) * Hh if rng.random() < 0.5 else (Hh * (1 - (rillen[int(rng.integers(len(rillen)))] if rillen else rng.uniform(0.3, 1.9)) / 2.0))
        L = rng.uniform(0.05, 0.4) * ppm; w = int(rng.integers(2, 5)); a0 = rng.uniform(90, 175) * (1 + 0.15 * st)
        n = 8
        for k in range(n):
            ya, yb = y0 + L * k / n, y0 + L * (k + 1) / n; xo = x + rng.normal(0, 0.9)
            d.line((x, ya, xo, yb), fill=c_lauf + (min(255, int(a0 * 0.8 * (1 - 0.75 * k / n))),), width=max(1, w - (k * 2) // n)); x = xo
    for yr in rillen:                                                                    # Schmutzlaeufer unter jeder Rippe/Fuge
        yp = Hh * (1 - yr / 2.0)
        for _ in range(int((26 + 10 * st) * laeufer)):
            x = rng.uniform(4, W - 4); L = rng.uniform(0.02, 0.11) * ppm; a0 = rng.uniform(70, 150)
            for k in range(5):
                d.line((x, yp + L * k / 5, x + rng.normal(0, 0.5), yp + L * (k + 1) / 5), fill=((132, 130, 124) if dunkel_ else (84, 84, 82)) + (int(a0 * (1 - k / 5)),), width=int(rng.integers(1, 3)))
    col = _ueber(col, lay.filter(ImageFilter.GaussianBlur(1.4)))
    # Rostsprenkel in Nestern: Hof hell-orange, Kern dunkel rotbraun, leicht erhaben und rau
    lay = Image.new("RGBA", (W, Hh), (0, 0, 0, 0)); d = ImageDraw.Draw(lay)
    layh = Image.new("RGBA", (W, Hh), (0, 0, 0, 0)); dhalo = ImageDraw.Draw(layh)
    hm = Image.new("L", (W, Hh), 0); dh = ImageDraw.Draw(hm)
    nn = int((230 + 40 * min(st, 1.3)) * dichte * (1.1 if art == "schwingtor" else 1.0))
    for _ in range(nn):
        cy = (rng.uniform(0, 1) ** 1.7) * 1.95 if rng.random() < 0.6 else rng.uniform(0.05, 1.95)       # unten dichter
        cx = rng.uniform(0.02, 2.98) if rng.random() < 0.75 else (rng.uniform(0.02, 0.3) if rng.random() < 0.5 else rng.uniform(2.7, 2.98))
        rc = rng.uniform(0.03, 0.12) * (1 + 0.25 * st); k = int(rng.integers(25, 80) * (1 + 0.15 * st))
        for _ in range(k):
            px, py = (cx + rng.normal(0, rc / 2)) * ppm, (2.0 - (cy + rng.normal(0, rc / 2.2))) / 2.0 * Hh
            r = rng.uniform(0.45, 1.5) if rng.random() < 0.85 else rng.uniform(1.5, 2.3)      # Fleck (Klecks) oder Punkt
            if r > 0.9:
                hr = r * rng.uniform(1.8, 2.6); ha = rng.uniform(0.6, 1.0)
                dhalo.ellipse((px - hr, py - hr * ha, px + hr, py + hr * ha), fill=(140, 118, 98, int(rng.uniform(25, 55)))); dh.ellipse((px - hr, py - hr * ha, px + hr, py + hr * ha), fill=70)
            c_ = rng.normal(0, 9)
            for _ in range(int(rng.integers(1, 4))):
                ox, oy = rng.normal(0, r * 0.6), rng.normal(0, r * 0.5); rx, ry = r * rng.uniform(0.6, 1.3), r * rng.uniform(0.4, 1.0)
                if rng.random() < 0.4: rx *= rng.uniform(1.3, 2.0)                                       # laenglich, schraeg
                th = rng.uniform(0, math.pi); ct, sn = math.cos(th), math.sin(th)
                pg = [(px + ox + rx * math.cos(t_) * rng.uniform(0.75, 1.15) * ct - ry * math.sin(t_) * sn, py + oy + rx * math.cos(t_) * rng.uniform(0.75, 1.15) * sn + ry * math.sin(t_) * ct)
                      for t_ in np.linspace(0, 2 * math.pi, 9)[:-1]]
                d.polygon(pg, fill=(int(108 + c_), int(62 + c_ * 0.6), int(42 + c_ * 0.4), int(rng.uniform(150, 230)))); dh.polygon(pg, fill=255)
            if st >= 1.0 and rng.random() < 0.05 * st:                                  # Rostlaeufer unter dem Sprenkel
                Lr = rng.uniform(0.05, 0.22) * ppm
                d.line((px, py, px + rng.normal(0, 1.5), py + Lr), fill=(150, 92, 56, int(rng.uniform(50, 110))), width=int(rng.integers(2, 4)))
    col = _ueber(_ueber(col, layh.filter(ImageFilter.GaussianBlur(1.2))), lay.filter(ImageFilter.GaussianBlur(0.6))); hm = np.asarray(hm.filter(ImageFilter.GaussianBlur(0.8)), np.float32) / 255
    hgt += hm * 0.7; rau[:] = rau * (1 - hm) + 0.9 * hm
    if st >= 1.0:                                                                        # Lackabplatzer im Cluster an Unterkanten
        lay = Image.new("RGBA", (W, Hh), (0, 0, 0, 0)); d = ImageDraw.Draw(lay)
        kanten = [0.02] + [r_ for r_ in rillen if abs((r_ - YA) / HS - round((r_ - YA) / HS)) < 0.02]
        for _ in range(int(14 * st)):
            yk = kanten[int(rng.integers(len(kanten)))] + rng.uniform(0.0, 0.05); cx = rng.uniform(0.05, 2.95)
            for _ in range(int(rng.integers(5, 16))):
                px, py = (cx + rng.normal(0, 0.06)) * ppm, (2.0 - (yk + abs(rng.normal(0, 0.025)))) / 2.0 * Hh; r = rng.uniform(1.5, 6) * (0.8 + 0.3 * st)
                pg = [(px + math.cos(t_) * r * rng.uniform(0.5, 1.2), py + math.sin(t_) * r * rng.uniform(0.4, 0.9)) for t_ in np.linspace(0, 2 * math.pi, 8)[:-1]]
                d.polygon([(x_ + (x_ - px) * 0.3, y_ + (y_ - py) * 0.3) for x_, y_ in pg], fill=(92, 92, 94, 170) if alu else (70, 50, 38, 200))
                d.polygon(pg, fill=(172, 174, 176, 235) if alu else ((138, 136, 130, 235) if rng.random() < 0.6 else (98, 64, 44, 235)))
        col = _ueber(col, lay.filter(ImageFilter.GaussianBlur(0.5)))
    if st >= 1.3:                                                                        # Kratzer bis aufs Blech, Rostsaum
        lay = Image.new("RGBA", (W, Hh), (0, 0, 0, 0)); d = ImageDraw.Draw(lay)
        for _ in range(int(25 * st)):
            x, y = rng.uniform(0, W), rng.uniform(0.55, 0.98) * Hh; a = rng.normal(0, 0.25) + (math.pi if rng.random() < 0.5 else 0); L = rng.uniform(0.05, 0.4) * ppm
            d.line((x, y, x + math.cos(a) * L, y + math.sin(a) * L), fill=(70, 70, 72, 120) if alu else (150, 98, 64, 150), width=3)
            d.line((x, y, x + math.cos(a) * L, y + math.sin(a) * L), fill=(168, 168, 164, 200), width=1)
        col = _ueber(col, lay)
    if st >= 2.0:                                                                        # zerstoert: grosse Rostflaechen mit Lackrand
        ra, _, _ = PH.lade("rust_coarse_01"); r = np.asarray(ra.resize((683, 683)), np.float32)
        r = np.tile(r, (2, 3, 1))[:Hh, :W] * np.array((0.72, 0.6, 0.52), np.float32)
        if alu: r = np.full_like(r, 1.0) * np.array((176, 176, 170), np.float32) * (0.85 + 0.3 * rausch((200, 300)))[..., None]   # Alu: weisse Oxidblueten statt Rost
        # Wachstum: von der Unterkante, unter Rippen/Fugen bzw. in den Sicken, wenige Herde; fraktal ausgefranst
        lf = np.clip((rausch((6, 9)) - 0.42) * 3.0, 0, 1)
        g = np.exp(-Ym / (0.05 + 0.22 * rausch((14, 4)))) * 1.1
        if rillen:
            for yr in rillen: g += 0.6 * lf * np.exp(-((Ym - yr + 0.012) / 0.018) ** 2)
        elif art == "schwingtor":
            ph = np.mod(Xm, 0.058); g += 0.55 * lf * np.exp(-((ph - 0.049) / 0.006) ** 2)
        for _ in range(int(9 * dichte)):
            cx, cy, rr = rng.uniform(0, 3), (rng.uniform(0, 1) ** 1.5) * 1.8, rng.uniform(0.03, 0.09)
            g += 0.7 * np.exp(-(((Xm - cx) / rr) ** 2 + ((Ym - cy) / (rr * rng.uniform(0.6, 1.4))) ** 2))
        f = g * (0.55 + 0.9 * rausch((22, 33))) + 0.5 * (rausch((90, 135)) - 0.5) + 0.35 * (rausch((330, 500)) - 0.5)
        thr = np.quantile(f, 0.93 if alu else 0.80)
        mk = np.clip((f - thr) / 0.05, 0, 1)
        # Laeufer nach unten aus den Rostflaechen (duenne Streifen, verblassend)
        spalte = (rng.random(W) < 0.22).astype(np.float32) * rng.uniform(0.5, 1.0, W).astype(np.float32)
        dec = rng.uniform(0.990, 0.998, W).astype(np.float32); run = np.zeros((Hh, W), np.float32)
        for y_ in range(1, Hh): run[y_] = np.maximum(mk[y_ - 1], run[y_ - 1] * dec)
        run = np.asarray(Image.fromarray((np.clip(run * spalte * (1 - mk), 0, 1) * 255).astype(np.uint8)).filter(ImageFilter.GaussianBlur(1.0)), np.float32) / 255
        rand = np.clip((f - (thr - 0.06)) / 0.06, 0, 1) * (1 - mk)                       # Blasen-/Abplatzrand zum Weiss hin
        blasen = rand * (rausch((500, 750)) > 0.62)
        leg(rand * 0.38, (198, 193, 183), 0.5)                                           # aufgehellter, aufgeworfener Lack
        leg(blasen * 0.45, (150, 140, 128), 0.7)
        leg(run * 0.55, (150, 148, 140) if alu else (112, 74, 52), 0.85)
        col = col * (1 - mk[..., None]) + r * mk[..., None]; rau[:] = rau * (1 - mk) + 0.93 * mk; hgt += mk * 0.4 + rand * 0.35 + blasen * 0.3
    # Normal aus Hoehe + Korn des Scans
    korn = np.tile(np.asarray(al.convert("L").resize((683, 683)), np.float32) / 255, (2, 3))[:Hh, :W]
    h = hgt * 2.2 + korn * 0.6
    gx = np.gradient(h, axis=1); gy = np.gradient(h, axis=0)
    n = np.dstack([-gx, gy, np.ones_like(h)]); n /= np.linalg.norm(n, axis=2, keepdims=True)
    nimg = ((n * 0.5 + 0.5) * 255).astype(np.uint8)
    orm = np.dstack([np.full_like(rau, 255), np.clip(rau, 0, 1) * 255, np.zeros_like(rau)]).astype(np.uint8)
    roll = lambda a: np.roll(a, -W // 2, axis=1)
    alb = Image.fromarray(roll(np.clip(col, 0, 255).astype(np.uint8)))
    m = Mat("ls_gt_%s_%s" % (art, zust), "x", custom=(_jpg(alb, 90), _jpg(Image.fromarray(roll(nimg)), 90),
            _jpg(Image.fromarray(roll(orm)).resize((W // 2, Hh // 2)), 88)), metal=1.0, rough=1.0, uv=1.0 / 3.0)
    m.uvv = 0.5; m.noatlas = True
    _CACHE[key] = m
    return m


def _ueber(col, lay):
    a = np.asarray(lay, np.float32); al = a[..., 3:4] / 255
    return col * (1 - al) + a[..., :3] * al


def mats(zust):
    st = ST[zust]; s = int(round(min(st, 2))); sfx = ["", "_alt", "_kaputt"][s]
    return dict(
        zarge=torbild(zust, "zarge", dichte=0.07, laeufer=0.8, tint=((190, 177, 146), (184, 170, 138), (180, 166, 134), (172, 158, 128))),
        innen=torbild(zust, "innen", dichte=0.3, laeufer=0.35, tint=((200, 198, 191), (194, 190, 180), (190, 186, 175), (182, 177, 165))),
        zink=PH.mat("metal_plate_02", 0.6, name="ls_gt_verzinkt" + sfx, n=512, metal=0.85, tint=[(156, 158, 156), (140, 140, 136), (128, 124, 118)][s],
                    grau=1.0 if s == 0 else 0.6, flach=0.45, rough_add=0.05 + 0.1 * s, rost_von="rust_coarse_01" if s else None, rost=0.3 * s, rost_flecken=0.08 * s, saat=64),
        anthr=PH.mat("metal_plate_02", 0.8, name="ls_gt_anthrazit" + sfx, n=512, metal=0.35, tint=(56, 58, 60), flach=0.5, rough_add=0.15 + 0.08 * s,
                     rost_von="rust_coarse_01" if s else None, rost=0.3 * s, rost_flecken=0.06 * s, saat=65),
        gummi=PH.farbe("ls_gt_gummi", (24, 24, 24), rough=0.85),
        alu_alu=PH.mat("alu_profil_anthrazit_pulverlack", 1.0, name="ls_gt_alu_silber" + sfx, n=512, metal=0.8, tint=(198, 200, 202), flach=0.78, rough_add=0.06 + 0.1 * s),
        alu_schwarz=PH.mat("alu_profil_anthrazit_pulverlack", 1.0, name="ls_gt_alu_schwarz" + sfx, n=512, metal=0.3, tint=(36, 37, 39), flach=0.3, rough_add=0.05 + 0.12 * s),
        alu_milch=None,
        alu_panel=PH.mat("alu_profil_anthrazit_pulverlack", 1.0, name="ls_gt_alu_paneel" + sfx, n=512, metal=0.65, tint=(204, 205, 206), flach=0.8, rough_add=0.08 + 0.1 * s),
        griff=PH.farbe("ls_gt_griff", (30, 30, 32), rough=0.45),
        rolle=PH.farbe("ls_gt_rolle", (46, 46, 46), rough=0.6),
        chrom=PH.mat("metal_plate_02", 0.3, name="ls_gt_schloss", n=256, metal=0.95, tint=(184, 184, 180), flach=0.8, rough_add=0.0),
        st=st)


def bx(B, mat, x0, x1, y0, y1, z0, z1, ch=0.003, col=False):
    B.box(mat, min(x0, x1), max(x0, x1), min(y0, y1), max(y0, y1), min(z0, z1), max(z0, z1), ch=ch, col=col)


def platte(B, mat, P, hint, zweiseitig=True):
    """Duenne Platte als Gitter (P [nv][nu][3]), UV Welt (laengs, quer)."""
    P = np.asarray(P, float); nv, nu = P.shape[:2]
    L = np.concatenate([[0], np.cumsum(np.linalg.norm(np.diff(P[:, 0], axis=0), axis=1))])
    Q = np.concatenate([[0], np.cumsum(np.linalg.norm(np.diff(P[0], axis=0), axis=1))])
    UV = np.stack(np.meshgrid(Q, L), axis=-1) * mat.uv
    h = np.asarray(hint, float); B.gitter(mat, P, UV, hint=h)
    if zweiseitig: B.gitter(mat, P - h / np.linalg.norm(h) * 0.0015, UV, hint=-h)


def dellen(P, liste):
    """verschiebt Punkte (global, Front nach +z) um Dellen [(x, y, sx, sy, tiefe)] nach -z."""
    P = np.asarray(P, float).copy()
    for (x, y, sx, sy, t) in liste:
        P[..., 2] -= t * np.exp(-(((P[..., 0] - x) / sx) ** 2 + ((P[..., 1] - y) / sy) ** 2) / 2)
    return P


def verformen(B, f):
    """verschiebt alle Punkte eines Teilnetzes (Kern und Front gemeinsam, damit nichts durchstoesst): f(P[n,3]) -> dP."""
    for d in B.prims.values():
        if d["P"]:
            Q = np.asarray(d["P"], float); d["P"] = [tuple(x) for x in Q + f(Q)]


def schiene(M, mat, pfad, xs, aussen):
    """C-Laufschiene um eine Bahn (Liste (y, z)) bei x = xs: Steg aussen (x = xs + aussen*0.02), zwei Flansche quer zur Bahn."""
    pf = np.asarray(pfad, float); tg = np.gradient(pf, axis=0); tg /= np.linalg.norm(tg, axis=1, keepdims=True)
    nrm = np.stack([-tg[:, 1], tg[:, 0]], axis=1)                    # Normale in (y, z)
    xa, xi = xs + aussen * 0.022, xs - aussen * 0.018
    def pkt(x, off): return [[x, p[0] + n_[0] * off, p[1] + n_[1] * off] for p, n_ in zip(pf, nrm)]
    steg = np.stack([np.array(pkt(xa, -0.026)), np.array(pkt(xa, 0.026))], axis=1)
    platte(M, mat, steg, (aussen, 0, 0))
    for off in (-0.026, 0.026):
        fl = np.stack([np.array(pkt(xa, off)), np.array(pkt(xi, off))], axis=1)
        platte(M, mat, fl, (0, nrm[len(nrm) // 2][0] * np.sign(off), nrm[len(nrm) // 2][1] * np.sign(off)))
        lip = np.stack([np.array(pkt(xi, off)), np.array(pkt(xi, off * 0.55))], axis=1)
        platte(M, mat, lip, (-aussen, 0, 0))


def feder(M, mat, p0, p1, r=0.018, windungen=22, rd=0.0028):
    """Zugfeder als Wendel duenner Rohrstuecke von p0 nach p1."""
    p0, p1 = np.asarray(p0, float), np.asarray(p1, float); ax = p1 - p0; L = np.linalg.norm(ax); ax /= L
    a = np.cross(ax, [1, 0, 0] if abs(ax[0]) < 0.9 else [0, 1, 0]); a /= np.linalg.norm(a); b = np.cross(ax, a)
    n = windungen * 6; pts = [p0 + ax * L * k / n + (a * math.cos(2 * math.pi * k / 6) + b * math.sin(2 * math.pi * k / 6)) * r for k in range(n + 1)]
    for q0, q1 in zip(pts, pts[1:]): M.tube(mat, tuple(q0), tuple(q1), rd, segs=5, caps=False, col=False)
    for q in (p0, p1): M.tube(mat, tuple(q), tuple(q + ax * (0.02 if q is p0 else -0.02)), rd * 1.3, segs=6, col=False)


def zarge(M, m, zc, schwelle=False):
    """Beige Stahlzarge: Pfosten, Sturz mit Tropfblech, Buerstendichtung innen; schwingtor mit Bodenschiene."""
    z0, z1 = zc - 0.03, zc + 0.05
    for xa, xb in ((-BW / 2, -BW / 2 + ZW), (BW / 2 - ZW, BW / 2)):
        bx(M, m["zarge"], xa, xb, 0.0, HB - ZS, z0, z1, ch=0.004, col=True)
        bx(M, m["zarge"], xa + (0.01 if xa < 0 else 0), xb - (0.01 if xa > 0 else 0), 0.0, HB - ZS, z1, z1 + 0.004, ch=0.001)    # Deckleiste
    o = 0.57; mk = M.mark(); bx(M, m["zarge"], -BW / 2 + o, BW / 2 + o, HB - ZS + o, HB + o, z0, z1, ch=0.004, col=True); M.xform(mk, None, (-o, -o, 0))
    # Tropfblech ueber dem Sturz, leicht nach vorn geneigt
    P = [[[x, HB - 0.003, z1 - 0.02], [x, HB - 0.03, z1 + 0.045]] for x in (-BW / 2, BW / 2)]
    platte(M, m["zarge"], np.transpose(np.asarray(P), (1, 0, 2)), (0, 1, 0.3))
    for xs in (-BW / 2 + ZW - 0.012, BW / 2 - ZW + 0.012):                         # Buerstendichtung an den Pfosten (hinten)
        bx(M, m["gummi"], xs - 0.006, xs + 0.006, 0.0, HB - ZS, z0 - 0.004, z0, ch=0.0)
    bx(M, m["gummi"], -BW / 2 + ZW, BW / 2 - ZW, HB - ZS - 0.006, HB - ZS + 0.006, z0 - 0.004, z0, ch=0.0)
    for y in (0.25, 1.0, 1.75):                                                      # Mauerlaschen hinten
        for xs in (-BW / 2, BW / 2 - 0.012):
            bx(M, m["zink"], xs, xs + 0.012, y - 0.03, y + 0.03, z0 - 0.06, z0, ch=0.001)
    if schwelle:
        bx(M, m["zarge"], -BW / 2 + ZW, BW / 2 - ZW, 0.0, 0.018, zc - 0.05, zc + 0.05, ch=0.004, col=False)


# ---------------------------------------------------------------- Sektionaltor
NS, HS = 4, 0.47                   # Sektionen, Hoehe je Sektion
YA = 0.012                         # Unterkante Torblatt
XL = 1.43                          # halbe Torblattbreite
XR = 1.455                         # Rollen-/Schienenachse
DS = 0.042                         # Blattdicke
RK = 0.06                          # Bogenradius der Schiene


def sek_pfad(zm):
    L1 = HB - ZS - 0.01 - YA
    def P(s):
        if s <= L1: return np.array([YA + s, zm])
        if s <= L1 + math.pi * RK / 2:
            f = (s - L1) / RK; return np.array([YA + L1 + RK * math.sin(f), zm - RK * (1 - math.cos(f))])
        return np.array([YA + L1 + RK, zm - RK - (s - L1 - math.pi * RK / 2)])
    return P, L1


def sektion(m, i, zust, zl, tb, glas, rng, dl, var=None):
    """Sektion i in globaler Zu-Lage (Unterkante y0, Front zl). Front: runde Baender (Gitter, Dellen), Kern innen, Fenster oben."""
    B = Mesh(); y0 = YA + i * HS; zm = zl - DS / 2
    if var:
        _glas_sektion(B, m, i, zust, zl, glas, rng, var)
    else:
        zf, amp = zl - 0.004, 0.0045                       # Bandscheitel zl+0.0005, Fuge zl-0.004
        def band_profil(ya, yb, nb):
            ys, zs = [ya, ya + 0.002], [zm + 0.004, zf - 0.006]
            for b in range(nb):
                a, c = ya + (yb - ya) * b / nb, ya + (yb - ya) * (b + 1) / nb
                for t in (0.06, 0.2, 0.35, 0.5, 0.65, 0.8, 0.94):
                    ys.append(a + (c - a) * t); zs.append(zf + amp * math.sin(math.pi * t) ** 0.55 - (0.003 if t in (0.06, 0.94) else 0))
            ys += [yb - 0.002, yb]; zs += [zf - 0.006, zm + 0.004]
            return ys, zs
        nb_ = 4 if i < NS - 1 else 2
        yb_ = y0 + HS if i < NS - 1 else y0 + 0.235
        ys, zs = band_profil(y0 + 0.001, yb_, nb_)
        nu = 40 if dl else 2; xs = np.linspace(-XL, XL, nu)
        P = np.array([[[x, y, z] for x in xs] for y, z in zip(ys, zs)])
        if dl: P = dellen(P, dl)
        UV = np.stack([P[..., 0] / 3.0, -P[..., 1] / 2.0], axis=-1)
        B.gitter(tb, P, UV, hint=np.array([0, 0, 1.0]))
        Pb = np.array([[[x, y, zl - DS] for x in xs] for y in np.linspace(y0 + 0.003, y0 + HS - 0.003, 14 if dl else 2)])      # Rueckseite als Raster
        B.gitter(m["innen"], Pb, np.stack([Pb[..., 0] / 3.0, -Pb[..., 1] / 2.0], axis=-1), hint=np.array([0, 0, -1.0]))
        for yy in (y0 + 0.003, y0 + HS - 0.006):                                                                     # Deckstreifen oben/unten
            bx(B, m["innen"], -XL, XL, yy, yy + 0.003, zl - DS, zm + 0.004, ch=0.0)
        B.cols.append(("box", (-XL, XL, y0, y0 + HS, zl - DS, zl)))
        for s in (-1, 1):                                                                                  # Stirnkappen seitlich
            bx(B, m["innen"], s * XL - 0.004 * s, s * XL + 0.0 * s, y0 + 0.004, y0 + HS - 0.004, zl - DS, zl - 0.002, ch=0.0)
        if i == NS - 1:                                                                                    # Fensterzone
            fy0, fy1 = y0 + 0.30, y0 + 0.42; fx = [(-1.30, -0.80), (-0.60, -0.10), (0.10, 0.60), (0.80, 1.30)]
            stuecke = [(-XL, XL, yb_, fy0), (-XL, XL, fy1, y0 + HS - 0.003), (-XL, fx[0][0], fy0, fy1), (fx[-1][1], XL, fy0, fy1)]
            stuecke += [(a[1], b[0], fy0, fy1) for a, b in zip(fx, fx[1:])]
            for (a, b, c, d) in stuecke:
                bx(B, tb, a, b, c, d, zl - 0.012, zl - 0.0005, ch=0.0015)
            for k, (a, b) in enumerate(fx):                                                                # Fensterrahmen schwarz + Glas
                r_ = 0.018
                for (p0, p1, q0, q1) in ((a, b, fy0, fy0 + r_), (a, b, fy1 - r_, fy1), (a, a + r_, fy0, fy1), (b - r_, b, fy0, fy1)):
                    bx(B, m["gummi"], p0, p1, q0, q1, zl - 0.03, zl + 0.003, ch=0.003)
                P60.scheibe(B, P60.glas_mat(glas[k], web=(k == 1), ton=GLAS_TON), a + r_ - 0.003, b - r_ + 0.003, fy0 + r_ - 0.003, fy1 - r_ + 0.003, zl - 0.016, glas[k], rng)
                for p0, p1 in ((a, b),):                                                                   # Rahmen innen
                    bx(B, m["gummi"], p0 - 0.004, p1 + 0.004, fy0 - 0.004, fy0 + 0.012, zl - DS - 0.004, zl - DS + 0.002, ch=0.0)
                    bx(B, m["gummi"], p0 - 0.004, p1 + 0.004, fy1 - 0.012, fy1 + 0.004, zl - DS - 0.004, zl - DS + 0.002, ch=0.0)
            # Kern nur ausserhalb der Fenster: Kern oben durch Stuecke ersetzen
            B = _kern_fenster(B, m, y0, zl, fx, fy0, fy1)
    if i == 0:                                                                                         # Bodendichtung + Griff
        bx(B, m["gummi"], -XL, XL, YA - 0.010, YA + 0.006, zm - 0.008, zm + 0.008, ch=0.002)
        xg = -0.12 if not var else -0.36
        if var and not GLASVAR[var]["sockel"]:                                                        # BB1 1812d: Griff sass auf der Scheibe -> senkrecht auf die Sprosse
            xg = min(MULL, key=lambda x: abs(x + 0.36)); yg = y0 + 0.24
            bx(B, m["griff"], xg - 0.0175, xg + 0.0175, yg - 0.075, yg + 0.075, zl, zl + 0.014, ch=0.006)
            bx(B, m["griff"], xg - 0.0115, xg + 0.0115, yg - 0.055, yg + 0.055, zl + 0.014, zl + 0.03, ch=0.005)
            bx(B, m["griff"], xg - 0.02, xg + 0.02, yg - 0.06, yg + 0.06, zl - DS - 0.016, zl - DS, ch=0.006)            # innen
        else:
            bx(B, m["griff"], xg - 0.075, xg + 0.075, y0 + 0.21, y0 + 0.245, zl, zl + 0.014, ch=0.006)
            bx(B, m["griff"], xg - 0.055, xg + 0.055, y0 + 0.216, y0 + 0.239, zl + 0.014, zl + 0.03, ch=0.005)
            bx(B, m["griff"], xg - 0.06, xg + 0.06, y0 + 0.2, y0 + 0.25, zl - DS - 0.016, zl - DS, ch=0.006)        # innen
        bx(B, m["zink"], -XL + 0.02, XL - 0.02, y0 + 0.004, y0 + 0.05, zl - DS - 0.012, zl - DS, ch=0.002)       # Bodenprofil innen
    if i == NS - 1:
        bx(B, m["zink"], -XL + 0.05, XL - 0.05, y0 + HS - 0.09, y0 + HS - 0.04, zl - DS - 0.03, zl - DS, ch=0.003)  # Verstaerkungsprofil
    # Scharniere an der Oberkante (Teil der unteren Sektion), Rollenhalter unten (+ oben bei der obersten)
    for xh in ((-1.0, 0.0, 1.0) if not var else (-0.715, 0.0, 0.715)):
        if i < NS - 1:
            bx(B, m["zink"], xh - 0.03, xh + 0.03, y0 + HS - 0.06, y0 + HS - 0.004, zl - DS - 0.004, zl - DS, ch=0.001)
            B.tube(m["zink"], (xh - 0.03, y0 + HS, zl - DS - 0.008), (xh + 0.03, y0 + HS, zl - DS - 0.008), 0.006, segs=8, col=False)
        if i > 0: bx(B, m["zink"], xh - 0.03, xh + 0.03, y0 + 0.004, y0 + 0.05, zl - DS - 0.004, zl - DS, ch=0.001)
    for s in (-1, 1):
        for yr in ([y0] + ([y0 + HS] if i == NS - 1 else [])):
            yh = yr + (0.03 if yr == y0 else -0.03)
            bx(B, m["zink"], s * (XL - 0.08), s * (XL - 0.005), yh - 0.035, yh + 0.035, zl - DS - 0.005, zl - DS, ch=0.001)
            B.tube(m["zink"], (s * (XL - 0.05), yr, zm), (s * (XR - 0.005), yr, zm), 0.005, segs=8, col=False)
            B.tube(m["rolle"], (s * (XR - 0.007), yr, zm), (s * (XR + 0.007), yr, zm), 0.021, segs=14, col=False)
    return B


def _kern_fenster(B, m, y0, zl, fx, fy0, fy1):
    """Ersetzt den durchgehenden Kern der obersten Sektion durch Stuecke um die Fenster (Fenster durchsichtig)."""
    B.prims.pop(m["innen"], None)
    yt = y0 + HS - 0.003; z0, z1 = zl - DS, zl - DS / 2 + 0.004
    for (a, b, c, e) in ((-XL, XL, y0 + 0.003, fy0), (-XL, XL, fy1, yt), (-XL, fx[0][0], fy0, fy1), (fx[-1][1], XL, fy0, fy1)) + tuple((p[1], q[0], fy0, fy1) for p, q in zip(fx, fx[1:])):
        bx(B, m["innen"], a, b, c, e, z0, z1, ch=0.0015)
    for s in (-1, 1): bx(B, m["innen"], s * XL - 0.004 * s, s * XL, y0 + 0.004, yt, zl - DS, zl - 0.002, ch=0.0)
    return B


GLASVAR = {"alu": dict(rahmen=(196, 198, 200), ton=((62, 82, 88), 0.72), sockel=True),
           "schwarz": dict(rahmen=(34, 35, 37), ton=((44, 54, 58), 0.8), sockel=False),
           "milch": dict(rahmen=(34, 35, 37), ton=((172, 178, 178), 0.9), sockel=False, milch=True)}   # 214 wirkte im Spiel wie weisser Lack
MULL = (-0.715, 0.0, 0.715)


def _glas_sektion(B, m, i, zust, zl, glas, rng, var):
    """Alu-Glas-Sektion: Rahmen aus Strangpressprofil (Riegel oben/unten, Pfosten aussen, 3 Sprossen), 4 Glasfelder; alu unten Sockelpaneel."""
    v = GLASVAR[var]; y0 = YA + i * HS; st = ST[zust]
    ra = m["alu_" + var]; rw, rs, ps = 0.058, 0.055, 0.05
    z0, z1 = zl - DS, zl
    bx(B, ra, -XL, XL, y0 + 0.002, y0 + rw, z0, z1, ch=0.004)
    bx(B, ra, -XL, XL, y0 + HS - rw, y0 + HS - 0.002, z0, z1, ch=0.004)
    for s in (-1, 1): bx(B, m["griff"], s * XL, s * (XL + 0.005), y0 + 0.004, y0 + HS - 0.004, z0 - 0.001, z1 + 0.001, ch=0.0015)   # Kunststoff-Endkappen der Sektion
    bx(B, m["gummi"], -XL + 0.01, XL - 0.01, y0 + 0.0, y0 + 0.004, z1 - 0.006, z1 - 0.001, ch=0.0)                         # Fingerklemmschutz-Fuge (dunkel)
    for s in (-1, 1): bx(B, ra, s * (XL - rs), s * XL, y0 + rw, y0 + HS - rw, z0, z1, ch=0.004)
    for xm in MULL: bx(B, ra, xm - ps / 2, xm + ps / 2, y0 + rw, y0 + HS - rw, z0 + 0.004, z1 - 0.003, ch=0.003)
    B.cols.append(("box", (-XL, XL, y0, y0 + HS, z0, z1)))
    kanten = [-XL + rs] + [x for xm in MULL for x in (xm - ps / 2, xm + ps / 2)] + [XL - rs]
    felder = [(kanten[k], kanten[k + 1]) for k in range(0, len(kanten), 2)]
    gy0, gy1 = y0 + rw, y0 + HS - rw
    for k, (xa, xb) in enumerate(felder):
        for zz in (z1 - 0.006, z0 + 0.006):                                                          # Glasleisten/Dichtung schwarz
            for (p0, p1, q0, q1) in ((xa, xb, gy0, gy0 + 0.008), (xa, xb, gy1 - 0.008, gy1), (xa, xa + 0.008, gy0, gy1), (xb - 0.008, xb, gy0, gy1)):
                bx(B, m["gummi"], p0, p1, q0, q1, zz - 0.004, zz + 0.004, ch=0.0)
        if v["sockel"] and i == 0:                                                                    # geschlossenes Sockelpaneel (Alu-Sandwich)
            bx(B, m["alu_panel"], xa, xb, gy0, gy1, z0 + 0.012, z1 - 0.012, ch=0.002)
            continue
        gz = glas[(i * 4 + k) % len(glas)]
        P60.scheibe(B, P60.glas_mat(gz, web=(i == 2 and k == 3), ton=v["ton"], milch=v.get("milch", False)), xa + 0.006, xb - 0.006, gy0 + 0.006, gy1 - 0.006, zl - DS / 2, gz, rng)


def sek_pose(P, i, d):
    sb = d + i * HS; pb = P(sb); pt = P(sb + HS); v = pt - pb; v /= np.linalg.norm(v)
    a = math.atan2(v[1], v[0])                                  # Drehung um x: (0,1,0) -> (0, cos a, sin a)
    return pb, a


def rot_x(a): return np.array([[1, 0, 0], [0, math.cos(a), -math.sin(a)], [0, math.sin(a), math.cos(a)]])
def rot_y(a): return np.array([[math.cos(a), 0, math.sin(a)], [0, 1, 0], [-math.sin(a), 0, math.cos(a)]])
def rot_z(a): return np.array([[math.cos(a), -math.sin(a), 0], [math.sin(a), math.cos(a), 0], [0, 0, 1]])


def baue_sektional(lage, zust, nm, out, extras, var=None):
    zc = LAGEN[lage]; rng = np.random.default_rng(zlib.crc32(repr(("sek", lage, zust)).encode())); st = ST[zust]
    m = mats(zust); M = Mesh(); zl = zc - 0.035; zm = zl - DS / 2
    if var:                                                                          # Pulverlack-Profile als Torbild (Schmutz/Laeufer in Torkoordinaten, kein Rost)
        fug = tuple(round(YA + i * HS, 3) for i in range(1, NS))
        hell = ((200, 202, 204), (192, 193, 192), (188, 188, 186), (178, 177, 172))
        dunk = ((38, 39, 41), (44, 45, 46), (47, 47, 47), (52, 51, 50))
        m["alu_alu"] = torbild(zust, "alu_silber", fug, dichte=0.0, laeufer=0.55, tint=hell, alu=True)
        m["alu_panel"] = m["alu_alu"]
        m["alu_schwarz"] = torbild(zust, "alu_schwarz", fug, dichte=0.0, laeufer=0.6, tint=dunk, alu=True)
        m["zarge"] = m["alu_alu"] if var == "alu" else m["alu_schwarz"]               # Zarge im Torton (Vorbild: Alu-Glastore)
    rillen = [YA + i * HS + HS * b / 4 for i in range(NS) for b in range(1, 4 if i < NS - 1 else 2)] + [YA + i * HS for i in range(1, NS)]
    tb = torbild(zust, "sektional", tuple(round(r, 3) for r in rillen))
    zarge(M, m, zc)
    P, L1 = sek_pfad(zm); D = L1 + math.pi * RK / 2 + 0.005; send = D + NS * HS + 0.03
    ss = list(np.linspace(0, L1, 3)) + list(np.linspace(L1, L1 + math.pi * RK / 2, 9))[1:] + [send]
    pfad = [P(s) for s in ss]
    for s in (-1, 1):
        schiene(M, m["zink"], pfad, s * XR, s)
        for y in (0.3, 1.0, 1.6):                                                                  # Winkel an der Zarge
            bx(M, m["zink"], s * (XR + 0.015), s * (BW / 2 - 0.005), y - 0.04, y + 0.04, zm - 0.03, zc - 0.03, ch=0.001)
        ze = P(send)[1]
        bx(M, m["zink"], s * (XR - 0.02), s * (XR + 0.025), P(send)[0] - 0.03, HB, ze - 0.02, ze + 0.02, ch=0.001)   # Abhaenger
        feder(M, m["zink"], (s * (XR + 0.0), HB - 0.012, zm - 0.35), (s * XR, HB - 0.012, ze + 0.25), r=0.011, windungen=30, rd=0.0022)
    ze = P(send)[1]; bx(M, m["zink"], -XR, XR, P(send)[0] - 0.02, P(send)[0] + 0.02, ze - 0.03, ze - 0.005, ch=0.002)   # hinteres Querprofil
    # Dellen und Glas je Zustand
    glas = {"heil": ["heil"] * 4, "verwittert": ["verwittert"] * 4, "beschaedigt": ["verwittert", "beschaedigt", "verwittert", "beschaedigt"],
            "zerstoert": ["zerstoert", "beschaedigt", "zerstoert", "verwittert"]}[zust]
    dl = []
    if st >= 1.0: dl += [(rng.uniform(-1.2, 1.2), rng.uniform(0.15, 1.0), rng.uniform(0.05, 0.1), rng.uniform(0.05, 0.08), rng.uniform(0.003, 0.006)) for _ in range(3)]
    if st >= 1.3:
        dl += [(rng.uniform(-0.5, 0.5), 0.62, 0.42, 0.09, 0.019 * min(st, 1.6) / 1.3), (rng.uniform(-0.5, 0.5) + 0.7, 0.58, 0.12, 0.06, 0.012)]
        dl += [(rng.uniform(-1.3, 1.3), rng.uniform(0.1, 1.2), rng.uniform(0.04, 0.08), rng.uniform(0.04, 0.07), rng.uniform(0.006, 0.012)) for _ in range(int(3 * st))]
    if var:
        m["alu_milch"] = m["alu_schwarz"]
        glas = {"heil": ["heil"] * 16, "verwittert": ["verwittert"] * 16}.get(zust) or [
            "beschaedigt" if rng.random() < (0.2 if zust == "beschaedigt" else 0.3) else ("zerstoert" if zust == "zerstoert" and rng.random() < 0.55 else "verwittert") for _ in range(16)]
    secs = [sektion(m, i, zust, zl, tb, glas, rng, [x for x in dl if abs(x[1] - (YA + i * HS + HS / 2)) < HS], var=var) for i in range(NS)]
    namen = ["blatt"] + ["sektion_%d" % (i + 1) for i in range(1, NS)]
    if zust == "zerstoert":
        d0 = 0.30
        verformen(secs[0], lambda Q: np.stack([np.zeros(len(Q)), np.zeros(len(Q)),
                  -0.07 * np.exp(-(((Q[:, 0] - 0.25) / 0.42) ** 2 + ((Q[:, 1] - 0.27) / 0.16) ** 2))
                  - 0.035 * np.exp(-((Q[:, 0] + 0.35 * (Q[:, 1] - YA) / HS + 0.9) / 0.06) ** 2) * (Q[:, 1] < YA + HS)], axis=1))     # Aufprall + Knick
        verformen(secs[0], lambda Q: np.stack([np.zeros(len(Q)), 0.03 * np.exp(-((Q[:, 1] - YA) / 0.06) ** 2) * (0.5 + 0.5 * np.sin(Q[:, 0] * 2.7 + 1)),
                  -0.05 * np.exp(-((Q[:, 1] - YA) / 0.07) ** 2) * (0.6 + 0.4 * np.sin(Q[:, 0] * 4.1))], axis=1))                        # Unterkante verbogen/aufgerollt
        verformen(secs[1], lambda Q: np.stack([np.zeros(len(Q)), np.zeros(len(Q)), -0.03 * np.exp(-(((Q[:, 0] - 0.3) / 0.5) ** 2 + ((Q[:, 1] - YA - HS) / 0.12) ** 2))], axis=1))
        for i, B in enumerate(secs):
            y0 = YA + i * HS; pb, a = sek_pose(P, i, d0)
            B.xform(({}, 0), None, (0, -y0, -zm))                                                     # lokal: Unterkante, Mittelebene
            R0 = rot_x(a); R = R0; t = np.array([0, pb[0], pb[1]])
            if i == 0:                                                                                 # eingedrueckt, unten aus der Schiene gesprungen, schief
                R = R0 @ rot_z(math.radians(3.5)) @ rot_x(math.radians(24)); p_ = np.array([0.0, HS, 0.0]); t = t + R0 @ p_ - R @ p_
            B.xform(({}, 0), R, t); P60.merge(M, B)
        M.einpassen((-BW / 2, 0.0, -9.0), (BW / 2, HB, 0.5), rand=0.005)
        os.environ["LS_COLNAME"] = "-colonly"
        return write_glb(os.path.join(out, nm + ".glb"), nm, M, extras=dict(extras, funktion="statisch", clips=[],
                         zustand_info="verklemmt 30 cm offen, untere Sektion eingedrueckt und unten aus der Schiene gesprungen, Unterkante verbogen, verbeult, Fenster zerbrochen"))
    os.environ["LS_COLNAME"] = "-col"
    T = 3.2; ks = list(np.linspace(0, 1, 15)); ko, kc, parts, pt = [], [], {}, {}
    for i, B in enumerate(secs):
        y0 = YA + i * HS; B.xform(({}, 0), None, (0, -y0, -zm)); n_ = namen[i]
        tr, q = [], []
        for k in ks:
            e = (1 - math.cos(math.pi * k)) / 2; pb, a = sek_pose(P, i, D * e)
            tr.append((0.0, float(pb[0]), float(pb[1]))); q.append((math.sin(a / 2), 0.0, 0.0, math.cos(a / 2)))
        ko += [dict(node=n_, path="translation", values=tr), dict(node=n_, path="rotation", values=q)]
        kc += [dict(node=n_, path="translation", values=tr[::-1]), dict(node=n_, path="rotation", values=q[::-1])]
        parts[n_] = B; pt[n_] = [0.0, y0, zm]
    anims = [dict(name="open", kanaele=ko, times=[k * T for k in ks]), dict(name="close", kanaele=kc, times=[k * T for k in ks])]
    return write_glb(os.path.join(out, nm + ".glb"), nm, M, parts=parts, part_t=pt, anims=anims,
                     extras=dict(extras, funktion="animiert", clips=["open", "close"], ruhelage="zu", dauer_s=T, oeffnet="sektional_schiene",
                                 schwenkraum_m=0.0, knoten_bewegt=namen))


# ---------------------------------------------------------------- Schwingtor
XS = 1.385                         # halbe Torblattbreite (in der Oeffnung)
YT = 1.905                         # Oberkante Torblatt = obere Rollenbahn
YU = 0.024                         # Unterkante Torblatt
CA, RA = 0.45, 0.55                # Hebelanlenkung unter Oberkante / Hebellaenge


def schwing_pose(zm, phi):
    u = CA * math.sin(phi) + RA - math.sqrt(max(RA * RA - (CA * (1 - math.cos(phi))) ** 2, 0.0))
    T = np.array([YT, zm - u]); Q = np.array([YT - CA * math.cos(phi), zm - u + CA * math.sin(phi)])
    return T, Q


def blatt_schwing(m, zust, zl, zm, tb, rng, dl):
    """Torblatt global in Zu-Lage: anthrazit Rahmen (U-Profil), senkrechte Sicken (Gitter), Griff mit Schloss, innen Riegelstangen."""
    B = Mesh(); zr0, zr1 = zl - 0.05, zl
    fw = 0.035
    for (a, b, c, d) in ((-XS, -XS + fw, YU, YT), (XS - fw, XS, YU, YT), (-XS + fw, XS - fw, YT - fw, YT), (-XS + fw, XS - fw, YU, YU + fw)):
        bx(B, m["anthr"], a, b, c, d, zr0, zr1, ch=0.004)
    B.cols.append(("box", (-XS, XS, YU, YT, zr0, zr1)))
    # Sickenblech: Periode 0,058 (40 flach, Flanken 4, Grund 10 mm, 8 mm tief)
    xa, xb = -XS + fw - 0.002, XS - fw + 0.002; zf = zl - 0.007; per = 0.058
    xs, zs = [], []; x = xa
    while x < xb - 1e-6:
        for dx, dz in ((0, 0), (0.040, 0), (0.044, -0.008), (0.054, -0.008)):
            if x + dx < xb: xs.append(x + dx); zs.append(zf + dz)
        x += per
    xs.append(xb); zs.append(zf)
    ys = np.linspace(YU + fw - 0.002, YT - fw + 0.002, 26 if dl else 2)
    Pp = np.array([[[x_, y_, z_] for x_, z_ in zip(xs, zs)] for y_ in ys])
    if dl: Pp = dellen(Pp, dl)
    UV = np.stack([Pp[..., 0] / 3.0, -Pp[..., 1] / 2.0], axis=-1)
    B.gitter(tb, Pp, UV, hint=np.array([0, 0, 1.0]))
    Pb = np.array([[[x_, y_, zl - 0.040] for x_ in np.linspace(xa, xb, 30 if dl else 2)] for y_ in ys])            # Rueckseite Blech (Raster)
    B.gitter(m["innen"], Pb, np.stack([Pb[..., 0] / 3.0, -Pb[..., 1] / 2.0], axis=-1), hint=np.array([0, 0, -1.0]))
    for xv in (-0.46, 0.46):                                                                          # Versteifungen innen
        bx(B, m["anthr"], xv - 0.02, xv + 0.02, YU + fw, YT - fw, zl - 0.07, zl - 0.045, ch=0.002)
    for yv in (0.62, 1.28):
        bx(B, m["anthr"], -XS + fw, XS - fw, yv - 0.02, yv + 0.02, zl - 0.07, zl - 0.045, ch=0.002)
    # Griff aussen: Rosette schwarz mit Schliesszylinder, Griff waagerecht
    yg = 1.02
    bx(B, m["griff"], -0.07, 0.07, yg - 0.022, yg + 0.022, zl, zl + 0.012, ch=0.005)
    B.tube(m["chrom"], (0.035, yg, zl + 0.012), (0.035, yg, zl + 0.016), 0.009, segs=14, col=False)
    bx(B, m["chrom"], 0.033, 0.037, yg - 0.005, yg + 0.005, zl + 0.016, zl + 0.0175, ch=0.0)
    bx(B, m["griff"], -0.06, 0.0, yg - 0.012, yg + 0.012, zl + 0.012, zl + 0.03, ch=0.005)
    # innen: Drehgriff + Riegelstangen zu den Seiten
    bx(B, m["griff"], -0.05, 0.05, yg - 0.05, yg + 0.05, zl - 0.085, zl - 0.07, ch=0.004)
    for s in (-1, 1):
        B.tube(m["zink"], (s * 0.05, yg, zl - 0.08), (s * (XS - 0.01), yg, zl - 0.08), 0.007, segs=8, col=False)
        for yy in (0.35, 1.6): bx(B, m["zink"], s * (XS - 0.06) - 0.015, s * (XS - 0.06) + 0.015, yy - 0.02, yy + 0.02, zl - 0.085, zl - 0.07, ch=0.001)
        # obere Rollen + Laschen fuer Hebel
        bx(B, m["zink"], s * (XS - 0.05), s * (XS - 0.002), YT - 0.05, YT - 0.002, zm - 0.012, zl - 0.04, ch=0.001)      # Rollenbock
        B.tube(m["zink"], (s * (XS - 0.03), YT - 0.015, zm), (s * 1.43, YT - 0.015, zm), 0.006, segs=8, col=False)
        B.tube(m["rolle"], (s * 1.425, YT - 0.015, zm), (s * 1.445, YT - 0.015, zm), 0.02, segs=14, col=False)
        bx(B, m["zink"], s * (XS - 0.004) - 0.004, s * (XS - 0.004) + 0.004, YT - CA - 0.06, YT - CA + 0.06, zm - 0.012, zl - 0.005, ch=0.001)   # Hebellasche
        B.tube(m["zink"], (s * (XS - 0.004), YT - CA, zm), (s * 1.42, YT - CA, zm), 0.007, segs=8, col=False)
    return B


def hebel(m):
    """Hebelarm lokal: Drehpunkt im Ursprung, Arm nach +z (Laenge RA), Flachstahl anthrazit mit Lageraugen."""
    B = Mesh()
    bx(B, m["anthr"], -0.005, 0.005, -0.02, 0.02, -0.02, RA + 0.02, ch=0.003)
    for z in (0.0, RA): B.tube(m["zink"], (-0.012, 0, z), (0.012, 0, z), 0.012, segs=12, col=False)
    return B


def baue_schwingtor(lage, zust, nm, out, extras):
    zc = LAGEN[lage]; rng = np.random.default_rng(zlib.crc32(repr(("sw", lage, zust)).encode())); st = ST[zust]
    m = mats(zust); M = Mesh(); zl = zc + 0.01; zm = zc - 0.056
    tb = torbild(zust, "schwingtor")
    zarge(M, m, zc, schwelle=True)
    F = np.array([YT - CA, zm - RA])
    Topen, _ = schwing_pose(zm, math.pi / 2); zend = Topen[1] - 0.08
    for s in (-1, 1):
        xs_ = s * 1.435
        schiene(M, m["anthr"], [(YT - 0.015, zc - 0.03), (YT - 0.015, zend)], xs_, s)
        bx(M, m["anthr"], xs_ - 0.012, xs_ + 0.012, YT - 0.05, HB - 0.002, zend - 0.01, zend + 0.02, ch=0.001)        # Abhaenger
        # Federpaket: Saeule (U-Profil) mit Zugfeder, Lagerbock fuer den Hebel
        xp = s * 1.468
        bx(M, m["anthr"], xp - 0.02, xp + 0.02, 0.0, F[0] + 0.07, F[1] - 0.035, F[1] + 0.035, ch=0.003, col=True)
        bx(M, m["zink"], xp - 0.025, xp + 0.025, 0.0, 0.008, F[1] - 0.07, F[1] + 0.07, ch=0.001)                      # Fussplatte
        feder(M, m["zink"], (s * 1.44, 0.18, F[1] + 0.05), (s * 1.44, F[0] - 0.12, F[1] + 0.05), r=0.014, windungen=26, rd=0.0026)
        M.tube(m["anthr"], (xp, F[0] + 0.06, F[1]), (xp, YT - 0.03, zend + 0.02), 0.01, segs=8, col=False)              # Strebe zur Schiene
        M.tube(m["zink"], (s * 1.415, F[0], F[1]), (s * 1.45, F[0], F[1]), 0.01, segs=10, col=False)                     # Lagerbolzen
    dl = []
    if st >= 1.0: dl += [(rng.uniform(-1.1, 1.1), rng.uniform(0.15, 1.2), rng.uniform(0.05, 0.1), rng.uniform(0.05, 0.1), rng.uniform(0.003, 0.007)) for _ in range(3)]
    if st >= 1.3:
        dl += [(rng.uniform(-0.6, 0.6), 0.62, 0.45, 0.11, min(0.02, 0.016 * st / 1.3)), (rng.uniform(-1.0, 1.0), 0.6, 0.12, 0.07, 0.01)]
        dl += [(rng.uniform(-1.2, 1.2), rng.uniform(0.1, 1.6), rng.uniform(0.04, 0.09), rng.uniform(0.04, 0.09), rng.uniform(0.004, 0.01)) for _ in range(int(3 * st))]
    Bl = blatt_schwing(m, zust, zl, zm, tb, rng, dl)
    Hs = {"hebel_l": hebel(m), "hebel_r": hebel(m)}
    def hebel_winkel(Q):
        v = Q - F; return math.atan2(-v[0], v[1])           # lokal (0,0,1) -> (0, -sin b, cos b)
    if zust == "zerstoert":
        verformen(Bl, lambda Q: np.stack([np.zeros(len(Q)), np.zeros(len(Q)),
                  -0.055 * np.clip((0.7 - Q[:, 1]) / 0.7, 0, 1) ** 1.5 * np.exp(-((Q[:, 0] + 0.45) / 0.55) ** 2)], axis=1))     # unten eingedrueckt
        phi = math.asin(min(0.24, max(0.03, min(0.47, zc + 0.2) - (zl + 0.03)) / (YT - YU))); T, Q = schwing_pose(zm, phi)
        Bl.xform(({}, 0), None, (0, -YT, -zm))
        R = rot_x(-phi) @ rot_z(math.radians(-2.4)); Bl.xform(({}, 0), R, (0.0, T[0], T[1])); P60.merge(M, Bl)
        b = hebel_winkel(Q)
        for n_, s in (("hebel_l", -1), ("hebel_r", 1)):
            H = Hs[n_]
            if s < 0: H.xform(({}, 0), rot_x(math.radians(100)), (s * 1.415, F[0], F[1]))                           # linker Hebel gebrochen, haengt
            else: H.xform(({}, 0), rot_x(b), (s * 1.415, F[0], F[1]))
            P60.merge(M, H)
        M.einpassen((-BW / 2, 0.0, -9.0), (BW / 2, HB, 0.5), rand=0.005)
        os.environ["LS_COLNAME"] = "-colonly"
        return write_glb(os.path.join(out, nm + ".glb"), nm, M, extras=dict(extras, funktion="statisch", clips=[],
                         zustand_info="linker Hebel gebrochen, Torblatt verkantet und einen Spalt aufgeschwungen, unten verbeult"))
    os.environ["LS_COLNAME"] = "-col"
    Bl.xform(({}, 0), None, (0, -YT, -zm))
    T_ = 3.0; ks = list(np.linspace(0, 1, 13)); ko, kc = [], []
    trb, qb, qh = [], [], []
    for k in ks:
        phi = math.pi / 2 * (1 - math.cos(math.pi * k)) / 2; T, Q = schwing_pose(zm, phi)
        trb.append((0.0, float(T[0]), float(T[1]))); qb.append((math.sin(-phi / 2), 0.0, 0.0, math.cos(-phi / 2)))
        b = hebel_winkel(Q); qh.append((math.sin(b / 2), 0.0, 0.0, math.cos(b / 2)))
    ko += [dict(node="blatt", path="translation", values=trb), dict(node="blatt", path="rotation", values=qb)]
    kc += [dict(node="blatt", path="translation", values=trb[::-1]), dict(node="blatt", path="rotation", values=qb[::-1])]
    for n_ in Hs:
        ko.append(dict(node=n_, path="rotation", values=qh)); kc.append(dict(node=n_, path="rotation", values=qh[::-1]))
    parts = {"blatt": Bl, **Hs}; pt = {"blatt": [0.0, YT, zm], "hebel_l": [-1.415, float(F[0]), float(F[1])], "hebel_r": [1.415, float(F[0]), float(F[1])]}
    anims = [dict(name="open", kanaele=ko, times=[k * T_ for k in ks]), dict(name="close", kanaele=kc, times=[k * T_ for k in ks])]
    Topen, _ = schwing_pose(zm, math.pi / 2)
    raus = round(max(0.0, Topen[1] + (YT - YU) - (zc + 0.5)), 3)
    return write_glb(os.path.join(out, nm + ".glb"), nm, M, parts=parts, part_t=pt, anims=anims,
                     extras=dict(extras, funktion="animiert", clips=["open", "close"], ruhelage="zu", dauer_s=T_, oeffnet="schwingen_nach_aussen",
                                 schwenkraum_m=round(Topen[1] + (YT - YU) - zc, 3), schwenkraum_aussen_m=raus, knoten_bewegt=["blatt", "hebel_l", "hebel_r"]))


# ---------------------------------------------------------------- Rahmen
def name(art, lage, zust, grund=False):
    base = "ls_block_garagentor_%s_3x2" % art
    if grund: return base
    return "%s_%s%s" % (base, lage, "" if zust == "heil" else "_" + zust)


def baue(art, lage, zust, out, grund=False):
    nm = name(art, lage, zust, grund); var = art.split("_")[-1] if "glas" in art else None
    alt = {"sektional": [3.0, 2.004, 2.2], "schwingtor": [3.0, 2.008, 1.78]}.get(art)
    extras = dict(block_masse=[3, 2, 3 if art.startswith("sektional") else 1], lage=lage, zustand=zust, variante=art, bauart="garagentor_%s" % art,
                  oeffnung_licht=[round(BW - 2 * ZW, 3), round(HB - ZS - (0.018 if art == "schwingtor" else 0.0), 3)],
                  braucht_strom=False, strom_fallback="keiner", verbrauch_w=0, **QUELLE)
    if alt: extras.update(remaster_von_alt=True, alt_masse_m=alt)
    else: extras.update(textur_quelle="cc0:alu_profil_anthrazit_pulverlack (Rahmen/Paneel getoent), Glas eigen (p60.glas_mat), Zarge/Schienen wie p62",
                        vorbild="Alu-Glas-Sektionaltor (Lord 17.12. 21:15, Fotos Ausstellungs-/Hallentor)")
    if art.startswith("sektional"):
        extras["hinweis_tiefe"] = "Laufschienen innen unter der Decke (wie alt T 2,20), Torblatt liegt offen waagerecht"
        return baue_sektional(lage, zust, nm, out, extras, var=var)
    return baue_schwingtor(lage, zust, nm, out, extras)


if __name__ == "__main__":
    os.makedirs(OUT, exist_ok=True)
    for a in _arg(2, ARTEN):
        for l in _arg(3, list(LAGEN)):
            for z in _arg(4, ZUSTAENDE):
                r = baue(a, l, z, OUT); print(r["name"], r["dreiecke"], round(r["bytes"] / 1e6, 2), "MB", flush=True)
        if not (len(sys.argv) > 3 and sys.argv[3]) and "glas" not in a:
            r = baue(a, "mitte", "heil", OUT, grund=True); print(r["name"])
