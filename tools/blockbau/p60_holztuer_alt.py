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
ARTEN = ["kellertuer", "haustuer", "innentuer"]
ZUSTAENDE = ["heil", "verwittert", "beschaedigt", "zerstoert"]
H = 2.0

# Bauart je Tuer: Zargenbreite ZB (Ansicht), Tiefe ZT, Blattdicke FT, Lagen-Mittelpunkt (in der Zelle)
BAU = {"kellertuer": dict(ZB=0.085, ZT=0.20, FT=0.042, schwelle=0.035, lagen={"mitte": 0.0, "vorn": 0.395, "hinten": -0.395}),
       "haustuer": dict(ZB=0.075, ZT=0.18, FT=0.052, schwelle=0.02, lagen={"mitte": 0.0, "vorn": 0.405, "hinten": -0.405}),
       "innentuer": dict(ZB=0.07, ZT=0.17, FT=0.04, schwelle=0.0, lagen={"mitte": 0.0, "vorn": 0.41, "hinten": -0.41})}
INNEN_K = 1.83        # oak_veneer_01: Echtmass 1,83 m
TUER_K = 0.9          # Kachel Haustuer (medieval_wood, dunkelbraun gebeizt wie alt holz_tuer)
BLATT_K = 0.64        # Kachel Blatt (old_planks_02: 7 Bretter je Kachel -> Brett 0,092 m, 9 Bretter wie das Original)
FUGE_U = 32 / 2048    # erste Brettfuge im Scan (u), aus der Hoehenkarte


QUELLE = {
    "kellertuer": dict(alt_masse_m=[1.0, 2.0, 0.22], quellen=["Poly Haven CC0: old_planks_02, weathered_planks, concrete_wall_008, rusty_metal_02, rust_coarse_01"],
                       textur_quelle="cc0:old_planks_02+weathered_planks+concrete_wall_008 (Originalsets holz_alt/holz_scheune/beton, auf Messwerte angeglichen); "
                                     "Beschlag fab-angeglichen:rusty_metal_02 (Original lack_anthrazit Fab)"),
    "innentuer": dict(alt_masse_m=[1.0, 2.055, 0.175], quellen=["Poly Haven CC0: oak_veneer_01, metal_plate_02, rusty_metal_02"],
                      textur_quelle="cc0:oak_veneer_01 (Originalset holz_innen, auf Messwerte angeglichen); Baender/Druecker fab-angeglichen:rusty_metal_02+metal_plate_02 (Original stahl/alu Fab)"),
    "haustuer": dict(alt_masse_m=[1.0, 2.0, 0.187], quellen=["Poly Haven CC0: medieval_wood, metal_plate_02, rusty_metal_02, rust_coarse_01"],
                     textur_quelle="cc0:medieval_wood (Originalset holz_tuer, dunkelbraun gebeizt, auf Messwerte angeglichen); "
                                   "Beschlag/Schwelle/Briefschlitz fab-angeglichen:rusty_metal_02+metal_plate_02 (Original stahl/alu Fab), Glas eigen")}


def mats(art, zust):
    st = {"heil": 0, "verwittert": 1, "beschaedigt": 1, "zerstoert": 2}[zust]
    if art == "haustuer": return mats_haus(st)
    if art == "innentuer": return mats_innen(st)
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


def mats_innen(st):
    """Innentuer: Eiche furniert (alt holz_innen = oak_veneer_01, Mittel 121,90,60), Baender/Druecker schwarz, Dichtung schwarz."""
    t = [(127, 92, 55), (140, 102, 50), (128, 100, 70)][st]; sfx = ["", "_alt", "_kaputt"][st]          # Lack leicht vergilbt, verwittert staerker
    holz = PH.mat("oak_veneer_01", INNEN_K, name="ls_it_holz" + sfx, n=1024, metal=0.0, tint=t, rough_add=0.12 * st)
    return dict(holz=holz, zarge=holz,
                eisen=PH.mat("metal_plate_02", 0.5, name="ls_it_beschlag" + sfx, n=256, metal=0.85, tint=(38, 38, 38), flach=0.4, rough_add=0.1 + 0.08 * st),
                schwelle=PH.farbe("ls_it_dichtung", (48, 46, 43), rough=0.85),
                kern=kern_mat())


def quer(B, mat, x0, x1, y0, y1, z0, z1, ch=0.003, off=0.0):
    """Waagerechtes Holzteil mit Laengsmaserung (senkrecht bauen und drehen); off verschiebt die Maserung (UV)."""
    L, h = x1 - x0, y1 - y0; mk = B.mark(); B.box(mat, 0.3 + off - h / 2, 0.3 + off + h / 2, 0.1 + off, 0.1 + off + L, z0, z1, ch=ch, col=False)
    B.xform(mk, None, (-0.3 - off, -0.1 - off - L / 2, 0.0)); B.xform(mk, np.array([[0.0, -1, 0], [1, 0, 0], [0, 0, 1]]), ((x0 + x1) / 2, (y0 + y1) / 2, 0.0))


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
    innen = art == "innentuer"
    feucht = np.clip((1 - yy) ** 1.6 * 1.25 * (0.75 + 0.5 * n1) - 0.12, 0, 1) * min(1.0, 0.75 * st)
    xx = np.ones((Hh, 1)) * np.linspace(0, 1, W)[None, :]
    fm = np.exp(-((((xx * fugen) + 0.5) % 1.0 - 0.5) / 0.09) ** 2) if fugen else np.zeros_like(xx)       # in den Fugen hoeher hinauf
    gross = rausch((W, Hh), (5, 3)); hoch = (1 - yy) + 0.35 * fm * (0.5 + gross) + 0.25 * (gross - 0.5)
    moos = np.clip((n2 * 0.6 + gross * 0.4 - 0.45) * 3.0, 0, 1) * np.clip((1 - np.clip(1 - hoch, 0, 1)) ** 2.0 * 1.7, 0, 1) * min(1.0, 0.9 * st)
    faeule = np.clip((1 - yy) ** 8 * 2.0 * (0.6 + 0.6 * n3), 0, 1) * min(1.0, st)
    col = np.zeros((Hh, W, 3), np.float32) + (np.array([96, 92, 80]) if hell else np.array([38, 30, 22]))     # dunkles Holz: Spritzschmutz hell
    col = col * (1 - moos[..., None]) + np.array([66, 84, 34]) * (0.75 + 0.6 * n3[..., None]) * moos[..., None]
    col = col * (1 - faeule[..., None]) + np.array([24, 18, 14]) * faeule[..., None]
    if innen:                                                          # Innenraum: keine Algen, nur Schmutz/Trittspuren am Fuss
        moos = moos * 0; faeule = faeule * 0.25; col = col * 0 + np.array([64, 54, 44])
    al = np.clip(np.maximum(feucht * 0.75, np.maximum(moos * 0.95, faeule)), 0, 1) * (0.6 if innen else 1.0)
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
    c2 = np.zeros((H2, W2, 3)) + (np.array([44, 36, 30]) if innen else np.array([92, 52, 28]))   # innen: Griffschmutz statt Rost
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


_GLAS = {}


