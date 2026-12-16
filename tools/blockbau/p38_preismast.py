"""P38 (Block-Bauer 3): Preismast / Preisstele fuer Tankstellen (Fehlliste TK-01, Plan 01 Landtank, Master v19 S23 Tankstelle:
Landtank 24h mit Diesel 1,64 / Super E10 1,71 / Propan 0,89; weitere Dorftankstellen mit Lore-Namen aus Lore 2.7).
Referenz (Hersteller-Datenblaetter Preisanzeigen/Pylone, z. B. pwm "Totem", "Ministar", "Column"; Fotos deutscher freier
Tankstellen): Aluminium-Rahmenprofile, lackierte Seitenverkleidung in Markenfarbe, Logo-Kasten oben, darunter 3 Sortenzeilen
mit Sortenfeld links und Prisma-Ziffern (weiss, schwarze Zahl, letzte Ziffer klein "9/10"), Revisionsklappe unten, Betonsockel.
Masse: Pylon 0,96 x 5,0 x 0,34 m, Rohrmast Ø 168 mm mit Schildkasten, Zweibein 2 Zellen x 6 m, Stele 0,9 x 2,8 m, Betonstele.
Tauschbare Texturen: Materialien "schild_logo", "schild_preis", "schild_info" (Albedo + Normal je Feld, UV 0..1 je Feld),
Bilder fuer alle Lore-Namen werden mit erzeugt (<aus>/tausch/). Licht: Marker ls_light je Logo-Kasten (Spiel schaltet mit Strom).
Aufruf: blender-python p38_preismast.py -- <aus> <texordner>"""
import bpy, bmesh, sys, os, json, math, zlib
import numpy as np
from mathutils import Vector
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import p32_werkbank as W
from PIL import Image, ImageDraw, ImageFont, ImageFilter

FONT_B = "/usr/share/fonts/truetype/liberation/LiberationSans-Bold.ttf"
FONT_R = "/usr/share/fonts/truetype/liberation/LiberationSans-Regular.ttf"
PX_M = 640   # Texturdichte Schildflaechen (px je m)
TAUSCH = os.path.join(W.AUS, "tausch"); os.makedirs(TAUSCH, exist_ok=True)

W.RAL.update({"verkehrsblau": (0.05, 0.22, 0.45), "verkehrsrot": (0.66, 0.10, 0.10), "reinorange": (0.85, 0.36, 0.06),
              "weinrot": (0.42, 0.10, 0.13), "wasserblau": (0.05, 0.40, 0.45), "signalweiss": (0.92, 0.92, 0.89),
              "weissaluminium": (0.64, 0.65, 0.64), "graualuminium": (0.50, 0.50, 0.49)})

# Lore 2.7: Landtank 24h (Lore-Preise) + generische Namen "aus dem Spiel"; Markenfarben frei (Lord 15.12.), nur Lursch gruen.
MARKEN = {
    "landtank": ("LANDTANK", "24h", "verkehrsblau", (0.98, 0.78, 0.10), ("1,64", "1,71", "0,89")),
    "freie_tankstelle": ("FREIE", "TANKSTELLE", "verkehrsrot", (0.97, 0.96, 0.93), ("1,63", "1,72", "0,88")),
    "tank_und_rast": ("TANK & RAST", "", "reinorange", (0.14, 0.15, 0.16), ("1,66", "1,73", "0,91")),
    "tankstelle_am_feld": ("TANKSTELLE", "AM FELD", "weinrot", (0.95, 0.90, 0.78), ("1,62", "1,69", "0,87")),
    "strassentank": ("STRASSEN", "TANK", "wasserblau", (0.97, 0.96, 0.93), ("1,65", "1,70", "0,90")),
    "tankstelle_nord": ("TANKSTELLE", "NORD", "verkehrsblau", (0.97, 0.96, 0.93), ("1,64", "1,72", "0,89")),
    "tankhof_sued": ("TANKHOF", "SÜD", "anthrazit", (0.98, 0.78, 0.10), ("1,66", "1,71", "0,90")),
    "roadhouse_tank": ("ROADHOUSE", "TANK", "weinrot", (0.98, 0.78, 0.10), ("1,67", "1,74", "0,92")),
    "kraftstoff_und_shop": ("KRAFTSTOFF", "& SHOP", "verkehrsrot", (0.97, 0.96, 0.93), ("1,63", "1,70", "0,88")),
}
SORTEN = (("DIESEL", (0.10, 0.10, 0.10), (0.98, 0.80, 0.12)), ("SUPER E10", (0.90, 0.90, 0.88), (0.10, 0.10, 0.10)),
          ("PROPAN", (0.10, 0.30, 0.60), (0.97, 0.97, 0.95)))


# ---------------------------------------------------------------- Texturen
def _scan(gr):
    g = np.asarray(Image.open(f"{W.TEX}/rusty_metal_02/rough.jpg").convert("L").resize(gr), np.float32) / 255
    return (g - g.mean()) / (g.std() + 1e-6)


def _normal(h, staerke):
    """Hoehe (0..1, Zeile 0 = oben) -> Normalkarte OpenGL (Gruen = oben)."""
    hp = np.pad(h, 1, mode="edge")
    dx = (hp[1:-1, 2:] - hp[1:-1, :-2]) / 2; dy_auf = (hp[:-2, 1:-1] - hp[2:, 1:-1]) / 2
    n = np.dstack([-dx * staerke, -dy_auf * staerke, np.ones_like(h)])
    n /= np.linalg.norm(n, axis=2, keepdims=True)
    return Image.fromarray(((n * 0.5 + 0.5) * 255).astype(np.uint8))


ZUSTAND = ["heil"]   # wird je Lauf gesetzt (heil/verwittert/beschaedigt/zerstoert)
# Staerke je Zustand: (Ausbleichen, Schmutz, Laeufer, Risse, fehlende Ziffern, Bruchloecher)
ALTER = {"heil": (0.06, 0.05, 0, 0, 0, 0), "verwittert": (0.20, 0.16, 14, 0, 0, 0),
         "beschaedigt": (0.28, 0.24, 20, 5, 1, 1), "zerstoert": (0.38, 0.34, 26, 12, 4, 4)}


