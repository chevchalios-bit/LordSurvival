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
L_FEST=1 WMAX=30 WMAX_RUHE=22 ROLL_MAP=Club=330,Machete=330 FAUST=faust7.json timeout 1800 /tmp/bvenv/bin/python -I sieben.py -- ego_nahkampf_schwung.glb ego_nahkampf_schwung.json kamraum.json p_einhand.blend ${E#,} 2>&1 | grep CLIP
BEID=-0.19 BEID_STARR=1 WMAX=45 WMAX_RUHE=22 ROLL_MAP=Axe=290,SledgeHammer=300 FAUST=faust7.json timeout 1800 /tmp/bvenv/bin/python -I sieben.py -- ego_nahkampf_schwung.glb ego_nahkampf_schwung.json kamraum.json p_beid.blend ${B#,} 2>&1 | grep CLIP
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
