import bpy, sys
a = sys.argv[sys.argv.index('--') + 1:]
bpy.ops.wm.open_mainfile(filepath=a[0])
with bpy.data.libraries.load(a[1]) as (src, dst):
    dst.actions = [n for n in src.actions if n.startswith('ego_7d_')]
for x in bpy.data.actions:
    if x.name.startswith('ego_7d_vorschlaghammer'): x.use_fake_user = True
bpy.ops.wm.save_as_mainfile(filepath=a[2]); print('MERGE', sorted(x.name for x in bpy.data.actions if x.name.startswith('ego_7d_')))
