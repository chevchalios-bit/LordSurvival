"""Makarov PM aus Lords Makarov_Kit -> game/assets/waffen/makarov_pm/ (GLB, Texturen, werte.json, anim_vorlage.json).
Aufruf: python3 -I makarov_pm.py <Kit-Ordner> <Zielordner>"""
import sys, os, io, json, math, numpy as np
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from kit_lesen import *
from glb_schreiben import GLB
from PIL import Image
import xml.etree.ElementTree as ET

KIT, ZIEL = sys.argv[1], sys.argv[2]
os.makedirs(ZIEL, exist_ok=True)
J=lambda p: json.load(open(os.path.join(KIT,p)))
refs=J('Data/makarov/refs.json'); parts=J('Data/makarov/parts.json')['parts']
rig=J('Data/izayo/izayo_rig.json'); clips=J('Data/clips/makarov_izayo_clips.json'); ctrl=J('Data/clips/makarov_izayo_controller.json')
G=lambda p: [round(float(x),5) for x in obj_zu_godot(p)]

# ---------- Teile laden (Godot-Raum)
teil={}
for p in parts:
    pos,nrm,uv=obj_lesen(os.path.join(KIT,'Data/makarov/parts',p['file']))
    teil[p['file'][:-4]]=(obj_zu_godot(pos),obj_zu_godot(nrm),uv)
# Windung: Spiegelung x und z = Drehung 180 Grad um Y -> Windung bleibt (CCW)

# ---------- Drehpunkte (Godot-Raum)
dreh={
 'Schlitten': G(refs['slide']),            # Ruhelage, faehrt entlang +Z zurueck
 'Abzug':     G(refs['trigger']),          # oberer Abzugsdrehpunkt
 'Magazin':   G(refs['clip']),             # Einsteckstelle (Magazinoberkante im Griff)
}
hb=teil['hammer'][0]; dreh['Hahn']=[0.0, round(float(hb[:,1].min())+0.003,5), round(float(np.median(hb[:,2])),5)]  # geschaetzt: Unterkante Hahn

# ---------- Marker aus der Geometrie
base=teil['base'][0]; sl=teil['slide'][0]; mg=teil['mag'][0]
griff=base[(base[:,1]<0.0)&(base[:,2]>0.05)]          # Griffstueck unterhalb Schlitten, hinter dem Abzugsbuegel
gm=griff.mean(0)
top=sl[sl[:,1]>sl[:,1].max()-0.004]
kimme=top[top[:,2]>top[:,2].max()-0.012]; korn=top[top[:,2]<top[:,2].min()+0.012]
marker={
 'Muendung':      G(refs['muzzle']),
 'Hand_R':        [round(float(gm[0]),5), round(float(gm[1]),5), round(float(gm[2]),5)],
 'Hand_L':        [round(float(gm[0])-0.028,5), round(float(gm[1])-0.008,5), round(float(gm[2])-0.012,5)],
 'Hand_L_Magazin':[0.0, round(float(base[:,1].min())-0.001,5), round(float(mg[:,2].mean()),5)],   # Boden des buendigen Magazins
 'Abzug':         G(refs['trigger']),
 'Visier_Kimme':  [0.0, round(float(kimme[:,1].max()),5), round(float(kimme[:,2].mean()),5)],
 'Visier_Korn':   [0.0, round(float(korn[:,1].max()),5), round(float(korn[:,2].mean()),5)],
 'Auswurf':       [round(float(sl[:,0].max()),5), round(float(sl[:,1].mean())+0.004,5), round(float(sl[:,2].min()*0.0+np.percentile(sl[:,2],35)),5)],
}

# ---------- Izayo-Bezug: wo die Izayo-Hand (GUNRIGHT) im Waffenraum liegt (nur als Vergleich)
A=mat4(rig['anchor']['matrix']); Ai=np.linalg.inv(A)
gr=Ai@np.array([0,0,0,1.0]); marker_ref={'Ref_Izayo_Handknochen': [round(float(x),5) for x in unity_zu_godot(gr[:3])]}

