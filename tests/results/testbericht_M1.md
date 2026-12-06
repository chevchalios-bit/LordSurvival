# Testbericht M2-0.17.0

Datum: 2026-12-06 03:38 · Rechner: Intel(R) Xeon(R) Processor @ 2.30GHz · 4 Threads · Modus: ohne Grafik

| Ergebnis | Prüfung | Messwert |
|---|---|---|
| bestanden | Gleicher Seed ergibt gleiche Welt | Höhen-Hash E0D95AD5834CCDB9, 39 Orte, Erzeugung 963 ms |
| bestanden | Anderer Seed ergibt andere Welt | 33E569062C41F604 |
| bestanden | Straßenhöhe stetig über Chunkgrenzen | größter Sprung je 0,5 m: 0.03 m |
| bestanden | Siedlungsverteilung 01a über 5 Seeds | LORD-16: Stadt 1, Dörfer 4 (19/24/10/28 Gebäude), Weiler 7 (2/3/4/5/2/5/5), Einzellagen 25; A1: Stadt 1, Dörfer 5 (16/18/12/21/21 Gebäude), Weiler 7 (5/4/4/5/5/4/4), Einzellagen 26; B2: Stadt 1, Dörfer 6 (24/16/18/20/17/25 Gebäude), Weiler 6 (2/2/4/3/4/4), Einzellagen 24; C3: Stadt 1, Dörfer 5 (16/14/20/26/14 Gebäude), Weiler 8 (2/2/2/3/3/2/3/3), Einzellagen 24; D4: Stadt 1, Dörfer 7 (18/21/14/22/18/16/15 Gebäude), Weiler 9 (5/5/5/5/3/5/3/2/2), Einzellagen 21 |
| bestanden | 10.000 Hordenereignisse: Klassen und Größen | Klasse 1: 55,1 % (40–79), Klasse 2: 30,2 % (80–149), Klasse 3: 11,7 % (150–249), Klasse 4: 3,0 % (250–399); Abstand 6,0–24,0 h, Ø 15,0 h |
| bestanden | Horde 350: Start außer Sicht, Fortbewegung, Verluste | 350 erzeugt, Start 1598 m entfernt, Route 1959 m, nach 60 s 75 m weiter, Verluste 40, verbleibend 310 |
| bestanden | Mittlere Dichte steigt von Wildnis bis Innenstadt | Wild: Ø 13 (136 Kacheln), Town: Ø 56 (2 Kacheln), CityResidential: Ø 162 (6 Kacheln) |
| bestanden | Gemessene Dichte je 250 × 250 m im Zielbereich (±20 %) | Wildnis 6, Dorf 35, Wohnviertel 162, Innenstadt 266 (Ziele 5–15, 25–50, 120–180, 200–300) |
| bestanden | Rückkehr in eine Kachel besetzt sie nicht neu | nach Erstbesetzung 1573, nach Weg 1687, nach Rückkehr 1687 |
| bestanden | Zehn automatische Generationen | 10 Dateien nach 12 Speicherungen |
| bestanden | Abgebrochener Schreibvorgang hinterlässt lesbaren Stand | geladen auto_000012.json, Spielminute 111 |
| bestanden | Beschädigte Kopie: Rückgriff auf älteren Stand, Kopie bleibt erhalten | geladen Spielminute 110, defekt: auto_000012.json: '0x09' is invalid within a JSON string. The string should be correctly escaped. Path: $.Payload | LineNumber: 0 | BytePositionInLine: 946. |
| bestanden | Platzmangel: sichtbare Warnung, letzter gültiger Stand bleibt | Schreiben verweigert, Laden weiter möglich |
| bestanden | Bildzeit-Auswertung (p99, Max, Ausreißer) | p99 7,00 ms, Max 20,0 ms, 1 Bild über Budget, Ergebnis "p99 erreicht, Ausreißer vorhanden" |
| bestanden | Zombie-Simulation 1.500 aktiv (600 im Stadtkern-Szenario), CPU je Tick | Ø 0,234 ms, p99 0,326 ms, Max 1,271 ms; nah 124, mittel 149, fern 1227, jagend 88 |
| bestanden | Bunkerstufen 1–3 (01b/01c): Anzahl, Verbindung, Erdüberdeckung, Sperre nach Sicherung, Hinweis | LORD-16: S1 15, S2 12, S3 4; A1: S1 21, S2 13, S3 4; B2: S1 27, S2 15, S3 4; C3: S1 24, S2 19, S3 4; D4: S1 22, S2 17, S3 4 · LORD-16 mit Stromsperre: 12 · gleich bei gleichem Seed: ja |
| bestanden | Bunkerstufen 4–5 (01c): Ebenen, Sektoren, Schächte, Geheimräume; Hauskeller | LORD-16: S4 2×2 Teile, S5 1×4 Teile; A1: S4 2×2 Teile, S5 1×4 Teile; B2: S4 2×2 Teile, S5 1×4 Teile; C3: S4 2×2 Teile, S5 1×4 Teile; D4: S4 2×2 Teile, S5 1×4 Teile; Hauskeller 128 in 2 Welten · Geheimräume 14, Labore/Archive 106, gleich bei gleichem Seed: ja |
| bestanden | Straßennetz (01a): Rangordnung, alle Orte verbunden, Steigung je Klasse, keine Brüche | LORD-16: A2.7 R0.7 B3.5 L3.0 K5.3 O21.9 F4.1 P1.1 km, Höfe ohne Weg 0, Querneigung>Grenze 4/2070; A1: A2.7 R0.6 B2.3 U1.4 L5.6 K4.4 O25.1 F4.2 P2.2 km, Höfe ohne Weg 0, Querneigung>Grenze 6/2317; B2: A2.8 R0.4 B3.6 U0.6 L5.2 K3.9 O23.2 F5.2 P1.5 km, Höfe ohne Weg 0, Querneigung>Grenze 6/2241; C3: A2.7 R0.4 B2.4 U0.6 L4.8 K4.2 O23.7 F5.5 P1.7 km, Höfe ohne Weg 0, Querneigung>Grenze 2/2206; D4: A2.7 R0.4 B3.7 U0.7 L6.4 K4.3 O22.5 F3.6 P0.7 km, Höfe ohne Weg 0, Querneigung>Grenze 7/2218 · Umgehungen 4, Rampen 24, Brücken 12 |
| bestanden | Ortsaufbau (01a): Bezirke Zentrum/Wohnen/Industrie, Gebäude an Straßen, Türen zur Straße, keine Überlappung | Ruinenstadt Rodengrund: Z28 W290 I39; Sandberg: Z11 W70 I13; Rodenau: Z22 W65 I6; Ruinenstadt Lindengrund: Z32 W317 I39; Birkenberg: Z25 W55 I11; Aschengrund: Z26 W81 I13 … (15 Städte) |
| bestanden | Straßenausstattung über 5 Seeds: Leitplanken, Mittelwand, Sperren, Orts-, Ausfahrtschilder und Wegweiser | LORD-16: 682 Leitplanken, 23 Ortsschilder, 6 Ausfahrtschilder, 4 Kreuzungen mit 12 Wegweisern, 11 Wracks; A1: 692 Leitplanken, 27 Ortsschilder, 6 Ausfahrtschilder, 9 Kreuzungen mit 29 Wegweisern, 11 Wracks; B2: 761 Leitplanken, 27 Ortsschilder, 4 Ausfahrtschilder, 9 Kreuzungen mit 28 Wegweisern, 9 Wracks; C3: 730 Leitplanken, 28 Ortsschilder, 4 Ausfahrtschilder, 6 Kreuzungen mit 18 Wegweisern, 11 Wracks; D4: 728 Leitplanken, 35 Ortsschilder, 4 Ausfahrtschilder, 7 Kreuzungen mit 21 Wegweisern, 11 Wracks |
| bestanden | Straßenverschleiß (M2-25): Zeit, Witterung, Klasse, Nutzung, Speichern | 1742 Abschnitte, Asphaltpunkte zugeordnet 5914/5914, Ø Zustand 0,40 → 30 Tage klar 0,447, Regen 0,504; Horde 200 × 17 s: +0,0034 |
| bestanden | Obergeschosse (M2-20b): Treppe, Kisten oben, Zombies steigen hinauf und hinunter | 204 von 232 hohen Wohnhäusern zweigeschossig, 260 Behälter oben; Zombie oben nach Treppe, Angriff, wieder hinaus |
| bestanden | Zombiemodell: eigene Figur aus 11 Gliedern, Kleidung, Gang im Shader, Dreiecksbudget | 1420 Dreiecke, 784 Ecken, Höhe 0.00–1.79 m, Breite ±0.29 m, Glieder 11, Bereiche 7 (mit Mantelschoß), Shader True; ferne Stufe ab 45 m 666 Dreiecke; bei 700 sichtbaren Figuren (100 nah, 600 fern) 541 Tsd. Dreiecke |
| bestanden | Statik: Sturz, Decke und Dach stürzen ohne Träger ein, Fundament hält | Teilschaden ja, Sturz hält/fällt True/True, Decke hält bei 2 Wänden True, Einsturz mit Dach True (3 Teile), Trümmer 5 |
| bestanden | Graben: Grube bis 6 m, Durchbruch öffnet Bunkerdecke | Durchbruch nach 8 Schlägen (OpenedBunker), freie Fläche 15 Schläge bis TooDeep, geänderte Punkte 2 |
| bestanden | Bunkerzombies: Weg über Türen zum Spieler, keine Wände durchlaufen, Sperre hält | erreicht 24/24 Anlagen in ≤ 40 s, Bilder außerhalb 0, hinter Sperre geblieben 12/12 |
| bestanden | Aufträge: Aushänge, 8 Auftragsarten Stufe 1–6, Eil- und Kombiaufträge, Belohnungswahl, Ablauf und Speicherstand | 79 Aushänge, 632 Aufträge in 5 Welten (Bergen 151, Raeumen 202, Liefern 79, Reparieren 39, Verteidigen 44, Suche 41, Erkunden 57, Strom 19; Stufen 1: 136, 2: 160, 3: 124, 4: 70, 5: 68, 6: 74); Eilaufträge 67, Kombi 18; Ablauf ok, Speichern ok |
| bestanden | Zombies betreten Häuser: Fenster, Tür einschlagen, wieder hinaus; nie in Wänden; Gebäudeschläfer | 654 Häuser, 4083 Öffnungen, Öffnungen gültig True; Fenster: drinnen nach 5.4 s, Angriff True; Tür: 15 Schläge, gebrochen nach 9.2 s, drinnen True; hinaus und Angriff True; Bilder in Wänden 0; Schläfer ruhen True, wachen auf True, in Häusern einer Kleinstadt 10, davon oben 1 (gültig True); Innenwände 172 in 155 Häusern, Weg durch 3 Räume True; Möbel 1295 (gültig True), Behälter 815 |

**28 bestanden, 0 fehlgeschlagen** · Laufzeit 42.4 s

Hinweis: Diese Tests laufen ohne Fenster. Sie belegen Generator, Logik, Speicherstände und CPU-Zeit der Zombie-Simulation, nicht die Bildzeiten bei 1440p.
