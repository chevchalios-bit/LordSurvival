"""P51 Innenputz der Klinker-Rueckseite (Master v19 Kap. 04d/13d) aus dem cc0-Scan "Broken Wall" (PBRPX, BlenderKit e5d3e731, CC0):
geweisster Putz mit Rissen und abgeplatzter Farbe. Aufruf: python p51_innenputz.py <ordner mit frag_albedo/frag_normal/frag_rough.jpg>
(die im .blend gepackten 2K-Bilder). Schreibt game/assets/materials/innenputz/ (1024 x 512, 1,48 x 0,71 m, kachelbar)."""
import os, sys
import numpy as np
from PIL import Image, ImageFilter

ZIEL = os.path.join(os.path.dirname(__file__), "..", "..", "game", "assets", "materials", "innenputz")
FELD = (250, 1530, 1790, 1945)      # weisse Wandflaeche des Scans ohne die ausgefransten Raender, etwa 1000 px je Meter
O = 60                              # Ueberblendung in Pixeln


def lies(q, k): return np.asarray(Image.open(os.path.join(q, "frag_%s.jpg" % k)).convert("RGB").crop(FELD), np.float32) / 255.0


def eben(a):
    """Grosse Helligkeitsverlaeufe des Scans herausnehmen (sonst stehen sie im Kachelraster als Streifen und Balken an der Wand)."""
    weich = np.asarray(Image.fromarray((a * 255).astype(np.uint8)).filter(ImageFilter.GaussianBlur(70)), np.float32) / 255.0
    return a * (a.reshape(-1, 3).mean(0) / np.maximum(weich, 0.05))


def ring(a, achse):
    """Rand der einen Seite in den der anderen blenden: Ergebnis ist um O kuerzer und kachelt."""
    a = np.moveaxis(a, achse, 0); w = np.linspace(0, 1, O)[:, None, None]
    aus = a[:-O].copy(); aus[:O] = a[-O:] * (1 - w) + a[:O] * w
    return np.moveaxis(aus, 0, achse)


def bild(a, normal=False):
    """Zwei Lagen: unten dieselbe Flaeche gespiegelt und um die halbe Breite versetzt."""
    a = ring(a, 1)
    b = np.roll(a[:, ::-1], a.shape[1] // 2, 1).copy()
    if normal: b[..., 0] = 1 - b[..., 0]
    w = np.linspace(0, 1, O)[:, None, None]; h = a.shape[0]
    aus = np.concatenate([a[:h - O], b[:h - O]], 0)
    aus[:O] = b[-O:] * (1 - w) + a[:O] * w
    aus[h - O:h] = a[-O:] * (1 - w) + b[:O] * w
    return aus


def speichern(a, name):
    Image.fromarray((np.clip(a, 0, 1) * 255 + 0.5).astype(np.uint8)).resize((1024, 512), Image.LANCZOS).save(os.path.join(ZIEL, name), quality=88)


if __name__ == "__main__":
    q = sys.argv[1]; os.makedirs(ZIEL, exist_ok=True)
    alb = bild(eben(lies(q, "albedo"))); speichern(alb, "innenputz_cc0_diff.jpg")
    n = bild(lies(q, "normal"), True) * 2 - 1; n /= np.linalg.norm(n, axis=2, keepdims=True); speichern(n * 0.5 + 0.5, "innenputz_cc0_nor_gl.jpg")
    speichern(bild(lies(q, "rough")), "innenputz_cc0_rough.jpg")
    lin = np.where(alb <= 0.04045, alb / 12.92, ((alb + 0.055) / 1.055) ** 2.4)
    print("ip_mittel (linear):", np.round(lin.reshape(-1, 3).mean(0), 4), "ip_mass:", alb.shape[1] / 1000, alb.shape[0] / 1000)
