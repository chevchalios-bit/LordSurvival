# QS_CHECK Ladebildschirm-Prototyp (18.12.2026)
Master v19 S19 (Rabenmark-Lore), Kap. UI nach docs/wissen/ui-design. Stand: **Prototyp**. `dotnet build` des Projekts: 0 Fehler (18.12., Cloud, dotnet 8 + Godot 4.7.2 mono). LadeTest 6/6 grün als eigenständiger Lauf (nur Datenklassen, ohne Godot-Import). Volle Suite und Godot-Szene noch nicht gelaufen.

- **A (Abnahme):** Entwurf mockup_v3.jpg (HTML-Mockup, kein Spielbild). Ehrliche Note ~7/10. Fehlt zu 9: Fotomotive in Endgrafik, Papierspuren, echte Spielansicht.
- **G (Gegenprobe):** Lord-Urteil 18.12. auf v1: „maximal 6/10, zu wenig Charakter" → v2/v3 mit Karte, Stempel, wandernder Marker.
- **M (Mehrkern):** Reine Daten (LadeDaten), eigener Random je Bildschirm, kein gemeinsamer Zustand.
- **P (Leistung):** nicht gemessen. Vorgabe: 0 B je Bild; _Process setzt Texte nur bei Änderung, Route zeichnet nur bei neuem Prozentwert; Polylinie je Redraw legt eine kleine Liste an (vor Messung prüfen, ggf. Puffer wiederverwenden).
- **V (Vorher/Nachher):** Es gibt kein Vorher (kein Ladebildschirm). Spielbilder folgen nach Bau.
- **Offen:** frischer `--import` und volle Suite `-- --test`, Vorschau-Szene (LadeBildschirm einmal in Godot sehen), Verdrahtung in Main.cs (Spiel-Thread: SetzeFortschritt), Hintergrundmotive, Lore-Sätze von Lord absegnen.
