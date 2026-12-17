"""P70 Remaster alte Holz-Zauntore (alte IDs ls_block_zauntor_holz_{1x1,2x1}_mitte), Block-Bauer 2, 17.12.;
Lord 16.12. 17:36 "alte Bloecke behalten, nur AAA auf 10"; Skill ls-block-remaster; Master v19 Kap. 04c/04d.
Vorlage alt_referenz/ls_block_zauntor_holz_{1x1,2x1}_mitte.jpg (alt 1,00 x 1,00 x 0,10 bzw. 2,00 x 1,00 x 0,095):
braun lasierte Staketen mit Dreieckspitze (Messwert alt 96/70/55), ~0,10-0,115 m Teilung, zwei Riegel + Z-Strebe hinten,
Nagelreihe sichtbar auf den Riegeln, zwei dunkle Vierkantpfosten etwas hoeher als das Tor mit grauer Pyramidenkappe,
dunkle Baender am Pfosten; 1x1 ein Fluegel, 2x1 zwei Fluegel (Mittelanschlag).
Textur: Poly Haven CC0 wood_shutter (Quelle der alten holz_zaun-Textur), jede Latte an einer Brettmitte des Scans, Nagelreihe
des Scans faellt auf die Riegel. Zustaende heil (benutzt), verwittert (ausgeblichen, Feuchte/Moos unten, Rostlaeufer),
beschaedigt (Latte fehlt/gebrochen/haengt, Stueck am Boden, Tor geht noch), zerstoert (oberes Band ausgerissen, Fluegel
abgesackt und verkantet, viele Latten weg, statisch, bleibt in der Zelle).
IDs: <id> (Grundform = mitte heil) und <id>_<mitte|vorn|hinten>[_zustand]; animiert: Knoten blatt (+ blatt2), Clips open/close.
Aufruf: python p70_zauntor_holz_alt.py <ausgabe> [formen] [lagen] [zustaende]"""
import zlib, os, sys, math
import numpy as np
from PIL import Image, ImageDraw, ImageFilter
os.environ["LS_COLNAME"] = "-col"
from glbbau import Mesh, write_glb, Mat
import phmat as PH
from p60_holztuer_alt import aufleger
from p67_zaun_holz_alt import keil, feuchte, laeufer
from p46_stahltuer_alt import merge

OUT = sys.argv[1] if len(sys.argv) > 1 else "/tmp/p70"
def _arg(i, alle): return sys.argv[i].split(",") if len(sys.argv) > i and sys.argv[i] else alle

FORMEN = {"1x1": ("ls_block_zauntor_holz_1x1", 1), "2x1": ("ls_block_zauntor_holz_2x1", 2)}
LAGEN = {"mitte": 0.0, "vorn": 0.44, "hinten": -0.44}
ZUSTAENDE = ["heil", "verwittert", "beschaedigt", "zerstoert"]
ST = {"heil": 0, "verwittert": 1, "beschaedigt": 1, "zerstoert": 2}
K = 0.6                                   # wood_shutter-Kachel fuer Latten/Riegel (Bretter ~0,088 m breit)
KP = 0.75                                 # Kachel fuer Pfosten (Brett 0,11 m > Pfosten 0,09)
SEAMS = [0.0, 0.148, 0.295, 0.441, 0.555, 0.703, 0.85, 1.0]     # Brettfugen im Scan (u), aus Spaltenhelligkeit
BRETTER = [0, 1, 2, 4, 5, 6]              # Brett 3 ist zu schmal fuer eine Latte
NAGEL_V = 0.47                            # Nagelreihe im Scan (v von oben)
RY = (0.20, 0.80)                         # Riegelmitten; Abstand = K, damit die Nagelreihe auf beiden Riegeln liegt
DY = ((1 - NAGEL_V) * K - RY[0]) % K       # Hoehenversatz beim Bauen: Nagelreihe -> Riegel
LT = 0.02                                 # Lattendicke, Latten z 0.025..0.045 (aussen)
ZL = 0.025                                # Latten-Rueckseite = Riegel-Vorderseite
RB = 0.025                                # Riegel/Strebe z 0..0.025
PFB = 0.09                                # Pfosten 90 x 90, z -0.045..0.045
_C = {}


