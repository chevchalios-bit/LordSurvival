"""Faustachse (Stielrichtung) der 7DtD-Hand je Clip aus Fingergelenken (Zylinderausgleich), im Handrahmen (F, L, N). -> faust7.json"""
import json, numpy as np, sys
from scipy.optimize import least_squares
K = json.load(open('kamraum.json'))
def rahmen(W, I, M, Pk):
    F = M - W; F /= np.linalg.norm(F); L = Pk - I; L -= F * (L @ F); L /= np.linalg.norm(L); N = np.cross(F, L)
    return np.array([L, F, N]).T  # Spalten x=L, y=F, z=N wie sieben.py rahmen(F, L): x=ref(L), y=F, z=x×y
out = {}
for c in sorted(K):
    for S in ('Right', 'Left'):
        f = K[c]['frames'][0]; p = lambda n: np.array(f[S + n][0])
        W = p('Hand'); H = rahmen(W, p('HandIndex1'), p('HandMiddle1'), p('HandPinky1'))
        pts = np.array([H.T @ (p(f'Hand{n}{k}') - W) for n in ('Index', 'Middle', 'Ring', 'Pinky') for k in (2, 3, 4)])
        ax0 = H.T @ (p('HandPinky1') - p('HandIndex1')); ax0 /= np.linalg.norm(ax0)
        def res(x):
            a = x[3:6] / np.linalg.norm(x[3:6]); v = pts - x[:3]; t = v @ a
            return np.r_[np.linalg.norm(v - np.outer(t, a), axis=1) - x[6], np.linalg.norm(x[3:6]) - 1]
        s = least_squares(res, np.r_[pts.mean(0), ax0, 0.03]); a = s.x[3:6] / np.linalg.norm(s.x[3:6])
        if a @ ax0 > 0: a = -a   # zur Zeigefinger-/Daumenseite
        c0 = s.x[:3]; c0 = c0 - a * (a @ c0)   # Achsenpunkt nächst Handgelenk-Ursprung
        out[f'{c}:{S}'] = dict(achse=list(np.round(a, 4)), punkt=list(np.round(c0, 4)), radius_mm=round(s.x[6] * 1000, 1), rest_mm=round(float(np.abs(res(s.x)[:-1]).max() * 1000), 1))
        if S == 'Right' and c.endswith(('Hold', 'Fire')): print(c, out[f'{c}:{S}'])
json.dump(out, open('faust7.json', 'w'), indent=0)
