# QS_CHECK – Hochskalierung FSR 2 im Grafikmenü

Branch claude/hochskalierung von main 4fa9f61. Auftrag: Lord 15.12. 08:52 „Ja, aber alles andere was für uns etwas wäre auch“ (Werkzeug-Prüfung: FSR 2 anbinden, Standard aus).

## Liste Z (Master v19)
- 10e Bildverbesserung: „Hochskalierung FSR 2 oder DLSS … Die 143 echten FPS gelten ohne.“ Menüzeile war bisher grau ohne Wirkung.
- Lord-Regel: alles einstellbar, Effekte einzeln in Stufen.

## A – Was
- `Render/Hochskalierung.cs`: Stufen aus/Qualität/Ausgewogen/Leistung = Skala 1/0,67/0,59/0,5, `Viewport.Scaling3DMode = Fsr2`, FSR-Schärfe 0,2, FXAA und TAA aus (FSR 2 glättet zeitlich selbst). Godot passt die Mip-Verschiebung selbst an. Aus = alter Weg (bilinear, Skala nach Qualität, FXAA).
- `GameSettings.Hochskalierung` (Standard 0 = aus, alte Dateien bleiben aus), Menüzeile „Hochskalierung (FSR 2)“ unter Qualität, wirkt sofort im Spiel (`ApplyQuality`). DLSS/XeSS als graue Zeile vorgemerkt.

## G – Tests
- EndgrafikTest „Hochskalierung FSR 2 …“: Stufe 2 → Fsr2/0,59/FXAA aus, Klemmen, aus → bilinear/Basisskala/FXAA, Standard aus, Speichern/alte Datei. EndgrafikTest 29/29 (gefiltert). Volle Suite: Code-QS.

## Spielnachweis (Prüfliste W, Lord 15.12. 19:24)
- Weg im Spiel: Einstellungen → Grafik → „Hochskalierung“ → MainUi ruft ApplyQuality → Main liest GameSettings.Hochskalierung → Hochskalierung.Anwenden setzt Viewport.Scaling3DMode/Scale.
- Bisher belegt nur Cloud-Test + Quellwächter (mit roter Gegenprobe). NOCH OFFEN: Release-Spielbild am PC je Stufe Aus/Qualität/Leistung (gleiche Kamera, =stadt) mit Logzeile „GRAFIK Hochskalierung: Stufe n, Modus …, Skala …, AA …“ (seit dieser Runde im Code); Gegenprobe Aus = 1,0/Bilinear. Ohne dieses Bild keine Endfreigabe.

## P – Leistung
Standard aus = unverändert gegenüber main. Mit FSR 2: weniger Pixel, dafür FSR-2-Pass (~0,5–1 ms bei 1440p laut AMD). Liste P am PC (Stadt 120 s, aus/Qualität/Leistung, GPU-ms + VRAM) im nächsten Tageslauf.

## V – Bilder
Bewegtschärfe/Geisterbilder (Gras, Laub, Zäune vor Himmel) nur am PC beurteilbar: Bildpaar aus/Qualität im Tageslauf, an Bild-QS.

## Runde 2 (Code-QS-Befunde 15.12.)
- **P1 Lizenz:** docs/LIZENZEN.md hat jetzt die Zeile „FSR 2 (AMD FidelityFX Super Resolution 2, in Godot 4.7 eingebaut, MIT)“ mit Quelle (Engine `thirdparty/amd-fsr2`, github.com/GPUOpen-Effects/FidelityFX-FSR2).
- **P1 Verdrahtung:** neuer Test „Endgrafik: Hochskalierung verdrahtet“ (Quelltext-Wächter): `Main.ApplyQuality` muss die Einstellung lesen (`_hochskalierung = Math.Clamp(UI.Menu.GameSettings.Current.Hochskalierung …)`) und `Hochskalierung.Anwenden(vp, _hochskalierung …)` rufen; `MainUi` muss bei geänderter Hochskalierung `ApplyQuality()` auslösen.
  - Gegenprobe 1: Zeile `_hochskalierung = …` in Main.cs entfernt → Test ROT („liest Einstellung False“).
  - Gegenprobe 2: Bedingung `_hochskalierung != …` in MainUi.cs entfernt → Test ROT („MainUi wendet bei Änderung an False“).
  - Wiederhergestellt → grün; EndgrafikTest 30/30.
- **P2 TAA-Zeile:** bleibt grau neben FSR (FSR 2 bringt eigenes zeitliches Glätten; TAA zusätzlich wäre doppelt). Vorschlag: Hinweistext „bei FSR 2 nicht nötig“ – Entscheidung Ober-QS/UI.
- **Selbstnote:** 9/10 (Funktion vollständig, Standard aus, 0 B je Bild; Bildwirkung erst mit PC-Beleg).