# ---------- Texturen: Original-PBR des Sketchfab-Pakets (Base Color, Roughness, Metallic), Normal OpenGL aus dem Kit; 2K
QT=os.path.join(KIT,'..','MODS','makarov-pm','textures')
def lade(p,mode): return Image.open(p).convert(mode).resize((2048,2048),Image.LANCZOS)
alb=lade(os.path.join(QT,'Makarov_main_Base_Color.png'),'RGB')
rau=np.asarray(lade(os.path.join(QT,'Makarov_main_Metallic_png-Makarov_main_Roughness_png@channel.png'),'L'),dtype=np.float32)/255
m=np.asarray(lade(os.path.join(KIT,'Werkzeuge','Makarov_main_Metallic.png'),'L'),dtype=np.float32)/255
orm=np.stack([np.ones_like(rau),rau,m],-1)
def png_im(im,name):
    im.save(os.path.join(ZIEL,name)); b=io.BytesIO(); im.save(b,'PNG'); return b.getvalue()
tex_alb=png_im(alb,'makarov_pm_albedo.png')
tex_orm=png_im(Image.fromarray((orm*255+0.5).astype(np.uint8)),'makarov_pm_orm.png')
tex_nrm=png_im(Image.open(os.path.join(KIT,'Data/tex/MAK_Body_N.png')).convert('RGB'),'makarov_pm_normal_gl.png')
stat={'metall_mittel':round(float(m.mean()),3),'rau_mittel':round(float(rau.mean()),3)}

# ---------- GLB bauen
g=GLB()
mat=g.material('MAK_Body',albedo=g.bild_extern('makarov_pm_albedo.png'),normal=g.bild_extern('makarov_pm_normal_gl.png'),orm=g.bild_extern('makarov_pm_orm.png'))
wurzel=g.knoten('Makarov_PM',extras={'quelle':'Lords Makarov_Kit (7DtD-Mod), Sketchfab makarov-pm','einheit':'Meter','vorwaerts':'-Z'})
dreiecke={}
def teilknoten(name,teile,eltern,drehpunkt=(0,0,0)):
    P=[];N=[];U=[]
    for t in teile: p,n,u=teil[t]; P.append(p-np.array(drehpunkt)); N.append(n); U.append(u)
    P,N,U=np.vstack(P),np.vstack(N),np.vstack(U); dreiecke[name]=len(P)//3
    p,n,u,i=entdoppeln(P,N,U); u=u.copy(); u[:,1]=1-u[:,1]   # glTF: V nach unten
    return g.knoten(name,t=drehpunkt,mesh=g.netz(name,p,n,u,i,mat),eltern=eltern)
k={}
k['Rahmen']=teilknoten('Rahmen',['base'],wurzel)
k['Hahn']=teilknoten('Hahn',['hammer'],k['Rahmen'],dreh['Hahn'])
k['Abzug']=teilknoten('Abzugteil',['trigger'],k['Rahmen'],dreh['Abzug'])
k['Schlitten']=teilknoten('Schlitten',['slide'],wurzel,dreh['Schlitten'])
# Waffen-Designer 6.12. (P2): Standardmagazin buendig im Griff wie beim Original. Lords Kit-Magazin ragt 42 mm unter dem Griff heraus.
# Buendige Fassung ohne Netzverlust: alle Punkte unterhalb der Griffunterkante um den Ueberstand nach oben schieben (der verschobene
# Magazinkoerper verschwindet im Griff, der Boden sitzt 1 mm unter der Griffunterkante). Das Originalmagazin bleibt als Anbauteil Magazin_Lang.
_gu=float(teil['base'][0][:,1].min()); _mp,_mn,_mu=teil['mag']; MAG_HUB=round(_gu-0.001-float(_mp[:,1].min()),5)
_mp2=_mp.copy(); _mp2[_mp2[:,1]<_gu,1]+=MAG_HUB; teil['mag_buendig']=(_mp2,_mn,_mu)
k['Magazin']=teilknoten('Magazin',['mag_buendig'],wurzel,dreh['Magazin'])
k['Magazin_Lang']=teilknoten('Magazin_Lang',['mag'],wurzel,dreh['Magazin'])
g.j['nodes'][k['Magazin_Lang']]['extras']={'steckplatz':'magazin','standard':False,'hinweis':'Lords Kit-Magazin (8 Schuss), ragt 42 mm unter dem Griff heraus'}
# Patrone liegt im Modell oben im Magazin -> Kind des Magazins (Drehpunkt = Magazin)
P=teil['bullet'][0]; mp=np.array(dreh['Magazin'])
pp,nn,uu,ii=entdoppeln(P-mp,teil['bullet'][1],teil['bullet'][2]); uu=uu.copy(); uu[:,1]=1-uu[:,1]; dreiecke['Patrone']=len(P)//3
k['Patrone']=g.knoten('Patrone',mesh=g.netz('Patrone',pp,nn,uu,ii,mat),eltern=k['Magazin'])
for n,p in marker.items(): g.knoten(n,t=p,eltern=wurzel,extras={'marker':True})
# QS 6.12.: Bezugsmarker nicht mehr ins GLB (nur im Bericht)
#for n,p in marker_ref.items(): g.knoten(n,t=p,eltern=wurzel,extras={'marker':True,'nur_bezug':True})

