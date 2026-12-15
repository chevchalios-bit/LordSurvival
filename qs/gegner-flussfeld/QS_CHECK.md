# QS_CHECK – Gegner-KI: Flussfeld der Horde (Stufe 1 von 3)

Branch `claude/project-thread-n2mzkf` (= 7n404a + main 1b29852). Stand 15.12.2026 nachmittags. Teile (1) Leichen, (2) Trümmer, (3) Flussfeld im Code; (4) PC-Messung angemeldet.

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
Neuer Test `FlowFieldTest` (5 Prüfungen): Lücke in fester Wand, zerstörbare Wand durchbrochen, Wand öffnet nach Block-Schaltung, 0 B, Zeitbudget. Einzeln ohne Godot gelaufen: 5/5. `dotnet build` des Spiels: 0 Fehler. Volle Suite und Rauchtest: siehe Abschnitt V2 unten.

## Stufe 2 (Zwischenstand): Körperpool für Ragdoll-Puppen und Trümmer
`game/src/Physics/BodyPool.cs`: fester Pool von Jolt-Körpern (Standard 8, einstellbar), nur die Nächsten (MaxDist 40 m), voll → fernster weicht, Schläfer zuerst; Körper ruht 1,5 s → eingefroren (Schlafmodus), nach 12 s frei. Master v19 Kap. 10f „Bei Tod geht die Figur vollständig in die Ragdoll über“, Kap. 10e/10d Obergrenze. Test `BodyPoolPolicyTest` (Auswahlregel) ohne Godot grün.
## Stufe 3: Pool angeschlossen (ae6ac1a, 9025f3c)

| Funktion | Master v19 (wörtlich) | Umsetzung | Test |
| --- | --- | --- | --- |
| Leichenkörper | 10f Reaktionen: „Bei Tod geht die Figur vollständig in die Ragdoll über.“ / Umsetzung: „Hindernisse, Treppen und Gelände wirken auf das Fallen ein.“ | `Physics/CorpsePhysics.cs`: ZombieSim.Kill holt einen Platz (`ICorpseBodies.Take`), Stoß = letzter Treffer (Richtung × Wucht, ≤ 7 m/s), sonst vom Angreifer weg. Flacher Kasten 0,55×0,34×1,7 m, Kippen gesperrt; `Sync` schreibt Lage/Richtung je Physiktakt in `Corpse`, VAT zeigt weiter Umfallen/Liegen. Ring-Überlauf, `Clear`, neu belegter Platz → Leiche bleibt an letzter Stelle (Corpse.Body = Platz+1, 0 = fest, auch für geladene Leichen). | `CorpseBodyLink` (4 Prüfungen, Attrappe) |
| Obergrenze | 10f Leistung: „Volle Ragdoll-Physik nur für nahe Zombies, Startwert 32 gleichzeitig.“ | Einstellung „Leichen- und Trümmerphysik“ (Reiter Bild): aus/8/16/32 Leichen, Standard 32; nur ≤ 40 m; voll → fernster/schlafender weicht | `BodyPoolLive`, `BodyPoolPolicyTest` |
| Trümmer-Brocken | 04d: „Keine Einzelkörper je Block.“ (Netze bleiben zusammengefasst) / 10e Einstellungen in Stufen | `Structure.Broken` (statisch, nur gebaute Strukturen): je zerbrochenes Bauteil ein Brocken 0,36×0,24×0,30 m im Material des Teils, vom Spieler weg; Teppich/Glas/Möbel/Schutt nicht; 0/8/16/24 Brocken, ruhen → frei nach 8 s. Liegender Schutt (AddRubble) unverändert. | `BodyPoolLive` |
| Speicher | 10d/Liste P: 0 B je Bild | Pools vorab, `Sync`/`Tick` ohne Belegung | `CorpseBodyLink`, `BodyPoolLive` (0 B) |
| Messlauf | 10d/10e, LEISTUNG L8 | `LS_MESS_KAMPF=1` mit `--messlauf blutmond`: alle 0,3 s nächsten Jäger ≤ 20 m erschlagen (Treffer + Tod, Ersatz bei 55 m), alle 0,5 s ein Bauteil ≤ 40 m zerbrechen; Logzeile „KAMPF Messung“ alle 10 s | PC-Lauf |

**Grenzen:** Kasten-Puppe, keine Gliedmaßen (VAT ohne Skelett) → Plan Skelett/Real Limbs: https://claude.ai/artifact/B55t1dQ7suj4G8wTYcFmBu. Leichenlage folgt dem Physiktakt (120 Hz) ohne Zwischenbild-Glättung; bewegt sich nur ≤ 1,2 s nach dem Tod. Brocken-Material ohne Bruchkanten-Textur (Bild-QS nach PC-Bild).

## P Leistung (vorher/nachher)
Cloud (headless): Abgleich 2000× über 256 Leichen 0 B; Pool-Takt 600× 0 B. Vorher: keine Körper. Nachher ungemessen im Spiel → PC: `--messlauf blutmond --sekunden 120` je ohne/mit `LS_MESS_KAMPF=1`, Release, Bildzeiten p99, Regel R (kein Bild > 13,99 ms), Physikzeit, Bytes je Bild; Vergleich Einstellung hoch vs. aus.

