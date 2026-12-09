"""R2 (Bild-QS P1 3): Trefferbild = erstes Bild ab der schnellsten Spitze, in dem der Waffenkopf im Ich-Bild liegt
(Spitze = mitte + 0,5 m Stielachse, Kameraraum Godot: |Gieren| < 25°, Nicken -25..+20°, vm_fov 55 senkrecht)."""
import math
def kopf_winkel(f, L=0.5):
    p = [f['mitte'][k] + f['achse'][k] * L for k in range(3)]
    return math.degrees(math.atan2(p[0], -p[2])), math.degrees(math.atan2(p[1], math.hypot(p[0], p[2])))
def treffer_bild(bahn, tb, v=None):
    # unter den Bildern mit Kopf im Bild das mit der schnellsten Spitze (mind. 20 % des Höchstwerts), sonst das schnellste
    if v is None: return tb, False
    for i in range(max(0, tb - 2), len(bahn)):
        g, n = kopf_winkel(bahn[i])
        if abs(g) < 25 and -25 < n < 20 and v[i] >= 0.2 * max(v): return i, True
    vmax = max(v); best = None
    for i in range(len(bahn)):
        g, n = kopf_winkel(bahn[i])
        if abs(g) < 25 and -25 < n < 20 and v[i] >= 0.2 * vmax and (best is None or v[i] > v[best]): best = i
    return (best, True) if best is not None else (tb, False)
if __name__ == '__main__':
    import json, sys
    for f in sys.argv[1:]:
        for n, c in json.load(open(f)).items():
            if n.endswith(('_schlag', '_schwer')) or 'test' in n:
                i, ok = treffer_bild(c['bahn'], c['treffer_bild_schaetz'], c['spitze_m_s']); g, k = kopf_winkel(c['bahn'][i])
                print(n, 'schnellste', c['treffer_bild_schaetz'], '-> treffer', i, 'im Bild' if ok else 'NICHT im Bild', f'Gieren {g:.0f} Nicken {k:.0f}', 'von', len(c['bahn']))
