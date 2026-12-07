"""Nahkampfgriffe für die Ego-Arme auf dem LS-Mensch (spieler.glb): stiel_r, stiel_l, faust_r, faust_l.

Lords Regel: Haltung 1:1 aus fertigen Ego-Clips, nichts selbst errechnen. Übernommen wird die Richtung
jedes Fingerglieds im anatomischen Handrahmen (Handgelenk, Zeige-, Mittel-, Kleinfinger-Grundgelenk).
  stiel_*: bumstrum „knife Animated“ (CC BY 4.0), Clip anims Bild STIEL_BILD, rechte Hand (Messergriff
           ca. 2,6 cm, kommt dem 3-cm-Stiel am nächsten); Stielachse und Stielmitte ebenfalls aus der Quelle (Hand-Rahmen,
           auf unsere Handlänge skaliert). Links = Spiegelbild der rechten Quellhand.
           Einzige Anpassung: Kontakt an den 3-cm-Stiel des Spiels. Der Stiel wird an die Handfläche
           gelegt, danach wird jede Fingerkette als Ganzes um wenige Grad gebeugt/gestreckt, bis die
           Haut anliegt (Lücke 0–1 mm) ohne Eindringen. Die Grade stehen im Bericht.
  faust_*: 1Matzh „Fists (2025)“ (CC BY 4.0), Schlagfaust: rechte Hand aus Punch_R, linke aus Punch_L, Bild FAUST_BILD (12).
Aufruf: python griff_nahkampf.py -- <knife.glb> <fists.glb> <spieler.glb> <ausgabeordner>
Ausgabe: griffe.blend (Aktionen ego_nahkampf_<griff>), griffe_bericht.json"""
import bpy, sys, math, json, os
from mathutils import Matrix, Vector, Quaternion

A = sys.argv[sys.argv.index('--') + 1:]
MESSER, FISTS, SPIELER, AUS = A[:4]
os.makedirs(AUS, exist_ok=True)
STIEL_R = 0.015            # 3 cm Durchmesser (Auftrag Waffen-Thread)
STIEL_LEN = 0.40
STIEL_BILD = int(os.environ.get('STIEL_BILD', '0'))
STIEL_OBJ = os.environ.get('STIEL_OBJ', 'knife_knife_0'); STIEL_AKT = os.environ.get('STIEL_AKT', 'anims')
FINGER = ('thumb', 'index', 'middle', 'ring', 'pinky')
LANG = FINGER[1:]


def frame3(w, ki, km, kp):
    """Anatomischer Handrahmen: Y Handgelenk->Mittelfinger-Grundgelenk, X Klein->Zeigefinger, Z = X x Y."""
    y = (km - w).normalized(); x = (ki - kp); x = (x - y * x.dot(y)).normalized(); z = x.cross(y)
    return Matrix((x, y, z)).transposed()


def lade(pfad):
    vor = set(bpy.data.objects)
    bpy.ops.import_scene.gltf(filepath=pfad)
    neu = [o for o in set(bpy.data.objects) - vor]
    for o in [o for o in neu if o.name.startswith('Icosphere')]:
        bpy.data.objects.remove(o)
    return [o for o in set(bpy.data.objects) - vor]


def knochen(arm, prefix):
    for b in arm.pose.bones:
        if b.name == prefix or b.name.startswith(prefix + '_'):
            return b
    raise KeyError(prefix)


bpy.ops.wm.read_factory_settings(use_empty=True)
sc = bpy.context.scene


def quelle_punkte(objs, aktion, bild, namen):
    arm = [o for o in objs if o.type == 'ARMATURE'][0]
    act = [a for a in bpy.data.actions if a.name.endswith(aktion)][0]
    arm.animation_data_create(); arm.animation_data.action = act
    if act.slots: arm.animation_data.action_slot = act.slots[0]
    sc.frame_set(bild); bpy.context.view_layer.update()
    W = arm.matrix_world
    P = {k: W @ knochen(arm, n).head for k, n in namen['punkte'].items()}
    D = {}
    for f, kette in namen['finger'].items():
        pts = [W @ knochen(arm, n).head for n in kette] + [W @ knochen(arm, kette[-1]).tail]
        D[f] = [(pts[i + 1] - pts[i]).normalized() for i in range(3)]
    for f, n in namen.get('mittelhand', {}).items():
        b = knochen(arm, n); D['mc_' + f] = ((W @ b.tail) - (W @ b.head)).normalized()
    return arm, P, D


def seg_naechster(p, a_, b_):
    d = b_ - a_; t_ = max(0.0, min(1.0, (p - a_).dot(d) / d.length_squared)); return a_ + d * t_


# ---------- Quelle Stiel: Messer (Griff 2,6 cm), rechte Hand ----------
crow = lade(MESSER)
NB = dict(punkte=dict(w='R_wrist', i='R_point1', m='R_middle1', p='R_pink1', ell='R_elbow'),
          finger=dict(thumb=['R_thumb1', 'R_thumb2', 'R_thumb3'], index=['R_point1', 'R_point2', 'R_point3'],
                      middle=['R_middle1', 'R_middle2', 'R_middle3'], ring=['R_ring1', 'R_ring2', 'R_ring3'],
                      pinky=['R_pink1', 'R_pink2', 'R_pink3']))
carm, CP, CD = quelle_punkte(crow, STIEL_AKT, STIEL_BILD, NB)
dg = bpy.context.evaluated_depsgraph_get()
cb = bpy.data.objects[STIEL_OBJ].evaluated_get(dg)
cvs = [cb.matrix_world @ v.co for v in cb.data.vertices]
hand_len_s = (CP['m'] - CP['w']).length
Fs_c = frame3(CP['w'], CP['i'], CP['m'], CP['p'])
import numpy as np
loc = np.array([list(Fs_c.inverted() @ (v - CP['w'])) for v in cvs]) / hand_len_s   # Quell-Handrahmen, Einheit Handlänge
greif = np.array([0.0, 0.65, 0.2])
sel = loc[np.linalg.norm(loc - greif, axis=1) < 0.6]
for _ in range(4):   # Griffzylinder: Hauptachse der Griff-Vertices, nur innerhalb der Handbreite
    cc = sel.mean(0); axv = np.linalg.svd(sel - cc)[2][0]
    d = loc - cc; s_ = d @ axv; r_ = np.linalg.norm(d - np.outer(s_, axv), axis=1)
    sel = loc[(np.abs(s_) < 0.45) & (r_ < 0.3)]
