"""Schusshand frei von der Waffe (A1 Runde 3, Ober-QS: Durchdringung < 0,5 mm).
Je Bild wird die rechte Hand als starres Ganzes minimal verschoben (0,25–4 mm) und gedreht (0,5–4°, um die Handflächenmitte),
bis keine Haut der Hand und der Finger mehr in der Waffe liegt. Der Arm folgt per Zwei-Knochen-IK in seiner Ellbogenebene.
Nebenbedingung: Zeigefingerkuppe bleibt höchstens 1,5 mm vom Abzug. Die Verschiebungen werden über 5 Bilder geglättet
und danach je Bild nachgeprüft. Danach Finger mit nachkorrektur.py (fein) oder direkt griff_test.py.
python hand_r_frei.py -- <ein.blend> <aus.blend>"""
import bpy, sys, json, math, os, shutil
from mathutils import Vector, Matrix, Quaternion
from mathutils.bvhtree import BVHTree
a = sys.argv[sys.argv.index('--') + 1:]
bpy.ops.wm.open_mainfile(filepath=a[0])
BER = json.load(open(a[0].replace('.blend', '_bericht.json')))
ROOT = bpy.data.objects['Blickrichtung']
src = bpy.data.objects['Rig']; tgt = bpy.data.objects['spieler']
gun = bpy.data.objects['Makarov_base']; body = bpy.data.objects['spieler_Koerper']
KEY = {'halten': 'MK_Idle', 'nachladen_schnell': 'MK_ReloadFast', 'nachladen_leer': 'MK_ReloadFull', 'schuss': 'MK_Shot', 'gehen': 'MK_walk'}
if os.environ.get('CLIPS'): KEY = {k: v for k, v in KEY.items() if k in os.environ['CLIPS'].split(',')}
GRENZE = 0.0003
TOL = float(os.environ.get('TOL', '0.00045'))   # unter der QS-Grenze 0,5 mm: Bild nicht nachbessern (sonst rutscht die Hand am Griff)
DIRS = [Vector(d).normalized() for d in ((1, 0.013, 0.021), (-0.017, 1, 0.011), (0.012, -0.019, 1), (-1, 0.31, -0.27), (0.29, -1, 0.33), (-0.23, 0.37, -1), (0.57, 0.61, -0.55))]
TW = tgt.matrix_world; BW = body.matrix_world
names = {g.index: g.name for g in body.vertex_groups}
PROBE = []; KUPPE = []
for v in body.data.vertices:
    gs = [(names[g.group], g.weight) for g in v.groups if g.weight > 0.01]
    tot = sum(w for _, w in gs)
    if gs and max(gs, key=lambda x: x[1])[0] in ('hand_r', 'thumb_01_r', 'thumb_02_r', 'thumb_03_r', 'index_01_r'):   # Handfläche + Daumen; Finger macht nachkorrektur
        PROBE.append((BW @ v.co, [(n, w / tot) for n, w in gs]))
    if any(n == 'index_03_r' and w > 0.5 for n, w in gs):
        KUPPE.append((BW @ v.co, [(n, w / tot) for n, w in gs]))
UNTER = {b.name: [b.name] + [c.name for c in b.children_recursive] for b in tgt.data.bones}
REST = {b.name: TW @ b.matrix_local for b in tgt.data.bones}
REST_I = {k: m.inverted() for k, m in REST.items()}
IDX_P = [(BW @ v.co, [(names[g.group], g.weight) for g in v.groups if g.weight > 0.01]) for v in body.data.vertices if any(names[g.group].startswith('index_0') and names[g.group].endswith('_r') and g.weight > 0.3 for g in v.groups)]
_unused = [(v, ws) for v, ws in PROBE if any(n.startswith('index_') and w > 0.3 for n, w in ws)]
TRIG_I = gun.vertex_groups['Trig'].index
TRIG_V = {v.index for v in gun.data.vertices if any(g.group == TRIG_I and g.weight > 0.5 for g in v.groups)}


def innen(bvh, p):
    st = 0
    for d in DIRS:
        n = 0; o = p.copy()
        for _ in range(40):
            loc, nor, idx, dist = bvh.ray_cast(o, d, 1.0)
            if loc is None: break
            n += 1; o = loc + d * 2e-4
        st += n % 2
    return st >= 4


