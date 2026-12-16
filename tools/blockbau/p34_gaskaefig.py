"""P34 Gasflaschen-Kaefig (Fluessiggas-Lager, Tankstelle/Raiffeisen/Brennstoffhandel) als eigener Block im Blockraster (Block-Bauer 2, 16.12.;
Planer TK-05 Gaskaefig 3x2, Lore 2.7 Landtank "Gasflaschen", Fuchs Brennstoffe, Raiffeisen; Master v19 Kap. 04c/04d, S23).
Freistehender Kaefig, belegt die ganze Zelltiefe (1 m) -> keine Einbaulagen. Rahmen 50x50-Rohr, Fuellung Doppelstabmatte bzw. Stabgitter,
Pultdach aus Trapezblech (Regen/Sonne), Bodenrost, Tuer(en) vorn mit Vorhaengeschloss-Lasche, Warnschilder (Fluessiggas / Rauchen verboten).
Funktion: Container + Anzeige (Knoten "anzeige_<n>" = Flaschenplaetze; Spiel zeigt eingelagerte Flaschen), Tuer animiert (Knoten "blatt"/"blatt-col",
bei 2-3 m zweiter Fluegel "blatt2"/"blatt2-col" im selben Clip), Clips open/close, Ruhelage zu. _zerstoert: Tuer abgerissen, statisch.
Fuellung: _voll = 11-kg-Flaschen (grau/rot, Pfand) als feste Geometrie, _leer = nur Plaetze.
Varianten: matte_verzinkt, matte_gruen, matte_anthrazit, stab_gelb, stab_rot. Groessen 1x2, 2x2, 3x2 (B x H, Tiefe 1).
IDs: ls_block_gaskaefig_<variante>_<w>x2_<voll|leer>[_zustand]
Aufruf: python p34_gaskaefig.py <ausgabe> [varianten] [groessen] [fuellung] [zustaende]"""
import os, sys, math, json
import numpy as np
from PIL import Image, ImageDraw, ImageFont
os.environ.setdefault("LS_COLNAME", "-col")
from glbbau import Mesh, write_glb, Mat
import phmat as PH

OUT = sys.argv[1] if len(sys.argv) > 1 else "/tmp/p34"
def _arg(i, alle): return sys.argv[i].split(",") if len(sys.argv) > i and sys.argv[i] else alle

GROESSEN = [1, 2, 3]
FUELLUNG = ["voll", "leer"]
ZUSTAENDE = ["heil", "verwittert", "beschaedigt", "zerstoert"]
VARIANTEN = {"matte_verzinkt": ("matte", None), "matte_gruen": ("matte", (40, 66, 46)), "matte_anthrazit": ("matte", (52, 56, 60)),
             "stab_gelb": ("stab", (196, 150, 28)), "stab_rot": ("stab", (150, 32, 28))}
H = 2.0; R5 = 0.025      # Rohr 50x50 halbe Breite
D0, D1 = -0.48, 0.48     # Tiefe innerhalb der Zelle
_font = None


def font(sz):
    for f in ("/usr/share/fonts/truetype/dejavu/DejaVuSans-Bold.ttf", "/usr/share/fonts/truetype/dejavu/DejaVuSans.ttf"):
        if os.path.exists(f): return ImageFont.truetype(f, sz)
    return ImageFont.load_default()


def schild_mat():
    """Warnschild 0,30 x 0,40 (Bildtextur selbst gezeichnet): Verbotszeichen Rauchen/offenes Feuer + Text Fluessiggas."""
    W, Hh = 384, 512; im = Image.new("RGB", (W, Hh), (236, 236, 230)); d = ImageDraw.Draw(im)
    cx, cy, r = W // 2, 170, 130
    d.ellipse((cx - 70, cy - 40, cx + 70, cy + 40), fill=None)
    d.rectangle((cx - 80, cy - 8, cx + 50, cy + 14), fill=(20, 20, 20)); d.rectangle((cx + 50, cy - 8, cx + 74, cy + 14), fill=(200, 120, 40))   # Zigarette
    for k in range(3): d.arc((cx - 110 + 12 * k, cy - 70 - 10 * k, cx - 60 + 12 * k, cy - 10 - 10 * k), 200, 340, fill=(30, 30, 30), width=6)    # Rauch
    d.ellipse((cx - r, cy - r, cx + r, cy + r), outline=(200, 26, 22), width=30)
    d.line((cx - r * 0.7, cy - r * 0.7, cx + r * 0.7, cy + r * 0.7), fill=(200, 26, 22), width=30)
    d.rectangle((0, 330, W, Hh), fill=(206, 30, 26))
    for i, (t, s) in enumerate((("FLÜSSIGGAS", 46), ("Rauchen, Feuer und", 26), ("offenes Licht verboten", 26))):
        f = font(s); tw = d.textlength(t, font=f); d.text(((W - tw) / 2, 342 + (0 if i == 0 else 60 + 34 * (i - 1))), t, fill=(250, 250, 250), font=f)
    im = im.filter(__import__("PIL.ImageFilter", fromlist=["x"]).GaussianBlur(0.6))
    nm = Image.new("RGB", (64, 64), (128, 128, 255)); orm = Image.new("RGB", (64, 64), (255, 150, 0))
    m = Mat("ls_gaskaefig_schild", "ls_gaskaefig_schild", custom=(PH._jpg(im, 512), PH._jpg(nm, 64), PH._jpg(orm, 64)), metal=1.0, rough=1.0, uv=1.0); m.noatlas = True
    return m


