# CLAUDE.md – LordSurvival

Stand 11.12.2026. Gilt für jede Arbeit in diesem Ordner. Was Lord im Gespräch sagt, geht vor.

## Wissen aus den Claude-Threads (verbindlich)
`docs/wissen/MEMORY.md` ist der **Einstieg**: Dort stehen die **festen Lord-Regeln**, sie sind verbindlich und gehen jeder eigenen Annahme vor. Danach `docs/wissen/README.md` (Übersicht der kopierten Rollen- und Stand-Dateien, mit Fallen und Merge-Regeln). Bei Widerspruch gilt Lords aktuelle Aussage vor diesen Dateien.

## Zuerst lesen (in dieser Reihenfolge)
1. `docs/STAND_11-12.md` – was seit 10.12. dazukam, **nächste Schritte nach Priorität**; danach `docs/STAND_10-12.md` für Orte, Befehle, Regeln
2. `docs/LordSurvival_Master_v20.txt` – verbindliches Masterdokument (Lord 17.12.; v19 bleibt als Vorgänger erhalten); vor jedem Feature das Kapitel lesen
3. `docs/ROADMAP.md`
4. `docs/BAUANLEITUNG.md` – für alles an Gebäuden und POIs (Musterhaus ist das Muster)

**Suchen statt ganze Dateien lesen:** erst `grep -i <stichwort> docs/REGISTER.md` (Stichwort → `Datei:Zeile`, auch ohne Umlaute, z. B. „Wandstaerke“), dann nur diese Stelle lesen. Das Register ist erzeugt (`python tools/register.py`, prüfen mit `--check`), nur ein Wegweiser; es gilt weiter der Quelltext der Regel.

Danach **selbstständig** mit dem obersten offenen Punkt aus `STAND_11-12.md` Abschnitt 4 weitermachen. Lord nur fragen, wenn eine Entscheidung sein Ziel ändert oder ein Schritt nicht rückgängig zu machen ist (Löschen, Kauf, Nachricht nach außen).

## Grundregeln
- Immer **Deutsch** schreiben (Code-Bezeichner dürfen englisch bleiben). Kurz melden: fertig, blockiert oder Frage.
- **Nur Gratis-Assets**, nichts kaufen. Privatprojekt ohne Veröffentlichung; rote Lizenzen markieren (`docs/LIZENZEN.md`).
- Löschen nur mit Lords Okay. Kein Force-Push, nie Verlauf umschreiben. Connectors nur mit Lords Okay. `_geheim\` nie lesen oder einchecken. 7 Days to Die selbst nicht anfassen.
- Vorbilder in dieser Rangfolge: Lord > Undead Legacy > 7 Days to Die. Eigene Modelle, Texte und Audio, nichts 1:1.

## Arbeitsablauf
- Eigener Branch `claude/<thema>` von aktuellem `main`. Commit nennt das Master-Kapitel. Jede neue Funktion bekommt einen Test.
- Nach Branch-Wechsel oder neuen Assets: `--import` und `dotnet build` (siehe STAND Abschnitt 2).
- Vor dem Merge auf main: frischer Import, **volle Suite grün** (`-- --test`, zuletzt 259/259), bei Welt/POI zusätzlich Rauchtest (`-- --smoke`).
- Jede Abgabe hat eine `QS_CHECK.md` mit A, G, M, P „Leistung“ (vorher/nachher), V und Master-Abgleich. Optik und Gebäude immer mit **Vorher/Nachher-Spielbildern** und **7-Days-Vergleich**.
- `.import` (Godot-Standard mit uid) einchecken, `.uid` und `tests/results/` nicht.

## Technik in einem Satz je Punkt
- **Leistung:**
  - Ziel 143 echte FPS (Lord 17.12.) mit Endgrafik in der Hordennacht mit ≥ 100 Zombies.
  - Kein Bild über 13,99 ms (Prüfregel R).
  - 0 B Speicherbelegung je Bild.
  - Budgets in `docs/LEISTUNG.md`; Messungen nur im Release-Build.
  - Lords PC: 1× täglich gebündelt plus 3-Uhr-Nachtlauf.
- **Bauen:**
  - Gebäude, Brücken und Händler nur aus Blöcken.
  - Straßen sind Geländetextur.
  - Gebäude und Grundstücke stehen eben, das Gelände bildet Böschungen.
  - Nicht steril (`poi/GEGEN_STERIL.md`).
  - Kamine verdecken keine Fenster oder Türen.
- **Maßstab:**
  - Block 1 m, Spieler 1,80 m.
  - Geschoss 4 Blöcke (3 licht + 1 Decke).
  - Möbelraster laut `docs/MOEBEL_RASTER.md`.
  - Kamin mit 1×1-Feuerzelle.
- **Welt:**
  - Alte Seeds bleiben bit-gleich (Hash-Tests); Änderungen nur in einer neuen `ls-gen`-Version.
  - Große Vielfalt je Seed; gleiche Gebäude nie nah beieinander.
- **Optik:** wie 7 Days, nur realistischer (überwuchert, viel Streugut); Zielbilder `referenz/optik_ziel/`.
