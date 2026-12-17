"""Vorschau zu p52 (Blender Cycles, KEIN Spielbild), einspaltig: Sturz heil/verwittert/beschaedigt in der Klinkerwand des Spiels
(game/assets/neue_bloecke wandset klinker voll) ueber dem Fenster-Muster p46, ohne die Welt-Shader.
Aufruf: python p52_sturz_tafel.py <ziel.jpg> <glb-ordner-p52> <arbeitsordner> [arten, z.B. klinker] [titel]"""
import os, subprocess, sys

BLENDER = r"C:\Program Files\Blender Foundation\Blender 5.3\blender.exe"
ICH = os.path.abspath(__file__)
WURZEL = os.path.dirname(os.path.dirname(os.path.dirname(ICH)))
ZUST = ("heil", "verwittert", "beschaedigt")

if "--render" in sys.argv:                                   # Teil in Blender
    import bpy, bmesh, math, mathutils
    glb, arbeit, art, *ansichten = sys.argv[sys.argv.index("--render") + 1:]
    sys.path.insert(0, os.path.dirname(ICH))
    cache = {}

    def laden(pfad):
        if pfad not in cache:
            vor = set(bpy.data.objects)
            bpy.ops.import_scene.gltf(filepath=pfad)
            neu = [o for o in bpy.data.objects if o not in vor]
            bpy.context.view_layer.update()
            netze = []
            for o in neu:
                if o.type == "MESH" and "-col" not in o.name:
                    me = o.data.copy(); me.transform(o.matrix_world); netze.append(me)
            for o in neu: bpy.data.objects.remove(o)
            cache[pfad] = netze
        return cache[pfad]

    def setzen(pfad, x, y, weg=None, ohne=None):
        """weg = Liste (x0, x1, hoehe): Teil der Zelle unten ausschneiden. ohne = Materialnamen-Anfang loeschen."""
        for me in laden(pfad):
            me = me.copy()
            if weg or ohne:
                bm = bmesh.new(); bm.from_mesh(me)
                for x0, x1, h in (weg or []):
                    for no, co in (((0, 0, 1), (0, 0, h)), ((1, 0, 0), (x0, 0, 0)), ((1, 0, 0), (x1, 0, 0))):
                        bmesh.ops.bisect_plane(bm, geom=bm.verts[:] + bm.edges[:] + bm.faces[:], plane_co=co, plane_no=no)
                    tot = [f for f in bm.faces if f.calc_center_median().z < h and x0 < f.calc_center_median().x < x1]
                    bmesh.ops.delete(bm, geom=tot, context="FACES")
                if ohne:
                    namen = [m.name if m else "" for m in me.materials]
                    tot = [f for f in bm.faces if namen[f.material_index].startswith(ohne) and not namen[f.material_index].startswith("ls_laibung_innen")]
                    bmesh.ops.delete(bm, geom=tot, context="FACES")
                bm.to_mesh(me); bm.free()
            o = bpy.data.objects.new("b", me); o.location = (x, 0, y); bpy.context.scene.collection.objects.link(o)

    bpy.ops.wm.read_factory_settings(use_empty=True)
    sc = bpy.context.scene
    nb = WURZEL + "/game/assets/neue_bloecke/ls_block_wandset_klinker_voll"
    wand = [nb + s + "_1x1.glb" for s in ("", "_v2", "_v3", "_v4")]
    fenster = WURZEL + "/docs/qs/bilder_prio_a/fenster_muster_glb/ls_block_fenster_pvc_einfluegel_1x1_mitte.glb"
    stx = {-2: "heil", 0: "verwittert", 2: "beschaedigt"}
    sfx = lambda z: "" if z == "heil" else "_" + z
    for x in range(-4, 5):
        for y in range(0, 4):
            if y == 1 and x in stx:
                setzen(fenster, x, y, ohne="ls_laibung"); continue
            w = wand[(x * 3 + y) % 4]
            if y == 2 and x in stx:
                setzen(w, x, y, weg=[(-0.6, 0.6, 0.25)])
                setzen("%s/ls_block_sturz_%s_1x1%s.glb" % (glb, art, sfx(stx[x])), x, y, ohne="ls_laibung")
                continue
            setzen(w, x, y)
    def flaeche(name, farbe, ecken):
        me = bpy.data.meshes.new(name); me.from_pydata(ecken, [], [(0, 1, 2, 3)])
        m = bpy.data.materials.new(name); m.use_nodes = True
        b = m.node_tree.nodes["Principled BSDF"]; b.inputs["Base Color"].default_value = (*farbe, 1); b.inputs["Roughness"].default_value = 0.95
        me.materials.append(m); o = bpy.data.objects.new(name, me); sc.collection.objects.link(o)
    flaeche("boden", (0.07, 0.10, 0.035), [(-30, -30, 0), (30, -30, 0), (30, 30, 0), (-30, 30, 0)])
    flaeche("raum", (0.016, 0.013, 0.01), [(-4.5, 1.6, 0), (4.5, 1.6, 0), (4.5, 1.6, 4), (-4.5, 1.6, 4)])
    li = bpy.data.lights.new("s", "SUN"); li.energy = 3.2; li.angle = 0.02
    lo = bpy.data.objects.new("s", li); sc.collection.objects.link(lo); lo.rotation_euler = (math.radians(44), math.radians(-32), 0)
    welt = bpy.data.worlds.new("w"); sc.world = welt; welt.use_nodes = True
    bg = welt.node_tree.nodes["Background"]; bg.inputs[0].default_value = (0.45, 0.50, 0.58, 1); bg.inputs[1].default_value = 0.9
    sc.render.engine = "CYCLES"; sc.cycles.samples = 40; sc.cycles.use_denoising = True
    sc.render.resolution_x = 720; sc.render.resolution_y = 380
    sc.view_settings.view_transform = "Standard"
    cam = bpy.data.cameras.new("c"); co = bpy.data.objects.new("c", cam); sc.collection.objects.link(co); sc.camera = co
    for n, z in enumerate(ansichten):
        winkel, abstand, zx, zh, elev, brenn = map(float, z.split(";"))
        ziel = mathutils.Vector((zx, -0.45, zh)); w_ = math.radians(winkel); e = math.radians(elev)
        cam.lens = brenn
        co.location = ziel + mathutils.Vector((math.sin(w_) * math.cos(e), -math.cos(w_) * math.cos(e), math.sin(e))) * abstand
        co.rotation_euler = (ziel - co.location).to_track_quat("-Z", "Y").to_euler()
        sc.render.filepath = "%s/%s_%d.png" % (arbeit, art, n)
        bpy.ops.render.render(write_still=True)
    sys.exit(0)

