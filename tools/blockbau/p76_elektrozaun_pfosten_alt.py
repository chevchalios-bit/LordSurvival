"""P76 Remaster alter Elektrozaun-Pfosten 1x2 (alte ID ls_block_elektrozaun_pfosten_1x2), Block-Bauer 2, 18.12.;
Lord 16.12. 17:36 "alte Bloecke behalten, nur AAA auf 10"; Skill ls-block-remaster; Master v19 Kap. 04c/04d.
Vorlage alt_referenz/ls_block_elektrozaun_pfosten_1x2.jpg (Merkmale: block_katalog/tore_bb2/MERKMALE_elektrozaun_pfosten.md):
  verzinkter Vierkantpfosten ~8 cm, ~2,05 m, dunkle Kappe, quadratische Fussplatte; rotbraune Porzellan-Isolatoren vorn
  (5 Hoehen), Spanndraehte ueber die ganze Zellbreite (oben gut sichtbar); gelbes Warnschild "VORSICHT HOCHSPANNUNG" mit Blitz-Dreieck
  auf ~1,1 m; weisses Zaungeraet-Gehaeuse seitlich hinter dem Schild; schwarzes Kabel vom Geraet am Pfosten hinunter.
Texturen: mat_pfosten_* unbelegt -> CC0 stahl_verzinkt_rostadern (Zink) bzw. alu_profil_anthrazit_pulverlack (Kappe/Platte);
  Schild eigene Tafel (gezeichnet, gealtert), Isolator Porzellan-Farbe glaenzend, Gehaeuse Kunststoff.
Funktion: braucht_strom (Zaungeraet 10 W, kein Ersatz), schadet bei Strom (schaden_bei_strom), statisch.
Zustaende: heil (benutzt: Zinkflecken, Schild leicht verblasst), verwittert (Weissrost/Rostlaeufer, Schild ausgeblichen, Gehaeuse
  vergilbt, Draht rostig/durchhaengend), beschaedigt (Schild an einer Schraube verdreht, Isolator gebrochen, oberer Draht gerissen
  haengt, Gehaeusedeckel abgesprungen), zerstoert (Pfosten bei 1,1 m geknickt zur Zellmitte, Draehte gerissen am Boden, Schild am Pfosten,
  Gehaeuse zerschlagen haengt am Kabel) - alles bleibt in der Zelle (Lord 16.12. 14:07).
IDs: <id> (Grundform = mitte heil) und <id>_<mitte|vorn|hinten>[_zustand]
Aufruf: python p76_elektrozaun_pfosten_alt.py <ausgabe> [lagen] [zustaende]"""
import zlib, os, sys, math, io
import numpy as np
os.environ["LS_COLNAME"] = "-colonly"
from glbbau import Mesh, Mat, write_glb
import phmat as PH
from PIL import Image, ImageDraw, ImageFilter, ImageFont
_C = {}

OUT = sys.argv[1] if len(sys.argv) > 1 else "/tmp/p76"
def _arg(i, alle): return sys.argv[i].split(",") if len(sys.argv) > i and sys.argv[i] else alle

ID = "ls_block_elektrozaun_pfosten_1x2"
LAGEN = {"mitte": 0.0, "vorn": 0.4, "hinten": -0.4}
ZUSTAENDE = ["heil", "verwittert", "beschaedigt", "zerstoert"]
ST = {"heil": 0, "verwittert": 1, "beschaedigt": 2, "zerstoert": 3}
PB, HP = 0.08, 1.97                       # Pfosten 80 mm, Oberkante Rohr (mit Kappe 2,0)
ISO = (0.3, 0.62, 0.95, 1.42, 1.84)       # Isolator-/Drahthoehen
SCHILD = (0.3, 0.22, 1.18)                # B, H, Mitte y
TQ = ("eigen:pfostentextur_gezeichnet (mat_pfosten_* unbelegt, Ton auf Messwert 79/80/77, ohne Kachel), cc0:alu_profil_anthrazit_pulverlack (Kappe/Platte), "
      "eigene Schildtafel (gezeichnet)")
FONT = "/usr/share/fonts/truetype/dejavu/DejaVuSans-Bold.ttf"; FONT_N = "/usr/share/fonts/truetype/dejavu/DejaVuSans.ttf"


