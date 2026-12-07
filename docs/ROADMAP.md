# Roadmap LordSurvival

**Stand:** 07.12.2026, 05:45 Uhr · main = M2-0.41.0-cp (+ Klang, Kisten, Gore, Ziegel), 0.42 in Arbeit  
**Pflege:** Roadmap-Verantwortlicher (Thread „Roadmap für LordSurvival erstellen“). Seite und diese Datei entstehen aus derselben Datei (Projektdateien `roadmap/roadmap_daten.json`, Skript `bauen.py`). Nicht von Hand auseinanderlaufen lassen: Änderungswünsche an den Roadmap-Thread oder den Koordinator.

## Ziel

Bis Weihnachten ein am PC gespielter und gemessener Stand: Buchenwald mit neuem Boden, Licht, Himmel und Wetter, Dörfer mit Häusern aus Blöcken in drei Zuständen, neuer Nahkampf mit Ego-Armen und Tote, die als Ragdoll fallen. Schusswaffen, Untertage, Wasser-Optik und Fahrzeuge folgen ab Januar.

Die Kennungen R1–R25 gelten nur hier; die Aufgaben dahinter stehen mit Board-Nummern in `docs/BOARD.md`. Sicherheit: **sicher** = läuft schon und hängt an nichts Offenem, **wahrscheinlich** = hängt an QS-Runden oder einem anderen Thread, **wackelig** = hängt an mehreren Unbekannten (Assets, PC-Messung, Vorgänger).

## Zeitplan nach Gewerk

| Gewerk | Abschnitt | Von | Bis | Sicherheit |
|---|---|---|---|---|
| Stand & PC | R1 0.42 + PR-Stau | 7.12. | 10.12. | sicher |
| Stand & PC | R2 PC-Abnahme M1/M2 | 10.12. | 13.12. | wahrscheinlich |
| Stand & PC | R2b Weihnachtsstand messen | 21.12. | 23.12. | wahrscheinlich |
| Stand & PC | R2c Abnahme vor M3 | 18.1.2027 | 24.1.2027 | wahrscheinlich |
| Look | R3 Boden + Licht | 7.12. | 13.12. | sicher |
| Look | R4 Himmel, Wetter, Nebel | 12.12. | 20.12. | wahrscheinlich |
| Look | R5 Echte Buchen | 14.12. | 22.12. | wackelig |
| Look | R6 Farbe | 18.12. | 23.12. | wahrscheinlich |
| Look | R7 Wasser | 28.12. | 10.1.2027 | wahrscheinlich |
| POIs aus Blöcken | R8 Hütte, Wohnhaus, Tankstelle | 7.12. | 12.12. | sicher |
| POIs aus Blöcken | R9 Hof, Scheune, Schuppen | 12.12. | 21.12. | wahrscheinlich |
| POIs aus Blöcken | R10 Laden, Supermarkt, Werkstatt | 19.12. | 3.1.2027 | wahrscheinlich |
| POIs aus Blöcken | R11 Feuerwache, Kirche, Schule, Büro | 4.1.2027 | 17.1.2027 | wahrscheinlich |
| POIs aus Blöcken | R12 Stadt + Biom-POIs | 18.1.2027 | 7.2.2027 | wackelig |
| Welt | R13 W3 Dörfer | 14.12. | 23.12. | wahrscheinlich |
| Welt | R13b W3 Städte, Stadtbild | 11.1.2027 | 7.2.2027 | wahrscheinlich |
| Welt | R14 W5 Stürme | 4.1.2027 | 16.1.2027 | wahrscheinlich |
| Welt | R15 W6 Beute je Biom | 18.1.2027 | 30.1.2027 | wahrscheinlich |
| Welt | R16 W7 Untertage | 25.1.2027 | 28.2.2027 | wackelig |
| Waffen | R17 Nahkampf W1–W3 | 7.12. | 20.12. | wahrscheinlich |
| Waffen | R18 Schusswaffen W4–W6 | 21.12. | 24.1.2027 | wahrscheinlich |
| Waffen | R19 Anbauteile, Lords Mods | 25.1.2027 | 28.2.2027 | wackelig |
| Zombies | R20 Tote als Ragdoll | 10.12. | 23.12. | wahrscheinlich |
| Zombies | R21 Active Ragdoll | 4.1.2027 | 31.1.2027 | wackelig |
| Animation | A1 Makarov, Schwünge | 7.12. | 14.12. | sicher |
| Animation | A4 Zombie-Skelett | 14.12. | 23.12. | wahrscheinlich |
| Animation | A3 Spielerkörper | 4.1.2027 | 17.1.2027 | wahrscheinlich |
| Animation | A6 Tiere | 15.2.2027 | 7.3.2027 | wackelig |
| Fahrzeuge M3 | R22 Fahrphysik, Pkw, Lkw | 25.1.2027 | 14.2.2027 | wackelig |
| Fahrzeuge M3 | R22b Module, Teile, Schaden | 15.2.2027 | 14.3.2027 | wackelig |
| Fahrzeuge M3 | R22c Cockpit, Schlamm | 8.3.2027 | 31.3.2027 | wackelig |
| Sound | R23 Atmo, Wetter, Drones | 7.12. | 23.12. | sicher |
| Sound | R23b Waffen, Zombies, Fahrzeuge | 4.1.2027 | 28.2.2027 | wahrscheinlich |
| Sound | R23c Schritte (zuletzt) | 15.3.2027 | 31.3.2027 | wackelig |
| Leistung, Optionen | R24 143 FPS halten (laufend) | 7.12. | 31.3.2027 | sicher |
| Leistung, Optionen | R25 FSR + DLSS-Prüfung | 11.1.2027 | 24.1.2027 | wahrscheinlich |
| Leistung, Optionen | R25b DLSS, Frame Gen | 15.2.2027 | 14.3.2027 | wackelig |

