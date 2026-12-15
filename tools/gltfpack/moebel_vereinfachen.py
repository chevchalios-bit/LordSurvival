#!/usr/bin/env python3
"""Möbel-GLBs mit gltfpack/meshoptimizer (MIT) vereinfachen, ohne die Texturverweise zu ändern (Master v19 10e, Lord 15.12.).

Weg: gltfpack schreibt .gltf + .bin (Bildverweise bleiben Dateinamen), dieses Skript packt daraus wieder eine .glb mit
denselben externen Bild-URIs (LP-20: Texturen liegen als eigene Dateien mit committeten .import, BC7/BC5).
Keine Quantisierung (-noq) und keine Kompression, weil Godot dafür Erweiterungen bräuchte; nur Dreiecke und Netz-Reihenfolge.

Aufruf: moebel_vereinfachen.py <gltfpack> <ein.glb> <aus.glb> [Ziel 0.5] [Fehler 0.002]
"""
import json, os, shutil, struct, subprocess, sys, tempfile


def lese_glb(pfad):
    b = open(pfad, 'rb').read()
    l = struct.unpack('<I', b[12:16])[0]
    return json.loads(b[20:20 + l])


def dreiecke(j):
    return sum(j['accessors'][p['indices']]['count'] // 3 for m in j.get('meshes', []) for p in m['primitives'] if 'indices' in p)


def packe_glb(gltf_pfad, aus):
    j = json.load(open(gltf_pfad))
    d = os.path.dirname(gltf_pfad)
    binteil = b''
    if j.get('buffers'):
        assert len(j['buffers']) == 1, 'gltfpack schreibt genau einen Puffer'
        binteil = open(os.path.join(d, j['buffers'][0]['uri']), 'rb').read()
        j['buffers'][0] = {'byteLength': len(binteil)}
    js = json.dumps(j, separators=(',', ':')).encode()
    js += b' ' * (-len(js) % 4)
    binteil += b'\0' * (-len(binteil) % 4)
    teile = struct.pack('<I4s', len(js), b'JSON') + js
    if binteil:
        teile += struct.pack('<I4s', len(binteil), b'BIN\0') + binteil
    with open(aus, 'wb') as f:
        f.write(struct.pack('<4sII', b'glTF', 2, 12 + len(teile)) + teile)


def vereinfachen(gltfpack, ein, aus, ziel=0.5, fehler=0.002):
    vor = lese_glb(ein)
    with tempfile.TemporaryDirectory() as t:
        g = os.path.join(t, 'm.gltf')
        subprocess.run([gltfpack, '-i', ein, '-o', g, '-noq', '-kn', '-km', '-ke', '-si', str(ziel), '-se', str(fehler)],
                       check=True, capture_output=True)
        nach = json.load(open(g))
        # Bildverweise müssen exakt die alten bleiben (gleiche Dateien, gleiche .import)
        assert [i.get('uri') for i in nach.get('images', [])] == [i.get('uri') for i in vor.get('images', [])], 'Bildverweise geändert'
        packe_glb(g, aus)
    return dreiecke(vor), dreiecke(lese_glb(aus))


if __name__ == '__main__':
    gp, ein, aus = sys.argv[1:4]
    ziel = float(sys.argv[4]) if len(sys.argv) > 4 else 0.5
    fehler = float(sys.argv[5]) if len(sys.argv) > 5 else 0.002
    a, b = vereinfachen(gp, ein, aus, ziel, fehler)
    print(f'{os.path.basename(ein)}: {a} -> {b} Dreiecke ({b / max(a, 1):.0%})')
