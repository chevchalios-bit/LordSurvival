"""P73 Remaster alter Wellblechzaun 2x2 (alte IDs ls_block_zaun_wellblech_{gerade,ende,ecke}_2x2 und
ls_block_zaun_wellblech_gerade_2x2_flickwerk), Block-Bauer 2, 17.12.; Lord 16.12. 17:36 "alte Bloecke behalten, nur AAA auf 10";
Skill ls-block-remaster; Master v19 Kap. 04c/04d.
Vorlage alt_referenz/ls_block_zaun_wellblech_*.jpg (Merkmale: block_katalog/tore_bb2/MERKMALE_zaun_wellblech_alt.md):
  durchgehendes, eng gesicktes Wellblech (Sickenabstand ~3,3 cm) braun-oliv (Messwert 70/63/51), streifig, schwache Rostflecken,
  Oberkante gerade; dunkle blaugraue Vierkantpfosten (44/49/53) an beiden Enden, etwas hoeher als das Blech;
  innen zwei Riegel und ein Mittelpfosten; ende = Schraegstuetze am Endpfosten auf Betonplatte; ecke = L mit Eckpfosten aussen;
  flickwerk = zwei rotbraune, waagrecht genagelte Brettflicken (76/47/39).
Texturen: ls_wellblech_verzinkt ist unbelegt (nur Messwert) -> CC0 rusty_corrugated_iron (gleiches Sickenraster) per Ton angeglichen;
  ls_stahl_anthrazit = CC0 alu_profil_anthrazit_pulverlack (Original), ls_beton_grau = CC0 ls_beton (Original), Brett = CC0 wood_shutter.
Zustaende: heil (benutzt: Rostflecken, Spritzsaum, einzelne Rostlaeufer), verwittert (mehr Rost/Laeufer, Oberkante unruhig, Moos),
  beschaedigt (Dellen, Ecke unten aufgebogen, Schrauben fehlen), zerstoert (Feld eingedrueckt und schief zur Zellmitte, oberes
  Blechstueck abgerissen und liegt im Feld, Riegel sichtbar; Ecke ohne Schieflage) - alles bleibt in der Zelle (Lord 16.12. 14:07).
IDs: <id> (Grundform = mitte heil) und <id>_<mitte|vorn|hinten>[_zustand]
Aufruf: python p73_zaun_wellblech_alt.py <ausgabe> [formen] [lagen] [zustaende]"""
import zlib, os, sys, math
import numpy as np
os.environ["LS_COLNAME"] = "-colonly"
from glbbau import Mesh, write_glb
import phmat as PH
import p31_zaun_wellblech as P31
import io
from PIL import Image, ImageDraw, ImageFilter
from glbbau import Mat
from p39_fluegeltor_holz import FUGE_U, KACHEL as HK
_C = {}

OUT = sys.argv[1] if len(sys.argv) > 1 else "/tmp/p73"
def _arg(i, alle): return sys.argv[i].split(",") if len(sys.argv) > i and sys.argv[i] else alle

FORMEN = {"gerade": "ls_block_zaun_wellblech_gerade_2x2", "ende": "ls_block_zaun_wellblech_ende_2x2",
          "ecke": "ls_block_zaun_wellblech_ecke_2x2", "flickwerk": "ls_block_zaun_wellblech_gerade_2x2_flickwerk"}
ALT_M = {"gerade": [2.08, 2.111, 0.095], "ende": [2.24, 2.111, 1.04], "ecke": [2.08, 2.111, 2.04], "flickwerk": [2.08, 2.111, 0.115]}
LAGEN = {"mitte": 0.0, "vorn": 0.44, "hinten": -0.44}
ZUSTAENDE = ["heil", "verwittert", "beschaedigt", "zerstoert"]
ST = {"heil": 0, "verwittert": 1, "beschaedigt": 2, "zerstoert": 3}
KACHEL, NS, AMP = 2.0, 61, 0.006            # rusty_corrugated_iron: 61 Sicken je 2-m-Kachel = 3,3 cm wie alt
PB = 0.07                                   # Pfosten 70 mm Vierkant
HP, HB = 2.0, 1.95                          # Pfostenkopf (mit Kappe), Blechoberkante
RIEGEL = (0.32, 1.56)
TQ = ("fab-angeglichen:rusty_corrugated_iron (ls_wellblech_verzinkt Herkunft unbelegt, Ton auf Messwert 70/63/51), "
      "cc0:alu_profil_anthrazit_pulverlack (= ls_stahl_anthrazit), cc0:ls_beton (= ls_beton_grau), "
      "fab-angeglichen:weathered_planks (ls_holz_alt unbelegt, Anstrich auf Messwert 76/47/39), cc0:stahl_verzinkt_rostadern")