## Meilensteine

### R1 Stand 0.42 stabil, PR-Stau abbauen (7.–10.12., sicher)

Bekannte Fehler B41-1 bis B41-5 (Leiter am Brettzugang, steife Arme bei Gefallenen, Hornbrocken beim Zerbrechen, Gürteltasten). Offene PRs in der Ober-QS-Reihenfolge: #17 Welt 2.6, #11 Optik, #18 POI v1, #12 Kamine (mit VFX-Feuer), #8 Waffen W1, #14 Nahkampfgriffe, #10 Animation A1, #6 Lords Waffen, #19 Maßstab, #9 Asset-Katalog.

- Hängt ab von: Ober-QS-Endfreigabe je PR; der Spiel-Thread mischt nacheinander ein.
- Zuständig: Spiel-Thread, alle QS
- Fertig, wenn: main = 0.42 mit allen freigegebenen PRs, Tests grün.

### R2 PC-Abnahme: M1 und M2 werden „spielbar“ (10.–13.12., wahrscheinlich)

Begehung und Messung nach Kapitel 10d am Referenz-PC: 3 × 10 Minuten Teststrecke, 600 Zombies, Ziel 143 echte FPS (6,99 ms). Danach dürfen M1 und M2 laut Master 13f „spielbar“ heißen. Weitere Messungen: Weihnachtsstand (21.–23.12.) und vor dem Start von M3 (Mitte Januar).

- Hängt ab von: R1; Lord am PC (etwa 1–2 Stunden je Messrunde).
- Zuständig: Lord, Beta, Technical Artist
- Fertig, wenn: Messbericht mit p99 ≤ 6,99 ms und Lords Abnahme.

### R3 Look 1: Boden und Licht (7.–13.12., sicher)

TA-Fahrplan T3/T4: Bodenscans mit Biomgrenzen (Nadelstreu, rissige Erde und Waldmoos fehlen noch), Licht v2 mit Mindesthelligkeit 35 %, GI ohne SDFGI (am PC zu teuer: +3,5–5 ms CPU), AgX.

- Hängt ab von: Asset-Thread liefert fehlende Megascans; PC-Messung für GPU-Kosten.
- Zuständig: Technical Artist
- Fertig, wenn: Bild-QS und Ober-QS frei, GPU-Budget je Bereich eingehalten.

### R4 Look 2: Himmel, Wetter, Nebel (12.–20.12., wahrscheinlich)

T5 mit Welt W4: Großwetterlage je Biom, Wolken und Niederschlag nach Biom, Nebel in Senken, Nässe und Pfützen im Shader. Klang dazu ist fertig (Wetter v2).

- Hängt ab von: R3; Welt-Designer liefert Wetter je Biom (W4).
- Zuständig: Technical Artist, Welt-Designer
- Fertig, wenn: Vergleichsbilder je Wetterlage frei, Messung am PC.

### R5 Look 3: echte Buchen und Wald (14.–22.12., wackelig)

