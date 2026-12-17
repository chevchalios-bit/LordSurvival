# QS Prio A – Fensterfamilie heil: MUSTER, Runde 2 (17.12., Master v19 Kap. 04d/13d)

Stand: nur Muster, **nicht ausgerollt**, keine Note (Noten erst nach Spielbild).
Bild: `bilder_prio_a/fenster_muster.jpg` (Blender Cycles mit nachgestellten Spiel-Materialien, **kein Spielbild**).
Muster-GLBs: `bilder_prio_a/fenster_muster_glb/` (16 Stück, außerhalb von `game/`, das Spiel lädt sie nicht).
Generator: `tools/blockbau/p46_fenster_muster.py <ordner>`, Bild: `p46_fenster_muster_tafel.py <ziel.jpg> <arbeitsordner>`.

## Muster
| ID | Inhalt | Lagen |
|---|---|---|
| ls_block_fenster_pvc_einfluegel_1x1 | gebraucht, vergilbt-weiß (bestehende ID) | ohne, _mitte, _vorn, _hinten |
| ls_block_fenster_pvc_einfluegel_1x1_v2 | dazu Gardinenrest und Aufkleber (**neue ID**) | alle vier |
| ls_block_fenster_holz_sprossen_1x1 | gebraucht, Holz (bestehende ID) | alle vier |
| ..._braun, ..._anthrazit (PVC einflügelig und Holz Sprossen) | Farbvarianten (**neue IDs**) | nur ohne Suffix |

Neue IDs stehen nicht im Index.

## Holz gegen PVC
| | PVC | Holz |
|---|---|---|
| Fläche | glatte Kammerprofile, weiche Vergrauung | Maserung durch den Lack (Farbe und Relief), abgeplatzter Lack |
| Kanten | schräge Glasleiste und Fase | Rundstab am Blendrahmen und Flügel, Wetterschenkel unten |
| Am Glas | graue Dichtung | Kittfase (bei braun/anthrazit mitgestrichen) |

Unverändert aus p22/p25: Maße, Flügel, Öffnungsclips, Griff innen, Drehkipp-Lager, Innenfensterbank, Innenfutter, Laibungs-Slot, Sprossen, Sohlbankform.
Dazu in allen Mustern: Schmutz in den unteren Ecken, Spinnwebe oben (auch Lage _vorn, dort fast flach auf der Rahmenecke, in der Zelle).

## Leistung (P), je 1x1-Fenster, Stufe 0
| | Dreiecke | Flächen |
|---|---|---|
| alt, eingecheckt (PVC einflügelig / Holz Sprossen) | 816 / 860 | 14 / 14 |
| neu PVC / PVC v2 / Holz | 696 / 1194 / 856 | 15 / 17 / 17 |

Dazu je Fenster 2 Decals (Ausblendung ab 30 m). FPS nicht gemessen.

## 20 m vor Klinker (Helligkeit 0–255, aus der Vorschau)
| | Fensterzelle Mittel | helle Teile (P90) | Klinker Mittel / P90 |
|---|---|---|---|
| alt | 77 | 127 | 81 / 90 |
| neu vergilbt-weiß | 54 | 100 | 81 / 90 |
| braun | 41 | 70 | 82 / 91 |
| anthrazit | 40 | 69 | 82 / 91 |

Braun und anthrazit sind nirgends heller als die Wand. Beim Standard liegen die Rahmen (P90) weiter etwas über den hellen Steinen, die Zelle im Mittel darunter. Klinker ist nachgestellt; im Spiel **offen**.

## Prüfung
- `vorab_pruefung.py` auf den Muster-Ordner: 0 Fehler, 32 Hinweise (schwenkraum_m fehlt wie bisher, Überstand bis 0,05 m durch die Sohlbank, nur Zustand heil).
- `dotnet build -c Debug` in `game/`: 0 Fehler.
- Codezeile `WandsetStein.cs` (Fahnen auf Klinker bei Marker `ls_fahnen`): Test "Sturz-Laibung" in `NeueBloeckeTest` um Gegenprobe ergänzt, headless grün (ohne Marker keine Fahnen, mit Marker zwei).
- **Die ganze Klasse `NeueBloeckeTest` ist nicht durchgelaufen**: nach 580 s abgebrochen, noch bei einem früheren Test, der alle Blöcke lädt. Dabei viele Ladefehler (u. a. `bb3/tex/pbr_lack_nor.jpg` und `_orm.jpg` fehlen). Für den gezielten Lauf war vorübergehend ein Namensfilter im Test, danach entfernt. Volle Suite nicht gelaufen.
- Nicht geprüft: ob Godot den Leerknoten `ls_fahnen` aus den Muster-GLBs so importiert (Muster liegen nicht in `game/`).

## Gefunden (betrifft alle heutigen Fenster)
Das Scheibenbild hatte planare UVs in Metern (v negativ), der Glas-Shader liest mit `repeat_disable`. Im Spiel wird deshalb nur der geklemmte Rand gelesen. Aus Code und UV-Rechnung abgeleitet, nicht im Spiel nachgemessen. Im Muster sind die UVs je Scheibe 0..1; beim Ausrollen mitnehmen.

## Offen / Schwächen
- Nichts im Spiel angesehen: Import, Glas über Gardine, Masken in der Ferne (Spinnwebe und Gardinenlöcher werden durch Mipmaps vermutlich dünner oder dichter), Öffnen mit Gardine, Decals.
- Im Bild: Lochmuster der Gardine sehr regelmäßig, die Lücke wirkt wie ausgeschnitten; abgeplatzter Lack liest sich nah eher wie Flecken/Dellen; Maserung an den Profilen wirkt teils wie Rillen; Eckschmutz aus 5 m kaum zu sehen; Rollschicht beim Holzfenster fast unverändert.
- Spinnwebe bei Lage _vorn nur per Maßprüfung, nicht im Bild.
- Kein Echtfoto, kein 7-Days-Vergleich.
- Beim Ausrollen: neue IDs in den Index, Farben mit allen Lagen, übrige Größen und Zustände, Flächenzahl (14–17) im Blick behalten.
