#!/usr/bin/env python3
"""Vorschaubild ALT/NEU zu p49 (reine Geometrie: einfarbige Materialien, Streiflicht; kein Spielbild).
Aufruf: python p49_beton_geometrie_tafel.py <ziel.jpg> <arbeitsordner>"""
import json, os, subprocess, sys

HIER = os.path.dirname(os.path.abspath(__file__)); WURZEL = os.path.dirname(os.path.dirname(HIER))
BLENDER = r"C:\Program Files\Blender Foundation\Blender 5.3\blender.exe"
BASIS = "c9682a28c"          # Stand vor den kantigen Ausbruchraendern
STUECKE = [("voll verwittert", "beton_voll_1x1_verwittert"), ("voll beschaedigt", "beton_voll_1x1_beschaedigt"), ("Sockel heil", "beton_sockel_1x1"),
           ("Sockel beschaedigt", "beton_sockel_1x1_beschaedigt"), ("Ende beschaedigt", "beton_ende_1x1_beschaedigt"), ("Stahlbeton-Sockel", "stahlbeton_sockel_1x1")]


def in_blender(auftrag):
    import bpy, mathutils
    farben = {"ls_bruch_korn_dunkel": (0.10, 0.08, 0.06), "ls_bruch_korn": (0.45, 0.40, 0.32), "ls_bruch": (0.27, 0.22, 0.17), "ls_rost": (0.30, 0.10, 0.03),
              "ls_riss": (0.03, 0.03, 0.03), "ls_metal": (0.16, 0.17, 0.18)}
    for glb, png in auftrag:
        bpy.ops.wm.read_factory_settings(use_empty=True)
        bpy.ops.import_scene.gltf(filepath=glb)
        szene = bpy.context.scene
        mats = {}
        for o in list(szene.objects):
            if "-col" in o.name: bpy.data.objects.remove(o); continue
            if o.type != "MESH": continue
            for slot in o.material_slots:
                f = next((v for k, v in farben.items() if slot.material.name.startswith(k)), (0.42, 0.41, 0.39))
                if f not in mats:
                    m = bpy.data.materials.new("x"); m.use_nodes = True
                    b = m.node_tree.nodes["Principled BSDF"]; b.inputs["Base Color"].default_value = (*f, 1); b.inputs["Roughness"].default_value = 0.85
                    mats[f] = m
                slot.material = mats[f]
        cam = bpy.data.cameras.new("c"); cam.type = "ORTHO"; cam.ortho_scale = 1.34
        c = bpy.data.objects.new("c", cam); szene.collection.objects.link(c); szene.camera = c
        ziel = mathutils.Vector((0, 0, 0.5)); weg = mathutils.Vector((0.45, -1.0, 0.28)).normalized()      # Blender: z oben, Front -y
        c.location = ziel + weg * 4; c.rotation_euler = (-weg).to_track_quat("-Z", "Y").to_euler()
        s = bpy.data.lights.new("s", "SUN"); s.energy = 3.6; s.angle = 0.02
        so = bpy.data.objects.new("s", s); szene.collection.objects.link(so)
        so.rotation_euler = (-mathutils.Vector((-0.75, -0.45, 0.6)).normalized()).to_track_quat("-Z", "Y").to_euler()
        w = bpy.data.worlds.new("w"); szene.world = w; w.use_nodes = True
        bg = w.node_tree.nodes["Background"]; bg.inputs["Color"].default_value = (0.35, 0.40, 0.48, 1); bg.inputs["Strength"].default_value = 0.7
        szene.render.engine = "CYCLES"; szene.cycles.samples = 24; szene.cycles.device = "CPU"
        szene.render.resolution_x = szene.render.resolution_y = 340; szene.view_settings.view_transform = "Standard"
        szene.render.filepath = png; bpy.ops.render.render(write_still=True)


def main(ziel, ordner):
    from PIL import Image, ImageDraw
    os.makedirs(ordner, exist_ok=True); auftrag = []; bilder = []
    for i, (_, nm) in enumerate(STUECKE):
        rel = "game/assets/neue_bloecke/ls_block_wandset_%s.glb" % nm
        alt = os.path.join(ordner, "alt_%s.glb" % nm)
        with open(alt, "wb") as f: f.write(subprocess.run(["git", "-C", WURZEL, "show", BASIS + ":" + rel], capture_output=True, check=True).stdout)
        # ALT verweist auf wandset_tex/: Materialien werden ohnehin ersetzt, fehlende Bilder stoeren nicht
        for j, glb in enumerate((alt, os.path.join(WURZEL, rel))):
            png = os.path.join(ordner, "%d_%d.png" % (i, j)); auftrag.append((glb, png)); bilder.append((i, j, png))
    jf = os.path.join(ordner, "auftrag.json")
    with open(jf, "w") as f: json.dump(auftrag, f)
    r = subprocess.run([BLENDER, "-b", "--factory-startup", "-t", "8", "--python-exit-code", "1", "-P", os.path.abspath(__file__), "--", jf], capture_output=True, text=True, errors="ignore")
    if r.returncode: sys.exit(r.stdout[-3000:] + r.stderr[-3000:])
    W = 340; o = Image.new("RGB", (W * len(STUECKE), 44 + W * 2), (24, 24, 24)); d = ImageDraw.Draw(o)
    for i, j, png in bilder:
        o.paste(Image.open(png).convert("RGB"), (i * W, 44 + j * W))
    for i, (t, _) in enumerate(STUECKE): d.text((i * W + 10, 24), t, fill=(235, 235, 235))
    d.text((10, 6), "p49 Geometrie (oben VORHER, unten JETZT) - Blender-Vorschau mit Einheitsfarben, kein Spielbild", fill=(240, 200, 90))
    for j, t in enumerate(("VORHER", "JETZT")): d.text((8, 52 + j * W), t, fill=(240, 200, 90))
    o.save(ziel, quality=86); print(ziel)


if __name__ == "__main__":
    if "--" in sys.argv:
        with open(sys.argv[sys.argv.index("--") + 1]) as f: in_blender(json.load(f))
    else: main(sys.argv[1], sys.argv[2])