def glas_mat(zust, riss=None, web=True, ton=None, milch=False, frei=False):
    """Fensterglas als Aufleger-Textur (UV 0..1 je Scheibe): dunkel spiegelnd, gruenlicher Rand, Staub-/Regenschlieren, Schmutz in den
    Kittfalz-Ecken, Fliegendreck und ein Spinnweb in einer Ecke. Eigen (prozedural), Alpha-Blend."""
    key = (zust, riss, web, ton, milch, frei)
    if key in _GLAS: return _GLAS[key]
    from PIL import Image, ImageDraw, ImageFilter
    import io
    from glbbau import Mat
    st = {"heil": 0.0, "verwittert": 1.0, "beschaedigt": 1.1, "zerstoert": 1.3}[zust]; rng = np.random.default_rng(zlib.crc32(("glas" + zust).encode()))
    N = 1024 if ton else 512; K = N / 512; yy, xx = np.mgrid[0:N, 0:N].astype(np.float32) / N
    def rausch(cells, n=N):
        r = rng.random(cells).astype(np.float32)
        return np.asarray(Image.fromarray((r * 255).astype(np.uint8)).resize((n, n), Image.BICUBIC), np.float32) / 255
    rand = np.minimum(np.minimum(xx, 1 - xx), np.minimum(yy, 1 - yy))
    col = np.zeros((N, N, 3), np.float32) + np.array(ton[0] if ton else (12, 16, 17)); al = np.full((N, N), ton[1] if ton else 0.93, np.float32)
    if milch:                                                             # BB1 1812b Milchglas "wie lackierte Kacheln": Tiefe + Staub
        col = col * (1.0 - 0.14 * yy[..., None]) * (0.94 + 0.12 * rausch((5, 5))[..., None])        # unten dunkler, Feld leicht ungleich
        col = col + (rausch((256, 256)) - 0.5)[..., None] * 16 + (rausch((64, 64)) - 0.5)[..., None] * 10   # Struktur/Satinierung
        sohle = np.exp(-(1 - yy) / 0.11) * (0.6 + 0.3 * st) * (0.6 + 0.4 * rausch((40, 4)))           # Staubkante auf der unteren Leiste
        col = col * (1 - sohle[..., None]) + np.array([96, 88, 74]) * sohle[..., None]
    gr = np.clip(1 - rand / 0.03, 0, 1); col = col * (1 - gr[..., None]) + np.array([40, 62, 52]) * gr[..., None]; al = np.maximum(al, 0.8 * gr)
    # Staubschleier + Regenschlieren (senkrecht, von oben nach unten auslaufend)
    staub = np.clip(rausch((6, 6)) * 0.6 + rausch((24, 24)) * 0.4 - 0.35, 0, 1) * (0.24 + 0.26 * st)
    streif = np.tile(rng.random(28)[None, :], (N, 1))
    streif = np.asarray(Image.fromarray((streif * 255).astype(np.uint8)).resize((N, N), Image.BICUBIC), np.float32) / 255
    lauf = np.clip((streif - 0.7) * 3.0, 0, 1) * np.clip(yy * 1.3, 0, 1) * (0.5 + 0.5 * rausch((8, 32))) * (0.22 + 0.3 * st)
    if frei:                                                              # Pruefstelle p78: Schlieren unregelmaessig statt Spaltenraster
        lauf = np.zeros((N, N), np.float32)
        for _ in range(int(rng.integers(7, 14))):
            x0 = rng.uniform(0.03, 0.97); y0 = rng.uniform(0.0, 0.45); L = rng.uniform(0.25, 0.9); bw = rng.uniform(0.004, 0.014)
            wob = x0 + 0.012 * np.sin(yy * rng.uniform(9, 23) + rng.uniform(0, 6.3)) + rng.uniform(-0.02, 0.02) * (yy - y0)
            s = np.clip((yy - y0) / L, 0, 1) * (yy > y0); breit = bw * (1.0 - 0.6 * s)
            lauf = np.maximum(lauf, np.exp(-((xx - wob) / np.maximum(breit, 1e-3)) ** 2) * (1 - s ** 1.5) * (yy > y0) * rng.uniform(0.5, 1.0))
        lauf = lauf * (0.6 + 0.4 * rausch((8, 32))) * (0.22 + 0.3 * st)
    hell = np.clip(staub + lauf, 0, 1)
    col = col * (1 - hell[..., None]) + np.array([104, 100, 90]) * hell[..., None]; al = np.clip(al + 0.22 * hell, 0, 1)
    # Schmutz in den Ecken des Kittfalzes
    ecke = np.zeros((N, N), np.float32)
    for cx, cy in ((0, 0), (1, 0), (0, 1), (1, 1)):
        ecke = np.maximum(ecke, np.exp(-(((xx - cx) ** 2 + (yy - cy) ** 2) / (2 * 0.085 ** 2))))
    ecke = np.clip(ecke * (0.6 + 0.6 * rausch((30, 30))) - 0.15, 0, 1) * (0.7 + 0.3 * st)
    col = col * (1 - ecke[..., None]) + np.array([58, 48, 36]) * ecke[..., None]; al = np.clip(al + 0.3 * ecke, 0, 1)
    im = Image.fromarray(np.dstack([np.clip(col, 0, 255), al * 255]).astype(np.uint8), "RGBA"); d = ImageDraw.Draw(im)
    for _ in range(int((40 + 60 * st) * (0.5 if ton else 1.0))):          # Fliegendreck (grosse Scheiben: kleiner, blasser)
        x, y = rng.uniform(0.05, 0.95) * N, rng.uniform(0.05, 0.95) * N; r = rng.uniform(0.6, 1.6) * (0.5 * K if ton else 1.0)
        d.ellipse((x - r, y - r, x + r, y + r), fill=(30, 26, 20, 150 if ton else 240))
    if web:                                                               # Spinnweb in EINER oberen Ecke: duenn, grau, halb durchsichtig, ein Faden gerissen
        cx, cy = (0.0, 0.0) if rng.random() < 0.5 else (N, 0.0)
        sx = 1 if cx == 0 else -1; L = N * (rng.uniform(0.07, 0.11) if ton else rng.uniform(0.18, 0.26))
        wc = (118, 118, 114, 60, 50) if ton else (150, 150, 146, 85, 70)
        rays = [math.radians(a) for a in np.linspace(8, 82, 6)]
        ends = [(cx + sx * L * math.cos(a) * rng.uniform(0.8, 1.1), cy + L * math.sin(a) * rng.uniform(0.8, 1.1)) for a in rays]
        riss_k = int(rng.integers(1, 5))
        for j, e in enumerate(ends):
            if j == riss_k: e = (cx + (e[0] - cx) * 0.55, cy + (e[1] - cy) * 0.55 + 6)        # gerissener Faden haengt durch
            d.line((cx, cy, e[0], e[1]), fill=wc[:4], width=1)
        for k in range(1, 6):
            f = k / 6.0; pts = [(cx + (e[0] - cx) * f * rng.uniform(0.9, 1.06), cy + (e[1] - cy) * f * rng.uniform(0.9, 1.06)) for e in ends]
            for j in range(len(pts) - 1):
                if (j == riss_k or j + 1 == riss_k) and k > 2: continue
                d.line((pts[j], pts[j + 1]), fill=wc[:3] + (wc[4],), width=1)
    if riss:                                                              # Haarrisse sternfoermig vom Loch aus + 2 Bogensegmente
        rr = np.random.default_rng(zlib.crc32(repr(riss).encode())); ux, vy = riss[0] * N, riss[1] * N
        for k in range(int(rr.integers(11, 16))):
            a = rr.uniform(0, 2 * math.pi); L = N * rr.uniform(0.25, 1.0); x, y = ux + math.cos(a) * 18 * K, vy + math.sin(a) * 18 * K; pts = [(x, y)]
            for _ in range(8):
                a += rr.normal(0, 0.18); x += math.cos(a) * L / 8; y += math.sin(a) * L / 8; pts.append((x, y))
            if ton: d.line(pts, fill=(20, 24, 24, 110), width=1); d.line([(p[0] + 1, p[1] + 1) for p in pts], fill=(185, 195, 190, 150), width=1)
            else: d.line(pts, fill=(8, 10, 10, 255), width=2); d.line([(p[0] + 1, p[1] + 1) for p in pts], fill=(150, 160, 155, 170), width=1)
        for rad in (rr.uniform(40, 60) * K, rr.uniform(75, 110) * K):
            a0 = rr.uniform(0, 360); d.arc((ux - rad, vy - rad, ux + rad, vy + rad), a0, a0 + rr.uniform(70, 140), fill=(180, 190, 186, 130) if ton else (10, 12, 12, 240), width=1 if ton else 2)
    bio = io.BytesIO(); im.save(bio, "PNG")
    b0 = io.BytesIO(); Image.new("RGB", (8, 8), (128, 128, 255)).save(b0, "JPEG")
    rau = np.clip(55 + 110 * hell[::8, ::8] + 40 * st, 0, 255)                     # Schmutz/Schlieren matter als das blanke Glas
    b1 = io.BytesIO(); Image.fromarray(np.dstack([np.full_like(rau, 255), rau, np.zeros_like(rau)]).astype(np.uint8)).save(b1, "JPEG")
    g = Mat("ls_ht_glas_%s%s%s%s" % (zust, "_riss" if riss else "", "" if web else "_ow", "_t%02x%02x%02x" % tuple(ton[0]) if ton else "") + ("_sf" if frei else ""), "x", custom=(bio.getvalue(), b0.getvalue(), b1.getvalue()), metal=0.0, rough=1.0, alpha=1.0, double=True); g.noatlas = True
    g._web = web; g._ton = ton
    _GLAS[key] = g
    return g


