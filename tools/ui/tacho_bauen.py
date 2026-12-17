import numpy as np, math, random
from PIL import Image, ImageDraw, ImageFont, ImageFilter, ImageChops
random.seed(7); np.random.seed(7)
FB="/usr/share/fonts/truetype/liberation/LiberationSans-Bold.ttf"
FR="/usr/share/fonts/truetype/liberation/LiberationSans-Regular.ttf"
FM="/usr/share/fonts/truetype/jetbrains-mono/JetBrainsMono-Bold.ttf"
def font(p,n): return ImageFont.truetype(p,max(1,int(n)))
INK=(214,207,186); AMB=(255,170,70); RED=(190,48,36)

def radial(n,c0,c1,power=1.0,center=(0.5,0.5)):
    y,x=np.mgrid[0:n,0:n]/n
    r=np.sqrt((x-center[0])**2+(y-center[1])**2)/0.5
    t=np.clip(r,0,1)**power
    a=np.array(c0,float)[None,None,:]*(1-t[...,None])+np.array(c1,float)[None,None,:]*t[...,None]
    return a
def circle_mask(n,r,cx=None,cy=None):
    m=Image.new("L",(n,n),0); d=ImageDraw.Draw(m); cx=cx or n/2; cy=cy or n/2
    d.ellipse([cx-r,cy-r,cx+r,cy+r],fill=255); return m

