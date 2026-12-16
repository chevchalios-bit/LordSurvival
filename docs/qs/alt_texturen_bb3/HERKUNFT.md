# Herkunft der Texturen alter Blöcke (BB3)

Stand 16.12.2026, nur Dokumentation (kein Godot-Lauf).

- Herkunft CC0 oder eigen: Texturen liegen unter `docs/qs/alt_texturen_bb3/<id>/` (JPEG, höchstens 1024 px). Fab, Mischungen mit Fab-Anteil und Unbelegtes: keine Pixel, nur Zahlen. Renderausschnitte wurden nicht erzeugt.
- Helligkeit, Kontrast und Perzentile: Rec.709-Luma auf sRGB-Werten 0-255. Rauheit und Metall: Mittel aus ORM-G/B mal Faktor. "Muster cm": Kantenlänge einer Texturkachel, flächengewichtet aus UV gegen Mesh (bei Atlanten: Kantenlänge des Atlas, keine Musterperiode).
- Kfz-Blöcke: gemessen wurden die welle12-GLBs; ihre Dreieckszahlen (21796 / 21664) passen zu `docs/qs/alt_referenz_bb3/masse.txt`. `neue_bloecke.json` verweist auf `res://assets/neue_bloecke/...`, dort fehlen die beiden GLBs in diesem Worktree. Im Hauptordner liegt unter `game/assets/poi_glb/bloecke/` eine ältere Fassung (16932 / 12192 Dreiecke).
- Stufe 2B hat alle welle12-Texturen neu geschrieben; gegenüber der Sicherung weichen sie im Mittel wenig ab (meist <= 2,4/255), deutlich nur `lochblech` (24) und `lack_regalblau` (8). "Bytegleich" meint gleiche Bilddatei wie im genannten anderen Wellen-GLB.


## ls_block_kfz_reifenregal_2x2

Quelle: `I:/LordSurvival/_neue_bloecke/welle12_lore_brauerei_saegewerk_flugplatz_kfz/glb/ls_block_kfz_reifenregal_2x2.glb` (20 Material-Slots, 8 Texturen)

| Material | Datei (GLB-Bilder) | Herkunft | Beleg | Aufl. | Repo | Slots |
|---|---|---|---|---|---|---|
| lack_regalblau | lack_regalblau_albedo / lack_regalblau_normal / lack_regalblau_orm | Fab (MetalMat) + eigene Lackfarbe | welle12 `LIZENZEN.json` | 2048 px | nur Zahlen | mat_regal_aussen, mat_regal_innen, mat_regal_seite |
| stahl | stahl_albedo / stahl_normal / stahl_orm | Fab (MetalMat) | welle4ff `LIZENZEN.json` (T_Metal2), bytegleich | 2048 px | nur Zahlen | mat_regal_beschlag, mat_lkw_reifen_beschlag, mat_pkw_reifen_beschlag |
| lack_anthrazit | lack_anthrazit_albedo / lack_anthrazit_normal / lack_anthrazit_orm | Fab (MetalMat) + eigene Lackfarbe | welle4ff/9 `LIZENZEN.json`, bytegleich | 2048 px | nur Zahlen | mat_regal_lack_anthrazit, mat_pkw_reifen_lack_anthrazit |
| verzinkt | verzinkt_albedo / verzinkt_normal / verzinkt_orm | Fab (MetalMat) | welle4ff/9 `LIZENZEN.json`, bytegleich | 2048 px | nur Zahlen | mat_regal_verzinkt |
| reifen | reifen_albedo / reifen_normal / reifen_orm | eigen | welle12 `LIZENZEN.json`: "prozedural" | 2048 px | kopiert | mat_lkw_reifen_aussen, mat_lkw_reifen_innen, mat_lkw_reifen_seite, mat_pkw_reifen_aussen, mat_pkw_reifen_innen, mat_pkw_reifen_seite |
| alu | alu_albedo / alu_normal / alu_orm | Fab (MetalMat) | welle4ff/9 `LIZENZEN.json`, bytegleich | 2048 px | nur Zahlen | mat_pkw_reifen_alu |
| schild | schild_albedo / schild_normal / schild_orm | eigen | welle12 `LIZENZEN.json`: eigener Schild-Atlas (DejaVu) | 2048 px | kopiert | mat_schilder_aussen, mat_schilder_innen, mat_schilder_seite |
| RS2B_Zink | RS2B_Zink_Albedo / RS2B_Zink_Normal / RS2B_Zink_ORM | unbelegt | in Stufe 2B neu; `remaster_stufe2b_qs` nennt keine Texturquelle | 2048 px | nur Zahlen | RS2B_Zink |

