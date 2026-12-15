# QS_CHECK – Möbel-GLBs mit gltfpack vereinfacht (Runde 1)

Branch claude/moebel-gltfpack von main 1b29852. Auftrag: Lord 15.12. 08:52 „Ja, aber alles andere was für uns etwas wäre auch“ (Werkzeug-Prüfung: gltfpack/meshoptimizer, MIT), 12:17 Vollgas.

## Liste Z (Master v19 / Lord-Regeln)
- Leistung: „LODs/Culling für alles, Polygone nur ohne sichtbaren Verlust reduzieren“ (Lord-Regel).
- 10e/13d Leistungsbudget; nur Gratis-Werkzeuge (gltfpack MIT, Nachtrag S20).

## A – Was
- `tools/gltfpack/moebel_vereinfachen.py`: gltfpack `-noq -kn -km -ke -si 0.5 -se 0.002` (Fehlergrenze 0,2 % der Modellgröße, bei 2 m also 4 mm). Die Ausgabe wird als .gltf erzeugt und wieder als .glb gepackt, mit **denselben externen Bildverweisen** (LP-20: BC7/BC5 über die committeten .import bleiben). Das Skript prüft, dass die Bildverweise gleich bleiben. Keine Quantisierung und keine Kompression, weil Godot dafür Erweiterungen bräuchte.
- Ersetzt (die 3 größten mit Bildbeleg):
  - bett_doppel: 64.871 → 33.064 Dreiecke (51 %)
  - spiegel_blind: 30.830 → 16.404 Dreiecke (53 %)
  - waschbecken: 21.506 → 10.922 Dreiecke (51 %)
- Die Knotennamen inklusive `-colonly` bleiben gleich. Die Kollision wird ebenfalls vereinfacht, mit Abweichung ≤ 0,2 %.
- Zurückgestellt:
  - haengeleuchte (51 %): Sie hängt unter dem Ursprung, das Vorschaubild ist noch offen.
  - schreibtisch_1 (nur 80 %): lohnt kaum.
- docs/LIZENZEN.md: neuer Abschnitt „Werkzeuge“ aus LIZENZEN_WERKZEUGE_15-12.md mit RenderDoc, Tracy, gltfpack/meshoptimizer, Material Maker, Effekseer, OpenVAT, Godot-IK und den Vormerkungen. Dazu eine Zeile für die 3 vereinfachten GLBs.

## V – Bilder (gleiche Kamera, Spiellicht, Cloud-Vorschau)
- Ablage: lordsurvival/bilder/TA-gltfpack/
  - gp_bett.jpg (vorher | nachher)
  - gp_spiegel_blind_zoom.jpg und gp_waschbecken_zoom.jpg (4×-Ausschnitt)
  - Einzelbilder *_vor_nah.png / *_nach_nah.png
- Kein sichtbarer Unterschied an Kanten, Schnörkeln, Griffen und Armatur.

## G – Tests
Die bestehenden Möbel-, Kollisions- und Asset-Tests laufen unverändert; die volle Suite mit --import macht die Code-QS. Das Werkzeug prüft selbst, dass die Bildverweise gleich bleiben.

## P – Leistung
- Dreiecke: −48.000 für ein Schlafzimmer mit Doppelbett plus Bad (Spiegel, Waschbecken).
- Dateigröße: −1,9 MB.
- Godot erzeugt die LODs aus dem leichteren Netz.
- VRAM der Texturen: unverändert.
- Liste P im Tageslauf: Musterhaus innen, Dreiecke und Draw-Calls vorher/nachher.

## Offen
- Nach Freigabe dieser Runde weitere Möbel- und POI-GLBs über 8.000 Dreiecke auf demselben Weg (Liste per Skript).
- haengeleuchte mit Bild.
