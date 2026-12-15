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

## P – Leistung
Standard aus = unverändert gegenüber main. Mit FSR 2: weniger Pixel, dafür FSR-2-Pass (~0,5–1 ms bei 1440p laut AMD). Liste P am PC (Stadt 120 s, aus/Qualität/Leistung, GPU-ms + VRAM) im nächsten Tageslauf.

## V – Bilder
Bewegtschärfe/Geisterbilder (Gras, Laub, Zäune vor Himmel) nur am PC beurteilbar: Bildpaar aus/Qualität im Tageslauf, an Bild-QS.
