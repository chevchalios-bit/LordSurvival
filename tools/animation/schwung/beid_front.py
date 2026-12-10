"""Beidhänder-Schwungclip frontal (gerechnet, gekennzeichnet): Ruhe aus der Quelle, Ausholen über die rechte Schulter, Schlag aufs Fadenkreuz.

Nimmt ego_schwung_beidhaendig aus ego_nahkampf_schwung.glb (Quelle CMU 79_01, Arme 1:1) und ersetzt um den
Treffmoment die Handlagen durch eine Trefferpose: Stiel zeigt vom Griff der rechten Hand vor/oben auf das
Fadenkreuz (Kopf der Waffe KOPF m vor dem Griff auf der Blicklinie), rechte Hand im Hammergriff mit Handrücken
zur Kamera (Daumen oben, Handfläche nach links/unten, PRON Grad), linke Hand GL m tiefer am Stiel.
Ellbogen aus der Handrichtung (Handgelenk gerade), Unterarmdrehung je zur Hälfte auf Unterarm und Handgelenk.
Überblendung: Quelle -> Treffer ab Bild T-EIN (smoothstep), halten bis T+HALT, zurück bis T+AUS.

python treffer_pron.py -- <glb> <json> <aus.blend> <aus.json>
Env: T (Bild, 40) EIN (14) HALT (3) AUS (12) KOPF (0.40) GR (Griff rechts Godot "0.08,-0.28,-0.42")
     PRON (30) PRONL (20) GL (0.19) TWIST_ANTEIL (0.5)
"""
import bpy, sys, json, math, os
from mathutils import Vector, Matrix, Quaternion
a = sys.argv[sys.argv.index('--') + 1:]
GLB, JS, OUT, OJS = a[:4]
E = lambda k, d: float(os.environ.get(k, d))
T = int(E('T', 40)); EIN = int(E('EIN', 14)); HALT = int(E('HALT', 3)); AUS = int(E('AUS', 12))
KOPF = E('KOPF', 0.40); PRON = math.radians(E('PRON', 15)); PRONL = math.radians(E('PRONL', 15)); GL = E('GL', 0.19)
TW = E('TWIST_ANTEIL', 0.5)
POL = [float(x) for x in os.environ.get('POL', '0.10,-0.22,0.12').split(',')]
GR = [float(x) for x in os.environ.get('GR', '0.10,-0.20,-0.42').split(',')]
CLIP = 'ego_schwung_beidhaendig'

bpy.ops.wm.read_factory_settings(use_empty=True)
sc = bpy.context.scene; sc.render.fps = 60; sc.render.fps_base = 1
bpy.ops.import_scene.gltf(filepath=GLB)
arm = bpy.data.objects['spieler']; ad = arm.animation_data
for t_ in list(ad.nla_tracks): ad.nla_tracks.remove(t_)
act = bpy.data.actions[CLIP]; ad.action = act
d = json.load(open(JS)); clip = d['clips'][CLIP]; bahn = clip['bahn']; N = len(bahn)
f0, f1 = act.frame_range; print('BILDER', N, 'action', f0, f1)
P = arm.pose.bones
def setf(i): sc.frame_set(i); bpy.context.view_layer.update()
def wm(n): return arm.matrix_world @ P[n].matrix
def wp(n): return arm.matrix_world @ P[n].head
setf(0)
sgn = -1 if wp('hand_r').x < 0 else 1
def b2g(v): return Vector((sgn * v.x, v.z, v.y))
def g2b(g): return Vector((sgn * g[0], g[2], g[1]))
# Auge je Bild aus Handgelenk-Bahn (Prüfung der Abbildung)
augen = []
for i in range(N):
    setf(i); augen.append(wp('hand_r') - g2b(bahn[i]['handgelenk']))
