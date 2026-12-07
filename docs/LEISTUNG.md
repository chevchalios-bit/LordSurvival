# Leistung: Budget je System, Messplan und Stand (Leistungsprüfer)

Rolle seit 7.12.2026: Leistungsprüfer (Fach-QS unter der Ober-QS). Misst jede Version am Referenz-PC nach Master v18 Kapitel 10d/10e
und gibt die Board-Abnahmen „Performance“ frei. Der Technical Artist misst nur eigene Optik-Änderungen, die Code-QS testet in der Cloud ohne GPU,
der Betatester spielt. Befunde gehen an den zuständigen Thread und an die Ober-QS.

**Ziel (10d):** 143 echte FPS bei 2560 × 1440, Grafik „Hoch“, ohne Hochskalierung und ohne Frame Generation. Bildbudget 6,99 ms.
Bewertet wird die gemessene Bildfolge: p99 ≤ 6,99 ms = **erreicht**. Ein **echtes Minimum von 143 FPS** gilt nur, wenn auch das längste Einzelbild ≤ 6,99 ms ist.

**Referenz-PC:** i5-13600KF, RTX 4080, 32 GB, 144-Hz-Monitor. Windows-Version, Treiber und Fremdlast werden je Lauf notiert.

Polygone werden nur als allerletztes Mittel und nur ohne sichtbaren Qualitätsverlust reduziert (Lord 6.12.). Vorher kommen LOD, Culling, Instancing, Sichtweiten und Verteilung auf Hintergrundfäden.

## Budget je System (ms je Bild, Referenz-PC, 1440p)

CPU-Hauptfaden und GPU arbeiten parallel. Beide haben deshalb je 6,99 ms. Hintergrundfäden (Generierung, Netzaufbau, Speichern) zählen nicht zum Hauptfaden,
solange sie ihn nicht blockieren; ihre Übergabe an den Hauptfaden zählt zu „Spiel-Logik“.

| System | Faden | Budget Ø | Spitze p99 | Gemessen über |
|---|---|---:|---:|---|
| KI (Zombie-Sim, Wegsuche, Wahrnehmung) | CPU | 1,20 | 1,80 | `SysTime.KiMs` um `ZombieSim.Update` |
| Physik (Physikschritt ohne KI und VFX) | CPU | 0,80 | 1,20 | Godot-Monitor `TimePhysicsProcess` − KI |
| Klang (AudioHub, AtmoAudio, WeatherAudio) | CPU | 0,30 | 0,45 | `SysTime.KlangMs` |
| VFX (Blut, Decals, Strahlen; Master 04e: 0,3 ms CPU) | CPU | 0,30 | 0,45 | `SysTime.VfxMs` |
| Spiel-Logik und UI (übriges `_Process`) | CPU | 1,20 | 1,80 | Godot-Monitor `TimeProcess` − Klang − VFX |
| Render-CPU (Szene, Culling, Zeichenaufrufe) | CPU | 2,00 | 3,00 | `ViewportGetMeasuredRenderTimeCpu` |
| Reserve CPU | CPU | 1,19 | – | – |
| **GPU gesamt** (Aufteilung: docs/OPTIK_BUDGET.md, Technical Artist) | GPU | 6,99 | 6,99 | `ViewportGetMeasuredRenderTimeGpu` |

Bewertung in der Messausgabe: „im Budget“ = Ø ≤ Budget und p99 ≤ 1,5 × Budget; „Ø im Budget, Spitzen darüber“; „über Budget“.
Die Werte gelten als Startwerte. Sie werden nach den ersten Läufen geprüft und nur vom Leistungsprüfer mit Datum geändert.

Weitere feste Grenzen:

| Punkt | Grenze |
|---|---|
| Speicherbereinigung (GC) | keine Pause über 3 ms im Messlauf, keine Gen2-Sammlung während eines Laufs |
| Gelände-Uploads | höchstens 1,0 ms Hauptfaden je Bild |
| Zeichenaufrufe | höchstens 1500 je Bild (OPTIK_BUDGET.md) |
| Kaltstart bis Messbeginn | wird je Lauf notiert, Ziel unter 20 s |
| Einzelbilder über 6,99 ms | jedes wird mit Ursache ausgewiesen (Spalte „Ursachen langsamer Bilder“) |

## Messwerkzeug

Seit diesem Stand schreibt jeder Messlauf (F4, Umschalt+F4, `--pflichttest`) zusätzlich die Tabelle „Budget je System“
in `messlaeufe.txt` und in `tests/results/pflichttest_*.md`. Die CSV hat je Bild die Spalten `ki;physik;klang;vfx;logik;render_cpu;gpu`.

Automatischer Lauf ohne Bedienung: `godot --path game -- --pflichttest --sekunden 600` (Vollbild, Grafik Hoch, Seed LORD-16,
250 Ortszombies im Zentrum + Horde mit 350, Messbeginn nach geladenem Gelände, danach Ende).

Hinweis: Die Systemzeiten eines Bildes stammen teils aus dem Vorbild (Reihenfolge der Knoten, GPU-Zeit wird nachgereicht). Für Ø und p99 ist das ohne Belang.

## Feste Messstrecke je Version

| Nr | Szene (10d) | Ablauf | Stand Werkzeug |
|---|---|---|---|
| L1 | Begegnung 600 Zombies (Stadt und Horde) | `--pflichttest --sekunden 600`, dreimal | automatisch |
| L2 | Innenstadt, Sprint durch Straßen | Umschalt+F4 | Kamerafahrt fehlt noch |
| L3 | Dorf, Häuser betreten | Umschalt+F4 | Kamerafahrt fehlt noch |
| L4 | Wildnis, Waldtal, Fernsicht | Umschalt+F4 | Kamerafahrt fehlt noch |
| L5 | Regen mit Nebel | F9, Umschalt+F4 | Kamerafahrt fehlt noch |
| L6 | Blutmond mit Kampf | F8, Umschalt+F4 | Kamerafahrt fehlt noch |
| L7 | Schnelle Fahrt über Chunkgrenzen | – | ungetestet (Fahrzeuge erst M3) |

Erster Lauf nach dem Start = Kaltstart, getrennt ausgewiesen. Ohne Fremdlast (7 Days to Die und andere Spiele geschlossen).

## Board-Punkte mit offener PC-Messung

| Board | Was gemessen wird | Szene |
|---|---|---|
| M1-16, M1-16b | Zombiemodelle und VAT mit 600 Zombies | L1 |
| M6-01 | Gebäudematerialien | L2, L3 |
| M6-02 | Bäume | L4 |
| M6-03 | Himmel und Nebel | L4, L5 |
| M6-04 | Gras | L4 |
| M2-01 | Ruckler beim Einschlagen von Bauteilen | L3 mit Vorschlaghammer |
| M2-07 | Geländeaufbau nach Grabung | eigener Lauf (Graben, Umschalt+F4) |
| M2-27d, PERF-03 | Krater-Netze, Zerstörungsstufen | eigener Lauf (Wand zerlegen) |
| PHYS-01 | 32 gleichzeitige Ragdolls | wenn umgesetzt |

## Stand

| Datum | Version | Szene | Ø FPS | 1-%-Low | p99 ms | Max ms | Ergebnis | Quelle |
|---|---|---|---:|---:|---:|---:|---|---|
| 05.12. | M1-0.1.0-cp | L1 (60 s) | 257 | 134 | 5,30 | 56 | erreicht, vorläufig (7DtD lief parallel) | Master 10d |
| 06.12. | M2-0.40.0-cp | L1 (60 s) | 242,5 | 190 | 4,31 | 52,9 (GC) | p99 erreicht, Ausreißer durch GC | betatest/M2-0.40.0-cp/BERICHT.md |
