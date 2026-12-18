"""P77 Remaster alte JVA-Sicherheitstuer 1x2 (alte IDs ls_block_jva_sicherheitstuer_1x2[_mitte|_vorn|_hinten]), Block-Bauer 2, 18.12.;
Lord 16.12. 17:36 "alte Bloecke behalten, nur AAA auf 10"; Skill ls-block-remaster; Master v19 Kap. 04c/04d.
Vorlage alt_referenz/ls_block_jva_sicherheitstuer_1x2_mitte.jpg (Merkmale: block_katalog/tore_bb2/MERKMALE_jva_sicherheitstuer.md):
  cremebeige lackiertes Stahlblatt mit dunkelroten Rostsprenkeln in Gruppen, waagerechte Paneelfuge ~0,55 m; dunkle anthrazit Zarge
  mit Schrauben; kleines Sichtfenster oben mittig mit senkrechten Gitterstaeben (verzinkter Rahmen); gelbes Schild "SCHLEUSE 2" oben
  auf der Bandseite; Essensklappe (graugruene Platte mit Griffleiste) in Brusthoehe; grosser Schlosskasten mit Hebel/Riegel auf der
  Schlossseite (links), senkrechte Zugstange darueber; 3 schwere Bandbloecke rechts; Gegensprechanlage mit Lochgitter an der rechten
  Zarge oben.
Texturen: mat_rahmen_* (Original Fab/unbelegt) -> Blatt eigenes Lackbild auf CC0 blue_metal_plate-Feinkorn (Ton aus Altbild gemessen),
  Zarge cc0:ls_stahl_anthrazit (aus alten GLBs), Beschlaege cc0:metal_plate_02 graugruen, Fensterrahmen cc0:stahl_verzinkt_rostadern.
Funktion: animiert (Band rechts, Clips open/close, Ruhelage zu), braucht_strom (elektrischer Riegel 20 W, ohne Strom zu = strom_fallback keiner).
Zustaende: heil (benutzt: Griffschmutz, Sprenkel), verwittert (mehr Rost, Laeufer von Baendern/Klappe, Lackabplatzer an Kanten,
  Schmutzsaum), beschaedigt (Dellen mit Lackabplatzern, Klappe verbogen offen), zerstoert (oberes Band ausgerissen, Blatt abgesackt und
  verkantet in der Zelle, Fensterglas raus, Staebe verbogen) - alles bleibt in der Zelle (Lord 16.12. 14:07).
IDs: Grundform <id>, alte Lagen <id>_<lage> (heil), neue Zustands-IDs <id>_<lage>_<zustand>.
Aufruf: python p77_jva_sicherheitstuer_alt.py <ausgabe> [lagen] [zustaende]"""
import os, sys, math, json, zlib, io
import numpy as np
import phmat as PH
import p44_bunker_alt as A
import p46_stahltuer_alt as P46
from glbbau import Mesh, Mat, write_glb
from PIL import Image, ImageDraw, ImageFilter, ImageFont

OUT = sys.argv[1] if len(sys.argv) > 1 else "/tmp/p77"
def _arg(i, alle): return sys.argv[i].split(",") if len(sys.argv) > i and sys.argv[i] else alle
ID = "ls_block_jva_sicherheitstuer_1x2"
LAGEN = {"mitte": 0.0, "vorn": 0.38, "hinten": -0.38}
ZUSTAENDE = ["heil", "verwittert", "beschaedigt", "zerstoert"]
ST = {"heil": 0, "verwittert": 1, "beschaedigt": 2, "zerstoert": 3}
ZB, ZT, FT, H = 0.07, 0.20, 0.06, 2.0
FONT = "/usr/share/fonts/truetype/dejavu/DejaVuSans-Bold.ttf"
TQ = ("fab-angeglichen:blue_metal_plate (Original mat_rahmen_* unbelegt; Blatt eigenes Lackbild cremebeige mit Rostsprenkeln, Ton aus Altbild), "
      "cc0:ls_stahl_anthrazit (Zarge), cc0:metal_plate_02 (Beschlaege), cc0:stahl_verzinkt_rostadern (Fensterrahmen)")
_C = {}


def jp(im, q=88):
    b = io.BytesIO(); im.convert("RGB").save(b, "JPEG", quality=q); return b.getvalue()


