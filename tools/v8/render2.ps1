
$G='I:\LordSurvival\tools\godot\Godot_v4.7.2-stable_mono_win64\Godot_v4.7.2-stable_mono_win64_console.exe'
cd I:\LordSurvival\_tankstelle\game
Remove-Item Env:LS_TEST -ErrorAction SilentlyContinue
$env:LS_POI='GasStation:Intakt'; $env:LS_POI_OHNE_FIGUR='1'
$O='I:\LordSurvival\_tankstelle\tools\v8\bilder'
$env:LS_POI_INNEN='1'; $env:LS_POI_SCHNITT='4'
& $G --rendering-driver vulkan --path . res://assets/materials/spiel_vorschau.tscn -- --klasse LordSurvival.World.PoiVorschau --name v8schnitt --nur-eigene --ohne-gegenlicht --aus "$O\v8schnitt" --kamera 'grundriss_schraeg:0,16,9:0,0,-5' --kamera 'wc_l:-3,7,-2:-8,0,-9' --kamera 'wc_r:3,7,-2:8,0,-9' 2>&1 | Out-File "$O\schnitt.log"
Remove-Item Env:LS_POI_SCHNITT; Remove-Item Env:LS_POI_INNEN
$env:LS_POI_MITTE='1'
& $G --rendering-driver vulkan --path . res://assets/materials/spiel_vorschau.tscn -- --klasse LordSurvival.World.PoiVorschau --name v8aussen --nur-eigene --ohne-gegenlicht --aus "$O\v8aussen" --kamera 'aussen_front:0,1.66,24:0,2,0' --kamera 'aussen_hero:17,7,26:0,1.5,0' 2>&1 | Out-File "$O\aussen.log"
'x' | Out-File "$O\done.txt"
