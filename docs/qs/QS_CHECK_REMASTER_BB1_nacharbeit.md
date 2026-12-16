# QS_CHECK Remaster BB1, Nacharbeit: Attika, Eckpfeiler, Vordach-Blende (Master v19 Kap. 04d)

Stand 16.12.2026. **Nur Software-Vorschau, kein Godot, kein Blender, kein Spielbild.** Merkmallisten: `QS_CHECK_REMASTER_BB1.md`.
Die dortigen Punkte zu Texturen, Kratzern, Ziegeln, Sockel und Ecknähten dieser drei Familien sind durch diese Datei ersetzt.
Bilder (alt = Original, gleiche Kamera): `bilder_remaster_bb1/nah_attika.jpg`, `bilder_remaster_bb1/nah_pfeiler_blende.jpg`.

## Texturherkunft (Beleg je Textur)
| Textur | Verwendung | Beleg | Ergebnis |
|---|---|---|---|
| industrie_klinker_rotbraun | Eckpfeiler Schaft, lose Ziegel | `_neue_bloecke/gebaeude_texturen_pbr/LIZENZEN.json`: nur Poly Haven brick_wall_001, CC0; Datei-MD5 01e76bb0f2 = Bild im alten GLB | Original wiederverwendet (*) |
| amt_fassadenputz_hellgrau | Gesimsplatte | ebenda: nur Poly Haven white_stucco_02, CC0; MD5 8de3e19cd4 = Bild im alten GLB | Original wiederverwendet (*) |
| stahl_verzinkt_rostadern | Muttern, Stahlleiste | Erzeugungsskript `welle14_fassade_vordach_markise/werk/baue_texturen.py`; MD5 f8127215fb = Bild im alten GLB | Original wiederverwendet |
| altbau_sockel_bruchstein | Sockel | LIZENZEN.json: Poly Haven stone_wall **plus Megascans-Moos** | Keine Original-Pixel: CC0 Concrete034/Granite002A, Histogramm angeglichen, Steinmitten aus dem alten Fugenbild |
| Beton_Ortbeton, Blech_Anthrazit (dach_attika_k1) | Attika Putz und Abdeckung | Nur LIESMICH-Aussage "prozedural erzeugt", kein Skript gefunden: **nicht belegt** | Keine Original-Pixel: CC0 Plaster001 bzw. Metal063, Histogramm angeglichen |
| Metall_Zink, Dichtung_Gummi (dach_attika_k1) | Leiste, Scheiben | "Welle 5", nicht belegt | CC0 Metal063 bzw. eigene Flachfarbe |
| Anthrazit Vordach-Blende | Blende | Erzeugungsskript `tools/blockbau/p1_vordach_stuetzen.py` (Farbe 62,66,72) | Farbe übernommen |

(*) Das Bearbeitungsskript der beiden Poly-Haven-Sets und die unbearbeiteten CC0-Dateien liegen nicht im Projekt; Beleg ist der Lizenzeintrag.
Reicht das nicht, müssen beide auf einen lokalen CC0-Scan umgestellt werden.

Texturquelle Original: Attika = nicht belegt (LIESMICH dach_attika_k1), ersetzt durch CC0, angeglichen.
Texturquelle Original: Eckpfeiler = Poly Haven CC0 brick_wall_001 und white_stucco_02 (LIZENZEN.json), Sockel mit Megascans-Anteil (ersetzt), Stahl selbst erzeugt (baue_texturen.py).
Texturquelle Original: Vordach-Blende = selbst erzeugte Flachfarbe (p1_vordach_stuetzen.py).

## A (Auftrag)
- [x] Attika: Gehrung geschlossen, ein feiner Falz (2,8 mm, etwas heller) statt Fugen; Stosslasche ohne Fugenspalt, Flanken eingelassen
- [x] Attika Dachseite: Bahn und Kappleiste bündig an der Wand, Bahn bis zur Dachfläche, graue Silikonfuge oben
- [x] Attika: Kratzer nur als Rillen, Spritzschmutz am Putzfuss, Kappenrundung feiner und glatt schattiert, Putzoberkante bis unter das Blech
- [x] Attika: Endkappe auch von unten geschlossen; Putz stösst in beschädigt/zerstört nicht mehr durch das Blech
- [x] Blende: dunkle feine Kratzer (Normalkarte), Rost nur Unterkante und Schrauben, runde Kanten; Eck- und Falzschrauben entfallen wie im Original
- [x] Eckpfeiler: Originalklinker in 1-m-Kachel wie alt, glatter Schaft mit 18-mm-Rundung; Fehlstellen an Steinen der Textur
- [~] Sockel: grössere Vielecke mit tieferen Fugen; wirkt gleichmässiger ("wabiger") als der Bruchstein im Original
- [~] Gesimsplatte mit 12-mm-Fase, Bruchkanten feiner unterteilt und geglättet

## G (Geometrie)
- [x] Gleiche IDs; masse_m in `vorgemerkt_bb1_attika.json` / `_pfeiler_blende.json` nachgeführt (Änderungen wenige mm; Pfeiler zerstört bis 18 mm)
- [x] Blech und Putz Attika (heil, alle 6 IDs): 0 offene Kanten, keine Mehrfachkanten (Skript über verschweisste Ecken)
- [x] Gehrungen und Dachseite aus mehreren Winkeln angesehen: keine Durchsicht

## M (Material)
- [x] PBR (Albedo, Normal, ORM); extras `textur_quelle` in allen 48 GLB
- [~] Attika-Putz körniger als alt, Kappleiste heller und fleckiger, Silikonfuge in der Vorschau kaum erkennbar
- [~] Blende: Kratzer und Rost sehr zurückhaltend

## P (Leistung), Zustand heil, Summe je Familie (vorige Fassung -> jetzt)
| Familie | Dreiecke sichtbar | Kollision | GLB alle 4 Zustände |
|---|---|---|---|
| Attika (6) | 3 714 -> 7 812 | 192 | 4,5 -> 8,2 MB |
| Eckpfeiler + Blende (6) | 10 520 -> 6 402 | 120 | 5,9 -> 8,4 MB |

Keine FPS-Messung.

## V / Offen
- [x] vorab_pruefung: Attika 24 GLB 0 Fehler, Eckpfeiler/Blende 24 GLB 0 Fehler (Hinweis: Ecke links beschädigt 30 mm Überstand)
- [ ] Godot-Import, Test, Spielbilder, 7-Days-Vergleich
- [ ] Zerstört: Bruchfläche des Pfeilers fächerförmig, Attika-Brocken würfelig, Putzausbrüche eckig
