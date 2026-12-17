"""P60 alte Holztueren im ALTEN Look, aufgewertet (Lord 16.12. 17:36 "alte Bloecke behalten, nur AAA auf 10"; Skill ls-block-remaster;
Master v19 Kap. 04d). Vorlagen: block_katalog/tore_bb2/alt_referenz/holztueren/ (BB1 17.12., HERKUNFT.md).
Texturquelle zuerst: Originalsets laut HERKUNFT.md sind Poly-Haven-CC0 -> dieselben Scans in 2K, auf die Messwerte der alten Bilder
angeglichen (Mittelwert-Farbe per tint). Fab-Teile (Lack anthrazit, Beschlag) -> CC0 rusty_metal_02, dunkel matt angeglichen.

kellertuer (alt 1,00 x 2,00 x 0,22): breite rotbraune Kantholz-Zarge (Original weathered_planks rotbraun), Blatt aus 7 senkrechten
  grau-braunen Altholz-Brettern (Original old_planks_02) mit Nut, Nagelkoepfe oben/mitte/unten, schwarzer Schubriegel (Kasten,
  Riegelstange, Knebel nach unten) mit Schliesskloben auf der Zarge, Ringgriff an Rosette darunter, helle Betonschwelle, Schrauben in
  der Zarge. Alte Fehler NICHT uebernommen: offene Zargenenden oben (jetzt Sturz mit Stirnholz), Lage vorn ragte 3 cm aus der Zelle.

Gleiche IDs (ls_block_<tuer>_1x2, _mitte/_vorn/_hinten), Zustaende als neue IDs ..._<lage>_<zustand> (heil = gebraucht).
Knotenvertrag: Wurzel + -col, Blatt "blatt" dreht um die Bandachse (y), Clips open/close, Ruhelage zu. Zerstoert statisch in der Zelle."""
import os, sys, math, json, zlib
import numpy as np
sys.path.insert(0, os.path.dirname(__file__))
import phmat as PH
from glbbau import Mesh, write_glb

OUT = sys.argv[1] if len(sys.argv) > 1 else "/tmp/p60"
def _arg(i, alle): return sys.argv[i].split(",") if len(sys.argv) > i and sys.argv[i] else alle
ARTEN = ["kellertuer", "haustuer"]
ZUSTAENDE = ["heil", "verwittert", "beschaedigt", "zerstoert"]
H = 2.0

# Bauart je Tuer: Zargenbreite ZB (Ansicht), Tiefe ZT, Blattdicke FT, Lagen-Mittelpunkt (in der Zelle)
BAU = {"kellertuer": dict(ZB=0.085, ZT=0.20, FT=0.042, schwelle=0.035, lagen={"mitte": 0.0, "vorn": 0.395, "hinten": -0.395}),
       "haustuer": dict(ZB=0.075, ZT=0.18, FT=0.052, schwelle=0.02, lagen={"mitte": 0.0, "vorn": 0.405, "hinten": -0.405})}
TUER_K = 0.9          # Kachel Haustuer (medieval_wood, dunkelbraun gebeizt wie alt holz_tuer)
BLATT_K = 0.64        # Kachel Blatt (old_planks_02: 7 Bretter je Kachel -> Brett 0,092 m, 9 Bretter wie das Original)
FUGE_U = 32 / 2048    # erste Brettfuge im Scan (u), aus der Hoehenkarte


QUELLE = {
    "kellertuer": dict(alt_masse_m=[1.0, 2.0, 0.22], quellen=["Poly Haven CC0: old_planks_02, weathered_planks, concrete_wall_008, rusty_metal_02, rust_coarse_01"],
                       textur_quelle="cc0:old_planks_02+weathered_planks+concrete_wall_008 (Originalsets holz_alt/holz_scheune/beton, auf Messwerte angeglichen); "
                                     "Beschlag fab-angeglichen:rusty_metal_02 (Original lack_anthrazit Fab)"),
    "haustuer": dict(alt_masse_m=[1.0, 2.0, 0.187], quellen=["Poly Haven CC0: medieval_wood, metal_plate_02, rusty_metal_02, rust_coarse_01"],
                     textur_quelle="cc0:medieval_wood (Originalset holz_tuer, dunkelbraun gebeizt, auf Messwerte angeglichen); "
                                   "Beschlag/Schwelle/Briefschlitz fab-angeglichen:rusty_metal_02+metal_plate_02 (Original stahl/alu Fab), Glas eigen")}


