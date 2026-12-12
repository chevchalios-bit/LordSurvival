# QS_CHECK: Rasterinventar mit Mod-Slots (Master v19 S19.2, S19.5, 12a)

Stand 12.12.2026, Branch `claude/project-thread-rr7usl`. Nur die Idee aus Nexus 14428, nichts daraus übernommen. UI-Vergleichstafel von Lord am 12.12. 07:06 abgenommen („Ja denke schon“): https://claude.ai/artifact/8z8uyquEGPyR4NBUVKQYpA

## Master-Abgleich (Liste Z)
| Funktion | Kapitel | Zitat / Umsetzung |
|---|---|---|
| Gegenstände belegen B×H Felder, Drehen mit R, Platzieren, Stapeln | S19.2 | „Gegenstände belegen B×H Felder nach Größe, Drehen mit R, Platzieren und Stapeln“ → `GridInventory`, `InventoryPanel` (R im Ziehen und für den gewählten Stapel) |
| Fensteraufbau nach Undead Legacy | 12a | „Aufbau, Anordnung der Fenster, Bedienlogik, Informationsdichte und Farbcodierung der Qualitätsstufen“ → vorhandene Kopfzeile, Filter, Qualitätsfarben, Gürtel 1–9/0, Fußzeile unverändert; nur das Raster ist Lords Wunsch |
| Vergleichstafel vor dem Fenster | 12a „Vorgehen“ | Tafel erstellt und von Lord abgenommen (Link oben) |
| Reihen schaltet Ausrüstung frei | S19.3 | Vorläufig: 1 Reihe je 4 kg Tragkraft (`RowsFor`), gesperrte Reihen schraffiert. Reihen aus Rucksack/Weste/Taschen folgen mit Teil 3 |
| Mod-Slots an der Waffe | S19.5 | „erst … wirksam, wenn der Spieler es in einen passenden Slot … einsetzt“ → Slotzeile unter dem Raster, Teil per Ziehen einsetzen, Rechtsklick baut aus |
| Last | 06 | „Vor einem Transfer die resultierende Last zeigen“: Fußzeile zeigt Last/Tragkraft unverändert; Transfervorschau nicht Teil dieses Schritts |

## A  Test `Rasterinventar: …` und `Waffen: Mod-Slots …` grün; Suite mit Waffen-Filter 50/50 (Cloud, frischer Import). Volle Suite vor Merge noch offen.
## G  Mengen bleiben im bisherigen `Inventory` (Herstellen, Beute, Händler unverändert); das Raster ist deren Lage und gleicht sich an (`SyncLayout`). Raster voll → Hinweis „n ohne Platz“, Aufnehmen wird noch nicht blockiert (Teil 3). Lage wird noch nicht gespeichert (nur Sitzung, wie vorher die Reihenfolge). Tauschmarken zählen nicht als Rasterplatz.
## M  Feld 48 px, 8 Spalten; Größen aus data/rastergroessen.json, sonst nach Masse.
## P Leistung  Nur Oberfläche, kein Spielbild-Pfad. Nicht gemessen; im Release am PC mitprüfen (Rasterfenster öffnen, keine Allokation je Bild).
## V Vorher/Nachher  qs/raster/vorher_inventar.png und qs/raster/nachher_inventar_mit_modslots.png (Cloud-Vorschau mit Testdaten, kein Release-Spielbild). 7-Days-/UL-Vergleich: ui/vorbild/ul_wartung_aufwerten_leer.png.
## Offen  Release-Spielbild am PC, Speichern der Lage, Aufnehmen bei vollem Raster blockieren, Reihen aus Ausrüstung, Controller-Bedienung des Rasters, Zielfernrohr-Symbole (nutzen vorläufig das Lupen-Symbol).
