"""Nahkampfgriffe als glb (Skelett LS-Mensch + Körpernetz ohne Material, je Griff ein Clip mit 2 Bildern) und Begleit-json.
python export_nahkampf.py -- <griffe.blend> <ausgabe.glb>"""
import bpy, sys, json, os
a = sys.argv[sys.argv.index('--') + 1:]
BL, OUT = a[:2]
bpy.ops.wm.open_mainfile(filepath=BL)
ber = json.load(open(os.path.join(os.path.dirname(BL), 'griffe_bericht.json')))
tgt = bpy.data.objects['spieler']
for o in list(bpy.data.objects):
    if o.type == 'MESH' and o.name != 'spieler_Koerper': bpy.data.objects.remove(o)
    elif o.type not in ('MESH', 'ARMATURE'): bpy.data.objects.remove(o)
koerper = bpy.data.objects['spieler_Koerper']
koerper.data.materials.clear()
ego = [x for x in bpy.data.actions if x.name.startswith('ego_nahkampf_')]
for x in list(bpy.data.actions):
    if x not in ego: bpy.data.actions.remove(x)
tr = tgt.animation_data; tr.action = None
for t in list(tr.nla_tracks): tr.nla_tracks.remove(t)
for pb in tgt.pose.bones: pb.matrix_basis.identity()
for act in sorted(ego, key=lambda x: x.name):
    t = tr.nla_tracks.new(); t.name = act.name
    st = t.strips.new(act.name, 0, act); t.mute = True
bpy.ops.export_scene.gltf(filepath=OUT, export_format='GLB', export_animation_mode='NLA_TRACKS', export_anim_slide_to_zero=True,
                          export_force_sampling=True, export_frame_step=1, export_optimize_animation_size=False, export_materials='NONE')
clips = {}
for name, info in ber['griffe'].items():
    t = name[-1]
    c = dict(clip='ego_nahkampf_' + name, zeit=0.0, hand=t)
    if 'mitte' in info:
        c[t] = dict(mitte=info['mitte'], achse=info['achse'], normale=info['normale'])
        c['stiel_durchmesser_m'] = info['stiel_radius'] * 2
    clips[name] = c
for art in ('stiel', 'faust'):
    c = dict(clip='ego_nahkampf_' + art, zeit=0.0, hand='beide')
    for t in ('r', 'l'):
        info = ber['griffe'][f'{art}_{t}']
        if 'mitte' in info: c[t] = dict(mitte=info['mitte'], achse=info['achse'], normale=info['normale'])
    clips[art] = c
json.dump(dict(
    _info='Nahkampfgriffe auf LS-Mensch (spieler.glb). Je Griff ein Clip (2 Bilder, gleiche Pose), nur Fingerknochen; stiel_r/_l und faust_r/_l je eine Hand, stiel und faust beide Hände (für ArmRig.AddClipPose). '
          'mitte/achse/normale: Stielrahmen im Knochenraum hand_<seite> (Meter; achse = Stielachse zur Zeigefingerseite, normale = von der Handfläche zum Stiel). '
          'Format wie game/data/griffe.json "clips".',
    skelett='LS-Mensch (spieler.glb, UE4/Manny-Knochennamen)', datei='res://assets/animation/ego/ego_nahkampf.glb',
    quelle_stiel=ber['quelle_stiel'], quelle_faust=ber['quelle_faust'], lizenz='CC BY 4.0 (beide Quellen), Nennung in docs/LIZENZEN.md',
    griffe=clips, messung={k: v.get('messung', {}) for k, v in ber['griffe'].items()},
    anpassung={k: v['anpassung_an_unsere_hand'] for k, v in ber['griffe'].items() if 'anpassung_an_unsere_hand' in v}),
    open(OUT.replace('.glb', '_griffe.json'), 'w'), indent=1, ensure_ascii=False)
print('OK', OUT)
