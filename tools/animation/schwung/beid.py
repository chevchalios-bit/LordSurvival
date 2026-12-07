"""Ego-Schwungclip beidhändig über Kopf (Axt/Vorschlaghammer/Spitzhacke) auf LS-Mensch v2.1.

Quelle 1:1: CMU Graphics Lab Motion Capture Database, Subjekt 79 Aufnahme 01 „chopping wood“ (BVH-Umwandlung B. Hahne,
frei für jede Nutzung). Übernommen: Handgelenkbahnen beider Hände und Ellbogen relativ zum Auge (auf unsere Körpergröße
skaliert), Zeitverlauf.
Gerechnet (gekennzeichnet): Stielachse = Linie linke -> rechte Griffmitte (rechte Hand oben, Richtung Kopf der Waffe);
Handrolle aus der Schwungebene (Handflächen wie Baseballgriff: rechte Handfläche zum Ziel, linke zum Körper);
Finger = freigegebene Stielgriffe stiel_r/stiel_l; Zwei-Knochen-IK; Rücklauf in die Ruhepose (Überblendung).

python beid.py -- <bvh> <von> <bis> <rueck_s> <griffe.blend> <ausgabe.blend> <clipname>
"""
import bpy, sys, os, json, math
from mathutils import Vector, Matrix, Quaternion

a = sys.argv[sys.argv.index('--') + 1:]
BVH, VON, BIS, RUECK, BL, OUT, NAME = a[0], int(a[1]), int(a[2]), float(a[3]), a[4], a[5], a[6]
FPS = 60

# ---------- Quelle ----------
bpy.ops.wm.read_factory_settings(use_empty=True)
bpy.ops.import_anim.bvh(filepath=BVH, global_scale=0.056444, axis_forward='-Z', axis_up='Y', update_scene_fps=True)
q = bpy.context.active_object; sc = bpy.context.scene
src_fps = sc.render.fps / sc.render.fps_base
def qp(n): return q.matrix_world @ q.pose.bones[n].head
def qt(n): return q.matrix_world @ q.pose.bones[n].tail
sc.frame_set(1); bpy.context.view_layer.update()
boden = min(qp('LeftToeBase').z, qp('RightToeBase').z, qp('LeftFoot').z, qp('RightFoot').z)
def src_auge():
    hd = qp('Head'); ht = qt('Head'); up = (ht - hd)
    return hd + up * 0.5            # Augenhöhe ~ Mitte Kopfknochen
auge_q0 = src_auge()
proben = []
n = int(round((BIS - VON) / src_fps * FPS)) + 1
for i in range(n):
    f = VON + i * src_fps / FPS
    sc.frame_set(int(math.floor(f)), subframe=f - math.floor(f)); bpy.context.view_layer.update()
    proben.append(dict(eye=src_auge(), wr=qp('RightHand'), wl=qp('LeftHand'), er=qp('RightForeArm'), el=qp('LeftForeArm'),
                       sr=qp('RightArm'), sl=qp('LeftArm')))
print('QUELLE fps', src_fps, 'bilder', n, 'augenhoehe', round(auge_q0.z - boden, 3))

# ---------- Ziel ----------
bpy.ops.wm.open_mainfile(filepath=BL)
ber = json.load(open(os.path.join(os.path.dirname(BL), 'griffe_bericht.json')))['griffe']
tgt = bpy.data.objects['spieler']; sc = bpy.context.scene
auge = bpy.data.objects['Augen'].matrix_world.translation.copy()
sgn = -1 if tgt.data.bones['hand_r'].head_local.x < 0 else 1
tr = tgt.animation_data; tr.action = None
for t_ in list(tr.nla_tracks): tr.nla_tracks.remove(t_)
for pb in tgt.pose.bones: pb.matrix_basis = Matrix()
sc.frame_set(0); bpy.context.view_layer.update()
def wp(n): return tgt.matrix_world @ tgt.pose.bones[n].head
K = (auge.z - 0.0) / (auge_q0.z - boden)
# Quelle: rechts = -X, vorn = -Y (geprüft an den Handpositionen); Ziel gleich mit sgn
M = Matrix(((-sgn, 0, 0), (0, 1, 0), (0, 0, 1))) if sgn == 1 else Matrix.Identity(3)
L = {s: tgt.pose.bones['upperarm_' + s].length + tgt.pose.bones['lowerarm_' + s].length for s in 'rl'}
S = {s: wp('upperarm_' + s) for s in 'rl'}
print('SKALA', round(K, 3), 'armlaenge', {s: round(v, 3) for s, v in L.items()})

