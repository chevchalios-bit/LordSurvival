"""P74 Remaster alter Stacheldraht-Weidezaun 1 m (alte ID ls_block_stacheldrahtzaun_1x1), Block-Bauer 2, 18.12.;
Lord 16.12. 17:36 "alte Bloecke behalten, nur AAA auf 10"; Skill ls-block-remaster; Master v19 Kap. 04c/04d.
Vorlage alt_referenz/ls_block_stacheldrahtzaun_1x1.jpg (Merkmale: block_katalog/tore_bb2/MERKMALE_stacheldrahtzaun.md):
  zwei achteckige Holzpfosten (graubraun, Messwert 86/70/60) mit Pyramidenkopf auf runden Betonkragen (hell beige 132/119/96),
  Diagonalstrebe aus Kantholz (rotbraun, frischer) von oben links zum Fuss rechts, vorn Stacheldraht (hier 4 Lagen), Krampen.
Texturen: mat_pfosten_* sind unbelegt (nur Messwerte) -> CC0 weathered_planks (Maserung, Risse) auf Messton angeglichen,
  Kragen CC0 ls_beton (Original ls_beton_grau) aufgehellt; Draht verzinkt/rostig als Farbe.
Zustaende: heil (benutzt: vergrautes Holz, Kragen mit Erdrand, Draht stumpf), verwittert (Holz grauer mit Rissen, Moos am Fuss,
  Draht rostig und leicht durchhaengend), beschaedigt (oberer Draht gerissen und haengt, ein Draht stark durchhaengend, Strebe unten
  losgerissen, rechter Pfosten leicht schief), zerstoert (Pfosten schief zur Zellmitte, Kragen gebrochen, Draehte gerissen und am Boden
  aufgerollt, Strebe liegt im Feld) - alles bleibt in der Zelle (Lord 16.12. 14:07).
IDs: <id> (Grundform = mitte heil) und <id>_<mitte|vorn|hinten>[_zustand]
Aufruf: python p74_stacheldrahtzaun_alt.py <ausgabe> [lagen] [zustaende]"""
import zlib, os, sys, math
import numpy as np
from PIL import Image, ImageDraw, ImageFilter
os.environ["LS_COLNAME"] = "-colonly"
from glbbau import Mesh, write_glb, Mat
import phmat as PH
import p68_zaun_industrie_alt as P68
from p39_fluegeltor_holz import FUGE_U

OUT = sys.argv[1] if len(sys.argv) > 1 else "/tmp/p74"
def _arg(i, alle): return sys.argv[i].split(",") if len(sys.argv) > i and sys.argv[i] else alle

IDB = "ls_block_stacheldrahtzaun_1x1"
LAGEN = {"mitte": 0.0, "vorn": 0.41, "hinten": -0.41}
ZUSTAENDE = ["heil", "verwittert", "beschaedigt", "zerstoert"]
ST = {"heil": 0, "verwittert": 1, "beschaedigt": 2, "zerstoert": 3}
RP, HP = 0.046, 0.955                 # Pfosten-Radius (Achteck), Hoehe bis Kopfansatz
XP = 0.5 - 0.06                       # Pfostenmitte (Kragen r 0,06 endet an der Zellkante)
DRAHT = (0.2, 0.43, 0.66, 0.88)
TQ = ("fab-angeglichen:weathered_planks (mat_pfosten_* unbelegt, Ton auf Messwert 86/70/60 Pfosten bzw. rotbraune Strebe), "
      "cc0:ls_beton (= ls_beton_grau, aufgehellt auf 132/119/96)")
_C = {}


