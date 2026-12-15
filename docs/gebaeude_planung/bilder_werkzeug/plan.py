from PIL import Image, ImageDraw, ImageFont
import sys,os
S=22
F=lambda n,b=False: ImageFont.truetype('/usr/share/fonts/truetype/dejavu/DejaVuSans%s.ttf'%('-Bold' if b else ''),n)
WALL=(92,92,98); ROOM=(236,232,222); GRASS=(212,226,200); LOT=(120,150,100); DOOR=(60,170,90); GATE=(230,140,40); WIN=(70,140,220); SIGN=(240,200,30); LAMP=(255,235,120); EX=(190,190,200)
def draw_plan(d,img_w=None):
    lw,lh=d['lot']; W=lw*S; H=lh*S
    im=Image.new('RGB',(W,H),GRASS); g=ImageDraw.Draw(im)
    for x in range(0,lw+1):
        g.line([(x*S,0),(x*S,H)],fill=(200,214,190) if x%5 else (176,194,166),width=1)
    for y in range(0,lh+1):
        g.line([(0,y*S),(W,y*S)],fill=(200,214,190) if y%5 else (176,194,166),width=1)
    for lab,x,y,w,h,col in d.get('extras',[]):
        g.rectangle([x*S,y*S,(x+w)*S,(y+h)*S],fill=col,outline=(110,110,120))
        g.text(((x+w/2)*S,(y+h/2)*S),lab,fill=(40,40,40),font=F(10),anchor='mm')
    for x,y,w,h in d['parts']:
        g.rectangle([x*S,y*S,(x+w)*S,(y+h)*S],fill=WALL)
        g.rectangle([(x+1)*S,(y+1)*S,(x+w-1)*S,(y+h-1)*S],fill=ROOM)
    for lab,x,y,w,h,l in d['rooms']:
        g.rectangle([x*S,y*S,(x+w)*S,(y+h)*S],outline=(150,140,130),width=1)
        g.text(((x+w/2)*S,(y+h/2)*S),lab,fill=(30,30,30),font=F(10,True),anchor='mm')
        g.text(((x+w/2)*S,(y+h/2)*S+13),f"{w}x{h}",fill=(90,90,90),font=F(9),anchor='mm')
        for i in range(l):
            cx=x*S+S*(0.8+ (w-1.6)*(i+0.5)/max(l,1)); cy=y*S+S*0.8
            g.ellipse([cx-5,cy-5,cx+5,cy+5],fill=LAMP,outline=(150,120,0))
    for x,y,w,h in d.get('windows',[]): g.rectangle([x*S,y*S,(x+w)*S,(y+h)*S],fill=WIN)
    for x,y,w,h in d.get('doors',[]): g.rectangle([x*S,y*S,(x+w)*S,(y+h)*S],fill=DOOR)
    for x,y,w,h in d.get('gates',[]): g.rectangle([x*S,y*S,(x+w)*S,(y+h)*S],fill=GATE)
    for lab,x,y in d.get('signs',[]):
        g.rectangle([x*S-8,y*S-8,x*S+8,y*S+8],fill=SIGN,outline=(120,90,0))
        g.text((x*S+14,y*S),lab,fill=(90,60,0),font=F(10,True),anchor='lm')
    g.rectangle([0,0,W-1,H-1],outline=LOT,width=3)
    g.text((W/2,H-10),'STRASSE (Eingang/Zufahrt)',fill=(80,80,80),font=F(10,True),anchor='mm')
    return im
