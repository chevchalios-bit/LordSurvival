"""CC0-Materialien (ambientCG) fuer die Block-Generatoren: Mat-Fabrik mit Umfaerbung, Verwitterungs-Overlay und Groessenbegrenzung.
Quelle lokal: _quellen/texturen/ambientcg_cc0/entpackt/<ID>/<ID>_1K-JPG_*.jpg (CC0, siehe docs/LIZENZEN.md). Nutzung: m = cc0mat.mat("Concrete034", 2.0, "verwittert", tint=(200, 190, 180))"""
import io, os
import numpy as np
from PIL import Image
from glbbau import Mat
import pbr_tex as T

ROOT = "I:/LordSurvival/_quellen/texturen/ambientcg_cc0/entpackt/"
TEXN = 512
_cache = {}


def _jpg(im, q=82):
    if im.size[0] > TEXN: im = im.resize((TEXN, max(1, im.size[1] * TEXN // im.size[0])), Image.LANCZOS)
    b = io.BytesIO(); im.save(b, "JPEG", quality=q); return b.getvalue()


def mat(mid, kachel_m, zust="heil", tint=None, name=None, rough_add=0.0, strength=1.0, seed=0):
    """Mat aus ambientCG-ID. kachel_m = Kantenlaenge der Textur in Metern (Massstab). tint = Zielfarbe (Luminanz bleibt).
    zust 'verwittert': dunkler, fleckig, Schmutz- und Rostlaeufer (strength skaliert)."""
    key = (mid, kachel_m, zust, tint, rough_add, strength, seed)
    if key in _cache: return _cache[key]
    d = ROOT + mid + "/" + mid + "_1K-JPG_"
    al = Image.open(d + "Color.jpg").convert("RGB")
    nm = Image.open(d + "NormalGL.jpg").convert("RGB")
    ro = np.asarray(Image.open(d + "Roughness.jpg").convert("L"), np.float32)
    ao = np.asarray(Image.open(d + "AmbientOcclusion.jpg").convert("L"), np.float32) if os.path.exists(d + "AmbientOcclusion.jpg") else np.full_like(ro, 255)
    me = np.asarray(Image.open(d + "Metalness.jpg").convert("L"), np.float32) if os.path.exists(d + "Metalness.jpg") else np.zeros_like(ro)
    a = np.asarray(al, np.float32)
    if tint is not None:
        lum = np.asarray(al.convert("L"), np.float32) / 255.0
        lum = np.clip((lum - lum.min()) / max(lum.max() - lum.min(), 1e-3), 0, 1) ** 0.8
        a = (0.35 + 0.65 * lum)[..., None] * np.array(tint, np.float32)
    if zust == "verwittert":
        hh, ww = a.shape[:2]; n = max(hh, ww); rng = np.random.default_rng(1000 + seed + abs(hash(mid)) % 1000)
        dirt = np.clip(T._runs(rng, n, 30) * 0.7 + T._gradient_bottom(n, 2.5) * 0.45, 0, 1)[:hh, :ww]
        rust = (np.clip(T._runs(rng, n, 26), 0, 1) * (T._gradient_bottom(n, 1.2) + 0.2))[:hh, :ww]
        blot = (T._noise(rng, n, 10) * 0.6 + T._noise(rng, n, 40) * 0.4)[:hh, :ww]
        s = strength
        a = a * (1 - s * (0.5 - 0.65 * blot[..., None] + 0.5 * dirt[..., None])) * (1 - 0.2 * s)
        a = a * (1 - rust[..., None] * 0.5 * s) + np.array([110, 62, 32], np.float32) * (rust * 0.5 * s)[..., None]
        ro = np.clip(ro + dirt * 60 * s, 0, 255)
    ro = np.clip(ro + rough_add * 255, 0, 255)
    orm = Image.fromarray(np.stack([ao, ro, me], -1).astype(np.uint8))
    nm_ = name or ("ls_%s_%s%s%s" % (mid.lower(), int(kachel_m * 100), "_t%d" % (abs(hash(tint)) % 9999) if tint else "", "_v" if zust == "verwittert" else ""))
    m = Mat(nm_, mid, custom=(_jpg(Image.fromarray(np.clip(a, 0, 255).astype(np.uint8))), _jpg(nm, 85), _jpg(orm)), metal=1.0, rough=1.0, uv=1.0 / kachel_m)
    m.uxs = al.size[1] / al.size[0]          # nicht quadratische Quelle (Bricks097 2:1): u entsprechend stauchen, Ziegel bleiben im richtigen Seitenverhaeltnis
    _cache[key] = m; return m


def flach(rgb, name, rough=0.8, metal=0.0, n=32):
    """Einfarbige Flaeche (Riss, Fuge, Dunkelraum)."""
    key = ("flach", rgb, rough, metal)
    if key in _cache: return _cache[key]
    a = np.ones((n, n, 3), np.float32) * np.array(rgb, np.float32)
    nrm = np.zeros((n, n, 3), np.float32); nrm[..., 0] = 128; nrm[..., 1] = 128; nrm[..., 2] = 255
    orm = np.zeros((n, n, 3), np.float32); orm[..., 0] = 255; orm[..., 1] = rough * 255; orm[..., 2] = metal * 255
    f = lambda arr: _jpg(Image.fromarray(np.clip(arr, 0, 255).astype(np.uint8)), 90)
    m = Mat(name, name, custom=(f(a), f(nrm), f(orm)), metal=1.0, rough=1.0, uv=1.0)
    _cache[key] = m; return m



def ziegel_steine(mid="Bricks097", n=12):
    """Einzelne ganze Ziegel (Binder/Laeufer) aus ambientCG-Wand finden: Maske per Saettigung, Komponenten mit Seitenverhaeltnis ~4:1, ohne Mortar-/Kritzel-/Ziffernreste (helle Pixel im Stein). Liefert Boxen (x,y,w,h)."""
    from scipy import ndimage as ndi
    d = ROOT + mid + "/" + mid + "_1K-JPG_"
    im = np.asarray(Image.open(d + "Color.jpg").convert("RGB"), np.float32)
    mx, mn = im.max(2), im.min(2); sat = (mx - mn) / np.maximum(mx, 1); lum = im.mean(2)
    mask = ndi.binary_opening(sat > 0.34, iterations=2)
    lab, k = ndi.label(mask); out = []
    for i, sl in enumerate(ndi.find_objects(lab), 1):
        y0, y1, x0, x1 = sl[0].start, sl[0].stop, sl[1].start, sl[1].stop; w, h = x1 - x0, y1 - y0
        if y0 < 3 or x0 < 3 or y1 > im.shape[0] - 3 or x1 > im.shape[1] - 3: continue
        if not (88 <= w <= 135 and 22 <= h <= 32): continue
        m = lab[sl] == i
        if m.mean() < 0.80: continue
        inner = (m & ndi.binary_erosion(m, iterations=3)); reg = im[sl]; L = lum[sl]
        pix = L[inner]
        if inner.sum() < 800: continue
        from scipy import ndimage as ndi2
        ch = (reg[..., 0] - reg[..., 2]); hp = ndi2.gaussian_filter(ch, 2.0) - ndi2.gaussian_filter(ch, 7.0); lhp = ndi2.gaussian_filter(L, 2.0) - ndi2.gaussian_filter(L, 7.0)
        fleck = float(max(np.abs(hp[inner]).max() / 22.0, np.abs(lhp[inner]).max() / 16.0))      # runde Flecken (orange/hell), Bild-QS 15.12.
        if fleck > 1.3: continue
        hell = float((pix > np.percentile(pix, 50) + 60).mean()); sd = float(pix.std())     # Kritzel/Ziffern/Flechten: helle Ausreisser
        if hell > 0.006 or sd > 38: continue
        out.append((sd + 100 * hell, (x0 + 3, y0 + 3, w - 6, h - 6)))
    out.sort(key=lambda t: t[0]); return [b for _, b in out[:n]]

def ziegel_crops(mid, n=6, fenster=(88, 36), seed=0):
    """Findet n moeglichst fugenfreie Ziegelflaechen in einer ambientCG-Mauertextur (hohe Saettigung, geringe Streuung) -> Liste Boxen (x,y,w,h)."""
    if mid == "Bricks097" and fenster == (60, 20):          # Klinker: echte Einzelziegel statt Flaechenausschnitte (Bild-QS 15.12. 23:32)
        st = ziegel_steine(mid, max(n, 12))
        if len(st) >= 6: return st
    d = ROOT + mid + "/" + mid + "_1K-JPG_"
    im = np.asarray(Image.open(d + "Color.jpg").convert("RGB"), np.float32)
    mx, mn = im.max(2), im.min(2); sat = (mx - mn) / np.maximum(mx, 1)
    lum = im.mean(2); w, h = fenster; H, W = sat.shape
    cands = []
    for y in range(0, H - h, 6):
        for x in range(0, W - w, 6):
            s = sat[y:y + h, x:x + w]; l = lum[y:y + h, x:x + w]
            cands.append((s.mean() - 1.6 * s.std() - 0.004 * l.std() - 0.0025 * float(np.percentile(np.abs(l - l.mean()), 99)), x, y))
    cands.sort(reverse=True); out = []
    for sc, x, y in cands:
        if all(abs(x - a) > w or abs(y - b) > h for a, b, _, _ in out): out.append((x, y, w, h))
        if len(out) >= n: break
    return out


def crop_mat(mid, box, name, kante_m=0.24, tint=None, zust="heil"):
    """Mat aus einem Ausschnitt der ambientCG-Textur (eine einzelne Ziegelflaeche). Der Ausschnitt belegt 256x256 (kante_m x kante_m), die Flaeche (Ziegel 0,24 x 0,09 m) nutzt die untere linke Haelfte."""
    key = ("crop", mid, box, name, kante_m, tint, zust)
    if key in _cache: return _cache[key]
    if len(box) == 5:        # Quelle mit eigenem Namensschema (Megascans-Scan, Ordner + Praefix)
        x, y, w, h, pre = box; d = pre; ext = {} if pre.endswith("_1K-JPG_") else {"Color.jpg": "BaseColor.jpg", "NormalGL.jpg": "Normal.jpg", "Roughness.jpg": "Roughness.jpg", "AmbientOcclusion.jpg": "AO.jpg"}
    else:
        d = ROOT + mid + "/" + mid + "_1K-JPG_"; x, y, w, h = box; ext = {}
    def _open(f): return Image.open(d + ext.get(f, f))
    stein = ("ziegel" in name or "klinker" in name) and w >= 60 and w / h > 2.5      # Einzelziegel: Textur = ein ganzer Stein 256 x 80 (0,24 x 0,0733 m), UV je Stein von 0..1
    if not stein: x, y, w, h = x + 10, y + 6, w - 20, h - 12
    def cut(f, mode):
        if stein:
            im_ = _open(f).convert(mode).crop((x, y, x + w, y + h)).resize((256, 80), Image.LANCZOS)
            return im_.transpose(Image.FLIP_LEFT_RIGHT) if name.endswith("_f") else im_
        im = _open(f).convert(mode).crop((x, y, x + w, y + h)).resize((256, 108), Image.LANCZOS)
        full = Image.new(mode, (256, 256)); fl = im.transpose(Image.FLIP_TOP_BOTTOM)
        for k in range(3): full.paste(im if k % 2 == 0 else fl, (0, k * 108))
        return full
    a = np.asarray(cut("Color.jpg", "RGB"), np.float32)
    if ("ziegel" in name or "klinker" in name) and len(box) == 4:       # Albedo-Flecken (helle Punkte/Ringe der Quelle) entfernen: Hochpass-Ausreisser durch Tiefpass ersetzen (Bild-QS 15.12. 21:35)
        from scipy import ndimage as ndi
        lm = a.mean(2); lb = ndi.gaussian_filter(lm, 7); dev = lm - lb
        cdv = a[..., 0] - a[..., 2]; cdv = cdv - ndi.gaussian_filter(cdv, 7)
        mask = ndi.binary_dilation((np.abs(dev) > 7) | (np.abs(cdv) > 12), iterations=2); soft = ndi.gaussian_filter(mask.astype(np.float32), 1.5)[..., None]
        bl = np.stack([ndi.gaussian_filter(a[..., k], 5) for k in range(3)], -1)
        a = a * (1 - soft) + bl * soft
    if tint is not None:
        lum = a.mean(2, keepdims=True) / 255.0; a = np.clip(lum * 1.15 * np.array(tint, np.float32) + (a - a.mean(2, keepdims=True)) * 0.25, 0, 255)
    if zust != "heil": a = a * 0.8
    nm = cut("NormalGL.jpg", "RGB")
    if "ziegel" in name or "klinker" in name:       # Poren/Dellen der Quelle als runde Stempel sichtbar: Normalen zu 45 % abflachen (Bild-QS 15.12.)
        na = np.asarray(nm, np.float32); nm = Image.fromarray((na * 0.45 + np.array([128, 128, 255], np.float32) * 0.55).astype(np.uint8))
    ro = np.asarray(cut("Roughness.jpg", "L"), np.float32)
    ao = np.asarray(cut("AmbientOcclusion.jpg", "L"), np.float32) if os.path.exists(d + ext.get("AmbientOcclusion.jpg", "AmbientOcclusion.jpg")) else np.full_like(ro, 255)
    if "ziegel" in name or "klinker" in name: ro = np.maximum(ro, 0.62 * 255)        # keine Plastik-/Nass-Glanzpunkte (Bild-QS 15.12.): Rauheit >= 0,62
    orm = Image.fromarray(np.stack([ao, ro, np.zeros_like(ro)], -1).astype(np.uint8))
    m = Mat(name, name, custom=(_jpg(Image.fromarray(a.astype(np.uint8)), 90), _jpg(nm, 90), _jpg(orm, 90)), metal=1.0, rough=1.0, uv=1.0 / kante_m)
    m.brick = stein; m.uvv = 1.0 / 0.0733 if stein else None
    _cache[key] = m; return m


def plank_crops(mid, n=5, trim=4):
    """Zeilen einzelner Bretter (Hoehe, y0) aus einer Bretterwand-Textur: Luminanzminima = Fugen."""
    d = ROOT + mid + "/" + mid + "_1K-JPG_"
    lum = np.asarray(Image.open(d + "Color.jpg").convert("L"), np.float32).mean(1)
    k = np.ones(5) / 5; sm = np.convolve(lum, k, "same"); H = len(sm)
    mins = [i for i in range(3, H - 3) if sm[i] < sm[i - 3:i + 4].min() + 1e-6 and sm[i] < sm.mean() * 0.8]
    segs = []; last = 0
    for i in mins:
        if i - last >= 30: segs.append((last + trim, i - last - 2 * trim))
        last = i
    segs.sort(key=lambda s: -s[1]); return sorted(segs[:n])


def plank_mat(mid, seg, name, tint=None, zust="heil", breite_m=1.0, hoehe_m=0.135):
    """Mat fuer ein Brett (Breite 1 m x Hoehe 0,135 m aus einer Texturzeile), nicht quadratisch."""
    key = ("plank", mid, seg, name, tint, zust)
    if key in _cache: return _cache[key]
    d = ROOT + mid + "/" + mid + "_1K-JPG_"; y, h = seg; W = 1024; Hh = int(W * hoehe_m / breite_m)
    def cut(f, mode): return Image.open(d + f).convert(mode).crop((0, y, W, y + h)).resize((W, Hh), Image.LANCZOS)
    a = np.asarray(cut("Color.jpg", "RGB"), np.float32)
    if tint is not None:
        lum = a.mean(2, keepdims=True) / 255.0; a = np.clip(lum * 1.2 * np.array(tint, np.float32) + (a - a.mean(2, keepdims=True)) * 0.35, 0, 255)
    if zust != "heil": a = a * 0.85
    nm = cut("NormalGL.jpg", "RGB")
    if "ziegel" in name or "klinker" in name:       # Poren/Dellen der Quelle als runde Stempel sichtbar: Normalen zu 45 % abflachen (Bild-QS 15.12.)
        na = np.asarray(nm, np.float32); nm = Image.fromarray((na * 0.45 + np.array([128, 128, 255], np.float32) * 0.55).astype(np.uint8))
    ro = np.asarray(cut("Roughness.jpg", "L"), np.float32)
    ao = np.asarray(cut("AmbientOcclusion.jpg", "L"), np.float32) if os.path.exists(d + "AmbientOcclusion.jpg") else np.full_like(ro, 255)
    orm = Image.fromarray(np.stack([ao, ro, np.zeros_like(ro)], -1).astype(np.uint8))
    m = Mat(name, name, custom=(_jpg(Image.fromarray(a.astype(np.uint8)), 90), _jpg(nm, 90), _jpg(orm, 90)), metal=1.0, rough=1.0, uv=1.0 / breite_m)
    _cache[key] = m; return m
