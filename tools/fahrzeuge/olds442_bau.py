#!/usr/bin/env python3
"""Olds 442 (Workshop 3850723710, KI5) -> GLB, Teile getrennt. NUR PRIVATER TEST, Lizenz unbekannt = ROT (docs/LIZENZEN.md).
Aufruf: python3 -I olds442_bau.py <mod-ordner 70oldsCutlass> <ausgabe.glb>
Einheit im FBX: 1 Einheit = 0,1 m, Z oben, vorn = +Y.  Ergebnis: Meter, Y oben, vorn = -Z (Godot). Räder werden selbst gebaut (Rad_VL/VR/HL/HR)."""
import sys, os, struct, json, math, io
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import fbx_lesen as F
import numpy as np
from PIL import Image

S = 0.1            # m je FBX-Einheit
DY = 0.666 * S     # Knoten-Verschiebung der Meshes (Lcl Translation)
RADIUS, BREITE = 0.36, 0.24
# Maße (Lord 17.12.: Auto muss zur Spielergröße 1,80 m passen). Das Mod-Auto ist nur ca. 1,07 m hoch (Sitzhöhe zu niedrig für einen 1,80-m-Fahrer),
# darum: Höhe um KY gestreckt, Bezug = tiefster Punkt der Karosserie (YG, wird zu y=0). Ergebnis: Höhe ca. 1,34 m (Cutlass real 1,34), Länge 4,9, Breite 1,87.
YG, KY = -0.396, 1.18
SPUR = 0.7556                      # Radmitte seitlich (Skript des Mods)
RADMITTE_Z_V, RADMITTE_Z_H = -1.65, 1.25   # aus den Radlauföffnungen der Karosserie gemessen (Godot-Z, vorn = -Z)
HUEFTE = (-0.435, 0.05)            # Fahrersitz: x (links = -X), z der Sitzfläche (Mitte des Schalensitzes, Modellmaß)
SITZ_AUGE = 0.74                   # Augenhöhe über der Sitzfläche für 1,80-m-Spieler (Sitzhöhe Auge ca. 0,74 m)

# Teilname im FBX -> (Teil im Spiel, Material)
TEILE = [
 ('70cut_body_coupe', 'Karosserie', 'lack'), ('70cut_hood2', 'Haube', 'lack'), ('70cut_trunkLid', 'Kofferraumdeckel', 'lack'),
 ('70cut_door_fl', 'Tuer_VL', 'lack'), ('70cut_door_fr', 'Tuer_VR', 'lack'),
 ('70cut_bumper_front0', 'Stossfaenger_V', 'lack'), ('70cut_bumper_rear0', 'Stossfaenger_H', 'lack'),
 ('70cut_windshield_front', 'Scheibe_Front', 'glas'), ('70cut_windshield_rear', 'Scheibe_Heck', 'glas'),
 ('70cut_window_fl', 'Scheibe_VL', 'glas'), ('70cut_window_fr', 'Scheibe_VR', 'glas'),
 ('70cut_window_rl', 'Scheibe_HL', 'glas'), ('70cut_window_rr', 'Scheibe_HR', 'glas'),
 ('70cut_seat_f', 'Sitz_V', 'innen'), ('70cut_seat_r', 'Sitz_H', 'innen'), ('70cut_interior_442', 'Innenraum', 'innen'),
 ('70cut_exhaust0', 'Auspuff', 'lack'), ('TIS_CarBattery', 'Batterie', 'innen'),
]
# Scharnier je Teil (FBX-Knochen, Skelett-Raum, Einheiten) -> nur als Hinweis für spätere Animation
SCHARNIER = {'Haube': (0.0, 9.42, 2.79), 'Kofferraumdeckel': (0.0, -16.93, 2.86), 'Tuer_VR': (9.07, 9.34, -0.57), 'Tuer_VL': (-9.07, 9.34, -0.57)}

def umr(p):  # FBX (x,y,z) -> Godot (x, z, -y), Meter
    return (p[0]*S, (p[2]*S + DY - YG)*KY, -p[1]*S)

