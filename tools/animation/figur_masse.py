"""Spielerfigur auf Maßstab v18 04f bringen: Körpergröße 1,80 m (gleichmäßig), Oberarm auf ZIEL_OA = 0,32 m verlängern (Ober-QS „etwa 0,33“, Maßstab-Wächter 0,29–0,33; gesamt 0,59 erfüllt beide).
Netz folgt: Oberarm-Gewicht streckt linear entlang des Knochens, alles ab Unterarm wird verschoben. Animationen bleiben
(Drehungen unverändert, Wurzel-Verschiebungen mitskaliert). Aufruf: python figur_masse.py -- <spieler.glb> <aus.glb>"""
import bpy, sys, math
from mathutils import Vector
a = sys.argv[sys.argv.index('--') + 1:]
GROESSE = 1.80; ZIEL_OA = 0.32
bpy.ops.wm.read_factory_settings(use_empty=True)
bpy.ops.import_scene.gltf(filepath=a[0])
for o in list(bpy.data.objects):
    if o.name.startswith('Icosphere'): bpy.data.objects.remove(o)
arm = bpy.data.objects['spieler']
meshes = [o for o in bpy.data.objects if o.type == 'MESH']
top = max((o.matrix_world @ v.co).z for o in meshes for v in o.data.vertices)
bot = min((o.matrix_world @ v.co).z for o in meshes for v in o.data.vertices)
s = GROESSE / (top - bot)   # Sohle bis Scheitel = 1,80 m
print('Höhe alt', round(top, 4), 'Faktor', round(s, 4))
aug = bpy.data.objects['Augen']
# NLA lösen, damit nichts überlagert; Ruhehaltung für alle Messungen
if arm.animation_data:
    for tr in list(arm.animation_data.nla_tracks): arm.animation_data.nla_tracks.remove(tr)
    arm.animation_data.action = None
for pb in arm.pose.bones: pb.matrix_basis.identity()
bpy.context.view_layer.update()
aug_alt = aug.matrix_world.translation.copy()
# 1) gleichmäßig skalieren und anwenden
bpy.ops.object.select_all(action='DESELECT')
for o in [arm] + meshes + [aug]: o.select_set(True)
bpy.context.view_layer.objects.active = arm
arm.scale = (s, s, s)
bpy.context.view_layer.update()
bpy.ops.object.transform_apply(location=False, rotation=False, scale=True)
for act in bpy.data.actions:
    for fc in (act.fcurves if hasattr(act, 'fcurves') else []):
        if fc.data_path.endswith('location'):
            for k in fc.keyframe_points:
                k.co.y *= s; k.handle_left.y *= s; k.handle_right.y *= s
# Blender 5: Layered actions
for act in bpy.data.actions:
    for layer in getattr(act, 'layers', []):
        for strip in layer.strips:
            for bag in strip.channelbags:
                for fc in bag.fcurves:
                    if fc.data_path.endswith('location'):
                        for k in fc.keyframe_points:
                            k.co.y *= s; k.handle_left.y *= s; k.handle_right.y *= s
bpy.context.view_layer.update()
dz = -bot * s   # Fußsohle auf 0
bpy.ops.object.select_all(action='DESELECT'); arm.select_set(True); bpy.context.view_layer.objects.active = arm
bpy.ops.object.mode_set(mode='EDIT')
for b in arm.data.edit_bones:
    b.head.z += dz; b.tail.z += dz
bpy.ops.object.mode_set(mode='OBJECT')
for o in meshes:
    for v in o.data.vertices: v.co.z += dz
print('Sohle angehoben um', round(dz, 4))
# 2) Oberarm verlängern
bpy.ops.object.select_all(action='DESELECT'); arm.select_set(True); bpy.context.view_layer.objects.active = arm
bpy.ops.object.mode_set(mode='EDIT')
eb = arm.data.edit_bones
info = {}
for sd in 'lr':
    ua = eb[f'upperarm_{sd}']; L = (ua.tail - ua.head).length
    d = (ua.tail - ua.head).normalized() * (ZIEL_OA - L)
    info[sd] = (ua.head.copy(), ua.tail.copy(), d.copy(), L)
    unten = [b for b in eb if b.name == f'lowerarm_{sd}' or b.parent and any(p.name == f'lowerarm_{sd}' for p in b.parent_recursive + [b.parent])]
    for b in set(unten):
        b.head += d; b.tail += d
    ua.tail = ua.head + (ua.tail - ua.head).normalized() * ZIEL_OA
    print('Oberarm', sd, round(L, 3), '->', round((ua.tail - ua.head).length, 3), 'Unterarm', round(eb[f'lowerarm_{sd}'].length, 3))
bpy.ops.object.mode_set(mode='OBJECT')
for o in meshes:
    names = {g.index: g.name for g in o.vertex_groups}
    for v in o.data.vertices:
        tot = sum(g.weight for g in v.groups) or 1
        off = Vector((0, 0, 0))
        for g in v.groups:
            n = names[g.group]; w = g.weight / tot
            for sd, (h, t, d, L) in info.items():
                if n == f'upperarm_{sd}':
                    ax = (t - h); u = max(0.0, min(1.0, (v.co - h).dot(ax) / ax.length_squared))
                    off += d * u * w
                elif n.endswith('_' + sd) and n.split('_')[0] in ('lowerarm', 'hand', 'thumb', 'index', 'middle', 'ring', 'pinky'):
                    off += d * w
        v.co += off
top2 = max((o.matrix_world @ v.co).z for o in meshes for v in o.data.vertices)
b = arm.data.bones
for sd in 'lr':
    sh = b[f'upperarm_{sd}'].head_local; wr = b[f'hand_{sd}'].head_local
    print('Schulter-Handgelenk', sd, round((wr - sh).length, 3), 'Oberarm', round((b[f'lowerarm_{sd}'].head_local - sh).length, 3), 'Unterarm', round((wr - b[f'lowerarm_{sd}'].head_local).length, 3))
bot2 = min((o.matrix_world @ v.co).z for o in meshes for v in o.data.vertices)
print('Höhe neu', round(top2, 3), 'Sohle', round(bot2, 4), 'Augen', [round(x, 3) for x in aug.matrix_world.translation])
for pb in arm.pose.bones: pb.matrix_basis.identity()
bpy.context.view_layer.update()
from mathutils import Matrix
aug.matrix_world = Matrix.Translation(aug_alt * s + Vector((0, 0, dz)))   # Augenpunkt mitskaliert (Ruhehaltung)
bpy.context.view_layer.update()
print('Augen Ruhe', [round(x, 3) for x in aug_alt], '->', [round(x, 3) for x in aug.matrix_world.translation])
bpy.ops.object.select_all(action='SELECT')
bpy.ops.export_scene.gltf(filepath=a[1], export_animation_mode='ACTIONS', export_yup=True)
