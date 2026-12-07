import bpy, sys
from collections import defaultdict
a = sys.argv[sys.argv.index('--') + 1:]
for p in a:
    bpy.ops.wm.read_factory_settings(use_empty=True); bpy.ops.import_scene.gltf(filepath=p)
    b = bpy.data.objects['spieler_Koerper']; lage = defaultdict(list)
    for v in b.data.vertices: lage[tuple(round(c, 5) for c in v.co)].append(v)
    schlecht = 0; maxd = 0
    for vs in lage.values():
        if len(vs) < 2: continue
        ws = [{g.group: g.weight for g in v.groups} for v in vs]
        keys = set().union(*ws)
        d = max(abs(w.get(k, 0) - ws[0].get(k, 0)) for w in ws for k in keys)
        if d > 0.01: schlecht += 1
        maxd = max(maxd, d)
    print('NAHTPRUEF', p.split('/')[-2:], 'stellen_mit_abweichung', schlecht, 'max', round(maxd, 3))
