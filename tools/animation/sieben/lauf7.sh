#!/bin/sh
# lauf7.sh <name> <waffe> <phasen> <C7:clip>   -> Spieltest im wt_waffe (ersetzt ego_schwung_quer)
N=$1; W=$2; PH=$3; C=$4; Z=${ZIEL:-ego_schwung_quer}; B=/home/user/anim/7dtd; G=/home/user/wt_waffe/game
cd $B && timeout 900 /tmp/bvenv/bin/python -I sieben.py -- ego_nahkampf_schwung.glb ego_nahkampf_schwung.json kamraum.json $N.blend $C:ego_7d_test 2>&1 | grep CLIP
/tmp/bvenv/bin/python -I mach_test.py -- $N.blend ${N}_test.blend ego_7d_test:$Z > /dev/null 2>&1
python3 - $N $Z <<'PY'
import json, sys
N = sys.argv[1]; Z = sys.argv[2]
d = json.load(open('/home/user/anim/7dtd/ego_nahkampf_schwung.json')); b = json.load(open(f'/home/user/anim/7dtd/{N}_bahn.json'))['ego_7d_test']
c = d['clips'][Z]; n = len(b['bahn']); sys.path.insert(0, '/home/user/anim/7dtd'); from treffer import treffer_bild; tb = treffer_bild(b['bahn'], b['treffer_bild_schaetz'], b['spitze_m_s'])[0]
c.update(quelle='7DtD ' + b['quelle7'] + ' (rot, nur privat)', bahn=b['bahn'], spitze_m_s=b['spitze_m_s'], dauer_s=round((n-1)/60, 3), treffer_s=round(tb/60, 3), treffer_bild=tb,
         spitze_max_m_s=max(b['spitze_m_s']), phasen_s={'ruhe': 0.0, 'ausholen_beginn': 0.0, 'treffer': round(tb/60,3), 'durchziehen_ende': round((tb+8)/60,3), 'ruecklauf_ende': round((n-3)/60,3), 'clip_ende': round((n-1)/60,3)})
c.pop('messung', None); c.pop('einhand_gerechnet', None)
json.dump(d, open(f'/home/user/anim/7dtd/{N}_test.json', 'w'), indent=1, ensure_ascii=False)
print('treffer', tb, 'von', n)
PY
/tmp/bvenv/bin/python -I /home/user/lordsurvival/tools/animation/schwung/export_schwung_glb.py -- ${N}_test.blend ${N}_test.glb 2>&1 | grep -c EXPORT
cp ${N}_test.glb $G/assets/animation/ego/ego_nahkampf_schwung.glb; cp ${N}_test.json $G/assets/animation/ego/ego_nahkampf_schwung.json
(cd $G && timeout 900 godot --headless --path . --import >/dev/null 2>&1)
rm -f /home/user/wt_waffe/tests/results/bilder/waffen/fest_*
LS_WAFFEN=$W sh /home/user/anim/skripte/axt_fest.sh $B/r_$N "$PH" > /dev/null 2>&1
grep FEST $B/r_$N/log.txt | grep -o "FEST $W [0-9.]*\|Handfläche→Kamera [-0-9.]*; Handgelenk [0-9.]*" | paste - -
cd $B/r_$N && python3 -c "
import glob
from PIL import Image
fs=sorted(f for f in glob.glob('fest_*.png') if 'seite' not in f)
o=Image.new('RGB',(800*3,450*2*((len(fs)+2)//3)))
for k,f in enumerate(fs): o.paste(Image.open(f).resize((800,450)),((k%3)*800,(k//3)*900)); o.paste(Image.open(f.replace('.png','_seite.png')).resize((800,450)),((k%3)*800,(k//3)*900+450))
o.save('blatt.jpg',quality=82)"
