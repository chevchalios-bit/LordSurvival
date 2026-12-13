# $1 name, $2 axis, $3 deg, $4 bones  (Basis: d_axt.blend = R2c)
cd /home/user/anim/arm7
/tmp/bvenv/bin/python -I /tmp/a7/daumen.py -- /tmp/a7/d_axt.blend /tmp/a7/dw_$1.blend $2 $3 $4 >/dev/null 2>&1
/tmp/bvenv/bin/python -I /tmp/a7/exp.py -- /tmp/a7/dw_$1.blend /home/user/wt_waffe/game/_probe7/dw_$1.glb ego_7d_axt_schlag >/dev/null 2>&1
