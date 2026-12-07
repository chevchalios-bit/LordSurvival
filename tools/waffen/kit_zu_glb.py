"""Allgemeiner Umwandler: Lords 7DtD-Waffen-Kit -> game/assets/waffen/<key>/ (siehe game/assets/waffen/LIESMICH.md).
Aufruf: python3 -I kit_zu_glb.py <konfig.json> <Kit-Wurzel (Kopie von I:\\7 Days Mods)> <Zielordner>
Konfig: siehe tools/waffen/konfig/*.json. Godot-Raum: Meter, Y oben, Lauf -Z, rechts +X."""
import fnmatch,sys, os, io, json, math, numpy as np
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from kit_lesen import obj_lesen, obj_zu_godot, unity_zu_godot, quat_unity_zu_godot, entdoppeln
from glb_schreiben import GLB
from PIL import Image
import xml.etree.ElementTree as ET

K=json.load(open(sys.argv[1])); WURZEL=sys.argv[2]; ZIEL=sys.argv[3]; os.makedirs(ZIEL,exist_ok=True)
KIT=os.path.join(WURZEL,K['kit']); key=K['key']
P=lambda *a: os.path.join(KIT,*a)
G=lambda p: [round(float(x),5) for x in obj_zu_godot(p)]          # Kit-/Unity-Handle-Punkt (OBJ-Konvention der refs = Unity) -> Godot
U=lambda p: [round(float(x),5) for x in unity_zu_godot(p)]
pj=json.load(open(P(K['parts_json']))); parts=pj['parts'] if 'parts' in pj else pj
parts=list(parts)+K.get('zusatz_teile',[])   # Teile, die im Kit liegen, aber nicht in parts.json stehen
TEILDIR=P(K['parts_dir'])

# ---------- Teile laden
teile=[]
for p in parts:
    if p['file'] in K.get('weglassen',[]): continue
    pos,nrm,uv=obj_lesen(os.path.join(TEILDIR,p['file']))
    teile.append(dict(datei=p['file'],gruppe=p['node'],mat=p['material'],pos=obj_zu_godot(pos),nrm=obj_zu_godot(nrm),uv=uv))
# Gruppe -> Knoten im GLB. K['knoten']: {gruppe: [name, eltern, rolle]}; nicht genannte Gruppen haengen an Rahmen
kn=K['knoten']
# 'verschieben' {Knotenname: [dx,dy,dz] Godot-Meter vor Skala}: Requisiten, die im Prefab an der Hand haengen (z. B. Ladestreifen im Schaft versteckt), an ihren Platz an der Waffe legen
for t in teile:
    d=K.get('verschieben',{}).get(kn.get(t['gruppe'],[None])[0])
    if d: t['pos']=t['pos']+np.array(d,dtype=t['pos'].dtype)

# ---------- Materialien (Lords Texturen: _D sRGB-Diffus, _SG Glanzfarbe linear + Glaette, _N OpenGL, _E Leuchten)
TEX=P(K['tex_dir'])
def lin(c): return np.where(c<=0.04045,c/12.92,((c+0.055)/1.055)**2.4)
def srgb(c): c=np.clip(c,0,1); return np.where(c<=0.0031308,c*12.92,1.055*c**(1/2.4)-0.055)
def hell(c): return np.sqrt(0.299*c[...,0]**2+0.587*c[...,1]**2+0.114*c[...,2]**2)
packmat={m['name']:m for m in (json.load(open(P(K['pack_json'])))['materials'] if K.get('pack_json') else [])}
packmat.update(K.get('materialwerte',{}))   # Ersatz/Ergaenzung ohne pack.json: {mat:{kind,color,emit,metal,gloss}}
MAXT=K.get('max_textur',2048)
BILDFORMAT=K.get('bildformat','png')   # webp = VERLUSTFREI (Lord 6.12.: keine Qualitaetsverluste), Godot liest EXT_texture_webp
WEBP_ARGS={'lossless':True,'quality':100,'method':4,'exact':True}
def lade(name,mode,groesse=None,grenze=None):
    f=os.path.join(TEX,name)
    if not os.path.exists(f): return None
    im=Image.open(f).convert(mode)
    s=groesse or im.size; gz=grenze or MAXT
    if max(s)>gz: s=(gz,gz)
    return im.resize(s,Image.LANCZOS) if im.size!=s else im