def _riss(d, dh, rng, x, y, laenge, B, H, breite=2):
    """Bruchlinie im Acryl: geknickter Polygonzug, hell (Weissbruch) mit dunkler Kante, in der Hoehe als Kerbe."""
    pts = [(x, y)]; w = rng.uniform(0, 2 * math.pi)
    for _ in range(int(rng.integers(4, 9))):
        w += rng.normal(0, 0.55); l = laenge / 6
        x = min(max(x + math.cos(w) * l, 0), B - 1); y = min(max(y + math.sin(w) * l, 0), H - 1); pts.append((x, y))
    d.line(pts, fill=(40, 40, 42), width=breite + 2); d.line(pts, fill=(205, 205, 198), width=breite)
    dh.line(pts, fill=20, width=breite + 2)
    return pts


def _loch(d, dh, rng, cx, cy, r, B, H):
    """Ausgebrochenes Stueck: gezackter Rand, dahinter dunkler Kasten mit Leuchtstoffroehre, Rissstern drumherum."""
    n = int(rng.integers(9, 15)); pts = []
    for k in range(n):
        w = 2 * math.pi * k / n + rng.normal(0, 0.18); rr = r * rng.uniform(0.45, 1.15)
        pts.append((cx + math.cos(w) * rr, cy + math.sin(w) * rr * rng.uniform(0.7, 1.2)))
    d.polygon(pts, fill=(14, 14, 15)); dh.polygon(pts, fill=0)
    ry = cy + rng.uniform(-0.3, 0.3) * r   # Roehre im Kasten (matt, aus)
    d.line([(cx - r * 0.9, ry), (cx + r * 0.9, ry)], fill=(92, 92, 88), width=max(3, int(r * 0.14)))
    d.polygon(pts, outline=(170, 170, 162)); dh.polygon(pts, outline=40)
    for _ in range(int(rng.integers(3, 7))):
        w = rng.uniform(0, 2 * math.pi)
        _riss(d, dh, rng, cx + math.cos(w) * r * 0.9, cy + math.sin(w) * r * 0.9, r * rng.uniform(1.2, 2.6), B, H, 1)


def _einschuss(d, dh, rng, cx, cy, r):
    """Blechschild: Einschussloch mit aufgeworfenem blankem Rand und abgeplatzter Folie drumherum."""
    rf = r * rng.uniform(2.2, 3.4); pts = []
    for k in range(12):
        w = 2 * math.pi * k / 12; rr = rf * rng.uniform(0.6, 1.1); pts.append((cx + math.cos(w) * rr, cy + math.sin(w) * rr))
    d.polygon(pts, fill=(176, 178, 176)); dh.polygon(pts, fill=70)                              # Folie ab, Alu blank
    d.ellipse([cx - r * 1.35, cy - r * 1.35, cx + r * 1.35, cy + r * 1.35], fill=(210, 212, 210)); dh.ellipse([cx - r * 1.35, cy - r * 1.35, cx + r * 1.35, cy + r * 1.35], fill=200)
    d.ellipse([cx - r, cy - r, cx + r, cy + r], fill=(10, 10, 10)); dh.ellipse([cx - r, cy - r, cx + r, cy + r], fill=0)


def _altern(im, hm, kacheln, seed, blech=False):
    """Zustandsbild: Ausbleichen + Vergilben, Regenlaeufer von oben, Schmutz unten, Risse, fehlende Prisma-Ziffern, Bruchloecher."""
    fade, schm, laeufer, risse, fehl, loecher = ALTER[ZUSTAND[0]]
    rng = np.random.default_rng(seed)
    a = np.asarray(im, np.float32) / 255; hh, ww = a.shape[:2]
    g = _scan((ww, hh))
    lum = a.mean(axis=2, keepdims=True)
    a = a * (1 - fade) + (lum * 0.55 + np.array([0.80, 0.77, 0.68]) * 0.45) * fade          # UV: entsaettigt, vergilbt
    unten = np.linspace(0, 1, hh, dtype=np.float32)[:, None, None] ** 2.5
    a = a * (1 - schm * (0.35 + 0.65 * unten) * np.clip(1 + 0.6 * g[..., None], 0.2, 2))
    if laeufer:   # Laeufer: duenne dunkle Bahnen von der Oberkante (Abdeckprofil) nach unten, auslaufend
        m = np.zeros((hh, ww), np.float32)
        for _ in range(laeufer):
            x = int(rng.integers(0, ww)); bw = int(rng.integers(2, 7)); ln = int(hh * rng.uniform(0.15, 0.7))
            prof = np.linspace(1, 0, ln, dtype=np.float32) ** 1.5 * rng.uniform(0.3, 0.8)
            m[:ln, x:x + bw] = np.maximum(m[:ln, x:x + bw], prof[:, None])
        m = np.asarray(Image.fromarray((m * 255).astype(np.uint8)).filter(ImageFilter.GaussianBlur(2)), np.float32) / 255
        a = a * (1 - 0.35 * m[..., None] * np.array([1.0, 1.05, 1.15]))
    im = Image.fromarray((np.clip(a, 0, 1) * 255).astype(np.uint8)); d = ImageDraw.Draw(im); dh = ImageDraw.Draw(hm)
    for (x0, y0, x1, y1) in [kacheln[i] for i in rng.choice(len(kacheln), min(fehl, len(kacheln)), replace=False)] if kacheln else []:
        d.rectangle([x0, y0, x1, y1], fill=(22, 22, 23)); dh.rectangle([x0, y0, x1, y1], fill=0)          # Prisma-Ziffer fehlt
        d.line([x0, (y0 + y1) / 2, x1, (y0 + y1) / 2], fill=(70, 70, 68), width=3)                        # Achse sichtbar
    if blech:   # Alu-/Emailleschild: keine Acrylrisse, sondern Kratzer + Einschuesse + Folienabplatzer
        for _ in range(risse):
            x, y = rng.uniform(0, ww), rng.uniform(0, hh); w = rng.uniform(0, math.pi); l = min(ww, hh) * rng.uniform(0.1, 0.4)
            d.line([(x, y), (x + math.cos(w) * l, y + math.sin(w) * l)], fill=(190, 192, 190), width=2); dh.line([(x, y), (x + math.cos(w) * l, y + math.sin(w) * l)], fill=50, width=2)
        for _ in range(loecher * 2):
            _einschuss(d, dh, rng, rng.uniform(0.1, 0.9) * ww, rng.uniform(0.1, 0.9) * hh, min(ww, hh) * rng.uniform(0.012, 0.022))
        return im
    for _ in range(risse):
        _riss(d, dh, rng, rng.uniform(0, ww), rng.uniform(0, hh), min(ww, hh) * rng.uniform(0.25, 0.7), ww, hh)
    for _ in range(loecher):
        _loch(d, dh, rng, rng.uniform(0.15, 0.85) * ww, rng.uniform(0.15, 0.85) * hh, min(ww, hh) * rng.uniform(0.08, 0.20), ww, hh)
    return im


