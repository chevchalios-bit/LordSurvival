# Herkunft: alte Holz- und Balkontüren (BB2-Nachbau, Sicherung)

Stand 17.12.2026 (Master v19 Kap. 13d). Ohne Godot; Renderbilder mit Blender 5.3 (Cycles).

## Ergebnis

- Kein Original-GLB kopiert: In jeder der fünf Türen steckt mindestens eine Textur aus Fab oder unbekannter Herkunft. Die GLBs bleiben in `I:/LordSurvival/_neue_bloecke/`.
- Nur CC0-Texturen extrahiert (JPEG, 1024 px). Fab und Unbekanntes: nur Messwerte.
- "Belegt" heißt: Eintrag in der `LIZENZEN.json` der Welle. Die Poly-Haven-Originale liegen lokal nicht vor, ein Pixelvergleich wurde nicht gemacht.

## Referenzbilder

Je Tür `ls_block_<id>.jpg`: links schräg von vorn (35 Grad), rechts Nahbild Beschlag, je 1024 px, Lage mitte, Tür geschlossen (Ruhelage ohne Animation).
Kamerapositionen und Sichtfeld (80 Grad) wie beim Skript der Tafeln in `docs/qs/alt_referenz_bb2/`. Jene Tafeln sind aber Spielbilder aus Godot; Licht, Himmel und Boden sind hier nur vereinfacht nachgestellt.
Einchecken: wie bei `alt_referenz_bb2`/`bb3` (nur Renderbilder im Repo, GLBs lokal), auch bei Türen mit Fab-Texturen.
Am alten Modell sichtbar (nicht als Vorbild übernehmen ohne Prüfung): Haustür mit offenem Schlitz unter den Fenstern, Innen- und Kellertür mit offenen Rahmenenden oben.

## Maße (AABB, Lage mitte, Meter; x = Breite, y = Höhe, z = Tiefe)

| ID (ls_block_) | B × H × T | x | y | z mitte | z vorn | z hinten | Dreiecke |
|---|---|---|---|---|---|---|---|
| haustuer_holz_1x2 | 1,000 × 2,000 × 0,187 | -0,500 .. 0,500 | 0,000 .. 2,000 | -0,099 .. 0,087 | 0,341 .. 0,527 | -0,539 .. -0,353 | 9472 |
| innentuer_holz_1x2 | 1,000 × 2,055 × 0,175 | -0,500 .. 0,500 | 0,000 .. 2,055 | -0,087 .. 0,087 | 0,333 .. 0,507 | -0,507 .. -0,333 | 14424 |
| kellertuer_holz_1x2 | 1,000 × 2,000 × 0,220 | -0,500 .. 0,500 | 0,000 .. 2,000 | -0,100 .. 0,120 | 0,310 .. 0,530 | -0,510 .. -0,290 | 13264 |
| balkontuer_glas_1x2 | 1,040 × 2,000 × 0,204 | -0,520 .. 0,520 | 0,000 .. 2,000 | -0,102 .. 0,102 | 0,296 .. 0,500 | -0,500 .. -0,296 | 3876 |
| balkontuer_doppel_2x2 | 2,040 × 2,000 × 0,204 | -1,020 .. 1,020 | 0,000 .. 2,000 | -0,102 .. 0,102 | 0,296 .. 0,500 | -0,500 .. -0,296 | 5892 |

IDs je Tür: `ls_block_<id>` sowie `_mitte`, `_vorn`, `_hinten`. Die drei Lagen haben dieselben Materialien und Bilder und unterscheiden sich nur in z.
Quelle der Lagen: `welle47_tueren_lagen/glb/`. ID ohne Endung: `welle4_animierte_tueren/glb/` (Haustür) bzw. `welle_5/glb/` (übrige), gleiche Bildsätze.
In diesem Worktree liegen unter `game/assets/neue_bloecke/` nur die drei Haustür-Lagen (nicht in Git); die übrigen Pfade aus `neue_bloecke.json` fehlen dort.

## Texturen je Tür

MD5-Kurzform Albedo / Normal / ORM. Alle Quellbilder 2048 px.

