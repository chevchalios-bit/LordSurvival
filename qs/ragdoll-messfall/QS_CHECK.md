# QS_CHECK – Ragdoll-Messfall (echte Gelenk-Ragdolls, nur Messung)

Branch `claude/project-thread-s6dacw` (Basis main af0713c). Stand 17.12.2026 abends. Auftrag Lord 17.12. 21:34 (Karte „Nur Messfall jetzt“), vorher 21:30 „Nur rechnen und planen, noch nichts bauen“. Plan: https://claude.ai/artifact/7Sd3FJnVxMZGKAfk2CfM6Q

## Master-Abgleich (v19)
- Kap. 10f Leistung: „Volle Ragdoll-Physik nur für nahe Zombies, Startwert 32 gleichzeitig.“ → Messfall mit 30 Puppen, nur ≤ 40 m, feste Obergrenze.
- Kap. 10f Reaktionen: „Bei Tod geht die Figur vollständig in die Ragdoll über.“ → noch NICHT im Spiel verdrahtet (Stufe A/B im Plan); Leichen laufen weiter über den Quader-Pool.
- Kap. 10d/10e: 0 B je Bild, Bildzeit-Budget; LEISTUNG.md Zeile PHYS-01 „Ragdolls (32 gleichzeitig) 0,80 ms Physik“.

## A (Aufgabe) / G (Grenzen)
- `game/src/Physics/RagdollPool.cs`: `RagdollStandard` (12 Teile, 11 Gelenke über UE-Mannequin-Knochennamen, Körperrahmen aus der Ruhelage, Masse 72 kg) und `RagdollPool` (fester Pool, PhysicalBoneSimulator3D + PhysicalBone3D auf Jolt, Warteschlange, höchstens 4 Starts je Physikschritt, Verdrängung wie BodyPool/PoolPolicy, Schlaf nach 1 s Ruhe, frei nach 8 s).
- Testkörper `game/assets/zombies/ragdoll_test/zm_mann_mittel_ragdoll.glb` (MakeHuman CC0, nur LOD1 + Albedo, 5 MB). Platzhalter, die End-Zombies kommen nach dem Blockbau.
- Messfall `LS_MESS_RAGDOLL=N` (≤ 64) nur in `--messlauf blutmond`: Wechsel alle 12 s Explosion (alle N auf einmal, radial) / nacheinander (alle 0,25 s eine, Stoß an Kopf/Brust/Unterschenkel), 3–10 m vor der Kamera. `LS_MESS_RAGDOLL_UNTEREINANDER=0` = Puppen stoßen nur an die Welt (A/B). Logzeile „RAGDOLL Messung“ alle 10 s, Dateiname `messlauf_blutmond_rd<N>`.
- **Schalter:** ohne `LS_MESS_RAGDOLL` ändert sich nichts (kein Knoten, kein Laden). Spiel, Leichen, Welt-Hashes unberührt.
- **Grenzen (bewusst):** keine Übernahme der VAT-Pose, kein Standbild, kein Wechsel zur Liegepose, kein Gore, Gelenkachsen/-grenzen ungeprüft (Startwerte), Puppe startet aus der Ruhelage. Alles Stufe A/B des Plans.

## M (Messung) / P Leistung (vorher/nachher) – Cloud, NICHT maßgeblich
Cloud-Xeon 2,3 GHz, 4 Kerne, headless ohne GPU, 60 s `--messlauf blutmond` (120 Jäger), Bildtakt im headless fest bei 144:

| Lauf | Physikschritt Godot je Sekunde Ø / max | Hauptfaden-CPU Ø / p99 | Belegung Median |
|---|---|---|---|
| ohne Ragdolls (vorher) | 3,04 / 5,72 ms | 1,37 / 3,38 ms | 0 KB |
| 30 Ragdolls | 3,89 / 15,55 ms | 1,99 / 4,33 ms | 0 KB |
| 30 Ragdolls, nicht untereinander | 4,45 / 11,98 ms | 2,19 / 5,01 ms | 0 KB |

Befund: Im Mittel +0,6–0,8 ms Hauptfaden in der Cloud. **Spitze**, wenn alle 30 gleichzeitig wach sind (Explosion): Physikschritt bis 12–15,5 ms in der Cloud. Das ist das Hauptrisiko für Regel R (13,99 ms). Der Cloud-Rechner ist deutlich schwächer als Lords PC, deshalb entscheidet erst der PC-Lauf (Release).
Pool-Skript selbst: 1,4–5,9 ms je 10 s (≈ 0,01–0,05 ms je Schritt).

