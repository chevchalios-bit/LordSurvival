# QS_CHECK Endgrafik Stufe 5b: Fichten aus Scan-Zweigen (TA, 17.12.2026)

Branch `claude/endgrafik-fichte`, Basis main 908e02d. Ersetzt die alten comichaften Fichten (TreeModels.Pine) im Wald durch drei
Fichtenformen aus echten Megascans-Zweigscans. Lord 17.12.: „schau doch du auf fab“ → „mach DU es so“.

## Z Master-Abgleich
| Funktion | Kapitel | Zitat / Regel |
|---|---|---|
| Realistische Nadelbäume statt Comic-Fichten | 04a Optik-Ziele R1–R8 | „wie 7 Days, nur realistischer“ (CLAUDE.md Optik), Ober-QS P2 15.12. „Fichten comichaft“ |
| Nah voll, ab BirkeNahM Impostor ohne Schatten, im Ladebild vorgewärmt | 13 GPU / Regel R | wie Birken Stufe 5 (ScanHalter, Vorwärmen in TerrainManager.Init) |
| Nur Gratis-Assets | Grundregel | Megascans Norway Spruce (Fab, kostenlos, Standardlizenz), Rinde Poly Haven knotted_pine_bark CC0; docs/LIZENZEN.md Zeile „baeume/nadel“ |
| Vorher-Schalter | Arbeitsweise TA | `LS_AUS=nadel` = alte Fichten |

## Quellenprüfung (Lord-Regel 15.12. 18:16)
Geprüft (17.12., Asset-Thread + selbst): PC-Ordner (nur Poly Haven fir/pine: Blob-Karten 3/10, Setzlinge kahl), Sketchfab-Fichten (4/10, verworfen 15.12.),
LOLIPOP-Tannen (6,5–7 laut Lord), Fab: „Megaplants Norway Spruce“ (nur Unreal 5.8, prozedural), „Spruce Forest“ (für Lords Region gesperrt),
**„Norway Spruce“ Megascans ×3 (Zweigatlanten mit Opacity/Normal/Rauheit, kostenlos) → genommen.** Es gibt keine fertige Fichte in Scan-Qualität;
deshalb Eigenbau nur von Baumgerüst und Kartenlage, alle Nadeln/Zweige sind echte Scans.

## Änderung
- `tools/baeume/fichte_scan.py`: `atlas` (4 Zellen je 1 m: Zweigfächer, Hängetriebe „Kammfichte“, Fächer oben, 6 Einzelzweige; Scan-Triebe in echter
  Größe gelegt, Normalen mitgedreht, weiche Lagenschatten), `rinde` (Poly Haven), `bauen` (Stamm mit Wurzelanlauf, Quirle 5–8 Äste + Zwischenäste,
  geknickte Fächerkarten, Hängetriebkarten, gebackene Kronen-Verschattung in COLOR, Reichweite für Wind in COLOR.a, Tangenten aus uv).
- Assets `game/assets/baeume/nadel/`: fichte_01 (mittel, 24 m), fichte_02 (schmal, 21 m), fichte_03 (breit, 26 m), im Spiel × 0,7; Texturen 4k Laub, 2k Rinde, mit .import.
- `TreeModels`: NadelNamen = fichte_01–03, NadelMat, ScanHalter für Nadelbäume (ohne Jungbirken), Vorwärmen; Impostor-Atlas neu gebacken (Zeilen 8–10, masse[16]).
- `TerrainManager.MakeNadel` / `NadelAktiv` (LS_AUS=nadel), SpielVorschau --wald nutzt sie.
- **Fehlerfund nebenbei:** Stamm der Scan-Bäume war teils durchsichtig (Horizont sichtbar), weil baum_scan.gdshader im Laub-Zweig ALPHA/Kante schreibt und
  damit auch die Rinde auf Alpha-Kante lief. Neu `shaders/baum_rinde.gdshader` ohne ALPHA, gilt auch für die **Birken**.

## G Tests
BaumScanTest 8/8 (39/39 im Lauf): „fichte_01 19494/24.1 m/Z8, fichte_02 14256/21.1 m/Z9, fichte_03 24246/26.1 m/Z10“; Verdrahtung „an: 3 Fichten-Instanzen,
0 Jungbirken, Impostor True; LS_AUS=nadel: 3 alte, 0 Fichten“. Gegenprobe Rinde wieder auf baum_scan → Test ROT („Material False“). Volle Suite bitte Code-QS.

## M
Höhe im Spiel 14,7–18,2 m (× Instanzmaß 0,75–1,35 wie bisher), Kronenansatz 16–42 % je Form, Zweigatlas 1 m = 2048 px (Nadeln in Scan-Größe).

