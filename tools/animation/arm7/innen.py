import bpy, sys, math
from mathutils import Vector
a = sys.argv[sys.argv.index('--') + 1:]
bpy.ops.wm.open_mainfile(filepath=a[0]); mi = Vector([float(x) for x in a[1].split(',')]); fi = Vector((0.6919,0.191,0.69628)).normalized()
arm = [o for o in bpy.data.objects if o.type == 'ARMATURE'][0]; P = arm.pose.bones; Mw = arm.matrix_world
arm.animation_data.action = bpy.data.actions[a[2]]; bpy.context.scene.frame_set(42)
dg = bpy.context.evaluated_depsgraph_get()
H = Mw @ P['hand_r'].matrix; C = H @ mi; A = (H.to_3x3() @ fi).normalized(); X = (H.to_3x3() @ Vector((1,0,0))).normalized()
o = [x for x in bpy.data.objects if x.type == 'MESH' and 'hand_r' in x.vertex_groups][0]
me = o.evaluated_get(dg).to_mesh(); W = o.matrix_world
import collections
sek = collections.defaultdict(lambda: 1e9)
for v in me.vertices:
    p = W @ v.co; d = p - C; t = d.dot(A)
    if abs(t) > 0.045: continue
    r = d - A * t; rl = r.length
    if rl > 0.06: continue
    B = A.cross(X).normalized(); X2 = B.cross(A)
    ang = int(math.degrees(math.atan2(r.dot(B), r.dot(X2))) // 30) * 30
    sek[ang] = min(sek[ang], rl)
print('INNEN', {k: round(v*1000,1) for k, v in sorted(sek.items())})
