"""Ego-Schwungclips als glb (Skelett LS-Mensch v2.1 + Körpernetz ohne Material, 60 fps) und Begleit-json.
python export_schwung.py -- <ausgabe.glb> <schwung1.blend> [<schwung2.blend> ...]
Je blend: Aktion ego_schwung_* und daneben <blend ohne .blend>_<name>.json aus schwung2.py/beid.py."""
import bpy, sys, json, os, glob
a = sys.argv[sys.argv.index('--') + 1:]
OUT, BLS = a[0], a[1:]
bpy.ops.wm.open_mainfile(filepath=BLS[0])
for bl in BLS[1:]:
    with bpy.data.libraries.load(bl) as (src, dst):
        dst.actions = [n for n in src.actions if n.startswith('ego_schwung_')]
tgt = bpy.data.objects['spieler']; sc = bpy.context.scene
sc.render.fps = 60; sc.render.fps_base = 1
for o in list(bpy.data.objects):
    if o.type == 'MESH' and o.name != 'spieler_Koerper': bpy.data.objects.remove(o)
    elif o.type not in ('MESH', 'ARMATURE'): bpy.data.objects.remove(o)
bpy.data.objects['spieler_Koerper'].data.materials.clear()
clips = [x for x in bpy.data.actions if x.name.startswith('ego_schwung_')]
for x in list(bpy.data.actions):
    if x not in clips: bpy.data.actions.remove(x)
tr = tgt.animation_data; tr.action = None
for t in list(tr.nla_tracks): tr.nla_tracks.remove(t)
for pb in tgt.pose.bones: pb.matrix_basis.identity()
for act in sorted(clips, key=lambda x: x.name):
    t = tr.nla_tracks.new(); t.name = act.name; t.strips.new(act.name, 0, act); t.mute = True
bpy.ops.export_scene.gltf(filepath=OUT, export_format='GLB', export_animation_mode='NLA_TRACKS', export_anim_slide_to_zero=True,
                          export_force_sampling=True, export_frame_step=1, export_optimize_animation_size=False, export_materials='NONE')
alle = {}
for bl in BLS:
    for j in glob.glob(bl.replace('.blend', '_*.json')):
        J = json.load(open(j)); alle[J['clip']] = J
json.dump(dict(_info='Ego-Schwungclips Nahkampf auf LS-Mensch v2.1, 60 fps. Je Clip: dauer_s, treffer_s (Spitze am schnellsten), '
                     'bahn je Bild im Godot-Kameraraum (x rechts, y oben, -z vorn, Ursprung Auge): mitte/achse = Stielrahmen der rechten Hand, '
                     'spitze, handgelenk (beidhändig zusätzlich mitte_l/handgelenk_l). Waffe im Griffrahmen der rechten Hand wie ego_nahkampf.glb (griffe stiel_r).',
               skelett='LS-Mensch v2.1 (spieler.glb, UE4/Manny-Knochennamen)', datei='res://assets/animation/ego/' + os.path.basename(OUT),
               clips=alle), open(OUT.replace('.glb', '.json'), 'w'), indent=1, ensure_ascii=False)
print('OK', OUT, sorted(alle))
