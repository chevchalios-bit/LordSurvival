"""Ego-Clips aus der Arbeitsdatei als glb + Begleitdatei exportieren.
python export_ego.py -- <datei.blend> <ausgabe.glb> <quelle_info.json>"""
import bpy, sys, json, math
from mathutils import Vector

a = sys.argv[sys.argv.index('--') + 1:]
BL, OUT, INFO = a[:3]
NUR_SKELETT = len(a) > 3 and a[3] == 'skelett'
bpy.ops.wm.open_mainfile(filepath=BL)
sc = bpy.context.scene
src = bpy.data.objects['Rig']; tgt = bpy.data.objects['spieler']
FPS = sc.render.fps
bericht = json.load(open(BL.replace('.blend', '_bericht.json')))
quelle = json.load(open(INFO))
import os
DR = json.load(open(BL.replace('.blend', '_drehung.json'))) if os.path.exists(BL.replace('.blend', '_drehung.json')) else None
KEY = {'grundpose': 'DefaultPose', 'halten': 'MK_Idle', 'nachladen_schnell': 'MK_ReloadFast', 'nachladen_leer': 'MK_ReloadFull', 'schuss': 'MK_Shot', 'gehen': 'MK_walk'}
ego = [x for x in bpy.data.actions if x.name.startswith('ego_')]

# Ereignisse aus den Waffenteilen der Quelle
def rel(n):
    pb = src.pose.bones[n]; body = src.pose.bones['Body']
    return body.matrix.inverted() @ pb.matrix.translation
clips = {}
for act in ego:
    kurz = act.name.split('_', 2)[2]
    s = [x for x in bpy.data.actions if x.name.startswith('Rig|') and x.name.endswith(KEY[kurz])][0]
    src.animation_data.action = s; src.animation_data.action_slot = s.slots[0]
    f0, f1 = int(round(s.frame_range[0])), int(round(s.frame_range[1]))
    sc.frame_set(f0); m0 = rel('Mag'); s0 = rel('Slide')
    ev = []; mag_out = False; sl_back = False
    for f in range(f0, f1 + 1):
        sc.frame_set(f)
        dm = (rel('Mag') - m0).length; ds = (rel('Slide') - s0).length
        t = round((f - f0) / FPS, 3)
        if not mag_out and dm > 0.01: ev.append(['magazin_raus', t]); mag_out = True
        if mag_out and dm < 0.003 and not any(e[0] == 'magazin_rein' for e in ev): ev.append(['magazin_rein', t])
        if not sl_back and ds > 0.01:
            ev.append(['schuss' if kurz == 'schuss' else 'verschluss_zurueck', t]); sl_back = True
        if sl_back and ds < 0.003: ev.append(['verschluss_vor', t]); sl_back = False
    b = bericht['clips'][act.name]
    clips[act.name] = dict(bilder=b['bilder'], sekunden=b['sekunden'], schleife=kurz in ('halten', 'gehen'), ereignisse=ev,
                           quelle=s.name.split('|')[-1],
                           waffen_versatz_godot_je_bild=[[round(v[0], 4), round(v[2], 4), round(-v[1], 4)] for v in b['waffen_versatz_je_bild']])
    if DR and act.name in DR['clips']:
        clips[act.name]['waffen_drehung_godot_je_bild'] = DR['clips'][act.name]['waffen_drehung_godot_je_bild']
        clips[act.name]['waffen_versatz_in_hand_godot_je_bild'] = DR['clips'][act.name]['waffen_versatz_in_hand_godot_je_bild']
    print(act.name, ev)

# Szene aufräumen: nur Spieler + Ego-Clips
for o in list(bpy.data.objects):
    if o.name in ('Rig', 'Blickrichtung', 'mesh', 'Makarov_base') or o.type in ('CAMERA', 'LIGHT') or (NUR_SKELETT and o.type == 'MESH'):
        bpy.data.objects.remove(o)
for x in list(bpy.data.actions):
    if not x.name.startswith('ego_'): bpy.data.actions.remove(x)
tgt.rotation_euler = (0, 0, 0)
tgt.animation_data.action = None
for pb in tgt.pose.bones: pb.matrix_basis.identity()
# Nur Armknochen tragen Kurven; nach Bild 0 schieben
tr = tgt.animation_data
for t in list(tr.nla_tracks): tr.nla_tracks.remove(t)
for act in ego:
    t = tr.nla_tracks.new(); t.name = act.name
    st = t.strips.new(act.name, 1, act); st.action_frame_start, st.action_frame_end = act.frame_range
    t.mute = True
bpy.ops.export_scene.gltf(filepath=OUT, export_format='GLB', export_animation_mode='NLA_TRACKS', export_anim_slide_to_zero=True,
                          export_force_sampling=True, export_frame_step=1, export_optimize_animation_size=False)
json.dump(dict(
    skelett='LS-Mensch (spieler.glb, UE4/Manny-Knochennamen)', fps=FPS,
    raum='wie spieler.glb: Modell schaut +Z, im Spiel 180° drehen; Arme gelten für Kamera am Marker Augen',
    nur_knochen='upperarm/lowerarm/hand und Finger beider Seiten; Schlüsselbein, Rumpf, Kopf in Ruhe',
    waffe='Waffenteile (Body, Slide, Mag, Hammer, Trig) bewegen sich in der Quelle ccransh_makarov_pm.glb mit gleicher Zeitbasis; Versatz Quelle->Spieler-Augen: ' + str([round(v, 4) for v in bericht['versatz_kamera']]),
    waffen_versatz='Je Bild zusätzlicher Versatz der ganzen Waffe (samt Händen) in Metern im Kameraraum von Godot (x rechts, y oben, -z vorn), damit das rechte Handgelenk gerade bleibt (höchstens 12°). Auf die Waffenlage zum gleichen Bild addieren.',
    waffen_drehung='Je Bild Einheitsquaternion (x, y, z, w) im Kameraraum von Godot: Drehung der Waffe gegenüber der Lage „folgt der Hand“ (Bezug halten Bild 1), Drehpunkt Marker Hand_R, Hemisphäre stetig. Reihenfolge: Drehung um Hand_R, dann waffen_versatz_in_hand (nur Waffe, m, Kameraraum), dann waffen_versatz (Waffe samt Händen), dann IK-Griffe.',
    hinweis_nachladen='Griff zur Magazintasche: Quelle greift hinter die Kamera, hier umgeleitet zur Gürteltasche vorn links an der Hüfte',
    quelle=quelle['nennung'], lizenz=quelle['lizenz'], clips=clips), open(OUT.replace('.glb', '_clips.json'), 'w'), indent=1, ensure_ascii=False)
print('OK', OUT)
