"""Allgemeine Vorschautafel: python tafel_bloecke.py <glb-ordner> <ausgabe.jpg> [Muster ...] -- rendert je Teil Oberansicht und Untersicht (Blender), schneidet zu, Raster mit Beschriftung."""
import sys, os, glob, subprocess
from PIL import Image, ImageDraw, ImageChops
src, out = sys.argv[1:3]; pats = sys.argv[3:]
BL = r"C:\Program Files\Blender Foundation\Blender 5.3\blender.exe"; HERE = os.path.dirname(os.path.abspath(__file__))
tmp = os.path.join(os.path.dirname(out), "_t"); os.makedirs(tmp, exist_ok=True)
files = sorted(f for f in glob.glob(os.path.join(src, "*.glb")) if not pats or any(p in os.path.basename(f) for p in pats))
sel = os.path.join(tmp, "sel"); os.makedirs(sel, exist_ok=True)
for f in glob.glob(sel + "/*"): os.remove(f)
import shutil
for f in files: shutil.copy(f, sel)
views = {"oben": "0.55", "unten": "-0.35"}
for k, el in views.items():
    d = os.path.join(tmp, k); os.makedirs(d, exist_ok=True)
    env = dict(os.environ, LS_STREIF="1", LS_RES="800", LS_ELEV=el)
    subprocess.run([BL, "-b", "-P", os.path.join(HERE, "vorschau_blender.py"), "--", sel, d], env=env, stdout=subprocess.DEVNULL, stderr=subprocess.DEVNULL)
T = 360; cols = 3
tiles = []
for f in files:
    n = os.path.basename(f)[:-4]
    for k in views:
        p = os.path.join(tmp, k, n + ".png")
        if not os.path.exists(p): continue
        im = Image.open(p).convert("RGB"); bg = Image.new("RGB", im.size, im.getpixel((2, 2))); bb = ImageChops.difference(im, bg).getbbox()
        if bb: pad = 14; im = im.crop((max(0, bb[0] - pad), max(0, bb[1] - pad), min(im.width, bb[2] + pad), min(im.height, bb[3] + pad)))
        s = min(T / im.width, T / im.height); im = im.resize((max(1, int(im.width * s)), max(1, int(im.height * s))), Image.LANCZOS)
        tiles.append((n.replace("ls_block_", "") + " " + k, im))
rows = (len(tiles) + cols - 1) // cols
sheet = Image.new("RGB", (cols * T, rows * (T + 18)), (40, 42, 46)); d = ImageDraw.Draw(sheet)
for i, (lab, im) in enumerate(tiles):
    x = (i % cols) * T; y = (i // cols) * (T + 18); d.text((x + 4, y + 3), lab, fill=(240, 240, 240)); sheet.paste(im, (x + (T - im.width) // 2, y + 18 + (T - im.height) // 2))
sheet.save(out, quality=86); print(out, sheet.size)
