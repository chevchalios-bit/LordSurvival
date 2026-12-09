#!/bin/sh
# paket.sh (R2 9.12.: Linke fest bei Einhändern, Handrolle je Waffe -> clip_stiel_dreh ausgleichen, Handgelenk ≤45°, Beidhänder-Linke starr wie ego_schwung_beidhaendig; Rohr nutzt Keulen-Clips): alle 7DtD-Nahkampfclips (rot) auf v2.1 -> ego_nahkampf_7d_{einhand,beid}.glb + json
cd /home/user/anim/7dtd
# R3: Schläger (Bat) gesperrt (Unterarm-Verdrehung ohne Twist-Knochen, Grundgerüst hat keinen Schläger)
E=""; for w in Club:keule Machete:machete; do q=${w%%:*}; z=${w##*:}
  for a in Hold:ruhe Fire:schlag FireHeavy:schwer Unholster:ziehen Holster:wegstecken; do s=${a%%:*}; n=${a##*:}
    [ -f npz/FP_${q}_${s}.npz ] && E="$E,FP_${q}_${s}:ego_7d_${z}_${n}"; done; done
B=""; for w in Axe:axt SledgeHammer:vorschlaghammer; do q=${w%%:*}; z=${w##*:}
  for a in Hold:ruhe Fire:schlag FireHeavy:schwer Unholster:ziehen Holster:wegstecken; do s=${a%%:*}; n=${a##*:}
    [ -f npz/FP_${q}_${s}.npz ] && B="$B,FP_${q}_${s}:ego_7d_${z}_${n}"; done; done
HALTE="Club=0.19343,-0.28216,-0.46286;0.21874,0.80521,-0.55117;0.12,-0.09,-0.45;0.35,0.80,-0.48|Machete=0.18597,-0.22904,-0.46097;-0.12114,0.92808,0.35213;0.12,-0.09,-0.45;0.35,0.80,-0.48" HALTE_UA="-0.55,0.6,-0.55" L_FEST=1 WMAX=30 WMAX_RUHE=22 ROLL_MAP=Club=330,Machete=330 FAUST=faust7.json timeout 1800 /tmp/bvenv/bin/python -I sieben.py -- ego_nahkampf_schwung.glb ego_nahkampf_schwung.json kamraum.json p_einhand.blend ${E#,} 2>&1 | grep CLIP
HALTE="Axe=0.02686,-0.22789,-0.40331;0.69329,0.64579,-0.31983;0.10,-0.10,-0.50;0.35,0.80,-0.48|SledgeHammer=0.0782,-0.32568,-0.385;0.75605,0.53609,-0.3755;0.10,-0.10,-0.50;0.35,0.80,-0.48" HALTE_UA="-0.55,0.6,-0.55" BEID=-0.19 BEID_STARR=1 WMAX=45 WMAX_RUHE=22 ROLL_MAP=Axe=290,SledgeHammer=300 FAUST=faust7.json timeout 1800 /tmp/bvenv/bin/python -I sieben.py -- ego_nahkampf_schwung.glb ego_nahkampf_schwung.json kamraum.json p_beid.blend ${B#,} 2>&1 | grep CLIP
for p in einhand beid; do
  /tmp/bvenv/bin/python -I - p_$p.blend <<'PY' > /dev/null 2>&1
import bpy, sys
bpy.ops.wm.open_mainfile(filepath=sys.argv[-1])
for n in ('ego_schwung_beidhaendig', 'ego_schwung_quer', 'ego_schwung_schraeg'):
    if n in bpy.data.actions: bpy.data.actions.remove(bpy.data.actions[n])
bpy.ops.wm.save_mainfile()
PY
  /tmp/bvenv/bin/python -I /home/user/lordsurvival/tools/animation/schwung/export_schwung_glb.py -- p_$p.blend ego_nahkampf_7d_$p.glb 2>&1 | grep EXPORT
done
