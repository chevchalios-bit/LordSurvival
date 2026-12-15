$G='I:\LordSurvival\tools\godot\Godot_v4.7.2-stable_mono_win64\Godot_v4.7.2-stable_mono_win64_console.exe'
$O='I:\LordSurvival\_tankstelle\tools\v17\bilder'
New-Item -ItemType Directory -Force $O | Out-Null
Set-Location I:\LordSurvival\_tankstelle\game
$ErrorActionPreference='Continue'
$env:LS_POI='GasStation:Intakt'; $env:LS_POI_OHNE_FIGUR='1'
foreach($v in 'LS_POI_INNEN','LS_POI_MITTE','LS_POI_TANKFORM','LS_POI_SCHNITT','LS_TUER_ZU'){ Remove-Item "Env:$v" -ErrorAction SilentlyContinue }
foreach($f in ($env:FLAGS -split ',')){ if($f){ $kv=$f -split '='; Set-Item "Env:$($kv[0])" $kv[1] } }
$name=$env:NAME
$a=@('--rendering-driver','vulkan','--path','.','res://assets/materials/spiel_vorschau.tscn','--','--klasse','LordSurvival.World.PoiVorschau','--name',$name,'--nur-eigene','--ohne-gegenlicht','--aus',"$O\$name")
foreach($c in ($env:CAMS -split ';')){ if($c){$a+=@('--kamera',$c)} }
& $G @a 2>&1 | Select-String -Pattern 'FEHLER|ERROR|Exception|PoiVorschau innen|PoiVorschau Ma|PoiVorschau Rohbau|PoiVorschau:' | Select -First 20 | Out-File "$O\$name.log"






