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
SWIVEL = os.environ.get('SWIVEL', '0') == '1'; SWV = [None, None]
TW0_ = TW; SWIVEL0_ = SWIVEL
ROLL_FREI = os.environ.get('ROLL_FREI', '0') == '1'; RFV = [None]; RF_POL = os.environ.get('RF_POL', 'hand'); HKMAX = float(os.environ.get('HKMAX', '0.2'))
WMAX = float(os.environ.get('WMAX', '0'))  # R2: Handgelenk-Grenze rechts (Grad, Spiel-Definition), 0 = aus
WMAX0_ = WMAX
def _v(t): return [float(x) for x in t.split(',')]
HALTE = {k: [_v(a) for a in v.split(';')] for k, v in (x.split('=') for x in os.environ.get('HALTE', '').split('|') if x)}  # Waffe=ref_g;ref_a;ziel_g;ziel_a
HALTE_UA = _v(os.environ['HALTE_UA']) if os.environ.get('HALTE_UA') else None
HALTE_F = float(os.environ.get('HALTE_F', '10'))
HALTE_N = {k: _v(v) for k, v in (x.split('=') for x in os.environ.get('HALTE_N', '').split('|') if x)}  # R4b: Soll-Handflächennormale (Handfläche->Stiel) im Godot-Kameraraum je Waffe; negatives z = Handrücken zur Kamera
HALTE_ROLL = {k: float(v) for k, v in (x.split('=') for x in os.environ.get('HALTE_ROLL', '').split(',') if x)}  # R4b: Zusatzrolle um den Stiel (Grad) je Waffe, Handrücken/Daumenseite zur Kamera wie Zielbild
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
BEID7 = set(x for x in os.environ.get('BEID7', '').split(',') if x)
# arm7 R2: Schlagclip -> Halteclip. Hand folgt der 7DtD-Faust (FaustR/L je Bild) mit dem Griff des Halteclips (Bild 0), Finger fest aus dem Halteclip
SWIVEL_L = os.environ.get('SWIVEL_L', '0') == '1'; ROLL_L7 = os.environ.get('ROLL_L7', '0') == '1'; RLV = [None, None]; RLV_END = {}; ROLL_R7 = os.environ.get('ROLL_R7', '0') == '1'; RLMAX = int(os.environ.get('RLMAX', '90')); WMAX_L = float(os.environ.get('WMAX_L', '48'))
PUNKTE = {} if os.environ.get('PUNKTE') else None
FV0 = json.load(open(os.environ['FV0'])) if os.environ.get('FV0') else {}
FHALT = dict(x.split(':') for x in os.environ.get('FHALT', '').split(',') if x); FL0 = {}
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

FLV = {}
BAHN_V = [float(x) for x in os.environ.get('BAHN_V', '0,0,0').split(',')]   # arm7: Arme-Versatz im Kameraraum (Bahn im echten Kameraraum)
# arm7 R3: eigene geschlossene v2.1-Faust (R4b, fz_<waffe>.glb) statt 7DtD-Fingerwinkel; Stiel = MI/AX dieser Faust
FZ = json.load(open(os.environ['FZ_REL'])) if os.environ.get('FZ_REL') else {}
FZW = dict(x.split(':') for x in os.environ.get('FZ_WAFFE', '').split(',') if x)   # 7DtD-Clip -> Waffe (keule/axt/hammer)
FZMI = {k: Vector(map(float, v.split('/'))) for k, v in (x.split('=') for x in os.environ.get('FZ_MI', '').split(';') if x)}
def flv_aus(s, Hm, waffe):
    mi = FZMI.get(waffe, MI); ml = Vector((-mi.x, mi.y, mi.z)) if s == 'l' else mi
    ax = AX if s == 'r' else Vector((-AX.x, AX.y, AX.z)).normalized()
    H3 = Hm.to_3x3().normalized()
    a_ = (H3 @ ax).normalized(); ip = wp('pinky_01_' + s) - wp('index_01_' + s)
    if a_.dot(ip) > 0: a_ = -a_
    F_ = (wp('middle_01_' + s) - wp('hand_' + s)).normalized(); z_ = -(F_ - a_ * a_.dot(F_)); z_.normalize()
    c1 = -z_   # empirisch wie 7DtD-Fw aus qg2b: Spalte 1 = +Fingerrichtung (senkrecht zum Stiel), Spalte 2 = Stiel
    R_ = Matrix((c1.cross(a_), c1, a_)).transposed()
    return Hm.inverted() @ (Matrix.Translation(Hm @ ml) @ R_.to_4x4())
