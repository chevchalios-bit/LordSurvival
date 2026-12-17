"""Vorschautafel p54 Lueftungsgitter (Blender Cycles, KEIN Spielbild). Die Wand um die Zelle ist nur Kulisse.
Aufruf: python p54_gitter_tafel.py <ziel.jpg> <glb-ordner> <arbeitsordner>"""
import os, subprocess, sys

BLENDER = r"C:\Program Files\Blender Foundation\Blender 5.3\blender.exe"
ICH = os.path.abspath(__file__)
VAR = (("alu", "Alu"), ("verzinkt", "verzinkt"), ("lackiert", "lackiert"))
ZUST = (("", "heil"), ("_verwittert", "verwittert"), ("_beschaedigt", "beschaedigt"), ("_zerstoert", "zerstoert"))

if "--render" in sys.argv:
    import bpy, math, mathutils
    ordner, arbeit = sys.argv[sys.argv.index("--render") + 1:]
    bpy.ops.wm.read_factory_settings(use_empty=True); sc = bpy.context.scene

    def mat(farbe, rauh=0.95):
        m = bpy.data.materials.new("f"); m.use_nodes = True
        b = m.node_tree.nodes["Principled BSDF"]; b.inputs["Base Color"].default_value = (*farbe, 1); b.inputs["Roughness"].default_value = rauh
        return m

    def quader(x0, x1, y0, y1, z0, z1, m):            # Koordinaten wie im GLB (y oben, +z vorn)
        bpy.ops.mesh.primitive_cube_add(size=1, location=((x0 + x1) / 2, -(z0 + z1) / 2, (y0 + y1) / 2))
        o = bpy.context.object; o.scale = (x1 - x0, z1 - z0, y1 - y0); o.data.materials.append(m); return o

    putz = mat((0.30, 0.27, 0.22)); putz2 = mat((0.22, 0.2, 0.17))
    def wand(vorn):                                   # Nachbarbloecke: Frontflaeche auf Hoehe 'vorn'
        q = []
        for x0, x1, y0, y1, m in ((-2.5, -0.5, -0.6, 2.6, putz), (0.5, 2.5, -0.6, 2.6, putz), (-0.5, 0.5, 1.0, 2.6, putz2), (-0.5, 0.5, -0.6, 0.0, putz2)):
            q.append(quader(x0, x1, y0, y1, -0.5, vorn, m))
        return q

    def laden(name):
        vor = set(bpy.data.objects)
        bpy.ops.import_scene.gltf(filepath="%s/%s.glb" % (ordner, name))
        neu = set(bpy.data.objects) - vor
        for o in neu:
            if "-col" in o.name: o.hide_render = True
        return neu

    def weg(objs):
        for o in objs: bpy.data.objects.remove(o)

    li = bpy.data.lights.new("s", "SUN"); li.energy = 3.0; li.angle = math.radians(3)
    lo = bpy.data.objects.new("s", li); sc.collection.objects.link(lo); lo.rotation_euler = (math.radians(44), math.radians(-28), 0)
    w = bpy.data.worlds.new("w"); sc.world = w; w.use_nodes = True
    bg = w.node_tree.nodes["Background"]; bg.inputs[0].default_value = (0.45, 0.50, 0.58, 1); bg.inputs[1].default_value = 0.8
    sc.render.engine = "CYCLES"; sc.cycles.samples = 40; sc.cycles.use_denoising = True
    try:
        pr = bpy.context.preferences.addons["cycles"].preferences
        for art in ("OPTIX", "CUDA", "HIP"):
            try: pr.compute_device_type = art
            except TypeError: continue
            pr.get_devices()
            if [d for d in pr.devices if d.type == art]:
                for d in pr.devices: d.use = d.type == art
                sc.cycles.device = "GPU"; break
    except Exception as e: print("GPU nicht nutzbar:", e)
    sc.view_settings.view_transform = "Standard"
    cam = bpy.data.cameras.new("c"); cam.clip_start = 0.02; co = bpy.data.objects.new("c", cam); sc.collection.objects.link(co); sc.camera = co

    def bild(datei, ziel, winkel, elev, abstand, brenn, breite, hoehe):
        z = mathutils.Vector((ziel[0], -ziel[2], ziel[1])); wi, e = math.radians(winkel), math.radians(elev)
        cam.lens = brenn
        co.location = z + mathutils.Vector((math.sin(wi) * math.cos(e), -math.cos(wi) * math.cos(e), math.sin(e))) * abstand
        co.rotation_euler = (z - co.location).to_track_quat("-Z", "Y").to_euler()
        sc.render.resolution_x, sc.render.resolution_y = breite, hoehe
        sc.render.filepath = "%s/%s.png" % (arbeit, datei); bpy.ops.render.render(write_still=True)

    kulisse = wand(0.5)
    for v, _ in VAR:
        for sfx, zn in ZUST:
            o = laden("ls_block_lueftungsgitter_wand_%s_1x1%s" % (v, sfx))
            bild("%s_%s" % (v, zn), (0, 0.5, 0.45), 20, 8, 2.1, 58, 400, 400); weg(o)
    for datei, name, ziel, wi, el, ab in (("nah_heil", "verzinkt_1x1", (0.3, 0.82, 0.5), 28, 14, 0.85), ("nah_verbogen", "lackiert_1x1_beschaedigt", (0.14, 0.52, 0.5), 30, 12, 1.15),
                                          ("nah_nest", "alu_1x1_verwittert", (-0.25, 0.22, 0.5), 16, 24, 0.95), ("nah_zerstoert", "verzinkt_1x1_zerstoert", (0.0, 0.45, 0.45), -34, 20, 1.6)):
        o = laden("ls_block_lueftungsgitter_wand_" + name); bild(datei, ziel, wi, el, ab, 58, 800, 560); weg(o)
    o = laden("ls_block_lueftungsgitter_wand_verzinkt_1x1"); bild("fern", (0, 0.5, 0.5), 8, 2, 9.0, 40, 800, 400); weg(o)
    weg(kulisse)
    # Lagen: ohne Kulisse, Blick schraeg von oben, gelb = Zellenkante am Boden
    gelb = mat((0.8, 0.6, 0.02))
    for datei, sfx in (("lage_alt", ""), ("lage_vorn", "_vorn"), ("lage_mitte", "_mitte"), ("lage_hinten", "_hinten")):
        o = laden("ls_block_lueftungsgitter_wand_verzinkt_1x1" + sfx)
        r = [quader(a, b, -0.012, 0.0, c, d, gelb) for a, b, c, d in ((-0.51, 0.51, 0.5, 0.51), (-0.51, 0.51, -0.51, -0.5), (-0.51, -0.5, -0.5, 0.5), (0.5, 0.51, -0.5, 0.5))]
        bild(datei, (0, 0.45, 0), 52, 30, 3.0, 58, 400, 400); weg(o); weg(set(r))
    o = laden("ls_block_lueftungsgitter_wand_lackiert_1x1_verwittert"); bild("innen", (0, 0.5, -0.1), 158, 12, 2.2, 55, 800, 560); weg(o)
    sys.exit(0)

