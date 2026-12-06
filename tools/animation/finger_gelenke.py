"""Fingergelenke von spieler.glb auf anatomische Gliedanteile setzen (Regie-Vorschlag 6.12.): Köpfe von *_02/*_03
(Zeige- bis Kleinfinger, beide Hände) wandern entlang der Fingerkette; Gesamtlänge, Grundgelenk und Fingerspitze bleiben.
Gewichte der Fingerglieder werden nach der neuen Lage auf der Kette verteilt (weicher Übergang ±UEB um jedes Gelenk);
der Handanteil jedes Vertex bleibt unverändert.
python finger_gelenke.py -- <spieler.glb> <aus.glb> [anteil_grund anteil_mittel] [uebergang_mm]"""
import bpy, sys, json
from mathutils import Vector
a = sys.argv[sys.argv.index('--') + 1:]
A1 = float(a[2]) if len(a) > 2 else 0.475; A2 = float(a[3]) if len(a) > 3 else 0.295
UEB = (float(a[4]) if len(a) > 4 else 5.0) / 1000
bpy.ops.wm.read_factory_settings(use_empty=True); bpy.ops.import_scene.gltf(filepath=a[0])
body = bpy.data.objects['spieler_Koerper']; arm = bpy.data.objects['spieler']
LANG = ('index', 'middle', 'ring', 'pinky')
# Kette in Armature-Raum (Ruhe)
ketten = {}
for t in ('l', 'r'):
    for f in LANG:
        bs = [arm.data.bones[f'{f}_0{i}_{t}'] for i in (1, 2, 3)]
        pts = [bs[0].head_local.copy(), bs[1].head_local.copy(), bs[2].head_local.copy(), bs[2].tail_local.copy()]
        ketten[(f, t)] = pts
def auf_kette(pts, s):
    L = [(pts[i + 1] - pts[i]).length for i in range(3)]
    for i in range(3):
        if s <= L[i] or i == 2: return pts[i] + (pts[i + 1] - pts[i]).normalized() * min(s, L[i])
        s -= L[i]
neu = {}
for k, pts in ketten.items():
    L = sum((pts[i + 1] - pts[i]).length for i in range(3))
    neu[k] = [pts[0], auf_kette(pts, L * A1), auf_kette(pts, L * (A1 + A2)), pts[3]]
# Knochen verschieben (Edit Mode); Rollen bleiben
bpy.context.view_layer.objects.active = arm
for o in bpy.data.objects: o.select_set(o == arm)
bpy.ops.object.mode_set(mode='EDIT')
eb = arm.data.edit_bones
for (f, t), p in neu.items():
    b1, b2, b3 = (eb[f'{f}_0{i}_{t}'] for i in (1, 2, 3))
    r2, r3 = b2.roll, b3.roll
    b1.tail = p[1]; b2.head = p[1]; b2.tail = p[2]; b3.head = p[2]; b3.tail = p[3]
bpy.ops.object.mode_set(mode='OBJECT')
# Gewichte neu verteilen: Lage s jedes Vertex entlang der alten Kette (Projektion), Kettenanteil nach neuen Gelenken
AWi = arm.matrix_world.inverted(); BW = body.matrix_world
vg = body.vertex_groups
def proj(pts, p):
    best = None; s0 = 0.0
    for i in range(3):
        a_, b_ = pts[i], pts[i + 1]; d = b_ - a_; l = d.length
        u = max(0.0, min(1.0, (p - a_).dot(d) / (l * l)))
        dist = (a_ + d * u - p).length
        if best is None or dist < best[0]: best = (dist, s0 + u * l)
        s0 += l
    return best[1]
def smooth(x):
    x = max(0.0, min(1.0, x)); return x * x * (3 - 2 * x)
geaendert = 0
for v in body.data.vertices:
    gw = {vg[g.group].name: g.weight for g in v.groups}
    for (f, t), pts in ketten.items():
        names = [f'{f}_0{i}_{t}' for i in (1, 2, 3)]
        W = sum(gw.get(n, 0.0) for n in names)
        if W < 1e-4: continue
        p = AWi @ (BW @ v.co); s = proj(pts, p)
        L = sum((pts[i + 1] - pts[i]).length for i in range(3)); j1, j2 = L * A1, L * (A1 + A2)
        # Anteil hinter Gelenk 1 bzw. 2 (weicher Übergang)
        h1 = smooth((s - (j1 - UEB)) / (2 * UEB)); h2 = smooth((s - (j2 - UEB)) / (2 * UEB))
        w1, w2, w3 = W * (1 - h1), W * (h1 - h2), W * h2
        for n, w in zip(names, (w1, w2, w3)):
            if w > 1e-5: vg[n].add([v.index], w, 'REPLACE')
            elif n in gw: vg[n].remove([v.index])
        geaendert += 1
print('GELENKE', json.dumps({f'{f}_{t}': [round((p[i + 1] - p[i]).length * 1000, 1) for i in range(3)] for (f, t), p in neu.items()}), 'vertices', geaendert)
for o in bpy.data.objects: o.select_set(True)
bpy.ops.export_scene.gltf(filepath=a[1], export_animation_mode='ACTIONS', export_yup=True, export_morph=True)
print('OK')
