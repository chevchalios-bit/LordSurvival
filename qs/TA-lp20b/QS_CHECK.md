# LP-20b Deko-Texturen komprimiert (TA, 12.12.) – QS_CHECK

Basis: origin/main 8cef19bc. Auftrag Ober-QS 12.12. 06:23 (Deko = Hauptlast aus LP-20-Ursachenklärung).

## Was
- 109 Deko-glb (assets/deko) trugen ihre Texturen eingebettet (EXT_texture_webp). Godot entpackte sie beim Import in gitignorierte *.webp mit
  compress/mode=0 → ctex RGB8 unkomprimiert, Normal nicht als Normal erkannt.
- Jetzt: tools/lp20/glb_extern.py (um EXT_texture_webp erweitert) lagert 327 Bilder in Quellgröße aus (Albedo/ORM jpg q92, Normal png, ohne
  EXIF/ICC/C2PA), glb ohne Bilddaten (Beispiel zeitungsstapel 1101 → 68 KB). Eingecheckte .import: compress/mode=2, Mips, Albedo high_quality (BC7),
  Normal compress/normal_map=1 (RGTC), ORM roughness 0, detect_3d aus. .gitignore: die 2 Deko-webp-Zeilen entfernt.
- Dateien: lp20b_deko_assets.tar (nach game/assets/deko entpacken: 109 glb, 109 glb.import, 327 Bilder, 327 .import), text_aenderungen.patch
  (.gitignore, tools/lp20/glb_extern.py). Alte, gitignorierte *.webp/*.webp.import in assets/deko VORHER löschen.

## Liste Z (Master v19)
- Kap. 10e (GPU): „Verdeckte Geometrie auslassen. … Schatten, Partikel, Reflexionen … nach gemessener GPU-Zeit skalieren.“ und Lord-Regel
  „max. Performance ohne Qualitätsverlust“ → VRAM-Budget Liste P (Stadt R1 ≤ 1.700 MB). Kap. 13d: Optik-Abgabe mit Vergleichsbildern und Leistungsmessung.
- Kein sichtbarer Verlust: Vorher/Nachher gleiche Kamera (europalette, Nahaufnahme 0,9 m, Gras aus), mittlere Abweichung 0,72 Tonstufen (1,3 % der Pixel
  >16, nur Gras-/Schattenränder, Palette gleich). Bild: bilder/TA-lp20b-deko/vorher_nachher_europalette.tar (deko2_zoom.png, deko2_tafel.jpg; als tar wegen C2PA).

## Liste P – VRAM (statisch aus dem sauberen Import, alle 327 Karten)
| | vorher (main) | nachher |
|---|---|---|
| Format Albedo / Normal / ORM | RGB8 unkomprimiert (lossless-webp-ctex) | BC7 / RGTC (BC5) / BC1 |
| Alle Deko-Karten im VRAM, wenn alles geladen | ≈ 4.060 MB (213 × 2048², 114 × 1024², RGB8 + Mips) | 1.125 MB (450 / 450 / 225) |
| Verhältnis | | ≈ −72 % |
Den im Spiel tatsächlich geladenen Anteil und den neuen Stadt-R1-Wert misst der PC im gebündelten Tageslauf (Ziel ≤ 1.700 MB; Messung VRAM nur im Overlay-Bild).
Ladezeit: Dekos werden mit der Szene geladen; komprimiert statt entpackt (ctex kleiner), keine zusätzlichen Abfragen. Messung im Tageslauf (Ladezeit Stadt R1).
Repo-Größe: +≈355 MB (Bilder). Möbel gingen denselben Weg (312 MB).

## Prüfungen
- Sauberer Import ohne alten .godot-Cache: 0 Fehler, 0 „Unrecognized UID“.
- Suite 260/260 (Cloud, headless), Pfadtest ≤150 (längster 83), 327 Bilder ohne caBX/iCCP/eXIf/cICP/oFFs/APP1/APP2/APP11 (PNG/JPEG-Test-Kriterium).
- Nicht geprüft: PC-Release, Optik im ganzen Spiel (nur europalette; Normal-Karten RGTC wie bei den Möbeln).

## Hinweis für Lords PC / Aktualisieren
Nach dem Pull: `game/.godot/imported` löschen und neu importieren (`godot --headless --path game --import`), sonst bleiben veraltete Cache-Einträge
(Ursache der 276 „Unrecognized UID“-Fehler) und alte unkomprimierte Deko-/Möbel-Kopien. Alte `game/assets/deko/*.webp` und `*.webp.import` löschen (verschieben statt löschen auf dem PC).
