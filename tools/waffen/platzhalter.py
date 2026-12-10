"""Platzhalter-Modelle für Nahkampfwaffen und Werkzeuge (Waffen-Plan W1), eigene einfache Formen.
Konvention (Godot-Raum nach Export): Ursprung = Griffpunkt der rechten Hand, Stiel entlang +Y (Kopf oben),
Schneide/Schlagfläche nach -Z (vorn). Marker (leere Knoten): Hand_R, Hand_L (beidhändig), Klinge_A/Klinge_B
(Anfang/Ende der Trefferstrecke für den gefegten Schlag). Hand-Marker: Y = Stielachse zur Zeigefingerseite,
Z = Handflächennormale (Handfläche zum Stiel hin).
Blender: Z oben, -Y vorn wird nach Export zu Godot Y oben, -Z vorn  => in Blender Schneide nach +Y.
Aufruf: python platzhalter.py <zielordner>"""
import sys, math, bpy, bmesh
from mathutils import Vector, Matrix
OUT = sys.argv[-1]

def reset():
    bpy.ops.wm.read_factory_settings(use_empty=True)

def mat(name, col, metal=0.0, rough=0.6):
    m = bpy.data.materials.get(name)
    if m: return m
    m = bpy.data.materials.new(name); m.use_nodes = True
    b = m.node_tree.nodes['Principled BSDF']
    b.inputs['Base Color'].default_value = (*col, 1); b.inputs['Metallic'].default_value = metal; b.inputs['Roughness'].default_value = rough
    return m

HOLZ = lambda: mat('holz', (0.32, 0.2, 0.11), 0, 0.75)
HOLZ_HELL = lambda: mat('holz_hell', (0.48, 0.34, 0.2), 0, 0.7)
STAHL = lambda: mat('stahl', (0.55, 0.55, 0.56), 1, 0.38)
STAHL_DUNKEL = lambda: mat('stahl_dunkel', (0.22, 0.22, 0.23), 1, 0.5)
ROST = lambda: mat('rost', (0.3, 0.16, 0.09), 0.6, 0.8)
TAPE = lambda: mat('klebeband', (0.03, 0.03, 0.03), 0, 0.7)
KUNST = lambda: mat('kunststoff', (0.05, 0.05, 0.05), 0, 0.55)

parts = []
def add(obj, m):
    obj.data.materials.append(m); parts.append(obj)
    for p in obj.data.polygons: p.use_smooth = True
    return obj

def cyl(r, h, z0, m, seg=16, r2=None, x=0.0, y=0.0):
    bm = bmesh.new()
    bmesh.ops.create_cone(bm, cap_ends=True, segments=seg, radius1=r, radius2=r if r2 is None else r2, depth=h)
    bmesh.ops.translate(bm, verts=bm.verts, vec=Vector((x, y, z0 + h / 2)))
    me = bpy.data.meshes.new('c'); bm.to_mesh(me); bm.free()
    o = bpy.data.objects.new('teil', me); bpy.context.scene.collection.objects.link(o)
    return add(o, m)

def box(sx, sy, sz, c, m, bevel=0.002, taper=None):
    bm = bmesh.new(); bmesh.ops.create_cube(bm, size=1)
    for v in bm.verts:
        v.co = Vector((v.co.x * sx, v.co.y * sy, v.co.z * sz))
        if taper and v.co.y > 0: v.co.x *= taper[0]; v.co.z *= taper[1]
    bmesh.ops.translate(bm, verts=bm.verts, vec=Vector(c))
    me = bpy.data.meshes.new('b'); bm.to_mesh(me); bm.free()
    o = bpy.data.objects.new('teil', me); bpy.context.scene.collection.objects.link(o)
    if bevel:
        md = o.modifiers.new('bv', 'BEVEL'); md.width = bevel; md.segments = 2
    add(o, m)
    for p in o.data.polygons: p.use_smooth = False
    return o

def empty(name, pos, rz=0.0):
    e = bpy.data.objects.new(name, None); bpy.context.scene.collection.objects.link(e)
    e.location = pos; e.rotation_euler = (0, 0, math.radians(rz)); e.empty_display_size = 0.03
    return e

def finish(name, grip_r, grip_l=None, blade=((0, 0, 0.3), (0, 0, 0.5))):
    """Alle Teile zusammenfügen, Ursprung auf den rechten Griffpunkt legen, Marker setzen, exportieren."""
    bpy.ops.object.select_all(action='DESELECT')
    for o in parts: o.select_set(True)
    bpy.context.view_layer.objects.active = parts[0]
    bpy.ops.object.convert(target='MESH')
    bpy.ops.object.join(); w = bpy.context.view_layer.objects.active; w.name = name
    off = Vector(grip_r)
    w.data.transform(Matrix.Translation(-off))
    ems = [empty('Hand_R', (0, 0, 0), -90)]
    if grip_l is not None: ems.append(empty('Hand_L', Vector(grip_l) - off, 90))
    ems.append(empty('Klinge_A', Vector(blade[0]) - off)); ems.append(empty('Klinge_B', Vector(blade[1]) - off))
    for e in ems: e.parent = w
    tris = sum(len(p.vertices) - 2 for p in w.data.polygons)
    bpy.ops.object.select_all(action='SELECT')
    bpy.ops.export_scene.gltf(filepath=f'{OUT}/{name}.glb', use_selection=True, export_format='GLB', export_yup=True, export_apply=True)
    print('WAFFE', name, 'Dreiecke', tris)

def nails(z, r, n, m):
    for i in range(n):
        a = i * 2.39996; zz = z + (i % 3) * 0.035
        o = cyl(0.0022, 0.045, 0, m, seg=6, r2=0.0012)
        o.rotation_euler = (math.pi / 2, 0, a + math.pi / 2); o.location = (math.cos(a) * (r - 0.01), math.sin(a) * (r - 0.01), zz)

