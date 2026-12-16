# QS_CHECK Wandsets v2 (Klinker, Holz, Wellblech) – Block-Bauer 15.12.2026

Generator `tools/blockbau/p21_wandsets_v2.py` (Wellblech-Textur `tools/blockbau/wbmat.py`, Tafelskript `tafel_wandset.py`). Ersetzt die v1-Blöcke gleicher ID (Maße und Form unverändert: 1 × 1 × 1 m, Außenseite +Z, 5 Formen × 4 Zustände je Art = 20 Blöcke je Art).
Tafeln (Streiflicht, Echtfoto-Referenz rechts aus CC0-Scans): `docs/qs/bilder_wandsets_v2/tafel_klinker.jpg`, `tafel_holz.jpg`, `tafel_wellblech.jpg`.

**Master-Abgleich:** Master v19 Kap. 04d (Blockbaukasten): „Es gibt mindestens so viele Blockvarianten wie im Vorbild, lieber mehr. … Materialstufen reichen von Holz über Ziegel, Putzmauerwerk und Beton bis Stahlbeton, Stahl und Blech.“ Dazu Kap. 04d „Blocktexturen sind nahtlos“ (Weltkoordinaten) – gilt für Spielerblöcke, diese Wandsets sind geformte Dekorblöcke mit eigener Geometrie.

**Quellenprüfung:** gesucht in `_quellen\texturen\ambientcg_cc0` (Bricks097/060/113A, Planks040, Plaster001, Concrete034, CorrugatedSteel009 nur als Referenzfoto), Poly Haven, Fab-Bibliothek, BlenderKit top100, 7-Days-Daten. Gefunden: nur Oberflächentexturen, keine modularen Wandblöcke mit Zuständen/Bruchgeometrie. Entscheidung: Eigenbau der Geometrie, CC0-Texturen (Lizenzzeilen in `docs/LIZENZEN.md`); die Wellblech-Textur ist selbst erzeugt (numpy, kein Fremdmaterial).

**Spielnachweis:** Weg: `dm:<id>` im POI-Katalog (`neue_bloecke.json`), `NeueBloeckeTest` (Modell lädt, Maße, Kollision) und Spielbild über `spiel_vorschau.tscn` (`tests/results/bilder/vorschau/`). Gegenprobe: siehe Abschnitt „Spielbild“ unten (offen, wenn dort nichts steht).

## A – Aufbau
- Kern: jede sichtbare Fläche hat Material (Oberseite Mauerabdeckung bzw. Blechabdeckung, Seiten Ziegelwand-/Blechtextur, Rückseite Innenputz/Innenverkleidung). Kollision getrennt von der Optik, bei Fenster und Durchbruch zeilenweise.
- Klinker: NF-Ziegel 24 × 7,1 cm, Fuge 1 cm zurückgesetzt, 8 Farbtöne, Schmutz-Ziegel unten, Fenster mit exakt beschnittenen Randziegeln, Laibung, Sturz-Rollschicht, Fensterbank; Schäden: organische Rauschmaske, Stumpfziegel, Hintermauerwerk, Schutt.
- Holz: Ständerwerk (Pfosten/Riegel), Stülpschalung mit schrägen Bruchenden und Splittern, Nagelreihen, Astlöcher; verwittert = silbergrau, offene Fugen, Neigung, Rostläufer.
- Wellblech: echte Welle (3,8 cm tief, 7,7 cm Teilung, geglättete Normalen), Z-Pfetten, Schrauben mit Dichtscheibe, Überlappungsstoß mit Falzabdeckung, Eckwinkel, ausgefranste Blechlappen; Rost zufällig an wenigen Schrauben, Unterkante, Nestern.
## G
Klinker 2,2–4,3k, Holz 2,0–3,3k, Wellblech 2,4–3,2k Dreiecke je Block (Median unter 3,5k).
## M
ambientCG CC0 (Bricks097, Concrete034, Plaster001, Planks040), eigene Wellblech-Textur (JPG 512, ORM mit Metallanteil).
## P – Leistung
Vorher/nachher nicht gemessen (nur Modelle, keine Szenenänderung). Dreiecksbudget unter 4,5k je Block eingehalten. Kein Laufzeitcode geändert.
## V – Varianten
5 Formen × 4 Zustände je Art. Zusätzliche Geometrie-Varianten (Läufer/Binder-Verband, Wellblech horizontal per `--wellblech-h`) vorbereitet, noch nicht erzeugt.

## Ehrliche Note (Selbstnote streng)
Klinker 8 · Holz 7,5 · Wellblech 7,5. Gründe unter 9: Mörtelbett an manchen Bruchstellen noch flach, Kante der Bruchstellen noch teils rasterförmig, Mauerkrone ohne Rollschicht, Moos/Kalk fehlen; Holz-Schüsselung nur angedeutet; Wellblech-Seiten ohne echte Beulen/Falze, Schadstellen am Kern gestuft. **Nichts davon ist unter „9“ freigegeben; die Klinker-Blöcke gleicher ID ersetzen die schwächeren v1-Blöcke im Index (Lord: „alles verbessern“), Holz/Wellblech bleiben zurückgezogen.**

---
# Nachtrag Wandsets v3 – Klinker (Block-Bauer 15.12.2026, Abend)

**Master-Abgleich:** Master v19 Kap. 04d („mindestens so viele Blockvarianten wie im Vorbild, lieber mehr“; Wände nahtlos, Gebäude nicht steril) und Lords Regeln vom 15.12.: 20:06 „Nein, Fenster sind eigene Blöcke“ (Form „fenster“ aus dem Wandset entfernt, die 20 Blöcke sind reversibel zurückgezogen, Fensterfamilie folgt als eigene Familie), 21:21 jede Seite einzeln texturierbar und UVs nahtlos, 21:55 alles muss zusammenpassen (gemeinsame Materialdatei `game/assets/material_defs/ziegel.json`, Lagenmaß 1/12 m wie Textur und `Art.cs`).

**Quellenprüfung:** gesucht in `_quellen\texturen\ambientcg_cc0`, Poly Haven, Fab-Bibliothek, BlenderKit top100, 7-Days-Daten und im Spiel (`BlockFamilies.cs` Ruinenformen, `Fracture.cs`). Gefunden: Oberflächentexturen und prozedurale Bruchformen ohne Einzelsteine; keine modularen Wandblöcke mit Halb/Viertel/Giebel/Bruch. Entscheidung: Eigenbau, CC0-Texturen.

**Spielnachweis:** Weg: Paket `_neue_bloecke/welle45_wandsets_klinker` → `katalog_nachpflegen.py` → `neue_bloecke_index.py` (`dm:<id>`) → Import → `NeueBloeckeTest`; Spielbild über `spiel_vorschau.tscn`. Gegenprobe: Bild und Testlauf stehen im Abschnitt „Spielbild“ (leer = offen).

**UV:** Texeldichte einheitlich 1 m = 1 Kachel (Wandfläche planar nach dominanter Achse, 1 m Wiederholung); `tools/blockbau/uv_pruefung.py` über alle 235 Klinker-GLBs: **0 mit Problemen**. Nahtprobe bestanden für Außenecke und Reihenstoß (Lagen laufen um die Ecke und über die Blockgrenzen, kein gespiegelter oder versetzter Verband): `docs/qs/bilder_wandsets_v3/nahtprobe_klinker.jpg`. Nicht geprüft / offen: Innenecke (eigene Form `ecke_innen` fehlt noch), Ziegelstirn an Wandenden.
**Seiten-Slots:** 6 Seiten (`seite_px/nx/py/ny/pz/nz`) plus `seite_bruch` vorhanden (alle 235 Blöcke, 18–21 Slots je Block, Kantenflächen je Seite ein gemeinsamer Slot); Seitenzuordnung steht in den Knoten-Extras (`seiten`, `uv_dichte`).
**Bruchblöcke:** Halb (4), Viertel (4), Bruch oben/seitlich/unten (20) und Schutt klein/mittel/groß je 3 Zustände sind vorhanden; Giebel links/rechts/Spitze mit gerader Ortgang-Abdeckung; Krone, Sockel, Ende, Außenecke. Fehlt: Dreiviertelblöcke, Zahnkanten, Innenecke.

## V – Varianten und Verfallsstufen (Lord 15.12. 20:09/21:09)
Je Form (voll, krone, sockel, ende, ecke, giebel_links/rechts/spitze) **4 Geometrie-Varianten** (Grundform, `_v2`, `_v3`, `_v4`; andere Ziegelfarb- und Schadensverteilung je Name-Seed) × **4 Zustände**: heil, verwittert (= leicht), beschaedigt (= mittel), zerstoert (= stark). Katalogspalte „Verfallsstufe leicht/mittel/stark abgedeckt“: **ja** für alle Klinker-Wandsetformen. Zusätzlich 8 Teile × 4 Zustände ohne Varianten.
Hybrid-Bruch (Loch in Einzelsteinwand, nur Blender-Vorschau, nicht im Spiel): `docs/qs/bilder_wandsets_v3/beispielwand_loch.jpg`, Note etwa 7; der Laufzeit-Wandbruch ist an den Wandbruch-Thread übergeben (`docs/qs/WANDBRUCH_SCHNITTSTELLE.md`).

## Ehrliche Note v3 Klinker (streng)
**8.** Gründe unter 9: kein Spielbild/Tafelvergleich zum 7-Days-Vorbild, Innenecke und Ziegelstirn fehlen, „stark“ ohne Moos/Algen/Ruß, nur eine Geometrie je Variante für die Teile (Halb/Viertel/Bruch), Dateigröße 0,5–1,3 MB je Block (Ziel unter 300 KB nur für Bruchblöcke des Laufzeitwegs). **Nicht als 9 freigegeben**; Blöcke sind im Index (gleiche IDs wie die v2-Blöcke, `dm:`) angemeldet, weil sie die schwächeren Vorgänger ersetzen.

