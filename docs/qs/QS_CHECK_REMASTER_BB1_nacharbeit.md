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

## Zweite Nacharbeit 16.12. (ersetzt oben die offenen Punkte zu Putz, Sockel, Bruch und die Leistungszahlen)
Nur PBR-Vorschau (Blender Cycles, `pbr_vorschau.py`), **kein Godot, kein Spielbild**. Bilder neu: `nah_attika.jpg`, `nah_pfeiler_blende.jpg` (inkl. beschädigt/zerstört). Bruchgeometrie und Bruchtexturen: `tools/blockbau/bruch.py`.

### A / G / M
- [x] Attikaputz: Herkunft der Originaltextur weiter nicht belegt, daher keine Pixel. Radiales Spektrum (Korn, Kontrast) und Werteverteilung von Albedo/Normal/Rauheit angeglichen, Phase aus CC0 Plaster001; Blech und Kappleiste ebenso (Metal063). Kappleiste nicht mehr fleckig
- [x] Sockel: CC0 ambientCG Bricks102 (Bruchstein) + CC0 Moss001 in Fugen und unten; Farbverteilung wie alt (nur Statistik, keine Megascans-Pixel); Steine auch in der Geometrie vorstehend, Fugen tief
- [x] Abplatzer mit ausgefranstem, gerundetem Rand; Beton grau mit Kies, Ziegel rot; Schutt aus gerundeten rauen Stücken
- [x] Pfeiler zerstört: einzelne gebrochene Ziegel mit Mörtel in Lagen (nur aufliegende), keine Fächerfläche mehr
- [x] Blende beschädigt/zerstört: ausgerissene Ränder, weiche Beulen; Staubflecken zurückgenommen
- [x] `masse_m` nachgeführt (sonst nichts in den vorgemerkt-Dateien geändert), extras `textur_quelle` angepasst, vorab_pruefung je 24 GLB 0 Fehler
- [~] Sockelsteine etwas rundlicher und grüner als das Original
- [~] Blech: runde statt gefaste Kanten wie alt; Stosslasche breiter als die alte Naht
- [~] Attika zerstört: Blechenden am Riss wirken noch leicht geknittert
- [~] Blende Ecke links: Schraubenköpfe 12 mm über der Zellgrenze (wie vorher); beschädigt 30 mm Überstand (Hinweis)

### P (Leistung), Summe je Familie, sichtbare Dreiecke (vorige Fassung -> jetzt)
| Familie | heil | beschädigt | zerstört | GLB alle Zustände |
|---|---|---|---|---|
| Attika (6) | 7 812 -> 7 812 | -> 85 104 (max. 14 834 je Block) | -> 116 740 (max. 20 174) | 8,2 -> 28,9 MB |
| Eckpfeiler + Blende (6) | 6 402 -> 9 180 | -> 83 242 (max. 21 774) | -> 78 618 (max. 33 966) | 8,4 -> 22,2 MB |

- [ ] Schadenszustände und GLB-Größen sind deutlich gewachsen; Texturen sind je GLB eingebettet (`glb_texturen_teilen.py` wäre der nächste Schritt). Keine FPS-Messung

### V / Offen, Master-Abgleich v19 Kap. 04d
- [x] gleiche IDs, je 4 Zustände, PBR, CC0 bzw. eigen, nie fabrikneu
- [ ] Godot-Import, Test, Spielbilder, 7-Days-Vergleich; Blöcke bleiben vorgemerkt

## Dritte Nacharbeit 16.12. nach Sperre der Prüfstelle (Attika 7,8 / Eckpfeiler 7,5)
Bild: `bilder_remaster_bb1/pruefstelle_attika_pfeiler.jpg` (Blender Cycles, **kein Godot, kein Spielbild**).
- [x] Attika heil: Schmutzläufer unter der Tropfkante, Algenspur unten, weißgraue Zinkpatina, stehender Falz mit Fuge, Haftbügel
- [x] Attika zerstört: dünnes Zinkblech mit geraden Knicken, Abriss am Falz bzw. zackig; Schutt nur innerhalb der Grundfläche
- [x] Sockel: eigenes Vieleck-Fugenbild (gespaltener Bruchstein), Korn CC0, Farbverteilung aufs Grau des alten Sockels, Moos nur in Fugen
- [x] Pfeiler: Ruß an Kanten und oben; zerstört Ausbruch im Verband mit Mörtelfugen, alles innerhalb |x|,|z| <= 0,38
- [x] Blende zerstört: nichts am Boden, verbogene/eingerissene Stücke an den Haltern; beschädigt nach hinten gebogen (vorher bis 136 mm vor der heilen Tiefe)
- [x] Zelle: alle 48 GLB y >= 0 und nicht größer als Zelle bzw. heil; höchstens 14 844 Dreiecke je Block; vorab_pruefung 0 Fehler; `masse_m` nachgeführt
- [~] Sockel etwas dunkler und gleichmäßiger als das Original; Gesimsrest liegt flach und glatt auf dem Stumpf; Blendenhalter wirken ohne Wand lose
- [ ] Godot-Import, Test, Spielbilder, 7-Days-Vergleich, FPS

## Nachtrag 17.12.: Kiosk-Zahlteller/Verwitterung und Attika-Kantblech (Master v19 Kap. 04d/13d)
Nur Blender-Vorschau (`bilder_prio_a/kiosk_alt_neu.jpg`, `attika_alt_neu.jpg`), **nichts in Godot geprüft, keine Note**.

- Kiosk: Mulde mit schrägen Wänden und erhabener Kante, gebürsteter Stahl mit Abrieb; Dichtungswulst, Schrauben; ab verwittert
  eigene Scheibentextur (Schmutzrand, Läufer, Kratzer, Deckung im Alphakanal), vergilbte Dichtung, Schmutz in Fugen, Rost an Schrauben.
- Attika: 1,5-mm-Fasen statt 12-mm-Rundung, abgesetzte Tropfkante, 3-mm-Aufkantung außen, Zinkblume und mehr Glanz bei gleichem
  Anthrazit, Läufer unter der Tropfkante; `gerade_b` ohne Stehfalz (im Wechsel mit `gerade` ein Stoß je 2 m; nur `gerade`
  hintereinander gesetzt bleibt es bei 1 m). Eckpfeiler unverändert (kein Blech).

**P Leistung** (Dreiecke je GLB, sichtbar, alt > neu; FPS nicht gemessen):

| Block | heil/verwittert | beschädigt | zerstört | Dateigröße |
|---|---|---|---|---|
| Kiosk (3 Lagen) | 1352 > 2546 / 2924 | 1676 > 3248 | 1074 > 2462 | heil 121 > 288 KB, verwittert 128 > 962 KB |
| Attika gerade | 1800 > 1250 | 12680 > 10480 | 14388 > 13268 | etwas kleiner |
| Attika gerade_b | 1800 > 764 | 12480 > 9794 | 14364 > 13244 | etwas kleiner |
| Attika Außen-/Innenecke | 1226 > 876 | 11216 > 9266 | 13390 > 12166 | etwas kleiner |
| Attika Ende links/rechts | 2160 > 1510 | 13072/13210 > 10772/10860 | 14844/14820 > 13624/13600 | etwas kleiner |

Maße: Hüllquader auf 9 mm gleich (gerade_b ohne Falz nun 0,582 m hoch wie das Nennmaß). Offen: Spielbild, Alphakanal-Scheibe
und Glanz in Godot, FPS.
