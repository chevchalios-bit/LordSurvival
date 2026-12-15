# Audit aller Blöcke, Stand 15.12.2026 (Block-Bauer)

Auftrag Lord 15.12. (über Koordinator): AAA-Qualität, viele Details, großzügige Polygone auf alle bisherigen Blöcke anwenden.
Methode: Messdaten aus den GLB-Dateien im Spielindex (`tools/blockbau/audit_bloecke.py`, Rohdaten `AUDIT_ALLE_BLOECKE_15-12.json`): Dreiecke je Block, Familien nach `blockbau_istzahlen.py`. **Noten sind Schätzungen aus Messwerten und den eigenen Bewertungen der Eigenbau-Pakete**; „?“ = nicht visuell neu geprüft (Fab-/Poly-Haven-Umwandlungen mit hoher Dreieckszahl). Eine echte Foto-QS je Familie steht noch aus und folgt in der Nacharbeit-Reihenfolge.
Index-Stand: 767 Teile (465 GLB-Dateien lokal im Projekt, davon vermessen). Die 522 Theken sind zurückgezogen (Note 8).

| Familie | Blöcke | Stämme | Dreiecke Median | min | unter 300 | unter 1000 | Note (Schätzung) | Mangel | Maßnahme | Aufwand |
|---|---|---|---|---|---|---|---|---|---|---|
| Dach/Fassade/Wand | 125 | 64 | 928 | 24 | 32 | 70 | 7–9 gemischt | 60 Wandsets Klinker/Beton/Fliese/Putz = 9; Rest (Fassade, Attika, Dach) 32 Blöcke unter 300 Dreiecke, flach | Stichprobe visuell, <300 Dreiecke zurückziehen und neu bauen (Dächer Familie 3) | groß |
| Sonstiges | 47 | 43 | 3809 | 80 | 10 | 15 | 9? (Fab-Veredelungen) / 7 (Rest) | Median 3809, aber 10 Blöcke <300; Mischung | Einzel-Sichtung, Quellen prüfen | mittel |
| Vordach/Stuetzen | 41 | 27 | 644 | 160 | 4 | 23 | 7–8 | Median 644, 23 von 41 unter 1000 Dreiecke; Wellblech/Stahl glatt | Vordach-Familie neu (Tankstelle/Werkstatt, Prio A) | groß |
| Props/Haushalt | 38 | 37 | 3558 | 316 | 0 | 6 | 9? (Fab-Umwandlungen) | Median 3558, min 316; nicht visuell neu geprüft | Stichprobe mit Echtfoto | klein |
| Schilder/Embleme | 36 | 29 | 272 | 100 | 25 | 36 | 6–7 | Median 272, 25 von 36 unter 300 Dreiecke, flache Platten | Schildfamilie neu (Planer-Nr. 1), alte zurückziehen | mittel |
| Fenster/Glas | 34 | 14 | 632 | 92 | 8 | 25 | 7 | Median 632, 8 unter 300; Rahmenprofile einfach | Fensterfamilie Nr. 7 (≥6 Stile) neu | groß |
| Grabstein/Friedhof | 28 | 7 | 292 | 180 | 16 | 24 | 8 (eigene Note) | Median 292, 16 von 28 unter 300 Dreiecke | Friedhof-Nacharbeit (Fotos, Gravur, Moos) | mittel |
| Leuchten/Lampen | 27 | 15 | 1184 | 368 | 0 | 10 | 8 (eigene Note) | Median 1184; Fassungen/Gehäuse einfach | Lampenfamilie Nr. 5 neu, Zustände flackernd/zerbrochen | groß |
| Tankstelle/Werkstatt | 23 | 23 | 5170 | 1450 | 0 | 0 | 9? (Fab-Veredelungen) | Median 5170; echte Scans umgewandelt, Zapfsäule u. a. nicht einzeln geprüft | Einzelprüfung, Quellenprüfung nachtragen | klein |
| Industrie/Bau | 16 | 15 | 4695 | 1451 | 0 | 0 | 9? | Median 4695 | Stichprobe | klein |
| Tore/Rolltore | 13 | 4 | 4056 | 488 | 0 | 4 | 8–9? | Median 4056, nur 4 Stämme (Variantenmangel) | Rolltor 4×3, Varianten ergänzen | mittel |
| Theken/Gastro | 10 | 10 | 1285 | 80 | 3 | 3 | 8 (eigene Note) | Theken (522) schon zurückgezogen; Rest (Diner, Hocker, Vitrine, Kühl) im Index | Theken auf 9 (echte Beschläge, Schienen, Kantenverschleiß) | groß |
| Natur/Garten | 7 | 7 | 3171 | 1640 | 0 | 0 | 9? | Median 3171 | Stichprobe | klein |
| Tueren | 6 | 4 | 336 | 324 | 0 | 5 | 8 (nicht visuell geprüft) | Median 1426, min 324; Beschläge/Zargen prüfen, Stil-Varianten <6 | Türfamilie Nr. 7 (≥6 Stile) neu, vorhandene prüfen | groß |
| Strasse/Stadt | 5 | 5 | 5304 | 2196 | 0 | 0 | 9? | Median 5304 | Stichprobe | klein |
| Zaun/Mauer | 4 | 4 | 360 | 304 | 0 | 3 | 6–7 | Median 360, 4 Blöcke | Zaunfamilie neu (Schrottzaun WS-05) | mittel |
| Kurbel/Tor-Technik | 4 | 2 | 1086 | 676 | 0 | 2 | 8 (eigene Note) | Median 1086 | Handkurbel Nacharbeit | klein |
| Kirche | 1 | 1 | 700 | 700 | 0 | 1 | 7 | 1 Block, 700 Dreiecke | Kirchen-Set (Plan 05) | groß |