def holzbild(st, pf=False):
    """wood_shutter, Ton auf altes Tor (96/70/55) bzw. Pfosten dunkler; verwittert ausgeblichen-grau mit Trockenrissen."""
    key = ("holz", st, pf)
    if key in _C: return _C[key]
    al, nm, arm = PH.lade("wood_shutter"); N = 2048 if not pf else 1024
    a = np.asarray(al.resize((N, N), Image.LANCZOS), np.float32)
    lum = a.mean(2); lum = lum / np.median(lum)
    ziel = np.array([(96, 70, 55), (120, 116, 108), (110, 106, 99)][st], np.float32) * (0.82 if pf else 1.0)
    gain = ziel / a.reshape(-1, 3).mean(0)
    col = 0.55 * a * gain + 0.45 * ziel * lum[..., None]                 # Scan-Chroma halb behalten, Ton/Helligkeit wie alt
    sat = (a.max(2) - a.min(2)) / np.maximum(a.max(2), 1)               # Scan-Naegel (hell, ungesaettigt) dunkel matt rostbraun statt blau glaenzend
    nagel = np.clip((a.mean(2) - 55) / 25, 0, 1) * np.clip((0.3 - sat) / 0.12, 0, 1)
    nagel = np.asarray(Image.fromarray((nagel * 255).astype(np.uint8)).filter(ImageFilter.MaxFilter(9)).filter(ImageFilter.GaussianBlur(1.5)), np.float32)[..., None] / 255
    rng = np.random.default_rng(zlib.crc32(("p70holz%d%d" % (st, pf)).encode()))
    def rausch(c):
        return np.asarray(Image.fromarray((rng.random(c) * 255).astype(np.uint8)).resize((N, N), Image.BICUBIC), np.float32) / 255
    col *= (1 + (rausch((6, 14)) - 0.5) * (0.14 + 0.06 * st))[..., None]     # Lasur ungleich
    if st:                                                                # Lasurreste nur in Vertiefungen, Oberflaeche grau
        rest = np.clip(1.1 - lum, 0, 1)[..., None] * 0.35
        col = col * (1 - rest) + np.array((92, 66, 50), np.float32) * lum[..., None] * rest
    lay = Image.new("RGBA", (N, N), (0, 0, 0, 0)); d = ImageDraw.Draw(lay); s = N / 1024
    for _ in range(int((60 + 90 * st) * (N / 1024) ** 2)):              # Trockenrisse laengs
        x, y = rng.uniform(0, N), rng.uniform(0, N); L = rng.uniform(20, 110) * s
        pts = [(x + rng.normal(0, 1.0) * j / 4, y + L * j / 4) for j in range(5)]
        d.line(pts, fill=(30, 24, 20, int(rng.uniform(90, 200))), width=max(1, int(rng.integers(1, 3) * s * 0.8)))
    for _ in range(int((10 + 25 * st) * (N / 1024) ** 2)):              # ausgewaschene Stellen
        x, y, r = rng.uniform(0, N), rng.uniform(0, N), rng.uniform(6, 18) * s
        d.ellipse((x - r * 0.5, y - r * 2, x + r * 0.5, y + r * 2), fill=(140, 128, 112, int(rng.uniform(20, 50 + 20 * st))))
    nk = np.array([(58, 50, 44), (66, 46, 34), (70, 46, 32)][st], np.float32) * (0.85 + 0.3 * lum[..., None])
    col = col * (1 - nagel) + nk * nagel
    c = Image.fromarray(np.clip(col, 0, 255).astype(np.uint8)).convert("RGBA")
    c = Image.alpha_composite(c, lay.filter(ImageFilter.GaussianBlur(0.7 * s))).convert("RGB")
    rough = np.asarray(arm.resize((N, N)), np.uint8).copy(); rough[..., 2] = 0
    rough[..., 1] = np.clip(rough[..., 1].astype(int) + 15 + 20 * st, 0, 255)
    rough[..., 1] = np.maximum(rough[..., 1], (nagel[..., 0] * 215).astype(np.uint8))
    m = Mat("ls_zauntor_holz_%s%d" % ("pf" if pf else "", st), "x",
            custom=(PH._jpg(c, N, 90), PH._jpg(nm.resize((N, N)), N, 90), PH._jpg(Image.fromarray(rough), N, 88)),
            metal=1.0, rough=1.0, uv=1.0 / (KP if pf else K))
    m.noatlas = True; _C[key] = m
    return m


