"""Einhänder-Schwungclip (gerechnet, gekennzeichnet, Animations-Regie 8.12.): Handrücken und Knöchel zur Kamera im ganzen Clip.

Ersetzt die rechte Hand von CLIP (ego_schwung_quer / ego_schwung_schraeg) durch eine Bahn aus Schlüssellagen
(Ruhe, Ausholen, Treffer, Durchziehen, Ruhe). Je Lage: Griffmitte (Godot-Kameraraum), Stielachse, Handflächennormale
(zeigt von der Handfläche zum Stiel; Handrücken zeigt entgegen). Zwischen den Lagen: Griff auf Bögen um die Schulter
(Richtung slerp, Abstand linear), Drehung slerp, Zeitverlauf je Abschnitt (Ausholen weich, Schlag beschleunigt, Durchziehen bremst).
Ellbogen aus der Handrichtung (Handgelenk gerade), Unterarmdrehung je TWIST_ANTEIL auf Unterarm. Linker Arm bleibt aus der Quelle.
Griffrahmen im Handknochen = griffe.json clips.stiel (Mitte MI, Achse AX), wie GripInHand im Spiel.

python einhand.py -- <glb> <json> <aus.blend> <aus.json>
Env: CLIP, LAGEN "bild:gx,gy,gz:ax,ay,az:nx,ny,nz;..." (Godot), MI, AX, TWIST_ANTEIL (0.5)
"""
import bpy, sys, json, math, os
from mathutils import Vector, Matrix, Quaternion
a = sys.argv[sys.argv.index('--') + 1:]
GLB, JS, OUT, OJS = a[:4]
CLIP = os.environ.get('CLIP', 'ego_schwung_quer')
TW = float(os.environ.get('TWIST_ANTEIL', '0.5'))
MI = Vector(map(float, os.environ.get('MI', '-0.04443,0.0687,0.01337').split(',')))
AX = Vector(map(float, os.environ.get('AX', '0.6919,0.191,0.69628').split(','))).normalized()
def v3(s): return Vector(map(float, s.split(',')))
LAGEN = []
for t in os.environ['LAGEN'].split(';'):
    b, g, ax, n = t.split(':', 3); LAGEN.append((int(b), v3(g), (ax.startswith('~'), v3(ax.lstrip('~')).normalized()), (('auto', v3(n[5:]).normalized() if len(n) > 4 else None) if n.startswith('auto') else v3(n).normalized())))
HKMAX = float(os.environ.get('HKMAX', '-0.3'))
bpy.ops.wm.read_factory_settings(use_empty=True)
sc = bpy.context.scene; sc.render.fps = 60; sc.render.fps_base = 1
bpy.ops.import_scene.gltf(filepath=GLB)
arm = bpy.data.objects['spieler']; ad = arm.animation_data
for t_ in list(ad.nla_tracks): ad.nla_tracks.remove(t_)
act = bpy.data.actions[CLIP]; ad.action = act
d = json.load(open(JS)); clip = d['clips'][CLIP]; bahn = clip['bahn']; N = len(bahn)
P = arm.pose.bones
def setf(i): sc.frame_set(i); bpy.context.view_layer.update()
def wm(n): return arm.matrix_world @ P[n].matrix
def wp(n): return arm.matrix_world @ P[n].head
setf(0)
sgn = -1 if wp('hand_r').x < 0 else 1
def b2g(v): return Vector((sgn * v.x, v.z, v.y))
def g2b(g): return Vector((sgn * g[0], g[2], g[1]))
augen = []
for i in range(N):
    setf(i); augen.append(wp('hand_r') - g2b(bahn[i]['handgelenk']))
auge = sum(augen, Vector()) / N
assert max((x - auge).length for x in augen) < 0.003, 'Abbildung Godot<->Blender passt nicht'
setf(0); H = wm('hand_r'); Hi = H.inverted()
i1, p1, m1, m3 = (Hi @ wp(n + '_r') for n in ('index_01', 'pinky_01', 'middle_01', 'middle_03'))
Nl = (i1 - p1).cross(m1 - Hi @ wp('hand_r')).normalized()
if Nl.dot(m3 - m1) < 0: Nl = -Nl
Lf = P['lowerarm_r'].length; Lu = P['upperarm_r'].length
src = []
for i in range(N):
    setf(i); src.append(dict(vis={pb.name: pb.matrix_basis.copy() for pb in P}, S=wp('upperarm_r').copy(), E=wp('lowerarm_r').copy(),
                             tw=P['hand_r'].matrix_basis.to_quaternion().to_swing_twist('Y')[1]))
