"""Motorrad (Enduro) aus dem Fab-Gratis-Modell „Post Apocalyptic Motorcycle – Rigged Off Road Enduro Bike“ umbauen.

Master v19 Kap. 11h („Motorrad: schnell und wendig, wenig Stauraum, verlangt Balance“), 11 (Einsteigen, Sitzen, Steuerung …).
Das Modell bringt Rumpf, Vorderrad, Hinterrad, Schwinge und Bremssattel als getrennte Teile mit, aber Gabel, Lenker,
Scheinwerfer und Spiegel stecken im Rumpf. Dieses Skript
  1. trennt den Rumpf in lose Teile und hängt alles, was vor der Lenkachse liegt, an den Knoten „Lenkung“,
  2. skaliert auf reale Enduro-Maße (Radstand ~1,48 m, Rad Ø ~0,71 m),
  3. benennt die Knoten wie beim Fahrrad (Vorderrad, Hinterrad, Lenkung, Griff_L, Griff_R; Lenkung trägt Vorderrad),
  4. baut die Texturen (Dirty-Satz) auf 2K mit ORM (R=AO, G=Rauheit, B=Metall) und OpenGL-Normalen um.

Blender: X rechts, Y vorn, Z oben → Godot: -Z vorn. Ursprung = Boden in der Mitte zwischen den Achsen.

Aufruf:  python3 tools/fahrzeuge/motorrad_bau.py <Ordner sk_rsg_bike_reskin_fbx> <Ziel.glb>
"""
import sys, os, math, tempfile
import bpy, mathutils
from mathutils import Vector, Matrix
from PIL import Image, ImageOps
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from logo_weg import fill as logo_weg

SRC = sys.argv[-2]
OUT = sys.argv[-1]
SCALE = 0.81            # Fab-Modell ist ~1,23× zu groß (Radstand 1,83 m → 1,48 m)
TEX = 2048

# ---------------------------------------------------------------- Texturen
tmp = tempfile.mkdtemp(prefix='motorrad_')
def prep(n):
    L = lambda k: Image.open(os.path.join(SRC, 'Dirty', f'SK_RSG_Bike_Body_{n}_Dirty_{k}.png'))
    rs = lambda im, mode: im.convert(mode).resize((TEX, TEX), Image.LANCZOS)
    bc = rs(L('BC'), 'RGB')
    if n == '01':   # Schädel-Graffito auf dem Tank und Reifen-Schriftzug „Retrostyle“ entfernen (Schrift/Logo-Regel)
        bc, _ = logo_weg(bc, (0.555, 0.565, 0.735, 0.71), 100, (0.1, 0.0))
        bc, _ = logo_weg(bc, (0.10, 0.50, 0.14, 0.66), 85, (0.0, 0.2))
    bc.save(f'{tmp}/m{n}_basecolor.png')
    r, g, b = rs(L('N'), 'RGB').split()
    Image.merge('RGB', (r, ImageOps.invert(g), b)).save(f'{tmp}/m{n}_normal.png')   # Unreal (DirectX) → glTF (OpenGL)
    Image.merge('RGB', (rs(L('AO'), 'L'), rs(L('R'), 'L'), rs(L('M'), 'L'))).save(f'{tmp}/m{n}_orm.png')
for n in ('01', '02'): prep(n)

def material(name, n):
    m = bpy.data.materials.new(name); m.use_nodes = True
    nt = m.node_tree; bsdf = nt.nodes['Principled BSDF']
    def img(kind, color):
        t = nt.nodes.new('ShaderNodeTexImage'); t.image = bpy.data.images.load(f'{tmp}/m{n}_{kind}.png')
        t.image.name = f'motorrad{n}_{kind}'
        if not color: t.image.colorspace_settings.name = 'Non-Color'
        return t
    bc = img('basecolor', True); nt.links.new(bc.outputs[0], bsdf.inputs['Base Color'])
    orm = img('orm', False); sep = nt.nodes.new('ShaderNodeSeparateColor')
    nt.links.new(orm.outputs[0], sep.inputs[0])
    nt.links.new(sep.outputs[1], bsdf.inputs['Roughness']); nt.links.new(sep.outputs[2], bsdf.inputs['Metallic'])
    # AO als glTF-Occlusion (Exporter liest die Gruppe „glTF Material Output“)
    grp = bpy.data.node_groups.get('glTF Material Output') or bpy.data.node_groups.new('glTF Material Output', 'ShaderNodeTree')
    if 'Occlusion' not in grp.interface.items_tree:
        grp.interface.new_socket('Occlusion', in_out='INPUT', socket_type='NodeSocketFloat')
    g = nt.nodes.new('ShaderNodeGroup'); g.node_tree = grp
    nt.links.new(sep.outputs[0], g.inputs['Occlusion'])
    nm = img('normal', False); nmap = nt.nodes.new('ShaderNodeNormalMap')
    nt.links.new(nm.outputs[0], nmap.inputs['Color']); nt.links.new(nmap.outputs[0], bsdf.inputs['Normal'])
    return m

