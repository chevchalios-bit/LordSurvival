import math, random
from PIL import Image, ImageDraw, ImageFont, ImageFilter, ImageChops
B = Image.open('/home/user/lordsurvival/game/assets/fahrzeuge/motorrad/motorrad_m01_basecolor.jpg').convert('RGB')
W = B.width
# Rest des entfernten Graffitos (dunkle Flecken links) glätten
_bx = (1150, 1240, 1250, 1350)
_src = B.crop((_bx[0]-100, _bx[1], _bx[2]-100, _bx[3]))
_m = Image.new('L', (_bx[2]-_bx[0], _bx[3]-_bx[1]), 0); ImageDraw.Draw(_m).ellipse([0, 0, _m.width, _m.height], fill=255)
B.paste(_src, (_bx[0], _bx[1]), _m.filter(ImageFilter.GaussianBlur(12)))
X0, Y0, X1, Y1 = int(0.555*W), int(0.565*W), int(0.735*W), int(0.71*W)
CX, CY = (X0+X1)//2, (Y0+Y1)//2
FB = '/usr/share/fonts/truetype/dejavu/DejaVuSans-Bold.ttf'; FS = '/usr/share/fonts/truetype/dejavu/DejaVuSerif-Bold.ttf'
def noise(seed, scale, size=(W, W)):
    r = random.Random(seed); small = Image.new('L', (size[0]//scale, size[1]//scale))
    small.putdata([r.randint(0, 255) for _ in range(small.width*small.height)])
    return small.resize(size, Image.BICUBIC)
def wear(alpha, seed, chip=0.35, fade=0.85):
    n1 = noise(seed, 24); n2 = noise(seed+1, 6)
    m = ImageChops.add(n1, n2, scale=2.0)
    thr = int(255*chip)
    keep = m.point(lambda v: 255 if v > thr else 0).filter(ImageFilter.GaussianBlur(1.2))
    a = ImageChops.multiply(alpha, keep)
    return a.point(lambda v: int(v*fade))
def comp(layer_rgb, alpha, name):
    # Tank-UV liegt quer: Motiv um 90° drehen, damit es vom Fahrer aus aufrecht steht (Render-Prüfung)
    layer_rgb = layer_rgb.rotate(90, resample=Image.BICUBIC, center=(CX, CY)); alpha = alpha.rotate(90, resample=Image.BICUBIC, center=(CX, CY))
    out = B.copy(); out.paste(layer_rgb, (0, 0), alpha)
    out.save(f'tank/m01_{name}.png')
# 1) Rabe im Flug, handgemalt, schwarz
def rabe():
    a = Image.new('L', (W, W)); d = ImageDraw.Draw(a)
    s = 1.0
    pts = []
    # Körper + Flügel als Polygon (eigene Silhouette, oben-Ansicht, Flügel ausgebreitet)
    wing = [(-150,-10),(-120,-40),(-80,-55),(-40,-45),(-15,-25),(0,-60),(15,-25),(40,-45),(80,-55),(120,-40),(150,-10),
            (125,-12),(130,5),(105,-2),(108,15),(80,5),(80,22),(50,8),(25,15),(12,60),(20,95),(0,80),(-20,95),(-12,60),(-25,15),(-50,8),(-80,22),(-80,5),(-108,15),(-105,-2),(-130,5),(-125,-12)]
    d.polygon([(CX+x*s, CY+y*s) for x, y in wing], fill=255)
    d.ellipse([CX-12, CY-80, CX+12, CY-52], fill=255)          # Kopf
    d.polygon([(CX-5, CY-78), (CX+5, CY-78), (CX, CY-100)], fill=255)   # Schnabel
    a = a.filter(ImageFilter.GaussianBlur(1.5))
    # heller, grob gepinselter Grund (Knochenweiß), damit der schwarze Rabe auf dem dunklen Tank sichtbar ist
    g = Image.new('L', (W, W)); dg = ImageDraw.Draw(g); r = random.Random(3)
    for _ in range(60):
        x = CX + r.randint(-150, 150); y = CY + r.randint(-95, 95); dg.ellipse([x-38, y-30, x+38, y+30], fill=255)
    g = ImageChops.multiply(g.filter(ImageFilter.GaussianBlur(6)), Image.new('L', (W, W), 0).point(lambda v: 0))
    g = Image.new('L', (W, W)); ImageDraw.Draw(g).ellipse([CX-165, CY-118, CX+165, CY+118], fill=255)
    g = ImageChops.multiply(g.filter(ImageFilter.GaussianBlur(14)), noise(12, 10).point(lambda v: 255 if v > 60 else 90))
    col = Image.new('RGB', (W, W), (190, 180, 158))
    col.paste((16, 15, 17), (0, 0), a)
    comp(col, wear(ImageChops.lighter(g, a), 11, 0.30, 0.9), 'rabe')
# 2) Club-Abzeichen „Rabenmark Rider“
def abzeichen():
    a = Image.new('L', (W, W)); col = Image.new('RGB', (W, W), (0, 0, 0)); d = ImageDraw.Draw(a); dc = ImageDraw.Draw(col)
    r = 118
    for rr, c in ((r, (150, 138, 110)), (r-10, (25, 24, 26)), (r-44, (150, 138, 110)), (r-50, (25, 24, 26))):
        d.ellipse([CX-rr, CY-rr, CX+rr, CY+rr], fill=255); dc.ellipse([CX-rr, CY-rr, CX+rr, CY+rr], fill=c)
    f = ImageFont.truetype(FS, 22)
    def bogen(text, rad, start, end, top=True):
        n = len(text)
        for i, ch in enumerate(text):
            ang = math.radians(start + (end-start)*i/max(1, n-1))
            x, y = CX + rad*math.cos(ang), CY + rad*math.sin(ang)
            g = Image.new('L', (40, 40)); ImageDraw.Draw(g).text((20, 20), ch, font=f, fill=255, anchor='mm')
            rot = -math.degrees(ang) - 90 if top else -math.degrees(ang) + 90
            g = g.rotate(rot, resample=Image.BICUBIC)
            col.paste((150, 138, 110), (int(x-20), int(y-20)), g)
    bogen('RABENMARK', r-27, 205, 335, True); bogen('RIDER', r-27, 125, 55, False)
    # Rabenschädel (stilisiert): Schädel + langer Schnabel
    dc.ellipse([CX-30, CY-38, CX+30, CY+12], fill=(210, 200, 180))
    dc.polygon([(CX-14, CY+5), (CX+14, CY+5), (CX, CY+52)], fill=(210, 200, 180))
    dc.ellipse([CX-20, CY-22, CX-6, CY-8], fill=(25, 24, 26)); dc.ellipse([CX+6, CY-22, CX+20, CY-8], fill=(25, 24, 26))
    f2 = ImageFont.truetype(FB, 16)
    dc.text((CX-62, CY+8), '19', font=f2, fill=(150, 138, 110), anchor='mm'); dc.text((CX+62, CY+8), '87', font=f2, fill=(150, 138, 110), anchor='mm')
    comp(col, wear(a, 21, 0.30, 0.9), 'abzeichen')
# 3) Plünderer-Zeichen: drei rote Krallenstriche, gesprüht
def krallen():
    a = Image.new('L', (W, W)); d = ImageDraw.Draw(a)
    for i, off in enumerate((-55, 0, 55)):
        x0, y0, x1, y1 = CX+off-45, CY-95, CX+off+30, CY+95
        for k in range(26):
            t = k/25; w = 20*(1-abs(t-0.45)*1.6)+3
            x = x0+(x1-x0)*t; y = y0+(y1-y0)*t
            d.ellipse([x-w, y-w, x+w, y+w], fill=255)
    a = a.filter(ImageFilter.GaussianBlur(3))
    spray = noise(31, 2).point(lambda v: 255 if v > 70 else 0)
    halo = a.filter(ImageFilter.GaussianBlur(10)).point(lambda v: int(v*0.6))
    a = ImageChops.lighter(ImageChops.multiply(halo, spray), a)
    # Laufspuren
    d2 = ImageDraw.Draw(a); r = random.Random(5)
    for _ in range(7):
        x = CX + r.randint(-110, 90); y = CY + r.randint(40, 90); d2.line([(x, y), (x+r.randint(-2, 2), y+r.randint(25, 60))], fill=200, width=4)
    comp(Image.new('RGB', (W, W), (128, 18, 14)), wear(a, 41, 0.22, 0.88), 'krallen')
# 4) Aufkleber „Rudis Werkstatt“
def aufkleber():
    a = Image.new('L', (W, W)); col = Image.new('RGB', (W, W)); d = ImageDraw.Draw(a); dc = ImageDraw.Draw(col)
    box = [CX-130, CY-55, CX+130, CY+55]
    d.rounded_rectangle(box, 18, fill=255); dc.rounded_rectangle(box, 18, fill=(214, 168, 40))
    dc.rounded_rectangle([box[0]+7, box[1]+7, box[2]-7, box[3]-7], 13, outline=(30, 28, 26), width=4)
    dc.text((CX, CY-14), "RUDIS", font=ImageFont.truetype(FB, 40), fill=(30, 28, 26), anchor='mm')
    dc.text((CX, CY+24), "WERKSTATT", font=ImageFont.truetype(FB, 24), fill=(30, 28, 26), anchor='mm')
    # Schraubenschlüssel links/rechts
    for s in (-1, 1):
        x = CX + s*103; dc.line([(x, CY-25), (x, CY+25)], fill=(30, 28, 26), width=7); dc.ellipse([x-11, CY-38, x+11, CY-16], outline=(30, 28, 26), width=5)
    # verblasst + Schmutz
    col = Image.blend(col, B, 0.25)
    comp(col, wear(a, 51, 0.18, 0.95), 'aufkleber')
for f in (rabe, abzeichen, krallen, aufkleber): f()
