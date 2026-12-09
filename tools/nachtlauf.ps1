# Nachtlauf L11 (docs/LEISTUNG.md, docs/TESTWERKZEUGE.md): Bot spielt die Testwelt mehrere Spieltage inkl. Hordennacht,
# misst FPS/p99/Ruckler je Spieltag und legt morgens tests\results\nachtlauf\<Datum>\NACHTLAUF.md + KURZ.txt ab.
#   powershell -ExecutionPolicy Bypass -File tools\nachtlauf.ps1 [-Tage 3] [-Tagesminuten 20] [-Aktualisieren] [-Discord]
# -Aktualisieren: vorher git pull (nur vorspulen). Gespielt wird der Release-Export builds\LordSurvival.exe (Ober-QS P-Release:
# Debug-Werte sind nur Vorabhinweise); er wird wie in Aktualisieren.bat neu exportiert, wenn der Stand neu ist oder er fehlt. -Discord: Kurzfassung als „[Nachtlauf – ungeprüft]“ an Discord.
# Der Lauf nutzt einen eigenen Datenordner (_nachtlauf_daten), damit Lords Spielstände und „Weiterspielen“ unberührt bleiben.
# Während des Laufs fragt dieses Skript NICHTS ab (keine Get-Process-Schleife: Messstörung LP-13), es wartet nur auf das Ende.
# Sparregel: Hat sich der Stand (git HEAD) seit dem letzten fertigen Lauf nicht geändert, wird übersprungen (-Immer erzwingt den Lauf).
param([int]$Tage = 3, [double]$Tagesminuten = 20, [switch]$Aktualisieren, [switch]$Discord, [switch]$Immer)
$ErrorActionPreference = 'Stop'
$pullWarnung = ''
$wurzel = Split-Path -Parent $PSScriptRoot
Set-Location $wurzel
$protokoll = Join-Path $wurzel 'tests\results\nachtlauf\nachtlauf_skript.log'
New-Item -ItemType Directory -Force -Path (Split-Path $protokoll) | Out-Null
function Log($t) { $z = "{0} {1}" -f (Get-Date -Format 'yyyy-MM-dd HH:mm:ss'), $t; Add-Content -Path $protokoll -Value $z; Write-Output $z }

$godot = Get-ChildItem -Path (Join-Path $wurzel 'tools\godot') -Recurse -Filter 'Godot_v4.7.2-stable_mono_win64_console.exe' -ErrorAction SilentlyContinue | Select-Object -First 1
if (-not $godot) { $godot = Get-ChildItem -Path (Join-Path $wurzel 'tools\godot') -Recurse -Filter 'Godot_v4.7.2-stable_mono_win64.exe' -ErrorAction SilentlyContinue | Select-Object -First 1 }
if (-not $godot) { Log 'FEHLER: Godot in tools\godot nicht gefunden.'; exit 1 }

if ($Aktualisieren) {
    Log 'git pull --ff-only ...'
    # git schreibt normale Meldungen („From https://…“) auf stderr; unter 'Stop' bricht PowerShell 5.1 sonst ab
    $ErrorActionPreference = 'Continue'
    & git pull --ff-only 2>&1 | ForEach-Object { Log "$_" }
    $pullCode = $LASTEXITCODE
    $ErrorActionPreference = 'Stop'
    if ($pullCode -ne 0) { $pullWarnung = "WARNUNG: git pull fehlgeschlagen (Code $pullCode), getestet wurde der vorhandene (ggf. alte) Stand."; Log $pullWarnung }
}

$standDatei = Join-Path $wurzel 'tests\results\nachtlauf\letzter_stand.txt'
$ErrorActionPreference = 'Continue'
$stand = ((& git rev-parse HEAD 2>$null) | Select-Object -First 1)
$ErrorActionPreference = 'Stop'
if (-not $Immer -and $stand -and (Test-Path $standDatei) -and ((Get-Content $standDatei -Raw).Trim() -eq $stand.Trim())) {
    Log "Übersprungen: Stand $stand wurde schon getestet (kein neuer main-Stand)."
    if ($pullWarnung -and $Discord) { & powershell -NoProfile -ExecutionPolicy Bypass -File (Join-Path $PSScriptRoot 'discord_text.ps1') -Text "[Nachtlauf – ungeprüft] $(Get-Date -Format 'dd.MM. HH:mm'): übersprungen. $pullWarnung" -Name 'LordSurvival Nachtlauf' | ForEach-Object { Log "$_" } }
    exit 0
}

# Release-Export (wie Aktualisieren.bat [2/3]+[3/3]: Import und Export je bis zu 3 Versuche)
$exe = Join-Path $wurzel 'builds\LordSurvival.exe'
$exportStand = Join-Path $wurzel 'builds\nachtlauf_export_stand.txt'
$neuExport = -not (Test-Path $exe) -or -not (Test-Path $exportStand) -or ((Get-Content $exportStand -Raw).Trim() -ne "$stand".Trim())
if ($neuExport) {
    $ErrorActionPreference = 'Continue'   # Godot schreibt beim Import/Export auf stderr
    New-Item -ItemType Directory -Force -Path (Join-Path $wurzel 'builds') | Out-Null
    $spiel = Join-Path $wurzel 'game'
    for ($v = 1; $v -le 3; $v++) { Log "Import (Versuch $v) ..."; & $godot.FullName --headless --path $spiel --import *> $null; if ($LASTEXITCODE -ge 0) { break } }
    if (Test-Path $exe) { Remove-Item $exe -Force }
    for ($v = 1; $v -le 3 -and -not (Test-Path $exe); $v++) { Log "Release-Export (Versuch $v) ..."; & $godot.FullName --headless --path $spiel --export-release 'Windows Desktop' $exe *> $null }
    if (-not (Test-Path $exe)) { Log 'FEHLER: Release-Export fehlgeschlagen, kein Nachtlauf.'; exit 1 }
    Set-Content -Path $exportStand -Value "$stand".Trim() -Encoding ASCII
    $ErrorActionPreference = 'Stop'
}

