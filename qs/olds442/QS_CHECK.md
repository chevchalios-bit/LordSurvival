# QS_CHECK Olds 442 – privater Umwandlungstest (17.12.2026)

Branch `claude/project-thread-41gnxx`. Auftrag: Lord 17.12. „Ja“ (privater Test, nichts auf main). **ROT**: Lizenz des Mods unbekannt (`game/assets/fahrzeuge/olds442/LIZENZ_ROT.txt`, `docs/LIZENZEN.md`).
Bild: `qs/olds442/olds442_ansichten.png` (Software-Rasterbild aus der Cloud, KEIN Spielbild).

## Master-Abgleich
| Punkt | Kapitel | Bemerkung |
|---|---|---|
| Fahrzeuge aus Einzelteilen | Master v19 Kap. 11 (Fahrzeuge/Teile, 11a Fahrwerte, 11i Pflichtteile) | Teile sind getrennte Knoten; Anbindung an das Teilesystem noch nicht gemacht (Lord: Eigenbau-Thread pausiert) |
| Maßstab | CLAUDE.md „Block 1 m, Spieler 1,80 m“ | Auto 5,03 × 1,87 × 1,34 m (Cutlass real 5,1 × 1,92 × 1,34), Radstand 2,90 m (real 2,84). Das Mod-Auto war nur 1,07 m hoch (zu niedrig für einen 1,80-m-Fahrer): Höhe um 1,18 gestreckt, Bezug Karosserie-Unterkante. Reifen Radius 0,36, Breite 0,24, stehen auf y=0, Mitten aus den Radläufen gemessen (vorn z −1,65, hinten +1,25, Spur ±0,756). Fahrersitz: Marker `Fahrersitz_Huefte` (x −0,435, y 0,41, z 0,05) und `Fahrersitz_Auge` (y 1,15, 0,10 weiter vorn); Kopf (Auge +0,10) bleibt rund 4 cm unter dem Innendach, Spieler 1,80 m / Auge 1,66 stehend |

## A Aussehen
Erkennbar als Cutlass/442 mit Lack, Streifen, Haubenschlitzen, Innenraum. Mod-Netze sind Low-Poly (ca. 3.300 Dreiecke ohne Räder), Rundungen eckig; Radläufe vorn nur teilweise ausgeformt; Räder einfach (Reifen + Felge ohne Profil). Fürs fertige Spiel NICHT AAA (Note ehrlich ca. 5/10), nur Test.
## G Tests
`tests/tools/test_olds442.py` (5 Prüfungen: Teile getrennt, Maße/Radstand/Radpositionen/Bodenberührung, Fahrersitz, Dreiecke, Lizenzvermerk): grün. Godot-Import, `.import`-Datei und Volltest (-- --test) NICHT gelaufen (kein Godot in dieser Cloud-Sitzung).
## M Maßstab
Siehe oben; 1 FBX-Einheit = 0,1 m aus dem Mod-Skript und der Autogröße bestätigt. Radmitte aus der Radlauföffnung der Karosserie gemessen.
## P Leistung
Nicht gemessen. ~3.300 Dreiecke + 4 Räder je 4 × 0,7 Tsd. (ca. 5,6 Tsd. Dreiecke gesamt), 3 Materialien + 2 Radmaterialien, Texturen 2 × 512². Sehr billig.
## V Vorher/Nachher
Neu, kein Vorher. Nicht in `VehicleDef.All` eingetragen, nichts im Spiel verdrahtet.
## Offen
Godot-Import + `.import` auf Lords PC; Scharnier-Hinweise stehen als `extras.scharnier` an Haube, Deckel, Türen; Räder-Knoten heißen wie in `Vehicle.Vierrad.cs` erwartet (Rad_VL/VR/HL/HR, Radmitte im Knoten).
