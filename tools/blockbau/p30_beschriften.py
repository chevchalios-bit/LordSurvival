"""Beschriftet eine P30-Tafel (Namen unter den Modellen) und haengt optional ein Referenzfoto links an.
Aufruf: python p30_beschriften.py <tafel.png> <aus.jpg> [<referenz.jpg> "Quelle"]"""
import sys, json
from PIL import Image, ImageDraw, ImageFont

im = Image.open(sys.argv[1]).convert("RGB")
lab = json.load(open(sys.argv[1] + ".labels.json"))
d = ImageDraw.Draw(im)
try:
    f = ImageFont.truetype("/usr/share/fonts/truetype/dejavu/DejaVuSans.ttf", max(12, im.width // 110))
except OSError:
    f = ImageFont.load_default()
W, H = im.size
for x, y, n in lab:
    t = n.replace("ls_block_", "")
    tw = d.textlength(t, font=f)
    px, py = int(x * W - tw / 2), min(H - 22, int(y * H) + 6)
    d.rectangle([px - 3, py - 2, px + tw + 3, py + f.size + 3], fill=(20, 20, 24))
    d.text((px, py), t, fill=(255, 230, 120), font=f)
if len(sys.argv) > 3:
    ref = Image.open(sys.argv[3]).convert("RGB"); ref = ref.resize((int(ref.width * H / ref.height), H))
    out = Image.new("RGB", (ref.width + W, H)); out.paste(ref, (0, 0)); out.paste(im, (ref.width, 0))
    dd = ImageDraw.Draw(out); dd.rectangle([0, 0, ref.width, f.size + 8], fill=(20, 20, 24)); dd.text((6, 3), "Referenz: " + sys.argv[4], fill=(255, 255, 255), font=f)
    im = out
im.save(sys.argv[2], quality=90)
