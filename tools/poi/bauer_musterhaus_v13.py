#!/usr/bin/env python3
"""Musterhaus v1.3 (Gebäude-Bauer-Prompt v1.3, Q4/Q7/Q8/Q14): Ausgang = ls-poi-Export des bisherigen Musterhauses
(--poi-export House LORD-16), Maße/Raumprogramm/Grundstück bleiben. Ergänzt nur mit Katalognamen aus docs/poi_katalog.json.
Aufruf: python bauer_musterhaus_v13.py <vorher.lspoi.json> <nachher.lspoi.json>"""
import json, random, sys
src, dst = sys.argv[1], sys.argv[2]
p = json.load(open(src, encoding='utf-8'))
kat = json.load(open('docs/poi_katalog.json', encoding='utf-8'))
dm_ok = set(t if isinstance(t, str) else t['id'] for t in kat['deko']['teile'])
mo_ok = set(m if isinstance(m, str) else m['name'] for m in kat['deko']['moebel'])
tab_ok = set(kat['beutetabellen'])
rnd = random.Random(1513)
log = []
def dek(x, y, z, nx, nz, s):
    if s.startswith('dm:'): assert s[3:] in dm_ok, s
    if s.startswith('m:'): assert s[2:].split(':')[0] in mo_ok, s
    p['deko'].append({'x': x, 'y': y, 'z': z, 'nx': nx, 'nz': nz, 'set': s})

p['name'] = 'Musterhaus v1.3'
p['beschreibung'] = 'Test des Gebäude-Bauer-Prompts v1.3 am Musterhaus (Privathaus, T1, Variante V1)'
p['tags'] = ['variante:V1', 'privat', 'test_v1_3']
p['einmalig'] = False
p['flags']['eigener_zustand'] = False   # Zerstoert/Ruine erzeugt das Spiel (Prompt §0.6)

# Q14: Mikro-Teile auf Auflageflächen (Katalog-Deko; Höhen der Möbel aus Regalboden-Messung wohnen/innen)
for (x, y, z, nx, nz, s) in [
  (8.15, 4.6, 10.5, -1, 0, 'm:tischlampe_buero'), (8.15, 4.6, 10.9, -1, 0, 'dm:buch_liegend_v01'),   # Nachttisch Eltern links (Lampe S17)
  (8.15, 4.6, 13.5, -1, 0, 'dm:tasse'), (8.15, 4.6, 13.2, -1, 0, 'dm:buch_offen_v01'),               # Nachttisch rechts
  (4.87, 5.03, 12.2, 1, 0, 'dm:topfpflanze_geranie'), (4.87, 5.03, 12.9, 1, 0, 'dm:buecherstapel_v01'),  # Kommode
  (4.94, 0.9, 17.2, 1, 0, 'dm:topf_emailliert'), (4.94, 0.9, 17.9, 1, 0, 'dm:einmachglas'),           # Küchenzeile
  (12.13, 0.755, 13.5, -1, 0, 'dm:tasse'), (12.13, 0.755, 13.3, -1, 0, 'dm:buch_offen_v03'),          # Beistelltisch Wohnzimmer
  (5.1, 0.75, 13.3, 1, 0, 'dm:zeitungsstapel'), (5.1, 0.75, 12.6, 1, 0, 'dm:tasse'),                  # Schreibtisch EG
  (12.01, 4.75, 13.3, -1, 0, 'dm:buch_liegend_v03'), (12.01, 4.75, 12.7, -1, 0, 'dm:buecherstapel_v02'),  # Schreibtisch Kind
  (5.5, 4.79, 17.2, 0, 1, 'dm:tasse'),                                                                # Waschbecken Bad
]: dek(x, y, z, nx, nz, s)
log.append('Q14: 15 Mikro-Teile auf Auflageflächen, Tischlampe als Schlafzimmerleuchte')

# Q4 Alterung nach Ursache: Spritzwasserzone (Wasser), Moos Nordseite (Schatten), Ruß/Rost unter Fallrohr-Ebene
walls = [(9.375, 'z', -1, 4.4, 12.6, 'N'), (4.375, 'x', -1, 9.4, 19.6, 'W'), (12.625, 'x', 1, 9.4, 19.6, 'E')]
for pos, ax, sgn, a0, a1, tag in walls:
    t = a0
    while t < a1 - 0.5:
        w = rnd.uniform(0.7, 1.9); w = min(w, a1 - t); c = t + w / 2
        h = rnd.uniform(0.28, 0.5)
        if tag == 'N':   # Nordseite: Moos/Algen, grünlich, höher
            col = (0.30, 0.37, 0.20); h += 0.15
        else:            # Spritzwasser: dunkel, nass
            g = rnd.uniform(0.34, 0.46); col = (g, g * 0.97, g * 0.9)
        y = 0.55 + h / 2
        if ax == 'z': dek(c, y, pos - 0.006, 0, -1, f'farbe:{col[0]:.3f}:{col[1]:.3f}:{col[2]:.3f}:0.97:{w:.3f}:{h:.3f}:0.008')
        else:         dek(pos + sgn * 0.006, y, c, sgn, 0, f'farbe:{col[0]:.3f}:{col[1]:.3f}:{col[2]:.3f}:0.97:{w:.3f}:{h:.3f}:0.008')
        t += w + rnd.uniform(0.5, 1.6)
log.append('Q4: Spritzwasserzone (W/O/N) und Moos/Algen (N) als farbe-Platten, je Fassade >= 3 Spuren mit Ursache')

# Q7/Q13: Beute- und Schlafplatz-Ergänzung (Vorrats-/Wäschekiste, ein Schläfer in der Geschichte "eingefrorener Alltag")
for k in [{'x': 8.0, 'y': 0, 'z': 11.4, 'tabelle': 'haus'},   # Wohnzimmer, Rückwand neben Sofa
          {'x': 5.4, 'y': 4, 'z': 14.0, 'tabelle': 'schlafzimmer'}]:   # Eltern, Fußende
    assert k['tabelle'] in tab_ok; p['kisten'].append(k)
log.append('Q7: 2 Beutekisten (haus, schlafzimmer)')

json.dump(p, open(dst, 'w', encoding='utf-8'), ensure_ascii=False)
print('\n'.join(log))
