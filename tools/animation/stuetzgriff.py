"""Daumen-vorn-Griff (Bild-QS A1 Runde 2): rechter Daumen liegt vorn am Rahmen links unter dem Schlitten,
linke Stützhand liegt mit dem Handballen auf der freien linken Griffschale, Finger umgreifen die Schusshand vorn,
linker Daumen parallel unter dem rechten Daumen nach vorn.
Schritt 1 (Entwurf): einmal an 'halten' Bild 10 im Waffenrahmen entwerfen (Kontakt-/Durchdringungs-Suche am echten Hautnetz).
Schritt 2 (Anwenden): auf alle Bilder; Stützhand nur, solange sie in der Vorlage an der Waffe ist (weich überblendet), Arm per IK.
python stuetzgriff.py -- <ein.blend> <aus.blend>"""
import os as _os
import bpy, sys, json, math, os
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
DIRS = [Vector(d).normalized() for d in ((1, 0.013, 0.021), (-0.017, 1, 0.011), (0.012, -0.019, 1), (-1, 0.31, -0.27), (0.29, -1, 0.33), (-0.23, 0.37, -1), (0.57, 0.61, -0.55))]
TW = tgt.matrix_world; BW = body.matrix_world
names = {g.index: g.name for g in body.vertex_groups}
REST = {b.name: TW @ b.matrix_local for b in tgt.data.bones}
REST_I = {k: m.inverted() for k, m in REST.items()}
UNTER = {b.name: [b.name] + [c.name for c in b.children_recursive] for b in tgt.data.bones}
FING = ('thumb', 'index', 'middle', 'ring', 'pinky')


def proben(pred):
    out = []
    for v in body.data.vertices:
        gs = [(names[g.group], g.weight) for g in v.groups if g.weight > 0.01]
        tot = sum(w for _, w in gs)
        if pred(gs): out.append((BW @ v.co, [(n, w / tot) for n, w in gs]))
    return out


PR = {}
for s in 'lr':
    for f in FING:
        PR[(f, s)] = proben(lambda gs, f=f, s=s: any(n.startswith(f + '_0') and n.endswith('_' + s) and w > 0.3 for n, w in gs))
    PR[('hand', s)] = proben(lambda gs, s=s: any(n == 'hand_' + s and w > 0.5 for n, w in gs))
    PR[('alle', s)] = proben(lambda gs, s=s: any(n.endswith('_' + s) and n.split('_')[0] in ('hand',) + FING and w > 0.3 for n, w in gs))
SPITZE = {}
for s in 'lr':
    for f in FING:
        g = f'{f}_03_{s}'; tip = REST[g] @ Vector((0, tgt.data.bones[g].length, 0))
        SPITZE[(f, s)] = sorted(PR[(f, s)], key=lambda p: (p[0] - tip).length)[:12]


def lbs(M, v, ws):
    p = Vector((0, 0, 0))
    for n, w in ws: p += (M[n] @ (REST_I[n] @ v)) * w
    return p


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


def tiefe(bvh, M, pr):
    t = 0.0
    for v, ws in pr:
        p = lbs(M, v, ws)
        loc, nor, idx, dist = bvh.find_nearest(p, 0.03)
        if loc is not None and dist > t and dist > 0.0005 and innen(bvh, p): t = dist
    return t


def abstand(bvh, M, pr):
    m = 1.0
    for v, ws in pr:
        p = lbs(M, v, ws); r = bvh.find_nearest(p, 0.2)
        if r[0] is not None: m = min(m, r[3])
    return m


def setze_bild(clip, f):
    c = BER['clips'][clip]
    i = max(0, min(len(c['waffen_versatz_je_bild']) - 1, f - c['start_bild']))
    ROOT.location = Vector(BER['versatz_kamera']) + Vector(c['waffen_versatz_je_bild'][i])
    bpy.context.scene.frame_set(f); bpy.context.view_layer.update()


def waffe_bvh():
    dg = bpy.context.evaluated_depsgraph_get(); ge = gun.evaluated_get(dg); gm = ge.to_mesh()
    b = BVHTree.FromPolygons([gun.matrix_world @ v.co for v in gm.vertices], [p.vertices[:] for p in gm.polygons]); ge.to_mesh_clear()
    return b