BLANK_STANDARD={'*Ammo*':'blank','*Rnd*':'blank','*Bullet*':'blank','*Brass*':'blank','*Casing*':'blank'}   # Messing/Patronen behalten Farbe
def konvertiere(D,SG,N,E,basis_name,unter,pm={}):
    """Spec/Gloss (Lord) -> Metall/Rau (KHR). Schreibt <basis>_albedo/orm/normal_gl/emission.png nach ZIEL/unter."""
    os.makedirs(os.path.join(ZIEL,unter),exist_ok=True)
    d=np.asarray(D,dtype=np.float32)/255; alpha=d[...,3]
    if SG is not None:
        sg=np.asarray(SG,dtype=np.float32)/255; sp=sg[...,:3]; gloss=sg[...,3]
        dl=lin(d[...,:3]); pd,ps=hell(dl),hell(sp); oms=1-sp.max(-1); a=0.04; b=pd*oms/(1-a)+ps-2*a; c=a-ps
        met=np.where(ps<a,0.0,np.clip((-b+np.sqrt(np.maximum(b*b-4*a*c,0)))/(2*a),0,1))
        bcD=dl*(oms/(1-a)/np.maximum(1-met,1e-4))[...,None]; bcS=(sp-a*(1-met)[...,None])/np.maximum(met,1e-4)[...,None]
        basis=srgb(bcD+(bcS-bcD)*(met*met)[...,None])
        # TA-Regel 6.12. (Optik-Thread): Metall nur auf Metallteilen, Rauheit aus Gloss mit 1-gloss^0,8, Untergrenzen je Werkstoff,
        # Nichtmetall: Albedo = reine Diffuse (keine Spec-Farbe einmischen -> kein rosa Lack), Specular bleibt 0,5.
        rau=1-np.power(np.clip(gloss,0,1),0.8)
        # 'oberflaeche' in der Konfig: {Muster: metall|blank|holz|kunststoff|gummi|stoff}, fnmatch auf den Materialnamen, erstes Muster gewinnt.
        # Noetig, weil die Spec-Karten der Kits Metall und Kunststoff nicht sauber trennen (z. B. Mossberg-Polymerschaft mit heller Spec).
        _mn=basis_name[len(key)+1:] if basis_name.startswith(key+'_') else basis_name
        art_o=next((v for m_,v in list(K.get('oberflaeche',{}).items())+list(BLANK_STANDARD.items()) if fnmatch.fnmatchcase(_mn,m_)),None)
        # Holz/Lack erkennen: Diffuse farbig (braun/roetlich), Spec grau -> Nichtmetall. Bei diesen Kits ist die Spec auf Metall
        # eine (graue oder farbige) Kopie der Diffuse; auf Holz bleibt sie grau. Kunststoff/Gummi je Material per 'oberflaeche' setzen.
        dd=d[...,:3]; sat_d=dd.max(-1)-dd.min(-1); sat_s=sp.max(-1)-sp.min(-1)
        holz=(sat_d>0.025)&(dd[...,0]>dd[...,2]*1.35)&(sat_s<0.015)
        ist_met=((met>=0.5)&~holz) if art_o is None else np.full(met.shape,art_o in ('metall','blank'))
        # 'blau_ist_stahl' [Muster]: bruenierte Teile, die in Lords Textur blau gemalt sind, aber dunkle Spec haben (sonst Nichtmetall
        # mit blauer Albedo), als Stahl behandeln -> neutral nach Stahlregel (Bild-QS 6.12.: Hebel blaeulich).
        ist_met0=ist_met
        if art_o is None and any(fnmatch.fnmatchcase(_mn,m_) for m_ in K.get('blau_ist_stahl',[])):
            ist_met=ist_met|((dd[...,2]>dd[...,0]*1.25)&~holz)
        blank=(art_o=='blank')
        # QS 6.12. 19:28: bruenierter/phosphatierter Stahl dunkel und neutral (sRGB ~45-60, +-8 %), kein Chrom (Rauheit >=0,45).
        # 'blank' (Messing, Patronen, Lords Lackier-Varianten Chrom/Gold) behaelt Farbe, Rauheit >=0,28.
        rau_min_met=0.28 if blank else K.get('stahl_rau_min',0.55)
        rau_min_nm={'gummi':0.8,'stoff':0.85,'holz':0.55,'kunststoff':0.5}.get(art_o,0.55)
        # 'messing_aus_spec' [Muster]: in Mischtexturen (Stahl + Messing in einem Material, z. B. Winchester 1867) Messing je Pixel
        # an der gelben Spec-Farbe erkennen; diese Pixel behalten Farbe wie 'blank' und werden nicht zu Stahl neutralisiert.
        mess=np.zeros(ist_met.shape,bool)
        if any(fnmatch.fnmatchcase(_mn,m_) for m_ in K.get('messing_aus_spec',[])):
            mess=ist_met&(sat_s>0.15)&(sp[...,0]>sp[...,2]*1.6)
        rau=np.where(ist_met,np.maximum(rau,np.where(mess,0.28,rau_min_met)),np.maximum(rau,rau_min_nm))
        met=np.where(ist_met,np.clip(met,0.75,0.9),0.0)
        stahl=ist_met&~mess
        if not blank and stahl.any():
            bl=lin(np.clip(basis,0,1)); grau=(0.2126*bl[...,0]+0.7152*bl[...,1]+0.0722*bl[...,2])
            ziel=float(lin(np.float32(K.get('stahl_helligkeit',90)/255))); ist=float(grau[stahl&ist_met0].mean() if (stahl&ist_met0).any() else grau[stahl].mean())
            f=min(1.0,ziel/max(ist,1e-6)); basis=np.where(stahl[...,None],srgb((grau*f)[...,None].repeat(3,-1)),basis)
        basis=np.where(ist_met[...,None],basis,d[...,:3])
    else:
        basis=d[...,:3]; met=np.full(alpha.shape,pm.get('metal',0.0)); rau=np.full(alpha.shape,1-pm.get('gloss',0.5))
    out={}
    def speichern(arr,suffix):
        fn=os.path.join(unter,f'{basis_name}_{suffix}.{BILDFORMAT}') if unter else f'{basis_name}_{suffix}.{BILDFORMAT}'
        im=Image.fromarray((np.clip(arr,0,1)*255+0.5).astype(np.uint8))
        if BILDFORMAT=='webp': im.save(os.path.join(ZIEL,fn),**WEBP_ARGS)
        else: im.save(os.path.join(ZIEL,fn))
        out[suffix]=fn
    mit_alpha=bool(alpha.min()<0.98)
    speichern(np.dstack([basis,alpha]) if mit_alpha else basis,'albedo')
    speichern(np.stack([np.ones_like(rau),rau,met],-1),'orm')
    if N is not None: speichern(np.asarray(N,dtype=np.float32)/255,'normal_gl')
    if E is not None: speichern(np.asarray(E,dtype=np.float32)/255,'emission')
    return {'dateien':out,'mit_alpha':mit_alpha}
