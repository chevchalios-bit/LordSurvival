# QS_CHECK – Rock-Crawler (Blender-Skript) – 16.12.2026

Ablage: `/mnt/project-files/lordsurvival/fahrzeuge/rock_crawler/`, Skript zusätzlich unter `tools/fahrzeuge/rock_crawler/` (Branch `claude/project-thread-auiugm`).
Noch nicht im Spiel eingebunden: Der Fahrzeug-Thread ruht. Das hier ist das Modell mit Rig-Daten.

| Punkt | Ergebnis |
|---|---|
| A – Abnahme gegen Fotos | v3 (Lord 13:41: „Ähnlichkeit eher bei 3“). Hauptfehler war die breite Haube und Kotflügel über den Reifen. Auf den Fotos ist die Wanne schmal, und die Reifen stehen frei außen. v3: schmale Wanne mit hohen Radläufen vorn und hinten, schmale nach vorn abfallende Haube, gerollte Oberkante, schwarze Innenkotflügel, weißer Lack, schwarzer Käfig, 46"-Reifen. Noch abweichend: Reifenprofil zu flach und zu dicht (Foto: grobe Swamper-Blöcke mit tiefen Lücken), die Front auf dem Foto ist breiter und gewölbter über dem Rad, die Türöffnung ist auf dem Foto größer und schräg. **Strenge Selbstnote Ähnlichkeit 6/10.** Vergleich: `bilder/vergleich_foto_modell.jpg`. |
| G – Geometrie und Maßstab | Radstand 2,80 m, Spur 2,06 m, Reifen Ø 1,17 m (46×17 R17), Dach 1,86 m, Gürtellinie 1,31 m, Türlinie 1,08 m, Rahmen unten 0,64 m, Wanne halb 0,70 m. Passt zu einem 1,80-m-Spieler. |
| M – Material | 17 PBR-Materialien (Albedo, Normal, ORM), im Skript per numpy kachelbar erzeugt, 1024 px, 4 Verschleißstufen. Dazu Glas, LED-Emission und Reflektor ohne Textur. Keine Fremd-Assets, keine Marken. Godot: doubleSided, COLOR_0 für Schlamm, Staub und Moos. |
| P – Leistung | LOD0 152 000 Dreiecke (vorher 377 000; Räder 4 × ~13 000, Nähte ~10 000), LOD1 62 000, LOD2 10 000. Ziel ≤ 120 000 für LOD0 noch nicht erreicht, weiteres Kürzen kostet sichtbare Rundung. Noch nicht im Release-Build gemessen. |
| V – Varianten | heil, verwittert, beschädigt, Wrack (Bilder in `bilder/`). Schäden als Geometrie (Beulen, Löcher, platte Reifen, fehlende Teile, Schieflage) plus Textur und Eckfarbe. |
| Fahrbarkeit | Eigene Knoten mit Drehpunkten: Rad_* (lokal X = Drehachse), Lenkung_* (Lenkachse), Achse_V/H, Federbein dreiteilig, Lenker, Antriebswellen, Lenkrad, Türen. Prüfskript `rock_crawler_pruefung.py`: BESTANDEN (Pflichtknoten, Raddrehpunkte ≤ 5 mm gegen `rock_crawler_daten.json`, PBR vollständig, JPEG ohne Fremd-Metadaten). |
| Kollision | 4 konvexe Hüllen (`-convcolonly`): Rumpf, Käfig, Front, Heck. Räder laufen über Raycasts im Fahrzeug-Code. |

## Master-Abgleich (v19)
- 11a „Jedes Fahrzeug erhält eigene Masse, Schwerpunktlage, Radstand, Antrieb, Lenkeinschlag und Bremsleistung.“ → in `rock_crawler_daten.json` (Masse 1950 kg, Schwerpunkt, Radstand, Lenkeinschlag 38°, Federrate und Dämpfung als Empfehlung). Bremsleistung und Antrieb fehlen noch: Sie gehören in VehicleDef, wenn das Fahrzeug eingebaut wird.
- 11h „Geländewagen: Allrad, Untersetzung, große Bodenfreiheit und gute Schlammtauglichkeit.“ → Allrad mit zwei Antriebswellen und Verteilergetriebe ist im Modell. Bodenfreiheit 0,40 m unter der Achse, 0,50 m unter dem Rahmen.
- 11j „Beulen und Verformungen … hängende und abfallende Teile wie Stoßstange, Tür, Motorhaube … dazu Rost, Schmutz, Schlamm“ → Varianten beschädigt und Wrack. Tür und Haube sind eigene Objekte und lassen sich lösen.
- 11 und 13f: Fahrzeuge erst nach Welt, Gebäuden und Zombies. Deshalb nur das Modell, noch kein Einbau ins Spiel.

## 7-Days-Vergleich
7 Days to Die hat keinen Rock-Buggy. Am nächsten kommt der 4x4-Truck. Unser Buggy liegt beim Detailgrad (Nähte, Nieten, Gelenkköpfe, Profil) deutlich darüber und ist realistischer. Er passt zur Regel „wie 7 Days, nur realistischer“.

## Offen
1. Endprüfung in Blender auf Lords PC (Lord Ja). Zeitfenster vorher mit Block-Bauer 1 abstimmen.
2. Ähnlichkeit: Reifenprofil gröber (weniger, größere Blöcke, tiefe Lücken), Frontblech breiter über dem Rad, größere schräge Türöffnung.
3. LOD0 auf ≤ 120 000 Dreiecke.
4. Einbau ins Spiel (VehicleDef Buggy, Federbein-Ausrichtung, Achsverschränkung) durch den Fahrzeug-Thread, wenn Lord ihn wieder startet.
