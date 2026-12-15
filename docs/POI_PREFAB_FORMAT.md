# POI-Prefab-Format "ls-poi" v1

Stand 13.12.2026 (Stufe 1 des POI-Editors). Ein POI als Textdatei (JSON), damit Bots und der kommende POI-Editor Gebäude bauen können, ohne C# zu schreiben.
Code: `game/src/World/Poi/PoiPrefab.cs` (Format, Plan ⇄ Prefab), `PoiPrefabValidator.cs` (Prüfer), Test: `game/src/Tests/PoiPrefabTest.cs`.

## Größengrenze (Messung 7 Days to Die V2.6)

Alle `.tts`-Köpfe unter `Data/Prefabs` gelesen (nur lesend; 844 POIs, 58 RWG-Tiles, 97 Test-Prefabs, Kopf: Bytes 8–13 = X, Y (Höhe), Z als int16).

| Rang | Größte Grundfläche (POIs) | X × Z × Y |
|---|---|---|
| 1 | desert_town_blk_01 (Stadtblock) | 150 × 161 × 13 |
| 2 | perishton_tile_downtown_straight | 150 × 150 × 40 |
| 3 | perishton_city_blk_06 | 132 × 127 × 28 |
| 4/5 | diersville_city_blk_01 / _02 | 135 × 115 × 12 |

Höchste: skyscraper_01 (60 × 60 × **108**), skyscraper_03 (92), utility_celltower_01 (90), remnant_skyscraper_05 (82), factory_02 (78). Größtes Volumen: factory_02 (100 × 100 × 78), hospital_01 (100 × 100 × 64).
Einzelgebäude (ohne Stadtblöcke/Tiles) sind höchstens **100 × 100**. RWG-Tiles sind 150 × 150 (Höhe bis 44). Die Ordner `Test` (z. B. aaa_poi_sizes 389 × 313, aaa_skyscrapers Höhe 159) sind keine echten POIs und zählen nicht.

Gewählt (großzügig, `PoiPrefab`): **MaxWidth = 192, MaxDepth = 192, MaxHeight = 128**, dazu **MaxBelow = 32** Zellen unter y = 0 (Fundament/Keller).

## Koordinaten

- x: 0 … breite−1, z: 0 … tiefe−1, die **Haustür liegt an der +z-Seite** (wie alle Entwürfe, siehe PlanDrehung).
- y = 0 ist die Fußbodenhöhe (Plan.Yg); Fundament y < 0, Obergeschosse y > 0. Eine Zelle = 1 m.
- Positionen (Kisten, Türblätter, Deko …) sind Fließkommazahlen in denselben Achsen (Zellmitte = x + 0,5).
- Beim Einbau dreht `ToPlan(x0, yg, z0, doorSide)` das Prefab in 90°-Schritten auf die Türseite der Weltseite (0 −z, 1 +x, 2 +z, 3 −x); `FromPlan(plan, doorSide)` dreht zurück.

## Dateiaufbau