def konvertiere_pbr(name,basis_name,grenze):
    """Fertige Metall/Rau-Texturen (z. B. Substance-Export <mat>_Base_color/_Metallic/_Roughness/_Mixed_AO/_Normal_OpenGL/_Emissive/_Opacity).
    Keine Umrechnung, nur Packen: ORM = (AO, Rauheit, Metall). Originalaufloesung (Lord 6.12.)."""
    f=lambda art: K['pbr_tex'].format(m=name,k=art)
    D=lade(f('Base_color'),'RGBA',grenze=grenze); s=D.size
    d=np.asarray(D,dtype=np.float32)/255
    op=lade(f('Opacity'),'L',s); alpha=np.asarray(op,dtype=np.float32)/255 if op is not None else d[...,3]
    gr=lambda art,default: (np.asarray(x,dtype=np.float32)/255 if (x:=lade(f(art),'L',s)) is not None else np.full(alpha.shape,default))
    met,rau,ao=gr('Metallic',0.0),gr('Roughness',0.5),gr('Mixed_AO',1.0)
    N=lade(f('Normal_OpenGL'),'RGB',s); E=lade(f('Emissive'),'RGB',s)
    out={}
    def speichern(arr,suffix):
        fn=f'{basis_name}_{suffix}.{BILDFORMAT}'; im=Image.fromarray((np.clip(arr,0,1)*255+0.5).astype(np.uint8))
        if BILDFORMAT=='webp': im.save(os.path.join(ZIEL,fn),**WEBP_ARGS)
        else: im.save(os.path.join(ZIEL,fn))
        out[suffix]=fn
    mit_alpha=bool(alpha.min()<0.98)
    speichern(np.dstack([d[...,:3],alpha]) if mit_alpha else d[...,:3],'albedo')
    speichern(np.stack([ao,rau,met],-1),'orm')
    if N is not None: speichern(np.asarray(N,dtype=np.float32)/255,'normal_gl')
    if E is not None and np.asarray(E).max()>3: speichern(np.asarray(E,dtype=np.float32)/255,'emission')
    return {'dateien':out,'mit_alpha':mit_alpha}
g=GLB(); matidx={}; texliste=[]
def material(name):
    if name in matidx: return matidx[name]
    pm=packmat.get(name,{}); art=K.get('materialart',{}).get(name,pm.get('kind','metal'))
    D=lade(name+'_D.png','RGBA',grenze=MAXT if name in KOERPER_MATS else K.get('max_textur_anbau',MAXT))
    E_ret=None
    if art=='dot' and D is not None and max(D.size)<=8: D=None   # 4x4-Farbflaeche aus dem Bundle -> flacher Leuchtpunkt (Farbe aus materialwerte.emit)
    if D is None and art=='cutout':   # Absehen (z. B. RET_Dot.png ohne _D): Bild = Farbe+Alpha und Leuchten
        D=lade(name+'.png','RGBA')
        if D is not None: E_ret=Image.fromarray((np.asarray(D,dtype=np.float32)[...,:3]*(np.asarray(D,dtype=np.float32)[...,3:]/255)).astype(np.uint8))
    if art!='glass' and K.get('pbr_tex') and os.path.exists(os.path.join(TEX,K['pbr_tex'].format(m=name,k='Base_color'))):
        t=konvertiere_pbr(name,f'{key}_{name}',MAXT if name in KOERPER_MATS else K.get('max_textur_anbau',MAXT)); D=True
    elif D is not None: t=None
    if art=='glass' or D is None and art in ('glass','dot'):
        c=pm.get('color',[0.35,0.45,0.45,0.16]); e=pm.get('emit',[0,0,0])
        m={"name":name,"pbrMetallicRoughness":{"baseColorFactor":c if art=='glass' else [0,0,0,1],"metallicFactor":0.0,"roughnessFactor":0.05}}
        if art=='glass': m["alphaMode"]="BLEND"
        if any(e): m["emissiveFactor"]=[min(1,x) for x in e]
        g.j["materials"].append(m); matidx[name]=len(g.j["materials"])-1; return matidx[name]
    if D is None:   # Unity-_Color ist sRGB, glTF-Faktor linear (QS 6.12.: Glock-Magazin/Schlitten zu hell)
        c=pm.get('color',[0.3,0.3,0.3,1]); c=[float(lin(np.float32(x))) for x in c[:3]]+list(c[3:]); m={"name":name,"pbrMetallicRoughness":{"baseColorFactor":c,"metallicFactor":pm.get('metal',0.5),"roughnessFactor":1-pm.get('gloss',0.5)}}
        g.j["materials"].append(m); matidx[name]=len(g.j["materials"])-1; return matidx[name]
    if t is None: t=konvertiere(D,lade(name+'_SG.png','RGBA',D.size),lade(name+'_N.png','RGB',D.size),lade(name+'_E.png','RGB',D.size) or E_ret,f'{key}_{name}','',pm)
    mit_alpha=t['mit_alpha']
    for fn in t['dateien'].values(): texliste.append(fn)
    alb=g.bild_extern(t['dateien']['albedo']); orm=g.bild_extern(t['dateien']['orm'])
    m={"name":name,"pbrMetallicRoughness":{"baseColorTexture":{"index":alb},"metallicRoughnessTexture":{"index":orm},"metallicFactor":1.0,"roughnessFactor":1.0},"occlusionTexture":{"index":orm}}
    if 'normal_gl' in t['dateien']: m["normalTexture"]={"index":g.bild_extern(t['dateien']['normal_gl'])}
    if 'emission' in t['dateien']: m["emissiveTexture"]={"index":g.bild_extern(t['dateien']['emission'])}; m["emissiveFactor"]=K.get('emission_faktor',{}).get(name,[1,1,1])   # Bild-QS 6.12.: Leuchtpunkte am Tag nicht gluehen lassen
    if mit_alpha: m["alphaMode"]="BLEND" if K.get('materialart',{}).get(name)!='cutout' and art!='cutout' else "MASK"
    if 'emissiveTexture' not in m and any(pm.get('emit',[0])): m["emissiveFactor"]=[min(1,x) for x in pm['emit']]
    g.j["materials"].append(m); matidx[name]=len(g.j["materials"])-1; return matidx[name]

