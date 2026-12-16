# Spieltest Testpaket Block-Bauer 2 (Commit 7e1aa9c4), 16.12.
| Punkt | Ergebnis |
|---|---|
| 1 Rolltor open (Industrie mitte) | OK im Bild; Kollision "blatt" liegt offen bei y 2,56-5,19 m, also 2,56 m Durchgang statt 2,63 m. "close" und Begehen mit Spielfigur nicht geprueft. |
| 2 Lagen mitte/vorn/hinten in Klinkerwand | OK im Bild: keine sichtbare Luecke zur Laibung, vorn/hinten buendig. Rueckseite gerendert. |
| 3 zerstoert | OK im Bild: statisch, unten offen. |
| 4 Zaun-Ecken | FEHLER (klein): senkrechter Schlitz von wenigen cm zwischen gerade_2x2 und dem Arm der Ecke (mitte und vorn), Ziel <= 2 cm. Nichts schwebt. |
| 5 Material | keine weissen Kollisionsnetze, Lader ueberschreibt nichts sichtbar. Vergleich mit Blender-Vorschau macht Block-Bauer 2. |
Aufbau: Waende Klinker voll, Pfeiler 1 Block, Reihe darueber als Sturz. Zaun: gerade, Ecke, um 90 Grad gedrehtes gerade, Ende.
