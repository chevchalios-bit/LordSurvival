"""Kornstift fuer die M4 Block II (Ober-QS 6.12. 22:01, Variante a): Im Mod-Modell ist das Korn nur eine flache Flaeche
(Dicke 0, von hinten unsichtbar). Dieses Skript haengt einen Stift nach A2-Mass (1,85 mm breit, 1,9 mm tief) an das
OBJ des Gehaeuse-Oberteils im Kit-Ordner an, Spitze auf der alten Kornspitze (Unity y 0,0846, z 0,1343).
Eigenes Werk (LordSurvival), Liste „selbst ergaenzt“. Aufruf: python3 -I kornstift_m4.py <kit_ordner>  (idempotent)"""
import sys, os, numpy as np
kit = sys.argv[1]; f = os.path.join(kit, 'parts', 'Handle_m4_recv_M4B_m4_m4recv_Mesh__M4_Upper.obj')
txt = open(f).read()
if '# Kornstift LordSurvival' in txt: print('schon drin'); sys.exit()
V, VT = [], []; F = []
for z in txt.splitlines():
    if z.startswith('v '): V.append([float(a) for a in z.split()[1:4]])
    elif z.startswith('vt '): VT.append([float(a) for a in z.split()[1:3]])
    elif z.startswith('f '): F.append([[int(b) if b else 0 for b in (a.split('/') + ['', ''])[:3]] for a in z.split()[1:4]])
V = np.array(V)
# UV der alten Kornflaeche (Ecke an der Spitze) uebernehmen, damit der Stift dieselbe Stahlfarbe hat
spitze = int(np.argmin(np.abs(V[:, 1] - 0.0846) + np.abs(V[:, 2] - 0.1343) + np.abs(V[:, 0]))) + 1
uv = next(fc[k][1] for fc in F for k in range(3) if fc[k][0] == spitze)
x0, x1, y0, y1, z0, z1 = -0.000925, 0.000925, 0.0730, 0.0846, 0.1330, 0.1349
ecken = [(x, y, z) for x in (x0, x1) for y in (y0, y1) for z in (z0, z1)]
nv, nn = len(V), sum(1 for z in txt.splitlines() if z.startswith('vn '))
seiten = [((0, 1, 3, 2), (-1, 0, 0)), ((4, 6, 7, 5), (1, 0, 0)), ((0, 4, 5, 1), (0, -1, 0)), ((2, 3, 7, 6), (0, 1, 0)), ((0, 2, 6, 4), (0, 0, -1)), ((1, 5, 7, 3), (0, 0, 1))]
out = ['', '# Kornstift LordSurvival (eigenes Werk, A2-Mass)'] + [f'v {x:.6f} {y:.6f} {z:.6f}' for x, y, z in ecken]
for i, (_, n) in enumerate(seiten): out.append(f'vn {n[0]} {n[1]} {n[2]}')
for i, (q, n) in enumerate(seiten):
    a, b, c, d = (nv + k + 1 for k in q); ni = nn + i + 1
    # Unity-OBJ ist gespiegelt (Windung unklar): beide Windungen, damit der Stift von allen Seiten geschlossen ist
    out += [f'f {a}/{uv}/{ni} {b}/{uv}/{ni} {c}/{uv}/{ni}', f'f {a}/{uv}/{ni} {c}/{uv}/{ni} {d}/{uv}/{ni}',
            f'f {a}/{uv}/{ni} {c}/{uv}/{ni} {b}/{uv}/{ni}', f'f {a}/{uv}/{ni} {d}/{uv}/{ni} {c}/{uv}/{ni}']
open(f, 'a').write('\n'.join(out) + '\n'); print('Kornstift angehaengt, uv', uv)
