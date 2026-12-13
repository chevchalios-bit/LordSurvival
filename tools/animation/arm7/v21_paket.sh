# arm7 R2 Paket: alle Nahkampfclips (ROT) auf v2.1 mit 7DtD-Griffen + Ansicht R1
cd /home/user/anim/7dtd
lauf(){ # $1 Ausgabe-blend, $2 Paare, $3 FZ_WAFFE, $4 FHALT, $5 BEID7
BAHN_V=0,0.039,-0.161 SWK=1 RL_K=6 SWIVEL=1 SWIVEL_NUR=SledgeHammer POL=7 FZ_REL=/tmp/a7/fz_rel.json FZ_WAFFE=$3 FZ_MI="keule=-0.04414/0.08082/0.00976;axt=-0.04414/0.08082/0.00976;machete=-0.04414/0.08082/0.00976;hammer=-0.04514/0.07745/0.01167" \
FHALT=$4 FINGER=1 WMAX=30 WMAX_RUHE=25 WMAX_BEID=48 WMAX_L=45 ROLL_L7=1 ROLL_R7=0 BEID7=$5 timeout 2400 /tmp/bvenv/bin/python -I sieben.py -- ego_nahkampf_schwung.glb ego_nahkampf_schwung.json /home/user/anim/arm7/kamraum_v.json /home/user/anim/arm7/$1.blend $2 2>&1 | grep "CLIP\|LINKS\|Error\|Trace\|line [0-9]"
}
P=""; FW=""; FH=""
for w in Club:keule Machete:machete; do q=${w%%:*}; z=${w##*:}
  for a in Hold:ruhe Fire:schlag FireHeavy:schwer Unholster:ziehen Holster:wegstecken; do s=${a%%:*}; n=${a##*:}
    grep -q "\"FP_${q}_${s}\"" /home/user/anim/arm7/kamraum_v.json && { P="$P,FP_${q}_${s}:ego_7d_${z}_${n}"; FW="$FW,FP_${q}_${s}:${z}"; FH="$FH,FP_${q}_${s}:FP_${q}_Hold"; }; done; done
lauf p21_einhand ${P#,} ${FW#,} ${FH#,} ""
for w in axt:axt vorschlaghammer:hammer; do z=${w%%:*}; f=${w##*:}; P=""; FW=""; FH=""; BE=""
  for a in Hold:ruhe Fire:schlag FireHeavy:schwer; do s=${a%%:*}; n=${a##*:}
    P="$P,FP_SledgeHammer_${s}:ego_7d_${z}_${n}"; FW="$FW,FP_SledgeHammer_${s}:${f}"; FH="$FH,FP_SledgeHammer_${s}:FP_SledgeHammer_Hold"; case $s in Unholster|Holster) ;; *) BE="$BE,FP_SledgeHammer_${s}";; esac; done
  lauf p21_$z ${P#,} ${FW#,} ${FH#,} ${BE#,}
done