# ---------------------------------------------------------------- Import, ausrichten, skalieren
bpy.ops.wm.read_factory_settings(use_empty=True)
bpy.ops.import_scene.fbx(filepath=os.path.join(SRC, 'SK_RSG_Bike.fbx'))
MAT = {'body_1_pack': material('motorrad_rumpf', '01'), 'body_2': material('motorrad_teile', '02')}
def get(sfx): return next(o for o in bpy.data.objects if o.type == 'MESH' and o.name.endswith(sfx))
body, wB, wF = get('bike_01'), get('Back_Wheel'), get('Front_Wheel')
swing, brake = get('depreciation_01'), get('rudder_01')
# Material-Slots: unbenutzte Slots (body_1, equipment) fallen weg, Rest auf neue Materialien
for o in (body, wB, wF, swing, brake):
    for s in o.material_slots:
        s.material = MAT.get(s.material.name, MAT['body_2'])
# Weltlage einbacken, dann 180° um Z (Front → +Y), skalieren
R = Matrix.Rotation(math.pi, 4, 'Z') @ Matrix.Scale(SCALE, 4)
for o in (body, wB, wF, swing, brake):
    o.data.transform(R @ o.matrix_world); o.matrix_world = Matrix()
def bounds(objs):
    vs = [v.co for o in objs for v in o.data.vertices]
    return Vector([min(v[i] for v in vs) for i in range(3)]), Vector([max(v[i] for v in vs) for i in range(3)])
def center(o):
    mn, mx = bounds([o]); return (mn + mx) / 2
FA, RA = center(wF), center(wB)          # Radmitten (Achsen)
mn, _ = bounds([wF, wB])
shift = Vector((-(FA.x + RA.x) / 2, -(FA.y + RA.y) / 2, -mn.z))
for o in (body, wB, wF, swing, brake): o.data.transform(Matrix.Translation(shift))
FA += shift; RA += shift
print('Radstand', round((FA - RA).length, 3), 'Radradius', round(FA.z, 3))

# ---------------------------------------------------------------- Lenkachse aus den Gabelholmen
bpy.context.view_layer.objects.active = body
for o in bpy.data.objects: o.select_set(o == body)
bpy.ops.object.mode_set(mode='EDIT'); bpy.ops.mesh.select_all(action='SELECT')
bpy.ops.mesh.separate(type='LOOSE'); bpy.ops.object.mode_set(mode='OBJECT')
parts = [o for o in bpy.data.objects if o.type == 'MESH' and o.name.startswith(body.name)]
# Gabelholme = die zwei längsten Teile, die unten an der Vorderachse beginnen
def span(o):
    mn, mx = bounds([o]); return mx.z - mn.z
legs = sorted([o for o in parts if abs(bounds([o])[0].z - (FA.z - 0.0)) < 0.08 and bounds([o])[1].y > FA.y - 0.1], key=span)[-2:]
lo = sum((min((v.co for v in o.data.vertices), key=lambda c: c.z) for o in legs), Vector()) / 2
hi = sum((max((v.co for v in o.data.vertices), key=lambda c: c.z) for o in legs), Vector()) / 2
axis = (hi - lo); axis.x = 0; axis.normalize()
A0 = Vector((0, lo.y, lo.z))
fwd_n = Vector((0, axis.z, -axis.y))      # senkrecht zur Lenkachse, nach vorn (+Y)
if fwd_n.y < 0: fwd_n = -fwd_n
print('Lenkachse Neigung', round(math.degrees(math.atan2(axis.y, axis.z)), 1), 'Grad')
def behind(o): return min((v.co - A0).dot(fwd_n) for v in o.data.vertices)
zbar = max(bounds([o])[1].z for o in parts)
# vor der Achse ODER oben am Lenker (Hebel, Spiegel, Griffe ragen nach hinten)
# Lenkerrohr: breites Teil oben (> 40 cm quer) gehört zur Lenkung, auch wenn es weit nach hinten gekröpft ist
# (PC-Bild 15.12.: sonst bleibt das Rohr beim Einlenken stehen und die Griffe lösen sich davon)
def breit(o):
    mn, mx = bounds([o]); return mx.x - mn.x > 0.40 and mn.z > zbar - 0.40
