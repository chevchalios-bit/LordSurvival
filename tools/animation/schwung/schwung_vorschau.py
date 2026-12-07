"""Posen-glb je Phase eines Schwungclips (mit Vorschau-Stiel 0,9 m) + Kameras für die TA-Szene.
python schwung_vorschau.py -- <schwung.blend> <clip-json> <ausgabe> [bilder,komma,getrennt]
Je Phase: <clip>_<nr>.glb (ohne Kopf, für Ich-Sicht) und <clip>_<nr>_kopf.glb (mit Kopf, Außenansichten)."""
import bpy, sys, os, json, math
from mathutils import Vector, Matrix
a = sys.argv[sys.argv.index('--') + 1:]
bpy.ops.wm.open_mainfile(filepath=a[0]); J = json.load(open(a[1])); OUT = a[2]; os.makedirs(OUT, exist_ok=True)
_d = os.path.dirname(os.path.abspath(__file__)); sys.path[:0] = [_d, os.path.dirname(_d)]; from naht_zu import naht_zu; naht_zu()
tgt = bpy.data.objects['spieler']; sc = bpy.context.scene
auge = bpy.data.objects['Augen'].matrix_world.translation.copy()
sgn = -1 if tgt.data.bones['hand_r'].head_local.x < 0 else 1
for o in bpy.data.objects:
    if o.name in ('spieler_LOD1', 'Icosphere') or o.name.startswith('Icosphere'): o.hide_set(True); o.hide_render = True
kopf = bpy.data.objects.get('spieler_Kopf')
holz = bpy.data.materials.new('stiel_holz'); holz.use_nodes = True
bs = holz.node_tree.nodes['Principled BSDF']; bs.inputs['Base Color'].default_value = (0.36, 0.23, 0.12, 1); bs.inputs['Roughness'].default_value = 0.65
tgt.animation_data.action = bpy.data.actions[J['clip']]
# Ich-Sicht wie im Spiel nur mit den Ego-Armen: Maske aus den Armknochen (Gewicht >= 0,5), Rumpf ausgeblendet
koerper = bpy.data.objects['spieler_Koerper']
ARMG = [vg.index for vg in koerper.vertex_groups if vg.name.split('_')[0] in ('upperarm', 'lowerarm', 'hand', 'thumb', 'index', 'middle', 'ring', 'pinky')]
arme = koerper.vertex_groups.new(name='ego_arme')
for v in koerper.data.vertices:
    w = sum(g.weight for g in v.groups if g.group in ARMG)
    if w >= 0.5: arme.add([v.index], 1.0, 'REPLACE')
maske = koerper.modifiers.new('ego_maske', 'MASK'); maske.vertex_group = 'ego_arme'
n = len(J['bahn'])
if len(a) > 3: bilder = [int(x) for x in a[3].split(',')]
else:
    tb = J['treffer_bild']; bilder = sorted(set([0, max(1, tb // 2), tb, min(n - 1, tb + (n - tb) // 3), n - 1]))
def g(v): return [round(v.x, 4), round(v.z, 4), round(-v.y, 4)]
def b(v): return Vector((sgn * v[0], v[2], v[1]))   # Kameraraum (json) -> Blender
ANS = {}
for nr in bilder:
    sc.frame_set(nr); bpy.context.view_layer.update()
    bb = J['bahn'][nr]; c = auge + b(bb['mitte']); A = b(bb['achse']).normalized()
    L = float(os.environ.get('STIEL_LAENGE', '0.9'))   # Stiel: 0,15 m hinter, Rest vor der Hand (Richtung Daumen = Waffenkopf)
    H_ = float(os.environ.get('STIEL_HINTEN', '0.15')); mitte = c + A * (L / 2 - H_)
    bpy.ops.mesh.primitive_cylinder_add(vertices=48, radius=0.015, depth=L, location=mitte)
    st = bpy.context.active_object; st.rotation_euler = Vector((0, 0, 1)).rotation_difference(A).to_euler(); st.data.materials.append(holz)
    bpy.ops.object.shade_smooth()
    for p in st.data.polygons: p.use_smooth = len(p.vertices) == 4
    for mit_kopf in (False, True):
        if kopf: kopf.hide_set(not mit_kopf)
        maske.show_viewport = maske.show_render = not mit_kopf
        bpy.ops.object.select_all(action='DESELECT')
        vis = [o for o in bpy.data.objects if o.type == 'MESH' and not o.hide_get()]
        for o in vis: o.select_set(True)
        nm = f"{J['clip']}_{nr:03d}" + ('_kopf' if mit_kopf else '')
        bpy.ops.export_scene.gltf(filepath=os.path.join(OUT, nm + '.glb'), use_selection=True, export_apply=True, export_skins=False,
                                  export_animations=False, export_morph=False, export_yup=True, export_current_frame=True)
        hz = auge + b(bb['handgelenk'])
        vorn = Vector((0, -1, 0)); rechts = Vector((sgn, 0, 0))
        if mit_kopf:
            ziel = (auge + hz) / 2 + vorn * 0.15
            k = [('seite', g(ziel + rechts * 1.5 + Vector((0, 0, 0.1)))), ('vorn_unten_gegenlicht', g(ziel + vorn * 1.4 + Vector((0, 0, -0.7)))),
                 ('oben', g(ziel + Vector((0, 0.6, 1.4)) + rechts * 0.3))]
            ANS[nm] = dict(kameras=[(kn, kp, g(ziel)) for kn, kp in k])
        else:
            # Viewmodel-Versatz (Kameraraum x rechts, y oben, -z vorn) verschiebt Arme+Waffe; gleichwertig: Kamera um -Versatz
            vv = [float(x) for x in os.environ.get('VM_VERSATZ', '0,0,0').split(',')]
            ka = auge - b(vv)
            ANS[nm] = dict(kameras=[('ich', g(ka), g(ka + vorn + Vector((0, 0, -0.18))))])
    bpy.data.objects.remove(st)
json.dump(dict(ANS, _bilder=bilder), open(os.path.join(OUT, 'ansichten.json'), 'w'), indent=1)
print('OK', bilder)
