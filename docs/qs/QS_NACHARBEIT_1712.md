# QS – Nacharbeit Stahlblende, Dachrinnen, Glasvordach (17.12., Master v19 Kap. 13d)

Anlass: Befunde in `QS_LAUF_1612.md` (BB1). Gleiche IDs, Ursprung, Front +Z, `-colonly`. Bilder in `bilder_nacharbeit_1712/`: **Blender-Vorschau, keine Spielbilder**. Keine Noten, die gibt es erst nach dem Spielbild.

## Was geändert ist
| Familie | Generator | GLB | Änderung |
|---|---|---|---|
| Stahlblende | `p43_pfeiler_blende.py` | 20 (`bb1/pfeiler_blende`) | Altes dunkles Blau-Anthrazit, leicht aufgehellt, mit Lackstruktur, Staub und Läufern. Heil: gebraucht, kaum Rost; Abplatzer und Rostfahnen erst ab verwittert zunehmend (Runde 2). Halter hängen an einer Tragschiene; „zerstört“ hat Kragarme mit Wandplatten (bis z = 0), jedes Reststück ist an Halter und Schraube befestigt. |
| Dachrinnen | `p41_dachrinne.py` | 56 Rinnen + 4 `fallrohr_kastenrinne_ablauf` | Ab beschädigt: 3–4× tiefere Dellen, scharfer Knick, gezackte Risse mit dunklen Kanten (Wulst reißt mit), unregelmäßigen, ausfransenden Rostflecken in gedecktem Braun an Dellen und Unterkante (MASK-Karte, keine Mischung; Runde 2). Patina mit dunklen Ablaufbahnen und hellen Oxidflecken (auch heil/verwittert, außer Rundrinnen heil/verwittert: unverändert). |
| Vordach Glas | `p44_vordach.py` | 8 (`bb1/vordach`) | Zugstangen an beiden Enden mit Wandlasche (beschädigt: rechts geknickt; zerstört: links trägt das abgeklappte Feld, rechts Stumpf). Scheibe als eine Fläche je Feld, Material `ls_fensterglas_vordach_*` (bekommt `fensterglas.gdshader`). Flache dunkle Traufschiene statt gesprenkelter Rinne; Konsolen und Träger dunkel. |

Wellblech, Markise, Eckpfeiler und die übrigen Fallrohre sind byte-gleich geblieben. Vor der Änderung erzeugten alle drei Generatoren die eingecheckten 156 GLB byte-gleich.

## Prüfung
- `vorab_pruefung.py` über `bb1/pfeiler_blende`, `bb1/vordach`, `bb1/dachrinne`: 156 GLB, **0 Fehler** (nur Hinweise, u. a. Texturquellen-Protokoll).
- Kein geändertes Modell reicht unter y = 0.
- `masse_m` in den drei `vorgemerkt_bb1_*.json` nachgeführt. `neue_bloecke.json` (Haupt-Index, alte Pfade) ist nicht angefasst.
- Texturen: nur CC0 (ambientCG) und selbst erzeugt, keine Fab-/Megascans-Pixel.

Maße, die sich sichtbar geändert haben (B × H × T):
- Glasvordach heil: 0,28 → 0,72 hoch (Zugstangen). Der Haupt-Index führt für die alte ID 1,076; dieser Wert stammt aus unverschobenen Nietknoten im Altmodell.
- Blende 3×1: heil 0,062 → 0,094 tief (Schiene); zerstört 0,75 × 0,82 → 0,49 hoch × 0,93 tief (Kragarme).
- Rinnen beschädigt/zerstört: bis 7 cm höher (Knick nach unten).

## Leistung (Dreiecke / Flächen je Instanz, ohne Kollisionsnetz)
| Teil | Stufe | vorher | nachher |
|---|---|---|---|
| Blende 3×1 | heil | 1332/5 | 1376/5 |
|  | verwittert | 1332/5 | 1412/5 |
|  | beschädigt | 14416/5 | 14490/5 |
|  | zerstört | 14844/4 | 15950/4 |
| Glasvordach 3×1 | heil | 1364/5 | 1846/4 |
|  | verwittert | 1392/10 | 1874/10 |
|  | beschädigt | 1533/10 | 2117/12 |
|  | zerstört | 1177/7 | 1673/8 |
| Glasvordach Ecke | heil | 1196/4 | 1682/4 |
| Rinne halbrund voll | heil | 11328/12 | 11328/12 |
|  | beschädigt | 9490/12 | 13578/14 |
|  | zerstört | 9190/12 | 16064/14 |
| Rinne Kasten gerade | heil | 11844/7 | 11844/7 |
|  | beschädigt | 10006/7 | 18182/9 |
|  | zerstört | 10272/7 | 22272/9 |
| Rinne rund groß | beschädigt | 13150/3 | 17730/5 |
|  | zerstört | 13846/3 | 23456/5 |

**Achtung:** Die Schadensstufen der Rinnen kosten 35 bis 120 % mehr Dreiecke, je Instanz 2 Flächen (Draw Calls) mehr. Rinnen waren schon vorher teuer (je Meter). FPS nicht gemessen.

## Nicht geprüft (im Spiel)
- Kein Godot-Import, kein Build, keine Tests, kein Rauchtest, kein Spielbild, kein 7-Days-Vergleich.
- Glas-Shader am Vordach: nur im Code gelesen (Name `ls_fensterglas*`, UV 0..1 je Scheibe). Wirkung im Spiel-Licht und Sortierung mit den Scherben offen.
- Lesbarkeit der Schäden aus 3–5 m und Helligkeit der Blende: nur in der Vorschau beurteilt.
- LOD: Ob die Risskanten und Rostflecken (0,9 mm vor dem Blech) in LOD-Stufen oder aus der Ferne flimmern.

## Offen
- Zugstangen und Kragarme haben keine eigene Kollision (Kollisionsquader unverändert).
- Die Kragarme der zerstörten Blende brauchen die Wand bzw. das Vordach bei z = 0; frei gestellt sieht man das Gestell.
- Die Rostflecken sind nach Runde 2 zurückhaltend; aus 3–5 m tragen vor allem Knick und Riss. Ob die Maskenkante im Spiel (Mipmaps) ausdünnt, ist offen.
- Die übrigen Fallrohre haben die alte, flachere Patina und passen farblich evtl. nicht ganz zu den Rinnen.
- 32 Texturen in `bb1/dachrinne/tex` sind nach der Änderung unbenutzt (aus dem Stand davor). Nicht gelöscht (Löschen nur mit Lords Okay).
- Neue Texturen ohne `.import` (entstehen beim nächsten Godot-Import; in diesem Ordner sind bisher keine eingecheckt).
