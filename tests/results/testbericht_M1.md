# Testbericht M2-0.12.0

Datum: 2026-12-06 00:10 · Rechner: Intel(R) Xeon(R) Processor @ 2.30GHz · 4 Threads · Modus: ohne Grafik

| Ergebnis | Prüfung | Messwert |
|---|---|---|
| bestanden | Gleicher Seed ergibt gleiche Welt | Höhen-Hash 68F13C79D2E8D1B1, 40 Orte, Erzeugung 875 ms |
| bestanden | Anderer Seed ergibt andere Welt | 63849B8C7D4C1D28 |
| bestanden | Straßenhöhe stetig über Chunkgrenzen | größter Sprung je 0,5 m: 0.02 m |
| bestanden | Siedlungsverteilung 01a über 5 Seeds | LORD-16: Stadt 1, Dörfer 5 (21/23/21/15/17 Gebäude), Weiler 8 (3/3/4/4/4/5/5/2), Einzellagen 24; A1: Stadt 1, Dörfer 6 (26/17/17/17/22/20 Gebäude), Weiler 8 (2/5/3/2/3/4/4/4), Einzellagen 24; B2: Stadt 1, Dörfer 4 (19/17/21/21 Gebäude), Weiler 9 (3/5/2/3/5/3/4/2/5), Einzellagen 20; C3: Stadt 1, Dörfer 4 (13/14/19/13 Gebäude), Weiler 9 (4/5/5/4/3/5/3/3/2), Einzellagen 20; D4: Stadt 1, Dörfer 6 (14/15/17/12/11/15 Gebäude), Weiler 7 (5/5/4/3/2/3/2), Einzellagen 20 |
| bestanden | 10.000 Hordenereignisse: Klassen und Größen | Klasse 1: 55,1 % (40–79), Klasse 2: 30,2 % (80–149), Klasse 3: 11,7 % (150–249), Klasse 4: 3,0 % (250–399); Abstand 6,0–24,0 h, Ø 15,0 h |
| bestanden | Horde 350: Start außer Sicht, Fortbewegung, Verluste | 350 erzeugt, Start 1549 m entfernt, Route 2016 m, nach 60 s 85 m weiter, Verluste 40, verbleibend 310 |
| bestanden | Mittlere Dichte steigt von Wildnis bis Innenstadt | Wild: Ø 12 (135 Kacheln), Town: Ø 57 (3 Kacheln), CityResidential: Ø 141 (5 Kacheln), CityCore: Ø 246 (1 Kacheln) |
| bestanden | Gemessene Dichte je 250 × 250 m im Zielbereich (±20 %) | Wildnis 14, Dorf 42, Wohnviertel 167, Innenstadt 274 (Ziele 5–15, 25–50, 120–180, 200–300) |
| bestanden | Rückkehr in eine Kachel besetzt sie nicht neu | nach Erstbesetzung 1510, nach Weg 1573, nach Rückkehr 1573 |
| bestanden | Zehn automatische Generationen | 10 Dateien nach 12 Speicherungen |
| bestanden | Abgebrochener Schreibvorgang hinterlässt lesbaren Stand | geladen auto_000012.json, Spielminute 111 |
| bestanden | Beschädigte Kopie: Rückgriff auf älteren Stand, Kopie bleibt erhalten | geladen Spielminute 110, defekt: auto_000012.json: Prüfsumme stimmt nicht |
| bestanden | Platzmangel: sichtbare Warnung, letzter gültiger Stand bleibt | Schreiben verweigert, Laden weiter möglich |
| bestanden | Bildzeit-Auswertung (p99, Max, Ausreißer) | p99 7,00 ms, Max 20,0 ms, 1 Bild über Budget, Ergebnis "p99 erreicht, Ausreißer vorhanden" |
| bestanden | Zombie-Simulation 1.500 aktiv (600 im Stadtkern-Szenario), CPU je Tick | Ø 0,220 ms, p99 0,281 ms, Max 2,611 ms; nah 146, mittel 123, fern 1231, jagend 95 |
| bestanden | Bunkerstufen 1–3 (01b/01c): Anzahl, Verbindung, Erdüberdeckung, Sperre nach Sicherung, Hinweis | LORD-16: S1 29, S2 13, S3 4; A1: S1 22, S2 21, S3 4; B2: S1 15, S2 15, S3 4; C3: S1 15, S2 12, S3 4; D4: S1 17, S2 14, S3 4 · LORD-16 mit Stromsperre: 12 · gleich bei gleichem Seed: ja |
| bestanden | Bunkerstufen 4–5 (01c): Ebenen, Sektoren, Schächte, Geheimräume; Hauskeller | LORD-16: S4 2×2 Teile, S5 1×4 Teile; A1: S4 2×2 Teile, S5 1×4 Teile; B2: S4 2×2 Teile, S5 1×4 Teile; C3: S4 2×2 Teile, S5 1×4 Teile; D4: S4 2×2 Teile, S5 1×4 Teile; Hauskeller 132 in 2 Welten · Geheimräume 16, Labore/Archive 103, gleich bei gleichem Seed: ja |
| bestanden | Straßennetz (01a): Rangordnung, alle Orte verbunden, Steigung je Klasse, keine Brüche | LORD-16: A2.8 R0.2 B3.2 L4.3 K3.7 O20.9 F6.0 P1.4 km, Höfe ohne Weg 0, Querneigung>Grenze 3/2045; A1: A2.8 R0.4 B2.4 U0.5 L5.4 K4.0 O22.1 F5.3 P0.8 km, Höfe ohne Weg 0, Querneigung>Grenze 3/2146; B2: A2.7 R0.4 B3.3 U2.3 L4.4 K4.7 O22.4 F3.0 P0.3 km, Höfe ohne Weg 0, Querneigung>Grenze 4/2144; C3: A2.7 R0.5 B2.4 U1.3 L3.4 K4.8 O20.5 F3.1 P1.1 km, Höfe ohne Weg 0, Querneigung>Grenze 0/1917; D4: A2.6 R0.5 B3.2 U1.1 L5.2 K2.9 O21.4 F5.7 P1.8 km, Höfe ohne Weg 0, Querneigung>Grenze 0/2108 · Umgehungen 8, Rampen 18, Brücken 14 |
| bestanden | Ortsaufbau (01a): Bezirke Zentrum/Wohnen/Industrie, Gebäude an Straßen, Türen zur Straße, keine Überlappung | Ruinenstadt Aschental: Z28 W244 I33; Rabensberg: Z20 W93 I13; Birkenbrunn: Z17 W41 I6; Ruinenstadt Tannheim: Z22 W257 I28; Birkengrund: Z19 W58 I9; Rodenfeld: Z21 W87 I15 … (15 Städte) |
| bestanden | Straßenausstattung über 5 Seeds: Leitplanken, Mittelwand, Sperren, Orts- und Ausfahrtschilder | LORD-16: 820 Leitplanken, 28 Ortsschilder, 2 Ausfahrtschilder, 10 Wracks; A1: 760 Leitplanken, 30 Ortsschilder, 4 Ausfahrtschilder, 12 Wracks; B2: 744 Leitplanken, 29 Ortsschilder, 4 Ausfahrtschilder, 14 Wracks; C3: 736 Leitplanken, 26 Ortsschilder, 4 Ausfahrtschilder, 13 Wracks; D4: 704 Leitplanken, 27 Ortsschilder, 4 Ausfahrtschilder, 13 Wracks |
| bestanden | Statik: Sturz, Decke und Dach stürzen ohne Träger ein, Fundament hält | Teilschaden ja, Sturz hält/fällt True/True, Decke hält bei 2 Wänden True, Einsturz mit Dach True (3 Teile), Trümmer 5 |
| bestanden | Graben: Grube bis 6 m, Durchbruch öffnet Bunkerdecke | Durchbruch nach 8 Schlägen (OpenedBunker), freie Fläche 15 Schläge bis TooDeep, geänderte Punkte 2 |
| bestanden | Bunkerzombies: Weg über Türen zum Spieler, keine Wände durchlaufen, Sperre hält | erreicht 25/25 Anlagen in ≤ 40 s, Bilder außerhalb 0, hinter Sperre geblieben 12/12 |
| bestanden | Aufträge: Aushänge, 8 Auftragsarten Stufe 1–6, Eil- und Kombiaufträge, Belohnungswahl, Ablauf und Speicherstand | 81 Aushänge, 648 Aufträge in 5 Welten (Suche 33, Raeumen 223, Liefern 81, Reparieren 42, Bergen 146, Verteidigen 50, Erkunden 51, Strom 22; Stufen 1: 149, 2: 156, 3: 130, 4: 62, 5: 69, 6: 82); Eilaufträge 51, Kombi 19; Ablauf ok, Speichern ok |
| bestanden | Zombies betreten Häuser: Fenster, Tür einschlagen, wieder hinaus; nie in Wänden; Gebäudeschläfer | 616 Häuser, 4228 Öffnungen, Öffnungen gültig True; Fenster: drinnen nach 5.9 s, Angriff True; Tür: 15 Schläge, gebrochen nach 9.1 s, drinnen True; hinaus und Angriff True; Bilder in Wänden 0; Schläfer ruhen True, wachen auf True, in Häusern einer Kleinstadt 6; Innenwände 174 in 151 Häusern, Weg durch 3 Räume True; Möbel 1294 (gültig True), Behälter 775 |

**25 bestanden, 0 fehlgeschlagen** · Laufzeit 37.2 s

Hinweis: Diese Tests laufen ohne Fenster. Sie belegen Generator, Logik, Speicherstände und CPU-Zeit der Zombie-Simulation, nicht die Bildzeiten bei 1440p.