**PC-Lauf (Leistungsprüfer):** Release, je 120 s: (1) ohne, (2) `LS_MESS_RAGDOLL=30`, (3) `=30` + `LS_MESS_RAGDOLL_UNTEREINANDER=0`, (4) `=16`. Auswerten: p99/Max Bildzeit, Bilder > 13,99 ms (Regel R), `physik_godot` in den Explosionssekunden (alle 12 s), Kernauslastung (läuft Jolt auf mehreren Kernen?), `alloc_kb`.

## Mehrkern
Platzwahl (PoolPolicy), Teile-Zuordnung (`RagdollStandard.Resolve`) und Körperrahmen (`BodyFrame`) sind reine Rechnung auf Feldern. Engine-Aufrufe (Start/Stopp/Impuls) nur im Hauptfaden-Physikschritt. Ob Jolt in Godot mehrere Kerne nutzt, misst der PC-Lauf.

## V (Verifikation)
- `dotnet build`: 0 Fehler.
- Neue Tests (Godot 4.7.2 mono headless, frischer Import): `RagdollStandardTest` bestanden (12 Teile, 0 fehlend, Masse 72 kg, 7 Kegel + 4 Scharniere); `RagdollPoolLive` bestanden (3 Puppen à 12 Gelenkteile aus dem echten glb, Deckel 2 Starts/Schritt, Verdrängung, ferne Anfrage abgelehnt, Freigabe, 0 B in 600 Schritten). `BodyPoolLive` weiter grün.
- **Spielnachweis (W):** im echten Spiel (`--messlauf blutmond`, headless) starten 151 Puppen in 60 s, 147 schlafen ein, 0 abgelehnt, Pool baut 30/30 mit 0 fehlenden Teilen. Logzeilen im Abschnitt M.
- Volle Suite / Rauchtest: nicht gelaufen. Geändert sind nur der neue Pool, die neuen Tests und der Messlauf hinter einer Umgebungsvariable. Vor einem Merge auf main ist die volle Suite Pflicht. Ein Merge ist für den Messfall nicht nötig, der PC-Lauf kann den Branch nehmen.

## Quellenprüfung
Drop-In Ragdoll (MIT, geprüft) und Active Ragdoll (DanilKhmyrov) wurden als Vorlagen gesichtet, Code wurde nicht übernommen. Der Testkörper ist das vorhandene MakeHuman-CC0-Modell. Einträge stehen in `docs/LIZENZEN.md`.

## P Leistung – PC-Lauf (Leistungsprüfer, 18.12. Nachtlauf, maßgeblich)
Release 1440p Hoch, Blutmond 120 s, 120 Jäger, Kopf c526cb5a. Ablage `I:\LordSurvival\tests\results\leistung\2026-12-18_nachtlauf\ragdoll\`.

| Lauf | Bildzeit Ø/p99/max | Godot-Physik Ø/p99/max | Bilder > 13,99 ms | Physik in Explosionssekunde |
|---|---|---|---|---|
| a ohne | 3,26 / 3,87 / 10,8 | 0,84 / 2,12 / 2,5 | 0 | – |
| b 30 | 3,29 / 3,91 / 30,8 | 1,20 / 6,17 / 25,6 | 3 | Ø 16,9 / max 25,6 |
| c 30, nicht untereinander | 3,32 / 3,94 / 44,6 | 1,11 / 2,44 / 15,4 | 2 | Ø 11,4 / max 15,4 |
| d 16 | 3,24 / 3,86 / 21,0 | 0,93 / 2,12 / 2,4 | 1 (gc0, nicht Physik) | Ø 1,85 / max 2,1 |

GPU gleich (3,18–3,24 ms), KI p99 0,29–0,30. Kerne: kein Kern > 50 %, Godot-Physik läuft im Wesentlichen auf einem Kern, Jolt nutzt hier nicht erkennbar mehrere Kerne.

**Urteil:** 30 gleichzeitig wache Puppen verletzen in der Explosionssekunde Regel R und das Budget von 0,8 ms. 16 halten es ein (Physik ≈ ohne). Empfehlung für Stufe A: höchstens **16 wach**, die übrigen als Standbild oder VAT-Pose. Master 10f nennt „Startwert 32“, deshalb braucht die Abweichung Lords Okay. Mehrkern-Hebel: Physik-Faden-Schalter (Mehrkern-Messung) könnte die Grenze später anheben.
