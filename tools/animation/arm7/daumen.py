import bpy, sys, math
from mathutils import Quaternion, Vector
a = sys.argv[sys.argv.index('--') + 1:]
bpy.ops.wm.open_mainfile(filepath=a[0]); ax = Vector([float(x) for x in a[2].split(',')]).normalized(); deg = float(a[3]); bones = a[4].split(',')
q = Quaternion(ax, math.radians(deg))
for act in bpy.data.actions:
    if not act.name.startswith('ego_7d_'): continue
    for bn in bones:
        cb = act.layers[0].strips[0].channelbags[0]; fc = [cb.fcurves.find(f'pose.bones["{bn}"].rotation_quaternion', index=i) for i in range(4)]
        if None in fc: continue
        n = len(fc[0].keyframe_points)
        for k in range(n):
            qq = Quaternion([fc[i].keyframe_points[k].co[1] for i in range(4)]) @ q
            for i in range(4): fc[i].keyframe_points[k].co[1] = qq[i]; fc[i].keyframe_points[k].handle_left[1] = qq[i]; fc[i].keyframe_points[k].handle_right[1] = qq[i]
bpy.ops.wm.save_as_mainfile(filepath=a[1]); print('DAUMEN ok')
