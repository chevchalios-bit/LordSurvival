"""Fußrutschen/Tempo der Fortbewegungsclips: je Clip Schrittgeschwindigkeit des Standfußes (m/s) und Rutschen."""
import bpy, sys, json
from mathutils import Vector
a = sys.argv[sys.argv.index('--') + 1:]
bpy.ops.wm.read_factory_settings(use_empty=True)
bpy.ops.import_scene.gltf(filepath=a[0])
arm = [o for o in bpy.data.objects if o.type == 'ARMATURE'][0]
sc = bpy.context.scene; FPS = 30
for t in arm.animation_data.nla_tracks: t.mute = True
erg = {}
for clip in a[1].split(','):
    act = bpy.data.actions[clip]; arm.animation_data.action = act
    f0, f1 = map(int, act.frame_range)
    P = {s: [] for s in ('l', 'r')}
    for f in range(f0, f1 + 1):
        sc.frame_set(f)
        for s in P: P[s].append((arm.matrix_world @ arm.pose.bones[f'ball_{s}'].head).copy())
    res = {}
    for s, ps in P.items():
        zmin = min(p.z for p in ps)
        kont = [i for i, p in enumerate(ps) if p.z < zmin + 0.008]
        vs = [(ps[i + 1] - ps[i]) * FPS for i in kont if i + 1 < len(ps) and i + 1 in kont]
        if not vs: continue
        vy = sorted(v.y for v in vs)[len(vs) // 2]; vx = sorted(v.x for v in vs)[len(vs) // 2]
        # Schrittlänge: Weg des Beckens je Zyklus = Fußweg rückwärts während Kontakt nicht messbar bei Rumpf am Platz -> Tempo = Fußgeschwindigkeit im Kontakt
        res[s] = dict(kontakt_bilder=len(kont), fuss_v_vor=round(vy, 2), fuss_v_seit=round(vx, 2))
    erg[clip] = dict(bilder=f1 - f0 + 1, **res)
    print(clip, erg[clip])
