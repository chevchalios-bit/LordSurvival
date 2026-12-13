"""Beidhänder nach Lords Zielbild (feueraxt_beidhaendig_ich): Faust an Faust am unteren Stielende, Knöchel zur Kamera,
Stiel steil, Unterarme von unten. Eigene Schlüsselposen (kein 7DtD), Arme per IK, Fäuste = R2h (Finger fest).
blender -b --python zielgriff.py -- <quelle.blend> <aus.blend> <praefix> <mitte_r x,y,z> <aus_json>
"""
import bpy, sys, math, json, os
from mathutils import Vector, Matrix, Quaternion
a = sys.argv[sys.argv.index('--') + 1:]
SRC, OUT, PR, MIr, AJ = a[0], a[1], a[2], Vector([float(x) for x in a[3].split(',')]), a[4]
AXr = Vector((0.6919, 0.191, 0.69628)).normalized()
MIl = Vector((-MIr.x, MIr.y, MIr.z)); AXl = Vector((-AXr.x, AXr.y, AXr.z)).normalized()
NPALM = Vector((-0.67735, 0.50558, 0.5344))
BV = Vector((0, 0.039, -0.161)); ABST = float(os.environ.get('ABST', '0.095'))
WR, WS = float(os.environ.get('WR', '25')), float(os.environ.get('WS', '45'))
TW = float(os.environ.get('TW', '1.0'))
HKMAX = float(os.environ.get('HKMAX', '0.15')); ELW = float(os.environ.get('ELW', '0')); ELY = float(os.environ.get('ELY', '-0.3'))
bpy.ops.wm.open_mainfile(filepath=SRC)
sc = bpy.context.scene; sc.render.fps = 60
arm = [o for o in bpy.data.objects if o.type == 'ARMATURE'][0]; ad = arm.animation_data; P = arm.pose.bones
def upd(): bpy.context.view_layer.update()
def wm(n): return arm.matrix_world @ P[n].matrix
def wp(n): return arm.matrix_world @ P[n].head
ad.action = bpy.data.actions[PR + '_ruhe']; sc.frame_set(0); upd()
sgn = -1 if wp('hand_r').x < 0 else 1
def g2b(g): return Vector((sgn * g[0], g[2], g[1]))
def b2g(v): return Vector((sgn * v.x, v.z, v.y))
bj = json.load(open(os.environ['BAHN0']))[PR + '_ruhe']['bahn'][0]
auge = wp('hand_r') - g2b(Vector(bj['handgelenk']) - BV)
def T(g): return auge + g2b(Vector(g) - BV)          # echter Kameraraum -> Blender-Welt
KIPP = math.radians(float(os.environ.get('KIPP', '0')))
RX = Matrix.Rotation(KIPP, 3, 'X')
def G(v): return [round(x, 5) for x in (RX @ (b2g(v - auge) + BV))]
FINGB = [f'{f}_0{k}_{s}' for f in ('thumb', 'index', 'middle', 'ring', 'pinky') for k in (1, 2, 3) for s in 'rl']
fing = {n: P[n].matrix_basis.copy() for n in FINGB}
ARMB = [f'{b}_{s}' for b in ('clavicle', 'upperarm', 'lowerarm', 'hand') for s in 'rl']
ruhe = {n: P[n].matrix_basis.copy() for n in ARMB}
ad.action = None
for n in ARMB: P[n].matrix_basis = ruhe[n]
for n in FINGB: P[n].matrix_basis = fing[n]
upd()
zi = bpy.data.objects.new('ziel', None); sc.collection.objects.link(zi)
po = bpy.data.objects.new('pol', None); sc.collection.objects.link(po)
def norm(v): v = Vector(v); return v.normalized()
# Schlüsselposen: (t s, Griffmitte rechts (echter Kameraraum), Stielrichtung zum Kopf)
RUHE = (tuple(float(x) for x in os.environ.get('RC', '0.03,-0.20,-0.50').split(',')), tuple(float(x) for x in os.environ.get('RA', '0.45,0.85,-0.27').split(',')))
KEYS = {
 'ruhe': (2.0, [(0.0, *RUHE), (2.0, *RUHE)], None),
 'schlag': (1.333, [(0.0, *RUHE), (0.18, (0.10, 0.00, -0.40), (0.35, 0.80, 0.48)), (0.40, (0.12, 0.12, -0.25), (0.25, 0.45, 0.86)),
                    (0.55, (0.06, 0.10, -0.45), (0.12, 0.95, -0.28)), (0.667, (0.02, -0.11, -0.57), (0.05, 0.55, -0.83)),
                    (0.80, (0.01, -0.22, -0.52), (0.08, 0.10, -0.99)), (1.10, (0.03, -0.17, -0.50), (0.30, 0.65, -0.70)), (1.333, *RUHE)], 40),
 'schwer': (1.667, [(0.0, *RUHE), (0.25, (0.11, 0.02, -0.38), (0.38, 0.78, 0.50)), (0.60, (0.13, 0.15, -0.22), (0.27, 0.40, 0.88)),
                    (0.74, (0.06, 0.11, -0.45), (0.12, 0.95, -0.28)), (0.833, (0.01, -0.12, -0.59), (0.04, 0.52, -0.85)),
                    (0.98, (0.00, -0.24, -0.52), (0.06, 0.05, -0.99)), (1.35, (0.03, -0.17, -0.50), (0.30, 0.65, -0.70)), (1.667, *RUHE)], 50),
 'ziehen': (0.4, [(0.0, (0.22, -0.42, -0.22), (0.30, 0.55, -0.78)), (0.4, *RUHE)], None),
 'wegstecken': (0.3, [(0.0, *RUHE), (0.3, (0.22, -0.42, -0.22), (0.30, 0.55, -0.78))], None),
}
def lage(keys, t):
    for k in range(len(keys) - 1):
        t0, c0, a0 = keys[k]; t1, c1, a1 = keys[k + 1]
        if t0 <= t <= t1:
            u = (t - t0) / max(1e-6, t1 - t0); u = u * u * (3 - 2 * u)
            # Catmull-Rom-artige Glättung über Nachbarn für die Mitte
            c = Vector(c0).lerp(Vector(c1), u)
            q = norm(a0).rotation_difference(norm(a1)); a_ = Quaternion().slerp(q, u).to_matrix() @ norm(a0)
            return c, a_.normalized()
    return Vector(keys[-1][1]), norm(keys[-1][2])
