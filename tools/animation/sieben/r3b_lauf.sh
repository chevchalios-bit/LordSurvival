#!/bin/sh
cd /home/user/anim/7dtd
export FAUST=faust7.json
E1="L_FEST=1 WMAX=30 SWIVEL=1 TWIST_ANTEIL=1.0"
env $E1 ROLL=330 LS_STIEL_DREH=30 ZIEL=ego_schwung_quer sh lauf7.sh k6 keule "0,0.15,0.25,0.29,0.35,0.6" FP_Club_Fire > r_k6.out 2>&1
env $E1 ROLL=330 LS_STIEL_DREH=30 ZIEL=ego_schwung_schraeg sh lauf7.sh m6 machete "0,0.15,0.25,0.35,0.4,0.7" FP_Machete_Fire > r_m6.out 2>&1
env $E1 ROLL=300 LS_STIEL_DREH=60 ZIEL=ego_schwung_quer sh lauf7.sh s9 keule "0.15,0.3,0.45,0.6,0.7,0.8" FP_Bat_FireHeavy > r_s9.out 2>&1
BEID=-0.19 BEID_STARR=1 WMAX=45 ROLL=290 LS_STIEL_DREH=160 ZIEL=ego_schwung_beidhaendig sh lauf7.sh a6 axt "0,0.3,0.45,0.48,0.55,0.7" FP_Axe_Fire > r_a6.out 2>&1
echo FERTIG > r3b_fertig.txt