## Spielnachweis (Prüfliste W)
Offen: Release-Spielbild am PC im Nachtlauf (LS_BILD =wald + wald_innen_morgen, an/aus mit LS_AUS=nadel). Ohne dieses Bild keine Endfreigabe.

## A/V Bilder
Tafel `bilder/TA-endgrafik/stufe5c_fichte/fichte_r1_tafel.jpg` (Vorher PC-Spielbild 15.12., Nachher Cloud-Vorschau 30 m und 8–15 m, Atlas 1:1).
Selbstnote streng: mittel/fern 7,5 (echte Fichtensilhouette, Etagen, Hängeäste), nah 6,5 (Zweigfächer wirken von unten noch als flache Scheiben).
Nächste Runde für 9: mehr kleinere Karten nah, Lichtdurchlass zwischen Etagen, Wipfel dichter, Totäste im unteren Stamm; Waldbild am PC.

## P (Schätzung, Beleg PC)
Vorher alte Fichte wenige hundert Dreiecke; jetzt 14–24 Tsd. je Baum bis BirkeNahM (140 m), dahinter Impostor (2 Dreiecke). Im Nadelwald nah ≈ 40–80 Fichten
→ 0,6–1,5 Mio. Dreiecke mit Schatten. Erwartung +0,2–0,5 ms GPU im dichten Fichtenwald → muss am PC gemessen werden (Wald 120 s je 2× main gegen Branch,
dazu LS_AUS=nadel). Falls über Budget: Fichten-NahM auf 80 m senken (Impostor wirkt wie im Atlas oben) oder zweite Kartenstufe.

## Runde 2 (17.12. mittags)
- PC-Lauf b4d2713 (Leistungsprüfer): GPU Ø +0,04 ms (Streuung 0,05–0,12) → P frei; VRAM +178 MB (1994 → 2173). Gegenprobe LS_AUS=nadel greift
  (Bilder `bilder/TA-endgrafik/stufe5c_fichte/pc/wald_aus_an.jpg`). Ruckler nur im ersten Lauf nach frischem Import (main ebenso 20,8/25,6 ms).
- Neu: Seitentriebe als eigene Scan-Zweigkarten (3–5 je Ast, gekippt) gegen die flache Fächerscheibe; Zweige heller (laub_ton 1,02/1,1/1,04);
  Laub-Normale und smra 2k statt 4k (≈ −30 MB VRAM). Gesamt 14,5–25,9 Tsd. Dreiecke (Test ≤ 26.000 grün; R2-Kopf 852108e war mit 28,7 Tsd. kurz rot, hier behoben). Impostor neu gebacken.
- Selbstnote streng: mittel/fern 8, nah 7. Noch nicht 9 → keine Endfreigabe beantragt.

## Runde 3 (Ober-QS 17.12. 10:35: P1 Regel R Ruckler beim ersten Sehen, VRAM +178 MB)
- **Ruckler (Shader):** Die Pipeline-Probe im Ladebild war nur je Form eine MeshInstance3D ohne Überblendung. Im Spiel stehen die Bäume als
  MultiMesh mit Farbe, Schatten und Überblendung (Self) – andere Pipeline-Varianten, die erst beim ersten Sehen gebaut wurden.
  Neu: `TreeModels.PipelineProbe` je Form (Birken, Jungbirken, Fichten) MultiMesh ohne Blende + zwei im Blendband (Ende 2/4 m, Rand 2 m, Probe 3 m vor der Kamera),
  Impostor genauso. Deckt auch `baum_rinde` ab (Rinde jeder Form).
- **Beleg Cloud (Vulkan, `--pipeprobe` in SpielVorschau):** Probe +40 Pipelines, danach Wald (Birken + Fichten, voll, Blendband, Impostor) **+0**.
  Gegenprobe `LS_AUS=baumprobe` (keine Probe): Wald danach **+29**. Zähler = Mesh + Surface + Draw + Specialization.
- **VRAM:** Fichten-Laub-Albedo 4k → 2k (1024 px/m), Laub-Normale/smra und Rinden-Normale/smra 2k → 1k (wie Birken). Bei LS_AUS=nadel werden die
  Fichten jetzt gar nicht vorgeladen (vorher immer → Gegenprobe am PC war nicht fair). Cloud-Messung Godot-Monitor: Fichten an 276 MB Texturen / 34 MB Puffer,
  aus 260 / 31 → **Fichten kosten +16 MB Texturen, +3 MB Puffer** (rechnerisch vorher ~84 MB nur Fichtentexturen). Die übrigen ~90 MB der PC-Zahl sind damit nicht erklärt → am PC neu messen.
