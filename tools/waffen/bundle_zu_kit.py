"""Lords fertige 7DtD-Mod-Bundles (zz_UL_LordWaffen/Resources/<Kategorie>/<waffe>.unity3d) -> Kit-Format fuer kit_zu_glb.py.
Aufruf: python3 -I bundle_zu_kit.py <bundle.unity3d> <zielordner> [kit_tex_ordner ...]
Schreibt: parts/*.obj (Prefab-Wurzelraum, OBJ-x = -Unity-x), parts.json, hierarchie.json (alle Knoten mit lokaler/Welt-Lage, aktiv),
materials.json, tex/<Texturname>.png, clips/<clip>.json (Typetree roh), quelle.json.
Texturen: Im Bundle sind sie verlustbehaftet komprimiert (DXT/BC7). Liegt in einem kit_tex_ordner ein gleichnamiges PNG
(Lords unkomprimierte Quelle), wird DAS genommen (Lord 6.12.: keine Qualitaetsverluste). Sonst Bundle-Textur dekodiert.
Izayo-Arme (FPV_GROUP, *Hand*) werden nicht als Teile ausgegeben (Arme kommen von der neuen Spielfigur)."""
import sys, os, json, re, shutil, numpy as np, UnityPy
from UnityPy.helpers.MeshHelper import MeshHandler

bundle, ziel = sys.argv[1], sys.argv[2]; kit_tex = sys.argv[3:]
for d in ('parts', 'tex', 'clips'): os.makedirs(os.path.join(ziel, d), exist_ok=True)
env = UnityPy.load(bundle)
objs = {o.path_id: o for o in env.objects}
def lies(pptr):
    o = objs.get(pptr.path_id); return o.read() if o else None
def quat_mat(q):
    x, y, z, w = q.x, q.y, q.z, q.w
    return np.array([[1-2*(y*y+z*z), 2*(x*y-z*w), 2*(x*z+y*w)], [2*(x*y+z*w), 1-2*(x*x+z*z), 2*(y*z-x*w)], [2*(x*z-y*w), 2*(y*z+x*w), 1-2*(x*x+y*y)]])
def trs(t):
    M = np.eye(4); s = t.m_LocalScale
    M[:3, :3] = quat_mat(t.m_LocalRotation) @ np.diag([s.x, s.y, s.z]); p = t.m_LocalPosition; M[:3, 3] = [p.x, p.y, p.z]; return M

# Wurzel = Prefab aus dem Container
cont = [o.read() for o in env.objects if o.type.name == 'AssetBundle'][0]
prefabs = [(k, v.asset) for k, v in cont.m_Container if k.endswith('.prefab')]
quelle = {'bundle': os.path.basename(bundle), 'prefabs': [k for k, _ in prefabs], 'container': [k for k, _ in cont.m_Container]}
ausgabe_knoten, teile, mats, texs = [], [], {}, {}
ARM = re.compile(r'FPV_GROUP|HandBox|HandMesh|Iz_Hand|IZ_Hand|(^|/)Arms?(/|$)')

def normal_auspacken(im):
    """Unity-Normalkarte (DXT5nm/BC5/BC7, UnpackNormalmapRGorAG: x = R*A, y = G) -> OpenGL-RGB-Normalkarte."""
    a = np.asarray(im.convert('RGBA'), np.float32) / 255
    x = a[..., 0] * a[..., 3] * 2 - 1; y = a[..., 1] * 2 - 1; z = np.sqrt(np.clip(1 - x * x - y * y, 0, 1))
    from PIL import Image
    return Image.fromarray((np.dstack([x, y, z]) * 0.5 + 0.5).clip(0, 1).__mul__(255).round().astype(np.uint8))
