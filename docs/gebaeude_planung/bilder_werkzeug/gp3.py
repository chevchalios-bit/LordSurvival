# gp3: gegliederte Baukörper (Volumes, Anbauten, Dachformen). Nutzt gp.py (Grundstück, Boden) und patcht draw_building.
import sys,os; sys.path.insert(0,os.path.dirname(__file__))
from PIL import Image, ImageDraw
import gp
from gp import *
WCOL=[(214,200,180),(200,190,176),(222,210,190),(190,184,172),(206,196,184),(178,176,170)]
RCOL=(150,70,60); RCOL2=(120,110,120); FLAT=(118,118,124); GLASS=(150,200,230)
def bbox(b):
    x1=max(v['x']+v['w'] for v in b['vols']); y1=max(v['y']+v['h'] for v in b['vols'])
    for f in b.get('feats',[]):
        if f[0] in('canopy','porch'): x1=max(x1,f[1]+f[3]); y1=max(y1,f[2]+f[4])
        if f[0] in('cyl','pool','pitch','rail','ring','lat','box'): x1=max(x1,f[1]+f[3]); y1=max(y1,f[2]+f[4])
        if f[0]=='erker':
            if f[5]=='S': y1=max(y1,f[2]+f[4])
            if f[5]=='E': x1=max(x1,f[1]+f[4])
    import math
    return int(math.ceil(x1)),int(math.ceil(y1))
def norm(b):
    xs=[v['x'] for v in b['vols']]+[f[1] for f in b.get('feats',[]) if f[0] in('canopy','porch','cyl','pool','pitch','rail','ring','lat','box')]
    ys=[v['y'] for v in b['vols']]+[f[2] for f in b.get('feats',[]) if f[0] in('canopy','porch','cyl','pool','pitch','rail','ring','lat','box')]
    mx,my=min(xs),min(ys)
    if mx or my:
        for v in b['vols']: v['x']-=mx; v['y']-=my
        nf=[]
        for f in b.get('feats',[]):
            f=list(f); 
            k=f[0]
            if k in('canopy','porch','erker','roofbox','dormer','equip','cyl','pool','pitch','rail','ring','lat','box'): f[1]-=mx; f[2]-=my
            elif k in('chimney','helipad'): f[1]-=mx; f[2]-=my
            nf.append(tuple(f))
        b['feats']=nf
        b['doors']=[(s,x-mx,y-my,w,k) for s,x,y,w,k in b['doors']]
        b['zones']=[(k,a-mx,c-my,w,h) for k,a,c,w,h in b.get('zones',[])]
    b['fp']=bbox(b); return b
def cells(b,L):
    d={}
    for i,v in enumerate(b['vols']):
        z=v.get('z',0)
        ok=(L==-1 and v.get('ke') and z==0) or (L>=0 and z<=L<z+v['fl'])
        if ok:
            for x in range(v['x'],v['x']+v['w']):
                for y in range(v['y'],v['y']+v['h']): d[(x,y)]=i
    return d
