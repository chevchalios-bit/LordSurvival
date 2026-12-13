import bpy, sys, bmesh
from mathutils import Vector
a = sys.argv[sys.argv.index('--') + 1:]
bpy.ops.wm.open_mainfile(filepath=a[0]); act = a[1]; fr = int(a[2])
arm = [o for o in bpy.data.objects if o.type == 'ARMATURE'][0]
arm.animation_data.action = bpy.data.actions[act]; bpy.context.scene.frame_set(fr)
dg = bpy.context.evaluated_depsgraph_get()
for o in bpy.data.objects:
    if o.type != 'MESH' or 'hand_r' not in o.vertex_groups: continue
    gi = o.vertex_groups['hand_r'].index
    me = o.evaluated_get(dg).to_mesh(); bm = bmesh.new(); bm.from_mesh(me); bm.verts.ensure_lookup_table()
    orig = o.data
    res = []
    for v in bm.verts:
        ov = orig.vertices[v.index]
        if not any(g.group == gi and g.weight > 0.3 for g in ov.groups): continue
        nb = [e.other_vert(v) for e in v.link_edges]
        if not nb: continue
        m = sum((n.co for n in nb), Vector()) / len(nb); L = sum((e.calc_length() for e in v.link_edges)) / len(nb)
        res.append(((v.co - m).length / max(L, 1e-6), v.index, [o.vertex_groups[g.group].name + ':%.2f' % g.weight for g in ov.groups if g.weight > 0.05]))
    res.sort(reverse=True)
    print(o.name, len(res)); [print(round(r[0], 2), r[1], r[2]) for r in res[:400]]