def tex_speichern(pptr, normal=False):
    if not pptr or not pptr.path_id: return None
    if pptr.path_id in texs: return texs[pptr.path_id]
    t = lies(pptr); name = t.m_Name; f = os.path.join(ziel, 'tex', name + '.png'); herkunft = 'bundle'
    if os.environ.get('OHNE_TEX'):
        texs[pptr.path_id] = {'name': name, 'datei': None, 'herkunft': 'ausgelassen'}; return texs[pptr.path_id]
    for d in kit_tex:
        k = os.path.join(d, name + '.png')
        if os.path.exists(k): shutil.copy(k, f); herkunft = 'kit_png'; break
    else:
        (normal_auspacken(t.image) if normal else t.image).save(f)
    texs[pptr.path_id] = {'name': name, 'datei': 'tex/' + name + '.png', 'herkunft': herkunft, 'normal_ausgepackt': bool(normal and herkunft == 'bundle'), 'groesse_bundle': [t.m_Width, t.m_Height], 'format_bundle': str(t.m_TextureFormat)}
    return texs[pptr.path_id]

def material(pptr):
    m = lies(pptr)
    if m is None: return 'Standard'
    if m.m_Name not in mats:
        sp = m.m_SavedProperties
        mats[m.m_Name] = {'name': m.m_Name, 'shader': getattr(lies(m.m_Shader), 'm_Name', None) if m.m_Shader.path_id else None,
            'texturen': {k: tex_speichern(v.m_Texture, normal=(k in ('_BumpMap', '_DetailNormalMap'))) for k, v in sp.m_TexEnvs if v.m_Texture.path_id},
            'floats': {k: v for k, v in sp.m_Floats}, 'farben': {k: [v.r, v.g, v.b, v.a] for k, v in sp.m_Colors},
            'keywords': getattr(m, 'm_ValidKeywords', None) or getattr(m, 'm_ShaderKeywords', None)}
    return m.m_Name

def schreibe_obj(datei, P, N, T, tris):
    with open(os.path.join(ziel, 'parts', datei), 'w') as f:
        for p in P: f.write(f"v {-p[0]:.6f} {p[1]:.6f} {p[2]:.6f}\n")
        for u in T: f.write(f"vt {u[0]:.6f} {u[1]:.6f}\n")
        for n in N: f.write(f"vn {-n[0]:.6f} {n[1]:.6f} {n[2]:.6f}\n")
        for a, b, c in tris:   # x gespiegelt -> Umlaufsinn umdrehen
            f.write(f"f {a+1}/{a+1}/{a+1} {c+1}/{c+1}/{c+1} {b+1}/{b+1}/{b+1}\n")