def holzbild(name, ton, st, risse=150, kontrast=0.72):
    """Altholz aus Scan weathered_planks: Helligkeitsverlauf des Scans auf Ton, dunkle Trockenrisse laengs (v), helle ausgewaschene
    Stellen; uv = 1/2 m (Brettraster 2,0 m / 9)."""
    key = (name, ton, st)
    if key in _C: return _C[key]
    al, nm, arm = PH.lade("weathered_planks"); N = 1024
    a = np.asarray(al.resize((N, N), Image.LANCZOS), np.float32); lum = a.mean(2); lum = lum / np.median(lum)
    k = math.log(kontrast) / math.log(max(0.2, float(np.quantile(lum, 0.1)))); lum = np.clip(lum, 0.05, 3) ** k
    lum = np.where(lum > 1.2, 1.2 + (lum - 1.2) * 0.25, lum)
    rng = np.random.default_rng(zlib.crc32(("p74" + name).encode()))
    def rausch(c):
        return np.asarray(Image.fromarray((rng.random(c) * 255).astype(np.uint8)).resize((N, N), Image.BICUBIC), np.float32) / 255
    col = np.array(ton, np.float32) * lum[..., None] * (1 + (rausch((4, 12)) - 0.5) * 0.2)[..., None]
    lay = Image.new("RGBA", (N, N), (0, 0, 0, 0)); d = ImageDraw.Draw(lay)
    for _ in range(int(risse * (1 + 0.5 * min(st, 2)))):
        x, y = rng.uniform(0, N), rng.uniform(0, N); L = rng.uniform(25, 160)
        pts = [(x + rng.normal(0, 1.2) * j / 4, y + L * j / 4) for j in range(5)]
        d.line(pts, fill=(28, 23, 19, int(rng.uniform(120, 230))), width=int(rng.integers(1, 3)))
    for _ in range(30):
        x, y, r = rng.uniform(0, N), rng.uniform(0, N), rng.uniform(6, 20)
        d.ellipse((x - r * 0.5, y - r * 2, x + r * 0.5, y + r * 2), fill=(150, 144, 134, int(rng.uniform(20, 50))))
    if st:                                                         # Feuchtefuss: unterste ~12 cm (v-Enden der Kachel) dunkel/gruenlich
        vv = np.minimum(np.arange(N), N - 1 - np.arange(N)) / N
        f = np.clip(1 - vv / 0.06, 0, 1)[:, None] * (0.7 + 0.3 * rausch((6, 24)))
        col = col * (1 - 0.42 * f[..., None]) + np.array((40, 52, 30), np.float32) * 0.42 * f[..., None]
    c = Image.fromarray(np.clip(col, 0, 255).astype(np.uint8)).convert("RGBA")
    c = Image.alpha_composite(c, lay.filter(ImageFilter.GaussianBlur(0.7))).convert("RGB")
    rough = np.asarray(arm.resize((N, N)), np.uint8).copy(); rough[..., 2] = 0; rough[..., 1] = np.clip(rough[..., 1].astype(int) + 30, 0, 255)
    m = Mat(name, "x", custom=(PH._jpg(c, N, 90), PH._jpg(nm.resize((N, N)), N, 90), PH._jpg(Image.fromarray(rough), N, 88)),
            metal=1.0, rough=1.0, uv=0.5)
    m.noatlas = True; _C[key] = m
    return m