# ---------- Drehpunkte je Knoten (Godot): aus Konfig (Unity-Punkt) oder Regel nach Rolle aus der Geometrie
def geo(gruppen):
    v=[t['pos'] for t in teile if t['gruppe'] in gruppen]; return np.vstack(v) if v else None
dreh={}
_nichtstd={n for n,a in K.get('anbau',{}).items() if not a.get('standard')}
KOERPER_MATS={t['mat'] for t in teile if kn.get(t['gruppe'],[None])[0] not in _nichtstd}
for gname,(name,eltern,rolle) in kn.items():
    if 'drehpunkt' in K and name in K['drehpunkt']: dreh[name]=U(K['drehpunkt'][name]); continue
    v=geo([gr for gr,(n2,_,_) in kn.items() if n2==name])
    if v is None or rolle in ('rahmen','anbau'): dreh[name]=[0.0,0.0,0.0]; continue
    lo,hi=v.min(0),v.max(0); mid=(lo+hi)/2
    if rolle=='abzug': dreh[name]=[0.0,round(float(hi[1]),5),round(float(mid[2]),5)]
    elif rolle=='hahn': dreh[name]=[0.0,round(float(lo[1])+0.003,5),round(float(mid[2]),5)]
    elif rolle=='magazin': dreh[name]=[round(float(mid[0]),5),round(float(hi[1]),5),round(float(mid[2]),5)]
    else: dreh[name]=[round(float(mid[0]),5),round(float(mid[1]),5),round(float(mid[2]),5)]
# Weltposition eines Knotens (Eltern-Drehpunkte sind absolut gespeichert -> lokale Translation = eigener - Eltern)
namen={n:(e,r) for _,(n,e,r) in kn.items()}

# ---------- GLB-Knotenbaum
wurzel=g.knoten(K['name_knoten'],extras={'quelle':K['quelle'],'einheit':'Meter','vorwaerts':'-Z'})
idx={}; dreiecke={}
def karten_verkleinern(P,groesse):
    """QS 6.12.: Leuchtkarten (Glow-Quads aus Unity, dort additiv) ragen weit ueber Kimme/Korn hinaus.
    Jede zusammenhaengende Flaeche um ihre Mitte auf hoechstens <groesse> m verkleinern (Leuchtpunkt bleibt)."""
    P=P.copy(); n=len(P)//3; key_=[tuple(np.round(v,6)) for v in P]; eltern=list(range(n))
    def f(i):
        while eltern[i]!=i: eltern[i]=eltern[eltern[i]]; i=eltern[i]
        return i
    erst={}
    for i,k_ in enumerate(key_):
        t=i//3
        if k_ in erst: eltern[f(t)]=f(erst[k_])
        else: erst[k_]=t
    gruppen={}
    for t in range(n): gruppen.setdefault(f(t),[]).append(t)
    for ts in gruppen.values():
        idx_=np.array([3*t+j for t in ts for j in range(3)]); v=P[idx_]; m=(v.min(0)+v.max(0))/2; ausd=(v.max(0)-v.min(0)).max()
        if ausd>groesse: P[idx_]=m+(v-m)*(groesse/ausd)
    return P
def bau(name):
    if name in idx: return idx[name]
    e,rolle=namen[name]; ei=wurzel if e is None else bau(e)
    ep=np.zeros(3) if e is None else np.array(dreh[e])
    ts=[t for t in teile if kn.get(t['gruppe'],[None])[0]==name]
    mesh=None
    if ts:
        prims=[]
        for mname in sorted(set(t['mat'] for t in ts)):
            tt=[t for t in ts if t['mat']==mname]
            Pp=np.vstack([t['pos'] for t in tt])-np.array(dreh[name]); Nn=np.vstack([t['nrm'] for t in tt]); Uv=np.vstack([t['uv'] for t in tt])
            if mname in K.get('leuchtkarten_verkleinern',{}): Pp=karten_verkleinern(Pp,K['leuchtkarten_verkleinern'][mname])
            p,n,u,i=entdoppeln(Pp,Nn,Uv); u=u.copy(); u[:,1]=1-u[:,1]
            dreiecke[name]=dreiecke.get(name,0)+len(Pp)//3
            prims.append({"attributes":{"POSITION":g.accessor(p,"VEC3",target=34962,minmax=True),"NORMAL":g.accessor(n,"VEC3",target=34962),"TEXCOORD_0":g.accessor(u,"VEC2",target=34962)},
                          "indices":g.accessor(i,"SCALAR",5125,target=34963),"material":material(mname)})
        g.j["meshes"].append({"name":name,"primitives":prims}); mesh=len(g.j["meshes"])-1
    ex={'rolle':rolle}
    an=K.get('anbau',{}).get(name)
    if an: ex.update({'steckplatz':an['platz'],'standard':an.get('standard',False)})
    if an and an.get('gesperrt'): ex.update(gesperrt=an['gesperrt'],qs_gesperrt=True)   # QS: Teil bleibt (Lord: alle Anbauteile), aber Ersatz noetig
    idx[name]=g.knoten(name,t=np.array(dreh[name])-ep,mesh=mesh,eltern=ei,extras=ex); return idx[name]
for n in namen: bau(n)