def mats(zust):
    st = ST[zust]; verw = st > 0
    zink = PH.mat("stahl_verzinkt_rostadern", 1.0, name="ls_zaunholz_zink%s" % ("_alt" if verw else ""), n=512, tint=(176, 179, 178), metal=0.7,
                  ruhig=0.5 if not verw else 0.15, dunkel=1.0 if not verw else 0.85, rost_von="rusty_metal_02" if verw else None, rost=0.22, rost_ton=0.6,
                  rost_farbe=(0.3, 0.22, 0.18) if verw else None)
    eisen = PH.mat("rusty_metal_02", 1.0, name="ls_zauntor_band%s" % ("_alt" if verw else ""), tint=(42, 39, 37), flach=0.5 if not verw else 0.15,
                   n=256, metal=0.5, rough_add=0.2, rost_von="rust_coarse_01" if verw else None, rost=0.3, rost_fein=3, rost_ton=0.7)
    frisch = PH.mat("wood_shutter", 0.6, name="ls_zauntor_bruch", n=512, metal=0.0, tint=(158, 128, 98), flach=0.3)
    gras = PH.farbe("ls_zaunholz_gras", (70, 88, 40), 0.9, 0.0); gras.double = True
    return dict(st=st, holz=holzbild(st), pf=holzbild(st, True), zink=zink, eisen=eisen, frisch=frisch, laeufer=laeufer(),
                feucht=feuchte(max(1, st)), gras=gras)


def latte(M, m, xc, y0, y1, bw, rng, ang=0.0, py=0.0, bruch=None, brett=None, z=0.0):
    """Senkrechte Latte an einer Brettmitte des Scans (u = x vorn, u = z an den Seiten), Spitze oben oder Bruch;
    gedreht um (xc, py) um ang. Latte liegt lokal z ZL+z .. ZL+LT+z."""
    j = int(rng.choice(BRETTER)) if brett is None else brett
    uc = (SEAMS[j] + SEAMS[j + 1]) / 2 * K
    mk = M.mark(); x0, x1 = uc - bw / 2, uc + bw / 2
    ya, yb = y0 + DY - py, (bruch if bruch is not None else y1) + DY - py
    za, zb = uc + 0.013, uc + 0.013 + LT                                 # Seitenflaechen neben der Scan-Nagelreihe (sonst Nagel an der Kante)
    M.box(m["holz"], x0, x1, ya, yb, za, zb, ch=0.002, col=False)
    sp = 0.0
    if bruch is None:
        sp = bw * rng.uniform(0.5, 0.6); xm = uc + rng.normal(0, 0.002)
        for zz, s in ((zb, 1), (za, -1)):
            M.tri(m["holz"], (x0, yb, zz), (x1, yb, zz), (xm, yb + sp, zz), hint=np.array([0, 0, s]))
        for (p, q) in (((x0, yb), (xm, yb + sp)), ((xm, yb + sp), (x1, yb))):
            n = np.array([q[1] - p[1], -(q[0] - p[0]), 0.0]); n = -n if n[1] < 0 else n
            M.quad(m["holz"], (p[0], p[1], za), (q[0], q[1], za), (q[0], q[1], zb), (p[0], p[1], zb), hint=n)
        if m["st"]:                                                     # aufstehende Fasern an der Spitze
            for _ in range(int(rng.integers(1, 2 + m["st"]))):
                xf = rng.uniform(x0 + 0.01, x1 - 0.01); zf_ = rng.uniform(za + 0.003, zb - 0.003)
                yf = yb + sp * (1 - abs(xf - xm) / max(1e-3, bw / 2)) - 0.004
                keil(M, m["holz"], xf - 0.0025, xf + 0.0025, zf_ - 0.0015, zf_ + 0.0015, yf, 1, rng.uniform(0.008, 0.022), xf + rng.normal(0, 0.005), zf_ + rng.normal(0, 0.004))
    else:
        splitter(M, m, x0, x1, yb, 1, za, zb, rng)
    for yr in RY:                                                       # Rostlaeufer unter den Scan-Naegeln (Nagel = Brettmitte)
        yn = yr + DY - py
        if m["st"] and ya < yn < yb and rng.random() < 0.45 + 0.2 * m["st"]:
            L = rng.uniform(0.03, 0.08) * (1 + 0.5 * m["st"]); bb = rng.uniform(0.007, 0.011)
            aufleger(M, m["laeufer"], uc - bb, uc + bb, yn - L, yn + 0.004, zb + 0.0006)
    if ya + py - DY < 0.08:                                             # Feuchte/Schmutz unten (heil nur Spritzschmutz)
        hh = rng.uniform(0.07, 0.11) if m["st"] == 0 else rng.uniform(0.2, 0.34)
        aufleger(M, m["feucht"], x0 + 0.0005, x1 - 0.0005, ya, ya + hh, zb + 0.0004)
        aufleger(M, m["feucht"], x1 - 0.0005, x0 + 0.0005, ya, ya + hh, za - 0.0004)
    M.xform(mk, None, (-uc, -DY, -za + ZL + z))
    if ang: M.xform(mk, np.array([[math.cos(ang), -math.sin(ang), 0], [math.sin(ang), math.cos(ang), 0], [0, 0, 1]]), (0, 0, 0))
    M.xform(mk, None, (xc, py, 0.0))
    return sp


