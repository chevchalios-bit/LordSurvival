"""P64 Remaster Schiebetor Werkstatt 3x3 (alte ID ls_block_schiebetor_werkstatt_3x3, Block-Bauer 2, 17.12.; Master v19 Kap. 04d).
Look des alten Blocks (Lord 16.12. 17:36): Torblatt 3 x 3 aus verzinktem Rahmenrohr, oben (~60 %) Stahlblech verzinkt mit feinen
gelb-orangen Rostsprenkeln, unten (~40 %) senkrechte braune Bretter, verzinkter Mittelriegel; oben eine lange verzinkte Laufschiene
(6,2 m) ueber die Oeffnung und die Parkzellen, Endpfosten am Schienenende, zwei Laufwagen. Oeffnen = Blatt faehrt +3 m nach +x.
Texturquellen CC0: stahl_verzinkt_rostadern (Originalset alter Stahlbloecke) + rust_coarse_01, weathered_planks (wie p63).
Raster: Oeffnung = 3x3-Zelle (x -1,5..1,5), Schiene/Endpfosten ragen ueber die naechsten 3 Zellen (+x) wie beim Original (alt_masse 6,21).
Zustaende: heil, verwittert (mehr Rost, Holz grau), beschaedigt (Blech verbeult, Brett gebrochen), zerstoert (Laufwagen aus der Schiene,
Blatt haengt schief an einem Wagen, unten herausgedrueckt, Bretter fehlen; bleibt in der Zelle, statisch).
Knoten: Wurzel + "-col", Blatt "blatt"/"blatt-col", Clips open/close, Ruhelage zu.
IDs: ls_block_schiebetor_werkstatt_3x3 (Grundform) und ls_block_schiebetor_werkstatt_3x3_<lage>[_zustand]
Aufruf: python p64_schiebetor_werkstatt_alt.py <ausgabe> [lagen] [zustaende]"""
import zlib
import os, sys, math
import numpy as np
os.environ.setdefault("LS_COLNAME", "-col")
from glbbau import Mesh, write_glb
import phmat as PH
import p63_scheunentor_alt as P63          # Bretter/Splitter (setzt Brettkachel 1,2 m)
P = P63.P

OUT = sys.argv[1] if len(sys.argv) > 1 else "/tmp/p64"
def _arg(i, alle): return sys.argv[i].split(",") if len(sys.argv) > i and sys.argv[i] else alle

LAGEN = {"mitte": 0.0, "vorn": 0.38, "hinten": -0.33}
ZUSTAENDE = ["heil", "verwittert", "beschaedigt", "zerstoert"]
B0, B1 = -1.5, 1.5                       # Blatt (zu) = Oeffnungszelle
YS = 2.95                                # Schienen-Oberkante
XE = 4.62                                # Schienenende / Endpfosten (alt B 6,21)
RT = 0.05                                # Rahmenrohr 50x50
YM = 1.18                                # Mittelriegel (Holz unten / Blech oben)
BD = 0.022                               # Brettdicke


def mats(zust):
    st = {"heil": 0, "verwittert": 1, "beschaedigt": 1, "zerstoert": 2}[zust]; sfx = ["", "_alt", "_kaputt"][st]
    zink = PH.mat("stahl_verzinkt_rostadern", 1.0, name="ls_swt_zink" + sfx, n=512, tint=(150, 152, 150), metal=1.0, ruhig=0.5 if st == 0 else 0.15,
                  dunkel=1.0 if st == 0 else 0.88, rost_von="rust_coarse_01" if st else None, rost=0.2 * st, rost_fein=3, rost_ton=0.7, rost_flecken=0.06 * st, saat=71)
    blech = PH.mat("rusty_metal_sheet", 1.6, name="ls_swt_blech" + sfx, n=1024, metal=0.6, ruhig=0.0, dunkel=1.0 - 0.08 * st,
                   rost_von="rusty_metal_02" if st else None, rost=0.45 + 0.15 * st if st else 0.0, rost_ton=0.85, saat=72)
    holz = PH.mat("weathered_planks", P.KACHEL, name="ls_swt_holz" + sfx, n=1024, metal=0.0,
                  tint=(104, 82, 66) if st == 0 else (126, 118, 108), grau=0.0 if st == 0 else 0.35, flach=0.15)
    gummi = PH.farbe("ls_swt_gummi", (26, 26, 26), rough=0.85)
    P63._C["holz_akt"] = holz
    return dict(zink=zink, blech=blech, holz=holz, riegel=holz, eisen=zink, gummi=gummi, st=st, kante=kantenmat())


