# Automatische Gliederung aus den Zeilendaten (rows.py) -> Volumes/Feats/Zonen/Equip im v3-Stil
import random, math
from rows3 import V
def prs(lst):
    o=[]
    for s in lst:
        n,a=s.split(':'); o.append((n,float(a)))
    return o
def assign(rooms,vols,key):
    """verteilt Raumliste (name:fläche) auf Volumes (Fläche), jedes bekommt >=1 Raum"""
    rs=sorted(prs(rooms),key=lambda r:-r[1]); used=[0.0]*len(vols); out=[[] for _ in vols]
    cap=[v['w']*v['h'] for v in vols]
    for n,a in rs:
        i=max(range(len(vols)),key=lambda j:cap[j]-used[j]); out[i].append((n,a)); used[i]+=a
    for i,l in enumerate(out):
        if not l: out[i]=[('Nebenraum',cap[i])]
    return [[f"{n}:{a:g}" for n,a in l] for l in out]
def objfeat(lab,x,y,w,h):
    l=lab.lower()
    d=min(w,h)
    if 'kühlturm' in l: return [('cyl',x,y,w,h,lab,24,'cool')]
    if 'faulturm' in l: return [('cyl',x,y,w,h,lab,12,'silo')]
    if 'rundbecken' in l: return [('cyl',x,y,w,h,lab,3,'open')]
    if 'silo' in l and w>=8: 
        out=[];n=max(1,int(w//5)); 
        for i in range(n): out.append(('cyl',x+i*5,y,4,4,'Silo',16,'silo'))
        if h>=9: 
            for i in range(n): out.append(('cyl',x+i*5,y+5,4,4,'Silo',16,'silo'))
        return out
    if 'silo' in l: return [('cyl',x,y,w,h,lab,15,'silo')]
    if 'tanklager' in l:
        out=[];n=max(1,int(w//4))
        for i in range(n): out.append(('cyl',x+i*4,y+1,3.4,3.4,'Tank',6,'tank'))
        return out+[('equip',x,y,w,h,'Tanklager',0)]
    if any(k in l for k in('becken','teich','wasserbahn')): return [('pool',x,y,w,h,lab)]
    if 'spielfeld' in l: return [('pitch',x,y,w,h,'Spielfeld')]
    if 'graspiste' in l: return [('pitch',x,y,w,h,'Graspiste')]
    if any(k in l for k in('bahnsteig','haltepunkt')): return [('rail',x,y,w,h,lab)]
    if 'riesenrad' in l: return [('ring',x,y,w,h,lab,18)]
    if any(k in l for k in('sendemast',)): return [('lat',x,y,w,h,lab,30)]
    if any(k in l for k in('rutschenturm',)): return [('lat',x,y,w,h,lab,12)]
    if any(k in l for k in('karussell',)): return [('cyl',x,y,w,h,lab,5,'open')]
    if 'schüssel' in l: return [('box',x,y,w,h,lab,2.5,(220,220,225))]
    if 'trafo' in l: return [('box',x+i*3,y,2.4,h,'Trafo',2.6,(150,160,170)) for i in range(max(1,int(w//3)))]
    if 'rohrbrücke' in l: return [('box',x,y,w,h,lab,3.5,(120,130,140))]
    if any(k in l for k in('waage','schleuse','gaskäfig','feuerstelle','steg','tankstelle','haufen','rampe','heli','bahnsteigdach','wall','schieß')): return [('box',x,y,w,h,lab,1.2 if 'waage' in l or 'steg' in l or 'feuerstelle' in l else 2.4,(170,170,176))]
    return [('box',x,y,w,h,lab,2.2,(176,176,182))]
def auto(b,lotmargin=3):
    n=b['n']; rng=random.Random(sum(ord(c) for c in n)*31+7)
    w,h=b['fp']; fl=b['fl']
    roof=b.get('roof','gable'); fh=b.get('fh',4); ke=b['ke']; gates=b.get('gates',0)
    form=rng.choice(['L','T','U','Z']) if w>=12 and h>=8 else rng.choice(['L','Z'])
    vols=[];feats=[];doors=[]
    big=fl>=2 or w*h>=150
    rh=lambda sp:max(1.2,min(4.5,sp*0.35))
    mw=max(4,int(w*0.6)); wl=w-mw
    flw=max(1,fl-1) if fl>1 else 1
    rf=lambda d:{'gable':'gable','flat':'flat','shed':'shed'}.get(d,'gable')
    # Hauptkörper
    if form in('L','Z') :
        a=dict(x=0,y=0,w=mw,h=h,fl=fl,fh=fh,roof=rf(roof),rh=rh(min(mw,h)) if roof=='gable' else 0,ax='x' if mw>=h else 'y',name='Hauptbau')
        off=rng.choice([2,3,4]) if h>8 else 2
        bw_=dict(x=mw,y=min(off,h//3),w=wl,h=h-min(off,h//3)+(1 if form=='Z' else 0),fl=flw,fh=fh,roof='gable' if roof!='flat' else 'flat',rh=rh(wl) if roof!='flat' else 0,ax='y',name='Seitenflügel')
        vols=[a,bw_]
    elif form=='T':
        cw=max(4,int(w*0.34)); lx=(w-cw)//2
        a=dict(x=0,y=int(h*0.35),w=w,h=h-int(h*0.35),fl=flw,fh=fh,roof=rf(roof),rh=rh(h*0.65) if roof=='gable' else 0,ax='x',name='Querbau')
        bb=dict(x=lx,y=0,w=cw,h=h,fl=fl,fh=fh,roof='gable' if roof!='flat' else 'flat',rh=rh(cw) if roof!='flat' else 0,ax='y',name='Mittelbau')
        vols=[a,bb]
    else: # U
        ww=max(3,int(w*0.28)); 
        mid=dict(x=ww,y=0,w=w-2*ww,h=max(5,h//2),fl=fl,fh=fh,roof=rf(roof),rh=rh(w-2*ww) if roof=='gable' else 0,ax='x',name='Mittelbau')
        l=dict(x=0,y=0,w=ww,h=h,fl=max(1,fl-1) if fl>1 else 1,fh=fh,roof='hip' if roof!='flat' else 'flat',rh=rh(ww)*0.8 if roof!='flat' else 0,name='Westflügel')
        r=dict(x=w-ww,y=0,w=ww,h=h-rng.choice([0,2,3]),fl=fl,fh=fh,roof='gable' if roof!='flat' else 'flat',rh=rh(ww) if roof!='flat' else 0,ax='y',name='Ostflügel')
        vols=[mid,l,r]
    # Spezial: kleine Gebäude bekommen Anbau
    if len(vols)==1: vols.append(dict(x=w,y=1,w=3,h=max(3,h-2),fl=1,fh=3,roof='shed',rh=1,ax='y',name='Anbau'))
    # Turm für Öffentliche
    pub=any(k in b['title'].lower() for k in('kirche','schule','amt','rathaus','landrats','gericht','kreis','post','bahnhof','feuerwehr','verwaltung'))
    if pub or (w>=18 and rng.random()<0.45):
        v0=vols[0]; vols.append(dict(x=v0['x']+1,y=v0['y']-3 if v0['y']>=3 else v0['y'],w=3,h=3,fl=fl+1,fh=fh,roof='pyr',rh=3,name='Turm'))
    # Windfang/Vorbau
    fr=max(v['y']+v['h'] for v in vols)
    mv=max(vols,key=lambda v:(v['y']+v['h'],v['w']))
    vx=mv['x']+max(1,mv['w']//2-2)
    vols.append(dict(x=vx,y=mv['y']+mv['h'],w=4,h=2,fl=1,fh=3.4,roof='flat',rh=0,nowin=True,name='Windfang'))
    doors.append(('S',vx+1,mv['y']+mv['h']+1,2,'glass' if rng.random()<0.6 else 'door'))
    # Tore
    if gates:
        hv=max([v for v in vols if v['name']!='Windfang'],key=lambda v:v['w']*v['h'])
        gw=4; gap=(hv['w']-gates*gw)/(gates+1)
        for i in range(gates):
            gx=hv['x']+int(gap*(i+1)+gw*i); doors.append(('S',gx,hv['y']+hv['h']-1,gw,'gate'))
    # Räume zuordnen
    main=[v for v in vols if v['name']!='Windfang' and v['name']!='Turm']
    ras=assign(b['eg'],main,'eg')
    for v,r in zip(main,ras): v['r']=r
    tw=[v for v in vols if v['name']=='Turm']
    for v in tw: v['r']=['Treppenturm:12']
    for v in vols:
        if v['name']=='Windfang': v['r']=['Windfang:8']
    up=[v for v in main if v['fl']>=2]
    if up:
        og=assign(b['og'],up,'og')
        for v,o in zip(up,og): v['o']=o
    if ke:
        kv=sorted(main,key=lambda v:-v['w']*v['h'])[:2 if len(main)>2 else 1]
        kk=assign(b['ke_'],kv,'ke')
        for v,k in zip(kv,kk): v['ke']=True; v['k']=k
    mv['sign']=True
    # Anbauten-Features
    if roof!='flat' and fl>=2:
        v0=[v for v in vols if v.get('ax')=='x' and v['roof']=='gable']
        if v0:
            v=v0[0]; 
            for k_,dx in enumerate((2,max(4,v['w']-4))): 
                if dx+2<=v['w']: feats.append(('dormer',v['x']+dx,0,2,vols.index(v),v.get('zh',0)+v['fl']*v['fh']+0.8))
    # Vordach vor dem Eingang
    feats.append(('canopy',vx-1,mv['y']+mv['h']+2,6,2,3.0,'Eingang'))
    feats.append(('chimney',vols[0]['x']+2,vols[0]['y']+1,vols[0]['fl']*fh+0.5,3))
    if len(vols)>=2 and rng.random()<0.7 and vols[0]['h']>=6: feats.append(('erker',vols[0]['x']+vols[0]['w'],vols[0]['y']+2,3,1,'E',[0,1] if fl>1 else [0]))
    # Technikaufbauten bei flachen Dächern
    for v in vols:
        if v['roof']=='flat' and v['w']>=8 and v['h']>=6: feats.append(('roofbox',v['x']+2,v['y']+2,3,3,v['fl']*v['fh'],1.4)); break
    # Extras
    bw=max(v['x']+v['w'] for v in vols); bh=max(v['y']+v['h'] for v in vols)
    lw,lh=b['lot']; lot=[lw,lh]
    ex=sorted(b.get('extras',[]),key=lambda e:-int(e[1])*int(e[2]))
    cx=bw+3; cy=0; shelf_h=0; x0=cx
    cluster=[]
    exx=[]
    for e in ex:
        if str(e[0]).startswith('Mobilheim'): exx+= [(e[0]+' %d'%i,e[1],e[2],e[3]) for i in range(1,5)]
        else: exx.append(e)
    ex=exx
    for lab,ew,eh,t in ex:
        ew=int(ew); eh=int(eh)
        if cx+ew>lw-7 and cx>x0: cx=x0; cy+=shelf_h+2; shelf_h=0
        if cy+eh>max(h,lh-8) and False: pass
        if t=='bld':
            fl_e=2 if ew*eh>120 and rng.random()<0.4 else 1
            rf_e=rng.choice(['gable','gable','shed','hip','saw'] if ew*eh>150 else ['gable','shed','hip'])
            mob=lab.startswith('Mobilheim')
            v=dict(x=cx,y=cy,w=ew,h=eh,fl=fl_e,fh=4.5 if ew*eh>100 else 3.6,roof=rf_e,rh=min(3,max(1.2,min(ew,eh)*0.25)),ax='x' if ew>=eh else 'y',r=[f"{lab.split(' ')[0]}:{ew*eh}"],name=lab[:16])
            if rf_e=='saw': v['roof']='saw'; v['rh']=1.5
            if mob: v.update(fh=2.8,roof='gable',rh=1.0,ax='x' if ew>=eh else 'y',fl=1)
            if any(k in lab.lower() for k in('förderturm',)): v.update(fl=4,fh=5,roof='pyr',rh=3)
            vols.append(v)
            if ew>=6: doors.append(('S',cx+ew//2-1,cy+eh-1,3 if ew>=8 else 2,'gate' if ew*eh>=100 and fl_e==1 else 'door'))
        else:
            feats.extend(objfeat(lab,cx,cy,ew,eh))
        cluster.append((cx,cy,ew,eh)); cx+=ew+2; shelf_h=max(shelf_h,eh)
    # Zonen
    S=b['ground'].get('S'); E=b['ground'].get('E')
    zones=[]
    kS=S[0] if S else 'gravel'; kE=E[0] if E else 'gravel'
    if cluster:
        xs=min(c[0] for c in cluster)-1; ys=min(c[1] for c in cluster)-1; xe=max(c[0]+c[2] for c in cluster)+1; ye=max(c[1]+c[3] for c in cluster)+3
        zones.append((kE if kE!='pave' else 'gravel',xs,ys,xe-xs,ye-ys))
    zones.append((kS if kS!='gravel' else 'gravel',-2,bh-2,min(14,bw+4),6))
    zones.append(('pave' if b['fl']>=1 and kS!='asphalt' else 'asphalt',vx-1,mv['y']+mv['h'],6,5))
    zones.append(('gravel',-3,0,3,bh))
    bw=max(v['x']+v['w'] for v in vols); bh=max(v['y']+v['h'] for v in vols)+2
    b2=dict(b); b2['vols']=vols; b2['feats']=feats; b2['doors']=doors; b2['zones']=zones
    b2['lot']=(max(lw,bw+9),max(lh,bh+12))
    b2['extras']=[]
    return b2
