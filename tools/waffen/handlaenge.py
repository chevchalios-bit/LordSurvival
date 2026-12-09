import sys, json, struct, numpy as np
def lade(f):
    b = open(f, 'rb').read(); jl = struct.unpack('<I', b[12:16])[0]; j = json.loads(b[20:20 + jl]); b0 = 20 + jl + 8
    def acc(i):
        a = j['accessors'][i]; v = j['bufferViews'][a['bufferView']]
        ct = {5126: np.float32, 5125: np.uint32, 5123: np.uint16, 5121: np.uint8}[a['componentType']]
        nc = {'SCALAR': 1, 'VEC2': 2, 'VEC3': 3, 'VEC4': 4, 'MAT4': 16}[a['type']]
        return np.frombuffer(b, ct, a['count'] * nc, b0 + v.get('byteOffset', 0) + a.get('byteOffset', 0)).reshape(a['count'], nc)
    at = j['meshes'][0]['primitives'][0]['attributes']; sk = j['skins'][0]
    names = [j['nodes'][i]['name'] for i in sk['joints']]; ibm = acc(sk['inverseBindMatrices']).reshape(-1, 4, 4)
    return acc(at['POSITION']), acc(at['JOINTS_0']), acc(at['WEIGHTS_0']), names, ibm
for f in sys.argv[1:]:
    P, J, W, names, ibm = lade(f)
    out = []
    for s in 'rl':
        hb = names.index('hand_' + s); wrist = np.linalg.inv(ibm[hb].T)[:3, 3]
        js = [names.index(n) for n in names if n.endswith('_' + s) and n.split('_')[0] in ('hand', 'index', 'middle', 'ring', 'pinky', 'thumb')]
        m = np.zeros(len(P), bool)
        for k in range(4): m |= np.isin(J[:, k], js) & (W[:, k] > 0.3)
        out.append(f'{s}: {np.linalg.norm(P[m] - wrist, axis=1).max() * 1000:.1f} mm')
    print(f, *out)
