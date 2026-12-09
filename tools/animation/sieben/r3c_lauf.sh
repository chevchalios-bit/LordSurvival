#!/bin/sh
cd /home/user/anim/7dtd
export FAUST=faust7.json
L_FEST=1 WMAX=30 ROLL=330 LS_STIEL_DREH=30 ZIEL=ego_schwung_schraeg sh lauf7.sh m7 machete "0,0.15,0.25,0.35,0.4,0.7" FP_Machete_Fire > r_m7.out 2>&1
L_FEST=1 WMAX=30 ROLL=330 LS_STIEL_DREH=30 ZIEL=ego_schwung_quer sh lauf7.sh k7 keule "0,0.15,0.25,0.29,0.35,0.6" FP_Club_Fire > r_k7.out 2>&1
echo FERTIG > r3c_fertig.txt
