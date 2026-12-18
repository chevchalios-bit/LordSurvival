"""P90 Remaster alte Tresortuer 1x2 (alte IDs ls_block_tresortuer[_mitte|_vorn|_hinten]), Block-Bauer 2, 18.12.;
Lord 16.12. 17:36 "alte Bloecke behalten, nur AAA auf 10"; Skill ls-block-remaster; Master v19 Kap. 04c/04d.
Vorlage BB1 docs/qs/alt_referenz_bb2/ls_block_tresortuer_heil.jpg (Spielbild). Merkmale:
  dicker dunkelbrauner Stahlrahmen (~9 cm) mit Nietreihen; Blatt braungrauer Stahl (Altbild 85/71/60) mit erhabenem Innenfeld,
  Nietreihen am Feldrand, feine Plattenfugen; Messing-Handrad (Kranz + 4 Speichen als X, Nabe) Mitte rechts auf ~0,95 m;
  Schauloch/Zahlenscheibe (dunkel, Messingring) oben auf ~1,55 m; zwei grosse Baender links (Rolle auf dem Rahmen, Lappen auf dem Blatt,
  rostig-messingfarben); drei Messing-Riegelbolzen rechts; dunkle Rost-/Schmutzlaeufer unter Rad und Schauloch.
Raster: alt GLB 1,31 x 2,22 x 0,49 -> jetzt 1 x 2 (Index), Tiefe <= 0,6.
Texturen: Original Welle 2 "Poly Haven CC0" (Satz unbelegt) -> cc0:rusty_metal_02 / metal_plate_02 Feinkorn auf eigenem Stahlbild
  (Ton aus Altbild gemessen), Messing eigene Farbe, Rahmen cc0:ls_stahl_anthrazit braun getoent.
Funktion: animiert (Band links, Clips open/close, Ruhelage zu), braucht_strom wie alt (Zeitschloss 15 W, strom_fallback keiner).
Zustaende: heil (benutzt), verwittert (Rostwolken/Laeufer, Messing angelaufen), beschaedigt (Aufbruchversuch: Hebelspuren und
  Brandspur an der Schlossseite, Rad verbogen), zerstoert (Schlossseite aufgesprengt, Blatt 18 Grad offen und abgesackt, Rad liegt
  am Boden in der Zelle, oberer Bandlappen abgerissen) - alles bleibt in der Zelle (Lord 16.12. 14:07).
Aufruf: python p90_tresortuer_alt.py <ausgabe> [lagen] [zustaende]"""
import os, sys, math, json, zlib, io
import numpy as np
import phmat as PH
import p44_bunker_alt as A
import p46_stahltuer_alt as P46
from glbbau import Mesh, Mat, write_glb
from PIL import Image, ImageDraw, ImageFilter

OUT = sys.argv[1] if len(sys.argv) > 1 else "/tmp/p90"
def _arg(i, alle): return sys.argv[i].split(",") if len(sys.argv) > i and sys.argv[i] else alle
ID = "ls_block_tresortuer"
LAGEN = {"mitte": 0.0, "vorn": 0.33, "hinten": -0.33}
ZUSTAENDE = ["heil", "verwittert", "beschaedigt", "zerstoert"]
ST = {"heil": 0, "verwittert": 1, "beschaedigt": 2, "zerstoert": 3}
ZB, ZT, FT, H = 0.09, 0.28, 0.14, 2.0
RX, RY, RR = 0.10, 0.95, 0.20          # Handrad: Mitte (relativ zur Blattmitte), Hoehe, Radius
TQ = ("fab-angeglichen:rusty_metal_02+metal_plate_02 (Original Welle 2 CC0, Satz unbelegt; Blatt eigenes Stahlbild, Ton aus Altbild 85/71/60), "
      "cc0:ls_stahl_anthrazit (Rahmen, braun getoent)")
_C = {}


def jp(im, q=88):
    b = io.BytesIO(); im.convert("RGB").save(b, "JPEG", quality=q); return b.getvalue()