def _fertig(alb, hoehe, name, staerke=6.0, schmutz=0.05, kacheln=None):
    """Gebrauchsspuren eines intakten Schilds: leichte Ausbleichung + Schmutzschleier unten (Scan), Normal aus Hoehe."""
    if ZUSTAND[0] != "heil":
        alb = _altern(alb, hoehe, kacheln, zlib.crc32((name + ZUSTAND[0]).encode()), blech=name.startswith("hinweis_"))
        name = f"{name}_{ZUSTAND[0]}"
    a = np.asarray(alb, np.float32) / 255
    hh, ww = a.shape[:2]
    g = _scan((ww, hh))
    lum = a.mean(axis=2, keepdims=True)
    a = a * (1 - 0.06) + lum * 0.06                                       # UV-Ausbleichung
    unten = np.linspace(0, 1, hh, dtype=np.float32)[:, None, None] ** 3
    a = a * (1 - schmutz * (0.6 + 0.4 * unten) * (1 + 0.5 * g[..., None]))
    a = np.clip(a * (1 + 0.012 * g[..., None]), 0, 1)
    pa = os.path.join(TAUSCH, name + "_alb.png"); pn = os.path.join(TAUSCH, name + "_nor.png")
    Image.fromarray((a * 255).astype(np.uint8)).save(pa)
    h = np.asarray(hoehe.filter(ImageFilter.GaussianBlur(1.2)), np.float32) / 255
    _normal(h, staerke).save(pn)
    return pa, pn


def _text(d, xy, txt, font, fill, anchor="mm", h=None, hw=1):
    d.text(xy, txt, font=font, fill=fill, anchor=anchor)
    if h is not None: h.text(xy, txt, font=font, fill=hw, anchor=anchor)


def _font_passend(txt, fpfad, max_b, max_h):
    gr = int(max_h)
    while gr > 8:
        f = ImageFont.truetype(fpfad, gr); l, t, r, b = f.getbbox(txt)
        if r - l <= max_b and b - t <= max_h: return f
        gr -= 2
    return ImageFont.truetype(fpfad, 8)


def logo_bild(marke, b_m, h_m):
    """Logo-Feld: Markenfarbe, Schriftzug erhaben (Folie/Acryl), Rand-Zierlinie."""
    zeile1, zeile2, farbe, schrift, _ = MARKEN[marke]
    B, H = int(b_m * PX_M), int(h_m * PX_M)
    bg = tuple(int(c * 255) for c in W.RAL[farbe]); fg = tuple(int(c * 255) for c in schrift)
    im = Image.new("RGB", (B, H), bg); hm = Image.new("L", (B, H), 90)
    d = ImageDraw.Draw(im); dh = ImageDraw.Draw(hm)
    r = int(0.035 * PX_M)
    d.rectangle([r, r, B - r, H - r], outline=fg, width=max(3, int(0.010 * PX_M))); dh.rectangle([r, r, B - r, H - r], outline=150, width=max(3, int(0.010 * PX_M)))
    if zeile2:
        f1 = _font_passend(zeile1, FONT_B, B * 0.86, H * 0.34); f2 = _font_passend(zeile2, FONT_B, B * 0.86, H * 0.30)
        _text(d, (B / 2, H * 0.40), zeile1, f1, fg, h=dh, hw=170); _text(d, (B / 2, H * 0.72), zeile2, f2, fg, h=dh, hw=170)
    else:
        f1 = _font_passend(zeile1, FONT_B, B * 0.86, H * 0.42)
        _text(d, (B / 2, H * 0.52), zeile1, f1, fg, h=dh, hw=170)
    return _fertig(im, hm, f"logo_{marke}_{B}x{H}")