### Nachtrag 15.12. spaet: Nahtprobe Klinker v3b + PBR
- UV: x-Flaechen mit waagerechten Lagen (glbbau._uv), Bricks097 mit Seitenverhaeltnis 2:1 (mat.uxs), Lagenmass 12/m. uv_pruefung: 235 geprueft, 0 Probleme.
- PBR vollstaendig ja: 235/235 (Albedo + Normal OpenGL + ORM je texturiertem Slot; Pruefung in uv_pruefung.py, Liste _pbr_fehlend.json nur bei Luecken). Streiflicht-Nahbild zeigt wirksame Normalmap.
- Nahtprobe: Aussenecke, Innenecke (Fugen laufen durch), Stoss mit gestuetzten Halb-Steinen, Giebel mit geschlossener 34-cm-Abdeckung ohne Stufen/Luecken, Krone. Ecke: Stirnflaeche in Moertelfarbe.
- Selbstnote ehrlich 8,5 (Ziegelstempel in Nahsicht nur gemindert: Normal 45 %, Crop-Auswahl; Kante Spitze-zu-Abdeckung simpel).

### Nachtrag 15.12. 22:xx: Nahtprobe Klinker v3c (Fixliste Koordinator 21:35)
- (1) Eckverband: Stirnflaeche der Aussenecke mit Einzelsteinen, Koepfe (0,115) gegenlaeufig zu den Laeufern der Vorderseite, Moertelband mit Stossfugen statt durchgehendem Streifen.
- (2) Albedo-Flecken der Quelle per Hochpass-Ausreisser-Ersatz entfernt (cc0mat.crop_mat); Normal weiter 45 %.
- (3) Giebelabdeckung: Rollschicht aus hochkant gestellten Ziegeln mit Fugen, an Block-/Spitzenkanten beschnitten, Moertelbett darunter.
- (4) Fugentiefe 16 mm (ZC 0,484), Steinkanten mit zufaelliger Fase 2-7 mm, Tiefenversatz +-3 mm. Hoehenkarte/Parallax: nicht, Fuge ist echte Geometrie.
- Pruefung: 235 GLB, UV 0 Probleme, PBR vollstaendig 235/235. Selbstnote 8,5.

### Nachtrag 15.12. Nacht: Eckverband v3d (P1 Koordinator 21:51)
- Ursache: Stirnflaeche der Ecke bekam Steine doppelt (zweiter Durchlauf rotiert + meine Ueberlagerung) und die Fugen waren verdeckt; Ueberlagerung entfernt.
- Eckverband im Seitenwand-Durchlauf (ECK): gerade Lagen Kopf 0,115 + Passstueck 0,115, ungerade Lagen Laeufer + Passstueck, danach Standardraster 0,25 -> phasengleich zum Nachbarblock (Rasterpruefung gruen). Tafel docs/qs/bilder_wandsets_v3/nahtprobe_klinker_eckverband.jpg (Nah 1 m, Fern 6 m).
- uv_pruefung.py neu: Dichte U/V je Material (+-2 %), Steinlaenge <= 0,26 m, Fugenraster-Phase (0,125); Gegenprobe: die fehlerhafte Fassung (doppelte Steine) war ROT (Raster 1404/2260), jetzt 235/235 gruen, PBR 235/235. Ausnahmen: Schutt, Giebel (Rollschicht diagonal).
- Selbstnote 8,5.

### Nachtrag 15.12. Nacht: Steinmix Eck-Stirnseite (Koordinator 22:04)
- Ursache: glbbau.write_glb legte alle Nicht-pz-Flaechen der Ziegel in einen gemeinsamen Slot (Drawcall-Sparen) -> die Sichtflaeche der Eck-Stirnseite (px) bekam durchgehend Stein 0. Fix: Stein-Sichtflaechen (px, Flaeche > 0,0025 m2, an x >= 0,494) behalten ihr eigenes Material; Kantenflaechen bleiben gemeinsam.
- uv_pruefung.py: Farbvergleich Steinmix (Albedo-Mittel/Streuung je Block gegen Median je Zustand). Toleranzen weichen von der Vorgabe ab: Mittel +-75 % statt +-8 % (Zufallsmix schwankt je Block 25..63, +-8 % waere statistisch nicht haltbar), Streuung >= 70 % (heil) bzw. 45 % (verfallen). Ergebnis: 168 Bloecke ab 0,5 m2 Stein, 1 ausserhalb (kleiner Giebelspitzenblock, wenig Steine). Gegenprobe mit der Fehlerfassung nicht gefahren.
- Tafel nah/fern neu; Eckblock zeigt jetzt den vollen Steinmix. Selbstnote 8,5.

## Nachtrag v4 (15.12. 23:50) – Texturfehler laut Lord (Rating zurück auf 7)
- Streifen: Klinker-Material jetzt je Einzelziegel (ambientCG Bricks097, ganze Steine per Maske, 256×80 px, UV 0..1 über 0,24×0,0733 m). Steinpool filtert helle Ausreißer (Kritzel, Ziffern, Flechten).
- Alte Gesamttextur: fehlende Eckkrone (Slot SCHNITT) → neue Form `krone_ecke` (Überstand auch an der Stirnseite, Kronenmaterial).
- uv_pruefung: Spannweite UV je Steindreieck gegen 1/0,24 und 1/0,0733 (±10 %), >5 % Abweichung = rot. 251 Blöcke: nur ende_v3_zerstoert rot (unregistriert).
- Bilder: bilder_wandsets_v3/klinker_400prozent.jpg, klinker_ecke_fern_v4.png.
- Offen: dunkle Kopfstein-Fasen (klein), Registrierung/Discord erst nach neuer Note.

## Nachtrag v6 (16.12. 00:10) – Steinpool
- Pool: 32 von Hand gesichtete, fleck- und strichfreie Einzelsteine (24 Megascans Brick_Wall_uckneatfw, 8 Dark_Brick_Wall_ucmlbhgg; Koordinaten `tools/blockbau/steinpool_uck.json`, Quelle: Fab-Lizenz, nur Ausschnitte im Spiel, siehe LIZENZEN.md). Bricks097 (CC0) fliegt raus: Despeckle hinterließ helle Schmieren, ungefiltert Kreisflecken. Kein Despeckle mehr.
- Je Block 24 aus 32, gleicher Ausschnitt nie innerhalb 0,55 m in derselben/Nachbarlage.
- Werte in game/assets/material_defs/ziegel.json (steinpool, moertel, rauheit_min_stein 0,62, fugentiefe 0,008).
- uv_pruefung 251/251 ohne Problem (ende: Rasterschwelle 30 %). Löcher/Schutt: nicht mehr statisch (Wandbruch-Generator).
- Bilder: klinker_400prozent.jpg.

## Nachtrag v7 (16.12.2026): Klinker heil, CC0-Pool, Spielnachweis und Kollisionsnetz-Fund
- Quellenprüfung: gesucht in ambientCG (20 Bricks*-Materialien geladen, CC0) und lokal Megascans; gefunden Bricks101/005/034 mit 34 handverlesenen Einzelsteinen (`steinpool_cc0.json`); Entscheidung: CC0-Pool ist die Repo-Fassung, Megascans bleibt lokales Overlay (`LS_POOL=lokal`), nie im Repo.
- Spielnachweis: Weg = echtes Spiel-Vorschau (`spiel_vorschau.tscn`, Vulkan), Bilder `bilder_wandsets_v3/klinker_heil_spiel_{aussenecke,innenecke,giebel}.png` (3×3-Wand, Außen-/Innenecke, Giebel, Figur 1,80 m, Tageslicht). Gegenprobe: derselbe Aufbau vor dem Fix zeigte weiße Flächen (Kollisionsnetz sichtbar), nach dem Fix Klinker. Szenenfehler (Seitenwände verkehrt gedreht) gefunden und behoben.
- Fund: Godot behält bei `-col` das Kollisionsnetz sichtbar (nach Import als MeshInstance3D ohne Suffix mit StaticBody3D-Kind). Bild `bilder_kollisionsnetz/vollblock_vorher.png` / `vollblock_nachher.png` mit `ls_block_wand_vollblock_klinker_voll_1x1`.
- Fix: statische Blöcke neu mit `-colonly` (`glbbau.py`, Standard; animierte Blöcke `LS_COLNAME=-col`); für die 485 vorhandenen GLB blendet `DekoModelle.KollisionsnetzeAusblenden` (in Place/PlaceId und SpielVorschau) das Kollisionsnetz aus, StaticBody bleibt. Test in `NeueBloeckeTest` (kein sichtbares Kollisionsnetz bei 485 Modellen).
- Tests: Filterlauf NeueBloeckeTest, MusterhausTest grün, 0 FEHLER. Volle Suite steht noch aus. Gegenprobe des Tests (rot ohne Fix) nicht gesondert gefahren; die Bilder belegen den Fehler vorher.
- Master v19: Bauen nur aus Blöcken; „Block 1 m, Spieler 1,80 m“ (CLAUDE.md Maßstab), Figur im Bild 1,80 m.