# --- Holzkeule: 0,62 m, verdickt, ein paar Nägel
reset(); parts.clear()
# Griff wie ein echter Knüppel verjüngt (Regie 9.12.: Faust umschließt sichtbar erst bei ~30 mm), Knauf am Ende
cyl(0.019, 0.012, 0, HOLZ(), r2=0.0155); cyl(0.0155, 0.24, 0.012, HOLZ(), r2=0.016); cyl(0.016, 0.368, 0.252, HOLZ(), r2=0.042)
nails(0.47, 0.04, 7, ROST())
finish('keule', (0, 0, 0.09), blade=((0, 0, 0.35), (0, 0, 0.62)))

# --- Stahlrohr: 0,75 m, Griff mit Klebeband
reset(); parts.clear()
cyl(0.01685, 0.75, 0, STAHL_DUNKEL(), seg=18); cyl(0.0178, 0.2, 0.02, TAPE(), seg=18)   # DN25: Außen-Ø 33,7 mm, Band 1 mm
cyl(0.0171, 0.12, 0.5, ROST(), seg=18)
finish('rohr', (0, 0, 0.1), blade=((0, 0, 0.3), (0, 0, 0.75)))

# --- Machete: Griff 0,14 m, Klinge 0,45 m, Schneide vorn (+Y in Blender)
reset(); parts.clear()
# 10.12.: Griffquerschnitt wie das 7DtD-Item (w7_Machete: 18 × ~50 mm), sonst schließt die 7DtD-Faust ins Leere (Lord: „nur Fingerspitzen“)
box(0.018, 0.05, 0.14, (0, 0, 0.07), KUNST(), 0.006)
for z in (0.04, 0.1): cyl(0.0035, 0.018, 0, STAHL(), seg=8).rotation_euler = (0, math.pi / 2, 0); parts[-1].location = (-0.010, 0, z)
bl = box(0.003, 0.05, 0.42, (0, 0.006, 0.35), STAHL(), 0.0008, taper=(1.0, 1.0))
# Spitze: oberste Ecke der Klinge schräg
cyl(0.003, 0.002, 0.14, STAHL_DUNKEL(), seg=8)
finish('machete', (0, 0, 0.07), blade=((0, 0.02, 0.18), (0, 0.02, 0.56)))

# --- Axt: Stiel 0,85 m, Kopf oben, Schneide vorn
# 9.12.: 7DtD-Vorschlaghammer-Griff (Regie-Arme R1) hält die Hände 32–35 cm auseinander → Stiel verlängert, rechte Hand bei 0,40 m
reset(); parts.clear()
# 9.12. Regie: Stiel rund Ø 32 mm (R4b-Faust ist für r 15,5–16 geschlossen, Stieldrehung 60 dann egal)
cyl(0.016, 0.85, 0, HOLZ_HELL(), seg=24)
box(0.03, 0.06, 0.07, (0, -0.005, 0.81), STAHL_DUNKEL(), 0.003)
box(0.012, 0.11, 0.1, (0, 0.08, 0.81), STAHL(), 0.002, taper=(0.3, 1.5))   # Kopf gesamt 0,17 m
# Zweihänder: rechte Hand oben am Stiel, linke am Stielende (Rechtshänder, wie die Ego-Schwungclips)
finish('axt', (0, 0, 0.40), grip_l=(0, 0, 0.05), blade=((0, 0.12, 0.77), (0, 0.12, 0.85)))

# --- Vorschlaghammer: Stiel 0,95 m, Kopf 0,16 m quer (9.12.: Hände 35 cm auseinander wie im 7DtD-Griff)
reset(); parts.clear()
cyl(0.016, 0.95, 0, HOLZ_HELL(), seg=24)   # 9.12. Regie: rund Ø 32 mm
box(0.065, 0.17, 0.065, (0, 0, 0.94), STAHL_DUNKEL(), 0.006)
finish('vorschlaghammer', (0, 0, 0.42), grip_l=(0, 0, 0.07), blade=((0, 0.08, 0.9), (0, 0.08, 0.98)))

# --- Spitzhacke: Stiel 0,85 m, Kopf mit zwei Spitzen
reset(); parts.clear()
box(0.028, 0.036, 0.85, (0, 0, 0.425), HOLZ_HELL(), 0.006)
box(0.035, 0.05, 0.05, (0, 0, 0.83), STAHL_DUNKEL(), 0.004)
box(0.022, 0.25, 0.03, (0, 0.135, 0.81), STAHL_DUNKEL(), 0.003, taper=(0.25, 0.25))   # Kopf gesamt 0,48 m
box(0.03, 0.22, 0.03, (0, -0.12, 0.82), STAHL_DUNKEL(), 0.003, taper=(1.0, 1.0))
finish('spitzhacke', (0, 0, 0.29), grip_l=(0, 0, 0.09), blade=((0, 0.22, 0.8), (0, 0.25, 0.8)))

# --- Schaufel: Stiel 0,9 m, Blatt oben vorn
reset(); parts.clear()
cyl(0.017, 0.75, 0, HOLZ_HELL(), seg=14)
cyl(0.02, 0.12, 0.72, STAHL_DUNKEL(), seg=14, r2=0.03)
box(0.22, 0.03, 0.26, (0, 0.012, 0.95), STAHL_DUNKEL(), 0.003, taper=(0.9, 1.0))
finish('schaufel', (0, 0, 0.08), grip_l=(0, 0, 0.28), blade=((0, 0.02, 0.9), (0, 0.02, 1.08)))