def hand_bvh(M, s):
    pts = []; tris = []
    vids = [v.index for v in body.data.vertices if any(names[g.group].endswith('_' + s) and names[g.group].split('_')[0] in ('hand',) + FING and g.weight > 0.3 for g in v.groups)]
    idx = {}
    for i in vids:
        v = body.data.vertices[i]; gs = [(names[g.group], g.weight) for g in v.groups if g.weight > 0.01]; tot = sum(w for _, w in gs)
        idx[i] = len(pts); pts.append(lbs(M, BW @ v.co, [(n, w / tot) for n, w in gs]))
    for p in body.data.polygons:
        if all(i in idx for i in p.vertices): tris.append([idx[i] for i in p.vertices])
    return BVHTree.FromPolygons(pts, tris)


def gun_rahmen():
    B = src.matrix_world @ src.pose.bones['Body'].matrix
    R = B.to_3x3().normalized()
    up = R.col[1].normalized(); fw = R.col[2].normalized(); fw = (fw - up * fw.dot(up)).normalized()
    links = up.cross(fw)   # Vorzeichen unten geprüft
    return B, up, fw, links


def dreh(M, glieder, j, ax, grad):
    h = M[glieder[j]].translation.copy()
    T = Matrix.Translation(h) @ Matrix.Rotation(math.radians(grad), 4, ax.normalized()) @ Matrix.Translation(-h)
    M2 = dict(M)
    for gg in glieder[j:]: M2[gg] = T @ M[gg]
    return M2


def richte(M, glieder, richtungen):
    """Glieder nacheinander auf Weltrichtungen schwenken (kürzester Bogen), Kinder folgen."""
    M = dict(M)
    for j, d in enumerate(richtungen):
        g = glieder[j]; cur = M[g].to_3x3().col[1]
        R = cur.normalized().rotation_difference(d.normalized()).to_matrix().to_4x4()
        h = M[g].translation.copy(); T = Matrix.Translation(h) @ R @ Matrix.Translation(-h)
        for gg in glieder[j:]: M[gg] = T @ M[gg]
    return M


def abstieg(M, glieder, kosten, achsen_j, schritte=(8, 4, 2, 1), runden=40):
    c0 = kosten(M)
    for st in schritte:
        for _ in range(runden):
            best = None
            for j in range(len(glieder)):
                for ax in achsen_j(M, j):
                    for sg in (1, -1):
                        M2 = dreh(M, glieder, j, ax, sg * st); c = kosten(M2)
                        if best is None or c < best[0]: best = (c, M2)
            if best[0] >= c0 - 1e-7: break
            c0, M = best
    return M, c0


# ---------- Schritt 1: Entwurf an 'halten' Bild 10 ----------
s_act = [x for x in bpy.data.actions if x.name.startswith('Rig|') and x.name.endswith('MK_Idle')][0]
src.animation_data.action = s_act; src.animation_data.action_slot = s_act.slots[0]
tgt.animation_data.action = bpy.data.actions['ego_makarov_halten']
setze_bild('ego_makarov_halten', 10)
bvh = waffe_bvh()
M = {pb.name: TW @ pb.matrix for pb in tgt.pose.bones}
M_ORIG_HL = M['hand_l'].copy()   # Stützhand der Vorlage im Entwurfsbild (Bezug für das Mischgewicht)
B, UP, FW, LI = gun_rahmen()
mitte = B.translation
# 'links' zeigt zur Seite, auf der der rechte Daumen liegt (Waffenlinks bei Rechtshändern)
if LI.x > 0: LI = -LI   # Waffenlinks = Spielerlinks (Welt -X, Spieler blickt +Y)
print('Rahmen up', [round(x, 2) for x in UP], 'vor', [round(x, 2) for x in FW], 'links', [round(x, 2) for x in LI])

def palm_n0(MM):
    x = (MM['index_01_l'].translation - MM['pinky_01_l'].translation); y = (MM['middle_01_l'].translation - MM['hand_l'].translation)
    return x.normalized().cross(y.normalized())
# -- rechter Daumen: vorn am Rahmen, unter dem Schlitten
TR = ['thumb_01_r', 'thumb_02_r', 'thumb_03_r']
T_R = mitte + FW * 0.030 + LI * 0.021 + UP * 0.047   # Daumenspitze rechts: links am Rahmen unter dem Schlitten, vorn
T_L = mitte + FW * 0.035 + LI * 0.024 + UP * 0.026   # Daumenspitze links: parallel darunter