def blattbild(st, bw, hb):
    """Stahlbild des Blatts (UV 0..1, x0 = Bandseite links): braungrau, Wolken, Feinkorn aus rusty_metal_02, Plattenfugen,
    Feldrand, Laeufer unter Rad/Schauloch, je Zustand mehr Rost; beschaedigt/zerstoert Brand- und Hebelspuren an der Schlossseite."""
    key = ("bb", st, round(bw, 3))
    if key in _C: return _C[key]
    W, Hh = 1024, 2048; rng = np.random.default_rng(zlib.crc32(repr(key).encode()))
    def r(cy, cx):
        return np.asarray(Image.fromarray((rng.random((cy, cx)) * 255).astype(np.uint8)).resize((W, Hh), Image.BICUBIC), np.float32) / 255
    xs = np.arange(W)[None, :] / W * bw; ys = (1 - np.arange(Hh)[:, None] / Hh) * hb
    v = min(st, 2)
    base = np.array((96, 81, 68), np.float32)                                     # Spielbild-Ton 85/71/60 nach Licht
    wolke = 0.5 * r(14, 7) + 0.3 * r(60, 30) + 0.2 * r(240, 120)
    korn = np.asarray(Image.open(os.path.join(PH.ROOT, "rusty_metal_02_diff_2k.jpg")).convert("L").resize((W, Hh)), np.float32)
    hp = korn - np.asarray(Image.fromarray(korn.astype(np.uint8)).filter(ImageFilter.GaussianBlur(8)), np.float32); hp /= max(hp.std(), 1e-3)
    col = base[None, None] * (1 + (wolke - 0.5) * 0.28 + hp * 0.05)[..., None]
    # Plattenfugen (waagerecht 0,5/1,0/1,5, senkrecht Mitte) + Feldrand 6 cm (erhabenes Innenfeld)
    fuge = np.zeros_like(wolke)
    for y in (0.5, 1.0, 1.5): fuge = np.maximum(fuge, np.exp(-((ys - y) / 0.003) ** 2) * np.ones_like(xs))
    fuge = np.maximum(fuge, np.exp(-((xs - bw / 2) / 0.003) ** 2) * (ys > 0.1) * (ys < hb - 0.1))
    rd = np.minimum(np.minimum(xs, bw - xs), np.minimum(ys, hb - ys))
    rand = np.exp(-((rd - 0.065) / 0.003) ** 2)
    col = col * (1 - 0.35 * np.clip(fuge + rand, 0, 1)[..., None])
    # Schmutz/Rost: Wolken (mehr je Zustand), Saum unten, Griffschmutz am Rad
    rw = np.clip(r(10, 5) * 0.6 + r(40, 20) * 0.4 - (0.58 - 0.1 * v), 0, 1) * (0.9 + 0.5 * v)
    unten = np.clip((0.4 - ys) / 0.4, 0, 1) ** 1.5 * (0.5 + 0.5 * r(20, 40)) * (0.45 + 0.2 * v)
    cxr, cyr = bw / 2 + RX, RY
    hand = np.exp(-(((xs - cxr) / 0.25) ** 2 + ((ys - cyr) / 0.25) ** 2)) * (0.4 + 0.4 * r(30, 15))
    col = col * (1 - np.clip(rw, 0, 1)[..., None] * 0.45) + np.array((92, 58, 38), np.float32) * np.clip(rw, 0, 1)[..., None] * 0.45
    dreck = np.clip(unten + hand * 0.35, 0, 1)
    col = col * (1 - dreck[..., None] * 0.45) + np.array((52, 44, 36), np.float32) * dreck[..., None] * 0.45
    img = Image.fromarray(np.clip(col, 0, 255).astype(np.uint8)).convert("RGBA")
    lay = Image.new("RGBA", (W, Hh), (0, 0, 0, 0)); d = ImageDraw.Draw(lay)
    U = lambda x: x / bw * W; V = lambda y: (1 - y / hb) * Hh
    # Laeufer (wie alt: dunkle breite Fahnen unter Rad und Schauloch), weich
    quellen = [(cxr, cyr - RR, 1.0), (bw / 2, 1.47, 0.8), (0.05, 0.3, 0.5), (0.05, 1.62, 0.5)]
    for (qx, qy, f) in quellen:
        for _ in range(1 + v):
            x0 = U(qx + rng.normal(0, 0.03)); y0 = V(qy); L = rng.uniform(0.25, 0.55) * f * (1 + 0.5 * v) / hb * Hh; b0 = rng.uniform(16, 34) * f
            for k in range(16):
                t, t1 = k / 16, (k + 1) / 16; w0 = b0 * (1 - 0.5 * t); w1 = b0 * (1 - 0.5 * t1); dx = 4 * math.sin(t * 5)
                d.polygon([(x0 + dx - w0 / 2, y0 + L * t), (x0 + dx + w0 / 2, y0 + L * t), (x0 + dx + w1 / 2, y0 + L * t1), (x0 + dx - w1 / 2, y0 + L * t1)],
                          fill=(48, 36, 28, int((120 + 30 * v) * (1 - t) ** 1.2)))
    lay = lay.filter(ImageFilter.GaussianBlur(6))
    if st >= 2:                                                                    # Aufbruch: Brandspur + Hebelspuren an der Schlossseite
        b = Image.new("RGBA", (W, Hh), (0, 0, 0, 0)); db = ImageDraw.Draw(b)
        for _ in range(30):
            cx, cy = U(bw - rng.uniform(0.0, 0.18)), V(rng.uniform(0.75, 1.35)); rr = rng.uniform(20, 70)
            db.ellipse((cx - rr * 0.7, cy - rr, cx + rr * 0.7, cy + rr), fill=(20, 16, 14, int(rng.uniform(30, 70))))
        for _ in range(14):                                                          # Anlauffarben (Hitze) blau-violett am Rand
            cx, cy = U(bw - rng.uniform(0.15, 0.3)), V(rng.uniform(0.8, 1.3)); rr = rng.uniform(15, 40)
            db.ellipse((cx - rr, cy - rr, cx + rr, cy + rr), fill=(70, 62, 96, int(rng.uniform(20, 45))))
        b = b.filter(ImageFilter.GaussianBlur(14)); lay = Image.alpha_composite(lay, b)
        dh = ImageDraw.Draw(lay)
        for _ in range(9):                                                           # Hebelspuren: blanke Kerben mit dunklem Rand
            y = V(rng.uniform(0.6, 1.5)); x = U(bw - 0.005); L = rng.uniform(30, 70); a = rng.uniform(-0.3, 0.3)
            p0, p1 = (x, y), (x - L * math.cos(a), y + L * math.sin(a))
            dh.line([p0, p1], fill=(30, 24, 20, 200), width=5); dh.line([p0, p1], fill=(168, 160, 150, 220), width=2)
    img = Image.alpha_composite(img, lay).convert("RGB")
    la = np.asarray(lay, np.float32)[..., 3] / 255
    hoehe = hp * 0.06 - (fuge + rand) * 0.8 + wolke * 0.2
    gy, gx = np.gradient(hoehe * 3.0)
    nrm = np.dstack([-gx, gy, np.ones_like(gx)]); nrm /= np.linalg.norm(nrm, axis=2, keepdims=True)
    nm = Image.fromarray(((nrm * 0.5 + 0.5) * 255).astype(np.uint8)).resize((512, 1024))
    rough = np.clip(0.55 + 0.12 * (wolke - 0.5) + 0.2 * np.clip(rw, 0, 1) + 0.15 * dreck - 0.12 * hand + 0.1 * la, 0, 1)
    metal = np.clip(0.55 - 0.35 * np.clip(rw, 0, 1) - 0.3 * dreck, 0, 1)
    orm = Image.fromarray(np.dstack([np.full((Hh, W), 255, np.uint8), (rough * 255).astype(np.uint8), (metal * 255).astype(np.uint8)])).resize((256, 512))
    m = Mat("ls_tresor_blatt_%d" % st, "x", custom=(jp(img), jp(nm), jp(orm)), metal=1.0, rough=1.0, uv=1.0)
    m.noatlas = True; _C[key] = m
    return m


