# QS_CHECK – Hangbegrenzung ls-gen-3.3 (Lord 17.12.)

Auftrag: Geländewände (Lord-Screenshots Höhe 212 m und 239 m, Wildnis) darf es in keiner Welt geben. Master v19 S18: weiche natürliche Böschung, keine Felswand.

**Ursache (belegt, Messung im 8-m-Raster der Großlandschaft, 12 Seeds):** Die Erosion (`Talus`, nur 1 Schritt alle 3 Runden, Faktor 0,25) begrenzt Hänge kaum. Ergebnis ab ls-gen-3.0: max. 64–84°, rund 8 % aller Zellen über 45°, rund 2,5 % über 55°. Im Randstreifen kommt ab 3.2 die Überblendung Gebirge→Ebene dazu, Seeufer und Schluchten bilden Stufen.

**Behebung:** neue Version `ls-gen-3.3`, `Landscape.SlopeLimit`. `Relax` verteilt Überschuss über 27° (Flachland) bis 36° (Hochgebirge, mit leichtem Rauschen) auf die Nachbarn (Masse bleibt). Läuft in jeder Erosionsrunde, danach, nach der Randüberblendung und nach dem Seenabgleich (Flussspiegel und Wasser gehen mit). Gratform in `LandHeight` ab 3.3 halbiert, damit sie die Hänge nicht wieder aufsteilt. Alte Versionen unverändert (Schalter false → gleicher Rechenweg).

## Messwerte (8-m-Raster, ganze Welt, 3072 m)
| Seed | vorher max / p99 / Zellen >45° | nachher 3.3 max / p99 / >45° |
|---|---|---|
| LORD-16 | 69,6° / 60,7° / 11832 | 36,6° / 34,5° / 0 |
| C3 | 81,1° / 57,7° / 10089 | 36,1° / 34,2° / 0 |
| 10 weitere (A1 B2 D4 E5 F6 G7 H8 K9 M10 N11) | 64–71° | 36,0–36,6°, 0 Zellen >45° |
Ohne Weltrand (ls-gen-3.0): LORD-16 83,9°, C3 84,9°. Stimmigkeitsprüfung Flüsse/Seen: bei allen stimmig.

## A (Aufgabe) Hang ≤ 40° überall, mehrere Seeds – erfüllt im Landscape-Raster (Test `HangbegrenzungTest`, 8 Seeds).
## G (Gelände/Welt) Alte Seeds bit-gleich: Schalter nur ab 3.3, bestehende Hash-Tests unberührt (nicht mit Godot gelaufen, siehe V).
## M (Master) v19 S18 weiche Böschung ohne Wand – ja. Spitzen werden niedriger (LORD-16 Gipfel 526 → 435 m).
## P Leistung: Weltberechnung einmalig ca. 4–5,5 s statt 1,1–1,4 s je Welt (Landscape allein, ein Kern). Kein Laufzeit-Einfluss pro Bild. Nicht im Release-Build gemessen.
## V (Verifikation) NICHT gelaufen: Godot-Projekt und volle Suite (Cloud ohne Godot). Gelaufen: .NET-Harness mit `Landscape.cs` allein (Zahlen oben). Offen: volle Suite + `-- --smoke` am PC/Code-QS; Messung der endgültigen Welthöhe (2-m-Feld inkl. Straßen, Flussbetten, Rauschen) im Spiel; Spielbilder vorher/nachher (7-Days-Vergleich).
## Hinweis
Lord 17.12. 11:35 „Ja“: neue Spielerwelten nutzen `WorldConfig.PlayerGeneratorVersion` = ls-gen-3.3 (Main, neues Spiel). `GeneratorVersion` bleibt 3.0 als Standard für Tests und Werkzeuge, alte Stände behalten ihren Generator. 3.3 enthält 3.1 (POI-Arten) und 3.2 (Weltrand). Nicht mit Godot gelaufen.
