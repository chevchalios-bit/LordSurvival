# QS_CHECK Rezeptketten (Entwurf 19.12.)
Master: Kap. 08 Herstellen (Master v20), Lords Dauerregel 8.12. (Rezepte/Stationen/Ketten wie Undead Legacy), BOARD M4-13/M4-14, SPIELREGELN Abschnitt 7.
- **A (Abnahme):** Entwurf. Daten `game/data/rezepte_ketten.json` (49 Gegenstände, 56 Rezepte), Loader `Actors/RecipeChains.cs`, 6 neue Stationen (Brennofen, Schmelzofen, Mörser, Gerbstation, Pökelfass, Kochstelle) hinten an `StationKind` (Spielstände bleiben gültig), Platzhalter-Optik in Main.cs. Schrott bleibt Rohstoff und ist einschmelzbar (Lord 19.12.).
- **G (Grundlage):** Mengen sind Annahmen aus SPIELREGELN Abschnitt 7. UL recipes.xml wurde NICHT neu gelesen (Ordner nicht freigegeben, Lord: später). Abgleich steht aus.
- **M (Maßstab/Master):** keine Weltänderung, alte Seeds unberührt.
- **P (Leistung):** nur statische Daten beim Start (einmalig, ~80 Zeilen JSON); keine Last je Bild. Messung nicht nötig, nicht gemessen.
- **V (Test):** `dotnet build` grün (27 Warnungen wie vorher). Neuer Test `GameDesignTest` „Rezeptketten“ geschrieben, in der Cloud NICHT gelaufen (Godot-Import fehlt). Ersatzprüfung per Skript über die JSON: alle Zutaten erreichbar, alle Gegenstände definiert, jedes Zwischenprodukt hat ein Rezept. Volle Suite und Rauchtest stehen aus (PC).
- **Offen:** Erz-Gegenstände doppelt in PR 107 möglich (TryAdd, kein Konflikt erwartet); Icons/Modelle der neuen Stationen; Pökelfleisch/Rohhaut/Fleisch noch ohne Quelle (Tiere) und Essen nicht verdrahtet; altes Übergangsrezept Benzin aus Holzkohle bleibt.

## Phase 1 und 2 (19.12.)
- Phase 1 Steinzeit-Start (M4-13): Äste, Fasern, Seil, Harz, Klebeband; Steinaxt/-hacke/-schaufel aus der Hand (gleiche IDs wie Schmiede-Werkzeug, Güte 1). Händler zahlen höchstens den Herstellwert (BuyBase), kein Arbitrage-Loch.
- Phase 2 Stationsstufen (M4-14): `StationState.Level` (1–3, alte Spielstände = 1), `Recipe.Level`, Ausbau-Rezepte `ausbau_*` für Werkbank, Schmiede, Schmelzofen, Chemie, Brennofen. Stufe −15 % bzw. −30 % Arbeitszeit, Stufe-2/3-Rezepte gesperrt bis zum Ausbau (Alu, Gold, Silber, Bronze, Messing, Stahl, Draht, Benzin aus Ölschiefer). Anzeige „Stufe n von 3“ im Stationsfenster. Test im Rezeptketten-Test (Sperre, Ausbau, Reihenfolge, Tempo).
- Offen: Ausbau-Optik (Modell je Stufe), Stufen für Ballistik/Kochstelle/Betonmischer, Ausgabe-voll-Sperre gilt auch beim Ausbau (kleiner Randfall), Tests laufen erst mit der Suite am PC.

## Phase 3a (19.12.): Wissen
- Neues Wissen „Metallurgie“ (Bronze, Messing, Stahl, Aluminium, Gold, Silber) und „Baustoffkunde“ (Glas, Zement aus Kalk); „Elektrik“ sperrt Kupferdraht, „Schmieden“ den Schmelzofen-Bausatz. Quelle wie bisher: Forschungsunterlagen lesen (zufälliges unbekanntes Wissen) bzw. Übung. Daten im Block `wissen` von rezepte_ketten.json.
- Befund PR 104: UL-Bücher (19 Serien) geben Kampf-/Skill-Boni, KEINE Rezepte. Rezept-Freischaltung in UL läuft über Forschung an Stationen (recipes_research.xml). Volles Forschungssystem (Forschungspunkte, Baum) = eigener Vorschlag, nicht gebaut.
