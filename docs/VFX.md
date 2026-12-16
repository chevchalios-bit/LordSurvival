# Effekte, Blut und Gore (VFX-Rolle)

Plan: https://claude.ai/artifact/1ctxiSB7dwKK8CsGJYRPYZ · Vorgaben: Master v17 10/10d (Z. 463–467, 587), Z. 669, 891; Lords Gore-Vorgabe vom 6.12. (Gliedverlust, Bauch und Brust aufreißen, prozedurales Blut).

## Stand V1 (Grundgerüst)

- `game/src/Vfx/VfxSystem.cs`: ein Knoten, alle Pools beim Start angelegt. Befehle `Impact`, `Harvest`, `Break`, `ZombieHit`, `ZombieDeath`, `ZombieSpawned`, `PackedFor`.
- `Burst.cs`: Partikel-Ausstoß mit vier Schichten (Brocken, Staub, Tropfen, Funken), feste Höchstmengen, nur `AmountRatio` und Farbe ändern sich.
- `VfxCatalog.cs`: Oberflächen (Holz, Rinde, Stein, Erde, Ziegel, Beton, Putz, Metall, Glas, Fleisch, Wasser, Laub) mit Klangschlüssel für den Sound Artist.
- `VfxTextures.cs`: Blutspritzer (4 Varianten mit Normalkarte), Blutlache, Staub, Funken, alles prozedural.
- `VfxGore.cs`: 12 Gore-Bereiche, Trefferzonen, Abtrenn-Regel, Packen für `INSTANCE_CUSTOM.a` (ganzzahlig Maske, Nachkomma Blut).
- `VfxSettings.cs`: `user://balance/vfx.json` (Obergrenzen, Gore 0–2, Qualität 0–3).
- `VfxTest.cs`: 5 Prüfungen ohne Grafik. `VfxVorschau.cs` + `game/assets/vfx/vfx_vorschau.tscn`: eigene Vorschau-Szene, Bilder nach `tests/results/bilder/vfx`.

Vorschau in der Cloud: `VK_ICD_FILENAMES=/opt/lavapipe/lvp_icd.json xvfb-run -a godot --rendering-driver vulkan --fixed-fps 60 --path game res://assets/vfx/vfx_vorschau.tscn` (Decals brauchen Forward+, nicht opengl3).

## Budget (Startwerte)

96 Ausstöße · 256 Decals · 64 Blutlachen · 3 Strahlen je Treffer, 24 je Physikschritt · Partikel nur bis 70 m · Ziel ≤ 0,8 ms GPU und ≤ 0,3 ms CPU je Bild bei 600 Zombies.

## Einhängepunkte (baut der Spiel-Thread ein)

1. `Main.cs` nach `_sim` und `_player` (um Z. 1065): `AddChild(new Vfx.VfxSystem(_sim, Vfx.VfxSettings.LoadOrCreate(Path.Combine(SaveRoot, "balance"))));`
2. `Main.HandleSwing` nach `var at = …` und Treffer auf Bauteil: `Vfx.VfxSystem.I?.Harvest(at, (Vector3)r["normal"], dir, Vfx.VfxCatalog.FromMat(pc.Mat), 0.7f);` bei `res.Destroyed` zusätzlich `Vfx.VfxSystem.I?.Break(at, Vfx.VfxCatalog.FromMat(pc.Mat));`. Beim Graben `Surface.Earth`, an Türen/Regalen `Surface.Wood`.
3. `Main.ChopTree` (Baum): `Vfx.VfxSystem.I?.Harvest(at, -dir, dir, Vfx.Surface.Bark, 0.8f);`, beim Fallen `Break(at, Surface.Bark, 1.5f)`.
4. `Main` bei Zombie-Treffern auf Bauteile/Türen (`BuildHits`, `DoorHits`): `Vfx.VfxSystem.I?.Impact(pos, normal, dir, surface, 0.5f)` (gedrosselt, höchstens nahe Kamera).
5. `ZombieSim` beim Belegen eines Platzes (Spawn, Z. 81): Ereignis `OnSpawned(i)`, dort `Vfx.VfxSystem.I?.ZombieSpawned(i)`.
6. `ZombieRenderer`: `INSTANCE_CUSTOM.a = Vfx.VfxSystem.I?.PackedFor(i) ?? 0` (wirkt ab V2 im Shader).
7. `TestRunner.RunAll`: `foreach (var (n, ok, d) in Vfx.VfxTest.Run()) Check(n, ok, d);`
8. Zombie-Modelle später auf Renderebene 2 legen, Decals haben `CullMask = 1` (kein Bodenblut auf Figuren).
9. `Main._Ready` (Untergrund für Blut): `Vfx.VfxSystem.SurfaceResolver = r => { if (r["collider"].AsGodotObject() is Node c && c.HasMeta("structure")) { var st = _structs[c.GetMeta("structure").AsInt32()]; int pid = st.PieceFromHit(r); if (pid >= 0) return Vfx.VfxCatalog.FromMat(st.Pieces[pid].Mat); } return null; };` Andere Körper (Bäume, Möbel) setzen stattdessen Meta `vfx_surface` (int, `Surface`). Ohne Angabe: flach = Erde, steil = Beton.

