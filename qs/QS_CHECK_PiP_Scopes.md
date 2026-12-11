# QS_CHECK: PiP-Scopes und Mod-Slots (Master v19 S19.1, S19.5)

Stand 11.12.2026, Branch `claude/project-thread-rr7usl`. Nur Idee aus Nexus 14428, kein Code und keine Assets daraus.

## Master-Abgleich (Kapitel mit Zitat)
| Funktion | Kapitel | Zitat / Umsetzung |
|---|---|---|
| Zielfernrohr nur in Slot der Waffe | S19.5 (Lord 11.12. 20:20) | „erst an der Waffe und wirksam, wenn der Spieler es in einen passenden Slot einsetzt. NIE automatisch aufsetzen“ → `WeaponMods`, `Player.AimStep` liest nur `Mods.Installed` |
| Einbauten bleiben erhalten | 06 Gegenstände | „Einbauten … erhalten“ → Export/Import in `SaveSystem.WaffenMods` |
| PiP nur in der Linse | S19.1 | „Vergrößerung nur innerhalb der Linse, Rest unvergrößert“ → `ScopePip`, Sichtfeld bleibt bei Zielfernrohr |
| Zweite Kamera nur beim Zielen | S19.1 / 10d | „läuft nur beim Zielen“ → `Sync`: Update Disabled bei Aim ≤ 0,6 |
| Eigene Modelle, gratis | Grundregel | Rohr/Linse aus Grundkörpern, eigener Shader |
| UI nach UL | 12a | Fenster zum Einsetzen noch offen, kommt mit Rasterinventar (nach UI-Vergleichstafel) |

Liste Z: Vorbild für Mod-Slots = 7 Days (Waffen-Mod-Slots, Lord 11.12. 20:20); Kapitel dazu ist S19.5 (von Lord diktiert). Zielfernrohr-Datenwerte (Zoom, Linse) haben kein Master-Kapitel außer S19.1 „z. B. Rotpunkt 1x, 4x, 8x“; Werte sind eigene Startwerte.

## A (Abnahme)  Test `Zielfernrohr: …` und `Waffen: Mod-Slots …` grün; Suite „Waffen“-Filter 49/49 (Cloud, frischer Import).
## G (Gesamt)  Kein Fenster zum Einsetzen: bis Teil 2 nur per Code/Test. Kein Spielbild.
## M (Maßstab)  Linsenradius 3,0–4,2 cm, Rohr 7–30 cm, Auge 0,45 m (WeaponRig.AimEye).
## P Leistung (vorher/nachher)  **Nicht gemessen.** Cloud ohne GPU. Entwurf: zweite Kamera aus (0 ms) ohne Zielen, 256–512 px beim Zielen, kein MSAA. Messung im Release am Lords PC offen (Regel R, 13,99 ms).
## V (Vorher/Nachher-Bild, 7-Days-Vergleich)  **Offen**, Spielbild aus dem Release am PC fehlt.
## Abweichungen  Sichtfeld-Zoom des Eisenvisiers unverändert. Rotpunkt hat Zoom 1x (Linse zeigt Bild 1:1).
