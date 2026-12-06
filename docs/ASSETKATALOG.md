# Asset-Katalog LordSurvival

Stand: 6.12.2026, 16:30 Uhr · geführt vom Asset-Verteiler (Thread „Neue Assets verteilen und katalogisieren“)
Kopie in den Projektdateien: `lordsurvival/assets/KATALOG.md` (beide Fassungen sind gleich, das Repo ist maßgeblich).
Master v18 hat Vorrang. Für Lizenzen im fertigen Spiel bleibt `docs/LIZENZEN.md` die Pflichtliste; dieser Katalog führt alles, auch was noch nicht eingebaut ist.

## 1. Regeln

**Ablage**
- Roh (unverändert) auf Lords PC: `I:\LordSurvival\_quellen\<art>\…`. Fab-Gratispakete: `_quellen\texturen\fab_gratis\<paket>\`.
- Umgewandelt (Godot-fertig, mit Vorschaubildern): Projektdateien `lordsurvival/assets/<bereich>/…`.
- Im Spiel: `game/assets/…` (nur durch die Fachrolle, die einbaut).

**Ampel Lizenz**
- 🟢 grün: CC0 oder eigenes Werk. Keine Pflichten.
- 🟡 gelb: frei nutzbar mit Auflage: CC BY (Nennung in den Mitwirkenden), Fab-Standardlizenz (jede Engine, Rohdateien nicht weitergeben), Sonniss-EULA.
- 🔴 rot: nur privat (Fan-Modelle, Rips, Mods anderer Spiele, NC-Lizenzen). Im Spiel im Dateinamen oder im `info.json` mit `rot` markieren, damit es vor jeder Weitergabe (auch Coop-Partner) ersetzt werden kann.

**Status**
`angefragt` → `roh` (liegt auf dem PC) → `in Umwandlung` → `umgewandelt` (Projektdateien, Vorschau da) → `QS ok` → `eingebaut` (Commit) · daneben `zurückgestellt` / `verworfen`.

**Budget Waffen (TA, 6.12. 16:55):** Ich-Perspektive LOD0 bis 60k Dreiecke je Waffe inkl. Anbauteile, nicht reduzieren. Waffen in der Welt brauchen LODs (Import `meshes/generate_lods=true` oder LOD1 ≈ 50 %, LOD2 ≈ 15 %, Sichtweite ca. 40 m). Bisher: MP9 34k, Malorian 32k, Rainier AK 38k.

**Wer macht was**
| Kürzel | Rolle | Aufgabe am Asset |
|---|---|---|
| UE | Unreal-Export auf Lords PC | holt Fab-Pakete, exportiert aus Unreal nach `_quellen` |
| AS | Asset-Thread | wandelt um (glb, Texturen, VAT, Vorschau), sucht Quellen |
| AR | Animations-Regie | Skelett LS-Mensch, Retargeting, Abnahme jedes Clips |
| WD | Waffen-Designer | Waffengefühl, Ego-Animationen, Einbau Waffen |
| WZ | Waffen-Zulieferer | Lords 7DtD-Waffen nach Godot |
| TA | Optik/Materialien | Shader, Materialien, LOD, Licht |
| VFX | VFX/Blut/Gore | Partikel, Decals, Körperteile |
| WELT | Welt-Designer | Gelände, Biome, U-Bahn, Wracks, Vegetation |
| SPIEL | Spiel-Thread (main) | Blöcke, Deko, Stationen, Klänge, Zombies einbauen |
| UI | UI-Designer | Oberfläche, Symbole, UI-Klänge |
| QS | Qualitätssicherung | prüft Vorschaubilder und Lizenzen |

**Meldeweg bei Neuzugang:** UE legt ab → Verteiler trägt ein (Status `roh`) und benachrichtigt AS (Umwandlung) und die Fachrollen (Hinweis, nicht bauen) → AS meldet `umgewandelt` → Verteiler benachrichtigt Fachrolle (Einbau) und QS (Prüfung). Wer etwas anfängt, sagt dem Verteiler Bescheid, damit es niemand doppelt macht.

## 2. Umgewandelter Bestand (Projektdateien `lordsurvival/assets/`)

| Asset | Quelle | Lizenz | Pfad roh → umgewandelt | Technik | Status | Zuständig |
|---|---|---|---|---|---|---|
| 84 Oberflächen (Holz, Blech, Beton, Ziegel, Fliesen, Dach …) | Quixel Megascans (Fab) | 🟡 Fab-Standard | `_quellen\texturen\*.zip` → `texturen/materialien/` (+ `materialien_1k/`) | 2K albedo/normal_gl/orm, 1K Höhe, `material.json` | eingebaut (Blockmaterialien T2, Lord-Abnahme 6.12.) | TA, SPIEL |
| 12 Bodenmaterialien | Poly Haven | 🟢 CC0 | `_quellen\texturen\boden\` → `texturen/materialien/` | wie oben | umgewandelt | TA, WELT |
| Anti-Kachel-Shader-Entwurf | eigenes Werk | 🟢 | → `texturen/godot/oberflaeche.gdshader` | | übergeben an TA | TA |
| 3 Felsen (Granit, Moosformation, Waldgruppe) | Megascans | 🟡 Fab-Standard | `_quellen\megascans\*_high.glb` → `felsen/` | 7,5k / 15,2k / 14,1k Dreiecke, 2K, konvexe Kollision | umgewandelt | WELT, TA |
| Rotbuche (European Beech) | Megascans Megaplants | 🟡 Fab-Standard | `_quellen\megascans\tree_european_beech_01_usd.zip` | USD, noch nicht umgewandelt | roh | AS → WELT, TA |
| 8 Test-Zombies (MakeHuman) | MPFB 2.0.18 + MakeHuman-Assets | 🟢 CC0 | `_quellen\zombies\` → `zombies/` | LOD0 <15k, LOD1 <4k, 2K, VAT 15 fps, 610 Zeilen; neu 6.12.: umfallen_1–4, liegen_1–4 | eingebaut (neue Clips umgewandelt) | SPIEL, VFX (Gore) |
| Zombie Male AAB | Studio New Punch (Fab, Gratis-Test) | 🟡 Fab-Standard | `_quellen\ZombieMale_AAB\`, `_quellen\texturen\zombie_aab\` → `zombies_aab/` | Manny 162 Knochen, ~22,9k Dreiecke, 9 Clips 30 fps, VAT und Gore dabei (`vat/`, `gore/`), 25 Körperteile roh auf dem PC | umgewandelt | AR, SPIEL, VFX |
| Spielermodell | MPFB + Quaternius UAL | 🟢 CC0 | → `spieler/` | 13,6k + Kopf 8k, LOD1 5,9k, 31 Clips 30 fps | umgewandelt (Rohfassung) | AR, SPIEL |
| Händler v3 (MetaHuman + Survivor Outfit) | MetaHuman (UE), polycornStudio | 🟡 MetaHuman-/Fab-Lizenz | `_quellen\texturen\metahuman_haendler\v3\` → `metahuman_haendler/v3/` | Manny 342 Knochen, ~169k Dreiecke, 3 Clips (idle, gehen, reden); ersetzt v1 und v2 | umgewandelt, QS-Punkte offen | AS, SPIEL, QS |
| 65 Klänge (Sonniss GDC 2026, Auswahl) | Sonniss | 🟡 Sonniss-EULA | `_quellen\sounds\` (Teile 1–5) → `sounds/` | OGG 48 kHz, mono/Loop | umgewandelt | SPIEL, UI |
| Ego-Arme ccransh: Makarov, Remington 870, SMG/Pistole | Sketchfab (über I:\ANIMATION) | 🟡 CC BY 4.0 | `I:\ANIMATION\…` → `animation_quellen/ccransh_*/` | 60 fps, Blender-IK-Rig, benannte Clips | umgewandelt (unverändert) | AR, WD |
| Ego-Arme bumstrum: AK, LMG, Pistole, Pumpgun, Revolver | Sketchfab (über I:\ANIMATION) | 🟡 CC BY 4.0 | `I:\ANIMATION\…` → `animation_quellen/bumstrum_*/` | 30 fps, eine Zeitleiste (Schnitt nötig) | umgewandelt (unverändert) | AR, WD |
| First Person Rifle Animation (20 Clips, Hände m/w, Handschuhe, Gewehr, Voxel-Fassung) | Fab, xidePunk Studio | 🟡 Fab-Standard | `_quellen\animationen\fab_gratis\FirstPersonRifleAnimations\` → `animation_quellen/xidepunk_rifle/` | UE5 Manny | roh abgelegt; Griffposen daraus eingebaut (`game/data/griffe.json`, `tools/waffen/griffe.py`) | WD, AR |
| M4 FPS Weapon Animations Pack | Fab, BarcodeGames | 🟡 Fab-Standard | `_quellen\animationen\fab_gratis\m4_fps_barcodegames\` → `animation_quellen/barcodegames_m4/` | eigenes Arm-Skelett, 85 Knochen | roh abgelegt; Umrechnung macht WD | WD, AR |
| Makarov PM, Malorian, Rainier AK | Lords 7DtD-Kits; Modell Makarov: Martin Trafas (Sketchfab) | 🟡 CC BY (Makarov) / 🔴 Malorian (FO4-Mod „Cyberpunk 2077 - Malorian Arms 3516“, Fan-Nachbau), Izayo-Animationen nur Timing | `I:\7 Days Mods\…` → `waffen/<key>/` + `game/assets/waffen/` (PR #6) | LOD0 ≤15k/30k, 2K | in PR #6 · QS: Lizenz ok; gesperrt: Makarov Nennung unter „Mitwirkende“ fehlt (SPIEL), Budget von TA frei (16:55) | WZ → WD, QS |
| MP9 (B&T, 32 Anbauteile) | FO4-Mod „MP9 Pack“ (Nexus 110809, FafnyB) über Lords MP9_Kit; Animationsvorlage 7DtD-SMG (TFP); Werte von Lord | 🔴 Modell und Animationsvorlage nur privat · 🟢 Werte | `I:\7 Days Mods\…MP9_Kit` → `game/assets/waffen/mp9/` (PR #6, 8f7dddf) | 32 Anbauteile, ~34k Dreiecke | in PR #6 · QS: Lizenz ok (rot, Master v18 Z.83), Budget von TA frei; gesperrt: Nahaufnahmen Anbauteile | WZ → WD, QS |

Alle roten Dateien einzeln: `docs/LIZENZ_ROT.txt` (Prüfung `tools/waffen/rot_pruefen.sh`, Branch von PR #6).

Nicht übernommen (🔴, nur Info): iiMothMan, Pants (7DtD-Mods), Misriah (hkx), Revolvers of the Wasteland (FO4); P90 = NC.

## 3. Erwartete Zugänge (Fab-Gratisliste, Freigabe Lord 6.12. 16:22)

Ablage jeweils `I:\LordSurvival\_quellen\texturen\fab_gratis\<paket>\`. Status bei allen: `angefragt` (UE holt), sofern nicht anders vermerkt.

| Block | Paket | Ampel | Umwandlung | Einbau / Hinweis an |
|---|---|---|---|---|
| 0 | MoCap Online „Free Animation Pack“, MoCap Central „MC Sample Animation Pack“ | 🟡 Fab | AS | AR (Retarget auf LS-Mensch), SPIEL |
| 0 | Tony Flanagan „Zombie Number 7/8/10 – Animated“, „Zombie Crawl – Animated“ | 🟡 Fab | AS (glb + VAT) | AR (Abnahme), SPIEL, VFX |
| 0 | wellweldedgames „Zombie Lite + Dismemberment System“ | 🟡 Fab | AS | VFX (Zerteilen), SPIEL, AR |
| 0 | Abandoned World „Modular Subway Tunnels“ (nur bis 15.12. gratis, erst Bibliothek) | 🟡 Fab | AS (später) | WELT, TA |
| A | Megascans „Residential European Rural Furniture …“, „Historic Mansion Furniture …“ | 🟡 Fab | AS | SPIEL (Deko frei setzbar), TA |
| A | Megascans „Broadleaf Lady Palm“, „Boxwood“, „Lady Fern“, „Flower Pot“ | 🟡 Fab | AS | SPIEL (Deko), WELT (Farn), TA |
| B | Megascans Lampen: Fluorescent Ceiling, Metal Pendant, Wooden Floor, Rusty Bulkhead, Hazard, Office Lamp | 🟡 Fab | AS | SPIEL (Lichter), TA (Lichtquellen) |
| B | Megascans „Industrial Abandoned Factory Debris …“, „Industrial Interior Construction …“ | 🟡 Fab | AS | WELT (POI), SPIEL |
| C | Megascans „Old Stove“ (beide), „Blacksmith Anvil“ (alle), „Worn Metal Workbench“ | 🟡 Fab | AS | SPIEL (Stationen) |
| C | Old Gas Stove and Oven, Big Old Rusted Oven, Rusty stove, Retro Kitchen Appliance Pack, Free Restaurant Kitchen Sample, Infinity Refrigerator, Vending Fridge Pack | 🟡 Fab | AS | SPIEL (Küche, Behälter) |
| C | Old diesel generator (SKRUNDA), Electric Generator (EdwinCGStudio), Blacksmith's Forge (3DForge), Construction Site VOL. 2 (Dekogon) | 🟡 Fab | AS | SPIEL (Strom, Schmiede), WELT (Baustelle) |
| D | Post Apocalypse Survivor Kitbash, Scrapyard Pack, Urban City Props Mini Set, Abandoned Props Free Sample, Old Abandoned Rusty Cars, Megascans „Unfinished Building“ | 🟡 Fab | AS | WELT (Wracks, POI), SPIEL |
| – | Sketchfab CC BY Nahkampf: bumstrum Brecheisen/Messer, 1Matzh Fäuste, relloksator Rohr; Mixamo-Clips (Wunsch WD: Boxer-/Nahkampf-Idle auf Manny für Faust- und Messerpose) | 🟡 CC BY / Mixamo | AS | AR, WD · wartet auf Lords Login |
| D (M3) | Doomsday Pickup Truck, Post Apocalyptic Motorcycle | 🟡 Fab | später | zurückgestellt bis M3 |
| E | Free Thunder Sounds, Horror Ambient Pack_01, Hove Audio Vocalizations LITE + Health & Damage, Footsteps Vol. 02, Interface & Item Sounds | 🟡 Fab | AS (OGG wie Sonniss) | SPIEL (Klänge), UI (UI-Klänge) |
| E | Musik: LAMENT Free Starter Pack, Dark Ambient „Into Insanity Vol. 2“ | 🟡 Fab | AS | SPIEL (Musik) |

## 4. Doppelarbeit: Absprachen und Auffälligkeiten

- **Gleiche Dateien doppelt auf dem PC:** `_quellen\animationen\fab_gratis\` und `_quellen\texturen\animationen_fab\` enthalten dieselben zwei Pakete (xidePunk Rifle, BarcodeGames M4). Maßgeblich ist `_quellen\animationen\fab_gratis\`; beide sind schon umgewandelt, nicht nochmal anfassen.
- `brick_wall_worn_sexkaitb_2k.zip` liegt viermal vor ((1)–(3) sind Kopien).
- Nahkampf-Griffposen (Quelle xidePunk `AS_Rifle_Idle_Pose`) baut **WD**, nicht AR.
- Makarov-Ego-Clips (ccransh) macht **AR** (Stufe A1), erst für W5 nötig.
- Zombie-Animationen aus Fab: **AS** wandelt um (glb + VAT nach LS-Mensch), **AR** nimmt ab, **SPIEL** baut ein. VFX bekommt die Zerteil-Teile.
- AAB-Gore-Körperteile (25 Meshes): zuständig **VFX**.

## 5. Meldeprotokoll

| Zeit | Neuzugang | Benachrichtigt |
|---|---|---|
| 6.12. 16:28 | Katalog angelegt; Bestand und erwartete Fab-Liste erfasst | AS, UE, AR, WD, WZ, TA, VFX, WELT, SPIEL, UI, QS |
| 6.12. 16:29 | Stand Asset-Thread: Händler v3, Zombie-Clips umfallen/liegen 1–4, AAB mit VAT/Gore, Rotbuche nicht begonnen | – (nur Katalog) |
| 6.12. 16:30 | Waffen-Rolle: Griffposen aus xidePunk `AS_Rifle_Idle_Pose` eingebaut; Wunsch Boxer-/Nahkampf-Idle (Mixamo) | – (nur Katalog) |
| 6.12. 16:52 | WZ: MP9 fertig (rot, PR #6), Malorian als rot bestätigt, Liste docs/LIZENZ_ROT.txt | WD, QS |
| 6.12. 16:53 | QS: Lizenzen der vier Waffen ok, „QS ok“ gesperrt bis Budget (TA), Nahaufnahmen MP9, Nennung Makarov | TA, SPIEL |
| 6.12. 16:55 | TA: Waffenbudget LOD0 bis 60k, Welt-LODs Pflicht; MP9/Malorian/Rainier frei | QS, WZ, WD |
