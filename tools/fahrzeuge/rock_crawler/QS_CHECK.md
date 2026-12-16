# QS_CHECK – Rock-Crawler (Blender-Skript) – 16.12.2026

Ablage: `/mnt/project-files/lordsurvival/fahrzeuge/rock_crawler/`, Skript zusätzlich unter `tools/fahrzeuge/rock_crawler/` (Branch `claude/project-thread-auiugm`).
Noch nicht im Spiel eingebunden: Der Fahrzeug-Thread ruht. Das hier ist das Modell mit Rig-Daten.

| Punkt | Ergebnis |
|---|---|
| A – Abnahme gegen Fotos | v8 (Lord 15:52: „weiter bis es 1:1 ist“; nur Zustand heil). Vergleich im gleichen Blickwinkel mit Studiolicht (`--studio`, Ansichten foto_seite/foto_vorn/foto_hinten). v8: Reifenfehler seit v1 behoben (Profil-Normale zeigte nach innen, Stollen steckten in der Karkasse) → echtes Sumpfprofil 3,2 cm, breiter hinterer Kotflügel mit schwarzer Unterseite, Kabine 0,2 m weiter vorn, schräge vordere Unterkante, S-Linie, Zickzack-Schweller, Griffleiter, ohne LED-Leiste/Antenne. Noch abweichend: Haube auf dem Foto etwas flacher und breiter, Wanne vorn höher, mehr Rohre im Vorbau, Felgen mit dunklerem Stern. **Strenge Selbstnote Ähnlichkeit 8,5/10.** |
| G – Geometrie und Maßstab | Radstand 2,80 m, Spur 2,06 m, Reifen Ø 1,17 m (46×17 R17), Dach 1,86 m, Gürtellinie 1,31 m, Türlinie 1,08 m, Rahmen unten 0,64 m, Wanne halb 0,70 m. Passt zu einem 1,80-m-Spieler. |
| M – Material | 17 PBR-Materialien (Albedo, Normal, ORM), im Skript per numpy kachelbar erzeugt, 1024 px, 4 Verschleißstufen. Dazu Glas, LED-Emission und Reflektor ohne Textur. Keine Fremd-Assets, keine Marken. Godot: doubleSided, COLOR_0 für Schlamm, Staub und Moos. |
| P – Leistung | LOD0 119 700 Dreiecke (≤ 120 000), LOD1 50 800, LOD2 8 700. Noch nicht im Release-Build gemessen. |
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
2. Ähnlichkeit auf 9: runde breite Haube, gerundete Wannenoberkante, Heck mit runden Ecken, Dach länger und hinten tiefer, Reifenflanke höher und eckiger.
3. Einbau ins Spiel (VehicleDef Buggy, Federbein-Ausrichtung, Achsverschränkung) durch den Fahrzeug-Thread, wenn Lord ihn wieder startet.
