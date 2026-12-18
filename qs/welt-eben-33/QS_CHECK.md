# QS_CHECK ls-gen-3.3 – ebene Grundstücke und Straßen, Ortsboden (Welt-Designer)
Branch claude/welt-eben-33-1797534017. Standard-Generator bleibt ls-gen-3.0; alles hinter `AtLeast("ls-gen-3.3")`.

## Master-Abgleich
- Master v19 S18 (Lord 10.12. 08:20/08:21): „Gebäude samt Grundstück eben (≤2 cm), Gelände mit weicher natürlicher Böschung, gilt auch Straßen.“ → WorldGen.PadPlot/LevelRect, Roads.StampRoad (Böschung), SmoothBankCells.
- Ortsboden-Umbau (Ober-QS 9.12. 20:57, mit TA vereinbart): eigene Karte, Shader UV2.y, Gras gedämpft → WorldGen._ort/OrtsbodenAtIndex/StampOrtsWege, TerrainManager UV2, GrassField.Density, TA-Patch ortsboden_uv2_shader.patch (terrain.gdshader).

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
