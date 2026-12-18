"""Poly-Haven-CC0-Materialien fuer Block-Generatoren, die in der Cloud laufen (Block-Bauer 2, 16.12.).
Quelle im Repo: quellen_cloud/polyhaven_tore_16-12/<id>_{diff,nor_gl,arm}_2k.jpg (CC0, Poly Haven, siehe QUELLEN.md).
arm = AO/Rauheit/Metall = ORM wie in glbbau. Nutzung: m = phmat.mat("painted_metal_shutter", 2.0)"""
import io, os, math
import numpy as np
from PIL import Image, ImageFilter
from glbbau import Mat

ROOT = os.path.join(os.path.dirname(os.path.abspath(__file__)), "..", "..", "quellen_cloud", "polyhaven_tore_16-12")
_cache = {}


def _jpg(im, n, q=86):
    if im.size[0] != n: im = im.resize((n, n), Image.LANCZOS)
    b = io.BytesIO(); im.convert("RGB").save(b, "JPEG", quality=q); return b.getvalue()


ROOT_BETON = os.path.join(os.path.dirname(ROOT), "polyhaven_beton_16-12")
ROOT_ALT = os.path.join(os.path.dirname(ROOT), "alt_texturen_cc0")
ROOT_MAUER = os.path.join(os.path.dirname(ROOT), "polyhaven_mauer_18-12")


# Lord 16.12. 18:42 "Das gruen war schon sehr geil, generell fuer Militaer": dunkles, warmes Khaki-Oliv der alten Bunkertore
# (Spielbild alt ~ RGB 55/57/48 im Tageslicht). Fester Ton fuer alle Militaer-/Bunker-/Einsatzbloecke (tint= mit dunkel ~0,7).
MILITAER_OLIV = (84, 78, 40)


def lade(pid):
    p = os.path.join(ROOT, pid + "_%s_2k.jpg")
    if not os.path.exists(p % "diff"): p = os.path.join(ROOT_BETON, pid + "_%s_2k.jpg")      # Beton-Scans liegen im Nachbarordner
    if not os.path.exists(p % "diff"): p = os.path.join(ROOT_ALT, pid + "_%s_2k.jpg")        # Originaltexturen alter Bloecke (CC0, Lord 16.12. 20:04)
    if not os.path.exists(p % "diff"): p = os.path.join(ROOT_MAUER, pid + "_%s_2k.jpg")      # Sandstein-Scans (Friedhofsmauer, 18.12.)
    return Image.open(p % "diff").convert("RGB"), Image.open(p % "nor_gl").convert("RGB"), Image.open(p % "arm").convert("RGB")


def spiegelkachel(al, nm, arm, box):
    """Fugenfreier Ausschnitt (box = x0,y0,x1,y1 als Anteil 0..1) 2x2 gespiegelt -> nahtlose Kachel ohne Plattenstoesse.
    Normalkarte: beim Spiegeln in x wird R, in y G invertiert (OpenGL-Normalen)."""
    W, H = al.size; b = (int(box[0] * W), int(box[1] * H), int(box[2] * W), int(box[3] * H))
    out = []
    for k, im in enumerate((al, nm, arm)):
        c = np.asarray(im.crop(b), np.float32)
        fx = c[:, ::-1].copy(); fy = c[::-1, :].copy(); fxy = c[::-1, ::-1].copy()
        if k == 1: fx[..., 0] = 255 - fx[..., 0]; fy[..., 1] = 255 - fy[..., 1]; fxy[..., 0] = 255 - fxy[..., 0]; fxy[..., 1] = 255 - fxy[..., 1]
        t = np.concatenate([np.concatenate([c, fx], 1), np.concatenate([fy, fxy], 1)], 0)
        out.append(Image.fromarray(np.clip(t, 0, 255).astype(np.uint8)).resize((W, H), Image.LANCZOS))
    return tuple(out)