def mats(art, zust):
    st = {"heil": 0, "verwittert": 1, "beschaedigt": 1, "zerstoert": 2}[zust]
    if art == "haustuer": return mats_haus(st)
    # Messwerte alt (HERKUNFT.md / Albedo-Mittel): holz_alt (83,67,53), holz_scheune (89,54,41), beton (133,125,102)
    blatt_t = [(83, 67, 53), (108, 102, 93), (112, 106, 98)][st]             # verwittert: Altholz vergraut silbrig
    zarge_t = [(89, 54, 41), (112, 80, 66), (116, 88, 74)][st]               # Rotbraun bleicht aus
    sfx = ["", "_alt", "_kaputt"][st]
    return dict(
        blatt=PH.mat("old_planks_02", BLATT_K, name="ls_kt_blatt" + sfx, n=1024, metal=0.0, tint=blatt_t, rough_add=0.05 * st),
        blatt_innen=PH.mat("old_planks_02", BLATT_K, name="ls_kt_blatt_innen" + sfx, n=512, metal=0.0, tint=tuple(int(c * 0.9) for c in blatt_t)),
        zarge=PH.mat("weathered_planks", 2.0, name="ls_kt_zarge" + sfx, n=1024, metal=0.0, tint=zarge_t, rough_add=0.05 * st),
        beton=PH.mat("concrete_wall_008", 2.0, name="ls_kt_schwelle", n=512, metal=0.0, tint=(133, 125, 102)),
        eisen=PH.mat("rusty_metal_02", 0.6, name="ls_kt_eisen" + sfx, n=256, metal=0.6, tint=(34, 33, 32), flach=0.55 - 0.2 * min(st, 1), rough_add=0.15,
                     rost_von="rust_coarse_01" if st else None, rost=0.2 * st, rost_fein=3, rost_ton=0.6),
    )


def mats_haus(st):
    """Haustuer: alles holz_tuer = medieval_wood dunkelbraun gebeizt (alt Mittel 86,58,38); Beschlag/Schwelle schwarz (alt Fab stahl/alu),
    Briefschlitz Zink (alt Fab alu -> metal_plate_02 hell), Glas dunkel mit Kratzern."""
    holz_t = [(86, 58, 38), (112, 94, 78), (118, 102, 88)][st]; sfx = ["", "_alt", "_kaputt"][st]       # verwittert: Beize bleicht grau-braun aus; sfx = ["", "_alt", "_kaputt"][st]
    holz = PH.mat("medieval_wood", TUER_K, name="ls_ht_holz" + sfx, n=1024, metal=0.0, tint=holz_t, rough_add=0.06 * st)
    glas = PH.farbe("ls_ht_glas" + sfx, (34, 40, 44) if st == 0 else (52, 56, 52), rough=0.12 + 0.2 * st); glas.alpha = 0.86 + 0.05 * st; glas.double = True
    return dict(holz=holz, quer=holz, zarge=holz, glas=glas,
                eisen=PH.mat("rusty_metal_02", 0.6, name="ls_ht_eisen" + sfx, n=256, metal=0.6, tint=(36, 35, 34), flach=0.6 - 0.2 * min(st, 1), rough_add=0.12,
                             rost_von="rust_coarse_01" if st else None, rost=0.15 * st, rost_fein=3, rost_ton=0.6),
                zink=PH.mat("metal_plate_02", 0.5, name="ls_ht_zink" + sfx, n=256, metal=0.9, grau=0.8, dunkel=1.35 - 0.15 * st, rough_add=0.05 * st),
                schwelle=PH.mat("metal_plate_02", 1.0, name="ls_ht_schwelle", n=256, metal=0.8, tint=(40, 40, 40)))


def quer(B, mat, x0, x1, y0, y1, z0, z1, ch=0.003):
    """Waagerechtes Holzteil mit Laengsmaserung (senkrecht bauen und drehen)."""
    L, h = x1 - x0, y1 - y0; mk = B.mark(); B.box(mat, 0.3 - h / 2, 0.3 + h / 2, 0.1, 0.1 + L, z0, z1, ch=ch, col=False)
    B.xform(mk, None, (-0.3, -0.1 - L / 2, 0.0)); B.xform(mk, np.array([[0.0, -1, 0], [1, 0, 0], [0, 0, 1]]), ((x0 + x1) / 2, (y0 + y1) / 2, 0.0))


def ring(B, mat, c, R, r, n=14, ebene="xy"):
    pts = []
    for k in range(n + 1):
        a = 2 * math.pi * k / n; d = np.array([math.sin(a) * R, -math.cos(a) * R, 0.0]) if ebene == "xy" else np.array([math.sin(a) * R, 0.0, -math.cos(a) * R])
        pts.append(np.asarray(c) + d)
    for k in range(n): B.tube(mat, pts[k], pts[k + 1], r, segs=6, col=False)


def nagel(B, mat, x, y, z, s=1):
    B.tube(mat, (x, y, z), (x, y, z + s * 0.004), 0.0065, segs=7, col=False)


