# QS_CHECK – Endgrafik Stufe 6 R1: Verwitterung außen (Außenflächen, Regenläufer, Spritzwasser)

Branch claude/endgrafik-verwitterung von main eb7183a. Auftrag: Lord 11.12. Plan Stufe 6, 15.12. „Ja und so weiter machen“, 07:47 weiter mit Stufe 5 und 6. Abgestimmt mit Gebäude-Prompt-Thread (Q4 „Alterung nach Ursache“): Shader = automatische Wetterspuren außen; Bauer = Ortsgebundenes/Erzählendes (Decals, Moos-/Efeu-Blöcke).

## Liste Z (Master v19)
- 04a Zeile 295: „glaubwürdige, verlassene reale Welt … Farben und Oberflächen orientieren sich an fotografischen Vorlagen“.
- Zeile 1736 (Nachtrag M, Zielbild 01): „verwittertes Holz, Putz über Ziegel“ – Alterung als Ziel.
- Gebäude-Prompt v1.3 Q4: Wasser = Laufspuren unter Kanten, Spritzwasserzone 30–50 cm am Sockel.

## A – Was
- `AussenFlaechen.cs`: belegte 1-m-Zellen aller tragenden Teile (Blockformen, Kästen bis 20.000 Zellen, ohne Möbel/Trümmer/gedrehte Kästen). Eine Fläche ist außen, wenn ein Strahl in Flächenrichtung (Hauptachse) die Hülle verlässt, ohne eine belegte Zelle zu treffen; je (Zelle, Richtung) gepuffert, je Dreieck einheitlich.
- `Structure.BuildArrays`: Hausflächen schreiben CUSTOM0.r = außen (255/0), .g = Haus (wie bisher), .b = Höhe über dem Gelände (kleinstes FloorY) in 0,1 m.
- `block.gdshader`: Regenläufer (bisher Faktor 0, weil innen als Vorhang sichtbar, Lords PC-Fund 0.40) jetzt nur außen; neu Spritzwasser-Feuchte am Außensockel bis 0,25–0,75 m (unregelmäßige Oberkante), auch bei Baustoffen ohne Innenschmutz (Putz).
- Schalter: Uniform `verwitterung`, Messschalter LS_AUS=verwitterung. Vorschau: `--raum putz --aussen`.

## G – Tests
- „Stufe 6: Außenflächen erkannt …“ (VerwitterungTest): Häuschen 5×5 mit Bodenplatte, Wänden, Dach: Außenwand 480 Punkte außen, Innenwand 168 innen, Dach 150 außen, Decke 24 innen, 0 falsch; Netzbau 12 ms (Cloud). Gegenprobe: ohne Bodenplatte wird die Decke „außen“ (24 falsch), der Test schlägt an.
- Build 0 Fehler (Basis main eb7183a). Test grün auf der Wald-Basis; volle Suite: Code-QS.

## V – Bilder (Vorschau, gleiche Kamera)
lordsurvival/ta_vorrat/endgrafik_stufe6_verwitterung/: st6_aus_* (LS_AUS=verwitterung) und st6_an3_* (an): Läufer unter der Dachkante, Spritzwasser am Sockel, innen unverändert.

## P – Leistung
Shader: wenige ALU, keine Texturabfrage. CPU: Außenanalyse im Netzbau (Hintergrund-Task), gepuffert; Messung am großen POI offen → Liste P im Tageslauf (Abschnittsaufbau ohne Pause > 13,99 ms).

## Offen (R2)
- Wirkung noch zurückhaltend; Moos/Algen nach Neigung und Nordseite, Nässe/Glanz bei Regen außen stärker.
- FloorY bei Kellern prüfen (Sockelhöhe); Flächen hinter offenen Türen können als außen gelten.
- Decal-Satz für den Bauer (Laufspur, Spritzwasser, Rostfahne, Ölfleck, Ruß, Wandriss, Putzabplatzer, Graffiti) als eigene Runde.
