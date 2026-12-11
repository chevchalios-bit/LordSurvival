# QS_CHECK – Nahkampf-Treffer-Feedback (Master v19, Nahkampf/Waffen)

**Status:** `dotnet build` grün (0 Fehler). Neuer Test „Waffen: Treffer-Feedback“ bestanden (Cloud, Godot 4.7.2 headless). Die volle Suite lief hier NICHT. Im Waffen-Block fehlen in der Cloud 13 Tests wegen nicht ladender glb (Arme/Waffenmodelle), und zwar genauso auf unverändertem Stand, also nicht durch diese Änderung. Spielbild und Video fehlen, die kommen im PC-Lauf.

## Änderung
- Treffergeräusch: `Player.OnMeleeHit` → `AudioHub.MeleeHit` (nahkampf_treffer_01..14, Sonniss, nicht rot). Der Aufruf fehlte bisher, die Klänge waren nur importiert.
- Haltemoment: `WeaponRig.HitStop`, Schwungzeit friert 0,035–0,09 s ein (Faust leicht, Beil schwer, nach Wucht).
- Kamera-Ruck: `Player.HitKick`, Blick ruckt kurz nach unten, kleines Rollen zur Seite, klingt in ca. 0,15 s ab. Zielrichtung `_pitch` bleibt unverändert. Ersetzt den alten Timer-Roll.
- Mehr Blut je Waffe und Wucht: `VfxSystem.BloodFactor(Wundart, Wucht)` (Faust 0,82, Rohr 1,05, Hammer 1,45, Klinge/Axt 1,59, Grenzen 0,6–2). Skaliert Blut am Körper, Tropfen, Nebel und Bodenspritzer, höchstens 8 Strahlen je Treffer. `Cfg.BloodScale` (Gore-Stufe in den Einstellungen) gilt weiter, bei Gore aus bleibt es 0.
- Blut/Spritzer und Zombie-Reaktion waren schon da (`VfxSystem.ZombieHit`, `Sim.Hit`), nicht doppelt gebaut. Neue Blut-Dateien aus der Fab-Liste: keine nötig, und in `fab_neu_9-12.md` steht kein Blut-/Gore-Eintrag.

## Punkte
- A: Treffer = Klang + Halt + Ruck + Blut. Fehlschlag: nichts davon.
- G: nur Treffer, kein Dauerbetrieb.
- M: Test „Waffen: Treffer-Feedback“ (Haltemoment-Staffel, Ruck, Blutfaktor-Staffel): bestanden.
- P Leistung: je Bild nur zwei Multiplikationen, 0 B je Bild. Der Zeitgeber je Schlag entfällt. Nicht gemessen.
- V Vergleich 7 Days: Haltemoment (0,035–0,09 s) und Ruck sind EIGENE Werte, nicht im 7DtD-Original nachgemessen. Begründung: grobe Schätzung 3–6 Bilder bei 60 fps, Nachmessen im Original steht aus (Ober-QS Punkt 4). Spielbilder vorher/nachher fehlen.
- Master-Abgleich: Rangfolge Lord > Undead Legacy > 7 Days, eigene Werte.