def grip(s):
    g = ber['stiel_' + s]; m = Vector(g['mitte']); ax = Vector(g['achse']).normalized(); nm = Vector(g['normale']).normalized()
    Hb = tgt.matrix_world @ tgt.pose.bones['hand_' + s].matrix
    if ax.dot(Hb.inverted() @ wp('thumb_01_' + s) - m) < 0: ax = -ax       # Achse zur Daumenseite
    nm = (nm - ax * nm.dot(ax)).normalized()
    return m, ax, nm
G = {s: grip(s) for s in 'rl'}

def finger_pose(t):
    tr.action = bpy.data.actions['ego_nahkampf_stiel_' + t]; sc.frame_set(0); bpy.context.view_layer.update()
    res = {pb.name: pb.matrix_basis.copy() for pb in tgt.pose.bones if pb.name.split('_')[0] in ('thumb', 'index', 'middle', 'ring', 'pinky') and pb.name.endswith('_' + t)}
    tr.action = None
    return res
FP = {**finger_pose('r'), **finger_pose('l')}
for pb in tgt.pose.bones: pb.matrix_basis = Matrix()
sc.frame_set(0); bpy.context.view_layer.update()

def abb(p, e): return auge + M @ (p - e) * K

# Zielbahn je Bild: Handgelenke, Ellbogen, Stielachse, Handdrehung
ziele = []
rechts = Vector((sgn, 0, 0))
for p in proben:
    W = {'r': abb(p['wr'], p['eye']), 'l': abb(p['wl'], p['eye'])}
    E = {'r': abb(p['er'], p['eye']), 'l': abb(p['el'], p['eye'])}
    gek = {}
    for s in 'rl':
        d = W[s] - S[s]
        if d.length > 0.985 * L[s]: gek[s] = round((d.length - 0.985 * L[s]) * 1000, 1); W[s] = S[s] + d.normalized() * 0.985 * L[s]
    A = (W['r'] - W['l']).normalized()
    R = {}
    for _ in range(3):
        # Schwungebene: senkrecht zur Körperquerachse; v = Richtung, in die die Waffe schlägt (vor/unten)
        v = rechts.cross(A).normalized()
        for s in 'rl':
            m, ax, nm = G[s]
            nw = v * float(os.environ.get('SR', '1')) if s == 'r' else -v * float(os.environ.get('SL', '1'))
            Lf = Matrix((ax, nm, ax.cross(nm))).transposed(); Wf = Matrix((A, nw, A.cross(nw))).transposed()
            R0 = Wf @ Lf.transposed()
            # Handrolle um die Stielachse so, dass die Mittelhand in Unterarmrichtung zeigt (Handgelenk gerade)
            y0 = R0 @ Vector((0, 1, 0)); y0 = (y0 - A * y0.dot(A)).normalized()
            fv = W[s] - E[s]; fv = (fv - A * fv.dot(A)).normalized()
            th = math.atan2(A.dot(y0.cross(fv)), y0.dot(fv))
            R[s] = Matrix.Rotation(th, 3, A) @ R0
        C = {s: W[s] + R[s] @ G[s][0] for s in 'rl'}
        A = (C['r'] - C['l']).normalized()
    ziele.append(dict(W=W, E=E, R=R, A=A, C=C, gek=gek))

