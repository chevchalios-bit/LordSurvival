"""Bild-QS 9.12. – auch Lagen: hand_glatt ohne Schweißen hatte doppelte Nahtpunkte an der Daumen-UV-Naht
unterschiedlich verschoben (bis 3 mm, Spalt mit geraden Kanten); die Lagen kommen jetzt ebenfalls aus dem Regie-Netz.
Bild-QS 9.12. (P1 dunkler Ring/Spalt am Handgelenk): Normalen der Ego-Arme an UV-Nähten waren zerrissen
(gleiche Lage, Normalen bis 170° auseinander). Übernimmt die glatten Normalen aus dem Netz der Regie-Clipdatei
(gleiches v2.1-Netz mit hand_glatt) per nächster Lage und richtet die Tangenten neu senkrecht dazu aus.
Aufruf: python3 normalen_aus_regie.py <arme.glb> <regie.glb>  (schreibt arme.glb in place)"""
import json, struct, sys
import numpy as np

def lies(p):
    f = bytearray(open(p, 'rb').read()); jl = struct.unpack('<I', f[12:16])[0]
    g = json.loads(f[20:20 + jl]); off = 20 + jl + 8
    return f, g, off

def ansicht(f, g, off, i, n):
    a = g['accessors'][i]; bv = g['bufferViews'][a['bufferView']]; st = bv.get('byteStride', n * 4)
    o = off + bv.get('byteOffset', 0) + a.get('byteOffset', 0)
    return o, st, a['count']

def hole(f, o, st, c, n):
    return np.frombuffer(bytes(f[o:o + c * st]), dtype=np.uint8).reshape(c, st)[:, :n * 4].copy().view('<f4').reshape(c, n)

def setze(f, o, st, c, n, v):
    v = np.ascontiguousarray(v.astype('<f4'))
    for i in range(c): f[o + i * st:o + i * st + n * 4] = v[i].tobytes()

arme, regie = sys.argv[1], sys.argv[2]
fa, ga, oa = lies(arme); fr, gr, orr = lies(regie)
pa = ga['meshes'][0]['primitives'][0]['attributes']; pr = gr['meshes'][0]['primitives'][0]['attributes']
P = hole(fa, *ansicht(fa, ga, oa, pa['POSITION'], 3), 3)
Q = hole(fr, *ansicht(fr, gr, orr, pr['POSITION'], 3), 3); NQ = hole(fr, *ansicht(fr, gr, orr, pr['NORMAL'], 3), 3)
nN = ansicht(fa, ga, oa, pa['NORMAL'], 3); N = hole(fa, *nN, 3)
idx = np.empty(len(P), int); dist = np.empty(len(P))
for c in range(0, len(P), 400):
    D = ((P[c:c + 400, None] - Q[None]) ** 2).sum(-1); idx[c:c + 400] = D.argmin(1); dist[c:c + 400] = np.sqrt(D.min(1))
ok = dist < 0.005
neu = N.copy(); neu[ok] = NQ[idx[ok]]; neu /= np.linalg.norm(neu, axis=1, keepdims=True)
geaendert = np.degrees(np.arccos(np.clip((neu * N).sum(1), -1, 1)))
print(f'Ecken {len(P)}, übernommen {ok.sum()}, Abstand max {dist[ok].max()*1000:.2f} mm, Normalen geändert >5°: {(geaendert > 5).sum()}, max {geaendert.max():.1f}°')
setze(fa, *nN, 3, neu)
nP = ansicht(fa, ga, oa, pa['POSITION'], 3)
P2 = P.copy(); P2[ok] = Q[idx[ok]]
print(f'Lagen angeglichen: {(dist[ok] > 1e-5).sum()} Ecken, max {dist[ok].max()*1000:.2f} mm')
setze(fa, *nP, 3, P2)
acc = ga['accessors'][pa['POSITION']]; acc['min'] = P2.min(0).tolist(); acc['max'] = P2.max(0).tolist()
if 'TANGENT' in pa:
    nT = ansicht(fa, ga, oa, pa['TANGENT'], 4); T = hole(fa, *nT, 4)
    t = T[:, :3] - neu * (T[:, :3] * neu).sum(1, keepdims=True); l = np.linalg.norm(t, axis=1, keepdims=True)
    t = np.where(l > 1e-6, t / np.maximum(l, 1e-9), T[:, :3]); T[:, :3] = t; setze(fa, *nT, 4, T)
js = json.dumps(ga, separators=(',', ':')).encode()
jl = struct.unpack('<I', fa[12:16])[0]
if len(js) <= jl: fa[20:20 + jl] = js + b' ' * (jl - len(js))
else: raise SystemExit('JSON länger als vorher, min/max nicht geschrieben')
open(arme, 'wb').write(fa)
