"""Posen-Schnappschüsse der Ego-Clips als glb für die Godot-Vorschau (QS A: Bilder im Spiel rendern).
Ausgabe: <ordner>/<clip>_<bild>.glb + ansichten.json (Kamerapunkte in Godot-Koordinaten).
python vorschau.py -- <datei.blend> <ausgabeordner> <clip:bild,bild;clip:bild> [engine]
Ansichten: ego (Spielkamera, 80° vertikal), rechts (Nahaufnahme rechte Hand von außen), links (von innen-unten), seite (ganzer Oberkörper)."""
import bpy, sys, math, os, json
ANS = {}
from mathutils import Vector

a = sys.argv[sys.argv.index('--') + 1:]
BL, OUTD, SPEC = a[:3]
ENGINE = a[3] if len(a) > 3 else 'CYCLES'
VIEWS = a[4].split(',') if len(a) > 4 else ['ego', 'rechts', 'links', 'unten', 'seite']
os.makedirs(OUTD, exist_ok=True)
bpy.ops.wm.open_mainfile(filepath=BL)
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
for o in bpy.data.objects:
    if o.name in (('spieler_Koerper',) if os.environ.get('QUELLE') else ('mesh',)) + ('spieler_Kopf', 'spieler_LOD1'):
        o.hide_render = True
# Waffe grau-metallisch
gm = bpy.data.materials.new('waffe_vorschau'); gm.use_nodes = True
bs = gm.node_tree.nodes['Principled BSDF']
bs.inputs['Base Color'].default_value = (0.05, 0.05, 0.055, 1); bs.inputs['Metallic'].default_value = 0.8; bs.inputs['Roughness'].default_value = 0.4
g = bpy.data.objects['Makarov_base']
for i in range(len(g.material_slots)): g.material_slots[i].material = gm
# Grundwaffe ohne Anbauteile (Schalldämpfer, Visier = Materialplatz 1): Flächen nur in dieser Sitzung löschen
import bmesh
_bm = bmesh.new(); _bm.from_mesh(g.data)
bmesh.ops.delete(_bm, geom=[f for f in _bm.faces if f.material_index == 1], context='FACES')
_bm.to_mesh(g.data); _bm.free()

sc.render.engine = ENGINE
if ENGINE == 'CYCLES':
    sc.cycles.samples = 24; sc.cycles.use_denoising = True; sc.cycles.device = 'CPU'
sc.render.resolution_x = 960; sc.render.resolution_y = 540
sc.render.image_settings.file_format = 'JPEG'
w = bpy.data.worlds.new('w'); sc.world = w; w.use_nodes = True
w.node_tree.nodes['Background'].inputs[0].default_value = (0.42, 0.45, 0.5, 1)
w.node_tree.nodes['Background'].inputs[1].default_value = 0.6
sun = bpy.data.objects.new('sonne', bpy.data.lights.new('sonne', 'SUN'))
sun.data.energy = 3.5; sun.rotation_euler = (math.radians(50), math.radians(-20), math.radians(30)); sc.collection.objects.link(sun)

eye = bpy.data.objects['Augen'].matrix_world.translation.copy()
cam = bpy.data.objects.new('kamera', bpy.data.cameras.new('kamera')); sc.collection.objects.link(cam); sc.camera = cam


def look(pos, target, lens=None, fov=None):
    cam.location = pos
    d = (Vector(target) - Vector(pos))
    cam.rotation_euler = d.to_track_quat('-Z', 'Y').to_euler()
    if fov:
        cam.data.sensor_fit = 'VERTICAL'; cam.data.angle = math.radians(fov)
    else:
        cam.data.sensor_fit = 'AUTO'; cam.data.lens = lens
    cam.data.clip_start = 0.02


def frame4(w, ki, km, kp):
    from mathutils import Matrix
    y = (km - w).normalized(); x = (ki - kp); x = (x - y * x.dot(y)).normalized(); z = x.cross(y)
    m = Matrix((x, y, z)).transposed().to_4x4(); m.translation = (ki + km) * 0.5
    return m


def src_hand_l():
    P = lambda n, tail=True: src.matrix_world @ (src.pose.bones[n].tail if tail else src.pose.bones[n].head)
    return frame4(P('Hand_L', False), P('Bone_L.004'), P('Bone_L.008'), P('Bone_L.016'))


def tgt_hand_l():
    P = lambda n: tgt.matrix_world @ tgt.pose.bones[n].head
    return frame4(P('hand_l'), P('index_01_l'), P('middle_01_l'), P('pinky_01_l'))


MAG0 = {}


