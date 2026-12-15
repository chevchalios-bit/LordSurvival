# LP-20 – Möbel-Texturen extern (P1 Leistung, Auftrag Ober-QS 10.12.)

**Was:** Die 42 glb in `game/assets/moebel_muster/` haben keine eingebetteten Bilder mehr. Die 139 Texturen liegen als jpg/png neben der glb, mit eingecheckter `.import`.
**Basis:** main da0c52ba.
**Werkzeuge:** `tools/lp20/glb_extern.py` (Bilder auslagern, Größe begrenzen, glb neu packen) und `tools/lp20/imp_patch.py` (`.import` setzen).

## A – Umsetzung
- **Größe (Stand 11:50, nach Bild-QS-Sperre):** alle Karten in Quellgröße, also ≤ 2048 px. Keine Quelle war größer, verkleinert wird nichts. Die erste Fassung hatte Kleinteile auf 1024 px; die Bild-QS hat sie gesperrt (Schlüsselschild/Naht verwaschen), siehe Nachtrag unten.
- **Bildformat:** Quelle JPEG bleibt jpg (Qualität 92, ohne EXIF/ICC). PNG bleibt PNG, Normal-Maps immer PNG. Ohne iCCP/cICP/eXIf/oFFs, geprüft.
- **`.import`:**
  - alle Texturen: `compress/mode=2` (VRAM), `mipmaps/generate=true`, `detect_3d/compress_to=0`
  - Normal-Maps: `compress/normal_map=1` (BC5/RGTC)
  - Albedo: `compress/high_quality=true` (BC7). BC1 zeigte auf dem Sofa aus 1 m sichtbare Blockflecken, Abw. 1,53/255, siehe `sofa_1m_bc1_verworfen.jpg`.
  - ORM: BC1
- **glb-`.import`:** unverändert, gleiche UIDs.
- **`.gitignore`:** Die Regel für die beim Import entpackten Möbeltexturen ist entfernt, weil die Texturen jetzt Quelldateien sind.
- **Pfade:** längster Pfad 64 Zeichen.

## P – Leistung (vorher/nachher)
- **glb gesamt:** 244 MB → 10,5 MB, Texturdateien daneben 312 MB (Quelle, nicht VRAM; erste Fassung 163 MB).
- **VRAM aller Möbeltexturen**, aus den importierten `.ctex` gerechnet, alle gleichzeitig geladen: vorher unkomprimiert RGBA8 + Mips ≈ 2.719 MB, nachher BC1/BC5/BC7 + Mips ≈ 567 MB (erste Fassung mit 1024er Kleinteilen 281 MB).
- **VRAM Stadt R1 im Tageslauf:** noch nicht gemessen, das ist ein PC-Lauf für den Leistungsprüfer. Abnahmewert ≤ 1.700 MB.

## G/V – Bild
- **Sofa aus 1 m, gleiche Kamera, Godot Forward+, vorher eingebettet / nachher extern BC7:** mittlere Abweichung 0,46/255, 0,0 % der Pixel > 8/255. Im 3×-Ausschnitt ist kein Unterschied sichtbar.
- **Tafel:** Projektablage `lordsurvival/bilder/lp20/sofa_1m_vorher_nachher.jpg`.

## Test
- Frischer Import ohne `.godot` (Repo hatte keinen Importstand): Möbel fehlerfrei.
- Vorbestehende Importfehler, unabhängig von LP-20, auch auf main: `spieler_arme.glb`, `teil_pistole_magazin/rahmen/schlitten.glb` mit „Couldn't load image … image/jpeg“.
- `dotnet build`: 0 Fehler.
- Volle Suite `-- --test`: 250/250 bestanden.
- Danach nur noch iCCP aus 28 PNG entfernt (Pixel gleich, neu importiert, fehlerfrei).

## M/Master
Keine Änderung an Geometrie, Maßen oder Kollision: Mesh-, Akzessor- und Knotendaten sind byteweise übernommen, nur die Bild-Puffer sind entfernt.

