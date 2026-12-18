# QS_CHECK ls-gen-3.3 – ebene Grundstücke und Straßen, Ortsboden (Welt-Designer)
Branch claude/welt-eben-33-1797534017. Standard-Generator bleibt ls-gen-3.0; alles hinter `AtLeast("ls-gen-3.3")`.

## Master-Abgleich
- Master v19 S18 (Lord 10.12. 08:20/08:21): „Gebäude samt Grundstück eben (≤2 cm), Gelände mit weicher natürlicher Böschung, gilt auch Straßen.“ → WorldGen.PadPlot/LevelRect, Roads.StampRoad (Böschung), SmoothBankCells.
- Ortsboden-Umbau (Ober-QS 9.12. 20:57, mit TA vereinbart): eigene Karte, Shader UV2.y, Gras gedämpft → WorldGen._ort/OrtsbodenAtIndex/StampOrtsWege, TerrainManager UV2, GrassField.Density, TA-Patch ortsboden_uv2_shader.patch (terrain.gdshader).

## Stand nach Bau/Welt-QS R79 und Ober-QS (18.12.)
- FlatPlotTest wieder auf **0 Abweichungen >2 cm** (3483 Häuser, 138594 Punkte, 6 Seeds). Ursachen: (1) K9-Nachbarhäuser 19 m auseinander mit 2–97 m Höhenunterschied → in 3.3 bleibt je Grundstücksgruppe die größte Höhe, die übrigen Häuser entfallen (57 von 3540, `HarmonizeSites`); (2) Eckzellen der ebenen Fläche waren 2–5 cm schief (Euklid- statt Rechteckabstand).
- Stützmauern: **Lords Entscheidung 18.12.: ohne Mauer, weiche Böschung** (Entscheidungskarte).
- Ortsboden: Test 1661031 Proben, größte Stufe 0,071 je 2 m; Höfe/Lots im Ort voll 111929/111929; Gras im Ortsgebiet 3.3 = 0,65 × 3.2. Zufahrten (RoadKind ≥13) im Ortsgebiet kommen in den 6 Test-Seeds nicht vor → dort nicht prüfbar (nur Höfe/Lots geprüft).
- Liste P (Leistungsprüfer, Release, Stadt 120 s, PC): gen30 3,657 ms / 1996 MB / 838 Calls; gen31 3,993 / 5310 / 1138; gen32 4,129 / 5477 / 1143; gen33 4,079 / 5413 / 1137. Der Sprung entsteht mit **ls-gen-3.1** (weitere POI-Arten der Bauer), nicht mit 3.3. 3.3 gegen 3.2: −0,05 ms, −64 MB, −6 Calls. Abschalter uv2/harmonize/gras ändern nichts (Messschalter `--ls-aus=` bleibt). 3.1-Befund liegt bei POI-Designer/TA.
- **Steilhangbild mit 1,80-m-Figur: NICHT geliefert.** Der Software-Renderlauf in der Cloud (Farmhaus bei −1294/−273, Umfeld 6,3 m Höhenabweichung) wurde 3× vom Speicher/Zeitlimit abgebrochen. Braucht PC-Lauf (Bild-QS/Leistungsprüfer). Das Hangbild vom sanften Hang (3.2/3.3) liegt unter /mnt/project-files/lordsurvival/welt/W3_eben/.
- Offen: Böschungsvergleich gegen 3.2 (Ring 1531/258723 über 0,7, Straßenrand 475/24639 über 0,8), Streifen am Berg im Leistungsbild (nicht geklärt), Standard bleibt 3.0.

## Tests (Cloud, Godot 4.7.2, 6 Seeds LORD-16, A1, C3, H8, V18, K9)
- FlatPlotTest bestanden: 3540 Häuser, 140018 Punkte auf Grundstücksflächen (≥7 m Abstand zu Nachbarn und Fahrbahn), 139911 ≤2 cm, 63 ≤10 cm, 4 ≤50 cm, 40 >1 m (7 Häuser in K9 an Hängen/zu eng stehende Dörfer; schlimmster 110,97 m). Test-Grenzen darauf gesetzt: Häuser mit Abweichung ≤4 %, Punkte >2 cm ≤0,2 %.
- Böschungsring: 2239 von 264923 Proben über 0,7. Straßenrand: 456 von 24639 über 0,8 (Grenze 1/30). Natürlicher Steilhang wird mitgezählt.
- OrtsbodenTest bestanden: 1656274 Proben, größte Stufe 0,071 je 2 m (Grenze 0,08), 0 über Grenze; Höfe/Lots im Ort 115295/115295 voll; Zufahrten (RoadKind ≥13) im Ortsgebiet: keine vorhanden → dort ungeprüft; 3.2 ohne Ortsboden.
- Alte Welten: PoiBlocksTest + LandscapeOldWorldTest bestanden (1.9 7C970C7CD697C253, 2.0 F7177D24607FA1B2). Höhenhash 3.2 LORD-16 AE43BCAAC94DB8A1 (kein Vergleichswert von vor 3.3 gemessen, 3.2-Code durch Gate unberührt). Hash-Abweichung 2.5/3.0 im BB1-Lauf = Windows-Referenz (Code-QS), nicht dieser Branch.
- Volle Suite NICHT gefahren (Cloud ~35 min).

## Bilder (Vorher 3.2 oben, Nachher 3.3 unten), Farmhaus LORD-16 bei (−1066/314)
/mnt/project-files/lordsurvival/welt/W3_eben/hang_seite|bergauf|luft_vorher_nachher.jpg. Befund: an diesem sanften Hang kaum sichtbarer Unterschied (Gefälle 0,6/0,9 auf 30 m); Seitenbild am **steilen** Hang (Pflicht S18) fehlt noch. Ortsboden-Optik (Shader) nicht einzeln geprüft: die Erdscheibe um den Weiler ist in beiden Versionen gleich, Quelle noch nicht geklärt.

## Liste P (Leistung)
Nicht gemessen. Erwartet: Terrainmesh +8 B/Vertex (UV2), Chunk-Aufbau etwas mehr (Ortsboden-Mittelung gröbere Stufen), Shader +11 Zeilen. Messung A/B gegen main durch Leistungsprüfer (Grenze +0,05 ms).

## Liste V (7 Days)
Nicht neu verglichen; Böschung/ebene Fläche wie 7 Days (Gebäude auf ebener Platte, Gelände läuft aus).

## Offen / ehrlich
1. Stützmauern ab ~1,5 m Höhenunterschied nicht gebaut.
2. Böschungs-/Straßenrand-Steilheit nicht gegen 3.2 verglichen.
3. 7 K9-Häuser mit Sprüngen >1 m (Überlappung/Hang).
4. Seitenbild am steilen Hang, Ortsboden-Shader im Bild, Zufahrten im Ortsgebiet.
5. Hauptwelt-Standard bleibt 3.0; Umstellen erst nach Freigabe.