# ---------- Marker
rahmen=geo([gr for gr,(n,_,r) in kn.items() if r=='rahmen'])
mk={}
for n,p in K.get('marker_unity',{}).items(): mk[n]=U(p)
for n,p in K.get('marker_waffenraum',{}).items(): mk[n]=[round(p[0],5),round(p[1],5),round(-p[2],5)]
trig=np.array(mk.get('Abzug',dreh.get('Abzugteil',[0,0,0])))
if 'Hand_R' not in mk:
    sel=rahmen[(rahmen[:,1]<trig[1])&(rahmen[:,2]>trig[2]+0.015)&(rahmen[:,2]<trig[2]+0.09)]; c=sel.mean(0); mk['Hand_R']=[round(float(c[0]),5),round(float(c[1]),5),round(float(c[2]),5)]
if 'Hand_L' not in mk:
    if K['kategorie']=='Pistole': h=mk['Hand_R']; mk['Hand_L']=[round(h[0]-0.028,5),round(h[1]-0.008,5),round(h[2]-0.012,5)]
    else:
        z0,z1=K.get('handschutz_z',[-0.30,-0.15]); sel=rahmen[(rahmen[:,2]>trig[2]+z0)&(rahmen[:,2]<trig[2]+z1)]
        mk['Hand_L']=[0.0,round(float(sel[:,1].min()),5),round(float(sel[:,2].mean()),5)]
magn=[n for n,(e,r) in namen.items() if r=='magazin']
if 'Hand_L_Magazin' not in mk and magn:
    v=geo([gr for gr,(n,e,_) in kn.items() if n==magn[0] or e==magn[0]]); mk['Hand_L_Magazin']=[round(float(v[:,0].mean()),5),round(float(v[:,1].min()),5),round(float(v[:,2].mean()),5)]
if 'Auswurf' not in mk:
    vn=[n for n,(e,r) in namen.items() if r in ('schlitten','verschluss')]
    v=geo([gr for gr,(n,_,_) in kn.items() if n==vn[0]]) if vn else rahmen
    mk['Auswurf']=[round(float(v[:,0].max()),5),round(float(v[:,1].mean()),5),round(float(v[:,2].mean()),5)]
if 'Visier_Kimme' not in mk:
    vn=[n for n,(e,r) in namen.items() if r=='schlitten']
    v=geo([gr for gr,(n,_,_) in kn.items() if n==vn[0]]) if vn else rahmen
    top=v[v[:,1]>v[:,1].max()-0.004]
    ki=top[top[:,2]>top[:,2].max()-0.012]; ko=top[top[:,2]<top[:,2].min()+0.012]
    mk['Visier_Kimme']=[0.0,round(float(ki[:,1].max()),5),round(float(ki[:,2].mean()),5)]
    mk['Visier_Korn']=[0.0,round(float(ko[:,1].max()),5),round(float(ko[:,2].mean()),5)]
doppelt=set(mk)&set(namen); assert not doppelt, f'Markername = Knotenname: {doppelt}'
for n,p in mk.items(): g.knoten(n,t=p,eltern=wurzel,extras={'marker':True,'geschaetzt':n in K.get('geschaetzt',[]) or n not in K.get('marker_unity',{}) and n not in K.get('marker_waffenraum',{})})

# ---------- Animationen aus lokalen Clips (Pfade Handle/<Knoten>), nur Waffenteile, Bewegung relativ zur Ruhelage
anim_tab={}
if K.get('clips'):
    cl=json.load(open(P(K['clips']['datei'])))
    for cname,ablauf in K['clips']['abbild'].items():
        c=next((x for x in cl['clips'] if x['name']==cname),None)
        if c is None: continue
        t=np.array(c['times'])/K['clips'].get('tempo',{}).get(cname,1.0); spuren=[]; tab={'zeit_s':[round(float(x),4) for x in t]}
        for upfad,name in K['clips']['knoten'].items():
            if name not in idx: continue
            def kv(prop):
                for x in c['curves']:
                    if x['path']==upfad and x['prop']==prop: return np.array(x['values'])
            pos=[kv('m_LocalPosition.'+a) for a in 'xyz']; rot=[kv('m_LocalRotation.'+a) for a in 'xyzw']
            e=namen[name][0]; basis=np.array(dreh[name])-(np.zeros(3) if e is None else np.array(dreh[e]))
            if any(v is not None for v in pos):
                d=np.stack([(v-v[0]) if v is not None else np.zeros(len(t)) for v in pos],1)*K['clips'].get('skala',1.0)
                d=d*np.array([1,1,-1])
                weg=K['clips'].get('weg',{}).get(name)
                if weg is not None and np.abs(d).max()>1e-6:   # Weg normieren (Vorlage im fremden Rig-Massstab)
                    ach=int(np.argmax(np.abs(d).max(0))); s=d[:,ach]; d=np.zeros_like(d); d[:,ach]=np.abs(s)/np.abs(s).max()*weg[1]; d=d if weg[0]=='+' else d
                    d[:,ach]=np.abs(s)/np.abs(s).max()*weg[1]*(1 if weg[0]=='+' else -1)
                if np.abs(d).max()>1e-5:
                    spuren.append((idx[name],'translation',t,basis+d)); tab[name+'_pos']=(basis+d).round(5).tolist()
            if all(v is not None for v in rot) and name not in K['clips'].get('ohne_drehung',[]):
                Q=np.stack(rot,1); q0=Q[0]
                if np.abs(Q-q0).max()>1e-4:
                    out=[]
                    for q in Q:
                        x0,y0,z0,w0=-q0[0],-q0[1],-q0[2],q0[3]; x,y,z,w=q
                        r=np.array([w*x0+x*w0+y*z0-z*y0, w*y0-x*z0+y*w0+z*x0, w*z0+x*y0-y*x0+z*w0, w*w0-x*x0-y*y0-z*z0])
                        out.append(quat_unity_zu_godot(r))
                    out=np.array(out); out*=np.sign(out[:,3:4]+1e-9)
                    spuren.append((idx[name],'rotation',t,out)); tab[name+'_rot_xyzw']=out.round(5).tolist()
        if spuren: g.animation(ablauf,spuren)
        ev=[]
        for name,(e,r) in namen.items():
            if name+'_pos' not in tab: continue
            d=np.linalg.norm(np.array(tab[name+'_pos'])-np.array(tab[name+'_pos'][0]),axis=1)
            if r=='magazin' and d.max()>0.02:
                i0=int(np.argmax(d>0.02)); i1=len(d)-1-int(np.argmax(d[::-1]>0.002))
                ev+=[{'t':round(float(t[i0]),3),'ereignis':'magazin_raus'},{'t':round(float(t[min(i1+1,len(t)-1)]),3),'ereignis':'magazin_eingerastet'}]
            if r in ('schlitten','verschluss') and d.max()>0.005:
                ih=int(np.argmax(d)); iv=next((i for i in range(ih,len(d)) if d[i]<0.0015),len(d)-1)
                ev+=[{'t':round(float(t[ih]),3),'ereignis':r+'_hinten'},{'t':round(float(t[iv]),3),'ereignis':r+'_vorn'}]
        anim_ev=sorted(ev,key=lambda x:x['t'])
        anim_tab[ablauf]={'clip':cname,'dauer_s':round(float(t[-1]),4),'spuren':tab,'ereignisse':anim_ev if spuren else []}