T6: Buchen als echte Modelle (Buchenwald-Referenz aus Master 04c), Laubbäume 8–25 m, Fichten 12–35 m, LOD und Impostors, Wind, Waldboden.

- Hängt ab von: Asset-Thread findet passende Gratis-Buchenmodelle; Maßstab-Wächter; LOD aus PERF-02.
- Zuständig: Technical Artist, Asset-Thread
- Fertig, wenn: Waldbilder frei, Vegetation ≤ 1,2 ms GPU.

### R6 Look 4: Farbe und Nachbearbeitung (18.–23.12., wahrscheinlich)

Farbabstimmung auf die Referenzbilder, AgX, Belichtung und Kontrast; nach Boden, Licht, Himmel und Wald.

- Hängt ab von: R3, R4, R5.
- Zuständig: Technical Artist
- Fertig, wenn: Lord nimmt den Look am PC ab.

### R7 Look 5: Wasser (28.12.–10.1., wahrscheinlich)

T7: bewegtes Wasser mit Wellen und Kaustik, Strömung aus den Flüssen, Reaktion auf Spieler und Zombies, Spritzer (VFX).

- Hängt ab von: Flussdaten aus Welt W1/W2 (vorhanden), VFX für Spritzer.
- Zuständig: Technical Artist, VFX
- Fertig, wenn: Bilder frei, Messung am PC.

### R8 POIs 1: Hütte, Wohnhaus, Tankstelle (7.–12.12., sicher)

Runde 3 nach Lords Vorgabe vom 7.12.: keine Schuhkartons, sondern gegliederte Grundrisse, Anbauten, Veranda, Dachüberstände, Gauben, Schornstein, Fenster mit Rahmen und Glas. Jeweils intakt (fluchtartig verlassen), zerstört und völlig zerstört.

- Hängt ab von: Blockformen (fertig), Dachziegel M2-27g, Maßstab-Wächter.
- Zuständig: POI-Designer
- Fertig, wenn: Bau-/Welt-QS, Bild-QS und Ober-QS frei, PR #18 gemergt.

### R9 POIs 2: Wohnhaus groß, Bauernhof, Scheune, Schuppen (12.–21.12., wahrscheinlich)

Mit Innenräumen, Möbeln, Kisten und Deko auf Tischen, Fensterbänken und Regalen (M2-30), Kamine und Sitzmöbel aus PR #12.

- Hängt ab von: R8; Fab-Möbel nach Maßstab; Deko-Ablage (Spiel-Thread).
- Zuständig: POI-Designer
- Fertig, wenn: Alle vier Arten in drei Zuständen frei.

### R10 POIs 3: Laden, Supermarkt, Werkstatt, Raststätte (19.12.–3.1., wahrscheinlich)

Gewerbe-POIs, wie im Vorbild mit Regalen und Beute nach Art. Über Weihnachten langsamer.

- Hängt ab von: R9.
- Zuständig: POI-Designer
- Fertig, wenn: Frei in drei Zuständen.

### R11 POIs 4: Feuerwache, Kirche, Schule, Büro (4.–17.1., wahrscheinlich)

Öffentliche Gebäude, mehrgeschossig.

- Hängt ab von: R10.
- Zuständig: POI-Designer
- Fertig, wenn: Frei in drei Zuständen.

### R12 POIs 5 und 6: Stadt und Biom-POIs (18.1.–7.2., wackelig)

Hochhäuser, Geschäftszeilen, Industrie; besondere Orte je Biom (Tagebau, Brandgebiet, Hochgebirge).

- Hängt ab von: R11; Leistung in der Innenstadt (HLOD, Culling).
- Zuständig: POI-Designer, Technical Artist
- Fertig, wenn: Innenstadt läuft mit 143 FPS.

### R13 Welt W3: Orte und Stadtbild (14.–23.12. Dörfer, 11.1.–7.2. Städte, wahrscheinlich)

Generator ls-gen-3.0 setzt die POIs aus Blöcken statt des alten Hausgenerators (Maßstab-Befund M-03), Talbrücken, Straßenlampen, Wracks und reparierbare Fahrzeuge verteilt, Deko in der Welt. Stadtbild mit dem Stadtplaner.

- Hängt ab von: R8/R9 für Dörfer, R12 für Städte; PR #17 (ls-gen-2.6) gemergt.
- Zuständig: Welt-Designer, Stadtplaner, POI-Designer
- Fertig, wenn: 20-Seed-Prüfung ohne Brüche, Bau-/Welt-QS frei.

