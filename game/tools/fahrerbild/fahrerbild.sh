#!/bin/bash
# Fahrerbild in der Cloud (Vulkan/lavapipe, ohne Welt): ./fahrerbild.sh <art> [ausgabeordner] [lenkwinkel,...]
# Aufruf aus dem game-Ordner. Bilder 1280x720 nach ausgabeordner (Standard /tmp/fahrerbild).
ART=${1:-motorrad}; AUS=${2:-/tmp/fahrerbild}
export LS_FB_ART=$ART LS_FB_AUS=$AUS
[ -n "$3" ] && export LS_FB_LENK=$3
VK_ICD_FILENAMES=/opt/lavapipe/lvp_icd.json xvfb-run -a -s "-screen 0 1280x720x24" \
  godot --rendering-driver vulkan --resolution 1280x720 --path . res://tools/fahrerbild/fahrerbild.tscn 2>&1 | grep -E "FAHRERBILD|ERROR|Exception" | grep -v "RID allocations"
