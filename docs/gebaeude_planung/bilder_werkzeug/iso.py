# Isometrische Ansicht (Blick von Südost, Licht von West) aus Volumes/Feats
from PIL import Image, ImageDraw
import math, gp
from gp import F, GCOL
S3=0.866
def shade(c,f): return tuple(max(0,min(255,int(v*f))) for v in c)
WALLS=[(222,206,182),(196,128,104),(206,200,190),(214,196,160),(180,184,190),(200,170,140)]
ROOFS={'gable':(150,72,62),'hip':(138,64,58),'shed':(110,112,122),'flat':(138,138,144),'saw':(122,124,132),'spire':(70,82,96),'pyr':(120,70,62)}
def hull(pts):
    pts=sorted(set(pts))
    if len(pts)<3: return pts
    def cr(o,a,b): return (a[0]-o[0])*(b[1]-o[1])-(a[1]-o[1])*(b[0]-o[0])
    lo=[]
    for p in pts:
        while len(lo)>=2 and cr(lo[-2],lo[-1],p)<=0: lo.pop()
        lo.append(p)
    up=[]
    for p in reversed(pts):
        while len(up)>=2 and cr(up[-2],up[-1],p)<=0: up.pop()
        up.append(p)
    return lo[:-1]+up[:-1]
def iso(b,ox,oy,gx0,gy0,gx1,gy1):
    import random
    rnd=random.Random(len(b['vols'])*7+int(b['lot'][0]))
    SC=2; s=15*SC
    vols=b['vols']; feats=b.get('feats',[])
    def Pj(x,y,z): return ((x-y)*S3*s,(x+y)*0.5*s-z*s)
    # items as boxes (x0,y0,x1,y1,z0,z1)
    items=[]
    for i,v in enumerate(vols):
        z0=v.get('zh',0); items.append(('v',i,v['x']+ox,v['y']+oy,v['x']+v['w']+ox,v['y']+v['h']+oy,z0,z0+v['fl']*v.get('fh',4)))
    for j,f in enumerate(feats):
        if f[0] in('canopy','porch'): items.append(('c',j,f[1]+ox,f[2]+oy,f[1]+f[3]+ox,f[2]+f[4]+oy,0,f[5]))
        elif f[0]=='chimney': items.append(('k',j,f[1]+ox,f[2]+oy,f[1]+1+ox,f[2]+1+oy,f[3],f[3]+f[4]))
        elif f[0]=='roofbox': items.append(('r',j,f[1]+ox,f[2]+oy,f[1]+f[3]+ox,f[2]+f[4]+oy,f[5],f[5]+f[6]))
        elif f[0]=='cyl': items.append(('y',j,f[1]+ox,f[2]+oy,f[1]+f[3]+ox,f[2]+f[4]+oy,0,f[6]))
        elif f[0]=='lat': items.append(('l',j,f[1]+ox,f[2]+oy,f[1]+f[3]+ox,f[2]+f[4]+oy,0,f[6]))
        elif f[0]=='ring': items.append(('o',j,f[1]+ox,f[2]+oy,f[1]+f[3]+ox,f[2]+f[4]+oy,0,f[6]))
        elif f[0]=='box': items.append(('x',j,f[1]+ox,f[2]+oy,f[1]+f[3]+ox,f[2]+f[4]+oy,0,f[6]))
        elif f[0]=='mast': items.append(('m',j,f[1]+ox,b['fp'][1]+oy+1,f[1]+ox+0.5,b['fp'][1]+oy+1.5,0,f[2]))
    fx0,fy0,fx1,fy1=ox-1.5,oy-1.5,ox+b['fp'][0]+1.5,oy+b['fp'][1]+1.5
    cols=[(190,60,50),(60,90,150),(210,210,205),(70,70,76),(200,170,60)]
    gnd=b['ground']; k2=0
    zr=[(za+ox,zc+oy,za+ox+zw,zc+oy+zh) for zk,za,zc,zw,zh in b.get('zones',[])]
    def free(x,y,m=2.0):
        if fx0-m<x<fx1+m and fy0-m<y<fy1+m: return False
        if any(a<x<c and bb<y<d for a,bb,c,d in zr): return False
        if 'S' in gnd and gnd['S'][0]=='asphalt' and y>fy1-0.5: return False
        if 'S' in gnd and y>fy1+5: return False
        if 'E' in gnd and gnd['E'][0]=='asphalt' and x>fx1 and fy0<y<fy1: return False
        if 'W' in gnd and gnd['W'][0]=='asphalt' and x<fx0 and fy0<y<fy1: return False
        if 'N' in gnd and y<fy0 and False: return False
        return gx0+0.8<x<gx1-0.8 and gy0+0.8<y<gy1-0.8
    nt=0;tries=0
    while nt<34 and tries<400:
        tries+=1; x=rnd.uniform(gx0+1,gx1-1); y=rnd.uniform(gy0+1,gy1-1)
        if not free(x,y,2.5): continue
        if fx0<x<fx1+7 and fy0-2<y<fy1+7: continue
        kind=rnd.choice(['d','d','c','b']); h=rnd.uniform(4.5,8.5) if kind!='b' else rnd.uniform(5,7)
        items.append(('t'+kind,nt,x-0.6,y-0.6,x+0.6,y+0.6,0,h)); nt+=1
    nb=0;tries=0
    while nb<40 and tries<600:
        tries+=1; x=rnd.uniform(gx0+1,gx1-1); y=rnd.uniform(gy0+1,gy1-1)
        if not free(x,y,1.2): continue
        items.append(('s',nb,x-0.5,y-0.5,x+0.5,y+0.5,0,0.8)); nb+=1
    # Beiwerk auf Kies/Asphalt-Zonen
    pc=[(190,92,50),(60,90,150),(60,130,70),(170,130,80),(120,120,126),(200,200,60)]
    for q in range(10):
        if not zr: break
        zz=rnd.choice(zr); x=rnd.uniform(zz[0]+1,zz[2]-1.5); y=rnd.uniform(zz[1]+1,zz[3]-1.5)
        if fx0-0.5<x<fx1+0.5 and fy0-0.5<y<fy1+0.5: continue
        if not(gx0+1<x<gx1-2 and gy0+1<y<gy1-2): continue
        sz=rnd.choice([(0.7,0.7,1.0),(1.0,1.0,0.9),(1.2,0.8,1.2),(1.6,1.0,0.7)])
        items.append(('p',q%len(pc),x,y,x+sz[0],y+sz[1],0,sz[2]))
    if 'S' in gnd and gnd['S'][0]=='asphalt' and gy1-(fy1)>5:
        for q in range(4):
            x=gx0+3+q*rnd.uniform(6,9)
            if x+4.5<gx1: items.append(('a',q,x,gy1-5.5,x+4.5,gy1-3.6,0,1.5))
    # bounds
    pts=[]
    for it in items:
        _,_,a,bb,c,d,z0,z1=it
        for x in(a,c):
            for y in(bb,d):
                pts.append(Pj(x,y,z0)); pts.append(Pj(x,y,z1+ 10))
    for x in(gx0,gx1):
        for y in(gy0,gy1): pts.append(Pj(x,y,0))
    mnx=min(p[0] for p in pts)-20; mxx=max(p[0] for p in pts)+20; mny=min(p[1] for p in pts)-20; mxy=max(p[1] for p in pts)+20
    W=int(mxx-mnx); H=int(mxy-mny)
    im=Image.new('RGB',(W,H),(214,228,242)); g=ImageDraw.Draw(im,'RGBA')
    def P(x,y,z): a,c=Pj(x,y,z); return (a-mnx,c-mny)
    def poly(pp,col,line=None,hatch=0):
        g.polygon([P(*q) for q in pp],fill=col,outline=line or shade(col,0.62))
        if hatch and len(pp)==4:
            for q in range(1,hatch):
                t=q/hatch; a=[pp[0][i]*(1-t)+pp[3][i]*t for i in range(3)]; c=[pp[1][i]*(1-t)+pp[2][i]*t for i in range(3)]
                g.line([P(*a),P(*c)],fill=shade(col,0.82)+(255,),width=1)
    def fence(xa,ya,xb,yb):
        L=math.hypot(xb-xa,yb-ya); n=max(1,int(L//3))
        for q in range(n+1):
            x=xa+(xb-xa)*q/n; y=ya+(yb-ya)*q/n; g.line([P(x,y,0),P(x,y,1.5)],fill=(96,80,60),width=3)
        for zz in(0.5,1.1): g.line([P(xa,ya,zz),P(xb,yb,zz)],fill=(150,124,92),width=2)
    def bush(x,y,r=0.9):
        a,c=P(x,y,0.5); R=r*s*0.9; g.ellipse([a-R,c-R*0.8,a+R,c+R*0.8],fill=(66,116,58),outline=(40,80,40)); g.ellipse([a-R*0.5,c-R*0.9,a+R*0.7,c+R*0.2],fill=(88,140,70))
    def moss(q,n,rr=0.5):
        for _ in range(n):
            u=rnd.random();w=rnd.random()
            a=[q[0][i]*(1-u)+q[3][i]*u for i in range(3)]; c=[q[1][i]*(1-u)+q[2][i]*u for i in range(3)]
            p=[a[i]*(1-w)+c[i]*w for i in range(3)]; px,py=P(*p); R=rr*s*rnd.uniform(0.5,1.2)
            g.ellipse([px-R,py-R*0.6,px+R,py+R*0.6],fill=(70,98,52,120))
    # Boden
    poly([(gx0,gy0,0),(gx1,gy0,0),(gx1,gy1,0),(gx0,gy1,0)],(176,196,150))
    for x in range(int(gx0),int(gx1)+1,5): g.line([P(x,gy0,0),P(x,gy1,0)],fill=(160,182,136,120))
    for y in range(int(gy0),int(gy1)+1,5): g.line([P(gx0,y,0),P(gx1,y,0)],fill=(160,182,136,120))
    gnd=b['ground']; bx0,by0=ox,oy; bw,bh=b['fp']
    def strip(k,x0,y0,x1,y1):
        if k in gnd and x1>x0 and y1>y0:
            x0=max(x0,gx0);y0=max(y0,gy0);x1=min(x1,gx1);y1=min(y1,gy1)
            if x1>x0 and y1>y0: poly([(x0,y0,0),(x1,y0,0),(x1,y1,0),(x0,y1,0)],GCOL[gnd[k][0]],GCOL[gnd[k][0]])
    strip('S',gx0,by0+bh,gx1,gy1); strip('E',bx0+bw,by0,gx1,by0+bh); strip('W',gx0,by0,bx0,by0+bh); strip('N',gx0,gy0,gx1,by0)
    # Straße: Mittellinie, Bordstein
    if 'S' in gnd and gnd['S'][0]=='asphalt':
        yy=gy1-3.0
        for x in range(int(gx0)+2,int(gx1)-2,6): g.line([P(x,yy,0),P(x+3,yy,0)],fill=(225,225,215),width=3)
        g.line([P(gx0,by0+bh+0.0 if False else gy0+0,0),P(gx0,gy0,0)],fill=(0,0,0,0))
        # Öl-/Schmutzflecken
        for _ in range(6):
            xx=rnd.uniform(gx0+2,gx1-2); y2=rnd.uniform(gy1-6,gy1-1); a,c=P(xx,y2,0); R=s*rnd.uniform(0.6,1.4); g.ellipse([a-R,c-R*0.5,a+R,c+R*0.5],fill=(40,40,44,70))
    # Zäune W/N (hinter dem Gebäude)
    fence(gx0+0.3,gy0+0.3,gx0+0.3,gy1-6 if 'S' in gnd else gy1); fence(gx0+0.3,gy0+0.3,gx1-0.3,gy0+0.3)
    # Zonen (Asphalt/Kies/Pflaster)
    for zk,za,zc,zw,zh in b.get('zones',[]):
        xa=max(gx0,za+ox);ya=max(gy0,zc+oy);xb=min(gx1,za+ox+zw);yb=min(gy1,zc+oy+zh)
        if xb>xa and yb>ya:
            col=GCOL[zk]; poly([(xa,ya,0.02),(xb,ya,0.02),(xb,yb,0.02),(xa,yb,0.02)],col,shade(col,0.85))
            for _ in range(int((xb-xa)*(yb-ya)/3)):
                px,py=P(rnd.uniform(xa,xb),rnd.uniform(ya,yb),0.02); g.point((px,py),fill=shade(col,rnd.choice([0.8,1.1])))
            if zk=='asphalt':
                for xx in range(int(xa)+1,int(xb)-1,3):
                    if yb-ya>=6 and (zw_ok:=True): g.line([P(xx,yb-0.2,0.03),P(xx,yb-2.2,0.03)],fill=(230,230,220),width=1)
            if zk=='pave':
                for xx in range(int(xa),int(xb)+1,2): g.line([P(xx,ya,0.03),P(xx,yb,0.03)],fill=shade(col,0.88),width=1)
                for yy in range(int(ya),int(yb)+1,2): g.line([P(xa,yy,0.03),P(xb,yy,0.03)],fill=shade(col,0.88),width=1)
    for _ in range(160):
        x=rnd.uniform(gx0+0.5,gx1-0.5); y=rnd.uniform(gy0+0.5,gy1-0.5)
        if free(x,y,0.3): a_,c_=P(x,y,0); g.line([(a_,c_),(a_-2,c_-5)],fill=(70,118,56),width=1); g.line([(a_,c_),(a_+2,c_-6)],fill=(86,134,64),width=1)
    # Hecke entlang W/N
    for (xa,ya,xb,yb) in((gx0+0.9,gy0+0.9,gx0+0.9,gy1-6 if 'S' in gnd else gy1-1),(gx0+0.9,gy0+0.9,gx1-0.9,gy0+0.9)):
        n=int(math.hypot(xb-xa,yb-ya)//1.2)
        for q in range(n+1):
            bush(xa+(xb-xa)*q/max(1,n),ya+(yb-ya)*q/max(1,n),0.8)
    for f in feats:
        if f[0] in('pool','pitch','rail'):
            xa=f[1]+ox;ya=f[2]+oy;xb=xa+f[3];yb=ya+f[4]
            if f[0]=='pool':
                poly([(xa-0.4,ya-0.4,0.03),(xb+0.4,ya-0.4,0.03),(xb+0.4,yb+0.4,0.03),(xa-0.4,yb+0.4,0.03)],(214,214,208)); poly([(xa,ya,0.06),(xb,ya,0.06),(xb,yb,0.06),(xa,yb,0.06)],(80,150,210),(60,120,180))
                for q in range(1,int(f[4])): g.line([P(xa,ya+q,0.07),P(xb,ya+q,0.07)],fill=(120,180,225),width=1)
            elif f[0]=='pitch':
                poly([(xa,ya,0.03),(xb,ya,0.03),(xb,yb,0.03),(xa,yb,0.03)],(96,150,78),(70,110,60))
                for q in range(0,int(f[3]),6): g.line([P(xa+q,ya,0.04),P(xa+q,yb,0.04)],fill=(104,158,86),width=3)
                g.line([P((xa+xb)/2,ya,0.05),P((xa+xb)/2,yb,0.05)],fill=(255,255,255),width=2); g.polygon([P(xa,ya,0.05),P(xb,ya,0.05),P(xb,yb,0.05),P(xa,yb,0.05)],outline=(255,255,255))
            else:
                poly([(xa,ya,0.2),(xb,ya,0.2),(xb,yb,0.2),(xa,yb,0.2)],(190,186,176),(120,116,110)); poly([(xa-0.01,ya,0),(xb,ya,0),(xb,ya,0.2),(xa,ya,0.2)],(130,126,120))
                for q in range(1,int(f[3]),1): g.line([P(xa+q,ya-2,0.03),P(xa+q,ya-2.0,0.03)],fill=(0,0,0,0))
                for yy in(ya-2,ya-3.5): g.line([P(xa,yy,0.1),P(xb,yy,0.1)],fill=(90,90,96),width=3)
                for xx in range(int(xa),int(xb),1): g.line([P(xx,ya-3.8,0.05),P(xx,ya-1.7,0.05)],fill=(110,80,60),width=2)
    # Betonsockel unter Gebäude
    poly([(bx0-0.5,by0-0.5,0),(bx0+bw+0.5,by0-0.5,0),(bx0+bw+0.5,by0+bh+0.5,0),(bx0-0.5,by0+bh+0.5,0)],(150,146,140)) if False else None
    # Schatten (Licht von West, leicht Nord)
    for it in items:
        k,_,a,bb,c,d,z0,z1=it
        if k in('m','o','l'): continue
        top=z1+ (vols[it[1]].get('rh',0)*0.7 if k=='v' else 0)
        dx,dy=top*0.75,top*0.30
        q=[P(x,y,0) for x in(a,c) for y in(bb,d)]+[P(x+dx,y+dy,0) for x in(a,c) for y in(bb,d)]
        if k=='c': q=[P(x,y,0) for x in(a,c) for y in(bb,d)]+[P(x+dx*0.8,y+dy*0.8,0) for x in(a,c) for y in(bb,d)]
        g.polygon(hull(q),fill=(40,50,40,70))
    # Reihenfolge
    n=len(items); before={i:set() for i in range(n)}
    for i in range(n):
        for j in range(n):
            if i==j: continue
            A=items[i];B=items[j]
            sep=(A[4]<=B[2]+1e-6) or (A[5]<=B[3]+1e-6)  # A west/nord von B -> A hinten
            ov=(A[2]<B[4] and B[2]<A[4] and A[3]<B[5] and B[3]<A[5])
            if sep and not ov: before[j].add(i)
            elif ov and A[7]<=B[6]+1e-6: before[j].add(i)
    order=[];done=set();left=list(range(n))
    while left:
        cand=[i for i in left if before[i]<=done]
        if not cand: cand=[min(left,key=lambda i:(items[i][4]+items[i][5],items[i][6]))]
        i=min(cand,key=lambda i:(items[i][4]+items[i][5],items[i][6])); order.append(i); done.add(i); left.remove(i)
    def facewin(v,i,x0,y0,x1,y1,z0,fh,fl,wc,side):
        # Fenster
        for f in range(fl):
            zb=z0+f*fh
            if side=='S':
                n=max(1,int((x1-x0)//3))
                for q in range(n):
                    xc=x0+(q+0.5)*(x1-x0)/n
                    if f==0 and any(sd=='S' and abs(xc-(dx+ox+dw/2))<dw/2+1.0 and abs(y1-(dy+oy+1))<0.6 for sd,dx,dy,dw,kd in b['doors']): continue
                    poly([(xc-0.6,y1,zb+1.1),(xc+0.6,y1,zb+1.1),(xc+0.6,y1,zb+2.7),(xc-0.6,y1,zb+2.7)],(88,140,200),(240,240,236)); g.line([P(xc,y1,zb+1.1),P(xc,y1,zb+2.7)],fill=(240,240,236),width=2); g.line([P(xc-0.6,y1,zb+1.9),P(xc+0.6,y1,zb+1.9)],fill=(240,240,236),width=1); poly([(xc-0.8,y1,zb+0.95),(xc+0.8,y1,zb+0.95),(xc+0.8,y1,zb+1.1),(xc-0.8,y1,zb+1.1)],(200,196,188))
            else:
                n=max(1,int((y1-y0)//3))
                for q in range(n):
                    yc=y0+(q+0.5)*(y1-y0)/n
                    poly([(x1,yc-0.6,zb+1.1),(x1,yc+0.6,zb+1.1),(x1,yc+0.6,zb+2.7),(x1,yc-0.6,zb+2.7)],(70,116,172),(225,225,220)); g.line([P(x1,yc,zb+1.1),P(x1,yc,zb+2.7)],fill=(225,225,220),width=2)
    for idx in order:
        k,i,x0,y0,x1,y1,z0,z1=items[idx]
        if k[0]=='t':
            cx=(x0+x1)/2; cy=(y0+y1)/2; kd=k[1:] or 'd'
            if kd=='c':
                g.line([P(cx,cy,0),P(cx,cy,1.0)],fill=(80,60,40),width=4)
                for dz,rr in((0.2,1.9),(0.42,1.5),(0.64,1.1),(0.84,0.7)):
                    a_,c_=P(cx,cy,z1*dz+0.5); R=rr*s*0.8; g.polygon([(a_,c_-z1*0.34*s),(a_-R,c_+R*0.4),(a_+R,c_+R*0.4)],fill=(36,84,52),outline=(24,60,36))
            else:
                g.line([P(cx,cy,0),P(cx,cy,z1*0.45)],fill=(236,232,224) if kd=='b' else (92,66,44),width=5)
                pal=((130,170,70),(150,184,84),(170,200,100)) if kd=='b' else ((62,110,58),(76,128,66),(92,146,76))
                for dz,rr,cc in((0.45,2.0,pal[0]),(0.7,1.6,pal[1]),(0.95,1.0,pal[2])):
                    a_,c_=P(cx,cy,z1*dz); R=rr*s*0.8; g.ellipse([a_-R,c_-R*0.9,a_+R,c_+R*0.9],fill=cc,outline=(40,80,40))
            continue
        if k=='s':
            cx=(x0+x1)/2; cy=(y0+y1)/2; bush(cx,cy,rnd.uniform(0.7,1.3))
            if rnd.random()<0.5:
                a_,c_=P(cx+0.3,cy,1.0); 
                for _ in range(4):
                    fx=a_+rnd.uniform(-8,8); fy=c_+rnd.uniform(-8,4); g.ellipse([fx,fy,fx+4,fy+4],fill=rnd.choice([(230,80,80),(240,220,80),(250,250,250),(200,120,230)]))
            continue
        if k=='p':
            col=pc[i%len(pc)]
            poly([(x0,y1,0),(x1,y1,0),(x1,y1,z1),(x0,y1,z1)],col); poly([(x1,y0,0),(x1,y1,0),(x1,y1,z1),(x1,y0,z1)],shade(col,0.65)); poly([(x0,y0,z1),(x1,y0,z1),(x1,y1,z1),(x0,y1,z1)],shade(col,1.15)); continue
        if k=='a':
            body=cols[i%len(cols)]
            poly([(x0,y1,0.3),(x1,y1,0.3),(x1,y1,1.0),(x0,y1,1.0)],body); poly([(x1,y0,0.3),(x1,y1,0.3),(x1,y1,1.0),(x1,y0,1.0)],shade(body,0.7))
            poly([(x0+0.8,y1,1.0),(x1-0.8,y1,1.0),(x1-1.2,y1,1.5),(x0+1.2,y1,1.5)],(150,190,215)); poly([(x1-0.8,y0,1.0),(x1-0.8,y1,1.0),(x1-1.2,y1,1.5),(x1-1.2,y0,1.5)],shade((150,190,215),0.7))
            poly([(x0+0.8,y0,1.0),(x1-0.8,y0,1.0),(x1-0.8,y1,1.0),(x0+0.8,y1,1.0)],shade(body,1.05))
            continue
        if k=='v':
            v=vols[i]; fh=v.get('fh',4); fl=v['fl']; wc=WALLS[i%len(WALLS)]; t=z1; r=v.get('rh',0); rf=v.get('roof','flat'); ax=v.get('ax','y')
            xm=(x0+x1)/2; ym=(y0+y1)/2; o=0.4
            def faces():
                poly([(x0,y1,z0),(x1,y1,z0),(x1,y1,t),(x0,y1,t)],shade(wc,0.93))
                poly([(x1,y0,z0),(x1,y1,z0),(x1,y1,t),(x1,y0,t)],shade(wc,0.68))
            faces()
            for zz in [z0+q*1.0 for q in range(1,int(t-z0))]:
                g.line([P(x0,y1,zz),P(x1,y1,zz)],fill=shade(wc,0.8)+(255,),width=1); g.line([P(x1,y0,zz),P(x1,y1,zz)],fill=shade(wc,0.55)+(255,),width=1)
            for f in range(1,fl):
                zz=z0+f*fh; g.line([P(x0,y1,zz),P(x1,y1,zz)],fill=(120,110,100,200),width=2); g.line([P(x1,y0,zz),P(x1,y1,zz)],fill=(100,92,84,200),width=2)
            if z0==0:
                poly([(x0,y1,0),(x1,y1,0),(x1,y1,0.5),(x0,y1,0.5)],(150,146,140)); poly([(x1,y0,0),(x1,y1,0),(x1,y1,0.5),(x1,y0,0.5)],(112,108,104))
            if not v.get('nowin'): facewin(v,i,x0,y0,x1,y1,z0,fh,fl,wc,'S'); facewin(v,i,x0,y0,x1,y1,z0,fh,fl,wc,'E')
            # Türen
            for sd,dx,dy,dw,kd in b['doors']:
                if sd=='S' and abs(dy+oy+1-y1)<0.6 and x0<=dx+ox<x1 and z0==0:
                    hh={'door':2.2,'gate':3.2,'glass':2.6}[kd]; col={'door':(60,170,90),'gate':(230,140,40),'glass':(150,200,230)}[kd]
                    poly([(dx+ox,y1,0),(dx+ox+dw,y1,0),(dx+ox+dw,y1,hh),(dx+ox,y1,hh)],col,(40,40,40))
            if v.get('sign'):
                zz=t-1.2; sx=x0+0.8; poly([(sx,y1,zz),(sx+min(7,(x1-x0)-1.6),y1,zz),(sx+min(7,(x1-x0)-1.6),y1,zz+1.2),(sx,y1,zz+1.2)],(240,200,30),(120,90,0))
            rc=ROOFS.get(rf,(138,138,144))
            if z0==0:
                poly([(x0,y1,0),(x1,y1,0),(x1,y1,1.2),(x0,y1,1.2)],(30,24,18,60),(0,0,0,0)); poly([(x1,y0,0),(x1,y1,0),(x1,y1,1.2),(x1,y0,1.2)],(20,16,12,70),(0,0,0,0))
                if not v.get('nowin') and not any(sd=='S' and abs(dy+oy+1-y1)<0.6 and x0<=dx+ox<x1 for sd,dx,dy,dw,kd in b['doors']):
                    for q in range(max(1,int((x1-x0)//5))): bush(x0+1.5+q*5+rnd.uniform(0,1.5),y1+0.8)
                if rf in('gable','hip','shed'): g.line([P(x1,y1,t),P(x1,y1,0.5)],fill=(96,100,106),width=3)
            if rf=='gable' and ax=='y':
                poly([(x0-o,y0-o,t),(xm,y0-o,t+r),(xm,y1+o,t+r),(x0-o,y1+o,t)],shade(rc,0.7),hatch=int(v['h']))
                poly([(x0,y1,t),(x1,y1,t),(xm,y1,t+r)],shade(wc,0.93))
                poly([(x1+o,y0-o,t),(xm,y0-o,t+r),(xm,y1+o,t+r),(x1+o,y1+o,t)],shade(rc,1.0),hatch=int(v['h']))
                g.line([P(xm,y0-o,t+r),P(xm,y1+o,t+r)],fill=(80,40,36),width=3)
            elif rf=='gable':
                poly([(x0-o,y0-o,t),(x1+o,y0-o,t),(x1+o,ym,t+r),(x0-o,ym,t+r)],shade(rc,0.7))
                poly([(x1,y0,t),(x1,y1,t),(x1,ym,t+r)],shade(wc,0.68))
                poly([(x0-o,y1+o,t),(x1+o,y1+o,t),(x1+o,ym,t+r),(x0-o,ym,t+r)],shade(rc,1.0),hatch=int(v['w']))
                g.line([P(x0-o,ym,t+r),P(x1+o,ym,t+r)],fill=(80,40,36),width=3)
            elif rf in('hip','pyr','spire'):
                if rf=='hip':
                    if (x1-x0)>=(y1-y0): d=(y1-y0)/2; ra=(x0+d,ym); rb=(x1-d,ym)
                    else: d=(x1-x0)/2; ra=(xm,y0+d); rb=(xm,y1-d)
                else: ra=rb=(xm,ym)
                A=(ra[0],ra[1],t+r); B=(rb[0],rb[1],t+r)
                c0=(x0-o,y0-o,t);c1=(x1+o,y0-o,t);c2=(x1+o,y1+o,t);c3=(x0-o,y1+o,t)
                if rf=='spire': c0=(x0,y0,t);c1=(x1,y0,t);c2=(x1,y1,t);c3=(x0,y1,t)
                poly([c0,c1,B,A],shade(rc,0.62)); poly([c0,c3,A],shade(rc,0.7)); poly([c3,c2,B,A],shade(rc,0.98)); poly([c1,c2,B],shade(rc,0.8))
                if rf=='hip': g.line([P(*A),P(*B)],fill=(80,40,36),width=3)
            elif rf=='shed':
                if ax=='x': poly([(x0-o,y1+o,t),(x1+o,y1+o,t),(x1+o,y0-o,t+r),(x0-o,y0-o,t+r)],shade(rc,1.0)); poly([(x1,y0,t),(x1,y1,t),(x1,y0,t+r)],shade(wc,0.68),)
                else: poly([(x1+o,y0-o,t),(x1+o,y1+o,t),(x0-o,y1+o,t+r),(x0-o,y0-o,t+r)],shade(rc,1.0)); poly([(x0,y1,t),(x1,y1,t),(x0,y1,t+r)],shade(wc,0.93))
            elif rf=='saw':
                n=max(2,int((x1-x0)//4)); w=(x1-x0)/n
                poly([(x0,y0,t),(x1,y0,t),(x1,y1,t),(x0,y1,t)],shade(rc,0.8))
                for q in range(n):
                    a=x0+q*w;c=a+w
                    poly([(a,y0,t),(a,y1,t),(c,y1,t+r),(c,y0,t+r)],shade(rc,1.0)); poly([(c,y0,t),(c,y1,t),(c,y1,t+r),(c,y0,t+r)],(150,200,230),(60,80,100))
            else: # flat + Attika
                poly([(x0,y0,t),(x1,y0,t),(x1,y1,t),(x0,y1,t)],shade(rc,1.0))
                poly([(x0,y1,t),(x1,y1,t),(x1,y1,t+0.7),(x0,y1,t+0.7)],shade(wc,0.8)); poly([(x1,y0,t),(x1,y1,t),(x1,y1,t+0.7),(x1,y0,t+0.7)],shade(wc,0.55))
                poly([(x0+0.7,y0+0.7,t+0.01),(x1-0.7,y0+0.7,t+0.01),(x1-0.7,y1-0.7,t+0.01),(x0+0.7,y1-0.7,t+0.01)],shade(rc,0.9),shade(rc,0.7))
                import random as _r; rr_=_r.Random(int(x0*31+y0*17+x1*7+y1*3)); tt=t+0.02
                for _ in range(max(2,int((x1-x0)*(y1-y0)/14))):  # Kiesflecken/Regenschmutz
                    fx=rr_.uniform(x0+1,x1-1.6); fy=rr_.uniform(y0+1,y1-1.6); sz=rr_.uniform(0.6,1.6); k_=rr_.choice([0.78,0.86,1.08])
                    poly([(fx,fy,tt),(fx+sz,fy,tt),(fx+sz,fy+sz*0.7,tt),(fx,fy+sz*0.7,tt)],shade(rc,k_))
                if (x1-x0)>5 and (y1-y0)>5:
                    for _ in range(min(5,int((x1-x0)*(y1-y0)/40)+1)):
                        ax_=rr_.uniform(x0+1.2,x1-3.2); ay_=rr_.uniform(y0+1.2,y1-3.2); kd=rr_.choice('hlr')
                        if kd=='h': w_,d_,h_=1.8,1.4,0.9; cc=(176,180,186)
                        elif kd=='l': w_,d_,h_=2.0,1.4,0.35; cc=(150,205,232)
                        else: w_,d_,h_=0.5,0.5,1.3; cc=(120,122,128)
                        poly([(ax_,ay_,tt+h_),(ax_+w_,ay_,tt+h_),(ax_+w_,ay_+d_,tt+h_),(ax_,ay_+d_,tt+h_)],shade(cc,1.05))
                        poly([(ax_,ay_+d_,tt),(ax_+w_,ay_+d_,tt),(ax_+w_,ay_+d_,tt+h_),(ax_,ay_+d_,tt+h_)],shade(cc,0.8))
                        poly([(ax_+w_,ay_,tt),(ax_+w_,ay_+d_,tt),(ax_+w_,ay_+d_,tt+h_),(ax_+w_,ay_,tt+h_)],shade(cc,0.6))
            if rf=='gable' and ax=='y': moss([(x1+o,y0-o,t),(xm,y0-o,t+r),(xm,y1+o,t+r),(x1+o,y1+o,t)],int(v['h']//3)+1)
            elif rf=='gable': moss([(x0-o,y1+o,t),(x1+o,y1+o,t),(x1+o,ym,t+r),(x0-o,ym,t+r)],int(v['w']//3)+1)
            elif rf=='shed': moss([(x0,y1,t),(x1,y1,t),(x1,y0,t+r),(x0,y0,t+r)],3,0.4)
        elif k=='c':
            f=feats[i]; ch=f[5]; post=(70,72,84)
            for px,py in((x0+0.2,y1-0.2),(x1-0.2,y1-0.2),(x1-0.2,y0+0.2)) if True else ():
                g.line([P(px,py,0),P(px,py,ch)],fill=post,width=4)
            if (x1-x0)>8:
                for px in range(int(x0+4),int(x1-1),4): g.line([P(px,y1-0.2,0),P(px,y1-0.2,ch)],fill=post,width=4)
            poly([(x0-0.3,y0-0.3,ch),(x1+0.3,y0-0.3,ch),(x1+0.3,y1+0.3,ch),(x0-0.3,y1+0.3,ch)],(120,122,138))
            poly([(x0-0.3,y1+0.3,ch-0.45),(x1+0.3,y1+0.3,ch-0.45),(x1+0.3,y1+0.3,ch),(x0-0.3,y1+0.3,ch)],(92,94,108)); poly([(x1+0.3,y0-0.3,ch-0.45),(x1+0.3,y1+0.3,ch-0.45),(x1+0.3,y1+0.3,ch),(x1+0.3,y0-0.3,ch)],(70,72,86))
            if len(f)>6 and 'Tank' in f[6]:
                for q in range(4):
                    zx=x0+3+q*(x1-x0-6)/3; poly([(zx,y0+3,0),(zx+1,y0+3,0),(zx+1,y0+3,1.6),(zx,y0+3,1.6)],(210,50,50))
        elif k=='y':
            f=feats[i]; mode=f[7]; cx=(x0+x1)/2; cy=(y0+y1)/2; r=(x1-x0)/2; hh=z1
            for q in range(0,int(hh/0.35)+1):
                zz=q*0.35; rr=r*(0.60+0.40*((zz/hh-0.78)/0.78)**2) if mode=='cool' else r
                a_,c_=P(cx,cy,zz); RX=1.2247*rr*s; RY=0.7071*rr*s; tone=0.7+0.3*(q/(hh/0.35+1))
                base=(180,186,192) if mode in('silo','tank') else ((206,202,194) if mode=='cool' else (120,130,140))
                g.ellipse([a_-RX,c_-RY,a_+RX,c_+RY],fill=shade(base,tone),outline=shade(base,tone*0.85))
            if mode=='cool':
                for q in range(0,3):  # Dampffahne
                    a_,c_=P(cx+q*0.8,cy+q*0.3,hh+2+q*3.2); RX=1.2247*r*s*(0.75+0.2*q); RY=0.7071*r*s*(0.75+0.2*q)
                    g.ellipse([a_-RX,c_-RY,a_+RX,c_+RY],fill=(238,240,244,150-q*35))
                for q in range(0,16):  # Stützenkranz
                    t=2*math.pi*q/16; g.line([P(cx+r*math.cos(t),cy+r*math.sin(t),0),P(cx+r*0.95*math.cos(t),cy+r*0.95*math.sin(t),1.6)],fill=(110,108,104),width=3)
            if mode!='open':
                a_,c_=P(cx,cy,hh); RX=1.2247*r*s*(0.8 if mode=='cool' else 1); RY=0.7071*r*s*(0.8 if mode=='cool' else 1); g.ellipse([a_-RX,c_-RY,a_+RX,c_+RY],fill=(205,208,214),outline=(100,104,110),width=2)
            else:
                a_,c_=P(cx,cy,hh); RX=1.2247*r*s; RY=0.7071*r*s; g.ellipse([a_-RX,c_-RY,a_+RX,c_+RY],fill=(80,140,190),outline=(120,126,134),width=3)
        elif k=='l':
            cx=(x0+x1)/2; cy=(y0+y1)/2; hh=z1
            for q in range(0,int(hh/1.5)):
                z0_=q*1.5; z1_=z0_+1.5; w0=max(0.3,(x1-x0)/2*(1-z0_/hh)+0.2); w1=max(0.3,(x1-x0)/2*(1-z1_/hh)+0.2)
                for sx in(-1,1): g.line([P(cx+sx*w0,cy,z0_),P(cx+sx*w1,cy,z1_)],fill=(96,100,108),width=2)
                g.line([P(cx-w0,cy,z0_),P(cx+w1,cy,z1_)],fill=(120,124,130),width=1); g.line([P(cx+w0,cy,z0_),P(cx-w1,cy,z1_)],fill=(120,124,130),width=1)
            a_,c_=P(cx,cy,hh); g.ellipse([a_-4,c_-4,a_+4,c_+4],fill=(200,60,60))
        elif k=='o':
            cx=(x0+x1)/2; cy=(y0+y1)/2; hh=z1; rr=hh/2
            for q in range(0,360,15):
                t=math.radians(q); t2=math.radians(q+15)
                g.line([P(cx+rr*math.cos(t)*0.0+0,cy+rr*math.cos(t),hh/2+rr*math.sin(t)),P(cx,cy+rr*math.cos(t2),hh/2+rr*math.sin(t2))],fill=(200,55,55),width=5)
            for q in range(0,360,45):
                t=math.radians(q); g.line([P(cx,cy,hh/2),P(cx,cy+rr*math.cos(t),hh/2+rr*math.sin(t))],fill=(120,124,134),width=2)
            for q in range(0,360,30):
                t=math.radians(q); a_,c_=P(cx,cy+rr*math.cos(t),hh/2+rr*math.sin(t)); g.rectangle([a_-4,c_-2,a_+4,c_+7],fill=(240,200,40),outline=(90,70,0))
            g.line([P(cx,cy-rr*0.4,0),P(cx,cy,hh/2)],fill=(70,74,86),width=7); g.line([P(cx,cy+rr*0.4,0),P(cx,cy,hh/2)],fill=(70,74,86),width=7)
        elif k=='x':
            f=feats[i]; col=f[7]
            poly([(x0,y1,0),(x1,y1,0),(x1,y1,z1),(x0,y1,z1)],col); poly([(x1,y0,0),(x1,y1,0),(x1,y1,z1),(x1,y0,z1)],shade(col,0.68)); poly([(x0,y0,z1),(x1,y0,z1),(x1,y1,z1),(x0,y1,z1)],shade(col,1.1))
        elif k=='k': poly([(x0,y1,z0),(x1,y1,z0),(x1,y1,z1),(x0,y1,z1)],(120,76,66)); poly([(x1,y0,z0),(x1,y1,z0),(x1,y1,z1),(x1,y0,z1)],(84,52,46)); poly([(x0,y0,z1),(x1,y0,z1),(x1,y1,z1),(x0,y1,z1)],(60,52,50))
        elif k=='r':
            poly([(x0,y1,z0),(x1,y1,z0),(x1,y1,z1),(x0,y1,z1)],(170,170,176)); poly([(x1,y0,z0),(x1,y1,z0),(x1,y1,z1),(x1,y0,z1)],(120,120,126)); poly([(x0,y0,z1),(x1,y0,z1),(x1,y1,z1),(x0,y1,z1)],(196,196,200))
        elif k=='m':
            g.line([P(x0,y0,0),P(x0,y0,z1)],fill=(70,70,80),width=5); poly([(x0-1.6,y0,z1-1.5),(x0+1.6,y0,z1-1.5),(x0+1.6,y0,z1+1.2),(x0-1.6,y0,z1+1.2)],(240,200,30),(120,90,0))
    fence(gx1-0.3,gy0+0.3,gx1-0.3,gy1-6 if 'S' in gnd else gy1)
    # Dormer & Helipad nachträglich (oben)
    for f in feats:
        if f[0]=='helipad':
            cx,cy=f[1]+ox,f[2]+oy; z=max(vtop(v) for v in vols if v['x']+ox<=cx<=v['x']+v['w']+ox and v['y']+oy<=cy<=v['y']+v['h']+oy) if any(v['x']+ox<=cx<=v['x']+v['w']+ox and v['y']+oy<=cy<=v['y']+v['h']+oy for v in vols) else 0
            pp=[P(cx+f[3]/2*math.cos(a/10*math.pi),cy+f[3]/2*math.sin(a/10*math.pi),z+0.75) for a in range(21)]
            g.polygon(pp,fill=(70,74,80),outline=(255,255,255)); a,c=P(cx,cy,z+0.75); g.text((a-4,c-6),'H',fill=(255,255,255))
        if f[0]=='dormer':
            _,x,y,w,vi,zb=f[:6]; v=vols[vi]; tt=vtop(v); r=v.get('rh',3)
            X0=x+ox; X1=X0+w; Y1=v['y']+v['h']+oy-1.0; d=1.0+0.4; Zb=tt+ r*d/((v['h'])/2)
            Y0=Y1-1.6; Zt=Zb+1.7
            poly([(X0,Y1,Zb),(X1,Y1,Zb),(X1,Y1,Zt),(X0,Y1,Zt)],(228,214,196)); poly([(X1,Y0,Zb),(X1,Y1,Zb),(X1,Y1,Zt),(X1,Y0,Zt)],(160,150,136))
            poly([(X0+0.3,Y1,Zb+0.4),(X1-0.3,Y1,Zb+0.4),(X1-0.3,Y1,Zt-0.3),(X0+0.3,Y1,Zt-0.3)],(88,140,200),(240,240,240))
            xm=(X0+X1)/2; poly([(X0-0.2,Y1+0.2,Zt),(X1+0.2,Y1+0.2,Zt),(xm+0.0,Y1+0.2,Zt+1.0)],(228,214,196)); poly([(X1+0.2,Y0,Zt),(xm,Y0,Zt+1.0),(xm,Y1+0.2,Zt+1.0),(X1+0.2,Y1+0.2,Zt)],(146,66,58))
    im=im.resize((W//SC,H//SC),Image.LANCZOS)
    return im
def vtop(v): return v.get('zh',0)+v['fl']*v.get('fh',4)