def geometrie(g):
    V = F.find(g, 'Vertices')[0][1][0]; P = F.find(g, 'PolygonVertexIndex')[0][1][0]
    pos = np.array(V, dtype=np.float64).reshape(-1, 3)
    def layer(name):
        l = F.find(g, name)
        return l[0] if l else None
    nl = layer('LayerElementNormal'); ul = layer('LayerElementUV')
    N = np.array(F.find(nl, 'Normals')[0][1][0]).reshape(-1, 3) if nl else None
    U = np.array(F.find(ul, 'UV')[0][1][0]).reshape(-1, 2)
    UI = np.array(F.find(ul, 'UVIndex')[0][1][0]) if F.find(ul, 'UVIndex') else None
    # Polygon-Ecken
    idx, polys, cur = [], [], []
    for k, a in enumerate(P):
        v = a if a >= 0 else -a - 1
        cur.append((k, v))
        if a < 0: polys.append(cur); cur = []
    P_, N_, U_, I_ = [], [], [], []
    for poly in polys:
        for t in range(1, len(poly)-1):
            for (k, v) in (poly[0], poly[t], poly[t+1]):
                P_.append(pos[v])
                N_.append(N[k] if N is not None and len(N) == len(P) else (N[v] if N is not None else (0, 1, 0)))
                U_.append(U[UI[k]] if UI is not None else U[k])
    P_ = np.array(P_); N_ = np.array(N_); U_ = np.array(U_)
    p2 = np.stack([P_[:, 0]*S, (P_[:, 2]*S + DY - YG)*KY, -P_[:, 1]*S], 1)
    n2 = np.stack([N_[:, 0], N_[:, 2]/KY, -N_[:, 1]], 1); n2 /= np.maximum(np.linalg.norm(n2, axis=1, keepdims=True), 1e-9)
    uv = np.stack([U_[:, 0], 1.0 - U_[:, 1]], 1)
    return p2.astype(np.float32), n2.astype(np.float32), uv.astype(np.float32)

def rad_mesh(seg=32):
    """Reifen + Felge, Achse = X, Mitte im Ursprung (Meter)."""
    P, N, UV, I = [], [], [], []
    def ring(r, x):  # Punkte eines Kreises
        return [(x, r*math.cos(2*math.pi*i/seg), r*math.sin(2*math.pi*i/seg)) for i in range(seg+1)]
    def band(a, b, na, nb, mat):
        base = len(P)
        for i in range(seg+1):
            P.extend([a[i], b[i]]); N.extend([na(a[i]), nb(b[i])]); UV.extend([(i/seg, 0), (i/seg, 1)])
        for i in range(seg):
            q = base + 2*i
            I[mat].extend([q, q+2, q+1, q+1, q+2, q+3])
    I.extend([[], []])
    h = BREITE/2; rr = RADIUS*0.62; rf = RADIUS*0.8
    # Reifen (Material 0): Lauffläche + beide Flanken
    def nrm(p): l = math.hypot(p[1], p[2]) or 1; return (0, p[1]/l, p[2]/l)
    band(ring(RADIUS, -h*0.8), ring(RADIUS, h*0.8), nrm, nrm, 0)
    band(ring(RADIUS, h*0.8), ring(RADIUS*0.9, h), nrm, lambda p: (1, 0, 0), 0)
    band(ring(RADIUS*0.9, h), ring(rf, h), lambda p: (1, 0, 0), lambda p: (1, 0, 0), 0)
    band(ring(RADIUS*0.9, -h), ring(RADIUS, -h*0.8), lambda p: (-1, 0, 0), nrm, 0)
    band(ring(rf, -h), ring(RADIUS*0.9, -h), lambda p: (-1, 0, 0), lambda p: (-1, 0, 0), 0)
    # Felge (Material 1): Scheibe außen, Tiefbett
    band(ring(rf, h), ring(rr, h*0.7), lambda p: (1, 0, 0), lambda p: (1, 0, 0), 1)
    base = len(P); P.append((h*0.7, 0, 0)); N.append((1, 0, 0)); UV.append((0.5, 0.5))
    for i in range(seg):
        a = ring(rr, h*0.7)
        P.extend([a[i], a[i+1]]); N.extend([(1, 0, 0)]*2); UV.extend([(0, 0), (0, 0)])
    for i in range(seg):
        I[1].extend([base, base+1+2*i+1, base+1+2*i])
    return np.array(P, np.float32), np.array(N, np.float32), np.array(UV, np.float32), [np.array(x, np.uint32) for x in I]