def blattbild(st, bw, hb, dl, seite):
    """Lackbild des Blatts (UV 0..1 ueber die Blattflaeche, x0 = Bandseite): cremebeige, Wolken, Feinkorn aus blue_metal_plate,
    dunkelrote Rostsprenkel in Gruppen (Dichte wechselt), Paneelfuge bei 0,55 m, Griffschmutz an Schloss/Klappe, je Zustand mehr."""
    key = ("bb", st, seite, len(dl), round(bw, 3))
    if key in _C: return _C[key]
    W, Hh = 1024, 2048; rng = np.random.default_rng(zlib.crc32(repr(key).encode()))
    def r(cy, cx, mode=Image.BICUBIC):
        return np.asarray(Image.fromarray((rng.random((cy, cx)) * 255).astype(np.uint8)).resize((W, Hh), mode), np.float32) / 255
    xs = np.arange(W)[None, :] / W * bw; ys = (1 - np.arange(Hh)[:, None] / Hh) * hb      # Meter: x ab Band, y ab Blattunterkante
    v = min(st, 2)
    base = np.array(((172, 160, 132), (162, 148, 120), (158, 144, 116))[v], np.float32)   # Altbild gemessen (warm, schmutzig), Pruefstelle 18.12.
    wolke = 0.5 * r(14, 7) + 0.3 * r(60, 30) + 0.2 * r(240, 120)
    korn = np.asarray(Image.open(os.path.join(PH.ROOT, "blue_metal_plate_diff_2k.jpg")).convert("L").resize((W, Hh)), np.float32)
    hp = korn - np.asarray(Image.fromarray(korn.astype(np.uint8)).filter(ImageFilter.GaussianBlur(6)), np.float32); hp /= max(hp.std(), 1e-3)
    col = base[None, None] * (1 + (wolke - 0.5) * 0.22 + hp * 0.025)[..., None]
    schleier = np.clip(r(12, 6) * 0.65 + r(48, 24) * 0.35 - (0.5 - 0.07 * v), 0, 1) * (1.6 + 0.5 * v)   # Schmutzschleier in Wolken
    col = col * (1 - np.clip(schleier, 0, 1)[..., None] * 0.32) + np.array((104, 90, 66), np.float32) * np.clip(schleier, 0, 1)[..., None] * 0.32
    # Griff- und Handschmutz um Schloss (Schlossseite x ~ bw-0,15, y 1,0) und Klappe, Schmutzsaum unten
    hand = np.exp(-(((xs - (bw - 0.15)) / 0.14) ** 2 + ((ys - 1.05) / 0.28) ** 2)) * (0.5 + 0.5 * r(40, 20))
    hand += 0.6 * np.exp(-(((xs - bw * 0.5) / 0.16) ** 2 + ((ys - 1.0) / 0.1) ** 2)) * r(60, 30)
    unten = np.clip((0.35 - ys) / 0.35, 0, 1) ** 1.6 * (0.55 + 0.45 * r(20, 40)) * (0.5 + 0.25 * v)
    dreck = np.clip(hand * (0.28 + 0.1 * v) + unten, 0, 1)
    col = col * (1 - dreck[..., None] * 0.5) + np.array((96, 86, 66), np.float32) * dreck[..., None] * 0.5
    # Paneelfuge 0,55 m: dunkle Linie, darunter heller Lichtsaum; senkrechte Randfelder 4 cm (gekantetes Blech)
    fuge = np.exp(-((ys - 0.55) / 0.0025) ** 2); saum = np.exp(-((ys - 0.545) / 0.004) ** 2)
    col = col * (1 - 0.55 * fuge[..., None]) * (1 + 0.08 * saum[..., None])
    rand = np.exp(-np.minimum(np.minimum(xs, bw - xs), np.minimum(ys, hb - ys)) / 0.012)
    # Rostsprenkel: Gruppen (Dichtefeld), Groesse 1-7 px, dunkelrot-braun; ab verwittert mehr + Abplatzer mit grauer Grundierung
    dicht = np.clip(r(10, 5) * 0.6 + r(40, 20) * 0.4 - (0.48 - 0.06 * v), 0, 1) * 2.2 + rand * 0.6
    lay = Image.new("RGBA", (W, Hh), (0, 0, 0, 0)); d = ImageDraw.Draw(lay)
    dichte_img = np.clip(dicht, 0, 1)
    n = int((4300, 7500, 8500)[v] * (1 if seite == "vorn" else 0.6))
    px = rng.integers(0, W, n * 3); py = rng.integers(0, Hh, n * 3)
    keep = rng.random(n * 3) < dichte_img[py, px]
    for x, y in list(zip(px[keep], py[keep]))[:n]:
        s = rng.choice([1, 1, 1.5, 2, 2, 3, 4, 6], p=[0.3, 0.2, 0.15, 0.13, 0.08, 0.08, 0.04, 0.02]) * (1 + 0.15 * v)
        c = (int(rng.uniform(104, 128)), int(rng.uniform(60, 76)), int(rng.uniform(40, 52)), int(rng.uniform(110, 200)))   # rostbraun, weich (Pruefstelle: nie blutrot)
        if s <= 1.5: d.point((x, y), fill=c); d.point((x + 1, y), fill=c)
        else:
            pts = [(x + s * math.cos(a) * rng.uniform(0.6, 1.3), y + s * 1.15 * math.sin(a) * rng.uniform(0.6, 1.3)) for a in np.linspace(0, 2 * math.pi, 7)[:-1]]
            d.polygon(pts, fill=c)
            if s > 3 and rng.random() < 0.5:                                       # kurzer Laeufer unter groesseren Punkten
                d.line([(x, y + s), (x + rng.normal(0, 1), y + s + rng.uniform(6, 22) * (1 + v))], fill=c[:3] + (110,), width=max(1, int(s / 2)))
    if v:                                                                           # Lackabplatzer an Kanten + Laeufer von Baendern/Klappe
        for _ in range(26 * v):
            kx = rng.choice([rng.uniform(0, 0.03), bw - rng.uniform(0, 0.03), rng.uniform(0, bw)]); ky = rng.uniform(0.05, hb - 0.05)
            if rng.random() < 0.3: ky = rng.choice([rng.uniform(0, 0.04), hb - rng.uniform(0, 0.04)])
            cx, cy = kx / bw * W, (1 - ky / hb) * Hh; rr = rng.uniform(4, 14) * (1 + 0.4 * (v - 1))
            pts = [(cx + rr * rng.uniform(0.4, 1.4) * math.cos(a), cy + rr * rng.uniform(0.4, 1.4) * math.sin(a)) for a in np.linspace(0, 2 * math.pi, 10)[:-1]]
            d.polygon(pts, fill=(150, 150, 142, 230)); d.polygon([(cx + (p[0] - cx) * 0.55, cy + (p[1] - cy) * 0.55) for p in pts], fill=(104, 58, 38, 235))
        for bx, by in [(0.03, 0.32), (0.03, 1.0), (0.03, 1.68), (bw * 0.5, 0.94), (bw - 0.14, 0.9)]:
            for _ in range(1 + v):
                x0 = (bx + rng.uniform(-0.02, 0.02)) / bw * W; y0 = (1 - by / hb) * Hh; L = rng.uniform(0.1, 0.3) * (1 + 0.5 * (v - 1)) / hb * Hh
                for k in range(14):
                    t = k / 14; t1 = (k + 1) / 14
                    d.line([(x0 + 2 * math.sin(t * 7), y0 + L * t), (x0 + 2 * math.sin(t1 * 7), y0 + L * t1)], fill=(100, 62, 42, int(170 * (1 - t))), width=max(1, int(7 * (1 - t) + 1)))
    for (t, teile, wk, cx, cy) in dl:                                               # Dellen: Lack am Rand abgeplatzt, Rost im Grund
        u, vv = cx / bw * W, (1 - cy / hb) * Hh
        for k in range(24):
            a = k / 24 * 2 * math.pi + rng.uniform(-0.1, 0.1); rr = rng.uniform(0.07, 0.12) / bw * W
            x, y = u + rr * math.cos(a), vv + rr * 1.2 * math.sin(a); s = rng.uniform(3, 9)
            d.polygon([(x + s * math.cos(b) * rng.uniform(0.5, 1.3), y + s * math.sin(b) * rng.uniform(0.5, 1.3)) for b in np.linspace(0, 6.28, 7)[:-1]], fill=(148, 148, 140, 220))
            d.ellipse((x - s * 0.4, y - s * 0.4, x + s * 0.4, y + s * 0.4), fill=(100, 56, 36, 220))
    lay = lay.filter(ImageFilter.GaussianBlur(1.1))
    rw = np.clip(dichte_img * r(80, 40) * 1.6 - (0.55 - 0.12 * v), 0, 1) * (0.35 + 0.2 * v)              # weiche Rostwolken unter den Sprenkelgruppen
    col = col * (1 - rw[..., None]) + np.array((116, 72, 48), np.float32) * rw[..., None]
    img = Image.alpha_composite(Image.fromarray(np.clip(col, 0, 255).astype(np.uint8)).convert("RGBA"), lay).convert("RGB")
    la = np.asarray(lay, np.float32)[..., 3] / 255
    hoehe = hp * 0.04 + la * 0.6 - fuge * 0.8 + wolke * 0.2
    gy, gx = np.gradient(hoehe * 3.0)
    nrm = np.dstack([-gx, gy, np.ones_like(gx)]); nrm /= np.linalg.norm(nrm, axis=2, keepdims=True)
    nm = Image.fromarray(((nrm * 0.5 + 0.5) * 255).astype(np.uint8)).resize((512, 1024))
    rough = np.clip(0.48 + 0.1 * (wolke - 0.5) + 0.25 * la + 0.2 * dreck - 0.08 * hand, 0, 1)
    orm = Image.fromarray(np.dstack([np.full((Hh, W), 255, np.uint8), (rough * 255).astype(np.uint8), np.zeros((Hh, W), np.uint8)])).resize((256, 512))
    m = Mat("ls_jva_blatt_%s_%d_%d" % (seite, st, len(dl)), "x", custom=(jp(img), jp(nm), jp(orm)), metal=1.0, rough=1.0, uv=1.0)
    m.noatlas = True; _C[key] = m
    return m