def spitze(MM, g):
    return MM[g] @ Vector((0, tgt.data.bones[g].length, 0))


def k_daumen(MM):
    t = tiefe(bvh, MM, PR[('thumb', 'r')])
    d = abstand(bvh, MM, SPITZE[('thumb', 'r')])
    return 2000 * t + 40 * max(0.0, d - 0.0015) + 10 * (spitze(MM, 'thumb_03_r') - T_R).length


PALM_S = 1 if palm_n0(M).dot(mitte - M['hand_l'].translation) > 0 else -1   # Vorlage: Stützhandfläche zeigt zur Waffe
if _os.environ.get('RDAUMEN', '1') != '0':   # 0: rechter Daumen bleibt wie vorher gesetzt (hand_r_frei.py)
    M0 = M; best_t = None
    for a_ in (0.3, 0.6, 1.0):
        for b_ in (0.3, 0.7, 1.1):
            for c_ in (0.0, 0.4, 0.8):
                MM = richte(M0, TR, [FW * a_ + LI * b_ + UP * c_, FW + LI * 0.15, FW - LI * 0.05])
                c = k_daumen(MM)
                if best_t is None or c < best_t[0]: best_t = (c, MM)
    M = best_t[1]


    M, c = abstieg(M, TR, k_daumen, lambda MM, j: [MM[TR[j]].to_3x3().col[0]] + ([MM[TR[j]].to_3x3().col[2]] if j == 0 else []))
    print('Daumen rechts: Tiefe mm', round(tiefe(bvh, M, PR[('thumb', 'r')]) * 1000, 2), 'Spitze-Abstand mm', round(abstand(bvh, M, SPITZE[('thumb', 'r')]) * 1000, 1),
          'Ziel-Abstand mm', round((spitze(M, 'thumb_03_r') - T_R).length * 1000, 1))

# -- linke Hand: Rahmen aus Knöcheln
bl = tgt.data.bones
def rp(n): return (TW @ bl[n].head_local)
L_hm = (rp('middle_01_l') - rp('hand_l')).length
rh = hand_bvh(M, 'r')
# Vorderkante der Schusshand: Mittelglieder Mittel-/Ringfinger rechts
Pf = (M['middle_02_r'].translation + M['ring_02_r'].translation) * 0.5
span = (rp('index_01_l') - rp('pinky_01_l')).length


def linke_hand(par):
    vorn, seit, hoch, kipp, neig = par
    Km = mitte + LI * seit + FW * vorn + UP * hoch
    radial = (UP * math.cos(math.radians(kipp)) + FW * math.sin(math.radians(kipp))).normalized()
    lang = (FW * 0.95 - LI * 0.0 + UP * 0.0)
    # neig: Gieren der Hand um die Radialachse (Unterarm kommt von links hinten, Finger zeigen nach vorn rechts)
    lang = (Matrix.Rotation(math.radians(neig), 3, radial) @ lang).normalized()
    lang = (lang - radial * lang.dot(radial)).normalized()
    Wl = Km - lang * L_hm
    Ki = Km + radial * span * 0.45; Kp = Km - radial * span * 0.55
    # Zielrahmen wie im Retarget (frame3): y = Handgelenk->Mittelknöchel, x = Zeige- minus Kleinfingerknöchel
    def f3(w, ki, km, kp):
        y = (km - w).normalized(); x = (ki - kp); x = (x - y * x.dot(y)).normalized(); z = x.cross(y)
        return Matrix((x, y, z)).transposed()
    F0 = f3(rp('hand_l'), rp('index_01_l'), rp('middle_01_l'), rp('pinky_01_l'))
    F1 = f3(Wl, Ki, Km, Kp)
    R = F1 @ F0.inverted()
    T = Matrix.Translation(Wl) @ R.to_4x4() @ Matrix.Translation(-rp('hand_l'))
    M2 = dict(M)
    for g in UNTER['hand_l']: M2[g] = T @ REST[g]
    return M2


