# QS_CHECK – Paket P1 Vordächer & Stützen (Block-Bauer, 15.12.2026)

Branch `claude/bloecke-katalog-anmeldung`. Quelle: Fehllisten WS-01, WS-02, WS-07, TK-02, TK-09 (`docs/gebaeude_planung/`). Gelesen: Master v19 S19, S21, S23.
Werkzeug: `tools/blockbau/glbbau.py` + `p1_vordach_stuetzen.py` (reines Python/numpy/PIL schreibt GLB direkt, Vorschau mit Blender 5.3 `vorschau_blender.py`). Ausgabe PC: `_neue_bloecke\welle15_p1_vordach_stuetzen\glb\` (43 Blöcke, 41,9 MB), Kopie im Spielprojekt `game/assets/neue_bloecke/`.

## Lieferung (43 Blöcke)
- **Wellblech-Vordach** (Sinus-Sicken 76 mm, Pfetten, Sparren, Wandwinkel mit Dichtung, Rinne, Schrauben, 4 % Gefälle): `gerade` 1×1, 2×1, 4×1 (3×1 gibt es aus W14), Farbvarianten `_gruen`, `_rost`, `_blaugrau` (3×1); Zustände `_beschaedigt` (durchhängende Ecke, fehlende Schrauben, abgebrochenes Rinnenende, rostiger) 1×1 und 3×1, `_truemmer` 1×1 und 3×1 (verbogene Tafeln, Pfette, Rinnenstück am Boden); `ecke_innen_1x1_links/rechts` (Seitenwand-Anschluss), `ecke_aussen_1x1_links/rechts` (Gehrungsverbinder, Fallrohr), `ende_1x1_links/rechts` (Stirnblech) plus `ende_*_beschaedigt`.
- **Vordach Stahl Blende** (Stirnblende mit Abkantungen, Halter): `blende_1x1`, `2x1`, `3x1`, `blende_ecke_1x1_links/rechts`, `blende_3x1_beschaedigt`.
- **Stahlstützen 1×3** (Fußplatte, 4 Bolzen, Kopfplatte): `rohr`, `rund`, `ipe` je intakt/`_schief`/`_abgeknickt`; `rohr_1x3_rost`; `rohr_gabel_1x3`, `rohr_konsole_1x3`; Köpfe einzeln `stahlstuetze_kopf_platte/gabel/konsole_1x1`.
- **Abschlussprofile Blech:** `fassade_abschlussprofil_blech_1x3` (Eckwinkel 3 m, + `_abgeloest`) und `_3x1` (Attika-Abdeckung mit Falz und Tropfkante, + `_abgerissen`).
- Streichungen/Zusammenlegungen: keine. Farbvarianten per Textur-Tönung (spart Geometrie, S Fehlliste erlaubt es). Blende ist als Streifen am Vorderrand der Zelle gedacht (z 0,905–0,93), ersetzt nicht die vorhandenen Vordächer.

## A, G, M, P, V
- **A:** Alle Prio-A-Teile von P1 geliefert (Wellblech Ecke/Ende, Blende, Stütze 1×3 mit Kopf, Abschlussprofil). Rolltor, Leuchten, Schilder folgen in späteren Paketen.
- **G (Gelände/Welt):** keine Änderung an Welt/Generator; Blöcke nur als `dm:<id>`-Deko verfügbar.
- **M (Maßstab):** 1 m = 1 Einheit, Ursprung unten Mitte, Wand bei z=0, Dach ragt nach **+Z** (Front, Regel S19/Formatregel). **Befund an Ober-QS:** die vorhandenen W14-Vordächer (`vordach_*_gerade_3x1`, Katalog bbox z −0,78…0,02) ragen nach **−Z**; meine neuen Teile nach +Z. Gebäude-Bauer muss alte Vordächer um 180° drehen, sonst liegt das Dach im Haus. Maße gemessen: Test vergleicht Bounding-Box mit Index (±0,15 m) und Ursprung y ≥ −0,05.
- **P (Leistung):** 136 bis 700 Dreiecke je Block (Sicken-Wellblech 3×1 ca. 2 k), 1-K-Texturen (Albedo/Normal/ORM JPEG), 0 Emission, Kollision als wenige Quader (`-col`), Kleinteile (Schrauben) ohne Kollision. Je Block 0,2–0,75 MB (3 geteilte Materialien). Keine Einmal-Belegung je Bild. Messung im Spiel erst mit Gebäude (offen). Hinweis: `PlaceId` blendet Innenleben ab 40 m aus.
- **V (Verbote/Lizenz):** Texturen nur aus den vorhandenen CC0/Poly-Haven-PBR-Sets (`industrie_wellblech_verzinkt`, `stahl_verzinkt_rostadern`, `alu_profil_anthrazit_pulverlack`, `kunststoff_grau_verwittert`, Lizenzen in `_neue_bloecke\gebaeude_texturen_pbr\LIZENZEN.json`), nichts gekauft, nichts gelöscht, Katalog vorher gesichert (`_backup_katalog_vor_nachpflege_20261215`).

## Tests
- `NeueBloeckeTest` 4/4 grün: Index (346 Teile, davon 43 im Projekt), fehlende GLB still ignoriert, **Teilmenge: 43 Modelle laden, haben Netz und StaticBody-Kollision, Maße stimmen mit Index, Ursprung unten** (der Test fand 3 Fehler in der ersten Fassung: Konsolen-Kopf und Trümmer lagen unter y=0; behoben), `dm:`-Katalog und Prüfer.
- Vollsuite nicht gelaufen (Ober-QS, ~16 min).

## Sicht-QS (Vorschaubilder `welle15_p1_vordach_stuetzen\vorschau\`, Kontaktbögen `bogen\`)
Alle 43 gerendert und angesehen. Mängel, die ich sehe: Stahltextur wirkt dunkel (Quelle), Rinnenenden der Stirnbleche haben kleine Spalte, Fallrohr der Außenecke endet 0,1 m über Boden (Stummel, absichtlich). Keine schwebenden Teile nach Korrektur der Trümmer.
