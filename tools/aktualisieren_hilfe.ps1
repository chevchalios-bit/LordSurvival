# Helfer für Aktualisieren.bat (Lord 8.12.: klare Meldung am Ende, Spielstände sichern, Änderungen an Discord).
#   -Sichern      Spielstände aus %APPDATA%\Godot\app_userdata\LordSurvival\saves nach backups\spielstaende\<Zeit> kopieren (letzte 10 bleiben)
#   -Version      gibt die Spielversion aus game\src\Main.cs aus
#   -Aenderungen  zeigt „Neu in <Version>“ aus game\data\aenderungen.md und schickt es einmal je Version an Discord
param([switch]$Sichern, [switch]$Version, [switch]$Aenderungen)
$ErrorActionPreference = 'Stop'
$wurzel = Split-Path -Parent $PSScriptRoot

function SpielVersion {
    $z = Select-String -Path (Join-Path $wurzel 'game\src\Main.cs') -Pattern 'public const string Version = "([^"]+)"' | Select-Object -First 1
    if ($z) { return $z.Matches[0].Groups[1].Value } else { return '?' }
}

if ($Sichern) {
    $saves = Join-Path $env:APPDATA 'Godot\app_userdata\LordSurvival\saves'
    if (-not (Test-Path $saves) -or -not (Get-ChildItem $saves -Recurse -File -ErrorAction SilentlyContinue | Select-Object -First 1)) { Write-Output 'Keine Spielstände vorhanden, nichts zu sichern.'; exit 0 }
    $ziel = Join-Path $wurzel ("backups\spielstaende\{0}_{1}" -f (SpielVersion), (Get-Date -Format 'yyyyMMdd_HHmmss'))
    New-Item -ItemType Directory -Force -Path $ziel | Out-Null
    Copy-Item -Path (Join-Path $saves '*') -Destination $ziel -Recurse -Force
    Get-ChildItem (Join-Path $wurzel 'backups\spielstaende') -Directory | Sort-Object CreationTime -Descending | Select-Object -Skip 10 | Remove-Item -Recurse -Force
    Write-Output "Spielstände gesichert nach $ziel"
    exit 0
}

if ($Version) { Write-Output (SpielVersion); exit 0 }

if ($Aenderungen) {
    $v = SpielVersion
    $datei = Join-Path $wurzel 'game\data\aenderungen.md'
    if (-not (Test-Path $datei)) { exit 0 }
    $zeilen = [System.IO.File]::ReadAllLines($datei, [System.Text.Encoding]::UTF8)
    $start = -1
    for ($i = 0; $i -lt $zeilen.Count; $i++) { if ($zeilen[$i].StartsWith('## ') -and $zeilen[$i].Contains($v)) { $start = $i; break } }
    if ($start -lt 0) { Write-Output "Für Version $v steht noch nichts im Änderungsprotokoll."; exit 0 }
    $punkte = @()
    for ($i = $start + 1; $i -lt $zeilen.Count -and -not $zeilen[$i].StartsWith('## '); $i++) { if ($zeilen[$i].Trim()) { $punkte += $zeilen[$i].Trim() -replace '^- ', '• ' } }
    Write-Output "Neu in ${v}:"
    $punkte | ForEach-Object { Write-Output "  $_" }
    # einmal je Version an Discord (Merkliste in _geheim, nicht im Repo)
    $merk = Join-Path $wurzel '_geheim\discord_versionen.txt'
    $gesendet = if (Test-Path $merk) { Get-Content $merk } else { @() }
    if ($gesendet -contains $v) { exit 0 }
    $text = "**Neue Version $v**`n" + ($punkte -join "`n")
    & powershell -NoProfile -ExecutionPolicy Bypass -File (Join-Path $PSScriptRoot 'discord_text.ps1') -Text $text -Name 'LordSurvival Versionen'
    if ($LASTEXITCODE -eq 0) { Add-Content -Path $merk -Value $v }
    exit 0
}
