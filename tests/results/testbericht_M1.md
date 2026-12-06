# Testbericht M2-0.8.1

Datum: 2026-12-06 00:23 · Rechner: 13th Gen Intel(R) Core(TM) i5-13600KF · 20 Threads · Modus: ohne Grafik

| Ergebnis | Prüfung | Messwert |
|---|---|---|
| bestanden | Gleicher Seed ergibt gleiche Welt | Höhen-Hash FB3E9BC0563A013E, 42 Orte, Erzeugung 220 ms |
| bestanden | Anderer Seed ergibt andere Welt | E4D279ADAC13E0A8 |
| bestanden | Straßenhöhe stetig über Chunkgrenzen | größter Sprung je 0,5 m: 0,24 m |
| bestanden | Siedlungsverteilung 01a über 5 Seeds | LORD-16: Stadt 1, Dörfer 6 (15/20/19/21/16/21 Gebäude), Weiler 10 (6/6/2/4/3/4/3/3/2/3), Einzellagen 23; A1: Stadt 1, Dörfer 6 (15/26/20/16/12/16 Gebäude), Weiler 7 (6/4/3/2/3/4/6), Einzellagen 23; B2: Stadt 1, Dörfer 4 (20/16/16/21 Gebäude), Weiler 7 (3/6/3/3/3/6/6), Einzellagen 23; C3: Stadt 1, Dörfer 4 (15/19/11/13 Gebäude), Weiler 6 (6/3/3/5/3/5), Einzellagen 22; D4: Stadt 1, Dörfer 7 (13/23/16/20/14/21/23 Gebäude), Weiler 8 (4/3/6/3/6/3/6/2), Einzellagen 19 |
| bestanden | 10.000 Hordenereignisse: Klassen und Größen | Klasse 1: 55,1 % (40–79), Klasse 2: 30,2 % (80–149), Klasse 3: 11,7 % (150–249), Klasse 4: 3,0 % (250–399); Abstand 6,0–24,0 h, Ø 15,0 h |
| bestanden | Horde 350: Start außer Sicht, Fortbewegung, Verluste | 350 erzeugt, Start 903 m entfernt, Route 2312 m, nach 60 s 69 m weiter, Verluste 40, verbleibend 310 |
| bestanden | Mittlere Dichte steigt von Wildnis bis Innenstadt | Wild: Ø 12 (132 Kacheln), Village: Ø 29 (1 Kacheln), Town: Ø 55 (3 Kacheln), CityResidential: Ø 131 (7 Kacheln), CityCore: Ø 195 (1 Kacheln) |
| bestanden | Gemessene Dichte je 250 × 250 m im Zielbereich (±20 %) | Wildnis 12, Dorf 30, Wohnviertel 145, Innenstadt 229 (Ziele 5–15, 25–50, 120–180, 200–300) |
| bestanden | Rückkehr in eine Kachel besetzt sie nicht neu | nach Erstbesetzung 1512, nach Weg 1624, nach Rückkehr 1624 |
| bestanden | Zehn automatische Generationen | 10 Dateien nach 12 Speicherungen |
| bestanden | Abgebrochener Schreibvorgang hinterlässt lesbaren Stand | geladen auto_000012.json, Spielminute 111 |
| bestanden | Beschädigte Kopie: Rückgriff auf älteren Stand, Kopie bleibt erhalten | geladen Spielminute 110, defekt: auto_000012.json: Prüfsumme stimmt nicht |
| bestanden | Platzmangel: sichtbare Warnung, letzter gültiger Stand bleibt | Schreiben verweigert, Laden weiter möglich |
| bestanden | Bildzeit-Auswertung (p99, Max, Ausreißer) | p99 7,00 ms, Max 20,0 ms, 1 Bild über Budget, Ergebnis "p99 erreicht, Ausreißer vorhanden" |
| bestanden | Zombie-Simulation 1.500 aktiv (600 im Stadtkern-Szenario), CPU je Tick | Ø 0,301 ms, p99 1,410 ms, Max 1,799 ms; nah 149, mittel 114, fern 1237, jagend 113 |
| bestanden | Bunkerstufen 1–3 (01b/01c): Anzahl, Verbindung, Erdüberdeckung, Sperre nach Sicherung, Hinweis | LORD-16: S1 17, S2 12, S3 4; A1: S1 22, S2 12, S3 4; B2: S1 13, S2 11, S3 4; C3: S1 19, S2 13, S3 4; D4: S1 24, S2 14, S3 4 · LORD-16 mit Stromsperre: 12 · gleich bei gleichem Seed: ja |
| bestanden | Bunkerstufen 4–5 (01c): Ebenen, Sektoren, Schächte, Geheimräume; Hauskeller | LORD-16: S4 2×2 Teile, S5 1×4 Teile; A1: S4 2×2 Teile, S5 1×4 Teile; B2: S4 2×2 Teile, S5 1×4 Teile; C3: S4 2×2 Teile, S5 1×4 Teile; D4: S4 2×2 Teile, S5 1×4 Teile; Hauskeller 103 in 2 Welten · Geheimräume 16, Labore/Archive 115, gleich bei gleichem Seed: ja |
| bestanden | Statik: Sturz, Decke und Dach stürzen ohne Träger ein, Fundament hält | Teilschaden ja, Sturz hält/fällt True/True, Decke hält bei 2 Wänden True, Einsturz mit Dach True (3 Teile), Trümmer 5 |
| bestanden | Graben: Grube bis 6 m, Durchbruch öffnet Bunkerdecke | Durchbruch nach 8 Schlägen (OpenedBunker), freie Fläche 15 Schläge bis TooDeep, geänderte Punkte 2 |
| bestanden | Bunkerzombies: Weg über Türen zum Spieler, keine Wände durchlaufen, Sperre hält | erreicht 24/24 Anlagen in ≤ 40 s, Bilder außerhalb 0, hinter Sperre geblieben 12/12 |
| bestanden | Aufträge: Aushänge, 8 Auftragsarten Stufe 1–6, Eil- und Kombiaufträge, Belohnungswahl, Ablauf und Speicherstand | 79 Aushänge, 632 Aufträge in 5 Welten (Suche 40, Raeumen 202, Liefern 79, Erkunden 43, Verteidigen 50, Bergen 141, Strom 30, Reparieren 47; Stufen 1: 134, 2: 191, 3: 110, 4: 49, 5: 79, 6: 69); Eilaufträge 54, Kombi 18; Ablauf ok, Speichern ok |
| bestanden | Zombies betreten Häuser: Fenster, Tür einschlagen, wieder hinaus; nie in Wänden; Gebäudeschläfer | 270 Häuser, 2186 Öffnungen, Öffnungen gültig True; Fenster: drinnen nach 5,4 s, Angriff True; Tür: 15 Schläge, gebrochen nach 19,2 s, drinnen True; hinaus und Angriff True; Bilder in Wänden 0; Schläfer ruhen True, wachen auf True, in Häusern einer Kleinstadt 19; Innenwände 173 in 98 Häusern, Weg durch 3 Räume True; Möbel 800 (gültig True), Behälter 340 |

**22 bestanden, 0 fehlgeschlagen** · Laufzeit 14,0 s

Hinweis: Diese Tests laufen ohne Fenster. Sie belegen Generator, Logik, Speicherstände und CPU-Zeit der Zombie-Simulation, nicht die Bildzeiten bei 1440p.