def mats(st):
    v = min(st, 2)
    rost = dict(rost_von="rusty_metal_02", rost=0.12 + 0.12 * v, rost_fein=2, rost_ton=0.5, rost_farbe=(0.32, 0.22, 0.17))
    return dict(
        rahmen=PH.mat("ls_stahl_anthrazit", 1.0, name="ls_tresor_rahmen_%d" % v, n=512, tint=(104, 88, 74), metal=0.55, dunkel=0.85, rough_add=0.15, **rost),
        feld=PH.mat("rusty_metal_02", 0.8, name="ls_tresor_feld_%d" % v, n=512, tint=(100, 86, 72), grau=0.6, metal=0.5, dunkel=0.9, rough_add=0.1),
        messing=PH.farbe("ls_tresor_messing_%d" % v, ((176, 138, 64), (150, 118, 62), (132, 104, 58))[v], rough=0.35 + 0.12 * v, metal=1.0),
        band=PH.mat("metal_plate_02", 1.0, name="ls_tresor_band_%d" % v, n=256, tint=(130, 108, 70), grau=0.4, metal=0.7, rough_add=0.15,
                    rost_von="rusty_metal_02", rost=0.35 + 0.15 * v, rost_fein=2, rost_ton=0.55),
        niet=PH.farbe("ls_tresor_niet_%d" % v, (70 - 6 * v, 60 - 6 * v, 52 - 4 * v), rough=0.55, metal=0.6),
        dunkel=PH.farbe("ls_tresor_schauloch", (14, 12, 12), rough=0.3),
        blank=PH.farbe("ls_tresor_bruch", (150, 146, 140), rough=0.35, metal=1.0),
        gummi=PH.farbe("ls_tresor_dichtung", (20, 20, 20), rough=0.85))