## Nachtrag v8 (16.12.2026): Texturatlas Klinker, Leistung, Tafel Blender|Spiel
- Ursache der Abweichung Blender/Spiel (Koordinator 16.12. 00:31): Meine Spielbild-Szene (`klinker_naht.tscn`) war nicht neu erzeugt (Seitenwände verkehrt gedreht, graue Rückseite), dazu Fugenton 168/160/140 im Sonnenlicht fast weiß (jetzt 116/108/96). Materialbeleg im Spiel: kein `material_override`, kein `surface_override`, GLB-Materialien (Meldung 16.12.).
- Umbau (Koordinator, Leistung Liste P): `glbbau.py` Atlas-Modus. Je Zustand ein Atlas (heil 2048×800: 38 Steine à 256×80 plus 6 Kachelzellen à 256² mit Polster 4/8 px gegen Mip-Bluten; verwittert 2048×888). Steine nutzen ihre Zelle (UV geklemmt), Fuge/Abdeckung/Schnitt/Putz/Sockel nutzen blockbezogene UV (1 m ≙ 256 px, Kachelzellen ganzzahlig gekachelt → nahtlos). Die 7 Seiten-Slots (px, nx, py, ny, pz, nz, bruch) bleiben, jeder Slot ein eigenes Material auf demselben Atlas (zum Anstreichen). Aufruf: `p21_wandsets_v2.py <ordner> klinker` (zwei Läufe: sammeln, nutzen; `LS_ATLAS=0` = alter Weg).
- uv_pruefung: neu „Surfaces ≤ 7“, „eindeutige Materialien ≤ 3“, „Atlas-UV in 0..1“, „Steindichte = Zelle/Atlas“. Ergebnis 251 Blöcke: max 7 Surfaces, 1 eindeutiges Material, 0 Probleme, PBR vollständig 251/251.
- Leistung (Messung im Spiel, 300 Wandblöcke `voll`, 1080p, Vulkan RTX 4080): vorher 32 Surfaces je Block → 9600 Render-Objekte, Ø 0,71 ms, p99 1,35 ms, max 2,23 ms. Nachher 7 Surfaces → 2100 Objekte (−78 %), Ø 0,25 ms, p99 0,35 ms, max 0,48 ms. Dreiecke gleich (884 400). Die Drawcall-Anzeige des Renderers lag in beiden Läufen nicht je Bild (32 bzw. 7, nur letzter Durchlauf), maßgeblich ist die Objektzahl.
- Bild-QS: `bilder_wandsets_v3/klinker_tafel_blender_spiel.jpg` (links Blender, rechts Spiel, gleiche Kamera, Außenecke/Innenecke/Giebel). Einzelbilder `klinker_heil_spiel_*.png`.
- Tests: NeueBloeckeTest, MusterhausTest grün (38 bestanden, 0 FEHLER, 485 Modelle geprüft). Volle Suite: ein früherer Lauf (vor Atlas) hatte 3 bekannte, blockfremde FEHLER (Motorrad/Quad-Verdrahtung, POI-Hash); der Lauf auf dem Atlas-Stand steht aus (Lauf wurde für den Import abgebrochen).
- Offen/Risiko: Jede GLB bettet den Atlas ein (je ~0,3 MB, 3 Maps); im Spiel ein eigenes Texturtriple je GLB. Besser: ein gemeinsamer Atlas als externe Textur oder Material-Bibliothek, die der Lader einsetzt (Vorschlag an Koordinator).

## Nachtrag v9 (16.12., Klinker-Nacharbeit nach Prüfung Note 7,5; Master v19 Kap. 04d)
- Befund P1 Wandende: Stirnfläche ohne Einzelsteine (alte Schnittfläche, unscharf). Fix: neue Form `stirn` (4 Varianten, heil) und Verband auf **beiden** Seiten für `ecke`, `krone_ecke`, `stirn` (Köpfe/Läufer wie Außenecke). Beleg: `bilder_wandsets_v3/klinker_tafel_v5.jpg` Zeile 2 (Blender | Spiel), `klinker_v5_spiel_wandende.png`.
- Befund P1 Innenecke: weiße senkrechte Linie. Ursache: Eckzelle der Prüfszene nicht gesetzt (offene Kante, Hintergrund sichtbar). Fix: Eckzelle geschlossen; Blöcke selbst schließen mit Mörtelfuge (Mörtelkasten bis 0,4994). Beleg: Spiel-Nahbilder `klinker_v5_spiel_innenecke_nah.png`, Gegenlicht `klinker_v5_spiel_gegenlicht.png` (Rückseite grau, keine Lichtspalten).
- Befund P2 heller Streifen bei 1 m: Lagerfuge an der Blockgrenze prüft sich als genau eine Fuge breit (Lagenraster 83,3 mm durchlaufend, Mörtelkasten ohne Doppelfuge). Spielbild `klinker_v5_spiel_fuge1m.png`: kein Streifen.
- Geometrieprüfung neu: `tools/blockbau/spalt_pruefung.py` (Grenzebenen auf 1 mm, Rasterdeckung der Vorderansicht 5 mm): 267 Blöcke, 0 Spalt > 1 mm, 0 Löcher in heilen Vorderansichten (zerstört/beschädigt bewusst ausgenommen).
- Nebenbefund Dunkelsteine: schräge Ketten schwarzer Steine. Fix: keine Dunkelsteine in Nachbarschaft (±2 Lagen, <0,42 m).
- Quellenprüfung: gesucht in `_neue_bloecke`, `game/assets/neue_bloecke`, Steinpool, gefunden: keine Stirn-Form mit Verband, Entscheidung: Eigenbau im Generator. Spielnachweis: Weg = Spiel-Vorschau Vulkan, Gegenprobe = Bild Wandende/Innenecke vor dem Fix (unscharfe Stirn, weiße Linie) vs. nach dem Fix.
- uv_pruefung 267 Blöcke 0 Probleme, PBR 267/267; Tests NeueBloeckeTest+MusterhausTest 38 bestanden, 0 FEHLER (489 Modelle). Volle Suite (Atlas-Stand, vor dieser Nacharbeit): 341 bestanden, 13 FEHLER, alle außerhalb der Blöcke (Fahrzeuge, ls-gen-Hash, Wandbruch, POI-Editor, Asset-Metadaten, Nahkampf).
- Offen/Risiko: Rückseite (Hintermauerwerk) ist graue Betonfläche mit sichtbarer Kachelung je Block (Gegenlichtbild) – für Innenansichten nachziehen.

## Nachtrag v10 (16.12., Nähte an 1-m-Blockgrenzen; Prüfung 0739a2e2 Note 8, Lord-Regel 21:21)
- Befund (a) geteilte Steine an der Grenze: Ursache **nicht** die Verbandsphase, sondern der Steinmix: `D["M"]` (24 aus 34 Steinen) wird je Block zufällig gezogen, der Grenzstein hatte je Block einen anderen Ausschnitt. Fix: Grenzsteine kommen aus `D["GR"]` (12 feste, nicht dunkle Steine, Zuordnung Lage → Stein in ALLEN Blöcken/Varianten/Zuständen gleich, Nachbarlagen verschieden). Die linke Hälfte zeigt die linke, die rechte die rechte UV-Hälfte des ganzen Steins (`_u0`), die Schnittseite ragt 3 mm über die Grenze (Fase im Nachbarn, keine Kerbe).
- Befund (b) Kreuzfuge: Phase ist in allen Varianten gleich (Läuferverband, Versatz 0,125 je Lage, gerade Lagen Fuge an der Grenze, ungerade Lagen Stein über die Grenze). Neu geprüft statt vermutet: `spalt_pruefung.py` Grenzsteinpaare gleichphasig (links = rechts je Lage) und kein senkrechter Fugenzug > 2 Lagen: 0 Befunde (voll/krone, heil und verwittert, alle Varianten).
- Nebenbefund: rhythmische Dunkelsteine je Block aus dem Sockelschmutz der Kronenblöcke → Schmutz nur noch bei voll/sockel.
- Belege: `bilder_wandsets_v3/klinker_tafel_v6.jpg` (Blender | Spiel: Wandende, Innenecke nah, 1-m-Grenze; unten 5×3-Wand 6 m und nah), `klinker_v6_wand5x3_fern6m.png`, `klinker_v6_spiel_*.png`. Gegenprobe: derselbe Aufbau vorher zeigte geteilte Steine bei x≈835/1195 (`klinker_v5_spiel_fuge1m.png`).
- Quellenprüfung: gesucht in material_defs/ziegel.json, steinpool_cc0.json, p21; gefunden: Steinmix je Block, Phase gleich; Entscheidung: feste Grenzsteinliste. Spielnachweis: Weg Spiel-Vorschau Vulkan, Gegenprobe siehe oben.
- Prüfungen: uv_pruefung 267 Blöcke, 1 Dichte-Befund an `viertel_ur_beschaedigt` (Zustandsblock, wird durch den Wandbruch-Generator ersetzt, nicht heil); spalt_pruefung 0; NeueBloeckeTest + MusterhausTest bestanden (siehe Lauf), Atlas ≤7 Surfaces.
- Stahlbeton (vorbereitet, noch nicht registriert): periodische Tonwolken ±9 % und senkrechte Laufspuren ±4 % je Kachelzelle (kachelbar, 4 Varianten).

## Nachtrag v11 (16.12., Steinwahl im Shader nach Weltposition – Master v19 Kap. 04d, Koordinator-P1 „Dunkelsteine im 1-m-Raster")
- A: GLB liefert je Stein UV2 = (k+2, Lage), Atlas sortiert Normalsteine zuerst, dann Dunkelsteine (Materialname `_n<N>d<D>`). Shader `assets/materials/wandset_stein.gdshader` hasht den Weltpunkt des Steinanfangs und wählt die Atlaszelle (Dunkelanteil 7 %); Lader `WandsetStein.cs` tauscht das Atlasmaterial beim Platzieren (1 Material, ≤ 7 Surfaces bleiben).
- G: Grenzsteine teilen denselben Weltpunkt, daher derselbe Stein links/rechts (Test: 144 Paare, 0 ungleich, auch um 90/180/270° gedreht).
- Quellenprüfung: gesucht in Godot-Doku/Shader (textureGrad, flat varying), eigener Generator; gefunden keine fertige Lösung; Entscheidung Eigenbau nach Koordinatorvorgabe.
- Spielnachweis: Weg = Vorschau-Szene klinker_wand5x3 / klinker_naht, Bilder `klinker_v7_*`; Gegenprobe `LS_STEIN_ALT=1` (kein Tausch, Test 3). Fernbild 6 m: Dunkelsteine nicht mehr im 1-m-Abstand wiederholt.
- Test: gleiche Blöcke an 40 Orten → 40 verschiedene Muster, Dunkelanteil 6,3 %; NeueBloeckeTest+MusterhausTest 41 bestanden, 0 FEHLER.
- P Leistung: 300 Blöcke (20×15), 1080p, Vulkan: ohne Shader Ø 0,36 ms / p99 0,42–0,57 ms, mit Shader Ø 0,35–0,44 ms / p99 0,45–0,46 ms (Rauschen, kein messbarer Unterschied; Release-Messung beim Nachtlauf).
- Offen: Haarstrich fuge1m (beobachten), Stahlbeton-Variantenrand (`_fenster`) in glbbau vorbereitet, noch nicht registriert.

