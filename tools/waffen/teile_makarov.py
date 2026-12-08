"""Teilemodelle der Makarov für Rezepte aus Waffenteilen (Lord 8.12., Game Designer PR #36: game/data/waffenteile.json).
Schneidet Rahmen (mit Hahn und Abzug), Schlitten und Magazin als eigene glb aus makarov_pm.glb (Echtmaß, Material bleibt)
und baut Lauf (93,5 mm, 9x18) und Federsatz (Schlagbolzen, Schließfeder, Schlagfeder) als einfache Metallteile.
Ursprung je Teil in der Mitte der Unterseite (liegt auf dem Boden).
Aufruf: python teile_makarov.py <makarov_pm.glb> <zielordner>   (bpy als pip-Paket)"""
import sys, os, math, bpy, bmesh
from mathutils import Vector

src, dst = sys.argv[-2], sys.argv[-1]
os.makedirs(dst, exist_ok=True)


def reset():
    bpy.ops.wm.read_factory_settings(use_empty=True)


def ground(obs):
    """Teile zusammenfassen, Ursprung unten mittig, auf den Boden legen."""
    bpy.ops.object.select_all(action='DESELECT')
    for o in obs: o.select_set(True)
    bpy.context.view_layer.objects.active = obs[0]
    if len(obs) > 1: bpy.ops.object.join()
    o = bpy.context.view_layer.objects.active
    bpy.ops.object.transform_apply(location=True, rotation=True, scale=True)
    vs = [o.matrix_world @ v.co for v in o.data.vertices]
    lo = Vector((min(v.x for v in vs), min(v.y for v in vs), min(v.z for v in vs)))
    hi = Vector((max(v.x for v in vs), max(v.y for v in vs), max(v.z for v in vs)))
    c = Vector(((lo.x + hi.x) / 2, (lo.y + hi.y) / 2, lo.z))
    for v in o.data.vertices: v.co -= c
    return o, hi - lo


def export(o, name):
    bpy.ops.object.select_all(action='DESELECT'); o.select_set(True)
    o.name = name
    bpy.ops.export_scene.gltf(filepath=os.path.join(dst, name + '.glb'), use_selection=True, export_format='GLB',
                              export_yup=True, export_tangents=True, export_image_format='JPEG', export_jpeg_quality=90)


def cut(names, name, lay_flat=True):
    reset()
    bpy.ops.import_scene.gltf(filepath=src)
    keep = [o for o in bpy.data.objects if o.type == 'MESH' and o.name.split('.')[0] in names]
    for o in list(bpy.data.objects):
        if o.type == 'MESH' and o not in keep: bpy.data.objects.remove(o, do_unlink=True)
    for o in keep:
        o.parent and o.matrix_parent_inverse.identity()
        mw = o.matrix_world.copy(); o.parent = None; o.matrix_world = mw
    for o in list(bpy.data.objects):
        if o.type != 'MESH': bpy.data.objects.remove(o, do_unlink=True)
    if lay_flat:   # Pistolenteile liegen auf der Seite (Blender: Lauf entlang Y, Seite nach oben)
        for o in keep:
            o.rotation_mode = 'XYZ'
            o.matrix_world = __import__('mathutils').Matrix.Rotation(math.radians(90), 4, 'Y') @ o.matrix_world
    o, size = ground(keep)
    export(o, name)
    print('TEIL', name, 'mm', [round(x * 1000) for x in size], 'dreiecke', sum(len(p.vertices) - 2 for p in o.data.polygons))


def metal(name, rough=0.35):
    m = bpy.data.materials.new(name); m.use_nodes = True
    b = m.node_tree.nodes['Principled BSDF']
    b.inputs['Base Color'].default_value = (0.11, 0.115, 0.12, 1); b.inputs['Metallic'].default_value = 1.0
    b.inputs['Roughness'].default_value = rough
    return m