def scheibe(B, mat, xa, xb, ya, yb, z, zust, rng, rand=None):
    """Scheibe als Flaeche (UV 0..1). beschaedigt: Loch mit radialen Rissen, spitze Scherben im Rahmen, Spruenge ueber die Restflaeche;
    zerstoert: nur Scherbenreste am Rahmen."""
    uv = lambda x, y: ((x - xa) / (xb - xa), 1 - (y - ya) / (yb - ya))
    def flaeche(pts, dz=0.0, tilt=0.0):
        c = np.mean(pts, axis=0)
        for p, q in zip(pts, pts[1:] + pts[:1]):
            P = [(c[0], c[1]), p, q]; Z = [z + dz + tilt * (pp[1] - c[1]) for pp in P]
            B.tri(mat, (P[0][0], P[0][1], Z[0]), (P[1][0], P[1][1], Z[1]), (P[2][0], P[2][1], Z[2]), hint=np.array([0, 0, 1.0]), uvs=[uv(*P[0]), uv(*p), uv(*q)])
    if zust in ("heil", "verwittert"):
        flaeche([(xa, ya), (xb, ya), (xb, yb), (xa, yb)]); return
    cx, cy = rng.uniform(xa + 0.3 * (xb - xa), xb - 0.3 * (xb - xa)), rng.uniform(ya + 0.3 * (yb - ya), yb - 0.35 * (yb - ya))
    nr = int(rng.integers(7, 10)); angs = np.sort(rng.uniform(0, 2 * math.pi, nr))
    def rand_pt(a):                                           # Strahl vom Bruchzentrum zum Scheibenrand
        dx, dy = math.cos(a), math.sin(a); ts = []
        if dx: ts += [t for t in ((xa - cx) / dx, (xb - cx) / dx) if t > 0]
        if dy: ts += [t for t in ((ya - cy) / dy, (yb - cy) / dy) if t > 0]
        t = min(ts); return (cx + dx * t, cy + dy * t)
    ecken = [(xa, ya), (xb, ya), (xb, yb), (xa, yb)]
    def ang(p): return math.atan2(p[1] - cy, p[0] - cx) % (2 * math.pi)
    lochr = rng.uniform(0.045, 0.07) if zust == "beschaedigt" else 1.0
    tn = getattr(mat, "_ton", None)
    if zust == "zerstoert" and tn: mat = glas_mat("zerstoert", riss=(0.5, 0.45), web=getattr(mat, "_web", True), ton=tn)
    if zust == "beschaedigt": mat = glas_mat("beschaedigt", riss=(round(uv(cx, cy)[0], 3), round(uv(cx, cy)[1], 3)), web=getattr(mat, "_web", True), ton=getattr(mat, "_ton", None))
    rest = -1
    for i in range(nr):
        a0, a1 = angs[i], angs[(i + 1) % nr] + (2 * math.pi if i == nr - 1 else 0)
        r0 = lochr * rng.uniform(0.7, 1.5); r1 = lochr * rng.uniform(0.7, 1.5)
        if zust == "zerstoert" or i == rest:                                # nur Reste am Rahmen (beschaedigt: eine Scherbe herausgefallen, Rest im Falz): innere Spitze weit draussen
            p0, p1 = rand_pt(a0), rand_pt(a1 % (2 * math.pi))
            fr = rand or ((0.8, 0.94) if tn else (0.55, 0.85)); f0, f1 = rng.uniform(*fr), rng.uniform(*fr)
            i0 = (cx + (p0[0] - cx) * f0, cy + (p0[1] - cy) * f0); i1 = (cx + (p1[0] - cx) * f1, cy + (p1[1] - cy) * f1)
        else:
            i0 = (cx + math.cos(a0) * r0, cy + math.sin(a0) * r0); i1 = (cx + math.cos(a1) * r1, cy + math.sin(a1) * r1)
            p0, p1 = rand_pt(a0), rand_pt(a1 % (2 * math.pi))
        if zust == "zerstoert" and tn:                                       # grosse Scheibe: Restband im Falz, Innenkante gezackt (Streifen statt Faecher)
            dz = rng.uniform(-0.0012, 0.0012); A = np.linspace(a0, a1, 10); ff = rng.uniform(*(rand or (0.8, 0.95)), 10); ff[rng.random(10) < 0.2] = rng.uniform(*((rand[0] - 0.05, rand[0]) if rand else (0.66, 0.78)))
            ff[0], ff[-1] = f0, f1
            def T(P_, Q_, R_):
                B.tri(mat, (P_[0], P_[1], z + dz), (Q_[0], Q_[1], z + dz), (R_[0], R_[1], z + dz), hint=np.array([0, 0, 1.0]), uvs=[uv(*P_), uv(*Q_), uv(*R_)])
            for k in range(9):
                q0, q1 = rand_pt(A[k] % (2 * math.pi)), rand_pt(A[k + 1] % (2 * math.pi))
                j0 = (cx + (q0[0] - cx) * ff[k], cy + (q0[1] - cy) * ff[k]); j1 = (cx + (q1[0] - cx) * ff[k + 1], cy + (q1[1] - cy) * ff[k + 1])
                T(j0, q0, q1); T(j0, q1, j1)
                for e in ecken:
                    ae = ang(e); ae = ae if ae >= A[k] % (2 * math.pi) else ae + 2 * math.pi
                    if A[k] % (2 * math.pi) < ae < A[k] % (2 * math.pi) + (A[k + 1] - A[k]): T(q0, e, q1)
            continue
        am = (a0 + a1) / 2; spitze = (cx + math.cos(am) * lochr * rng.uniform(0.3, 0.9), cy + math.sin(am) * lochr * rng.uniform(0.3, 0.9)) if (zust == "beschaedigt" and i != rest) else None
        zw = [e for e in ecken if a0 < (ang(e) if ang(e) >= a0 else ang(e) + 2 * math.pi) < a1]
        zw.sort(key=lambda e: (ang(e) if ang(e) >= a0 else ang(e) + 2 * math.pi))
        poly = [i0, p0] + zw + [p1, i1] + ([spitze] if spitze else [])
        c = np.mean(poly, axis=0); fg = (1.0 if tn else 0.997) if zust == "beschaedigt" else (0.993 if tn else 0.985); poly = [(c[0] + (p[0] - c[0]) * fg, c[1] + (p[1] - c[1]) * fg) for p in poly]        # Rissfuge
        if zust == "beschaedigt" and rng.random() < 0.5:                    # Sprung ueber die Restflaeche: Scherbe nochmals geteilt
            k = len(poly) // 2; flaeche(poly[:k + 1], dz=rng.uniform(-0.001, 0.001), tilt=rng.uniform(-0.01, 0.01)); flaeche([poly[0]] + poly[k:], dz=rng.uniform(-0.001, 0.001))
        else:
            flaeche(poly, dz=rng.uniform(-0.0012, 0.0012), tilt=rng.uniform(-0.012, 0.012))
    if zust == "beschaedigt":                                               # 2 herausgebrochene Scherben liegen unten im Kittfalz, schraeg angelehnt
        for k in range(2):
            x = rng.uniform(min(xa + 0.05, xb - 0.08), xb - 0.08); w2 = rng.uniform(0.03, 0.05); hh = rng.uniform(0.035, 0.06)
            P = [(x, ya + 0.002), (x + w2, ya + 0.002), (x + w2 * rng.uniform(0.2, 0.8), ya + hh)]
            zz = [z + 0.004, z + 0.004, z + 0.004 + rng.uniform(0.008, 0.014)]
            B.tri(mat, (P[0][0], P[0][1], zz[0]), (P[1][0], P[1][1], zz[1]), (P[2][0], P[2][1], zz[2]), hint=np.array([0, 0, 1.0]),
                  uvs=[(0.004, 0.40), (0.02, 0.45), (0.004, 0.50)])


