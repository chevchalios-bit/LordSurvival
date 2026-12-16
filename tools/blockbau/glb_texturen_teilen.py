#!/usr/bin/env python3
"""Eingebettete Bilder aus GLB-Dateien in einen gemeinsamen Ordner auslagern (gleicher Inhalt = eine Datei).

Aufruf:  python -I tools/blockbau/glb_texturen_teilen.py <ordner> "<muster>" <texturordner relativ zum ordner>
Beispiel: ... game/assets/neue_bloecke "ls_block_wandset_*.glb" wandset_tex
Netze, Materialien und Animationen bleiben unveraendert; nur die Bilder wechseln von bufferView auf uri.
"""
import glob, hashlib, json, os, struct, sys


def teilen(pfad, texordner):
    b = open(pfad, 'rb').read()
    jl = struct.unpack('<I', b[12:16])[0]
    j = json.loads(b[20:20 + jl])
    binb = b[20 + jl + 8:]
    views = j.get('bufferViews', [])
    weg = set()
    for im in j.get('images', []):
        if 'bufferView' not in im:
            continue
        i = im.pop('bufferView')
        v = views[i]
        daten = binb[v.get('byteOffset', 0):v.get('byteOffset', 0) + v['byteLength']]
        endung = {'image/png': 'png', 'image/webp': 'webp'}.get(im.pop('mimeType', ''), 'jpg')
        name = 't_%s.%s' % (hashlib.md5(daten).hexdigest()[:12], endung)
        ziel = os.path.join(os.path.dirname(pfad), texordner, name)
        if not os.path.exists(ziel):
            open(ziel, 'wb').write(daten)
        im['uri'] = texordner + '/' + name
        weg.add(i)
    if not weg:
        return 0
    # Binaerteil ohne die ausgelagerten Bilder neu packen und alle bufferView-Verweise umnummerieren
    neu, neu_views, nummer = bytearray(), [], {}
    for i, v in enumerate(views):
        if i in weg:
            continue
        neu += b'\0' * (-len(neu) % 4)
        start = v.get('byteOffset', 0)
        nummer[i] = len(neu_views)
        neu_views.append(dict(v, byteOffset=len(neu)))
        neu += binb[start:start + v['byteLength']]

    def umnummern(o):
        if isinstance(o, dict):
            for k, w in o.items():
                if k == 'bufferView':
                    o[k] = nummer[w]
                else:
                    umnummern(w)
        elif isinstance(o, list):
            for w in o:
                umnummern(w)

    j['bufferViews'] = []
    umnummern(j)
    j['bufferViews'] = neu_views
    neu += b'\0' * (-len(neu) % 4)
    j['buffers'][0]['byteLength'] = len(neu)
    js = json.dumps(j, separators=(',', ':')).encode()
    js += b' ' * (-len(js) % 4)
    out = struct.pack('<III', 0x46546C67, 2, 12 + 8 + len(js) + 8 + len(neu))
    out += struct.pack('<II', len(js), 0x4E4F534A) + js + struct.pack('<II', len(neu), 0x004E4942) + bytes(neu)
    open(pfad, 'wb').write(out)
    return len(weg)


if __name__ == '__main__':
    ordner, muster, tex = sys.argv[1:4]
    os.makedirs(os.path.join(ordner, tex), exist_ok=True)
    dateien = glob.glob(os.path.join(ordner, muster))
    n = sum(teilen(f, tex) for f in dateien)
    t = os.listdir(os.path.join(ordner, tex))
    print('%d GLB, %d Bildverweise ausgelagert, %d Texturdateien' % (len(dateien), n, len([x for x in t if not x.endswith('.import')])))
