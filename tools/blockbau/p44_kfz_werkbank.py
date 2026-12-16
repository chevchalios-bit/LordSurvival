"""P44 (Block-Bauer 3): Kfz-Werkbank mit Rollschrank "Werkstatt Mueller" im ALTEN Look aufgewertet (Lord 16.12. 17:36:
alte Bloecke behalten, nur in AAA-Qualitaet; gleiche ID ls_block_kfz_werkbank_rollschrank_2x2, Masse 2,0 x 1,96 x 0,80).
Vorbild = alter Block (Referenzbild docs/qs/alt_referenz_bb3/): Gestell anthrazit, Buche-Platte, roter Rollschrank links
mit 5 Schubladen und Schild "WERKSTATT MUELLER", Lochwand dunkel mit Werkzeug (Schluessel, Schraubendreher, Hammer, Zange,
Nusskasten), blauer Schraubstock rechts vorn, rote Dose, schwarzer Werkzeugkoffer auf dem Unterboden.
Alte Teile waren Fab-texturiert (nur lokal) -> Nachbau mit p32-Baukasten (Eigenbau + Poly Haven CC0: bench_vice_01,
metal_toolbox). Container: Schubladen schublade_1..5 (Index ueber Regel "werkbank" = Station + Container).
Aufruf: python p44_kfz_werkbank.py -- <aus> <texordner>"""
import bpy, os, sys, json, math
import numpy as np
from mathutils import Vector, Matrix
from PIL import Image, ImageDraw, ImageFont
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import p32_werkbank as WB

PH = "/home/user/ph"
NAME = "ls_block_kfz_werkbank_rollschrank_2x2"
L, TIEFE, HOEHE, LW = 2.0, 0.80, 0.88, 1.08


def schild_mat():
    """Typenschild Rollschrank: weisse Schrift auf schwarzem Alu, gealtert ueber p30."""
    p = os.path.join(WB.AUS, "schild_werkstatt_mueller.png")
    im = Image.new("RGB", (1024, 160), (18, 18, 20)); d = ImageDraw.Draw(im)
    try:
        f = ImageFont.truetype("/usr/share/fonts/truetype/dejavu/DejaVuSans-Bold.ttf", 92)
    except OSError:
        f = ImageFont.load_default()
    d.rectangle((6, 6, 1017, 153), outline=(150, 150, 150), width=4)
    gr = 78
    while gr > 30 and d.textbbox((0, 0), "WERKSTATT MÜLLER", font=f)[2] > 900:   # Schrift passt sicher aufs Schild
        gr -= 4; f = ImageFont.truetype("/usr/share/fonts/truetype/dejavu/DejaVuSans-Bold.ttf", gr)
    d.text((512, 82), "WERKSTATT MÜLLER", fill=(225, 225, 220), font=f, anchor="mm")
    im.save(p)
    m = bpy.data.materials.new("schild_werkstatt_mueller"); m.use_nodes = True
    nt = m.node_tree; b = nt.nodes["Principled BSDF"]
    t = nt.nodes.new("ShaderNodeTexImage"); t.image = bpy.data.images.load(p)
    nt.links.new(t.outputs["Color"], b.inputs["Base Color"]); b.inputs["Roughness"].default_value = 0.45; b.inputs["Metallic"].default_value = 0.6
    return m