auge = sum(augen, Vector()) / N
streu = max((x - auge).length for x in augen)
print('AUGE', tuple(round(c, 4) for c in auge), 'streuung_mm', round(streu * 1000, 2))
assert streu < 0.003, 'Abbildung Godot<->Blender passt nicht'
# Griffrahmen in Handknochen (aus Bild 0, Prüfung über alle Bilder)
def grip_local(i, s):
    setf(i); H = wm('hand_' + s); Hi = H.inverted()
    b = bahn[i]
    c = auge + g2b(b['mitte' if s == 'r' else 'mitte_l'])
    return Hi @ c
Cl_r = grip_local(0, 'r')
setf(0); Al_r = (wm('hand_r').to_3x3().inverted() @ g2b(bahn[0]['achse'])).normalized()
abw = max((grip_local(i, 'r') - Cl_r).length for i in range(N))
print('GRIFF_R lokal', tuple(round(c, 4) for c in Cl_r), 'achse', tuple(round(c, 3) for c in Al_r), 'abw_mm', round(abw * 1000, 2))
Cl_l = grip_local(0, 'l')
# Achse links im Handrahmen: Stiel = rechte Achse (beide Daumen zum Kopf)
setf(0); Al_l = (wm('hand_l').to_3x3().inverted() @ g2b(bahn[0]['achse'])).normalized()
def palm_local(s):
    setf(0); H = wm('hand_' + s); Hi = H.inverted()
    i1, p1, m1, m3 = (Hi @ wp(n + '_' + s) for n in ('index_01', 'pinky_01', 'middle_01', 'middle_03'))
    n = (i1 - p1).cross(m1 - Hi @ wp('hand_' + s)).normalized()
    if n.dot(m3 - m1) < 0: n = -n          # Finger krümmen sich zur Handfläche
    return n
Nl = {'r': palm_local('r'), 'l': palm_local('l')}
print('HANDFLAECHE lokal', {s: tuple(round(c, 3) for c in v) for s, v in Nl.items()})

# Quelle je Bild
Lf = {s: P['lowerarm_' + s].length for s in 'rl'}; Lu = {s: P['upperarm_' + s].length for s in 'rl'}
src = []; src_tw = []
for i in range(N):
    setf(i)
    src.append({s: dict(H=wm('hand_' + s).copy(), E=wp('lowerarm_' + s).copy(), S=wp('upperarm_' + s).copy()) for s in 'rl'})
    src[-1]['vis'] = {pb.name: pb.matrix_basis.copy() for pb in P}
    src_tw.append({s: P['hand_' + s].matrix_basis.to_quaternion().to_swing_twist('Y')[1] for s in 'rl'})

# ---- Frontaler Schlag (gerechnet): Schlüssellagen als starre Drehung von Händen+Stiel um die Querachse ----
rechts = Vector((sgn, 0, 0)); oben = Vector((0, 0, 1)); vorn = Vector((0, -1, 0))
Cr = auge + g2b(GR)
q = Cr - auge; qv = q.dot(vorn); qs = q - vorn * qv; tt = qv + math.sqrt(max(KOPF ** 2 - qs.length_squared, 1e-6))
Pk = auge + vorn * tt; A_t = (Pk - Cr).normalized()
def rahmen(Al, Nloc, Aw, Nw):
    Nw = (Nw - Aw * Nw.dot(Aw)).normalized(); Nloc = (Nloc - Al * Nloc.dot(Al)).normalized()
    Lm = Matrix((Al, Nloc, Al.cross(Nloc))).transposed(); Wm = Matrix((Aw, Nw, Aw.cross(Nw))).transposed()
    return Wm @ Lm.transposed()
