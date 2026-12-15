#!/usr/bin/env python3
"""Block-Katalog LordSurvival: alle Blöcke nach Art und nach Gebäude, automatisch erzeugt.
Quellen (alle nur lesend):
  _neue_bloecke/LORDSURVIVAL_BLOCK_MASTERKATALOG.json   GLB-Blöcke (Masterkatalog)
  docs/poi_katalog.json                                 Formen im Code (Blocks.All, erzeugt mit --poi-katalog)
  docs/poi_plaene/*.md                                  Gebäudepläne (Titel), optional
  docs/gebaeude_planung/FEHLLISTE_*.md                  Fehllisten des Gebäude-Planers (geplante Blöcke), optional
  game/assets/neue_bloecke/neue_bloecke.json            Anmeldung im Spielkatalog (dm:<id>), optional
Aufruf:  python tools/block_katalog.py [Projektwurzel]   -> docs/BLOCK_KATALOG.md und docs/BLOCK_KATALOG.html
Nur Standardbibliothek."""
import json, re, sys, html, collections, os
from pathlib import Path

root = Path(sys.argv[1] if len(sys.argv) > 1 else '.').resolve()
pc = Path(os.environ.get('LS_PC_ROOT', str(root))).resolve()   # PC-Hauptordner mit _neue_bloecke und docs/poi_plaene (ungetrackt), falls root ein Worktree ist
def rd(p):
    p = root / p
    return json.loads(p.read_text(encoding='utf-8')) if p.exists() else None

master = (json.loads((pc / '_neue_bloecke/LORDSURVIVAL_BLOCK_MASTERKATALOG.json').read_text(encoding='utf-8')) if (pc / '_neue_bloecke/LORDSURVIVAL_BLOCK_MASTERKATALOG.json').exists() else None) or {'eintraege': [], 'lore_pois': {}}
poi = rd('docs/poi_katalog.json') or {'formen': []}
reg = rd('game/assets/neue_bloecke/neue_bloecke.json')
angemeldet = set((reg or {}).get('teile', {}).keys())
lore = master.get('lore_pois', {})

# --- Pläne
plaene = {}
pd = pc / 'docs/poi_plaene'
if pd.exists():
    for f in sorted(pd.glob('*.md')):
        if f.name.lower() == 'readme.md': continue
        t = next((l[2:].strip() for l in f.read_text(encoding='utf-8').splitlines() if l.startswith('# ')), f.stem)
        plaene[f.name] = t
PLAN_KEYS = {  # Lore-Schlüssel -> Stichworte im Plantitel
 'tankstelle': ['tank', 'zapfhaus', 'autohof'], 'werkstatt': ['werkstatt', 'kolben'], 'autohaus': ['autohaus'], 'laden': ['laden', 'supermarkt', 'frisch'],
 'feuerwehr': ['feuerwehr'], 'polizei': ['polizei'], 'klinik': ['klinik', 'krankenhaus'], 'schule': ['schul'], 'jva': ['jva'], 'kirche': ['jakob', 'kirche'],
 'bahnhof': ['bahnhof'], 'bauernhof': ['hof'], 'wohnhaus': ['wohn'], 'industrie': ['industrie', 'fabrik', 'nordchem'], 'bunker': ['bunker'], 'depot': ['depot'],
 'gastro': ['gasthof', 'bäcker', 'bar'], 'kino': ['kino', 'lichtspiele'], 'silo': ['silo', 'landhandel'], 'flugplatz': ['landeplatz', 'flug'],
}
def plan_links(key):
    ws = PLAN_KEYS.get(key, [key])
    return [f for f, t in plaene.items() if any(w in t.lower() for w in ws)]

# --- Blöcke vereinheitlichen
ART_FORM = {  # poi_katalog Kategorie -> Art
 'Würfel': 'Wand/Voll', 'Platten und Wände': 'Wand/Voll', 'Rampen und Keile': 'Dach/Rampe', 'Rund': 'Technik/Rohre', 'Säulen und Träger': 'Stütze/Träger',
 'Treppen und Stege': 'Treppe/Steg', 'Dach': 'Dach/Entwässerung', 'Zierleisten': 'Zierleiste/Fassade', 'Fenster und Türen': 'Fenster/Tür',
 'Zäune und Gitter': 'Zaun/Sperre', 'Bau': 'Bau/Ausstattung', 'Ruinen': 'Ruine'}
items = []
for f in poi['formen']:
    items.append(dict(id=f['schluessel'], name=f['name'], quelle='Form (Code)', art=ART_FORM.get(f['kategorie'], f['kategorie']), sub=f['kategorie'],
                      gebaeude=['alle Gebäude'], masse='1 m Raster', status='im Spiel', animiert=False))
