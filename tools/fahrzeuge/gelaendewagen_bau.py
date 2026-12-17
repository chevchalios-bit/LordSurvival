"""Geländewagen (Sketchfab „Lada Niva“, Greg McKechnie, CC BY 4.0) → game/assets/fahrzeuge/gelaendewagen/gelaendewagen.glb
Aufruf: python3 gelaendewagen_bau.py <ordner mit scene.gltf> <ziel.glb>
Vorher: reifen_schrift_weg.py und matten_logo_weg.py auf textures/ anwenden (Ausgabe zurück in textures/).
Marke weg (Lord-Regel keine Logos/Schrift): Kühler-Emblem und Kennzeichen entfernt, im Spiel „Geländewagen“.
Knoten: Rad_VL/VR/HL/HR (Ursprung Radmitte), Lenkrad (lokale Achse Y = Lenksäule), Griff_L/R (Kranz 9/3 Uhr), Sitz (Fahrersitz oben),
Tuer_L/R (Scharnier vorn, Achse lokal Y). Vorn = −Z in Godot (Blender +Y). Maßstab 0,0107: Rad Ø 0,70 m, Radstand 2,15 m (real 2,20)."""
import bpy, sys, os, mathutils, math
src, ziel = sys.argv[-2], sys.argv[-1]
S = 0.0107
WEG = ('badge_low', 'number_plate_low')
bpy.ops.wm.read_factory_settings(use_empty=True)
bpy.ops.import_scene.gltf(filepath=os.path.join(src, 'scene.gltf'))
bpy.context.view_layer.update()
rot = mathutils.Matrix.Rotation(math.pi, 4, 'Z') @ mathutils.Matrix.Scale(S, 4)
meshes = []
for o in list(bpy.data.objects):
    if o.type != 'MESH': continue
    if any(o.name.startswith(w) for w in WEG): bpy.data.objects.remove(o); continue
    mw = o.matrix_world.copy(); o.parent = None; o.matrix_world = rot @ mw; meshes.append(o)
for o in list(bpy.data.objects):
    if o.type != 'MESH': bpy.data.objects.remove(o)
bpy.context.view_layer.update()
for o in meshes:
    if o.data.users > 1: o.data = o.data.copy()
    bpy.context.view_layer.objects.active = o
    for x in bpy.data.objects: x.select_set(x == o)
    bpy.ops.object.transform_apply(location=True, rotation=True, scale=True)
zmin = min(v.co.z for o in meshes for v in o.data.vertices)
for o in meshes:
    for v in o.data.vertices: v.co.z -= zmin
def bb(o):
    vs = [v.co for v in o.data.vertices]; return [min(v[i] for v in vs) for i in range(3)], [max(v[i] for v in vs) for i in range(3)]
root = bpy.data.objects.new('Gelaendewagen', None); bpy.context.scene.collection.objects.link(root)
def leer(name, m, parent):
    e = bpy.data.objects.new(name, None); bpy.context.scene.collection.objects.link(e); e.parent = parent; e.matrix_world = m; return e
def haenge(o, e):
    mi = e.matrix_world.inverted()
    for v in o.data.vertices: v.co = mi @ v.co
    o.parent = e; o.matrix_parent_inverse.identity(); o.matrix_world = e.matrix_world.copy()
for o in meshes:
    if o.name.startswith('wheel_low'):
        mn, mx = bb(o); c = mathutils.Vector([(mn[i] + mx[i]) / 2 for i in range(3)])
        name = 'Rad_' + ('V' if c.y > 0 else 'H') + ('L' if c.x < 0 else 'R')
        haenge(o, leer(name, mathutils.Matrix.Translation(c), root)); print('KNOTEN', name, [round(x, 3) for x in c], 'r', round((mx[2] - mn[2]) / 2, 3))
    else: o.parent = root