def strebebild(st):
    """Strebe: Scan weathered_planks unter dunkel rotbraunem Anstrich wie alt (Spielbild 120/78/65), matt/kreidig, Abplatzer
    laengs der Faser und an Trockenrissen (graues Holz); verwittert ausgeblichen, mehr Abplatzer."""
    key = ("strebe", st)
    if key in _C: return _C[key]
    v = min(st, 2)
    al, nm, arm = PH.lade("weathered_planks"); N = 1024
    a = np.asarray(al.resize((N, N), Image.LANCZOS), np.float32); lum = a.mean(2); lum = lum / np.median(lum)
    k = math.log(0.72) / math.log(max(0.2, float(np.quantile(lum, 0.1)))); lum = np.clip(lum, 0.05, 3) ** k
    lum = np.where(lum > 1.2, 1.2 + (lum - 1.2) * 0.25, lum)
    rng = np.random.default_rng(zlib.crc32(("p74strebe%d" % v).encode()))
    def rausch(c):
        return np.asarray(Image.fromarray((rng.random(c) * 255).astype(np.uint8)).resize((N, N), Image.BICUBIC), np.float32) / 255
    holz = np.array(((112, 96, 80), (128, 118, 104), (118, 108, 96))[v], np.float32) * lum[..., None] * (1 + (rausch((4, 12)) - 0.5) * 0.18)[..., None]
    ft = np.array(((122, 74, 60), (164, 124, 108), (150, 110, 96))[v], np.float32)
    kreide = 1 + (rausch((30, 90)) - 0.5) * 0.24 + (rausch((6, 20)) - 0.5) * 0.14
    farbe_c = ft * (0.8 + 0.2 * lum[..., None]) * kreide[..., None]
    # Abplatzer laengs der Faser (Rauschen in v gestreckt) + an Rissen
    chip = rausch((110, 110)) * 0.5 + rausch((36, 36)) * 0.5
    deck = (chip > np.quantile(chip, (0.14, 0.3, 0.36)[v])).astype(np.float32)
    rissm = Image.new("L", (N, N), 0); dr = ImageDraw.Draw(rissm); risse = []
    for _ in range(int(110 + 70 * v)):
        x, y = rng.uniform(0, N), rng.uniform(0, N); L = rng.uniform(25, 150)
        pts = [(x + rng.normal(0, 1.2) * j / 4, y + L * j / 4) for j in range(5)]; risse.append(pts)
        dr.line(pts, fill=255, width=int(rng.integers(4, 10)))
    rissm = np.asarray(rissm.filter(ImageFilter.GaussianBlur(2.2)), np.float32) / 255 * (rausch((20, 60)) > 0.4)
    deck = np.clip(deck - rissm * 1.4, 0, 1)
    deck = np.asarray(Image.fromarray((deck * 255).astype(np.uint8)).filter(ImageFilter.GaussianBlur(0.8)), np.float32)[..., None] / 255
    col = holz * (1 - deck) + farbe_c * deck
    lay = Image.new("RGBA", (N, N), (0, 0, 0, 0)); d = ImageDraw.Draw(lay)
    for pts in risse:
        d.line(pts, fill=(30, 22, 18, int(rng.uniform(130, 230))), width=int(rng.integers(1, 3)))
    c = Image.fromarray(np.clip(col, 0, 255).astype(np.uint8)).convert("RGBA")
    c = Image.alpha_composite(c, lay.filter(ImageFilter.GaussianBlur(0.7))).convert("RGB")
    rough = np.asarray(arm.resize((N, N)), np.uint8).copy(); rough[..., 2] = 0
    rough[..., 1] = np.maximum(np.clip(rough[..., 1].astype(int) + 40, 0, 255), 215).astype(np.uint8)
    m = Mat("ls_sdz_strebe_%d" % v, "x", custom=(PH._jpg(c, N, 90), PH._jpg(nm.resize((N, N)), N, 90), PH._jpg(Image.fromarray(rough), N, 88)),
            metal=1.0, rough=1.0, uv=0.5)
    m.noatlas = True; _C[key] = m
    return m


def mats(zust):
    st = ST[zust]; v = min(st, 2)
    pf = holzbild("ls_sdz_pfosten_%d" % v, ((94, 75, 64), (106, 104, 98), (100, 96, 90))[v], st)
    st_ = strebebild(st)
    beton = PH.mat("ls_beton", 1.0, name="ls_sdz_kragen_%d" % v, n=512, metal=0.0, tint=((170, 156, 130), (128, 126, 108), (132, 126, 110))[v], flach=0.2)
    draht = PH.farbe("ls_sdz_draht_%d" % v, ((118, 120, 120), (98, 60, 38), (88, 58, 40))[v], 0.5 + 0.15 * v, 0.85 - 0.3 * min(v, 1))
    krampe = PH.farbe("ls_sdz_krampe_%d" % v, ((104, 104, 102), (86, 54, 36), (74, 52, 38))[v], 0.6, 0.8 - 0.3 * min(v, 1))
    erde = PH.farbe("ls_sdz_erde", (58, 48, 38), 0.95, 0.0)
    moos = PH.farbe("ls_sdz_moos", (50, 60, 28), 1.0, 0.0); moos.double = True
    gras = PH.farbe("ls_sdz_gras", (70, 88, 40), 0.9, 0.0); gras.double = True
    bruch = PH.farbe("ls_sdz_bruch", (168, 128, 92), 0.9, 0.0)
    return dict(st=st, pf=pf, strebe=st_, beton=beton, stachel=draht, krampe=krampe, erde=erde, moos=moos, gras=gras, bruch=bruch)