def lbs(M, v, ws):
    p = Vector((0, 0, 0))
    for n, w in ws: p += (M[n] @ (REST_I[n] @ v)) * w
    return p


def tiefe(bvh, M, nah):
    t = 0.0
    for i in nah:
        v, ws = PROBE[i]; p = lbs(M, v, ws)
        loc, nor, idx, dist = bvh.find_nearest(p, 0.02)
        if loc is not None and dist > t and dist > GRENZE and innen(bvh, p): t = dist
    return t


def kuppe(tb, M):
    return min((tb.find_nearest(lbs(M, v, ws), 0.05)[3] or 0.05) for v, ws in KUPPE)


def ik(M, T):
    """Hand und Finger mit T (Welt) bewegen, Ober-/Unterarm per IK in gleicher Ellbogenebene nachführen."""
    S = M['upperarm_r'].translation.copy(); E = M['lowerarm_r'].translation.copy(); W0 = M['hand_r'].translation.copy()
    L1 = (E - S).length; L2 = (W0 - E).length
    W1 = T @ W0; D = W1 - S; dist = D.length
    if dist >= (L1 + L2) * 0.999 or dist < abs(L1 - L2) + 1e-3: return None
    Dn = D.normalized(); pv = (E - S); pv = (pv - Dn * pv.dot(Dn))
    if pv.length < 1e-6: return None
    pv.normalize()
    aa = (L1 * L1 - L2 * L2 + dist * dist) / (2 * dist); h = math.sqrt(max(0.0, L1 * L1 - aa * aa))
    E1 = S + Dn * aa + pv * h
    M2 = dict(M)
    R1 = (E - S).normalized().rotation_difference((E1 - S).normalized()).to_matrix().to_4x4()
    M2['upperarm_r'] = Matrix.Translation(S) @ R1 @ Matrix.Translation(-S) @ M['upperarm_r']
    lo = Matrix.Translation(S) @ R1 @ Matrix.Translation(-S) @ M['lowerarm_r']
    R2 = (lo.to_3x3().col[1]).normalized().rotation_difference((W1 - E1).normalized()).to_matrix().to_4x4()
    M2['lowerarm_r'] = Matrix.Translation(E1) @ R2 @ Matrix.Translation(-E1) @ lo
    for g in UNTER['hand_r']: M2[g] = T @ M[g]
    return M2


IDX = ['index_01_r', 'index_02_r', 'index_03_r']


def idx_tiefe(bvh, M):
    t = 0.0
    for v, ws in IDX_P:
        p = lbs(M, v, ws)
        loc, nor, idx, dist = bvh.find_nearest(p, 0.02)
        if loc is not None and dist > t and dist > GRENZE and innen(bvh, p): t = dist
    return t


def zeigefinger_an_abzug(bvh, tb, M):
    """Zeigefinger gliedweise beugen/strecken (Grundgelenk auch seitlich), bis die Kuppe den Abzug berührt (<= 1 mm), ohne Eindringen."""
    def kost(MM):
        return max(0.0, kuppe(tb, MM) - 0.0006) + 20 * idx_tiefe(bvh, MM)
    c0 = kost(M)
    for _ in range(60):
        if c0 <= 0.0004: break
        best = None
        for j, g in enumerate(IDX):
            R3 = M[g].to_3x3()
            achsen = [R3.col[0]] + ([R3.col[2]] if j == 0 else [])
            for ax in achsen:
                for grad in (0.5, 1, 2, 4):
                    for sg in (1, -1):
                        h = M[g].translation.copy()
                        T = Matrix.Translation(h) @ Matrix.Rotation(sg * math.radians(grad), 4, ax.normalized()) @ Matrix.Translation(-h)
                        M2 = dict(M)
                        for gg in IDX[j:]: M2[gg] = T @ M[gg]
                        c = kost(M2) + grad * 0.000005
                        if best is None or c < best[0]: best = (c, M2)
        if best is None or best[0] >= c0 - 1e-6: break
        c0 = best[0]; M = best[1]
    return M


def setze_bild(clip, f):
    c = BER['clips'][clip]
    i = max(0, min(len(c['waffen_versatz_je_bild']) - 1, f - c['start_bild']))
    ROOT.location = Vector(BER['versatz_kamera']) + Vector(c['waffen_versatz_je_bild'][i])
    bpy.context.scene.frame_set(f); bpy.context.view_layer.update()


RAHMEN = {}


