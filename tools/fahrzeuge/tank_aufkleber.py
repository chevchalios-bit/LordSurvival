import math, random, sys
sys.path.insert(0,'/tmp/moto')
from PIL import Image, ImageDraw, ImageFont, ImageFilter, ImageChops
exec(open(__file__.replace('tank_aufkleber.py','tank_motive_basis.py')).read().split('# 1) Rabe')[0].replace("out.save(f'tank/m01_{name}.png')","out.save(f'/tmp/moto/tank/m01_{name}.png')"))
S = 4; L = 420  # lokales Feld (Endpixel), 4x überabgetastet
def leer(c=0, mode='L'): return Image.new(mode, (L*S, L*S), c)
def P(x, y): return ((L/2+x)*S, (L/2+y)*S)
def setz(img, mode):  # lokales Feld -> volle Textur
    sm = img.resize((L, L), Image.LANCZOS)
    full = Image.new(mode, (W, W), 0 if mode == 'L' else (0, 0, 0)); full.paste(sm, (CX-L//2, CY-L//2)); return full
def wear2(alpha, seed, chip=0.30, fade=0.9, kratzer=40):
    r = random.Random(seed)
    m = ImageChops.add(noise(seed, 28), noise(seed+1, 5), scale=2.0)
    keep = m.point(lambda v: 255 if v > int(255*chip) else 0).filter(ImageFilter.GaussianBlur(0.8))
    # Kratzer (dünne Linien, meist in Fahrtrichtung)
    k = Image.new('L', (W, W), 255); dk = ImageDraw.Draw(k)
    for _ in range(kratzer):
        x = CX + r.randint(-200, 200); y = CY + r.randint(-200, 200); l = r.randint(8, 40); a = math.radians(r.gauss(90, 25))
        dk.line([(x, y), (x+l*math.cos(a), y+l*math.sin(a))], fill=0, width=r.choice((1, 1, 2)))
    # fleckiges Verblassen 65–100 %
    fl = noise(seed+7, 60).point(lambda v: int(165 + v*90/255))
    a = ImageChops.multiply(ImageChops.multiply(alpha, keep), ImageChops.multiply(k, fl))
    return a.point(lambda v: int(v*fade))
# ---------- 1) Rabe vor blassem Mond, schwarz mit Knochen-Kontur ----------
def rabe():
    rw = [(14,-14),(40,-30),(72,-42),(104,-46),(132,-40),(152,-30),(186,-28),(160,-18),(196,-12),(164,-6),(198,4),(164,6),(192,20),(158,18),(180,34),(148,30),(160,48),(134,40),(130,52),(118,44),(110,56),(98,46),(88,58),(78,46),(66,56),(56,44),(44,52),(34,38),(20,32)]
    k = 0.82
    rechts = [(x*k, y*k) for x, y in rw]; links = [(-x, y) for x, y in reversed(rechts)]
    kopf = [(0,-84),(4,-74),(9,-66),(13,-58),(14,-48),(12,-38),(15,-26)]
    koerper = kopf + rechts + [(16,40),(22,64),(28,86),(14,80),(6,90),(0,84),(-6,90),(-14,80),(-28,86),(-22,64),(-16,40)] + links + [(-x, y) for x, y in reversed(kopf)][:-1]
    a = leer(); d = ImageDraw.Draw(a)
    d.polygon([P(x, y-6) for x, y in koerper], fill=255)
    rab = a.filter(ImageFilter.GaussianBlur(S*0.6))
    kontur = rab.filter(ImageFilter.MaxFilter(4*S+1)).filter(ImageFilter.GaussianBlur(S*0.5))
    mond = leer(); ImageDraw.Draw(mond).ellipse([*P(-118, -118), *P(118, 118)], fill=255)
    pinsel = noise(5, 3, (L*S, L*S)).point(lambda v: 255 if v > 40 else 0).filter(ImageFilter.GaussianBlur(2))
    mond = ImageChops.multiply(mond.filter(ImageFilter.GaussianBlur(S*1.2)), pinsel)
    hell = ImageChops.lighter(mond, kontur)
    col = Image.new('RGB', (L*S, L*S), (196, 186, 160))
    # Mond leicht ungleichmäßig (Pinselstriche quer)
    strich = noise(8, 20, (L*S, L*S)).resize((L*S, L*S)).point(lambda v: int(v*0.25))
    col = Image.composite(Image.new('RGB', col.size, (168, 158, 134)), col, strich)
    col.paste((14, 13, 15), (0, 0), rab)
    alpha = ImageChops.lighter(hell, rab)
    comp(setz(col, 'RGB'), wear2(setz(alpha, 'L'), 11, 0.26, 0.92, 18), 'rabe')
# ---------- 2) Abzeichen ----------
def abzeichen():
    gold = (168, 150, 108); dunkel = (24, 23, 25); knochen = (214, 204, 182)
    a = leer(); col = Image.new('RGB', (L*S, L*S), dunkel); d = ImageDraw.Draw(a); dc = ImageDraw.Draw(col)
    R = 150
    def kreis(rr, fill): d.ellipse([*P(-rr, -rr), *P(rr, rr)], fill=255); dc.ellipse([*P(-rr, -rr), *P(rr, rr)], fill=fill)
    kreis(R, gold); kreis(R-6, dunkel); kreis(R-46, gold); kreis(R-50, dunkel)
    # Nahtpunkte im äußeren Ring
    for i in range(72):
        t = 2*math.pi*i/72; x, y = (R-11)*math.cos(t), (R-11)*math.sin(t); dc.ellipse([*P(x-1.2, y-1.2), *P(x+1.2, y+1.2)], fill=gold)
    f = ImageFont.truetype(FS, 27*S)
    def bogen(text, rad, mitte, oben):
        breiten = [f.getlength(c) + 3*S for c in text]; ges = sum(breiten)
        winkel = ges / (rad*S)
        pos = -winkel/2
        for c, b in zip(text, breiten):
            t = math.radians(mitte) + (pos + b/2/(rad*S)) * (1 if oben else -1); pos += b/(rad*S)
            x, y = rad*math.cos(t), rad*math.sin(t)
            g = Image.new('L', (60*S, 60*S)); ImageDraw.Draw(g).text((30*S, 30*S), c, font=f, fill=255, anchor='mm')
            g = g.rotate(-math.degrees(t) - 90 if oben else -math.degrees(t) + 90, resample=Image.BICUBIC)
            px, py = P(x, y); col.paste(gold, (int(px-30*S), int(py-30*S)), g)
    bogen('RABENMARK', R-27, 270, True); bogen('RIDER', R-27, 90, False)
    for s in (-1, 1):  # Sterne als Trenner
        x = s*(R-27); pts = [(x + 8*math.cos(math.radians(-90+36*k))*(1 if k % 2 == 0 else 0.45), 8*math.sin(math.radians(-90+36*k))*(1 if k % 2 == 0 else 0.45)) for k in range(10)]
        dc.polygon([P(*p) for p in pts], fill=gold)
    # Rabenschädel im Profil (Blick nach links)
    sk = [(-70,6),(-40,-2),(-22,-14),(-4,-34),(22,-40),(46,-30),(58,-8),(54,16),(38,30),(16,32),(0,22),(-30,14)]
    dc.polygon([P(x, y) for x, y in sk], fill=knochen)
    dc.polygon([P(x, y) for x, y in [(-70,6),(-34,12),(-2,24),(-10,30),(-40,20)]], fill=(190, 180, 158))  # Unterschnabel
    dc.ellipse([*P(6, -22), *P(30, 2)], fill=dunkel)                     # Augenhöhle
    dc.ellipse([*P(-16, -4), *P(-6, 4)], fill=dunkel)                     # Nasenloch
    dc.line([P(-60, 6), P(-14, 4)], fill=(120, 112, 96), width=2*S)        # Schnabelnaht
    for x0 in (30, 40): dc.line([P(x0, 18), P(x0+4, 28)], fill=(120, 112, 96), width=S)
    f2 = ImageFont.truetype(FB, 20*S)
    dc.text(P(-62, 54), '19', font=f2, fill=gold, anchor='mm'); dc.text(P(62, 54), '87', font=f2, fill=gold, anchor='mm')
    dc.line([P(-30, 62), P(30, 62)], fill=gold, width=2*S)
    comp(setz(col, 'RGB'), wear2(setz(a, 'L'), 21, 0.24, 0.92, 15), 'abzeichen')
rabe(); abzeichen()
