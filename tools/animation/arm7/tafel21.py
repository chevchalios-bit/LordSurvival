"""Tafel v2.1-Arme mit 7DtD-Griffen + Ansicht R1: Spalten Ansicht R1 (7DtD-Arme, abgenommen) | v2.1 Ich-Sicht | v2.1 Seite."""
import sys,os
from PIL import Image,ImageDraw,ImageFont
R1='/mnt/project-files/lordsurvival/bilder/animation-nahkampf/7dtd_arme_ansicht_r1/'
W=sys.argv[1]; out=sys.argv[2]; welche=sys.argv[3]; titel=sys.argv[4]
F=ImageFont.truetype('/usr/share/fonts/truetype/dejavu/DejaVuSans.ttf',18); FB=ImageFont.truetype('/usr/share/fonts/truetype/dejavu/DejaVuSans-Bold.ttf',24)
rows=[]
if 'keule' in welche: rows+=[('FP_Club_Hold_0.0','ego_7d_keule_ruhe_0.0','Keule Ruhe')]+[(f'FP_Club_Fire_{t}',f'ego_7d_keule_schlag_{t}',f'Keule Schlag {t}') for t in ('0.15','0.3','0.45','0.6')]
for w,n in (('axt','Axt'),('hammer','Hammer')):
    if w in welche: rows+=[('FP_SledgeHammer_Hold_0.0',f'ego_7d_{w}_ruhe_0.0',f'{n} Ruhe (beidhaendig)')]+[(f'FP_SledgeHammer_Fire_{t}',f'ego_7d_{w}_schlag_{t}',f'{n} Schlag {t}') for t in ('0.2','0.4','0.55','0.7','0.85','1.0')]
w,h=560,315; top=70
B=Image.new('RGB',(3*w,top+len(rows)*h),'white'); d=ImageDraw.Draw(B)
d.text((10,8),titel,fill='black',font=FB)
for i,t in enumerate(['Ansicht R1 (7DtD-Arme, von Lord abgenommen)','v2.1-Arme Ich-Sicht FOV 55','v2.1-Arme Seite']): d.text((i*w+10,42),t,fill='black',font=F)
for r,(a,b,lab) in enumerate(rows):
    for c,f in enumerate([R1+a+'.jpg',W+'/'+b+'.png',W+'/'+b+'_seite.png']):
        if os.path.exists(f): B.paste(Image.open(f).convert('RGB').resize((w,h)),(c*w,top+r*h))
    d.rectangle((0,top+r*h,300,top+r*h+28),fill='black'); d.text((6,top+r*h+4),lab,fill='yellow',font=F)
B.save(out,quality=88); print(out,B.size)