def scherben_boden(M, mat, x0, x1, z0, z1, rng):
    """Ein paar Glasscherben flach am Boden (in der Zelle)."""
    for _ in range(int(rng.integers(8, 13))):
        x, zz = rng.uniform(x0, x1), rng.uniform(z0, z1); r = rng.uniform(0.04, 0.09); a = rng.uniform(0, 6.28); hy = [rng.uniform(0.003, 0.018) for _ in range(3)]
        pts = [(x + r * rng.uniform(0.5, 1.0) * math.cos(a + k * 2.1), zz + r * rng.uniform(0.5, 1.0) * math.sin(a + k * 2.1)) for k in range(3)]
        M.tri(mat, (pts[0][0], hy[0], pts[0][1]), (pts[1][0], hy[1], pts[1][1]), (pts[2][0], hy[2], pts[2][1]), hint=np.array([0, 1.0, 0]),
              uvs=[(0.004, 0.40), (0.02, 0.45), (0.004, 0.50)])            # gruenlicher Rand = Bruchkante sichtbar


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
        scheibe(B, glas_mat(zust, web=(i == 0)), xa + 0.012, xb - 0.012, gy0 + 0.012, gy1 - 0.012, 0.0, zust if i in kaputt else ("verwittert" if zust != "heil" else "heil"), rng)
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


def zarge_innen(M, m, b, zc):
    """Innentuer-Zarge (Futter + Bekleidung vorn und hinten, alt 2,055 hoch -> in die Zelle), Dichtung schwarz im Falz, Schrauben."""
    ZB, ZT = b["ZB"], b["ZT"]; z0, z1 = zc - ZT / 2, zc + ZT / 2; BK = 0.014
    for x0 in (-0.5 + 0.012, 0.5 - ZB):
        M.box(m["zarge"], x0, x0 + ZB - 0.012, 0.0, H - ZB, z0 + BK, z1 - BK, ch=0.003)
    quer(M, m["zarge"], -0.5 + 0.012, 0.5 - 0.012, H - ZB, H - 0.012, z0 + BK, z1 - BK, ch=0.003)
    for zz0, zz1 in ((z1 - BK, z1), (z0, z0 + BK)):                    # Bekleidung (Zierleiste) beidseitig, Gehrung oben
        for x0, x1 in ((-0.5, -0.5 + ZB), (0.5 - ZB, 0.5)):
            M.box(m["zarge"], x0, x1, 0.0, H - ZB, zz0, zz1, ch=0.004, col=False)
        quer(M, m["zarge"], -0.5, 0.5, H - ZB, H, zz0, zz1, ch=0.004)
    za0, za1 = zc - b["FT"] / 2 - 0.022, zc - b["FT"] / 2 - 0.004
    for x0, x1 in ((-0.5 + ZB, -0.5 + ZB + 0.018), (0.5 - ZB - 0.018, 0.5 - ZB)):
        M.box(m["zarge"], x0, x1, 0.0, H - ZB, za0, za1, ch=0.002, col=False)
        M.box(m["schwelle"], x0 - 0.004 if x0 < 0 else x0, x1 if x0 < 0 else x1 + 0.004, 0.0, H - ZB, za1, za1 + 0.006, ch=0.0, col=False)
    M.box(m["zarge"], -0.5 + ZB, 0.5 - ZB, H - ZB - 0.018, H - ZB, za0, za1, ch=0.002, col=False)
    M.box(m["schwelle"], -0.5 + ZB, 0.5 - ZB, H - ZB - 0.022, H - ZB - 0.018, za1, za1 + 0.006, ch=0.0, col=False)
    for x in (-0.5 + ZB / 2, 0.5 - ZB / 2):
        for y in (0.3, 1.0, 1.75):
            M.tube(m["eisen"], (x, y, z1), (x, y, z1 + 0.002), 0.0055, segs=7, col=False)


