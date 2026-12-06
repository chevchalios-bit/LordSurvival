"""Blender (bpy): GLB pruefen, LOD1 (Standardausstattung, ~25 %), Vorschaubilder.
Aufruf: python3 -I vorschau_lod.py <glb> <zielordner> <schluessel>
LOD: <key>_boden.glb (~50 %) und <key>_boden_lod2.glb (~15 %), nur Standardausstattung."""
import sys, os, json, struct, math, bpy, mathutils
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import glb_schreiben
glb, ziel, key = sys.argv[1], sys.argv[2], sys.argv[3]
STUFEN=[(0.50,'_boden'),(0.15,'_boden_lod2')]   # TA 6.12.: LOD1 ~50 %, LOD2 ~15 % (Welt, Sichtweite ~40 m); LOD0 = Ich-Perspektive ungekuerzt
d=open(glb,'rb').read(); n=struct.unpack('<I',d[12:16])[0]; J=json.loads(d[20:20+n])
EX={nd['name']:nd.get('extras',{}) for nd in J['nodes']}
bpy.ops.wm.read_factory_settings(use_empty=True)
bpy.ops.import_scene.gltf(filepath=glb)
objs={o.name:o for o in bpy.context.scene.objects}
print('ANIMATIONEN', [a.name for a in bpy.data.actions])
for o in objs.values(): o.animation_data_clear()
# Ruhelage aus dem GLB wiederherstellen (der Import setzt die Teile auf Bild 1 der ersten Animation, z. B. Schlitten hinten beim Leer-Nachladen)
for nd in J['nodes']:
    o=objs.get(nd['name'])
    if o is None: continue
    t=nd.get('translation',[0,0,0]); o.location=(t[0],-t[2],t[1])
    q=nd.get('rotation',[0,0,0,1]); o.rotation_mode='QUATERNION'; o.rotation_quaternion=(q[3],q[0],-q[2],q[1])
bpy.context.view_layer.update()
def standard(name):
    e=EX.get(name,{})
    return e.get('standard',True)
meshes=[o for o in objs.values() if o.type=='MESH']
std=[o for o in meshes if standard(o.name) and standard(o.parent.name if o.parent else '')]
extra=[o for o in meshes if o not in std]
os.makedirs(os.path.join(ziel,'vorschau'),exist_ok=True)
# ---------- LOD1 (nur Standardausstattung, ein Netz)
def lod1(anteil,endung):
    bpy.ops.object.select_all(action='DESELECT'); kopien=[]
    for o in std:
        c=o.copy(); c.data=o.data.copy(); bpy.context.collection.objects.link(c)
        c.parent=None; c.matrix_world=o.matrix_world.copy(); kopien.append(c)
    for c in kopien: c.select_set(True)
    bpy.context.view_layer.objects.active=kopien[0]; bpy.ops.object.join()
    j=bpy.context.view_layer.objects.active; j.name=key+endung
    vor=sum(len(p.vertices)-2 for p in j.data.polygons)
    m=j.modifiers.new('dez','DECIMATE'); m.ratio=anteil; bpy.ops.object.modifier_apply(modifier='dez')
    nach=sum(len(p.vertices)-2 for p in j.data.polygons)
    bpy.ops.object.select_all(action='DESELECT'); j.select_set(True)
    p=os.path.join(ziel,key+endung+'.glb')
    bpy.ops.export_scene.gltf(filepath=p,use_selection=True,export_animations=False,export_yup=True,export_image_format='NONE')
    glb_schreiben.materialien_uebernehmen(p,glb)
    print('LOD', endung, vor, '->', nach)
    bpy.data.objects.remove(j)
