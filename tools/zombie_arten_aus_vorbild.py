#!/usr/bin/env python3
"""Liest die Zombie-Werte des Vorbilds (7 Days to Die + Undead Legacy) und schreibt game/data/zombie_arten.json.

Nur LESEN der Vorbild-Dateien, als Wertequelle für eigene Daten (Lord 17.12.): nichts wird kopiert, nur Zahlen
(Leben, Tempo, Schaden, Rüstung, Regeneration, Gewichte) landen in unserem eigenen Format.
Aufruf: python3 tools/zombie_arten_aus_vorbild.py <Data/Config> <Mods/UndeadLegacy/Config> <ausgabe.json>
Lord-Vorgaben: kein Spinnenzombie; Rancher/Schneezombie/Spitter/Chuck ohne Wurf-/Spuckattacke.
"""
import json, re, sys, collections
import xml.etree.ElementTree as ET

cfg, ulcfg, out = sys.argv[1], sys.argv[2], sys.argv[3]
VARS = ['keine', 'feral', 'radiated', 'charged', 'infernal']
SUFFIX = {'Feral': 'feral', 'Radiated': 'radiated', 'Charged': 'charged', 'Infernal': 'infernal'}
EXCLUDE = {'zombieSpider'}          # Lord 17.12.: kein Spinnenzombie
REF = {'leben': 200.0, 'tempo': 1.25, 'schaden': 10.0, 'block': 8.0}   # Normal (Boe): healthNormal, MoveSpeedAggro 1,25, meleeHandZombie01

ec = ET.parse(f'{cfg}/entityclasses.xml').getroot()
ents = {e.get('name'): e for e in ec.iter('entity_class')}
var = {p.get('name'): float(p.get('value')) for r in ec.iter('replace_passive_effect') for p in r.findall('property')}

def val(v):
    if v is None: return None
    v = v.strip()
    if v.startswith('^'): return var.get(v[1:])
    try: return float(v)
    except ValueError: return None

def resolve(n):
    e = ents[n]; d = {'health': None, 'resist': 0.0, 'regen': 0.0}
    ex = e.get('extends')
    if ex in ents: d = resolve(ex)
    d = dict(d)
    for p in e.findall('property'):
        d[p.get('name')] = p.get('value')
    for g in e.findall('effect_group'):
        for pe in g.findall('passive_effect'):
            if pe.get('name') == 'HealthMax' and pe.get('operation') == 'base_set': d['health'] = val(pe.get('value'))
            if pe.get('name') == 'PhysicalDamageResist' and pe.get('operation') == 'base_set' and not pe.get('tags'): d['resist'] = float(pe.get('value'))
        for te in g.findall('triggered_effect'):
            if te.get('cvar') == 'RadiatedRegenAmount': d['regen'] = float(te.get('value'))
    return d

items = {i.get('name'): i for i in ET.parse(f'{cfg}/items.xml').getroot().iter('item')}
def hand(n, key):
    seen = 0
    while n in items and seen < 8:
        i = items[n]
        for p in i.iter('property'):
            if p.get('name') == key: return float(p.get('value'))
        ex = [p.get('value') for p in i.findall('property') if p.get('name') == 'Extends']
        n = ex[0] if ex else None; seen += 1
    return None

def entry(n):
    d = resolve(n)
    sp = d.get('MoveSpeedAggro')
    tempo = float(sp.split(',')[-1]) if sp else None
    h = d.get('HandItem')
    dm = hand(h, 'DamageEntity') if h else None
    bl = hand(h, 'DamageBlock') if h else None
    return {'leben': d['health'], 'tempo': tempo, 'schaden': dm, 'block': bl, 'regen_hp_s': round(d['regen'] / 2.5, 3), 'resist': d['resist'], 'groesse': float(d['SizeScale']) if d.get('SizeScale') else None, 'tags': d.get('Tags', '')}

