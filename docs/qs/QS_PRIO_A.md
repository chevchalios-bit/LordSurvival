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

---

# QS Prio A – dünne Wandsets Holz und Wellblech, 4 cm: MUSTER (17.12., Master v19 Kap. 04d/13d)

Stand: nur Muster, **nicht ausgerollt**, keine Note, nicht „fertig“. Index und Spielcode unverändert.
Bild: `bilder_prio_a/wandset_muster.jpg` (Blender Cycles, **kein Spielbild**). Muster-GLBs: `bilder_prio_a/wandset_muster_glb/` (außerhalb von `game/`).
Generator: `python tools/blockbau/p47_wandset_duenn_muster.py <glb-ordner> --tafel <ziel.jpg> <arbeitsordner>`.

## Bestand und was beibehalten ist
- Alte Sets `ls_block_wandset_holz_*` / `_wellblech_*` (1 m tief, `_neue_bloecke/welle34_wandsets`, Generatoren p18/p21) sind zurückgezogen und nicht im Index. ID-Schema, Raster 1x1 und Charakter übernommen: Holz braune Stülpschalung mit Ständerwerk, Nägeln, Ästen; Blech verzinkte Welle mit 13 Wellen je Meter, Schraubenrost, Eckwinkel; `ende` = oberer Abschluss mit Blechabdeckung wie im alten Holz/Wellblech-Set (beim Klinker ist „Ende“ das Wandende).
- **Abweichung:** Tiefe 4 cm statt 1 m (Lord-Regel). Die Wand sitzt bündig an der Außenfläche (z 0,46–0,50); Lagen `_mitte`/`_hinten` gibt es noch nicht.
- Neu als Handschrift: Reste von Scheunenrot, ein helles Flickbrett (`halb_unten`), ein rostrotes Flickblech (`halb_unten`).

## Muster (je Material)
`voll` (heil = gebraucht, verwittert, beschaedigt, zerstoert), `halb_unten`, `viertel_ul`, `ecke`, `ende`, `sockel`, `giebel_links`, `sturz` (nur heil). Holz: 8 Bretter auf Ständern, Riegeln, Strebe. Blech: Welle 18 mm auf 3 C-Riegeln mit Windband.

## A / G / M
- A: Haut und Unterkonstruktion als echte Geometrie, Innenseite sichtbar, Kollision `-colonly`, alle Teile und Trümmer in der Zelle.
- G: Holz 208–1548, Wellblech 420–3896 Dreiecke je Block (Grenze 8000).
- M: je Art und Zustand ein Atlas-Material, 6 Seiten-Slots. Eigene Texturen (numpy); Maserungsdetail aus ambientCG Planks037A (CC0), Sockel ambientCG Concrete034 (CC0). Keine Alpha-Blend-Flächen.

## P – Leistung
Nicht im Spiel gemessen. 6 Surfaces und 1 Material je Block. Die Muster betten den Atlas je GLB ein (zusammen 16 MB); beim Ausrollen Texturen gemeinsam ablegen (`EXTERN_TEX`).

## Prüfung
- `vorab_pruefung.py`: 0 Fehler, 16 Hinweise (14 x nur Zustand heil, 2 x Texeldichte knapp unter 200 bei einfarbigen Kleinflächen).
- `uv_pruefung.py`: 20 von 22 melden „Dichte schwankt“. Vermutete Ursache: der Prüfer vergleicht UV-Einheiten, der Atlas ist nicht quadratisch, die einfarbigen Streifen und senkrechten Eckbretter liegen anders. Nicht Fläche für Fläche nachgewiesen; vor dem Ausrollen klären.

## Offen und Schwächen im Bild
- Nichts in Godot geprüft (Import, Mipmaps im Atlas, Kollision, Fernwirkung). Kein Echtfoto, kein 7-Days-Vergleich.
- Wiederholung alle 1 m gut zu sehen (Maserung, rote Reste, Rostflecken): Varianten `_v2`–`_v4` fehlen.
- Holz: Maserung wirkt wellig und etwas künstlich; Eckbrett streifig.
- Blech: heil und verwittert liegen nah beieinander; Rost in der 5-m-Ansicht schwach; Flickblech wirkt wie ein Aufkleber; Zerstört zeigt freistehende Riegel.
- Sockelbeton wirkt eher wie Stoff oder Putz als wie Beton.
- Giebel nur `links` (Bild: rechte Seite gespiegelt nur für die Vorschau); Schadenszustände nur am Vollstück.
