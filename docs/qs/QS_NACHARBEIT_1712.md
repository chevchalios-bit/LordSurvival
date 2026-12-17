# QS – Nacharbeit Stahlblende, Dachrinnen, Glasvordach (17.12., Master v19 Kap. 13d)

Anlass: Befunde in `QS_LAUF_1612.md` (BB1). Gleiche IDs, Ursprung, Front +Z, `-colonly`. Bilder in `bilder_nacharbeit_1712/`: **Blender-Vorschau, keine Spielbilder**. Keine Noten, die gibt es erst nach dem Spielbild.

## Was geändert ist
| Familie | Generator | GLB | Änderung |
|---|---|---|---|
| Stahlblende | `p43_pfeiler_blende.py` | 20 (`bb1/pfeiler_blende`) | Altes dunkles Blau-Anthrazit, leicht aufgehellt, mit Lackstruktur, Staub und Läufern. Heil: gebraucht, kaum Rost; Abplatzer und Rostfahnen erst ab verwittert zunehmend (Runde 2). Halter hängen an einer Tragschiene; „zerstört“ hat Kragarme mit Wandplatten (bis z = 0), jedes Reststück ist an Halter und Schraube befestigt. |
| Dachrinnen | `p41_dachrinne.py` | 60 Rinnen + 4 `fallrohr_kastenrinne_ablauf` | Ab beschädigt: 3–4× tiefere Dellen, scharfer Knick, gezackte Risse als Masken-Karte mit Normal-Map (48 Dreiecke je Riss, Wulst hat dort eine echte Lücke; Runde 3), unregelmäßigen, ausfransenden Rostflecken in gedecktem Braun an Dellen und Unterkante (MASK-Karte, keine Mischung; Runde 2). Patina mit dunklen Ablaufbahnen und hellen Oxidflecken (auch heil/verwittert; Rundrinnen heil/verwittert sehen gleich aus, haben aber ein gröberes Netz). |
| Vordach Glas | `p44_vordach.py` | 8 (`bb1/vordach`) | Wandebene z = 0: alle Teile und Kollisionsquader liegen bei z ≥ 0, Ankerplatten bündig (Runde 3). Zugstangen an beiden Enden mit Wandlasche (beschädigt: rechts geknickt; zerstört: links trägt das abgeklappte Feld, rechts Stumpf). Scheibe als eine Fläche je Feld, Material `ls_fensterglas_vordach_*` (bekommt `fensterglas.gdshader`). Flache dunkle Traufschiene statt gesprenkelter Rinne; Konsolen und Träger dunkel. |

Wellblech, Markise, Eckpfeiler und die übrigen Fallrohre sind byte-gleich geblieben. Vor der Änderung erzeugten alle drei Generatoren die eingecheckten 156 GLB byte-gleich.

## Prüfung
- `vorab_pruefung.py` über `bb1/pfeiler_blende`, `bb1/vordach`, `bb1/dachrinne`: 156 GLB, **0 Fehler** (nur Hinweise, u. a. Texturquellen-Protokoll).
- Kein geändertes Modell reicht unter y = 0.
- `masse_m` in den drei `vorgemerkt_bb1_*.json` nachgeführt. `neue_bloecke.json` (Haupt-Index, alte Pfade) ist nicht angefasst.
- Texturen: nur CC0 (ambientCG) und selbst erzeugt, keine Fab-/Megascans-Pixel.

Maße, die sich sichtbar geändert haben (B × H × T):
- Glasvordach heil: 3,00 × 0,72 × 0,784 (vorher 0,28 hoch; Zugstangen). Der Haupt-Index führt für die alte ID 1,076; dieser Wert stammt aus unverschobenen Nietknoten im Altmodell.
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

Die Rinnenzeilen oben sind der Stand nach Runde 2 und durch die folgende Tabelle überholt.

### Runde 3: Rinnen LOD0, alle Modelle und Stufen (Runde 2 → Runde 3)
Ziel höchstens ca. 8000 Dreiecke je Meter. Höchstwert jetzt: 8536 je Meter.

