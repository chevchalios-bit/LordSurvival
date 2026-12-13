"""v2.1-Armhaut auf das 7DtD-Skelett (FP_ARM_M) umsetzen: Netz knochenweise in die 7DtD-Bindlage/-Längen verformen,
Gewichte vom 7DtD-Netz übernehmen (je Körperteil getrennt). Ausgabe npz für bau7_paket.py (HAUT=...)."""
import sys, json, numpy as np
import os as _os; _HIER = _os.path.dirname(_os.path.abspath(__file__)); _TOOLS = _os.path.dirname(_HIER)
# Windows/PC 12.12.: Pfade relativ zum Repo, 7DtD-Auszug aus LS_7DTD_EGO (Standard I:\LordSurvival\_quellen\7dtd_ego, ROT, nur privat)
Q = _os.path.join(_os.environ.get('LS_7DTD_EGO', r'I:\LordSurvival\_quellen\7dtd_ego'), '')
sys.path.insert(0, _HIER)
import glbio
from scipy.spatial import cKDTree
SRC = sys.argv[1] if len(sys.argv) > 1 else _os.path.normpath(_os.path.join(_TOOLS, '..', '..', 'game', 'assets', 'waffen', 'arme', 'spieler_arme.glb'))
OUT = sys.argv[2] if len(sys.argv) > 2 else _os.path.join(__import__('tempfile').gettempdir(), 'a7', 'haut7.npz')
import os
HANDBREITE = os.environ.get('HANDBREITE', '1') == '1'
SK = json.load(open(_os.path.join(_HIER, 'arm7_skel.json'))); S = np.diag([-1., 1, 1, 1])
FB = SK['bones']; FW = {n: np.linalg.inv(S @ np.array(m) @ S) for n, m in zip(FB, SK['bindposes'])}
fp = lambda n: FW[n][:3, 3]
j0, a0 = glbio.lies(Q + 'arme/FP_ARM_M.glb')
FP_P = a0(0).astype(float); FP_J = a0(3).astype(int); FP_W = a0(4).astype(float); FP_W /= FP_W.sum(1, keepdims=True)
j, acc = glbio.lies(SRC); sk = j['skins'][0]
IB = acc(sk['inverseBindMatrices']).reshape(-1, 4, 4).transpose(0, 2, 1)
VN = [j['nodes'][i]['name'] for i in sk['joints']]; VW = {n: np.linalg.inv(m) for n, m in zip(VN, IB)}
vp = lambda n: VW[n][:3, 3]
pr = j['meshes'][0]['primitives'][0]; at = pr['attributes']
P = acc(at['POSITION']).astype(float); N = acc(at['NORMAL']).astype(float); UV = acc(at['TEXCOORD_0']).astype(np.float32)
J = acc(at['JOINTS_0']).astype(int); W = acc(at['WEIGHTS_0']).astype(float); W /= W.sum(1, keepdims=True)
I = acc(pr['indices']).astype(np.uint32)
F = {'Index': 'index', 'Middle': 'middle', 'Ring': 'ring', 'Pinky': 'pinky'}

def nrm(v): return v / np.linalg.norm(v)
def tip(vb, child_dir):
    """Ende eines Endglieds aus dem Netz: weitester Punkt entlang der Richtung unter den Ecken mit Gewicht auf vb."""
    k = VN.index(vb); m = ((J == k) * W).sum(1) > 0.5
    h = vp(vb); d = child_dir
    return h + d * max(0.005, ((P[m] - h) @ d).max())