def zarge(M, m, b, zc, rng):
    ZB, ZT = b["ZB"], b["ZT"]; z0, z1 = zc - ZT / 2, zc + ZT / 2
    for x0 in (-0.5, 0.5 - ZB):
        M.box(m["zarge"], x0, x0 + ZB, b["schwelle"], H - ZB, z0, z1, ch=0.006)
    # Sturz ueber die volle Breite (alte offene Enden geschlossen), Maserung laengs: senkrecht bauen, um 90 Grad drehen
    u0 = 0.7; mk = M.mark(); M.box(m["zarge"], u0 - ZB / 2, u0 + ZB / 2, 0.2, 1.2, z0, z1, ch=0.006)
    M.xform(mk, None, (-u0, -0.7, 0.0)); M.xform(mk, np.array([[0.0, -1, 0], [1, 0, 0], [0, 0, 1]]), (0.0, H - ZB / 2, 0.0))
    # Anschlagleiste (Falz) innen um die Oeffnung, auf der Innenseite des Blatts
    za0, za1 = zc - 0.012 - 0.03, zc - 0.012
    M.box(m["zarge"], -0.5 + ZB, -0.5 + ZB + 0.022, b["schwelle"], H - ZB, za0, za1, ch=0.002, col=False)
    M.box(m["zarge"], 0.5 - ZB - 0.022, 0.5 - ZB, b["schwelle"], H - ZB, za0, za1, ch=0.002, col=False)
    M.box(m["zarge"], -0.5 + ZB, 0.5 - ZB, H - ZB - 0.022, H - ZB, za0, za1, ch=0.002, col=False)
    M.box(m["beton"], -0.5, 0.5, 0.0, b["schwelle"], z0 - 0.0, z1, ch=0.004)    # Betonschwelle
    for x in (-0.5 + ZB / 2, 0.5 - ZB / 2):                                     # Schrauben in der Zarge (vorn)
        for y in (0.35, 0.95, 1.55):
            yy = y + rng.uniform(-0.05, 0.05)
            M.tube(m["eisen"], (x, yy, z1), (x, yy, z1 + 0.003), 0.007, segs=7, col=False)


def decal_mats(art, zust, fugen=0, hell=False):
    """Feuchte-/Rostspuren als Alpha-Aufleger (verwittert+): Fuss = dunkler feuchter Saum mit Algen/Moos und Faeule an den Brettenden,
    Laeufer = Rostfahne unter dem Beschlag. Prozedural (eigen), Farben aus den Scans rust_coarse_01 / Moos gemessen."""
    from PIL import Image
    import io
    from glbbau import Mat
    st = {"verwittert": 1.0, "beschaedigt": 1.15, "zerstoert": 1.4}[zust]; rng = np.random.default_rng(zlib.crc32((art + zust).encode()))
    def rausch(n, cells):
        r = rng.random(cells).astype(np.float32)
        return np.asarray(Image.fromarray((r * 255).astype(np.uint8)).resize(n, Image.BICUBIC), np.float32) / 255
    W, Hh = 512, 256; yy = np.linspace(1, 0, Hh)[:, None] * np.ones((1, W))          # v 0 oben -> Bild oben = 0,45 m, unten = Boden
    n1 = rausch((W, Hh), (6, 24)); n2 = rausch((W, Hh), (16, 64)); n3 = rausch((W, Hh), (32, 128))
    feucht = np.clip((1 - yy) ** 1.6 * 1.25 * (0.75 + 0.5 * n1) - 0.12, 0, 1) * min(1.0, 0.75 * st)
    xx = np.ones((Hh, 1)) * np.linspace(0, 1, W)[None, :]
    fm = np.exp(-((((xx * fugen) + 0.5) % 1.0 - 0.5) / 0.09) ** 2) if fugen else np.zeros_like(xx)       # in den Fugen hoeher hinauf
    gross = rausch((W, Hh), (5, 3)); hoch = (1 - yy) + 0.35 * fm * (0.5 + gross) + 0.25 * (gross - 0.5)
    moos = np.clip((n2 * 0.6 + gross * 0.4 - 0.45) * 3.0, 0, 1) * np.clip((1 - np.clip(1 - hoch, 0, 1)) ** 2.0 * 1.7, 0, 1) * min(1.0, 0.9 * st)
    faeule = np.clip((1 - yy) ** 8 * 2.0 * (0.6 + 0.6 * n3), 0, 1) * min(1.0, st)
    col = np.zeros((Hh, W, 3), np.float32) + (np.array([96, 92, 80]) if hell else np.array([38, 30, 22]))     # dunkles Holz: Spritzschmutz hell
    col = col * (1 - moos[..., None]) + np.array([66, 84, 34]) * (0.75 + 0.6 * n3[..., None]) * moos[..., None]
    col = col * (1 - faeule[..., None]) + np.array([24, 18, 14]) * faeule[..., None]
    al = np.clip(np.maximum(feucht * 0.75, np.maximum(moos * 0.95, faeule)), 0, 1)
    def png(c, a):
        bio = io.BytesIO(); Image.fromarray(np.dstack([np.clip(c, 0, 255), a * 255]).astype(np.uint8), "RGBA").save(bio, "PNG"); return bio.getvalue()
    def flach(n):
        bio = io.BytesIO(); Image.new("RGB", (n, n), (128, 128, 255)).save(bio, "JPEG"); nb = bio.getvalue()
        bio = io.BytesIO(); Image.new("RGB", (n, n), (255, 235, 0)).save(bio, "JPEG"); return nb, bio.getvalue()
    nb, ob = flach(8)
    fuss = Mat("ls_ht_fuss_%s_%s" % (art, zust), "x", custom=(png(col, al), nb, ob), metal=0.0, rough=1.0, alpha=1.0); fuss.noatlas = True
    W2, H2 = 64, 256; y2 = np.linspace(0, 1, H2)[:, None]; x2 = np.linspace(-1, 1, W2)[None, :]
    breit = 0.35 + 0.5 * y2; nn = rausch((W2, H2), (4, 16))
    a2 = np.clip(1 - np.abs(x2) / breit, 0, 1) ** 1.5 * np.clip(1 - y2, 0, 1) ** 0.8 * (0.6 + 0.6 * nn) * min(1.0, 0.7 * st)
    c2 = np.zeros((H2, W2, 3)) + np.array([92, 52, 28])
    lauf = Mat("ls_ht_rostlauf_%s_%s" % (art, zust), "x", custom=(png(c2, np.clip(a2, 0, 1)), nb, ob), metal=0.0, rough=1.0, alpha=1.0); lauf.noatlas = True
    return fuss, lauf