def ph_modell(B, name, ziel_breite, ort, drehung=0.0, farbe=None, vorher=None):
    """Poly-Haven-Modell laden, auf Breite skalieren, Unterkante auf ort.z, Mitte auf ort.xy.
    Hilfsnetze > 1 m (Icosphere im Schraubstock-Paket) fliegen raus, Armature-Modifier werden entfernt (Ruhepose)."""
    vor = set(bpy.data.objects)
    bpy.ops.import_scene.gltf(filepath=os.path.join(PH, name, name + ".gltf"))
    neu = [o for o in bpy.data.objects if o not in vor]
    if vorher: vorher(neu)
    for o in [o for o in neu if o.type == "MESH" and max(o.dimensions) > 1.0]:
        neu.remove(o); bpy.data.objects.remove(o)
    ms = [o for o in neu if o.type == "MESH"]
    bpy.ops.object.select_all(action="DESELECT")
    for o in ms:
        for md in [md for md in o.modifiers if md.type == "ARMATURE"]: o.modifiers.remove(md)
    for o in ms:
        mw = o.matrix_world.copy(); o.parent = None; o.matrix_world = mw
        bpy.context.view_layer.objects.active = o; o.select_set(True)
    bpy.ops.object.transform_apply(location=True, rotation=True, scale=True)
    for o in [o for o in neu if o.type != "MESH"]: bpy.data.objects.remove(o)
    vs = [v.co for o in ms for v in o.data.vertices]
    lo = Vector([min(v[i] for v in vs) for i in range(3)]); hi = Vector([max(v[i] for v in vs) for i in range(3)])
    s = ziel_breite / (hi.x - lo.x); mitte = Vector(((lo.x + hi.x) / 2, (lo.y + hi.y) / 2, lo.z))
    M = Matrix.Translation(Vector(ort)) @ Matrix.Rotation(drehung, 4, "Z") @ Matrix.Scale(s, 4) @ Matrix.Translation(-mitte)
    for o in ms:
        o.data.transform(M); o.matrix_world = Matrix.Identity(4)
        if farbe:   # Lackfarbe des alten Blocks: Scan-Albedo pixelweise einfaerben (Shader-Knoten ueberlebt das Backen in p30 nicht)
            for sl in o.material_slots:
                nt = sl.material.node_tree; bs = nt.nodes.get("Principled BSDF")
                ln = bs.inputs["Base Color"].links
                if not ln or ln[0].from_node.type != "TEX_IMAGE" or ln[0].from_node.image.get("_getoent"): continue
                img = ln[0].from_node.image
                px = np.array(img.pixels[:], dtype=np.float32).reshape(-1, 4)
                hell = (px[:, :3] @ np.array([0.2126, 0.7152, 0.0722], dtype=np.float32))[:, None]
                px[:, :3] = np.clip(hell * np.array(farbe[:3], dtype=np.float32) * 1.6, 0, 1)
                img.pixels[:] = px.ravel(); img["_getoent"] = 1; img.pack()
        B.obs.append(o)
    return ms


def aufkleber_mat(name, text, farbe_bg, farbe_txt, rund=False):
    """Eigene Aufkleber (Lore-Marken, keine echten Firmen), leicht verblasst, Ecken bestossen."""
    p = os.path.join(WB.AUS, name + ".png")
    im = Image.new("RGB", (512, 256), (40, 40, 42)); d = ImageDraw.Draw(im)
    (d.ellipse if rund else d.rounded_rectangle)((8, 8, 503, 247), fill=farbe_bg, **({} if rund else {"radius": 26}))
    f = ImageFont.truetype("/usr/share/fonts/truetype/dejavu/DejaVuSans-Bold.ttf", 64)
    zeilen = text.split("\n")
    for i, z in enumerate(zeilen):
        d.text((256, 128 + (i - (len(zeilen) - 1) / 2) * 72), z, fill=farbe_txt, font=f, anchor="mm")
    import random
    r = random.Random(name)
    for _ in range(260):   # Kratzer / Abrieb
        x, y = r.randrange(512), r.randrange(256); d.line((x, y, x + r.randint(-30, 30), y + r.randint(-3, 3)), fill=(200, 200, 195), width=1)
    im.save(p)
    m = bpy.data.materials.new("schild_aufkleber_" + name); m.use_nodes = True
    nt = m.node_tree; b = nt.nodes["Principled BSDF"]
    t = nt.nodes.new("ShaderNodeTexImage"); t.image = bpy.data.images.load(p)
    nt.links.new(t.outputs["Color"], b.inputs["Base Color"]); b.inputs["Roughness"].default_value = 0.5
    return m


def flaeche_uv(o, achse_u=0, achse_v=2):
    uv = o.data.uv_layers[0].data
    us = [o.data.vertices[l.vertex_index].co[achse_u] for l in o.data.loops]; vs = [o.data.vertices[l.vertex_index].co[achse_v] for l in o.data.loops]
    for i in range(len(us)):
        uv[i].uv = ((us[i] - min(us)) / (max(us) - min(us) or 1), (vs[i] - min(vs)) / (max(vs) - min(vs) or 1))


