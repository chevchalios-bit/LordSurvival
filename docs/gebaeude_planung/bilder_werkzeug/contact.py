import sys
from PIL import Image,ImageDraw
ids=sys.argv[2:]; out=sys.argv[1]
ims=[]
for n in ids:
    im=Image.open('../bilder_v3/%s_iso.png'%n).convert('RGB'); im.thumbnail((620,420)); d=ImageDraw.Draw(im); d.rectangle([0,0,50,18],fill='white'); d.text((4,3),n,fill='black'); ims.append(im)
cols=3; rows=(len(ims)+cols-1)//cols
c=Image.new('RGB',(cols*620,rows*420),'white')
for i,im in enumerate(ims): c.paste(im,((i%cols)*620,(i//cols)*420))
c.save(out)