def pfosten(M, m, x, zf, rng, neig=(0.0, 0.0), kragen_bruch=False):
    """Achteckpfosten mit Pyramidenkopf auf rundem Betonkragen; neig = (um z, um x) in Rad um den Fusspunkt."""
    st = m["st"]
    mk = M.mark()
    M.tube(m["pf"], (0, -0.004, 0), (0, HP, 0), RP, segs=8, caps=False, col=False)
    M.tube(m["pf"], (0, HP, 0), (0, HP + 0.05, 0), RP, r1=0.008, segs=8, caps=False, col=False)       # Pyramidenkopf (gesaegt)
    az, ax = neig
    Rz = np.array([[math.cos(az), -math.sin(az), 0], [math.sin(az), math.cos(az), 0], [0, 0, 1.0]])
    Rx = np.array([[1, 0, 0], [0, math.cos(ax), -math.sin(ax)], [0, math.sin(ax), math.cos(ax)]])
    M.xform(mk, Rx @ Rz, (x, 0.0, zf))
    # Betonkragen (rund, Oberseite leicht gewoelbt), Erdrand
    if not kragen_bruch:
        M.tube(m["beton"], (x, -0.004, zf), (x, 0.04, zf), 0.06, segs=14, caps=False, col=False)
        M.tube(m["beton"], (x, 0.04, zf), (x, 0.05, zf), 0.06, r1=RP + 0.004, segs=14, caps=True, col=False)
    else:                                                                                            # gebrochener Kragen: zwei Haelften
        for s, d in ((1, 0.012), (-1, -0.006)):
            mk2 = M.mark(); M.tube(m["beton"], (0, -0.004, 0), (0, 0.045, 0), 0.06, segs=14, caps=True, col=False)
            M.xform(mk2, np.array([[1, 0, 0], [0, math.cos(0.12 * s), -math.sin(0.12 * s)], [0, math.sin(0.12 * s), math.cos(0.12 * s)]]), (x + d, 0.0, zf + d))
        M.box(m["bruch"], x - 0.004, x + 0.004, 0.0, 0.04, zf - 0.055, zf + 0.055, ch=0.0, col=False)
    M.tube(m["erde"], (x, -0.004, zf), (x, 0.004, zf), 0.066, segs=14, caps=True, col=False)
    if st and not kragen_bruch:                                                                      # Moosflecken am Kragen
        for _ in range(4 + 3 * min(st, 2)):
            a = rng.uniform(0, 2 * math.pi); da = rng.uniform(0.25, 0.6); y0 = 0.0; y1 = rng.uniform(0.015, 0.042)
            q = [np.array([x + math.cos(a + e) * 0.0606, yy, zf + math.sin(a + e) * 0.0606]) for e, yy in ((-da / 2, y0), (da / 2, y0), (da / 4, y1), (-da / 3, y1 * 0.8))]
            nrm = np.array([math.cos(a), 0, math.sin(a)])
            M.tri(m["moos"], tuple(q[0]), tuple(q[1]), tuple(q[2]), hint=nrm); M.tri(m["moos"], tuple(q[0]), tuple(q[2]), tuple(q[3]), hint=nrm)
    if st:
        for _ in range(3 + 2 * min(st, 2)):                                                         # Moos/Gras am Fuss
            a = rng.uniform(0, 2 * math.pi); r = rng.uniform(0.062, 0.075); h = rng.uniform(0.04, 0.1); w = 0.012
            p = np.array([x + math.cos(a) * r, 0.0, zf + math.sin(a) * r]); t = np.array([-math.sin(a), 0, math.cos(a)])
            M.tri(m["moos" if rng.random() < 0.5 else "gras"], tuple(p - t * w), tuple(p + t * w), tuple(p + np.array([0, h, 0]) + np.array([math.cos(a), 0, math.sin(a)]) * 0.02),
                  hint=np.array([math.cos(a), 0, math.sin(a)]))
    M.cols.append(("box", (x - RP, x + RP, 0.0, HP + 0.05, zf - RP, zf + RP)))
    return Rx @ Rz