def bend(s):
    u_ = (wp('hand_' + s) - wp('lowerarm_' + s)).normalized(); m_ = (wp('middle_01_' + s) - wp('hand_' + s)).normalized()
    return math.degrees(u_.angle(m_))
def hk(s):
    H = wm('hand_' + s); n = NPALM if s == 'r' else Vector((-NPALM.x, NPALM.y, NPALM.z))
    return (H.to_3x3() @ n).normalized().dot((auge - H.translation).normalized())
WUE = float(os.environ.get('WUE', '20')); RKW = float(os.environ.get('RKW', '0.5')); EPREV = {}; HKA = [0.0]; EKW = float(os.environ.get('EKW', '300')); HKS = float(os.environ.get('HKMAX_S', os.environ.get('HKMAX', '0.15')))
VW = float(os.environ.get('VW', '0')); EXW = float(os.environ.get('EXW', '0')); EXM = float(os.environ.get('EXM_R', '0.15'))
def sicht(s):
    pen = 0.0
    for p in (wp('lowerarm_' + s), (wp('lowerarm_' + s) + wp('upperarm_' + s)) / 2):
        c = b2g(p - auge) + BV
        if c.z < -0.03:
            ny = c.y / (-c.z * 0.8391); nx = c.x / (-c.z * 0.8391 * 16 / 9)
            if abs(nx) < 1.1: pen += max(0.0, ny + 1.0)
        elif c.z < 0.15 and c.y > -0.25: pen += 1.0
    return pen