def mats(v, zust):
    verw = zust != "heil"; art, tint = VARIANTEN[v]; r = 0.2 if zust == "verwittert" else 0.38
    if tint is not None:
        lack = PH.mat("blue_metal_plate", 2.5, name="ls_gaskaefig_lack_%s%s" % (v, "_alt" if verw else ""), tint=tint, ruhig=0.6 if not verw else 0.2, n=512, metal=0.0,
                      rough_add=0.2, rost_von="rusty_metal_02" if verw else None, rost=r, rost_fein=4, rost_ton=0.6)
    else:
        lack = PH.mat("metal_plate_02", 2.0, name="ls_gaskaefig_zink%s" % ("_alt" if verw else ""), n=512, grau=0.85, ruhig=0.4 if not verw else 0.0, dunkel=1.0 if not verw else 0.85,
                      rost_von="rusty_metal_02" if verw else None, rost=r * 0.6, rost_fein=4, rost_ton=0.6)
    return dict(lack=lack, art=art,
                zink=PH.mat("metal_plate_02", 2.0, name="ls_gaskaefig_rost_boden%s" % ("_alt" if verw else ""), n=512, grau=0.85, dunkel=0.9 if not verw else 0.75),
                dach=PH.mat("container_side", 2.4, name="ls_gaskaefig_dach%s" % ("_alt" if verw else ""), n=512, tint=(150, 154, 156), metal=0.0, rough_add=0.15,
                            rost_von="rusty_metal_02" if verw else None, rost=r, rost_fein=3, rost_ton=0.6),
                fl_grau=PH.mat("blue_metal_plate", 2.5, name="ls_gasflasche_grau", tint=(112, 116, 114), ruhig=0.5, n=256, metal=0.0, rough_add=0.15),
                fl_rot=PH.mat("blue_metal_plate", 2.5, name="ls_gasflasche_rot", tint=(168, 36, 30), ruhig=0.5, n=256, metal=0.0, rough_add=0.15),
                messing=PH.farbe("ls_ventil_messing", (170, 136, 70), rough=0.35, metal=1.0),
                schloss=PH.farbe("ls_schloss_stahl", (120, 120, 116), rough=0.4, metal=1.0),
                schild=schild_mat())


def drehkoerper(M, mat, profil, c, segs=16):
    """Rotationskoerper um die senkrechte Achse durch c: profil [(r, y)] von unten nach oben (Gasflasche)."""
    cx, cy, cz = c; a = np.linspace(0, 2 * math.pi, segs + 1)
    P = [[(cx + r * math.cos(t), cy + y, cz + r * math.sin(t)) for t in a] for (r, y) in profil]
    L = np.cumsum([0] + [math.hypot(profil[i + 1][0] - profil[i][0], profil[i + 1][1] - profil[i][1]) for i in range(len(profil) - 1)])
    UV = [[(t / (2 * math.pi) * 2 * math.pi * 0.15 * mat.uv, -L[j] * mat.uv) for t in a] for j in range(len(profil))]
    M.gitter(mat, P, UV, hint=None)
    # Normalen nach aussen: gitter waehlt Richtung nach hint; Kontrolle ueber Mittelpunkt
    d = M.prims[mat]; n0 = len(d["P"]) - len(profil) * (segs + 1)
    Pn = np.array(d["P"][n0:]); Nn = np.array(d["N"][n0:]); rad = Pn - np.array([cx, 0, cz]) * np.array([1, 0, 1]); rad[:, 1] = 0
    if float(np.sum(Nn * rad)) < 0:
        d["N"][n0:] = [tuple(-np.array(n)) for n in Nn]
        I = d["I"]; k0 = len(I) - (len(profil) - 1) * segs * 6
        for k in range(k0, len(I), 3): I[k + 1], I[k + 2] = I[k + 2], I[k + 1]