## V2 Verifikation (Cloud, Godot 4.7.2 mono headless, frischer Import)
- Volle Suite `-- --test` auf ae6ac1a: 282/286. Rot: 3 KI-Zeitmessungen (ZombieCpuBenchmark, HitReactionLoad, BloodMoonHordeLoad, p99 ≈ 3 ms) + `CorpseBodyLink` 0 B (1424 B Stufen-JIT, Aufwärmen ergänzt).
- Ursache KI-Spitzen: Flussfeld fragte bis 3000 Weltzellen je Takt ab (Obstacles.Find + Wasser). Gegenprobe `UseFlow=false`: p99 0,7–0,9 ms. Fix 240155f: `SampleBudget` 300 Abfragen je Takt + Zellen-Zwischenspeicher bei gleichem Fenster (frisch nach `MarkDirty`/Fensterwechsel/8 s). Danach 3 Läufe je Test grün: 1500er p99 1,18–1,53, Treffer p99 1,03–1,28, Blutmond p99 ≈ 1,0–1,2 ms. Neuer Test `FlowFieldSampleBudget` (max 302 je Takt, zweiter Aufbau 0 Abfragen, nach Änderung frisch).
- Volle Suite auf 240155f: 286/287. Rot nur `BloodCrowdSpikes` (bekanntes Cloud-Rauschen); einzeln 3× mit Flussfeld grün (p99 3,2–4,0) und 3× ohne grün (p99 2,5–3,3).
- Rauchtest `-- --smoke` auf 240155f: „Motorfehler: 0“, „alles ok“ (Wand-Einsturz M2 mit Brocken-Haken).
- **P2 offen:** Flussfeld kostet weiter +0,3–0,6 ms p99 gegenüber ohne (Neuaufbau Array.Fill + Heap). Kandidat: kleineres Fenster (128) oder Aufbau nur bei > 20 Jägern. PC-Messung entscheidet.
- **Fallen (Lord 15.12. 12:47):** keine Sonderbehandlung; Fallen sind Bauteile in BaseBuilder → IsBuildBox/BuildHits wie Blöcke (mit Fallen-Thread abgestimmt).

## Nachbesserung Ober-QS 15.12. (Code-QS FREI 8/10 auf 404dedcc)
1. Standard „Leichen- und Trümmerphysik“ bis zur PC-Messung auf **niedrig (8 Leichen / 8 Brocken)**; Ziel „hoch“ (Master 10f „Startwert 32 gleichzeitig“) erst nach Nachtlauf 16.12. (Liste P). Hinweis im Menütext.
2. Neuer Test `CorpseDeathInTick`: echter Tod im Sim-Takt (`Update` + `Hit` + `Damage`/`Kill` + Leichenkörper + Ersatz-Spawn + `Sync`), 600 Takte mit 600 Toden nach Aufwärmen: **0 B**, 300 Körper geholt; prüft auch Standardstufe 1. Gegenprobe mit 16-B-Ballast in `Kill`: 24000 B → rot (Test greift).
3. Bildsicht Ragdoll/Brocken nach dem Nachtlauf an die Bild-QS (Cloud-Video: /mnt/project-files/gegner_ki/horde_leichen.mp4, Befund Stoß ~1 m, Brocken klein).

## Quellenprüfung (Dauerregel Lord 15.12. 18:16)
- Flussfeld: Godot NavigationServer3D (NavMesh/Agents) geprüft als Alternative – Wegsuche je Agent und NavMesh-Neubacken nach Blockzerstörung sind für ≥ 100 Jäger teurer als ein gemeinsames Feld; 7 Days hat keine übernehmbaren Daten dafür (Engine-Code, nicht in Mods). Eigenbau bleibt.
- Körperpool: nutzt Jolt (in Godot eingebaut) direkt, kein Fremd-Addon nötig.
- Leichen-/Brocken-Optik: nutzt vorhandene VAT-Zombies und Blockmaterialien, keine neuen Assets.
- Für den Skelett-/Real-Limbs-Plan vor Schritt 1 zu prüfen: geriggte Zombie-Modelle in Lords Fab-Bibliothek/BlenderKit, Mixamo-Rig für die MakeHuman-Modelle, 7-Days-Ragdoll-Werte (Gelenkgrenzen) als Richtwerte.

## Spielnachweis (Prüfliste W, Lord 15.12. 19:24)
- **Weg:** echtes Spiel (Main, Welt LORD-16) `LS_MESS_KAMPF=1 godot --headless --path game -- --messlauf blutmond --sekunden 40` (Cloud, Debug-Build, Standard „niedrig“ 8/8). Spieler läuft die Strecke, 120 Blutmond-Jäger, alle 0,3 s ein Treffer + Tod, alle 0,5 s ein Bauteil zerbrochen.
- **Ergebnis (Logzeilen „KAMPF Messung“, nach ~50 s):** getötet 98, Bauteile zerbrochen 56, Leichenkörper gestartet 95 (abgelehnt 3, geschlafen 64, gleichzeitig aktiv höchstens 8 = Obergrenze), Brocken gestartet 99 (aktiv höchstens 8), Flussfeld lenkt 50–79 Zombies je Takt, 55 Neuaufbauten.
- **Gegenprobe:** gleicher Lauf mit `LS_AUS=flussfeld,koerperphysik` (neu in Main, f7f6c33): Leichenkörper 0, Brocken 0, Flussfeld gelenkt 0, Neuaufbauten 0. Speicherbelegung je Bild Haupt-Thread 31,9 KB (an) gegen 33,3 KB (aus) → die Belegung kommt aus dem Messlauf selbst (Structure.Kill/Spawn), nicht von Flussfeld/Pool.
- **Release-Beleg:** steht aus → Nachtlauf 16.12. auf Lords PC (Leistungsprüfer angemeldet: blutmond mit/ohne LS_MESS_KAMPF=1, dazu Release-Bild), danach Bild-QS.
