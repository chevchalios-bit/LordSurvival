"""Einzelbilder z0.png.. untereinander mit Beschriftung: python p50_tafel_zusammen.py <arbeitsordner> <ziel.jpg> <Beschriftung> ..."""
import sys
from PIL import Image, ImageDraw, ImageFont

ordner, ziel, *texte = sys.argv[1:]
f = ImageFont.truetype("arial.ttf", 17); fett = ImageFont.truetype("arialbd.ttf", 18)
s = Image.new("RGB", (480, 32 + len(texte) * 446), (28, 28, 28)); d = ImageDraw.Draw(s)
d.text((8, 6), "Blender-Vorschau, kein Spielbild", font=fett, fill=(255, 210, 60))
for i, t in enumerate(texte):
    y = 32 + i * 446
    d.text((8, y + 4), t, font=f, fill=(235, 235, 235)); s.paste(Image.open("%s/z%d.png" % (ordner, i)).convert("RGB"), (0, y + 26))
s.save(ziel, quality=86)
