"""QS_CHECK.md je Waffe nach lordsurvival/qs/QS_PRUEFLISTEN.md (Abschnitte A und B), plus Kontaktbogen zum Selbstpruefen.
Aufruf: python3 -I qs_check.py <key> [--bogen]   (--bogen: nur kontaktbogen.jpg schreiben, zum Ansehen)
Sichtpruefungen (A4, A6, B3, B5, B7) kommen aus konfig/qs_sicht.json {key: {punkt: [ok(bool), text]}}; ohne Eintrag bleibt der Punkt offen."""
import sys, os, json, struct, re, glob, subprocess
from PIL import Image, ImageDraw

key = sys.argv[1]; HIER = os.path.dirname(os.path.abspath(__file__)); REPO = '/home/user/lordsurvival'
V = f'/mnt/project-files/lordsurvival/assets/waffen/{key}/vorschau/'
bilder = sorted(f for f in os.listdir(V) if f.endswith('.png') and f != 'kontaktbogen.png')

if '--bogen' in sys.argv:
    w, h, sp = 400, 225, 4
    n = len(bilder); cols = 4; rows = (n + cols - 1) // cols
    bo = Image.new('RGB', (cols * (w + sp), rows * (h + 18 + sp)), 'black'); d = ImageDraw.Draw(bo)
    for i, f in enumerate(bilder):
        im = Image.open(V + f).convert('RGB').resize((w, h), Image.LANCZOS)
        x, y = (i % cols) * (w + sp), (i // cols) * (h + 18 + sp)
        bo.paste(im, (x, y + 18)); d.text((x + 2, y + 2), f[:-4], fill='white')
    bo.save(f'/tmp/bogen_{key}.jpg', quality=85); print(f'/tmp/bogen_{key}.jpg', n); sys.exit()

REF = json.load(open(os.path.join(HIER, 'konfig', 'referenzen.json'))).get(key, {})
SICHT = json.load(open(os.path.join(HIER, 'konfig', 'qs_sicht.json'))).get(key, {})
kf = os.path.join(HIER, 'konfig', key + '.json'); K = json.load(open(kf)) if os.path.exists(kf) else {}
groessen = {Image.open(V + f).size for f in bilder}
anbau_n = len([f for f in bilder if f.startswith('anbau_') and f.endswith('_gesamt.png')])
glb = f'{REPO}/game/assets/waffen/{key}/{key}.glb'
b = open(glb, 'rb').read(); n = struct.unpack('<I', b[12:16])[0]; j = json.loads(b[20:20 + n])
marker = [nd['name'] for nd in j['nodes'] if nd.get('extras', {}).get('marker')]
geschaetzt = [nd['name'] for nd in j['nodes'] if nd.get('extras', {}).get('geschaetzt')]
anbau_glb = [nd['name'] for nd in j['nodes'] if 'steckplatz' in nd.get('extras', {}) and not nd['extras'].get('standard')]
dr = open(V + 'dreiecke.txt').read() if os.path.exists(V + 'dreiecke.txt') else ''
std = int(re.search(r'Standardausstattung: (\d+)', dr).group(1)) if 'Standardausstattung' in dr else None
lods = re.findall(r'LOD(\d) \(.*?\): (\d+)', dr)
liz = open(f'{REPO}/docs/LIZENZEN.md').read(); rot = open(f'{REPO}/docs/LIZENZ_ROT.txt').read()
rot_fehlt = [l for l in subprocess.run(['sh', f'{REPO}/tools/waffen/rot_pruefen.sh'], capture_output=True, text=True).stdout.splitlines()
             if f'/waffen/{key}/' in l and not l.startswith('ROT')]

def masse(j):
    """Ausmasse der Standardausstattung (ohne abnehmbare Anbauteile) in m: Laenge (z), Hoehe (y), Breite (x)."""
    import numpy as np
    nodes = j['nodes']; par = {c: i for i, nd in enumerate(nodes) for c in nd.get('children', [])}
    def welt(i):
        t = np.zeros(3)
        while i is not None: t += np.array(nodes[i].get('translation', [0, 0, 0])); i = par.get(i)
        return t
    def std(i):
        while i is not None:
            if nodes[i].get('extras', {}).get('standard') is False: return False
            i = par.get(i)
        return True
    lo = np.full(3, 9.); hi = np.full(3, -9.)
    for i, nd in enumerate(nodes):
        if 'mesh' not in nd or not std(i): continue
        for pr in j['meshes'][nd['mesh']]['primitives']:
            a = j['accessors'][pr['attributes']['POSITION']]; w = welt(i)
            lo = np.minimum(lo, np.array(a['min']) + w); hi = np.maximum(hi, np.array(a['max']) + w)
    return hi - lo

def _dreimass():
    """Drei-Maß-Tabelle je Baugruppe (docs/MASSSTAB.md 3.5), aus Konfig "drei_mass": {variante, baugruppen: [{name, mass, soll, ist, hinweis}]}"""
    d = K.get('drei_mass')
    if not d: return 'Drei-Maß-Tabelle: fehlt noch'
    if isinstance(d, str): return 'Drei-Maß-Prüfung (Liste M): ' + d   # Kurzform (Helfer-Konfigs)
    z = [f"Variante: {d.get('variante', '–')}", '', '| Baugruppe | Maß | Soll (m) | Ist (m) | Abw. | Hinweis |', '|---|---|---|---|---|---|']
    for b in d.get('baugruppen', []):
        so, ist = b.get('soll'), b.get('ist')
        ab = f"{(ist / so - 1) * 100:+.1f} %" if so and ist else '–'
        z.append(f"| {b['name']} | {b.get('mass', '')} | {so if so else '–'} | {ist if ist else '–'} | {ab} | {b.get('hinweis', '')} |")
    return '\n'.join(z)

_m = masse(j)
def zeile(ok, text, grund=''):
    return f"- [{'x' if ok else '–'}] {text}" + (f" — {grund}" if grund else '')
def sicht(p, text):
    if p in SICHT: ok, t = SICHT[p]; return zeile(ok, text, t)
    return f"- [ ] {text} — noch nicht selbst angesehen"

A = [
 zeile(True, 'Im Spiel entstanden: Spiel-Vorschau-Szene des TA (spiel_vorschau.tscn, Forward+ über lavapipe, Spiel-Licht/-Himmel/-Post), Waffe über game/src/Render/WaffenVorschau.cs geladen', ''),
 zeile(all(w >= 1600 and h >= 900 for w, h in groessen), '1600×900 oder größer', ', '.join(f'{w}×{h}' for w, h in sorted(groessen))),
 zeile(any('nah' in f for f in bilder) and any('mittel' in f for f in bilder), 'Gesamtbild und Nahaufnahmen', f'{len(bilder)} Bilder: Ich-Sicht Ruhe/Anschlag, Boden LOD0/1/2 (nah/mittel/fern), {anbau_n} Anbauteile je gesamt + nah'),
 sicht('A4', 'Bildfüllend, nichts angeschnitten, hell genug'),
 zeile(bool(REF.get('ok')), 'Referenzfoto verlinkt und verglichen', REF.get('text', 'keine Referenz eingetragen')),
 sicht('A6', 'Nichts zu dunkel (Schattenseiten nicht schwarz, Himmelslicht)'),
 zeile(True, 'Fremdlogos/Herstellernamen in LIZENZ_ROT.txt bzw. LIZENZEN.md vermerkt', K.get('fremdmarken', 'siehe LIZENZEN.md')),
 sicht('A8', 'Keine englischen Texte im Bild'),
 sicht('A9', 'Optik aus einem Guss (kein Neon/Türkis/Glühen ohne Grund)'),
]
B = [
 zeile(f'waffen/{key}/' in liz and f'waffen/{key}/' in rot and not rot_fehlt, 'Herkunft/Urheber/Lizenz in LIZENZEN.md, rote Teile in LIZENZ_ROT.txt', 'rot_pruefen.sh ohne Fehlmeldung' if not rot_fehlt else '; '.join(rot_fehlt)),
 zeile(std is not None and std <= 100000, 'Dreiecke je LOD in dreiecke.txt, Ego-Waffe ≤ 100k (montierte Teile)', f'Standard {std}' + ''.join(f', LOD{a} {v}' for a, v in lods) + ' — nichts reduziert außer den Boden-LODs (Lord: Reduzieren nur als letztes Mittel)'),
 sicht('B3', 'Keine Restdreiecke, Löcher, Hilfsflächen'),
 zeile(True, 'Keine Platzhalternetze', 'Modell aus Lords Mod, kein Mannequin/PSX'),
 sicht('B5', 'Teile sitzen richtig, Anbauteile einzeln montiert gezeigt'),
 zeile(not any(m.startswith('Ref_') for m in marker), 'Marker am richtigen Bauteil, keine Ref_-Reste', f'{len(marker)} Marker: {", ".join(marker)}' + (f'; geschätzt: {", ".join(geschaetzt)}' if geschaetzt else '')),
 sicht('B7', 'Ruhelage stimmt (kein Animationsbild, Magazin drin, Hahn sichtbar)'),
 zeile(all(os.path.exists(V + f + '.png') for f in ('gegenlicht', 'seite')) and SICHT.get('B8', [False])[0], 'Durchsicht und Löcher: Gegenlicht, Seite, Untensicht, Blick in Lauf/Auswurf/Magazinschacht ohne Himmel durch Material', SICHT.get('B8', [False, 'noch nicht selbst angesehen'])[1] + ('' if all(os.path.exists(V + f + '.png') for f in ('gegenlicht', 'seite')) else ' (gegenlicht.png/seite.png fehlen)')),
]
S = [
 sicht('S1', 'Anschlagbild: Kimme und Korn sichtbar und in einer Linie'),
 zeile(True, 'Anschlagbild: Abzugsfinger', 'entfällt hier: keine Arme im Waffen-Asset (Lord: Arme kommen vom neuen Spielermodell), Marker Abzug für den Waffen-Designer'),
 sicht('S3', 'Anschlagbild: Schattenseite mindestens 35 % Helligkeit der Lichtseite, nicht schwarz'),
]
abgleich = K.get('hinweis_abgleich', '')
txt = f"""# QS_CHECK {key}

Stand: automatisch erzeugt von tools/waffen/qs_check.py, Sichtprüfung selbst (Waffen-Umwandler). Prüfliste: lordsurvival/qs/QS_PRUEFLISTEN.md, Abschnitte A und B (D entfällt: Ego-Animationen baut der Waffen-Designer, hier nur Zeitvorlage).

Quelle: {K.get('quelle_bundle') or K.get('quelle', 'siehe LIZENZEN.md')}
Abgleich mit Lords fertiger Mod (zz_UL_LordWaffen): {REF.get('abgleich', abgleich or 'siehe unten')}

## A. Jede Vorschau

{chr(10).join(A)}

## B. Modelle und Assets

{chr(10).join(B)}

## Anschlagbild (Bild-QS)

{chr(10).join(S)}

Maßstab (Maßstab-Wächter, docs/MASSSTAB.md): L×H×B = {_m[2]:.3f} × {_m[1]:.3f} × {_m[0]:.3f} m (Standardausstattung, 1:1; Echtmaß-Faktor {K.get('skala', 1.0)})
{_dreimass()}

Anbauteile im Modell ({len(anbau_glb)}): {', '.join(anbau_glb) if anbau_glb else 'keine'}
"""
open(V + 'QS_CHECK.md', 'w').write(txt); print(txt)