```json
{
  "format": "ls-poi", "version": 1,
  "name": "Mini", "autor": "bot", "art": "House", "beschreibung": "…",
  "planDatei": "docs/poi_plaene/02_birkenhof.md", "einmalig": false, "werbetafeln": ["bb_19"], "tags": ["hof"],   // optional, siehe Planverknüpfung
  "zustand": "Intakt",                       // Zustand, in dem gezeichnet (Intakt | Zerstoert | Ruine)
  "zustaende": ["Intakt", "Ruine"],          // optional: erlaubte Zustände
  "groesse": { "breite": 3, "tiefe": 3, "hoehe": 2, "unter": 1 },
  "grundflaeche": { "x0": 0, "z0": 0, "x1": 2, "z1": 2 },   // optional (Plan.X0..Z1); fehlt = ganzes Rechteck
  "flags": { "tuer": true, "eigener_zustand": false, "first_quer": false, "veranda_ganz": false, "flachdach": false },
  "palette": [
    { "z": "B", "form": "<Katalogschlüssel>", "stoff": "Beton", "rot": 0, "teil": "Fundament" },
    { "z": "W", "form": "<Katalogschlüssel>", "stoff": "Ziegel", "rot": 0, "teil": "Wand" }
  ],
  "ebenen": [ { "y": -1, "zeilen": ["BBB","BBB","BBB"] }, { "y": 0, "zeilen": ["WWW","W.W","W.."] } ],
  "zellen": ["2,0,2,1"],                     // "x,y,z,Palettenindex", überschreibt Ebenen
  "extra": ["x,y,z,Palettenindex"],          // Plan.Extra (Giebeldreieck unter der Schräge)
  "boden": ["x,y,z"],                        // Plan.Ground; fehlt = unterste belegte Ebene; [] = keiner
  "schutt": [ { "x": 1, "z": 1, "form": "ru_s_…", "stoff": "Beton", "rot": 0 } ],
  "tueren": [ { "x": 1.5, "z": 3.0, "nx": 0, "nz": 1, "y": 0, "offen": false } ],   // Türblätter 1×2
  "kisten": [ { "x": 1.5, "y": 0, "z": 1.5, "tabelle": "haus" } ],                  // Beutetabelle aus game/data/beute.json
  "schlaefer": [ { "x": 1.5, "y": 0, "z": 1.5, "art": "" } ],
  "props": [ { "x": 0, "y": 0, "z": 0, "sx": 1, "sy": 1, "sz": 1, "name": "koffer", "stoff": "Steel" } ],
  "kleinkram": [ … wie props, ohne Kollision … ],
  "deko": [ { "x": 0, "y": 0, "z": 0, "nx": 0, "nz": 1, "set": "efeu_wand:1.8" } ],
  "fassaden": [ { "seite": 0, "stoff": "Putz", "achse": 2.5, "versatz": 0, "bruestung": 0.9, "sturz": 2.1, "geschosshoehe": 3, "geschosse": 1 } ]
}
```

Regeln:
- **Formen** nur über stabile Katalogschlüssel aus `Blocks.cs`/`BlockFamilies.cs` (z. B. `q_r8_r8_m2` Außenwand, `Blocks.Find(key)`), nie über Ganzzahl-Ids. Schlüssel werden nie umbenannt.
- **stoff** (Zellen, Schutt, Fassaden): Holz, HolzGestrichen, Ziegel, Putz, Beton, Stahlbeton, Stahl, Blech, Schindel, Tapete, Vertaefelung. Für props/kleinkram die Mat-Liste: Plaster, Brick, Wood, Roof, Concrete, Facade, Steel, Carpet, Glass.
- **teil**: Fundament, Wand, Ecke, Fensterbank, Innenwand, Decke, Dach, Giebel, Vordach, Stuetze, Insel, Fenster, Gelaender. **rot** 0…63 (Bits 0–1 Gieren, 2–4 Kipplage, 5 Spiegeln) wie Cell.Rot.
- **ebenen**: je y ein Raster, Zeile i = z = i, Zeichen j = x = j, `.` = leer; Zeichen stammen aus `palette[].z` (genau ein Zeichen). Der Exporter nimmt ein Raster ab 16 Zellen je Höhe, den Rest als Einzelzellen.
- **deko.set**: bekannte Arten `m:<modell>[:kippX:kippZ]`, `farbe:`, `busch…`, `unkraut…`, `erde…`, `handlauf…`, `efeu_wand[:breite]`, `baum_laub`, `wrack_pkw`, `moos_dach` (andere erzeugen eine Warnung).
- Nicht im Prefab (gehören zum Bauplatz): Dist/Dropped (Statik rechnet das Spiel), KeepFurniture/KeepCrates, Schacht (HasShaft, ShaftCells, HoleRect, ShaftSlabBottom), Removed. Fassaden-**versatz** wird unverändert übernommen (Plan zählt ihn ab Weltzelle 0; beim Drehen/Verschieben nicht umgerechnet).

## Prüfer

`PoiPrefabValidator.Pruefen(prefab)`, `PruefenJson(text)`, `PruefenDatei(pfad)` liefern einen `ValidationReport` (`ToJson()`: ok, datei, fehler[], warnungen[], statistik{}). Geprüft werden: format/version, Größe ≤ 192 × 192 × 128 (unter ≤ 32), Zellen in der Größe, Palette (Form über Blocks.Find, rot 0…63, Stoff, Teil), Zeichen, Schutt, Beutetabellen gegen beute.json, Zustände, Deko-Arten (Warnung) und die **Statik** (PoiBlocks.Settle: im intakten Zustand darf keine Zelle ohne Halt entfallen; ohne `boden` ist die unterste Ebene der Boden).

