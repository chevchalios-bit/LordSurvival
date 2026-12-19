# QS_CHECK Graben G1 (Bodenarten, Entwurf) – 18.12.2026
Master v20 Kap. 04/04a (Terrain vs. Blöcke, Höhenfeld bleibt Basis, Delta), Kap. Wetter „Nasser Boden“, Nachtrag `master/NACHTRAG_GELAENDE_GRABEN_18-12.md` (Entwurf). Plan: `gelaende_graben/PRUEFUNG_graben_18-12.md`.
- A (Aufgabe): Bodenarten-Tabelle, Profil, Item-IDs, Test Graben speichern/laden. Nur Daten/Rechnung, nirgends verdrahtet.
- G (Getestet): Cloud, Godot 4.7.2 mono, `LS_TEST=BodenArtenUndGrabenSpeichern`, `DiggingAndBunkerBreach`, `SeedDeterminism`: bestanden. Volle Suite NICHT gelaufen (Entwurfs-PR, vor Merge nötig).
- M (Master): 04a Höhenfeld unverändert; Seed bit-gleich (Test, FinalHeightHash vor/nach gleich).
- P (Leistung): keine Laufzeitwirkung (nicht verdrahtet); Messung erst G2/G3. Vorher/Nachher: n/a.
- V (Vorbild 7 Days): Items je Bodenart, Aufschütten verbraucht Material – Plan, noch nicht gebaut. Keine Bilder (kein sichtbarer Effekt).
- Offen: Werte sind Schätzungen; Profilregel v0; Branch `claude/project-thread-oyuexw` (BodenArten.cs, ungetestet) wird hiermit ersetzt.

## UNGEPRÜFT (Lord 19.12. „nichts mehr raten“)
Alle Zahlen sind Entwurfswerte, keine belegten Fakten: Bodentabelle (Tragkraft/Haftung/Härte/Einsturz), Schichtdicken, 15 Erze (Tiefe, Häufigkeit, Gewicht, Biome, Mindeststufe), Items je m³, 6-m-Cap entfällt (Grundgestein aus Block-Limit 6.12. ist belegt). „Erze aus 7 Days“ ist aus dem Gedächtnis, nicht gegen die Spieldateien geprüft. Belegt (Test/Quelltext): Verhalten von Graben/Aufschütten/Speichern, Haftungsformel `VierradPhysik.Untergrund`, Seeds bit-gleich. Offen: Abgleich mit 7-Days-/UL-Dateien auf Lords PC, Spieltest.
