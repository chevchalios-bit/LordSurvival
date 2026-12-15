"""Pakete P2-P6 (Block-Bauer 15.12.2026): Rolltore (animiert), Leuchten, Tankstellen-Ausstattung, Werkstatt-Ausstattung, Schilder.
Fehlliste WS-03..16, TK-01/03-08/12, Rudis Werkstatt + Landtank. Aufruf: python p2_ausstattung.py [ausgabeordner] [P2 P3 P4 P5 P6]
Konvention wie P1: Ursprung unten Mitte, Wand/Tor in der Ebene z=0, Front +Z, 1 m = 1 Einheit, keine Emission."""
import math, sys, os, json, io
import numpy as np
from PIL import Image, ImageDraw, ImageFont
from glbbau import Mat, Mesh, write_glb
import p1_vordach_stuetzen as p1
ST, ST_ROST, ST_GRAU, DICHT, WB = p1.ST, p1.ST_ROST, p1.ST_GRAU, p1.DICHT, p1.WB
ACRYL = Mat("ls_acryl_milchig", "acrylglas_klar_verblasst", metal=0.0, alpha=0.55, double=True)
HOLZ = Mat("ls_holz_alt", "amt_holzvertaefelung_dunkel", metal=0.0)
BETON = Mat("ls_beton_grau", "jva_sichtbeton_schalung", metal=0.0)
_args = [a for a in sys.argv[1:] if not (len(a) == 2 and a[0] == "P")]
OUT = _args[0] if _args else r"I:\LordSurvival\_neue_bloecke\welle16_p2_p5_ausstattung\glb"
log = []


def fertig(name, m, **kw):
    r = write_glb(os.path.join(OUT, name + ".glb"), name, m, **kw)
    log.append(r)
    print(r["name"], r["dreiecke"], "Dreiecke", round(r["bytes"] / 1e6, 2), "MB", flush=True)


def rot_x(a): return np.array([[1, 0, 0], [0, math.cos(a), -math.sin(a)], [0, math.sin(a), math.cos(a)]])
def rot_y(a): return np.array([[math.cos(a), 0, math.sin(a)], [0, 1, 0], [-math.sin(a), 0, math.cos(a)]])
def rot_z(a): return np.array([[math.cos(a), -math.sin(a), 0], [math.sin(a), math.cos(a), 0], [0, 0, 1]])


def alles(m):
    """Markierung 'ab Anfang' fuer xform."""
    return ({k: 0 for k in m.prims}, 0)


def anhaengen(ziel, quelle):
    for mat_, d in quelle.prims.items():
        dd = ziel._p(mat_)
        i0 = len(dd["P"])
        dd["P"].extend(d["P"]); dd["N"].extend(d["N"]); dd["T"].extend(d["T"]); dd["I"].extend([i0 + k for k in d["I"]])
    ziel.cols.extend(quelle.cols)


# ---------- eigene Texturen (Schilder, Werkzeugwand) ----------
def _font(sz):
    for f in ("arialbd.ttf", "arial.ttf", "DejaVuSans-Bold.ttf"):
        try:
            return ImageFont.truetype(f, sz)
        except Exception:
            pass
    return ImageFont.load_default()


def _jpg(im, q=90):
    b = io.BytesIO(); im.convert("RGB").save(b, "JPEG", quality=q); return b.getvalue()