def mats(zust):
    st = ST[zust]; v = st > 0
    blech = PH.mat("rusty_corrugated_iron", KACHEL, name="ls_wbz_blech_%d" % st, tint=(92, 85, 72), n=1024, metal=0.55,
                   dunkel=(1.0, 0.92, 0.9, 0.86)[st], rost_von="rusty_metal_02", rost=(0.2, 0.44, 0.52, 0.6)[st], rost_fein=(3, 2, 2, 2)[st], rost_ton=0.75,
                   flach=0.5, saat=7 + st, rough_add=0.05)
    pf = PH.mat("alu_profil_anthrazit_pulverlack", 1.0, name="ls_wbz_pfosten_%d" % min(st, 2), tint=(44, 50, 58), n=512, metal=0.45,
                flach=0.3, rost_von="rusty_metal_02" if v else None, rost=0.3, rost_fein=2, rost_ton=0.6, rost_flecken=0.12 if v else 0.0,
                saat=31, rost_farbe=(0.3, 0.22, 0.18) if v else None)
    beton = PH.mat("ls_beton", 1.0, name="ls_wbz_beton", n=512, metal=0.0, dunkel=0.95)
    m = dict(st=st, blech=blech, pf=pf, beton=beton, schmutz=P31.schmutzmaske(zust),
             schraube=PH.farbe("ls_wbz_schraube", (128, 128, 124) if not v else (104, 92, 80), rough=0.45, metal=1.0),
             scheibe=PH.farbe("ls_wbz_dichtscheibe", (30, 30, 29), rough=0.8, metal=0.0),
             nagel=PH.farbe("ls_wbz_nagel", (64, 52, 43), rough=0.7, metal=0.5),
             rostlauf=PH.farbe("ls_wbz_rostlaeufer", (84, 48, 30), rough=0.85, metal=0.1),
             rostflach=PH.farbe("ls_wbz_rostflach", (62, 44, 32), rough=0.9, metal=0.05),
             moos=PH.farbe("ls_wbz_moos", (62, 74, 36), rough=0.95, metal=0.0),
             loch=PH.farbe("ls_wbz_loch", (14, 12, 11), rough=0.9, metal=0.0))
    m["moos"].double = True
    return m


def pfosten(M, m, x, z, y1=HP, kappe=True):
    """Vierkantpfosten 70 mm, Mitte (x, z), mit Kopfplatte; steht im Boden (kein Fuss sichtbar, wie alt)."""
    h = PB / 2
    M.box(m["pf"], x - h, x + h, -0.02, y1 - 0.006, z - h, z + h, ch=0.004)
    if kappe: M.box(m["pf"], x - h - 0.003, x + h + 0.003, y1 - 0.006, y1, z - h - 0.003, z + h + 0.003, ch=0.002, col=False)


def laeufer(M, m, x, y, z, L, rng, breit=1.0, mat="rostlauf"):
    bw = rng.uniform(0.003, 0.006) * breit; dx = rng.uniform(-0.004, 0.004)
    M.tri(m[mat], (x - bw, y, z), (x + bw, y, z), (x + dx, y - L, z), uvs=((0.45, 0.0), (0.55, 0.0), (0.5, L / 0.4)), hint=np.array([0, 0, 1.0]))