| Modell (ls_block_…) | Länge m | heil | verwittert | beschädigt | zerstört |
|---|---|---|---|---|---|
| dachrinne_halbrund_aussenecke | 1,21 | 12604 → 5242 | 9988 → 4642 | 14472 → 5404 | 17112 → 6120 |
| dachrinne_halbrund_bestand_ablauf | 1,0 | 12004 → 5132 | 9836 → 4636 | 14260 → 5382 | 16660 → 6028 |
| dachrinne_halbrund_bestand_ende_halb | 0,5 | 7868 → 2574 | 6792 → 2338 | 10984 → 3044 | 13128 → 3600 |
| dachrinne_halbrund_bestand_ende_voll | 1,0 | 13442 → 5034 | 11284 → 4548 | 15692 → 5294 | 18064 → 5978 |
| dachrinne_halbrund_bestand_gerade_halb_mitte | 0,5 | 5754 → 2348 | 4678 → 2112 | 8870 → 2818 | 11150 → 3408 |
| dachrinne_halbrund_bestand_gerade_halb_rand | 0,5 | 5754 → 2348 | 4678 → 2112 | 8870 → 2818 | 11016 → 3414 |
| dachrinne_halbrund_bestand_gerade_voll | 1,0 | 11328 → 4808 | 9170 → 4322 | 13578 → 5068 | 16064 → 5768 |
| dachrinne_halbrund_innenecke | 1,0 | 9460 → 3806 | 7784 → 3434 | 12064 → 4188 | 14726 → 4852 |
| dachrinne_kasten_bestand_ecke | 1,85 | 20900 → 7400 | 16894 → 6482 | 26082 → 8390 | 31518 → 9494 |
| dachrinne_kasten_bestand_ende | 1,0 | 11984 → 4448 | 9826 → 3962 | 18322 → 5540 | 22500 → 6684 |
| dachrinne_kasten_bestand_gerade | 1,0 | 11844 → 4396 | 9686 → 3910 | 18182 → 5488 | 22272 → 6594 |
| dachrinne_kasten_bestand_traufe_1 | 1,0 | 11844 → 4396 | 9686 → 3910 | 18426 → 5512 | 22418 → 6538 |
| dachrinne_kasten_bestand_traufe_2 | 1,0 | 11844 → 4396 | 9686 → 3910 | 18374 → 5512 | 22478 → 6656 |
| dachrinne_rund_bestand_gross | 1,0 | 11548 → 3924 | 12446 → 4246 | 17730 → 5466 | 23456 → 7512 |
| dachrinne_rund_bestand_klein | 1,0 | 11452 → 3772 | 12094 → 4030 | 16940 → 5026 | 20140 → 6692 |
| fallrohr_kastenrinne_ablauf | 1,0 | 14792 → 6296 | 12624 → 5800 | 20712 → 7230 | 24838 → 8536 |

Wie gespart: Risse als Karte statt Netz; Wulst/Falz 6–12 statt 32 Segmente; Sediment, Niete, Schrauben, Halter, Blätter und Stoßsicken gröber. Dellen und Knick bleiben Verformung der vorhandenen Ecken (kosten keine Dreiecke). Das Rostloch bei „zerstört“ bleibt echtes Loch. Godot erzeugt die LODs beim Import (`meshes/generate_lods`); `.import`-Dateien sind nicht angefasst.
Die übrigen 11 Fallrohre (nicht Teil des Auftrags, unverändert) haben bis zu 16162 Dreiecke je Meter.

## Wandebene Glasvordach (Runde 3)
Konvention der Baukästen: Ursprung unten Mitte, **Wand bei z = 0**, außen +Z (Kopf von `p1_vordach_stuetzen.py`, `p10_bauteile.py`, `p44_vordach.py`; `QS_CHECK_P1_VORDACH_STUETZEN.md`, Zeile M). Der Ursprung liegt also auf der Wandfläche, alles mit z < 0 steckt in der Wandzelle. Vorher reichten Platten, Wandprofil und Kollision bis z = −0,02; jetzt Minimum z = 0,000 bei allen 8 Glasmodellen (GLB-Grenzen samt Kollision). Streben bei x = ±1,46 (Ecke ±0,46) bleiben in der Breite des Teils. Oben ragt das Wandprofil bis y = 1,06 (6 cm über die Zelle), vor der Wand. Die Ecke ist 1,08 breit (4 cm je Seite), wie das alte Maß 1,1. Im Spiel setzt bisher kein Code und kein POI diese IDs; die Konvention ist nicht im Spiel belegt. Wellblech und Markise ragen weiter bis z = −0,02 (unverändert, nicht Teil des Auftrags).

## Nicht geprüft (im Spiel)
- Kein Godot-Import, kein Build, keine Tests, kein Rauchtest, kein Spielbild, kein 7-Days-Vergleich.
- Glas-Shader am Vordach: nur im Code gelesen (Name `ls_fensterglas*`, UV 0..1 je Scheibe). Wirkung im Spiel-Licht und Sortierung mit den Scherben offen.
- Lesbarkeit der Schäden aus 3–5 m und Helligkeit der Blende: nur in der Vorschau beurteilt.
- LOD: Ob die Risskarten und Rostflecken (0,9 bis 1,3 mm vor dem Blech) in LOD-Stufen oder aus der Ferne flimmern.

## Offen
- Zugstangen und Kragarme haben keine eigene Kollision (Kollisionsquader unverändert).
- Die Kragarme der zerstörten Blende brauchen die Wand bzw. das Vordach bei z = 0; frei gestellt sieht man das Gestell.
- Die Rostflecken sind nach Runde 2 zurückhaltend; aus 3–5 m tragen vor allem Knick und Riss. Ob die Maskenkante im Spiel (Mipmaps) ausdünnt, ist offen.
- Die übrigen Fallrohre haben die alte, flachere Patina und passen farblich evtl. nicht ganz zu den Rinnen.
- 32 Texturen in `bb1/dachrinne/tex` sind nach der Änderung unbenutzt (aus dem Stand davor). Nicht gelöscht (Löschen nur mit Lords Okay).
- Neue Texturen ohne `.import` (entstehen beim nächsten Godot-Import; in diesem Ordner sind bisher keine eingecheckt).
