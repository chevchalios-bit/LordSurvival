"""Prüfposen Naht Handgelenk/Unterarm: Unterarm gedreht (Pronation/Supination je ±85°, Drehung um Knochenachse von
lowerarm und hand je zur Hälfte), beide Arme, Arm per IK vor den Körper gehoben. Kameras rundum am Handgelenk + von unten
gegen den Himmel. python unterarm_test.py -- <spieler.glb> <aus>"""
import bpy, sys, os, json, math
from mathutils import Vector, Matrix, Quaternion
a = sys.argv[sys.argv.index('--') + 1:]
bpy.ops.wm.read_factory_settings(use_empty=True); bpy.ops.import_scene.gltf(filepath=a[0]); OUT = a[1]; os.makedirs(OUT, exist_ok=True)
sys.path.insert(0, os.path.join(os.path.dirname(os.path.abspath(__file__)), '..')); from naht_zu import naht_zu
if os.environ.get('NAHT_ZU', '1') == '1': naht_zu()
arm = bpy.data.objects['spieler']
for o in bpy.data.objects:
    if o.name.endswith('LOD1'): o.hide_set(True); o.hide_render = True
if arm.animation_data:
    arm.animation_data.action = None
    for tr in list(arm.animation_data.nla_tracks): arm.animation_data.nla_tracks.remove(tr)
def g(v): return [round(v.x, 4), round(v.z, 4), round(-v.y, 4)]
ANS = {}
for name, grad in (('pronation85', 85), ('supination85', -85)):
    for pb in arm.pose.bones:
        pb.matrix_basis = Matrix()
        for cn in list(pb.constraints): pb.constraints.remove(cn)
    hilfs = []
    for t in ('r', 'l'):
        sgn = -1 if arm.data.bones['hand_' + t].head_local.x < 0 else 1
        z = bpy.data.objects.new('z', None); bpy.context.scene.collection.objects.link(z); z.location = Vector((sgn * 0.30, -0.40, 1.20))
        p = bpy.data.objects.new('p', None); bpy.context.scene.collection.objects.link(p); p.location = Vector((sgn * 0.7, 0.2, 0.9))
        ik = arm.pose.bones['lowerarm_' + t].constraints.new('IK'); ik.target = z; ik.chain_count = 2; ik.pole_target = p; ik.pole_angle = math.radians(-90)
        hilfs += [z, p]
    bpy.context.view_layer.update()
    # IK erst auswerten, dann fest übernehmen
    bpy.context.view_layer.objects.active = arm; bpy.ops.object.mode_set(mode='POSE'); bpy.ops.pose.select_all(action='SELECT')
    bpy.ops.pose.visual_transform_apply()
    for pb in arm.pose.bones:
        for cn in list(pb.constraints): pb.constraints.remove(cn)
    bpy.ops.object.mode_set(mode='OBJECT')
    for h in hilfs: bpy.data.objects.remove(h)
    for t in ('r', 'l'):
        d = grad if t == 'r' else -grad   # gespiegelt: gleiche anatomische Drehung
        for bn, anteil in (('lowerarm_', 0.6), ('hand_', 0.4)):
            pb = arm.pose.bones[bn + t]; pb.rotation_mode = 'QUATERNION'
            pb.rotation_quaternion = pb.rotation_quaternion @ Quaternion((0, 1, 0), math.radians(d * anteil))
    bpy.context.view_layer.update()
    vis = [o for o in bpy.data.objects if o.type == 'MESH' and not o.hide_get()]
    bpy.ops.object.select_all(action='DESELECT')
    for o in vis: o.select_set(True)
    bpy.ops.export_scene.gltf(filepath=os.path.join(OUT, f'unterarm_{name}.glb'), use_selection=True, export_apply=True, export_skins=False, export_animations=False, export_morph=False)
    k = []
    for t in ('r', 'l'):
        P = lambda n: arm.matrix_world @ arm.pose.bones[n].head
        c = P('hand_' + t); ax = (c - P('lowerarm_' + t)).normalized()
        u = ax.cross(Vector((0, 0, 1))).normalized(); w = ax.cross(u).normalized()
        for kk in range(8):
            ang = math.radians(45 * kk); v = (u * math.cos(ang) + w * math.sin(ang)) * 0.20 - ax * 0.03
            k.append((f'{t}_kranz{45 * kk}', [g(c + v), g(c - ax * 0.03)]))
        k.append((f'{t}_unten_gegenlicht', [g(c + Vector((0, 0, -0.20)) - ax * 0.03), g(c - ax * 0.03 + Vector((0, 0, 0.02)))]))
    ANS[f'unterarm_{name}'] = dict(kameras=[(nn, p, z) for nn, (p, z) in k])
json.dump(ANS, open(os.path.join(OUT, 'ansichten.json'), 'w'), indent=1)
print('OK')
