"""Prüfposen für v2.1: je Gelenkstufe 90° Beugung (alle Langfinger, rechte Hand): grund90, mittel90, end90 (+ daumen).
Arm wie in der Griffvorschau per IK vor die Augen gehoben. Ausgabe: posen-glb + ansichten.json für godot_vorschau.sh.
python gelenk_test.py -- <spieler.glb> <aus>"""
import bpy, sys, os, json, math
from mathutils import Vector, Matrix, Quaternion
a = sys.argv[sys.argv.index('--') + 1:]
bpy.ops.wm.read_factory_settings(use_empty=True); bpy.ops.import_scene.gltf(filepath=a[0]); OUT = a[1]; os.makedirs(OUT, exist_ok=True)
arm = bpy.data.objects['spieler']; t = 'r'
for o in bpy.data.objects:
    if o.name.endswith('LOD1'): o.hide_set(True); o.hide_render = True
if arm.animation_data: arm.animation_data.action = None
for tr in list(arm.animation_data.nla_tracks) if arm.animation_data else []: arm.animation_data.nla_tracks.remove(tr)
auge = bpy.data.objects['Augen'].matrix_world.translation.copy() if 'Augen' in bpy.data.objects else Vector((0, 0, 1.66))
def g(v): return [round(v.x, 4), round(v.z, 4), round(-v.y, 4)]
sgn = -1 if arm.data.bones['hand_r'].head_local.x < 0 else 1
ANS = {}
for name, stufe in (('grund90', 0), ('mittel90', 1), ('end90', 2)):
    for pb in arm.pose.bones:
        pb.matrix_basis = Matrix()
        for cn in list(pb.constraints): pb.constraints.remove(cn)
    ziel = bpy.data.objects.new('z', None); bpy.context.scene.collection.objects.link(ziel); ziel.location = auge + Vector((sgn * 0.17, -0.33, -0.30))
    pol = bpy.data.objects.new('p', None); bpy.context.scene.collection.objects.link(pol); pol.location = auge + Vector((sgn * 0.6, 0.1, -0.6))
    ik = arm.pose.bones['lowerarm_r'].constraints.new('IK'); ik.target = ziel; ik.chain_count = 2; ik.pole_target = pol; ik.pole_angle = math.radians(-90)
    bpy.context.view_layer.update()
    H = arm.matrix_world @ arm.pose.bones['hand_r'].matrix
    # Beugerichtung: Fingerspitze soll zur Handflächenseite (Seite der Daumen-Grundgliedspitze relativ zur Handebene)
    for f in ('index', 'middle', 'ring', 'pinky'):
        pb = arm.pose.bones[f'{f}_0{stufe + 1}_r']
        best = None
        for s in (1, -1):
            pb.rotation_mode = 'QUATERNION'; pb.rotation_quaternion = Quaternion((1, 0, 0), math.radians(90 * s)); bpy.context.view_layer.update()
            tip = arm.matrix_world @ arm.pose.bones[f'{f}_03_r'].tail
            th = arm.matrix_world @ arm.pose.bones['thumb_01_r'].head
            hb = arm.matrix_world @ arm.pose.bones['hand_r'].head; mc = arm.matrix_world @ arm.pose.bones['middle_01_r'].head; ic = arm.matrix_world @ arm.pose.bones['index_01_r'].head; pc = arm.matrix_world @ arm.pose.bones['pinky_01_r'].head
            nrm = (ic - pc).cross(mc - hb).normalized()
            seite = 1 if (th - hb).dot(nrm) < 0 else -1      # Daumen liegt leicht auf der Handflächenseite
            wert = (tip - mc).dot(nrm) * -seite
            if best is None or wert > best[0]: best = (wert, s)
        pb.rotation_quaternion = Quaternion((1, 0, 0), math.radians(90 * best[1]))
    bpy.context.view_layer.update()
    vis = [o for o in bpy.data.objects if o.type == 'MESH' and not o.hide_get()]
    bpy.ops.object.select_all(action='DESELECT')
    for o in vis: o.select_set(True)
    bpy.ops.export_scene.gltf(filepath=os.path.join(OUT, f'griff_{name}.glb'), use_selection=True, export_apply=True, export_skins=False, export_animations=False, export_morph=False)
    P = lambda n: arm.matrix_world @ arm.pose.bones[n].head
    c = (P('index_01_r') + P('pinky_01_r')) / 2; fd = (P('middle_01_r') - P('hand_r')).normalized()
    q = (P('index_01_r') - P('pinky_01_r')).normalized(); n_ = q.cross(fd).normalized()
    def cf(v): return [g(c + v.normalized() * 0.22), g(c)]
    k = [('oben', cf(n_ + fd * 0.3)), ('unten', cf(-n_ + fd * 0.3)), ('daumenseite', cf(q + fd * 0.3)), ('kleinfingerseite', cf(-q + fd * 0.3)), ('vorn', cf(fd))]
    for kk in range(6):
        w_ = math.radians(60 * kk); k.append((f'kranz{kk * 60}', cf(Vector((math.cos(w_), math.sin(w_), 0.35)))))
    ANS[f'griff_{name}'] = dict(kameras=[(nn, p, z) for nn, (p, z) in k])
    arm.pose.bones['lowerarm_r'].constraints.remove(ik); bpy.data.objects.remove(ziel); bpy.data.objects.remove(pol)
json.dump(ANS, open(os.path.join(OUT, 'ansichten.json'), 'w'), indent=1)
print('OK')