| Satz | MD5 | Herkunft | Beleg | Repo | Türen (Material-Slots) |
|---|---|---|---|---|---|
| RS2I_Lackdunkel | 596ddf / d74c57 / aec3b8 | unbekannt (wie Fab) | Stufe-2-Material; `remaster_stufe2a_qs`/`2i_qs` nennen keine Texturquelle | nur Zahlen | haustuer_holz_1x2: RS2I_Lackdunkel; innentuer_holz_1x2: RS2I_Lackdunkel |
| RS2I_Zink | c775ca / ed2c1d / 0a7613 | unbekannt (wie Fab) | Stufe-2-Material; `remaster_stufe2a_qs`/`2i_qs` nennen keine Texturquelle | nur Zahlen | innentuer_holz_1x2: RS2I_Zink |
| S2A_Lackdunkel | 596ddf / d74c57 / aec3b8 | unbekannt (wie Fab) | Stufe-2-Material; `remaster_stufe2a_qs`/`2i_qs` nennen keine Texturquelle | nur Zahlen | kellertuer_holz_1x2: S2A_Lackdunkel |
| S2A_Zink | c775ca / ed2c1d / 0a7613 | unbekannt (wie Fab) | Stufe-2-Material; `remaster_stufe2a_qs`/`2i_qs` nennen keine Texturquelle | nur Zahlen | kellertuer_holz_1x2: S2A_Zink |
| alu | f69f1b / f318ea / 10a2eb | Fab (MetalMat) | welle4/_5 `LIZENZEN.json`: T_Galvanize | nur Zahlen | haustuer_holz_1x2: mat_rahmen_alu, mat_fluegel_alu; innentuer_holz_1x2: mat_rahmen_alu, mat_fluegel_alu |
| beton | 3a2e17 / f0c1dc / 79d9b5 | CC0 | welle_5 `LIZENZEN.json`: https://polyhaven.com/a/concrete_wall_008 | kopiert: `beton/` | kellertuer_holz_1x2: mat_rahmen_beton |
| glas | 39083f / 71d1fa / affe19 | eigen (nicht CC0) | welle4 `LIZENZEN.json`: prozedural | nichts Neues; gleiche MD5 liegt schon in `../glas/` | haustuer_holz_1x2: mat_fluegel_glas |
| gummi | 9555fe / 36dce1 / e2aa7c | CC0 / eigen | welle4/_5 `LIZENZEN.json`: prozedural + Normal/AO https://polyhaven.com/a/rust_coarse_01 | schon da: `../gummi_2/` (gleiche MD5) | haustuer_holz_1x2: mat_rahmen_dichtung; innentuer_holz_1x2: mat_rahmen_dichtung |
| holz_alt | c78990 / 880aa9 / ad986c | CC0 | welle_5 `LIZENZEN.json`: https://polyhaven.com/a/old_planks_02 | kopiert: `holz_alt/` | kellertuer_holz_1x2: mat_fluegel_aussen, mat_fluegel_innen, mat_fluegel_seite |
| holz_innen | 1440c4 / f880e2 / 024208 | CC0 | welle_5 `LIZENZEN.json`: https://polyhaven.com/a/oak_veneer_01 | kopiert: `holz_innen/` | innentuer_holz_1x2: mat_rahmen_aussen, mat_rahmen_innen, mat_rahmen_seite, mat_fluegel_aussen, mat_fluegel_innen, mat_fluegel_seite |
| holz_scheune | 1c8333 / a04313 / 95ae0e | CC0 | welle_5 `LIZENZEN.json`: https://polyhaven.com/a/weathered_planks | kopiert: `holz_scheune/` | kellertuer_holz_1x2: mat_rahmen_aussen, mat_rahmen_innen, mat_rahmen_seite |
| holz_tuer | 53c117 / d31a07 / 6bed41 | CC0 | welle4 `LIZENZEN.json`: https://polyhaven.com/a/medieval_wood (dunkelbraun gebeizt) | kopiert: `holz_tuer/` | haustuer_holz_1x2: mat_rahmen_aussen, mat_rahmen_innen, mat_rahmen_seite, mat_fluegel_aussen, mat_fluegel_innen, mat_fluegel_seite |
| lack_anthrazit | 94782b / 1f3e2b / 3403fb | Fab (MetalMat) + eigene Lackfarbe | welle_5 `LIZENZEN.json`: T_Galvanize | nur Zahlen | kellertuer_holz_1x2: mat_rahmen_lack_anthrazit, mat_fluegel_lack_anthrazit |
| r3_alu | c0920d / 8e4641 / b192a5 | unbekannt (wie Fab) | `ls_r3_*`: in welle_5 `LIZENZEN.json` nicht genannt (wie in `../HERKUNFT.md`) | nur Zahlen | balkontuer_glas_1x2: ls_r3_alu; balkontuer_doppel_2x2: ls_r3_alu |
| r3_glas | b3b4f7 / b36811 / 3e2115 | unbekannt (wie Fab) | `ls_r3_*`: in welle_5 `LIZENZEN.json` nicht genannt (wie in `../HERKUNFT.md`) | nur Zahlen | balkontuer_glas_1x2: ls_r3_glas; balkontuer_doppel_2x2: ls_r3_glas |
| r3_gummi | 634e6c / f379e9 / 5497c4 | unbekannt (wie Fab) | `ls_r3_*`: in welle_5 `LIZENZEN.json` nicht genannt (wie in `../HERKUNFT.md`) | nur Zahlen | balkontuer_glas_1x2: ls_r3_gummi; balkontuer_doppel_2x2: ls_r3_gummi |
| r3_kunststoff_weiss | ccb5ab / d54b7a / 4a65f6 | unbekannt (wie Fab) | `ls_r3_*`: in welle_5 `LIZENZEN.json` nicht genannt (wie in `../HERKUNFT.md`) | nur Zahlen | balkontuer_glas_1x2: ls_r3_kunststoff_weiss; balkontuer_doppel_2x2: ls_r3_kunststoff_weiss |
| r3_lack_anthrazit | f4efa9 / ea33c7 / bc595f | unbekannt (wie Fab) | `ls_r3_*`: in welle_5 `LIZENZEN.json` nicht genannt (wie in `../HERKUNFT.md`) | nur Zahlen | balkontuer_glas_1x2: ls_r3_lack_anthrazit; balkontuer_doppel_2x2: ls_r3_lack_anthrazit |
| r3_stahl | d60b9b / 41f5f8 / f5c2ec | unbekannt (wie Fab) | `ls_r3_*`: in welle_5 `LIZENZEN.json` nicht genannt (wie in `../HERKUNFT.md`) | nur Zahlen | balkontuer_glas_1x2: ls_r3_stahl; balkontuer_doppel_2x2: ls_r3_stahl |
| stahl | 2492dc / 384022 / a7d1e2 | Fab (MetalMat) | welle4/_5 `LIZENZEN.json`: T_Metal2 | nur Zahlen | haustuer_holz_1x2: mat_rahmen_beschlag, mat_fluegel_beschlag; innentuer_holz_1x2: mat_fluegel_beschlag |

