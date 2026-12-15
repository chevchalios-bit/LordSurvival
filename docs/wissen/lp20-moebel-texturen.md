---
name: LP-20 Möbel-Texturen extern (Asset-Thread)
description: Möbel-glb ohne eingebettete Texturen: Werkzeuge, Einstellungen, Stand der Abgabe
---
- Auftrag Ober-QS 10.12. 10:19 UTC (P1 Leistung): 42 glb game/assets/moebel_muster/ mit externen Texturen + eingecheckten .import. Ursache: main-Import gltf/embedded_image_handling=1 entpackt lossless → unkomprimiert im VRAM.
- Werkzeuge tools/lp20/ (auch zpipe/lp20/): glb_extern.py <ordner> (Bilder raus, groß ≥1,5 m → 2048, sonst 1024, ohne ICC/EXIF, Puffer neu gepackt), imp_patch.py <ordner> (compress/mode=2, Mips, normal_map=1 für *_normal, detect_3d aus). Albedo zusätzlich high_quality=true (BC7): BC1 war am Sofa aus 1 m fleckig (1,53/255), BC7 0,46/255.
- Ergebnis: glb 244 → 10,5 MB, VRAM Möbel ≈2.719 → 281 MB, Suite 250/250. .gitignore-Regel moebel_muster/*.png|jpg entfernt.
- Commit/Push vom Auto-Modus blockiert (Thread-Regel: nichts ins Repo). Abgabe liegt in Projektablage lordsurvival/lp20/ (LIESMICH), Koordinator 11:12: Spiel-Thread übernimmt aus lordsurvival/lp20/ ins Repo (kein Push durch Asset-Thread); lokal Branch claude/project-thread-tt8ayi (ungestaged, von da0c52ba).
- Vorbestehende Importfehler auf main: spieler_arme.glb, teil_pistole_magazin/rahmen/schlitten.glb. Fremde fehlende .import: game/assets/ui/items/bau_holz_*, lagerkiste.
- 11:30 Pflichtbild 0,6 m (sessel_alt Stoff, kommode_1 Holz; keine Gemälde unter den 42): Kantenenergie 86–87 %, Maserung leicht weicher. Fallback angeboten: Albedo Kleinteile 2048 (+118 MB). TA-Patch moebel_nachladen_hausnaehe.patch in lp20/ beigelegt. Test-Szenen in ls_main/game/assets/_lp20/ (vor/nach).
- 11:30 Bild-QS sperrte 1024 (Schlüsselschild kommode_1, Naht sessel_alt). 11:50: alle Karten Quellgröße 2048 (Normal/ORM 1024 gab Hof am Schild), VRAM 567 MB, Bilder 312 MB; glb_extern.py Albedo immer ≤2048, --gross 0 = nichts verkleinern. Nachladen-Patch zurückgestellt (Ober-QS).
- FALLE (12:00): Projektablage /mnt/project-files hängt an jede geschriebene png/jpg ein C2PA-Manifest (caBX / APP11, 5.770 B) → Code-QS-PNG-Test rot. Bilder für das Repo als tar liefern (bleibt bit-gleich) oder tools/lp20/c2pa_weg.py nachlaufen lassen; chunks.py listet Chunks/Marker.
- Offen: VRAM Stadt R1 ≤1.700 MB im Tageslauf (PC, Leistungsprüfer).