def preis_bild(marke, b_m, h_m):
    """3 Sortenzeilen: Sortenfeld links (Farbe je Sorte), Prisma-Ziffernfelder weiss mit schwarzer Zahl, Zehntel-9 klein.
    Zeilen exakt H/3 (Geometrie setzt Alu-Trennleisten auf die Zeilengrenzen)."""
    preise = MARKEN[marke][4]
    B, H = int(b_m * PX_M), int(h_m * PX_M)
    im = Image.new("RGB", (B, H), (28, 30, 32)); hm = Image.new("L", (B, H), 60)
    d = ImageDraw.Draw(im); dh = ImageDraw.Draw(hm)
    zh = H / 3; rand = int(0.022 * PX_M); kacheln = []
    for i, ((sorte, sbg, sfg), preis) in enumerate(zip(SORTEN, preise)):
        y0 = i * zh + rand; y1 = (i + 1) * zh - rand
        xs = B * 0.38
        d.rectangle([rand, y0, xs - rand / 2, y1], fill=tuple(int(c * 255) for c in sbg)); dh.rectangle([rand, y0, xs - rand / 2, y1], fill=110)
        teile = sorte.split(" ")
        fs = min((_font_passend(t, FONT_B, xs - 3.5 * rand, (y1 - y0) * (0.30 if len(teile) > 1 else 0.40)) for t in teile), key=lambda f: f.size)
        for j, t in enumerate(teile):
            yy = (y0 + y1) / 2 + (j - (len(teile) - 1) / 2) * (y1 - y0) * 0.36
            _text(d, ((rand + xs) / 2, yy), t, fs, tuple(int(c * 255) for c in sfg), h=dh, hw=125)
        # Prisma-Ziffern: "1" "," "6" "4" + kleine "9"
        zeichen = [preis[0], preis[2], preis[3]]
        fb = (B - xs - 2 * rand) / 3.75
        x = xs + rand / 2
        for k, z in enumerate(zeichen):
            x0 = x + k * fb + (fb * 0.15 if k > 0 else 0); x1 = x0 + fb * 0.86
            d.rectangle([x0, y0, x1, y1], fill=(236, 235, 228)); dh.rectangle([x0, y0, x1, y1], fill=120); kacheln.append((x0, y0, x1, y1))
            d.line([x0, (y0 + y1) / 2, x1, (y0 + y1) / 2], fill=(180, 178, 170), width=2); dh.line([x0, (y0 + y1) / 2, x1, (y0 + y1) / 2], fill=100, width=3)   # Prisma-Kante
            fz = _font_passend("8", FONT_B, (x1 - x0) * 0.82, (y1 - y0) * 0.86)
            _text(d, ((x0 + x1) / 2, (y0 + y1) / 2 + 2), z, fz, (18, 18, 20))
            if k == 0:   # Komma
                fk = _font_passend(",", FONT_B, fb * 0.3, (y1 - y0) * 0.6)
                _text(d, (x1 + fb * 0.08, y1 - (y1 - y0) * 0.12), ",", fk, (236, 235, 228), anchor="ms")
        x0 = x + 3 * fb + fb * 0.15; x1 = B - rand
        d.rectangle([x0, y0, x1, y0 + (y1 - y0) * 0.55], fill=(236, 235, 228)); dh.rectangle([x0, y0, x1, y0 + (y1 - y0) * 0.55], fill=120)
        f9 = _font_passend("9", FONT_B, (x1 - x0) * 0.8, (y1 - y0) * 0.48)
        _text(d, ((x0 + x1) / 2, y0 + (y1 - y0) * 0.28), "9", f9, (18, 18, 20))
    return _fertig(im, hm, f"preis_{marke}_{B}x{H}", staerke=8.0, kacheln=kacheln)


def info_bild(marke, b_m, h_m):
    """Zusatzfeld (Zweibein): SHOP · WASCHANLAGE · 24h auf Weiss mit Markenstreifen."""
    farbe = MARKEN[marke][2]
    B, H = int(b_m * PX_M), int(h_m * PX_M)
    im = Image.new("RGB", (B, H), (234, 234, 228)); hm = Image.new("L", (B, H), 90)
    d = ImageDraw.Draw(im); dh = ImageDraw.Draw(hm)
    st = int(H * 0.16); d.rectangle([0, H - st, B, H], fill=tuple(int(c * 255) for c in W.RAL[farbe]))
    f = _font_passend("SHOP · WASCHANLAGE · GAS", FONT_B, B * 0.88, H * 0.38)
    _text(d, (B / 2, (H - st) / 2), "SHOP · WASCHANLAGE · GAS", f, (30, 30, 32), h=dh, hw=150)
    return _fertig(im, hm, f"info_{marke}_{B}x{H}")


