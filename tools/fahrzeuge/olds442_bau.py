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
SITZ_DZ = -0.30                    # Vordersitze nach vorn: im Mod sitzt der Fahrer 0,9 m hinter der Armaturenbrett-Kante (zu weit für Lenkrad und Arme)
HUEFTE = (-0.435, 0.05 + SITZ_DZ)  # Fahrersitz: x (links = -X), z der Sitzfläche (Mitte des Schalensitzes, Modellmaß)
LENKRAD = (-0.435, 0.30, -0.55)    # Lenkradmitte: x, Höhe über der Sitzfläche, z (0,35 m vor dem Auge wie im Geländewagen, Arme gebeugt)
LENKRAD_NEIGUNG = 58.0             # Grad, Kranzebene gegen die Waagerechte (Vorbild Geländewagen 55°)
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

def rad_mesh(seg=40):
    """Reifen + Felge als Drehkörper (Profil um die X-Achse), Mitte im Ursprung (Meter). Geschlossen, Reifen mit Flanke/Schulter/Lauffläche, Felge als Schüssel."""
    R, h = RADIUS, BREITE/2
    # Profil (x, r) von der Nabe außen über die Lauffläche zur Nabe innen: Felge (Material 1) und Reifen (Material 0)
    felge_au = [(0.50*h, 0.0), (0.50*h, 0.40*R), (0.70*h, 0.55*R), (0.92*h, 0.60*R)]
    reifen = [(0.92*h, 0.60*R), (0.97*h, 0.66*R), (h, 0.78*R), (0.97*h, 0.90*R), (0.82*h, 0.985*R), (0.60*h, R), (-0.60*h, R), (-0.82*h, 0.985*R), (-0.97*h, 0.90*R), (-h, 0.78*R), (-0.97*h, 0.66*R), (-0.92*h, 0.60*R)]
    felge_in = [(-0.92*h, 0.60*R), (-0.70*h, 0.55*R), (-0.50*h, 0.40*R), (-0.50*h, 0.0)]
    P, N, UV = [], [], []; I = [[], []]
    def drehen(prof, mat):
        k = len(prof)
        # Normale je Profilpunkt aus der Tangente (nach außen)
        nr = []
        for a in range(k):
            p0, p1 = prof[max(a-1, 0)], prof[min(a+1, k-1)]
            tx, tr = p1[0]-p0[0], p1[1]-p0[1]; l = math.hypot(tx, tr) or 1
            nr.append((tr/l, -tx/l))   # (x-Anteil, r-Anteil)
        base = len(P)
        for i in range(seg+1):
            w = 2*math.pi*i/seg; c, sn = math.cos(w), math.sin(w)
            for a, (x, r) in enumerate(prof):
                P.append((x, r*c, r*sn)); nx, nrr = nr[a]; N.append((nx, nrr*c, nrr*sn)); UV.append((i/seg, a/(k-1)))
        for i in range(seg):
            for a in range(k-1):
                q = base + i*k + a
                I[mat].extend([q, q+k, q+1, q+1, q+k, q+k+1])
    drehen(felge_au, 1); drehen(reifen, 0); drehen(felge_in, 1)
    return np.array(P, np.float32), np.array(N, np.float32), np.array(UV, np.float32), [np.array(x, np.uint32) for x in I]


def torus(R, r, seg=40, rseg=10):
    P, N, UV, I = [], [], [], []
    for i in range(seg+1):
        a = 2*math.pi*i/seg
        for k in range(rseg+1):
            b = 2*math.pi*k/rseg
            cx, cz = math.cos(a), math.sin(a)
            n = (math.cos(b)*cx, math.sin(b), math.cos(b)*cz)
            P.append(((R + r*math.cos(b))*cx, r*math.sin(b), (R + r*math.cos(b))*cz)); N.append(n); UV.append((i/seg, k/rseg))
    for i in range(seg):
        for k in range(rseg):
            q = i*(rseg+1)+k; I.extend([q, q+rseg+1, q+1, q+1, q+rseg+1, q+rseg+2])
    return np.array(P, np.float32), np.array(N, np.float32), np.array(UV, np.float32), np.array(I, np.uint32)