# Lenkrad: Achse = kleinste Streuung des Kranzes (Normale), Mitte = Schwerpunkt
lr = next(o for o in meshes if o.name.startswith('steeringwheel_low'))
pts = [v.co.copy() for v in lr.data.vertices]; c = sum(pts, mathutils.Vector()) / len(pts)
cov = mathutils.Matrix(((0, 0, 0), (0, 0, 0), (0, 0, 0)))
for p in pts:
    d = p - c
    for i in range(3):
        for j in range(3): cov[i][j] += d[i] * d[j]
# kleinste Eigenrichtung per Potenzmethode auf (spur·I − cov)
tr = cov[0][0] + cov[1][1] + cov[2][2]; M = mathutils.Matrix.Identity(3) * tr - cov
ax = mathutils.Vector((0, -1, 1)).normalized()
for _ in range(200): ax = (M @ ax).normalized()
if ax.z < 0: ax = -ax                                   # zeigt zum Fahrer (hinten-oben)
yv = ax; xv = mathutils.Vector((1, 0, 0)); zv = xv.cross(yv).normalized(); xv = yv.cross(zv).normalized()
basis = mathutils.Matrix((xv, yv, zv)).transposed().to_4x4()
# Blender-Empty: lokale Z = Lenksäule (glTF Y)
bz = mathutils.Matrix((xv, -zv, yv)).transposed().to_4x4()
e = leer('Lenkrad', mathutils.Matrix.Translation(c) @ bz, root); haenge(lr, e)
rad = max((p - c - ax * (p - c).dot(ax)).length for p in pts)
for seite, sx in (('Griff_L', -1), ('Griff_R', 1)):
    leer(seite, mathutils.Matrix.Translation(c + xv * sx * (rad - 0.02)) @ bz, e)
print('LENKRAD', [round(x, 3) for x in c], 'achse', [round(x, 3) for x in ax], 'radius', round(rad, 3))
sitz = next(o for o in meshes if o.name.startswith('front_seat_low') and bb(o)[0][0] < 0 and bb(o)[1][0] < 0.05)
mn, mx = bb(sitz)
kissen = [v.co for v in sitz.data.vertices if v.co.y > (mn[1] + mx[1]) / 2 - 0.05]   # vordere Hälfte = Sitzfläche (vorn +Y)
sz = max(v.z for v in kissen); sx = (mn[0] + mx[0]) / 2; sy = sum(v.y for v in kissen) / len(kissen)
leer('Sitz', mathutils.Matrix.Translation((sx, sy, sz)), root); print('SITZ', round(sx, 3), round(sy, 3), round(sz, 3))
allv = [v.co for o in meshes for v in o.data.vertices if o.name in bpy.data.objects]
bpy.context.view_layer.update()
allv = [o.matrix_world @ v.co for o in meshes for v in o.data.vertices]
print('MASSE', [round(max(v[i] for v in allv) - min(v[i] for v in allv), 3) for i in range(3)], 'Dreiecke', sum(len(o.data.polygons) for o in meshes))
for im in bpy.data.images:
    ziel_px = 1024 if any(k in im.name for k in ('chassis', 'accessories', 'glass', 'mirror', 'interior_shell')) else 2048
    if im.size[0] > ziel_px: im.scale(ziel_px, ziel_px * im.size[1] // im.size[0])
for im in bpy.data.images: im.name = im.name.replace('niva_', 'gw_')   # keine Markennamen in Dateinamen
for m in bpy.data.materials: m.name = m.name.replace('niva_', 'gw_')
for o in bpy.data.objects: o.name = o.name.replace('_niva_', '_gw_')
for o in bpy.data.objects: o.select_set(True)
bpy.ops.export_scene.gltf(filepath=ziel, export_format='GLB', export_image_format='JPEG', export_jpeg_quality=88, export_morph=False, export_animations=False)
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__))); from glb_jpeg_strip import fix; fix(ziel)
print('OK', ziel, os.path.getsize(ziel))
