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

# Runde 2a (Antwort auf Code-QS P1-1/P1-2 und Bild-QS-Pflichtbilder)

## A – Änderungen
- P1-1 (Symlink game/.godot eingecheckt): entfernt in 26cc0bd.
- P1-2 (Außenanalyse teuer, bis +50 ms): `AussenFlaechen` jetzt dichtes Byte-Raster über die Hülle (Bit 0 belegt, Bits 1–6 „frei bis Rand“ je Richtung per Durchlauf), Markieren je Punkt O(1) ohne Strahl/HashSet. Netzbau in `Structure.Instantiate` läuft im Task, Kollision wird parallel im Hauptfaden angehängt.
- Läufer beginnen unter echten Abtropfkanten (Fensterbank, Dachkante): CUSTOM0.a = Abstand unter der Kante in 0,1 m (255 = keine), Rückfall je Geschoss.
- Sockelhöhe über Gelände = größtes FloorY (Keller/Hang korrekt, POI-FloorY = min(Zelle, Yg)).
- LS_AUS=verwitterung schaltet auch die Analyse ab (alter CUSTOM0-Weg, byte-gleich).

## G – Tests (VerwitterungTest, gefiltert 24/24 grün)
- Haus: 480/168/150/24, 0 falsch (Gegenprobe ohne Bodenplatte schlägt an).
- Kante: unter Fenster 1,0 m, ohne Öffnung 3,0 m.
- Leistung: Feld 1,1 ms + Markieren 60k Punkte 2,6 ms (Grenze 8 ms). Instantiate ohne/mit Analyse 32,8/43,1 ms, reiner Netzbau 15,0/22,3 ms (im Task, Cloud-Rauschen ±5 ms).

## V – Bilder (gleiche Kamera vorher/nachher)
bilder/TA-endgrafik/stufe6/r2a/: st6_r2_tafel.jpg (Übersicht), v_holz, v_ziegel, v_stahl, v_putz (Putz über Ziegelsockel, Keller 1, Sockelblick), v_wand (Ziegelwand 10×4 für S10), je _an/_aus; Holz-Innenraum ohne Läufer.

## P – Leistung
Hauptfaden: nur Kollision anhängen + Upload; Analyse/Netz im Task. Liste P am PC (A/B LS_AUS=verwitterung) in PC_BELEGUNG angemeldet.

## Offen
- Wirkung auf Ziegel/Stahl und großer Wand noch dezent (bewusst, Bild-QS entscheidet), Moos/Nässe, Decal-Satz, CUSTOM0-Kanäle mit Belag-Plan abstimmen (Code-QS P2).

# Runde 2b (Bild-QS P1: Ziegel, Stahl, große Wand nicht sichtbar)

## A – Änderungen (nur block.gdshader)
- Läufer und Sockel mischen jetzt zur Schmutzfarbe (entsättigt grau-braun, dunkel) statt nur zu multiplizieren: auf rotem, kräftig gemustertem Ziegel und dunklem Stahl wird die Spur so sichtbar.
- Neu: breite, wolkige Schmutzfahne 0,6–1,4 m unter jeder Abtropfkante (CUSTOM0.a), zusätzlich zu den schmalen Läufern.
- Stahl/Blech (`metall` > 0,2): Läufer und Sockel als Rostfahnen (rotbraun), dort Metall gesenkt und Rauheit 0,85.
- Spritzwasserzone 0,2 → 0,7–0,95 m, kräftiger (Faktor ~0,45 + Erdton).
- Holz/Putz (R2a FREI) werden dadurch ebenfalls etwas kräftiger: Holz-Gegenbild in r2b/.

## V – Bilder
bilder/TA-endgrafik/stufe6/r2b/: st6_r2b_tafel.jpg (je Zeile links vorher LS_AUS=verwitterung, rechts nachher, 1×-Ausschnitt): Ziegelhaus, Stahlhaus, Ziegelwand 10×4, Holz; Einzelbilder w_*_an/aus_aussen.png (Kamera aussen:-8,2,-9:0,1.4,1, Wand aussen:-3,1.8,-9:0,1.8,0,5). Shaderfehler 0.

## P – Leistung
+ 3 vnoise, 2 mix je Wandpixel außen, keine Texturabfrage. Liste P am PC (A/B LS_AUS=verwitterung) bleibt angemeldet.

# Runde 2c (Bild-QS R2b: Gegenprobe Putz, zweite Stahlwand, P2 Stahl-Band)
- block.gdshader: an Stahl/Blech Läufer ×1,6 stärker und Schmutzfahne ×0,35 schwächer → Rost liest sich als einzelne Läufer, nicht als Verlaufsband. Andere Baustoffe unverändert gegenüber R2b.
- Bilder bilder/TA-endgrafik/stufe6/r2c/st6_r2c_tafel.jpg (1×-Ausschnitt, links vorher LS_AUS=verwitterung): Putz über Ziegelsockel mit Keller 1 (Kamera aussen:-8,2,-9:0,1.4,1), Stahl gleiche Kamera, Stahl Gegenseite mit Fenstern/Tür (aussen:8,2,10:0,1.4,0) für den Rhythmus. Shaderfehler 0.
- Kopf enthält main-Merge 25017c9 (TestRunner beide Zeilen); Verwitterung/BaumScan/Endgrafik-Tests grün.