def kern_mat():
    """Spanplatten-Kern der Innentuer (sichtbar an Bruchkanten): grobes helles Spankorn, unregelmaessig, eigen (prozedural)."""
    if "kern" in _GLAS: return _GLAS["kern"]
    from PIL import Image, ImageDraw, ImageFilter
    import io
    from glbbau import Mat
    rng = np.random.default_rng(7); N = 256
    im = Image.new("RGB", (N, N), (120, 98, 66)); d = ImageDraw.Draw(im)
    for _ in range(2600):                                                   # Spaene: kleine gedrehte Plaettchen in Beigetoenen
        x, y = rng.uniform(0, N), rng.uniform(0, N); l, w = rng.uniform(2, 9), rng.uniform(1, 3.5); a = rng.uniform(0, math.pi)
        c = rng.uniform(150, 222); col = (int(c), int(c * 0.86), int(c * 0.62))
        pts = [(x + math.cos(a) * l - math.sin(a) * w, y + math.sin(a) * l + math.cos(a) * w), (x - math.cos(a) * l - math.sin(a) * w, y - math.sin(a) * l + math.cos(a) * w),
               (x - math.cos(a) * l + math.sin(a) * w, y - math.sin(a) * l - math.cos(a) * w), (x + math.cos(a) * l + math.sin(a) * w, y + math.sin(a) * l - math.cos(a) * w)]
        d.polygon(pts, fill=col)
    for _ in range(40):                                                     # dunkle Poren/Luecken
        x, y = rng.uniform(0, N), rng.uniform(0, N); r = rng.uniform(1, 2.5); d.ellipse((x - r, y - r, x + r, y + r), fill=(70, 55, 38))
    bio = io.BytesIO(); im.save(bio, "JPEG")
    g_ = np.asarray(im.convert("L"), np.float32); gx = np.roll(g_, -1, 1) - g_; gy = np.roll(g_, -1, 0) - g_
    nrm = np.dstack([128 - gx * 1.2, 128 + gy * 1.2, np.full_like(g_, 235)]); b0 = io.BytesIO(); Image.fromarray(np.clip(nrm, 0, 255).astype(np.uint8)).save(b0, "JPEG")
    b1 = io.BytesIO(); Image.new("RGB", (8, 8), (255, 240, 0)).save(b1, "JPEG")
    g = Mat("ls_it_kern", "x", custom=(bio.getvalue(), b0.getvalue(), b1.getvalue()), metal=0.0, rough=1.0); g.noatlas = True
    _GLAS["kern"] = g
    return g


def spuren_mat(zust, bw, y0, y1, xd):
    """Gebrauchsspuren der Innentuer als Alpha-Bild ueber das ganze Blatt (u = x/bw, v = 0 oben): speckiger Griffschmutz um Druecker und
    Schlosskante (glaenzender: eigene Rauheit), weiche Schuhabrieb-Spuren unten, Staub auf Friesoberkanten, Kratzer; verwittert Vergilbung
    + weicher Wasserrand; ab beschaedigt Druckstellen mit gequetschten Fasern (Normalmap)."""
    key = ("spur", zust)
    if key in _GLAS: return _GLAS[key]
    from PIL import Image, ImageDraw, ImageFilter
    import io
    from glbbau import Mat
    st = {"heil": 0.6, "verwittert": 1.0, "beschaedigt": 1.15, "zerstoert": 1.4}[zust]; rng = np.random.default_rng(zlib.crc32(("spur" + zust).encode()))
    W, Hh = 512, 1024; sx = W / bw; sy = Hh / (y1 - y0); P = lambda x, y: (x * sx, (y1 - y) * sy)
    col = np.zeros((Hh, W, 3), np.float32); al = np.zeros((Hh, W), np.float32); rau = np.full((Hh, W), 0.9, np.float32)
    hoehe = np.zeros((Hh, W), np.float32)
    yy, xx = np.mgrid[0:Hh, 0:W].astype(np.float32); X = xx / sx; Y = y1 - yy / sy
    def rausch(cells):
        r = rng.random(cells).astype(np.float32)
        return np.asarray(Image.fromarray((r * 255).astype(np.uint8)).resize((W, Hh), Image.BICUBIC), np.float32) / 255
    def leg(a, c, r=None):
        nonlocal col, al, rau
        a = np.clip(a, 0, 1); na = al + a * (1 - al); col = (col * al[..., None] * (1 - a[..., None]) + np.array(c, np.float32) * a[..., None]) / np.maximum(na[..., None], 1e-4)
        if r is not None: rau = rau * (1 - a) + r * a
        al = na
    n1, n2, n3 = rausch((8, 16)), rausch((40, 80)), rausch((90, 180))
    if zust != "heil":                                                                                                                 # Vergilbung/Staub, matt
        leg((0.10 + 0.08 * st) * (0.6 + 0.5 * n1), (168, 128, 52), 0.95)
    speck = np.exp(-(((X - xd) / 0.09) ** 2 + ((Y - 1.04) / 0.15) ** 2)) * (0.72 + 0.15 * st) * (0.6 + 0.6 * n3)                      # Griffzone
    kante = np.clip(1 - (bw - X) / 0.05, 0, 1) ** 0.7 * np.exp(-((Y - 1.05) / 0.32) ** 2) * (0.5 + 0.2 * st) * (0.45 + 0.7 * n3)
    leg(speck, (38, 28, 18), 0.38); leg(kante, (40, 30, 20), 0.42)
    leg(np.clip(1 - (Y - y0) / 0.22, 0, 1) ** 1.5 * (0.14 + 0.15 * st) * (0.4 + 0.9 * n1), (70, 60, 48), 0.95)                       # Fussschmutz
    for ry in (y0 + 0.2, 0.98, 1.22, y1 - 0.12):                                                                                       # Staub auf Friesoberkanten
        leg(np.clip(1 - np.abs(Y - ry + 0.007) / 0.008, 0, 1) * ((X > 0.12) & (X < bw - 0.12)) * (0.16 + 0.16 * st) * (0.5 + 0.7 * n2), (176, 168, 150), 1.0)
    if zust != "heil":                                                                                                                 # weicher Wasserrand unten
        rand = y0 + 0.1 + 0.035 * (n1 - 0.5)
        leg(np.clip((rand - Y) / 0.06, 0, 1) * 0.22 * st * (0.7 + 0.4 * n2), (120, 92, 56), 0.95)
        leg(np.exp(-((Y - rand) / 0.012) ** 2) * 0.18 * st, (92, 68, 40), 0.95)
    schuh = Image.new("L", (W, Hh), 0); ds = ImageDraw.Draw(schuh)                                                                  # Schuhabrieb, weich
    for _ in range(int(10 + 14 * st)):
        x, y = rng.uniform(0.05, bw - 0.05), rng.uniform(y0 + 0.02, y0 + 0.24); L_ = rng.uniform(0.02, 0.07)
        ds.line((P(x, y), P(x + L_, y + rng.uniform(-0.008, 0.008))), fill=int(rng.uniform(60, 130)), width=int(rng.integers(3, 7)))
    sch = np.asarray(schuh.filter(ImageFilter.GaussianBlur(2.2)), np.float32) / 255 * (0.6 + 0.6 * n3)
    leg(sch, (36, 32, 30), 0.8)
    im = Image.fromarray(np.dstack([np.clip(col, 0, 255), al * 255]).astype(np.uint8), "RGBA"); d = ImageDraw.Draw(im)
    for _ in range(int(30 + 70 * st)):                                                                                                 # Kratzer hell, fein
        x, y = rng.uniform(0.02, bw - 0.02), rng.uniform(y0 + 0.05, y1 - 0.05); a = rng.uniform(0, math.pi); L_ = rng.uniform(0.015, 0.1)
        d.line((P(x, y), P(x + math.cos(a) * L_, y + math.sin(a) * L_)), fill=(200, 176, 138, int(rng.uniform(50, 120))), width=1)
    if st >= 1.1:                                                                                                                      # Druckstellen: Mulde in der Hoehenkarte + gequetschte Fasern
        for _ in range(int(7 + 6 * st)):
            x, y = rng.uniform(0.06, bw - 0.06), rng.uniform(y0 + 0.1, y1 - 0.2); rx_, ry_ = rng.uniform(0.008, 0.02), rng.uniform(0.012, 0.035)
            hoehe -= np.exp(-(((X - x) / rx_) ** 2 + ((Y - y) / ry_) ** 2)) * 1.0
            for k in range(int(rng.integers(3, 7))):                                                                                    # Fasern laengs (y) im Druck
                fx = x + rng.uniform(-rx_, rx_) * 0.7; d.line((P(fx, y - ry_ * 0.8), P(fx + rng.uniform(-0.002, 0.002), y + ry_ * 0.8)), fill=(96, 70, 44, int(rng.uniform(40, 80))), width=1)
    # Alpha an Druckstellen leicht anheben, damit die Normalmap wirkt (Farbe = Holzton dunkel, kaum sichtbar)
    dm = np.clip(-hoehe, 0, 1); arr = np.asarray(im, np.float32).copy()
    arr[..., :3] = arr[..., :3] * (1 - dm[..., None] * (arr[..., 3:] < 40)) + np.array([110, 80, 50]) * dm[..., None] * (arr[..., 3:] < 40)
    arr[..., 3] = np.maximum(arr[..., 3], dm * 150); im = Image.fromarray(np.clip(arr, 0, 255).astype(np.uint8), "RGBA")
    bio = io.BytesIO(); im.save(bio, "PNG")
    gx = np.roll(hoehe, -1, 1) - np.roll(hoehe, 1, 1); gy = np.roll(hoehe, -1, 0) - np.roll(hoehe, 1, 0)
    nrm = np.dstack([128 - gx * 90, 128 + gy * 90, np.full_like(hoehe, 230)]); b0 = io.BytesIO(); Image.fromarray(np.clip(nrm, 0, 255).astype(np.uint8)).save(b0, "JPEG")
    orm = np.dstack([np.full_like(rau, 255), rau * 255, np.zeros_like(rau)]); b1 = io.BytesIO(); Image.fromarray(orm[::2, ::2].astype(np.uint8)).save(b1, "JPEG")
    g = Mat("ls_it_spuren_%s" % zust, "x", custom=(bio.getvalue(), b0.getvalue(), b1.getvalue()), metal=0.0, rough=1.0, alpha=1.0); g.noatlas = True
    _GLAS[key] = g
    return g