Nr_w = -oben * math.cos(PRON) - rechts * math.sin(PRON)
Nl_w = oben * math.cos(PRONL) + rechts * math.sin(PRONL)
R_t = {'r': rahmen(Al_r, Nl['r'], A_t, Nr_w), 'l': rahmen(Al_l, Nl['l'], A_t, Nl_w)}
C_t = {'r': Cr, 'l': Cr - A_t * GL}
DREH = auge + g2b([float(x) for x in os.environ.get('DREHPUNKT', '0.12,-0.05,0.05').split(',')])
KNICK = E('KNICK', 0.35)       # Handgelenk-Spannen: Stiel dreht beim Ausholen um (1+KNICK) mal so weit
def lage(theta):
    """theta (Grad) = Drehung um die Querachse gegenüber dem Treffer (+ = nach oben/hinten)."""
    Rg = Matrix.Rotation(math.radians(theta), 3, rechts)       # Arme um den Drehpunkt
    Rs = Matrix.Rotation(math.radians(theta * KNICK), 3, rechts)  # zusätzlich Stiel/Hände ums Handgelenk
    out = {}
    for s in 'rl':
        C = DREH + Rg @ (C_t[s] - DREH)
        # Stiel zusätzlich um die rechte Griffmitte drehen
        Cr_ = DREH + Rg @ (C_t['r'] - DREH)
        C = Cr_ + Rs @ (C - Cr_)
        R = Rs @ Rg @ R_t[s]
        W = C - R @ (Cl_r if s == 'r' else Cl_l)
        out[s] = Matrix.Translation(W) @ R.to_4x4()
    return out
TH_AUS = E('TH_AUS', 105); TH_DURCH = E('TH_DURCH', -40)
B_AUS = int(E('B_AUS', 30)); B_DURCH = int(E('B_DURCH', 46)); B_RUECK = int(E('B_RUECK', 57))
def ss(x): x = min(max(x, 0.0), 1.0); return x * x * (3 - 2 * x)
def theta_bei(i):
    if i <= B_AUS: return TH_AUS
    if i <= T:   # beschleunigen: ease-in (quadratisch)
        u = (i - B_AUS) / (T - B_AUS); return TH_AUS + (0 - TH_AUS) * u * u
    if i <= B_DURCH:  # Durchziehen, abbremsen
        u = (i - T) / (B_DURCH - T); return TH_DURCH * (1 - (1 - u) ** 2)
    return TH_DURCH
def ziel(i):
    """Handlagen je Bild: Ruhe(Quelle) -> Ausholen (Mischung) -> gerechneter Schlag -> Rücklauf (Mischung zur Ruhe)."""
    L = lage(theta_bei(i))
    TH_START = E('TH_START', -15)
    if os.environ.get('FAMILIE', '1') == '1':
        # ganzer Clip in derselben Griffrolle: Start/Ende = tiefe Vorhalte (TH_START), Überblendung zur Ruhe macht der WeaponRig
        if i < B_AUS: return {s: (*(lambda M: (M.translation, M.to_quaternion()))(lage(TH_START + (TH_AUS - TH_START) * ss(i / B_AUS))[s]), 1.0) for s in 'rl'}
        if i > B_DURCH: return {s: (*(lambda M: (M.translation, M.to_quaternion()))(lage(TH_DURCH + (TH_START - TH_DURCH) * ss((i - B_DURCH) / (B_RUECK - B_DURCH)))[s]), 1.0) for s in 'rl'}
    if i < B_AUS:
        w = ss(i / B_AUS); Q = {s: src[0][s]['H'] for s in 'rl'}
    elif i > B_DURCH:
        w = 1 - ss((i - B_DURCH) / (B_RUECK - B_DURCH)); Q = {s: src[min(i, N - 1)][s]['H'] for s in 'rl'}
        Q = {s: src[N - 1][s]['H'] for s in 'rl'}
    else:
        w = 1.0; Q = L
    out = {}
    for s in 'rl':
        pos = Q[s].translation.lerp(L[s].translation, w)
        rot = Q[s].to_quaternion().slerp(L[s].to_quaternion(), w)
        out[s] = (pos, rot, w)
    return out
treff = lage(0)
print('SCHULTER_godot', {s: [round(x, 3) for x in b2g(src[0][s]['S'] - auge)] for s in 'rl'})
print('TREFFER kopf_godot', [round(x, 3) for x in b2g(Pk - auge)], 'achse_godot', [round(x, 3) for x in b2g(A_t)])
for th in (TH_AUS, 50, 0, TH_DURCH):
    L = lage(th); c = L['r'] @ Cl_r
    print('LAGE', th, 'griff_r_godot', [round(x, 3) for x in b2g(c - auge)], 'kopf', [round(x, 3) for x in b2g(c + (L['r'].to_3x3() @ Al_r).normalized() * KOPF - auge)],
          'reichweite', {s: round((L[s].translation - src[0][s]['S']).length / (Lu[s] + Lf[s]), 3) for s in 'rl'})
