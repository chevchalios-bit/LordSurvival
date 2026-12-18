"""P78 Remaster altes Feuerwehr-Hallentor 3x3 (alte ID ls_block_feuerwehr_hallentor_3x3), Block-Bauer 2, 18.12.;
Lord 16.12. 17:36 "alte Bloecke behalten, nur AAA auf 10"; Skill ls-block-remaster; Master v19 Kap. 04c/04d.
Vorlage alt_referenz/ls_block_feuerwehr_hallentor_3x3.jpg (Merkmale: block_katalog/tore_bb2/MERKMALE_feuerwehr_hallentor_3x3.md):
  beige Beton-Umfassung (Pfosten + Sturz) mit Stahlankern, weisses Schild "FEUERWEHR RABENMARK" auf dem Sturz; 4 rote Holz-
  Falttorfluegel aus senkrechten Brettern (Lack dunkelrot 90/36/37 im Spiel, gealtert), oben je ein Fenster mit Mittelsprosse,
  Querriegel unter den Fenstern, lange verzinkte Stangengriffe an den mittleren Fluegeln, Riegelbolzen unten, Faltbaender zwischen
  den Fluegeln; dunkle Schwelle.
Texturen: mat_rahmen_* (Original Fab/unbelegt) -> Brettbild eigen (Maserung aus CC0 old_planks_02, Lack auf Altton), Umfassung
  cc0:concrete_wall_006 (beige), Beschlaege cc0:stahl_verzinkt_rostadern.
Funktion: animiert, Falttor (je Seite 2 Fluegel, aussen am Rahmen, innen am Nachbarfluegel, Ende in Fuehrung), Clips open/close,
  Ruhelage zu, ohne Strom (von Hand).
Zustaende: heil (benutzt), verwittert (Lack ausgeblichen/abgeblaettert, graues Holz an Kanten, Laeufer, Schmutz), beschaedigt (eine
  Scheibe eingeschlagen, Bretter eingedrueckt, Kratzer), zerstoert (rechter Innenfluegel oben ausgerissen und verkantet, linke Seite
  halb gefaltet festgeklemmt, Scheiben raus) - alles bleibt in der Zelle (Lord 16.12. 14:07).
IDs: Grundform <id>, neue <id>_<lage>[_zustand]."""
import os, sys, math, json, zlib, io
import numpy as np
import phmat as PH
import p44_bunker_alt as A
from glbbau import Mesh, Mat, write_glb
from PIL import Image, ImageDraw, ImageFilter, ImageFont
from p77_jva_sicherheitstuer_alt import spiegeln, jp
import p46_stahltuer_alt as P46
import p60_holztuer_alt as P60

OUT = sys.argv[1] if len(sys.argv) > 1 else "/tmp/p78"
def _arg(i, alle): return sys.argv[i].split(",") if len(sys.argv) > i and sys.argv[i] else alle
ID = "ls_block_feuerwehr_hallentor_3x3"
LAGEN = {"mitte": 0.0, "vorn": 0.33, "hinten": -0.33}
ZUSTAENDE = ["heil", "verwittert", "beschaedigt", "zerstoert"]
ST = {"heil": 0, "verwittert": 1, "beschaedigt": 2, "zerstoert": 3}
B3, H3 = 3.0, 3.0
ZB, ZT, ZS = 0.12, 0.26, 0.15            # Pfostenbreite, Umfassungstiefe, Sturzhoehe
FT = 0.05
XL = -B3 / 2 + ZB                        # linke Bandachse
WL = (B3 - 2 * ZB - 0.012) / 4           # Fluegelbreite
Y0, Y1 = 0.025, H3 - ZS - 0.01
YW0, YW1 = 1.98, 2.78                     # Fenster (alt: fast bis unter den Sturz)
FONT = "/usr/share/fonts/truetype/dejavu/DejaVuSans-Bold.ttf"
TQ = ("fab-angeglichen:old_planks_02 (Original mat_rahmen_lack_feuerwehr unbelegt; Brettbild eigen, Lack auf Altton 90/36/37), "
      "cc0:concrete_wall_006 (Umfassung), cc0:stahl_verzinkt_rostadern (Beschlaege)")
