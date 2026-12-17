"""Vorschau Fussabschluss der duennen Wandsets (p47), ALT neben NEU, einspaltig. Blender ohne Spiel-Shader, KEIN Spielbild.
Aufruf: python p47_sockel_tafel.py <ziel.jpg> <glb-ordner-alt> <glb-ordner-neu> <arbeitsordner>"""
import os, subprocess, sys

BLENDER = r"C:\Program Files\Blender Foundation\Blender 5.3\blender.exe"
ICH = os.path.abspath(__file__)

if "--render" in sys.argv:
    import bpy, math, mathutils
    ordner, art, aus = sys.argv[sys.argv.index("--render") + 1:]
    bpy.ops.wm.read_factory_settings(use_empty=True); sc = bpy.context.scene
    for x, y, form in [(x, 0, "sockel") for x in (-1, 0, 1)] + [(x, 1, "voll") for x in (-1, 0, 1)]:
        vor = set(bpy.data.objects)
        bpy.ops.import_scene.gltf(filepath="%s/ls_block_wandset_%s_%s_1x1.glb" % (ordner, art, form))
        for o in set(bpy.data.objects) - vor:
            if "-col" in o.name: o.hide_render = True
            if o.parent is None: o.location.x += x; o.location.z += y
    me = bpy.data.meshes.new("b"); me.from_pydata([(-6, -6, 0), (6, -6, 0), (6, 4, 0), (-6, 4, 0)], [], [(0, 1, 2, 3)])
    m = bpy.data.materials.new("b"); m.use_nodes = True
    m.node_tree.nodes["Principled BSDF"].inputs["Base Color"].default_value = (0.09, 0.07, 0.045, 1); me.materials.append(m)
    sc.collection.objects.link(bpy.data.objects.new("b", me))
    li = bpy.data.lights.new("s", "SUN"); li.energy = 3.0; li.angle = 0.02
    lo = bpy.data.objects.new("s", li); sc.collection.objects.link(lo); lo.rotation_euler = (math.radians(46), math.radians(-30), 0)
    w = bpy.data.worlds.new("w"); sc.world = w; w.use_nodes = True
    bg = w.node_tree.nodes["Background"]; bg.inputs[0].default_value = (0.45, 0.50, 0.58, 1); bg.inputs[1].default_value = 0.9
    sc.render.engine = "CYCLES"; sc.cycles.samples = 40; sc.cycles.use_denoising = True
    sc.render.resolution_x = 720; sc.render.resolution_y = 360; sc.view_settings.view_transform = "Standard"
    cam = bpy.data.cameras.new("c"); cam.lens = 55; co = bpy.data.objects.new("c", cam); sc.collection.objects.link(co); sc.camera = co
    ziel = mathutils.Vector((0.15, -0.5, 0.33)); wi, e = math.radians(22), math.radians(9)
    co.location = ziel + mathutils.Vector((math.sin(wi) * math.cos(e), -math.cos(wi) * math.cos(e), math.sin(e))) * 2.0
    co.rotation_euler = (ziel - co.location).to_track_quat("-Z", "Y").to_euler()
    sc.render.filepath = aus; bpy.ops.render.render(write_still=True)
    sys.exit(0)

from PIL import Image, ImageDraw, ImageFont
ZIEL, ALT, NEU, ARBEIT = sys.argv[1:5]
os.makedirs(ARBEIT, exist_ok=True)
f = ImageFont.truetype("arial.ttf", 17); fett = ImageFont.truetype("arialbd.ttf", 18)
bilder = []
for art, titel in (("holz", "Holz"), ("wellblech", "Wellblech")):
    for stand, ordner in (("ALT", ALT), ("NEU", NEU)):
        aus = "%s/%s_%s.png" % (ARBEIT, art, stand)
        subprocess.run([BLENDER, "--factory-startup", "--disable-autoexec", "-b", "-P", ICH, "--", "--render", os.path.abspath(ordner), art, os.path.abspath(aus)], check=True, stdout=subprocess.DEVNULL)
        bilder.append(("%s, Sockelblock %s (2 m Abstand, heil)" % (titel, stand), aus))
s = Image.new("RGB", (720, 32 + len(bilder) * 386), (26, 26, 26)); d = ImageDraw.Draw(s)
d.text((8, 6), "Blender-Vorschau, kein Spielbild (ohne Spiel-Shader)", font=fett, fill=(255, 210, 60))
for i, (t, p) in enumerate(bilder):
    y = 32 + i * 386
    d.text((8, y + 4), t, font=f, fill=(235, 235, 235)); s.paste(Image.open(p).convert("RGB"), (0, y + 26))
s.save(ZIEL, quality=85)