def splitter(M, m, xa, xb, yb, s, zb0, zb1, rng):
    """Gebrochene Lattenkante: Keile ungleich hoch (erster in Brettfarbe), Fasern, helles Hirnholz."""
    w = xb - xa; cuts = np.sort(rng.uniform(0, 1, int(rng.integers(2, 4)))); gr = [0.0] + list(cuts) + [1.0]
    hoch = rng.permutation([0.006, 0.02, 0.045, 0.09, 0.13]); erst = True
    for i, (g0, g1) in enumerate(zip(gr, gr[1:])):
        if g1 - g0 < 0.12: continue
        x0, x1 = xa + w * g0, xa + w * g1; L = hoch[i % 5] * rng.uniform(0.7, 1.3)
        keil(M, m["holz"] if (erst or rng.random() < 0.35) else m["frisch"], x0, x1, zb0 + 0.001, zb1 - 0.001, yb, s, L,
             rng.uniform(x0, x1), rng.uniform(zb0, zb1) + rng.uniform(-0.008, 0.003)); erst = False
    for _ in range(int(rng.integers(2, 4))):
        xf = rng.uniform(xa + 0.004, xb - 0.004); zf = rng.uniform(zb0 + 0.004, zb1 - 0.004)
        keil(M, m["frisch"], xf - 0.0025, xf + 0.0025, zf - 0.0015, zf + 0.0015, yb, s, rng.uniform(0.04, 0.12), xf + rng.normal(0, 0.005), zf + rng.uniform(-0.01, 0.004))
    M.box(m["frisch"], xa + 0.001, xb - 0.001, yb if s > 0 else yb - 0.003, yb + 0.003 if s > 0 else yb, zb0 + 0.0015, zb1 - 0.0015, ch=0.0, col=False)


def balken(M, mat, cx, cy, L, b, z0, z1, ang, rng):
    """Riegel/Strebe mit Laengsmaserung: als senkrechtes Brett an einer Scan-Brettmitte gebaut, um 90 Grad + ang gedreht."""
    j = int(rng.choice(BRETTER)); uc = (SEAMS[j] + SEAMS[j + 1]) / 2 * K; v0 = rng.uniform(0, K) + L / 2
    mk = M.mark(); M.box(mat, uc - b / 2, uc + b / 2, v0 - L / 2, v0 + L / 2, z0, z1, ch=0.003, col=False)
    M.xform(mk, None, (-uc, -v0, 0.0))
    a = ang + math.pi / 2
    M.xform(mk, np.array([[math.cos(a), -math.sin(a), 0], [math.sin(a), math.cos(a), 0], [0, 0, 1]]), (cx, cy, 0.0))


def plan_fuer(zust, n, rng, anteil=1.0):
    ks = list(rng.permutation(n)); p = {}
    wunsch = {"heil": ["schief"], "verwittert": ["schief", "schief"], "beschaedigt": ["fehlt", "bruch", "haengt"]}.get(zust)
    if wunsch is None: wunsch = [("fehlt", "bruch", "haengt", "bruch", "fehlt")[i % 5] for i in range(max(3, int(n * 0.5)))]
    for k, w in zip(ks, wunsch[:max(1, int(round(len(wunsch) * anteil)))]): p[k] = w
    return p


