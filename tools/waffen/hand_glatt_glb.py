"""hand_glatt.py (Regie d8f5acf7) direkt auf ein glb anwenden: gleiche Regel (Grenze 0,12, Anteil 0,7, 2 Runden, nur Ecken mit hand_r/hand_l-Gewicht > 0,3, keine Randecken),
Nahtecken nicht geschweißt (wie Blender-Import, Naht bleibt geschlossen). Normalen der bewegten Ecken neu. Aufruf: glatt_glb.py ein.glb aus.glb"""
import sys, json, struct, numpy as np
src, dst = sys.argv[1], sys.argv[2]
b = bytearray(open(src, 'rb').read())
jl = struct.unpack('<I', b[12:16])[0]; j = json.loads(b[20:20 + jl]); bin0 = 20 + jl + 8
def acc(i):
    a = j['accessors'][i]; v = j['bufferViews'][a['bufferView']]
    ct = {5126: np.float32, 5125: np.uint32, 5123: np.uint16, 5121: np.uint8}[a['componentType']]
    nc = {'SCALAR': 1, 'VEC2': 2, 'VEC3': 3, 'VEC4': 4}[a['type']]
    off = bin0 + v.get('byteOffset', 0) + a.get('byteOffset', 0); stride = v.get('byteStride', 0)
    assert stride in (0, nc * np.dtype(ct).itemsize)
    return np.frombuffer(b, ct, a['count'] * nc, off).reshape(a['count'], nc), off
prim = j['meshes'][0]['primitives'][0]; at = prim['attributes']
P, poff = acc(at['POSITION']); N, noff = acc(at['NORMAL']); J, _ = acc(at['JOINTS_0']); W, _ = acc(at['WEIGHTS_0']); I, _ = acc(prim['indices'])
P = P.astype(np.float64).copy(); N = N.copy(); tri = I.reshape(-1, 3).astype(np.int64)
names = [j['nodes'][i]['name'] for i in j['skins'][0]['joints']]
hj = [names.index('hand_r'), names.index('hand_l')]
hand = np.zeros(len(P), bool)
for k in range(4): hand |= np.isin(J[:, k], hj) & (W[:, k] > 0.3)
# schweißen
# wie Blender-Import: Nahtecken nicht schweißen (sie sind Rand und bleiben, die Naht bleibt geschlossen)
key = np.arange(len(P))[:, None]; _, wid, inv = np.unique(key, axis=0, return_index=True, return_inverse=True); inv = inv.ravel()
nw = len(wid); T = inv[tri]
Pw = P[wid].copy(); handw = np.zeros(nw, bool); np.logical_or.at(handw, inv, hand)
e = np.sort(np.concatenate([T[:, [0, 1]], T[:, [1, 2]], T[:, [2, 0]]]), axis=1)
eu, ec = np.unique(e, axis=0, return_counts=True)
rand = np.zeros(nw, bool); rand[eu[ec == 1].ravel()] = True
nb = [[] for _ in range(nw)]
for a_, c_ in eu: nb[a_].append(c_); nb[c_].append(a_)
def normals(Pw):
    fn = np.cross(Pw[T[:, 1]] - Pw[T[:, 0]], Pw[T[:, 2]] - Pw[T[:, 0]]); vn = np.zeros_like(Pw)
    for k in range(3): np.add.at(vn, T[:, k], fn)
    return vn / np.maximum(np.linalg.norm(vn, axis=1, keepdims=True), 1e-12)
moved = np.zeros(nw, bool); ges = 0
for _ in range(2):
    vn = normals(Pw); neu = {}
    for v in np.nonzero(handw & ~rand)[0]:
        q = Pw[nb[v]]; c = q.mean(0); ml = np.linalg.norm(q - Pw[v], axis=1).mean()
        if abs((Pw[v] - c) @ vn[v]) / ml > 0.12: neu[v] = Pw[v] + (c - Pw[v]) * 0.7
    for v, co in neu.items(): Pw[v] = co; moved[v] = True
    ges += len(neu)
vn = normals(Pw)
# zurückschreiben
P2 = Pw[inv].astype(np.float32); sel = moved[inv]
N2 = N.copy(); N2[sel] = vn[inv][sel].astype(np.float32)
b[poff:poff + P2.nbytes] = P2.tobytes(); b[noff:noff + N2.nbytes] = N2.tobytes()
# min/max des POSITION-Accessors aktualisieren (Länge der JSON gleich halten)
a = j['accessors'][at['POSITION']]; mn, mx = P2.min(0).tolist(), P2.max(0).tolist()
print('Ecken bewegt:', ges, 'max Verschiebung mm:', round(float(np.abs(P2 - P.astype(np.float32)).max() * 1000), 2), 'Hand-Ecken:', int(handw.sum()))
print('alt min/max', a.get('min'), a.get('max'), 'neu', mn, mx)
open(dst, 'wb').write(b)