def flasche(M, m, x, z, rot, schief=0.0):
    """11-kg-Propanflasche: Koerper D 0,30, Hoehe 0,59 mit Schutzkragen und Ventil."""
    mat = m["fl_rot"] if rot else m["fl_grau"]
    prof = [(0.0, 0.0), (0.13, 0.0), (0.15, 0.025), (0.15, 0.40), (0.135, 0.45), (0.09, 0.48), (0.04, 0.495), (0.0, 0.497)]
    mk = M.mark()
    drehkoerper(M, mat, prof, (0, 0, 0))
    drehkoerper(M, mat, [(0.11, 0.48), (0.105, 0.585), (0.095, 0.59), (0.1, 0.488)], (0, 0, 0), segs=14)    # Kragen (offen, beidseitig sichtbar ueber Normalen-Mittel)
    M.tube(m["messing"], (0, 0.49, 0), (0, 0.55, 0), 0.016, segs=8, col=False)
    M.tube(m["schloss"], (0, 0.53, 0), (0.045, 0.53, 0), 0.008, segs=6, col=False)
    R = np.eye(3)
    if schief:
        R = np.array([[math.cos(schief), -math.sin(schief), 0], [math.sin(schief), math.cos(schief), 0], [0, 0, 1]])
    M.xform(mk, R, (x, 0.04, z))


def gitterfeld(M, m, x0, x1, y0, y1, z, ebene, dz=lambda a, b: 0.0, schnitt=lambda a, b: False, fein=False):
    """Fuellung zwischen (x0..x1, y0..y1) in Ebene z ('x' = Feld laeuft in x, 'z' = Feld laeuft in z bei x = z-Wert)."""
    def P(u, y, off=0.0):
        return (u, y, z + off + dz(u, y)) if ebene == "x" else (z + off + dz(u, y), y, u)
    if m["art"] == "matte":
        n = max(1, int((x1 - x0) / 0.05)); ny = max(1, int((y1 - y0) / 0.1)) if fein else 1
        for k in range(n + 1):
            u = x0 + (x1 - x0) * k / n; ys = np.linspace(y0, y1, ny + 1)
            for j in range(ny):
                if schnitt(u, (ys[j] + ys[j + 1]) / 2): continue
                M.tube(m["lack"], P(u, ys[j]), P(u, ys[j + 1]), 0.0025, segs=5, caps=False, col=False)
        yy = y0 + 0.05
        while yy < y1 - 0.03:
            nx = max(1, int((x1 - x0) / 0.1)) if fein else 1; us = np.linspace(x0, x1, nx + 1)
            for s in (1, -1):
                for j in range(nx):
                    if schnitt((us[j] + us[j + 1]) / 2, yy): continue
                    M.tube(m["lack"], P(us[j], yy, s * 0.0055), P(us[j + 1], yy, s * 0.0055), 0.003, segs=5, caps=False, col=False)
            yy += 0.2
    else:                                  # Stabgitter: Vierkant 12 mm senkrecht alle 0,10, Flachstahl-Riegel oben/unten/mittig
        n = max(1, int((x1 - x0) / 0.10))
        for k in range(n + 1):
            u = x0 + (x1 - x0) * k / n
            if fein and schnitt(u, (y0 + y1) / 2): continue
            a, b = P(u, y0), P(u, y1)
            M.tube(m["lack"], a, b, 0.0075, segs=4, caps=False, col=False)
        for yy in (y0 + 0.04, (y0 + y1) / 2, y1 - 0.04):
            M.tube(m["lack"], P(x0, yy), P(x1, yy), 0.01, segs=4, caps=False, col=False)