d = sel - cc; s_ = d @ axv; rad_rel = float(np.median(np.linalg.norm(d - np.outer(s_, axv), axis=1)))
ax = Vector(axv.tolist())
if ax.x < 0: ax = -ax          # Stielachse zur Zeigefingerseite
# Stielmitte: Punkt der Achse, der der Mitte der Fingergrundgelenke (Zeige/Klein) am nächsten liegt
gm = np.array(list(Fs_c.inverted() @ ((CP['i'] + CP['p']) * 0.5 - CP['w']))) / hand_len_s
mitte = cc + axv * float((gm - cc) @ axv)
STIEL_Q = dict(achse=ax, mitte=Vector(mitte.tolist()), radius_rel=rad_rel, punkte=int(len(sel)))
unterarm_s = (CP['w'] - CP['ell']).normalized()
STIEL_Q['handgelenk_grad'] = math.degrees(unterarm_s.angle((CP['m'] - CP['w']).normalized()))
print('QUELLE STIEL', {k: (list(map(lambda x: round(x, 3), v)) if hasattr(v, 'x') else round(v, 3) if isinstance(v, float) else v) for k, v in STIEL_Q.items()})
for o in crow: bpy.data.objects.remove(o)

# ---------- Quelle Faust ----------
fists = lade(FISTS)
def NF(s):
    return dict(punkte=dict(w=f'DEF-hand.{s}', i=f'DEF-f_index.01.{s}', m=f'DEF-f_middle.01.{s}', p=f'DEF-f_pinky.01.{s}'),
                mittelhand={f: f'DEF-palm.0{k}.{s}' for k, f in ((1, 'index'), (2, 'middle'), (3, 'ring'), (4, 'pinky'))},
                finger={f: [f'DEF-{"thumb" if f == "thumb" else "f_" + f}.0{i}.{s}' for i in (1, 2, 3)] for f in FINGER})
# Schlagfaust (Bild-QS 6.12.: Block_Loop ist Deckungsfaust): je Hand ihr eigener Schlag, Bild der vollen Krümmung
FAUST_BILD = int(os.environ.get('FAUST_BILD', '12'))
_, FPR, FDR = quelle_punkte(fists, 'Punch_R', FAUST_BILD, NF('R'))
_, FPL, FDL = quelle_punkte(fists, 'Punch_L', FAUST_BILD, NF('L'))
for o in fists: bpy.data.objects.remove(o)
for a_ in list(bpy.data.actions): bpy.data.actions.remove(a_)

# ---------- Ziel ----------
lade(SPIELER)
tgt = bpy.data.objects['spieler']
if tgt.animation_data:
    tgt.animation_data.action = None
    for tr in list(tgt.animation_data.nla_tracks): tgt.animation_data.nla_tracks.remove(tr)
for a_ in list(bpy.data.actions): bpy.data.actions.remove(a_)
for pb in tgt.pose.bones: pb.matrix_basis = Matrix()
bpy.context.view_layer.update()
TW = tgt.matrix_world.copy()
REST = {b.name: TW @ b.matrix_local for b in tgt.data.bones}
REST_I = {k: m.inverted() for k, m in REST.items()}
body = bpy.data.objects['spieler_Koerper']; BW = body.matrix_world
names = {g.index: g.name for g in body.vertex_groups}
PROBEN = {}
VINFO = {}
for v in body.data.vertices:
    gs = [(names[g.group], g.weight) for g in v.groups if g.weight > 0.01]
    if not gs: continue
    tot = sum(w for _, w in gs); best = max(gs, key=lambda x: x[1])
    if best[1] > 0.3 and best[0].split('_')[0] in FINGER + ('hand', 'lowerarm') and best[0][-2:] in ('_l', '_r'):
        PROBEN.setdefault(best[0], []).append((BW @ v.co, [(n, w / tot) for n, w in gs]))
        VINFO[v.index] = (BW @ v.co, [(n, w / tot) for n, w in gs], best[0])


def lbs(M, v, ws):
    p = Vector((0, 0, 0))
    for n, w in ws: p += (M.get(n, REST[n]) @ (REST_I[n] @ v)) * w
    return p


def ziel_punkte(t):
    r = lambda n: REST[n].translation
    return dict(w=r(f'hand_{t}'), i=r(f'index_01_{t}'), m=r(f'middle_01_{t}'), p=r(f'pinky_01_{t}'))


def spiegeln(P, D):
    S = Matrix.Scale(-1, 3, Vector((1, 0, 0)))
    return {k: S @ v for k, v in P.items()}, {f: [S @ d for d in ds] for f, ds in D.items()}


MITTELHAND = False


def pose(P, D, t):
    """Fingerrichtungen aus dem Quellrahmen in den Zielrahmen, kleinste Drehung je Glied; Hand in Ruhe."""
    Fs = frame3(P['w'], P['i'], P['m'], P['p']); TP = ziel_punkte(t); Ft = frame3(TP['w'], TP['i'], TP['m'], TP['p'])
    M = {k: v.copy() for k, v in REST.items()}
    for f in FINGER:
        for i in range(3):
            n = f'{f}_0{i + 1}_{t}'
            if i > 0:
                p = f'{f}_0{i}_{t}'
                M[n] = M[p] @ REST_I[p] @ REST[n]
            if ('mc_' + f) in D and MITTELHAND:
                # je Finger relativ zum Mittelhandknochen der Quelle: unsere Mittelhand ist flach (Hand -> Grundgelenk)
                ys = D['mc_' + f]; xs = Fs.col[0] - ys * Fs.col[0].dot(ys); Fs_f = Matrix((xs.normalized(), ys, xs.normalized().cross(ys))).transposed()
                yt = (REST[f'{f}_01_{t}'].translation - REST[f'hand_{t}'].translation).normalized(); xt = Ft.col[0] - yt * Ft.col[0].dot(yt)
                Ft_f = Matrix((xt.normalized(), yt, xt.normalized().cross(yt))).transposed()
                d = Ft_f @ (Fs_f.inverted() @ D[f][i])
            else:
                d = Ft @ (Fs.inverted() @ D[f][i])
            R = M[n].to_3x3(); h = M[n].translation.copy()
            S = R.col[1].normalized().rotation_difference(d.normalized()).to_matrix()
            M[n] = Matrix.Translation(h) @ (S @ R).to_4x4()
    return M, Fs, Ft, TP