for k_, v_ in FV0.items():
    # eigene v2.1-Faust (Zylinder durch v2.1-Fingergelenke, Godot-Kameraraum) relativ zur Hand von Pass 1
    c7_, s_ = k_.split(':'); Rg = Matrix([v_['R'][0][:3], v_['R'][1][:3], v_['R'][2][:3]])
    T_ = Matrix(((sgn, 0, 0), (0, 0, 1), (0, 1, 0)))
    Fv = Matrix.Translation(auge + g2b(v_['o'])) @ (T_ @ Rg @ T_.inverted()).to_4x4()
    FLV[(c7_, s_)] = Matrix(v_['hm']).inverted() @ Fv
zi = bpy.data.objects.new('ziel', None); sc.collection.objects.link(zi)
po = bpy.data.objects.new('pol', None); sc.collection.objects.link(po)
mess_alle = {}; bahnen = {}; FAUSTL = {}
for c7, neu in PAARE:
    SWV[:] = [None, None]; RFV[0] = None; RLV[:] = list(RLV_END.get(FHALT.get(c7, ''), [None, None]))
    WMAX = float(os.environ['WMAX_RUHE']) if (os.environ.get('WMAX_RUHE') and neu.endswith('_ruhe')) else WMAX0_
    if os.environ.get('WMAX_BEID') and c7 in BEID7 and not neu.endswith('_ruhe'): WMAX = float(os.environ['WMAX_BEID'])  # Liste D: Beidhänder <= 50
    TW = float(TW_MAP.get(c7.split('_')[1], TW0_)); SWIVEL = c7.split('_')[1] in SW_SET if SW_SET else SWIVEL0_
    frs = K7[c7]['frames']; act = bpy.data.actions.new(neu); act.use_fake_user = True
    ad.action = None; mess = []; bahn_neu = []
    for i, fr in enumerate(frs):
        for pb in P: pb.matrix_basis = ruhe[pb.name]
        upd()
        R7 = {s: sieben_rahmen(fr, S) for s, S in (('r', 'Right'), ('l', 'Left'))}
        if c7 in FHALT: R7h = {s: sieben_rahmen(K7[FHALT[c7]]['frames'][0], S) for s, S in (('r', 'Right'), ('l', 'Left'))}
        for s in ('r', 'l'):
            if s == 'l' and L_FEST: continue
            W, H7, seg7, E7, S7 = R7[s]
            if c7 in FHALT: seg7 = R7h[s][2]
            Hv, segv, off = V2[s]
            Rh = H7 @ off['hand']
            if s == 'l' and c7 in BEID7:
                # arm7: linke Hand starr zur fertigen rechten wie in den (auf die Stielachse korrigierten) 7DtD-Daten
                W7r, H7r = R7['r'][0], R7['r'][1]
                T7 = {ss: Matrix.Translation(R7[ss][0]) @ (R7[ss][1] @ V2[ss][2]['hand']).to_4x4() for ss in ('r', 'l')}
                Rlw = wm('hand_r') @ T7['r'].inverted() @ T7['l']; Rh = Rlw.to_3x3(); W = Rlw.translation.copy()
            elif BEID and BEID_STARR and s == 'l':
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
            fk_ = 'Faust' + ('R' if s == 'r' else 'L')
            if c7 in FZW and (s == 'r' or c7 in BEID7) and (FHALT.get(c7, c7), s) not in FLV:
                FLV[(FHALT.get(c7, c7), s)] = flv_aus(s, wm('hand_' + s), FZW[c7])
            if c7 in FHALT and (s == 'r' or c7 in BEID7) and fk_ in fr and ((FHALT[c7], s) in FL0 or (FHALT[c7], s) in FLV):
                fq = fr[fk_]; Fw = Matrix.Translation(auge + g2b(fq[0])) @ qg2b(fq[1]).to_4x4()
                if s == 'l' and c7 in BEID7 and 'FaustR' in fr:
                    # Beidhänder: linke Faust relativ zur Waffe der FERTIGEN rechten Hand (nach Handgelenk-Grenze), wie in 7DtD zueinander
                    fr_ = fr['FaustR']; FwR = Matrix.Translation(auge + g2b(fr_[0])) @ qg2b(fr_[1]).to_4x4()
                    Fw = (wm('hand_r') @ FLV.get((FHALT[c7], 'r'), FL0.get((FHALT[c7], 'r')))) @ (FwR.inverted() @ Fw)
                Ht = Fw @ FLV[(FHALT[c7], s)].inverted() if (FHALT[c7], s) in FLV else Fw @ FL0[(FHALT[c7], s)].inverted()
                W = Ht.translation.copy(); Rh = Ht.to_3x3().normalized()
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
                    hn_ = HALTE_N.get(c7.split('_')[1])
                    if hn_:
                        # R4b (Bild-QS: Faust von der Handflächenseite wirkt offen): Hand fest ausrichten, Stiel A1, Handfläche->Stiel = hn_
                        N1 = g2b(hn_); N1 = (N1 - A1 * N1.dot(A1)).normalized()
                        a_h = AX.normalized(); n_h = (NPALM - a_h * NPALM.dot(a_h)).normalized()
                        Mz = Matrix((A1, N1, A1.cross(N1))).transposed(); Mh = Matrix((a_h, n_h, a_h.cross(n_h))).transposed()
                        Rt = (Mz @ Mh.inverted()).to_quaternion()
                        Rh = Rh.to_quaternion().slerp(Rt, w_).to_matrix()
                        if i == 0: print('HALTE-N', c7, 'Hand->Knöchel(godot)', tuple(round(x, 2) for x in b2g(Rt.to_matrix() @ Vector((0, 1, 0)))))
                    hr_ = HALTE_ROLL.get(c7.split('_')[1], 0.0)
                    if hr_: Rh = Quaternion(A1, math.radians(hr_ * w_)).to_matrix() @ Rh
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
            if (SWIVEL and s == 'r') or (SWIVEL_L and s == 'l' and c7 in BEID7):
                # R3: Ellbogen um die Achse Schulter-Hand schwenken: Hautverdrehung (Hand+Unterarm) klein, Handgelenk <= WMAX
                p0 = po.location.copy(); axs = (W - Sv).normalized(); best = None
                for dg in range(-90, 91, 10):
                    po.location = Sv + Quaternion(axs, math.radians(dg)).to_matrix() @ (p0 - Sv); upd()
                    lh = arm.convert_space(pose_bone=P['hand_' + s], matrix=P['hand_' + s].matrix, from_space='POSE', to_space='LOCAL').to_quaternion().to_swing_twist('Y')[1]
                    ll = arm.convert_space(pose_bone=P['lowerarm_' + s], matrix=P['lowerarm_' + s].matrix, from_space='POSE', to_space='LOCAL').to_quaternion().to_swing_twist('Y')[1]
                    w_ = lambda a: abs((a + math.pi) % (2 * math.pi) - math.pi)
                    u_ = (wp('hand_' + s) - wp('lowerarm_' + s)).normalized(); m_ = (wp('middle_01_' + s) - wp('hand_' + s)).normalized(); bend = math.degrees(u_.angle(m_))
                    c_ = math.degrees(w_(lh) + w_(ll)) + 4 * max(0.0, bend - ((WMAX_L if s == 'l' else WMAX) - 3 if WMAX else 40)) + float(os.environ.get('SWK', '0.2')) * abs(dg) + (0.5 * abs(dg - SWV[0 if s == 'r' else 1]) if SWV[0 if s == 'r' else 1] is not None else 0)
                    if best is None or c_ < best[0]: best = (c_, dg)
                SWV[0 if s == 'r' else 1] = best[1]; po.location = Sv + Quaternion(axs, math.radians(best[1])).to_matrix() @ (p0 - Sv); upd()
            if ((ROLL_L7 and s == 'l' and c7 in BEID7) or ((ROLL_R7 or os.environ.get('RKONST')) and s == 'r')) and c7 in FHALT and ((FHALT[c7], s) in FLV or (FHALT[c7], s) in FL0):
                # arm7: linke Faust um die Stielachse rollen (bleibt auf dem Stiel), bis Handgelenk <= WMAX_L und wenig Hautverdrehung, stetig
                Fg = wm('hand_' + s) @ FLV.get((FHALT[c7], s), FL0.get((FHALT[c7], s))); C_ = Fg.translation.copy(); A_ = Fg.to_3x3().col[2].normalized(); Z0 = zi.matrix_world.copy()
                ww_ = lambda a: abs((a + math.pi) % (2 * math.pi) - math.pi); best = None
                for dg in ([int(os.environ['RKONST'])] if (s == 'r' and os.environ.get('RKONST')) else range(-RLMAX, RLMAX + 1, 5)):
                    Rq = Matrix.Translation(C_) @ Quaternion(A_, math.radians(dg)).to_matrix().to_4x4() @ Matrix.Translation(-C_)
                    zi.matrix_world = Rq @ Z0; Wn = zi.matrix_world.translation.copy(); hy_ = zi.matrix_world.to_3x3().col[1].normalized()
                    if POL == 'hand' or s == 'l': Ei = Wn - hy_ * P['lowerarm_' + s].length; po.location = Ei + (Ei - (Sv + Wn) / 2).normalized() * 0.3
                    upd()
                    lh = arm.convert_space(pose_bone=P['hand_' + s], matrix=P['hand_' + s].matrix, from_space='POSE', to_space='LOCAL').to_quaternion().to_swing_twist('Y')[1]
                    ll = arm.convert_space(pose_bone=P['lowerarm_' + s], matrix=P['lowerarm_' + s].matrix, from_space='POSE', to_space='LOCAL').to_quaternion().to_swing_twist('Y')[1]
                    u_ = (wp('hand_' + s) - wp('lowerarm_' + s)).normalized(); m_ = (wp('middle_01_' + s) - wp('hand_' + s)).normalized(); bend = math.degrees(u_.angle(m_))
                    c_ = math.degrees(ww_(lh) + ww_(ll)) + 6 * max(0.0, bend - (((min(WMAX_L, WMAX) if neu.endswith('_ruhe') else WMAX_L) if s == 'l' else (WMAX or 40)) - 3)) + (float(os.environ.get('RL_K', '1.5')) * abs(dg - RLV[0 if s == 'l' else 1]) if RLV[0 if s == 'l' else 1] is not None else 0.2 * abs(dg))
                    if best is None or c_ < best[0]: best = (c_, dg, Rq @ Z0, po.location.copy())
                RLV[0 if s == 'l' else 1] = best[1]; zi.matrix_world = best[2]; po.location = best[3]; W = zi.matrix_world.translation.copy(); upd()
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
            if c7 in FZW and (s == 'r' or c7 in BEID7):
                Hw3n = wm('hand_' + s).to_3x3().normalized()
                for f in FING + ('thumb',):
                    for k in range(1, 4):
                        bn = f'{f}_0{k}_{s}'; pb = P[bn]; head = arm.matrix_world @ pb.head
                        Rr = Matrix(FZ[FZW[c7]][bn])
                        pb.matrix = arm.matrix_world.inverted() @ (Matrix.Translation(head) @ (Hw3n @ Rr).to_4x4()); upd()
            for f in (FING + ('thumb',) if (FINGER and not (c7 in FZW and (s == 'r' or c7 in BEID7))) else ()):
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
            if ('Faust' + ('R' if s == 'r' else 'L')) in fr:
                fq = fr['Faust' + ('R' if s == 'r' else 'L')]
                Fw = Matrix.Translation(auge + g2b(fq[0])) @ qg2b(fq[1]).to_4x4()
                Fl = Hm.inverted() @ Fw
                if i == 0 and (c7, s) not in FL0: FL0[(c7, s)] = Fl.copy()
            if i == 0 and PUNKTE is not None:
                # arm7 R3: v2.1-Fingergelenke (Godot-Kameraraum) für die Zylinderanpassung der EIGENEN Faust
                q_ = {'Hand': wp('hand_' + s), 'Middle1x': wp('middle_01_' + s)}
                for f_, F_ in (('index', 'Index'), ('middle', 'Middle'), ('ring', 'Ring'), ('pinky', 'Pinky')):
                    q_[F_ + '1'] = wp(f'{f_}_01_{s}'); q_[F_ + '2'] = wp(f'{f_}_02_{s}'); q_[F_ + '3'] = wp(f'{f_}_03_{s}'); q_[F_ + '4'] = arm.matrix_world @ P[f'{f_}_03_{s}'].tail
                PUNKTE[c7 + ':' + s] = dict(pkt={k: list(b2g(v - auge)) for k, v in q_.items()}, hm=[list(r) for r in Hm])
                FAUSTL.setdefault((c7, s), []).append((Fl.translation.copy(), Fl.to_3x3().col[1].normalized(), Fl.to_3x3().col[2].normalized()))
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
        if c7 in FZW and (FHALT.get(c7, c7), 'r') in FLV:
            # arm7 R2: Griff der R4b-Faust (mitte + Stielachse = Spalte 2 von FLV)
            Fr_ = Hr @ FLV[(FHALT.get(c7, c7), 'r')]; c_ = Fr_.translation.copy(); ax_ = Fr_.to_3x3().col[2].normalized()
        bv_ = Vector(BAHN_V)
        g_ = lambda x: [round(v, 5) for v in (b2g(x - auge) + bv_)]
        bahn_neu.append(dict(mitte=g_(c_), achse=[round(x, 5) for x in b2g(ax_)], spitze=g_(c_ + ax_ * 0.35),
                             handgelenk=g_(Hr.translation), handgelenk_l=g_(Hl.translation),
                             mitte_l=g_(c_ + ax_ * ax_.dot((wp('hand_l') + wp('middle_01_l')) / 2 - c_))))
        ad.action = act
        for pb in P:
            pb.rotation_mode = 'QUATERNION'
            if pb.name.endswith(('_r', '_l')) and any(pb.name.startswith(x) for x in ('clavicle', 'upperarm', 'lowerarm', 'hand', 'index', 'middle', 'ring', 'pinky', 'thumb')):
                pb.keyframe_insert('rotation_quaternion', frame=i, group=pb.name)
        ad.action = None
    mess_alle[neu] = mess
    RLV_END[c7] = list(RLV)
    v_ = [0.0] + [(Vector(bahn_neu[i]['spitze']) - Vector(bahn_neu[i - 1]['spitze'])).length * 60 for i in range(1, len(bahn_neu))]
    bahnen[neu] = dict(quelle7=c7, bahn=bahn_neu, spitze_m_s=[round(x, 2) for x in v_], treffer_bild_schaetz=max(range(len(v_)), key=lambda i: v_[i]))
    w = [m for m in mess if m['seite'] == 'r']
    print('CLIP', c7, '->', neu, len(frs), 'Bilder; rechts luecke max', max(m['luecke_mm'] for m in w), 'handgelenk max', max(m['handgelenk_grad'] for m in w),
          'reichweite max', max(m['reichweite'] for m in w), 'ellbogen_abw max', max(m['ellbogen_abw_mm'] for m in w), 'schulter max', max(m['schulter_grad'] for m in w), 'klemm max mm', max(m['klemm_mm'] for m in w), 'gelenk_spiel max', max(m['gelenk_spiel'] for m in w), 'hk', min(m['hk'] for m in w), max(m['hk'] for m in w), 'hk0', w[0]['hk'])
    wl = [m for m in mess if m['seite'] == 'l']
    if wl: print('  LINKS hk', min(m['hk'] for m in wl), max(m['hk'] for m in wl), 'gelenk', max(m['gelenk_spiel'] for m in wl), 'twist hand', max(abs(m['twist_hand']) for m in wl), 'unterarm', max(abs(m['twist_unterarm']) for m in wl))
