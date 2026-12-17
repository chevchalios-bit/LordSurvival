# Index-Einträge ohne Modell (18.12.2026)

Stand: Branch `claude/bloecke-katalog-anmeldung`, Index `game/assets/neue_bloecke/neue_bloecke.json` (5741 Teile; die `zugaenge_*.json` sind vollständig, dort fehlt kein GLB). Geprüft: Existiert `pfad` im Worktree? Quelle `I:\LordSurvival\_neue_bloecke` per Dateiname gesucht. Nichts kopiert, nichts entfernt. Erzeugt per Python-Skript (nur lesend).

**Hinweis:** `QS_LAUF_1812.md` nennt 322 fehlende (296 + 26) für den Index des Lauf-Branchs (`lauf/buendel-1812`, Index mit `--lauf-ersetzen`, 6944 Teile, BB1-Pfade unter `bb1/`). Dieser Branch hat den älteren Index (5741 Teile, Pfade überwiegend im Wurzelordner); deshalb weichen die Zahlen ab: **467 fehlen: 401 zu kopieren (Abschnitt 1), 40 nur Pfadfehler (1a), 26 ohne Quelle (Abschnitt 2).** Die 40 liegen (BB1-Attika/Dachrinne u. a.) im Worktree unter `bb1/...`, der Index zeigt aber noch auf den Wurzelpfad (Pfadfehler, kein Fehlen). Die 26 ohne Quelle sind in beiden Ständen dieselben.

## 1. In I:\LordSurvival\_neue_bloecke vorhanden, noch ins Spielprojekt zu kopieren

**401 Einträge** (Quelle je Unterordner von `_neue_bloecke`):

| Quellordner | Anzahl |
|---|---|
| bunker_tueren/glb | 4 |
| lueckenfueller/glb | 12 |
| remaster_r9_werbetafeln/glb | 33 |
| remaster_spitzbogen_raster/glb | 3 |
| remaster_w14_glas_dichtungen/glb | 4 |
| remaster_w14_vordach_enden/glb | 2 |
| schienen_und_bue/glb | 26 |
| welle10_lore_kirche_gericht_kino/glb | 11 |
| welle11_verteidigung_fallen/glb | 12 |
| welle12_lore_brauerei_saegewerk_flugplatz_kfz/glb | 12 |
| welle13_kirche/glb | 10 |
| welle14_fassade_vordach_markise/glb | 1 |
| welle1_industrie_strasse/glb | 18 |
| welle24_fab3/t5 | 1 |
| welle2_tore_fenster/glb | 12 |
| welle3_animierte_fenster/glb | 10 |
| welle47_tueren_lagen/glb | 141 |
| welle4_animierte_tueren/glb | 16 |
| welle6_rabenmark_spezial/glb | 12 |
| welle7_jva_schule_radio/glb | 12 |
| welle8_base_verteidigung_poi/glb | 12 |
| welle9_stadt_strasse_laden/glb | 11 |
| welle_5/glb | 12 |
| zaeune/glb | 14 |

### 1a. Modell liegt schon im Worktree, Index-Pfad falsch (40) - korrigiert in f09d32ccc (40 Pfadfelder in neue_bloecke.json auf bb1/..., eindeutig, nichts verschoben)
Index-Pfad steht im Wurzelordner, GLB liegt in einem Unterordner (Pfad im Index anpassen statt kopieren).

- 6 x Quelle `I:/LordSurvival/_neue_bloecke/dach_attika_k1/glb`
- 12 x Quelle `I:/LordSurvival/_neue_bloecke/dachrinnen_remaster_k1/fallrohre/glb`
- 15 x Quelle `I:/LordSurvival/_neue_bloecke/dachrinnen_remaster_k1/glb`
- 3 x Quelle `I:/LordSurvival/_neue_bloecke/remaster_w14_glas_dichtungen/glb`
- 1 x Quelle `I:/LordSurvival/_neue_bloecke/remaster_w14_markise_stoff/glb`
- 3 x Quelle `I:/LordSurvival/_neue_bloecke/welle14_fassade_vordach_markise/glb`

## 2. Fehlt überall (26)
Keine GLB im Worktree, in `_neue_bloecke`, im Branch `origin/claude/project-thread-8cqjvh` (bb3/laden hat dort nur gondel, gondel_kopf, wand_* in den vier Zuständen, keine `_umgekippt`) und in keiner anderen Ref; im Anmelde-Branch existiert nur `ls_block_ladenregal_gondel_1x1_umgekippt.glb.import` ohne GLB.

- `ls_block_fass_explosiv_1x1_umgekippt` (bb3/werkstatt/ls_block_fass_explosiv_1x1_umgekippt.glb)
- `ls_block_fass_stahl_1x1_umgekippt` (bb3/werkstatt/ls_block_fass_stahl_1x1_umgekippt.glb)
- `ls_block_gas_tank_klein_1x1_umgekippt` (bb3/werkstatt/ls_block_gas_tank_klein_1x1_umgekippt.glb)
- `ls_block_generator_tragbar_1x1_umgekippt` (bb3/werkstatt/ls_block_generator_tragbar_1x1_umgekippt.glb)
- `ls_block_kanister_gruen_1x1_umgekippt` (bb3/werkstatt/ls_block_kanister_gruen_1x1_umgekippt.glb)
- `ls_block_kanister_kunststoff_1x1_umgekippt` (bb3/werkstatt/ls_block_kanister_kunststoff_1x1_umgekippt.glb)
- `ls_block_kanister_metall_1x1_umgekippt` (bb3/werkstatt/ls_block_kanister_metall_1x1_umgekippt.glb)
- `ls_block_kompressor_alt_1x2_umgekippt` (bb3/werkstatt/ls_block_kompressor_alt_1x2_umgekippt.glb)
- `ls_block_lagerwagen_industrie_2x2_umgekippt` (bb3/werkstatt/ls_block_lagerwagen_industrie_2x2_umgekippt.glb)
- `ls_block_regal_metall_alt_1x1_umgekippt` (bb3/werkstatt/ls_block_regal_metall_alt_1x1_umgekippt.glb)
- `ls_block_regal_stahlrahmen_a_1x2_umgekippt` (bb3/werkstatt/ls_block_regal_stahlrahmen_a_1x2_umgekippt.glb)
- `ls_block_regal_stahlrahmen_b_1x2_umgekippt` (bb3/werkstatt/ls_block_regal_stahlrahmen_b_1x2_umgekippt.glb)
- `ls_block_reifen_alt_1x1_umgekippt` (bb3/werkstatt/ls_block_reifen_alt_1x1_umgekippt.glb)
- `ls_block_sackkarre_1x1_umgekippt` (bb3/werkstatt/ls_block_sackkarre_1x1_umgekippt.glb)
- `ls_block_saeulenbohrmaschine_1x1_umgekippt` (bb3/werkstatt/ls_block_saeulenbohrmaschine_1x1_umgekippt.glb)
- `ls_block_schraubstock_1x1_umgekippt` (bb3/werkstatt/ls_block_schraubstock_1x1_umgekippt.glb)
- `ls_block_schweisswagen_1x1_umgekippt` (bb3/werkstatt/ls_block_schweisswagen_1x1_umgekippt.glb)
- `ls_block_tischbohrmaschine_1x1_umgekippt` (bb3/werkstatt/ls_block_tischbohrmaschine_1x1_umgekippt.glb)
- `ls_block_werkzeugkasten_metall_1x1_umgekippt` (bb3/werkstatt/ls_block_werkzeugkasten_metall_1x1_umgekippt.glb)
- `ls_block_werkzeugkiste_klein_1x1_umgekippt` (bb3/werkstatt/ls_block_werkzeugkiste_klein_1x1_umgekippt.glb)
- `ls_block_werkzeugwagen_gruen_1x1_umgekippt` (bb3/werkstatt/ls_block_werkzeugwagen_gruen_1x1_umgekippt.glb)
- `ls_block_ladenregal_gondel_1x1_umgekippt` (bb3/laden/ls_block_ladenregal_gondel_1x1_umgekippt.glb)
- `ls_block_ladenregal_gondel_kopf_1x1_umgekippt` (bb3/laden/ls_block_ladenregal_gondel_kopf_1x1_umgekippt.glb)
- `ls_block_ladenregal_wand_anthrazit_1x1_umgekippt` (bb3/laden/ls_block_ladenregal_wand_anthrazit_1x1_umgekippt.glb)
- `ls_block_ladenregal_wand_hoch_1x1_umgekippt` (bb3/laden/ls_block_ladenregal_wand_hoch_1x1_umgekippt.glb)
- `ls_block_ladenregal_wand_niedrig_1x1_umgekippt` (bb3/laden/ls_block_ladenregal_wand_niedrig_1x1_umgekippt.glb)

## 3. Zum Entfernen aus dem Index (nur Liste, nichts entfernt)
Lords Regel 16.12. 14:07: keine `_umgekippt`-Blöcke mehr. Alle 26 aus Abschnitt 2 sind `_umgekippt` (21 in `bb3/werkstatt`, 5 in `bb3/laden`) und sollten aus `neue_bloecke.json` entfallen; dazu die verwaiste `.glb.import` `bb3/laden/ls_block_ladenregal_gondel_1x1_umgekippt.glb.import`. Weitere `_umgekippt` im Index: keine (insgesamt 26).

## Anhang: Einzelliste Abschnitt 1 (ID, Index-Pfad, Quelle)