def fluegel(B, m, L, sg, zust, rng, plan, mitte=False, strebe_bruch=False):
    """Torfluegel lokal: Bandachse x = 0 (z = 0), Fluegel nach sg*x; Riegel + Z-Strebe hinten (z 0..RB), Latten vorn (z ZL..ZL+LT)."""
    xa, xb = (0.0, L) if sg > 0 else (-L, 0.0)
    for y in RY: balken(B, m["holz"], (xa + xb) / 2, y, L - 0.012, 0.07, 0.0, RB - 0.0005, rng.normal(0, 0.002), rng)
    # Z-Strebe: unten an der Bandseite, oben an der Schlossseite (Druckstrebe), zwischen den Riegeln
    ya, yb = RY[0] + 0.035, RY[1] - 0.035; p0x, p1x = sg * 0.05, sg * (L - 0.05)
    Ls = math.hypot(p1x - p0x, yb - ya) - 0.03; a = math.atan2(yb - ya, p1x - p0x)
    if not strebe_bruch:
        balken(B, m["holz"], (p0x + p1x) / 2, (ya + yb) / 2, Ls, 0.065, 0.0005, RB - 0.001, a, rng)
    else:                                                               # Strebe in der Mitte gebrochen: unteres Stueck haengt, oberes geknickt
        ux, uy = math.cos(a), math.sin(a); cx_, cy_ = (p0x + p1x) / 2, (ya + yb) / 2
        L1 = Ls * 0.46; c1 = (cx_ - ux * (Ls / 2 - L1 / 2), cy_ - uy * (Ls / 2 - L1 / 2))
        balken(B, m["holz"], c1[0], c1[1], L1, 0.065, 0.0005, RB - 0.001, a - sg * 0.05, rng)
        L2 = Ls * 0.44; e = (cx_ + ux * Ls / 2, cy_ + uy * Ls / 2); a2 = a + sg * 0.16
        balken(B, m["holz"], e[0] - math.cos(a2) * L2 / 2, e[1] - math.sin(a2) * L2 / 2, L2, 0.065, 0.0005, RB - 0.001, a2, rng)
        for (q, aa, d) in ((c1, a - sg * 0.05, 1), ((e[0] - math.cos(a2) * L2 / 2, e[1] - math.sin(a2) * L2 / 2), a2, -1)):
            tip = (q[0] + d * math.cos(aa) * (L1 if d > 0 else L2) / 2, q[1] + d * math.sin(aa) * (L1 if d > 0 else L2) / 2)
            for _ in range(4):                                          # Splitter am Bruch (helles Holz)
                o = rng.uniform(-0.028, 0.028); px, py_ = tip[0] - math.sin(aa) * o, tip[1] + math.cos(aa) * o
                Lk = rng.uniform(0.02, 0.07); tx, ty = px + d * math.cos(aa) * Lk, py_ + d * math.sin(aa) * Lk
                zz = rng.uniform(0.004, RB - 0.004)
                for (dz0, dz1) in ((-0.003, 0.003),):
                    B.tri(m["frisch"], (px, py_, zz + dz0), (px, py_, zz + dz1), (tx, ty, zz), hint=np.array([0, 0, 1.0]))
                    B.tri(m["frisch"], (px, py_, zz + dz1), (px, py_, zz + dz0), (tx, ty, zz), hint=np.array([0, 0, -1.0]))
    n = max(2, int(round(L / 0.105))); pitch = L / n
    for k in range(n):
        xc = xa + pitch * (k + 0.5) + rng.normal(0, 0.003); bw = rng.uniform(0.068, 0.075)
        top = 0.875 + rng.normal(0, 0.006); y0 = 0.06 + rng.uniform(0, 0.012); ang = math.radians(float(np.clip(rng.normal(0, 0.25), -0.4, 0.4)))
        p = plan.get(k)
        if p == "fehlt":
            if rng.random() < 0.6: latte(B, m, xc, y0, RY[0] + 0.07, bw, rng, bruch=RY[0] + rng.uniform(0.05, 0.1))
            continue
        if p == "bruch": latte(B, m, xc, y0, top, bw, rng, ang=ang, bruch=rng.uniform(0.42, 0.74)); continue
        if p == "haengt":
            a_ = math.radians(rng.uniform(8, 13)) * (1 if rng.random() < 0.5 else -1)
            latte(B, m, xc, y0 + 0.03, top, bw, rng, py=RY[0], ang=a_, z=LT + 0.003); continue
        if p == "schief":
            latte(B, m, xc, y0, top, bw, rng, ang=math.radians(rng.uniform(0.9, 1.4)) * (1 if rng.random() < 0.5 else -1), z=0.003); continue
        latte(B, m, xc, y0, top, bw, rng, ang=ang)
    # Langbaender hinten auf den Riegeln + Bandrolle an der Achse
    for y in RY:
        xe = sg * min(L * 0.55, 0.42)
        B.box(m["eisen"], min(0.0, xe), max(0.0, xe), y - 0.016, y + 0.016, -0.004, 0.0, ch=0.001, col=False)
        for xs in np.linspace(0.05, abs(xe) - 0.03, 3):
            B.tube(m["zink"], (sg * xs, y, -0.004), (sg * xs, y, -0.007), 0.0055, segs=8, col=False)
        B.tube(m["eisen"], (0.0, y - 0.035, -0.004), (0.0, y + 0.035, -0.004), 0.009, segs=10, col=False)
        if m["st"]:                                                     # Rostlaeufer unter den Bandschrauben (Rueckseite)
            for xs in np.linspace(0.05, abs(xe) - 0.03, 3):
                if rng.random() < 0.5 + 0.2 * m["st"]:
                    Lr = rng.uniform(0.04, 0.09) * (1 + 0.4 * m["st"]); bb = rng.uniform(0.007, 0.011)
                    aufleger(B, m["laeufer"], sg * xs + bb, sg * xs - bb, y - 0.016 - Lr, y - 0.012, -0.0002)
    # Falle an der Schlossseite (hinten) oder Bodenriegel am Standfluegel
    xs_ = sg * (L - 0.04)
    if not mitte or sg > 0:
        B.box(m["eisen"], min(xs_, xs_ + sg * 0.035), max(xs_, xs_ + sg * 0.035), RY[1] - 0.012, RY[1] + 0.012, -0.012, -0.006, ch=0.001, col=False)
        B.tube(m["eisen"], (xs_ - sg * 0.12, RY[1], -0.009), (xs_, RY[1], -0.009), 0.006, segs=8, col=False)
        B.tube(m["eisen"], (xs_ - sg * 0.12, RY[1] - 0.004, -0.009), (xs_ - sg * 0.12, RY[1] - 0.05, -0.025), 0.005, segs=6, col=False)   # Fallengriff
    else:
        xb_ = sg * (L - 0.06)                                              # Bodenriegel (Standfluegel) hinten
        for yy in (RY[0] - 0.08, RY[0] + 0.08): B.box(m["eisen"], xb_ - 0.016, xb_ + 0.016, yy - 0.01, yy + 0.01, -0.012, 0.0, ch=0.001, col=False)
        B.tube(m["zink"], (xb_, 0.02, -0.02), (xb_, RY[0] + 0.12, -0.02), 0.007, segs=8, col=False)
        B.tube(m["zink"], (xb_, RY[0] + 0.12, -0.02), (xb_ - sg * 0.04, RY[0] + 0.12, -0.02), 0.006, segs=6, col=False)
    B.cols.append(("box", (min(xa, xb), max(xa, xb), 0.06, 0.95, -0.01, ZL + LT)))