def loese(s, C, A, roll0, wmax):
    MI, AX = (MIr, AXr) if s == 'r' else (MIl, AXl)
    R0 = AX.rotation_difference(A).to_matrix()
    ik = P['lowerarm_' + s].constraints.new('IK'); ik.target = zi; ik.chain_count = 2; ik.pole_target = po; ik.pole_angle = math.radians(-90)
    cr = P['hand_' + s].constraints.new('COPY_ROTATION'); cr.target = zi
    best = None
    rng = range(0, 360, 6) if roll0 is None else range(roll0 - 60, roll0 + 61, 3)
    for k in rng:
        R = Quaternion(A, math.radians(k)).to_matrix() @ R0; W = C - R @ MI
        Ei = W - R.col[1].normalized() * P['lowerarm_' + s].length; Sv = wp('upperarm_' + s)
        pole_k = []
        pe = os.environ.get('POLU_' + s.upper()) or os.environ.get('POLU')
        if pe:
            for grp in pe.split(';'):
                pu = [float(x) for x in grp.split(',')]; pole_k.append(W + g2b(Vector(((1 if s == 'r' else -1) * pu[0], pu[1], pu[2]))))
        if not pe or os.environ.get('POLD'): pole_k.append(Ei + (Ei - (Sv + W) / 2).normalized() * 0.3)
        for pl_ in pole_k:
            po.location = pl_
            zi.matrix_world = Matrix.Translation(W) @ R.to_4x4(); upd()
            luecke = (wp('hand_' + s) - W).length
            b = bend(s); h = hk(s); eg = b2g(wp('lowerarm_' + s) - auge) + BV; ey = eg.y; exs = eg.x * (1 if s == 'r' else -1)
            c = WUE * max(0, b - wmax) + 0.3 * b + 200 * max(0, h + HKA[0]) + 3000 * luecke + ELW * max(0, ey - ELY) + VW * sicht(s) + (EXW if s == 'r' else 0) * max(0, EXM - exs) + (RKW * abs(k - roll0) if roll0 is not None else 0) + (EKW * (wp('lowerarm_' + s) - EPREV[s]).length if s in EPREV else 0)
            if os.environ.get('DBG') == s and roll0 is None: print('DBG', k, [round(x, 2) for x in pl_ - W], round(c), round(b), round(h, 2), round(luecke * 1000), [round(x, 2) for x in eg])
            if best is None or c < best[0]: best = (c, k, R, W, po.location.copy(), b, h, luecke)
    _, k, R, W, pl, b, h, lu = best
    zi.matrix_world = Matrix.Translation(W) @ R.to_4x4(); po.location = pl; upd()
    vis = {n: arm.convert_space(pose_bone=P[n], matrix=P[n].matrix, from_space='POSE', to_space='LOCAL') for n in ('upperarm_' + s, 'lowerarm_' + s, 'hand_' + s)}
    P['lowerarm_' + s].constraints.remove(ik); P['hand_' + s].constraints.remove(cr)
    for n, m in vis.items(): P[n].matrix_basis = m
    upd()
    hb, lb = P['hand_' + s], P['lowerarm_' + s]
    tw = hb.matrix_basis.to_quaternion().to_swing_twist('Y')[1]; tw = (tw + math.pi) % (2 * math.pi) - math.pi
    if TW > 0 and abs(tw) > 1e-4:
        Hw = arm.matrix_world @ hb.matrix
        lb.matrix_basis = lb.matrix_basis @ Quaternion((0, 1, 0), tw * TW).to_matrix().to_4x4(); upd()
        hb.matrix = arm.matrix_world.inverted() @ Hw; upd()
    EPREV[s] = wp('lowerarm_' + s).copy()
    return k, dict(ellbogen=G(wp('lowerarm_' + s)), sicht=round(sicht(s), 2), handgelenk_grad=round(bend(s), 1), hk=round(hk(s), 2), luecke_mm=round(lu * 1000, 1), rolle=k)
