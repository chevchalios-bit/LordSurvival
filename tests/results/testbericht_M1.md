# Testbericht M2-0.41.0-cp

Datum: 2026-12-07 04:44 · Rechner: Intel(R) Xeon(R) Processor @ 2.10GHz · 4 Threads · Modus: ohne Grafik

| Ergebnis | Prüfung | Messwert |
|---|---|---|
| bestanden | Gleicher Seed ergibt gleiche Welt | Höhen-Hash 02F5917BF13C9C20, 33 Orte, Erzeugung 4287 ms |
| bestanden | Anderer Seed ergibt andere Welt | B963D6E555B8F1E4 |
| bestanden | Gleicher Seed ergibt gleiches fertiges Gelände (mit Abtrag unter Häusern) | E7D6E47311AAC7C5 |
| bestanden | Straßenhöhe stetig über Chunkgrenzen | größter Sprung je 0,5 m: 0.04 m |
| bestanden | Siedlungsverteilung 01a über 5 Seeds | LORD-16: Stadt 1, Dörfer 5 (17/19/14/17/15 Gebäude), Weiler 8 (4/2/4/3/5/3/4/2), Einzellagen 17; A1: Stadt 1, Dörfer 5 (13/17/20/17/17 Gebäude), Weiler 9 (3/5/2/3/3/5/3/4/4), Einzellagen 23; B2: Stadt 1, Dörfer 6 (21/13/17/20/19/17 Gebäude), Weiler 7 (2/5/5/5/5/3/4), Einzellagen 22; C3: Stadt 1, Dörfer 4 (20/15/19/17 Gebäude), Weiler 8 (4/5/4/3/4/3/5/3), Einzellagen 21; D4: Stadt 1, Dörfer 5 (18/21/20/21/14 Gebäude), Weiler 7 (4/3/5/3/3/2/5), Einzellagen 20 |
| bestanden | 10.000 Hordenereignisse: Klassen und Größen | Klasse 1: 55,1 % (40–79), Klasse 2: 30,2 % (80–149), Klasse 3: 11,7 % (150–249), Klasse 4: 3,0 % (250–399); Abstand 6,0–24,0 h, Ø 15,0 h |
| bestanden | Horde 350: Start außer Sicht, Fortbewegung, Verluste | 350 erzeugt, Start 1036 m entfernt, Route 1992 m, nach 60 s 79 m weiter, Verluste 40, verbleibend 310 |
| bestanden | Mittlere Dichte steigt von Wildnis bis Innenstadt | Wild: Ø 12 (135 Kacheln), Town: Ø 55 (1 Kacheln), CityResidential: Ø 125 (7 Kacheln), CityCore: Ø 187 (1 Kacheln) |
| bestanden | Gemessene Dichte je 250 × 250 m im Zielbereich (±20 %) | Wildnis 13, Dorf 40, Wohnviertel 151, Innenstadt 182 (Ziele 5–15, 25–50, 120–180, 200–300) |
| bestanden | Rückkehr in eine Kachel besetzt sie nicht neu | nach Erstbesetzung 1558, nach Weg 1643, nach Rückkehr 1643 |
| bestanden | Zehn automatische Generationen | 10 Dateien nach 12 Speicherungen |
| bestanden | Abgebrochener Schreibvorgang hinterlässt lesbaren Stand | geladen auto_000012.json, Spielminute 111 |
| bestanden | Beschädigte Kopie: Rückgriff auf älteren Stand, Kopie bleibt erhalten | geladen Spielminute 110, defekt: auto_000012.json: Prüfsumme stimmt nicht |
| bestanden | Platzmangel: sichtbare Warnung, letzter gültiger Stand bleibt | Schreiben verweigert, Laden weiter möglich |
| bestanden | Bildzeit-Auswertung (p99, Max, Ausreißer) | p99 6,00 ms, Max 20,0 ms, 1 Bild über Budget, Ergebnis "p99 erreicht, Ausreißer vorhanden" |
| bestanden | Zombie-Simulation 1.500 aktiv (600 im Stadtkern-Szenario), CPU je Tick | Ø 0,476 ms, p99 0,737 ms, Max 2,440 ms; nah 125, mittel 144, fern 1231, jagend 88 |
| bestanden | Bunkerstufen 1–3 (01b/01c): Anzahl, Verbindung, Erdüberdeckung, Sperre nach Sicherung, Hinweis | LORD-16: S1 17, S2 15, S3 4; A1: S1 24, S2 21, S3 4; B2: S1 19, S2 14, S3 4; C3: S1 17, S2 15, S3 4; D4: S1 30, S2 12, S3 4 · LORD-16 mit Stromsperre: 12 · gleich bei gleichem Seed: ja |
| bestanden | Bunkerstufen 4–5 (01c): Ebenen, Sektoren, Schächte, Geheimräume; Hauskeller | LORD-16: S4 2×2 Teile, S5 1×4 Teile; A1: S4 2×2 Teile, S5 1×4 Teile; B2: S4 2×2 Teile, S5 1×4 Teile; C3: S4 2×2 Teile, S5 1×4 Teile; D4: S4 2×2 Teile, S5 1×4 Teile; Hauskeller 117 in 2 Welten · Geheimräume 18, Labore/Archive 100, gleich bei gleichem Seed: ja |
| bestanden | Straßennetz (01a): Rangordnung, alle Orte verbunden, Steigung je Klasse, keine Brüche | LORD-16: A2.7 R0.4 B4.8 U1.2 L4.3 K3.9 O23.0 F3.3 P0.8 km, Höfe ohne Weg 0, Querneigung>Grenze 11/2169; A1: A3.7 R0.4 B3.2 U1.2 L6.5 K3.3 O21.7 F3.1 P0.6 km, Höfe ohne Weg 0, Querneigung>Grenze 24/2146; B2: A3.5 R0.4 B2.9 L5.5 K2.6 O21.4 F3.8 P1.9 km, Höfe ohne Weg 0, Querneigung>Grenze 5/2012; C3: A2.7 R0.4 B2.5 L6.1 K2.4 O23.6 F3.3 P1.2 km, Höfe ohne Weg 3, Querneigung>Grenze 4/2061; D4: A2.9 R0.5 B4.8 U2.4 L3.3 K3.0 O23.5 F2.5 P1.1 km, Höfe ohne Weg 0, Querneigung>Grenze 20/2118 · Umgehungen 7, Rampen 20, Brücken 15 |
| bestanden | Ortsaufbau (01a): Bezirke Zentrum/Wohnen/Industrie, Gebäude an Straßen, Türen zur Straße, keine Überlappung | Ruinenstadt Grüntal: Z39 W323 I40; Eichendorf: Z9 W57 I9; Krähenbrunn: Z17 W37 I7; Ruinenstadt Hohenfurt: Z27 W287 I42; Brandtal: Z21 W67 I8; Fichtenberg: Z12 W55 I14 … (15 Städte) |
| bestanden | Straßenausstattung über 5 Seeds: Leitplanken, Mittelwand, Sperren, Orts-, Ausfahrtschilder und Wegweiser | LORD-16: 720 Leitplanken, 31 Ortsschilder, 4 Ausfahrtschilder, 7 Kreuzungen mit 22 Wegweisern, 9 Wracks; A1: 1050 Leitplanken, 29 Ortsschilder, 4 Ausfahrtschilder, 9 Kreuzungen mit 29 Wegweisern, 12 Wracks; B2: 994 Leitplanken, 22 Ortsschilder, 4 Ausfahrtschilder, 5 Kreuzungen mit 15 Wegweisern, 10 Wracks; C3: 748 Leitplanken, 20 Ortsschilder, 4 Ausfahrtschilder, 8 Kreuzungen mit 25 Wegweisern, 11 Wracks; D4: 832 Leitplanken, 27 Ortsschilder, 4 Ausfahrtschilder, 11 Kreuzungen mit 34 Wegweisern, 12 Wracks |
| bestanden | Straßenverschleiß (M2-25): Zeit, Witterung, Klasse, Nutzung, Speichern | 1817 Abschnitte, Asphaltpunkte zugeordnet 6786/6786, Ø Zustand 0,39 → 30 Tage klar 0,437, Regen 0,492; Horde 200 × 17 s: +0,0034 |
| bestanden | Obergeschosse (M2-20b): Treppe, Kisten oben, Zombies steigen hinauf und hinunter | 200 von 230 hohen Wohnhäusern zweigeschossig, 270 Behälter oben; Zombie oben nach Treppe, Angriff, wieder hinaus |
| bestanden | Zombiemodell: eigene Figur aus 11 Gliedern, Kleidung, Gang im Shader, Dreiecksbudget | 1420 Dreiecke, 784 Ecken, Höhe 0.00–1.79 m, Breite ±0.29 m, Glieder 11, Bereiche 7 (mit Mantelschoß), Shader True; ferne Stufe ab 45 m 666 Dreiecke; bei 700 sichtbaren Figuren (100 nah, 600 fern) 541 Tsd. Dreiecke |
| bestanden | Zombiemodelle mit Animation (VAT): 8 Varianten, 2 Stufen, 9 Clips, Füße am Boden, Tempo, Clipwahl, Budget | 8 Varianten, nah bis 14210 Dreiecke, fern bis 3822; Gehen 0,96–1,29 m/s, Rennen 3,0–4,0 m/s; 100 nah + 600 fern = 3,7 Mio. Dreiecke, 16 Draw Calls (je Variante und Stufe) |
| bestanden | Händler über 5 Seeds: Standorte, Preise, Bestand, Ankaufsgrenze, Öffnungszeit, Schutzgebiet, Speichern | LORD-16: Ruinenstadt Grüntal St.2, Eichendorf St.1, Krähenbrunn St.1, Raststätte St.1; Handel LORD-16: Kauf ok, 17 Hämmer bis zur Ankaufsgrenze 280 Marken, neuer Tag, Bestandswechsel, Öffnungszeit, Speichern, Schutzgebiet (Zombie blieb bei 22.0 m, 0 Treffer); A1: Ruinenstadt Hohenfurt St.2, Brandtal St.1, Fichtenberg St.1, Raststätte St.1; B2: Ruinenstadt Moostal St.2, Aschenheim St.1, Fichtenwinkel St.1, Raststätte St.1; C3: Ruinenstadt Fichtendorf St.2, Lindenwinkel St.1, Birkental St.1, Raststätte St.1; D4: Ruinenstadt Steinfeld St.2, Eichenhausen St.1, Lindenbach St.1, Raststätte St.1 |
| bestanden | Gras: nicht auf Straßen und in Gebäuden, freie Wiesen bewachsen | LORD-16 Wiese 98 %, A1 Wiese 92 %, B2 Wiese 99 %, C3 Wiese 92 %, D4 Wiese 95 % |
| bestanden | Händlervermittlung: Aufträge je Händler, Stufen, Rufsperre, Lohn; Händlerruf mit Preisen und Angebot | Aufträge je Seed: LORD-16 12, A1 12, B2 12, C3 12, D4 12 |
| bestanden | Automaten: an Hauswänden in Städten und Raststätte, Ware, Kauf, Aufbrechen nur mit Werkzeug | Automaten je Seed: LORD-16 10, A1 11, B2 10, C3 10, D4 11 |
| bestanden | Schatzkarten: Verstecke im offenen Gelände, Hinweis, Beute, ausgrabbar; Herausforderungen | Karten: LORD-16 30/30, A1 30/30, B2 30/30, C3 30/30, D4 30/30 |
| bestanden | Herstellung: Rezepte, Buchung, Fortschritt, Abbruch, Ausgabe, Schmiedebestand, Lagerfeuer mit Brennstoff und Kochtopf, Wissen, Bauteile an Stationen | 140 Rezepte an 6 Stationen |
| bestanden | Bauen: Bauteile aus Stationen, Halt und Kragarm (Holz 3, Blech 5), Einsturz, Traglast, Halt nach Graben, Hindernis, Rückbau, Reparatur, Aufwerten, Speichern | Plattform 5 Felder, Einsturz 7 Teile, Überlast 6 Teile, nach Graben 3 |
| bestanden | Kisten und Lagerkisten (V9) | Beute 3 Teile auf 13 Plätzen, axt Q2 mit 42 % Zustand erhalten, Lagerkiste 30/30 gespeichert und geladen |
| bestanden | Kistenmodell Intakt: geladen | kiste_holz_intakt |
| bestanden | Kistenmodell Intakt: Kollision nach Form | 3 konvexe Teile |
| bestanden | Kistenmodell Intakt: steht auf dem Boden | yMin 0.000 |
| bestanden | Kistenmodell Abgenutzt: geladen | kiste_holz_abgenutzt |
| bestanden | Kistenmodell Abgenutzt: Kollision nach Form | 3 konvexe Teile |
| bestanden | Kistenmodell Abgenutzt: steht auf dem Boden | yMin 0.000 |
| bestanden | Kistenmodell Offen: geladen | kiste_holz_offen |
| bestanden | Kistenmodell Offen: Kollision nach Form | 16 konvexe Teile |
| bestanden | Kistenmodell Offen: steht auf dem Boden | yMin 0.000 |
| bestanden | Kistenmodell Zerstoert: geladen | kiste_holz_zerstoert |
| bestanden | Kistenmodell Zerstoert: Kollision nach Form | 16 konvexe Teile |
| bestanden | Kistenmodell Zerstoert: steht auf dem Boden | yMin 0.000 |
| bestanden | Kistenmodell Truemmer: geladen | kiste_holz_truemmer |
| bestanden | Kistenmodell Truemmer: Kollision nach Form | 5 konvexe Teile |
| bestanden | Kistenmodell Truemmer: steht auf dem Boden | yMin 0.000 |
| bestanden | Kistenmodell: geschlossen 1,00 × 0,66 × 0,67 m | 1.00 × 0.66 × 0.67 |
| bestanden | Kistenstellplatz: Deckel und Bretter bleiben im Raum | 480/480 |
| bestanden | Kistenstellplatz: Zustand meist erhalten (Drehung reicht) | 400/480 ohne kleineren Zustand |
| bestanden | Kistenstellplatz: ohne Raum (Bunker) nur geschlossen |  |
| bestanden | Kistenstellplatz: lose Bretter nicht unter Möbeln | Abgenutzt, 0° |
| bestanden | Kistenzustand: intakte POIs geschlossen oder Deckel verschoben | Abgenutzt,Offen,Intakt |
| bestanden | Kistenzustand: zerstörte POIs offen oder zerschlagen | Zerstoert,Offen |
| bestanden | Kistenzustand: Trümmer nie als Beutekiste |  |
| bestanden | Kistenzustand: reproduzierbar |  |
| bestanden | Blockkatalog: 14 Formen × 7 Materialien, 4 Drehungen, Kollision nach Form, Rezepte an Stationen, Setzen, Speichern, Rückbau | 98 Bauteilrezepte, 116 Kollisionsteile geprüft |
| bestanden | Blockvielfalt: 2335 Formen (Vorbild 2.247), geschlossen, 48 Lagen, Kollision je Teil, keine Dubletten, Formbausätze, Spielstand über Schlüssel | Würfel 384, Platten und Wände 93, Rampen und Keile 399, Rund 222, Säulen und Träger 122, Treppen und Stege 97, Dach 313, Zierleisten 178, Fenster und Türen 154, Zäune und Gitter 83, Bau 207, Ruinen 83; 6153 Teile, Ø 34 Dreiecke je Form, höchstens 444 (Kugel); verworfene Dubletten 1949; Kollision weicht höchstens 0.00 cm vom Sichtnetz ab (alle Formen × 48 Lagen); Kaltstart Katalog 1501 ms (statischer Konstruktor mit Dubletten-Abgleich), Formdaten ≈ 3029 KB |
| bestanden | Durchsicht und Löcher: 2335 Formen × 3 Lagen, je 3 Achsen × 7×7 Strahlen, Fugen zum Nachbarwürfel | 1078770 Strahlen, Löcher 0, Ein-/Austritte ungleich (offenes Netz) 0, Fugenlöcher 0 |
| bestanden | Zerstörungsstufen dünner Formen: 1268 Formen ohne Krater brechen stückweise ab (Stufen 1–4, alle 48 Lagen) | 60864 Netze, offen 0, nach innen 0, außerhalb 0, ohne Verlust 0, leer 0, ohne Bruchfläche 0 |
| bestanden | Gleiche Außenform (Belegung 48³ über 48 Lagen, unabhängig von der Teilung): keine Dubletten | 2335 Formen, 0 Dubletten |
| bestanden | Block-Limit oben und unten | Grundgestein -140 m, Gelände 23–513 m, Baugrenze 564 m; darüber: zu hoch zum Bauen (Baugrenze 564 m); darunter: Grundgestein; oberster Block: ok |
| bestanden | Krater-Netz geschlossen und sauber | 1696 Netze (105 Formen (alle ersten, jede 13. weitere mit Kratern; 1268 dünne oder kleine Formen brechen stückweise ab, BlockBreakTest) + Kasten × 4 Stufen × 4 Baustoffe), offene Kanten 0, mehrfach genutzte Kanten 0, umgeklappt 0, außerhalb der Hülle 0, Bruchdreiecke 542706, Ø 3595 / max 30052 Dreiecke (kaminoeffnung), über 8.000 im Rohkrater: 5 Formen (kaminoeffnung wl__hm fo_4_2_7_d wv_tr_8 wv_mb_8_4) → im Spiel Bruchstücke, Spielweg max 216 Dreiecke, über der Grenze 0, 41.7 ms je Netz |
| bestanden | Bruchnetz: heile Kanten scharf | heile Eckpunkte 11832963 (Katalog aus PR #15), davon mehr als 4 mm unter der Hülle (abgerundet) 287133, tiefer als 6 cm 32935 (2.4 %, Grenze 3 % mit Katalog, 0.41-Grundformen 1,3 %, vor 0.41 rund 12 %) |
| bestanden | Kein Gelände im Gebäude | 622 begehbare Gebäude, 264266 Messpunkte, darüber 0 |
| bestanden | Ausrüsten: Waffe in der Hand, gespeichert, nach Ablegen beste mitgeführte | Hand keule, geladen keule, nach Ablegen rohr, leer True |
| bestanden | Zerstörungsstufen je Block: 75/50/25/10 %, Farbe und Alpha je Stufe, Wechsel gemeldet | 5 Zustände, 4 Wechsel |
| bestanden | Infektion: Biss, Fortschritt, Schaden ab 100 %, Antibiotika, Ausheilen | nach 15 min 51 %, Behandlung −60 |
| bestanden | Spielprofil und Speicher-Migration v1 → v2 → v3 (alte Aufträge an falscher Station beim Laden erstattet) | 3 Änderungen v1, 2 Aufträge v2 erstattet (6 Lehm, 6 Ziegel + 1 Betonmischung), Profil UL, Vanilla gesperrt |
| bestanden | Fortschritt: jedes Rezept, jede Station und jedes Bauteil bis zu einer Startquelle zurückverfolgbar | 140 Rezepte, 8 Stationen erreichbar; Lagerfeuer und Werkbank ohne Händler; Ziegelkette Lehm → Schmiede → Mörtel → Werkbank |
| bestanden | Gegenstände: Qualität, Zustand, Verschleiß, Bruch, Wartung, Speichern, Rucksack beim Tod | Rohr Q4 hält 260 Schläge, abgenutzt ×0,75 |
| bestanden | Blutmond: Zeitplan mit Zufallsfenster, Warnung, Beginn/Ende, Gruppenstufe, Wellen, Höchstzahl, Ersatzspawns, kein Doppelstart, Laden mitten in der Nacht, einstellbare Werte | Abstände 6/7/8 Tage, Gruppenstufe 11, Budget 45, gleichzeitig ≤ 13, 4 Wellen |
| bestanden | Belagerung: Zombies schlagen eigene Bauten im Weg ein (Blutmond) | 24 Schläge, 240 Schaden, Ring 16 → 15, durchgebrochen True |
| bestanden | Statik: Sturz, Decke und Dach stürzen ohne Träger ein, Fundament hält | Teilschaden ja, Sturz hält/fällt True/True, Decke hält bei 2 Wänden True, Einsturz mit Dach True (3 Teile), Trümmer 5 |
| bestanden | Graben: Grube bis 6 m, Durchbruch öffnet Bunkerdecke | Durchbruch nach 9 Schlägen (OpenedBunker), freie Fläche 15 Schläge bis TooDeep, geänderte Punkte 2 |
| bestanden | Bunkerzombies: Weg über Türen zum Spieler, keine Wände durchlaufen, Sperre hält | erreicht 27/27 Anlagen in ≤ 40 s, Bilder außerhalb 0, hinter Sperre geblieben 12/12 |
| bestanden | Bunker geschlossen: Wände, Decken und Böden ohne Löcher (außer Türen und Schacht), 3 Seeds | 477600 Prüfpunkte |
| bestanden | Bunker und Keller: kein Sichtstrahl ins Freie (6 Richtungen je Raum) | 603 Räume, 293058 Strahlen, 0 Richtungen mit Durchblick |
| bestanden | Zombies über Brücken: von unten über die Auffahrt hinauf und von der Platte hinunter (1 Brücken) | hinauf 1/1, hinunter 1/1 |
| bestanden | Aufträge: Aushänge, 8 Auftragsarten Stufe 1–6, Eil- und Kombiaufträge, Belohnungswahl, Ablauf und Speicherstand | 76 Aushänge, 665 Aufträge in 5 Welten (Suche 38, Raeumen 205, Bergen 183, Liefern 76, Erkunden 44, Verteidigen 44, Strom 20, Reparieren 55; Stufen 1: 123, 2: 212, 3: 100, 4: 102, 5: 56, 6: 72); Eilaufträge 64, Kombi 16; Ablauf ok, Speichern ok |
| bestanden | Zombies betreten Häuser: Fenster, Tür einschlagen, wieder hinaus; nie in Wänden; Gebäudeschläfer | 622 Häuser, 3935 Öffnungen, Öffnungen gültig True; Fenster: drinnen nach 5.4 s, Angriff True; Tür: 15 Schläge, gebrochen nach 8.4 s, drinnen True; hinaus und Angriff True; Bilder in Wänden 0; Schläfer ruhen True, wachen auf True, in Häusern einer Kleinstadt 7, davon oben 1 (gültig True); Innenwände 197 in 180 Häusern, Weg durch 3 Räume True; Möbel 1289 (gültig True), Behälter 810 |
| bestanden | Gewässer über 5 Seeds (ls-gen-2.0): gleich je Seed, alte Welten ohne Teiche, fern von Anlagen/Straßen/Orten/Brücken, Spiegel unter dem Ufer, Wasserquellen, Abkochen | LORD-16 9T/3W/4L, A1 6T/6W/1L, B2 6T/2W/6L, C3 7T/1W/1L, D4 8T/4W/3L; Ruhr Teich 51 %, Brunnen 33 % |
| bestanden | Abbau (05, QS-A13): Bäume fällen nach Werkzeug, Holz nach Größe, Stumpf gespeichert; Bauteile geben Werkstoff nach Material, Werkzeugklasse, Qualität | Baum 1,0: Axt 4 Schläge, Machete 10, Faust 75; Holz 5–20; je 200 m³ Holz: Axt 800, Faust 331; Ziegel: Hammer 509, Axt 178 |
| bestanden | Horde am Teich: Route um das Wasser, alle passieren, niemand hängt am Ufer | LORD-16: Weiher (23 m) passiert nach 19,0 min, nächster Routenpunkt 34 m vom Ufer, tief im Wasser max. 0; B2: Weiher (35 m) passiert nach 16,1 min, nächster Routenpunkt 34 m vom Ufer, tief im Wasser max. 0 |
| bestanden | Landschaft (01e): Flüsse fließen nie bergauf, 20 Seeds | 288 Läufe, steigend 0 |
| bestanden | Landschaft (01e): jeder Fluss mündet (Fluss, See oder Weltrand) | ohne Mündung 0 |
| bestanden | Landschaft (01e): jeder See hat einen Abfluss | 96 Seen, ohne Abfluss 0 |
| bestanden | Landschaft (01e): Wasser bleibt im Bett (Ufer nicht >1 m unter dem Spiegel) | 11 von 36457 Uferpunkten (0.0 %) |
| bestanden | Landschaft (01e): Abwechslung, jede Welt mit Flüssen und Relief | Welten ohne Fluss 0, kleinstes Relief 433 m |
| bestanden | Landschaft (01e): Orte nicht im Wasser und nicht auf Graten | 109 Orte in 3 Welten, im Wasser 0, im Gebirgskern 0 |
| bestanden | Alte Welten bleiben gleich (ls-gen-1.9/2.0 bit-gleich, Landschaft erst ab 2.5) | 2.0: F7177D24607FA1B2, 1.9: 7C970C7CD697C253, neu ls-gen-2.5 |
| bestanden | Biome (W2): Schnee nur in der Höhe, 20 Seeds | alle stimmig, z. B. 0 Zellen unter Schneegrenze − 90 m |
| bestanden | Biome (W2): Tagebau nur flach und trocken, 20 Seeds | alle stimmig, z. B. 0 Zellen |
| bestanden | Biome (W2): Aue nur am Wasser oder in feuchten Senken, 20 Seeds | alle stimmig, z. B. 0 Zellen |
| bestanden | Biome (W2): Brand/Ödland nicht am Schnee (32 m), 20 Seeds | alle stimmig, z. B. 0 Zellen |
| bestanden | Biome (W2): Übergänge 150–400 m breit (Median), 20 Seeds | alle stimmig, z. B. 328 m bei 131 Grenzen |
| bestanden | Biome (W2): zufällig, je Seed an anderen Stellen | mittlere Überdeckung Sonderbiome 2.3 %, Arten Oedland/Tagebau/Brandgebiet, Schneegrenze 339–400 m |
| bestanden | Biome (W2): Start im Buchenwald, Bewuchs je Biom, ls-gen-2.0 ohne Biome | LORD-16: Start Hof Sandhausen Buchenwald 100 %, Wald Tagebau 0.00 Hochgebirge 0.00 Bergwald 0.25 Mittel 0.24; E5: Start Hof Birkental Buchenwald 100 %, Wald Tagebau 0.00 Hochgebirge 0.00 Bergwald 0.30 Mittel 0.29; K9: Start Hof Wolfswinkel Buchenwald 99 %, Wald Tagebau 0.00 Hochgebirge 0.00 Bergwald 0.23 Mittel 0.22 · ls-gen-2.0 Biome keine |
| bestanden | VFX Gore-Kanal packen | 12 Bereiche, Maske bis 4095, Blut in Hundertsteln; Abweichungen 0 |
| bestanden | VFX Trefferzonen und Abtrennen | Zonen ok, Gore reduziert trennt nichts ab True, Klinge trennt Arm True, Bauch aufgerissen: stumpf 296/2000, Schrot 1888/2000 |
| bestanden | VFX Ringpuffer-Obergrenzen | 10.000 Effekte bei 250/s: höchstens 96 gleichzeitig (Grenze 96), verdrängt 9904, nach Ablauf 0 aktiv |
| bestanden | VFX Pools unter Dauerfeuer | 5.000 Treffer: Knoten 1170 → 1170 (gleich), aktiv 96/96 Ausstöße, 256/256 Decals, 64/64 Lachen, 25.9 µs je Treffer ohne Grafik, 0 B je Treffer |
| bestanden | VFX Einstellungen vfx.json | Werte werden begrenzt (MaxBursts 256, Gore 2), Kommentare erlaubt, kaputte Datei → Startwerte |
| bestanden | VFX Gore V3 Abtrennen und Platzhalter | Klinge→2, Gore1→-1, schwach→-1, Explosion unten→9, Platzhalter aus, Teile 48 |
| bestanden | VFX Blut trocknet (matte Glanzkarten) | 17 matte Karten |
| bestanden | Klang: Regenstufen gleichleistungs überblendet | Leistung Regen 0,2–0,85: 0.86–1.00 (Ziel 0,7–1,3), trocken 0.00 |
| bestanden | Klang: innen Außenwetter −18 dB, Dachregen an | Außenregen innen -18.0 dB, Blechdach innen 0.71, außen 0.00 |
| bestanden | Klang: Donner nach Entfernung und Laufzeit d/343 | 500 m nah, 2 km mittel, 5 km fern (innen −6 dB), innen nah → gedämpft; 1715 m → 5.00 s |
| bestanden | Klang: Schrittschlüssel nach Tempo | schritt_kies_schleichen -8 dB, schritt_kies_gehen, schritt_kies_rennen +3 dB |
| bestanden | Klang: Varianten ohne Wiederholung, fehlender Schlüssel still | 400 Ziehungen: 0 direkte Wiederholungen, 4/4 Varianten genutzt, fehlender Schlüssel still |
| bestanden | Klang: Blitzhelligkeit nach Entfernung | 300 m 1.00, 2 km 0.79, 9 km 0.25 |
| bestanden | Klang: Atmo je Biom, Tag/Nacht, Regen, drinnen | Tag Vögel, Nacht Insekten, Brand ohne Leben, Regen Vögel 0.15, Keller innen Außen -17.6 dB |
| bestanden | Regel R-H1: jeder handelbare Gegenstand hat einen Grundwert | 145 Grundwerte, davon 115 aus Rezepten |
| bestanden | Regel R-H2/R-H3: Wert aus dem Rezept, Ankauf höchstens Herstellwert, kein Handelsgewinn | kein Rezept mit Gewinn, Holzblock 23 Marken |
| bestanden | Regel R-B1: Belohnungswahl gleichwertig, Wert steigt mit der Stufe | S1 66/64/69, S2 146/153/155, S3 204/228/200, S4 320/339/315, S5 480/478/477, S6 687/678/671 |
| bestanden | Regel R-V3: Kochen bringt 0–40 % mehr Nährwert (Abkochen ist Reinigung, R-V2) | eintopf ×1.36, braten ×1.00 |
| bestanden | Regel R-V4: Eintopf macht satt, satt heilt schneller | Heilung 60 s: normal +10.8, satt +16.2, endet nach 10 min ja |
| bestanden | Regel R-L1: Beutetabellen nennen nur bekannte, bewertete Gegenstände | 16 Tabellen, 4821 Funde geprüft |

**119 bestanden, 0 fehlgeschlagen** · Laufzeit 607.0 s

Hinweis: Diese Tests laufen ohne Fenster. Sie belegen Generator, Logik, Speicherstände und CPU-Zeit der Zombie-Simulation, nicht die Bildzeiten bei 1440p.
