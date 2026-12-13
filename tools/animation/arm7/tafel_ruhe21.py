"""Ruhe-Tafel Liste D: v2.1 Ich-Sicht (gelbe Linien 35/45 %) | Lords Zielbild | Seite, je Waffe."""
import sys
from PIL import Image,ImageDraw,ImageFont
W=sys.argv[1]; out=sys.argv[2]; Z='/mnt/project-files/lordsurvival/referenz/griffe_ziel_lord_8-12/'
F=ImageFont.truetype('/usr/share/fonts/truetype/dejavu/DejaVuSans.ttf',18); FB=ImageFont.truetype('/usr/share/fonts/truetype/dejavu/DejaVuSans-Bold.ttf',24)
rows=[('ego_7d_keule_ruhe_0.0','brecheisen_einhaendig.jpg','Keule Ruhe'),('ego_7d_axt_ruhe_0.0','feueraxt_beidhaendig_ich.jpg','Axt Ruhe (beidhaendig)'),('ego_7d_hammer_ruhe_0.0','feueraxt_beidhaendig_ich.jpg','Hammer Ruhe (beidhaendig)')]
w,h=640,360; top=70
B=Image.new('RGB',(3*w,top+len(rows)*h),'white'); d=ImageDraw.Draw(B)
d.text((10,8),'Liste D Ruhe: v2.1-Arme R2 neben Lords Zielbild (ROT, privat)',fill='black',font=FB)
for i,t in enumerate(['v2.1 Ich-Sicht FOV 55 (gelb: 35 % / 45 % ueber Unterkante)','Lords Zielbild (griffe_ziel_lord_8-12)','v2.1 Seite']): d.text((i*w+10,42),t,fill='black',font=F)
for r,(a,z,lab) in enumerate(rows):
    y0=top+r*h
    B.paste(Image.open(f'{W}/{a}.png').convert('RGB').resize((w,h)),(0,y0))
    for p in (0.35,0.45): yy=y0+int(h*(1-p)); d.line((0,yy,w,yy),fill=(255,220,0),width=2)
    zi=Image.open(Z+z).convert('RGB'); zi.thumbnail((w,h)); B.paste(zi,(w+(w-zi.width)//2,y0+(h-zi.height)//2))
    B.paste(Image.open(f'{W}/{a}_seite.png').convert('RGB').resize((w,h)),(2*w,y0))
    d.rectangle((0,y0,330,y0+28),fill='black'); d.text((6,y0+4),lab,fill='yellow',font=F)
B.save(out,quality=88); print(out)
