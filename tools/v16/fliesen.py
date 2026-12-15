from PIL import Image, ImageOps
import glob,os
Q=r"I:\LordSurvival\_quellen\texturen\fab_gratis\Materials_CeramicTiles\Textures"
O=r"I:\LordSurvival\_tankstelle\game\assets\materials\blocks"
def f(n,k): return glob.glob(Q+"\\Tiles_%02d\\*%s*.png"%(n,k))[0]
def make(n,dst,wall):
    os.makedirs(O+"\\"+dst,exist_ok=True)
    b=Image.open(f(n,"Base_Color")).convert("RGB").resize((1024,1024),Image.LANCZOS)
    if wall:
        g=ImageOps.grayscale(b); px=list(g.getdata()); m=sum(px)/len(px)
        g=g.point(lambda v: max(0,min(255,int(222-(v-m)*0.9))))
        b=Image.merge("RGB",(g,g.point(lambda v:int(v*0.985)),g.point(lambda v:int(v*0.95))))
    b.save(O+"\\"+dst+"\\albedo.jpg",quality=90)
    Image.open(f(n,"Normal")).convert("RGB").resize((1024,1024),Image.LANCZOS).save(O+"\\"+dst+"\\normal_gl.jpg",quality=92)
    try: ao=Image.open(f(n,"Ambient")).convert("L")
    except IndexError: ao=Image.open(f(n,"AO")).convert("L")
    ro=Image.open(f(n,"Roughness")).convert("L")
    ao=ao.resize((1024,1024)); ro=ro.resize((1024,1024))
    if wall: ro=ro.point(lambda v:int(v*0.55))
    Image.merge("RGB",(ao,ro,Image.new("L",(1024,1024),0))).save(O+"\\"+dst+"\\orm.jpg",quality=90)
    print(dst,"ok")
make(6,"fliese_wand",True); make(9,"fliese_boden",False)