# Zuordnung je Seite: v2.1-Knochen -> (7DtD-Kopf, 7DtD-Ende, v2.1-Kopf, v2.1-Ende, Querachse-Gruppe)
X = {}
for s, v in (('Right', 'r'), ('Left', 'l')):
    qf = nrm(fp(f'{s}HandIndex2') - fp(f'{s}HandPinky2')); qv = nrm(vp(f'index_01_{v}') - vp(f'pinky_01_{v}'))
    bw_f = np.linalg.norm(fp(f'{s}HandIndex2') - fp(f'{s}HandPinky2')); bw_v = np.linalg.norm(vp(f'index_01_{v}') - vp(f'pinky_01_{v}'))
    X[f'clavicle_{v}'] = (fp(f'{s}Shoulder'), fp(f'{s}Arm'), vp(f'clavicle_{v}'), vp(f'upperarm_{v}'), qf, qv, 1)
    X[f'upperarm_{v}'] = (fp(f'{s}Arm'), fp(f'{s}ForeArm'), vp(f'upperarm_{v}'), vp(f'lowerarm_{v}'), qf, qv, 1)
    X[f'lowerarm_{v}'] = (fp(f'{s}ForeArm'), fp(f'{s}Hand'), vp(f'lowerarm_{v}'), vp(f'hand_{v}'), qf, qv, 1)
    X[f'hand_{v}'] = (fp(f'{s}Hand'), fp(f'{s}HandMiddle2'), vp(f'hand_{v}'), vp(f'middle_01_{v}'), qf, qv, (bw_f / bw_v) if HANDBREITE else 1)
    for A, a in F.items():
        ch = [f'{s}Hand{A}2', f'{s}Hand{A}4', f'{s}Hand{A}5', f'{s}Hand{A}6']
        vv = [f'{a}_01_{v}', f'{a}_02_{v}', f'{a}_03_{v}']
        vt = tip(vv[2], nrm(vp(vv[2]) - vp(vv[1])))
        vpos = [vp(x) for x in vv] + [vt]
        for k in range(3): X[vv[k]] = (fp(ch[k]), fp(ch[k + 1]), vpos[k], vpos[k + 1], qf, qv, 1)
    tv = [f'thumb_01_{v}', f'thumb_02_{v}', f'thumb_03_{v}']; vt = tip(tv[2], nrm(vp(tv[2]) - vp(tv[1])))
    vpos = [vp(x) for x in tv] + [vt]
    for k in range(3): X[tv[k]] = (fp(f'{s}HandThumb{k+1}'), fp(f'{s}HandThumb{k+2}'), vpos[k], vpos[k + 1], qf, qv, 1)

def rahmen(d, q):
    q = nrm(q - d * (q @ d)); return np.stack([d, q, np.cross(d, q)], 1)
T = {}
for b, (fh, ft, vh, vt, qf, qv, br) in X.items():
    df, dv = nrm(ft - fh), nrm(vt - vh); Rf, Rv = rahmen(df, qf), rahmen(dv, qv)
    sc = np.diag([np.linalg.norm(ft - fh) / np.linalg.norm(vt - vh), br, 1.0])
    M = Rf @ sc @ Rv.T; R = Rf @ Rv.T
    T[b] = (M, R, vh, fh)
# Rumpf/Kopf/Beine: starr wie die Schlüsselbeine im Mittel
mitte_f = (fp('RightShoulder') + fp('LeftShoulder')) / 2; mitte_v = (vp('clavicle_r') + vp('clavicle_l')) / 2
Rr = (T['clavicle_r'][1] + T['clavicle_l'][1]) / 2; U, _, Vt = np.linalg.svd(Rr); Rr = U @ Vt
for b in VN:
    if b not in T: T[b] = (Rr, Rr, mitte_v, mitte_f)