def aufleger(B, mat, x0, x1, y0, y1, z):
    """Rechteck in der Ebene z (Blick +z), UV 0..1 (v = 0 oben)."""
    B.tri(mat, (x0, y0, z), (x1, y0, z), (x1, y1, z), hint=np.array([0, 0, 1.0]), uvs=[(0, 1), (1, 1), (1, 0)])
    B.tri(mat, (x0, y0, z), (x1, y1, z), (x0, y1, z), hint=np.array([0, 0, 1.0]), uvs=[(0, 1), (1, 0), (0, 0)])


def splitter(B, mat, x0, x1, yb, s, FT, rng, n=4, innen=True):
    """Gesplitterte Bruchkante quer zur Faser: n laengs gerissene Spaene verschiedener Laenge, einige nach innen (-z) gebogen."""
    w_ = (x1 - x0) / n
    for j in range(n):
        L = rng.uniform(0.03, 0.16); xa = x0 + j * w_ + rng.uniform(0, 0.003); xb = xa + w_ * rng.uniform(0.6, 0.95)
        za, zb = -FT / 2 + rng.uniform(0, FT * 0.3), FT / 2 - rng.uniform(0, FT * 0.3)
        mk = B.mark(); B.box(mat, xa, xb, 0.0 if s > 0 else -L, L if s > 0 else 0.0, za, zb, ch=0.0008, col=False)
        kn = rng.uniform(0.0, 0.5) if (innen and rng.random() < 0.6) else rng.uniform(-0.08, 0.08)          # Knick nach innen (-z)
        kn *= s
        R = np.array([[1, 0, 0], [0, math.cos(kn), math.sin(kn)], [0, -math.sin(kn), math.cos(kn)]])
        B.xform(mk, R, (0.0, yb, 0.0))


