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
# Gerechnet (gekennzeichnet): Treffermarke früher, wenn der schnellste Punkt der Quelle für Spielgegner zu tief liegt
TREFFER_GESETZT = {'ego_schwung_beidhaendig': (40, 'Quelle trifft Holz am Boden (Griff 35° unter Blick, außerhalb 27,5° halbem Bildwinkel). '
                   'Marke auf Bild 40 gesetzt: Griff 15° unter Blick (mit vm_versatz 0/+0,14/-0,04), Auge-Griff 0,52 m, Spitze 11,7 m/s, Axtkopf 0,35 m weiter vorn auf Brust-/Kopfhöhe.')}
for bl in BLS:
    for j in glob.glob(bl.replace('.blend', '_*.json')):
        J = json.load(open(j))
        if J['clip'] in TREFFER_GESETZT:
            nb, grund = TREFFER_GESETZT[J['clip']]
            J['treffer_quelle_s'] = J['treffer_s']; J['treffer_bild'] = nb; J['treffer_s'] = round(nb / J['fps'], 3)
            J['treffer_gerechnet'] = grund
        v = J['spitze_m_s']; fps = J['fps']; tb = J['treffer_bild']; n = len(v)
        an = next((i for i in range(1, n) if v[i] > 0.5), 0)
        dz = next((i for i in range(tb + 1, n) if v[i] < 0.3 * max(v)), n - 1)
        ende = max((i for i in range(n) if v[i] > 0.5), default=n - 1)
        J['phasen_s'] = dict(ruhe=0.0, ausholen_beginn=round(an / fps, 3), treffer=J['treffer_s'], durchziehen_ende=round(dz / fps, 3),
                             ruecklauf_ende=round(min(ende + 1, n - 1) / fps, 3), clip_ende=J['dauer_s'])
        beide = 'mitte_l' in J['bahn'][0]
        J['ueberblendung_s'] = dict(ein=0.08, aus=0.12, hinweis='Vorschlag: in den Clip ab Ruhepose des WeaponRig 0,08 s überblenden, am Ende 0,12 s zurück')
        J['griff_ik'] = dict(r=[0.0, J['dauer_s']], l=[0.0, J['dauer_s']] if beide else None,
                             hinweis='Griff-IK hält nur den Stiel in der Hand (Finger/Griffrahmen), Arme laufen 1:1 aus dem Clip; links nur beim Beidhänder')
        alle[J['clip']] = J
json.dump(dict(_info='Ego-Schwungclips Nahkampf auf LS-Mensch v2.1, 60 fps. Je Clip: dauer_s, treffer_s (Spitze am schnellsten), '
                     'bahn je Bild im Godot-Kameraraum (x rechts, y oben, -z vorn, Ursprung Auge): mitte/achse = Stielrahmen der rechten Hand, '
                     'spitze, handgelenk (beidhändig zusätzlich mitte_l/handgelenk_l). Waffe im Griffrahmen der rechten Hand wie ego_nahkampf.glb (griffe stiel_r).',
               skelett='LS-Mensch v2.1 (spieler.glb, UE4/Manny-Knochennamen)', datei='res://assets/animation/ego/' + os.path.basename(OUT),
               clips=alle), open(OUT.replace('.glb', '.json'), 'w'), indent=1, ensure_ascii=False)
print('OK', OUT, sorted(alle))
