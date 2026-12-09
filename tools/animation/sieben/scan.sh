#!/bin/sh
# scan.sh <Quelle7> <beid 0|1> <rollen...>  -> je Rolle Kurzwerte aller Clips (R2-Suche)
Q=$1; B=$2; shift 2
C=""; for a in Hold:ruhe Fire:schlag FireHeavy:schwer Unholster:ziehen Holster:wegstecken; do s=${a%%:*}; n=${a##*:}; [ -f npz/FP_${Q}_${s}.npz ] && C="$C,FP_${Q}_${s}:x_$n"; done
for r in "$@"; do
  if [ $B = 1 ]; then E="BEID=-0.19"; else E="L_FEST=1"; fi
  env $E ROLL=$r WMAX=${WMAX:-0} FAUST=faust7.json timeout 900 /tmp/bvenv/bin/python -I sieben.py -- ego_nahkampf_schwung.glb ego_nahkampf_schwung.json kamraum.json /tmp/scan_$Q.blend ${C#,} 2>&1 | grep -A1 CLIP | \
   python3 -c "
import sys,re
o=[]
for l in sys.stdin:
  m=re.search(r'-> x_(\w+).*klemm max mm (\d+) gelenk_spiel max ([\d.]+) hk ([-\d.]+) ([-\d.]+) hk0 ([-\d.]+)',l)
  if m: o.append(f'{m[1]}: G{float(m[3]):.0f} hk{m[5]} k{m[2]}' + (f' hk0 {m[6]}' if m[1]=='ruhe' else ''))
  m=re.search(r'LINKS hk ([-\d.]+) ([-\d.]+) gelenk ([\d.]+) twist hand (\d+) unterarm (\d+)',l)
  if m: o[-1]+=f' [L hk{m[2]} G{float(m[3]):.0f} tw{m[4]}]'
print('ROLL $r |', ' | '.join(o))"
done
