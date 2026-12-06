"""Handgewichte des Spielerkörpers glätten (nur Hand- und Fingergruppen, beide Seiten), Rest unverändert.
python gewichte_glatt.py -- <spieler.glb> <aus.glb> <faktor> <wiederholungen>"""
import bpy, sys
a = sys.argv[sys.argv.index('--') + 1:]
bpy.ops.wm.read_factory_settings(use_empty=True)
bpy.ops.import_scene.gltf(filepath=a[0])
body = bpy.data.objects['spieler_Koerper']
FING = ('thumb', 'index', 'middle', 'ring', 'pinky', 'hand')
bpy.context.view_layer.objects.active = body
for o in bpy.data.objects: o.select_set(o == body)
bpy.ops.object.mode_set(mode='WEIGHT_PAINT')
for g in body.vertex_groups:
    if g.name.split('_')[0] in FING and g.name[-2:] in ('_l', '_r'):
        body.vertex_groups.active_index = g.index
        bpy.ops.object.vertex_group_smooth(group_select_mode='ACTIVE', factor=float(a[2]), repeat=int(a[3]))
bpy.ops.object.mode_set(mode='OBJECT')
bpy.ops.object.vertex_group_normalize_all(lock_active=False)
tgt = bpy.data.objects['spieler']
for o in bpy.data.objects: o.select_set(True)
bpy.ops.export_scene.gltf(filepath=a[1], export_format='GLB', export_animation_mode='ACTIONS')
print('OK')
