"""Findet umgeklappte Flächen an Händen (Ursache für Durchsicht/Streifen auf der Handfläche).
Aufruf: python kipp_test.py -- <blend> "<clip:f,f;...>"
Fläche gilt als gekippt, wenn ihre Normale gegen die mit dem Hauptknochen gedrehte Ruhenormale zeigt (<0)."""
import bpy, sys
args = sys.argv[sys.argv.index('--') + 1:]
bpy.ops.wm.open_mainfile(filepath=args[0])
tgt = bpy.data.objects['spieler']; o = bpy.data.objects['spieler_Koerper']
m0 = o.data
names = {}
for side in 'lr':
    for n in ['hand_' + side] + [f'{f}_0{i}_{side}' for f in ('thumb', 'index', 'middle', 'ring', 'pinky') for i in (1, 2, 3)]:
        if n in o.vertex_groups: names[o.vertex_groups[n].index] = n
haupt = {}
for v in m0.vertices:
    g = max(v.groups, key=lambda g: g.weight, default=None)
    if g is not None and g.group in names: haupt[v.index] = names[g.group]
polys = [(p.index, haupt[p.vertices[0]], p.normal.copy()) for p in m0.polygons if all(x in haupt for x in p.vertices)]
for spec in args[1].split(';'):
    clip, fr = spec.split(':')
    act = bpy.data.actions[clip]; tgt.animation_data.action = act
    if act.slots: tgt.animation_data.action_slot = act.slots[0]
    for f in map(int, fr.split(',')):
        bpy.context.scene.frame_set(f)
        dg = bpy.context.evaluated_depsgraph_get(); e = o.evaluated_get(dg); me = e.to_mesh()
        cnt = {'l': 0, 'r': 0}; flaeche = {'l': 0.0, 'r': 0.0}
        for idx, bn, n0 in polys:
            pb = tgt.pose.bones[bn]
            R = (pb.matrix @ tgt.data.bones[bn].matrix_local.inverted()).to_3x3()
            if me.polygons[idx].normal.dot(R @ n0) < 0:
                s = bn[-1]; cnt[s] += 1; flaeche[s] += me.polygons[idx].area
        print('KIPP', clip, f, {k: (cnt[k], round(flaeche[k] * 1e4, 2)) for k in cnt}, 'cm2')
        e.to_mesh_clear()
