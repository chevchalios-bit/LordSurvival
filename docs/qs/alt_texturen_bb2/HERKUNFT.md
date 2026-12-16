# Herkunft der Texturen alter Blöcke (BB2: Bunkertüren, Panzerschott, Industrietür, Zauntore)

Stand 16.12.2026, nur Dokumentation (kein Godot-, kein Blender-Lauf).

- Herkunft CC0 oder eigen: Texturen liegen unter `docs/qs/alt_texturen_bb2/<set>/` (albedo/normal/orm, JPEG, höchstens 1024 px). Fab, Mischungen mit Fab-Anteil und Unbelegtes: keine Pixel, nur Zahlen.
- Original-GLBs: `I:/LordSurvival/_neue_bloecke/` (Stände mit denselben Materialien wie `docs/qs/alt_referenz_bb2/masse.txt`). Die Kopien unter `game/assets/poi_glb/bloecke/` sind bei Industrietür und Holz-Zauntor ältere Fassungen.
- Belege: `LIZENZEN.json` der Welle. "r" ist eine eigene Nachmessung (beste Korrelation bei 512 px über Verschiebung und Drehung gegen die Fab-Quellbilder in `_quellen/texturen/fab_gratis/MetalMat`; Normal nur Rotkanal). Sie stützt einen Fab-Anteil, beweist aber nie CC0.
- `ls_r3_*` (hier `r3_*`): Die `LIZENZEN.json` von welle4 und welle_5 nennen gleichnamige Sätze, aber nicht `ls_r3_*`; die Bilder sind andere als die der `mat_*`-Sätze. Deshalb unbelegt.
- Die festen Zäune (Holz, Maschendraht, Metall, Hof, Industrie) tragen weder `ls_r3_*` noch `mat_rahmen_*`/`mat_fluegel_*`; "Zaun" meint hier die Zauntore.
- "Muster cm": Kantenlänge einer Texturkachel, flächengewichtet aus UV gegen Mesh. Helligkeit, Kontrast, Perzentile: Rec.709-Luma auf sRGB 0-255. Rauheit und Metall: Mittel aus ORM-G/B mal Faktor.

## Blöcke

| Block | Quelle | Sätze |
|---|---|---|
| ls_block_bunkertuer_doppel_2x2 | `bunker_tueren/glb/ls_block_bunkertuer_doppel_2x2.glb` | gummi, lack_anthrazit, stahl, stahlplatte, verzinkt |
| ls_block_bunker_panzerschott_2x2 | `bunker_tueren/glb/ls_block_bunker_panzerschott_2x2.glb` | gummi, lack_anthrazit, lack_grau, panzer_oliv, stahl, verzinkt |
| ls_block_bunkertor_doppel_3x2 | `bunker_tueren/glb/ls_block_bunkertor_doppel_3x2.glb` | gummi, lack_anthrazit, lack_gruen, stahl, verzinkt |
| ls_block_bunkertor_doppel_3x3 | `bunker_tueren/glb/ls_block_bunkertor_doppel_3x3.glb` | gummi, lack_anthrazit, panzer_oliv, stahl, verzinkt, warnstreifen |
| ls_block_stahltuer_industrie_1x2_mitte | `welle47_tueren_lagen/glb/ls_block_stahltuer_industrie_1x2_mitte.glb` | S2A_Stahl, S2A_Zink, alu, glas, gummi_2, lack_anthrazit_2, lack_grau_2, stahl_2 |
| ls_block_sicherheitstuer_bunker_1x2 | `welle_5/glb/ls_block_sicherheitstuer_bunker_1x2.glb` | r3_gummi, r3_lack_anthrazit, r3_lack_weiss, r3_stahl, r3_stahlplatte |
| ls_block_bunker_luke_stahl_1x1 | `welle4_animierte_tueren/glb/ls_block_bunker_luke_stahl_1x1.glb` | r3_alu, r3_bunkerbeton, r3_gummi, r3_rost, r3_stahl, r3_stahlplatte |
| ls_block_zauntor_metall_1x1_mitte | `welle47_tueren_lagen/glb/ls_block_zauntor_metall_1x1_mitte.glb` | r3_alu, r3_lack_anthrazit, r3_stahl |
| ls_block_zauntor_metall_2x1_mitte | `welle47_tueren_lagen/glb/ls_block_zauntor_metall_2x1_mitte.glb` | r3_alu, r3_lack_anthrazit, r3_stahl |
| ls_block_zauntor_maschendraht_1x1_mitte | `welle47_tueren_lagen/glb/ls_block_zauntor_maschendraht_1x1_mitte.glb` | r3_stahl, r3_verzinkt |
| ls_block_zauntor_maschendraht_2x1_mitte | `welle47_tueren_lagen/glb/ls_block_zauntor_maschendraht_2x1_mitte.glb` | r3_stahl, r3_verzinkt |
| ls_block_zauntor_holz_1x1_mitte | `welle47_tueren_lagen/glb/ls_block_zauntor_holz_1x1_mitte.glb` | S2A_Lackdunkel, S2A_Zink, holz_zaun, stahl_2, verzinkt_2 |
| ls_block_zauntor_holz_2x1_mitte | `welle47_tueren_lagen/glb/ls_block_zauntor_holz_2x1_mitte.glb` | S2A_Lackdunkel, S2A_Zink, holz_zaun, stahl_2, verzinkt_2 |

