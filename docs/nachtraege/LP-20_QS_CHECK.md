# LP-20 – Möbel-Texturen extern (P1 Leistung, Auftrag Ober-QS 10.12.)

**Was:** Die 42 glb in `game/assets/moebel_muster/` haben keine eingebetteten Bilder mehr. Die 139 Texturen liegen als jpg/png neben der glb, mit eingecheckter `.import`.
**Basis:** main da0c52ba.
**Werkzeuge:** `tools/lp20/glb_extern.py` (Bilder auslagern, Größe begrenzen, glb neu packen) und `tools/lp20/imp_patch.py` (`.import` setzen).

## A – Umsetzung
- **Größe:** große Teile (längste Kante ≥ 1,5 m: Sofa, Betten, Schrank, Regal 1, Esstisch, Kühlschrank, Badewanne, Stehlampe, Schreibtisch 1, Zählerkasten) ≤ 2048 px, alle anderen ≤ 1024 px. Albedo, ORM und Normal gleich begrenzt.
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
- **glb gesamt:** 244 MB → 11 MB, Texturdateien daneben 156 MB (Quelle, nicht VRAM).
- **VRAM aller Möbeltexturen**, aus den importierten `.ctex` gerechnet, alle gleichzeitig geladen: vorher unkomprimiert RGBA8 + Mips ≈ 2.719 MB, nachher BC1/BC5/BC7 + Mips ≈ 281 MB.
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