def schild_mat(st):
    """Warnschild gelb/schwarz, gealtert: Kratzer, Schmutz unten, Rost an den Bohrungen; verwittert ausgeblichen."""
    v = min(st, 2); key = ("schild", v)
    if key in _C: return _C[key]
    W, H = 768, 563; rng = np.random.default_rng(zlib.crc32(b"p76schild%d" % v))
    gelb = ((222, 184, 52), (208, 182, 100), (204, 176, 92))[v]
    im = Image.new("RGB", (W, H), gelb); d = ImageDraw.Draw(im)
    d.rectangle((10, 10, W - 11, H - 11), outline=(20, 20, 18), width=10)
    cx, cy, a = 150, 250, 210                                                # Dreieck mit Blitz
    tri = [(cx, cy - a * 0.55), (cx + a * 0.55, cy + a * 0.4), (cx - a * 0.55, cy + a * 0.4)]
    d.polygon(tri, outline=(20, 20, 18), width=14)
    blitz = [(cx + 10, cy - 70), (cx - 30, cy + 15), (cx + 2, cy + 12), (cx - 18, cy + 80), (cx + 34, cy - 8), (cx + 2, cy - 6), (cx + 26, cy - 70)]
    d.polygon(blitz, fill=(20, 20, 18))
    f1 = ImageFont.truetype(FONT, 74); f2 = ImageFont.truetype(FONT, 40); f3 = ImageFont.truetype(FONT_N, 28)
    d.text((290, 130), "VORSICHT", font=f1, fill=(20, 20, 18))
    d.text((290, 240), "HOCHSPANNUNG", font=f2, fill=(20, 20, 18))
    d.text((300, 330), "Lebensgefahr", font=f3, fill=(30, 30, 26)); d.text((300, 372), "Elektrozaun 10 000 V", font=f3, fill=(30, 30, 26))
    for x, y in ((40, 40), (W - 40, 40), (40, H - 40), (W - 40, H - 40)):    # Bohrungen mit Rosthof
        d.ellipse((x - 14, y - 14, x + 14, y + 14), fill=(140, 90, 50)); d.ellipse((x - 7, y - 7, x + 7, y + 7), fill=(40, 36, 32))
    a_ = np.asarray(im, np.float32)
    n1 = np.asarray(Image.fromarray((rng.random((12, 16)) * 255).astype(np.uint8)).resize((W, H), Image.BICUBIC), np.float32) / 255
    yy = np.linspace(0, 1, H)[:, None]
    schmutz = np.clip((yy - 0.45) / 0.55, 0, 1) ** 1.3 * (0.42 + 0.15 * v) * (0.6 + 0.8 * n1) + np.clip(n1 - 0.55, 0, 1) * 0.25
    a_ *= (1 - schmutz)[..., None] * (1 + (n1 - 0.5) * 0.08)[..., None]
    lay = Image.new("RGBA", (W, H), (0, 0, 0, 0)); dl = ImageDraw.Draw(lay)
    for _ in range(60 + 60 * v):                                             # Kratzer (heller Untergrund) + Rostlaeufer
        x, y = rng.uniform(0, W), rng.uniform(0, H); L = rng.uniform(10, 60); w = rng.uniform(-0.6, 0.6)
        dl.line([(x, y), (x + L * math.cos(w), y + L * math.sin(w))], fill=(225, 222, 210, int(rng.uniform(60, 160))), width=1)
    for x, y in ((40, 40), (W - 40, 40), (40, H - 40), (W - 40, H - 40)):
        dl.line([(x, y + 12), (x + rng.normal(0, 2), y + 12 + rng.uniform(30, 90) * (1 + v))], fill=(110, 62, 30, 120), width=6)
    img = Image.alpha_composite(Image.fromarray(np.clip(a_, 0, 255).astype(np.uint8)).convert("RGBA"), lay.filter(ImageFilter.GaussianBlur(0.8))).convert("RGB")
    img = img.resize((1024, 1024))                                           # quadratisch fuer _jpg
    nm = Image.new("RGB", (64, 64), (128, 128, 255)); orm = Image.new("RGB", (64, 64), (255, int(255 * (0.45 + 0.15 * v)), 0))
    m = Mat("ls_ez_schild_%d" % v, "x", custom=(PH._jpg(img, 1024, 90), PH._jpg(nm, 64), PH._jpg(orm, 64)), metal=1.0, rough=1.0, uv=1.0)
    m.fit = True; m.noatlas = True; _C[key] = m
    return m