## Herkunft je Satz

Bilder als MD5-Kurzform Albedo / Normal / ORM; gleiche Namen mit anderer Nummer sind andere Bilddateien.

| Satz | MD5 | Herkunft | Beleg | Aufl. | Repo | Slots |
|---|---|---|---|---|---|---|
| S2A_Lackdunkel | 596ddf / d74c57 / aec3b8 | unbelegt | Stufe-2A-Material; `remaster_stufe2a_qs` nennt keine Texturquelle | 2048 px | nur Zahlen | S2A_Lackdunkel |
| S2A_Stahl | 4c5ef8 / bf60c4 / 7ea0d7 | unbelegt | Stufe-2A-Material; `remaster_stufe2a_qs` nennt keine Texturquelle (Pixel teilweise ähnlich Fab) | 2048 px | nur Zahlen | S2A_Stahl |
| S2A_Zink | c775ca / ed2c1d / 0a7613 | unbelegt | Stufe-2A-Material; `remaster_stufe2a_qs` nennt keine Texturquelle (Pixel teilweise ähnlich Fab) | 2048 px | nur Zahlen | S2A_Zink |
| alu | f69f1b / f318ea / 10a2eb | Fab (MetalMat) | welle4 `LIZENZEN.json`: T_Galvanize; Albedo r=0,94 | 2048 px | nur Zahlen | mat_fluegel_alu |
| glas | 39083f / 71d1fa / affe19 | eigen | welle4 `LIZENZEN.json`: prozedural | 2048 px | kopiert | mat_fluegel_glas |
| gummi | 9555fe / 36dce1 / 446787 | CC0 / eigen | `bunker_tueren` und welle4 `LIZENZEN.json`: "prozedural + Normal/AO polyhaven rust_coarse_01" | 2048 px | kopiert | mat_fluegel_dichtung; mat_rahmen_dichtung |
| gummi_2 | 9555fe / 36dce1 / e2aa7c | CC0 / eigen | `bunker_tueren` und welle4 `LIZENZEN.json`: "prozedural + Normal/AO polyhaven rust_coarse_01" | 2048 px | kopiert | mat_rahmen_dichtung |
| holz_zaun | 2607a0 / ce232c / 8b042f | CC0 | welle4 `LIZENZEN.json`: polyhaven wood_shutter | 2048 px | kopiert | mat_fluegel_aussen; mat_fluegel_innen; mat_fluegel_links_aussen; mat_fluegel_links_innen; mat_fluegel_links_seite; mat_fluegel_rechts_aussen; mat_fluegel_rechts_innen; mat_fluegel_rechts_seite; mat_fluegel_seite; mat_rahmen_aussen; mat_rahmen_innen; mat_rahmen_seite |
| lack_anthrazit | cbf5d2 / 1f3e2b / c0b7a3 | Fab (MetalMat) + eigene Lackfarbe | `LIZENZEN.json` (bunker_tueren/welle4): T_Galvanize Normal/Rauheit; Normal nachgemessen r=0,88 | 2048 px | nur Zahlen | mat_rahmen_aussen; mat_rahmen_innen; mat_rahmen_seite |
| lack_anthrazit_2 | 94782b / 1f3e2b / 3403fb | Fab (MetalMat) + eigene Lackfarbe | `LIZENZEN.json` (bunker_tueren/welle4): T_Galvanize Normal/Rauheit; Normal nachgemessen r=0,88 | 2048 px | nur Zahlen | mat_fluegel_lack_anthrazit; mat_rahmen_lack_anthrazit |
| lack_grau | da7814 / c7734b / f332e0 | Fab (MetalMat) + eigene Lackfarbe | `LIZENZEN.json` (bunker_tueren/welle4): T_Galvanize Normal/Rauheit; Normal nachgemessen r=0,51 | 2048 px | nur Zahlen | mat_fluegel_aussen; mat_fluegel_innen; mat_fluegel_seite |
| lack_grau_2 | af1891 / c7734b / d73460 | Fab (MetalMat) + eigene Lackfarbe | `LIZENZEN.json` (bunker_tueren/welle4): T_Galvanize Normal/Rauheit; Normal nachgemessen r=0,51 | 2048 px | nur Zahlen | mat_fluegel_aussen; mat_fluegel_innen; mat_fluegel_seite; mat_rahmen_aussen; mat_rahmen_innen; mat_rahmen_seite |
| lack_gruen | 0777ae / 71c7c8 / 4c3eb6 | CC0 | `bunker_tueren/LIZENZEN.json`: polyhaven green_metal_rust | 2048 px | kopiert | mat_fluegel_aussen; mat_fluegel_innen; mat_fluegel_seite |
| panzer_oliv | c9aff5 / f3db6a / 58ac91 | abgeleitet aus Fab | `bunker_tueren/LIZENZEN.json`: aus stahlplatte (T_Galvanize); r=0,54 | 2048 px | nur Zahlen | mat_fluegel_aussen; mat_fluegel_innen; mat_fluegel_seite; mat_rahmen_panzer_oliv |
| r3_alu | c0920d / 8e4641 / b192a5 | unbelegt | R3-Satz aus der Cloud (`tex/_r3`), lokal ohne Erzeugerskript und ohne Quellenliste | 2048 px | nur Zahlen | ls_r3_alu |
| r3_bunkerbeton | 59bc44 / abda83 / 98a997 | unbelegt | in welle4ff nur als "neues Set" genannt (welle_5 `INTEGRATION_FUER_CLAUDE.md` Z.45), ohne Quelle; r=0,24/0,21 zu concrete_wall_008 belegt nichts | 2048 px | nur Zahlen | ls_r3_bunkerbeton |
| r3_gummi | 634e6c / f379e9 / 5497c4 | unbelegt | R3-Satz aus der Cloud (`tex/_r3`), lokal ohne Erzeugerskript und ohne Quellenliste | 2048 px | nur Zahlen | ls_r3_gummi |
| r3_lack_anthrazit | f4efa9 / ea33c7 / bc595f | unbelegt | R3-Satz aus der Cloud (`tex/_r3`), lokal ohne Erzeugerskript und ohne Quellenliste | 2048 px | nur Zahlen | ls_r3_lack_anthrazit |
| r3_lack_weiss | 7a6830 / 08c4fd / bcb87e | unbelegt | R3-Satz aus der Cloud (`tex/_r3`), lokal ohne Erzeugerskript und ohne Quellenliste | 2048 px | nur Zahlen | ls_r3_lack_weiss |
| r3_rost | 5bb6f5 / 15e6a5 / 984584 | unbelegt | R3-Satz aus der Cloud (`tex/_r3`), lokal ohne Erzeugerskript und ohne Quellenliste | 2048 px | nur Zahlen | ls_r3_rost |
| r3_stahl | d60b9b / 41f5f8 / f5c2ec | unbelegt (Fab-Anteil wahrscheinlich) | Normal r=0,62 zu T_Metal2; Set nirgends dokumentiert | 2048 px | nur Zahlen | ls_r3_stahl |
| r3_stahlplatte | b5ddab / 1d079c / 5af7f0 | unbelegt | R3-Satz aus der Cloud (`tex/_r3`), lokal ohne Erzeugerskript und ohne Quellenliste | 2048 px | nur Zahlen | ls_r3_stahlplatte |
| r3_verzinkt | 36d292 / 664d21 / 62290e | unbelegt (Fab-Anteil wahrscheinlich) | Albedo/Normal r=0,63 zu T_Galvanize; Set nirgends dokumentiert | 2048 px | nur Zahlen | ls_r3_verzinkt |
| stahl | 049557 / 384022 / 4dd521 | Fab (MetalMat) | `LIZENZEN.json`: T_Metal2; nachgemessen Albedo r=0,90 | 2048 px | nur Zahlen | mat_fluegel_beschlag; mat_handrad_beschlag; mat_hebel_beschlag; mat_rahmen_beschlag; mat_riegel_beschlag |
| stahl_2 | 2492dc / 384022 / a7d1e2 | Fab (MetalMat) | `LIZENZEN.json`: T_Metal2; nachgemessen Albedo r=0,98 | 2048 px | nur Zahlen | mat_fluegel_beschlag; mat_fluegel_links_beschlag; mat_fluegel_rechts_beschlag; mat_rahmen_beschlag |
| stahlplatte | 448d47 / 72370e / aaaef4 | Fab (MetalMat) + eigene Lackfarbe | `LIZENZEN.json` (bunker_tueren/welle4): T_Galvanize Normal/Rauheit; Normal nachgemessen r=0,60 | 2048 px | nur Zahlen | mat_fluegel_aussen; mat_fluegel_innen; mat_fluegel_seite |
| verzinkt | 31e50b / 55c7c8 / 75f137 | Fab (MetalMat) | `LIZENZEN.json`: T_Galvanize; Albedo r>=0,91 | 2048 px | nur Zahlen | mat_fluegel_verzinkt; mat_handrad_verzinkt; mat_hebel_verzinkt; mat_rahmen_verzinkt; mat_riegel_verzinkt; mat_stange_verzinkt |
| verzinkt_2 | 1ea234 / 55c7c8 / 71f1aa | Fab (MetalMat) | `LIZENZEN.json`: T_Galvanize; Albedo r>=0,91 | 2048 px | nur Zahlen | mat_fluegel_links_verzinkt; mat_fluegel_rechts_verzinkt; mat_fluegel_verzinkt; mat_rahmen_verzinkt |
| warnstreifen | ba424b / 045ae3 / b480f7 | Mischung eigen + Fab | `bunker_tueren/LIZENZEN.json`: Normal aus lack_grau (T_Galvanize); r=0,82 | 2048 px | nur Zahlen | mat_fluegel_warnstreifen; mat_rahmen_warnstreifen |