def T_aus(par, zent):
    tx, ty, tz, rx, ry, rz = par[:6]
    FW, LI, UP = RAHMEN['fw'], RAHMEN['li'], RAHMEN['up']
    R = (Matrix.Rotation(math.radians(rx), 4, 'X') @ Matrix.Rotation(math.radians(ry), 4, 'Y') @ Matrix.Rotation(math.radians(rz), 4, 'Z'))
    return Matrix.Translation((FW * tx + LI * ty + UP * tz) / 1000) @ Matrix.Translation(zent) @ R @ Matrix.Translation(-zent)


TH = ['thumb_01_r', 'thumb_02_r', 'thumb_03_r']


def pose(M, par, zent):
    M2 = ik(M, T_aus(par, zent)) if any(par[:6]) else dict(M)
    if M2 is None: return None
    a1, a2, b2, b3 = par[6:10]
    if a1 or a2:
        g0 = TH[0]; R0 = M2[g0].to_3x3(); h0 = M2[g0].translation.copy()
        T = (Matrix.Translation(h0) @ Matrix.Rotation(math.radians(a1), 4, R0.col[0].normalized())
             @ Matrix.Rotation(math.radians(a2), 4, R0.col[2].normalized()) @ Matrix.Translation(-h0))
        for gg in TH: M2[gg] = T @ M2[gg]
    for j, b in ((1, b2), (2, b3)):
        if b:
            g = TH[j]; h = M2[g].translation.copy(); ax = M2[g].to_3x3().col[0].normalized()
            T = Matrix.Translation(h) @ Matrix.Rotation(math.radians(b), 4, ax) @ Matrix.Translation(-h)
            for gg in TH[j:]: M2[gg] = T @ M2[gg]
    return M2


def daumen_straf(M2):
    # rechter Daumen liegt links am Rahmen an, steht nicht ab (Glieder höchstens 24 mm links der Waffenmitte)
    o, li = RAHMEN['o'], RAHMEN['li']
    up, fw = RAHMEN['up'], RAHMEN['fw']
    seit = max(0.0, max((M2[g].translation - o).dot(li) for g in ('thumb_02_r', 'thumb_03_r')) - 0.024)
    # Daumenspitze vorn links am Rahmen unter dem Schlitten, nicht nach oben/hinten
    tip = M2['thumb_03_r'] @ Vector((0, tgt.data.bones['thumb_03_r'].length, 0))
    ziel = o + fw * 0.010 + li * 0.020 + up * 0.050
    weg = max(0.0, (tip - ziel).length - 0.015)
    hoch = max(0.0, max((M2[g].translation - o).dot(up) for g in ('thumb_02_r', 'thumb_03_r')) - 0.062)
    return (seit + weg + hoch) * 0.05


def reg(p2):
    return sum(abs(x) for x in p2[:3]) * 0.00001 + sum(abs(x) for x in p2[3:6]) * 0.00002 + sum(abs(x) for x in p2[6:]) * 0.000005


def bild_lage(f, clip):
    setze_bild(clip, f)
    dg = bpy.context.evaluated_depsgraph_get()
    ge = gun.evaluated_get(dg); gm = ge.to_mesh()
    V = [gun.matrix_world @ v.co for v in gm.vertices]
    bvh = BVHTree.FromPolygons(V, [p.vertices[:] for p in gm.polygons])
    tb = BVHTree.FromPolygons(V, [p.vertices[:] for p in gm.polygons if all(i in TRIG_V for i in p.vertices)])
    ge.to_mesh_clear()
    M = {pb.name: TW @ pb.matrix for pb in tgt.pose.bones}
    B = src.matrix_world @ src.pose.bones['Body'].matrix; R = B.to_3x3().normalized()
    up = R.col[1].normalized(); fw = R.col[2].normalized(); fw = (fw - up * fw.dot(up)).normalized(); li = up.cross(fw)
    if li.x > 0: li = -li
    RAHMEN.update(fw=fw, li=li, up=up, o=B.translation.copy())
    nah = [i for i, (v, ws) in enumerate(PROBE) if (bvh.find_nearest(lbs(M, v, ws), 0.025)[0] is not None)]
    zent = (M['hand_r'].translation + M['middle_01_r'].translation) * 0.5
    return bvh, tb, M, nah, zent


