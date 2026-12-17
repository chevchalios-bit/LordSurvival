"""Vorschau (Blender Cycles, kein Spielbild), einspaltig: blender --factory-startup -b -P p50_tafel.py -- <arbeitsordner> <zeile> ...
zeile = "Beschriftung;glb;winkel_grad;abstand;hoehe_ziel" ; rendert nur die Einzelbilder, Zusammensetzen mit p50_tafel_zusammen.py"""
import bpy, math, sys, mathutils

ordner, *zeilen = sys.argv[sys.argv.index("--") + 1:]
for n, z in enumerate(zeilen):
    _, glb, winkel, abstand, ziel_h, *ziel_x = z.split(";")
    bpy.ops.wm.read_factory_settings(use_empty=True)
    bpy.ops.import_scene.gltf(filepath=glb)
    for o in bpy.context.scene.objects:
        if "-col" in o.name: o.hide_render = True
    sc = bpy.context.scene
    ziel = mathutils.Vector((float(ziel_x[0]) if ziel_x else 0.0, -0.4, float(ziel_h)))
    w = math.radians(float(winkel))
    cam = bpy.data.cameras.new("c"); cam.lens = 70
    co = bpy.data.objects.new("c", cam); sc.collection.objects.link(co)
    co.location = ziel + mathutils.Vector((math.sin(w), -math.cos(w), 0.22)) * float(abstand)
    co.rotation_euler = (ziel - co.location).to_track_quat("-Z", "Y").to_euler(); sc.camera = co
    li = bpy.data.lights.new("s", "SUN"); li.energy = 3.5; li.angle = 0.02
    lo = bpy.data.objects.new("s", li); sc.collection.objects.link(lo); lo.rotation_euler = (math.radians(42), math.radians(-35), 0)
    welt = bpy.data.worlds.new("w"); sc.world = welt; welt.use_nodes = True
    welt.node_tree.nodes["Background"].inputs[0].default_value = (0.35, 0.40, 0.48, 1); welt.node_tree.nodes["Background"].inputs[1].default_value = 0.8
    sc.render.engine = "CYCLES"; sc.cycles.samples = 48; sc.cycles.use_denoising = True
    sc.render.resolution_x = 480; sc.render.resolution_y = 420
    sc.view_settings.view_transform = "Standard"
    sc.render.filepath = "%s/z%d.png" % (ordner, n)
    bpy.ops.render.render(write_still=True)
