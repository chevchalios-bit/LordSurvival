# Richtet die 15-Minuten-Sicherung als geplante Windows-Aufgabe ein (einmalig ausführen).
# Entfernen: Unregister-ScheduledTask -TaskName "LordSurvival Sicherung" -Confirm:$false
param([string]$Zweitlaufwerk = "")
$script = Join-Path $PSScriptRoot "sicherung.ps1"
$arg = "-NoProfile -WindowStyle Hidden -ExecutionPolicy Bypass -File `"$script`""
if ($Zweitlaufwerk) { $arg += " -Zweitlaufwerk `"$Zweitlaufwerk`"" }
$action = New-ScheduledTaskAction -Execute "powershell.exe" -Argument $arg
$trigger = New-ScheduledTaskTrigger -Once -At (Get-Date) -RepetitionInterval (New-TimeSpan -Minutes 15)
Register-ScheduledTask -TaskName "LordSurvival Sicherung" -Action $action -Trigger $trigger -Description "Versioniert I:\LordSurvival alle 15 Minuten" -Force | Out-Null
Write-Host "Eingerichtet: Sicherung alle 15 Minuten. Protokoll: $(Split-Path -Parent $PSScriptRoot)\backups\sicherung.log"