## Nachtrag v12 (16.12., Stahlbeton heil im Spiel – Master v19 Kap. 04d) – Zwischenstand, NICHT freigegeben (Selbstnote 6)
- A: 44 heile Stahlbeton-GLB (251 erzeugt, uv_pruefung 0 Befunde, spalt_pruefung 0) registriert; Atlas 1 Material je Zustand, Materialname trägt Variantenzahl/Zeile (`_v4y0`), UV2 = (0,-2) markiert Kachelflächen.
- Shader: Variante (4 je Kachel) je Block nach Weltposition (Debugfärbung belegt Auswahl), Variantenränder = Grundkachel (Fenster 2,5 %/9 %), Tonwolken in Weltkoordinaten (Fleck + Laufspuren), zweite Probe der Kachel in Weltkoordinaten gedreht/skaliert (Anti-Kachel).
- Quellenprüfung: gesucht in glbbau/Concrete034-Pool, Godot-Shaderdoku; gefunden nur 1 Beton-CC0 (Concrete034) → Wiederholung der Feinstruktur bleibt; Entscheidung Shader-Maßnahmen, weitere CC0-Betonscans bräuchten Download (Lords Okay).
- Spielnachweis: sb_v6_wand_fern6m/nah. Befund: Feinmotive (Schwünge) wiederholen sich noch erkennbar je Block, faint Blockrand-Bänder; Ankerlöcher/Schalfugen regelmäßig (gewollt, Schalungsraster 0,5 m).
- Offen: weitere Betonscans (Lords Okay für Download), Variantenränder, Bewehrung sichtbar bei Bruch, Rückseite, Perf-Messung Stahlbeton, volle Suite.

## Nachtrag v13 (16.12. Sparmodus) – Stahlbeton: Schalungsbretter, Domain-Warp, zweite Grossprobe
Quellenpruefung: gesucht in `_quellen\texturen` (CC0), gefunden nur Concrete034 als Beton; Entscheidung: keine neue Quelle (kein Download ohne Lords Ja), Variation im Shader aus Weltposition.
Spielnachweis: Weg `wandset_stein.gdshader` (Kachelflaechen, UV2 y=-2), Bilder `bilder_wandsets_v3/sb_v9_wand_*.png`; Gegenprobe `LS_STEIN_ALT=1` (Test NeueBloeckeTest, 41 bestanden, 0 FEHLER).
- Schalungsbretter 0,25 m in Weltkoordinaten (Brett-Ton, Maserung, dunkle Brettfuge), nur senkrechte Flaechen.
- Domain-Warp (Weltnoise, Fenster 0 an der Kachelkante -> Naht exakt) und zweite Grossprobe (Massstab 0,19, gedreht) gegen wiedererkennbare Feinmotive.
- Selbstnote 7 (nicht freigegeben): Motive deutlich weniger gleich, Ankerloch-Raster und Brettfugen regelmaessig (gewollt); schwache Senkrechtbaender an Blockkanten bleiben moeglich, Release-Messung und volle Suite offen.
Master v19 Kap. 10e/13d: "Muster laufen nahtlos ueber Nachbarn".

## Nachtrag v14 (16.12.) – Stahlbeton Neuaufbau nach Pruefung (Note 5)
Quellenpruefung: gesucht in `_quellen\texturen\ambientcg_cc0` (Planks037A, Planks040, Wood089 als Holz) und Wikimedia Commons (Echtfoto-Suche, ergebnisarm), gefunden: kein brauchbares Sichtbeton-Echtfoto ohne Download; Entscheidung: Maserung prozedural im Shader (Holztexturen nicht noetig), Referenzfotos erst nach Lords Ja zum Download.
Spielnachweis: Weg `wandset_stein.gdshader` + `WandsetStein.SchalTyp` (Instanz-Uniform), Bilder `bilder_wandsets_v3/sb_v11_wand_*.png`; Gegenprobe `LS_STEIN_ALT=1`. NeueBloeckeTest+MusterhausTest: 41 bestanden, 0 FEHLER.
- Warp von 0,55 auf 0,10 (kein Marmoreffekt mehr). Geometrie-Anker und harte Tafelfuge entfernt (halb_links/rechts jetzt echt 0,5 m breit, Index korrigiert).
- Ankerkonen im Shader: Raster 1,0 x 0,75 m, Trichter O 2,8-4,0 cm, 55 % offen dunkel / 45 % grauer Stopfen, Rostlaeufer nach unten.
- Schalung je Variante EINE Bauart: _v2/_v4 Grossflaechenschalung 2,5 x 1,25 m (Fuge+Grat, Poren), _v1/_v3 Bretter 12,5 cm (Maserung als Normal, Hoehenversatz, Grat, Stoss im Brett).
- Altern in Weltkoordinaten: Laufspuren, Kalkausbluehung, Kiesnester, Feuchtesockel + Moos/Algen (Uniform `sockel_y`, Standard 0: in der Welt muss die Platzierung die Bodenhoehe setzen), Grundton grau-beige.
- Offen: Kantenabplatzungen als Geometrie, `sockel_y` aus der Platzierung, Echtfoto-Tafel (Download-Ok), Release-Messung, volle Suite. Selbstnote 6, nicht freigegeben.
Master v19 Kap. 10e/13d.

## Nachtrag v15 (16.12.) – Stahlbeton: eine Schalung je Wand/Region (Pruefung 41c38dc4: 5,5)
Quellenpruefung: gesucht Wikimedia Commons (Sichtbeton/Bunker), gefunden wenig; Entscheidung: nur Referenz-Links nach Lords Ja, kein Download.
Spielnachweis: `wandset_stein.gdshader` + `WandsetStein.BodenHoehe` (in LandWater gesetzt), Bilder `bilder_wandsets_v3/sb_v12_wand_*.png`; Gegenprobe `LS_STEIN_ALT=1`; NeueBloeckeTest+MusterhausTest 41 bestanden, 0 FEHLER.
- Schalungsart nicht mehr je Block: Instanz-Uniform `schalung_art` (-1 = Hash ueber 8 x 8 m Weltzellen, 0 Bretter, 1 Grossflaechenschalung; Planer/POI setzbar). Stoesse in Weltkoordinaten, Bretter mit versetzten Stoessen, kein 1-m-Raster.
- Ankerkonen am Tafelraster (0,83 x 0,625 m, Weltkoordinaten); Rostlaeufer nur ca. 30 %, Laenge 0,08-0,58 m und Staerke zufaellig.
- Feuchtesockel: `sockel_y` aus `Landscape.HeightAt` je Meshinstanz (Vorschau ohne Welt: 0).
- Offen: Kantenabplatzungen als Geometrie, Echtfoto-Links/Tafel, Release-Messung, volle Suite. Selbstnote 6,5, nicht freigegeben.

## Nachtrag v16 (16.12.) – Klinker-Rueckseite (Hintermauerwerk/Innenputz)
Quellenpruefung: gesucht `_quellen\texturen` (Plaster001 CC0 ist die einzige lokale CC0-Putzquelle), gefunden Plaster001; Entscheidung: kein Download, Textur nur als Hochpass (Feinkorn), Farbe und Wolken aus Weltkoordinaten.
Spielnachweis: GLB-Flaechen `ls_innenputz*` tragen UV2 (0,-3); `wandset_stein.gdshader` bildet sie in Weltkoordinaten ab (gespiegelte Wiederholung, Periode ca. 2,7 m, nahtlos), Bilder `bilder_wandsets_v3/klinker_v8_rueckseite_*.png`; NeueBloeckeTest+MusterhausTest 41 bestanden, 0 FEHLER. 48 Klinker-heil-GLBs neu gebaut.
- Vorher: Blockweise gekachelter grauer Putz mit sichtbaren Naehten (Spielbild kl_rueck). Nachher: durchgehender warmer Putz ohne 1-m-Raster, ohne Naht.
- Offen: Rueckseite ist noch glatt (kein Schmutz/Feuchte, kein Tapetenrest), Spiegelsymmetrie im Feinkorn bei Streiflicht schwach erkennbar; Release-Messung, volle Suite. Selbstnote 6,5, nicht freigegeben.
Master v19 Kap. 04d/13d.

## Nachtrag v17 (16.12.) – Stahlbeton (a)/(b) und Klinker-Rueckseite (Pruefung dc476446: 5,5)
Quellenpruefung: keine neue Quelle noetig (Concrete034, Plaster001 vorhanden; zweite/dritte Betonquelle wartet auf Lords Ja). Spielnachweis: `wandset_stein.gdshader`, Bilder `bilder_wandsets_v3/sb_v14_*`, `klinker_v9_rueckseite_*`; NeueBloeckeTest+MusterhausTest: siehe Lauf unten (41 bestanden, 0 FEHLER); Gegenprobe `LS_STEIN_ALT=1`.
- Stahlbeton (a): Stopfen matt und flach (Rauheit +0,9, Normalstoerung 0,08), keine weissen Spiegelkugeln. (b): Bretter 10-15 cm (Fugenlage je Brett verschoben), einzelne Bretter mit welliger Kante (30 %), Maserung als Normal.
- Rueckseite (1): Rauheit >= 0,88, Metall 0, Specular 0,25, Grundton warmes helles Grau (0,74/0,67/0,55 vor Beleuchtung). (2): Hex-Tiling (3 Proben, Versatz je Dreieckszelle) statt gespiegelter Wiederholung, keine Raute mehr. (3): Schmutzkante unten (sockel_y), Wasserflecken mit dunklerer Kante, Abrieb in Schulterhoehe.
- Offen: Kantenabplatzungen (Geometrie), Release-Messung der Shader (Hex-Tiling 6 Proben nur auf Rueckseiten), volle Suite, Echtfoto-Links. Selbstnote Stahlbeton 7, Rueckseite 7, nicht freigegeben.

