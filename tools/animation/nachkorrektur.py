"""Nachkorrektur am fertigen Blend: Finger je Bild aus der Waffe drehen, gemessen am echten Hautnetz (LBS = Blender).
Gelenk 02/03 nur Beugen/Strecken (Scharnier), Gelenk 01 zusätzlich wenig seitlich. Zeigefinger rechts bleibt (Abzug).
python nachkorrektur.py -- <arbeit.blend> <aus.blend>"""
import bpy, sys, json, math
from mathutils import Vector, Matrix
from mathutils.bvhtree import BVHTree
a = sys.argv[sys.argv.index('--') + 1:]
bpy.ops.wm.open_mainfile(filepath=a[0])
BER = json.load(open(a[0].replace('.blend', '_bericht.json')))
ROOT = bpy.data.objects['Blickrichtung']
src = bpy.data.objects['Rig']; tgt = bpy.data.objects['spieler']
gun = bpy.data.objects['Makarov_base']; body = bpy.data.objects['spieler_Koerper']
KEY = {'halten': 'MK_Idle', 'nachladen_schnell': 'MK_ReloadFast', 'nachladen_leer': 'MK_ReloadFull', 'schuss': 'MK_Shot', 'gehen': 'MK_walk'}
import os
if os.environ.get('CLIPS'): KEY = {k: v for k, v in KEY.items() if k in os.environ['CLIPS'].split(',')}
GRENZE = float(os.environ.get("GRENZE", "0.0003"))
DIRS = [Vector(d).normalized() for d in ((1, 0.013, 0.021), (-0.017, 1, 0.011), (0.012, -0.019, 1), (-1, 0.31, -0.27), (0.29, -1, 0.33), (-0.23, 0.37, -1), (0.57, 0.61, -0.55))]
TW = tgt.matrix_world; BW = body.matrix_world
names = {g.index: g.name for g in body.vertex_groups}
KETTEN = [(f, s) for s in ('r', 'l') for f in ('thumb', 'middle', 'ring', 'pinky', 'index')]   # index_r nur feine Schritte (bleibt am Abzug)
PROBEN = {}
for v in body.data.vertices:
    gs = [(names[g.group], g.weight) for g in v.groups if g.weight > 0.01]
    tot = sum(w for _, w in gs)
    for f, s in KETTEN:
        if any(n.startswith(f + '_0') and n.endswith('_' + s) and w > 0.3 for n, w in gs):
            PROBEN.setdefault((f, s), []).append((BW @ v.co, [(n, w / tot) for n, w in gs]))
HANDPROBEN = {}
for v in body.data.vertices:
    gs = [(names[g.group], g.weight) for g in v.groups if g.weight > 0.01]
    tot = sum(w for _, w in gs)
    if any(n.endswith('_l') and n.split('_')[0] in ('hand', 'thumb', 'index', 'middle', 'ring', 'pinky') and w > 0.3 for n, w in gs):
        HANDPROBEN.setdefault(('hand', 'l'), []).append((BW @ v.co, [(n, w / tot) for n, w in gs]))
for v in body.data.vertices:   # rechte Handfläche + Daumenballen (Hand als Ganzes per IK schieben)
    gs = [(names[g.group], g.weight) for g in v.groups if g.weight > 0.01]
    tot = sum(w for _, w in gs)
    if any(n in ('hand_r', 'thumb_01_r') and w > 0.3 for n, w in gs):
        HANDPROBEN.setdefault(('hand', 'r'), []).append((BW @ v.co, [(n, w / tot) for n, w in gs]))
PROBEN.update(HANDPROBEN)
UNTER = {}
for b in tgt.data.bones:
    UNTER[b.name] = [b.name] + [c.name for c in b.children_recursive]
REST = {b.name: TW @ b.matrix_local for b in tgt.data.bones}
REST_I = {k: m.inverted() for k, m in REST.items()}


