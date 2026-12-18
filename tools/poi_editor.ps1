# Startet den POI-Editor (Stufe 3, docs/POI_PREFAB_FORMAT.md). Aufruf: powershell -ExecutionPolicy Bypass -File tools\poi_editor.ps1 [-Datei pfad.lspoi.json] [-NoBuild] [-Godot Pfad]
param([string]$Datei = "", [switch]$NoBuild, [string]$Godot = "")
$root = Split-Path -Parent $PSScriptRoot
if (-not $Godot) {
  $Godot = Get-ChildItem -Path "$root\tools\godot","I:\Godot","C:\Godot","$env:USERPROFILE\Downloads" -Recurse -Filter "Godot_v4*mono*win64.exe" -ErrorAction SilentlyContinue | Where-Object { $_.Name -notmatch "console" } | Select-Object -First 1 -ExpandProperty FullName
}
if (-not $Godot) { Write-Error "Godot .NET nicht gefunden. Pfad mit -Godot angeben."; exit 2 }
$args2 = @("--path", ".", "--", "--poi-editor")
if ($Datei) {
  $voll = (Resolve-Path -LiteralPath $Datei -ErrorAction SilentlyContinue)
  if (-not $voll) { Write-Error "Datei nicht gefunden: $Datei"; exit 2 }
  $args2 += $voll.Path
}
Push-Location "$root\game"
if (-not $NoBuild) {
  dotnet build | Out-Host
  if ($LASTEXITCODE -ne 0) { Pop-Location; Write-Error "Build fehlgeschlagen"; exit 1 }
}
& $Godot @args2
$code = $LASTEXITCODE
Pop-Location
exit $code