- **gc0 18,7 ms (Lauf 2):** nicht in der Cloud nachstellbar; Verdacht Bau der Abschnitts-Halter. Im PC-Lauf mit Logzeile prüfen.
- Tests: BaumScanTest 41/41 neu „Pipeline-Probe wie im Spiel …“ und „Fichten-VRAM …“. fichte_scan.py schreibt die neuen Größen.
- Tafel Fichtenrinde: `bilder/TA-endgrafik/stufe5c_fichte/fichte_rinde_tafel.jpg`.
- Spielnachweis/Liste P offen: PC-Lauf neuer Kopf (erster Lauf nach Import, Wald, Bilder >13,99 ms mit Ursache, VRAM an/aus).
- Selbstnote unverändert: mittel 8, nah 7 → noch nicht zur Endfreigabe, Optik-Runde folgt.

## Runde 4 (Bild-QS 17.12.: Fichtenrinde GESPERRT 8/10; Lord 12:05: Impostor „wie GTA VI“)
- **Quellenprüfung Rinde:** Poly Haven Rinden gesichtet (bark_brown_01/02, pine_bark, tree_bark_03, metasequoia, japanese_cedar). Keine echte Fichtenrinde
  gratis verfügbar; `pine_bark` (CC0, 2 × 2 m) hat als einzige Schuppenplatten mit tiefen Rissen → entsättigt (0,3) ins Grau-Rotbraune, Median sRGB 94/85/78.
  Risse aus der Höhenkarte zusätzlich in AO, Normalstärke 1,3. Fab-Natur-Downloads auf Lords PC werden ab 00:30 nach Fichtenrinde durchgesehen.
- **Wurzelanlauf:** Stamm 16 Seiten, dichte Ringe in den unteren 1,2 m, Fuß 2,1 × Stammradius, 5–6 schmale Wurzelrippen (Amplitude 0,9, abklingend 0,55 m),
  Fuß 0,25 m im Boden, Normalen aus der Fläche. Rinde 2 m je Kachel (echtes Maß). +512 Dreiecke je Baum → Testgrenze 27.000 (fichte_03 26.362).
- **Impostor-Höhenringe:** BaumImpostorBacken backt 8 Ansichten × 3 Ringe (0°, 25°, 50° von oben), Rahmen 1,2. baum_impostor.gdshader wählt Ring nach
  Kamerahöhe, blendet 2 Ansichten × 2 Ringe (4 Abfragen statt 2) und kippt das Rechteck zur Kamera. `LS_AUS=impostorringe` = alter Stand.
  Atlas 1024 × 6336 statt 1024 × 2112 → rechnerisch +11 MB VRAM (BC7 + Mips, Albedo + Normale). GPU: 2 Abfragen mehr je Impostor-Pixel, am PC messen.
- Tests: BaumScanTest 42/42, neu „Impostor mit 3 Höhenringen …“.
- Bilder: `stufe5c_fichte/fichte_rinde_r4_tafel.jpg` (0,8 m Streiflicht + Wurzelanlauf), `stufe5c_fichte/impostor_ringe_huegel.jpg` (Hügel vorher/nachher, Cloud).
- Selbstnote: Rinde nah 8,5 (Relief und Anlauf da, Farbe im Morgenlicht noch etwas rötlich), Impostor vom Hügel 7,5 → 8 (Kronen voller, Fichten fern leicht weicher wegen Rahmen 1,2).

## Runde 5 (Bild-QS 17.12.: Rinde lachsrosa R/B 1,54 P1, Relief oben fehlt; Impostor-Folge fehlt)
- **Fotoreferenz:** Wikimedia Commons „Norway Spruce bark detail“ (MONGO, gemeinfrei), projektintern `referenz_intern/fichtenrinde_foto_commons_PD_MONGO.png`: grau, Median 152/151/151, R/B 1,0.
- **Rinde:** pine_bark auf 0,25 entsättigt, heller (×1,5 linear) → Albedo-Median 110/102/99, R/B 1,11.
  Spielbild 12 Uhr Stamm R/B 0,90 (Himmelslicht im Schatten), 7:24 Uhr 1,40: das Morgenlicht selbst ist orange, gleiche Rinde. Mittags erfüllt, morgens nicht.
  Muster bleibt gröber als das Foto (Kiefernplatten statt kleiner Fichtenschuppen) → echte Fichtenrinde aus den Fab-Downloads am PC ab 00:30.
