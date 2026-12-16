# QS_CHECK VFX Wandbruch (Stand 15.12., Zwischenstand, nicht zur Freigabe)
- A (Aufgabe): Staub/Splitter je Material, nach Energie, Richtung beachtet. Code fertig, **keine Bilder**.
- G (Grundregeln): nur Burst-Pools, keine Fremdassets, Deutsch.
- M (Master): v19 Kap. 04d „Bruchflächen zeigen das Innenmaterial“ (Loch/Material), Kap. 04e VFX 0,3 ms CPU / 0,8 ms GPU, Zitat zu prüfen vom Ober-QS.
- Test: `LS_TEST=Vfx` 39/39 grün (inkl. neuer „VFX Wandbruch je Material und Energie“, 2.000 Brüche ohne neue Knoten, 13 B je Bruch, vermutlich Aufwärmen; Regel 0 B noch nachzumessen). Volle Suite nicht gelaufen.
- P (Leistung): nicht gemessen. Konstruktion: 0 neue Knoten je Bruch, höchstens 3 Ausstöße + 1 Licht, Drossel 4 kleine je 0,5 s, Distanz-Cull 70 m. Test VfxTest „Wandbruch“ misst B je Bruch (Godot-Lauf fehlt in der Cloud).
- V: 4 Bilder in `bilder/` (Cloud, lavapipe, flache Testwand, `NUR_WAND=1` in VfxVorschau): Ziegel Dynamit 0,1 s/0,7 s, Beton Zombieschlag, Blech Schuss. Ehrlich: Ziegelstaub noch etwas zu orange, Wolke weich/unrealistisch glatt; Spielbilder mit echtem Bruchloch und 7-Days-Vergleich fehlen. Qualität etwa 6/10.
- Build: `dotnet build` grün.

## Stand 16.12. 00:30 (Spielbilder)
Bilder `spiel_*.png` mit echtem Bruchloch (WandBruchSchau, `LS_WB_VFX=1`, spiel_vorschau, Cloud/lavapipe): Ziegel Dynamit (Loch sichtbar, Staub durchscheinend), Beton Zombie x10 (Loch + weiße Brocken am Fuß), Holz Hammer (Späne, braunes Staubwölkchen). Offen ehrlich: Blech/Schuss zeigt in der Schau keine Funken (Zeitpunkt der Aufnahme oder Funken zu klein, in der Testwand sichtbar), Betonstaub bildet noch eine runde Kugel, kein 7-Days-Vergleichsbild, Release-Messung (P) fehlt. Qualität etwa 7/10.

## Stand 16.12. 06:30
Neu gerendert (Vorschau feuert alle 20 Bilder neu, Drossel aus): Beton Zombie x10 mit Staubfahne + Brocken, Blech Schuss mit Funken (nur Metall, Bewehrung, Explosion). Funken in der Vorschau häufen sich durch das Neufeuern, im Spiel nicht. Offen: Release-Messung P, 7-Days-Vergleichsbild, volle Suite. Qualität etwa 8/10.
