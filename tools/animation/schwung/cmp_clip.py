import bpy, sys, math
a = sys.argv[sys.argv.index('--') + 1:]
def lade(f):
    bpy.ops.wm.read_factory_settings(use_empty=True); bpy.context.scene.render.fps = 60
    bpy.ops.import_scene.gltf(filepath=f)
    arm = bpy.data.objects['spieler']
    for t_ in list(arm.animation_data.nla_tracks): arm.animation_data.nla_tracks.remove(t_)
    r = {}
    for x in bpy.data.actions:
        arm.animation_data.action = x; fr = []
        for i in range(int(x.frame_range[1]) + 1):
            bpy.context.scene.frame_set(i); fr.append({pb.name: (arm.matrix_world @ pb.matrix).copy() for pb in arm.pose.bones})
        r[x.name] = fr
    return r
A = lade(a[0]); B = lade(a[1])
for k in A:
    if k not in B: print('CMP fehlt', k); continue
    n = min(len(A[k]), len(B[k])); mx = 0; mp = 0; wo = None
    for i in range(n):
        for b in A[k][i]:
            d = math.degrees(A[k][i][b].to_quaternion().rotation_difference(B[k][i][b].to_quaternion()).angle); d = min(d, 360 - d); p = (A[k][i][b].translation - B[k][i][b].translation).length
            if d > mx: mx = d; wo = (i, b)
            mp = max(mp, p)
    je = [round(max(min(math.degrees(A[k][i][b].to_quaternion().rotation_difference(B[k][i][b].to_quaternion()).angle), 360-math.degrees(A[k][i][b].to_quaternion().rotation_difference(B[k][i][b].to_quaternion()).angle)) for b in A[k][i]),1) for i in range(n)]
    print('JE', k, je)
    print('CMP', k, 'bilder', len(A[k]), len(B[k]), 'max_grad', round(mx, 2), 'bei', wo, 'max_mm', round(mp * 1000, 2))