Gesamt: 465 vermessene Blöcke, Median 1036 Dreiecke, 98 unter 300 Dreiecke, 227 unter 1000.

## Maßnahmen
1. **Schon umgesetzt:** Theken (522, Note 8) und Wandsets Holz/Wellblech (40, Note 8,5) aus dem Spielindex genommen (`zurueckgezogen_nicht_aaa`, reversibel, PC-Originale bleiben). Gleis, Boden, Strom lokal, nicht registriert.
2. **Entscheidung Lord nötig:** Alle weiteren Familien unter 9 aus dem Index nehmen? Betroffen wären nach Schätzung: Schilder (36), Vordach (41), Fenster (34), Grabstein (28), Leuchten (27), Zaun (4), Kurbel (4), Kirche (1), dazu 32 flache Fassade/Dach-Blöcke unter 300 Dreiecken, zusammen etwa 200 Blöcke. Wegen der Wirkung auf vorhandene Gebäude (Musterhaus u. a.) frage ich vorher.
3. **Reihenfolge Nacharbeit:** (a) Tankstelle/Werkstatt: Wandsets Holz/Wellblech/Klinker, Vordach, Leuchten, Preismast/Schilder, Rolltor 4×3, Zapfsäule, Werkbank/Kompressor, Boden; (b) danach nach Häufigkeit im Bau: Türen, Fenster, Dächer, Schilder, Theken.
4. **Visuelle Foto-QS** der „?“-Familien (Fab-/Poly-Haven-Umwandlungen) als Stichprobe mit Tafel und Echtfoto.

## Spielnachweis je Familie (Prüfliste W, 15.12. 19:24)
Für alle 465 im Spielindex geführten Blöcke gilt gleich: **Katalogeintrag und Platzierbarkeit** per `NeueBloeckeTest` nachgewiesen (Lauf nach Putz-Reaktivierung: 28 bestanden, 0 fehlgeschlagen; Test „dm:<id> steht im POI-Katalog mit Maßen, der Prüfer nimmt es als Deko an“ und Platzieren über `DekoModelle.PlaceId`). **Nicht nachgewiesen:** Aussehen im Spiel (kein Spielbild-Vergleich je Familie), Funktion (Türen/Tore/Lampen siehe `ANIMIERTE_BLOECKE_15-12.md`). Wandsets: Platzierbar ja, Spielbild nein (nur Blender-Vorschau).
