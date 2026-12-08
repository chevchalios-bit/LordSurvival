# Häuser und POIs: Regeln gegen „steril“ (POI-Designer, 8.12. 18:40 UTC)

Lord 8.12. 18:27: „immer noch sehr steril und nicht sonderlich ansprechend … mehr an 7 Days orientieren“.
Grundlage: referenz/optik_7days/ref_01–13 und optik_ziel/ (01, 04, 14, 15, 23, 24, 26, 30, 33). Nur Richtung, nichts nachbauen.
Gilt für alle Bauer (Wohnhaus/Hütte/Tankstelle: POI-Designer; Bauer 1–3: ihre Arten). Jede Regel ist im QS_CHECK als Liste S abzuhaken.

## Was die Vorbilder zeigen und unsere Häuser nicht haben
1. Kein Haus steht „frei auf Rasen“: es steckt in Zaun, Weg, Holzstapel, Fässern, Reifen, Autowrack, Büschen und Schutt.
2. Jedes Haus mischt Baustoffe: Ziegel- oder Bruchsteinsockel, Bretter, Putz mit abgeplatzten Stellen über Ziegel, Wellblech-Flicken.
3. Fassaden sind unruhig: Fenster mit Brettern vernagelt, Läden schief, Scheiben teils kaputt, Türen offen, Bretter fehlen.
4. Dächer haben Leben: steiler Giebel, Gauben, Schornstein(e), Überstand, Moos, Löcher und Flicken bei Verfall.
5. Pflanzen wachsen IN das Haus: Gras bis an die Wand, Büsche am Sockel, Efeu an der Fassade, Unkraut in Stufen.
6. Innen: Putz abgeplatzt, Möbel umgekippt, Papier, Scherben, offene Schubladen, Licht durch Fenster auf Staub.

## Liste S (Pflicht ab nächster Runde, messbar)
| Nr | Regel | Mindestmaß |
|---|---|---|
| S1 | Umfeldring 0–5 m ums Gebäude belegt | Intakt ≥ 8, Zerstört ≥ 12, Ruine ≥ 15 Teile (Plan.Litter/Props: Holzstapel, Fass, Reifen, Kiste, Palette, Müllsack, Bretter an Wand, Schuttkegel, Eimer, Gartengerät) |
| S2 | Einfriedung | ≥ 60 % der Häuser mit Zaun (Latten/Draht), davon ≥ 1/3 mit Lücke oder schiefem Feld; Tor oder Durchgang am Weg |
| S3 | Zuweg | Trampelpfad, Kies oder Steinplatten von Straße zur Tür, nie nur Rasen |
| S4 | Baustoffmix | ≥ 3 Baustoffe sichtbar je Gebäude (Sockel, Wand, Dach, Flicken); Anstrichfarbe je Haus aus Palette (verblasstes Grün/Blau/Weiß/Ochsenrot/Grau), nie zwei Nachbarn gleich |
| S5 | Fassade gebrochen | keine Wandfläche > 5 m ohne Öffnung, Vorsprung, Fallrohr, Laden oder Materialwechsel |
| S6 | Fenster-Zustand | Intakt: ≥ 1 Fenster mit Laden/Vorhang/Brett; Zerstört: ≥ 40 % vernagelt oder ohne Glas; Ruine: Rahmen leer/ausgebrochen |
| S7 | Dach | Überstand ≥ 0,3 m, ≥ 1 Schornstein; ab Zerstört ≥ 1 Loch oder Flicken, Ruine teils eingestürzt (von außen sichtbar) |
| S8 | Bewuchs am Haus | je Fassade ≥ 1 Busch/Grasbüschel am Sockel; ≥ 30 % der Häuser Efeu/Ranke an einer Wand; Moos auf Dach ab Zerstört (bis TA-Material: Moos-Deko-Blöcke) |
| S9 | Unregelmäßigkeit | ab Zerstört: ≥ 3 fehlende/gebrochene Bretter oder Steine in Außenwänden, Veranda mit ≥ 1 schiefem oder fehlendem Pfosten/Geländerfeld |
| S10 | Innen | ≥ 1 umgekipptes Möbel, Bodenstreugut (Papier/Scherben/Kleidung) in jedem Raum, Putzschaden-Blöcke an ≥ 1 Wand je Raum |
| S11 | Nachbarn | auf dem Grundstück ≥ 1 Nebenteil (Schuppen, Hundehütte, Tonne, Wäscheleine, Fahrzeugwrack, Brennholzunterstand) |
| S12 | Abgleich | Bild je Art neben passendem Vorbild (7D-Ref + Zielbild), Frage „sieht es bewohnt-verlassen aus?“ ehrlich beantworten |