def zylinder(a, b, r, seg=16):
    """Zylinder von Punkt a nach b (Mantel + Deckel), Radius r."""
    a = np.array(a, float); b = np.array(b, float); ax = b - a; ln = np.linalg.norm(ax); ax /= ln
    h = np.array([1, 0, 0]) if abs(ax[0]) < 0.9 else np.array([0, 1, 0]); u = np.cross(ax, h); u /= np.linalg.norm(u); v = np.cross(ax, u)
    P, N, UV, I = [], [], [], []
    for i in range(seg+1):
        c = math.cos(2*math.pi*i/seg); s = math.sin(2*math.pi*i/seg); d = u*c + v*s
        P.extend([a + d*r, b + d*r]); N.extend([d, d]); UV.extend([(i/seg, 0), (i/seg, 1)])
    for i in range(seg): q = 2*i; I.extend([q, q+1, q+2, q+1, q+3, q+2])
    for end, sg in ((a, -1), (b, 1)):
        base = len(P); P.append(end); N.append(ax*sg); UV.append((0.5, 0.5))
        for i in range(seg+1):
            c = math.cos(2*math.pi*i/seg); s = math.sin(2*math.pi*i/seg); P.append(end + (u*c + v*s)*r); N.append(ax*sg); UV.append((0, 0))
        for i in range(seg): I.extend([base, base+1+i, base+2+i] if sg > 0 else [base, base+2+i, base+1+i])
    return np.array(P, np.float32), np.array(N, np.float32), np.array(UV, np.float32), np.array(I, np.uint32)

def vereine(teile):
    off = 0; P, N, UV, I = [], [], [], []
    for p, n, uv, i in teile: P.append(p); N.append(n); UV.append(uv); I.append(i + off); off += len(p)
    return np.vstack(P), np.vstack(N), np.vstack(UV), np.concatenate(I)

