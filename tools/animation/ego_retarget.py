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
import os as _os
# Quelle auf Echtmaß bringen (ccransh-Makarov ist 1,21x zu groß: Schlitten 189,5 mm statt 156 mm) und optional gieren
SKAL = float(_os.environ.get('SKAL', '1.0'))
GIER = math.radians(float(_os.environ.get('GIER', '0')))
src_root.scale = (SKAL, SKAL, SKAL)
src_root.rotation_mode = 'XYZ'
NICK = math.radians(float(_os.environ.get('NICK', '0')))   # negativ = Mündung hoch (Lauf waagerecht bei -14,3)
src_root.rotation_euler = (src_root.rotation_euler[0] + NICK, src_root.rotation_euler[1], src_root.rotation_euler[2] + GIER)
bpy.context.view_layer.update()
aug = bpy.data.objects['Augen']
eye = aug.matrix_world.translation.copy()
cam_src = (src.matrix_world @ src.data.bones['Head_Cam'].matrix_local).translation.copy()
T = eye - cam_src
EXTRA = Vector(tuple(float(x) for x in (args[4].split(',') if len(args) > 4 else (0.03, -0.07, -0.05))))  # rechts, vor, oben (m): Waffe tiefer und näher
src_root.location = T + EXTRA  # gesamte Quelle (Waffe, Arme) in die Spielerwelt schieben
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


def finger_dirs(s, Fs):
    sb = src.pose.bones
    out = {}
    for f, chain in FINGERS.items():
        for sn in chain:
            b = sb[sn.format(s=s)]
            out[sn] = (Fs.inverted() @ ((SW @ b.tail) - (SW @ b.head))).normalized()
    return out


def src_frame(s):
    P = PREP['R' if s == 'R' else 'L']
    Hs = (SW @ src.pose.bones[f'Hand_{s}'].matrix).to_3x3()
    return Hs @ P['Hs0i'] @ P['Fs0']


def curl(dl, s):
    """mittlere Krümmung (Grad) der 4 Langfinger: Winkel Grundglied -> Endglied."""
    w = [math.degrees(dl[FINGERS[f][0]].angle(dl[FINGERS[f][2]])) for f in ('index', 'middle', 'ring', 'pinky')]
    return sum(w) / 4


def set_action(suffix):
    a = [x for x in src_actions if x.name.endswith(suffix)][0]
    src.animation_data.action = a
    if a.slots: src.animation_data.action_slot = a.slots[0]
    return a


REF = {}
# Stützhand (hohl) aus „halten“
set_action('MK_Idle'); sc.frame_set(10)
for side in SIDES:
    s = SIDES[side]['s']; REF[('stuetz', side)] = finger_dirs(s, src_frame(s))
# Magazin-Griff linke Hand: erstes Bild in „nachladen_leer“, in dem das Magazin draußen ist und die Hand vor der Kamera
a = set_action('MK_ReloadFull')
for f in range(int(a.frame_range[0]), int(a.frame_range[1])):
    sc.frame_set(f)
    mag = SW @ src.pose.bones['Mag'].head; hl = SW @ src.pose.bones['Hand_L'].head
    body = SW @ src.pose.bones['Body'].head
    if (mag - body).length > 0.08 and (mag - hl).length < 0.12 and (hl - eye).y > 0.2:
        Fs = src_frame('L'); REF[('griff', 'L')] = finger_dirs('L', Fs); REF[('griff_F', 'L')] = Fs.copy()
        print('Magazingriff-Vorlage Bild', f)
        break
src.animation_data.action = None
KRUEMMUNG_MIN = 55.0
import os
DEBUG = bool(os.environ.get('DBG'))
GERADE = 1.0
GELENK_MAX = 12.0   # Grad; darüber wird die ganze Waffe mit beiden Händen verschoben, bis der Unterarm in Linie ist   # 0 = Ellbogen wie Vorlage, 1 = Ellbogen für geraden Unterarm-Hand-Übergang
EXTRA_DUMMY = 0   # darunter gilt die Hand als flach/gespreizt -> zur hohlen Stützhand mischen


