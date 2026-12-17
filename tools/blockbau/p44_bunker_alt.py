"""P44 Bunkertueren/-tore im ALTEN Look, aufgewertet (Lord 16.12. 17:36: "die waren sehr geil … so behalten, nur in AAA auf 10";
17:27 "Es ging mir mehr um die neue Version der Bunkertueren"). Vorlage: alte Bloecke (Vergleichstafel BB1 8a0901b8):
schwere dunkle Zarge, oliv/khaki lackierte Fluegel mit Nietreihen, Treibstangen mit Fuehrungen, Mittelleiste, schwere Langbaender,
Handrad (8 Speichen) + Hebelriegel, Querriegel ueber dem Stoss, beim Tor gelb/schwarze Warnstreifen und Diagonalsteifen;
Sicherheitstuer grau mit senkrechten Sicken, Handrad, Typenschild. Gleiche IDs wie alt (ohne Fab: Poly-Haven-CC0-Scans), dazu alle
Lagen und Zustaende (Lord 07:04, 14:07). Bauweise/Animation aus p43 (Haken NAME_FN, FLUEGEL, ZARGE_EXTRA).
IDs: ls_block_sicherheitstuer_bunker_1x2, ls_block_bunkertuer_doppel_2x2, ls_block_bunkertor_doppel_3x2, ls_block_bunkertor_doppel_3x3
     je _<mitte|vorn|hinten>[_zustand] und die alte Grund-ID (= mitte, heil)."""
import os, sys, math, json
import numpy as np
import p43_bunkertor as P
P.TEXTUR_QUELLE = "fab-angeglichen:blue_metal_plate (MILITAER_OLIV) + metal_plate_02 (Original ls_r3_*/mat_rahmen_* nur lokal, Lizenz offen; Ton am alten Spielbild), Rost cc0:rusty_metal_02"
import phmat as PH

OUT = sys.argv[1] if len(sys.argv) > 1 else "/tmp/p44"
def _arg(i, alle): return sys.argv[i].split(",") if len(sys.argv) > i and sys.argv[i] else alle

ALT = {"tuer_1x2": ("ls_block_sicherheitstuer_bunker_1x2", "stahlgrau"), "tuer_2x2": ("ls_block_bunkertuer_doppel_2x2", "oliv"),
       "tor_3x2": ("ls_block_bunkertor_doppel_3x2", "oliv"), "tor_3x3": ("ls_block_bunkertor_doppel_3x3", "oliv")}
P.VARIANTEN.update({"oliv": (70, 74, 52), "stahlgrau": (70, 78, 82)})
P.VORREIBER = False
P.ZW = 0.12
P.ZT = 0.40                                   # alte Zarge war 0,47-0,54 tief: wuchtig
P.LAGEN.update({"vorn": 0.25, "hinten": -0.25})     # Baender bleiben in der Zelle
GRUND = {}
SITB_TON = (66, 71, 70)
DT_TON = (93, 94, 77)                         # Doppeltuer 2x2: Blatt am alten Spielbild gemessen (60/63/60 in Sonne), leicht oliv
DT_ZARGE = (40, 45, 53)
BT33_TON = (70, 68, 57)                       # Bunkertor 3x3: alt 48/49/46 Schatten, 64/60/52 Licht (olivgrau, leicht warm)                       # Doppeltuer 2x2: Zarge/Beschlaege anthrazit-blau (gemessen 32/37/43)                       # Sicherheitstuer: am alten Spielbild gemessen (Lord-Regel 19:44: Farbe je Block aus eigenem Bild)


def name_fn(bauart, v, lage, zust):
    base = ALT[bauart][0]; CUR["zust"] = zust; CUR["bauart"] = bauart
    if GRUND.get("an"): return base
    return "%s_%s%s" % (base, lage, "" if zust == "heil" else "_" + zust)


_mats0 = P.mats
def mats(v, zust):
    m = _mats0(v, zust); verw = zust != "heil"
    m["dunkel"] = PH.mat("metal_plate_02", 2.0, name="ls_bunker_zarge_dunkel%s" % ("_alt" if verw else ""), n=512, grau=0.7, dunkel=0.42,
                         rost_von="rusty_metal_02" if verw else None, rost=0.35, rost_fein=3, rost_ton=0.6)
    m["stahl"] = m["dunkel"]
    # Lack aus dem Scan green_metal_rust (Poly Haven CC0, echter Militaerlack mit Rostlaeufern/Abplatzern): oliv = Scan leicht entsaettigt,
    # stahlgrau = Scan grau; heil ruhiger, verwittert/zerstoert mit vollem Scan + zusaetzlichem Rost
    r = {"heil": 0.35, "verwittert": 0.5, "beschaedigt": 0.55, "zerstoert": 0.7}[zust]          # auch heil benutzt (Lord 18:35: Charakter, kein Neuzustand)
    m["lack"] = PH.mat("green_metal_rust", 2.0, name="ls_bunker_altlack_%s%s" % (v, "_" + zust if verw else ""), n=1024, metal=0.0, rough_add=0.3,
                       tint=PH.MILITAER_OLIV if v == "oliv" else None, grau=0.0 if v == "oliv" else 0.92, dunkel=0.7 if v == "oliv" else 0.8, ruhig=0.0,
                       rost_von="rusty_metal_02", rost=r, rost_fein=3, rost_ton=0.6)
    m["niet"] = PH.mat("metal_plate_02", 2.0, name="ls_bunker_niet", n=128, grau=0.8, dunkel=0.55, metal=0.6, rough=0.6)
    m["gelb"] = PH.mat("blue_metal_plate", 2.5, name="ls_bunker_warn_gelb_%s" % zust, tint=(184, 140, 34), dunkel=0.85, ruhig=0.0, n=512, metal=0.0, flach=0.1,
                       rost_von="rusty_metal_02", rost=r, rost_fein=3, rost_ton=0.6)          # auch heil verschmutzt wie alt
    if v == "stahlgrau":        # Sicherheitstuer: Zarge/Baender grau-gruen wie das Blatt (Original 66,71,70 am Spielbild), Rostlaeufer oben
        m["dunkel"] = PH.mat("metal_plate_02", 1.0, name="ls_sitb_zarge_%s" % zust, n=1024, metal=0.0, rough_add=0.15, tint=SITB_TON, ausschnitt=(0.2, 0.2, 0.8, 0.8),
                             ruhig=0.3, dunkel=1.05, rost_von="rusty_metal_02", rost=r * 0.7, rost_flecken=0.08 + 0.14 * verw, saat=11, rost_farbe=(0.72, 0.5, 0.4), rost_fein=3, rost_ton=0.55)
        m["lack"] = PH.mat("metal_plate_02", 1.0, name="ls_sitb_kante_%s" % zust, n=512, metal=0.0, rough_add=0.15, tint=SITB_TON, ausschnitt=(0.2, 0.2, 0.8, 0.8),
                           ruhig=0.4, dunkel=0.95, rost_von="rusty_metal_02", rost=r * 0.5, rost_fein=3, rost_ton=0.55)
        m["stahl"] = m["dunkel"]
        m["niet"] = PH.mat("metal_plate_02", 1.0, name="ls_sitb_niet", n=128, grau=1.0, dunkel=1.3, metal=0.8, flach=0.4)
        m["blank"] = (PH.mat("metal_plate_02", 1.0, name="ls_sitb_alu", n=512, grau=1.0, dunkel=1.8, metal=1.0, rough_add=-0.3, flach=0.6) if not verw else
                      PH.mat("metal_plate_02", 1.0, name="ls_sitb_alu_%s" % zust, n=512, grau=1.0, dunkel=1.5, metal=0.75, rough_add=-0.1, flach=0.6,
                             rost_von="rusty_metal_02", rost=0.3 + 0.1 * (zust == "zerstoert"), rost_flecken=0.38, saat=7, rost_farbe=(0.6, 0.44, 0.36)))   # fleckig braun, Griffstellen blank
        m["band"] = PH.mat("metal_plate_02", 1.0, name="ls_sitb_band_%s" % zust, n=512, grau=1.0, dunkel=1.7 if not verw else 1.4, metal=0.85, rough_add=-0.1, flach=0.5,
                           rost_von="rusty_metal_02", rost=0.2 + 0.2 * verw, rost_flecken=0.06 + 0.12 * verw, saat=13, rost_farbe=(0.85, 0.6, 0.45))
        m["rosette"] = PH.mat("metal_plate_02", 1.0, name="ls_sitb_rosette_%s" % zust, n=256, metal=0.0, tint=SITB_TON, ruhig=0.5, dunkel=0.62,
                              rost_von="rusty_metal_02", rost=r * 0.6, rost_fein=3, rost_ton=0.5)
        m["kante"] = PH.mat("metal_plate_02", 1.0, name="ls_sitb_kante_hell", n=256, grau=1.0, dunkel=1.35, metal=0.7, flach=0.5)
        m["nut"] = PH.farbe("ls_sitb_nut", (26, 28, 28), rough=0.8)
        m["etikett"] = PH.farbe("ls_sitb_etikett%s" % ("_alt" if verw else ""), (182, 180, 170) if not verw else (150, 144, 124), rough=0.7)
        m["griff"] = PH.farbe("ls_sitb_hebel", (30, 30, 28), rough=0.55)
    if CUR.get("bauart") == "tor_3x3":    # Bunkertor 3x3: Lack panzer_oliv (Fab-abgeleitet) -> nur Messwert: olivgrau warm, Schmutzwolken; Zarge anthrazit
        rr = {"heil": 0.3, "verwittert": 0.45, "beschaedigt": 0.5, "zerstoert": 0.65}[zust]
        m["lack"] = dt_lack(zust, wolke_st=0.45, ton=BT33_TON, gross=True)
        m["dunkel"] = PH.mat("metal_plate_02", 1.0, name="ls_bt33_zarge_%s" % zust, n=1024, metal=0.35, rough_add=0.1, tint=(38, 42, 52), ausschnitt=(0.2, 0.2, 0.8, 0.8),
                             ruhig=0.3, dunkel=1.0, rost_von="rusty_metal_02", rost=0.04 + rr * 0.4, rost_flecken=0.12 * verw, saat=31, rost_farbe=(0.7, 0.5, 0.4), rost_fein=3, rost_ton=0.5)
        m["stahl"] = m["dunkel"]
        m["niet"] = PH.mat("metal_plate_02", 1.0, name="ls_bt33_niet", n=128, tint=(52, 55, 58), dunkel=1.0, metal=0.6, flach=0.3, rough=0.55)   # alt: dunkle Koepfe; im Spiellicht sonst schwarze Loecher (BB1 17.12.)
        m["rad"] = PH.mat("metal_plate_02", 1.0, name="ls_bt33_rad_%s" % zust, n=256, tint=(54, 56, 52), dunkel=1.0, metal=0.3, flach=0.4, rough_add=0.15,
                          rost_von="rusty_metal_02" if verw else None, rost=0.1 + 0.1 * (zust == "zerstoert"), rost_flecken=0.2 + 0.1 * (zust == "zerstoert"),
                          saat=33, rost_farbe=(0.3, 0.22, 0.18))   # Handrad dunkel graugruen Stahlguss wie alt; verwittert fleckig braun, kein Orange
        m["speiche"] = PH.mat("metal_plate_02", 1.0, name="ls_bt33_speiche_%s" % ("alt" if verw else "neu"), n=128, tint=(52, 54, 50), dunkel=1.0, metal=0.3, flach=0.4, rough_add=0.15,
                              rost_von="rusty_metal_02" if verw else None, rost=0.08, rost_flecken=0.12, saat=35, rost_farbe=(0.3, 0.22, 0.18))   # Speichen: nur vereinzelt braun
        m["nabe"] = PH.mat("metal_plate_02", 1.0, name="ls_bt33_nabe", n=128, tint=(30, 33, 36), dunkel=1.0, metal=0.4, flach=0.3)
    if CUR.get("bauart") == "tor_3x2":    # Bunkertor 3x2: Original-Lack lack_gruen (CC0 green_metal_rust, aus altem GLB) unveraendert
        rr = {"heil": 0.0, "verwittert": 0.3, "beschaedigt": 0.38, "zerstoert": 0.55}[zust]
        m["lack"] = dt_lack(zust, basis="lack_gruen", wolke_st=0.42)          # BB1 17.12. "sehr dunkel": Wolken schwaecher. Originalset + kraeftige dunkle Schmutzwolken, Rost braun an Punkten/Laeufern
        m["platte"] = m["lack"]
        m["kante"] = PH.mat("lack_gruen", 1.01, name="ls_bt32_kante", n=512, metal=0.0, dunkel=1.45, rough_add=-0.05)   # helle Lichtkante der Stege
        m["dunkel"] = PH.mat("metal_plate_02", 1.0, name="ls_bt32_zarge_%s" % zust, n=1024, metal=0.35, rough_add=0.1, tint=(38, 43, 52), ausschnitt=(0.2, 0.2, 0.8, 0.8),
                             ruhig=0.3, dunkel=1.0, rost_von="rusty_metal_02", rost=0.04 + rr * 0.5, rost_flecken=0.12 * verw, saat=23, rost_farbe=(0.7, 0.5, 0.4), rost_fein=3, rost_ton=0.5)
        m["stahl"] = m["dunkel"]
        m["niet"] = PH.mat("metal_plate_02", 1.0, name="ls_bdt_niet", n=128, tint=(56, 60, 66), dunkel=1.0, metal=0.6, flach=0.3, rough=0.55)
    if CUR.get("bauart") == "tuer_2x2":   # Doppeltuer nach altem Spielbild: grau-oliver Lack mit feinen Rostpunkten + dunklen Wolken, Zarge anthrazit-blau
        rr = {"heil": 0.2, "verwittert": 0.4, "beschaedigt": 0.45, "zerstoert": 0.6}[zust]
        m["lack"] = dt_lack(zust)
        m["dunkel"] = PH.mat("metal_plate_02", 1.0, name="ls_bdt_zarge_%s" % zust, n=1024, metal=0.35, rough_add=0.1, tint=DT_ZARGE, ausschnitt=(0.2, 0.2, 0.8, 0.8),
                             ruhig=0.3, dunkel=1.0, rost_von="rusty_metal_02", rost=rr * 0.5, rost_flecken=0.05 + 0.12 * verw, saat=17, rost_farbe=(0.7, 0.5, 0.4), rost_fein=3, rost_ton=0.5)
        m["stahl"] = m["dunkel"]
        m["niet"] = PH.mat("metal_plate_02", 1.0, name="ls_bdt_niet", n=128, tint=(56, 60, 66), dunkel=1.0, metal=0.6, flach=0.3, rough=0.55)
        m["rad"] = m["niet"]                                   # Handrad dunkler Stahl wie alt (nicht rostig-orange)
    m["schild"] = PH.farbe("ls_bunker_typenschild_rand", (118, 116, 108), rough=0.55, metal=0.6)
    m["schild_tex"] = typenschild()
    return m