def mats(zust):
    st = ST[zust]; v = st > 0
    m = dict(st=st,
             zink=PH.mat("metal_plate_02", 1.0, name="ls_ez_pfosten_%d" % min(st, 2), n=1024, tint=(96, 98, 96), grau=0.5, metal=0.45,
                         rough_add=0.12, dunkel=(1.0, 0.95, 0.92)[min(st, 2)],
                         rost_von="rusty_metal_02" if v else None, rost=(0.0, 0.32, 0.4)[min(st, 2)], rost_fein=6, rost_ton=0.6,
                         rost_flecken=(0.0, 0.1, 0.14)[min(st, 2)], saat=11 + min(st, 2), rost_farbe=(0.32, 0.22, 0.17)),
             pfosten=pfosten_mat(st),
             halter=PH.mat("alu_profil_anthrazit_pulverlack", 1.0, name="ls_ez_halter_%d" % min(st, 1), tint=(58, 58, 56), n=512, metal=0.5,
                           rost_von="rusty_metal_02" if v else None, rost=0.45, rost_fein=2, rost_ton=0.6),
             laeufer=PH.farbe("ls_ez_rostlaeufer", (78, 46, 30), rough=0.9, metal=0.1),
             kappe=PH.mat("alu_profil_anthrazit_pulverlack", 1.0, name="ls_ez_kappe_%d" % min(st, 1), tint=(46, 48, 52), n=512, metal=0.4,
                          rost_von="rusty_metal_02" if v else None, rost=0.3, rost_fein=2, rost_ton=0.6),
             iso=PH.farbe("ls_ez_isolator_%d" % min(st, 1), ((96, 36, 30), (88, 42, 34))[min(st, 1)], rough=(0.5, 0.65)[min(st, 1)], metal=0.0),
             iso_bruch=PH.farbe("ls_ez_isolator_bruch", (200, 192, 178), rough=0.7, metal=0.0),
             draht=PH.farbe("ls_ez_draht_%d" % min(st, 1), ((150, 152, 150), (110, 82, 62))[min(st, 1)], rough=(0.4, 0.7)[min(st, 1)], metal=(0.9, 0.5)[min(st, 1)]),
             gehaeuse=gehaeuse_mat(st),
             gehaeuse_innen=PH.farbe("ls_ez_gehaeuse_innen", (40, 52, 40), rough=0.6, metal=0.0),
             led=PH.farbe("ls_ez_led_an", (60, 220, 70), rough=0.3, metal=0.0),
             kabel=PH.farbe("ls_ez_kabel", (22, 22, 22), rough=0.5, metal=0.0),
             schild=schild_mat(st),
             schild_rueck=PH.farbe("ls_ez_schild_rueck", (150, 152, 150), rough=0.5, metal=0.8))
    return m


