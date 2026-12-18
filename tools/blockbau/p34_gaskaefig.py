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
import os, sys, math, json, zlib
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


_ATLAS = {}
MARKEN = [("RABENGAS", "Propan"), ("KRÄHENAU GAS", "Propan"), ("FUCHS", "Flüssiggas"), ("RABENMARK", "Propan"), ("NORDGAS", "Butan/Propan"), ("LANDTANK", "Propan")]


def flaschen_atlas(stufe):
    """Atlas 4 x 2 Kacheln a 512 (oben grau, unten rot): jede Kachel eine eigene Flasche mit Marken-Aufkleber, Gefahrzeichen (Flamme, UN 1965),
    Pruefstempel/Tara, Kratzer, abgeplatzter Lack (blankes Metall), Rostfahnen am Fuss und unter dem Kragen. Grundlack = CC0-Scan (kachelbar).
    u = Umfang (0..1 je Kachel), v = Hoehe (oben = Kragen). stufe 1 = gebraucht (heil), 2 = verwittert/beschaedigt."""
    if stufe in _ATLAS: return _ATLAS[stufe]
    T = 512; A = Image.new("RGB", (4 * T, 2 * T)); N = Image.new("RGB", (4 * T, 2 * T)); O = Image.new("RGB", (4 * T, 2 * T))
    al, nm, arm = PH.lade("blue_metal_plate"); ra, _, _ = PH.lade("rusty_metal_02")
    lum = np.asarray(al.resize((T, T)), np.float32).mean(axis=2, keepdims=True); lum = lum / lum.mean()
    rost = np.asarray(ra.resize((T, T)), np.float32)
    nmr = nm.resize((T, T))
    rng = np.random.default_rng(1965 + stufe)
    for k in range(8):
        reihe, spalte = divmod(k, 4); farbe = np.array((92, 96, 95) if reihe == 0 else (150, 32, 26), np.float32)
        a = np.clip(lum * farbe * rng.uniform(0.9, 1.08), 0, 255)
        yy, xx = np.mgrid[0:T, 0:T].astype(np.float32)
        # Rost/Schmutz: Fuss (unten) und unter dem Kragen (oben), mit Laufspuren nach unten
        fuss = np.clip((yy - T * (0.86 - 0.05 * stufe)) / (T * 0.12), 0, 1)
        kragen = np.clip((T * (0.08 + 0.03 * stufe) - yy) / (T * 0.06), 0, 1)
        lauf = np.zeros((T, T), np.float32)
        for _ in range(int(6 * stufe)):
            x0 = rng.uniform(0, T); bw = rng.uniform(2, 7); y0 = rng.uniform(0.02, 0.15) * T; ln = rng.uniform(0.1, 0.45) * T
            lauf += np.exp(-((xx - x0) / bw) ** 2) * np.clip(1 - (yy - y0) / ln, 0, 1) * (yy > y0)
        maske = np.clip((fuss + kragen) * (0.35 + 0.25 * stufe) * (rost[..., 0:1].mean(axis=2) / 255 * 1.4) + lauf * 0.25 * stufe, 0, 1)[..., None]
        a = a * (1 - maske) + rost * 0.5 * maske        # dunkler Rost/Schmutz, kein Orange
        im = Image.fromarray(a.astype(np.uint8)); d = ImageDraw.Draw(im)
        o = Image.new("RGB", (T, T), (255, 140, 0)); do = ImageDraw.Draw(o)
        # Aufkleber (Marke) - Folie, glatter
        marke, gas = MARKEN[(k + stufe) % len(MARKEN)]
        lx0, ly0 = int(T * rng.uniform(0.08, 0.2)), int(T * 0.36); lx1, ly1 = lx0 + int(T * 0.42), ly0 + int(T * 0.26)
        grund = (238, 236, 226) if k % 3 else (250, 200, 40)
        d.rectangle((lx0, ly0, lx1, ly1), fill=grund); do.rectangle((lx0, ly0, lx1, ly1), fill=(255, 90, 0))
        d.rectangle((lx0, ly0, lx1, ly0 + 34), fill=(30, 60, 120) if reihe == 0 else (20, 20, 20))
        f = font(26); d.text((lx0 + 8, ly0 + 3), marke, fill=(250, 250, 250), font=f)
        d.text((lx0 + 8, ly0 + 44), gas + " 11 kg", fill=(20, 20, 20), font=font(24))
        d.text((lx0 + 8, ly0 + 76), "Nur aufrecht lagern", fill=(40, 40, 40), font=font(15))
        d.text((lx0 + 8, ly0 + 96), "Pfandflasche", fill=(40, 40, 40), font=font(15))
        # Gefahrzeichen Raute (Flamme, Gas 2.1), UN-Nr.
        gx, gy, gs = lx1 + 40, ly0 + 40, 34
        d.polygon([(gx, gy - gs), (gx + gs, gy), (gx, gy + gs), (gx - gs, gy)], fill=(214, 34, 28), outline=(20, 20, 20))
        d.polygon([(gx, gy - 18), (gx + 9, gy + 6), (gx, gy + 14), (gx - 9, gy + 6)], fill=(20, 20, 20))
        d.text((gx - 6, gy + 16), "2", fill=(20, 20, 20), font=font(12))
        d.text((gx - 30, gy + 44), "UN 1965", fill=(30, 30, 30), font=font(16))
        # Einschlag-Pruefstempel unter dem Kragen (Tara, Pruefdatum) - vertieft, nur leicht dunkler
        d.text((int(T * rng.uniform(0.5, 0.7)), int(T * 0.14)), "TARA 12,%d  %02d/%02d" % (rng.integers(1, 9), rng.integers(1, 12), rng.integers(4, 19)),
               fill=tuple(int(c * 0.7) for c in farbe), font=font(16))
        # Kratzer (hell) und Abplatzer (blankes Metall, metallisch)
        for _ in range(int(18 * stufe)):
            x0, y0 = rng.uniform(0, T), rng.uniform(0.1 * T, 0.95 * T); L = rng.uniform(5, 25); an = rng.uniform(-0.6, 0.6)
            d.line((x0, y0, x0 + L * math.cos(an), y0 + L * math.sin(an)), fill=tuple(int(min(255, c * 1.25 + 18)) for c in farbe), width=1)
        for _ in range(int(7 * stufe)):
            x0, y0 = rng.uniform(0, T), rng.uniform(0.15 * T, 0.97 * T); r_ = rng.uniform(2, 9)
            pts = [(x0 + r_ * rng.uniform(0.5, 1.3) * math.cos(t), y0 + r_ * rng.uniform(0.5, 1.3) * math.sin(t)) for t in np.linspace(0, 2 * math.pi, 9)]
            d.polygon(pts, fill=(150, 146, 140)); do.polygon(pts, fill=(255, 110, 255))
        # Aufkleber angerissen (Ecke fehlt) bei Stufe 2
        if stufe > 1 and rng.random() < 0.7:
            d.polygon([(lx1 - 50, ly1), (lx1, ly1), (lx1, ly1 - 40)], fill=tuple(int(c) for c in a[ly1 - 5, lx1 - 5]))
        A.paste(im, (spalte * T, reihe * T)); N.paste(nmr, (spalte * T, reihe * T)); O.paste(o, (spalte * T, reihe * T))
    m = Mat("ls_gasflasche_atlas_%d" % stufe, "ls_gasflasche_atlas_%d" % stufe, custom=(PH._jpg(A, 2048), PH._jpg(N, 1024, 88), PH._jpg(O, 1024)), metal=1.0, rough=1.0, uv=1.0)
    m.noatlas = True; _ATLAS[stufe] = m
    return m


