# QS_CHECK – Gegner-KI: Flussfeld der Horde (Stufe 1 von 3)

Branch `claude/project-thread-7n404a`. Stand 15.12.2026. Nur Teil (3) des Auftrags; Ragdoll (1), Trümmer (2) und PC-Messung (4) folgen.

## Master-Abgleich (v19)
- Kap. 10 „Wahrnehmung“: „Wege nach Geländeänderungen neu bewerten.“ → Feld rechnet bei Block-Schaltung (`StaticGrid.Version`) und spätestens alle 2 s neu.
- Kap. 10c „Simulation“: „… sichtbare entfernte Gruppen mit vereinfachten Animationen und gestaffelter Wegsuche“ → ein Feld für alle, Aufbau in Zeitscheiben (3000 Zellen/Takt), Abfrage O(1) je Figur.
- Kap. 10d / 10e: 0 B je Bild, Bildzeit-Budget → alle Puffer vorab, Test belegt 0 B.
- Kap. 04/10 (eigene Bauten einschlagen): Bauten sind „weich“ (Zuschlag 7 m Umweg), feste Hindernisse gesperrt.

## A (Aufgabe) / G (Grenzen)
Nur Verfolger (Chase) draußen, Spieler draußen, LOD 0/1, nicht auf Brücken/Treppen/im Haus; dort bleibt die alte Steuerung. `ZombieSim.UseFlow=false` schaltet zurück. Welt-Hashes unberührt (keine Weltänderung).

## M (Messung) / P Leistung
Ohne Engine (dotnet, Release, 192×192): Aufbau 0,038 ms/Takt, 150 Abfragen 0,013 ms/Takt, 0 B Belegung. Messung im Spiel (Hordennacht ≥ 100 Zombies, Release) **steht aus**, geht über den Leistungsprüfer auf Lords PC.

## V (Verifikation)
Neuer Test `FlowFieldTest` (5 Prüfungen): Lücke in fester Wand, zerstörbare Wand durchbrochen, Wand öffnet nach Block-Schaltung, 0 B, Zeitbudget. Einzeln ohne Godot gelaufen: 5/5. `dotnet build` des Spiels: 0 Fehler. **Volle Suite (-- --test) und Rauchtest nicht gelaufen** (Cloud ohne Godot-Editor).