def dial(R, vmax, major, minor, lab_step, value, sweep=(135,405), redfrom=None, unit="", digits=None,
         lamps=(), fmt=str, labels=None, small=False, hub=True, needle_col=(222,112,38), amber_glow=True, layers=False):
    SS=3; n=int(R*2*SS); r=n/2; c=n/2
    # Grundkörper: Gehäusering (Chrom, kegelförmiger Verlauf)
    y,x=np.mgrid[0:n,0:n]; dx=x-c; dy=y-c; rad=np.sqrt(dx*dx+dy*dy)/r; ang=np.arctan2(dy,dx)
    chrome=0.22+0.34*np.abs(np.cos(ang-math.radians(-50)))**1.2+0.55*np.maximum(0,np.cos(ang-math.radians(-60)))**8+0.30*np.maximum(0,np.cos(ang-math.radians(120)))**10
    chrome+=0.05*np.random.randn(n,n)*0.5
    ring_in=0.90
    knurl=0.5+0.5*np.cos(ang*90)
    # Chrom: Rinne (innen dunkler), außen heller
    prof=np.clip((rad-ring_in)/(1-ring_in),0,1)
    shade=1.0-0.35*np.abs(prof-0.35)*2
    ch=np.clip(chrome*shade*(0.94+0.06*knurl*(rad>0.965)),0,1)
    ox=np.random.rand(n//30+2,n//30+2); ox=np.array(Image.fromarray((ox*255).astype(np.uint8)).resize((n,n),Image.BICUBIC),float)/255.0
    ch=ch*(0.90+0.22*ox)
    step=np.exp(-((rad-0.93)**2)/0.00012); ch=np.clip(ch-0.22*step,0,1)
    img=np.zeros((n,n,4),float)
    rgb=np.stack([ch*232,ch*236,ch*240],-1)
    img[...,:3]=rgb; img[...,3]=255
    # Zifferblatt
    face=radial(n,(38,38,35),(13,14,13),1.5,(0.46,0.40))
    face+=np.random.randn(n,n,1)*2.2
    # Vignette zum Rand (Innenschatten unter dem Ring)
    vig=np.clip((rad-0.80)/0.10,0,1)**1.5
    face*= (1-0.55*vig[...,None])
    proj=(dx*(-0.6)+dy*(-0.8))/r
    dark=np.clip((rad-0.72)/0.18,0,1)**1.2*np.clip(proj*1.2+0.45,0,1)*0.92
    lite=np.clip((rad-0.80)/0.10,0,1)*np.clip(-proj,0,1)*0.22
    face=face*(1-dark[...,None])+lite[...,None]*90
    fm=(rad<ring_in-0.012)
    img[fm,:3]=face[fm]
    # dunkler Falz zwischen Ring und Zifferblatt
    lip=(rad>=ring_in-0.012)&(rad<ring_in+0.004)
    img[lip,:3]=(14,14,15)
    A=Image.fromarray(np.clip(img,0,255).astype(np.uint8),"RGBA")
    ring_src=A.copy()
    d=ImageDraw.Draw(A)
    a0,a1=sweep
    def pt(a,rr): 
        t=math.radians(a); return (c+rr*r*math.cos(t), c+rr*r*math.sin(t))
    # Rotzone
    if redfrom is not None:
        for k in range(60):
            aa=a0+(a1-a0)*(redfrom+(1-redfrom)*k/60); ab=a0+(a1-a0)*(redfrom+(1-redfrom)*(k+1)/60)
            d.line([pt(aa,0.885),pt(ab,0.885)],fill=RED+(255,),width=int(0.022*r))
    # Teilung
    total=major*minor
    glow=Image.new("RGBA",(n,n),(0,0,0,0)); gd=ImageDraw.Draw(glow)
    fN=font(FB, (0.115 if not small else 0.13)*r)
    for i in range(total+1):
        a=a0+(a1-a0)*i/total; ismaj=(i%minor==0)
        r1=0.855; r2=0.855-(0.13 if ismaj else 0.065)
        w=max(2,int((0.022 if ismaj else 0.011)*r))
        d.line([pt(a,r1),pt(a,r2)],fill=INK+(255,),width=w)
        gd.line([pt(a,r1),pt(a,r2)],fill=AMB+(255,),width=w+3)
        if ismaj and (i//minor)%lab_step==0:
            txt=labels[i//minor] if labels else fmt(int(round(vmax*i/total)))
            px,py=pt(a,0.625)
            d.text((px,py),txt,font=fN,fill=INK+(255,),anchor="mm")
            gd.text((px,py),txt,font=fN,fill=AMB+(255,),anchor="mm")
    if amber_glow:
        glow=glow.filter(ImageFilter.GaussianBlur(0.018*r*1.5))
        ga=np.array(glow); ga[...,3]=(ga[...,3]*0.30).astype(np.uint8)
        glow=Image.fromarray(ga,"RGBA")
        # nur über dem Zifferblatt
        m=circle_mask(n,r*(ring_in-0.012))
        A=Image.alpha_composite(A, Image.composite(glow,Image.new("RGBA",(n,n),(0,0,0,0)),m))
        d=ImageDraw.Draw(A)
    # Einheit/Text
    if unit and digits is None:
        d.text((c,c+(0.30 if not small else 0.40)*r),unit,font=font(FB,0.125*r),fill=(176,170,156,255),anchor="mm")
    # Digitalfenster (Tempo + Einheit im Fenster, nichts daneben)
    if digits is not None:
        wr=0.30*r; hr=0.20*r; cx=c; cy=c+0.58*r
        d.rounded_rectangle([cx-wr,cy-hr,cx+wr,cy+hr],int(0.04*r),fill=(5,7,6,255),outline=(70,72,70,255),width=max(1,int(0.014*r)))
        fD=font(FM,0.20*r)
        d.text((cx,cy-0.045*r),"".join("8" for _ in digits),font=fD,fill=(40,24,10,255),anchor="mm")
        lcd=Image.new("RGBA",(n,n),(0,0,0,0)); ld=ImageDraw.Draw(lcd)
        if not layers: ld.text((cx,cy-0.045*r),digits,font=fD,fill=AMB+(255,),anchor="mm")
        ld.text((cx,cy+0.135*r),unit,font=font(FB,0.085*r),fill=(215,150,80,255),anchor="mm")
        lg=lcd.filter(ImageFilter.GaussianBlur(0.03*r)); A=Image.alpha_composite(A,lg); A=Image.alpha_composite(A,lcd); d=ImageDraw.Draw(A)
        unit=""
    # Kontrollleuchten im oberen Zifferblatt-Bereich
    for (sym,on,col,off) in lamps:
        cxl=c+off*r*0.62; cyl=c-0.20*r
        lamp(d,A,cxl,cyl,0.075*r,sym,on,col)
        d=ImageDraw.Draw(A)
    # Patina: Schmutznebel unten, Ausbleichen, Fingerabdruck-Schlieren
    lo=np.random.rand(n//24+2,n//24+2); lo=Image.fromarray((lo*255).astype(np.uint8)).resize((n,n),Image.BICUBIC).filter(ImageFilter.GaussianBlur(n*0.02))
    lo=np.array(lo,float)/255.0
    yy=(dy/r)
    gmask=np.clip(0.10+0.55*np.clip(yy*0.8+0.35,0,1)+0.5*(lo-0.5),0,1)*np.clip((0.90-rad)/0.08,0,1)
    garr2=np.zeros((n,n,4),np.uint8); garr2[...,0]=46; garr2[...,1]=38; garr2[...,2]=26; garr2[...,3]=(gmask*120).astype(np.uint8)
    A=Image.alpha_composite(A,Image.fromarray(garr2,"RGBA")); d=ImageDraw.Draw(A)
    # Wisch-Schlieren (Daumen über das Glas)
    sm=Image.new("RGBA",(n,n),(0,0,0,0)); sd2=ImageDraw.Draw(sm)
    for k in range(3):
        sd2.arc([c-0.55*r-k*0.05*r,c-0.30*r,c+0.55*r+k*0.05*r,c+0.80*r],200+k*8,300+k*5,fill=(235,230,215,22),width=int(0.05*r))
    sm=sm.filter(ImageFilter.GaussianBlur(0.02*r)); mm=circle_mask(n,r*(ring_in-0.012)); A=Image.alpha_composite(A,Image.composite(sm,Image.new("RGBA",(n,n),(0,0,0,0)),mm)); d=ImageDraw.Draw(A)
    # Nadel mit Schatten
    a=a0+(a1-a0)*max(0,min(1,value/vmax)); t=math.radians(a)
    def needle_poly(L,Wb,tail):
        ux,uy=math.cos(t),math.sin(t); px,py=-uy,ux
        return [(c+ux*L,c+uy*L),(c+px*Wb+ux*0,c+py*Wb),(c-ux*tail+px*Wb*0.6,c-uy*tail+py*Wb*0.6),(c-ux*tail-px*Wb*0.6,c-uy*tail-py*Wb*0.6),(c-px*Wb,c-py*Wb)]
    L=0.84*r; Wb=0.036*r; tail=0.20*r
    base_img=A.copy()
    if layers:
        t=-math.pi/2
        Nl=Image.new("RGBA",(n,n),(0,0,0,0)); nd=ImageDraw.Draw(Nl)
        nd.polygon(needle_poly(L,Wb,tail),fill=needle_col+(255,))
        ux_,uy_=0.0,-1.0; px_,py_=1.0,0.0
        nd.polygon([(c+ux_*L,c+uy_*L),(c-px_*Wb,c-py_*Wb),(c-ux_*tail-px_*Wb*0.6,c-uy_*tail-py_*Wb*0.6),(c-ux_*tail,c-uy_*tail)],fill=tuple(int(v*0.68) for v in needle_col)+(255,))
        nd.polygon([(c,c-L),(c-Wb*0.52,c-L*0.78),(c+Wb*0.52,c-L*0.78)],fill=(255,150,60,255))
        nd.line([(c+px_*Wb*0.35,c+py_*Wb*0.35),(c+px_*Wb*0.12,c-L*0.92)],fill=(255,190,130,255),width=max(1,int(0.006*r)))
        Sl=Image.new("RGBA",(n,n),(0,0,0,0)); ImageDraw.Draw(Sl).polygon(needle_poly(L,Wb,tail),fill=(0,0,0,235)); Sl=Sl.filter(ImageFilter.GaussianBlur(0.028*r))
        hb=radial(int((0.15 if not small else 0.17)*r*2),(250,252,255),(48,50,54),1.1,(0.34,0.30))
        hn=hb.shape[0]; hi=Image.fromarray(np.clip(hb,0,255).astype(np.uint8)).convert("RGBA")
        hm=Image.new("L",(hn,hn),0); ImageDraw.Draw(hm).ellipse([0,0,hn-1,hn-1],fill=255); hi.putalpha(hm)
        Kl=Image.new("RGBA",(n,n),(0,0,0,0)); Kl.alpha_composite(hi,(int(c-hn/2),int(c-hn/2)))
        ImageDraw.Draw(Kl).ellipse([c-0.03*r,c-0.03*r,c+0.03*r,c+0.03*r],fill=(18,18,18,255))
        KS=Image.new("RGBA",(n,n),(0,0,0,0)); ImageDraw.Draw(KS).ellipse([c-0.15*r,c-0.15*r,c+0.15*r,c+0.15*r],fill=(0,0,0,235)); KS=KS.filter(ImageFilter.GaussianBlur(0.028*r))
    else:
        sh=Image.new("RGBA",(n,n),(0,0,0,0)); sd=ImageDraw.Draw(sh)
        o=0.12*r
        sd.polygon([(x+o*0.8,y+o) for x,y in needle_poly(L,Wb,tail)],fill=(0,0,0,235))
        sd.ellipse([c-0.15*r+o*0.8,c-0.15*r+o,c+0.15*r+o*0.8,c+0.15*r+o],fill=(0,0,0,235))
        sh=sh.filter(ImageFilter.GaussianBlur(0.028*r))
        m=circle_mask(n,r*(ring_in-0.012)); sh=Image.composite(sh,Image.new("RGBA",(n,n),(0,0,0,0)),m)
        A=Image.alpha_composite(A,sh); d=ImageDraw.Draw(A)
        d.polygon(needle_poly(L,Wb,tail),fill=needle_col+(255,))
        ux_,uy_=math.cos(t),math.sin(t); px_,py_=-uy_,ux_
        d.polygon([(c+ux_*L,c+uy_*L),(c-px_*Wb,c-py_*Wb),(c-ux_*tail-px_*Wb*0.6,c-uy_*tail-py_*Wb*0.6),(c-ux_*tail,c-uy_*tail)],fill=tuple(int(v*0.68) for v in needle_col)+(255,))
        d.polygon([(c+math.cos(t)*L,c+math.sin(t)*L),(c+math.cos(t)*L*0.78-math.sin(t)*Wb*0.52,c+math.sin(t)*L*0.78+math.cos(t)*Wb*0.52),(c+math.cos(t)*L*0.78+math.sin(t)*Wb*0.52,c+math.sin(t)*L*0.78-math.cos(t)*Wb*0.52)],fill=(255,150,60,255))
        # Lichtkante auf der Nadel
        ux,uy=math.cos(t),math.sin(t); px,py=-uy,ux
        d.line([(c+px*Wb*0.35,c+py*Wb*0.35),(c+px*Wb*0.12+ux*L*0.92,c+py*Wb*0.12+uy*L*0.92)],fill=(255,190,130,255),width=max(1,int(0.006*r)))
        if hub:
            hb=radial(int((0.15 if not small else 0.17)*r*2),(250,252,255),(48,50,54),1.1,(0.34,0.30))
            hn=hb.shape[0]; hi=Image.fromarray(np.clip(hb,0,255).astype(np.uint8)).convert("RGBA")
            hm=Image.new("L",(hn,hn),0); ImageDraw.Draw(hm).ellipse([0,0,hn-1,hn-1],fill=255); hi.putalpha(hm)
            A.alpha_composite(hi,(int(c-hn/2),int(c-hn/2)))
            d=ImageDraw.Draw(A); d.ellipse([c-0.03*r,c-0.03*r,c+0.03*r,c+0.03*r],fill=(18,18,18,255))
    # Glas: Reflex, Kratzer, Staub
    G=Image.new("RGBA",(n,n),(0,0,0,0))
    gl=Image.new("RGBA",(n,n),(0,0,0,0)); g=np.zeros((n,n),float)
    u=(dx*math.cos(math.radians(-55))+dy*math.sin(math.radians(-55)))/r
    v=(-dx*math.sin(math.radians(-55))+dy*math.cos(math.radians(-55)))/r
    g=np.clip(0.30*np.exp(-((u-0.22)**4)/0.0012)*(np.clip(0.9-np.abs(v)*0.9,0,1)),0,1)  # breites Band
    g+=0.06*np.clip(1.0-rad*1.05,0,1)+0.10*np.exp(-((rad-0.86)**2)/0.0006)*np.clip(-(u*0.0+v*0.8)+0.2,0,1)
    garr=np.zeros((n,n,4),np.uint8); garr[...,:3]=255; garr[...,3]=np.clip(g*255,0,255).astype(np.uint8)
    gl=Image.fromarray(garr,"RGBA")
    gd=ImageDraw.Draw(gl)
    for _ in range(16):
        a_=random.uniform(0,6.28); rr=random.uniform(0.1,0.8); L_=random.uniform(0.05,0.28)
        x0=c+rr*r*math.cos(a_); y0=c+rr*r*math.sin(a_); th=random.uniform(0,6.28)
        gd.line([(x0,y0),(x0+L_*r*math.cos(th),y0+L_*r*math.sin(th))],fill=(255,255,255,random.randint(14,32)),width=max(1,int(0.003*r)))
    for _ in range(140):
        a_=random.uniform(0,6.28); rr=random.uniform(0.05,0.86)**0.7*0.86
        x0=c+rr*r*math.cos(a_); y0=c+rr*r*math.sin(a_)
        gd.ellipse([x0-1,y0-1,x0+1.4,y0+1.4],fill=(210,200,180,random.randint(30,90)))
    m=circle_mask(n,r*(ring_in-0.012)); gl=Image.composite(gl,Image.new("RGBA",(n,n),(0,0,0,0)),m)
    G=Image.alpha_composite(G,gl)
    fr=np.clip((rad-0.72)/0.18,0,1)**2*0.38
    rim=np.exp(-((rad-0.875)**2)/0.00025)*np.clip(proj*1.4,0,1)*0.55
    farr=np.zeros((n,n,4),np.uint8); farr[...,3]=np.clip(fr*255,0,255).astype(np.uint8)
    rarr=np.zeros((n,n,4),np.uint8); rarr[...,:3]=255; rarr[...,3]=np.clip(rim*255,0,255).astype(np.uint8)
    cm=circle_mask(n,r*(ring_in-0.012)); z=Image.new("RGBA",(n,n),(0,0,0,0))
    G=Image.alpha_composite(G,Image.composite(Image.fromarray(farr,"RGBA"),z,cm)); G=Image.alpha_composite(G,Image.composite(Image.fromarray(rarr,"RGBA"),z,cm))
    sp=np.exp(-((rad-0.74)**2)/0.012)*np.clip((proj-0.45)*3.0,0,1)*np.clip((0.86-rad)/0.05,0,1)
    sarr=np.zeros((n,n,4),np.uint8); sarr[...,:3]=255; sarr[...,3]=np.clip(sp*150,0,255).astype(np.uint8)
    sarr=np.array(Image.fromarray(sarr,"RGBA").filter(ImageFilter.GaussianBlur(0.012*r)))
    G=Image.alpha_composite(G,Image.composite(Image.fromarray(sarr,"RGBA"),Image.new("RGBA",(n,n),(0,0,0,0)),cm))
    if layers:
        return layers_fertig(base_img,ring_src,Nl,Sl,Kl,KS,G,n,r,R,ring_in,rad)
    A=Image.alpha_composite(A,G)
    # Außenmaske
    mo=circle_mask(n,r*0.995); alpha=ImageChops.multiply(A.getchannel("A"),mo); A.putalpha(alpha)
    # Kante außen: feine dunkle Linie
    ImageDraw.Draw(A).ellipse([0.5,0.5,n-1.5,n-1.5],outline=(8,8,9,255),width=max(1,int(0.012*r)))
    return A.resize((int(R*2),int(R*2)),Image.LANCZOS)

def layers_fertig(base,ring_src,Nl,Sl,Kl,KS,G,n,r,R,ring_in,rad):
    mo=circle_mask(n,r*0.995)
    out={}
    b=base.copy(); b.putalpha(ImageChops.multiply(b.getchannel("A"),mo)); ImageDraw.Draw(b).ellipse([0.5,0.5,n-1.5,n-1.5],outline=(8,8,9,255),width=max(1,int(0.012*r)))
    out["basis"]=b
    rg=ring_src.copy(); ra=np.array(rg); ra[rad<ring_in-0.012,3]=0; rg=Image.fromarray(ra,"RGBA"); rg.putalpha(ImageChops.multiply(rg.getchannel("A"),mo))
    ImageDraw.Draw(rg).ellipse([0.5,0.5,n-1.5,n-1.5],outline=(8,8,9,255),width=max(1,int(0.012*r)))
    out["ring"]=rg; out["nadel"]=Nl; out["schatten"]=Sl; out["kappe"]=Kl; out["kappe_schatten"]=KS; out["glas"]=G
    px=int(R*2)
    return {k:v.resize((px,px),Image.LANCZOS) for k,v in out.items()}

def lamp(d,A,x,y,s,sym,on,col):
    colon=col if on else (58,60,60)
    if sym=="licht":   # Scheinwerfer-Symbol: Halbkreis + 3 Strahlen
        d.pieslice([x-s,y-s*0.8,x+s*0.7,y+s*0.8],90,270,fill=colon+(255,))
        for k in (-0.65,0,0.65): d.line([(x+s*0.9,y+k*s),(x+s*1.7,y+k*s)],fill=colon+(255,),width=max(1,int(s*0.16)))
    elif sym=="motor":
        w=s*1.1; d.rectangle([x-w,y-s*0.6,x+w*0.8,y+s*0.55],outline=colon+(255,),width=max(1,int(s*0.2)))
        d.line([(x-w,y-s*0.2),(x-w*1.5,y-s*0.2)],fill=colon+(255,),width=max(1,int(s*0.2)))
        d.line([(x-w*0.4,y-s*0.6),(x-w*0.4,y-s*1.0)],fill=colon+(255,),width=max(1,int(s*0.2)))
        d.line([(x+w*0.4,y-s*0.6),(x+w*0.4,y-s*1.0)],fill=colon+(255,),width=max(1,int(s*0.2)))
    elif sym=="tank":
        d.rectangle([x-s*0.7,y-s*0.9,x+s*0.5,y+s*0.9],outline=colon+(255,),width=max(1,int(s*0.2)))
        d.rectangle([x-s*0.4,y-s*0.6,x+s*0.2,y-s*0.1],fill=colon+(255,))
        d.line([(x+s*0.5,y-s*0.3),(x+s*1.0,y-s*0.3),(x+s*1.0,y+s*0.5)],fill=colon+(255,),width=max(1,int(s*0.18)))
    elif sym=="last":
        d.polygon([(x-s*0.9,y+s*0.8),(x+s*0.9,y+s*0.8),(x+s*0.55,y-s*0.2),(x-s*0.55,y-s*0.2)],fill=colon+(255,))
        d.arc([x-s*0.4,y-s*0.95,x+s*0.4,y-s*0.15],180,360,fill=colon+(255,),width=max(1,int(s*0.2)))
    if on:
        gl=Image.new("RGBA",A.size,(0,0,0,0)); g=ImageDraw.Draw(gl); g.ellipse([x-s*1.8,y-s*1.8,x+s*1.8,y+s*1.8],fill=col+(70,))
        gl=gl.filter(ImageFilter.GaussianBlur(s*0.9)); A.alpha_composite(gl)

def housing(W,H):
    SS=2; w,h=W*SS,H*SS
    img=Image.new("RGBA",(w,h),(0,0,0,0))
    sh=Image.new("RGBA",(w,h),(0,0,0,0)); ImageDraw.Draw(sh).rounded_rectangle([14*SS,18*SS,w-14*SS,h-8*SS],26*SS,fill=(0,0,0,150))
    sh=sh.filter(ImageFilter.GaussianBlur(10*SS)); img=Image.alpha_composite(img,sh)
    y=np.linspace(0,1,h)[:,None,None]
    base=np.array([34,38,41],float)*(1-y)+np.array([17,19,21],float)*y
    arr=np.zeros((h,w,4),float); arr[...,:3]=base+np.random.randn(h,w,1)*1.6; arr[...,3]=255
    p=Image.fromarray(np.clip(arr,0,255).astype(np.uint8),"RGBA")
    m=Image.new("L",(w,h),0); ImageDraw.Draw(m).rounded_rectangle([12*SS,12*SS,w-12*SS,h-14*SS],24*SS,fill=255)
    p.putalpha(m); img=Image.alpha_composite(img,p)
    d=ImageDraw.Draw(img)
    d.rounded_rectangle([12*SS,12*SS,w-12*SS,h-14*SS],24*SS,outline=(74,92,101,230),width=SS*1)
    d.rounded_rectangle([14*SS,14*SS,w-14*SS,h-16*SS],22*SS,outline=(8,9,10,200),width=SS)
    for (sx,sy) in [(34,34),(w//SS-34,34),(34,h//SS-38),(w//SS-34,h//SS-38)]:
        x0,y0=sx*SS,sy*SS; rr=5*SS
        d.ellipse([x0-rr,y0-rr,x0+rr,y0+rr],fill=(86,90,92,255),outline=(20,22,23,255),width=SS)
        d.line([(x0-rr*0.7,y0+rr*0.3),(x0+rr*0.7,y0-rr*0.3)],fill=(30,32,33,255),width=SS)
    return img.resize((W,H),Image.LANCZOS)

def cluster(name,kmh,vmax,major,minor,red,tank,tank_lab,zust,last,lastmax,licht,motor,small_tank=True):
    W,H=640,214
    out=housing(W,H)
    Rm=84; Rs=52
    mx=W//2; my=100
    # kleine Instrumente
    tk=dial(Rs,1,2,5,1,tank,sweep=(200,340),labels=["E","½","F"],redfrom=None,small=True,needle_col=(236,230,214),unit=tank_lab,
            lamps=(("tank",tank<0.2,AMB,0.0),)) if False else dial(Rs,1,2,5,1,tank,sweep=(200,340),labels=["E","½","F"],small=True,needle_col=(236,230,214),unit=tank_lab,lamps=(("tank",tank<0.2,AMB,0.0),),redfrom=0.0 if False else None)
    zs=dial(Rs,1,2,5,1,zust,sweep=(200,340),labels=["−","","+"],small=True,needle_col=(236,230,214),unit="ZUSTAND",lamps=(("motor" if motor else "last",zust<0.3,RED,0.0),))
    gx=Rm+Rs+26
    out.alpha_composite(tk,(mx-gx-Rs,my-Rs+12)); out.alpha_composite(zs,(mx+gx-Rs,my-Rs+12))
    # Hauptinstrument
    lamps=[("licht",licht,(90,160,255),-0.40)]
    if motor: lamps.append(("motor",True,(120,200,90),0.40))
    md=dial(Rm,vmax,major,minor,1,kmh,sweep=(135,405),redfrom=red,unit="km/h",digits=str(int(kmh)),lamps=lamps)
    out.alpha_composite(md,(mx-Rm,my-Rm+6))
    d=ImageDraw.Draw(out)
    f=font(FB,9)
    # Traglast-Segmentband unten links/rechts
    seg=10; x0=mx-gx-Rs+4; y0=H-36
    d.text((x0,y0-3),"LAST",font=f,fill=(150,156,158,255),anchor="lm")
    for i in range(seg):
        on=(i+0.5)/seg<=last/lastmax
        col=(AMB if i<7 else RED) if on else (36,38,38)
        d.rectangle([x0+34+i*9,y0-8,x0+34+i*9+6,y0+3],fill=col+(255,))
    d.text((x0+34+seg*9+6,y0-3),f"{int(last)}/{int(lastmax)} kg",font=font(FM,9),fill=INK+(255,),anchor="lm")
    d.text((mx+gx+Rs-4,y0-3),name.upper(),font=f,fill=(120,128,131,255),anchor="rm")
    return out


def brushed(w,h,base,var=10,seed=3):
    rs=np.random.RandomState(seed)
    n=rs.randn(h,w)*1.0
    n=np.array(Image.fromarray(((n-n.min())/(n.max()-n.min())*255).astype(np.uint8)).filter(ImageFilter.GaussianBlur(0.1)),float)
    # horizontale Schlieren
    streak=rs.randn(h,1)*np.ones((1,w)); streak=np.array(Image.fromarray(((streak-streak.min())/(streak.max()-streak.min())*255).astype(np.uint8)).filter(ImageFilter.GaussianBlur(0.7)),float)
    t=(streak-127)/127*var+(n-127)/127*var*0.35
    arr=np.zeros((h,w,3),float); arr[...]=np.array(base,float)+t[...,None]
    return arr

def housing2(W,H,name):
    SS=2; w,h=W*SS,H*SS
    img=Image.new("RGBA",(w,h),(0,0,0,0))
    # Schlagschatten
    sh=Image.new("RGBA",(w,h),(0,0,0,0)); ImageDraw.Draw(sh).rounded_rectangle([10*SS,14*SS,w-10*SS,h-4*SS],30*SS,fill=(0,0,0,170))
    img=Image.alpha_composite(img,sh.filter(ImageFilter.GaussianBlur(9*SS)))
    # Außenschale: genarbter Kunststoff/Leder, dunkel
    rs=np.random.RandomState(11)
    gr=rs.randn(h,w)*5.0
    y=np.linspace(0,1,h)[:,None]
    shell=np.zeros((h,w,3)); base=np.array([30,31,30])*(1-y[...,None])+np.array([16,17,17])*y[...,None]
    shell=base+gr[...,None]
    sh_i=Image.fromarray(np.clip(shell,0,255).astype(np.uint8)).convert("RGBA")
    m=Image.new("L",(w,h),0); ImageDraw.Draw(m).rounded_rectangle([8*SS,8*SS,w-8*SS,h-10*SS],30*SS,fill=255); sh_i.putalpha(m)
    img=Image.alpha_composite(img,sh_i); d=ImageDraw.Draw(img)
    d.rounded_rectangle([8*SS,8*SS,w-8*SS,h-10*SS],30*SS,outline=(90,104,111,235),width=SS*1)
    # Ziernaht (gestrichelt) am Rand der Schale
    ins=16*SS
    path=[]
    box=[ins,ins,w-ins,h-ins-8*SS]
    segs=[((box[0]+26*SS,box[1]),(box[2]-26*SS,box[1])),((box[0]+26*SS,box[3]),(box[2]-26*SS,box[3])),((box[0],box[1]+26*SS),(box[0],box[3]-26*SS)),((box[2],box[1]+26*SS),(box[2],box[3]-26*SS))]
    for (p,q) in segs:
        L=math.hypot(q[0]-p[0],q[1]-p[1]); k=int(L/(7*SS))
        for i in range(k):
            a=i/k; b=(i+0.55)/k
            d.line([(p[0]+(q[0]-p[0])*a,p[1]+(q[1]-p[1])*a),(p[0]+(q[0]-p[0])*b,p[1]+(q[1]-p[1])*b)],fill=(150,128,86,255),width=int(1.6*SS))
    for cxn,cyn,a0_ in [(box[0]+26*SS,box[1]+26*SS,180),(box[2]-26*SS,box[1]+26*SS,270),(box[0]+26*SS,box[3]-26*SS,90),(box[2]-26*SS,box[3]-26*SS,0)]:
        for i in range(5):
            aa=math.radians(a0_+i*18+4)
            d.arc([cxn-26*SS,cyn-26*SS,cxn+26*SS,cyn+26*SS],a0_+i*18+2,a0_+i*18+11,fill=(150,128,86,255),width=int(1.6*SS))
    # Zentrale Blende: gebürstetes Gunmetal, abgeschrägt, mit Aussparungen
    pb=[34*SS,26*SS,w-34*SS,h-28*SS]
    pw,ph=pb[2]-pb[0],pb[3]-pb[1]
    br=brushed(int(pw),int(ph),(70,76,78),var=9)
    # Verlauf (Licht von oben)
    gy=np.linspace(1.12,0.80,int(ph))[:,None,None]; br=br*gy
    pi=Image.fromarray(np.clip(br,0,255).astype(np.uint8)).convert("RGBA")
    pm=Image.new("L",pi.size,0); ImageDraw.Draw(pm).rounded_rectangle([0,0,pi.width-1,pi.height-1],14*SS,fill=255); pi.putalpha(pm)
    img.alpha_composite(pi,(int(pb[0]),int(pb[1]))); d=ImageDraw.Draw(img)
    d.rounded_rectangle(pb,14*SS,outline=(150,160,165,255),width=SS)          # obere Fase
    d.rounded_rectangle([pb[0]+SS,pb[1]+SS,pb[2]-SS,pb[3]-SS],13*SS,outline=(30,34,36,255),width=SS)
    # Haube (Visier) oben: dunkles genarbtes Band mit Naht und Schattenkante
    hood=Image.new("RGBA",(w,h),(0,0,0,0)); hd=ImageDraw.Draw(hood)
    hd.rounded_rectangle([pb[0]+6*SS,pb[1]-2*SS,pb[2]-6*SS,pb[1]+20*SS],10*SS,fill=(22,23,23,255),outline=(60,66,68,255),width=SS)
    hs=hood.filter(ImageFilter.GaussianBlur(0))
    sdw=Image.new("RGBA",(w,h),(0,0,0,0)); ImageDraw.Draw(sdw).rounded_rectangle([pb[0]+10*SS,pb[1]+14*SS,pb[2]-10*SS,pb[1]+34*SS],10*SS,fill=(0,0,0,150))
    img=Image.alpha_composite(img,sdw.filter(ImageFilter.GaussianBlur(7*SS))); img=Image.alpha_composite(img,hs); d=ImageDraw.Draw(img)
    # Naht an der Haube
    p0=(pb[0]+22*SS,pb[1]+11*SS); p1=(pb[2]-22*SS,pb[1]+11*SS); k=int((p1[0]-p0[0])/(7*SS))
    for i in range(k):
        a=i/k; b=(i+0.55)/k
        d.line([(p0[0]+(p1[0]-p0[0])*a,p0[1]),(p0[0]+(p1[0]-p0[0])*b,p0[1])],fill=(150,128,86,255),width=int(1.4*SS))
    # Typenschild-Gravur
    pass
    # Schrauben (Sechskant/Kreuzschlitz) und Nieten
    def screw(x,y,rr,kind):
        d.ellipse([x-rr,y-rr,x+rr,y+rr],fill=(118,122,124,255),outline=(24,26,27,255),width=SS)
        d.ellipse([x-rr*0.55,y-rr*0.6,x+rr*0.1,y-rr*0.05],fill=(170,174,176,255))
        if kind=="x":
            d.line([(x-rr*0.6,y-rr*0.6),(x+rr*0.6,y+rr*0.6)],fill=(30,32,33,255),width=SS); d.line([(x-rr*0.6,y+rr*0.6),(x+rr*0.6,y-rr*0.6)],fill=(30,32,33,255),width=SS)
        else:
            d.line([(x-rr*0.7,y+rr*0.25),(x+rr*0.7,y-rr*0.25)],fill=(30,32,33,255),width=SS)
    for (sx,sy,kd) in [(pb[0]+14*SS,pb[1]+30*SS,"x"),(pb[2]-14*SS,pb[1]+30*SS,"s"),(pb[0]+14*SS,pb[3]-14*SS,"s"),(pb[2]-14*SS,pb[3]-14*SS,"x")]:
        screw(sx,sy,5*SS,kd)
    for i in range(6):
        screw(pb[0]+(pb[2]-pb[0])*(0.12+i*0.152),pb[3]-6*SS,2.2*SS,"s") if False else None
    # Rost-/Abnutzungsflecken auf der Blende
    wr=np.random.RandomState(5)
    for _ in range(10):
        x=wr.uniform(pb[0]+10*SS,pb[2]-10*SS); yv=wr.uniform(pb[1]+10*SS,pb[3]-6*SS); rr=wr.uniform(1,3.5)*SS
        d.ellipse([x-rr,yv-rr,x+rr,yv+rr],fill=(84,66,50,int(wr.uniform(10,30))))
    return img.resize((W,H),Image.LANCZOS)

def well(out,cx,cy,R):
    """Tiefer Einbauschacht: Wand als versetzte Ringe (oben links dunkel, unten rechts hell), Lippe, Schraubring, Schlagschatten des Instruments."""
    pl=Image.new("RGBA",out.size,(0,0,0,0)); ImageDraw.Draw(pl).ellipse([cx-R-11+4,cy-R-11+8,cx+R+11+4,cy+R+11+8],fill=(0,0,0,190))
    out.alpha_composite(pl.filter(ImageFilter.GaussianBlur(7)))
    S2=3; n=int((R+14)*2*S2); c=n/2
    im=Image.new("RGBA",(n,n),(0,0,0,0)); d=ImageDraw.Draw(im)
    Ro=(R+11)*S2
    d.ellipse([c-Ro-S2,c-Ro-S2,c+Ro+S2,c+Ro+S2],fill=(4,5,5,255))
    steps=14
    for k in range(steps):
        t=k/(steps-1)
        rr=Ro*(1-0.14*t); off=Ro*0.10*t
        col=int(2+62*t)
        d.ellipse([c+off*0.7-rr,c+off*0.9-rr,c+off*0.7+rr,c+off*0.9+rr],fill=(col,col+1,col+2,255))
    # Lippe: oben links Licht fängt, unten rechts Kante hell
    d.arc([c-Ro,c-Ro,c+Ro,c+Ro],195,285,fill=(150,158,162,255),width=S2*2)
    d.arc([c-Ro,c-Ro,c+Ro,c+Ro],10,80,fill=(40,44,46,255),width=S2*2)
    d.ellipse([c-Ro,c-Ro,c+Ro,c+Ro],outline=(10,11,12,255),width=S2)
    for k in range(48):
        a=math.radians(k*7.5)
        d.line([(c+(R+6.4)*S2*math.cos(a),c+(R+6.4)*S2*math.sin(a)),(c+(R+8.8)*S2*math.cos(a),c+(R+8.8)*S2*math.sin(a))],fill=(66,72,76,255),width=S2)
    im=im.resize((int(R+14)*2,int(R+14)*2),Image.LANCZOS)
    X=int(cx-(R+14)); Y=int(cy-(R+14))
    out.alpha_composite(im,(X,Y))
    # Schlagschatten des eingesetzten Instruments auf die Schachtwand
    sh=Image.new("RGBA",out.size,(0,0,0,0)); ImageDraw.Draw(sh).ellipse([cx-R+5,cy-R+10,cx+R+5,cy+R+10],fill=(0,0,0,235))
    sh=sh.filter(ImageFilter.GaussianBlur(5))
    mk=Image.new("L",out.size,0); ImageDraw.Draw(mk).ellipse([cx-R-9,cy-R-9,cx+R+9,cy+R+9],fill=255)
    out.alpha_composite(Image.composite(sh,Image.new("RGBA",out.size,(0,0,0,0)),mk))

def hood_shadow(out,cx,cy,R):
    """Visier wirft Schatten auf den oberen Teil des Instruments."""
    W,H=out.size; ys=np.arange(H)[:,None]
    t=np.clip(1-(ys-(cy-R))/(R*0.75),0,1)**1.3
    a=(np.repeat(t,W,1)*150).astype(np.uint8)
    arr=np.zeros((H,W,4),np.uint8); arr[...,3]=a
    mk=Image.new("L",out.size,0); ImageDraw.Draw(mk).ellipse([cx-R,cy-R,cx+R,cy+R],fill=255)
    out.alpha_composite(Image.composite(Image.fromarray(arr,"RGBA"),Image.new("RGBA",out.size,(0,0,0,0)),mk))

def fenster(out,x,y,w,h,label):
    d=ImageDraw.Draw(out)
    d.rounded_rectangle([x,y,x+w,y+h],5,fill=(8,9,10,255),outline=(112,120,124,255),width=1)
    d.rounded_rectangle([x+1,y+1,x+w-1,y+h-1],4,outline=(0,0,0,255),width=1)
    for k in range(4):
        d.line([(x+3,y+1+k),(x+w-3,y+1+k)],fill=(0,0,0,150-k*35))
    d.line([(x+4,y+h+1),(x+w-4,y+h+1)],fill=(150,158,162,200),width=1)
    if label: d.text((x+w/2,y+h+8),label,font=font(FB,8),fill=(172,176,170,255),anchor="mm")

def cluster2(name,kmh,vmax,major,minor,red,tank,tank_lab,zust,last,lastmax,licht,motor):
    W,H=640,268
    out=housing2(W,H,name)
    Rm=68; Rs=44; mx=W//2; my=120
    gx=Rm+Rs+26
    # Einbauschächte
    well(out,mx,my,Rm); well(out,mx-gx,my+6,Rs); well(out,mx+gx,my+6,Rs)
    tk=dial(Rs,1,2,5,1,tank,sweep=(200,340),labels=["E","½","F"],small=True,needle_col=(236,230,214),unit=tank_lab)
    zs=dial(Rs,1,2,5,1,zust,sweep=(200,340),labels=["−","","+"],small=True,needle_col=(236,230,214),unit="ZUSTAND")
    out.alpha_composite(tk,(mx-gx-Rs,my+6-Rs)); out.alpha_composite(zs,(mx+gx-Rs,my+6-Rs))
    md=dial(Rm,vmax,major,minor,1,kmh,sweep=(135,405),redfrom=red,unit="km/h",digits=str(int(kmh)))
    out.alpha_composite(md,(mx-Rm,my-Rm))
    hood_shadow(out,mx,my,Rm); hood_shadow(out,mx-gx,my+6,Rs); hood_shadow(out,mx+gx,my+6,Rs)
    # untere Leiste: Traglast | Lampen | Typ
    y0=H-64; hh=22
    d=ImageDraw.Draw(out)
    # Traglast-Fenster links
    fx=58; fw=160
    fenster(out,fx,y0,fw,hh,"TRAGLAST")
    d=ImageDraw.Draw(out)
    for i in range(10):
        on=(i+0.5)/10<=last/lastmax
        col=(AMB if i<7 else RED) if on else (34,36,36)
        d.rectangle([fx+7+i*9,y0+6,fx+7+i*9+6,y0+hh-6],fill=col+(255,))
    d.text((fx+fw-6,y0+hh/2),f"{int(last)}/{int(lastmax)} kg",font=font(FM,8),fill=INK+(255,),anchor="rm")
    fenster(out,W-58-160,y0,160,hh,"FAHRZEUG"); d=ImageDraw.Draw(out)
    d.text((W-58-80,y0+hh/2),name.upper(),font=font(FB,11),fill=(200,140,70,255),anchor="mm")
    # Lampen mittig
    lampen=[("licht",licht,(90,160,255),"LICHT")]
    if motor: lampen.append(("motor",True,(120,200,90),"MOTOR"))
    lampen.append(("tank",tank<0.2,AMB,"RESERVE")); lampen.append(("last",zust<0.3,RED,"SCHADEN"))
    lw=42; gap=6; tot=len(lampen)*lw+(len(lampen)-1)*gap; lx=mx-tot/2
    for i,(sym,on,col,lab) in enumerate(lampen):
        x=lx+i*(lw+gap)
        fenster(out,x,y0,lw,hh,lab); lamp(ImageDraw.Draw(out),out,x+lw/2-3,y0+hh/2,6.5,sym,on,col)
    d=ImageDraw.Draw(out)
    return out

def scene(W,H):
    y=np.linspace(0,1,H)[:,None,None]
    a=np.array([66,72,60],float)*(1-y)+np.array([44,42,36],float)*y
    a=np.repeat(a,W,1)+np.random.randn(H,W,3)*3
    im=Image.fromarray(np.clip(a,0,255).astype(np.uint8)).filter(ImageFilter.GaussianBlur(2)).convert("RGBA")
    return im

# ---------------------------------------------------------------- Backen für das Spiel
import os, sys, json
OUT=sys.argv[1] if len(sys.argv)>1 else "game/assets/ui/tacho"
os.makedirs(OUT,exist_ok=True)
W,H=640,268
RM,RS=68,44
MX=W//2; MY=120; GX=RM+RS+26
CENTERS={"gross":(MX,MY,RM),"links":(MX-GX,MY+6,RS),"rechts":(MX+GX,MY+6,RS)}
Y0=H-64; HH=22
Q=2   # Zifferblätter mit doppelter Auflösung backen

def speichern(img,name): img.save(os.path.join(OUT,name),"PNG")

def gehaeuse(lampen):
    out=housing2(W,H,"")
    for (cx,cy,R) in CENTERS.values(): well(out,cx,cy,R)
    fenster(out,58,Y0,160,HH,"TRAGLAST")
    fenster(out,W-58-160,Y0,160,HH,"FAHRZEUG")
    lw=42; gap=6; tot=len(lampen)*lw+(len(lampen)-1)*gap; lx=MX-tot/2
    for i,(sym,lab) in enumerate(lampen):
        fenster(out,lx+i*(lw+gap),Y0,lw,HH,lab)
    d=ImageDraw.Draw(out)
    for i in range(10): d.rectangle([58+7+i*9,Y0+6,58+7+i*9+6,Y0+HH-6],fill=(34,36,36,255))
    return out

def haube():
    out=Image.new("RGBA",(W,H),(0,0,0,0))
    for (cx,cy,R) in CENTERS.values(): hood_shadow(out,cx,cy,R)
    return out

def lampen_icons():
    cols={"licht":(90,160,255),"motor":(120,200,90),"tank":AMB,"last":RED}
    for sym,col in cols.items():
        for on in (True,False):
            S2=4; im=Image.new("RGBA",(48*S2,32*S2),(0,0,0,0))
            lamp(ImageDraw.Draw(im),im,24*S2-3*S2,16*S2,6.5*S2,sym,on,col)
            speichern(im.resize((48,32),Image.LANCZOS),f"lampe_{sym}_{'an' if on else 'aus'}.png")

FAHRZEUGE={"fahrrad":(40,4,5,None),"motorrad":(60,6,2,0.84),"quad":(80,4,4,0.82),"gelaendewagen":(100,5,4,0.88)}
def main():
    speichern(gehaeuse([("licht","LICHT"),("motor","MOTOR"),("tank","RESERVE"),("last","SCHADEN")]),"gehaeuse_4.png")
    speichern(gehaeuse([("licht","LICHT"),("tank","RESERVE"),("last","SCHADEN")]),"gehaeuse_3.png")
    speichern(haube(),"haube.png")
    lampen_icons()
    shared=None
    for fid,(vmax,major,minor,red) in FAHRZEUGE.items():
        L=dial(RM*Q,vmax,major,minor,1,0,sweep=(135,405),redfrom=red,unit="km/h",digits="00",layers=True)
        speichern(L["basis"],f"gross_{fid}.png")
        if shared is None:
            shared=L
            for k in ("ring","nadel","schatten","kappe","kappe_schatten","glas"): speichern(L[k],f"gross_{k}.png")
    for nm,unit,lab in (("tank","TANK",["E","½","F"]),("ausdauer","AUSDAUER",["E","½","F"]),("zustand","ZUSTAND",["−","","+"])):
        L=dial(RS*Q,1,2,5,1,0,sweep=(200,340),labels=lab,small=True,needle_col=(236,230,214),unit=unit,layers=True)
        speichern(L["basis"],f"klein_{nm}.png")
        if nm=="tank":
            for k in ("ring","nadel","schatten","kappe","kappe_schatten","glas"): speichern(L[k],f"klein_{k}.png")
main()
