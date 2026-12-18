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
TQ = ("fab-angeglichen:metal_plate_02 (mat_pfosten_* unbelegt, Ton auf Messwert 79/80/77), cc0:alu_profil_anthrazit_pulverlack (Kappe/Platte), "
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


def isolator(M, m, y, zf, kaputt=False):
    """Porzellan-Isolator wie alt: Halterstift, gerippte Glocke (3 Rippen) rotbraun matt, leicht schraeg zur Seite; gebrochen = Stumpf."""
    z0 = zf + PB / 2; d = np.array([-0.75, 0.0, 0.66]); d /= np.linalg.norm(d)        # wie alt: an der vorderen Kante schraeg zur Seite
    p = lambda t: tuple(np.array([-PB / 2 + 0.012, y, z0 - 0.012]) + d * t)
    M.tube(m["zink"], p(-0.005), p(0.02), 0.005, segs=6, caps=True, col=False)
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
    M.box(m["zink"], -PB / 2, PB / 2, 0.012, KNICK, zf - PB / 2, zf + PB / 2, ch=0.004, col=False)       # Pfosten unten (bis Knick)
    for i, y in enumerate(ISO):
        if y < KNICK: isolator(M, m, y, zf, kaputt_(i))
    oben = M.mark()                                                           # alles bis zur Drehung gehoert zum Oberteil
    M.box(m["zink"], -PB / 2, PB / 2, KNICK, HP, zf - PB / 2, zf + PB / 2, ch=0.004, col=False)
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
    if st:                                                                 # Rostlaeufer unter den Isolatoren und am Fuss (vorn)
        for i, y in enumerate(ISO):
            if st == 3 and y >= KNICK: continue
            for k in range(1 + (st > 1)):
                x = rng.uniform(-0.012, 0.012); L = rng.uniform(0.06, 0.16) * (1 + 0.3 * k); w = rng.uniform(0.004, 0.008)
                zz = zf + PB / 2 + 0.0008
                M.quad(m["laeufer"], (x - w, y - 0.012, zz), (x + w, y - 0.012, zz), (x + w * 0.2, y - 0.012 - L, zz), (x - w * 0.3, y - 0.012 - L * 0.9, zz), hint=np.array([0, 0, 1.0]))
        for sg in (1, -1):
            for k in range(3):
                x = rng.uniform(-0.035, 0.035); h = rng.uniform(0.04, 0.12); w = rng.uniform(0.006, 0.014); zz = zf + sg * (PB / 2 + 0.0008)
                M.quad(m["laeufer"], (x - w, 0.03, zz), (x + w, 0.03, zz), (x + w * 0.3, 0.03 + h, zz), (x - w * 0.4, 0.03 + h * 0.8, zz), hint=np.array([0, 0, sg]))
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
                  schaden_bei_strom=st < 2, quellen=["Poly Haven CC0 metal_plate_02, CC0 alu_profil_anthrazit_pulverlack (aus alten GLBs), Poly Haven CC0 rusty_metal_02"])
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
