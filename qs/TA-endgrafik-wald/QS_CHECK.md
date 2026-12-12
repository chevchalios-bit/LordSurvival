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