P2 = np.zeros_like(P); N2 = np.zeros_like(N)
for k, b in enumerate(VN):
    M, R, vh, fh = T[b]; w = ((J == k) * W).sum(1)[:, None]
    if not w.any(): continue
    if b.startswith('hand_') and os.environ.get('HANDSANFT', '1') == '1':
        fh_, ft_, vh_, vt_, qf_, qv_, br_ = X[b]; dv_ = nrm(vt_ - vh_); Lv = np.linalg.norm(vt_ - vh_)
        Rv_ = rahmen(dv_, qv_); Rf_ = rahmen(nrm(ft_ - fh_), qf_); r_ = np.linalg.norm(ft_ - fh_) / Lv
        loc = (P - vh) @ Rv_; u = np.clip(loc[:, 0] / Lv, 0, 1); u = u * u * (3 - 2 * u)
        loc2 = loc.copy(); loc2[:, 0] *= 1 + (r_ - 1) * u; loc2[:, 1] *= 1 + (br_ - 1) * u
        P2 += w * (loc2 @ Rf_.T + fh); N2 += w * (N @ R.T); continue
    P2 += w * ((P - vh) @ M.T + fh); N2 += w * (N @ R.T)
N2 /= np.linalg.norm(N2, axis=1, keepdims=True)
# Handgelenk-Stufe der Quelle (Handstück größer als Unterarm) glätten: Taubin im Band um das Handgelenk, Ecken verschmolzen
NIT = int(os.environ.get('GLATT_IT', '0'))
if NIT > 0:
    key = np.round(P / 1e-5).astype(np.int64); _, grp = np.unique(key, axis=0, return_inverse=True); grp = grp.ravel(); ng = grp.max() + 1
    G = np.zeros((ng, 3)); np.add.at(G, grp, P2); cnt = np.bincount(grp, minlength=ng)[:, None]; G /= cnt
    Ii = I.reshape(-1, 3); eg = np.concatenate([grp[Ii[:, [0, 1]]], grp[Ii[:, [1, 2]]], grp[Ii[:, [2, 0]]]]); eg = np.unique(np.sort(eg, 1), axis=0); eg = eg[eg[:, 0] != eg[:, 1]]
    gew = np.zeros(ng)
    for s_ in ('Right', 'Left'):
        e0, e1 = fp(f'{s_}ForeArm'), fp(f'{s_}Hand'); L = np.linalg.norm(e1 - e0); d = (e1 - e0) / L
        t = (G - e0) @ d / L; rad = np.linalg.norm((G - e0) - np.outer((G - e0) @ d, d), axis=1)
        a0, a1 = float(os.environ.get('GB0', '0.84')), float(os.environ.get('GB1', '1.14'))
        w_ = np.clip(np.minimum((t - a0) / 0.06, (a1 - t) / 0.06), 0, 1) * (rad < 0.05) * ((G[:, 0] < 0) if s_ == 'Right' else (G[:, 0] >= 0))
        gew = np.maximum(gew, w_)
    deg = np.bincount(eg.ravel(), minlength=ng)[:, None]
    def lap(X):
        S_ = np.zeros_like(X); np.add.at(S_, eg[:, 0], X[eg[:, 1]]); np.add.at(S_, eg[:, 1], X[eg[:, 0]]); return S_ / np.maximum(deg, 1) - X
    for it in range(NIT):
        G += (0.6 * gew)[:, None] * lap(G)
        if os.environ.get('TAUBIN') == '1': G += (-0.63 * gew)[:, None] * lap(G)
    P2 = G[grp]
    # Normalen im Band neu aus der Fläche
    Fn = np.cross(P2[Ii[:, 1]] - P2[Ii[:, 0]], P2[Ii[:, 2]] - P2[Ii[:, 0]]); NG = np.zeros((ng, 3))
    for c in range(3): np.add.at(NG, grp[Ii[:, c]], Fn)
    NG /= np.maximum(np.linalg.norm(NG, axis=1, keepdims=True), 1e-12)
    if np.mean(np.sum(NG[grp] * N2, 1)) < 0: NG = -NG
    wb = np.clip(gew * 1.5, 0, 1)[grp][:, None]; N2 = N2 * (1 - wb) + NG[grp] * wb; N2 /= np.linalg.norm(N2, axis=1, keepdims=True)
    print('geglaettet', int((gew > 0).sum()), 'Ecken im Handgelenkband')