# Handflächennormale muss zur Waffe zeigen: in Ruhe Richtung Fingerbeugung (Mittelglied minus Grundgelenk über Beugung)
def palm_n(MM):
    Hh = MM['hand_l']; x = (MM['index_01_l'].translation - MM['pinky_01_l'].translation); y = (MM['middle_01_l'].translation - Hh.translation)
    return x.normalized().cross(y.normalized())
_mr = linke_hand((0.0, 0.03, 0.0, 0.0, 0.0))
# Beugeseite der Finger aus Ruhe: Fingerspitzen beugen sich zur Handfläche -> Ruheknochen-Z beim Mittelfinger
beuge_seite = (REST['middle_02_l'].to_3x3().col[2]).normalized()
ruhe_n = (rp('index_01_l') - rp('pinky_01_l')).normalized().cross((rp('middle_01_l') - rp('hand_l')).normalized())
print('Kontrolle Handfläche (Ruhe n·Beuge-Z):', round(ruhe_n.dot(beuge_seite), 2))
LG = ['thumb', 'index', 'middle', 'ring', 'pinky']


def lfinger(MM):
    """Finger strecken (in Handebene), Daumen nach vorn unter den rechten Daumen."""
    MM = dict(MM); Hn = MM['hand_l'].to_3x3()
    lang = (MM['middle_01_l'].translation - MM['hand_l'].translation).normalized()
    for f in ('index', 'middle', 'ring', 'pinky'):
        MM = richte(MM, [f'{f}_0{i}_l' for i in (1, 2, 3)], [lang, lang, lang])
    MM = richte(MM, ['thumb_01_l', 'thumb_02_l', 'thumb_03_l'], [FW * 0.6 + UP * 0.6 - LI * 0.1, FW + UP * 0.1, FW])
    return MM


# Zielpunkte der Fingerkuppen links: gebeugt über die Finger der Schusshand, vorn rechts unter dem Bügel (Bild-QS R3)
FZIEL = {'index': M['middle_02_r'].translation - LI * 0.010 + FW * 0.006,
         'middle': M['ring_02_r'].translation - LI * 0.010 + FW * 0.006,
         'ring': M['pinky_02_r'].translation - LI * 0.010 + FW * 0.006,
         'pinky': M['pinky_02_r'].translation - LI * 0.008 - UP * 0.018 + FW * 0.004}


def fr(v):
    d = v - mitte
    return tuple(round(d.dot(a) * 1000) for a in (FW, LI, UP))
if _os.environ.get('DEBUG'):
    for g in ('index_01_r', 'middle_01_r', 'middle_02_r', 'ring_02_r', 'pinky_02_r', 'middle_03_r', 'hand_r'):
        print('RAHMEN', g, fr(M[g].translation))
    for f in FZIEL: print('FZIEL', f, fr(FZIEL[f]))


def k_hand(MM):
    t = tiefe(bvh, MM, PR[('hand', 'l')]) + tiefe(rh, MM, PR[('hand', 'l')])
    d = min(abstand(bvh, MM, PR[('hand', 'l')]), abstand(rh, MM, PR[('hand', 'l')]))
    # Reichweite: Fingergrundgelenk höchstens ~4,5 cm vom Ziel der Kuppe (Finger können sich darum legen)
    r = sum(max(0.0, (MM[f + '_01_l'].translation - FZIEL[f]).length - 0.045) for f in FZIEL)
    # Handfläche liegt an (Mitte der Mittelhand nahe an Waffe oder Schusshand)
    pm = MM['hand_l'].translation.lerp(MM['middle_01_l'].translation, 0.6)
    pd = min(bvh.find_nearest(pm, 0.3)[3] or 0.3, rh.find_nearest(pm, 0.3)[3] or 0.3)
    return 2000 * t + 30 * d + 10 * r + 10 * max(0.0, pd - 0.022)


ALLE = []
# Grobsuche Handlage (Handballen an die linke Griffschale)
best = None
for vorn in (0.015, 0.025, 0.035, 0.045, 0.055):
    for seit in (0.018, 0.024, 0.030, 0.038, 0.046):
        for hoch in (0.0, 0.01, 0.02):
            for kipp in (-20, 0, 20):
                for neig in (-30, -15, 0, 15, 30):
                    MM = lfinger(linke_hand((vorn, seit, hoch, kipp, neig)))
                    if palm_n(MM).dot(-LI) * PALM_S < 0.7: continue
                    c = k_hand(MM)
                    if _os.environ.get('DEBUG'): ALLE.append((c, (vorn, seit, hoch, kipp, neig), fr(MM['middle_01_l'].translation), fr(MM['hand_l'].translation)))
                    if best is None or c < best[0]: best = (c, (vorn, seit, hoch, kipp, neig), MM)
