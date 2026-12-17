"""„4x4 Offroad“-Schriftzug auf den Fußmatten (Innenraum-Atlas) übermalen: Fläche aus derselben Matte daneben, weich überblendet.
Aufruf: python3 matten_logo_weg.py <textures-ordner> <ausgabe-ordner>"""
import sys, os
from PIL import Image, ImageDraw, ImageFilter
src, out = sys.argv[1], sys.argv[2]
FELDER = [((1125, 3405, 1385, 3705), (975, 3480)), ((2815, 3425, 3075, 3725), (2690, 3320))]   # (Kasten, Ecke einer schriftfreien 128er-Kachel derselben Matte)
os.makedirs(out, exist_ok=True)
for name in ('niva_interior_baseColor.jpeg', 'niva_interior_normal.png', 'niva_interior_metallicRoughness.png'):
    p = os.path.join(src, name)
    if not os.path.exists(p): continue
    im = Image.open(p); im.load(); mode = im.mode
    for (x0, y0, x1, y1), (kx, ky) in FELDER:
        k = im.crop((kx, ky, kx + 128, ky + 128))
        q = Image.new(im.mode, (x1 - x0, y1 - y0))
        for yy in range(0, y1 - y0, 128):
            for xx in range(0, x1 - x0, 128):
                q.paste(k.transpose(Image.FLIP_LEFT_RIGHT) if (xx // 128 + yy // 128) % 2 else k, (xx, yy))
        m = Image.new('L', q.size, 0); ImageDraw.Draw(m).rectangle((12, 12, q.size[0] - 12, q.size[1] - 12), fill=255)
        im.paste(q, (x0, y0), m.filter(ImageFilter.GaussianBlur(8)))
    im.save(os.path.join(out, name), quality=95)
print('OK')
