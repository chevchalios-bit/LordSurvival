"""P50 Bruchgrund-Karten (Master v19 Kap. 04d/13d) aus dem cc0-Scan "Concrete fragments" (PBRPX, BlenderKit 70d75ee7, CC0).
Aufruf: python p50_bruchkarte.py <albedo.jpg> <normal.jpg>  (die im .blend gepackten 2K-Bilder; Fragment 01).
Ausschnitt aus der mittleren UV-Insel, kachelbar ueberblendet, Normalen verstaerkt; Albedo auf die mittlere Farbe von concrete_wall_007 gebracht."""
import os, sys
import numpy as np
from PIL import Image

ZIEL = os.path.join(os.path.dirname(__file__), "..", "..", "game", "assets", "materials", "beton")
FELD = (750, 1100, 1390, 1740)


def lies(pfad): return np.asarray(Image.open(pfad).convert("RGB").crop(FELD), np.float32) / 255.0


def kachel(a):
    """Jede Achse mit ihrer um die halbe Breite verschobenen Kopie ueberblenden (Rand kommt aus der Mitte)."""
    for achse in (0, 1):
        n = a.shape[achse]; w = np.clip((np.abs(np.arange(n) - (n - 1) / 2) / (n / 2) - 0.6) / 0.4, 0, 1)
        w = w.reshape([-1 if i == achse else 1 for i in range(3)])
        a = a * (1 - w) + np.roll(a, n // 2, achse) * w
    return a


def speichern(a, name): Image.fromarray((np.clip(a, 0, 1) * 255 + 0.5).astype(np.uint8)).resize((512, 512), Image.LANCZOS).save(os.path.join(ZIEL, name), quality=88)


alb = kachel(lies(sys.argv[1]))
grau = alb.mean(2, keepdims=True); alb = grau + (alb - grau) * 0.35
ref = np.asarray(Image.open(os.path.join(ZIEL, "concrete_wall_007_diff_2k.jpg")).convert("RGB"), np.float32).reshape(-1, 3).mean(0) / 255.0
speichern(ref + (alb - alb.reshape(-1, 3).mean(0)) * 1.25, "bruch_fragment_cc0_diff.jpg")
n = kachel(lies(sys.argv[2])) * 2 - 1
n[..., :2] *= 1.6
n /= np.linalg.norm(n, axis=2, keepdims=True)
speichern(n * 0.5 + 0.5, "bruch_fragment_cc0_nor_gl.jpg")
