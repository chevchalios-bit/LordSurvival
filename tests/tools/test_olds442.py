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
                  'Rad_VL', 'Rad_VR', 'Rad_HL', 'Rad_HR', 'Lenkrad', 'Griff_L', 'Griff_R'):
            self.assertIn(t, namen)

    def test_masse_und_raeder(self):
        j = laden(); n = {x['name']: x for x in j['nodes']}
        mn = [9, 9, 9]; mx = [-9, -9, -9]
        for x in j['nodes']:
            if 'mesh' in x and not x['name'].startswith(('Rad','Reifen')):
                a = j['accessors'][j['meshes'][x['mesh']]['primitives'][0]['attributes']['POSITION']]
                for i in range(3): mn[i] = min(mn[i], a['min'][i]); mx[i] = max(mx[i], a['max'][i])
        laenge, breite, hoehe = mx[2] - mn[2], mx[0] - mn[0], mx[1] - mn[1]
        self.assertTrue(4.8 < laenge < 5.2, laenge); self.assertTrue(1.8 < breite < 2.0, breite); self.assertTrue(1.28 < hoehe < 1.42, hoehe)   # Cutlass real 5,1 x 1,92 x 1,34
        self.assertGreater(mn[1], -0.06)                          # Karosserie nicht im Boden
        radstand = n['Rad_HL']['translation'][2] - n['Rad_VL']['translation'][2]
        self.assertTrue(2.7 < radstand < 3.0, radstand)           # real 2,84
        self.assertLess(n['Rad_VL']['translation'][0], 0)         # links = -X
        self.assertGreater(n['Rad_VR']['translation'][0], 0)
        for r in ('Rad_VL', 'Rad_VR', 'Rad_HL', 'Rad_HR'): self.assertAlmostEqual(n[r]['translation'][1], 0.36, places=3)   # Reifen berühren y=0

    def test_fahrersitz(self):
        n = {x['name']: x for x in laden()['nodes']}
        h, a = n['Sitz']['translation'], n['Fahrersitz_Auge']['translation']
        self.assertLess(h[0], 0)                                  # Fahrer links (-X)
        self.assertTrue(0.30 < h[1] < 0.50, h)                    # Sitzhöhe ü. Boden (real 0,35-0,45)
        self.assertTrue(1.05 < a[1] < 1.22, a)                    # Augenhöhe sitzend, Kopf bleibt unter dem Dach (1,34 m außen)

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
