"""Vorschaubilder der Ego-Clips rendern.
python vorschau.py -- <datei.blend> <ausgabeordner> <clip:bild,bild;clip:bild> [engine]
Ansichten: ego (Spielkamera, 80° vertikal), rechts (Nahaufnahme rechte Hand von außen), links (von innen-unten), seite (ganzer Oberkörper)."""
import bpy, sys, math, os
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
        for v in VIEWS:
            if v == 'ego':
                look(eye, eye + Vector((0, 1, -0.05)), fov=80)
            elif v == 'rechts':
                look(hr + Vector((0.45, 0.05, 0.06)), hr + Vector((0, 0.06, 0.02)), lens=50)
            elif v == 'links':
                look(hl + Vector((-0.45, 0.08, 0.04)), hl + Vector((0, 0.06, 0.02)), lens=50)
            elif v == 'unten':
                look(mid + Vector((0.05, 0.12, -0.45)), mid + Vector((0, 0.05, 0)), lens=45)
            elif v == 'seite':
                look(eye + Vector((1.3, 0.25, -0.15)), eye + Vector((0, 0.2, -0.25)), lens=35)
            sc.render.filepath = os.path.join(OUTD, f'{clip}_{fr:03d}_{v}.jpg')
            bpy.ops.render.render(write_still=True)
            print('BILD', sc.render.filepath)
