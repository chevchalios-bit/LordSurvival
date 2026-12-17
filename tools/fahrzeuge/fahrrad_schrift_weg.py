"""Markenschrift und Wappen-Plaketten (goldene Schrift, rotes Schild) aus der Basisfarbe des Fab-Fahrrads entfernen.

Regel (Lord): keine Logos/Markenschrift an Modellen. Die Schrift liegt auf den dunklen Rahmenrohren, die in der UV-Karte
senkrecht stehen; sie verläuft längs des Rohrs. Maske = gesättigte warme Pixel (Gold/Rot) in dunkler Umgebung (Leder-Sattel
und Griffe sind selbst hell genug und bleiben), Füllung je Spalte linear zwischen den Pixeln über und unter der Maske
(Rohrfarbe ändert sich längs des Rohrs kaum) plus feines Rauschen aus der Nachbarspalte gegen glatte Flecken.

Aufruf als Modul: fill(PIL.Image) → (Image, Anzahl Pixel); als Skript: python3 fahrrad_schrift_weg.py <ein.png> <aus.png>
"""
import sys
import numpy as np
from PIL import Image, ImageFilter


def _blur(x, r):
    im = Image.fromarray(np.clip(x, 0, 255).astype(np.uint8))
    return np.asarray(im.filter(ImageFilter.BoxBlur(r))).astype(np.float32)


# Schriftstellen in der 4K-Basisfarbe (Pixel x0, y0, x1, y1), am Atlas abgelesen: Leder (Sattel/Griffe) und Messingteile
# liegen außerhalb und bleiben unberührt
KAESTEN = ((0, 520, 505, 1000), (1820, 1560, 1960, 2200), (3040, 1700, 3180, 2300))


def maske(a):
    r, g, b = a[..., 0], a[..., 1], a[..., 2]
    mx, mn = a.max(-1), a.min(-1)
    warm = (mx - mn > 30) & (r > 70) & (b < r * 0.65)
    k = np.zeros(warm.shape, bool); s = a.shape[1] / 4096
    for x0, y0, x1, y1 in KAESTEN: k[int(y0 * s):int(y1 * s), int(x0 * s):int(x1 * s)] = True
    warm &= k
    lum = a.mean(-1)
    umgebung = _blur(np.where(warm, 0, lum), 18)
    m = warm & (umgebung < 80)
    mi = Image.fromarray((m * 255).astype(np.uint8)).filter(ImageFilter.MaxFilter(7))
    return np.asarray(mi) > 0


def fill(im):
    a = np.asarray(im.convert('RGB')).astype(np.float32)
    m = maske(a)
    H, W, _ = a.shape
    out = a.copy()
    ys, xs = np.nonzero(m)
    for x in np.unique(xs):
        col = m[:, x]
        y = 0
        while y < H:
            if not col[y]:
                y += 1; continue
            y0 = y
            while y < H and col[y]: y += 1
            y1 = y                                  # Lauf [y0, y1)
            oben = a[y0 - 1, x] if y0 > 0 else a[min(y1, H - 1), x]
            unten = a[y1, x] if y1 < H else oben
            t = (np.arange(y0, y1) - y0 + 1) / (y1 - y0 + 1)
            out[y0:y1, x] = oben[None] * (1 - t[:, None]) + unten[None] * t[:, None]
    # Feinstruktur zurück: Hochpass aus 40 px weiter oben (gleiches Rohr, ohne Schrift)
    hp = a - _blur(a, 3)
    src = np.roll(hp, 40, 0); srcm = np.roll(m, 40, 0)
    src[srcm] = 0
    out[m] = np.clip(out[m] + np.clip(src[m], -12, 12), 0, 255)
    return Image.fromarray(out.astype(np.uint8)), int(m.sum())


if __name__ == '__main__':
    o, n = fill(Image.open(sys.argv[1]))
    o.save(sys.argv[2]); print('SCHRIFT_WEG', n)
