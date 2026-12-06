"""Blender (bpy): GLB pruefen, LOD1 (Standardausstattung, ~25 %), Vorschaubilder.
Aufruf: python3 -I vorschau_lod.py <glb> <zielordner> <schluessel> [lod_anteil]"""
import sys, os, json, struct, math, bpy, mathutils
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import glb_schreiben
glb, ziel, key = sys.argv[1], sys.argv[2], sys.argv[3]
anteil=float(sys.argv[4]) if len(sys.argv)>4 else 0.25
d=open(glb,'rb').read(); n=struct.unpack('<I',d[12:16])[0]; J=json.loads(d[20:20+n])
EX={nd['name']:nd.get('extras',{}) for nd in J['nodes']}
bpy.ops.wm.read_factory_settings(use_empty=True)
bpy.ops.import_scene.gltf(filepath=glb)
objs={o.name:o for o in bpy.context.scene.objects}
print('ANIMATIONEN', [a.name for a in bpy.data.actions])
for o in objs.values(): o.animation_data_clear()
bpy.context.view_layer.update()
def standard(name):
    e=EX.get(name,{})
    return e.get('standard',True)
meshes=[o for o in objs.values() if o.type=='MESH']
std=[o for o in meshes if standard(o.name) and standard(o.parent.name if o.parent else '')]
extra=[o for o in meshes if o not in std]
os.makedirs(os.path.join(ziel,'vorschau'),exist_ok=True)
# ---------- LOD1 (nur Standardausstattung, ein Netz)
def lod1():
    bpy.ops.object.select_all(action='DESELECT'); kopien=[]
    for o in std:
        c=o.copy(); c.data=o.data.copy(); bpy.context.collection.objects.link(c)
        c.parent=None; c.matrix_world=o.matrix_world.copy(); kopien.append(c)
    for c in kopien: c.select_set(True)
    bpy.context.view_layer.objects.active=kopien[0]; bpy.ops.object.join()
    j=bpy.context.view_layer.objects.active; j.name=key+'_boden'
    vor=sum(len(p.vertices)-2 for p in j.data.polygons)
    m=j.modifiers.new('dez','DECIMATE'); m.ratio=anteil; bpy.ops.object.modifier_apply(modifier='dez')
    nach=sum(len(p.vertices)-2 for p in j.data.polygons)
    bpy.ops.object.select_all(action='DESELECT'); j.select_set(True)
    p=os.path.join(ziel,key+'_boden.glb')
    bpy.ops.export_scene.gltf(filepath=p,use_selection=True,export_animations=False,export_yup=True,export_image_format='NONE')
    glb_schreiben.materialien_uebernehmen(p,glb)
    print('LOD1', vor, '->', nach)
    bpy.data.objects.remove(j)
lod1()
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
cam_d=bpy.data.cameras.new('c'); cam_d.lens=85; cam=bpy.data.objects.new('cam',cam_d); sc.collection.objects.link(cam); sc.camera=cam
def blick(r,mitte=None):
    m=MITTE if mitte is None else mitte; loc=m+mathutils.Vector(r)*s
    cam.location=loc; cam.rotation_euler=(m-loc).to_track_quat('-Z','Y').to_euler()
def bild(name):
    sc.render.filepath=os.path.join(ziel,'vorschau',name); bpy.ops.render.render(write_still=True)
def zeigen(liste,an):
    for o in liste: o.hide_render=not an
zeigen(extra,False)
blick((0.85,0.0,0.0)); bild('1_seite_rechts.png')
blick((0.5,0.55,0.25)); bild('2_dreiviertel_vorn.png')
blick((-0.5,-0.55,0.3)); bild('3_dreiviertel_hinten_links.png')
# ---------- Explosionsansicht nach Rolle
VER={'schlitten':(0,0,0.06),'verschluss':(0,-0.05,0.05),'magazin':(0,0,-0.10),'abzug':(0,0,-0.04),'hahn':(0,-0.04,0.04)}
VER_ANBAU={'lauf':(0,0.08,0),'muendung':(0,0.14,0),'visier':(0,0,0.08),'schaft':(0,-0.08,0),'griff':(0,0,-0.08),'unterlauf':(0,0.04,-0.08),'licht':(0.06,0,0)}
alt={}
for o in std:
    e=EX.get(o.name,{}); v=VER.get(e.get('rolle')) or VER_ANBAU.get(e.get('steckplatz'))
    if v: alt[o]=o.matrix_world.copy(); o.matrix_world=mathutils.Matrix.Translation(mathutils.Vector(v)*s)@o.matrix_world
blick((1.0,0.0,-0.03)); bild('4_teile_einzeln.png')
for o,m in alt.items(): o.matrix_world=m
# ---------- Marker
mat=bpy.data.materials.new('marker'); mat.use_nodes=True; b=mat.node_tree.nodes['Principled BSDF']; b.inputs['Base Color'].default_value=(1,0.1,0.05,1); b.inputs['Emission Color'].default_value=(1,0.1,0.05,1); b.inputs['Emission Strength'].default_value=4
kugeln=[]
for n,o in objs.items():
    if EX.get(n,{}).get('marker') and ('_' not in n or n.startswith(('Hand_','Visier_'))):
        bpy.ops.mesh.primitive_uv_sphere_add(radius=0.0035*s,location=o.matrix_world.translation); bpy.context.object.data.materials.append(mat); kugeln.append(bpy.context.object)
for o in std:
    for sl in o.material_slots:
        if sl.material: sl.material.blend_method='BLEND'
blick((0.85,0.0,0.0)); bild('5_marker_seite.png')
blick((0.0,0.0,0.8)); bild('6_marker_oben.png')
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
print('FERTIG', len(std), 'Standardteile,', len(extra), 'Anbauteile')
