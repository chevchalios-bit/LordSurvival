"""Ego-Arm-Clips (ccransh Makarov u. ä.) auf das LS-Mensch-Skelett (spieler.glb) übertragen.

Ablauf je Bild (60 fps):
  1. Quell-Kamera (Head_Cam) wird auf die Augen des Spielers gelegt (nur Verschiebung, beide schauen +Y).
  2. Handgelenk und Handausrichtung: anatomischer Handrahmen (Handgelenk, Knöchel Zeige-/Mittel-/Kleiner Finger)
     der Quelle wird auf den Rahmen der Zielhand übertragen; Handflächenmitte deckt sich.
  3. Arm per Zwei-Knochen-IK, Ellbogenrichtung aus der Quelle, Unterarm-Drehung 50/50 auf Unterarm und Hand.
  4. Finger: Richtung jedes Fingerglieds im Handrahmen aus der Quelle, kleinste Drehung relativ zum Elternknochen.
Aufruf: python ego_retarget.py -- <quelle.glb> <spieler.glb> <ausgabe.blend> <praefix>
"""
import bpy, sys, math, json
from mathutils import Matrix, Vector, Quaternion

args = sys.argv[sys.argv.index('--') + 1:]
SRC, TGT, OUT, PREFIX = args[:4]
FPS = 60

bpy.ops.wm.read_factory_settings(use_empty=True)
sc = bpy.context.scene
sc.render.fps = FPS

bpy.ops.import_scene.gltf(filepath=SRC)
src = bpy.data.objects['Rig']
src_root = bpy.data.objects['Blickrichtung']
src_actions = [a for a in bpy.data.actions if a.name.startswith('Rig|')]
for o in list(bpy.data.objects):
    if o.name == 'Icosphere': bpy.data.objects.remove(o)

before = set(bpy.data.objects)
bpy.ops.import_scene.gltf(filepath=TGT)
tgt = bpy.data.objects['spieler']
for o in set(bpy.data.objects) - before:
    if o.name.startswith('Icosphere'): bpy.data.objects.remove(o)
tgt_actions = [a for a in bpy.data.actions if a not in src_actions and not a.name.startswith('Camera')]
if tgt.animation_data: tgt.animation_data.action = None
for pb in tgt.pose.bones:
    pb.matrix_basis = Matrix()
tgt.rotation_mode = 'XYZ'
tgt.rotation_euler = (0, 0, math.pi)   # Spieler schaut in Blender -Y -> zum Arbeiten nach +Y drehen
bpy.context.view_layer.update()

TW = tgt.matrix_world.copy()
TWi = TW.inverted()


def trest(n):   # Ruhematrix Zielknochen in Welt
    return TW @ tgt.data.bones[n].matrix_local


# Augen in Ruhe: Marker hängt am Kopf
aug = bpy.data.objects['Augen']
eye = aug.matrix_world.translation.copy()
cam_src = (src.matrix_world @ src.data.bones['Head_Cam'].matrix_local).translation.copy()
T = eye - cam_src
src_root.location = T          # gesamte Quelle (Waffe, Arme) in die Spielerwelt schieben
bpy.context.view_layer.update()
SW = src.matrix_world.copy()


def frame3(w, ki, km, kp):
    y = (km - w).normalized()
    x = (ki - kp)
    x = (x - y * x.dot(y)).normalized()
    z = x.cross(y)
    m = Matrix((x, y, z)).transposed()
    return m


SIDES = {
    'R': dict(s='R', t='r'),
    'L': dict(s='L', t='l'),
}
FINGERS = {  # Quelle (ohne Seite) -> Ziel
    'index': ['Bone_{s}.005', 'Bone_{s}.006', 'Bone_{s}.007'],
    'middle': ['Bone_{s}.009', 'Bone_{s}.010', 'Bone_{s}.011'],
    'ring': ['Bone_{s}.013', 'Bone_{s}.014', 'Bone_{s}.015'],
    'pinky': ['Bone_{s}.017', 'Bone_{s}.018', 'Bone_{s}.019'],
    'thumb': ['Bone_{s}.020', 'Bone_{s}.021', 'Bone_{s}.022'],
}
KN = {'index': 'Bone_{s}.004', 'middle': 'Bone_{s}.008', 'pinky': 'Bone_{s}.016'}  # Mittelhand -> Knöchel = tail


def src_rest_pts(s):
    b = src.data.bones
    w = (SW @ b[f'Hand_{s}'].matrix_local).translation
    k = {f: SW @ b[KN[f].format(s=s)].tail_local for f in KN}
    return w, k['index'], k['middle'], k['pinky']