# ---------- Echtmass (Waffen-Designer 6.12.): Lords Mod-Modelle sind teils groesser als das Original (Izayo-Haende 1,105).
# Gleichmaessig skalieren: Knoten-Verschiebungen, Netzpunkte, Animationswege (Drehpunkte/Marker liegen in den Verschiebungen).
SK=float(K.get('skala',1.0))
def _skal_acc(i):
    a=g.j['accessors'][i]; bv=g.j['bufferViews'][a['bufferView']]; off=bv.get('byteOffset',0)+a.get('byteOffset',0)
    arr=np.frombuffer(g.bin,dtype=np.float32,count=a['count']*3,offset=off); arr*=SK
    if 'min' in a: a['min']=[float(x)*SK for x in a['min']]; a['max']=[float(x)*SK for x in a['max']]
if SK!=1.0:
    for nd in g.j['nodes']:
        if 'translation' in nd: nd['translation']=[x*SK for x in nd['translation']]
    for i in {pr['attributes']['POSITION'] for m in g.j['meshes'] for pr in m['primitives']}: _skal_acc(i)
    for an in g.j.get('animations',[]):
        for ch in an['channels']:
            if ch['target']['path']=='translation': _skal_acc(an['samplers'][ch['sampler']]['output'])
    for a_ in anim_tab.values():
        for k_,v_ in a_['spuren'].items():
            if k_.endswith('_pos'): a_['spuren'][k_]=(np.array(v_)*SK).round(5).tolist()
    mk={n_:[round(x*SK,5) for x in p_] for n_,p_ in mk.items()}; dreh={n_:[round(x*SK,5) for x in p_] for n_,p_ in dreh.items()}
g.speichern(os.path.join(ZIEL,key+'.glb'))

# ---------- Ereignisse (aus Konfig, Sekunden) + Animationsvorlage
ab={}
for a,info in K.get('ablaeufe',{}).items():
    ab[a]=dict(info); 
    if a in anim_tab:
        ab[a]['dauer']=anim_tab[a]['dauer_s']; ab[a]['glb_animation']=a
        if not ab[a].get('ereignisse'): ab[a]['ereignisse']=anim_tab[a]['ereignisse']+[{'t':anim_tab[a]['dauer_s'],'ereignis':'ende'}]; ab[a]['ereignisse_aus_kurven']=True
json.dump({'waffe':key,'einheit':'Sekunden','quelle':K['clips']['quelle'] if K.get('clips') else None,'raum':'Godot: Meter, Y oben, Lauf -Z, Schlitten/Verschluss fahren +Z zurueck',
           'ablaeufe':ab,'spuren':{a:v['spuren'] for a,v in anim_tab.items()}},open(os.path.join(ZIEL,key+'_anim_vorlage.json'),'w'),ensure_ascii=False,indent=1)

# ---------- Werte aus Lords XML
EINH={'EntityDamage':'Trefferpunkte je Treffer','BlockDamage':'Blockschaden je Treffer','RoundsPerMinute':'Schuss/min','MagazineSize':'Patronen','DegradationMax':'Haltbarkeit (Punkte)',
 'MaxRange':'Meter','DamageFalloffRange':'Meter','BurstRoundCount':'Schuss je Abzug','ReloadSpeedMultiplier':'Faktor','WeaponHandling':'Faktor','RoundRayCount':'Projektile je Schuss',
 'SpreadDegreesVertical':'Grad','SpreadDegreesHorizontal':'Grad','SpreadMultiplierAiming':'Faktor','SpreadMultiplierCrouching':'Faktor','SpreadMultiplierWalking':'Faktor','SpreadMultiplierRunning':'Faktor',
 'IncrementalSpreadMultiplier':'Faktor je Schuss','KickDegreesVerticalMin':'Grad','KickDegreesVerticalMax':'Grad','KickDegreesHorizontalMin':'Grad','KickDegreesHorizontalMax':'Grad','DegradationPerUse':'Punkte je Schuss'}
