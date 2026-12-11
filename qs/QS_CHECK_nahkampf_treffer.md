# QS_CHECK – Nahkampf-Treffer-Feedback (Master v19, Nahkampf/Waffen)

**Status: NICHT GEPRÜFT im Spiel.** Die Cloud hat weder Godot noch dotnet. Es wurde nichts gebaut und kein Test lief. Build, Test und Spielbild folgen auf Lords PC.

## Änderung
- Treffergeräusch: `Player.OnMeleeHit` → `AudioHub.MeleeHit` (nahkampf_treffer_01..14, Sonniss, nicht rot). Der Aufruf fehlte bisher, die Klänge waren nur importiert.
- Haltemoment: `WeaponRig.HitStop`, Schwungzeit friert 0,035–0,09 s ein (Faust leicht, Beil schwer, nach Wucht).
- Kamera-Ruck: `Player.HitKick`, Blick ruckt kurz nach unten, kleines Rollen zur Seite, klingt in ca. 0,15 s ab. Zielrichtung `_pitch` bleibt unverändert. Ersetzt den alten Timer-Roll.
- Blut/Spritzer und Zombie-Reaktion waren schon da (`VfxSystem.ZombieHit`, `Sim.Hit`), nicht doppelt gebaut. Neue Blut-Dateien aus der Fab-Liste: keine nötig, und in `fab_neu_9-12.md` steht kein Blut-/Gore-Eintrag.

## Punkte
- A: Treffer = Klang + Halt + Ruck + Blut. Fehlschlag: nichts davon.
- G: nur Treffer, kein Dauerbetrieb.
- M: Test „Waffen: Treffer-Feedback“ (Haltemoment-Staffel, Ruck klingt ab), ungelaufen.
- P Leistung: je Bild nur zwei Multiplikationen, 0 B je Bild. Der Zeitgeber je Schlag entfällt. Nicht gemessen.
- V Vergleich 7 Days: Werte nach Gefühl (3–6 Bilder Halt), nicht ausgelesen. Spielbilder vorher/nachher fehlen.
- Master-Abgleich: Rangfolge Lord > Undead Legacy > 7 Days, eigene Werte.
