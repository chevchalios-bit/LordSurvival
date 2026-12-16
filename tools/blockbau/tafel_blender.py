"""Blender-Seite der Vergleichstafel: dieselbe Szene (klinker_naht.tscn) und dieselbe Kamera wie im Spiel-Spielbild.
Aufruf: blender -b -P tafel_blender.py -- <glb-ordner> <tscn> <png-ordner>   (Godot-Koordinaten werden nach Blender gewandelt: (x,y,z) -> (x,-z,y), FOV 80 vertikal)"""
import bpy, sys, os, re, math
from mathutils import Vector
src, tscn, dst = sys.argv[sys.argv.index("--") + 1:][:3]; os.makedirs(dst, exist_ok=True)
bpy.ops.wm.read_factory_settings(use_empty=True)
txt = open(tscn, encoding="utf-8").read()
ids = {m.group(2): os.path.basename(m.group(1)) for m in re.finditer(r'path="([^"]+)" id="(\d+)"', txt)}
for m in re.finditer(r'instance=ExtResource\("(\d+)"\)\]\s*transform = Transform3D\(([^)]*)\)', txt):
    v = [float(a) for a in m.group(2).split(",")]; ang = math.atan2(v[2], v[0])   # c,0,s,...
    before = set(bpy.data.objects); bpy.ops.import_scene.gltf(filepath=os.path.join(src, ids[m.group(1)]))
    for o in [o for o in bpy.data.objects if o not in before]:
        if "col" in o.name.lower().split("_mesh")[-1]: o.hide_render = True
        if o.parent is None:
            o.rotation_mode = "XYZ"; o.rotation_euler[2] += ang
            o.location = Vector((v[9], -v[11], v[10])) + o.location
bpy.ops.mesh.primitive_plane_add(size=80, location=(6, 0, -0.01)); g = bpy.context.object
mt = bpy.data.materials.new("g"); mt.use_nodes = True; mt.node_tree.nodes["Principled BSDF"].inputs[0].default_value = (0.16, 0.26, 0.08, 1); g.data.materials.append(mt)
w = bpy.data.worlds.new("w"); w.use_nodes = True; w.node_tree.nodes["Background"].inputs[0].default_value = (0.55, 0.68, 0.88, 1); w.node_tree.nodes["Background"].inputs[1].default_value = 1.0; bpy.context.scene.world = w
sun = bpy.data.lights.new("s", "SUN"); sun.energy = 3.5; so = bpy.data.objects.new("s", sun); bpy.context.collection.objects.link(so); so.rotation_euler = (math.radians(55), 0, math.radians(35))
sc = bpy.context.scene; sc.render.engine = "BLENDER_EEVEE"; sc.view_settings.view_transform = "Standard"; sc.render.resolution_x = 1600; sc.render.resolution_y = 900
def shot(name, loc, tgt):
    cam = bpy.data.cameras.new(name); cam.sensor_fit = "VERTICAL"; cam.angle_y = math.radians(80); co = bpy.data.objects.new(name, cam); bpy.context.collection.objects.link(co)
    L = Vector((loc[0], -loc[2], loc[1])); T = Vector((tgt[0], -tgt[2], tgt[1]))
    co.location = L; co.rotation_euler = (T - L).to_track_quat("-Z", "Y").to_euler(); sc.camera = co
    sc.render.filepath = os.path.join(dst, "blender_" + name + ".png"); bpy.ops.render.render(write_still=True)
shot("aussenecke", (3.6, 1.7, 4.6), (0, 1.6, 0))
shot("innenecke", (9.5, 1.7, 5.2), (7, 1.6, 1.2))
shot("giebel", (15.6, 2.0, 4.2), (13.5, 3.0, 0))
shot("wandende", (6.4, 1.5, 5.4), (6, 1.4, 3.5))
shot("innenecke_nah", (8.2, 1.3, 2.6), (6.6, 1.5, 0.6))
