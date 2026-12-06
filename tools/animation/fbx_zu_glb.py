"""Blender (bpy): FBX-Animationspaket unveraendert -> GLB (Meter, Y oben, Blick -Z) + Infos als JSON.
Aufruf: python3 -I fbx_zu_glb.py <fbx> <ziel.glb> <info.json>"""
import sys, json, bpy, mathutils, math
fbx, ziel, info_p = sys.argv[1:4]
MODUS = sys.argv[4] if len(sys.argv)>4 else 'ACTIONS'
bpy.ops.wm.read_factory_settings(use_empty=True)
bpy.ops.import_scene.fbx(filepath=fbx, use_anim=True, automatic_bone_orientation=False, ignore_leaf_bones=False)
sc=bpy.context.scene
objs=list(sc.objects)
arms=[o for o in objs if o.type=='ARMATURE']; meshes=[o for o in objs if o.type=='MESH']
acts=list(bpy.data.actions)
# Blickrichtung schaetzen: mittlerer Versatz der Netze vom Ursprung (Kamera sitzt meist im Ursprung)
bpy.context.view_layer.update()
pts=[o.matrix_world@mathutils.Vector(c) for o in meshes for c in o.bound_box]
mitte=sum(pts,mathutils.Vector())/max(1,len(pts))
lo=mathutils.Vector([min(p[i] for p in pts) for i in range(3)]); hi=mathutils.Vector([max(p[i] for p in pts) for i in range(3)])
ach=max(range(3),key=lambda i: abs(mitte[i]) if i!=2 else 0)   # x oder y (z ist oben)
vor=('x' if ach==0 else 'y', 1 if mitte[ach]>0 else -1)
# Wurzeln drehen, damit vorn = Blender +Y (= glTF/Godot -Z)
drehung=int(sys.argv[5]) if len(sys.argv)>5 else 180   # per Bild geprueft: in den FBX zeigt der Lauf nach Blender -Y; 180 Grad -> +Y (= Godot -Z)
wurzeln=[o for o in objs if o.parent is None]
if drehung:
    # Animierte Wurzeln nicht selbst drehen (Keys ueberschreiben das), sondern unter ein gedrehtes Elternobjekt haengen
    leer=bpy.data.objects.new('Blickrichtung',None); sc.collection.objects.link(leer)
    leer.rotation_euler=(0,0,math.radians(drehung)); bpy.context.view_layer.update()
    for o in wurzeln: o.parent=leer
fps=sc.render.fps/sc.render.fps_base
info={'datei':fbx.split('/')[-1],'fps':fps,'gedreht_grad_um_oben':drehung,
 'groesse_m':[round(hi[i]-lo[i],3) for i in range(3)],
 'armaturen':[{'name':a.name,'knochen':[b.name for b in a.data.bones]} for a in arms],
 'netze':[{'name':m.name,'dreiecke':sum(len(p.vertices)-2 for p in m.data.polygons),'eltern':m.parent.name if m.parent else None,
           'materialien':[s.material.name for s in m.material_slots if s.material]} for m in meshes],
 'clips':[{'name':a.name,'bilder':[int(a.frame_range[0]),int(a.frame_range[1])],'dauer_s':round((a.frame_range[1]-a.frame_range[0])/fps,3)} for a in acts],
 'export_modus':MODUS,'zeitmarken':[{'name':m.name,'bild':m.frame} for m in sc.timeline_markers]}
print(json.dumps({k:v for k,v in info.items() if k!='armaturen'},indent=1)[:3000])
bpy.ops.export_scene.gltf(filepath=ziel, export_format='GLB', export_yup=True, export_animations=True, export_animation_mode=MODUS,
    export_force_sampling=True, export_image_format='NONE', export_apply=False, export_skins=True)
json.dump(info,open(info_p,'w'),ensure_ascii=False,indent=1)
print('FERTIG')