- **Relief oben:** Blick nach oben zeigt Platten bis in die Krone (Tafel Bild 4).
- **Impostor-Folge 120/140/160 m × 0/25/50°** (`stufe5c_fichte/impostor_folge_r5.jpg`): kein Sprung in Form und Größe. Befund 1: der Fichten-Impostor war ~18 % heller und gelber
  → Farbangleich je Baumart im Atlas (impostor_atlas.py TON fichte 0,80/0,84/0,96 linear), danach nah beieinander.
  Befund 2: Impostoren warfen keinen Schatten. Bei Schattenweite 160 m (hoch) / 220 m (max) verschwand der Baumschatten am Wechsel → Impostoren werfen jetzt Schatten
  (Schattenpass dreht das Rechteck zur Sonne). `LS_AUS=impostorschatten` = ohne. Belegt mit `--schatten 220`: Impostor bei 160 m mit Schatten.
  Neue Kosten: Impostor-Quads im Schattenpass bis 160/220 m → in die Liste-P-Anmeldung beim Leistungsprüfer aufgenommen.
- Tests BaumScanTest 42/42; der Halter-Test erwartet jetzt Impostor mit Schatten.
- Selbstnote: Rinde 8 (Farbe mittags gut, Schuppen zu grob), Impostor-Übergang 8,5.

## Runde 6 (Bild-QS R5: Rinde gesperrt – mittags bläulich/halb so hell, Platten 3–5× zu grob, kein Flechtenweiß; Impostor 120→140 m +13–26 % heller)
- **Quellenprüfung Rinde:** Poly Haven (keine Fichtenrinde, Kiefer zu grob, R4/R5), Megascans/Fab-Fichte nur Zweigatlas ohne Rinde, BlenderKit/Sketchfab nach Namen ohne Fichte.
  Gewählt: das Referenzfoto selbst, Wikimedia Commons „Norway Spruce bark detail.jpg“ (MONGO, gemeinfrei), über den Asset-Thread geladen. Eigenbau nur der Aufbereitung.
- **Rinde aus Foto** (`fichte_scan.py rinde_foto`): Quadrat aus der Mitte, Licht entfernt (durch weichgezeichnete Helligkeit n/8 geteilt), kachelbar (Mischung mit verschobener Kopie an den Rändern),
  Albedo 2k, Median sRGB 159/153/148 (Foto 152/151/151; +3 R/−4 B gegen das Himmelsblau im Spiel). Normale (OpenGL) und AO aus der Helligkeit (Hochpass n/32), 1k. Spec 0,5 → 0,3, Rauheit 0,9.
  Maßstab: 3 Kacheln um den Stamm, 0,55 m je Kachel in der Höhe (Schuppen 1–3 cm wie im Foto). Flechtenweiß, Rotbraun unter abgeplatzten Schuppen kommen jetzt aus dem Foto.
- **Spielbild 12 Uhr Stamm (0,75 m):** Median 111/117/123 (R5: 72/74/81) → Helligkeit +55 %. B>R bleibt etwas: senkrechte Fläche mittags nur Himmelslicht.
- **Impostor-Ton:** TON fichte 0,44/0,46/0,78 linear (R5 0,80/0,84/0,96 wirkte kaum). Folge 120/140/160 m bei 25°: 65/71/57 → 63/67/59 → 65/69/61, kein Helligkeitssprung mehr.
  Tafel `stufe5c_fichte/impostor_ton_r6.jpg` (mit Schattenweite 220 m, Impostor wirft Schatten).
- Tafel Rinde: `stufe5c_fichte/fichte_rinde_r6_tafel.jpg` (Foto | Albedo | Spiel nah | Blick in die Krone).
- Lizenz: LIZENZEN.md Zeile Fichten, Rinde jetzt gemeinfrei (Commons), Poly-Haven-pine_bark entfällt.
- Spielnachweis/Liste P: beim Leistungsprüfer angemeldet (Nachtlauf), noch offen.
- Selbstnote (streng): Rinde nah 8,5, Krone von unten 7,5, Impostor-Übergang 8,5 → gesamt unter 9, noch keine Endfreigabe-Abgabe. Nächster Hebel: Krone von unten (Zweigdichte, Hängetriebe), Fab-Fichten/Tannen am PC ab 00:30.