def pfosten_punkt(R, x, zf, y, dz):
    """Punkt auf der Vorderseite eines (geneigten) Pfostens in Hoehe y."""
    return R @ np.array([0.0, y, dz]) + np.array([x, 0.0, zf])


def krampe(M, m, p):
    for dx in (-0.006, 0.006):
        M.tube(m["krampe"], p + np.array([dx, 0, -0.004]), p + np.array([dx, 0, 0.004]), 0.0012, segs=4, caps=False, col=False)
    M.tube(m["krampe"], p + np.array([-0.006, 0, 0.004]), p + np.array([0.006, 0, 0.004]), 0.0012, segs=4, caps=False, col=False)


def draht_linie(M, m, pts, rng):
    for a, b in zip(pts[:-1], pts[1:]):
        P68.stacheldraht(M, m, a, b, rng)


def strebe(M, m, p0, p1, rng):
    """Kantholz 55 x 55 mm von p0 nach p1, Laengsmaserung (Scan v laengs)."""
    p0, p1 = np.asarray(p0, float), np.asarray(p1, float); d = p1 - p0; L = float(np.linalg.norm(d)); e = d / L
    slot = int(rng.integers(0, 9)); u0 = (FUGE_U + slot / 9.0) * 2.0 + 0.03 + rng.uniform(0, 2.0 / 9 - 0.12)     # ganz in einem Scan-Brett
    mk = M.mark(); M.box(m["strebe"], u0, u0 + 0.055, 0.0, L, -0.0275, 0.0275, ch=0.004, col=False)
    M.xform(mk, None, (-u0 - 0.0275, 0, 0))
    yax = e; zax = np.array([0, 0, 1.0]); xax = np.cross(yax, zax); xax /= np.linalg.norm(xax); zax = np.cross(xax, yax)
    M.xform(mk, np.stack([xax, yax, zax], 1), p0)
    for t in (0.04, L - 0.04):                                                                      # Naegel an den Enden
        c = p0 + e * t + zax * 0.0285
        M.tube(m["krampe"], c, c + zax * 0.002, 0.004, segs=6, col=False)


