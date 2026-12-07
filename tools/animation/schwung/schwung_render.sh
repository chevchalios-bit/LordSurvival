#!/bin/sh
# schwung_render.sh <ordner mit glb+ansichten.json> <aus>   Ich-Sicht FOV 55, Außenansichten FOV 50
EIN=$(realpath "$1"); mkdir -p "$2"; AUS=$(realpath "$2"); GAME=/tmp/wr/game
mkdir -p $GAME/assets/animation/_vorschau; cp "$EIN"/*.glb $GAME/assets/animation/_vorschau/
(cd $GAME && timeout 1500 godot --headless --path . --import >/dev/null 2>&1)
for G in "$EIN"/*.glb; do
  N=$(basename "$G" .glb)
  case "$N" in *_kopf) FOV=50;; *) FOV=55;; esac
  KAMS=$(python3 -c "
import json,sys
a=json.load(open('$EIN/ansichten.json'))['$N']; f=lambda v: ','.join(str(round(x,4)) for x in v)
print(' '.join(f'--kamera {n}:{f(p)}:{f(z)}' for n,p,z in a['kameras']))")
  (cd $GAME && VK_ICD_FILENAMES=/opt/lavapipe/lvp_icd.json timeout 600 xvfb-run -a -s "-screen 0 1600x900x24" godot --rendering-driver vulkan --path . res://assets/materials/spiel_vorschau.tscn -- \
    --inhalt "res://assets/animation/_vorschau/$N.glb" --name "$N" --nur-eigene --fov $FOV --boden gelaende --gras_frei 2 $KAMS --aus "$AUS/$N" > "$AUS/$N.log" 2>&1)
  echo "BILD $N $(ls "$AUS/$N" 2>/dev/null | wc -l)"
done