Messwerte Albedo (ganzes Bild):

| Material | mittl. sRGB | Helligkeit | Kontrast (Std) | P5 / P50 / P95 | Rauheit | Metall | Muster cm |
|---|---|---|---|---|---|---|---|
| lack_regalblau | 28 48 82 | 46 | 5.2 | 39 / 46 / 55 | 0.51 | 0.01 | 101 |
| stahl | 137 137 137 | 137 | 10.5 | 120 / 138 / 153 | 0.46 | 1.00 | 61 |
| lack_anthrazit | 32 34 33 | 34 | 4.8 | 28 / 34 / 41 | 0.59 | 0.35 | 61 |
| verzinkt | 86 88 87 | 87 | 7.5 | 76 / 88 / 100 | 0.99 | 0.51 | 75 |
| reifen | 16 16 16 | 16 | 3.8 | 10 / 16 / 23 | 0.90 | 0.00 | 37 |
| alu | 65 66 67 | 66 | 6.5 | 56 / 66 / 77 | 0.46 | 0.90 | 58 |
| schild | 117 111 86 | 111 | 65.5 | 24 / 127 / 198 | 0.65 | 0.00 | 92 |
| RS2B_Zink | 143 145 151 | 145 | 10.6 | 126 / 146 / 162 | 0.88 | 0.92 | 39 |

## ls_block_kfz_werkbank_rollschrank_2x2

Quelle: `I:/LordSurvival/_neue_bloecke/welle12_lore_brauerei_saegewerk_flugplatz_kfz/glb/ls_block_kfz_werkbank_rollschrank_2x2.glb` (50 Material-Slots, 22 Texturen)