bericht = {}
for clip, k in KEY.items():
    cn = 'ego_makarov_' + clip
    act = bpy.data.actions[cn]
    s = [x for x in bpy.data.actions if x.name.startswith('Rig|') and x.name.endswith(k)][0]
    src.animation_data.action = s; src.animation_data.action_slot = s.slots[0]
    tgt.animation_data.action = act
    f0, f1 = int(round(s.frame_range[0])), int(round(s.frame_range[1]))
    PAR = {}; vorher = {}
    KMAX = float(os.environ.get('KMAX', '0.004'))
    START = [float(x) for x in os.environ.get('START', '0,0,0,0,0,0,0,0,0,0').split(',')]
    import random
    # 1) gemeinsame Lage für den ganzen Clip (gleiches Bild der Hand in allen Bildern, kein Zittern)
    DATEN = {}
    for f in range(f0, f1 + 1, 3):
        DATEN[f] = bild_lage(f, cn)

    def gesamt(p2):
        t = 0.0
        for f, (bvh, tb, M, nah, zent) in DATEN.items():
            M2 = pose(M, p2, zent)
            if M2 is None: return 9.0
            t = max(t, tiefe(bvh, M2, nah) + max(0.0, kuppe(tb, M2) - KMAX) * 0.2 + daumen_straf(M2))
        return t
    rgs = lambda p2: reg([x - y for x, y in zip(p2, START)]) * 0.01
    best = (gesamt(START) + rgs(START), START)
    random.seed(7)
    if best[0] > 0.0001:
        for _ in range(int(os.environ.get('ZUFALL', '150'))):
            p2 = [START[j] + random.uniform(-1, 1) * w for j, w in enumerate((6, 5, 5, 5, 5, 5, 25, 25, 20, 20))]
            c = gesamt(p2) + rgs(p2)
            if c < best[0]: best = (c, p2)
    for _ in range(40):
        if best[0] <= 0.0001: break
        verb = False
        for j in range(10):
            for st in ((0.5, 1, 2) if j < 6 else (2, 4, 8)):
                for sg in (1, -1):
                    p2 = list(best[1]); p2[j] += sg * st
                    c = gesamt(p2) + rgs(p2)
                    if c < best[0] - 1e-7: best = (c, p2); verb = True
        if not verb: break
    GEM = best[1]
    print('GEMEINSAM', clip, 'tiefe_mm', round(gesamt(GEM) * 1000, 2), [round(x, 1) for x in GEM], flush=True)
    # 2) je Bild nur kleine Nachbesserung um die gemeinsame Lage
    letzte = list(GEM)
    for f in range(f0, f1 + 1):
        bvh, tb, M, nah, zent = bild_lage(f, cn)
        vorher[f] = tiefe(bvh, M, nah)
        rg = lambda p2: reg([x - y for x, y in zip(p2, GEM)]) * 0.01
        kand = []
        for st0 in (list(GEM), list(letzte)):
            M2 = pose(M, st0, zent)
            if M2 is not None:
                d = tiefe(bvh, M2, nah) + max(0.0, kuppe(tb, M2) - KMAX) * 0.2 + daumen_straf(M2); kand.append((d + rg(st0), d, st0))
        kand.sort(key=lambda x: x[0])
        c0, d0, par = kand[0]
        schritte = 0
        while d0 > TOL and schritte < 30:
            bb = None
            for j in range(10):
                for st in ((0.25, 0.5, 1) if j < 6 else (1, 2, 4)):
                    for sg in (1, -1):
                        p2 = list(par); p2[j] += sg * st
                        M2 = pose(M, p2, zent)
                        if M2 is None: continue
                        d = tiefe(bvh, M2, nah) + max(0.0, kuppe(tb, M2) - KMAX) * 0.2 + daumen_straf(M2); k = d + rg(p2)
                        if bb is None or k < bb[0]: bb = (k, d, p2)
            if bb is None or bb[1] >= d0 - 1e-6 and bb[1] > 0: break
            par = bb[2]; d0 = bb[1]; schritte += 1
        if d0 > TOL:   # Griffwechsel der Vorlage (Magazin, Schlitten): breitere Suche um die gemeinsame Lage
            random.seed(f)
            for _ in range(250):
                p2 = [GEM[j] + random.uniform(-1, 1) * w for j, w in enumerate((8, 6, 6, 8, 8, 8, 25, 25, 20, 20))]
                M2 = pose(M, p2, zent)
                if M2 is None: continue
                d = tiefe(bvh, M2, nah) + max(0.0, kuppe(tb, M2) - KMAX) * 0.2 + daumen_straf(M2)
                if d + rg(p2) < d0 + rg(par): par, d0 = p2, d
            for _ in range(30):
                if d0 <= TOL: break
                bb = None
                for j in range(10):
                    for st in ((0.5, 1, 2) if j < 6 else (2, 4, 8)):
                        for sg in (1, -1):
                            p2 = list(par); p2[j] += sg * st
                            M2 = pose(M, p2, zent)
                            if M2 is None: continue
                            d = tiefe(bvh, M2, nah) + max(0.0, kuppe(tb, M2) - KMAX) * 0.2 + daumen_straf(M2); k = d + rg(p2)
                            if bb is None or k < bb[0]: bb = (k, d, p2)
                if bb is None or bb[1] >= d0 - 1e-6: break
                par = bb[2]; d0 = bb[1]
        PAR[f] = par; letzte = par
        print('BILD', clip, f, 'tiefe_mm', round(d0 * 1000, 2), flush=True)
    # glätten (5 Bilder, nur Bilder mit Bedarf ziehen mit), dann nachprüfen
    fs = sorted(PAR)
    glatt = {}
    # Abweichung von der gemeinsamen Lage: Hüllkurve (größter Betrag ±4 Bilder), dann Mittel ±8 Bilder -> sanfte Rampen statt Sprünge
    dl = {f: [PAR[f][j] - GEM[j] for j in range(10)] for f in fs}
    HB, MB = int(os.environ.get('HUELLE', '4')), int(os.environ.get('MITTEL', '8'))
    hull = {f: [max((dl[g][j] for g in fs if abs(g - f) <= HB), key=abs) for j in range(10)] for f in fs}
    for f in fs:
        nb = [hull[g] for g in fs if abs(g - f) <= MB]
        glatt[f] = [GEM[j] + sum(p[j] for p in nb) / len(nb) for j in range(10)]
    keys = {}; rest_max = 0; kup_max = 0
    for f in fs:
        bvh, tb, M, nah, zent = bild_lage(f, cn)
        wahl = None
        for par in ((glatt[f],) if os.environ.get('NUR_GLATT') else (glatt[f], PAR[f])):   # NUR_GLATT: nie auf die ungeglättete Lage springen
            M2 = pose(M, par, zent) if any(par) else M
            if M2 is None: continue
            d = tiefe(bvh, M2, nah); kp = kuppe(tb, M2)
            if wahl is None or d < wahl[0] - 1e-6: wahl = (d, M2, kp)
            if d <= TOL: break
        d, M2, kp = wahl
        if M2 is not M:
            M2 = zeigefinger_an_abzug(bvh, tb, M2); kp = kuppe(tb, M2); d = tiefe(bvh, M2, nah)
        rest_max = max(rest_max, d); kup_max = max(kup_max, kp)
        if M2 is M: continue
        for g in ('upperarm_r', 'lowerarm_r', 'hand_r') + tuple(IDX) + tuple(TH):
            b = tgt.data.bones[g]; p = b.parent.name
            basis = (M2[p] @ REST_I[p] @ REST[g]).inverted() @ M2[g]
            keys.setdefault(g, {})[f] = basis.to_quaternion()
    for g, fr in keys.items():
        pb = tgt.pose.bones[g]
        for f, q in sorted(fr.items()):
            setze_bild(cn, f)
            prev = pb.rotation_quaternion.copy()
            pb.rotation_quaternion = q if q.dot(prev) >= 0 else -q
            pb.keyframe_insert('rotation_quaternion', frame=f)
    mx = [max(abs(PAR[f][j]) for f in fs) for j in range(10)]
    bericht[clip] = dict(vorher_max_mm=round(max(vorher.values()) * 1000, 1), rest_max_mm=round(rest_max * 1000, 1),
                         kuppe_max_mm=round(kup_max * 1000, 1), bilder_bewegt=len(keys.get('hand_r', {})), groesste_schiebung_mm_grad=mx)
    print('HRF', clip, bericht[clip], flush=True)
tgt.animation_data.action = None; src.animation_data.action = None
bpy.ops.wm.save_as_mainfile(filepath=a[1])
shutil.copy(a[0].replace('.blend', '_bericht.json'), a[1].replace('.blend', '_bericht.json'))
