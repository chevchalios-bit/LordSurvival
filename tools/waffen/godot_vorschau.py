"""Vorschaubilder einer Waffe aus der Spiel-Vorschau-Szene des TA (docs/VORSCHAU.md, Lords Regel 6.12. 17:57).
Aufruf: python3 -I godot_vorschau.py <key> [--nur hand,boden,lod1,lod2]
Bilder (1600x900, Spiel-Licht/-Himmel/-Post, Forward+ ueber lavapipe):
  ich_ruhe, ich_anschlag (Waffe in Augenhoehe, Standardausstattung)
  boden_lod0_nah/_mittel/_fern, boden_lod1_*, boden_lod2_* (Waffe liegt auf der linken Seite im Gras)
  anbau_NN_<Teil>_gesamt und _nah (jedes Anbauteil einzeln montiert, Standardteil desselben Steckplatzes ausgebaut)
Ablage: Projektdateien lordsurvival/assets/waffen/<key>/vorschau/ (PNG). Werkzeug: game/src/Render/WaffenVorschau.cs."""
import sys, os, json, struct, subprocess, shutil, numpy as np

REPO = '/home/user/lordsurvival'; GAME = REPO + '/game'
key = sys.argv[1]; nur = sys.argv[sys.argv.index('--nur') + 1].split(',') if '--nur' in sys.argv else ['hand', 'boden', 'lod1', 'lod2']
WDIR = f'{GAME}/assets/waffen/{key}'; ABLAGE = f'/mnt/project-files/lordsurvival/assets/waffen/{key}/vorschau/'
_kf = os.path.join(os.path.dirname(os.path.abspath(__file__)), 'konfig', key + '.json')
_KF = json.load(open(_kf)) if os.path.exists(_kf) else {}
_KONF = _KF
ZUSATZ = _KF.get('vorschau_zusatz_eltern', {})
GLF = _KF.get('gegenlicht_faktor', 0.6)   # Abstand Gegenlicht = GLF x Laenge (Konfig, wenn die Waffe angeschnitten ist)
# 'auge_abstand' (m, nach Skala): Augenabstand hinter der Kimme, z. B. Unterhebel-/Repetierbuechsen mit Kimme vorn auf dem Lauf
AUGE_ABSTAND = _KF.get('auge_abstand')
# 'anschlag_drehen' {Knoten:[x,y,z] Grad}: nur Anschlag-/Visierbild, z. B. Hahn gespannt (Bild-QS 7.12., Ruhelage bleibt in Rast)
SPANN = ['--knoten-drehen', ';'.join(f'{n}:{",".join(str(v) for v in w)}' for n, w in _KF['anschlag_drehen'].items())] if _KF.get('anschlag_drehen') else []

def glb_json(p):
    b = open(p, 'rb').read(); n = struct.unpack('<I', b[12:16])[0]; return json.loads(b[20:20 + n])
j = glb_json(f'{WDIR}/{key}.glb'); N = j['nodes']
eltern = {c: i for i, nd in enumerate(N) for c in nd.get('children', [])}
def welt(i):
    t = np.zeros(3)
    while i is not None:
        t += np.array(N[i].get('translation', [0, 0, 0])); i = eltern.get(i)
    return t
def ex(i): return N[i].get('extras', {})
def box(i):
    acc = j['accessors']; lo, hi = [], []
    for pr in j['meshes'][N[i]['mesh']]['primitives']:
        a = acc[pr['attributes']['POSITION']]; lo.append(a['min']); hi.append(a['max'])
    w = welt(i); return np.min(lo, 0) + w, np.max(hi, 0) + w
def sichtbar_std(i):
    k = i
    while k is not None:
        if 'steckplatz' in ex(k) and not ex(k).get('standard'): return False
        k = eltern.get(k)
    return True
mesh_knoten = [i for i, nd in enumerate(N) if 'mesh' in nd]
std = [i for i in mesh_knoten if sichtbar_std(i)]
lo = np.min([box(i)[0] for i in std], 0); hi = np.max([box(i)[1] for i in std], 0)
mk = {nd['name']: welt(i) for i, nd in enumerate(N) if nd.get('extras', {}).get('marker')}
anbau = [N[i]['name'] for i in mesh_knoten if 'steckplatz' in ex(i) and not ex(i).get('standard') and not ex(i).get('gesperrt')]
gesperrt = [N[i]['name'] for i in mesh_knoten if ex(i).get('gesperrt')]
L = float((hi - lo).max())

