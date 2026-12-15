from PIL import Image, ImageDraw, ImageFont
import random,math
F=lambda n,b=False: ImageFont.truetype('/usr/share/fonts/truetype/dejavu/DejaVuSans%s.ttf'%('-Bold' if b else ''),n)
WALL=(92,92,98); ROOM=(236,232,222); GRASS=(212,226,200); OUT=(232,236,228); DOOR=(60,170,90); GATE=(230,140,40); WIN=(70,140,220); SIGN=(240,200,30); LAMP=(255,235,120); EX=(190,190,200)
ASPH=(104,106,112); GRAV=(198,184,150); PAVE=(176,170,164)
GCOL={'asphalt':ASPH,'gravel':GRAV,'pave':PAVE}
def poly(shape,w,h):
    if shape=='L': return [(0,0),(w*0.55,0),(w*0.55,h*0.38),(w,h*0.38),(w,h),(0,h)]
    if shape=='Eck': return [(0,0),(w,0),(w,h*0.62),(w*0.72,h),(0,h)]
    if shape=='Keil': return [(0,0),(w,h*0.15),(w,h),(0,h)]
    if shape=='Trapez': return [(w*0.1,0),(w*0.9,0),(w,h),(0,h)]
    if shape=='Tief': return [(0,0),(w,0),(w,h),(0,h)]
    if shape=='U': return [(0,0),(w*0.3,0),(w*0.3,h*0.3),(w*0.7,h*0.3),(w*0.7,0),(w,0),(w,h),(0,h)]
    return [(0,0),(w,0),(w,h),(0,h)]
def tex(im,box,kind,seed=1):
    x0,y0,x1,y1=[int(v) for v in box]; g=ImageDraw.Draw(im); r=random.Random(seed)
    g.rectangle([x0,y0,x1,y1],fill=GCOL[kind])
    n=int((x1-x0)*(y1-y0)/40)
    for _ in range(n):
        x=r.randint(x0,max(x0,x1-1)); y=r.randint(y0,max(y0,y1-1))
        c=(88,90,96) if kind=='asphalt' else ((176,160,126) if kind=='gravel' else (150,146,140))
        g.point((x,y),fill=c)
    if kind=='asphalt':
        for xx in range(x0+10,x1-6,30): g.line([(xx,y1-12),(xx,y1-2)],fill=(220,220,220),width=1)
def pack(rooms,x,y,w,h):
    # rooms: [(name,weight)] -> [(name,x,y,w,h)] on integer grid
    if not rooms: return []
    if len(rooms)==1: return [(rooms[0][0],x,y,w,h)]
    rooms=sorted(rooms,key=lambda r:-r[1]); tot=sum(r[1] for r in rooms)
    a=[];b=[];sa=0
    for r in rooms:
        if sa<tot/2 or not a: a.append(r); sa+=r[1]
        else: b.append(r)
    if not b: b=[a.pop()]; sa-=b[0][1]
    ratio=sa/tot
    if w>=h:
        cw=max(2,min(w-2,round(w*ratio))); return pack(a,x,y,cw,h)+pack(b,x+cw,y,w-cw,h)
    ch=max(2,min(h-2,round(h*ratio))); return pack(a,x,y,w,ch)+pack(b,x,y+ch,w,h-ch)
def prs(lst): 
    o=[]
    for s in lst:
        n,a=s.split(':'); o.append((n,float(a)))
    return o
def level_rooms(b,lvl,iw,ih):
    names0=prs(b['ke_'] if lvl=='ke' else b[lvl])
    names=list(names0)
    for _ in range(8):
        rr=level_rooms0(b,lvl,iw,ih,names)
        bad=[r for r in rr if not r[0].startswith('Treppe') and (min(r[3],r[4])<2.5 or r[3]*r[4]<6)]
        if not bad or len(names)<=2: return rr
        names=sorted(names,key=lambda r:r[1])
        a,c=names[0],names[1]
        names=[(a[0]+' / '+c[0],a[1]+c[1])]+names[2:]
    return rr
