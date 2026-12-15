"""Rendert je GLB ein Vorschaubild (Blender 5.3 headless): blender -b -P vorschau_blender.py -- <glb-ordner> <png-ordner>"""
import bpy, sys, os, math, glob
from mathutils import Vector
a = sys.argv[sys.argv.index("--") + 1:]
src, dst = a[0], a[1]; os.makedirs(dst, exist_ok=True)
for p in sorted(glob.glob(os.path.join(src, "*.glb"))):
    bpy.ops.wm.read_factory_settings(use_empty=True)
    bpy.ops.import_scene.gltf(filepath=p)
    fr = os.environ.get("LS_FRAC"); clip = os.environ.get("LS_CLIP", "")
    if fr is not None:
        for ob in bpy.data.objects:
            ad = ob.animation_data
            if ad is None: continue
            for ac in bpy.data.actions:
                if clip in ac.name and ac.name.split("|")[0] == ob.name: ad.action = ac
        acs = [a for a in bpy.data.actions if clip in a.name]
        if acs:
            f0, f1 = acs[0].frame_range; bpy.context.scene.frame_set(int(f0 + float(fr) * (f1 - f0) + 0.5)); bpy.context.view_layer.update()
    objs = [o for o in bpy.context.scene.objects if o.type == "MESH" and "col" not in o.name.lower().split("_mesh")[-1]]
    for o in bpy.context.scene.objects:
        if o.type == "MESH" and "col" in o.name.lower().split("_mesh")[-1]: o.hide_render = True
    pts = [o.matrix_world @ Vector(c) for o in objs for c in o.bound_box]
    lo = Vector((min(p.x for p in pts), min(p.y for p in pts), min(p.z for p in pts))); hi = Vector((max(p.x for p in pts), max(p.y for p in pts), max(p.z for p in pts)))
    c = (lo + hi) / 2; r = max((hi - lo).length, 0.5)
    w = bpy.data.worlds.new("w"); w.use_nodes = True; w.node_tree.nodes["Background"].inputs[0].default_value = (0.55, 0.6, 0.65, 1); w.node_tree.nodes["Background"].inputs[1].default_value = 0.9
    bpy.context.scene.world = w
    sun = bpy.data.lights.new("s", "SUN"); sun.energy = 3.0; so = bpy.data.objects.new("s", sun); bpy.context.collection.objects.link(so); so.rotation_euler = (math.radians(50), 0, math.radians(35))
    if os.environ.get("LS_STREIF"):   # Streiflicht: flach von links, damit Relief/Welle lesbar wird; Himmel dunkler
        sun.energy = 4.5; so.rotation_euler = (math.radians(72), 0, math.radians(-62)); w.node_tree.nodes["Background"].inputs[0].default_value = (0.80, 0.88, 0.97, 1); w.node_tree.nodes["Background"].inputs[1].default_value = 0.8
    # Blender: glTF +Z (vorn) = Blender -Y; Kamera schraeg von vorn-rechts-oben
    cam = bpy.data.cameras.new("c"); cam.lens = 45; co = bpy.data.objects.new("c", cam); bpy.context.collection.objects.link(co)
    d = Vector((0.9, -1.1, float(os.environ.get("LS_ELEV", "0.55")))).normalized(); co.location = c + d * r * 1.9
    co.rotation_euler = (c - co.location).to_track_quat("-Z", "Y").to_euler(); bpy.context.scene.camera = co
    sc = bpy.context.scene; sc.render.engine = "BLENDER_EEVEE"; sc.render.resolution_x = sc.render.resolution_y = int(os.environ.get("LS_RES", "640"))
    sc.render.filepath = os.path.join(dst, os.path.basename(p)[:-4] + ".png"); sc.view_settings.view_transform = "Standard"
    bpy.ops.render.render(write_still=True)
    print("OK", os.path.basename(p), flush=True)