def stiel_abstand(p, c, a):
    d = p - c; return (d - a * d.dot(a)).length - STIEL_R


def kette(f, t): return [f'{f}_0{i}_{t}' for i in (1, 2, 3)]


def kette_drehen(M, f, t, grad, achse):
    """Ganze Fingerkette um ihr Grundgelenk/ihre Gelenke beugen (Verteilung 1 : 1,2 : 0,9 wie beim Faustschluss)."""
    gl = kette(f, t); M2 = dict(M)
    for j, w in enumerate((1.0, 1.2, 0.9)):
        g = gl[j]; h = M2[g].translation.copy()
        T = Matrix.Translation(h) @ Matrix.Rotation(math.radians(grad * w), 4, achse) @ Matrix.Translation(-h)
        for gg in gl[j:]: M2[gg] = T @ M2[gg]
    return M2


def finger_d(M, f, t, c, a, nur_spitze=False):
    glieder = kette(f, t)[2:] if nur_spitze else kette(f, t)
    return [stiel_abstand(lbs(M, v, ws), c, a) for g in glieder for v, ws in PROBEN[g]]


def punkte_np(M, glieder):
    import numpy as np
    return np.array([list(lbs(M, v, ws)) for g in glieder for v, ws in PROBEN[g]])


def abst_np(P, c, a):
    import numpy as np
    d = P - c; return np.linalg.norm(d - np.outer(d @ a, a), axis=1) - STIEL_R


def einpassen(M, t, c0, a0, Ft):
    """Stiel aus der Quelle an unsere Hand anpassen. Unsere Hand hat keine Mittelhandknochen (Handfläche bleibt flach,
    die Quelle wölbt sie), deshalb darf der Stiel um höchstens 30° kippen und 12 mm längs der Finger rücken; danach wird er
    an die Handfläche gelegt (Lücke 0,5 mm). Je Finger wird die ganze Kette um höchstens 20° gebeugt/gestreckt.
    Gesucht wird die Lage mit dem wenigsten Eindringen und den kleinsten Lücken, bei gleicher Güte die kleinste Abweichung."""
    import numpy as np
    WINKEL = np.arange(-20, 20.5, 1.0)
    achsen = {f: (None if f == 'thumb' else Ft.col[0].normalized()) for f in FINGER}
    vor = {}; spitzen = {}
    for f in FINGER:
        vor[f] = []; spitzen[f] = []
        for w in WINKEL:
            ax_ = a0 if f == 'thumb' else achsen[f]
            MM = kette_drehen(M, f, t, float(w), ax_)
            vor[f].append(punkte_np(MM, kette(f, t))); spitzen[f].append(spitze(MM, f, t))
    palm = punkte_np(M, [f'hand_{t}'])
    y_ = Ft.col[1].normalized(); x_ = Ft.col[0].normalized(); z_ = Ft.col[2].normalized()
    best = None
    for kx in np.arange(-30, 31, 3.0):
        for kz in np.arange(-30, 31, 3.0):
            R = Matrix.Rotation(math.radians(kx), 3, y_) @ Matrix.Rotation(math.radians(kz), 3, z_)
            a = (R @ a0).normalized(); an = np.array(a)
            for dy in np.arange(-0.012, 0.0121, 0.003):
                c = c0 + y_ * dy
                pc = Vector(palm.mean(0).tolist()); n = c - pc; n = (n - a * n.dot(a)).normalized()
                # an die Handfläche legen: Verschiebung längs n, bis die nächste Handflächenhaut 0,5 mm Abstand hat
                for _ in range(6):
                    dmin = abst_np(palm, np.array(c), an).min()
                    c = c - n * (dmin - 0.0005)
                cn = np.array(c)
                kosten = 0.0; wahl = {}
                for f in FINGER:
                    ks = []
                    for P, sp_ in zip(vor[f], spitzen[f]):
                        dm = abst_np(P, cn, an).min()
                        kk = max(0, -dm) * 20 + max(0, dm - 0.0005)
                        if f != 'thumb':   # Spitze muss hinter der Stielachse liegen (von der Handfläche aus), mind. 3 mm
                            hin = (sp_ - c).dot(n)
                            kk += max(0, 0.003 - hin) * 2
                        ks.append(kk)
                    ks = np.array(ks) + np.abs(WINKEL) * 1e-6
                    j = int(ks.argmin()); kosten += ks[j]; wahl[f] = j
                abw = math.degrees(a.angle(a0)) * 2e-5 + abs(dy) * 0.01
                k = kosten + abw
                if best is None or k < best[0]:
                    best = (k, c.copy(), a.copy(), dict(wahl), float(kx), float(kz), float(dy))
    _, c, a, wahl, kx, kz, dy = best
    mess = {}
    for f in FINGER:
        w = float(WINKEL[wahl[f]])
        M = kette_drehen(M, f, t, w, a0 if f == 'thumb' else achsen[f])
    # Daumen nach dem Kippen nochmals auf die endgültige Achse
    for f in FINGER:
        ds = finger_d(M, f, t, c, a)
        mess[f] = dict(luecke_mm=round(max(0, min(ds)) * 1000, 2), eindringen_mm=round(max(0, -min(ds)) * 1000, 2),
                       kontakt_korrektur_grad=float(WINKEL[wahl[f]]))
    abweichung = dict(stiel_gekippt_grad=round(math.degrees(a.angle(a0)), 1), kipp_um_fingerrichtung_grad=kx,
                      kipp_um_handflaechennormale_grad=kz, verschoben_laengs_finger_mm=round(dy * 1000, 1))
    return M, c, a, mess, abweichung


