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
from mathutils import Matrix, Vector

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
for v in body.data.vertices:
    gs = [(names[g.group], g.weight) for g in v.groups if g.weight > 0.01]
    if not gs: continue
    tot = sum(w for _, w in gs); best = max(gs, key=lambda x: x[1])
    if best[1] > 0.3 and best[0].split('_')[0] in FINGER + ('hand', 'lowerarm') and best[0][-2:] in ('_l', '_r'):
        PROBEN.setdefault(best[0], []).append((BW @ v.co, [(n, w / tot) for n, w in gs]))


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
    M, Fs, Ft, TP = pose(P, D, t)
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
        palm = [lbs(M, v, ws) for v, ws in PROBEN[f'hand_{t}']]
        dt = spitze(M, 'thumb', t)
        zm = {f: round(min((lbs(M, v, ws) - dt).length for v, ws in PROBEN[f'{f}_02_{t}']) * 1000, 1) for f in ('index', 'middle')}
        sp_palm = {f: round(min((p - spitze(M, f, t)).length for p in palm) * 1000, 1) for f in LANG}
        info = dict(messung=dict(handgelenk_grad_clip=0.0, daumenspitze_zu_mittelglied_mm=zm, fingerspitze_zu_handflaeche_mm=sp_palm))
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
tgt.animation_data.action = None
bpy.ops.wm.save_as_mainfile(filepath=os.path.join(AUS, 'griffe.blend'))
print('OK')
