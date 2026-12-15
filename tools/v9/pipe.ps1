
$G='I:\LordSurvival\tools\godot\Godot_v4.7.2-stable_mono_win64\Godot_v4.7.2-stable_mono_win64_console.exe'
$O='I:\LordSurvival\_tankstelle\tools\v9\bilder'
cd I:\LordSurvival\_tankstelle\game
Remove-Item Env:LS_TEST -ErrorAction SilentlyContinue
Remove-Item "$O\done.txt" -ErrorAction SilentlyContinue
New-Item -ItemType Directory -Force $O | Out-Null
& $G --headless --path . --import 2>&1 | Out-File "$O\import.log"
Start-Process powershell -ArgumentList '-ExecutionPolicy Bypass -Command "$env:LS_TEST=''PoiBlocksTest,PoiGewerbeTest,PoiTankstelleTest''; & ''I:\LordSurvival\tools\godot\Godot_v4.7.2-stable_mono_win64\Godot_v4.7.2-stable_mono_win64_console.exe'' --headless --path I:\LordSurvival\_tankstelle\game -- --test 2>&1 | Out-File I:\LordSurvival\_tankstelle\tools\v9\t_out.txt; Copy-Item I:\LordSurvival\_tankstelle\tests\results\testbericht_M1.md I:\LordSurvival\_tankstelle\tools\v9\t_bericht.md; ''x'' | Out-File I:\LordSurvival\_tankstelle\tools\v9\t_done.txt"' -WindowStyle Hidden
$env:LS_POI='GasStation:Intakt'; $env:LS_POI_OHNE_FIGUR='1'
function R($name,[string[]]$cams){ $a=@('--rendering-driver','vulkan','--path','.','res://assets/materials/spiel_vorschau.tscn','--','--klasse','LordSurvival.World.PoiVorschau','--name',$name,'--nur-eigene','--ohne-gegenlicht','--aus',"$O\$name"); foreach($c in $cams){$a+=@('--kamera',$c)}; & $G @a 2>&1 | Out-File "$O\$name.log" }
$env:LS_POI_INNEN='1'
R 'v9in' @('innen_eingang:0,1.66,0.3:0,1.2,-8','innen_regale:3.5,1.66,-1:-2,1.3,-8','decke:0,1.4,-3:0,3.2,-7','wc_a:-5.2,1.6,-7.4:-6.3,0.7,-10.5','wc_b:-5.5,1.7,-7.2:-5.5,0.9,-11','wc_c:5.2,1.6,-7.4:6.3,0.7,-10.5')
$env:LS_POI_SCHNITT='4'
R 'v9schnitt' @('grundriss_schraeg:0,16,9:0,0,-5','wc_oben:-3,7,-4:-6,0,-9.5')
Remove-Item Env:LS_POI_SCHNITT; Remove-Item Env:LS_POI_INNEN
$env:LS_POI_MITTE='1'
R 'v9aussen' @('aussen_front:0,1.66,24:0,2,0','aussen_hero:17,7,26:0,1.5,0')
Remove-Item Env:LS_POI_MITTE
$env:LS_POI_TANKFORM='2'
$env:LS_POI_INNEN='1'
R 'v9ws' @('ws_innen_l:-4.5,1.8,-10:-4.5,1.0,0','ws_innen_r:4.5,1.8,-10:4.5,1.0,0')
$env:LS_POI_SCHNITT='4'
R 'v9wss' @('ws_schnitt_l:-1,11,5:-5,0,-6','ws_schnitt_r:1,11,5:5,0,-6')
Remove-Item Env:LS_POI_SCHNITT; Remove-Item Env:LS_POI_INNEN
$env:LS_POI_MITTE='1'
R 'v9wsa' @('ws_front:0,2.2,20:0,2,-4')
Remove-Item Env:LS_POI_TANKFORM
'x' | Out-File "$O\done.txt"