def service_bild(marke, b_m, h_m):
    """Service-Piktogramme (2x2, weiss auf Markenfarbe, Folie): SHOP, BISTRO, WASCHEN, LUFT - nach Fotoreferenz Pylon-Unterteil."""
    farbe = tuple(int(c * 255) for c in W.RAL[MARKEN[marke][2]])
    B, H = int(b_m * PX_M), int(h_m * PX_M)
    im = Image.new("RGB", (B, H), farbe); hm = Image.new("L", (B, H), 90)
    d = ImageDraw.Draw(im); dh = ImageDraw.Draw(hm)
    ws = (244, 244, 240); tw, th = B / 2, H / 2
    for i, txt in enumerate(("SHOP", "BISTRO", "WASCHEN", "LUFT")):
        cx, cy = tw * (i % 2) + tw / 2, th * (i // 2) + th / 2
        s = min(tw, th) * 0.80; x0, y0 = cx - s / 2, cy - s / 2
        d.rounded_rectangle([x0, y0, x0 + s, y0 + s], radius=s * 0.10, outline=ws, width=max(2, int(s * 0.025)))
        dh.rounded_rectangle([x0, y0, x0 + s, y0 + s], radius=s * 0.10, outline=110, width=max(2, int(s * 0.025)))
        k = s / 100.0; lw = max(2, int(5 * k)); P = lambda x, y: (x0 + x * k, y0 + y * k)
        if i == 0:   # Einkaufswagen
            d.line([P(14, 22), P(26, 22), P(34, 56), P(76, 56), P(84, 30), P(29, 30)], fill=ws, width=lw, joint="curve")
            for x in (40, 70): d.ellipse([*P(x - 5, 61), *P(x + 5, 71)], fill=ws)
        elif i == 1:   # Tasse mit Dampf
            d.rectangle([*P(26, 34), *P(62, 66)], fill=ws); d.arc([*P(54, 40), *P(76, 58)], -90, 90, fill=ws, width=lw)
            for x in (34, 44, 54): d.arc([*P(x - 4, 12), *P(x + 4, 30)], 100, 260, fill=ws, width=max(2, lw // 2))
            d.rectangle([*P(20, 68), *P(70, 72)], fill=ws)
        elif i == 2:   # Auto + Tropfen
            d.rounded_rectangle([*P(14, 46), *P(86, 64)], radius=6 * k, fill=ws); d.polygon([P(28, 46), P(36, 34), P(64, 34), P(74, 46)], fill=ws)
            for x in (30, 70): d.ellipse([*P(x - 7, 58), *P(x + 7, 72)], fill=farbe, outline=ws, width=lw)
            for x, y in ((30, 14), (50, 10), (70, 14)): d.polygon([P(x, y), P(x - 4, y + 9), P(x + 4, y + 9)], fill=ws); d.ellipse([*P(x - 4, y + 5), *P(x + 4, y + 13)], fill=ws)
        else:   # Reifen + Manometer
            d.ellipse([*P(16, 16), *P(64, 64)], outline=ws, width=lw * 2); d.ellipse([*P(32, 32), *P(48, 48)], fill=ws)
            d.ellipse([*P(58, 14), *P(86, 42)], outline=ws, width=lw); d.line([P(72, 28), P(80, 20)], fill=ws, width=lw)
        f = _font_passend(txt, FONT_B, s * 0.92, s * 0.15)
        _text(d, (cx, y0 + s * 0.88), txt, f, ws, h=dh, hw=110)
    return _fertig(im, hm, f"service_{marke}_{B}x{H}")


def mat_schild(nm, pa, pn, rau=0.32):
    m = bpy.data.materials.get(nm)
    if m: return m
    m = bpy.data.materials.new(nm); m.use_nodes = True; N = m.node_tree.nodes; L = m.node_tree.links; b = N["Principled BSDF"]
    t = N.new("ShaderNodeTexImage"); t.image = W.bild(pa); L.new(t.outputs[0], b.inputs["Base Color"])
    n = N.new("ShaderNodeTexImage"); n.image = W.bild(pn, True); nm_ = N.new("ShaderNodeNormalMap"); L.new(n.outputs[0], nm_.inputs["Color"]); L.new(nm_.outputs[0], b.inputs["Normal"])
    b.inputs["Roughness"].default_value = rau; b.inputs["Metallic"].default_value = 0.0
    return m


def mat_beton():
    m = bpy.data.materials.get("beton_sicht")
    if m: return m
    m = bpy.data.materials.new("beton_sicht"); m.use_nodes = True; N = m.node_tree.nodes; L = m.node_tree.links; b = N["Principled BSDF"]
    t = N.new("ShaderNodeTexImage"); t.image = W.bild(f"{W.TEX}/concrete_wall_006/diff.jpg"); L.new(t.outputs[0], b.inputs["Base Color"])
    a = N.new("ShaderNodeTexImage"); a.image = W.bild(f"{W.TEX}/concrete_wall_006/arm.jpg", True); s = N.new("ShaderNodeSeparateColor"); L.new(a.outputs[0], s.inputs[0])
    L.new(s.outputs[1], b.inputs["Roughness"]); L.new(s.outputs[2], b.inputs["Metallic"])
    n = N.new("ShaderNodeTexImage"); n.image = W.bild(f"{W.TEX}/concrete_wall_006/nor.jpg", True); nm = N.new("ShaderNodeNormalMap"); L.new(n.outputs[0], nm.inputs["Color"]); L.new(nm.outputs[0], b.inputs["Normal"])
    return m


def mat_alu(nm="alu_eloxiert", farbe=(0.70, 0.71, 0.72), rau=0.38):
    """Eloxiertes Alu-Profil: Scan-Rauheit leicht, metallisch."""
    m = bpy.data.materials.get(nm)
    if m: return m
    m = bpy.data.materials.new(nm); m.use_nodes = True; N = m.node_tree.nodes; L = m.node_tree.links; b = N["Principled BSDF"]
    b.inputs["Base Color"].default_value = (*farbe, 1); b.inputs["Metallic"].default_value = 1.0
    a = N.new("ShaderNodeTexImage"); a.image = W.bild(f"{W.TEX}/rusty_metal_02/rough.jpg", True)
    mr = N.new("ShaderNodeMapRange"); mr.inputs[3].default_value = rau - 0.06; mr.inputs[4].default_value = rau + 0.06
    L.new(a.outputs[0], mr.inputs[0]); L.new(mr.outputs[0], b.inputs["Roughness"])
    return m


# ---------------------------------------------------------------- Geometrie
def feld(B, mat, x0, x1, z0, z1, y, seite, dicke=0.006):
    """Schildfeld (UV 0..1 auf der Sichtseite, Rueckseite des Feldes Randfarbe). seite -1 = vorn (-y), +1 = hinten."""
    yv = y if seite < 0 else y - dicke
    ob = B.box(mat, x0, x1, yv, yv + dicke, z0, z1, fase=0.0)
    me = ob.data; bm = bmesh.new(); bm.from_mesh(me); uv = bm.loops.layers.uv[0]
    for f in bm.faces:
        for l in f.loops:
            c = l.vert.co
            if f.normal.y * seite > 0.5:
                u = (c.x - x0) / (x1 - x0); u = u if seite < 0 else 1 - u
                l[uv].uv = (u, (c.z - z0) / (z1 - z0))
            else:
                l[uv].uv = (0.004, 0.996)
    bm.to_mesh(me); bm.free()
    return ob


def rahmen(B, mat, x0, x1, z0, z1, y, seite, br=0.022, vor=0.012):
    """Alu-Rahmenleisten um ein Feld, stehen vor die Sichtflaeche."""
    ya, yb = (y - vor, y + 0.004) if seite < 0 else (y - 0.004, y + vor)
    B.box(mat, x0 - br, x1 + br, ya, yb, z1, z1 + br, fase=0.003)
    B.box(mat, x0 - br, x1 + br, ya, yb, z0 - br, z0, fase=0.003)
    B.box(mat, x0 - br, x0, ya, yb, z0, z1, fase=0.003)
    B.box(mat, x1, x1 + br, ya, yb, z0, z1, fase=0.003)


def schildkasten(B, marke, x0, x1, y0, y1, zp0, zp1, zl1, lack, alu, info=None, licht=None):
    """Doppelseitiger Kasten: Preisfeld zp0..zp1 (3 Zeilen), Logo zp1+Steg..zl1; Seiten lackiert, Kanten Alu."""
    bw = x1 - x0 - 0.10; xf0, xf1 = x0 + 0.05, x1 - 0.05
    zl0 = zp1 + 0.06
    pa, pn = preis_bild(marke, bw, zp1 - zp0); mp = mat_schild("schild_preis", pa, pn)
    la, ln = logo_bild(marke, bw, zl1 - zl0); ml = mat_schild("schild_logo", la, ln, rau=0.28)
    for seite, y in ((-1, y0), (1, y1)):
        feld(B, mp, xf0, xf1, zp0, zp1, y, seite); rahmen(B, alu, xf0, xf1, zp0, zp1, y, seite)
        feld(B, ml, xf0, xf1, zl0, zl1, y, seite); rahmen(B, alu, xf0, xf1, zl0, zl1, y, seite)
        zh = (zp1 - zp0) / 3
        for k in (1, 2):   # Alu-Trennleisten auf den Zeilengrenzen
            z = zp0 + k * zh
            ya, yb = (y - 0.010, y + 0.004) if seite < 0 else (y - 0.004, y + 0.010)
            B.box(alu, xf0, xf1, ya, yb, z - 0.010, z + 0.010, fase=0.002)
        if info:
            zi0, zi1 = info
            ia, inn = info_bild(marke, bw, zi1 - zi0); mi = mat_schild("schild_info", ia, inn)
            feld(B, mi, xf0, xf1, zi0, zi1, y, seite); rahmen(B, alu, xf0, xf1, zi0, zi1, y, seite)
    # Korpus hinter den Feldern (Markenfarbe), Seitenwaende, Deckel/Boden Alu
    zb = info[0] if info else zp0
    B.box(lack, x0 + 0.004, x1 - 0.004, y0 + 0.006, y1 - 0.006, zb - 0.03, zl1 + 0.03, fase=0.004)
    for x in (x0, x1 - 0.03):
        B.box(alu, x, x + 0.03, y0 - 0.004, y1 + 0.004, zb - 0.045, zl1 + 0.045, fase=0.004)
    B.box(alu, x0 - 0.012, x1 + 0.012, y0 - 0.016, y1 + 0.016, zl1 + 0.045, zl1 + 0.085, fase=0.006)   # Abdeckprofil oben
    B.box(alu, x0, x1, y0 - 0.004, y1 + 0.004, zb - 0.075, zb - 0.045, fase=0.004)                      # Bodenprofil
    if licht is not None: licht.append(Vector(((x0 + x1) / 2, (y0 + y1) / 2, (zl0 + zl1) / 2)))


def sockel_beton(B, x0, x1, y0, y1, h=0.12):
    B.box(mat_beton(), x0, x1, y0, y1, 0.0, h, fase=0.012, uvm=0.5)


def anker(B, x, y, z, mat):
    for dx in (-1, 1):
        for dy in (-1, 1):
            bpy.ops.mesh.primitive_cylinder_add(vertices=6, radius=0.017, depth=0.022, location=(x + dx * 0.15, y + dy * 0.15, z + 0.011))
            o = bpy.context.object; o.data.materials.append(mat); B.obs.append(o)
            bpy.ops.mesh.primitive_cylinder_add(vertices=10, radius=0.008, depth=0.05, location=(x + dx * 0.15, y + dy * 0.15, z + 0.03))
            o = bpy.context.object; o.data.materials.append(mat); B.obs.append(o)


def revisionsklappe(B, lack, alu, x0, x1, z0, z1, y, seite):
    ya, yb = (y - 0.004, y) if seite < 0 else (y, y + 0.004)
    B.box(lack, x0, x1, ya, yb, z0, z1, fase=0.002)
    B.box(W.mat_einfach("fuge_dunkel", (0.02, 0.02, 0.02), 0.8, 0.0), x0 - 0.004, x1 + 0.004, (ya + yb) / 2 - 0.0015, (ya + yb) / 2 + 0.0015, z0 - 0.004, z1 + 0.004, fase=0.0)
    xs = x1 - 0.06; zs = (z0 + z1) / 2
    bpy.ops.mesh.primitive_cylinder_add(vertices=14, radius=0.014, depth=0.012, rotation=(math.radians(90), 0, 0), location=(xs, (ya if seite < 0 else yb) + seite * 0.004, zs))
    o = bpy.context.object; o.data.materials.append(alu); B.obs.append(o)


def kollision(root, name, boxen):
    for i, (a, b) in enumerate(boxen):
        bm = bmesh.new(); bmesh.ops.create_cube(bm, size=1.0)
        for v in bm.verts: v.co = Vector(((a[0] + b[0]) / 2 + v.co.x * (b[0] - a[0]), (a[1] + b[1]) / 2 + v.co.y * (b[1] - a[1]), (a[2] + b[2]) / 2 + v.co.z * (b[2] - a[2])))
        me = bpy.data.meshes.new(f"{name}_{i}-colonly"); bm.to_mesh(me); bm.free()
        co = bpy.data.objects.new(f"{name}_{i}-colonly", me); bpy.context.scene.collection.objects.link(co); co.parent = root


def v_pylon(B, marke, lack, alu, L, H=5.0, Bw=0.96, D=0.34):
    x0, x1 = -Bw / 2, Bw / 2; y0, y1 = -D / 2, D / 2
    sockel_beton(B, x0 - 0.02, x1 + 0.02, y0 - 0.06, y1 + 0.06, 0.10)
    zr = 2.30
    for x in (x0, x1 - 0.004):   # Seitenverkleidung unten + Ecksaeulen Alu
        B.box(lack, x, x + 0.004, y0, y1, 0.10, zr, fase=0.0)
    for x in (x0, x1 - 0.035):
        for y in (y0, y1 - 0.035):
            B.box(alu, x, x + 0.035, y, y + 0.035, 0.10, zr, fase=0.004)
    B.box(alu, x0, x1, y0, y1, 0.10, 0.14, fase=0.004)                                   # Fussprofil
    for seite, y in ((-1, y0), (1, y1)):
        B.box(lack, x0 + 0.035, x1 - 0.035, y - 0.002 if seite < 0 else y - 0.002, y + 0.002, 0.14, zr, fase=0.0)
        revisionsklappe(B, lack, alu, x0 + 0.12, x1 - 0.12, 0.30, 0.98, y, seite)
        sa, sn = service_bild(marke, x1 - x0 - 0.16, 0.66); ms = mat_schild("schild_service", sa, sn, rau=0.30)   # Service-Piktogramme
        feld(B, ms, x0 + 0.08, x1 - 0.08, 1.08, 1.74, y + seite * 0.004, seite); rahmen(B, alu, x0 + 0.08, x1 - 0.08, 1.08, 1.74, y + seite * 0.004, seite, br=0.016, vor=0.006)
        ak = W.mat_einfach("akzent_" + marke, MARKEN[marke][3], 0.45, 0.0)   # Markenstreifen (Folie)
        B.box(ak, x0 + 0.035, x1 - 0.035, y - 0.003 if seite < 0 else y, y if seite < 0 else y + 0.003, 1.82, 1.94, fase=0.0)
        B.box(ak, x0 + 0.035, x1 - 0.035, y - 0.003 if seite < 0 else y, y if seite < 0 else y + 0.003, 1.98, 2.01, fase=0.0)
    schildkasten(B, marke, x0, x1, y0, y1, zr + 0.08, zr + 0.08 + 1.32, H - 0.09, lack, alu, licht=L)
    return [((x0 - 0.02, y0 - 0.06, 0), (x1 + 0.02, y1 + 0.06, H))]


def v_rohr(B, marke, lack, alu, L, H=5.0, Bw=0.96, D=0.24):
    stahl = W.mat_lack("anthrazit")
    sockel_beton(B, -0.30, 0.30, -0.30, 0.30, 0.12)
    B.box(stahl, -0.20, 0.20, -0.20, 0.20, 0.12, 0.14, fase=0.003)                       # Fussplatte
    anker(B, 0, 0, 0.14, W.mat_einfach("stahl_verzinkt", (0.60, 0.61, 0.62), 0.35, 1.0))
    bpy.ops.mesh.primitive_cylinder_add(vertices=24, radius=0.084, depth=3.30 - 0.14, location=(0, 0, (0.14 + 3.30) / 2))
    o = bpy.context.object; o.data.materials.append(stahl); B.obs.append(o)
    for dx in (-1, 1):   # Knotenbleche Fuss
        B.box(stahl, dx * 0.084 if dx > 0 else -0.19, 0.19 if dx > 0 else -0.084, -0.006, 0.006, 0.14, 0.30, fase=0.002)
        B.box(stahl, -0.006, 0.006, dx * 0.084 if dx > 0 else -0.19, 0.19 if dx > 0 else -0.084, 0.14, 0.30, fase=0.002)
    for z in (3.42, 4.6):   # Rohrschellen am Kasten (Mast laeuft im Kasten hoch)
        bpy.ops.mesh.primitive_cylinder_add(vertices=24, radius=0.094, depth=0.05, location=(0, 0, z))
        o = bpy.context.object; o.data.materials.append(stahl); B.obs.append(o)
    schildkasten(B, marke, -Bw / 2, Bw / 2, -D / 2, D / 2, 3.36, 3.36 + 0.96, H - 0.09, lack, alu, licht=L)
    return [((-0.30, -0.30, 0), (0.30, 0.30, 3.3)), ((-Bw / 2, -D / 2, 3.3), (Bw / 2, D / 2, H))]


def v_zweibein(B, marke, lack, alu, L, H=6.0, Bw=1.90, D=0.26):
    stahl = W.mat_lack("anthrazit"); zv = W.mat_einfach("stahl_verzinkt", (0.60, 0.61, 0.62), 0.35, 1.0)
    xp = 0.74
    for sx in (-1, 1):
        sockel_beton(B, sx * xp - 0.25, sx * xp + 0.25, -0.25, 0.25, 0.12)
        B.box(stahl, sx * xp - 0.18, sx * xp + 0.18, -0.18, 0.18, 0.12, 0.14, fase=0.003)
        anker(B, sx * xp, 0, 0.14, zv)
        B.box(stahl, sx * xp - 0.06, sx * xp + 0.06, -0.06, 0.06, 0.14, 2.10, fase=0.004)   # Vierkantrohr 120
    B.box(stahl, -xp, xp, -0.04, 0.04, 1.96, 2.04, fase=0.004)                             # Riegel
    schildkasten(B, marke, -Bw / 2, Bw / 2, -D / 2, D / 2, 3.25, 3.25 + 1.56, H - 0.09, lack, alu, info=(2.35, 3.05), licht=L)
    for sx in (-1, 1):   # Pfosten laufen hinter dem Infofeld weiter (Kasten auf Pfosten)
        B.box(stahl, sx * xp - 0.05, sx * xp + 0.05, -0.05, 0.05, 2.10, 2.30, fase=0.004)
    return [((-xp - 0.25, -0.25, 0), (-xp + 0.25, 0.25, 2.3)), ((xp - 0.25, -0.25, 0), (xp + 0.25, 0.25, 2.3)), ((-Bw / 2, -D / 2, 2.3), (Bw / 2, D / 2, H))]


def v_stele(B, marke, lack, alu, L, H=2.80, Bw=0.90, D=0.30):
    x0, x1 = -Bw / 2, Bw / 2; y0, y1 = -D / 2, D / 2
    sockel_beton(B, x0 - 0.05, x1 + 0.05, y0 - 0.05, y1 + 0.05, 0.10)
    zr = 0.62
    for x in (x0, x1 - 0.004):
        B.box(lack, x, x + 0.004, y0, y1, 0.10, zr, fase=0.0)
    for seite, y in ((-1, y0), (1, y1)):
        B.box(lack, x0, x1, y - 0.002, y + 0.002, 0.10, zr, fase=0.0)
    B.box(alu, x0, x1, y0, y1, 0.10, 0.14, fase=0.004)
    revisionsklappe(B, lack, alu, x0 + 0.10, x1 - 0.10, 0.20, 0.50, y1, 1)
    schildkasten(B, marke, x0, x1, y0, y1, zr + 0.08, zr + 0.08 + 1.08, H - 0.09, lack, alu, licht=L)
    return [((x0 - 0.05, y0 - 0.05, 0), (x1 + 0.05, y1 + 0.05, H))]


def v_beton(B, marke, lack, alu, L, H=2.60, Bw=0.90, D=0.36):
    """Betonstele (80er-Jahre-Bauart): Sichtbeton-Koerper, Schildfelder in Alu-Rahmen eingelassen, Kragplatte oben."""
    x0, x1 = -Bw / 2, Bw / 2; y0, y1 = -D / 2, D / 2
    be = mat_beton()
    zp0, zp1, zl1 = 0.86, 0.86 + 1.02, H - 0.16
    B.box(be, x0, x1, y0 + 0.03, y1 - 0.03, 0.0, H - 0.08, fase=0.012, uvm=0.5)          # Kern (Felder liegen 3 cm tief)
    B.box(be, x0, x1, y0, y1, 0.0, zp0 - 0.06, fase=0.012, uvm=0.5)                      # Sockelteil
    for x in (x0, x1 - 0.10):
        B.box(be, x, x + 0.10, y0, y1, zp0 - 0.06, H - 0.08, fase=0.010, uvm=0.5)        # Wangen
    B.box(be, x0 - 0.05, x1 + 0.05, y0 - 0.05, y1 + 0.05, H - 0.08, H, fase=0.012, uvm=0.5)  # Kragplatte
    pa, pn = preis_bild(marke, Bw - 0.24, zp1 - zp0); mp = mat_schild("schild_preis", pa, pn)
    la, ln = logo_bild(marke, Bw - 0.24, zl1 - (zp1 + 0.06)); ml = mat_schild("schild_logo", la, ln, rau=0.28)
    xf0, xf1 = x0 + 0.12, x1 - 0.12
    for seite, y in ((-1, y0 + 0.024), (1, y1 - 0.024)):
        feld(B, mp, xf0, xf1, zp0, zp1, y, seite); rahmen(B, alu, xf0, xf1, zp0, zp1, y, seite, vor=0.02)
        feld(B, ml, xf0, xf1, zp1 + 0.06, zl1, y, seite); rahmen(B, alu, xf0, xf1, zp1 + 0.06, zl1, y, seite, vor=0.02)
        zh = (zp1 - zp0) / 3
        for k in (1, 2):
            z = zp0 + k * zh; ya, yb = (y - 0.012, y + 0.004) if seite < 0 else (y - 0.004, y + 0.012)
            B.box(alu, xf0, xf1, ya, yb, z - 0.010, z + 0.010, fase=0.002)
        B.box(lack, xf0 - 0.03, xf1 + 0.03, y - 0.002 if seite < 0 else y - 0.010, y + 0.010 if seite < 0 else y + 0.002, zp0 - 0.05, zp0 - 0.03, fase=0.0) if False else None
    L.append(Vector((0, 0, (zp1 + 0.06 + zl1) / 2)))
    # Markenstreifen am Sockel (Lack auf Beton)
    for seite, y in ((-1, y0), (1, y1)):
        B.box(lack, x0 + 0.02, x1 - 0.02, y - 0.002 if seite < 0 else y - 0.001, y + 0.001 if seite < 0 else y + 0.002, 0.34, 0.46, fase=0.0)
    return [((x0 - 0.05, y0 - 0.05, 0), (x1 + 0.05, y1 + 0.05, H))]


VARIANTEN = [("ls_block_preismast_pylon_1x5", v_pylon, "landtank"),
             ("ls_block_preismast_rohr_1x5", v_rohr, "freie_tankstelle"),
             ("ls_block_preismast_zweibein_2x6", v_zweibein, "tank_und_rast"),
             ("ls_block_preisstele_1x3", v_stele, "tankstelle_am_feld"),
             ("ls_block_preisstele_beton_1x3", v_beton, "strassentank")]


def bauen(name, fn, marke):
    W.reset(); B = W.Bau(name)
    lack = W.mat_lack(MARKEN[marke][2]); alu = mat_alu()
    L = []
    boxen = fn(B, marke, lack, alu, L)
    root = bpy.data.objects.new(name, None); bpy.context.scene.collection.objects.link(root)
    for o in B.obs: o.select_set(True)
    bpy.context.view_layer.objects.active = B.obs[0]; bpy.ops.object.join()
    ob = bpy.context.object; ob.name = name + "_mesh"; ob.data.name = ob.name; ob.parent = root
    for i, p in enumerate(L):
        mk = bpy.data.objects.new("ls_light" if i == 0 else f"ls_light_{i}", None); bpy.context.scene.collection.objects.link(mk); mk.location = p; mk.parent = root
    kollision(root, name, boxen)
    bpy.ops.object.select_all(action="SELECT")
    p = os.path.join(W.AUS, name + ".glb")
    bpy.ops.export_scene.gltf(filepath=p, use_selection=True, export_format="GLB", export_image_format="AUTO", export_yup=True)
    vs = [ob.matrix_world @ v.co for v in ob.data.vertices]
    masse = [round(max(v.x for v in vs) - min(v.x for v in vs), 3), round(max(v.z for v in vs) - min(v.z for v in vs), 3), round(max(v.y for v in vs) - min(v.y for v in vs), 3)]
    hz = L[0].z if L else 0
    print("FERTIG", name, masse)
    return p, masse, round(hz / max(masse[1], 1e-3), 2)


if __name__ == "__main__":
    _a = sys.argv[sys.argv.index("--") + 1:]
    if len(_a) > 2 and _a[2] != "heil":   # Zustandslauf: Schildtexturen gealtert, Geometrie heil -> danach p30 (Rost/Dellen/Bruch)
        ZUSTAND[0] = _a[2]; W.AUS = os.path.join(W.AUS, _a[2]); os.makedirs(W.AUS, exist_ok=True)
        TAUSCH = os.path.join(W.AUS, "tausch"); os.makedirs(TAUSCH, exist_ok=True)
        for name, fn, marke in VARIANTEN: bauen(name, fn, marke)
        sys.exit(0)
    erg = {}
    for name, fn, marke in VARIANTEN:
        p, masse, hrel = bauen(name, fn, marke)
        erg[name] = {"pfad": p, "masse_m": masse, "zustand": "heil", "braucht_strom": True,
                     "licht": {"art": "flaeche_innen", "farbe": [1.0, 0.96, 0.9], "energie": 1.2, "reichweite_m": 6.0, "hoehe_rel": hrel},
                     "licht_zustand": "an", "tausch": {"marke": marke, "slots": ["schild_logo", "schild_preis"] + (["schild_info"] if "zweibein" in name else [])}}
    # Tauschbilder fuer alle Lore-Namen (Pylon-Feldmasse), damit der Generator je Exemplar wechseln kann
    for m in MARKEN:
        logo_bild(m, 0.86, 1.20); preis_bild(m, 0.86, 1.32)
    json.dump(erg, open(os.path.join(W.AUS, "ergebnis.json"), "w"), indent=1, ensure_ascii=False)