## Runde 7 (eigene Selbstprüfung: Krone von unten 7,5 – zu hell grün, Schmierstreifen, weiße Stachel-Äste)
- **Quellenprüfung:** keine neue Quelle nötig (nur Shader- und Netzwerte); Fab-Fichten/Tannen auf Lords PC werden ab 00:30 gesichtet.
- **Kartenrückseite** (von unten gesehen) Eckfarbe × 0,72 (Eigenschatten der Zweige), **Durchlicht** Fichte 0,35 statt 1 (dicke Nadeln, Birke unverändert 1).
- **Flache Karten ausblenden:** `kante_aus` 0,22 im baum_scan.gdshader (Flächennormale aus dFdx/dFdy, nicht die gebogene Eckennormale) gegen Schmierstreifen. Seitenansicht in Augenhöhe: Himmelsanteil 53,9 → 54,3 %, Krone also nicht ausgedünnt.
- **Dürre Äste unter dem Kronenansatz:** stumpf abgebrochen (Verjüngung 0,3 statt 0,85), hängen leicht, Eckfarbe 0,38; Astholz in der Krone 0,5 und Rinden-`farbe_anteil` 0,9 (vorher 0,35, die Tönung kam kaum an).
- Schalter `LS_AUS=kronenunten` = Shaderwerte von R6 (Netz bleibt). Test „Fichtenkrone von unten …“ grün, Gegenprobe mit LS_AUS rot. BaumScanTest 43/43. Dreiecke unverändert.
- Leistung: keine neuen Pipelines (nur Uniforms), dFdx/dFdy + 1 smoothstep je Laubpixel nur bei Fichten → in Liste P Nachtlauf (Wald 120 s).
- Tafel `stufe5c_fichte/krone_unten_r7_tafel.jpg` (oben R6/R7 Blick in die Krone, unten Augenhöhe mit/ohne).
- Selbstnote: Krone von unten 8 (dunkler, keine Stacheln mehr, aber noch einzelne lange gestreckte Karten der untersten Äste dicht über der Kamera), Augenhöhe 8. Gesamt weiter unter 9.

## Runde 8 (Selbstprüfung: Nadeln an langen Unterästen bis 3× zu groß, Schmierstreifen)
- **Ursache:** Die Fächerzelle im Atlas zeigt 1 m Zweig. Eine Fächerkarte deckte 0,6 × Astlänge ab, bei Unterästen (L bis ~6 m) also bis 3,5 m → Nadeln 2,5–3,5× zu groß.
- **Fix (fichte_scan.py):** Fächerkarten höchstens 1,4 m (`MASS_FAECHER`), lange Äste bekommen entsprechend mehr, kürzere Karten (2 Stufen statt 3).
  Neue Seitenfächer (ganze Fächerzelle in echter Größe, je ein Viereck, schräg vom Ast nach außen) füllen die Breite. Seitentrieb-Karten höchstens ~1 m.
  Je Ast eigener Zufall. Dadurch sind die drei Bäume neu gewürfelt (gleiche Saaten, andere Form).
- **Dreiecke:** fichte_01 20.082 → 22.648, fichte_02 15.032 → 15.240, fichte_03 26.362 → 32.896. Testgrenze 27.000 → 33.000. Kosten am PC in Liste P (Nachtlauf).
- **Impostor neu gebacken** (Formen geändert). Übergang 120/140/160 m bei 25° (imp5_e25): Farbe 60/65/56 → 57/61/57 → 61/66/60, wie R6/R7.
- Tests: BaumScanTest 43/43.
- Tafel `stufe5c_fichte/nadelmass_r8_tafel.jpg`.
- Selbstnote (streng): Krone von unten 8,5 (Nadelmaßstab stimmt, Äste als Etagen lesbar; einzelne nahe Karten unscharf), Augenhöhe 8,5 (Stockwerke und Durchblicke wie bei echten Fichten, etwas lichter als R7). Gesamt etwa 8,5, noch keine 9.

## Liste P / Spielnachweis bb4cf34 (Leistungsprüfer 18.12. Nachtlauf, Release 1440p Hoch, Wald 120 s, gegen main af0713ca)
- GPU Ø +0,14 ms (2,96 vs 2,82), p99 +0,6 ms; VRAM +63 MB (gestern +178); Draw-Calls −47. LS_AUS=nadel = main-Niveau.
- Schalter: kronenunten ±0,00, impostorringe ±0,00, impostorschatten −0,016 ms.
- Regel R: 1. Lauf nach frischem Import 1 echtes Bild 16,8 ms („wartet“), 2. Lauf 0 → **P1 offen**, Ursache klären (Kategorie „wartet“ = Hauptfaden wartet auf GPU/Upload?).
- Spielbild: dunkle, realistische Fichten auch fern (bild_an/wald.png) gegen alte hellgrüne Kegel (bild_nadel_aus).
- Bewertung: +0,14 ms Ø und p99 +0,6 ms sind für eine Baumart zu viel → nächster Schritt Kosten senken (Überzeichnung der Alpha-Karten, früherer Impostor-Wechsel für Fichten), dann neu messen.
- **16,8-ms-Bild geklärt (Leistungsprüfer):** Bild 22021 @ 69,9 s, Ursache „wartet“ (haupt_cpu 3,7 ms bei 17,4 ms Wandzeit, 3 Uploads, Warteschlange davor 3) = Gelände-Upload, keine Pipeline-/Shader-Zeile. Nicht die Fichten.

