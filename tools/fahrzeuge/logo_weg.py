"""Schrift/Logos aus einer Basisfarb-Textur entfernen: Maske (Helligkeit im Kasten) → Niederfrequenz-Füllung aus der Umgebung + Hochpass-Detail aus einer verschobenen, logofreien Fläche."""
import numpy as np
from PIL import Image, ImageFilter
def fill(im, box, thr, shift):
    a = np.asarray(im).astype(np.float32); H, W, _ = a.shape
    x0, y0, x1, y1 = [int(v * W) for v in box]
    lum = a[..., :3].mean(-1)
    m = np.zeros((H, W), bool); m[y0:y1, x0:x1] = lum[y0:y1, x0:x1] > thr
    mi = Image.fromarray((m * 255).astype(np.uint8)).filter(ImageFilter.MaxFilter(7)); m = np.asarray(mi) > 0
    w = (~m).astype(np.float32)
    def box1(x, r, ax):
        c = np.cumsum(np.pad(x, [(r + 1, r) if i == ax else (0, 0) for i in range(2)], mode='edge'), ax)
        return (np.take(c, range(2 * r + 1, c.shape[ax]), ax) - np.take(c, range(0, c.shape[ax] - 2 * r - 1), ax)) / (2 * r + 1)
    def blur(x, r):
        r = max(1, int(r * 0.8))
        for _ in range(3): x = box1(box1(x, r, 0), r, 1)
        return x
    num = np.stack([blur(np.ascontiguousarray(a[..., i] * w), 25) for i in range(3)], -1); den = blur(w, 25)[..., None]
    low = num / np.maximum(den, 1e-3)
    # Detail (Hochpass) aus verschobener, logofreier Fläche
    dx, dy = int(shift[0] * W), int(shift[1] * W)
    src = np.roll(a, (-dy, -dx), (0, 1)); srcm = np.roll(m, (-dy, -dx), (0, 1))
    hp = src - np.stack([blur(np.ascontiguousarray(src[..., i]), 6) for i in range(3)], -1)
    hp[srcm] = 0; hp = np.clip(hp, -35, 35)
    out = a.copy(); out[m] = np.clip(low[m] + hp[m], 0, 255)
    return Image.fromarray(out.astype(np.uint8)), int(m.sum())
