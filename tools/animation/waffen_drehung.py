"""Waffendrehung je Bild für das Spiel (mit Waffen-Thread vereinbart).

Im Spiel folgt die Waffe der rechten Hand (Marker Hand_R). Wo die Vorlage die Waffe in der Hand kippt
(Magazinwechsel), reicht das nicht: dafür je Bild eine Drehung der Waffe im Kameraraum von Godot,
Drehpunkt Marker Hand_R (hier: Ursprung hand_r), Einheitsquaternion (x, y, z, w), Hemisphäre stetig.
Bezug = Lage Hand->Waffe in 'halten' Bild 1. Restversatz (m) des Drehpunkts wird mit ausgegeben.

python waffen_drehung.py -- <datei.blend>   -> <datei>_drehung.json
"""
import bpy, sys, json, math
from mathutils import Vector, Matrix, Quaternion

a = sys.argv[sys.argv.index('--') + 1:]
BL = a[0]
bpy.ops.wm.open_mainfile(filepath=BL)
BER = json.load(open(BL.replace('.blend', '_bericht.json')))
ROOT = bpy.data.objects['Blickrichtung']
src = bpy.data.objects['Rig']; tgt = bpy.data.objects['spieler']
KEY = {'halten': 'MK_Idle', 'nachladen_schnell': 'MK_ReloadFast', 'nachladen_leer': 'MK_ReloadFull', 'schuss': 'MK_Shot', 'gehen': 'MK_walk'}
sc = bpy.context.scene


def setze(clip, kurz, f):
    s_act = [x for x in bpy.data.actions if x.name.startswith('Rig|') and x.name.endswith(KEY[kurz])][0]
    src.animation_data.action = s_act; src.animation_data.action_slot = s_act.slots[0]
    tgt.animation_data.action = bpy.data.actions[clip]
    c = BER['clips'][clip]
    i = max(0, min(len(c['waffen_versatz_je_bild']) - 1, f - c['start_bild']))
    ROOT.location = Vector(BER['versatz_kamera']) + Vector(c['waffen_versatz_je_bild'][i])
    sc.frame_set(f); bpy.context.view_layer.update()


def lage():
    B = src.matrix_world @ src.pose.bones['Body'].matrix
    H = tgt.matrix_world @ tgt.pose.bones['hand_r'].matrix
    return B.to_quaternion(), H.to_quaternion(), H.translation.copy(), B


def godot_q(q):   # Blender-Welt (x rechts, y vor, z oben) -> Godot-Kamera (x rechts, y oben, -z vor)
    return [q.x, q.z, -q.y, q.w]


setze('ego_makarov_halten', 'halten', BER['clips']['ego_makarov_halten']['start_bild'])
qB0, qH0, h0, B0 = lage()
C = qH0.inverted() @ qB0                           # Hand -> Waffe (Drehung)
P = B0.inverted() @ h0                             # Drehpunkt im Waffenrahmen
aus = dict(bezug='halten Bild 1: Lage Hand->Waffe', drehpunkt='Ursprung hand_r (= Marker Hand_R)', raum='Godot-Kamera x rechts, y oben, -z vorn',
           clips={})
for clip, c in BER['clips'].items():
    kurz = clip.split('_', 2)[2]
    if kurz not in KEY: continue
    qs, rest, vs, maxw = [], [], [], 0.0
    prev = None
    for k in range(c['bilder']):
        f = c['start_bild'] + k
        setze(clip, kurz, f)
        qB, qH, h, B = lage()
        D = qB @ (qH @ C).inverted()                # Welt-Drehung der Waffe gegenüber 'folgt der Hand'
        D.normalize()
        if prev is not None and D.dot(prev) < 0: D = -D
        elif prev is None and D.w < 0: D = -D
        prev = D
        w = math.degrees(D.angle); maxw = max(maxw, min(w, 360 - w))
        qs.append([round(x, 5) for x in godot_q(D)])
        r = (B @ P) - h                              # Drehpunkt der echten Waffe minus Handursprung
        rest.append(round(r.length * 1000, 2))
        # nach der Drehung um den Handursprung bleibt der Drehpunkt der Waffe um r neben der Hand: nur die Waffe verschieben
        vs.append([round(r.x, 5), round(r.z, 5), round(-r.y, 5)])
    sprung_g = max([math.degrees(Quaternion((a[3], a[0], a[1], a[2])).rotation_difference(Quaternion((b[3], b[0], b[1], b[2]))).angle) for a, b in zip(qs, qs[1:])] or [0])
    sprung_mm = max([math.dist(a, b) * 1000 for a, b in zip(vs, vs[1:])] or [0])
    print(clip, 'größter Sprung Hand-Waffe von Bild zu Bild', round(sprung_g, 2), 'Grad', round(sprung_mm, 2), 'mm')
    aus['clips'][clip] = dict(sprung_grad_max=round(sprung_g, 2), sprung_mm_max=round(sprung_mm, 2), waffen_drehung_godot_je_bild=qs, waffen_versatz_in_hand_godot_je_bild=vs, max_grad=round(maxw, 2), rest_drehpunkt_mm_max=max(rest))
    print(clip, 'max Drehung', round(maxw, 2), 'Grad, Restversatz Drehpunkt max', max(rest), 'mm')
json.dump(aus, open(BL.replace('.blend', '_drehung.json'), 'w'), indent=1)
print('OK')