## Blut-Physik (VfxBloodFlow)

Große Spritzer an steilen Flächen starten Rinnsale (höchstens 64). Sie laufen der Schwerkraft entlang über die Fläche, ziehen eine Laufspur (Decal) und werden langsamer, je mehr der Untergrund saugt (Erde, Holz, Putz). An Kanten fallen sie als Tropfen, unten wächst eine neue Lache (nahe Lachen werden zusammengelegt). Lachen auf erhöhten Flächen prüfen ihren Rand und laufen über die Kante ab. Saugende Flächen machen das Blut dunkel und matt, glatte (Metall, Glas, Beton) lassen es glänzen.

Bereits in `Player.Attack` eingebaut: `ZombieHit` bei Nahkampftreffern. `ZombieSim.OnDied` abonniert `VfxSystem` selbst (Blutlache, Gore zurücksetzen).

## Nächste Stufen

V2 Blut am Körper (VAT-Shader liest `INSTANCE_CUSTOM.a`) · V3 Gore mit Bereichsnummern in den Modellen und Ragdoll M1-16c · V4 Feuer, Rauch, Wasser · V5 Fernkampf.

## Wandbruch (15.12., Master v19 Kap. 04d/04e)

`VfxSystem.WandBruch(at, normal, dir, Surface, bewehrt, energie, EinschlagArt, durch, schuttVolumen)` in `game/src/Vfx/VfxWandBruch.cs`. Eintrittsseite immer (Abplatzer und Staub entlang der Wandnormale), Rückseite nur bei `durch`. Größe, Tempo und Menge folgen der Kubikwurzel der Energie (Zombie 1, Hammer 3, Dynamit 40, Rakete 70). Ziegel rötlicher Staub, Beton grauer Staub, Holz Späne mit wenig Staub, Blech Funken und Fetzen, Stahlbeton Beton plus Bewehrungsfunken. Explosion: Streuung 100°, kurzer Blitz (ein Licht, 0,14 s, keine Schatten). Nur vorhandene Burst-Pools, kleine Treffer höchstens 4 je 0,5 s. Einhängen (Wandbruch-Thread): in `Structure.Eingeschlagen` je Ergebnis `VfxSystem.I?.WandBruch(r.E.Punkt, r.Normale, r.E.Richtung, VfxCatalog.FromMat(mat), stahlbeton, r.E.Energie, r.E.Art, r.Durch, r.SchuttVolumen, ersterSchuttFuss)` (letzter Parameter optional, Staub am Aufschlag; Nachrieseln am Lochrand kommt automatisch).
Offen: nachrieselnder Staub am Lochrand, Staub auf Schutt, Bilder (PC/Cloud-Render nach Lords Okay).

**Messlauf (PC, Release):** `LordSurvival.exe --messlauf blutmond` mit Umgebungsvariable `LS_MESS_WANDBRUCH=1` (optional `LS_MESS_KAMPF=1`, `--zombies 120`) feuert alle 0,4 s einen Wandbruch-Effekt 7 m vor dem Spieler (Ziegel, Beton, Holz, Blech im Wechsel; Schlag, Hammer, Schuss, Dynamit, Rakete). Ergebnis: `tests/results/messlauf_blutmond_*.md` und CSV, Spalten `vfx` (VfxMs) und `alloc_kb`; Konsole `WANDBRUCH Messung:`. Szene für Bilder: `WandBruchSchau` mit `LS_WB_VFX=1` (nur Editor/Debug, `--klasse`).
