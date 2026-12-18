"""Texturen der Waldboden-Scans aus <aus>/_roh/ (von waldboden_scans_blender.py) ins Spielformat:
<name>_albedo.webp 2048, _normal.webp 1024 (OpenGL), _orm.webp 1024 (R AO, G Rauheit, B Metall) + .import (BC7/BC5, Mips); _roh danach löschen.
Aufruf: python3 -I waldboden_scans_texturen.py <aus>"""
import os, sys, shutil
from PIL import Image
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from jungfichten_umwandeln import speichern

aus = sys.argv[1]; roh = os.path.join(aus, '_roh')
for f in sorted(os.listdir(roh)):
    name, art = f.rsplit('_', 1)
    img = Image.open(os.path.join(roh, f)).convert('RGB')
    speichern(img, os.path.join(aus, f'{name}_{art}.webp'), 2048 if art == 'albedo' else 1024, normal=art == 'normal', verlustfrei=art == 'orm')
    print(name, art)
shutil.rmtree(roh)