# ---------- Animationen der Waffenteile aus den Izayo-Clips (Armkurven werden NICHT uebernommen)
nodes={n['path'].split('PH_RightHand/')[-1]:n for n in rig['nodes'] if 'GUNRIGHT' in n['path']}
usp=nodes['GUNRIGHT/USP45']; M_usp=trs(usp['pos'],usp['rot'],usp['scale'])
ziele={t['name']:mat4(t['matrix']) for t in rig['targets']}
speed={z['clips'][0]:z['speed'] for z in ctrl['zustaende']}
def kurve(clip,pfad,prop):
    for c in clip['curves']:
        if c['path'].endswith(pfad) and c['prop']==prop: return np.array(c['values'])
    return None
def spur_gruppe(clip,gruppe,zielname,rest):
    n=len(clip['times']); p0=nodes['GUNRIGHT/USP45/'+gruppe]
    px,py,pz=[kurve(clip,'USP45/'+gruppe,'m_LocalPosition.'+a) for a in 'xyz']
    qs=[kurve(clip,'USP45/'+gruppe,'m_LocalRotation.'+a) for a in 'xyzw']
    T=[];R=[]
    for i in range(n):
        pos=[ (v[i] if v is not None else p0['pos'][j]) for j,v in enumerate((px,py,pz))]
        q=[ (v[i] if v is not None else p0['rot'][j]) for j,v in enumerate(qs)]
        M=Ai@M_usp@trs(pos,q,[1,1,1])@ziele[zielname]      # Ziel im Unity-Handle-Raum
        t=unity_zu_godot(M[:3,3]); r=quat_unity_zu_godot(quat_aus_matrix(M[:3,:3]))
        T.append(t); R.append(r)
    T=np.array(T); R=np.array(R)
    return T, R
def abzug_spur(clip):
    qs=[kurve(clip,'Trigger1_low.001','m_LocalRotation.'+a) for a in 'xyzw']
    if qs[0] is None: return None
    Q=np.stack(qs,1); q0=Q[0]
    ang=[2*math.degrees(math.acos(min(1,abs(float(np.dot(q,q0)))))) for q in Q]
    return np.array(ang)
