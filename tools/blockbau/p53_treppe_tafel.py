"""Vorschau Massivtreppe p53: je Zustand ein Lauf aus 3 Bloecken (unten Sockelform), dazu Rutschkante. Blender, KEIN Spielbild.
Aufruf: python p53_treppe_tafel.py <ziel.jpg> <glb-ordner> <arbeitsordner> <glb-ordner-alt>  (einspaltig, ALT/NEU, dazu Form massiv)"""
import os, subprocess, sys

BLENDER = r"C:\Program Files\Blender Foundation\Blender 5.3\blender.exe"
ICH = os.path.abspath(__file__)

if "--render" in sys.argv:
    import bpy, math, mathutils
    ordner, arbeit, stand = sys.argv[sys.argv.index("--render") + 1:]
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
    def lauf(formen, sfx, luecke=False):
        objs = set()
        for k, form in enumerate(formen):
            objs |= laden(form + "_1x1" + sfx, (0, k, k))
            if luecke:                                             # massiv: Vollkoerper darunter (Block ohne sichtbare Stufen)
                for h in range(k):
                    bpy.ops.mesh.primitive_cube_add(size=1, location=(0, k, h + 0.5)); o = bpy.context.object
                    m = bpy.data.materials.new("u"); m.use_nodes = True
                    m.node_tree.nodes["Principled BSDF"].inputs["Base Color"].default_value = (0.19, 0.175, 0.155, 1); o.data.materials.append(m); objs.add(o)
        return objs

    def weg(objs):
        for o in objs: bpy.data.objects.remove(o)

    if stand.startswith("BRUCH"):                                   # nur die grossen Ausbrueche, nah
        objs = laden("_1x1_beschaedigt", (0, 0, 0)); bild("gross", (0.2, -0.12, 0.40), 14, 40, 0.95, 55)
        bild("zweiter", (-0.28, 0.28, 0.80), -14, 40, 0.75, 55); bild("ganz", (0.0, -0.05, 0.55), 18, 34, 2.0, 55)
        sys.exit(0)
    objs = lauf(("_sockel", "", ""), ""); bild("heil_lauf", (0, 1.0, 1.45), 48, 12, 8.6, 55); weg(objs)
    for zust in ("verwittert", "beschaedigt"):
        objs = lauf(("_sockel", "", ""), "_" + zust); bild(zust + "_nah", (0.0, -0.05, 0.45), 18, 34, 1.9, 55); weg(objs)
    objs = laden("_kante_1x1_verwittert", (0, 0, 0)); bild("kante", (0, 0.0, 0.55), 20, 34, 2.2, 55); weg(objs)
    if stand == "NEU":
        for zust in ("heil", "verwittert", "beschaedigt"):
            objs = laden("_massiv_1x1" + ("" if zust == "heil" else "_" + zust), (0, 0, 0))
            bild("massiv_" + zust, (0.1, 0.0, 0.5), 55, 14, 3.1, 55); weg(objs)
        objs = lauf(("_massiv", "_massiv", "_massiv"), "_verwittert", True); bild("massiv_lauf", (0, 1.0, 1.45), 68, 8, 8.6, 55); weg(objs)
    sys.exit(0)

from PIL import Image, ImageDraw, ImageFont
ZIEL, GLB, ARBEIT, ALT = sys.argv[1:5]
NUR_BRUCH = "--bruch" in sys.argv
for stand, ordner in (("ALT", ALT), ("NEU", GLB)):
    os.makedirs(ARBEIT + "/" + stand, exist_ok=True)
    subprocess.run([BLENDER, "--factory-startup", "--disable-autoexec", "-b", "-P", ICH, "--", "--render", os.path.abspath(ordner), os.path.abspath(ARBEIT + "/" + stand), "BRUCH" if NUR_BRUCH else stand], check=True, stdout=subprocess.DEVNULL)
BILDER = [("%s, %s" % (t, st), "%s/%s.png" % (st, n)) for n, t in (("heil_lauf", "Lauf heil"), ("verwittert_nah", "verwittert nah"), ("beschaedigt_nah", "beschaedigt nah"), ("kante", "Rutschkante")) for st in ("ALT", "NEU")]
BILDER += [("NEU massiv heil: Wange mit Schalungsbild", "NEU/massiv_heil.png"), ("NEU massiv verwittert", "NEU/massiv_verwittert.png"),
           ("NEU massiv beschaedigt", "NEU/massiv_beschaedigt.png"), ("NEU massiv als Lauf (grau = Fuellblock darunter)", "NEU/massiv_lauf.png")]
if NUR_BRUCH:
    BILDER = [("%s, %s" % (t, st), "%s/%s.png" % (st, n)) for n, t in (("gross", "grosser Ausbruch"), ("zweiter", "zweiter Ausbruch"), ("ganz", "Block beschaedigt")) for st in ("ALT", "NEU")]
BR, BH_ = 480, 320
f = ImageFont.truetype("arial.ttf", 15); fett = ImageFont.truetype("arialbd.ttf", 17)
s = Image.new("RGB", (BR, 32 + len(BILDER) * (BH_ + 24)), (26, 26, 26)); d = ImageDraw.Draw(s)
d.text((8, 6), "Blender-Vorschau, kein Spielbild", font=fett, fill=(255, 210, 60))
for i, (t, n) in enumerate(BILDER):
    y = 32 + i * (BH_ + 24)
    d.text((8, y + 4), t, font=f, fill=(235, 235, 235)); s.paste(Image.open("%s/%s" % (ARBEIT, n)).convert("RGB").resize((BR, BH_), Image.LANCZOS), (0, y + 24))
s.save(ZIEL, quality=83)
