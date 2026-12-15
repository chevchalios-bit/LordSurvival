# QS_CHECK – Endgrafik Stufe 5 Wald: Scan-Birken, Impostor, Unterholz (TA)

Branch `claude/endgrafik-wald` (von main 4b41b04). Bilder: Projektdateien `lordsurvival/bilder/TA-endgrafik/stufe5/`
(`birke1_nah.png` Einzelbäume + Figur 1,80 m, `wald1_rand.png` Waldrand ohne Unterholz, `wald2_rand.png` mit Jungbirken).
Vorschau (lavapipe), noch kein Release-Bild vom PC.

## Liste Z – Master v19
| Funktion | Kapitel | Zitat |
|---|---|---|
| Laubbäume als Scan-Birken, 8 Formen, Farbvarianz je Baum | 04a Realistische Bildgestaltung | „Vegetation variiert in Größe, Farbe und Ausrichtung.“ |
| Unterholz (Jungbirken) | Lord-Regeln (Kap. Nachträge, Z. 1830) | „Welt stark überwuchert, viel Streugut.“ |
| Fernstufe Impostor, Sichtweiten je Abschnitt | 13d Leistung / docs/LEISTUNG.md | 144 FPS, Vegetation 1,2 ms im OPTIK_BUDGET |
| Nur Gratis-Asset | Grundregeln | FC_BirchTreeSample über Fab (Lords Konto), docs/LIZENZEN.md ergänzt (🟡 nur privat) |

## A – Ablauf / Aufbau
- `tools/baeume/birken_umwandeln.py`: Fab-glb neu verpackt (Rinde/Laub, COLOR.a = Kronenabstand). Eingebettete Bilder der Fab-glb sind kaputte Ausschnitte → Texturen aus den Original-Atlanten, UE-Normalen grün gespiegelt. .webp.import: VRAM (BC7/BC5), Mips.
- `shaders/baum_scan.gdshader` (Wind, Durchlicht, Alpha-Schnitt), `shaders/baum_impostor.gdshader` (dreht zur Kamera, 8 Ansichten, Überblendung, Albedo + Baumraum-Normale).
- Backen: Szene `assets/materials/baum_backen.tscn` → `tools/baeume/impostor_atlas.py` (Atlas 1024×1536, 1 MB).
- `TreeModels.BirkenHalter`: je 64-m-Abschnitt Halter in der Mitte; nah je Form 1 Mehrfachinstanz bis `TerrainManager.BirkeNahM` = 140 m (Schatten an), 1 Impostor-Instanz ab 140 m (ohne Schatten), Jungbirken bis 70 m (ohne Schatten). Ferne Abschnitte nur Impostor.
- Schalter `LS_AUS=birken` = alte Laubbäume (Vorher-Bild). Nadelbäume unverändert.

## G – Gegenprobe
- Test `BaumScanTest` 3/3 (Modelle, Impostor-Atlas, Abschnittshalter inkl. Unterholz nur nah). Volle Suite: macht Code-QS.
- 0 SHADER ERROR in allen Vorschauläufen.

## M – Maßstab
Spielmaß 0,7 × Instanzmaß 0,75–1,35: große Birken 10–28 m, Jungbirken 1,6–9 m. Figur 1,80 m in `birke1_nah.png`.

## P – Leistung (vorher/nachher) – OFFEN, nur PC
Schätzung, ungemessen: Birke 2.900–11.000 Dreiecke (Ø ~6.500), dichter Wald ~60 Bäume je Abschnitt → nah bis ~0,4 Mio. Dreiecke je Abschnitt plus Schatten. Godot-LOD (generate_lods) wirkt je Abschnitt-Instanz. Zeichenaufrufe je nahem Abschnitt ≤ 8 + 3 + 1 (+ Schatten). Impostor 2 Dreiecke/Baum.
Risiko: Vegetation über 1,2 ms im Waldstück. Stellschrauben ohne Optikverlust zuerst: `BirkeNahM` 140 → 100 m, Schatten der vollen Birken nur bis 80 m. Messung: Tageslauf Stadt + Waldstrecke, A/B mit `LS_AUS=birken`.

