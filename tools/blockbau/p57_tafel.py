"""Kleine Tafel zu den Fallrohr-Mustern p57 (Blender headless, mehrere GLBs je Szene, Putzwand). KEIN Spielbild.
Aufruf: python p57_tafel.py <ziel.jpg> <arbeitsordner>"""
import glob, json, math, os, subprocess, sys

BLENDER = r"C:\Program Files\Blender Foundation\Blender 5.3\blender.exe"
HIER = os.path.dirname(os.path.abspath(__file__)); WURZEL = os.path.abspath(os.path.join(HIER, "..", ".."))
ALT = os.path.join(WURZEL, "game", "assets", "neue_bloecke", "bb1", "dachrinne", "ls_block_fallrohr_%s_1x1.glb")
NEU = os.path.join(WURZEL, "docs", "qs", "bilder_prio_a", "rinne_muster_glb", "ls_block_fallrohr_%s_1x1%s.glb")


def a(name, x=0, y=0): return [ALT % name, x, y]
def n(name, x=0, y=0, z=""): return [NEU % (name, z), x, y]


# Szene: (Teile [glb, x, y], Kamera: Ziel x, y, z, yaw, pitch, Abstand, Fov, Breite, Hoehe)
SZENEN = [
    ([a("bodeneinlauf_dn110"), a("gerade_vollwand", 0, 1), a("gerade_vollwand", 0, 2)], (0.2, 1.5, -0.4, 22, 6, 3.9, 46, 420, 720)),
    ([n("standrohr_vollwand"), n("schelle_vollwand", 0, 1), n("bogen_versatz_vollwand", 0, 2), a("gerade_vollwand", -0.4, 3)], (0.1, 1.7, -0.4, 22, 6, 4.3, 46, 420, 720)),
    ([n("bogen_seitlich_vollwand", 0, 0)], (0.25, 0.55, -0.4, 14, 8, 1.7, 46, 420, 720)),
    ([n("standrohr_vollwand")], (0.33, 0.33, -0.42, 30, 20, 1.25, 46, 420, 420)),
    ([n("schelle_vollwand")], (0.33, 0.60, -0.44, 48, 18, 0.62, 46, 420, 420)),
    ([n("standrohr_vollwand", z="_beschaedigt"), n("schelle_vollwand", 0, 1, z="_beschaedigt")], (0.3, 0.6, -0.42, 26, 14, 2.0, 46, 420, 420)),
]