if PUNKTE is not None: json.dump(PUNKTE, open(os.environ['PUNKTE'], 'w'))
fa_out = {}
for (c_, s_), L_ in FAUSTL.items():
    m_ = sum((x[0] for x in L_), Vector()) / len(L_); a_ = sum((x[1] for x in L_), Vector()).normalized(); z_ = sum((x[2] for x in L_), Vector()).normalized()
    sp_ = max((x[0] - m_).length for x in L_) * 1000; wa_ = max(math.degrees(x[1].angle(a_)) for x in L_)
    fa_out[c_ + ':' + s_] = dict(mitte=[round(v, 5) for v in m_], achse=[round(v, 5) for v in a_], finger=[round(v, 5) for v in z_], streu_mm=round(sp_, 1), streu_grad=round(wa_, 1))
    print('FAUST', c_, s_, fa_out[c_ + ':' + s_])
json.dump(fa_out, open(OUT.replace('.blend', '_faust.json'), 'w'), indent=0)
json.dump({c_ + ':' + s_: dict(mitte=[round(v, 5) for v in M_.translation], achse=[round(v, 5) for v in M_.to_3x3().col[1].normalized()], finger=[round(v, 5) for v in M_.to_3x3().col[2].normalized()]) for (c_, s_), M_ in FLV.items()},
          open(OUT.replace('.blend', '_griff.json'), 'w'), indent=0)
json.dump(mess_alle, open(OUT.replace('.blend', '_mess.json'), 'w'), indent=0)
json.dump(bahnen, open(OUT.replace('.blend', '_bahn.json'), 'w'), indent=0)
for pb in P: pb.matrix_basis = ruhe[pb.name]
for x_ in bpy.data.actions: x_.use_fake_user = True
bpy.ops.wm.save_as_mainfile(filepath=OUT)
