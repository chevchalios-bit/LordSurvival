# Frametime Release: Ausrüstungsfenster (Taste P)

Gemessen 17.12.2026 ca. 14:00 auf Lords PC, Stand `099734c6b` (claude/project-thread-l4g90t), Master v19 Kap. 12a/13d.

## Aufbau
- Godot-4.7.2-Release-Vorlage (OS.IsDebugBuild = false), C# mit `dotnet publish -c ExportRelease` aus `099734c6b`.
- **Kein frischer Export:** Assets aus dem vorhandenen `builds\LordSurvival.pck` vom 15.12.2026. Die 13 danach hinzugekommenen Symbole in `assets/ui/icons` (batterie, fahrzeug, feder, flinte, geschoss, huelse, kanister, kristall, lauf, magazin, pulver, rad, sturmgewehr) fehlen darin. Im Messbild ist der Munitionsplatz ohne Bild.
- 2560x1440, exklusives Vollbild (Viewport 1920x1080, 3D-Skala 1), VSync aus, MaxFps 0, Grafik "Hoch (Referenz)", nicht `--grafik-max`.
- RTX 4080, i5-13600KF. Seed LORD-16 (kein Stresstest), 148 Zombies aktiv, Chunk-Warteschlange 0.
- Eigene Einstellungen und Speicherstände (APPDATA umgeleitet), also Standardeinstellungen, nicht Lords. Lauf 1 ohne Shader-Cache, Lauf 2 direkt danach mit dem Cache aus Lauf 1.
- Temporäre Messänderung, nicht committet: `src/Tests/FensterFpsTemp.cs` (Schalter `--fensterfps`) und eine Zeile in `Main._Ready`. Taste P per `Input.ParseInputEvent` im eigenen Spiel. Je Phase 10 s.

## Frametime (ms)
| Lauf | Phase | Bilder | Mittel | FPS | p99 | p99,9 | max | > 13,99 ms |
|---|---|---|---|---|---|---|---|---|
| 1 | ohne Fenster | 3124 | 3,202 | 312 | 3,778 | 4,823 | 60,215 | 1 |
| 1 | mit Fenster | 3167 | 3,158 | 317 | 3,629 | 3,830 | 7,301 | 0 |
| 1 | wieder ohne | 3233 | 3,094 | 323 | 3,587 | 3,746 | 5,511 | 0 |
| 2 | ohne Fenster | 3201 | 3,124 | 320 | 3,660 | 4,253 | 6,906 | 0 |
| 2 | mit Fenster | 3157 | 3,168 | 316 | 3,644 | 3,875 | 4,252 | 0 |
| 2 | wieder ohne | 3191 | 3,134 | 319 | 3,627 | 3,755 | 3,921 | 0 |

## Öffnen (längstes der ersten 30 Bilder nach P)
| Lauf 1 (ohne Shader-Cache) | Lauf 2 (mit Cache) |
|---|---|
| **1180,3 ms** | **22,0 ms** |

Beide Werte liegen über der Grenze von 13,99 ms (Prüfregel R). Die Ursache ist nicht untersucht; dass der fehlende Shader-Cache den großen Wert erklärt, ist nur eine Vermutung.

## Belegung je Bild (Hauptfaden)
| Lauf | Phase | p50 | Mittel | max | GC Gen0/1/2 |
|---|---|---|---|---|---|
| 1 | ohne Fenster | 256 B | 5212 B | 14746040 B (einmalig) | 0/0/0 |
| 1 | mit Fenster | 256 B | 455 B | 4400 B | 0/0/0 |
| 2 | ohne Fenster | 256 B | 451 B | 3376 B | 0/0/0 |
| 2 | mit Fenster | 256 B | 454 B | 4480 B | 0/0/0 |

Die Messschleife selbst (await je Bild) zählt mit; ihr Anteil ist nicht getrennt gemessen. Ein Nachweis für oder gegen "0 B je Bild" ist das daher nicht; ohne und mit Fenster sind aber praktisch gleich.

## GPU / Zeichenaufrufe (Lauf 2)
| Phase | GPU | Render-CPU | Draw Calls |
|---|---|---|---|
| ohne Fenster | 3,071 ms | 0,805 ms | 1229 |
| mit Fenster | 3,116 ms | 0,941 ms | 1703 |

## Ergebnis
Offen kostet das Fenster im Dauerbetrieb nichts Messbares bei der Bildzeit (rund 3,1 bis 3,2 ms mit und ohne), bei etwa 475 Draw Calls und 0,14 ms Render-CPU mehr. Auffällig ist nur das Öffnen.

## Nicht gemessen
Endgrafik (`--grafik-max`), Blutmond/Hordennacht, frischer Release-Export mit aktuellen Assets, zweites Öffnen im selben Lauf, Lords eigene Grafikeinstellungen.

## Nachmessung 17.12. ca. 18:25, Stand `d00550e02` (gepoolt und vorgewärmt)

