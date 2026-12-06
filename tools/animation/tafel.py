import sys,glob,os
from PIL import Image, ImageDraw, ImageFont
out=sys.argv[1]; rows=sys.argv[2:]  # je Zeile: "titel=datei1|datei2|..."
W=480;H=270
F=ImageFont.truetype('/usr/share/fonts/truetype/dejavu/DejaVuSans.ttf',16) if os.path.exists('/usr/share/fonts/truetype/dejavu/DejaVuSans.ttf') else None
n=max(len(r.split('=')[1].split('|')) for r in rows)
im=Image.new('RGB',(W*n,(H+24)*len(rows)),(30,30,30));d=ImageDraw.Draw(im)
for i,r in enumerate(rows):
    t,fs=r.split('=',1)
    for j,f in enumerate(fs.split('|')):
        if not f: continue
        im.paste(Image.open(f).resize((W,H)),(j*W,i*(H+24)+24))
    d.text((6,i*(H+24)+3),t,fill=(230,230,230),font=F)
im.save(out,quality=88)
