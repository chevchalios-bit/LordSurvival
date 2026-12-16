"""Tafel fuer P30: mehrere GLB nebeneinander (Cycles CPU), 1,80-m-Masstabsfigur, Beschriftung per PIL.
Aufruf: python p30_tafel.py <aus.png> <breite_px> <hoehe_px> <glb1> [<glb2> ...]  (env LS_ELEV Grad, LS_AZ Grad, LS_SAMPLES, LS_FIGUR=0/1, LS_NAH=x0,y0,x1,y1 Ausschnitt)"""
import bpy, sys, os, math
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import p30_zustaende as Z
from mathutils import Vector

argv = sys.argv[sys.argv.index("--") + 1:] if "--" in sys.argv else sys.argv[1:]
aus, W, H, glbs = argv[0], int(argv[1]), int(argv[2]), argv[3:]
bpy.ops.wm.read_factory_settings(use_empty=True)
sc = bpy.context.scene
sc.render.engine = "CYCLES"; sc.cycles.device = "CPU"; sc.cycles.samples = int(os.environ.get("LS_SAMPLES", "64"))
sc.cycles.use_denoising = True
sc.render.resolution_x, sc.render.resolution_y = W, H
sc.view_settings.view_transform = "AgX"; sc.view_settings.look = "AgX - Medium High Contrast"
wo = bpy.data.worlds.new("w"); sc.world = wo; wo.use_nodes = True
wo.node_tree.nodes["Background"].inputs[0].default_value = (0.62, 0.66, 0.72, 1); wo.node_tree.nodes["Background"].inputs[1].default_value = 0.55

x = 0.0; gap = 0.5; spalten = []
for g in glbs:
    vor = set(bpy.data.objects)
    vorher = set(bpy.data.actions)
    bpy.ops.import_scene.gltf(filepath=g)
    Z.ruhelage([a for a in bpy.data.actions if a not in vorher])   # Behaelter mit Clips: Ruhelage = zu
    neu = [o for o in bpy.data.objects if o not in vor]
    for o in neu:
        if o.name.endswith("colonly"): o.hide_render = True
    ms = [o for o in neu if o.type == "MESH" and not o.hide_render]
    bpy.context.view_layer.update()
    vs = [o.matrix_world @ Vector(c) for o in ms for c in o.bound_box]
    lo = Vector((min(v.x for v in vs), min(v.y for v in vs), min(v.z for v in vs))); hi = Vector((max(v.x for v in vs), max(v.y for v in vs), max(v.z for v in vs)))
    root = [o for o in neu if o.parent is None]
    for r in root: r.location.x += x - lo.x; r.location.z += float(os.environ.get('LS_HEBEN', '0'))
    spalten.append((x, x + hi.x - lo.x, hi.z, os.path.basename(g)[:-4]))
    x += (hi.x - lo.x) + gap
breite = x - gap
# Masstabsfigur 1,80 m (Kapsel) links daneben
if os.environ.get("LS_FIGUR", "1") == "1":
    bpy.ops.mesh.primitive_cylinder_add(radius=0.2, depth=1.8, location=(-0.6, 0.3, 0.9))
    f = bpy.context.object; mf = bpy.data.materials.new("figur"); mf.use_nodes = True; mf.node_tree.nodes["Principled BSDF"].inputs["Base Color"].default_value = (0.08, 0.09, 0.11, 1); f.data.materials.append(mf)
    lx0 = -0.9
else:
    lx0 = 0
bpy.ops.mesh.primitive_plane_add(size=200, location=(0, 0, 0))
bm = bpy.data.materials.new("boden"); bm.use_nodes = True; bm.node_tree.nodes["Principled BSDF"].inputs["Base Color"].default_value = (0.36, 0.36, 0.37, 1)
bm.node_tree.nodes["Principled BSDF"].inputs["Roughness"].default_value = 0.9; bpy.context.object.data.materials.append(bm)
hmax = max(s[2] for s in spalten)
mitte = Vector(((lx0 + breite) / 2, 0, hmax * 0.45 + float(os.environ.get('LS_HEBEN', '0'))))
el = math.radians(float(os.environ.get("LS_ELEV", "18"))); az = math.radians(float(os.environ.get("LS_AZ", "-28")))
cam = bpy.data.objects.new("cam", bpy.data.cameras.new("cam")); sc.collection.objects.link(cam); sc.camera = cam
cam.data.lens = 50
cam.data.sensor_fit = "HORIZONTAL"
ax = cam.data.angle_x; ay = 2 * math.atan(math.tan(ax / 2) * H / W)
dist = max((breite - lx0) * 1.1 / (2 * math.tan(ax / 2)), max(hmax, 1.8) * 1.25 / (2 * math.tan(ay / 2)))
d = Vector((math.sin(az) * math.cos(el), -math.cos(az) * math.cos(el), math.sin(el)))
cam.location = mitte + d * dist
cam.rotation_euler = (mitte - cam.location).to_track_quat("-Z", "Y").to_euler()
sun = bpy.data.objects.new("sun", bpy.data.lights.new("sun", "SUN")); sc.collection.objects.link(sun)
sun.data.energy = 3.2; sun.data.angle = math.radians(3); sun.rotation_euler = (math.radians(50), math.radians(12), math.radians(-35))
fill = bpy.data.objects.new("fill", bpy.data.lights.new("fill", "AREA")); sc.collection.objects.link(fill)
fill.data.energy = 300; fill.data.size = 4; fill.location = mitte + Vector((3, -4, 3)); fill.rotation_euler = (mitte - fill.location).to_track_quat("-Z", "Y").to_euler()
nah = os.environ.get("LS_NAH")
if nah:
    x0, y0, x1, y1 = map(float, nah.split(","))
    sc.render.use_border = True; sc.render.use_crop_to_border = True
    sc.render.border_min_x, sc.render.border_min_y, sc.render.border_max_x, sc.render.border_max_y = x0, y0, x1, y1
sc.render.filepath = aus
bpy.ops.render.render(write_still=True)
# Beschriftung: Spaltennamen unten
from bpy_extras.object_utils import world_to_camera_view
pos = []
for (a, b, h, n) in spalten:
    p = world_to_camera_view(sc, cam, Vector(((a + b) / 2, 0, -0.05)))
    pos.append((p.x, 1 - p.y, n))
import json
json.dump(pos, open(aus + ".labels.json", "w"))
