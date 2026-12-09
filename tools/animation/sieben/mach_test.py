import bpy, sys
a = sys.argv[sys.argv.index('--') + 1:]
bpy.ops.wm.open_mainfile(filepath=a[0])
for alt, neu in (p.split(':') for p in a[2].split(',')):
    if neu in bpy.data.actions: bpy.data.actions.remove(bpy.data.actions[neu])
    bpy.data.actions[alt].name = neu
bpy.ops.wm.save_as_mainfile(filepath=a[1])
