# QS_CHECK Klang-Aufrufstellen (Spiel-Thread, 15.12.)
- Master v19 Kap. 03 (Wetter) / 12 (Klang), KLANGREGELN 3: „Je Bild Precip/Wind/Indoor, bei Ereignissen Lightning/Footstep“ (AudioHub-Kopfkommentar, Sound-Thread API nach PR #96).
- EnvController.Tick: hub.Precip(RainAmt,0), SetWind(WindFuer(Wetter,Wolken,Regen)), Indoor(IndoorFactor) je Bild; Blitz: `_flash = AudioHub.Strike(0.8f)` (Helligkeit nach Entfernung, Donner nach d/343 s). Ohne Hub (Tests, --ohne-klang) nichts.
- Player: Schritt je 1,9 m Bodenweg (nur am Boden, nicht im Rutschen), AudioHub.Footstep(pos, GroundSurfaceNow(), Geschwindigkeit); Dateien fehlen noch → still.
- Test: „Klang Verdrahtung: Wetter“ (Wind-Ordnung klar<Regen<Gewitter, Hub-Zustand, Blitzhelligkeit 0,25–1).
- Leistung P: 0 B je Bild im Wetterpfad (keine Zuweisung, nur Feldwerte); Schritt-Pfad nur je Schritt (GetSlideCollision allokiert, ~alle 0,3 s).
- Test fährt jetzt echten EnvController (Tick) und Player (_PhysicsProcess) mit echtem Hub; Gegenprobe (Hub-Zeilen/Footstep entfernt) = rot, belegt. Schrittschlüssel je Untergrund gecacht.
- Offen (nicht angeschlossen): Untergrund-Quelle Main.SurfaceUnderPlayer (Außen immer erde, gebaut beton = Rest, ausdrücklich offen), Ambience (Biom am Spieler, kein Sampler vorhanden), Dachart/Raumart bei Indoor (Standard Holz/Haus), Schnee, Player.GroundSurface-Quelle aus Main (Standard erde/beton), Tür-/Zombie-/Nahkampf-Laute.
- Kein Bildinhalt. Maße/Schrift/Logos: entfällt. Hörabnahme Lord steht nach PR #96 aus.
