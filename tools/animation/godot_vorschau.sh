#!/bin/sh
# Ego-Posen im Spiel-Renderer (SpielVorschau des TA) rendern.
# godot_vorschau.sh <glb-ordner mit ansichten.json> <game-ordner> <ausgabe>
EIN=$(realpath "$1"); GAME=$(realpath "$2"); mkdir -p "$3"; AUS=$(realpath "$3")
mkdir -p "$GAME/assets/animation/_vorschau" "$AUS"
cp "$EIN"/*.glb "$GAME/assets/animation/_vorschau/"
cp "$(dirname "$(realpath "$0")")/ohne_schatten.gd" "$GAME/assets/animation/_vorschau/"
# Ich-Sicht: Arme/Waffe als Viewmodel ohne Schattenwurf (wie im Spiel), sonst Schattenakne auf der Handfläche
for G in "$EIN"/*.glb; do N=$(basename "$G" .glb); case "$N" in *_kopf) continue;; esac
cat > "$GAME/assets/animation/_vorschau/$N.tscn" <<TSCN
[gd_scene load_steps=3 format=3]
[ext_resource type="Script" path="res://assets/animation/_vorschau/ohne_schatten.gd" id="1"]
[ext_resource type="PackedScene" path="res://assets/animation/_vorschau/$N.glb" id="2"]
[node name="ego" type="Node3D"]
script = ExtResource("1")
[node name="m" parent="." instance=ExtResource("2")]
TSCN
done
(cd "$GAME" && timeout 900 godot --headless --path . --import >/dev/null 2>&1)
for G in "$EIN"/*.glb; do
  N=$(basename "$G" .glb)
  KAMS=$(python3 - "$EIN/ansichten.json" "$N" <<'PY'
import json,sys
a=json.load(open(sys.argv[1]))[sys.argv[2]]
if 'kameras' in a:
    f=lambda v: ','.join(str(round(x,4)) for x in v)
    print(' '.join(f'--kamera {n}:{f(p)}:{f(z)}' for n,p,z in a['kameras'])); sys.exit()
def add(p,d): return [round(p[i]+d[i],4) for i in range(3)]
def f(v): return ','.join(str(x) for x in v)
au,hr,hl,mi=a['auge'],a['hand_r'],a['hand_l'],a['mitte']
k=[('ich',au,add(au,[0,-0.05,-1])),('rechts',add(hr,[0.22,0.03,-0.03]),add(hr,[0,0.02,-0.06])),
   ('links',add(hl,[-0.22,0.02,-0.04]),add(hl,[0,0.02,-0.06])),('unten',add(mi,[0.03,-0.22,-0.07]),add(mi,[0,0,-0.05])),
   ('oben',add(hr,[0.02,0.22,0.06]),add(hr,[0,0,-0.05]))]
print(' '.join(f'--kamera {n}:{f(p)}:{f(z)}' for n,p,z in k))
PY
)
  EXTRA=""; INH="$N.glb"; FOV=80; case "$N" in *_kopf) EXTRA="--nur-eigene";; *) EXTRA="--nur-eigene --ohne-gegenlicht"; INH="$N.tscn"; FOV=${FOV_ICH:-55};; esac   # Ich-Sicht mit Waffen-FOV (vertikal)   # Ich-Sicht-Modell ohne Kopf: nur Spielkamera
  VK_ICD_FILENAMES=/opt/lavapipe/lvp_icd.json timeout 1800 xvfb-run -a -s "-screen 0 1600x900x24" godot --rendering-driver vulkan --path "$GAME" res://assets/materials/spiel_vorschau.tscn -- \
    --inhalt "res://assets/animation/_vorschau/$INH" --name "$N" --fov $FOV --boden gelaende --gras_frei 2 $KAMS $EXTRA --aus "$AUS/$N" > "$AUS/$N.log" 2>&1
  echo "BILD $N $(ls "$AUS/$N" | wc -l)"
done
