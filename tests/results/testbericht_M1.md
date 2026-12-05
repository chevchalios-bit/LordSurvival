# Testbericht M1-0.1.0

Datum: 2026-12-05 20:24 · Rechner: Intel(R) Xeon(R) Processor @ 2.30GHz · 4 Threads · Modus: ohne Grafik

| Ergebnis | Prüfung | Messwert |
|---|---|---|
| bestanden | Gleicher Seed ergibt gleiche Welt | Höhen-Hash FBCAF08C9047939E, 39 Orte, Erzeugung 374 ms |
| bestanden | Anderer Seed ergibt andere Welt | D612E0E5CD3E5CD0 |
| bestanden | Straßenhöhe stetig über Chunkgrenzen | größter Sprung je 0,5 m: 0.27 m |
| bestanden | Siedlungsverteilung 01a über 5 Seeds | LORD-16: Stadt 1, Dörfer 5 (24/23/17/27/22 Gebäude), Weiler 8 (5/3/2/3/5/5/2/5), Einzellagen 23; A1: Stadt 1, Dörfer 6 (15/19/18/13/14/20 Gebäude), Weiler 6 (2/4/5/3/2/6), Einzellagen 22; B2: Stadt 1, Dörfer 7 (15/19/21/17/15/13/18 Gebäude), Weiler 10 (6/4/6/5/5/6/6/4/4/2), Einzellagen 19; C3: Stadt 1, Dörfer 7 (14/20/15/13/22/21/12 Gebäude), Weiler 9 (5/4/2/2/4/3/6/2/2), Einzellagen 20; D4: Stadt 1, Dörfer 6 (16/13/24/24/19/20 Gebäude), Weiler 8 (4/4/3/2/5/6/6/3), Einzellagen 19 |
| bestanden | 10.000 Hordenereignisse: Klassen und Größen | Klasse 1: 55,1 % (40–79), Klasse 2: 30,2 % (80–149), Klasse 3: 11,7 % (150–249), Klasse 4: 3,0 % (250–399); Abstand 6,0–24,0 h, Ø 15,0 h |
| bestanden | Horde 350: Start außer Sicht, Fortbewegung, Verluste | 350 erzeugt, Start 532 m entfernt, Route 1633 m, nach 60 s 74 m weiter, Verluste 40, verbleibend 310 |
| bestanden | Mittlere Dichte steigt von Wildnis bis Innenstadt | Wild: Ø 13 (137 Kacheln), Town: Ø 53 (1 Kacheln), CityResidential: Ø 142 (6 Kacheln) |
| bestanden | Gemessene Dichte je 250 × 250 m im Zielbereich (±20 %) | Wildnis 11, Dorf 45, Wohnviertel 144, Innenstadt 264 (Ziele 5–15, 25–50, 120–180, 200–300) |
| bestanden | Rückkehr in eine Kachel besetzt sie nicht neu | nach Erstbesetzung 1397, nach Weg 1450, nach Rückkehr 1450 |
| bestanden | Zehn automatische Generationen | 10 Dateien nach 12 Speicherungen |
| bestanden | Abgebrochener Schreibvorgang hinterlässt lesbaren Stand | geladen auto_000012.json, Spielminute 111 |
| bestanden | Beschädigte Kopie: Rückgriff auf älteren Stand, Kopie bleibt erhalten | geladen Spielminute 110, defekt: auto_000012.json: Prüfsumme stimmt nicht |
| bestanden | Platzmangel: sichtbare Warnung, letzter gültiger Stand bleibt | Schreiben verweigert, Laden weiter möglich |
| bestanden | Bildzeit-Auswertung (p99, Max, Ausreißer) | p99 7,00 ms, Max 20,0 ms, 1 Bild über Budget, Ergebnis "p99 erreicht, Ausreißer vorhanden" |
| bestanden | Zombie-Simulation 1.500 aktiv (600 im Stadtkern-Szenario), CPU je Tick | Ø 0,269 ms, p99 0,512 ms, Max 1,962 ms; nah 143, mittel 133, fern 1224, jagend 106 |

**15 bestanden, 0 fehlgeschlagen** · Laufzeit 4.5 s

Hinweis: Diese Tests laufen ohne Fenster. Sie belegen Generator, Logik, Speicherstände und CPU-Zeit der Zombie-Simulation, nicht die Bildzeiten bei 1440p.