if _os.environ.get('LAGE'):   # feste Lage (z. B. bewährte Lage aus Figur v1), Suche nur als Vergleich
    par = tuple(float(x) for x in _os.environ['LAGE'].split(','))
    MM = lfinger(linke_hand(par)); best = (k_hand(MM), par, MM)
for x in sorted(ALLE)[:8]: print('KAND', x)
print('Stützhand Lage', best[1], 'Kosten', round(best[0], 4))
M = best[2]
if _os.environ.get('NURSUCHE'): raise SystemExit(0)
# Finger umgreifen: gliedweise beugen bis Kontakt (Waffe oder Schusshand), Daumen an den Rahmen
def gelenk_straf(MM, gl):
    """Gelenkgrenzen Finger (Bild-QS R4: Finger standen hoch): Spreizen <= 15°, nur zur Handfläche beugen, je Gelenk <= 105°."""
    xh = (MM['index_01_l'].translation - MM['pinky_01_l'].translation).normalized()
    yh = (MM['middle_01_l'].translation - MM['hand_l'].translation).normalized()
    npalm = palm_n(MM).normalized() * PALM_S
    sg = 1 if xh.cross(yh).dot(npalm) > 0 else -1
    st = 0.0; dp = yh
    for g in gl:
        d = MM[g].to_3x3().col[1].normalized()
        if g.endswith('_01_l'):
            abd = math.degrees(math.asin(max(-1, min(1, d.dot(xh)))))
            st += max(0.0, abs(abd) - 15) ** 2
        nloc = xh.cross(dp).normalized() * sg
        if d.dot(nloc) < -0.17: st += (math.degrees(math.asin(min(1, -d.dot(nloc)))) - 10) ** 2   # Überstreckung
        ang = math.degrees(dp.angle(d))
        st += max(0.0, ang - 105) ** 2
        dp = d
    return st * 0.002


for f in ('index', 'middle', 'ring', 'pinky'):
    gl = [f'{f}_0{i}_l' for i in (1, 2, 3)]
    def k_f(MM, gl=gl, f=f):
        t = max(tiefe(bvh, MM, PR[(f, 'l')]), tiefe(rh, MM, PR[(f, 'l')]))
        d = min(abstand(bvh, MM, SPITZE[(f, 'l')]), abstand(rh, MM, SPITZE[(f, 'l')]))
        z = (spitze(MM, f + '_03_l') - FZIEL[f]).length
        return 2000 * t + 40 * max(0.0, d - 0.0015) + 8 * z + gelenk_straf(MM, gl)
    M, c = abstieg(M, gl, k_f, lambda MM, j, gl=gl: [MM[gl[j]].to_3x3().col[0]] + ([MM[gl[j]].to_3x3().col[2]] if j == 0 else []), schritte=(10, 5, 2))
    print('Finger', f, 'Kosten', round(c, 4), 'Ziel-Abstand mm', round((spitze(M, f + '_03_l') - FZIEL[f]).length * 1000, 1))
TL = ['thumb_01_l', 'thumb_02_l', 'thumb_03_l']
def k_dl(MM):
    t = max(tiefe(bvh, MM, PR[('thumb', 'l')]), tiefe(rh, MM, PR[('thumb', 'l')]))
    d = min(abstand(bvh, MM, SPITZE[('thumb', 'l')]), abstand(rh, MM, SPITZE[('thumb', 'l')]))
    sp = spitze(MM, 'thumb_03_l')
    seite = max(0.0, 0.015 - (sp - mitte).dot(LI))   # Daumen bleibt auf der linken Waffenseite (nicht um die Front herum)
    return 2000 * t + 40 * max(0.0, d - 0.0015) + 10 * (sp - T_L).length + 60 * seite