def spur_flaeche(B, mat, bw, y0, y1, xa, xb, ya, yb, z, vorn=True):
    """Ausschnitt des Spurenbilds auf eine Teilflaeche (UV aus Blattkoordinaten), vorn (+z) oder hinten (-z, gespiegelt)."""
    uv = lambda x, y: ((x / bw) if vorn else (1 - x / bw), (y1 - y) / (y1 - y0))
    h = np.array([0, 0, 1.0 if vorn else -1.0])
    B.tri(mat, (xa, ya, z), (xb, ya, z), (xb, yb, z), hint=h, uvs=[uv(xa, ya), uv(xb, ya), uv(xb, yb)])
    B.tri(mat, (xa, ya, z), (xb, yb, z), (xa, yb, z), hint=h, uvs=[uv(xa, ya), uv(xb, yb), uv(xa, yb)])


def loch_umriss(cx, cy, rx, ry, rng, n=26, zacken=4, faser=False):
    """Gezackter Lochumriss (geschlossen, Winkel sortiert): Ellipse * geglaettetes Rauschen + 3-5 lange Zacken entlang der Faser (y)."""
    a = np.linspace(0, 2 * math.pi, n, endpoint=False) + rng.uniform(0, 0.2)
    w = np.convolve(np.r_[rng.normal(0, 1, n), rng.normal(0, 1, 4)], np.ones(3) / 3, "same")[:n]
    r = 1 + 0.16 * w
    if faser:                                                              # eckig + faserig: jede 2. Stuetzstelle springt, Spitzen laengs der Faser
        r = r + np.where(np.arange(n) % 2 == 0, rng.uniform(0.0, 0.12, n), -rng.uniform(0.0, 0.1, n))
        r = r + np.abs(np.sin(a)) ** 3 * rng.uniform(0.0, 0.45, n) * (rng.random(n) < 0.35)
    for k in rng.choice(n, zacken, replace=False):
        r[k] += rng.uniform(0.35, 0.8) * (1.6 if abs(math.sin(a[k])) > 0.7 else 1.0)          # Zacken laenger laengs der Faser
    return [(cx + math.cos(t) * rx * q, cy + math.sin(t) * ry * q) for t, q in zip(a, r)]


def fuellung_loch(B, h, kern, fx0, fx1, fy0, fy1, zf0, zf1, umr, rng, zurueck=None):
    """Fuellung mit gezacktem Loch: Deckfurnier vorn und hinten als Flaechen um den Umriss, Roehrenspankern als Lochwand, Furnierlappen
    an der Bruchkante nach aussen (in Schlagrichtung -z) gebogen. zurueck = zweiter (kleinerer) Umriss fuer das hintere Furnier."""
    def ring_flaeche(pts, z, sg):
        c = np.mean(pts, axis=0)
        def rp(p):
            dx, dy = p[0] - c[0], p[1] - c[1]; ts = []
            if abs(dx) > 1e-9: ts += [t for t in ((fx0 - c[0]) / dx, (fx1 - c[0]) / dx) if t > 0]
            if abs(dy) > 1e-9: ts += [t for t in ((fy0 - c[1]) / dy, (fy1 - c[1]) / dy) if t > 0]
            t = min(ts); return (c[0] + dx * t, c[1] + dy * t)
        ecken = [(fx0, fy0), (fx1, fy0), (fx1, fy1), (fx0, fy1)]
        ang = lambda p: math.atan2(p[1] - c[1], p[0] - c[0]) % (2 * math.pi)
        hint = np.array([0, 0, float(sg)])
        for i in range(len(pts)):
            p0, p1 = pts[i], pts[(i + 1) % len(pts)]; a0 = ang(p0); da = (ang(p1) - a0) % (2 * math.pi)
            a1 = a0 + (da if da < math.pi else 0.0)                     # Ruecklaeufer (Zacke/Klemmung) ohne Ecken, sonst deckt der Faecher alles zu
            zw = sorted([e for e in ecken if a0 < (ang(e) if ang(e) >= a0 else ang(e) + 2 * math.pi) < a1], key=lambda e: (ang(e) if ang(e) >= a0 else ang(e) + 2 * math.pi))
            ring = [rp(p0)] + zw + [rp(p1)]
            for q0, q1 in zip(ring, ring[1:]):
                B.tri(h, (p0[0], p0[1], z), (q0[0], q0[1], z), (q1[0], q1[1], z), hint=hint)
            B.tri(h, (p0[0], p0[1], z), (rp(p1)[0], rp(p1)[1], z), (p1[0], p1[1], z), hint=hint)
    hinten = zurueck or umr
    ring_flaeche(umr, zf1, 1); ring_flaeche(hinten, zf0, -1)
    zm = (zf0 + zf1) / 2; s = 0.0
    for pts, za, zb in ((umr, zm, zf1), (hinten, zf0, zm)):                    # Kern als Lochwand (nach innen gerichtet)
        c = np.mean(pts, axis=0)
        for i in range(len(pts)):
            p0, p1 = pts[i], pts[(i + 1) % len(pts)]; L = math.hypot(p1[0] - p0[0], p1[1] - p0[1])
            u0, u1 = s / 0.08, (s + L) / 0.08; s += L
            hn = np.array([c[0] - (p0[0] + p1[0]) / 2, c[1] - (p0[1] + p1[1]) / 2, 0.0])
            B.tri(kern, (p0[0], p0[1], za), (p1[0], p1[1], za), (p1[0], p1[1], zb), hint=hn, uvs=[(u0, 0.25), (u1, 0.25), (u1, 0.75)])
            B.tri(kern, (p0[0], p0[1], za), (p1[0], p1[1], zb), (p0[0], p0[1], zb), hint=hn, uvs=[(u0, 0.25), (u1, 0.75), (u0, 0.75)])
    for pts, z, wink in ((umr, zf1, (0.5, 1.2)), (hinten, zf0, (0.9, 1.5))):     # Furnierlappen, nach -z gebogen (vorn hinein, hinten heraus)
        c = np.mean(pts, axis=0)
        for i in range(len(pts)):
            if rng.random() > 0.45: continue
            p0, p1 = np.array(pts[i]), np.array(pts[(i + 1) % len(pts)]); m_ = (p0 + p1) / 2; inn = (c - m_) / max(np.linalg.norm(c - m_), 1e-6)
            L = rng.uniform(0.012, 0.035); a = rng.uniform(*wink)
            tip = (m_[0] + inn[0] * L * math.cos(a) + rng.uniform(-0.006, 0.006), m_[1] + inn[1] * L * math.cos(a), z - L * math.sin(a))
            for sg in (1, -1):
                B.tri(h, (p0[0], p0[1], z), (p1[0], p1[1], z), tip, hint=np.array([0, 0, float(sg)]))