def schild_mat(st):
    key = ("schild", min(st, 1))
    if key in _C: return _C[key]
    W, Hh = 600, 210; v = min(st, 1); rng = np.random.default_rng(7 + v)
    im = Image.new("RGB", (W, Hh), ((226, 192, 48), (206, 184, 96))[v]); d = ImageDraw.Draw(im)
    d.rectangle((6, 6, W - 7, Hh - 7), outline=(24, 22, 18), width=6)
    f = ImageFont.truetype(FONT, 92); d.text((W / 2, Hh / 2 + 4), "SCHLEUSE 2", font=f, fill=(24, 22, 18), anchor="mm")
    a = np.asarray(im, np.float32)
    n = np.asarray(Image.fromarray((rng.random((20, 60)) * 255).astype(np.uint8)).resize((W, Hh), Image.BICUBIC), np.float32) / 255
    yy = np.linspace(0, 1, Hh)[:, None]
    a *= (1 - (0.12 + 0.1 * v) * np.clip(yy - 0.5, 0, 1) * 2 * n)[..., None]
    lay = Image.new("RGBA", (W, Hh), (0, 0, 0, 0)); dl = ImageDraw.Draw(lay)
    for _ in range(40 + 40 * v):
        x, y = rng.uniform(0, W), rng.uniform(0, Hh); L = rng.uniform(8, 40); w = rng.uniform(-0.5, 0.5)
        dl.line([(x, y), (x + L * math.cos(w), y + L * math.sin(w))], fill=(235, 230, 214, int(rng.uniform(50, 130))), width=1)
    img = Image.alpha_composite(Image.fromarray(np.clip(a, 0, 255).astype(np.uint8)).convert("RGBA"), lay).convert("RGB").transpose(Image.FLIP_LEFT_RIGHT)   # Blatt wird gespiegelt
    m = Mat("ls_jva_schild_%d" % v, "x", custom=(jp(img, 90), jp(Image.new("RGB", (8, 8), (128, 128, 255))), jp(Image.new("RGB", (8, 8), (255, 120, 0)))), metal=1.0, rough=1.0, uv=1.0)
    m.fit = True; m.noatlas = True; _C[key] = m
    return m