## Leistung
Streugut und Bewuchs als Instanzen (MultiMesh wie Türblätter/Kisten), ohne Schatten unter 0,5 m Höhe, aus ab 40 m (Piece.Innen-Weg). Liste P bleibt Pflicht.

## Wer liefert was
- POI-Designer: gemeinsame Bausteine in PoiBlocks (Umfeldring/Plan.Yard-Props, Zaun mit Lücken, Zuweg, Vernagelt-Fenster, Wandschaden, Anstrich-Palette je Haus), danach Wohnhaus/Hütte/Tankstelle.
- Bauer 1–3: S1–S12 für ihre Arten mit diesen Bausteinen; fehlt ein Baustein, Vorschlag an mich (wie bisher).
- Welt/TA (angefragt): Anstrich-Varianten, Moos/Efeu-Material, Gras bis an die Wand.
- Generator: alles nur ab ls-gen-3.1 (3.0 eingefroren).

## Innenräume (Lord 8.12. 18:46, 16 weitere 7-Days-Bilder in referenz/optik_7days/lord_8-12/, nur intern)
Was die Bilder zeigen: Jeder Raum ist **voll eingerichtet** und hat eine **Raumart**. Warme Lichtinseln (Tisch-/Stehlampe, Deckenleuchte, Laterne) statt gleichmäßig hell. Wände mischen Ziegel, Tapete (gemustert, rot/orange), Holzvertäfelung mit Sockelleiste, Putz. Holzdielen mit großem Teppich unter der Sitzgruppe. Decke mit Balken oder abgehängter Kassette. Pflanzen, Bilder, Fernseher, Kamin als Mittelpunkt. Außen: gemauerter Schornsteinkasten an der Giebelwand, Gauben, Hecke am Sockel, Holzzaun, Laterne, Hofschild an der Einfahrt.

| Nr | Regel | Mindestmaß |
|---|---|---|
| S13 | Raumart je Raum | Wohnhaus ≥ 3 Raumarten (Wohnen, Küche/Essen, Schlafen; ab 2 Geschossen Bad, Kinderzimmer, Keller/Lager). Kein Raum leer oder nur mit Kiste |
| S14 | Möblierung je Raumart | Wohnen: Sofa + Sessel, Couchtisch, Teppich, Lampe, TV/Regal, Pflanze, Bild. Küche: Zeile ≥ 3 m (Unter-/Oberschränke, Herd, Spüle, Kühlschrank), Esstisch mit ≥ 3 Stühlen. Schlafen: Bett, Nachttisch mit Lampe, Schrank, Teppich. Lager/Bunker: Regale, Kisten, Stockbetten, Werkzeugkiste, Laterne |
| S15 | Wandbeläge | je Haus ≥ 2 Innenwand-Beläge (Ziegel, Tapete, Vertäfelung, Putz); Nachbarräume nicht gleich; Sockelleiste/Vertäfelung unten wo Tapete |
| S16 | Boden | Holzdielen, Fliesen in Küche/Bad, Teppichboden im Büro/Schlafraum; je Wohnraum ≥ 1 großer Teppich (≥ 2×3 m) |
| S17 | Licht | je Raum ≥ 1 Lampe als Requisit mit warmem Licht (Lichtquelle nur nah, Leistung!), Fensterlicht als Streifen auf dem Boden; Zerstört: Lampen umgekippt/aus |
| S18 | Verfall innen | Intakt = fluchtartig verlassen (Decke halb vom Sofa, offene Schubladen, Teller auf dem Tisch); Zerstört/Ruine zusätzlich umgekippte Möbel, Putzschäden, Schutt, Blutspur, Bretter vor Fenstern innen |

Anlehnen, nicht kopieren: keine Raumaufteilung, Fassade oder Einrichtung 1:1 aus einem Vorbild-POI nachstellen (Kopie = P1, steril = P1).
Wer: Raumarten und Belegung bauen POI-Designer (Wohnhaus/Hütte) und die Bauer für ihre Arten; Möbel-/Lampen-/Pflanzen-/Bild-Modelle Deko-Thread und Asset-Verteiler; Wandbeläge (Tapete, Vertäfelung) als Blockmaterial Block-Designer/TA.
