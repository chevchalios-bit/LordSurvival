"""Tempo je Clip aus Unterbild-Abtastung (8 je Bild): Standfuß (foot_*, ball_*) Regression im Kontaktfenster z<zmin+SCHW."""
import bpy, sys
a = sys.argv[sys.argv.index('--') + 1:]
SCHW = float(a[2]) if len(a) > 2 else 0.01
bpy.ops.wm.read_factory_settings(use_empty=True)
bpy.ops.import_scene.gltf(filepath=a[0])
arm = [o for o in bpy.data.objects if o.type == 'ARMATURE'][0]
sc = bpy.context.scene; FPS = 30; U = 8
for t in arm.animation_data.nla_tracks: t.mute = True
for clip in a[1].split(','):
    act = bpy.data.actions[clip]; arm.animation_data.action = act
    f0, f1 = map(int, act.frame_range)
    for kn in ('foot', 'ball'):
      for s in ('l', 'r'):
        ps = []
        for f in range(f0, f1):
            for u in range(U):
                sc.frame_set(f, subframe=u / U)
                ps.append((arm.matrix_world @ arm.pose.bones[f'{kn}_{s}'].head).copy())
        zmin = min(p.z for p in ps)
        k = [p.z < zmin + SCHW for p in ps]
        best, cur = [], []
        for i, b in enumerate(k + k):  # Schleife: Fenster über Clipende
            if b and len(cur) < len(ps): cur.append(i)
            else:
                if len(cur) > len(best): best = cur
                cur = []
        n = len(best)
        if n < 4: print('ERG', clip, kn, s, 'kontakt zu kurz'); continue
        L = len(ps); t = [i / (FPS * U) for i in best]; tm = sum(t) / n
        ys = [ps[i % L].y for i in best]; ym = sum(ys) / n
        vy = sum((t[j] - tm) * (ys[j] - ym) for j in range(n)) / sum((x - tm) ** 2 for x in t)
        rest = max(abs(ys[j] - (ym + vy * (t[j] - tm))) for j in range(n))
        print('ERG', clip, kn, s, f'kontakt {n/U/FPS:.3f}s ({n*100//L}%) v {vy:+.2f} m/s rest {rest*1000:.0f} mm')