def blatt(m, b, zust, rng):
    """Kellertuer-Blatt lokal: Bandachse x = 0 (links), Blatt nach +x, Aussenseite +z. 9 schmale Bretter mit tiefer V-Fuge
    (Fase 6 mm) wie das Original, Nagelreihen oben und unten auf den Querriegeln dahinter."""
    FT = b["FT"]; bw = 1.0 - 2 * b["ZB"] - 0.006; y0, y1 = b["schwelle"] + 0.008, H - b["ZB"] - 0.004
    B = Mesh(); nb = 9; w_ = bw / nb
    loch = {}
    if zust == "beschaedigt":                                  # laengliches, entlang der Faser gesplittertes Loch + abgebrochenes Brettende
        k = int(rng.integers(2, nb - 3)); lo = rng.uniform(0.18, 0.4); loch[k] = (lo, lo + rng.uniform(0.35, 0.55))
        loch[k + 1] = (lo + 0.08, lo + rng.uniform(0.2, 0.3)); loch[nb - 2] = (0.0, rng.uniform(0.07, 0.12))
    if zust == "zerstoert":                                    # eingetreten: zwei Bretter weitgehend weg, Nachbarn angebrochen
        k = int(rng.integers(2, nb - 4))
        loch[k] = (0.0, rng.uniform(1.0, 1.4)); loch[k + 1] = (rng.uniform(0.15, 0.3), rng.uniform(1.1, 1.5)); loch[k + 2] = (rng.uniform(0.4, 0.6), rng.uniform(0.75, 0.95))
    for k in range(nb):
        slot = int(rng.integers(0, 7)); u0 = (FUGE_U + slot / 7.0) * BLATT_K + 0.004
        xa, xb = k * w_, (k + 1) * w_; dx = u0 - xa; dz = rng.uniform(-0.0015, 0.0015)
        teile = [(y0, y1)]
        if k in loch: a, c = loch[k]; teile = [(y0, y0 + a), (y0 + c, y1)]
        for (ya, yb) in teile:
            if yb - ya < 0.03: continue
            mk = B.mark(); B.box(m["blatt"], xa + dx, xb + dx, ya, yb, -FT / 2 + dz, FT / 2 + dz, ch=0.006, col=False); B.xform(mk, None, (-dx, 0, 0))
        if k in loch:
            a, c = loch[k]
            if a > 0.03: splitter(B, m["blatt"], xa + 0.004, xb - 0.004, y0 + a, 1, FT, rng)
            if y0 + c < y1 - 0.03: splitter(B, m["blatt"], xa + 0.004, xb - 0.004, y0 + c, -1, FT, rng)
        for y in (y1 - 0.075, y0 + 0.1):                                       # Nagelreihen auf den Querriegeln
            if k in loch and y0 + loch[k][0] - 0.02 < y < y0 + loch[k][1] + 0.02: continue
            for xx in (xa + w_ * 0.32, xa + w_ * 0.68):
                yy = y + rng.uniform(-0.012, 0.012)
                B.tube(m["eisen"], (xx, yy, FT / 2 + dz - 0.001), (xx, yy, FT / 2 + dz + 0.004), 0.0085, segs=8, col=False)
    for y in (y0 + 0.1, 1.0, y1 - 0.075):                                      # Querriegel innen
        B.box(m["blatt_innen"], 0.04, bw - 0.04, y - 0.065, y + 0.065, -FT / 2 - 0.024, -FT / 2, ch=0.004, col=False)
    ze = FT / 2; yr = 1.12; xk0, xk1 = bw - 0.30, bw - 0.08
    B.box(m["eisen"], xk0 - 0.10, xk0, yr - 0.022, yr + 0.022, ze, ze + 0.006, ch=0.001, col=False)
    B.box(m["eisen"], xk0, xk1, yr - 0.03, yr + 0.03, ze, ze + 0.028, ch=0.003, col=False)
    B.tube(m["eisen"], (xk0 + 0.02, yr, ze + 0.034), (bw + 0.035, yr, ze + 0.034), 0.0125, segs=10, col=False)
    xkn = xk0 + 0.06; B.tube(m["eisen"], (xkn, yr, ze + 0.034), (xkn, yr - 0.085, ze + 0.04), 0.0075, segs=8, col=False)
    for xx in (xk0 - 0.07, xk0 + 0.02, xk1 - 0.02): B.tube(m["eisen"], (xx, yr, ze + 0.006), (xx, yr, ze + 0.01), 0.0065, segs=7, col=False)
    xr, yg = bw - 0.16, 0.88
    B.tube(m["eisen"], (xr, yg, ze), (xr, yg, ze + 0.012), 0.032, segs=14, col=False)
    B.tube(m["eisen"], (xr, yg + 0.005, ze + 0.012), (xr, yg + 0.005, ze + 0.026), 0.009, segs=8, col=False)
    ring(B, m["eisen"], (xr, yg - 0.04, ze + 0.03), 0.045, 0.0065, ebene="xy")
    if zust != "heil":                                                          # Feuchte am Fuss + Rostlaeufer unter Riegel und Ring
        fuss, lauf = decal_mats("kellertuer", zust, fugen=9)
        aufleger(B, fuss, 0.0, bw, y0, y0 + 0.45, ze + 0.0025)
        aufleger(B, lauf, xk0 + 0.01, xk0 + 0.09, yr - 0.38, yr - 0.03, ze + 0.0028)
        aufleger(B, lauf, xk1 - 0.06, xk1 + 0.01, yr - 0.30, yr - 0.03, ze + 0.0029)
        aufleger(B, lauf, xr - 0.04, xr + 0.04, yg - 0.42, yg - 0.03, ze + 0.0027)
    B.cols.append(("box", (0.0, bw, y0, y1, -FT / 2, FT / 2)))
    return B, bw


def kloben(M, m, b, zc, ze, rng=None, gerissen=False):
    """Schliesskloben (Winkel) auf der Zarge rechts; gerissen: haengt an einer Schraube schief herunter."""
    mk = M.mark()
    xk = 0.5 - b["ZB"]                                  # Kloben-Winkel: Platte auf der Zargen-Vorderseite, Lasche bis vor die Riegelstange
    M.box(m["eisen"], xk - 0.012, xk + 0.05, 1.12 - 0.05, 1.12 + 0.05, zc + b["ZT"] / 2, zc + b["ZT"] / 2 + 0.006, ch=0.002, col=False)
    M.box(m["eisen"], xk - 0.012, xk - 0.004, 1.12 - 0.045, 1.12 + 0.045, ze + 0.014, zc + b["ZT"] / 2, ch=0.001, col=False)
    M.tube(m["eisen"], (xk + 0.03, 1.035, zc + b["ZT"] / 2), (xk + 0.03, 1.035, zc + b["ZT"] / 2 + 0.006), 0.009, segs=7, col=False)
    if gerissen:
        xk = 0.5 - b["ZB"]; p = np.array([xk + 0.03, 1.035, 0.0]); a = math.radians(-35)
        R = np.array([[math.cos(a), -math.sin(a), 0], [math.sin(a), math.cos(a), 0], [0, 0, 1.0]])
        M.xform(mk, None, -p); M.xform(mk, R, p)


