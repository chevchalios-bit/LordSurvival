import bpy, sys
a = sys.argv[sys.argv.index('--') + 1:]
bpy.ops.wm.open_mainfile(filepath=a[0])
arm = bpy.data.objects['spieler']; ad = arm.animation_data
for t in list(ad.nla_tracks): ad.nla_tracks.remove(t)
ad.action = None
for n in a[2].split(','):
    tr = ad.nla_tracks.new(); tr.name = n; st = tr.strips.new(n, 0, bpy.data.actions[n]); st.name = n
import os, sys as _s
if os.environ.get('GLATT', '1') == '1':
    _s.path.insert(0, '/home/user/anim/arm7'); import hand_glatt
    for o_ in bpy.data.objects:
        if o_.type == 'MESH' and 'hand_r' in o_.vertex_groups: print('Hand geglaettet', o_.name, hand_glatt.glaette(o_))
if os.environ.get('NORM_NEU') == '1':
    for o_ in bpy.data.objects:
        if o_.type == 'MESH' and o_.data.has_custom_normals:
            bpy.context.view_layer.objects.active = o_; bpy.ops.mesh.customdata_custom_splitnormals_clear(); print('Normalen neu', o_.name)
bpy.ops.export_scene.gltf(filepath=a[1], export_format='GLB', export_animations=True, export_animation_mode='NLA_TRACKS',
    export_force_sampling=True, export_frame_step=1, export_optimize_animation_size=False, export_anim_single_armature=True, export_def_bones=False, export_current_frame=False)