Frischer Release-Export (`--export-release`, pck 2,29 GB, frischer Checkout in eigenem Mess-Worktree auf E:, Import-Cache aus `game/.godot` kopiert, Import 210 s ohne ERROR-Zeile). Gleicher PC (RTX 4080), 2560x1440 exklusiv, VSync aus, Seed LORD-16, eigenes leeres APPDATA. Lauf 1 ohne Spiel-Shader-Cache, Lauf 2 direkt danach mit Cache (der Treiber-Cache von NVIDIA wurde nicht geleert). 30 s Vorlauf, dann P auf/zu/auf/zu in einem Lauf. Temporäre Messklasse `FensterFpsTemp`, nicht committet. Je ein Lauf.

### Öffnen (längstes der ersten 30 Bilder nach P, ms), Ziel <= 13,99
| Lauf | 1. Öffnen | 2. Öffnen |
|---|---|---|
| 1 ohne Shader-Cache | **14,08** (1 Bild darüber) | 12,20 |
| 2 mit Shader-Cache | **14,47** (1 Bild darüber) | 7,36 |

Schließen: 4,6 bis 6,5 ms.

### Dauerbetrieb (je 10 s)
| Lauf | Phase | Mittel | p99 | max | > 13,99 | Draw Calls |
|---|---|---|---|---|---|---|
| 1 | ohne | 3,07 | 3,54 | 4,06 | 0 | 1219 |
| 1 | mit | 3,12 | 3,60 | 5,90 | 0 | 1704 |
| 2 | ohne | 3,05 | 3,50 | 3,68 | 0 | 1218 |
| 2 | mit | 3,09 | 3,58 | 5,71 | 0 | 1700 |

Belegung je Bild (Hauptfaden, Messschleife zählt mit): ohne 445 bis 447 B, mit 449 bis 450 B.

### Ergebnis
Gegenüber `099734c6b` (1180,3 ms ohne Cache, 22,0 ms mit Cache) fast am Ziel. Das **erste Öffnen liegt mit 14,1 bis 14,5 ms noch knapp (0,1 bis 0,5 ms) über 13,99 ms**, das zweite darunter.

### Beifund (nicht untersucht)
Im Release-Export laden die drei Kistenmodelle `kiste_holz_intakt|abgenutzt|offen.glb` nicht (`No loader found for resource` für ihre jpg-Texturen, Ersatzkasten). Ob das am kopierten Import-Cache liegt oder auch in Lords Build passiert, ist offen (vgl. UEBERGABE, Technikfallen: alter `.godot`-Cache).

### Nicht gemessen
`--grafik-max`, Hordennacht, Lords eigene Grafikeinstellungen.

## Nachmessung 17.12. ca. 19:50, Stand `172fc3821` (Fenster füllt über 2 Bilder)

Release-Export aus demselben Mess-Worktree (pck 2,34 GB). Vorher alle GLB-Importe und die Holzkisten-Importe im Mess-Worktree verworfen und neu importiert (15 Kisten-JPG vorhanden, Export ohne ERROR-Zeile). Gleicher PC (RTX 4080), 2560x1440 exklusiv, VSync aus, Seed LORD-16, Messklasse unverändert (`FensterFpsTemp`, nicht committet). Zwei Paare: je Lauf 1 mit neuem APPDATA (ohne Spiel-Shader-Cache), Lauf 2 direkt danach mit dessen Cache; der NVIDIA-Treiber-Cache wurde nicht geleert. Vor und nach jedem Lauf lief kein fremdes Godot, Blender oder 7 Days.

### Öffnen (längstes der ersten 30 Bilder nach P, ms), Ziel <= 13,99
| Lauf | 1. Öffnen | 2. Öffnen |
|---|---|---|
| A1 ohne Shader-Cache | 12,10 | 10,38 |
| A2 mit Shader-Cache | 12,54 | 9,95 |
| B1 ohne Shader-Cache | 12,14 | 10,55 |
| B2 mit Shader-Cache | 12,10 | 10,22 |

Alle acht Öffnungen unter 13,99 ms (0 Bilder darüber). Das zweite Bild nach P kostet 4,7 bis 5,8 ms. Schließen: 4,4 bis 6,6 ms.

### Dauerbetrieb (je 10 s, vier Läufe)
| Phase | Mittel | p99 | max | > 13,99 | Draw Calls |
|---|---|---|---|---|---|
| ohne Fenster | 3,03 bis 3,12 | 3,47 bis 3,61 | 3,63 bis 13,22 | 0 | 1211 bis 1228 |
| mit Fenster | 3,07 bis 3,16 | 3,52 bis 3,64 | 3,70 bis 10,81 | 0 | 1698 bis 1711 |

Belegung je Bild (Hauptfaden, Messschleife zählt mit): 446 bis 453 B; die Phase "ohne" nach dem ersten Schließen hatte in A1 und B2 1385 B im Mittel (Ursache nicht untersucht), in A2 und B1 446 B.

### Ergebnis
Prüfregel R ist für das Öffnen in dieser Messung erfüllt: vorher (`d00550e02`, erstes Öffnen) 14,08 / 14,47 ms, jetzt 12,10 bis 12,54 ms. Der frühere Ladefehler der Holzkisten trat nicht mehr auf (keine "No loader"-Zeile); er kam vom kopierten Import-Cache im Mess-Worktree.

### Nicht gemessen
`--grafik-max`, Hordennacht, Lords eigene Grafikeinstellungen.
