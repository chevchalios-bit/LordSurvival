"""Vorschautafel Wandsets: python tafel_wandset.py <art> <png-ordner> <ausgabe.jpg> [referenzbild]  (4 Zustaende x 5 Formen, Referenzfoto links)"""
import sys, os
from PIL import Image, ImageDraw
art, vdir, out = sys.argv[1:4]; ref = sys.argv[4] if len(sys.argv) > 4 else None
ZU = ["", "_verwittert", "_beschaedigt", "_zerstoert"]; FO = ["voll", "sockel", "ende", "ecke", "fenster"]
T = 230; hdr = 34; lab = 120
W = lab + T * len(ZU) + (T if ref else 0); H = hdr + T * len(FO)
im = Image.new("RGB", (W, H), (40, 42, 46)); d = ImageDraw.Draw(im)
for j, z in enumerate(ZU): d.text((lab + j * T + 8, 10), (z or "heil").strip("_"), fill=(235, 235, 235))
for i, f in enumerate(FO):
    d.text((8, hdr + i * T + T // 2), f, fill=(235, 235, 235))
    for j, z in enumerate(ZU):
        p = os.path.join(vdir, "ls_block_wandset_%s_%s_1x1%s.png" % (art, f, z))
        if os.path.exists(p):
            t = Image.open(p).convert("RGB"); w, h = t.size; s = int(min(w, h) * 0.66); t = t.crop(((w - s) // 2, int(h * 0.48 - s / 2), (w + s) // 2, int(h * 0.48 + s / 2))).resize((T, T)); im.paste(t, (lab + j * T, hdr + i * T))
if ref:
    r = Image.open(ref).convert("RGB"); r = r.resize((T, T)); im.paste(r, (lab + len(ZU) * T, hdr)); d.text((lab + len(ZU) * T + 8, 10), "Echtfoto-Referenz (CC0-Scan)", fill=(235, 235, 235))
    r2 = Image.open(ref).convert("RGB"); w, h = r2.size; r2 = r2.crop((w // 4, h // 4, w * 3 // 4, h * 3 // 4)).resize((T, T)); im.paste(r2, (lab + len(ZU) * T, hdr + T)); d.text((lab + len(ZU) * T + 8, hdr + T + 4), "Detail", fill=(255, 255, 255))
if im.width > 1600: im = im.resize((1600, int(im.height * 1600 / im.width)))
im.save(out, quality=86); print(out, im.size)
