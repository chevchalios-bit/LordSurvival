"""P31 Wellblech-/Schrottzaun als eigene Bloecke (Block-Bauer 2, 16.12.; Planer WS-05 Rudis Werkstatt; Master v19 Kap. 04d, S23).
Stahlpfosten (Vierkantrohr auf Betonfuss), zwei Riegel (Winkelstahl) auf der Innenseite, darauf verschraubte Wellbleche
unterschiedlicher Herkunft (Poly-Haven-CC0-Scans), Sicken als echte Geometrie im Raster des Scans. Ecken geschlossen (Eckpfosten,
Bleche laufen bis an den Pfosten, Spalt <= 2 cm, Lord-Regel S-Anschluss).
Formen: gerade_2x2 (2 m), gerade_1x2, ende_1x2 (Abschlusspfosten), ecke_1x2 (L: Arm -x bis Ecke, Arm -z ab Ecke).
Lagen: Zaunebene mitte z=0, vorn z=+0.44, hinten z=-0.44; die Ecke liegt bei (x=z_lage, z=z_lage), damit gedrehte Nachbarn passen.
IDs: ls_block_zaun_wellblech_<variante>_<form>_<lage>[_zustand]; Zustaende heil, _verwittert, _beschaedigt (Luecke, verbogen), _zerstoert (umgekippt).
Aufruf: python p31_zaun_wellblech.py <ausgabe> [varianten] [formen] [lagen] [zustaende]"""
import zlib
import os, sys, math, json
import numpy as np
os.environ.setdefault("LS_COLNAME", "-colonly")
from glbbau import Mesh, write_glb
import phmat as PH

OUT = sys.argv[1] if len(sys.argv) > 1 else "/tmp/p31"
def _arg(i, alle): return sys.argv[i].split(",") if len(sys.argv) > i and sys.argv[i] else alle

# Scan, Kachel m, Sicken je Kachel (aus der Hoehenkarte), Amplitude
BLECHE = {
    "verzinkt": ("corrugated_iron_02", 2.7, 28, 0.011),
    "rost": ("rusty_corrugated_iron", 2.0, 61, 0.004),
    "alt": ("worn_corrugated_iron", 1.8, 16, 0.014),
    "rot": ("rusty_painted_metal", 2.2, 24, 0.010),
    "gruen": ("green_metal_rust", 1.0, 11, 0.010),
}
VARIANTEN = {                # Blechmischung je Variante (Gewichte)
    "verzinkt": {"verzinkt": 1.0},
    "flicken": {"verzinkt": 0.35, "rost": 0.3, "alt": 0.25, "rot": 0.1},
    "rost": {"rost": 0.7, "alt": 0.3},
    "rot": {"rot": 0.75, "rost": 0.25},
    "gruen": {"gruen": 0.7, "verzinkt": 0.3},
    "schrott": {"rost": 0.35, "alt": 0.3, "rot": 0.15, "verzinkt": 0.2},     # WS-05 Schrottzaun: Bleche + hochkant genagelte Paletten
}
PALETTE_P = {"schrott": 0.55}
FORMEN = {"gerade_2x2": 2, "gerade_1x2": 1, "ende_1x2": 1, "ecke_1x2": 1,
          "gerade_2x3": 2, "gerade_1x3": 1, "ende_1x3": 1, "ecke_1x3": 1}     # x3 = Schrottplatz hoch (KR-04, 3 m)
LAGEN = {"mitte": 0.0, "vorn": 0.44, "hinten": -0.44}
ZUSTAENDE = ["heil", "verwittert", "beschaedigt", "zerstoert"]
H = 2.0


