# Begehung und Messung am Referenz-PC (Master v17, 10d und 13f)

Stand: M2-0.29.1-cp. Lord hat am 06.12.2026 entschieden: erst am PC spielen und messen, dann Fahrzeuge (M3).
Vollbild-Messläufe beginnen erst, wenn Lord sie freigibt (10d, Erste Messung).

**Referenz:** i5-13600KF, RTX 4080, 32 GB, 2560 × 1440, 144-Hz-Monitor, Grafik „Hoch“, ohne Zwischenbilder.
Bitte Windows-Version und Grafiktreiber notieren. 7 Days to Die und andere Spiele vorher schließen, damit keine Fremdlast mitläuft.
Das Spiel über `Spielen.bat` bzw. die Desktop-Verknüpfung starten, nicht aus dem Editor.

## Tasten für die Messung

| Taste | Wirkung |
|---|---|
| F3 | Leistungsanzeige (vor jeder Messung warten, bis „Warteschlange 0“ steht) |
| F4 | Messlauf 60 s (Kurzprobe) |
| Umschalt + F4 | Messlauf 10 Minuten (Teststrecke nach 10d) |
| F7 | +1 Spielstunde (für Nacht) |
| F8 | Sprung zur nächsten Blutmondnacht |
| F9 | Regen mit Nebel |
| F6 | zusätzliche Wanderhorde in der Nähe |

Jedes Ergebnis erscheint als Meldung (p99, 1-%-Low, Max, „erreicht/unterschritten“) und wird gesammelt in
`%APPDATA%\Godot\app_userdata\LordSurvival\logs\messlaeufe.txt`. Die Einzelwerte liegen als CSV im Ordner `leistung` daneben.

## Teil 1: Begehung (spielen, ohne Messlauf, etwa 30–45 Minuten)

Ziel aus 13f: Welt, Gebäude und Zombies am PC gespielt und angesehen. Bitte kurz notieren, was auffällt (Text oder Bildschirmfoto mit F12/Druck).

1. **Welt:** vom Startplatz zu Fuß ins nächste Dorf. Straßen, Feldwege, Wegweiser, Ortsaufbau. Stimmt die Höhe der Autobahnbrücken, gibt es schwebende oder versunkene Dinge?
2. **Gebäude:** ein Wohnhaus betreten, Zimmer durchsuchen (E), Treppe ins Obergeschoss, Kellerluke. Eine Wand mit dem Vorschlaghammer einschlagen (falls vorhanden).
3. **Zombies:** im Ort Zombies anlocken (sprinten, schlagen). Kommen sie durch Türen und Fenster? Wie wirken Gang und Umfallen?
4. **Herstellen und Bauen:** Tab öffnet den Rucksack, Reiter Herstellen. Werkbank aufstellen, Bretter und einen Holzblock herstellen, mit B setzen.
5. **Auftrag:** am Aushang im Dorf einen Auftrag der Stufe 1 annehmen und erledigen.

## Teil 2: Messung (erst nach Lords Freigabe)

Je Szene **dreimal Umschalt+F4 (je 10 Minuten)**. Den ersten Lauf nach dem Spielstart als **Kaltstart** vermerken, die beiden anderen als normale Läufe.

| Nr | Szene (10d) | Wie |
|---|---|---|
| 1 | Begegnung mit 600 Zombies | Hauptmenü → „Pflichttest 600 Zombies“. Der erste 60-s-Lauf startet automatisch. Danach Umschalt+F4 und die Innenstadt beobachten bzw. darin laufen. |
| 2 | Innenstadt | in der Ruinenstadt durch die Straßen sprinten (Nachladen und Streaming) |
| 3 | Dorf | durch ein Dorf gehen, Häuser betreten |
| 4 | Wildnis | Hügel über einem Waldtal, mittags, klar, in die Ferne blicken und laufen |
| 5 | Regen mit Nebel | F9, dann messen |
| 6 | Blutmond | F8 (Sprung zur Nacht), um 22 Uhr beginnt die Nacht, dann messen und dabei kämpfen |
| – | Schnelle Fahrt über Chunkgrenzen | **ungetestet**: es gibt noch keine Fahrzeuge (M3). Ersatzweise Sprint in Szene 2 |

Bitte für jede Szene das Ergebnis aus der Meldung notieren oder einfach die Datei `messlaeufe.txt` schicken.
Wir weisen zwei Dinge getrennt aus (10d Ziel und Freigabe). Erstens gilt die Szene als **erreicht**, wenn das 99. Perzentil höchstens 6,99 ms beträgt, sonst als **unterschritten**. Zweitens ist ein **echtes Minimum von 143 FPS bestätigt** nur in Läufen, in denen auch das längste Einzelbild höchstens 6,99 ms dauert.

## Bewertung (wird von uns eingetragen)

Für jede Szene: Durchschnitt, langsamstes Einsekundenfenster, 1-%-Low, 99. und 99,9. Perzentil, längstes Einzelbild, Bilder über 6,99 ms, Sekunden unter 143 FPS, Ursachen langsamer Bilder (aus der CSV). Getrennt nach Kaltstart und Nachladerucklern. Nur Solo, denn Host und Server folgen mit M7.

Ziel seit Master v18 (06.12.2026, Lord): 143 echte FPS bei 1440p, Bildbudget rund 6,99 ms (vorher 120 FPS / 8,33 ms).