def F(v): return ','.join(f'{x:.4f}' for x in v)
def boden(p): p = np.asarray(p, float); return np.array([-p[1], p[0], p[2]]) + np.array([0, -lo[0] + 0.004, 0])
def lauf(name, extra, kams, schuesse=None, inhalt=None, eigene=True):
    out = f'/tmp/gv_{key}/{name}'; shutil.rmtree(out, ignore_errors=True)
    cmd = ['xvfb-run', '-a', '-s', '-screen 0 1600x900x24', 'godot', '--rendering-driver', 'vulkan', '--path', GAME,
           'res://assets/materials/spiel_vorschau.tscn', '--', '--klasse', 'LordSurvival.Render.WaffenVorschau',
           '--waffe', inhalt or f'res://assets/waffen/{key}/{key}.glb'] + (['--nur-eigene'] if eigene else []) + ['--name', name, '--aus', out] + extra
    for n, pos, ziel in kams:
        if pos is not None: cmd += ['--kamera', f'{n}:{F(pos)}:{F(ziel)}']
    if schuesse:
        sf = f'/tmp/gv_{key}_{name}_schuesse.json'; json.dump({F(p): a for p, a in schuesse}, open(sf, 'w')); cmd += ['--schuesse', sf]
    env = dict(os.environ, VK_ICD_FILENAMES='/opt/lavapipe/lvp_icd.json')
    r = subprocess.run(cmd, env=env, capture_output=True, text=True, timeout=3000)
    open(f'/tmp/gv_{key}_{name}.log', 'w').write(r.stdout + r.stderr)
    os.makedirs(ABLAGE, exist_ok=True); n_ok = 0
    for n, _, _ in kams:
        f = f'{out}/{name}_{n}.png'
        if os.path.exists(f): shutil.copy(f, ABLAGE + f'{n}.png'); n_ok += 1
    print(f'{key} {name}: {n_ok}/{len(kams)} Bilder', flush=True)
    return n_ok

# alte Studio-Bilder (Blender) entfernen: die QS nimmt nur Spielbilder
if os.path.isdir(ABLAGE):
    for f in os.listdir(ABLAGE):
        if f.endswith('.jpg') or (f.endswith('.png') and 'hand' in nur and 'boden' in nur and 'lod1' in nur): os.remove(ABLAGE + f)

def zusatz(K, C, auge, d, pistole):
    """Bild-QS 6.12. 23:12 (P2): Kimme/Korn als echtes Nahbild (eigene Kamera am Auge, enge Brennweite) und
    bei Pistolen zusaetzlich Gegenlicht von der Seite (Waffe um 90 Grad gedreht, Sonne dahinter)."""
    lauf('visier', ['--lage', 'hand', '--fov', '7' if pistole else '10'] + SPANN, [('kimme_korn_nah', auge + H, auge + H + d * 20)])
    if False:   # ersetzt durch gegenlicht_voll (quer, Ober-QS 7.12.)
        _alt = os.path.exists(ABLAGE + 'gegenlicht.png')
        if _alt: shutil.copy(ABLAGE + 'gegenlicht.png', '/tmp/_gl_sicher.png')
        if lauf('pflicht_gls', ['--lage', 'hand', '--drehung', '90', '--nah', f'{max(L * 0.9, 0.3):.3f}'], [('gegenlicht', None, None)], eigene=False):
            os.replace(ABLAGE + 'gegenlicht.png', ABLAGE + 'gegenlicht_seite.png')
        if _alt: shutil.move('/tmp/_gl_sicher.png', ABLAGE + 'gegenlicht.png')

def _breite(f):
    from PIL import Image
    a = np.asarray(Image.open(f).convert('RGB')).astype(int); m = a.max(2) < 75
    c = np.where(m.sum(0) > 2)[0]
    return (c[-1] - c[0]) / a.shape[1] if len(c) else 0.0