S0 = src[0]['S']
def rahmen(Aw, Nw):
    Nw = (Nw - Aw * Nw.dot(Aw)).normalized(); Nloc = (Nl - AX * Nl.dot(AX)).normalized()
    Lm = Matrix((AX, Nloc, AX.cross(Nloc))).transposed(); Wm = Matrix((Aw, Nw, Aw.cross(Nw))).transposed()
    return Wm @ Lm.transposed()
K = []
for b, g, ax, n in LAGEN:
    pref = None
    if isinstance(n, tuple): pref = n[1] and g2b(n[1]); n = None
    C = auge + g2b(g); such, ax = ax; Aw = g2b(ax)
    if such:
        # Stielachse im Kegel 50° um die Vorgabe suchen: Ellbogen aus Handrichtung erreichbar, Handfläche weg von der Kamera
        S = src[min(b, N - 1)]['S']; best = None; o1 = Aw.orthogonal().normalized(); o2 = Aw.cross(o1)
        for ti in range(0, int(os.environ.get('KEGEL', '50')) + 1, 5):
            for pj in range(0, 360, 30 if ti else 360):
                th, ph = math.radians(ti), math.radians(pj)
                A_ = (Aw * math.cos(th) + (o1 * math.cos(ph) + o2 * math.sin(ph)) * math.sin(th)).normalized(); u0 = A_.orthogonal().normalized()
                for k in range(72):
                    nw = Quaternion(A_, math.radians(k * 5)) @ u0
                    R = rahmen(A_, nw); W = C - R @ MI; hy = (R @ Vector((0, 1, 0))).normalized(); Ei = W - hy * Lf
                    hk = (R @ Nl).normalized().dot((auge - W).normalized())
                    cost = abs((Ei - S).length - Lu * 0.97) + (10 if hk > HKMAX else 0) + 0.0005 * ti
                    if best is None or cost < best[0]: best = (cost, A_, nw, hk)
        Aw = best[1]; print('AUTOACHSE', b, 'achse_godot', [round(x, 2) for x in b2g(Aw)], 'hk', round(best[3], 2), 'fehl_mm', round(best[0] * 1000, 1))
        n = None
    if n is None:
        # Handrolle um den Stiel so wählen, dass der Ellbogen aus der Handrichtung genau erreichbar ist (Handgelenk gerade)
        S = src[min(b, N - 1)]['S']; u0 = Aw.orthogonal().normalized(); best = None
        for k in range(72):
            nw = Quaternion(Aw, math.radians(k * 5)) @ u0
            R = rahmen(Aw, nw); W = C - R @ MI; hy = (R @ Vector((0, 1, 0))).normalized(); Ei = W - hy * Lf
            hk = (R @ Nl).normalized().dot((auge - W).normalized())
            cost = abs((Ei - S).length - Lu * 0.97) + (10 if hk > HKMAX else 0) + (0.08 * (1 - (R @ Nl).normalized().dot(pref)) if pref else 0)
            if best is None or cost < best[0]: best = (cost, nw, hk, k * 5)
        n = b2g(best[1]); print('AUTO', b, 'rolle', best[3], 'n_godot', [round(x, 2) for x in n], 'hk', round(best[2], 2), 'fehl_mm', round(best[0] * 1000, 1))
        R = rahmen(Aw, best[1])
    else:
        R = rahmen(Aw, g2b(n))
    K.append((b, C, R.to_quaternion()))
def ss(x): x = min(max(x, 0.0), 1.0); return x * x * (3 - 2 * x)
def lage(i):
    for k in range(len(K) - 1):
        b0, C0, Q0 = K[k]; b1, C1, Q1 = K[k + 1]
        if b0 <= i <= b1:
            u = (i - b0) / max(b1 - b0, 1)
            e_ = (os.environ.get('EASE', 's,a,d,s').split(',') + ['s'] * 9)[k]
            u = {'s': ss(u), 'a': u * u, 'd': 1 - (1 - u) ** 2, 'l': u}[e_]
            r0, r1 = C0 - S0, C1 - S0
            dq = r0.normalized().rotation_difference(r1.normalized())
            dirn = Quaternion().slerp(dq, u) @ r0.normalized()
            C = S0 + dirn * (r0.length + (r1.length - r0.length) * u)
            Q = Q0.slerp(Q1 if Q0.dot(Q1) >= 0 else -Q1, u)
            R = Q.to_matrix(); W = C - R @ MI
            return Matrix.Translation(W) @ R.to_4x4()
    b, C, Q = K[-1]; R = Q.to_matrix(); return Matrix.Translation(C - R @ MI) @ R.to_4x4()