def gewicht(i): return 1.0
# IK-Aufbau
objs = {}
for s in 'rl':
    zi = bpy.data.objects.new('ziel_' + s, None); sc.collection.objects.link(zi)
    po = bpy.data.objects.new('pol_' + s, None); sc.collection.objects.link(po)
    objs[s] = (zi, po)
ad.action = None
nact = act.copy(); nact.name = CLIP + '_neu'
mess = []
for i in range(N):
    Z = ziel(i); w = Z['r'][2]
    for pb in P: pb.matrix_basis = src[i]['vis'][pb.name]
    cons = []
    for s in 'rl':
        pos, rot, _ = Z[s]
        zi, po = objs[s]; zi.matrix_world = Matrix.Translation(pos) @ rot.to_matrix().to_4x4()
        # Ellbogen: Quelle -> aus Handrichtung (gerade Handgelenk)
        aus = rechts if s == 'r' else -rechts
        pg = POL; Ei = pos + aus * pg[0] + oben * pg[1] - vorn * pg[2]
        if os.environ.get('POLMODUS') == 'hand':
            hy = (rot.to_matrix() @ Vector((0, 1, 0))).normalized(); Ei = pos - hy * Lf[s]
        Em = src[i][s]['E'].lerp(Ei, w if os.environ.get('POL_QUELLE') == '1' else 1.0)
        mid = (src[i][s]['S'] + pos) / 2; po.location = Em + (Em - mid).normalized() * 0.3
        ik = P['lowerarm_' + s].constraints.new('IK'); ik.target = zi; ik.chain_count = 2; ik.pole_target = po; ik.pole_angle = math.radians(-90)
        cr = P['hand_' + s].constraints.new('COPY_ROTATION'); cr.target = zi
        cons += [(P['lowerarm_' + s], ik), (P['hand_' + s], cr)]
    bpy.context.view_layer.update()
    vis = {pb.name: arm.convert_space(pose_bone=pb, matrix=pb.matrix, from_space='POSE', to_space='LOCAL') for pb in P}
    for pb, c in cons: pb.constraints.remove(c)
    for pb in P: pb.matrix_basis = vis[pb.name]
    bpy.context.view_layer.update()
    e = {'bild': i, 'w': round(w, 3)}
    for s in 'rl':
        # Unterarmdrehung aufteilen: Verdrehung Hand gegen Unterarm um Unterarmachse, Anteil TW in den Unterarm
        hb = P['hand_' + s]; lb = P['lowerarm_' + s]
        qh = hb.matrix_basis.to_quaternion()
        tw = qh.to_swing_twist('Y')[1]; tw0 = src_tw[i][s]
        while tw - tw0 > math.pi: tw -= 2 * math.pi
        while tw - tw0 < -math.pi: tw += 2 * math.pi
        e['quelle_grad_' + s] = round(math.degrees(tw0), 1)
        e['verdrehung_grad_' + s] = round(math.degrees(tw), 1)
        tw = tw * TW
        if TW > 0 and abs(tw) > 1e-4:
            Hw = arm.matrix_world @ hb.matrix
            lb.matrix_basis = lb.matrix_basis @ Quaternion((0, 1, 0), tw * TW).to_matrix().to_4x4()
            bpy.context.view_layer.update()
            hb.matrix = arm.matrix_world.inverted() @ Hw          # Hand bleibt in Weltlage
            bpy.context.view_layer.update()
        H = arm.matrix_world @ hb.matrix
        fa = (wp('hand_' + s) - wp('lowerarm_' + s)).normalized(); hy = (H.to_3x3() @ Vector((0, 1, 0))).normalized()
        e['handgelenk_grad_' + s] = round(math.degrees(fa.angle(hy)), 1)
        zi = objs[s][0].matrix_world
        e['luecke_mm_' + s] = round((H.translation - zi.translation).length * 1000, 1)
        e['dreh_abw_grad_' + s] = round(math.degrees(H.to_quaternion().rotation_difference(zi.to_quaternion()).angle), 1)
        u_ = (wp('lowerarm_' + s) - wp('upperarm_' + s)).normalized(); f_ = (wp('hand_' + s) - wp('lowerarm_' + s)).normalized()
        h_ = u_.cross(f_); h_ = (h_ - f_ * h_.dot(f_)).normalized() * (1 if s == 'r' else -1)
        i1_, p1_, m1_, m3_ = (wp(n_ + '_' + s) for n_ in ('index_01', 'pinky_01', 'middle_01', 'middle_03'))
        n_ = (i1_ - p1_).cross(m1_ - wp('hand_' + s)).normalized()
        if n_.dot(m3_ - m1_) < 0: n_ = -n_
        n_ = (n_ - f_ * n_.dot(f_)).normalized()
        e['pron_grad_' + s] = round(math.degrees(math.atan2(f_.dot(h_.cross(n_)), h_.dot(n_))), 1)
        e['rest_unterarm_hand_grad_' + s] = round(math.degrees(hb.matrix_basis.to_quaternion().to_swing_twist('Y')[1]), 1)
    mess.append(e)
    for pb in P:
        if pb.name.split('_')[0] in ('upperarm', 'lowerarm', 'hand') and pb.name[-2:] in ('_r', '_l'):
            pb.rotation_mode = 'QUATERNION'
            ad.action = nact; pb.keyframe_insert('rotation_quaternion', frame=i, group=pb.name); ad.action = None