# Rastersuche Daumen links (Abstieg allein bleibt über dem Schlitten hängen): Grundglied zwei Achsen, Beugung Mittel-/Endglied
_best = (k_dl(M), M)
_ax0 = M[TL[0]].to_3x3().col[0].copy(); _az0 = M[TL[0]].to_3x3().col[2].copy()
for _wa in range(-75, 76, 15):
    Ma = dreh(M, TL, 0, _ax0, _wa)
    for b in range(-75, 76, 15):
        Mb = dreh(Ma, TL, 0, _az0, b)
        for c1 in (-30, 0, 20, 40):
            Mc = dreh(Mb, TL, 1, Mb[TL[1]].to_3x3().col[0], c1)
            for c2 in (-20, 0, 20, 40):
                Md = dreh(Mc, TL, 2, Mc[TL[2]].to_3x3().col[0], c2)
                if (spitze(Md, 'thumb_03_l') - T_L).length > 0.09: continue
                kk = k_dl(Md)
                if kk < _best[0]: _best = (kk, Md)
M = _best[1]
M, c = abstieg(M, TL, k_dl, lambda MM, j: [MM[TL[j]].to_3x3().col[0]] + ([MM[TL[j]].to_3x3().col[2]] if j == 0 else []), schritte=(8, 4, 2, 1))
print('Daumen links Kosten', round(c, 4), 'Ziel-Abstand mm', round((spitze(M, 'thumb_03_l') - T_L).length * 1000, 1))
if _os.environ.get('DEBUG'):
    print('DL ziel', fr(T_L), 'spitze', fr(spitze(M, 'thumb_03_l')), 'basis', fr(M['thumb_01_l'].translation), 'tiefe_mm',
          round(1000 * max(tiefe(bvh, M, PR[('thumb', 'l')]), tiefe(rh, M, PR[('thumb', 'l')])), 2))
    for f in ('index', 'middle', 'ring', 'pinky'): print('LF', f, fr(spitze(M, f + '_03_l')), 'ziel', fr(FZIEL[f]), 'gelenk', round(gelenk_straf(M, [f'{f}_0{i}_l' for i in (1, 2, 3)]), 3))
if _os.environ.get('NURENTWURF'): raise SystemExit(0)

# Entwurf im Waffenrahmen speichern (ohne Skalierung)
Bn = Matrix.LocRotScale(B.translation, B.to_quaternion(), None); Bi = Bn.inverted()
def mag_rel():
    Bm = src.matrix_world @ src.pose.bones['Body'].matrix
    return Bm.inverted() @ (src.matrix_world @ src.pose.bones['Mag'].head)
MAG0 = mag_rel()
ENTWURF = dict(hand_l=Bi @ M['hand_l'])
REF_HL = Bi @ M_ORIG_HL
for g in UNTER['hand_l'][1:]: ENTWURF[g] = M['hand_l'].inverted() @ M[g]
for g in TR: ENTWURF[g] = M['hand_r'].inverted() @ M[g]
json.dump({k: [list(r) for r in v] for k, v in ENTWURF.items()}, open(a[1].replace('.blend', '_stuetzgriff.json'), 'w'))

# ---------- Schritt 2: anwenden ----------
L1 = (bl['lowerarm_l'].head_local - bl['upperarm_l'].head_local).length
L2 = (bl['hand_l'].head_local - bl['lowerarm_l'].head_local).length


def ik(M, Wn, Rn):
    S = M['upperarm_l'].translation.copy(); E = M['lowerarm_l'].translation.copy()
    D = Wn - S; d = min(D.length, (L1 + L2) * 0.999); Dn = D.normalized()
    pv = E - S; pv = (pv - Dn * pv.dot(Dn)).normalized()
    a_ = (L1 * L1 - L2 * L2 + d * d) / (2 * d); h = math.sqrt(max(0.0, L1 * L1 - a_ * a_))
    E1 = S + Dn * a_ + pv * h
    M2 = dict(M)
    R1 = (E - S).normalized().rotation_difference((E1 - S).normalized()).to_matrix().to_4x4()
    M2['upperarm_l'] = Matrix.Translation(S) @ R1 @ Matrix.Translation(-S) @ M['upperarm_l']
    lo = Matrix.Translation(S) @ R1 @ Matrix.Translation(-S) @ M['lowerarm_l']
    R2 = lo.to_3x3().col[1].normalized().rotation_difference((Wn - E1).normalized()).to_matrix().to_4x4()
    M2['lowerarm_l'] = Matrix.Translation(E1) @ R2 @ Matrix.Translation(-E1) @ lo
    # Unterarmdrehung halb mitnehmen
    return M2


