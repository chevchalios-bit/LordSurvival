# QS_CHECK Rezeptketten (Entwurf 19.12.)
Master: Kap. 08 Herstellen (Master v20), Lords Dauerregel 8.12. (Rezepte/Stationen/Ketten wie Undead Legacy), BOARD M4-13/M4-14, SPIELREGELN Abschnitt 7.
- **A (Abnahme):** Entwurf. Daten `game/data/rezepte_ketten.json` (43 Gegenstände, 39 Rezepte), Loader `Actors/RecipeChains.cs`, 6 neue Stationen (Brennofen, Schmelzofen, Mörser, Gerbstation, Pökelfass, Kochstelle) hinten an `StationKind` (Spielstände bleiben gültig), Platzhalter-Optik in Main.cs. Schrott bleibt Rohstoff und ist einschmelzbar (Lord 19.12.).
- **G (Grundlage):** Mengen sind Annahmen aus SPIELREGELN Abschnitt 7. UL recipes.xml wurde NICHT neu gelesen (Ordner nicht freigegeben, Lord: später). Abgleich steht aus.
- **M (Maßstab/Master):** keine Weltänderung, alte Seeds unberührt.
- **P (Leistung):** nur statische Daten beim Start (einmalig, ~80 Zeilen JSON); keine Last je Bild. Messung nicht nötig, nicht gemessen.
- **V (Test):** `dotnet build` grün (27 Warnungen wie vorher). Neuer Test `GameDesignTest` „Rezeptketten“ geschrieben, in der Cloud NICHT gelaufen (Godot-Import fehlt). Ersatzprüfung per Skript über die JSON: alle Zutaten erreichbar, alle Gegenstände definiert, jedes Zwischenprodukt hat ein Rezept. Volle Suite und Rauchtest stehen aus (PC).
- **Offen:** Erz-Gegenstände doppelt in PR 107 möglich (TryAdd, kein Konflikt erwartet); Icons/Modelle der neuen Stationen; Pökelfleisch/Rohhaut/Fleisch noch ohne Quelle (Tiere) und Essen nicht verdrahtet; altes Übergangsrezept Benzin aus Holzkohle bleibt.
