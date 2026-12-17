# QS Prio A – Fensterfamilie heil: MUSTER (17.12., Master v19 Kap. 04d/13d)

Stand: nur Muster, **nicht ausgerollt**, keine Note (Noten erst nach Spielbild).
Bild: `bilder_prio_a/fenster_muster.jpg` (Blender Cycles mit nachgestellten Spiel-Materialien, **kein Spielbild**).
Muster-GLBs: `bilder_prio_a/fenster_muster_glb/` (liegen außerhalb von `game/`, das Spiel lädt sie nicht).
Generator: `tools/blockbau/p46_fenster_muster.py <ordner>`, Bild: `p46_fenster_muster_tafel.py <ziel.jpg> <arbeitsordner>`.

## Muster
| ID (je Lagen ohne Suffix, _mitte, _vorn, _hinten) | Inhalt |
|---|---|
| ls_block_fenster_pvc_einfluegel_1x1 | gebraucht (bestehende ID) |
| ls_block_fenster_pvc_einfluegel_1x1_v2 | wie oben plus Gardinenrest und Aufkleber (**neue ID**, nicht im Index) |
| ls_block_fenster_holz_sprossen_1x1 | gebraucht, abgeplatzter Lack (bestehende ID) |

## Merkmale des Originals (behalten) und neu
| Merkmal | Stand |
|---|---|
| Blendrahmen, Flügel, Gehrungen, Maße, Öffnungsclips | unverändert (p22/p25) |
| Griff innen, Drehkipp-Lager, Innenfensterbank, Innenfutter, Laibungs-Slot | unverändert |
| Sprossen 2x2 (Holz), Rollschicht-Sohlbank (Holz), Alu-Sohlbank (PVC) | unverändert in Form |
| Rahmenfarbe | war helles Weiß, jetzt vergilbtes, fleckiges Grauweiß |
| Dichtung | vergilbt, neu rund um jede Scheibe |
| Schmutz | untere Glas- und Flügelecken, Sohlbank mit Läufern und Wasserflecken |
| Spinnwebe | eine obere Laibungsecke (Maske), nicht bei Lage _vorn (dort keine Laibung davor) |
| Schmutzfahnen unter der Sohlbank | Decal aus dem Spiel, jetzt auch auf Klinker bei Marker `ls_fahnen` |

## Leistung (P), je 1x1-Fenster, Stufe 0
| | Dreiecke | Flächen |
|---|---|---|
| alt, eingecheckt (PVC einflügelig / Holz Sprossen) | 816 / 860 | 14 / 14 |
| neu PVC / PVC v2 / Holz | 720 / 1138 / 762 | 15 / 17 / 15 |

Dazu je Fenster 2 Decals (Ausblendung ab 30 m). FPS nicht gemessen. Die eingecheckten Alt-GLBs stammen von vor der Fasen-Sparregel in `glbbau.py`, deshalb hat das Neue trotz Zusatzteilen teils weniger Dreiecke.

## Prüfung
- `vorab_pruefung.py` auf den Muster-Ordner: 0 Fehler, 20 Hinweise (schwenkraum_m fehlt wie bisher, Überstand bis 0,05 m durch die Sohlbank, nur Zustand heil).
- Masken nur mit Alpha-Scissor, Glasname `ls_fensterglas*` unverändert, eigene Texturen plus CC0 (Concrete034, Plaster001).

## Gefunden (betrifft alle heutigen Fenster)
Das Scheibenbild hatte planare UVs in Metern (v negativ), der Glas-Shader liest mit `repeat_disable`. Im Spiel wird deshalb nur der geklemmte Rand gelesen und der Randschmutz liegt auf der ganzen Scheibe. Aus Code und UV-Rechnung abgeleitet, nicht im Spiel nachgemessen. Im Muster sind die UVs je Scheibe 0..1; beim Ausrollen mitnehmen.

## 20 m vor Klinker (Helligkeit 0–255, aus der Vorschau)
| | Fensterzelle Mittel | helle Teile (P90) | Klinker Mittel / P90 |
|---|---|---|---|
| alt | 80 | 127 | 90 / 101 |
| neu | 55 | 96 | 90 / 101 |

Die Fensterzelle ist insgesamt dunkler als die Wand, die hellsten Teile (Rahmen) liegen etwa auf Höhe der helleren Steine. Der Klinker ist in der Vorschau nachgestellt und heller als im Spielbild vom Lauf 16.12. (dort Mittel etwa 70). Ob der Rahmen im Spiel wirklich nicht heller wirkt, ist **offen**.

## Offen / nicht im Spiel geprüft
- Nichts in Godot geprüft: Import, Glas über Gardine, Masken in der Ferne (Spinnwebe und Gitterspitze werden durch Mipmaps vermutlich dünner oder verschwinden), Öffnen mit Gardine am Flügel, Decals.
- Die eine Code-Zeile in `game/src/World/WandsetStein.cs` ist **nicht kompiliert und hat keinen Test**. Sie wirkt nur beim Zusammensetzen einer Wandgruppe; einzeln gesetzte Fenster bekommen keine Fahnen.
- Vorschau-Schmutzfahnen und Klinker sind Nachbauten.
- Kein Echtfoto und kein 7-Days-Vergleich daneben.
- Schwächen im Bild: Holz und PVC haben ähnliche Farbtöne; der Schmutz in den Ecken ist aus 5 m kaum zu sehen; die Gardine liest sich im Schatten dunkel; Aufkleberschrift nur aus der Nähe lesbar; die Rollschicht beim Holzfenster hat fast keine neuen Spuren.
- Beim Ausrollen: Variante _v2 in den Index, Zustände und übrige Größen, Flächenzahl (14–17 je Fenster) im Blick behalten.
