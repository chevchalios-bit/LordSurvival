# QS Lauf 18.12.2026 (f) - Alt-Referenz BB2/BB4 (Master v19 Kap. 13d)

Bilder und Tabelle: `docs/qs/alt_referenz_bb2/` (13 x `ls_block_<id>_heil.jpg`, `REFERENZ.md`). Alle 13 Bilder angesehen (Kontaktbogen): Bloecke frontal, korrekt am Boden, Figur 1,80 m (orange Kapsel) daneben, Masse sichtbar plausibel. Keine Noten vergeben (Referenzaufnahmen, kein Abnahmebild).

## Erledigt
- Aufgabe 1: 13 alte IDs gefunden (GLB nur in `I:\LordSurvival\_neue_bloecke\welle*` und `game/assets/poi_glb/bloecke/` auf main), in den Worktree unter `game/assets/_alt1812/bb2ref/` kopiert (untracked, nicht gepusht), Import 12:30-12:49 (19 min, nicht 13), Buehne um `figx` (Kapselfigur) erweitert (Lauf0030Buehne.cs untracked), Render 19 s. Gepusht auf `claude/bloecke-katalog-anmeldung` (1ee8b53fd).
- Zustaende: fuer diese IDs gibt es weder zerstoert noch verwittert; nur heil gerendert. Clips open/close existieren bei 9 IDs, nicht gerendert.
- Texturquelle: nur Welle 2 (tresortuer, zellentuer, scherengitter, kellertuer_doppel) laut LIZENZEN.json Poly Haven CC0; alle anderen Mischung Fab/CC0, Satz unbelegt (Fab-Anteil moeglich). Deshalb KEINE GLB im Repo.
- Hinweis Index: `masse_m` im Index weicht bei mehreren IDs von der GLB-Box ab (z. B. tresortuer 1x2x0,6 gegen 1,31x2,22x0,49; rollladen_tuer T 1,0 gegen 0,27; doppeltuer_laden T 2,0 gegen 0,21; bodenluke H 1,0 gegen 0,16). Fuer Masstab-QS pruefen.

## NICHT erledigt
- Aufgabe 2 (BB3 eef201c8 einmischen, Clips Aktenschrank/Stahlkiste open) und Aufgabe 3 (BB2 443295f0, NeueBloeckeTest 56/56): keine Zeit (Import allein 19 min, Ende 13:10). Probelauf des BB3-Merges (nur Versuch, wieder abgebrochen mit `git merge --abort`): Konflikte in `zugaenge_bb3.json` (content), `tools/blockbau/vorab_ausnahmen.json` und `vorab_pruefung.py` (add/add), wie erwartet. Checkout von `lauf/buendel-1812e` im Worktree scheitert, solange untracked `.import`-Dateien (z. B. `bb2/tex/cf0c92ddc0d91062.jpg.import`) im Weg liegen; vorher sichern/verschieben.
- Tests: keine gelaufen (kein Godot-Testlauf).

## A/G/M/P/V
A: Referenz ohne Spielwelt (Wiese). G/M: Masse aus GLB-Boxen und Index, Abweichungen s. o. P: Leistung nicht gemessen. V: kein Vorher/Nachher (reine Altbestandsaufnahme).
