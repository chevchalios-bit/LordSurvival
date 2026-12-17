# QS_CHECK Olds 442 – privater Umwandlungstest (17.12.2026)

Branch `claude/project-thread-41gnxx`. Auftrag: Lord 17.12. „Ja“ (privater, FAHRBARER Platzhalter; nichts auf main). **ROT**: Lizenz des Mods unbekannt (`game/assets/fahrzeuge/olds442/LIZENZ_ROT.txt`, `docs/LIZENZEN.md`).
Bild: `qs/olds442/olds442_ansichten.png` (Software-Rasterbild aus der Cloud, KEIN Spielbild).

## Master-Abgleich
| Punkt | Kapitel | Bemerkung |
|---|---|---|
| Fahrzeuge aus Einzelteilen | Master v19 Kap. 11 (Fahrzeuge/Teile, 11a Fahrwerte, 11i Pflichtteile) | Teile sind getrennte Knoten; Anbindung an das Teilesystem noch nicht gemacht (Lord: Eigenbau-Thread pausiert) |
| Maßstab | CLAUDE.md „Block 1 m, Spieler 1,80 m“ | Auto 5,03 × 1,87 × 1,34 m (Cutlass real 5,1 × 1,92 × 1,34), Radstand 2,90 m (real 2,84). Das Mod-Auto war nur 1,07 m hoch (zu niedrig für einen 1,80-m-Fahrer): Höhe um 1,18 gestreckt, Bezug Karosserie-Unterkante. Reifen Radius 0,36, Breite 0,24, stehen auf y=0, Mitten aus den Radläufen gemessen (vorn z −1,65, hinten +1,25, Spur ±0,756). Fahrersitz: Marker `Sitz` (Hüfte, x −0,435, y 0,41) und `Fahrersitz_Auge` (y 1,15); Vordersitze 0,30 m nach vorn gesetzt (Mod-Sitz lag 0,9 m hinter dem Armaturenbrett), Beifahrersitze gespiegelt, eigenes Lenkrad (Kranz, 3 Speichen, Säule; Knoten `Lenkrad` mit `Griff_L/R`); Kopf (Auge +0,10) bleibt rund 4 cm unter dem Innendach, Spieler 1,80 m / Auge 1,66 stehend |

## A Aussehen
Erkennbar als Cutlass/442 mit Lack, Streifen, Haubenschlitzen, Innenraum. Mod-Netze sind Low-Poly (ca. 3.300 Dreiecke ohne Räder), Rundungen eckig; Radläufe vorn nur teilweise ausgeformt; Räder einfach (Reifen + Felge ohne Profil). Fürs fertige Spiel NICHT AAA (Note ehrlich ca. 5/10), nur Test.
## G Tests
- `tests/tools/test_olds442.py` (5 Prüfungen Modell): grün.
- C# `Olds442WerteUndModell` (Werte, Gegenstand nur privat/nicht herstellbar/nicht handelbar, Export-Ausschluss, Lizenzvermerk, Modellknoten, Radstand/Spur/Radmitte 0,360 = Reifen berühren y=0, Fahrer links, Radknoten ohne Eigendrehung): grün. Spielverdrahtung `FahrzeugVerdrahtung("olds442")` in der Suite (nur wenn das Modell im Projekt ist).
- Probe `-- --olds442probe` (Cloud, headless, Testwelt): alles bestanden – Aufstellen, Federung in Ruhe (Summe 17,1 kN, Soll 17,4 kN, 4/4 am Boden), **Reifen am Boden in Ruhe: Unterkante −0,0…+0,8 cm über Gelände**, Aufsteigen/Tanken, Anfahren 63 km/h, Kurve, **Räder in der Kurve: Hinterrad dreht mit (Umfangsweg 38 m bei ≈35 m gefahren, nie rückwärts), Vorderräder lenken (4,4° = Fahrphysik 4,3°), Reifenunterkante −0,2…+0,3 cm im Gelände**, Blicklenkung, Bremsen, Schlamm (Hinterradantrieb steckt fest: Absicht, Kriterium für Heckantrieb gelockert), Eingraben, Sitz/Arme, Absteigen, Speichern/Laden, Aufheben.
- Volle Suite: siehe Abschnitt Volllauf unten.
## M Maßstab
Siehe oben; Radmitte aus der Radlauföffnung gemessen; Werte (Masse 1770 kg, Radstand 2,90, Spur 1,51, 270 kW, Tank 70 L, 63 km/h Reise, 115 km/h Vollgas) im Rahmen der Klasse „Limousine“ (Master Kap. 11h), Zomboid-Olds Referenzwerte siehe funde/zomboid_fahrzeuge.md.
## P Leistung
Nicht am PC gemessen. ~4.400 Dreiecke + 4 Räder, 7 Materialien, Texturen 2 × 512². Ein Fahrzeug (Fundauto). Fahrphysik wie Geländewagen (4 Raycasts).
## V Vorher/Nachher
Neu. Ein Fundauto steht in neuer Welt ~7–9 m vom Start (Test: `SpawnStarterOlds`, nur wenn die Datei existiert). Gegenstand `olds442` (nur über Cheat/Inventar, kein Rezept, kein Handel). Export: `game/export_presets.cfg` `exclude_filter="assets/fahrzeuge/olds442/*"` → nicht in Beta/Export für andere (Spiel startet dort ohne Fundauto).
## ROT
Lizenz unbekannt (Workshop 3850723710, KI5). Nur privat, vor jeder Weitergabe ersetzen (Eigenbau, siehe Auto-Plan). Nicht auf main.
## Offen / PC-Bedarf
Ein Ego-/Außenbild am PC (Release-Fenster): `Godot --path game -- --olds442probe` (schreibt tests/results/olds442/: 01_abgestellt_aussen, 01b_seite, 01c_vorn, 01d_schraeg, Fahrbilder 05_kurve…). Dauer ca. 3 Min, nicht vor 01:30 Berlin. Erst dort sieht man Reifen/Radläufe im echten Licht.