def gegenlicht_voll():
    """Ober-QS 7.12.: Gegenlicht quer, Waffe fuellt >= 0,6 der Bildbreite (Ziel 0,72; Kamera in SpielVorschau --gegenlicht-quer,
    FOV 35). Abstand je Waffe automatisch aus der Huelle, Konfig gegenlicht_abstand ueberschreibt. Ansicht von hinten: gegenlicht_hinten."""
    ex_ = ['--lage', 'hand', '--gegenlicht-quer', '--fov', '35', '--nah', f'{max(L * GLF, 0.3):.3f}']
    if _KF.get('gegenlicht_abstand'): ex_ += ['--gegenlicht-abstand', str(_KF['gegenlicht_abstand'])]
    if lauf('pflicht_gl', ex_, [('gegenlicht', None, None), ('gegenlicht_hinten', None, None)], eigene=False):
        w = _breite(ABLAGE + 'gegenlicht.png'); z = [l for l in open(f'/tmp/gv_{key}_pflicht_gl.log') if 'gegenlicht-quer' in l]
        print(f'{key} gegenlicht: Breite {w:.2f}', flush=True)
        open(ABLAGE + 'gegenlicht_abstand.txt', 'w').write((z[0].strip() if z else '') + f'\nWaffe fuellt {w:.2f} der Bildbreite (Ober-QS: >= 0,6)\n')

H = np.array([0, 1.5, 0])
if 'hand' in nur or nur == ['visier']:
    K, C = mk.get('Visier_Kimme', np.array([0, hi[1], hi[2] * 0.5])), mk.get('Visier_Korn', np.array([0, hi[1], lo[2]]))
    # Bild-QS 6.12. 19:36: Auge genau auf der Linie Kimme-Korn (kein Versatz nach oben), Pistole mit gestrecktem Arm weiter weg
    pistole = L < 0.33   # Kurzwaffen ohne Schaft (Revolver 0,27, Malorian 0,30); MP9/MP9N (0,40) haben einen Schaft
    d = (C - K) / np.linalg.norm(C - K); auge = K - d * (AUGE_ABSTAND or (0.30 if pistole else 0.10))
    # Ruhelage wie Ich-Sicht: Waffe unten rechts, Muendung nach vorn (Kamera links oberhalb und hinter der Waffe, Blick geradeaus leicht abwaerts)
    ruhe = K + (np.array([-0.11, 0.13, 0.42]) if pistole else np.array([-0.13, 0.12, 0.22 + 0.2 * min(L, 1.2)]))
    mitte_h = (lo + hi) / 2; r_ = max(L * 0.75, 0.3)
    kams = [('ich_ruhe', ruhe + H, ruhe + H + np.array([0.0, -0.10, -1.0])), ('ich_anschlag', auge + H, auge + H + d * 20),
            # Pflichtpunkt Durchsicht (Ober-QS 19:33): Gegenlicht/Seiten, Untensicht (Abzugsbuegel, Magazinschacht, Auswurf)
            ('durchsicht_links', mitte_h + H + np.array([-r_, 0.02, 0.0]), mitte_h + H), ('durchsicht_rechts', mitte_h + H + np.array([r_, 0.02, 0.0]), mitte_h + H),
            ('durchsicht_unten', mitte_h + H + np.array([0.08 * r_, -0.62 * r_, 0.12 * r_]), mitte_h + H)]
    if nur == ['visier']: kams = []   # nur Zusatzbilder (Aufruf: godot_vorschau.py <key> --nur visier)
    if kams and SPANN:
        lauf('anschlag', ['--lage', 'hand'] + SPANN, [k_ for k_ in kams if k_[0] == 'ich_anschlag']); kams_h = [k_ for k_ in kams if k_[0] != 'ich_anschlag']
    else: kams_h = kams
    if kams_h: lauf('hand', ['--lage', 'hand'], kams_h)
    # Pflichtansichten der TA-Szene (Ober-QS 6.12. 19:50, docs/VORSCHAU.md): gegenlicht (Rueckseite, Sonne dahinter, leicht von unten) und seite.
    # SpielVorschau legt sie selbst an (ohne --nur-eigene), nah/mittel/fern dieses Laufs werden nicht abgelegt.
    # Bild-QS 19:10: bildfuellend -> Abstand aus der Waffenlaenge vorgeben (die Szenen-Huelle zaehlt verborgene Anbauteile mit)
    # Massstabsbild (Pruefliste M): gleiche Kamera wie „seite“, dazu Stab 1 m/20 cm (Kurzwaffe 20 cm/2 cm); vor dem Pflichtlauf, sonst ueberschreibt er seite.png
    # Ober-QS 21:11: Stab genau in der Waffenebene -> reine Seitenansicht (Kamera senkrecht zur Laufachse, von +x), Stab und Waffe gleich weit weg
    _ab = max(L * 0.5, 0.15); _m = mitte_h + H + np.array([0, -0.06 * L, 0])
    if kams and lauf('massstab', ['--lage', 'hand', '--massstab'], [('seite', _m + np.array([_ab, 0, 0]), _m)]):
        os.replace(ABLAGE + 'seite.png', ABLAGE + 'seite_massstab.png')
    zusatz(K, C, auge, d, pistole)
    if not kams: sys.exit(0)
    # Gegenlicht weiter weg (Helfer 22:04: Lauf ragte bei Langwaffen oben aus dem Bild), Seite bildfuellend; zwei Laeufe, je eine Ansicht uebernommen
    gegenlicht_voll()
    lauf('pflicht', ['--lage', 'hand', '--nah', f'{max(L * 0.42, 0.26):.3f}'], [('seite', None, None)], eigene=False)

