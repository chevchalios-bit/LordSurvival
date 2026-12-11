# Roadmap LordSurvival

**Stand:** 10.12.2026, 09:15 Uhr · Musterhaus von Lord abgenommen und auf main (#88, #63), Grundgerüst-Abnahme am PC ab 10.12. · main mit Makarov (#8, #36), Hordennacht-KI (#34, #40, #46), Herstellen nach UL (#44), Haltbarkeit (#37), Türen (#33)  
**Pflege:** Roadmap-Verantwortlicher (Thread „Roadmap für LordSurvival erstellen“). Seite und diese Datei entstehen aus derselben Datei (Projektdateien `roadmap/roadmap_daten.json`, Skript `bauen.py`). Nicht von Hand auseinanderlaufen lassen: Änderungswünsche an den Roadmap-Thread oder den Koordinator.

## Ziel

Zuerst nur das Grundgerüst, die spielbare Grundschleife (Lord 7.12.): Welt mit einfachen Häusern zum Plündern, Spieler mit Laufen, Nahkampf, einer Schusswaffe, Inventar und Gürtel, Zombies mit Hordennacht, Beute, Craften und Blockbau, Hunger, Durst, Tod und Neustart, Speichern und flüssige Leistung. Bis das steht, pausieren Endgrafik, Gore-Feinschliff, Zerstörungsoptik, Sound, weitere Gebäudearten, Waffenvielfalt und die QS-Bildrunden. Danach gilt Lords Reihenfolge: Welt und POIs, Zombies und Spieler, Herstellen und Überleben.

Die Kennungen R1–R25 gelten nur hier; die Aufgaben dahinter stehen mit Board-Nummern in `docs/BOARD.md`. Sicherheit: **sicher** = läuft schon und hängt an nichts Offenem, **wahrscheinlich** = hängt an QS-Runden oder einem anderen Thread, **wackelig** = hängt an mehreren Unbekannten (Assets, PC-Messung, Vorgänger).

## Zeitplan nach Gewerk

| Prio | Gewerk | Abschnitt | Von | Bis | Sicherheit |
|---|---|---|---|---|---|
| – | Grundgerüst | G1 Welt, Häuser plündern | 7.12. | 9.12. | sicher |
| – | Grundgerüst | G2 Spieler + eine Schusswaffe | 8.12. | 12.12. | wahrscheinlich |
| – | Grundgerüst | G3 Zombies, Hordennacht | 8.12. | 11.12. | wahrscheinlich |
| – | Grundgerüst | G4 Beute, Craften, Blockbau | 7.12. | 9.12. | sicher |
| – | Grundgerüst | G5 Überleben, Tod, Neustart prüfen | 8.12. | 11.12. | wahrscheinlich |
| – | Grundgerüst | G6 Speichern, Leistung, PC-Abnahme | 9.12. | 14.12. | wahrscheinlich |
| – | Grundgerüst | G7 Tutorial, Hauptmenü | 15.12. | 19.12. | wahrscheinlich |
| – | Stand & PC | R1 0.42 Fehler, nötige PRs | 7.12. | 11.12. | sicher |
| – | Stand & PC | R2b Weihnachtsstand messen | 21.12. | 23.12. | wahrscheinlich |
| – | Stand & PC | R2c Abnahme vor M3 | 22.2.2027 | 28.2.2027 | wahrscheinlich |
| 1 | POIs aus Blöcken | R30 V-Umbau: alles aus Blöcken | 15.12. | 31.12. | wahrscheinlich |
| 1 | POIs aus Blöcken | R8 Hütte, Wohnhaus, Tankstelle | 14.12. | 19.12. | sicher |
| 1 | POIs aus Blöcken | R9 Hof, Scheune, Schuppen | 19.12. | 28.12. | wahrscheinlich |
| 1 | POIs aus Blöcken | R10 Laden, Supermarkt, Werkstatt | 24.12. | 6.1.2027 | wahrscheinlich |
| 1 | POIs aus Blöcken | R11 Feuerwache, Kirche, Schule, Büro | 4.1.2027 | 17.1.2027 | wahrscheinlich |
| 1 | POIs aus Blöcken | R12 Stadt + Biom-POIs | 18.1.2027 | 7.2.2027 | wackelig |
| 1 | Welt | R13 W3 Dörfer | 21.12. | 30.12. | wahrscheinlich |
| 1 | Welt | R13b W3 Städte, Stadtbild | 18.1.2027 | 7.2.2027 | wahrscheinlich |
| 1 | Welt | R14 W5 Stürme | 4.1.2027 | 17.1.2027 | wahrscheinlich |
| 1 | Welt | R15 W6 Beute je Biom | 18.1.2027 | 31.1.2027 | wahrscheinlich |
| 1 | Welt | R16 W7 Untertage | 25.1.2027 | 21.2.2027 | wackelig |
| 1 | Look der Welt | R3 Boden + Licht | 14.12. | 20.12. | sicher |
| 1 | Look der Welt | R4 Himmel, Wetter, Nebel | 19.12. | 27.12. | wahrscheinlich |
| 1 | Look der Welt | R5 Echte Buchen | 21.12. | 29.12. | wackelig |
| 1 | Look der Welt | R6 Farbe | 25.12. | 30.12. | wahrscheinlich |
| 1 | Look der Welt | R7 Wasser | 4.1.2027 | 17.1.2027 | wahrscheinlich |
| 1 | Look der Welt | R31 Haut, Haare (MetaHuman) | 11.1.2027 | 31.1.2027 | wahrscheinlich |
| 2 | Zombies | R20 Tote als Ragdoll | 17.12. | 30.12. | wahrscheinlich |
| 2 | Zombies | R21a Trefferreaktion (fertig) | 14.12. | 16.12. | sicher |
| 2 | Zombies | R21 Physik-Ragdoll für nahe (PHYS-01) | 11.1.2027 | 7.2.2027 | wackelig |
| 2 | Zombies | R28 Zombie-Arten je Ort, Gore, KI | 18.1.2027 | 7.2.2027 | wahrscheinlich |
| 2 | Spieler | R17 Nahkampf W1–W3 | 14.12. | 27.12. | wahrscheinlich |
| 2 | Spieler | R26 Spielerkörper sichtbar (A3) | 21.12. | 30.12. | wackelig |
| 2 | Spieler | R26b Bewegung, Sitzen, Parkour-Abnahme | 11.1.2027 | 31.1.2027 | wahrscheinlich |
| 2 | Animation | A1 Schwünge, Makarov | 14.12. | 21.12. | sicher |
| 2 | Animation | A4 Zombie-Skelett | 21.12. | 30.12. | wahrscheinlich |
| 2 | Animation | A3 Spielerkörper | 21.12. | 30.12. | wahrscheinlich |
| 2 | Animation | A6 Tiere | 8.3.2027 | 28.3.2027 | wackelig |
| 3 | Herstellen, Überleben | R27 Überleben: Wasser, Nahrung, Kälte | 1.2.2027 | 21.2.2027 | wahrscheinlich |
| 3 | Herstellen, Überleben | R27b Herstellen, Bauen, Balance | 8.2.2027 | 7.3.2027 | wahrscheinlich |
| 4 | Schusswaffen | R18 Schusswaffen W4–W6 | 22.2.2027 | 28.3.2027 | wackelig |
| 4 | Schusswaffen | R19 Anbauteile, Lords Mods | 22.3.2027 | 18.4.2027 | wackelig |
| 4 | Fallen, Geschütze | R29 Strom, animierte Fallen | 8.3.2027 | 28.3.2027 | wackelig |
| 4 | Fallen, Geschütze | R29b Feuernde Geschütze | 29.3.2027 | 25.4.2027 | wackelig |
| 4 | Fallen, Geschütze | R29c Hordennacht messen | 26.4.2027 | 2.5.2027 | wackelig |
| 4 | Fahrzeuge M3 | R22 Fahrphysik, Pkw, Lkw | 8.3.2027 | 28.3.2027 | wackelig |
| 4 | Fahrzeuge M3 | R22b Module, Teile, Schaden | 29.3.2027 | 25.4.2027 | wackelig |
| 4 | Fahrzeuge M3 | R22c Cockpit, Schlamm | 19.4.2027 | 7.5.2027 | wackelig |
| – | Sound | R23 pausiert bis Grundgerüst | 14.12. | 30.12. | sicher |
| – | Sound | R23b Zombies, Spieler, Waffen, Fahrzeuge | 11.1.2027 | 7.4.2027 | wahrscheinlich |
| – | Sound | R23c Schritte (zuletzt) | 26.4.2027 | 7.5.2027 | wackelig |
| – | Leistung, Optionen | R24 143 FPS halten (laufend) | 7.12. | 30.4.2027 | sicher |
| – | Leistung, Optionen | R25 FSR + DLSS-Prüfung | 11.1.2027 | 24.1.2027 | wahrscheinlich |
| – | Leistung, Optionen | R25b DLSS, Frame Gen | 15.3.2027 | 11.4.2027 | wackelig |

## Meilensteine nach Lords Prioritäten

Lord 7.12.: 1. Welt und POIs, 2. Zombies und Spieler, 3. Herstellen und Überleben. Schusswaffen und Fahrzeuge danach.

## Zuerst: Grundgerüst (spielbare Grundschleife)

### G1 Welt mit einfachen Häusern zum Plündern (7.–14.12., sicher)

Generator mit Orten, Straßen und Häusern mit Innenräumen, Kisten und Beute als Daten (auf main).

- Hängt ab von: 0.42 und die nötigen PRs (#8 Waffe in der Hand, #31 Blutmond).
- Zuständig: Beta-Tester
- Fertig, wenn: Ober-QS-Endfreigabe je PR + Lords Begehung: Lord spielt die Grundschleife am PC durch (plündern, kämpfen, bauen, überleben, Hordennacht, speichern, laden).
- Stand: Steht auf main: Orte, Straßen, Häuser mit Räumen, Kisten, Beute nach Undead Legacy (#36). Fehlt nur der Durchlauf beim Beta-Test. Häuser aus Blöcken (#18/#32) und weitere Läden (#48) gehören zur Zeit danach.

### G2 Spieler: Laufen, Nahkampf, eine Schusswaffe, Inventar, Gürtel (7.–14.12., wahrscheinlich)

Laufen, Ducken, Klettern, Nahkampf, Rucksack und Gürtel mit 10 Plätzen stehen.

- Hängt ab von: 0.42 und die nötigen PRs (#8 Waffe in der Hand, #31 Blutmond).
- Zuständig: Waffen-Designer und Spiel-Thread (LP-12), Beta-Tester
- Fertig, wenn: Ober-QS-Endfreigabe je PR + Lords Begehung: Lord spielt die Grundschleife am PC durch (plündern, kämpfen, bauen, überleben, Hordennacht, speichern, laden).
- Stand: Fast. Steht: Laufen, Ducken (1,3 m/s), Klettern, Nahkampf, Makarov mit Munition und Magazin im Spielstand (#8, #36), Inventar, Gürtel 1–0 nur wählen (B41-6). Fehlt: LP-12, seit PR #8 belegt jedes Bild 36,7 KB statt 0,6 KB (Ruckler); bis dahin keine Freigabe mit Waffen-Code (PR #45). Leiter am Brettzugang (B41-1) braucht noch den Beta-Test. Liste G/M bleibt Pflicht.

### G3 Zombies jagen, greifen an, sterben; Hordennacht (7.–14.12., wahrscheinlich)

Jagd, Angriff, Häuser betreten, Trefferreaktion (PR #25), Tod mit Liegeposen, Blutmond mit Belagerung.

- Hängt ab von: 0.42 und die nötigen PRs (#8 Waffe in der Hand, #31 Blutmond).
- Zuständig: Spiel-Thread und Leistungsprüfer (LP-14), Sound-Designer, Beta-Tester
- Fertig, wenn: Ober-QS-Endfreigabe je PR + Lords Begehung: Lord spielt die Grundschleife am PC durch (plündern, kämpfen, bauen, überleben, Hordennacht, speichern, laden).
- Stand: Fast. Steht: Jagd, Angriff, Häuser betreten, Trefferreaktion (#25), Hordennacht mit eigener KI und abgeschalteten Ortszombies (#34, #40), Spitzen bei 600 Jägern geglättet (#46). Fehlt: LP-14, die KI im Pulk liegt bei p99 2,15 ms statt höchstens 1,75 ms (PR #49 offen). Liegeposen (B41-2) im Beta-Test ansehen. Einfache Klänge für Zombie, Treffer, Schuss und Tür (Lord 8.12.).

### G4 Beute, einfaches Craften, Blockbau (7.–14.12., sicher)

38 Rezepte an 6 Stationen, Blockkatalog mit Formen, Bauen mit Statik, Beute nach Gebäudeart.

- Hängt ab von: 0.42 und die nötigen PRs (#8 Waffe in der Hand, #31 Blutmond).
- Zuständig: Beta-Tester
- Fertig, wenn: Ober-QS-Endfreigabe je PR + Lords Begehung: Lord spielt die Grundschleife am PC durch (plündern, kämpfen, bauen, überleben, Hordennacht, speichern, laden).
- Stand: Steht auf main: Beute nach UL (#36), Herstellen vereinfacht nach UL (#44), Haltbarkeit und Blockschaden nach dem Vorbild (#37), Türen und Tore aus Blöcken (#33), Werkbänke auf zwei Feldern (B41-7). Fehlt: nichts Pflicht. Die volle Herstellkette (M4-13 bis M4-16) kommt nach dem Grundgerüst.

### G5 Hunger, Durst, Gesundheit, Tod und Neustart (7.–14.12., wahrscheinlich)

Versorgung, Infektion, Todesbildschirm mit Wiedereinstieg am Schlafsack, Rucksack beim Tod.

- Hängt ab von: 0.42 und die nötigen PRs (#8 Waffe in der Hand, #31 Blutmond).
- Zuständig: Beta-Tester, Code-QS, Game Designer
- Fertig, wenn: Ober-QS-Endfreigabe je PR + Lords Begehung: Lord spielt die Grundschleife am PC durch (plündern, kämpfen, bauen, überleben, Hordennacht, speichern, laden).
- Stand: Code steht seit M1/M2 mit Tests (Versorgung, Infektion, Todesbildschirm, Wiedereinstieg am Schlafsack). Zuletzt kaum geprüft, deshalb fehlt eine gezielte Prüfung: verhungern, verdursten, sterben, neu starten, laden (Lord 8.12., Punkt 5).

### G6 Speichern, Laden, flüssige Leistung (7.–14.12., wahrscheinlich)

Autosave mit 10 Generationen, Spielstand-Treue im Rauchtest, PC-Messung L1 bestanden (p99 5,55 ms).

- Hängt ab von: 0.42 und die nötigen PRs (#8 Waffe in der Hand, #31 Blutmond).
- Zuständig: Spiel-Thread, Leistungsprüfer, Lord (später)
- Fertig, wenn: Ober-QS-Endfreigabe je PR + Lords Begehung: Lord spielt die Grundschleife am PC durch (plündern, kämpfen, bauen, überleben, Hordennacht, speichern, laden). Pflicht Hordennacht (Lord 7.12.): Messstrecke L8 mit 144 echten FPS bei mindestens 100 Zombies, p99 ≤ 6,94 ms.
- Stand: Fast. Steht: Autosave mit 10 Generationen, Abbruch mitten im Schreiben geprüft (SaveAbortTest), L1 bestanden, L8-Ersatz mit 150 Jägern erreicht (p99 4,35 ms). Fehlt: LP-12 und LP-14 (siehe G2/G3), das echte Minimum (Maximum 19,7 ms statt höchstens 6,94 ms) und die volle L8-Szene. Lords eigener Test am PC wartet (Lord 8.12.).

### G7 Direkt danach: Tutorial-Start und Hauptmenü (ca. 15.–19.12., wahrscheinlich)

Vorgemerkt von Lord am 8.12.: ein kurzer Tutorial-Start mit Hinweisen für die ersten Minuten und ein Hauptmenü mit Spielständen, Optionen und Weltauswahl im Stil von Undead Legacy. Das Hauptmenü baut auf V6 auf (Grundform mit Hintergrundbild steht).

- Hängt ab von: Grundgerüst G1–G6 abgenommen.
- Zuständig: UI-Designer, Game Designer, Spiel-Thread
- Fertig, wenn: Ober-QS-Endfreigabe; ein neuer Spieler kommt ohne Erklärung durch die ersten Minuten.
- Stand: Vorgemerkt, startet erst nach dem Grundgerüst.

## Grundlage: stabiler Stand

### R1 Stand 0.42 stabil, PR-Stau abbauen (7.–11.12., sicher)

Nur noch, was das Grundgerüst braucht: Fehler B41-1 bis B41-5, PR #8 (Waffe in der Hand), PR #31 (Blutmond). Andere PRs warten bis nach dem Grundgerüst.

- Hängt ab von: Ober-QS-Endfreigabe je PR; der Spiel-Thread mischt nacheinander ein.
- Zuständig: Spiel-Thread, alle QS
- Fertig, wenn: main = 0.42 mit allen freigegebenen PRs, Tests grün.
- Stand: Für das Grundgerüst ist alles Nötige auf main. Offen: #45 (LP-12), #49 (LP-14).

## Priorität 1: Welt und POIs

### R3 Look 1: Boden und Licht (7.–13.12., sicher)

TA-Fahrplan T3/T4: Bodenscans mit Biomgrenzen (Nadelstreu, rissige Erde und Waldmoos fehlen noch), Licht v2 mit Mindesthelligkeit 35 %, GI ohne SDFGI (am PC zu teuer: +3,5–5 ms CPU), AgX.

- Hängt ab von: Asset-Thread liefert fehlende Megascans; PC-Messung für GPU-Kosten.
- Zuständig: Technical Artist
- Fertig, wenn: Bild-QS und Ober-QS frei, GPU-Budget je Bereich eingehalten.
- Stand: Pausiert bis das Grundgerüst steht, Zeiten um eine Woche verschoben.

### R4 Look 2: Himmel, Wetter, Nebel (12.–20.12., wahrscheinlich)

T5 mit Welt W4: Großwetterlage je Biom, Wolken und Niederschlag nach Biom, Nebel in Senken, Nässe und Pfützen im Shader. Klang dazu ist fertig (Wetter v2).

- Hängt ab von: R3; Welt-Designer liefert Wetter je Biom (W4).
- Zuständig: Technical Artist, Welt-Designer
- Fertig, wenn: Vergleichsbilder je Wetterlage frei, Messung am PC.
- Stand: Pausiert bis das Grundgerüst steht, Zeiten um eine Woche verschoben.

### R5 Look 3: echte Buchen und Wald (14.–22.12., wackelig)

T6: Buchen als echte Modelle (Buchenwald-Referenz aus Master 04c), Laubbäume 8–25 m, Fichten 12–35 m, LOD und Impostors, Wind, Waldboden.

- Hängt ab von: Asset-Thread findet passende Gratis-Buchenmodelle; Maßstab-Wächter; LOD aus PERF-02.
- Zuständig: Technical Artist, Asset-Thread
- Fertig, wenn: Waldbilder frei, Vegetation ≤ 1,2 ms GPU.
- Stand: Pausiert bis das Grundgerüst steht, Zeiten um eine Woche verschoben.

### R6 Look 4: Farbe und Nachbearbeitung (18.–23.12., wahrscheinlich)

Farbabstimmung auf die Referenzbilder, AgX, Belichtung und Kontrast; nach Boden, Licht, Himmel und Wald.

- Hängt ab von: R3, R4, R5.
- Zuständig: Technical Artist
- Fertig, wenn: Lord nimmt den Look am PC ab.
- Stand: Pausiert bis das Grundgerüst steht, Zeiten um eine Woche verschoben.

### R7 Look 5: Wasser (28.12.–10.1., wahrscheinlich)

T7: bewegtes Wasser mit Wellen und Kaustik, Strömung aus den Flüssen, Reaktion auf Spieler und Zombies, Spritzer (VFX).

Lord 10.12. (Wasser-Meilenstein Januar): Regen läuft sichtbar von Dächern und Dachrinnen ab; Regentonne unter dem Fallrohr sammelt Wasser, abgekocht wird es Trinkwasser. Keine echte Fluidsimulation.

- Hängt ab von: Flussdaten aus Welt W1/W2 (vorhanden), VFX für Spritzer.
- Zuständig: Technical Artist, VFX
- Fertig, wenn: Bilder frei, Messung am PC.
- Stand: Pausiert bis das Grundgerüst steht, Zeiten um eine Woche verschoben.

### R30 V-Umbau nach Grundgerüst: alles aus Blöcken wie in 7 Days (ca. 15.–31.12., wahrscheinlich)

Lords Regel 9.12. (Ober-QS): Alles wird technisch wie in 7 Days gebaut. Noch nicht aus Blöcken sind: Kirche (POI-Designer), Läden und Werkstätten (POI-Bauer 2), Großbauten (POI-Bauer 3), CityBlock (Stadtplaner + POI), Händlerstand (POI), Automat und Aushang (Block-Designer), Auftragsgut- und Gerätekästen (Asset/Block). Brücken und Wasser meldet der Welt-Designer nach. Liste in docs/QS_PRUEFBERICHT.md (9.12. 09:30), Board V-UMBAU.

- Hängt ab von: Grundgerüst G1–G6 abgenommen.
- Zuständig: POI-Designer, POI-Bauer 2/3, Stadtplaner, Block-Designer, Asset-Thread, Welt-Designer
- Fertig, wenn: Ober-QS-Endfreigabe: kein Weltobjekt mehr als fertiges Modell, wo das Vorbild Blöcke nutzt.
- Stand: Geplant, startet nach dem Grundgerüst.

### R8 POIs 1: Hütte, Wohnhaus, Tankstelle (7.–12.12., sicher)

Runde 3 nach Lords Vorgabe vom 7.12.: keine Schuhkartons, sondern gegliederte Grundrisse, Anbauten, Veranda, Dachüberstände, Gauben, Schornstein, Fenster mit Rahmen und Glas. Jeweils intakt (fluchtartig verlassen), zerstört und völlig zerstört.

- Hängt ab von: Blockformen (fertig), Dachziegel M2-27g, Maßstab-Wächter.
- Zuständig: POI-Designer
- Fertig, wenn: Bau-/Welt-QS, Bild-QS und Ober-QS frei, PR #18 gemergt.
- Stand: Pausiert bis das Grundgerüst steht, Zeiten um eine Woche verschoben.

### R9 POIs 2: Wohnhaus groß, Bauernhof, Scheune, Schuppen (12.–21.12., wahrscheinlich)

Mit Innenräumen, Möbeln, Kisten und Deko auf Tischen, Fensterbänken und Regalen (M2-30), Kamine und Sitzmöbel aus PR #12.

- Hängt ab von: R8; Fab-Möbel nach Maßstab; Deko-Ablage (Spiel-Thread).
- Zuständig: POI-Designer
- Fertig, wenn: Alle vier Arten in drei Zuständen frei.
- Stand: Pausiert bis das Grundgerüst steht, Zeiten um eine Woche verschoben.

### R10 POIs 3: Laden, Supermarkt, Werkstatt, Raststätte (17.–30.12., wahrscheinlich)

Gewerbe-POIs mit Regalen und Beute nach Art. Vorgezogen (Lord: Welt und POIs zuerst), über Weihnachten langsamer.

- Hängt ab von: R9.
- Zuständig: POI-Designer
- Fertig, wenn: Frei in drei Zuständen.
- Stand: Pausiert bis das Grundgerüst steht, Zeiten um eine Woche verschoben.

### R11 POIs 4: Feuerwache, Kirche, Schule, Büro (28.12.–10.1., wahrscheinlich)

Öffentliche Gebäude, mehrgeschossig.

- Hängt ab von: R10.
- Zuständig: POI-Designer
- Fertig, wenn: Frei in drei Zuständen.
- Stand: Pausiert bis das Grundgerüst steht, Zeiten um eine Woche verschoben.

### R12 POIs 5 und 6: Stadt und Biom-POIs (11.–31.1., wackelig)

Hochhäuser, Geschäftszeilen, Industrie; besondere Orte je Biom (Tagebau, Brandgebiet, Hochgebirge).

- Hängt ab von: R11; Leistung in der Innenstadt (HLOD, Culling).
- Zuständig: POI-Designer, Technical Artist
- Fertig, wenn: Innenstadt läuft mit 143 FPS.
- Stand: Pausiert bis das Grundgerüst steht, Zeiten um eine Woche verschoben.

### R13 Welt W3: Orte und Stadtbild (14.–23.12. Dörfer, 11.–31.1. Städte, wahrscheinlich)

Generator ls-gen-3.0 setzt die POIs aus Blöcken statt des alten Hausgenerators (Maßstab-Befund M-03), Talbrücken, Straßenlampen, Wracks und reparierbare Fahrzeuge verteilt, Deko in der Welt. Stadtbild mit dem Stadtplaner.

- Hängt ab von: R8/R9 für Dörfer, R12 für Städte; PR #17 (ls-gen-2.6) gemergt.
- Zuständig: Welt-Designer, Stadtplaner, POI-Designer
- Fertig, wenn: 20-Seed-Prüfung ohne Brüche, Bau-/Welt-QS frei.
- Stand: Pausiert bis das Grundgerüst steht, Zeiten um eine Woche verschoben.

### R14 Welt W4 und W5: Wetter je Biom, Gefahren, Stürme (W4 mit R4, W5 28.12.–10.1., wahrscheinlich)

Wetter je Biom (Daten für den Look), danach Gefahren und Stürme ab W5.

- Hängt ab von: R4.
- Zuständig: Welt-Designer
- Fertig, wenn: Bilder und 20-Seed-Prüfung frei.
- Stand: Pausiert bis das Grundgerüst steht, Zeiten um eine Woche verschoben.

### R15 Welt W6: Beute, Zombies und Klang je Biom (11.–24.1., wahrscheinlich)

Beutetabellen, Zombie-Arten und Atmo je Biom.

- Hängt ab von: R13, R20.
- Zuständig: Welt-Designer, Sound
- Fertig, wenn: Frei durch QS.
- Stand: Pausiert bis das Grundgerüst steht, Zeiten um eine Woche verschoben.

### R16 Welt W7: Untertage (Höhlen, Minen, U-Bahn) (18.1.–14.2., wackelig)

Gemeinsame Belegungskarte, damit sich Höhlen, Minen, U-Bahn, Bunker, Keller und Stollen nie überschneiden. Moderne Minen mit Förderkorb und Grubenbahn, U-Bahn 12–25 m unter den Städten, nur aus Blöcken.

- Hängt ab von: R13 Städte (Lage der Linien), Block-Limit (fertig).
- Zuständig: Welt-Designer, POI-Designer
- Fertig, wenn: 0 Überschneidungen in 20 Seeds.
- Stand: Pausiert bis das Grundgerüst steht, Zeiten um eine Woche verschoben.

## Priorität 2: Zombies und Spieler

### R17 Nahkampf W1–W3 (7.–20.12., wahrscheinlich)

Waffe und Ego-Arme in der Hand (PR #8), Schwünge 1:1 aus den Ego-Clips, Powerschlag und Kombo, Trefferstopp, Trefferzonen (8 Zonen wie beim Gore).

- Hängt ab von: Bild-QS Runde 6; Beidhänder-Clip zu tief und Faust-Clips (Animation); VFX-Trefferzonen.
- Zuständig: Waffen-Designer, Animation
- Fertig, wenn: Lord spielt Nahkampf am PC.
- Stand: Pausiert bis das Grundgerüst steht, Zeiten um eine Woche verschoben.

### R20 Zombies 1: Tote als Ragdoll (10.–23.12., wahrscheinlich)

Natürliche Liegeposen (B41-2, M1-16d), gemeinsames Skelett LS-Mensch (A4), Tote fallen physikalisch statt Umfall-Clip, AAB-Zombie mit Gore im Spiel.

- Hängt ab von: A4 Zombie-Skelett; R17 Trefferzonen.
- Zuständig: Spiel-Thread, Animation, VFX
- Fertig, wenn: Bilder frei, Messung mit 600 Zombies.
- Stand: Pausiert bis das Grundgerüst steht, Zeiten um eine Woche verschoben.

### R21 Zombies 2: Active Ragdoll (4.–31.1., wackelig)

M1-16c/PHYS-01: wanken, stolpern oder fallen je Zone, Wucht und Waffe; 32 nahe Zombies mit echtem Skelett, die Masse bleibt VAT.

- Hängt ab von: R20, R17, PC-Messung.
- Zuständig: Spiel-Thread, Animation
- Fertig, wenn: Lord am PC, 600 Zombies bei 143 FPS.
- Stand: Stufe 1 vorgezogen und am 7.12. gemergt (PR #25): Trefferreaktion für alle Zombies ohne Physik (zurückschnellen, stolpern, fallen, aufstehen, kriechen ohne Bein), 600 Zombies bei 180 Treffern/s im Budget. Bildabnahme 10f offen. Echte Physik-Ragdolls für die 32 nächsten (PHYS-01) bleiben im Januar. Pausiert bis das Grundgerüst steht, Zeiten um eine Woche verschoben.

### R26 Spieler: sichtbarer Körper, Bewegung, Sitzen (14.–23.12., Feinschliff 4.–24.1., wackelig)

Spielerfigur v2.1 als sichtbarer Körper in der Ich-Perspektive (A3), Schatten, Sitzen auf Stühlen, Sofas und Bänken (M2-28). Januar: Parkour, Leiter, Klettern und Bewegung am PC abnehmen (M1-04, B41-1). Vorgemerkt (Lord 9.12.): eigenes Gesicht für die Spielerfigur per MetaHuman Creator oder „Mesh to MetaHuman“ aus Scan oder Fotos, nach dem Grundgerüst; Export in UE 5.8 über den Unreal-Thread, Umwandlung wie beim Händler.

- Hängt ab von: Animation A3, Maßstab-Wächter, PR #12 Sitzmöbel. Für das Gesicht: Lords Epic-Konto in UE 5.8, Scan oder Fotos.
- Zuständig: Animation, Spiel-Thread
- Fertig, wenn: Lord spielt am PC, Körper ohne Durchsicht.
- Stand: Pausiert bis das Grundgerüst steht, Zeiten um eine Woche verschoben.

### R31 Haut und Haare auf MetaHuman-Niveau (nach dem Grundgerüst, ca. Januar, wahrscheinlich)

Lord 9.12. („Unbedingt“): Hautshader auf MetaHuman-Niveau (Subsurface-Streuung, Poren-Detailnormalen, Rauheit je Gesichtszone, Augen und Zähne) und Haare über Haarkarten mit sauberer Tiefe und Transparenz, für Spielerfigur, Händler und NPCs. Massen-Zombies bleiben beim schnellen VAT-Weg.

- Hängt ab von: Grundgerüst; MetaHuman-Exporte (Händler v3, später Spielergesicht R26); Leistungsbudget Figuren.
- Zuständig: Technical Artist
- Fertig, wenn: Ober-QS-Endfreigabe, Nahansicht am PC, im GPU-Budget.

### R28 Zombies 3: Arten passend zu Gebäuden und Orten, Gore, Verhalten (11.–31.1., wahrscheinlich)

Zombie-Varianten passend zu POI-Art und Ort (Lord 8.12.): Polizisten an der Wache, Feuerwehrleute, Ärzte und Patienten im Krankenhaus, Soldaten am Militär, Bauern am Hof, Arbeiter im Steinbruch, Camper am Campingplatz. Spawn-Zuordnung je POI-Art und Ort (Gegner-KI + POI-Designer), Modelle aus echten Vorlagen (AAB, Varianten über Kleidung, Texturen und Körperteile). Dazu Kriechende, Gore je Treffer, Verhalten in Häusern und Bunkern.

- Hängt ab von: Grundgerüst; R20/R21; POI-Arten aus R9–R12; Welt W6 (Zombies je Biom); passende Kleidungs-Assets.
- Zuständig: Gegner-KI, POI-Designer, Asset-Thread, VFX
- Fertig, wenn: 600 Zombies bei 143 FPS, Bild-QS frei.
- Stand: Vorgemerkt (Lord 8.12.), Umsetzung nach dem Grundgerüst. Gegner-KI und POI-Designer sehen die Spawn-Zuordnung je POI-Art vor.

## Priorität 3: Herstellen und Überleben

### R27 Überleben: Wasser, Nahrung, Kälte (25.1.–14.2., wahrscheinlich)

Regen als Wasserquelle (Regentonne), Kochen und Nahrung, Temperatur und Kälte je Biom und Wetter, Krankheiten, Kamine als Wärmequelle (M2-29).

- Hängt ab von: Welt W4/W5 (Wetter, Temperatur), PR #12 Kamine, Game Designer (Werte).
- Zuständig: Game Designer, Spiel-Thread
- Fertig, wenn: Beta und Lord spielen einen Tag-und-Nacht-Zyklus ohne Lücke.
- Stand: Pausiert bis das Grundgerüst steht, Zeiten um eine Woche verschoben.

### R27b Herstellen, Bauen, Balance (1.–28.2., wahrscheinlich)

Rezepte und Stationen nach Kapitel 08 vervollständigen, Vanilla-Profil spielbar, Türen, Luken und Leitern im Eigenbau, Wartung, Beute und Preise ausbalanciert, Aufträge Teil 2 (M2-14) ohne Fahrzeuge.

- Hängt ab von: R12 (Beute in allen POIs), Game Designer.
- Zuständig: Game Designer, Spiel-Thread, UI
- Fertig, wenn: Fortschrittstest von Tag 1 bis Bunker Stufe 5 ohne Sackgasse.
- Stand: Erste Teile schon fertig (Game Designer, 7.12.): Beute als Daten mit Gebäudezuständen, Händlerwerte, Belohnungen, Kochen, Ducktempo. Pausiert bis das Grundgerüst steht, Zeiten um eine Woche verschoben.

## Danach

### R18 Schusswaffen W4–W6 (15.2.–21.3., wahrscheinlich)

Echte Geschosse (Flugzeit, Fall, Durchschlag), Makarov zuerst, dann Revolver, Schrotflinte, Jagdgewehr, Bogen. Mündungsfeuer und Rauch nach Wind, Schuss-, Nachlade- und Leerklickklänge.

- Hängt ab von: A1 Makarov (PR #10), R17, A3 Spielerkörper, Sound, VFX. Nach Lords Reihenfolge erst nach Herstellen und Überleben.
- Zuständig: Waffen-Designer, Animation, Sound, VFX
- Fertig, wenn: Fünf Waffen frei, Budget 0,15 ms CPU / 0,2 ms GPU.
- Stand: Pausiert bis das Grundgerüst steht, Zeiten um eine Woche verschoben.

### R19 Anbauteile und Lords 7DtD-Waffen (15.3.–11.4., wackelig)

W7/W8: Anbauteile mit echtem Zweck, Haltbarkeit, Ladehemmung, Feuermodus; Übernahme der umgewandelten Mod-Waffen (MP9, AK, MG42 …).

- Hängt ab von: R18; Waffen-Umwandlung.
- Zuständig: Waffen-Designer, Zulieferer
- Fertig, wenn: Je Waffe Bildfreigabe.
- Stand: Pausiert bis das Grundgerüst steht, Zeiten um eine Woche verschoben.

### R22 Fahrzeuge M3 (ab 1.3., bis Ende April, wackelig)

Fahrphysik mit Shift (MIT), Pkw und Lkw zuerst, dann alle Klassen modular, Teilesystem, Schaden optisch und technisch, Cockpit, Schlamm und Spurrinnen, reparierbare Fahrzeuge zwischen den Wracks (M3-07).

- Hängt ab von: Laut Master 13f erst nach spielbarer Abnahme von Welt, Gebäuden und Zombies (R2c Ende Februar); nach Lords Reihenfolge auch nach Herstellen und Überleben.
- Zuständig: Spiel-Thread, neue Rolle Fahrzeuge
- Fertig, wenn: Jede Klasse fährt, Abnahme am PC.
- Stand: Pausiert bis das Grundgerüst steht, Zeiten um eine Woche verschoben.

### R29 Fallen, Geschütze und Zerstörung in der Hordennacht (1.3.–25.4., wackelig)

Ganz nach dem Vorbild 7 Days to Die (Lord 7.12.): Strom aus Generator, Batterie und Solar mit Kabeln, Schaltern und Sensoren (Kapitel 11). Animierte Fallen (Stacheln, Klingen, Elektrozaun, Sprengfallen) und feuernde Geschütze mit Munition aus dem Lager, Mündungsfeuer und Klang. Zombies zerstören dabei Bauten Block für Block. Alles zählt beim Leistungsziel mit: 144 FPS in der Hordennacht (Pflichtstrecke L8 in docs/LEISTUNG.md: p99 ≤ 6,94 ms, keine Sekunde unter 144), mit Fallen, Geschützen, Zerstörung und Trümmern.

- Hängt ab von: Blutmond und Belagerung (vorhanden), Zerstörung je Block (M2-27d, PHYS-02), echte Geschosse aus R18, Herstellen und Bauen (R27b), VFX, Sound.
- Zuständig: Spiel-Thread, Game Designer, VFX, Sound, Technical Artist
- Fertig, wenn: Messung L8 am PC: Hordennacht mit voller Verteidigung, mindestens 100 Zombies, bei 144 FPS (p99 ≤ 6,94 ms).
- Stand: Messstrecke L8 mit Budgets für Zerstörung, Fallen und Geschütze steht schon in docs/LEISTUNG.md (7.12.). Pausiert bis das Grundgerüst steht, Zeiten um eine Woche verschoben.

## Läuft quer durch alles

### R23 Sound (laufend, Schritte zuletzt, wahrscheinlich)

Dezember: Biom-Atmo, Gewitter und Drones einhängen. Danach in Lords Reihenfolge: Zombies und Spieler, dann Waffen und Fahrzeuge. Schritte ganz zum Schluss (Lord 7.12.: erst muss alles andere laufen, vorher nichts kaufen).

- Hängt ab von: Einbau durch Spiel-Thread; Höreindruck Lord.
- Zuständig: Sound-Designer
- Fertig, wenn: Je Gruppe Ober-QS und Lords Ohr.

### R25 Grafikoptionen: FSR, DLSS, Frame Generation (Prüfung Januar, Umsetzung ab Mitte März, wackelig)

FSR 2 kommt mit Godot. DLSS (auch DLSS 5) über Streamline: zuerst den Aufwand prüfen. Dazu Reflex, VRR, HDR. Frame Generation zählt nicht zu den 143 echten FPS.

- Hängt ab von: Aufwandsprüfung; stabiler Look (R6).
- Zuständig: Technical Artist
- Fertig, wenn: Optionen im Menü, gemessen am PC.

## Reihenfolge

G1–G6 Grundgerüst → G7 Tutorial und Hauptmenü → PC-Abnahme Grundschleife → Welt und POIs → Zombies und Spieler → Herstellen und Überleben → Schusswaffen-Vielfalt, M3, Fallen und Geschütze

Verzögert sich ein Schritt auf dieser Linie, rutscht alles dahinter mit.

## Was das Tempo bestimmt

- **QS-Runden:** Jede Abgabe braucht Fach-QS, Bild-QS und Ober-QS. Bisher 2 bis 5 Runden je Abgabe, oft 1 bis 3 Stunden je Runde. Im Plan steckt deshalb rund ein Drittel Puffer.
- **Lords PC:** Spielbar heißt nur, was am Referenz-PC gespielt und gemessen wurde. Jede Messrunde braucht Lord für 1 bis 2 Stunden. Fällt eine aus, rutschen R2 und M3.
- **Einmischen nacheinander:** Der Spiel-Thread mischt PRs einzeln ein; bei 12 offenen PRs sind Konflikte (StationKind, LIZENZEN.md, GrassField) zu erwarten.
- **Bilder in der Cloud:** Ein Vorschaubild dauert 3 bis 8 Minuten (ohne GPU). Viele Bilder je Abgabe kosten Stunden.
- **Assets:** Echte Buchen, Möbel und Zombiemodelle hängen an Gratis-Funden. Kaufen nur mit Lords Okay.
- **Speicher:** Die Projektablage war am 7.12. voll (10 GB). Große Pakete gehen auf Lords PC.
- **Weihnachten:** 24.–26.12. ist kaum mit Lords Tests zu rechnen; Abnahmen dann erst ab 27.12.

## Später, ab Mai

- **Mehrspieler M7:** Server, Koop, Rechte. Nicht vor Mai.
- **Freigabe M8:** Vollständigkeitsabgleich gegen den Master, Profile, Migration.
- **Copycat-Blöcke:** Formblock übernimmt Material eines anderen Blocks (M2-27e).
- **Raytracing, Pathtracing:** Als Zusatzoption und Fotomodus, zählt nicht zu 143 FPS.
- **Größere Welten:** 8 bis 10 km Kantenlänge (M2-24).

## Regeln für alle Threads

- Wird ein Meilenstein fertig oder ist absehbar, dass er sich um mehr als zwei Tage verschiebt, bitte dem Roadmap-Thread oder dem Koordinator Bescheid geben.
- Neue große Vorhaben von Lord kommen erst in die Roadmap, wenn sie im Board stehen.
- Die Roadmap ersetzt weder Board noch Masterdokument; bei Widerspruch gilt der Master.

## Vorgemerkt (Lord 10.12.)

- Weltgrößen 6K, 8K, 10K, 12K und 16K wählbar, ohne FPS-Verlust (Welt-Designer, Leistungsprüfer).
- Obstbäume mit Früchten, mit E durchsuchbar; Bäume bleiben fällbar (Welt, Game Designer).
- Feste Regel Welt: Zufallswelt, Landschaft und Gebäude sehr stark verschieden; gleiche Gebäude nur mit Mindestabstand, viele Varianten je Gebäude (Master-Nachtrag S15).

## Vorgemerkt (Lord 11.12., Idee Nexus-Mod 14428 „Scavenger UI“, Master-Nachtrag S19)

Reihenfolge, nur Spielidee nachgebaut, nichts aus der Mod übernommen:
1. **PiP-Scopes** (Bild-in-Bild-Zielfernrohre): zuerst, wegen der Leistungsmessung. Zuständig: Spiel-Thread/Waffen, Leistungsprüfer.
2. **Rasterinventar:** Grundlage für 3 und 4. Zuständig: Spiel-Thread, UI.
3. **Gewicht und Traglast:** Rucksack, Taschen, Rüstung schalten Reihen frei; Überlast verlangsamt.
4. **Waffenteile und Zusammenbau:** nach Waffen-Umwandlung.
- Nicht eingeplant: Magazine als Gegenstände, Medkit-Rad (auf Wunsch später).
- Fertig, wenn je Teil: Test grün, QS_CHECK.md, am PC gemessen (Teil 1) bzw. Bild aus dem Spiel.
- Real Limbs (Lord 11.12.): abtrennbare Zombie-Gliedmaßen auf den Gore-Stümpfen aufbauen, später, mit VFX/Gore und Leistungsprüfer (Master-Nachtrag S20).
- Nanite-light für Wälder (Lord 11.12.): automatische Baum-LODs, GPU-Instanzen mit Compute-Culling, Occlusion Culling, Impostors für ferne Bäume; Ziel dichte Wälder bei 144 FPS (Master-Nachtrag S21). Später, mit Technical Artist, Welt, Leistungsprüfer.
- Dynamisches Blut (Lord 11.12.): dickflüssig, fließt langsam, läuft an Wänden herab, tropft, neue Lache, reagiert auf Untergrund; baut auf VfxBloodFlow und Master 10f auf (Nachtrag S22). Später, mit VFX, Technical Artist, Leistungsprüfer.