def mats(st):
    v = st > 0
    return dict(
        zarge=PH.mat("ls_stahl_anthrazit", 1.0, name="ls_jva_zarge_%d" % min(st, 1), n=512, metal=0.7, ausschnitt=(0.2, 0.2, 0.8, 0.8),
                     rough_add=0.15, **(dict(rost_von="rusty_metal_02", rost=0.25, rost_fein=2, rost_ton=0.5, rost_farbe=(0.32, 0.22, 0.17)) if v else {})),
        beschlag=PH.mat("metal_plate_02", 1.0, name="ls_jva_beschlag2_%d" % min(st, 1), n=512, tint=(84, 84, 70), grau=0.5, metal=0.25, rough_add=0.25,   # Altbild 77/77/68 braeunlich-oliv
                        **(dict(rost_von="rusty_metal_02", rost=0.3, rost_fein=2, rost_ton=0.5, rost_farbe=(0.32, 0.22, 0.17)) if v else {})),
        zink=PH.mat("stahl_verzinkt_rostadern", 1.0, name="ls_jva_zink", tint=(150, 152, 150), n=512, metal=1.0),
        band=PH.mat("metal_plate_02", 1.0, name="ls_jva_band_%d" % min(st, 1), n=256, tint=(110, 114, 112), grau=0.5, metal=0.6,
                    **(dict(rost_von="rusty_metal_02", rost=0.35, rost_fein=2, rost_ton=0.5, rost_farbe=(0.32, 0.22, 0.17)) if v else {})),
        niet=PH.farbe("ls_jva_schraube", (58, 60, 62), rough=0.55, metal=0.6),
        gummi=PH.farbe("ls_jva_dichtung", (22, 22, 22), rough=0.85),
        glas=PH.farbe("ls_jva_glas", (34, 40, 42), rough=0.15, metal=0.0),
        schwarz=PH.farbe("ls_jva_schlitz", (16, 16, 16), rough=0.8),
        sprech=PH.farbe("ls_jva_sprech_%d" % min(st, 1), ((172, 172, 166), (150, 146, 132))[min(st, 1)], rough=0.6, metal=0.2),
        knopf=PH.farbe("ls_jva_knopf", (120, 30, 26), rough=0.4),
        schild=schild_mat(st))


def spiegeln(B):
    """Spiegelt ein Teilnetz an x = 0 (Band rechts statt links), Dreiecke umgedreht, Huellquader gespiegelt."""
    for d in B.prims.values():
        d["P"] = [(-p[0], p[1], p[2]) for p in d["P"]]; d["N"] = [(-n[0], n[1], n[2]) for n in d["N"]]
        I = d["I"]
        for k in range(0, len(I), 3): I[k + 1], I[k + 2] = I[k + 2], I[k + 1]
    B.cols[:] = [("box", (-c[1][1], -c[1][0]) + tuple(c[1][2:])) for c in B.cols]


