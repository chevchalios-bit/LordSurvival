# Roadmap LordSurvival

**Stand:** 15.12.2026, 19:00 Uhr · main mit Horden-Flussfeld, Strom/Fallen Schritt 1, Sound (PR 96), Endgrafik Licht und Boden; Branches: Fahrrad/Motorrad (Bildprüfung offen), Block-Katalog (261 neue Blöcke)  
**Pflege:** Roadmap-Verantwortlicher (Thread „Roadmap für LordSurvival erstellen“). Seite und diese Datei entstehen aus derselben Datei (Projektdateien `roadmap/roadmap_daten.json`, Skript `bauen.py`). Nicht von Hand auseinanderlaufen lassen: Änderungswünsche an den Roadmap-Thread oder den Koordinator.

## Ziel

Stand 15.12. 18:52, nach Lords neuer Reihenfolge: 1) Block-Bauer hat Vorrang, alle Blöcke für Tankstelle und Werkstatt auf 9 von 10 (Richtwert Do 17.12., Qualität geht vor); 2) danach Musterhaus-Test mit dem Mega-Prompt und dann die Gebäude nach der Liste des Planers (Kette Planer → Block-Bauer → Gebäude-Bauer → Prüfer → Ober-QS); 3) Fahrzeuge, Sound und Endgrafik-Extras ruhen bis März. Fahrrad und Motorrad ruhen mit offener Bildprüfung. Das Grundgerüst steht weitgehend auf main; Lords Begehung am PC fehlt noch. Weiter gilt Lords Rangfolge Welt und POIs, dann Zombies und Spieler, dann Herstellen und Überleben, Qualitätsmaßstab 9–10 von 10.

Die Kennungen R1–R32 gelten nur hier; die Aufgaben dahinter stehen mit Board-Nummern in `docs/BOARD.md`. Sicherheit: **sicher** = läuft schon und hängt an nichts Offenem, **wahrscheinlich** = hängt an QS-Runden oder einem anderen Thread, **wackelig** = hängt an mehreren Unbekannten (Assets, PC-Messung, Vorgänger).

## Zeitplan nach Gewerk

| Prio | Gewerk | Abschnitt | Von | Bis | Sicherheit |
|---|---|---|---|---|---|
| – | Grundgerüst | G1 Welt, Häuser plündern | 7.12. | 18.12. | sicher |
| – | Grundgerüst | G2 Spieler + eine Schusswaffe | 8.12. | 18.12. | wahrscheinlich |
| – | Grundgerüst | G3 Zombies, Hordennacht | 8.12. | 18.12. | wahrscheinlich |
| – | Grundgerüst | G4 Beute, Craften, Blockbau | 7.12. | 18.12. | sicher |
| – | Grundgerüst | G5 Überleben, Tod, Neustart prüfen | 8.12. | 18.12. | wahrscheinlich |
| – | Grundgerüst | G6 Speichern, Leistung, PC-Abnahme | 9.12. | 18.12. | wahrscheinlich |
| – | Grundgerüst | G7 Tutorial, Hauptmenü | 28.12. | 10.1.2027 | wackelig |
| – | Stand & PC | R1 0.42 Fehler, nötige PRs (abgehakt) | 7.12. | 15.12. | sicher |
| – | Stand & PC | R2b Weihnachtsstand messen | 16.12. | 22.12. | wahrscheinlich |
| – | Stand & PC | R2c Abnahme Welt, Gebäude, Zombies | 22.2.2027 | 28.2.2027 | wahrscheinlich |
| 1 | POIs aus Blöcken | R32a Blöcke Tankstelle + Werkstatt 9/10 (Richtwert) | 15.12. | 17.12. | wahrscheinlich |
| 1 | POIs aus Blöcken | R32 Rest Block-Katalog (Fehlliste) | 18.12. | 10.1.2027 | wahrscheinlich |
| 1 | POIs aus Blöcken | R8t Musterhaus-Test Mega-Prompt v1.3 | 18.12. | 22.12. | wahrscheinlich |
| 1 | POIs aus Blöcken | R8 Gebäude nach Planer-Liste: Tankstelle, Werkstatt, Wohnhäuser | 21.12. | 17.1.2027 | wahrscheinlich |
| 1 | POIs aus Blöcken | R30 V-Umbau: alles aus Blöcken | 28.12. | 24.1.2027 | wackelig |
| 1 | POIs aus Blöcken | R9 Hof, Scheune, Schuppen | 11.1.2027 | 31.1.2027 | wackelig |
| 1 | POIs aus Blöcken | R10 Laden, Supermarkt, Werkstätten | 18.1.2027 | 14.2.2027 | wackelig |
| 1 | POIs aus Blöcken | R11 Feuerwache, Kirche, Schule, Büro | 1.2.2027 | 28.2.2027 | wackelig |
| 1 | POIs aus Blöcken | R12 Stadt + Biom-POIs | 15.2.2027 | 14.3.2027 | wackelig |
| 1 | Welt | R13 W3 Dörfer | 4.1.2027 | 17.1.2027 | wahrscheinlich |
| 1 | Welt | R13b W3 Städte, Stadtbild | 1.2.2027 | 21.2.2027 | wackelig |
| 1 | Welt | R14 W5 Stürme | 18.1.2027 | 31.1.2027 | wahrscheinlich |
| 1 | Welt | R15 W6 Beute je Biom | 1.2.2027 | 14.2.2027 | wahrscheinlich |
| 1 | Welt | R16 W7 Untertage | 8.2.2027 | 7.3.2027 | wackelig |
| 1 | Look der Welt | R3 Boden + Licht | 7.12. | 18.12. | sicher |
| 1 | Look der Welt | R4 Himmel, Wetter, Nebel | 1.3.2027 | 14.3.2027 | wackelig |
| 1 | Look der Welt | R5 Echte Buchen | 8.3.2027 | 28.3.2027 | wackelig |
| 1 | Look der Welt | R6 Farbe | 15.3.2027 | 28.3.2027 | wackelig |
| 1 | Look der Welt | R7 Wasser | 29.3.2027 | 11.4.2027 | wackelig |
| 1 | Look der Welt | R31 Haut, Haare (MetaHuman) | 29.3.2027 | 18.4.2027 | wackelig |
| 2 | Zombies | R20 Tote als Ragdoll | 15.12. | 10.1.2027 | sicher |
| 2 | Zombies | R21a Trefferreaktion (fertig) | 14.12. | 16.12. | sicher |
| 2 | Zombies | R21 Physik-Ragdoll für nahe (PHYS-01) | 11.1.2027 | 14.2.2027 | wackelig |
| 2 | Zombies | R28 Zombie-Arten je Ort, Gore, KI | 25.1.2027 | 21.2.2027 | wahrscheinlich |
| 2 | Spieler | R17 Nahkampf W1–W3 | 15.12. | 10.1.2027 | wahrscheinlich |
| 2 | Spieler | R26 Spielerkörper sichtbar (A3) | 4.1.2027 | 24.1.2027 | wackelig |
| 2 | Spieler | R26b Bewegung, Sitzen, Parkour-Abnahme | 25.1.2027 | 14.2.2027 | wahrscheinlich |
| 2 | Animation | A1 Schwünge, Makarov | 15.12. | 30.12. | sicher |
| 2 | Animation | A4 Zombie-Skelett | 28.12. | 17.1.2027 | wahrscheinlich |
| 2 | Animation | A3 Spielerkörper | 4.1.2027 | 24.1.2027 | wahrscheinlich |
| 2 | Animation | A6 Tiere | 8.3.2027 | 28.3.2027 | wackelig |
| 3 | Herstellen, Überleben | R27 Überleben: Wasser, Nahrung, Kälte | 15.2.2027 | 7.3.2027 | wahrscheinlich |
| 3 | Herstellen, Überleben | R27b Herstellen, Bauen, Balance | 22.2.2027 | 21.3.2027 | wahrscheinlich |
| 4 | Schusswaffen | R18 Schusswaffen W4–W6 | 8.3.2027 | 11.4.2027 | wackelig |
| 4 | Schusswaffen | R19 Anbauteile, Lords Mods | 5.4.2027 | 2.5.2027 | wackelig |
| 4 | Fallen, Geschütze | R29 Strom, Fallen (Schritt 1 auf main), Rest ab März | 1.3.2027 | 11.4.2027 | wackelig |
| 4 | Fallen, Geschütze | R29b Feuernde Geschütze, Munition, Kamera | 15.3.2027 | 25.4.2027 | wackelig |
| 4 | Fallen, Geschütze | R29c Hordennacht messen (L8) | 26.4.2027 | 2.5.2027 | wackelig |
| 4 | Fahrzeuge M3 | R22a Fahrrad + Motorrad: ruht, Bildprüfung offen | 7.12. | 15.12. | wahrscheinlich |
| 4 | Fahrzeuge M3 | R22 Vierrad-Physik (SnowRunner), Quad | 1.3.2027 | 28.3.2027 | wackelig |
| 4 | Fahrzeuge M3 | R22b Geländewagen, Module, Teile, Schaden | 29.3.2027 | 25.4.2027 | wackelig |
| 4 | Fahrzeuge M3 | R22c Cockpit, Schlamm, Terrain verformt | 19.4.2027 | 7.5.2027 | wackelig |
| – | Sound | R23 Grundgerüst-Klänge gemergt (PR 96) | 7.12. | 15.12. | sicher |
| – | Sound | R23b Zombies, Spieler, Waffen, Fahrzeuge | 1.3.2027 | 7.5.2027 | wackelig |
| – | Sound | R23c Schritte (zuletzt) | 26.4.2027 | 7.5.2027 | wackelig |
| – | Leistung, Optionen | R24 143 FPS halten (laufend) | 7.12. | 30.4.2027 | sicher |
| – | Leistung, Optionen | R25 FSR 2, DLSS-Prüfung (ruht) | 1.3.2027 | 28.3.2027 | wahrscheinlich |
| – | Leistung, Optionen | R25b DLSS, Frame Gen | 15.3.2027 | 11.4.2027 | wackelig |