def blech2(M, m, x0, x1, y0, y1, z, rng, delle, rau, schmutz, zack="", ny=None):
    """Wellblechstueck wie P31.blech, zusaetzlich gezackte Risskanten: zack enthaelt l/r/u/o (links/rechts/unten/oben)
    = Saegezahn-Abriss 0,6-2,5 cm je Stuetzstelle; die Sicken laufen ueber die echte x-Lage."""
    if not zack:
        return P31.blech(M, m["blech"], KACHEL, NS, AMP, x0, x1, y0, y1, y1 + rng.uniform(-0.004, 0.004), z, rng, delle, None, rau=rau, schmutz=schmutz)
    P = KACHEL / NS
    if ("l" in zack or "r" in zack) and x1 - x0 > 6 * P and ny is None:     # nur ein schmaler Randstreifen bekommt viele Zeilen (Dreiecke sparen)
        rest = zack.replace("l", "").replace("r", ""); xa, xb = x0, x1
        if "l" in zack: blech2(M, m, x0, x0 + 2 * P, y0, y1, z, rng, delle, rau, schmutz, rest + "l"); xa = x0 + 2 * P
        if "r" in zack: blech2(M, m, x1 - 2 * P, x1, y0, y1, z, rng, delle, rau, schmutz, rest + "r"); xb = x1 - 2 * P
        return blech2(M, m, xa, xb, y0, y1, z, rng, delle, rau, schmutz, rest or "-", ny=8)
    nx = max(6, int((x1 - x0) / P * 6)); ny = ny or (max(10, int((y1 - y0) / 0.035)) if ("l" in zack or "r" in zack) else 8)
    zz_ = lambda n: rng.uniform(0.006, 0.025, n) * (rng.random(n) < 0.7)
    jo = zz_(nx + 1) if "o" in zack else rng.normal(0, 0.002, nx + 1); ju = zz_(nx + 1) if "u" in zack else np.zeros(nx + 1)
    jl = zz_(ny + 1) if "l" in zack else np.zeros(ny + 1); jr = zz_(ny + 1) if "r" in zack else np.zeros(ny + 1)
    du, dv = rng.uniform(0, 1), rng.uniform(0, 1)
    for off, sgn in ((0.0, 1.0), (-0.0009, -1.0)):
        Pg = []; UV = []
        for j in range(ny + 1):
            t = j / ny; rp = []; ru = []
            for i in range(nx + 1):
                s_ = i / nx; xa = x0 + jl[j]; xb = x1 - jr[j]; x = xa + (xb - xa) * s_
                yb = y0 + ju[i]; yt = y1 - jo[i]; y = yb + (yt - yb) * t
                zz = z + AMP * math.sin(2 * math.pi * x / P) + off + (delle(x, y) if delle else 0.0)
                rp.append(np.array([x, y, zz])); ru.append((x / KACHEL + du, -(y / KACHEL + dv)))
            Pg.append(rp); UV.append(ru)
        M.gitter(m["blech"], Pg, UV, hint=np.array([0, 0, sgn]))
    if schmutz:
        sm, sh = schmutz; su = rng.uniform(0, 1); xs = np.linspace(x0 + jl[0], x1 - jr[0], nx + 1); Pg = []; UV = []
        for j in range(4):
            rp = []; ru = []
            for i in range(nx + 1):
                yb = y0 + ju[i]; yy = yb + sh * j / 3
                zz = z + AMP * math.sin(2 * math.pi * xs[i] / P) + 0.0012 + (delle(xs[i], yy) if delle else 0.0)
                rp.append(np.array([xs[i], yy, zz])); ru.append((xs[i] / 1.2 + su, 1 - (yy - yb) / 0.4))
            Pg.append(rp); UV.append(ru)
        M.gitter(sm, Pg, UV, hint=np.array([0, 0, 1.0]))