anims={}; tabellen={}
for cname,ablauf in [('Makarov_RELOAD','nachladen_leer'),('Makarov__FIRE','schuss'),('Makarov_HOST','ziehen')]:
    clip=next(c for c in clips['clips'] if c['name']==cname); sp=speed.get(cname,1.0)
    t=np.array(clip['times'])/sp
    Ts,Rs=spur_gruppe(clip,'Slide_Group','MakarovSlideZiel',dreh['Schlitten'])
    Tm,Rm=spur_gruppe(clip,'Magazine_GroupGUN','MakarovClipZiel',dreh['Magazin'])
    ab=abzug_spur(clip)
    # Ruhelage-Abgleich: erster Frame der Ziele gegen unsere Drehpunkte
    tabellen[ablauf]={'clip':cname,'tempo':sp,'dauer_s':round(float(t[-1]),4),
        'abweichung_ruhelage_mm':{'Schlitten':round(float(np.linalg.norm(Ts[0]-dreh['Schlitten'])*1000),2),'Magazin':round(float(np.linalg.norm(Tm[0]-dreh['Magazin'])*1000),2)}}
    # Versatz so legen, dass Ruhelage exakt dem Drehpunkt entspricht
    Ts=Ts-Ts[0]+np.array(dreh['Schlitten']); Tm=Tm-Tm[0]+np.array(dreh['Magazin'])
    Rs0=Rs[0]; Rm0=Rm[0]
    def rel(R,R0):
        out=[]
        for q in R:
            # q * conj(q0): Drehung relativ zur Ruhelage
            x0,y0,z0,w0=-R0[0],-R0[1],-R0[2],R0[3]; x,y,z,w=q
            out.append([w*x0+x*w0+y*z0-z*y0, w*y0-x*z0+y*w0+z*x0, w*z0+x*y0-y*x0+z*w0, w*w0-x*x0-y*y0-z*z0])
        o=np.array(out); return o*np.sign(o[:,3:4]+1e-9)
    spuren=[(k['Schlitten'],'translation',t,Ts),(k['Magazin'],'translation',t,Tm),(k['Magazin'],'rotation',t,rel(Rm,Rm0))]
    tab={'zeit_s':[round(float(x),4) for x in t],'Schlitten_pos':Ts.round(5).tolist(),'Magazin_pos':Tm.round(5).tolist(),'Magazin_rot_xyzw':rel(Rm,Rm0).round(5).tolist()}
    if ab is not None:
        rq=[[math.sin(math.radians(-a)/2),0,0,math.cos(math.radians(-a)/2)] for a in ab]
        spuren.append((k['Abzug'],'rotation',t,np.array(rq))); tab['Abzug_winkel_grad']=[round(float(a),3) for a in ab]
    tabellen[ablauf]['spuren']=tab
    g.animation(ablauf,spuren)
    tabellen[ablauf]['schlitten_weg_mm']=round(float((Ts[:,2]-dreh['Schlitten'][2]).max()*1000),1)
    tabellen[ablauf]['magazin_weg_mm']=round(float(np.linalg.norm(Tm-np.array(dreh['Magazin']),axis=1).max()*1000),1)
g.speichern(os.path.join(ZIEL,'makarov_pm.glb'))

# ---------- Ereignisliste je Ablauf (Sekunden, Tempo des Zustands eingerechnet)
def ereignisse_aus_clip(cname,abbild):
    clip=next(c for c in clips['clips'] if c['name']==cname); sp=speed.get(cname,1.0); out=[]
    for e in clip['events']:
        for schl,(name,an) in abbild.items():
            if e['pfad'].endswith(schl) and e['an']==an: out.append({'t':round(e['zeit']/sp,3),'ereignis':name})
    return sorted({(x['t'],x['ereignis']):x for x in out}.values(),key=lambda x:x['t'])
nl=ereignisse_aus_clip('Makarov_RELOAD',{'Sound_GUN_ROTATE':('waffe_kippen',1),'Sound_MAG_Out':('magazin_raus',1),'Sound_MAG_in':('magazin_rein',1),
    'Sound_MAG':('magazin_einrasten',1),'Sound_Bolt_RELEASE':('schlitten_vor',1),'Magazine_GroupHandLeft':('magazin_in_linker_hand',1)})
# Schlittenweg aus der Kurve: wann vorne
sch=tabellen['schuss']['spuren']; zs=np.array(sch['Schlitten_pos'])[:,2]-dreh['Schlitten'][2]
hinten=int(np.argmax(zs)); vorn=next((i for i in range(hinten,len(zs)) if zs[i]<0.0005),len(zs)-1)
schuss=[{'t':round(0.0333/speed['Makarov__FIRE'],3),'ereignis':'muendungsfeuer'},{'t':round(0.0333/speed['Makarov__FIRE'],3),'ereignis':'huelse_auswerfen'},
        {'t':sch['zeit_s'][hinten],'ereignis':'schlitten_hinten'},{'t':sch['zeit_s'][vorn],'ereignis':'schlitten_vorn'}]