def daumen_nach(M, t, c, a, Ft):
    """Bild-QS P2 (6.12.): Daumen 5–10° stärker zum Mittelfinger beugen. Geprüft werden Beugung des ganzen Daumens bzw. nur
    von Mittel- und Endglied um die Beugeachse des Glieds (Knochen-X), 5–10°, beide Richtungen. Gewählt wird die Variante, die die
    Daumenspitze am nächsten an das Mittelglied des Mittelfingers bringt, ohne Lücke > 0,5 mm oder Eindringen > 0,05 mm am Stiel."""
    tip_mid = lambda MM: min((lbs(MM, v, ws) - spitze(MM, 'thumb', t)).length for v, ws in PROBEN[f'middle_02_{t}'])
    d0 = tip_mid(M); best = None
    for ab in (1, 2):
        glieder = kette('thumb', t)[ab:]
        for grad in range(5, 11):
            for sg in (1, -1):
                M2 = dict(M)
                for j, g in enumerate(glieder):
                    ax_ = M2[g].to_3x3().col[0].normalized(); h = M2[g].translation.copy()
                    T = Matrix.Translation(h) @ Matrix.Rotation(math.radians(sg * grad / len(glieder) * (1 if j == 0 else 1)), 4, ax_) @ Matrix.Translation(-h)
                    for gg in glieder[j:]: M2[gg] = T @ M2[gg]
                # Kontakt wiederherstellen: ganzen Daumen um die Stielachse (durch sein Grundgelenk) drehen, bis 0–0,5 mm Abstand
                bestk = None
                for k10 in range(-150, 151, 5):
                    M3 = kette_drehen(M2, 'thumb', t, k10 / 10, a); dd = min(finger_d(M3, 'thumb', t, c, a))
                    sc_ = (0 if -0.00005 <= dd <= 0.0005 else 1) + abs(k10) * 1e-4
                    if bestk is None or sc_ < bestk[0]: bestk = (sc_, M3, k10 / 10)
                M2 = bestk[1]
                ds = finger_d(M2, 'thumb', t, c, a)
                dm = tip_mid(M2)
                if os.environ.get('DIAG'): print('DIAGD', t, ab, sg * grad, round(min(ds) * 1000, 2), round(dm * 1000, 1))
                if min(ds) < -0.00005 or min(ds) > 0.0005: continue
                if best is None or dm < best[0]: best = (dm, M2, sg * grad, 'ganzer Daumen' if ab == 1 else 'Mittel- und Endglied')
    if best is None or best[0] > d0 - 0.002:
        return M, dict(nachgebeugt_grad=0, hinweis='keine Variante ohne Lücke/Eindringen gefunden')
    return best[1], dict(nachgebeugt_grad=best[2], nachgebeugt_glieder=best[3], spitze_zu_mittelfinger_vorher_mm=round(d0 * 1000, 1),
                         spitze_zu_mittelfinger_nachher_mm=round(best[0] * 1000, 1))


def flaechen_von(gruppen):
    return [list(p.vertices) for p in body.data.polygons if all(i in VINFO and VINFO[i][2] in gruppen for i in p.vertices)]


def haut_bvh(M, gruppen):
    from mathutils.bvhtree import BVHTree
    fl = flaechen_von(gruppen); ids = sorted({i for f in fl for i in f}); idx = {i: k for k, i in enumerate(ids)}
    pos = [lbs(M, VINFO[i][0], VINFO[i][1]) for i in ids]
    return BVHTree.FromPolygons(pos, [[idx[i] for i in f] for f in fl])


def eindringen(M, bvh, gruppen):
    """Tiefste Eindringung (m, positiv = drin) der Hautpunkte der Gruppen in die Fläche (Vorzeichen über Flächennormale)."""
    tief = 0.0; nah = 1.0
    for g in gruppen:
        for v, ws in PROBEN.get(g, []):
            p = lbs(M, v, ws); loc, nor, _, d = bvh.find_nearest(p, 0.03)
            if loc is None: continue
            sd = (p - loc).dot(nor)
            if sd < 0: tief = max(tief, -sd)
            nah = min(nah, max(sd, 0))
    return tief, nah


HAND_FL = {}
def haut_paare(M, t):
    """Sich schneidende Hautdreiecke der Hand (ohne gemeinsame Ecke), je Knochenpaar; wie im Hauttest."""
    from mathutils.bvhtree import BVHTree
    if t not in HAND_FL:
        fl = [f for f in flaechen_von({g for g in {x[2] for x in VINFO.values()} if g.endswith('_' + t)})]
        ids = sorted({i for f in fl for i in f}); HAND_FL[t] = (fl, ids, {i: k for k, i in enumerate(ids)})
    fl, ids, idx = HAND_FL[t]
    pos = [lbs(M, VINFO[i][0], VINFO[i][1]) for i in ids]
    tri = [[idx[i] for i in f] for f in fl]
    bvh = BVHTree.FromPolygons(pos, tri)
    P = {}
    for i, j in bvh.overlap(bvh):
        if i < j and not set(tri[i]) & set(tri[j]):
            k = tuple(sorted((VINFO[fl[i][0]][2], VINFO[fl[j][0]][2]))); P[k] = P.get(k, 0) + 1
    return P