def zarge_haus(M, m, b, zc):
    """Haustuer-Zarge: dunkelbraune Kantholzpfosten + Sturz (Laengsmaserung), vorn umlaufende Bekleidung als Stufe, Anschlag mit Dichtung,
    schwarze Metallschwelle mit Gummi (wie alt: mat_rahmen_alu/dichtung)."""
    ZB, ZT = b["ZB"], b["ZT"]; z0, z1 = zc - ZT / 2, zc + ZT / 2; s = b["schwelle"]
    for x0 in (-0.5, 0.5 - ZB):
        mk = M.mark(); M.box(m["zarge"], 0.2, 0.2 + ZB, s, H - ZB, z0, z1 - 0.016, ch=0.005); M.xform(mk, None, (x0 - 0.2, 0, 0))
    quer(M, m["zarge"], -0.5, 0.5, H - ZB, H, z0, z1 - 0.016, ch=0.005)
    # Bekleidung vorn (Stufe), schmaler als die Zarge -> zweistufiges Profil wie alt
    for x0, x1 in ((-0.5, -0.5 + ZB - 0.012), (0.5 - ZB + 0.012, 0.5)):
        M.box(m["zarge"], x0, x1, s, H - ZB + 0.012, z1 - 0.016, z1, ch=0.004, col=False)
    quer(M, m["zarge"], -0.5, 0.5, H - ZB + 0.012, H, z1 - 0.016, z1, ch=0.004)
    za0, za1 = zc - b["FT"] / 2 - 0.026, zc - b["FT"] / 2 - 0.004                     # Anschlag hinter dem Blatt + Dichtung
    for x0, x1 in ((-0.5 + ZB, -0.5 + ZB + 0.02), (0.5 - ZB - 0.02, 0.5 - ZB)):
        M.box(m["zarge"], x0, x1, s, H - ZB, za0, za1, ch=0.002, col=False)
        M.box(m["schwelle"], x0, x1, s, H - ZB, za1, za1 + 0.004, ch=0.0, col=False)
    M.box(m["zarge"], -0.5 + ZB, 0.5 - ZB, H - ZB - 0.02, H - ZB, za0, za1, ch=0.002, col=False)
    M.box(m["schwelle"], -0.5, 0.5, 0.0, s, z0, z1, ch=0.003)
    M.box(m["schwelle"], -0.5 + ZB, 0.5 - ZB, s, s + 0.012, za0, za1 + 0.004, ch=0.002, col=False)
    for x in (-0.5 + ZB / 2, 0.5 - ZB / 2):
        for y in (0.4, 1.0, 1.6):
            M.tube(m["eisen"], (x, y, z1), (x, y, z1 + 0.003), 0.0075, segs=7, col=False)