if os.environ.get('NORMNEU', '1') == '1':
    # Normalen aus der Fläche neu (über UV-Nähte verschmolzen); die Quellnormalen haben am Handgelenk einen Sprung
    key = np.round(P / 1e-5).astype(np.int64); _, grp = np.unique(key, axis=0, return_inverse=True); grp = grp.ravel(); ng = grp.max() + 1
    Ii = I.reshape(-1, 3); Fn = np.cross(P2[Ii[:, 1]] - P2[Ii[:, 0]], P2[Ii[:, 2]] - P2[Ii[:, 0]]); NG = np.zeros((ng, 3))
    for c in range(3): np.add.at(NG, grp[Ii[:, c]], Fn)
    NG /= np.maximum(np.linalg.norm(NG, axis=1, keepdims=True), 1e-12)
    if np.mean(np.sum(NG[grp] * N2, 1)) < 0: NG = -NG
    print('Normalen neu, mittlere Abweichung zur Quelle %.1f Grad' % np.degrees(np.arccos(np.clip(np.sum(NG[grp] * N2, 1), -1, 1))).mean())
    N2 = NG[grp]
# Gewichte vom 7DtD-Netz: Familie je Ecke (aus dem v2.1-Hauptknochen), nur passende FP-Ecken als Spender
def fam(name):
    for s in ('Right', 'Left'):
        if name.startswith(s):
            r = name[len(s):]
            for A in ('Index', 'Middle', 'Ring', 'Pinky', 'Thumb'):
                if r.startswith('Hand' + A): return s + A
            if r.startswith('Hand') or r.startswith('Wrist'): return s + 'Hand'
            if r.startswith('ForeArm') or r.startswith('Elbow'): return s + 'Unterarm'
            if r.startswith('Arm'): return s + 'Oberarm'
            if r.startswith('Shoulder'): return s + 'Schulter'
    return 'Rumpf'
VF = {}
for b in VN:
    s = 'Right' if b.endswith('_r') else 'Left' if b.endswith('_l') else None
    if s is None: VF[b] = 'Rumpf'; continue
    t = b[:-2]
    if t.startswith('thumb'): VF[b] = s + 'Thumb'
    elif t.split('_')[0] in F.values(): VF[b] = s + [A for A, a in F.items() if a == t.split('_')[0]][0]
    elif t == 'hand': VF[b] = s + 'Hand'
    elif t == 'lowerarm': VF[b] = s + 'Unterarm'
    elif t == 'upperarm': VF[b] = s + 'Oberarm'
    elif t == 'clavicle': VF[b] = s + 'Schulter'
    else: VF[b] = 'Rumpf'
# FP-Ecke gehört zu Familie f, wenn sie dort >= 0.25 Gewicht hat
FPfam = np.zeros((len(FP_P), 0)); fams = sorted(set(VF.values()) | {fam(n) for n in FB})
fw = np.zeros((len(FP_P), len(fams)))
for c in range(4):
    for i_, n in enumerate(FB): fw[:, fams.index(fam(n))] += np.where(FP_J[:, c] == i_, FP_W[:, c], 0)
# Nachbarn je Familie (Hand-Familie darf auch Finger-Grundglied-Spender nehmen: über Schwelle 0.25 abgedeckt)
vfam = np.array([fams.index(VF[VN[k]]) for k in J[np.arange(len(J)), W.argmax(1)]])
W7 = np.zeros((len(P2), len(FB)))
for fi, f in enumerate(fams):
    m = vfam == fi
    if not m.any(): continue
    don = np.where(fw[:, fi] >= 0.25)[0]
    if len(don) < 4:  # Rumpf: nichts im 7DtD-Netz -> an Schulter
        don = np.where(fw[:, fams.index(f.replace('Rumpf', 'RightSchulter'))] >= 0.25)[0] if f == 'Rumpf' else np.arange(len(FP_P))
    tr = cKDTree(FP_P[don]); d, ix = tr.query(P2[m], k=4); wd = 1 / np.maximum(d, 1e-4) ** 2; wd /= wd.sum(1, keepdims=True)
    rows = np.where(m)[0]
    for c in range(4):
        src = don[ix[:, c]]
        for cc in range(4): np.add.at(W7, (rows, FP_J[src, cc]), wd[:, c] * FP_W[src, cc])