## Planverknüpfung (optional, ab Stufe 2, bleibt `ls-poi` v1)

Vier optionale Felder verbinden ein Prefab mit den Gebäudeplänen in `docs/poi_plaene/` und der S19-Lore. Ohne sie bleibt das JSON unverändert (die Felder werden nicht geschrieben); ältere Dateien laden weiter.

| Feld | Typ | Bedeutung |
|---|---|---|
| `planDatei` | Text | Plan relativ zur Projektwurzel, z. B. `docs/poi_plaene/02_birkenhof.md` |
| `einmalig` | true/false | S19: einmaliges Wahrzeichen (true) oder wiederholbares Gebäude (false); fehlt = unbestimmt |
| `werbetafeln` | Liste | Werbetafeln des Gebäudes, `bb_01` … `bb_85` |
| `tags` | Liste | freie Schlagworte (Suche, Editor) |

Der Prüfer warnt nur (nie Fehler): `planDatei` leer, mit `..`, absolut, nicht unter `docs/poi_plaene/` oder keine `.md`; `werbetafeln` nicht nach `bb_XX` (zwei Ziffern), außerhalb 01–85 oder doppelt; `tags` leer, über 40 Zeichen oder doppelt. Die gültigen Pläne und ihre Werbetafeln stehen im Katalog (`plaene`).

## Werkzeuge (Stufe 2)

Alle Aufrufe in `game/`, Godot-Konsole mit `--headless --path . -- …` (wie `--test`).

### Katalog: `--poi-katalog [out.json]`
Schreibt einen lebenden Katalog (Standard `../docs/poi_katalog.json`, also `docs/poi_katalog.json`; kein Zeitstempel, Diffs bleiben klein). Bots lesen hier, was ein Prefab benennen darf – nichts davon abschreiben:
`grenzen` (MaxWidth/MaxDepth/MaxHeight/MaxBelow), `kategorien` (Blocks.Categories), `formen` (je `schluessel`, `name`, `kategorie`, `kategorieIndex`, `legacy`), `baustoffe` (BMat), `teile` (Part), `propStoffe` (Mat), `zustaende`, `beutetabellen` (beute.json), `deko` (`poiNamen`, `teile`, `moebel`, `setArten`: Deko-Satz, Einzelteile mit Maßen, Möbelmodelle für `m:<moebel>`) und `plaene` (Datei, Pfad, Titel, Werbetafeln je Plan aus `docs/poi_plaene/*.md`, ohne README). Stand beim Anlegen: 2357 Formen, 11 Baustoffe, 13 Teile, 29 Beutetabellen, 21 Deko-Namen, 109 Deko-Teile, 42 Möbel, 78 Pläne (alle 85 Werbetafeln vergeben).

### Prüfer: `--poi-pruefen <datei> [--bericht out.json] [--json]`
Prüft ein Prefab (`PoiPrefabValidator.PruefenDatei`), druckt eine Zeile (OK/FEHLER, Zahl der Fehler/Warnungen, Zellen) plus bis zu 20 Fehler und Warnungen. `--bericht` schreibt den vollen `ValidationReport`-JSON, `--json` druckt ihn auf die Konsole. **Exit-Code 0** = gültig (Warnungen erlaubt), **1** = Fehler im Prefab, **2** = Aufruf- oder Dateifehler (Datei fehlt, Bericht nicht schreibbar).

### Vorschau: `LS_POI_DATEI=<datei.lspoi.json>`
Zeigt ein Prefab in der Spiel-Vorschau statt eines Generator-POIs (`LS_POI=…` bleibt unverändert, wenn die Variable fehlt). Optional `LS_POI_ZUSTAND=Intakt|Zerstoert|Ruine` (Standard: `zustand` des Prefabs). Ablauf: prüfen (bei Fehlern wird nichts gebaut) → `ToPlan` → Zustand (`ApplyState`, außer `eigener_zustand`) → `Settle` → `PoiBlocks.BuildPlan` wie beim Generator, mit 1,80-m-Figur neben der Tür. Es gelten `LS_POI_SCHNITT` (Zellen über dem Boden), `LS_POI_NUR_INFO=1` und `LS_POI_OHNE_FIGUR=1`. Beispiel:

```
set LS_POI_DATEI=C:\pfad\haus.lspoi.json
set LS_POI_ZUSTAND=Zerstoert
godot --path game res://assets/materials/spiel_vorschau.tscn -- --klasse LordSurvival.World.PoiVorschau --name haus
```

