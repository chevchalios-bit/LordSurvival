"""Arme direkt aus der v2.1-Figur schneiden (ohne Lochkappen), Uhr-/Bandflächen am Handgelenk behalten und im Albedo hautfarben übermalen.
Ausgabe: glb mit Skin/Material/Texturen, als SRC für haut7.py.  python3 figur_arme.py <spieler.glb> <aus.glb>"""
import sys, json, struct, io, numpy as np
sys.path.insert(0, '/home/user/anim/arm7')
import glbio
from PIL import Image, ImageDraw, ImageFilter
SRC, OUT = sys.argv[1], sys.argv[2]
j, acc = glbio.lies(SRC); raw = open(SRC, 'rb').read(); L0 = int.from_bytes(raw[12:16], 'little'); B0 = 20 + L0 + 8
pr = j['meshes'][0]['primitives'][0]; at = pr['attributes']
P = acc(at['POSITION']).astype(np.float32); N = acc(at['NORMAL']).astype(np.float32); UV = acc(at['TEXCOORD_0']).astype(np.float32)
J = acc(at['JOINTS_0']).astype(np.uint16); W = acc(at['WEIGHTS_0']).astype(np.float32); I = acc(pr['indices']).reshape(-1, 3)
sk = j['skins'][0]; JN = [j['nodes'][i]['name'] for i in sk['joints']]; IBM = acc(sk['inverseBindMatrices']).astype(np.float32)
def bild(i):
    bv = j['bufferViews'][j['images'][i]['bufferView']]; o = B0 + bv.get('byteOffset', 0)
    return Image.open(io.BytesIO(raw[o:o + bv['byteLength']]))
tex = [t['source'] for t in j['textures']]; mat = j['materials'][pr.get('material', 0)]
alb = bild(tex[mat['pbrMetallicRoughness']['baseColorTexture']['index']]).convert('RGBA'); nor = bild(tex[mat['normalTexture']['index']]).convert('RGB')
orm = bild(tex[mat['pbrMetallicRoughness']['metallicRoughnessTexture']['index']]).convert('RGB')
A = np.asarray(alb).astype(np.float32) / 255; Hh, Ww = A.shape[:2]
keep = ('upperarm', 'lowerarm', 'hand', 'index', 'middle', 'ring', 'pinky', 'thumb'); low = keep[1:]
km = np.array([n.startswith(keep) for n in JN]); lm = np.array([n.startswith(low) for n in JN])
armw = (W * km[J]).sum(1) / np.maximum(W.sum(1), 1e-9); loww = (W * lm[J]).sum(1) / np.maximum(W.sum(1), 1e-9)
F = I[armw[I].min(1) >= 0.5]
def farbe(f):
    uc = UV[f].mean(0); pts = [uc] + [uc + (UV[k] - uc) * 0.8 for k in f]
    out = []
    for u, v in pts:
        x = min(Ww - 1, max(0, int(u * Ww))); y = min(Hh - 1, max(0, int(v * Hh))); out.append(A[y, x, :3])
    return out
def stoff_col(c):
    r, g, b = c
    return b > r * 0.95 or (r < 0.25 and g < 0.25) or (r > 0.3 and (r - b) / r > 0.6)