def pfosten(M, m, x, zf, rng, sb, haken=0, xr=0.48):
    """Vierkantpfosten 90 x 90 (eigene Kachel, Brettmitte des Scans an allen Seiten), graue Pyramidenkappe, Band-Kloben, Gras."""
    j = int(rng.choice([0, 1, 2, 5, 6])); uc = (SEAMS[j] + SEAMS[j + 1]) / 2 * KP; mk = M.mark()
    M.box(m["pf"], uc - PFB / 2, uc + PFB / 2, 0.0, 0.958, uc - PFB / 2, uc + PFB / 2, ch=0.005, col=False)
    M.xform(mk, None, (x - uc, 0.0, zf - uc))
    k = PFB / 2 + 0.005; yk = 0.958
    M.box(m["zink"], x - k, x + k, yk, yk + 0.01, zf - k, zf + k, ch=0.002, col=False)
    ap = (x, yk + 0.032, zf)
    for (a, b) in (((-k, -k), (k, -k)), ((k, -k), (k, k)), ((k, k), (-k, k)), ((-k, k), (-k, -k))):
        pa = (x + a[0], yk + 0.01, zf + a[1]); pb = (x + b[0], yk + 0.01, zf + b[1])
        M.tri(m["zink"], pa, pb, ap, hint=np.array([(a[0] + b[0]) / 2, 0.3, (a[1] + b[1]) / 2]))
    if sb:                                                                # Kloben (Bandstift) an der Innenseite, dunkel
        xi = x + sb * PFB / 2
        for y in RY:
            M.box(m["eisen"], min(xi, xi + sb * 0.012), max(xi, xi + sb * 0.012), y - 0.05, y - 0.03, zf - 0.03, zf + 0.0, ch=0.001, col=False)
            M.tube(m["eisen"], (xi + sb * 0.006, y - 0.03, zf - 0.006), (xi + sb * 0.006, y - 0.005, zf - 0.006), 0.005, segs=6, col=False)
            for yy in (y - 0.045, y - 0.035): M.tube(m["zink"], (xi, yy, zf - 0.015), (xi - sb * 0.004, yy, zf - 0.015), 0.004, segs=6, col=False)
    if haken:                                                             # Fallenhaken (Schliesskloben) an der Schlossseite
        xi = x + haken * PFB / 2
        M.box(m["eisen"], min(xi, xi + haken * 0.006), max(xi, xi + haken * 0.006), RY[1] - 0.04, RY[1] + 0.04, zf - 0.035, zf - 0.005, ch=0.001, col=False)
        M.box(m["eisen"], min(xi, xi + haken * 0.03), max(xi, xi + haken * 0.03), RY[1] - 0.014, RY[1] - 0.006, zf - 0.03, zf - 0.01, ch=0.001, col=False)
    for _ in range(2 + m["st"]):
        cx = float(np.clip(x + rng.choice([-1, 1]) * rng.uniform(0.05, 0.09), -xr, xr)); cz = float(np.clip(zf + rng.uniform(-0.07, 0.07), -0.44, 0.44))
        for _k in range(int(rng.integers(4, 8))):
            a = rng.uniform(0, 2 * math.pi); hh = rng.uniform(0.06, 0.16); w = 0.006
            M.tri(m["gras"], (cx + math.cos(a) * w, 0, cz + math.sin(a) * w), (cx - math.cos(a) * w, 0, cz - math.sin(a) * w),
                  (cx + math.cos(a + 1.6) * hh * 0.35, hh, cz + math.sin(a + 1.6) * hh * 0.35), hint=np.array([math.cos(a + 1.6), 0, math.sin(a + 1.6)]))