ROLLE = {'Werbung/Fassaden-Emblem': 'Schild/Billboard', 'Außenbereich': 'Außenanlage/Deko', 'Einfriedung/Zaun': 'Zaun/Sperre', 'Eingang/Tor': 'Fenster/Tür/Tor',
         'Dach/Aufbau': 'Dach/Entwässerung', 'Innenraum': 'Innenausstattung', 'Fassade': 'Zierleiste/Fassade', 'Technik/Rohre': 'Technik/Rohre',
         'Verteidigung/Sperre': 'Zaun/Sperre', 'Fenster': 'Fenster/Tür/Tor', 'Allgemein': 'Allgemein', 'Boden/Entwässerung': 'Boden/Entwässerung',
         'Straßenausstattung': 'Straße/Gleis', 'Fundament': 'Bau/Ausstattung'}
for e in master['eintraege']:
    gb = e.get('gebaeude_bauer') or {}
    art = ROLLE.get(gb.get('einbau_rolle'), gb.get('einbau_rolle') or e['typ'])
    if e['typ'] == 'schiene': art = 'Straße/Gleis'
    items.append(dict(id=e['id'], name=e['name'], quelle='GLB ' + e['paket'], art=art, sub=e['typ'], gebaeude=gb.get('gebaeude_typen') or ['unzugeordnet'],
                      lore=e.get('lore_poi_keys') or [], masse=e.get('masse_m', ''), status='im Spiel' if e['id'] in angemeldet else ('auf PC' if (pc / e['zielpfad_pc'].replace('I:\\LordSurvival\\', '').replace('\\', '/')).exists() else 'nur Box'),
                      animiert=bool(e.get('animiert')), remaster=bool(e.get('remaster'))))

# --- Fehllisten (geplant)
geplant = []
fd = root / 'docs/gebaeude_planung'
if fd.exists():
    for f in sorted(fd.glob('FEHLLISTE_0*.md')):
        for l in f.read_text(encoding='utf-8').splitlines():
            if l.startswith('|') and '`ls_block_' in l:
                c = [x.strip() for x in l.strip('|').split('|')]
                ids = re.findall(r'`(ls_block_[a-z0-9_]+)`', c[1])
                for i in ids:
                    geplant.append(dict(id=i, nr=c[0], name=c[2][:60] if len(c) > 2 else '', prio=(c[-1].replace('*', '') or '')[:12], quelle=f.stem))
have = {i['id'] for i in items}
geplant = [g for g in geplant if g['id'] not in have]

# --- Ausgabe
def md_table(rows, head):
    o = ['| ' + ' | '.join(head) + ' |', '|' + '---|' * len(head)]
    o += ['| ' + ' | '.join(str(x).replace('|', '/') for x in r) + ' |' for r in rows]
    return o

forms = [i for i in items if i['quelle'] == 'Form (Code)']
glbs = [i for i in items if i['quelle'] != 'Form (Code)' and i['sub'] != 'billboard']
bbs = [i for i in items if i['sub'] == 'billboard']
L = ['# Block-Katalog LordSurvival', '', 'Automatisch erzeugt mit `tools/block_katalog.py`, nicht von Hand ändern. Quellen siehe Skript-Kopf.', '',
     f'**{len(items)} Einträge:** {len(forms)} Formen im Code, {len(glbs)} GLB-Blöcke, {len(bbs)} Werbetafeln; im Spielkatalog (`dm:`) angemeldet: {sum(1 for i in items if i["status"]=="im Spiel" and i["quelle"]!="Form (Code)")}; geplant (Fehllisten, noch nicht gebaut): {len(geplant)}.', '']

FEHL_GEB = {'FEHLLISTE_01_landtank': 'Tankstelle', 'FEHLLISTE_06_rudis_werkstatt': 'Werkstatt'}
formsum = collections.Counter(x['art'] for x in forms)
L += ['## 1. Nach Gebäudetyp (Hauptgliederung)', '',
      'Je Gebäudetyp nach Art des Blocks unterteilt. Die **Formen im Code** (' + str(len(forms)) + ') passen zu jedem Gebäude und stehen unter Abschnitt 2; hier stehen die GLB-Sonderblöcke, die Werbetafeln und die geplanten Blöcke je Gebäudetyp.', '']
by = collections.defaultdict(list)
for i in glbs: 
    for g in i['gebaeude']: by[g].append(i)
bbby = collections.defaultdict(list)
for x in bbs:
    for k in x.get('lore', []) or ['unzugeordnet']: bbby[k].append(x)
gp = collections.defaultdict(list)
for g in geplant: gp[FEHL_GEB.get(g['quelle'], 'unzugeordnet')].append(g)
L += md_table([(g, len(v), len(gp.get(g, []))) for g, v in sorted(by.items(), key=lambda kv: -len(kv[1]))], ['Gebäudetyp', 'GLB-Blöcke', 'geplant (Fehlliste)'])
L.append('')
for g in sorted(set(by) | set(gp)):
    v = by.get(g, [])
    L += [f'### {g}', '']
    keys = [k for k in PLAN_KEYS if k in g.lower() or g.lower() in k]
    pl = sorted({f for k in keys for f in plan_links(k)})
    if pl: L += ['Bau-Blätter: ' + ', '.join(f'`docs/poi_plaene/{f}`' for f in pl[:6]), '']
    byart = collections.defaultdict(list)
    for x in v: byart[x['art']].append(x)
    for a, xs in sorted(byart.items()):
        L += [f'**{a}** ({len(xs)})', ''] + md_table([(x['id'], x['name'], x['masse'], x['status'], 'ja' if x['animiert'] else '') for x in sorted(xs, key=lambda x: x['id'])], ['ID', 'Name', 'Maße', 'Status', 'anim.']) + ['']
    if gp.get(g):
        L += [f'**Geplant, noch nicht gebaut** ({len(gp[g])})', ''] + md_table([(x['id'], x['nr'], x['prio']) for x in gp[g]], ['ID (Vorschlag)', 'Nr', 'Prio']) + ['']