def solve_frame():
    """Liefert Welt-3x3 je Zielknochen für den aktuellen Quell-Zustand."""
    W = {}
    sb = src.pose.bones
    info = {}
    for side, d in SIDES.items():
        s, t = d['s'], d['t']; P = PREP[side]
        Hs = (SW @ sb[f'Hand_{s}'].matrix).to_3x3()
        if side == 'R' and GRIFF_R is not None:
            # Schusshand bleibt fest am Griff (Vorlage verrutscht beim Nachladen bis 8 cm / 42°)
            Hs = (body_world() @ GRIFF_R['H']).to_3x3()
        Fs = Hs @ P['Hs0i'] @ P['Fs0']
        ws = SW @ sb[f'Hand_{s}'].head
        vor = (ws - eye).y
        b = min(1.0, max(0.0, (0.12 - vor) / 0.22)); b = b * b * (3 - 2 * b)
        dl = finger_dirs(s, Fs) if not (side == 'R' and GRIFF_R is not None) else dict(GRIFF_R['dl'])
        # flache oder gespreizte Hand -> hohl (Stützhand-Vorlage)
        k = min(1.0, max(0.0, (KRUEMMUNG_MIN - curl(dl, s)) / 25.0))
        if k > 0:
            dl = {n: v.lerp(REF[('stuetz', side)][n], k).normalized() for n, v in dl.items()}
        # Weg zur Gürteltasche: halboffene Greifhand, Finger nach unten
        if b > 0 and ('griff', side) in REF:
            dl = {n: v.lerp(REF[('griff', side)][n], b).normalized() for n, v in dl.items()}
            Fr = REF[('griff_F', side)]
            runter = Vector((0.0, 0.25, -1.0)).normalized()
            Fp = swing(Fr.col[1], runter) @ Fr
            Fs = Fs.to_quaternion().slerp(Fp.to_quaternion(), b).to_matrix()
        info['k_' + side] = k
        hand_R = Fs @ P['Ft0'].inverted() @ P['Ht0']
        km = SW @ sb[KN['middle'].format(s=s)].tail
        ki = SW @ sb[KN['index'].format(s=s)].tail
        pc_s = (ki + km) * 0.5
        if side == 'R' and GRIFF_R is not None:
            pc_s = body_world() @ GRIFF_R['pc']
        wrist = pc_s - Fs @ P['v']
        # Quelle greift hinter die Kamera (Magazintasche ohne Körper) -> zur Gürteltasche vorn an der Hüfte umleiten
        sgn = -1 if t == 'l' else 1
        if b > 0:
            tasche = Vector((sgn * 0.16, eye.y + 0.10, eye.z - 0.62))
            wrist = wrist.lerp(tasche, b)
        info['b_' + side] = b
        push = Vector((0, 0, 0)); wrist0 = wrist.copy()
        for _it in range(8):
            wrist = wrist0 + push
            # Zwei-Knochen-IK
            S = trest(f'upperarm_{t}').translation
            D = wrist - S
            L1, L2 = P['L1'], P['L2']
            dist = min(D.length, (L1 + L2) * 0.999)
            info[side] = D.length / (L1 + L2)
            Dn = D.normalized()
            Ss = SW @ sb[f'UpArm_{s}'].head; Es = SW @ sb[f'Forearm_{s}'].head; Hsp = SW @ sb[f'Forearm_{s}'].tail
            ax = (Hsp - Ss).normalized(); pv = (Es - Ss); pv = (pv - ax * pv.dot(ax))
            # Wunsch-Ellbogen: Unterarm in Verlängerung der Hand (Handgelenk gerade)
            unter0 = (trest(f'hand_{t}').translation - trest(f'lowerarm_{t}').translation).normalized()
            hand_dir = (hand_R @ P['Ht0'].inverted() @ unter0).normalized()   # neutrale Unterarmrichtung zur aktuellen Hand
            E_wunsch = wrist - hand_dir * L2
            pw = E_wunsch - S; pw = pw - Dn * pw.dot(Dn)
            if pw.length > 1e-4:
                pv = pv.normalized().lerp(pw.normalized(), GERADE)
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
            if side == 'L':
                # freie Stützhand (Magazin holen, weg von der Waffe): Handgelenk auf höchstens 15° begrenzen
                frei = max(b, 1.0 if (pc_s - body_world().translation).length > 0.15 else 0.0)
                fore = (Hp - E).normalized(); hd = (hand_R @ P['Ht0'].inverted() @ unter0).normalized()
                wa = math.degrees(fore.angle(hd))
                if frei > 0 and wa > 15:
                    ax_ = hd.cross(fore)
                    if ax_.length > 1e-6:
                        hand_R = Matrix.Rotation(math.radians(wa - 15) * frei, 3, ax_.normalized()) @ hand_R
            W[f'upperarm_{t}'] = up; W[f'lowerarm_{t}'] = lo; W[f'hand_{t}'] = hand_R
            CUR_UL[t] = (S.copy(), E.copy())
            # Finger
            for f, chain in FINGERS.items():
                parent_pose = hand_R; parent_rest = P['Ht0']
                for i, sn in enumerate(chain):
                    tn = f'{f}_0{i+1}_{t}'
                    dloc = dl[sn]
                    Ft = hand_R @ P['Ht0'].inverted() @ P['Ft0']
                    dt = Ft @ dloc
                    r0 = trest(tn).to_3x3()
                    car = parent_pose @ parent_rest.inverted() @ r0
                    R = swing(car.col[1], dt) @ car
                    W[tn] = R
                    parent_pose, parent_rest = R, r0
            info['hand_pos_' + side] = Hp.copy()
            if side == 'R':
                ang = math.degrees((Hp - E).angle(hand_dir))
                Es = S + (wrist - hand_dir * L2 - S).normalized() * L1
                voll = (Es + hand_dir * L2) - wrist
                kk = min(1.0, max(0.0, (ang - GELENK_MAX) / max(ang, 1e-3)))
                info['gelenk_R'] = ang; info['delta_R'] = voll * kk
            if side == 'R' and ZEIGE_ZIEL is not None:
                zeigefinger_an_abzug(W, Hp, hand_R, P)
            if GUN_BVH is not None:
                info['kontakt_' + side] = finger_kontakt(W, Hp, hand_R, P, t)
                if side == 'R' and ZEIGE_ZIEL is not None:
                    zeigefinger_an_abzug(W, Hp, hand_R, P)

            if GUN_BVH is None: break
            tiefe, raus = hand_eindringen(W, Hp, hand_R, P, t)
            info['handpush_' + side] = push.length
            if tiefe <= 0.0004: break
            push = push + raus * (tiefe + 0.001)
    return W, info


