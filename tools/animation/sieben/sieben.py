"""7DtD-Ego-Clip -> v2.1-Arme (rot: Bewegung aus Vanilla 7 Days to Die, nur privat). Animations-Regie 9.12.

Handlage im Godot-Kameraraum 1:1 aus 7DtD (Handgelenk + Handrahmen aus Knöcheln), Arme per IK (Ellbogen-Pol aus 7DtD),
Finger über Gelenkrahmen (Segmentrichtung + Querachse der Hand) als relative Drehung je Gelenk.
python sieben.py -- <basis.glb> <basis.json> <kamraum.json> <aus.blend> CLIP7=Name:neuer_name,...
"""
import bpy, sys, json, math, os
from mathutils import Vector, Matrix, Quaternion
a = sys.argv[sys.argv.index('--') + 1:]
GLB, JS, KJ, OUT = a[:4]; PAARE = [x.split(':') for x in a[4].split(',')]
TW = float(os.environ.get('TWIST_ANTEIL', '0.5'))
POL = os.environ.get('POL', 'hand')
BEID = float(os.environ.get('BEID', '0')); ROLL_L = [None]
FAUST = json.load(open(os.environ['FAUST'])) if os.environ.get('FAUST') else None
FINGER = os.environ.get('FINGER', '0') == '1'
MI = Vector(map(float, os.environ.get('MI', '-0.04443,0.0687,0.01337').split(',')))
AX = Vector(map(float, os.environ.get('AX', '0.6919,0.191,0.69628').split(','))).normalized()
ROLL = math.radians(float(os.environ.get('ROLL', '0')))  # R2: rechte Hand um die Stielachse gedreht (Waffe dreht im Spiel per clip_stiel_dreh zurück)
TW_MAP = dict(x.split('=') for x in os.environ.get('TW_MAP', '').split(',') if x)
SW_SET = set(x for x in os.environ.get('SWIVEL_NUR', '').split(',') if x)
ROLL_MAP = {k: math.radians(float(v)) for k, v in (x.split('=') for x in os.environ.get('ROLL_MAP', '').split(',') if x)}  # je 7DtD-Waffe, z. B. Club=330
L_FEST = os.environ.get('L_FEST', '0') == '1'  # R2: Einhänder: linker Arm bleibt in der Ruhelage (außerhalb des Ich-Bilds)
SWIVEL = os.environ.get('SWIVEL', '0') == '1'; SWV = [None]
TW0_ = TW; SWIVEL0_ = SWIVEL
ROLL_FREI = os.environ.get('ROLL_FREI', '0') == '1'; RFV = [None]; RF_POL = os.environ.get('RF_POL', 'hand'); HKMAX = float(os.environ.get('HKMAX', '0.2'))
WMAX = float(os.environ.get('WMAX', '0'))  # R2: Handgelenk-Grenze rechts (Grad, Spiel-Definition), 0 = aus
WMAX0_ = WMAX
def _v(t): return [float(x) for x in t.split(',')]
HALTE = {k: [_v(a) for a in v.split(';')] for k, v in (x.split('=') for x in os.environ.get('HALTE', '').split('|') if x)}  # Waffe=ref_g;ref_a;ziel_g;ziel_a
HALTE_UA = _v(os.environ['HALTE_UA']) if os.environ.get('HALTE_UA') else None
HALTE_F = float(os.environ.get('HALTE_F', '10'))
NPALM = Vector((-0.67735, 0.50558, 0.5344))
REICH = float(os.environ.get('REICH', '0.96')); ZUGMAX = float(os.environ.get('ZUGMAX', '45'))
bpy.ops.wm.read_factory_settings(use_empty=True)
sc = bpy.context.scene; sc.render.fps = 60
bpy.ops.import_scene.gltf(filepath=GLB)
arm = bpy.data.objects['spieler']; ad = arm.animation_data
for t_ in list(ad.nla_tracks): ad.nla_tracks.remove(t_)
basis = bpy.data.actions['ego_schwung_quer']; ad.action = basis
d = json.load(open(JS)); bahn = d['clips']['ego_schwung_quer']['bahn']
K7 = json.load(open(KJ))
P = arm.pose.bones
def upd(): bpy.context.view_layer.update()
def wm(n): return arm.matrix_world @ P[n].matrix
def wp(n): return arm.matrix_world @ P[n].head
sc.frame_set(0); upd()
sgn = -1 if wp('hand_r').x < 0 else 1
def g2b(g): return Vector((sgn * g[0], g[2], g[1]))
def b2g(v): return Vector((sgn * v.x, v.z, v.y))
def qg2b(q):  # Godot-Quaternion (x,y,z,w) -> Blender-Welt
    m = Quaternion((q[3], q[0], q[1], q[2])).to_matrix()
    T = Matrix(((sgn, 0, 0), (0, 0, 1), (0, 1, 0)))
    return T @ m @ T.inverted()
