"""Griffrahmen aus 7DtD RightWeapon/LeftWeapon im v2.1-Handknochenraum (je Bild), Mittelwert + Streuung."""
import bpy, sys, json, os
from mathutils import Vector, Quaternion, Matrix
a = sys.argv[sys.argv.index('--') + 1:]
BL, KJ, ACT, C7 = a[:4]
bpy.ops.wm.open_mainfile(filepath=BL)
arm = bpy.data.objects['spieler']; arm.animation_data.action = bpy.data.actions[ACT]; sc = bpy.context.scene
K = json.load(open(KJ))[C7]['frames']
auge = Vector(tuple(map(float, os.environ['AUGE'].split(','))))
sgn = -1
def g2b(g): return Vector((sgn * g[0], g[2], g[1]))
T = Matrix(((sgn, 0, 0), (0, 0, 1), (0, 1, 0)))
def qg2b(q): return T @ Quaternion((q[3], q[0], q[1], q[2])).to_matrix() @ T.inverted()
for s, S in (('r', 'Right'), ('l', 'Left')):
    mis, axs, zs = [], [], []
    for i, fr in enumerate(K):
        sc.frame_set(i); H = arm.matrix_world @ arm.pose.bones['hand_' + s].matrix; Hi = H.inverted()
        p, q = fr[S + 'Weapon']; R = qg2b(q)
        mis.append(Hi @ (auge + g2b(p))); axs.append((Hi.to_3x3() @ R.col[1]).normalized()); zs.append((Hi.to_3x3() @ R.col[2]).normalized())
    m = sum(mis, Vector()) / len(mis); ax = sum(axs, Vector()).normalized(); z = sum(zs, Vector()).normalized()
    print(s, 'MI', [round(x, 5) for x in m], 'streu_mm', round(max((x - m).length for x in mis) * 1000, 1),
          'AX(Y)', [round(x, 4) for x in ax], 'streu_grad', round(max(x.angle(ax) for x in axs) * 57.3, 1), 'Z', [round(x, 4) for x in z])