def torus_z(M, mat, c, R, r, n=48, m=12):
    """Handradkranz als Torus um die z-Achse (Normalen aussen)."""
    P = [[(c[0] + (R + r * math.cos(v)) * math.cos(u), c[1] + (R + r * math.cos(v)) * math.sin(u), c[2] + r * math.sin(v))
          for u in np.linspace(0, 2 * math.pi, n + 1)] for v in np.linspace(0, 2 * math.pi, m + 1)]
    UV = [[(u * R, v * r) for u in np.linspace(0, 2 * math.pi, n + 1)] for v in np.linspace(0, 2 * math.pi, m + 1)]
    M.gitter(mat, P, UV)


def handrad(M, m, cx, cy, z, verbogen=0.0):
    zr = z + 0.06
    torus_z(M, m["messing"], (cx, cy, zr), RR, 0.016)
    for k in range(4):                                                             # 4 Speichen als X
        a = math.pi / 4 + k * math.pi / 2
        e = (cx + (RR - 0.005) * math.cos(a), cy + (RR - 0.005) * math.sin(a), zr + (verbogen if k == 0 else 0.0))
        M.tube(m["messing"], (cx, cy, zr), e, 0.011, segs=10, col=False)
    M.tube(m["messing"], (cx, cy, z), (cx, cy, zr + 0.015), 0.035, segs=16, caps=True, col=False)      # Nabe
    M.tube(m["messing"], (cx, cy, zr + 0.015), (cx, cy, zr + 0.024), 0.022, segs=16, caps=True, col=False)


