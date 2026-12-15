
$G='I:\LordSurvival\tools\godot\Godot_v4.7.2-stable_mono_win64\Godot_v4.7.2-stable_mono_win64_console.exe'
cd I:\LordSurvival\_tankstelle\game
Remove-Item Env:LS_TEST -ErrorAction SilentlyContinue
& $G --headless --path . --import 2>&1 | Out-Null
$env:LS_POI='GasStation:Intakt'; $env:LS_POI_OHNE_FIGUR='1'
$O='I:\LordSurvival\_tankstelle\tools\v8\bilder'
function R($name,[string[]]$cams){ $a=@('--rendering-driver','vulkan','--path','.','res://assets/materials/spiel_vorschau.tscn','--','--klasse','LordSurvival.World.PoiVorschau','--name',$name,'--nur-eigene','--ohne-gegenlicht','--aus',"$O\$name"); foreach($c in $cams){$a+=@('--kamera',$c)}; & $G @a 2>&1 | Out-File "$O\$name.log" }
New-Item -ItemType Directory -Force $O | Out-Null
$env:LS_POI_INNEN='1'
R 'v8in' @('innen_eingang:0,1.66,0.3:0,1.2,-8','innen_regale:3.5,1.66,-1:-2,1.3,-8','innen_regale2:-3.5,1.66,-1:2,1.3,-8','decke:0,1.4,-3:0,3.2,-7')
$env:LS_POI_SCHNITT='4'
R 'v8schnitt' @('grundriss_schraeg:0,16,9:0,0,-5','wc_l:-4,7,-2:-8,0,-9','wc_r:4,7,-2:8,0,-9')
Remove-Item Env:LS_POI_SCHNITT; Remove-Item Env:LS_POI_INNEN
$env:LS_POI_MITTE='1'
R 'v8aussen' @('aussen_front:0,1.66,24:0,2,0','aussen_hero:17,7,26:0,1.5,0')
'x' | Out-File "$O\done.txt"
