# QS_CHECK Endgrafik Boden 4a (TA, 12.12.2026)

Branch `claude/endgrafik-boden`, Basis main 5cdc01e, ein Commit, nur `game/shaders/terrain.gdshader` (+10/−1). Keine neuen Texturen (4b = 16 Lagen kommt getrennt nach Größen-/VRAM-Messung). Lord 12.12. 06:08 Berlin: „Ja, zwei neue Branches“.

## Z Master-Abgleich
| Funktion | Kapitel | Zitat |
|---|---|---|
| Bodenscan als Detail auf der Makrofarbe statt Ersatz (keine Bänder aus der Höhe, Erdflecken/Grasinseln bleiben) | 04a Materialien; Nachtrag S10 | „Sichtbare Texturwiederholungen vermeiden.“ · S10 „Bodentexturen dürfen sich nicht sichtbar wiederholen (kein Kachelmuster, auch nicht aus der Höhe/Ferne) … keine harten Linien.“ |
| Schrift/Logos | – | keine |

## A/V Bilder (Cloud-Software-Grafik, kein Release-Beleg)
`lordsurvival/bilder/TA-endgrafik/boden4a/`: Tafel links main, rechts 4a; Originale Höhe 16 m und Fern (je main/4a, volle Auflösung) für die Autokorrelation.
Befund: Höhe main = gleichförmig mit waagerechten Bändern; 4a = Bänder weg, trockene Flecken und Grasinseln sichtbar. Fern: kaum Unterschied, etwas mehr Ton. Bekanntes P2 (Bild-QS R2): Flecken wirken teils wie weiche Blobs, Feinzerfaserung der Ränder folgt.

## G Tests
Shader-only; kein SHADER ERROR in der Vorschau. Volle Suite bitte Code-QS (Geländeshader-Änderung ändert keine Seeds/Hashes).

## M
Keine Maße, Modelle, Kollision.

## P (Schätzung, Grenze Flächenshader +0,05 ms)
+2 Abfragen der obersten Mip (je Lage konstant, im Cache) und ~10 ALU je Bodenpixel mit Scans: ≈ +0,02–0,04 ms. Beleg im Tageslauf: Stadt 120 s main/Branch je 2×, dazu LS_AUS=scans.
