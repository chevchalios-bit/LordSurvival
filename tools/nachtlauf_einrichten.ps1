# Richtet den Nachtlauf als geplante Windows-Aufgabe ein (einmalig ausführen). Standard: jede Nacht 3:00 Uhr,
# holt vorher den neuesten Stand, schickt die Kurzfassung an Discord. Der PC wacht dafür aus dem Ruhezustand auf.
#   powershell -ExecutionPolicy Bypass -File tools\nachtlauf_einrichten.ps1 [-Uhrzeit 03:00] [-Tage 3] [-Tagesminuten 20]
# Entfernen: Unregister-ScheduledTask -TaskName "LordSurvival Nachtlauf" -Confirm:$false
param([string]$Uhrzeit = '03:00', [int]$Tage = 3, [double]$Tagesminuten = 20)
$script = Join-Path $PSScriptRoot 'nachtlauf.ps1'
$arg = "-NoProfile -ExecutionPolicy Bypass -File `"$script`" -Tage $Tage -Tagesminuten $Tagesminuten -Aktualisieren -Discord"
$action = New-ScheduledTaskAction -Execute 'powershell.exe' -Argument $arg -WorkingDirectory (Split-Path -Parent $PSScriptRoot)
$trigger = New-ScheduledTaskTrigger -Daily -At $Uhrzeit
$settings = New-ScheduledTaskSettingsSet -WakeToRun -StartWhenAvailable -ExecutionTimeLimit (New-TimeSpan -Hours 4) -DontStopIfGoingOnBatteries -AllowStartIfOnBatteries
Register-ScheduledTask -TaskName 'LordSurvival Nachtlauf' -Action $action -Trigger $trigger -Settings $settings -Description 'Bot spielt die Testwelt, Bericht in tests\results\nachtlauf' -Force | Out-Null
Write-Host "Eingerichtet: Nachtlauf täglich um $Uhrzeit ($Tage Spieltage à $Tagesminuten min). Bericht: $(Split-Path -Parent $PSScriptRoot)\tests\results\nachtlauf\"
