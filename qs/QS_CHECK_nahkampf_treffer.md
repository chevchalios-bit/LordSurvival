# QS_CHECK – Nahkampf-Treffer-Feedback (Master v19, Nahkampf/Waffen)

**Status:** `dotnet build` grün (0 Fehler). Neuer Test „Waffen: Treffer-Feedback“ bestanden (Cloud, Godot 4.7.2 headless). Die volle Suite lief hier NICHT. Im Waffen-Block fehlen in der Cloud 13 Tests wegen nicht ladender glb (Arme/Waffenmodelle), und zwar genauso auf unverändertem Stand, also nicht durch diese Änderung. Spielbild und Video fehlen, die kommen im PC-Lauf.

## Änderung
- Treffergeräusch: `Player.OnMeleeHit` → `AudioHub.MeleeHit` (nahkampf_treffer_01..14, Sonniss, nicht rot). Der Aufruf fehlte bisher, die Klänge waren nur importiert.
- Haltemoment: `WeaponRig.HitStop`, Schwungzeit friert 0,035–0,09 s ein (Faust leicht, Beil schwer, nach Wucht).
- Kamera-Ruck: `Player.HitKick`, Blick ruckt kurz nach unten, kleines Rollen zur Seite, klingt in ca. 0,15 s ab. Zielrichtung `_pitch` bleibt unverändert. Ersetzt den alten Timer-Roll.
- Mehr Blut je Waffe und Wucht: `VfxSystem.BloodFactor(Wundart, Wucht)` (Faust 0,82, Rohr 1,05, Hammer 1,45, Klinge/Axt 1,59, Grenzen 0,6–2). Skaliert Blut am Körper, Tropfen, Nebel und Bodenspritzer, höchstens 8 Strahlen je Treffer. `Cfg.BloodScale` (Gore-Stufe in den Einstellungen) gilt weiter, bei Gore aus bleibt es 0.
- Blut/Spritzer und Zombie-Reaktion waren schon da (`VfxSystem.ZombieHit`, `Sim.Hit`), nicht doppelt gebaut. Neue Blut-Dateien aus der Fab-Liste: keine nötig, und in `fab_neu_9-12.md` steht kein Blut-/Gore-Eintrag.

## Punkte
- Code-QS-Fixes (PR 94): neuer Test „Treffer-Feedback über den echten Treffer-Pfad“ (Spieler, Sim, Zombie in Reichweite, ein Schlag: OnMeleeHit gerufen, Haltemoment angefordert, Ruck gesetzt, Klang in der Bank; Fehlschlag tut nichts). Gegenprobe: Aufrufe in SwingHit gelöscht → Test rot (gemeldet False, Haltemoment False, Ruck 0). BloodFactor gilt nur für Nahkampf; Schüsse bleiben bei Faktor 1 (wucht-Standard −1).
- Ruck und Zielrichtung: Der Ruck dreht die Kamera bis 0,05 rad für ca. 0,15 s. Strahlen laufen über Cam.GlobalTransform, das Ziel weicht in dieser Zeit leicht ab (`_pitch` bleibt unverändert). Bewusst so, wie bei 7 Days.
- A: Treffer = Klang + Halt + Ruck + Blut. Fehlschlag: nichts davon.
- G: nur Treffer, kein Dauerbetrieb.
- M: Test „Waffen: Treffer-Feedback“ (Haltemoment-Staffel, Ruck, Blutfaktor-Staffel): bestanden.
- P Leistung (Stoppzähler `StopRequests` und `_stopT` im Bildpfad der Rig: eine Ganzzahl und eine Subtraktion, 0 B): je Bild nur zwei Multiplikationen, 0 B je Bild. Der Zeitgeber je Schlag entfällt. Nicht gemessen.
- V Vergleich 7 Days: Haltemoment (0,035–0,09 s) und Ruck sind EIGENE Werte, nicht im 7DtD-Original nachgemessen. Begründung: grobe Schätzung 3–6 Bilder bei 60 fps, Nachmessen im Original steht aus (Ober-QS Punkt 4). Spielbilder vorher/nachher fehlen.
- Master-Abgleich: Rangfolge Lord > Undead Legacy > 7 Days, eigene Werte.

