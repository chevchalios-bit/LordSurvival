# QS_CHECK – Block-Bauer: neue Blöcke im Spielkatalog anmelden

Branch `claude/bloecke-katalog-anmeldung` (Basis cf5555ba = main 8cef19bc + POI-Editor-Sicherung). Rolle: Block-Bauer, Glied 2 der Kette Planer → Block-Bauer → Gebäude-Bauer → Prüfer → Ober-QS.
Gelesen: CLAUDE.md, docs/wissen/MEMORY.md, docs/POI_PREFAB_FORMAT.md, Master v19 S19 und S21.

## Was geändert wurde
- `tools/neue_bloecke_index.py` erzeugt `game/assets/neue_bloecke/neue_bloecke.json` aus `_neue_bloecke\LORDSURVIVAL_BLOCK_MASTERKATALOG.json`: nur Typen baublock/zaun/schiene/bunker, deren GLB auf dem PC liegt. **256 Teile** (212 baublock, 26 schiene, 14 zaun, 4 bunker), keine Billboards/Embleme, keine Doppel-IDs, Maße 0,12 bis 6,21 m. ID = Dateiname ohne Endung (stabil), Pivot unten Mitte, 1 Block = 1 m.
- `DekoModelle.Load()` liest zusätzlich diesen zweiten Index (nur `teile`, kein `poi_namen`); Doppel-IDs: Hauptindex gewinnt. Neu: `NeueBloeckeIds()`, `IstVorhanden(id)`. Fehlt die GLB im Spielprojekt, geben Place/PlaceId still null zurück.
- Dadurch stehen alle 256 als `dm:<id>` im POI-Katalog (`docs/poi_katalog.json`: nur Ergänzungen, 1536 Zeilen hinzu, 0 entfernt) und der Prüfer nimmt sie an.
- Test `NeueBloeckeTest` (3 Fälle) im TestRunner.

## Platz / GLB-Kopie (Entscheidung)
- Die 256 GLBs wiegen **5,8 GB** (einzelne bis 79 MB). Freier Platz auf I: 98 GB, aber Regel „> 1 GB nicht kopieren“. **Nicht kopiert, nicht eingecheckt**; `.gitignore` schließt `game/assets/neue_bloecke/*.glb` (+ .import, Texturen) aus. Der Index steht im Git, die GLBs bleiben unter `_neue_bloecke\`.
- Folge: im Spiel rendert `dm:<neue id>` noch nichts (null), Planung und Prüfer funktionieren. Zum Rendern braucht es später eine Auswahl (Gebäude-Bauer meldet, welche Blöcke er wirklich nutzt) und eine Kopie dieser Teilmenge mit Texturverkleinerung.

## A, G, M, P, V
- **A (Aufgabe):** erfüllt bis auf die GLB-Kopie (Regel oben).
- **G (Gelände/Welt):** keine Änderung der Weltgenerierung. Höhen-Hash LORD-16 `688820064B7DFA60` mit und ohne Index gleich; PoiBlocksTest/LandscapeOldWorldTest liefern mit und ohne Index dieselben Werte (`ls-gen-3.0` Hash `80132D62BE0642D5`, 2.5 `28A3D1D9257B409A`, 2.0 `DE448B7947810C36`, 1.9 `7C970C7CD697C253`). Beide Tests sind auf diesem PC schon vorher rot (Windows/Linux-Abweichung, bekannt), hier nicht weiter verändert.
- **M (Maßstab):** Maße 1:1 aus dem Masterkatalog (1 Block = 1 m), nichts skaliert.
- **P (Leistung):** Laufzeit: einmaliges Lesen einer 256-Zeilen-JSON beim ersten Deko-Zugriff (Dictionary-Einträge), danach keine Belegung je Bild, keine Änderung an Rendering. Vorher/nachher gemessen nur über Testlaufzeit SeedDeterminism: Erzeugung 3900 ms ohne, 3794 ms mit Index (im Rauschen). Release-Messung nicht nötig: kein Pfad pro Bild berührt.
- **V (Vollständigkeit/Verbote):** nur Gratis-Quellen (Katalog, Lizenzen unverändert), nichts gelöscht, kein Force-Push, nichts nach main.

## Tests (Worktree, frischer Import)
- `NeueBloeckeTest` 3/3 grün (256 Teile; fehlende GLB wird ignoriert; `dm:` im Katalog und im Prüfer).
- `PoiPrefabTest` Gruppe: 35 grün, **2 rot, vorbestehend und nicht von mir**: „POI-Editor: aus Plan exportieren“ (`docs/poi_plaene` fehlt im Git, nur auf dem PC ungetrackt) und „POI-Editor fest im Spiel“ (`poi_editor.tscn` ungetrackt). Beide gehören zur ungesicherten PC-Arbeit.
- Volle Suite (~16 min) nicht gelaufen; Auftrag: nur betroffene Tests, volle Suite einmal am Ende (Ober-QS).

## Master-Abgleich
- **S19:** „Die Datei `_billboards\LORE_FIRMEN_MARKEN.md` … ist ab sofort verbindliche Welt- und Gebäude-Lore“ – Lore wurde nicht angefasst; Blöcke tragen nur Katalogdaten, keine neuen Firmen/Namen.
- **S21:** „Reine Zusatzdateien: `ls-gen-3.0` bleibt unverändert.“ – eingehalten (Hash vorher/nachher gleich); `dm:` ist als Deko-Teil im ls-poi-Format vorgesehen.

## Lücke für den Planer
- Welle 14 (Vordächer/Markisen, `welle14_fassade_vordach_markise`, `remaster_w14_*`) liegt als GLB auf dem PC, steht aber **nicht** im Masterkatalog und damit nicht im Index. Katalog nachpflegen, dann Skript neu laufen lassen.