def magazin_an_hand():
    """Magazin folgt der Zielhand, sobald es aus der Waffe ist (Spiel: Marker Hand_L_Magazin)."""
    mb = src.pose.bones['Mag']; body = src.pose.bones['Body']
    rel_body = body.matrix.inverted() @ mb.matrix
    if 'r' not in MAG0:
        return
    if (rel_body.translation - MAG0['r']).length < 0.01:
        return
    mw = src.matrix_world @ mb.matrix
    if (mw.translation - src_hand_l().translation).length > 0.15:
        return   # Magazin fällt frei (ausgeworfen), nicht in der Hand
    neu = tgt_hand_l() @ src_hand_l().inverted() @ mw
    mb.matrix = src.matrix_world.inverted() @ neu
    bpy.context.view_layer.update()


def hand(n):
    return tgt.matrix_world @ tgt.pose.bones[n].head


for part in SPEC.split(';'):
    clip, frames = part.split(':')
    act = bpy.data.actions[clip]
    tgt.animation_data.action = act
    sa = [x for x in bpy.data.actions if x.name.startswith('Rig|')]
    key = {'grundpose': 'DefaultPose', 'halten': 'MK_Idle', 'nachladen_schnell': 'MK_ReloadFast', 'nachladen_leer': 'MK_ReloadFull', 'schuss': 'MK_Shot', 'gehen': 'MK_walk'}[clip.split('_', 2)[2]]
    s = [x for x in sa if x.name.endswith(key)][0]
    src.animation_data.action = s
    if s.slots: src.animation_data.action_slot = s.slots[0]
    s0 = int(round(s.frame_range[0]))
    sc.frame_set(s0); MAG0['r'] = (src.pose.bones['Body'].matrix.inverted() @ src.pose.bones['Mag'].matrix).translation.copy()
    for fr in frames.split(','):
        fr = int(fr)
        setze_bild(clip, s0 + fr)  # Quelle läuft ab s0, Ziel ab 0 -> Ziel um s0 verschoben abfragen
        tgt.animation_data.action_extrapolation = 'HOLD'
        # Ziel-Clip beginnt bei 0: NLA-freie Lösung -> Aktion verschieben
        bpy.context.view_layer.update()
        magazin_an_hand()
        hr, hl = hand('hand_r'), hand('hand_l')
        mid = (hr + hl) * 0.5
        def g(v): return [round(v.x, 4), round(v.z, 4), round(-v.y, 4)]   # Blender Z-oben -> Godot Y-oben
        name = f'{clip}_{fr:03d}'
        ANS[name] = dict(auge=g(eye), hand_r=g(hr), hand_l=g(hl), mitte=g(mid))
        bpy.ops.object.select_all(action='DESELECT')
        for o in bpy.data.objects:
            if o.type == 'MESH' and not o.hide_render and o.visible_get():
                o.select_set(True)
        bpy.ops.export_scene.gltf(filepath=os.path.join(OUTD, name + '.glb'), use_selection=True, export_apply=True,
                                  export_skins=False, export_animations=False, export_current_frame=True, export_morph=False, export_yup=True)
        # Seitenansicht mit Kopf (Ich-Sicht ohne Kopf, wie im Spiel)
        kopf = bpy.data.objects['spieler_Kopf']; kopf.hide_render = False; kopf.select_set(True)
        bpy.ops.export_scene.gltf(filepath=os.path.join(OUTD, name + '_kopf.glb'), use_selection=True, export_apply=True,
                                  export_skins=False, export_animations=False, export_current_frame=True, export_morph=False, export_yup=True)
        kopf.hide_render = True
        au = g(eye)
        def a3(p, d): return [round(p[i] + d[i], 4) for i in range(3)]
        H_r, H_l, Mi = g(hr), g(hl), g(mid)
        ANS[name] = dict(kameras=[('ich', au, a3(au, [0, -0.05, -1]))])
        ANS[name + '_kopf'] = dict(kameras=[
            ('rechts', a3(H_r, [0.22, 0.03, -0.03]), a3(H_r, [0, 0.02, -0.06])), ('links', a3(H_l, [-0.22, 0.02, -0.04]), a3(H_l, [0, 0.02, -0.06])),
            ('unten', a3(Mi, [0.03, -0.22, -0.07]), a3(Mi, [0, 0, -0.05])), ('oben', a3(H_r, [0.02, 0.22, 0.06]), a3(H_r, [0, 0, -0.05])),
            ('profil_rechts', [au[0] + 1.1, au[1] - 0.15, au[2] - 0.25], [au[0], au[1] - 0.25, au[2] - 0.25]),
                                            ('profil_links', [au[0] - 1.1, au[1] - 0.15, au[2] - 0.25], [au[0], au[1] - 0.25, au[2] - 0.25])])
        print('GLB', name)
json.dump(ANS, open(os.path.join(OUTD, 'ansichten.json'), 'w'), indent=1)