- `bb_block_beton_anker` | `bb_block_beton_anker.glb` | `remaster_r9_werbetafeln/glb/bb_block_beton_anker.glb`
- `bb_block_beton_warnstreifen` | `bb_block_beton_warnstreifen.glb` | `remaster_r9_werbetafeln/glb/bb_block_beton_warnstreifen.glb`
- `bb_block_holz_riegel` | `bb_block_holz_riegel.glb` | `remaster_r9_werbetafeln/glb/bb_block_holz_riegel.glb`
- `bb_block_holz_strebe` | `bb_block_holz_strebe.glb` | `remaster_r9_werbetafeln/glb/bb_block_holz_strebe.glb`
- `bb_block_holz_stuetze` | `bb_block_holz_stuetze.glb` | `remaster_r9_werbetafeln/glb/bb_block_holz_stuetze.glb`
- `bb_block_kaefigleiter` | `bb_block_kaefigleiter.glb` | `remaster_r9_werbetafeln/glb/bb_block_kaefigleiter.glb`
- `bb_block_kaefigleiter_ausstieg` | `bb_block_kaefigleiter_ausstieg.glb` | `remaster_r9_werbetafeln/glb/bb_block_kaefigleiter_ausstieg.glb`
- `bb_block_stahl_fachwerk` | `bb_block_stahl_fachwerk.glb` | `remaster_r9_werbetafeln/glb/bb_block_stahl_fachwerk.glb`
- `bb_block_stahl_itraeger_h` | `bb_block_stahl_itraeger_h.glb` | `remaster_r9_werbetafeln/glb/bb_block_stahl_itraeger_h.glb`
- `bb_block_stahl_itraeger_v` | `bb_block_stahl_itraeger_v.glb` | `remaster_r9_werbetafeln/glb/bb_block_stahl_itraeger_v.glb`
- `bb_block_stahl_monopol` | `bb_block_stahl_monopol.glb` | `remaster_r9_werbetafeln/glb/bb_block_stahl_monopol.glb`
- `bb_block_stahl_monopol_kreuz` | `bb_block_stahl_monopol_kreuz.glb` | `remaster_r9_werbetafeln/glb/bb_block_stahl_monopol_kreuz.glb`
- `bb_block_stahl_strebe` | `bb_block_stahl_strebe.glb` | `remaster_r9_werbetafeln/glb/bb_block_stahl_strebe.glb`
- `bb_block_stahl_strebe_z` | `bb_block_stahl_strebe_z.glb` | `remaster_r9_werbetafeln/glb/bb_block_stahl_strebe_z.glb`
- `bb_block_steg_konsole` | `bb_block_steg_konsole.glb` | `remaster_r9_werbetafeln/glb/bb_block_steg_konsole.glb`
- `bb_block_tafel_holz_ecke_ol` | `bb_block_tafel_holz_ecke_ol.glb` | `remaster_r9_werbetafeln/glb/bb_block_tafel_holz_ecke_ol.glb`
- `bb_block_tafel_holz_ecke_or` | `bb_block_tafel_holz_ecke_or.glb` | `remaster_r9_werbetafeln/glb/bb_block_tafel_holz_ecke_or.glb`
- `bb_block_tafel_holz_ecke_ul` | `bb_block_tafel_holz_ecke_ul.glb` | `remaster_r9_werbetafeln/glb/bb_block_tafel_holz_ecke_ul.glb`
- `bb_block_tafel_holz_ecke_ur` | `bb_block_tafel_holz_ecke_ur.glb` | `remaster_r9_werbetafeln/glb/bb_block_tafel_holz_ecke_ur.glb`
- `bb_block_tafel_holz_rand_l` | `bb_block_tafel_holz_rand_l.glb` | `remaster_r9_werbetafeln/glb/bb_block_tafel_holz_rand_l.glb`
- `bb_block_tafel_holz_rand_o` | `bb_block_tafel_holz_rand_o.glb` | `remaster_r9_werbetafeln/glb/bb_block_tafel_holz_rand_o.glb`
- `bb_block_tafel_holz_rand_r` | `bb_block_tafel_holz_rand_r.glb` | `remaster_r9_werbetafeln/glb/bb_block_tafel_holz_rand_r.glb`
- `bb_block_tafel_holz_rand_u` | `bb_block_tafel_holz_rand_u.glb` | `remaster_r9_werbetafeln/glb/bb_block_tafel_holz_rand_u.glb`
- `bb_block_tafel_stahl_ecke_ol` | `bb_block_tafel_stahl_ecke_ol.glb` | `remaster_r9_werbetafeln/glb/bb_block_tafel_stahl_ecke_ol.glb`
- `bb_block_tafel_stahl_ecke_or` | `bb_block_tafel_stahl_ecke_or.glb` | `remaster_r9_werbetafeln/glb/bb_block_tafel_stahl_ecke_or.glb`
- `bb_block_tafel_stahl_ecke_ul` | `bb_block_tafel_stahl_ecke_ul.glb` | `remaster_r9_werbetafeln/glb/bb_block_tafel_stahl_ecke_ul.glb`
- `bb_block_tafel_stahl_ecke_ur` | `bb_block_tafel_stahl_ecke_ur.glb` | `remaster_r9_werbetafeln/glb/bb_block_tafel_stahl_ecke_ur.glb`
- `bb_block_tafel_stahl_rand_l` | `bb_block_tafel_stahl_rand_l.glb` | `remaster_r9_werbetafeln/glb/bb_block_tafel_stahl_rand_l.glb`
- `bb_block_tafel_stahl_rand_o` | `bb_block_tafel_stahl_rand_o.glb` | `remaster_r9_werbetafeln/glb/bb_block_tafel_stahl_rand_o.glb`
- `bb_block_tafel_stahl_rand_r` | `bb_block_tafel_stahl_rand_r.glb` | `remaster_r9_werbetafeln/glb/bb_block_tafel_stahl_rand_r.glb`
- `bb_block_tafel_stahl_rand_u` | `bb_block_tafel_stahl_rand_u.glb` | `remaster_r9_werbetafeln/glb/bb_block_tafel_stahl_rand_u.glb`
- `bb_block_wartungssteg` | `bb_block_wartungssteg.glb` | `remaster_r9_werbetafeln/glb/bb_block_wartungssteg.glb`
- `bb_block_wartungssteg_lampe` | `bb_block_wartungssteg_lampe.glb` | `remaster_r9_werbetafeln/glb/bb_block_wartungssteg_lampe.glb`
- `ls_block_ablaufrinne_ecke` | `ls_block_ablaufrinne_ecke.glb` | `welle1_industrie_strasse/glb/ls_block_ablaufrinne_ecke.glb`
- `ls_block_ablaufrinne_gerade` | `ls_block_ablaufrinne_gerade.glb` | `welle1_industrie_strasse/glb/ls_block_ablaufrinne_gerade.glb`
- `ls_block_ablaufrinne_t` | `ls_block_ablaufrinne_t.glb` | `welle1_industrie_strasse/glb/ls_block_ablaufrinne_t.glb`
- `ls_block_abschlussprofil_fassade_1x1` | `ls_block_abschlussprofil_fassade_1x1.glb` | `welle14_fassade_vordach_markise/glb/ls_block_abschlussprofil_fassade_1x1.glb`
- `ls_block_ampel_mast_1x3` | `ls_block_ampel_mast_1x3.glb` | `welle9_stadt_strasse_laden/glb/ls_block_ampel_mast_1x3.glb`
- `ls_block_amt_aktenschrank_wand_2x2` | `ls_block_amt_aktenschrank_wand_2x2.glb` | `welle10_lore_kirche_gericht_kino/glb/ls_block_amt_aktenschrank_wand_2x2.glb`
- `ls_block_amt_buergerschalter_2x2` | `ls_block_amt_buergerschalter_2x2.glb` | `welle10_lore_kirche_gericht_kino/glb/ls_block_amt_buergerschalter_2x2.glb`
- `ls_block_bahnuebergang_schranke_2m_1x1` | `ls_block_bahnuebergang_schranke_2m_1x1.glb` | `schienen_und_bue/glb/ls_block_bahnuebergang_schranke_2m_1x1.glb`
- `ls_block_bahnuebergang_schranke_3m_1x1` | `ls_block_bahnuebergang_schranke_3m_1x1.glb` | `schienen_und_bue/glb/ls_block_bahnuebergang_schranke_3m_1x1.glb`
- `ls_block_bahnuebergang_schranke_4m_1x1` | `ls_block_bahnuebergang_schranke_4m_1x1.glb` | `schienen_und_bue/glb/ls_block_bahnuebergang_schranke_4m_1x1.glb`
- `ls_block_balkontuer_doppel_2x2` | `ls_block_balkontuer_doppel_2x2.glb` | `welle_5/glb/ls_block_balkontuer_doppel_2x2.glb`
- `ls_block_balkontuer_glas_1x2` | `ls_block_balkontuer_glas_1x2.glb` | `welle_5/glb/ls_block_balkontuer_glas_1x2.glb`
- `ls_block_baustellen_geruest_2x2` | `ls_block_baustellen_geruest_2x2.glb` | `welle9_stadt_strasse_laden/glb/ls_block_baustellen_geruest_2x2.glb`
- `ls_block_baustellen_schuttrutsche_1x2` | `ls_block_baustellen_schuttrutsche_1x2.glb` | `welle9_stadt_strasse_laden/glb/ls_block_baustellen_schuttrutsche_1x2.glb`
- `ls_block_baustrom_verteiler_1x2` | `ls_block_baustrom_verteiler_1x2.glb` | `welle9_stadt_strasse_laden/glb/ls_block_baustrom_verteiler_1x2.glb`
- `ls_block_boden_falltuer_stahl_2x2` | `ls_block_boden_falltuer_stahl_2x2.glb` | `welle8_base_verteidigung_poi/glb/ls_block_boden_falltuer_stahl_2x2.glb`
- `ls_block_bodenluke_holz_1x1` | `ls_block_bodenluke_holz_1x1.glb` | `welle4_animierte_tueren/glb/ls_block_bodenluke_holz_1x1.glb`
- `ls_block_brauerei_fasslager_2x2` | `ls_block_brauerei_fasslager_2x2.glb` | `welle12_lore_brauerei_saegewerk_flugplatz_kfz/glb/ls_block_brauerei_fasslager_2x2.glb`
- `ls_block_brauerei_sudkessel_2x2` | `ls_block_brauerei_sudkessel_2x2.glb` | `welle12_lore_brauerei_saegewerk_flugplatz_kfz/glb/ls_block_brauerei_sudkessel_2x2.glb`
- `ls_block_briefkasten_anlage_1x1` | `ls_block_briefkasten_anlage_1x1.glb` | `welle_5/glb/ls_block_briefkasten_anlage_1x1.glb`
- `ls_block_briefkasten_paketstation_2x2` | `ls_block_briefkasten_paketstation_2x2.glb` | `welle8_base_verteidigung_poi/glb/ls_block_briefkasten_paketstation_2x2.glb`
- `ls_block_bunker_luke_stahl_1x1` | `ls_block_bunker_luke_stahl_1x1.glb` | `welle4_animierte_tueren/glb/ls_block_bunker_luke_stahl_1x1.glb`
- `ls_block_bunker_panzerschott_2x2` | `ls_block_bunker_panzerschott_2x2.glb` | `bunker_tueren/glb/ls_block_bunker_panzerschott_2x2.glb`
- `ls_block_bunkertor_doppel_3x2` | `ls_block_bunkertor_doppel_3x2.glb` | `bunker_tueren/glb/ls_block_bunkertor_doppel_3x2.glb`
- `ls_block_bunkertor_doppel_3x3` | `ls_block_bunkertor_doppel_3x3.glb` | `bunker_tueren/glb/ls_block_bunkertor_doppel_3x3.glb`
- `ls_block_bunkertuer_doppel_2x2` | `ls_block_bunkertuer_doppel_2x2.glb` | `bunker_tueren/glb/ls_block_bunkertuer_doppel_2x2.glb`
- `ls_block_bushaltestelle_rvb_3x2` | `ls_block_bushaltestelle_rvb_3x2.glb` | `welle9_stadt_strasse_laden/glb/ls_block_bushaltestelle_rvb_3x2.glb`
- `ls_block_dach_oberlicht_klappe_2x1` | `ls_block_dach_oberlicht_klappe_2x1.glb` | `welle6_rabenmark_spezial/glb/ls_block_dach_oberlicht_klappe_2x1.glb`
- `ls_block_dach_solarpanel_2x1` | `ls_block_dach_solarpanel_2x1.glb` | `welle8_base_verteidigung_poi/glb/ls_block_dach_solarpanel_2x1.glb`
- `ls_block_doppeltuer_laden_2x2` | `ls_block_doppeltuer_laden_2x2.glb` | `welle4_animierte_tueren/glb/ls_block_doppeltuer_laden_2x2.glb`
- `ls_block_druckerei_rollendruck_3x2` | `ls_block_druckerei_rollendruck_3x2.glb` | `welle10_lore_kirche_gericht_kino/glb/ls_block_druckerei_rollendruck_3x2.glb`
- `ls_block_elektrozaun_pfosten_1x2` | `ls_block_elektrozaun_pfosten_1x2.glb` | `welle11_verteidigung_fallen/glb/ls_block_elektrozaun_pfosten_1x2.glb`
- `ls_block_fenster_dach_1x1` | `ls_block_fenster_dach_1x1.glb` | `welle3_animierte_fenster/glb/ls_block_fenster_dach_1x1.glb`
- `ls_block_fenster_doppel_2x1` | `ls_block_fenster_doppel_2x1.glb` | `welle3_animierte_fenster/glb/ls_block_fenster_doppel_2x1.glb`
- `ls_block_fenster_drehkipp_1x1` | `ls_block_fenster_drehkipp_1x1.glb` | `welle3_animierte_fenster/glb/ls_block_fenster_drehkipp_1x1.glb`
- `ls_block_fenster_keller_kipp_1x1` | `ls_block_fenster_keller_kipp_1x1.glb` | `welle3_animierte_fenster/glb/ls_block_fenster_keller_kipp_1x1.glb`
- `ls_block_fenster_schiebe_2x1` | `ls_block_fenster_schiebe_2x1.glb` | `welle3_animierte_fenster/glb/ls_block_fenster_schiebe_2x1.glb`
- `ls_block_fenster_vernagelt` | `ls_block_fenster_vernagelt.glb` | `welle2_tore_fenster/glb/ls_block_fenster_vernagelt.glb`
- `ls_block_fensterladen_holz` | `ls_block_fensterladen_holz.glb` | `welle2_tore_fenster/glb/ls_block_fensterladen_holz.glb`
- `ls_block_feuerwehr_hallentor_3x3` | `ls_block_feuerwehr_hallentor_3x3.glb` | `welle6_rabenmark_spezial/glb/ls_block_feuerwehr_hallentor_3x3.glb`
- `ls_block_flugplatz_hangar_schiebetor_4x3` | `ls_block_flugplatz_hangar_schiebetor_4x3.glb` | `welle12_lore_brauerei_saegewerk_flugplatz_kfz/glb/ls_block_flugplatz_hangar_schiebetor_4x3.glb`
- `ls_block_flugplatz_tower_fenster_3x2` | `ls_block_flugplatz_tower_fenster_3x2.glb` | `welle12_lore_brauerei_saegewerk_flugplatz_kfz/glb/ls_block_flugplatz_tower_fenster_3x2.glb`
- `ls_block_flugplatz_windsack_mast_1x3` | `ls_block_flugplatz_windsack_mast_1x3.glb` | `welle12_lore_brauerei_saegewerk_flugplatz_kfz/glb/ls_block_flugplatz_windsack_mast_1x3.glb`
- `ls_block_foerderband_segment_2x2` | `ls_block_foerderband_segment_2x2.glb` | `welle6_rabenmark_spezial/glb/ls_block_foerderband_segment_2x2.glb`
- `ls_block_forst_hochsitz_kanzel_2x2` | `ls_block_forst_hochsitz_kanzel_2x2.glb` | `welle12_lore_brauerei_saegewerk_flugplatz_kfz/glb/ls_block_forst_hochsitz_kanzel_2x2.glb`
- `ls_block_friedhof_mauer_zaun_2x2` | `ls_block_friedhof_mauer_zaun_2x2.glb` | `welle10_lore_kirche_gericht_kino/glb/ls_block_friedhof_mauer_zaun_2x2.glb`
- `ls_block_friedhof_tor_doppel_3x2` | `ls_block_friedhof_tor_doppel_3x2.glb` | `welle10_lore_kirche_gericht_kino/glb/ls_block_friedhof_tor_doppel_3x2.glb`
- `ls_block_funkmast_antenne_2x2` | `ls_block_funkmast_antenne_2x2.glb` | `welle7_jva_schule_radio/glb/ls_block_funkmast_antenne_2x2.glb`
- `ls_block_funkmast_segment_1x2` | `ls_block_funkmast_segment_1x2.glb` | `welle7_jva_schule_radio/glb/ls_block_funkmast_segment_1x2.glb`
- `ls_block_garagentor_schwingtor_3x2` | `ls_block_garagentor_schwingtor_3x2.glb` | `welle_5/glb/ls_block_garagentor_schwingtor_3x2.glb`
- `ls_block_garagentor_sektional_3x2` | `ls_block_garagentor_sektional_3x2.glb` | `welle4_animierte_tueren/glb/ls_block_garagentor_sektional_3x2.glb`
- `ls_block_gasthof_tresen_zapfanlage_3x2` | `ls_block_gasthof_tresen_zapfanlage_3x2.glb` | `welle12_lore_brauerei_saegewerk_flugplatz_kfz/glb/ls_block_gasthof_tresen_zapfanlage_3x2.glb`
- `ls_block_gelaender_stahl_ecke_1x1` | `ls_block_gelaender_stahl_ecke_1x1.glb` | `lueckenfueller/glb/ls_block_gelaender_stahl_ecke_1x1.glb`
- `ls_block_geldautomat_wand_1x2` | `ls_block_geldautomat_wand_1x2.glb` | `welle6_rabenmark_spezial/glb/ls_block_geldautomat_wand_1x2.glb`
- `ls_block_gericht_richterbank_3x2` | `ls_block_gericht_richterbank_3x2.glb` | `welle10_lore_kirche_gericht_kino/glb/ls_block_gericht_richterbank_3x2.glb`
- `ls_block_geschuetzturm_schrot_1x1` | `ls_block_geschuetzturm_schrot_1x1.glb` | `welle11_verteidigung_fallen/glb/ls_block_geschuetzturm_schrot_1x1.glb`
- `ls_block_geschuetzturm_smg_1x1` | `ls_block_geschuetzturm_smg_1x1.glb` | `welle11_verteidigung_fallen/glb/ls_block_geschuetzturm_smg_1x1.glb`
- `ls_block_giebelfeld_holz` | `ls_block_giebelfeld_holz.glb` | `welle2_tore_fenster/glb/ls_block_giebelfeld_holz.glb`
- `ls_block_gitterrost_steg_1x1` | `ls_block_gitterrost_steg_1x1.glb` | `welle8_base_verteidigung_poi/glb/ls_block_gitterrost_steg_1x1.glb`
- `ls_block_gleis_andreaskreuz_1x3` | `ls_block_gleis_andreaskreuz_1x3.glb` | `schienen_und_bue/glb/ls_block_gleis_andreaskreuz_1x3.glb`
- `ls_block_gleis_bahnsteigkante_2x1` | `ls_block_gleis_bahnsteigkante_2x1.glb` | `lueckenfueller/glb/ls_block_gleis_bahnsteigkante_2x1.glb`
- `ls_block_gleis_bahnuebergang_2x1` | `ls_block_gleis_bahnuebergang_2x1.glb` | `schienen_und_bue/glb/ls_block_gleis_bahnuebergang_2x1.glb`
- `ls_block_gleis_bahnuebergang_mitte_2x1` | `ls_block_gleis_bahnuebergang_mitte_2x1.glb` | `schienen_und_bue/glb/ls_block_gleis_bahnuebergang_mitte_2x1.glb`
- `ls_block_gleis_bahnuebergang_rand_2x1` | `ls_block_gleis_bahnuebergang_rand_2x1.glb` | `schienen_und_bue/glb/ls_block_gleis_bahnuebergang_rand_2x1.glb`
- `ls_block_gleis_beschaedigt_2x1` | `ls_block_gleis_beschaedigt_2x1.glb` | `schienen_und_bue/glb/ls_block_gleis_beschaedigt_2x1.glb`
- `ls_block_gleis_beton_bogen45_2x2` | `ls_block_gleis_beton_bogen45_2x2.glb` | `lueckenfueller/glb/ls_block_gleis_beton_bogen45_2x2.glb`
- `ls_block_gleis_beton_gerade_2x1` | `ls_block_gleis_beton_gerade_2x1.glb` | `schienen_und_bue/glb/ls_block_gleis_beton_gerade_2x1.glb`
- `ls_block_gleis_formsignal_1x4` | `ls_block_gleis_formsignal_1x4.glb` | `schienen_und_bue/glb/ls_block_gleis_formsignal_1x4.glb`
- `ls_block_gleis_holz_bogen45_2x2` | `ls_block_gleis_holz_bogen45_2x2.glb` | `schienen_und_bue/glb/ls_block_gleis_holz_bogen45_2x2.glb`
- `ls_block_gleis_holz_gerade_2x1` | `ls_block_gleis_holz_gerade_2x1.glb` | `schienen_und_bue/glb/ls_block_gleis_holz_gerade_2x1.glb`
- `ls_block_gleis_holz_kurve90_3x3` | `ls_block_gleis_holz_kurve90_3x3.glb` | `schienen_und_bue/glb/ls_block_gleis_holz_kurve90_3x3.glb`
- `ls_block_gleis_holz_lang_2x3` | `ls_block_gleis_holz_lang_2x3.glb` | `schienen_und_bue/glb/ls_block_gleis_holz_lang_2x3.glb`
- `ls_block_gleis_kreuzung_2x2` | `ls_block_gleis_kreuzung_2x2.glb` | `schienen_und_bue/glb/ls_block_gleis_kreuzung_2x2.glb`
- `ls_block_gleis_prellbock_2x1` | `ls_block_gleis_prellbock_2x1.glb` | `schienen_und_bue/glb/ls_block_gleis_prellbock_2x1.glb`
- `ls_block_gleis_rampe_2x2` | `ls_block_gleis_rampe_2x2.glb` | `schienen_und_bue/glb/ls_block_gleis_rampe_2x2.glb`
- `ls_block_gleis_weiche_links_3x3` | `ls_block_gleis_weiche_links_3x3.glb` | `schienen_und_bue/glb/ls_block_gleis_weiche_links_3x3.glb`
- `ls_block_gleis_weiche_rechts_3x3` | `ls_block_gleis_weiche_rechts_3x3.glb` | `schienen_und_bue/glb/ls_block_gleis_weiche_rechts_3x3.glb`
- `ls_block_gleis_weichenstellhebel_1x1` | `ls_block_gleis_weichenstellhebel_1x1.glb` | `schienen_und_bue/glb/ls_block_gleis_weichenstellhebel_1x1.glb`
- `ls_block_haustuer_holz_1x2` | `ls_block_haustuer_holz_1x2.glb` | `welle4_animierte_tueren/glb/ls_block_haustuer_holz_1x2.glb`
- `ls_block_hoftor_doppel_3x2` | `ls_block_hoftor_doppel_3x2.glb` | `welle4_animierte_tueren/glb/ls_block_hoftor_doppel_3x2.glb`
- `ls_block_hydrant_oberflur_1x1` | `ls_block_hydrant_oberflur_1x1.glb` | `welle9_stadt_strasse_laden/glb/ls_block_hydrant_oberflur_1x1.glb`
- `ls_block_innentuer_holz_1x2` | `ls_block_innentuer_holz_1x2.glb` | `welle_5/glb/ls_block_innentuer_holz_1x2.glb`
- `ls_block_jalousie_aussen_2x1` | `ls_block_jalousie_aussen_2x1.glb` | `welle3_animierte_fenster/glb/ls_block_jalousie_aussen_2x1.glb`
- `ls_block_jva_gitterwand_2x2` | `ls_block_jva_gitterwand_2x2.glb` | `welle7_jva_schule_radio/glb/ls_block_jva_gitterwand_2x2.glb`
- `ls_block_jva_sicherheitstuer_1x2` | `ls_block_jva_sicherheitstuer_1x2.glb` | `welle7_jva_schule_radio/glb/ls_block_jva_sicherheitstuer_1x2.glb`
- `ls_block_jva_wachturm_fenster_2x2` | `ls_block_jva_wachturm_fenster_2x2.glb` | `welle7_jva_schule_radio/glb/ls_block_jva_wachturm_fenster_2x2.glb`
- `ls_block_kaefigleiter_ausstieg` | `ls_block_kaefigleiter_ausstieg.glb` | `welle1_industrie_strasse/glb/ls_block_kaefigleiter_ausstieg.glb`
- `ls_block_kanaldeckel_rahmen` | `ls_block_kanaldeckel_rahmen.glb` | `welle1_industrie_strasse/glb/ls_block_kanaldeckel_rahmen.glb`
- `ls_block_kellertuer_doppel` | `ls_block_kellertuer_doppel.glb` | `welle2_tore_fenster/glb/ls_block_kellertuer_doppel.glb`
- `ls_block_kellertuer_holz_1x2` | `ls_block_kellertuer_holz_1x2.glb` | `welle_5/glb/ls_block_kellertuer_holz_1x2.glb`
- `ls_block_kfz_pruefgrube_2x1` | `ls_block_kfz_pruefgrube_2x1.glb` | `welle12_lore_brauerei_saegewerk_flugplatz_kfz/glb/ls_block_kfz_pruefgrube_2x1.glb`
- `ls_block_kfz_reifenregal_2x2` | `ls_block_kfz_reifenregal_2x2.glb` | `welle12_lore_brauerei_saegewerk_flugplatz_kfz/glb/ls_block_kfz_reifenregal_2x2.glb`
- `ls_block_kfz_werkbank_rollschrank_2x2` | `ls_block_kfz_werkbank_rollschrank_2x2.glb` | `welle12_lore_brauerei_saegewerk_flugplatz_kfz/glb/ls_block_kfz_werkbank_rollschrank_2x2.glb`
- `ls_block_kino_kassenhaeuschen_2x2` | `ls_block_kino_kassenhaeuschen_2x2.glb` | `welle10_lore_kirche_gericht_kino/glb/ls_block_kino_kassenhaeuschen_2x2.glb`
- `ls_block_kino_schaukasten_wand_2x2` | `ls_block_kino_schaukasten_wand_2x2.glb` | `welle10_lore_kirche_gericht_kino/glb/ls_block_kino_schaukasten_wand_2x2.glb`
- `ls_block_kino_sitzreihe_2x1` | `ls_block_kino_sitzreihe_2x1.glb` | `welle10_lore_kirche_gericht_kino/glb/ls_block_kino_sitzreihe_2x1.glb`
- `ls_block_kirche_altar_3x2` | `ls_block_kirche_altar_3x2.glb` | `welle13_kirche/glb/ls_block_kirche_altar_3x2.glb`
- `ls_block_kirche_beichtstuhl_2x2` | `ls_block_kirche_beichtstuhl_2x2.glb` | `welle13_kirche/glb/ls_block_kirche_beichtstuhl_2x2.glb`
- `ls_block_kirche_buntglas_chor_3x3` | `ls_block_kirche_buntglas_chor_3x3.glb` | `welle13_kirche/glb/ls_block_kirche_buntglas_chor_3x3.glb`
- `ls_block_kirche_buntglas_lanzette_1x3` | `ls_block_kirche_buntglas_lanzette_1x3.glb` | `welle13_kirche/glb/ls_block_kirche_buntglas_lanzette_1x3.glb`
- `ls_block_kirche_buntglas_rosette_3x3` | `ls_block_kirche_buntglas_rosette_3x3.glb` | `welle13_kirche/glb/ls_block_kirche_buntglas_rosette_3x3.glb`
- `ls_block_kirche_buntglas_spitzbogen_2x3` | `ls_block_kirche_buntglas_spitzbogen_2x3.glb` | `remaster_spitzbogen_raster/glb/ls_block_kirche_buntglas_spitzbogen_2x3.glb`
- `ls_block_kirche_eckquader_pfeiler_1x3` | `ls_block_kirche_eckquader_pfeiler_1x3.glb` | `welle13_kirche/glb/ls_block_kirche_eckquader_pfeiler_1x3.glb`
- `ls_block_kirche_glockenstuhl_2x2` | `ls_block_kirche_glockenstuhl_2x2.glb` | `welle10_lore_kirche_gericht_kino/glb/ls_block_kirche_glockenstuhl_2x2.glb`
- `ls_block_kirche_kanzel_2x3` | `ls_block_kirche_kanzel_2x3.glb` | `welle13_kirche/glb/ls_block_kirche_kanzel_2x3.glb`
- `ls_block_kirche_kirchenbank_2x1` | `ls_block_kirche_kirchenbank_2x1.glb` | `welle13_kirche/glb/ls_block_kirche_kirchenbank_2x1.glb`
- `ls_block_kirche_ornament_fries_2x1` | `ls_block_kirche_ornament_fries_2x1.glb` | `welle13_kirche/glb/ls_block_kirche_ornament_fries_2x1.glb`
- `ls_block_kirche_portal_doppel_2x3` | `ls_block_kirche_portal_doppel_2x3.glb` | `welle10_lore_kirche_gericht_kino/glb/ls_block_kirche_portal_doppel_2x3.glb`
- `ls_block_kirche_spitzbogen_fenster_2x3` | `ls_block_kirche_spitzbogen_fenster_2x3.glb` | `remaster_spitzbogen_raster/glb/ls_block_kirche_spitzbogen_fenster_2x3.glb`
- `ls_block_kirche_strebepfeiler_fiale_1x3` | `ls_block_kirche_strebepfeiler_fiale_1x3.glb` | `remaster_spitzbogen_raster/glb/ls_block_kirche_strebepfeiler_fiale_1x3.glb`
- `ls_block_kirche_wasserspeier_rabe_1x1` | `ls_block_kirche_wasserspeier_rabe_1x1.glb` | `welle13_kirche/glb/ls_block_kirche_wasserspeier_rabe_1x1.glb`
- `ls_block_klappladen_doppel_2x1` | `ls_block_klappladen_doppel_2x1.glb` | `welle_5/glb/ls_block_klappladen_doppel_2x1.glb`
- `ls_block_klima_aussengeraet_1x1` | `ls_block_klima_aussengeraet_1x1.glb` | `welle8_base_verteidigung_poi/glb/ls_block_klima_aussengeraet_1x1.glb`
- `ls_block_klingenfalle_3x1` | `ls_block_klingenfalle_3x1.glb` | `welle11_verteidigung_fallen/glb/ls_block_klingenfalle_3x1.glb`
- `ls_block_klinik_trennwand_glas_2x2` | `ls_block_klinik_trennwand_glas_2x2.glb` | `welle8_base_verteidigung_poi/glb/ls_block_klinik_trennwand_glas_2x2.glb`
- `ls_block_kontrollpunkt_schlagbaum_3x2` | `ls_block_kontrollpunkt_schlagbaum_3x2.glb` | `welle7_jva_schule_radio/glb/ls_block_kontrollpunkt_schlagbaum_3x2.glb`
- `ls_block_kontrollpunkt_sperre_2x1` | `ls_block_kontrollpunkt_sperre_2x1.glb` | `welle7_jva_schule_radio/glb/ls_block_kontrollpunkt_sperre_2x1.glb`
- `ls_block_kragarm_konsole` | `ls_block_kragarm_konsole.glb` | `welle1_industrie_strasse/glb/ls_block_kragarm_konsole.glb`
- `ls_block_laden_schaufenster_2x2` | `ls_block_laden_schaufenster_2x2.glb` | `welle9_stadt_strasse_laden/glb/ls_block_laden_schaufenster_2x2.glb`
- `ls_block_laderampe_ueberladebruecke_2x1` | `ls_block_laderampe_ueberladebruecke_2x1.glb` | `welle6_rabenmark_spezial/glb/ls_block_laderampe_ueberladebruecke_2x1.glb`
- `ls_block_laufsteg_durchstieg` | `ls_block_laufsteg_durchstieg.glb` | `welle1_industrie_strasse/glb/ls_block_laufsteg_durchstieg.glb`
- `ls_block_leitplanke_bogen` | `ls_block_leitplanke_bogen.glb` | `welle1_industrie_strasse/glb/ls_block_leitplanke_bogen.glb`
- `ls_block_leitplanke_ende` | `ls_block_leitplanke_ende.glb` | `welle1_industrie_strasse/glb/ls_block_leitplanke_ende.glb`
- `ls_block_lorenschiene_gerade_1x1` | `ls_block_lorenschiene_gerade_1x1.glb` | `schienen_und_bue/glb/ls_block_lorenschiene_gerade_1x1.glb`
- `ls_block_lorenschiene_kreuzung_1x1` | `ls_block_lorenschiene_kreuzung_1x1.glb` | `lueckenfueller/glb/ls_block_lorenschiene_kreuzung_1x1.glb`
- `ls_block_lorenschiene_kurve90_1x1` | `ls_block_lorenschiene_kurve90_1x1.glb` | `schienen_und_bue/glb/ls_block_lorenschiene_kurve90_1x1.glb`
- `ls_block_lorenschiene_prellbock_1x1` | `ls_block_lorenschiene_prellbock_1x1.glb` | `schienen_und_bue/glb/ls_block_lorenschiene_prellbock_1x1.glb`
- `ls_block_lorenschiene_rampe_1x2` | `ls_block_lorenschiene_rampe_1x2.glb` | `lueckenfueller/glb/ls_block_lorenschiene_rampe_1x2.glb`
- `ls_block_lorenschiene_weiche_links_2x2` | `ls_block_lorenschiene_weiche_links_2x2.glb` | `schienen_und_bue/glb/ls_block_lorenschiene_weiche_links_2x2.glb`
- `ls_block_lorenschiene_weiche_rechts_2x2` | `ls_block_lorenschiene_weiche_rechts_2x2.glb` | `schienen_und_bue/glb/ls_block_lorenschiene_weiche_rechts_2x2.glb`
- `ls_block_lueftung_bogen` | `ls_block_lueftung_bogen.glb` | `welle1_industrie_strasse/glb/ls_block_lueftung_bogen.glb`
- `ls_block_lueftung_ende` | `ls_block_lueftung_ende.glb` | `welle1_industrie_strasse/glb/ls_block_lueftung_ende.glb`
- `ls_block_lueftung_gerade` | `ls_block_lueftung_gerade.glb` | `welle1_industrie_strasse/glb/ls_block_lueftung_gerade.glb`
- `ls_block_lueftungskanal_tstueck_1x1` | `ls_block_lueftungskanal_tstueck_1x1.glb` | `lueckenfueller/glb/ls_block_lueftungskanal_tstueck_1x1.glb`
- `ls_block_lueftungsklappe_wand_1x1` | `ls_block_lueftungsklappe_wand_1x1.glb` | `welle_5/glb/ls_block_lueftungsklappe_wand_1x1.glb`
- `ls_block_markise_laden` | `ls_block_markise_laden.glb` | `welle2_tore_fenster/glb/ls_block_markise_laden.glb`
- `ls_block_markise_laden_3x1` | `ls_block_markise_laden_3x1.glb` | `welle_5/glb/ls_block_markise_laden_3x1.glb`
- `ls_block_muellcontainer_gross_2x1` | `ls_block_muellcontainer_gross_2x1.glb` | `welle9_stadt_strasse_laden/glb/ls_block_muellcontainer_gross_2x1.glb`
- `ls_block_muelltonnenbox_doppel_2x1` | `ls_block_muelltonnenbox_doppel_2x1.glb` | `welle_5/glb/ls_block_muelltonnenbox_doppel_2x1.glb`
- `ls_block_natodraht_rolle_1x1` | `ls_block_natodraht_rolle_1x1.glb` | `welle11_verteidigung_fallen/glb/ls_block_natodraht_rolle_1x1.glb`
- `ls_block_notleiter_rueckenschutz_1x2` | `ls_block_notleiter_rueckenschutz_1x2.glb` | `welle6_rabenmark_spezial/glb/ls_block_notleiter_rueckenschutz_1x2.glb`
- `ls_block_panzer_schiessscharte_2x2` | `ls_block_panzer_schiessscharte_2x2.glb` | `welle11_verteidigung_fallen/glb/ls_block_panzer_schiessscharte_2x2.glb`
- `ls_block_panzerglas_rahmen` | `ls_block_panzerglas_rahmen.glb` | `welle2_tore_fenster/glb/ls_block_panzerglas_rahmen.glb`
- `ls_block_parkschein_automat_1x2` | `ls_block_parkschein_automat_1x2.glb` | `welle9_stadt_strasse_laden/glb/ls_block_parkschein_automat_1x2.glb`
- `ls_block_pfeilfalle_wand_1x1` | `ls_block_pfeilfalle_wand_1x1.glb` | `welle11_verteidigung_fallen/glb/ls_block_pfeilfalle_wand_1x1.glb`
- `ls_block_polizei_zellentuer_1x2` | `ls_block_polizei_zellentuer_1x2.glb` | `welle6_rabenmark_spezial/glb/ls_block_polizei_zellentuer_1x2.glb`
- `ls_block_rohr_bogen` | `ls_block_rohr_bogen.glb` | `welle1_industrie_strasse/glb/ls_block_rohr_bogen.glb`
- `ls_block_rohr_flansch` | `ls_block_rohr_flansch.glb` | `welle1_industrie_strasse/glb/ls_block_rohr_flansch.glb`
- `ls_block_rohr_industrie_tstueck_1x1` | `ls_block_rohr_industrie_tstueck_1x1.glb` | `lueckenfueller/glb/ls_block_rohr_industrie_tstueck_1x1.glb`
- `ls_block_rohr_kappe` | `ls_block_rohr_kappe.glb` | `welle1_industrie_strasse/glb/ls_block_rohr_kappe.glb`
- `ls_block_rohr_t_stueck` | `ls_block_rohr_t_stueck.glb` | `welle1_industrie_strasse/glb/ls_block_rohr_t_stueck.glb`
- `ls_block_rollladen_1x1` | `ls_block_rollladen_1x1.glb` | `welle3_animierte_fenster/glb/ls_block_rollladen_1x1.glb`
- `ls_block_rollladen_2x1` | `ls_block_rollladen_2x1.glb` | `welle3_animierte_fenster/glb/ls_block_rollladen_2x1.glb`
- `ls_block_rollladen_sicherheit_2x2` | `ls_block_rollladen_sicherheit_2x2.glb` | `welle3_animierte_fenster/glb/ls_block_rollladen_sicherheit_2x2.glb`
- `ls_block_rollladen_tuer_1x2` | `ls_block_rollladen_tuer_1x2.glb` | `welle3_animierte_fenster/glb/ls_block_rollladen_tuer_1x2.glb`
- `ls_block_rolltor_3x3` | `ls_block_rolltor_3x3.glb` | `welle2_tore_fenster/glb/ls_block_rolltor_3x3.glb`
- `ls_block_rolltor_5x4` | `ls_block_rolltor_5x4.glb` | `welle2_tore_fenster/glb/ls_block_rolltor_5x4.glb`
- `ls_block_saegewerk_gatter_3x2` | `ls_block_saegewerk_gatter_3x2.glb` | `welle12_lore_brauerei_saegewerk_flugplatz_kfz/glb/ls_block_saegewerk_gatter_3x2.glb`
- `ls_block_saegewerk_holzstapel_2x2` | `ls_block_saegewerk_holzstapel_2x2.glb` | `welle12_lore_brauerei_saegewerk_flugplatz_kfz/glb/ls_block_saegewerk_holzstapel_2x2.glb`
- `ls_block_sandsack_barrikade_2x1` | `ls_block_sandsack_barrikade_2x1.glb` | `welle8_base_verteidigung_poi/glb/ls_block_sandsack_barrikade_2x1.glb`
- `ls_block_schalter_panzerglas_2x1` | `ls_block_schalter_panzerglas_2x1.glb` | `welle6_rabenmark_spezial/glb/ls_block_schalter_panzerglas_2x1.glb`
- `ls_block_schaufenster_ecke_1x2` | `ls_block_schaufenster_ecke_1x2.glb` | `remaster_w14_glas_dichtungen/glb/ls_block_schaufenster_ecke_1x2.glb`
- `ls_block_scherengitter` | `ls_block_scherengitter.glb` | `welle2_tore_fenster/glb/ls_block_scherengitter.glb`
- `ls_block_scheunentor_doppel_3x3` | `ls_block_scheunentor_doppel_3x3.glb` | `welle4_animierte_tueren/glb/ls_block_scheunentor_doppel_3x3.glb`
- `ls_block_schiebetor_werkstatt_3x3` | `ls_block_schiebetor_werkstatt_3x3.glb` | `welle4_animierte_tueren/glb/ls_block_schiebetor_werkstatt_3x3.glb`
- `ls_block_schiebetuer_automatik_2x2` | `ls_block_schiebetuer_automatik_2x2.glb` | `welle6_rabenmark_spezial/glb/ls_block_schiebetuer_automatik_2x2.glb`
- `ls_block_schranke_komplett_4x1` | `ls_block_schranke_komplett_4x1.glb` | `welle4_animierte_tueren/glb/ls_block_schranke_komplett_4x1.glb`
- `ls_block_schranke_sockel` | `ls_block_schranke_sockel.glb` | `welle1_industrie_strasse/glb/ls_block_schranke_sockel.glb`
- `ls_block_schule_spindwand_2x2` | `ls_block_schule_spindwand_2x2.glb` | `welle7_jva_schule_radio/glb/ls_block_schule_spindwand_2x2.glb`
- `ls_block_schule_tafelwand_3x2` | `ls_block_schule_tafelwand_3x2.glb` | `welle7_jva_schule_radio/glb/ls_block_schule_tafelwand_3x2.glb`
- `ls_block_sicherheitstuer_bunker_1x2` | `ls_block_sicherheitstuer_bunker_1x2.glb` | `welle_5/glb/ls_block_sicherheitstuer_bunker_1x2.glb`
- `ls_block_silo_trichter_2x2` | `ls_block_silo_trichter_2x2.glb` | `welle7_jva_schule_radio/glb/ls_block_silo_trichter_2x2.glb`
- `ls_block_sirene_mast_1x2` | `ls_block_sirene_mast_1x2.glb` | `welle6_rabenmark_spezial/glb/ls_block_sirene_mast_1x2.glb`
- `ls_block_spikes_holz_1x1` | `ls_block_spikes_holz_1x1.glb` | `welle11_verteidigung_fallen/glb/ls_block_spikes_holz_1x1.glb`
- `ls_block_spikes_metall_1x1` | `ls_block_spikes_metall_1x1.glb` | `welle11_verteidigung_fallen/glb/ls_block_spikes_metall_1x1.glb`
- `ls_block_spikes_stahl_1x1` | `ls_block_spikes_stahl_1x1.glb` | `welle11_verteidigung_fallen/glb/ls_block_spikes_stahl_1x1.glb`
- `ls_block_spind_blech_1x1` | `ls_block_spind_blech_1x1.glb` | `welle24_fab3/t5/ls_block_spind_blech_1x1.glb`
- `ls_block_sprengmine_boden_1x1` | `ls_block_sprengmine_boden_1x1.glb` | `welle11_verteidigung_fallen/glb/ls_block_sprengmine_boden_1x1.glb`
- `ls_block_stacheldraht_spanischer_reiter_2x1` | `ls_block_stacheldraht_spanischer_reiter_2x1.glb` | `welle8_base_verteidigung_poi/glb/ls_block_stacheldraht_spanischer_reiter_2x1.glb`
- `ls_block_stacheldrahtrolle` | `ls_block_stacheldrahtrolle.glb` | `welle1_industrie_strasse/glb/ls_block_stacheldrahtrolle.glb`
- `ls_block_stacheldrahtzaun_1x1` | `ls_block_stacheldrahtzaun_1x1.glb` | `welle11_verteidigung_fallen/glb/ls_block_stacheldrahtzaun_1x1.glb`
- `ls_block_stahltreppe_industrie_1x1` | `ls_block_stahltreppe_industrie_1x1.glb` | `welle8_base_verteidigung_poi/glb/ls_block_stahltreppe_industrie_1x1.glb`
- `ls_block_stahltuer_industrie_1x2` | `ls_block_stahltuer_industrie_1x2.glb` | `welle4_animierte_tueren/glb/ls_block_stahltuer_industrie_1x2.glb`
- `ls_block_strasse_bahnuebergang_rampe_1x1` | `ls_block_strasse_bahnuebergang_rampe_1x1.glb` | `schienen_und_bue/glb/ls_block_strasse_bahnuebergang_rampe_1x1.glb`
- `ls_block_studio_schallwand_2x2` | `ls_block_studio_schallwand_2x2.glb` | `welle7_jva_schule_radio/glb/ls_block_studio_schallwand_2x2.glb`
- `ls_block_supermarkt_kuehlregal_2x2` | `ls_block_supermarkt_kuehlregal_2x2.glb` | `welle9_stadt_strasse_laden/glb/ls_block_supermarkt_kuehlregal_2x2.glb`
- `ls_block_tankstelle_zapfsaeule_1x2` | `ls_block_tankstelle_zapfsaeule_1x2.glb` | `welle8_base_verteidigung_poi/glb/ls_block_tankstelle_zapfsaeule_1x2.glb`
- `ls_block_telefonzelle_rabenpost_1x2` | `ls_block_telefonzelle_rabenpost_1x2.glb` | `welle9_stadt_strasse_laden/glb/ls_block_telefonzelle_rabenpost_1x2.glb`
- `ls_block_trafo_schaltanlage_1x2` | `ls_block_trafo_schaltanlage_1x2.glb` | `welle6_rabenmark_spezial/glb/ls_block_trafo_schaltanlage_1x2.glb`
- `ls_block_tresor_schliessfach_1x2` | `ls_block_tresor_schliessfach_1x2.glb` | `welle6_rabenmark_spezial/glb/ls_block_tresor_schliessfach_1x2.glb`
- `ls_block_tresortuer` | `ls_block_tresortuer.glb` | `welle2_tore_fenster/glb/ls_block_tresortuer.glb`
- `ls_block_vordach_stahl_ecke_1x1` | `ls_block_vordach_stahl_ecke_1x1.glb` | `remaster_w14_glas_dichtungen/glb/ls_block_vordach_stahl_ecke_1x1.glb`
- `ls_block_vordach_stahl_ende_1x1` | `ls_block_vordach_stahl_ende_1x1.glb` | `remaster_w14_glas_dichtungen/glb/ls_block_vordach_stahl_ende_1x1.glb`
- `ls_block_vordach_stahl_ende_1x1_links` | `ls_block_vordach_stahl_ende_1x1_links.glb` | `remaster_w14_vordach_enden/glb/ls_block_vordach_stahl_ende_1x1_links.glb`
- `ls_block_vordach_stahl_ende_1x1_rechts` | `ls_block_vordach_stahl_ende_1x1_rechts.glb` | `remaster_w14_vordach_enden/glb/ls_block_vordach_stahl_ende_1x1_rechts.glb`
- `ls_block_vordach_stahl_gerade_3x1` | `ls_block_vordach_stahl_gerade_3x1.glb` | `remaster_w14_glas_dichtungen/glb/ls_block_vordach_stahl_gerade_3x1.glb`
- `ls_block_wartungsklappe_wand_1x1` | `ls_block_wartungsklappe_wand_1x1.glb` | `welle_5/glb/ls_block_wartungsklappe_wand_1x1.glb`
- `ls_block_wasserwerk_schieber_2x2` | `ls_block_wasserwerk_schieber_2x2.glb` | `welle7_jva_schule_radio/glb/ls_block_wasserwerk_schieber_2x2.glb`
- `ls_block_werkstatt_hebebuehne_3x2` | `ls_block_werkstatt_hebebuehne_3x2.glb` | `welle8_base_verteidigung_poi/glb/ls_block_werkstatt_hebebuehne_3x2.glb`
- `ls_block_zaun_hof_metall_ecke_1x2` | `ls_block_zaun_hof_metall_ecke_1x2.glb` | `zaeune/glb/ls_block_zaun_hof_metall_ecke_1x2.glb`
- `ls_block_zaun_hof_metall_ende_1x2` | `ls_block_zaun_hof_metall_ende_1x2.glb` | `zaeune/glb/ls_block_zaun_hof_metall_ende_1x2.glb`
- `ls_block_zaun_hof_metall_gerade_1x2` | `ls_block_zaun_hof_metall_gerade_1x2.glb` | `zaeune/glb/ls_block_zaun_hof_metall_gerade_1x2.glb`
- `ls_block_zaun_holz_ecke_1x1` | `ls_block_zaun_holz_ecke_1x1.glb` | `zaeune/glb/ls_block_zaun_holz_ecke_1x1.glb`
- `ls_block_zaun_holz_ende_1x1` | `ls_block_zaun_holz_ende_1x1.glb` | `zaeune/glb/ls_block_zaun_holz_ende_1x1.glb`
- `ls_block_zaun_holz_gerade_1x1` | `ls_block_zaun_holz_gerade_1x1.glb` | `zaeune/glb/ls_block_zaun_holz_gerade_1x1.glb`
- `ls_block_zaun_industrie_2m_ecke_1x2` | `ls_block_zaun_industrie_2m_ecke_1x2.glb` | `lueckenfueller/glb/ls_block_zaun_industrie_2m_ecke_1x2.glb`
- `ls_block_zaun_industrie_2m_ende_1x2` | `ls_block_zaun_industrie_2m_ende_1x2.glb` | `lueckenfueller/glb/ls_block_zaun_industrie_2m_ende_1x2.glb`
- `ls_block_zaun_industrie_stacheldraht_ecke_1x2` | `ls_block_zaun_industrie_stacheldraht_ecke_1x2.glb` | `zaeune/glb/ls_block_zaun_industrie_stacheldraht_ecke_1x2.glb`
- `ls_block_zaun_industrie_stacheldraht_gerade_1x2` | `ls_block_zaun_industrie_stacheldraht_gerade_1x2.glb` | `zaeune/glb/ls_block_zaun_industrie_stacheldraht_gerade_1x2.glb`
- `ls_block_zaun_maschendraht_ecke_1x1` | `ls_block_zaun_maschendraht_ecke_1x1.glb` | `zaeune/glb/ls_block_zaun_maschendraht_ecke_1x1.glb`
- `ls_block_zaun_maschendraht_ende_1x1` | `ls_block_zaun_maschendraht_ende_1x1.glb` | `zaeune/glb/ls_block_zaun_maschendraht_ende_1x1.glb`
- `ls_block_zaun_maschendraht_gerade_1x1` | `ls_block_zaun_maschendraht_gerade_1x1.glb` | `zaeune/glb/ls_block_zaun_maschendraht_gerade_1x1.glb`
- `ls_block_zaun_metall_ecke_1x1` | `ls_block_zaun_metall_ecke_1x1.glb` | `zaeune/glb/ls_block_zaun_metall_ecke_1x1.glb`
- `ls_block_zaun_metall_ende_1x1` | `ls_block_zaun_metall_ende_1x1.glb` | `zaeune/glb/ls_block_zaun_metall_ende_1x1.glb`
- `ls_block_zaun_metall_gerade_1x1` | `ls_block_zaun_metall_gerade_1x1.glb` | `zaeune/glb/ls_block_zaun_metall_gerade_1x1.glb`
- `ls_block_zaun_metall_hof_2m_ecke_1x2` | `ls_block_zaun_metall_hof_2m_ecke_1x2.glb` | `lueckenfueller/glb/ls_block_zaun_metall_hof_2m_ecke_1x2.glb`
- `ls_block_zaun_metall_hof_2m_ende_1x2` | `ls_block_zaun_metall_hof_2m_ende_1x2.glb` | `lueckenfueller/glb/ls_block_zaun_metall_hof_2m_ende_1x2.glb`
- `ls_block_zaun_uebergang_1m_2m_1x2` | `ls_block_zaun_uebergang_1m_2m_1x2.glb` | `lueckenfueller/glb/ls_block_zaun_uebergang_1m_2m_1x2.glb`
- `ls_block_zauntor_holz_1x1` | `ls_block_zauntor_holz_1x1.glb` | `welle4_animierte_tueren/glb/ls_block_zauntor_holz_1x1.glb`
- `ls_block_zauntor_holz_2x1` | `ls_block_zauntor_holz_2x1.glb` | `welle4_animierte_tueren/glb/ls_block_zauntor_holz_2x1.glb`
- `ls_block_zauntor_maschendraht_1x1` | `ls_block_zauntor_maschendraht_1x1.glb` | `welle4_animierte_tueren/glb/ls_block_zauntor_maschendraht_1x1.glb`
- `ls_block_zauntor_maschendraht_2x1` | `ls_block_zauntor_maschendraht_2x1.glb` | `welle4_animierte_tueren/glb/ls_block_zauntor_maschendraht_2x1.glb`
- `ls_block_zauntor_metall_1x1` | `ls_block_zauntor_metall_1x1.glb` | `welle4_animierte_tueren/glb/ls_block_zauntor_metall_1x1.glb`
- `ls_block_zauntor_metall_2x1` | `ls_block_zauntor_metall_2x1.glb` | `welle4_animierte_tueren/glb/ls_block_zauntor_metall_2x1.glb`
- `ls_block_zellentuer` | `ls_block_zellentuer.glb` | `welle2_tore_fenster/glb/ls_block_zellentuer.glb`
- `ls_block_zugbruecke_base_3x3` | `ls_block_zugbruecke_base_3x3.glb` | `welle8_base_verteidigung_poi/glb/ls_block_zugbruecke_base_3x3.glb`
- `ls_block_zugbruecke_rahmen` | `ls_block_zugbruecke_rahmen.glb` | `welle2_tore_fenster/glb/ls_block_zugbruecke_rahmen.glb`
- `ls_block_bahnuebergang_schranke_2m_1x1_mitte` | `ls_block_bahnuebergang_schranke_2m_1x1_mitte.glb` | `welle47_tueren_lagen/glb/ls_block_bahnuebergang_schranke_2m_1x1_mitte.glb`
- `ls_block_bahnuebergang_schranke_2m_1x1_vorn` | `ls_block_bahnuebergang_schranke_2m_1x1_vorn.glb` | `welle47_tueren_lagen/glb/ls_block_bahnuebergang_schranke_2m_1x1_vorn.glb`
- `ls_block_bahnuebergang_schranke_2m_1x1_hinten` | `ls_block_bahnuebergang_schranke_2m_1x1_hinten.glb` | `welle47_tueren_lagen/glb/ls_block_bahnuebergang_schranke_2m_1x1_hinten.glb`
- `ls_block_bahnuebergang_schranke_3m_1x1_mitte` | `ls_block_bahnuebergang_schranke_3m_1x1_mitte.glb` | `welle47_tueren_lagen/glb/ls_block_bahnuebergang_schranke_3m_1x1_mitte.glb`
- `ls_block_bahnuebergang_schranke_3m_1x1_vorn` | `ls_block_bahnuebergang_schranke_3m_1x1_vorn.glb` | `welle47_tueren_lagen/glb/ls_block_bahnuebergang_schranke_3m_1x1_vorn.glb`
- `ls_block_bahnuebergang_schranke_3m_1x1_hinten` | `ls_block_bahnuebergang_schranke_3m_1x1_hinten.glb` | `welle47_tueren_lagen/glb/ls_block_bahnuebergang_schranke_3m_1x1_hinten.glb`
- `ls_block_bahnuebergang_schranke_4m_1x1_mitte` | `ls_block_bahnuebergang_schranke_4m_1x1_mitte.glb` | `welle47_tueren_lagen/glb/ls_block_bahnuebergang_schranke_4m_1x1_mitte.glb`
- `ls_block_bahnuebergang_schranke_4m_1x1_vorn` | `ls_block_bahnuebergang_schranke_4m_1x1_vorn.glb` | `welle47_tueren_lagen/glb/ls_block_bahnuebergang_schranke_4m_1x1_vorn.glb`
- `ls_block_bahnuebergang_schranke_4m_1x1_hinten` | `ls_block_bahnuebergang_schranke_4m_1x1_hinten.glb` | `welle47_tueren_lagen/glb/ls_block_bahnuebergang_schranke_4m_1x1_hinten.glb`
- `ls_block_balkontuer_doppel_2x2_mitte` | `ls_block_balkontuer_doppel_2x2_mitte.glb` | `welle47_tueren_lagen/glb/ls_block_balkontuer_doppel_2x2_mitte.glb`
- `ls_block_balkontuer_doppel_2x2_vorn` | `ls_block_balkontuer_doppel_2x2_vorn.glb` | `welle47_tueren_lagen/glb/ls_block_balkontuer_doppel_2x2_vorn.glb`
- `ls_block_balkontuer_doppel_2x2_hinten` | `ls_block_balkontuer_doppel_2x2_hinten.glb` | `welle47_tueren_lagen/glb/ls_block_balkontuer_doppel_2x2_hinten.glb`
- `ls_block_balkontuer_glas_1x2_mitte` | `ls_block_balkontuer_glas_1x2_mitte.glb` | `welle47_tueren_lagen/glb/ls_block_balkontuer_glas_1x2_mitte.glb`
- `ls_block_balkontuer_glas_1x2_vorn` | `ls_block_balkontuer_glas_1x2_vorn.glb` | `welle47_tueren_lagen/glb/ls_block_balkontuer_glas_1x2_vorn.glb`
- `ls_block_balkontuer_glas_1x2_hinten` | `ls_block_balkontuer_glas_1x2_hinten.glb` | `welle47_tueren_lagen/glb/ls_block_balkontuer_glas_1x2_hinten.glb`
- `ls_block_bunkertuer_doppel_2x2_mitte` | `ls_block_bunkertuer_doppel_2x2_mitte.glb` | `welle47_tueren_lagen/glb/ls_block_bunkertuer_doppel_2x2_mitte.glb`
- `ls_block_bunkertuer_doppel_2x2_vorn` | `ls_block_bunkertuer_doppel_2x2_vorn.glb` | `welle47_tueren_lagen/glb/ls_block_bunkertuer_doppel_2x2_vorn.glb`
- `ls_block_bunkertuer_doppel_2x2_hinten` | `ls_block_bunkertuer_doppel_2x2_hinten.glb` | `welle47_tueren_lagen/glb/ls_block_bunkertuer_doppel_2x2_hinten.glb`
- `ls_block_doppeltuer_laden_2x2_mitte` | `ls_block_doppeltuer_laden_2x2_mitte.glb` | `welle47_tueren_lagen/glb/ls_block_doppeltuer_laden_2x2_mitte.glb`
- `ls_block_doppeltuer_laden_2x2_vorn` | `ls_block_doppeltuer_laden_2x2_vorn.glb` | `welle47_tueren_lagen/glb/ls_block_doppeltuer_laden_2x2_vorn.glb`
- `ls_block_doppeltuer_laden_2x2_hinten` | `ls_block_doppeltuer_laden_2x2_hinten.glb` | `welle47_tueren_lagen/glb/ls_block_doppeltuer_laden_2x2_hinten.glb`
- `ls_block_flugplatz_hangar_schiebetor_4x3_mitte` | `ls_block_flugplatz_hangar_schiebetor_4x3_mitte.glb` | `welle47_tueren_lagen/glb/ls_block_flugplatz_hangar_schiebetor_4x3_mitte.glb`
- `ls_block_flugplatz_hangar_schiebetor_4x3_vorn` | `ls_block_flugplatz_hangar_schiebetor_4x3_vorn.glb` | `welle47_tueren_lagen/glb/ls_block_flugplatz_hangar_schiebetor_4x3_vorn.glb`
- `ls_block_flugplatz_hangar_schiebetor_4x3_hinten` | `ls_block_flugplatz_hangar_schiebetor_4x3_hinten.glb` | `welle47_tueren_lagen/glb/ls_block_flugplatz_hangar_schiebetor_4x3_hinten.glb`
- `ls_block_friedhof_tor_doppel_3x2_mitte` | `ls_block_friedhof_tor_doppel_3x2_mitte.glb` | `welle47_tueren_lagen/glb/ls_block_friedhof_tor_doppel_3x2_mitte.glb`
- `ls_block_friedhof_tor_doppel_3x2_vorn` | `ls_block_friedhof_tor_doppel_3x2_vorn.glb` | `welle47_tueren_lagen/glb/ls_block_friedhof_tor_doppel_3x2_vorn.glb`
- `ls_block_friedhof_tor_doppel_3x2_hinten` | `ls_block_friedhof_tor_doppel_3x2_hinten.glb` | `welle47_tueren_lagen/glb/ls_block_friedhof_tor_doppel_3x2_hinten.glb`
- `ls_block_garagentor_schwingtor_3x2_mitte` | `ls_block_garagentor_schwingtor_3x2_mitte.glb` | `welle47_tueren_lagen/glb/ls_block_garagentor_schwingtor_3x2_mitte.glb`
- `ls_block_garagentor_schwingtor_3x2_vorn` | `ls_block_garagentor_schwingtor_3x2_vorn.glb` | `welle47_tueren_lagen/glb/ls_block_garagentor_schwingtor_3x2_vorn.glb`
- `ls_block_garagentor_schwingtor_3x2_hinten` | `ls_block_garagentor_schwingtor_3x2_hinten.glb` | `welle47_tueren_lagen/glb/ls_block_garagentor_schwingtor_3x2_hinten.glb`
- `ls_block_garagentor_sektional_3x2_mitte` | `ls_block_garagentor_sektional_3x2_mitte.glb` | `welle47_tueren_lagen/glb/ls_block_garagentor_sektional_3x2_mitte.glb`
- `ls_block_garagentor_sektional_3x2_vorn` | `ls_block_garagentor_sektional_3x2_vorn.glb` | `welle47_tueren_lagen/glb/ls_block_garagentor_sektional_3x2_vorn.glb`
- `ls_block_garagentor_sektional_3x2_hinten` | `ls_block_garagentor_sektional_3x2_hinten.glb` | `welle47_tueren_lagen/glb/ls_block_garagentor_sektional_3x2_hinten.glb`
- `ls_block_glasfassade_showroom_tuer_3x4_mitte` | `ls_block_glasfassade_showroom_tuer_3x4_mitte.glb` | `welle47_tueren_lagen/glb/ls_block_glasfassade_showroom_tuer_3x4_mitte.glb`
- `ls_block_glasfassade_showroom_tuer_3x4_vorn` | `ls_block_glasfassade_showroom_tuer_3x4_vorn.glb` | `welle47_tueren_lagen/glb/ls_block_glasfassade_showroom_tuer_3x4_vorn.glb`
- `ls_block_glasfassade_showroom_tuer_3x4_hinten` | `ls_block_glasfassade_showroom_tuer_3x4_hinten.glb` | `welle47_tueren_lagen/glb/ls_block_glasfassade_showroom_tuer_3x4_hinten.glb`
- `ls_block_innentuer_holz_1x2_mitte` | `ls_block_innentuer_holz_1x2_mitte.glb` | `welle47_tueren_lagen/glb/ls_block_innentuer_holz_1x2_mitte.glb`
- `ls_block_innentuer_holz_1x2_vorn` | `ls_block_innentuer_holz_1x2_vorn.glb` | `welle47_tueren_lagen/glb/ls_block_innentuer_holz_1x2_vorn.glb`
- `ls_block_innentuer_holz_1x2_hinten` | `ls_block_innentuer_holz_1x2_hinten.glb` | `welle47_tueren_lagen/glb/ls_block_innentuer_holz_1x2_hinten.glb`
- `ls_block_jva_sicherheitstuer_1x2_mitte` | `ls_block_jva_sicherheitstuer_1x2_mitte.glb` | `welle47_tueren_lagen/glb/ls_block_jva_sicherheitstuer_1x2_mitte.glb`
- `ls_block_jva_sicherheitstuer_1x2_vorn` | `ls_block_jva_sicherheitstuer_1x2_vorn.glb` | `welle47_tueren_lagen/glb/ls_block_jva_sicherheitstuer_1x2_vorn.glb`
- `ls_block_jva_sicherheitstuer_1x2_hinten` | `ls_block_jva_sicherheitstuer_1x2_hinten.glb` | `welle47_tueren_lagen/glb/ls_block_jva_sicherheitstuer_1x2_hinten.glb`
- `ls_block_kellertuer_doppel_mitte` | `ls_block_kellertuer_doppel_mitte.glb` | `welle47_tueren_lagen/glb/ls_block_kellertuer_doppel_mitte.glb`
- `ls_block_kellertuer_doppel_vorn` | `ls_block_kellertuer_doppel_vorn.glb` | `welle47_tueren_lagen/glb/ls_block_kellertuer_doppel_vorn.glb`
- `ls_block_kellertuer_doppel_hinten` | `ls_block_kellertuer_doppel_hinten.glb` | `welle47_tueren_lagen/glb/ls_block_kellertuer_doppel_hinten.glb`
- `ls_block_kellertuer_holz_1x2_mitte` | `ls_block_kellertuer_holz_1x2_mitte.glb` | `welle47_tueren_lagen/glb/ls_block_kellertuer_holz_1x2_mitte.glb`
- `ls_block_kellertuer_holz_1x2_vorn` | `ls_block_kellertuer_holz_1x2_vorn.glb` | `welle47_tueren_lagen/glb/ls_block_kellertuer_holz_1x2_vorn.glb`
- `ls_block_kellertuer_holz_1x2_hinten` | `ls_block_kellertuer_holz_1x2_hinten.glb` | `welle47_tueren_lagen/glb/ls_block_kellertuer_holz_1x2_hinten.glb`
- `ls_block_kuehlraum_tuer_2x2_mitte` | `ls_block_kuehlraum_tuer_2x2_mitte.glb` | `welle47_tueren_lagen/glb/ls_block_kuehlraum_tuer_2x2_mitte.glb`
- `ls_block_kuehlraum_tuer_2x2_vorn` | `ls_block_kuehlraum_tuer_2x2_vorn.glb` | `welle47_tueren_lagen/glb/ls_block_kuehlraum_tuer_2x2_vorn.glb`
- `ls_block_kuehlraum_tuer_2x2_hinten` | `ls_block_kuehlraum_tuer_2x2_hinten.glb` | `welle47_tueren_lagen/glb/ls_block_kuehlraum_tuer_2x2_hinten.glb`
- `ls_block_kuehlraum_tuer_2x2_mitte_offen` | `ls_block_kuehlraum_tuer_2x2_mitte_offen.glb` | `welle47_tueren_lagen/glb/ls_block_kuehlraum_tuer_2x2_mitte_offen.glb`
- `ls_block_kuehlraum_tuer_2x2_vorn_offen` | `ls_block_kuehlraum_tuer_2x2_vorn_offen.glb` | `welle47_tueren_lagen/glb/ls_block_kuehlraum_tuer_2x2_vorn_offen.glb`
- `ls_block_kuehlraum_tuer_2x2_hinten_offen` | `ls_block_kuehlraum_tuer_2x2_hinten_offen.glb` | `welle47_tueren_lagen/glb/ls_block_kuehlraum_tuer_2x2_hinten_offen.glb`
- `ls_block_polizei_zellentuer_1x2_mitte` | `ls_block_polizei_zellentuer_1x2_mitte.glb` | `welle47_tueren_lagen/glb/ls_block_polizei_zellentuer_1x2_mitte.glb`
- `ls_block_polizei_zellentuer_1x2_vorn` | `ls_block_polizei_zellentuer_1x2_vorn.glb` | `welle47_tueren_lagen/glb/ls_block_polizei_zellentuer_1x2_vorn.glb`
- `ls_block_polizei_zellentuer_1x2_hinten` | `ls_block_polizei_zellentuer_1x2_hinten.glb` | `welle47_tueren_lagen/glb/ls_block_polizei_zellentuer_1x2_hinten.glb`
- `ls_block_rollladen_tuer_1x2_mitte` | `ls_block_rollladen_tuer_1x2_mitte.glb` | `welle47_tueren_lagen/glb/ls_block_rollladen_tuer_1x2_mitte.glb`
- `ls_block_rollladen_tuer_1x2_vorn` | `ls_block_rollladen_tuer_1x2_vorn.glb` | `welle47_tueren_lagen/glb/ls_block_rollladen_tuer_1x2_vorn.glb`
- `ls_block_rollladen_tuer_1x2_hinten` | `ls_block_rollladen_tuer_1x2_hinten.glb` | `welle47_tueren_lagen/glb/ls_block_rollladen_tuer_1x2_hinten.glb`
- `ls_block_rolltor_3x3_mitte` | `ls_block_rolltor_3x3_mitte.glb` | `welle47_tueren_lagen/glb/ls_block_rolltor_3x3_mitte.glb`
- `ls_block_rolltor_3x3_vorn` | `ls_block_rolltor_3x3_vorn.glb` | `welle47_tueren_lagen/glb/ls_block_rolltor_3x3_vorn.glb`
- `ls_block_rolltor_3x3_hinten` | `ls_block_rolltor_3x3_hinten.glb` | `welle47_tueren_lagen/glb/ls_block_rolltor_3x3_hinten.glb`
- `ls_block_rolltor_4x3_mitte` | `ls_block_rolltor_4x3_mitte.glb` | `welle47_tueren_lagen/glb/ls_block_rolltor_4x3_mitte.glb`
- `ls_block_rolltor_4x3_vorn` | `ls_block_rolltor_4x3_vorn.glb` | `welle47_tueren_lagen/glb/ls_block_rolltor_4x3_vorn.glb`
- `ls_block_rolltor_4x3_hinten` | `ls_block_rolltor_4x3_hinten.glb` | `welle47_tueren_lagen/glb/ls_block_rolltor_4x3_hinten.glb`
- `ls_block_rolltor_4x3_mitte_ausgerissen` | `ls_block_rolltor_4x3_mitte_ausgerissen.glb` | `welle47_tueren_lagen/glb/ls_block_rolltor_4x3_mitte_ausgerissen.glb`
- `ls_block_rolltor_4x3_vorn_ausgerissen` | `ls_block_rolltor_4x3_vorn_ausgerissen.glb` | `welle47_tueren_lagen/glb/ls_block_rolltor_4x3_vorn_ausgerissen.glb`
- `ls_block_rolltor_4x3_hinten_ausgerissen` | `ls_block_rolltor_4x3_hinten_ausgerissen.glb` | `welle47_tueren_lagen/glb/ls_block_rolltor_4x3_hinten_ausgerissen.glb`
- `ls_block_rolltor_4x3_mitte_halboffen` | `ls_block_rolltor_4x3_mitte_halboffen.glb` | `welle47_tueren_lagen/glb/ls_block_rolltor_4x3_mitte_halboffen.glb`
- `ls_block_rolltor_4x3_vorn_halboffen` | `ls_block_rolltor_4x3_vorn_halboffen.glb` | `welle47_tueren_lagen/glb/ls_block_rolltor_4x3_vorn_halboffen.glb`
- `ls_block_rolltor_4x3_hinten_halboffen` | `ls_block_rolltor_4x3_hinten_halboffen.glb` | `welle47_tueren_lagen/glb/ls_block_rolltor_4x3_hinten_halboffen.glb`
- `ls_block_rolltor_5x4_mitte` | `ls_block_rolltor_5x4_mitte.glb` | `welle47_tueren_lagen/glb/ls_block_rolltor_5x4_mitte.glb`
- `ls_block_rolltor_5x4_vorn` | `ls_block_rolltor_5x4_vorn.glb` | `welle47_tueren_lagen/glb/ls_block_rolltor_5x4_vorn.glb`
- `ls_block_rolltor_5x4_hinten` | `ls_block_rolltor_5x4_hinten.glb` | `welle47_tueren_lagen/glb/ls_block_rolltor_5x4_hinten.glb`
- `ls_block_rolltor_7x4_mitte` | `ls_block_rolltor_7x4_mitte.glb` | `welle47_tueren_lagen/glb/ls_block_rolltor_7x4_mitte.glb`
- `ls_block_rolltor_7x4_vorn` | `ls_block_rolltor_7x4_vorn.glb` | `welle47_tueren_lagen/glb/ls_block_rolltor_7x4_vorn.glb`
- `ls_block_rolltor_7x4_hinten` | `ls_block_rolltor_7x4_hinten.glb` | `welle47_tueren_lagen/glb/ls_block_rolltor_7x4_hinten.glb`
- `ls_block_rolltor_kasten_3x1_mitte` | `ls_block_rolltor_kasten_3x1_mitte.glb` | `welle47_tueren_lagen/glb/ls_block_rolltor_kasten_3x1_mitte.glb`
- `ls_block_rolltor_kasten_3x1_vorn` | `ls_block_rolltor_kasten_3x1_vorn.glb` | `welle47_tueren_lagen/glb/ls_block_rolltor_kasten_3x1_vorn.glb`
- `ls_block_rolltor_kasten_3x1_hinten` | `ls_block_rolltor_kasten_3x1_hinten.glb` | `welle47_tueren_lagen/glb/ls_block_rolltor_kasten_3x1_hinten.glb`
- `ls_block_rolltor_kasten_4x1_mitte` | `ls_block_rolltor_kasten_4x1_mitte.glb` | `welle47_tueren_lagen/glb/ls_block_rolltor_kasten_4x1_mitte.glb`
- `ls_block_rolltor_kasten_4x1_vorn` | `ls_block_rolltor_kasten_4x1_vorn.glb` | `welle47_tueren_lagen/glb/ls_block_rolltor_kasten_4x1_vorn.glb`
- `ls_block_rolltor_kasten_4x1_hinten` | `ls_block_rolltor_kasten_4x1_hinten.glb` | `welle47_tueren_lagen/glb/ls_block_rolltor_kasten_4x1_hinten.glb`
- `ls_block_rolltor_kasten_5x1_mitte` | `ls_block_rolltor_kasten_5x1_mitte.glb` | `welle47_tueren_lagen/glb/ls_block_rolltor_kasten_5x1_mitte.glb`
- `ls_block_rolltor_kasten_5x1_vorn` | `ls_block_rolltor_kasten_5x1_vorn.glb` | `welle47_tueren_lagen/glb/ls_block_rolltor_kasten_5x1_vorn.glb`
- `ls_block_rolltor_kasten_5x1_hinten` | `ls_block_rolltor_kasten_5x1_hinten.glb` | `welle47_tueren_lagen/glb/ls_block_rolltor_kasten_5x1_hinten.glb`
- `ls_block_rolltor_kasten_7x1_mitte` | `ls_block_rolltor_kasten_7x1_mitte.glb` | `welle47_tueren_lagen/glb/ls_block_rolltor_kasten_7x1_mitte.glb`
- `ls_block_rolltor_kasten_7x1_vorn` | `ls_block_rolltor_kasten_7x1_vorn.glb` | `welle47_tueren_lagen/glb/ls_block_rolltor_kasten_7x1_vorn.glb`
- `ls_block_rolltor_kasten_7x1_hinten` | `ls_block_rolltor_kasten_7x1_hinten.glb` | `welle47_tueren_lagen/glb/ls_block_rolltor_kasten_7x1_hinten.glb`
- `ls_block_scheunentor_doppel_3x3_mitte` | `ls_block_scheunentor_doppel_3x3_mitte.glb` | `welle47_tueren_lagen/glb/ls_block_scheunentor_doppel_3x3_mitte.glb`
- `ls_block_scheunentor_doppel_3x3_vorn` | `ls_block_scheunentor_doppel_3x3_vorn.glb` | `welle47_tueren_lagen/glb/ls_block_scheunentor_doppel_3x3_vorn.glb`
- `ls_block_scheunentor_doppel_3x3_hinten` | `ls_block_scheunentor_doppel_3x3_hinten.glb` | `welle47_tueren_lagen/glb/ls_block_scheunentor_doppel_3x3_hinten.glb`
- `ls_block_schiebetor_werkstatt_3x3_mitte` | `ls_block_schiebetor_werkstatt_3x3_mitte.glb` | `welle47_tueren_lagen/glb/ls_block_schiebetor_werkstatt_3x3_mitte.glb`
- `ls_block_schiebetor_werkstatt_3x3_vorn` | `ls_block_schiebetor_werkstatt_3x3_vorn.glb` | `welle47_tueren_lagen/glb/ls_block_schiebetor_werkstatt_3x3_vorn.glb`
- `ls_block_schiebetor_werkstatt_3x3_hinten` | `ls_block_schiebetor_werkstatt_3x3_hinten.glb` | `welle47_tueren_lagen/glb/ls_block_schiebetor_werkstatt_3x3_hinten.glb`
- `ls_block_schiebetuer_automatik_2x2_mitte` | `ls_block_schiebetuer_automatik_2x2_mitte.glb` | `welle47_tueren_lagen/glb/ls_block_schiebetuer_automatik_2x2_mitte.glb`
- `ls_block_schiebetuer_automatik_2x2_vorn` | `ls_block_schiebetuer_automatik_2x2_vorn.glb` | `welle47_tueren_lagen/glb/ls_block_schiebetuer_automatik_2x2_vorn.glb`
- `ls_block_schiebetuer_automatik_2x2_hinten` | `ls_block_schiebetuer_automatik_2x2_hinten.glb` | `welle47_tueren_lagen/glb/ls_block_schiebetuer_automatik_2x2_hinten.glb`
- `ls_block_schranke_komplett_4x1_mitte` | `ls_block_schranke_komplett_4x1_mitte.glb` | `welle47_tueren_lagen/glb/ls_block_schranke_komplett_4x1_mitte.glb`
- `ls_block_schranke_komplett_4x1_vorn` | `ls_block_schranke_komplett_4x1_vorn.glb` | `welle47_tueren_lagen/glb/ls_block_schranke_komplett_4x1_vorn.glb`
- `ls_block_schranke_komplett_4x1_hinten` | `ls_block_schranke_komplett_4x1_hinten.glb` | `welle47_tueren_lagen/glb/ls_block_schranke_komplett_4x1_hinten.glb`
- `ls_block_sicherheitstuer_bunker_1x2_mitte` | `ls_block_sicherheitstuer_bunker_1x2_mitte.glb` | `welle47_tueren_lagen/glb/ls_block_sicherheitstuer_bunker_1x2_mitte.glb`
- `ls_block_sicherheitstuer_bunker_1x2_vorn` | `ls_block_sicherheitstuer_bunker_1x2_vorn.glb` | `welle47_tueren_lagen/glb/ls_block_sicherheitstuer_bunker_1x2_vorn.glb`
- `ls_block_sicherheitstuer_bunker_1x2_hinten` | `ls_block_sicherheitstuer_bunker_1x2_hinten.glb` | `welle47_tueren_lagen/glb/ls_block_sicherheitstuer_bunker_1x2_hinten.glb`
- `ls_block_stahltuer_industrie_1x2_mitte` | `ls_block_stahltuer_industrie_1x2_mitte.glb` | `welle47_tueren_lagen/glb/ls_block_stahltuer_industrie_1x2_mitte.glb`
- `ls_block_stahltuer_industrie_1x2_vorn` | `ls_block_stahltuer_industrie_1x2_vorn.glb` | `welle47_tueren_lagen/glb/ls_block_stahltuer_industrie_1x2_vorn.glb`
- `ls_block_stahltuer_industrie_1x2_hinten` | `ls_block_stahltuer_industrie_1x2_hinten.glb` | `welle47_tueren_lagen/glb/ls_block_stahltuer_industrie_1x2_hinten.glb`
- `ls_block_stahltuer_lager_1x2_mitte` | `ls_block_stahltuer_lager_1x2_mitte.glb` | `welle47_tueren_lagen/glb/ls_block_stahltuer_lager_1x2_mitte.glb`
- `ls_block_stahltuer_lager_1x2_vorn` | `ls_block_stahltuer_lager_1x2_vorn.glb` | `welle47_tueren_lagen/glb/ls_block_stahltuer_lager_1x2_vorn.glb`
- `ls_block_stahltuer_lager_1x2_hinten` | `ls_block_stahltuer_lager_1x2_hinten.glb` | `welle47_tueren_lagen/glb/ls_block_stahltuer_lager_1x2_hinten.glb`
- `ls_block_stahltuer_lager_1x2_mitte_offen` | `ls_block_stahltuer_lager_1x2_mitte_offen.glb` | `welle47_tueren_lagen/glb/ls_block_stahltuer_lager_1x2_mitte_offen.glb`
- `ls_block_stahltuer_lager_1x2_vorn_offen` | `ls_block_stahltuer_lager_1x2_vorn_offen.glb` | `welle47_tueren_lagen/glb/ls_block_stahltuer_lager_1x2_vorn_offen.glb`
- `ls_block_stahltuer_lager_1x2_hinten_offen` | `ls_block_stahltuer_lager_1x2_hinten_offen.glb` | `welle47_tueren_lagen/glb/ls_block_stahltuer_lager_1x2_hinten_offen.glb`
- `ls_block_tresortuer_mitte` | `ls_block_tresortuer_mitte.glb` | `welle47_tueren_lagen/glb/ls_block_tresortuer_mitte.glb`
- `ls_block_tresortuer_vorn` | `ls_block_tresortuer_vorn.glb` | `welle47_tueren_lagen/glb/ls_block_tresortuer_vorn.glb`
- `ls_block_tresortuer_hinten` | `ls_block_tresortuer_hinten.glb` | `welle47_tueren_lagen/glb/ls_block_tresortuer_hinten.glb`
- `ls_block_zauntor_holz_1x1_mitte` | `ls_block_zauntor_holz_1x1_mitte.glb` | `welle47_tueren_lagen/glb/ls_block_zauntor_holz_1x1_mitte.glb`
- `ls_block_zauntor_holz_1x1_vorn` | `ls_block_zauntor_holz_1x1_vorn.glb` | `welle47_tueren_lagen/glb/ls_block_zauntor_holz_1x1_vorn.glb`
- `ls_block_zauntor_holz_1x1_hinten` | `ls_block_zauntor_holz_1x1_hinten.glb` | `welle47_tueren_lagen/glb/ls_block_zauntor_holz_1x1_hinten.glb`
- `ls_block_zauntor_holz_2x1_mitte` | `ls_block_zauntor_holz_2x1_mitte.glb` | `welle47_tueren_lagen/glb/ls_block_zauntor_holz_2x1_mitte.glb`
- `ls_block_zauntor_holz_2x1_vorn` | `ls_block_zauntor_holz_2x1_vorn.glb` | `welle47_tueren_lagen/glb/ls_block_zauntor_holz_2x1_vorn.glb`
- `ls_block_zauntor_holz_2x1_hinten` | `ls_block_zauntor_holz_2x1_hinten.glb` | `welle47_tueren_lagen/glb/ls_block_zauntor_holz_2x1_hinten.glb`
- `ls_block_zauntor_maschendraht_1x1_mitte` | `ls_block_zauntor_maschendraht_1x1_mitte.glb` | `welle47_tueren_lagen/glb/ls_block_zauntor_maschendraht_1x1_mitte.glb`
- `ls_block_zauntor_maschendraht_1x1_vorn` | `ls_block_zauntor_maschendraht_1x1_vorn.glb` | `welle47_tueren_lagen/glb/ls_block_zauntor_maschendraht_1x1_vorn.glb`
- `ls_block_zauntor_maschendraht_1x1_hinten` | `ls_block_zauntor_maschendraht_1x1_hinten.glb` | `welle47_tueren_lagen/glb/ls_block_zauntor_maschendraht_1x1_hinten.glb`
- `ls_block_zauntor_maschendraht_2x1_mitte` | `ls_block_zauntor_maschendraht_2x1_mitte.glb` | `welle47_tueren_lagen/glb/ls_block_zauntor_maschendraht_2x1_mitte.glb`
- `ls_block_zauntor_maschendraht_2x1_vorn` | `ls_block_zauntor_maschendraht_2x1_vorn.glb` | `welle47_tueren_lagen/glb/ls_block_zauntor_maschendraht_2x1_vorn.glb`
- `ls_block_zauntor_maschendraht_2x1_hinten` | `ls_block_zauntor_maschendraht_2x1_hinten.glb` | `welle47_tueren_lagen/glb/ls_block_zauntor_maschendraht_2x1_hinten.glb`
- `ls_block_zauntor_metall_1x1_mitte` | `ls_block_zauntor_metall_1x1_mitte.glb` | `welle47_tueren_lagen/glb/ls_block_zauntor_metall_1x1_mitte.glb`
- `ls_block_zauntor_metall_1x1_vorn` | `ls_block_zauntor_metall_1x1_vorn.glb` | `welle47_tueren_lagen/glb/ls_block_zauntor_metall_1x1_vorn.glb`
- `ls_block_zauntor_metall_1x1_hinten` | `ls_block_zauntor_metall_1x1_hinten.glb` | `welle47_tueren_lagen/glb/ls_block_zauntor_metall_1x1_hinten.glb`
- `ls_block_zauntor_metall_2x1_mitte` | `ls_block_zauntor_metall_2x1_mitte.glb` | `welle47_tueren_lagen/glb/ls_block_zauntor_metall_2x1_mitte.glb`
- `ls_block_zauntor_metall_2x1_vorn` | `ls_block_zauntor_metall_2x1_vorn.glb` | `welle47_tueren_lagen/glb/ls_block_zauntor_metall_2x1_vorn.glb`
- `ls_block_zauntor_metall_2x1_hinten` | `ls_block_zauntor_metall_2x1_hinten.glb` | `welle47_tueren_lagen/glb/ls_block_zauntor_metall_2x1_hinten.glb`
- `ls_block_zellentuer_mitte` | `ls_block_zellentuer_mitte.glb` | `welle47_tueren_lagen/glb/ls_block_zellentuer_mitte.glb`
- `ls_block_zellentuer_vorn` | `ls_block_zellentuer_vorn.glb` | `welle47_tueren_lagen/glb/ls_block_zellentuer_vorn.glb`
- `ls_block_zellentuer_hinten` | `ls_block_zellentuer_hinten.glb` | `welle47_tueren_lagen/glb/ls_block_zellentuer_hinten.glb`
- `ls_block_zellentuer_stahl_1x1_mitte` | `ls_block_zellentuer_stahl_1x1_mitte.glb` | `welle47_tueren_lagen/glb/ls_block_zellentuer_stahl_1x1_mitte.glb`
- `ls_block_zellentuer_stahl_1x1_vorn` | `ls_block_zellentuer_stahl_1x1_vorn.glb` | `welle47_tueren_lagen/glb/ls_block_zellentuer_stahl_1x1_vorn.glb`
- `ls_block_zellentuer_stahl_1x1_hinten` | `ls_block_zellentuer_stahl_1x1_hinten.glb` | `welle47_tueren_lagen/glb/ls_block_zellentuer_stahl_1x1_hinten.glb`