from PIL import Image, ImageDraw, ImageFont
ZIEL, GLB, ARBEIT = sys.argv[1:4]
ARTEN = sys.argv[4].split(",") if len(sys.argv) > 4 else ["klinker", "beton", "stahlbeton"]
NAMEN = {"klinker": "Klinker-Grenadiersturz", "beton": "Beton-Fertigteilsturz", "stahlbeton": "Stahlbetonsturz"}
ANSICHTEN = [("heil / verwittert / beschaedigt, 5 m", "0;5.6;0;2.0;4;55"), ("nah: linkes Ende im Zellraster, heil", "14;1.7;-2.2;2.12;-3;60"),
             ("nah: verwittert", "14;1.7;0.1;2.12;-3;60"), ("von unten: verwittert", "18;1.35;0.15;2.02;-52;50"), ("von unten: beschaedigt", "20;1.6;2.0;2.04;-38;52")]
ALT = None                                                   # 6. Argument: alter GLB-Ordner -> Untersichten ALT neben NEU
if len(sys.argv) > 5:
    ALT = sys.argv[5]
    ANSICHTEN = [("5 m: heil / verwittert / beschaedigt", "0;5.6;0;2.0;4;55"), ("von unten: heil", "18;1.35;-1.85;2.02;-52;50"),
                 ("von unten: verwittert", "18;1.35;0.15;2.02;-52;50"), ("von unten: beschaedigt", "20;1.6;2.0;2.04;-38;52")]
os.makedirs(ARBEIT, exist_ok=True)
bilder = []
for art in (ARTEN if ALT else []):
    for stand, ordner in (("ALT", ALT), ("NEU", GLB)):
        os.makedirs(ARBEIT + "/" + stand, exist_ok=True)
        subprocess.run([BLENDER, "--factory-startup", "--disable-autoexec", "-b", "-P", ICH, "--", "--render", ordner, ARBEIT + "/" + stand, art] + [a for _, a in ANSICHTEN], check=True, stdout=subprocess.DEVNULL)
    bilder += [("%s %s, %s" % (NAMEN[art], t, st), "%s/%s/%s_%d.png" % (ARBEIT, st, art, i)) for i, (t, _) in enumerate(ANSICHTEN) for st in ("ALT", "NEU")]
for art in ([] if ALT else ARTEN):
    subprocess.run([BLENDER, "--factory-startup", "--disable-autoexec", "-b", "-P", ICH, "--", "--render", GLB, ARBEIT, art] + [a for _, a in ANSICHTEN], check=True, stdout=subprocess.DEVNULL)
    bilder += [("%s: %s" % (NAMEN[art], t), "%s/%s_%d.png" % (ARBEIT, art, i)) for i, (t, _) in enumerate(ANSICHTEN)]
f = ImageFont.truetype("arial.ttf", 17); fett = ImageFont.truetype("arialbd.ttf", 18)
def bild(t, p):                                              # ALT/NEU-Tafel klein, Untersichten gleich stark aufgehellt
    im = Image.open(p).convert("RGB")
    if ALT and "von unten" in t: im = im.point(lambda v: int(255 * (v / 255.0) ** 0.6 + 0.5))
    return im.resize((BR, BR * 380 // 720), Image.LANCZOS) if ALT else im
BR = 480 if ALT else 720; ZH_ = BR * 380 // 720 + 26
s = Image.new("RGB", (BR, 34 + len(bilder) * ZH_), (26, 26, 26)); d = ImageDraw.Draw(s)
d.text((8, 7), "Sturz-MUSTER p52 - Blender-Vorschau, kein Spielbild" if not ALT else "Blender-Vorschau, kein Spielbild", font=fett, fill=(255, 210, 60))
for i, (t, p) in enumerate(bilder):
    y = 34 + i * ZH_
    d.text((8, y + 4), t + (" (aufgehellt)" if ALT and "von unten" in t else ""), font=f, fill=(235, 235, 235)); s.paste(bild(t, p), (0, y + 26))
s.save(ZIEL, quality=82)