_C = {}


def brettbild(st, k, seite):
    """Lackiertes Brettbild eines Fluegels (UV 0..1 ueber WL x (Y1-Y0)): 6 senkrechte Bretter mit Nut, Maserung aus old_planks_02,
    dunkelrot je Brett leicht anders, Schmutz unten, Griffspuren; verwittert ausgeblichen, Lack an Kanten/Nuten ab (graues Holz),
    Laeufer von Bolzen und Baendern."""
    key = ("bb", st, k, seite)
    if key in _C: return _C[key]
    W, H = 512, 2048; v = min(st, 2); hl = Y1 - Y0
    rng = np.random.default_rng(zlib.crc32(repr(key).encode()))
    def r(cy, cx, mode=Image.BICUBIC):
        return np.asarray(Image.fromarray((rng.random((cy, cx)) * 255).astype(np.uint8)).resize((W, H), mode), np.float32) / 255
    xs = np.arange(W)[None, :] / W * WL; ys = (1 - np.arange(H)[:, None] / H) * hl
    scan = Image.open(os.path.join(PH.ROOT, "old_planks_02_diff_2k.jpg")).convert("L")
    ox = int(rng.integers(0, 1024)); scan = scan.crop((ox, 0, ox + 512, 2048)) if scan.size[0] >= ox + 512 else scan.resize((512, 2048))
    g = np.asarray(scan.transpose(Image.ROTATE_90).resize((W, H)) if False else scan.resize((W, H)), np.float32)
    g = (g - g.mean()) / max(g.std(), 1e-3)
    streif = r(48, W // 3, Image.BILINEAR)                                               # Faserstreifen laengs
    nb = 6; bb = WL / nb; bi = np.minimum((xs / bb).astype(int), nb - 1)
    bt = rng.uniform(-0.07, 0.07, nb)[bi]                                                  # Brett-Ton
    base = np.array(((122, 37, 36), (118, 50, 46), (114, 48, 44))[v], np.float32)          # gemessen gegen Altbild (Tafel 90/38/38)
    col = base[None, None] * (1 + bt + 0.05 * g + 0.06 * (streif - 0.5) + 0.12 * (r(10, 3) - 0.5))[..., None]
    nut = np.exp(-(((xs % bb) - 0.0) / 0.0025) ** 2) + np.exp(-(((xs % bb) - bb) / 0.0025) ** 2)
    col *= (1 - 0.55 * np.clip(nut, 0, 1))[..., None]
    # Querriegel-Schatten unter dem Fenster und Sockelbrett sind Geometrie; hier Schmutz unten + Griff-/Bolzenspuren
    unten = np.clip((0.45 - ys) / 0.45, 0, 1) ** 1.5 * (0.5 + 0.5 * r(16, 12)) * (0.5 + 0.25 * v)
    col = col * (1 - unten[..., None] * 0.45) + np.array((62, 46, 36), np.float32) * unten[..., None] * 0.45
    schleier = np.clip(r(14, 5) * 0.7 + r(60, 20) * 0.3 - (0.52 - 0.08 * v), 0, 1) * 1.8
    col = col * (1 - np.clip(schleier, 0, 1)[..., None] * 0.42)                              # dunkle Wischwolken (dunkler als Grund)
    holz = np.array((96, 88, 76), np.float32) * (1 + 0.15 * g)[..., None]                  # graues Altholz unter dem Lack
    ab = np.zeros((H, W), np.float32)
    if v:
        zone = np.clip((0.55 - ys) / 0.25, 0, 1)                                          # Bodenzone
        band = sum(np.exp(-((ys - yb) / 0.07) ** 2) for yb in (0.35, 1.45, 2.55)) * np.exp(-xs / 0.14)
        kante = np.exp(-np.minimum(xs, WL - xs) / 0.008) + np.exp(-ys / 0.02) + 0.9 * np.clip(nut, 0, 1) * zone + band
        cl = np.clip(r(40, 8) * 1.4 - 0.45, 0, 1) * 1.6                                     # nur in Nestern
        ab = np.clip(np.clip(kante + zone * 0.8, 0, 1.5) * cl * (r(260, 50) * 1.4 - 0.35) * (1.6 + 0.6 * (v - 1)), 0, 1)
        bleich = 0.12 + 0.08 * (v - 1)
        col = col * (1 - bleich) + np.array((170, 120, 110), np.float32) * bleich
    col = col * (1 - ab[..., None]) + holz * ab[..., None]
    img = Image.fromarray(np.clip(col, 0, 255).astype(np.uint8)).convert("RGBA")
    lay = Image.new("RGBA", (W, H), (0, 0, 0, 0)); d = ImageDraw.Draw(lay)
    for (bx, by) in ([(0.06, 0.14), (WL - 0.06, 0.14), (0.03, 0.6), (0.03, 1.9)] + ([(WL - 0.07, 1.4)] if k in (1, 2) else [])):
        for _ in range(1 + v):
            x0 = (bx + rng.uniform(-0.012, 0.012)) / WL * W; y0 = (1 - by / hl) * H; L = rng.uniform(0.08, 0.25) * (0.6 + 0.6 * v) / hl * H
            for j in range(12):
                t = j / 12; t1 = (j + 1) / 12
                d.line([(x0 + 1.5 * math.sin(t * 6), y0 + L * t), (x0 + 1.5 * math.sin(t1 * 6), y0 + L * t1)], fill=(70, 40, 28, int(150 * (1 - t) * (0.5 + 0.5 * v))), width=max(1, int(5 * (1 - t) + 1)))
    for _ in range(30 + 30 * v):                                                          # Kratzer (heller)
        x, y = rng.uniform(0, W), rng.uniform(H * 0.4, H); L = rng.uniform(8, 40); w = rng.uniform(-0.6, 0.6) + math.pi / 2 * (rng.random() < 0.3)
        d.line([(x, y), (x + L * math.cos(w), y + L * math.sin(w))], fill=(190, 150, 130, int(rng.uniform(40, 110))), width=1)
    img = Image.alpha_composite(img, lay.filter(ImageFilter.GaussianBlur(0.8))).convert("RGB")
    hoehe = 0.08 * g - 1.0 * np.clip(nut, 0, 1) - 0.25 * ab + 0.04 * streif
    gy, gx = np.gradient(hoehe * 2.0)
    nrm = np.dstack([-gx, gy, np.ones_like(gx)]); nrm /= np.linalg.norm(nrm, axis=2, keepdims=True)
    nm = Image.fromarray(((nrm * 0.5 + 0.5) * 255).astype(np.uint8))
    rough = np.clip(0.26 + 0.08 * (streif - 0.5) + 0.45 * ab + 0.12 * schleier + 0.12 * v, 0, 1)   # Lack glaenzend (alt: Glanzstreifen)
    orm = Image.fromarray(np.dstack([np.full((H, W), 255, np.uint8), (rough * 255).astype(np.uint8), np.zeros((H, W), np.uint8)])).resize((256, 1024))
    m = Mat("ls_fwt_brett_%s_%d_%d" % (seite, st, k), "x", custom=(jp(img), jp(nm.resize((256, 1024))), jp(orm)), metal=1.0, rough=1.0, uv=1.0)
    m.noatlas = True; _C[key] = m
    return m


def schild_mat():
    if "schild" in _C: return _C["schild"]
    W, H = 1024, 96; im = Image.new("RGB", (W, H), (196, 192, 184)); d = ImageDraw.Draw(im)
    d.rectangle((3, 3, W - 4, H - 4), outline=(150, 40, 36), width=4)
    d.text((W / 2, H / 2 + 2), "FEUERWEHR RABENMARK", font=ImageFont.truetype(FONT, 62), fill=(168, 38, 34), anchor="mm")
    a = np.asarray(im, np.float32); rng = np.random.default_rng(3)
    n = np.asarray(Image.fromarray((rng.random((8, 80)) * 255).astype(np.uint8)).resize((W, H), Image.BICUBIC), np.float32) / 255
    a *= (1 - 0.18 * n * np.linspace(0.3, 1, H)[:, None])[..., None]
    m = Mat("ls_fwt_schild", "x", custom=(jp(Image.fromarray(np.clip(a, 0, 255).astype(np.uint8)), 90), jp(Image.new("RGB", (8, 8), (128, 128, 255))),
            jp(Image.new("RGB", (8, 8), (255, 150, 0)))), metal=1.0, rough=1.0, uv=1.0)
    m.fit = True; m.noatlas = True; _C["schild"] = m
    return m


def mats(st):
    v = st > 0
    return dict(
        beton=PH.mat("concrete_wall_006", 2.0, name="ls_fwt_umfassung_%d" % min(st, 1), n=1024, metal=0.0, tint=(176, 164, 136), dunkel=(0.95, 0.85)[min(st, 1)]),
        kante=PH.farbe("ls_fwt_kante_%d" % min(st, 1), ((104, 34, 32), (112, 64, 58))[min(st, 1)], rough=0.7),
        rahmen=PH.farbe("ls_fwt_sprosse_%d" % min(st, 1), ((118, 38, 36), (124, 66, 60))[min(st, 1)], rough=0.6),
        zink=PH.mat("stahl_verzinkt_rostadern", 1.0, name="ls_fwt_zink_%d" % min(st, 1), tint=(150, 152, 150), n=512, metal=1.0,
                    **(dict(rost_von="rusty_metal_02", rost=0.3, rost_fein=2, rost_ton=0.5, rost_farbe=(0.32, 0.22, 0.17)) if v else {})),
        glas=PH.farbe("ls_fwt_glas_%d" % min(st, 1), ((70, 78, 90), (84, 88, 90))[min(st, 1)], rough=(0.1, 0.3)[min(st, 1)], metal=0.0),
        schwelle=PH.mat("concrete_wall_006", 2.0, name="ls_fwt_schwelle", n=512, metal=0.0, tint=(110, 112, 118), dunkel=0.7),
        dichtung=PH.farbe("ls_fwt_dichtung", (24, 24, 24), rough=0.85),
        niet=PH.farbe("ls_fwt_schraube", (92, 94, 96), rough=0.5, metal=0.7),
        schild=schild_mat())


def flaeche(B, mat, xa, xb, ya, yb, z, n, hint):
    gx = np.linspace(xa, xb, max(2, int((xb - xa) / 0.1) + 2)); gy = np.linspace(ya, yb, max(2, int((yb - ya) / 0.1) + 2))
    P_ = [[(x, y, z) for x in gx] for y in gy]
    U_ = [[((x if n > 0 else WL - x) / WL, 1 - (y - Y0) / (Y1 - Y0)) for x in gx] for y in gy]
    B.gitter(mat, P_, U_, hint=np.array([0, 0, float(n)]))


def fluegel(m, st, k, rng):
    """Fluegel k (0..3, links nach rechts) lokal: x 0..WL ab Bandkante, z 0 = Blattmitte. Rechts (k>=2) wird danach gespiegelt."""
    B = Mesh(); zv = FT / 2
    mv, mh = brettbild(st, k, "vorn"), brettbild(st, k, "hinten")
    st_, sp = 0.07, 0.025                                                                   # Fensterholm, Sprosse
    xm = WL / 2
    for n, mat, z in ((1, mv, zv), (-1, mh, -zv)):
        flaeche(B, mat, 0, WL, Y0, YW0, z, n, n); flaeche(B, mat, 0, WL, YW1, Y1, z, n, n)
        flaeche(B, mat, 0, st_, YW0, YW1, z, n, n); flaeche(B, mat, WL - st_, WL, YW0, YW1, z, n, n); flaeche(B, mat, xm - sp, xm + sp, YW0, YW1, z, n, n)
    for (a, b, c, d) in ((0, WL, Y0, Y0 + 0.004), (0, WL, Y1 - 0.004, Y1), (0, 0.004, Y0, Y1), (WL - 0.004, WL, Y0, Y1)):     # Kanten
        B.box(m["kante"], a, b, c, d, -zv, zv, ch=0.0, col=False)
    for (a, b) in ((st_, xm - sp), (xm + sp, WL - st_)):                                  # Fensterlaibungen
        for (c, d) in ((YW0, YW0 + 0.003), (YW1 - 0.003, YW1)): B.box(m["kante"], a, b, c, d, -zv + 0.001, zv - 0.001, ch=0.0, col=False)
        for x in (a, b - 0.003): B.box(m["kante"], x, x + 0.003, YW0, YW1, -zv + 0.001, zv - 0.001, ch=0.0, col=False)
        zs_ = ZUSTAENDE[st] if ((st == 2 and k == 1 and a < xm) or (st == 3 and k in (1, 2))) else ("verwittert" if st else "heil")
        P60.scheibe(B, P60.glas_mat(zs_, web=(k == 0 and a < xm), frei=True), a, b, YW0, YW1, 0.0, zs_, rng)
        for sz in (1, -1):                                                                  # Kittleiste/Fensterrahmen innen
            for (c, d) in ((YW0, YW0 + 0.022), (YW1 - 0.022, YW1)): B.box(m["rahmen"], a, b, c, d, sz * 0.004, sz * 0.016, ch=0.002, col=False)
            for x in (a, b - 0.022): B.box(m["rahmen"], x, x + 0.022, YW0, YW1, sz * 0.004, sz * 0.016, ch=0.002, col=False)
    for sz in (1, -1):                                                                      # Querriegel unter dem Fenster + Sockelbrett
        for (c, d) in ((YW0 - 0.1, YW0), (Y0, Y0 + 0.16)):
            B.box(m["rahmen"], 0.004, WL - 0.004, c, d, sz * zv, sz * (zv + 0.018), ch=0.004, col=False)
    # Faltbaender (an der Bandkante dieses Fluegels), Riegelbolzen unten, Stangengriff an den mittleren Fluegeln
    for y in (0.35, 1.45, 2.55):
        for sz in (1, -1):
            if st == 3 and k == 2 and y > 2:                                                 # Faltband oben ausgerissen: Lappen verbogen, Holz gesplittert
                mk = B.mark(); B.box(m["zink"], 0.0, 0.11, -0.03, 0.03, *((0.0, 0.006) if sz > 0 else (-0.006, 0.0)), ch=0.002, col=False)
                w_ = sz * math.radians(-35); R = np.array([[math.cos(w_), 0, math.sin(w_)], [0, 1, 0], [-math.sin(w_), 0, math.cos(w_)]])
                B.xform(mk, R, (0.0, y, sz * zv))
                continue
            B.box(m["zink"], 0.0, 0.11, y - 0.03, y + 0.03, sz * zv, sz * (zv + 0.006), ch=0.002, col=False)
            for x in (0.03, 0.08): A.kalotte(B, m["niet"], x, y, sz * (zv + 0.006), 0.006, sz)
    if k in (0, 3):
        B.box(m["zink"], 0.05, 0.1, 0.06, 0.3, zv + 0.018, zv + 0.03, ch=0.003, col=False)
        B.tube(m["zink"], (0.075, 0.07, zv + 0.034), (0.075, 0.3, zv + 0.034), 0.009, segs=8, caps=True, col=False)
    if k in (1, 2):                                                                         # kurze Buegelgriffe (~40 cm) dicht an der Mittelfuge
        xg = WL - 0.045
        for y in (1.12, 1.52): B.tube(m["zink"], (xg, y, zv), (xg, y, zv + 0.055), 0.009, segs=8, caps=True, col=False)
        B.tube(m["zink"], (xg, 1.1, zv + 0.055), (xg, 1.54, zv + 0.055), 0.012, segs=10, caps=True, col=False)
        for sz in (1, -1): B.box(m["zink"], xg - 0.02, xg + 0.02, 1.08, 1.13, sz * zv, sz * (zv + 0.004), ch=0.001, col=False); B.box(m["zink"], xg - 0.02, xg + 0.02, 1.51, 1.56, sz * zv, sz * (zv + 0.004), ch=0.001, col=False)
    if k == 1: B.box(m["rahmen"], WL - 0.012, WL + 0.03, Y0 + 0.01, Y1 - 0.005, zv, zv + 0.012, ch=0.003, col=False)          # Schlagleiste vorn (deckt die Mittelfuge)
    if k == 2: B.box(m["rahmen"], WL - 0.012, WL + 0.03, Y0 + 0.01, Y1 - 0.005, -zv - 0.012, -zv, ch=0.003, col=False)        # Schlagleiste hinten
    if st >= 2 and k in (1, 2):
        P46.knick(B, WL, 0.07 if st == 2 else 0.06, rng)
    B.cols.append(("box", (0.0, WL, Y0, Y1, -zv, zv)))
    return B


def umfassung(M, m, zf, st):
    zv, zh = zf + ZT / 2, zf - ZT / 2
    for x0, x1 in ((-B3 / 2, -B3 / 2 + ZB), (B3 / 2 - ZB, B3 / 2)):
        M.box(m["beton"], x0, x1, 0.0, H3, zh, zv, ch=0.012)
    M.box(m["beton"], -B3 / 2 + ZB, B3 / 2 - ZB, H3 - ZS, H3, zh, zv, ch=0.012)
    M.box(m["schwelle"], -B3 / 2 + ZB, B3 / 2 - ZB, 0.0, 0.02, zh, zv, ch=0.004)
    M.box(m["dichtung"], -B3 / 2 + ZB, B3 / 2 - ZB, H3 - ZS - 0.012, H3 - ZS, zf - FT / 2 - 0.02, zf - FT / 2, ch=0.0, col=False)
    M.box(m["schild"], -0.55, 0.55, H3 - ZS + 0.035, H3 - 0.035, zv + 0.001, zv + 0.004, ch=0.0, col=False)
    for x in (-0.53, 0.53):
        for sz in (1,): A.kalotte(M, m["niet"], x, H3 - ZS / 2, zv + 0.004, 0.005, 1)
    for x in (-B3 / 2 + ZB / 2, B3 / 2 - ZB / 2):                                         # Stahlanker an den Pfosten
        for y in (0.45, 1.5, 2.55):
            for sz in (1, -1):
                z = zv if sz > 0 else zh
                M.box(m["zink"], x - 0.025, x + 0.025, y - 0.04, y + 0.04, min(z, z + sz * 0.006), max(z, z + sz * 0.006), ch=0.002, col=False)
                A.kalotte(M, m["niet"], x, y, z + sz * 0.006, 0.007, sz)
    for xb in (XL, -XL):                                                                   # Laufschiene oben + Fuehrung
        pass
    M.box(m["zink"], -B3 / 2 + ZB, B3 / 2 - ZB, H3 - ZS - 0.03, H3 - ZS - 0.012, zf - FT / 2 - 0.05, zf - FT / 2 - 0.02, ch=0.003, col=False)


def baue(lage, zust, out, grund=False):
    zf = LAGEN[lage]; st = ST[zust]
    nm = ID if grund else "%s_%s%s" % (ID, lage, "" if zust == "heil" else "_" + zust)
    rng = np.random.default_rng(zlib.crc32(repr(("p78", lage, zust)).encode()))
    m = mats(st); M = Mesh(); umfassung(M, m, zf, st)
    F = [fluegel(m, st, k, rng) for k in range(4)]
    for k in (2, 3): spiegeln(F[k])
    sg = -1 if lage != "hinten" else 1                                                      # nach innen (-z) falten, hinten nach vorn
    xr = -XL
    def Ry(a): return np.array([[math.cos(a), 0, math.sin(a)], [0, 1, 0], [-math.sin(a), 0, math.cos(a)]])
    def lagen(a):
        """Posen der 4 Fluegel fuer Faltwinkel a: (Drehwinkel, Ursprung)"""
        b = sg * a
        e0 = np.array([XL, 0, zf]) + Ry(b) @ np.array([WL, 0, 0])
        e3 = np.array([xr, 0, zf]) + Ry(-b) @ np.array([-WL, 0, 0])
        return [(b, np.array([XL, 0, zf])), (-b, e0), (b, e3), (-b, np.array([xr, 0, zf]))]     # k0 aussen links, k1 innen links, k2 innen rechts, k3 aussen rechts
    extras = dict(block_masse=[3, 3, 1], lage=lage, zustand=zust, variante="feuerwehr", bauart="falttor_3x3", remaster_von_alt=True,
                  alt_masse_m=[3.0, 3.0, 0.36], oeffnung_licht=[round(B3 - 2 * ZB - 0.02, 3), round(Y1 - 0.02, 3)], oeffnet="falten",
                  braucht_strom=False, verbrauch_w=0, strom_fallback="keiner", textur_quelle=TQ,
                  quellen=["Poly Haven CC0 old_planks_02, concrete_wall_006, rusty_metal_02; CC0 stahl_verzinkt_rostadern (aus alten GLBs)"])
    if st == 3:       # links halb gefaltet festgeklemmt, rechter Innenfluegel oben ausgerissen und verkantet, rechter Aussenfluegel schief
        pose = lagen(math.radians(28))
        for k in (0, 1):
            a, t = pose[k]; F[k].xform(({}, 0), Ry(a), t)
        F[3].xform(({}, 0), Ry(-sg * math.radians(6)), (xr, 0, zf))
        e = np.array([xr, 0, zf]) + Ry(-sg * math.radians(6)) @ np.array([-WL, 0, 0])
        w = math.radians(3.0); Rz = np.array([[math.cos(w), -math.sin(w), 0], [math.sin(w), math.cos(w), 0], [0, 0, 1.0]])
        F[2].xform(({}, 0), Ry(sg * math.radians(22)) @ Rz, (e[0], -0.015, e[2]))      # innen rechts: oberes Band ausgerissen, sackt zur Mitte
        for f in F: P46.merge(M, f)
        M.einpassen((-1.5, 0.0, -0.5), (1.5, 3.0, 0.5), rand=0.01)
        os.environ["LS_COLNAME"] = "-colonly"
        return write_glb(os.path.join(out, nm + ".glb"), nm, M, extras=dict(extras, funktion="statisch", clips=[],
                         zustand_info="linke Seite halb gefaltet festgeklemmt, rechter Innenfluegel oben ausgerissen und verkantet, Scheiben raus"))
    os.environ["LS_COLNAME"] = "-col"
    T = 2.4; ks = np.linspace(0, 1, 7); amax = math.radians(82)
    names = ["blatt", "blatt2", "blatt3", "blatt4"]
    kan_o = [];  kan_c = []
    for i, nmk in enumerate(names):
        rot = []; tr = []
        for kk in ks:
            a = amax * (1 - math.cos(math.pi * kk)) / 2
            ang, t = lagen(a)[i]; rot.append((0.0, math.sin(ang / 2), 0.0, math.cos(ang / 2))); tr.append(tuple(float(x) for x in t))
        kan_o += [dict(node=nmk, path="rotation", values=rot), dict(node=nmk, path="translation", values=tr)]
        kan_c += [dict(node=nmk, path="rotation", values=rot[::-1]), dict(node=nmk, path="translation", values=tr[::-1])]
    anims = [dict(name="open", kanaele=kan_o, times=[float(k * T) for k in ks]), dict(name="close", kanaele=kan_c, times=[float(k * T) for k in ks])]
    p0 = lagen(0.0)
    return write_glb(os.path.join(out, nm + ".glb"), nm, M, parts=dict(zip(names, F)), part_t={n_: [float(x) for x in p0[i][1]] for i, n_ in enumerate(names)},
                     anims=anims, extras=dict(extras, funktion="animiert", clips=["open", "close"], ruhelage="zu", dauer_s=T))


if __name__ == "__main__":
    os.makedirs(OUT, exist_ok=True); log = []
    for l in _arg(2, list(LAGEN)):
        for z in _arg(3, ZUSTAENDE):
            r = baue(l, z, OUT); log.append(r); print(r["name"], r["dreiecke"], round(r["bytes"] / 1e6, 2), "MB", flush=True)
    log.append(baue("mitte", "heil", OUT, grund=True)); print(ID)
    json.dump(log, open(os.path.join(OUT, "p78_log.json"), "w"), indent=1)
