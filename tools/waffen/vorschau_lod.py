"""Blender (bpy): GLB pruefen, LOD1 fuer die Waffe am Boden (~25 %), Vorschaubilder.
Aufruf: python3 -I vorschau_lod.py <glb> <zielordner> <schluessel>"""
import sys, os, math, bpy, mathutils
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
glb, ziel, key = sys.argv[1], sys.argv[2], sys.argv[3]
bpy.ops.wm.read_factory_settings(use_empty=True)
bpy.ops.import_scene.gltf(filepath=glb)
objs={o.name:o for o in bpy.context.scene.objects}
print('KNOTEN', sorted(objs))
print('ANIMATIONEN', [a.name for a in bpy.data.actions])
meshes=[o for o in objs.values() if o.type=='MESH']
# ---------- LOD1
def lod1():
    bpy.ops.object.select_all(action='DESELECT')
    kopien=[]
    for o in meshes:
        c=o.copy(); c.data=o.data.copy(); c.animation_data_clear(); bpy.context.collection.objects.link(c)
        c.parent=None; c.matrix_world=o.matrix_world.copy(); kopien.append(c)
    for c in kopien: c.select_set(True)
    bpy.context.view_layer.objects.active=kopien[0]; bpy.ops.object.join()
    j=bpy.context.view_layer.objects.active; j.name=key+'_boden'
    vor=sum(len(p.vertices)-2 for p in j.data.polygons)
    m=j.modifiers.new('dez','DECIMATE'); m.ratio=0.25; bpy.ops.object.modifier_apply(modifier='dez')
    nach=sum(len(p.vertices)-2 for p in j.data.polygons)
    bpy.ops.object.select_all(action='DESELECT'); j.select_set(True)
    bpy.ops.export_scene.gltf(filepath=os.path.join(ziel,key+'_boden.glb'),use_selection=True,export_animations=False,export_yup=True,export_image_format='NONE')
    import glb_schreiben; glb_schreiben.texturen_extern(os.path.join(ziel,key+'_boden.glb'),[key+'_albedo.png',key+'_normal_gl.png',key+'_orm.png'],'MAK_Body')
    print('LOD1', vor, '->', nach)
    bpy.data.objects.remove(j)
lod1()
# ---------- Licht und Kamera
sc=bpy.context.scene; sc.render.engine='CYCLES'; sc.cycles.samples=48; sc.cycles.device='CPU'
sc.render.resolution_x=1600; sc.render.resolution_y=1000; sc.render.film_transparent=False
w=bpy.data.worlds.new('w'); sc.world=w; w.use_nodes=True; w.node_tree.nodes['Background'].inputs[0].default_value=(0.20,0.21,0.23,1); w.node_tree.nodes['Background'].inputs[1].default_value=0.5
def licht(name,loc,energy,size=0.3):
    l=bpy.data.lights.new(name,'AREA'); l.energy=energy; l.size=size; o=bpy.data.objects.new(name,l); sc.collection.objects.link(o); o.location=loc
    o.rotation_euler=(mathutils.Vector((0,0,0.02))-mathutils.Vector(loc)).to_track_quat('-Z','Y').to_euler(); return o
licht('L1',(0.3,-0.4,0.4),14,0.5); licht('L2',(-0.45,0.25,0.25),6,0.5); licht('L3',(0.05,0.45,-0.05),4,0.4)
sc.view_settings.view_transform='Standard'
# Boden
bpy.ops.mesh.primitive_plane_add(size=3,location=(0,0,-0.16)); bpy.context.object.data.materials.append(bpy.data.materials.new('boden'))
cam_d=bpy.data.cameras.new('c'); cam_d.lens=85; cam=bpy.data.objects.new('cam',cam_d); sc.collection.objects.link(cam); sc.camera=cam
MITTE=mathutils.Vector((0,-0.024,-0.015))
def blick(loc,ziel_p=None):
    ziel_p=MITTE if ziel_p is None else ziel_p; loc=MITTE+mathutils.Vector(loc)
    cam.location=loc; cam.rotation_euler=(mathutils.Vector(ziel_p)-mathutils.Vector(loc)).to_track_quat('-Z','Y').to_euler()
def bild(name):
    sc.render.filepath=os.path.join(ziel,'vorschau',name); bpy.ops.render.render(write_still=True)
# Blender-Raum: glTF (x,y,z) -> Blender (x,-z,y); Lauf zeigt in Godot -Z -> Blender +Y
sc.frame_set(0)
blick((0.85,0.0,0.0)); bild('1_seite_rechts.png')
blick((0.5,0.55,0.25)); bild('2_dreiviertel_vorn.png')
blick((-0.5,-0.55,0.3)); bild('3_dreiviertel_hinten_links.png')
# Explosionsansicht: Teile auseinander
ver={'Schlitten':(0,0,0.06),'Magazin':(0,0,-0.10),'Abzugteil':(0,0.0,-0.035),'Hahn':(0,-0.03,0.04)}
alt={}
for o in objs.values(): o.animation_data_clear()
for n,d in ver.items():
    if n in objs: alt[n]=objs[n].location.copy(); objs[n].location=objs[n].location+mathutils.Vector(d)
blick((1.0,0.0,-0.03)); bild('4_teile_einzeln.png')
for n,l in alt.items(): objs[n].location=l
# Marker sichtbar machen
mat=bpy.data.materials.new('marker'); mat.use_nodes=True; bsdf=mat.node_tree.nodes['Principled BSDF']; bsdf.inputs['Base Color'].default_value=(1,0.1,0.05,1); bsdf.inputs['Emission Color'].default_value=(1,0.1,0.05,1); bsdf.inputs['Emission Strength'].default_value=4
for n,o in objs.items():
    if o.type=='EMPTY' and n not in ('Makarov_PM',) and not o.children:
        bpy.ops.mesh.primitive_uv_sphere_add(radius=0.0035,location=o.matrix_world.translation); bpy.context.object.data.materials.append(mat)
for o in meshes:
    for s in o.material_slots:
        if s.material: s.material.blend_method='BLEND'
blick((0.85,0.0,0.0)); bild('5_marker_seite.png')
blick((0.0,0.0,0.8)); bild('6_marker_oben.png')
print('FERTIG')