_KM = {}
def kantenmat():
    """Aufleger fuer Beulen: blanke Zink-Schrammen + aufgeplatzter Rostrand in der Beulenmitte (Alpha, prozedural, eigen)."""
    if "k" in _KM: return _KM["k"]
    import io
    from PIL import Image, ImageDraw, ImageFilter
    from glbbau import Mat
    rng = np.random.default_rng(64); N = 256
    rgba = Image.new("RGBA", (N, N), (0, 0, 0, 0)); d = ImageDraw.Draw(rgba)
    for _ in range(26):                                         # Rostsaum um den Knick (Ockerbraun)
        a = rng.uniform(0, 2 * math.pi); r = rng.uniform(0.12, 0.3) * N; x, y = N / 2 + math.cos(a) * r * 0.9, N / 2 + math.sin(a) * r * 0.5
        rr = rng.uniform(4, 13); d.ellipse((x - rr, y - rr * 0.6, x + rr, y + rr * 0.6), fill=(118, 70, 34, int(rng.uniform(120, 210))))
    rgba = rgba.filter(ImageFilter.GaussianBlur(2.5)); d = ImageDraw.Draw(rgba)
    for _ in range(9):                                          # blanke Schrammen quer durch die Beule
        x, y = rng.uniform(0.3, 0.7) * N, rng.uniform(0.35, 0.65) * N; a = rng.normal(0.2, 0.35); L = rng.uniform(0.15, 0.4) * N
        d.line((x - math.cos(a) * L / 2, y - math.sin(a) * L / 2, x + math.cos(a) * L / 2, y + math.sin(a) * L / 2),
               fill=(196, 198, 194, int(rng.uniform(150, 230))), width=int(rng.integers(1, 3)))
    for _ in range(5):                                          # aufgeplatzte Kante: kleine dunkle Risslinie mit hellem Grat
        x, y = rng.uniform(0.38, 0.62) * N, rng.uniform(0.42, 0.58) * N; pts = [(x, y)]
        for k in range(5): x += rng.normal(5, 2); y += rng.normal(0, 3); pts.append((x, y))
        d.line(pts, fill=(40, 30, 24, 230), width=2); d.line([(px, py - 1.5) for px, py in pts], fill=(170, 170, 165, 200), width=1)
    bio = io.BytesIO(); rgba.save(bio, "PNG")
    nb = io.BytesIO(); Image.new("RGB", (8, 8), (128, 128, 255)).save(nb, "JPEG"); ob = io.BytesIO(); Image.new("RGB", (8, 8), (255, 150, 160)).save(ob, "JPEG")
    m = Mat("ls_swt_beulenkante", "x", custom=(bio.getvalue(), nb.getvalue(), ob.getvalue()), metal=1.0, rough=1.0, alpha=1.0); m.noatlas = True
    _KM["k"] = m
    return m


def bx(M, mat, x0, x1, y0, y1, z0, z1, ch=0.003, col=False):
    M.box(mat, min(x0, x1), max(x0, x1), min(y0, y1), max(y0, y1), min(z0, z1), max(z0, z1), ch=ch, col=col)


