"""Texturen der Zapfen (Megascans „Small Pine Cones“ über Fab, nur privat) ins Spielformat wie die Waldboden-Scans:
zapfen_albedo.webp 1024, zapfen_normal.webp 1024 (OpenGL, aus der Bump-Karte), zapfen_orm.webp 512 (R AO, G Rauheit 0,8, B 0) + .import.
Aufruf: python3 -I zapfen_texturen.py <Fab-Ordner Small_Pine_Cones_e905a3> <aus>"""
import os, sys
import numpy as np
from PIL import Image
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from jungfichten_umwandeln import speichern

q, aus = sys.argv[1], sys.argv[2]
k = os.path.join(q, "Small_Pine_Cones_phxuA_High_4K_")
speichern(Image.open(k + "BaseColor.jpg").convert("RGB"), os.path.join(aus, "zapfen_albedo.webp"), 1024)
b = np.asarray(Image.open(k + "Bump.jpg").convert("L").resize((1024, 1024), Image.LANCZOS)).astype(np.float32) / 255.0
gx = np.roll(b, -1, 1) - np.roll(b, 1, 1); gy = np.roll(b, -1, 0) - np.roll(b, 1, 0)
s = 6.0; n = np.dstack([-gx * s, gy * s, np.ones_like(b)]); n /= np.linalg.norm(n, axis=2, keepdims=True)
speichern(Image.fromarray(((n * 0.5 + 0.5) * 255).astype(np.uint8), "RGB"), os.path.join(aus, "zapfen_normal.webp"), 1024, normal=True)
ao = np.asarray(Image.open(k + "AO.jpg").convert("L").resize((512, 512), Image.LANCZOS))
orm = np.dstack([ao, np.full_like(ao, 204), np.zeros_like(ao)])
speichern(Image.fromarray(orm, "RGB"), os.path.join(aus, "zapfen_orm.webp"), 512, verlustfrei=True)
print("Zapfen-Texturen fertig")