st = np.array([any(stoff_col(c) for c in farbe(f)) for f in F])
band = st & (loww[F].mean(1) > 0.5)
F_keep = F[~st | band]
print('Flaechen Arm', len(F), 'Aermel weg', int((st & ~band).sum()), 'Band (Haut uebermalt)', int(band.sum()))
# Band-UV-Inseln hautfarben übermalen: Hautton = Mittel der Unterarmflächen ohne Stoff
haut = np.array([np.mean(farbe(f), 0) for f in F[(~st) & (loww[F].mean(1) > 0.5)]]).mean(0)
mk = Image.new('L', (Ww, Hh), 0); dr = ImageDraw.Draw(mk)
for f in F[band]: dr.polygon([(UV[k, 0] * Ww, UV[k, 1] * Hh) for k in f], fill=255, outline=255)
mk = mk.filter(ImageFilter.MaxFilter(9)); M = np.asarray(mk) > 0
rng = np.random.default_rng(1); nz = rng.normal(0, 0.015, (Hh, Ww, 1)).astype(np.float32)
A2 = A.copy(); A2[M, :3] = np.clip(haut[None] + nz[M], 0, 1); A2[M, 3] = 1
alb2 = Image.fromarray((A2 * 255).astype(np.uint8), 'RGBA')
Nn = np.asarray(nor).copy(); Nn[M] = (128, 128, 255); nor2 = Image.fromarray(Nn)
O = np.asarray(orm).copy(); Hm = (~M) & (np.asarray(Image.new('L', (Ww, Hh), 0)) == 0)
O[M] = np.median(O[~M].reshape(-1, 3), 0).astype(np.uint8); orm2 = Image.fromarray(O)
# nur benutzte Ecken
used = np.unique(F_keep); remap = -np.ones(len(P), np.int64); remap[used] = np.arange(len(used))
P, N, UV, J, W = P[used], N[used], UV[used], J[used], W[used]; Ix = remap[F_keep].astype(np.uint32)
# glb schreiben
bin_ = bytearray(); bvs = []; accs = []
def put(arr, typ, ct, target=None, mm=False):
    global bin_
    while len(bin_) % 4: bin_ += b'\0'
    b = np.ascontiguousarray(arr).tobytes(); bv = {'buffer': 0, 'byteOffset': len(bin_), 'byteLength': len(b)}
    if target: bv['target'] = target
    bvs.append(bv); bin_ += b
    a = {'bufferView': len(bvs) - 1, 'componentType': ct, 'count': int(arr.shape[0]), 'type': typ}
    if mm: a['min'] = arr.min(0).tolist(); a['max'] = arr.max(0).tolist()
    accs.append(a); return len(accs) - 1
aP = put(P, 'VEC3', 5126, 34962, True); aN = put(N, 'VEC3', 5126, 34962); aU = put(UV, 'VEC2', 5126, 34962)
aJ = put(J, 'VEC4', 5123, 34962); aW = put(W, 'VEC4', 5126, 34962); aI = put(Ix.reshape(-1), 'SCALAR', 5125, 34963)
aB = put(IBM.reshape(-1, 16), 'MAT4', 5126)
imgs = []
for im, fmt in ((nor2, 'JPEG'), (alb2, 'PNG'), (orm2, 'JPEG')):
    bio = io.BytesIO(); im.save(bio, fmt, **({'quality': 95} if fmt == 'JPEG' else {}))
    while len(bin_) % 4: bin_ += b'\0'
    b = bio.getvalue(); bvs.append({'buffer': 0, 'byteOffset': len(bin_), 'byteLength': len(b)}); bin_ += b
    imgs.append({'bufferView': len(bvs) - 1, 'mimeType': 'image/jpeg' if fmt == 'JPEG' else 'image/png'})
nodes = [{'name': n} for n in JN] + [{'name': 'arme', 'mesh': 0, 'skin': 0}]
g = {'asset': {'version': '2.0', 'generator': 'figur_arme.py'}, 'scene': 0, 'scenes': [{'nodes': list(range(len(nodes)))}], 'nodes': nodes,
     'meshes': [{'primitives': [{'attributes': {'POSITION': aP, 'NORMAL': aN, 'TEXCOORD_0': aU, 'JOINTS_0': aJ, 'WEIGHTS_0': aW}, 'indices': aI, 'material': 0}]}],
     'skins': [{'joints': list(range(len(JN))), 'inverseBindMatrices': aB}],
     'materials': [dict(mat, alphaMode='OPAQUE', normalTexture={'index': 0}, pbrMetallicRoughness=dict(mat['pbrMetallicRoughness'], baseColorTexture={'index': 1}, metallicRoughnessTexture={'index': 2}))],
     'textures': [{'sampler': 0, 'source': 0}, {'sampler': 0, 'source': 1}, {'sampler': 0, 'source': 2}], 'samplers': j.get('samplers', [{}]), 'images': imgs,
     'accessors': accs, 'bufferViews': bvs}
while len(bin_) % 4: bin_ += b'\0'
g['buffers'] = [{'byteLength': len(bin_)}]
js = json.dumps(g).encode(); js += b' ' * (-len(js) % 4)
open(OUT, 'wb').write(struct.pack('<III', 0x46546C67, 2, 28 + len(js) + len(bin_)) + struct.pack('<II', len(js), 0x4E4F534A) + js + struct.pack('<II', len(bin_), 0x004E4942) + bytes(bin_))
print('->', OUT, len(P), 'Ecken', len(Ix), 'Flaechen')