def tgt_rest_pts(t):
    b = tgt.data.bones
    w = TW @ b[f'hand_{t}'].head_local
    return w, TW @ b[f'index_01_{t}'].head_local, TW @ b[f'middle_01_{t}'].head_local, TW @ b[f'pinky_01_{t}'].head_local


PREP = {}
for side, d in SIDES.items():
    s, t = d['s'], d['t']
    sp = src_rest_pts(s); tp = tgt_rest_pts(t)
    Fs0 = frame3(*sp); Ft0 = frame3(*tp)
    Hs0 = (SW @ src.data.bones[f'Hand_{s}'].matrix_local).to_3x3()
    Ht0 = trest(f'hand_{t}').to_3x3()
    pc_t = (tp[1] + tp[2]) * 0.5   # Knöchel Zeige-/Mittelfinger: dort liegt die Waffe an
    v = Ft0.inverted() @ (pc_t - tp[0])        # Handflächenmitte im Handrahmen
    L1 = (tgt.data.bones[f'upperarm_{t}'].head_local - tgt.data.bones[f'lowerarm_{t}'].head_local).length
    L2 = (tgt.data.bones[f'lowerarm_{t}'].head_local - tgt.data.bones[f'hand_{t}'].head_local).length
    PREP[side] = dict(Fs0=Fs0, Ft0=Ft0, Hs0i=Hs0.inverted(), Ht0=Ht0, v=v, L1=L1, L2=L2)

ARM_BONES = []
for t in ('l', 'r'):
    ARM_BONES += [f'upperarm_{t}', f'lowerarm_{t}', f'hand_{t}']
    for f in FINGERS:
        ARM_BONES += [f'{f}_0{i}_{t}' for i in (1, 2, 3)]


def swing(a, b):
    return a.normalized().rotation_difference(b.normalized()).to_matrix()


def twist_angle(R, axis):
    q = R.to_quaternion()
    p = Vector((q.x, q.y, q.z)).dot(axis)
    return 2 * math.atan2(p, q.w)


def solve_frame():
    """Liefert Welt-3x3 je Zielknochen für den aktuellen Quell-Zustand."""
    W = {}
    sb = src.pose.bones
    info = {}
    for side, d in SIDES.items():
        s, t = d['s'], d['t']; P = PREP[side]
        Hs = (SW @ sb[f'Hand_{s}'].matrix).to_3x3()
        Fs = Hs @ P['Hs0i'] @ P['Fs0']
        hand_R = Fs @ P['Ft0'].inverted() @ P['Ht0']
        ws = SW @ sb[f'Hand_{s}'].head
        km = SW @ sb[KN['middle'].format(s=s)].tail
        ki = SW @ sb[KN['index'].format(s=s)].tail
        pc_s = (ki + km) * 0.5
        wrist = pc_s - Fs @ P['v']
        # Quelle greift hinter die Kamera (Magazintasche ohne Körper) -> zur Gürteltasche vorn an der Hüfte umleiten
        vor = (ws - eye).y
        b = min(1.0, max(0.0, (0.12 - vor) / 0.22)); b = b * b * (3 - 2 * b)
        sgn = -1 if t == 'l' else 1
        if b > 0:
            tasche = Vector((sgn * 0.16, eye.y + 0.10, eye.z - 0.62))
            wrist = wrist.lerp(tasche, b)
        info['b_' + side] = b
        # Zwei-Knochen-IK
        S = trest(f'upperarm_{t}').translation
        D = wrist - S
        L1, L2 = P['L1'], P['L2']
        dist = min(D.length, (L1 + L2) * 0.999)
        info[side] = D.length / (L1 + L2)
        Dn = D.normalized()
        Ss = SW @ sb[f'UpArm_{s}'].head; Es = SW @ sb[f'Forearm_{s}'].head; Hsp = SW @ sb[f'Forearm_{s}'].tail
        ax = (Hsp - Ss).normalized(); pv = (Es - Ss); pv = (pv - ax * pv.dot(ax))
        if b > 0:
            pv = pv.lerp(Vector((sgn * 1.0, -0.3, -0.4)), b)
        pv = (pv - Dn * pv.dot(Dn)).normalized()
        a = (L1 * L1 - L2 * L2 + dist * dist) / (2 * dist)
        h = math.sqrt(max(0.0, L1 * L1 - a * a))
        E = S + Dn * a + pv * h
        Hp = S + Dn * dist
        # Oberarm (Elternteil Schlüsselbein bleibt in Ruhe)
        up0 = trest(f'upperarm_{t}').to_3x3()
        up = swing(up0.col[1], E - S) @ up0
        lo_car = up @ up0.inverted() @ trest(f'lowerarm_{t}').to_3x3()
        lo = swing(lo_car.col[1], Hp - E) @ lo_car
        # Unterarmdrehung halb in den Unterarm
        ha_car = lo @ trest(f'lowerarm_{t}').to_3x3().inverted() @ P['Ht0']
        rel = ha_car.inverted() @ hand_R
        axis_l = Vector((0, 1, 0))  # in Hand-lokal ~ Unterarmachse
        ang = twist_angle(lo.inverted() @ hand_R @ P['Ht0'].inverted() @ trest(f'lowerarm_{t}').to_3x3(), Vector((0, 1, 0)))
        lo = lo @ Matrix.Rotation(ang * 0.5, 3, 'Y')
        W[f'upperarm_{t}'] = up; W[f'lowerarm_{t}'] = lo; W[f'hand_{t}'] = hand_R
        # Finger
        for f, chain in FINGERS.items():
            parent_pose = hand_R; parent_rest = P['Ht0']
            for i, sn in enumerate(chain):
                tn = f'{f}_0{i+1}_{t}'
                sbn = sb[sn.format(s=s)]
                dsrc = (SW @ sbn.tail) - (SW @ sbn.head)
                dloc = Fs.inverted() @ dsrc
                Ft = hand_R @ P['Ht0'].inverted() @ P['Ft0']
                dt = Ft @ dloc
                r0 = trest(tn).to_3x3()
                car = parent_pose @ parent_rest.inverted() @ r0
                R = swing(car.col[1], dt) @ car
                W[tn] = R
                parent_pose, parent_rest = R, r0
    return W, info


