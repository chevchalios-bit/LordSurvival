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
# Reihe A: Nahtprobe Aussenecke: 3 Bloecke Front, Ecke, 3 Bloecke Seite (um 90 Grad gedreht), Krone oben
for j in range(3):
    for i in (-3, -2, -1): p("voll", i, j)
    p("ecke", 0, j)
    for k in (1, 2, 3): p("voll", 0, j, V, 0.0, k, math.pi / 2)
for i in (-3, -2, -1): p("krone", i, 3)
p("ecke", 0, 3) if False else p("krone", 0, 3)
for k in (1, 2, 3): p("krone", 0, 3, V, 0.0, k, math.pi / 2)
# Reihe B: Halb und Viertel auf Voll (x 3..5): Oberkante zeigt Bruchkante, Nachbar halb_links/rechts
for j in range(2):
    for i in (3, 4, 5): p("voll", i, j)
p("halb_unten", 3, 2); p("viertel_ul", 4, 2); p("viertel_ur", 5, 2)
p("halb_links", 6, 0); p("halb_rechts", 6, 1)
# Reihe C: Giebelpaar mit Krone (x 8..)
for j in range(3):
    for i in (8, 9, 10, 11): p("voll", i, j)
p("giebel_links", 8, 3); p("giebel_spitze", 9, 3) if False else p("voll", 9, 3); p("giebel_rechts", 11, 3); p("voll", 10, 3)
bpy.ops.mesh.primitive_plane_add(size=60, location=(4, 0, -0.01)); g = bpy.context.object
mt = bpy.data.materials.new("g"); mt.diffuse_color = (0.22, 0.2, 0.17, 1); mt.use_nodes = True; mt.node_tree.nodes["Principled BSDF"].inputs[0].default_value = (0.22, 0.2, 0.17, 1); mt.node_tree.nodes["Principled BSDF"].inputs[2].default_value = 0.95; g.data.materials.append(mt)
w = bpy.data.worlds.new("w"); w.use_nodes = True; w.node_tree.nodes["Background"].inputs[0].default_value = (0.80, 0.88, 0.97, 1); w.node_tree.nodes["Background"].inputs[1].default_value = 0.9; bpy.context.scene.world = w
sun = bpy.data.lights.new("s", "SUN"); sun.energy = 4.0; so = bpy.data.objects.new("s", sun); bpy.context.collection.objects.link(so); so.rotation_euler = (math.radians(62), 0, math.radians(-55))
sc = bpy.context.scene; sc.render.engine = "BLENDER_EEVEE"; sc.view_settings.view_transform = "Standard"; sc.render.resolution_x = 1600; sc.render.resolution_y = 900
def shot(name, loc, tgt, lens):
    cam = bpy.data.cameras.new(name); cam.lens = lens; co = bpy.data.objects.new(name, cam); bpy.context.collection.objects.link(co)
    co.location = loc; co.rotation_euler = (Vector(tgt) - Vector(loc)).to_track_quat("-Z", "Y").to_euler(); sc.camera = co
    sc.render.filepath = os.path.join(dst, name + ".png"); bpy.ops.render.render(write_still=True)
shot_names = []
def shot(name, loc, tgt, lens):
    cam = bpy.data.cameras.new(name); cam.lens = lens; co = bpy.data.objects.new(name, cam); bpy.context.collection.objects.link(co)
    co.location = loc; co.rotation_euler = (Vector(tgt) - Vector(loc)).to_track_quat("-Z", "Y").to_euler(); sc.camera = co
    sc.render.filepath = os.path.join(dst, name + ".png"); bpy.ops.render.render(write_still=True)
shot("naht_ecke", (4.2, -4.6, 2.4), (-0.4, 0.2, 1.4), 30)
shot("naht_ecke_nah", (2.2, -2.4, 1.9), (0.5, -0.5, 1.5), 36)
shot("naht_teile", (4.4, -5.0, 2.4), (4.4, 0.0, 1.5), 32)
shot("naht_giebel", (9.5, -6.5, 3.2), (9.5, 0.0, 2.6), 32)
