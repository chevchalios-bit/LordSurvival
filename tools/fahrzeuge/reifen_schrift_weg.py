"""Reifen-Markenschrift (Flanke) aus Basisfarbe und Normalkarte des Geländewagens entfernen (Lord-Regel: keine Logos/Schrift).
Die Flanke ist rotationssymmetrisch: Pixel im Schriftbereich kommen aus derselben Flanke, um 90° weitergedreht (dort keine Schrift).
Normalkarte: XY-Komponente mitdrehen. Aufruf: python3 reifen_schrift_weg.py <textures-ordner> <ausgabe-ordner>"""
import sys, os, numpy as np
from PIL import Image
src, out = sys.argv[1], sys.argv[2]
CX, CY, R0, R1 = 2689, 1019, 300, 408          # Mitte der Radflanke im 4K-Atlas, Ring mit Schrift
BEREICHE = [(-100, -10), (85, 175)]             # Winkel (Grad, Bild-y nach unten) mit Schrift
DREH = 90.0
def maske(h, w):
    y, x = np.mgrid[0:h, 0:w]; dx, dy = x - CX, y - CY
    r = np.hypot(dx, dy); a = np.degrees(np.arctan2(dy, dx))
    m = np.clip((r - R0) / 6, 0, 1) * np.clip((R1 - r) / 6, 0, 1)
    wa = np.zeros_like(r)
    for a0, a1 in BEREICHE: wa = np.maximum(wa, np.clip((a - a0) / 6, 0, 1) * np.clip((a1 - a) / 6, 0, 1))
    return (m * wa)[..., None]
def gedreht(arr):
    # Zielpixel bei Winkel θ bekommt den Wert bei θ+DREH (Quelle frei von Schrift)
    h, w = arr.shape[:2]; y, x = np.mgrid[0:h, 0:w]; dx, dy = x - CX, y - CY
    t = np.radians(DREH); sx = CX + dx * np.cos(t) - dy * np.sin(t); sy = CY + dx * np.sin(t) + dy * np.cos(t)
    sx = np.clip(np.round(sx).astype(int), 0, w - 1); sy = np.clip(np.round(sy).astype(int), 0, h - 1)
    return arr[sy, sx]
def bearbeite(name, normal=False):
    global CX, CY
    im = Image.open(os.path.join(src, name)); mode = im.mode; a = np.asarray(im.convert('RGB')).astype(np.float32)
    sub = a[CY - R1 - 10:CY + R1 + 10, CX - R1 - 10:CX + R1 + 10]
    # nur im Ausschnitt rechnen (Speicher)
    cx0, cy0 = CX, CY; CX, CY = R1 + 10, R1 + 10
    g = gedreht(sub)
    if normal:
        v = g[..., :2] / 127.5 - 1.0; t = np.radians(DREH)
        # Inhalt um DREH gedreht → Vektor in Bildkoordinaten (x rechts, y unten = −V) ebenso drehen
        x, y = v[..., 0], -v[..., 1]
        t = -t   # Vorzeichen per Nahtvergleich bestimmt (Abweichung an den Rändern < 3 statt ~27)
        xr = x * np.cos(t) + y * np.sin(t); yr = -x * np.sin(t) + y * np.cos(t)
        g[..., 0] = (xr + 1) * 127.5; g[..., 1] = (-yr + 1) * 127.5
    m = maske(*sub.shape[:2]); sub[:] = sub * (1 - m) + g * m
    CX, CY = cx0, cy0
    Image.fromarray(np.clip(a, 0, 255).astype(np.uint8)).save(os.path.join(out, name), quality=95)
os.makedirs(out, exist_ok=True)
import glob
N = 'gw_' if glob.glob(os.path.join(src, 'gw_*')) else 'niva_'
bearbeite(N + 'chassis_baseColor.jpeg'); bearbeite(N + 'chassis_normal.png', normal=True)
print('OK')