def faust_anlegen(M, t, Ft):
    """Faust an unsere Hand anpassen (Bild-QS 6.12. 22 Uhr: Haut knickt ein, Splitter). Die Quelle krümmt Mittel-/Endgelenk
    sehr stark und wölbt die Mittelhand, die wir nicht haben; die Fingerspitzen stechen sonst in die Handfläche, der Daumen
    in den Zeigefinger. Je Langfinger wird nur das Endglied, dann Mittel- und Endglied so weit geöffnet, bis die Haut der
    Fingerspitze die Handflächenhaut berührt statt durchsticht (≤ 0,5 mm Eindringen). Der Daumen wird um seine Beugeachse
    geöffnet, bis er auf Zeige- und Mittelfinger aufliegt. Die Grade stehen im Bericht."""
    mess = {}
    palm_g = [f'hand_{t}']
    for f in (LANG if os.environ.get('FAUST_OEFFNEN', '1') == '1' else ()):
        gl = kette(f, t)
        def oeffne(M, stufe, sg):
            M2 = dict(M)
            g3 = min(stufe, 30) + max(0, stufe - 60) * 0.5; g2 = min(max(0, stufe - 30), 30) + max(0, stufe - 60) * 0.5
            for g, grad in ((gl[1], g2), (gl[2], g3)):
                if grad == 0: continue
                ax_ = M2[g].to_3x3().col[0].normalized(); h = M2[g].translation.copy()
                T = Matrix.Translation(h) @ Matrix.Rotation(math.radians(sg * grad), 4, ax_) @ Matrix.Translation(-h)
                for gg in gl[gl.index(g):]: M2[gg] = T @ M2[gg]
            return M2
        def kosten(MM):
            P = haut_paare(MM, t); fg = set(gl)
            # nur Fingerspitze/Mittelglied gegen Handfläche (sichtbare Splitter in der Hohlhand)
            return sum(n for k, n in P.items() if (k[0] in fg) != (k[1] in fg) and f'hand_{t}' in k)
        k0 = kosten(M)
        sg = 1 if (basis(oeffne(M, 10, 1), gl[2]).rotation_difference(Quaternion()).angle < basis(oeffne(M, 10, -1), gl[2]).rotation_difference(Quaternion()).angle) else -1
        best = None
        for stufe in range(0, 91, 6):
            kk = kosten(oeffne(M, stufe, sg))
            if best is None or kk < best[1] - 2: best = (stufe, kk)
            if kk <= 2: break
        M = oeffne(M, best[0], sg)
        mess[f] = dict(oeffnung_grad=best[0], schnittpaare_vorher=k0, schnittpaare=best[1])
    # Daumen über Zeige- und Mittelfinger legen (Regie 21:13): Daumenballen-Drehung um drei Handachsen + Beugung der
    # Daumenglieder, Koordinatenabstieg. Kosten: Schnittpaare des Daumens mit allem außer seiner Kette (je Paar 3 mm)
    # + Abstand der Daumen-Endglied-Haut zum Mittelglied von Zeige- und Mittelfinger (Ziel: aufliegen, 0–1,5 mm).
    gl = kette('thumb', t); fg = set(gl)
    def dmin(MM, ga, gb):
        A = [lbs(MM, v, ws) for g in ga for v, ws in PROBEN[g]]; B = [lbs(MM, v, ws) for v, ws in PROBEN[gb]]
        return min((p - q).length for p in A for q in B)
    def tk(MM):
        P = haut_paare(MM, t)
        n = sum(k for kk, k in P.items() if (kk[0] in fg) != (kk[1] in fg))
        di = dmin(MM, gl[1:], f'index_02_{t}') * 1000; dm = dmin(MM, gl[2:], f'middle_02_{t}') * 1000
        # Daumen liegt VOR den Mittelgliedern (Faustvorderseite): Grundglied vor dem Zeige-Mittelglied, Endglied vor dem
        # Mittelfinger-Mittelglied, je 9 mm (Fingerradius + Daumenradius) entlang Y des Handrahmens.
        yv = Ft.col[1].normalized()
        cen = lambda g: sum((lbs(MM, v, ws) for v, ws in PROBEN[g]), Vector()) / len(PROBEN[g])
        # Unser Daumen-Endglied (41 mm) reicht quer über beide Mittelglieder: Mitte des Endglieds vor der Mitte zwischen
        # Zeige- und Mittelfinger-Mittelglied, Grundglied nur vor dem Zeigefinger (schwach gewichtet)
        # In der Faust zeigen die Grundglieder nach vorn (Schlagfläche), die Mittelglieder bilden die Unterseite; der Daumen
        # liegt quer UNTER den Mittelgliedern von Zeige- und Mittelfinger (Handflächenseite), nicht davor.
        zv = Ft.col[2].normalized()
        if (cen(f'middle_02_{t}') - MM[f'hand_{t}'].translation).dot(zv) < 0: zv = -zv
        if os.environ.get('DAUMEN_RICHTUNG', 'z') == 'y': zv = yv
        ziel_m = (cen(f'index_02_{t}') + cen(f'middle_02_{t}')) / 2 + zv * float(os.environ.get('DAUMEN_VOR', '0.017'))
        xv = Ft.col[0].normalized()   # zur Zeigefingerseite (Daumenseite der Faust)
        if os.environ.get('DAUMEN_SEITE'):
            # Daumen-Grundglied liegt seitlich am Zeige-Mittelglied an und schließt den Tunnel der Zeigefingerkrümmung
            ziel_i = cen(f'index_02_{t}') + xv * float(os.environ['DAUMEN_SEITE']) + (zv if os.environ.get('DAUMEN_SEITE_Z') else yv) * float(os.environ.get('DAUMEN_SEITE_Z', '0.004'))
        else:
            ziel_i = (cen(f'index_01_{t}') + yv * 0.012) if os.environ.get('DAUMEN_RICHTUNG', 'z') == 'y' else (cen(f'index_02_{t}') + zv * 0.017)
        e2 = float(os.environ.get('DAUMEN_E2', '0.3')) * (cen(gl[1]) - ziel_i).length * 1000; e3 = (cen(gl[2]) - ziel_m).length * 1000
        # Endglied quer zur Faust (von der Zeigefinger- zur Kleinfingerseite), Winkelabweichung in Grad gewichtet
        quer = 0.0
        if os.environ.get('DAUMEN_QUER'):
            d3 = MM[gl[2]].to_3x3().col[1].normalized()
            quer = float(os.environ['DAUMEN_QUER']) * math.degrees(d3.angle(-xv))
        kontakt = float(os.environ.get('DAUMEN_KONTAKT', '0')) * max(0.0, di - 1.0)
        return n * float(os.environ.get('DAUMEN_PAARGEWICHT', '2')) + e2 + float(os.environ.get('DAUMEN_E3', '1.5')) * e3 + quer + kontakt, n, di, dm
    def setze(M0, p):
        M2 = dict(M0)
        h = M2[gl[0]].translation.copy()
        R = Matrix.Identity(4)
        for w, ax_ in zip(p[:3], (Ft.col[0], Ft.col[1], Ft.col[2])):
            R = Matrix.Rotation(math.radians(w), 4, ax_.normalized()) @ R
        T = Matrix.Translation(h) @ R @ Matrix.Translation(-h)
        for gg in gl: M2[gg] = T @ M2[gg]
        for k_, g in ((3, gl[1]), (4, gl[2])):
            if p[k_] == 0: continue
            ax_ = M2[g].to_3x3().col[0].normalized(); hh = M2[g].translation.copy()
            T = Matrix.Translation(hh) @ Matrix.Rotation(math.radians(p[k_]), 4, ax_) @ Matrix.Translation(-hh)
            for gg in gl[gl.index(g):]: M2[gg] = T @ M2[gg]
        return M2
    p = [0.0] * 5; k0 = tk(M); best = k0
    if os.environ.get('DAUMEN_DIAG'):
        import random
        yv = Ft.col[1].normalized()
        def cenM(MM, g): return sum((lbs(MM, v, ws) for v, ws in PROBEN[g][::3]), Vector()) / len(PROBEN[g][::3])
        zm = (cenM(M, f'index_02_{t}') + cenM(M, f'middle_02_{t}')) / 2 + yv * 0.009
        bb = None
        for _ in range(3000):
            q = [random.uniform(-90, 90) for _ in range(3)] + [random.uniform(-5, 60), random.uniform(-5, 60)]
            MM = setze(M, q); e = (cenM(MM, gl[2]) - zm).length * 1000
            if bb is None or e < bb[0]: bb = (e, q)
        print('DAUMEN_DIAG', bb, flush=True)
    import itertools
    import random
    rnd = random.Random(7)   # feste Saat: gleiches Ergebnis bei jedem Lauf
    for _ in range(int(os.environ.get('DAUMEN_PROBEN', '2500'))):
        q = [round(rnd.uniform(-90, 90)) for _ in range(3)] + [round(rnd.uniform(-5, 60)), round(rnd.uniform(-5, min(60.0, float(os.environ.get('DAUMEN_IP_MAX', '90')))))]
        kk = tk(setze(M, q))
        if kk[0] < best[0]: p, best = q, kk
    print('DAUMEN_GITTER', p, best, flush=True)
    _M = setze(M, p); MM = _M; cen = lambda g: sum((lbs(MM, v, ws) for v, ws in PROBEN[g]), Vector()) / len(PROBEN[g]); yv = Ft.col[1].normalized()
    print('DAUMEN_ZIEL', 'e2', round((cen(gl[1]) - cen(f'index_02_{t}') - yv * 0.009).length * 1000, 1), 'e3', round((cen(gl[2]) - cen(f'middle_02_{t}') - yv * 0.009).length * 1000, 1), 'd_base_i', round((M[gl[0]].translation - cen(f'index_02_{t}')).length * 1000), 'd_base_m', round((M[gl[0]].translation - cen(f'middle_02_{t}')).length * 1000), 'laengen', [round(tgt.data.bones[g].length * 1000) for g in gl], flush=True)
    for schritt in (8, 4, 2, 1):
        besser = True
        while besser:
            besser = False
            for i in range(5):
                for sg in (1, -1):
                    q = list(p); q[i] += sg * schritt
                    if abs(q[i]) > 90 or (i >= 3 and q[i] < -5) or (i == 4 and q[i] > float(os.environ.get('DAUMEN_IP_MAX', '90'))): continue
                    kk = tk(setze(M, q))
                    if kk[0] < best[0] - 0.05: p, best, besser = q, kk, True
    M = setze(M, p)
    mess['thumb'] = dict(drehung_grad_quer_laengs_normale=p[:3], beugung_grad_glied2_glied3=p[3:], schnittpaare_vorher=k0[1],
                         schnittpaare=best[1], abstand_zeige_mittelglied_mm=round(best[2], 1), abstand_mittel_mittelglied_mm=round(best[3], 1))
    print('DAUMEN', mess['thumb'], flush=True)
    return M, mess


