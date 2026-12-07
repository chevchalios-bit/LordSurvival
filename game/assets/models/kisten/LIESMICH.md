# Holzkisten v2: eigene Bretterkisten mit Holz-Scan, 5 Zustände

Stand 6.12.2026, 22:00 Uhr. Ersetzt die erste Lieferung (Abandoned-Props-Kiste). Die Bild-QS hatte sie gesperrt: glattes Holz ohne Maserung, eine treppenförmige Kiste, ein Platzhalter-Inhalt. Die alte Lieferung liegt in `alt_abandoned_props/`.

**Aufbau:** Die Geometrie ist eine eigene Bretterkiste.
- Bretter 2 cm stark, Leisten 7 cm breit.
- Diagonalstrebe vorn und hinten.
- Zwei Kufen.
- Nagelköpfe aus Eisen.

**Material:** Megascans „Wood Planks“ (throbglfw), dasselbe Holz wie das TA-Blockmaterial `holz_natur`, Fab-Standardlizenz.
- Jedes Brett bekommt einen eigenen Streifen des Scans, mit Maserung längs zum Brett, ohne Fuge im Brett (`werkzeug/strips.json`).
- intakt: Kiefer-Ton.
- Alle anderen Zustände: gealtert, das ist der Scan, leicht wärmer.

**Maße der geschlossenen Kiste:** 1,00 × 0,66 × 0,67 m (B × H × T, H = Y). Sie passt damit in ein Feld bzw. auf einen Stellplatz von 1,0 × 0,8 × 0,7 m (Kisten-Thread 21:24). Die Kiste ist mit diesem Maß gebaut, nicht skaliert.

| Datei | Master 01d | Behälter (PR #13) | B × H × T (m) | Dreiecke | Kollision |
|---|---|---|---|---|---|
| kiste_holz_intakt.glb | intakt | zu | 1,00 × 0,66 × 0,67 | 752 | 3 Quader |
| kiste_holz_abgenutzt.glb | intakt (verlassen) | zu | 1,00 × 0,66 × 0,67 | 752 | 3 Quader |
| kiste_holz_offen.glb | intakt (fluchtartig verlassen) | durchsucht | 1,21 × 0,67 × 0,82 | 752 | 16 Teile |
| kiste_holz_zerstoert.glb | zerstört | durchsucht oder leer | 1,42 × 0,62 × 1,43 | 620 | 16 Teile |
| kiste_holz_truemmer.glb | völlig zerstört | leer (nur Trümmer) | 2,46 × 0,34 × 1,50 | 180 | 5 Teile |

Zu den Zuständen:
- **offen:** Der Deckel liegt verschoben und verdreht auf.
- **zerstoert:** Der Deckel fehlt. Vorn fehlen zwei Bretter, eins ist gebrochen, die Strebe ist weg. Drei Bretter liegen davor.
- **truemmer:** Nur Boden, Kufen und ein Rest der Rückwand stehen. Sechs Bretter liegen verstreut.

**Hinweise:**
- Ursprung ist unten in der Mitte der Kiste, Vorderseite +Z.
- **Platzierungsregel (Bau-QS P2):**
  - intakt, abgenutzt und offen passen in ein Feld (1,0 × 0,8 × 0,7 m). Sie dürfen an Wände, in Regale und direkt nebeneinander.
  - zerstoert und truemmer sind größer als ein Feld, weil Bretter vor und neben der Kiste liegen. Sie werden als Deko frei gesetzt, nicht ins Feld-Raster eines Behälters.
  - Diese beiden nur auf freie, ebene Fläche setzen (Boden, nicht im Regal). Auf der Trümmerseite (+Z, bei truemmer auch ±X) mindestens 0,5 m frei lassen, sonst ragen Bretter in Wände, Möbel oder andere Kisten.
  - Die Rückseite (−Z) darf an eine Wand, mit ≥ 2 cm Abstand.
  - Platzbedarf mit Rand: zerstoert 1,5 × 1,5 m, truemmer 2,5 × 1,6 m.
  - Drehung frei um Y. Nicht stapeln, nichts darauf stellen.
- **Kollision:** Die Teile heißen `<name>_k*-convcolonly` und werden beim Godot-Import zu konvexen Formen, also keinem Trimesh.
  - Geschlossene Kisten: 3 Quader (Körper und zwei Kufen).
  - Offen und zerstört: ein Quader je Wand, je Leiste und je Deckel; gebrochene Bretter als exakte konvexe Hülle.
  - Lose Bretter am Boden haben keine Kollision. Sie sind 2 cm flach, der Spieler läuft darüber.
- **Leistung** (`werkzeug/kisten_mess.gd`): 200 Kisten, 60 fallende Kugeln, 400 Strahlen je Physikbild, Jolt, Cloud-Rechner mit 4 Kernen unter Last. Die Werte sind nur ein Anhalt, die echte Messung gehört auf den Referenz-PC.

  | Kollision | Physikbild | Strahlen allein |
  |---|---|---|
  | Quader | 6,5–7,0 ms | 1,35 ms |
  | Trimesh aus dem Sichtnetz | 7,4–10,2 ms | 1,41 ms |