def mats(zust):
    verw = zust != "heil"; d = 1.0 if not verw else 0.86
    M = {}
    for k, (scan, kachel, n, amp) in BLECHE.items():
        M[k] = PH.mat(scan, kachel, name="ls_zaun_blech_%s%s" % (k, "_alt" if verw else ""), dunkel=d, n=1024,       # 1024 je Kachel (~380-1000 px/m): auch aus 1 m scharf
                      rost_von="rusty_metal_02" if verw and k in ("verzinkt", "gruen") else None, rost=0.3 if zust == "verwittert" else 0.45, rost_fein=3, rost_ton=0.65)
    M["pfosten"] = PH.mat("rust_coarse_01", 2.2, name="ls_zaun_pfosten_rost", n=256, dunkel=0.9)
    M["riegel"] = PH.mat("metal_plate_02", 2.0, name="ls_zaun_riegel", n=256, dunkel=0.85)
    M["beton"] = PH.mat("../polyhaven_beton_16-12/concrete", 1.5, name="ls_zaun_fuss_beton", n=256)
    M["schraube"] = PH.farbe("ls_schraube_zink", (140, 140, 136), rough=0.4, metal=1.0)
    M["scheibe"] = PH.farbe("ls_dichtscheibe_gummi", (28, 28, 27), rough=0.8, metal=0.0)
    M["rostlauf"] = PH.farbe("ls_zaun_rostlaeufer", (84, 46, 28), rough=0.85, metal=0.1)
    M["schmutz"] = schmutzmaske(zust)
    M["holz"] = PH.mat("weathered_planks", 2.0, name="ls_zaun_palette%s" % ("_alt" if verw else ""), n=1024, metal=0.0, dunkel=1.15 if not verw else 0.95)
    return M