def blatt(m, st, rng):
    """Fluegel lokal wie p46 (x = 0 Band, +bw Schlossseite, z = 0 Blattmitte); danach gespiegelt (Band rechts wie alt)."""
    B = Mesh(); bw = 1.0 - 2 * ZB - 0.008; y0, y1 = 0.012, H - ZB - 0.006; hb = y1 - y0; zv = FT / 2
    zust = ZUSTAENDE[st]
    dl = P46.dellen_liste(zust, rng, bw) if st >= 2 else []
    dl = [(tf, [(a, b, rx * 1.6, ry * 1.6, g) for (a, b, rx, ry, g) in tl], wk, cx, cy) for (tf, tl, wk, cx, cy) in dl]   # Pruefstelle: Dellen groesser/flacher
    dl = [(t, teile, wk, cx, cy - y0) for (t, teile, wk, cx, cy) in dl if not (1.3 < cy < 1.85 and abs(cx - bw / 2) < 0.18)]   # nicht ins Fenster
    fx0, fx1, fy0, fy1 = bw / 2 - 0.075, bw / 2 + 0.075, 1.42, 1.76                      # Sichtfenster
    # Kern (Kanten + Rueckseite), Vorderseite als Raster mit Dellen und Fensterausschnitt
    zk = FT / 2 - 0.036                                                                   # Kern duenner: Dellen bis 3,5 cm bleiben sichtbar
    for (a, b, c, d) in ((0.004, bw, y0, y0 + 0.015), (0.004, bw, y1 - 0.015, y1), (0.004, 0.019, y0, y1), (bw - 0.015, bw, y0, y1)):
        B.box(m["zarge"], a, b, c, d, -FT / 2 + 0.001, FT / 2 - 0.001, ch=0.0, col=False)   # Randkasten schliesst die Kanten (kein Kern: Knick biegt Raster, Kern bliebe eben -> schwarze Flecken)
    mv = blattbild(st, bw, hb, dl, "vorn")
    nu, nv = 44, 96
    xs_ = np.linspace(0.004, bw, nu); ys_ = np.linspace(y0, y1, nv)
    def dz(x, y):
        z = max(-0.032, P46.delle_z(x, y - y0, dl)) if dl else 0.0       # nie hinter den Kern
        if st == 3: z += 0.04 * math.exp(-((x / 0.11) ** 2 + ((y - 1.68) / 0.14) ** 2))   # Blech am ausgerissenen oberen Band aufgebogen
        return z
    # Raster in Streifen um das Fenster: unten, oben, links, rechts
    def feld(xa, xb, ya, yb, nx, ny):
        P_ = []; UV_ = []
        for yy in np.linspace(ya, yb, ny):
            rp = []; ru = []
            for xx in np.linspace(xa, xb, nx):
                rp.append((xx, yy, zv + dz(xx, yy))); ru.append(((xx - 0.004) / (bw - 0.004), 1 - (yy - y0) / hb))
            P_.append(rp); UV_.append(ru)
        B.gitter(mv, P_, UV_, hint=np.array([0, 0, 1.0]))
    feld(0.004, bw, y0, fy0, 40, 70); feld(0.004, bw, fy1, y1, 40, 10)
    feld(0.004, fx0, fy0, fy1, 18, 12); feld(fx1, bw, fy0, fy1, 18, 12)
    mr = blattbild(st, bw, hb, [], "hinten")                                               # Rueckseite eigenes (ruhigeres) Bild
    for (xa, xb_, ya, yb) in ((0.004, bw, y0, fy0), (0.004, bw, fy1, y1), (0.004, fx0, fy0, fy1), (fx1, bw, fy0, fy1)):
        gx_ = np.linspace(xa, xb_, max(2, int((xb_ - xa) / 0.08))); gy_ = np.linspace(ya, yb, max(2, int((yb - ya) / 0.08)))
        P_ = [[(xx, yy, -FT / 2 - 0.0005) for xx in gx_] for yy in gy_]
        UV_ = [[(1 - (xx - 0.004) / (bw - 0.004), 1 - (yy - y0) / hb) for xx in gx_] for yy in gy_]
        B.gitter(mr, P_, UV_, hint=np.array([0, 0, -1.0]))
    # Fenster: Laibung, verzinkter Rahmen beidseitig, Glas, senkrechte Staebe
    for (a, b, c, d) in ((fx0, fx1, fy0 - 0.002, fy0), (fx0, fx1, fy1, fy1 + 0.002), (fx0 - 0.002, fx0, fy0, fy1), (fx1, fx1 + 0.002, fy0, fy1)):
        B.box(m["zarge"], a, b, c, d, -FT / 2, FT / 2, ch=0.0, col=False)
    for sz in (1, -1):
        for (a, b, c, d) in ((fx0 - 0.03, fx1 + 0.03, fy0 - 0.03, fy0), (fx0 - 0.03, fx1 + 0.03, fy1, fy1 + 0.03), (fx0 - 0.03, fx0, fy0, fy1), (fx1, fx1 + 0.03, fy0, fy1)):
            B.box(m["zink"], a, b, c, d, sz * zv, sz * (zv + 0.01), ch=0.003, col=False)
    if st < 3: B.box(m["glas"], fx0, fx1, fy0, fy1, -0.005, 0.005, ch=0.0, col=False)
    for k in range(4):
        x = fx0 + (k + 0.5) * (fx1 - fx0) / 4
        if st == 3 and k in (1, 2):                                                         # zerstoert: zwei Staebe verbogen
            bz = 0.025 * (1 if k == 1 else 0.6)
            pts = [(x + 0.01 * math.sin(t * 3.1), fy0 + t * (fy1 - fy0), zv + 0.006 + bz * math.sin(t * math.pi)) for t in np.linspace(0, 1, 7)]
            for a, b in zip(pts[:-1], pts[1:]): B.tube(m["zink"], a, b, 0.0075, segs=8, col=False)
        else:
            B.tube(m["zink"], (x, fy0 - 0.005, zv + 0.008), (x, fy1 + 0.005, zv + 0.008), 0.0075, segs=8, caps=True, col=False)
    # Schild "SCHLEUSE 2" oben auf der Bandseite
    B.box(m["schild"], 0.09, 0.31, 1.82, 1.895, zv + 0.001, zv + 0.003, ch=0.0, col=False)
    for x in (0.1, 0.3): A.kalotte(B, m["niet"], x, 1.858, zv + 0.003, 0.004, 1)
    # Essensklappe (graugruen, Scharnier unten, Griffleiste oben)
    kx0, kx1, ky0, ky1 = bw * 0.5 - 0.14, bw * 0.5 + 0.12, 0.93, 1.07
    if st == 2:                                                                            # beschaedigt: Klappe verbogen, halb offen
        mk = B.mark()
        B.box(m["beschlag"], kx0, kx1, 0.0, ky1 - ky0, 0.0, 0.008, ch=0.002, col=False)
        B.box(m["beschlag"], kx0 + 0.04, kx1 - 0.04, ky1 - ky0 - 0.03, ky1 - ky0 - 0.015, 0.008, 0.022, ch=0.003, col=False)
        w = math.radians(38); R = np.array([[1, 0, 0], [0, math.cos(w), -math.sin(w)], [0, math.sin(w), math.cos(w)]])
        B.xform(mk, R, (0, ky0, zv + 0.002 + dz(bw / 2, ky0)))
        B.box(m["schwarz"], kx0 + 0.01, kx1 - 0.01, ky0 + 0.01, ky1 - 0.01, zv - 0.001, zv + 0.0005, ch=0.0, col=False)
    else:
        z0 = zv + dz(bw / 2, 1.0)
        B.box(m["beschlag"], kx0, kx1, ky0, ky1, z0, z0 + 0.008, ch=0.002, col=False)
        B.box(m["beschlag"], kx0 + 0.04, kx1 - 0.04, ky1 - 0.03, ky1 - 0.015, z0 + 0.008, z0 + 0.022, ch=0.003, col=False)
        B.box(m["schwarz"], kx0 + 0.045, kx1 - 0.045, ky1 - 0.028, ky1 - 0.017, z0 + 0.0215, z0 + 0.0222, ch=0.0, col=False)
        for x in (kx0 + 0.015, kx1 - 0.015):
            for y in (ky0 + 0.015, ky1 - 0.015): A.kalotte(B, m["niet"], x, y, z0 + 0.008, 0.004, 1)
    B.tube(m["band"], (kx0 + 0.02, ky0 - 0.004, zv + 0.006), (kx1 - 0.02, ky0 - 0.004, zv + 0.006), 0.006, segs=8, caps=True, col=False)
    # Schlosskasten mit Hebel und Riegel (Schlossseite), Knauf darunter, Zugstange darueber
    lx0, lx1, ly0, ly1 = bw - 0.19, bw - 0.06, 0.88, 1.12
    for sz in (1, -1):
        z0 = sz * (zv + (dz(bw - 0.12, 1.0) if sz > 0 else 0.0))
        B.box(m["beschlag"], lx0, lx1, ly0, ly1, min(z0, z0 + sz * 0.035), max(z0, z0 + sz * 0.035), ch=0.005, col=False)
        for x in (lx0 + 0.015, lx1 - 0.015):
            for y in (ly0 + 0.015, ly1 - 0.015): A.kalotte(B, m["niet"], x, y, z0 + sz * 0.035, 0.005, sz)
        B.tube(m["band"], (bw - 0.12, 1.06, z0 + sz * 0.035), (bw - 0.12, 1.06, z0 + sz * 0.065), 0.012, segs=10, caps=True, col=False)
        B.tube(m["band"], (bw - 0.12, 1.06, z0 + sz * 0.065), (bw - 0.27, 1.045, z0 + sz * 0.07), 0.011, segs=10, caps=True, col=False)      # Hebel zur Bandseite
        B.tube(m["schwarz"], (bw - 0.12, 0.94, z0 + sz * 0.035), (bw - 0.12, 0.94, z0 + sz * 0.038), 0.008, segs=8, caps=True, col=False)   # Schliesszylinder
        B.tube(m["band"], (bw - 0.12, 0.8, z0), (bw - 0.12, 0.8, z0 + sz * 0.04), 0.02, segs=12, caps=True, col=False)                      # Knauf
    B.box(m["band"], bw - 0.06, bw + 0.002, 1.0, 1.03, zv - 0.004, zv + 0.022, ch=0.003, col=False)                                          # Riegel zur Zarge
    for y in (1.2, 1.55):                                                                                                                  # Zugstange
        B.tube(m["zink"], (bw - 0.1, y, zv), (bw - 0.1, y, zv + 0.045), 0.008, segs=8, caps=True, col=False)
    B.tube(m["zink"], (bw - 0.1, 1.17, zv + 0.045), (bw - 0.1, 1.58, zv + 0.045), 0.011, segs=10, caps=True, col=False)
    # schwere Bandbloecke auf dem Blatt (Bandseite)
    for y in (0.3, 1.0, 1.68):
        for sz in (1, -1):
            if st == 3 and y > 1.5:                                                        # ausgerissen: Bandlappen verbogen vom Blatt abstehend
                mk = B.mark(); B.box(m["band"], 0.0, 0.07, -0.06, 0.06, *((0.0, 0.012) if sz > 0 else (-0.012, 0.0)), ch=0.002, col=False)
                w = sz * math.radians(32); R = np.array([[math.cos(w), 0, math.sin(w)], [0, 1, 0], [-math.sin(w), 0, math.cos(w)]])
                B.xform(mk, R, (0.075, y - 0.01, sz * (zv + (0.03 if sz > 0 else 0.0))))
                continue
            for yy in (y - 0.055, y, y + 0.055): A.kalotte(B, m["niet"], 0.045, yy, sz * (zv + 0.014), 0.005, sz)
    if st >= 2: P46.knick(B, bw, 0.03 if st == 2 else 0.06, rng)
    B.cols.append(("box", (0.0, bw, y0, y1, -FT / 2, FT / 2)))
    return B, bw