def mats(v, zust):
    verw = zust != "heil"; art, tint = VARIANTEN[v]; r = 0.2 if zust == "verwittert" else 0.38
    if tint is not None:
        lack = PH.mat("blue_metal_plate", 2.5, name="ls_gaskaefig_lack_%s%s" % (v, "_alt" if verw else ""), tint=tint, ruhig=0.6 if not verw else 0.2, n=512, metal=0.0,
                      rough_add=0.2, rost_von="rusty_metal_02" if verw else None, rost=r, rost_fein=4, rost_ton=0.6)
    else:
        lack = PH.mat("stahl_verzinkt_rostadern", 1.0, name="ls_gaskaefig_zink%s" % ("_alt" if verw else ""), n=512, tint=(150, 152, 150), metal=1.0, ruhig=0.55 if not verw else 0.15, dunkel=1.0 if not verw else 0.85,
                      rost_von="rusty_metal_02" if verw else None, rost=r *  0.3, rost_fein=4, rost_ton=0.6)
    return dict(lack=lack, art=art,
                zink=PH.mat("metal_plate_02", 2.0, name="ls_gaskaefig_rost_boden%s" % ("_alt" if verw else ""), n=512, grau=0.85, dunkel=0.9 if not verw else 0.75),
                dach=PH.mat("container_side", 2.4, name="ls_gaskaefig_dach%s" % ("_alt" if verw else ""), n=512, tint=(150, 154, 156), metal=0.0, rough_add=0.15,
                            rost_von="rusty_metal_02" if verw else None, rost=r, rost_fein=3, rost_ton=0.6),
                fl_grau=PH.mat("blue_metal_plate", 2.5, name="ls_gasflasche_grau", tint=(112, 116, 114), ruhig=0.5, n=256, metal=0.0, rough_add=0.15),
                fl_rot=PH.mat("blue_metal_plate", 2.5, name="ls_gasflasche_rot", tint=(168, 36, 30), ruhig=0.5, n=256, metal=0.0, rough_add=0.15),
                messing=PH.farbe("ls_ventil_messing", (170, 136, 70), rough=0.35, metal=1.0),
                schloss=PH.farbe("ls_schloss_stahl", (120, 120, 116), rough=0.4, metal=1.0),
                schild=schild_mat(), atlas=flaschen_atlas(1 if zust == "heil" else 2))


