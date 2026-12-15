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