for a_,e_ in STUFEN: lod1(a_,e_)
# ---------- Groesse/Mitte der Standardausstattung (Blender-Raum)
pts=[o.matrix_world@mathutils.Vector(c) for o in std for c in o.bound_box]
lo=mathutils.Vector([min(p[i] for p in pts) for i in range(3)]); hi=mathutils.Vector([max(p[i] for p in pts) for i in range(3)])
MITTE=(lo+hi)/2; G=max(hi-lo); print('GROESSE', tuple(round(v,3) for v in hi-lo))
# ---------- Licht und Kamera
sc=bpy.context.scene; sc.render.engine='CYCLES'; sc.cycles.samples=40; sc.cycles.device='CPU'
sc.render.resolution_x=1600; sc.render.resolution_y=1000
w=bpy.data.worlds.new('w'); sc.world=w; w.use_nodes=True; w.node_tree.nodes['Background'].inputs[0].default_value=(0.20,0.21,0.23,1); w.node_tree.nodes['Background'].inputs[1].default_value=0.5
s=G/0.25
def licht(name,loc,energy,size=0.3):
    l=bpy.data.lights.new(name,'AREA'); l.energy=energy*s*0.7; l.size=size*s; o=bpy.data.objects.new(name,l); sc.collection.objects.link(o); o.location=MITTE+mathutils.Vector(loc)*s
    o.rotation_euler=(MITTE-o.location).to_track_quat('-Z','Y').to_euler(); return o
licht('L1',(0.3,-0.4,0.4),14,0.5); licht('L2',(-0.45,0.25,0.25),6,0.5); licht('L3',(0.05,0.45,-0.05),4,0.4)
sc.view_settings.view_transform='Standard'
bpy.ops.mesh.primitive_plane_add(size=30,location=(0,0,lo.z-0.05*s)); bm=bpy.data.materials.new('boden'); bm.diffuse_color=(0.08,0.08,0.09,1); bm.use_nodes=True; bm.node_tree.nodes['Principled BSDF'].inputs['Base Color'].default_value=(0.08,0.08,0.09,1); bpy.context.object.data.materials.append(bm)
bpy.context.object.hide_render=True   # QS 6.12.: Bodenflaeche erzeugte hellen Lichtkeil; neutraler Hintergrund reicht
cam_d=bpy.data.cameras.new('c'); cam_d.lens=85; cam=bpy.data.objects.new('cam',cam_d); sc.collection.objects.link(cam); sc.camera=cam
def blick(r,mitte=None):
    m=MITTE if mitte is None else mitte; loc=m+mathutils.Vector(r)*s
    cam.location=loc; cam.rotation_euler=(m-loc).to_track_quat('-Z','Y').to_euler()
def seite_abstand(objekte,rand=1.12):
    """Abstand (in s) fuer Seitenansicht (Blick entlang X), damit die Objekte das Bild fuellen (85 mm, 1600x1000)."""
    pp=[o.matrix_world@mathutils.Vector(c) for o in objekte for c in o.bound_box]
    L=max(p[1] for p in pp)-min(p[1] for p in pp); H=max(p[2] for p in pp)-min(p[2] for p in pp)
    th=18/85; tv=th*0.625
    m=mathutils.Vector(((max(p[0] for p in pp)+min(p[0] for p in pp))/2,(max(p[1] for p in pp)+min(p[1] for p in pp))/2,(max(p[2] for p in pp)+min(p[2] for p in pp))/2))
    return max(L/(2*th),H/(2*tv))*rand/s, m
def bild(name):
    sc.render.filepath=os.path.join(ziel,'vorschau',name); bpy.ops.render.render(write_still=True)
def zeigen(liste,an):
    for o in liste: o.hide_render=not an