def feld(M, m, x0, x1, zf, rng, zust, mitte=True, flick=False, riss=None):
    """Zaunfeld lokal entlang x (x0..x1 = Innenkanten der Pfosten), Blechebene zf..zf+AMP (Sicken nach +z = aussen),
    Riegel/Mittelpfosten innen (zf-0.045..zf). riss: (x_a, x_b, y_riss) oberer Blechteil fehlt dort (zerstoert)."""
    st = m["st"]; P = KACHEL / NS
    for yr in RIEGEL:                                                    # Riegel 60x40, innen direkt hinter dem Blech
        M.box(m["pf"], x0, x1, yr, yr + 0.06, zf - 0.042, zf - 0.002, ch=0.003)
    if mitte and x1 - x0 > 1.2:
        xm = (x0 + x1) / 2; M.box(m["pf"], xm - 0.03, xm + 0.03, -0.02, HB - 0.03, zf - 0.044, zf - 0.002, ch=0.003)
    # Bleche: zwei Tafeln je 2 m (eine Sicke Ueberlappung), Oberkante gerade
    L = x1 - x0; nb = max(1, int(round(L / 1.0))); bw = L / nb
    for k in range(nb):
        a = x0 + k * bw - (0.0 if k == 0 else P); b = x0 + (k + 1) * bw
        zo = zf + AMP + 0.001 + (k % 2) * 0.0075
        delle = None
        if st >= 2:                                                      # 1-2 Dellen je Tafel, druecken die Sicken flach
            dl = []
            for _ in range(int(rng.integers(1, 3))):
                dl.append((rng.uniform(a + 0.2, b - 0.2), rng.uniform(0.75, 1.5), rng.uniform(0.035, 0.06) * (1.0 if st == 2 else 1.6),
                           rng.uniform(0.18, 0.3), rng.uniform(0.22, 0.36)))
            delle = lambda xx, yy, dl=dl: sum(-d * f - AMP * math.sin(2 * math.pi * xx / P) * 0.9 * min(1.0, 1.6 * f)
                                               for (cx, cy, d, rx, ry) in dl for f in [max(0.0, 1 - math.hypot((xx - cx) / rx, (yy - cy) / ry)) ** 1.2])
        elif st == 1 and rng.random() < 0.5:
            cx, cy = rng.uniform(a + 0.2, b - 0.2), rng.uniform(0.3, 0.9)
            delle = lambda xx, yy, cx=cx, cy=cy: -0.015 * max(0.0, 1 - math.hypot((xx - cx) / 0.25, (yy - cy) / 0.3)) ** 1.5
        top = HB + rng.uniform(-0.006, 0.004); rau = (0.08, 0.35, 0.5, 0.9)[st]
        if riss and a < riss[1] and b > riss[0]:
            top = riss[2]; rau = 1.6
        sh = (0.16, 0.26, 0.3, 0.32)[st]
        lappen = None
        if st >= 2 and k == nb - 1:                                      # untere Ecke losgerissen und nach aussen aufgebogen, Riss gezackt
            xs = b - rng.uniform(0.34, 0.42); yl = rng.uniform(0.62, 0.72); lappen = (xs, yl)
            # linke Tafel laeuft eine Sicke unter Rest und Lappen (dahinter), oberer Rest mit gezackter Abrisskante unten,
            # Lappen mit gezacktem Rand links/oben nach aussen gebogen: dahinter Riegel und Durchblick (Loch)
            blech2(M, m, a, xs + P, 0.03, top, zo, rng, delle, rau, (m["schmutz"], sh))
            blech2(M, m, xs, b, yl, top, zo + 0.0035, rng, delle, rau, None, zack="u")
            up = 0.15 if st == 2 else 0.2
            bieg = lambda xx, yy, xs=xs, yl=yl, b=b, up=up, d0=delle: (d0(xx, yy) if d0 else 0.0) + up * ((xx - xs) / (b - xs)) ** 1.4 * max(0.0, 1 - yy / yl) ** 1.1
            blech2(M, m, xs + 1.5 * P, b, 0.03, yl - 0.012, zo + 0.0035, rng, bieg, rau, (m["schmutz"], sh), zack="lo", ny=14)
        else:
            blech2(M, m, a, b, 0.03, top, zo, rng, delle, rau, (m["schmutz"], sh))
        # Schrauben auf den Sickenbergen je Riegel (fehlen teils ab beschaedigt), Rostlaeufer darunter
        for yr in [r + 0.03 for r in RIEGEL]:
            if yr > top - 0.03: continue
            for xx in np.arange(a + 0.05, b - 0.04, 3 * P):
                xc = P * (round(xx / P - 0.25) + 0.25)
                zc = zo + AMP + 0.0004 + (delle(xc, yr) if delle else 0.0)
                if lappen and xc > lappen[0] - 0.01 and yr < lappen[1]:   # am Lappen: Schraube ausgerissen, Loch im Riegel + Rostring
                    M.tube(m["loch"], (xc, yr, zf - 0.0015), (xc, yr, zf - 0.001), 0.0042, segs=8, col=False)
                    M.tube(m["rostlauf"], (xc, yr, zf - 0.0019), (xc, yr, zf - 0.0016), 0.009, segs=8, col=False)
                    continue
                if st >= 2 and rng.random() < 0.18 * (st - 1):
                    M.tube(m["loch"], (xc, yr, zc - 0.0002), (xc, yr, zc + 0.0003), 0.0035, segs=6, col=False)      # leeres Schraubloch
                    continue
                M.tube(m["schraube"], (xc, yr, zc - 0.001), (xc, yr, zc + 0.0022), 0.0055, segs=6, col=False)
                if rng.random() < (0.12, 0.35, 0.4, 0.45)[st]:
                    laeufer(M, m, xc, yr - 0.01, zc + 0.0003, rng.uniform(0.04, 0.12) * (1 + st * 0.6), rng)
    if st:                                                               # Rostlaeufer von der Oberkante (Wasser laeuft an den Sicken ab)
        for _ in range((0, 16, 20, 24)[st]):
            xc = P * (round(rng.uniform(x0 + 0.05, x1 - 0.05) / P - 0.25) + 0.25)
            if riss and riss[0] - 0.02 < xc < riss[1] + 0.02: continue
            k = min(nb - 1, max(0, int((xc - x0) / bw))); zo = zf + AMP + 0.001 + (k % 2) * 0.0075
            laeufer(M, m, xc, HB - 0.015, zo + AMP + 0.0004, rng.uniform(0.1, 0.5), rng, breit=2.2)
    if flick:
        flicken(M, m, rng, zf + 0.0075 + 2 * AMP + 0.002)
    M.cols.append(("box", (x0, x1, 0.0, HB, zf - 0.045, zf + 0.022)))