# Rumpf-Ecken: nach Seite an die jeweilige Schulter
rm = vfam == fams.index('Rumpf') if 'Rumpf' in fams else np.zeros(len(P2), bool)
if rm.any():
    W7[rm] = 0; W7[rm & (P2[:, 0] < 0), FB.index('RightShoulder')] = 1; W7[rm & (P2[:, 0] >= 0), FB.index('LeftShoulder')] = 1
if os.environ.get('GEW', 'v21') == 'v21':
    # eigene v2.1-Gewichte auf 7DtD-Knochen; Unterarm über ForeArm + ForeArmRoll1–4 nach Lage verteilt (Drehung)
    ZU = {}
    for s_, v in (('Right', 'r'), ('Left', 'l')):
        ZU[f'clavicle_{v}'] = f'{s_}Shoulder'; ZU[f'upperarm_{v}'] = f'{s_}Arm'; ZU[f'hand_{v}'] = f'{s_}Hand'
        for A, a in F.items():
            for k, n in ((1, 2), (2, 4), (3, 5)): ZU[f'{a}_0{k}_{v}'] = f'{s_}Hand{A}{n}'
        for k in (1, 2, 3): ZU[f'thumb_0{k}_{v}'] = f'{s_}HandThumb{k}'
    W7 = np.zeros((len(P2), len(FB)))
    for c in range(4):
        for k, b in enumerate(VN):
            m = (J[:, c] == k) & (W[:, c] > 0)
            if not m.any(): continue
            if b.startswith('lowerarm'):
                s_ = 'Right' if b.endswith('_r') else 'Left'
                kette = [f'{s_}ForeArm', f'{s_}ForeArmRoll1', f'{s_}ForeArmRoll2', f'{s_}ForeArmRoll3', f'{s_}ForeArmRoll4']
                e0, e1 = fp(f'{s_}ForeArm'), fp(f'{s_}Hand'); L = np.linalg.norm(e1 - e0); d = (e1 - e0) / L
                tk = np.array([(fp(n) - e0) @ d / L for n in kette]); tk[0] = 0.0
                t = np.clip((P2[m] - e0) @ d / L, 0, 1)
                i1 = np.clip(np.searchsorted(tk, t), 1, len(tk) - 1); i0 = i1 - 1
                f = np.clip((t - tk[i0]) / np.maximum(tk[i1] - tk[i0], 1e-6), 0, 1)
                rows = np.where(m)[0]
                np.add.at(W7, (rows, np.array([FB.index(kette[i]) for i in i0])), W[m, c] * (1 - f))
                np.add.at(W7, (rows, np.array([FB.index(kette[i]) for i in i1])), W[m, c] * f)
            else:
                tgt = ZU.get(b, 'RightShoulder' if b.endswith('_r') else 'LeftShoulder' if b.endswith('_l') else None)
                if tgt is None:
                    rows = np.where(m)[0]; side = np.where(P2[rows, 0] < 0, FB.index('RightShoulder'), FB.index('LeftShoulder'))
                    np.add.at(W7, (rows, side), W[m, c])
                else: W7[m, FB.index(tgt)] += W[m, c]
    print('Rollknochen-Lagen r', [round(float(x), 2) for x in [(fp(n) - fp('RightForeArm')) @ nrm(fp('RightHand') - fp('RightForeArm')) for n in ['RightForeArmRoll1', 'RightForeArmRoll2', 'RightForeArmRoll3', 'RightForeArmRoll4', 'RightHand']]])