## Messwerte Albedo (ganzes Bild)

| Satz | mittl. sRGB | Helligkeit | Kontrast (Std) | P5 / P50 / P95 | Rauheit | Metall | Muster cm |
|---|---|---|---|---|---|---|---|
| S2A_Lackdunkel | 31 32 34 | 32 | 6.4 | 19 / 32 / 39 | 0.56 | 0.01 | 39 |
| S2A_Stahl | 145 144 140 | 144 | 12.1 | 117 / 146 / 158 | 0.47 | 0.94 | 39 |
| S2A_Zink | 143 145 151 | 145 | 10.6 | 126 / 146 / 162 | 0.88 | 0.92 | 39 |
| alu | 65 66 67 | 66 | 6.5 | 56 / 66 / 77 | 0.46 | 0.90 | 45 |
| glas (Alpha-Faktor 0.38) | 45 50 48 | 49 | 3.5 | 46 / 46 / 56 | 0.10 | 0.00 | 100 |
| gummi | 19 19 19 | 19 | 1.2 | 17 / 19 / 21 | 0.85 | 0.00 | 101 |
| gummi_2 | 19 19 19 | 19 | 1.2 | 17 / 19 / 21 | 0.85 | 0.00 | 101 |
| holz_zaun | 83 61 43 | 64 | 10.5 | 48 / 65 / 79 | 0.85 | 0.00 | 101 |
| lack_anthrazit | 32 34 33 | 34 | 4.8 | 28 / 34 / 41 | 0.59 | 0.36 | 102 |
| lack_anthrazit_2 | 32 34 33 | 34 | 4.8 | 28 / 34 / 41 | 0.59 | 0.35 | 71 |
| lack_grau | 96 99 98 | 98 | 10.1 | 78 / 101 / 109 | 0.67 | 0.02 | 101 |
| lack_grau_2 | 97 100 99 | 99 | 9.8 | 79 / 102 / 109 | 0.66 | 0.02 | 100 |
| lack_gruen | 40 51 31 | 47 | 4.9 | 40 / 47 / 55 | 0.51 | 0.01 | 101 |
| panzer_oliv | 52 52 37 | 51 | 4.5 | 44 / 51 / 58 | 0.73 | 0.02 | 101 |
| r3_alu | 172 173 177 | 173 | 11.6 | 151 / 175 / 189 | 0.35 | 0.91 | 77 |
| r3_bunkerbeton | 99 96 74 | 95 | 14.7 | 62 / 99 / 109 | 0.76 | 0.00 | 101 |
| r3_gummi | 21 21 21 | 21 | 4.4 | 17 / 20 / 32 | 0.81 | 0.01 | 71 |
| r3_lack_anthrazit | 31 32 34 | 32 | 4.9 | 19 / 33 / 36 | 0.56 | 0.00 | 84 |
| r3_lack_weiss | 194 194 186 | 193 | 12.3 | 173 / 194 / 209 | 0.38 | 0.00 | 100 |
| r3_rost | 89 52 29 | 58 | 16.8 | 32 / 57 / 88 | 0.78 | 0.01 | 62 |
| r3_stahl | 145 144 140 | 144 | 12.0 | 118 / 146 / 158 | 0.30 | 0.94 | 55 |
| r3_stahlplatte | 57 60 53 | 59 | 7.6 | 44 / 60 / 66 | 0.52 | 0.02 | 79 |
| r3_verzinkt | 143 146 151 | 146 | 10.4 | 126 / 146 / 161 | 0.88 | 0.92 | 42 |
| stahl | 69 68 70 | 69 | 5.8 | 59 / 69 / 77 | 0.49 | 1.00 | 85 |
| stahl_2 | 137 137 137 | 137 | 10.5 | 120 / 138 / 153 | 0.46 | 1.00 | 46 |
| stahlplatte | 65 67 52 | 66 | 4.3 | 57 / 66 / 71 | 0.66 | 0.01 | 101 |
| verzinkt | 67 69 68 | 68 | 6.1 | 59 / 69 / 79 | 0.99 | 0.51 | 54 |
| verzinkt_2 | 86 88 87 | 87 | 7.5 | 76 / 88 / 100 | 0.99 | 0.51 | 82 |
| warnstreifen | 55 43 19 | 44 | 25.9 | 12 / 43 / 81 | 0.67 | 0.06 | 101 |
