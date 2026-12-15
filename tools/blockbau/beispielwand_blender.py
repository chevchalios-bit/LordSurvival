"""Beispielwand aus den echten Klinker-GLBs: blender -b -P beispielwand_blender.py -- <glb-ordner> <png-ordner>"""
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
def wall(ox, grid):
    for (form, z, i, j) in grid: put(form, z, i, j, ox)
voll = lambda i, j, z=V: ("voll", z, i, j)
A = []
for j in range(4):
    for i in range(5):
        if j == 0 and i in (1, 2, 3): continue
        if j in (1, 2) and i in (1, 2, 3): continue
        if j == 1 and i in (0, 4): continue
        if j == 2 and i in (0, 4): continue
        A.append(("krone" if j == 3 else "voll", "beschaedigt" if (i + j) % 4 == 0 else V, i, j))
A += [("bruch_o_100_050", "beschaedigt", 1, 0), ("bruch_o_050_025", "zerstoert", 2, 0) if False else ("bruch_o_050_050", "zerstoert", 2, 0), ("bruch_o_050_100", "beschaedigt", 3, 0),
      ("bruch_s_l_050_075", "zerstoert", 0, 2), ("bruch_s_l_075_050", "beschaedigt", 0, 1) if False else ("bruch_s_l_025_050", "zerstoert", 0, 1),
      ("bruch_s_r_050_075", "beschaedigt", 4, 2), ("bruch_s_r_025_050", "zerstoert", 4, 1),
      ("bruch_u_025_050", "beschaedigt", 1, 2), ("bruch_u_050_025", "zerstoert", 2, 2), ("bruch_u_025_075", "beschaedigt", 3, 2)]
wall(0.0, A)
B = []
for j in range(3):
    for i in range(3):
        if (i, j) in ((1, 1), (1, 0), (1, 2), (0, 1), (2, 1)): continue
        B.append(("krone" if j == 2 else "voll", "beschaedigt" if (i, j) in ((0, 2), (2, 0)) else V, i, j))
B += [("bruch_o_025_075", "zerstoert", 1, 0), ("bruch_u_050_025", "beschaedigt", 1, 2), ("bruch_s_l_075_050", "zerstoert", 0, 1), ("bruch_s_r_050_075", "beschaedigt", 2, 1)]
wall(7.0, B)
for (f, z, x, y, r) in [("schutt_gross", "zerstoert", 2.0, -0.8, 0.3), ("schutt_mittel", "beschaedigt", 1.0, -0.9, 1.0), ("schutt_klein", "beschaedigt", 3.0, -1.2, 2.0),
                       ("schutt_mittel", "zerstoert", 3.8, -0.7, 0.5), ("schutt_klein", "verwittert", 1.9, -1.6, 4.0), ("schutt_gross", "beschaedigt", 7.7, -0.8, 1.2), ("schutt_klein", "zerstoert", 8.8, -1.0, 2.5)]:
    put(f, z, 0, 0, x, y, r)
bpy.ops.mesh.primitive_plane_add(size=60, location=(4, 0, -0.01)); g = bpy.context.object
mt = bpy.data.materials.new("g"); mt.diffuse_color = (0.22, 0.2, 0.17, 1); mt.use_nodes = True; mt.node_tree.nodes["Principled BSDF"].inputs[0].default_value = (0.22, 0.2, 0.17, 1); mt.node_tree.nodes["Principled BSDF"].inputs[2].default_value = 0.95; g.data.materials.append(mt)
w = bpy.data.worlds.new("w"); w.use_nodes = True; w.node_tree.nodes["Background"].inputs[0].default_value = (0.80, 0.88, 0.97, 1); w.node_tree.nodes["Background"].inputs[1].default_value = 0.9; bpy.context.scene.world = w
sun = bpy.data.lights.new("s", "SUN"); sun.energy = 4.0; so = bpy.data.objects.new("s", sun); bpy.context.collection.objects.link(so); so.rotation_euler = (math.radians(62), 0, math.radians(-55))
sc = bpy.context.scene; sc.render.engine = "BLENDER_EEVEE"; sc.view_settings.view_transform = "Standard"; sc.render.resolution_x = 1600; sc.render.resolution_y = 900
def shot(name, loc, tgt, lens):
    cam = bpy.data.cameras.new(name); cam.lens = lens; co = bpy.data.objects.new(name, cam); bpy.context.collection.objects.link(co)
    co.location = loc; co.rotation_euler = (Vector(tgt) - Vector(loc)).to_track_quat("-Z", "Y").to_euler(); sc.camera = co
    sc.render.filepath = os.path.join(dst, name + ".png"); bpy.ops.render.render(write_still=True)
shot("weit", (6.5, -11.0, 3.6), (4.6, 0.0, 1.7), 32)
shot("nah", (2.6, -5.2, 2.0), (2.2, 0.0, 1.8), 30)