## Messwerte Albedo (ganzes Bild)

Luma Rec.709 auf sRGB 0-255. Rauheit/Metall: Mittel ORM-G/B mal Faktor. Muster cm: Kachelkante, flächengewichtet aus UV gegen Mesh.

| Satz | mittl. sRGB | Helligkeit | Kontrast (Std) | P5 / P50 / P95 | Rauheit | Metall | Muster cm |
|---|---|---|---|---|---|---|---|
| RS2I_Lackdunkel | 31 32 34 | 32 | 6,3 | 19 / 33 / 39 | 0,56 | 0,01 | 39 |
| RS2I_Zink | 143 145 151 | 145 | 10,2 | 126 / 146 / 161 | 0,88 | 0,92 | 39 |
| S2A_Lackdunkel | 31 32 34 | 32 | 6,3 | 19 / 33 / 39 | 0,56 | 0,01 | 39 |
| S2A_Zink | 143 145 151 | 145 | 10,2 | 126 / 146 / 161 | 0,88 | 0,92 | 39 |
| alu | 65 66 67 | 66 | 5,9 | 57 / 66 / 76 | 0,46 | 0,9 | 76 |
| beton | 133 125 102 | 125 | 5,5 | 116 / 125 / 133 | 0,74 | 0,01 | 100 |
| glas (Alpha-Faktor 0,38) | 45 50 48 | 49 | 3,5 | 46 / 46 / 56 | 0,1 | 0,0 | 100 |
| gummi | 19 19 19 | 19 | 1,1 | 17 / 19 / 21 | 0,85 | 0,0 | 101 |
| holz_alt | 83 67 53 | 70 | 7,9 | 55 / 70 / 81 | 0,68 | 0,0 | 116 |
| holz_innen | 121 90 60 | 94 | 7,6 | 82 / 94 / 107 | 0,62 | 0,0 | 100 |
| holz_scheune | 89 54 41 | 60 | 9,0 | 49 / 61 / 71 | 0,74 | 0,0 | 101 |
| holz_tuer | 86 58 38 | 62 | 16,3 | 35 / 63 / 87 | 0,61 | 0,0 | 100 |
| lack_anthrazit | 32 34 33 | 34 | 4,6 | 28 / 34 / 41 | 0,59 | 0,35 | 68 |
| r3_alu | 172 173 177 | 173 | 11,0 | 151 / 175 / 188 | 0,35 | 0,91 | 95 |
| r3_glas (BLEND, Faktor 1) | 140 161 158 | 156 | 2,2 | 152 / 158 / 158 | 0,13 | 0,0 | 113 |
| r3_gummi | 21 21 21 | 21 | 4,3 | 17 / 20 / 32 | 0,81 | 0,01 | 100 |
| r3_kunststoff_weiss | 213 210 199 | 210 | 11,8 | 189 / 211 / 227 | 0,4 | 0,01 | 100 |
| r3_lack_anthrazit | 31 32 34 | 32 | 4,8 | 19 / 33 / 36 | 0,56 | 0,0 | 100 |
| r3_stahl | 145 144 140 | 144 | 11,9 | 118 / 146 / 158 | 0,3 | 0,94 | 97 |
| stahl | 137 137 137 | 137 | 9,8 | 121 / 138 / 153 | 0,46 | 1,0 | 45 |
