"""Abnahmetafeln aus den Spielbildern (godot_vorschau.sh): je Clip Zeilen = Phasen, Spalten = Ansichten, mit Messwerten.
python3 tafel_godot.py <bilderordner> <griff_test.json> <phasen.txt> <ausgabeordner>"""
import sys, os, json
from PIL import Image, ImageDraw, ImageFont
B, GT, PH, OUT = sys.argv[1:5]
os.makedirs(OUT, exist_ok=True)
gt = json.load(open(GT))['clips']
ANS = [('ich', ''), ('rechts', '_kopf'), ('links', '_kopf'), ('unten', '_kopf'), ('oben', '_kopf'), ('profil_rechts', '_kopf'), ('gegenlicht', '_kopf'), ('seite', '_kopf')]
NAMEN = {'ich': 'Ich-Sicht (Waffen-FOV 55°)', 'rechts': 'rechte Hand außen', 'links': 'linke Hand', 'unten': 'von unten', 'oben': 'von oben', 'profil_rechts': 'Profil mit Kopf', 'gegenlicht': 'Gegenlicht (Durchsicht)', 'seite': 'Seite (TA-Pflicht)'}
try:
    F = ImageFont.truetype('/usr/share/fonts/truetype/dejavu/DejaVuSans.ttf', 22); FK = ImageFont.truetype('/usr/share/fonts/truetype/dejavu/DejaVuSans.ttf', 18)
except OSError:
    F = FK = ImageFont.load_default()
W, H = 533, 300
for teil in open(PH).read().strip().split(';'):
    clip, frames = teil.split(':'); fr = frames.split(',')
    kurz = clip.split('_', 2)[2]; m = gt.get(kurz, {})
    t = Image.new('RGB', (W * len(ANS), 70 + len(fr) * (H + 30)), (30, 30, 32)); d = ImageDraw.Draw(t)
    kopf = (f'{clip}  |  Zeigefinger–Abzug max {m.get("zeigefinger_abzug_max_mm")} mm  |  Eindringen max {m.get("eindringen_max_mm")} mm '
            f'({m.get("bilder_mit_eindringen")} Bilder über 0,5 mm)  |  Handgelenk max r {m.get("handgelenk_max_grad", {}).get("r")}° / l {m.get("handgelenk_max_grad", {}).get("l")}°')
    d.text((12, 20), kopf, fill=(235, 235, 235), font=F)
    for r, f in enumerate(fr):
        y = 70 + r * (H + 30)
        d.text((12, y + 4), f'Bild {int(f)} (60 fps, {int(f) / 60:.2f} s)', fill=(200, 200, 200), font=FK)
        for c, (v, suf) in enumerate(ANS):
            n = f'{clip}_{int(f):03d}{suf}'
            p = os.path.join(B, n, f'{n}_{v}.png')
            if os.path.exists(p):
                t.paste(Image.open(p).convert('RGB').resize((W - 6, H)), (c * W + 3, y + 28))
            if r == 0: d.text((c * W + 10, 50), NAMEN[v], fill=(180, 180, 180), font=FK)
    t.save(os.path.join(OUT, f'tafel_{kurz}.jpg'), quality=88)
    print('TAFEL', kurz)