def blechfeld(M, m, x0, x1, y0, y1, z, dellen, rng, riss=None):
    """Blechfuellung als Gitter (vorn + hinten 1,5 mm versetzt), Dellen als Mulden (x, y, rx, ry, tiefe[, kante]) mit Knickfalte,
    UV in Welt (Kachel 1,2 m). kante=True: Aufleger mit Schrammen/Rostrand folgt der Mulde. riss = (x, y, r): Ecke aufgebogen."""
    sp = 0.045 if (dellen or riss is not None) else 1.0; nx, ny = max(2, int((x1 - x0) / sp)), max(2, int((y1 - y0) / sp))
    def Zf(X, Y):
        Z = np.zeros_like(X)
        for dl in dellen:
            cx, cy, rx, ry, t = dl[:5]; q = ((X - cx) / rx) ** 2 + ((Y - cy) / ry) ** 2
            Z -= t * np.exp(-q) * (1 + 0.15 * np.sin(X * 37 + Y * 23))
            Z -= 0.35 * t * np.exp(-((Y - cy - 0.2 * (X - cx)) / (0.08 * ry)) ** 2) * np.exp(-((X - cx) / (1.3 * rx)) ** 2)   # Knickfalte quer
        rand = np.minimum.reduce([X - x0, x1 - X, Y - y0, y1 - Y])
        return Z * np.clip(rand / 0.06, 0, 1) * np.clip(np.abs(X) / 0.07, 0.1, 1)   # Mittelstrebe (x=0) stuetzt das Blech
    def biege(Pv, X, Y):
        if riss is not None:                                             # aufgerissene Ecke: Punkte im Riss nach vorn gebogen
            rx_, ry_, rr = riss; d = np.hypot(X - rx_, Y - ry_); f = np.clip(1 - d / rr, 0, 1) ** 1.6
            Pv[..., 2] += f * 0.22; Pv[..., 0] += f * 0.03 * np.sign(rx_); Pv[..., 1] += f * 0.03 * np.sign(ry_ - (y0 + y1) / 2)
        return Pv
    X, Y = np.meshgrid(np.linspace(x0, x1, nx + 1), np.linspace(y0, y1, ny + 1)); Z = Zf(X, Y)
    for s_, dz in ((1, 0.0), (-1, -0.0015)):
        Pv = biege(np.dstack([X, Y, z + Z + dz]), X, Y); UV = np.dstack([X / 1.2, -Y / 1.2])
        M.gitter(m["blech"], Pv, UV, hint=np.array([0, 0, s_], float))
    for dl in dellen:                                                    # Aufleger folgt der Beule (0,8 mm davor)
        if len(dl) < 6 or not dl[5]: continue
        cx, cy, rx, ry = dl[:4]; ax, bx_ = max(x0, cx - 1.1 * rx), min(x1, cx + 1.1 * rx); ay, by = max(y0, cy - 1.1 * ry), min(y1, cy + 1.1 * ry)
        Xd, Yd = np.meshgrid(np.linspace(ax, bx_, 13), np.linspace(ay, by, 13))
        Pv = biege(np.dstack([Xd, Yd, z + Zf(Xd, Yd) + 0.0008]), Xd, Yd)
        UV = np.dstack([(Xd - (cx - 1.1 * rx)) / (2.2 * rx), 1 - (Yd - (cy - 1.1 * ry)) / (2.2 * ry)])
        M.gitter(m["kante"], Pv, UV, hint=np.array([0, 0, 1.0]))


def haengt(M, m, xa, xb, ya, yb, zb0, zb1, slot, rng, ynagel):
    """Brett unten ab, oberes Stueck haengt nur noch am Nagel unter dem Mittelriegel, ausgeschwenkt (wie Scheunentor v3)."""
    lo = rng.uniform(ya + 0.35, ya + 0.55); mk = M.mark()
    P63.brett_bruch(M, m, xa, xb, ya, yb, zb0 + 0.004, zb1 + 0.004, slot, rng, [(lo, yb, True, False)])
    a = math.radians(rng.uniform(9, 15)) * (1 if rng.random() < 0.5 else -1); xc = (xa + xb) / 2
    Rz = np.array([[math.cos(a), -math.sin(a), 0], [math.sin(a), math.cos(a), 0], [0, 0, 1]])
    M.xform(mk, None, (-xc, -ynagel, 0.0)); M.xform(mk, Rz, (xc, ynagel, 0.0))
    M.tube(m["zink"], (xc, ynagel, zb1 + 0.004), (xc, ynagel, zb1 + 0.014), 0.005, segs=6, col=False)