def mat(pid, kachel_m, name=None, tint=None, ruhig=0.0, dunkel=1.0, n=1024, metal=1.0, rough=1.0, rough_add=0.0, rost_von=None, rost=0.0, grau=0.0, rost_fein=1, rost_ton=1.0, ausschnitt=None, flach=0.0, rost_flecken=0.0, saat=0, rost_farbe=None):
    """kachel_m = Kantenlaenge der Scan-Kachel in Metern (Echtmass aus Poly Haven 'dimensions').
    tint: Zielfarbe, Helligkeitsverlauf des Scans bleibt (Lack in anderer Farbe).
    ruhig 0..1: mischt die Albedo zur weichgezeichneten Fassung (weniger Rostflecken, heiler Zustand) - der Scan bleibt die Quelle.
    rost_von/rost: zweiter Scan (z. B. rusty_metal_02), dessen Rostanteil mit Gewicht rost ueberblendet wird (verwittert)."""
    key = (pid, kachel_m, name, tint, ruhig, dunkel, n, rough_add, rost_von, rost, grau, rost_fein, rost_ton, ausschnitt, flach, rost_flecken, saat, rost_farbe)
    if key in _cache: return _cache[key]
    al, nm, arm = lade(pid)
    if ausschnitt: al, nm, arm = spiegelkachel(al, nm, arm, ausschnitt)
    a = np.asarray(al, np.float32)
    if ruhig > 0:
        bl = np.asarray(al.filter(ImageFilter.GaussianBlur(24)), np.float32)
        a = a * (1 - ruhig) + bl * ruhig
    if flach > 0:          # Kontrast der Albedo zum Mittelwert hin daempfen (Pulverlack/Eloxal: Struktur bleibt, keine Flecken)
        mu = a.reshape(-1, 3).mean(0); a = mu + (a - mu) * (1 - flach)
    if tint is not None:
        lum = a.mean(axis=2, keepdims=True) / 255.0
        lum = lum / max(float(lum.mean()), 1e-3)
        a = np.clip(lum * np.array(tint, np.float32), 0, 255)
    if grau:
        g = a.mean(axis=2, keepdims=True); a = a * (1 - grau) + g * grau
    a = a * dunkel
    o = np.asarray(arm, np.float32).copy()
    if rost_von and rost > 0:
        ra, _, rarm = lade(rost_von)
        if rost_fein > 1:     # Rostbild mehrfach kacheln: feine Ansaetze statt grosser Tarnflecken
            k = int(rost_fein); sm = (al.size[0] // k, al.size[1] // k)
            ra = Image.fromarray(np.tile(np.asarray(ra.resize(sm)), (k, k, 1))); rarm = Image.fromarray(np.tile(np.asarray(rarm.resize(sm)), (k, k, 1)))
        r = np.asarray(ra.resize(al.size), np.float32) * rost_ton; rr = np.asarray(rarm.resize(al.size), np.float32)
        # Rostanteil = Abstand vom Grau (Saettigung Richtung Orange)
        sat = np.clip(((r[..., 0] - r[..., 2]) - 25) / 70.0, 0, 1)[..., None] * rost
        if rost_flecken > 0:  # nur einzelne grosse Rostflecken (Flaechenanteil ~rost_flecken), nahtlos kachelnd, wie die alten Bloecke
            rg = np.random.default_rng(saat); N = 256; yy, xx = np.mgrid[0:N, 0:N].astype(np.float32) / N
            f = np.zeros((N, N), np.float32)
            for _ in range(int(6 + 10 * rost_flecken)):                 # runde Flecken verschiedener Groesse, nahtlos (Wrap)
                cx, cy, rad = rg.random(), rg.random(), rg.uniform(0.05, 0.16) * (0.7 + rost_flecken)
                for ox in (-1, 0, 1):
                    for oy in (-1, 0, 1):
                        f += np.exp(-(((xx - cx - ox) ** 2) * rg.uniform(0.8, 1.25) + (yy - cy - oy) ** 2) / (2 * rad * rad))
            rau = np.asarray(Image.fromarray((rg.random((32, 32)) * 255).astype(np.uint8)).resize((N, N), Image.BICUBIC), np.float32) / 255
            f = f + 0.35 * (rau - 0.5)                                    # unregelmaessiger Rand
            f = np.asarray(Image.fromarray(np.clip(f / max(f.max(), 1e-3) * 255, 0, 255).astype(np.uint8)).resize(al.size, Image.BICUBIC), np.float32)
            thr = np.quantile(f, 1 - rost_flecken); mk = np.clip((f - thr) / (0.6 * max(f.std(), 1e-3)), 0, 1)[..., None] ** 0.8   # weicher Rand
            sat = mk * (0.65 + 0.35 * np.clip(sat / max(rost, 1e-3), 0, 1))   # runde wolkige Flecken (keine Scan-Laeufer), Scan-Struktur nur als Koernung
        if rost_farbe is not None: r = r * np.array(rost_farbe, np.float32)   # Rostton z. B. orange-braun wie alt
        a = a * (1 - sat) + r * sat
        o[..., 1:2] = o[..., 1:2] * (1 - sat) + rr[..., 1:2] * sat
        o[..., 2:3] = o[..., 2:3] * (1 - sat)
    o[..., 1] = np.clip(o[..., 1] + rough_add * 255, 0, 255)
    m = Mat(name or ("ls_ph_" + pid), pid, custom=(_jpg(Image.fromarray(np.clip(a, 0, 255).astype(np.uint8)), n),
                                                   _jpg(nm, n, 88), _jpg(Image.fromarray(o.astype(np.uint8)), max(256, n // 2))), metal=metal, rough=rough, uv=1.0 / kachel_m)
    m.noatlas = True
    _cache[key] = m
    return m


def lamellen_phase(pid, anzahl):
    """Lage der Lamellenfuge in der Scan-Kachel (0..1 in v), damit Geometrie-Lamellen genau auf den Scan-Lamellen sitzen."""
    d = np.asarray(Image.open(os.path.join(ROOT, pid + "_disp_2k.jpg")).convert("L"), np.float32)
    p = d.mean(1); F = np.fft.rfft(p - p.mean())
    ph = np.angle(F[anzahl])
    # cos(2 pi k v + ph) minimal bei v = (pi - ph) / (2 pi k)
    return float(((np.pi - ph) / (2 * np.pi)) % 1.0) / anzahl


def farbe(name, rgb, rough=0.6, metal=0.0, n=64):
    """Einfarbiges Material (Gummi, Kunststoff, Dichtung) - nur fuer kleine Teile ohne sichtbare Flaeche."""
    a = Image.new("RGB", (n, n), tuple(int(c) for c in rgb)); nm = Image.new("RGB", (n, n), (128, 128, 255))
    o = Image.new("RGB", (n, n), (255, int(rough * 255), int(metal * 255)))
    m = Mat(name, name, custom=(_jpg(a, n), _jpg(nm, n), _jpg(o, n)), metal=1.0, rough=1.0, uv=1.0)
    m.noatlas = True
    return m


MASCHE_S = 0.05 * math.sqrt(2.0)          # Maschendraht 50 mm: Abstand der Drahtlinien x +- y = k * s
MASCHE_T = 4 * MASCHE_S                   # Kachel 0,283 m = 4 Maschen (nahtlos)


def drahtmaske(name, tint=None, verw=False, draht_mm=2.8, n=1024, rough=0.45, metal=1.0):
    """Maschendraht-Geflecht (DIN EN 10223-6, Masche 50 mm, Draht 2,8 mm) als Alpha-Maske, Kachel MASCHE_T.
    Farbe/Struktur: verzinkt aus dem Scan metal_plate_02 (Zinkblumen), PVC-Variante per tint; verwittert mit Rost aus rusty_metal_02.
    Normalen: runder Draht quer zur Drahtrichtung; an Kreuzungen liegt abwechselnd ein Draht oben (AO am unteren)."""
    key = ("draht", name, tint, verw, draht_mm, n)
    if key in _cache: return _cache[key]
    T = MASCHE_T; px = T / n; r = draht_mm / 2000.0
    yy, xx = np.mgrid[0:n, 0:n].astype(np.float32) * px
    def dist(a):                          # Abstand zur naechsten Linie der Schar a (+1: x+y, -1: x-y), Vorzeichen
        q = (xx + a * yy) / MASCHE_S; f = q - np.round(q)
        return f * MASCHE_S / math.sqrt(2.0)
    dA, dB = dist(1.0), dist(-1.0)
    near_A = np.abs(dA) <= np.abs(dB)
    d = np.where(near_A, dA, dB)
    alpha = (np.abs(d) < r).astype(np.float32)
    t = np.clip(d / r, -1, 1)
    # Richtung quer zur Linie: Schar A (x+y=c) -> (1,1)/sqrt2, Schar B -> (1,-1)/sqrt2
    nx = np.where(near_A, 1.0, 1.0) / math.sqrt(2.0) * t; ny = np.where(near_A, 1.0, -1.0) / math.sqrt(2.0) * t
    nz = np.sqrt(np.clip(1 - nx ** 2 - ny ** 2, 0, 1))
    # Kreuzungen: Knoten bei Schnittpunkten; abwechselnd A/B oben (Flechtung) -> AO auf dem unteren Draht
    qa = np.round((xx + yy) / MASCHE_S); qb = np.round((xx - yy) / MASCHE_S)
    oben_A = ((qa + qb) % 2) == 0
    kreuz = np.clip(1 - np.minimum(np.abs(dA), np.abs(dB)).clip(0) / (r * 1.0), 0, 1) * np.clip(1 - np.maximum(np.abs(dA), np.abs(dB)) / (r * 2.2), 0, 1)
    unten = np.where(near_A, ~oben_A, oben_A)
    ao = 1 - 0.55 * kreuz * unten
    al, _, arm = lade("metal_plate_02")
    base = np.asarray(al.resize((n, n), Image.LANCZOS), np.float32)
    g = base.mean(axis=2, keepdims=True); base = base * 0.3 + g * 0.7
    if tint is not None:
        lum = g / max(float(g.mean()), 1e-3); base = np.clip(lum * np.array(tint, np.float32) * 0.6 + np.array(tint, np.float32) * 0.4, 0, 255)
    o = np.zeros((n, n, 3), np.float32); o[..., 0] = 255 * ao; o[..., 1] = rough * 255; o[..., 2] = metal * 255
    if verw:
        ra, _, _ = lade("rusty_metal_02")
        k = 3; sm = (ra.size[0] // k, ra.size[1] // k)
        rr = np.tile(np.asarray(ra.resize(sm), np.float32), (k, k, 1)); rr = np.asarray(Image.fromarray(rr.astype(np.uint8)).resize((n, n)), np.float32)
        sat = np.clip(((rr[..., 0] - rr[..., 2]) - 25) / 70.0, 0, 1)[..., None] * (0.55 if tint is None else 0.3)
        base = base * (1 - sat) + rr * 0.8 * sat; o[..., 1:2] = np.clip(o[..., 1:2] + 90 * sat, 0, 255); o[..., 2:3] = o[..., 2:3] * (1 - sat)
    base = base * (0.75 + 0.25 * ao[..., None])
    rgba = np.concatenate([np.clip(base, 0, 255), alpha[..., None] * 255], axis=2).astype(np.uint8)
    nm = np.stack([(nx * 0.5 + 0.5) * 255, (ny * 0.5 + 0.5) * 255, nz * 255], axis=2)
    nm[alpha < 0.5] = (128, 128, 255)
    b = io.BytesIO(); Image.fromarray(rgba, "RGBA").save(b, "PNG"); alb = b.getvalue()
    m = Mat(name, name, custom=(alb, _jpg(Image.fromarray(nm.astype(np.uint8)), n, 90), _jpg(Image.fromarray(o.astype(np.uint8)), n // 2)),
            metal=1.0, rough=1.0, alpha="mask", uv=1.0 / T, double=True)
    m.noatlas = True
    _cache[key] = m
    return m