auge = wp('hand_r') - g2b(bahn[0]['handgelenk'])
ruhe = {pb.name: pb.matrix_basis.copy() for pb in P}
# R2: Beidhänder-Linke starr zur rechten Hand wie im freigegebenen Clip ego_schwung_beidhaendig (Bild-QS r5 frei), statt 7DtD-Rolle
BEID_STARR = os.environ.get('BEID_STARR', '0') == '1'
if BEID_STARR:
    ad.action = bpy.data.actions['ego_schwung_beidhaendig']; sc.frame_set(int(os.environ.get('BEID_BILD', '40'))); upd()
    RELL = wm('hand_r').inverted() @ wm('hand_l')
    ad.action = basis; sc.frame_set(0); upd()
FING = ('index', 'middle', 'ring', 'pinky')
N7 = {'index': 'Index', 'middle': 'Middle', 'ring': 'Ring', 'pinky': 'Pinky'}

def rahmen(y, ref):
    y = y.normalized(); x = (ref - y * ref.dot(y)).normalized(); z = x.cross(y)
    return Matrix((x, y, z)).transposed()
def handrahmen(W, I, M, Pk):
    F = (M - W).normalized(); L = (Pk - I); return rahmen(F, L)

# v2.1-Ruhewerte (Pose = Bild 0 der Basis; nur Rahmen-Offsets werden gebraucht)
def v2_rahmen(s):
    W = wp('hand_' + s); I = wp('index_01_' + s); M = wp('middle_01_' + s); Pk = wp('pinky_01_' + s)
    H = handrahmen(W, I, M, Pk)
    L = (Pk - I)
    seg = {}
    for f in FING:
        pts = [W, wp(f + '_01_' + s), wp(f + '_02_' + s), wp(f + '_03_' + s), arm.matrix_world @ P[f + '_03_' + s].tail]
        seg[f] = [rahmen(pts[k + 1] - pts[k], L) for k in range(4)]
    pts = [W, wp('thumb_01_' + s), wp('thumb_02_' + s), wp('thumb_03_' + s), arm.matrix_world @ P['thumb_03_' + s].tail]
    Nn = H.col[2]
    seg['thumb'] = [rahmen(pts[k + 1] - pts[k], Nn) for k in range(4)]
    off = {}  # Knochenwelt = Segmentrahmen @ off
    off['hand'] = H.inverted() @ wm('hand_' + s).to_3x3()
    for f in FING + ('thumb',):
        for k in range(1, 4):
            off[f + str(k)] = seg[f][k].inverted() @ wm(f'{f}_0{k}_{s}').to_3x3()
    return H, seg, off
V2 = {s: v2_rahmen(s) for s in ('r', 'l')}
TWW = float(os.environ.get('TWW', '0.03'))  # R2: Gewicht geschätzter Handdrehung (rad) bei der Rollensuche links
def twist_schaetz(Rw, W_, S_, E_):
    n_ = (W_ - S_).cross(E_ - S_); y_ = Rw.col[1].normalized(); n_ = (n_ - y_ * n_.dot(y_))
    if n_.length < 1e-6: return 0.0
    n_.normalize(); x_ = Rw.col[0] - y_ * Rw.col[0].dot(y_); x_.normalize()
    return math.atan2(y_.dot(n_.cross(x_)), n_.dot(x_))
TW0 = {s: twist_schaetz(wm('hand_' + s).to_3x3(), wp('hand_' + s), wp('upperarm_' + s), wp('lowerarm_' + s)) for s in ('r', 'l')}