class GLB:
    def __init__(s): s.bin = bytearray(); s.bv = []; s.acc = []; s.nodes = []; s.meshes = []; s.mats = []; s.tex = []; s.img = []
    def buf(s, arr, target=None):
        while len(s.bin) % 4: s.bin.append(0)
        o = len(s.bin); s.bin.extend(arr.tobytes())
        s.bv.append({'buffer': 0, 'byteOffset': o, 'byteLength': arr.nbytes, **({'target': target} if target else {})})
        return len(s.bv)-1
    def accessor(s, arr, typ, comp, target=None, minmax=False):
        a = {'bufferView': s.buf(arr, target), 'componentType': comp, 'count': len(arr), 'type': typ}
        if minmax: a['min'] = arr.min(0).tolist(); a['max'] = arr.max(0).tolist()
        s.acc.append(a); return len(s.acc)-1
    def image(s, pil, name):
        b = io.BytesIO(); pil.save(b, 'PNG'); data = np.frombuffer(b.getvalue(), np.uint8)
        s.img.append({'bufferView': s.buf(data), 'mimeType': 'image/png', 'name': name}); s.tex.append({'source': len(s.img)-1, 'sampler': 0}); return len(s.tex)-1
    def mesh(s, p, n, uv, idx_groups):
        prims = []
        pa = s.accessor(p, 'VEC3', 5126, 34962, True); na = s.accessor(n, 'VEC3', 5126, 34962); ua = s.accessor(uv, 'VEC2', 5126, 34962)
        for mat, idx in idx_groups:
            ia = s.accessor(np.asarray(idx, np.uint32), 'SCALAR', 5125, 34963)
            prims.append({'attributes': {'POSITION': pa, 'NORMAL': na, 'TEXCOORD_0': ua}, 'indices': ia, 'material': mat})
        s.meshes.append({'primitives': prims}); return len(s.meshes)-1
    def save(s, fn, root_children):
        j = {'asset': {'version': '2.0', 'generator': 'olds442_bau.py (privater Test, ROT)'}, 'scene': 0, 'scenes': [{'nodes': [0]}],
             'nodes': s.nodes, 'meshes': s.meshes, 'materials': s.mats, 'textures': s.tex, 'images': s.img, 'samplers': [{'magFilter': 9729, 'minFilter': 9987, 'wrapS': 10497, 'wrapT': 10497}],
             'accessors': s.acc, 'bufferViews': s.bv, 'buffers': [{'byteLength': len(s.bin)}]}
        js = json.dumps(j, separators=(',', ':')).encode(); js += b' ' * (-len(js) % 4)
        b = bytes(s.bin) + b'\0' * (-len(s.bin) % 4)
        open(fn, 'wb').write(b'glTF' + struct.pack('<II', 2, 12 + 8 + len(js) + 8 + len(b)) + struct.pack('<I', len(js)) + b'JSON' + js + struct.pack('<I', len(b)) + b'BIN\0' + b)

