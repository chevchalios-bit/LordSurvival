"""Nahtprobe (Lord 15.12. 21:21): Ecke, Halb/Viertel, Giebel nebeneinander: blender -b -P nahtprobe_blender.py -- <glb-ordner> <png-ordner>"""
import bpy, sys, os, math
from mathutils import Vector
src, dst = sys.argv[sys.argv.index("--") + 1:][:2]; os.makedirs(dst, exist_ok=True)
bpy.ops.wm.read_factory_settings(use_empty=True)
def put(form, zust, i, j, ox=0.0, dy=0.0, rot=0.0):
    n = f"ls_block_wandset_klinker_{form}_1x1" + ("" if zust == "heil" else "_" + zust) + ".glb"
    before = set(bpy.data.objects); bpy.ops.import_scene.gltf(filepath=os.path.join(src, n))
    new = [o for o in bpy.data.objects if o not in before]
    for o in new:
        if "col" in o.name.lower().split("_mesh")[-1]: o.hide_render = True; o.hide_viewport = True
        if o.parent is None:
            o.rotation_mode = "XYZ"; o.rotation_euler[2] += rot
            o.location = o.location + Vector((ox + i, dy, j))
V = "verwittert"
def p(form, i, j, z=V, ox=0.0, dy=0.0, rot=0.0): put(form, z, i, j, ox, dy, rot)
# A: Aussenecke (x -3..0, Seitenwand y 1..3 um +90 Grad), Krone oben
for j in range(3):
    for i in (-3, -2, -1): p("voll", i, j)
    p("ecke", 0, j)
    for k in (1, 2, 3): p("voll", 0, j, V, 0.0, k, math.pi / 2)
for i in (-3, -2, -1): p("krone", i, 3)
p("krone", 0, 3)
for k in (1, 2, 3): p("krone", 0, 3, V, 0.0, k, math.pi / 2)
# B: Innenecke (Wand A x 5..8 an y=0, Wand B zeigt zum Betrachter, y -1..-3, um -90 Grad), Krone oben
OX = 6.0
for j in range(3):
    for i in (0, 1, 2): p("voll", i, j, V, OX)
    for k in (-1, -2, -3): p("voll", 0, j, V, OX - 0.0, k, math.pi / 2)
for i in (0, 1, 2): p("krone", i, 3, V, OX)
for k in (-1, -2, -3): p("krone", 0, 3, V, OX, k, math.pi / 2)
# C: Stoss mit Halb/Viertel wie gemauert: Voll-Mauer bis 2 Lagen, oben unregelmaessiger Abschluss (halb_unten auf Voll)
OX2 = 12.0
for j in range(2):
    for i in (0, 1, 2, 3): p("voll", i, j, V, OX2)
p("halb_unten", 0, 2, V, OX2); p("halb_unten", 1, 2, V, OX2); p("halb_unten", 2, 2, V, OX2); p("voll", 3, 2, V, OX2); p("halb_unten", 3, 3, V, OX2)
# D: Giebel: 2 Bloecke breit, Peak in der Mitte, drunter Voll
OX3 = 17.0
for j in range(3):
    for i in (0, 1): p("voll", i, j, V, OX3)
p("giebel_rechts", 0, 3, V, OX3); p("giebel_links", 1, 3, V, OX3)
bpy.ops.mesh.primitive_plane_add(size=60, location=(4, 0, -0.01)); g = bpy.context.object
mt = bpy.data.materials.new("g"); mt.diffuse_color = (0.22, 0.2, 0.17, 1); mt.use_nodes = True; mt.node_tree.nodes["Principled BSDF"].inputs[0].default_value = (0.22, 0.2, 0.17, 1); mt.node_tree.nodes["Principled BSDF"].inputs[2].default_value = 0.95; g.data.materials.append(mt)
w = bpy.data.worlds.new("w"); w.use_nodes = True; w.node_tree.nodes["Background"].inputs[0].default_value = (0.80, 0.88, 0.97, 1); w.node_tree.nodes["Background"].inputs[1].default_value = 0.9; bpy.context.scene.world = w
sun = bpy.data.lights.new("s", "SUN"); sun.energy = 4.0; so = bpy.data.objects.new("s", sun); bpy.context.collection.objects.link(so); so.rotation_euler = (math.radians(62), 0, math.radians(-55))
sc = bpy.context.scene; sc.render.engine = "BLENDER_EEVEE"; sc.view_settings.view_transform = "Standard"; sc.render.resolution_x = 1600; sc.render.resolution_y = 900
def shot(name, loc, tgt, lens):
    cam = bpy.data.cameras.new(name); cam.lens = lens; co = bpy.data.objects.new(name, cam); bpy.context.collection.objects.link(co)
    co.location = loc; co.rotation_euler = (Vector(tgt) - Vector(loc)).to_track_quat("-Z", "Y").to_euler(); sc.camera = co
    sc.render.filepath = os.path.join(dst, name + ".png"); bpy.ops.render.render(write_still=True)
def shot(name, loc, tgt, lens):
    cam = bpy.data.cameras.new(name); cam.lens = lens; co = bpy.data.objects.new(name, cam); bpy.context.collection.objects.link(co)
    co.location = loc; co.rotation_euler = (Vector(tgt) - Vector(loc)).to_track_quat("-Z", "Y").to_euler(); sc.camera = co
    sc.render.filepath = os.path.join(dst, name + ".png"); bpy.ops.render.render(write_still=True)
shot("naht_aussenecke", (3.2, -3.6, 2.2), (-0.3, 0.0, 1.5), 34)
shot("naht_ecke_nah1m", (1.9, -1.4, 1.3), (0.3, 0.3, 1.2), 42)
shot("naht_ecke_fern6m", (5.2, -4.6, 1.9), (0.0, 0.8, 1.4), 34)
shot("naht_innenecke", (OX + 3.2, -4.4, 2.2), (OX - 0.3, -0.4, 1.5), 34)
shot("naht_stoss", (OX2 + 1.6, -4.0, 2.2), (OX2 + 1.6, 0.0, 1.9), 32)
shot("naht_giebel", (OX3 + 0.5, -5.4, 3.4), (OX3 + 0.5, 0.0, 3.0), 32)
# Streiflicht-Nahbild: Sonne flach von links (Normalmap muss wirken)
sun.energy = 5.0; so.rotation_euler = (math.radians(80), 0, math.radians(-78))
shot("naht_streiflicht", (-1.6, -2.0, 1.7), (-1.0, 0.0, 1.5), 38)