def mische(A, Bm, w):
    q = A.to_quaternion().slerp(Bm.to_quaternion(), w); p = A.translation.lerp(Bm.translation, w)
    return Matrix.LocRotScale(p, q, None)


NAH, FERN = 0.07, 0.15
for clip, k in KEY.items():
    act = bpy.data.actions['ego_makarov_' + clip]
    s_act = [x for x in bpy.data.actions if x.name.startswith('Rig|') and x.name.endswith(k)][0]
    src.animation_data.action = s_act; src.animation_data.action_slot = s_act.slots[0]
    tgt.animation_data.action = act
    f0, f1 = int(round(s_act.frame_range[0])), int(round(s_act.frame_range[1]))
    ws = []; Ms = []
    for f in range(f0, f1 + 1):
        setze_bild('ego_makarov_' + clip, f)
        Mf = {pb.name: TW @ pb.matrix for pb in tgt.pose.bones}
        B, _, _, _ = gun_rahmen(); Bn = Matrix.LocRotScale(B.translation, B.to_quaternion(), None)
        # Gewicht: wie nah ist die Vorlagen-Stützhand ihrer eigenen Haltelage (nicht dem neuen Entwurf, der weit davon liegen darf)
        ziel = Bn @ REF_HL
        d = (Mf['hand_l'].translation - ziel.translation).length
        w = min(1.0, max(0.0, (FERN - d) / (FERN - NAH))); w = w * w * (3 - 2 * w)
        if (mag_rel() - MAG0).length * 0.825 > 0.004: w = 0.0   # Magazin nicht eingesetzt: Hand arbeitet am Magazin
        _, up_, _, _ = gun_rahmen()
        if (Mf['middle_01_l'].translation - B.translation).dot(up_) > 0.045: w = 0.0   # Hand oben am Schlitten (Durchladen)
        ws.append(w); Ms.append((Mf, Bn))
    # zeitlich glätten
    wg = [sum(ws[max(0, i - 3): i + 4]) / len(ws[max(0, i - 3): i + 4]) for i in range(len(ws))]
    keys = {}
    for i, f in enumerate(range(f0, f1 + 1)):
        Mf, Bn = Ms[i]; M2 = dict(Mf)
        for g in TR: M2[g] = M2['hand_r'] @ ENTWURF[g]
        w = wg[i]
        if w > 0.01:
            Hz = mische(Mf['hand_l'], Bn @ ENTWURF['hand_l'], w)
            M2 = ik(M2, Hz.translation, Hz)
            M2['hand_l'] = Hz
            for g in UNTER['hand_l'][1:]:
                alt_rel = Mf['hand_l'].inverted() @ Mf[g]
                M2[g] = Hz @ mische(alt_rel, ENTWURF[g], w)
        for g in (TR + (['upperarm_l', 'lowerarm_l'] + UNTER['hand_l'] if w > 0.01 else [])):
            b = tgt.data.bones[g]; p = b.parent.name
            keys.setdefault(g, {})[f] = ((M2[p] @ REST_I[p] @ REST[g]).inverted() @ M2[g]).to_quaternion()
    for g, fr in keys.items():
        pb = tgt.pose.bones[g]; prev = None
        for f, q in sorted(fr.items()):
            if prev is not None and q.dot(prev) < 0: q = -q
            pb.rotation_mode = 'QUATERNION'; pb.rotation_quaternion = q; pb.keyframe_insert('rotation_quaternion', frame=f); prev = q
    print('ANGEWENDET', clip, 'Stützhand-Gewicht max', round(max(wg), 2), 'Bilder mit Stützgriff', sum(1 for x in wg if x > 0.5), '/', len(wg), flush=True)
tgt.animation_data.action = None; src.animation_data.action = None
bpy.ops.wm.save_as_mainfile(filepath=a[1])
import shutil; shutil.copy(a[0].replace('.blend', '_bericht.json'), a[1].replace('.blend', '_bericht.json'))