from mathutils.bvhtree import BVHTree
GUN = bpy.data.objects['Makarov_base']
GUN_BVH = None
RADIUS = {1: 0.0085, 2: 0.0075, 3: 0.0065}      # Fingerdicke halbe (m), Daumen +1,5 mm
DIRS = [Vector(d).normalized() for d in ((1, 0.013, 0.021), (-0.017, 1, 0.011), (0.012, -0.019, 1), (-1, 0.31, -0.27), (0.29, -1, 0.33), (-0.23, 0.37, -1), (0.57, 0.61, -0.55))]


def build_bvh():
    global GUN_BVH
    dg = bpy.context.evaluated_depsgraph_get()
    ge = GUN.evaluated_get(dg); gm = ge.to_mesh()
    GUN_BVH = BVHTree.FromPolygons([GUN.matrix_world @ v.co for v in gm.vertices], [p.vertices[:] for p in gm.polygons])
    ge.to_mesh_clear()


def innen(p):
    st = 0
    for d in DIRS:
        n = 0; o = p.copy()
        for _ in range(40):
            loc, nor, idx, dist = GUN_BVH.ray_cast(o, d, 1.0)
            if loc is None: break
            n += 1; o = loc + d * 2e-4   # doppelte/aneinanderliegende Flächen nur einmal zählen
        st += n % 2
    return st >= 4