base = [n for n in ents if n.startswith('zombie') and 'Template' not in n and n not in EXCLUDE and not any(n.endswith(s) for s in SUFFIX)]
arten = []
for n in base:
    w = {}
    for v in VARS:
        cn = n + ('' if v == 'keine' else {y: x for x, y in SUFFIX.items()}[v])
        if cn in ents and cn not in EXCLUDE: w[v] = entry(cn)
    if 'keine' not in w: continue
    b = w['keine']
    # fehlende Werte: Variante erbt vom Grundzombie, sonst Normal-Referenz
    for v, x in w.items():
        for k in ('leben', 'tempo', 'schaden', 'block'):
            if x[k] is None: x[k] = (b[k] if b[k] is not None else REF[k])
    arten.append({'id': n, 'name': n[len('zombie'):], 'groesse': b['groesse'] or 1.0, 'ruestung': b['resist'] / 100.0, 'werte': {v: {k: x[k] for k in ('leben', 'tempo', 'schaden', 'block', 'regen_hp_s')} for v, x in w.items()}})

# Undead Legacy: Feuerwehrmann (eigene Klasse, Leben 300/600/900, 50 % Schadensresistenz, explodiert)
ulb = entry('zombieSoldier')
arten.append({'id': 'ulmZombieFirefighter', 'name': 'Firefighter', 'groesse': 1.0, 'ruestung': 0.5,
              'werte': {v: {'leben': hp, 'tempo': 1.35, 'schaden': ulb['schaden'] or REF['schaden'], 'block': ulb['block'] or REF['block'], 'regen_hp_s': 0.0 if v == 'keine' else 1.6} for v, hp in (('keine', 300.0), ('feral', 600.0), ('radiated', 900.0))}})
# Undead Legacy: healthDemo 2000
for a in arten:
    if a['id'] == 'zombieDemolition': a['werte']['keine']['leben'] = 2000.0

def groupw(text):
    toks = re.findall(r'([A-Za-z0-9_]+)(?:\s*,\s*([0-9.]+))?', re.sub(r'\s+', ' ', text or ''))
    return [(n, float(p) if p else 1.0) for n, p in toks]
eg = {g.get('name'): groupw(g.text) for g in ET.parse(f'{cfg}/entitygroups.xml').getroot().iter('entitygroup')}
def split(cn):
    for s, v in SUFFIX.items():
        if cn.endswith(s): return cn[:-len(s)], v
    return cn, 'keine'
def dist(names):
    acc = collections.defaultdict(float); tot = 0.0
    for gn in names:
        g = [(c, p) for c, p in eg.get(gn, []) if c.startswith('zombie') and split(c)[0] not in EXCLUDE]
        s = sum(p for _, p in g)
        for c, p in g: acc[c] += p / s if s else 0; 
        tot += 1 if s else 0
    return {c: p / tot for c, p in acc.items()} if tot else {}
ort = dist(['ZombiesAll', 'ZombiesNight'])
horde = dist([g for g in eg if g.startswith('feralHordeStageGS')])
biom = {b: dist([b]) for b in ('ZombiesSnow', 'ZombiesDesert', 'ZombiesBurntForest', 'ZombiesWasteland')}
ids = {a['id'] for a in arten}
def tab(d):
    t = collections.defaultdict(dict)
    for c, p in d.items():
        b, v = split(c)
        if b in ids and v in next(a for a in arten if a['id'] == b)['werte']: t[b][v] = round(p * 100, 3)   # Prozent
    return t
