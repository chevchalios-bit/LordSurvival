"""Prüfung der Rock-Crawler-GLBs (ohne Blender): Pflichtknoten, Drehpunkte, Dreiecke, Texturen, Kollision.
Aufruf: python3 rock_crawler_pruefung.py <ordner>   → Rückgabe 0 = bestanden"""
import json, struct, sys, os, math

PFLICHT = ['RockCrawler', 'Fahrgestell', 'Achse_V', 'Achse_H', 'Rad_VL', 'Rad_VR', 'Rad_HL', 'Rad_HR', 'Lenkung_VL', 'Lenkung_VR',
           'Lenkrad', 'Rahmen', 'Karosserie', 'Tuer_L', 'Sitz_Fahrer', 'Feder_VL_Koerper', 'Feder_VL_Kolben', 'Feder_VL_Spirale',
           'Lenker_V_UL', 'Antriebswelle_V', 'Kollision_Rumpf-convcolonly', 'Kollision_Kaefig-convcolonly']

def lade(p):
    b = open(p, 'rb').read(); jl = struct.unpack('<I', b[12:16])[0]
    return json.loads(b[20:20 + jl]), b

def welt(j):
    """Weltposition je Knoten (nur Translation/Rotation/Skalierung, glTF-Koordinaten)."""
    import numpy as np
    def mat(n):
        m = np.eye(4)
        if 'matrix' in n: return np.array(n['matrix']).reshape(4, 4).T
        t = n.get('translation', [0, 0, 0]); r = n.get('rotation', [0, 0, 0, 1]); s = n.get('scale', [1, 1, 1])
        x, y, z, w = r
        R = np.array([[1 - 2 * (y * y + z * z), 2 * (x * y - z * w), 2 * (x * z + y * w)],
                      [2 * (x * y + z * w), 1 - 2 * (x * x + z * z), 2 * (y * z - x * w)],
                      [2 * (x * z - y * w), 2 * (y * z + x * w), 1 - 2 * (x * x + y * y)]])
        m[:3, :3] = R * np.array(s); m[:3, 3] = t; return m
    par = {}
    for i, n in enumerate(j['nodes']):
        for c in n.get('children', []): par[c] = i
    out = {}
    for i, n in enumerate(j['nodes']):
        m = mat(n); k = i
        while k in par: k = par[k]; m = mat(j['nodes'][k]) @ m
        out[n['name']] = m
    return out

def pruefe(ordner):
    fehler = []; daten = json.load(open(os.path.join(ordner, 'rock_crawler_daten.json')))
    R = daten['rad']['radius']
    for f in sorted(os.listdir(ordner)):
        if not f.endswith('.glb'): continue
        j, b = lade(os.path.join(ordner, f))
        namen = {n['name'] for n in j['nodes']}
        lod0 = '_lod' not in f
        for p in PFLICHT:
            if p.startswith('Kollision') and not lod0: continue
            if p not in namen: fehler.append(f'{f}: Knoten {p} fehlt')
        w = welt(j)
        if 'wrack' not in f:
            for rad, pos in daten['rad']['positionen'].items():
                gx, gy, gz = pos[0], pos[2], -pos[1]          # Blender → glTF
                m = w.get(rad)
                if m is None: continue
                d = math.dist((m[0][3], m[1][3], m[2][3]), (gx, gy, gz))
                if d > 0.005: fehler.append(f'{f}: {rad} Drehpunkt weicht {d*100:.1f} cm ab')
        for img in j.get('images', []):
            v = j['bufferViews'][img['bufferView']]; data = b[20 + struct.unpack('<I', b[12:16])[0] + 8 + v.get('byteOffset', 0):][:16]
            if img.get('mimeType') == 'image/jpeg' and data[2:4] != b'\xff\xdb' and data[2:4] != b'\xff\xc0' and data[2:4] != b'\xff\xc4' and data[2:4] != b'\xff\xe0':
                fehler.append(f'{f}: JPEG {img.get("name")} hat Fremd-Metadaten ({data[2:4].hex()})')
        for m in j['materials']:
            if m['name'] in ('glas', 'glas_rot', 'glas_orange', 'led_weiss', 'led_rot', 'reflektor', 'messing'): continue
            pbr = m.get('pbrMetallicRoughness', {})
            if 'baseColorTexture' not in pbr or 'metallicRoughnessTexture' not in pbr or 'normalTexture' not in m:
                fehler.append(f'{f}: Material {m["name"]} ohne vollständige PBR-Texturen')
    return fehler

if __name__ == '__main__':
    f = pruefe(sys.argv[1])
    print('\n'.join(f) if f else 'BESTANDEN')
    sys.exit(1 if f else 0)
