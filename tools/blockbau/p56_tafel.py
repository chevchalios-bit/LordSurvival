"""Kleine Tafel aus der pbr_vorschau-Rohdatei zu p56 (3 Szenen je 640x640). Aufruf: python p56_tafel.py <roh.png> <ziel.jpg>"""
import sys
from PIL import Image, ImageDraw, ImageFont
R = Image.open(sys.argv[1]).convert("RGB")
t = [R.crop((0, 94 + i * 684, 640, 94 + i * 684 + 640)).resize((400, 400), Image.LANCZOS) for i in range(6)]
C = Image.new("RGB", (1220, 884), (20, 20, 20)); d = ImageDraw.Draw(C); f = ImageFont.truetype("arialbd.ttf", 17)
d.text((10, 8), "Blender-Vorschau, kein Spielbild - Stahlbeton-MUSTER p56 (Flaechenalterung kommt im Spiel aus dem Welt-Shader)", font=f, fill=(255, 220, 80))
felder = [("heil (Spielblock)", t[0]), ("verwittert: Stab rostet frei", t[1]), ("verwittert nah", t[4]), ("heil (Spielblock)", t[2]), ("beschaedigt: Matte im Bruch", t[3]), ("beschaedigt nah", t[5])]
for i, (titel, bild) in enumerate(felder):
    x, y = (i % 3) * 410, 36 + (i // 3) * 424
    d.text((x + 8, y + 2), titel, font=f, fill=(150, 200, 255)); C.paste(bild, (x, y + 24))
C.save(sys.argv[2], quality=86)
