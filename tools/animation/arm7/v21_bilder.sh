set -e
cd /home/user/anim/arm7
python3 - <<'P'
import json
a=json.load(open('/home/user/anim/arm7/v21a_griff.json')); h=json.load(open('/home/user/anim/arm7/v21h_griff.json'))
json.dump({'ego_7d_keule':a['FP_Club_Hold:r'],'ego_7d_axt':a['FP_SledgeHammer_Hold:r'],'ego_7d_hammer':h['FP_SledgeHammer_Hold:r']},open('/home/user/wt_waffe/game/_probe7/griff21.json','w'))
P
/tmp/bvenv/bin/python -I /tmp/a7/exp.py -- v21a.blend /tmp/v21a.glb ego_7d_keule_ruhe,ego_7d_keule_schlag,ego_7d_axt_ruhe,ego_7d_axt_schlag >/dev/null 2>&1
/tmp/bvenv/bin/python -I /tmp/a7/exp.py -- v21h.blend /tmp/v21h.glb ego_7d_hammer_ruhe,ego_7d_hammer_schlag >/dev/null 2>&1
cp /tmp/v21a.glb /tmp/v21h.glb /home/user/wt_waffe/game/_probe7/
cd /home/user/wt_waffe/game && godot --headless --path . --import >/dev/null 2>&1 || true
O=$1; rm -rf $O; mkdir -p $O $O/unten
R="xvfb-run -a -s \"-screen 0 1600x900x24\""
run(){ VK_ICD_FILENAMES=/opt/lavapipe/lvp_icd.json timeout 1500 xvfb-run -a -s "-screen 0 1600x900x24" godot --rendering-driver vulkan --path . res://_probe7/probe21.tscn 2>&1 | grep P21 ; }
P21_VM=0,0.039,-0.161 P21_OUT=$O P21_CLIPS="ego_7d_keule_ruhe:0.0;ego_7d_keule_schlag:0.15,0.3,0.45,0.6;ego_7d_axt_ruhe:0.0;ego_7d_axt_schlag:0.2,0.4,0.55,0.7,0.85,1.0" run > $O/p21.txt
P21_GLB=res://_probe7/v21h.glb P21_VM=0,0.039,-0.161 P21_OUT=$O P21_CLIPS="ego_7d_hammer_ruhe:0.0;ego_7d_hammer_schlag:0.2,0.4,0.55,0.7,0.85,1.0" run >> $O/p21.txt
P21_PITCH=-65 P21_VM=0,0.039,-0.161 P21_OUT=$O/unten P21_CLIPS="ego_7d_keule_ruhe:0.0;ego_7d_keule_schlag:0.3;ego_7d_axt_ruhe:0.0;ego_7d_axt_schlag:0.4" run >> $O/p21.txt
wc -l $O/p21.txt