def zubehoer(B, m):
    st = WB.mat_einfach("stahl_werkzeug_chrom", (0.62, 0.63, 0.65), 0.22, 1.0)
    holz = WB.mat_einfach("holz_stiel_esche", (0.50, 0.32, 0.15), 0.55, 0.0)
    farben = {"rot": (0.55, 0.03, 0.02), "gelb": (0.75, 0.50, 0.02), "blau": (0.03, 0.10, 0.45), "gruen": (0.04, 0.30, 0.06), "schwarz": (0.025, 0.025, 0.025)}
    km = {k: WB.mat_einfach("kunststoff_griff_" + k, c, 0.5, 0.0) for k, c in farben.items()}
    yw = TIEFE / 2 - 0.036           # Vorderseite Lochwand
    z0 = HOEHE                       # Plattenoberkante
    # Haken (Lochwandhaken 4 mm) + Gabelschluessel-Satz 8..19, gestaffelt
    for i, lg in enumerate((0.13, 0.145, 0.16, 0.175, 0.19, 0.205, 0.22)):
        x = -0.78 + i * 0.038
        B.box(st, x - 0.003, x + 0.003, yw - 0.03, yw, z0 + 0.86, z0 + 0.866, fase=0.0)            # Haken
        B.box(st, x - 0.008 - i * 0.0008, x + 0.008 + i * 0.0008, yw - 0.012, yw - 0.006, z0 + 0.86 - lg, z0 + 0.858, fase=0.002)
        B.box(st, x - 0.014, x + 0.014, yw - 0.013, yw - 0.005, z0 + 0.86 - lg - 0.03, z0 + 0.86 - lg, fase=0.004)   # Maul
    # Schraubendreher: Griffhalter-Leiste + 6 Dreher
    B.box(m["gestell"], -0.42, -0.06, yw - 0.05, yw, z0 + 0.60, z0 + 0.615, fase=0.002)
    for i, f in enumerate(("rot", "gelb", "blau", "gruen", "rot", "schwarz")):
        x = -0.39 + i * 0.058
        B.box(km[f], x - 0.011, x + 0.011, yw - 0.036, yw - 0.014, z0 + 0.615, z0 + 0.71, fase=0.005)
        B.box(st, x - 0.0025, x + 0.0025, yw - 0.028, yw - 0.022, z0 + 0.45 + (i % 3) * 0.03, z0 + 0.60, fase=0.0)
    # Hammer: Eschenstiel + Kopf
    B.box(st, 0.05, 0.08, yw - 0.02, yw, z0 + 0.82, z0 + 0.835, fase=0.0)
    B.box(holz, 0.115, 0.135, yw - 0.035, yw - 0.012, z0 + 0.50, z0 + 0.82, fase=0.006)
    B.box(st, 0.08, 0.17, yw - 0.042, yw - 0.006, z0 + 0.82, z0 + 0.85, fase=0.004)
    # Kombizange: rote Griffe, Stahlkopf
    for s in (-1, 1):
        B.box(km["rot"], 0.30 + s * 0.012 - 0.008, 0.30 + s * 0.012 + 0.008, yw - 0.025, yw - 0.01, z0 + 0.62, z0 + 0.76, fase=0.004)
    B.box(st, 0.286, 0.314, yw - 0.027, yw - 0.008, z0 + 0.76, z0 + 0.82, fase=0.004)
    # Nusskasten auf Ablage rechts
    B.box(m["gestell"], 0.48, 0.86, yw - 0.12, yw, z0 + 0.30, z0 + 0.312, fase=0.002)
    B.box(km["schwarz"], 0.50, 0.84, yw - 0.11, yw - 0.01, z0 + 0.312, z0 + 0.36, fase=0.006)
    for i in range(9):
        bpy.ops.mesh.primitive_cylinder_add(vertices=12, radius=0.010 + i * 0.0012, depth=0.035, location=(0.52 + i * 0.036, yw - 0.06, z0 + 0.378))
        c = bpy.context.object; c.data.materials.append(st); B.obs.append(c)
    # rote Dose (Kriechoel) auf der Platte
    bpy.ops.mesh.primitive_cylinder_add(vertices=24, radius=0.033, depth=0.16, location=(0.92, 0.18, z0 + 0.08))
    c = bpy.context.object; c.data.materials.append(WB.mat_einfach("lack_dose_rot", (0.45, 0.02, 0.02), 0.35, 0.8)); B.obs.append(c)
    # Schraubstock (Poly Haven CC0, blau wie alter Block) vorn rechts, Werkzeugkoffer auf dem Unterboden
    ph_modell(B, "bench_vice_01", 0.26, (0.62, -TIEFE / 2 + 0.11, z0), drehung=0.0, farbe=(0.22, 0.38, 1.0, 1.0))

    def koffer_zu(neu):   # Deckel geschlossen, Einsatz unten (alter Block: geschlossener schwarzer Koffer)
        for o in neu:
            if o.name.startswith("metal_toolbox_lid"):
                o.rotation_mode = "XYZ"; o.rotation_euler = (0, 0, 0)
            if o.name.startswith("metal_toolbox_tray"):
                o.location.z -= 0.06
    ph_modell(B, "metal_toolbox", 0.48, (0.20, 0.02, 0.195), farbe=(0.12, 0.12, 0.13, 1.0), vorher=koffer_zu)
    # Charakter (Lord 16.12. 18:35): Aufkleber am Rollschrank, Putzlappen, Kaffeebecher, Steckdosenleiste mit Kabel, Schrauben
    xs0 = -0.93
    B.box(aufkleber_mat("rabenmark_werkzeug", "RABENMARK\nWERKZEUG", (200, 160, 20), (20, 20, 20)), xs0 - 0.0015, xs0, -0.25, -0.05, 0.45, 0.55, fase=0.0)
    flaeche_uv(B.obs[-1], 1, 2)
    B.box(aufkleber_mat("landtank_oel", "LANDTANK\nMOTORÖL", (20, 70, 140), (235, 235, 230), rund=True), xs0 - 0.0015, xs0, 0.02, 0.18, 0.62, 0.70, fase=0.0)
    flaeche_uv(B.obs[-1], 1, 2)
    B.box(aufkleber_mat("pruefung", "GEPRÜFT\n03/19", (235, 235, 225), (180, 20, 20)), -0.40, -0.30, TIEFE / 2 - 0.0365, TIEFE / 2 - 0.036, z0 + 0.12, z0 + 0.17, fase=0.0)
    flaeche_uv(B.obs[-1], 0, 2)
    lap = WB.mat_einfach("stoff_putzlappen_rot", (0.30, 0.05, 0.04), 0.95, 0.0)
    B.box(lap, -0.20, 0.02, -0.20, 0.02, z0, z0 + 0.018, fase=0.008)          # zusammengeknuellter Lappen (flach)
    B.box(lap, -0.16, -0.04, -0.16, -0.02, z0 + 0.018, z0 + 0.03, fase=0.005)
    bpy.ops.mesh.primitive_cylinder_add(vertices=20, radius=0.042, depth=0.095, location=(-0.55, 0.12, z0 + 0.0475))
    c = bpy.context.object; c.data.materials.append(WB.mat_einfach("kunststoff_becher_weiss", (0.70, 0.68, 0.62), 0.4, 0.0)); B.obs.append(c)
    B.box(km["schwarz"], -0.30, 0.10, TIEFE / 2 - 0.10, TIEFE / 2 - 0.05, z0 + 0.05, z0 + 0.09, fase=0.008)   # Steckdosenleiste am Lochwandfuss
    for i in range(4):
        B.box(WB.mat_einfach("kunststoff_dose_grau", (0.25, 0.25, 0.26), 0.5, 0.0), -0.27 + i * 0.09, -0.21 + i * 0.09, TIEFE / 2 - 0.102, TIEFE / 2 - 0.098, z0 + 0.055, z0 + 0.085, fase=0.002)
    B.rohr(km["schwarz"], (0.10, TIEFE / 2 - 0.075, z0 + 0.07), (0.85, TIEFE / 2 - 0.075, z0 + 0.07), 0.009)    # Kabel zur Seite
    B.rohr(km["schwarz"], (0.85, TIEFE / 2 - 0.075, z0 - 0.3), (0.85, TIEFE / 2 - 0.075, z0 + 0.07), 0.009)
    for x in (-L / 2 + 0.09, L / 2 - 0.09):   # Lochwandschrauben
        for z in (z0 + 0.10, z0 + LW - 0.07):
            bpy.ops.mesh.primitive_cylinder_add(vertices=10, radius=0.008, depth=0.006, rotation=(math.pi / 2, 0, 0), location=(x, TIEFE / 2 - 0.038, z))
            c = bpy.context.object; c.data.materials.append(st); B.obs.append(c)
    # Schild "WERKSTATT MUELLER" auf der untersten Schublade (bewegt sich mit)
    x0, br = -0.93, 0.55
    B.box(schild_mat(), x0 + 0.06, x0 + br - 0.06, -TIEFE / 2 + 0.005 - 0.024, -TIEFE / 2 + 0.005 - 0.020, 0.13, 0.175, fase=0.0, uvm=1.0, name="schublade_5")
    o = B.obs[-1]   # Schildbild 1:1 auf die Vorderflaeche
    uv = o.data.uv_layers[0].data
    xs = [o.data.vertices[l.vertex_index].co.x for l in o.data.loops]; zs = [o.data.vertices[l.vertex_index].co.z for l in o.data.loops]
    for i, l in enumerate(o.data.loops):
        uv[i].uv = ((xs[i] - min(xs)) / (max(xs) - min(xs)), (zs[i] - min(zs)) / (max(zs) - min(zs)))


if __name__ == "__main__":
    p, masse = WB.werkbank(NAME, L, "anthrazit", "feuerrot", [(-0.93, 0.55, [0.12, 0.12, 0.14, 0.16, 0.20])], lochwand=True,
                           tiefe=TIEFE, hoehe=HOEHE, lw_hoehe=LW, extra=zubehoer)
    json.dump({NAME: {"pfad": p, "masse_m": masse, "zustand": "heil"}}, open(os.path.join(WB.AUS, "kfz_werkbank_ergebnis.json"), "w"), indent=1)
