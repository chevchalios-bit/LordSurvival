# Aufgabenboard

Status: geplant · in Arbeit · in Prüfung · freigegeben · blockiert

| ID | Aufgabe | Prio | Verantwortlich | Status | Abhängigkeit | Nachweis | Nächster Schritt |
|---|---|---|---|---|---|---|---|
| M1-01 | Weltgenerator mit Seed, Siedlungen, Straßen | P1 | Programmierer Welt | in Prüfung | – | Tests 1–4 bestanden | Darstellungstest am PC |
| M1-02 | Gelände-Chunks mit Hintergrundaufbau, LOD, Schürzen | P1 | Programmierer Welt | in Prüfung | M1-01 | Rauchtest | Bildzeiten beim Sprint messen |
| M1-03 | Gebäude mit Tür, Fenstern, Dach, Kletterhilfen | P1 | Programmierer Welt + Grafiker | in Prüfung | M1-01 | Rauchtest | Route Straße → Holzstapel → Anbau → Dach am PC testen |
| M1-04 | Spielfigur: Sprint, Ducken, Kantengriff, Überwinden, Rutschen, Abrollen, Fallschaden | P1 | Programmierer Spieler | in Prüfung | – | Rauchtest | Bedienung am PC (Beta) |
| M1-05 | Versorgung, Zustände, Schnellleiste, Rucksack beim Tod | P1 | Designer + Programmierer | in Prüfung | – | Code-Review QS | Beta: Tod, Wiedereinstieg, Laden |
| M1-06 | Ortszombies nach Dichte (10a) | P1 | Designer + Programmierer KI | in Prüfung | M1-01 | Dichte im Zielbereich | – |
| M1-07 | Wanderhorden (10b) | P1 | Designer + Programmierer KI | in Prüfung | M1-06 | 10.000 Ereignisse | Horde am PC beobachten (F6) |
| M1-08 | Zombie-Darstellung gebündelt (10e) | P1 | Performance | in Prüfung | M1-06 | Pflichttest 5.12. 21:22: p99 5,30 ms, Ø 257 FPS, 1-%-Low 134, 0 s unter 120 (vorläufig: 7DtD lief parallel) | Wiederholung ohne Fremdlast; 17 Ausreißer (max 56 ms) klären |
| M1-09 | Tag/Nacht, Wetter, Nebel, Nässe | P1 | Grafiker | in Prüfung | – | – | Vergleichsbilder (04b) |
| M1-10 | Autosave 5 min, 10 Generationen, Prüfsummen | P0 | Programmierer Speichern | in Prüfung | – | 4 Tests bestanden | Abbruch am PC testen |
| M1-11 | Leistungsanzeige und Messlauf (10d) | P1 | Performance | in Prüfung | – | Ursachen-Zuordnung, Messstart nach Geländeaufbau, Bildspalten im CSV | 6 Szenen am Referenz-PC messen |
| M1-12 | Sicherung alle 15 min, UEBERGABE.md | P0 | Hauptagent | blockiert | Lord führt tools\sicherung_einrichten.ps1 aus | Skript vorhanden | einmalig einrichten |
| M1-13 | Zombies betreten Häuser durch Türen | P2 | Programmierer KI | geplant | M2 Voxel | – | Wandsegmente statt Grundfläche |
| M1-14 | Ferne Zombies vereinfacht ab 650 m darstellen | P2 | Performance + Grafiker | geplant | – | – | Impostor |
| M1-15 | Gelände-Chunks zusammenfassen, HeightMapShape | P1 | Performance | geplant | Messung M1-11 | – | nach Messung entscheiden |
| M1-16 | Echte Zombie-Modelle und Animation | P1 | Grafiker | geplant | – | – | Stilproben nach 04c |
| M1-17 | Klänge (Schritte, Horde, Wetter) | P2 | Sound Artist | geplant | – | – | Klangliste |
