# spielbild.sh <item> <phase|ruhe> <name> [kamera-args...]
IT=$1; PH=$2; N=$3; shift 3
cd /tmp/wr/game
if [ "$PH" = ruhe ]; then unset LS_GRIFF_PHASE; else export LS_GRIFF_PHASE=$PH; fi
LS_GRIFF_ITEM=$IT VK_ICD_FILENAMES=/opt/lavapipe/lvp_icd.json timeout 900 xvfb-run -a -s "-screen 0 1600x900x24" godot --rendering-driver vulkan --path . res://assets/materials/spiel_vorschau.tscn -- \
  --klasse LordSurvival.Render.GriffSpielbild --name $N --nur-eigene --fov 80 --boden gelaende --gras_frei 3 "$@" --aus /tmp/aus/spiel/$N > /tmp/aus/spiel_$N.log 2>&1
echo "$N $(ls /tmp/aus/spiel/$N 2>/dev/null | wc -l)"