def drehkoerper(M, mat, profil, c, segs=16, uvfun=None):
    """Rotationskoerper um die senkrechte Achse durch c: profil [(r, y)] von unten nach oben (Gasflasche)."""
    cx, cy, cz = c; a = np.linspace(0, 2 * math.pi, segs + 1)
    P = [[(cx + r * math.cos(t), cy + y, cz + r * math.sin(t)) for t in a] for (r, y) in profil]
    L = np.cumsum([0] + [math.hypot(profil[i + 1][0] - profil[i][0], profil[i + 1][1] - profil[i][1]) for i in range(len(profil) - 1)])
    UV = [[(uvfun(t / (2 * math.pi), profil[j][1]) if uvfun else (t / (2 * math.pi) * 2 * math.pi * 0.15 * mat.uv, -L[j] * mat.uv)) for t in a] for j in range(len(profil))]
    M.gitter(mat, P, UV, hint=None)
    # Normalen nach aussen: gitter waehlt Richtung nach hint; Kontrolle ueber Mittelpunkt
    d = M.prims[mat]; n0 = len(d["P"]) - len(profil) * (segs + 1)
    Pn = np.array(d["P"][n0:]); Nn = np.array(d["N"][n0:]); rad = Pn - np.array([cx, 0, cz]) * np.array([1, 0, 1]); rad[:, 1] = 0
    if float(np.sum(Nn * rad)) < 0:
        d["N"][n0:] = [tuple(-np.array(n)) for n in Nn]
        I = d["I"]; k0 = len(I) - (len(profil) - 1) * segs * 6
        for k in range(k0, len(I), 3): I[k + 1], I[k + 2] = I[k + 2], I[k + 1]


