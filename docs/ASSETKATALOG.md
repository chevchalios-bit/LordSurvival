# Asset-Katalog LordSurvival

Stand: 6.12.2026, 17:40 Uhr · geführt vom Asset-Verteiler (Thread „Neue Assets verteilen und katalogisieren“)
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

**Budget Waffen (TA, 6.12. 16:55, angehoben 17:46):** Ich-Perspektive LOD0 bis 100k Dreiecke je Waffe, gezählt nur gleichzeitig montierte Teile (Farbvarianten zählen einmal), nicht reduzieren; nie sichtbare Innenteile dürfen entfallen. Waffen in der Welt brauchen LODs (Import `meshes/generate_lods=true` oder LOD1 ≈ 50 %, LOD2 ≈ 15 %, Sichtweite ca. 40 m). Bisher: MP9 34k, Malorian 32k, Rainier AK 38k.

**Zombie-Palette (TA, 6.12. 17:46, verbindlich, Details `docs/OPTIK_BUDGET.md`):** Haut blass graubeige bis fahl gelblichgrau (#b9ab9a–#8c8273; dunkle Haut entsättigt #6e5a4c–#4a3c33), Sättigung ≤ 25 %, kein Minzgrün. Wunden frisch tiefrot bis rotbraun (#6e1a12–#4a0f0a), feucht; alt schwarzbraun, matt; kein Orange, kein Türkis, keine Emission. Haare natürlich, Sättigung ≤ 35 %, kein Rosa. Totenflecken grauviolett nur in Mulden.

**Vorschau-Regel (Lord 6.12. 17:57):** Vorschaubilder nur so, wie es im Spiel aussieht: in der Vorschau-Szene des TA mit Spiel-Shadern und Spiel-Licht. Blender-, Studio- oder Fremdbilder gelten nicht. „QS ok“ erst nach einem Spielbild. Einträge mit solchen Bildern sind mit **Vorschau nicht aus Spiel** markiert. Werkzeug (TA, Branch claude/project-thread-grj5i0, b681043): `game/assets/materials/spiel_vorschau.tscn` + `game/src/Render/SpielVorschau.cs`, Anleitung `docs/VORSCHAU.md`; Aufruf `… godot --rendering-driver vulkan --path game res://assets/materials/spiel_vorschau.tscn -- --inhalt res://pfad/modell.glb --name x` (Blöcke: `--bloecke ziegel --wand 4x3`).

**Selbstprüfung (QS, 6.12. 18:03):** Jede Lieferung braucht `QS_CHECK.md` neben den Bildern (Liste aus Projektdateien `lordsurvival/qs/QS_PRUEFLISTEN.md`, mindestens Abschnitte A und B abgehakt). Ohne die Datei schickt der Verteiler die Lieferung sofort an den Absender zurück, sie geht nicht zur QS. Spalte „Selbstprüfung“ in Abschnitt 2 und 3. Seit 6.12. 19:34 gehört zu A und B der Pflichtpunkt **„Durchsicht und Löcher“** (Gegenlicht, Rückseite, Blick in Öffnungen; jede Durchsicht = P1): „ja“ gilt nur mit diesem Punkt, ältere Abgaben stehen als „ja (ohne Durchsicht)“. Nachweis: Die Vorschau-Szene rendert seit 19:50 zusätzlich „gegenlicht“ (Rückseite, Sonne dahinter, leicht von unten) und „seite“; dafür `SpielVorschau.cs` + `EnvController.cs` vom TA-Branch (6479f17) holen. Ohne beide Ansichten = P1.

**Bilder an Lord (Lord 6.12. 19:33):** Kein Bild geht direkt an Lord, nur über die Ober-QS nach der Endfreigabe.

**Achtung glb-JPEG (AS, 6.12. 19:00):** Godot 4.7 lädt manche von Blender in glb geschriebene JPEGs nicht, das Modell erscheint weiß. Repariert in den Projektdateien: TF-Zombies (alt), Felsen, Händler v1, W3. Werkzeug `assets/zombies_aab/vat_kappen_neu/werkzeug/glb_jpeg_fix.py`. Wer diese glb schon übernommen hat, neu holen. QS: alte Freigaben dafür gelten nicht, neue Spielbilder nötig.

**Maßstab (Maßstab-Wächter, 6.12. 21:09):** Verbindlich `docs/MASSSTAB.md` (PR #19), Messwerkzeug Projektdateien `lordsurvival/masstab/glbbox.py`. Alles stimmig zur Spielergröße; gleichmäßig skalieren nur bis ±10 % und in der Abgabe nennen. Spalte „Maßstab“ in Abschnitt 2 und 3.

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
| QS | Qualitätssicherung: Ober-QS (Endfreigabe), Bild-QS, Bau-/Welt-QS (Kollision/Form), Code-QS; strengere Sicht gilt | prüft Vorschaubilder, Lizenzen, Kollision |
| KISTE | Kisten und Behälter | Lagerkiste, Behälter |
| SITZ | Sitzmöbel und Kamine | Möbel benutzbar, Kamine |
| POI | Häuser und POIs aus Baublöcken | Gebäude, Zustände, Deko-Bestückung |
| BLOCK | Baublöcke in allen Formen | Blockformen |
| MASS | Maßstab-Wächter (Thread „Maßstab von Spieler und Welt überwachen“) | prüft Größen gegen `docs/MASSSTAB.md` |
| SOUND | Sound-Designer „Klang einheitlich und realistisch gestalten“ (seit 6.12. 19:15) | Auswahl, Umwandlung, Mischung und QS_CHECK aller Klänge (übernimmt das von AS); Abgabe nach `assets/sounds/<gruppe>/` |

**Meldeweg bei Neuzugang:** UE legt ab → Verteiler trägt ein (Status `roh`) und benachrichtigt AS (Umwandlung) und die Fachrollen (Hinweis, nicht bauen) → AS meldet `umgewandelt` → Verteiler benachrichtigt Fachrolle (Einbau) und QS (Prüfung). Wer etwas anfängt, sagt dem Verteiler Bescheid, damit es niemand doppelt macht.

## 2. Umgewandelter Bestand (Projektdateien `lordsurvival/assets/`)

| Asset | Quelle | Lizenz | Pfad roh → umgewandelt | Technik | Status | Zuständig | Selbstprüfung | Maßstab |
|---|---|---|---|---|---|---|---|---|
| 84 Oberflächen (Holz, Blech, Beton, Ziegel, Fliesen, Dach …) | Quixel Megascans (Fab) | 🟡 Fab-Standard | `_quellen\texturen\*.zip` → `texturen/materialien/` (+ `materialien_1k/`) | 2K albedo/normal_gl/orm, 1K Höhe, `material.json` | eingebaut (Blockmaterialien T2, Lord-Abnahme 6.12.) | TA, SPIEL | nein | offen |
| 12 Bodenmaterialien | Poly Haven | 🟢 CC0 | `_quellen\texturen\boden\` → `texturen/materialien/` | wie oben | umgewandelt | TA, WELT | nein | offen |
| Anti-Kachel-Shader-Entwurf | eigenes Werk | 🟢 | → `texturen/godot/oberflaeche.gdshader` | | übergeben an TA | TA | nein | offen |
| 3 Felsen (Granit, Moosformation, Waldgruppe) | Megascans | 🟡 Fab-Standard | `_quellen\megascans\*_high.glb` → `felsen/` | 7,5k / 15,2k / 14,1k Dreiecke, 2K, konvexe Kollision | umgewandelt · **Vorschau nicht aus Spiel** | WELT, TA | nein | offen |
| Rotbuche (European Beech) | Megascans Megaplants | 🟡 Fab-Standard | `_quellen\megascans\tree_european_beech_01_usd.zip` | USD, noch nicht umgewandelt | roh | AS → WELT, TA | nein | offen |
| 8 Test-Zombies (MakeHuman) | MPFB 2.0.18 + MakeHuman-Assets | 🟢 CC0 | `_quellen\zombies\` → `zombies/` | LOD0 <15k, LOD1 <4k, 2K, VAT 15 fps, 610 Zeilen; neu 6.12.: umfallen_1–4, liegen_1–4 | eingebaut (neue Clips umgewandelt) · **Vorschau nicht aus Spiel** | SPIEL, VFX (Gore) | nein | Männer ok |
| Zombie Male AAB | Studio New Punch (Fab, Gratis-Test) | 🟡 Fab-Standard | `_quellen\ZombieMale_AAB\`, `_quellen\texturen\zombie_aab\` → `zombies_aab/` | Manny 162 Knochen, ~22,9k Dreiecke, 9 Clips 30 fps, VAT und Gore dabei (`vat/`, `gore/`; VAT mit neuen VFX-Kappen neu gebacken in `vat_kappen_neu/`, 19:00), 25 Körperteile roh auf dem PC | umgewandelt · **Vorschau nicht aus Spiel** | AR, SPIEL, VFX | nein | offen |
| Spielermodell | MPFB + Quaternius UAL | 🟢 CC0 | → `spieler/` | 13,6k + Kopf 8k, LOD1 5,9k, 31 Clips 30 fps | umgewandelt (Rohfassung) · **Vorschau nicht aus Spiel** | AR, SPIEL | nein | ok |
| Händler v3 (MetaHuman + Survivor Outfit) | MetaHuman (UE), polycornStudio | 🟡 MetaHuman-/Fab-Lizenz | `_quellen\texturen\metahuman_haendler\v3\` → `metahuman_haendler/v3/` | Manny 342 Knochen, ~169k Dreiecke, 3 Clips (idle, gehen, reden); ersetzt v1 und v2 | v3j **QS ok** | AS, SPIEL, QS | ja | **v3j QS ok (Ober-QS 7.12. 00:03)**, `metahuman_haendler/v3/haendler.glb` Stand 23:44, M-18 Füße behoben; offene P2: M-15 Oberarm 0,272 (AR), Schattenrauschen (TA), kleiner Finger in „reden“ (AR) |
| 65 Klänge (Sonniss GDC 2026, Auswahl) | Sonniss | 🟡 Sonniss-EULA | `_quellen\sounds\` (Teile 1–5) → `sounds/` | OGG 48 kHz, mono/Loop | umgewandelt | SPIEL, UI | nein | offen |
| Ego-Arme ccransh: Makarov, Remington 870, SMG/Pistole | Sketchfab (über I:\ANIMATION) | 🟡 CC BY 4.0 | `I:\ANIMATION\…` → `animation_quellen/ccransh_*/` | 60 fps, Blender-IK-Rig, benannte Clips | umgewandelt (unverändert) | AR, WD | nein | offen |
| Ego-Arme bumstrum: AK, LMG, Pistole, Pumpgun, Revolver | Sketchfab (über I:\ANIMATION) | 🟡 CC BY 4.0 | `I:\ANIMATION\…` → `animation_quellen/bumstrum_*/` | 30 fps, eine Zeitleiste (Schnitt nötig) | umgewandelt (unverändert) | AR, WD | nein | offen |
| First Person Rifle Animation (20 Clips, Hände m/w, Handschuhe, Gewehr, Voxel-Fassung) | Fab, xidePunk Studio | 🟡 Fab-Standard | `_quellen\animationen\fab_gratis\FirstPersonRifleAnimations\` → `animation_quellen/xidepunk_rifle/` | UE5 Manny · QS: Lizenz ok (`liste.json`), nur Bewegungsvorlage; Manny-Netz/Texturen (SK_Mannequin_Arms, SKM_FirstPersonHand_Male) sind Epic-Inhalt nur für Unreal → **nicht ins Spiel, nicht in Vorschauen**; Bilder gesperrt bis Vorschau | roh abgelegt; Griffposen daraus eingebaut (`game/data/griffe.json`, `tools/waffen/griffe.py`) | WD, AR | nein | offen |
| M4 FPS Weapon Animations Pack | Fab, BarcodeGames | 🟡 Fab-Standard | `_quellen\animationen\fab_gratis\m4_fps_barcodegames\` → `animation_quellen/barcodegames_m4/` | eigenes Arm-Skelett, 85 Knochen · QS: Lizenz ok (`liste.json`), nur Bewegungsvorlage; Bilder gesperrt bis Vorschau | roh abgelegt; Umrechnung macht WD | WD, AR | nein | offen |
| Makarov PM, Malorian, Rainier AK | Lords 7DtD-Kits; Modell Makarov: Martin Trafas (Sketchfab) | 🟡 CC BY (Makarov) / 🔴 Malorian (FO4-Mod „Cyberpunk 2077 - Malorian Arms 3516“, Fan-Nachbau), Izayo-Animationen nur Timing | `I:\7 Days Mods\…` → `waffen/<key>/` + `game/assets/waffen/` (PR #6) | LOD0 ≤15k/30k, 2K | in PR #6 · QS: Lizenz ok, Grundwaffe optisch frei, Anbauteile gesperrt; gesperrt außerdem: Makarov Nennung unter „Mitwirkende“ fehlt (SPIEL), Budget von TA frei (16:55) · **Vorschau nicht aus Spiel** | WZ → WD, QS | nein | offen |
| MP9 (B&T, 32 Anbauteile) | FO4-Mod „MP9 Pack“ (Nexus 110809, FafnyB) über Lords MP9_Kit; Animationsvorlage 7DtD-SMG (TFP); Werte von Lord | 🔴 Modell und Animationsvorlage nur privat · 🟢 Werte | `I:\7 Days Mods\…MP9_Kit` → `game/assets/waffen/mp9/` (PR #6, 8f7dddf) | 32 Anbauteile, ~34k Dreiecke | in PR #6 · QS: Lizenz ok (rot, Master v18 Z.83), Budget von TA frei, Grundwaffe optisch frei; gesperrt: Anbauteile · **Vorschau nicht aus Spiel** | WZ → WD, QS | nein | offen |
| Glock 21, M1911, Revolver .357, MP5A5, P90, FAL | Lords 7DtD-Kits; Modelle: Sketchfab „Glock 21 custom“ und „low-poly-revolver-357-magnum“ (Urheber/Lizenz unbekannt), FO4-Mods Combined Arms (M1911, P90), FN FAL + Unicorn, CP2077-Mod HK SMG PACK (MP5A5); Animationsvorlagen aus den Kits/7DtD (TFP); Werte von Lord | 🔴 Modelle und Animationsvorlagen nur privat (`docs/LIZENZ_ROT.txt`, Lords Ausnahme v18 Z.27/83/87): Glock und Revolver „ROT, Urheber unbekannt – vor Weitergabe ersetzen“; MP5A5 „Cyberpunk-Mod“; FAL und P90 „FN-Marken“ · 🟢 Werte | `I:\7 Days Mods\…_Kit` → `game/assets/waffen/<key>/` (Branch claude/project-thread-yrgltu, 3bdac6a), Vorschau `waffen/<key>/vorschau/` | LOD0 Standardausstattung: Glock 78,8k (alle Anbauteile 208k), M1911 9,5k, Revolver 20,4k; Welt-LODs `_boden.glb` 50 %, `_boden_lod2.glb` 15 % für alle Waffen | in PR #6 · QS: Lizenz ok (rot); **Glock 21 und M1911 Grundwaffe QS ok (7.12. 00:13)**, Anbauteile gesperrt; Revolver, MP5A5, P90, FAL nach neuer Vorschauregel noch ungeprüft (siehe Liste Waffen-Bildfreigabe unten) | WZ → WD, TA, QS | nein | offen |
| Benelli M2, Glock 17 Gen5, FN 509, HK P30L, Steyr Hahn, Star Model B, PT-9M, Kar98k, Mosin, Winchester 1867, Winchester 1873, FG42 (Keys: benellim2, g17gen5, fn509, hkp30l, steyrhahn, starmodelb, pt9m, kar98k, mosin, winchester1867, winchester1873, fg42) | Lords Mod `zz_UL_LordWaffen` (Herkunft FO4-Mods, Asset Store, Sketchfab) | 🔴 nur privat (`docs/LIZENZEN.md`, `LIZENZ_ROT.txt`) | `game/assets/waffen/<key>/` (Branch claude/project-thread-9bleiu, 4b456d6; Waffen-Helfer) | Format wie PR #6 | umgewandelt · **QS: in Prüfung (Ober-QS + Bild-QS)** | WZ-Helfer → WD, QS | ja | offen |
| Waffenpaket 3: remington870, remington870magpul, m1897, aa12, s686, hkmp7, hkump45, hksmg2, ppsh41, hkump378 | Lords Mod `zz_UL_LordWaffen` | 🔴 nur privat (`docs/LIZENZEN.md`, `LIZENZ_ROT.txt`) | `game/assets/waffen/<key>/` (Branch claude/project-thread-9bleiu, cc57375), Vorschau + QS_CHECK `lordsurvival/assets/waffen/<key>/vorschau/` | Format wie PR #6 | umgewandelt · Bild-QS frei · **Endfreigabe Ober-QS offen**; remington870magpul Maßstab **M-28 offen** | WZ-Helfer → WD, QS | ja | M-28 (870 Magpul) offen |

**Waffen-Bildfreigabe, Stand 7.12. 00:11 (WZ, PR #6 f83a560, Branch claude/project-thread-yrgltu, je Waffe `game/assets/waffen/<key>/`: `<key>.glb`, `_boden.glb`, `_boden_lod2.glb`, PNG, `_werte.json`, `_anim_vorlage.json`; Quelle Lords Mod `zz_UL_LordWaffen`):**
- **Endfreigabe Ober-QS:** MG42, M249, RS2M60, AR181 · **frei:** SCAR
- **QS ok (Ober-QS 7.12. 00:13, nur Grundwaffe ohne Anbauteile):** M4 Block II 🟡 (55829fb), Glock 21 🔴 (f83a560), M1911 🔴 (62273f7; Mod-Teile benennen: Lauf mit Kompensator-Ansatz, Nachtvisier, Griffschalen)
- **In Prüfung:** MP9, MP9-N (Maßstab frei, Schaft heißt „Mod-Schaft (kurz)“; Ich-Bilder fehlen)
- **Noch nicht nach neuer Vorschauregel geprüft:** Makarov, Malorian, Rainier AK, Revolver .357, MP5A5, P90, FAL, M4 Modular, SVD, Mossberg 590
- **Ins Spiel nur Waffen mit Bildfreigabe.** Die Einzelzeilen oben gelten für Lizenz/Budget; für die Optik gilt diese Liste.

**Weitere Bildstände (Ober-QS 7.12. 00:13):** QS ok: Bilder `TA-beton-innen`. Gesperrt: `TA-boden-scans`, `TA-zerstoerung-041`, `VFX-Kappen R9`.

Alle roten Dateien einzeln: `docs/LIZENZ_ROT.txt` (Prüfung `tools/waffen/rot_pruefen.sh`, Branch von PR #6).

Nicht übernommen (🔴, nur Info): iiMothMan, Pants (7DtD-Mods), Misriah (hkx), Revolvers of the Wasteland (FO4); P90 = NC.

## 3. Fab-Gratislieferung (Freigabe Lord 6.12. 16:22, abgelegt 6.12. 17:33)

Alles liegt roh unter `I:\LordSurvival\_quellen\texturen\fab_gratis\<Ordner>\` (zusammen 7,2 GB; FBX/OBJ/GLB mit PNG/JPG, teils TGA; Audio WAV/MP3/OGG). Ordner, die aus Unreal exportiert wurden, haben ein `manifest.json` (Assets, Skelett, Materialslots). Lizenz bei allen 🟡 Fab-Standard (gratis, jede Engine, Rohdateien nicht weitergeben). Status bei allen `roh`, Umwandlung durch **AS**. **QS: gesperrt (Vorschau fehlt)** für alle Gruppen, bis die QS jede Gruppe mit Bildern freigibt.
**Lords Regeln:** nur saubere Einzelmodelle, keine Scans oder Dioramen, keine Dubletten.

| Gruppe | Ordner (in `fab_gratis\`) | Inhalt / Technik | Einbau / Hinweis an | Selbstprüfung | Maßstab |
|---|---|---|---|---|---|
| Animation | `MCO_Mocap_Basics` | UE4-Mannequin (**QS: gesperrt (Epic-Logo, Platzhalterfigur)**: Figur darf weder ins Spiel noch in eine Vorschau, nur die Clips nutzen) + 39 Clips: Gehen (Power, Cheerful, Look Around, Scared), MOB1 Gehen/Joggen/Rennen/Ducken/Idle, **Kampfhaltung `MOB1_Stand_Relaxed_Fgt_v1/v4`**, Tod, Gespräch; je mit/ohne Wurzelbewegung (`_IP`/`_IPC`) | AR (Retarget LS-Mensch), WD (Kampfhaltung für Faust/Messer), SPIEL | nein | offen |
| Animation | `MC_Sample` | MCUE5v2 (eigenes UE5-Skelett) m/w, 127 Clips: **`UndeadFours` (Zombie auf allen vieren)**, `ProneCrawl` (Kriechen), `InjuredBelly` (verletzt gehen, zu Boden), `Drunk_Loco_Walk` (taumeln), `Ready_Fight_…_Knockdown`, `StandDrillLow`; dazu Verkaufsautomat (8 Static Meshes), Buch | AR (Zombie- und Verletzt-Clips), SPIEL, VFX (Knockdown/Ragdoll-Übergang) | nein | offen |
| Zombies | `Zombie_Number_7_Animated`, `_8_`, `_10_` | Tony Flanagan, je `source/zom_*.glb` mit Animationen + 2K-Texturen (Körper, Hose) | **umgewandelt** 17:42 → `assets/zombies_tf/`: TF7/TF8/TF10, Mixamo-Skelett 65 Knochen, LOD0 ~15k / LOD1 ~4k, VAT LOD0+LOD1 (806–838 Zeilen), 10 Clips (idle, gehen, rennen, angriff, beissen, schreien, umfallen, sterben, kriechen, kriechen_schnell; TF7 ohne kriechen_schnell), Materialfehler der Quelle behoben; **TA 17:46: angleichen** (TF10 Haar dunkelbraun, Wunden rotbraun; TF8 Haut entsättigen → graubeige; TF7 orange glühende Wunden → rotbraun ohne Emission) · QS: gesperrt (Palette) · **Vorschau nicht aus Spiel** | AR (Abnahme), SPIEL (Einbau), VFX, TA | nein | **P2 M-12** TF7/8/10 Größe im Spiel nachweisen |
| Stationen (**umgewandelt** 19:00, **Neufassung fertig 7.12. 00:40** (7 Modelle: amboss_1–3, ofen_alt_1/2, werkbank_metall_abgenutzt/_rostig; Kollision `-colonly` Trimesh ≤2 cm, Debug- und Maßstabsbilder in vorschau/ → **QS ok (Ober-QS 7.12. 00:28): werkbank_metall_abgenutzt/_rostig, ofen_alt_1/2, amboss_1, amboss_3** · Ambosse als Schmiede-Station nur mit Klotz 0,08–0,12 m höher (Bahn 0,75–0,80), sonst nur Deko · **amboss_2 → `zurueckgestellt/`** (00:58) · ofen_alt_2 Kollision neu 982 Dreiecke/1,71 cm (glb ersetzt 00:58, **Bau/Welt-QS 00:32 frei, keine offenen Punkte**) · Platzierungsregeln im LIESMICH (Sockel +0,08 amboss_1, +0,12 amboss_3) · Schatten künftig nur am Objekt messen · Bau/Welt-QS 00:28: Form + Kollision FREI (P2: amboss_2 nur 0,26 m hoch → Platzierungsregel Klotz/Werkbank ins LIESMICH; ofen_alt_2 Kollision 5.000 → ≤1.000 Dreiecke bei ≤2 cm; Schatten Ambosse 21/33 % bei Bild-QS); **zurückgestellt** in `zurueckgestellt/`: amboss_4, generator_elektrisch, gasherd_alt, kaffeemaschine/toaster/wasserkocher_retro, backofen_gross_rostig (**gesperrt M-26**, ~×0,6 zu groß)) → `assets/fab_stationen_kueche/`: amboss_1–4, werkbank_metall_abgenutzt/_rostig, generator_elektrisch; aussortiert: Schmiede `Blacksmith_s_Forge` (Fantasy-Stil, passt nicht zu Megascans), `Old_diesel_generator` (nur Texturen, kein Mesh)) | `Blacksmith_Anvil` (×4), `Blacksmith_s_Forge`, `Worn_Metal_Workbench`, `Rusty_Metal_Workbench`, `Electric_Generator`, `Old_diesel_generator` | Amboss, Schmiede, Werkbänke, 2 Generatoren | SPIEL (Stationen, Strom) | ja (ohne Durchsicht) (QS_CHECK.md, Spielbilder) · QS 19:01: optisch ok Amboss 1–3, Öfen 1/2, Gasherd (P2 Front fast schwarz), Werkbänke; Endfreigabe erst mit Rückseiten-Tafel (vorn/hinten/links/rechts/oben + Schatten-/Lichtverhältnis); gesperrt: Backofen groß (Platten versetzt, Front fehlt), Amboss 4 (schwebt, nur mit Holzklotz/als Teil von Amboss 3), Generator (leuchtend blau), Wasserkocher/Toaster/Kaffeemaschine (wie neu, Schriftzug „Vintage“, Wasserkocher 64k ohne LOD); P2 SPIEL: Werkbank-Kollision nach Form (Platte + Beine) · Bild-QS 19:13 zusätzlich: Gasherd gesperrt (Herstellerschrift, leuchtende Digitalanzeige → aus, Türgriff grell blau → matter Chrom), Toaster-Typenschild leeren, Ofen 1 Wappen „150“ prüfen (P2), Generator weißes Schild, Rückseiten + 35-%-Schattenmessung fehlen; Backofen groß bleibt gesperrt (QS 19:13, strengere Sicht). **Stand 19:13: optisch ok nur Amboss 1–3, Ofen 1/2 (Ofen 1 P2 Wappen neutral oder LIZENZ_ROT), beide Werkbänke; Endfreigabe nach Rückseiten** · Bau-/Welt-QS 19:38 gesperrt: Werkbänke P1 Kollision je Platte/Beine/Fachboden statt konvexer Hülle (Master Z.455), P1 Durchsicht/Rückseite/Gegenlicht/Draufsicht fehlt bei allen 14, P1 Amboss 4, P2 Kollisionsbild je Station (`qs/QS_BAU_WELT.md` Runde 3) | M-07 behoben 21:13: Werkbank abgenutzt ×1,10 → Arbeitshöhe 0,846, rostig ×1,08 → 0,89 (Kollision jetzt nach Form); Amboss 2 0,26 = Tischamboss nur mit Klotz |
| Küche (**umgewandelt** 19:00, **Neufassung fertig 7.12. 00:40** (7 Modelle: amboss_1–3, ofen_alt_1/2, werkbank_metall_abgenutzt/_rostig; Kollision `-colonly` Trimesh ≤2 cm, Debug- und Maßstabsbilder in vorschau/ → **QS ok (Ober-QS 7.12. 00:28): werkbank_metall_abgenutzt/_rostig, ofen_alt_1/2, amboss_1, amboss_3** · Ambosse als Schmiede-Station nur mit Klotz 0,08–0,12 m höher (Bahn 0,75–0,80), sonst nur Deko · **amboss_2 → `zurueckgestellt/`** (00:58) · ofen_alt_2 Kollision neu 982 Dreiecke/1,71 cm (glb ersetzt 00:58, **Bau/Welt-QS 00:32 frei, keine offenen Punkte**) · Platzierungsregeln im LIESMICH (Sockel +0,08 amboss_1, +0,12 amboss_3) · Schatten künftig nur am Objekt messen · Bau/Welt-QS 00:28: Form + Kollision FREI (P2: amboss_2 nur 0,26 m hoch → Platzierungsregel Klotz/Werkbank ins LIESMICH; ofen_alt_2 Kollision 5.000 → ≤1.000 Dreiecke bei ≤2 cm; Schatten Ambosse 21/33 % bei Bild-QS); **zurückgestellt** in `zurueckgestellt/`: amboss_4, generator_elektrisch, gasherd_alt, kaffeemaschine/toaster/wasserkocher_retro, backofen_gross_rostig (**gesperrt M-26**, ~×0,6 zu groß)) → `assets/fab_stationen_kueche/`: ofen_alt_1/2, gasherd_alt, backofen_gross_rostig, kaffeemaschine/wasserkocher/toaster_retro; aussortiert: `InfinityAssets` (Diorama VintageRoom, glb defekt), `Vending_Fridge_Pack_LOWPOLY` (Low-Poly, flache Optik); Restaurantküche folgt mit Gruppe 3) | `Old_Stove` (2 Varianten), `Old_Gas_Stove_and_Oven`, `Big_Old_Rusted_Oven`, `Retro_Kitchen_Appliance_Pack`, `Free_Restaurant_Kitchen_Sample`, `Vending_Fridge_Pack_LOWPOLY`, `InfinityAssets` (Kühlschränke) | Öfen, Retro-Küche, Restaurantküche, Kühlschränke | SPIEL (Küche, Behälter) | ja (ohne Durchsicht) (QS_CHECK.md, Spielbilder) · QS 19:01: optisch ok Amboss 1–3, Öfen 1/2, Gasherd (P2 Front fast schwarz), Werkbänke; Endfreigabe erst mit Rückseiten-Tafel (vorn/hinten/links/rechts/oben + Schatten-/Lichtverhältnis); gesperrt: Backofen groß (Platten versetzt, Front fehlt), Amboss 4 (schwebt, nur mit Holzklotz/als Teil von Amboss 3), Generator (leuchtend blau), Wasserkocher/Toaster/Kaffeemaschine (wie neu, Schriftzug „Vintage“, Wasserkocher 64k ohne LOD); P2 SPIEL: Werkbank-Kollision nach Form (Platte + Beine) | Gasherd, Öfen ok |
| Möbel (**umgewandelt** → `assets/fab_moebel/`; Spielnamen für Seating.ByName (PR #12, 5af9777): sofa_holz = Truhenbank/Küchenbank, bank_holz = Wandbank, sofa_polster = Zweisitzer, Stühle = Stuhl: sofa_holz, stuhl_holz_alt, stuhl_holz_weiss, bank_holz; Kollision nach Form (Trimesh), Sitzhöhe/Sitzmitte in info.json) | 20× `Residential_European_Rural_Furniture_*` (Bett, Bank, Stühle, Kommoden, Nachttisch, Tellerregal, Regale, Sofa, Hocker, Tische, Waschtisch), 7× `Historic_Mansion_Furniture_*` (Stühle, 2 Schreibtische, Kommode, Sofa, Schrank) | Megascans | SPIEL (Deko frei setzbar, Kollision nach Form), TA | ja | **Gruppe 3a QS ok (Ober-QS 7.12. 00:13): bank_holz nur Deko, kamin_2 nur Halle/draußen;** Stühle ok; Stühle, bank_holz FREI; sofa_holz FREI als **„Truhenbank/Küchenbank“** (nicht Sofa); **P2 M-08 offen** sofa_polster (0,62 tief; auch kompakter Zweisitzer 0,70–0,80) → Tiefe anpassen oder Sitzbild mit 1,80-m-Figur (Gesäß/Oberschenkel stehen nicht über); Kamine nach Korrektur neu messen |
| Kamine (**umgewandelt** → `assets/fab_moebel/`: kamin_1, kamin_2; in Korrektur 22:23: Rückwand, Ausrichtung) | `Fireplace`, `Fireplace_Low_poly`, `Candlestick___Chandelier___Candle_Holder` | 2 Kamine (+ Kerzenleuchter) | SPIEL, VFX (Feuer) | nein | **M-09 entschieden (Ober-QS 22:59):** kamin_2 1,78×3,86×2,65 > 3-m-Geschoss → nur Deko im Freien/in Hallen, **nicht in Häusern** |
| Pflanzen | `Boxwood`, `Broadleaf_Lady_Palm`, `Lady_Fern`, `Flower_Pot` | Megascans | SPIEL (Deko), WELT (Farn), TA | nein | offen |
| Lampen | `Fluorescent_Ceiling_Lamp`, `Rusty_Bulkhead_Light`, `Hazard_Light`, `Wooden_Floor_Lamp`, `Urban_Office_Equipment_Lamp_Metal_Old`, `Industrial_Interior_Construction_Equipment_Lamp_S`, `Industrial_Wall_Light`, `Historic_Medieval_Library_Chandelier_Metal_Rusty_01`, `Game_Ready___Free_Table_Lamp`, `Vintage_desk_lamp`, `Old_Lantern`, `Woodsman_Collection_Railroad_Lantern`, `Lighting_Fixtures_Set_1_Free`, `Flood_light_02` | Innen- und Arbeitslampen | SPIEL (Lichter als Deko), TA (Lichtquellen, Schatten) | nein | offen |
| Straße (**umgewandelt** → `assets/fab_welt_w3/`: 10 Straßenleuchten + große Laterne, 5 Bushaltestellen) | `Street_Lamp`, `Free_Street_Lights_Pack_01`, `Bus_Stop_Shelters_Signs_Pack_Australian` (5 Haltestellen) | Laternen, Bushaltestellen | WELT (Straßen, Orte), TA | nein | Leuchten 4,4–8 m ok, Haltestellen 1–4 ok; **P2 M-11** Haltestelle 5 (6,67×4,33×4,62) prüfen |
| Trümmer | `Industrial_Abandoned_Factory_Debris_*` (4), `Industrial_Abandoned_Factory_Rubble_Pile_Brick_L` | Megascans Fabrikschutt | WELT (POI-Zustände zerstört), VFX | nein | offen |
| Baustelle | `Construction_VOL2` | Dekogon, aus Unreal mit manifest | WELT (POI), SPIEL | nein | offen |
| Endzeit | `FREE_Post_Apocalypse_Survivor_Environment_Kitbash_set`, `Post_Apocalyptic_Survival_Urban_City_Props_Mini_Set_6_Free_G`, `Abandoned_Props_Free_Sample_10_props_Clean___Worn___Abandone` | Kitbash, Stadt-Requisiten, verlassene Requisiten | WELT (POI), SPIEL | nein | offen |
| Holzkisten (**umgewandelt** 22:23 → `assets/fab_kisten/`) | aus `Abandoned_Props_Free_Sample…` ([Fab](https://www.fab.com/listings/8d3fdcbb-15d6-4444-b398-665951b4ab9f), adrbn, kostenlos; Lizenzart auf Listing-Seite durch QS bestätigen) | 5 Zustände (intakt, abgenutzt, offen, verlassen_b, verlassen_c), 542–554 Dreiecke, Kollision = Sichtnetz als Trimesh, einheitlich ×0,90; 1,12 × 0,74 × 0,76 m (geschlossen) bis 1,39 × 0,74 × 1,23 m (aufgebrochen) | KISTE, POI, SPIEL, TA · **v2 QS ok (Ober-QS 7.12. 00:13)** (91 Bilder in vorschau/, Kollisions-Debug, Maßstab; Platzierungsregel im LIESMICH); schriftlich erledigt: Maße, konvexe Kollision, 200-Kisten-Anhalt, 01d-Zuordnung; P2 Platzierungsregel für zerstoert 1,42×1,43 / truemmer 2,46×1,50 · vorher **QS: gesperrt (Maße/Kollision/Zustände)** — Bau/Welt-QS Runde 13: B×H×T einheitlich (Y = Höhe), Zustände offen/verlassen_b/_c vertauscht; Kollision Box (intakt/abgenutzt/verlassen_c) bzw. konvexe Teile (offen/verlassen_b) ≤ 2 cm + Debugbild + Messung 200 Kisten Trimesh vs. Box; Tabelle Variante → 01d-Zustand → Behälterzustand (PR #13); Gegenlicht verlassen_b heller | ja | **Maßstab FREI (M-16 erledigt)**; vorher P2 M-16 geschlossen 1,12 × 0,76 passt nicht ins 1-m-Feld → **KISTE entschieden 22:24: ×0,80 (~1,00 × 0,66 × 0,68) für 1 Feld**, kein 2×1; Lagerkiste bleibt Truhe mit Beschlag (gesucht); aufgebrochene Zustände als Deko/Trümmer frei |
| Fahrzeuge (**umgewandelt** → `assets/fab_welt_w3/`: Geländewagen, Schwerlaster, Motorrad, ZIS-Lkw (ohne Texturen geliefert) als Wracks) | `4x4_Overland_SUV_…`, `ZIS_42_Soviet_Military_Truck`, `Semi_Truck`, `Semi_Truck_Gameready`, `Fire_Truck`, `PAZ_652` (Bus), `Doomsday_Pickup_Truck_…`, `Post_Apocalyptic_Motorcycle_…` | 8 Fahrzeuge | WELT (Wracks als Deko jetzt), Fahrbares erst M3 · zurückgestellt | nein | **P1 M-10** Schwerlaster 3,64 m breit (≤ 2,55/3,0); Geländewagen, ZIS, Motorrad ok |
| Klang (zuständig jetzt SOUND statt AS) | `Essential_Ambience_SFX`, `Free_City_Nature_Sounds`, `Male_Character_Vocalizations_Sound_Effects_Pack_LITE_Edition`, `Health_Damage_System_Sound_Effects_Pack` | Umgebung, Stimmen, Schaden | AS (OGG wie Sonniss), SPIEL, UI | nein | offen |
| Musik | `LAMENT___Post_Apocalyptic_Horror_Music___Free_Starter_Pack` | Musik, niedrige Priorität | SPIEL | nein | offen |
| Klang 2 (**umgewandelt** 19:08 → `assets/sounds/fab_runde2/`) | `Thunder_Sounds` (Gregor Quendel: 3 Donner −20 LUFS + 1 Gewitter-Regen-Schleife −23 LUFS), `HorrorAmbientSFX` (danes_dysfunction: 19 Drone-Schleifen −23 LUFS ±0,1 LU), `Footsteps_Volume_02` (The Sound Guild: 103 Schritte auf 15 Untergründen, −20,0 bis −17,8 LUFS), `Interface_And_Item_Sounds` (Daydream Sound: 52 von 117, Comic/Sci-Fi aussortiert, −21,4 bis −19,8 LUFS) | OGG, True Peak ≤ −1,6 dBTP, kein Clipping, Hörproben + Nahtbilder | SOUND (Abnahme), SPIEL (Schritte, Ambience), WELT (Donner/Regen), UI (Oberfläche) · QS: Lizenz ok; Fab-Links: [Thunder](https://www.fab.com/listings/c832a656-f75c-45fc-bdb1-8fb702a7ba90), [Horror Ambient](https://www.fab.com/listings/85cf0752-628a-4ed2-b68d-0234cc7ad8c2), [Footsteps](https://www.fab.com/listings/672beb9d-cfae-4cc6-ac61-7a954df4780b), [Interface](https://www.fab.com/listings/78e31bcc-adfc-4816-8e10-609320deeeb1) → in LIZENZEN.md eintragen (SPIEL); QS 19:12 nachgemessen: Gewitter, Oberfläche, Schritte technisch frei · **Lord 19:15 Höreindruck: Gewitter gut, könnte besser sein; Schritte und UI-Klänge gefallen nicht** → Schritte und Oberfläche werden von SOUND ersetzt (nicht nachgebessert); **Horror-Atmo gesperrt**: keine der 19 „_loop“ ist eine echte Schleife (11 ein-/ausgeblendet, 6 springen am Schnitt, `wide` Pegelsprung) → Überblendung 1–2 s, Sprung < 0,01, RMS Anfang/Ende ±20 % | ja | offen |
| Wetter-Klänge (SOUND, abgegeben 19:32 → `assets/sounds/wetter/`, ersetzt `fab_runde2/gewitter/`) | Fab [Free City & Nature Sounds](https://www.fab.com/listings/15f8225f-057b-4536-af62-7a43ec328632) (Gregor Quendel), Fab [Essential Ambience SFX](https://www.fab.com/listings/c4e9f60e-f1c1-433c-8b1b-fb5867da0d64) (Sound Kajiya), Sonniss GDC 2026 | 41 OGG: Donner nah/mittel/fern/innen je 8, 9 Schleifen Regen/Dach/Wind | WELT (Wetter), SPIEL · QS: offen | ja (laut SOUND) | offen |
| UI-Klänge v2 (SOUND, abgegeben 20:52 → `assets/sounds/oberflaeche/`, ersetzt `assets/sounds/ui/` (abgelehnt) und `fab_runde2/oberflaeche/`) | Kenney „RPG Audio“ + „Impact Sounds“ (🟢 CC0), Sonniss GDC 2026 Teil 1 (344 Audio, Cinematic Sound Design, Epic Stock Media, InMotionAudio; 🟡 Sonniss-EULA); roh `_quellen\sounds\kenney\`, `_quellen\sounds\auswahl_ui\` | 984 OGG, Liste in QS_CHECK.md | UI, SPIEL · QS: wartet auf Technikfreigabe Ober-QS | ja | offen |
| Horror-Atmo v2 (SOUND, 21:29 → `assets/sounds/horror_atmo/`, ersetzt `fab_runde2/horror_atmo/`) | Fab [Horror Ambient Sound Effects Pack_01](https://www.fab.com/listings/85cf0752-628a-4ed2-b68d-0234cc7ad8c2) (danes_dysfunction, aus Lords Fab-Bibliothek bestätigt 19:11) | 19 Drones, jetzt nahtlos | SPIEL, WELT · QS: wartet auf Ober-QS | ja | – |
| Atmo (SOUND, 21:29 → `assets/sounds/atmo/`) | SOUND-Auswahl | Uferwellen, Hagel innen neu gepegelt; `gewitter_aussen_loop` entfällt | WELT, SPIEL · QS: wartet auf Ober-QS | ja | – |
| Lord-Kauf (angekündigt) | 344 Audio „First Steps“ (itch.io) → `I:\LordSurvival\_quellen\sounds\344_first_steps\` | – | SOUND · angefragt | – | offen |
| U-Bahn (nicht eilig, W7 nach W3–W6; Bedarf WELT: Tunnelbeton/Tübbing, Gleis, Bahnsteigkante, Stationsfliesen als Material; Deko Lampen, Kabeltrassen, Lüftungsgitter, Schaltschrank, Spinde, Hermetiktür; 3 Züge als Wracks) | `ModularSubwayTunnels` (roh seit 17:54, 15 GB) | Abandoned World, 284 Meshes als FBX + GLB (GLB mit eingebackenen Materialien; fürs Spiel FBX + PNG nehmen), 154 PNG-Texturen, 69 Materialinstanzen, `manifest.json`. Baukasten: Tunnelröhren, Kurven mit Gleis, Gleisteile, Korridore, Räume, Treppen, Schleusentore/Hermetiktüren, Lüftung, Kabel, Schaltschränke, Dieselgenerator, Züge (3), Möbel (Spinde, Regale, Hocker, Bänke), Lampen, Warnschilder | WELT (W7), AS (Umwandlung), TA (Material/Licht), SPIEL (Türen, Generator) · QS: Lizenz ok; gesperrt (Vorschau, Schilder, Blockregel): englische Schilder/Fremdlogos durch eigene deutsche Texte ersetzen; keine fertigen Tunnelstücke in die Welt (Master v18 04/04d), nur Material- und Deko-Quelle oder nach Blockraster in Blockformen umsetzen | nein | offen |
| Nahkampf (Ego) | Projektdateien `animation_quellen/`: `bumstrum_brecheisen` (1 Clip), `bumstrum_messer` (1), `1matzh_faeuste` (16), `relloksator_rohr` (5), `cloack3r_katana` (5, Objekt-Animation ohne Skelett; **verworfen: Cloack3R ist nicht Urheber (stammt aus fremdem FPS-Asset), Ordner mit GESPERRT.txt markiert**), `javelinyu_nahkampf` (1), `drillimpact_psx_arme` (18; nur Bewegungsvorlage, Netz 1256 Dreiecke PSX-Stil darf nicht ins Spiel) · je `info.json` mit Nennung | 🟡 CC BY 4.0 (PSX-Arme: Sketchfab Free Standard) · roh, von AR geholt 6.12. | AR (Umwandlung auf LS-Mensch), WD (Einbau Nahkampf) · QS: Lizenz ok als Vorlage (Nennung in LIZENZEN.md beim Einbau); gesperrt (Vorschau fehlt) | nein | offen |
| Mixamo | noch nicht geholt | Adobe-Mixamo-Bedingungen | AR · wartet auf Lords Login | nein | offen |

**Ausgeschlossen (nicht verwenden, Lord-Regeln):** rotes Wrack, Crushed Classic, Traktor-Scan, Bus House, Bus Depot, `Rusty_stove_photogrammetry`, Old Abandoned Rusty Cars.
Nicht geliefert bzw. offen aus der Holliste: Zombie Crawl, Zombie Lite + Dismemberment, Megascans „Unfinished Building“, Dark Ambient „Into Insanity“.

## 3b. Gesucht (Bedarf der Rollen)

| Seit | Gesucht | Für | Kandidaten | offen |
|---|---|---|---|---|
| 6.12. 21:13 | (Kandidat) Beutekiste aus Abandoned Props | TA, KISTE, POI | **geliefert 22:23** → `assets/fab_kisten/` |
| 6.12. 21:53 | Polstersofa 0,80–1,00 m tief (Gratis, sauberes Einzelmodell) | SITZ, POI | keins in fab_gratis; AS hat beim UE angefragt (22:23) |
| 6.12. 19:04 | Holztruhe mit Eisenbeschlag, ca. 1,0 × 0,62 × 0,6 m, Deckelfuge, Scharniere, Eckwinkel, Seitengriffe (ersetzt Code-Platzhalter Lagerkiste) | KISTE (QS-Wunsch) | U-Bahn `wood_box` (8 Varianten, prüfen); sonst offen | offen |
| 6.12. 19:28 | **Vorrang (sperrt PR #12):** je 1 Sofa, Sessel/Stuhl, Bank + `Fireplace` (nicht Low_poly); info.json mit Sitzhöhe und Mitte der Sitzfläche; Kamin wird Modellvariante in `Fireplace.Build` | SITZ | Rural `Sofa_Wood`, Mansion `Sofa_Mixed_Old_02`, Rural `Chair_Wood_Worn_01` / Mansion `Chair_Mixed_Old_13`, Rural `Bench_Wood_S`, `Fireplace` | offen |
| 6.12. 17:30 | Boxer-/Nahkampf-Idle | WD | MCO `MOB1_Stand_Relaxed_Fgt_v1/v4`, Sketchfab-Nahkampf (AR) | offen |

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
| 6.12. 17:33 | UE: Fab-Gratislieferung (rund 90 Ordner, 7,2 GB) in `_quellen\texturen\fab_gratis\` | AS, AR, WD, SPIEL, WELT, TA, VFX, UI, QS |
| 6.12. 17:34 | AS beginnt Zombies 7/8/10 → `assets/zombies_tf/`; danach Stationen/Küche, Möbel/Lampen/Pflanzen, Klänge | – |
| 6.12. 17:34 | QS: alle Fab-Gruppen gesperrt bis Vorschau-Freigabe; UE4-Mannequin gesperrt (Logo) | AS, AR |
| 6.12. 17:38 | AR: 7 Sketchfab-Nahkampf-Ego-Pakete roh in `animation_quellen/` | WD, QS |
| 6.12. 17:39 | QS: Nahkampf-Pakete Lizenz ok (Vorlage), Katana gesperrt (Herkunft), M4/xidePunk gesperrt bis info.json | AS, AR |
| 6.12. 17:39 | QS: M4/xidePunk Lizenz frei; Manny-Arme aus xidePunk nicht ins Spiel | AS, AR, WD |
| 6.12. 17:40 | WZ: Glock 21, M1911, Revolver .357, MP5A5, P90, FAL (rot) + Welt-LODs 50/15 % für alle | WD, TA (Glock 78,8k), QS |
| 6.12. 17:40 | AR: Katana verworfen (Fremdherkunft bestätigt), Epic-/PSX-Netze werden nicht verwendet | QS |
| 6.12. 17:41 | QS: sechs neue Waffen lizenzseitig ok (rot); optisch frei nur Grundwaffe Makarov/Malorian/MP9/Rainier | WZ, WD |
| 6.12. 17:42 | AS: Zombies TF7/8/10 fertig in `assets/zombies_tf/`; beginnt Stationen und Küche | AR, SPIEL, VFX, TA, QS |
| 6.12. 17:46 | TA: Glock frei (Rahmen 100k montiert); Zombies TF angleichen nach Zombie-Palette | AS, QS, WZ |
| 6.12. 17:47 | QS: Glock nur budgetseitig frei, gesperrt (Magazinboden, Einzelbilder) | WZ |
| 6.12. 17:54 | UE: U-Bahn `ModularSubwayTunnels` fertig (284 Meshes). Bestand fab_gratis nach git-stash geprüft: alle Ordner vorhanden | WELT, AS, TA, QS |
| 6.12. 17:55 | QS: U-Bahn Lizenz ok, Auflagen Schilder und Blockregel | WELT, AS |
| 6.12. 17:57 | Lord-Regel: Vorschau nur aus dem Spiel (TA-Vorschau-Szene); betroffene Einträge markiert | AS, WZ, AR, WELT |
| 6.12. 18:00 | WELT: U-Bahn erst W7 (Teileliste eingetragen); für W3 vorher Straßenlaternen, Bushaltestellen, 8 Fahrzeugwracks | AS |
| 6.12. 18:03 | QS-Regel: nur Lieferungen mit `QS_CHECK.md` (A+B) annehmen; bisher hat keine Lieferung eine | alle liefernden Rollen |
| 6.12. 18:13 | TA: Spiel-Vorschau-Szene fertig (b681043, docs/VORSCHAU.md) | AS, WZ, AR, WD, VFX, WELT, SPIEL, UI |
| 6.12. 18:20 | UE: Klang 2 (Donner, Horror-Ambience, 103 Schritte, 117 UI-Klänge) | AS, SPIEL, WELT, UI, QS (gebündelt nach 18:35 wegen Nachrichtenlimit) |
| 6.12. 18:38 | QS: Klang 2 Lizenz ok, Auflagen Prüfliste H Audio | AS |
| 6.12. 19:00 | AS: Gruppe 2 Stationen/Küche (14 Modelle, mit QS_CHECK); glb-JPEG-Fehler behoben (TF, Felsen, Händler v1, W3); AAB-VAT neu mit Kappen | QS, SPIEL, TA, WELT, VFX |
| 6.12. 19:01 | QS: Gruppe 2 teils ok (Rückseiten fehlen), 6 Modelle gesperrt; JPEG-Fix-Modelle neu vorlegen | AS, SPIEL, TA |
| 6.12. 19:01 | AS: Schmiede, Dieselgenerator, InfinityAssets, Vending Fridge aussortiert (Gründe im Abschnitt 3); Restaurantküche mit Gruppe 3 | – |
| 6.12. 19:04 | KISTE sucht Holztruhe mit Eisenbeschlag (Abschnitt 3b) | AS |
| 6.12. 19:08 | AS: Klang 2 fertig in `sounds/fab_runde2/` mit QS_CHECK | QS, SPIEL, WELT, UI |
| 6.12. 19:11 | UE: Fab-Links der 4 Audio-Pakete | QS, SPIEL |
| 6.12. 19:12 | QS: Klang 2 technisch frei außer Horror-Atmo (keine echten Schleifen) | AS |
| 6.12. 19:13 | Bild-QS: Gruppe 2 weitere Sperren (Gasherd, Toaster-Schild) | AS, TA |
| 6.12. 19:13 | QS-Abgleich: Gasherd, Toaster gesperrt; Backofen bleibt gesperrt | – |
| 6.12. 19:15 | Lord: Gewitter gut (verbesserbar), Schritte und UI-Klänge abgelehnt; neue Rolle SOUND | SOUND, AS, SPIEL, UI, QS |
| 6.12. 19:16 | SOUND übernimmt alle Klänge (Auswahl bis QS_CHECK); Schritte/Oberfläche werden ersetzt | AS |
| 6.12. 19:28 | SITZ braucht zuerst Sofa, Stuhl, Bank, Kamin (sperrt PR #12) | AS |
| 6.12. 19:32 | SOUND: Wetter-Klänge (41 OGG) in `sounds/wetter/`; Lord-Kauf 344 Audio First Steps angekündigt | QS, WELT |
| 6.12. 19:33 | UE: Fab-Links Free City & Nature Sounds, Essential Ambience SFX | SOUND |
| 6.12. 19:34 | Ober-QS: Bilder nur über Ober-QS an Lord; neuer Pflichtpunkt Durchsicht und Löcher | AS, WZ, AR, SOUND |
| 6.12. 19:38 | Bau-/Welt-QS: Gruppe 2 Bau-Teil gesperrt (Kollision Werkbänke, Durchsicht) | AS |
| 6.12. 19:50 | Ober-QS: Ansichten gegenlicht + seite Pflicht (TA 6479f17) | AS, WZ, Waffen-Helfer, AR, VFX |
| 6.12. 20:52 | SOUND: UI-Klänge v2 (984 OGG) in `sounds/oberflaeche/` | UI, QS |
| 6.12. 21:09 | MASS: Messung Bestand (P1 Schwerlaster zu breit, P2 Werkbank, Sofa/Bank, Kamin 2, Haltestelle 5, TF-Größe); nachgetragen: `fab_welt_w3`, `fab_moebel` umgewandelt | AS |
| 6.12. 21:13 | AS: Werkbänke skaliert (M-07 behoben), Mansion-Sofa folgt, Beutekiste aus Abandoned Props in Arbeit; Abgaben künftig mit B×H×T + Maßstabsfigur | MASS, SITZ |
| 6.12. 21:29 | SOUND: Horror-Atmo v2 nahtlos, Atmo neu gepegelt | QS |
| 6.12. 21:53 | MASS: bank_holz frei; sofa_polster 0,62 tief (P2) | AS, SITZ |
| 6.12. 22:15 | MASS: Stühle, sofa_holz (als Truhenbank) frei; Händler v3 Oberarm P2 M-15 | SITZ, AR |
| 6.12. 22:16 | SITZ: Spielnamen der Möbel für Seating.ByName festgelegt | POI |
| 6.12. 22:23 | AS: Holzkisten (5 Zustände) in `fab_kisten/`; Kamine in Korrektur; Sofa beim UE angefragt | MASS, KISTE, QS |
| 6.12. 22:24 | MASS: fab_kisten Proportion frei, P2 M-16 Rastergröße; Zweisitzer frei · Ober-QS: Lizenz ok, Fab-Link fehlt | AS, KISTE |
| 6.12. 22:24 | MASS-Korrektur: sofa_polster bleibt P2 M-08 | AS |
| 6.12. 22:24 | KISTE: Beutekiste ×0,80 für 1 Feld | AS |
| 6.12. 22:25 | UE: Fab-Link Abandoned Props (adrbn); Lizenzart noch bestätigen | QS |
| 6.12. 22:25 | Bau/Welt-QS: fab_kisten gesperrt (Runde 13) | AS |
| 6.12. 22:59 | MASS/Ober-QS: kamin_2 nur Deko draußen/Hallen (M-09); fab_kisten Maßstab frei (M-16); Händler v3 gesperrt P1 M-18 (Füße im Boden) | AS, SITZ, POI |
| 6.12. 23:16 | Bau/Welt-QS: fab_kisten v2 ungeprüft (vorschau/ leer), P2 Platzierungsregel Trümmer | AS |
| 6.12. 23:34 | AS: fab_kisten v2 Bilder nachgelegt (80), Platzierungsregel erledigt | Bau/Welt-QS |
| 7.12. 00:11 | WZ: Waffen-Bildfreigabe (5 frei, 5 in Prüfung, 10 offen), PR #6 f83a560 | – (nur Katalog) |
| 7.12. 00:13 | Ober-QS: QS ok M4 Block II/Glock 21/M1911 (Grundwaffe), Händler v3j, fab_moebel 3a, fab_kisten v2, TA-beton-innen; gesperrt TA-boden-scans, TA-zerstoerung-041, VFX-Kappen R9 | KISTE, SITZ, POI, SPIEL |
| 7.12. 00:13 | AS: Gruppe 2 Stationen/Küche wird neu gefasst: bleiben amboss_1–3, ofen_alt_1/2, backofen_gross_rostig, 2 Werkbänke; amboss_4, generator_elektrisch, gasherd_alt, 3 Retro-Küchengeräte → `zurueckgestellt/` (gesperrt/kein Endzeit-Look); Abgabe ~00:35 | – (nur Katalog) |
| 7.12. 00:27 | AS: Gruppe 2 neu fertig (7 Modelle), backofen_gross_rostig ebenfalls zurückgestellt | Bau/Welt-QS, MASS |
| 7.12. 00:28 | Bau/Welt-QS: Gruppe 2 Form/Kollision frei, P2 amboss_2 Platzierung, ofen_alt_2 Kollisionsdreiecke | AS |
| 7.12. 00:28 | Ober-QS: Gruppe 2 QS ok (6 Modelle), amboss_2 gesperrt (Schatten 22 %), backofen M-26 gesperrt, Ambosse nur mit Klotz als Station | AS, SPIEL |
| 7.12. 00:58 | AS: Gruppe 2 P2 erledigt (ofen_alt_2 Kollision 982, LIESMICH, amboss_2 zurückgestellt) | Bau/Welt-QS, Ober-QS |
| 7.12. 00:32 | Bau/Welt-QS: Gruppe 2 Nachprüfung frei, 6 Modelle ohne offene Punkte | SPIEL |
| 7.12. 00:36 | Waffen-Helfer: 12 Waffen (rot) umgewandelt, Branch 9bleiu 4b456d6, mit QS_CHECK | Ober-QS, Bild-QS, WD (vom Absender) |
| 7.12. 05:27 | Waffen-Helfer: Paket 3 (10 Waffen, rot) umgewandelt, Bild-QS frei, cc57375 | Ober-QS (Endfreigabe), MASS (M-28), WD |
