"""Unity-YAML lesen: Prefab-Skelett + AnimationClip (Generic, Transform-Kurven). 7DtD-Quellen = rot, nur privat."""
import re, yaml, numpy as np

def _docs(path):
    txt = open(path, encoding='utf-8').read()
    parts = re.split(r'^--- !u!(\d+) &(-?\d+).*$', txt, flags=re.M)
    out = []
    for i in range(1, len(parts), 3):
        cls, fid, body = parts[i], parts[i+1], parts[i+2]
        out.append((int(cls), fid, yaml.load(body, Loader=yaml.CSafeLoader if hasattr(yaml,'CSafeLoader') else yaml.SafeLoader)))
    return out

def q(d): return np.array([d['x'], d['y'], d['z'], d['w']], float)
def v(d): return np.array([d['x'], d['y'], d['z']], float)

def skelett(prefab):
    """-> dict name -> {pfad, eltern(name|None), pos, rot(xyzw), scale}"""
    go = {}; tr = {}
    for cls, fid, d in _docs(prefab):
        if cls == 1: go[fid] = d['GameObject']['m_Name']
        elif cls == 4: tr[fid] = d['Transform']
    knochen = {}
    byfid = {}
    for fid, t in tr.items():
        name = go[str(t['m_GameObject']['fileID'])]
        byfid[fid] = name
    for fid, t in tr.items():
        name = byfid[fid]; fa = str(t['m_Father']['fileID'])
        knochen[name] = dict(eltern=byfid.get(fa), pos=v(t['m_LocalPosition']), rot=q(t['m_LocalRotation']), scale=v(t['m_LocalScale']),
                             kinder=[byfid[str(c['fileID'])] for c in t.get('m_Children', [])])
    # Pfade relativ zur Wurzel (Wurzel = ohne Eltern), ohne Wurzelnamen
    for n, k in knochen.items():
        p = []; c = n
        while knochen[c]['eltern'] is not None:
            p.append(c); c = knochen[c]['eltern']
        k['pfad'] = '/'.join(reversed(p)); k['wurzel'] = c
    return knochen

def _herm(keys, t, dim):
    ts = np.array([k['time'] for k in keys])
    if t <= ts[0]: return keys[0]['v']
    if t >= ts[-1]: return keys[-1]['v']
    i = np.searchsorted(ts, t) - 1
    a, b = keys[i], keys[i+1]; dt = b['time'] - a['time']; s = (t - a['time']) / dt
    h00 = 2*s**3-3*s**2+1; h10 = s**3-2*s**2+s; h01 = -2*s**3+3*s**2; h11 = s**3-s**2
    m0 = a['o']; m1 = b['i']
    m0 = np.where(np.isfinite(m0), m0, 0); m1 = np.where(np.isfinite(m1), m1, 0)
    r = h00*a['v'] + h10*dt*m0 + h01*b['v'] + h11*dt*m1
    # konstante Tangenten (inf) -> Stufe
    if not np.all(np.isfinite(a['o'])) or not np.all(np.isfinite(b['i'])): r = a['v'] if s < 1 else b['v']
    return r

def _num(x):
    if isinstance(x, str):
        return float('inf') if 'Infinity' in x else float(x)
    return float(x)

def clip(path):
    d = _docs(path)[0][2]['AnimationClip']
    kurven = {}
    for art, fn in (('rot', q), ('pos', v), ('scale', v)):
        key = {'rot':'m_RotationCurves','pos':'m_PositionCurves','scale':'m_ScaleCurves'}[art]
        for c in d.get(key) or []:
            keys = []
            for k in c['curve']['m_Curve']:
                conv = lambda dd: np.array([_num(dd[a]) for a in (['x','y','z','w'] if art=='rot' else ['x','y','z'])])
                keys.append(dict(time=float(k['time']), v=conv(k['value']), i=conv(k['inSlope']), o=conv(k['outSlope'])))
            kurven.setdefault(c['path'], {})[art] = keys
    s = d['m_AnimationClipSettings']
    return dict(name=d['m_Name'], fps=float(d['m_SampleRate']), start=float(s['m_StartTime']), stop=float(s['m_StopTime']), kurven=kurven,
                loop=bool(s['m_LoopTime']), events=d.get('m_Events') or [])

def sample(cl, art_keys, t):
    return _herm(art_keys, t, None)
