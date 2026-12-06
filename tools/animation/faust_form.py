"""Korrekturform (Blendshape) faust_r / faust_l für spieler.glb (v2), Regie 6.12. 23:26 Berlin.
In der Faust sinken die Fingerspitzen tiefer, als die v2-Handfläche dick ist. Die Form drückt nur das Polster der
Finger-End- und Mittelglieder flach an die Handflächenhaut (Weichteil wird gequetscht wie bei einer echten Faust).
Keine Knochen, kein Maß. Wert 0 = Ruhe (unverändert), 1 = mit dem Faustgriff.
python faust_form.py -- <spieler.glb> <griffe_quats.json> <aus.glb> [bericht.json]"""
import bpy, sys, json, math
from mathutils import Vector, Matrix, Quaternion
from mathutils.kdtree import KDTree
a = sys.argv[sys.argv.index('--') + 1:]
bpy.ops.wm.read_factory_settings(use_empty=True)
bpy.ops.import_scene.gltf(filepath=a[0])
Q = json.load(open(a[1]))
body = bpy.data.objects['spieler_Koerper']; arm = bpy.data.objects['spieler']
me = body.data
if not me.shape_keys: body.shape_key_add(name='Basis', from_mix=False)
gname = {g.index: g.name for g in body.vertex_groups}
RAND = 0.0005      # Fingerpolster bleibt 0,5 mm vor der Handflächenhaut
BERICHT = {}
for t in ('r', 'l'):
    for pb in arm.pose.bones: pb.matrix_basis = Matrix()
    for g, q in Q[f'faust_{t}'].items():
        pb = arm.pose.bones[g]; pb.rotation_mode = 'QUATERNION'; pb.rotation_quaternion = Quaternion(q)
    bpy.context.view_layer.update()
    dg = bpy.context.evaluated_depsgraph_get(); ev = body.evaluated_get(dg); em = ev.to_mesh()
    BW = body.matrix_world
    P = [BW @ v.co for v in em.vertices]
    ev.to_mesh_clear()
    dom = {}
    for v in me.vertices:
        if v.groups:
            gg = max(v.groups, key=lambda x: x.weight); dom[v.index] = gname[gg.group]
    H = [i for i, n in dom.items() if n == f'hand_{t}']
    F = [i for i, n in dom.items() if n.endswith(f'_03_{t}') and n.split('_')[0] in ('index', 'middle', 'ring', 'pinky')] + \
        [i for i, n in dom.items() if n.endswith(f'_02_{t}') and n.split('_')[0] in ('index', 'middle', 'ring', 'pinky')]
    # Richtung Handrücken: Handrahmen aus Knochen
    PB = lambda n: arm.matrix_world @ arm.pose.bones[n].head
    y = (PB(f'middle_01_{t}') - PB(f'hand_{t}')).normalized(); x = PB(f'index_01_{t}') - PB(f'pinky_01_{t}'); x = (x - y * x.dot(y)).normalized()
    hd = x.cross(y).normalized()
    mid = sum((P[i] for i in F), Vector()) / len(F)
    if (mid - PB(f'hand_{t}')).dot(hd) > 0: hd = -hd      # hd zeigt zum Handrücken, Finger liegen auf der Gegenseite
    # Handflächenhaut je Ort: kleinste Höhe entlang hd der Handvertices in 8 mm Umkreis (quer zu hd)
    def quer(p): return p - hd * p.dot(hd)
    kd = KDTree(len(H))
    for k, i in enumerate(H): kd.insert(quer(P[i]), k)
    kd.balance()
    ziel = {}
    for i in F:
        p = P[i]; nb = kd.find_range(quer(p), 0.008)
        if len(nb) < 3: continue
        hs = [P[H[k]].dot(hd) for _, k, _ in nb]
        unten, oben = min(hs), max(hs)
        if oben - unten < 0.015: continue        # nur echte Handfläche (nicht der Knöchelrand)
        if p.dot(hd) > unten - RAND:
            ziel[i] = p - hd * (p.dot(hd) - (unten - RAND))
    # Verschiebungen glätten (Nachbarn im Fingernetz), damit keine Kante am Übergang entsteht
    nach = {i: set() for i in F}
    Fs = set(F)
    for e in me.edges:
        u, v = e.vertices
        if u in Fs and v in Fs: nach[u].add(v); nach[v].add(u)
    d = {i: (ziel[i] - P[i]) if i in ziel else Vector() for i in F}
    for _ in range(4):
        d2 = {}
        for i in F:
            if not nach[i]: d2[i] = d[i]; continue
            m = sum((d[j] for j in nach[i]), Vector()) / len(nach[i])
            d2[i] = d[i] * 0.5 + m * 0.5 if i not in ziel else (d[i] * 0.7 + m * 0.3)
        d = d2
    # Weltverschiebung -> Ruheraum des Netzes (Blendshape wirkt vor dem Skinning)
    AW = arm.matrix_world; AWi = AW.inverted(); BWi3 = BW.inverted().to_3x3()
    sk = body.shape_key_add(name=f'faust_{t}', from_mix=False)
    nmax = 0.0; n = 0
    for i in F:
        if d[i].length < 1e-5: continue
        v = me.vertices[i]
        B = Matrix(((0, 0, 0), (0, 0, 0), (0, 0, 0)))
        for gg in v.groups:
            nm = gname[gg.group]
            if nm not in arm.pose.bones: continue
            pb = arm.pose.bones[nm]
            B = B + (AW @ pb.matrix @ pb.bone.matrix_local.inverted() @ AWi).to_3x3() * gg.weight
        dr = BWi3 @ (B.inverted() @ d[i])
        sk.data[i].co = v.co + dr; nmax = max(nmax, d[i].length); n += 1
    sk.value = 0.0
    BERICHT[f'faust_{t}'] = dict(verschobene_vertices=n, max_mm=round(nmax * 1000, 1), im_ziel=len(ziel))
    print('FORM', t, BERICHT[f'faust_{t}'], flush=True)
for pb in arm.pose.bones: pb.matrix_basis = Matrix()
bpy.context.view_layer.update()
for o in bpy.data.objects: o.select_set(True)
bpy.ops.export_scene.gltf(filepath=a[2], export_animation_mode='ACTIONS', export_yup=True, export_morph=True)
if len(a) > 3: json.dump(BERICHT, open(a[3], 'w'), indent=1)
print('OK')