def draw_elev(d):
    e=d['elev']; w=e['width']; fl=e['floors']; fh=e.get('fh',4)
    hroof=e.get('roofh',3); Wp=int(w*S)+40; Hp=int((fl*fh+hroof+2)*S)+30
    im=Image.new('RGB',(Wp,Hp),(225,236,246)); g=ImageDraw.Draw(im)
    gy=Hp-24; x0=20
    g.rectangle([0,gy,Wp,Hp],fill=(150,170,130))
    top=gy-fl*fh*S
    g.rectangle([x0,top,x0+w*S,gy],fill=(214,200,180),outline=WALL,width=2)
    for i in range(1,fl): g.line([(x0,gy-i*fh*S),(x0+w*S,gy-i*fh*S)],fill=(150,140,130),width=2)
    r=e['roof']
    if r=='gable': g.polygon([(x0-8,top),(x0+w*S/2,top-hroof*S),(x0+w*S+8,top)],fill=(150,70,60),outline=WALL)
    elif r=='hip': g.polygon([(x0-8,top),(x0+2*S,top-hroof*S),(x0+w*S-2*S,top-hroof*S),(x0+w*S+8,top)],fill=(150,70,60),outline=WALL)
    elif r=='shed': g.polygon([(x0-4,top),(x0+w*S+4,top),(x0+w*S+4,top-1.2*S),(x0-4,top-2.2*S)],fill=(120,120,130),outline=WALL)
    else: g.rectangle([x0-4,top-0.6*S,x0+w*S+4,top],fill=(120,120,130),outline=WALL)
    for x,ww,f,h in e.get('windows',[]):
        y=gy-(f*fh+1)*S-h*S+S; g.rectangle([x0+x*S,y,x0+(x+ww)*S,y+h*S],fill=WIN,outline=(30,60,120))
    for x,ww,hh in e.get('doors',[]): g.rectangle([x0+x*S,gy-hh*S,x0+(x+ww)*S,gy],fill=DOOR,outline=(20,80,40))
    for x,ww,hh in e.get('gates',[]): g.rectangle([x0+x*S,gy-hh*S,x0+(x+ww)*S,gy],fill=GATE,outline=(120,60,0))
    if 'sign' in e:
        x,ww,y,hh=e['sign']; g.rectangle([x0+x*S,gy-y*S-hh*S,x0+(x+ww)*S,gy-y*S],fill=SIGN,outline=(120,90,0))
        g.text((x0+(x+ww/2)*S,gy-y*S-hh*S/2),e.get('signtxt','Schild'),fill=(80,50,0),font=F(10,True),anchor='mm')
    g.text((Wp/2,Hp-10),'Ansicht Strassenseite (Skizze)',fill=(255,255,255),font=F(10,True),anchor='mm')
    return im
def build(d,out):
    p=draw_plan(d); e=draw_elev(d)
    head=70; legw=0
    Wt=max(p.width,e.width)+250; Ht=head+p.height+e.height+30
    im=Image.new('RGB',(Wt,Ht),(250,250,248)); g=ImageDraw.Draw(im)
    g.text((20,12),f"Bau-Blatt {d['n']} – {d['title']}",fill=(20,20,20),font=F(20,True))
    g.text((20,42),d['sub'],fill=(80,80,80),font=F(12))
    im.paste(p,(20,head)); im.paste(e,(20,head+p.height+15))
    lx=p.width+40; ly=head
    items=[(WALL,'Wand (1 Vollblock)'),(ROOM,'Raum innen'),(DOOR,'Tür 1x2'),(GATE,'Tor / Rolltor'),(WIN,'Fenster 1x1'),(SIGN,'Schild / Billboard'),(LAMP,'Lampe (je Raum)'),(EX,'Außenfläche / Ausstattung')]
    g.text((lx,ly),'Legende',fill=(20,20,20),font=F(13,True))
    for i,(c,t) in enumerate(items):
        g.rectangle([lx,ly+26+i*24,lx+16,ly+42+i*24],fill=c,outline=(60,60,60)); g.text((lx+24,ly+34+i*24),t,fill=(30,30,30),font=F(11),anchor='lm')
    g.text((lx,ly+240),'Raster: 1 Feld = 1 m,\nstarke Linie = 5 m',fill=(60,60,60),font=F(11))
    g.text((lx,ly+290),'Planer-Skizze, schematisch.\nMaße [Plan], Lage der\nRäume ist ein Vorschlag\n(Variante V1).',fill=(120,50,50),font=F(11))
    im.save(out)
