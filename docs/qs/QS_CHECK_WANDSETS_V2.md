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
