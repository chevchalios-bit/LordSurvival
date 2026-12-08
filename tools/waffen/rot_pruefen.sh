#!/bin/sh
# Listet alle ROT markierten Dateien (nur privat) und meldet fehlende Eintraege.
cd "$(dirname "$0")/../.." || exit 1
grep -v '^#' docs/LIZENZ_ROT.txt | while read -r f _; do
  [ -e "$f" ] && echo "ROT  $f" || echo "FEHLT $f"
done
# Dateien in Waffenordnern, die in keiner Liste stehen:
for f in $(find game/assets/waffen -type f ! -name '*.import' ! -name LIESMICH.md ! -name '*_werte.json'); do
  grep -q "^$f" docs/LIZENZ_ROT.txt || case "$f" in game/assets/waffen/scar/*|game/assets/waffen/ar181/*|game/assets/waffen/m4blockii/*) ;; # GELB, siehe LIZENZEN.md
    game/assets/waffen/makarov_pm/*|game/assets/waffen/revolver357/revolver357_anim_vorlage.json) ;; *) echo "UNGELISTET $f";; esac
done