benutzt = set()
def walk(tr, M_eltern, pfad, aktiv_eltern):
    go = lies(tr.m_GameObject); name = go.m_Name; p = f'{pfad}/{name}' if pfad else name
    M = M_eltern @ trs(tr); aktiv = aktiv_eltern and bool(go.m_IsActive)
    lp, lr, ls = tr.m_LocalPosition, tr.m_LocalRotation, tr.m_LocalScale
    ausgabe_knoten.append({'pfad': p, 'name': name, 'aktiv_selbst': bool(go.m_IsActive), 'aktiv': aktiv,
        'pos': [lp.x, lp.y, lp.z], 'rot': [lr.x, lr.y, lr.z, lr.w], 'skala': [ls.x, ls.y, ls.z], 'welt_pos': M[:3, 3].round(6).tolist()})
    komps = {}
    for c in go.m_Component:
        o = objs.get((c.component if hasattr(c, 'component') else c[1]).path_id)
        if o: komps[o.type.name] = o
    if 'MeshFilter' in komps and ('MeshRenderer' in komps or 'SkinnedMeshRenderer' in komps) and not ARM.search(p):
        mf = komps['MeshFilter'].read(); mesh = lies(mf.m_Mesh); mr = (komps.get('MeshRenderer') or komps['SkinnedMeshRenderer']).read()
        h = MeshHandler(mesh); h.process()
        V = np.array(h.m_Vertices, float).reshape(-1, 3) if np.size(h.m_Vertices) % 3 == 0 and np.ndim(h.m_Vertices) < 2 else np.array(h.m_Vertices, float)[:, :3]; Nn = np.array(h.m_Normals, float).reshape(len(V), -1)[:, :3] if h.m_Normals else np.zeros_like(V)
        UV = np.array(h.m_UV0, float).reshape(len(V), -1)[:, :2] if h.m_UV0 else np.zeros((len(V), 2))
        W = (M[:3, :3] @ V.T).T + M[:3, 3]
        R = np.linalg.inv(M[:3, :3]).T; Wn = (R @ Nn.T).T; Wn /= np.maximum(np.linalg.norm(Wn, axis=1, keepdims=True), 1e-12)
        if np.linalg.det(M[:3, :3]) < 0: spiegel = True
        else: spiegel = False
        for si, tris in enumerate(h.get_triangles()):
            mn = material(mr.m_Materials[si]) if si < len(mr.m_Materials) else 'Standard'
            idx = sorted({i for t in tris for i in t}); remap = {o: n for n, o in enumerate(idx)}
            T2 = [(remap[a], remap[b], remap[c]) if not spiegel else (remap[a], remap[c], remap[b]) for a, b, c in tris]
            basis = re.sub(r'[^A-Za-z0-9_]+', '_', p.split('/', 1)[-1] if '/' in p else p)[-90:] + '__' + re.sub(r'[^A-Za-z0-9_]+', '_', mn)
            datei = basis + '.obj'; i = 2
            while datei in benutzt: datei = f'{basis}_{i}.obj'; i += 1
            benutzt.add(datei)
            schreibe_obj(datei, W[idx], Wn[idx], UV[idx], T2)
            teile.append({'file': datei, 'node': name, 'pfad': p, 'material': mn, 'aktiv': aktiv, 'mesh': mesh.m_Name,
                          'min': W[idx].min(0).round(5).tolist(), 'max': W[idx].max(0).round(5).tolist(), 'dreiecke': len(tris)})
    for c in tr.m_Children: walk(lies(c), M, p, aktiv)

for k, asset in prefabs:
    go = lies(asset)
    trp = [c for c in go.m_Component if objs[(c.component if hasattr(c, 'component') else c[1]).path_id].type.name == 'Transform'][0]
    walk(lies(trp.component if hasattr(trp, 'component') else trp[1]), np.eye(4), '', True)

clips = []
for o in env.objects:
    if o.type.name == 'AnimationClip':
        tt = o.read_typetree(); n = tt.get('m_Name', str(o.path_id))
        json.dump(tt, open(os.path.join(ziel, 'clips', re.sub(r'[^A-Za-z0-9_]+', '_', n) + '.json'), 'w'))
        clips.append({'name': n, 'laenge_s': tt.get('m_MuscleClipInfo', {}).get('m_StopTime') if isinstance(tt.get('m_MuscleClipInfo'), dict) else None,
                      'ereignisse': [{'zeit': e.get('time'), 'funktion': e.get('functionName'), 'text': e.get('data')} for e in tt.get('m_Events', [])]})
quelle['clips'] = clips
json.dump({'quelle': os.path.basename(bundle), 'raum': 'Unity-Prefab-Wurzel (x rechts, y oben, z vorn); OBJ-x = -Unity-x', 'parts': teile}, open(os.path.join(ziel, 'parts.json'), 'w'), indent=1)
json.dump(ausgabe_knoten, open(os.path.join(ziel, 'hierarchie.json'), 'w'), indent=1)
json.dump(list(mats.values()), open(os.path.join(ziel, 'materials.json'), 'w'), indent=1)
json.dump(quelle, open(os.path.join(ziel, 'quelle.json'), 'w'), indent=1)
print(f"{len(ausgabe_knoten)} Knoten, {len(teile)} Teile, {sum(t['dreiecke'] for t in teile)} Dreiecke, {len(mats)} Materialien, "
      f"{len(texs)} Texturen ({sum(1 for t in texs.values() if t['herkunft']=='kit_png')} als Kit-PNG), {len(clips)} Clips")
