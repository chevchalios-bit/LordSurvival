#!/bin/sh
# R2-Spieltests nacheinander (nicht editieren während es läuft)
cd /home/user/anim/7dtd
export FAUST=faust7.json WMAX=45
L_FEST=1 ROLL=330 LS_STIEL_DREH=30 ZIEL=ego_schwung_quer sh lauf7.sh k5 keule "0,0.15,0.25,0.29,0.35,0.6" FP_Club_Fire > r_k5.out 2>&1
L_FEST=1 ROLL=330 LS_STIEL_DREH=30 ZIEL=ego_schwung_schraeg sh lauf7.sh m5 machete "0,0.15,0.25,0.35,0.4,0.7" FP_Machete_Fire > r_m5.out 2>&1
BEID=-0.19 BEID_STARR=1 ROLL=300 LS_STIEL_DREH=150 ZIEL=ego_schwung_beidhaendig sh lauf7.sh h5 vorschlaghammer "0,0.3,0.45,0.51,0.6,0.8" FP_SledgeHammer_Fire > r_h5.out 2>&1
BEID=-0.19 BEID_STARR=1 ROLL=300 LS_STIEL_DREH=150 ZIEL=ego_schwung_beidhaendig sh lauf7.sh hs5 vorschlaghammer "0.2,0.35,0.45,0.49,0.6,0.8" FP_SledgeHammer_FireHeavy > r_hs5.out 2>&1
BEID=-0.19 BEID_STARR=1 ROLL=300 LS_STIEL_DREH=150 ZIEL=ego_schwung_beidhaendig sh lauf7.sh hw5 vorschlaghammer "0,0.2,0.35,0.5,0.7,1" FP_SledgeHammer_Holster > r_hw5.out 2>&1
L_FEST=1 ROLL=315 LS_STIEL_DREH=45 ZIEL=ego_schwung_quer sh lauf7.sh s5 keule "0.15,0.25,0.3,0.35,0.45,0.6" FP_Bat_FireHeavy > r_s5.out 2>&1
echo FERTIG > r2_fertig.txt