## V – Verbleibend
Waldboden (Laub, Farn), Scan-Fichte, Rotbuche (Megascans USD), Übergangsblende statt hartem Wechsel bei 140 m (im Bild kein Sprung sichtbar), Menüstufe für Baumdetail.

## Runde 2 (Bild-QS R1: 3 × P1)
Bilder `lordsurvival/bilder/TA-endgrafik/stufe5/r2/`.
1. **Maßstab** (`r2mass_mass.png`: birke_01 + birke_06 + Jungbirke + Figur 1,80 m in gleicher Tiefe, 34 m Abstand). Maße im Spiel (Modell × 0,7 × Instanz 0,75–1,35, Höhe × 0,9–1,15):

| Form | Modell m | Spiel Mittel m | Spanne m | Krone ⌀ m |
|---|---|---|---|---|
| birke_01 | 19,8 | 13,8 | 10,4–21,5 | 9,0 |
| birke_02 | 15,5 | 10,9 | 8,2–16,9 | 8,6 |
| birke_03 | 23,4 | 16,4 | 12,3–25,4 | 8,9 |
| birke_04 | 29,2 | 20,4 | 15,3–31,7 | 9,9 |
| birke_05 | 25,3 | 17,7 | 13,3–27,5 | 8,2 |
| birke_06 | 31,0 | 21,7 | 16,3–33,7 | 8,1 |
| birke_07 | 27,9 | 19,6 | 14,7–30,4 | 7,6 |
| birke_08 | 18,8 | 13,1 | 9,9–20,4 | 5,3 |
| Jungbirke 01/02/03 | 2,3/3,1/7,5 | 1,6/2,2/5,2 (× 0,7–1,25) | 1,1–6,5 | 1,0–3,3 |
Runde-1-Angabe „10–28 m“ war falsch (richtig 8,2–33,7 m); die R1-Bäume in `birke1_nah` standen 6–22 m hinter der Figur.
2. **Pflichtbilder:** Vorher `r2vor_rand/fern` (LS_AUS=birken, gleiche Kamera), Nachher `r2nach2_rand/fern`, Tafel `tafel_vorher_nachher.jpg`; Bildfolge 130 m/160 m (`r2folge_d130` = R1-Stand, `r2folgeD_d130/d160` = R2). Die Folge deckte zwei Fehler auf, beide behoben: Blätter verschwanden in kleinen Mips (Alpha je Mip-Stufe +25 %, `textureQueryLod`) und dunkle Kronen durch dunklen Atlashintergrund (Leerflächen = mittlere Blattfarbe). Rest-Helligkeitsunterschied voll/Impostor bei 130 m: Grünkanal 120 zu 137 (vorher 123 zu 144) → Impostor 0,9 × Albedo, AO 0,7. Ein Restsprung bleibt (P2, Überblendung nächste Runde).
3. **Vielfalt:** Vorschauwald jetzt wie `PlaceTrees`: Zufallsstreuung statt Reihen, 45 % Fichten (unter 95 m Höhe). Farbstreuung je Baum: Helligkeit 0,85–1,15, Rot +0–24 % (sattgrün bis gelbgrün), Blau 0,85–1,0; Rinde nur 35 % davon. Größe siehe Tabelle. Weitere Laubart (Rotbuche/Ahorn) = nächste Runde.

## Schrift/Logos
Keine Schrift, keine Logos in Texturen oder Bildern (Atlanten gesichtet).

## Neuer Befund (P2, für Folgerunde)
Die alten Fichten wirken neben den Scan-Birken comichaft (`tafel_vorher_nachher.jpg`) → Scan-Fichte nötig.