## G/V – Nachtrag Pflichtbild 0,6 m (Bild-QS 10.12. 11:13)
Tafel `lordsurvival/bilder/lp20/sessel_kommode_06m_vorher_nachher.jpg`: gleiche Kamera, 0,6 m vor der Front, Godot Forward+. Unter den 42 Möbeln gibt es kein Gemälde und keinen Bilderrahmen. Als Feinmuster dient deshalb der Stoff von sessel_alt, als Maserung kommode_1.
- **sessel_alt (Stoff):** Albedo 2048 → 1024 (BC7), Normal/ORM 2048 → 1024. Mittlere Abweichung 0,09/255, 0,0 % > 8/255, Kantenenergie 87 % von vorher.
- **kommode_1 (Holz):** Albedo 2048 → 1024 (BC7), Normal/ORM 2048 → 1024. Mittlere Abweichung 0,65/255, 0,6 % > 8/255, Kantenenergie 86 % von vorher. Im 3×-Ausschnitt sind die feinsten Maserlinien leicht weicher, Astlöcher, Kratzer und Beschläge bleiben klar.
- **Stärkste Verkleinerung bei allen Kleinteilen:** Faktor 2 (2048 → 1024), keine Quelle war größer als 2048.
- **Falls die Bild-QS das als sichtbaren Verlust wertet:** Albedo aller 28 verkleinerten Kleinteile auf 2048 lassen. Das kostet etwa 118 MB VRAM mehr (281 → ≈ 400 MB).

## ICC/APP2 (Ober-QS 10.12. 11:14)
Von den 139 Bildern sind 58 jpg und 81 png. Die JPEG-Marker bis SOS habe ich einzeln durchgelesen: kein APP2 (ICC) und kein APP1 (EXIF) in den 58 jpg. Bei den 81 png ist kein iCCP, cICP, eXIf oder oFFs übrig, das iCCP ist aus 28 Dateien entfernt. Der Möbel-Import läuft ohne ERROR.

## Nachtrag 11:50 – Kleinteile wieder 2048 (Bild-QS P1 11:30)
- Albedo aller 28 Kleinteile 2048 (Quelle). Danach im 0,6-m-Test zusätzlich Normal/ORM 1024 gegen 2048 verglichen.
- Ergebnis: Bei 1024 hat das Schlüsselschild der kommode_1 einen dunklen Hof und andere Glanzlichter (Abweichung im Ausschnitt 2,97/255). Bei 2048 sieht es wie vorher aus (1,96/255). sessel_alt ist bei beiden gleich (0,33 / 0,32).
- Deshalb liegen auch Normal und ORM in Quellgröße 2048 (53 Bilddateien neu, gleiche .import, gleiche UIDs).
- Tafeln: `lordsurvival/lp20/lp20_kleinteile_06m_albedo2048.jpg` (Albedo 2048, N/ORM 1024) und `lordsurvival/lp20/lp20_kleinteile_06m_normal_1024_vs_2048.jpg` (vorher / N-ORM 1024 / N-ORM 2048).
- VRAM aller Möbeltexturen aus .ctex: 567 MB.
- Import ohne ERROR. Die Suite ist danach nicht neu gelaufen (nur Bildinhalt geändert, gleiche Dateien und Einstellungen; zuletzt 250/250).

## Nachtrag 12:05 – C2PA-Manifest (Code-QS P1)
- Ursache: Meine erzeugten Bilder hatten kein caBX und kein APP11. Die Projektablage hängt beim Schreiben jeder png/jpg ein C2PA-Manifest an, als PNG-Chunk caBX bzw. JPEG-Segment APP11/JUMBF (5.770 B). Nachgewiesen: lokale Datei sauber, Kopie in der Projektablage mit caBX/EB. Nach `c2pa_weg.py` ist die Kopie bit-gleich mit der lokalen Datei.
- Lieferweg deshalb: `lordsurvival/lp20/lp20_bilder.tar`. Ein tar übersteht die Projektablage bit-gleich (geprüft), die darin enthaltenen Bilder sind sauber. Alternativ die einzelnen Bilder übernehmen und danach `python3 tools/lp20/c2pa_weg.py game/assets/moebel_muster/*.png game/assets/moebel_muster/*.jpg` laufen lassen. Das entfernt caBX/APP11 (sowie iCCP/APP2, eXIf/APP1, cICP, oFFs) verlustfrei, IDAT und Scandaten bleiben bit-gleich.
- `glb_extern.py` filtert jetzt beim Erzeugen selbst nach.
- Chunk-/Markerliste je Datei: `docs/nachtraege/LP-20_CHUNKLISTE.md`, erzeugt mit `tools/lp20/chunks.py`. Alle 81 PNG: IHDR, IDAT, IEND. Alle 58 JPG: E0, DB, C0, C4, DA (eine Datei zusätzlich FE-Kommentar).
- glb, .import und md-Dateien sind in der Ablage unverändert (bit-gleich geprüft).