| Material | Datei (GLB-Bilder) | Herkunft | Beleg | Aufl. | Repo | Slots |
|---|---|---|---|---|---|---|
| lack_anthrazit | lack_anthrazit_albedo / lack_anthrazit_normal / lack_anthrazit_orm | Fab (MetalMat) + eigene Lackfarbe | welle4ff/9 `LIZENZEN.json`, bytegleich | 2048 px | nur Zahlen | mat_werkbank_lack_anthrazit |
| verzinkt | verzinkt_albedo / verzinkt_normal / verzinkt_orm | Fab (MetalMat) | welle4ff/9 `LIZENZEN.json`, bytegleich | 2048 px | nur Zahlen | mat_werkbank_verzinkt |
| buche | buche_albedo / buche_normal / buche_orm | CC0 | welle12 `LIZENZEN.json`: polyhaven fine_grained_wood, umgef�rbt | 2048 px | kopiert | mat_werkbank_aussen, mat_werkbank_innen, mat_werkbank_seite |
| lochblech | lochblech_albedo / lochblech_normal / lochblech_orm | eigen auf Fab-Basis | welle6 `LIZENZEN.json`: "prozedural auf edelstahl" (edelstahl enth�lt Fab) | 2048 px | nur Zahlen | mat_werkbank_lochblech |
| edelstahl | edelstahl_albedo / edelstahl_normal / edelstahl_orm | eigen + Fab | welle6 `LIZENZEN.json`: prozedural + T_Metal2 | 2048 px | nur Zahlen | mat_werkbank_edelstahl, mat_schublade_1_edelstahl, mat_schublade_2_edelstahl |
| stahl | stahl_albedo / stahl_normal / stahl_orm | Fab (MetalMat) | welle4ff `LIZENZEN.json` (T_Metal2), bytegleich | 2048 px | nur Zahlen | mat_werkbank_beschlag, mat_schraubstock_beschlag, mat_rollschrank_beschlag |
| lack_rot | lack_rot_albedo / lack_rot_normal / lack_rot_orm | Fab (MetalMat) + eigene Lackfarbe | welle4ff/9 `LIZENZEN.json`, bytegleich | 2048 px | nur Zahlen | mat_werkbank_lack_rot, mat_schublade_3_lack_rot |
| lack_gelb | lack_gelb_albedo / lack_gelb_normal / lack_gelb_orm | Fab (MetalMat) + eigene Lackfarbe | welle4ff/9 `LIZENZEN.json`, bytegleich | 2048 px | nur Zahlen | mat_werkbank_lack_gelb, mat_schublade_3_lack_gelb |
| lack_blau | lack_blau_albedo / lack_blau_normal / lack_blau_orm | Fab (MetalMat) + eigene Lackfarbe | welle7 `LIZENZEN.json` (Gruppeneintrag, Bild nicht bytegleich) | 2048 px | nur Zahlen | mat_werkbank_lack_blau, mat_schublade_3_lack_blau |
| lack_gruen | lack_gruen_albedo / lack_gruen_normal / lack_gruen_orm | CC0 | Bild bytegleich mit welle6; welle6 `LIZENZEN.json`: polyhaven green_metal_rust | 2048 px | kopiert | mat_werkbank_lack_gruen |
| holz_innen | holz_innen_albedo / holz_innen_normal / holz_innen_orm | CC0 | Bild bytegleich mit welle7; welle7 `LIZENZEN.json`: polyhaven oak_veneer_01 | 2048 px | kopiert | mat_werkbank_holz_innen |
| kunststoff_weiss | kunststoff_weiss_albedo / kunststoff_weiss_normal / kunststoff_weiss_orm | Fab (MetalMat) + eigene Farbe | welle6/7 `LIZENZEN.json`, bytegleich | 2048 px | nur Zahlen | mat_werkbank_kunststoff_weiss |
| kunststoff_tonne | kunststoff_tonne_albedo / kunststoff_tonne_normal / kunststoff_tonne_orm | Fab (MetalMat) + eigene Farbe | welle6/7 `LIZENZEN.json`, bytegleich | 2048 px | nur Zahlen | mat_werkbank_kunststoff_tonne |
| lack_regalblau | lack_regalblau_albedo / lack_regalblau_normal / lack_regalblau_orm | Fab (MetalMat) + eigene Lackfarbe | welle12 `LIZENZEN.json` | 2048 px | nur Zahlen | mat_schraubstock_aussen, mat_schraubstock_innen, mat_schraubstock_seite |
| lack_werkzeugrot | lack_werkzeugrot_albedo / lack_werkzeugrot_normal / lack_werkzeugrot_orm | Fab (MetalMat) + eigene Lackfarbe | welle12 `LIZENZEN.json` | 2048 px | nur Zahlen | mat_rollschrank_aussen, mat_rollschrank_innen, mat_rollschrank_seite, mat_schublade_1_aussen, mat_schublade_1_innen, mat_schublade_1_seite, mat_schublade_2_aussen, mat_schublade_2_innen, mat_schublade_2_seite, mat_schublade_3_aussen, mat_schublade_3_innen, mat_schublade_3_seite |
| gummi | gummi_albedo / gummi_normal / gummi_orm | CC0 / eigen | bytegleich mit welle4ff; dort "prozedural + Normal/AO polyhaven rust_coarse_01" | 2048 px | kopiert | mat_rollschrank_dichtung, mat_schublade_1_dichtung, mat_schublade_2_dichtung, mat_schublade_3_dichtung |
| alu | alu_albedo / alu_normal / alu_orm | Fab (MetalMat) | welle4ff/9 `LIZENZEN.json`, bytegleich | 2048 px | nur Zahlen | mat_rollschrank_alu, mat_schublade_1_alu, mat_schublade_2_alu, mat_schublade_3_alu |
| schild | schild_albedo / schild_normal / schild_orm | eigen | welle12 `LIZENZEN.json`: eigener Schild-Atlas (DejaVu) | 2048 px | kopiert | mat_rollschrank_schild |
| RS2B_Zink | RS2B_Zink_Albedo / RS2B_Zink_Normal / RS2B_Zink_ORM | unbelegt | in Stufe 2B neu; `remaster_stufe2b_qs` nennt keine Texturquelle | 2048 px | nur Zahlen | RS2B_Zink |
| RS2B_Schwarzgummi | RS2B_Schwarzgummi_Albedo / RS2B_Schwarzgummi_Normal / RS2B_Schwarzgummi_ORM | unbelegt | in Stufe 2B neu; `remaster_stufe2b_qs` nennt keine Texturquelle | 2048 px | nur Zahlen | RS2B_Schwarzgummi |
| RS2B_Lackdunkel | RS2B_Lackdunkel_Albedo / RS2B_Lackdunkel_Normal / RS2B_Lackdunkel_ORM | unbelegt | in Stufe 2B neu; `remaster_stufe2b_qs` nennt keine Texturquelle | 2048 px | nur Zahlen | RS2B_Lackdunkel |
| RS2B_Stahl | RS2B_Stahl_Albedo / RS2B_Stahl_Normal / RS2B_Stahl_ORM | unbelegt | in Stufe 2B neu; `remaster_stufe2b_qs` nennt keine Texturquelle | 2048 px | nur Zahlen | RS2B_Stahl |

