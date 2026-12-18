# Für den Gebäude-Planer: Steckdosen und Lichtschalter (17.12., Master v19 Kap. 04d/13d)

**Nur lokal.** Die Modelle stammen aus dem Fab-Paket "Outlets" (`_quellen/texturen/fab_gratis/Outlets`), liegen unter
`game/assets/neue_bloecke/bb1/elektro_lokal/` (in `.git/info/exclude`) und werden nie committet. Schrift und Logos sind in Farb-, ORM- und
Normalkarte entfernt. **Nicht im eingecheckten `neue_bloecke.json`**, die Zugänge stehen in `zugaenge_bb1.json` (`textur_quelle: fab:Outlets`).

## IDs und Maße (B x H x T, heil)
| ID | Maße in cm |
|---|---|
| `ls_block_steckdose_1fach` | 8,1 x 8,5 x 1,0 |
| `ls_block_steckdose_3fach` | 22,3 x 8,5 x 1,0 |
| `ls_block_steckdose_4fach_netz` (3 Schuko + Netzwerk) | 29,5 x 8,5 x 1,0 |
| `ls_block_lichtschalter` | 8,1 x 8,5 x 1,3 |

Zusätze: Lage (keine oder `_mitte` = Ursprung, `_hinten` = z -0,5, `_vorn` = z +0,5), danach Zustand (keiner = heil, `_verwittert`,
`_beschaedigt`, `_zerstoert`). Beispiel: `ls_block_steckdose_1fach_hinten_verwittert`.

## Anker und Ausrichtung
- Ursprung = Mitte des Teils in der Wandfläche (auch senkrecht die Mitte), Front +Z, keine Kollision.
- Ohne Lage: direkt auf den Punkt der Wandfläche setzen und drehen. `_hinten`: Teil in der Zelle vor einer Wand, Wandfläche ist die Zellenrückseite.

## Übliche Einbauhöhen (Mitte über fertigem Boden)
- Steckdose etwa 0,30 m (Küche über der Arbeitsplatte etwa 1,15 m).
- Lichtschalter etwa 1,05 m, neben der Tür auf der Griffseite, 10 bis 15 cm von der Zarge.
- Nicht in Fenster-, Tür- oder Sturzflächen.

## Was der Lader braucht
`DekoModelle` kennt nur `neue_bloecke.json`. Im lokalen Lauf-Stand: `python tools/blockbau/p64_steckdosen_lokal.py` (erzeugt GLB, Texturen,
`.import`), dann `python tools/neue_bloecke_index.py --nur-zugaenge` und `--import`. Die so geänderte `neue_bloecke.json` **nicht einchecken**.
Fehlen die Dateien, überspringt das Indexskript die Einträge. Dauerhaft bräuchte der Lader einen zweiten, nicht eingecheckten Index
(z. B. `neue_bloecke_lokal.json`), den er zusätzlich liest; das ist nicht gebaut. Gebäude dürfen die Teile nicht voraussetzen.

## Stand
Nicht in Godot geprüft. `vorab_pruefung.py` auf den lokalen Ordner: 0 Fehler. Vorschau (Blender, kein Spielbild) nur lokal:
`tests/results/steckdosen_nah.jpg`, nicht im Repo.

## Kollision (18.12.)
Test „Modell lädt, Netz, -col-Kollision“ meldete 64 Befunde „keine Kollision“. `tools/blockbau/p64_steckdosen_lokal.py` schreibt jetzt je GLB den Knoten `<id>-colonly` (Quader der AABB aller Teile, Kind der Wurzel, Namensschema wie `glbbau.py`; Godot legt daraus den StaticBody3D an und entfernt das Netz). Pixel und Geometrie unverändert. Lokale GLB neu erzeugt (64 Dateien, alle mit Knoten); Godot-Test nicht gelaufen.