def blatt(m, zust, rng):
    """Torblatt lokal (zu): x B0..B1, y 0,02..2,86, Front z 0, Rahmen nach hinten."""
    M = Mesh(); y0, y1 = 0.025, 2.86; st = m["st"]
    zf0, zf1 = -RT, 0.0
    for x0 in (B0, B1 - RT): bx(M, m["zink"], x0, x0 + RT, y0, y1, zf0, zf1, ch=0.004)              # Rahmen
    for (ya, yb) in ((y0, y0 + RT), (y1 - RT, y1), (YM - RT / 2, YM + RT / 2)):
        bx(M, m["zink"], B0 + RT, B1 - RT, ya, yb, zf0, zf1, ch=0.004)
    bx(M, m["zink"], -RT / 2, RT / 2, YM + RT / 2, y1 - RT, zf0 + 0.006, -0.018, ch=0.003)     # Mittelstrebe hinter dem Blech
    dellen = []
    if zust in ("beschaedigt", "zerstoert"):                             # 2-3 (zerstoert 4-5) deutliche Beulen mit Knick + Schrammen, dazu kleine
        nbig = int(rng.integers(2, 4)) if zust == "beschaedigt" else int(rng.integers(4, 6))
        for k in range(nbig):
            cx = -1.0 + 2.0 * (k + 0.5) / nbig + rng.uniform(-0.15, 0.15)
            dellen.append((cx, rng.uniform(1.5, 2.45), rng.uniform(0.16, 0.26), rng.uniform(0.13, 0.22),
                           rng.uniform(0.035, 0.05) * (1.35 if zust == "zerstoert" else 1.0), True))
        dellen += [(rng.uniform(-1.2, 1.2), rng.uniform(1.35, 2.6), rng.uniform(0.06, 0.12), rng.uniform(0.05, 0.1), rng.uniform(0.008, 0.016)) for _ in range(4)]
    blechfeld(M, m, B0 + RT - 0.01, B1 - RT + 0.01, YM + RT / 2 - 0.01, y1 - RT + 0.01, -0.012, dellen, rng,
              riss=(B1 - RT - 0.02, y1 - RT - 0.02, 0.62) if zust == "zerstoert" else None)
    # Bretter unten (auf der Front, Maserung senkrecht)
    nb = max(2, int(round((B1 - B0 - 2 * RT) / P.BB))); w_ = (B1 - B0 - 2 * RT) / nb
    schad = {}
    if zust in ("beschaedigt", "zerstoert"):
        ks = list(rng.permutation(np.arange(1, nb - 1)))
        for a_, k in zip(["bruch", "unten_ab"] if zust == "beschaedigt" else ["bruch", "haengt", "unten_ab", "bruch", "haengt"], ks): schad[int(k)] = a_
        if zust == "beschaedigt":                                       # Loch ueber zwei Nachbarbretter (breiter, ausgefranst statt Schlitz)
            k0 = next(int(k) for k in ks if schad.get(int(k)) == "bruch")
            k1 = k0 + 1 if k0 + 1 < nb - 1 and (k0 + 1) not in schad else k0 - 1
            if 0 < k1 < nb - 1 and k1 not in schad: schad[k1] = "bruch"
    ya, yb = y0 + RT, YM - RT / 2; zb0, zb1 = -0.012 - BD + 0.006, -0.012 + 0.006
    unten = []                                                          # vorhandene Brettflaeche im Fussbereich (Feucht-/Moosrand)
    for k in range(nb):
        xa, xb = B0 + RT + k * w_ - 0.0005, B0 + RT + (k + 1) * w_ + 0.0005; slot = int(rng.integers(0, 9)); a_ = schad.get(k)
        if a_ is None: P.brett(M, m, xa, xb, ya, yb, zb0, zb1, slot, rng); unten.append((xa, xb, ya, ya + 0.45))
        elif a_ == "bruch":
            if zust == "beschaedigt":
                if "loch" not in schad: schad["loch"] = (rng.uniform(0.3, 0.42), rng.uniform(0.3, 0.42))
                lo = schad["loch"][0] + rng.uniform(-0.07, 0.07); hi = lo + schad["loch"][1] + rng.uniform(-0.08, 0.08)
            else:
                lo = rng.uniform(0.25, 0.45); hi = lo + rng.uniform(0.25, 0.45)
            P63.brett_bruch(M, m, xa, xb, ya, yb, zb0, zb1, slot, rng, [(ya, lo, False, True), (hi, yb, True, False)])
            unten.append((xa, xb, ya, min(lo - 0.03, ya + 0.45)))
        elif a_ == "unten_ab":
            lo = rng.uniform(0.45, 0.7); P63.brett_bruch(M, m, xa, xb, ya, yb, zb0, zb1, slot, rng, [(lo, yb, True, False)])
        elif a_ == "haengt":
            haengt(M, m, xa, xb, ya, yb, zb0, zb1, slot, rng, yb - 0.06)
    if zust != "heil":                                                  # Feucht-/Moosrand unten + Rostlaeufer unter Mittelriegel und Schrauben
        _, lauf = P63.P60.decal_mats("scheune", zust, fugen=nb, hell=True); fuss = P63.moosrand(zust, nb)
        u = lambda x: (x - (B0 + RT)) / (B1 - B0 - 2 * RT); v = lambda y: (ya + 0.45 - y) / 0.45; z_ = zb1 + 0.0008
        for (xa, xb, a0, a1) in unten:
            if a1 - a0 < 0.02: continue
            M.tri(fuss, (xa, a0, z_), (xb, a0, z_), (xb, a1, z_), hint=np.array([0, 0, 1.0]), uvs=[(u(xa), v(a0)), (u(xb), v(a0)), (u(xb), v(a1))])
            M.tri(fuss, (xa, a0, z_), (xb, a1, z_), (xa, a1, z_), hint=np.array([0, 0, 1.0]), uvs=[(u(xa), v(a0)), (u(xb), v(a1)), (u(xa), v(a1))])
        for x in np.linspace(B0 + 0.25, B1 - 0.25, 7) + rng.uniform(-0.08, 0.08, 7):   # Laeufer vom Mittelriegel ueber die Bretter
            if any(xa <= x <= xb for (xa, xb, _, _) in [(B0 + RT + k * w_, B0 + RT + (k + 1) * w_, 0, 0) for k in schad if k != "loch"]): continue
            L = rng.uniform(0.18, 0.45) * (1.3 if st > 1 else 1.0); P63.P60.aufleger(M, lauf, x - 0.03, x + 0.03, YM - RT / 2 - L, YM - RT / 2 + 0.002, zb1 + 0.0012)
        for y in np.arange(YM + 0.25, y1 - 0.1, 0.35):                   # Laeufer unter den Schrauben (Rahmenfront, z 0)
            for x in (B0 + RT / 2, B1 - RT / 2):
                if rng.random() < 0.6: P63.P60.aufleger(M, lauf, x - 0.016, x + 0.016, y - rng.uniform(0.1, 0.25), y - 0.004, 0.0009)
    # Schrauben am Rahmen (Blech/Bretter verschraubt), Griffstange links, Fuehrungsnut unten
    for y in np.arange(YM + 0.25, y1 - 0.1, 0.35):
        for x in (B0 + RT / 2, B1 - RT / 2):
            M.tube(m["zink"], (x, y, 0.0), (x, y, 0.005), 0.007, segs=6, col=False)
    M.tube(m["zink"], (B0 + 0.12, 0.9, 0.012), (B0 + 0.12, 1.6, 0.012), 0.013, segs=10, col=False)
    for y in (0.9, 1.6): bx(M, m["zink"], B0 + 0.11, B0 + 0.13, y - 0.012, y + 0.012, -0.012, 0.012, ch=0.001)
    bx(M, m["gummi"], B0 + 0.02, B1 - 0.02, 0.0, y0, -0.035, -0.015, ch=0.001)                       # Bodenleiste (Fuehrung)
    # Laufwagen-Haenger: Flachstahl hoch zur Schiene
    for x in (-1.05, 1.05):
        bx(M, m["zink"], x - 0.04, x + 0.04, y1, YS - 0.07, -RT - 0.006, -RT + 0.004, ch=0.001)
        M.tube(m["zink"], (x - 0.05, YS - 0.035, -RT - 0.02), (x + 0.05, YS - 0.035, -RT - 0.02), 0.022, segs=10, col=False)   # Laufwagen
    M.cols.append(("box", (B0, B1, y0, y1, -RT - 0.02, 0.01)))
    return M