def sieben_rahmen(fr, S):
    p = lambda n: auge + g2b(fr[S + n][0])
    W, I, M, Pk = p('Hand'), p('HandIndex1'), p('HandMiddle1'), p('HandPinky1')
    H = handrahmen(W, I, M, Pk); L = Pk - I
    seg = {}
    for f in FING:
        pts = [p(f'Hand{N7[f]}{k}') for k in range(5)]
        seg[f] = [rahmen(pts[k + 1] - pts[k], L) for k in range(4)]
    pts = [W] + [p(f'HandThumb{k}') for k in range(1, 5)]
    # Daumen: Segment 0 = Hand->Thumb1 (fest), 1..3 = Thumb1->2, 2->3, 3->4
    seg['thumb'] = [rahmen(pts[k + 1] - pts[k], H.col[2]) for k in range(4)]
    return W, H, seg, p('ForeArm'), p('Arm')

zi = bpy.data.objects.new('ziel', None); sc.collection.objects.link(zi)
po = bpy.data.objects.new('pol', None); sc.collection.objects.link(po)
mess_alle = {}; bahnen = {}
for c7, neu in PAARE:
    SWV[0] = None; RFV[0] = None
    WMAX = float(os.environ['WMAX_RUHE']) if (os.environ.get('WMAX_RUHE') and neu.endswith('_ruhe')) else WMAX0_
    TW = float(TW_MAP.get(c7.split('_')[1], TW0_)); SWIVEL = c7.split('_')[1] in SW_SET if SW_SET else SWIVEL0_
    frs = K7[c7]['frames']; act = bpy.data.actions.new(neu); act.use_fake_user = True
    ad.action = None; mess = []; bahn_neu = []
    for i, fr in enumerate(frs):
        for pb in P: pb.matrix_basis = ruhe[pb.name]
        upd()
        R7 = {s: sieben_rahmen(fr, S) for s, S in (('r', 'Right'), ('l', 'Left'))}
        for s in ('r', 'l'):
            if s == 'l' and L_FEST: continue
            W, H7, seg7, E7, S7 = R7[s]
            Hv, segv, off = V2[s]
            Rh = H7 @ off['hand']
            if BEID and BEID_STARR and s == 'l':
                Rlw = wm('hand_r') @ RELL; Rh = Rlw.to_3x3(); W = Rlw.translation.copy()
            elif BEID and s == 'l':
                # Linke Hand auf den Stiel: Griffmitte links = mitte_r + BEID * achse (wie Beidhänder-Clip), Achse gleich,
                # Rolle um den Stiel so, dass der Ellbogen aus der Handrichtung erreichbar ist (Handgelenk gerade), stetig zum Vorbild
                Hr_ = wm('hand_r'); cR = Hr_ @ MI; aR = (Hr_.to_3x3() @ AX).normalized(); C_ = cR + aR * BEID
                MIl = Vector((-MI.x, MI.y, MI.z)); AXl = Vector((-AX.x, AX.y, AX.z)).normalized()
                R0 = AXl.rotation_difference(aR).to_matrix(); Sl = wp('upperarm_l'); Lf_ = P['lowerarm_l'].length; Lu_ = P['upperarm_l'].length
                best = None
                for k_ in range(0, 360, 5):
                    R_ = Quaternion(aR, math.radians(k_)).to_matrix() @ R0; Wl = C_ - R_ @ MIl
                    Ei = Wl - R_.col[1].normalized() * Lf_
                    twe = (twist_schaetz(R_, Wl, Sl, Ei) - TW0['l'] + math.pi) % (2 * math.pi) - math.pi
                    cost = abs((Ei - Sl).length - Lu_ * 0.97) + TWW * abs(twe) + (0.002 * min(abs(k_ - ROLL_L[0]), 360 - abs(k_ - ROLL_L[0])) if ROLL_L[0] is not None else 0)
                    if best is None or cost < best[0]: best = (cost, k_, R_, Wl)
                ROLL_L[0] = best[1]; Rh = best[2]; W = best[3]
            if not FINGER and s == 'r':
                # Stielachse (griffe.json AX, Griffmitte MI) auf die 7DtD-Waffenachse (RightWeapon Z) drehen, Griffmitte bleibt
                G = W + Rh @ MI
                if FAUST and (c7 + ':Right') in FAUST:
                    a_ = FAUST[c7 + ':Right']['achse']; zw = (H7 @ Vector((a_[0], a_[1], -a_[2]))).normalized()   # Faustachse der 7DtD-Hand
                else:
                    zw = qg2b(fr['RightWeapon'][1]).col[2].normalized()
                Rh = (Rh @ AX).normalized().rotation_difference(zw).to_matrix() @ Rh
                rl_ = ROLL_MAP.get(c7.split('_')[1], ROLL)
                if rl_: Rh = Quaternion(zw, rl_).to_matrix() @ Rh
                W = G - Rh @ MI
                hz = HALTE.get(c7.split('_')[1])
                if hz:
                    # R4 (Lord 9.12. „Griff/Handposition geht gar nicht“): Haltepose hoch ins Bild wie Zielbild Brecheisen;
                    # starre Verschiebung Ruhegriff -> Ziel, im Schlag ausgeblendet (Gewicht w), Ziehen ein-, Wegstecken ausgeblendet
                    n_ = len(frs); F_ = HALTE_F
                    art_ = os.environ.get('HALTE_ART') or neu.rsplit('_', 1)[-1]
                    if art_ == 'ruhe': w_ = 1.0
                    elif art_ == 'ziehen': w_ = i / max(1, n_ - 1)
                    elif art_ == 'wegstecken': w_ = 1 - i / max(1, n_ - 1)
                    else: w_ = max(0.0, 1 - i / F_, 1 - (n_ - 1 - i) / F_)
                    w_ = w_ * w_ * (3 - 2 * w_)
                    G0 = g2b(hz[0]) + auge; A0 = g2b(hz[1]).normalized(); G1 = g2b(hz[2]) + auge; A1 = g2b(hz[3]).normalized()
                    Rq = A0.rotation_difference(A1); Rw = Quaternion().slerp(Rq, w_).to_matrix()
                    Gn = G + w_ * ((G1 + Rq.to_matrix() @ (G - G0)) - G)
                    Rh = Rw @ Rh; G = Gn
                    if HALTE_UA:
                        # Rolle um den Stiel, damit die Hand (Handgelenk->Knöchel) in Unterarmrichtung HALTE_UA zeigt (Unterarm von rechts unten)
                        ua = g2b(HALTE_UA).normalized(); best_ = None
                        for k_ in range(0, 360, 5):
                            Rr = Quaternion(A1, math.radians(k_)).to_matrix() @ (Rq.to_matrix() @ (Rw.inverted() @ Rh))
                            c__ = Rr.col[1].normalized().angle(ua)
                            if best_ is None or c__ < best_[0]: best_ = (c__, k_)
                        kk = best_[1] if best_[1] <= 180 else best_[1] - 360
                        Rh = Quaternion(A1, math.radians(kk * w_)).to_matrix() @ Rh
                        if i == 0: print('HALTE-Rolle', c7, kk)
                    W = G - Rh @ MI
            zi.matrix_world = Matrix.Translation(W) @ Rh.to_4x4()
            # Schulter vorziehen (Schlüsselbein), wenn die 7DtD-Hand sonst außer Reichweite ist (7DtD-Kamera sitzt hinter den Schultern)
            Lg = P['upperarm_' + s].length + P['lowerarm_' + s].length; cl = P['clavicle_' + s]; zug = 0.0
            for _ in range(40):
                if (W - wp('upperarm_' + s)).length <= REICH * Lg: break
                C0 = wp('clavicle_' + s); t_ = wp('upperarm_' + s) - C0; ax_ = t_.cross(W - C0)
                if ax_.length < 1e-6: break
                Mw = arm.matrix_world @ cl.matrix; R_ = Quaternion(ax_.normalized(), math.radians(1.5)).to_matrix().to_4x4()
                cl.matrix = arm.matrix_world.inverted() @ (Matrix.Translation(C0) @ R_ @ Matrix.Translation(-C0) @ Mw); upd(); zug += 1.5
                if zug >= ZUGMAX: break
            # Rest außer Reichweite: Hand (samt Griff) zur Schulter ziehen
            d_ = W - wp('upperarm_' + s); klemm = 0.0
            if d_.length > REICH * Lg:
                klemm = d_.length - REICH * Lg; W = wp('upperarm_' + s) + d_.normalized() * REICH * Lg
            Sv = wp('upperarm_' + s); mid = (Sv + W) / 2
            if ROLL_FREI and s == 'r':
                # R3 (runder Stiel): Handrolle je Bild frei um den Stiel: Hautverdrehung + Handgelenk + Handfläche klein, stetig
                G_ = W + Rh @ MI; ax_ = (Rh @ AX).normalized(); best = None
                ik_ = P['lowerarm_r'].constraints.new('IK'); ik_.target = zi; ik_.chain_count = 2; ik_.pole_target = po; ik_.pole_angle = math.radians(-90)
                cr_ = P['hand_r'].constraints.new('COPY_ROTATION'); cr_.target = zi
                for dg in range(-120, 121, 10):
                    R_ = Quaternion(ax_, math.radians(dg)).to_matrix() @ Rh; W_ = G_ - R_ @ MI
                    zi.matrix_world = Matrix.Translation(W_) @ R_.to_4x4()
                    Ei_ = (E7 if RF_POL == '7' else W_ - R_.col[1].normalized() * P['lowerarm_r'].length); po.location = Ei_ + (Ei_ - (Sv + W_) / 2).normalized() * 0.3; upd()
                    w_ = lambda a: abs((a + math.pi) % (2 * math.pi) - math.pi)
                    lh = arm.convert_space(pose_bone=P['hand_r'], matrix=P['hand_r'].matrix, from_space='POSE', to_space='LOCAL').to_quaternion().to_swing_twist('Y')[1]
                    ll = arm.convert_space(pose_bone=P['lowerarm_r'], matrix=P['lowerarm_r'].matrix, from_space='POSE', to_space='LOCAL').to_quaternion().to_swing_twist('Y')[1]
                    u_ = (wp('hand_r') - wp('lowerarm_r')).normalized(); m_ = (wp('middle_01_r') - wp('hand_r')).normalized(); bend = math.degrees(u_.angle(m_))
                    Hm_ = wm('hand_r'); hk_ = (Hm_.to_3x3() @ NPALM).normalized().dot((auge - Hm_.translation).normalized())
                    c_ = math.degrees(w_(lh) + w_(ll)) + 4 * max(0.0, bend - (WMAX - 3 if WMAX else 40)) + 300 * max(0.0, hk_ - HKMAX) + (0.8 * abs(dg - RFV[0]) if RFV[0] is not None else 0.1 * abs(dg))
                    if best is None or c_ < best[0]: best = (c_, dg, R_, W_)
                P['lowerarm_r'].constraints.remove(ik_); P['hand_r'].constraints.remove(cr_)
                for pb in (P['upperarm_r'], P['lowerarm_r'], P['hand_r']): pb.matrix_basis = ruhe[pb.name]
                upd(); RFV[0] = best[1]; Rh = best[2]; W = best[3]; zi.matrix_world = Matrix.Translation(W) @ Rh.to_4x4(); mid = (Sv + W) / 2
            if POL == 'hand' and not (ROLL_FREI and s == 'r' and RF_POL == '7'):
                # Ellbogen auf die Seite der Handrichtung (Handgelenk möglichst gerade), statt 7DtD-Ellbogen
                hy_ = Rh.col[1].normalized(); Ei = W - hy_ * P['lowerarm_' + s].length
                po.location = Ei + (Ei - mid).normalized() * 0.3
            else:
                po.location = E7 + (E7 - mid).normalized() * 0.3
            ik = P['lowerarm_' + s].constraints.new('IK'); ik.target = zi; ik.chain_count = 2; ik.pole_target = po; ik.pole_angle = math.radians(-90)
            cr = P['hand_' + s].constraints.new('COPY_ROTATION'); cr.target = zi
            upd()
            if SWIVEL and s == 'r':
                # R3: Ellbogen um die Achse Schulter-Hand schwenken: Hautverdrehung (Hand+Unterarm) klein, Handgelenk <= WMAX
                p0 = po.location.copy(); axs = (W - Sv).normalized(); best = None
                for dg in range(-90, 91, 10):
                    po.location = Sv + Quaternion(axs, math.radians(dg)).to_matrix() @ (p0 - Sv); upd()
                    lh = arm.convert_space(pose_bone=P['hand_r'], matrix=P['hand_r'].matrix, from_space='POSE', to_space='LOCAL').to_quaternion().to_swing_twist('Y')[1]
                    ll = arm.convert_space(pose_bone=P['lowerarm_r'], matrix=P['lowerarm_r'].matrix, from_space='POSE', to_space='LOCAL').to_quaternion().to_swing_twist('Y')[1]
                    w_ = lambda a: abs((a + math.pi) % (2 * math.pi) - math.pi)
                    u_ = (wp('hand_r') - wp('lowerarm_r')).normalized(); m_ = (wp('middle_01_r') - wp('hand_r')).normalized(); bend = math.degrees(u_.angle(m_))
                    c_ = math.degrees(w_(lh) + w_(ll)) + 4 * max(0.0, bend - (WMAX - 3 if WMAX else 40)) + 0.2 * abs(dg) + (0.5 * abs(dg - SWV[0]) if SWV[0] is not None else 0)
                    if best is None or c_ < best[0]: best = (c_, dg)
                SWV[0] = best[1]; po.location = Sv + Quaternion(axs, math.radians(best[1])).to_matrix() @ (p0 - Sv); upd()
            vis = {n: arm.convert_space(pose_bone=P[n], matrix=P[n].matrix, from_space='POSE', to_space='LOCAL') for n in ('upperarm_' + s, 'lowerarm_' + s, 'hand_' + s)}
            P['lowerarm_' + s].constraints.remove(ik); P['hand_' + s].constraints.remove(cr)
            for n, m in vis.items(): P[n].matrix_basis = m
            upd()
            hb, lb = P['hand_' + s], P['lowerarm_' + s]
            tw = hb.matrix_basis.to_quaternion().to_swing_twist('Y')[1]
            tw = (tw + math.pi) % (2 * math.pi) - math.pi
            if TW > 0 and abs(tw) > 1e-4:
                Hw = arm.matrix_world @ hb.matrix
                lb.matrix_basis = lb.matrix_basis @ Quaternion((0, 1, 0), tw * TW).to_matrix().to_4x4(); upd()
                hb.matrix = arm.matrix_world.inverted() @ Hw; upd()
            # Finger: relative Gelenkdrehung aus 7DtD auf v2.1-Segmentrahmen
            Hw3 = wm('hand_' + s).to_3x3(); Hcur = Hw3 @ off['hand'].inverted()
            for f in (FING + ('thumb',) if FINGER else ()):
                prev_v = Hcur @ (Hv.inverted() @ segv[f][0])  # Segment 0 in v2.1 fest in der Hand
                prev_7 = seg7[f][0]
                for k in range(1, 4):
                    rel = prev_7.inverted() @ seg7[f][k]
                    cur = prev_v @ rel
                    bn = f'{f}_0{k}_{s}'; pb = P[bn]
                    Mw = cur @ off[f + str(k)]
                    head = arm.matrix_world @ pb.head
                    pb.matrix = arm.matrix_world.inverted() @ (Matrix.Translation(head) @ Mw.to_4x4()); upd()
                    prev_v, prev_7 = cur, seg7[f][k]
            def gelenk():
                u_ = (wp('hand_' + s) - wp('lowerarm_' + s)).normalized(); m_ = (wp('middle_01_' + s) - wp('hand_' + s)).normalized(); return u_, m_
            u_, m_ = gelenk()
            if WMAX and s == 'r' and math.degrees(u_.angle(m_)) > WMAX:
                # Hand um das Handgelenk zum Unterarm zurückdrehen (Waffe folgt der Hand), nur den Überschuss
                exc = math.radians(math.degrees(u_.angle(m_)) - WMAX); ax2 = m_.cross(u_).normalized()
                Hw = wm('hand_' + s); C0 = Hw.translation.copy()
                Rq = Quaternion(ax2, exc).to_matrix().to_4x4()
                P['hand_' + s].matrix = arm.matrix_world.inverted() @ (Matrix.Translation(C0) @ Rq @ Matrix.Translation(-C0) @ Hw); upd()
                u_, m_ = gelenk()
            Hm = wm('hand_' + s)
            nP = Hm.to_3x3() @ (NPALM if s == 'r' else Vector((-NPALM.x, NPALM.y, NPALM.z)))
            hk = nP.normalized().dot((auge - Hm.translation).normalized())
            from mathutils.geometry import intersect_line_line
            def segd(a0, a1, b0, b1):
                best_ = 1e9
                for k_ in range(11):
                    p_ = a0.lerp(a1, k_ / 10)
                    for j_ in range(11):
                        best_ = min(best_, (p_ - b0.lerp(b1, j_ / 10)).length)
                return best_
            Gs = Hm @ MI; As = (Hm.to_3x3() @ AX).normalized(); La = wp('lowerarm_' + s); Hh = wp('hand_' + s)
            stiel_arm = segd(Gs - As * float(os.environ.get('STIEL_END', '0.09')), Gs, La.lerp(Hh, 0.3), Hh) * 1000
            tw_ = hb.matrix_basis.to_quaternion().to_swing_twist('Y')[1]; twl = lb.matrix_basis.to_quaternion().to_swing_twist('Y')[1]
            fa = (wp('hand_' + s) - wp('lowerarm_' + s)).normalized(); hy = Hm.to_3x3().col[1].normalized()
            mess.append(dict(bild=i, seite=s, luecke_mm=round((Hm.translation - W).length * 1000, 1),
                             handgelenk_grad=round(math.degrees(fa.angle(hy)), 1), reichweite=round((W - wp('upperarm_' + s)).length / (P['upperarm_' + s].length + P['lowerarm_' + s].length), 3),
                             ellbogen_abw_mm=round((wp('lowerarm_' + s) - E7).length * 1000), hk=round(hk, 2), stiel_arm_mm=round(stiel_arm), gelenk_spiel=round(math.degrees(u_.angle(m_)), 1), twist_hand=round(math.degrees((tw_ + math.pi) % (2 * math.pi) - math.pi)), twist_unterarm=round(math.degrees((twl + math.pi) % (2 * math.pi) - math.pi)), schulter_grad=zug, klemm_mm=round(klemm * 1000)))
        Hr = wm('hand_r'); Hl = wm('hand_l'); c_ = Hr @ MI; ax_ = (Hr.to_3x3() @ AX).normalized()
        bahn_neu.append(dict(mitte=[round(x, 5) for x in b2g(c_ - auge)], achse=[round(x, 5) for x in b2g(ax_)], spitze=[round(x, 5) for x in b2g(c_ + ax_ * 0.35 - auge)],
                             handgelenk=[round(x, 5) for x in b2g(Hr.translation - auge)], handgelenk_l=[round(x, 5) for x in b2g(Hl.translation - auge)],
                             mitte_l=[round(x, 5) for x in b2g(c_ + ax_ * ax_.dot((wp('hand_l') + wp('middle_01_l')) / 2 - c_) - auge)]))
        ad.action = act
        for pb in P:
            pb.rotation_mode = 'QUATERNION'
            if pb.name.endswith(('_r', '_l')) and any(pb.name.startswith(x) for x in ('clavicle', 'upperarm', 'lowerarm', 'hand', 'index', 'middle', 'ring', 'pinky', 'thumb')):
                pb.keyframe_insert('rotation_quaternion', frame=i, group=pb.name)
        ad.action = None
    mess_alle[neu] = mess
    v_ = [0.0] + [(Vector(bahn_neu[i]['spitze']) - Vector(bahn_neu[i - 1]['spitze'])).length * 60 for i in range(1, len(bahn_neu))]
    bahnen[neu] = dict(quelle7=c7, bahn=bahn_neu, spitze_m_s=[round(x, 2) for x in v_], treffer_bild_schaetz=max(range(len(v_)), key=lambda i: v_[i]))
    w = [m for m in mess if m['seite'] == 'r']
    print('CLIP', c7, '->', neu, len(frs), 'Bilder; rechts luecke max', max(m['luecke_mm'] for m in w), 'handgelenk max', max(m['handgelenk_grad'] for m in w),
          'reichweite max', max(m['reichweite'] for m in w), 'ellbogen_abw max', max(m['ellbogen_abw_mm'] for m in w), 'schulter max', max(m['schulter_grad'] for m in w), 'klemm max mm', max(m['klemm_mm'] for m in w), 'gelenk_spiel max', max(m['gelenk_spiel'] for m in w), 'hk', min(m['hk'] for m in w), max(m['hk'] for m in w), 'hk0', w[0]['hk'])
    wl = [m for m in mess if m['seite'] == 'l']
    if wl: print('  LINKS hk', min(m['hk'] for m in wl), max(m['hk'] for m in wl), 'gelenk', max(m['gelenk_spiel'] for m in wl), 'twist hand', max(abs(m['twist_hand']) for m in wl), 'unterarm', max(abs(m['twist_unterarm']) for m in wl))
json.dump(mess_alle, open(OUT.replace('.blend', '_mess.json'), 'w'), indent=0)
json.dump(bahnen, open(OUT.replace('.blend', '_bahn.json'), 'w'), indent=0)
for pb in P: pb.matrix_basis = ruhe[pb.name]
for x_ in bpy.data.actions: x_.use_fake_user = True
bpy.ops.wm.save_as_mainfile(filepath=OUT)