def bounds(M):
    P_ = np.array([q for d in M.prims.values() for q in d["P"]]); return P_.min(0), P_.max(0)


def bruchstuecke(M, m, n, rng, xr, zc):
    """abgebrochene Lattenstuecke flach am Boden in der Zelle."""
    for kk in range(n):
        B = Mesh(); L = rng.uniform(0.18, 0.4); bw = rng.uniform(0.068, 0.075)
        latte(B, m, 0.0, 0.3, 0.3 + L, bw, rng, bruch=0.3 + L - 0.001)              # ab 0,3 gebaut: kein Feuchterand auf liegenden Stuecken
        lo, hi = bounds(B); splitter(B, m, -bw / 2, bw / 2, lo[1], -1, lo[2], hi[2], rng)
        a = rng.uniform(0, 2 * math.pi); Rx = np.array([[1, 0, 0], [0, 0, -1.0], [0, 1.0, 0]])
        Ry = np.array([[math.cos(a), 0, math.sin(a)], [0, 1, 0], [-math.sin(a), 0, math.cos(a)]])
        B.xform(({}, 0), Ry @ Rx, (0, 0, 0))
        lo, hi = bounds(B); cx = rng.uniform(xr[0] - lo[0], xr[1] - hi[0]) if hi[0] - lo[0] < xr[1] - xr[0] else -(lo[0] + hi[0]) / 2
        cz = float(np.clip(zc + rng.uniform(-0.15, 0.15), -0.45 - lo[2], 0.45 - hi[2])); B.xform(({}, 0), None, (cx, -lo[1] + 0.001 + kk * 0.022, cz))     # gestapelt: keine gleichen Ebenen (schwarze Flecken)
        merge(M, B)