Messwerte Albedo (ganzes Bild):

| Material | mittl. sRGB | Helligkeit | Kontrast (Std) | P5 / P50 / P95 | Rauheit | Metall | Muster cm |
|---|---|---|---|---|---|---|---|
| lack_anthrazit | 32 34 33 | 34 | 4.8 | 28 / 34 / 41 | 0.59 | 0.35 | 100 |
| verzinkt | 86 88 87 | 87 | 7.5 | 76 / 88 / 100 | 0.99 | 0.51 | 100 |
| buche | 137 96 62 | 102 | 18.7 | 72 / 103 / 132 | 0.81 | 0.00 | 100 |
| lochblech | 69 69 70 | 69 | 35.9 | 3 / 86 / 96 | 0.69 | 0.37 | 100 |
| edelstahl | 119 119 121 | 119 | 7.3 | 107 / 119 / 131 | 0.46 | 1.00 | 52 |
| stahl | 137 137 137 | 137 | 10.5 | 120 / 138 / 153 | 0.46 | 1.00 | 62 |
| lack_rot | 92 26 20 | 40 | 5.6 | 33 / 39 / 52 | 0.66 | 0.02 | 63 |
| lack_gelb | 135 96 12 | 98 | 10.1 | 80 / 100 / 110 | 0.60 | 0.02 | 71 |
| lack_blau | 16 21 32 | 21 | 8.4 | 14 / 19 / 40 | 0.54 | 0.02 | 71 |
| lack_gruen | 59 73 49 | 68 | 5.6 | 60 / 68 / 77 | 0.50 | 0.01 | 44 |
| holz_innen | 122 90 60 | 95 | 9.4 | 80 / 94 / 110 | 0.54 | 0.01 | 102 |
| kunststoff_weiss | 161 159 147 | 159 | 5.3 | 150 / 159 / 166 | 0.80 | 0.00 | 58 |
| kunststoff_tonne | 28 31 31 | 30 | 1.9 | 27 / 30 / 33 | 0.80 | 0.00 | 100 |
| lack_regalblau | 28 48 82 | 46 | 5.2 | 39 / 46 / 55 | 0.51 | 0.01 | 101 |
| lack_werkzeugrot | 110 20 15 | 39 | 6.2 | 32 / 38 / 49 | 0.48 | 0.02 | 100 |
| gummi | 19 19 19 | 19 | 1.2 | 17 / 19 / 21 | 0.85 | 0.00 | 100 |
| alu | 65 66 67 | 66 | 6.5 | 56 / 66 / 77 | 0.46 | 0.90 | 101 |
| schild | 117 111 86 | 111 | 65.5 | 24 / 127 / 198 | 0.65 | 0.00 | 89 |
| RS2B_Zink | 143 145 151 | 145 | 10.6 | 126 / 146 / 162 | 0.88 | 0.92 | 39 |
| RS2B_Schwarzgummi | 22 21 21 | 21 | 4.6 | 16 / 20 / 32 | 0.81 | 0.01 | 40 |
| RS2B_Lackdunkel | 31 32 34 | 32 | 6.4 | 19 / 32 / 39 | 0.56 | 0.01 | 39 |
| RS2B_Stahl | 145 144 140 | 144 | 12.1 | 117 / 146 / 158 | 0.47 | 0.94 | 39 |

## ls_block_werkbank_rostig_1x1

Quelle: `I:/LordSurvival/_bloecke_katalog/game/assets/neue_bloecke/ls_block_werkbank_rostig_1x1.glb` (1 Material-Slots, 1 Texturen)

| Material | Datei (GLB-Bilder) | Herkunft | Beleg | Aufl. | Repo | Slots |
|---|---|---|---|---|---|---|
| MatID_1 | werkbank_ros_t2 / werkbank_ros_t0 / werkbank_ros_t1 | Fab | `docs/LIZENZEN.md` Z.105 (Rusty_Metal_Workbench); Quelle laut `tools/blockbau/veredelung_cfg.json` | 1024 px | nur Zahlen | MatID_1 |

Messwerte Albedo (ganzes Bild):

| Material | mittl. sRGB | Helligkeit | Kontrast (Std) | P5 / P50 / P95 | Rauheit | Metall | Muster cm |
|---|---|---|---|---|---|---|---|
| MatID_1 | 97 81 69 | 84 | 27.9 | 57 / 74 / 150 | 0.52 | 0.30 | 203 |

## ls_block_hallenleuchte_haengend_1x1

