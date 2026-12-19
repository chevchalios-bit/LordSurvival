# QS_CHECK Menü-Einstellungen verdrahten (0.44, Cloud, 19.12.)

**A (Anspruch):** Lord „Alles ja“ (17.12.): die Einstellungen aus `game/data/spieleinstellungen.json` mit `eingebaut: false` sollen wirken, Werte und Verhalten wie 7 Days / Undead Legacy, nichts erfunden, Fehlendes als offen markieren. Master v19 Kap. 10e/12 (Einstellungen), R-E1 in `docs/SPIELREGELN.md`. Zombie-Dichte ist bewusst entfernt und nicht verdrahtet.

**Quellenprüfung (Quelle → Wert):** 7DtD `serverconfig.xml` und `Data/Config` (Lord gab lesend frei, 18.12.): LootRespawnDays 7, AirDropFrequency 72 Spielstunden, AirDropMarker true, LandClaimSize 41, LandClaimOnlineDurabilityModifier 4, StormFreq 100 (0 = aus), QuestProgressionDailyLimit 4, DayLightLength 18, DropOnQuit 0/1/2/3, BlockDamagePlayer/AI/AIBM 100, BiomeProgression true, GameDifficulty 0–5. **Unsere Standards bleiben das bisherige Spiel** (R-E1: Standard ändert nichts): Tageslicht 14 h (bisherige Uhr 6–20), Beute neu 0 (nie), Luftabwurf 0 (aus), Tageslimit 0 (unbegrenzt). Abweichung von 7DtD-Standard = Lords Entscheid (Frage unten).

**G (Gebaut), je Schlüssel:**
| Schlüssel | Wirkung | Ort |
|---|---|---|
| tageslicht | Sonnenstunden, Mitte 13 Uhr | `WorldClock.DaylightHours`, `GameRules.Apply` |
| blutmond_an | aus: keine Warnung, keine neue Nacht (laufende endet) | `BloodMoon.Enabled/Phase/Tick` |
| hordenzombies_je_spieler | `BloodMoon.EnemyCount`, gewinnt gegen den alten Menü-Slider, wenn gesetzt | `GameRules.Apply` |
| zombie_tempo_blutmond | Faktor auf Hordenzombies (BloodMark) beim Jagen | `ZombieSim` |
| blockschaden_spieler / _zombies / _blutmond | Faktor auf Spielerschlag, Zombieschlag, Blutmond-Zombieschlag gegen Bauten und Türen | `Main.StructureDamage`, `ZombieSim.BlockFactor` |
| beute_respawn | durchsuchte Beutekiste würfelt nach N Tagen neu (Tag im Spielstand) | `Containers.Due/Reset`, `Main.RefillIfDue` |
| luftabwurf, luftabwurf_markierung | alle N Tage Versorgungskiste 120–260 m vom Spieler, Marke auf Karte und Kompass | `Main.UpdateAirdrop` |
| beenden_verlust | Rucksack bleibt beim Beenden liegen (Gürtel/Rucksack = alles, wie tod_verlust) | `Main.ApplyQuitLoss` |
| landclaim_groesse, landclaim_schutz | Landanspruchsblock (neue Station): Bauteile im Quadrat halten Zombieschlägen ×Schutz stand | `Main.ClaimDivisor`, `StationKind.Landanspruch` |
| auftraege_je_tag | Aufträge über dem Limit: Belohnung ja, Händlerruf (Fortschritt) nein | `Main.QuestCountsToday` |
| haendler_preise | Spieler zahlt ×F, Ankauf ÷F | `Trade.SellPrice/BuyPrice` |
| sturm_haeufigkeit | Gewitter-Anteil 6 % × F, 0 = nie | `EnvController.PickWeather` |
| debug_menue | F10 und F12 an/aus | `DebugMenue.DebugTaste` |
| Menü | alle eingebauten Regeln im Spiel-Tab (Spielregeln), gespeichert in `user://spieleinstellungen.json` | `SettingsWindow.SpielRegeln` |

**OFFEN (nicht geraten):**
- **Schwierigkeit:** Mechanismus (Tabelle `schwierigkeit_stufen`, wirkt auf Schaden erhalten/gegeben) ist da, die Faktoren des Vorbilds stehen nicht in den lesbaren Dateien; bis Lord sie liefert Faktor 1, Schlüssel bleibt `eingebaut: false`.
- **Biom-Gefahren (biom_fortschritt):** gibt es im Spiel noch nicht, Werte stünden in buffs.xml (Gerät war getrennt, nicht gelesen). Nichts gebaut.
- **Luftabwurf-Inhalt und genauer Abwurfort:** hier Tabelle „lager“, Quelle (7DtD loot.xml, UL) nicht gelesen.
- **Landanspruchsblock:** Rezept (Werkbank: 10 Stein, 6 Schrott, 60 s) und Grundwert 300 sind ANNAHMEN (die Fortschrittsprüfung der Suite verlangt ein Rezept); Vorbildwerte nicht gelesen, Lord prüft.

**M (Messung/Test):** Tests `Regel 0.44: Menü-Einstellungen wirken …` und `… Standardwerte … ändern nichts` in `GameDesignTest`; `WiredKeys` auf die 36 eingebauten Schlüssel erweitert. Ergebnis: siehe unten (Zeile „Testlauf“).

**Testlauf:** GameDesignTest + ProgressionTest 64/64 grün (Cloud, Godot 4.7.2 headless). Erste volle Suite 333/334 (Fehler: Landanspruch ohne Rezept, behoben); zweite volle Suite: siehe Nachtrag.

**Spielnachweis:** Cloud ohne Grafik: Regeln per Test belegt; echtes Spiel (Menüzeilen, Luftabwurf-Marke, Landanspruch-Block aufstellen) noch NICHT gesehen, am PC im nächsten Lauf prüfen (kein PC-Lauf in diesem Auftrag).

**Hash-Test:** kein Weltgenerator geändert (`WorldGen`, `Landscape`, `ls-gen` unberührt); die Seed-Tests der Suite laufen mit.

**P (Leistung):** nur statische Faktoren (Float-Felder), je eine Multiplikation im Zombietakt (Blockschlag, Jagen), `RefillIfDue` je Blick auf eine Kiste (ein Wörterbuchzugriff), `UpdateAirdrop` im 0,5-s-Takt (ein Vergleich). Keine Belegung je Bild. Messung vorher/nachher im Release: offen (kein PC-Lauf).

**V (Vergleich Vorbild):** 7DtD serverconfig (Standards siehe oben); Händlerpreise sind eigen (kein Vorbild).

**Fragen an Lord:** (1) Tageslicht-Standard 14 h lassen oder auf 7DtD 18 h? (2) Beute neu / Luftabwurf / Tageslimit mit 7DtD-Standard (7 Tage / 3 Tage / 4) starten? (3) Landanspruchsblock: Rezept/Preis so lassen oder aus 7DtD/UL nachtragen?

**Nachtrag Testlauf:** zweite volle Suite nach frischem Import: 334 bestanden, 0 fehlgeschlagen (Cloud, headless). Rauchtest (`--smoke`) nicht gelaufen (keine Welt-/POI-Änderung; Grafik braucht PC).
