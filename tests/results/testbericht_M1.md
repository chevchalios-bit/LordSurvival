# Testbericht M2-0.3.0

Datum: 2026-12-05 22:11 · Rechner: Intel(R) Xeon(R) Processor @ 2.30GHz · 4 Threads · Modus: ohne Grafik

| Ergebnis | Prüfung | Messwert |
|---|---|---|
| bestanden | Gleicher Seed ergibt gleiche Welt | Höhen-Hash AFB3A98264F6E0C4, 45 Orte, Erzeugung 442 ms |
| bestanden | Anderer Seed ergibt andere Welt | 8D44702CCDE799B7 |
| bestanden | Straßenhöhe stetig über Chunkgrenzen | größter Sprung je 0,5 m: 0.09 m |
| bestanden | Siedlungsverteilung 01a über 5 Seeds | LORD-16: Stadt 1, Dörfer 7 (14/14/19/28/22/23/24 Gebäude), Weiler 9 (6/5/2/3/3/2/6/2/5), Einzellagen 26; A1: Stadt 1, Dörfer 6 (18/16/23/16/14/17 Gebäude), Weiler 9 (3/4/5/6/4/5/5/6/4), Einzellagen 20; B2: Stadt 1, Dörfer 5 (15/22/25/15/18 Gebäude), Weiler 7 (5/6/4/6/6/4/5), Einzellagen 26; C3: Stadt 1, Dörfer 7 (13/17/21/21/15/15/18 Gebäude), Weiler 8 (2/4/6/5/3/3/4/5), Einzellagen 22; D4: Stadt 1, Dörfer 4 (16/13/18/18 Gebäude), Weiler 8 (4/6/5/3/6/4/3/2), Einzellagen 24 |
| bestanden | 10.000 Hordenereignisse: Klassen und Größen | Klasse 1: 55,1 % (40–79), Klasse 2: 30,2 % (80–149), Klasse 3: 11,7 % (150–249), Klasse 4: 3,0 % (250–399); Abstand 6,0–24,0 h, Ø 15,0 h |
| bestanden | Horde 350: Start außer Sicht, Fortbewegung, Verluste | 350 erzeugt, Start 697 m entfernt, Route 1924 m, nach 60 s 65 m weiter, Verluste 40, verbleibend 310 |
| bestanden | Mittlere Dichte steigt von Wildnis bis Innenstadt | Wild: Ø 13 (135 Kacheln), Village: Ø 28 (1 Kacheln), Town: Ø 54 (2 Kacheln), CityResidential: Ø 140 (6 Kacheln) |
| bestanden | Gemessene Dichte je 250 × 250 m im Zielbereich (±20 %) | Wildnis 12, Dorf 23, Wohnviertel 142, Innenstadt 213 (Ziele 5–15, 25–50, 120–180, 200–300) |
| bestanden | Rückkehr in eine Kachel besetzt sie nicht neu | nach Erstbesetzung 1390, nach Weg 1513, nach Rückkehr 1513 |
| bestanden | Zehn automatische Generationen | 10 Dateien nach 12 Speicherungen |
| bestanden | Abgebrochener Schreibvorgang hinterlässt lesbaren Stand | geladen auto_000012.json, Spielminute 111 |
| bestanden | Beschädigte Kopie: Rückgriff auf älteren Stand, Kopie bleibt erhalten | geladen Spielminute 110, defekt: auto_000012.json: ' ' is an invalid escapable character within a JSON string. The string should be correctly escaped. Path: $.Payload | LineNumber: 0 | BytePositionInLine: 868. |
| bestanden | Platzmangel: sichtbare Warnung, letzter gültiger Stand bleibt | Schreiben verweigert, Laden weiter möglich |
| bestanden | Bildzeit-Auswertung (p99, Max, Ausreißer) | p99 7,00 ms, Max 20,0 ms, 1 Bild über Budget, Ergebnis "p99 erreicht, Ausreißer vorhanden" |
| bestanden | Zombie-Simulation 1.500 aktiv (600 im Stadtkern-Szenario), CPU je Tick | Ø 0,186 ms, p99 0,316 ms, Max 1,213 ms; nah 153, mittel 121, fern 1226, jagend 115 |
| bestanden | Bunkerstufen 1–3 (01b/01c): Anzahl, Verbindung, Erdüberdeckung, Sperre nach Sicherung, Hinweis | LORD-16: S1 19, S2 11, S3 4; A1: S1 12, S2 16, S3 4; B2: S1 13, S2 12, S3 4; C3: S1 24, S2 13, S3 4; D4: S1 15, S2 13, S3 4 · LORD-16 mit Stromsperre: 4 · gleich bei gleichem Seed: ja |
| bestanden | Statik: Sturz, Decke und Dach stürzen ohne Träger ein, Fundament hält | Teilschaden ja, Sturz hält/fällt True/True, Decke hält bei 2 Wänden True, Einsturz mit Dach True (3 Teile), Trümmer 5 |
| bestanden | Graben: Grube bis 6 m, Durchbruch öffnet Bunkerdecke | Durchbruch nach 15 Schlägen (OpenedBunker), freie Fläche 15 Schläge bis TooDeep, geänderte Punkte 2 |
| bestanden | Bunkerzombies: Weg über Türen zum Spieler, keine Wände durchlaufen, Sperre hält | erreicht 15/15 Anlagen in ≤ 40 s, Bilder außerhalb 0, hinter Sperre geblieben 4/4 |
| bestanden | Aufträge: Aushänge, Bunker- und Gebäudeziele Stufe 1–6, Belohnungswahl, Ablauf und Speicherstand | 79 Aushänge, 474 Aufträge in 5 Welten (Suche 37, Raeumen 203, Liefern 79, Bergen 120, Strom 35; Stufen 1: 111, 2: 137, 3: 66, 4: 30, 5: 105, 6: 25); Ablauf ok, Speichern ok |

**20 bestanden, 0 fehlgeschlagen** · Laufzeit 12.3 s

Hinweis: Diese Tests laufen ohne Fenster. Sie belegen Generator, Logik, Speicherstände und CPU-Zeit der Zombie-Simulation, nicht die Bildzeiten bei 1440p.