items=ET.parse(P(K['xml_dir'],'items.xml')).getroot()
it=next(e for e in items.iter('item') if e.get('name')==K['item'])
props={p.get('name'):p.get('value') for p in it.findall('property') if p.get('name')}
a0={p.get('name'):p.get('value') for p in (it.find("property[@class='Action0']") or [])}
a1={p.get('name'):p.get('value') for p in (it.find("property[@class='Action1']") or [])}
eff={}
for eg in it.findall('effect_group'):
    for pe in eg.findall('passive_effect'):
        if pe.get('operation')=='base_set' and not pe.get('tier') and not pe.get('tags'):
            try: eff[pe.get('name')]={'wert':float(pe.get('value')),'einheit':EINH.get(pe.get('name'),'')}
            except ValueError: eff[pe.get('name')]={'wert':pe.get('value'),'einheit':EINH.get(pe.get('name'),'')}
def rezepte():
    try: rec=ET.parse(P(K['xml_dir'],'recipes.xml')).getroot()
    except Exception: return {},None
    out={}
    for r in rec.iter('recipe'):
        out[r.get('name')]={'zeit_s':float(r.get('time','0')),'station':r.get('area') or r.get('craft_area'),'zutaten':[{'name':i.get('name'),'anzahl':int(i.get('count','1'))} for i in r.findall('ingredient')]}
    fo=next((e for e in rec.iter('research') if e.get('name')==K['item']),None)
    return out,(None if fo is None else {'station':fo.get('area'),'voraussetzung':fo.get('requires'),'zutaten':[{'name':i.get('name'),'anzahl':int(i.get('count','1'))} for i in fo.findall('ingredient')],'schaltet_frei':[u.get('name') for u in fo.findall('unlocks')]})
rz,fo=rezepte()
_wl=K.get('werte_weglassen',[])   # Konfig: Mod-/Rezeptnamen, die nicht ins Spiel sollen (z. B. Fantasie-Munition)
if _wl:
    rz={k:v for k,v in rz.items() if k not in _wl} if isinstance(rz,dict) else [r for r in rz if (r.get('name') if isinstance(r,dict) else r) not in _wl]
    if fo: fo['schaltet_frei']=[u for u in fo['schaltet_frei'] if u not in _wl]

# ---------- Anbauteile: alle item_modifier aus Lords item_modifiers.xml (Originalwerte, Steckplatz, Art)
def anbau_werte():
    try: root=ET.parse(P(K['xml_dir'],'item_modifiers.xml')).getroot()
    except Exception: return {},{}
    cfg=K.get('mods',{}); out={}; grund={}
    def num(v):
        try: return float(v)
        except (TypeError,ValueError): return v
    for ap in root.iter('append'):
        xp=ap.get('xpath','')
        for im in ap.findall('item_modifier'):
            n=im.get('name'); c=cfg.get(n,{})
            if K.get('mods_nur_konfig') and n not in cfg: continue   # fremde Waffen in derselben XML (z. B. M9A1 bei M1911)
            if K.get('waffen_tag') and n not in cfg and K['waffen_tag'] not in (im.get('installable_tags') or '').split(','): continue   # Sammel-XML: nur Teile fuer diese Waffe
            pr={p.get('name'):p.get('value') for p in im.findall('property') if p.get('name')}
            eff=[]
            for eg in im.findall('effect_group'):
                for pe in eg.findall('passive_effect'):
                    e={'name':pe.get('name'),'operation':pe.get('operation'),'wert':num(pe.get('value')),'einheit':EINH.get(pe.get('name'),'')}
                    if pe.get('operation')=='perc_add': e['einheit']='Anteil (+0,1 = +10 %)'
                    rq=pe.find('requirement')
                    if rq is not None: e['bedingung']={k3:v for k3,v in rq.attrib.items()}
                    eff.append(e)
            ueb={}
            for o in im.findall('item_property_overrides'):
                if o.get('name') in ('*',K['item']): ueb.update({p.get('name'):p.get('value') for p in o.findall('property')})
            aus=[]
            for eg in im.findall('effect_group'):
                for te in eg.findall('triggered_effect'):
                    a={k3:v for k3,v in te.attrib.items() if k3 in ('trigger','action','prefab','pos','buff','transform_path','beam_radius_tip')}
                    if a.get('pos'): a['pos_godot']=[round(float(x)*(-1 if i==2 else 1)*float(K.get('skala',1.0)),5) for i,x in enumerate(a['pos'].split(','))]
                    aus.append(a)
            out[n]={'art':c.get('art'),'steckplatz':c.get('platz',im.get('modifier_tags')),'xml_steckplatz':im.get('modifier_tags'),
                    'modell_knoten':c.get('knoten',[]),'variante':c.get('variante'),'farbe':c.get('farbe'),'wirkung':c.get('wirkung'),
                    'gewicht_kg':num(pr.get('CarryWeight')),'handelswert':num(pr.get('EconomicValue')),
                    'eigenschaften':{k3:v for k3,v in pr.items() if k3 not in ('Extends','SoundPickup','SoundPlace','CarryWeight','EconomicValue','CustomIcon','CustomIconTint')},
                    'effekte':eff,'waffe_aendert':ueb,'ausloeser':aus}
        if xp.startswith("/item_modifiers/item_modifier[@name='") and ap.find('item_modifier') is None:
            gn=xp.split("'")[1]; ueb={}
            for o in ap.findall('item_property_overrides'):
                if o.get('name') in ('*',K['item']): ueb.update({p.get('name'):p.get('value') for p in o.findall('property')})
            wt=K.get('waffen_tag')   # Sammel-XML (zz_UL_LordWaffen): nur Gruppen, die diese Waffe betreffen
            egs=[eg for eg in ap.findall('effect_group') if not wt or any(wt in (rq.get('tags') or '') for rq in eg.findall('requirement'))]
            if ueb or egs:
                gg=grund.setdefault(gn,{'waffe_aendert':{},'hinweis':cfg.get(gn,{}).get('wirkung')}); gg['waffe_aendert'].update(ueb)
                for eg in egs:
                    for te in eg.findall('triggered_effect'):
                        a={k3:v for k3,v in te.attrib.items() if k3 in ('trigger','action','prefab','pos','transform_path','active','barrel')}
                        if a.get('pos'): a['pos_godot']=[round(float(x)*(-1 if i==2 else 1)*float(K.get('skala',1.0)),5) for i,x in enumerate(a['pos'].split(','))]
                        gg.setdefault('ausloeser',[]).append(a)
    return out,grund
