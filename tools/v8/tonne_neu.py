
import bpy, os
from mathutils import Vector
bpy.ops.wm.read_factory_settings(use_empty=True)
bpy.ops.import_scene.gltf(filepath=r"I:\LordSurvival\_quellen\deko\polyhaven\metal_trash_can\metal_trash_can_2k.gltf")
keep={"metal_trash_can","metal_trash_can_handle_left","metal_trash_can_handle_right"}
for o in list(bpy.data.objects):
    if o.type=='MESH' and o.name not in keep: bpy.data.objects.remove(o, do_unlink=True)
bpy.ops.outliner.orphans_purge(do_recursive=True) if False else None
for im in bpy.data.images:
    if im.size[0]>1024: im.scale(1024,1024)
allv=[]
for o in bpy.data.objects:
    if o.type=='MESH':
        b=[o.matrix_world @ Vector(c) for c in o.bound_box]; allv+=b
        print("KEPT",o.name,len(o.data.vertices))
print("BOUNDS",[round(min(v[i] for v in allv),3) for i in range(3)],[round(max(v[i] for v in allv),3) for i in range(3)])
bpy.ops.export_scene.gltf(filepath=r"I:\LordSurvival\_tankstelle\game\assets\fab_ts\tonne.glb", export_format='GLB', export_image_format='AUTO')
print("SIZE",os.path.getsize(r"I:\LordSurvival\_tankstelle\game\assets\fab_ts\tonne.glb"))