$daten = Join-Path $wurzel '_nachtlauf_daten'
New-Item -ItemType Directory -Force -Path $daten | Out-Null
$version = (& powershell -NoProfile -ExecutionPolicy Bypass -File (Join-Path $PSScriptRoot 'aktualisieren_hilfe.ps1') -Version)
$vorher = Get-ChildItem (Join-Path $wurzel 'tests\results\nachtlauf') -Directory -ErrorAction SilentlyContinue | ForEach-Object { $_.FullName }
$grenzeMin = [int]($Tage * $Tagesminuten * 1.5 + 20)
Log "Start Nachtlauf $version, $Tage Tage à $Tagesminuten min, Abbruch nach $grenzeMin min"
$alt = $env:APPDATA; $env:APPDATA = $daten
try {
    $p = Start-Process -FilePath $exe -ArgumentList @('--', '--nachtlauf', '--tage', $Tage, '--tagesminuten', $Tagesminuten.ToString([Globalization.CultureInfo]::InvariantCulture)) -PassThru -WindowStyle Normal
    $fertig = $p.WaitForExit($grenzeMin * 60 * 1000)
    if (-not $fertig) { $p.Kill(); $code = 'HÄNGT (abgebrochen nach ' + $grenzeMin + ' min)' } else { $code = $p.ExitCode }
} finally { $env:APPDATA = $alt }

$ordner = Get-ChildItem (Join-Path $wurzel 'tests\results\nachtlauf') -Directory | Where-Object { $vorher -notcontains $_.FullName } | Sort-Object Name -Descending | Select-Object -First 1
$bericht = if ($ordner) { Join-Path $ordner.FullName 'NACHTLAUF.md' } else { $null }
$sauber = $bericht -and (Test-Path $bericht) -and (Select-String -Path $bericht -Pattern 'Stand: ENDE' -Quiet)
$ergebnis = if ($code -eq 0 -and $sauber) { 'OK' } elseif ($code -eq 2 -and $sauber) { 'FEHLERBERICHTE' } elseif ($code -eq 0) { 'VORZEITIG BEENDET' } else { 'ABSTURZ' }   # Code 0 ohne „Stand: ENDE“ = Spiel geschlossen, kein Absturz
if ($ergebnis -eq 'ABSTURZ') {
    $neueste = Get-ChildItem (Join-Path $wurzel 'fehlerberichte') -Directory -ErrorAction SilentlyContinue | Sort-Object Name -Descending | Select-Object -First 5 | ForEach-Object { '- ' + $_.Name }
    $zusatz = "`n## ABSTURZ`n`nDas Spiel endete mit Code $code, bevor der Lauf fertig war. Neueste Fehlerberichte:`n" + ($neueste -join "`n") + "`n"
    if ($bericht -and (Test-Path $bericht)) { Add-Content -Path $bericht -Value $zusatz -Encoding UTF8 }
    else { $ordner = New-Item -ItemType Directory -Force -Path (Join-Path $wurzel ("tests\results\nachtlauf\{0}_absturz" -f (Get-Date -Format 'yyyy-MM-dd_HHmm'))); $bericht = Join-Path $ordner.FullName 'NACHTLAUF.md'; Set-Content -Path $bericht -Value ("# Nachtlauf $version`n" + $zusatz) -Encoding UTF8 }
}

# Kurzfassung (eine Zeile je Phase) für den Morgen und für Discord
$phasen = if (Test-Path $bericht) { Select-String -Path $bericht -Pattern '^\| (tag\d+|hordennacht) \|' | ForEach-Object { $s = $_.Line.Split('|'); "{0}: Ø {1} FPS, p99 {2} ms, max {3} ms, {4}" -f $s[1].Trim(), $s[3].Trim(), $s[4].Trim(), $s[6].Trim(), $s[9].Trim() } } else { @() }
$fehlerZeile = if (Test-Path $bericht) { (Select-String -Path $bericht -Pattern '^- Fehlerberichte:' | Select-Object -First 1).Line } else { '' }
$botZeile = if (Test-Path $bericht) { (Select-String -Path $bericht -Pattern '^- Bot:' | Select-Object -First 1).Line } else { '' }
$kurz = "[Nachtlauf – ungeprüft] $version, $(Get-Date -Format 'dd.MM. HH:mm'): $ergebnis`n" + ($phasen -join "`n") + "`n$fehlerZeile`n$botZeile" + $(if ($pullWarnung) { "`n$pullWarnung" } else { '' })
Set-Content -Path (Join-Path (Split-Path $bericht) 'KURZ.txt') -Value $kurz -Encoding UTF8
Log "Ende: $ergebnis (Code $code), Bericht $bericht"
if ($stand) { Set-Content -Path $standDatei -Value $stand.Trim() -Encoding ASCII }
if ($Discord) { & powershell -NoProfile -ExecutionPolicy Bypass -File (Join-Path $PSScriptRoot 'discord_text.ps1') -Text $kurz -Name 'LordSurvival Nachtlauf' | ForEach-Object { Log $_ } }
exit 0