L += ['### Lore-Orte und Bau-Blätter', '']
lo = collections.defaultdict(list)
for i in glbs + bbs:
    for k in i.get('lore', []): lo[k].append(i)
L += md_table([(k, lore.get(k, ''), len(v), ', '.join(plan_links(k)[:4])) for k, v in sorted(lo.items())], ['Lore-Schlüssel', 'Ort (Lore)', 'Blöcke', 'Plan-Dateien'])
L.append('')
L += ['## 2. Nach Art des Blocks (alle Gebäude)', '']
arts = collections.defaultdict(list)
for i in items: arts[i['art']].append(i)
L += md_table([(a, len(v), formsum.get(a, 0), sum(1 for x in v if x['quelle'] != 'Form (Code)')) for a, v in sorted(arts.items())], ['Art', 'gesamt', 'Formen (Code)', 'GLB'])
L.append('')
for a, v in sorted(arts.items()):
    fv = [x for x in v if x['quelle'] == 'Form (Code)']
    if fv:
        subs = collections.Counter(x['sub'] for x in fv)
        L.append(f'- **{a}**: Formen im Code: ' + ', '.join(f'{k} {n}' for k, n in subs.items()) + ' (Schlüssel in `docs/poi_katalog.json`).')
L.append('')
L += ['## 3. Werbetafeln (Billboards)', '', f'{len(bbs)} Einträge. Je Gebäude: Plan-Datei nennt die bb_XX (siehe `docs/poi_plaene/README.md`).', '']
L += md_table([(x['id'], x['name'], ', '.join(x.get('lore', [])[:3])) for x in sorted(bbs, key=lambda x: x['id'])], ['ID', 'Name', 'Lore'])
L.append('')
L += ['## 4. Alle geplanten Blöcke (Fehllisten des Gebäude-Planers)', '']
if geplant:
    L += md_table([(g['id'], g['nr'], g['name'], g['prio'], g['quelle']) for g in geplant], ['ID (Vorschlag)', 'Nr', 'Name', 'Prio', 'Quelle'])
else: L.append('Keine Fehllisten gefunden.')
L.append('')
md = '\n'.join(L)
(root / 'docs').mkdir(exist_ok=True)
(root / 'docs/BLOCK_KATALOG.md').write_text(md, encoding='utf-8')

# --- HTML (durchsuchbar)
rowsh = ''.join(f'<tr><td>{html.escape(i["id"])}</td><td>{html.escape(i["name"])}</td><td>{html.escape(i["art"])}</td><td>{html.escape(", ".join(i["gebaeude"][:5]))}</td><td>{html.escape(str(i["masse"]))}</td><td>{html.escape(i["quelle"])}</td><td>{i["status"]}</td></tr>' for i in items if i['quelle'] != 'Form (Code)')
rowsh += ''.join(f'<tr class="geplant"><td>{html.escape(g["id"])}</td><td>{html.escape(g["name"])}</td><td>geplant</td><td></td><td></td><td>{html.escape(g["quelle"])}</td><td>geplant {html.escape(g["prio"])}</td></tr>' for g in geplant)
page = f'''<!DOCTYPE html><html lang="de"><meta charset="utf-8"><title>Block-Katalog LordSurvival</title>
<style>body{{font:14px system-ui;margin:1rem;background:#161616;color:#ddd}}td,th{{padding:3px 8px;border-bottom:1px solid #333;text-align:left}}.geplant{{color:#e0b050}}input{{width:30rem;padding:6px}}</style>
<h1>Block-Katalog LordSurvival</h1><p>{len(forms)} Formen im Code (Würfel, Wand, Dach, Treppe, Zierleiste, Zaun, Ruine; siehe BLOCK_KATALOG.md), {len(glbs)+len(bbs)} GLB-Einträge, {len(geplant)} geplant.</p>
<input id=q placeholder="Filter: ID, Name, Art, Gebäude, Paket, Status" oninput="f()"><table id=t><tr><th>ID<th>Name<th>Art<th>Gebäude<th>Maße<th>Paket<th>Status</tr>{rowsh}</table>
<script>function f(){{var q=document.getElementById('q').value.toLowerCase();document.querySelectorAll('#t tr').forEach(function(r,i){{if(i)r.style.display=r.textContent.toLowerCase().includes(q)?'':'none'}})}}</script></html>'''
(root / 'docs/BLOCK_KATALOG.html').write_text(page, encoding='utf-8')
print('OK', len(items), 'Einträge,', len(geplant), 'geplant')