def innen(bvh, p):
    st = 0
    for d in DIRS:
        n = 0; o = p.copy()
        for _ in range(40):
            loc, nor, idx, dist = bvh.ray_cast(o, d, 1.0)
            if loc is None: break
            n += 1; o = loc + d * 2e-4   # doppelte/aneinanderliegende Flächen nur einmal zählen
        st += n % 2
    return st >= 4


def tiefe(bvh, M, kette):
    t = 0.0
    for v, ws in PROBEN[kette]:
        p = Vector((0, 0, 0))
        for n, w in ws:
            p += (M[n] @ (REST_I[n] @ v)) * w
        loc, nor, idx, dist = bvh.find_nearest(p, 0.03)
        if loc is not None and dist > t and dist > GRENZE * 0.5 and innen(bvh, p):
            t = dist
    return t


RECHTS_V = set()
for v in body.data.vertices:
    if any(names[g.group].endswith('_r') and names[g.group].split('_')[0] in ('hand', 'thumb', 'index', 'middle', 'ring', 'pinky') and g.weight > 0.3 for g in v.groups):
        RECHTS_V.add(v.index)
RECHTS_F = [p.vertices[:] for p in body.data.polygons if all(i in RECHTS_V for i in p.vertices)]
RECHTS_W = {}
for i in RECHTS_V:
    v = body.data.vertices[i]; gs = [(names[g.group], g.weight) for g in v.groups if g.weight > 0.01]; tot = sum(w for _, w in gs)
    RECHTS_W[i] = (BW @ v.co, [(n, w / tot) for n, w in gs])


def lbs(M, v, ws):
    p = Vector((0, 0, 0))
    for n, w in ws: p += (M[n] @ (REST_I[n] @ v)) * w
    return p


def rechte_hand_bvh(M):
    pos = {i: lbs(M, v, ws) for i, (v, ws) in RECHTS_W.items()}
    idx = {i: k for k, i in enumerate(pos)}
    return BVHTree.FromPolygons(list(pos.values()), [[idx[i] for i in f] for f in RECHTS_F])


GRENZ_BEUGE = {1: 85, 2: 100, 3: 75}


def umgreifen(M, bvh_w, bvh_h):
    """Stützhand links: Finger (Zeige- bis kleiner Finger) gliedweise beugen, bis sie Waffe oder Schusshand berühren (2 mm)."""
    geaendert = set()
    for fn in ('index', 'middle', 'ring', 'pinky'):
        kette = (fn, 'l'); glieder = [f'{fn}_0{i}_l' for i in (1, 2, 3)]
        def kontakt(MM):
            for v, ws in PROBEN[kette]:
                p = lbs(MM, v, ws)
                for b in (bvh_w, bvh_h):
                    loc = b.find_nearest(p, 0.002)[0]
                    if loc is not None: return True
            return False
        if kontakt(M): continue
        # Beugerichtung: die Drehung, bei der die Fingerspitze der Schusshand näher kommt
        tip = lambda MM: MM[glieder[2]] @ Vector((0, tgt.data.bones[glieder[2]].length, 0))
        ziel = M['hand_r'].translation
        def beuge(MM, s_, k=1.0):
            M2 = dict(MM)
            for j, (g, grad) in enumerate(zip(glieder, (5, 6, 4.5))):
                ax = M2[g].to_3x3().col[0].normalized(); h = M2[g].translation.copy()
                T = Matrix.Translation(h) @ Matrix.Rotation(s_ * k * math.radians(grad), 4, ax) @ Matrix.Translation(-h)
                for gg in glieder[j:]: M2[gg] = T @ M2[gg]
            return M2
        sg = min((1, -1), key=lambda s_: (tip(beuge(M, s_)) - ziel).length)
        for _ in range(16):   # höchstens 80/96/72 Grad zusätzlich
            M2 = beuge(M, sg)
            if kontakt(M2):
                break
            M.clear(); M.update(M2); geaendert.update(glieder)
    return geaendert