anim={'waffe':'makarov_pm','einheit':'Sekunden','quelle':'Lords Makarov_Kit, Clips der Izayo-Makarov (nur Waffenteile und Ereigniszeiten, keine Armkurven); Lizenzampel ROT: nur als Timing-Vorlage',
 'raum':'Godot: Meter, Y oben, Lauf -Z, Schlitten faehrt +Z zurueck',
 'ablaeufe':{
  'nachladen_leer':{'dauer':tabellen['nachladen_leer']['dauer_s'],'ereignisse':nl+[{'t':tabellen['nachladen_leer']['dauer_s'],'ereignis':'ende'}],'glb_animation':'nachladen_leer',
                    'hinweis':'Einziger Nachlade-Clip der Vorlage: Schlitten steht zu Beginn hinten (leer geschossen) und wird bei schlitten_vor geloest.'},
  'nachladen_teil':{'dauer':None,'ereignisse':[e for e in nl if e['ereignis']!='schlitten_vor'],'glb_animation':None,'hinweis':'Kein eigener Clip in der Vorlage; Vorschlag: nachladen_leer ohne schlitten_vor, Ende ca. 1,15 s.'},
  'schuss':{'dauer':tabellen['schuss']['dauer_s'],'ereignisse':schuss,'glb_animation':'schuss','hinweis':'Clip enthaelt Nachschwingen der Arme bis 2 s; Waffenteile sind nach schlitten_vorn in Ruhe.'},
  'ziehen':{'dauer':tabellen['ziehen']['dauer_s'],'ereignisse':[{'t':0.0,'ereignis':'start'},{'t':tabellen['ziehen']['dauer_s'],'ereignis':'bereit'}],'glb_animation':'ziehen','hinweis':'HOST-Zustand der Vorlage (Waffe kommt ins Bild), Waffenteile unbewegt.'},
  'durchladen':{'dauer':None,'ereignisse':[],'hinweis':'nicht in der Vorlage'},
  'wegstecken':{'dauer':None,'ereignisse':[],'hinweis':'nicht in der Vorlage'},
  'inspizieren':{'dauer':None,'ereignisse':[],'hinweis':'nicht in der Vorlage (Lords LordInspect.cs war prozedural)'}},
 'kennwerte':{k2:{x:v for x,v in t2.items() if x!='spuren'} for k2,t2 in tabellen.items()},
 'spuren':{k2:t2['spuren'] for k2,t2 in tabellen.items()}}
json.dump(anim,open(os.path.join(ZIEL,'makarov_pm_anim_vorlage.json'),'w'),ensure_ascii=False,indent=1)

# ---------- Werte aus Lords XML (unveraendert, mit Einheit)
items=ET.parse(os.path.join(KIT,'Mod/zz_UL_MakarovPM/Config/items.xml')).getroot()
it=next(e for e in items.iter('item') if e.get('name')=='gunHandgunT1MakarovPM')
props={p.get('name'):p.get('value') for p in it.findall('property') if p.get('name')}
a0={p.get('name'):p.get('value') for p in it.find("property[@class='Action0']")}
a1={p.get('name'):p.get('value') for p in it.find("property[@class='Action1']")}
eff={}
for eg in it.findall('effect_group'):
    for pe in eg.findall('passive_effect'):
        if pe.get('operation')=='base_set' and not pe.get('tier') and not pe.get('tags'): eff[pe.get('name')]=pe.get('value')
EINH={'EntityDamage':'Trefferpunkte je Treffer','BlockDamage':'Blockschaden je Treffer','RoundsPerMinute':'Schuss/min','MagazineSize':'Patronen','DegradationMax':'Haltbarkeit (Punkte)',
 'MaxRange':'Meter','DamageFalloffRange':'Meter (ab hier faellt Schaden ab)','BurstRoundCount':'Schuss je Abzug','ReloadSpeedMultiplier':'Faktor auf Nachladetempo','WeaponHandling':'Faktor',
 'SpreadDegreesVertical':'Grad','SpreadDegreesHorizontal':'Grad','SpreadMultiplierAiming':'Faktor','SpreadMultiplierCrouching':'Faktor','SpreadMultiplierWalking':'Faktor','SpreadMultiplierRunning':'Faktor',
 'IncrementalSpreadMultiplier':'Faktor je Schuss','KickDegreesVerticalMin':'Grad','KickDegreesVerticalMax':'Grad','KickDegreesHorizontalMin':'Grad','KickDegreesHorizontalMax':'Grad','DegradationPerUse':'Punkte je Schuss'}
rec=ET.parse(os.path.join(KIT,'Mod/zz_UL_MakarovPM/Config/recipes.xml')).getroot()
def rezept(n):
    r=next((e for e in rec.iter('recipe') if e.get('name')==n),None)
    return None if r is None else {'zeit_s':float(r.get('time')),'station':r.get('area'),'zutaten':[{'name':i.get('name'),'anzahl':int(i.get('count','1'))} for i in r.findall('ingredient')]}
