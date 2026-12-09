"""ego_nahkampf_7d_{einhand,beid}.json aus p21_*_bahn/mess/griff.json (v2.1-Arme, Ansicht R1, Kamerapunkt 7DtD)."""
import json, sys
sys.path.insert(0, '/home/user/lordsurvival/tools/animation/sieben')
from treffer import treffer_bild
GR = {'einhand': ['einhand'], 'beid': ['axt', 'vorschlaghammer']}
INFO = ('ROT: Bewegung aus Vanilla 7 Days to Die (The Fun Pimps), nur privat, vor Weitergabe ersetzen. Ego-Nahkampfclips auf LS-Mensch v2.1, 60 fps, '
        'Animations-Regie 9.12. (tools/animation/arm7/, v21_sieben.sh): Griffe+Bahnen 1:1 aus 7DtD, Ansicht R1 (starre Kipp/Gier/Vorschiebung je Bild, von Lord abgenommen), '
        'Kamerapunkt 7DtD: Arme im Kameraraum um (0,+0,039,-0,161) versetzt - ist in bahn schon eingerechnet (bahn = echter Godot-Kameraraum, Ursprung Auge), '
        'kein eigenes Versatzfeld nötig. Faust = R4b (geschlossene v2.1-Faust, Finger im glb). Rohr nimmt die Keulen-Clips. '
        'Armnetz: hand_glatt (Hautdelle Handfläche) muss auf spieler_arme.glb angewendet sein.')
for p, teile in GR.items():
    out = {'_info': INFO + (' Beidhänder: linke Faust per IK auf der Stielachse (7DtD-Vorschlaghammer-Clip, auch Axt). ziehen/wegstecken für Beidhänder noch NICHT enthalten (alte behalten).' if p == 'beid'
                            else ' Machete hat keinen schwer-Clip (7DtD hat keinen).'),
           'datei': f'res://assets/animation/ego/ego_nahkampf_7d_{p}.glb', 'griff': {}, 'clips': {}}
    for t in teile:
        b = json.load(open(f'p21_{t}_bahn.json')); m = json.load(open(f'p21_{t}_mess.json'))
        out['griff'][t] = json.load(open(f'p21_{t}_griff.json'))
        for n, v in b.items():
            nb = len(v['bahn']); schlag = n.endswith(('_schlag', '_schwer'))
            tb = treffer_bild(v['bahn'], v['treffer_bild_schaetz'], v['spitze_m_s'])[0] if schlag else None
            mr = [x for x in m[n] if x['seite'] == 'r']; ml = [x for x in m[n] if x['seite'] == 'l']
            pr = dict(handgelenk_max_grad=max(x['handgelenk_grad'] for x in mr), schulterzug_max_grad=max(x['schulter_grad'] for x in mr),
                      klemm_max_mm=max(x['klemm_mm'] for x in mr))
            if ml and p == 'beid': pr['handgelenk_l_max_grad'] = max(x['handgelenk_grad'] for x in ml)
            c = dict(clip=n, quelle='7DtD ' + v['quelle7'] + ' (rot, nur privat)', fps=60, dauer_s=round((nb - 1) / 60, 3),
                     **({'treffer_s': round(tb / 60, 3), 'treffer_bild': tb, 'treffer_hinweis': 'erstes Bild ab der schnellsten Spitze mit Waffenkopf im Ich-Bild (treffer.py)'} if schlag else {}),
                     spitze_max_m_s=max(v['spitze_m_s']), schleife=n.endswith('_ruhe'),
                     raum='Kameraraum Godot (x rechts, y oben, -z vorn), Meter, Ursprung Auge; Kamerapunkt-Versatz eingerechnet',
                     pruef=pr, bahn=v['bahn'], spitze_m_s=v['spitze_m_s'])
            if p == 'beid': c['griff_ik'] = {'r': [0.0, 0.95], 'l': [0.0, 0.95]}
            out['clips'][n] = c
    json.dump(out, open(f'/tmp/a7/ego_nahkampf_7d_{p}.json', 'w'), indent=1, ensure_ascii=False)
    print(p, len(out['clips']), {n: (c['pruef'], c.get('treffer_bild'), c['dauer_s']) for n, c in out['clips'].items()})
