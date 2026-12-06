# Testbericht M2-0.39.0-cp

Datum: 2026-12-06 14:07 · Rechner: Intel(R) Xeon(R) Processor @ 2.30GHz · 4 Threads · Modus: ohne Grafik

| Ergebnis | Prüfung | Messwert |
|---|---|---|
| bestanden | Gleicher Seed ergibt gleiche Welt | Höhen-Hash F7177D24607FA1B2, 36 Orte, Erzeugung 1847 ms |
| bestanden | Anderer Seed ergibt andere Welt | 7CC415B15D6C21E0 |
| bestanden | Straßenhöhe stetig über Chunkgrenzen | größter Sprung je 0,5 m: 0.51 m |
| bestanden | Siedlungsverteilung 01a über 5 Seeds | LORD-16: Stadt 1, Dörfer 4 (15/13/18/16 Gebäude), Weiler 8 (5/5/2/4/2/2/3/2), Einzellagen 21; A1: Stadt 1, Dörfer 5 (17/23/17/14/19 Gebäude), Weiler 9 (4/2/4/4/3/3/3/4/2), Einzellagen 22; B2: Stadt 1, Dörfer 5 (20/25/18/15/21 Gebäude), Weiler 9 (4/2/3/5/5/2/3/4/2), Einzellagen 21; C3: Stadt 1, Dörfer 7 (23/12/13/16/24/19/20 Gebäude), Weiler 9 (5/5/3/4/5/3/2/4/2), Einzellagen 22; D4: Stadt 1, Dörfer 6 (27/14/11/17/18/13 Gebäude), Weiler 6 (3/5/3/4/2/2), Einzellagen 22 |
| bestanden | 10.000 Hordenereignisse: Klassen und Größen | Klasse 1: 55,1 % (40–79), Klasse 2: 30,2 % (80–149), Klasse 3: 11,7 % (150–249), Klasse 4: 3,0 % (250–399); Abstand 6,0–24,0 h, Ø 15,0 h |
| bestanden | Horde 350: Start außer Sicht, Fortbewegung, Verluste | 350 erzeugt, Start 947 m entfernt, Route 2240 m, nach 60 s 79 m weiter, Verluste 40, verbleibend 310 |
| bestanden | Mittlere Dichte steigt von Wildnis bis Innenstadt | Wild: Ø 12 (134 Kacheln), Town: Ø 65 (3 Kacheln), CityResidential: Ø 144 (6 Kacheln), CityCore: Ø 236 (1 Kacheln) |
| bestanden | Gemessene Dichte je 250 × 250 m im Zielbereich (±20 %) | Wildnis 5, Dorf 21, Wohnviertel 153, Innenstadt 224 (Ziele 5–15, 25–50, 120–180, 200–300) |
| bestanden | Rückkehr in eine Kachel besetzt sie nicht neu | nach Erstbesetzung 1611, nach Weg 1611, nach Rückkehr 1611 |
| bestanden | Zehn automatische Generationen | 10 Dateien nach 12 Speicherungen |
| bestanden | Abgebrochener Schreibvorgang hinterlässt lesbaren Stand | geladen auto_000012.json, Spielminute 111 |
| bestanden | Beschädigte Kopie: Rückgriff auf älteren Stand, Kopie bleibt erhalten | geladen Spielminute 110, defekt: auto_000012.json: 'g' is not a hex digit following '\u' within a JSON string. The string should be correctly escaped. Path: $.Payload | LineNumber: 0 | BytePositionInLine: 1154. |
| bestanden | Platzmangel: sichtbare Warnung, letzter gültiger Stand bleibt | Schreiben verweigert, Laden weiter möglich |
| bestanden | Bildzeit-Auswertung (p99, Max, Ausreißer) | p99 6,00 ms, Max 20,0 ms, 1 Bild über Budget, Ergebnis "p99 erreicht, Ausreißer vorhanden" |
| bestanden | Zombie-Simulation 1.500 aktiv (600 im Stadtkern-Szenario), CPU je Tick | Ø 0,400 ms, p99 0,662 ms, Max 2,829 ms; nah 132, mittel 145, fern 1223, jagend 94 |
| bestanden | Bunkerstufen 1–3 (01b/01c): Anzahl, Verbindung, Erdüberdeckung, Sperre nach Sicherung, Hinweis | LORD-16: S1 18, S2 11, S3 4; A1: S1 24, S2 13, S3 4; B2: S1 20, S2 17, S3 4; C3: S1 14, S2 10, S3 4; D4: S1 14, S2 13, S3 4 · LORD-16 mit Stromsperre: 12 · gleich bei gleichem Seed: ja |
| bestanden | Bunkerstufen 4–5 (01c): Ebenen, Sektoren, Schächte, Geheimräume; Hauskeller | LORD-16: S4 2×2 Teile, S5 1×4 Teile; A1: S4 2×2 Teile, S5 1×4 Teile; B2: S4 2×2 Teile, S5 1×4 Teile; C3: S4 2×2 Teile, S5 1×4 Teile; D4: S4 2×2 Teile, S5 1×4 Teile; Hauskeller 115 in 2 Welten · Geheimräume 20, Labore/Archive 96, gleich bei gleichem Seed: ja |
| bestanden | Straßennetz (01a): Rangordnung, alle Orte verbunden, Steigung je Klasse, keine Brüche | LORD-16: A2.7 R0.4 B2.5 U0.6 L4.2 K4.5 O24.4 F4.4 P0.7 km, Höfe ohne Weg 0, Querneigung>Grenze 4/2187; A1: A2.6 R0.4 B3.5 U1.9 L3.1 K5.6 O22.5 F3.5 P1.3 km, Höfe ohne Weg 0, Querneigung>Grenze 4/2149; B2: A2.7 R0.4 B4.2 U2.3 L3.1 K5.0 O21.4 F4.0 P1.9 km, Höfe ohne Weg 0, Querneigung>Grenze 3/2144; C3: A2.9 R0.7 B3.0 U0.6 L7.4 K6.3 O24.1 F4.0 P0.3 km, Höfe ohne Weg 0, Querneigung>Grenze 5/2445; D4: A2.8 R0.4 B3.3 U0.5 L5.5 K3.7 O22.4 F6.1 P1.1 km, Höfe ohne Weg 0, Querneigung>Grenze 3/2222 · Umgehungen 8, Rampen 22, Brücken 10 |
| bestanden | Ortsaufbau (01a): Bezirke Zentrum/Wohnen/Industrie, Gebäude an Straßen, Türen zur Straße, keine Überlappung | Ruinenstadt Aschenstedt: Z35 W302 I39; Heidefeld: Z23 W87 I13; Hirschdorf: Z17 W61 I9; Ruinenstadt Hohenfurt: Z29 W311 I36; Brandtal: Z25 W63 I5; Grünbrunn: Z23 W58 I8 … (15 Städte) |
| bestanden | Straßenausstattung über 5 Seeds: Leitplanken, Mittelwand, Sperren, Orts-, Ausfahrtschilder und Wegweiser | LORD-16: 755 Leitplanken, 27 Ortsschilder, 4 Ausfahrtschilder, 10 Kreuzungen mit 31 Wegweisern, 9 Wracks; A1: 716 Leitplanken, 31 Ortsschilder, 4 Ausfahrtschilder, 5 Kreuzungen mit 18 Wegweisern, 12 Wracks; B2: 752 Leitplanken, 32 Ortsschilder, 4 Ausfahrtschilder, 8 Kreuzungen mit 28 Wegweisern, 10 Wracks; C3: 750 Leitplanken, 33 Ortsschilder, 6 Ausfahrtschilder, 9 Kreuzungen mit 28 Wegweisern, 11 Wracks; D4: 760 Leitplanken, 24 Ortsschilder, 4 Ausfahrtschilder, 4 Kreuzungen mit 13 Wegweisern, 12 Wracks |
| bestanden | Straßenverschleiß (M2-25): Zeit, Witterung, Klasse, Nutzung, Speichern | 1835 Abschnitte, Asphaltpunkte zugeordnet 6502/6502, Ø Zustand 0,40 → 30 Tage klar 0,448, Regen 0,505; Horde 200 × 17 s: +0,0034 |
| bestanden | Obergeschosse (M2-20b): Treppe, Kisten oben, Zombies steigen hinauf und hinunter | 194 von 225 hohen Wohnhäusern zweigeschossig, 253 Behälter oben; Zombie oben nach Treppe, Angriff, wieder hinaus |
| bestanden | Zombiemodell: eigene Figur aus 11 Gliedern, Kleidung, Gang im Shader, Dreiecksbudget | 1420 Dreiecke, 784 Ecken, Höhe 0.00–1.79 m, Breite ±0.29 m, Glieder 11, Bereiche 7 (mit Mantelschoß), Shader True; ferne Stufe ab 45 m 666 Dreiecke; bei 700 sichtbaren Figuren (100 nah, 600 fern) 541 Tsd. Dreiecke |
| bestanden | Zombiemodelle mit Animation (VAT): 8 Varianten, 2 Stufen, 9 Clips, Füße am Boden, Tempo, Clipwahl, Budget | 8 Varianten, nah bis 14210 Dreiecke, fern bis 3822; Gehen 0,96–1,29 m/s, Rennen 3,0–4,0 m/s; 100 nah + 600 fern = 3,7 Mio. Dreiecke, 16 Draw Calls (je Variante und Stufe) |
| bestanden | Händler über 5 Seeds: Standorte, Preise, Bestand, Ankaufsgrenze, Öffnungszeit, Schutzgebiet, Speichern | LORD-16: Ruinenstadt Aschenstedt St.2, Heidefeld St.1, Hirschdorf St.1, Raststätte St.1; Handel LORD-16: Kauf ok, 6 Hämmer bis zur Ankaufsgrenze 280 Marken, neuer Tag, Bestandswechsel, Öffnungszeit, Speichern, Schutzgebiet (Zombie blieb bei 22.0 m, 0 Treffer); A1: Ruinenstadt Hohenfurt St.2, Brandtal St.1, Grünbrunn St.1, Raststätte St.1; B2: Ruinenstadt Rodental St.2, Felsfurt St.1, Grünrode St.1, Raststätte St.1; C3: Ruinenstadt Aschental St.2, Birkenbrunn St.1, Haldenbach St.1, Raststätte St.1; D4: Ruinenstadt Mühldorf St.2, Rodendorf St.1, Brandwinkel St.1, Raststätte St.1 |
| bestanden | Gras: nicht auf Straßen und in Gebäuden, freie Wiesen bewachsen | LORD-16 Wiese 99 %, A1 Wiese 100 %, B2 Wiese 99 %, C3 Wiese 99 %, D4 Wiese 99 % |
| bestanden | Händlervermittlung: Aufträge je Händler, Stufen, Rufsperre, Lohn; Händlerruf mit Preisen und Angebot | Aufträge je Seed: LORD-16 12, A1 12, B2 12, C3 12, D4 12 |
| bestanden | Automaten: an Hauswänden in Städten und Raststätte, Ware, Kauf, Aufbrechen nur mit Werkzeug | Automaten je Seed: LORD-16 10, A1 10, B2 10, C3 9, D4 12 |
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
| bestanden | Bunkerzombies: Weg über Türen zum Spieler, keine Wände durchlaufen, Sperre hält | erreicht 23/23 Anlagen in ≤ 40 s, Bilder außerhalb 0, hinter Sperre geblieben 12/12 |
| bestanden | Bunker geschlossen: Wände, Decken und Böden ohne Löcher (außer Türen und Schacht), 3 Seeds | 479208 Prüfpunkte |
| bestanden | Zombies über Brücken: von unten über die Auffahrt hinauf und von der Platte hinunter (2 Brücken) | hinauf 2/2, hinunter 2/2 |
| bestanden | Aufträge: Aushänge, 8 Auftragsarten Stufe 1–6, Eil- und Kombiaufträge, Belohnungswahl, Ablauf und Speicherstand | 75 Aushänge, 660 Aufträge in 5 Welten (Bergen 161, Strom 22, Raeumen 228, Liefern 75, Reparieren 56, Erkunden 39, Verteidigen 47, Suche 32; Stufen 1: 127, 2: 193, 3: 109, 4: 95, 5: 75, 6: 61); Eilaufträge 59, Kombi 17; Ablauf ok, Speichern ok |
| bestanden | Zombies betreten Häuser: Fenster, Tür einschlagen, wieder hinaus; nie in Wänden; Gebäudeschläfer | 654 Häuser, 4187 Öffnungen, Öffnungen gültig True; Fenster: drinnen nach 5.4 s, Angriff True; Tür: 15 Schläge, gebrochen nach 18.7 s, drinnen True; hinaus und Angriff True; Bilder in Wänden 0; Schläfer ruhen True, wachen auf True, in Häusern einer Kleinstadt 18, davon oben 2 (gültig True); Innenwände 175 in 160 Häusern, Weg durch 3 Räume True; Möbel 1321 (gültig True), Behälter 822 |
| bestanden | Gewässer über 5 Seeds (ls-gen-2.0): gleich je Seed, alte Welten ohne Teiche, fern von Anlagen/Straßen/Orten/Brücken, Spiegel unter dem Ufer, Wasserquellen, Abkochen | LORD-16 9T/3W/3L, A1 6T/1W/1L, B2 6T/2W/5L, C3 7T/1W/2L, D4 8T/3W/3L; Ruhr Teich 52 %, Brunnen 32 % |
| bestanden | Abbau (05, QS-A13): Bäume fällen nach Werkzeug, Holz nach Größe, Stumpf gespeichert; Bauteile geben Werkstoff nach Material, Werkzeugklasse, Qualität | Baum 1,0: Axt 4 Schläge, Machete 10, Faust 75; Holz 5–20; je 200 m³ Holz: Axt 800, Faust 331; Ziegel: Hammer 509, Axt 178 |
| bestanden | Horde am Teich: Route um das Wasser, alle passieren, niemand hängt am Ufer | LORD-16: Weiher (30 m) passiert nach 21,6 min, nächster Routenpunkt 34 m vom Ufer, tief im Wasser max. 0; B2: Weiher (23 m) passiert nach 18,7 min, nächster Routenpunkt 34 m vom Ufer, tief im Wasser max. 0 |
| bestanden | VFX Gore-Kanal packen | 12 Bereiche, Maske bis 4095, Blut in Hundertsteln; Abweichungen 0 |
| bestanden | VFX Trefferzonen und Abtrennen | Zonen ok, Gore reduziert trennt nichts ab True, Klinge trennt Arm True, Bauch aufgerissen: stumpf 296/2000, Schrot 1888/2000 |
| bestanden | VFX Ringpuffer-Obergrenzen | 10.000 Effekte bei 250/s: höchstens 96 gleichzeitig (Grenze 96), verdrängt 9904, nach Ablauf 0 aktiv |
| bestanden | VFX Pools unter Dauerfeuer | 5.000 Treffer: Knoten 802 → 802 (gleich), aktiv 96/96 Ausstöße, 256/256 Decals, 64/64 Lachen, 15.9 µs je Treffer ohne Grafik, 0 B je Treffer |
| bestanden | VFX Einstellungen vfx.json | Werte werden begrenzt (MaxBursts 256, Gore 2), Kommentare erlaubt, kaputte Datei → Startwerte |

**54 bestanden, 0 fehlgeschlagen** · Laufzeit 144.5 s

Hinweis: Diese Tests laufen ohne Fenster. Sie belegen Generator, Logik, Speicherstände und CPU-Zeit der Zombie-Simulation, nicht die Bildzeiten bei 1440p.