## Runde 3 (Code-QS R1: 2 × P1, P2 Überblendung)
1. **Vorwärmen (Regel R):** `TerrainManager.Init` (Weltstart im Ladebild) ruft `TreeModels.Vorwaermen()`: alle 11 Birken, Texturen und den Impostor. Zusätzlich legt `Main.PreloadAround` mit `TreeModels.PipelineProbe` je Form ein Exemplar vor die Kamera, in denselben 3 Bildern wie das Effekt-Vorwärmen, damit die Pipelines entstehen. Log im Ladebild: „Bäume N ms“. Test „R3: TerrainManager.Init wärmt …“: Kalt zählt ein Abschnitt 10 Ladungen, nach Init 0 (Vorwärmen 37 ms in der Cloud). **Gegenprobe:** Ohne den Aufruf in Init wird der Test rot („nach Init 11“).
2. **Verdrahtung LS_AUS=birken:** Apply ruft `TerrainManager.MakeLaub` auf. Test „R3: Abschnitt-Laubbäume …“: Mit Birken entstehen 6 Birken-Instanzen. Mit `EnvController.SetzeAusFuerTest("birken")` entstehen 3 alte Instanzen und 0 Birken.
3. **Überblendung:** Volle Birken mit `VisibilityRangeEndMargin` 12 m, Impostor mit `BeginMargin` 12 m, beide mit `FadeMode Self`. Test „R3: Überblendung …“. Bilder in `stufe5/r3/` (R2 130 m ohne Überblendung, R3 130 m und 140 m mit Überblendung).
Test BaumScanTest 6/6.

## Nachzug Abendhimmel (15.12., Lord „Ja und so weiter machen“, offener Punkt aus Stufe 2/3)
Master v19 Zeile 1736 (Nachtrag M): „Abendlicht warm/kühle Schatten, Wolkenhimmel, gedeckte Palette“; Z3 „Himmel unten orange, oben grau“. 04a Zeile 295: „Keine … Bonbonfarben“.
- **A Befund:** Abendhimmel (Spielbild „abend“ 18:54, Sonnenhöhe sin 0,23) oben mauve/rosa. Ursache: Tagesblau-Zenit (0,20/0,36/0,62) + rotstichiger Abendhof (sun_tint × 1/0,64/0,34) mischen zu Purpur; Horizontorange griff erst unter 20° Sonnenhöhe (bei 18:54 nur 0,39).
- **Änderung:** `Endgrafik.AbendZenit` (Zenit ab etwa 27° Sonnenhöhe zu warmem Grau 0,44/0,43/0,41), `Endgrafik.AbendHorizont` (Horizontorange ab 27°, rundum höchstens 0,55), Himmelsshader: Abendhof golden (1/0,74/0,42), Horizontband sonnenwärts kräftiger (Gegenseite grauer). Nur mit Farbabstimmung = 1; Stufe 0 = alter Himmel unverändert. Mittags (sin > 0,45) unverändert.
- **G Test:** „Endgrafik: Abendhimmel oben grau statt mauve (Z3), Gegenprobe alter Zenit mauve“: bildet den Himmelsverlauf nach (Höhe 0,05–1, Sonnenwinkel −1…1), zählt Purpurstich-Punkte (Rot und Blau > Grün + 0,02): neu 0, alt 21 (Gegenprobe rot), Horizont-Orange 18:54 0,50 (alt 0,39), mittags unverändert. EndgrafikTest 6/6.
- **V Bilder:** bilder/TA-endgrafik/abendhimmel/tafel_abendhimmel.jpg (Vorher/Nachher, zur Sonne + Gegenseite, Vorschau lavapipe, gleiche Kamera/Zeit). PC-Bild „abend“ im Tageslauf (angemeldet).
- **P Leistung:** 2 Farbmischungen je 0,5 s auf der CPU, im Shader 1 pow mehr im Horizontband (Himmel, Radiance-Map schrittweise) → unter Messgrenze; PC-Beleg mit Tageslauf.

