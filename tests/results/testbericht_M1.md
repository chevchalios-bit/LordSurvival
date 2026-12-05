# Testbericht M2-0.6.1

Datum: 2026-12-05 22:43 · Rechner: Intel(R) Xeon(R) Processor @ 2.30GHz · 4 Threads · Modus: ohne Grafik

| Ergebnis | Prüfung | Messwert |
|---|---|---|
| bestanden | Gleicher Seed ergibt gleiche Welt | Höhen-Hash 4A20EB36CCF9F25D, 36 Orte, Erzeugung 531 ms |
| bestanden | Anderer Seed ergibt andere Welt | 32DDC1E30DB2A165 |
| bestanden | Straßenhöhe stetig über Chunkgrenzen | größter Sprung je 0,5 m: 0.04 m |
| bestanden | Siedlungsverteilung 01a über 5 Seeds | LORD-16: Stadt 1, Dörfer 5 (12/19/23/25/27 Gebäude), Weiler 8 (3/6/3/6/6/5/4/5), Einzellagen 20; A1: Stadt 1, Dörfer 5 (16/26/16/20/21 Gebäude), Weiler 9 (3/2/5/4/5/5/4/2/2), Einzellagen 23; B2: Stadt 1, Dörfer 5 (13/20/25/18/12 Gebäude), Weiler 9 (2/6/4/5/5/5/3/6/6), Einzellagen 20; C3: Stadt 1, Dörfer 5 (24/19/13/14/21 Gebäude), Weiler 9 (3/6/4/2/2/2/6/6/6), Einzellagen 20; D4: Stadt 1, Dörfer 6 (23/18/18/19/11/22 Gebäude), Weiler 10 (4/5/4/3/6/2/5/5/6/2), Einzellagen 23 |
| bestanden | 10.000 Hordenereignisse: Klassen und Größen | Klasse 1: 55,1 % (40–79), Klasse 2: 30,2 % (80–149), Klasse 3: 11,7 % (150–249), Klasse 4: 3,0 % (250–399); Abstand 6,0–24,0 h, Ø 15,0 h |
| bestanden | Horde 350: Start außer Sicht, Fortbewegung, Verluste | 350 erzeugt, Start 1245 m entfernt, Route 2183 m, nach 60 s 67 m weiter, Verluste 40, verbleibend 310 |
| bestanden | Mittlere Dichte steigt von Wildnis bis Innenstadt | Wild: Ø 13 (135 Kacheln), Town: Ø 56 (2 Kacheln), CityResidential: Ø 153 (6 Kacheln), CityCore: Ø 238 (1 Kacheln) |
| bestanden | Gemessene Dichte je 250 × 250 m im Zielbereich (±20 %) | Wildnis 6, Dorf 38, Wohnviertel 150, Innenstadt 262 (Ziele 5–15, 25–50, 120–180, 200–300) |
| bestanden | Rückkehr in eine Kachel besetzt sie nicht neu | nach Erstbesetzung 1747, nach Weg 1811, nach Rückkehr 1811 |
| bestanden | Zehn automatische Generationen | 10 Dateien nach 12 Speicherungen |
| bestanden | Abgebrochener Schreibvorgang hinterlässt lesbaren Stand | geladen auto_000012.json, Spielminute 111 |
| bestanden | Beschädigte Kopie: Rückgriff auf älteren Stand, Kopie bleibt erhalten | geladen Spielminute 110, defekt: auto_000012.json: Prüfsumme stimmt nicht |
| bestanden | Platzmangel: sichtbare Warnung, letzter gültiger Stand bleibt | Schreiben verweigert, Laden weiter möglich |
| bestanden | Bildzeit-Auswertung (p99, Max, Ausreißer) | p99 7,00 ms, Max 20,0 ms, 1 Bild über Budget, Ergebnis "p99 erreicht, Ausreißer vorhanden" |
| bestanden | Zombie-Simulation 1.500 aktiv (600 im Stadtkern-Szenario), CPU je Tick | Ø 0,228 ms, p99 0,327 ms, Max 1,297 ms; nah 141, mittel 127, fern 1232, jagend 103 |
| bestanden | Bunkerstufen 1–3 (01b/01c): Anzahl, Verbindung, Erdüberdeckung, Sperre nach Sicherung, Hinweis | LORD-16: S1 20, S2 7, S3 4; A1: S1 21, S2 9, S3 4; B2: S1 18, S2 13, S3 4; C3: S1 18, S2 17, S3 4; D4: S1 17, S2 9, S3 4 · LORD-16 mit Stromsperre: 4 · gleich bei gleichem Seed: ja |
| bestanden | Statik: Sturz, Decke und Dach stürzen ohne Träger ein, Fundament hält | Teilschaden ja, Sturz hält/fällt True/True, Decke hält bei 2 Wänden True, Einsturz mit Dach True (3 Teile), Trümmer 5 |
| bestanden | Graben: Grube bis 6 m, Durchbruch öffnet Bunkerdecke | Durchbruch nach 8 Schlägen (OpenedBunker), freie Fläche 15 Schläge bis TooDeep, geänderte Punkte 2 |
| bestanden | Bunkerzombies: Weg über Türen zum Spieler, keine Wände durchlaufen, Sperre hält | erreicht 11/11 Anlagen in ≤ 40 s, Bilder außerhalb 0, hinter Sperre geblieben 4/4 |
| bestanden | Aufträge: Aushänge, 8 Auftragsarten Stufe 1–6, Eil- und Kombiaufträge, Belohnungswahl, Ablauf und Speicherstand | 77 Aushänge, 616 Aufträge in 5 Welten (Bergen 108, Raeumen 223, Liefern 77, Reparieren 51, Verteidigen 45, Strom 37, Erkunden 42, Suche 33; Stufen 1: 143, 2: 168, 3: 106, 4: 57, 5: 104, 6: 38); Eilaufträge 40, Kombi 16; Ablauf ok, Speichern ok |
| bestanden | Zombies betreten Häuser: Fenster, Tür einschlagen, wieder hinaus; nie in Wänden; Gebäudeschläfer | 283 Häuser, 2525 Öffnungen, Öffnungen gültig True; Fenster: drinnen nach 5.4 s, Angriff True; Tür: 15 Schläge, gebrochen nach 19.2 s, drinnen True; hinaus und Angriff True; Bilder in Wänden 0; Schläfer ruhen True, wachen auf True, in Häusern einer Kleinstadt 17; Innenwände 226 in 131 Häusern, Weg durch 3 Räume True |

**21 bestanden, 0 fehlgeschlagen** · Laufzeit 13.3 s

Hinweis: Diese Tests laufen ohne Fenster. Sie belegen Generator, Logik, Speicherstände und CPU-Zeit der Zombie-Simulation, nicht die Bildzeiten bei 1440p.