def blatt(m, st, rng):
    """Fluegel lokal: x = 0 Band (links), +bw Schlossseite, z = 0 Blattmitte."""
    B = Mesh(); bw = 1.0 - 2 * ZB - 0.008; y0, y1 = 0.012, H - ZB - 0.006; hb = y1 - y0; zv = FT / 2
    mb = blattbild(st, bw, hb)
    B.box(m["rahmen"], 0.0, bw, y0, y1, -FT / 2, FT / 2 - 0.0005, ch=0.008, col=False)      # Blattkoerper (Kanten, Rueckseite)
    P_ = [[(x, y, zv) for x in (0.0, bw)] for y in (y0, y1)]; UV_ = [[(x / bw, 1 - (y - y0) / hb) for x in (0.0, bw)] for y in (y0, y1)]
    B.gitter(mb, P_, UV_, hint=np.array([0, 0, 1.0]))
    fe = 0.065                                                                      # erhabenes Innenfeld 1,2 cm mit Nietreihen
    B.box(m["feld"], fe, bw - fe, y0 + fe, y1 - fe, zv, zv + 0.002, ch=0.0, col=False) if False else None
    for (a, b_, c, e) in ((fe - 0.012, bw - fe + 0.012, y0 + fe - 0.012, y0 + fe), (fe - 0.012, bw - fe + 0.012, y1 - fe, y1 - fe + 0.012),
                          (fe - 0.012, fe, y0 + fe, y1 - fe), (bw - fe, bw - fe + 0.012, y0 + fe, y1 - fe)):
        B.box(m["feld"], a, b_, c, e, zv, zv + 0.012, ch=0.003, col=False)            # Leiste um das Feld
    for x in np.arange(fe - 0.006, bw - fe + 0.01, 0.075):
        for y in (y0 + fe - 0.006, y1 - fe + 0.006): A.kalotte(B, m["niet"], x, y, zv + 0.012, 0.0075, 1)
    for y in np.arange(y0 + fe + 0.07, y1 - fe - 0.03, 0.075):
        for x in (fe - 0.006, bw - fe + 0.006): A.kalotte(B, m["niet"], x, y, zv + 0.012, 0.0075, 1)
    cx = bw / 2 + RX
    if st < 3: handrad(B, m, cx, RY, zv, verbogen=0.03 if st == 2 else 0.0)
    else:                                                                            # Rad abgerissen: Nabenstumpf mit Bruchflaeche
        B.tube(m["messing"], (cx, RY, zv), (cx, RY, zv + 0.03), 0.035, segs=16, caps=True, col=False)
        B.tube(m["blank"], (cx, RY, zv + 0.03), (cx, RY, zv + 0.032), 0.03, segs=16, caps=True, col=False)
    # Schauloch / Zahlenscheibe oben: Messingring + dunkles Glas
    torus_z(B, m["messing"], (bw / 2, 1.55, zv + 0.012), 0.042, 0.009, n=32, m=8)
    B.tube(m["dunkel"], (bw / 2, 1.55, zv), (bw / 2, 1.55, zv + 0.008), 0.04, segs=20, caps=True, col=False)
    # Riegelbolzen rechts (Messing, ragen ueber die Schlosskante, eingefahren sichtbar als Koepfe)
    for y in (0.45, 0.95, 1.5):
        kn = st == 3 and y > 0.9
        e = (bw - 0.03 + (0.03 if kn else 0.0), y + (0.02 if kn else 0.0), zv + 0.03)
        B.tube(m["messing"], (bw - 0.11, y, zv + 0.03), e, 0.016, segs=12, caps=True, col=False)
        B.box(m["rahmen"], bw - 0.13, bw - 0.09, y - 0.035, y + 0.035, zv, zv + 0.03, ch=0.004, col=False)
    # Bandlappen auf dem Blatt (links)
    for y in (0.35, 1.55):
        if st == 3 and y > 1:                                                        # oberer Lappen abgerissen: Stumpf + blanker Rand
            B.box(m["band"], 0.0, 0.06, y - 0.07, y + 0.07, zv, zv + 0.014, ch=0.003, col=False)
            B.box(m["blank"], 0.058, 0.064, y - 0.07, y + 0.07, zv, zv + 0.014, ch=0.0, col=False)
            continue
        B.box(m["band"], 0.0, 0.22, y - 0.075, y + 0.075, zv, zv + 0.014, ch=0.004, col=False)
        for x in (0.06, 0.12, 0.18):
            for yy in (y - 0.045, y + 0.045): A.kalotte(B, m["niet"], x, yy, zv + 0.014, 0.008, 1)
    B.cols.append(("box", (0.0, bw, y0, y1, -FT / 2, FT / 2)))
    return B, bw


def rahmen(M, m, zf, st):
    zv, zh = zf + ZT / 2, zf - ZT / 2
    for x0, x1 in ((-0.5, -0.5 + ZB), (0.5 - ZB, 0.5)):
        M.box(m["rahmen"], x0, x1, 0.0, H, zh, zv, ch=0.012)
    M.box(m["rahmen"], -0.5 + ZB, 0.5 - ZB, H - ZB, H, zh, zv, ch=0.012)
    M.box(m["rahmen"], -0.5 + ZB, 0.5 - ZB, 0.0, 0.012, zh, zv, ch=0.003)                     # Schwelle
    M.box(m["gummi"], -0.5 + ZB, 0.5 - ZB, H - ZB - 0.006, H - ZB, zf - FT / 2 - 0.02, zf - FT / 2, ch=0.0, col=False)
    for sz in (1, -1):
        z = zv if sz > 0 else zh
        for x in (-0.5 + ZB / 2, 0.5 - ZB / 2):
            for y in np.arange(0.08, H - 0.04, 0.1): A.kalotte(M, m["niet"], x, y, z, 0.0085, sz)
        for x in np.arange(-0.4, 0.41, 0.1): A.kalotte(M, m["niet"], x, H - ZB / 2, z, 0.0085, sz)
    xb = -0.5 + ZB                                                                   # Bandrollen links (aussen auf dem Rahmen)
    for y in (0.35, 1.55):
        if st == 3 and y > 1:
            M.tube(m["band"], (xb - 0.02, y - 0.09, zv + 0.03), (xb - 0.016, y - 0.02, zv + 0.034), 0.026, segs=14, caps=True, col=False)
            M.tube(m["blank"], (xb - 0.016, y - 0.02, zv + 0.034), (xb - 0.015, y - 0.015, zv + 0.035), 0.024, segs=14, caps=True, col=False)
            continue
        M.tube(m["band"], (xb - 0.02, y - 0.1, zv + 0.03), (xb - 0.02, y + 0.1, zv + 0.03), 0.026, segs=14, caps=True, col=False)
        M.box(m["band"], -0.5 + 0.006, xb - 0.03, y - 0.09, y + 0.09, zv, zv + 0.008, ch=0.002, col=False)