# Rücklauf in die Ruhepose (gerechnet): Überblendung der Ziele vom letzten Bild auf Bild 0
nr = int(round(RUECK * FPS))
def mischen(z0, z1, t):
    t = t * t * (3 - 2 * t)
    R = {s: (z0['R'][s].to_quaternion().slerp(z1['R'][s].to_quaternion(), t)).to_matrix() for s in 'rl'}
    return dict(W={s: z0['W'][s].lerp(z1['W'][s], t) for s in 'rl'}, E={s: z0['E'][s].lerp(z1['E'][s], t) for s in 'rl'}, R=R,
                A=z0['A'].lerp(z1['A'], t).normalized(), C={s: z0['C'][s].lerp(z1['C'][s], t) for s in 'rl'}, gek={}, rueck=True)
zl = ziele[-1]; z0 = ziele[0]
for k in range(1, nr + 1): ziele.append(mischen(zl, z0, k / nr))

objs = {}
for s in 'rl':
    zi = bpy.data.objects.new('ziel_' + s, None); sc.collection.objects.link(zi)
    po = bpy.data.objects.new('pol_' + s, None); sc.collection.objects.link(po)
    ik = tgt.pose.bones['lowerarm_' + s].constraints.new('IK'); ik.target = zi; ik.chain_count = 2; ik.pole_target = po
    ik.pole_angle = math.radians(float(os.environ.get('POL_WINKEL', '-90')))
    cr = tgt.pose.bones['hand_' + s].constraints.new('COPY_ROTATION'); cr.target = zi
    objs[s] = (zi, po, ik, cr)
