# Schickt eine reine Textnachricht (ohne Bild) an den Discord-Kanal LordSurvival.
#   powershell -ExecutionPolicy Bypass -File tools\discord_text.ps1 -Text "Nachricht" [-Name "LordSurvival Nachtlauf"]
#   Trockenlauf: vorher `$env:LS_DISCORD_TROCKEN = '1'`
# Die Webhook-URL steht nur in <Projekt>\_geheim\discord_webhook.txt (nie im Repo). Fehlt sie, passiert nichts (Code 3).
param(
    [Parameter(Mandatory = $true)][string]$Text,
    [string]$Name = 'LordSurvival'
)
$ErrorActionPreference = 'Stop'
# Trockenlauf (Tests): LS_DISCORD_TROCKEN=1 zeigt nur, was gesendet würde, und endet mit Code 4 (zählt nicht als gesendet)
if ($env:LS_DISCORD_TROCKEN -eq '1') { Write-Output "TROCKENLAUF, nicht gesendet ($Name):"; Write-Output $Text; exit 4 }
$wurzel = Split-Path -Parent $PSScriptRoot
$geheim = Join-Path $wurzel '_geheim\discord_webhook.txt'
if (-not (Test-Path $geheim)) { Write-Output "Kein Discord-Webhook eingerichtet ($geheim), nichts gesendet."; exit 3 }
$url = (Get-Content -Raw $geheim).Trim()
if ($url -notmatch '^https://(discord\.com|discordapp\.com)/api/webhooks/') { throw 'Webhook-URL sieht falsch aus.' }
if ($Text.Length -gt 1990) { $Text = $Text.Substring(0, 1985) + ' ...' }
$payload = @{ username = $Name; content = $Text; allowed_mentions = @{ parse = @() } } | ConvertTo-Json -Compress -Depth 4
$tmp = [System.IO.Path]::GetTempFileName()
[System.IO.File]::WriteAllText($tmp, $payload, (New-Object System.Text.UTF8Encoding($false)))
try {
    for ($versuch = 1; $versuch -le 5; $versuch++) {
        $antwort = (& curl.exe -sS -w "`n%{http_code}" -H 'Content-Type: application/json' --data-binary "@$tmp" "$url`?wait=true") -join "`n"
        $code = ($antwort -split "`n")[-1]
        if ($code -eq '200') { break }
        if ($code -eq '429') { Start-Sleep -Seconds (5 * $versuch); continue }
        throw "Discord antwortet mit $code"
    }
    if ($code -ne '200') { throw 'Discord bremst weiter (429).' }
    $id = ((($antwort -split "`n") | Select-Object -SkipLast 1) -join "`n" | ConvertFrom-Json).id
    $log = Join-Path $wurzel '_geheim\discord_gesendet.csv'
    Add-Content -Path $log -Value ("{0};{1};text" -f (Get-Date -Format s), $id)
    Write-Output "Gesendet: Nachricht $id"
} finally {
    Remove-Item $tmp -ErrorAction SilentlyContinue
}