def miss_radien():
    body = bpy.data.objects['spieler_Koerper']
    names = {g.index: g.name for g in body.vertex_groups}
    pts = {}
    for v in body.data.vertices:
        for g in v.groups:
            n = names[g.group]
            if g.weight > 0.6 and any(n.startswith(f) for f in FINGERS):
                pts.setdefault(n, []).append(body.matrix_world @ v.co)
    out = {}
    for n, ps in pts.items():
        b = tgt.data.bones[n]; h = TW @ b.head_local; tl = TW @ b.tail_local; ax = (tl - h)
        ds = sorted(((p - h) - ax.normalized() * (p - h).dot(ax.normalized())).length for p in ps)
        out[n] = min(0.0105, ds[int(len(ds) * 0.5)])
    return out


def skin_proben():
    body = bpy.data.objects['spieler_Koerper']
    names = {g.index: g.name for g in body.vertex_groups}
    out = {}
    for v in body.data.vertices:
        best = max(v.groups, key=lambda g: g.weight, default=None)
        if best is None or best.weight < 0.5: continue
        n = names[best.group]
        if n.startswith(('hand_', 'thumb', 'index', 'middle', 'ring', 'pinky')):
            ws = [(names[g.group], g.weight) for g in v.groups if g.weight > 0.01]
            tot = sum(w for _, w in ws)
            out.setdefault(n, []).append((body.matrix_world @ v.co, [(b, w / tot) for b, w in ws]))
    for n in out:
        ps = out[n]; step = 1 if n.split('_')[1] in ('02', '03') else max(1, len(ps) // 120); out[n] = ps[::step]
    return out


CUR_UL = {}


def side_heads(W, Hp, hand_R, P, t):
    h0 = trest(f'hand_{t}').translation
    H = {f'hand_{t}': Hp}
    if t in CUR_UL: H[f'upperarm_{t}'], H[f'lowerarm_{t}'] = CUR_UL[t]
    for f in FINGERS:
        head = Hp + hand_R @ P['Ht0'].inverted() @ (trest(f'{f}_01_{t}').translation - h0)
        for i in (1, 2, 3):
            n = f'{f}_0{i}_{t}'; H[n] = head
            head = head + W[n].col[1] * tgt.data.bones[n].length
    return H


def proben_welt(n, W, H):
    out = []
    for v, ws in SKIN.get(n, []):
        p = Vector((0, 0, 0))
        for b, w in ws:
            if b in W and b in H:
                r = trest(b); p += (H[b] + W[b] @ r.to_3x3().inverted() @ (v - r.translation)) * w
            else:
                p += v * w
        out.append(p)
    return out


def tiefe_an(q):
    loc, nor, idx, dist = GUN_BVH.find_nearest(q, 0.04)
    if loc is None or dist < 0.0005 or not innen(q): return 0.0, None
    return dist, (loc - q).normalized()


def hand_eindringen(W, Hp, hand_R, P, t):
    """Handfläche und Knöchelbereich: tiefster Punkt in der Waffe und Richtung hinaus."""
    H = side_heads(W, Hp, hand_R, P, t)
    best = (0.0, Vector((0, 0, 0)))
    for n in [f'hand_{t}', f'thumb_01_{t}'] + [f'{f}_01_{t}' for f in FINGERS if f != 'thumb']:
        L = tgt.data.bones[n].length
        for q in proben_welt(n, W, H):
            if n != f'hand_{t}' and (q - H[n]).dot(W[n].col[1]) > 0.35 * L: continue
            d, o = tiefe_an(q)
            if d > best[0]: best = (d, o)
    return best


def finger_kontakt(W, Hp, hand_R, P, t):
    """Finger aus der Waffe drehen: Hautproben jedes Glieds höchstens 1,5 mm in der Waffe."""
    korr = 0
    for f in FINGERS:
        for _ in range(8):
            moved = False
            for i in (1, 2, 3):
                n = f'{f}_0{i}_{t}'
                H = side_heads(W, Hp, hand_R, P, t)
                worst = None
                for q in proben_welt(n, W, H):
                    d, o = tiefe_an(q)
                    if d > 0.0004 and (worst is None or d > worst[0]): worst = (d, q, o)
                if worst:
                    d, q, out = worst
                    j = i
                    # Punkt nahe am Gelenk: über das Elternglied korrigieren
                    if i > 1 and (q - H[n]).length < 0.45 * tgt.data.bones[n].length:
                        j = i - 1
                    arm = q - H[f'{f}_0{j}_{t}']
                    m = out * (d + 0.001)
                    mperp = m - arm.normalized() * m.dot(arm.normalized())
                    if mperp.length > 1e-6 and arm.length > 1e-4:
                        ang = math.atan2(mperp.length, arm.length)
                        rot = Matrix.Rotation(min(ang, 0.4), 3, arm.cross(mperp).normalized())
                        for k in range(j, 4):
                            W[f'{f}_0{k}_{t}'] = rot @ W[f'{f}_0{k}_{t}']
                        moved = True; korr += 1
            if not moved: break
        # Rückfall: Finger schrittweise strecken oder beugen, bis nichts mehr eindringt
        def fdepth():
            H = side_heads(W, Hp, hand_R, P, t)
            return max((tiefe_an(q)[0] for i in (1, 2, 3) for q in proben_welt(f'{f}_0{i}_{t}', W, H)), default=0)
        Ft = hand_R @ P['Ht0'].inverted() @ P['Ft0']; ax = Ft.col[0].normalized()
        d0 = fdepth()
        for _ in range(14):
            if d0 <= 0.0008: break
            best = None
            for j in (1, 2):
                for sg in (1, -1):
                    keep = {k: W[f'{f}_0{k}_{t}'].copy() for k in range(j, 4)}
                    rot = Matrix.Rotation(sg * math.radians(3), 3, ax)
                    for k in range(j, 4): W[f'{f}_0{k}_{t}'] = rot @ W[f'{f}_0{k}_{t}']
                    d = fdepth()
                    if best is None or d < best[0]: best = (d, j, sg)
                    for k, v in keep.items(): W[f'{f}_0{k}_{t}'] = v
            if best[0] >= d0 - 1e-5: break
            d0, j, sg = best
            rot = Matrix.Rotation(sg * math.radians(3), 3, ax)
            for k in range(j, 4): W[f'{f}_0{k}_{t}'] = rot @ W[f'{f}_0{k}_{t}']
            korr += 1
    return korr


def body_world():
    return SW @ src.pose.bones['Body'].matrix


def index_fk(W, Hp, hand_R, P):
    """Welt-Positionen Kopf/Spitze der Zeigefingerglieder."""
    h0 = trest('hand_r').translation
    head = Hp + hand_R @ P['Ht0'].inverted() @ (trest('index_01_r').translation - h0)
    pts = [head]
    for i in (1, 2, 3):
        n = f'index_0{i}_r'
        L = tgt.data.bones[n].length
        pts.append(pts[-1] + W[n].col[1] * L)
    return pts


ZEIGE_ZIEL = None   # Spitze des Zeigefingers im Waffenrahmen (aus „halten“, Bild 10)


def zeigefinger_an_abzug(W, Hp, hand_R, P):
    """CCD nur in der Beugeebene: Zeigefingerspitze auf den Abzugspunkt der Waffe."""
    ziel = body_world() @ ZEIGE_ZIEL
    Ft = hand_R @ P['Ht0'].inverted() @ P['Ft0']
    achse = Ft.col[0].normalized()   # Beugeachse ~ Querachse der Hand
    for _ in range(12):
        for i in (3, 2, 1):
            pts = index_fk(W, Hp, hand_R, P)
            tip = pts[3]; j = pts[i - 1]
            a = (tip - j); b = (ziel - j)
            a = a - achse * a.dot(achse); b = b - achse * b.dot(achse)
            if a.length < 1e-5 or b.length < 1e-5: continue
            ang = a.angle(b)
            if a.cross(b).dot(achse) < 0: ang = -ang
            ang = max(-0.35, min(0.35, ang))
            rot = Matrix.Rotation(ang, 3, achse)
            for k in range(i, 4):
                W[f'index_0{k}_r'] = rot @ W[f'index_0{k}_r']
        if (index_fk(W, Hp, hand_R, P)[3] - ziel).length < 0.002: break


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


bpy.context.view_layer.update()
RADIEN = miss_radien()
SKIN = skin_proben()
print('Fingerdicke (mm)', {k: round(v * 1000, 1) for k, v in RADIEN.items() if k.endswith('_r')})
GRIFF_R = None
set_action('MK_Idle'); sc.frame_set(10)
_bw = body_world()
_ki = SW @ src.pose.bones[KN['index'].format(s='R')].tail; _km = SW @ src.pose.bones[KN['middle'].format(s='R')].tail
_G = dict(H=_bw.inverted() @ (SW @ src.pose.bones['Hand_R'].matrix), pc=_bw.inverted() @ ((_ki + _km) * 0.5),
          dl=finger_dirs('R', src_frame('R')))
_W, _i = solve_frame()   # ohne Kontaktlöser: Abzugspunkt aus der Vorlage
_P = PREP['R']; _H = (_W['hand_r'])
ZEIGE_ZIEL = body_world().inverted() @ index_fk(_W, _i['hand_pos_R'], _H, _P)[3]
GRIFF_R = _G
print('Zeigefinger-Ziel im Waffenrahmen', [round(x, 4) for x in ZEIGE_ZIEL])
src.animation_data.action = None

report = {}
tgt.animation_data_create()
out_actions = []
for a in src_actions:
    if a.name.endswith('DefaultPose'):
        continue   # Ruhe-/T-Pose der Vorlage, nicht im Spiel verwenden
    src.animation_data.action = a
    if a.slots: src.animation_data.action_slot = a.slots[0]
    f0, f1 = int(round(a.frame_range[0])), int(round(a.frame_range[1]))
    na = bpy.data.actions.new(name_of(a))
    na.use_fake_user = True
    tgt.animation_data.action = na
    reach = []; versatz = []; gelenke = []
    prev = {}
    for f in range(f0, f1 + 1):
        sc.frame_set(f)
        # Vorpass ohne Kontakt: Handgelenk rechts messen, Waffe samt Vorlage verschieben
        src_root.location = T + EXTRA
        bpy.context.view_layer.update(); SW = src.matrix_world.copy()
        _bv, GUN_BVH = GUN_BVH, None
        delta = Vector((0, 0, 0))
        for _ in range(3):
            W0, i0 = solve_frame()
            delta = delta + i0.get('delta_R', Vector((0, 0, 0)))
            src_root.location = T + EXTRA + delta
            bpy.context.view_layer.update(); SW = src.matrix_world.copy()
        GUN_BVH = _bv
        versatz.append([round(x, 5) for x in delta])
        build_bvh()
        W, info = solve_frame()
        gelenke.append(info.get('gelenk_R', 0))
        if DEBUG and f == f0 + 5 and 'Idle' in a.name:
            Hd = side_heads(W, info['hand_pos_R'], W['hand_r'], PREP['R'], 'r')
            ps = proben_welt('ring_03_r', W, Hd) + proben_welt('ring_02_r', W, Hd)
            print('DBG tiefe', max(tiefe_an(q)[0] for q in ps), [round(x, 4) for x in ps[0]], SKIN['thumb_02_r'][0][1])
        reach.append(max(v for k, v in info.items() if not k[:2] in ('b_', 'k_') and not k.startswith(('hand_pos', 'kontakt'))))
        apply_world(W)
        for n in ARM_BONES:
            pb = tgt.pose.bones[n]
            q = pb.rotation_quaternion
            if n in prev and prev[n].dot(q) < 0:   # Vorzeichen stetig halten
                pb.rotation_quaternion = -q
            prev[n] = pb.rotation_quaternion.copy()
            pb.keyframe_insert('rotation_quaternion', frame=f)
    out_actions.append(na)
    report[na.name] = dict(bilder=f1 - f0 + 1, sekunden=round((f1 - f0) / FPS, 3), reichweite_max=round(max(reach), 3),
                           handgelenk_r_max=round(max(gelenke), 1), waffen_versatz_je_bild=versatz, start_bild=f0)
    print('CLIP', na.name, report[na.name])

tgt.animation_data.action = None
src.animation_data.action = None
json.dump(dict(fps=FPS, skal=SKAL, gier_grad=math.degrees(GIER), nick_grad=math.degrees(NICK), versatz_kamera=list(T + EXTRA), zeige_ziel=list(ZEIGE_ZIEL), clips=report), open(OUT.replace('.blend', '_bericht.json'), 'w'), indent=1, ensure_ascii=False)
bpy.ops.wm.save_as_mainfile(filepath=OUT)
