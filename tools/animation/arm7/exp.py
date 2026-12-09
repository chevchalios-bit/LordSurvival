import bpy, sys
a = sys.argv[sys.argv.index('--') + 1:]
bpy.ops.wm.open_mainfile(filepath=a[0])
arm = bpy.data.objects['spieler']; ad = arm.animation_data
for t in list(ad.nla_tracks): ad.nla_tracks.remove(t)
ad.action = None
for n in a[2].split(','):
    tr = ad.nla_tracks.new(); tr.name = n; st = tr.strips.new(n, 0, bpy.data.actions[n]); st.name = n
bpy.ops.export_scene.gltf(filepath=a[1], export_format='GLB', export_animations=True, export_animation_mode='NLA_TRACKS',
    export_force_sampling=True, export_frame_step=1, export_optimize_animation_size=False, export_anim_single_armature=True, export_def_bones=False, export_current_frame=False)