def zarge(M, m, zf, st):
    zv, zh = zf + ZT / 2, zf - ZT / 2
    for x0, x1 in ((-0.5, -0.5 + ZB), (0.5 - ZB, 0.5)):
        M.box(m["zarge"], x0, x1, 0.0, H, zh, zv, ch=0.006)
    M.box(m["zarge"], -0.5 + ZB, 0.5 - ZB, H - ZB, H, zh, zv, ch=0.006)
    M.box(m["gummi"], -0.5 + ZB, 0.5 - ZB, H - ZB - 0.008, H - ZB, zf - FT / 2 - 0.012, zf - FT / 2, ch=0.0, col=False)   # Anschlagdichtung hinter dem Blatt
    for x in (-0.5 + ZB, 0.5 - ZB - 0.008): M.box(m["gummi"], x, x + 0.008, 0.02, H - ZB, zf - FT / 2 - 0.012, zf - FT / 2, ch=0.0, col=False)
    M.box(m["band"], -0.5 + ZB, 0.5 - ZB, 0.0, 0.012, zh + 0.02, zv - 0.02, ch=0.002)                          # Stahlschwelle
    for sz in (1, -1):                                                                                          # Schrauben auf der Zarge
        z = zv if sz > 0 else zh
        for x in (-0.5 + ZB / 2, 0.5 - ZB / 2):
            for y in np.arange(0.15, H - 0.05, 0.3): A.kalotte(M, m["niet"], x, y, z, 0.0055, sz)
        for x in np.arange(-0.35, 0.36, 0.35): A.kalotte(M, m["niet"], x, H - ZB / 2, z, 0.0055, sz)
    # Bandrollen an der rechten Zarge (Bandachse)
    xb = 0.5 - ZB - 0.004
    for y in (0.3, 1.0, 1.68):
        if st == 3 and y > 1.5:                                                           # Bandrolle oben abgerissen: Stumpf schraeg, Lasche verbogen
            M.tube(m["band"], (xb + 0.004, y - 0.085, zf + FT / 2 + 0.02), (xb + 0.012, y - 0.01, zf + FT / 2 + 0.045), 0.019, segs=12, caps=True, col=False)
            continue
        M.tube(m["band"], (xb + 0.004, y - 0.085, zf + FT / 2 + 0.02), (xb + 0.004, y + 0.085, zf + FT / 2 + 0.02), 0.019, segs=12, caps=True, col=False)
        M.box(m["band"], xb + 0.008, 0.5 - 0.008, y - 0.07, y + 0.07, zv, zv + 0.006, ch=0.002, col=False)
    # Gegensprechanlage mit Lochgitter an der rechten Zarge oben (vorn)
    sx0, sx1, sy0, sy1 = 0.5 - ZB + 0.006, 0.5 - 0.006, 1.5, 1.82
    M.box(m["sprech"], sx0, sx1, sy0, sy1, zv, zv + 0.018, ch=0.004, col=False)
    for k in range(7): M.box(m["schwarz"], sx0 + 0.012, sx1 - 0.012, sy1 - 0.035 - k * 0.016, sy1 - 0.029 - k * 0.016, zv + 0.0178, zv + 0.0186, ch=0.0, col=False)
    M.tube(m["knopf"], ((sx0 + sx1) / 2, sy0 + 0.045, zv + 0.018), ((sx0 + sx1) / 2, sy0 + 0.045, zv + 0.024), 0.009, segs=10, caps=True, col=False)
    for y in (sy0 + 0.012, sy1 - 0.012): A.kalotte(M, m["niet"], (sx0 + sx1) / 2, y, zv + 0.018, 0.003, 1)
    M.tube(m["gummi"], ((sx0 + sx1) / 2, sy1, zv + 0.008), ((sx0 + sx1) / 2, H - 0.01, zv + 0.008), 0.004, segs=6, caps=True, col=False)   # Kabel nach oben