if nur == ['gegenlicht']:   # nur das Gegenlichtbild neu (Aufruf: godot_vorschau.py <key> --nur gegenlicht)
    gegenlicht_voll()

if nur == ['massstab']:   # nur das Massstabsbild neu (Aufruf: godot_vorschau.py <key> --nur massstab)
    mitte_h = (lo + hi) / 2; _ab = max(L * 0.5, 0.15); _m = mitte_h + H + np.array([0, -0.06 * L, 0])
    _alt = os.path.exists(ABLAGE + 'seite.png')
    if _alt: shutil.copy(ABLAGE + 'seite.png', '/tmp/_seite_sicher.png')   # lauf() legt das Bild als seite.png ab
    if lauf('massstab', ['--lage', 'hand', '--massstab'], [('seite', _m + np.array([_ab, 0, 0]), _m)]):
        os.replace(ABLAGE + 'seite.png', ABLAGE + 'seite_massstab.png')
    if _alt: shutil.move('/tmp/_seite_sicher.png', ABLAGE + 'seite.png')

oben = np.array([0.22, 1.0, 0.18]); oben /= np.linalg.norm(oben)
seite = np.array([1.0, 0.0, 0.35]); seite /= np.linalg.norm(seite)
bl, bh = boden(lo), boden(hi); mitte = (np.minimum(bl, bh) + np.maximum(bl, bh)) / 2
frei = ['--lage', 'boden', '--gras_frei', f'{L * 0.6 + 0.4:.2f}']
def drei(prefix, inhalt=None):
    return [(f'{prefix}_nah', mitte + oben * max(L * 0.62, 0.3), mitte),
            (f'{prefix}_mittel', mitte + seite * 3.5 + np.array([0, 1.66, 0]), mitte),
            (f'{prefix}_fern', mitte + seite * 12 + np.array([0, 1.66, 0]), mitte)]
if 'boden' in nur:
    kams = drei('boden_lod0'); schuesse = [(k[1], '') for k in kams]
    for n_, a in enumerate(anbau, 1):
        teile = [a] + ZUSATZ.get(a, [])
        i = next(k for k in mesh_knoten if N[k]['name'] == a)
        pl, ph = box(i)
        if (ph - pl).max() > 0.5 * L:   # grosses Teil (z. B. Lauf/Verschluss): Nahbild auf das vordere Ende, wo es sich unterscheidet
            ph = ph.copy(); ph[2] = min(ph[2], pl[2] + 0.10)
        pb = (np.minimum(boden(pl), boden(ph)) + np.maximum(boden(pl), boden(ph))) / 2
        s = float((ph - pl).max())
        g = mitte + oben * max(L * 0.62, 0.3) + np.array([0.006 * n_, 0, 0])   # kleiner Versatz: je Schuss eindeutige Kamera
        nah = pb + oben * max(s * 1.5, 0.22)
        kams += [(f'anbau_{n_:02d}_{a}_gesamt', g, mitte), (f'anbau_{n_:02d}_{a}_nah', nah, pb)]
        schuesse += [(g, '+'.join(teile)), (nah, '+'.join(teile))]
    lauf('boden', frei, kams, schuesse)
    open(ABLAGE + 'anbau_liste.txt', 'w').write('\n'.join(f'{n_:02d} {a} (Steckplatz {ex(next(k for k in mesh_knoten if N[k]["name"] == a))["steckplatz"]})' + (f' mit {", ".join(ZUSATZ[a])}' if a in ZUSATZ else '') for n_, a in enumerate(anbau, 1)) + '\n' + ''.join(f'-- {g} (QS gesperrt, Ersatz noetig; bleibt im Modell)\n' for g in gesperrt))
for st, datei in (('lod1', f'{key}_boden.glb'), ('lod2', f'{key}_boden_lod2.glb')):
    if st in nur and os.path.exists(f'{WDIR}/{datei}'):
        lauf(st, frei, drei(f'boden_{st}'), inhalt=f'res://assets/waffen/{key}/{datei}')
