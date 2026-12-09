# Daumen (thumb_01/02) so drehen, dass der Faustspalt (Sektor ohne Haut) am runden Stiel schließt; Ergebnis als Zusatzdrehung für alle Bilder der Aktionen
import bpy, sys, math, itertools, os
from mathutils import Vector, Quaternion
a = sys.argv[sys.argv.index('--') + 1:]
bpy.ops.wm.open_mainfile(filepath=a[0]); out = a[1]; mi = Vector([float(x) for x in a[2].split(',')]); praef = a[3]
fi = Vector((0.6919,0.191,0.69628)).normalized(); RS = 0.016
arm = [o for o in bpy.data.objects if o.type == 'ARMATURE'][0]; P = arm.pose.bones; Mw = arm.matrix_world
act0 = bpy.data.actions[praef + '_schlag']; arm.animation_data.action = act0; bpy.context.scene.frame_set(42); arm.animation_data.action = None
o = [x for x in bpy.data.objects if x.type == 'MESH' and 'hand_r' in x.vertex_groups][0]; W = o.matrix_world
gi = {o.vertex_groups[n].index for n in o.vertex_groups.keys() if n.endswith('_r') and (n.startswith(('thumb','index','middle','ring','pinky','hand')))}
idx = [v.index for v in o.data.vertices if any(g.group in gi and g.weight > 0.2 for g in v.groups)]
q01, q02 = P['thumb_01_r'].rotation_quaternion.copy(), P['thumb_02_r'].rotation_quaternion.copy()
def mess():
    bpy.context.view_layer.update(); dg = bpy.context.evaluated_depsgraph_get(); me = o.evaluated_get(dg).to_mesh()
    H = Mw @ P['hand_r'].matrix; C = H @ mi; A = (H.to_3x3() @ fi).normalized(); X = (H.to_3x3() @ Vector((1,0,0))).normalized(); B = A.cross(X).normalized(); X2 = B.cross(A)
    sek = {}
    for i in idx:
        p = W @ me.vertices[i].co; d = p - C; t = d.dot(A)
        if abs(t) > 0.03: continue
        r = d - A * t; rl = r.length
        if rl > 0.06: continue
        s = int((math.degrees(math.atan2(r.dot(B), r.dot(X2))) + 180) // 20); sek[s] = min(sek.get(s, 1), rl)
    o.evaluated_get(dg).to_mesh_clear(); return sek
s0 = mess(); print('VORHER', {k*20-180: round(v*1000,1) for k, v in sorted(s0.items())})
best = None
AXM = int(os.environ.get('AXM', '45'))
for ax, az, bz, bx in itertools.product(range(-AXM, AXM + 1, 9), range(-AXM, AXM + 1, 9), range(-45, 46, 15), range(-30, 31, 15) if os.environ.get('BX') else [0]):
    P['thumb_01_r'].rotation_quaternion = q01 @ Quaternion((1,0,0), math.radians(ax)) @ Quaternion((0,0,1), math.radians(az))
    P['thumb_02_r'].rotation_quaternion = q02 @ Quaternion((0,0,1), math.radians(bz)) @ Quaternion((1,0,0), math.radians(bx))
    s = mess()
    gap = sum(max(0, s.get(k, 0.06) - (RS + 0.003)) for k in range(1, 7))   # Sektoren -100..0 Grad (Daumenseite)
    pen = sum(max(0, (RS - 0.004) - v) for v in s.values())
    c = gap * 1000 + pen * 3000 + 0.02 * (abs(ax) + abs(az) + abs(bz) + abs(bx))
    if best is None or c < best[0]: best = (c, ax, az, bz, s, bx)
print('BEST', best[:4], 'bx', best[5], {k*20-180: round(v*1000,1) for k, v in sorted(best[4].items())})
qa = Quaternion((1,0,0), math.radians(best[1])) @ Quaternion((0,0,1), math.radians(best[2])); qb = Quaternion((0,0,1), math.radians(best[3])) @ Quaternion((1,0,0), math.radians(best[5]))
for act in bpy.data.actions:
    if not act.name.startswith(praef): continue
    cb = act.layers[0].strips[0].channelbags[0]
    for bn, qq in (('thumb_01_r', qa), ('thumb_02_r', qb)):
        fc = [cb.fcurves.find(f'pose.bones["{bn}"].rotation_quaternion', index=i) for i in range(4)]
        for k in range(len(fc[0].keyframe_points)):
            q = Quaternion([fc[i].keyframe_points[k].co[1] for i in range(4)]) @ qq
            for i in range(4): fc[i].keyframe_points[k].co[1] = q[i]; fc[i].keyframe_points[k].handle_left[1] = q[i]; fc[i].keyframe_points[k].handle_right[1] = q[i]
bpy.ops.wm.save_as_mainfile(filepath=out)