## Master-Abgleich je Funktion (Liste Z, Master v19)
- **Blutmenge:** Kapitel 10f, Abschnitt „Blut“: „Blut ist prozedural. Treffer erzeugen Spritzer in Schlagrichtung, die Menge folgt der Wucht.“ Dazu 10f Gore: „je nach Trefferzone, Wucht, Waffenart und verbleibenden Lebenspunkten“. `BloodFactor` (Wucht und Wundart) setzt genau das um. Budget bleibt nach 10f/04b („feste Obergrenzen“, höchstens 8 Strahlen je Treffer).
- **Treffergeräusch:** kein Kapitel, das Nahkampf-Trefferklänge beschreibt (nur 10f-Trefferreaktion ohne Ton). Vorbild 7 Days: Nahkampf-Treffer spielt ein Fleisch-/Aufprallgeräusch. Verwendet werden die vorhandenen Klänge `nahkampf_treffer_01..14` (Sonniss GDC EULA, nicht rot, Eintrag in LIZENZEN.md).
- **Haltemoment der Waffe:** kein Kapitel, 7-Days-Vorbild: kurzes Stocken des Schwungs beim Treffer. Eigener Wert 0,035–0,09 s, nicht nachgemessen (Messung im PC-Lauf angemeldet).
- **Kamera-Ruck:** kein Kapitel, 7-Days-Vorbild: leichter Kamera-Stoß beim Nahkampftreffer. Eigener Wert, bis 0,05 rad, ca. 0,15 s, nicht nachgemessen.
- Die 10f-Trefferreaktion des Zombies (Wanken, Fallen nach Wucht) bleibt unverändert aus `Sim.Hit`.

## Nachtrag 15.12. (Ober-QS/Leistungsprüfer)
- **Messschalter:** `LS_MESS_TREFFER=<waffe>` (z. B. `rohr`, `axt`) in der Messstrecke: 300 Bilder, Schläge auf einen Zombie 1,3 m vor der Kamera, je Bild Zeit und Bytes des Hauptfadens. Ausgabe: Zeile `TREFFER Messung …` und `treffer_<waffe>_<stamp>.csv`. Zum Gegenlauf mit viel Blut `--gore` auf Höchststufe.
- **Haltemoment/Ruck gegen 7 Days:** im Original nicht messbar. Die Werte sind eigene Werte: Haltemoment 0,035–0,09 s (3–6 Bilder bei 60 fps sind die Schätzung aus dem Spielgefühl, kein Messwert), Ruck bis 0,05 rad, 0,15 s. Begründung: kurz genug, dass kein Schlag träge wirkt, lang genug, dass man den Treffer spürt. Einstellbarkeit: folgt in der Optionenrunde, falls Lord andere Werte will.
- **Test „Nahkampf Leistung je Bild und Axt im Bild“:** Cloud (Godot 4.7.2 headless, voller Import): bestanden, Ausnahmeliste 7DtD 1:1 wie auf main. Der Test hat kein Player-Objekt und keinen Kamera-Ruck, er fährt nur `WeaponRig._Process`. Der Haltemoment greift dort nicht (`_stopT` nur nach `HitStop`). Der PC-Fehler (Machete/Axt/Hammer 0,75–0,85 aus dem Bild) kommt daher nicht aus diesem PR. Nötig vom PC: Log-Zeile des Tests und derselbe Test auf `main` ohne PR 94.