def baue(lage, zust, out, grund=False):
    zf = LAGEN[lage]; st = ST[zust]
    nm = IDB if grund else "%s_%s%s" % (IDB, lage, "" if zust == "heil" else "_" + zust)
    rng = np.random.default_rng(zlib.crc32(repr(("p74", lage, zust)).encode()))
    m = mats(zust); M = Mesh()
    sz = -1.0 if zf > 0.01 else (1.0 if zf < -0.01 else 1.0)                    # zur Zellmitte (z)
    nl = (0.0, 0.0); nr = (0.0, 0.0)
    if st == 2: nr = (math.radians(rng.uniform(3, 5)), sz * math.radians(rng.uniform(2, 4)))
    if st == 3: nl = (-math.radians(rng.uniform(4, 7)), sz * math.radians(rng.uniform(11, 14))); nr = (math.radians(rng.uniform(2, 4)), sz * math.radians(rng.uniform(3, 6)))
    RL = pfosten(M, m, -XP, zf, rng, nl, kragen_bruch=st == 3)
    RR = pfosten(M, m, XP, zf, rng, nr)
    dz = RP + 0.004                                                               # Draht vor den Pfosten (aussen +z)
    # Strebe: oben links -> Fuss rechts, hinter dem Draht
    a0 = pfosten_punkt(RL, -XP, zf, 0.86, 0.0) + np.array([RP * 0.6, 0, 0.02])
    a1 = pfosten_punkt(RR, XP, zf, 0.07, 0.0) + np.array([-RP * 0.6, 0, 0.02])
    if st == 2: a1 = a1 + np.array([-0.06, 0.1, 0.035])                          # unten losgerissen, steht vom Pfosten ab
    if st < 3: strebe(M, m, a0, a1, rng)
    else:                                                                          # Strebe liegt im Feld (zur Zellmitte)
        L = float(np.linalg.norm(a1 - a0)); zc = zf + sz * 0.22
        strebe(M, m, (-L / 2 * 0.95, 0.0285, zc - 0.05 * sz), (L / 2 * 0.95, 0.0285, zc + 0.08 * sz), rng)
    # Draehte
    for i, y in enumerate(DRAHT):
        pl = pfosten_punkt(RL, -XP, zf, y, dz); pr = pfosten_punkt(RR, XP, zf, y, dz)
        krampe(M, m, pl); krampe(M, m, pr)
        reisst = (st == 2 and i == 3) or (st == 3 and i in (0, 2, 3))
        if not reisst:
            dh = (0.004, 0.018, 0.02 if i != 1 else 0.085, 0.06)[st]
            P68.stacheldraht(M, m, pl, pr, rng, durchhang=dh)
            continue
        # gerissen: zwei Enden haengen von den Pfosten, das lange rollt sich am Boden ein (in der Zelle)
        xr = rng.uniform(-0.1, 0.15)
        for p, s in ((pl, 1), (pr, -1)):
            L = (xr - p[0]) * s + 0.02
            if L < 0.12:
                continue
            n = 7; pts = [p]
            for k in range(1, n + 1):
                f = k / n; yy = p[1] - (p[1] - 0.03) * f ** 1.6 * min(1.0, L / 0.6)
                pts.append(np.array([p[0] + s * L * 0.55 * math.sin(f * math.pi / 2), max(0.025, yy), p[2] + sz * 0.04 * f]))
            if st == 3 and L > 0.35:                                               # am Boden aufgerollt
                c = pts[-1]; r = 0.07
                for k in range(1, 9):
                    a = k / 8 * 1.8 * math.pi
                    pts.append(c + np.array([s * r * math.sin(a), 0.03 + 0.012 * math.sin(a * 0.5), sz * r * (1 - math.cos(a))]))
            draht_linie(M, m, pts, rng)
    gr = [("box", (-0.5, 0.5, 0.0, 1.0, zf - 0.07, zf + 0.07))]
    M.cols[:] = gr
    extras = dict(funktion="statisch", form="gerade", lage=lage, zustand=zust, block_masse=[1, 1, 1], remaster_von_alt=True,
                  alt_masse_m=[1.02, 1.12, 0.15], textur_quelle=TQ, schaden_beim_beruehren=True,
                  quellen=["Poly Haven CC0 weathered_planks; CC0 ls_beton (aus alten GLBs); Stacheldraht prozedural (p68)"])
    if st == 3: extras["zustand_info"] = "Pfosten schief zur Zellmitte, Kragen gebrochen, Draehte gerissen und am Boden aufgerollt, Strebe liegt im Feld"
    M.einpassen((-0.5, -0.01, -0.5), (0.5, 1.01, 0.5), rand=-0.005)
    return write_glb(os.path.join(out, nm + ".glb"), nm, M, extras=extras)


if __name__ == "__main__":
    os.makedirs(OUT, exist_ok=True)
    for l in _arg(2, list(LAGEN)):
        for z in _arg(3, ZUSTAENDE):
            r = baue(l, z, OUT); print(r["name"], r["dreiecke"], round(r["bytes"] / 1e6, 2), "MB", flush=True)
    if not (len(sys.argv) > 2 and sys.argv[2]):
        print(baue("mitte", "heil", OUT, grund=True)["name"])
