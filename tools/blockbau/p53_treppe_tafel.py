"""Vorschau Massivtreppe p53: je Zustand ein Lauf aus 3 Bloecken (unten Sockelform), dazu Rutschkante. Blender, KEIN Spielbild.
Aufruf: python p53_treppe_tafel.py <ziel.jpg> <glb-ordner> <arbeitsordner>"""
import os, subprocess, sys

BLENDER = r"C:\Program Files\Blender Foundation\Blender 5.3\blender.exe"
ICH = os.path.abspath(__file__)

if "--render" in sys.argv:
    import bpy, math, mathutils
    ordner, arbeit = sys.argv[sys.argv.index("--render") + 1:]
    bpy.ops.wm.read_factory_settings(use_empty=True); sc = bpy.context.scene

    def laden(name, pos):
        vor = set(bpy.data.objects)
        bpy.ops.import_scene.gltf(filepath="%s/ls_block_treppe_massiv_beton%s.glb" % (ordner, name))
        neu = set(bpy.data.objects) - vor
        for o in neu:
            if "-col" in o.name: o.hide_render = True
            if o.parent is None: o.location = mathutils.Vector(pos) + o.location
        return neu

    def flaeche(farbe, pts):
        me = bpy.data.meshes.new("f"); me.from_pydata(pts, [], [(0, 1, 2, 3)])
        m = bpy.data.materials.new("f"); m.use_nodes = True
        b = m.node_tree.nodes["Principled BSDF"]; b.inputs["Base Color"].default_value = (*farbe, 1); b.inputs["Roughness"].default_value = 0.95
        me.materials.append(m); sc.collection.objects.link(bpy.data.objects.new("f", me))

    flaeche((0.08, 0.065, 0.045), [(-8, -8, 0), (8, -8, 0), (8, 8, 0), (-8, 8, 0)])
    li = bpy.data.lights.new("s", "SUN"); li.energy = 3.0; li.angle = 0.02
    lo = bpy.data.objects.new("s", li); sc.collection.objects.link(lo); lo.rotation_euler = (math.radians(42), math.radians(34), 0)
    w = bpy.data.worlds.new("w"); sc.world = w; w.use_nodes = True
    bg = w.node_tree.nodes["Background"]; bg.inputs[0].default_value = (0.45, 0.50, 0.58, 1); bg.inputs[1].default_value = 0.9
    sc.render.engine = "CYCLES"; sc.cycles.samples = 40; sc.cycles.use_denoising = True
    sc.view_settings.view_transform = "Standard"
    cam = bpy.data.cameras.new("c"); co = bpy.data.objects.new("c", cam); sc.collection.objects.link(co); sc.camera = co

    def bild(datei, ziel, winkel, elev, abstand, brenn, breite=720, hoehe=480):
        z = mathutils.Vector(ziel); wi, e = math.radians(winkel), math.radians(elev)
        cam.lens = brenn
        co.location = z + mathutils.Vector((math.sin(wi) * math.cos(e), -math.cos(wi) * math.cos(e), math.sin(e))) * abstand
        co.rotation_euler = (z - co.location).to_track_quat("-Z", "Y").to_euler()
        sc.render.resolution_x, sc.render.resolution_y = breite, hoehe
        sc.render.filepath = "%s/%s.png" % (arbeit, datei); bpy.ops.render.render(write_still=True)

    # Lauf: unten Blockfront bei y=-0,5 (Blender), je Block 1 m hinauf und 1 m nach hinten
    for zust in ("heil", "verwittert", "beschaedigt"):
        sfx = "" if zust == "heil" else "_" + zust
        objs = set()
        for k, form in enumerate(("_sockel", "", "")):
            objs |= laden(form + "_1x1" + sfx, (0, k, k))
        bild(zust + "_lauf", (0, 1.0, 1.45), 48, 12, 8.6, 55)
        bild(zust + "_nah", (0.0, -0.05, 0.45), 18, 34, 1.9, 55)
        if zust == "heil":
            bild(zust + "_seite", (0, 1.0, 1.5), 90, 0, 8.6, 55)
        for o in objs: bpy.data.objects.remove(o)
    objs = laden("_kante_1x1_verwittert", (0, 0, 0))
    bild("kante", (0, 0.0, 0.55), 20, 34, 2.2, 55)
    sys.exit(0)

from PIL import Image, ImageDraw, ImageFont
ZIEL, GLB, ARBEIT = sys.argv[1:4]
os.makedirs(ARBEIT, exist_ok=True)
subprocess.run([BLENDER, "--factory-startup", "--disable-autoexec", "-b", "-P", ICH, "--", "--render", os.path.abspath(GLB), os.path.abspath(ARBEIT)], check=True, stdout=subprocess.DEVNULL)
BILDER = [("heil_lauf", "heil (gebraucht): 3 Bloecke, unten Sockelform, oben freie Untersicht"), ("heil_seite", "heil: Seitenansicht, 5 Stufen 20/20 je Block"),
          ("heil_nah", "heil nah"), ("verwittert_lauf", "verwittert"), ("verwittert_nah", "verwittert nah"), ("beschaedigt_lauf", "beschaedigt"),
          ("beschaedigt_nah", "beschaedigt nah"), ("kante", "Variante mit Rutschkante (verwittert)")]
f = ImageFont.truetype("arial.ttf", 17); fett = ImageFont.truetype("arialbd.ttf", 18)
s = Image.new("RGB", (720, 32 + len(BILDER) * 506), (26, 26, 26)); d = ImageDraw.Draw(s)
d.text((8, 6), "Massivtreppe-MUSTER p53 - Blender-Vorschau, kein Spielbild", font=fett, fill=(255, 210, 60))
for i, (n, t) in enumerate(BILDER):
    y = 32 + i * 506
    d.text((8, y + 4), t, font=f, fill=(235, 235, 235)); s.paste(Image.open("%s/%s.png" % (ARBEIT, n)).convert("RGB"), (0, y + 26))
s.save(ZIEL, quality=83)
