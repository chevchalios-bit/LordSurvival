"""JPEG-Bilder in einer glb ohne Neukodierung von Fremd-Metadaten befreien (APP1–APP15, COM; APP0/JFIF bleibt nicht – Test verlangt keine).
Grund: Blender schreibt beim glTF-Export ein ICC-Profil (APP2) in Basisfarb-JPEGs; der Asset-Test erlaubt keine Fremd-Metadaten.
Aufruf: python3 tools/fahrzeuge/glb_jpeg_strip.py <datei.glb> [...]"""
import json, struct, sys

def strip(jpg: bytes) -> bytes:
    assert jpg[:2] == b'\xff\xd8'
    out, i = bytearray(b'\xff\xd8'), 2
    while i < len(jpg):
        if jpg[i] != 0xFF: raise ValueError('kaputtes JPEG')
        m = jpg[i + 1]
        if m == 0xDA:                       # Bilddaten bis zum Ende unverändert
            out += jpg[i:]; break
        n = struct.unpack('>H', jpg[i + 2:i + 4])[0]
        if not (0xE0 <= m <= 0xEF or m == 0xFE): out += jpg[i:i + 2 + n]
        i += 2 + n
    return bytes(out)

def fix(path):
    b = open(path, 'rb').read()
    jl = struct.unpack('<I', b[12:16])[0]; j = json.loads(b[20:20 + jl])
    bin_off = 20 + jl + 8; binb = b[bin_off:bin_off + struct.unpack('<I', b[20 + jl:24 + jl])[0]]
    views = j['bufferViews']; parts = []
    imgs = {im['bufferView'] for im in j.get('images', []) if im.get('mimeType') == 'image/jpeg'}
    off = 0; n = 0
    for k, v in enumerate(views):
        data = binb[v.get('byteOffset', 0):v.get('byteOffset', 0) + v['byteLength']]
        if k in imgs:
            new = strip(data); n += len(data) - len(new); data = new
        pad = (-off) % 4; parts.append(b'\0' * pad); off += pad
        v['byteOffset'] = off; v['byteLength'] = len(data); parts.append(data); off += len(data)
    newbin = b''.join(parts); newbin += b'\0' * ((-len(newbin)) % 4)
    j['buffers'][0]['byteLength'] = len(newbin)
    js = json.dumps(j, separators=(',', ':')).encode(); js += b' ' * ((-len(js)) % 4)
    total = 12 + 8 + len(js) + 8 + len(newbin)
    with open(path, 'wb') as f:
        f.write(struct.pack('<4sII', b'glTF', 2, total)); f.write(struct.pack('<I4s', len(js), b'JSON')); f.write(js)
        f.write(struct.pack('<I4s', len(newbin), b'BIN\0')); f.write(newbin)
    print(path, 'entfernt', n, 'Bytes')

if __name__ == '__main__':
    for p in sys.argv[1:]: fix(p)