Das Stellvertreter-Gebäude hat nur die Grundfläche (nicht begehbar, keine Generator-Öffnungen); Türblätter kommen aus `tueren`. Headless (`--headless` mit `LS_POI_NUR_INFO=1`) bauen alle drei Zustände fehlerfrei; die Dummy-Grafik meldet dabei `texture_2d_get` aus `SpielVorschau._Process` (Bildaufnahme) – das tritt bei `LS_POI=…` ebenso auf.

## Nutzung

- **Bots**: JSON schreiben (Palette + ebenen genügen), prüfen (Fehlertexte nennen Feld und Index), Fehler beheben. Aus C#: `PoiPrefab.LoadFromFile(pfad)`, `PoiPrefabValidator.PruefenDatei(pfad)`, `prefab.ToPlan(x0, yg, z0, doorSide)`.
- **Export aus dem Generator**: `PoiPrefab.FromPlan(plan, doorSide, name, art).SaveToFile(pfad)`. Der Rundlauf Plan → JSON → Plan ist im Test für 20 echte Entwürfe (Musterhaus, Bauernhaus) bis auf 2·10⁻⁶ m gleich.
- **POI-Editor (Stufe 3)**: lädt/speichert dieses Format, zeigt Ebenen als Raster, ruft den Prüfer bei jedem Speichern. Die Werkzeuge der Stufe 2 (`--poi-katalog`, `--poi-pruefen`, `LS_POI_DATEI`) sind im Abschnitt „Werkzeuge“ beschrieben; der Editor nimmt Formen, Baustoffe, Beutetabellen, Möbel und Pläne aus `docs/poi_katalog.json`.
- Das Prefab ist reine Zusatzdatei: kein Eingriff in den Generator, ls-gen-3.0 bleibt unverändert. Einbau in Welten (PoiBlocks.Kinds) erst ab ls-gen-3.1 und nach Absprache mit dem POI-Designer.

## Stufe 3: POI-Editor (`game/scenes/poi_editor.tscn`)

Start (Windows): `powershell -ExecutionPolicy Bypass -File tools\poi_editor.ps1 [-Datei pfad.lspoi.json] [-NoBuild] [-Godot Pfad]` – baut (außer `-NoBuild`) und öffnet den Editor. Direkt: `Godot --path game -- --poi-editor [datei]`; `LS_POI_EDITOR_DATEI=<datei>` lädt eine Datei, `LS_POI_EDITOR_SMOKE=1` baut Szene, Oberfläche und ein Bild, meldet `POI-Editor SMOKE OK …` und beendet mit 0.

**Im Spiel (fest eingebaut):** LordSurvival normal starten → im Hauptmenü **Editoren** → **POI-Editor**. Zurück geht es mit dem Knopf **Hauptmenü** in der Werkzeugleiste des Editors oder mit **Esc**; bei ungespeicherten Änderungen (Bausteine, Metadaten oder Größe) fragt der Editor „Speichern und zurück“, „Ohne Speichern zurück“ oder „Abbrechen“. Auch ein per `tools\poi_editor.ps1` oder `--poi-editor` gestarteter Editor kehrt mit „Hauptmenü“ ins Hauptmenü des Spiels zurück.

