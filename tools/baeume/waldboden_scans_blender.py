# Waldboden-Scans (Quixel Megascans über Fab, Fab Standard License, nur privat): Totholz, Stümpfe, Moosfelsen aus den
# „_high“-glb (8K-Texturen eingebettet, 8–27 Tsd. Dreiecke) ins Spielformat:
#   <aus>/<name>.glb   Netz ohne Material, vereinfacht auf ziel Dreiecke, Ursprung unten mittig, Meter, Y oben
#   <aus>/<name>_albedo.webp (2048), _normal.webp (1024, OpenGL), _orm.webp (1024, R AO, G Rauheit, B Metall) + .import (BC7/BC5, Mips)
# Material setzt das Spiel (TreeModels.BodenScanMat). Bilder: roh nach <aus>/_roh/, danach waldboden_scans_texturen.py. Läuft mit dem pip-Paket bpy:
#   python -I waldboden_scans_blender.py -- <Ordner mit *_high.glb> <aus> name=datei[:ziel],...
import bpy, sys, os, math, mathutils
args = sys.argv[sys.argv.index('--') + 1:]
src, aus = args[0], args[1]
wahl = [x.split('=') for x in args[2].split(',')]
os.makedirs(aus, exist_ok=True)
IMPORT_UNBENUTZT = """[remap]

importer="texture"
type="CompressedTexture2D"

[params]

compress/mode=2
compress/high_quality=false
compress/normal_map={nm}
mipmaps/generate=true
detect_3d/compress_to=0
"""
def roh(img, pfad):
    # Bild unverändert als Datei ablegen (kein save_render: das wendet die Farbverwaltung an und verdirbt Normalen/ORM)
    open(pfad, 'wb').write(img.packed_file.data if img.packed_file else open(bpy.path.abspath(img.filepath), 'rb').read())

for name, rest in wahl:
    datei, ziel = (rest.split(':') + ['5000'])[:2]
    ziel = int(ziel)
    for o in list(bpy.data.objects): bpy.data.objects.remove(o)
    for i in list(bpy.data.images): bpy.data.images.remove(i)
    bpy.ops.import_scene.gltf(filepath=os.path.join(src, datei))
    obs = [o for o in bpy.data.objects if o.type == 'MESH']
    o = obs[0]
    bpy.context.view_layer.objects.active = o
    for x in obs: x.select_set(True)
    if len(obs) > 1: bpy.ops.object.join()
    o = bpy.context.view_layer.objects.active
    tri0 = sum(len(p.vertices) - 2 for p in o.data.polygons)
    if tri0 > ziel:
        m = o.modifiers.new('dec', 'DECIMATE'); m.ratio = ziel / tri0
        bpy.ops.object.modifier_apply(modifier='dec')
    me = o.data; me.transform(o.matrix_world); o.matrix_world = mathutils.Matrix.Identity(4)
    xs = [v.co.x for v in me.vertices]; ys = [v.co.y for v in me.vertices]; zs = [v.co.z for v in me.vertices]
    me.transform(mathutils.Matrix.Translation((-(min(xs) + max(xs)) / 2, -(min(ys) + max(ys)) / 2, -min(zs))))
    # Texturen aus dem Material
    mat = me.materials[0]; nt = mat.node_tree
    bsdf = next(n for n in nt.nodes if n.type == 'BSDF_PRINCIPLED')
    def quelle(sock):
        for l in nt.links:
            if l.to_socket == sock:
                n = l.from_node
                while n.type != 'TEX_IMAGE':
                    n = next(ll.from_node for ll in nt.links if ll.to_node == n)
                return n.image
    alb = quelle(bsdf.inputs['Base Color']); rau = quelle(bsdf.inputs['Roughness']); nor = quelle(bsdf.inputs['Normal'])
    os.makedirs(os.path.join(aus, '_roh'), exist_ok=True)
    for art, img in (('albedo', alb), ('normal', nor), ('orm', rau)): roh(img, os.path.join(aus, '_roh', f'{name}_{art}'))
    me.materials.clear()
    for x in list(bpy.data.objects):
        if x != o: bpy.data.objects.remove(x)
    o.select_set(True); bpy.context.view_layer.objects.active = o
    bpy.ops.export_scene.gltf(filepath=os.path.join(aus, name + '.glb'), use_selection=True, export_format='GLB', export_materials='NONE', export_yup=True)
    tri = sum(len(p.vertices) - 2 for p in me.polygons)
    print('EXPORT', name, datei, tri0, '→', tri, 'Maß', [round(max(a) - min(a), 2) for a in (xs, ys, zs)])