def basis(M, g):
    b = tgt.data.bones[g]; p = b.parent.name
    return ((M[p] @ REST_I[p] @ REST[g]).inverted() @ M[g]).to_quaternion()


def spitze(M, f, t):
    n = f'{f}_03_{t}'; return M[n] @ Vector((0, tgt.data.bones[n].length, 0))


ergebnis = {}
QUATS = {}
GRIFFE = [('stiel_r', CP, CD, False, 'r'), ('stiel_l', CP, CD, True, 'l'),
          ('faust_r', FPR, FDR, False, 'r'), ('faust_l', FPL, FDL, False, 'l')]
tgt.animation_data_create()
for name, P, D, sp, t in GRIFFE:
    if sp: P, D = spiegeln(P, D)
    MITTELHAND = name.startswith('faust') and os.environ.get('FAUST_MITTELHAND', '1') == '1'
    M, Fs, Ft, TP = pose(P, D, t)
    if name.startswith('faust') and os.environ.get('FAUST_WINKEL', '1') == '1':
        # Regie 21:13: reine Beugewinkel je Gelenk aus der Quelle übernehmen (Grund-, Mittel-, Endgelenk), um die eigene
        # Beugeachse (X) jedes Glieds; keine Seit-/Drehanteile, die bei Richtungsübertragung die Haut verdrehen.
        Md = M; M = {k: v.copy() for k, v in Md.items()}
        hand_dir_s = (P['m'] - P['w']).normalized()
        WINKEL = {}
        dip_max = float(os.environ.get('FAUST_DIP_MAX', '80'))
        for f in LANG:
            basis_s = D.get('mc_' + f, hand_dir_s)
            w = [math.degrees(basis_s.angle(D[f][0])), math.degrees(D[f][0].angle(D[f][1])), math.degrees(D[f][1].angle(D[f][2]))]
            w[2] = min(w[2], dip_max); WINKEL[f] = [round(x, 1) for x in w]
            if os.environ.get('FAUST_PLUS_' + f.upper()):
                w = [x + float(y) for x, y in zip(w, os.environ['FAUST_PLUS_' + f.upper()].split(','))]
            if os.environ.get('FAUST_PLUS'):   # Anpassung an unsere Hand je Gelenk (Grad, Grund/Mittel/End), im Bericht
                w = [x + float(y) for x, y in zip(w, os.environ['FAUST_PLUS'].split(','))]
            def bau(MM, sk):
                MM = dict(MM)
                for i in range(3):
                    n = f'{f}_0{i + 1}_{t}'
                    if i > 0:
                        p_ = f'{f}_0{i}_{t}'; MM[n] = MM[p_] @ REST_I[p_] @ REST[n]
                    else:
                        MM[n] = REST[n].copy()
                    ziel_d = Md[n].to_3x3().col[1].normalized()
                    h = MM[n].translation.copy(); ax_ = MM[n].to_3x3().col[0].normalized()
                    kand = []
                    for sg in (1, -1):
                        Mt = Matrix.Translation(h) @ Matrix.Rotation(math.radians(sg * w[i] * sk), 4, ax_) @ Matrix.Translation(-h) @ MM[n]
                        kand.append((Mt.to_3x3().col[1].normalized().angle(ziel_d), Mt))
                    MM[n] = min(kand, key=lambda x: x[0])[1]
                return MM
            # Fingerspitzen dürfen die Handfläche nicht durchstechen (Nägel kamen am Handrücken heraus): alle drei Winkel
            # gemeinsam um denselben Faktor verkleinern, bis Spitze/Mittelglied die Handflächenhaut nur berühren.
            sk_best = 1.0
            if os.environ.get('FAUST_SKALA', '1') == '1':
                fg_ = {f'{f}_02_{t}', f'{f}_03_{t}'}
                for sk in [1.0 - 0.025 * k for k in range(17)]:
                    Pp = haut_paare(bau(M, sk), t)
                    nn = sum(v for k, v in Pp.items() if f'hand_{t}' in k and (k[0] in fg_ or k[1] in fg_))
                    sk_best = sk
                    if nn <= int(os.environ.get('FAUST_PAARE_MAX', '2')): break
            if os.environ.get('FAUST_SKALA_FEST'): sk_best = float(os.environ['FAUST_SKALA_FEST'])
            if os.environ.get('FAUST_PIP_SUCHE') == '2':
                # Fingerspitze darf in das Handflächenpolster sinken (verdeckt), aber muss ≥ RAND mm unter der Handrückenhaut
                # bleiben (sonst Nagel am Handrücken sichtbar). Mittel-/Endgelenk öffnen, Grundgelenk bleibt.
                w0 = list(w); rand = float(os.environ.get('FAUST_RAND_MM', '8')) / 1000
                HV = PROBEN[f'hand_{t}']
                for dd in range(0, 61, 4):
                    w = [w0[0], w0[1] - dd, max(0, w0[2] - dd * 0.8)]
                    MM = bau(M, 1.0)
                    hd = Ft.col[2].normalized()
                    mid = sum((lbs(MM, v, ws) for v, ws in PROBEN[f'middle_02_{t}']), Vector()) / len(PROBEN[f'middle_02_{t}'])
                    if (mid - MM[f'hand_{t}'].translation).dot(hd) > 0: hd = -hd    # hd zeigt zum Handrücken
                    H = [lbs(MM, v, ws) for v, ws in HV]
                    schlimm = -1.0
                    for v, ws in PROBEN[f'{f}_03_{t}'] + PROBEN[f'{f}_02_{t}']:
                        p = lbs(MM, v, ws)
                        nah = [q for q in H if ((q - p) - hd * (q - p).dot(hd)).length < 0.008]
                        if not nah: continue
                        rueck = max(q.dot(hd) for q in nah)
                        schlimm = max(schlimm, p.dot(hd) - (rueck - rand))
                    if schlimm <= 0: break
                print('PIP', f, dd, round(schlimm * 1000, 1), flush=True)
                sk_best = 1.0
            if os.environ.get('FAUST_PIP_SUCHE') == '1':
                # Grundgelenk bleibt (Faust geschlossen, Daumen erreicht die Mittelglieder); Mittel-/Endgelenk öffnen, bis die
                # Spitze nur noch an der Handfläche anliegt (sonst kommen Nägel am Handrücken heraus)
                fg_ = {f'{f}_02_{t}', f'{f}_03_{t}'}; w0 = list(w)
                for dd in range(0, 61, 5):
                    w = [w0[0], w0[1] - dd, max(0, w0[2] - dd * 0.8)]
                    Pp = haut_paare(bau(M, 1.0), t)
                    nn = sum(v for k, v in Pp.items() if f'hand_{t}' in k and (k[0] in fg_ or k[1] in fg_))
                    if nn <= int(os.environ.get('FAUST_PAARE_MAX', '12')): break
                sk_best = 1.0
            M = bau(M, sk_best); WINKEL[f] = [round(x * sk_best, 1) for x in w] + [round(sk_best, 3)]
        print('WINKEL', name, WINKEL, flush=True)
    info = {}
    if name.startswith('stiel'):
        hand_len_t = (TP['m'] - TP['w']).length
        aq, mq = STIEL_Q['achse'].copy(), STIEL_Q['mitte'].copy()
        # gespiegelte Quelle: im gespiegelten Rahmen ist z umgedreht, x/y bleiben
        if sp: aq.z, mq.z = -aq.z, -mq.z
        a = (Ft @ aq).normalized(); c = TP['w'] + Ft @ (mq * hand_len_t)
        c0 = c.copy()
        if t == 'r':
            M, c, a, mess, abweichung = einpassen(M, t, c, a, Ft)
            LOESUNG_R = (c.copy(), a.copy(), {f: mess[f]['kontakt_korrektur_grad'] for f in FINGER}, abweichung)
        else:   # Spiegelbild der rechten Lösung (Körper ist zur X-Ebene symmetrisch); Spiegelung kehrt den Drehsinn um
            Sx = Matrix.Scale(-1, 3, Vector((1, 0, 0)))
            c, a = Sx @ LOESUNG_R[0], Sx @ LOESUNG_R[1]
            a_q0 = (Ft @ aq).normalized()
            for f in FINGER:
                M = kette_drehen(M, f, t, -LOESUNG_R[2][f], a_q0 if f == 'thumb' else Ft.col[0].normalized())
            mess = {}
            for f in FINGER:
                ds = finger_d(M, f, t, c, a)
                mess[f] = dict(luecke_mm=round(max(0, min(ds)) * 1000, 2), eindringen_mm=round(max(0, -min(ds)) * 1000, 2), kontakt_korrektur_grad=-LOESUNG_R[2][f])
            abweichung = dict(LOESUNG_R[3], hinweis='Spiegelbild von stiel_r')
        M, daumen_info = daumen_nach(M, t, c, a, Ft)
        mess['thumb'].update(daumen_info)
        ds = finger_d(M, 'thumb', t, c, a)
        mess['thumb'].update(luecke_mm=round(max(0, min(ds)) * 1000, 2), eindringen_mm=round(max(0, -min(ds)) * 1000, 2))
        H = M[f'hand_{t}']; Hi = H.inverted()
        palm = [lbs(M, v, ws) for v, ws in PROBEN[f'hand_{t}']]
        palm_c = sum(palm, Vector()) / len(palm)
        n_palm = c - palm_c; n_palm = (n_palm - a * n_palm.dot(a)).normalized()
        hinter = {f: round((spitze(M, f, t) - c).dot(n_palm) * 1000, 1) for f in LANG}
        dt = spitze(M, 'thumb', t)
        zm = {f: round(min((lbs(M, v, ws) - dt).length for v, ws in PROBEN[f'{f}_02_{t}']) * 1000, 1) for f in ('index', 'middle')}
        # Durchdringung von Handfläche und Unterarm (Stiel 40 cm)
        def ein_stiel(g):
            worst = 0.0
            for v, ws in PROBEN.get(g, []):
                p = lbs(M, v, ws); s = (p - c).dot(a)
                if abs(s) < STIEL_LEN / 2: worst = max(worst, -stiel_abstand(p, c, a))
            return round(worst * 1000, 2)
        palm_min = min(stiel_abstand(p, c, a) for p in palm)
        info = dict(
            mitte=[round(x, 5) for x in Hi @ c], achse=[round(x, 5) for x in (Hi.to_3x3() @ a).normalized()],
            normale=[round(x, 5) for x in (Hi.to_3x3() @ n_palm).normalized()],
            stiel_radius=STIEL_R, raum=f'Knochenraum hand_{t} (Y entlang Knochen, Meter)',
            quelle_stiel_radius_mm_skaliert=round(STIEL_Q['radius_rel'] * hand_len_t * 1000, 1),
            stiel_verschoben_mm=round((c - c0).length * 1000, 1), anpassung_an_unsere_hand=abweichung,
            messung=dict(finger=mess, handflaeche_luecke_mm=round(palm_min * 1000, 2),
                         eindringen_hand_mm=ein_stiel(f'hand_{t}'), eindringen_unterarm_mm=ein_stiel(f'lowerarm_{t}'),
                         spitzen_hinter_achse_mm=hinter, daumenspitze_zu_mittelglied_mm=zm,
                         handgelenk_grad_clip=0.0, handgelenk_grad_quelle=round(STIEL_Q['handgelenk_grad'], 1)))
        info['_c'] = list(c); info['_a'] = list(a); info['_n'] = list(n_palm)
    else:
        M, anlage = faust_anlegen(M, t, Ft) if os.environ.get('FAUST_ANLEGEN', '1') == '1' else (M, {})
        palm = [lbs(M, v, ws) for v, ws in PROBEN[f'hand_{t}']]
        dt = spitze(M, 'thumb', t)
        zm = {f: round(min((lbs(M, v, ws) - dt).length for v, ws in PROBEN[f'{f}_02_{t}']) * 1000, 1) for f in ('index', 'middle')}
        sp_palm = {f: round(min((p - spitze(M, f, t)).length for p in palm) * 1000, 1) for f in LANG}
        info = dict(messung=dict(handgelenk_grad_clip=0.0, daumenspitze_zu_mittelglied_mm=zm, fingerspitze_zu_handflaeche_mm=sp_palm), anpassung_an_unsere_hand=anlage)
    QUATS[name] = {g: basis(M, g) for f in FINGER for g in kette(f, t)}
    act = bpy.data.actions.new('ego_nahkampf_' + name); act.use_fake_user = True
    tgt.animation_data.action = act
    for f in FINGER:
        for g in kette(f, t):
            pb = tgt.pose.bones[g]
            pb.rotation_mode = 'QUATERNION'; pb.rotation_quaternion = basis(M, g)
            pb.keyframe_insert('rotation_quaternion', frame=0); pb.keyframe_insert('rotation_quaternion', frame=1)
    ergebnis[name] = info
    print('GRIFF', name, json.dumps({k: v for k, v in info.items() if not k.startswith('_')}, ensure_ascii=False))
    for pb in tgt.pose.bones: pb.matrix_basis = Matrix()

