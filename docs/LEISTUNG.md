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
| Physik-Skripte (`Main._PhysicsProcess` ohne KI) | CPU | 0,80 | 1,20 | Stoppuhr `SysTime.PhysikSkriptMs` − KI; Engine-Physik nur als Info-Spalte `physik_godot` |
| Klang (AudioHub, AtmoAudio, WeatherAudio) | CPU | 0,30 | 0,45 | `SysTime.KlangMs` (7.12.: im Spiel noch nicht eingebunden, misst 0) |
| VFX (Blut, Decals, Strahlen; Master 04e: 0,3 ms CPU) | CPU | 0,30 | 0,45 | `SysTime.VfxMs` |
| Spiel-Logik (`Main._Process`) | CPU | 1,00 | 1,50 | Stoppuhr `SysTime.LogikMs`. Der Godot-Monitor `TimeProcess` misst das ganze Bild samt Warten und taugt dafür nicht (Lauf 7.12.) |
| Render-CPU (Szene, Culling, Zeichenaufrufe) | CPU | 1,80 | 2,70 | `ViewportGetMeasuredRenderTimeCpu` |
| Zerstörung (Statik, Bruch, Netzübergabe an den Hauptfaden) | CPU | 0,50 | 1,50 | noch ohne Stoppuhr (kommt mit L8) |
| Fallen und Geschütze (Zielsuche, Strahlen, Animation, Treffer) | CPU | 0,40 | 0,60 | noch ohne Stoppuhr (kommt mit den Fallen) |
| Reserve CPU | CPU | 0,69 | – | – |
| **GPU gesamt** (Aufteilung: docs/OPTIK_BUDGET.md, Technical Artist) | GPU | 6,99 | 6,99 | `ViewportGetMeasuredRenderTimeGpu` |

Änderung 7.12. 07:10 (Lord 07:07, Hordennacht): Logik 1,2 → 1,0 und Render-CPU 2,0 → 1,8 (gemessen 0,77 bzw. 0,66), neu Zerstörung 0,5 und Fallen/Geschütze 0,4. Reserve 1,19 → 0,69. Vorschlag an den Technical Artist: 0,3 ms GPU für Fallen und Geschütze aus der GPU-Reserve (0,7). Mündungsfeuer, Funken und Einschläge zählen zu VFX.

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

## Planbudget Hordennacht L8 (Lord 7.12. 09:13/09:14: mehr als 100 Hordenzombies erlaubt, aber Platz für alles, was noch fehlt)

Die Obergrenze der Horde wird erst festgelegt, wenn jeder noch fehlende Posten als Schätzung im Budget steht. Ziel 144 FPS: 6,94 ms je Bild für CPU-Hauptfaden und GPU.