## Runde 9 (Kosten: Liste P +0,14 ms Ø, p99 +0,6 ms)
- Fichten wechseln bei `TerrainManager.NadelNahM` = 110 m statt 140 m zum Impostor (volle Fichten auf ~(110/140)² = 62 % der Fläche). `LS_AUS=nadelnah` = 140 m.
  Vorschau nimmt denselben Wert. Übergang 100/110/120 m bei 25°: Farbe 55/61/54 → 56/61/55 → 57/61/56, Deckung folgt dem Abstand (−4 % gegen die Rechnung), kein Sprung (`stufe5c_fichte/impostor_110m_r9.png`).
- Test „Fichten wechseln bei NadelNahM 110 m …“ mit Gegenprobe im Test (Schalter an/aus). BaumScanTest 44/44.
- Nachmessung im nächsten gebündelten Lauf: Wald 120 s GPU Ø/p99 gegen main und gegen LS_AUS=nadelnah.
- **Nachmessung R9 ef0412c (Leistungsprüfer 18.12., je 2× im Wechsel gegen main c7d77c45):** GPU Ø +0,03 ms (vorher +0,14) → innerhalb +0,05; gegen LS_AUS=nadelnah −0,10 ms.
  p99 +0,57 ms (3,71 vs 3,14) bleibt, auch mit 140 m gleich → nicht die Entfernung; Verdacht Schattenpass der Laubkarten (offen). VRAM +~55 MB, Draw-Calls −90.
  Regel R: alle 6 Läufe 0 echte Bilder >13,99 ms (nur Aufnahme-Artefakte) → **grün**.

## Runde 10 (Jungfichten-Unterholz im Fichtenwald)
- **Quellenprüfung:** Fab-Lieferung 17.12. (`_quellen\texturen\fab_gratis\natur\Neu_17-12`, Liste LISTE_TA.txt) gesichtet: Fir trees pack (9 Jungtannen/Setzlinge 1,3–9,3 m, LOD0–3, 4k-Atlanten) → genommen; Black Locust (Sträucher, bis 144k Dreiecke) und Dwarf Birch für spätere Strauchschicht vorgemerkt; Quercus rubra (400k Dreiecke) zu schwer. Kein Eigenbau nötig.
- Umwandlung: `tools/baeume/jungfichten_export_blender.py` (bpy, LOD0 für alle (Kronen dichter, R12), LOD0 für 3 Setzlinge, Y-up → Z-up, Fuß auf 0, Vertex-Alpha = Abstand zur Achse) und `tools/baeume/jungfichten_umwandeln.py` (Laub 2k RGBA, Normal/SMRA 1k, Rinde 1k/512).
- Einbau: `TreeModels.JungfichtenNamen` (jungfichte_01–04, _s1–s3), streut im `NadelHalter` wie die Jungbirken um volle Fichten (2–8 m, ~1,5 je Fichte, 45 % Setzlinge), nur bis nahM/2, ohne Schatten. Schalter `LS_AUS=jungfichten`. Vorwärmen + PipelineProbe enthalten sie.
- Test „Jungfichten …“ in BaumScanTest: Höhen 1,3–8,1 m, Dreiecke 501–6.019 (≤8.000), Laubmaterial; 30 Fichten → 45 Jungfichten nah, fern 0, mit LS_AUS 0. BaumScanTest 45/45.
- Tafel `stufe5c_fichte/jungfichten_r10_tafel.jpg` (links Quelle Blender, rechts Spielvorschau 10 Uhr).
- Selbstnote (streng): Einzelbaum 7 (Form glaubwürdig, Krone im Spiel lichter und dunkler als in der Quelle, Laubton prüfen). Wirkung im Wald erst mit PC-Bild bewertbar.
- **Spielnachweis/Liste P:** beim Leistungsprüfer angemeldet (nächster gebündelter Lauf): LS_BILD =wald, =wald_nah mit/ohne LS_AUS=jungfichten, Wald 120 s GPU/p99/VRAM/Regel R. Offen.
- **R10b Material:** Jungfichten-Laub ohne Nachtönung (laub_ton 1), alpha_schwelle 0,3 statt 0,4, mip_deckung 0,2, keine Kantenausblendung (Fab-Atlas ist feiner und schon grün) → Krone deutlich dichter (`stufe5c_fichte/jungfichten_r10b_nah.png`). Selbstnote Einzelbaum 7,5. BaumScanTest 45/45.