def baue(v, w, fuell, zust, out):
    nm = "ls_block_gaskaefig_%s_%dx2_%s%s" % (v, w, fuell, "" if zust == "heil" else "_" + zust)
    rng = np.random.default_rng(w * 97 + len(v) * 13 + len(fuell) * 3 + len(zust))
    m = mats(v, zust); R = Mesh()
    xl, xr = -w / 2 + 0.02, w / 2 - 0.02
    yt_v, yt_h = 1.96, 2.0 - 0.005          # Pultdach: vorn 1,96, hinten 1,995
    # Bodenrahmen + Gitterrost (Flaschen stehen luftig, Bodenlueftung), Fuesse
    R.box(m["lack"], xl, xr, 0.0, 0.05, D0, D1, ch=0.003, col=True) if False else None
    for (a, b, c, e) in ((xl, xr, D0, D0 + 0.05), (xl, xr, D1 - 0.05, D1), (xl, xl + 0.05, D0, D1), (xr - 0.05, xr, D0, D1)):
        R.box(m["lack"], a, b, 0.0, 0.05, c, e, ch=0.003, col=False)
    k = 0
    while xl + 0.06 + k * 0.034 < xr - 0.05:
        xx = xl + 0.06 + k * 0.034; R.box(m["zink"], xx, xx + 0.004, 0.012, 0.042, D0 + 0.05, D1 - 0.05, ch=0.0, col=False); k += 1
    for zz in np.linspace(D0 + 0.12, D1 - 0.12, 4):
        R.box(m["zink"], xl + 0.05, xr - 0.05, 0.03, 0.04, zz - 0.0015, zz + 0.0015, ch=0.0, col=False)
    R.cols.append(("box", (xl, xr, 0.0, 0.045, D0, D1)))
    # Pfosten (Ecken + Zwischenpfosten je ~1 m), Riegel oben
    px = [xl + R5, xr - R5] + [xl + (xr - xl) * i / w for i in range(1, w)]
    def yt(z): return yt_v + (yt_h - yt_v) * (D1 - z) / (D1 - D0)
    ecken = (xl + R5, xr - R5)
    for x in px:
        for z in ((D0 + R5, D1 - R5) if x in ecken else (D0 + R5,)):           # vorn nur Eckpfosten: Tuerfluegel schlagen ohne Mittelpfosten an
            R.box(m["lack"], x - R5, x + R5, 0.0, yt(z), z - R5, z + R5, ch=0.003)
    for z in (D0 + R5, D1 - R5):
        R.box(m["lack"], xl, xr, yt(z) - 0.05, yt(z), z - R5, z + R5, ch=0.003, col=False)
    for x in (xl + R5, xr - R5):
        R.box(m["lack"], x - R5, x + R5, yt_v - 0.05, yt_v, D0 + R5, D1 - R5, ch=0.003, col=False)
    # Dach Trapezblech (Gefaelle nach vorn, 3 cm Ueberstand bleibt in der Zelle)
    z0d, z1d = D0 - 0.015, D1 + 0.015; nu = int((xr - xl + 0.03) / 0.2 * 8)
    xs = np.linspace(xl - 0.015, xr + 0.015, nu + 1)
    prof = lambda x: 0.018 if ((x / 0.2) % 1.0) < 0.35 else 0.0
    bulge = (lambda x, z: -0.12 * max(0.0, 1 - math.hypot((x - 0.1) / 0.6, (z) / 0.4)) ** 1.5) if zust == "zerstoert" else (lambda x, z: 0.0)
    for s, off in ((1, 0.0), (-1, -0.001)):
        P = [[(x, yt(z) + 0.003 + prof(x) + off + bulge(x, z), z) for x in xs] for z in (z0d, z1d)]
        UV = [[(x * m["dach"].uv, z * m["dach"].uv) for x in xs] for z in (z0d, z1d)]
        R.gitter(m["dach"], P, UV, hint=np.array([0, s * 1.0, 0]))
    R.cols.append(("box", (xl, xr, yt_v, yt_h + 0.02, D0, D1)))
    # Fuellungen: Rueckwand, Seiten, vorn feste Felder
    fy0, fy1 = 0.05, None
    dz = lambda a, b: 0.0; schn = lambda a, b: False
    if zust in ("beschaedigt", "zerstoert"):
        cx = rng.uniform(xl + 0.3, xr - 0.3); cy = rng.uniform(0.6, 1.1); tief = 0.07 if zust == "beschaedigt" else 0.14
        dz = lambda a, b: tief * max(0.0, 1 - math.hypot((a - cx) / 0.4, (b - cy) / 0.35)) ** 1.6      # Rueckwand nach innen gedrueckt
        schn = lambda a, b: math.hypot((a - cx) / 0.4, (b - cy) / 0.35) < 0.5 and ((a * 37.0 + b * 3.0) % 1.0) < 0.5
    for i in range(len(px) - 1):
        xa, xb = sorted(px)[i] + R5, sorted(px)[i + 1] - R5
        gitterfeld(R, m, xa, xb, fy0, yt(D0 + R5) - 0.05, D0 + R5, "x", dz=dz, schnitt=schn, fein=zust in ("beschaedigt", "zerstoert"))
    for x in (xl + R5, xr - R5):
        gitterfeld(R, m, D0 + 2 * R5, D1 - 2 * R5, fy0, yt_v - 0.05, x, "z")
    for x in px:
        R.cols.append(("box", (x - R5, x + R5, 0.0, H, D0, D1) if x in ecken else (x - R5, x + R5, 0.0, H, D0, D0 + 2 * R5)))
    R.cols.append(("box", (xl, xr, 0.0, H, D0, D0 + 0.06)))
    R.cols.append(("box", (xl, xl + 0.06, 0.0, H, D0, D1))); R.cols.append(("box", (xr - 0.06, xr, 0.0, H, D0, D1)))
    # Tueren vorn: 1 m -> ein Fluegel, 2 m -> zwei Fluegel, 3 m -> zwei Fluegel + festes Feld rechts
    sp = xr - xl - 4 * R5
    tb = sp if w == 1 else (sp / 2 if w == 2 else 0.96)        # Fluegelbreite (inkl. 3 cm Luft)
    fl = [("blatt", xl + R5 * 2, +1)] + ([("blatt2", xl + R5 * 2 + 2 * tb, -1)] if w >= 2 else [])
    if w == 3:
        xf = xl + 2 * R5 + 2 * tb + 0.01
        R.box(m["lack"], xf, xf + 0.05, 0.0, yt_v - 0.05, D1 - 2 * R5, D1, ch=0.003)                                   # Anschlagpfosten
        gitterfeld(R, m, xf + 0.05, xr - 2 * R5, fy0, yt_v - 0.05, D1 - R5, "x")
        R.cols.append(("box", (xf, xr, 0.0, H, D1 - 0.06, D1)))
    teile = {}; part_t = {}
    for (nmf, hx, sg) in fl:
        B = Mesh(); L = tb - 0.03
        x_ = lambda u: sg * u
        for (a, b, c, e) in ((0, L, 0.08, 0.13), (0, L, yt_v - 0.12, yt_v - 0.07), (0, 0.05, 0.08, yt_v - 0.07), (L - 0.05, L, 0.08, yt_v - 0.07)):
            B.box(m["lack"], min(x_(a), x_(b)), max(x_(a), x_(b)), c, e, -0.02, 0.02, ch=0.003, col=False)
        mk = B.mark(); gitterfeld(B, m, 0.05, L - 0.05, 0.13, yt_v - 0.12, 0.0, "x")
        if sg < 0: B.xform(mk, np.diag([-1.0, 1, 1]), (0, 0, 0))
        B.cols.append(("box", (min(0, sg * L), max(0, sg * L), 0.08, yt_v - 0.07, -0.025, 0.025)))
        for yb in (0.35, yt_v - 0.35):
            B.tube(m["schloss"], (0, yb, 0.0), (0, yb + 0.1, 0.0), 0.012, segs=8, col=False)
        if sg > 0 or w == 1:
            xs_ = sg * (L - 0.06)
            B.box(m["schloss"], xs_ - 0.02, xs_ + 0.02, 1.0, 1.08, 0.02, 0.026, ch=0.002, col=False)                          # Lasche
            B.tube(m["schloss"], (xs_, 0.98, 0.045), (xs_, 0.92, 0.045), 0.028, segs=10, col=False)                         # Vorhaengeschloss
            B.box(m["schild"], xs_ - 0.15 * sg - 0.15, xs_ - 0.15 * sg + 0.15, 1.25, 1.65, 0.027, 0.03, ch=0.0, col=False) if False else None
        teile[nmf] = B; part_t[nmf] = [hx, 0.0, D1 - R5]
    # Warnschild an der Tuer (Bildflaeche mit eigener UV) + zweites an der Seite
    def schild(M, cx_, cy_, z_, nrm):
        P = [[(cx_ - 0.15 * nrm, cy_ - 0.2, z_), (cx_ + 0.15 * nrm, cy_ - 0.2, z_)], [(cx_ - 0.15 * nrm, cy_ + 0.2, z_), (cx_ + 0.15 * nrm, cy_ + 0.2, z_)]]
        M.gitter(m["schild"], P, [[(0, 1), (1, 1)], [(0, 0), (1, 0)]], hint=np.array([0, 0, nrm * 1.0]))
    schild(teile["blatt"], 0.48, 1.45, 0.028, 1)
    # Flaschen
    anker = []
    nx = int((xr - xl - 0.1) / 0.32); zs = (D0 + 0.22, D0 + 0.56)
    for i in range(nx):
        for j, zz in enumerate(zs):
            x = xl + 0.08 + 0.16 + i * 0.32; anker.append((x, zz))
    if fuell == "voll" and zust != "zerstoert":
        for i, (x, zz) in enumerate(anker):
            if zust == "beschaedigt" and rng.random() < 0.35: continue
            flasche(R, m, x, zz, rot=rng.random() < 0.3, schief=0.0)
    elif fuell == "voll":
        for i in range(2): flasche(R, m, xl + 0.4 + i * 0.5, D0 + 0.3, rot=i == 1, schief=0.0)
    empties = [dict(name="anzeige_%d" % i, parent=nm, t=(round(x, 3), 0.04, round(zz, 3)), extras=dict(art="gasflasche_11kg")) for i, (x, zz) in enumerate(anker)]
    extras = dict(block_masse=[w, 2, 1], zustand=zust, variante=v, fuellung=fuell, lage="voll_zelle", funktion_art=["container", "anzeige"], plaetze=len(anker),
                  quellen=["Poly Haven CC0: blue_metal_plate, metal_plate_02, container_side, rusty_metal_02; Schild selbst gezeichnet"])
    if zust == "zerstoert":
        for (nmf, B) in teile.items():
            if nmf != "blatt": continue
            mk = ({}, 0); a = math.radians(rng.uniform(70, 85))
            Rx = np.array([[1, 0, 0], [0, math.cos(a), -math.sin(a)], [0, math.sin(a), math.cos(a)]])
            B.xform(mk, Rx, (part_t[nmf][0], 0.0, D1 + 0.02))
            lo = min(p[1] for d in B.prims.values() for p in d["P"]); B.xform(mk, None, (0, -lo, 0))
            for k_, d in B.prims.items():
                if k_ in R.prims:
                    o = len(R.prims[k_]["P"])
                    for key in ("P", "N", "T", "C", "S"): R.prims[k_].setdefault(key, []).extend(d.get(key, []))
                    R.prims[k_]["I"].extend([i + o for i in d["I"]])
                else: R.prims[k_] = d
        parts = {k: B for k, B in teile.items() if k != "blatt"}
        pt = {k: part_t[k] for k in parts}
        return write_glb(os.path.join(out, nm + ".glb"), nm, R, parts=parts or None, part_t=pt, empties=empties, extras=dict(extras, funktion="statisch", clips=[]))
    T = 1.2; ks = [0.0, 0.3, 0.7, 1.0]
    kan_o, kan_c = [], []
    for (nmf, hx, sg) in fl:
        ang = [sg * math.pi / 2 * 0.95 * (1 - math.cos(math.pi * k)) / 2 for k in ks]       # nach aussen (+z) auf
        q = [(0.0, math.sin(-a / 2), 0.0, math.cos(-a / 2)) for a in ang]
        kan_o.append(dict(node=nmf, path="rotation", values=q)); kan_c.append(dict(node=nmf, path="rotation", values=q[::-1]))
    anims = [dict(name="open", times=[k * T for k in ks], kanaele=kan_o), dict(name="close", times=[k * T for k in ks], kanaele=kan_c)]
    return write_glb(os.path.join(out, nm + ".glb"), nm, R, parts=teile, part_t=part_t, anims=anims, empties=empties,
                     extras=dict(extras, funktion="animiert", clips=["open", "close"], ruhelage="zu", dauer_s=T))


if __name__ == "__main__":
    vs = _arg(2, list(VARIANTEN)); gs = [int(g.split("x")[0]) for g in _arg(3, ["%dx2" % g for g in GROESSEN])]; fs = _arg(4, FUELLUNG); zs = _arg(5, ZUSTAENDE)
    log = []
    for v in vs:
        for w in gs:
            for f in fs:
                for z in zs:
                    r = baue(v, w, f, z, OUT); log.append(r)
                    print(r["name"], r["dreiecke"], "Dreiecke", round(r["bytes"] / 1e6, 2), "MB", flush=True)
    os.makedirs(OUT, exist_ok=True); json.dump(log, open(os.path.join(OUT, "p34_log.json"), "w"), indent=1)