def flach_textur(bg, zeilen=(), fg=(235, 235, 225), rand=None, W=512, H=512, verwittert=True, seed=1):
    rng = np.random.default_rng(seed)
    im = Image.new("RGB", (W, H), bg); d = ImageDraw.Draw(im)
    if rand: d.rectangle([6, 6, W - 7, H - 7], outline=rand, width=10)
    n = len(zeilen)
    for i, z in enumerate(zeilen):
        sz = int(min(H * 0.8 / max(n, 1), W * 0.9 / max(len(z) * 0.62, 1)))
        f = _font(sz); w = d.textlength(z, font=f)
        d.text(((W - w) / 2, H * (i + 0.5) / n - f.size * 0.55), z, font=f, fill=fg)
    a = np.asarray(im, np.float32)
    if verwittert:
        noise = np.asarray(Image.fromarray((rng.random((max(H // 8, 2), max(W // 8, 2))) * 255).astype(np.uint8)).resize((W, H), Image.BICUBIC), np.float32) / 255.0
        a = a * (0.82 + 0.22 * noise[..., None]) * 0.96 + 6
        yy = np.linspace(0, 1, H)[:, None, None]; a = a * (1 - 0.18 * np.clip((yy - 0.7) * 3, 0, 1))
    img = Image.fromarray(np.clip(a, 0, 255).astype(np.uint8))
    return (_jpg(img), _jpg(Image.new("RGB", (W, H), (128, 128, 255))), _jpg(Image.new("RGB", (W, H), (255, 170, 0))))


def schild_mat(name, bg, zeilen=(), fg=(235, 235, 225), rand=None, seed=1, W=512, H=512):
    m = Mat(name, name, custom=flach_textur(bg, zeilen, fg, rand, W=W, H=H, seed=seed), metal=0.0, rough=0.8)
    m.fit = True
    return m


# ---------- Rolltor ----------
def rolltor(name, w, h, zustand="intakt", farbe=(0.55, 0.58, 0.50)):
    lam = Mat("ls_rolltor_lamelle", "stahl_verzinkt_rostadern", tint=farbe, tag="farbe")
    m = Mesh(); blatt = Mesh()
    x0, x1 = -w / 2, w / 2
    for sx in (x0 - 0.09, x1):
        m.box(ST_GRAU, sx, sx + 0.09, 0.0, h, -0.07, 0.09, ch=0.004)
        m.box(ST, sx, sx + 0.09, 0.0, h, 0.09, 0.105, ch=0.002, col=False)
    m.box(ST, x0 - 0.09, x1 + 0.09, 0.0, 0.03, -0.07, 0.09, ch=0.004, col=False)
    nl = int(round(h / 0.075)); lh = h / nl
    for i in range(nl):
        y = i * lh
        blatt.box(lam, x0 + 0.01, x1 - 0.01, y + 0.003, y + lh - 0.003, -0.012, 0.012, ch=0.003, col=(i % 6 == 0))
        blatt.box(lam, x0 + 0.01, x1 - 0.01, y + lh * 0.55, y + lh - 0.003, 0.012, 0.022, ch=0.002, col=False)
    blatt.box(ST_GRAU, x0 + 0.005, x1 - 0.005, 0.0, 0.07, -0.025, 0.04, ch=0.004)
    blatt.box(ST, -0.07, 0.07, 0.015, 0.045, 0.04, 0.062, ch=0.004, col=False)
    for x in np.linspace(x0 + 0.3, x1 - 0.3, 3):
        blatt.tube(ST_GRAU, (x, 0.0, 0.04), (x, 0.07, 0.04), 0.01, segs=8, col=False)
    blatt.box(DICHT, x0 + 0.5, x1 - 0.5, h * 0.62, h * 0.62 + 0.04, 0.012, 0.024, ch=0.0, col=False)
    if zustand == "intakt":
        fertig(name, m, parts={"blatt": blatt}, anims=[dict(name="open", node="blatt", times=[0, 1.8], values=[(0, 0, 0), (0, h - 0.1, 0)]),
                                                        dict(name="close", node="blatt", times=[0, 1.8], values=[(0, h - 0.1, 0), (0, 0, 0)])])
    elif zustand == "halboffen":
        blatt.xform(alles(blatt), rot_z(-0.06), (0.1, h * 0.45, 0))
        anhaengen(m, blatt); fertig(name, m)
    else:
        blatt.xform(alles(blatt), rot_x(-1.35) @ rot_z(0.12), (0.0, 0.3, 1.2))
        anhaengen(m, blatt); m.auf_boden(); fertig(name, m)


def rolltor_kasten(name, w):
    m = Mesh(); x0, x1 = -w / 2 - 0.09, w / 2 + 0.09
    m.box(ST_GRAU, x0, x1, 0.45, 1.0, -0.14, 0.18, ch=0.01)
    m.box(ST, x0 + 0.02, x1 - 0.02, 0.50, 0.92, 0.18, 0.2, ch=0.004, col=False)
    for x in np.linspace(x0 + 0.1, x1 - 0.1, 4):
        for y in (0.55, 0.88):
            m.tube(ST_GRAU, (x, y, 0.2), (x, y, 0.215), 0.012, segs=8, col=False)
    m.box(ST_GRAU, x0 - 0.02, x0, 0.43, 1.02, -0.16, 0.2, ch=0.003, col=False); m.box(ST_GRAU, x1, x1 + 0.02, 0.43, 1.02, -0.16, 0.2, ch=0.003, col=False)
    m.box(ST, x0, x1, 0.40, 0.45, -0.1, 0.14, ch=0.003, col=False)
    fertig(name, m)


# ---------- Leuchten ----------
def _schmutz_tex(art, seed=3, W=512):
    """Eigene Schmutztextur (Lampenregel, Lord 15.12.): 'glas' = leicht verschmutztes Lampenglas (Staubfilm, Wischspuren, Fliegenpunkte, Tropfstreifen),
    'gehaeuse' = Lampengehaeuse (dunkles Metall, Staub, Rostlaeufer, Fliegenpunkte)."""
    rng = np.random.default_rng(seed); yy, xx = np.mgrid[0:W, 0:W] / W
    def blur(n, r):
        f = np.fft.fft2(n); fx = np.fft.fftfreq(W)[:, None]; fy = np.fft.fftfreq(W)[None, :]
        return np.real(np.fft.ifft2(f * np.exp(-(fx ** 2 + fy ** 2) * (r * r) * 40)))
    wolke = blur(rng.normal(size=(W, W)), 14); wolke = (wolke - wolke.min()) / (np.ptp(wolke) + 1e-6)
    fein = blur(rng.normal(size=(W, W)), 2.5); fein = (fein - fein.min()) / (np.ptp(fein) + 1e-6)
    str_ = np.zeros((W, W))
    for x0 in rng.uniform(0, 1, 9):
        w = rng.uniform(0.004, 0.012); l = rng.uniform(0.3, 0.9); y0 = rng.uniform(0, 0.4)
        str_ += np.exp(-((xx - x0 - 0.01 * np.sin(yy * 20 + x0 * 9)) ** 2) / (w * w)) * np.clip((yy - y0) / 0.05, 0, 1) * np.clip((y0 + l - yy) / 0.2, 0, 1)
    pkt = np.zeros((W, W))
    for _ in range(70):
        px, py = rng.integers(0, W, 2); r = rng.integers(1, 3); pkt[max(0, py - r):py + r, max(0, px - r):px + r] = 1
    if art == "glas":
        dreck = np.clip(0.30 * wolke + 0.35 * fein * wolke + 0.45 * np.clip(str_, 0, 1) + 0.7 * pkt, 0, 1)
        base = np.array([205, 210, 200.]); dun = np.array([95, 88, 70.])
        a = base[None, None, :] * (1 - dreck[..., None]) + dun[None, None, :] * dreck[..., None]
        orm = np.stack([np.full((W, W), 255.), 70 + 120 * dreck, np.zeros((W, W))], -1)
    else:
        dreck = np.clip(0.35 * wolke + 0.3 * fein + 0.35 * np.clip(str_, 0, 1), 0, 1)
        base = np.array([52, 56, 60.]); rost = np.array([120, 66, 36.]); staub = np.array([112, 108, 98.])
        a = base[None, None, :] * (1 - 0.55 * fein[..., None]) + staub[None, None, :] * (0.35 * wolke[..., None] ** 2)
        a = a * (1 - np.clip(str_, 0, 1)[..., None] * 0.8) + rost[None, None, :] * (np.clip(str_, 0, 1)[..., None] * 0.8)
        a = a * (1 - pkt[..., None] * 0.7)
        orm = np.stack([np.full((W, W), 255.), 150 + 80 * dreck, np.full((W, W), 160.)], -1)
    img = Image.fromarray(np.clip(a, 0, 255).astype(np.uint8)); o = Image.fromarray(np.clip(orm, 0, 255).astype(np.uint8))
    return (_jpg(img), _jpg(Image.new("RGB", (W, W), (128, 128, 255))), _jpg(o))


GLAS_LAMPE = Mat("ls_lampenglas_schmutz", "ls_lampenglas_schmutz", custom=_schmutz_tex("glas"), metal=0.0, rough=0.4, alpha=0.38, double=True)   # durchsichtig, verschmutzt
LGEH = Mat("ls_lampengehaeuse_schmutz", "ls_lampengehaeuse_schmutz", custom=_schmutz_tex("gehaeuse", seed=5), metal=0.6, rough=0.7)
BIRNE = Mat("ls_gluehbirne_klar", "acrylglas_klar_verblasst", tint=(1.0, 0.93, 0.7), tag="farbe", metal=0.0, alpha=0.85, double=True)
FASSUNG = Mat("ls_fassung_messing", "stahl_verzinkt_rostadern", tint=(0.75, 0.6, 0.3), tag="farbe")
ROEHRE = Mat("ls_leuchtstoffroehre", "acrylglas_klar_verblasst", tint=(0.95, 0.97, 1.0), tag="farbe", metal=0.0, alpha=0.9, double=True)


def birne(m, x, y0, z, h=0.12, r=0.035):
    """Gluehbirne (Kegel zum Kolben) mit Messingfassung, Fuss bei y0, Kolben nach oben."""
    m.tube(FASSUNG, (x, y0, z), (x, y0 + 0.035, z), 0.017, segs=8, col=False)
    m.tube(BIRNE, (x, y0 + 0.035, z), (x, y0 + h, z), 0.017, segs=10, col=False, r1=r)
    m.tube(BIRNE, (x, y0 + h, z), (x, y0 + h + 0.012, z), r, segs=10, col=False, r1=0.004)


def hallenleuchte(name, zustand="intakt"):
    """Haengende Hallenleuchte: Reflektorwanne, zwei Leuchtstoffroehren in Fassungen, durchsichtige verschmutzte Abdeckung (Lord 15.12.)."""
    m = Mesh()
    for cx in (-0.5, 0.5): m.box(LGEH, cx - 0.06, cx + 0.06, 0.97, 1.0, -0.04, 0.04, ch=0.003)

    def lampe(kaputt=False):
        for sx in (-0.5, 0.5):
            for k in range(7):
                y = 0.96 - k * 0.04
                m.box(ST, sx - 0.006, sx + 0.006, y - 0.034, y, -0.012 if k % 2 == 0 else -0.003, 0.012 if k % 2 == 0 else 0.003, ch=0.002, col=False)
        m.box(LGEH, -0.6, 0.6, 0.675, 0.70, -0.08, 0.08, ch=0.004)                       # Reflektor-Rueckwand
        for z0, z1 in ((-0.08, -0.07), (0.07, 0.08)): m.box(LGEH, -0.6, 0.6, 0.65, 0.70, z0, z1, ch=0.002, col=False)
        for sx in (-0.6, 0.6): m.box(LGEH, sx - 0.01, sx + 0.01, 0.58, 0.70, -0.08, 0.08, ch=0.002, col=False)
        for sx in (-0.56, 0.56):
            for tz in (-0.03, 0.03): m.box(FASSUNG, sx - 0.012, sx + 0.012, 0.605, 0.65, tz - 0.012, tz + 0.012, ch=0.0, col=False)
        if not kaputt:
            for tz in (-0.03, 0.03): m.tube(ROEHRE, (-0.55, 0.625, tz), (0.55, 0.625, tz), 0.014, segs=8, col=False)
            m.box(GLAS_LAMPE, -0.58, 0.58, 0.585, 0.65, -0.068, 0.068, ch=0.0, col=False)    # Abdeckung als ein Netz
        for sx in (-0.2, 0.2, -0.45, 0.45):
            m.tube(ST, (sx, 0.68, -0.07), (sx, 0.70, -0.07), 0.006, segs=6, col=False)
    if zustand == "abgehaengt":
        mk = m.mark(); lampe(); m.xform(mk, rot_z(0.62), (0.55, -0.12, 0.0))
    else:
        lampe(zustand == "zerbrochen")
    if zustand == "zerbrochen":
        m.tube(ROEHRE, (-0.4, 0.64, 0.03), (-0.1, 0.62, 0.03), 0.014, segs=8, col=False)       # ein Roehrenrest steckt noch
        for k, sx in enumerate((-0.5, -0.1, 0.35, 0.52)):
            m.box(GLAS_LAMPE, sx, sx + 0.07, 0.585 - 0.03 * (k % 2), 0.60, -0.06, -0.01 + 0.02 * k, ch=0.0, col=False)   # Glasreste am Rand
    fertig(name, m)


def wandleuchte(name, zustand="intakt"):
    """Aussen-Wandleuchte: Wandplatte, Fassung mit Gluehbirne, durchsichtiger verschmutzter Glasschirm unter Schutzkorb."""
    m = Mesh()
    m.box(LGEH, -0.13, 0.13, 0.52, 0.80, 0.0, 0.02, ch=0.004)
    m.box(LGEH, -0.10, 0.10, 0.52, 0.56, 0.02, 0.10, ch=0.006); m.box(LGEH, -0.10, 0.10, 0.76, 0.80, 0.02, 0.10, ch=0.006)
    if zustand == "intakt":
        birne(m, 0.0, 0.575, 0.06, h=0.13, r=0.04)
        m.box(GLAS_LAMPE, -0.095, 0.095, 0.56, 0.76, 0.03, 0.115, ch=0.01, col=False)
    else:
        m.tube(FASSUNG, (0.0, 0.56, 0.06), (0.0, 0.595, 0.06), 0.017, segs=8, col=False)       # Birne fehlt
        for k, x in enumerate((-0.09, 0.03)): m.box(GLAS_LAMPE, x, x + 0.05, 0.56, 0.60 + 0.02 * k, 0.09, 0.10, ch=0.0, col=False)
    for k in range(5):
        x = -0.09 + k * 0.045
        if zustand == "zerbrochen" and k == 3: continue
        e = (x, 0.565, 0.14) if zustand == "intakt" else (x + 0.01 * k, 0.565, 0.12)
        e2 = (x, 0.755, 0.14) if zustand == "intakt" else (x + 0.01 * k, 0.755, 0.12)
        m.tube(LGEH, (x, 0.565, 0.10), e, 0.006, segs=6, col=False); m.tube(LGEH, (x, 0.755, 0.10), e2, 0.006, segs=6, col=False)
    m.tube(LGEH, (-0.1, 0.66, 0.135), (0.1, 0.66, 0.135), 0.006, segs=6, col=False)
    for sx in (-0.09, 0.09):
        for sy in (0.55, 0.77):
            m.tube(ST, (sx, sy, 0.02), (sx, sy, 0.028), 0.01, segs=6, col=False)
    m.tube(LGEH, (0.0, 0.52, 0.0), (0.0, 0.40, 0.0), 0.01, segs=6, col=False)
    fertig(name, m)


def einbauleuchte(name, zustand="intakt"):
    """Einbauleuchte (Vordach): Gehaeuse oben, Gluehbirne in Fassung, Glaszylinder durchsichtig und verschmutzt."""
    m = Mesh()
    m.tube(LGEH, (0, 0.92, 0), (0, 0.935, 0), 0.115, segs=24)
    m.tube(LGEH, (0, 0.915, 0), (0, 0.92, 0), 0.09, segs=24, col=False)
    m.tube(FASSUNG, (0, 0.905, 0), (0, 0.915, 0), 0.02, segs=8, col=False)
    if zustand == "intakt":
        m.tube(BIRNE, (0, 0.905, 0), (0, 0.84, 0), 0.02, segs=10, col=False, r1=0.04)
        m.tube(BIRNE, (0, 0.84, 0), (0, 0.83, 0), 0.04, segs=10, col=False, r1=0.004)
        m.tube(GLAS_LAMPE, (0, 0.915, 0), (0, 0.80, 0), 0.085, segs=24, col=False, caps=True)
    else:
        m.tube(GLAS_LAMPE, (0.06, 0.88, 0.02), (0.08, 0.915, 0.0), 0.02, segs=6, col=False)       # Glasrest, Birne fehlt
        m.tube(LGEH, (0.1, 0.80, 0.0), (0.0, 0.92, 0.0), 0.008, segs=6, col=False)
    m.box(LGEH, -0.14, 0.14, 0.935, 0.95, -0.14, 0.14, ch=0.004)
    for a in range(4):
        px, pz = 0.095 * math.cos(a * math.pi / 2 + 0.78), 0.095 * math.sin(a * math.pi / 2 + 0.78)
        m.tube(ST, (px, 0.935, pz), (px, 0.943, pz), 0.007, segs=6, col=False)
    fertig(name, m)


# ---------- Tankstellen-Ausstattung ----------
def preismast(name, tafel, zustand="intakt"):
    m = Mesh()
    m.box(ST_GRAU, -0.25, 0.25, 0.0, 0.04, -0.25, 0.25, ch=0.005)
    for sx in (-1, 1):
        for sz in (-1, 1):
            m.tube(ST, (sx * 0.19, 0.04, sz * 0.19), (sx * 0.19, 0.11, sz * 0.19), 0.014, segs=8, col=False)
    m.tube(ST, (0, 0.04, 0), (0, 4.15, 0), 0.09, segs=18)
    m.tube(ST_GRAU, (0, 0.04, 0), (0, 0.5, 0), 0.115, segs=18, col=False)
    m.box(ST_GRAU, -0.62, 0.62, 3.95, 4.95, -0.12, 0.12, ch=0.02)
    m.box(tafel, -0.57, 0.57, 4.0, 4.9, 0.12, 0.125, ch=0.0, col=False)
    m.box(tafel, -0.57, 0.57, 4.0, 4.9, -0.125, -0.12, ch=0.0, col=False)
    m.box(ST_GRAU, -0.65, 0.65, 4.95, 5.0, -0.14, 0.14, ch=0.006, col=False); m.box(ST_GRAU, -0.65, 0.65, 3.9, 3.95, -0.14, 0.14, ch=0.006, col=False)
    if zustand == "schief":
        m.xform(alles(m), rot_z(0.13)); m.auf_boden()
    elif zustand == "umgekippt":
        m.xform(alles(m), rot_x(-1.5)); m.auf_boden()
    fertig(name, m)


def preisstele(name, tafel, zustand="intakt"):
    m = Mesh()
    m.box(BETON, -0.45, 0.45, 0.0, 0.12, -0.2, 0.2, ch=0.01)
    for sx in (-0.4, 0.4):
        m.box(ST_GRAU, sx - 0.05, sx + 0.05, 0.12, 2.85, -0.05, 0.05, ch=0.008)
    m.box(ST_GRAU, -0.5, 0.5, 1.3, 2.9, -0.07, 0.07, ch=0.012)
    m.box(tafel, -0.45, 0.45, 1.35, 2.85, 0.07, 0.074, ch=0.0, col=False); m.box(tafel, -0.45, 0.45, 1.35, 2.85, -0.074, -0.07, ch=0.0, col=False)
    m.box(ST_GRAU, -0.52, 0.52, 2.9, 2.96, -0.09, 0.09, ch=0.005, col=False)
    if zustand == "beschaedigt":
        m.xform(alles(m), rot_z(-0.10) @ rot_x(0.05)); m.auf_boden()
    fertig(name, m)


def gasflaschenkaefig(name, zustand="intakt"):
    m = Mesh(); W, H, Dp = 3.0, 2.0, 0.9
    m.box(BETON, -W / 2 - 0.05, W / 2 + 0.05, 0.0, 0.1, -Dp / 2 - 0.05, Dp / 2 + 0.05, ch=0.01)
    for sx in np.linspace(-W / 2, W / 2, 4):
        for sz in (-Dp / 2, Dp / 2):
            m.box(ST_GRAU, sx - 0.03, sx + 0.03, 0.1, H, sz - 0.03, sz + 0.03, ch=0.004)
    for y in (0.15, 1.0, H - 0.03):
        m.box(ST_GRAU, -W / 2 - 0.03, W / 2 + 0.03, y, y + 0.04, -Dp / 2 - 0.03, -Dp / 2 + 0.03, ch=0.003, col=False)
        m.box(ST_GRAU, -W / 2 - 0.03, W / 2 + 0.03, y, y + 0.04, Dp / 2 - 0.03, Dp / 2 + 0.03, ch=0.003, col=False)
        for sx in (-W / 2, W / 2):
            m.box(ST_GRAU, sx - 0.03, sx + 0.03, y, y + 0.04, -Dp / 2, Dp / 2, ch=0.003, col=False)
    m.box(ST_GRAU, -W / 2, W / 2, H - 0.01, H + 0.03, -Dp / 2 - 0.04, Dp / 2 + 0.04, ch=0.004)
    xs = np.arange(-W / 2 + 0.1, W / 2, 0.1)
    for sz in (-Dp / 2, Dp / 2):
        xs2 = [x for x in xs if x < W / 2 - 1.1] if (sz > 0 and zustand == "aufgebrochen") else xs
        for x in xs2:
            m.tube(ST, (x, 0.2, sz), (x, H - 0.02, sz), 0.004, segs=5, col=False)
    for sx in (-W / 2, W / 2):
        for z in np.arange(-Dp / 2 + 0.1, Dp / 2, 0.1):
            m.tube(ST, (sx, 0.2, z), (sx, H - 0.02, z), 0.004, segs=5, col=False)
    fl = Mat("ls_gasflasche_rot", "stahl_verzinkt_rostadern", tint=(0.78, 0.22, 0.18), tag="farbe")
    pos = [(-1.15 + 0.5 * i, -0.2 + 0.4 * j) for j in range(2) for i in range(5)] if zustand != "leer" else []
    for k, (x, z) in enumerate(pos):
        if zustand == "aufgebrochen" and k in (2, 7): continue
        m.tube(fl, (x, 0.1, z), (x, 0.62, z), 0.15, segs=16, col=False); m.tube(fl, (x, 0.62, z), (x, 0.70, z), 0.08, segs=12, col=False, r1=0.04)
        m.tube(ST, (x, 0.70, z), (x, 0.76, z), 0.018, segs=8, col=False); m.box(ST, x - 0.05, x + 0.05, 0.74, 0.78, z - 0.01, z + 0.01, ch=0.002, col=False)
    if zustand == "aufgebrochen":
        mk = m.mark(); m.tube(fl, (0.2, 0.0, 0.0), (0.2, 0.52, 0.0), 0.15, segs=16, col=False); m.xform(mk, rot_z(1.5), (1.1, 0.16, 0.95))
    m.box(ST_GRAU, W / 2 - 1.1, W / 2 - 1.05, 0.15, 1.9, Dp / 2, Dp / 2 + 0.05, ch=0.003, col=False)
    if zustand != "aufgebrochen":
        m.box(ST_GRAU, W / 2 - 0.03, W / 2, 0.9, 1.0, Dp / 2 - 0.03, Dp / 2 + 0.06, ch=0.003, col=False); m.box(ST_ROST, W / 2 - 0.08, W / 2 - 0.02, 0.8, 0.92, Dp / 2 + 0.04, Dp / 2 + 0.07, ch=0.004, col=False)
    fertig(name, m)


def poller(name, farbe, zustand="intakt", hoehe=0.9):
    tints = {"rotweiss": (0.8, 0.3, 0.25), "gelb": (0.9, 0.78, 0.2), "verzinkt": None}
    stripe = Mat("ls_poller_" + farbe, "stahl_verzinkt_rostadern", tint=tints[farbe], tag="farbe" if tints[farbe] else "")
    m = Mesh()
    m.box(ST_GRAU, -0.12, 0.12, 0.0, 0.015, -0.12, 0.12, ch=0.003)
    m.tube(stripe, (0, 0.015, 0), (0, hoehe, 0), 0.075, segs=20)
    m.tube(ST_GRAU, (0, hoehe, 0), (0, hoehe + 0.01, 0), 0.08, segs=20, col=False)
    if farbe == "rotweiss":
        for y in (0.45, 0.72):
            m.tube(ST, (0, y, 0), (0, y + 0.12, 0), 0.0765, segs=20, col=False)
    if zustand == "schief": m.xform(alles(m), rot_z(0.28)); m.auf_boden()
    if zustand == "umgefahren": m.xform(alles(m), rot_z(1.45)); m.auf_boden()
    fertig(name, m)


def radstopper(name):
    m = Mesh(); m.box(BETON, -0.9, 0.9, 0.0, 0.12, -0.1, 0.1, ch=0.012)
    for x in (-0.6, 0.6):
        m.tube(ST, (x, 0.12, 0), (x, 0.135, 0), 0.025, segs=8, col=False)
    m.box(ST_ROST, -0.85, 0.85, 0.11, 0.125, -0.06, -0.03, ch=0.0, col=False)
    fertig(name, m)


def rammschutz(name):
    m = Mesh()
    m.tube(ST, (-0.5, 0.0, 0), (-0.5, 0.75, 0), 0.04, segs=12); m.tube(ST, (0.5, 0.0, 0), (0.5, 0.75, 0), 0.04, segs=12)
    m.tube(ST, (-0.5, 0.75, 0), (0.5, 0.75, 0), 0.04, segs=12)
    m.tube(ST, (-0.5, 0.4, 0), (0.5, 0.4, 0), 0.03, segs=10, col=False)
    for x in (-0.5, 0.5):
        m.box(ST_GRAU, x - 0.1, x + 0.1, 0.0, 0.012, -0.1, 0.1, ch=0.003, col=False)
    fertig(name, m)


# ---------- Werkstatt-Ausstattung ----------
def zaun_wellblech(name, form="gerade", zustand="intakt"):
    m = Mesh(); H = 2.0

    def pfosten(x, z=0.0):
        m.box(ST_GRAU, x - 0.04, x + 0.04, 0.0, H + 0.1, z - 0.04, z + 0.04, ch=0.006)
        for y in (0.4, 1.0, 1.6):
            m.tube(ST, (x, y, z + 0.04), (x, y, z + 0.055), 0.012, segs=8, col=False)

    def feld(xa, xb, luecke=False):
        for y0 in (0.0, 1.0):
            if luecke and y0 == 1.0:
                m.sheet(WB, xa, xa + 0.9, (y0, 0.03), (y0 + 1.0, 0.03)); continue
            m.sheet(WB, xa, xb, (y0, 0.03), (y0 + 1.0, 0.03))
        m.box(ST, xa, xb, 0.3, 0.36, -0.02, 0.0, ch=0.003, col=False); m.box(ST, xa, xb, 1.45, 1.51, -0.02, 0.0, ch=0.003, col=False)

    if form == "gerade":
        pfosten(-1.0); pfosten(1.0); feld(-1.0, 1.0, luecke=(zustand == "luecke"))
        if zustand == "flickwerk":
            for k, x in enumerate((-0.6, 0.35)):
                for j in range(4):
                    m.box(HOLZ, x - 0.3, x + 0.3, 0.55 + j * 0.12 + k * 0.5, 0.55 + j * 0.12 + 0.09 + k * 0.5, 0.045, 0.075, ch=0.004, col=False)
    elif form == "ecke":
        pfosten(-1.0); pfosten(1.0); feld(-1.0, 1.0)
        mk = m.mark(); feld(-1.0, 1.0); m.xform(mk, rot_y(-math.pi / 2), (1.0, 0, 1.0))
        pfosten(1.0, 1.0)
    else:
        pfosten(-1.0); pfosten(1.0); feld(-1.0, 1.0)
        m.tube(ST_GRAU, (1.0, 0.1, 0.0), (1.0, 1.6, 0.8), 0.025, segs=10)
        m.box(BETON, 0.8, 1.2, 0.0, 0.08, 0.6, 1.0, ch=0.01, col=False)
    if zustand == "umgekippt":
        m.xform(alles(m), rot_x(-1.45)); m.auf_boden()
    fertig(name, m)


def stahlregal(name, zustand="intakt", inhalt=False):
    m = Mesh(); W, H, T = 1.0, 2.0, 0.6
    for sx in (-W / 2 + 0.025, W / 2 - 0.025):
        for sz in (-T / 2 + 0.025, T / 2 - 0.025):
            m.box(ST_GRAU, sx - 0.025, sx + 0.025, 0.0, H, sz - 0.025, sz + 0.025, ch=0.004)
    for y in (0.15, 0.55, 0.95, 1.35, 1.75):
        m.box(ST, -W / 2, W / 2, y, y + 0.03, -T / 2, T / 2, ch=0.004)
        m.box(ST_GRAU, -W / 2, W / 2, y - 0.03, y, T / 2 - 0.02, T / 2, ch=0.002, col=False); m.box(ST_GRAU, -W / 2, W / 2, y - 0.03, y, -T / 2, -T / 2 + 0.02, ch=0.002, col=False)
    for k in range(3):
        m.tube(ST, (-W / 2 + 0.03, 0.15 + k * 0.6, -T / 2 + 0.03), (W / 2 - 0.03, 0.55 + k * 0.6, -T / 2 + 0.03), 0.006, segs=6, col=False)
    if inhalt:
        karton = Mat("ls_karton", "amt_holzvertaefelung_dunkel", tint=(1.5, 1.2, 0.8), tag="farbe", metal=0.0)
        rng = np.random.default_rng(7)
        for y in (0.18, 0.58, 0.98, 1.38):
            x = -W / 2 + 0.06
            while x < W / 2 - 0.2:
                w = rng.uniform(0.18, 0.3); h = rng.uniform(0.12, 0.3)
                m.box(karton, x, min(x + w, W / 2 - 0.05), y, y + h, -T / 2 + 0.06, T / 2 - 0.06, ch=0.004, col=False); x += w + 0.03
    if zustand == "umgekippt": m.xform(alles(m), rot_z(-1.4)); m.auf_boden()
    fertig(name, m)


def werkzeug_motiv():
    size = 1024; im = Image.new("RGB", (size, size), (66, 70, 70)); d = ImageDraw.Draw(im)
    for y in range(24, size, 48):
        for x in range(24, size, 48):
            d.ellipse([x - 6, y - 6, x + 6, y + 6], fill=(30, 32, 32))
    for x in range(80, 1000, 130):
        d.rounded_rectangle([x, 90, x + 30, 330], 12, outline=(236, 236, 226), width=5); d.ellipse([x - 22, 60, x + 52, 140], outline=(236, 236, 226), width=5)
        d.rectangle([x - 12, 520, x + 42, 580], outline=(236, 236, 226), width=5); d.line([x + 15, 580, x + 15, 800], fill=(236, 236, 226), width=5)
        d.polygon([(x - 10, 860), (x + 40, 860), (x + 30, 980), (x, 980)], outline=(236, 236, 226))
    a = np.asarray(im, np.float32); rng = np.random.default_rng(5)
    n = np.asarray(Image.fromarray((rng.random((size // 16, size // 16)) * 255).astype(np.uint8)).resize((size, size), Image.BICUBIC), np.float32) / 255
    img = Image.fromarray(np.clip(a * (0.85 + 0.2 * n[..., None]), 0, 255).astype(np.uint8))
    return Mat("ls_werkzeugwand_lochblech", "werkzeugwand", custom=(_jpg(img), _jpg(Image.new("RGB", (size, size), (128, 128, 255))), _jpg(Image.new("RGB", (size, size), (255, 150, 60)))), metal=0.4, rough=0.7)


def werkzeugwand(name, motiv, zustand="intakt"):
    m = Mesh()
    m.box(ST_GRAU, -1.0, 1.0, 0.0, 2.0, 0.0, 0.025, ch=0.004)
    m.box(motiv, -0.95, 0.95, 0.05, 1.95, 0.025, 0.027, ch=0.0, col=False)
    for x in np.linspace(-0.9, 0.9, 7):
        m.tube(ST, (x, 0.04, 0.027), (x, 0.04, 0.05), 0.01, segs=6, col=False); m.tube(ST, (x, 1.96, 0.027), (x, 1.96, 0.05), 0.01, segs=6, col=False)
    n = {"intakt": 13, "halb_leer": 6, "heruntergerissen": 13}[zustand]
    rng = np.random.default_rng(3)
    for k in range(n):
        x = -0.85 + 1.7 * (k % 7) / 6; y = 1.75 - 0.55 * (k // 7) - rng.uniform(0, 0.12); L = rng.uniform(0.22, 0.38)
        m.tube(ST, (x, y, 0.045), (x, y - L, 0.045), 0.011, segs=6, col=False)
        if k % 3 == 0: m.box(ST_GRAU, x - 0.035, x + 0.035, y - 0.045, y + 0.02, 0.035, 0.055, ch=0.004, col=False)
        else: m.box(ST_GRAU, x - 0.02, x + 0.02, y - L - 0.07, y - L, 0.035, 0.055, ch=0.004, col=False)
    if zustand == "heruntergerissen":
        m.xform(alles(m), rot_z(0.5), (0.5, 0.0, 0.0)); m.auf_boden()
    fertig(name, m)


def schweisstisch(name, zustand="intakt"):
    m = Mesh()
    m.box(ST, -1.0, 1.0, 0.86, 0.9, -0.5, 0.5, ch=0.004)
    for x in np.arange(-0.9, 0.95, 0.15):
        for z in np.arange(-0.4, 0.45, 0.15):
            m.tube(ST_GRAU, (x, 0.90, z), (x, 0.905, z), 0.025, segs=8, col=False)
    for sx in (-0.92, 0.92):
        for sz in (-0.42, 0.42):
            m.box(ST_GRAU, sx - 0.04, sx + 0.04, 0.0, 0.86, sz - 0.04, sz + 0.04, ch=0.005)
    m.box(ST_GRAU, -0.92, 0.92, 0.25, 0.29, -0.42, 0.42, ch=0.003, col=False)
    m.box(ST, -0.3, 0.3, 0.9, 1.5, -0.52, -0.5, ch=0.003); m.box(DICHT, -0.28, 0.28, 0.92, 1.48, -0.5, -0.49, ch=0.0, col=False)
    for x in (-0.75, 0.55):
        m.box(ST_GRAU, x - 0.06, x + 0.06, 0.9, 0.98, 0.0, 0.14, ch=0.004, col=False)
    m.tube(ST_ROST, (0.8, 0.9, 0.3), (0.8, 0.98, 0.3), 0.02, segs=8, col=False); m.tube(ST_GRAU, (0.8, 0.98, 0.3), (1.0, 0.7, 0.45), 0.012, segs=6, col=False)
    if zustand == "verbrannt": m.box(ST_ROST, -0.5, 0.0, 0.9, 0.905, -0.2, 0.2, ch=0.0, col=False)
    if zustand == "umgekippt": m.xform(alles(m), rot_z(1.5)); m.auf_boden()
    fertig(name, m)


def lichtband(name, zustand="intakt"):
    m = Mesh()
    m.box(ST_GRAU, -1.0, 1.0, 0.0, 0.06, -0.5, -0.45, ch=0.004); m.box(ST_GRAU, -1.0, 1.0, 0.0, 0.06, 0.45, 0.5, ch=0.004)
    for x in (-1.0, 0.0, 1.0):
        m.box(ST_GRAU, x - 0.03, x + 0.03, 0.0, 0.07, -0.5, 0.5, ch=0.004)
    for k, xa in enumerate((-0.97, 0.03)):
        if zustand == "loch" and k == 1:
            m.box(ACRYL, xa, xa + 0.4, 0.03, 0.045, -0.45, 0.45, ch=0.0, col=False); continue
        m.box(ACRYL, xa, xa + 0.94, 0.03, 0.045, -0.45, 0.45, ch=0.0, col=False)
        for x in np.arange(xa + 0.05, xa + 0.94, 0.1):
            m.box(ACRYL, x, x + 0.05, 0.045, 0.06, -0.45, 0.45, ch=0.0, col=False)
    fertig(name, m)


# ---------- Schilder (Textur austauschbar: Material 'ls_schild_motiv_*') ----------
def schild(name, form, bg, fg, zeilen, zustand="intakt", seed=1):
    mot = schild_mat("ls_schild_motiv", bg, zeilen, fg, rand=fg, seed=seed, W={"wand_3x1": 1024, "ausleger_2x1": 512, "hof_1x1": 512}[form], H={"wand_3x1": 320, "ausleger_2x1": 440, "hof_1x1": 420}[form])
    m = Mesh()
    if form == "wand_3x1":
        W, Hh, y0 = 3.0, 0.8, 0.1
        m.box(ST_GRAU, -W / 2, W / 2, y0, y0 + Hh, 0.0, 0.05, ch=0.01)
        m.box(mot, -W / 2 + 0.05, W / 2 - 0.05, y0 + 0.05, y0 + Hh - 0.05, 0.05, 0.052, ch=0.0, col=False)
        for x in np.linspace(-W / 2 + 0.1, W / 2 - 0.1, 7):
            for y in (y0 + 0.07, y0 + Hh - 0.07):
                m.tube(ST, (x, y, 0.052), (x, y, 0.06), 0.012, segs=8, col=False)
    elif form == "ausleger_2x1":
        m.box(ST_GRAU, -0.04, 0.04, 0.2, 1.0, 0.0, 0.1, ch=0.004)
        m.box(ST_GRAU, -0.04, 0.04, 0.85, 0.89, 0.0, 1.05, ch=0.004)
        m.tube(ST_GRAU, (0, 0.25, 0.05), (0, 0.87, 0.9), 0.015, segs=8, col=False)
        m.box(ST_GRAU, -0.03, 0.03, 0.24, 0.84, 0.3, 1.0, ch=0.01)
        m.box(mot, 0.03, 0.032, 0.29, 0.79, 0.35, 0.95, ch=0.0, col=False); m.box(mot, -0.032, -0.03, 0.29, 0.79, 0.35, 0.95, ch=0.0, col=False)
        for z in (0.4, 0.9):
            m.tube(ST, (0, 0.84, z), (0, 0.9, z), 0.006, segs=6, col=False)
    else:
        m.box(ST_GRAU, -0.04, 0.04, 0.0, 1.0, -0.04, 0.04, ch=0.006)
        m.box(ST_GRAU, -0.3, 0.3, 0.45, 0.95, 0.04, 0.06, ch=0.006)
        m.box(mot, -0.27, 0.27, 0.48, 0.92, 0.06, 0.062, ch=0.0, col=False)
        for x in (-0.24, 0.24):
            for y in (0.5, 0.9):
                m.tube(ST, (x, y, 0.062), (x, y, 0.07), 0.01, segs=6, col=False)
    if zustand == "schief":
        m.xform(alles(m), rot_z(0.13) if form != "ausleger_2x1" else rot_x(0.1)); m.auf_boden()
    elif zustand == "abgerissen":
        m.xform(alles(m), rot_x(-1.3)); m.auf_boden()
    fertig(name, m)


def pakete(sel):
    if "P2" in sel:
        rolltor("ls_block_rolltor_4x3", 4, 3); rolltor("ls_block_rolltor_7x4", 7, 4)
        rolltor("ls_block_rolltor_4x3_halboffen", 4, 3, "halboffen"); rolltor("ls_block_rolltor_4x3_ausgerissen", 4, 3, "ausgerissen")
        for w in (3, 4, 5, 7):
            rolltor_kasten(f"ls_block_rolltor_kasten_{w}x1", w)
    if "P3" in sel:
        hallenleuchte("ls_block_hallenleuchte_haengend_1x1"); hallenleuchte("ls_block_hallenleuchte_haengend_1x1_abgehaengt", "abgehaengt"); hallenleuchte("ls_block_hallenleuchte_haengend_1x1_zerbrochen", "zerbrochen")
        wandleuchte("ls_block_wandleuchte_aussen_1x1"); wandleuchte("ls_block_wandleuchte_aussen_1x1_zerbrochen", "zerbrochen")
        einbauleuchte("ls_block_vordach_einbauleuchte_1x1"); einbauleuchte("ls_block_vordach_einbauleuchte_1x1_zerbrochen", "zerbrochen")
    if "P4" in sel:
        lt = schild_mat("ls_preistafel_landtank", (30, 70, 120), ("LANDTANK 24H", "Diesel 1,64", "Super E10 1,71", "Propan 0,89"), (245, 240, 220), rand=(245, 200, 40), seed=2, W=512, H=400)
        gn = schild_mat("ls_preistafel_blank", (200, 200, 190), ("TANKSTELLE", "- , - -", "- , - -", "- , - -"), (60, 60, 60), rand=(60, 60, 60), seed=3, W=512, H=400)
        for nm, t in (("landtank", lt), ("blank", gn)):
            preismast(f"ls_block_preismast_{nm}_1x5", t); preisstele(f"ls_block_preisstele_{nm}_1x3", t)
        preismast("ls_block_preismast_landtank_1x5_schief", lt, "schief"); preismast("ls_block_preismast_landtank_1x5_umgekippt", lt, "umgekippt")
        preisstele("ls_block_preisstele_landtank_1x3_beschaedigt", lt, "beschaedigt")
        for z in ("intakt", "leer", "aufgebrochen"):
            gasflaschenkaefig("ls_block_gasflaschenkaefig_3x2" + ("" if z == "intakt" else "_" + z), z)
        for f in ("rotweiss", "gelb", "verzinkt"):
            poller(f"ls_block_poller_{f}_1x1", f)
        poller("ls_block_poller_rotweiss_1x1_schief", "rotweiss", "schief"); poller("ls_block_poller_rotweiss_1x1_umgefahren", "rotweiss", "umgefahren")
        radstopper("ls_block_radstopper_beton_2x1"); rammschutz("ls_block_rammschutz_buegel_1x1")
    if "P5" in sel:
        for f in ("gerade", "ecke", "ende"):
            zaun_wellblech(f"ls_block_zaun_wellblech_{f}_2x2", f)
        zaun_wellblech("ls_block_zaun_wellblech_gerade_2x2_luecke", "gerade", "luecke"); zaun_wellblech("ls_block_zaun_wellblech_gerade_2x2_flickwerk", "gerade", "flickwerk"); zaun_wellblech("ls_block_zaun_wellblech_gerade_2x2_umgekippt", "gerade", "umgekippt")
        stahlregal("ls_block_stahlregal_lager_1x2"); stahlregal("ls_block_stahlregal_lager_1x2_teile", inhalt=True); stahlregal("ls_block_stahlregal_lager_1x2_umgekippt", "umgekippt", True)
        mo = werkzeug_motiv()
        for z in ("intakt", "halb_leer", "heruntergerissen"):
            werkzeugwand("ls_block_werkzeugwand_2x2" + ("" if z == "intakt" else "_" + z), mo, z)
        for z in ("intakt", "verbrannt", "umgekippt"):
            schweisstisch("ls_block_schweisstisch_2x1" + ("" if z == "intakt" else "_" + z), z)
        lichtband("ls_block_oberlicht_lichtband_2x1"); lichtband("ls_block_oberlicht_lichtband_2x1_loch", "loch")
    if "P6" in sel:
        for nm, bg, fg in (("weiss", (225, 222, 210), (40, 50, 80)), ("blau", (35, 70, 120), (235, 235, 225)), ("gelb", (215, 180, 60), (40, 40, 40)), ("gruen", (50, 100, 70), (235, 235, 225)), ("rot", (150, 40, 35), (240, 230, 220))):
            schild(f"ls_block_schild_fassade_wand_3x1_{nm}", "wand_3x1", bg, fg, ("FIRMENNAME",), seed=len(nm))
            schild(f"ls_block_schild_fassade_ausleger_2x1_{nm}", "ausleger_2x1", bg, fg, ("FIRMA",), seed=len(nm) + 1)
            schild(f"ls_block_schild_hof_1x1_{nm}", "hof_1x1", bg, fg, ("HOF",), seed=len(nm) + 2)
        schild("ls_block_schild_fassade_wand_3x1_blau_schief", "wand_3x1", (35, 70, 120), (235, 235, 225), ("FIRMENNAME",), "schief")
        schild("ls_block_schild_fassade_wand_3x1_weiss_abgerissen", "wand_3x1", (225, 222, 210), (40, 50, 80), ("FIRMENNAME",), "abgerissen")
        schild("ls_block_schild_hof_1x1_gelb_schief", "hof_1x1", (215, 180, 60), (40, 40, 40), ("HOF",), "schief")
        schild("ls_block_schild_fassade_ausleger_2x1_rot_schief", "ausleger_2x1", (150, 40, 35), (240, 230, 220), ("FIRMA",), "schief")


if __name__ == "__main__":
    sel = [a for a in sys.argv[1:] if len(a) == 2 and a[0] == "P"] or ["P2", "P3", "P4", "P5", "P6"]
    pakete(sel)
    json.dump(log, open(os.path.join(os.path.dirname(OUT), "bauprotokoll_" + "_".join(sel) + ".json"), "w", encoding="utf-8"), indent=1)
    print(len(log), "Bloecke,", round(sum(r["bytes"] for r in log) / 1e6, 1), "MB")
