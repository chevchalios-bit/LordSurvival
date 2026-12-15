$G='I:\LordSurvival\tools\godot\Godot_v4.7.2-stable_mono_win64\Godot_v4.7.2-stable_mono_win64_console.exe'
$O='I:\LordSurvival\_tankstelle\tools\v10\bilder'
New-Item -ItemType Directory -Force $O | Out-Null
Set-Location I:\LordSurvival\_tankstelle\game
$ErrorActionPreference='Continue'
$env:LS_POI='GasStation:Intakt'; $env:LS_POI_OHNE_FIGUR='1'
foreach($v in 'LS_POI_INNEN','LS_POI_MITTE','LS_POI_TANKFORM','LS_POI_SCHNITT','LS_TUER_ZU'){ Remove-Item "Env:$v" -ErrorAction SilentlyContinue }
function Rnd($name,[string[]]$cams){ $a=@('--rendering-driver','vulkan','--path','.','res://assets/materials/spiel_vorschau.tscn','--','--klasse','LordSurvival.World.PoiVorschau','--name',$name,'--nur-eigene','--ohne-gegenlicht','--aus',"$O\$name"); foreach($c in $cams){$a+=@('--kamera',$c)}; & $G @a 2>&1 | Select-String -Pattern 'FEHLER|ERROR|Exception|fab:' | Select -First 20 | Out-File "$O\$($name).log" }
$sel=$env:SEL
if($sel -eq 'in'){ $env:LS_POI_INNEN='1'; Rnd 'v10in' @($env:CAMS -split ';') }
if($sel -eq 'ws'){ $env:LS_POI_TANKFORM='2'; $env:LS_POI_INNEN='1'; Rnd 'v10ws' @($env:CAMS -split ';') }
if($sel -eq 'wsa'){ $env:LS_POI_TANKFORM='2'; $env:LS_POI_MITTE='1'; Rnd 'v10wsa' @($env:CAMS -split ';') }
if($sel -eq 'aussen'){ $env:LS_POI_MITTE='1'; Rnd 'v10aussen' @($env:CAMS -split ';') }
if($sel -eq 'aussenzu'){ $env:LS_POI_MITTE='1'; $env:LS_TUER_ZU='1'; Rnd 'v10aussenzu' @($env:CAMS -split ';') }
