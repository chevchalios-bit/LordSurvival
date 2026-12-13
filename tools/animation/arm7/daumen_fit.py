# Daumenendglied je Bild so drehen, dass die Spitze am runden Stiel anliegt (Abstand zur Achse ~R), Winkel zum Grundglied begrenzt
import bpy, sys, math, json
from mathutils import Vector, Quaternion, Matrix
a = sys.argv[sys.argv.index('--') + 1:]
bpy.ops.wm.open_mainfile(filepath=a[0]); out = a[1]; G = json.loads(a[2])   # {"aktion-praefix": [mitte, finger]}
R = float(a[3]) if len(a) > 3 else 0.024; L = 0.026
arm = [o for o in bpy.data.objects if o.type == 'ARMATURE'][0]; P = arm.pose.bones; Mw = arm.matrix_world
sc = bpy.context.scene
for act in [x for x in bpy.data.actions if x.name in __import__('os').environ.get('NUR', x.name)]:
    key = next((k for k in G if act.name.startswith(k)), None)
    if key is None: continue
    mi, fi = Vector(G[key][0]), Vector(G[key][1]).normalized()
    cb = act.layers[0].strips[0].channelbags[0]
    fc = [cb.fcurves.find('pose.bones["thumb_03_r"].rotation_quaternion', index=i) for i in range(4)]
    st = []
    for k in range(len(fc[0].keyframe_points)):
        f = int(round(fc[0].keyframe_points[k].co[0])); arm.animation_data.action = act; sc.frame_set(f); arm.animation_data.action = None; bpy.context.view_layer.update()
        H = Mw @ P['hand_r'].matrix; C = H @ mi; A = (H.to_3x3() @ fi).normalized()
        b3 = P['thumb_03_r']; head = Mw @ b3.head
        q0 = Quaternion([fc[i].keyframe_points[k].co[1] for i in range(4)])
        y2 = (Mw.to_3x3() @ P['thumb_02_r'].matrix.to_3x3().col[1]).normalized()
        best = None
        for ax in range(-60, 61, 4):
            for az in range(-60, 61, 4):
                q = q0 @ Quaternion((1, 0, 0), math.radians(ax)) @ Quaternion((0, 0, 1), math.radians(az))
                b3.rotation_quaternion = q; bpy.context.view_layer.update()
                y3 = (Mw.to_3x3() @ b3.matrix.to_3x3().col[1]).normalized(); tip = head + y3 * L
                d = tip - C; d = (d - A * d.dot(A)).length
                knick = math.degrees(y2.angle(y3))
                c = abs(d - R) * 1000 + 0.5 * max(0, knick - float(__import__("os").environ.get("KMAX","60"))) + 0.02 * (abs(ax) + abs(az)) + (50 if d < R - 0.004 else 0)
                if best is None or c < best[0]: best = (c, q, d, knick)
        for i in range(4):
            fc[i].keyframe_points[k].co[1] = best[1][i]; fc[i].keyframe_points[k].handle_left[1] = best[1][i]; fc[i].keyframe_points[k].handle_right[1] = best[1][i]
        st.append((round(best[2] * 1000, 1), round(best[3])))
    print('FIT', act.name, 'abst mm min/max', min(s[0] for s in st), max(s[0] for s in st), 'knick max', max(s[1] for s in st))
bpy.ops.wm.save_as_mainfile(filepath=out)
