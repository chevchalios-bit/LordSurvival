#!/bin/sh
# axt_fest.sh <aus> [phasen]   Axt im WaffenVorschau mit eingefrorener Phase (neutraler Viewmodel-Versatz)
AUS=$(realpath -m "$1"); mkdir -p "$AUS"; cd /home/user/wt_waffe/game
LS_WAFFEN=${LS_WAFFEN:-axt} LS_PHASEN=${2:-0.39,0.60,0.70,0.80} LS_VM=${LS_VM:-0,0,0} LS_VM_KURVE=${LS_VM_KURVE:-0,0,0} LS_CLIP_DREH=${LS_CLIP_DREH:-0} \
VK_ICD_FILENAMES=/opt/lavapipe/lvp_icd.json timeout 900 xvfb-run -a -s "-screen 0 1600x900x24" godot --rendering-driver vulkan --path . res://scenes/waffen_vorschau.tscn -- --phase-fest > "$AUS/log.txt" 2>&1; cp /home/user/wt_waffe/tests/results/bilder/waffen/fest_* "$AUS"/ 2>/dev/null
grep -E "FEST|GIZMO" "$AUS/log.txt"; ls "$AUS" | head -20
