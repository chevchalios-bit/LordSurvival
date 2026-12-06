# Fenster aus den Tafeln 6 und 7 (abgenommen von Lord am 6.12. um 11:50)

Alle Fenster liegen unter `game/src/UI/` und kennen keine Spielregeln außer `Craft`, `Trade` und `BaseBuilder`.
Das Spiel (Main) erzeugt sie, hängt sie an die UI-Ebene und schließt sie über `Close()` des jeweiligen Hosts
(Maus wieder fangen, Spieler freigeben). Gemeinsames Gerüst ist `Kit/UiWindow.cs`: abgedunkelter Hintergrund,
1600 × 900 skaliert, Kopfzeile, Esc schließt, Controller B schließt.

| Fenster | Klasse | Daten | Taste (Vorschlag) | ersetzt in Main |
|---|---|---|---|---|
| Händler | `Trade.TradeWindow(IUiHost, Trader, TraderState, gameMinutes, openQuests, questCount)` | `World.Trade` direkt, vorher `Trade.Refresh` | E an der Theke | `OpenTrader` (Dialog) |
| Kiste, Lagerkiste | `Loot.ContainerWindow(IUiHost, ContainerData)` | eigenes `Inventory` je Kiste | E an der Kiste | Sofort-Beute in `UpdateSearch` |
| Aushang, Aufträge | `Quests.QuestWindow(IQuestHost)` | `QuestView` aus `QuestDef` und `QuestLog` | E am Aushang, O für eigene | `OpenBoard`, `OpenTraderQuests` |
| Tagebuch | `Journal.JournalWindow(IJournalHost)` | `JournalEntry` (Tipps, Funde, Schatzkarten, Herausforderungen) | J | `OpenJournal` |
| Tod | `Death.DeathScreen(DeathInfo, List<RespawnOption>, toMenu)` | Folgen und Orte zum Aufwachen | – | `Hud.Death` mit `BtnRespawn*` |
| Formenmenü | `Build.ShapeMenu(IShapeHost)` | `BShape`, `BMat`, Bestand `bau_*` | im Baumodus, z. B. R gedrückt halten oder Mausrad-Klick | Formwahl in `BaseBuilder` (M2-27b) |
| Charakter | `Character.CharacterWindow(IUiHost, ICharacterHost)` | Werte aus `Survival`, Plätze leer bis Kleidung | C | – |
| Fertigkeiten | `Character.SkillsWindow(ISkillsHost)` | Wissen (`_known`), Herausforderungen; Bereiche leer bis Kapitel 07 | K | – |

## Hinweise zum Verdrahten

- **Kiste:** Beim ersten Öffnen `Inventory.RollLoot(info.Seed, info.Table)` mit Fundqualität in `ContainerData.Box` legen
  und den Bestand je Kiste speichern (statt nur `_looted`). `ContainerData.Changed` wird nach jedem Verschieben gerufen.
  `Slots` 12–18 für Beutekisten, 30 für Lagerkisten. Facts: Ort, Durchsucht, Schloss, Neu gefüllt (Master 01d).
  Die Suchzeit (`SearchTime`) bleibt vor dem Öffnen wie bisher.
- **Händler:** `openQuests` öffnet das `QuestWindow` mit den Aufträgen des Händlers. Nachts geschlossen wie bisher.
- **Aufträge:** `IQuestHost.Accept`, `Abandon` und `TurnIn(id, reward)` rufen die vorhandenen `AcceptQuest`,
  `AbandonQuest` und `CompleteQuest(q, q.Rewards[reward])`. Ziele aus `FactsFor`. `Start` ist der Aushang bzw. Händler,
  `Target` das Ziel. `Aerial` ist dasselbe Luftbild wie für die Karte (`AerialMap.Cached`), `WorldHalf = w.Half`.
  `ShowOnMap` öffnet `MapWindow` und stellt auf den Punkt.
- **Tod:** Optionen in dieser Reihenfolge: Schlafsack (gesperrt ohne `_bed`), Startpunkt, Zufälliger Ort (später),
  Koop (später). `Run` ruft `Respawn(true/false)`. `toMenu` öffnet das Hauptmenü.
- **Formenmenü:** `Choose` setzt Form und Material im Baumodus. `Known` = Station und Wissen für das Material vorhanden.
- **Charakter:** `Wear` und `Unequip` dürfen „kommt später“ melden, bis es Kleidung gibt (Master 06).
- **Reiter im Rucksack:** Die gesperrten Reiter Charakter, Fertigkeiten, Karte, Aufträge und Tagebuch im Kopf von
  `CraftWindow` können jetzt die neuen Fenster öffnen. Das braucht eine Methode im `IUiHost`
  (z. B. `OpenTab(string)`), die ich gern nachreiche, wenn ihr sie wollt.

## Vorschau

`godot --path game scenes/ui_vorschau.tscn` und dann Umschalt+F1 … F12 für die neuen Fenster.
Bilder: `-- --bilder <Ordner> [--nur <Name>]`, Namen: haendler, kiste, lagerkiste, aushang, tagebuch, tod, formen,
charakter, fertigkeiten.