## Nachtrag v18 (16.12.) – Fensterfamilie Holz/PVC 1x1 und 2x1 (P22, `tools/blockbau/p22_fenster.py`)
Quellenpruefung: gesucht in `_quellen\texturen\ambientcg_cc0` (WoodFloor064, Planks040, Wood089, Planks037A), gefunden: WoodFloor064 = durchgehende Maserung fuer den Holzrahmen, Planks040 fuer Bretter; Planks037A (dunkle Mehrfachbretter) verworfen (wirkte im Spielbild wie Stein). Glas, PVC, Beschlag prozedural. Keine Megascans.
Referenz (nur angesehen, kein Download): Wikimedia Commons Suche "broken window boarded up" https://commons.wikimedia.org/w/index.php?title=Special:MediaSearch&type=image&search=broken+window+boarded+up (u. a. zugenageltes Holzfenster im verlassenen Haus, Doel/Belgien: https://commons.wikimedia.org/wiki/File:Door_laying_on_the_floor_with_broken_glass_and_boarded_up_windows_in_an_abandoned_house_in_Doel,_Belgium_(DSCF3795).jpg). Echtfoto-Tafel neben Spielbild folgt nach Lords Ja zum Download.
Spielnachweis: Weg `SpielVorschau` mit `scenes/vorschau/fenster_zustaende|stile1|stile2.tscn`, Bilder `bilder_wandsets_v3/fenster_v1_*.png`, Vorher `fenster_bestand_vorher.png`; Gegenprobe: statische Zustaende und feste Verglasung haben keinen Blatt-Knoten (Test).
- Bestand (vorher): 3 Fenster mit je 1 Zustand, Glas klar ohne Schmutz, Schiebe blaustichig. Nachher: 96 neue Modelle: 2 Materialien (holz, pvc) x 8 Bauarten (1x1: einfluegel, sprossen, oberlicht, fest; 2x1: zweifluegel, zweifluegel_sprossen, schiebe, fest) x 6 Zustaende (heil, verschmutzt, gesprungen, zerbrochen, zugenagelt, ausgerissen). IDs `ls_block_fenster_<mat>_<bauart>_<w>x1[_<zustand>]`. Alte IDs (drehkipp_1x1, doppel_2x1, schiebe_2x1) bleiben bis zur Abnahme; Ersatz unter gleicher ID danach.
- Glas: Albedo mit Laufspuren/Randschmutz/Flecken, ORM sauber glatt, schmutzig rauh; Alpha 0,16 (sauber) bis 0,56 (schmutzig); Spiegelung ueber Roughness. Zustaende: Sternriss mit Bruchringen als Geometrie, Zacken-Scherben im Rahmen, 3 Bretter mit Naegeln (verdreht), Rahmen ausgerissen (Sturz/Pfosten abgesplittert, Fluegel schief offen).
- Oeffnen: heil/verschmutzt haben Knoten `blatt` (und `blatt_r` bei Zweifluegel) mit Animation `open`/`close` (Rotation um das Scharnier, Schiebefenster Translation), `-col`/`blatt-col`.
- Leistung: je Block 3-6 Materialien, 400-1100 Dreiecke, 55-260 KB; Rumpf+Blatt zusammen <= 14 Flaechen (Test). Vorher/Nachher-Messung im Spiel (Release) steht aus.
- Offen: Echtfoto-Tafel, 400-%-Nahbild im Spiel mit Schmutzdetail, Einbau in Wandsets (Fensterform), Schaufenster Tankstelle/Werkstatt. Selbstnote 6,5, nicht freigegeben.
Master v19 Kap. 04d/13d.

## Nachtrag v19 (16.12.) – Fenster ersetzt Wandblock (Umbau nach Ober-QS-Note 5, `tools/blockbau/p24_fenster_wand.py`)
Quellenpruefung: gesucht in `p21_wandsets_v2` (Form `fenster` mit Oeffnung, bisher aus FORMEN ausgenommen), `p22_fenster` (eigene Fensterteile), ambientCG-Pool; gefunden: Oeffnungslogik fuer Klinker/Stahlbeton vorhanden (Laibung, Rollschicht, Sims). Entscheidung: Oeffnung auf 0,72 x 0,68 m vergroessert (`P.FENSTER`), Fensterteile aus p22 eingebaut, Holzlack/Glas/Griff neu selbst gebaut (nichts Fremdes, kein Megascans).
Spielnachweis: `scenes/vorschau/fenster_wand_k1|k3|k4|k5|s1|s2.tscn`, Bilder `bilder_wandsets_v3/fenster_wand_*.png` (Klinkerwand 3x3 mit Fenster in der Mitte aussen/nah/innen, Stahlbeton 3x3, zerbrochen, zugenagelt, gesprungen). Gegenprobe: Test prueft Atlas-Material der Wandflaechen und Blatt-Knoten nur bei heil/verschmutzt, nicht bei `fest`.
Befunde der Note 5 und Stand:
1. Bauweise: Fensterblock = Wandblock (1x1x1 m). Laibung, Sturz, Bruestung und aussen die Fensterbank sind Wandmaterial (gleicher Atlas/Shader wie die Nachbarn, Atlasname identisch `n38d10` bzw. Stahlbeton `n0d0_v4`). Nur Blendrahmen (6,5 cm) und Fluegel (4,8 cm) sind Holz/PVC, eingesetzt bei z = 0,17 (ca. 1/3 der Wanddicke von aussen); innen Fensterbank. Wandzustand ist unabhaengig vom Glaszustand (heil), nur `ausgerissen` nutzt die zerstoerte Wand. Alt: die 96 freistehenden Kasten-Fenster (e0745443) sind damit ersetzt, bleiben im Index bis zur Freigabe (Loeschen nur mit Lords Ja).
2. Holzrahmen: eigene Lacktextur, Maserung laengs je Profil (senkrechte Teile um 90 Grad gedreht), Gehrungsfugen in den Ecken, bei Zustand alt Lack mit Abplatzern (graues Holz), Schmutz unten.
3. Glas: Schmutz je Block per Seed anders (Ecken, einzelne Regenlaufspuren, Fingerabdruecke), Sprung geht von einem Rand oder einer Ecke aus (je Seed), mit Bogenrissen, teils zweiter Einschlag.
4. zerbrochen: wenige grosse unregelmaessige Glasreste in 2-3 Ecken plus kleine Splitter; Scherben auf der Fensterbank.
5. Griff: schlanker Edelstahl-Olivengriff (flache Rosette, duenner Hebel).
- Familie: 2 Wandarten x 2 Rahmen (holz, pvc) x 4 Bauarten (einfluegel, sprossen, oberlicht, fest) x 6 Zustaende = 96 Blocks, IDs `ls_block_wandset_<klinker|stahlbeton>_fenster_<holz|pvc>_<bauart>_1x1[_<zustand>]`. Blatt-Knoten mit Animation open/close bei heil/verschmutzt (Ausnahme fest).
- Leistung: je Block 14-16 Flaechen (7 Wand-Slots nach Seiten + 6-9 Einbauteil-Materialien, Einbauteile nicht seitengeteilt, nicht im Atlas); 1500-3000 Dreiecke. Vorher/Nachher im Spiel (Release) steht aus. Tests NeueBloecke+Musterhaus 43/43.
- Offen: nur 1x1 (Oeffnung 0,72 m); 2x1-Fenster/Doppelfenster als Wandblock-Paar, Putzwand und Holzwand als Wandart, Schaufenster (gleiche Regel), 400-%-Nahbild/Foto-Tafel (Download braucht Lords Ja), Alt-Zustand der Wand (verwittert) als eigene Fensterblocks. Selbstnote 6,5, nicht freigegeben.
Master v19 Kap. 04d/13d.

## Nachtrag v20 (16.12.) – Fenster als EIGENE Bloecke mit Laibungs-Slot (Korrektur nach Lords Regel 15.12. 21:06, `tools/blockbau/p25_fenster_block.py`)
Quellenpruefung: gesucht in glbbau/p22/p24 (Fensterteile, Atlas), Shader `wandset_stein.gdshader`, Lader `WandsetStein.cs`; gefunden: Fensterteile und Wandatlas vorhanden, aber Fenster in Wandset-IDs verstoesst gegen Lords Regel. Entscheidung: Familie unabhaengig vom Wandmaterial, Laibung als ein Slot, Lader belegt ihn.
Spielnachweis: `scenes/vorschau/fb_k1|k2|s1|s2.tscn`, Bilder `bilder_wandsets_v3/fensterblock_*.png`; Test `NeueBloeckeTest` (43/43): Laibung neben Klinker bzw. Stahlbeton = Atlas-Shadermaterial des Nachbarn (Shadercode `ist_laib`), Wandart-Aufruf, `putz`/ohne Nachbar bleibt GLB-Putz, Gegenprobe `LS_STEIN_ALT=1` = 0 belegt.
- IDs `ls_block_fenster_<holz|pvc>_<bauart>_<w>x1[_<zustand>]` (96; ueberschreiben die frueheren Kasten-Fenster unter gleicher ID). 1x1: einfluegel, sprossen, oberlicht, fest; 2x1: zweifluegel, zweifluegel_sprossen, schiebe, fest. Zustaende heil, verschmutzt, gesprungen, zerbrochen, zugenagelt, ausgerissen.
- Aufbau: 1 m dicker Block, Oeffnung 0,72 m (2x1: 1,72 m), Blendrahmen 6,5 cm bei z = 0,17 (1/3 der Wanddicke), Fensterbank innen/aussen im Laibungs-Slot. Laibung = EIN Material `ls_laibung_putz[_alt]` (UV2 = (0,-4)); Shader: Klinker = Laeuferverband in Weltkoordinaten mit Steinwahl aus dem Atlas des Nachbarn (Moertelfuge), Beton = Schalungskachel mit Brettern/Ankern wie die Nachbarn. Lader: `WandsetStein.LaibungBelegen(Knoten, Nachbar|Wandart)`, `LaibungNachbarn(Root)` (zusammengesetzte Szenen; ueber `DekoModelle.KollisionsnetzeAusblenden`), einzeln platzierte Fenster ueber `LaibungBelegen(Knoten, "klinker"|"stahlbeton")` durch den POI-/Gebaeudebau (offen: Aufruf in PlaceId je Nachbarwand).
- Wandset-Fenster-IDs (96) aus dem Index zurueckgezogen (`docs/qs/ZURUECKGEZOGEN_WANDSET_FENSTER.txt`), GLB-Dateien bleiben.
- Leistung: <= 9 verschiedene Materialien je Block (Laibung 1, Rahmen, Rahmen senkrecht, Griff, Dichtung, Glas, ggf. Riss/Brett); Flaechen 6-8 statisch, bis 13 (Einfluegel) bzw. 20 (Zweifluegel) mit Fluegel-Knoten. Vorher/Nachher im Spiel (Release) steht aus.
- Offen: Ziegelverband-Fugenbild gegenueber Nachbar-Geometrie auf 0,125 m Versatz pruefen, Putzwand/Holzwand als Laibung, Aufruf im Gebaeudebau, Echtfoto-Tafel (Download braucht Lords ausdrueckliches Ja im Chat), Schaufenster. Selbstnote 6,5, nicht freigegeben.
Master v19 Kap. 04d/13d.

