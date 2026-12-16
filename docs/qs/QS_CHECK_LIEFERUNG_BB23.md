# QS_CHECK – Lieferung Block-Bauer 2 und 3 (16.12.2026, eingebaut von Block-Bauer 1)

Stände: BB2 b01fd721, BB3 613cadf5. **Kein „fertig“:** Keine der geprüften Familien erreicht sicher 9.

**Master v19, 04d:** „formgenaue Kollision für Blöcke, Möbel und Stationen, frei platzierbare Deko.“

## A – Aufbau und Tests
- `NeueBloeckeTest` + `ContainerBloeckeTest`: **48 grün, 0 rot** (16.12., 16:02), gezielt mit `LS_BLOECKE` (Stichprobe der neuen Familien, nicht alle rund 7000 Modelle).
- Dabei behoben: Lader überschrieb die Lage _vorn/_hinten (Verschiebung in der GLB-Wurzel); Index-Maße standen oft auf dem Zellmaß (1403 Einträge aus den Modellen neu berechnet).
- Gelockert: Bodeneinbauten (Luken, Schachtdeckel) und Schutt (_zerstoert) dürfen 7 cm statt 5 cm unter den Ursprung reichen.
- Nicht gelaufen: volle Suite und Rauchtest (nötig vor dem Merge auf main).

## G / V – Optik je Familie (Spielbilder `bilder_lieferung_bb23/rost2/`)
| Familie | Note | Was fehlt |
|---|---|---|
| Schilder (Dach, Pfosten) | 8,5 | Pfostenfuß und Alterung; nur 2 von 196 im Bild |
| Preismast Tankstelle | 8,5 | Sockel und Fugen, Schmutz am heilen Mast |
| Schachtdeckel/Gullys | 8 | Gusstextur flach, kein Schachtinneres beim Gully |
| Glastüren Alu (Dreh, Schiebe) | 7,5 | Glas ohne Spiegelung, Beschläge kaum sichtbar |
| Hebebühne | 7,5 | glatte Säulen, keine Zylinder/Ketten/Schläuche |
| Rost an Werkbank/Kühlschrank/Lagerwagen | 7,5 | Lagerwagen noch zu durchgehend rostig |
| Luken (Bilder `bilder_bb2_test/runde3/`) | 7,5 | Note von BB2 |
| Rolltore, Zaun Wellblech, Hoftor | offen | in diesem Lauf nicht bebildert |

Ein direkter 7-Days- und Realfoto-Vergleich steht noch aus.

## M – Maßstab
Maße im Index entsprechen jetzt dem Modell (±0,15 m, Stichprobe im Test). Zellmaß steht im Namen (1x1, 1x2, 3x2).

## P – Leistung
Release-Messung mit den neuen Blöcken: **nicht gemessen** (kein Vorher/Nachher). Blockassets rund 1,4 GB von 2 GB Budget, keine Datei über 95 MB. Testlauf: Godot-Spitze 6,5 GB RAM.

## Offen
- `strom_fallback: "von_hand"` (Glas-Schiebetür) kennt der Spielcode nicht: `DoorPower` behandelt sie ohne Strom als gesperrt.
- Öffnen mit der E-Taste im Spiel nicht geprüft.
- Für Block-Bauer 2/3: Index-Maße = Modellmaß schreiben, nicht Zellmaß.
