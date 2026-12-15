
$G='I:\LordSurvival\tools\godot\Godot_v4.7.2-stable_mono_win64\Godot_v4.7.2-stable_mono_win64_console.exe'
$O='I:\LordSurvival\_tankstelle\tools\v9\bilder'
cd I:\LordSurvival\_tankstelle\game
$ErrorActionPreference='Continue'
$env:LS_POI='GasStation:Intakt'; $env:LS_POI_OHNE_FIGUR='1'
function Rnd($name,[string[]]$cams){ $a=@('--rendering-driver','vulkan','--path','.','res://assets/materials/spiel_vorschau.tscn','--','--klasse','LordSurvival.World.PoiVorschau','--name',$name,'--nur-eigene','--ohne-gegenlicht','--aus',"$O\$name"); foreach($c in $cams){$a+=@('--kamera',$c)}; & $G @a 2>&1 | Out-File "$O\$($name).log" }
$sel=$env:SEL
if($sel -eq 'in'){ $env:LS_POI_INNEN='1'; Rnd 'v9in' @($env:CAMS -split ';') }
if($sel -eq 'schnitt'){ $env:LS_POI_INNEN='1'; $env:LS_POI_SCHNITT='4'; Rnd 'v9schnitt' @($env:CAMS -split ';') }
if($sel -eq 'ws'){ $env:LS_POI_TANKFORM='2'; $env:LS_POI_INNEN='1'; Rnd 'v9ws' @($env:CAMS -split ';') }
if($sel -eq 'wss'){ $env:LS_POI_TANKFORM='2'; $env:LS_POI_INNEN='1'; $env:LS_POI_SCHNITT='4'; Rnd 'v9wss' @($env:CAMS -split ';') }
if($sel -eq 'wsa'){ $env:LS_POI_TANKFORM='2'; $env:LS_POI_MITTE='1'; Rnd 'v9wsa' @($env:CAMS -split ';') }
if($sel -eq 'aussen'){ $env:LS_POI_MITTE='1'; Rnd 'v9aussen' @($env:CAMS -split ';') }
