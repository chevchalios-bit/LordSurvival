# Feuer und Abbrennen von Gebäuden – Plan (nur Plan, nichts eingebaut)

Stand 15.12.2026, Lord 21:52 Berlin: „Ja, aber nur erstellen lassen, und was kostet das an FPS, wenn so ein ganzes Haus aus hunderten von Blöcken anfängt abzubrennen und durch Feuer zerstört wird?“
Dieses Blatt ist der Plan. Es ändert keinen Code. Alle Zahlen zur Leistung sind **Schätzungen** und müssen am Referenz-PC gemessen werden (Abschnitt 8).

## 0 Kurzantwort

- Godot hat keine Feuer-Physik (keine Strömungssimulation). Das braucht es auch nicht: Kein Spiel dieser Art simuliert echte Flammen.
  Die Ausbreitung ist **Zellen-Logik auf dem Blockraster**, die Optik sind **GPU-Partikel, Flammen-Shader, Rauch und Licht**.
- **Kosten für ein brennendes Haus (300–800 Blöcke), Spieler 10–20 m davor, Grafik Hoch, mit den Gegenmaßnahmen aus diesem Plan:**
  - GPU: etwa **+0,8 bis +1,5 ms** je Bild (Partikel-Überzeichnung und Licht sind der Hauptposten).
  - CPU-Hauptfaden: etwa **+0,2 bis +0,5 ms** im Schnitt, Spitzen beim Einsturz bis etwa +1,5 ms.
  - Heute (GPU Stadt ≈ 3,6 ms, gemessen 12.12.) bleibt das klar über 144 FPS.
    Mit voller Endgrafik in der Hordennacht ist das GPU-Budget aber schon voll (LEISTUNG.md: −0,26 ms überbucht).
    Dann kostet jede Millisekunde etwa 20 FPS: **ein brennendes Haus nah ≈ 144 → 120–130 FPS**, wenn wir nichts abgeben.
    Deshalb bekommt Feuer ein festes Budget (0,6 ms GPU auf Hoch) und skaliert sich selbst herunter (Abschnitt 6).
- **Ohne Gegenmaßnahmen** (ein Emitter und ein Licht je Block, Netz-Neubau im Hauptfaden, jeder Block ein Physik-Trümmerteil)
  wären es grob 3–8 ms GPU und **Ruckler von 30–70 ms bei jedem Einsturz**. Das ist genau der Fall, den der Plan verhindert.

## 1 Vorbilder (Rangfolge Lord > Undead Legacy > 7 Days)