def flasche(M, m, x, z, rot, schief=0.0, kachel=0, yaw=0.0):
    """11-kg-Propanflasche: Koerper D 0,30, Hoehe 0,59 mit Schutzkragen und Ventil. Koerper traegt eine Atlas-Kachel (Aufkleber, Stempel,
    Gebrauchsspuren), jede Flasche eine andere Kachel und Drehung -> keine zwei gleich."""
    mat = m["fl_rot"] if rot else m["fl_grau"]
    prof = [(0.0, 0.0), (0.13, 0.0), (0.15, 0.025), (0.15, 0.40), (0.135, 0.45), (0.09, 0.48), (0.04, 0.495), (0.0, 0.497)]
    sp = kachel % 4; rh = 1 if rot else 0
    uvf = lambda u, y: ((sp + 0.002 + 0.996 * (1.0 - u)) / 4.0, (rh + 0.002 + 0.996 * (1.0 - min(y, 0.5) / 0.5)) / 2.0)
    mk = M.mark()
    drehkoerper(M, m["atlas"], prof, (0, 0, 0), segs=20, uvfun=uvf)
    drehkoerper(M, mat, [(0.11, 0.48), (0.105, 0.585), (0.095, 0.59), (0.1, 0.488)], (0, 0, 0), segs=14)    # Kragen (offen, beidseitig sichtbar ueber Normalen-Mittel)
    M.tube(m["messing"], (0, 0.49, 0), (0, 0.55, 0), 0.016, segs=8, col=False)
    M.tube(m["schloss"], (0, 0.53, 0), (0.045, 0.53, 0), 0.008, segs=6, col=False)
    R = np.array([[math.cos(yaw), 0, math.sin(yaw)], [0, 1, 0], [-math.sin(yaw), 0, math.cos(yaw)]])
    if schief:
        R = np.array([[math.cos(schief), -math.sin(schief), 0], [math.sin(schief), math.cos(schief), 0], [0, 0, 1]]) @ R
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
            flasche(R, m, x, zz, rot=rng.random() < 0.3, kachel=int(rng.integers(0, 4)) + i, yaw=rng.uniform(0, 2 * math.pi))
    elif fuell == "voll":
        for i in range(2): flasche(R, m, xl + 0.4 + i * 0.5, D0 + 0.3, rot=i == 1, kachel=i + 1, yaw=rng.uniform(0, 2 * math.pi))
    empties = [dict(name="anzeige_%d" % i, parent=nm, t=(round(x, 3), 0.04, round(zz, 3)), extras=dict(art="gasflasche_11kg")) for i, (x, zz) in enumerate(anker)]
    extras = dict(block_masse=[w, 2, 1], zustand=zust, variante=v, fuellung=fuell, lage="voll_zelle", funktion_art=["container", "anzeige"], plaetze=len(anker),
                  flaschen="11-kg-Flaschen mit Atlas 4x2 Kacheln (Aufkleber/Stempel/Gebrauchsspuren), je Flasche Kachel + Drehung zufaellig; fuer Anzeige-Plaetze ls_block_gasflasche_11kg_<grau|rot>_<1-4>[_verwittert] nehmen und frei drehen",
                  quellen=["Poly Haven CC0: blue_metal_plate, metal_plate_02, container_side, rusty_metal_02; Schild und Aufkleber selbst gezeichnet"])
    if zust == "zerstoert":
        for (nmf, B) in teile.items():
            if nmf != "blatt": continue
            # Fluegel aus den Baendern gerissen, nach innen gedrueckt: steht unten an der Front, lehnt oben an der Rueckwand (bleibt in der Zelle, BB1 16.12.)
            mk = ({}, 0); hb = max(p[1] for d in B.prims.values() for p in d["P"]) - min(p[1] for d in B.prims.values() for p in d["P"])
            a = -math.asin(min(0.95, (D1 - D0 - 0.16) / hb)); yaw = math.radians(rng.uniform(-6, 6))
            Rx = np.array([[1, 0, 0], [0, math.cos(a), -math.sin(a)], [0, math.sin(a), math.cos(a)]])
            Ry = np.array([[math.cos(yaw), 0, math.sin(yaw)], [0, 1, 0], [-math.sin(yaw), 0, math.cos(yaw)]])
            B.xform(mk, Ry @ Rx, (part_t[nmf][0], 0.0, D1 - 0.08))
            P_ = np.array([p for d in B.prims.values() for p in d["P"]])
            B.xform(mk, None, (min(0.0, w / 2 - 0.02 - P_[:, 0].max()) + max(0.0, -w / 2 + 0.02 - P_[:, 0].min()), -P_[:, 1].min(),
                               min(0.0, D1 - 0.02 - P_[:, 2].max()) + max(0.0, D0 + 0.02 - P_[:, 2].min())))
            for k_, d in B.prims.items():
                if k_ in R.prims:
                    o = len(R.prims[k_]["P"])
                    for key in ("P", "N", "T", "C", "S"): R.prims[k_].setdefault(key, []).extend(d.get(key, []))
                    R.prims[k_]["I"].extend([i + o for i in d["I"]])
                else: R.prims[k_] = d
        R.einpassen((-w / 2, -0.02, -0.5), (w / 2, 2.05, 0.5), rand=-0.012)                 # Beule/Fluegel bleiben in der Zelle (Vorabpruefung)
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


