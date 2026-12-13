import bpy, sys, json
argv = sys.argv[sys.argv.index('--') + 1:]
out = {}
for w in argv:
    bpy.ops.wm.read_factory_settings(use_empty=True)
    bpy.ops.import_scene.gltf(filepath=f'/tmp/fz_{w}.glb')
    arm = [o for o in bpy.data.objects if o.type == 'ARMATURE'][0]
    if arm.animation_data is None: arm.animation_data_create()
    arm.animation_data.action = bpy.data.actions[f'ego_nahkampf_stiel_{w}']; bpy.context.scene.frame_set(0); bpy.context.view_layer.update()
    d = {}
    for s in ('r', 'l'):
        H = arm.pose.bones['hand_' + s].matrix.to_3x3().normalized()
        for pb in arm.pose.bones:
            if pb.name.endswith('_' + s) and pb.name.split('_')[0] in ('thumb', 'index', 'middle', 'ring', 'pinky'):
                R = H.inverted() @ pb.matrix.to_3x3().normalized(); d[pb.name] = [list(r) for r in R]
    out[w] = d
json.dump(out, open('/tmp/a7/fz_rel.json', 'w')); print('ok', list(out))
