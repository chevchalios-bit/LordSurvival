"""Kleine ALT/NEU-Tafel fuer die Muster p60 bis p63 (Blender Cycles, KEIN Spielbild). Die Wand ist nur Kulisse.
Aufruf: python p60_tafel.py <tafel.json> <arbeitsordner>
tafel.json: {"ziel": jpg, "titel": text, "zeilen": [{"titel": text, "felder": [{"text": .., "glb": [[pfad, drehung_grad, versatz_x]], "blick": [x,y,z],
"winkel": .., "elev": .., "abstand": .., "wand": [x0,x1]}]}]}"""
import json, os, subprocess, sys

BLENDER = r"C:\Program Files\Blender Foundation\Blender 5.3\blender.exe"
ICH = os.path.abspath(__file__)
B, H = 640, 440

if "--render" in sys.argv:
    import bpy, math, mathutils
    cfg, arbeit = sys.argv[sys.argv.index("--render") + 1:]
    J = json.load(open(cfg, encoding="utf-8"))
    bpy.ops.wm.read_factory_settings(use_empty=True); sc = bpy.context.scene

    def mat(f, r=0.95):
        m = bpy.data.materials.new("f"); m.use_nodes = True; b = m.node_tree.nodes["Principled BSDF"]
        b.inputs["Base Color"].default_value = (*f, 1); b.inputs["Roughness"].default_value = r; return m

    def quader(x0, x1, y0, y1, z0, z1, m):            # Koordinaten wie im GLB (y oben, +z vorn)
        bpy.ops.mesh.primitive_cube_add(size=1, location=((x0 + x1) / 2, -(z0 + z1) / 2, (y0 + y1) / 2))
        o = bpy.context.object; o.scale = (x1 - x0, z1 - z0, y1 - y0); o.data.materials.append(m); return o

    putz = mat((0.36, 0.33, 0.27)); linie = mat((0.75, 0.55, 0.02))
    li = bpy.data.lights.new("s", "SUN"); li.energy = 3.2; li.angle = math.radians(3)
    lo = bpy.data.objects.new("s", li); sc.collection.objects.link(lo); lo.rotation_euler = (math.radians(44), math.radians(-28), 0)
    w = bpy.data.worlds.new("w"); sc.world = w; w.use_nodes = True
    bg = w.node_tree.nodes["Background"]; bg.inputs[0].default_value = (0.45, 0.50, 0.58, 1); bg.inputs[1].default_value = 0.85
    sc.render.engine = "CYCLES"; sc.cycles.samples = 32; sc.cycles.use_denoising = True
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

    def glas(m):                                      # im Spiel durchsichtig (fensterglas.gdshader); hier fest 0,3
        if m and m.name.startswith(("ls_fensterglas", "glas_vordach")) and m.use_nodes:
            b = next((n for n in m.node_tree.nodes if n.type == "BSDF_PRINCIPLED"), None)
            if b:
                for l in list(b.inputs["Alpha"].links): m.node_tree.links.remove(l)
                b.inputs["Alpha"].default_value = 0.3; b.inputs["Roughness"].default_value = 0.1

    for i, z in enumerate(J["zeilen"]):
        for j, f in enumerate(z["felder"]):
            vorher = set(bpy.data.objects)
            x0, x1 = f.get("wand", (-2.6, 2.6))
            quader(x0, x1, -0.6, f.get("oben", 1.9), -0.3, 0.0, putz)
            if f.get("zelle"):                        # gelbe Striche = Unter- und Oberkante der Zelle auf der Wand
                for y in (0.0, 1.0): quader(x0, x1, y - 0.004, y + 0.004, 0.0, 0.002, linie)
            for g in f["glb"]:
                b4 = set(bpy.data.objects)
                bpy.ops.import_scene.gltf(filepath=g[0])
                neu = set(bpy.data.objects) - b4
                for o in neu:
                    if "-col" in o.name: o.hide_render = True
                    if o.type == "MESH":
                        for s in o.material_slots: glas(s.material)
                bpy.context.view_layer.update()
                M = mathutils.Matrix.Translation((g[2] if len(g) > 2 else 0, 0, g[3] if len(g) > 3 else 0)) @ mathutils.Matrix.Rotation(math.radians(g[1] if len(g) > 1 else 0), 4, "Z")
                for o in neu:
                    if o.parent is None: o.matrix_world = M @ o.matrix_world
            t = f["blick"]; t = mathutils.Vector((t[0], -t[2], t[1])); wi, e = math.radians(f["winkel"]), math.radians(f["elev"])
            cam.lens = f.get("brenn", 55)
            co.location = t + mathutils.Vector((math.sin(wi) * math.cos(e), -math.cos(wi) * math.cos(e), math.sin(e))) * f["abstand"]
            co.rotation_euler = (t - co.location).to_track_quat("-Z", "Y").to_euler()
            sc.render.resolution_x, sc.render.resolution_y = B, H
            sc.render.filepath = "%s/%d_%d.png" % (arbeit, i, j); bpy.ops.render.render(write_still=True)
            for o in list(set(bpy.data.objects) - vorher): bpy.data.objects.remove(o)
    sys.exit(0)

from PIL import Image, ImageDraw, ImageFont
CFG, ARBEIT = sys.argv[1:3]
os.makedirs(ARBEIT, exist_ok=True)
subprocess.run([BLENDER, "--factory-startup", "--disable-autoexec", "--python-exit-code", "1", "-b", "-t", "8", "-P", ICH, "--", "--render",
                os.path.abspath(CFG), os.path.abspath(ARBEIT)], check=True, stdout=subprocess.DEVNULL)
J = json.load(open(CFG, encoding="utf-8"))
f = ImageFont.truetype("arial.ttf", 17); fett = ImageFont.truetype("arialbd.ttf", 21)
n = max(len(z["felder"]) for z in J["zeilen"])
s = Image.new("RGB", (n * B, 36 + len(J["zeilen"]) * (H + 28)), (26, 26, 26)); d = ImageDraw.Draw(s)
d.text((10, 6), J["titel"] + " - Blender-Vorschau, kein Spielbild. Nur Muster, nicht im Spielindex.", font=fett, fill=(255, 210, 60))
for i, z in enumerate(J["zeilen"]):
    y = 36 + i * (H + 28)
    for j, feld in enumerate(z["felder"]):
        d.text((j * B + 8, y + 4), feld["text"], font=f, fill=(235, 235, 235))
        s.paste(Image.open("%s/%d_%d.png" % (ARBEIT, i, j)).convert("RGB"), (j * B, y + 28))
s.save(J["ziel"], quality=86)