_bl = tgt.data.bones
NEUTRAL_L = (_bl['middle_01_l'].head_local - _bl['hand_l'].head_local).angle(_bl['lowerarm_l'].tail_local - _bl['lowerarm_l'].head_local)


def handgelenk_l(M):
    lo = M['lowerarm_l']; fore = (M['hand_l'].translation - lo.translation)
    return math.degrees(fore.angle(M['middle_01_l'].translation - M['hand_l'].translation) - NEUTRAL_L)


def ellbogen_drehen(M):
    """Ellbogen um die Schulter-Handgelenk-Achse schwenken, Hand bleibt an ihrem Platz, bis das Handgelenk möglichst gerade ist."""
    w0 = handgelenk_l(M)
    if w0 <= 25: return M, set()
    S = M['upperarm_l'].translation; Wp = M['hand_l'].translation; ax = (Wp - S).normalized()
    best = (w0, 0, M)
    for grad in range(-120, 121, 4):
        T = Matrix.Translation(S) @ Matrix.Rotation(math.radians(grad), 4, ax) @ Matrix.Translation(-S)
        M2 = dict(M); M2['upperarm_l'] = T @ M['upperarm_l']; M2['lowerarm_l'] = T @ M['lowerarm_l']
        # Ellbogen nicht in den Körper: höchstens 3 cm weiter zur Körpermitte als jetzt
        if M2['lowerarm_l'].translation.x > M['lowerarm_l'].translation.x + 0.03: continue
        w = handgelenk_l(M2) + abs(grad) * 0.02
        if w < best[0]: best = (w, grad, M2)
    return best[2], ({'upperarm_l', 'lowerarm_l', 'hand_l'} if best[1] else set())


def ik_verschieben(M, d, sd='l'):
    """Hand samt Fingern um d verschieben, Ausrichtung bleibt; Ober-/Unterarm per Zwei-Knochen-IK mit gleicher Ellbogenebene."""
    S = M['upperarm_'+sd].translation.copy(); E = M['lowerarm_'+sd].translation.copy(); W0 = M['hand_'+sd].translation.copy()
    L1 = (E - S).length; L2 = (W0 - E).length
    W1 = W0 + d; D = W1 - S; dist = D.length
    if dist >= (L1 + L2) * 0.999 or dist < abs(L1 - L2) + 1e-3: return None
    Dn = D.normalized(); pv = (E - S); pv = (pv - Dn * pv.dot(Dn))
    if pv.length < 1e-6: return None
    pv.normalize()
    a = (L1 * L1 - L2 * L2 + dist * dist) / (2 * dist); h = math.sqrt(max(0.0, L1 * L1 - a * a))
    E1 = S + Dn * a + pv * h
    M2 = dict(M)
    R1 = (E - S).normalized().rotation_difference((E1 - S).normalized()).to_matrix().to_4x4()
    M2['upperarm_'+sd] = Matrix.Translation(S) @ R1 @ Matrix.Translation(-S) @ M['upperarm_'+sd]
    lo = Matrix.Translation(S) @ R1 @ Matrix.Translation(-S) @ M['lowerarm_'+sd]
    R2 = (lo.to_3x3().col[1]).normalized().rotation_difference((W1 - E1).normalized()).to_matrix().to_4x4()
    M2['lowerarm_'+sd] = Matrix.Translation(E1) @ R2 @ Matrix.Translation(-E1) @ lo
    T = Matrix.Translation(d)
    for g in UNTER['hand_'+sd]: M2[g] = T @ M[g]
    return M2


def setze_bild(clip, f):
    c = BER['clips'][clip]
    i = max(0, min(len(c['waffen_versatz_je_bild']) - 1, f - c['start_bild']))
    ROOT.location = Vector(BER['versatz_kamera']) + Vector(c['waffen_versatz_je_bild'][i])
    bpy.context.scene.frame_set(f); bpy.context.view_layer.update()