_SCHILD = {}
def typenschild():
    """Typenschild 2:1 mit eingeschlagener Schrift, Schmutz in den Kanten (eigene Textur, keine Fremdquelle)."""
    if "m" in _SCHILD: return _SCHILD["m"]
    import io
    from PIL import Image, ImageDraw, ImageFont, ImageFilter
    W, H = 512, 256; rng = np.random.default_rng(417)
    base = np.full((H, W, 3), (118, 116, 106), np.float32)
    base += rng.normal(0, 6, (H, W, 1))                                             # gebuersteter Grund
    base += np.repeat(rng.normal(0, 4, (1, W, 1)), H, axis=0)
    yy, xx = np.mgrid[0:H, 0:W]; rand = np.minimum.reduce([xx, W - 1 - xx, yy, H - 1 - yy]).astype(np.float32)
    dreck = np.clip(1 - rand / 40.0, 0, 1) ** 1.5 * 0.55                           # Schmutz zum Rand
    fleck = np.asarray(Image.fromarray((rng.random((16, 32)) * 255).astype(np.uint8)).resize((W, H), Image.BICUBIC), np.float32) / 255
    dreck = np.clip(dreck + (fleck - 0.6) * 0.5, 0, 0.75)
    base = base * (1 - dreck[..., None]) + np.array((52, 46, 36), np.float32) * dreck[..., None]
    im = Image.fromarray(np.clip(base, 0, 255).astype(np.uint8)); d = ImageDraw.Draw(im)
    fb = ImageFont.truetype("/usr/share/fonts/truetype/dejavu/DejaVuSansMono-Bold.ttf", 34)
    fn = ImageFont.truetype("/usr/share/fonts/truetype/dejavu/DejaVuSansMono.ttf", 22)
    d.rectangle((10, 10, W - 11, H - 11), outline=(60, 58, 52), width=3)
    d.text((W // 2, 46), "SCHUTZRAUMTUER", font=fb, fill=(38, 36, 32), anchor="mm")
    for i, t in enumerate(("TYP SR-12  DRUCKSTUFE 3 bar", "Nr. 0417 / 1972", "NUR VON INNEN VERRIEGELN")):
        d.text((W // 2, 104 + i * 40), t, font=fn, fill=(44, 42, 36), anchor="mm")
    for x, y in ((24, 24), (W - 24, 24), (24, H - 24), (W - 24, H - 24)):
        d.ellipse((x - 9, y - 9, x + 9, y + 9), fill=(88, 84, 76), outline=(40, 38, 34))
    a = np.asarray(im, np.float32)
    kratz = np.zeros((H, W), np.float32)
    for _ in range(40):
        x0, y0 = rng.integers(0, W), rng.integers(0, H); L = rng.integers(10, 60); ang = rng.uniform(0, np.pi)
        for t in np.linspace(0, 1, L):
            xi, yi = int(x0 + np.cos(ang) * L * t), int(y0 + np.sin(ang) * L * t)
            if 0 <= xi < W and 0 <= yi < H: kratz[yi, xi] = 1
    a = a * (1 - 0.25 * kratz[..., None]) + 200 * 0.25 * kratz[..., None]
    alb = Image.fromarray(np.clip(a, 0, 255).astype(np.uint8))
    hgt = np.asarray(alb.convert("L").filter(ImageFilter.GaussianBlur(1.2)), np.float32) / 255
    gx = np.gradient(hgt, axis=1) * 3; gy = np.gradient(hgt, axis=0) * 3
    nz = 1 / np.sqrt(1 + gx * gx + gy * gy)
    nm = np.stack([(-gx * nz * 0.5 + 0.5) * 255, (gy * nz * 0.5 + 0.5) * 255, nz * 255], 2).astype(np.uint8)
    o = np.stack([np.full((H, W), 255.0), 120 + 110 * dreck, 170 * (1 - dreck)], 2).astype(np.uint8)
    def jp(x):
        b = io.BytesIO(); Image.fromarray(x) if not isinstance(x, Image.Image) else x
        (x if isinstance(x, Image.Image) else Image.fromarray(x)).convert("RGB").save(b, "JPEG", quality=90); return b.getvalue()
    from glbbau import Mat
    m = Mat("ls_bunker_typenschild", "ls_bunker_typenschild", custom=(jp(alb), jp(nm), jp(o)), metal=1.0, rough=1.0, uv=1.0)
    m.noatlas = True; _SCHILD["m"] = m; return m


def schild(B, m, x0, x1, y0, y1, z):
    """Schildkoerper + Vorderseite mit voller Textur (UV 0..1)."""
    B.box(m["schild"], x0, x1, y0, y1, z, z + 0.004, ch=0.001, col=False)
    zf = z + 0.0041; a, b, c, d = (x0, y0, zf), (x1, y0, zf), (x1, y1, zf), (x0, y1, zf)
    B.tri(m["schild_tex"], a, b, c, hint=np.array((0, 0, 1.0)), uvs=[(0, 1), (1, 1), (1, 0)])
    B.tri(m["schild_tex"], a, c, d, hint=np.array((0, 0, 1.0)), uvs=[(0, 1), (1, 0), (0, 0)])


def kalotte(B, mat, x, y, z0, r, s=1, h=None, nu=None):
    """Nietkopf als flache Kuppel, 8 Seiten, 2 Ringe + Spitze (BB1 17.12.: LOD0 sparen; Rand 2 mm versenkt, kein Schaft)."""
    h = r * 0.6 if h is None else h; P = []; UV = []
    nu = nu or (6 if r < 0.018 else 8)                  # kleine Niete 6 Seiten
    for j, t in enumerate((0.0, 0.55, 1.0)):
        ph = t * math.pi / 2; rr = r * math.cos(ph) + 1e-5; zz = z0 - s * 0.002 + s * (h + 0.002) * math.sin(ph)
        ang = [2 * math.pi * i / nu * s for i in range(nu + 1)]
        P.append([(x + rr * math.cos(a), y + rr * math.sin(a), zz) for a in ang]); UV.append([(i / nu, t) for i in range(nu + 1)])
    B.gitter(mat, P, UV, hint=None)


def niet(B, m, x, y, z, s, r=0.011):
    kalotte(B, m["niet"], x, y, z, r, s, h=r * 0.65)


def nietreihe(B, m, a, b, z, s, abst=0.14):
    a, b = np.asarray(a, float), np.asarray(b, float); n = max(1, int(np.linalg.norm(b - a) / abst))
    for k in range(n + 1):
        p = a + (b - a) * k / n; niet(B, m, p[0], p[1], z, s)


def handrad(B, m, cx, cy, z, s, R=0.17, speichen=8, platte=True):
    if platte: B.box(m["dunkel"], cx - 0.2, cx + 0.2, cy - 0.2, cy + 0.2, min(z, z + s * 0.025), max(z, z + s * 0.025), ch=0.006, col=False)     # Grundplatte
    mr = m.get("rad", m["dunkel"]); zr = z + s * 0.1; n = 24
    if "rad" in m:                                       # glatter Torus-Kranz statt Rohrstuecke (kein "Reifen")
        rad_torus(B, mr, (cx, cy, zr), R, 0.013); n = 0
    for k in range(n):
        a0, a1 = 2 * math.pi * k / n, 2 * math.pi * (k + 1) / n
        B.tube(mr, (cx + R * math.cos(a0), cy + R * math.sin(a0), zr), (cx + R * math.cos(a1), cy + R * math.sin(a1), zr), 0.017, segs=8, col=False)
    for k in range(speichen):
        a = 2 * math.pi * k / speichen + 0.2
        B.tube(mr, (cx, cy, zr), (cx + R * math.cos(a), cy + R * math.sin(a), zr), 0.011, segs=6, col=False)
    B.tube(mr, (cx, cy, z + s * 0.025), (cx, cy, zr + s * 0.02), 0.04, segs=14, col=False)
    for k in range(4):              # Riegelstangen vom Handrad nach oben/unten/seitlich (Zentralverschluss)
        pass


def treibstange(B, m, x, y0, y1, z, s):
    B.tube(m["dunkel"], (x, y0, z + s * 0.03), (x, y1, z + s * 0.03), 0.017, segs=10, col=False)
    for y in np.arange(y0 + 0.25, y1 - 0.1, 0.45):        # Fuehrungen
        B.box(m["dunkel"], x - 0.035, x + 0.035, y - 0.03, y + 0.03, min(z, z + s * 0.055), max(z, z + s * 0.055), ch=0.004, col=False)


_DTL = {}
def _kachelrauschen(rng, n, zellen):
    """Nahtlos kachelndes Rauschen n x n aus einem periodischen Grobraster (bikubisch, Rand umlaufend)."""
    from PIL import Image
    g = rng.random((zellen, zellen)).astype(np.float32)
    gp = np.pad(g, 2, mode="wrap")
    big = np.asarray(Image.fromarray((gp * 255).astype(np.uint8)).resize(((zellen + 4) * n // zellen, (zellen + 4) * n // zellen), Image.BICUBIC), np.float32) / 255
    o = 2 * n // zellen
    return big[o:o + n, o:o + n]


def dt_lack(zust, basis=None, wolke_st=0.42, ton=None, gross=False):
    """Doppeltuer-Lack nach altem Spielbild (Pruefstelle 21:18): kuehles dunkles Graugruen mit dunklen Schmutzwolken; Grundstruktur
    aus CC0 green_metal_rust (Leuchtdichte, Lackspuren), Kachel 1 m nahtlos. Rost je Zustand braun/dunkelorange als Punkte + Laeufer
    (kein gelbes Gesprenkel)."""
    if (zust, basis, ton) in _DTL: return _DTL[(zust, basis, ton)]
    import zlib
    from PIL import Image, ImageFilter
    from glbbau import Mat
    rng = np.random.default_rng(zlib.crc32(("dtl" + zust).encode()))
    N = 2048 if (basis or gross) else 1024
    al, nm, arm = PH.lade(basis or "green_metal_rust")
    if basis or gross:                                                                # Originalset 2x2 gekachelt: Schmutzwolken ueber 2 m, keine 1-m-Wiederholung
        def k2(im):
            im = im.resize((1024, 1024), Image.LANCZOS); t = Image.new("RGB", (2048, 2048))
            for i in range(2):
                for j in range(2): t.paste(im, (i * 1024, j * 1024))
            return t
        al, nm, arm = k2(al), k2(nm), k2(arm)
    else:
        al = al.resize((N, N), Image.LANCZOS); nm = nm.resize((N, N), Image.LANCZOS); arm = arm.resize((N, N), Image.LANCZOS)
    L = np.asarray(al.convert("L"), np.float32); L = L / max(L.mean(), 1)
    L = 1 + (L - 1) * 0.55                                                      # Scanstruktur gedaempft
    tn = ton; ton = np.array(ton or DT_TON, np.float32)
    if gross and not basis:                                                     # 3x3 (Pruefstelle 23:00): weiche grosse Schmutzschleier, kein Tarnmuster
        wolke = _kachelrauschen(rng, N, 3) * 0.55 + _kachelrauschen(rng, N, 7) * 0.3 + _kachelrauschen(rng, N, 23) * 0.15
        dunkel = np.clip((wolke - 0.3) / 0.45, 0, 1) ** 1.5
    else:
        wolke = _kachelrauschen(rng, N, 5) * 0.6 + _kachelrauschen(rng, N, 11) * 0.4
        sw = 0.38 if (basis or gross) else 0.45
        dunkel = np.clip((wolke - sw) / 0.3, 0, 1) ** 1.2                             # dunkle Schmutzwolken (alt: grosse weiche Flecken)
    if basis:                                                                   # Originalfarbe des Sets behalten (CC0-Original, Lord 20:04)
        a = np.asarray(al, np.float32) * (1 - wolke_st * dunkel[..., None])
    else:
        a = ton[None, None] * L[..., None] * (1 - wolke_st * dunkel[..., None])
    st = {"heil": 0.4, "verwittert": 1.0, "beschaedigt": 1.2, "zerstoert": 1.8}[zust]
    # Rostpunkte (fein, braun) - wenige, je Zustand mehr; Laeufer ab verwittert
    pk = _kachelrauschen(rng, N, 90 * N // 1024)
    punkte = np.clip((pk - (0.955 - 0.04 * st)) / 0.03, 0, 1)
    ys = np.arange(N, dtype=np.float32)[:, None]; xs = np.arange(N, dtype=np.float32)[None, :]
    lauf = np.zeros((N, N), np.float32)
    for _ in range(int(4 * st) if zust != "heil" else 1):
        x0, y0 = rng.uniform(0, N), rng.uniform(0, N); Ll = rng.uniform(0.1, 0.4) * 1024; bw_ = rng.uniform(4, 10)
        for xo in (-N, 0, N):
            for yo in (-N, 0):
                dy = ys - (y0 + yo); taper = np.clip(1 - dy / Ll, 0, 1) ** 0.7 * (dy > 0)
                lauf += np.exp(-((xs - (x0 + xo) - 3 * np.sin(ys / 40 + x0)) ** 2) / (2 * bw_ ** 2)) * taper
    rost = np.clip(punkte + 0.8 * lauf, 0, 1)
    rbild = np.asarray(Image.open(os.path.join(PH.ROOT, "rusty_metal_02_diff_2k.jpg")).convert("RGB").resize((N, N)), np.float32)
    rl = rbild.mean(2, keepdims=True) / max(float(rbild.mean()), 1)
    rf = np.array((80, 42, 24), np.float32) * rl                                  # braun bis dunkelorange
    a = a * (1 - 0.85 * rost[..., None]) + rf * 0.85 * rost[..., None]
    if zust != "heil" and not (gross and not basis):
        a = a * (1 - 0.06 * st) + np.array((96, 100, 94), np.float32) * 0.06 * st   # leicht ausgeblichen
    o = np.asarray(arm, np.float32).copy(); o[..., 1] = np.clip(o[..., 1] * 0.8 + 70 + 60 * rost + 25 * dunkel, 0, 255); o[..., 2] = 0
    jp = lambda x, q=88: PH._jpg(Image.fromarray(np.clip(x, 0, 255).astype(np.uint8)), N, q)
    mt = Mat("ls_bdt_lack_%s%s%s%s" % ("g" if gross else "", zust, "_" + basis if basis else "", "_%d_%d_%d" % tuple(tn) if tn else ""), "x", custom=(jp(a), PH._jpg(nm, N, 88), jp(o)), metal=1.0, rough=1.0, uv=1.0 / (2.02 if basis else (2.0 if gross else 1.0)))
    mt.noatlas = True; _DTL[(zust, basis, tn)] = mt
    return mt


_FT = {}
def front_textur(zust, fw, fh, saat, quellen):
    """Eigene Vorderseiten-Textur der Sicherheitstuer (UV 0..1 ueber das Feld), nachgebaut nach dem alten Spielbild (Original
    ls_r3_stahlplatte = Fab, nur lokal -> Lord-Regel 20:04: naechster CC0-Scan metal_plate_02 auf den gemessenen Ton angeglichen):
    Blechfelder ~0,2 x 0,27 m mit doppelter Quernaht und Laengsfuge, kleine Niete an den Feldecken, lange braune Rostlaeufer
    (unter Schild, Handrad, Nieten, Oberkante) - schon heil wie das Original, je Zustand mehr; verwittert ausgeblichen + Schmutzsaum.
    quellen = [(fx, fy)] in Feld-Metern (Schild/Handrad/Baender), dort starten zusaetzliche Laeufer."""
    key = (zust, round(fw, 3), round(fh, 3), saat)
    if key in _FT: return _FT[key]
    import zlib
    from PIL import Image, ImageFilter
    from glbbau import Mat
    rng = np.random.default_rng(zlib.crc32(repr(key).encode()))
    W, H = 1024, 2048; sx, sy = W / fw, H / fh
    fein = Image.open(os.path.join(PH.ROOT, "metal_plate_02_diff_2k.jpg")).convert("L")
    fz = np.asarray(fein.crop((300, 300, 300 + 820, 300 + 1640)).resize((W, H), Image.LANCZOS), np.float32)
    lf = np.asarray(Image.fromarray(fz.astype(np.uint8)).filter(ImageFilter.GaussianBlur(90)), np.float32)
    fz = fz / np.maximum(lf, 1)                                                     # Grundkorn ohne grosse Helligkeitsfelder
    fz = (fz - fz.mean()) / max(fz.std(), 1e-3)
    wolke = np.asarray(Image.fromarray((rng.random((H // 64, W // 64)) * 255).astype(np.uint8)).resize((W, H), Image.BICUBIC), np.float32) / 255 - 0.5
    ton = np.array(SITB_TON, np.float32)
    a = ton[None, None, :] * (1 + 0.06 * fz[..., None] + 0.12 * wolke[..., None])
    hgt = np.zeros((H, W), np.float32)
    ys = np.arange(H, dtype=np.float32)[:, None]; xs = np.arange(W, dtype=np.float32)[None, :]
    # Fugenraster: Laengsfugen je Spalte, Quernaehte doppelt
    nsp = 4; spx = [W * k / nsp for k in range(1, nsp)]
    zh = 0.27; qy = [fh - (k * zh) for k in range(1, int(fh / zh) + 1) if fh - k * zh > 0.05]
    for x in spx:
        hgt -= np.exp(-((xs - x) / 3.0) ** 2) * np.ones_like(ys)
    for yq in qy:
        for d in (-0.012, 0.012):
            yp = (fh - (yq + d)) * sy
            hgt -= 0.8 * np.exp(-((ys - yp) / 2.0) ** 2) * np.ones_like(xs)
    oben = 0.32                                                                     # oberes Feld: schmale senkrechte Lamellen wie alt
    for k in range(1, 9):
        x = W * k / 9
        hgt -= 0.6 * np.exp(-((xs - x) / 1.6) ** 2) * (ys < oben * sy)
    # Niete an den Feldecken + in Feldmitte der Quernaehte
    niete = []
    for yq in qy:
        yp = (fh - yq) * sy
        for x in [W * (k + 0.5) / nsp for k in range(nsp)] + [W * 0.03, W * 0.97]:
            niete.append((x, yp))
    for (x, y) in niete:
        r2 = ((xs - x) ** 2 + (ys - y) ** 2) / (6.0 ** 2)
        hgt += 1.6 * np.exp(-r2) * (r2 < 4)
    nietm = np.zeros((H, W), np.float32)
    for (x, y) in niete: nietm += np.exp(-((xs - x) ** 2 + (ys - y) ** 2) / (5.0 ** 2))
    fuge = np.clip(-hgt, 0, 1)
    a = a * (1 - 0.42 * fuge[..., None])
    a = a * (1 + 0.25 * np.clip(nietm, 0, 1)[..., None])
    # Kantenabrieb: helle Kratzer entlang der Quernaehte (abgegriffener Lack)
    st = {"heil": 1.0, "verwittert": 1.6, "beschaedigt": 1.9, "zerstoert": 2.4}[zust]; verw = zust != "heil"
    ab = np.zeros((H, W), np.float32)
    for _ in range(int(40 * st)):
        x0, y0 = rng.uniform(0, W), rng.uniform(0, H); L = rng.uniform(8, 50); ang = rng.normal(0, 0.25)
        n = int(L)
        xi = np.clip((x0 + np.cos(ang) * np.arange(n)).astype(int), 0, W - 1); yi = np.clip((y0 + np.sin(ang) * np.arange(n)).astype(int), 0, H - 1)
        ab[yi, xi] = 1
    ab = np.asarray(Image.fromarray((ab * 255).astype(np.uint8)).filter(ImageFilter.GaussianBlur(0.8)), np.float32) / 255
    a = a * (1 - 0.5 * ab[..., None]) + np.array((132, 136, 134), np.float32) * 0.5 * ab[..., None]
    # Rostlaeufer: lang, schmal, braun mit dunklerem Kern, Start an Nieten/Quellen/Oberkante
    lauf = np.zeros((H, W), np.float32)
    starts = [(x, y) for (x, y) in niete if rng.random() < 0.08 * st]
    starts += [(fx * sx + rng.uniform(-30, 30), (fh - fy) * sy) for (fx, fy) in quellen for _ in range(int(1 + 1.5 * st))]
    starts += [(rng.uniform(0.05, 0.95) * W, rng.uniform(0, 12)) for _ in range(int(3 * st))]
    for (x, y) in starts:
        L = rng.uniform(0.15, 0.7) * sy * (0.7 + 0.3 * st); bwp = rng.uniform(7, 18)
        dy = ys - y; wob = 3.5 * np.sin(ys / rng.uniform(25, 60) + x)
        taper = np.clip(1 - dy / L, 0, 1) ** 0.7 * (dy > 0)
        lauf += np.exp(-((xs - x - wob) ** 2) / (2 * (bwp * (0.5 + 0.5 * taper)) ** 2)) * taper
    lauf = np.clip(lauf * 1.2, 0, 1)
    rost = np.asarray(Image.open(os.path.join(PH.ROOT, "rusty_metal_02_diff_2k.jpg")).convert("RGB").crop((0, 0, 1024, 1024)).resize((W, W)), np.float32)
    rost = np.concatenate([rost, rost[::-1]], 0)[:H]
    rl = rost.mean(2, keepdims=True); rl = rl / max(float(rl.mean()), 1)
    rfarbe = np.array((84, 40, 24), np.float32) * rl
    kern = np.clip(lauf - 0.55, 0, 1)[..., None] * 1.6
    a = a * (1 - 0.85 * lauf[..., None]) + rfarbe * 0.85 * lauf[..., None]
    a = a * (1 - 0.35 * kern)
    # Rostflecken an Nieten (kleine Hoefe)
    a = a * (1 - 0.35 * np.clip(nietm * (0.4 + 0.3 * st) * (wolke[..., ] + 0.6), 0, 1)[..., None]) + np.array((92, 52, 30), np.float32) * 0.35 * np.clip(nietm * (0.4 + 0.3 * st) * (wolke + 0.6), 0, 1)[..., None]
    if verw:
        yy = ys / H
        a = a * (1 - 0.12 * st) + np.array((112, 114, 110), np.float32) * 0.12 * st              # ausgeblichen
        dreck = np.clip((yy - 0.86) / 0.14, 0, 1) ** 1.3 * (0.6 + 0.4 * np.sin(xs / 37 + 2) ** 2)
        a = a * (1 - 0.55 * dreck[..., None]) + np.array((50, 44, 34), np.float32) * 0.55 * dreck[..., None]
    # Normal aus Hoehe (Fugen/Niete) + Feinkorn + erhabene Rostlaeufer
    h2 = hgt * 4.0 + 0.15 * fz + 0.6 * lauf
    gx = np.gradient(h2, axis=1); gy = np.gradient(h2, axis=0)
    nz = 1 / np.sqrt(1 + gx * gx + gy * gy)
    nm = np.stack([(-gx * nz * 0.5 + 0.5) * 255, (gy * nz * 0.5 + 0.5) * 255, nz * 255], 2)
    ao = np.clip(255 - 90 * fuge, 0, 255)
    rgh = np.clip(150 + 60 * lauf + 30 * ab - 20 * nietm + 10 * fz, 0, 255) + (25 if verw else 0)
    met = np.clip(10 + 120 * ab, 0, 255)
    orm = np.stack([ao, np.clip(rgh, 0, 255), met], 2)
    jp = lambda x, q=88: PH._jpg(Image.fromarray(np.clip(x, 0, 255).astype(np.uint8)), W, q)
    mt = Mat("ls_sitb_front_%s_%d" % (zust, saat), "x", custom=(jp(a), jp(nm), jp(orm)), metal=1.0, rough=1.0, uv=1.0)
    mt.noatlas = True; _FT[key] = mt
    return mt


def rad_torus(B, mat, c, R, r, n=48, m=12):
    """Handradkranz in der Blattebene (Normale z) als Torus mit glatten Normalen (wie Luke p47, Achsen getauscht)."""
    P = [[(c[0] + (R + r * math.cos(v)) * math.cos(u), c[1] + (R + r * math.cos(v)) * math.sin(u), c[2] + r * math.sin(v))
          for u in np.linspace(0, 2 * math.pi, n + 1)] for v in np.linspace(0, 2 * math.pi, m + 1)]
    UV = [[(u * R, v * r) for u in np.linspace(0, 2 * math.pi, n + 1)] for v in np.linspace(0, 2 * math.pi, m + 1)]
    B.gitter(mat, P, UV)


def alu_handrad(B, m, cx, cy, z, R=0.15, knick=0.0, speiche_weg=False, zpt=None):
    """Alu-Handrad wie alt: dunkle Rosette dahinter (stellt das Rad frei), blanker Kranz, 4 Speichen im X, Nabe; kleiner dunkler
    Hebel rechts. knick = Verbiegung in Grad (beschaedigt/zerstoert: Kranz schief, eine Speiche eingeknickt)."""
    rr = R * 0.85; nr, na = 6, 40                                                                  # Rosette: flacher dunkler Ring, folgt dem Blatt
    Pp = [[(cx + rr * i / nr * math.cos(t), cy + rr * i / nr * math.sin(t), (zpt(cx + rr * i / nr * math.cos(t), cy + rr * i / nr * math.sin(t)) if zpt else z) + 0.0016)
           for t in np.linspace(0, 2 * math.pi, na + 1)] for i in range(nr + 1)]
    UVr = [[(0.5 + 0.5 * i / nr * math.cos(t), 0.5 + 0.5 * i / nr * math.sin(t)) for t in np.linspace(0, 2 * math.pi, na + 1)] for i in range(nr + 1)]
    B.gitter(m["rosette"], Pp, UVr, hint=np.array([0, 0, 1.0]))
    B.tube(m["dunkel"], (cx, cy, z + 0.012), (cx, cy, z + 0.04), 0.06, segs=20, col=False)       # Lagerbuchse
    zr = 0.075
    mk = B.mark()
    B.tube(m["blank"], (0, 0, 0.03), (0, 0, zr + 0.02), 0.032, segs=18, col=False)                # Nabe
    rad_torus(B, m["blank"], (0, 0, zr), R, 0.016)
    for k in range(4):
        if speiche_weg and k == 2: continue
        a = math.pi / 4 + k * math.pi / 2; e = (R - 0.01)
        if knick and k == 0:                                                                       # eingeknickte Speiche
            mid = (0.55 * e * math.cos(a), 0.55 * e * math.sin(a), zr + 0.03)
            B.tube(m["blank"], (0.03 * math.cos(a), 0.03 * math.sin(a), zr + 0.008), mid, 0.011, segs=10, col=False)
            B.tube(m["blank"], mid, (e * math.cos(a), e * math.sin(a), zr), 0.011, segs=10, col=False)
        else:
            B.tube(m["blank"], (0.03 * math.cos(a), 0.03 * math.sin(a), zr + 0.008), (e * math.cos(a), e * math.sin(a), zr), 0.011, segs=10, col=False)
    k_ = math.radians(knick); Rk = np.array([[1, 0, 0], [0, math.cos(k_), -math.sin(k_)], [0, math.sin(k_), math.cos(k_)]])
    B.xform(mk, Rk, (cx, cy, z))
    hx = cx + R + 0.07                                                                              # Verriegelungshebel
    B.box(m["dunkel"], hx - 0.03, hx + 0.03, cy - 0.04, cy + 0.04, z, z + 0.03, ch=0.004, col=False)
    B.box(m["griff"], hx - 0.012, hx + 0.012, cy - 0.12, cy + 0.0, z + 0.03, z + 0.055, ch=0.004, col=False)


def bolzen(B, mat, x, y, z, r=0.022):
    """Bolzenkopf: niedriger Schaft (6 Seiten) + Kuppel 8 Seiten (BB1 17.12.: LOD0 sparen, vorher 2 Zylinder je 14 Seiten)."""
    kalotte(B, mat, x, y, z + 0.002, r, 1, h=r * 0.55, nu=8)       # ohne Schaft: Rand 2 mm versenkt


_fl0 = P.fluegel
DELLEN = {}
CUR = {}
def sitb_dellen(zust, rng, xa_, xb_, H):
    """Sicherheitstuer: beschaedigt eine deutliche Beule + kleine, zerstoert Blatt grossflaechig eingedrueckt (bis 7 cm)."""
    if zust == "beschaedigt":
        d = [(xa_ + (xb_ - xa_) * 0.35, H * 0.38, 0.22, 0.045)] + [(rng.uniform(xa_ + 0.15, xb_ - 0.15), rng.uniform(0.3, H - 0.3), rng.uniform(0.08, 0.14), rng.uniform(0.012, 0.025)) for _ in range(2)]
    elif zust == "zerstoert":
        d = [(xa_ + (xb_ - xa_) * 0.45, H * 0.42, 0.42, 0.07), (xa_ + (xb_ - xa_) * 0.7, H * 0.72, 0.2, 0.04)] + \
            [(rng.uniform(xa_ + 0.12, xb_ - 0.12), rng.uniform(0.25, H - 0.25), rng.uniform(0.08, 0.16), rng.uniform(0.015, 0.035)) for _ in range(4)]
    else: d = []
    DELLEN["d"] = d; return d


def dt_dellen(zust, rng, xa_, xb_, H):
    """Doppeltuer: beschaedigt Beule 5 cm + zwei kleine, zerstoert zwei grosse Einschlaege (bis 8 cm) + Streubeulen."""
    if zust == "beschaedigt":
        return [((xa_ + xb_) / 2 + rng.uniform(-0.1, 0.1), H * rng.uniform(0.3, 0.45), 0.24, 0.05)] + \
               [(rng.uniform(xa_ + 0.15, xb_ - 0.15), rng.uniform(0.3, H - 0.3), rng.uniform(0.08, 0.14), rng.uniform(0.015, 0.03)) for _ in range(2)]
    if zust == "zerstoert":
        return [((xa_ + xb_) / 2, H * 0.4, 0.4, 0.08), ((xa_ + xb_) / 2 + rng.uniform(-0.15, 0.15), H * 0.75, 0.22, 0.05)] + \
               [(rng.uniform(xa_ + 0.12, xb_ - 0.12), rng.uniform(0.25, H - 0.25), rng.uniform(0.08, 0.16), rng.uniform(0.015, 0.035)) for _ in range(4)]
    return []


def _dt_dellen_merk(zust, rng, xa_, xb_, H):
    d = dt_dellen(zust, rng, xa_, xb_, H); DELLEN["d"] = d; return d


def fluegel(B, m, bw, H, sg, v, bauart, zust, rng, hs=1):
    P.AUSSTEIFUNG = bauart != "tuer_1x2"; P.BAND_Y = (lambda H_: [H_ * 0.2, H_ * 0.86]) if bauart == "tuer_1x2" else None
    P.DELLEN_FN = {"tuer_1x2": sitb_dellen, "tuer_2x2": dt_dellen, "tor_3x2": dt_dellen, "tor_3x3": _dt_dellen_merk}.get(bauart); DELLEN["d"] = []
    if bauart in ("tor_3x2", "tor_3x3"): P.AUSSTEIFUNG = False
    _fl0(B, m, bw, H, sg, v, bauart, zust, rng, hs=hs)
    xa, xb = (0.0, bw) if sg > 0 else (-bw, 0.0); z = P.BD / 2 + 0.012; s = 1
    tor = bauart.startswith("tor"); einzel = bauart == "tuer_1x2"
    xfrei = xb if sg > 0 else xa; xband = xa if sg > 0 else xb
    if einzel:                                            # Sicherheitstuer nach altem Spielbild (Merkmalliste tore_bb2/MERKMALE_sicherheitstuer.md)
        zu = zust; fx0, fx1, fy0, fy1 = xa + 0.07, xb - 0.07, 0.07, H - 0.07; fw, fh = fx1 - fx0, fy1 - fy0
        wx, wy = xa + bw * 0.56, H * 0.53; lx0, ly0 = fx0 + 0.15, H * 0.69
        quellen = [(lx0 + 0.09 - fx0, ly0 - fy0), (wx - fx0, wy - 0.17 - fy0), (0.04, H * 0.2 - fy0), (0.04, H * 0.86 - fy0)]
        ft = front_textur(zust, fw, fh, 1, quellen)
        dellen = DELLEN.get("d", []); zb = P.BD / 2 + 0.004
        # erhabenes Mittelfeld (1,5 cm, Fase 2 cm) als Geometrie, Beulen wirken auf alles
        px0, px1, py0, py1, ph, pf = fx0 + 0.05, fx1 - 0.05, fy0 + 0.06, fy1 - 0.06, 0.015, 0.02
        kx = [fx0, px0, px0 + pf, px1 - pf, px1, fx1]; ky = [fy0, py0, py0 + pf, py1 - pf, py1, fy1]
        if dellen: kx += list(np.linspace(fx0, fx1, 35)); ky += list(np.linspace(fy0, fy1, 73))
        xs = sorted(set(round(x, 5) for x in kx)); ys = sorted(set(round(y, 5) for y in ky)); Pp, UV = [], []
        for y in ys:
            row, ru = [], []
            for x in xs:
                dz = sum(-t * max(0.0, 1 - math.hypot(x - a_, y - b_) / r_) ** 2 for (a_, b_, r_, t) in dellen)
                hoch = ph * min(1.0, max(0.0, min(x - px0, px1 - x, y - py0, py1 - y) / pf))
                row.append((x, y, zb + hoch + dz)); ru.append(((x - fx0) / fw, 1 - (y - fy0) / fh))
            Pp.append(row); UV.append(ru)
        B.gitter(ft, Pp, UV, hint=np.array([0, 0, 1.0]))
        def zpt(x, y):                                    # Oberflaeche an (x, y) fuer Anbauteile
            dz = sum(-t * max(0.0, 1 - math.hypot(x - a_, y - b_) / r_) ** 2 for (a_, b_, r_, t) in dellen)
            return zb + ph * min(1.0, max(0.0, min(x - px0, px1 - x, y - py0, py1 - y) / pf)) + dz
        # dichte Nietreihen: Blattrand und rund um das Mittelfeld
        for (p0, p1) in (((fx0 + 0.025, fy0 + 0.025), (fx1 - 0.025, fy0 + 0.025)), ((fx0 + 0.025, fy1 - 0.025), (fx1 - 0.025, fy1 - 0.025)),
                         ((fx0 + 0.025, fy0 + 0.025), (fx0 + 0.025, fy1 - 0.025)), ((fx1 - 0.025, fy0 + 0.025), (fx1 - 0.025, fy1 - 0.025)),
                         ((px0 + pf + 0.02, py0 + pf + 0.02), (px1 - pf - 0.02, py0 + pf + 0.02)), ((px0 + pf + 0.02, py1 - pf - 0.02), (px1 - pf - 0.02, py1 - pf - 0.02)),
                         ((px0 + pf + 0.02, py0 + pf + 0.02), (px0 + pf + 0.02, py1 - pf - 0.02)), ((px1 - pf - 0.02, py0 + pf + 0.02), (px1 - pf - 0.02, py1 - pf - 0.02))):
            n = max(1, int(math.hypot(p1[0] - p0[0], p1[1] - p0[1]) / 0.065))
            for k in range(n + 1):
                x = p0[0] + (p1[0] - p0[0]) * k / n; y = p0[1] + (p1[1] - p0[1]) * k / n
                niet(B, m, x, y, zpt(x, y) - 0.002, s, 0.009)
        for yb_ in (H * 0.28, H * 0.82):                  # zwei erhabene Querriegel (Flachstahl) mit Nieten
            zq = zpt((fx0 + fx1) / 2, yb_)
            B.box(m["lack"], fx0 + 0.04, fx1 - 0.04, yb_ - 0.035, yb_ + 0.035, zq - 0.004, zq + 0.014, ch=0.004, col=False)
            nietreihe(B, m, (fx0 + 0.07, yb_, 0), (fx1 - 0.07, yb_, 0), zq + 0.014, s, 0.1)
        kn = {"beschaedigt": 11.0, "zerstoert": 19.0}.get(zu, 0.0)
        alu_handrad(B, m, wx, wy, zpt(wx, wy) - 0.002, knick=kn, speiche_weg=zu == "zerstoert", zpt=zpt)
        ze = max(zpt(lx0, ly0), zpt(lx0 + 0.18, ly0 + 0.065)); B.box(m["etikett"], lx0, lx0 + 0.18, ly0, ly0 + 0.065, ze + 0.0005, ze + 0.0025, ch=0.0, col=False)     # weisses Etikett oben links
        for (y, oben) in ((H * 0.2, False), (H * 0.86, True)):   # lange helle Bandlappen vom Bandrand aufs Blatt
            if oben and zu == "zerstoert": continue                # oberes Band abgerissen
            L = 0.44
            B.box(m["band"], min(xband, xband + sg * L), max(xband, xband + sg * L), y - 0.055, y + 0.055, P.BD / 2, zpt(xband + sg * 0.1, y) + 0.026, ch=0.006, col=False)
            B.box(m["band"], min(xband + sg * L, xband + sg * (L + 0.06)), max(xband + sg * L, xband + sg * (L + 0.06)), y - 0.035, y + 0.035, P.BD / 2, zpt(xband + sg * L, y) + 0.02, ch=0.008, col=False)
            for k in range(4): bolzen(B, m["band"], xband + sg * (0.07 + k * 0.11), y, zpt(xband + sg * 0.1, y) + 0.026, 0.012)
        if zu == "zerstoert":                                     # Abrissstumpf des oberen Bandes
            y = H * 0.86
            mk = B.mark(); B.box(m["band"], 0.0, 0.12, -0.05, 0.05, 0.0, 0.024, ch=0.004, col=False)
            a_ = math.radians(-24); Rz = np.array([[math.cos(a_), -math.sin(a_), 0], [math.sin(a_), math.cos(a_), 0], [0, 0, 1]])
            B.xform(mk, Rz, (xband + sg * 0.02, y - 0.02, P.BD / 2 + 0.012))
        return
    if bauart == "tor_3x2":
        bt32_fluegel(B, m, bw, H, sg, zust, xa, xb, xfrei, xband, z, s); return
    if bauart == "tor_3x3":
        bt33_fluegel(B, m, bw, H, sg, zust, xa, xb, xfrei, xband, z, s); return
    # Doppelfluegel: Treibstange, Nietreihen an Rand und Feldern, Langbaender, Querriegel
    dt = bauart == "tuer_2x2"                             # Doppeltuer nach altem Spielbild (Merkmalliste tore_bb2/MERKMALE_bunkertuer_doppel.md)
    xt = (xa + xb) / 2 if dt else xfrei - sg * min(0.28, bw * 0.35)
    treibstange(B, m, xt, 0.06, H - 0.06, z, s)
    rn = 0.017 if dt else 0.011; ab = 0.11 if dt else 0.14
    for x in (xa + 0.04, xb - 0.04) + ((xa + 0.085, xb - 0.085, xfrei - sg * 0.13, xt - 0.07, xt + 0.07) if dt else ()):   # alt: dichte Doppelreihen an Raendern, Schlagleiste, Treibstange
        for k in range(int((H - 0.16) / ab) + 1): niet(B, m, x, 0.08 + k * (H - 0.16) / int((H - 0.16) / ab), z, s, rn)
    for y in ((0.04, H - 0.04) if dt else (0.035, H - 0.035, H / 3, 2 * H / 3)):
        nietreihe(B, m, (xa + 0.1, y, 0), (xb - 0.1, y, 0), z + (0.01 if y in (H / 3, 2 * H / 3) else 0), s, 0.15 if dt else 0.14)
    nb = 4 if H > 2.5 else 3
    for i in range(nb):                                   # schwere Langbaender (Flachstahl 120x20) aussen
        y = 0.28 + (H - 0.56) * i / (nb - 1)
        if dt and zust == "zerstoert" and sg < 0 and i == nb - 1:      # oberes Band des zweiten Fluegels abgerissen: nur verbogener Stumpf
            mk = B.mark(); B.box(m["dunkel"], 0.0, 0.14, -0.05, 0.05, 0.0, 0.028, ch=0.005, col=False)
            a_ = math.radians(28); Rz = np.array([[math.cos(a_), -math.sin(a_), 0], [math.sin(a_), math.cos(a_), 0], [0, 0, 1]])
            Rx = np.array([[1, 0, 0], [0, math.cos(0.35), -math.sin(0.35)], [0, math.sin(0.35), math.cos(0.35)]])
            B.xform(mk, Rx @ Rz, (xband - 0.16, y - 0.06, z + 0.01)); continue
        L = 0.3 if dt else min(0.55, bw * 0.45)
        hb = 0.07 if dt else 0.05
        B.box(m["dunkel"], min(xband, xband + sg * L), max(xband, xband + sg * L), y - hb, y + hb, z, z + 0.028, ch=0.006, col=False)
        B.box(m["dunkel"], min(xband + sg * L, xband + sg * (L + 0.05)), max(xband + sg * L, xband + sg * (L + 0.05)), y - 0.035, y + 0.035, z, z + 0.022, ch=0.006, col=False)
        if dt:                                            # alt: hoher runder Bandzylinder am Lappen (Wiedererkennung)
            xc = xband + sg * 0.045
            B.tube(m["dunkel"], (xc, y - 0.1, z + 0.055), (xc, y + 0.16, z + 0.055), 0.045, segs=20, col=False)
            B.tube(m["dunkel"], (xc, y + 0.16, z + 0.055), (xc, y + 0.19, z + 0.055), 0.032, segs=16, col=False)
            B.box(m["dunkel"], min(xc, xc + sg * 0.06), max(xc, xc + sg * 0.06), y - 0.06, y + 0.06, z + 0.02, z + 0.05, ch=0.004, col=False)
        for k in range(2 if dt else 3): niet(B, m, xband + sg * (0.1 + k * 0.14), y, z + 0.028, s, 0.014)
    if tor:                                               # Diagonalsteifen (X) je Feld, flach
        for (y0, y1) in ((0.1, H / 3), (H / 3, 2 * H / 3), (2 * H / 3, H - 0.1)):
            for (p0, p1) in (((xa + 0.1, y0 + 0.05), (xb - 0.1, y1 - 0.05)), ((xa + 0.1, y1 - 0.05), (xb - 0.1, y0 + 0.05))):
                L = math.hypot(p1[0] - p0[0], p1[1] - p0[1]); a = math.atan2(p1[1] - p0[1], p1[0] - p0[0])
                mk = B.mark(); B.box(m["lack"], -L / 2, L / 2, -0.02, 0.02, z - 0.004, z + 0.004, ch=0.0, col=False)
                Rz = np.array([[math.cos(a), -math.sin(a), 0], [math.sin(a), math.cos(a), 0], [0, 0, 1]])
                B.xform(mk, Rz, ((p0[0] + p1[0]) / 2, (p0[1] + p1[1]) / 2, 0.0))
    if sg > 0 and not dt:                                 # erster Fluegel: Typenschild im oberen Feld (Doppeltuer alt: keins)
        xm = (xa + xb) / 2; yb = H * 0.74
        schild(B, m, xm - 0.17, xm + 0.17, yb, yb + 0.17, z + 0.004)
    if sg < 0:                                            # zweiter Fluegel: Mittelleiste, Handrad, Querriegel ueber den Stoss
        if dt:                                            # alt: breite helle Schlagleiste im Lackton mit einer Reihe grosser Niete
            B.box(m["lack"], xfrei - 0.07, xfrei + 0.07, 0.02, H - 0.02, z, z + 0.022, ch=0.006, col=False)
            for k in range(int((H - 0.2) / 0.16) + 1): niet(B, m, xfrei, 0.1 + k * (H - 0.2) / int((H - 0.2) / 0.16), z + 0.022, s, 0.019)
            kn = math.radians({"beschaedigt": 12.0, "zerstoert": 22.0}.get(zust, 0.0)); mk = B.mark()
            handrad(B, m, 0.0, 0.0, 0.0, s, R=0.125, speichen=6 if zust != "zerstoert" else 5, platte=False)    # verbogen / Speiche ab
            B.tube(m["rad"], (0, 0, 0.1), (0, 0, 0.16), 0.034, segs=16, col=False); B.tube(m["rad"], (0, 0, 0.16), (0, 0, 0.175), 0.024, segs=14, col=False)   # Nabenkappe
            Rk = np.array([[1, 0, 0], [0, math.cos(kn), -math.sin(kn)], [0, math.sin(kn), math.cos(kn)]]) @ \
                 np.array([[math.cos(kn * 0.6), 0, math.sin(kn * 0.6)], [0, 1, 0], [-math.sin(kn * 0.6), 0, math.cos(kn * 0.6)]])
            B.xform(mk, Rk, (xt, H * 0.52, z))
            B.box(m["dunkel"], xt + 0.1, xb - 0.33, H * 0.52 - 0.04, H * 0.52 + 0.04, z, z + 0.026, ch=0.005, col=False)     # Riegel bis zum Bandlappen
        else:
            B.box(m["dunkel"], xfrei - 0.06, xfrei + 0.07, 0.03, H - 0.03, z, z + 0.03, ch=0.006, col=False)
            nietreihe(B, m, (xfrei + 0.005, 0.1, 0), (xfrei + 0.005, H - 0.1, 0), z + 0.03, s, 0.16)
            handrad(B, m, (xa + xb) / 2 + 0.05, H * (0.52 if not tor else 0.6), z, s, R=0.18 if not tor else 0.22)
            for y in ((H * 0.35, H * 0.7) if tor else (H * 0.5,)):
                B.box(m["dunkel"], xfrei - 0.32, xfrei + 0.06, y - 0.035, y + 0.035, z + 0.03, z + 0.06, ch=0.005, col=False)
    else:                                                 # erster Fluegel: Hebelriegel
        cx, cy = ((xa + xb) / 2, H * 0.52) if dt else ((xa + xb) / 2 - 0.05, H * (0.5 if not tor else 0.6))
        B.box(m["dunkel"], cx - 0.12, cx + 0.12, cy - 0.11, cy + 0.11, z, z + 0.035, ch=0.006, col=False)
        B.box(m["dunkel"], cx - 0.04, cx + 0.04, cy - 0.04, cy + 0.04, z + 0.035, z + 0.07, ch=0.004, col=False)
        if not (dt and zust == "zerstoert"):
            B.box(m["dunkel"], cx - 0.03, cx + 0.26, cy - 0.022, cy + 0.022, z + 0.06, z + 0.085, ch=0.004, col=False)
        else:                                             # Hebel abgebrochen: kurzer verbogener Stumpf
            mk = B.mark(); B.box(m["dunkel"], 0.0, 0.09, -0.022, 0.022, 0.0, 0.025, ch=0.004, col=False)
            a_ = math.radians(-35); B.xform(mk, np.array([[math.cos(a_), -math.sin(a_), 0], [math.sin(a_), math.cos(a_), 0], [0, 0, 1]]), (cx, cy, z + 0.06))
        if dt:
            B.box(m["dunkel"], cx + 0.26, cx + 0.32, cy - 0.05, cy + 0.05, z, z + 0.05, ch=0.005, col=False)          # Riegelkloben am Hebelende
        if tor:
            B.box(m["dunkel"], cx - 0.2, cx + 0.2, H * 0.35 - 0.08, H * 0.35 + 0.08, z, z + 0.03, ch=0.006, col=False)


def bt32_fluegel(B, m, bw, H, sg, zust, xa, xb, xfrei, xband, z, s):
    """Bunkertor 3x2 nach altem Spielbild (Merkmalliste tore_bb2/MERKMALE_bunkertor_3x2.md): je Fluegel 2x2 vertiefte Felder mit
    erhabenen Rahmenleisten, Einsatzplatte mit 4 Schrauben je Feld, Treibstange mittig auf der Mittelleiste, Hebelriegel unten an
    der Stange, 3 lange dunkle Baender mit Bandzylinder; kein Handrad, kein Schild, keine Warnstreifen."""
    xm = (xa + xb) / 2; hr = 0.016; sb = 0.032; sp = 0.028                     # Doppelstege: je 3,2 cm breit, 1,6 cm hoch, Abstand 2,8 cm
    def steg(x0, x1, y0, y1):
        B.box(m["lack"], x0, x1, y0, y1, z - 0.01, z + hr, ch=0.004, col=False)
        if x1 - x0 > y1 - y0: B.box(m["kante"], x0 + 0.004, x1 - 0.004, y1 - 0.006, y1 - 0.001, z + hr - 0.002, z + hr + 0.0008, ch=0.0, col=False)   # Lichtkante oben
        else: B.box(m["kante"], x0 + 0.001, x0 + 0.006, y0 + 0.004, y1 - 0.004, z + hr - 0.002, z + hr + 0.0008, ch=0.0, col=False)               # Lichtkante links
    for x in (xa + 0.05, xm, xb - 0.05):                                             # senkrechte Doppelstege
        for d in (-1, 1): steg(x + d * (sp / 2) - (sb if d < 0 else 0), x + d * (sp / 2) + (sb if d > 0 else 0), 0.02, H - 0.02)
    for y in (0.06, H / 2, H - 0.06):                                                # waagerechte Doppelstege zwischen den senkrechten
        for (x0, x1) in ((xa + 0.05 + sp / 2 + sb, xm - sp / 2 - sb), (xm + sp / 2 + sb, xb - 0.05 - sp / 2 - sb)):
            for d in (-1, 1): steg(x0, x1, y + d * (sp / 2) - (sb if d < 0 else 0), y + d * (sp / 2) + (sb if d > 0 else 0))
    for (x0, x1) in ((xa + 0.05 + sp / 2 + sb, xm - sp / 2 - sb), (xm + sp / 2 + sb, xb - 0.05 - sp / 2 - sb)):   # Einsatzplatten flach mit 4 Schrauben
        for (y0, y1) in ((0.06 + sp / 2 + sb, H / 2 - sp / 2 - sb), (H / 2 + sp / 2 + sb, H - 0.06 - sp / 2 - sb)):
            px0, px1, py0, py1 = x0 + 0.06, x1 - 0.06, y0 + 0.06, y1 - 0.06
            B.box(m["platte"], px0, px1, py0, py1, z - 0.01, z + 0.005, ch=0.003, col=False)
            for (bx, by) in ((px0 + 0.035, py0 + 0.035), (px1 - 0.035, py0 + 0.035), (px0 + 0.035, py1 - 0.035), (px1 - 0.035, py1 - 0.035)):
                niet(B, m, bx, by, z + 0.005, s, 0.013)
    treibstange(B, m, xm, 0.06, H - 0.06, z + hr, s)
    # Hebelriegel unten an der Stange, Hebel zum Stoss
    cx, cy = xm, H * 0.3
    B.box(m["dunkel"], cx - 0.12, cx + 0.12, cy - 0.15, cy + 0.15, z + hr, z + hr + 0.05, ch=0.008, col=False)         # Kastenschloss
    for (bx, by) in ((cx - 0.09, cy - 0.12), (cx + 0.09, cy - 0.12), (cx - 0.09, cy + 0.12), (cx + 0.09, cy + 0.12)): niet(B, m, bx, by, z + hr + 0.05, s, 0.011)
    B.tube(m["dunkel"], (cx, cy, z + hr + 0.05), (cx, cy, z + hr + 0.075), 0.045, segs=20, col=False)                 # runder Knauf
    B.tube(m["dunkel"], (cx, cy, z + hr + 0.075), (cx, cy, z + hr + 0.09), 0.03, segs=16, col=False)
    if zust != "zerstoert" or sg > 0:
        x0_, x1_ = (cx + sg * 0.05, cx + sg * 0.3)
        B.box(m["dunkel"], min(x0_, x1_), max(x0_, x1_), cy - 0.022, cy + 0.022, z + hr + 0.07, z + hr + 0.095, ch=0.004, col=False)
        B.tube(m["dunkel"], (x1_, cy, z + hr + 0.05), (x1_, cy, z + hr + 0.11), 0.016, segs=12, col=False)              # Griffzapfen am Hebelende
        B.box(m["dunkel"], min(cx + sg * 0.27, cx + sg * 0.34), max(cx + sg * 0.27, cx + sg * 0.34), cy - 0.05, cy + 0.05, z + hr, z + hr + 0.05, ch=0.005, col=False)
    else:                                                                            # Hebel abgebrochen
        mk = B.mark(); B.box(m["dunkel"], 0.0, 0.09, -0.022, 0.022, 0.0, 0.025, ch=0.004, col=False)
        a_ = math.radians(-35); B.xform(mk, np.array([[math.cos(a_), -math.sin(a_), 0], [math.sin(a_), math.cos(a_), 0], [0, 0, 1]]), (cx, cy, z + hr + 0.055))
    # drei lange Baender mit Bandzylinder
    for i, y in enumerate((H * 0.15, H * 0.5, H * 0.85)):
        if zust == "zerstoert" and sg < 0 and i == 2:
            mk = B.mark(); B.box(m["dunkel"], 0.0, 0.16, -0.05, 0.05, 0.0, 0.028, ch=0.005, col=False)
            a_ = math.radians(28); Rz = np.array([[math.cos(a_), -math.sin(a_), 0], [math.sin(a_), math.cos(a_), 0], [0, 0, 1]])
            Rx = np.array([[1, 0, 0], [0, math.cos(0.35), -math.sin(0.35)], [0, math.sin(0.35), math.cos(0.35)]])
            B.xform(mk, Rx @ Rz, (xband - 0.18, y - 0.06, z + hr)); continue
        L = 0.42
        B.box(m["dunkel"], min(xband, xband + sg * L), max(xband, xband + sg * L), y - 0.065, y + 0.065, z + hr, z + hr + 0.026, ch=0.006, col=False)
        for k in range(3): niet(B, m, xband + sg * (0.13 + k * 0.11), y, z + hr + 0.026, s, 0.014)
        xc = xband + sg * 0.045
        B.tube(m["dunkel"], (xc, y - 0.12, z + hr + 0.05), (xc, y + 0.14, z + hr + 0.05), 0.045, segs=20, col=False)
        B.tube(m["dunkel"], (xc, y + 0.14, z + hr + 0.05), (xc, y + 0.17, z + hr + 0.05), 0.032, segs=16, col=False)
    if sg < 0:                                                                       # schmale Schlagleiste
        B.box(m["dunkel"], xfrei - 0.035, xfrei + 0.03, 0.02, H - 0.02, z + hr, z + hr + 0.02, ch=0.004, col=False)


def bt33_fluegel(B, m, bw, H, sg, zust, xa, xb, xfrei, xband, z, s):
    """Bunkertor 3x3 nach altem Spielbild (Merkmalliste tore_bb2/MERKMALE_bunkertor_3x3.md): je Fluegel ein grosses flaches X aus
    Flachstahl, Querstege in Drittelhoehe, Treibstange mittig, grosse fast schwarze Niete (Doppelreihen, Gruppen an der Stange);
    rechts massives Handrad (dicke Speichen, grosse Nabe) auf Vierkantplatte, links Knebel; 4 schwere Bandbloecke mit Bolzen und
    Bandrohr; Riegelbalken ueber den Stoss in 1/3 und 2/3. Alle Anbauteile folgen den Beulen (keine Spalten, Pruefstelle 23:00)."""
    xm = (xa + xb) / 2; hr = 0.014; dl = DELLEN.get("d", []) or []
    def dz(x, y):                                                                    # sichtbare Flaeche: Kern deckt Beulen tiefer als 6 mm ab
        return max(-0.005, sum(-t * max(0.0, 1 - math.hypot(x - a_, y - b_) / r_) ** 2 for (a_, b_, r_, t) in dl))
    def folge(mk, x, y): B.xform(mk, None, (0.0, 0.0, dz(x, y)))
    def leiste(mat, x0, x1, y0, y1, z0, z1, ch=0.004):                                # Box, bei Beulen in Stuecke geteilt, die der Flaeche folgen
        if not dl: B.box(mat, x0, x1, y0, y1, z0, z1, ch=ch, col=False); return
        lx = x1 - x0 > y1 - y0; L = (x1 - x0) if lx else (y1 - y0); n = max(1, int(math.ceil(L / 0.2)))   # Beulen-Folge max. 5 mm: 20-cm-Stuecke reichen (BB1 17.12. LOD0)
        for k in range(n):
            a_, b_ = (x0 + L * k / n, x0 + L * (k + 1) / n) if lx else (y0 + L * k / n, y0 + L * (k + 1) / n)
            q = (a_, b_, y0, y1) if lx else (x0, x1, a_, b_); mk = B.mark()
            B.box(mat, q[0], q[1], q[2], q[3], z0 - 0.004, z1, ch=0.0 if n > 1 else ch, col=False); folge(mk, (q[0] + q[1]) / 2, (q[2] + q[3]) / 2)
    def flach(p0, p1, b=0.05, h=hr - 0.003):                                          # X liegt 3 mm unter den Querstegen (keine Doppelflaechen)
        L = math.hypot(p1[0] - p0[0], p1[1] - p0[1]); a = math.atan2(p1[1] - p0[1], p1[0] - p0[0]); n = max(1, int(math.ceil(L / 0.2)))   # Beulen-Folge max. 5 mm: 20-cm-Stuecke reichen (BB1 17.12. LOD0) if dl else 1
        Rz = np.array([[math.cos(a), -math.sin(a), 0], [math.sin(a), math.cos(a), 0], [0, 0, 1]])
        for k in range(n):
            u0, u1 = -L / 2 + L * k / n, -L / 2 + L * (k + 1) / n; mk = B.mark()
            B.box(m["lack"], u0, u1, -b / 2, b / 2, z - 0.006 - (0.004 if dl else 0), z + h, ch=0.004 if n == 1 else 0.0, col=False)
            uc = (u0 + u1) / 2; cx = (p0[0] + p1[0]) / 2 + uc * math.cos(a); cy = (p0[1] + p1[1]) / 2 + uc * math.sin(a)
            B.xform(mk, Rz, ((p0[0] + p1[0]) / 2, (p0[1] + p1[1]) / 2, dz(cx, cy)))
    def nt(x, y, r=0.02):                                                              # grosser dunkler Nietkopf (Kalotte angedeutet)
        zz = z + hr + dz(x, y)
        kalotte(B, m["niet"], x, y, zz + 0.003, r, 1, h=r * 0.55)
    for (x0, x1, y0, y1) in ((xa, xa + 0.08, 0, H), (xb - 0.08, xb, 0, H), (xa + 0.08, xb - 0.08, 0, 0.08), (xa + 0.08, xb - 0.08, H - 0.08, H)):   # Randrahmen
        leiste(m["lack"], x0, x1, y0, y1, z - 0.006, z + hr)
    for y in (H / 3, 2 * H / 3):                                                     # Querstege
        leiste(m["lack"], xa + 0.08, xb - 0.08, y - 0.035, y + 0.035, z - 0.006, z + hr)
    flach((xa + 0.1, 0.1), (xb - 0.1, H - 0.1)); flach((xa + 0.1, H - 0.1), (xb - 0.1, 0.1))                # grosses X
    for x in (xa + 0.026, xa + 0.058, xb - 0.058, xb - 0.026):                         # Doppelreihen am Rand (wie 3x2)
        n = int((H - 0.1) / 0.13)
        for k in range(n + 1): nt(x, 0.05 + k * (H - 0.1) / n, 0.017)
    for y in (0.04, H - 0.04, H / 3, 2 * H / 3):
        n = int((bw - 0.2) / 0.16)
        for k in range(n + 1): nt(xa + 0.1 + k * (bw - 0.2) / n, y, 0.019)
    for y in (H / 3, 2 * H / 3):                                                     # Nietgruppen 2x2 links/rechts der Stange (alt)
        for dy in (0.08, 0.15, -0.08, -0.15):
            for dx in (-0.07, 0.07): nt(xm + dx, y + dy, 0.021)
    # Treibstange in Stuecken (folgt den Beulen) + Fuehrungen
    ys = np.linspace(0.06, H - 0.06, 40)
    for y0, y1 in zip(ys[:-1], ys[1:]):
        B.tube(m["dunkel"], (xm, y0, z + 0.03 + dz(xm, y0)), (xm, y1, z + 0.03 + dz(xm, y1)), 0.018, segs=10, col=False)
    for y in np.arange(0.31, H - 0.1, 0.45):
        mk = B.mark(); B.box(m["dunkel"], xm - 0.04, xm + 0.04, y - 0.035, y + 0.035, z, z + 0.06, ch=0.005, col=False); folge(mk, xm, y)
    cy = H * 0.58
    if sg < 0:                                                                       # massives Handrad auf Vierkantplatte
        mk0 = B.mark()
        B.box(m["dunkel"], xm - 0.25, xm + 0.25, cy - 0.25, cy + 0.25, z + hr - 0.004, z + hr + 0.03, ch=0.008, col=False)
        for (bx, by) in ((xm - 0.21, cy - 0.21), (xm + 0.21, cy - 0.21), (xm - 0.21, cy + 0.21), (xm + 0.21, cy + 0.21)):
            B.tube(m["niet"], (bx, by, z + hr + 0.03), (bx, by, z + hr + 0.045), 0.02, segs=12, col=False)
        folge(mk0, xm, cy)
        kn = math.radians({"beschaedigt": 12.0, "zerstoert": 22.0}.get(zust, 0.0)); mk = B.mark(); R = 0.2; zr = 0.1
        rad_torus(B, m["rad"], (0, 0, zr), R, 0.024, n=56, m=14)
        sp = 6 if zust != "zerstoert" else 5
        for k in range(sp):
            a = 2 * math.pi * k / 6 + 0.26
            B.tube(m["speiche"], (0.05 * math.cos(a), 0.05 * math.sin(a), zr), ((R - 0.012) * math.cos(a), (R - 0.012) * math.sin(a), zr), 0.017, segs=10, col=False)
        B.tube(m["dunkel"], (0, 0, 0.03), (0, 0, zr - 0.02), 0.045, segs=18, col=False)          # Lagerbuchse
        B.tube(m["nabe"], (0, 0, zr - 0.03), (0, 0, zr + 0.035), 0.075, segs=24, col=False)      # grosse dunkle Nabe
        B.tube(m["nabe"], (0, 0, zr + 0.035), (0, 0, zr + 0.05), 0.05, segs=20, col=False)
        Rk = np.array([[1, 0, 0], [0, math.cos(kn), -math.sin(kn)], [0, math.sin(kn), math.cos(kn)]])
        B.xform(mk, Rk, (xm, cy, z + hr + 0.03 + dz(xm, cy)))
    else:                                                                            # Knebel (T-Hebel) auf Lagerplatte
        mk = B.mark()
        B.box(m["dunkel"], xm - 0.1, xm + 0.1, cy - 0.12, cy + 0.12, z + hr - 0.004, z + hr + 0.03, ch=0.006, col=False)
        B.tube(m["dunkel"], (xm, cy, z + hr + 0.03), (xm, cy, z + hr + 0.1), 0.035, segs=16, col=False)
        if zust != "zerstoert":
            B.box(m["dunkel"], xm - 0.035, xm + 0.035, cy - 0.2, cy + 0.2, z + hr + 0.085, z + hr + 0.115, ch=0.006, col=False)
            B.box(m["dunkel"], xm - 0.2, xm + 0.2, cy - 0.025, cy + 0.025, z + hr + 0.09, z + hr + 0.11, ch=0.005, col=False)
        folge(mk, xm, cy)
        if zust == "zerstoert":
            mk = B.mark(); B.box(m["dunkel"], -0.035, 0.035, 0.0, 0.14, 0.0, 0.03, ch=0.005, col=False)
            a_ = math.radians(40); B.xform(mk, np.array([[math.cos(a_), -math.sin(a_), 0], [math.sin(a_), math.cos(a_), 0], [0, 0, 1]]), (xm, cy, z + hr + 0.085 + dz(xm, cy)))
    for i, y in enumerate([0.3 + (H - 0.6) * k / 3 for k in range(4)]):              # 4 schwere Bandbloecke mit Bolzen + Bandrohr
        if zust == "zerstoert" and sg < 0 and i == 3:
            mk = B.mark(); B.box(m["dunkel"], 0.0, 0.18, -0.07, 0.07, 0.0, 0.05, ch=0.006, col=False)
            a_ = math.radians(28); Rz = np.array([[math.cos(a_), -math.sin(a_), 0], [math.sin(a_), math.cos(a_), 0], [0, 0, 1]])
            Rx = np.array([[1, 0, 0], [0, math.cos(0.35), -math.sin(0.35)], [0, math.sin(0.35), math.cos(0.35)]])
            B.xform(mk, Rx @ Rz, (xband - 0.2, y - 0.07, z + hr)); continue
        L = 0.55; mk = B.mark()
        B.box(m["dunkel"], min(xband, xband + sg * L), max(xband, xband + sg * L), y - 0.075, y + 0.075, z + hr - 0.004, z + hr + 0.055, ch=0.01, col=False)
        B.box(m["dunkel"], min(xband + sg * L, xband + sg * (L + 0.05)), max(xband + sg * L, xband + sg * (L + 0.05)), y - 0.05, y + 0.05, z + hr - 0.004, z + hr + 0.035, ch=0.008, col=False)
        for k in range(3): bolzen(B, m["niet"], xband + sg * (0.18 + k * 0.13), y, z + hr + 0.055, 0.02)
        xc = xband + sg * 0.05
        B.tube(m["dunkel"], (xc, y - 0.14, z + hr + 0.06), (xc, y + 0.16, z + hr + 0.06), 0.058, segs=22, col=False)
        B.tube(m["dunkel"], (xc, y + 0.16, z + hr + 0.06), (xc, y + 0.19, z + hr + 0.06), 0.04, segs=18, col=False)
        folge(mk, xband + sg * 0.25, y)
    for y in (H * 0.27, H * 0.67):                                                   # Riegelbalken ueber den Stoss (je Fluegel eine Haelfte)
        mk = B.mark(); x0, x1 = sorted((xfrei, xfrei - sg * 0.3))
        B.box(m["dunkel"], x0 + (0.004 if sg > 0 else 0), x1 - (0.004 if sg < 0 else 0), y - 0.05, y + 0.05, z + hr - 0.004, z + hr + 0.045, ch=0.006, col=False)
        bolzen(B, m["niet"], (x0 + x1) / 2, y, z + hr + 0.045, 0.016); folge(mk, (x0 + x1) / 2, y)
    if sg < 0:                                                                       # Doppelleiste am Stoss
        for d in (-0.05, 0.02):
            leiste(m["lack"], xfrei + d, xfrei + d + 0.03, 0.02, H - 0.02, z + hr - 0.002, z + hr + 0.015)


def zarge_extra(M, m, w, h, zc, auf, bauart, v):
    zf = zc + P.ZT / 2
    if bauart == "tuer_1x2":
        sitb_zarge(M, m, w, h, zc, zf)
    for x in (-w / 2 + P.ZW / 2, w / 2 - P.ZW / 2):                                   # Nietreihen auf der Zarge
        if bauart == "tuer_1x2":                                                     # Sicherheitstuer: grosse blanke Schraubkoepfe wie alt
            for y in np.arange(0.25, h - 0.1, 0.45): bolzen(M, m["band"], x, y, zf, 0.02)
        elif bauart == "tor_3x2":                                                    # alt: Bolzen dicht entlang der ganzen Front
            for y in np.arange(0.08, h - 0.05, 0.16): bolzen(M, m["niet"], x, y, zf, 0.016)
        else:
            nietreihe(M, m, (x, 0.1, 0), (x, h - 0.1, 0), zf, 1, 0.2)
    if bauart in ("tor_3x2", "tor_3x3"):
        if bauart == "tor_3x3":
            for x in (-w / 2 + P.ZW / 2, w / 2 - P.ZW / 2):
                for y in np.arange(0.6, h - 0.15, 0.2): bolzen(M, m["niet"], x, y, zf + 0.005, 0.016)
        for xx in np.arange(-w / 2 + 0.1, w / 2 - 0.05, 0.16): bolzen(M, m["niet"], xx, h - P.ZW / 2, zf, 0.016)
    if bauart == "tor_3x3":                                                          # Warnstreifen oben (Sturz) und unten (Schwelle) aussen (alt nur 3x3)
        for (y0, y1) in ((h - P.ZW, h), (0.0, 0.06)):
            M.box(m["gelb"], -w / 2 + 0.01, w / 2 - 0.01, y0, y1, zf, zf + 0.004, ch=0.0, col=False)
            x = -w / 2 + 0.01; k = 0
            while x < w / 2 - 0.12:
                a = (x, y0); b = (x + 0.08, y0); c = (x + 0.08 + (y1 - y0), y1); d = (x + (y1 - y0), y1)
                cl = lambda q: (min(w / 2 - 0.01, q[0]), q[1])
                M.quad(m["schwarz"], (*cl(a), zf + 0.005), (*cl(b), zf + 0.005), (*cl(c), zf + 0.005), (*cl(d), zf + 0.005), hint=np.array([0, 0, 1.0]))
                x += 0.16
        for x in (-w / 2, w / 2 - P.ZW):                                             # Warnstreifen auch an den Pfosten unten
            M.box(m["gelb"], x + 0.005, x + P.ZW - 0.005, 0.06, 0.5, zf, zf + 0.004, ch=0.0, col=False)


def sitb_zarge(M, m, w, h, zc, zf):
    """Sicherheitstuer-Zarge wie alt: Quernuten auf den Pfosten, helle abgegriffene Aussenkante, Nietreihe ueber den Sturz,
    Bandkloben mit hellem Bandrohr links; zerstoert: oberer Kloben abgerissen, Pfosten oben aufgerissen (bleibt in der Zelle)."""
    zu = CUR.get("zust", "heil"); ZW = P.ZW
    for x0 in (-w / 2, w / 2 - ZW):
        for y in np.arange(0.22, h - ZW, 0.26):                                       # Quernuten (dunkle Fuge + helle Unterkante)
            M.box(m["nut"], x0 + 0.012, x0 + ZW - 0.012, y, y + 0.007, zf - 0.002, zf + 0.0008, ch=0.0, col=False)
            M.box(m["kante"], x0 + 0.012, x0 + ZW - 0.012, y - 0.004, y, zf - 0.002, zf + 0.0006, ch=0.0, col=False)
    for x0 in (-w / 2, w / 2 - 0.012):                                                # helle abgegriffene Aussenkanten
        M.box(m["kante"], x0, x0 + 0.012, 0.0, h - (0.3 if (zu == "zerstoert" and x0 < 0) else 0.0), zf - 0.01, zf + 0.001, ch=0.003, col=False)
    nietreihe(M, m, (-w / 2 + 0.05, h - ZW / 2, 0), (w / 2 - 0.05, h - ZW / 2, 0), zf, 1, 0.075)   # Nietreihe ueber den Sturz
    xr = -w / 2 + ZW                                                                   # Bandseite links (Fluegel sg=+1)
    Hl = h - ZW - 0.01
    for (y, oben) in ((0.005 + Hl * 0.2, False), (0.005 + Hl * 0.86, True)):
        if oben and zu == "zerstoert": continue
        M.box(m["band"], -w / 2 + 0.03, xr + 0.005, y - 0.06, y + 0.06, zf, zf + 0.018, ch=0.005, col=False)      # Lappen auf dem Pfosten
        M.tube(m["band"], (xr - 0.012, y - 0.13, zf + 0.03), (xr - 0.012, y + 0.13, zf + 0.03), 0.03, segs=16, col=False)   # Bandrohr
        M.tube(m["band"], (xr - 0.012, y + 0.13, zf + 0.03), (xr - 0.012, y + 0.15, zf + 0.03), 0.018, segs=12, col=False)  # Stift oben
        for k in range(2): bolzen(M, m["band"], -w / 2 + 0.05, y - 0.03 + 0.06 * k, zf + 0.018, 0.011)
    if zu == "zerstoert":                                                              # aufgerissener Pfosten oben links (in der Zelle)
        rng = np.random.default_rng(91); y0 = h - ZW - 0.55
        for k in range(3):                                                              # aufgebogene Blechlappen des Pfostens (flach, kurz)
            mk = M.mark(); L = rng.uniform(0.08, 0.14)
            M.box(m["dunkel"], -0.025, 0.025, 0.0, L, 0.0, 0.005, ch=0.0, col=False)
            a1 = math.radians(rng.uniform(-15, 15)); a2 = math.radians(rng.uniform(12, 28))
            R1 = np.array([[math.cos(a1), -math.sin(a1), 0], [math.sin(a1), math.cos(a1), 0], [0, 0, 1]])
            R2 = np.array([[1, 0, 0], [0, math.cos(a2), -math.sin(a2)], [0, math.sin(a2), math.cos(a2)]])
            M.xform(mk, R2 @ R1, (-w / 2 + 0.04 + k * 0.035, y0 + 0.05 + k * 0.1, zf - 0.004))
        M.box(m["nut"], -w / 2 + 0.01, -w / 2 + ZW - 0.01, y0, y0 + 0.4, zf - 0.003, zf + 0.0012, ch=0.0, col=False)   # Riss (dunkel)
        M.box(m["band"], -w / 2 + 0.03, xr - 0.02, y0 + 0.36, y0 + 0.42, zf, zf + 0.012, ch=0.003, col=False)          # Rest Kloben


P.NAME_FN = name_fn; P.mats = mats; P.FLUEGEL = fluegel; P.ZARGE_EXTRA = zarge_extra


if __name__ == "__main__":
    bs = _arg(2, list(ALT)); ls = _arg(3, list(P.LAGEN)); zs = _arg(4, P.ZUSTAENDE); log = []
    for b in bs:
        v = ALT[b][1]; P.ZT = 0.31 if b == "tuer_1x2" else 0.40          # alte Tiefe je Block (Index-Mass = Modellmass)
        P.ZW = 0.15 if b in ("tuer_1x2", "tor_3x2") else 0.12; P.ZERST_SACK = {"tuer_1x2": (7.0, 9.0), "tuer_2x2": (6.0, 8.0), "tor_3x2": (5.0, 6.5), "tor_3x3": (4.0, 5.5)}.get(b, (1.5, 3.0))   # BB1 17.12.: zerstoert wirkte nur verzogen -> deutlich abgesackt
        P.ZERST_AUF = (18, 24) if b in ("tuer_2x2", "tor_3x2", "tor_3x3") else (8, 14)   # breite massive Zarge, Blatt haengt schief
        for l in ls:
            for z in zs:
                r = P.baue(b, v, l, z, OUT); log.append(r); print(r["name"], r["dreiecke"], round(r["bytes"] / 1e6, 2), "MB", flush=True)
        GRUND["an"] = True; r = P.baue(b, v, "mitte", "heil", OUT); GRUND["an"] = False; log.append(r); print(r["name"])
    os.makedirs(OUT, exist_ok=True); json.dump(log, open(os.path.join(OUT, "p44_log.json"), "w"), indent=1)