## Meilensteine nach Lords Prioritäten

Lord 7.12.: 1. Welt und POIs, 2. Zombies und Spieler, 3. Herstellen und Überleben. Schusswaffen und Fahrzeuge danach.

## Zuerst: Grundgerüst (spielbare Grundschleife)

### G1 Welt mit einfachen Häusern zum Plündern (7.–18.12., sicher)

Generator mit Orten, Straßen und Häusern mit Innenräumen, Kisten und Beute als Daten (auf main).

- Hängt ab von: 0.42 und die nötigen PRs (#8 Waffe in der Hand, #31 Blutmond).
- Zuständig: Beta-Tester
- Fertig, wenn: Ober-QS-Endfreigabe je PR + Lords Begehung: Lord spielt die Grundschleife am PC durch (plündern, kämpfen, bauen, überleben, Hordennacht, speichern, laden).
- Stand: Steht auf main: Orte, Straßen, Häuser mit Räumen, Kisten, Beute nach Undead Legacy (#36). Fehlt nur der Durchlauf beim Beta-Test. Häuser aus Blöcken (#18/#32) und weitere Läden (#48) gehören zur Zeit danach. [15.12.] Code steht auf main; offen ist Lords Durchlauf am PC (Begehung), geplant bis 18.12.

### G2 Spieler: Laufen, Nahkampf, eine Schusswaffe, Inventar, Gürtel (7.–18.12., wahrscheinlich)

Laufen, Ducken, Klettern, Nahkampf, Rucksack und Gürtel mit 10 Plätzen stehen.

- Hängt ab von: 0.42 und die nötigen PRs (#8 Waffe in der Hand, #31 Blutmond).
- Zuständig: Waffen-Designer und Spiel-Thread (LP-12), Beta-Tester
- Fertig, wenn: Ober-QS-Endfreigabe je PR + Lords Begehung: Lord spielt die Grundschleife am PC durch (plündern, kämpfen, bauen, überleben, Hordennacht, speichern, laden).
- Stand: Fast. Steht: Laufen, Ducken (1,3 m/s), Klettern, Nahkampf, Makarov mit Munition und Magazin im Spielstand (#8, #36), Inventar, Gürtel 1–0 nur wählen (B41-6). Fehlt: LP-12, seit PR #8 belegt jedes Bild 36,7 KB statt 0,6 KB (Ruckler); bis dahin keine Freigabe mit Waffen-Code (PR #45). Leiter am Brettzugang (B41-1) braucht noch den Beta-Test. Liste G/M bleibt Pflicht. [15.12.] Code steht auf main; offen ist Lords Durchlauf am PC (Begehung), geplant bis 18.12.

### G3 Zombies jagen, greifen an, sterben; Hordennacht (7.–18.12., wahrscheinlich)

Jagd, Angriff, Häuser betreten, Trefferreaktion (PR #25), Tod mit Liegeposen, Blutmond mit Belagerung.

- Hängt ab von: 0.42 und die nötigen PRs (#8 Waffe in der Hand, #31 Blutmond).
- Zuständig: Spiel-Thread und Leistungsprüfer (LP-14), Sound-Designer, Beta-Tester
- Fertig, wenn: Ober-QS-Endfreigabe je PR + Lords Begehung: Lord spielt die Grundschleife am PC durch (plündern, kämpfen, bauen, überleben, Hordennacht, speichern, laden).
- Stand: Fast. Steht: Jagd, Angriff, Häuser betreten, Trefferreaktion (#25), Hordennacht mit eigener KI und abgeschalteten Ortszombies (#34, #40), Spitzen bei 600 Jägern geglättet (#46). Fehlt: LP-14, die KI im Pulk liegt bei p99 2,15 ms statt höchstens 1,75 ms (PR #49 offen). Liegeposen (B41-2) im Beta-Test ansehen. Einfache Klänge für Zombie, Treffer, Schuss und Tür (Lord 8.12.). [15.12.] Code steht auf main; offen ist Lords Durchlauf am PC (Begehung), geplant bis 18.12.

### G4 Beute, einfaches Craften, Blockbau (7.–18.12., sicher)

38 Rezepte an 6 Stationen, Blockkatalog mit Formen, Bauen mit Statik, Beute nach Gebäudeart.

- Hängt ab von: 0.42 und die nötigen PRs (#8 Waffe in der Hand, #31 Blutmond).
- Zuständig: Beta-Tester
- Fertig, wenn: Ober-QS-Endfreigabe je PR + Lords Begehung: Lord spielt die Grundschleife am PC durch (plündern, kämpfen, bauen, überleben, Hordennacht, speichern, laden).
- Stand: Steht auf main: Beute nach UL (#36), Herstellen vereinfacht nach UL (#44), Haltbarkeit und Blockschaden nach dem Vorbild (#37), Türen und Tore aus Blöcken (#33), Werkbänke auf zwei Feldern (B41-7). Fehlt: nichts Pflicht. Die volle Herstellkette (M4-13 bis M4-16) kommt nach dem Grundgerüst. [15.12.] Code steht auf main; offen ist Lords Durchlauf am PC (Begehung), geplant bis 18.12.

### G5 Hunger, Durst, Gesundheit, Tod und Neustart (7.–18.12., wahrscheinlich)

Versorgung, Infektion, Todesbildschirm mit Wiedereinstieg am Schlafsack, Rucksack beim Tod.

- Hängt ab von: 0.42 und die nötigen PRs (#8 Waffe in der Hand, #31 Blutmond).
- Zuständig: Beta-Tester, Code-QS, Game Designer
- Fertig, wenn: Ober-QS-Endfreigabe je PR + Lords Begehung: Lord spielt die Grundschleife am PC durch (plündern, kämpfen, bauen, überleben, Hordennacht, speichern, laden).
- Stand: Code steht seit M1/M2 mit Tests (Versorgung, Infektion, Todesbildschirm, Wiedereinstieg am Schlafsack). Zuletzt kaum geprüft, deshalb fehlt eine gezielte Prüfung: verhungern, verdursten, sterben, neu starten, laden (Lord 8.12., Punkt 5). [15.12.] Code steht auf main; offen ist Lords Durchlauf am PC (Begehung), geplant bis 18.12.

### G6 Speichern, Laden, flüssige Leistung (7.–18.12., wahrscheinlich)

Autosave mit 10 Generationen, Spielstand-Treue im Rauchtest, PC-Messung L1 bestanden (p99 5,55 ms).

- Hängt ab von: 0.42 und die nötigen PRs (#8 Waffe in der Hand, #31 Blutmond).
- Zuständig: Spiel-Thread, Leistungsprüfer, Lord (später)
- Fertig, wenn: Ober-QS-Endfreigabe je PR + Lords Begehung: Lord spielt die Grundschleife am PC durch (plündern, kämpfen, bauen, überleben, Hordennacht, speichern, laden). Pflicht Hordennacht (Lord 7.12.): Messstrecke L8 mit 144 echten FPS bei mindestens 100 Zombies, p99 ≤ 6,94 ms.
- Stand: Fast. Steht: Autosave mit 10 Generationen, Abbruch mitten im Schreiben geprüft (SaveAbortTest), L1 bestanden, L8-Ersatz mit 150 Jägern erreicht (p99 4,35 ms). Fehlt: LP-12 und LP-14 (siehe G2/G3), das echte Minimum (Maximum 19,7 ms statt höchstens 6,94 ms) und die volle L8-Szene. Lords eigener Test am PC wartet (Lord 8.12.). [15.12.] Code steht auf main; offen ist Lords Durchlauf am PC (Begehung), geplant bis 18.12.

### G7 Direkt danach: Tutorial-Start und Hauptmenü (ca. 28.12.–10.1., wackelig)

Vorgemerkt von Lord am 8.12.: ein kurzer Tutorial-Start mit Hinweisen für die ersten Minuten und ein Hauptmenü mit Spielständen, Optionen und Weltauswahl im Stil von Undead Legacy. Das Hauptmenü baut auf V6 auf (Grundform mit Hintergrundbild steht).

- Hängt ab von: Grundgerüst G1–G6 abgenommen.
- Zuständig: UI-Designer, Game Designer, Spiel-Thread
- Fertig, wenn: Ober-QS-Endfreigabe; ein neuer Spieler kommt ohne Erklärung durch die ersten Minuten.
- Stand: Weiter vorgemerkt, nicht begonnen; rutscht hinter Lords Begehung und die Weihnachtstage.

## Grundlage: stabiler Stand

### R1 Stand 0.42 stabil, PR-Stau abbauen (7.–11.12., sicher)

Nur noch, was das Grundgerüst braucht: Fehler B41-1 bis B41-5, PR #8 (Waffe in der Hand), PR #31 (Blutmond). Andere PRs warten bis nach dem Grundgerüst.

- Hängt ab von: Ober-QS-Endfreigabe je PR; der Spiel-Thread mischt nacheinander ein.
- Zuständig: Spiel-Thread, alle QS
- Fertig, wenn: main = 0.42 mit allen freigegebenen PRs, Tests grün.
- Stand: [15.12.] Erledigt bis auf wenige PRs (u. a. PR 94 Nahkampf-Treffer, LP-20b Deko-VRAM; Frist Nachtlauf 16.12. 03:00).

## Priorität 1: Welt und POIs

### R3 Look 1: Boden und Licht (7.–18.12. (nur Abschluss), sicher)

TA-Fahrplan T3/T4: Bodenscans mit Biomgrenzen (Nadelstreu, rissige Erde und Waldmoos fehlen noch), Licht v2 mit Mindesthelligkeit 35 %, GI ohne SDFGI (am PC zu teuer: +3,5–5 ms CPU), AgX.

- Hängt ab von: Asset-Thread liefert fehlende Megascans; PC-Messung für GPU-Kosten.
- Zuständig: Technical Artist
- Fertig, wenn: Bild-QS und Ober-QS frei, GPU-Budget je Bereich eingehalten.
- Stand: [15.12. 18:52] Lord: ruht, nach Plan erst ab März. Auf main: Licht (AgX, Wolken), Boden und Wald mit Abendhimmel. Nur laufende Bild-QS (Verwitterung Runde 2) wird abgeschlossen, nichts Neues. FSR 2 und Push warten.

### R4 Look 2: Himmel, Wetter, Nebel (1.3.–14.3., wahrscheinlich)

T5 mit Welt W4: Großwetterlage je Biom, Wolken und Niederschlag nach Biom, Nebel in Senken, Nässe und Pfützen im Shader. Klang dazu ist fertig (Wetter v2).

- Hängt ab von: R3; Welt-Designer liefert Wetter je Biom (W4).
- Zuständig: Technical Artist, Welt-Designer
- Fertig, wenn: Vergleichsbilder je Wetterlage frei, Messung am PC.
- Stand: [15.12. 18:52] Lord: ruht, nach Plan erst ab März. Endgrafik-Extras ruhen. Bis dahin nur, was schon auf main steht.

### R5 Look 3: echte Buchen und Wald (8.3.–28.3., wackelig)

T6: Buchen als echte Modelle (Buchenwald-Referenz aus Master 04c), Laubbäume 8–25 m, Fichten 12–35 m, LOD und Impostors, Wind, Waldboden.

- Hängt ab von: Asset-Thread findet passende Gratis-Buchenmodelle; Maßstab-Wächter; LOD aus PERF-02.
- Zuständig: Technical Artist, Asset-Thread
- Fertig, wenn: Waldbilder frei, Vegetation ≤ 1,2 ms GPU.
- Stand: [15.12. 18:52] Lord: ruht, nach Plan erst ab März. Endgrafik-Extras ruhen. Bis dahin nur, was schon auf main steht.

### R6 Look 4: Farbe und Nachbearbeitung (15.3.–28.3., wahrscheinlich)

Farbabstimmung auf die Referenzbilder, AgX, Belichtung und Kontrast; nach Boden, Licht, Himmel und Wald.

- Hängt ab von: R3, R4, R5.
- Zuständig: Technical Artist
- Fertig, wenn: Lord nimmt den Look am PC ab.
- Stand: [15.12. 18:52] Lord: ruht, nach Plan erst ab März. Endgrafik-Extras ruhen. Bis dahin nur, was schon auf main steht.

### R7 Look 5: Wasser (29.3.–11.4., wahrscheinlich)

T7: bewegtes Wasser mit Wellen und Kaustik, Strömung aus den Flüssen, Reaktion auf Spieler und Zombies, Spritzer (VFX).

- Hängt ab von: Flussdaten aus Welt W1/W2 (vorhanden), VFX für Spritzer.
- Zuständig: Technical Artist, VFX
- Fertig, wenn: Bilder frei, Messung am PC.
- Stand: [15.12. 18:52] Lord: ruht, nach Plan erst ab März. Endgrafik-Extras ruhen. Bis dahin nur, was schon auf main steht.

### R32 Block-Katalog: erst alle Blöcke, dann Hausbau (Priorität 1 von Lord, 15.12. 18:52) (15.12.–10.1.; Tankstelle + Werkstatt Richtwert Do 17.12. (Qualität geht vor), wahrscheinlich)

Lords Regel 15.12. 10:22: Zuerst alle Blöcke, Decals und das glb:<name>-Format fertig, dann Hausbau (Musterhaus und Werkstatt ruhen bis dahin). Block-Bauer (Sonnet, PC-Vorrang) baut nach der Fehlliste des Planers; jede Blockfamilie mit 4–5 Geometrie-Varianten und mindestens 3 Zuständen, nach echten Fotoreferenzen, Qualitätstor 8/10. Eigene Blöcke vor Fab-Assets; Lampen mit Schirm und Birne. Gebäudekette danach: Planer (Opus) → Block-Bauer → Gebäude-Bauer (Mega-Prompt v1.4) → Prüfer → Ober-QS.

- Hängt ab von: Planer-Abgleich (269 Wünsche: 71 da, 105 teils, 93 fehlen); Platz auf Lords PC; Texturfreigabe für Discord.
- Zuständig: Gebäude-Planer, Block-Bauer, Asset-Thread, Ober-QS
- Fertig, wenn: Fehlliste leer oder von Lord gestrichen; Blöcke im Katalog (BLOCK_KATALOG), Ober-QS-frei.
- Stand: [15.12. 18:52] Lord setzt neu: 1) Block-Bauer hat Vorrang auf dem PC (auch vor Fahrzeug- und Grafikläufen); Ziel: alle Blöcke für Tankstelle und Werkstatt auf 9 von 10 bis Do 17.12. 2) Danach Musterhaus-Test mit Mega-Prompt v1.3 (Vorher/Nachher), dann Gebäude nach Planer-Liste. 3) Fahrzeuge, Sound, Endgrafik-Extras ruhen bis März. Rangfolge Welt/POIs > Zombies/Spieler > Herstellen gilt weiter. Stand: 261 neue Blöcke auf Branch claude/bloecke-katalog-anmeldung (noch nicht gemergt), Index 564 Teile, Katalog 3042; Planer-Abgleich 269 Wünsche: 71 da, 105 teils, 93 fehlen; Bau-Blätter 01–32 und 49 fertig. Mega-Prompt v1.4 liegt vor (Lord nannte v1.3, v1.4 ist der jüngere Stand). Das Datum Do 17.12. gilt nur für Tankstelle+Werkstatt, der Rest-Katalog eher Mitte Januar. [Lord 18:53] Do 17.12. ist nur Richtwert, Qualität geht vor, kein fester Termin.

### R30 V-Umbau nach Grundgerüst: alles aus Blöcken wie in 7 Days (28.12.–24.1., wackelig)

Lords Regel 9.12. (Ober-QS): Alles wird technisch wie in 7 Days gebaut. Noch nicht aus Blöcken sind: Kirche (POI-Designer), Läden und Werkstätten (POI-Bauer 2), Großbauten (POI-Bauer 3), CityBlock (Stadtplaner + POI), Händlerstand (POI), Automat und Aushang (Block-Designer), Auftragsgut- und Gerätekästen (Asset/Block). Brücken und Wasser meldet der Welt-Designer nach. Liste in docs/QS_PRUEFBERICHT.md (9.12. 09:30), Board V-UMBAU.

- Hängt ab von: Grundgerüst G1–G6 abgenommen.
- Zuständig: POI-Designer, POI-Bauer 2/3, Stadtplaner, Block-Designer, Asset-Thread, Welt-Designer
- Fertig, wenn: Ober-QS-Endfreigabe: kein Weltobjekt mehr als fertiges Modell, wo das Vorbild Blöcke nutzt.
- Stand: [15.12.] Wartet auf R32 (Blöcke). Danach werden Kirche, Läden, Werkstätten, Großbauten, CityBlock, Händlerstand usw. aus Blöcken gebaut.

### R8 POIs 1: Musterhaus-Test, Tankstelle, Werkstatt, Wohnhäuser (21.12.–17.1., wahrscheinlich)

Runde 3 nach Lords Vorgabe vom 7.12.: keine Schuhkartons, sondern gegliederte Grundrisse, Anbauten, Veranda, Dachüberstände, Gauben, Schornstein, Fenster mit Rahmen und Glas. Jeweils intakt (fluchtartig verlassen), zerstört und völlig zerstört.

- Hängt ab von: Blockformen (fertig), Dachziegel M2-27g, Maßstab-Wächter.
- Zuständig: POI-Designer
- Fertig, wenn: Bau-/Welt-QS, Bild-QS und Ober-QS frei, PR #18 gemergt.
- Stand: [15.12. 18:52] Ablauf nach Lord: Blöcke Tankstelle+Werkstatt (bis 17.12.) → Musterhaus-Test Mega-Prompt v1.3 (18.–22.12.) → Gebäude nach Planer-Liste. Musterhaus ist abgenommen; der Test zeigt, ob die Gebäudekette taugt.

### R9 POIs 2: Wohnhaus groß, Bauernhof, Scheune, Schuppen (11.–31.1., wackelig)

Mit Innenräumen, Möbeln, Kisten und Deko auf Tischen, Fensterbänken und Regalen (M2-30), Kamine und Sitzmöbel aus PR #12.

- Hängt ab von: R8; Fab-Möbel nach Maßstab; Deko-Ablage (Spiel-Thread).
- Zuständig: POI-Designer
- Fertig, wenn: Alle vier Arten in drei Zuständen frei.
- Stand: [15.12.] Hausbau ruht bis die Blöcke fertig sind (Lord 15.12.), Zeiten nach hinten geschoben. Musterhaus ist von Lord abgenommen, wird mit Mega-Prompt v1.4 neu getestet.

### R10 POIs 3: Laden, Supermarkt, Werkstatt, Raststätte (18.1.–14.2., wackelig)

Gewerbe-POIs mit Regalen und Beute nach Art. Vorgezogen (Lord: Welt und POIs zuerst), über Weihnachten langsamer.

- Hängt ab von: R9.
- Zuständig: POI-Designer
- Fertig, wenn: Frei in drei Zuständen.
- Stand: [15.12.] Hausbau ruht bis die Blöcke fertig sind (Lord 15.12.), Zeiten nach hinten geschoben. Musterhaus ist von Lord abgenommen, wird mit Mega-Prompt v1.4 neu getestet.

### R11 POIs 4: Feuerwache, Kirche, Schule, Büro (1.–28.2., wackelig)

Öffentliche Gebäude, mehrgeschossig.

- Hängt ab von: R10.
- Zuständig: POI-Designer
- Fertig, wenn: Frei in drei Zuständen.
- Stand: [15.12.] Hausbau ruht bis die Blöcke fertig sind (Lord 15.12.), Zeiten nach hinten geschoben. Musterhaus ist von Lord abgenommen, wird mit Mega-Prompt v1.4 neu getestet.

### R12 POIs 5 und 6: Stadt und Biom-POIs (15.2.–14.3., wackelig)

Hochhäuser, Geschäftszeilen, Industrie; besondere Orte je Biom (Tagebau, Brandgebiet, Hochgebirge).

- Hängt ab von: R11; Leistung in der Innenstadt (HLOD, Culling).
- Zuständig: POI-Designer, Technical Artist
- Fertig, wenn: Innenstadt läuft mit 143 FPS.
- Stand: [15.12.] Hausbau ruht bis die Blöcke fertig sind (Lord 15.12.), Zeiten nach hinten geschoben. Musterhaus ist von Lord abgenommen, wird mit Mega-Prompt v1.4 neu getestet.

### R13 Welt W3: Orte und Stadtbild (4.–17.1. Dörfer, 1.–21.2. Städte, wahrscheinlich)

Generator ls-gen-3.0 setzt die POIs aus Blöcken statt des alten Hausgenerators (Maßstab-Befund M-03), Talbrücken, Straßenlampen, Wracks und reparierbare Fahrzeuge verteilt, Deko in der Welt. Stadtbild mit dem Stadtplaner.

- Hängt ab von: R8/R9 für Dörfer, R12 für Städte; PR #17 (ls-gen-2.6) gemergt.
- Zuständig: Welt-Designer, Stadtplaner, POI-Designer
- Fertig, wenn: 20-Seed-Prüfung ohne Brüche, Bau-/Welt-QS frei.
- Stand: [15.12.] Zufallswelt mit Landschaft, Biomen und Wetter ist ausgebaut (ls-gen-3.1); Dörfer, Stadtbild und Orte hängen an den Gebäuden (R32 → R30). Hash-Tests: Referenzen je Plattform (Branch claude/hash-plattform). Zeiten +4 Wochen.

### R14 Welt W4 und W5: Wetter je Biom, Gefahren, Stürme (W4 mit R4, W5 18.–31.1., wahrscheinlich)

Wetter je Biom (Daten für den Look), danach Gefahren und Stürme ab W5.

- Hängt ab von: R4.
- Zuständig: Welt-Designer
- Fertig, wenn: Bilder und 20-Seed-Prüfung frei.
- Stand: [15.12.] Zufallswelt mit Landschaft, Biomen und Wetter ist ausgebaut (ls-gen-3.1); Dörfer, Stadtbild und Orte hängen an den Gebäuden (R32 → R30). Hash-Tests: Referenzen je Plattform (Branch claude/hash-plattform). Zeiten +4 Wochen.

### R15 Welt W6: Beute, Zombies und Klang je Biom (1.–14.2., wahrscheinlich)

Beutetabellen, Zombie-Arten und Atmo je Biom.

- Hängt ab von: R13, R20.
- Zuständig: Welt-Designer, Sound
- Fertig, wenn: Frei durch QS.
- Stand: [15.12.] Zufallswelt mit Landschaft, Biomen und Wetter ist ausgebaut (ls-gen-3.1); Dörfer, Stadtbild und Orte hängen an den Gebäuden (R32 → R30). Hash-Tests: Referenzen je Plattform (Branch claude/hash-plattform). Zeiten +4 Wochen.

### R16 Welt W7: Untertage (Höhlen, Minen, U-Bahn) (8.2.–7.3., wackelig)

Gemeinsame Belegungskarte, damit sich Höhlen, Minen, U-Bahn, Bunker, Keller und Stollen nie überschneiden. Moderne Minen mit Förderkorb und Grubenbahn, U-Bahn 12–25 m unter den Städten, nur aus Blöcken.

- Hängt ab von: R13 Städte (Lage der Linien), Block-Limit (fertig).
- Zuständig: Welt-Designer, POI-Designer
- Fertig, wenn: 0 Überschneidungen in 20 Seeds.
- Stand: [15.12.] Zufallswelt mit Landschaft, Biomen und Wetter ist ausgebaut (ls-gen-3.1); Dörfer, Stadtbild und Orte hängen an den Gebäuden (R32 → R30). Hash-Tests: Referenzen je Plattform (Branch claude/hash-plattform). Zeiten +4 Wochen.

## Priorität 2: Zombies und Spieler

### R17 Nahkampf W1–W3 (15.12.–10.1., wahrscheinlich)

Waffe und Ego-Arme in der Hand (PR #8), Schwünge 1:1 aus den Ego-Clips, Powerschlag und Kombo, Trefferstopp, Trefferzonen (8 Zonen wie beim Gore).

- Hängt ab von: Bild-QS Runde 6; Beidhänder-Clip zu tief und Faust-Clips (Animation); VFX-Trefferzonen.
- Zuständig: Waffen-Designer, Animation
- Fertig, wenn: Lord spielt Nahkampf am PC.
- Stand: [15.12.] Nahkampf-Test und Schwung-Speicher werden repariert (Thread wartet auf Lord), PR 94 Treffer-Feedback (765 B/Bild, Ziel 0 B) offen; Handhaltung bleibt erst mal so. Restpunkte: Machete linke Hand, Axt/Hammer Faust an Faust, Spitzhacke.

### R20 Zombies 1: Tote als Ragdoll (15.12.–10.1., sicher)

Natürliche Liegeposen (B41-2, M1-16d), gemeinsames Skelett LS-Mensch (A4), Tote fallen physikalisch statt Umfall-Clip, AAB-Zombie mit Gore im Spiel.

- Hängt ab von: A4 Zombie-Skelett; R17 Trefferzonen.
- Zuständig: Spiel-Thread, Animation, VFX
- Fertig, wenn: Bilder frei, Messung mit 600 Zombies.
- Stand: [15.12.] Läuft: Thread „Ragdolls und Horden-Wegfindung mit Jolt“ ist fertig (Flussfeld FlowField und Ragdoll-/Trümmerpool BodyPool, noch nicht ganz verdrahtet); Effekseer/Animation in Review. Offen: PC-Messung der Hordennacht mit mindestens 100 Zombies.

### R21 Zombies 2: Active Ragdoll (11.1.–14.2., wackelig)

M1-16c/PHYS-01: wanken, stolpern oder fallen je Zone, Wucht und Waffe; 32 nahe Zombies mit echtem Skelett, die Masse bleibt VAT.

- Hängt ab von: R20, R17, PC-Messung.
- Zuständig: Spiel-Thread, Animation
- Fertig, wenn: Lord am PC, 600 Zombies bei 143 FPS.
- Stand: Stufe 1 vorgezogen und am 7.12. gemergt (PR #25): Trefferreaktion für alle Zombies ohne Physik (zurückschnellen, stolpern, fallen, aufstehen, kriechen ohne Bein), 600 Zombies bei 180 Treffern/s im Budget. Bildabnahme 10f offen. Echte Physik-Ragdolls für die 32 nächsten (PHYS-01) bleiben im Januar. Pausiert bis das Grundgerüst steht, Zeiten um eine Woche verschoben.

### R26 Spieler: sichtbarer Körper, Bewegung, Sitzen (4.–24.1., Feinschliff bis 14.2., wackelig)

Spielerfigur v2.1 als sichtbarer Körper in der Ich-Perspektive (A3), Schatten, Sitzen auf Stühlen, Sofas und Bänken (M2-28). Januar: Parkour, Leiter, Klettern und Bewegung am PC abnehmen (M1-04, B41-1). Vorgemerkt (Lord 9.12.): eigenes Gesicht für die Spielerfigur per MetaHuman Creator oder „Mesh to MetaHuman“ aus Scan oder Fotos, nach dem Grundgerüst; Export in UE 5.8 über den Unreal-Thread, Umwandlung wie beim Händler.

- Hängt ab von: Animation A3, Maßstab-Wächter, PR #12 Sitzmöbel. Für das Gesicht: Lords Epic-Konto in UE 5.8, Scan oder Fotos.
- Zuständig: Animation, Spiel-Thread
- Fertig, wenn: Lord spielt am PC, Körper ohne Durchsicht.
- Stand: Pausiert bis das Grundgerüst steht, Zeiten um eine Woche verschoben.

### R31 Haut und Haare auf MetaHuman-Niveau (29.3.–18.4., wahrscheinlich)

Lord 9.12. („Unbedingt“): Hautshader auf MetaHuman-Niveau (Subsurface-Streuung, Poren-Detailnormalen, Rauheit je Gesichtszone, Augen und Zähne) und Haare über Haarkarten mit sauberer Tiefe und Transparenz, für Spielerfigur, Händler und NPCs. Massen-Zombies bleiben beim schnellen VAT-Weg.

- Hängt ab von: Grundgerüst; MetaHuman-Exporte (Händler v3, später Spielergesicht R26); Leistungsbudget Figuren.
- Zuständig: Technical Artist
- Fertig, wenn: Ober-QS-Endfreigabe, Nahansicht am PC, im GPU-Budget.
- Stand: [15.12. 18:52] Lord: ruht, nach Plan erst ab März. Endgrafik-Extras ruhen. Bis dahin nur, was schon auf main steht.

### R28 Zombies 3: Arten passend zu Gebäuden und Orten, Gore, Verhalten (25.1.–21.2., wahrscheinlich)

Zombie-Varianten passend zu POI-Art und Ort (Lord 8.12.): Polizisten an der Wache, Feuerwehrleute, Ärzte und Patienten im Krankenhaus, Soldaten am Militär, Bauern am Hof, Arbeiter im Steinbruch, Camper am Campingplatz. Spawn-Zuordnung je POI-Art und Ort (Gegner-KI + POI-Designer), Modelle aus echten Vorlagen (AAB, Varianten über Kleidung, Texturen und Körperteile). Dazu Kriechende, Gore je Treffer, Verhalten in Häusern und Bunkern.

- Hängt ab von: Grundgerüst; R20/R21; POI-Arten aus R9–R12; Welt W6 (Zombies je Biom); passende Kleidungs-Assets.
- Zuständig: Gegner-KI, POI-Designer, Asset-Thread, VFX
- Fertig, wenn: 600 Zombies bei 143 FPS, Bild-QS frei.
- Stand: Vorgemerkt (Lord 8.12.), Umsetzung nach dem Grundgerüst. Gegner-KI und POI-Designer sehen die Spawn-Zuordnung je POI-Art vor.

## Priorität 3: Herstellen und Überleben

### R27 Überleben: Wasser, Nahrung, Kälte (15.2.–7.3., wahrscheinlich)

Regen als Wasserquelle (Regentonne), Kochen und Nahrung, Temperatur und Kälte je Biom und Wetter, Krankheiten, Kamine als Wärmequelle (M2-29).

- Hängt ab von: Welt W4/W5 (Wetter, Temperatur), PR #12 Kamine, Game Designer (Werte).
- Zuständig: Game Designer, Spiel-Thread
- Fertig, wenn: Beta und Lord spielen einen Tag-und-Nacht-Zyklus ohne Lücke.
- Stand: [15.12.] Unverändert nach Lords Priorität 3; durch vorgezogene Fahrzeuge und Gebäudekette um etwa drei Wochen nach hinten gerutscht. Einzelne Teile (Beute als Daten, Herstellen nach UL) stehen schon.

### R27b Herstellen, Bauen, Balance (22.2.–21.3., wahrscheinlich)

Rezepte und Stationen nach Kapitel 08 vervollständigen, Vanilla-Profil spielbar, Türen, Luken und Leitern im Eigenbau, Wartung, Beute und Preise ausbalanciert, Aufträge Teil 2 (M2-14) ohne Fahrzeuge.

- Hängt ab von: R12 (Beute in allen POIs), Game Designer.
- Zuständig: Game Designer, Spiel-Thread, UI
- Fertig, wenn: Fortschrittstest von Tag 1 bis Bunker Stufe 5 ohne Sackgasse.
- Stand: [15.12.] Unverändert nach Lords Priorität 3; durch vorgezogene Fahrzeuge und Gebäudekette um etwa drei Wochen nach hinten gerutscht. Einzelne Teile (Beute als Daten, Herstellen nach UL) stehen schon.

## Danach

### R18 Schusswaffen W4–W6 (8.3.–11.4., wahrscheinlich)

Echte Geschosse (Flugzeit, Fall, Durchschlag), Makarov zuerst, dann Revolver, Schrotflinte, Jagdgewehr, Bogen. Mündungsfeuer und Rauch nach Wind, Schuss-, Nachlade- und Leerklickklänge.

- Hängt ab von: A1 Makarov (PR #10), R17, A3 Spielerkörper, Sound, VFX. Nach Lords Reihenfolge erst nach Herstellen und Überleben.
- Zuständig: Waffen-Designer, Animation, Sound, VFX
- Fertig, wenn: Fünf Waffen frei, Budget 0,15 ms CPU / 0,2 ms GPU.
- Stand: Pausiert bis das Grundgerüst steht, Zeiten um eine Woche verschoben.

### R19 Anbauteile und Lords 7DtD-Waffen (5.4.–2.5., wackelig)

W7/W8: Anbauteile mit echtem Zweck, Haltbarkeit, Ladehemmung, Feuermodus; Übernahme der umgewandelten Mod-Waffen (MP9, AK, MG42 …).

- Hängt ab von: R18; Waffen-Umwandlung.
- Zuständig: Waffen-Designer, Zulieferer
- Fertig, wenn: Je Waffe Bildfreigabe.
- Stand: Pausiert bis das Grundgerüst steht, Zeiten um eine Woche verschoben.

### R22 Fahrzeuge M3 (Fahrrad, Motorrad ruhen mit offener Bildprüfung) (Fahrrad/Motorrad ruhen, Bildprüfung offen; Rest ab 1.3., wackelig)

Fahrrad (Fab Vintage Roadster) und Motorrad mit Benzin, Tanken, Teilen und herstellbaren Tank-Aufklebern sind gebaut, aber noch nicht abgenommen (Branch claude/fahrrad, Suite grün). Als Nächstes Vierrad-Physikkern nach dem SnowRunner-Plan (Jolt, kein Softbody; Terrain verformt sich, Festfahren möglich), dann Quad und Geländewagen, Module, Teile, Schaden, Cockpit, Schlamm und Spurrinnen.

- Hängt ab von: Priorität 1 (Blöcke, Gebäude); Master 13f: nach Abnahme von Welt, Gebäuden, Zombies.
- Zuständig: Spiel-Thread, neue Rolle Fahrzeuge
- Fertig, wenn: Jede Klasse fährt, Abnahme am PC.
- Stand: [15.12. 18:52] Lord: ruht, nach Plan erst ab März. Auf Branch claude/fahrrad (Suite grün), aber NICHT fertig: Handhaltung neu, die PC-Bilder aus dem Nachtlauf stehen noch aus: Fahrrad (Fab Vintage Roadster) und Motorrad mit Benzin, Tanken, Teilen, Tank-Aufklebern. Vierrad-Physik nach SnowRunner-Plan, Quad und Geländewagen folgen ab März. Ehrlich: Die Fahrzeuge waren kurz vorgezogen und werden jetzt wieder auf den ursprünglichen Termin zurückgestellt.

### R29 Fallen, Geschütze und Zerstörung in der Hordennacht (Schritt 1 fertig; Rest ab März, wackelig)

Ganz nach dem Vorbild 7 Days to Die (Lord 7.12.): Strom aus Generator, Batterie und Solar mit Kabeln, Schaltern und Sensoren (Kapitel 11). Animierte Fallen (Stacheln, Klingen, Elektrozaun, Sprengfallen) und feuernde Geschütze mit Munition aus dem Lager, Mündungsfeuer und Klang. Zombies zerstören dabei Bauten Block für Block. Alles zählt beim Leistungsziel mit: 144 FPS in der Hordennacht (Pflichtstrecke L8 in docs/LEISTUNG.md: p99 ≤ 6,94 ms, keine Sekunde unter 144), mit Fallen, Geschützen, Zerstörung und Trümmern.

- Hängt ab von: Blutmond und Belagerung (vorhanden), Zerstörung je Block (M2-27d, PHYS-02), echte Geschosse aus R18, Herstellen und Bauen (R27b), VFX, Sound.
- Zuständig: Spiel-Thread, Game Designer, VFX, Sound, Technical Artist
- Fertig, wenn: Messung L8 am PC: Hordennacht mit voller Verteidigung, mindestens 100 Zombies, bei 144 FPS (p99 ≤ 6,94 ms).
- Stand: [15.12. 18:52] Lord: ruht, nach Plan erst ab März. Strom und erste Fallen (Schritt 1) sind auf main; Geschütztürme mit Munitionsinventar und Kamera-Vorschau sowie Master S21/S22 folgen nach Plan ab März. L8-Messung bleibt Pflicht.

## Läuft quer durch alles

### R23 Sound (Grundgerüst gemergt; Rest ab März, wahrscheinlich)

Dezember: Biom-Atmo, Gewitter und Drones einhängen. Danach in Lords Reihenfolge: Zombies und Spieler, dann Waffen und Fahrzeuge. Schritte ganz zum Schluss (Lord 7.12.: erst muss alles andere laufen, vorher nichts kaufen).

- Hängt ab von: Einbau durch Spiel-Thread; Höreindruck Lord.
- Zuständig: Sound-Designer
- Fertig, wenn: Je Gruppe Ober-QS und Lords Ohr.
- Stand: [15.12. 18:52] Lord: ruht, nach Plan erst ab März. Gemergt (PR 96): Wetter, Atmo, UI, Zombies, Türen, Makarov. Offen ab März: Klangsteuerung, Waffen- und Fahrzeugklänge, Schritte zuletzt.

### R25 Grafikoptionen: FSR, DLSS, Frame Generation (ab März, wackelig)

FSR 2 kommt mit Godot. DLSS (auch DLSS 5) über Streamline: zuerst den Aufwand prüfen. Dazu Reflex, VRR, HDR. Frame Generation zählt nicht zu den 143 echten FPS.

- Hängt ab von: Aufwandsprüfung; stabiler Look (R6).
- Zuständig: Technical Artist
- Fertig, wenn: Optionen im Menü, gemessen am PC.

## Reihenfolge

Blöcke Tankstelle+Werkstatt (bis 17.12.) → Musterhaus-Test (bis 22.12.) → Gebäude nach Planer-Liste, Rest-Blöcke → Weihnachtsmessung → Dörfer, Stadtbild → Zombies, Ragdoll → Herstellen und Überleben → Schusswaffen → März: Fahrzeuge, Sound, Strom/Geschütze, Endgrafik-Extras, L8-Messung

Verzögert sich ein Schritt auf dieser Linie, rutscht alles dahinter mit.

## Was das Tempo bestimmt

- **QS-Runden:** Jede Abgabe braucht Fach-QS, Bild-QS und Ober-QS. Bisher 2 bis 5 Runden je Abgabe, oft 1 bis 3 Stunden je Runde. Im Plan steckt deshalb rund ein Drittel Puffer.
- **Lords PC:** Spielbar heißt nur, was am Referenz-PC gespielt und gemessen wurde. Jede Messrunde braucht Lord für 1 bis 2 Stunden. Fällt eine aus, rutschen R2 und M3.
- **Einmischen nacheinander:** Der Spiel-Thread mischt PRs einzeln ein; bei 12 offenen PRs sind Konflikte (StationKind, LIZENZEN.md, GrassField) zu erwarten.
- **Bilder in der Cloud:** Ein Vorschaubild dauert 3 bis 8 Minuten (ohne GPU). Viele Bilder je Abgabe kosten Stunden.
- **Weihnachten:** 24.–26.12. ist kaum mit Lords Tests zu rechnen; Abnahmen erst ab 27.12.
- **Block-Katalog:** 93 Blöcke fehlen laut Planer; Block-Bauer hat PC-Vorrang, deshalb warten Gebäude-Bauer und PC-Messläufe. Das ist der größte Hebel für Prio 1.
- **Speicher:** Projektablage 9,1 von 10 GB voll; I: auf Lords PC nur noch ca. 26 GB, BlenderKit-Download nach F:. Fab-GLBs nur lokal.
- **Assets:** Fab-Neuzugänge braucht Lords Epic-Anmeldung; BlenderKit läuft über Lords Blender.
- **Parallelarbeit:** Viele Threads gleichzeitig (Fahrzeuge, Strom, Gegner-KI, Endgrafik, Blöcke): Konflikte beim Mergen einzeln durch den Spiel-Thread; Selbstnoten der Threads liegen ca. 1,5 Punkte zu hoch, Ober-QS prüft streng.

## Später, ab Mai

- **Mehrspieler M7:** Server, Koop, Rechte. Nicht vor Mai.
- **Freigabe M8:** Vollständigkeitsabgleich gegen den Master, Profile, Migration.
- **Copycat-Blöcke:** Formblock übernimmt Material eines anderen Blocks (M2-27e).
- **Raytracing, Pathtracing:** Als Zusatzoption und Fotomodus, zählt nicht zu 143 FPS.
- **Größere Welten:** 8 bis 10 km Kantenlänge (M2-24).
- **Obstbäume und Regentonne:** Erntbare Früchte, Regenwasser vom Dach (Lord-Ideen).
- **Real Limbs:** Abtrennbare Gliedmaßen, Skelett-Zombies mit Ragdoll.
- **Waffenhandling modern:** Rückstoss, Mündungsblitz, Hülsenauswurf; Vorlage Nexus-Mod 13425 nur nachbauen.

## Regeln für alle Threads

- Wird ein Meilenstein fertig oder ist absehbar, dass er sich um mehr als zwei Tage verschiebt, bitte dem Roadmap-Thread oder dem Koordinator Bescheid geben.
- Neue große Vorhaben von Lord kommen erst in die Roadmap, wenn sie im Board stehen.
- Die Roadmap ersetzt weder Board noch Masterdokument; bei Widerspruch gilt der Master.
