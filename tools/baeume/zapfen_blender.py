# Zapfen am Waldboden (Quixel Megascans „Small Pine Cones“ phxuA über Fab, Fab Standard License, nur privat): die 6 Einzelzapfen
# des Pakets (2,5–7 Tsd. Dreiecke) auf je ~ziel Dreiecke vereinfacht als zapfen_01..06.glb (Ursprung unten mittig, Meter, Y oben,
# ohne Material; Texturen zapfen_* über zapfen_texturen.py, Material setzt TreeModels.BodenScanMat). Läuft mit dem pip-Paket bpy:
#   python -I zapfen_blender.py -- <Small_Pine_Cones_phxuA_High.fbx> <aus> [ziel]
import bpy, sys, os, mathutils
args = sys.argv[sys.argv.index('--') + 1:]
src, aus = args[0], args[1]; ziel = int(args[2]) if len(args) > 2 else 160
os.makedirs(aus, exist_ok=True)
for o in list(bpy.data.objects): bpy.data.objects.remove(o)   # Standardwürfel der leeren Szene
bpy.ops.import_scene.fbx(filepath=src)
obs = sorted([o for o in bpy.data.objects if o.type == 'MESH'], key=lambda o: o.name)
for i, o in enumerate(obs):
    t0 = len(o.data.polygons)
    bpy.context.view_layer.objects.active = o
    for x in bpy.data.objects: x.select_set(x == o)
    m = o.modifiers.new('d', 'DECIMATE'); m.ratio = min(1.0, ziel / max(1, t0)); bpy.ops.object.modifier_apply(modifier='d')
    me = o.data; me.transform(o.matrix_world); o.matrix_world = mathutils.Matrix.Identity(4)
    xs = [v.co.x for v in me.vertices]; ys = [v.co.y for v in me.vertices]; zs = [v.co.z for v in me.vertices]
    me.transform(mathutils.Matrix.Translation((-(min(xs) + max(xs)) / 2, -(min(ys) + max(ys)) / 2, -min(zs))))
    me.materials.clear()
    bpy.ops.export_scene.gltf(filepath=os.path.join(aus, f'zapfen_{i + 1:02d}.glb'), use_selection=True, export_format='GLB', export_materials='NONE', export_yup=True)
    print('ZAPFEN', i + 1, o.name, t0, '->', len(me.polygons), [round(d, 3) for d in o.dimensions])