T0, T1 = float(os.environ.get('GL0', '0.82')), float(os.environ.get('GL1', '1.06'))
if T1 > T0:
    for s_ in ('Right', 'Left'):
        e0, e1 = fp(f'{s_}ForeArm'), fp(f'{s_}Hand'); L = np.linalg.norm(e1 - e0); d = (e1 - e0) / L
        t = (P2 - e0) @ d / L
        ib = [FB.index(f'{s_}ForeArmRoll3'), FB.index(f'{s_}ForeArmRoll4'), FB.index(f'{s_}Hand')]
        sub = W7[:, ib].sum(1); tot = W7.sum(1)
        m = (sub > 0.999 * tot) & (t > T0 - 0.1) & (t < T1 + 0.05) & (tot > 0)
        u = np.clip((t[m] - T0) / (T1 - T0), 0, 1); u = u * u * (3 - 2 * u)
        r3 = np.clip((T0 - t[m]) / 0.1, 0, 1)
        W7[m] = 0
        W7[m, ib[2]] = u; W7[m, ib[1]] = (1 - u) * (1 - r3); W7[m, ib[0]] = (1 - u) * r3
o = np.argsort(-W7, 1)[:, :4]; w4 = np.take_along_axis(W7, o, 1); w4 /= w4.sum(1, keepdims=True)
print('Ecken', len(P2), 'Familien', {f: int((vfam == i).sum()) for i, f in enumerate(fams) if (vfam == i).any()})
print('Hand r 7DtD', fp('RightHand').round(3), 'v2.1->', ((vp('hand_r') - T['hand_r'][2]) @ T['hand_r'][0].T + T['hand_r'][3]).round(3))
imgs = []
for im in j.get('images', []):
    bv = j['bufferViews'][im['bufferView']]
    raw = open(SRC, 'rb').read(); L = int.from_bytes(raw[12:16], 'little'); o0 = 20 + L + 8
    imgs.append((im.get('mimeType', 'image/png'), raw[o0 + bv.get('byteOffset', 0): o0 + bv.get('byteOffset', 0) + bv['byteLength']]))
if os.environ.get('POLSTER', '1') == '1' and imgs:
    # Texturinseln ausdehnen: Rand bekommt die Farbe der nächsten Inselpixel (sonst zieht Mipmap das Schwarz in die Naht)
    import io
    from PIL import Image, ImageDraw
    from scipy.ndimage import distance_transform_edt
    neu = []
    for mt, b in imgs:
        im = Image.open(io.BytesIO(b)); mode = im.mode; A = np.array(im); Hh, Ww = A.shape[:2]
        mk = Image.new('L', (Ww, Hh), 0); dr = ImageDraw.Draw(mk)
        for f in I.reshape(-1, 3): dr.polygon([(UV[k, 0] * Ww, UV[k, 1] * Hh) for k in f], fill=255, outline=255)
        M = np.array(mk) > 0
        dist, (iy, ix) = distance_transform_edt(~M, return_indices=True)
        sel = (~M) & (dist <= 48)
        A2 = A.copy(); A2[sel] = A[iy[sel], ix[sel]]
        bio = io.BytesIO(); Image.fromarray(A2, mode).save(bio, 'PNG' if 'png' in mt else 'JPEG', **({} if 'png' in mt else {'quality': 95}))
        neu.append((mt, bio.getvalue()))
    imgs = neu
    print('Texturinseln ausgedehnt', len(imgs))
mat = j['materials'][pr.get('material', 0)]; tex = [t['source'] for t in j['textures']]
np.savez(OUT, P=P2.astype(np.float32), N=N2.astype(np.float32), UV=UV, J=o.astype(np.uint16), W=w4.astype(np.float32), I=I,
         mat=json.dumps(mat), tex=json.dumps(tex), samplers=json.dumps(j.get('samplers', [])), texdefs=json.dumps(j['textures']),
         **{f'img{i}': np.frombuffer(b, np.uint8) for i, (mt, b) in enumerate(imgs)}, mimes=json.dumps([mt for mt, b in imgs]))
print('->', OUT)
