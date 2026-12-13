import sys,os
from PIL import Image,ImageDraw,ImageFont
R1='/mnt/project-files/lordsurvival/bilder/animation-nahkampf/7dtd_arme_ansicht_r1/'
W=sys.argv[1]; out=sys.argv[2]
P=[('FP_Club_Hold_0.0','ego_7d_keule_ruhe_0.0'),('FP_Club_Fire_0.15','ego_7d_keule_schlag_0.15'),('FP_Club_Fire_0.3','ego_7d_keule_schlag_0.3'),('FP_Club_Fire_0.45','ego_7d_keule_schlag_0.45'),('FP_Club_Fire_0.6','ego_7d_keule_schlag_0.6'),
   ('FP_SledgeHammer_Hold_0.0','ego_7d_axt_ruhe_0.0')]+[(f'FP_SledgeHammer_Fire_{t}',f'ego_7d_axt_schlag_{t}') for t in ('0.2','0.4','0.55','0.7','0.85','1.0')]
w,h=480,270
try: F=ImageFont.truetype('/usr/share/fonts/truetype/dejavu/DejaVuSans.ttf',16)
except: F=None
B=Image.new('RGB',(3*w,len(P)*h+30),'white'); d=ImageDraw.Draw(B)
for i,t in enumerate(['Ansicht R1 (7DtD-Arme, abgenommen)','v2.1 Ich-Sicht FOV 55','v2.1 Seite']): d.text((i*w+8,6),t,fill='black',font=F)
for r,(a,b) in enumerate(P):
    for c,f in enumerate([R1+a+'.jpg',W+'/'+b+'.png',W+'/'+b+'_seite.png']):
        if os.path.exists(f): B.paste(Image.open(f).convert('RGB').resize((w,h)),(c*w,30+r*h))
    d.text((8,30+r*h+4),b,fill='yellow',font=F)
B.save(out,quality=85)