- **7 Days to Die (Vanilla, 1.x/2.x):** Blöcke brennen nicht. Feuer gibt es nur als Zustand an Figuren (Molotow, Brandmunition, Flammenfalle → „Brennen“ mit Schaden über Zeit) und als Feuerstellen (Lagerfeuer, Kamin, Fassofen). Gebäude „verbrennen“ nur optisch: verkohlte Texturen und Brandspuren in zerstörten POIs, das Brandgebiet-Biom.
- **0-SCore (sphereii, Grundlage vieler Großmods):** hat einen „Fire Manager“, der Blöcke anzündet, Feuer auf Nachbarn springen lässt, Blöcke nach dem Abbrennen in eine verbrannte Stufe umwandelt und Rauch nachlaufen lässt. Laut Änderungsliste war die Leistung das Hauptproblem; die Lösung war: **ein Block je Bild prüfen, Änderungen gesammelt senden, Rauch mit eigenem Takt, Feuerklang nur für nahe Spieler** ([Changelog](https://www.nexusmods.com/7daystodie/articles/984)).
- **Guppy's Fire Mod:** Spielertest: Holzhäuser in Vororten brennen gut, Städte (Beton/Metall) kaum; Metall brennt nicht; großer Brand kostet spürbar Leistung, läuft aber ([Steam-Thread](https://steamcommunity.com/app/251570/discussions/5/3451465085380458182)).
- **Undead Legacy:** Nach meinem Wissen keine Blockausbreitung, Feuer nur als Zustand und Stationen; Flammenfalle `ulmTrapFlamethrowerPowered` ist bei uns schon als Daten da (strom.json `brand_s`).
  **Nicht geprüft:** `I:\7 Days Mods` (UL-Config, `zz_UL_*`) ist für diesen Thread nicht freigegeben. Vor dem Bau liest der umsetzende Thread dort `blocks.xml`/`materials.xml`/`buffs.xml` (Brennen-Buff, Feuerschaden, ob UL 0-SCore-Feuer nutzt) und trägt die Werte hier nach.
- **Folge für uns:** Wir bauen das 0-SCore-Prinzip (Blockfeuer mit Ausbreitung und verbrannter Stufe), aber datengetrieben und mit festem Budget. Das Brennen-an-Figuren übernehmen wir aus 7 Days/UL (gibt es schon über `IDefenseSink.Burn`).

## 2 Vorhandenes im Spiel (geprüft im Code, main 8fb2b58)

| Was | Wo | Nutzen fürs Feuer |
|---|---|---|
| Kaminfeuer: 3 Flammenkarten + Draufsicht, 14 Funken, 64 Rauchpartikel, 2 Lichter ohne Schatten | `game/src/Vfx/VfxFire.cs`, `shaders/vfx_fire.gdshader` | Flammen-Shader und Rauch als Grundbaustein wiederverwenden |
| Feste Platzverwaltung ohne Speicherbelegung (`SlotRing`) | `game/src/Vfx/VfxBudget.cs` | Pools für Brandherde, Lichter, Klänge |
| Effektqualität in Stufen, Zeile „Feuer und Rauch niedrig/mittel/hoch – später“ | `docs/GRAFIKOPTIONEN.md` §4 | Einstellbarkeit ist schon vorgesehen |
| Blockschaden, Statik, Einsturz (`Supports`), Netz-Neubau im Hintergrund (`StartRebuild`, `Task.Run`) | `game/src/World/Structures.cs` | Feuerschaden geht über `Structure.Damage`, Einsturz kommt gratis |
| Brand an Figuren | `Power/Defense.cs` (`IDefenseSink.Burn`), `strom.json` Flammenfalle | Zündquelle und Zombie-Brennen |
| Biom Brandgebiet | `World/Biomes.cs` | Vorverbrannte POIs = Verkohlungs-Shader ohne Simulation |

## 3 Plan Feuersystem

### 3.1 Ausbreitung (Zellen-Logik, CPU)
- Jede brennbare Blockzelle hat einen Zustand: `kalt → glimmt → brennt → glüht nach → verkohlt/zerstört`, dazu Hitze (0–255) und Brennstoff (aus Material und Blockvolumen).
- **Materialwerte** in neuer Datendatei `game/data/feuer.json` (nichts fest im Code):
  Holz brennt gut, Stoff/Teppich/Polster/Heu sehr gut, Papier/Pappe sofort, Dachpappe/Schindeln gut, Kunststoff mittel (schwarzer Rauch), Ziegel/Beton/Stahlbeton/Blech/Stahl/Glas **nicht brennbar** (nehmen nur Hitze; Glas springt, Blech verzieht sich optisch).
  Je Material: Zündschwelle, Brenndauer, Schaden je Sekunde, Rauchfarbe, Übersprung-Chance.
- **Takt:** 4 Hz fest, zeitlich verteilt: höchstens N Zellen je Bild (Startwert 256), aktive Zellen in einer vorab angelegten Liste. **0 B Speicherbelegung je Bild.**
- **Übersprung:** auf die 26 Nachbarn, nach oben 3× wahrscheinlicher als zur Seite, nach unten selten (Funkenflug/herabfallende Glut). Wind (aus dem Wetter) verschiebt die Chance in Windrichtung. Möbel und Deko im Raum sind starke Brandlasten (Raum brennt durch → „Flashover“-Sprung auf alle brennbaren Zellen des Raums).
- **Nässe/Regen:** Regen senkt Hitze an Zellen mit Himmel darüber (Dach weg = Regen löscht), Nässe des Wetters erhöht die Zündschwelle. Innen brennt es bei Regen weiter, bis das Dach fällt.
- **Zündquellen:** Molotow, Brandmunition, Flammenfalle, Explosion, Fassofen/Kamin umgeworfen, Blitz (selten, nur draußen), brennender Zombie an Holz.
- **Gelände:** Gras/Büsche brennen als eigenes, gröberes Raster (2 m) erst in Stufe 2 des Plans; Bäume später.

### 3.2 Schaden, Verkohlen, Einsturz
- Brennende Zelle ruft `Structure.Damage(id, dps × dt)` im Feuertakt (gesammelt, nicht je Bild).
- **Verkohlen ist Shader, nicht Geometrie:** Blockmaterial bekommt einen Wert „Verkohlung 0–1“ je Block (Vertex-Farbe/Instanzwert), der Holz zu schwarzer, rissiger Kohle mit Glutadern macht. Kostet praktisch nichts.
- **Feuer zerstört anders als ein Treffer:** kein Krater-Bruch (`Fracture`, Ø 3 400 Dreiecke je Block, teuer im Netzaufbau), sondern **eigene Brandstufen**: Block schrumpft/bröckelt in 2 vorberechneten Brand-Varianten je Form (Lords Regel Halb-/Viertel-/Bruchblöcke passt dazu), zuletzt fällt er als Glut-Schutt.
- **Einsturz** über die vorhandene Statik (`Supports`): Fällt ein Träger, stürzt alles darüber ein. Fallende Teile: höchstens **24 Jolt-Trümmerkörper** gleichzeitig (schlafen nach 4 s, werden zu statischem Schutt), der Rest wird sofort zu Staubwolke + Schutthaufen-Blöcken. Einsturz erzeugt kurz eine große Funkenwolke (ein Ausstoß, kein Dauer-Emitter).
- Nicht brennbare Häuser (Ziegel/Beton) **brennen innen aus**: Möbel, Böden, Dachstuhl brennen; Wände bleiben mit Ruß-Decal stehen. Wie in echt und wie im Guppy-Test.

### 3.3 Optik Flammen
- **Ein Emitter je Brandherd, nicht je Block:** benachbarte brennende Zellen werden zu Brandherden zusammengefasst (Raster 4 × 4 × 4 m, Flood-Fill im Feuertakt). Ein Herd = 1 `GpuParticles3D` für Flammen (Flipbook-Karten, additiv/premultiplied, weiche Kanten) + 1 für Funken; Größe und Rate aus Zellenzahl.
- Flammen-Flipbooks: eigene Aufnahmen aus dem Effekseer-Editor oder EmberGen-Gratisversion als Werkzeug, gebacken in Texturatlas (kein Effekseer-Laufzeit-Plugin nötig). Alternativ der vorhandene Shader aus `VfxFire` (Rauschen) – zuerst vergleichen.
- Fenster mit Feuer dahinter: Flammen schlagen aus Fensterblöcken (Fenster sind eigene Blöcke, Lord 21:06) → eigener „Fensterzunge“-Emitter, sieht teuer aus, kostet wenig.
- Hitzeflimmern (Bildschirmverzerrung) nur ab Stufe Hoch, ein Quad je großem Herd.

### 3.4 Rauch
- Nah: Rauchpartikel mit Licht von unten (Feuerschein), dunkler bei Kunststoff/Dach. Fern: **eine** Rauchsäule je Brand als Partikelband bis 60–120 m Höhe, sichtbar bis 1–2 km (Spielwert: man sieht Brände in der Ferne, Kapitel 01d).
- Rauch füllt Räume: brennt es innen, bekommt der Raum ein `FogVolume` (Volumetric Fog, schon in der Endgrafik), Dichte steigt mit Brandzeit. Sicht und Lunge: Spieler im dichten Rauch bekommt Schaden/Husten (Game Designer entscheidet).

### 3.5 Licht
- **Höchstens 4 Feuerlichter je Brand, 8 weltweit** (Lichter werden zusammengefasst: ein Licht je großem Herd, Position = Hitzeschwerpunkt, Farbe/Stärke flackert per Shader-Rauschen, **Position bleibt fest**, damit Schatten nicht jedes Bild neu gerendert werden).
- **Schatten:** nur 1 Feuerlicht mit Schatten (Stufe Hoch), 2 auf Ultra, 0 auf Niedrig/Mittel. Schattenkarte mit reduzierter Auflösung.
- Glühende Glut = Emission im Verkohlungs-Shader, kein Licht.

### 3.6 Klang
- Feuerschleifen aus Pool (4 Stimmen), je nächstem Brandherd lauter/leiser; Knacken, Einsturz-Krachen, Glas springt als Einzelklänge. Wie 0-SCore: nur für nahe Spieler. Sound-Thread liefert Klänge (eigene, CC0).

### 3.7 Löschen
- Regen (siehe oben), Wassereimer/Feuerlöscher (Werkzeug, später), Sand/Erde auf Zelle, Brandstoff aufgebraucht. Feuerwehr-POI bekommt Löscher als Beute.

### 3.8 Speichern
- Gespeichert werden nur aktive Zellen (Zustand, Hitze, Rest-Brennstoff) und Verkohlung je Block (1 Byte). Laden = Brand läuft weiter. Optik wird aus dem Zustand neu aufgebaut.
- Alte Spielstände ohne Feuerdaten laden unverändert (Spielstand-Version +1). Weltgenerator unberührt → alte Seeds bleiben bit-gleich; vorverbrannte POIs im Brandgebiet nutzen nur den Verkohlungs-Shader.

### 3.9 Einstellbarkeit (Lord: alles einstellbar, Effekte einzeln in Stufen)
| Einstellung | Niedrig | Mittel | Hoch (Standard) | Ultra |
|---|---|---|---|---|
| Brandherde sichtbar (gesamt) | 8 | 16 | 32 | 64 |
| Flammenpartikel je Herd | 12 | 24 | 40 | 64 |
| Feuerlichter / davon mit Schatten | 2 / 0 | 4 / 0 | 8 / 1 | 12 / 2 |
| Rauch | nur Säule | + Raumrauch dünn | + FogVolume | + Licht im Rauch |
| Hitzeflimmern | aus | aus | an | an |
| Trümmerkörper (Jolt) | 8 | 16 | 24 | 48 |
| Feuer im Spiel (Ausbreitung) | aus / langsam / normal / stark – **Spieloption**, nicht Grafik |

### 3.10 Feste Grenzen (Budget-Schutz, gilt in jeder Stufe)
- Aktive Feuerzellen weltweit: **4 096**; darüber zünden neue Zellen nicht mehr (älteste Brände brennen aus).
- Zellen-Aktualisierungen je Bild: **256**. Feuertakt 4 Hz.
- Netz-Uploads durch Feuer: **höchstens 1 je Bild, ≤ 1,0 ms** (Regel „Gelände-Uploads“ aus LEISTUNG.md mitbenutzen), Neubau nur im Hintergrund (`StartRebuild`), nie `RebuildNow` im Spiel.
- Feuer-Budget: **0,3 ms CPU / 0,6 ms GPU auf Hoch**. Selbstregelung: Liegt die gemessene GPU-Zeit 3 Bilder über 6,9 ms, senkt der Feuer-LOD erst Flammenpartikel, dann Rauch, dann Lichtschatten, dann ferne Herde. Nie die Ausbreitung (Spiellogik bleibt gleich).
- Sichtweiten: Flammen 80 m, Funken 40 m, Lichter 60 m, Rauchsäule 1 500 m.

## 4 FPS-Schätzung: ein Haus mit 300–800 Blöcken brennt ab

Annahme: Holz-Wohnhaus 2 Geschosse, 500 Blöcke, davon ~300 brennbar (Böden, Dachstuhl, Möbel, Holzwände).
Höhepunkt des Brands: 80–150 Zellen brennen gleichzeitig, das ergibt 10–20 Brandherde. Spieler steht 15 m davor, 1440p, Grafik Hoch, Referenz-PC (i5-13600KF, RTX 4080).

| Posten | Faden | Ohne Gegenmaßnahmen | Mit Plan (Hoch) | Gegenmaßnahme |
|---|---|---:|---:|---|
| Flammen-/Funkenpartikel (Überzeichnung) | GPU | 1,5–4,0 ms | 0,3–0,7 ms | Emitter je Herd, weiche große Karten statt vieler kleiner, Partikelzahl je Stufe, Auflösung halb bei Rauch |
| Rauch nah + Raumrauch | GPU | 0,5–1,5 ms | 0,2–0,4 ms | halbe Auflösung, FogVolume statt Partikelwand, eine Säule je Brand |
| Feuerlichter (Forward+ Cluster) | GPU | 0,3–0,8 ms (je Block ein Licht) | 0,05–0,15 ms | ≤ 8 Lichter, zusammengefasst |
| Schatten der Feuerlichter | GPU | 2–6 ms (viele Punktlicht-Schatten, jedes Bild neu) | 0,2–0,4 ms | 1 Schattenlicht, feste Position, kleine Karte |
| Hitzeflimmern | GPU | 0,2 ms | 0,05–0,1 ms | nur große Herde, ab Hoch |
| Mehr Dreiecke durch Bruchnetze | GPU | 0,3–0,6 ms (Krater-Bruch je Block) | < 0,1 ms | Brandstufen statt `Fracture` |
| **GPU gesamt** | | **≈ 5–13 ms** | **≈ 0,8–1,5 ms** (Ziel 0,6 durch Selbstregelung) | |
| Zellen-Simulation | CPU | 0,1–0,5 ms (+ GC-Spitzen bei Listen) | 0,02–0,08 ms | feste Arrays, 4 Hz, 256 Zellen je Bild |
| Schaden/Statik-Prüfung | CPU | 0,2–1 ms | 0,05–0,1 ms | Schaden gesammelt im Feuertakt |
| Netz-Neubau nach Blockverlust | CPU | **30–70 ms Freeze je Einsturz** (wenn im Hauptfaden) | 0 ms im Hauptfaden | Hintergrund-Task wie `Structure.StartRebuild`; Gruppe bei großen Häusern in Teilnetze (z. B. je Geschoss) teilen, damit ein Neubau klein bleibt |
| Netz-Upload an die GPU | CPU | 2–8 ms je Upload | ≤ 1,0 ms, max. 1 je Bild | Upload-Begrenzung |
| Trümmerphysik (Jolt) | CPU | 2–6 ms bei 150 fallenden Blöcken | 0,3–0,6 ms nur während Einsturz | max. 24 Körper, Rest Staub + Schutt |
| Partikel-/Licht-Verwaltung, Zeichenaufrufe | CPU | 0,5–1,5 ms (hunderte Emitter) | 0,1–0,2 ms | ≤ 32 Herde × 2 Aufrufe |
| Wegsuche der Zombies nach Blockverlust | CPU | Spitzen | in KI-Budget | lokale Erneuerung gebündelt (Master 10e) |
| **CPU-Hauptfaden gesamt** | | **Ø 3–9 ms, Spitzen 30–70 ms** | **Ø 0,2–0,5 ms, Spitze ≤ 1,5 ms** | |

**Was das in FPS heißt (mit Plan):**
- **Heute** (GPU Stadt 3,6 ms, CPU-Hauptfaden ~2,5 ms): brennendes Haus nah ≈ +1,2 ms GPU → etwa 4,8 ms → **rund 200 FPS** statt rund 270; bleibt deutlich über 144.
- **Endgrafik + Hordennacht ≥ 100 Zombies** (GPU-Budget 6,94 ms bereits voll): ohne Abgabe ≈ 8,1 ms → **etwa 120–125 FPS** nah am Brand. Mit dem festen Feuer-Budget 0,6 ms und Selbstregelung bleibt es bei 144, dafür sieht das Feuer nah etwas sparsamer aus. Weg aus Lords Regel „ohne Qualitätsverlust“: die 0,6 ms müssen im OPTIK_BUDGET eingeplant werden (TA spart an Vegetation/Schatten, wie in LEISTUNG.md für die Hordennacht schon verlangt).
- **Mehrere Häuser gleichzeitig** (Straßenzug): durch die globale Grenze (32 Herde, 8 Lichter auf Hoch) wächst die Last kaum noch; ferne Brände kosten fast nur die Rauchsäule (≈ 0,05 ms je Brand).
- **Ruckler:** Ohne Hintergrund-Netzbau gäbe es bei jedem Einsturz 30–70 ms (Krater-Netze heute 18–68 ms im Hintergrund gemessen). Mit Plan: keine Pause über 13,99 ms (Prüfregel R).

## 5 Master-v19-Bezug
- **04b Licht** (Zeile 325): „Lampen, Feuer und Fahrzeugscheinwerfer erhalten plausible Reichweiten, Farbtemperaturen und Abschattung … Flimmern und schwebende Schatten vermeiden.“ → feste Lichtposition, nur Stärke flackert.
- **Rolle VFX** (Zeile 1285): „Feuer, Rauch … mit festen Obergrenzen und Vorschaubildern. Nimmt jede Änderung an Effekten zusammen mit Performance ab.“ → Abschnitt 3.10.
- **10e** (Zeile 703 ff.): „Schatten, Partikel, Reflexionen und volumetrischen Nebel nach gemessener GPU-Zeit skalieren“, „Uploads pro Bild begrenzen“, „bei veränderten Blöcken lokal erneuern“. → Selbstregelung, Upload-Grenze, Wegsuche lokal.
- **POI-Zustände** (Zeile 185): „Zerstört: … Trümmer und Brandspuren.“ → Verkohlungs-Shader auch für vorgebaute Zustände.
- **Dauerregel Leistung** (Nachtrag 10e/13d) und **J. Keine Nachladeruckler** (Kap. 10d/10e).
- **S5 Kamin 1×1-Feuerzelle** → der Kamin ist die erste kontrollierte Feuerzelle (Feuer-Block passt in den Brennraum).
- **Fehlt im Master:** Blockfeuer/Ausbreitung steht nirgends. Ober-QS trägt nach Lords Ja einen Nachtrag (Vorschlag: neues Kapitel 10h „Feuer und Abbrennen“) ein.

## 6 Bau-Reihenfolge (wenn Lord es freigibt)
1. **F1 Daten + Simulation ohne Optik:** `feuer.json`, `FireSim` (feste Arrays, 4 Hz), Anschluss an `Structure.Damage`, Speichern. Tests: Ausbreitung Holz/Ziegel, Regen löscht, 0 B je Bild, bit-gleiche Seeds, Spielstand alt lädt.
2. **F2 Verkohlungs-Shader + Brandstufen-Netze** (TA + Block-Bauer: 2 Brandvarianten je Holzform).
3. **F3 Optik:** Brandherde, Flammen, Rauch, Lichter, Klänge, Stufen im Menü.
4. **F4 Einsturz-Optik:** Trümmerkörper-Grenze, Staub, Funkenwolke.
5. **F5 Messung am PC** (Abschnitt 8), danach Budget fest in LEISTUNG.md/OPTIK_BUDGET.md.
6. Später: Gras/Wald-Brand, Löschwerkzeuge, Rauch-Schaden.
Zuständig: Spiel-Thread (Simulation), VFX (Optik), TA (Shader, Budget), Block-Bauer (Brandvarianten), Sound, Game Designer (Werte), Leistungsprüfer (Messung). Läuft erst nach dem Blockbau (PC-Vorrang).

## 7 Risiken
- Partikel-Überzeichnung, wenn der Spieler **im** brennenden Haus steht (bis +2 ms GPU). Gegenmittel: Partikelgröße/-zahl nah an der Kamera abregeln, Rauch innen vor allem als FogVolume.
- Große Häuser in einer einzigen Netzgruppe: jeder Blockverlust baut das ganze Netz neu (Hintergrund, aber Upload groß). Gegenmittel: Teilnetze je Geschoss/Bereich.
- Kettenbrand über ganze Dörfer: globale Zellgrenze und „Feuer im Spiel“-Option.
- Multiplayer (Koop später): Zustände gesammelt senden wie bei 0-SCore.

## 8 Nötige Messung (Leistungsprüfer, PC; erst nach F3, keine PC-Läufe vor Ende des Blockbaus)
- Neue Messszene `--messlauf brand` (Seed LORD-16, festes Holzhaus ~500 Blöcke, Zündung bei t = 10 s, Kamera 15 m und einmal im Haus, 600 s).
- Zweiter Lauf `--messlauf blutmond --zombies 120` mit gleichzeitigem Brand.
- Ausgabe: Spalten `feuer_cpu`, `feuer_gpu` (Zeitstempel), Zellen aktiv, Herde, Lichter, Trümmerkörper, Uploads je Bild, `alloc_kb`.
- Abnahme: GPU-Anteil Feuer ≤ 0,6 ms Ø auf Hoch, CPU ≤ 0,3 ms Ø, kein Bild über 13,99 ms, 0 B je Bild, p99 ≤ 6,99 ms.
- Vorher/Nachher-Bilder und 7-Days-Vergleich (Brandspuren-POI) wie bei jeder Optik-Abgabe.