act = bpy.data.actions.new('ego_schwung_' + NAME); tr.action = act
gd = lambda v: [round(sgn * v.x, 5), round(v.z, 5), round(v.y, 5)]
mess = []; bahn = []; DPREV = [None]
ARMK = ('upperarm', 'lowerarm', 'hand', 'thumb', 'index', 'middle', 'ring', 'pinky')
for i, z in enumerate(ziele):
    for s in 'rl':
        zi, po, ik, cr = objs[s]
        zi.matrix_world = Matrix.Translation(z['W'][s]) @ z['R'][s].to_4x4()
        mid = (S[s] + z['W'][s]) / 2
        po.location = z['E'][s] + (z['E'][s] - mid).normalized() * 0.3
    for k_, M_ in FP.items(): tgt.pose.bones[k_].matrix_basis = M_
    sc.frame_set(0); bpy.context.view_layer.update()
    # Linke Hand auf den Stiel der rechten Hand (gerechnet): Griffabstand wie Quelle, falls nötig längs verschoben bis erreichbar
    Hr = tgt.matrix_world @ tgt.pose.bones['hand_r'].matrix
    cr_ = Hr @ G['r'][0]; Ar_ = (Hr.to_3x3() @ G['r'][1]).normalized()
    d0 = (z['C']['r'] - z['C']['l']).length
    m_l, ax_l, nm_l = G['l']
    def links(d):
        cl = cr_ - Ar_ * d
        fv = z['W']['l'] - z['E']['l']; fv = (fv - Ar_ * fv.dot(Ar_)).normalized()
        # Rolle: Mittelhand in Unterarmrichtung
        nw = -(Vector((sgn, 0, 0)).cross(Ar_)).normalized()
        Lf = Matrix((ax_l, nm_l, ax_l.cross(nm_l))).transposed(); Wf = Matrix((Ar_, nw, Ar_.cross(nw))).transposed()
        R0 = Wf @ Lf.transposed(); y0 = R0 @ Vector((0, 1, 0)); y0 = (y0 - Ar_ * y0.dot(Ar_)).normalized()
        Rl = Matrix.Rotation(math.atan2(Ar_.dot(y0.cross(fv)), y0.dot(fv)), 3, Ar_) @ R0
        Wl = cl - Rl @ m_l
        return Wl, Rl, (Wl - S['l']).length / L['l']
    bestes = None
    for k in range(0, 29):
        d = 0.12 + k * 0.01
        Wl, Rl, rw = links(d)
        fa_ = (Wl - S['l']).normalized(); wg = math.degrees(fa_.angle(Rl @ Vector((0, 1, 0)))) - 12.0
        kosten = abs(d - d0) + 10 * max(0.0, rw - 0.985) + 0.02 * max(0.0, wg - 42.0)
        if bestes is None or kosten < bestes[0]: bestes = (kosten, d, Wl, Rl, rw)
    _, dl, Wl, Rl, rwl = bestes
    objs['l'][0].matrix_world = Matrix.Translation(Wl) @ Rl.to_4x4()
    # Ellbogen links aus der Handlage (gerechnet, wie ArmRig.PoleFollow): Unterarm möglichst in Mittelhandrichtung
    Lfl = tgt.pose.bones['lowerarm_l'].length
    Ei = Wl - (Rl @ Vector((0, 1, 0))).normalized() * Lfl
    Em = z['E']['l'].lerp(Ei, float(os.environ.get('POL_HAND', '1.0')))
    objs['l'][1].location = Em + (Em - (S['l'] + Wl) / 2).normalized() * 0.3
    sc.frame_set(0); bpy.context.view_layer.update()
    def ist_l():
        fa = (wp('hand_l') - wp('lowerarm_l')).normalized()
        hy = ((tgt.matrix_world @ tgt.pose.bones['hand_l'].matrix).to_3x3() @ Vector((0, 1, 0))).normalized()
        return math.degrees(fa.angle(hy)) - 12.0
    def setz_l(Wl, Rl):
        objs['l'][0].matrix_world = Matrix.Translation(Wl) @ Rl.to_4x4()
        Ei = Wl - (Rl @ Vector((0, 1, 0))).normalized() * Lfl
        Em = z['E']['l'].lerp(Ei, float(os.environ.get('POL_HAND', '1.0')))
        objs['l'][1].location = Em + (Em - (S['l'] + Wl) / 2).normalized() * 0.3
        sc.frame_set(0); bpy.context.view_layer.update()
    # Handgelenk links über 47°: Griff längs des Stiels verschieben, echte IK messen (gerechnet)
    MAXD = 0.015    # höchstens 1,5 cm Gleiten je Bild (90 cm/s)
    if DPREV[0] is not None and abs(dl - DPREV[0]) > MAXD:
        dl = DPREV[0] + math.copysign(MAXD, dl - DPREV[0]); Wl, Rl, rwl = links(dl); setz_l(Wl, Rl)
    if ist_l() > 47.0:
        best = (ist_l(), dl, Wl, Rl)
        for k in range(0, 29):
            d = 0.12 + k * 0.01
            if DPREV[0] is not None and abs(d - DPREV[0]) > MAXD: continue
            W2, R2, rw2 = links(d)
            if rw2 > 0.99: continue
            setz_l(W2, R2); w = ist_l()
            if w + 3 * abs(d - d0) < best[0] + 3 * abs(best[1] - d0): best = (w, d, W2, R2)
        _, dl, Wl, Rl = best; setz_l(Wl, Rl)
    z['W']['l'] = Wl; DPREV[0] = dl
    vis = {pb.name: tgt.convert_space(pose_bone=pb, matrix=pb.matrix, from_space='POSE', to_space='LOCAL') for pb in tgt.pose.bones}
    e = {}
    hb = {s: tgt.matrix_world @ tgt.pose.bones['hand_' + s].matrix for s in 'rl'}
    for s in 'rl':
        fa = (wp('hand_' + s) - wp('lowerarm_' + s)).normalized(); hy = (hb[s].to_3x3() @ Vector((0, 1, 0))).normalized()
        e['luecke_mm_' + s] = round((hb[s].translation - z['W'][s]).length * 1000, 1)
        e['handgelenk_grad_' + s] = round(math.degrees(fa.angle(hy)), 1)
        e['reichweite_' + s] = round((z['W'][s] - S[s]).length / L[s], 3)
    c = {s: hb[s] @ G[s][0] for s in 'rl'}
    A = (c['r'] - c['l']).normalized()
    # Abweichung der linken Griffmitte von der Stielachse der rechten Hand (beide Hände auf einem Stiel)
    Ar = (hb['r'].to_3x3() @ G['r'][1]).normalized(); d = c['l'] - c['r']
    e['links_neben_achse_mm'] = round((d - Ar * d.dot(Ar)).length * 1000, 1)
    e['griffabstand_m'] = round((c['r'] - c['l']).length, 3)
    e['gekuerzt_mm'] = z['gek']; e['ruecklauf'] = bool(z.get('rueck')); e['griff_l_quelle_m'] = round(d0, 3); e['griff_l_gesetzt_m'] = round(dl, 3)
    mess.append(e)
    bahn.append(dict(mitte=gd(c['r'] - auge), achse=gd(Ar), spitze=gd(c['r'] + Ar * 0.35 - auge), handgelenk=gd(hb['r'].translation - auge),
                     mitte_l=gd(c['l'] - auge), handgelenk_l=gd(hb['l'].translation - auge)))
    for pb in tgt.pose.bones: pb.matrix_basis = vis[pb.name]
    for s in 'rl': objs[s][2].mute = True; objs[s][3].mute = True
    for pb in tgt.pose.bones:
        if pb.name.split('_')[0] in ARMK and pb.name[-2:] in ('_r', '_l'):
            pb.rotation_mode = 'QUATERNION'; pb.keyframe_insert('rotation_quaternion', frame=i, group=pb.name)
    for s in 'rl': objs[s][2].mute = False; objs[s][3].mute = False