fo=next(e for e in rec.iter('research') if e.get('name')=='gunHandgunT1MakarovPM')
werte={'waffe':'makarov_pm','name':'Makarov PM','kategorie':'Pistole','quelle_item':'gunHandgunT1MakarovPM (Lords Makarov_Kit, items.xml)',
 'kaliber':{'name':'9x18 mm Makarov','munition_item':a0.get('Magazin_items',a0.get('Magazine_items'))},
 'feuermodus':'halbautomatisch','originalwerte':{n:{'wert':float(v),'einheit':EINH.get(n,'')} for n,v in eff.items()},
 'stufen_bonus':'UL-Qualitaetsstufen: +0,667 % Schaden/Haltbarkeit je Stufe 2-90, Modplaetze 2-6 (Originalformel in items.xml)',
 'zufallsstreuung':'+-5 % auf Haltbarkeit, Schaden, Reichweite, Projektiltempo, Kadenz, Handhabung',
 'zielen':{'zoom_fov':float(a1['Zoom_max_in']),'hinweis':'Kameraversatz der 7DtD-Fassung gilt nur fuer Izayo-Arme; in Godot ueber Marker Visier_Kimme/Visier_Korn'},
 'sonstiges':{'wirtschaftswert':float(props['EconomicValue']),'gewicht_kg':float(props['CarryWeight']),'reparatur':props['RepairTools'],'schlitten_rueckweg_m':0.030,'rueckstoss_zeit_s':0.10},
 'materialschaden_faktor':{'holz':2.0,'glas':5.0,'erde/beute':-0.9},
 'rezept':rezept('gunHandgunT1MakarovPM'),'rezept_munition':rezept('ammo9x18MakarovBulletBall'),
 'forschung':{'station':fo.get('area'),'voraussetzung':fo.get('requires'),'zutaten':[{'name':i.get('name'),'anzahl':int(i.get('count','1'))} for i in fo.findall('ingredient')],'schaltet_frei':[u.get('name') for u in fo.findall('unlocks')]},
 'klaenge':{'schuss':['makarov_fire_1..3 (Kopie von pt9m_fire, kein eigener Makarov-Klang)'],'nachladen':'Izayo IZ_* (ROT)'},
 'magazin':{'standard':'buendig im Griff (aus Lords Magazin abgeleitet, Ueberstand %.1f mm nach oben geschoben)'%(MAG_HUB*1000),'Magazin_Lang':'Lords Kit-Magazin unveraendert als Anbauteil','patronen':'beide 8 Schuss (Lords Wert)'},
 'skaliert':1.0,'hinweis_skala':'Nicht skaliert: Laenge 167 mm (Original 161 mm, +3,7 %), Hoehe mit buendigem Magazin 121 mm (Original 126,5 mm, -4,3 %) - Abweichungen gegenlaeufig, Proportionen des Sketchfab-Modells. Entscheidung beim Waffen-Designer.',
 'lizenz':{'modell':'"Makarov PM" von Martin Trafas (TinoD2), sketchfab.com/3d-models/dbf03ce95c834cb7b07edba799dcd46a, CC BY 4.0 (Namensnennung Pflicht), Ampel GRUEN; Schalldaempfer und Visieraufsatz des Originals weggelassen','texturen':'aus demselben Sketchfab-Paket (CC BY 4.0), auf 2K verkleinert, ORM gepackt','animationen':'Izayo Weaponpack (ROT, nur privat, nur Timing-Vorlage)','werte_rezepte':'Lords eigene Mod-Werte (GRUEN)'},
}
json.dump(werte,open(os.path.join(ZIEL,'makarov_pm_werte.json'),'w'),ensure_ascii=False,indent=1)
bericht={'dreiecke':dreiecke,'dreiecke_summe':sum(dreiecke.values()),'drehpunkte':dreh,'marker':marker,'marker_bezug':marker_ref,'textur':stat,'kennwerte':anim['kennwerte']}
json.dump(bericht,open(os.path.join(ZIEL,'_bericht.json'),'w'),indent=1); print(json.dumps(bericht,indent=1))
