# QS_CHECK Beta 0.43.1: Tab-Taste, Schatzkarte, Looten, 7-Days-Bedienung (17.12.)

**A (Anspruch):** Lord 17.12. 14:17/14:29/14:34: „Tab geht oft nicht“, „Schatzkarte nicht im Rucksack“, „Looten bricht bei Kamerabewegung ab, alles wie 7 Days“.
Master v19 Kap. 09 (Zeile 511): „Herausforderungen und Schatzkarten unabhängig verfolgen“; Schatzkarte ist seltene Beute (SPIELREGELN M5-04).

**G (Gebaut):**
- **Tab, Wurzel:** Vorgebaute, nur ausgeblendete Fenster (Formenmenü `ShapeCell`, Rucksack, Kiste) halten den GUI-Fokus auch im Spiel ohne Fenster (Smoke-Beleg: Fokus `ShapeCell` ohne offenes Fenster). Godot gibt Tab dann an den Fokuswechsel, Leertaste/Enter an das Feld, bevor `_UnhandledInput` sie sieht. Behebung: `Main._Input` gibt den Fokus bei jedem neuen Tastendruck ab, wenn kein Fenster, keine Pause, kein Todesbild offen ist (`UiFocus.Release`); zusätzlich beim Schließen jedes Fensters (`CloseWindow`).
- **Schatzkarte:** bleibt als Gegenstand im Rucksack bis das Versteck ausgegraben ist (`Treasure.Unread/Missing`, Take beim Fund). Alte Stände werden einmal aufgefüllt, neue Stände speichern `SaveData.MapItems`, ein Verkauf bleibt verkauft.
- **Looten (7 Days):** Fenster öffnet sofort, Balken läuft (`ContainerWindow.SetSearch`), Inhalt erst am Ende, „Alles nehmen“/„Stapel auffüllen“ während der Suche gesperrt. Kamerabewegung bricht nicht ab. Fenster schließt bei mehr als 4,2 m Abstand (`BoxReach`).
- **Ducken:** C/Strg schaltet um (`Player.NextCrouch`), Sprint nach vorn, Leiter, Schwimmen, Fahrzeug stellen auf.
- **Einstellungen verdrahtet:** `blockschaden_spieler/zombies/blutmond`, `zombie_tempo_blutmond` (Standard 100 %, nichts ändert sich).

**M (Messung/Test, Spielweg statt Quelltext):**
- Rauchtest „Spielweg 17.12.“ in `Main.cs` fährt echte Eingaben: Tab per `Viewport.PushInput` dreimal auf/zu, Ducken per `Input.ActionPress`, Kiste suchen (`StartSearch`), Kamera wegdrehen, Weggehen.
- **Rote Gegenprobe (alle drei Fixes gleichzeitig entfernt):** `beleg_rot_ohne_fix.txt`: Tab 0/3 (Fokus `ShapeCell`), Ducken an False, Suche bricht ab. **Grün mit Fixes:** `beleg_gruen_mit_fix.txt`: Tab 3/3, Ducken an/aus True, Fenster sofort, Balken, Suche läuft trotz Kamera weg (Gegenprobe: `LookContainer != id` war True, die alte Regel hätte abgebrochen), fertig, schließt bei 14 m.
- Einheitentests in `GameDesignTest`: Schatzkarte-Zählung, `UiFocus.Release`, `NextCrouch`, Blockschaden/Tempo-Regler.
- Volle Suite und Rauchtest: Ergebnis siehe Abgabemeldung (Kopf-Commit).

**P (Leistung):** `Main._Input` läuft nur bei neuen (nicht wiederholten) Tastendrücken, bei Fokus = null kein Aufruf mit Belegung. Kein Code je Bild neu außer der Suchfortschritts-Anzeige (nur während des 1,3-s-Suchens). Kistenfenster bleibt das vorgebaute Fenster (Rebind), Rauchtest „Kistenfenster“: erstes Öffnen 7,99 ms, schlechtestes Bild 7,8 ms, 0 neue Knoten. Messung im Release am PC steht aus (Cloud).

**V (Vergleich Vorbild 7 Days):** Aus Vorbildkenntnis, keine 7-Days-Dateien gelesen: C schaltet Ducken um; Lootfenster öffnet sofort mit Suchbalken, Kamerabewegung bricht nicht ab; Fenster schließt beim Weggehen. Tab/I = Inventar stimmt. Nicht verglichen: Zombies, Waffen, Bauen, Welt außer den vier verdrahteten Reglern (Vergleichsliste `/mnt/project-files/spielgefuehl/VERGLEICHSLISTE_7DTD_UL.md`).

**Master-Abgleich / offen:** Nicht gespielt am PC. 15 von 38 Einstellungen weiter ohne Wirkung (Liste im Bericht an Lord). Das Schließen bei 4,2 m und die Suchzeit 1,3 s sind Schätzwerte, kein 7-Days-Messwert.
