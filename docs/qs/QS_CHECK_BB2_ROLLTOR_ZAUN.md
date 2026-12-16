# QS_CHECK Block-Bauer 2 – Rolltore (p30), Wellblechzaun (p31), Stahltüren (p32), 16.12.2026 (ENTWURF, noch nicht abgegeben)

**Master-Abgleich:** Master v19 Kap. 04d: „Mindestens so viele Blockvarianten wie im Vorbild, formgenaue Kollision für Blöcke …“; Kap. 01d/04d: „Alle Gebäude der Welt bestehen aus denselben herstellbaren Blöcken wie Spielerbauten.“; Kap. 04c/04d: „Texturen in 2K. Blocktexturen nahtlos ohne Kachelmuster.“ S23 (Werkstatt/Tankstelle, Planer WS-03 Rolltor 4×3, WS-05 Schrottzaun). Lord 16.12.: Öffnungen nur ganze Blockzellen (08:23), drei Einbaulagen _mitte/_vorn/_hinten (07:04), Funktionsblöcke bewegen sich im Spiel (15.12. 20:23).

**Quellenprüfung:** Alte Tür/Tor-GLBs (welle4/welle47, BB1) tragen Fab-Texturen → nicht pushbar; BlenderKit-Top-100 ohne Rolltor/Schrottzaun mit Zuständen; Poly Haven hat echte Rolltor- und Wellblech-Scans (painted_metal_shutter, rusted_shutter, worn_shutter, rusty_metal_shutter, corrugated_iron_02, rusty_corrugated_iron, worn_corrugated_iron, …) → Eigenbau der Geometrie, Oberflächen = Echtfoto-Scans CC0 (`quellen_cloud/polyhaven_tore_16-12/QUELLEN.md`). 7-Days-Daten (I:\7 Days Mods) noch nicht gesichtet (Cloud ohne PC-Zugriff) – nachholen.

## A – Aufbau
- Rolltor: Torblock = Öffnung (w × h Zellen). U-Führungsschienen 75×90 mm an den Laibungen mit Bürstendichtung, Abkantung, Ankerschrauben, Fußplatte; Lamellenpanzer als Profilgeometrie (Fuge eingezogen, Bauch), Lamellen exakt auf den Scan-Lamellen (Phase aus Höhenkarte), Rückseite verzinkt; Alu-Endleiste mit Bodengummi, Griffe beidseitig, Schließzylinder; Wickel (Lamellenfugen parallel zur Welle), Welle, Wickelscheiben, Lagerkonsolen, Blende außen mit Abkantungen/Nieten, Getriebemotor mit Kühlrippen, Haspelrad, Haspelkette innen. Unterste Lamellen mit Spritzwasser/Rost.
- Zaun: Vierkantpfosten auf Betonfuß mit Kappe, zwei Riegel innen, gesickte Bleche (Sicken im Raster des Scans), überlappend, leicht schief, verschraubt, Flickbleche; Ecke mit Eckpfosten (L, passt zu um 90° gedrehtem Nachbarn derselben Lage), Ende mit Abschlusspfosten.
## G
Rolltor 4×3: Rahmen 2,7k + Panzer ~2,6k Dreiecke (heil), zerstört 15k. Zaun gerade 2×2: 1,7–6k.
## M
Poly Haven CC0 (siehe QUELLEN.md), Panzer 1K, Nebenteile 512/256, ORM halbe Auflösung. Dateigröße Rolltor 1,1–2,1 MB, Zaun 0,3–0,7 MB.
## P – Leistung
Keine Laufzeitänderung. Rolltor öffnet mit 2 Animationsspuren (Verschieben „blatt“ + Skalierung „panzer“ ohne Kollision). Vorher/nachher nicht gemessen (nur Modelle).
## V – Varianten
Rolltor: 4 Varianten (stahl, alu mit Sichtfenstern, industrie, dunkel) × 6 Größen (3×3, 4×3, 5×3, 5×4, 6×4, 7×4) × 4 Zustände × 3 Lagen = 288. Zaun: 5 Varianten × 4 Formen × 4 Zustände × 3 Lagen = 240.
## Knoten/Spielvertrag
Wurzel `<id>` + `<id>-col`; Rolltor `blatt` (Endleiste) + `blatt-col`, `panzer` (nur Optik); Clips open/close, Ruhelage zu; `_zerstoert` statisch. Zaun statisch `-colonly`.
## Spielbild
Offen – Testpaket `game/assets/neue_bloecke/bb2_test` (TEST_BB2.md) läuft im gebündelten Godot-Lauf von Block-Bauer 1.
## 7-Days-Vergleich
7 Days hat Garagentor (Rolltor-Optik, 1 Zustand je Stufe) und Wellblech-Schrottplatten; unser Rolltor zeigt Mechanik (Wickel, Motor, Kette) und 4 Zustände, Zaun zusammengeflickt nach Echtfotos. Vergleichsbild mit 7-Days-Screenshot fehlt noch (PC).

## Referenz (Echtfoto)
Tafel `docs/qs/bilder_tore_bb2/tafel_referenz_bb2.jpg`: Poly-Haven-CC0-Scans (Fotos echter Rolltore, Wellbleche, Lackblech, je 1 m Ausschnitt) neben dem Block. Material ist 1:1 der Scan in Echtmaß, Lamellen und Wellen sitzen per FFT-Phase auf den Scan-Lamellen.

## Dateigröße
glbbau: geteilte Punkte (Mesh.gitter), Textur-Dedupe je GLB, optional `LS_TEXDIR` = gemeinsame Bilddateien per uri (Test Runde 2b). Rolltor 4x3 heil 0,45 MB, Zaun 2x2 0,14 MB, Tür 0,3 MB (mit LS_TEXDIR).

## Ehrliche Note (streng)
Stand 16.12. 13:30 Berlin: Rolltor 8,5 (zerstört ausgefranst ohne schwebende Lamellen, Spritzwasserzone feiner Rost), Zaun 8,5 (1024er Bleche, feiner Rost), Stahltüren 8 (Pulverlack, Delle mit Knick, zerstört am unteren Band). Für 9 fehlt bei allen das Spielbild (Runde 2/2b/2c bei BB1).

### Alt (Runde 2)
Rolltor 8 (Cloud-Vorschau): fehlt Spielbild, Delle noch weich, Blende ohne Gebrauchsspuren. Wellblechzaun 8: fehlt Spielbild, Bodenschmutz/Bewuchs am Fuß, Blechkanten ohne Ausfransung. **Nicht registriert, erst nach Spielbild und 9.**
