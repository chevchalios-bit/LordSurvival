"""Handgelenkwinkel aufteilen: Beugung/Streckung (um die Querachse der Hand) und Seitneigung radial/ulnar (um die Handflächennormale).
Aufruf: python handgelenk_teilung.py -- <blend> <aus.json> [clip ...]
Handrahmen aus Knöcheln (Zeige-/Kleinfinger) und Handgelenk, Unterarmachse lowerarm head->hand head."""
import bpy, sys, json, math
from mathutils import Vector
args = sys.argv[sys.argv.index('--') + 1:]
bpy.ops.wm.open_mainfile(filepath=args[0])
t = bpy.data.objects['spieler']; W = t.matrix_world
clips = args[2:] or [a.name for a in bpy.data.actions if a.name.startswith('ego_')]
def winkel(s):
    P = lambda n: W @ t.pose.bones[n].head
    hw = P('hand_' + s); unter = (hw - P('lowerarm_' + s)).normalized()
    ki, kp, km = P('index_01_' + s), P('pinky_01_' + s), P('middle_01_' + s)
    y = (km - hw).normalized(); q = (ki - kp); q = (q - y * q.dot(y)).normalized(); n = q.cross(y)
    if s == 'l': n = -n
    u = Vector((unter.dot(q), unter.dot(y), unter.dot(n)))
    return math.degrees(math.atan2(-u.z, u.y)), math.degrees(math.atan2(u.x, u.y))
t.animation_data.action = None
for pb in t.pose.bones: pb.matrix_basis.identity()
bpy.context.view_layer.update()
RUHE = {s: winkel(s) for s in 'lr'}
print('RUHE', RUHE)
out = {}
for c in clips:
    a = bpy.data.actions[c]; t.animation_data.action = a
    if a.slots: t.animation_data.action_slot = a.slots[0]
    f0, f1 = map(int, a.frame_range); res = {}
    for s in 'lr':
        rows = []
        for f in range(f0, f1 + 1):
            bpy.context.scene.frame_set(f)
            a, b = winkel(s)
            streck = a - RUHE[s][0]; seit = b - RUHE[s][1]   # relativ zur Ruhehaltung des Modells
            ges = math.hypot(streck, seit)
            rows.append((f, round(ges, 1), round(streck, 1), round(seit, 1)))
        m = max(rows, key=lambda r: r[1])
        res[s] = dict(max_gesamt=m, max_seit=max(abs(r[3]) for r in rows), bilder=rows)
        print('HG', c, s, 'max gesamt (Bild, gesamt, streck/beuge, seit):', m, 'max |seit|', res[s]['max_seit'])
    out[c] = res
json.dump(out, open(args[1], 'w'))
