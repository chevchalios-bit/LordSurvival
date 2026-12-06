# Testbericht M2-0.39.0-cp

Datum: 2026-12-06 17:21 · Rechner: Intel(R) Xeon(R) Processor @ 2.10GHz · 4 Threads · Modus: ohne Grafik

| Ergebnis | Prüfung | Messwert |
|---|---|---|
| bestanden | Gleicher Seed ergibt gleiche Welt | Höhen-Hash 27154E6CD5626626, 37 Orte, Erzeugung 3006 ms |
| bestanden | Anderer Seed ergibt andere Welt | 0047FD4B11287E4D |
| bestanden | Straßenhöhe stetig über Chunkgrenzen | größter Sprung je 0,5 m: 0.04 m bei 678/-1027 (Landstrasse L 217, Maske 1.00/1.00, Fluss 1000000 m) |
| bestanden | Siedlungsverteilung 01a über 5 Seeds | LORD-16: Stadt 1, Dörfer 6 (15/18/14/11/15/25 Gebäude), Weiler 10 (4/5/3/4/3/4/2/3/3/3), Einzellagen 18; A1: Stadt 1, Dörfer 6 (21/25/13/15/11/16 Gebäude), Weiler 9 (3/2/2/5/3/3/3/4/3), Einzellagen 24; B2: Stadt 1, Dörfer 6 (18/15/21/10/24/16 Gebäude), Weiler 8 (4/5/4/3/5/4/2/5), Einzellagen 23; C3: Stadt 1, Dörfer 5 (17/12/15/11/11 Gebäude), Weiler 7 (5/5/2/4/3/3/3), Einzellagen 21; D4: Stadt 1, Dörfer 4 (20/12/16/18 Gebäude), Weiler 9 (3/2/4/3/3/4/5/3/4), Einzellagen 20 |
| bestanden | 10.000 Hordenereignisse: Klassen und Größen | Klasse 1: 55,1 % (40–79), Klasse 2: 30,2 % (80–149), Klasse 3: 11,7 % (150–249), Klasse 4: 3,0 % (250–399); Abstand 6,0–24,0 h, Ø 15,0 h |
| bestanden | Horde 350: Start außer Sicht, Fortbewegung, Verluste | 350 erzeugt, Start 1300 m entfernt, Route 2132 m, nach 60 s 79 m weiter, Verluste 40, verbleibend 310 |
| bestanden | Mittlere Dichte steigt von Wildnis bis Innenstadt | Wild: Ø 13 (136 Kacheln), Town: Ø 60 (2 Kacheln), CityResidential: Ø 150 (6 Kacheln) |
| bestanden | Gemessene Dichte je 250 × 250 m im Zielbereich (±20 %) | Wildnis 10, Dorf 32, Wohnviertel 166, Innenstadt 203 (Ziele 5–15, 25–50, 120–180, 200–300) |
| bestanden | Rückkehr in eine Kachel besetzt sie nicht neu | nach Erstbesetzung 1445, nach Weg 1592, nach Rückkehr 1592 |
| bestanden | Zehn automatische Generationen | 10 Dateien nach 12 Speicherungen |
| bestanden | Abgebrochener Schreibvorgang hinterlässt lesbaren Stand | geladen auto_000012.json, Spielminute 111 |
| bestanden | Beschädigte Kopie: Rückgriff auf älteren Stand, Kopie bleibt erhalten | geladen Spielminute 110, defekt: auto_000012.json: 'g' is not a hex digit following '\u' within a JSON string. The string should be correctly escaped. Path: $.Payload | LineNumber: 0 | BytePositionInLine: 1154. |
| bestanden | Platzmangel: sichtbare Warnung, letzter gültiger Stand bleibt | Schreiben verweigert, Laden weiter möglich |
| bestanden | Bildzeit-Auswertung (p99, Max, Ausreißer) | p99 6,00 ms, Max 20,0 ms, 1 Bild über Budget, Ergebnis "p99 erreicht, Ausreißer vorhanden" |
| bestanden | Zombie-Simulation 1.500 aktiv (600 im Stadtkern-Szenario), CPU je Tick | Ø 0,394 ms, p99 0,954 ms, Max 1,988 ms; nah 147, mittel 121, fern 1232, jagend 104 |
| bestanden | Bunkerstufen 1–3 (01b/01c): Anzahl, Verbindung, Erdüberdeckung, Sperre nach Sicherung, Hinweis | LORD-16: S1 19, S2 20, S3 4; A1: S1 19, S2 18, S3 4; B2: S1 20, S2 17, S3 4; C3: S1 12, S2 14, S3 4; D4: S1 22, S2 18, S3 4 · LORD-16 mit Stromsperre: 12 · gleich bei gleichem Seed: ja |
| bestanden | Bunkerstufen 4–5 (01c): Ebenen, Sektoren, Schächte, Geheimräume; Hauskeller | LORD-16: S4 2×2 Teile, S5 1×4 Teile; A1: S4 2×2 Teile, S5 1×4 Teile; B2: S4 2×2 Teile, S5 1×4 Teile; C3: S4 2×2 Teile, S5 1×4 Teile; D4: S4 2×2 Teile, S5 1×4 Teile; Hauskeller 121 in 2 Welten · Geheimräume 15, Labore/Archive 104, gleich bei gleichem Seed: ja |
| bestanden | Straßennetz (01a): Rangordnung, alle Orte verbunden, Steigung je Klasse, keine Brüche | LORD-16: A2.8 R0.4 B3.5 U0.7 L5.9 K5.2 O22.0 F3.7 P0.9 km, Höfe ohne Weg 0, Querneigung>Grenze 2/2200; A1: A2.6 R0.4 B2.0 U0.7 L6.1 K5.8 O23.8 F4.9 P1.2 km, Höfe ohne Weg 0, Querneigung>Grenze 5/2306; B2: A2.8 R0.7 B5.9 U2.2 L5.4 K4.4 O23.7 F2.3 P1.9 km, Höfe ohne Weg 0, Querneigung>Grenze 5/2363; C3: A2.6 R0.4 B4.1 U2.0 L3.7 K3.1 O21.7 F3.9 P0.9 km, Höfe ohne Weg 0, Querneigung>Grenze 3/2078; D4: A2.6 R0.4 B3.5 U1.8 L3.5 K5.4 O22.3 F2.6 P1.8 km, Höfe ohne Weg 0, Querneigung>Grenze 1/2095 · Umgehungen 10, Rampen 22, Brücken 14 |
| bestanden | Ortsaufbau (01a): Bezirke Zentrum/Wohnen/Industrie, Gebäude an Straßen, Türen zur Straße, keine Überlappung | Ruinenstadt Erlenfurt: Z33 W259 I29; Rodendorf: Z18 W64 I11; Haldenrode: Z21 W81 I13; Ruinenstadt Fichtenwinkel: Z31 W339 I36; Steinbrunn: Z14 W68 I11; Felsbrunn: Z11 W63 I11 … (15 Städte) |
| bestanden | Straßenausstattung über 5 Seeds: Leitplanken, Mittelwand, Sperren, Orts-, Ausfahrtschilder und Wegweiser | LORD-16: 760 Leitplanken, 29 Ortsschilder, 4 Ausfahrtschilder, 12 Kreuzungen mit 37 Wegweisern, 9 Wracks; A1: 730 Leitplanken, 33 Ortsschilder, 4 Ausfahrtschilder, 7 Kreuzungen mit 22 Wegweisern, 12 Wracks; B2: 732 Leitplanken, 35 Ortsschilder, 6 Ausfahrtschilder, 16 Kreuzungen mit 52 Wegweisern, 10 Wracks; C3: 720 Leitplanken, 25 Ortsschilder, 4 Ausfahrtschilder, 7 Kreuzungen mit 24 Wegweisern, 11 Wracks; D4: 713 Leitplanken, 27 Ortsschilder, 4 Ausfahrtschilder, 10 Kreuzungen mit 31 Wegweisern, 12 Wracks |
| bestanden | Straßenverschleiß (M2-25): Zeit, Witterung, Klasse, Nutzung, Speichern | 1872 Abschnitte, Asphaltpunkte zugeordnet 6207/6207, Ø Zustand 0,39 → 30 Tage klar 0,435, Regen 0,491; Horde 200 × 17 s: +0,0034 |
| bestanden | Obergeschosse (M2-20b): Treppe, Kisten oben, Zombies steigen hinauf und hinunter | 182 von 213 hohen Wohnhäusern zweigeschossig, 227 Behälter oben; Zombie oben nach Treppe, Angriff, wieder hinaus |
| bestanden | Zombiemodell: eigene Figur aus 11 Gliedern, Kleidung, Gang im Shader, Dreiecksbudget | 1420 Dreiecke, 784 Ecken, Höhe 0.00–1.79 m, Breite ±0.29 m, Glieder 11, Bereiche 7 (mit Mantelschoß), Shader True; ferne Stufe ab 45 m 666 Dreiecke; bei 700 sichtbaren Figuren (100 nah, 600 fern) 541 Tsd. Dreiecke |
| bestanden | Zombiemodelle mit Animation (VAT): 8 Varianten, 2 Stufen, 9 Clips, Füße am Boden, Tempo, Clipwahl, Budget | 8 Varianten, nah bis 14210 Dreiecke, fern bis 3822; Gehen 0,96–1,29 m/s, Rennen 3,0–4,0 m/s; 100 nah + 600 fern = 3,7 Mio. Dreiecke, 16 Draw Calls (je Variante und Stufe) |
| bestanden | Händler über 5 Seeds: Standorte, Preise, Bestand, Ankaufsgrenze, Öffnungszeit, Schutzgebiet, Speichern | LORD-16: Ruinenstadt Erlenfurt St.2, Rodendorf St.1, Haldenrode St.1, Raststätte St.1; Handel LORD-16: Kauf ok, 6 Hämmer bis zur Ankaufsgrenze 280 Marken, neuer Tag, Bestandswechsel, Öffnungszeit, Speichern, Schutzgebiet (Zombie blieb bei 22.0 m, 0 Treffer); A1: Ruinenstadt Fichtenwinkel St.2, Steinbrunn St.1, Felsbrunn St.1, Raststätte St.1; B2: Ruinenstadt Felsgrund St.2, Haldendorf St.1, Eichenau St.1, Raststätte St.1; C3: Ruinenstadt Lindenwinkel St.2, Hirschau St.1, Hohenrode St.1, Raststätte St.1; D4: Ruinenstadt Sandgrund St.2, Waldwinkel St.1, Aschenau St.1, Raststätte St.1 |
| bestanden | Gras: nicht auf Straßen und in Gebäuden, freie Wiesen bewachsen | LORD-16 Wiese 95 %, A1 Wiese 95 %, B2 Wiese 98 %, C3 Wiese 98 %, D4 Wiese 97 % |
| bestanden | Händlervermittlung: Aufträge je Händler, Stufen, Rufsperre, Lohn; Händlerruf mit Preisen und Angebot | Aufträge je Seed: LORD-16 12, A1 12, B2 12, C3 12, D4 12 |
| bestanden | Automaten: an Hauswänden in Städten und Raststätte, Ware, Kauf, Aufbrechen nur mit Werkzeug | Automaten je Seed: LORD-16 10, A1 11, B2 11, C3 10, D4 8 |
| bestanden | Schatzkarten: Verstecke im offenen Gelände, Hinweis, Beute, ausgrabbar; Herausforderungen | Karten: LORD-16 30/30, A1 30/30, B2 30/30, C3 30/30, D4 30/30 |
| bestanden | Herstellung: Rezepte, Buchung, Fortschritt, Abbruch, Ausgabe, Schmiedebestand, Lagerfeuer mit Brennstoff und Kochtopf, Wissen, Bauteile an Stationen | 117 Rezepte an 6 Stationen |
| bestanden | Bauen: Bauteile aus Stationen, Halt und Kragarm (Holz 3, Blech 5), Einsturz, Traglast, Halt nach Graben, Hindernis, Rückbau, Reparatur, Aufwerten, Speichern | Plattform 5 Felder, Einsturz 7 Teile, Überlast 6 Teile, nach Graben 3 |
| bestanden | Blockkatalog: 12 Formen × 7 Materialien, 4 Drehungen, Kollision nach Form, Rezepte an Stationen, Setzen, Speichern, Rückbau | 84 Bauteilrezepte, 84 Kollisionsteile geprüft |
| bestanden | Zerstörungsstufen je Block: 75/50/25/10 %, Farbe und Alpha je Stufe, Wechsel gemeldet | 5 Zustände, 4 Wechsel |
| bestanden | Infektion: Biss, Fortschritt, Schaden ab 100 %, Antibiotika, Ausheilen | nach 15 min 51 %, Behandlung −60 |
| bestanden | Spielprofil und Speicher-Migration v1 → v2 | 3 Änderungen, Profil UL, Vanilla gesperrt |
| bestanden | Fortschritt: jedes Rezept, jede Station und jedes Bauteil bis zu einer Startquelle zurückverfolgbar | 117 Rezepte, 7 Stationen erreichbar; Lagerfeuer und Werkbank ohne Händler |
| bestanden | Gegenstände: Qualität, Zustand, Verschleiß, Bruch, Wartung, Speichern, Rucksack beim Tod | Rohr Q4 hält 260 Schläge, abgenutzt ×0,75 |
| bestanden | Blutmond: Zeitplan mit Zufallsfenster, Warnung, Beginn/Ende, Gruppenstufe, Wellen, Höchstzahl, Ersatzspawns, kein Doppelstart, Laden mitten in der Nacht, einstellbare Werte | Abstände 6/7/8 Tage, Gruppenstufe 11, Budget 45, gleichzeitig ≤ 13, 4 Wellen |
| bestanden | Belagerung: Zombies schlagen eigene Bauten im Weg ein (Blutmond) | 24 Schläge, 240 Schaden, Ring 16 → 15, durchgebrochen True |
| bestanden | Statik: Sturz, Decke und Dach stürzen ohne Träger ein, Fundament hält | Teilschaden ja, Sturz hält/fällt True/True, Decke hält bei 2 Wänden True, Einsturz mit Dach True (3 Teile), Trümmer 5 |
| bestanden | Graben: Grube bis 6 m, Durchbruch öffnet Bunkerdecke | Durchbruch nach 8 Schlägen (OpenedBunker), freie Fläche 15 Schläge bis TooDeep, geänderte Punkte 2 |
| bestanden | Bunkerzombies: Weg über Türen zum Spieler, keine Wände durchlaufen, Sperre hält | erreicht 32/32 Anlagen in ≤ 40 s, Bilder außerhalb 0, hinter Sperre geblieben 12/12 |
| bestanden | Bunker geschlossen: Wände, Decken und Böden ohne Löcher (außer Türen und Schacht), 3 Seeds | 503880 Prüfpunkte |
| bestanden | Zombies über Brücken: von unten über die Auffahrt hinauf und von der Platte hinunter (2 Brücken) | hinauf 2/2, hinunter 2/2 |
| bestanden | Aufträge: Aushänge, 8 Auftragsarten Stufe 1–6, Eil- und Kombiaufträge, Belohnungswahl, Ablauf und Speicherstand | 77 Aushänge, 676 Aufträge in 5 Welten (Bergen 158, Raeumen 237, Liefern 77, Reparieren 56, Erkunden 44, Suche 37, Strom 22, Verteidigen 45; Stufen 1: 127, 2: 197, 3: 117, 4: 83, 5: 68, 6: 84); Eilaufträge 72, Kombi 17; Ablauf ok, Speichern ok |
| bestanden | Zombies betreten Häuser: Fenster, Tür einschlagen, wieder hinaus; nie in Wänden; Gebäudeschläfer | 636 Häuser, 4020 Öffnungen, Öffnungen gültig True; Fenster: drinnen nach 5.4 s, Angriff True; Tür: 15 Schläge, gebrochen nach 8.4 s, drinnen True; hinaus und Angriff True; Bilder in Wänden 0; Schläfer ruhen True, wachen auf True, in Häusern einer Kleinstadt 13, davon oben 1 (gültig True); Innenwände 160 in 151 Häusern, Weg durch 3 Räume True; Möbel 1249 (gültig True), Behälter 787 |
| bestanden | Gewässer über 5 Seeds (ls-gen-2.0): gleich je Seed, alte Welten ohne Teiche, fern von Anlagen/Straßen/Orten/Brücken, Spiegel unter dem Ufer, Wasserquellen, Abkochen | LORD-16 9T/3W/4L, A1 6T/6W/1L, B2 6T/2W/6L, C3 7T/1W/1L, D4 8T/4W/1L; Ruhr Teich 52 %, Brunnen 32 % |
| bestanden | Abbau (05, QS-A13): Bäume fällen nach Werkzeug, Holz nach Größe, Stumpf gespeichert; Bauteile geben Werkstoff nach Material, Werkzeugklasse, Qualität | Baum 1,0: Axt 4 Schläge, Machete 10, Faust 75; Holz 5–20; je 200 m³ Holz: Axt 800, Faust 331; Ziegel: Hammer 509, Axt 178 |
| bestanden | Horde am Teich: Route um das Wasser, alle passieren, niemand hängt am Ufer | LORD-16: Weiher (36 m) passiert nach 18,4 min, nächster Routenpunkt 34 m vom Ufer, tief im Wasser max. 0; B2: Weiher (23 m) passiert nach 12,1 min, nächster Routenpunkt 34 m vom Ufer, tief im Wasser max. 0 |
| bestanden | Landschaft (01e): Flüsse fließen nie bergauf, 20 Seeds | 330 Läufe, steigend 0 |
| bestanden | Landschaft (01e): jeder Fluss mündet (Fluss, See oder Weltrand) | ohne Mündung 0 |
| bestanden | Landschaft (01e): jeder See hat einen Abfluss | 159 Seen, ohne Abfluss 0 |
| bestanden | Landschaft (01e): Wasser bleibt im Bett (Ufer nicht >1 m unter dem Spiegel) | 2 von 49347 Uferpunkten (0.0 %) |
| bestanden | Landschaft (01e): Abwechslung, jede Welt mit Flüssen und Relief | Welten ohne Fluss 0, kleinstes Relief 325 m |
| bestanden | Landschaft (01e): Orte nicht im Wasser und nicht auf Graten, jede Welt mit Stadt | 150 Orte in 4 Welten, im Wasser 0, im Gebirgskern 0, ohne Stadt 0 |
| bestanden | Alte Welten bleiben gleich (ls-gen-1.9/2.0 bit-gleich, Landschaft erst ab 2.5) | 2.0: F7177D24607FA1B2, 1.9: 7C970C7CD697C253, neu ls-gen-2.5 |
| bestanden | Biome (W2): Schnee nur in der Höhe, 20 Seeds | alle stimmig, z. B. 0 Zellen unter Schneegrenze − 90 m |
| bestanden | Biome (W2): Tagebau nur flach und trocken, 20 Seeds | alle stimmig, z. B. 0 Zellen |
| bestanden | Biome (W2): Aue nur am Wasser oder in feuchten Senken, 20 Seeds | alle stimmig, z. B. 0 Zellen |
| bestanden | Biome (W2): Brand/Ödland nicht am Schnee (32 m), 20 Seeds | alle stimmig, z. B. 0 Zellen |
| bestanden | Biome (W2): Übergänge 150–400 m breit (Median), 20 Seeds | alle stimmig, z. B. 184 m bei 146 Grenzen |
| bestanden | Biome (W2): zufällig, je Seed an anderen Stellen | mittlere Überdeckung Sonderbiome 2.7 %, Arten Oedland/Tagebau/Brandgebiet, Schneegrenze 339–400 m |
| bestanden | Biome (W2): Start im Buchenwald, Bewuchs je Biom, sichtbarer Schnee nur im Gebirge, ls-gen-2.0 ohne Biome | LORD-16: Schnee sichtbar 182 Punkte ab 357 m (Schneegrenze 392 m), sicher weiß außerhalb Hochgebirge 0; LORD-16: Start Hof Aschendorf Buchenwald 100 %, Wald Tagebau 0.00 Hochgebirge 0.00 Bergwald 0.22 Mittel 0.21; E5: Schnee sichtbar 84 Punkte ab 331 m (Schneegrenze 341 m), sicher weiß außerhalb Hochgebirge 0; E5: Start Hof Grünheim Buchenwald 100 %, Wald Tagebau 0.00 Hochgebirge 0.00 Bergwald 0.25 Mittel 0.24; K9: Schnee sichtbar 25 Punkte ab 306 m (Schneegrenze 339 m), sicher weiß außerhalb Hochgebirge 0; K9: Start Aschenrode Buchenwald 88 %, Wald Tagebau 0.00 Hochgebirge 0.00 Bergwald 0.20 Mittel 0.19 · ls-gen-2.0 Biome keine |
| bestanden | VFX Gore-Kanal packen | 12 Bereiche, Maske bis 4095, Blut in Hundertsteln; Abweichungen 0 |
| bestanden | VFX Trefferzonen und Abtrennen | Zonen ok, Gore reduziert trennt nichts ab True, Klinge trennt Arm True, Bauch aufgerissen: stumpf 296/2000, Schrot 1888/2000 |
| bestanden | VFX Ringpuffer-Obergrenzen | 10.000 Effekte bei 250/s: höchstens 96 gleichzeitig (Grenze 96), verdrängt 9904, nach Ablauf 0 aktiv |
| bestanden | VFX Pools unter Dauerfeuer | 5.000 Treffer: Knoten 802 → 802 (gleich), aktiv 96/96 Ausstöße, 256/256 Decals, 64/64 Lachen, 14.4 µs je Treffer ohne Grafik, 0 B je Treffer |
| bestanden | VFX Einstellungen vfx.json | Werte werden begrenzt (MaxBursts 256, Gore 2), Kommentare erlaubt, kaputte Datei → Startwerte |

**68 bestanden, 0 fehlgeschlagen** · Laufzeit 327.2 s

Hinweis: Diese Tests laufen ohne Fenster. Sie belegen Generator, Logik, Speicherstände und CPU-Zeit der Zombie-Simulation, nicht die Bildzeiten bei 1440p.
