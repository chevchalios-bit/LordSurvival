# Testbericht M2-0.2.0

Datum: 2026-12-05 21:49 · Rechner: Intel(R) Xeon(R) Processor @ 2.30GHz · 4 Threads · Modus: ohne Grafik

| Ergebnis | Prüfung | Messwert |
|---|---|---|
| bestanden | Gleicher Seed ergibt gleiche Welt | Höhen-Hash 193831BA02E72B8F, 35 Orte, Erzeugung 405 ms |
| bestanden | Anderer Seed ergibt andere Welt | 5538233A94EE6CD6 |
| bestanden | Straßenhöhe stetig über Chunkgrenzen | größter Sprung je 0,5 m: 0.15 m |
| bestanden | Siedlungsverteilung 01a über 5 Seeds | LORD-16: Stadt 1, Dörfer 4 (19/20/17/14 Gebäude), Weiler 10 (3/5/3/3/2/5/6/6/5/4), Einzellagen 18; A1: Stadt 1, Dörfer 5 (16/19/17/16/24 Gebäude), Weiler 10 (2/2/2/5/6/3/2/4/3/3), Einzellagen 25; B2: Stadt 1, Dörfer 6 (16/19/23/17/17/16 Gebäude), Weiler 7 (6/3/5/2/3/3/6), Einzellagen 21; C3: Stadt 1, Dörfer 5 (23/23/15/15/19 Gebäude), Weiler 10 (5/2/5/2/2/2/3/5/2/2), Einzellagen 21; D4: Stadt 1, Dörfer 5 (13/16/23/22/25 Gebäude), Weiler 9 (3/5/3/3/3/5/3/2/5), Einzellagen 22 |
| bestanden | 10.000 Hordenereignisse: Klassen und Größen | Klasse 1: 55,1 % (40–79), Klasse 2: 30,2 % (80–149), Klasse 3: 11,7 % (150–249), Klasse 4: 3,0 % (250–399); Abstand 6,0–24,0 h, Ø 15,0 h |
| bestanden | Horde 350: Start außer Sicht, Fortbewegung, Verluste | 350 erzeugt, Start 1386 m entfernt, Route 2144 m, nach 60 s 96 m weiter, Verluste 40, verbleibend 310 |
| bestanden | Mittlere Dichte steigt von Wildnis bis Innenstadt | Wild: Ø 13 (134 Kacheln), Town: Ø 60 (2 Kacheln), CityResidential: Ø 139 (8 Kacheln) |
| bestanden | Gemessene Dichte je 250 × 250 m im Zielbereich (±20 %) | Wildnis 12, Dorf 43, Wohnviertel 156, Innenstadt 241 (Ziele 5–15, 25–50, 120–180, 200–300) |
| bestanden | Rückkehr in eine Kachel besetzt sie nicht neu | nach Erstbesetzung 1516, nach Weg 1528, nach Rückkehr 1528 |
| bestanden | Zehn automatische Generationen | 10 Dateien nach 12 Speicherungen |
| bestanden | Abgebrochener Schreibvorgang hinterlässt lesbaren Stand | geladen auto_000012.json, Spielminute 111 |
| bestanden | Beschädigte Kopie: Rückgriff auf älteren Stand, Kopie bleibt erhalten | geladen Spielminute 110, defekt: auto_000012.json: 'g' is not a hex digit following '\u' within a JSON string. The string should be correctly escaped. Path: $.Payload | LineNumber: 0 | BytePositionInLine: 763. |
| bestanden | Platzmangel: sichtbare Warnung, letzter gültiger Stand bleibt | Schreiben verweigert, Laden weiter möglich |
| bestanden | Bildzeit-Auswertung (p99, Max, Ausreißer) | p99 7,00 ms, Max 20,0 ms, 1 Bild über Budget, Ergebnis "p99 erreicht, Ausreißer vorhanden" |
| bestanden | Zombie-Simulation 1.500 aktiv (600 im Stadtkern-Szenario), CPU je Tick | Ø 0,158 ms, p99 0,345 ms, Max 1,229 ms; nah 137, mittel 137, fern 1226, jagend 90 |
| bestanden | Bunkerstufen 1–3 (01b/01c): Anzahl, Verbindung, Erdüberdeckung, Sperre nach Sicherung, Hinweis | LORD-16: S1 12, S2 14, S3 4; A1: S1 18, S2 13, S3 4; B2: S1 22, S2 11, S3 4; C3: S1 12, S2 13, S3 4; D4: S1 23, S2 13, S3 4 · LORD-16 mit Stromsperre: 4 · gleich bei gleichem Seed: ja |
| bestanden | Statik: Sturz, Decke und Dach stürzen ohne Träger ein, Fundament hält | Teilschaden ja, Sturz hält/fällt True/True, Decke hält bei 2 Wänden True, Einsturz mit Dach True (3 Teile), Trümmer 5 |
| bestanden | Graben: Grube bis 6 m, Durchbruch öffnet Bunkerdecke | Durchbruch nach 8 Schlägen (OpenedBunker), freie Fläche 15 Schläge bis TooDeep, geänderte Punkte 2 |
| bestanden | Bunkerzombies: Weg über Türen zum Spieler, keine Wände durchlaufen, Sperre hält | erreicht 18/18 Anlagen in ≤ 40 s, Bilder außerhalb 0, hinter Sperre geblieben 4/4 |

**19 bestanden, 0 fehlgeschlagen** · Laufzeit 7.8 s

Hinweis: Diese Tests laufen ohne Fenster. Sie belegen Generator, Logik, Speicherstände und CPU-Zeit der Zombie-Simulation, nicht die Bildzeiten bei 1440p.
