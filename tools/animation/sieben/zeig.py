"""Schnellbild Ich-Sicht (Cycles CPU) aus t*.blend: Aktion, Bilder. Nur Prüfbild für die Regie."""
import bpy, sys, math, os
from mathutils import Vector
a = sys.argv[sys.argv.index('--') + 1:]
BL, ACT, BILDER, OUTD = a[0], a[1], [int(x) for x in a[2].split(',')], a[3]
bpy.ops.wm.open_mainfile(filepath=BL)
sc = bpy.context.scene; arm = bpy.data.objects['spieler']; arm.animation_data.action = bpy.data.actions[ACT]
for o in list(sc.objects):
    if o.type == 'MESH' and o.name not in ('spieler_Koerper',): o.hide_render = True
P = arm.pose.bones
sc.frame_set(0)
auge = Vector(tuple(map(float, os.environ['AUGE'].split(','))))
cam = bpy.data.cameras.new('c'); cam.angle = math.radians(float(os.environ.get('FOV', '55'))); cam.sensor_fit = 'VERTICAL'; cam.clip_start = 0.02
co = bpy.data.objects.new('c', cam); sc.collection.objects.link(co); sc.camera = co
co.location = auge; co.rotation_euler = (math.radians(90), 0, math.radians(180))
seite = os.environ.get('SEITE')
w = bpy.data.worlds.new('w'); w.color = (0.35, 0.37, 0.4); sc.world = w
l = bpy.data.lights.new('s', 'SUN'); l.energy = 3; lo = bpy.data.objects.new('s', l); sc.collection.objects.link(lo); lo.rotation_euler = (math.radians(50), 0, math.radians(200))
sc.render.engine = 'CYCLES'; sc.cycles.device = 'CPU'; sc.cycles.samples = 16; sc.render.resolution_x = 960; sc.render.resolution_y = 540
os.makedirs(OUTD, exist_ok=True)
for b in BILDER:
    sc.frame_set(b)
    for name, loc, rot in (('ich', auge, (math.radians(90), 0, math.radians(180))), ('seite', auge + Vector((-1.2, -0.35, -0.15)), (math.radians(90), 0, math.radians(-90)))):
        co.location = loc; co.rotation_euler = rot
        sc.render.filepath = f'{OUTD}/{ACT}_{b:03d}_{name}.png'; bpy.ops.render.render(write_still=True)
