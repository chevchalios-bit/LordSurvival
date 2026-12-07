"""Linkes Handgelenk entlasten (Bild-QS: Seitneigung <= 25°, Streckung/Beugung <= 60°).
Die Hand wird um die Handflächenmitte gedreht (um die Handflächennormale gegen Seitneigung, um die Querachse gegen Beugung),
der Arm folgt per Zwei-Knochen-IK in der alten Ellbogenebene. Finger bleiben relativ zur Hand. Drehung über die Bilder geglättet.
Ellbogenschwenk allein hilft nicht (geprüft: Seitneigung 46,4° -> 46,0°).
Aufruf: python handgelenk_l.py -- <ein.blend> <aus.blend>"""
import bpy, sys, math, os
from mathutils import Vector, Matrix
args = sys.argv[sys.argv.index('--') + 1:]
SEIT_MAX = float(os.environ.get('SEIT_MAX', 20)); STRECK_MAX = float(os.environ.get('STRECK_MAX', 50))
bpy.ops.wm.open_mainfile(filepath=args[0])
t = bpy.data.objects['spieler']; W = t.matrix_world; Wi = W.inverted()
S = 'l'
KETTE = [f'upperarm_{S}', f'lowerarm_{S}', f'hand_{S}']
L1 = (t.data.bones[KETTE[1]].head_local - t.data.bones[KETTE[0]].head_local).length
L2 = (t.data.bones[KETTE[2]].head_local - t.data.bones[KETTE[1]].head_local).length


def rahmen(hw, ki, kp, km):
    y = (km - hw).normalized(); q = (ki - kp); q = (q - y * q.dot(y)).normalized(); n = q.cross(y)
    if S == 'l': n = -n
    return q, y, n


def winkel(hw, el, ki, kp, km):
    unter = (hw - el).normalized(); q, y, n = rahmen(hw, ki, kp, km)
    u = Vector((unter.dot(q), unter.dot(y), unter.dot(n)))
    return math.degrees(math.atan2(-u.z, u.y)), math.degrees(math.atan2(u.x, u.y))


def punkte():
    P = lambda n: W @ t.pose.bones[n].head
    return P(KETTE[0]), P(KETTE[1]), P(KETTE[2]), P(f'index_01_{S}'), P(f'pinky_01_{S}'), P(f'middle_01_{S}')


t.animation_data.action = None
for pb in t.pose.bones: pb.matrix_basis.identity()
bpy.context.view_layer.update()
R0 = winkel(*punkte()[2:3], *punkte()[1:2], *punkte()[3:]) if False else None
sh, el, hw, ki, kp, km = punkte(); R0 = winkel(hw, el, ki, kp, km)


def rel(st, se): return st - R0[0], se - R0[1]


def drehung(sh, el, hw, ki, kp, km, a_n, a_q):
    """Welt-Transform der Hand: Drehung um Handflächenmitte, a_n um Normale, a_q um Querachse (Grad)."""
    q, y, n = rahmen(hw, ki, kp, km)
    pc = (ki + kp) * 0.5 * 0.5 + hw * 0.5   # Handflächenmitte
    R = Matrix.Rotation(math.radians(a_n), 4, n) @ Matrix.Rotation(math.radians(a_q), 4, q)
    return Matrix.Translation(pc) @ R @ Matrix.Translation(-pc)


def bewerten(sh, el, hw, ki, kp, km, a_n, a_q):
    T = drehung(sh, el, hw, ki, kp, km, a_n, a_q)
    hw2, ki2, kp2, km2 = (T @ v for v in (hw, ki, kp, km))
    e2 = ik_ellbogen(sh, el, hw2)
    st, se = rel(*winkel(hw2, e2, ki2, kp2, km2))
    return st, se, e2, hw2, T


def ik_ellbogen(sh, el, wr):
    D = wr - sh; d = min(D.length, (L1 + L2) * 0.999); Dn = D.normalized()
    pv = el - sh; pv = (pv - Dn * pv.dot(Dn)).normalized()
    a = (L1 * L1 - L2 * L2 + d * d) / (2 * d); h = math.sqrt(max(0, L1 * L1 - a * a))
    return sh + Dn * a + pv * h