### Nachlieferung Bild-QS (15.12.)
- **Mittag vorher/nachher, gleiche Kamera (12:00, zur Sonne + Gegenseite):** bilder/TA-endgrafik/abendhimmel/mittag_vorher_nachher_diff.jpg (Differenz ×16), Einzelbilder mittag_alt_*/mittag_neu_*. Vorher = Stand 1f17aa3 (Endgrafik.cs, EnvController.cs, sky.gdshader, EndgrafikTest.cs zurückgesetzt, neu gebaut). Klarer Himmel ohne Wolken: Differenz 0 (schwarz im Diff-Bild). Abweichungen nur an Wolkenrändern und Gras: Wolken und Wind laufen mit TIME, zwei Vorschauläufe sind nicht bildgleich (mittlere Abweichung ganzes Bild 1,6 / 2,7 Tonstufen, wolkenfreie Fläche mit bewegten Schleierrändern 0,6 / 1,8). Mittags greift keiner der Abendterme (Gewicht 0 ab Sonnenhöhe sin 0,45, Test „mittags unverändert“). Einzige Mittagswirkung: Silberschein der Schleierwolken nahe der Sonne etwas goldener (warm 1/0,74/0,42), sehr klein.
- **Wald-Bildfolge, gleiche Kamera (FOV 22, Blick auf Waldfeld Mitte 140 m, Kamera 110/120/128/140/152 m):** bilder/TA-endgrafik/stufe5/r3/folge_110_120_128_140_152.jpg, Einzelbilder r3/folge/. Kein Loch und kein Ausdünnen in der Überblendung (110–128 m gleich, 140 m beide Stufen, 152 m Impostor). Rest-Helligkeitssprung voll → Impostor gemessen (Laubpixel G): 128 m 103,5 → 152 m 117,9 (+14 %), davon etwa 5 % Nebelstrecke. Impostor-Albedo 0,9 → 0,79 und Glanz 0,3 → 0,2 (wie volles Laub): 152 m 114,6. Weitere Absenkung (0,72 + AO 0,55) brachte nur −1 % → verworfen; der Rest kommt aus fehlender Selbstverschattung des Impostors (P2 bleibt: Impostor mit eingebackener Schattierung oder Normale mit mehr Tiefe).

## Fix Himmel-Facetten (15.12., Lords Fund auf Tageslauf-Bildern Discord 515–518)
Master v19 04a Zeile 295 („Keine Comic-Konturen …“), Nachtrag M Z3 (Wolkenhimmel).
- **A Befund:** Schleierwolken mit geraden, scharfen Facettenkanten und sternförmigen Kreuzungen (PC 1440p, main seit Licht-Merge). Zoom: bilder/TA-endgrafik/himmel_facetten/pc_515_facetten_zoom.jpg.
- **Ursache:** Gitter-Hash im Himmelsshader `fract(p * vec2(123.34, 456.21))…`: für ganzzahlige Gitterpunkte ist fract(i · 123,34) = i · 0,34 mod 1, also linear im Gitter mit Sprüngen an festen Geraden. Das Wertrauschen erbt diese Geraden; die gestreckten, je Oktave gedrehten Schleier-Koordinaten machen daraus Kanten in mehreren Richtungen, die sich kreuzen.
- **Änderung:** Ganzzahl-Hash (PCG-artig, uvec2) für alle Rauschwerte im Himmel (Haufenwolken, Schleier, Sterne). Muster ändern sich dadurch (andere Zufallswerte), Dichte/Statistik gleich.
- **G Test:** „Endgrafik: Himmels-Hash ganzzahlig …“ (Wächter gegen Rückfall). EndgrafikTest 7/7.
- **V:** Vorschau vorher/nachher bilder/TA-endgrafik/himmel_facetten/vorschau_vorher_nachher.jpg (in der lavapipe-Vorschau war der Fehler schwach sichtbar). Beleg am PC im nächsten Tageslauf (Bilder dorf/stadt).
- **P:** 2 × 4 Ganzzahl-Multiplikationen statt 3 Gleitkomma-Operationen je Hash; Himmel, unter Messgrenze.