def apply_world(W):
    """Welt-Drehungen -> matrix_basis (nur Drehung) der Zielknochen."""
    TW3i = TWi.to_3x3()
    for n in ARM_BONES:
        b = tgt.data.bones[n]
        rest = b.matrix_local.to_3x3()
        want = TW3i @ W[n]
        if b.parent.name in W:
            pp = TW3i @ W[b.parent.name]
        else:
            pp = b.parent.matrix_local.to_3x3()
        prest = b.parent.matrix_local.to_3x3()
        basis = rest.inverted() @ prest @ pp.inverted() @ want
        pb = tgt.pose.bones[n]
        pb.rotation_mode = 'QUATERNION'
        pb.rotation_quaternion = basis.to_quaternion().normalized()


def name_of(a):
    n = a.name.split('|')[-1]
    m = {'DefaultPose': 'grundpose', 'MK_Idle': 'halten', 'MK_ReloadFast': 'nachladen_schnell',
         'MK_ReloadFull': 'nachladen_leer', 'MK_Shot': 'schuss', 'MK_walk': 'gehen'}
    return f'{PREFIX}_{m.get(n, n.lower())}'


report = {}
tgt.animation_data_create()
out_actions = []
for a in src_actions:
    src.animation_data.action = a
    if a.slots: src.animation_data.action_slot = a.slots[0]
    f0, f1 = int(round(a.frame_range[0])), int(round(a.frame_range[1]))
    na = bpy.data.actions.new(name_of(a))
    na.use_fake_user = True
    tgt.animation_data.action = na
    reach = []
    prev = {}
    for f in range(f0, f1 + 1):
        sc.frame_set(f)
        W, info = solve_frame()
        reach.append(max(v for k, v in info.items() if not k.startswith('b_')))
        apply_world(W)
        for n in ARM_BONES:
            pb = tgt.pose.bones[n]
            q = pb.rotation_quaternion
            if n in prev and prev[n].dot(q) < 0:   # Vorzeichen stetig halten
                pb.rotation_quaternion = -q
            prev[n] = pb.rotation_quaternion.copy()
            pb.keyframe_insert('rotation_quaternion', frame=f)
    out_actions.append(na)
    report[na.name] = dict(bilder=f1 - f0 + 1, sekunden=round((f1 - f0) / FPS, 3), reichweite_max=round(max(reach), 3))
    print('CLIP', na.name, report[na.name])

tgt.animation_data.action = None
src.animation_data.action = None
json.dump(dict(fps=FPS, versatz_kamera=list(T), clips=report), open(OUT.replace('.blend', '_bericht.json'), 'w'), indent=1, ensure_ascii=False)
bpy.ops.wm.save_as_mainfile(filepath=OUT)