def blatt_haus(m, b, zust, rng):
    """Haustuer-Blatt (alt welle4): Rahmen aus Friesen, oben zweigeteiltes Fenster mit Sprosse, darunter zwei Querbretter (alter offener
    Schlitz geschlossen), unten Fuellung aus schmalen senkrechten Brettern, Briefschlitz Zink, Langschild-Druecker schwarz."""
    FT = b["FT"]; bw = 1.0 - 2 * b["ZB"] - 0.006; y0, y1 = b["schwelle"] + 0.008, H - b["ZB"] - 0.004
    B = Mesh(); h = m["holz"]; F = 0.085; z0, z1 = -FT / 2, FT / 2
    B.box(h, 0.0, F, y0, y1, z0, z1, ch=0.004, col=False); B.box(h, bw - F, bw, y0, y1, z0, z1, ch=0.004, col=False)
    quer(B, h, F, bw - F, y1 - F, y1, z0, z1, ch=0.004); quer(B, h, F, bw - F, y0, y0 + 0.12, z0, z1, ch=0.004)
    quer(B, h, F, bw - F, 1.10, 1.20, z0, z1 - 0.004, ch=0.004); quer(B, h, F, bw - F, 1.20, 1.30, z0, z1, ch=0.004)
    # Fenster: zwei Scheiben, Mittelsprosse, Glasleisten vorn
    gy0, gy1 = 1.30, y1 - F; xm = bw / 2
    B.box(h, xm - 0.018, xm + 0.018, gy0, gy1, z0 + 0.008, z1 - 0.004, ch=0.003, col=False)
    kaputt = set()
    if zust == "beschaedigt": kaputt = {int(rng.integers(0, 2))}
    if zust == "zerstoert": kaputt = {0, 1}
    for i, (xa, xb) in enumerate(((F, xm - 0.018), (xm + 0.018, bw - F))):
        for (ax0, ax1, ay0, ay1) in ((xa, xb, gy0, gy0 + 0.02), (xa, xb, gy1 - 0.02, gy1), (xa, xa + 0.02, gy0, gy1), (xb - 0.02, xb, gy0, gy1)):
            B.box(h, ax0, ax1, ay0, ay1, 0.006, z1 - 0.008, ch=0.002, col=False)
        if i in kaputt:                                         # Scherben: Restzacken im Falz, Mitte fehlt
            for (cx, cy) in ((xa + 0.02, gy0 + 0.02), (xb - 0.02, gy0 + 0.02), (xa + 0.02, gy1 - 0.02), (xb - 0.02, gy1 - 0.02)):
                sx = 1 if cx < (xa + xb) / 2 else -1; sy = 1 if cy < (gy0 + gy1) / 2 else -1
                a_, c_ = rng.uniform(0.04, 0.2), rng.uniform(0.05, 0.3)          # gezackte Restscherbe: Faecher vom Eck ueber 3 Zacken
                pts = [(cx + sx * a_, cy)]
                for t in (0.3, 0.55, 0.8):
                    r_ = rng.uniform(0.35, 1.05)
                    pts.append((cx + sx * a_ * (1 - t) * r_, cy + sy * c_ * t * r_))
                pts.append((cx, cy + sy * c_))
                for p, q in zip(pts[:-1], pts[1:]):
                    B.tri(m["glas"], (cx, cy, 0.0), (p[0], p[1], 0.0), (q[0], q[1], 0.0), hint=np.array([0, 0, 1.0]))
            if zust == "beschaedigt":                            # halbe Scheibe steckt noch
                B.tri(m["glas"], (xa + 0.02, gy0 + 0.02, 0.0), (xb - 0.02, gy0 + 0.02, 0.0), (xa + 0.02, gy0 + rng.uniform(0.25, 0.4), 0.0), hint=np.array([0, 0, 1.0]))
        else:
            B.box(m["glas"], xa + 0.012, xb - 0.012, gy0 + 0.012, gy1 - 0.012, -0.003, 0.003, ch=0.0, col=False)
    # Fuellung: schmale senkrechte Bretter, zurueckgesetzt
    nb = 9; px0, px1 = F, bw - F; w_ = (px1 - px0) / nb; fy0, fy1 = y0 + 0.12, 1.10
    loch = {}
    if zust == "beschaedigt": k = int(rng.integers(1, nb - 2)); loch[k] = (0.08, rng.uniform(0.35, 0.5))
    if zust == "zerstoert": k = int(rng.integers(1, nb - 3)); loch[k] = (0.0, rng.uniform(0.6, 0.85)); loch[k + 1] = (0.1, rng.uniform(0.4, 0.6))
    for k in range(nb):
        xa, xb = px0 + k * w_, px0 + (k + 1) * w_; dx = rng.uniform(0, 0.6)
        teile = [(fy0, fy1)] if k not in loch else [(fy0, fy0 + loch[k][0]), (fy0 + loch[k][1], fy1)]
        for (ya, yb_) in teile:
            if yb_ - ya < 0.03: continue
            mk = B.mark(); B.box(h, xa + dx, xb + dx, ya, yb_, z0 + 0.012, z1 - 0.012, ch=0.004, col=False); B.xform(mk, None, (-dx, 0, 0))
        if k in loch:
            a, c = loch[k]
            if a > 0.03: splitter(B, h, xa + 0.003, xb - 0.003, fy0 + a, 1, FT - 0.024, rng, n=3)
            if fy0 + c < fy1 - 0.03: splitter(B, h, xa + 0.003, xb - 0.003, fy0 + c, -1, FT - 0.024, rng, n=3)
    # Briefschlitz Zink mit dunkler Oeffnung
    xs = bw / 2 - 0.02; ys = 0.95; zf = z1 - 0.012
    B.box(m["zink"], xs - 0.13, xs + 0.13, ys - 0.035, ys + 0.035, zf, zf + 0.006, ch=0.0025, col=False)
    B.box(m["eisen"], xs - 0.105, xs + 0.105, ys - 0.012, ys + 0.012, zf + 0.0045, zf + 0.0068, ch=0.0, col=False)
    # Langschild-Druecker schwarz (aussen + innen)
    xd = bw - 0.045
    for sg in (1, -1):
        zz = z1 if sg > 0 else z0
        B.box(m["eisen"], xd - 0.022, xd + 0.022, 0.93, 1.20, zz if sg > 0 else zz - 0.007, zz + 0.007 if sg > 0 else zz, ch=0.003, col=False)
        B.tube(m["eisen"], (xd, 1.15, zz), (xd, 1.15, zz + sg * 0.05), 0.01, segs=10, col=False)
        B.tube(m["eisen"], (xd, 1.15, zz + sg * 0.05), (xd - 0.135, 1.15, zz + sg * 0.055), 0.0095, segs=10, col=False)
        B.tube(m["schwelle"], (xd, 0.99, zz + sg * 0.007), (xd, 0.99, zz + sg * 0.0075), 0.006, segs=8, col=False)
    if zust != "heil":
        fuss, lauf = decal_mats("haustuer", zust, fugen=9, hell=True)
        aufleger(B, fuss, 0.0, bw, y0, y0 + 0.42, z1 + 0.0025)
        aufleger(B, lauf, xd - 0.035, xd + 0.035, 0.62, 0.93, z1 + 0.0075)
        aufleger(B, lauf, xs - 0.12, xs - 0.04, 0.62, 0.915, zf + 0.0025)
    B.cols.append(("box", (0.0, bw, y0, y1, z0, z1)))
    return B, bw