def blatt_innen(m, b, zust, rng):
    """Innentuer-Blatt (alt welle_5): zwei Fuellungen mit Profilrahmen, Friese mit richtiger Faserrichtung und je Teil versetzter Maserung,
    Aufsatzbaender schwarz, Rosettendruecker + Schluesselrosette schwarz, Gebrauchsspuren als Bild auf allen Sichtflaechen.
    beschaedigt: Faustloch mit gezackter Furnierkante, Roehrenspankern, Lappen nach aussen; zerstoert: untere Fuellung herausgetreten."""
    FT = b["FT"]; bw = 1.0 - 2 * b["ZB"] - 0.006; y0, y1 = 0.008, H - b["ZB"] - 0.004
    B = Mesh(); h = m["holz"]; F = 0.12; z0, z1 = -FT / 2, FT / 2
    off = lambda: float(rng.uniform(0.2, 1.6))
    for (xa, xb) in ((0.0, F), (bw - F, bw)):                                   # Hoehenfriese, Maserung je Teil versetzt
        o = off(); mk = B.mark(); B.box(h, xa + o, xb + o, y0 + o, y1 + o, z0, z1, ch=0.003, col=False); B.xform(mk, None, (-o, -o, 0.0))
    riegel = [(y1 - F, y1), (y0, y0 + 0.2), (0.98, 1.22)]
    for (ya, yb) in riegel: quer(B, h, F, bw - F, ya, yb, z0, z1, off=off())
    felder = [(y0 + 0.2, 0.98), (1.22, y1 - F)]
    xd = bw - 0.06; sp = spuren_mat(zust, bw, y0, y1, xd); zf0, zf1 = -0.008, 0.008; L = 0.016
    for i, (fy0, fy1) in enumerate(felder):
        fx0, fx1 = F, bw - F
        o = off(); mk = B.mark()
        if i == 0 and zust == "beschaedigt":
            cx = fx0 + (fx1 - fx0) * rng.uniform(0.4, 0.6); cy = fy0 + rng.uniform(0.32, 0.5)
            umr = loch_umriss(cx + o, cy + o, rng.uniform(0.07, 0.09), rng.uniform(0.08, 0.1), rng, zacken=int(rng.integers(3, 6)))
            hin = loch_umriss(cx + o, cy + o, 0.10, 0.12, rng, zacken=4)
            fuellung_loch(B, h, m["kern"], fx0 + o + L / 2, fx1 + o - L / 2, fy0 + o + L / 2, fy1 + o - L / 2, zf0, zf1, umr, rng, zurueck=hin)
        elif i == 0 and zust == "zerstoert":
            cx, cy = (fx0 + fx1) / 2 + rng.uniform(-0.03, 0.03), (fy0 + fy1) / 2 - 0.03
            umr = loch_umriss(cx + o, cy + o, (fx1 - fx0) * 0.5, (fy1 - fy0) * 0.47, rng, n=56, zacken=8, faser=True)
            zf0, zf1 = z0 + 0.002, z1 - 0.002                              # herausgetreten: Bruchkante zeigt die volle Blattdicke mit Kern
            umr = [(min(max(x, fx0 + o + 0.012), fx1 + o - 0.012), min(max(y, fy0 + o + 0.012), fy1 + o - 0.012)) for (x, y) in umr]
            fuellung_loch(B, h, m["kern"], fx0 + o + L / 2, fx1 + o - L / 2, fy0 + o + L / 2, fy1 + o - L / 2, zf0, zf1, umr, rng)
        else:
            B.box(h, fx0 + o, fx1 + o, fy0 + o, fy1 + o, zf0, zf1, ch=0.002, col=False)
        B.xform(mk, None, (-o, -o, 0.0))
        for sg in (1, -1):                                              # Profilleiste (Kehlstoss) um die Fuellung, beidseitig
            zz = (zf1, z1 - 0.004) if sg > 0 else (z0 + 0.004, zf0)
            B.box(h, fx0, fx1, fy0, fy0 + L, *zz, ch=0.004, col=False); B.box(h, fx0, fx1, fy1 - L, fy1, *zz, ch=0.004, col=False)
            B.box(h, fx0, fx0 + L, fy0, fy1, *zz, ch=0.004, col=False); B.box(h, fx1 - L, fx1, fy0, fy1, *zz, ch=0.004, col=False)
        if not (i == 0 and zust in ("beschaedigt", "zerstoert")):       # Spuren auf der Fuellung (nicht ueber ein Loch legen)
            spur_flaeche(B, sp, bw, y0, y1, fx0 + L, fx1 - L, fy0 + L, fy1 - L, zf1 + 0.0012); spur_flaeche(B, sp, bw, y0, y1, fx0 + L, fx1 - L, fy0 + L, fy1 - L, zf0 - 0.0012, vorn=False)
    for zz, vorn in ((z1 + 0.0012, True), (z0 - 0.0012, False)):         # Spuren auf Friesen
        for (xa, xb) in ((0.0, F), (bw - F, bw)): spur_flaeche(B, sp, bw, y0, y1, xa, xb, y0, y1, zz, vorn)
        for (ya, yb) in riegel: spur_flaeche(B, sp, bw, y0, y1, F, bw - F, ya, yb, zz, vorn)
    # Aufsatzbaender (Bandseite links, auf der Aussenseite sichtbar wie alt)
    for yb_ in (1.62, 0.32):
        B.box(m["eisen"], 0.012, 0.052, yb_ - 0.04, yb_ + 0.04, z1, z1 + 0.004, ch=0.002, col=False)
        B.tube(m["eisen"], (0.004, yb_ - 0.045, z1 + 0.006), (0.004, yb_ + 0.045, z1 + 0.006), 0.009, segs=10, col=False)
        for (dx, dy) in ((0.022, -0.022), (0.042, -0.022), (0.022, 0.022), (0.042, 0.022)):
            B.tube(m["eisen"], (dx, yb_ + dy, z1 + 0.004), (dx, yb_ + dy, z1 + 0.006), 0.004, segs=6, col=False)
    # Rosettendruecker + Schluesselrosette (aussen + innen)
    xd = bw - 0.06
    for sg in (1, -1):
        zz = z1 if sg > 0 else z0
        B.tube(m["eisen"], (xd, 1.06, zz), (xd, 1.06, zz + sg * 0.01), 0.026, segs=14, col=False)
        B.tube(m["eisen"], (xd, 1.06, zz + sg * 0.01), (xd, 1.06, zz + sg * 0.055), 0.009, segs=10, col=False)
        B.tube(m["eisen"], (xd, 1.06, zz + sg * 0.055), (xd - 0.13, 1.06, zz + sg * 0.06), 0.0095, segs=10, col=False)
        B.tube(m["eisen"], (xd, 0.95, zz), (xd, 0.95, zz + sg * 0.008), 0.02, segs=14, col=False)
        B.box(m["schwelle"], xd - 0.003, xd + 0.003, 0.94, 0.958, zz + sg * 0.008 if sg > 0 else zz - 0.0085, zz + 0.0085 if sg > 0 else zz + sg * 0.008, ch=0.0, col=False)
    B.cols.append(("box", (0.0, bw, y0, y1, z0, z1)))
    return B, bw