# Neuen Clip übernehmen
for x_ in bpy.data.actions: x_.use_fake_user = True
act.name = CLIP + '_alt'; nact.name = CLIP
ad.action = nact
# Bahn neu
neu = []
for i in range(N):
    setf(i)
    Hr = wm('hand_r'); Hl = wm('hand_l')
    c = Hr @ Cl_r; ax = (Hr.to_3x3() @ Al_r).normalized(); cl = Hl @ Cl_l
    neu.append(dict(mitte=[round(x, 5) for x in b2g(c - auge)], achse=[round(x, 5) for x in b2g(ax)], spitze=[round(x, 5) for x in b2g(c + ax * 0.35 - auge)],
                    handgelenk=[round(x, 5) for x in b2g(Hr.translation - auge)], mitte_l=[round(x, 5) for x in b2g(cl - auge)],
                    handgelenk_l=[round(x, 5) for x in b2g(Hl.translation - auge)]))
v = [0.0] + [(Vector(neu[i]['spitze']) - Vector(neu[i - 1]['spitze'])).length * 60 for i in range(1, N)]
clip['bahn'] = neu; clip['spitze_m_s'] = [round(x, 2) for x in v]; clip['spitze_max_m_s'] = round(max(v), 2)
clip['treffer_pron'] = dict(gerechnet=True, modus='frontal', th_aus=TH_AUS, th_durch=TH_DURCH, knick=KNICK, bilder_aus_durch_rueck=[B_AUS, B_DURCH, B_RUECK], beschreibung=__doc__.split('\n\n')[1].replace('\n', ' '), treffer_bild=T, ein=EIN, halten=HALT, aus=AUS,
                            kopf_m=KOPF, griff_rechts_godot=GR, pron_grad=math.degrees(PRON), pron_l_grad=math.degrees(PRONL), griff_l_m=GL,
                            kopf_godot=[round(x, 3) for x in b2g(Pk - auge)], messung=[m for m in mess if m])
alt = clip.get('messung')
json.dump(d, open(OJS, 'w'), indent=1, ensure_ascii=False)
bpy.ops.wm.save_as_mainfile(filepath=OUT)
for m in mess:
    if m: print('MESS', m)
print('SPITZE v_treffer', round(v[T], 2), 'max', round(max(v), 2), 'bei', max(range(N), key=lambda i: v[i]))
