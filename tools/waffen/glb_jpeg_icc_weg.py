"""Code-QS 10.12. (P1): Godot 4.7.2 lehnt eingebettete JPEGs mit ICC-Profil (APP2) ab („Couldn't load image“) → Textur fehlt.
Entfernt APP2-Segmente verlustfrei aus allen eingebetteten JPEGs einer glb (Scandaten bit-gleich) und packt den Binärpuffer neu.
Aufruf: python3 glb_jpeg_icc_weg.py a.glb [b.glb ...]  (in place; meldet je Bild entfernte Bytes)"""
import json, struct, sys

def ohne_app2(j):
    assert j[:2] == b'\xff\xd8'
    out = bytearray(j[:2]); i = 2; weg = 0
    while i < len(j):
        assert j[i] == 0xFF, 'JPEG-Marker erwartet'
        m = j[i + 1]
        if m == 0xDA:  # Start of Scan: Rest unverändert (Scandaten)
            out += j[i:]; break
        n = struct.unpack('>H', j[i + 2:i + 4])[0]
        if m == 0xE2: weg += n + 2
        else: out += j[i:i + 2 + n]
        i += 2 + n
    return bytes(out), weg

for p in sys.argv[1:]:
    f = open(p, 'rb').read()
    jl = struct.unpack('<I', f[12:16])[0]; g = json.loads(f[20:20 + jl])
    bo = 20 + jl; bl = struct.unpack('<I', f[bo:bo + 4])[0]; binb = f[bo + 8:bo + 8 + bl]
    jpg = {im['bufferView']: k for k, im in enumerate(g.get('images', [])) if im.get('mimeType') == 'image/jpeg' and 'bufferView' in im}
    neu = bytearray(); gesamt = 0
    for vi, bv in enumerate(g['bufferViews']):
        d = binb[bv.get('byteOffset', 0):bv.get('byteOffset', 0) + bv['byteLength']]
        if vi in jpg:
            d, weg = ohne_app2(d)
            if weg: print(f'{p}: Bild {jpg[vi]} {g["images"][jpg[vi]].get("name")}: APP2 {weg} B entfernt'); gesamt += weg
        while len(neu) % 4: neu += b'\0'
        bv['byteOffset'] = len(neu); bv['byteLength'] = len(d); neu += d
    if not gesamt: print(f'{p}: kein APP2'); continue
    while len(neu) % 4: neu += b'\0'
    g['buffers'][0]['byteLength'] = len(neu)
    js = json.dumps(g, separators=(',', ':')).encode()
    while len(js) % 4: js += b' '
    out = b'glTF' + struct.pack('<II', 2, 12 + 8 + len(js) + 8 + len(neu)) + struct.pack('<I', len(js)) + b'JSON' + js + struct.pack('<I', len(neu)) + b'BIN\0' + bytes(neu)
    open(p, 'wb').write(out)
