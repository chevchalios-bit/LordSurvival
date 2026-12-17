"""Prüft die privat umgewandelte Olds-442-Datei (ROT): Teile getrennt, Räder an den richtigen Stellen, Maße plausibel, Lizenzvermerk vorhanden."""
import json, os, struct, sys, unittest
ROOT = os.path.abspath(os.path.join(os.path.dirname(__file__), '..', '..'))
GLB = os.path.join(ROOT, 'game/assets/fahrzeuge/olds442/olds442.glb')

def laden():
    d = open(GLB, 'rb').read(); jl = struct.unpack('<I', d[12:16])[0]
    return json.loads(d[20:20 + jl])

class Olds442(unittest.TestCase):
    def test_teile_getrennt(self):
        namen = {n['name'] for n in laden()['nodes']}
        for t in ('Karosserie', 'Haube', 'Kofferraumdeckel', 'Tuer_VL', 'Tuer_VR', 'Stossfaenger_V', 'Stossfaenger_H', 'Scheibe_Front', 'Scheibe_Heck', 'Sitz_V', 'Sitz_H',
                  'Rad_VL', 'Rad_VR', 'Rad_HL', 'Rad_HR'):
            self.assertIn(t, namen)

    def test_masse_und_raeder(self):
        j = laden(); n = {x['name']: x for x in j['nodes']}
        a = j['accessors'][j['meshes'][n['Karosserie']['mesh']]['primitives'][0]['attributes']['POSITION']]
        laenge = a['max'][2] - a['min'][2]; breite = a['max'][0] - a['min'][0]
        self.assertTrue(4.6 < laenge < 5.2, laenge); self.assertTrue(1.7 < breite < 2.1, breite)   # Cutlass real ca. 5,0 x 1,9 m
        radstand = n['Rad_HL']['translation'][2] - n['Rad_VL']['translation'][2]
        self.assertAlmostEqual(radstand, 2.8667, places=3)
        self.assertLess(n['Rad_VL']['translation'][0], 0)       # links = -X
        self.assertGreater(n['Rad_VR']['translation'][0], 0)
        boden = n['Olds442']['translation'][1] + n['Rad_VL']['translation'][1] - 0.33
        self.assertAlmostEqual(boden, 0.0, places=3)            # Reifen berühren y=0

    def test_dreiecke_klein(self):
        j = laden(); tri = 0
        for m in j['meshes']:
            for p in m['primitives']: tri += j['accessors'][p['indices']]['count'] // 3
        self.assertTrue(3000 < tri < 6000, tri)

    def test_lizenz_rot_vermerkt(self):
        t = open(os.path.join(ROOT, 'docs/LIZENZEN.md'), encoding='utf8').read()
        self.assertIn('olds442', t); self.assertIn('ROT', t)
        self.assertTrue(os.path.exists(os.path.join(ROOT, 'game/assets/fahrzeuge/olds442/LIZENZ_ROT.txt')))

if __name__ == '__main__': unittest.main()
