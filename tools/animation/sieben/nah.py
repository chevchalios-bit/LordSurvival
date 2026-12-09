"""Nahbild rechte Hand mit Prüfstiel (r=RAD) entlang 7DtD-Waffenachse Z durch Griffmitte MI (v2.1-Handraum). Prüfbild Regie."""
import bpy, sys, math, os
from mathutils import Vector, Matrix
a = sys.argv[sys.argv.index('--') + 1:]
BL, ACT, BILDER, OUTD = a[0], a[1], [int(x) for x in a[2].split(',')], a[3]
bpy.ops.wm.open_mainfile(filepath=BL)
sc = bpy.context.scene; arm = bpy.data.objects['spieler']; arm.animation_data.action = bpy.data.actions[ACT]
for o in list(sc.objects):
    if o.type == 'MESH' and o.name != 'spieler_Koerper': o.hide_render = True
MI = Vector(map(float, os.environ.get('MI', '-0.045,0.068,0.015').split(','))); AX = Vector(map(float, os.environ.get('AX', '0.6573,0.4893,0.5732').split(','))).normalized()
RAD = float(os.environ.get('RAD', '0.0175'))
bpy.ops.mesh.primitive_cylinder_add(radius=RAD, depth=0.5, vertices=32); st = bpy.context.active_object
mat = bpy.data.materials.new('holz'); mat.diffuse_color = (0.45, 0.3, 0.15, 1); mat.use_nodes = True
mat.node_tree.nodes['Principled BSDF'].inputs['Base Color'].default_value = (0.35, 0.2, 0.08, 1); st.data.materials.append(mat)
cam = bpy.data.cameras.new('c'); cam.lens = 50; cam.clip_start = 0.01
co = bpy.data.objects.new('c', cam); sc.collection.objects.link(co); sc.camera = co
w = bpy.data.worlds.new('w'); w.color = (0.5, 0.52, 0.55); sc.world = w
l = bpy.data.lights.new('s', 'SUN'); l.energy = 3.5; lo = bpy.data.objects.new('s', l); sc.collection.objects.link(lo); lo.rotation_euler = (math.radians(40), 0, math.radians(160))
sc.render.engine = 'CYCLES'; sc.cycles.device = 'CPU'; sc.cycles.samples = 24; sc.render.resolution_x = 640; sc.render.resolution_y = 640
os.makedirs(OUTD, exist_ok=True)
for b in BILDER:
    sc.frame_set(b)
    H = arm.matrix_world @ arm.pose.bones['hand_r'].matrix
    c = H @ MI; ax = (H.to_3x3() @ AX).normalized()
    st.matrix_world = Matrix.Translation(c) @ ax.to_track_quat('Z', 'Y').to_matrix().to_4x4()
    hy = H.to_3x3().col[1].normalized()
    for k, dvec in enumerate((Vector((1, 0, 0)), Vector((-1, 0, 0)), Vector((0, 0, 1)), Vector((0, -1, 0)), Vector((0, 1, 0)), ax.cross(hy).normalized())):
        co.location = c + dvec * 0.32
        co.rotation_euler = (c - co.location).to_track_quat('-Z', 'Y').to_euler()
        sc.render.filepath = f'{OUTD}/nah_{ACT}_{b:03d}_{k}.png'; bpy.ops.render.render(write_still=True)