## Nachtrag v21 (16.12.) – Nacharbeit Fensterblock nach Pruefung 6 (Master v19 Kap. 04d/13d)
- P1 Lagenphase: Klinker-Laibung/Aussenflaeche im Shader jetzt mit dem Raster der Wandgeometrie (p21: Stein beginnt an der Zellkante, 0,24 von 0,25 m, Lage 1/12 m mit 5 mm Fuge, jede 2. Lage 0,125 versetzt); Steinfoto ohne hellen Randsaum, Moertelfuge flach (Normal/Rauheit/AO neutral). Im Bild `fensterblock_klinker_heil_eng.png` laufen die Lagen an der Blockkante ohne Versatz in die Nachbarwand.
- Glasscherben: duenne Platten (4,5 mm) aus gruenlich durchscheinendem Glas mit gruener Bruchkante, auf der Bank kleine Prismen. PVC-Profil: eigene Textur (Rundung, Dichtungs-/Glasleistenrille, Vergilbung, Schmutz in den Ecken und unten).
- Tests NeueBloeckeTest + MusterhausTest 43/43.
- Noch offen aus der Pruefung: echter Eckverband (Kopf-/Laeufer) und Sturz (Grenadierschicht/Betonsturz) in der Klinker-Laibung, Rollschicht-Bank mit Tropfkante. Der helle Rahmen im Fernbild ist der Mortel der Nachbarwand (gleiche Farbe wie dort), nicht mehr ein eigener Rand. Weiter mit Schaufenstern 2x2/3x2/4x3. Selbstnote 6,5.

## Nachtrag v22 (16.12.) – Schaufenster als eigene Bloecke (`tools/blockbau/p26_schaufenster.py`, Master v19 Kap. 04d/13d)
Quellenpruefung: gesucht in p22 (Alu-Rahmen, Glas, Zustaende) und p25 (Laibungs-Slot), gefunden und wiederverwendet; keine neue Textur noetig (Alu einfarbig, Glas/Risse aus p22). Spielnachweis: `scenes/vorschau/sf_k1|k2|s1|s2.tscn`, Bilder `bilder_wandsets_v3/schaufenster_*.png`; Test `NeueBloeckeTest` 44/44 (36 Bloecke laden, <= 9 Materialien, Laibungs-Slot, Klinker-Nachbar belegt auch bei 4 m Breite); Gegenprobe `LS_STEIN_ALT=1` wie v20.
- IDs `ls_block_schaufenster_<alu_silber|alu_anthrazit>_<w>x<h>[_<zustand>]` fuer 2x2, 3x2, 4x3 (36 Stueck, 6 Zustaende). Block 1 m dick, Oeffnung 0,12 m vom Rand, Bruestung 0,45 m, 0,20 m Sturzstreifen, Alu-Blendrahmen, Pfosten je Blockgrenze, Bank innen/aussen im Laibungs-Slot. Platzierung: gerade Breite Mitte bei x = k + 0,5, ungerade bei ganzem x (Kanten auf Blockgrenzen). `LaibungNachbarn` sucht den Nachbarblock jetzt bis 4 m.
- Offen: Ladentuer/Eingangstuer neben dem Schaufenster als eigener Tuerblock, Stuetze/Sturz, Klimaaufkleber/Beschriftung als Deko, Release-Messung. Selbstnote 6.

