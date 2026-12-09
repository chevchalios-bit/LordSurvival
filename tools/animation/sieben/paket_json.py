"""ego_nahkampf_7d_<p>.json aus p_<p>_bahn.json (Format wie ego_nahkampf_schwung.json)."""
import json, sys
from treffer import treffer_bild
for p in ('einhand', 'beid'):
    b = json.load(open(f'p_{p}_bahn.json')); m = json.load(open(f'p_{p}_mess.json'))
    out = {'_info': 'ROT: Bewegung aus Vanilla 7 Days to Die (The Fun Pimps), nur privat, vor Weitergabe ersetzen. Ego-Nahkampfclips auf LS-Mensch v2.1, 60 fps, '
                    'übertragen von Animations-Regie 9.12. (tools/animation/sieben/). Handbahn 1:1 aus 7DtD im Godot-Kameraraum, Arme per IK (Ellbogen zur Handrichtung), '
                    'Schlüsselbein zieht bei weiten Schlägen mit (max 45°), Rest außer Reichweite wird zur Schulter geklemmt. Finger = griffe.json (enge Faust). '
                    'Stielachse = Faustachse der 7DtD-Hand. bahn wie ego_nahkampf_schwung.json (mitte/achse/spitze/handgelenk[_l], mitte_l).' + (' Beidhänder: linke Hand 0,19 m unter der rechten auf dem Stiel.' if p == 'beid' else ''),
           'datei': f'res://assets/animation/ego/ego_nahkampf_7d_{p}.glb', 'clips': {}}
    for n, v in b.items():
        nb = len(v['bahn']); schlag = n.endswith(('_schlag', '_schwer')); tb = treffer_bild(v['bahn'], v['treffer_bild_schaetz'], v['spitze_m_s'])[0] if schlag else None
        mr = [x for x in m[n] if x['seite'] == 'r']
        out['clips'][n] = dict(clip=n, quelle='7DtD ' + v['quelle7'] + ' (rot, nur privat)', fps=60, dauer_s=round((nb - 1) / 60, 3),
                               **({'treffer_s': round(tb / 60, 3), 'treffer_bild': tb, 'treffer_hinweis': 'R2: erstes Bild ab der schnellsten Spitze mit Waffenkopf im Ich-Bild (treffer.py)'} if schlag else {}),
                               spitze_max_m_s=max(v['spitze_m_s']), schleife=n.endswith('_ruhe'),
                               raum='Kameraraum Godot (x rechts, y oben, -z vorn), Meter, Ursprung Auge',
                               pruef=dict(handgelenk_max_grad=max(x['handgelenk_grad'] for x in mr), schulterzug_max_grad=max(x['schulter_grad'] for x in mr),
                                          klemm_max_mm=max(x['klemm_mm'] for x in mr)),
                               bahn=v['bahn'], spitze_m_s=v['spitze_m_s'])
        if p == 'beid': out['clips'][n]['griff_ik'] = {'r': [0.0, 0.95], 'l': [0.0, 0.95]}
    json.dump(out, open(f'ego_nahkampf_7d_{p}.json', 'w'), indent=1, ensure_ascii=False)
    print(p, len(out['clips']), 'Clips')
