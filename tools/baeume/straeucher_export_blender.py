# Robinien-Sträucher (Megascans „Black Locust“ wdvhberja über Fab, Fab Standard License, nur privat) als glb
# (eine Fläche Laub+Zweige im gemeinsamen Atlas, Farbe.a = Abstand von der Achse für den Wind). Läuft mit dem pip-Paket bpy:
#   python -I straeucher_export_blender.py -- <Ordner mit den FBX> <ausgabe> [name=VarX_LODn,...]
# Ohne drittes Argument die Robinien-Auswahl; Zwergbirke: zwergbirke_01=VarB_LOD1,zwergbirke_02=VarG_LOD1,zwergbirke_03=VarI_LOD1,zwergbirke_04=VarH_LOD1
# Danach tools/baeume/straeucher_umwandeln.py für die Texturen.
import bpy, sys, math, mathutils, os
args = sys.argv[sys.argv.index('--') + 1:]
src, aus = args[0], args[1]
os.makedirs(aus, exist_ok=True)
# LOD1 (3–20 Tsd. Dreiecke) reicht: Sträucher stehen nur im Nahbereich ohne Schatten
wahl = dict(x.split('=') for x in args[2].split(',')) if len(args) > 2 else {'strauch_01': 'VarA_LOD1', 'strauch_02': 'VarB_LOD1', 'strauch_03': 'VarC_LOD1', 'strauch_04': 'VarH_LOD1', 'strauch_05': 'VarD_LOD1'}
for name, teil in wahl.items():
    for o in list(bpy.data.objects): bpy.data.objects.remove(o)
    f = [x for x in os.listdir(src) if x.endswith(teil + '.fbx')][0]
    bpy.ops.import_scene.fbx(filepath=os.path.join(src, f))
    obs = [o for o in bpy.context.scene.objects if o.type == 'MESH']
    me = bpy.data.meshes.new(name)
    import bmesh
    bm = bmesh.new()
    for o in obs:
        m = o.data.copy(); m.transform(o.matrix_world); bm.from_mesh(m)
    bm.to_mesh(me); bm.free()
    xs = [v.co.x for v in me.vertices]; ys = [v.co.y for v in me.vertices]; zs = [v.co.z for v in me.vertices]
    me.transform(mathutils.Matrix.Translation((-(min(xs) + max(xs)) / 2, -(min(ys) + max(ys)) / 2, -min(zs))))
    r = max(1e-3, max(math.hypot(v.co.x, v.co.y) for v in me.vertices))
    ca = me.color_attributes.new('Col', 'FLOAT_COLOR', 'POINT')
    for v in me.vertices: ca.data[v.index].color = (1, 1, 1, min(1, math.hypot(v.co.x, v.co.y) / r))
    while len(me.materials) > 1: me.materials.pop()
    neu = bpy.data.objects.new(name, me)
    for o in obs: bpy.data.objects.remove(o)
    sc = bpy.data.scenes.new(name); sc.collection.objects.link(neu)
    bpy.context.window.scene = sc
    for ob in bpy.context.view_layer.objects: ob.select_set(ob == neu)
    bpy.ops.export_scene.gltf(filepath=os.path.join(aus, name + '.glb'), use_selection=True, export_format='GLB', export_materials='PLACEHOLDER',
                              export_vertex_color='ACTIVE', export_all_vertex_colors=False, export_yup=True)
    tri = sum(len(p.vertices) - 2 for p in me.polygons)
    print('EXPORT', name, f, tri, 'Höhe', round(max(v.co.z for v in me.vertices), 2), 'Breite', round(2 * r, 2))
