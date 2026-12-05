# Testbericht M2-0.10.0

Datum: 2026-12-05 23:49 · Rechner: Intel(R) Xeon(R) Processor @ 2.30GHz · 4 Threads · Modus: ohne Grafik

| Ergebnis | Prüfung | Messwert |
|---|---|---|
| bestanden | Gleicher Seed ergibt gleiche Welt | Höhen-Hash A86E1A91A231246D, 42 Orte, Erzeugung 913 ms |
| bestanden | Anderer Seed ergibt andere Welt | D0FD39AE39F1AEFC |
| bestanden | Straßenhöhe stetig über Chunkgrenzen | größter Sprung je 0,5 m: 0.05 m |
| bestanden | Siedlungsverteilung 01a über 5 Seeds | LORD-16: Stadt 1, Dörfer 5 (25/21/23/17/19 Gebäude), Weiler 9 (5/2/4/2/5/4/4/3/4), Einzellagen 25; A1: Stadt 1, Dörfer 4 (15/27/14/17 Gebäude), Weiler 7 (3/5/2/4/3/3/4), Einzellagen 19; B2: Stadt 1, Dörfer 4 (13/17/16/12 Gebäude), Weiler 7 (5/4/3/4/2/4/2), Einzellagen 21; C3: Stadt 1, Dörfer 5 (19/19/18/24/13 Gebäude), Weiler 9 (2/3/5/5/5/3/5/2/3), Einzellagen 20; D4: Stadt 1, Dörfer 7 (26/18/16/19/21/13/16 Gebäude), Weiler 9 (5/4/3/3/5/2/3/4/3), Einzellagen 24 |
| bestanden | 10.000 Hordenereignisse: Klassen und Größen | Klasse 1: 55,1 % (40–79), Klasse 2: 30,2 % (80–149), Klasse 3: 11,7 % (150–249), Klasse 4: 3,0 % (250–399); Abstand 6,0–24,0 h, Ø 15,0 h |
| bestanden | Horde 350: Start außer Sicht, Fortbewegung, Verluste | 350 erzeugt, Start 1300 m entfernt, Route 1869 m, nach 60 s 75 m weiter, Verluste 40, verbleibend 310 |
| bestanden | Mittlere Dichte steigt von Wildnis bis Innenstadt | Wild: Ø 12 (135 Kacheln), Town: Ø 88 (2 Kacheln), CityResidential: Ø 151 (6 Kacheln), CityCore: Ø 238 (1 Kacheln) |
| bestanden | Gemessene Dichte je 250 × 250 m im Zielbereich (±20 %) | Wildnis 8, Dorf 27, Wohnviertel 162, Innenstadt 284 (Ziele 5–15, 25–50, 120–180, 200–300) |
| bestanden | Rückkehr in eine Kachel besetzt sie nicht neu | nach Erstbesetzung 1640, nach Weg 1776, nach Rückkehr 1776 |
| bestanden | Zehn automatische Generationen | 10 Dateien nach 12 Speicherungen |
| bestanden | Abgebrochener Schreibvorgang hinterlässt lesbaren Stand | geladen auto_000012.json, Spielminute 111 |
| bestanden | Beschädigte Kopie: Rückgriff auf älteren Stand, Kopie bleibt erhalten | geladen Spielminute 110, defekt: auto_000012.json: Prüfsumme stimmt nicht |
| bestanden | Platzmangel: sichtbare Warnung, letzter gültiger Stand bleibt | Schreiben verweigert, Laden weiter möglich |
| bestanden | Bildzeit-Auswertung (p99, Max, Ausreißer) | p99 7,00 ms, Max 20,0 ms, 1 Bild über Budget, Ergebnis "p99 erreicht, Ausreißer vorhanden" |
| bestanden | Zombie-Simulation 1.500 aktiv (600 im Stadtkern-Szenario), CPU je Tick | Ø 0,225 ms, p99 0,354 ms, Max 1,883 ms; nah 129, mittel 140, fern 1231, jagend 87 |
| bestanden | Bunkerstufen 1–3 (01b/01c): Anzahl, Verbindung, Erdüberdeckung, Sperre nach Sicherung, Hinweis | LORD-16: S1 20, S2 14, S3 4; A1: S1 15, S2 14, S3 4; B2: S1 24, S2 15, S3 4; C3: S1 19, S2 16, S3 4; D4: S1 15, S2 16, S3 4 · LORD-16 mit Stromsperre: 12 · gleich bei gleichem Seed: ja |
| bestanden | Bunkerstufen 4–5 (01c): Ebenen, Sektoren, Schächte, Geheimräume; Hauskeller | LORD-16: S4 2×2 Teile, S5 1×4 Teile; A1: S4 2×2 Teile, S5 1×4 Teile; B2: S4 2×2 Teile, S5 1×4 Teile; C3: S4 2×2 Teile, S5 1×4 Teile; D4: S4 2×2 Teile, S5 1×4 Teile; Hauskeller 113 in 2 Welten · Geheimräume 16, Labore/Archive 99, gleich bei gleichem Seed: ja |
| bestanden | Straßennetz (01a): Rangordnung, alle Orte verbunden, Steigung je Klasse, keine Brüche | LORD-16: A2.8 R0.5 B3.6 U2.0 L4.0 K4.5 O22.8 F3.9 P1.8 km, Höfe ohne Weg 0, Querneigung>Grenze 3/2189; A1: A3.0 R0.2 B2.5 U2.4 L4.0 K3.9 O24.1 F4.8 P1.3 km, Höfe ohne Weg 0, Querneigung>Grenze 1/2197; B2: A2.9 R0.4 B2.8 U0.7 L4.6 K2.9 O23.0 F3.9 P1.3 km, Höfe ohne Weg 0, Querneigung>Grenze 0/2066; C3: A2.9 R0.5 B3.1 U2.7 L4.9 K5.1 O22.0 F2.5 P1.3 km, Höfe ohne Weg 0, Querneigung>Grenze 1/2152; D4: A2.8 R0.7 B4.2 U1.2 L5.3 K4.2 O23.3 F4.9 P1.6 km, Höfe ohne Weg 0, Querneigung>Grenze 3/2324 · Umgehungen 11, Rampen 20, Brücken 15 |
| bestanden | Ortsaufbau (01a): Bezirke Zentrum/Wohnen/Industrie, Gebäude an Straßen, Türen zur Straße, keine Überlappung | Ruinenstadt Steinrode: Z33 W284 I39; Grünfurt: Z23 W64 I7; Sandfurt: Z18 W48 I12; Ruinenstadt Haldenbach: Z32 W317 I37; Rabenstal: Z21 W85 I15; Felsau: Z17 W61 I10 … (15 Städte) |
| bestanden | Statik: Sturz, Decke und Dach stürzen ohne Träger ein, Fundament hält | Teilschaden ja, Sturz hält/fällt True/True, Decke hält bei 2 Wänden True, Einsturz mit Dach True (3 Teile), Trümmer 5 |
| bestanden | Graben: Grube bis 6 m, Durchbruch öffnet Bunkerdecke | Durchbruch nach 8 Schlägen (OpenedBunker), freie Fläche 15 Schläge bis TooDeep, geänderte Punkte 2 |
| bestanden | Bunkerzombies: Weg über Türen zum Spieler, keine Wände durchlaufen, Sperre hält | erreicht 26/26 Anlagen in ≤ 40 s, Bilder außerhalb 0, hinter Sperre geblieben 12/12 |
| bestanden | Aufträge: Aushänge, 8 Auftragsarten Stufe 1–6, Eil- und Kombiaufträge, Belohnungswahl, Ablauf und Speicherstand | 78 Aushänge, 624 Aufträge in 5 Welten (Suche 37, Raeumen 198, Bergen 148, Liefern 78, Verteidigen 45, Strom 25, Erkunden 49, Reparieren 44; Stufen 1: 143, 2: 148, 3: 118, 4: 70, 5: 75, 6: 70); Eilaufträge 48, Kombi 18; Ablauf ok, Speichern ok |
| bestanden | Zombies betreten Häuser: Fenster, Tür einschlagen, wieder hinaus; nie in Wänden; Gebäudeschläfer | 657 Häuser, 4491 Öffnungen, Öffnungen gültig True; Fenster: drinnen nach 5.4 s, Angriff True; Tür: 15 Schläge, gebrochen nach 8.8 s, drinnen True; hinaus und Angriff True; Bilder in Wänden 0; Schläfer ruhen True, wachen auf True, in Häusern einer Kleinstadt 12; Innenwände 188 in 167 Häusern, Weg durch 3 Räume True; Möbel 1318 (gültig True), Behälter 833 |

**24 bestanden, 0 fehlgeschlagen** · Laufzeit 35.1 s

Hinweis: Diese Tests laufen ohne Fenster. Sie belegen Generator, Logik, Speicherstände und CPU-Zeit der Zombie-Simulation, nicht die Bildzeiten bei 1440p.