## Runde 11 (Strauchschicht im Birkenwald)
- **Quellenprüfung:** Fab-Lieferung 17.12. (`Neu_17-12`): Megascans „Black Locust“ (Robinie, 8 Varianten, LOD0–1, 4K-Atlas mit Opacity/Translucency) genommen; Dwarf Birch/Willow noch nicht gesichtet (nicht übertragen); Quercus rubra zu schwer (400k). Eigene Jungbirken bleiben. Kein Eigenbau.
- Umwandlung: `tools/baeume/straeucher_export_blender.py` (FBX LOD1 VarA/B/C/H/D → strauch_01–05, 2.841–19.820 Dreiecke, 0,5–1,5 m) und `straeucher_umwandeln.py` (Albedo 2k mit Opacity, Normal/SMRA 1k). FALLE: Opacity-Karte des Pakets steht auf 76/255 statt Weiß → gestreckt.
- Einbau: `TreeModels.StrauchNamen`, nur im `BirkenHalter` (Robinien wachsen nicht im Fichtenschatten): je Birke 0–3 Sträucher 1,5–7 m, Maß 0,9–1,8, Helligkeit ±12 %, ohne Schatten, bis 0,4 × nahM (56 m). Material wie Laub (volles Durchlicht, alpha 0,3). `LS_AUS=straeucher`. Vorwärmen + PipelineProbe enthalten sie.
- Test „Strauchschicht Robinie …“: 30 Birken → 51 Sträucher nah, fern 0, Fichtenwald 0, LS_AUS 0; Halter-Test zählt Sträucher getrennt. BaumScanTest 46/46.
- Bild `stufe5c_fichte/straeucher_r11_nah.png` (Jungbirke mit 5 Robinien, 11 Uhr, Cloud).
- Selbstnote (streng): Einzelstrauch 7 (Form und Blattwerk echt, etwas dunkel und licht, junge Austriebe statt dichtem Gebüsch). Wirkung im Wald erst mit PC-Bild.
- **Spielnachweis/Liste P:** beim Leistungsprüfer angemeldet mit LS_AUS=straeucher als zweite Gegenprobe. Offen.

## Liste P / Spielnachweis 205b1c7 (Leistungsprüfer 18.12. Folgelauf, Release 1440p Hoch, Wald 120 s, je Stand 2×)
- GPU Ø normal 2,886/2,868, LS_AUS=jungfichten 2,886/2,889, LS_AUS=straeucher 2,864/2,938 → Jungfichten ±0,00 ms, Sträucher ≈0 ms; VRAM +14 / +11 MB; gegen main gestern +0,03 ms, +~77 MB. P FREI für Kosten.
- Regel R: normal Lauf 1 ein echtes Bild 15,7 ms (gc1), Lauf 2 frei; straeucher_aus Lauf 1 52,2 ms (physik+wartet, Stand ohne Sträucher → nicht durch R11). gc1-Bild offen: im nächsten Lauf beobachten, ob es mit Unterholz wiederkehrt (Halter legen je Abschnitt einige Listen an).
- Bilder: =wald/=wald_nah zeigen das Unterholz nicht (wald_nah steht auf Wiese) → neue Bilder `fichte_nah` (Fichte mit Jungfichten) und `birke_strauch` (Birke mit Sträuchern), Kamera 6 m vor einem echten Stamm aus `TerrainManager.BaumOrte` (aus 3e8931e übernommen), Logzeile „BILD Unterholz …“. BaumScanTest 46/46, TerrainJobPool grün.

## Runde 12 (Unterholz dichter/heller)
- Jungfichten 01–04 jetzt LOD0 des Fab-Pakets (6.813–11.786 statt 3.598–6.019 Dreiecke): Kronen deutlich dichter, keine Löcher mehr. Testgrenze 8.000 → 12.000.
- Sträucher: Robinien-Atlas dunkler als Birkenlaub (Median 39/55/5 gegen 56/86/17) → `TreeModels.StrauchTon` 1,35/1,45/1,7.
- Tafel `stufe5c_fichte/unterholz_r12_vorher_nachher.jpg` (oben Sträucher R11 → R12, unten Jungfichten R10b → R12). BaumScanTest 46/46.
- Selbstnote (streng): Sträucher 7,5, Jungfichten 8. Kosten neu messen (doppelte Dreiecke der Jungfichten, erwartet klein: R11 ±0,00 ms).
- **Ergebnis PC d043786 (Leistungsprüfer 18.12. früh, Wald 120 s je 2×):** Fichtenschatten-Stufe ohne messbaren Gewinn (Ø −0,02 ms, p99 nicht besser) → **zurückgenommen** (Revert e86b3b5). Jungfichten ±0,00 ms, +12 MB. Regel R: je erster Lauf ein Bild 15,3–16,7 ms mit gc0, logik 14,4 ms (Hauptfaden, nicht GPU), auch in jungfichten_aus → Gegenprobe gegen main im selben Lauf angefragt.