def main(mod, out):
    fbx = os.path.join(mod, 'media/models_X/vehicles/Vehicles_70oldsCutlass_Body.fbx')
    tx = os.path.join(mod, 'media/textures/Vehicles')
    root = F.load(fbx); obj = [n for n in root if n[0] == 'Objects'][0]; cn = [n for n in root if n[0] == 'Connections'][0]
    geos = {g[1][0]: g for g in obj[2] if g[0] == 'Geometry'}; models = {m[1][0]: m for m in obj[2] if m[0] == 'Model'}
    geo_of = {}
    for c in cn[2]:
        p = c[1]
        if p[0] == 'OO' and p[1] in geos and p[2] in models: geo_of[models[p[2]][1][1].split('\x00')[0]] = geos[p[1]]
    G = GLB()
    lack = Image.open(os.path.join(tx, 'Vehicles_70oldsCutlass442_Shell_sherwoodGreen.png')).convert('RGB')
    innen = Image.open(os.path.join(tx, 'Vehicles_70oldsCutlass_Interior.png')).convert('RGB')
    t_lack = G.image(lack, 'lack'); t_innen = G.image(innen, 'innen')
    G.mats = [
     {'name': 'lack', 'pbrMetallicRoughness': {'baseColorTexture': {'index': t_lack}, 'metallicFactor': 0.35, 'roughnessFactor': 0.45}},
     {'name': 'glas', 'alphaMode': 'BLEND', 'pbrMetallicRoughness': {'baseColorTexture': {'index': t_lack}, 'baseColorFactor': [1, 1, 1, 0.45], 'metallicFactor': 0.0, 'roughnessFactor': 0.08}},
     {'name': 'innen', 'pbrMetallicRoughness': {'baseColorTexture': {'index': t_innen}, 'metallicFactor': 0.0, 'roughnessFactor': 0.8}},
     {'name': 'reifen', 'pbrMetallicRoughness': {'baseColorFactor': [0.04, 0.04, 0.04, 1], 'metallicFactor': 0.0, 'roughnessFactor': 0.9}},
     {'name': 'felge', 'pbrMetallicRoughness': {'baseColorFactor': [0.62, 0.62, 0.64, 1], 'metallicFactor': 0.9, 'roughnessFactor': 0.35}}]
    mid = {'lack': 0, 'glas': 1, 'innen': 2}
    G.nodes.append({'name': 'Olds442', 'children': []})
    info = {}
    for fname, tname, mat in TEILE:
        p, n, uv = geometrie(geo_of[fname]); m = G.mesh(p, n, uv, [(mid[mat], np.arange(len(p), dtype=np.uint32))])
        node = {'name': tname, 'mesh': m}
        if tname in SCHARNIER: node['extras'] = {'scharnier': [round(v, 4) for v in umr(SCHARNIER[tname])]}
        G.nodes.append(node); G.nodes[0]['children'].append(len(G.nodes)-1); info[tname] = len(p)//3
    # Räder (eigener Bau, Maße wie im Skript)
    rp, rn, ruv, ri = rad_mesh()
    rm = G.mesh(rp, rn, ruv, [(3, ri[0]), (4, ri[1])])
    # Räder: Reifen stehen auf y=0 (Radmitte = RADIUS), Position aus den Radläufen
    for nm, x, z in (('Rad_VL', -SPUR, RADMITTE_Z_V), ('Rad_VR', SPUR, RADMITTE_Z_V), ('Rad_HL', -SPUR, RADMITTE_Z_H), ('Rad_HR', SPUR, RADMITTE_Z_H)):
        G.nodes.append({'name': nm, 'mesh': rm, 'translation': [x, RADIUS, z], **({'rotation': [0, 1, 0, 0]} if x > 0 else {})})
        G.nodes[0]['children'].append(len(G.nodes)-1)
    # Fahrersitz-Marker (leere Knoten): Hüftpunkt auf der Sitzfläche, Auge darüber (für den Spieler beim Fahren)
    sitzflaeche = (-0.05 - YG)*KY   # Sitzfläche liegt im Mod bei Modell-y -0,05 (aus dem Sitznetz gemessen)
    G.nodes.append({'name': 'Fahrersitz_Huefte', 'translation': [HUEFTE[0], round(sitzflaeche, 4), HUEFTE[1]]})
    G.nodes.append({'name': 'Fahrersitz_Auge', 'translation': [HUEFTE[0], round(sitzflaeche + SITZ_AUGE, 4), HUEFTE[1] - 0.10]})
    G.nodes[0]['children'] += [len(G.nodes)-2, len(G.nodes)-1]
    info['_huefte_y'] = round(sitzflaeche, 3); info['_auge_y'] = round(sitzflaeche + SITZ_AUGE, 3)
    G.save(out, None)
    print(json.dumps({'dreiecke': info, 'gesamt': sum(v for k, v in info.items() if not k.startswith('_')), 'datei': out, 'bytes': os.path.getsize(out)}, indent=1))

if __name__ == '__main__': main(sys.argv[1], sys.argv[2])