_SM = {}
def schmutzmaske(zust):
    """Spritzwasser-/Schmutzsaum unten an den Blechen (Alpha-Maske, Kachel 1,2 m breit, 0,4 m hoch): unten dicht,
    nach oben ausfransend mit Spritzern. Eigene Textur (keine Fremdquelle), Farbe erdig grau-braun."""
    if zust in _SM: return _SM[zust]
    import io
    from PIL import Image, ImageFilter
    from glbbau import Mat
    W, Hh = 1024, 340; rng = np.random.default_rng(zlib.crc32(("schmutz" + zust).encode()))
    def rausch(z):
        g = rng.random((z[1], z[0])).astype(np.float32); g = np.concatenate([g, g[:, :1]], 1)
        return np.asarray(Image.fromarray((g * 255).astype(np.uint8)).resize((W + W // z[0], Hh), Image.BICUBIC), np.float32)[:, :W] / 255
    yy = np.linspace(1, 0, Hh, dtype=np.float32)[:, None]                     # 1 = oben (Bildzeile 0), 0 = Unterkante
    hoehe = {"heil": 0.35, "verwittert": 0.6, "beschaedigt": 0.65, "zerstoert": 0.7}[zust]
    rand = 0.55 * rausch((24, 3)) + 0.3 * rausch((60, 6)) + 0.15 * rausch((160, 14))
    dicht = np.clip((hoehe * (0.55 + 0.6 * rand) - yy) / 0.12, 0, 1)
    spr = (rausch((200, 60)) > 0.83).astype(np.float32) * np.clip(1.2 * hoehe - yy, 0, 1) * 1.0
    alpha = np.clip(np.maximum(dicht, spr), 0, 1)
    alpha = (alpha > 0.5).astype(np.float32)
    ton = np.array((74, 64, 52), np.float32) * (0.8 + 0.4 * rausch((90, 20)))[..., None]
    rgba = np.concatenate([np.clip(ton, 0, 255), alpha[..., None] * 255], 2).astype(np.uint8)
    b = io.BytesIO(); Image.fromarray(rgba, "RGBA").save(b, "PNG")
    nm = np.full((Hh, W, 3), (128, 128, 255), np.uint8); o = np.zeros((Hh, W, 3), np.uint8); o[..., 0] = 255; o[..., 1] = 235
    m = Mat("ls_zaun_schmutzsaum_%s" % zust, "x", custom=(b.getvalue(), PH._jpg(Image.fromarray(nm), 256, 90), PH._jpg(Image.fromarray(o), 128)), metal=0.0, rough=1.0, alpha="mask", uv=1.0, double=False)
    m.noatlas = True; _SM[zust] = m
    return m


def blech(M, mat, kachel, n, amp, x0, x1, y0, y1l, y1r, z, rng, delle=None, loch=None, rau=0.0, schmutz=None, kante=0):
    """Senkrecht gesicktes Blech von x0..x1, unten y0, oben schraeg y1l..y1r, Ebene z (Sicken nach +z), Vorder- und Rueckseite.
    rau: Oberkante unruhig/abgerissen, Unterkante weggerostet; kante=+-1: freie Seitenkante leicht nach aussen aufgebogen;
    schmutz: (Material, Hoehe) Spritzwassersaum vorn, folgt den Sicken."""
    P = kachel / n
    nx = max(4, int((x1 - x0) / P * 6)); xs = np.linspace(x0, x1, nx + 1)
    ny = 6 if (delle or kante) else 2
    jt = rng.normal(0, 0.003, nx + 1); jb = np.zeros(nx + 1)
    if rau > 0:
        i = 0
        while i < nx:
            if rng.random() < 0.035 * rau:                    # Riss/Abriss oben: Kerbe ueber wenige Stuetzstellen
                w_ = int(rng.integers(2, 6)); d_ = rng.uniform(0.015, 0.05) * rau
                for k_ in range(w_ + 1):
                    if i + k_ <= nx: jt[i + k_] -= d_ * math.sin(math.pi * k_ / w_)
                i += w_
            i += 1
        jb = np.clip(rng.normal(0.0, 0.008, nx + 1) * rau, 0, None) + 0.012 * rau * np.abs(np.sin(np.linspace(0, rng.uniform(3, 7), nx + 1)))   # weggerostete Unterkante
    def lift(x, t):
        if not kante: return 0.0
        e = (x - x0) / 0.07 if kante < 0 else (x1 - x) / 0.07
        return 0.016 * max(0.0, 1 - e) ** 2 * (0.4 + 0.6 * t)
    du = rng.uniform(0, 1)                       # Ausschnitt im Scan (jedes Blech anders)
    dv = rng.uniform(0, 1)
    def p(x, t, off, i=None):
        yb = y0 + (jb[i] if i is not None else 0.0); yt = (y1l + (y1r - y1l) * (x - x0) / (x1 - x0)) + (jt[i] if i is not None else 0.0)
        y = yb + t * (yt - yb)
        zz = z + amp * math.sin(2 * math.pi * x / P) + off + lift(x, t)
        if delle: zz += delle(x, y)
        return np.array([x, y, zz]), y
    for off, sgn in ((0.0, 1.0), (-0.0009, -1.0)):
        P_ = []; UV_ = []; skip = False
        for j in range(ny + 1):
            rowp = []; rowu = []
            for i in range(nx + 1):
                pp, yy = p(xs[i], j / ny, off, i); rowp.append(pp); rowu.append((pp[0] / kachel + du, -(yy / kachel + dv)))
            P_.append(rowp); UV_.append(rowu)
        M.gitter(mat, P_, UV_, hint=np.array([0, 0, sgn]))
    if schmutz:                                                   # Spritzwassersaum: duenne Haut 1,2 mm vor dem Blech, gleiche Sicken
        sm, sh = schmutz; su = rng.uniform(0, 1); P_ = []; UV_ = []
        for j in range(4):
            rowp = []; rowu = []
            for i in range(nx + 1):
                yb = y0 + jb[i]; yy = yb + sh * j / 3
                zz = z + amp * math.sin(2 * math.pi * xs[i] / P) + 0.0012 + lift(xs[i], 0.0)
                if delle: zz += delle(xs[i], yy)
                rowp.append(np.array([xs[i], yy, zz])); rowu.append((xs[i] / 1.2 + su, 1 - (yy - yb) / 0.4))
            P_.append(rowp); UV_.append(rowu)
        M.gitter(sm, P_, UV_, hint=np.array([0, 0, 1.0]))
    M.cols.append(("box", (x0, x1, y0, max(y1l, y1r), z - 0.02, z + 0.02)))


GRENZE = {"x": (-1.0, 1.0)}
def pfosten(M, m, x, z, h=None):
    """Vierkantrohr auf Betonfuss; Fuss an der Zellgrenze abgeschnitten (Vorabpruefung: Ueberstand <= 0,02 m), Pfosten 2 cm ueber H."""
    h = H + 0.015 if h is None else h
    gx0, gx1 = GRENZE["x"]
    M.box(m["beton"], max(x - 0.12, gx0 - 0.015), min(x + 0.12, gx1 + 0.015), 0.0, 0.06, max(z - 0.12, -0.515), min(z + 0.12, 0.515), ch=0.02)
    M.box(m["pfosten"], x - 0.03, x + 0.03, 0.0, h, z - 0.03, z + 0.03, ch=0.004)
    M.box(m["pfosten"], x - 0.035, x + 0.035, h, h + 0.006, z - 0.035, z + 0.035, ch=0.002, col=False)      # Kappe


def palette(M, m, x0, y0, z, zust, rng):
    """Einwegpalette 0,8 x 1,2 m hochkant als Zaunflicken (WS-05): 5 senkrechte Deckbretter vorn, 3 Querbretter, 9 Kloetze dahinter
    (flach gehalten: 6,6 cm, bleibt auch in Lage vorn in der Zelle), Naegel; verwittert: ein Brett gebrochen."""
    W_, H_ = 0.8, 1.2; hm = m["holz"]
    kl = [(x0 + 0.05, x0 + 0.15), (x0 + 0.35, x0 + 0.45), (x0 + 0.65, x0 + 0.75)]
    for (a_, b_) in kl:                                          # Kloetze (hinten, zwischen Querbrettern und Riegel)
        for yy in (y0 + 0.0, y0 + 0.55, y0 + 1.1):
            M.box(hm, a_, b_, yy, yy + 0.1, z, z + 0.026, ch=0.004, col=False)
    for k_, yy in enumerate((y0 + 0.0, y0 + 0.55, y0 + 1.1)):    # Querbretter
        mk = M.mark(); M.box(hm, 0.21 + 0.11 * k_, 0.31 + 0.11 * k_, 0.3, 0.3 + W_, z + 0.026, z + 0.044, ch=0.002, col=False)
        M.xform(mk, None, (-(0.26 + 0.11 * k_), -(0.3 + W_ / 2), 0.0))
        M.xform(mk, np.array([[0, -1, 0], [1, 0, 0], [0, 0, 1.0]]), (x0 + W_ / 2, yy + 0.05, 0.0))
    bruch = rng.integers(0, 5) if zust != "heil" and rng.random() < 0.7 else -1
    for i in range(5):                                           # Deckbretter senkrecht vorn (Maserung laengs: Brett an Scanstelle i)
        bx = x0 + 0.0 + i * 0.175; u0 = 0.06 + 0.22 * i
        top = y0 + H_ - (rng.uniform(0.12, 0.35) if i == bruch else 0.0)
        mk = M.mark(); M.box(hm, u0, u0 + 0.1, 0.2, 0.2 + (top - y0), z + 0.044, z + 0.064, ch=0.003, col=False)
        M.xform(mk, None, (bx - u0, y0 - 0.2, 0.0))
        for yy in (y0 + 0.05, y0 + 0.6, y0 + 1.15):
            if yy < top - 0.02:
                for dx in (0.03, 0.07): M.tube(m["schraube"], (bx + dx, yy, z + 0.064), (bx + dx, yy, z + 0.066), 0.004, segs=6, col=False)
    M.cols.append(("box", (x0, x0 + W_, y0, y0 + H_, z, z + 0.064)))


def feld(M, m, x0, x1, zf, rng, zust, variante, bleche):
    """Ein Zaunfeld zwischen x0 und x1 (Zaunebene zf, Bleche aussen +z, Riegel innen)."""
    if x1 - x0 < 0.02: return
    RG = (0.32, 1.62) if H < 2.5 else (0.32, 1.47, 2.62)
    for yr in RG:
        M.box(m["riegel"], x0, x1, yr, yr + 0.05, zf - 0.05, zf - 0.012, ch=0.003)
        M.box(m["riegel"], x0, x1, yr, yr + 0.005, zf - 0.05, zf - 0.005, ch=0.0, col=False)
    names = list(VARIANTEN[variante]); wts = np.array([VARIANTEN[variante][k] for k in names]); wts /= wts.sum()
    x = x0 - 0.0; k = 0
    luecke = None
    if zust == "beschaedigt" and x1 - x0 > 1.2:
        lx = rng.uniform(x0 + 0.3, x1 - 0.9); luecke = (lx, lx + rng.uniform(0.45, 0.7))
    while x < x1 - 0.01:
        bw = min(x1 - x, rng.uniform(0.62, 1.05))
        if x1 - (x + bw) < 0.25: bw = x1 - x
        b = names[rng.choice(len(names), p=wts)]
        scan, kachel, n, amp = BLECHE[b]
        top = H - rng.uniform(0.0, 0.18); slope = rng.uniform(-0.06, 0.06)
        y0 = rng.uniform(0.03, 0.08)
        zo = zf + 0.004 + (k % 2) * 0.013
        delle = None; loch = None
        if zust == "beschaedigt":
            cx, cy, a = x + rng.uniform(min(0.1, bw / 2), max(bw - 0.1, bw / 2)), rng.uniform(0.5, H - 0.6), rng.uniform(0.04, 0.09)
            delle = lambda xx, yy, cx=cx, cy=cy, a=a: -a * max(0.0, 1 - math.hypot((xx - cx) / 0.35, (yy - cy) / 0.45)) ** 1.3
            if luecke and x < luecke[1] and x + bw > luecke[0]:
                luecke = None; x += bw; k += 1; continue          # Luecke: ein Blech fehlt ganz, Riegel und Schraubenloecher bleiben sichtbar
            if rng.random() < 0.5:                                  # untere Ecke aufgebogen
                ex_, ey_ = (x, 0.0) if rng.random() < 0.5 else (x + bw, 0.0)
                d0 = delle
                delle = lambda xx, yy, d0=d0, ex_=ex_: d0(xx, yy) + 0.16 * max(0.0, 1 - math.hypot((xx - ex_) / 0.45, yy / 0.6)) ** 2
        x_a = x - (0.03 if k > 0 else 0.0)           # Ueberlappung eine Sicke
        mk = M.mark()
        bx0 = x0 - 0.012 if k == 0 else max(x0, x_a)          # Randbleche laufen 12 mm ueber die Blockkante: Stoss zum Nachbarn geschlossen (Spalt 0)
        bx1 = x1 + 0.012 if x + bw >= x1 - 0.01 else x + bw
        rand_l, rand_r = (x <= x0 + 0.01), (x + bw >= x1 - 0.01)
        rau = {"heil": 0.35, "verwittert": 0.8, "beschaedigt": 1.0}.get(zust, 1.0) * (1.3 if variante == "schrott" else 1.0)
        sh = {"heil": 0.14, "verwittert": 0.26, "beschaedigt": 0.3}.get(zust, 0.3)
        kante = 0 if rand_r else (1 if rng.random() < 0.6 else 0)       # freie rechte Kante (liegt aussen) leicht aufgebogen
        pal = variante in PALETTE_P and bw >= 0.8 and H < 2.5 and not (rand_l and rand_r) and rng.random() < PALETTE_P[variante]
        yb0 = y0
        if pal:                                               # hochkant genagelte Palette unten, kurzes Blech darueber
            px0 = max(x0 + 0.005, x + (bw - 0.8) / 2); palette(M, m, px0, 0.02, zo + 0.002, zust, rng)
            yb0 = 1.12
            ab = min(amp, 0.009)                               # Blech hinter den Riegeln: durch die Palettenschlitze sieht man Blech, keine Durchsicht
            blech(M, m[b], kachel, n, ab, max(x0, px0 - 0.03), min(x1, px0 + 0.83), 0.03, 1.2, 1.2, zf - 0.052 - ab, rng, rau=rau * 0.5)
        blech(M, m[b], kachel, n, amp, bx0, bx1, yb0, top + slope, top - slope, zo, rng, delle, loch, rau=rau,
              schmutz=None if pal else (m["schmutz"], sh), kante=kante)
        P_ = kachel / n
        for yr in [r + 0.025 for r in RG]:                     # Schrauben je Riegel auf den Sickenbergen, Dichtscheibe, Rostlaeufer darunter
            if yr < yb0 + 0.04: continue
            for xx in np.linspace(max(x0, x_a) + 0.06, x + bw - 0.06, max(2, int(bw / 0.3))):
                xc = P_ * (round(xx / P_ - 0.25) + 0.25)
                if not (bx0 + 0.02 < xc < bx1 - 0.02): continue
                zc = zo + amp + 0.0004
                M.tube(m["scheibe"], (xc, yr, zc), (xc, yr, zc + 0.002), 0.011, segs=10, col=False)
                M.tube(m["schraube"], (xc, yr, zc + 0.002), (xc, yr, zc + 0.0075), 0.0065, segs=6, col=False)
                if zust != "heil" and b != "rost" and rng.random() < 0.4:
                    L_ = rng.uniform(0.05, 0.3) * (1.4 if zust != "verwittert" else 1.0); dx_ = rng.uniform(-0.004, 0.004); bw_ = rng.uniform(0.003, 0.0055)
                    M.tri(m["rostlauf"], (xc - bw_, yr - 0.01, zc + 0.0002), (xc + bw_, yr - 0.01, zc + 0.0002), (xc + dx_, yr - 0.01 - L_, zc + 0.0002),
                          uvs=((0.45, 0.0), (0.55, 0.0), (0.5, L_ / 0.4)), hint=np.array([0, 0, 1.0]))
        if rng.random() < (0.25 if variante != "verzinkt" else 0.08) and bw > 0.5 and not pal:     # Flickblech ueber Stoss oder Loch
            pb = names[rng.choice(len(names), p=wts)]; ps, pk, pn, pa = BLECHE[pb]
            px = x + rng.uniform(-0.15, bw - 0.35); py = rng.uniform(0.3, 1.1); ph = rng.uniform(0.4, 0.7); pw_ = rng.uniform(0.35, 0.55)
            blech(M, m[pb], pk, pn, pa * 0.8, max(x0, px), min(x1, px + pw_), py, py + ph, py + ph + rng.uniform(-0.05, 0.05), zo + 0.036, rng, rau=rau)
            for xx in (max(x0, px) + 0.04, min(x1, px + pw_) - 0.04):
                for yy in (py + 0.05, py + ph - 0.05):
                    c = np.array([xx, yy, zo + 0.036 + pa * 0.8 + 0.0004])
                    M.tube(m["scheibe"], c, c + np.array([0, 0, 0.002]), 0.01, segs=10, col=False)
                    M.tube(m["schraube"], c + np.array([0, 0, 0.002]), c + np.array([0, 0, 0.007]), 0.006, segs=6, col=False)
        # jedes Blech leicht schief: in der Ebene (+-1,2 Grad) und oben nach aussen/innen gekippt (+-1,5 Grad), um die Unterkante;
        # Schrauben, Laeufer und Flicken haengen am Blech (gleiche Drehung)
        az = 0.0 if (rand_l or rand_r) else math.radians(rng.uniform(-1.2, 1.2)); ax = math.radians(rng.uniform(-1.5, 1.5) * (1.6 if zust != "heil" else 1.0))
        if pal: az = 0.0; ax *= 0.3
        cxm = (max(x0, x_a) + x + bw) / 2
        Rz = np.array([[math.cos(az), -math.sin(az), 0], [math.sin(az), math.cos(az), 0], [0, 0, 1]])
        Rx = np.array([[1, 0, 0], [0, math.cos(ax), -math.sin(ax)], [0, math.sin(ax), math.cos(ax)]])
        Rr = Rx @ Rz; piv = np.array([cxm, y0, zo])
        M.xform(mk, Rr, piv - Rr @ piv)
        x += bw; k += 1


def baue(variante, form, lage, zust, out):
    global H
    zf = LAGEN[lage]; w = FORMEN[form]; H = 3.0 if form.endswith("x3") else 2.0
    nm = "ls_block_zaun_wellblech_%s_%s_%s%s" % (variante, form, lage, "" if zust == "heil" else "_" + zust)
    rng = np.random.default_rng(zlib.crc32(repr((variante, form, zust)).encode()))
    m = mats(zust); M = Mesh(); GRENZE["x"] = (-w / 2, w / 2) if not form.startswith("ecke") else (-0.5, 0.5)
    if form.startswith("gerade") or form.startswith("ende"):
        x0, x1 = -w / 2, w / 2
        pfosten(M, m, x0 + 0.035, zf)
        if w == 2: pfosten(M, m, 0.0, zf)
        if form.startswith("ende"): pfosten(M, m, x1 - 0.035, zf); x1e = x1 - 0.035
        else: x1e = x1
        feld(M, m, x0 + 0.005, x1e, zf, rng, "beschaedigt" if zust == "zerstoert" else zust, variante, None)
    else:   # Ecke: Arm entlang x von -0.5 bis zur Ecke (x=zf), Arm entlang -z von der Ecke bis -0.5
        xc = zf
        pfosten(M, m, xc, zf)
        feld(M, m, -0.5, xc - 0.03, zf, rng, "beschaedigt" if zust == "zerstoert" else zust, variante, None)
        mk = M.mark()
        L = zf + 0.5      # Laenge des zweiten Arms (Ecke bis Blockrand -z)
        feld(M, m, -L / 2 + 0.03, L / 2, 0.0, rng, "beschaedigt" if zust == "zerstoert" else zust, variante, None)
        # Arm 2 liegt in seiner eigenen Ebene z=0 (Bleche +z = aussen); drehen: lokales x -> Welt -z, lokales z -> Welt +x
        R = np.array([[0, 0, 1], [0, 1, 0], [-1, 0, 0]], float)
        M.xform(mk, R, (xc, 0.0, zf - L / 2))
    extras = dict(funktion="statisch", form=form, lage=lage, zustand=zust, variante=variante, block_masse=[w, int(H), 1],
                  quellen=["Poly Haven CC0: corrugated_iron_02, rusty_corrugated_iron, worn_corrugated_iron, rusty_painted_metal, green_metal_rust, rust_coarse_01, metal_plate_02, rusty_metal_02"])
    if zust == "zerstoert":       # angefahren/eingedrueckt: Feld steht schief (nicht umgekippt, bleibt in der Zelle; Lord 16.12. 14:07), Bleche fehlen/verbeult
        s_ = -1.0 if zf > 0.01 else (1.0 if zf < -0.01 else (1.0 if rng.random() < 0.5 else -1.0))   # immer zur Zellmitte hin
        raum = 0.47 + abs(zf); a = 0.0 if form.startswith("ecke") else s_ * min(math.radians(rng.uniform(8, 13)), math.asin(min(0.95, raum / (H + 0.1))))
        R = np.array([[1, 0, 0], [0, math.cos(a), -math.sin(a)], [0, math.sin(a), math.cos(a)]], float)
        mk = ({k: 0 for k in M.prims}, 0)
        M.xform(mk, None, (0, 0, -zf)); M.xform(mk, R, (0, 0, zf))
        M.cols[:] = [("box", (-w / 2, w / 2, 0.0, H * 0.95, -0.5, 0.5))]
        extras["zustand_info"] = "eingedrueckt, steht schief, Bleche fehlen"
    gx0, gx1 = GRENZE["x"]
    M.einpassen((gx0, 0.0, -0.5), (gx1, H + 0.015, 0.5), rand=-0.01)   # aufgebogene Ecken/Schieflage bleiben in der Zelle (Vorabpruefung)
    return write_glb(os.path.join(out, nm + ".glb"), nm, M, extras=extras)


if __name__ == "__main__":
    vs = _arg(2, list(VARIANTEN)); fs = _arg(3, list(FORMEN)); ls = _arg(4, list(LAGEN)); zs = _arg(5, ZUSTAENDE)
    log = []
    for v in vs:
        for f in fs:
            for l in ls:
                for z in zs:
                    r = baue(v, f, l, z, OUT); log.append(r)
                    print(r["name"], r["dreiecke"], "Dreiecke", round(r["bytes"] / 1e6, 2), "MB", flush=True)
    os.makedirs(OUT, exist_ok=True); json.dump(log, open(os.path.join(OUT, "p31_log.json"), "w"), indent=1)
