"""Nahtvertices (gleiche Position, getrennte UV-Inseln) bekommen identische Gewichte (Mittelwert).
Sonst reißt die Haut an der Naht auf, sobald sich die Knochen verdrehen (Befund v2.1, Unterarm).
python naht_gewichte.py -- <ein.blend> <aus.blend> [netzname]"""
import bpy, sys, shutil
from collections import defaultdict
a = sys.argv[sys.argv.index('--') + 1:]
bpy.ops.wm.open_mainfile(filepath=a[0])
ob = bpy.data.objects[a[2] if len(a) > 2 else 'spieler_Koerper']
me = ob.data
gruppen = defaultdict(list)
for v in me.vertices:
    gruppen[tuple(round(c, 5) for c in v.co)].append(v.index)
n_gr = 0; n_v = 0
for idx in gruppen.values():
    if len(idx) < 2: continue
    summe = defaultdict(float)
    for i in idx:
        for g in me.vertices[i].groups: summe[g.group] += g.weight
    mittel = {g: w / len(idx) for g, w in summe.items()}
    unterschied = any(abs({g.group: g.weight for g in me.vertices[i].groups}.get(k, 0) - w) > 1e-4 for i in idx for k, w in mittel.items())
    if not unterschied: continue
    n_gr += 1; n_v += len(idx)
    for i in idx:
        for g in list(me.vertices[i].groups):
            ob.vertex_groups[g.group].remove([i])
        for g, w in mittel.items():
            if w > 1e-5: ob.vertex_groups[g].add([i], w, 'REPLACE')
print('NAHT angeglichen', n_gr, 'Stellen,', n_v, 'Vertices')
bpy.ops.wm.save_as_mainfile(filepath=a[1])
try: shutil.copy(a[0].replace('.blend', '_bericht.json'), a[1].replace('.blend', '_bericht.json'))
except Exception: pass