zi = bpy.data.objects.new('ziel', None); sc.collection.objects.link(zi)
po = bpy.data.objects.new('pol', None); sc.collection.objects.link(po)
ad.action = None; nact = act.copy(); nact.name = CLIP + '_neu'
mess = []
for i in range(N):
    for pb in P: pb.matrix_basis = src[i]['vis'][pb.name]
    L = lage(i); pos = L.translation; rot = L.to_quaternion()
    zi.matrix_world = L
    hy = (rot.to_matrix() @ Vector((0, 1, 0))).normalized(); Ei = pos - hy * Lf
    mid = (src[i]['S'] + pos) / 2; po.location = Ei + (Ei - mid).normalized() * 0.3
    ik = P['lowerarm_r'].constraints.new('IK'); ik.target = zi; ik.chain_count = 2; ik.pole_target = po; ik.pole_angle = math.radians(-90)
    cr = P['hand_r'].constraints.new('COPY_ROTATION'); cr.target = zi
    bpy.context.view_layer.update()
    vis = {pb.name: arm.convert_space(pose_bone=pb, matrix=pb.matrix, from_space='POSE', to_space='LOCAL') for pb in P}
    P['lowerarm_r'].constraints.remove(ik); P['hand_r'].constraints.remove(cr)
    for pb in P: pb.matrix_basis = vis[pb.name]
    bpy.context.view_layer.update()
    hb = P['hand_r']; lb = P['lowerarm_r']
    tw = hb.matrix_basis.to_quaternion().to_swing_twist('Y')[1]
    while tw > math.pi: tw -= 2 * math.pi
    while tw < -math.pi: tw += 2 * math.pi
    if TW > 0 and abs(tw) > 1e-4:
        Hw = arm.matrix_world @ hb.matrix
        lb.matrix_basis = lb.matrix_basis @ Quaternion((0, 1, 0), tw * TW).to_matrix().to_4x4(); bpy.context.view_layer.update()
        hb.matrix = arm.matrix_world.inverted() @ Hw; bpy.context.view_layer.update()
    Hm = arm.matrix_world @ hb.matrix
    fa = (wp('hand_r') - wp('lowerarm_r')).normalized(); hyy = (Hm.to_3x3() @ Vector((0, 1, 0))).normalized()
    nw = (Hm.to_3x3() @ Nl).normalized()
    zur_kamera = (auge - Hm.translation).normalized()
    e = dict(bild=i, handgelenk_grad=round(math.degrees(fa.angle(hyy)), 1), luecke_mm=round((Hm.translation - pos).length * 1000, 1),
             dreh_abw_grad=round(math.degrees(Hm.to_quaternion().rotation_difference(rot).angle), 1),
             handflaeche_zur_kamera=round(nw.dot(zur_kamera), 2), verdrehung_grad=round(math.degrees(tw), 1),
             reichweite=round((pos - src[i]['S']).length / (Lu + Lf), 3))
    mess.append(e)
    for pb in P:
        if pb.name in ('upperarm_r', 'lowerarm_r', 'hand_r', 'clavicle_r'):
            pb.rotation_mode = 'QUATERNION'; ad.action = nact; pb.keyframe_insert('rotation_quaternion', frame=i, group=pb.name); ad.action = None
for x_ in bpy.data.actions: x_.use_fake_user = True
act.name = CLIP + '_alt'; nact.name = CLIP; ad.action = nact
neu = []
for i in range(N):
    setf(i); Hr = wm('hand_r'); Hl = wm('hand_l')
    c = Hr @ MI; ax = (Hr.to_3x3() @ AX).normalized()
    alt = bahn[i]
    neu.append(dict(mitte=[round(x, 5) for x in b2g(c - auge)], achse=[round(x, 5) for x in b2g(ax)], spitze=[round(x, 5) for x in b2g(c + ax * 0.35 - auge)],
                    handgelenk=[round(x, 5) for x in b2g(Hr.translation - auge)], handgelenk_l=[round(x, 5) for x in b2g(Hl.translation - auge)],
                    **({'mitte_l': alt['mitte_l']} if 'mitte_l' in alt else {})))
v = [0.0] + [(Vector(neu[i]['spitze']) - Vector(neu[i - 1]['spitze'])).length * 60 for i in range(1, N)]
clip['bahn'] = neu; clip['spitze_m_s'] = [round(x, 2) for x in v]
clip['gerechnet'] = True
clip['einhand_gerechnet'] = dict(beschreibung=__doc__.split('\n\n')[1].replace('\n', ' '), lagen=os.environ['LAGEN'], griff_mitte=list(MI), griff_achse=list(AX),
                                 messung=mess)
json.dump(d, open(OJS, 'w'), indent=1, ensure_ascii=False)
bpy.ops.wm.save_as_mainfile(filepath=OUT)
for m in mess: print('MESS', m)
print('SPITZE max', round(max(v), 2), 'bei', max(range(N), key=lambda i: v[i]))