def name(art, lage, zust, grund=False):
    base = "ls_block_%s_holz_1x2" % art
    if grund: return base
    return "%s_%s%s" % (base, lage, "" if zust == "heil" else "_" + zust)


def merge(M, B):
    for k_, d in B.prims.items():
        if k_ in M.prims:
            o = len(M.prims[k_]["P"])
            for key in ("P", "N", "T", "C", "S"): M.prims[k_].setdefault(key, []).extend(d.get(key, []))
            M.prims[k_]["I"].extend([i + o for i in d["I"]])
        else: M.prims[k_] = d
    M.cols.extend(B.cols)


def baue(art, lage, zust, out, grund=False):
    b = BAU[art]; zc = b["lagen"][lage]; nm = name(art, lage, zust, grund)
    rng = np.random.default_rng(zlib.crc32(repr((art, lage, zust)).encode()))
    m = mats(art, zust); M = Mesh()
    if art == "haustuer": zarge_haus(M, m, b, zc); B, bw = blatt_haus(m, b, zust, rng)
    else: zarge(M, m, b, zc, rng); B, bw = blatt(m, b, zust, rng)
    zfl = zc + 0.0                                    # Blatt vor dem Falz
    xb = -0.5 + b["ZB"] + 0.003
    # Schliesskloben auf der Zarge rechts, nimmt die Riegelstange auf
    ze = zfl + b["FT"] / 2
    if art == "kellertuer": kloben(M, m, b, zc, ze, gerissen=(zust == "zerstoert"))
    auf = 1 if lage != "vorn" else -1
    extras = dict(block_masse=[1, 2, 1], lage=lage, zustand=zust, variante=art, bauart="%s_holz_1x2" % art, remaster_von_alt=True,
                  oeffnung_licht=[round(bw - 0.01, 3), round(H - b["ZB"] - b["schwelle"], 3)], aufschlag="aussen" if auf > 0 else "innen",
                  braucht_strom=False, strom_fallback="keiner", verbrauch_w=0, **QUELLE[art])
    if zust == "zerstoert":       # oberes Band ausgerissen: Blatt kippt um das untere Band, haengt verkantet einen Spalt offen in der Zarge
        mk = ({}, 0)
        a = math.radians(rng.uniform(4.0, 5.5)); R = np.array([[math.cos(-a), -math.sin(-a), 0], [math.sin(-a), math.cos(-a), 0], [0, 0, 1.0]])
        d = 1.0 if zc < -0.01 else -1.0                                       # eingetreten nach innen (-z), hinten nur Richtung Zellmitte
        yaw = -d * math.radians(rng.uniform(20, 26)); Ry = np.array([[math.cos(yaw), 0, math.sin(yaw)], [0, 1, 0], [-math.sin(yaw), 0, math.cos(yaw)]])
        B.xform(mk, Ry @ R, (xb, -0.006, zfl))
        merge(M, B); M.einpassen((-0.5, 0.0, -0.5), (0.5, 2.0, 0.5), rand=0.01)
        os.environ["LS_COLNAME"] = "-colonly"
        return write_glb(os.path.join(out, nm + ".glb"), nm, M, extras=dict(extras, funktion="statisch", clips=[],
                         zustand_info="oberes Band ausgerissen, Blatt abgesackt und verkantet, Bretter herausgebrochen"))
    os.environ["LS_COLNAME"] = "-col"
    T = 1.2; ks = [0.0, 0.25, 0.5, 0.75, 1.0]
    ang = [auf * math.radians(100) * (1 - math.cos(math.pi * k)) / 2 for k in ks]
    q = [(0.0, math.sin(a / 2), 0.0, math.cos(a / 2)) for a in ang]
    anims = [dict(name="open", kanaele=[dict(node="blatt", path="rotation", values=q)], times=[k * T for k in ks]),
             dict(name="close", kanaele=[dict(node="blatt", path="rotation", values=q[::-1])], times=[k * T for k in ks])]
    return write_glb(os.path.join(out, nm + ".glb"), nm, M, parts={"blatt": B}, part_t={"blatt": [xb, 0.0, zfl]}, anims=anims,
                     extras=dict(extras, funktion="animiert", clips=["open", "close"], ruhelage="zu", dauer_s=T, oeffnet="drehen"))


if __name__ == "__main__":
    os.makedirs(OUT, exist_ok=True)
    for a in _arg(2, ARTEN):
        for l in _arg(3, list(BAU[a]["lagen"])):
            for z in _arg(4, ZUSTAENDE):
                r = baue(a, l, z, OUT); print(r["name"], r["dreiecke"], round(r["bytes"] / 1e6, 2), "MB", flush=True)
        r = baue(a, "mitte", "heil", OUT, grund=True); print(r["name"])