def truemmer_boden(M, m, x0, x1, z0, z1, rng):
    """Herausgetretene Fuellungsstuecke am Boden (in der Zelle): gezackte Platten (Furnier oben/unten, Spankern als Rand), verschieden
    gross, dazu lange duenne Furnierspaene."""
    h, k = m["holz"], m["kern"]
    for _ in range(int(rng.integers(4, 7))):
        rx, rz = rng.uniform(0.04, 0.12), rng.uniform(0.05, 0.15)
        ws = np.sort(rng.uniform(0, 2 * math.pi, int(rng.integers(5, 8))))          # Brocken: wenige gerade Bruchkanten
        umr = [(math.cos(t) * rx * rng.uniform(0.75, 1.1), math.sin(t) * rz * rng.uniform(0.75, 1.1)) for t in ws]
        o = float(rng.uniform(0.2, 1.5)); mk = M.mark(); T = rng.uniform(0.028, 0.036); s_ = 0.0
        for (yv, sg, mt) in ((T, 1.0, h), (0.0, -1.0, k)):                   # oben Furnier, unten Spanplatte
            for i in range(len(umr)):
                p0, p1 = umr[i], umr[(i + 1) % len(umr)]
                if mt is h: M.tri(mt, (o, yv + o, o), (p0[0] + o, yv + o, p0[1] + o), (p1[0] + o, yv + o, p1[1] + o), hint=np.array([0, sg, 0]))
                else: M.tri(mt, (o, yv + o, o), (p0[0] + o, yv + o, p0[1] + o), (p1[0] + o, yv + o, p1[1] + o), hint=np.array([0, sg, 0]),
                            uvs=[(0.5, 0.5), (0.5 + p0[0] / 0.1, 0.5 + p0[1] / 0.1), (0.5 + p1[0] / 0.1, 0.5 + p1[1] / 0.1)])
        for i in range(len(umr)):
            p0, p1 = umr[i], umr[(i + 1) % len(umr)]; L_ = math.hypot(p1[0] - p0[0], p1[1] - p0[1]); u0, u1 = s_ / 0.08, (s_ + L_) / 0.08; s_ += L_
            hn = np.array([(p0[0] + p1[0]) / 2, 0.0, (p0[1] + p1[1]) / 2])
            M.tri(k, (p0[0] + o, o, p0[1] + o), (p1[0] + o, o, p1[1] + o), (p1[0] + o, T + o, p1[1] + o), hint=hn, uvs=[(u0, 0.2), (u1, 0.2), (u1, 0.8)])
            M.tri(k, (p0[0] + o, o, p0[1] + o), (p1[0] + o, T + o, p1[1] + o), (p0[0] + o, T + o, p0[1] + o), hint=hn, uvs=[(u0, 0.2), (u1, 0.8), (u0, 0.8)])
        M.xform(mk, None, (-o, -o, -o))
        a = rng.uniform(0, math.pi); t = rng.uniform(-0.08, 0.08); x, z = rng.uniform(x0 + 0.12, x1 - 0.12), rng.uniform(z0 + 0.05, z1 - 0.05)
        R = np.array([[math.cos(a), 0, math.sin(a)], [0, 1, 0], [-math.sin(a), 0, math.cos(a)]]); Rx = np.array([[1, 0, 0], [0, math.cos(t), -math.sin(t)], [0, math.sin(t), math.cos(t)]])
        M.xform(mk, R @ Rx, (x, 0.004 + abs(t) * 0.06, z))
    for _ in range(int(rng.integers(3, 6))):                                    # Furnierspaene
        L_, w = rng.uniform(0.07, 0.2), rng.uniform(0.006, 0.014); a = rng.uniform(0, math.pi); x, z = rng.uniform(x0 + 0.1, x1 - 0.1), rng.uniform(z0 + 0.03, z1 - 0.03)
        ca, sa = math.cos(a), math.sin(a); yb = rng.uniform(0.003, 0.03)
        A = (x - ca * L_ / 2, 0.003, z - sa * L_ / 2); Bp = (x + ca * L_ / 2 - sa * w, yb, z + sa * L_ / 2 + ca * w); C = (x + ca * L_ / 2 + sa * w, yb, z + sa * L_ / 2 - ca * w)
        for sg in (1.0, -1.0): M.tri(h, A, Bp, C, hint=np.array([0, sg, 0]))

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
    elif art == "innentuer": zarge_innen(M, m, b, zc); B, bw = blatt_innen(m, b, zust, rng)
    else: zarge(M, m, b, zc, rng); B, bw = blatt(m, b, zust, rng)
    if art == "innentuer" and zust == "zerstoert":
        d_ = 1.0 if zc < -0.01 else -1.0
        truemmer_boden(M, m, -0.4, 0.4, *sorted((zc + d_ * 0.06, zc + d_ * 0.42)), rng)
    if art == "haustuer" and zust == "zerstoert":
        d_ = 1.0 if zc < -0.01 else -1.0
        scherben_boden(M, glas_mat(zust), -0.35, 0.35, *sorted((zc + d_ * 0.05, zc + d_ * 0.3)), rng)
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
        yaw = -d * math.radians(rng.uniform(9, 13) if art == "innentuer" else rng.uniform(20, 26)); Ry = np.array([[math.cos(yaw), 0, math.sin(yaw)], [0, 1, 0], [-math.sin(yaw), 0, math.cos(yaw)]])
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