steer_parts = [o for o in parts if bounds([o])[0].z > 0.15 and (behind(o) > -0.06 or (bounds([o])[0].z > zbar - 0.16 and behind(o) > -0.25) or breit(o))]
for o in steer_parts:
    if breit(o): print('Lenkerrohr', o.name, [round(x, 2) for x in bounds([o])[0]], [round(x, 2) for x in bounds([o])[1]])
rest = [o for o in parts if o not in steer_parts]
print('Lenkteile', len(steer_parts), 'Rumpfteile', len(rest))
def join(objs, name):
    for o in bpy.data.objects: o.select_set(o in objs)
    bpy.context.view_layer.objects.active = objs[0]
    if len(objs) > 1: bpy.ops.object.join()
    o = bpy.context.view_layer.objects.active; o.name = name; o.data.name = name
    return o
lenk_mesh = join(steer_parts + [brake], 'Gabel_Lenker')
rumpf = join(rest, 'Rumpf')
swing.name = 'Schwinge'
wF.name = 'Vorderrad_Teil'; wB.name = 'Hinterrad_Teil'

# Griffe: äußerste Teile oben links/rechts am Lenker
zmax = max(v.co.z for v in lenk_mesh.data.vertices)
bar = [v.co for v in lenk_mesh.data.vertices if v.co.z > zmax - 0.12]
def grip(side):
    pts = [c for c in bar if c.x * side > 0.25]
    xs = sorted(c.x * side for c in pts); xo = xs[-1]
    sel = [c for c in pts if c.x * side > xo - 0.10]
    return sum(sel, Vector()) / len(sel)
GL, GR = grip(-1), grip(1)
print('Griffe', [round(x, 3) for x in GL], [round(x, 3) for x in GR])

# ---------------------------------------------------------------- Hierarchie wie beim Fahrrad
def empty(name, loc, parent=None, rot=None):
    e = bpy.data.objects.new(name, None); bpy.context.scene.collection.objects.link(e)
    e.matrix_world = Matrix.Translation(loc) @ (rot.to_4x4() if rot else Matrix())
    if parent: e.parent = parent; e.matrix_parent_inverse = parent.matrix_world.inverted()
    return e
root = empty('Motorrad', Vector())
# Lenkachse: Drehpunkt auf Höhe der Vorderachse projiziert, lokale Z = Achse
A = A0 + axis * ((FA - A0).dot(axis))
steer_rot = axis.to_track_quat('Z', 'Y').to_matrix()   # lokale Z = Lenkachse, lokale Y zeigt nach vorn
lenk = empty('Lenkung', A, root, steer_rot)
vr = empty('Vorderrad', FA, lenk); hr = empty('Hinterrad', RA, root)
vr.matrix_world = Matrix.Translation(FA)
def attach(o, parent):
    o.data.transform(parent.matrix_world.inverted())
    o.parent = parent; o.matrix_parent_inverse = Matrix(); o.matrix_basis = Matrix()
for o, p in ((wF, vr), (wB, hr), (lenk_mesh, lenk), (rumpf, root), (swing, root)):
    attach(o, p)
gl = empty('Griff_L', GL, lenk); gr = empty('Griff_R', GR, lenk)
for g in (gl, gr):
    w = g.matrix_world.copy(); g.matrix_world = Matrix.Translation(w.to_translation())
for o in bpy.data.objects:
    if o.type == 'MESH':
        for f in o.data.polygons: f.use_smooth = True
tris = sum(sum(len(p.vertices) - 2 for p in o.data.polygons) for o in bpy.data.objects if o.type == 'MESH')
print('DREIECKE', tris)
os.makedirs(os.path.dirname(OUT), exist_ok=True)
bpy.ops.export_scene.gltf(filepath=OUT, export_format='GLB', export_yup=True, export_apply=True,
                          export_image_format='JPEG', export_jpeg_quality=90)
from glb_jpeg_strip import fix as jpeg_strip
jpeg_strip(OUT)   # Blender schreibt ICC-Profile in JPEGs (Asset-Test: keine Fremd-Metadaten)
print('OK', OUT)
