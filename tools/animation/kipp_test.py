"""Hautprüfung der Hand am echten Hautnetz (Spieler-Körper mit Skinning) je Aktion:
 - gekippt: Fläche, deren Normale gegenüber der mitgedrehten Ruhenormale (Drehung des Hauptknochens) um mehr als 90° kippt
 - gequetscht: Fläche mit weniger als 25 % ihrer Ruhefläche
 - durchdringend: Flächenpaare der Hand, die sich schneiden (ohne gemeinsame Ecke)
python kipp_test.py -- <griffe.blend> <aktion> [<aktion> …]"""
import bpy, sys, json
from mathutils import Vector
from mathutils.bvhtree import BVHTree
a = sys.argv[sys.argv.index('--') + 1:] if '--' in sys.argv else []
if a: bpy.ops.wm.open_mainfile(filepath=a[0])
def _init():
    pass
tgt = bpy.data.objects['spieler']; body = bpy.data.objects['spieler_Koerper']
FING = ('thumb', 'index', 'middle', 'ring', 'pinky', 'hand')
names = {g.index: g.name for g in body.vertex_groups}
dom = {}
for v in body.data.vertices:
    gs = [(names[g.group], g.weight) for g in v.groups if g.weight > 0.01]
    if gs: dom[v.index] = max(gs, key=lambda x: x[1])[0]
rest = [body.matrix_world @ v.co for v in body.data.vertices]
POLYS = {}
def pruefe(t):
    bpy.context.view_layer.update()
    dg = bpy.context.evaluated_depsgraph_get(); be = body.evaluated_get(dg); me = be.to_mesh()
    pos = [be.matrix_world @ v.co for v in me.vertices]
    if t not in POLYS:
        POLYS[t] = [p for p in body.data.polygons if all(dom.get(i, '').split('_')[0] in FING and dom.get(i, '').endswith('_' + t) for i in p.vertices)]
    polys = POLYS[t]
    gek = []; quet = []
    for p in polys:
        vs = list(p.vertices)
        nr = (rest[vs[1]] - rest[vs[0]]).cross(rest[vs[2]] - rest[vs[0]])
        np_ = (pos[vs[1]] - pos[vs[0]]).cross(pos[vs[2]] - pos[vs[0]])
        g = max(set(dom[i] for i in vs), key=lambda x: [dom[i] for i in vs].count(x))
        pb = tgt.pose.bones[g]; R = (tgt.matrix_world @ pb.matrix @ (tgt.matrix_world @ pb.bone.matrix_local).inverted()).to_3x3()
        if nr.length < 1e-12 or np_.length < 1e-12: continue
        if (R @ nr).normalized().dot(np_.normalized()) < 0: gek.append(g)
        if np_.length < 0.25 * nr.length: quet.append(g)
    tri = [list(p.vertices) for p in polys]
    bvh = BVHTree.FromPolygons(pos, tri, all_triangles=False)
    paare = [(i, j) for i, j in bvh.overlap(bvh) if i < j and not set(tri[i]) & set(tri[j])]
    durch = [dom[tri[i][0]] for i, j in paare]
    global PAARE
    PAARE = {}
    for i, j in paare:
        k = tuple(sorted((dom[tri[i][0]], dom[tri[j][0]]))); PAARE[k] = PAARE.get(k, 0) + 1
    be.to_mesh_clear()
    def je(l):
        d = {}
        for k in l: d[k] = d.get(k, 0) + 1
        return d
    return dict(flaechen=len(polys), gekippt=len(gek), gekippt_je_knochen=je(gek), gequetscht=len(quet), gequetscht_je_knochen=je(quet),
                durchdringend_paare=len(durch), durchdringend_je_knochen=je(durch))


if __name__ == '__main__':
    erg = {}
    for akt in a[1:]:
        t = akt[-1]
        tgt.animation_data.action = None if akt.startswith('ruhe') else bpy.data.actions[akt]
        if akt.startswith('ruhe'):
            for pb in tgt.pose.bones: pb.matrix_basis.identity()
        bpy.context.scene.frame_set(0)
        erg[akt] = pruefe(t)
    print('KIPP', json.dumps(erg, ensure_ascii=False))
    print('PAARE', sorted(PAARE.items(), key=lambda x: -x[1])[:25])