zeigen(extra,False)
_d,_m=seite_abstand(std); blick((_d,0.0,0.0),_m); bild('1_seite_rechts.png')
blick((0.5,0.55,0.25)); bild('2_dreiviertel_vorn.png')
blick((-0.5,-0.55,0.3)); bild('3_dreiviertel_hinten_links.png')
from bpy_extras.object_utils import world_to_camera_view
def beschriften(datei, punkte):
    from PIL import Image, ImageDraw, ImageFont
    f=os.path.join(ziel,'vorschau',datei); im=Image.open(f).convert('RGB'); d=ImageDraw.Draw(im); W,H=im.size
    try: ft=ImageFont.truetype('/usr/share/fonts/truetype/dejavu/DejaVuSans.ttf',18)
    except Exception: ft=ImageFont.load_default()
    belegt=[]
    for n,p in sorted(punkte.items(),key=lambda kv:-kv[1].z):
        c=world_to_camera_view(sc,cam,p); x,y=c.x*W,(1-c.y)*H
        tx,ty=x+14,y-24
        while any(abs(ty-b[1])<20 and abs(tx-b[0])<190 for b in belegt): ty-=22
        belegt.append((tx,ty)); d.line([(x,y),(tx,ty+10)],fill=(255,220,120),width=1)
        d.rectangle([tx-2,ty-1,tx+d.textlength(n,font=ft)+2,ty+21],fill=(20,20,20)); d.text((tx,ty),n,fill=(255,220,120),font=ft)
    im.save(f)
# ---------- Explosionsansicht nach Rolle
VER={'schlitten':(0,0,0.06),'verschluss':(0,-0.05,0.05),'magazin':(0,0,-0.10),'abzug':(0,0,-0.04),'hahn':(0,-0.04,0.04)}
VER_ANBAU={'lauf':(0,0.08,0),'muendung':(0,0.05,0),'visier':(0,0,0.08),'schaft':(0,-0.08,0),'griff':(0,0,-0.08),'unterlauf':(0,0.04,-0.08),'licht':(0.06,0,0)}
alt={}
for o in std:
    e=EX.get(o.name,{}); v=VER.get(e.get('rolle')) or VER_ANBAU.get(e.get('steckplatz'))
    if v: alt[o]=o.matrix_world.copy(); o.matrix_world=mathutils.Matrix.Translation(mathutils.Vector(v)*s*0.6)@o.matrix_world
BOEDEN=[o for o in bpy.context.scene.objects if o.name.startswith('Plane')]
for o in BOEDEN: o.hide_render=True   # Teile unter der Bodenebene sonst unsichtbar
_d,_m=seite_abstand(std,1.18); blick((_d,0.0,0.0),_m); bild('4_teile_einzeln.png')
def mass(o):
    pp=[o.matrix_world@mathutils.Vector(c) for c in o.bound_box]; d=[(max(p[i] for p in pp)-min(p[i] for p in pp))*1000 for i in (1,2,0)]
    return f"{o.name} {d[0]:.0f}x{d[1]:.0f}x{d[2]:.0f} mm"   # Laenge x Hoehe x Breite
beschriften('4_teile_einzeln.png',{mass(o):sum((o.matrix_world@mathutils.Vector(c) for c in o.bound_box),mathutils.Vector())/8 for o in std if not (EX.get(o.name,{}).get('rolle','').startswith('patrone') and not o.name.endswith('_0'))})   # gleiche Patronen nur einmal beschriften
for o,m in alt.items(): o.matrix_world=m
# ---------- Marker
mat=bpy.data.materials.new('marker'); mat.use_nodes=True; b=mat.node_tree.nodes['Principled BSDF']; b.inputs['Base Color'].default_value=(1,0.1,0.05,1); b.inputs['Emission Color'].default_value=(1,0.1,0.05,1); b.inputs['Emission Strength'].default_value=4
kugeln=[]; MARK={}
def grund_marker(n):
    if not EX.get(n,{}).get('marker'): return False
    if n.endswith('_Punkt') or n.startswith(('Hand_L_Vordergriff','Lichtpunkt_','Laserpunkt_','Muendung_')): return False   # Anbauteil-Marker: in Bild 9 mit ihrem Teil
    return True
for n,o in objs.items():
    if grund_marker(n):
        bpy.ops.mesh.primitive_uv_sphere_add(radius=0.0028*s,location=o.matrix_world.translation); bpy.context.object.data.materials.append(mat); kugeln.append(bpy.context.object); MARK[n]=o.matrix_world.translation.copy()
for o in std:
    for sl in o.material_slots:
        if sl.material: sl.material.blend_method='BLEND'