out = {}; POSEN = {}; NEND = int(os.environ.get('NEND', '12'))
for art, (dauer, keys, tb) in KEYS.items():
    name = f'{PR}_{art}'
    if art not in os.environ.get('NUR', art): continue
    if name in bpy.data.actions: bpy.data.actions.remove(bpy.data.actions[name])
    act = bpy.data.actions.new(name)
    act.use_fake_user = True
    nb = 1 if os.environ.get('NB1') else int(round(dauer * 60)) + 1; bahn = []; mess = []; rl = {'r': None, 'l': None}
    posen = []
    if art == 'wegstecken' and 'ziehen' in POSEN:
        zp, zb, zm = POSEN['ziehen']; nz = len(zp) - 1
        for i in range(nb):
            j = int(round(nz * (1 - i / (nb - 1))))
            ad.action = act
            for n in ARMB + FINGB:
                P[n].rotation_mode = 'QUATERNION'; P[n].rotation_quaternion = zp[j][n]; P[n].keyframe_insert('rotation_quaternion', frame=i)
            ad.action = None
            bahn.append(zb[j]); mess.append(dict(zm[j], bild=i))
        nb = -1
    rev = art == 'ziehen'
    for ii in range(max(nb, 0)):
        i = nb - 1 - ii if rev else ii
        t = i / 60.0; Cg, Ag = lage(keys, t)
        C = T(Cg); A = g2b(Ag).normalized()
        for n in ARMB: P[n].matrix_basis = ruhe[n]
        for n in FINGB: P[n].matrix_basis = fing[n]
        upd()
        wmax = WR if art == 'ruhe' else WS
        dR = min(1.0, (Vector(Cg) - Vector(RUHE[0])).length / 0.08 + norm(Ag).angle(norm(RUHE[1])) / 0.35)
        if art in ('schlag', 'schwer', 'ziehen'): wmax = WR + (WS - WR) * dR
        HKA[0] = HKMAX if art in ('ruhe', 'ziehen', 'wegstecken') else HKMAX + (HKS - HKMAX) * dR
        if ii == 0: EPREV.clear()
        rl['r'], mr = loese('r', C, A, rl['r'], wmax)
        Cl = C - A * ABST
        rl['l'], ml = loese('l', Cl, A, rl['l'], wmax)
        pq = {n: P[n].matrix_basis.to_quaternion() for n in ARMB + FINGB}
        if art == 'ruhe' and posen: pq = posen[0]
        ne = NEND if art != 'ziehen' else 12
        w = 0.0
        if art in ('schlag', 'schwer') and 'ruhe' in POSEN and i > nb - 1 - ne: w = (i - (nb - 1 - ne)) / ne
        if w > 0:
            w = w * w * (3 - 2 * w); r0 = POSEN['ruhe'][0][0]
            pq = {n: (pq[n] if pq[n].dot(r0[n]) >= 0 else -pq[n]).slerp(r0[n], w) for n in pq}
        posen.append(pq)
        ad.action = act
        for n in ARMB + FINGB:
            P[n].rotation_mode = 'QUATERNION'; P[n].rotation_quaternion = pq[n]; P[n].keyframe_insert('rotation_quaternion', frame=i)
        ad.action = None
        for n in pq: P[n].matrix_basis = pq[n].to_matrix().to_4x4()
        upd()
        # Lage der linken Faust zum Stiel nach der Endpose, im Rahmen der rechten Hand (so legt das Spiel die Arme)
        Hr = wm('hand_r'); Rr = Hr.to_3x3().normalized(); Cr_ = Hr.translation + Rr @ MIr
        Al_ = (Rr @ AXr).normalized(); Hl = wm('hand_l'); Cl_ = Hl.translation + Hl.to_3x3().normalized() @ MIl
        d_ = Cl_ - Cr_; quer = (d_ - Al_ * d_.dot(Al_)).length
        if art == 'ruhe' and i > 0: mr, ml = mess[0]['r'], mess[0]['l']
        elif w > 0:
            mr = dict(mr, handgelenk_grad=round(bend('r'), 1), hk=round(hk('r'), 2)); ml = dict(ml, handgelenk_grad=round(bend('l'), 1), hk=round(hk('l'), 2))
        mess.append(dict(bild=i, r=mr, l=ml, l_quer_mm=round(quer * 1000, 1)))
        bahn.append(dict(mitte=G(C), achse=[round(x, 5) for x in (RX @ b2g(A))], spitze=G(C + A * 0.35), handgelenk=G(wp('hand_r')),
                         handgelenk_l=G(wp('hand_l')), mitte_l=G(Cl)))
    if art == 'ziehen': posen.reverse(); bahn.reverse(); mess.reverse()
    nb = len(bahn); POSEN[art] = (posen, bahn, mess)
    sp = [0.0] + [round((Vector(bahn[i]['spitze']) - Vector(bahn[i - 1]['spitze'])).length * 60, 2) for i in range(1, nb)]
    out[name] = dict(dauer=dauer, treffer_bild=tb, bahn=bahn, spitze_m_s=sp, mess=mess)
    print('ZIEL', name, nb, 'Bilder; Handgelenk r max', max(m['r']['handgelenk_grad'] for m in mess), 'l max', max(m['l']['handgelenk_grad'] for m in mess),
          'hk r', min(m['r']['hk'] for m in mess), max(m['r']['hk'] for m in mess), 'hk l', min(m['l']['hk'] for m in mess), max(m['l']['hk'] for m in mess),
          'E0', mess[0]['r']['ellbogen'], mess[0]['l']['ellbogen'], mess[0]['r']['sicht'], mess[0]['l']['sicht'], 'S', G(wp('upperarm_r')), G(wp('upperarm_l')), 'luecke max', max(max(m['r']['luecke_mm'], m['l']['luecke_mm']) for m in mess))
json.dump(out, open(AJ, 'w'))
bpy.ops.wm.save_as_mainfile(filepath=OUT)