def schiene(R, m, zc, st, rng):
    """Laufschiene (C-Profil, verzinkt) ueber Oeffnung + Parkzellen, Wandkonsolen, Endpfosten + Bodenfuehrung."""
    zr = zc - RT - 0.02
    for (y0_, y1_, z0_, z1_) in ((YS - 0.004, YS, zr - 0.045, zr + 0.045), (YS - 0.075, YS - 0.002, zr - 0.045, zr - 0.04), (YS - 0.075, YS - 0.002, zr + 0.04, zr + 0.045),
                                 (YS - 0.075, YS - 0.07, zr - 0.045, zr - 0.012), (YS - 0.075, YS - 0.07, zr + 0.012, zr + 0.045)):
        bx(R, m["zink"], B0 - 0.1, XE, y0_, y1_, z0_, z1_, ch=0.001)
    for x in np.arange(B0 - 0.05, XE, 1.5):                                                              # Konsolen nach hinten (Wand)
        bx(R, m["zink"], x - 0.03, x + 0.03, YS - 0.004, YS + 0.03, zr - 0.045, max(-0.49, zc - 0.25), ch=0.001)
    bx(R, m["zink"], XE - 0.08, XE, 0.0, YS + 0.03, zr - 0.04, zr + 0.04, ch=0.004, col=True)             # Endpfosten (wie alt)
    bx(R, m["zink"], XE - 0.14, XE + 0.06, 0.0, 0.006, zr - 0.08, zr + 0.08, ch=0.001)                    # Fussplatte
    for x in (B0 - 0.09, XE - 0.1):
        R.tube(m["gummi"], (x, YS - 0.04, zr - 0.03), (x, YS - 0.04, zr + 0.03), 0.015, segs=8, col=False)   # Endpuffer
    bx(R, m["zink"], B1 + 0.02, B1 + 0.1, 0.0, 0.1, zc - 0.03, zc - 0.01, ch=0.002)                       # Bodenfuehrungsrolle
    R.tube(m["gummi"], (B1 + 0.06, 0.04, zc - 0.035), (B1 + 0.06, 0.08, zc - 0.035), 0.018, segs=10, col=False)
    bx(R, m["zink"], B0 - 0.06, B0 - 0.005, 0.0, 2.85, zc - 0.03, zc + 0.01, ch=0.003, col=True)          # Anschlagwinkel links
    R.cols.append(("box", (B0 - 0.1, XE, YS - 0.075, YS + 0.03, zr - 0.045, zr + 0.045)))