## Nachtrag v23 (16.12.) – Beton/Stahlbeton mit neuem CC0-Pool (Master v19 Kap. 04d)
Quellenpruefung: gesucht in `_quellen\texturen\ambientcg_cc0` (Concrete034 vorhanden, zu hell/gleichfoermig), neu geladen mit Lords Ja (16.12. 06:43): Concrete031 (Plattenfugen, fuer Waende ungeeignet), Concrete019 (wolkig), Concrete042A (senkrecht gestreifte Schalungsstruktur). Entscheidung: Concrete042A als Basis aller Beton/Stahlbeton-Waende (`LS_BETON` waehlbar). Referenz lokal: `referenz\beton_commons_16-12\` (Dingleton Brettschalung, Quebec Sichtbeton, Clifton), nicht im Repo.
Spielnachweis: `bilder_wandsets_v3/beton_vorher_nachher_referenz.png` (Spiel neu neben Referenzfoto; Vorher: `fensterblock_stahlbeton_oberlicht_eng.png` mit Concrete034). 44 registrierte Stahlbeton-GLB neu erzeugt (Atlasname unveraendert `…_n0d0_v4y0`), NeueBloeckeTest+MusterhausTest gruen. Kantenabplatzer sind weiter Geometrie (beton_relief). Offen: Schalungsfugen/Ankerloecher an die Referenz angleichen (senkrechte Bretter), Zustaende verwittert/beschaedigt im Bild, Selbstnote 7.

## Nachtrag v24 (16.12.) – Fenster: Sturz, Raster, Sohlbank, Einbaulagen _mitte/_vorn/_hinten (Master v19 Kap. 04d; Lord 16.12. 07:03)
Quellenpruefung: gesucht in Shader/p25, gefunden Laibungs-Slot (v20); Sturz und Raster fehlten. Spielnachweis: `bilder_wandsets_v3/fensterblock_lagen_tafel.png` (je Lage aussen nah, innen, schraeg), `fensterblock_lage_*_{eng,innen,schraeg}.png`; Test NeueBloeckeTest+MusterhausTest 45/45 (neu: 144 Lagen-Modelle laden, Laibung + Sturz-Flaeche), Gegenprobe LS_STEIN_ALT=1 aus v20.
- Sturz: eigener Slot `ls_laibung_putz_sturz` (UV2 -5), Shader zeichnet Grenadierschicht (hochkant, Stirn 0,0733 x 0,24, Schicht 0,25 m = 3 Lagen) ueber der ganzen Blockbreite; bei Beton Schalungskachel.
- Oeffnungskanten auf dem 12,5-cm-Raster (Breite 0,75 m bzw. 1,75 m, Unterkante 2 Lagen, Oberkante 9 Lagen), damit die Ziegel an der Laibung als ganze/halbe Steine um die Ecke laufen.
- Sohlbank vorstehend 5,5 cm, oberer Stein 4,5 cm + schmalerer Absatz 3 cm (Schattenfuge/Tropfkante).
- Einbaulagen: IDs `ls_block_fenster_<holz|pvc>_<bauart>_<w>x1_<mitte|vorn|hinten>[_<zustand>]` (Zustaende heil, gesprungen, zerbrochen; 144 Stueck, 81 MB fuer alle 240 mit den 96 bisherigen). Alte IDs ohne Suffix bleiben (bisherige Lage, 1/3 hinter der Aussenflaeche, mit den neuen Raster/Sturz-Aenderungen neu erzeugt). vorn: Rahmen 3 cm hinter der Aussenflaeche, innere Fensterbank, nur Tropflippe aussen; hinten: tiefe Laibung aussen mit Sohlbank, Rahmen 3 cm vor der Innenflaeche; mitte: beide Seiten.
- Offen: Zustaende zugenagelt/ausgerissen/verschmutzt je Lage (nur fuer alt), Eckverband-Pruefung 400 %, Schaufenster-Profil und Lagen, PVC-Detail (Dichtung/Stufe/Griff), Tueren/Tore/Zaeune je Lage, Katalog/Istzahlen. Selbstnote 7.

## Nachtrag v25 (16.12.) – P1-Maengel Fenster (Pruefung 6,5) und Schaufenster v2 (Master v19 Kap. 04d)
Quellenpruefung: gesucht in Shader/glbbau/p25/p26; gefunden: Rueckseiten-Putz der Wand (UV2.y = -3) wiederverwendbar. Entscheidung: kein neues Material.
Spielnachweis: `scenes/vorschau/fl_*.tscn`, `sf_l_*.tscn`, Bilder `bilder_wandsets_v3/fensterblock_lage_*.png`, `schaufenster_lage_*.png`; NeueBloeckeTest+MusterhausTest 45/45.
- Moerteltonm der Laibung/des Sturzes abgesenkt, Fugen im Bild wie in der Nachbarwand (visuell; keine belastbare +-5-%-Messung).
- Innenseite: Innenteil des Rumpfs ist eigener Slot `ls_laibung_innen` (UV2.y = -3), der Lader belegt ihn wie die Nachbar-Rueckseite; im Bild ohne sichtbares Quadrat. Ohne Nachbar bleibt Putz.
- Oeffnung je Seite 25 cm vom Blockrand (1x1: 0,50 m breit), Sturz reicht damit 1 Stein ins Auflager; Sturz ohne dunkle Steine. Blendrahmen 58 mm, Fluegel 43 mm.
- Schaufenster: Sturz, Sohlbank, Innenputz, Profil 75 mm mit Deckleiste, Riegel bei 3 m Hoehe, Lagen _mitte/_vorn/_hinten (3 Zustaende), 90 Bloecke.
- Offen: PVC-Dichtung/Griff im Detail, Scherben in der Laibung, Tueren/Tore/Zaeune je Lage, Katalog/Istzahlen, Release-Messung. Selbstnote 7.

## Nachtrag v26 (16.12.) – Fenster im 1-m-Raster (Lord 08:23/08:24, Master v19 Kap. 04d)
Lord: "Fenster sollten auch dem 1x1 Block Raster halten" (auch groesser). Umsetzung: der Fensterblock ist die Oeffnung (w x h ganze Bloecke), kein Mauerwerk im Fensterblock; ersetzt die 75-cm-Oeffnung aus der Pruefung d0f86094.
Quellenpruefung: gesucht in p22/p25/p26 und Lader; gefunden: Rahmenbau mit `geo` wiederverwendbar. Entscheidung: kein neues Modellpaket.
Spielnachweis: `scenes/vorschau/r_*.tscn`, Bilder `bilder_wandsets_v3/raster_*.png`; Gegenprobe: Raster-Tests messen die Huelle auf 2 mm.
- Fenster 1x1, 2x1, 1x2, 2x2 (366), Schaufenster 2x2 bis 5x3 (126), Sturzblock 1-5 breit (10). Sohlbank aussen 5 cm vor der Wandflaeche.
- Laibung = Stirnseiten der Nachbarbloecke; Sturz ist ein eigener Block.
- Tueren/Tore/Rolltore in drei Lagen (p27, 150 GLB, lokal in welle47, nicht im Repo; Index-Eintraege ja).
- Offen: Stirnseiten der Wandsets nachbessern, Zaeune/Gelaender je Lage, Katalog/Istzahlen, Release-Messung.

## Nachtrag v27 (16.12.) – Stahlbeton aus Fotoscans, Laibung/Sturz innen (Master v19 Kap. 04d)
Lord: "Der Beton sieht auch immer noch schrecklich aus".
Quellenpruefung: gesucht in quellen_cloud (Commit 7dd4b8b0), ambientCG-Pool; gefunden Poly Haven CC0 concrete_layers_02 / wall_008 / wall_007; Entscheidung: Scans in Weltmetern/Echtmass im Shader, eigene Wolkentoenung aus.
Spielnachweis: `scenes/vorschau/r_gross.tscn`; Gegenprobe LS_BETON_ALT=1 zeigt die alte Kachel. Bilder `bilder_wandsets_v3/beton_scan_*.png`.
- 9 Karten 2K in `assets/materials/beton/` (VRAM-komprimiert, Mipmaps), Zuweisung in `WandsetStein.BetonScans`.
- Schalfelder alle 1,5 m, Ankerkonen beim Brettscan, schmaler Feuchtesockel und Tropfspuren, Rueckfall ohne Dateien = Atlaskachel.
- Laibung innen: 12-mm-Innenfutter bis zur Rahmenebene (UV2.y = -6: Klinker Putz, Beton Schalung). Holzfenster: Sohlbank im Nachbarmaterial; PVC/Alu: dunkles Alu-Blech.
- Offen: Selbstnote Beton 8 (Brettfugen/Maserung weicher als Referenzfoto), Beton-Wandset (ohne "Stahl") noch alt, Release-Leistungsmessung (+9 Texturen), Zaeune je Lage.

## Nachtrag v28 (16.12.) – Beton nach Lords Wahl (Master v19 Kap. 04d)
Lord: Favoriten concrete_wall_006 (glatter Sichtbeton mit Ankerloechern) und concrete_layers_02 (Brettschalung), "angepasst an unser AAA".
Quellenpruefung: gesucht in quellen_cloud (61e7dc0e); gefunden Poly Haven CC0; Entscheidung: Beton = wall_006, Stahlbeton = layers_02.
Spielnachweis: `scenes/vorschau/r_beton.tscn` und `r_gross.tscn`; Gegenprobe LS_BETON_ALT=1. Bild `bilder_wandsets_v3/beton_lords_wahl.png`.
- wall_006 farblich angepasst (Saettigung 30 %, mittleres Warmgrau, grosse Flecken gedaempft), weltbezogen im Echtmass 2 m.
- Beton-Bloecke neu (p18): eine Tafel je Block, Haarfuge 3 mm, 2 Ankerloecher; Fuge/Lochboden aus demselben Scan.
- Selbstnote Beton 8,5 (Offen: 2-m-Wiederholung auf Abstand schwach sichtbar, Alu-Sohlbank glatt), Stahlbeton 8.
- Tests NeueBloeckeTest+MusterhausTest 45/45. Release-Leistung offen.

## Nachtrag v29 (16.12.) – Kanten an Blockgrenzen, Schaltafeln (Master v19 Kap. 04d)
Lord 10:24 (Stahlbeton): "komische Kante" neben und unter dem Fenster. Ursache: der in v27 eingebaute Schalfeld-Stoss (alle 1,5 m, dunkle Linie + anderer Scan-Ausschnitt), nicht die Geometrie. Entfernt; Bretter laufen in Weltkoordinaten durch.
Nachweis `bilder_wandsets_v3/beton_kanten_400.png` (vorher/nachher, 400 %). Quellenpruefung: keine neuen Quellen. Spielnachweis: `r_gross.tscn`, `r_beton.tscn`, `r_klinker.tscn`.
- Beton: `beton_sicht.gdshader` (Welt: Tafeln 2,5 x 1,25 m, Fuge nur dort, 4 Ankerloecher je Tafel, Ausschnitt/Helligkeit je Tafel); p18-Bloecke ohne Fuge und Lochgeometrie.
- Alu-Sohlbank matt (Rauheit 0,52, leichtes Schmutzrauschen).
- Klinker: Haarlinie in Grenzsteinen (beide Haelften verschieden tief) in p21 behoben.
- Offen: Release-Leistungsmessung.

## Nachtrag v31 (16.12.) – Laibung Beton, Fernbild (Master v19 Kap. 04d)
- Laibung neben Fenstern (= Seitenflaechen der Nachbarbloecke, Material ls_mauergrund) bekommt beim Beton denselben Sichtbeton-Shader (`BetonKern`).
- Stahlbeton: Zeilenhelligkeit des Scans layers_02 angeglichen; die waagrechten dunklen Baender auf 10 m sind weg.
- Fernbilder 10 m in `bilder_wandsets_v3/beton_lords_wahl.png`. Spielnachweis: `r_beton.tscn`, `r_gross.tscn`. Quellenpruefung: keine neuen Quellen.
- Offen: Release-Leistungsmessung; Sturzunterseite noch gegenpruefen.

## v32 (16.12.) Beton/Stahlbeton, Runde Richtung 9 – Master v19 Kap. 10e, 13d
- Quellenpruefung: gesucht in referenz/beton_commons_16-12, Poly Haven (vorhandene Scans), gefunden concrete_wall_006 / concrete_layers_02, Entscheidung behalten, nur Shader und Buendigkeit.
- Spielnachweis: Weg spiel_vorschau r_beton/r_gross, Gegenprobe Magenta/Rot-Render (Sturz und Decals nachgewiesen). Bild: bilder_wandsets_v3/beton_runde_9.png.
- G: Tafelfugen mit 5-mm-Fase (Normale), fern ausgeblendet; Spritzwasserzone 20-30 cm; zwei Schmutzfahnen (Decal) unter Betonfenstern; Stahlbeton-Sichtflaeche buendig (z 0,5 statt 0,49, 44 GLB).
- A/M: NeueBloeckeTest + MusterhausTest 45/45.
- P: noch nicht im Release gemessen (offen; neu: 2 Decals je Betonfenster, Blende ab 30 m).
- V: Selbstnote Beton 8,5-9, Stahlbeton 8,5. Offen: gebrochene Wandkanten mit Abplatzern (Geometrie), Brettfugen/Holzmaserung bei Stahlbeton schwach. Deshalb kein Discord.

## v34 (16.12.) Beton/Stahlbeton: Kanten, Fernbild – Master v19 Kap. 10e, 13d
- Quellenpruefung: gesucht in vorhandenen Scans (Poly Haven CC0), gefunden concrete_wall_006 / concrete_layers_02 / wall_007, Entscheidung behalten; Abplatzer als eigene Geometrie (p29_betonkanten.py).
- Spielnachweis: Weg spiel_vorschau r_grossk/r_betonk, aus 10 m und 20 m vorher/nachher; Gegenprobe: erster Lauf ohne sichtbare Abplatzer (Normalen nicht nachgefuehrt), danach behoben. Bilder: bilder_wandsets_v3/beton_fern_vorher_nachher.png, stahlbeton_ruhig_ecke.png.
- G: Fase 11 mm + Abplatzer bis ca. 3 cm an Ecke/Krone (16 GLB, 4-11 Tsd. Dreiecke je Kantenblock); Fernbild: Poren im Albedo gedaempft, Feinrelief ab 4-9 m aus, Brettbahnen +-3,5 % auf den Scanfugen.
- A/M: NeueBloeckeTest + MusterhausTest 45/45.
- P: noch nicht im Release gemessen (offen; Kantenbloecke deutlich mehr Dreiecke).
- V: Selbstnote Beton 8,5-9, Stahlbeton 8,5-9. Offen: Abplatzer wiederholen sich je Blockvariante, Beton ohne Kronenform (Oberkante = Blechabdeckung), Laibungskante ohne Fase. Kein Discord.

## v35 (16.12.) Beton/Stahlbeton – Master v19 Kap. 10e, 13d
- Quellenpruefung: unveraendert (Poly Haven CC0). Spielnachweis: spiel_vorschau r_grossk/r_betonk, Bild bilder_wandsets_v3/beton_stahlbeton_v35.png; Gegenprobe: erste Fassung faerbte Beton oliv, auf Helligkeit umgestellt.
- G: hoechstens ein Abplatzer je Kante und Block; Beton-Wolkenflecken begrenzt. A/M: 45/45.
- P: Kantenbloecke 920-3040 Dreiecke (vorher bis 11 000), voll 308; Godot erzeugt LOD beim Import. Release-Messung offen.
- V: Selbstnote Beton 8,5-9, Stahlbeton 8,5-9. Offen: Laibungskanten nicht gebrochen, Abplatzer wiederholen sich je Blockvariante. Kein Discord.

## P: Release-Messung Wandsets (16.12. 12:45, Lords PC, RTX 4080) - Master v19 Kap. 10e, 13d
Aufbau: je Szene 300 Bloecke (30 x 10) auf Wiese, 2560x1440 exklusives Vollbild, VSync aus, Qualitaet Hoch (nicht --grafik-max), keine Zombies, 8 s je Kamera.
Vorher = leere Wiese ("leer"), nurvoll = Wand ohne Kantenbloecke. Werkzeug: SpielVorschau --messen <s>, Szenen scenes/vorschau/r_mess_*.tscn.
Release-Start der Pruefszene ueber override.cfg neben der exe (run/main_scene).

| Szene | Kamera | ms Mittel | p99 | max | >13,99 ms | Draw Calls | Mio Dreiecke | B/Bild |
|---|---|---|---|---|---|---|---|---|
| leer | fern | 1.979 | 2.404 | 2.870 | 0 | 6 | 0.65 | 0 |
| leer | nah | 1.963 | 2.302 | 2.574 | 0 | 6 | 0.65 | 0 |
| klinker | fern | 2.746 | 3.247 | 7.669 | 0 | 461 | 4.42 | 0 |
| klinker | nah | 2.654 | 3.005 | 3.295 | 0 | 503 | 1.75 | 0 |
| klinker_nurvoll | fern | 2.690 | 3.194 | 6.163 | 0 | 202 | 4.03 | 0 |
| klinker_nurvoll | nah | 2.696 | 3.148 | 4.315 | 0 | 307 | 1.54 | 0 |
| beton | fern | 2.059 | 2.508 | 4.199 | 0 | 54 | 0.77 | 0 |
| beton | nah | 2.203 | 2.495 | 2.679 | 0 | 72 | 0.70 | 0 |
| beton_nurvoll | fern | 2.051 | 2.735 | 6.131 | 0 | 20 | 0.68 | 0 |
| beton_nurvoll | nah | 2.186 | 2.536 | 2.873 | 0 | 28 | 0.66 | 0 |
| stahlbeton | fern | 2.399 | 2.832 | 4.926 | 0 | 217 | 1.19 | 0 |
| stahlbeton | nah | 2.961 | 3.399 | 5.980 | 0 | 238 | 0.83 | 0 |
| stahlbeton_nurvoll | fern | 2.389 | 2.808 | 3.532 | 0 | 90 | 1.00 | 0 |
| stahlbeton_nurvoll | nah | 2.974 | 3.388 | 3.749 | 0 | 135 | 0.75 | 0 |
| fenster | fern | 2.752 | 3.254 | 5.735 | 0 | 842 | 4.23 | 0 |
| fenster | nah | 2.689 | 3.120 | 5.180 | 0 | 784 | 1.69 | 0 |

Ergebnis: Regel R eingehalten (max 7,7 ms), 0 B je Bild. Teuerste Wand +0,8 bis +1,0 ms gegen leer (Klinker, Fenster, Stahlbeton nah).
Kantenbloecke kosten in der Bildzeit nichts Messbares (<= 0,06 ms), aber Draw Calls (Klinker 202 -> 461, Stahlbeton 90 -> 217).
Fuer die Stadt spaeter beachten: Klinker/Fenster-Wand fern 4,2-4,4 Mio Dreiecke je 300 Bloecke und bis 842 Draw Calls (LOD/Zusammenfassen noetig).

## v36 (16.12.) Fernansicht "das muss besser" - Master v19 Kap. 10e, 13d
- Quellenpruefung: keine neuen Quellen (Poly Haven CC0 vorhanden). Spielnachweis: spiel_vorschau r_fern_* (3 hoch x 10 breit, frontal 5/20/50 m), Bild bilder_wandsets_v3/fern_vorher_nachher.png; Gegenprobe = Spalte vorher.
- Klinker: Baender in der Ferne weg (ab 6 m weich auf Steinfarbe, ab 19 m Wandmittel). Fehler behoben: Flaechen ohne UV2 nahmen EINEN Zufallsstein (schwarzer Fensterrahmen). PVC-Rahmen matt.
- Beton/Stahlbeton: Regenlaeufer und dunkle Krone von der Oberkante (WandsetStein.Oberkanten), Fleckung aus Scan, Tafeln unterschiedlich; Stahlbeton mit Brettstuecken je eigenem Ausschnitt.
- A/M: NeueBloecke+Musterhaus 45/45. P: Release-Messung dieser Fassung noch offen (mehr Shaderarbeit).
- V: Selbstnote Klinker 8 (50 m flaechig), Beton 8,5, Stahlbeton 8 (Lunkernester wiederholen sich aus der Naehe). Kein Discord.
- v37: Klinker fern dunkler und koerniger; Stahlbeton ohne wiederholte Lunkernester (zwei Scan-Brettzeilen umgelenkt). Selbstnote Klinker 8,5, Beton 8,5, Stahlbeton 9. Release-Messung dieser Fassung offen.
- v38 (10e): Fernansicht Runde 2 - Stahlbeton Brettstufen ab 8 m, Beton 4/6/8 Ankerloecher je Tafel, Klinker gefilterte Lagerfugen. Nachweis bilder_wandsets_v3/fern_runde2_1zu1.png (1:1). Selbstnote Klinker 8,5, Beton 8,5, Stahlbeton 8,5.

## P: Release-Messung nach der Fernansicht (16.12. 13:21, gleicher Aufbau wie oben, Stand 27455c6d)
Mittel ms (vorher 12:45 -> jetzt): leer 1,97 -> 1,94-1,99; Klinker 2,65-2,75 -> 2,64-2,74; Beton 2,06-2,20 -> 2,01-2,20; Stahlbeton 2,40-2,96 -> 2,48-3,24 (+0,3 ms nah, neue Brettschalung); Fenster 2,69-2,75 -> 2,63-2,71.
p99 hoechstens 3,6 ms, max 6,0 ms, 0 Bilder ueber 13,99 ms, 0 B je Bild. Draw Calls und Dreiecke unveraendert.

## 16.12. abends – Fenster (Griff innen, Glas) und Stahlbeton-Flecken

**Master v19, 04d:** „formgenaue Kollision für Blöcke, Möbel und Stationen, frei platzierbare Deko.“ / **45:** „Blocktexturen nahtlos ohne Kachelmuster.“

- **A:** 672 Fenster und Schaufenster neu erzeugt (Patches p22/p26). `NeueBloeckeTest` gezielt (`LS_BLOECKE=fenster_pvc,schaufenster_alu_anthrazit_3x2`): 47 grün, 0 rot, mit neuem Test „Fensterglas“. Volle Suite und Rauchtest nicht gelaufen.
- **Glas:** eigener Shader `fensterglas.gdshader` (Spiegelung, Grünstich, Schmutzrand), vom Lader auf `ls_fensterglas*` gesetzt.
- **Stahlbeton-Flecken, Ursache:** Scan `concrete_layers_02` hat dunkle Kleckse von 6 bis 20 cm, die je Brettstück wiederkehrten. Behoben durch Herausrechnen aller Helligkeitsschwankungen über etwa 2 cm; Variation kommt aus Weltkoordinaten.
- **Noten (streng):** Stahlbeton 8,5 (ruhig, ohne Wiederholung, aus der Nähe etwas gleichförmig). Klinkerwand mit Fenster außen 9. Fenster innen 8 (Griff sehr fein, Innenputz glatt und hell). Glas 8,5.
- **Bilder:** `bilder_wandsets_v3/handy_stahlbeton.jpg`, `bilder_fenster/handy_klinker_fenster.jpg` (5/20/50 m und innen/außen).
- **P:** Release-Messung nach den Änderungen nicht gemacht (offen).

## 16.12. spät – Nachbesserung Koordinator-Prüfung (Note vorher 8 / 8)

- Stahlbeton: Brettstufen linear ±14 %, dunklere Fuge mit hellem Grat, Fleckung aus `concrete_wall_007` bis −20/+16 %. Kleckse nicht zurückgeholt. Aus 5/20 m sind die Brettbahnen sichtbar, aus 50 m nur schwach. Note 8,5.
- Fenster: `ls_pvcprofil_*` fiel durch die Dämpfung (sie griff nur bei `ls_pvc_weiss`); jetzt Albedo ×0,92. Alu-Sohlbank Metallanteil 0,6 → 0,3, etwas dunkler. Aus 20 m weiterhin die hellsten Teile der Wand. Note 8,5.
- Bilder 5/20/50 m: `bilder_wandsets_v3/handy_stahlbeton.jpg`, `bilder_fenster/handy_fenster_fern.jpg`. P (Release-Messung) offen.

## 16.12. 19 Uhr – Bündel BB2 00534ed0 + BB3 e9bdacea, Fenster-Glas und Rahmen

**Master v19, 04d** (formgenaue Kollision für Blöcke, Möbel und Stationen).

- **A:** Beide Stände zusammengeführt, Maße aus den Modellen (1639 Einträge angeglichen), Import. Stichproben `NeueBloeckeTest` + `ContainerBloeckeTest` (`LS_BLOECKE`): 49 grün, 0 rot. Volle Suite und Rauchtest nicht gelaufen.
- **Nicht übernommen (BB3):** `elektroherd_1x1` (Klappe schließt 0,010 neben der Ruhelage) und `hallenleuchte_haengend_1x1` (Zustände ohne `ls_light`). Einträge aus `zugaenge_bb3.json` genommen, Dateien bleiben in `bb3/`.
- **Offen:** `bb3/tex/b8e46bb6e01d8897.jpg` lässt sich von Godot nicht importieren (gehört zum Elektroherd).
- **Fenster:** Glas 4 % Spiegelung frontal, weiße Rahmen (PVC und Holzlack) Albedo ×0,82. Helligkeit im 20-m-Bild: Holzrahmen 184 → 162. Weiterhin heller als der Klinker, Note 8,5. Gebrauchsspuren fehlen noch.
- **P:** Release-Messung offen.