### R14 Welt W4 und W5: Wetter je Biom, Gefahren, Stürme (W4 mit R4, W5 4.–16.1., wahrscheinlich)

Wetter je Biom (Daten für den Look), danach Gefahren und Stürme ab W5.

- Hängt ab von: R4.
- Zuständig: Welt-Designer
- Fertig, wenn: Bilder und 20-Seed-Prüfung frei.

### R15 Welt W6: Beute, Zombies und Klang je Biom (18.–30.1., wahrscheinlich)

Beutetabellen, Zombie-Arten und Atmo je Biom.

- Hängt ab von: R13, R20.
- Zuständig: Welt-Designer, Sound
- Fertig, wenn: Frei durch QS.

### R16 Welt W7: Untertage (Höhlen, Minen, U-Bahn) (25.1.–28.2., wackelig)

Gemeinsame Belegungskarte, damit sich Höhlen, Minen, U-Bahn, Bunker, Keller und Stollen nie überschneiden. Moderne Minen mit Förderkorb und Grubenbahn, U-Bahn 12–25 m unter den Städten, nur aus Blöcken.

- Hängt ab von: R13 Städte (Lage der Linien), Block-Limit (fertig).
- Zuständig: Welt-Designer, POI-Designer
- Fertig, wenn: 0 Überschneidungen in 20 Seeds.

### R17 Nahkampf W1–W3 (7.–20.12., wahrscheinlich)

