#!/usr/bin/env bash
# Nachtlauf L11 in der Cloud (Linux, ohne Grafikkarte): prüft Stabilität und Fehler, FPS sind hier nicht aussagekräftig.
#   tools/nachtlauf.sh [TAGE] [TAGESMINUTEN]     (Godot 4.7.2 mono als „godot“ im PATH, vorher dotnet build + --import in game/)
set -u
WURZEL="$(cd "$(dirname "$0")/.." && pwd)"
TAGE="${1:-3}"; MIN="${2:-20}"
export XDG_DATA_HOME="$(mktemp -d /tmp/ls_nachtlauf_XXXX)"   # eigener Datenordner (Beta-Tester: parallele Läufe teilen sonst user://)
GRENZE=$(python3 -c "print(int(($TAGE*$MIN*1.5+20)*60))")
cd "$WURZEL/game"
timeout "$GRENZE" godot --headless --path . -- --nachtlauf --tage "$TAGE" --tagesminuten "$MIN" > /tmp/ls_nachtlauf.log 2>&1
CODE=$?
BERICHT="$(ls -td "$WURZEL"/tests/results/nachtlauf/*/ 2>/dev/null | head -1)NACHTLAUF.md"
if [ $CODE -ne 0 ] && [ $CODE -ne 2 ] || ! grep -q "Stand: ENDE" "$BERICHT" 2>/dev/null; then
  { echo; echo "## ABSTURZ"; echo; echo "Das Spiel endete mit Code $CODE. Log-Ende:"; echo '```'; tail -40 /tmp/ls_nachtlauf.log; echo '```'; } >> "$BERICHT"
  echo "Nachtlauf: ABSTURZ (Code $CODE), $BERICHT"; exit 1
fi
echo "Nachtlauf: $([ $CODE -eq 0 ] && echo OK || echo FEHLERBERICHTE), $BERICHT"