| Posten | Stand | CPU ms (Schätzung) | GPU ms (Schätzung) | Grundlage |
|---|---|---:|---:|---|
| Zombies: KI, Wegsuche, Angriff auf Blöcke | vorhanden | 1,20 | – | gemessen 0,11–0,23 Ø bei 114–600 Figuren |
| Zombies: Zeichnen (VAT, LOD), Schatten | vorhanden, neuer Satz (PR #28) kommt | – | 0,70 | OPTIK_BUDGET; neuer Satz LOD0 ×2,7 |
| Sondergegner (Brecher, Spucker, Hunde usw.) | fehlt | in KI enthalten (+0,2 aus Reserve) | 0,20 | eigene Modelle, wenige Exemplare |
| Gebäudezerstörung (Statik, Bruch, Netzaufbau, Trümmer) | teilweise | 0,50 | 0,30 | Krater-Netze 18–30 ms je Netz im Hintergrund (PERF-03) |
| Fallen (animiert) und Geschütze (Zielsuche, Feuern) | fehlt | 0,40 | 0,30 | OPTIK_BUDGET-Zeile, Mündungsfeuer unter VFX |
| Ragdolls (32 gleichzeitig, PHYS-01) | fehlt | 0,80 (Physik) | 0,10 | Master 04e |
| VFX: Blut, Gore, Decals, Funken, Mündungsfeuer | vorhanden | 0,30 | 0,80 | Master 04e |
| Endgrafik: Gelände, Blöcke, Vegetation, Schatten, GI/AO/SSR, Himmel/Nebel/Wetter, Post | in Arbeit (TA) | – | 4,80 | OPTIK_BUDGET: 1,2 + 1,2 + 0,9 + 0,7 + 0,5 + 0,3 |
| Wetter (Regen, Gewitter, Nässe) | vorhanden | in Logik | in Endgrafik | |
| Klang (3D, Mischung, Hall) | fehlt im Spiel | 0,30 | – | |
| Spiel-Logik, UI, Render-CPU | vorhanden | 2,80 | – | gemessen 0,5–0,8 + 0,7 |
| Reserve | – | 0,64 | **−0,26 (überbucht)** | GPU: Sondergegner, Zerstörung und Ragdolls stehen nicht in OPTIK_BUDGET → TA muss 0,3–0,5 ms einsparen (z. B. Vegetation, Schatten), bevor die Zombie-GPU-Zeit wachsen darf |

Regel für die Horde: Die Zahl der Zombies wird so gesetzt, dass die Zombie-Posten (KI 1,2 ms CPU p99 ≤ 1,8, Zeichnen 0,7 ms GPU) eingehalten werden. Gemessen wird mit `--messlauf blutmond --zombies N` (Standard 120) bei Grafik Hoch und mit Endgrafik-Last. Die Zuwächse je 100 Zombies werden gegen diese Posten gerechnet. Steht ein fehlender Posten später höher als geschätzt, sinkt die erlaubte Zahl, bis optimiert ist.

## Messwerkzeug

Seit diesem Stand schreibt jeder Messlauf (F4, Umschalt+F4, `--pflichttest`) zusätzlich die Tabelle „Budget je System“
in `messlaeufe.txt` und in `tests/results/pflichttest_*.md`. Die CSV hat je Bild die Spalten `ki;physik;klang;vfx;logik;render_cpu;gpu;physik_godot;alloc_kb`
(`alloc_kb` = neu belegter Speicher je Bild, zeigt, wer die Speicherbereinigung auslöst).

Feste Messstrecke: `godot --path game -- --messlauf stadt|dorf|wildnis|regen|blutmond --sekunden 600 [--zombies N]` (Seed LORD-16, gleicher Weg je Lauf, exklusives Vollbild ohne VSync, Ergebnis `tests/results/messlauf_<szene>_*.md`).

Automatischer Lauf ohne Bedienung: `godot --path game -- --pflichttest --sekunden 600` (exklusives Vollbild, **VSync aus**, Grafik Hoch, Seed LORD-16,
250 Ortszombies im Zentrum + Horde mit 350, Messbeginn nach geladenem Gelände, danach Ende).

Hinweis: Die Systemzeiten eines Bildes stammen teils aus dem Vorbild (Reihenfolge der Knoten, GPU-Zeit wird nachgereicht). Für Ø und p99 ist das ohne Belang.

## Feste Messstrecke je Version

| Nr | Szene (10d) | Ablauf | Stand Werkzeug |
|---|---|---|---|
| L1 | Begegnung 600 Zombies (Stadt und Horde) | `--pflichttest --sekunden 600`, dreimal | automatisch |
| L2 | Innenstadt, Sprint durch Straßen | `--messlauf stadt` | automatisch: Ortsstraßen der Stadt, 6,5 m/s |
| L3 | Dorf | `--messlauf dorf` | automatisch: Straßen des größten Dorfs, 4,5 m/s (Häuser betreten noch von Hand) |
| L4 | Wildnis, Waldtal, Fernsicht | `--messlauf wildnis` | automatisch: 400 m am ortsfernsten Punkt, 4,5 m/s, Mittag klar |
| L5 | Regen mit Nebel | `--messlauf regen` | automatisch: Dorfweg mit Regen und Nebel |
| L6 | Blutmond mit Kampf | `--messlauf blutmond` | automatisch: Dorfweg in der Blutmondnacht, 120 jagende Zombies (Cloud-Probe: Ø 116 nah, 84 jagend), Figur unverwundbar |
| L7 | Schnelle Fahrt über Chunkgrenzen | – | ungetestet (Fahrzeuge erst M3) |
| **L8** | **Hordennacht (Pflicht, Lord 7.12. 07:07)**: Blutmond, mindestens 100 nahe, aktive Zombies greifen eine Basis an, volle Endoptik (Licht, Schatten, Nebel, Wetter, Gore, VFX, Ragdolls), Gebäude werden dabei zerstört, animierte Fallen arbeiten, Geschütze feuern | fester Spielstand mit Basis, Kamera am Spieler, 3 × 10 min | Szene fehlt noch (Basis, Fallen, Geschütze, Ragdolls kommen später); bis dahin Ersatz: `--messlauf blutmond` (L6) |

| L9 | Durchquerung, Nachladeruckler (Lord 8.12.) | `--messlauf durchquerung --sekunden 300` | automatisch: Sprint 6,5 m/s Dorf → Stadt → fernster Ort (3,6 km), ständig neues Gelände; nach halber Zeit eine automatische Sicherung im Lauf |
| L10 | Hordenstart (Lord 8.12.) | `--messlauf hordenstart --zombies 400 --sekunden 180` | automatisch: Dorfweg am Tag, nach 10 s echter Nachtbeginn (Ruhemodus, Welle 1), dann alle 2 s 50 Jäger über SpawnBlood bis N |
| L11 | Nachtlauf (Lord 8.12.) | `--nachtlauf [--tage 3] [--tagesminuten 20]`, am PC `tools\nachtlauf.ps1` (geplant: `tools\nachtlauf_einrichten.ps1`), Cloud `tools/nachtlauf.sh` | automatisch: Bot spielt die Testwelt (LORD-16, Dorf + Hof) N Spieltage, durchsucht Kisten, kämpft, meldet Feststecken; je Spieltag ein Messlauf über StartMeasure/FinishMeasure (Zeilen in messlaeufe.txt wie L1–L10, ohne CSV), am letzten Tag 22–4 Uhr Hordennacht als eigene Phase; Bericht `tests/results/nachtlauf/<Datum>/NACHTLAUF.md` + `KURZ.txt`, Fehlerberichte gezählt. Cloud: nur Stabilität, FPS nicht aussagekräftig |
| L12 | Ladezeiten (Lord 8.12.) | `--ladezeit` (Testwelt laden, Ergebnis `tests/results/ladezeit_*.md`, Code 0 = im Ziel) | automatisch; außerdem bei jedem Weltstart nach `user://logs/ladezeiten.csv`. **Ziele (Vorschlag):** Start bis Menü ≤ 5 s, Weltaufbau bis spielbar ≤ 20 s, Gelände im Umkreis fertig ≤ 30 s. Über dem Ziel im normalen Spiel → automatischer Fehlerbericht „ladezeit“. Cloud 8.12. (Xeon 2,3 GHz, ohne Grafik): Menü 1,0 s, spielbar 12,9–20,0 s, Gelände 14,5–20,5 s |

**Prüfregel R – keine Nachladeruckler und Freezes (Lord 8.12. 08:40, hart, in jedem Messlauf L1–L11; im normalen Spiel meldet die Fehlerwache Freezes einzeln und Ruckler gebündelt, siehe docs/TESTWERKZEUGE.md):**
- p99,9 ≤ 8,33 ms (120 FPS),
- kein einzelnes Bild über 13,99 ms (zwei Bildbudgets = ein sichtbar verlorenes Bild) → sonst P1 „Ruckler“,
- kein Bild über 33,3 ms → sonst P1 „Freeze“,
- gilt ausdrücklich auch beim Laufen durch die Welt (L9), beim Hordenstart (L10) und beim Speichern. Kaltstart (Laden bis Messbeginn) wird getrennt ausgewiesen und zählt nicht.
- Jeder Messlauf schreibt dazu in `messlaeufe.txt` die Zeile „Ruckler-Prüfung R“ und die zehn längsten Bilder mit Zeitpunkt und Merkmalen; die CSV hat je Bild die Spalte `ursachen`: gc0/gc1/gc2, upload (Gelände), bevoelkerung, takt (Sekundentakt), speichern, shader (Pipeline-Kompilierung), physik (≥ 3 Physikschritte nachgeholt), knoten (≥ 200 Knoten angelegt/entfernt, z. B. Orte), horde (Blutmond-Spawn), gpu (GPU-Zeit über Budget).
- Vorladen beim Weltstart (Lord 8.12. 08:41: Shader/Pipelines, Zombie-Pool, Texturen, Abschnitte) wird über L9/L10 kalt gegen warm (Shader-Cache gelöscht gegen vorhanden) und mit/ohne Vorladen geprüft: Ladezeit, Speicher und Ruckler gegeneinander.

**Ziel L8:** 144 FPS halten, nicht nur im Mittel: p99 ≤ 6,94 ms, 1-%-Low ≥ 144 FPS, keine Sekunde unter 144, längstes Bild ≤ 6,94 ms (echtes Minimum). Ohne Hochskalierung und ohne Frame Generation. Gemessen bei jeder Version, sobald die Szene steht; jede neue Optik- oder Gegner-Stufe muss L8 einhalten.

Erster Lauf nach dem Start = Kaltstart, getrennt ausgewiesen. Ohne Fremdlast (7 Days to Die und andere Spiele geschlossen).

**Messregel VSync (7.12.):** Gemessen wird ohne VSync im exklusiven Vollbild. Mit VSync begrenzt der Monitor (143 Hz) auf genau 6,99 ms je Bild; dann sind Reserve und Ursache von Spitzen nicht erkennbar. Ein Lauf mit VSync zählt nicht für die Freigabe.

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
| 07.12. 05:40 | M2-0.41.0-cp (d17001b) | L1, 3 × 600 s | 144,0 | 135–136 | 6,98 | 28,9–40,1 | **ungültig für die Freigabe:** VSync 143 Hz aktiv. GPU Ø 4,9 ms, KI Ø 0,30, Render-CPU Ø 0,70, VFX Ø 0,02 | tests\results\leistung\2026-12-07_L1 (PC) |
| 07.12. 06:27 | M2-0.41.0-cp (1ccdf6c) | L1, 3 × 600 s, ohne VSync | 201,5–203,1 | 167–169 | 5,53–5,57 | 28,2–30,0 | **p99 erreicht** (Reserve ≈ 1,4 ms), 0 Sekunden unter 143; kein echtes Minimum wegen LP-1 (34 Bilder > 6,99 ms je Lauf). Alle Systeme im Budget: GPU Ø 4,87, KI 0,21, Logik 0,77, Render-CPU 0,66, VFX 0,02. Lauf 1 kein echter Kaltstart (nach Kurzprobe) | tests\results\leistung\2026-12-07_L1b (PC) |
| 07.12. 07:43 | M2-0.41.0-cp (9f341e7) | L2 Stadt, 600 s | 259,4 | 173,5 | 5,34 | 31,4 | p99 erreicht, 0 s unter 143; 65 Bilder > 6,99 ms (GC) | tests\results\leistung\2026-12-07_L2-L6 (PC) |
| 07.12. 07:54 | M2-0.41.0-cp (9f341e7) | L3 Dorf, 600 s | 422,5 | 293,2 | 2,80 | 27,8 | p99 erreicht; 62 Bilder > 6,99 ms (GC) | dto. |
| 07.12. 08:04 | M2-0.41.0-cp (9f341e7) | L4 Wildnis, 600 s | 511,6 | 358,4 | 2,25 | 26,8 | p99 erreicht; 69 Bilder > 6,99 ms (GC) | dto. |
| 07.12. 08:15 | M2-0.41.0-cp (9f341e7) | L5 Regen/Nebel, 600 s | 419,2 | 284,8 | 2,87 | 31,9 | p99 erreicht; 61 Bilder > 6,99 ms (GC) | dto. |
| 07.12. 08:26 | M2-0.41.0-cp (9f341e7) | L6 Blutmond (Ø 114 nah, 45 jagend), 600 s | 350,0 | 227,5 | 3,82 | 27,8 | p99 erreicht, GPU p99 3,70, KI p99 0,41; 71 Bilder > 6,99 ms (GC) | dto. |
| 07.12. 08:47 | 0.41 + TA grj5i0 (568ccae) | L6 Blutmond, Grafik Hoch, 600 s | 266,1 | 108,0 | 8,67 | 22,9 | **unterschritten** (3.121 Bilder > 6,99 ms, GPU p99 7,97) – Rückschritt durch grj5i0 | tests\results\leistung\2026-12-07_L6max (PC) |
| 07.12. 08:58 | 0.41 + TA grj5i0 (568ccae) | L6 Blutmond, Endgrafik-Last max, 600 s | 66,7 | 22,9 | 40,30 | 53,0 | **unterschritten** (594 s unter 143), GPU Ø 14,9 / p99 40,2, Draw Calls 2.115 | dto. |
| 07.12. 09:18 | 0.41 + TA 82d031a | Kosten je Effekt, Blutmond 180 s | – | – | – | – | GPU Ø: Hoch 3,49; ohne SSIL −0,30, ohne Scans −0,47, ohne Nebel −0,01. Max 12,32; ohne Punktschatten −6,79 (p99 −17,5), ohne Punktlichter −7,08, ohne SSIL −1,09, ohne Nebel −0,68, ohne SSR −0,18 | tests\results\leistung\2026-12-07_Effekte (PC) |
| 08.12. 08:20 | 0.42 (90b8df0a) | L8-Ersatz Blutmond, 150 Jäger, 600 s | 351,0 | 223,1 | 4,35 | 19,7 | erreicht, 0 s unter 143, GC-Spitzen weg (alloc Ø 1,3 KB), GPU p99 4,29, KI p99 0,44 | tests\results\leistung\2026-12-08_L8 (PC) |
| 08.12. | 0.42 (90b8df0a) | Blutmond 250 Jäger, 180 s | 309,7 | 175,0 | 5,62 | 9,4 | erreicht, 0 s unter 143, GPU p99 5,56, KI p99 0,70 | dto. |
| 08.12. | 0.42 (90b8df0a) | Blutmond 400 Jäger, 180 s | 268,8 | 133,3 | 7,36 | 11,3 | **unterschritten** (14 s unter 143), GPU p99 7,31 | dto. |
| 08.12. | 0.42 (90b8df0a) | Blutmond 600 Jäger, 180 s | 235,0 | 102,1 | 9,61 | 13,8 | **unterschritten** (63 s unter 143), GPU p99 9,56, KI p99 2,44 | dto. |

**Messregeln PC (Stand 9.12.):**
- Freigaben gelten nur mit Release-Export (`builds\LordSurvival.exe`). Debug-Werte sind höchstens ein früher Hinweis (Debug erzeugte die LP-13-Freezes).
- Lords PC: einmal am Tag ein gebündelter Tageslauf (Lord 9.12. 13:42) plus der tägliche 3-Uhr-Nachtlauf (Testwerkzeuge, Release) als Regelmessung. Einzelmessungen nur bei echtem P1-Notfall. Alle PC-Jobs stehen im Belegungsplan `lordsurvival/leistung/PC_BELEGUNG.md` (führt der Leistungsprüfer); während eines Messlaufs läuft nichts anderes.
- Ein Lauf ist ungültig, wenn die Kopfzeile „Minimized“ zeigt (Fokusverlust z. B. durch Browser oder Launcher). Während des Laufs keine Hintergrundabfragen (Prozesslisten je Sekunde erzeugten Schein-Freezes).
- Lese-Regel: `wand_ms` und `haupt_cpu` stehen im Ereignisbild, Godots Bildzeit erst im Folgebild.
- Shader-/Optik-Änderung an Flächen, die überall sichtbar sind (Gelände, Straße): A/B gegen main, Stadt 120 s, je 2 Läufe abwechselnd, Grenze **+0,05 ms GPU** im Mittel, sonst Nachbesserung.
- Cloud-Belege (headless) genügen für reine CPU-/KI-Änderungen mit großem Abstand zum Budget und für Belegung je Bild (`alloc_kb`).

**Budget je Großbau (8.12., POI-Bauer 3):** nah < 40 m ≤ 120.000 Dreiecke / 60 Draw Calls (Fenster und Möbel als MultiMesh), 40–150 m Innenleben aus und ≤ 25.000 / 15, > 150 m Fassaden-LOD ≤ 5.000 / 4. Alle POIs eines Ortes ≤ 600 Draw Calls (Gesamtbild 1.500). Kleinteile ohne Sonnenschatten, 0 B Belegung je Bild, `visibility_range` statt Skript.

## Befunde

| Nr | Befund | Prio | An | Stand |
|---|---|---|---|---|
| LP-1 | Speicherbereinigung Gen1 alle ≈ 34 s: Bildspitzen 20–30 ms (je Lauf 17–18), verletzt „Max ≤ 6,99 ms“ und GC-Grenze 3 ms. Jede Spitze fällt mit einer GC-Sammlung zusammen, alle anderen Systeme normal. Belegung nur ≈ 2 KB je Bild (p99 8 KB), kein Schub vor der Spitze → teuer ist die Sammlung selbst (viel überlebender/verwiesener Speicher), nicht die Menge. GC-Versuch (Gen0-Puffer, nicht nebenläufige GC) läuft | P1 | Spiel-Thread, Code-QS | offen |
| LP-2 | Hochlauf: Einzelbilder 28–40 ms bei Bild 1100–1500 und 12000–12300, 10–15 ms bei Bild ≈ 500 und ≈ 1800 (Gelände-Uploads 3, Warteschlange 3–6) | P2 | Spiel-Thread | offen |
| LP-3 | Messung selbst: Godot-Monitor `TimeProcess` als „Logik“ untauglich, Klang im Spiel nicht eingebunden (0 ms) → Werkzeug korrigiert | – | Leistungsprüfer | erledigt (L1b) |
| LP-4 | Klang läuft im Spiel noch nicht (AudioHub nur in der UI-Vorschau). Budget 0,3 ms ist ungeprüft, bis der Sound-Designer einbindet | P2 | Sound-Designer | offen |
| LP-5 | Ursache der GC-Ruckler eingegrenzt (Speicherprofil Cloud, 7.12.): (a) Belegung je Bild aus Godot-Hüllen: `StringName` aus Text je Aufruf, `PhysicsRayQueryParameters3D.Create` je Strahl (Main.cs, ~10 Stellen), jede neue Godot-Hülle legt zusätzlich einen `WeakReference` im Disposables-Tracker an; Lambda `Effects.RemoveAll(e => …)` (Survival.cs:84), Kompass `OrderBy`/LINQ je Bild (CompassMark), `Vector2[]` per `Append`. (b) Die Pause selbst ist teuer, weil die Szene ≈ 46.000 Knoten / 85.000 Objekte hat → ≈ 170.000 GC-Handles, die jede Sammlung durchgeht. Abhilfe ohne Qualitätsverlust: StringName/Abfrage-Objekte einmal anlegen und wiederverwenden, keine LINQ/Lambdas je Bild, Knoten zusammenfassen (Server-RIDs statt Knoten für statische Teile) | P1 | Spiel-Thread | offen |
| LP-6 | Beim Laufen durch die Welt steigt die Belegung je Bild auf p99 42–90 KB (Pflichttest im Stand: 8 KB) → GC Gen1 alle ≈ 10 s, Spitzen 17–32 ms in allen Szenen L2–L6. Vermutlich Nachladen (Gelände, Gras, Bauteile) im Hauptfaden | P1 | Spiel-Thread | offen |
| LP-7 | Godot-Physikschritt p99 11,9 ms (Wildnis) und 12,9 ms (Blutmond), Physik-Skripte ≈ 0: prüfen, ob echte Arbeit (Spieler-Körper, Kollisionsaufbau beim Nachladen) oder Messrauschen | P2 | Leistungsprüfer | offen |
| LP-8 | TA-Stand grj5i0 verschlechtert Grafik Hoch (Blutmond p99 3,82 → 8,67 ms, Kurzläufe −20–30 %); Endgrafik-Last max: GPU Ø 14,9 ms (Budget 6,99), 16 Punktlichter mit Würfelschatten verdoppeln die Draw Calls. Einzelschalter je Effekt angefragt | P1 | Technical Artist | offen |
| LP-9 | Horden-Obergrenze 0.42, Grafik Hoch: bis 250 Jäger hält jede Sekunde 143+, ab 400 nicht (GPU p99 +≈1,1 ms je 100 Jäger, KI ab 600 über p99 1,8). AliveMax bleibt 150 (Ober-QS 8.12.), 250 erst nach LP-9 mit Endgrafik-Last (TA) und neuem Zombie-Satz, weil die GPU im Planbudget überbucht ist. Hebel ohne Qualitätsverlust: Schatten ferner Zombies (LOD2) aus, frühere LOD-Grenze im Gedränge | P2 | Gegner-KI, TA | offen |
| LP-10 | ZombieCpuBenchmark schwankt in der Cloud (Einzelwert p99 bis 2,5 ms, sonst 0,5–0,9) → main könnte zufällig rot werden (Ober-QS 8.12.). Behoben: Szenario dreimal frisch, Urteil über den Median der p99-Werte, alle drei im Bericht | P2 | Leistungsprüfer | behoben (Median aus 3) |

| LP-17 | Startruckler 7–9 s nach Spielstart in allen PC-Läufen 9.12. (gc1/upload/physik, einmal 222 ms Wanduhr). Behoben auf main 81d607c3: Gelände der Sichtweite im Ladebild hochgeladen, Gras + volle GC im Ladebild, 3 s Physik-Kappe (Ladezeit 21 → 24,8 s). Endbeleg PC (Release): kein Startbild > 13,99 ms, keine sichtbare Physik-Zeitlupe | P1 | Spiel-Thread | Cloud frei, PC-Beleg Tageslauf 10.12. |
| LP-18 | Blocknetz-Punkte unkomprimiert (44 Byte: Position, Normale, Farbe, UV2). Godot-Attributkompression spart VRAM und Upload ohne Optikverlust; Beleg: Fugen wandern nicht (Vorher/Nachher-Bild) und SeedDeterminism-Hash unverändert | P2 | Block-Designer | offen |