def flickholz(st):
    """Brettflicken: Scan weathered_planks (Maserung) unter rotbraunem Anstrich wie alt (76/47/39), matt/kreidig,
    an Rissen und in Feldern abgeplatzt (graues Holz), dunkle Trockenrisse; verwittert ausgeblichen und mehr Abplatzer."""
    key = ("flickholz", st)
    if key in _C: return _C[key]
    al, nm, arm = PH.lade("weathered_planks"); N = 1024
    a = np.asarray(al.resize((N, N), Image.LANCZOS), np.float32); lum = a.mean(2); lum = lum / np.median(lum)
    k = math.log(0.72) / math.log(max(0.2, float(np.quantile(lum, 0.1)))); lum = np.clip(lum, 0.05, 3) ** k
    lum = np.where(lum > 1.2, 1.2 + (lum - 1.2) * 0.25, lum)
    rng = np.random.default_rng(zlib.crc32(("p73holz%d" % st).encode()))
    def rausch(c):
        return np.asarray(Image.fromarray((rng.random(c) * 255).astype(np.uint8)).resize((N, N), Image.BICUBIC), np.float32) / 255
    holz = np.array((88, 82, 76), np.float32) * lum[..., None] * (1 + (rausch((4, 12)) - 0.5) * 0.18)[..., None]     # graues Holz unter der Farbe
    # rotbrauner Anstrich wie alt (Messwert 76/47/39 im Spielbild), matt und kreidig; verwittert ausgeblichen
    ft = np.array(((100, 60, 49), (116, 82, 70))[min(st, 1)], np.float32)
    kreide = 1 + (rausch((30, 90)) - 0.5) * 0.22 + (rausch((6, 20)) - 0.5) * 0.12
    farbe_c = ft * (0.82 + 0.18 * lum[..., None]) * kreide[..., None]
    # Abplatzer: Rauschfelder + entlang der Trockenrisse (unten gezeichnet) -> graues Holz sichtbar
    chip = rausch((40, 120)) * 0.6 + rausch((12, 36)) * 0.4
    deck = (chip < (0.66, 0.52)[min(st, 1)]).astype(np.float32)
    rissm = Image.new("L", (N, N), 0); dr = ImageDraw.Draw(rissm)
    risse = []
    for _ in range(int(150 + 80 * st)):
        x, y = rng.uniform(0, N), rng.uniform(0, N); L = rng.uniform(25, 140)
        pts = [(x + rng.normal(0, 1.2) * j / 4, y + L * j / 4) for j in range(5)]; risse.append(pts)
        dr.line(pts, fill=255, width=int(rng.integers(5, 11)))
    rissm = np.asarray(rissm.filter(ImageFilter.GaussianBlur(2.5)), np.float32) / 255 * (rausch((20, 60)) > 0.35)
    deck = np.clip(deck - rissm * 1.4, 0, 1)
    deck = np.asarray(Image.fromarray((deck * 255).astype(np.uint8)).filter(ImageFilter.GaussianBlur(0.8)), np.float32)[..., None] / 255
    col = holz * (1 - deck) + farbe_c * deck
    lay = Image.new("RGBA", (N, N), (0, 0, 0, 0)); d = ImageDraw.Draw(lay)
    for pts in risse:
        d.line(pts, fill=(30, 24, 20, int(rng.uniform(120, 230))), width=int(rng.integers(1, 3)))
    c = Image.fromarray(np.clip(col, 0, 255).astype(np.uint8)).convert("RGBA")
    c = Image.alpha_composite(c, lay.filter(ImageFilter.GaussianBlur(0.7))).convert("RGB")
    rough = np.asarray(arm.resize((N, N)), np.uint8).copy(); rough[..., 2] = 0; rough[..., 1] = np.clip(rough[..., 1].astype(int) + 30, 0, 255); rough[..., 1] = np.maximum(rough[..., 1], (deck[..., 0] * 225).astype(np.uint8))
    m = Mat("ls_wbz_flickholz_%d" % min(st, 1), "x", custom=(PH._jpg(c, N, 90), PH._jpg(nm.resize((N, N)), N, 90), PH._jpg(Image.fromarray(rough), N, 88)),
            metal=1.0, rough=1.0, uv=1.0 / HK)
    m.noatlas = True; _C[key] = m
    return m