def name(lage, zust, grund=False):
    base = "ls_block_schiebetor_werkstatt_3x3"
    return base if grund else "%s_%s%s" % (base, lage, "" if zust == "heil" else "_" + zust)


def baue(lage, zust, out, grund=False):
    zc = LAGEN[lage]; nm = name(lage, zust, grund); rng = np.random.default_rng(zlib.crc32(repr(("swt", lage, zust)).encode()))
    m = mats(zust); R = Mesh(); schiene(R, m, zc, m["st"], rng)
    B = blatt(m, zust, rng)
    extras = dict(block_masse=[3, 3, 1], raster_oeffnung=[3, 3], lage=lage, zustand=zust, remaster_von_alt=True, alt_masse_m=[6.21, 2.98, 0.32],
                  fahrweg_x=3.0, hinweis="Blatt faehrt beim Oeffnen um fahrweg_x nach +x unter der Schiene in die Nachbarzellen (Schiene/Endpfosten dort)",
                  textur_quelle="fab-angeglichen:rusty_metal_sheet (Blech, Poly Haven CC0, Ton blaugrau + Ockerrostfilm wie mat_torblat); cc0:stahl_verzinkt_rostadern (Rahmen/Schiene); cc0:weathered_planks (Bretter)",
                  quellen=["CC0 stahl_verzinkt_rostadern (alte Stahlbloecke), Poly Haven CC0 weathered_planks, rust_coarse_01"])
    if zust == "zerstoert":       # rechter Laufwagen aus der Schiene: Blatt haengt links, rechts abgesackt, unten herausgedrueckt (in der Zelle)
        mk = ({}, 0); import copy
        a0 = math.radians(rng.uniform(3.5, 5.0)); kipp = math.radians(rng.uniform(12, 15)) * (1 if zc <= 0 else -1)
        B0_ = B
        for f in (1.0, 0.85, 0.7, 0.55, 0.4, 0.25):      # Neigung so weit zuruecknehmen, bis die Oberkante unter 2,97 m bleibt (Zellhoehe)
            B = copy.deepcopy(B0_); a = a0 * f
            Rz = np.array([[math.cos(-a), -math.sin(-a), 0], [math.sin(-a), math.cos(-a), 0], [0, 0, 1]])
            Rx = np.array([[1, 0, 0], [0, math.cos(kipp), -math.sin(kipp)], [0, math.sin(kipp), math.cos(kipp)]])
            B.xform(mk, None, (1.05, -YS, 0.0)); B.xform(mk, Rx @ Rz, (-1.05, YS, 0.0))
            Q = np.array([p for d in B.prims.values() for p in d["P"]])
            B.xform(mk, None, (0.0, -Q[:, 1].min(), zc))
            Q = np.array([p for d in B.prims.values() for p in d["P"]])
            if Q[:, 1].max() <= 2.97: break
        B.xform(mk, None, (min(0.0, 1.49 - Q[:, 0].max()) + max(0.0, -1.49 - Q[:, 0].min()), 0.0, min(0.0, 0.49 - Q[:, 2].max()) + max(0.0, -0.49 - Q[:, 2].min())))
        for k, d in B.prims.items():
            if k in R.prims:
                o = len(R.prims[k]["P"])
                for key in ("P", "N", "T", "C", "S"): R.prims[k].setdefault(key, []).extend(d.get(key, []))
                R.prims[k]["I"].extend([i + o for i in d["I"]])
            else: R.prims[k] = d
        R.cols.extend(B.cols)
        P63.bruchstuecke(R, m, 3, zc, rng, 3)
        return write_glb(os.path.join(out, nm + ".glb"), nm, R, extras=dict(extras, funktion="statisch", clips=[],
                         zustand_info="Laufwagen aus der Schiene, Blatt haengt schief, Blech aufgerissen, Bretter fehlen"))
    T = 3.6; ks = [0.0, 0.15, 0.5, 0.85, 1.0]
    vals = [(3.0 * (1 - math.cos(math.pi * k)) / 2, 0.0, zc) for k in ks]
    anims = [dict(name="open", node="blatt", path="translation", times=[k * T for k in ks], values=vals),
             dict(name="close", node="blatt", path="translation", times=[k * T for k in ks], values=vals[::-1])]
    return write_glb(os.path.join(out, nm + ".glb"), nm, R, parts={"blatt": B}, part_t={"blatt": [0.0, 0.0, zc]}, anims=anims,
                     extras=dict(extras, funktion="animiert", clips=["open", "close"], ruhelage="zu", dauer_s=T, oeffnet="schieben",
                                 braucht_strom=False, strom_fallback="keiner", verbrauch_w=0))


if __name__ == "__main__":
    os.makedirs(OUT, exist_ok=True)
    for l in _arg(2, list(LAGEN)):
        for z in _arg(3, ZUSTAENDE):
            r = baue(l, z, OUT); print(r["name"], r["dreiecke"], round(r["bytes"] / 1e6, 2), "MB", flush=True)
    if not (len(sys.argv) > 2 and sys.argv[2]):
        r = baue("mitte", "heil", OUT, grund=True); print(r["name"])
