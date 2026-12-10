"""Exportiert spieler (Arme + Körper) mit allen Aktionen als glb, 60 fps, wie ego_nahkampf_schwung.glb.
python export_schwung_glb.py -- <in.blend> <aus.glb>"""
import bpy, sys
a = sys.argv[sys.argv.index('--') + 1:]
bpy.ops.wm.open_mainfile(filepath=a[0])
sc = bpy.context.scene; sc.render.fps = 60; sc.render.fps_base = 1
for x in list(bpy.data.actions):
    if x.name.endswith('_alt'): bpy.data.actions.remove(x)
for o in list(bpy.data.objects):
    if o.type == 'EMPTY': bpy.data.objects.remove(o)
arm = bpy.data.objects['spieler']; arm.animation_data.action = None
for t_ in list(arm.animation_data.nla_tracks): arm.animation_data.nla_tracks.remove(t_)
for x in bpy.data.actions:
    tr = arm.animation_data.nla_tracks.new(); tr.name = x.name; st = tr.strips.new(x.name, int(x.frame_range[0]), x); tr.mute = True
bpy.ops.export_scene.gltf(filepath=a[1], export_format='GLB', export_animations=True, export_animation_mode='NLA_TRACKS',
                          export_force_sampling=True, export_frame_step=1, export_optimize_animation_size=False,
                          export_anim_single_armature=True, export_def_bones=False, export_current_frame=False)
print('EXPORT ok', [x.name for x in bpy.data.actions])