def lenkrad_mesh():
    """Lenkrad in der XZ-Ebene (Achse = Y), Kranz-Mittellinie Radius 0,175 (dort liegen die Griffmarker), Nabe + 3 Speichen."""
    R = 0.175
    t = [torus(R, 0.014)]
    nabe = zylinder((0, -0.02, 0), (0, 0.03, 0), 0.04); t.append(nabe)
    for w in (math.radians(90), math.radians(210), math.radians(330)):   # Speichen unten, links oben, rechts oben (von der Nabe zum Kranz)
        t.append(zylinder((0, 0, 0), (R*0.98*math.cos(w), 0.0, R*0.98*math.sin(w)), 0.009, 8))
    return vereine(t)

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
     {'name': 'felge', 'pbrMetallicRoughness': {'baseColorFactor': [0.62, 0.62, 0.64, 1], 'metallicFactor': 0.9, 'roughnessFactor': 0.35}},
     {'name': 'lenkrad', 'pbrMetallicRoughness': {'baseColorFactor': [0.05, 0.05, 0.055, 1], 'metallicFactor': 0.1, 'roughnessFactor': 0.6}},
     {'name': 'saeule', 'pbrMetallicRoughness': {'baseColorFactor': [0.12, 0.12, 0.13, 1], 'metallicFactor': 0.5, 'roughnessFactor': 0.5}}]
    for m_ in G.mats:
        if m_['name'] != 'glas': m_['doubleSided'] = True   # Räder/Haube/Innenraum von beiden Seiten sichtbar (Wicklung der Mod-Netze uneinheitlich)
    mid = {'lack': 0, 'glas': 1, 'innen': 2}
    G.nodes.append({'name': 'Olds442', 'children': []})
    info = {}
    def teil(tname, p, n, uv, mat):
        m = G.mesh(p, n, uv, [(mid[mat], np.arange(len(p), dtype=np.uint32))])
        node = {'name': tname, 'mesh': m}
        if tname in SCHARNIER: node['extras'] = {'scharnier': [round(v, 4) for v in umr(SCHARNIER[tname])]}
        G.nodes.append(node); G.nodes[0]['children'].append(len(G.nodes)-1); info[tname] = len(p)//3
    def gespiegelt(p, n, uv):   # Beifahrerseite: x spiegeln, Dreiecksfolge umdrehen
        p2, n2, uv2 = p.copy(), n.copy(), uv.copy(); p2[:, 0] *= -1; n2[:, 0] *= -1
        k = np.arange(len(p2)).reshape(-1, 3)[:, ::-1].ravel()
        return p2[k], n2[k], uv2[k]
    for fname, tname, mat in TEILE:
        p, n, uv = geometrie(geo_of[fname])
        if tname == 'Sitz_V': p = p + np.array([0, 0, SITZ_DZ], np.float32)
        teil(tname, p, n, uv, mat)
        if tname in ('Sitz_V', 'Sitz_H'): teil(tname + '_R', *gespiegelt(p, n, uv), mat)
    # Räder (eigener Bau, Maße wie im Skript)
    rp, rn, ruv, ri = rad_mesh()
    rm = G.mesh(rp, rn, ruv, [(3, ri[0]), (4, ri[1])])
    # Räder: Reifen stehen auf y=0 (Radmitte = RADIUS), Position aus den Radläufen
    for nm, x, z in (('Rad_VL', -SPUR, RADMITTE_Z_V), ('Rad_VR', SPUR, RADMITTE_Z_V), ('Rad_HL', -SPUR, RADMITTE_Z_H), ('Rad_HR', SPUR, RADMITTE_Z_H)):
        # Knoten ohne Drehung (das Spiel dreht ihn um X und lenkt um Y); Reifenmodell als Kind, rechts um 180° gedreht (Felge zeigt nach außen)
        G.nodes.append({'name': nm, 'translation': [x, RADIUS, z], 'children': [len(G.nodes)+1]})
        G.nodes[0]['children'].append(len(G.nodes)-1)
        G.nodes.append({'name': 'Reifen_' + nm[4:], 'mesh': rm, **({'rotation': [0, 1, 0, 0]} if x > 0 else {})})
    # Fahrersitz-Marker: Hüftpunkt auf der Sitzfläche, Auge darüber (für den Spieler beim Fahren)
    sitzflaeche = (-0.05 - YG)*KY   # Sitzfläche liegt im Mod bei Modell-y -0,05 (aus dem Sitznetz gemessen)
    G.nodes.append({'name': 'Sitz', 'translation': [HUEFTE[0], round(sitzflaeche, 4), HUEFTE[1]]})
    G.nodes.append({'name': 'Fahrersitz_Auge', 'translation': [HUEFTE[0], round(sitzflaeche + SITZ_AUGE, 4), HUEFTE[1] - 0.10]})
    G.nodes[0]['children'] += [len(G.nodes)-2, len(G.nodes)-1]
    # Lenkrad: Knoten 'Lenkrad' (Drehachse = lokales Y, Kranzebene XZ), Kinder Griff_L/Griff_R (Handmarker) und Kranz, Neigung wie im Geländewagen
    lm = G.mesh(*lenkrad_mesh()[:3], [(5, lenkrad_mesh()[3])])
    th = math.radians(LENKRAD_NEIGUNG) / 2
    lc = [LENKRAD[0], round(sitzflaeche + LENKRAD[1], 4), LENKRAD[2]]
    base = len(G.nodes)
    G.nodes.append({'name': 'Lenkrad', 'translation': lc, 'rotation': [math.sin(th), 0, 0, math.cos(th)], 'children': [base+1, base+2, base+3]})
    G.nodes += [{'name': 'Griff_L', 'translation': [-0.175, 0, 0]}, {'name': 'Griff_R', 'translation': [0.175, 0, 0]}, {'name': 'Lenkrad_Kranz', 'mesh': lm}]
    G.nodes[0]['children'].append(base)
    # Lenksäule (dreht nicht mit): von der Nabe in Achsrichtung nach vorn unten bis unters Armaturenbrett
    ax = np.array([0, math.cos(math.radians(LENKRAD_NEIGUNG)), math.sin(math.radians(LENKRAD_NEIGUNG))])   # Y' des Lenkrads (zum Fahrer)
    a = np.array(lc) - ax*0.02; b = np.array(lc) - ax*0.50
    sp, sn, suv, si = zylinder(a, b, 0.032)
    sm = G.mesh(sp, sn, suv, [(6, si)]); G.nodes.append({'name': 'Lenksaeule', 'mesh': sm}); G.nodes[0]['children'].append(len(G.nodes)-1)
    info['Lenkrad'] = len(lenkrad_mesh()[3])//3; info['_huefte_y'] = round(sitzflaeche, 3); info['_auge_y'] = round(sitzflaeche + SITZ_AUGE, 3); info['_lenkrad'] = lc
    # Unterboden: geschlossener Wagenboden + Motorraumwanne (sonst sieht man aus dem Sitz durch den Boden aufs Gras)
    def kasten(x0, x1, y0, y1, z0, z1):
        v = [(x, y, z) for x in (x0, x1) for y in (y0, y1) for z in (z0, z1)]
        P_, N_, U_, I_ = [], [], [], []
        for nrm, quad in (((0, 1, 0), (2, 3, 7, 6)), ((0, -1, 0), (0, 4, 5, 1)), ((-1, 0, 0), (0, 1, 3, 2)), ((1, 0, 0), (4, 6, 7, 5)), ((0, 0, -1), (0, 2, 6, 4)), ((0, 0, 1), (1, 5, 7, 3))):
            b0 = len(P_)
            for k, i in enumerate(quad): P_.append(v[i]); N_.append(nrm); U_.append(((0, 1, 1, 0)[k], (0, 0, 1, 1)[k]))
            I_ += [b0, b0+1, b0+2, b0, b0+2, b0+3]
        return np.array(P_, np.float32), np.array(N_, np.float32), np.array(U_, np.float32), np.array(I_, np.uint32)
    kp, kn, ku, ki = kasten(-0.80, 0.80, 0.20, 0.23, -2.30, 2.05)
    km = G.mesh(kp, kn, ku, [(6, ki)]); G.nodes.append({'name': 'Unterboden', 'mesh': km}); G.nodes[0]['children'].append(len(G.nodes)-1)
    G.save(out, None)
    print(json.dumps({'dreiecke': info, 'gesamt': sum(v for k, v in info.items() if not k.startswith('_') and isinstance(v, int)), 'datei': out, 'bytes': os.path.getsize(out)}, indent=1))

if __name__ == '__main__': main(sys.argv[1], sys.argv[2])
