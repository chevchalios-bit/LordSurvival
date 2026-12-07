"""Ego-Schwungclips Nahkampf (Stiel) auf LS-Mensch v2.1, Arm-Übertragung wie ego_retarget.py der Regie.

1:1 aus der Quelle (bumstrum „crowbar animated“, CC BY 4.0): Handgelenkbahn relativ zur Schulter (auf unsere Armlänge
skaliert), Ellbogenrichtung (Pol), Handausrichtung (anatomischer Handrahmen Handgelenk/Zeige-/Mittel-/Kleinfinger).
Gerechnet: Zwei-Knochen-IK; Finger = freigegebener Stielgriff stiel_r; Stiel sitzt im Griffrahmen der rechten Hand.

python schwung2.py -- <quelle.glb> <aktion> <von> <bis> <griffe.blend> <ausgabe.blend> <clipname>
"""
import bpy, sys, os, json, math
from mathutils import Vector, Matrix, Quaternion

a = sys.argv[sys.argv.index('--') + 1:]
SRC, AKT, VON, BIS, BL, OUT, NAME = a[0], a[1], float(a[2]), float(a[3]), a[4], a[5], a[6]
BEID = False
FPS = 60
PFX = os.environ.get('SRC_PFX', 'R_')
K = dict(sh=PFX + 'arm', el=PFX + 'elbow', wr=PFX + 'wrist', ki=PFX + 'point1', km=PFX + 'middle1', kp=PFX + 'pink1')

def frame3(w, ki, km, kp):
    y = (km - w).normalized(); x = (ki - kp); x = (x - y * x.dot(y)).normalized(); z = x.cross(y)
    return Matrix((x, y, z)).transposed()

bpy.ops.wm.read_factory_settings(use_empty=True)
bpy.ops.import_scene.gltf(filepath=SRC)
sarm = [o for o in bpy.data.objects if o.type == 'ARMATURE'][0]
sarm.animation_data.action = bpy.data.actions[AKT]
src_fps = bpy.context.scene.render.fps
bn = {k: [b.name for b in sarm.pose.bones if b.name.startswith(v + '_')][0] for k, v in K.items()}
print('QUELLKNOCHEN', bn)
proben = []
n = int(round((BIS - VON) / src_fps * FPS)) + 1
for i in range(n):
    f = VON + i * src_fps / FPS
    bpy.context.scene.frame_set(int(math.floor(f)), subframe=f - math.floor(f)); bpy.context.view_layer.update()
    W = sarm.matrix_world
    proben.append({k: (W @ sarm.pose.bones[b].head).copy() for k, b in bn.items()})
SQ = Matrix(((-1, 0, 0), (0, 1, 0), (0, 0, 1))) if os.environ.get('SRC_RECHTS', '-x') == '-x' else Matrix.Identity(3)

# ---------- Ziel ----------
bpy.ops.wm.open_mainfile(filepath=BL)
ber = json.load(open(os.path.join(os.path.dirname(BL), 'griffe_bericht.json')))['griffe']
tgt = bpy.data.objects['spieler']; sc = bpy.context.scene
auge = bpy.data.objects['Augen'].matrix_world.translation.copy()
sgn = -1 if tgt.data.bones['hand_r'].head_local.x < 0 else 1
# Quelle: rechts = -X (bumstrum), vorn = -Y, oben = Z; Ziel: rechts = sgn*X, vorn = -Y
Mq = Matrix(((sgn, 0, 0), (0, 1, 0), (0, 0, 1))) @ SQ
tr = tgt.animation_data; tr.action = None
for t_ in list(tr.nla_tracks): tr.nla_tracks.remove(t_)
for pb in tgt.pose.bones: pb.matrix_basis = Matrix()
sc.frame_set(0); bpy.context.view_layer.update()
def wp(n): return tgt.matrix_world @ tgt.pose.bones[n].head
S = wp('upperarm_r'); Lu = tgt.pose.bones['upperarm_r'].length; Lf = tgt.pose.bones['lowerarm_r'].length
Hb = tgt.matrix_world @ tgt.pose.bones['hand_r'].matrix
Fl = Hb.to_3x3().inverted() @ frame3(wp('hand_r'), wp('index_01_r'), wp('middle_01_r'), wp('pinky_01_r'))   # Handrahmen im Handraum
g = ber['stiel_r']; m = Vector(g['mitte']); ax = Vector(g['achse']).normalized()
if ax.dot(Hb.inverted() @ wp('thumb_01_r') - m) < 0: ax = -ax

