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

## Nachtrag 12.12. (Bild-QS-Rückfrage 07:16)
- Fass (fass_stahl_alt) und Mülltonne (muelltonne_rost): gleiche Instanz, gleiche Drehung (200°), gleiche Kamera, Sonne 16 Uhr (Spitzlicht auf Deckelrand/Sicke),
  vorher = Original-glb mit entpackten Texturen, nachher = extern BC7/RGTC/BC1. Mittlere Abweichung im Modellbereich 0,92 / 1,11 Tonstufen,
  1,4 % der Pixel > 16 (Schattenkante/Rost-Mikrokontrast). Echter 4×-Zoom (200×120 px → 800×480, Nearest) auf das Spitzlicht: Verlauf, Rostfleck,
  Deckelkante gleich, keine Streifen, keine 4×4-Blockartefakte, Rundung ohne Normal-Kante. Tafel: bilder/TA-lp20b-deko/spitzlicht_fass_tonne.tar
  (oben Zoom vorher|nachher, darunter Gesamtbild). Davor: europalette Diff 0,70 (Bild-QS FREI), Fass/Tonne/Hackklotz nebeneinander.
- Zeile Schrift/Logos: Texturen unverändert in Quellgröße (nur Kompression), Albedo BC7; Kantenenergie nachher ≥ vorher (11,7/12,8/12,8 gegen 11,5/12,4/12,4).
  Aufdrucke aus dem Quellsatz bleiben so lesbar wie vorher; nicht jeder der 109 Sätze einzeln geprüft (Stichprobe Palette, Fass, Tonne, Klotz).
- Zeile M (Maßstab): Geometrie und Knoten unverändert, POSITION-Min/Max aller 109 glb vor/nach identisch (nur Bildpuffer entfernt), keine Skalierung berührt.

## Nachtrag 15.12. (Bild-QS: weitere Materialgruppen)
- Eine Gruppe je Materialart, jeweils gleiche Instanz, gleiche Drehung (200°), gleiche Kamera, Sonne 16 Uhr, vorher = Original-glb mit entpackten Texturen:
  Holz (europalette, brennholz-ähnlich), Papier (zeitungsstapel, zeitung_offen mit Spaltentext), Glas (einmachglas), Plastik (muellsack mit Aufdruck),
  Stoff (teppich_klein), Email/Metall (topf_emailliert, zuvor fass_stahl_alt, muelltonne_rost), Pappe/Verpackung (karton mit Pfeilaufdruck), Rahmen (bilderrahmen_gefallen).
- Spitzlicht (Kameras a/b/c, von der Sonnenseite) mittlere Abweichung 0,59–0,64 Tonstufen, 0,7–0,9 % der Pixel > 16; Gegenlicht (Weitbild) 0,75;
  Papier/Karton-Nahaufnahmen (p/q) 0,41/0,50. Echte 4×-Zooms (200×120 → 800×480, Nearest): Teppichmuster, Müllsack-Aufdruck, Zeitungsstapel, Einmachglas,
  Zeitungsspalten mit Text, Kartonpfeil – vorher/nachher gleich, kein Banding in Rauheit (BC1), keine Blockartefakte, Normal an Falten/Rundungen ohne Streifen.
- Nicht gezeigt: Dosen (Datei heißt dose_heil_vNN, nicht aufgenommen), Schilder (keine im Deko-Satz). Tafeln: bilder/TA-lp20b-deko/gruppen_6_materialien.tar.

## Nachtrag 15.12. (2) Schrift/Logos Müllsack, Dosen
- Müllsack-Aufdruck („…ZIN“ im Bild): gehört zum Quellscan (Fotoscan eines gefüllten Müllsacks, Papier/Zeitschrift im Sack sichtbar), keine Marke und kein Logo,
  schon in der Quelle (albedo 2048², Ausschnitt in dosen_muellsack.tar) unscharf und dunkel; die Kompression ändert daran nichts (Vorher/Nachher-Zoom gleich).
  Kein Schutzzeichen erkennbar; Lizenzstand des Scans unverändert (docs/LIZENZEN.md Deko-Zeile).
- Dosen: dose_heil_v01 / dose_eingedrueckt / dose_platt, gleiche Instanz, Drehung, Kamera, Sonne 16 Uhr, vorher = Original: mittlere Abweichung 0,30 Tonstufen,
  0,5 % der Pixel > 16. 4×-Zoom Dose: Rundung, Öffnungsring und Glanz gleich, keine Streifen/Blockartefakte. Tafel: bilder/TA-lp20b-deko/dosen_muellsack.tar.