Quelle: `I:/LordSurvival/_bloecke_katalog/game/assets/neue_bloecke/ls_block_hallenleuchte_haengend_1x1.glb` (5 Material-Slots, 5 Texturen)

| Material | Datei (GLB-Bilder) | Herkunft | Beleg | Aufl. | Repo | Slots |
|---|---|---|---|---|---|---|
| ls_lampengehaeuse_schmutz | t095dbba4a / t7cbc0aa6n / t707c8fa0o | eigen | `_schmutz_tex` in `tools/blockbau/p2_ausstattung.py` Z.123-156 (rein numpy) | 512 px | kopiert | ls_lampengehaeuse_schmutz |
| ls_stahl_verzinkt | ta640c98ba / te9e8df7cn / t94041266o | eigen | welle14 `werk/baue_texturen.py` (prozedural); Satz nachgerechnet, mittl. Abw. <= 0,7/255 zur GLB-Albedo | 1024 px | kopiert | ls_stahl_verzinkt |
| ls_fassung_messing | t001d1ab9a / td1e7dc2dn / t814c2905o | eigen | welle14 `werk/baue_texturen.py` (prozedural); Satz nachgerechnet, mittl. Abw. <= 0,7/255 zur GLB-Albedo | 1024 px | kopiert | ls_fassung_messing |
| ls_leuchtstoffroehre | tacb078c1a / td4737fd0n / t9cd540fco | eigen | welle14 `werk/baue_texturen.py` (prozedural); Satz nachgerechnet, mittl. Abw. <= 0,7/255 zur GLB-Albedo | 1024 px | kopiert | ls_leuchtstoffroehre (Faktor [1, 1, 1, 0.9]) |
| ls_lampenglas_schmutz | tf0b70fd1a / t351f1356n / t770892c0o | eigen | `_schmutz_tex` in `tools/blockbau/p2_ausstattung.py` Z.123-156 (rein numpy) | 512 px | kopiert | ls_lampenglas_schmutz (Faktor [1, 1, 1, 0.38]) |

Messwerte Albedo (ganzes Bild):

| Material | mittl. sRGB | Helligkeit | Kontrast (Std) | P5 / P50 / P95 | Rauheit | Metall | Muster cm |
|---|---|---|---|---|---|---|---|
| ls_lampengehaeuse_schmutz | 52 51 52 | 51 | 8.2 | 39 / 50 / 66 | 0.49 | 0.38 | 101 |
| ls_stahl_verzinkt | 82 80 81 | 81 | 5.3 | 71 / 80 / 89 | 0.46 | 0.87 | 104 |
| ls_fassung_messing | 67 59 43 | 60 | 4.2 | 52 / 59 / 66 | 0.46 | 0.87 | 100 |
| ls_leuchtstoffroehre | 185 189 193 | 188 | 0.9 | 188 / 188 / 190 | 0.09 | 0.00 | 99 |
| ls_lampenglas_schmutz | 169 170 158 | 169 | 15.5 | 137 / 171 / 190 | 0.17 | 0.00 | 100 |

## Werkbank rostig: warum weiß

Belegt:
- Die GLB enthält drei eingebettete Bilder (1024 px). Die Albedo (`baseColorTexture`) ist `werkbank_ros_t2`; `t0` ist Normal, `t1` ORM. Ein `baseColorFactor` fehlt (Standard: weiß).
- `.glb.import`: `gltf/embedded_image_handling=1`, Bilder werden also als eigene Dateien neben die GLB gelegt.
- In `game/assets/neue_bloecke/` liegen nur `..._t0.jpg` und `..._t1.jpg` (mit `.import`). `..._t2.jpg` und `..._t2.jpg.import` fehlen.
- In `game/.godot/imported/` gibt es für diesen Block `.ctex` nur für `t0` und `t1`. `_import11.log` (Z.216-217) importiert ebenfalls nur `t0` und `t1`.
- Die Quelle `werkbank_rostig.glb` ist im Hauptordner mit `t0`, `t1` und `t2` importiert.
- `.gitignore` Z.50 ignoriert `game/assets/neue_bloecke/*.jpg`.

Schluss: Die Albedo-Datei wird nicht geladen, weil sie in diesem Worktree nicht vorhanden und nicht importiert ist; übrig bleibt Weiß. Die `.scn` selbst ist komprimiert und wurde nicht ausgelesen.

Unbelegt: warum `t2` nie geschrieben wurde oder verschwunden ist, und ob das alte Spielbild aus genau diesem Import stammt. Vorschlag (nicht ausgeführt, nicht getestet): die GLB neu importieren, sodass `t2` neu extrahiert wird.
