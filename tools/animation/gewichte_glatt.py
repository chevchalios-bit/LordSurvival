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
# Nahtvertices (gleiche Lage, getrennte UV/Normalen) bekommen beim Glätten verschiedene Gewichte, weil das Netz dort
# getrennt ist -> Haut reißt bei Drehung auf (Regie 6.12.: Zickzack-Spalt am Handgelenk). Gleichliegende Vertices
# erhalten den Mittelwert ihrer Gewichte (alle Gruppen), danach wieder normalisiert.
from collections import defaultdict
lage = defaultdict(list)
for v in body.data.vertices: lage[tuple(round(c, 5) for c in v.co)].append(v)
vg = body.vertex_groups; ausgeglichen = 0
for vs in lage.values():
    if len(vs) < 2: continue
    summe = defaultdict(float)
    for v in vs:
        for g in v.groups: summe[g.group] += g.weight / len(vs)
    for v in vs:
        alt = {g.group for g in v.groups}
        for gi, w in summe.items(): vg[gi].add([v.index], w, 'REPLACE')
        for gi in alt - set(summe): vg[gi].remove([v.index])
    ausgeglichen += 1
print('NAHT ausgeglichene Stellen', ausgeglichen)
bpy.ops.object.vertex_group_normalize_all(lock_active=False)
tgt = bpy.data.objects['spieler']
for o in bpy.data.objects: o.select_set(True)
bpy.ops.export_scene.gltf(filepath=a[1], export_format='GLB', export_animation_mode='ACTIONS')
print('OK')
