"""Alle .anim -> npz (lokale TRS je Bild, 30 fps, Unity-Raum) + Weltlagen im Kameraraum (Godot-Achsen). rot, nur privat."""
import sys, glob, os, json, numpy as np, unity
Q = '/mnt/user-data/uploads/7dtd_ego'
OUT = '/home/user/anim/7dtd/npz'; os.makedirs(OUT, exist_ok=True)
sk = unity.skelett(Q + '/rig/baseRigFP.prefab')
namen = [n for n in sk if sk[n]['eltern'] is not None]  # ohne Wurzelobjekt
# Reihenfolge Eltern vor Kind
ordn = []; 
def add(n):
    if n in ordn: return
    e = sk[n]['eltern']
    if e is not None and sk[e]['eltern'] is not None: add(e)
    ordn.append(n)
for n in namen: add(n)
idx = {n: i for i, n in enumerate(ordn)}
par = np.array([idx.get(sk[n]['eltern'], -1) for n in ordn])

def qmul(a, b):
    x1,y1,z1,w1 = a; x2,y2,z2,w2 = b
    return np.array([w1*x2+x1*w2+y1*z2-z1*y2, w1*y2-x1*z2+y1*w2+z1*x2, w1*z2+x1*y2-y1*x2+z1*w2, w1*w2-x1*x2-y1*y2-z1*z2])
def qrot(q, v):
    u = q[:3]; w = q[3]
    return 2*np.dot(u,v)*u + (w*w-np.dot(u,u))*v + 2*w*np.cross(u,v)

def fk(pos, rot, scl):
    n = len(ordn); WP = np.zeros((n,3)); WR = np.zeros((n,4)); WS = np.ones((n,3))
    for i in range(n):
        p = par[i]
        if p < 0: WP[i], WR[i], WS[i] = pos[i], rot[i], scl[i]
        else:
            WP[i] = WP[p] + qrot(WR[p], WS[p]*pos[i]); WR[i] = qmul(WR[p], rot[i]); WS[i] = WS[p]*scl[i]
    return WP, WR

def lade(f):
    c = unity.clip(f)

    FPS = float(os.environ.get("FPS", "60")); nb = int(round((c["stop"] - c["start"]) * FPS)) + 1; ts = c["start"] + np.arange(nb) / FPS
    P = np.zeros((nb, len(ordn), 3)); R = np.zeros((nb, len(ordn), 4)); S = np.ones((nb, len(ordn), 3))
    for n in ordn:
        i = idx[n]; k = c['kurven'].get(sk[n]['pfad'], {})
        for b, t in enumerate(ts):
            P[b,i] = unity._herm(k['pos'], t, 0) if 'pos' in k else sk[n]['pos']
            r = unity._herm(k['rot'], t, 0) if 'rot' in k else sk[n]['rot']; R[b,i] = r/np.linalg.norm(r)
            S[b,i] = unity._herm(k['scale'], t, 0) if 'scale' in k else sk[n]['scale']
    WP = np.zeros_like(P); WR = np.zeros_like(R)
    for b in range(nb): WP[b], WR[b] = fk(P[b], R[b], S[b])
    return c, ts, P, R, S, WP, WR

if __name__ == '__main__':
    for f in sorted(glob.glob(Q + '/clips/*.anim')):
        c, ts, P, R, S, WP, WR = lade(f)
        np.savez(f"{OUT}/{c['name']}.npz", ts=ts, P=P, R=R, S=S, WP=WP, WR=WR, namen=np.array(ordn), par=par,
                 loop=c['loop'], events=json.dumps(c['events'], default=str))
        print(c['name'], len(ts), 'Bilder', 'loop' if c['loop'] else '')
