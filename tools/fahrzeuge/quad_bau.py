"""Quad (Sketchfab „Quad Bike 3d“, Tech developers, CC BY 4.0) → game/assets/fahrzeuge/quad/quad.glb
Aufruf: python3 quad_bau.py <ordner mit scene.gltf> <ziel.glb>
Knoten: Rad_VL/VR/HL/HR (Ursprung = Radmitte), Lenkung (Lenksäule, Achse lokal Y), Griff_L/R, Sitz (Sitzfläche oben).
Vorn = −Z in Godot (Blender +Y). Maßstab: Reifen Ø 0,59 m (25-Zoll-ATV-Reifen ≈ 0,635 m, etwas kleiner wegen Länge 2,15 m)."""
import bpy, bmesh, sys, os, mathutils, math
src, ziel = sys.argv[-2], sys.argv[-1]
S = 0.0105
bpy.ops.wm.read_factory_settings(use_empty=True)
bpy.ops.import_scene.gltf(filepath=os.path.join(src, 'scene.gltf'))
meshes = [o for o in bpy.data.objects if o.type == 'MESH']
# alles flach machen: Weltmatrix anwenden, Eltern lösen, 180° um Z (vorn +Y), skalieren
rot = mathutils.Matrix.Rotation(math.pi, 4, 'Z') @ mathutils.Matrix.Scale(S, 4)
for o in meshes:
    mw = o.matrix_world.copy(); o.parent = None; o.matrix_world = rot @ mw
for o in list(bpy.data.objects):
    if o.type != 'MESH': bpy.data.objects.remove(o)
bpy.context.view_layer.update()
for o in meshes:
    bpy.context.view_layer.objects.active = o
    for x in bpy.data.objects: x.select_set(x == o)
    bpy.ops.object.transform_apply(location=True, rotation=True, scale=True)
# Boden auf 0
zmin = min((o.matrix_world @ v.co).z for o in meshes for v in o.data.vertices)
for o in meshes:
    for v in o.data.vertices: v.co.z -= zmin
def bb(o):
    vs = [v.co for v in o.data.vertices]; return [min(v[i] for v in vs) for i in range(3)], [max(v[i] for v in vs) for i in range(3)]
root = bpy.data.objects.new('Quad', None); bpy.context.scene.collection.objects.link(root)
def leer(name, loc, parent):
    e = bpy.data.objects.new(name, None); bpy.context.scene.collection.objects.link(e); e.parent = parent
    e.matrix_world = mathutils.Matrix.Translation(loc); return e
info = {}
for o in meshes:
    n = o.name.split('_')[0]; mn, mx = bb(o)
    o.name = n
    if n.startswith('Wheel'):
        c = mathutils.Vector([(mn[i] + mx[i]) / 2 for i in range(3)])
        name = 'Rad_' + ('V' if c.y > 0 else 'H') + ('L' if c.x < 0 else 'R')
        for v in o.data.vertices: v.co -= c
        e = leer(name, c, root); o.parent = e; o.matrix_parent_inverse.identity(); o.location = (0, 0, 0)
        info[name] = (c, (mx[2] - mn[2]) / 2)
    elif n == 'Handle':
        # Lenksäule: Mitte des Lenkers unten, Griffe an den Enden (äußere 4 cm)
        c = mathutils.Vector(((mn[0] + mx[0]) / 2, (mn[1] + mx[1]) / 2, mn[2]))
        for v in o.data.vertices: v.co -= c
        e = leer('Lenkung', c, root); o.parent = e; o.matrix_parent_inverse.identity(); o.location = (0, 0, 0)
        for seite, sx in (('Griff_L', -1), ('Griff_R', 1)):
            pts = [v.co for v in o.data.vertices if v.co.x * sx > (mx[0] - mn[0]) / 2 - 0.06]
            g = sum(pts, mathutils.Vector()) / len(pts)
            leer(seite, c + g, e)
        info['Lenkung'] = c
    else:
        o.parent = root
body = bpy.data.objects['Body']
seat = [v.co for v in body.data.vertices if abs(v.co.x) < 0.12 and -0.55 < v.co.y < 0.05]
sz = max(v.z for v in seat); sy = sum(v.y for v in seat if v.z > sz - 0.03) / max(1, len([v for v in seat if v.z > sz - 0.03]))
leer('Sitz', mathutils.Vector((0, sy, sz)), root)
for k, v in info.items(): print('KNOTEN', k, [round(x, 3) for x in (v[0] if isinstance(v, tuple) else v)], round(v[1], 3) if isinstance(v, tuple) else '')
print('SITZ', round(sy, 3), round(sz, 3))
allv = [o.matrix_world @ v.co for o in meshes for v in o.data.vertices]
print('MASSE', [round(max(v[i] for v in allv) - min(v[i] for v in allv), 3) for i in range(3)])
# Materialien: Basisfarbe 2K, matt (Quelle hat nur Basisfarbe)
for m in bpy.data.materials:
    if not m.use_nodes: continue
    for nd in m.node_tree.nodes:
        if nd.type == 'TEX_IMAGE' and nd.image and nd.image.size[0] > 2048: nd.image.scale(2048, 2048 * nd.image.size[1] // nd.image.size[0])
        if nd.type == 'BSDF_PRINCIPLED': nd.inputs['Roughness'].default_value = 0.72; nd.inputs['Metallic'].default_value = 0.0
for o in bpy.data.objects: o.select_set(True)
bpy.ops.export_scene.gltf(filepath=ziel, export_format='GLB', export_image_format='JPEG', export_jpeg_quality=88, export_morph=False, export_animations=False, use_selection=False)
sys.path.insert(0, os.path.dirname(__file__)); from glb_jpeg_strip import fix; fix(ziel)   # ICC-Profile raus (Asset-Test)
print('OK', ziel, os.path.getsize(ziel))