def baue(lage, zust, out, grund=False):
    zf = LAGEN[lage]; st = ST[zust]
    nm = ID if grund else "%s_%s%s" % (ID, lage, "" if zust == "heil" else "_" + zust)
    rng = np.random.default_rng(zlib.crc32(repr(("p90", lage, zust)).encode()))
    m = mats(st); M = Mesh(); rahmen(M, m, zf, st)
    B, bw = blatt(m, st, rng)
    xb = -0.5 + ZB + 0.004; zfl = zf
    sg = 1 if lage != "hinten" else -1
    extras = dict(block_masse=[1, 2, 1], lage=lage, zustand=zust, variante="tresor", bauart="tresortuer_1x2", remaster_von_alt=True,
                  alt_masse_m=[1.0, 2.0, 0.6], oeffnung_licht=[round(bw - 0.01, 3), round(H - ZB - 0.02, 3)], band="links",
                  aufschlag="vorn" if sg > 0 else "hinten", braucht_strom=st < 3, verbrauch_w=15 if st < 3 else 0, strom_fallback="keiner",
                  textur_quelle=TQ, quellen=["Poly Haven CC0 rusty_metal_02, metal_plate_02; CC0 ls_stahl_anthrazit (aus alten GLBs)"])
    if st == 3:       # Schlossseite aufgesprengt: Blatt 18 Grad offen, abgesackt, Rad am Boden in der Zelle
        mk = ({}, 0)
        a = math.radians(-rng.uniform(1.5, 2.5)); R = np.array([[math.cos(a), -math.sin(a), 0], [math.sin(a), math.cos(a), 0], [0, 0, 1.0]])
        yaw = -sg * math.radians(rng.uniform(15, 20)); Ry = np.array([[math.cos(yaw), 0, math.sin(yaw)], [0, 1, 0], [-math.sin(yaw), 0, math.cos(yaw)]])
        B.xform(mk, Ry @ R, (xb, -0.006, zfl))
        P46.merge(M, B)
        W = Mesh(); handrad(W, m, 0.0, 0.0, 0.0)                                      # Rad liegt flach am Boden, leicht schief
        tilt = math.radians(-84); Rx = np.array([[1, 0, 0], [0, math.cos(tilt), -math.sin(tilt)], [0, math.sin(tilt), math.cos(tilt)]])
        W.xform(({}, 0), Rx, (0.22, 0.025, zf - sg * 0.12 if abs(zf) > 0.1 else 0.28))
        P46.merge(M, W)
        M.einpassen((-0.5, 0.0, -0.5), (0.5, 2.0, 0.5), rand=0.01)
        os.environ["LS_COLNAME"] = "-colonly"
        r = write_glb(os.path.join(out, nm + ".glb"), nm, M, extras=dict(extras, funktion="statisch", clips=[],
                      zustand_info="Schlossseite aufgesprengt, Blatt offen verkantet, Handrad liegt am Boden, oberer Bandlappen abgerissen"))
        os.environ["LS_COLNAME"] = "-col"; return r
    os.environ["LS_COLNAME"] = "-col"
    T = 2.2; ks = [0.0, 0.25, 0.5, 0.75, 1.0]
    ang = [-sg * math.radians(95) * (1 - math.cos(math.pi * k)) / 2 for k in ks]
    q = [(0.0, math.sin(a / 2), 0.0, math.cos(a / 2)) for a in ang]
    anims = [dict(name="open", kanaele=[dict(node="blatt", path="rotation", values=q)], times=[k * T for k in ks]),
             dict(name="close", kanaele=[dict(node="blatt", path="rotation", values=q[::-1])], times=[k * T for k in ks])]
    return write_glb(os.path.join(out, nm + ".glb"), nm, M, parts={"blatt": B}, part_t={"blatt": [xb, 0.0, zfl]}, anims=anims,
                     extras=dict(extras, funktion="animiert", clips=["open", "close"], ruhelage="zu", dauer_s=T, oeffnet="drehen"))


if __name__ == "__main__":
    os.makedirs(OUT, exist_ok=True)
    for l in _arg(2, list(LAGEN)):
        for z in _arg(3, ZUSTAENDE):
            r = baue(l, z, OUT); print(r["name"], r["dreiecke"], flush=True)
    r = baue("mitte", "heil", OUT, grund=True); print(r["name"], r["dreiecke"])
