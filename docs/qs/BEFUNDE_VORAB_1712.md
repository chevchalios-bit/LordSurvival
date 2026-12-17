# Vorab-Prüfung: die 1787 Fehler (17.12., Master v19 Kap. 04d)

Lauf: `vorab_pruefung.py game/assets/neue_bloecke` im Worktree, ohne Godot. Summe 1787.

## Kernaussage
- **1417 stammen aus altem BB2/BB3-Stand im Worktree.** Die neuesten Köpfe einzeln geprüft: BB2 (63bf48b6) **0 Fehler**, BB3 (d5ab93f9) **21 Fehler** (nur 'klingt nach Gerät/Behälter ohne station/container').
- Rest: 370 außerhalb von bb2/bb3 (Tabelle unten).
- Die Vermutung 'fehlende masse_m-Automatik bei unseren Wandsets/Fenstern' trifft nicht zu: keine Wandset- oder Fensterfamilie in den Top 10.

## Nach Herkunft

| Herkunft | Fehler |
|---|---|
| bb2 | 757 |
| bb3 | 660 |
| Wurzel/Unterordner nur im Zweig | 348 |
| ungetrackt | 22 |

## Top 10 gesamt (Art + Familie)

| Herkunft | Fehlerart | Familie | Anzahl | Beispiel |
|---|---|---|---|---|
| bb2 | braucht_strom ohne verbrauch_w > 0 | rolltor_alu | 54 | ls_block_rolltor_alu_3x3_hinten |
| bb2 | braucht_strom ohne verbrauch_w > 0 | rolltor_dunkel | 54 | ls_block_rolltor_dunkel_3x3_hinten |
| bb2 | braucht_strom ohne verbrauch_w > 0 | rolltor_industrie | 54 | ls_block_rolltor_industrie_3x3_hinten |
| bb2 | braucht_strom ohne verbrauch_w > 0 | rolltor_stahl | 54 | ls_block_rolltor_stahl_3x3_hinten |
| bb2 | Name-Raster passt nicht (Regel a) | schranke_bahn | 48 | ls_block_schranke_bahn_2x1_hinten: Name 2x1, Modell 2x2 |
| bb2 | Ueberstand > 0,05 m | schranke_bahn | 48 | ls_block_schranke_bahn_2x1_hinten: 0.179 m |
| bb2 | Name-Raster passt nicht (Regel a) | schranke_hand | 36 | ls_block_schranke_hand_2x1_hinten: Name 2x1, Modell 3x2 |
| bb2 | Name-Raster passt nicht (Regel a) | schranke_kontrollpunkt | 36 | ls_block_schranke_kontrollpunkt_2x1_hinten: Name 2x1, Modell 2x2 |
| bb2 | Ueberstand > 0,05 m | schranke_hand | 36 | ls_block_schranke_hand_2x1_hinten: 0.060 m |
| bb2 | Ueberstand > 0,05 m | schranke_kontrollpunkt | 36 | ls_block_schranke_kontrollpunkt_2x1_hinten: 0.060 m |

## Top 10 außerhalb bb2/bb3

| Herkunft | Fehlerart | Familie | Anzahl | Beispiel |
|---|---|---|---|---|
| Wurzel/Unterordner nur im Zweig | braucht_strom ohne verbrauch_w > 0 | rolltor_kasten | 4 | ls_block_rolltor_kasten_3x1 |
| ungetrackt | Name-Raster passt nicht (Regel a) | zaun_hof_metall_ende | 3 | ls_block_zaun_hof_metall_ende_1x2_hinten: Name 1x2, Modell 1x1 |
| ungetrackt | Name-Raster passt nicht (Regel a) | zaun_hof_metall_gerade | 3 | ls_block_zaun_hof_metall_gerade_1x2_hinten: Name 1x2, Modell 1x1 |
| ungetrackt | Name-Raster passt nicht (Regel a) | zaun_industrie_stacheldraht_gerade | 3 | ls_block_zaun_industrie_stacheldraht_gerade_1x2_hinten: Name 1x2, Modell 1x1 |
| Wurzel/Unterordner nur im Zweig | braucht_strom ohne verbrauch_w > 0 | hallentor_feuerwehr | 2 | ls_block_hallentor_feuerwehr_4x4 |
| Wurzel/Unterordner nur im Zweig | braucht_strom ohne verbrauch_w > 0 | hallentor_feuerwehr_verklemmt | 2 | ls_block_hallentor_feuerwehr_4x4_verklemmt |
| Wurzel/Unterordner nur im Zweig | braucht_strom ohne verbrauch_w > 0 | kuehlraum_tuer | 2 | ls_block_kuehlraum_tuer_2x2 |
| Wurzel/Unterordner nur im Zweig | braucht_strom ohne verbrauch_w > 0 | lichterkette_girlande | 2 | ls_block_lichterkette_girlande_3x1 |
| Wurzel/Unterordner nur im Zweig | braucht_strom ohne verbrauch_w > 0 | lichterkette_girlande_defekt | 2 | ls_block_lichterkette_girlande_3x1_defekt |
| Wurzel/Unterordner nur im Zweig | braucht_strom ohne verbrauch_w > 0 | rolltor | 2 | ls_block_rolltor_4x3 |