def finger_pose(t):
    tr.action = bpy.data.actions['ego_nahkampf_stiel_' + t]; sc.frame_set(0); bpy.context.view_layer.update()
    res = {pb.name: pb.matrix_basis.copy() for pb in tgt.pose.bones if pb.name.split('_')[0] in ('thumb', 'index', 'middle', 'ring', 'pinky') and pb.name.endswith('_' + t)}
    tr.action = None
    return res
FP = finger_pose('r')
for pb in tgt.pose.bones: pb.matrix_basis = Matrix()
# Gerechnet (gekennzeichnet): linker Arm aus der A-Pose locker neben den Körper (8° seitlich, 5° vor), Ellbogen 15° gebeugt
def arm_runter():
    def setz(n, ziel_r):
        pb = tgt.pose.bones[n]; bpy.context.view_layer.update()
        d = (pb.tail - pb.head).normalized(); q = d.rotation_difference(ziel_r)
        pb.matrix = Matrix.Translation(pb.head) @ q.to_matrix().to_4x4() @ Matrix.Translation(-pb.head) @ pb.matrix
        bpy.context.view_layer.update()
    aus_ = Vector((-sgn, 0, 0)); vor_ = Vector((0, -1, 0)); ab_ = Vector((0, 0, -1))
    setz('upperarm_l', (ab_ + aus_ * math.tan(math.radians(8)) + vor_ * math.tan(math.radians(5))).normalized())
    setz('lowerarm_l', (ab_ + aus_ * math.tan(math.radians(6)) + vor_ * math.tan(math.radians(20))).normalized())
    return {n: tgt.pose.bones[n].matrix_basis.copy() for n in ('upperarm_l', 'lowerarm_l')}
LARM = arm_runter()
ziel = bpy.data.objects.new('ziel_r', None); sc.collection.objects.link(ziel)
pol = bpy.data.objects.new('pol_r', None); sc.collection.objects.link(pol)
ik = tgt.pose.bones['lowerarm_r'].constraints.new('IK'); ik.target = ziel; ik.chain_count = 2; ik.pole_target = pol
ik.pole_angle = math.radians(float(os.environ.get('POL_WINKEL', '-90')))
cr = tgt.pose.bones['hand_r'].constraints.new('COPY_ROTATION'); cr.target = ziel
act = bpy.data.actions.new('ego_schwung_' + NAME); tr.action = act
mess = []; bahn = []
# Kameraraum Godot (rechts +X, oben +Y, Blick -Z), Ursprung Auge; Figur blickt in Blender nach -Y
gd = lambda v: [round(sgn * v.x, 5), round(v.z, 5), round(v.y, 5)]
for i, p in enumerate(proben):
    P = {k: Mq @ v for k, v in p.items()}
    Ls = (P['el'] - P['sh']).length + (P['wr'] - P['el']).length
    Wz = S + (P['wr'] - P['sh']) * ((Lu + Lf) / Ls)
    Ez = S + (P['el'] - P['sh']) * ((Lu + Lf) / Ls)
    R = frame3(P['wr'], P['ki'], P['km'], P['kp']) @ Fl.inverted()
    ziel.matrix_world = Matrix.Translation(Wz) @ R.to_4x4()
    pol.location = Ez + (Ez - (S + Wz) / 2).normalized() * 0.3
    for k_, M_ in FP.items(): tgt.pose.bones[k_].matrix_basis = M_
    for k_, M_ in LARM.items(): tgt.pose.bones[k_].matrix_basis = M_
    sc.frame_set(0); bpy.context.view_layer.update()
    vis = {pb.name: tgt.convert_space(pose_bone=pb, matrix=pb.matrix, from_space='POSE', to_space='LOCAL') for pb in tgt.pose.bones}
    hb = tgt.matrix_world @ tgt.pose.bones['hand_r'].matrix
    fa = (wp('hand_r') - wp('lowerarm_r')).normalized(); hy = (hb.to_3x3() @ Vector((0, 1, 0))).normalized()
    # Handgelenkwinkel gegen den Ruhewinkel der Figur (Hand gerade = 0)
    mess.append(dict(luecke_mm=round((hb.translation - Wz).length * 1000, 1), reichweite=round((Wz - S).length / (Lu + Lf), 3),
                     handgelenk_grad=round(math.degrees(fa.angle(hy)), 1)))
    c = hb @ m; A = (hb.to_3x3() @ ax).normalized()
    bahn.append(dict(mitte=gd(c - auge), achse=gd(A), spitze=gd(c + A * 0.5 - auge), handgelenk=gd(hb.translation - auge)))
    for pb in tgt.pose.bones:
        pb.matrix_basis = vis[pb.name]
    ik.mute = True; cr.mute = True
    for pb in tgt.pose.bones:
        if pb.name.split('_')[0] in ('upperarm', 'lowerarm', 'hand', 'thumb', 'index', 'middle', 'ring', 'pinky') and pb.name.endswith('_r'):
            pb.rotation_mode = 'QUATERNION'; pb.keyframe_insert('rotation_quaternion', frame=i, group=pb.name)
        elif pb.name in LARM and i == 0:
            pb.rotation_mode = 'QUATERNION'; pb.keyframe_insert('rotation_quaternion', frame=0, group=pb.name)
    ik.mute = False; cr.mute = False
