"""Vorschau zu p52 (Blender Cycles, KEIN Spielbild), einspaltig: Sturz heil/verwittert/beschaedigt ueber dem Fenster-Muster p46.
Aufruf: python p52_sturz_tafel.py <ziel.jpg> <arbeitsordner>          (baut die Szenen, ruft Blender mit --factory-startup, setzt das Bild)"""
import os, subprocess, sys

BLENDER = r"C:\Program Files\Blender Foundation\Blender 5.3\blender.exe"

if "--render" in sys.argv:                                   # Teil in Blender
    import bpy, math, mathutils
    ordner, *zeilen = sys.argv[sys.argv.index("--render") + 1:]
    for n, z in enumerate(zeilen):
        glb, *werte = z.split(";")
        winkel, abstand, zx, zh, elev, brenn = map(float, werte)
        bpy.ops.wm.read_factory_settings(use_empty=True)
        bpy.ops.import_scene.gltf(filepath=glb)
        sc = bpy.context.scene
        for o in sc.objects:
            if "-col" in o.name: o.hide_render = True
        ziel = mathutils.Vector((zx, -0.45, zh)); w = math.radians(winkel); e = math.radians(elev)
        cam = bpy.data.cameras.new("c"); cam.lens = brenn
        co = bpy.data.objects.new("c", cam); sc.collection.objects.link(co)
        co.location = ziel + mathutils.Vector((math.sin(w) * math.cos(e), -math.cos(w) * math.cos(e), math.sin(e))) * abstand
        co.rotation_euler = (ziel - co.location).to_track_quat("-Z", "Y").to_euler(); sc.camera = co
        li = bpy.data.lights.new("s", "SUN"); li.energy = 3.2; li.angle = 0.02
        lo = bpy.data.objects.new("s", li); sc.collection.objects.link(lo); lo.rotation_euler = (math.radians(44), math.radians(-32), 0)
        welt = bpy.data.worlds.new("w"); sc.world = welt; welt.use_nodes = True
        bg = welt.node_tree.nodes["Background"]; bg.inputs[0].default_value = (0.45, 0.50, 0.58, 1); bg.inputs[1].default_value = 0.9
        sc.render.engine = "CYCLES"; sc.cycles.samples = 48; sc.cycles.use_denoising = True
        sc.render.resolution_x = 720; sc.render.resolution_y = 360
        sc.view_settings.view_transform = "Standard"
        sc.render.filepath = "%s/z%d.png" % (ordner, n)
        bpy.ops.render.render(write_still=True)
    sys.exit(0)

ZIEL, ARBEIT = sys.argv[1], sys.argv[2]
ich = os.path.abspath(__file__)
sys.argv = ["x", ZIEL, ARBEIT]
from PIL import Image, ImageDraw, ImageFont
import p46_fenster_muster_tafel as T
import p46_fenster_muster as N
import p52_sturz_muster as S
from glbbau import Mesh, write_glb
import cc0mat as C


def szene(name, art):
    wand = T.klinker(); m = Mesh(); cache = {}
    xs = (-1.5, 0.0, 1.5)
    for i in range(-7, 7):                                       # Wand in halben Zellen, damit die Oeffnungen frei bleiben
        x = i * 0.5 + 0.25
        for y in range(0, 4):
            if y in (1, 2) and any(abs(x - q) < 0.5 for q in xs): continue
            m.box(wand, x - 0.25, x + 0.25, y, y + 1, -0.5, 0.5, ch=0.0, col=False)
    m.box(C.flach((34, 30, 26), "v_raum", 0.95), -3.5, 3.5, 0.0, 4.0, -1.6, -1.5, ch=0.0, col=False)
    m.box(C.flach((74, 92, 52), "v_boden", 0.95), -20, 20, -0.05, 0.0, -20, 20, ch=0.0, col=False)
    for x, zust in zip(xs, S.ZUST):
        nm, fm, blatts, part_t, anims, extras = N.bauen("pvc", "einfluegel", 1, "mitte")
        T.dazu(m, fm, (x, 1, 0), wand, cache)
        for k, bm in blatts.items(): T.dazu(m, bm, (part_t[k][0] + x, part_t[k][1] + 1, part_t[k][2]), wand, cache)
        T.dazu(m, S.bauen(art, 1, zust)[1], (x, 2, 0), wand, cache)
    pfad = os.path.join(ARBEIT, name + ".glb"); write_glb(pfad, name, m); return pfad


os.makedirs(ARBEIT, exist_ok=True)
zeilen, texte = [], []
NAMEN = {"klinker": "Klinker-Grenadiersturz auf Stahlwinkel", "beton": "Beton-Fertigteilsturz", "stahlbeton": "Stahlbetonsturz (Schalung, Tropfnut)"}
for art in S.ARTEN:
    p = szene(art, art)
    zeilen.append("%s;0;5.2;0;2.05;6;55" % p); texte.append(NAMEN[art] + ": heil / verwittert / beschaedigt")
    zeilen.append("%s;12;1.9;0;2.12;-4;60" % p); texte.append("  nah: verwittert")
    zeilen.append("%s;20;1.7;1.5;2.02;-30;55" % p); texte.append("  von unten: beschaedigt")
subprocess.run([BLENDER, "--factory-startup", "--disable-autoexec", "-b", "-P", ich, "--", "--render", ARBEIT] + zeilen, check=True, stdout=subprocess.DEVNULL)
f = ImageFont.truetype("arial.ttf", 17); fett = ImageFont.truetype("arialbd.ttf", 18)
s = Image.new("RGB", (720, 34 + len(texte) * 386), (26, 26, 26)); d = ImageDraw.Draw(s)
d.text((8, 7), "Sturz-MUSTER p52 - Blender-Vorschau, kein Spielbild", font=fett, fill=(255, 210, 60))
for i, t in enumerate(texte):
    y = 34 + i * 386
    d.text((8, y + 4), t, font=f, fill=(235, 235, 235)); s.paste(Image.open("%s/z%d.png" % (ARBEIT, i)).convert("RGB"), (0, y + 26))
s.save(ZIEL, quality=84)