def lauf():
    reset()
    m = metal('lauf_stahl', 0.3)
    # Lauf 93,5 mm, außen 15 mm, Bohrung 9,2 mm, hinten Patronenlager-Ansatz 18 mm
    bpy.ops.mesh.primitive_cylinder_add(vertices=24, radius=0.0075, depth=0.0935, rotation=(0, math.radians(90), 0))
    a = bpy.context.object
    bpy.ops.mesh.primitive_cylinder_add(vertices=24, radius=0.009, depth=0.018, location=(-0.0378, 0, 0), rotation=(0, math.radians(90), 0))
    b = bpy.context.object
    bpy.ops.mesh.primitive_cylinder_add(vertices=24, radius=0.0046, depth=0.1, rotation=(0, math.radians(90), 0))
    bore = bpy.context.object
    for o in (a, b): o.data.materials.append(m)
    bpy.ops.object.select_all(action='DESELECT')
    bpy.context.view_layer.objects.active = a; b.select_set(True); a.select_set(True); bpy.ops.object.join()
    mod = a.modifiers.new('bohrung', 'BOOLEAN'); mod.object = bore; mod.operation = 'DIFFERENCE'
    bpy.ops.object.select_all(action='DESELECT'); a.select_set(True); bpy.context.view_layer.objects.active = a
    bpy.ops.object.modifier_apply(modifier='bohrung')
    bpy.data.objects.remove(bore, do_unlink=True)
    a.select_set(True); bpy.ops.object.shade_smooth()
    o, size = ground([a]); export(o, 'teil_pistole_lauf')
    print('TEIL teil_pistole_lauf mm', [round(x * 1000) for x in size])


def feder(r, draht, laenge, windungen, x0, y0, m):
    bm = bmesh.new()
    n = int(windungen * 16)
    pts = [Vector((x0 + laenge * i / n, y0 + r * math.cos(i / 16 * math.tau), r * math.sin(i / 16 * math.tau))) for i in range(n + 1)]
    cu = bpy.data.curves.new('feder', 'CURVE'); cu.dimensions = '3D'; cu.bevel_depth = draht; cu.bevel_resolution = 2
    sp = cu.splines.new('POLY'); sp.points.add(len(pts) - 1)
    for p, v in zip(sp.points, pts): p.co = (v.x, v.y, v.z, 1)
    o = bpy.data.objects.new('feder', cu); bpy.context.collection.objects.link(o)
    o.data.materials.append(m)
    bpy.context.view_layer.objects.active = o; o.select_set(True); bpy.ops.object.convert(target='MESH')
    bm.free()
    return bpy.context.view_layer.objects.active


def federsatz():
    reset()
    m = metal('feder_stahl', 0.45)
    obs = [feder(0.0055, 0.0006, 0.07, 14, 0, 0, m),        # Schließfeder (um den Lauf)
           feder(0.0025, 0.0005, 0.035, 10, 0, 0.022, m)]   # Schlagbolzenfeder
    # Schlagbolzen 52 mm, Kopf 4 mm, Spitze 1,5 mm
    bpy.ops.mesh.primitive_cone_add(vertices=16, radius1=0.002, radius2=0.00075, depth=0.052, location=(0.03, 0.04, 0), rotation=(0, math.radians(90), 0))
    pin = bpy.context.object; pin.data.materials.append(m); obs.append(pin)
    for o in obs: bpy.context.view_layer.objects.active = o
    bpy.ops.object.select_all(action='DESELECT')
    for o in obs: o.select_set(True)
    bpy.ops.object.shade_smooth()
    o, size = ground(obs); export(o, 'teil_federsatz')
    print('TEIL teil_federsatz mm', [round(x * 1000) for x in size])


cut({'Rahmen', 'Hahn', 'Abzugteil'}, 'teil_pistole_rahmen')
cut({'Schlitten'}, 'teil_pistole_schlitten')
cut({'Magazin'}, 'teil_pistole_magazin')
lauf()
federsatz()
