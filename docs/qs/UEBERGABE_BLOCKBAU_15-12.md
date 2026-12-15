# Übergabe Block-Bauer, Stand 15.12.2026 19:45 (an den Nachfolger-Thread)
Rolle: Block-Bauer (Glied 2 der Kette Planer → Block-Bauer → Gebäude-Bauer → Prüfer → Ober-QS). Auftraggeber Lord, über den Koordinator. Arbeitsordner **nur** `I:\LordSurvival\_bloecke_katalog`, Branch `claude/bloecke-katalog-anmeldung` (Kopf siehe `git log`). Nichts auf main, kein PR, nichts gemergt. Nichts läuft (keine eigenen Godot/Blender/dotnet/python-Prozesse; Blender PID 20268 gehört Lord, nie anfassen).

## Feste Regeln (Lord, verbindlich)
- Immer Deutsch. Nur Gratis-Assets, Fab nur lokal (Fab Standard = nicht pushen), BlenderKit royalty_free nur intern, Rohmodell nie pushen. Lizenzzeile je Teil in `docs/LIZENZEN.md`. Löschen nur mit Lords Okay, kein Force-Push. Kein Discord (gesperrt), nichts aus `referenz/`.
- **Je Familie 4–5 Geometrie-Varianten UND ≥ 3 Zustände** (heil, verwittert, beschädigt/zerstört), ungefragt.
- **Qualitätstor:** ehrliche Note 1–10 in den QS_CHECK, nur 9–10 registrieren/pushen/abgeben; unter 9 nicht im Spielindex (`zurueckgezogen_nicht_aaa`, reversibel). AAA: echte Formen mit Fasen/Schrauben/Fugen, viele Details, großzügige Polygone (nur sparen, wo es nichts kostet), sauberes PBR, keine Wolkenrauschen-Texturen, Echtfoto daneben.
- **Quellenprüfung** vor jedem Eigenbau (7-Days-Daten, Lords Assets, Fab in `_quellen\texturen\fab_gratis`, BlenderKit `F:\blenderkit\top100`, Poly Haven/ambientCG). Jede QS_CHECK-Datei braucht die Zeile „Quellenprüfung: gesucht in …, gefunden …, Entscheidung …“ **und** (Prüfliste W) „Spielnachweis: Weg, Gegenprobe“, sonst P1.
- Lord 15.12.: „Alles verbessern, wo es geht“ – die ~200 schwachen Blöcke **nicht** aus dem Index nehmen (Gebäude wie Musterhaus bleiben stabil), sondern gleiche ID/ersetzt_durch verbessern. Spikes/Minen/Draht müssen sich nicht bewegen. Fehlerhaftes direkt fixen ohne Nachfrage. „Vollgas“ ohne Endzeit. Reihenfolge: Tankstelle/Werkstatt zuerst, dann Rest nach Häufigkeit im Bau (Türen, Fenster, Dächer, Schilder, Vordach, Leuchten, Zaun, Grabstein, Fassadenteile).
- Platz: auf I: vor großen Läufen prüfen, **unter 20 GB stoppen und melden** (jetzt 72 GB frei); große Zwischendateien nach `E:\LordSurvival\_arbeit\`. Vor dem Nachtlauf des Leistungsprüfers (16.12. 03:00) „PC frei“ melden. Meldungen nur über `mcp__claude-code-remote__send_message` (`session_id:"@parent"`, `visibility:"posted_to_shared_channel"`), Checkliste mit `live_status:"update"`. Commits enden mit `Co-Authored-By: …`, keine Modellnamen in Artefakten.

## Pfade
- Projekt/Worktree: `I:\LordSurvival\_bloecke_katalog`. Godot: `I:\LordSurvival\tools\godot\Godot_v4.7.2-stable_mono_win64\…_console.exe`. Blender: `C:\Program Files\Blender Foundation\Blender 5.3\blender.exe`.
- **`I:\LordSurvival\_quellen` ist eine NTFS-Junction → `E:\LordSurvival\_quellen`** (151 GB verschoben, geprüft). Das alte Verzeichnis liegt als **`I:\LordSurvival\_quellen_alt` (144 GB) und wartet auf Lords ausdrückliches Ja zum Löschen** (Rückweg: Junction mit `rmdir` entfernen, `_quellen_alt` zurückbenennen).
- PC-Originale der Pakete (außerhalb Git): `I:\LordSurvival\_neue_bloecke\` → `welle33_theken_varianten`, `welle34_wandsets\glb`, `welle35_gleis\glb`, `welle36_boden\glb`, `welle37_strom\glb`, `welle11_verteidigung_fallen`, Masterkatalog `LORDSURVIVAL_BLOCK_MASTERKATALOG.json`. Arbeitsstand: `E:\LordSurvival\_arbeit\welle34_klinker|holz|wellblech` (Generator-Ausgaben + `v\` Vorschauen), `E:\LordSurvival\_arbeit\welle37_strom\heil` (19 Strom-Größenvarianten).
- Vorschau-/Scratch: `C:\Users\Lord_\AppData\Local\Temp\claude\s\315455647220\scratchpad\`.

## Pipeline
`game\`: `dotnet build`; `godot --headless --path . --import` (35–60 min); `LS_TEST=NeueBloeckeTest,MusterhausTest -- --test` → „28 bestanden, 0 fehlgeschlagen“. Katalog: GLB nach `game/assets/neue_bloecke/` kopieren; `tools/katalog_nachpflegen.py --pc-root I:/LordSurvival`; `tools/block_reaktivieren.py <glb-ordner> <paket>`; `tools/block_zurueckziehen.py --muster … --nur-paket … --ersatz …`; `tools/neue_bloecke_index.py`; `LS_PC_ROOT=I:/LordSurvival python tools/block_katalog.py .`; `tools/blockbau_istzahlen.py` (→ `docs/qs/BLOCKBAU_ISTZAHLEN.md/.json`); `tools/blockbau/audit_bloecke.py` (→ Audit-JSON). Vorschau: `blender -b -P tools/blockbau/vorschau_blender.py -- <glb-ordner> <png-ordner>` (`LS_RES`, `LS_ELEV`).
**Skripte `tools/blockbau/`:** `glbbau.py` (Mat, Mesh), `p2_ausstattung.py`, `p7_familien.py`, `p16_theken.py`, `p17_theken_varianten.py`, **`cc0mat.py`** (ambientCG-Materialien, `flach`, neu `ziegel_crops`/`crop_mat` für einzelne Ziegel, `plank_crops`/`plank_mat` für einzelne Bretter), **`p18_wandsets.py`**, **`p19_gleis.py`**, **`p20_boden.py`**, `konvertiere_props.py` (Fab/Fremdmodelle umwandeln), `audit_bloecke.py`.

## Stand Spielindex (Zahlen)
Masterkatalog 1599 Einträge: **888 aktiv, 711 `zurueckgezogen_nicht_aaa`**. Im Projekt `game/assets/neue_bloecke`: 465 Block-GLBs (vermessen: Median 1536 Dreiecke, 98 unter 300). Zurückgezogen u. a.: 522 Theken, 40 Wandsets Holz/Wellblech. Details `docs/qs/AUDIT_ALLE_BLOECKE_15-12.md`, `BLOCKBAU_ISTZAHLEN.md`. Index-Teile 767.

## Stand je Familie (ehrliche Note)
| Familie | Stand | Note | Status |
|---|---|---|---|
| Wandsets Klinker (20) | NEU mit echten Ziegelflächen (Bricks097), dunkle Fugen, Einzelziegel, Zustände ×4 | **9** | GLBs nach `game/assets/neue_bloecke` und PC-Original kopiert, **Import + NeueBloeckeTest stehen noch aus** (Texturen gewechselt, Importlauf nötig) |
| Wandsets Beton / Fliese / Putz grau+ocker | 100 Blöcke registriert (5 Formen × 4 Zustände) | 9 | im Index |
| Wandsets Holz | neu gebaut (Einzelbretter aus Planks040, Nägel), Vorschau besser, noch nicht geprüft/zurückgezogen | 8,5 | `E:\…\welle34_holz` → Verwitterung braucht Feinschliff (zu grau/flach), dann kopieren |
| Wandsets Wellblech | neu mit echter Wellengeometrie + Schrauben; heil wirkt flach (Welle kaum sichtbar), verwittert Textur marmoriert | 7 | Nacharbeit: Welle tiefer/gröber (Tiefe 0,03, Segmente), Rost per Flecken-Mix statt Metal064-Marmor |
| Theken (522) | zurückgezogen | 8 | Auf 9: echte Beschläge, Schienen, Kantenverschleiß; Fotodetails |
| Gleis (55, Block 3×1 m, Spur 1,435) | lokal `welle35_gleis`, nicht registriert | gerade/Prellbock/Übergang 8,5; Weiche ungeprüft ~7 | 0,6-m-Schwellenteilung, Laschen, Weiche bewerten |
| Boden (35: Asphalt, Pflaster, Schotter, Bordstein, Gully) | lokal `welle36_boden`, nicht registriert | 8 | Asphalt-Kornrelief, Bordstein abgesenkt, Fahrbahnmarkierung, Ölfleck-Decals |
| Strom Welle 37 | 19 Größenvarianten (nur heil) lokal in `E:\…\welle37_strom\heil`: Generator Benzin 1–7, Solar ×4, Windrad ×4, Verteiler ×4; 5 Erst-Konvertierungen in `welle37_strom\glb` | – (nicht bewertet) | Zustände fehlen (verwittert/beschädigt/zerstört, HSV-Umfärbung Generatorstufen), Batterien Eigenbau, Elektro-Bauteile, `ls_power_port`/`strom_rolle`/`strom_def`, Clips (Rotor spin, an/aus). Nur bei Bedarf Tankstelle/Werkstatt |
| Leuchten (27 im Projekt, Marker `ls_light`) | im Index | 8 | Zustände flackernd/zerbrochen, mehr Detail |
| Friedhof (28) | im Index | 8, Median 292 Dreiecke | Gravur, Moos, Fotos |
| Kurbel (Handkurbel + Tor-Schnittstelle) | im Index, `docs/qs/TOR_KURBEL_SCHNITTSTELLE.md` | 8 | Spielanbindung offen |
| Vordach/Stützen (41) | im Index | 7–8, Median 644 | Neubau Prio A (Wellblech/Stahl, Einbauleuchte) |
| Tore/Rolltore (13) | im Index; Rolltor 4×3, 7×4 mit open/close | 8 | Rolltor 4×3 Zarge/Kasten, Spielanbindung fehlt |
| Schilder (36, Median 272) | im Index | 6–7 | Schildfamilie neu (Planer-Nr. 1) |
| Fenster (34), Türen (90) | im Index | 7 / 8 | Stil-Familien ≥ 6, Details |
| Fassade/Dach (32 Blöcke < 300 Dreieck), Zaun (4) | im Index | 6–7 | Neubau |
| Fab-Umwandlungen (Tankstelle/Werkstatt, Industrie, Props …) | im Index, hohe Dreieckszahl | „9?“ nicht neu geprüft | Stichprobe mit Echtfoto |

## Zielliste Tankstelle + Werkstatt
`docs/qs/ZIEL_TANKSTELLE_WERKSTATT.md` (Fehllisten `docs/gebaeude_planung/FEHLLISTE_01_landtank.md`, `FEHLLISTE_06_rudis_werkstatt.md`, `FEHLLISTE_FAMILIEN.md`). Nächste Schritte in dieser Reihenfolge: (1) Holz/Wellblech-Wandsets auf 9, Klinker importieren + testen + `QS_CHECK` aktualisieren (Ist-Zahlen/Katalog/Audit neu erzeugen); (2) Vordach Stahl/Wellblech gerade/ecke/ende + Stahlstütze + Einbauleuchte (TK-02/03, WS-01/02); (3) Preismast/Dachschild/Stele (TK-01/16/17); (4) Zapfsäule (4 Typen, Echtfoto-Eigenbau oder Aufwertung; BlenderKit „Vintage Gas Pump“ nur Note 7, Asset-Bewertung `/mnt/project-files/lordsurvival/assets/blenderkit_top100_bewertung.md`); (5) Rolltor 4×3 + Zarge, Wellblech-Zaun, Hallenleuchte, Stahlregal, Gasflaschenkäfig; (6) Werkbank/Kompressor/Werkzeugwagen/Ölfass/Jerrycan/Aktenschrank (SOFORT nutzbar laut Asset-Thread: Jerrycan gelb+schwarz, Aktenschrank rust-cabinet, Fab Werkzeugkiste, Kompressorwagen, Ölfass rusty_oil_drum_01; Fab-GLB auf 1,9 m normiert, Maßstab prüfen); (7) Boden auf 9 + Ölfleck-Decals; (8) Waschanlage nur V1 später. Danach Musterhaus-Test mit Mega-Prompt v1.3 (Gebäude-Bauer).

## Audit-/Animationsdateien
`docs/qs/AUDIT_ALLE_BLOECKE_15-12.md/.json`, `docs/qs/ANIMIERTE_BLOECKE_15-12.md` (107 animierte Blöcke, nur 9 im Spielprojekt; **Funktion im Spiel nirgends nachgewiesen**; 3 Markisen-Clips haben Dauer 0 s → neu bauen), `docs/qs/BLOCKBAU_PLATZHALTER_LISTE.md` (Nacharbeitliste + Bauauftrag Strom/Fallen + Fehlliste Strom/Fallen), `BLOCKBAU_ISTZAHLEN.md`.

## Offene Spielcode-Punkte (nicht Blockbau, an Koordinator gemeldet)
Tor/Tür-Anbindung (kein Code spielt open/close ab; `NeueBloeckeTest` prüft nur Dateien), Kurbel bedienen → Tor öffnet, Stromnetz-Anbindung (`braucht_strom`, `ls_power_port`), sichtbares Leuchten der `ls_light`-Marker. Branch `claude/project-thread-c37n3u` enthält die Strom/Fallen-Spezifikation (`docs/STROM_FALLEN_GESCHUETZE.md` Abschnitt 8): Geschütze `Base_Static/Turret_Yaw/Turret_Pitch` + `ls_muzzle` + `ls_camera`, Fallen mit Clips aus/ein/ausgelöst, Fallen nutzen Block-HP.

## Fallen / Geschütze (nach Tankstelle/Werkstatt)
Vorhanden (nur PC-Original, Welle 11): Geschütztürme SMG/Schrot (nur open/close, Note 6), Klingenfalle (spin), Pfeilfalle (Note 7), Spikes, Mine, Draht, Elektrozaun-Pfosten (statisch, bewusst ohne Clip). Fehlen: Gatling-Turm, Flammenfalle, bewegliche Stachelplatte, Druckplatte, Stolperdraht, Schalter/Zeitschaltuhr/Bewegungsmelder.

## Nacharbeit-Reihenfolge
Tankstelle/Werkstatt (siehe oben) → Türen → Fenster → Dächer → Schilder → Vordach → Leuchten → Zaun → Grabstein → flache Fassadenteile → Theken auf 9 → Gleis/Boden registrieren erst bei 9 → Strom-Zustände → Geschütze/Fallen → Blender-Werkzeuge (`claude/blender-werkzeuge`: `verdeckte_flaechen.py`, `mass_vergleich.py`) an 2–3 Blöcken testen, nur für unsichtbare Flächen. Nach jeder Familie: Katalog/Ist-Zahlen/Audit-Tabelle aktualisieren.

## Branches/Köpfe
Arbeitsbranch `claude/bloecke-katalog-anmeldung` (auf origin gepusht). Verwandte: `claude/project-thread-c37n3u` (Strom/Fallen-Doku), `claude/blender-werkzeuge`. Worktrees `_musterhaus_v13`, `_hash_plattform` sind entfernt (Branches liegen auf origin).