def baue_flasche(farbe, k, zust, out):
    """Einzelflasche (Requisit/Anzeige im Kaefig, Beute): ls_block_gasflasche_11kg_<grau|rot>_<k>[_verwittert]."""
    nm = "ls_block_gasflasche_11kg_%s_%d%s" % (farbe, k, "" if zust == "heil" else "_" + zust)
    m = mats("matte_verzinkt", zust); M = Mesh()
    flasche(M, m, 0.0, 0.0, rot=farbe == "rot", kachel=k - 1, yaw=0.0)
    info = None
    if zust in ("beschaedigt", "zerstoert"):     # Beule in der Wand (zur Flaschenachse gedrueckt), zerstoert tiefer + Flasche umgekippt
        rng = np.random.default_rng(zlib.crc32(repr((farbe, k, zust)).encode()))
        tief = 0.02 if zust == "beschaedigt" else 0.045; a0 = rng.uniform(0, 2 * math.pi); yc = rng.uniform(0.18, 0.4); rr = 0.11
        beulen = [(a0, yc, tief)] + ([(a0 + rng.uniform(2.0, 4.0), rng.uniform(0.3, 0.45), 0.03)] if zust == "zerstoert" else [])
        for (a0, yc, tief) in beulen:
          d0 = np.array([math.cos(a0), 0.0, math.sin(a0)])
          for d in M.prims.values():
            P = np.asarray(d["P"], float)
            if not len(P): continue
            rad = np.hypot(P[:, 0], P[:, 2]); dirn = np.stack([P[:, 0], np.zeros(len(P)), P[:, 2]], 1) / np.maximum(rad, 1e-6)[:, None]
            ang = np.arccos(np.clip(dirn @ d0, -1, 1)) * 0.15; dist = np.hypot(ang, P[:, 1] - yc)
            f = np.clip(1 - dist / rr, 0, 1) ** 2 * (rad > 0.1)
            d["P"] = [tuple(x) for x in P - dirn * (tief * f)[:, None]]
        info = "verbeult (%.0f mm)" % (beulen[0][2] * 1000)
        if zust == "zerstoert":
            info += ", zweite Beule (Lord-Regel 16.12.: steht weiter in der Zelle, nicht umgekippt)"
    M.auf_boden()
    lieg = False
    M.cols.append(("box", (-0.3, 0.3, 0.0, 0.3, -0.15, 0.15) if lieg else (-0.15, 0.15, 0.0, 0.59, -0.15, 0.15)))
    if lieg:     # liegend mittig ausrichten
        P_ = np.array([p for d in M.prims.values() for p in d["P"]]); mk = ({}, 0); M.xform(mk, None, (-(P_[:, 0].max() + P_[:, 0].min()) / 2, 0.0, 0.0))
    return write_glb(os.path.join(out, nm + ".glb"), nm, M, extras=dict(funktion="requisit", block_masse=[0.6, 0.3, 0.3] if lieg else [0.3, 0.59, 0.3], variante=farbe,
                     zustand=zust, **({"zustand_info": info} if info else {}),
                     hinweis="beliebig um y drehen; 4 Kacheln je Farbe = 8 verschiedene Flaschen je Zustand"))


if __name__ == "__main__":
    if len(sys.argv) > 2 and sys.argv[2] == "flaschen":
        for f in ("grau", "rot"):
            for k in range(1, 5):
                for z in ZUSTAENDE:
                    r = baue_flasche(f, k, z, OUT); print(r["name"], round(r["bytes"] / 1e6, 2), "MB")
        sys.exit(0)
    vs = _arg(2, list(VARIANTEN)); gs = [int(g.split("x")[0]) for g in _arg(3, ["%dx2" % g for g in GROESSEN])]; fs = _arg(4, FUELLUNG); zs = _arg(5, ZUSTAENDE)
    log = []
    for v in vs:
        for w in gs:
            for f in fs:
                for z in zs:
                    r = baue(v, w, f, z, OUT); log.append(r)
                    print(r["name"], r["dreiecke"], "Dreiecke", round(r["bytes"] / 1e6, 2), "MB", flush=True)
    os.makedirs(OUT, exist_ok=True); json.dump(log, open(os.path.join(OUT, "p34_log.json"), "w"), indent=1)
