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