def level_of(lvl): return {'eg':0,'og':1,'ke':-1}.get(lvl,lvl)
def equip_fill(g,ox,oy,sc,n,x,y,w,h,fs):
    nm=n.lower(); items=[]
    def R(a,b_,c,d,lab,col=(190,160,110)): items.append((a,b_,c,d,lab,col))
    if w<4 or h<4: return
    if any(k in nm for k in('fahrzeughalle','werkhalle','garage','halle')) and 'lager' not in nm and 'lkw' not in nm and w>=6 and h>=7:
        cnt=int((w-1)//4); 
        for i in range(cnt): R(x+1+i*4+0.4,y+1.5,3,min(h-3,8.5) if 'fahrzeug' in nm else min(h-3,5.2),'Fahrz.' if 'fahrzeug' in nm else 'Bühne\n+Auto')
    elif any(k in nm for k in('verkauf','markt','lager','regal','archiv','anlieferung')) and w>=7 and h>=5:
        k=int((w-1)//3)
        for i in range(k): R(x+1.5+i*3,y+1.5,1,h-3,'Regal',(150,160,175))
    elif any(k in nm for k in('station','zimmer','schlaf','stube','ruhe','gäste','kinder')) and w>=4 and h>=4:
        cnt=max(1,int(w*h/12))
        for i in range(min(cnt,8)): R(x+0.5+(i%int(max(1,(w-1)//2.5)))*2.5,y+0.6+(i//int(max(1,(w-1)//2.5)))*3.2,1,2.1,'Bett',(200,180,190))
    elif any(k in nm for k in('kirchenschiff','gemeinde','saal','schulung','klasse','hörsaal','aula','kantine','cafe','café','gaststube','restaurant','speise')) and w>=5 and h>=5:
        if 'kirche' in nm:
            for i in range(0,int(h-3),2):
                R(x+0.8,y+1.5+i,w/2-1.6,0.9,'Bank'); R(x+w/2+0.8,y+1.5+i,w/2-1.6,0.9,'Bank')
        else:
            gx=int((w-1)//3);gy=int((h-1)//3)
            for i in range(gx):
                for j in range(gy): R(x+1+i*3,y+1+j*3,1.2,1.2,'Tisch',(200,170,120))
    elif any(k in nm for k in('büro','verwaltung','empfang','leitstelle','praxis','kasse','anmeldung')) and w>=3 and h>=3:
        R(x+0.7,y+h-2.2,1.6,0.8,'Tisch',(200,170,120))
        if w>=6: R(x+w-2.7,y+h-2.2,1.6,0.8,'Tisch',(200,170,120))
    elif any(k in nm for k in('küche','backstube','werkstatt','labor','technik')) and w>=4 and h>=4:
        R(x+0.5,y+0.5,w-1,0.9,'Arbeitsplatte',(160,170,180)); 
        if h>=6: R(x+1.5,y+h/2-0.5,w-3,1.0,'Tisch',(160,170,180))
    for a,b_,c,d,lab,col in items:
        if a+c>x+w-0.3 or b_+d>y+h-0.3: continue
        g.rectangle([ox+a*sc,oy+b_*sc,ox+(a+c)*sc,oy+(b_+d)*sc],fill=col,outline=(90,90,100))
        if c*sc>28: g.text((ox+(a+c/2)*sc,oy+(b_+d/2)*sc),lab,fill=(40,40,40),font=F(max(6,fs-3)),anchor='mm',align='center')
def draw_level(g,b,ox,oy,sc,L,lamp=True,labels=True):
    cs=cells(b,L); fs=max(7,min(11,int(sc*0.62)))
    for (x,y) in cs: g.rectangle([ox+x*sc,oy+y*sc,ox+(x+1)*sc,oy+(y+1)*sc],fill=ROOM)
    # erker/porch/canopy bumps (EG/OG)
    for f in b.get('feats',[]):
        if f[0]=='erker' and L in f[6]:
            _,x,y,w,d,side,lv=f[:7]
            if side=='S': r=[x,y,x+w,y+d]
            elif side=='N': r=[x,y-d,x+w,y]
            elif side=='E': r=[x,y,x+d,y+w]
            else: r=[x-d,y,x,y+w]
            g.rectangle([ox+r[0]*sc,oy+r[1]*sc,ox+r[2]*sc,oy+r[3]*sc],fill=ROOM,outline=WALL,width=3)
            g.rectangle([ox+r[0]*sc+2,oy+r[1]*sc+2,ox+r[2]*sc-2,oy+r[3]*sc-2],outline=WIN,width=2)
    # rooms
    for i,v in enumerate(b['vols']):
        z=v.get('z',0)
        if L==-1: rl=v.get('k') if v.get('ke') and z==0 else None
        elif z<=L<z+v['fl']: rl=v['r'] if L==z else v.get('o',v['r'])
        else: rl=None
        if not rl: continue
        names=prs(rl)
        for _ in range(8):
            rr=pack(names,v['x'],v['y'],v['w'],v['h'])
            bad=[r for r in rr if not r[0].startswith('Treppe') and (min(r[3],r[4])<2.5 or r[3]*r[4]<6)]
            if not bad or len(names)<=1: break
            names=sorted(names,key=lambda r:r[1]); names=[(names[0][0]+' / '+names[1][0],names[0][1]+names[1][1])]+names[2:] if len(names)>1 else names
        for n,x,y,w,h in rr:
            X=ox+x*sc;Y=oy+y*sc
            g.rectangle([X,Y,X+w*sc,Y+h*sc],outline=(165,155,145))
            if n.startswith('Treppe'):
                for k in range(int(h)): g.line([(X+2,Y+k*sc+sc/2),(X+w*sc-2,Y+k*sc+sc/2)],fill=(120,110,100))
                g.text((X+w*sc/2,Y+h*sc/2),'Treppe',fill=(40,40,40),font=F(max(6,fs-1),True),anchor='mm'); continue
            if not b.get('noequip') and not n.startswith('Treppe'): equip_fill(g,ox,oy,sc,n,x,y,w,h,fs)
            if labels:
                lab=n if w*sc>len(n)*fs*0.62 else n[:max(3,int(w*sc/(fs*0.62)))]+'.'
                g.text((X+w*sc/2,Y+h*sc/2),lab,fill=(30,30,30),font=F(fs,True),anchor='mm')
                if sc>=11 and w>=3: g.text((X+w*sc/2,Y+h*sc/2+fs+1),f"{w}x{h}",fill=(100,100,100),font=F(max(6,fs-2)),anchor='mm')
            if lamp:
                nl=max(1,min(6,round(w*h/22)))
                for k in range(nl):
                    cx=X+w*sc*(k+0.5)/nl; cy=Y+min(h*sc*0.18,sc*1.1)
                    g.ellipse([cx-3,cy-3,cx+3,cy+3],fill=LAMP,outline=(150,120,0))
    # walls + windows
    doorcell=set()
    if L==0:
        for s,x,y,w,k in b['doors']:
            for j in range(w): doorcell.add((s,x+(j if s in 'NS' else 0),y+(j if s in 'EW' else 0)))
    for (x,y),i in cs.items():
        for s,(dx,dy) in {'N':(0,-1),'S':(0,1),'W':(-1,0),'E':(1,0)}.items():
            nb=cs.get((x+dx,y+dy))
            if s=='N': p=[(x,y),(x+1,y)]
            elif s=='S': p=[(x,y+1),(x+1,y+1)]
            elif s=='W': p=[(x,y),(x,y+1)]
            else: p=[(x+1,y),(x+1,y+1)]
            P=[(ox+a*sc,oy+c*sc) for a,c in p]
            if nb is None:
                g.line(P,fill=WALL,width=max(3,sc//4))
                if (s,x,y) in doorcell: continue
                v=b['vols'][i]
                if v.get('nowin'): continue
                if (s in 'NS' and x%3==1) or (s in 'EW' and y%3==1):
                    g.line(P,fill=WIN,width=max(3,sc//4)); 
            elif nb!=i: g.line(P,fill=(120,118,124),width=2)
    for s,x,y,w,k in b['doors']:
        if L!=0: continue
        col={'door':DOOR,'gate':GATE,'glass':GLASS}[k]
        if s in 'NS': yy=y+(1 if s=='S' else 0); P=[(ox+x*sc,oy+yy*sc),(ox+(x+w)*sc,oy+yy*sc)]
        else: xx=x+(1 if s=='E' else 0); P=[(ox+xx*sc,oy+y*sc),(ox+xx*sc,oy+(y+w)*sc)]
        g.line(P,fill=col,width=max(4,sc//3))
    for f in b.get('feats',[]):
        if L==0 and f[0] in('cyl','pool','pitch','rail','ring','lat','box'):
            _,x,y,w,h,lab=f[:6]; X=ox+x*sc;Y=oy+y*sc
            col={'cyl':(176,182,190),'pool':(110,170,220),'pitch':(110,170,90),'rail':(100,90,80),'ring':(200,200,210),'lat':(150,150,160),'box':(170,170,178)}[f[0]]
            if f[0]=='cyl': g.ellipse([X,Y,X+w*sc,Y+h*sc],fill=col,outline=(70,70,80),width=2)
            else: g.rectangle([X,Y,X+w*sc,Y+h*sc],fill=col,outline=(70,70,80),width=2)
            if f[0]=='pitch':
                g.line([(X+w*sc/2,Y),(X+w*sc/2,Y+h*sc)],fill=(255,255,255),width=2); 
            if f[0]=='rail':
                for q in range(1,3): g.line([(X+w*sc*q/3,Y),(X+w*sc*q/3,Y+h*sc)],fill=(200,200,200),width=2)
            if w*sc>40 or lab: g.text((X+w*sc/2,Y+h*sc/2),lab[:14],fill=(30,30,30),font=F(max(6,fs-3),True),anchor='mm')
        if f[0]=='equip' and f[6]==L:
            _,x,y,w,h,lab,_l=f[:7]; X=ox+x*sc;Y=oy+y*sc
            col=(190,150,90) if 'Auto' in lab or 'LKW' in lab else (150,160,175)
            g.rectangle([X,Y,X+w*sc,Y+h*sc],fill=col,outline=(70,70,80),width=2)
            g.text((X+w*sc/2,Y+h*sc/2),lab,fill=(30,30,30),font=F(max(7,fs-2),True),anchor='mm',align='center')
    # canopies/porches/chimneys
    for f in b.get('feats',[]):
        if f[0] in('canopy','porch') and L==0:
            _,x,y,w,d=f[:5]
            r=[ox+x*sc,oy+y*sc,ox+(x+w)*sc,oy+(y+d)*sc]
            for t in range(int(r[0]),int(r[2]),8): g.line([(t,r[1]),(t,r[1])],fill=(90,90,90))
            g.rectangle(r,outline=(80,80,130),width=2)
            for px,py in((r[0]+4,r[1]+4),(r[2]-4,r[1]+4),(r[0]+4,r[3]-4),(r[2]-4,r[3]-4)): g.ellipse([px-3,py-3,px+3,py+3],fill=(60,60,70))
            if len(f)>6 and f[6]: g.text(((r[0]+r[2])/2,(r[1]+r[3])/2),f[6],fill=(60,60,120),font=F(8,True),anchor='mm')
        if f[0]=='chimney' and L==0: g.rectangle([ox+f[1]*sc,oy+f[2]*sc,ox+(f[1]+1)*sc,oy+(f[2]+1)*sc],fill=(70,50,45))
def draw_building(g,b,ox,oy,sc,lvl,lamp=True,doorwin=True):
    if 'vols' in b: draw_level(g,b,ox,oy,sc,level_of(lvl),lamp); return [],[]
    return OLD(g,b,ox,oy,sc,lvl,lamp,doorwin)
OLD=gp.draw_building; gp.draw_building=draw_building
def vtop(v): return v.get('zh',0)+v['fl']*v.get('fh',4)
def roofshape(g,v,x0,xb,w,top,sc,col):
    r=v.get('roof','flat'); rh=v.get('rh',0)*sc; ax=v.get('ax','y'); X0=x0; X1=x0+w
    if r=='gable' and ax=='y': g.polygon([(X0-sc*0.4,top),((X0+X1)/2,top-rh),(X1+sc*0.4,top)],fill=RCOL,outline=WALL)
    elif r=='gable': g.polygon([(X0-sc*0.4,top),(X0-sc*0.4+sc*0.5,top-rh),(X1+sc*0.4-sc*0.5,top-rh),(X1+sc*0.4,top)],fill=RCOL,outline=WALL); [g.line([(X0+i*sc,top-1),(X0+i*sc+sc*0.3,top-rh)],fill=(110,50,45)) for i in range(0,int(w/sc),2)]
    elif r=='hip': g.polygon([(X0-sc*0.4,top),(X0+min(w*sc/2-2,rh*1.2),top-rh),(X1-min(w*sc/2-2,rh*1.2),top-rh),(X1+sc*0.4,top)],fill=(140,66,58),outline=WALL)
    elif r=='shed':
        if v.get('sl','L')=='L': g.polygon([(X0-sc*0.3,top),(X1+sc*0.3,top),(X1+sc*0.3,top-rh*0.45),(X0-sc*0.3,top-rh)],fill=RCOL2,outline=WALL)
        else: g.polygon([(X0-sc*0.3,top),(X1+sc*0.3,top),(X1+sc*0.3,top-rh),(X0-sc*0.3,top-rh*0.45)],fill=RCOL2,outline=WALL)
    elif r=='saw':
        n=max(2,int(w//4)); sw=w*sc/n
        for i in range(n): g.polygon([(X0+i*sw,top),(X0+i*sw,top-rh),(X0+(i+1)*sw,top)],fill=RCOL2,outline=WALL); g.line([(X0+i*sw,top-rh),(X0+i*sw,top-rh*0.45)],fill=GLASS,width=2)
    elif r=='spire': g.polygon([(X0-sc*0.2,top),((X0+X1)/2,top-rh),(X1+sc*0.2,top)],fill=(70,80,90),outline=WALL)
    elif r=='pyr': g.polygon([(X0-sc*0.3,top),((X0+X1)/2,top-rh),(X1+sc*0.3,top)],fill=(120,70,60),outline=WALL)
    else: g.rectangle([X0-sc*0.2,top-0.8*sc,X1+sc*0.2,top],fill=(150,150,156),outline=WALL); g.line([(X0,top-0.8*sc),(X1,top-0.8*sc)],fill=(90,90,96),width=2)
def elev3(b):
    bw,bh=b['fp']; vols=b['vols']
    H=max(vtop(v)+v.get('rh',0)+ (4 if v.get('roof')=='spire' else 0) for v in vols)
    for f in b.get('feats',[]):
        if f[0]=='chimney': H=max(H,f[3]+f[4]) if len(f)>4 else H
    sc=max(6,min(24,int(560/bw),int(420/(H+2))))
    ke=any(v.get('ke') for v in vols); kh=4 if ke else 0
    Wp=int(bw*sc)+250; Hp=int((H+2+kh)*sc)+50; gy=int((H+2)*sc)+8; x0=35
    im=Image.new('RGB',(Wp,Hp),(225,236,246)); g=ImageDraw.Draw(im)
    g.rectangle([0,gy,Wp,Hp],fill=(150,170,130)); g.rectangle([0,gy,Wp,gy+2*sc if False else gy+3],fill=(90,90,96))
    if ke:
        xs=[v['x'] for v in vols if v.get('ke')]; xe=[v['x']+v['w'] for v in vols if v.get('ke')]
        g.rectangle([x0+min(xs)*sc,gy+2,x0+max(xe)*sc,gy+kh*sc],fill=(170,150,130),outline=WALL,width=2); g.text((x0+(min(xs)+max(xe))/2*sc,gy+kh*sc/2),'Keller (Ebene -1)',fill=(60,40,30),font=F(10,True),anchor='mm')
    order=sorted(range(len(vols)),key=lambda i:(vols[i]['y'],vtop(vols[i])))
    notes=[]
    for k,i in enumerate(order):
        v=vols[i]; fh=v.get('fh',4); zb=gy-v.get('zh',0)*sc; top=zb-v['fl']*fh*sc; xa=x0+v['x']*sc; w=v['w']*sc
        col=WCOL[i%len(WCOL)]
        g.rectangle([xa,top,xa+w,zb],fill=col,outline=WALL,width=2)
        for fl in range(1,v['fl']): g.line([(xa,zb-fl*fh*sc),(xa+w,zb-fl*fh*sc)],fill=(150,140,130),width=2)
        # Sockel
        if v.get('zh',0)==0: g.rectangle([xa,zb-0.5*sc,xa+w,zb],fill=(150,146,140))
        roofshape(g,v,xa,0,w,top,sc,col)
        # gutter + downpipe
        if v.get('roof') in('gable','hip','shed') : g.line([(xa-2,top+2),(xa+w+2,top+2)],fill=(90,95,100),width=2); g.line([(xa+w-3,top+2),(xa+w-3,zb)],fill=(90,95,100),width=2)
        # windows
        dd=[(x,wid,kd) for s,x,y,wid,kd in b['doors'] if s=='S' and y+1==v['y']+v['h'] and v['x']<=x<v['x']+v['w']]
        if not v.get('nowin'):
            for fl in range(v['fl']):
                yb=zb-(fl*fh+1.0)*sc
                n=max(1,int(v['w']//3))
                for j in range(n):
                    cx=v['x']+(j+0.5)*v['w']/n
                    if fl==0 and any(abs(cx-(x+wid/2))<(wid/2+1.2) for x,wid,kd in dd): continue
                    px=x0+cx*sc-0.6*sc
                    g.rectangle([px-2,yb-1.9*sc,px+1.2*sc+2,yb+0.1*sc],fill=(240,240,236),outline=(110,110,110))
                    g.rectangle([px,yb-1.8*sc,px+1.2*sc,yb],fill=WIN)
                    g.line([(px+0.6*sc,yb-1.8*sc),(px+0.6*sc,yb)],fill=(240,240,240))
        for x,wid,kd in dd:
            if v['y']+v['h']!=max(vv['y']+vv['h'] for vv in vols) and False: pass
            hh={'door':2.2,'gate':3.2,'glass':2.6}[kd]; c={'door':DOOR,'gate':GATE,'glass':GLASS}[kd]
            g.rectangle([x0+x*sc,zb-hh*sc,x0+(x+wid)*sc,zb],fill=c,outline=(50,50,50))
            if kd=='gate':
                for q in range(1,int(hh*2)): g.line([(x0+x*sc,zb-q*0.5*sc),(x0+(x+wid)*sc,zb-q*0.5*sc)],fill=(200,110,30))
        if v.get('sign'): 
            sx=xa+0.5*sc; g.rectangle([sx,top+0.5*sc,sx+min(w-sc,7*sc),top+1.7*sc],fill=SIGN,outline=(120,90,0)); g.text((sx+min(w-sc,7*sc)/2,top+1.1*sc),b['sign'][:18],fill=(80,50,0),font=F(9,True),anchor='mm')
        # Mass
        te=vtop(v); fi=te+v.get('rh',0)
        notes.append(f"{v.get('name','')}: T {te:.1f} / F {fi:.1f}")
    for f in b.get('feats',[]):
        if f[0] in('canopy','porch'):
            _,x,y,w,d,ch=f[:6]; xa=x0+x*sc; yy=gy-ch*sc
            g.rectangle([xa-sc*0.3,yy-0.35*sc,xa+w*sc+sc*0.3,yy],fill=(95,95,110),outline=(40,40,50))
            for px in(xa+2,xa+w*sc-4): g.rectangle([px,yy,px+3,gy],fill=(70,70,80))
            if w>8:
                for px in range(int(xa+4*sc),int(xa+w*sc-2),int(4*sc)): g.rectangle([px,yy,px+3,gy],fill=(70,70,80))
        if f[0]=='chimney': 
            _,x,y,zb,hh=f[:5]; g.rectangle([x0+x*sc,gy-(zb+hh)*sc,x0+(x+1)*sc,gy-zb*sc],fill=(110,70,60),outline=(50,30,30)); g.rectangle([x0+x*sc-2,gy-(zb+hh)*sc-3,x0+(x+1)*sc+2,gy-(zb+hh)*sc],fill=(70,60,60))
        if f[0]=='roofbox':
            _,x,y,w,d,zb,hh=f[:7]; g.rectangle([x0+x*sc,gy-(zb+hh)*sc,x0+(x+w)*sc,gy-zb*sc],fill=(140,140,146),outline=(60,60,66)); g.text((x0+(x+w/2)*sc,gy-(zb+hh/2)*sc),'Technik' if w*sc>40 else 'T',fill=(40,40,40),font=F(8),anchor='mm')
        if f[0]=='dormer':
            _,x,y,w,vi,zb=f[:6]; hh=1.8*sc; xa=x0+x*sc; yb=gy-zb*sc
            g.rectangle([xa,yb-hh,xa+w*sc,yb],fill=(226,214,196),outline=WALL); g.polygon([(xa-3,yb-hh),(xa+w*sc/2,yb-hh-sc*1.1),(xa+w*sc+3,yb-hh)],fill=(130,60,52),outline=WALL); g.rectangle([xa+w*sc*0.25,yb-hh*0.8,xa+w*sc*0.75,yb-hh*0.15],fill=WIN)
        if f[0]=='mast':
            _,x,hh=f[:3]; g.rectangle([x0+x*sc,gy-hh*sc,x0+x*sc+3,gy],fill=(80,80,90)); g.rectangle([x0+x*sc-8,gy-hh*sc-14,x0+x*sc+11,gy-hh*sc+4],fill=SIGN,outline=(120,90,0)); g.text((x0+x*sc+1,gy-hh*sc-5),'€',fill=(80,50,0),font=F(9,True),anchor='mm')
    for q,t in enumerate(notes): g.text((Wp-175,12+q*14),t,fill=(40,40,60),font=F(10,True))
    g.text((Wp/2,Hp-10),"Ansicht Straßenseite (T = Traufe, F = First, in m)",fill=(255,255,255),font=F(10,True),anchor='mm')
    return im
def roof_img(b):
    bw,bh=b['fp']; sc=max(7,min(16,int(330/bw),int(300/bh)))
    W=bw*sc+10;H=bh*sc+34; im=Image.new('RGB',(W,H),(250,250,248)); g=ImageDraw.Draw(im)
    g.text((4,4),'Dachaufsicht (Silhouette)',fill=(20,20,20),font=F(12,True))
    ox,oy=5,26
    for v in sorted(b['vols'],key=vtop):
        x,y,w,h=v['x'],v['y'],v['w'],v['h']; r=v.get('roof','flat'); ax=v.get('ax','y')
        R_=[ox+x*sc,oy+y*sc,ox+(x+w)*sc,oy+(y+h)*sc]
        c=FLAT if r in('flat','saw') else ((70,80,90) if r=='spire' else RCOL)
        g.rectangle(R_,fill=c,outline=WALL,width=2)
        cx=(R_[0]+R_[2])/2; cy=(R_[1]+R_[3])/2
        if r=='gable':
            if ax=='y': g.line([(cx,R_[1]),(cx,R_[3])],fill=(240,220,200),width=3)
            else: g.line([(R_[0],cy),(R_[2],cy)],fill=(240,220,200),width=3)
        elif r=='hip':
            g.line([(R_[0],R_[1]),(R_[0]+min(w,h)*sc/2,R_[1]+min(w,h)*sc/2)],fill=(240,220,200),width=2); g.line([(R_[2],R_[1]),(R_[2]-min(w,h)*sc/2,R_[1]+min(w,h)*sc/2)],fill=(240,220,200),width=2); g.line([(R_[0],R_[3]),(R_[0]+min(w,h)*sc/2,R_[3]-min(w,h)*sc/2)],fill=(240,220,200),width=2); g.line([(R_[2],R_[3]),(R_[2]-min(w,h)*sc/2,R_[3]-min(w,h)*sc/2)],fill=(240,220,200),width=2)
            if w>=h: g.line([(R_[0]+h*sc/2,cy),(R_[2]-h*sc/2,cy)],fill=(240,220,200),width=3)
            else: g.line([(cx,R_[1]+w*sc/2),(cx,R_[3]-w*sc/2)],fill=(240,220,200),width=3)
        elif r in('spire','pyr'):
            g.line([(R_[0],R_[1]),(R_[2],R_[3])],fill=(220,220,230)); g.line([(R_[2],R_[1]),(R_[0],R_[3])],fill=(220,220,230))
        elif r=='shed':
            g.line([(R_[0]+3,cy),(R_[2]-3,cy)] if ax=='x' else [(cx,R_[1]+3),(cx,R_[3]-3)],fill=(240,220,200),width=2); g.text((cx,cy),'Pult',fill=(255,255,255),font=F(8,True),anchor='mm')
        elif r=='saw':
            for t in range(int(R_[0]),int(R_[2]),int(sc*4)): g.line([(t,R_[1]),(t,R_[3])],fill=GLASS,width=2)
        else: g.rectangle([R_[0]+3,R_[1]+3,R_[2]-3,R_[3]-3],outline=(90,90,96))
    for f in b.get('feats',[]):
        if f[0] in('canopy','porch'):
            g.rectangle([ox+f[1]*sc,oy+f[2]*sc,ox+(f[1]+f[3])*sc,oy+(f[2]+f[4])*sc],fill=(130,130,160),outline=(60,60,100),width=2)
        if f[0]=='chimney': g.rectangle([ox+f[1]*sc,oy+f[2]*sc,ox+(f[1]+1)*sc,oy+(f[2]+1)*sc],fill=(50,35,30))
        if f[0]=='roofbox': g.rectangle([ox+f[1]*sc,oy+f[2]*sc,ox+(f[1]+f[3])*sc,oy+(f[2]+f[4])*sc],fill=(190,190,196),outline=(50,50,50)); 
        if f[0]=='dormer': g.rectangle([ox+f[1]*sc,oy+f[2]*sc,ox+(f[1]+f[3])*sc,oy+(f[2]+1.5)*sc],fill=(190,100,90),outline=(50,30,30))
        if f[0]=='helipad': 
            cx,cy=ox+f[1]*sc,oy+f[2]*sc; g.ellipse([cx-f[3]*sc/2,cy-f[3]*sc/2,cx+f[3]*sc/2,cy+f[3]*sc/2],outline=(255,255,255),width=3); g.text((cx,cy),'H',fill=(255,255,255),font=F(16,True),anchor='mm')
    return im
def silhouette(b):
    tr=sorted({round(vtop(v),1) for v in b['vols']}); fs=sorted({round(vtop(v)+v.get('rh',0),1) for v in b['vols']})
    fr=sorted({v['y']+v['h'] for v in b['vols']})
    return f"Silhouette: {len(tr)} Traufhöhen ({', '.join(map(str,tr))} m), {len(fs)} Firsthöhen, {len(fr)} Frontfluchten (Vor-/Rücksprünge), {len(b['vols'])} Baukörper, {sum(1 for f in b.get('feats',[]) if f[0] in('canopy','porch','erker','dormer','chimney','roofbox'))} Anbauten/Aufbauten"
def build3(b,out):
    norm(b)
    b['lot']=(max(b['lot'][0],b['fp'][0]+8),max(b['lot'][1],b['fp'][1]+8))  # alles bleibt auf dem Grundstück
    lot,(lx0,ly0)=gp.lot_img(b); e=elev3(b)
    import iso
    lw,lh=b['lot']; bw0,bh0=b['fp']
    isoim=iso.iso(b,lx0,ly0,max(0,lx0-8),max(0,ly0-6),min(lw,lx0+bw0+10),min(lh,ly0+bh0+12))
    isoim.thumbnail((1100,720)); isoim.save(out.replace('.png','_iso.png'))
    panels=[]
    maxL=max(v.get('z',0)+v['fl'] for v in b['vols'])
    def lp(L,title):
        bw,bh=b['fp']; sc=max(7,min(16,int(330/bw),int(300/bh))); im=Image.new('RGB',(bw*sc+10,bh*sc+34),(250,250,248)); g=ImageDraw.Draw(im)
        g.text((4,4),title,fill=(20,20,20),font=F(12,True)); draw_level(g,b,5,26,sc,L); return im
    panels.append(lp(0,'Erdgeschoss (Detail)')) if False else None
    sig=[];
    for L in range(1,maxL):
        c=sorted(cells(b,L).items()); 
        if sig and sig[-1][1]==c: sig[-1][0].append(L)
        else: sig.append(([L],c))
    for Ls,_ in sig: panels.append(lp(Ls[0],'Obergeschoss %d'%Ls[0] if len(Ls)==1 else 'Obergeschoss %d–%d (gleich)'%(Ls[0],Ls[-1])))
    if any(v.get('ke') for v in b['vols']): panels.append(lp(-1,'Keller (Ebene -1)'))
    panels.append(roof_img(b))
    head=70; side=250; pw=sum(p.width+10 for p in panels)
    Wt=max(isoim.width+20,lot.width+side,e.width+pw+30)+30
    row2=max(e.height,max([p.height for p in panels] or [0]))
    Ht=head+isoim.height+14+lot.height+14+row2+20
    im=Image.new('RGB',(Wt,Ht),(250,250,248)); g=ImageDraw.Draw(im)
    g.text((20,10),f"Bau-Blatt {b['n']} – {b['title']}  (v3, gegliederte Baukörper)",fill=(20,20,20),font=F(19,True))
    g.text((20,38),b['sub'],fill=(80,80,80),font=F(11)); g.text((20,54),silhouette(b),fill=(20,90,40),font=F(11,True))
    im.paste(isoim,(20,head)); g.text((24,head+4),'Isometrie (Blick von Südost, Licht von West)',fill=(20,20,20),font=F(12,True)); head2=head; head=head+isoim.height+14
    im.paste(lot,(20,head))
    lx=lot.width+40; ly=head
    items=[(WALL,'Außenwand (Vollblock)'),(ROOM,'Raum innen'),(DOOR,'Tür 1x2'),(GATE,'Tor / Rolltor'),(GLASS,'Glasfront/Windfang'),(WIN,'Fenster 1x1'),(SIGN,'Schild / Billboard'),(LAMP,'Lampe je Raum'),((95,95,110),'Vordach / Veranda / Tankdach'),(ASPH,'Asphalt'),(GRAV,'Schotter')]
    g.text((lx,ly),'Legende',fill=(20,20,20),font=F(13,True))
    for i,(c,t) in enumerate(items):
        g.rectangle([lx,ly+24+i*22,lx+16,ly+38+i*22],fill=c,outline=(60,60,60)); g.text((lx+24,ly+31+i*22),t,fill=(30,30,30),font=F(11),anchor='lm')
    g.text((lx,ly+280),f"Grundstück {b['lot'][0]}x{b['lot'][1]} m, Form {b['shape']}\nRaster 1 m, stark = 5 m",fill=(60,60,60),font=F(11))
    g.text((lx,ly+330),'Planer-Skizze v3: Baukörper,\nDachformen, Anbauten nach\nMega-Prompt Q2/Q5 (keine\nSchuhkartons). Maße [Plan],\nGliederung Vorschlag.',fill=(120,50,50),font=F(10))
    yy=head+lot.height+14
    im.paste(e,(20,yy)); xx=20+e.width+10; yy2=yy
    for p in panels: im.paste(p,(xx,yy2)); xx+=p.width+10
    im.save(out)