def flicken(M, m, rng, zb):
    """Zwei Brettflicken aus Altholz, waagrecht genagelt (alt: unten links 4 Bretter, oben rechts 4 Bretter, teils gestossen);
    je Flicken ein Brett schief, Nagelkoepfe mit Rostlaeufern auf Brett und Blech darunter."""
    st = m["st"]; ho = flickholz(st); LT = 0.02
    for (xa, xb, ya) in ((-0.93, -0.33, 0.58), (0.12, 0.72, 1.2)):
        schief = int(rng.integers(0, 4))
        for i in range(4):
            y = ya + i * 0.112 + rng.normal(0, 0.004); bh = rng.uniform(0.082, 0.098)
            stoss = rng.random() < 0.45                                        # Brett aus zwei Stuecken (wie alt)
            stuecke = [(xa + rng.uniform(-0.04, 0.02), xb + rng.uniform(-0.02, 0.05))]
            if stoss:
                xs = rng.uniform(xa + 0.2, xb - 0.2); stuecke = [(stuecke[0][0], xs - 0.005), (xs + 0.005, stuecke[0][1])]
            for (p, q) in stuecke:
                q = min(q, 0.93); ln = q - p
                slot = int(rng.integers(0, 9)); u0 = (FUGE_U + slot / 9.0) * HK + 0.014 + rng.uniform(0, 2.0 / 9 - 0.03 - bh)
                zo_ = u0 + bh * 0.3                                             # Seitenflaechen (u = z) zeigen Brettinneres, nicht die Fuge
                mk = M.mark()
                M.box(ho, u0, u0 + bh, 0.2, 0.2 + ln, zo_, zo_ + LT, ch=0.003, col=False)
                a = math.radians(rng.uniform(4.0, 7.0) * (1 if rng.random() < 0.5 else -1)) if i == schief else math.radians(rng.uniform(-1.0, 1.0))
                R = np.array([[0, 1, 0], [-1, 0, 0], [0, 0, 1.0]]); Ra = np.array([[math.cos(a), -math.sin(a), 0], [math.sin(a), math.cos(a), 0], [0, 0, 1]])
                M.xform(mk, None, (-u0 - bh / 2, -0.2, -zo_)); M.xform(mk, Ra @ R, (p, y + bh / 2, zb))
                for xn in (p + 0.03, q - 0.03):                                   # je Ende zwei Naegel, Rostlaeufer auf Brett und Blech
                    for dy in (-0.024, 0.024):
                        yc = y + bh / 2 + dy + math.tan(a) * (xn - p)
                        c = np.array([xn, yc, zb + LT])
                        M.tube(m["nagel"], c - np.array([0, 0, 0.001]), c + np.array([0, 0, 0.0018]), 0.0048, segs=6, col=False)
                        if rng.random() < (0.55, 0.75)[min(st, 1)]:
                            laeufer(M, m, xn, yc - 0.006, zb + LT + 0.0003, rng.uniform(0.015, 0.035), rng)
                    if rng.random() < (0.6, 0.85)[min(st, 1)]:                  # Rost vom Nagel laeuft unter dem Brett aufs Blech
                        laeufer(M, m, xn + rng.uniform(-0.01, 0.01), y + math.tan(a) * (xn - p) + 0.004, zb - 0.0012, rng.uniform(0.03, 0.07), rng, breit=1.3, mat="rostflach")