def baue(form, lage, zust, out, grund=False):
    idb, w = FORMEN[form]; zf = LAGEN[lage]
    nm = idb if grund else "%s_%s%s" % (idb, lage, "" if zust == "heil" else "_" + zust)
    rng = np.random.default_rng(zlib.crc32(repr(("p70", form, lage, zust)).encode()))
    m = mats(zust); M = Mesh()
    xp = w / 2 - PFB / 2 - 0.004
    xh = xp - PFB / 2 - 0.012                                             # Bandachse innen am Pfosten
    if w == 1: fl = [("blatt", -xh, 1, 2 * xh - 0.012)]
    else: fl = [("blatt", -xh, 1, xh - 0.006), ("blatt2", xh, -1, xh - 0.006)]
    for (sg, sb) in ((-1, 1), (1, -1)): pfosten(M, m, sg * xp, zf, rng, sb if (w == 2 or sg < 0) else 0, haken=0 if (w == 2 or sg < 0) else -1, xr=w / 2 - 0.065)
    for sg in (-1, 1): M.cols.append(("box", (sg * xp - PFB / 2, sg * xp + PFB / 2, 0.0, 1.0, zf - PFB / 2, zf + PFB / 2)))
    auf = 1 if lage != "vorn" else -1
    extras = dict(block_masse=[w, 1, 1], lage=lage, zustand=zust, form=form, remaster_von_alt=True, alt_masse_m=[1.004, 1.0, 0.103] if w == 1 else [2.004, 1.0, 0.095],
                  braucht_strom=False, strom_fallback="keiner", verbrauch_w=0, aufschlag="aussen" if auf > 0 else "innen",
                  oeffnung_licht=[round(2 * xh - 0.02, 3), 0.89],
                  textur_quelle="cc0:wood_shutter (Poly Haven, Quelle der alten holz_zaun-Textur; Ton auf alten Torfluegel-Messwert 96/70/55), cc0:stahl_verzinkt_rostadern, cc0:rusty_metal_02",
                  quellen=["Poly Haven CC0 wood_shutter, rusty_metal_02, rust_coarse_01; CC0 stahl_verzinkt_rostadern; Feuchte/Rostlaeufer prozedural"])
    n_ges = sum(max(2, int(round(L / 0.105))) for (_, _, _, L) in fl)
    parts = {}; pt = {}
    for i, (n_, x0, sg, L) in enumerate(fl):
        B = Mesh(); n = max(2, int(round(L / 0.105)))
        anteil = 1.0 if (w == 1 or zust == "zerstoert") else (0.67 if i == 0 else 0.34)
        plan = plan_fuer(zust, n, rng, anteil) if (zust != "heil" or i == 0) else {}
        fluegel(B, m, L, sg, zust, rng, plan, mitte=(w == 2), strebe_bruch=(zust == "zerstoert" and i == 0))
        parts[n_] = B; pt[n_] = [x0, 0.0, zf]
    if zust == "zerstoert":
        for (n_, x0, sg, L) in fl:
            B = parts[n_]
            sack = min(math.radians(rng.uniform(4, 7)), math.asin(0.05 / L))      # oberes Band raus: Schlossseite sackt ab
            if w == 1: sack = math.radians(rng.uniform(11, 14))                    # 1x1: nur noch am unteren Band, Schlossseite sitzt am Boden auf
            Rz = np.array([[math.cos(-sg * sack), -math.sin(-sg * sack), 0], [math.sin(-sg * sack), math.cos(-sg * sack), 0], [0, 0, 1.0]])
            o = -sg * auf * math.radians(rng.uniform(8, 18) if w == 2 else rng.uniform(18, 26)); Ry = np.array([[math.cos(o), 0, math.sin(o)], [0, 1, 0], [-math.sin(o), 0, math.cos(o)]])
            mk = ({}, 0); B.xform(mk, None, (0, -RY[0], 0)); B.xform(mk, Ry @ Rz, (0, RY[0], 0))
            lo, hi = bounds(B); B.xform(mk, None, (0, (0.004 - lo[1]) if w == 1 else max(0.0, 0.01 - lo[1]), 0))
            B.xform(mk, None, tuple(pt[n_])); merge(M, B)
        bruchstuecke(M, m, 3 if w == 1 else int(rng.integers(2, 4)), rng, (-w / 2 + 0.1, w / 2 - 0.1), -0.25 * auf if abs(zf) < 0.01 else -np.sign(zf) * 0.25 + zf * 0.4)
        M.cols.append(("box", (-xh, xh, 0.0, 0.95, zf - 0.25, zf + 0.25)))
        M.einpassen((-w / 2, -0.02, -0.5), (w / 2, 1.0, 0.5), rand=0.0)
        os.environ["LS_COLNAME"] = "-colonly"
        return write_glb(os.path.join(out, nm + ".glb"), nm, M, extras=dict(extras, funktion="statisch", clips=[],
                         zustand_info="oberes Band ausgerissen, Fluegel abgesackt und verkantet, viele Latten fehlen/gebrochen, Stuecke am Boden"))
    if zust == "beschaedigt":                                              # ein Stueck am Boden, ausserhalb des Schwenkbereichs (Pfostenseite)
        bruchstuecke(M, m, 1, rng, (-w / 2 + 0.05, -w / 2 + 0.45), -0.3 * auf if abs(zf) < 0.01 else -np.sign(zf) * 0.28 + zf * 0.4)
        M.einpassen((-w / 2, -0.02, -0.5), (w / 2, 1.0, 0.5), rand=0.0)
    os.environ["LS_COLNAME"] = "-col"
    T = 1.3 if w == 1 else 1.5; ks = [0.0, 0.25, 0.5, 0.75, 1.0]
    def kan(n_, sg, rev):
        ang = [-sg * auf * math.radians(95) * (1 - math.cos(math.pi * k)) / 2 for k in ks]
        q = [(0.0, math.sin(a / 2), 0.0, math.cos(a / 2)) for a in ang]
        return dict(node=n_, path="rotation", values=q[::-1] if rev else q)
    anims = [dict(name="open", times=[k * T for k in ks], kanaele=[kan(n_, sg, False) for (n_, _, sg, _) in fl]),
             dict(name="close", times=[k * T for k in ks], kanaele=[kan(n_, sg, True) for (n_, _, sg, _) in fl])]
    return write_glb(os.path.join(out, nm + ".glb"), nm, M, parts=parts, part_t=pt, anims=anims,
                     extras=dict(extras, funktion="animiert", clips=["open", "close"], ruhelage="zu", dauer_s=T, oeffnet="drehen"))


if __name__ == "__main__":
    os.makedirs(OUT, exist_ok=True)
    for f in _arg(2, list(FORMEN)):
        for l in _arg(3, list(LAGEN)):
            for z in _arg(4, ZUSTAENDE):
                r = baue(f, l, z, OUT); print(r["name"], r["dreiecke"], round(r["bytes"] / 1e6, 2), "MB", flush=True)
        if not (len(sys.argv) > 3 and sys.argv[3]):
            print(baue(f, "mitte", "heil", OUT, grund=True)["name"])
