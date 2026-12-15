from PIL import Image, ImageDraw, ImageFont
F=lambda n,b=False: ImageFont.truetype('/usr/share/fonts/truetype/dejavu/DejaVuSans%s.ttf'%('-Bold' if b else ''),n)
T=[(6,'Bungalow L-Form',14,9,'1 · Walm',[(0,0,14,5),(0,5,8,4)],'L'),(7,'Stadtvilla',11,11,'2 · Walm',[(0,0,11,11)],''),(8,'Doppelhaushälfte',7,11,'2 · Sattel',[(0,0,7,11)],''),
(9,'Reihenmittelhaus',5,12,'2 · Sattel',[(0,0,5,12)],''),(10,'Reihenendhaus',6,12,'2 · Sattel',[(0,0,6,12)],''),(11,'Siedlungshaus 50er',8,10,'1,5 · steil',[(0,0,8,10)],''),
(12,'Fertighaus 90er',10,9,'2 · flach',[(0,0,10,9)],''),(13,'Fachwerkhaus',9,8,'2 · Sattel',[(0,0,9,8)],''),(14,'Landhaus + Anbau',15,8,'2 · Sattel+Pult',[(0,0,10,8),(10,3,5,5)],''),
(15,'Winkelhaus',12,14,'2 · Sattel L',[(0,0,12,8),(0,8,8,6)],''),(16,'Hanghaus',10,9,'1 + Keller',[(0,0,10,9)],''),(17,'MFH klein',12,10,'3 · Walm/flach',[(0,0,12,10)],''),
(18,'MFH Block',24,11,'4 · flach',[(0,0,24,11)],''),(19,'Zeilenbau Platte',36,12,'4–5 · flach',[(0,0,36,12)],''),(20,'Gründerzeithaus',12,14,'3–4 · Mansard',[(0,0,12,14)],''),
(21,'Villa',14,12,'2 · Mansard',[(0,0,14,12)],''),(22,'Winzer-/Bauernwohnhaus',11,9,'2 · Sattel',[(0,0,11,9)],''),(23,'Siedlerhäuschen',6,8,'1,5 · Sattel',[(0,0,6,8)],''),
(24,'Haus mit Ladenzeile',10,12,'3 · Sattel',[(0,0,10,12)],''),(25,'Doppelhaus Hang',18,10,'2 · Pult',[(0,0,9,10),(9,0,9,10)],''),(26,'Holzhaus (Block)',9,8,'2 · Sattel',[(0,0,9,8)],'')]
s=7; cw=300; ch=150; cols=4; rows=(len(T)+cols-1)//cols
im=Image.new('RGB',(cols*cw+20,rows*ch+90),(250,250,248)); g=ImageDraw.Draw(im)
g.text((20,12),'Bau-Blatt 49b – Haustypen-Tafel (Typ 6–26; Typ 1–5 = V1–V5 aus Plan 49)',fill=(20,20,20),font=F(18,True))
g.text((20,42),'Grundrisse Außenmaß in m (1 Block = 1 m), Geschosse · Dach. Alle Vollblock. Schematisch, Variation per Seed.',fill=(90,90,90),font=F(12))
for i,(n,name,w,h,roof,parts,_) in enumerate(T):
    cx=10+(i%cols)*cw; cy=70+(i//cols)*ch
    g.rectangle([cx,cy,cx+cw-8,cy+ch-8],outline=(190,190,185),fill=(255,255,255))
    g.text((cx+8,cy+6),f"Typ {n} · {name}",fill=(20,20,20),font=F(12,True))
    g.text((cx+8,cy+24),f"{w}x{h} m · {roof}",fill=(90,90,90),font=F(11))
    ox=cx+14; oy=cy+46
    sc=min(s,(cw-40)/w,(ch-70)/h)
    for x,y,ww,hh in parts:
        g.rectangle([ox+x*sc,oy+y*sc,ox+(x+ww)*sc,oy+(y+hh)*sc],fill=(214,200,180),outline=(92,92,98),width=2)
    x0,y0,ww,hh=parts[0]
    g.rectangle([ox+(ww/2-1)*sc,oy+max(p[1]+p[3] for p in parts)*sc-2,ox+(ww/2+1)*sc,oy+max(p[1]+p[3] for p in parts)*sc+2],fill=(60,170,90))
im.save('/tmp/gen/img/49b_haustypen_tafel.png')