Waffe und Ego-Arme in der Hand (PR #8), Schwünge 1:1 aus den Ego-Clips, Powerschlag und Kombo, Trefferstopp, Trefferzonen (8 Zonen wie beim Gore).

- Hängt ab von: Bild-QS Runde 6; Beidhänder-Clip zu tief und Faust-Clips (Animation); VFX-Trefferzonen.
- Zuständig: Waffen-Designer, Animation
- Fertig, wenn: Lord spielt Nahkampf am PC.

### R18 Schusswaffen W4–W6 (21.12.–24.1., wahrscheinlich)

Echte Geschosse (Flugzeit, Fall, Durchschlag), Makarov zuerst, dann Revolver, Schrotflinte, Jagdgewehr, Bogen. Mündungsfeuer und Rauch nach Wind, Schuss-, Nachlade- und Leerklickklänge.

- Hängt ab von: A1 Makarov (PR #10), R17, A3 Spielerkörper, Sound, VFX.
- Zuständig: Waffen-Designer, Animation, Sound, VFX
- Fertig, wenn: Fünf Waffen frei, Budget 0,15 ms CPU / 0,2 ms GPU.

### R19 Anbauteile und Lords 7DtD-Waffen (25.1.–28.2., wackelig)

W7/W8: Anbauteile mit echtem Zweck, Haltbarkeit, Ladehemmung, Feuermodus; Übernahme der umgewandelten Mod-Waffen (MP9, AK, MG42 …).

- Hängt ab von: R18; Waffen-Umwandlung.
- Zuständig: Waffen-Designer, Zulieferer
- Fertig, wenn: Je Waffe Bildfreigabe.

### R20 Zombies 1: Tote als Ragdoll (10.–23.12., wahrscheinlich)

Natürliche Liegeposen (B41-2, M1-16d), gemeinsames Skelett LS-Mensch (A4), Tote fallen physikalisch statt Umfall-Clip, AAB-Zombie mit Gore im Spiel.

- Hängt ab von: A4 Zombie-Skelett; R17 Trefferzonen.
- Zuständig: Spiel-Thread, Animation, VFX
- Fertig, wenn: Bilder frei, Messung mit 600 Zombies.

### R21 Zombies 2: Active Ragdoll (4.–31.1., wackelig)

M1-16c/PHYS-01: wanken, stolpern oder fallen je Zone, Wucht und Waffe; 32 nahe Zombies mit echtem Skelett, die Masse bleibt VAT.

- Hängt ab von: R20, R17, PC-Messung.
- Zuständig: Spiel-Thread, Animation
- Fertig, wenn: Lord am PC, 600 Zombies bei 143 FPS.

### R22 Fahrzeuge M3 (ab 25.1., bis Ende März, wackelig)

Fahrphysik mit Shift (MIT), Pkw und Lkw zuerst, dann alle Klassen modular, Teilesystem, Schaden optisch und technisch, Cockpit, Schlamm und Spurrinnen, reparierbare Fahrzeuge zwischen den Wracks (M3-07).

- Hängt ab von: Laut Master 13f erst nach spielbarer Abnahme von Welt, Gebäuden und Zombies (R2c, R13, R21).
- Zuständig: Spiel-Thread, neue Rolle Fahrzeuge
- Fertig, wenn: Jede Klasse fährt, Abnahme am PC.

### R23 Sound (laufend, Schritte zuletzt, wahrscheinlich)

Dezember: Biom-Atmo, Gewitter und Drones einhängen. Januar/Februar: Waffen, Zombies, Fahrzeuge. Schritte ganz zum Schluss (Lord 7.12.: erst muss alles andere laufen, vorher nichts kaufen).

- Hängt ab von: Einbau durch Spiel-Thread; Höreindruck Lord.
- Zuständig: Sound-Designer
- Fertig, wenn: Je Gruppe Ober-QS und Lords Ohr.

### R25 Grafikoptionen: FSR, DLSS, Frame Generation (Prüfung Januar, Umsetzung ab Mitte Februar, wackelig)

FSR 2 kommt mit Godot. DLSS (auch DLSS 5) über Streamline: zuerst den Aufwand prüfen. Dazu Reflex, VRR, HDR. Frame Generation zählt nicht zu den 143 echten FPS.

- Hängt ab von: Aufwandsprüfung; stabiler Look (R6).
- Zuständig: Technical Artist
- Fertig, wenn: Optionen im Menü, gemessen am PC.

## Kritischer Pfad bis zu den Fahrzeugen

R1 0.42 → R2 PC-Abnahme → R8/R9 POIs → R13 W3 Dörfer → R20 Ragdoll → R2b Weihnachtsstand → R21 Active Ragdoll → R2c Abnahme → R22 M3

Verzögert sich ein Schritt auf dieser Linie, rutscht M3 mit.

## Was das Tempo bestimmt

- **QS-Runden:** Jede Abgabe braucht Fach-QS, Bild-QS und Ober-QS. Bisher 2 bis 5 Runden je Abgabe, oft 1 bis 3 Stunden je Runde. Im Plan steckt deshalb rund ein Drittel Puffer.
- **Lords PC:** Spielbar heißt nur, was am Referenz-PC gespielt und gemessen wurde. Jede Messrunde braucht Lord für 1 bis 2 Stunden. Fällt eine aus, rutschen R2 und M3.
- **Einmischen nacheinander:** Der Spiel-Thread mischt PRs einzeln ein; bei 12 offenen PRs sind Konflikte (StationKind, LIZENZEN.md, GrassField) zu erwarten.
- **Bilder in der Cloud:** Ein Vorschaubild dauert 3 bis 8 Minuten (ohne GPU). Viele Bilder je Abgabe kosten Stunden.
- **Assets:** Echte Buchen, Möbel und Zombiemodelle hängen an Gratis-Funden. Kaufen nur mit Lords Okay.
- **Speicher:** Die Projektablage war am 7.12. voll (10 GB). Große Pakete gehen auf Lords PC.
- **Weihnachten:** 24.–26.12. ist kaum mit Lords Tests zu rechnen; Abnahmen dann erst ab 27.12.

## Später, ab April

- **Mehrspieler M7:** Server, Koop, Rechte. Nicht vor April.
- **Freigabe M8:** Vollständigkeitsabgleich gegen den Master, Profile, Migration.
- **Copycat-Blöcke:** Formblock übernimmt Material eines anderen Blocks (M2-27e).
- **Raytracing, Pathtracing:** Als Zusatzoption und Fotomodus, zählt nicht zu 143 FPS.
- **Größere Welten:** 8 bis 10 km Kantenlänge (M2-24).
- **Spielermodell sichtbar:** Ich-Perspektive mit sichtbarem Körper (A3 ab Januar).

## Regeln für alle Threads

- Wird ein Meilenstein fertig oder ist absehbar, dass er sich um mehr als zwei Tage verschiebt, bitte dem Roadmap-Thread oder dem Koordinator Bescheid geben.
- Neue große Vorhaben von Lord kommen erst in die Roadmap, wenn sie im Board stehen.
- Die Roadmap ersetzt weder Board noch Masterdokument; bei Widerspruch gilt der Master.