tort, thorde = tab(ort), tab(horde)
tbiom = {b: tab(d) for b, d in biom.items()}
# Sonderverhalten: Lord 17.12. ohne Wurf-/Spuckattacke (Rancher, PlagueSpitter, Chuck, Frostclaw = Schneezombie); übrige Sonderangriffe noch nicht gebaut
SONDER = {
 'zombieRancher': ('ok', 'Vorbild: spuckt Insektenschwärme. Lord: KEINE Spuck-/Wurfattacke, Art bleibt (Wüste/Horde).'),
 'zombiePlagueSpitter': ('ok', 'Vorbild: Spucker. Lord (Rancher-Linie): KEINE Spuckattacke, Art bleibt.'),
 'zombieChuck': ('ok', 'Vorbild: wirft Felsbrocken. Lord (Schneezombie): KEINE Wurfattacke, Art bleibt (Schnee/Horde).'),
 'zombieFrostclaw': ('ok', 'Schneezombie (Vorbild Frostclaw): KEINE Wurf-/Spuckattacke (Lord), Art bleibt.'),
 'zombieFatCop': ('offen', 'Vorbild: spuckt Säure, explodiert; Sonderangriff noch nicht gebaut.'),
 'zombieScreamer': ('offen', 'Vorbild: ruft eine Horde; noch nicht gebaut.'),
 'zombieDemolition': ('offen', 'Vorbild: sehr hoher Blockschaden, Explosion; noch nicht gebaut.'),
 'zombieMutated': ('offen', 'Vorbild: versprüht Säure; noch nicht gebaut.'),
 'zombieMaleHazmat': ('offen', 'Vorbild: Infektion x10; noch nicht gebaut.'),
 'zombieBurnt': ('offen', 'Vorbild: brennt, Verbrannter Wald; noch nicht gebaut.'),
 'ulmZombieFirefighter': ('offen', 'Undead Legacy: explodiert; noch nicht gebaut.'),
}
arten.sort(key=lambda a: (a['id'] != 'zombieBoe', a['id']))   # Index 0 = Boe (Normal), Spielstände und alte Aufrufe
for a in arten:
    st, note = SONDER.get(a['id'], ('ok', None))
    a['sonder'] = st; a['hinweis'] = note
    a['gewicht_ort'] = tort.get(a['id'], {}); a['gewicht_horde'] = thorde.get(a['id'], {})
    a['biom'] = {b: t[a['id']] for b, t in tbiom.items() if a['id'] in t}
doc = {
 '_info': 'Zombie-Arten aus den Vorbild-Dateien gelesen (7 Days to Die Data/Config entityclasses, items, entitygroups; Undead Legacy Config), erzeugt von tools/zombie_arten_aus_vorbild.py. Zahlen in Vorbild-Einheiten: leben (Normal 200), tempo (MoveSpeedAggro, Normal 1,25), schaden/block (Handwaffe des Zombies, Normal 10/8), ruestung 0..1, regen_hp_s. Gewichte in Prozent der Gruppen (Ort = Tag+Nacht-Gruppe, Horde = Mittel aller Blutmond-Stufengruppen), biom = Gruppen je Biom (noch ohne Anbindung). sonder offen = Sonderangriff noch nicht gebaut, Art spawnt dann nicht. Kein Spinnenzombie (Lord). Rancher/Spitter/Chuck/Frostclaw ohne Wurf-/Spuckattacke (Lord).',
 'massstab_leben': 0.5,
 'massstab_hinweis': 'Spiel-Lebenspunkte = Vorbild-Leben x massstab_leben, damit der Normal-Zombie wie bisher 100 hat (Spieler 100, Waffen-Schaden im 7D-Maßstab). Entscheidung Lord/Spiel-Thread: 1,0 = echte Werte, Trefferzahl pro Zombie verdoppelt sich.',
 'referenz': REF,
 'varianten': [
  {'id': 'keine', 'name': 'ohne Variante', 'wahrnehmung': 1.0, 'tag_wie_nacht': False},
  {'id': 'feral', 'name': 'Feral', 'wahrnehmung': 1.5, 'tag_wie_nacht': True},
  {'id': 'radiated', 'name': 'Radiated', 'wahrnehmung': 1.5, 'tag_wie_nacht': True},
  {'id': 'charged', 'name': 'Charged', 'wahrnehmung': 1.5, 'tag_wie_nacht': True},
  {'id': 'infernal', 'name': 'Infernal', 'wahrnehmung': 1.5, 'tag_wie_nacht': True}],
 'arten': arten}
json.dump(doc, open(out, 'w', encoding='utf-8'), ensure_ascii=False, indent=1)
print(len(arten), 'Arten;', sum(len(a['werte']) for a in arten), 'Art-Varianten')