_d,_m=seite_abstand(std+kugeln,1.15); blick((_d,0.0,0.0),_m); bild('5_marker_seite.png'); beschriften('5_marker_seite.png',MARK)
blick((0.0,0.0,0.8)); bild('6_marker_oben.png'); beschriften('6_marker_oben.png',MARK)
# Bild 9: Anbauteil-Marker mit ihrem Teil (alle Anbauteile sichtbar, beschriftet)
A={n:o.matrix_world.translation.copy() for n,o in objs.items() if EX.get(n,{}).get('marker') and not grund_marker(n)}
if A:
    for k in kugeln: bpy.data.objects.remove(k)
    kugeln=[]
    zeigen(extra,True)
    for n,p in A.items():
        bpy.ops.mesh.primitive_uv_sphere_add(radius=0.0022*s,location=p); bpy.context.object.data.materials.append(mat); kugeln.append(bpy.context.object)
    _d,_m=seite_abstand(std+extra+kugeln,1.15); blick((_d,0.0,0.0),_m); bild('9_marker_anbauteile_seite.png'); beschriften('9_marker_anbauteile_seite.png',A)
    zeigen(extra,False)
for k in kugeln: bpy.data.objects.remove(k)
# ---------- Anbauteile einzeln im Raster
if extra:
    zeigen(std,False)
    sp=max(3,math.ceil(math.sqrt(len(extra)*1.6))); fel=0.2*s; zeilen=math.ceil(len(extra)/sp)
    for b in [o for o in bpy.context.scene.objects if o.name.startswith('Plane')]: b.hide_render=True
    for i,o in enumerate(extra):
        o.hide_render=False
        pts=[o.matrix_world@mathutils.Vector(c) for c in o.bound_box]; mm=sum(pts,mathutils.Vector())/8
        r,c=divmod(i,sp); zielp=MITTE+mathutils.Vector(((c-(sp-1)/2)*0,(c-(sp-1)/2)*fel,-(r-0.5*(math.ceil(len(extra)/sp)-1))*fel*0.6))
        o.matrix_world=mathutils.Matrix.Translation(zielp-mm)@o.matrix_world
    breite=max(sp*fel,zeilen*fel*0.6*1.6); blick((max(0.85,breite/s*2.6),0,0)); bild('7_anbauteile.png')
    # Vierergruppen (QS: Teile einzeln beurteilbar), 2x2, Kamera auf die Gruppe
    ZEILEN_TXT=[]
    for gi in range(0,len(extra),4):
        grp=extra[gi:gi+4]
        for o in extra: o.hide_render=True
        for o in grp: o.hide_render=False
        gr=[]
        for o in grp:
            pts=[o.matrix_world@mathutils.Vector(c) for c in o.bound_box]; lo_=mathutils.Vector([min(p[i] for p in pts) for i in range(3)]); hi_=mathutils.Vector([max(p[i] for p in pts) for i in range(3)])
            gr.append(max(hi_-lo_))
        zel=max(max(gr)*1.25,0.03)
        for k,o in enumerate(grp):
            pts=[o.matrix_world@mathutils.Vector(c) for c in o.bound_box]; mm=sum(pts,mathutils.Vector())/8
            r,c=divmod(k,2); zielp=MITTE+mathutils.Vector((0,(c-0.5)*zel,-(r-0.5)*zel*0.75))
            o.matrix_world=mathutils.Matrix.Translation(zielp-mm)@o.matrix_world
        blick((5.2*zel/s,0.0,0.0))
        bild(f'8_anbauteile_{gi//4+1:02d}.png'); ZEILEN_TXT.append(f'8_anbauteile_{gi//4+1:02d}: '+', '.join(o.name for o in grp))
    open(os.path.join(ziel,'vorschau','8_anbauteile_liste.txt'),'w').write('\n'.join(ZEILEN_TXT)+'\n')
print('FERTIG', len(std), 'Standardteile,', len(extra), 'Anbauteile')