def baue(lage, zust, out, grund=False):
    zf = LAGEN[lage]; st = ST[zust]
    nm = ID if grund else "%s_%s%s" % (ID, lage, "" if zust == "heil" else "_" + zust)
    rng = np.random.default_rng(zlib.crc32(repr(("p77", lage, zust)).encode()))
    m = mats(st); M = Mesh(); zarge(M, m, zf, st)
    B, bw = blatt(m, st, rng); spiegeln(B)
    xb = 0.5 - ZB - 0.004
    zfl = zf
    sg = -1 if lage != "hinten" else 1        # Aufschlag zur Zellmitte bzw. zur freien Seite (gespiegelt: negativer Winkel = -z)
    extras = dict(block_masse=[1, 2, 1], lage=lage, zustand=zust, variante="jva", bauart="sicherheitstuer_1x2", remaster_von_alt=True,
                  alt_masse_m=[1.0, 2.0, 0.24], oeffnung_licht=[round(bw - 0.01, 3), round(H - ZB - 0.02, 3)], band="rechts",
                  aufschlag="vorn" if sg > 0 else "hinten", braucht_strom=st < 3, verbrauch_w=20 if st < 3 else 0, strom_fallback="keiner",
                  textur_quelle=TQ, quellen=["Poly Haven CC0 blue_metal_plate, metal_plate_02, rusty_metal_02; CC0 ls_stahl_anthrazit, stahl_verzinkt_rostadern (aus alten GLBs)"])
    if st == 3:       # oberes Band ausgerissen: Blatt kippt um das untere Band, haengt verkantet in der Zarge
        mk = ({}, 0)
        a = math.radians(rng.uniform(1.5, 2.5)); R = np.array([[math.cos(a), -math.sin(a), 0], [math.sin(a), math.cos(a), 0], [0, 0, 1.0]])
        yaw = sg * math.radians(rng.uniform(12, 18)); Ry = np.array([[math.cos(yaw), 0, math.sin(yaw)], [0, 1, 0], [-math.sin(yaw), 0, math.cos(yaw)]])
        B.xform(mk, Ry @ R, (xb, -0.012, zfl))
        P46.merge(M, B); M.einpassen((-0.5, 0.0, -0.5), (0.5, 2.0, 0.5), rand=0.01)
        os.environ["LS_COLNAME"] = "-colonly"
        return write_glb(os.path.join(out, nm + ".glb"), nm, M, extras=dict(extras, funktion="statisch", clips=[],
                         zustand_info="oberes Band ausgerissen, Blatt abgesackt und verkantet, Fensterglas raus, Staebe verbogen"))
    os.environ["LS_COLNAME"] = "-col"
    T = 1.4; ks = [0.0, 0.25, 0.5, 0.75, 1.0]
    ang = [sg * math.radians(100) * (1 - math.cos(math.pi * k)) / 2 for k in ks]
    q = [(0.0, math.sin(a / 2), 0.0, math.cos(a / 2)) for a in ang]
    anims = [dict(name="open", kanaele=[dict(node="blatt", path="rotation", values=q)], times=[k * T for k in ks]),
             dict(name="close", kanaele=[dict(node="blatt", path="rotation", values=q[::-1])], times=[k * T for k in ks])]
    return write_glb(os.path.join(out, nm + ".glb"), nm, M, parts={"blatt": B}, part_t={"blatt": [xb, 0.0, zfl]}, anims=anims,
                     extras=dict(extras, funktion="animiert", clips=["open", "close"], ruhelage="zu", dauer_s=T, oeffnet="drehen"))


if __name__ == "__main__":
    os.makedirs(OUT, exist_ok=True); log = []
    for l in _arg(2, list(LAGEN)):
        for z in _arg(3, ZUSTAENDE):
            r = baue(l, z, OUT); log.append(r); print(r["name"], r["dreiecke"], round(r["bytes"] / 1e6, 2), "MB", flush=True)
    log.append(baue("mitte", "heil", OUT, grund=True)); print(ID)
    json.dump(log, open(os.path.join(OUT, "p77_log.json"), "w"), indent=1)