# Linke Faust = Spiegelbild der rechten (Körper symmetrisch; lokale Drehung gespiegelt = (w, x, -y, -z)), wie beim Stiel
if os.environ.get('FAUST_SPIEGEL', '1') == '1':
    QUATS['faust_l'] = {g.replace('_r', '_l'): Quaternion((q.w, q.x, -q.y, -q.z)) for g, q in QUATS['faust_r'].items()}
    act = bpy.data.actions['ego_nahkampf_faust_l']; tgt.animation_data.action = act
    for fc in list(act.fcurves) if hasattr(act, 'fcurves') else []: act.fcurves.remove(fc)
    for g, q in QUATS['faust_l'].items():
        pb = tgt.pose.bones[g]; pb.rotation_mode = 'QUATERNION'; pb.rotation_quaternion = q
        pb.keyframe_insert('rotation_quaternion', frame=0); pb.keyframe_insert('rotation_quaternion', frame=1)
    for pb in tgt.pose.bones: pb.matrix_basis = Matrix()
    ergebnis['faust_l'] = dict(gespiegelt_von='faust_r', messung=ergebnis['faust_r'].get('messung'))
# beidhändige Clips (ArmRig.AddClipPose liest je Name einen Clip für beide Hände): ego_nahkampf_stiel, ego_nahkampf_faust
for art in ('stiel', 'faust'):
    act = bpy.data.actions.new('ego_nahkampf_' + art); act.use_fake_user = True
    tgt.animation_data.action = act
    for g, q in {**QUATS[art + '_r'], **QUATS[art + '_l']}.items():
        pb = tgt.pose.bones[g]; pb.rotation_mode = 'QUATERNION'; pb.rotation_quaternion = q
        pb.keyframe_insert('rotation_quaternion', frame=0); pb.keyframe_insert('rotation_quaternion', frame=1)
    for pb in tgt.pose.bones: pb.matrix_basis = Matrix()

json.dump(dict(
    quelle_stiel=f'"knife Animated" von bumstrum, Sketchfab, CC BY 4.0, Clip {STIEL_AKT} Bild {STIEL_BILD}, rechte Hand (links gespiegelt)',
    quelle_faust=f'"Fists (2025) | First Person Animations" von 1Matzh, Sketchfab, CC BY 4.0, Clips Punch_R (rechte Hand) / Punch_L (linke Hand) Bild {FAUST_BILD}',
    stiel_quelle={k: (list(v) if hasattr(v, 'x') else v) for k, v in STIEL_Q.items()},
    griffe=ergebnis), open(os.path.join(AUS, 'griffe_bericht.json'), 'w'), indent=1, ensure_ascii=False)
json.dump({n: {g: list(q) for g, q in Q.items()} for n, Q in QUATS.items()}, open(os.path.join(AUS, 'griffe_quats.json'), 'w'))
tgt.animation_data.action = None
bpy.ops.wm.save_as_mainfile(filepath=os.path.join(AUS, 'griffe.blend'))
print('OK')