tgt.pose.bones['lowerarm_r'].constraints.remove(ik); tgt.pose.bones['hand_r'].constraints.remove(cr)
act.use_fake_user = True
# Ruhewinkel des Handgelenks der Figur (Unterarm- gegen Handknochen bei Grundpose) abziehen
for pb in tgt.pose.bones: pb.matrix_basis = Matrix()
tr.action = None; sc.frame_set(0); bpy.context.view_layer.update()
hy0 = (tgt.matrix_world.to_3x3() @ (tgt.pose.bones['hand_r'].matrix.to_3x3() @ Vector((0, 1, 0)))).normalized()
w0 = math.degrees((wp('hand_r') - wp('lowerarm_r')).normalized().angle(hy0))
for e in mess: e['handgelenk_grad_netto'] = round(abs(e['handgelenk_grad'] - w0), 1)
tr.action = act
v = [0.0] + [(Vector(bahn[i]['spitze']) - Vector(bahn[i - 1]['spitze'])).length * FPS for i in range(1, len(bahn))]
treffer = max(range(len(v)), key=lambda i: v[i])
json.dump(dict(clip='ego_schwung_' + NAME, quelle=os.path.basename(SRC), aktion=AKT, quell_bilder=[VON, BIS], quell_fps=src_fps, fps=FPS,
               dauer_s=round((len(bahn) - 1) / FPS, 3), treffer_s=round(treffer / FPS, 3), treffer_bild=treffer, handgelenk_ruhewinkel_figur_grad=round(w0, 1),
               spitze_max_m_s=round(max(v), 2), spitze_m_s=[round(x, 2) for x in v], raum='Kameraraum Godot (x rechts, y oben, -z vorn), Meter, Ursprung Auge; spitze = 0,5 m längs Stiel zur Daumenseite',
               bahn=bahn, messung=mess), open(OUT.replace('.blend', f'_{NAME}.json'), 'w'), indent=1)
print('MESS max', {k: max(e[k] for e in mess) for k in mess[0]}, 'min', {k: min(e[k] for e in mess) for k in mess[0]})
print('TREFFER', treffer, round(treffer / FPS, 3), 'spitze', round(max(v), 2), 'bilder', len(bahn), 'ruhewinkel', round(w0, 1))
bpy.ops.wm.save_as_mainfile(filepath=OUT)
print('OK')