def pfosten_mat(st):
    """Eigene Pfostentextur ohne Kachel/Spiegelung (Pruefstelle 18.12.): Bild 0,4 x 2,0 m, je Pfostenseite ein eigener 0,1-m-Streifen.
    Dunkles Stahlgrau (Messwert alt ~79/80/77, abgedunkelt), Ziehriefen laengs, Wolken, Zinkflecken; verwittert Weissrost + Rostpunkte,
    Fuss Spritzschmutz. Normal aus Hoehe, ORM eigen."""
    v = min(st, 2); key = ("pf", v)
    if key in _C: return _C[key]
    W, H = 1024, 4096; rng = np.random.default_rng(zlib.crc32(b"p76pf%d" % v))
    def r(cy, cx, mode=Image.BICUBIC):
        return np.asarray(Image.fromarray((rng.random((cy, cx)) * 255).astype(np.uint8)).resize((W, H), mode), np.float32) / 255
    yy = np.linspace(0, 1, H)[:, None]                                       # 0 oben (2 m) .. 1 unten (Fuss)
    wolke = 0.5 * r(20, 5) + 0.3 * r(80, 20) + 0.2 * r(320, 80)
    riefe = r(64, 1024, Image.BILINEAR) * 0.6 + r(16, 512, Image.BILINEAR) * 0.4   # laengs gestreckt = Ziehriefen
    korn = r(H // 2, W // 2, Image.BILINEAR)
    base = np.array(((70, 72, 70), (76, 76, 72), (74, 73, 69))[v], np.float32)
    hell = 1 + (wolke - 0.5) * 0.62 + (riefe - 0.5) * 0.16 + (korn - 0.5) * 0.08   # Wolken deutlich (~+-15 %), Ziehriefen sichtbar (Pruefstelle 18.12.)
    col = base[None, None, :] * hell[..., None]
    zink = np.clip((r(40, 10) * 0.65 + r(160, 40) * 0.35) - 0.58, 0, 1) * 3.0                # helle Zinkflecken (Original fleckig grau)
    zink = np.clip(zink, 0, 1) * (0.7 + 0.3 * r(400, 100))
    col = col * (1 - zink[..., None] * 0.5) + np.array((128, 129, 124), np.float32) * zink[..., None] * 0.5
    dunkelw = np.clip(r(30, 8) - 0.62, 0, 1) * 2.5                                           # dunkle Wolken (Handschmutz, Oxid)
    col = col * (1 - 0.22 * dunkelw[..., None])
    # Rost nur in Clustern: Kanten (Pfostenecken = Streifenraender), unter den Haltern, am Fuss; dazwischen frei; dunkelbraun
    xpx = np.arange(W)[None, :] / W * 0.4; band = (xpx % 0.1) - 0.01                       # Position auf der Seite 0..0.08 m
    kante = np.exp(-np.minimum(np.abs(band), np.abs(band - PB)) / 0.005)
    seite = (xpx // 0.1).astype(int)
    hm = (2.0 - yy[:, 0][:, None] * 2.0)                                                     # Hoehe in m je Zeile
    cl = np.clip(r(60, 6) * 1.25 - 0.62, 0, 1) * 2.5                                         # wenige Nester entlang der Kanten
    speck = np.clip(r(1200, 300, Image.BILINEAR) * 1.3 - 0.45, 0, 1) ** 1.5 * 1.8              # unregelmaessige Koernung im Nest
    fuss = np.clip((yy - 0.9) / 0.1, 0, 1) ** 1.3 * (0.5 + 0.5 * r(30, 40))
    rmask = np.zeros((H, W), np.float32); lauf = np.zeros((H, W), np.float32)
    if v:
        rmask = np.clip(kante * cl * speck * (1.5 + 0.4 * (v - 1)), 0, 1)
        for y in ISO:                                                                           # unter dem Halter: Nest + Laeufer (vorn links / Seite links vorn)
            for k_, sc in ((0, 0.012), (3, 0.068)):
                xc = (k_ * 0.1 + 0.01 + sc) / 0.4 * W; yc = (2.0 - (y - 0.016)) / 2.0 * H
                L = rng.uniform(0.12, 0.24) * (1 + 0.3 * (v - 1)) / 2.0 * H; w0 = rng.uniform(18, 24)
                yr = np.arange(H)[:, None] - yc; t = np.clip(yr / L, 0, 1)
                xw = xc + 3 * np.sin(yr / 37.0 + y * 5) + 2 * np.sin(yr / 11.0)
                breit = w0 * (1 - t) ** 0.8 + 1.5
                prof = np.exp(-((np.arange(W)[None, :] - xw) / breit) ** 2) * (1 - t) ** 1.3 * (yr > -6)
                lauf = np.maximum(lauf, prof * 0.92)
                nest = np.exp(-(((np.arange(W)[None, :] - xc) / 34) ** 2 + ((np.arange(H)[:, None] - yc + 10) / 60) ** 2))
                rmask = np.maximum(rmask, np.clip(nest * speck * 1.4, 0, 1))
    rmask = np.clip(rmask + fuss * (0.45 + 0.45 * v) * speck, 0, 1)
    rost = np.array((70, 44, 30), np.float32) * (0.8 + 0.45 * r(200, 50))[..., None]       # dunkelbraun, nie orange
    col = col * (1 - rmask[..., None]) + rost * rmask[..., None]
    col = col * (1 - lauf[..., None]) + np.array((100, 62, 40), np.float32) * lauf[..., None]
    col = col * (1 - fuss[..., None] * 0.35) + np.array((66, 58, 48), np.float32) * fuss[..., None] * 0.35
    img = Image.fromarray(np.clip(col, 0, 255).astype(np.uint8))
    hoehe = (riefe * 0.25 + korn * 0.12 + rmask * 0.8 + wolke * 0.25)
    gy, gx = np.gradient(hoehe * 2.5)
    nrm = np.dstack([-gx, gy, np.ones_like(gx)]); nrm /= np.linalg.norm(nrm, axis=2, keepdims=True)
    nm = Image.fromarray(((nrm * 0.5 + 0.5) * 255).astype(np.uint8)).resize((512, 2048))
    rough = np.clip(0.40 + 0.16 * (wolke - 0.5) + 0.35 * rmask + 0.2 * lauf + 0.12 * zink + 0.15 * dunkelw, 0, 1)
    metal = np.clip(0.62 - 0.55 * rmask - 0.4 * lauf - 0.15 * zink, 0, 1)
    orm = Image.fromarray(np.dstack([np.full((H, W), 255, np.uint8), (rough * 255).astype(np.uint8), (metal * 255).astype(np.uint8)])).resize((256, 1024))
    def jp(im, q=90):
        b = io.BytesIO(); im.save(b, "JPEG", quality=q); return b.getvalue()
    m = Mat("ls_ez_pfosten_eigen_%d" % v, "x", custom=(jp(img), jp(nm), jp(orm)), metal=1.0, rough=1.0, uv=1.0)
    m.noatlas = True; _C[key] = m
    return m


def pfosten(M, mat, y0, y1, zf, seite0=0):
    """Vierkantpfosten mit eigenen UV je Seite (kein Spiegeln, keine Naht): u = Streifen der Seite in 0,4 m, v = Hoehe / 2 m."""
    h = PB / 2; xs = (-h, h); zs = (zf - h, zf + h)
    seiten = [  # (Ecke links unten, Richtung entlang, Normale)
        (np.array([-h, 0, zf + h]), np.array([1.0, 0, 0]), np.array([0, 0, 1.0])),
        (np.array([h, 0, zf + h]), np.array([0, 0, -1.0]), np.array([1.0, 0, 0])),
        (np.array([h, 0, zf - h]), np.array([-1.0, 0, 0]), np.array([0, 0, -1.0])),
        (np.array([-h, 0, zf - h]), np.array([0, 0, 1.0]), np.array([-1.0, 0, 0]))]
    for k, (o, e, n) in enumerate(seiten):
        u0 = ((k + seite0) % 4 * 0.1 + 0.01) / 0.4; u1 = u0 + PB / 0.4
        a = o + np.array([0, y0, 0]); b = a + e * PB; c = b + np.array([0, y1 - y0, 0]); d = a + np.array([0, y1 - y0, 0])
        va, vc = 1 - y0 / 2.0, 1 - y1 / 2.0
        M.tri(mat, a, b, c, hint=n, uvs=[(u0, va), (u1, va), (u1, vc)])
        M.tri(mat, a, c, d, hint=n, uvs=[(u0, va), (u1, vc), (u0, vc)])
    for yy_, sg in ((y0, -1.0), (y1, 1.0)):
        pa, pb, pc, pd = [np.array([x, yy_, z]) for x, z in ((xs[0], zs[0]), (xs[1], zs[0]), (xs[1], zs[1]), (xs[0], zs[1]))]
        uv = [(0.02, 0.5), (0.2, 0.5), (0.2, 0.54), (0.02, 0.54)]
        M.tri(mat, pa, pb, pc, hint=np.array([0, sg, 0]), uvs=uv[:3]); M.tri(mat, pa, pc, pd, hint=np.array([0, sg, 0]), uvs=[uv[0], uv[2], uv[3]])


def isolator(M, m, y, zf, kaputt=False):
    """Porzellan-Isolator wie alt: Halterstift, gerippte Glocke (3 Rippen) rotbraun matt, leicht schraeg zur Seite; gebrochen = Stumpf."""
    z0 = zf + PB / 2; d = np.array([-0.75, 0.0, 0.66]); d /= np.linalg.norm(d)        # wie alt: an der vorderen Kante schraeg zur Seite
    p = lambda t: tuple(np.array([-PB / 2 + 0.012, y, z0 - 0.012]) + d * t)
    M.tube(m["zink"], p(-0.03), p(0.022), 0.0055, segs=8, caps=True, col=False)          # Haltestift bis in den Pfosten
    zv = zf + PB / 2                                                                     # Haltewinkel um die vordere linke Ecke, angeschweisst
    M.box(m["halter"], -PB / 2, -PB / 2 + 0.026, y - 0.016, y + 0.016, zv, zv + 0.004, ch=0.001, col=False)
    M.box(m["halter"], -PB / 2 - 0.004, -PB / 2, y - 0.016, y + 0.016, zv - 0.026, zv + 0.004, ch=0.001, col=False)
    M.tube(m["halter"], p(0.004), p(0.009), 0.011, segs=12, caps=True, col=False)        # Unterlegscheibe/Mutter am Stift
    profil = [(0.012, 0.010), (0.022, 0.019), (0.028, 0.013), (0.036, 0.019), (0.042, 0.013), (0.05, 0.018), (0.058, 0.012), (0.064, 0.006)]
    if kaputt: profil = profil[:3] + [(0.031, 0.016)]
    for (t0, r0), (t1, r1) in zip(profil[:-1], profil[1:]):
        M.tube(m["iso"], p(t0), p(t1), r0, r1=r1, segs=14, caps=False, col=False)
    t_e, r_e = profil[-1]
    M.tube(m["iso_bruch"] if kaputt else m["iso"], p(t_e), p(t_e + 0.002), r_e, r1=0.002, segs=14, caps=True, col=False)


def gehaeuse_mat(st):
    """Kunststoffgehaeuse des Zaungeraets: hellgrau, Staub, Schmutzkante unten, Gruenbelag; verwittert vergilbt."""
    v = min(st, 2); key = ("geh", v)
    if key in _C: return _C[key]
    N = 512; rng = np.random.default_rng(zlib.crc32(b"p76geh%d" % v))
    def r(c): return np.asarray(Image.fromarray((rng.random(c) * 255).astype(np.uint8)).resize((N, N), Image.BICUBIC), np.float32) / 255
    base = np.array(((206, 204, 194), (190, 180, 150), (180, 170, 142))[v], np.float32)
    yy = np.linspace(0, 1, N)[:, None]
    col = np.ones((N, N, 3), np.float32) * base * (1 + (r((8, 8)) - 0.5) * 0.12)[..., None]
    staub = np.clip(r((24, 24)) - 0.45, 0, 1) * (0.5 + 0.3 * v)
    col = col * (1 - staub[..., None] * 0.35) + np.array((150, 140, 120), np.float32) * staub[..., None] * 0.35
    gruen = np.clip(r((14, 14)) * 1.2 - 0.6, 0, 1) * (0.4 + 0.4 * v) * np.clip(yy * 1.4, 0, 1)
    col = col * (1 - gruen[..., None] * 0.5) + np.array((92, 104, 62), np.float32) * gruen[..., None] * 0.5
    kante = np.clip(1 - np.abs(((yy * 4) % 1.0) - 0.97) / 0.05, 0, 1) * 0.0
    img = Image.fromarray(np.clip(col, 0, 255).astype(np.uint8))
    nm = Image.new("RGB", (8, 8), (128, 128, 255)); orm = Image.new("RGB", (8, 8), (255, 150, 0))
    m = Mat("ls_ez_gehaeuse_%d" % v, "x", custom=(PH._jpg(img, N, 88), PH._jpg(nm, 8), PH._jpg(orm, 8)), metal=1.0, rough=1.0, uv=2.0)
    m.noatlas = True; _C[key] = m
    return m


def draht(M, m, pts):
    for a, b in zip(pts[:-1], pts[1:]):
        if np.linalg.norm(np.asarray(b) - np.asarray(a)) > 1e-4:
            M.tube(m["draht"], tuple(a), tuple(b), 0.0018, segs=5, caps=False, col=False)


def baue(lage, zust, out, grund=False):
    zf = LAGEN[lage]; st = ST[zust]
    nm = ID if grund else "%s_%s%s" % (ID, lage, "" if zust == "heil" else "_" + zust)
    rng = np.random.default_rng(zlib.crc32(repr(("p76", lage, zust)).encode()))
    m = mats(zust); M = Mesh()
    sz = -1.0 if zf > 0.01 else 1.0
    KNICK = 1.1
    # Fussplatte + Schrauben
    M.box(m["kappe"], -0.11, 0.11, 0.0, 0.012, zf - 0.11, zf + 0.11, ch=0.003, col=False)
    for dx in (-0.08, 0.08):
        for dz in (-0.08, 0.08):
            M.tube(m["zink"], (dx, 0.012, zf + dz), (dx, 0.03, zf + dz), 0.009, segs=6, caps=True, col=False)
    def kaputt_(i): return (st == 2 and i == 1) or (st == 3 and i in (1, 3, 4))
    pfosten(M, m["pfosten"], 0.012, KNICK, zf)                                        # Pfosten unten (bis Knick)
    for i, y in enumerate(ISO):
        if y < KNICK: isolator(M, m, y, zf, kaputt_(i))
    oben = M.mark()                                                           # alles bis zur Drehung gehoert zum Oberteil
    pfosten(M, m["pfosten"], KNICK, HP, zf)
    M.box(m["kappe"], -PB / 2 - 0.004, PB / 2 + 0.004, HP, HP + 0.03, zf - PB / 2 - 0.004, zf + PB / 2 + 0.004, ch=0.006, col=False)
    for i, y in enumerate(ISO):
        if y >= KNICK: isolator(M, m, y, zf, kaputt_(i))
    sb, sh, sy = SCHILD
    zs = zf + PB / 2 + 0.003
    schild = M.mark()
    M.box(m["schild"], -sb / 2, sb / 2, sy - sh / 2, sy + sh / 2, zs, zs + 0.003, ch=0.0, col=False)
    if st == 2:                                                            # an einer Schraube verdreht (oben links), haengt schraeg
        w = math.radians(-24); px, py = -sb / 2 + 0.02, sy + sh / 2 - 0.02
        R = np.array([[math.cos(w), -math.sin(w), 0], [math.sin(w), math.cos(w), 0], [0, 0, 1.0]])
        M.xform(schild, None, (-px, -py, 0)); M.xform(schild, R, (px, py, 0.0))
    if st == 3:                                                            # Oberteil um den Knick zur Zellmitte gebogen
        a = sz * math.radians(26)
        R = np.array([[1, 0, 0], [0, math.cos(a), -math.sin(a)], [0, math.sin(a), math.cos(a)]])
        M.xform(oben, None, (0, -KNICK, -zf)); M.xform(oben, R, (0, KNICK, zf))
    # Draehte
    zd = zf + PB / 2 + 0.018
    for i, y in enumerate(ISO):
        if st <= 1 or (st == 2 and i not in (1, 4)):
            sag = 0.004 + 0.012 * st
            draht(M, m, [(-0.5, y - sag, zd), (-0.06, y + 0.004, zd), (0.5, y - sag, zd)])
        elif st == 2 and i == 4:                                           # oberer Draht gerissen: rechts haengt ein Ende herab
            draht(M, m, [(-0.5, y - 0.01, zd), (0, y, zd)])
            pts = [(0, y, zd)] + [(0.04 + 0.2 * t + 0.02 * math.sin(t * 9), y - 0.75 * t ** 1.3, zd + 0.06 * t) for t in np.linspace(0.15, 1, 7)]
            draht(M, m, pts)
        elif st == 2 and i == 1:                                           # Isolator gebrochen: Draht rutscht durch, haengt tiefer
            draht(M, m, [(-0.5, y - 0.02, zd), (0, y - 0.09, zd + 0.01), (0.5, y - 0.02, zd)])
    gx0, gx1, gy0, gy1 = PB / 2 + 0.002, PB / 2 + 0.122, sy - 0.15, sy + 0.12
    gz0, gz1 = zf - 0.05, zf + 0.035
    if st < 3:
        M.box(m["gehaeuse"], gx0, gx1, gy0, gy1, gz0, gz1, ch=0.008, col=False)
        if st == 2:                                                        # Deckel abgesprungen: Innenleben sichtbar, Deckel haengt schief
            M.box(m["gehaeuse_innen"], gx0 + 0.01, gx1 - 0.01, gy0 + 0.01, gy1 - 0.01, gz1, gz1 + 0.001, ch=0.0, col=False)
            dk = M.mark(); M.box(m["gehaeuse"], gx0, gx1, gy0, gy1, 0, 0.006, ch=0.002, col=False)
            w = math.radians(35); R = np.array([[1, 0, 0], [0, math.cos(w), -math.sin(w)], [0, math.sin(w), math.cos(w)]])
            M.xform(dk, None, (0, -gy0, 0)); M.xform(dk, R, (0, gy0, gz1 + 0.002))
        else:
            M.box(m["led"], gx1 - 0.03, gx1 - 0.018, gy1 - 0.03, gy1 - 0.018, gz1, gz1 + 0.003, ch=0.0, col=False)
            M.tube(m["kappe"], (gx0 + 0.03, gy1 - 0.024, gz1), (gx0 + 0.03, gy1 - 0.024, gz1 + 0.006), 0.006, segs=8, caps=True, col=False)
        # Kabel vom Geraet am Pfosten hinunter (Schellen), Draht-Anschluss nach oben
        kx = PB / 2 + 0.012; kz = zf + 0.0
        pts = [(gx0 + 0.03, gy0, kz), (kx, gy0 - 0.04, kz)] + [(kx, y, kz) for y in np.linspace(gy0 - 0.08, 0.05, 6)] + [(kx + 0.03, 0.01, kz + 0.02 * sz)]
        for a, b in zip(pts[:-1], pts[1:]): M.tube(m["kabel"], a, b, 0.004, segs=6, caps=False, col=False)
        for y in (0.3, 0.7):
            M.box(m["zink"], PB / 2, kx + 0.006, y - 0.01, y + 0.01, kz - 0.008, kz + 0.008, ch=0.0, col=False)
        M.tube(m["kabel"], (gx0 + 0.04, gy1, kz), (gx0 + 0.02, ISO[2] + 0.02 if False else gy1 + 0.1, zf + PB / 2 + 0.03), 0.0025, segs=5, caps=True, col=False)
    else:
        # zerschlagenes Gehaeuse haengt am Kabel unter dem Knick, Teile am Boden
        hy = 0.42
        M.box(m["gehaeuse"], gx0 + 0.01, gx1 + 0.01, hy - 0.13, hy + 0.08, gz0 + 0.02, gz1 - 0.01, ch=0.006, col=False)
        M.box(m["gehaeuse_innen"], gx0 + 0.02, gx1, hy - 0.12, hy + 0.07, gz1 - 0.009, gz1 - 0.008, ch=0.0, col=False)
        kx = PB / 2 + 0.012
        for a, b in zip([(kx, 1.0, zf), (kx, hy + 0.08, zf)], [(kx, hy + 0.08, zf), (kx + 0.03, 0.01, zf + 0.02 * sz)]):
            M.tube(m["kabel"], a, b, 0.004, segs=6, caps=False, col=False)
        sk = M.mark(); M.box(m["gehaeuse"], -0.06, 0.06, 0, 0.006, -0.04, 0.04, ch=0.002, col=False)
        M.xform(sk, np.array([[math.cos(0.6), 0, math.sin(0.6)], [0, 1, 0], [-math.sin(0.6), 0, math.cos(0.6)]]), (0.25, 0.0, zf + sz * 0.22))
    if st == 3:                                                            # gerissene Draehte, am Boden geringelt bzw. vom unteren Isolator herab
        for k in range(3):
            c = np.array([rng.uniform(-0.4, 0.4), 0.0, zf + sz * rng.uniform(0.12, 0.36)])
            pts = [c + np.array([0.12 * math.cos(t) * (1 + 0.12 * t), 0.004 + 0.01 * abs(math.sin(2 * t)), 0.08 * math.sin(t)]) for t in np.linspace(0, 4 * math.pi, 40)]
            draht(M, m, pts)
            draht(M, m, [(-0.5, ISO[k] - 0.05, zd), (-0.3, 0.05, zd + 0.02), tuple(pts[0])])
    cols = [("box", (-0.11, 0.11, 0.0, 0.03, zf - 0.11, zf + 0.11)), ("box", (-PB / 2, PB / 2, 0.0, KNICK if st == 3 else HP + 0.03, zf - PB / 2, zf + PB / 2))]
    if st == 3:
        cols.append(("box", (-PB / 2, PB / 2, KNICK, KNICK + 0.85, zf + (0 if sz > 0 else -0.42), zf + (0.42 if sz > 0 else 0))))
    M.cols[:] = cols
    extras = dict(funktion="statisch", form="pfosten", variante="alt", lage=lage, zustand=zust, block_masse=[1, 2, 1], remaster_von_alt=True,
                  alt_masse_m=[1.0, 2.05, 0.4], textur_quelle=TQ, braucht_strom=st < 3, verbrauch_w=10 if st < 3 else 0, strom_fallback="keiner",
                  schaden_bei_strom=st < 2, quellen=["eigene gezeichnete Pfostentextur, CC0 alu_profil_anthrazit_pulverlack (aus alten GLBs), Poly Haven CC0 rusty_metal_02"])
    if st == 3: extras["zustand_info"] = "Pfosten bei 1,1 m zur Zellmitte geknickt, Draehte gerissen am Boden, Schild verbogen am Pfosten, Geraet zerschlagen"
    M.einpassen((-0.5, -0.02, -0.5), (0.5, 2.0, 0.5), rand=-0.005)
    return write_glb(os.path.join(out, nm + ".glb"), nm, M, extras=extras)


if __name__ == "__main__":
    os.makedirs(OUT, exist_ok=True)
    for l in _arg(2, list(LAGEN)):
        for z in _arg(3, ZUSTAENDE):
            r = baue(l, z, OUT); print(r["name"], r["dreiecke"], round(r["bytes"] / 1e6, 2), "MB", flush=True)
    if not (len(sys.argv) > 2 and sys.argv[2]):
        print(baue("mitte", "heil", OUT, grund=True)["name"])
