
import bpy
from mathutils import Vector
bpy.ops.wm.read_factory_settings(use_empty=True)
bpy.ops.import_scene.gltf(filepath=r"I:\LordSurvival\_tankstelle\game\assets\fab_ts\tonne.glb")
for o in bpy.data.objects:
    s=""
    if o.type=='MESH':
        bb=[o.matrix_world @ Vector(c) for c in o.bound_box]
        s=str([round(min(v[i] for v in bb),3) for i in range(3)])+str([round(max(v[i] for v in bb),3) for i in range(3)])+" v=%d"%len(o.data.vertices)
    print("OBJ",o.type,o.name,o.parent.name if o.parent else "-",s)
