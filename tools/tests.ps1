# Führt die fensterlosen Tests aus (Kapitel 13c). Aufruf: powershell -ExecutionPolicy Bypass -File tools\tests.ps1 [-Godot Pfad]
param([string]$Godot = "")
$root = Split-Path -Parent $PSScriptRoot
if (-not $Godot) {
  $Godot = Get-ChildItem -Path "$root\tools\godot","I:\Godot","C:\Godot","$env:USERPROFILE\Downloads" -Recurse -Filter "Godot_v4*mono*win64.exe" -ErrorAction SilentlyContinue | Where-Object { $_.Name -notmatch "console" } | Select-Object -First 1 -ExpandProperty FullName
}
if (-not $Godot) { Write-Error "Godot .NET nicht gefunden. Pfad mit -Godot angeben."; exit 2 }
Push-Location "$root\game"
dotnet build | Out-Host
& $Godot --headless --path . --import | Out-Null
& $Godot --headless --path . -- --test
$code = $LASTEXITCODE
Pop-Location
Write-Host "Bericht: $root\tests\results\testbericht_M1.md"
exit $code