from PIL import Image, ImageDraw, ImageFont
ZIEL, GLB, ARBEIT = sys.argv[1:4]
os.makedirs(ARBEIT, exist_ok=True)
subprocess.run([BLENDER, "--factory-startup", "--disable-autoexec", "--python-exit-code", "1", "-b", "-t", "8", "-P", ICH, "--", "--render", os.path.abspath(GLB), os.path.abspath(ARBEIT)], check=True, stdout=subprocess.DEVNULL)
f = ImageFont.truetype("arial.ttf", 18); fett = ImageFont.truetype("arialbd.ttf", 22)
s = Image.new("RGB", (1600, 36 + 3 * 424 + 3 * 584 + 424 + 100), (26, 26, 26)); d = ImageDraw.Draw(s)
d.text((10, 6), "MUSTER Wand-Lueftungsgitter 1x1 - Blender-Vorschau, KEIN Spielbild. Wand ringsum = Kulisse. Nicht im Spielindex.", font=fett, fill=(255, 210, 60))
y = 36
def lege(datei, x, y, titel):
    im = Image.open("%s/%s.png" % (ARBEIT, datei)).convert("RGB"); d.text((x + 8, y + 2), titel, font=f, fill=(235, 235, 235)); s.paste(im, (x, y + 24))
for v, vn in VAR:
    for i, (_, zn) in enumerate(ZUST): lege("%s_%s" % (v, zn), i * 400, y, "%s, %s" % (vn, zn))
    y += 424
lege("nah_heil", 0, y, "nah: verzinkt heil (Rahmen, Wulst, Schrauben)"); lege("nah_verbogen", 800, y, "nah: lackiert beschaedigt (eine Lamelle verbogen)"); y += 584
lege("nah_nest", 0, y, "nah: Alu verwittert (Halme, Laub, Weissoxid)"); lege("nah_zerstoert", 800, y, "nah: verzinkt zerstoert (Stuecke bleiben in der Zelle)"); y += 584
lege("innen", 0, y, "von innen: Futter (Innenputz) und Drahtgitter"); lege("fern", 800, y, "fern: verzinkt heil"); y += 584
for i, (datei, t) in enumerate((("lage_alt", "ohne Suffix (F 0,50)"), ("lage_vorn", "_vorn (F 0,42)"), ("lage_mitte", "_mitte (F 0,02)"), ("lage_hinten", "_hinten (F -0,40)"))):
    lege(datei, i * 400, y, t + ", gelb = Zelle")
y += 424
s.crop((0, 0, 1600, y)).save(ZIEL, quality=85)
