"""v2.1-Armhaut auf das 7DtD-Skelett (FP_ARM_M) umsetzen: Netz knochenweise in die 7DtD-Bindlage/-Längen verformen,
Gewichte vom 7DtD-Netz übernehmen (je Körperteil getrennt). Ausgabe npz für bau7_paket.py (HAUT=...)."""
import sys, json, numpy as np
sys.path.insert(0, '/home/user/anim/arm7')
import glbio
from scipy.spatial import cKDTree
SRC = sys.argv[1] if len(sys.argv) > 1 else '/home/user/wt_waffe/game/assets/waffen/arme/spieler_arme.glb'
OUT = sys.argv[2] if len(sys.argv) > 2 else '/tmp/a7/haut7.npz'
import os
HANDBREITE = os.environ.get('HANDBREITE', '1') == '1'
SK = json.load(open('/home/user/anim/arm7/arm7_skel.json')); S = np.diag([-1., 1, 1, 1])
FB = SK['bones']; FW = {n: np.linalg.inv(S @ np.array(m) @ S) for n, m in zip(FB, SK['bindposes'])}
fp = lambda n: FW[n][:3, 3]
j0, a0 = glbio.lies('/mnt/user-data/uploads/7dtd_ego/arme/FP_ARM_M.glb')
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
    P2 += w * ((P - vh) @ M.T + fh); N2 += w * (N @ R.T)
N2 /= np.linalg.norm(N2, axis=1, keepdims=True)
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
o = np.argsort(-W7, 1)[:, :4]; w4 = np.take_along_axis(W7, o, 1); w4 /= w4.sum(1, keepdims=True)
print('Ecken', len(P2), 'Familien', {f: int((vfam == i).sum()) for i, f in enumerate(fams) if (vfam == i).any()})
print('Hand r 7DtD', fp('RightHand').round(3), 'v2.1->', ((vp('hand_r') - T['hand_r'][2]) @ T['hand_r'][0].T + T['hand_r'][3]).round(3))
imgs = []
for im in j.get('images', []):
    bv = j['bufferViews'][im['bufferView']]
    raw = open(SRC, 'rb').read(); L = int.from_bytes(raw[12:16], 'little'); o0 = 20 + L + 8
    imgs.append((im.get('mimeType', 'image/png'), raw[o0 + bv.get('byteOffset', 0): o0 + bv.get('byteOffset', 0) + bv['byteLength']]))
mat = j['materials'][pr.get('material', 0)]; tex = [t['source'] for t in j['textures']]
np.savez(OUT, P=P2.astype(np.float32), N=N2.astype(np.float32), UV=UV, J=o.astype(np.uint16), W=w4.astype(np.float32), I=I,
         mat=json.dumps(mat), tex=json.dumps(tex), samplers=json.dumps(j.get('samplers', [])), texdefs=json.dumps(j['textures']),
         **{f'img{i}': np.frombuffer(b, np.uint8) for i, (mt, b) in enumerate(imgs)}, mimes=json.dumps([mt for mt, b in imgs]))
print('->', OUT)
