"""Automatische Griffprüfung je Bild (QS-Vorgabe 6.12.):
 1. Zeigefinger rechts am Abzug: Haut der Zeigefingerkuppe (index_03_r) höchstens 1,5 mm von der Abzugsfläche
    (früher: Knochenspitze zu einem Vorlagenpunkt; die Knochenspitze liegt aber ~5 mm in der Fingerkuppe).
 2. Kein Fingerglied in der Waffe: Haut-Vertices der Finger (Gewicht > 0,5) höchstens 2 mm im Waffennetz.
python griff_test.py -- <arbeit.blend> [bericht.json]"""
import bpy, sys, json
from mathutils import Vector
from mathutils.bvhtree import BVHTree
a = sys.argv[sys.argv.index('--') + 1:]
bpy.ops.wm.open_mainfile(filepath=a[0])
import json as _j
from mathutils import Vector as _V
_BER = _j.load(open((a[0] if 'griff' in __file__ else BL).replace('.blend', '_bericht.json')))
_ROOT = bpy.data.objects['Blickrichtung']


def setze_bild(clipname, f):
    """Bild f (Quellzählung) setzen und die Waffe samt Vorlage um den Versatz dieses Bildes verschieben."""
    c = _BER['clips'][clipname]
    i = max(0, min(len(c['waffen_versatz_je_bild']) - 1, f - c['start_bild']))
    _ROOT.location = _V(_BER['versatz_kamera']) + _V(c['waffen_versatz_je_bild'][i])
    bpy.context.scene.frame_set(f)
    bpy.context.view_layer.update()

sc = bpy.context.scene
src = bpy.data.objects['Rig']; tgt = bpy.data.objects['spieler']
gun = bpy.data.objects['Makarov_base']; body = bpy.data.objects['spieler_Koerper']
info = json.load(open(a[0].replace('.blend', '_bericht.json')))
ZIEL = Vector(info['zeige_ziel'])
KEY = {'halten': 'MK_Idle', 'nachladen_schnell': 'MK_ReloadFast', 'nachladen_leer': 'MK_ReloadFull', 'schuss': 'MK_Shot', 'gehen': 'MK_walk'}
import os
if os.environ.get('CLIPS'): KEY = {k: v for k, v in KEY.items() if k in os.environ['CLIPS'].split(',')}
FING = [f'{f}_0{i}_{s}' for f in ('thumb', 'index', 'middle', 'ring', 'pinky') for i in (1, 2, 3) for s in ('l', 'r')] + ['hand_l', 'hand_r']
gi = {g.index: g.name for g in body.vertex_groups if g.name in FING}
vids = []
for v in body.data.vertices:
    for g in v.groups:
        if g.group in gi and g.weight > 0.5: vids.append((v.index, gi[g.group])); break
DIRS = [Vector(d).normalized() for d in ((1, 0.013, 0.021), (-0.017, 1, 0.011), (0.012, -0.019, 1), (-1, 0.31, -0.27), (0.29, -1, 0.33), (-0.23, 0.37, -1), (0.57, 0.61, -0.55))]


def innen(bvh, p):
    """Strahl-Parität in 3 Richtungen, Mehrheit entscheidet (robust bei offenen Teilnetzen)."""
    stimmen = 0
    for d in DIRS:
        n = 0; o = p.copy()
        for _ in range(40):
            loc, nor, idx, dist = bvh.ray_cast(o, d, 1.0)
            if loc is None: break
            n += 1; o = loc + d * 2e-4   # doppelte/aneinanderliegende Flächen nur einmal zählen
        stimmen += n % 2
    return stimmen >= 4


erg = {}
alle_ok = True
for clip, k in KEY.items():
    act = bpy.data.actions['ego_makarov_' + clip]
    s = [x for x in bpy.data.actions if x.name.startswith('Rig|') and x.name.endswith(k)][0]
    src.animation_data.action = s; src.animation_data.action_slot = s.slots[0]
    tgt.animation_data.action = act
    f0, f1 = int(round(s.frame_range[0])), int(round(s.frame_range[1]))
    max_abz = 0; schlimm = []; max_tief = 0; gelenk = {}; zuviel = {}
    for f in range(f0, f1 + 1):
        setze_bild('ego_makarov_' + clip, f)
        dg = bpy.context.evaluated_depsgraph_get()
        bw = src.matrix_world @ src.pose.bones['Body'].matrix
        tip = tgt.matrix_world @ tgt.pose.bones['index_03_r'].tail
        _gi = gun.vertex_groups['Trig'].index
        _ge = gun.evaluated_get(dg); _gm = _ge.to_mesh()
        _tv = {v.index for v in gun.data.vertices if any(g.group == _gi and g.weight > 0.5 for g in v.groups)}
        _tb = BVHTree.FromPolygons([gun.matrix_world @ v.co for v in _gm.vertices], [p.vertices[:] for p in _gm.polygons if all(i in _tv for i in p.vertices)])
        _ge.to_mesh_clear()
        _be = body.evaluated_get(dg); _bm = _be.to_mesh()
        d = min((_tb.find_nearest(body.matrix_world @ _bm.vertices[vi].co, 0.05)[3] or 0.05) for vi, g in vids if g == 'index_03_r')
        _be.to_mesh_clear()
        for hs in ('r', 'l'):
            la = tgt.pose.bones['lowerarm_' + hs]; ha = tgt.pose.bones['hand_' + hs]
            import math
            def neutral(o, n):
                b = o.data.bones; return (b['middle_01_' + hs].head_local - b['hand_' + hs].head_local).angle(b['lowerarm_' + hs].tail_local - b['lowerarm_' + hs].head_local)
            w = math.degrees((la.tail - la.head).angle(tgt.pose.bones['middle_01_' + hs].head - ha.head) - neutral(tgt, hs))
            gelenk[hs] = max(gelenk.get(hs, 0), w)
            if w > 20: zuviel.setdefault(hs, []).append(f - f0)
        max_abz = max(max_abz, d)
        ge = gun.evaluated_get(dg); gm = ge.to_mesh()
        bvh = BVHTree.FromPolygons([gun.matrix_world @ v.co for v in gm.vertices], [p.vertices[:] for p in gm.polygons])
        ge.to_mesh_clear()
        be = body.evaluated_get(dg); bm = be.to_mesh()
        tief_f = 0; wer = None
        for vi, g in vids:
            p = body.matrix_world @ bm.vertices[vi].co
            loc, nor, idx, dist = bvh.find_nearest(p, 0.03)
            if loc is not None and dist > tief_f and dist > 0.0005 and innen(bvh, p):
                tief_f = dist; wer = g
        be.to_mesh_clear()
        if tief_f > 0.0005: schlimm.append([f - f0, wer, round(tief_f * 1000, 1)])
        max_tief = max(max_tief, tief_f)
    ok = max_abz < 0.0015 and not schlimm
    alle_ok &= ok
    erg[clip] = dict(ok=ok, gelenk_ueber20_bilder={k: (len(v), v[0], v[-1]) for k, v in zuviel.items()}, handgelenk_max_grad={k: round(v) for k, v in gelenk.items()}, zeigefinger_abzug_max_mm=round(max_abz * 1000, 1), eindringen_max_mm=round(max_tief * 1000, 1),
                     bilder_mit_eindringen=len(schlimm), beispiele=schlimm[:8], alle=schlimm)
    print(clip, erg[clip])
if len(a) > 1: json.dump(dict(alle_ok=alle_ok, clips=erg), open(a[1], 'w'), indent=1, ensure_ascii=False)
print('ALLE_OK', alle_ok)