for s in 'rl':
    tgt.pose.bones['lowerarm_' + s].constraints.remove(objs[s][2]); tgt.pose.bones['hand_' + s].constraints.remove(objs[s][3])
act.use_fake_user = True
for pb in tgt.pose.bones: pb.matrix_basis = Matrix()
tr.action = None; sc.frame_set(0); bpy.context.view_layer.update()
w0 = {}
for s in 'rl':
    hy0 = (tgt.matrix_world.to_3x3() @ (tgt.pose.bones['hand_' + s].matrix.to_3x3() @ Vector((0, 1, 0)))).normalized()
    w0[s] = math.degrees((wp('hand_' + s) - wp('lowerarm_' + s)).normalized().angle(hy0))
for e in mess:
    for s in 'rl': e['handgelenk_grad_netto_' + s] = round(abs(e['handgelenk_grad_' + s] - w0[s]), 1)
tr.action = act
v = [0.0] + [(Vector(bahn[i]['spitze']) - Vector(bahn[i - 1]['spitze'])).length * FPS for i in range(1, len(bahn))]
treffer = max(range(len(v)), key=lambda i: v[i])
json.dump(dict(clip='ego_schwung_' + NAME, quelle='CMU mocap 79_01 chopping wood (BVH B. Hahne)', quell_bilder=[VON, BIS], quell_fps=src_fps, fps=FPS,
               dauer_s=round((len(bahn) - 1) / FPS, 3), treffer_s=round(treffer / FPS, 3), treffer_bild=treffer, ruecklauf_ab_bild=n,
               handgelenk_ruhewinkel_figur_grad={s: round(x, 1) for s, x in w0.items()}, skala_quelle=round(K, 3),
               spitze_max_m_s=round(max(v), 2), spitze_m_s=[round(x, 2) for x in v],
               raum='Kameraraum Godot (x rechts, y oben, -z vorn), Meter, Ursprung Auge; achse/mitte = Stielrahmen rechte Hand; spitze = 0,35 m längs Stiel über der rechten Hand',
               bahn=bahn, messung=mess), open(OUT.replace('.blend', f'_{NAME}.json'), 'w'), indent=1)
bpy.ops.wm.save_as_mainfile(filepath=OUT)
keys = [k for k in mess[0] if isinstance(mess[0][k], (int, float)) and not isinstance(mess[0][k], bool)]
print('MESS max', {k: max(e[k] for e in mess) for k in keys})
print('GEKUERZT', sum(1 for e in mess if e['gekuerzt_mm']), 'bilder')
print('TREFFER', treffer, round(treffer / FPS, 3), 'spitze', round(max(v), 2), 'bilder', len(bahn), 'ruhe', w0)