def kosten(st, se, a_n, a_q):
    return max(0, abs(se) - SEIT_MAX) ** 2 + max(0, abs(st) - STRECK_MAX) ** 2 + 0.05 * (a_n * a_n + a_q * a_q)


def swing(a, b):
    return a.normalized().rotation_difference(b.normalized()).to_matrix().to_4x4()


_NUR = os.environ.get('CLIPS', '')
for a in [x for x in bpy.data.actions if x.name.startswith('ego_') and (not _NUR or x.name.split('_', 2)[2] in _NUR.split(','))]:
    t.animation_data.action = a
    if a.slots: t.animation_data.action_slot = a.slots[0]
    f0, f1 = map(int, a.frame_range)
    wahl = []; vor = []
    for f in range(f0, f1 + 1):
        bpy.context.scene.frame_set(f)
        p = punkte(); st, se = rel(*winkel(p[2], p[1], *p[3:])); vor.append((st, se))
        best = (kosten(st, se, 0, 0), 0, 0)
        if abs(se) > SEIT_MAX or abs(st) > STRECK_MAX:
            for an in range(-56, 57, 2):
                for aq in range(-30, 31, 3):
                    st2, se2 = bewerten(*p, an, aq)[:2]
                    c = kosten(st2, se2, an, aq)
                    if c < best[0] - 1e-6: best = (c, an, aq)
        wahl.append(best[1:])
    # glätten: Maximum-Hüllkurve über 7 Bilder, dann Mittel über 9 (kein Springen, Spitzen bleiben erfasst)
    def glatt(v):
        h = [max(v[max(0, i - 3): i + 4], key=abs) for i in range(len(v))]
        return [sum(h[max(0, i - 4): i + 5]) / len(h[max(0, i - 4): i + 5]) for i in range(len(h))]
    gn = glatt([w[0] for w in wahl]); gq = glatt([w[1] for w in wahl])
    nach = []
    for i, f in enumerate(range(f0, f1 + 1)):
        bpy.context.scene.frame_set(f)
        p = punkte()
        if abs(gn[i]) < 0.3 and abs(gq[i]) < 0.3:
            nach.append(vor[i]); continue
        st2, se2, e2, hw2, T = bewerten(*p, gn[i], gq[i])
        sh, el, hw = p[0], p[1], p[2]
        alt = {n: W @ t.pose.bones[n].matrix for n in KETTE}
        up = Matrix.Translation(sh) @ swing(el - sh, e2 - sh) @ Matrix.Translation(-sh) @ alt[KETTE[0]]
        lo_car = up @ alt[KETTE[0]].inverted() @ alt[KETTE[1]]
        e_car = lo_car.translation
        lo = Matrix.Translation(e_car) @ swing(lo_car.to_3x3() @ Vector((0, 1, 0)), hw2 - e_car) @ Matrix.Translation(-e_car) @ lo_car
        ha = T @ alt[KETTE[2]]
        for n, m in zip(KETTE, (up, lo, ha)):
            pb = t.pose.bones[n]; pb.matrix = Wi @ m
            bpy.context.view_layer.update()
            pb.keyframe_insert('rotation_quaternion', frame=f)
        p2 = punkte(); nach.append(rel(*winkel(p2[2], p2[1], *p2[3:])))
    mv = max(abs(v[1]) for v in vor); mn = max(abs(v[1]) for v in nach)
    sv = max(abs(v[0]) for v in vor); sn = max(abs(v[0]) for v in nach)
    print('HGL', a.name, f'Seitneigung {mv:.1f} -> {mn:.1f}, Beugung/Streckung {sv:.1f} -> {sn:.1f}, Drehung max n {max(map(abs, gn)):.1f} q {max(map(abs, gq)):.1f}')
bpy.ops.wm.save_as_mainfile(filepath=args[1])
import shutil; shutil.copy(args[0].replace('.blend', '_bericht.json'), args[1].replace('.blend', '_bericht.json'))