mods_w,grund_w=anbau_werte()

# ---------- Material-Varianten (Griffe, Lackierungen): Data/variants.json, eigene Texturen je Variante
var_out={}
if K.get('varianten'):
    vj=json.load(open(P(K['varianten']['datei'])))['variants']; mats=sorted({t['mat'] for t in teile},key=len,reverse=True)
    for v in vj:
        pre=next((p for p in K['varianten']['praefix'] if v['name'].startswith(p)),None)
        if pre is None: continue
        rest=v['name'][len(pre):]; mat=next((m for m in mats if rest.endswith('_'+m)),None)
        if mat is None: continue
        vn=rest[:-len(mat)-1]; gruppe=K['varianten']['praefix'][pre]
        def ld(f,mode,gr=None):
            if not f: return None
            fp=os.path.join(TEX,f)
            if not os.path.exists(fp): return None
            im=Image.open(fp).convert(mode); s0=gr or im.size
            if max(s0)>MAXT: s0=(MAXT,MAXT)
            return im.resize(s0,Image.LANCZOS) if im.size!=s0 else im
        D=ld(v.get('d'),'RGBA')
        if D is None: print('VARIANTE FEHLT',v['name']); continue
        t=konvertiere(D,ld(v.get('sg'),'RGBA',D.size),None,ld(v.get('e'),'RGB',D.size),f'{key}_{gruppe}_{vn}_{mat}',os.path.join('varianten',f'{gruppe}_{vn}'),packmat.get(mat,{}))
        # Normalen: gleiche Quelldatei nur einmal umwandeln (Grundmaterial oder gemeinsamer Ordner)
        nq=v.get('n')
        if nq and nq==mat+'_N.png' and os.path.exists(os.path.join(ZIEL,f'{key}_{mat}_normal_gl.{BILDFORMAT}')): t['dateien']['normal_gl']=f'{key}_{mat}_normal_gl.{BILDFORMAT}'
        elif nq:
            import hashlib
            hq=hashlib.sha1(open(os.path.join(TEX,nq),'rb').read()).hexdigest()[:10]
            ziel_n=os.path.join('varianten','_normalen',f'{key}_{mat}_{hq}_normal_gl.{BILDFORMAT}')
            if not os.path.exists(os.path.join(ZIEL,ziel_n)):
                os.makedirs(os.path.join(ZIEL,'varianten','_normalen'),exist_ok=True)
                N=ld(nq,'RGB',D.size); N.save(os.path.join(ZIEL,ziel_n),**(WEBP_ARGS if BILDFORMAT=='webp' else {}))
            t['dateien']['normal_gl']=ziel_n
        e=var_out.setdefault(f'{gruppe}_{vn}',{'gruppe':gruppe,'mod':K['varianten'].get('mods',{}).get(f'{gruppe}_{vn}'),'materialien':{}})
        e['materialien'][mat]=t['dateien']
werte={'waffe':key,'name':K['name'],'kategorie':K['kategorie'],'quelle_item':K['item']+' ('+K['kit']+', items.xml)',
 'munition':a0.get('Magazine_items'),'originalwerte':eff,
 'sonstiges':{k2:props.get(k2) for k2 in ('EconomicValue','CarryWeight','RepairTools','HoldType') if props.get(k2)},
 'eigene_eigenschaften':{k2:v for k2,v in props.items() if any(k2.startswith(p) for p in K.get('eigene_props_praefix',[]))},
 'zielen':{'zoom_fov':a1.get('Zoom_max_in')},
 'skaliert':SK,'echtlaenge_m':K.get('echtlaenge_m'),'laenge_mod_m':K.get('laenge_mod_m'),'hinweis_skala':K.get('hinweis_skala','Lords Mod-Mass unveraendert' if SK==1.0 else 'GLB (Netze, Drehpunkte, Marker, Animationswege) und pos_godot-Werte sind auf Echtmass skaliert'),
 'rezepte':rz,'forschung':fo,'steckplaetze_modell':{n:a for n,a in K.get('anbau',{}).items()},'anbauteile':mods_w,'grundspiel_anpassungen':grund_w,'varianten':var_out,'hinweis_anbauteile':K.get('hinweis_anbauteile'),'hinweis_marker':K.get('hinweis_marker'),'fremdmarken':K.get('fremdmarken'),'lizenz':K['lizenz']}
json.dump(werte,open(os.path.join(ZIEL,key+'_werte.json'),'w'),ensure_ascii=False,indent=1)
bericht={'dreiecke':dreiecke,'dreiecke_standard':sum(v for n,v in dreiecke.items() if not K.get('anbau',{}).get(n) or K['anbau'][n].get('standard')),
 'dreiecke_alle':sum(dreiecke.values()),'drehpunkte':dreh,'marker':mk,'texturen':texliste,'animationen':{a:v['dauer_s'] for a,v in anim_tab.items()}}
json.dump(bericht,open(os.path.join(ZIEL,'_bericht.json'),'w'),indent=1); print(json.dumps({k2:v for k2,v in bericht.items() if k2!='texturen'},indent=1)); print('TEXTUREN',len(texliste))
