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
| M2-01 | Häuser als zerstörbare Bauteile mit Statik (Sturz, Decke, Dach, Trümmer) | P1 | Programmierer Welt | in Prüfung | – | Test Statik, Rauchtest: Wand nach 4 Schlägen, Einsturz 61 Teile | am PC: Ruckler beim Einschlagen messen |
| M2-02 | Türen (öffnen, schließen, einschlagen, Einklemmschutz) | P1 | Programmierer Welt | in Prüfung | – | Rauchtest | Beta am PC |
| M2-03 | Bunkerstufen 1–3: Grundrisse, Erdüberdeckung, Räume, Einrichtung | P1 | Designer + Programmierer Welt | in Prüfung | – | Test über 5 Seeds (S1 12–23, S2 9–12, S3 4 je Welt) | Begehung am PC |
| M2-04 | Verborgene Zugänge: Teppichluke, Kellerregal, lose Bretter, Brunnen; Leiter | P1 | Designer | in Prüfung | M2-03 | Rauchtest: Luke öffnen, Leiter 46 → 53 m | Beta: Hinweise verständlich? |
| M2-05 | Hinweise: Teppich/Schleifspuren, Lüftungsrohr, Notizen im Nachbarort | P1 | Designer + Autor | in Prüfung | M2-03 | Test „jeder Zugang mit Hinweis“ | Lüftungsgeräusch fehlt (M1-17) |
| M2-06 | Stufe 3: Strom über Sicherung, Licht, Sicherheitstür, Sicherung vor der Sperre | P1 | Designer | in Prüfung | M2-03 | Test + Rauchtest | – |
| M2-07 | Graben (Schaufel/Spitzhacke), 6-m-Grenze, Durchbruch zur Bunkerdecke | P1 | Programmierer Welt | in Prüfung | – | Test Graben | am PC: Geländeaufbau nach Grabung |
| M2-08 | Speicherstand: Schäden, Türen, Zugänge, Strom, Grabungen | P0 | Programmierer Speichern | in Prüfung | – | Rauchtest: nach Laden identisch | – |
| M2-09 | Zombies in Bunkern (Stufe 3 „mittlere Gegnerdichte“) | P1 | Programmierer KI | in Prüfung | – | Test Bunkerzombies: 15/15 Anlagen erreicht, Sperre hält 4/4 | Beta am PC: Kampf in engen Gängen |
| M2-10 | Stollen am Hang als Zugang (Betonblock, Stahltür, Schacht) | P2 | Designer | in Prüfung | – | Rauchtest: Tür auf, Leiter runter, im Bunker | zweiter Ausgang Stufe 2 später |
| M2-11 | Echte Voxel-Bearbeitung statt Bauteil-Modell | P2 | Direktor | geplant | Entscheidung Lord | – | Bauteile reichen für M2; Voxel nur bei Bedarf |
| M2-13 | Aufträge am Aushang (Kap. 09): Suche, Räumen, Bergen, Strom; eigene Auftraggeber und Texte; Ziel mit Richtung/Entfernung; Rückkehr, Belohnungswahl, Aufgeben = Fehlschlag; gespeichert | P1 | Designer + Autor + Programmierer | in Prüfung | M2-03, M2-09 | Test Aufträge über 5 Seeds (79 Aushänge, 237 Aufträge), Rauchtest Bergung komplett + nach Laden gleich | Beta am PC: Texte verständlich? |
| M2-15 | Aufträge an vielen Gebäudearten (Hütte, Wohnhaus, Hof, Scheune, Laden, Werkstatt, Kirche, Feuerwache, Raststätte, Häuserblock) mit Schwierigkeit Stufe 1–6: Wächterzahl 3/5/8/12/18/26, Zähigkeit bis ×2, Belohnungen je Stufe; neue Art Lieferung; je Aushang 2 Anlagen + 3 Gebäude + 1 Lieferung | P1 | Designer + Programmierer | in Prüfung | M2-13 | Test über 5 Seeds: alle Stufen 1–6 vorhanden; Rauchtest Stufe 6 mit 26 Wächtern, erfüllt, nach Laden gleich | Beta am PC: Stufe 6 schaffbar? |
| M2-14 | Aufträge Teil 2: Kombination, Grabung, Händler als Auftraggeber, Zeitlimits, Gebietsrücksetzung | P2 | Designer | geplant | Händler (M4) | – | – |
| M2-12 | Übertragung M2 auf I:\LordSurvival | P0 | Hauptagent | blockiert | Übertragungsweg (Patch ca. 140 KB) | – | – |