def strebe(M, m, x, zf, sz, rng, zust):
    """Schraegstuetze am Endpfosten (Vierkant 50 mm) auf Betonplatte, zeigt nach sz (+1/-1) in die Zelle."""
    zz = zf + sz * (0.47 + abs(zf) - 0.2) if abs(zf) > 0.01 else zf + sz * 0.3
    zz = float(np.clip(zz, -0.32, 0.32))
    p0 = np.array([x, 1.62, zf + sz * 0.035]); p1 = np.array([x, 0.09, zz])
    d = p1 - p0; L = np.linalg.norm(d); e = d / L
    mk = M.mark(); M.box(m["pf"], -0.025, 0.025, 0.0, L, -0.025, 0.025, ch=0.003, col=False)
    yax = -e; zax = np.array([1.0, 0, 0]); xax = np.cross(yax, zax)
    R = np.stack([xax, yax, zax], 1); M.xform(mk, R, p1)
    M.box(m["pf"], x - 0.04, x + 0.04, 1.58, 1.68, zf + sz * 0.035, zf + sz * 0.041, ch=0.001, col=False)      # Anschlusslasche
    M.box(m["beton"], x - 0.17, x + 0.17, 0.0, 0.07, zz - 0.13, zz + 0.13, ch=0.012)                        # Betonplatte (alt: lose Platte)
    M.box(m["pf"], x - 0.05, x + 0.05, 0.07, 0.075, zz - 0.05, zz + 0.05, ch=0.001, col=False)
    for dx in (-0.032, 0.032):
        M.tube(m["schraube"], (x + dx, 0.075, zz), (x + dx, 0.085, zz), 0.007, segs=6, col=False)
    M.cols.append(("box", (x - 0.17, x + 0.17, 0.0, 0.07, zz - 0.13, zz + 0.13)))


def moos(M, m, x0, x1, zf, rng, n):
    for _ in range(n):
        x = rng.uniform(x0, x1); w = rng.uniform(0.05, 0.14); h = rng.uniform(0.03, 0.08)
        for s in (1, -1):
            z = zf + s * rng.uniform(0.012, 0.02)
            M.tri(m["moos"], (x - w / 2, 0.0, z), (x + w / 2, 0.0, z), (x + rng.uniform(-0.02, 0.02), h, z), hint=np.array([0, 0, s]))


def liegendes_stueck(M, m, xa, xb, zc, rng):
    """Abgerissenes Blechstueck liegt flach im Feld (zerstoert): gebaut senkrecht, dann gekippt, bleibt in der Zelle."""
    mk = M.mark()
    w = min(0.8, xb - xa); x0 = rng.uniform(xa, xb - w)
    P31.blech(M, m["blech"], KACHEL, NS, AMP, x0, x0 + w, 0.0, 0.5, 0.48, 0.0, rng, rau=1.8)
    M.cols.pop()
    a = math.radians(rng.uniform(76, 84)) * (1 if zc < 0 else -1)
    R = np.array([[1, 0, 0], [0, math.cos(a), -math.sin(a)], [0, math.sin(a), math.cos(a)]])
    M.xform(mk, R, (0.0, 0.035, zc))


