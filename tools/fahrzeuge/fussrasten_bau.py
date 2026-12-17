"""Fußrasten für das Motorrad (Enduro) bauen: game/assets/fahrzeuge/motorrad/fussrasten.glb

Master v19 Kap. 11h („Motorrad … verlangt Balance“), Kap. 11 (Sitzen, Steuerung). Das Fab-Modell hat keine Fahrer-Rasten,
die Füße des Fahrerkörpers standen deshalb in der Luft (Lord 17.12.). 7 Days liefert für das Motorrad keine Rasten-Zahlen
(vehicles.xml und das Prefab VMotorcycleP haben nur Griff-IK), deshalb liegt die Raste dort, wo Sattel, Rahmen und
Fahrerbein sie bei einer Enduro haben: VehicleDef.Motorrad.Rast (rechts, links gespiegelt), Oberkante = Fußsohle.

Aufbau je Seite: Halter am Rahmen (Gabelkopf), Bolzen längs, Raste als offener Stahlrahmen mit Zähnen oben (MX-Raste),
Rückholfeder. Ein Material „Raste_Stahl“ (dunkler, abgenutzter Stahl), ohne Textur. Blender: X rechts, Y vorn, Z oben.

Aufruf:  python3 tools/fahrzeuge/fussrasten_bau.py <Ziel.glb> [rast_x rast_y rast_z]   (Godot-Modellraum, Standard 0.21 0.40 0.08)
"""
import sys, math
import bpy, bmesh
from mathutils import Vector, Matrix

args = sys.argv[sys.argv.index('--') + 1:] if '--' in sys.argv else sys.argv[1:]
OUT = args[0]
RX, RY, RZ = (float(a) for a in args[1:4]) if len(args) >= 4 else (0.21, 0.40, 0.08)
RAHMEN_X = 0.085     # Rahmenaußenkante auf Rastenhöhe (am Modell gemessen: Rumpf bei z 0,05–0,10, y 0,40–0,45 bis x 0,08)

bpy.ops.wm.read_factory_settings(use_empty=True)
mat = bpy.data.materials.new('Raste_Stahl'); mat.use_nodes = True
b = mat.node_tree.nodes['Principled BSDF']
b.inputs['Base Color'].default_value = (0.055, 0.055, 0.058, 1); b.inputs['Metallic'].default_value = 0.85
b.inputs['Roughness'].default_value = 0.55

def box(bm, c, s):
    r = bmesh.ops.create_cube(bm, size=1.0)
    for v in r['verts']: v.co = Vector((c[0] + v.co.x * s[0], c[1] + v.co.y * s[1], c[2] + v.co.z * s[2]))

def zyl(bm, c, r, l, achse, seg=12):
    m = Matrix.Translation(c) @ ({'x': Matrix.Rotation(math.pi / 2, 4, 'Y'), 'y': Matrix.Rotation(math.pi / 2, 4, 'X'), 'z': Matrix.Identity(4)}[achse])
    bmesh.ops.create_cone(bm, cap_ends=True, segments=seg, radius1=r, radius2=r, depth=l, matrix=m)

def zahn(bm, c, h=0.008, w=0.006):
    """Zahn = kleine Pyramide (Spitze nach oben)."""
    r = bmesh.ops.create_cone(bm, cap_ends=True, segments=4, radius1=w, radius2=0.0012, depth=h,
                              matrix=Matrix.Translation(Vector((c[0], c[1], c[2] + h / 2))) @ Matrix.Rotation(math.pi / 4, 4, 'Z'))

def raste(seite):
    """Rechte Raste bauen (seite=+1), links gespiegelt. Oberkante der Zähne = Rastenpunkt."""
    bm = bmesh.new()
    x0, x1 = RAHMEN_X, RX + 0.055 * 1.0            # vom Rahmen bis 5,5 cm über den Rastenpunkt hinaus
    yb = -RZ                                         # Godot z → Blender -y
    top = RY - 0.008                                 # Rahmenoberkante, Zähne stehen 8 mm darüber
    # Halter (Gabelkopf) am Rahmen: Platte + zwei Wangen
    box(bm, ((x0 + 0.012), yb, top - 0.02), (0.024, 0.05, 0.05))
    for dy in (-0.022, 0.022): box(bm, (x0 + 0.032, yb + dy, top - 0.016), (0.02, 0.006, 0.03))
    zyl(bm, Vector((x0 + 0.034, yb, top - 0.016)), 0.0055, 0.056, 'y')        # Bolzen längs
    zyl(bm, Vector((x0 + 0.034, yb + 0.03, top - 0.016)), 0.0075, 0.004, 'y')  # Bolzenkopf
    # Raste: offener Rahmen (zwei Längsholme, Stirnsteg, Querstege)
    xa, xb = x0 + 0.04, x1
    L = xb - xa
    for dy in (-0.024, 0.024): box(bm, ((xa + xb) / 2, yb + dy, top - 0.009), (L, 0.007, 0.018))
    box(bm, (xb - 0.004, yb, top - 0.009), (0.008, 0.055, 0.018))
    for f in (0.3, 0.62): box(bm, (xa + L * f, yb, top - 0.011), (0.005, 0.045, 0.012))
    box(bm, ((xa + xb) / 2, yb, top - 0.019), (L, 0.05, 0.003))                # Bodenblech gegen Durchsicht
    # Zähne oben auf beiden Holmen
    n = 6
    for i in range(n):
        x = xa + 0.008 + (L - 0.016) * i / (n - 1)
        for dy in (-0.024, 0.024): zahn(bm, (x, yb + dy, top))
    # Rückholfeder (Ring-Windungen) am Halter
    for i in range(5):
        bmesh.ops.create_cone(bm, cap_ends=False, segments=10, radius1=0.006, radius2=0.006, depth=0.0025,
                              matrix=Matrix.Translation(Vector((x0 + 0.034, yb - 0.006 + i * 0.003, top - 0.03))) @ Matrix.Rotation(math.pi / 2, 4, 'X'))
    if seite < 0:
        bmesh.ops.scale(bm, vec=Vector((-1, 1, 1)), verts=bm.verts)
        bmesh.ops.reverse_faces(bm, faces=bm.faces)
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
    me = bpy.data.meshes.new('Raste_' + ('R' if seite > 0 else 'L')); bm.to_mesh(me); bm.free()
    for p in me.polygons: p.use_smooth = False
    me.materials.append(mat)
    ob = bpy.data.objects.new(me.name, me); bpy.context.scene.collection.objects.link(ob)
    return ob

for s in (1, -1): raste(s)
bpy.ops.export_scene.gltf(filepath=OUT, export_format='GLB', export_yup=True, export_apply=True)
print('FUSSRASTEN', OUT)