## Runde 14 (Strauchschicht sichtbar machen)
- PC-Bild birke_strauch zeigte keinen klaren Strauch (Einzelsträucher 0,5–1,5 m zu klein und verstreut).
- Jetzt Horste wie echte Robinien-Wurzelbrut: je Birke mit 60 % ein Horst aus 3–6 Sträuchern (Maß 1,1–2,1 → 0,6–3,1 m), 2–6 m neben dem Stamm. Kamera birke_strauch 8 m vom Stamm, Blick etwas tiefer. 30 Birken → 75 Sträucher. BaumScanTest 46/46.
- Bild `stufe5c_fichte/strauchhorst_r14.png` (Cloud). Selbstnote Strauchschicht 7,5.
- **Spielnachweis/Liste P 20228c3 gegen main e860de1d (Leistungsprüfer 18.12. ~06:50, Wald 120 s je 2× im Wechsel):** GPU Ø +0,04 ms (2,878/2,859 gegen 2,823/2,826), p99 +0,53 ms (offen, nicht durch Schattenstufe lösbar), VRAM ca. +75 MB, Draw-Calls −90. Regel R alle 4 Läufe grün; gc0-Bild sporadisch, auch ohne Kopfbezug. birke_strauch: Strauch bei „an“ sichtbar, bei LS_AUS=straeucher weg (Logzeile korrekt).
- **Quellenprüfung Zwergbirke (Megascans „Dwarf Birch“, Fab):** gesichtet und **verworfen** – Atlas zur Hälfte kahle Zweige mit Herbstlaub (rot/orange), wirkt im Sommerwald wie tote Stecken (Note 5). Bild `stufe5c_fichte/zwergbirke_verworfen.png`. Werkzeuge `straeucher_*.py` nehmen jetzt Variantenliste und Dateikopf als Argument (für Weiden später).

## Runde 15 (zweite Strauchart: Weidengebüsch)
- **Quellenprüfung:** Fab-Lieferung `Neu_17-12`: Silver Downy Willow (Megascans, Salix lapponum) genommen – dichte, graugrüne Zweigkarten; Dwarf Birch verworfen (s. o.); Dwarf Willow = kriechende Bodenpflanze mit großen runden Blättern, passt nicht als Strauch (für Waldboden vormerken).
- weide_01 = VarA LOD2 (7.969 Dr., 1,5 m), weide_02 = VarH LOD1 (18.984, 0,9 m), weide_03 = VarB LOD1 (5.510), weide_04 = VarE LOD2 (2.987, 1,6 m); Texturen weide_laub_* (2k/1k), `TreeModels.WeidenTon` 1,0/1,08/0,92.
- Horste: 45 % Weidengebüsch (2–4 Büsche), sonst Robinien-Wurzelbrut (3–6); beide unter `LS_AUS=straeucher`, im Vorwärmen und in der PipelineProbe. 30 Birken → 70 Sträucher. BaumScanTest 46/46.
- Bild `stufe5c_fichte/weiden_r15.png` (Cloud, vor WeidenTon). Selbstnote Weide 7,5.
- LIZENZEN-Zeile ergänzt.

## Runde 16 (p99 +0,53 ms eingegrenzt)
- Abschnittsbau im Hauptfaden gemessen (neuer Test „Waldabschnitt im Hauptfaden bauen …“): Fichte nah 0,12 ms, Birke nah 0,20 ms, fern 0,04 ms je 60-Baum-Abschnitt (Cloud, nur CPU-Seite) → kein Bau-Ruckler, Grenze im Test 1,5 ms.
- Ø +0,04 ms bei p99 +0,53 ms heißt: die teuersten Bilder sind Blicke tief in dichten Fichtenwald (Alpha-Karten übereinander). p99 3,7 ms liegt weit unter dem Bildbudget 6,94 ms (144 FPS) und der Regel R (13,99 ms). Bewertung: kein P1; als P2 vormerken (Überzeichnung der Laubkarten, z. B. kürzere Kartenspitzen), falls Hordennacht-Messung im Wald eng wird.
