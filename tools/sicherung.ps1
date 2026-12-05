# Sicherung alle 15 Minuten (Kapitel 13a). Versioniert geänderte Dateien mit git; ohne Änderung wird nur die Prüfung protokolliert.
# Zusätzlich: ZIP in backups\ (vom Quellstand ausgeschlossen) und optional Kopie auf zweitem Laufwerk.
param([string]$Zweitlaufwerk = "", [string]$Name = "")
$ErrorActionPreference = "Stop"
$root = Split-Path -Parent $PSScriptRoot
$log = Join-Path $root "backups\sicherung.log"
New-Item -ItemType Directory -Force -Path (Join-Path $root "backups") | Out-Null
$stamp = Get-Date -Format "yyyy-MM-dd HH:mm:ss"
function Log($t) { Add-Content -Path $log -Value "$stamp  $t" }

try {
  $free = (Get-PSDrive (Split-Path -Qualifier $root).TrimEnd(':')).Free
  if ($free -lt 2GB) { Log "WARNUNG: nur $([math]::Round($free/1GB,1)) GB frei"; Write-Warning "Wenig Speicherplatz" }

  if (Get-Command git -ErrorAction SilentlyContinue) {
    Push-Location $root
    if (-not (Test-Path ".git")) { git init -q -b main; git config user.name "LordSurvival Studio"; git config user.email "studio@lordsurvival.local" }
    git add -A
    $changes = git status --porcelain
    if ($changes) {
      $msg = if ($Name) { "Wiederherstellungspunkt: $Name" } else { "Automatische Sicherung $stamp" }
      git commit -q -m $msg
      if ($Name) { git tag -f ("punkt-" + ($Name -replace '[^A-Za-z0-9_-]','_')) | Out-Null }
      Log "versioniert: $msg ($((git rev-parse --short HEAD)))"
    } else { Log "geprüft, keine Änderung" }
    Pop-Location
  } else { Log "git fehlt: nur ZIP-Sicherung" }

  # ZIP nur bei Änderungen seit der letzten ZIP-Sicherung oder bei benanntem Punkt
  $zipDir = Join-Path $root "backups\zip"
  New-Item -ItemType Directory -Force -Path $zipDir | Out-Null
  $last = Get-ChildItem $zipDir -Filter *.zip -ErrorAction SilentlyContinue | Sort-Object LastWriteTime -Descending | Select-Object -First 1
  $newer = Get-ChildItem -Path "$root\game\src","$root\game\shaders","$root\docs" -Recurse -File | Where-Object { -not $last -or $_.LastWriteTime -gt $last.LastWriteTime }
  if ($Name -or $newer) {
    $zip = Join-Path $zipDir ("LordSurvival_" + (Get-Date -Format "yyyyMMdd_HHmm") + ".zip")
    $items = @("$root\game\src","$root\game\shaders","$root\game\scenes","$root\game\project.godot","$root\game\LordSurvival.csproj","$root\docs","$root\tools\sicherung.ps1","$root\tools\sicherung_einrichten.ps1","$root\tools\tests.ps1","$root\tests","$root\README.md")
    Compress-Archive -Path $items -DestinationPath $zip -Force
    Log "ZIP: $zip"
    # nur die 96 jüngsten automatischen ZIPs behalten (24 h), benannte Punkte bleiben über Git-Tags erhalten
    Get-ChildItem $zipDir -Filter *.zip | Sort-Object LastWriteTime -Descending | Select-Object -Skip 96 | Remove-Item -Force
    if ($Zweitlaufwerk) { Copy-Item $zip -Destination $Zweitlaufwerk -Force; Log "Kopie auf $Zweitlaufwerk" }
  }
} catch {
  Log "FEHLER: $($_.Exception.Message)"
  Write-Error $_
  exit 1
}