def level_rooms0(b,lvl,iw,ih,names):
    stair=(iw>=8 and ih>=7 and (b['fl']>1 or b['ke']))
    rects=[]
    if stair:
        sw,sh=3,4; rects.append(('Treppe/Lift',iw-sw,0,sw,sh))
        tot=sum(a for _,a in names); A=(iw-sw)*ih; B=sw*(ih-sh)
        left=[];right=[];sr=0
        for n,a in sorted(names,key=lambda r:-r[1]):
            if sr<tot*B/(A+B)*0.8 and len(names)-len(right)>1 and a<=B*0.9*tot/(A+B) : right.append((n,a)); sr+=a
            else: left.append((n,a))
        if not left: left=[right.pop()]
        rects+=pack(left,0,0,iw-sw,ih)
        if right: rects+=pack(right,iw-sw,sh,sw,ih-sh)
        else: rects.append(('Flur',iw-sw,sh,sw,ih-sh))
    else: rects=pack(names,0,0,iw,ih)
    return rects
def draw_building(g,b,ox,oy,sc,lvl,lamp=True,doorwin=True):
    bw,bh=b['fp']; iw,ih=bw-2,bh-2
    g.rectangle([ox,oy,ox+bw*sc,oy+bh*sc],fill=WALL)
    g.rectangle([ox+sc,oy+sc,ox+(bw-1)*sc,oy+(bh-1)*sc],fill=ROOM)
    rr=level_rooms(b,lvl,iw,ih); fs=max(7,min(11,int(sc*0.62)))
    for n,x,y,w,h in rr:
        X=ox+(x+1)*sc;Y=oy+(y+1)*sc
        g.rectangle([X,Y,X+w*sc,Y+h*sc],outline=(150,140,130))
        if n.startswith('Treppe'):
            for i in range(int(h)):
                g.line([(X+2,Y+i*sc+sc/2),(X+w*sc-2,Y+i*sc+sc/2)],fill=(120,110,100))
            g.text((X+w*sc/2,Y+h*sc/2),'Treppe\nLift',fill=(40,40,40),font=F(fs,True),anchor='mm',align='center')
            continue
        lab=n if w*sc>len(n)*fs*0.62 else n[:max(3,int(w*sc/(fs*0.62)))]+'.'
        g.text((X+w*sc/2,Y+h*sc/2),lab,fill=(30,30,30),font=F(fs,True),anchor='mm')
        if sc>=11: g.text((X+w*sc/2,Y+h*sc/2+fs+1),f"{w}x{h}",fill=(100,100,100),font=F(max(6,fs-2)),anchor='mm')
        if lamp:
            nl=max(1,min(6,round(w*h/22)))
            for i in range(nl):
                cx=X+w*sc*(i+0.5)/nl; cy=Y+min(h*sc*0.18,sc*1.1)
                g.ellipse([cx-3,cy-3,cx+3,cy+3],fill=LAMP,outline=(150,120,0))
    gates=[];doors=[];wins=[]
    if doorwin:
        if lvl=='eg':
            gcount=b.get('gates',0); 
            if gcount:
                gw=4; gap=(bw-2-gcount*gw)/(gcount+1)
                for i in range(gcount):
                    gx=1+gap*(i+1)+gw*i; gates.append((gx,bh-1,gw,1))
            dx=bw-3 if gcount else max(1,(bw//2)-1)
            if b.get('door_left'): dx=1
            doors.append((dx,bh-1,2,1))
        for x in range(2,bw-2,4):
            if lvl in('eg','og'):
                if not any(abs(x-gx-1)<3 or (gx<=x<=gx+gw) for gx,_,gw,_ in gates) and not any(abs(x-d[0])<2 for d in doors): wins.append((x,bh-1,1,1))
                wins.append((x,0,1,1))
        for y in range(3,bh-2,5):
            wins.append((0,y,1,1)); wins.append((bw-1,y,1,1))
    for x,y,w,h in wins: g.rectangle([ox+x*sc,oy+y*sc,ox+(x+w)*sc,oy+(y+h)*sc],fill=WIN)
    for x,y,w,h in doors: g.rectangle([ox+x*sc,oy+y*sc,ox+(x+w)*sc,oy+(y+h)*sc],fill=DOOR)
    for x,y,w,h in gates: g.rectangle([ox+x*sc,oy+y*sc,ox+(x+w)*sc,oy+(y+h)*sc],fill=GATE)
    return gates,doors
def lot_img(b):
    lw,lh=b['lot']; sc=max(7,min(22,int(780/lw),int(560/lh)))
    W=int(lw*sc);H=int(lh*sc)
    im=Image.new('RGB',(W,H),OUT); g=ImageDraw.Draw(im)
    pg=[(x*sc,y*sc) for x,y in poly(b['shape'],lw,lh)]
    mask=Image.new('L',(W,H),0); ImageDraw.Draw(mask).polygon(pg,fill=255)
    lay=Image.new('RGB',(W,H),GRASS); lg=ImageDraw.Draw(lay)
    for x in range(0,lw+1): lg.line([(x*sc,0),(x*sc,H)],fill=(200,214,190) if x%5 else (176,194,166))
    for y in range(0,lh+1): lg.line([(0,y*sc),(W,y*sc)],fill=(200,214,190) if y%5 else (176,194,166))
    bw,bh=b['fp']
    if b['shape']=='L': x0=2; y0=max(2,int(lh*0.38)+2)
    elif b['shape']=='Eck': x0=2;y0=3
    elif b['shape']=='U': x0=2;y0=int(lh*0.3)+2
    elif b['shape']=='Keil': x0=2;y0=int(lh*0.15)+3
    else: x0=max(2,(lw-bw)//2-b.get('dx',0)); y0=b.get('y0',3)
    y0=min(y0,lh-bh-3); x0=min(x0,lw-bw-1); x0=max(x0,1); y0=max(y0,1)
    gnd=b['ground']; 
    sdepth=lh-(y0+bh); 
    if gnd.get('S') and sdepth>2:
        tex(lay,(0,(y0+bh)*sc,W,H),gnd['S'][0],1); lg.text((W/2,(y0+bh+sdepth/2)*sc),gnd['S'][1],fill=(255,255,255) if gnd['S'][0]=='asphalt' else (70,60,40),font=F(11,True),anchor='mm')
    ex=lw-(x0+bw)
    if gnd.get('E') and ex>3:
        tex(lay,((x0+bw)*sc,y0*sc,W,(y0+bh)*sc),gnd['E'][0],2); lg.text(((x0+bw+ex/2)*sc,(y0+bh/2)*sc),gnd['E'][1],fill=(255,255,255) if gnd['E'][0]=='asphalt' else (70,60,40),font=F(10,True),anchor='mm')
    if gnd.get('W') and x0>3:
        tex(lay,(0,y0*sc,x0*sc,(y0+bh)*sc),gnd['W'][0],3); lg.text((x0*sc/2,(y0+bh/2)*sc),gnd['W'][1],fill=(70,60,40),font=F(9,True),anchor='mm')
    if gnd.get('N') and y0>3:
        tex(lay,(0,0,W,y0*sc),gnd['N'][0],4); lg.text((W/2,y0*sc/2),gnd['N'][1],fill=(70,60,40),font=F(10,True),anchor='mm')
    for zi,(zk,za,zc,zw,zh) in enumerate(b.get('zones',[])):
        tex(lay,((x0+za)*sc,(y0+zc)*sc,(x0+za+zw)*sc,(y0+zc+zh)*sc),zk,11+zi)
    if b['shape']=='Hang':
        for i in range(1,8): lg.arc([-W*0.2,-H*0.1+i*H*0.12,W*1.2,H*0.5+i*H*0.12],200,340,fill=(150,130,100),width=1)
        lg.text((W-6,8),'Hang (Böschung, S18)',fill=(110,90,60),font=F(10,True),anchor='ra')
    # extras
    cx=x0+bw+2; cy=y0; ey=cy; px=1
    placed=[]
    for lab,w,h,t in b.get('extras',[]):
        w=int(w);h=int(h)
        if cx+w<=lw-1 and ey+h<=y0+bh+ (sdepth if not gnd.get('E') else 0)+0 and ey+h<=lh-1:
            X,Y=cx,ey; ey+=h+1
        else:
            X=max(1,lw-w-1); Y=min(lh-h-1,max(1,y0-h-1)) if y0>h+1 else max(1,lh-h-1); X=px; px+=w+1
            if px>lw: px=1
        if t=='bld':
            lg.rectangle([X*sc,Y*sc,(X+w)*sc,(Y+h)*sc],fill=WALL); lg.rectangle([(X+1)*sc,(Y+1)*sc,(X+w-1)*sc,(Y+h-1)*sc],fill=ROOM)
            lg.text(((X+w/2)*sc,(Y+h/2)*sc),f"{lab}\n{w}x{h}",fill=(30,30,30),font=F(9,True),anchor='mm',align='center')
        else:
            lg.rectangle([X*sc,Y*sc,(X+w)*sc,(Y+h)*sc],fill=EX,outline=(110,110,120))
            lg.text(((X+w/2)*sc,(Y+h/2)*sc),lab,fill=(40,40,40),font=F(8),anchor='mm',align='center')
    draw_building(lg,b,x0*sc,y0*sc,sc,'eg')
    # sign
    sx=(x0+bw+1.5)*sc; sy=(y0+bh+1.2)*sc
    lg.rectangle([sx-7,sy-7,sx+7,sy+7],fill=SIGN,outline=(120,90,0)); lg.text((sx+11,sy),b['sign'],fill=(90,60,0),font=F(9,True),anchor='lm')
    im.paste(lay,(0,0),mask)
    g=ImageDraw.Draw(im); g.line(pg+[pg[0]],fill=(110,140,90),width=3)
    g.text((W/2,H-8),'STRASSE',fill=(70,70,70),font=F(10,True),anchor='mm')
    return im,(x0,y0)
def elev_img(b):
    bw,bh=b['fp']; fl=b['fl']; fh=b.get('fh',4); roof=b.get('roof','gable'); sc=max(6,min(18,int(560/bw)))
    kh=4 if b['ke'] else 0; hr=b.get('roofh',3)
    Wp=int(bw*sc)+60; Hp=int((fl*fh+hr+kh+2)*sc)+40
    im=Image.new('RGB',(Wp,Hp),(225,236,246)); g=ImageDraw.Draw(im)
    gy=int((fl*fh+hr+2)*sc)+6; x0=30
    g.rectangle([0,gy,Wp,Hp],fill=(150,170,130))
    if kh: 
        g.rectangle([x0,gy,x0+bw*sc,gy+kh*sc],fill=(170,150,130),outline=WALL,width=2); g.text((x0+bw*sc/2,gy+kh*sc/2),'Keller (Ebene -1)',fill=(60,40,30),font=F(10,True),anchor='mm')
    top=gy-fl*fh*sc
    g.rectangle([x0,top,x0+bw*sc,gy],fill=(214,200,180),outline=WALL,width=2)
    for i in range(1,fl): g.line([(x0,gy-i*fh*sc),(x0+bw*sc,gy-i*fh*sc)],fill=(150,140,130),width=2)
    if roof=='gable': g.polygon([(x0-6,top),(x0+bw*sc/2,top-hr*sc),(x0+bw*sc+6,top)],fill=(150,70,60),outline=WALL)
    elif roof=='shed': g.polygon([(x0-4,top),(x0+bw*sc+4,top),(x0+bw*sc+4,top-1.2*sc),(x0-4,top-2.2*sc)],fill=(120,120,130),outline=WALL)
    else: g.rectangle([x0-4,top-0.7*sc,x0+bw*sc+4,top],fill=(120,120,130),outline=WALL)
    gates=b.get('gates',0)
    for f in range(fl):
        for x in range(2,bw-2,4):
            if f==0 and (gates and any(abs(x-(1+(bw-2-gates*4)/(gates+1)*(i+1)+4*i)-1)<3 for i in range(gates))): continue
            if f==0 and not gates and abs(x-(bw//2-1))<2: continue
            y=gy-(f*fh+3)*sc; g.rectangle([x0+x*sc,y,x0+(x+1.2)*sc,y+1.3*sc],fill=WIN)
    if gates:
        gap=(bw-2-gates*4)/(gates+1)
        for i in range(gates):
            gx=1+gap*(i+1)+4*i; g.rectangle([x0+gx*sc,gy-4*sc,x0+(gx+4)*sc,gy],fill=GATE)
        dx=bw-3
    else: dx=max(1,bw//2-1)
    g.rectangle([x0+dx*sc,gy-2.2*sc,x0+(dx+2)*sc,gy],fill=DOOR)
    sw=min(bw-2,max(4,bw//3)); g.rectangle([x0+1*sc,top+0.4*sc,x0+(1+sw)*sc,top+1.5*sc],fill=SIGN,outline=(120,90,0)); g.text((x0+(1+sw/2)*sc,top+0.95*sc),b['sign'][:16],fill=(80,50,0),font=F(9,True),anchor='mm')
    g.text((Wp/2,Hp-10),f"Ansicht Straßenseite, {fl} Geschoss(e){' + Keller' if b['ke'] else ''}",fill=(255,255,255),font=F(10,True),anchor='mm')
    return im
def level_panel(b,lvl,title):
    bw,bh=b['fp']; sc=max(7,min(16,int(330/bw),int(300/bh)))
    W=bw*sc+10;H=bh*sc+34
    im=Image.new('RGB',(W,H),(250,250,248)); g=ImageDraw.Draw(im)
    g.text((4,4),title,fill=(20,20,20),font=F(12,True))
    draw_building(g,b,5,26,sc,lvl,doorwin=True)
    return im
def build(b,out):
    lot,(x0,y0)=lot_img(b); e=elev_img(b)
    panels=[]
    if b['fl']>1 or b['ke']:
        if b['fl']>1: panels.append(level_panel(b,'og',f"Obergeschoss (OG{'–OG'+str(b['fl']-1) if b['fl']>2 else ''}, je gleich)"))
        if b['ke']: panels.append(level_panel(b,'ke','Keller (Ebene -1)'))
    head=64; side=250
    pw=sum(p.width+10 for p in panels)
    Wt=max(lot.width+side,e.width+pw+20,pw)+30
    Ht=head+lot.height+14+max(e.height,max([p.height for p in panels] or [0]))+20
    im=Image.new('RGB',(Wt,Ht),(250,250,248)); g=ImageDraw.Draw(im)
    g.text((20,10),f"Bau-Blatt {b['n']} – {b['title']}",fill=(20,20,20),font=F(19,True))
    g.text((20,40),b['sub'],fill=(80,80,80),font=F(11))
    im.paste(lot,(20,head))
    lx=lot.width+40; ly=head
    items=[(WALL,'Wand (1 Vollblock)'),(ROOM,'Raum innen'),(DOOR,'Tür 1x2'),(GATE,'Tor / Rolltor'),(WIN,'Fenster 1x1'),(SIGN,'Schild / Billboard'),(LAMP,'Lampe je Raum'),(ASPH,'Asphalt'),(GRAV,'Schotter'),(EX,'Ausstattung')]
    g.text((lx,ly),'Legende',fill=(20,20,20),font=F(13,True))
    for i,(c,t) in enumerate(items):
        g.rectangle([lx,ly+24+i*22,lx+16,ly+38+i*22],fill=c,outline=(60,60,60)); g.text((lx+24,ly+31+i*22),t,fill=(30,30,30),font=F(11),anchor='lm')
    g.text((lx,ly+262),f"Grundstück {b['lot'][0]}x{b['lot'][1]} m,\nForm: {b['shape']}\nRaster 1 m, stark = 5 m",fill=(60,60,60),font=F(11))
    g.text((lx,ly+330),'Planer-Skizze, schematisch.\nMaße [Plan], Raumlage\nVorschlag (V1). Außenflächen\nAsphalt/Schotter nach Sinn.',fill=(120,50,50),font=F(10))
    yy=head+lot.height+14
    im.paste(e,(20,yy)); xx=20+e.width+20
    for p in panels: im.paste(p,(xx,yy)); xx+=p.width+10
    im.save(out)
