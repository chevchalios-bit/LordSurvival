"""Rendert einen Lochsatz: blender -b -P loch_render_blender.py -- <loch-ordner> <png-ordner> <satz> [zerstreu: Schutt-glb-ordner]"""
import bpy, sys, os, math, re, glob
from mathutils import Vector
a = sys.argv[sys.argv.index("--") + 1:]; src, dst, satz = a[0], a[1], a[2]; schutt = a[3] if len(a) > 3 else None; os.makedirs(dst, exist_ok=True)
bpy.ops.wm.read_factory_settings(use_empty=True)
def imp(p, loc, rot=0.0):
    before = set(bpy.data.objects); bpy.ops.import_scene.gltf(filepath=p)
    for o in [o for o in bpy.data.objects if o not in before]:
        if o.type == "MESH" and "col" in o.name.lower().split("_mesh")[-1]: o.hide_render = True
        if o.parent is None: o.rotation_euler[2] += rot; o.location = o.location + Vector(loc)
for p in glob.glob(os.path.join(src, f"*loch{satz}_*.glb")):
    m = re.search(r"loch\d+_(\d)(\d)_", p); imp(p, (int(m.group(1)), 0, int(m.group(2))))
if schutt:
    for (f, x, y, r) in [("schutt_gross_1x1_zerstoert", 2.4, -0.9, 0.3), ("schutt_mittel_1x1_beschaedigt", 1.2, -1.1, 1.0), ("schutt_mittel_1x1_zerstoert", 3.6, -0.9, 0.5), ("schutt_klein_1x1_beschaedigt", 2.0, -1.7, 2.0), ("schutt_klein_1x1_zerstoert", 3.1, -1.5, 4.0)]:
        imp(os.path.join(schutt, "ls_block_wandset_klinker_" + f + ".glb"), (x, y, 0), r)
bpy.ops.mesh.primitive_plane_add(size=60, location=(2.5, 0, -0.01)); g = bpy.context.object
mt = bpy.data.materials.new("g"); mt.use_nodes = True; mt.node_tree.nodes["Principled BSDF"].inputs[0].default_value = (0.22, 0.2, 0.17, 1); mt.node_tree.nodes["Principled BSDF"].inputs[2].default_value = 0.95; g.data.materials.append(mt)
w = bpy.data.worlds.new("w"); w.use_nodes = True; w.node_tree.nodes["Background"].inputs[0].default_value = (0.80, 0.88, 0.97, 1); w.node_tree.nodes["Background"].inputs[1].default_value = 0.9; bpy.context.scene.world = w
sun = bpy.data.lights.new("s", "SUN"); sun.energy = 4.0; so = bpy.data.objects.new("s", sun); bpy.context.collection.objects.link(so); so.rotation_euler = (math.radians(62), 0, math.radians(-55))
sc = bpy.context.scene; sc.render.engine = "BLENDER_EEVEE"; sc.view_settings.view_transform = "Standard"; sc.render.resolution_x = 1600; sc.render.resolution_y = 900
def shot(name, loc, tgt, lens):
    cam = bpy.data.cameras.new(name); cam.lens = lens; co = bpy.data.objects.new(name, cam); bpy.context.collection.objects.link(co)
    co.location = loc; co.rotation_euler = (Vector(tgt) - Vector(loc)).to_track_quat("-Z", "Y").to_euler(); sc.camera = co
    sc.render.filepath = os.path.join(dst, f"loch{satz}_{name}.png"); bpy.ops.render.render(write_still=True)
shot("weit", (4.5, -9.5, 3.4), (2.5, 0.0, 1.9), 32)
shot("nah", (2.6, -5.0, 2.2), (2.5, 0.0, 1.9), 30)
shot("schraeg", (-1.5, -4.0, 2.4), (2.5, 0.0, 1.9), 30)