def in_blender(job):
    import bpy
    from mathutils import Vector
    j = json.load(open(job, encoding="utf-8"))
    welt = glob.glob(os.path.join(bpy.utils.resource_path("LOCAL"), "datafiles", "studiolights", "world", "*.exr"))
    hdri = next((w for nm in ("forest", "city") for w in welt if nm in os.path.basename(w)), welt[0])
    g = lambda p: Vector((p[0], -p[2], p[1]))
    for i, (teile, kam) in enumerate(j["szenen"]):
        bpy.ops.wm.read_factory_settings(use_empty=True); sc = bpy.context.scene
        for glb, x, y in teile:
            vorher = set(sc.objects)
            bpy.ops.import_scene.gltf(filepath=glb)
            for o in set(sc.objects) - vorher:
                if o.name.split(".")[0].endswith("colonly"): bpy.data.objects.remove(o)
                elif o.parent is None: o.location.x += x; o.location.z += y
        def mat(name, farbe, rau):
            m = bpy.data.materials.new(name); m.use_nodes = True; b = m.node_tree.nodes["Principled BSDF"]
            b.inputs["Base Color"].default_value = (*farbe, 1); b.inputs["Roughness"].default_value = rau; return m
        for pos, mass, m in (((0, 2.0, -0.56), (8, 4.6, 0.12), mat("putz", (0.42, 0.33, 0.22), 0.95)), ((0, -0.05, 0.4), (8, 0.1, 2.2), mat("boden", (0.11, 0.10, 0.08), 0.95))):
            bpy.ops.mesh.primitive_cube_add(size=1, location=g(pos)); o = bpy.context.object; o.scale = (mass[0], mass[2], mass[1]); o.data.materials.append(m)
        sc.render.engine = "CYCLES"; sc.cycles.samples = 64; sc.cycles.use_denoising = True
        pr = bpy.context.preferences.addons["cycles"].preferences
        for art in ("OPTIX", "CUDA", "HIP"):
            try: pr.compute_device_type = art
            except TypeError: continue
            pr.get_devices()
            if any(d.type == art for d in pr.devices):
                for d in pr.devices: d.use = d.type == art
                sc.cycles.device = "GPU"; break
        w = bpy.data.worlds.new("w"); sc.world = w; w.use_nodes = True; nt = w.node_tree
        env = nt.nodes.new("ShaderNodeTexEnvironment"); env.image = bpy.data.images.load(hdri); nt.links.new(env.outputs["Color"], nt.nodes["Background"].inputs["Color"])
        so = bpy.data.lights.new("s", "SUN"); so.energy = 2.2; so.angle = math.radians(8)
        s = bpy.data.objects.new("s", so); sc.collection.objects.link(s); s.rotation_euler = (math.radians(42), 0, math.radians(35))
        x, y, z, yaw, pitch, dist, fov, br, ho = kam
        ya, pi = math.radians(yaw), math.radians(pitch)
        auge = (x + dist * math.sin(ya) * math.cos(pi), y + dist * math.sin(pi), z + dist * math.cos(ya) * math.cos(pi))
        cd = bpy.data.cameras.new("c"); cd.angle = math.radians(fov); cd.sensor_fit = "AUTO"; cd.clip_start = 0.02
        c = bpy.data.objects.new("c", cd); sc.collection.objects.link(c); sc.camera = c
        c.location = g(auge); c.rotation_euler = (g((x, y, z)) - g(auge)).to_track_quat("-Z", "Y").to_euler()
        sc.render.resolution_x = br; sc.render.resolution_y = ho; sc.render.filepath = os.path.join(j["ordner"], "s%d.png" % i)
        bpy.ops.render.render(write_still=True)


def main():
    from PIL import Image, ImageDraw, ImageFont
    ziel, ordner = sys.argv[1], os.path.abspath(sys.argv[2]); os.makedirs(ordner, exist_ok=True)
    if "godot" in subprocess.run(["tasklist"], capture_output=True, text=True, errors="ignore").stdout.lower(): sys.exit("Godot laeuft - kein Render.")
    job = os.path.join(ordner, "job.json"); json.dump(dict(szenen=SZENEN, ordner=ordner), open(job, "w", encoding="utf-8"))
    r = subprocess.run([BLENDER, "-b", "--factory-startup", "-t", "8", "--python-exit-code", "1", "-P", os.path.abspath(__file__), "--", job], capture_output=True, text=True, errors="ignore")
    if r.returncode: sys.exit(r.stdout[-3000:] + r.stderr[-2000:])
    b = [Image.open(os.path.join(ordner, "s%d.png" % i)).convert("RGB") for i in range(len(SZENEN))]
    C = Image.new("RGB", (1290, 1220), (20, 20, 20)); d = ImageDraw.Draw(C); f = ImageFont.truetype("arialbd.ttf", 17)
    d.text((10, 8), "Blender-Vorschau, kein Spielbild - Fallrohr-MUSTER p57 (Putzwand und Boden nur Platzhalter)", font=f, fill=(255, 220, 80))
    for i, titel in enumerate(("ALT: Bodeneinlauf + gerade", "NEU: Standrohr, Schelle, Versatzbogen", "NEU: Bogen zur Seite")):
        d.text((10 + i * 430, 36), titel, font=f, fill=(150, 200, 255)); C.paste(b[i], (i * 430, 60))
    for i, titel in enumerate(("Standrohr-Uebergang am Boden", "Rohrschelle zweiteilig", "beschaedigt")):
        d.text((10 + i * 430, 788), titel, font=f, fill=(150, 200, 255)); C.paste(b[3 + i], (i * 430, 812))
    C.crop((0, 0, 1280, 1232 - 12)).save(ziel, quality=86)


if __name__ == "__main__":
    if "--" in sys.argv and "bpy" in sys.modules: in_blender(sys.argv[sys.argv.index("--") + 1])
    else: main()