## Nachtrag 15.12. 2: Bytes je Bild im Treffer-Pfad (Ober-QS P1)
- Messung in der Cloud (debug, headless, `LS_MESS_TREFFER=rohr`): Spitzen von 9–21 KB liegen im **Schwungstart** (Bild 1–4 nach dem Schlag) und treten **genauso auf, wenn der Zombie 40 m entfernt steht** (Fehlschlag, kein Code aus PR 94 läuft). Sie gehören zum bestehenden Schwung (Ego7-Clipstart, Zeitgeber), nicht zum Treffer-Pfad.
- Treffer-Pfad selbst, je Schritt gemessen: `HitKick` + `HitStop` + `OnMeleeHit` 0 B, `Sim.Hit` 48 B, `ZombieHit` ohne Effekte 0 B. Gefunden und behoben: `Enum.TryParse` für die Wundart (480 B je Treffer) → einmal je Waffe gelesen (`WoundOf`), danach 0 B. Rest (240 B) ist `Craft.WeaponOf`/`Inv.Wear`, bestand schon.
- Nicht in der Cloud messbar: Blut/Gore-Strahlen (`VfxSystem` läuft headless nicht) und `IntersectRay` je Strahl (Godot-Dictionary). Das bleibt im PC-Lauf; der Faktor erhöht nur die Strahlenzahl (max. 8), nicht den Weg je Strahl.
- Offen für den Eigentümer des Schwungs (Waffen/Animation): 0 B je Schwung (Clipstart ~10–21 KB), unabhängig von PR 94.

## Nachtrag 15.12. 3: 0 B je Treffer (Code-QS)
- Quellen im Treffer-Pfad einzeln gemessen: `Craft.Damage(Inv, Held)` 240 B und `Craft.WeaponOf` + `Inv.Wear` 240 B, beide über `Inventory.Best` (LINQ `OrderByDescending`). Jetzt Schleife mit gleicher Auswahl (beste Qualität, dann bester Zustand, bei Gleichstand das erste Stück). Alle übrigen Schritte (Noise, HitCone, WoundOf, ZombieHit/Zone, Sim.Hit, HitKick, HitStop, OnMeleeHit) 0 B.
- Test „Treffer-Feedback über den echten Treffer-Pfad“ hält die Grenze ≤ 96 B je Treffer fest, gemessen 0 B. `WoundOf` ist gegen `null` abgesichert.
- Volle Suite in der Cloud nach vollständigem Import: 261/261 grün.
- Nicht in der Cloud messbar (headless ohne VfxSystem): Blut-/Gore-Strahlen, `IntersectRay`. Das bleibt im PC-Lauf mit `LS_MESS_TREFFER`.

## Nachtrag 15.12. 4: 21-KB-Spitzen und 256-B-Grundlast gehören nicht zum PR
- Neuer Basis-Lauf: `LS_MESS_TREFFER_BASIS=1` (zusätzlich zu `LS_MESS_TREFFER=<waffe>`): gleiche Messstrecke, aber **kein Schlag**. Cloud (debug, headless, Rohr): Spitzen von **21 424 B** (Bild 13), 12 920 B und 1 600 B treten auch ohne Schlag, ohne Zombie und ohne Treffer auf. Der Wert 21 424 gleicht der PC-Spitze (21 456). Dazu 256 B Grundlast je Bild.
- Ergebnis: Die Spitzen und die Grundlast kommen aus dem Hauptfaden außerhalb von Waffe und Treffer (Messstrecke/Spiel, ungeklärt wo), nicht aus PR 94. Die Waffen-Rig (`WeaponRig._Process`) allokiert im Schwung höchstens 600 B je Bild (Prüfung, keine Zeile darüber). Treffer-Pfad selbst: 0 B (Test).
- Ticket: Quelle der periodischen ~21,4-KB-Allokation und der 256-B-Grundlast im Hauptfaden suchen (Leistungsprüfer/Code-QS), unabhängig von Waffen. Erster Treffer Axt (64,7 ms, Bild 5): Erstbenutzung von Blut/Decal-Material im VfxSystem (bestand schon bei Schüssen), im PC-Lauf mit Vorwärmen prüfen (`VfxWarm`).