def baue(form, lage, zust, out, grund=False):
    idb = FORMEN[form]; zf = LAGEN[lage]; st = ST[zust]
    if grund and form == "ecke": zf = LAGEN["vorn"]                            # alte Ecke: Arme ueber die ganzen 2 m (Ecke an der Zellkante, alt 2,08 x 2,04)
    nm = idb if grund else "%s_%s%s" % (idb, lage, "" if zust == "heil" else "_" + zust)
    rng = np.random.default_rng(zlib.crc32(repr(("p73", form, lage, zust)).encode()))
    m = mats(zust); M = Mesh()
    sz = -1.0 if zf > 0.01 else (1.0 if zf < -0.01 else -1.0)                  # Richtung Zellmitte (innen)
    xi = 1.0 - PB - 0.004                                                       # Innenkante Endpfosten
    if form != "ecke":
        riss = None
        if st == 3: xa = rng.uniform(0.0, 0.25); riss = (xa, xa + 0.9, rng.uniform(1.0, 1.25))
        for sg in (-1, 1): pfosten(M, m, sg * (1.0 - PB / 2 - 0.004), zf - 0.01)
        feld(M, m, -xi, xi, zf, rng, zust, flick=form == "flickwerk", riss=riss)
        if form == "ende": strebe(M, m, xi + PB / 2, zf, sz, rng, zust)
        if st: moos(M, m, -0.95, 0.95, zf, rng, 6 * st)
        bm = [2, 2, 1]; lo, hi = (-1.0, -0.02, -0.5), (1.0, 2.0, 0.5)
        if st == 3:
            raum = 0.45 + abs(zf); a = sz * min(math.radians(rng.uniform(8, 11)), math.asin(min(0.95, raum / 2.1)))
            R = np.array([[1, 0, 0], [0, math.cos(a), -math.sin(a)], [0, math.sin(a), math.cos(a)]])
            mk = ({k: 0 for k in M.prims}, 0); M.xform(mk, None, (0, 0, -zf)); M.xform(mk, R, (0, 0, zf))
            M.cols[:] = [("box", (-1.0, 1.0, 0.0, 1.85, -0.5, 0.5))]
            liegendes_stueck(M, m, riss[0], riss[1], zf + sz * 0.25, rng)
    else:
        c = 0.5 + zf                                                            # Ecke im (+x,+z)-Feld, Lage wie im Einzelfeld
        xi2 = c - 0.01 - PB / 2                                                 # Innenkante Eckpfosten (Blech endet dort)
        pfosten(M, m, c - 0.01, c - 0.01)
        pfosten(M, m, -1.0 + PB / 2 + 0.004, c - 0.01)
        riss = None
        if st == 3: riss = (-0.7, 0.1, rng.uniform(1.0, 1.25))
        feld(M, m, -1.0 + PB + 0.004, xi2, c, rng, zust, riss=riss)
        mk = M.mark()
        pfosten(M, m, 1.0 - PB / 2 - 0.004, 0.0 - 0.01)                        # Arm 2 lokal: x = Welt -z (Endpfosten bei Welt z=-0.96)
        feld(M, m, -xi2, 1.0 - PB - 0.004, 0.0, rng, "beschaedigt" if st == 3 else zust)
        if st: moos(M, m, -xi2, 0.95, 0.0, rng, 4 * st)
        R = np.array([[0, 0, 1], [0, 1, 0], [-1, 0, 0]], float)                # lokal x -> Welt -z, lokal z -> Welt +x
        M.xform(mk, R, (c, 0.0, 0.0))
        if st: moos(M, m, -0.95, xi2, c, rng, 4 * st)
        if st == 3: liegendes_stueck(M, m, -0.7, 0.1, c - 0.45, rng)
        bm = [2, 2, 2]; lo, hi = (-1.0, -0.02, -1.0), (1.0, 2.0, 1.0)
    extras = dict(funktion="statisch", form="gerade" if form == "flickwerk" else form, variante="flickwerk" if form == "flickwerk" else "alt",
                  lage=lage, zustand=zust, block_masse=bm, remaster_von_alt=True, alt_masse_m=ALT_M[form], textur_quelle=TQ,
                  quellen=["Poly Haven CC0 rusty_corrugated_iron, rusty_metal_02, weathered_planks; CC0 alu_profil_anthrazit_pulverlack, ls_beton (aus alten GLBs)"])
    if st == 3: extras["zustand_info"] = "eingedrueckt und schief zur Zellmitte, oberes Blechstueck abgerissen und liegt im Feld" if form != "ecke" else "Arme verbeult, Blech oben abgerissen, Stueck liegt innen"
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