bericht = {}
for clip, k in KEY.items():
    act = bpy.data.actions['ego_makarov_' + clip]
    s = [x for x in bpy.data.actions if x.name.startswith('Rig|') and x.name.endswith(k)][0]
    src.animation_data.action = s; src.animation_data.action_slot = s.slots[0]
    tgt.animation_data.action = act
    f0, f1 = int(round(s.frame_range[0])), int(round(s.frame_range[1]))
    keys = {}
    rest_max = 0; n_korr = 0
    for f in range(f0, f1 + 1):
        setze_bild('ego_makarov_' + clip, f)
        dg = bpy.context.evaluated_depsgraph_get()
        ge = gun.evaluated_get(dg); gm = ge.to_mesh()
        bvh = BVHTree.FromPolygons([gun.matrix_world @ v.co for v in gm.vertices], [p.vertices[:] for p in gm.polygons])
        ge.to_mesh_clear()
        M = {pb.name: TW @ pb.matrix for pb in tgt.pose.bones}
        geaendert = set()
        # 00) linkes Handgelenk: Ellbogen schwenken
        if os.environ.get('ELLBOGEN'):   # seit handgelenk_l.py aus (Schwenk verschlechterte die Seitneigung)
            M, ge = ellbogen_drehen(M); geaendert |= ge
        # 0) Stützhand an der Waffe: Finger umgreifen lassen
        if (M['hand_l'].translation - M['hand_r'].translation).length < 0.12:
            geaendert |= umgreifen(M, bvh, rechte_hand_bvh(M))
        # 1) Hände als Ganzes per IK verschieben (Ausrichtung bleibt), Schritte 0,5–8 mm; rechts zuerst (Stützhand liegt an ihr)
        RICHT = [Vector(v) for v in ((1, 0, 0), (-1, 0, 0), (0, 1, 0), (0, -1, 0), (0, 0, 1), (0, 0, -1))]
        for sd in ('r', 'l'):
            d0 = tiefe(bvh, M, ('hand', sd)); schritte = 0
            while d0 > GRENZE and schritte < 40:
                best = None
                for r in RICHT:
                    for mm in (0.5, 1, 2, 4, 8):
                        M2 = ik_verschieben(M, r * (mm / 1000), sd)
                        if M2 is None: continue
                        d = tiefe(bvh, M2, ('hand', sd)) + mm * 0.00001
                        if best is None or d < best[0]: best = (d, M2)
                if best is None or best[0] >= d0 - 1e-5: break
                M = best[1]; d0 = tiefe(bvh, M, ('hand', sd)); schritte += 1
                geaendert.update({'upperarm_' + sd, 'lowerarm_' + sd} | set(UNTER['hand_' + sd]))
            if schritte: n_korr += 1
            if sd == 'r': rest_max = max(rest_max, d0)
        for kette in KETTEN:
            fn, sd = kette
            d0 = tiefe(bvh, M, kette)
            if d0 <= GRENZE: continue
            glieder = [f'{fn}_0{i}_{sd}' for i in (1, 2, 3)]
            fein = (fn == 'index' and sd == 'r')   # Abzugfinger: nur kleinste Änderung
            if fn == 'thumb':
                # Daumen: Raster über Grundgelenk (beugen x abspreizen), danach wie die übrigen Finger
                g0 = glieder[0]; R0 = M[g0].to_3x3(); h0 = M[g0].translation.copy(); bestg = (d0, M)
                for a1 in range(-24, 25, 4):
                    for a2 in range(-24, 25, 4):
                        T = (Matrix.Translation(h0) @ Matrix.Rotation(math.radians(a1), 4, R0.col[0].normalized())
                             @ Matrix.Rotation(math.radians(a2), 4, R0.col[2].normalized()) @ Matrix.Translation(-h0))
                        M2 = dict(M)
                        for gg in glieder: M2[gg] = T @ M[gg]
                        d = tiefe(bvh, M2, kette) + (abs(a1) + abs(a2)) * 0.00002
                        if d < bestg[0]: bestg = (d, M2)
                if bestg[1] is not M:
                    M = bestg[1]; d0 = tiefe(bvh, M, kette); geaendert.update(glieder)
            # Neuansatz: ganze Kette gleichmäßig beugen/strecken (-30..+30°), besten Startpunkt wählen
            bestk = (d0, M)
            for k_ in (() if fein else range(-30, 31, 3)):
                if k_ == 0: continue
                M2 = dict(M)
                for j_, (g_, gr_) in enumerate(zip(glieder, (1.0, 1.2, 0.9))):
                    ax_ = M2[g_].to_3x3().col[0].normalized(); h_ = M2[g_].translation.copy()
                    T_ = Matrix.Translation(h_) @ Matrix.Rotation(math.radians(k_ * gr_), 4, ax_) @ Matrix.Translation(-h_)
                    for gg in glieder[j_:]: M2[gg] = T_ @ M2[gg]
                d = tiefe(bvh, M2, kette) + abs(k_) * 0.00001
                if d < bestk[0]: bestk = (d, M2)
            if bestk[1] is not M:
                M = bestk[1]; d0 = tiefe(bvh, M, kette); geaendert.update(glieder)
            # Scharnierachse aus Ruhe: X-Achse des Gliedes (Beugeachse der MPFB-Finger), Seitachse Z
            schritte = 0
            while d0 > GRENZE and schritte < 60:
                best = None
                for j, g in enumerate(glieder):
                    achsen = [M[g].to_3x3().col[0]] + ([M[g].to_3x3().col[2]] if (j == 0 or fn == 'thumb') else []) + ([M[g].to_3x3().col[1]] if fn == 'thumb' else [])
                    for ax in achsen:
                      for grad in ((0.5, 1, 2) if fein else (2, 5, 10)):
                        for sg in (1, -1):
                            R = Matrix.Rotation(sg * math.radians(grad), 4, ax.normalized())
                            h = M[g].translation.copy()
                            T = Matrix.Translation(h) @ R @ Matrix.Translation(-h)
                            M2 = dict(M)
                            for gg in glieder[j:]: M2[gg] = T @ M[gg]
                            d = tiefe(bvh, M2, kette)
                            kosten = d + (0.0002 if ax is not achsen[0] else 0) + grad * 0.00002
                            if best is None or kosten < best[0]: best = (kosten, d, M2)
                if best[1] >= d0 - 1e-5: break
                d0 = best[1]; M = best[2]; schritte += 1
            if schritte:
                n_korr += 1; geaendert.update(glieder)
            rest_max = max(rest_max, d0)
        for g in geaendert:
            b = tgt.data.bones[g]
            if b.parent is None: continue
            p = b.parent.name
            basis = (M[p] @ REST_I[p] @ REST[g]).inverted() @ M[g]
            keys.setdefault(g, {})[f] = basis.to_quaternion()
    # Schlüssel schreiben (Vorzeichen stetig)
    for g, fr in keys.items():
        pb = tgt.pose.bones[g]
        for f, q in sorted(fr.items()):
            setze_bild('ego_makarov_' + clip, f)
            prev = pb.rotation_quaternion.copy()
            pb.rotation_quaternion = q if q.dot(prev) >= 0 else -q
            pb.keyframe_insert('rotation_quaternion', frame=f)
    bericht[clip] = dict(korrigierte_ketten=n_korr, rest_max_mm=round(rest_max * 1000, 1))
    print('KORR', clip, bericht[clip], flush=True)
tgt.animation_data.action = None; src.animation_data.action = None
bpy.ops.wm.save_as_mainfile(filepath=a[1])
import shutil; shutil.copy(a[0].replace('.blend', '_bericht.json'), a[1].replace('.blend', '_bericht.json'))