Code unter `game/src/Tools/PoiEditor/`:
- `PoiEditorState.cs` – reines Modell (headless getestet): Plan in örtlichen Prefab-Koordinaten, Auswahl (Form, BMat, Teil, rot, Modus Block/Boden/Tür/Kiste/Schläfer/Deko, Beutetabelle, Deko-Set, Schläferart), Rückgängig/Wiederholen (50 Schritte), `ToPrefab()` mit allen Metadaten, `LoadFromPrefab`, `NewEmpty`, `NewFromPlan` (Lot-Größe, Art, einmalig, Werbetafeln aus `docs/poi_plaene/*.md`), `ExportFromGamePoi(BuildingKind, seed)` (Generator-POI aus Welt LORD-16, ls-gen-3.1), Live-Prüfung (`PoiPrefabValidator` + Zellen ohne Halt über `PoiBlocks.Settle`), Zustandsvorschau ohne Änderung des Arbeitsstands, Zellraster-Strahl.
- `PoiEditorView3D.cs` – echte Spielformen (`Blocks.Mesh`, Lage rot) und Spielmaterialien (`Art.BlockMaterial`), 1-m-Raster, Umriss der Größe, Pfeil Haustür +z, 1,80-m-Figur, Marker (Tür türkis, Kiste gold mit Tabellenname, Schläfer rote Kapsel, Deko grün, Bodenanker blau), Zellen ohne Halt rot pulsierend, Geistervorschau, Y-Schnitt (Alle / bis Y / nur Y).
- `PoiEditorScene.cs` – Werkzeugleiste (Neu, Aus Plan, Öffnen, Speichern, Speichern unter, Aus Spiel-POI, ↶/↷, Ansicht N/O/S/W/Oben/Reset, Zustand-Vorschau, Y-Schnitt, 1,80 m, Prüfen + Status), links Katalog (Modus, Kategorie + Suche über alle Formen, Baustoff, Teil, Beutetabelle, Deko-Set inkl. eigenem Set, Schläferart, Lage R/H/N), rechts Reiter „Prefab & Plan“ (name, art, variante als Tag `variante:…`, autor, Größe X/Z/H/U, planDatei aus allen Plänen, einmalig, werbetafeln, tags, Plantext) und „Prüfung & Statistik“.

Bedienung: Linksklick setzen, Rechtsklick (ohne Ziehen) / X / Entf entfernen, Mittelklick Pipette, rechte Maus ziehen schauen, WASD + Q/E fliegen, Umschalt schneller, Mausrad Tempo (Strg + Mausrad oder Bild auf/ab: Y-Schnitt), R drehen, H kippen, N spiegeln, Strg+Z/Strg+Y, Strg+S, Strg+O. Ohne Bodenanker trägt die unterste Ebene (`boden` wird dann nicht geschrieben). Zustand-Vorschau ist nur Ansicht; bearbeitet wird im Zustand Intakt.

**Erweiterbarkeit:** neue Blöcke, Deko, Texturen/Baustoffe, Beutetabellen und Pläne werden ohne Editor-Anpassung automatisch geladen: Formen und Kategorien aus `Blocks.All`/`Blocks.Categories` (Formen mit neuer Kategorie erscheinen unter einer eigenen Kategorie und unter „Alle“), Baustoffe aus `BMat` mit `Art.BlockMaterial`, Teile aus `PoiBlocks.Part`, Beutetabellen aus `LootData` (beute.json), Möbel (`m:`) und Deko-Teile (`dm:`) live über `PoiKatalog`, Deko-Grundarten aus `PoiPrefabValidator.DekoPrefixes` (eine Quelle, `dm:` ist anerkannt), Pläne aus `docs/poi_plaene/*.md`. Eigene/neue Deko-Sets lassen sich im Editor frei eintragen. Nur die Schläferarten sind eine Vorschlagsliste (das Format nimmt jede Art).

## Eigene GLB-Blöcke: `glb:<name>[:grad[:zustand]]` (Lord 15.12., Q15–Q17)
Ein Eintrag in `deko` mit `set = "glb:<name>[:<grad>[:<zustand>]]"` setzt das Modell `<name>.glb` (Ursprung unten mittig, Vorderseite +Z, Blickrichtung aus `nx`/`nz`).
- Modellordner (erster Treffer): `game/assets/fab_ts`, `neue_bloecke`, `bloecke_glb`, `moebel_muster` (`PoiGlb.Dirs`); Katalog `--poi-katalog` listet sie unter `glbBloecke`.
- `grad`: Zusatzdrehung um die Hochachse, −360…360 (leer = 0). `zustand`: `auto` (Standard, folgt dem POI-Zustand: Intakt → intakt, Zerstört → beschaedigt, Ruine → zerstoert), `intakt`, `beschaedigt` (leicht verkippt), `zerstoert` (stark verkippt, abgesackt), `fehlt` (nicht gesetzt).
- Der Prüfer lehnt falsche Schreibweise, unbekannte Zustände und nicht gefundene Modelle als Fehler ab. Im POI-Editor stehen alle Modelle als `glb:<name>` in der Deko-Liste, Drehung über die Editor-Drehung, Zustand/Grad im Feld „eigenes Deko-Set“.
- Code: `World/Poi/PoiGlb.cs`, Setzen in `PoiBlocks.Build` (Deko), Test `PoiPrefabTest` („glb:<name>…“). ls-gen-3.0 unberührt.
