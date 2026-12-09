import numpy as np, json, sys
from wandeln import qmul, qrot
def qinv(q): return np.array([-q[0],-q[1],-q[2],q[3]])
def kamraum(d, name, b):
    n = list(d['namen']); c = n.index('CameraNode'); i = n.index(name)
    WP, WR = d['WP'][b], d['WR'][b]
    p = qrot(qinv(WR[c]), WP[i]-WP[c]); r = qmul(qinv(WR[c]), WR[i])
    return np.array([p[0], p[1], -p[2]]), np.array([-r[0], -r[1], r[2], r[3]])  # Godot-Kameraraum
if __name__ == '__main__':
    d = np.load(f'npz/{sys.argv[1]}.npz')
    print('events', d['events'])
    for b in range(0, len(d['ts']), int(sys.argv[2]) if len(sys.argv)>2 else 3):
        s = f"{b:3d} t={d['ts'][b]:.2f}"
        for nm in ('RightHand','RightWeapon','LeftHand'):
            p, r = kamraum(d, nm, b); s += f" {nm[:6]}{nm[-3:]} ({p[0]:+.2f},{p[1]:+.2f},{p[2]:+.2f})"
        p, r = kamraum(d, 'RightWeapon', b)
        s += ' achseY ' + np.array2string(qrot(r, np.array([0,1,0.])), precision=2) + ' Z ' + np.array2string(qrot(r, np.array([0,0,1.])), precision=2)
        print(s)
