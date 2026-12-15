# Abgleich Plan-ID → Katalog (ersetzt_durch / gleich wie)

Stand 15.12. ~20:55, neu gerechnet gegen den vollständigen Index (1289 Teile, ab25c3b7, mit Maßen: `/mnt/project-files/block_katalog/index/neue_bloecke_ab25c3b7.json`). Namens-Abgleich über Wort-Überlappung (Score 0–1) **plus Maßprüfung**: Kantenlängen aus dem Plan-ID-Suffix (z. B. 3x1) gegen `masse_m` des Index (Toleranz 0,35 m / 15 %). „gleich wie“ (≥ 0,6) und „ähnlich, prüfen“ (0,34–0,6) bestätigt der Block-Bauer je Familie vor dem Bau; „fehlt“ = kein Gegenstück gefunden. Sortiert nach Bau-Häufigkeit.

Ergebnis: 535 Plan-IDs: 18 wörtlich im Index, 17 gleich wie, 45 ähnlich, 455 fehlt. Maße bei vorhandenen Gegenstücken: 34 ok, 14 abweichend, 32 ohne Maßangabe.

Spalte `ersetzt_durch` = Index-Gegenstück, das der Block-Bauer statt eines Neubaus nutzt; die Bau-Blätter behalten die Plan-ID, der Gebäude-Bauer löst sie über diese Tabelle auf.

| Plan-ID | Blätter | Nr. | ersetzt_durch | Score | Urteil | Maße |
|---|---|---|---|---|---|---|
| `erker_fenster_3x1` | 3 | 03,23,49 | `ls_block_erker_fenster_3x1_ziegel_zerbrochen` | 0.67 | gleich wie | ok |
| `vordach_stahl_*` | 3 | 04,09,10 | `ls_block_vordach_stahl_ende_1x1` | 0.67 | gleich wie | n/a |
| `aufsteller_kreide_1x1` | 2 | 03,32 | `ls_block_aufsteller_kreide_1x1` | 1 | gleich (ID im Index) | ok |
| `duschkabine_2x2` | 2 | 09,20 | `ls_block_duschkabine_1x1` | 1.0 | gleich wie | ok |
| `fachwerk_*` | 2 | 13,49 | `bb_block_stahl_fachwerk` | 0.5 | ähnlich, prüfen | n/a |
| `fassade_fachwerk_*` | 2 | 03,23 | `ls_block_fassade_fachwerk_fenster_1x3` | 0.67 | gleich wie | n/a |
| `gaube_*` | 2 | 03,23 | `ls_block_gaube_schlepp_1x1` | 0.5 | ähnlich, prüfen | n/a |
| `halle_wand_vollblock_*` | 2 | 15,17 | `ls_block_wand_vollblock_klinker_ecke_1x1` | 0.4 | ähnlich, prüfen | n/a |
| `kuehlraum_tuer_2x2` | 2 | 10,32 | `ls_block_kuehlraum_tuer_2x2` | 1 | gleich (ID im Index) | ok |
| `poller_*` | 2 | 09,10 | `ls_block_poller_pbr_1x1` | 0.5 | ähnlich, prüfen | n/a |
| `schild_oeffnungszeiten_tuer_1x1` | 2 | 10,23 | – | 0.25 | fehlt | – |
| `schranke_einfahrt_*` | 2 | 09,40 | – | 0.33 | fehlt | – |
| `abrissbirne_*` | 1 | 42 | – | 0 | fehlt | – |
| `absauganlage_abgas_schiene_1x6` | 1 | 04 | – | 0 | fehlt | – |
| `abschlepp_stellflaeche_markierung` | 1 | 22 | – | 0 | fehlt | – |
| `adblue_saeule_1x2` | 1 | 09 | – | 0 | fehlt | – |
| `aktionspalette_1x1` | 1 | 10 | – | 0 | fehlt | – |
| `alarmleuchte_*` | 1 | 51 | – | 0 | fehlt | – |
| `amt_wand_vollblock_*` | 1 | 27 | `ls_block_amt_aktenschrank_wand_2x2` | 0.5 | ähnlich, prüfen | n/a |
| `ankauf_theke_1x1` | 1 | 16 | – | 0 | fehlt | – |
| `anlieferung_rampe_beton_3x1` | 1 | 10 | – | 0.25 | fehlt | – |
| `anschlusskasten_strom_wasser_1x1` | 1 | 14 | – | 0 | fehlt | – |
| `antenne_dach_*` | 1 | 50 | – | 0.33 | fehlt | – |
| `apfelkiste_stapel_*` | 1 | 44 | – | 0 | fehlt | – |
| `apotheke_aussen_schaufenster_deko_2x2` | 1 | 23 | – | 0.2 | fehlt | – |
| `apotheke_hv_tisch_gerade_1x1` | 1 | 23 | – | 0.2 | fehlt | – |
| `apotheke_kuehlschrank_medizin_1x2` | 1 | 23 | – | 0 | fehlt | – |
| `apotheke_regal_freiwahl_2x1` | 1 | 23 | – | 0.25 | fehlt | – |
| `apotheke_schubladenwand_2x2` | 1 | 23 | – | 0 | fehlt | – |
| `arkade_pfeiler_1x4` | 1 | 10 | `ls_block_arkade_pfeiler_klinker_1x4` | 0.67 | gleich wie | ok |
| `atemschutz_wandschrank_2x1` | 1 | 04 | – | 0 | fehlt | – |
| `aufzug_tuer_2x2` | 1 | 07 | – | 0.33 | fehlt | – |
| `aushang_kasten_kirche_1x1` | 1 | 05 | – | 0.25 | fehlt | – |
| `aushang_rahmen_immobilien_2x2` | 1 | 26 | – | 0.25 | fehlt | – |
| `aushang_wbk_1x1` | 1 | 11 | – | 0 | fehlt | – |
| `aushangkasten_1x1` | 1 | 04 | `ls_block_aushangkasten_1x1` | 1 | gleich (ID im Index) | ok |
| `ausschank_theke_*` | 1 | 34 | – | 0 | fehlt | – |
| `ausstellung_podest_2x2` | 1 | 30 | – | 0 | fehlt | – |
| `autohaus_vordach_stahl_6x2` | 1 | 12 | `ls_block_vordach_stahl_ende_1x1` | 0.5 | ähnlich, prüfen | abweichend (1.1×1.1×0.8) |
| `automatiktuer_windfang_2x2` | 1 | 10 | – | 0 | fehlt | – |
| `backofen_etagen_2x1` | 1 | 03 | – | 0.33 | fehlt | – |
| `baeckerei_theke_glas_gerade_1x1` | 1 | 03 | `ls_block_vordach_glas_gerade_3x1` | 0.4 | ähnlich, prüfen | ok |
| `baeckerei_vitrine_kuchen_1x1` | 1 | 03 | – | 0.25 | fehlt | – |
| `bahnhofsuhr_pendel_1x1` | 1 | 18 | – | 0 | fehlt | – |
| `bahnsteig_kante_*` | 1 | 18 | – | 0 | fehlt | – |
| `bahnsteigdach_stuetze_*` | 1 | 18 | – | 0.33 | fehlt | – |
| `bank_sb_automat_1x2` | 1 | 25 | – | 0.25 | fehlt | – |
| `bankfassade_naturstein_*` | 1 | 25 | – | 0 | fehlt | – |
| `banner_fakedoors_3x1` | 1 | 28 | – | 0 | fehlt | – |
| `banner_finanzierung_3x1` | 1 | 21 | – | 0 | fehlt | – |
| `banner_sponsor_3x1` | 1 | 12 | – | 0 | fehlt | – |
| `barrikade_*` | 1 | 20 | `ls_block_sandsack_barrikade_2x1` | 0.5 | ähnlich, prüfen | n/a |
| `basalt_haufen_*` | 1 | 65 | – | 0.33 | fehlt | – |
| `baumschule_feld_decal_*` | 1 | 36 | – | 0 | fehlt | – |
| `bauschild_gross_4x3` | 1 | 47 | – | 0.33 | fehlt | – |
| `bauzaun_element_*` | 1 | 26 | – | 0 | fehlt | – |
| `becken_rand_*` | 1 | 39 | – | 0.25 | fehlt | – |
| `becken_wand_rechteck_*` | 1 | 76 | – | 0.25 | fehlt | – |
| `behandlungsstuhl_zahn_1x1` | 1 | 24 | – | 0 | fehlt | – |
| `behandlungstisch_tier_2x1` | 1 | 24 | – | 0 | fehlt | – |
| `beratungstisch_bank_2x1` | 1 | 25 | – | 0.33 | fehlt | – |
| `betonzaun_sockel_*` | 1 | 08 | `ls_block_betonzaun_sockel_ecke_2x1` | 0.67 | gleich wie | n/a |
| `bett_gasthof_2x2` | 1 | 13 | – | 0.25 | fehlt | – |
| `biergarten_bank_tisch_2x1` | 1 | 13 | – | 0.25 | fehlt | – |
| `bierkeller_tuer_2x2` | 1 | 13 | – | 0.33 | fehlt | – |
| `blei_tuer_1x2` | 1 | 24 | – | 0.33 | fehlt | – |
| `blockhuette_stamm_*` | 1 | 49 | – | 0 | fehlt | – |
| `blumenkasten_fenster_1x1` | 1 | 13 | – | 0.33 | fehlt | – |
| `blutdruck_messplatz_1x1` | 1 | 23 | – | 0 | fehlt | – |
| `blutspende_liege_1x2` | 1 | 07 | – | 0 | fehlt | – |
| `bordstein_*` | 1 | 47 | – | 0 | fehlt | – |
| `briefkasten_haus_1x1` | 1 | 49 | – | 0.33 | fehlt | – |
| `briefkasten_post_standsaeule_1x1` | 1 | 59 | – | 0.25 | fehlt | – |
| `brotkiste_stapel_1x1` | 1 | 03 | – | 0 | fehlt | – |
| `brotkorb_wand_1x1` | 1 | 03 | – | 0.33 | fehlt | – |
| `brotschieber_wand_1x1` | 1 | 03 | – | 0.33 | fehlt | – |
| `brunnen_dorfplatz_3x3` | 1 | 13 | – | 0 | fehlt | – |
| `brunnen_hof_2x2` | 1 | 02 | – | 0.25 | fehlt | – |
| `brunnen_mall_3x3` | 1 | 19 | – | 0 | fehlt | – |
| `buergeramt_schalter_*` | 1 | 27 | – | 0.33 | fehlt | – |
| `buero_fassade_vollblock_*` | 1 | 61 | – | 0.25 | fehlt | – |
| `buerotuer_glas_1x2` | 1 | 10 | – | 0.33 | fehlt | – |
| `bunker_zugang_schuppen_*` | 1 | 08 | – | 0.25 | fehlt | – |
| `bunkertuer_stahl_2x2` | 1 | 54 | – | 0.33 | fehlt | – |
| `bussteig_dach_*` | 1 | 55 | – | 0.33 | fehlt | – |
| `cafe_tisch_rund_1x1` | 1 | 03 | – | 0.25 | fehlt | – |
| `container_6x2_5` | 1 | 16 | – | 0 | fehlt | – |
| `containerwand_gastro_*` | 1 | 33 | – | 0 | fehlt | – |
| `dach_flach_attika_*` | 1 | 04 | – | 0.25 | fehlt | – |
| `dachbuchstaben_` | 1 | 09 | – | 0 | fehlt | – |
| `dachfenster_velux_1x1` | 1 | 03 | `ls_block_dachfenster_velux_1x1` | 1 | gleich (ID im Index) | ok |
| `dachluke_aufstieg_1x1` | 1 | 03 | `ls_block_dachluke_aufstieg_1x1` | 1 | gleich (ID im Index) | ok |
| `dachziegel_stapel_*` | 1 | 43 | – | 0 | fehlt | – |
| `decal_graffiti_bahnhof_*` | 1 | 18 | – | 0 | fehlt | – |
| `decal_kiesweg_*` | 1 | 14 | – | 0 | fehlt | – |
| `decke_leuchtband_2x1` | 1 | 10 | – | 0.33 | fehlt | – |
| `deckenhaenger_schild_1x1` | 1 | 10 | – | 0.25 | fehlt | – |
| `deckenraster_abgehaengt_2x2` | 1 | 10 | – | 0.25 | fehlt | – |
| `dieselsaeule_lkw_*` | 1 | 20 | – | 0 | fehlt | – |
| `dieselzapf_lkw_hoch_1x2` | 1 | 09 | – | 0.25 | fehlt | – |
| `diner_fassade_blech_*` | 1 | 09 | `ls_block_fassade_abschlussprofil_blech_1x3` | 0.5 | ähnlich, prüfen | n/a |
| `diner_theke_chrom_*` | 1 | 09 | – | 0.25 | fehlt | – |
| `doenerspiess_deko_1x1` | 1 | 33 | – | 0 | fehlt | – |
| `drehkreuz_1x1` | 1 | 38 | – | 0 | fehlt | – |
| `drivein_fenster_1x1` | 1 | 33 | – | 0.33 | fehlt | – |
| `eckturm_*` | 1 | 60 | – | 0 | fehlt | – |
| `einkaufswagen_1x1` | 1 | 10 | – | 0 | fehlt | – |
| `einkaufswagen_box_1x2` | 1 | 15 | – | 0 | fehlt | – |
| `emaille_schild_bier_1x1` | 1 | 13 | – | 0.25 | fehlt | – |
| `emblem_anker_2x2` | 1 | 26 | – | 0.33 | fehlt | – |
| `emblem_autohaus_lenkrad_2x2` | 1 | 78 | – | 0.25 | fehlt | – |
| `emblem_depot_eiche_rabe_2x2` | 1 | 73 | – | 0.17 | fehlt | – |
| `emblem_eichenblatt_2x2` | 1 | 62 | – | 0 | fehlt | – |
| `emblem_feuerwehr_2x2` | 1 | 51 | – | 0.33 | fehlt | – |
| `emblem_feuerwehr_giebel_2x2` | 1 | 04 | – | 0.25 | fehlt | – |
| `emblem_flugplatz_*` | 1 | 75 | – | 0.25 | fehlt | – |
| `emblem_galabau_2x2` | 1 | 48 | – | 0 | fehlt | – |
| `emblem_jakobsmuschel_relief_2x2` | 1 | 05 | – | 0 | fehlt | – |
| `emblem_justitia_gittertor_rabe_2x2` | 1 | 69 | – | 0.17 | fehlt | – |
| `emblem_kolben_relief_2x2` | 1 | 22 | – | 0 | fehlt | – |
| `emblem_kreisbank_tanne_rabe_2x2` | 1 | 60 | – | 0.17 | fehlt | – |
| `emblem_landhandel_aehren_silo_rabe_2x2` | 1 | 77 | – | 0.17 | fehlt | – |
| `emblem_rabennest_2x2` | 1 | 68 | – | 0 | fehlt | – |
| `emblem_rabenpost_posthorn_2x2` | 1 | 59 | – | 0.25 | fehlt | – |
| `emblem_radio_mast_rabe_2x2` | 1 | 71 | – | 0.2 | fehlt | – |
| `emblem_rettungsbund_lebensstern_2x2` | 1 | 52 | – | 0 | fehlt | – |
| `emblem_rmb_fluegelrad_2x2` | 1 | 56 | – | 0 | fehlt | – |
| `emblem_rmtv_2x2` | 1 | 72 | – | 0 | fehlt | – |
| `emblem_schlaegel_eisen_2x2` | 1 | 66 | – | 0.25 | fehlt | – |
| `emblem_stadtwerke_blitz_tropfen_2x2` | 1 | 57 | – | 0 | fehlt | – |
| `emblem_thr_2x2` | 1 | 53 | – | 0 | fehlt | – |
| `emblem_tsv_*` | 1 | 74 | – | 0 | fehlt | – |
| `emblem_wasserwerk_2x2` | 1 | 76 | – | 0.33 | fehlt | – |
| `empfang_theke_gerade_1x1` | 1 | 07 | – | 0.25 | fehlt | – |
| `empfangsgebaeude_wand_vollblock_*` | 1 | 18 | `ls_block_wand_vollblock_klinker_ecke_1x1` | 0.4 | ähnlich, prüfen | n/a |
| `etagenplan_tafel_1x1` | 1 | 07 | – | 0.25 | fehlt | – |
| `fahnenmast_*` | 1 | 27 | `ls_block_fahnenmast_1x6` | 1.0 | gleich wie | n/a |
| `fahnenmast_1x6` | 1 | 04 | `ls_block_fahnenmast_1x6` | 1 | gleich (ID im Index) | ok |
| `fahrradstaender_*` | 1 | 18 | – | 0 | fehlt | – |
| `fahrzeugwaage_plattform_*` | 1 | 17 | – | 0 | fehlt | – |
| `farbeimer_regal_2x1` | 1 | 29 | `ls_block_farbeimer_1x1` | 0.5 | ähnlich, prüfen | abweichend (0.4×0.4×0.4) |
| `farbmisch_station_1x1` | 1 | 15 | – | 0 | fehlt | – |
| `fassade_klinker_*` | 1 | 04 | – | 0.33 | fehlt | – |
| `faulturm_zylinder_*` | 1 | 76 | – | 0 | fehlt | – |
| `feldbett_1x2` | 1 | 05 | – | 0 | fehlt | – |
| `fenster_gitter_stahl_1x1` | 1 | 25 | – | 0.25 | fehlt | – |
| `fensterschild_uebermalt_2x1` | 1 | 26 | – | 0 | fehlt | – |
| `feuerwehr_spind_reihe_1x2` | 1 | 04 | – | 0.25 | fehlt | – |
| `feuerwehr_werkzeug_wand_2x2` | 1 | 04 | – | 0.25 | fehlt | – |
| `firmenschilder_wand_*` | 1 | 61 | – | 0.33 | fehlt | – |
| `flaggenmast_1x8` | 1 | 12 | – | 0 | fehlt | – |
| `fliese_wand_vollblock_*` | 1 | 32 | `ls_block_fliese_wand_vollblock_sockel_1x1` | 0.75 | gleich wie | n/a |
| `flipper_1x2` | 1 | 09 | – | 0 | fehlt | – |
| `flugzeug_unterstand_*` | 1 | 75 | – | 0 | fehlt | – |
| `flur_handlauf_wand_*` | 1 | 07 | – | 0.25 | fehlt | – |
| `flutlicht_mast_*` | 1 | 16 | – | 0.33 | fehlt | – |
| `flutlichtmast_12m_*` | 1 | 37 | – | 0 | fehlt | – |
| `foerderband_*` | 1 | 45 | `ls_block_foerderband_segment_2x2` | 0.5 | ähnlich, prüfen | n/a |
| `foerderturm_*` | 1 | 66 | – | 0 | fehlt | – |
| `freilager_ueberdachung_*` | 1 | 29 | – | 0 | fehlt | – |
| `freistunde_hof_*` | 1 | 69 | – | 0.25 | fehlt | – |
| `funkmast_gitter_segment_2x2x4` | 1 | 08 | `ls_block_funkmast_segment_1x2` | 0.67 | gleich wie | abweichend (1.0×2.0×1.0) |
| `funkraum_tisch_2x1` | 1 | 08 | – | 0.33 | fehlt | – |
| `funktisch_leitstelle_2x1` | 1 | 04 | – | 0 | fehlt | – |
| `futtersack_stapel_*` | 1 | 35 | – | 0 | fehlt | – |
| `galerie_bruestung_glas_*` | 1 | 19 | – | 0.25 | fehlt | – |
| `garage_tor_sektional_3x2` | 1 | 49 | – | 0.25 | fehlt | – |
| `garderobe_haken_2x1` | 1 | 13 | – | 0 | fehlt | – |
| `garderobe_niedrig_*` | 1 | 68 | – | 0 | fehlt | – |
| `garten_hochbeet_2x1` | 1 | 49 | – | 0 | fehlt | – |
| `garten_ueberdachung_blech_*` | 1 | 15 | – | 0.25 | fehlt | – |
| `gaskaefig_3x2` | 1 | 35 | – | 0 | fehlt | – |
| `gasthof_theke_holz_gerade_1x1` | 1 | 13 | `ls_block_gleis_holz_gerade_2x1` | 0.4 | ähnlich, prüfen | ok |
| `gastro_theke_hocker_*` | 1 | 20 | – | 0 | fehlt | – |
| `gebaeude_nummer_tafel_1x1` | 1 | 08 | – | 0.2 | fehlt | – |
| `geruest_rohr_*` | 1 | 47 | – | 0.33 | fehlt | – |
| `geruest_stapel_*` | 1 | 48 | – | 0.33 | fehlt | – |
| `gesims_*` | 1 | 23 | – | 0 | fehlt | – |
| `gesims_haus_*` | 1 | 03 | – | 0 | fehlt | – |
| `getraenkekisten_stapel_1x1` | 1 | 10 | – | 0 | fehlt | – |
| `getraenkekuehlung_glas_1x2` | 1 | 10 | – | 0.33 | fehlt | – |
| `getreidespeicher_klein_2x2` | 1 | 02 | – | 0.33 | fehlt | – |
| `gewaechshaus_glas_*` | 1 | 36 | – | 0.33 | fehlt | – |
| `gewoelbe_rippe_*` | 1 | 05 | – | 0 | fehlt | – |
| `gitter_fenster_1x1` | 1 | 11 | – | 0.33 | fehlt | – |
| `gittermast_segment_*` | 1 | 41 | – | 0.33 | fehlt | – |
| `glasfassade_pfosten_riegel_*` | 1 | 25 | – | 0.25 | fehlt | – |
| `glasfassade_showroom_*` | 1 | 12 | `ls_block_glasfassade_showroom_gerade_3x4` | 0.67 | gleich wie | n/a |
| `glasverbinder_*` | 1 | 30 | – | 0 | fehlt | – |
| `gleis_schotter_*` | 1 | 18 | `ls_block_gleis_beschaedigt_2x1` | 0.5 | ähnlich, prüfen | n/a |
| `grabstein_*` | 1 | 05 | `ls_block_grabstein_doppelgrab_hell_2x1` | 0.5 | ähnlich, prüfen | n/a |
| `graffiti_nicht_bei_nacht_3x1` | 1 | 19 | – | 0 | fehlt | – |
| `graffiti_ueberlebende_autohof_*` | 1 | 20 | – | 0 | fehlt | – |
| `grossküche_herd_1x1` | 1 | 09 | `ls_block_herd_alt_b_1x1` | 0.5 | ähnlich, prüfen | ok |
| `grubenwagen_*` | 1 | 66 | – | 0 | fehlt | – |
| `hafthaus_wand_vollblock_*` | 1 | 69 | `ls_block_wand_vollblock_klinker_ecke_1x1` | 0.4 | ähnlich, prüfen | n/a |
| `hallentor_5x4_schiebe_mil` | 1 | 08 | – | 0.25 | fehlt | – |
| `hallentor_feuerwehr_4x4` | 1 | 04 | `ls_block_hallentor_feuerwehr_4x4` | 1 | gleich (ID im Index) | ok |
| `hangar_wand_vollblock_*` | 1 | 75 | `ls_block_wand_vollblock_klinker_ecke_1x1` | 0.4 | ähnlich, prüfen | n/a |
| `haus_eckabschraegung_*` | 1 | 23 | – | 0 | fehlt | – |
| `hausgeraete_ausstellung_*` | 1 | 43 | – | 0 | fehlt | – |
| `hausnummer_1x1` | 1 | 49 | – | 0 | fehlt | – |
| `haustuer_vordach_klein_2x1` | 1 | 49 | – | 0.25 | fehlt | – |
| `heli_pad_12x12_*` | 1 | 52 | – | 0 | fehlt | – |
| `heuaufzug_luke_1x1` | 1 | 02 | – | 0.25 | fehlt | – |
| `heuballen_1x1` | 1 | 02 | `ls_block_heuballen_rund_1x1` | 0.5 | ähnlich, prüfen | ok |
| `hochspannung_mast_*` | 1 | 58 | – | 0.33 | fehlt | – |
| `hof_schlachtplatz_2x2` | 1 | 32 | – | 0.25 | fehlt | – |
| `hofbacke_ofen_aussen_2x2` | 1 | 03 | – | 0.25 | fehlt | – |
| `hofladen_regal_holz_1x1` | 1 | 02 | `ls_block_regal_holz_verwittert_1x1` | 0.67 | gleich wie | ok |
| `hofzaun_*` | 1 | 02 | – | 0 | fehlt | – |
| `holzstapel_2x1` | 1 | 02 | `ls_block_holzstapel_1x1` | 1.0 | gleich wie | abweichend (1.1×1.2×0.4) |
| `holzsteg_*` | 1 | 40 | – | 0 | fehlt | – |
| `hotel_zimmertuer_1x2` | 1 | 39 | – | 0 | fehlt | – |
| `hubwagen_1x1` | 1 | 17 | `ls_block_hubwagen_1x1` | 1 | gleich (ID im Index) | ok |
| `hydrant_schild_1x1` | 1 | 04 | – | 0.33 | fehlt | – |
| `hydrant_unter_1x1` | 1 | 04 | – | 0.33 | fehlt | – |
| `imbissbude_4x4_*` | 1 | 38 | – | 0 | fehlt | – |
| `jugendraum_kicker_1x2` | 1 | 04 | – | 0 | fehlt | – |
| `jukebox_1x1` | 1 | 09 | – | 0 | fehlt | – |
| `jva_mauer_*` | 1 | 69 | – | 0.33 | fehlt | – |
| `kachelofen_2x2` | 1 | 13 | – | 0 | fehlt | – |
| `kaffeemaschine_gross_1x1` | 1 | 03 | – | 0.33 | fehlt | – |
| `kaserne_stube_doppelstockbett_1x2` | 1 | 08 | – | 0 | fehlt | – |
| `kasse_markt_gerade_1x1` | 1 | 15 | – | 0.25 | fehlt | – |
| `kassenzone_theke_gerade_1x1` | 1 | 10 | – | 0.25 | fehlt | – |
| `kaue_korb_decke_*` | 1 | 66 | – | 0.25 | fehlt | – |
| `kegelbahn_1x8` | 1 | 13 | – | 0 | fehlt | – |
| `kegelbahn_bahn_1x6` | 1 | 63 | – | 0 | fehlt | – |
| `kh_bett_1x2` | 1 | 07 | – | 0 | fehlt | – |
| `kirche_spitzbogenfenster_1x3` | 1 | 05 | – | 0.33 | fehlt | – |
| `kirchenbank_3x1` | 1 | 05 | `ls_block_kirchenbank_3x1` | 1 | gleich (ID im Index) | ok |
| `kirchendach_schiefer_*` | 1 | 05 | – | 0 | fehlt | – |
| `kita_fenster_niedrig_*` | 1 | 68 | – | 0.25 | fehlt | – |
| `kleiderstange_jacken_2x1` | 1 | 16 | – | 0 | fehlt | – |
| `kleiderstange_outdoor_2x1` | 1 | 11 | – | 0 | fehlt | – |
| `kneipe_theke_*` | 1 | 31 | – | 0 | fehlt | – |
| `kontrollpunkt_schranke_*` | 1 | 54 | – | 0.33 | fehlt | – |
| `kopfsteinpflaster_rand_*` | 1 | 05 | – | 0.25 | fehlt | – |
| `koppel_zaun_*` | 1 | 02 | – | 0.25 | fehlt | – |
| `kranbahn_*` | 1 | 17 | – | 0 | fehlt | – |
| `kranbahn_traeger_*` | 1 | 15 | – | 0 | fehlt | – |
| `krankenhaus_fassade_*` | 1 | 07 | – | 0.33 | fehlt | – |
| `krankenstube_liege_1x2` | 1 | 08 | – | 0 | fehlt | – |
| `krankenwagen_zufahrt_markierung` | 1 | 07 | – | 0 | fehlt | – |
| `kreishalle_wand_vollblock_*` | 1 | 74 | `ls_block_wand_vollblock_klinker_ecke_1x1` | 0.4 | ähnlich, prüfen | n/a |
| `krisenstab_lagetisch_3x2` | 1 | 27 | – | 0 | fehlt | – |
| `kronleuchter_holz_2x2` | 1 | 13 | – | 0.33 | fehlt | – |
| `kuchenkarte_wand_1x1` | 1 | 03 | – | 0.33 | fehlt | – |
| `kuehlraum_wand_*` | 1 | 10 | `ls_block_kuehlraum_wand_ecke_1x3` | 0.67 | gleich wie | n/a |
| `kuehlturm_segment_*` | 1 | 58 | – | 0.33 | fehlt | – |
| `kuehlvitrine_wand_2x1` | 1 | 10 | – | 0.33 | fehlt | – |
| `kugelfang_wall_*` | 1 | 73 | – | 0 | fehlt | – |
| `kundendienst_theke_*` | 1 | 30 | – | 0 | fehlt | – |
| `labortisch_2x1` | 1 | 67 | – | 0 | fehlt | – |
| `ladenfassade_vollblock_*` | 1 | 10 | – | 0.25 | fehlt | – |
| `laerm_wall_zaun_*` | 1 | 09 | – | 0.2 | fehlt | – |
| `lager_palette_stapel_1x1` | 1 | 10 | – | 0.25 | fehlt | – |
| `lager_palettenregal_hoch_2x1x4` | 1 | 08 | – | 0.25 | fehlt | – |
| `landtechnik_grube_2x4` | 1 | 35 | – | 0 | fehlt | – |
| `laufbahn_decal_*` | 1 | 74 | – | 0 | fehlt | – |
| `leichenkeller_kuehlfach_2x2` | 1 | 07 | – | 0 | fehlt | – |
| `leuchte_hallenreihe_*` | 1 | 15 | – | 0 | fehlt | – |
| `leuchtschild_apotheke_ausleger_1x1` | 1 | 23 | – | 0.17 | fehlt | – |
| `lichterkette_*` | 1 | 62 | `ls_block_lichterkette_girlande_3x1_defekt` | 0.5 | ähnlich, prüfen | n/a |
| `lieferanten_klappe_1x1` | 1 | 03 | – | 0.25 | fehlt | – |
| `lkw_stellplatz_decal_*` | 1 | 20 | – | 0 | fehlt | – |
| `lkw_stellplatz_markierung` | 1 | 09 | – | 0 | fehlt | – |
| `logo_dreizack_welle_2x2` | 1 | 29 | – | 0 | fehlt | – |
| `logo_lurch_rund_2x2` | 1 | 28 | – | 0.25 | fehlt | – |
| `mall_wand_vollblock_*` | 1 | 19 | `ls_block_wand_vollblock_klinker_ecke_1x1` | 0.4 | ähnlich, prüfen | n/a |
| `markise_ecke_1x1` | 1 | 03 | `ls_block_markise_ecke_1x1` | 1 | gleich (ID im Index) | ok |
| `mehlsack_stapel_1x1` | 1 | 03 | – | 0 | fehlt | – |
| `mensa_ausgabe_theke_*` | 1 | 67 | – | 0 | fehlt | – |
| `metzger_theke_vitrine_gerade_1x1` | 1 | 32 | – | 0.2 | fehlt | – |
| `metzger_waage_1x1` | 1 | 32 | – | 0 | fehlt | – |
| `milchkannen_rampe_2x1` | 1 | 02 | – | 0.33 | fehlt | – |
| `misthaufen_2x2` | 1 | 02 | – | 0 | fehlt | – |
| `mobilheim_dach_tonne_blech_*` | 1 | 14 | – | 0.2 | fehlt | – |
| `mobilheim_wand_blech_vollblock_*` | 1 | 14 | – | 0.33 | fehlt | – |
| `motorenregal_2x2` | 1 | 22 | – | 0 | fehlt | – |
| `musterwand_baustoffe_2x2` | 1 | 17 | – | 0 | fehlt | – |
| `neonschrift_kraftwerk_4x1` | 1 | 28 | – | 0 | fehlt | – |
| `notaufnahme_leuchtschild_2x1` | 1 | 07 | – | 0 | fehlt | – |
| `notdienst_klappe_1x1` | 1 | 23 | – | 0.25 | fehlt | – |
| `oberlicht_lichtband_2x1` | 1 | 04 | `ls_block_oberlicht_lichtband_2x1` | 1 | gleich (ID im Index) | ok |
| `obstbaum_stuetze_*` | 1 | 02 | – | 0.33 | fehlt | – |
| `obstkiste_gemuese_1x1` | 1 | 10 | – | 0 | fehlt | – |
| `op_tisch_1x2` | 1 | 07 | – | 0.33 | fehlt | – |
| `palettenware_regal_*` | 1 | 36 | – | 0.33 | fehlt | – |
| `panzerschrank_archiv_rollregal_2x1` | 1 | 25 | – | 0 | fehlt | – |
| `parabolschuessel_3x3_*` | 1 | 72 | – | 0 | fehlt | – |
| `parkplatz_markierung_*` | 1 | 10 | – | 0 | fehlt | – |
| `partyservice_kisten_stapel_1x1` | 1 | 32 | – | 0 | fehlt | – |
| `pfand_automat_1x1` | 1 | 34 | – | 0.33 | fehlt | – |
| `pfandautomat_1x1` | 1 | 10 | – | 0 | fehlt | – |
| `pfandflaschen_container` | 1 | 10 | – | 0 | fehlt | – |
| `pflaster_palette_*` | 1 | 48 | – | 0 | fehlt | – |
| `pflug_alt_2x1` | 1 | 02 | – | 0 | fehlt | – |
| `pfosten_dach_offen_*` | 1 | 49 | – | 0.33 | fehlt | – |
| `plakat_aufschwung_2030_*` | 1 | 27 | – | 0 | fehlt | – |
| `plane_stuetze_*` | 1 | 16 | – | 0.33 | fehlt | – |
| `planschrank_2x1` | 1 | 26 | – | 0 | fehlt | – |
| `pokalvitrine_1x2` | 1 | 37 | – | 0 | fehlt | – |
| `pool_klein_3x5` | 1 | 49 | – | 0.33 | fehlt | – |
| `portal_saeulen_eingang_*` | 1 | 25 | – | 0.2 | fehlt | – |
| `preisschild_auto_1x1` | 1 | 21 | – | 0.33 | fehlt | – |
| `preisschild_kreide_holz_1x1` | 1 | 02 | – | 0.25 | fehlt | – |
| `presscontainer_*` | 1 | 55 | – | 0 | fehlt | – |
| `pruefgrube_*` | 1 | 78 | `ls_block_kfz_pruefgrube_2x1` | 0.5 | ähnlich, prüfen | n/a |
| `pylon_autohaus_1x10` | 1 | 12 | `ls_block_pylon_autohaus_1x10` | 1 | gleich (ID im Index) | ok |
| `pylon_autohof_*` | 1 | 20 | – | 0.33 | fehlt | – |
| `pylon_bank_1x6` | 1 | 25 | – | 0.33 | fehlt | – |
| `pylon_baumarkt_*` | 1 | 15 | – | 0.33 | fehlt | – |
| `pylon_center_*` | 1 | 19 | – | 0.33 | fehlt | – |
| `pylon_discount_*` | 1 | 36 | – | 0.33 | fehlt | – |
| `pylon_gewerbepark_*` | 1 | 42 | – | 0.33 | fehlt | – |
| `pylon_moebel_*` | 1 | 30 | – | 0.33 | fehlt | – |
| `pylon_route47_*` | 1 | 33 | – | 0.33 | fehlt | – |
| `pylon_supermarkt_1x8` | 1 | 10 | `ls_block_pylon_supermarkt_1x8` | 1 | gleich (ID im Index) | ok |
| `raeucherkammer_tuer_1x2` | 1 | 32 | – | 0.33 | fehlt | – |
| `regal_industrie_2x1x2` | 1 | 15 | – | 0.33 | fehlt | – |
| `regal_laden_doppelseitig_2x2` | 1 | 10 | – | 0.25 | fehlt | – |
| `regal_wand_2x1` | 1 | 10 | – | 0.33 | fehlt | – |
| `reifen_montiermaschine_1x1` | 1 | 22 | `ls_block_reifen_alt_1x1` | 0.5 | ähnlich, prüfen | abweichend (0.6×0.6×0.2) |
| `reifenlager_container_6x2` | 1 | 22 | – | 0 | fehlt | – |
| `reifenstapel_1x1` | 1 | 22 | – | 0 | fehlt | – |
| `reihenhaus_trennwand_1x4` | 1 | 49 | – | 0.25 | fehlt | – |
| `relief_giebel_jagdmotiv_2x1` | 1 | 11 | – | 0 | fehlt | – |
| `rettungswache_halle_wand_*` | 1 | 52 | – | 0.25 | fehlt | – |
| `rezeption_theke_klein_*` | 1 | 14 | – | 0.25 | fehlt | – |
| `rezeptur_arbeitstisch_2x1` | 1 | 23 | – | 0 | fehlt | – |
| `richterbank_3x1` | 1 | 70 | `ls_block_gericht_richterbank_3x2` | 0.5 | ähnlich, prüfen | abweichend (3.0×2.0×3.0) |
| `roentgen_geraet_2x2` | 1 | 07 | – | 0 | fehlt | – |
| `rohbau_stuetze_*` | 1 | 42 | – | 0.33 | fehlt | – |
| `rohr_*` | 1 | 46 | `ls_block_stahlstuetze_rohr_1x3_schief` | 0.5 | ähnlich, prüfen | n/a |
| `rollgitter_3x3` | 1 | 19 | – | 0 | fehlt | – |
| `rolltreppe_u_2x*` | 1 | 19 | – | 0.17 | fehlt | – |
| `rutsche_segment_*` | 1 | 63 | – | 0.33 | fehlt | – |
| `saal_buehne_4x2` | 1 | 13 | – | 0 | fehlt | – |
| `saegegatter_*` | 1 | 41 | – | 0 | fehlt | – |
| `saeulenportal_*` | 1 | 27 | – | 0 | fehlt | – |
| `sandsack_mauer_1x1` | 1 | 16 | – | 0.33 | fehlt | – |
| `sandsack_stapel_*` | 1 | 53 | – | 0.33 | fehlt | – |
| `sandstein_vollblock_*` | 1 | 70 | – | 0.25 | fehlt | – |
| `schalter_buero_klein_*` | 1 | 26 | – | 0.25 | fehlt | – |
| `schalter_theke_*` | 1 | 18 | – | 0.33 | fehlt | – |
| `schalter_theke_panzerglas_gerade_1x1` | 1 | 25 | `ls_block_schalter_panzerglas_2x1` | 0.5 | ähnlich, prüfen | ok |
| `schaufenster_plakat_*` | 1 | 10 | – | 0.33 | fehlt | – |
| `schaufensterband_*` | 1 | 19 | – | 0 | fehlt | – |
| `scheinwerfer_mast_1x1` | 1 | 08 | – | 0.33 | fehlt | – |
| `scheune_balken_binder_1x1` | 1 | 02 | – | 0 | fehlt | – |
| `scheune_binder_*` | 1 | 49 | – | 0 | fehlt | – |
| `schiebetor_6x2_5` | 1 | 17 | `ls_block_schiebetor_werkstatt_3x3` | 0.5 | ähnlich, prüfen | abweichend (3.0×3.0×6.2) |
| `schiesskino_stand_1x1` | 1 | 11 | – | 0 | fehlt | – |
| `schild_abschleppdienst_24h_2x1` | 1 | 22 | `ls_block_schild_hinweis_24h_1x1` | 0.5 | ähnlich, prüfen | abweichend (0.5×1.0×0.1) |
| `schild_abteilung_haengend_2x1` | 1 | 15 | – | 0.25 | fehlt | – |
| `schild_amt_gross_4x1` | 1 | 27 | – | 0.25 | fehlt | – |
| `schild_amtsgericht_*` | 1 | 70 | – | 0.25 | fehlt | – |
| `schild_ausfahrt_freihalten_1x1` | 1 | 04 | `ls_block_schild_hinweis_ausfahrt_1x1` | 0.5 | ähnlich, prüfen | ok |
| `schild_ausleger_baeckerei_1x1` | 1 | 03 | `ls_block_schild_fassade_ausleger_2x1_weiss` | 0.4 | ähnlich, prüfen | ok |
| `schild_ausleger_buch_1x1` | 1 | 31 | `ls_block_schild_fassade_ausleger_2x1_weiss` | 0.4 | ähnlich, prüfen | ok |
| `schild_ausleger_gastro_*` | 1 | 31 | `ls_block_schild_fassade_ausleger_2x1_weiss` | 0.4 | ähnlich, prüfen | n/a |
| `schild_ausleger_jagd_1x1` | 1 | 11 | `ls_block_schild_fassade_ausleger_2x1_weiss` | 0.4 | ähnlich, prüfen | ok |
| `schild_ausleger_metzgerei_1x1` | 1 | 32 | `ls_block_schild_fassade_ausleger_2x1_weiss` | 0.4 | ähnlich, prüfen | ok |
| `schild_bahnhof_emaille_2x1` | 1 | 18 | – | 0.25 | fehlt | – |
| `schild_bank_relief_3x1` | 1 | 25 | – | 0.25 | fehlt | – |
| `schild_basaltwerk_*` | 1 | 65 | – | 0.25 | fehlt | – |
| `schild_bergmann_3x1` | 1 | 29 | – | 0.25 | fehlt | – |
| `schild_camping_braun_*` | 1 | 40 | – | 0.2 | fehlt | – |
| `schild_depot_tor_3x1` | 1 | 08 | – | 0.2 | fehlt | – |
| `schild_einfahrt_firma_2x1` | 1 | 17 | `ls_block_schild_hinweis_einfahrt_1x1` | 0.5 | ähnlich, prüfen | abweichend (0.5×1.0×0.1) |
| `schild_emaille_bier_2x1` | 1 | 34 | – | 0.25 | fehlt | – |
| `schild_energieverbund_*` | 1 | 58 | – | 0.25 | fehlt | – |
| `schild_fahrschule_l_*` | 1 | 37 | – | 0.2 | fehlt | – |
| `schild_fassade_armysurplus_4x1` | 1 | 16 | `ls_block_schild_fassade_ausleger_2x1_weiss` | 0.4 | ähnlich, prüfen | abweichend (0.1×0.8×1.1) |
| `schild_fassade_wache_3x1` | 1 | 04 | `ls_block_schild_fassade_ausleger_2x1_weiss` | 0.4 | ähnlich, prüfen | abweichend (0.1×0.8×1.1) |
| `schild_forsthaus_*` | 1 | 41 | – | 0.25 | fehlt | – |
| `schild_freibad_eingang_*` | 1 | 39 | – | 0.2 | fehlt | – |
| `schild_friedhof_tor_2x1` | 1 | 05 | `ls_block_friedhof_tor_doppel_3x2` | 0.5 | ähnlich, prüfen | abweichend (3.0×2.0×3.1) |
| `schild_halle_nummer_1x1` | 1 | 28 | – | 0.2 | fehlt | – |
| `schild_haltestelle_rvb_*` | 1 | 55 | – | 0.25 | fehlt | – |
| `schild_handwerk_*` | 1 | 43 | – | 0.25 | fehlt | – |
| `schild_hofladen_*` | 1 | 44 | – | 0.25 | fehlt | – |
| `schild_hofladen_sb_2x1` | 1 | 02 | – | 0.2 | fehlt | – |
| `schild_hofname_torbogen_3x1` | 1 | 02 | – | 0.2 | fehlt | – |
| `schild_kalkwerk_*` | 1 | 45 | – | 0.25 | fehlt | – |
| `schild_landhandel_*` | 1 | 35 | – | 0.25 | fehlt | – |
| `schild_messing_kanzlei_1x1` | 1 | 26 | – | 0.2 | fehlt | – |
| `schild_naturcamping_*` | 1 | 64 | – | 0.25 | fehlt | – |
| `schild_nordchem_*` | 1 | 46 | – | 0.25 | fehlt | – |
| `schild_parken_*` | 1 | 10 | – | 0.25 | fehlt | – |
| `schild_pfarrbuero_1x1` | 1 | 05 | – | 0.25 | fehlt | – |
| `schild_polizei_stern_*` | 1 | 50 | – | 0.25 | fehlt | – |
| `schild_praxis_messing_1x1` | 1 | 24 | – | 0.2 | fehlt | – |
| `schild_reifen_bauer_2x1` | 1 | 22 | – | 0.33 | fehlt | – |
| `schild_sammelpunkt_*` | 1 | 54 | – | 0.25 | fehlt | – |
| `schild_schule_*` | 1 | 67 | – | 0.33 | fehlt | – |
| `schild_sperrgebiet_zaun_2x1` | 1 | 08 | – | 0.2 | fehlt | – |
| `schild_therme_*` | 1 | 63 | – | 0.25 | fehlt | – |
| `schild_touristisch_braun_1x2` | 1 | 05 | – | 0.2 | fehlt | – |
| `schild_wegweiser_braun_touristisch_*` | 1 | 38 | – | 0.17 | fehlt | – |
| `schild_wegweiser_rezeption_1x1` | 1 | 14 | – | 0.2 | fehlt | – |
| `schild_zimmer_frei_1x1` | 1 | 13 | – | 0.2 | fehlt | – |
| `schlachtraum_arbeitstisch_edelstahl_2x1` | 1 | 32 | – | 0.25 | fehlt | – |
| `schlauch_regal_2x2` | 1 | 04 | – | 0.33 | fehlt | – |
| `schlauchturm_*` | 1 | 51 | `ls_block_schlauchturm_segment_3x3x4` | 0.5 | ähnlich, prüfen | n/a |
| `schlauchturm_segment_3x3x4` | 1 | 04 | `ls_block_schlauchturm_segment_3x3x4` | 1 | gleich (ID im Index) | ok |
| `schleuse_*` | 1 | 46 | – | 0 | fehlt | – |
| `schleuse_doppeltor_5x4` | 1 | 69 | – | 0 | fehlt | – |
| `schliessfach_wand_*` | 1 | 59 | – | 0.33 | fehlt | – |
| `schnittplatz_*` | 1 | 72 | – | 0 | fehlt | – |
| `schornstein_ziegel_1x3` | 1 | 49 | – | 0.33 | fehlt | – |
| `schotter_haufen_*` | 1 | 45 | – | 0.33 | fehlt | – |
| `schranke_hof_*` | 1 | 50 | – | 0.33 | fehlt | – |
| `schrottplatz_zaun_hoch_*` | 1 | 22 | – | 0.25 | fehlt | – |
| `schulung_tafel_gross_2x1` | 1 | 04 | – | 0.25 | fehlt | – |
| `schulungsraum_tafel_*` | 1 | 37 | – | 0.25 | fehlt | – |
| `schuppen_holz_*` | 1 | 49 | – | 0.33 | fehlt | – |
| `schweissplatz_*` | 1 | 42 | – | 0 | fehlt | – |
| `sektionaltor_5x4` | 1 | 15 | – | 0 | fehlt | – |
| `sendemast_gitter_*` | 1 | 71 | – | 0 | fehlt | – |
| `showroom_beratungstisch_2x1` | 1 | 12 | – | 0.25 | fehlt | – |
| `showroom_decke_spot_*` | 1 | 12 | – | 0.25 | fehlt | – |
| `showroom_podest_3x6` | 1 | 12 | – | 0.25 | fehlt | – |
| `silo_getreide_*` | 1 | 77 | – | 0.33 | fehlt | – |
| `silo_getreide_4x4_hoch` | 1 | 35 | – | 0.25 | fehlt | – |
| `silo_klein_trichter_2x2` | 1 | 02 | `ls_block_silo_trichter_2x2` | 0.67 | gleich wie | ok |
| `solarpanel_dach_*` | 1 | 43 | `ls_block_dach_solarpanel_2x1` | 1.0 | gleich wie | n/a |
| `speisekarte_aushang_kasten_1x1` | 1 | 13 | – | 0.25 | fehlt | – |
| `spielgeraet_rutsche_*` | 1 | 68 | – | 0 | fehlt | – |
| `stacheldraht_aufsatz_*` | 1 | 16 | – | 0.25 | fehlt | – |
| `stahlgeruest_*` | 1 | 45 | – | 0 | fehlt | – |
| `stahlstuetze_*` | 1 | 15 | `ls_block_stahlstuetze_rohr_1x3_schief` | 0.5 | ähnlich, prüfen | n/a |
| `stall_box_holz_2x2` | 1 | 02 | – | 0.25 | fehlt | – |
| `stallbox_*` | 1 | 49 | – | 0 | fehlt | – |
| `stammtisch_rund_1x1` | 1 | 13 | – | 0.33 | fehlt | – |
| `steg_gitterrost_*` | 1 | 76 | `ls_block_gitterrost_steg_1x1` | 1.0 | gleich wie | n/a |
| `steinofen_pizza_2x2` | 1 | 31 | – | 0 | fehlt | – |
| `stellflaeche_decal_*` | 1 | 21 | – | 0 | fehlt | – |
| `stellplatz_markierung_halle` | 1 | 04 | – | 0 | fehlt | – |
| `streuobst_baum_*` | 1 | 44 | – | 0 | fehlt | – |
| `streusalz_haufen_*` | 1 | 55 | – | 0.33 | fehlt | – |
| `studio_mischpult_2x1` | 1 | 71 | – | 0.33 | fehlt | – |
| `sudkessel_kupfer_2x2` | 1 | 34 | – | 0.33 | fehlt | – |
| `tafel_gesundheitsamt_2x1` | 1 | 07 | – | 0.25 | fehlt | – |
| `tafel_wand_3x2` | 1 | 67 | – | 0.33 | fehlt | – |
| `tagungssaal_buehne_*` | 1 | 39 | – | 0 | fehlt | – |
| `tank_boden_2x2` | 1 | 08 | – | 0.33 | fehlt | – |
| `tank_zylinder_4x4_*` | 1 | 46 | – | 0.33 | fehlt | – |
| `tankbehaelter_3x3_*` | 1 | 35 | – | 0 | fehlt | – |
| `tankdeckel_*` | 1 | 09 | – | 0 | fehlt | – |
| `tankstelle_zapfsaeule_1x2` | 1 | 01 | `ls_block_tankstelle_zapfsaeule_1x2` | 1 | gleich (ID im Index) | ok |
| `tarnnetz_haengend_3x3` | 1 | 16 | – | 0.33 | fehlt | – |
| `technik_kessel_2x2` | 1 | 07 | – | 0 | fehlt | – |
| `teigknetmaschine_1x1` | 1 | 03 | – | 0 | fehlt | – |
| `teile_ausgabe_theke_2x1` | 1 | 12 | – | 0 | fehlt | – |
| `teile_theke_gerade_1x1` | 1 | 22 | – | 0.25 | fehlt | – |
| `teileregal_hoch_2x1x3` | 1 | 22 | – | 0.33 | fehlt | – |
| `terrasse_holz_*` | 1 | 49 | – | 0.33 | fehlt | – |
| `terrasse_holz_3x4` | 1 | 14 | – | 0.33 | fehlt | – |
| `therme_glasfront_*` | 1 | 63 | – | 0 | fehlt | – |
| `tiefkuehltruhe_2x1` | 1 | 10 | – | 0 | fehlt | – |
| `trafo_gross_*` | 1 | 58 | – | 0.33 | fehlt | – |
| `tresen_polizei_*` | 1 | 50 | – | 0.33 | fehlt | – |
| `tresor_schliessfachwand_2x2` | 1 | 25 | – | 0.33 | fehlt | – |
| `tribuene_stufe_*` | 1 | 74 | – | 0 | fehlt | – |
| `truckerlounge_sofa_3x1` | 1 | 09 | – | 0 | fehlt | – |
| `turbine_deko_*` | 1 | 58 | – | 0 | fehlt | – |
| `turm_glockenstuhl_3x3` | 1 | 05 | – | 0.33 | fehlt | – |
| `turmdrehkran_segment_*` | 1 | 42 | – | 0.33 | fehlt | – |
| `turnhalle_boden_*` | 1 | 67 | – | 0.33 | fehlt | – |
| `tv_wand_3x2` | 1 | 30 | – | 0.33 | fehlt | – |
| `uebungswand_kletter_3x3` | 1 | 04 | – | 0 | fehlt | – |
| `uhr_temperatur_saeule_1x4` | 1 | 25 | – | 0 | fehlt | – |
| `umkleide_kabine_*` | 1 | 39 | – | 0 | fehlt | – |
| `umkleide_spind_1x2` | 1 | 10 | – | 0.33 | fehlt | – |
| `unterkunft_wand_vollblock_oliv_*` | 1 | 73 | – | 0.33 | fehlt | – |
| `unterstand_pfosten_dach_*` | 1 | 49 | – | 0.25 | fehlt | – |
| `veranda_holz_*` | 1 | 13 | – | 0.33 | fehlt | – |
| `verladerampe_*` | 1 | 56 | – | 0 | fehlt | – |
| `verzeichnis_tafel_2x2` | 1 | 19 | – | 0.25 | fehlt | – |
| `vitrine_glas_gerade_1x1` | 1 | 11 | `ls_block_vordach_glas_gerade_3x1` | 0.5 | ähnlich, prüfen | ok |
| `vorbau_fachwerk_*` | 1 | 32 | – | 0.33 | fehlt | – |
| `vordach_blende_leuchtkasten_3x1` | 1 | 09 | `ls_block_vordach_stahl_blende_2x1` | 0.5 | ähnlich, prüfen | abweichend (2.0×0.4×0.1) |
| `vordach_glas_gerade_3x1` | 1 | 03 | `ls_block_vordach_glas_gerade_3x1` | 1 | gleich (ID im Index) | ok |
| `vorfuehrplatz_*` | 1 | 12 | – | 0 | fehlt | – |
| `vorzelt_blech_*` | 1 | 14 | – | 0.33 | fehlt | – |
| `waage_justitia_relief_2x2` | 1 | 70 | – | 0 | fehlt | – |
| `waage_kasse_1x1` | 1 | 03 | – | 0.33 | fehlt | – |
| `wachturm_holz_3x3x9` | 1 | 08 | `ls_block_wachturm_holz_3x3x9` | 1 | gleich (ID im Index) | ok |
| `waffenschrank_huelle_1x2` | 1 | 11 | – | 0 | fehlt | – |
| `wagen_rueckgabe_1x1` | 1 | 10 | – | 0.33 | fehlt | – |
| `wagenbox_unterstand_3x1` | 1 | 10 | – | 0 | fehlt | – |
| `walmdach_*` | 1 | 25 | – | 0 | fehlt | – |
| `wand_vertaefelung_vollblock_*` | 1 | 11 | `ls_block_wand_vollblock_klinker_ecke_1x1` | 0.4 | ähnlich, prüfen | n/a |
| `wandsafe_1x1` | 1 | 10 | – | 0 | fehlt | – |
| `wappen_rabe_relief_2x2` | 1 | 27 | – | 0.2 | fehlt | – |
| `warnschild_militaer_1x1` | 1 | 08 | – | 0.33 | fehlt | – |
| `wartehaeuschen_holz_*` | 1 | 56 | – | 0.33 | fehlt | – |
| `wasch_stand_lkw_hochdruck_2x2` | 1 | 09 | – | 0 | fehlt | – |
| `waschhaus_kabine_*` | 1 | 14 | – | 0 | fehlt | – |
| `waschportal_pkw_4x4` | 1 | 12 | – | 0 | fehlt | – |
| `wasserwanne_regentonne_1x1` | 1 | 02 | – | 0 | fehlt | – |
| `wc_aussen_tuer_beschildert_1x2` | 1 | 09 | – | 0.2 | fehlt | – |
| `wegweiser_gross_b47_2x3` | 1 | 09 | `ls_block_wegweiser_gross_b47_2x3` | 1 | gleich (ID im Index) | ok |
| `wegweiser_holz_1x2` | 1 | 02 | – | 0.33 | fehlt | – |
| `wegweiser_klinik_*` | 1 | 07 | – | 0.25 | fehlt | – |
| `weidetor_1x2` | 1 | 02 | – | 0 | fehlt | – |
| `wellblech_halle_wand_vollblock_*` | 1 | 16 | – | 0.33 | fehlt | – |
| `werkbank_buechsenmacher_2x2` | 1 | 11 | `ls_block_werkbank_rostig_1x1` | 0.5 | ähnlich, prüfen | abweichend (1.0×0.8×0.7) |
| `werkstatt_bruecke_tor_5x3_rolltor` | 1 | 12 | – | 0.25 | fehlt | – |
| `werkstatt_hobelbank_*` | 1 | 67 | – | 0.33 | fehlt | – |
| `werkzeug_verleih_theke_*` | 1 | 29 | – | 0 | fehlt | – |
| `werkzeugbank_klein_1x1` | 1 | 49 | – | 0.33 | fehlt | – |
| `wimpelkette_*` | 1 | 21 | – | 0 | fehlt | – |
| `windrad_klein_mast_1x8` | 1 | 02 | – | 0.25 | fehlt | – |
| `windsack_mast_*` | 1 | 75 | `ls_block_flugplatz_windsack_mast_1x3` | 0.67 | gleich wie | n/a |
| `wirtshausschild_ausleger_hirsch_2x2` | 1 | 13 | – | 0.17 | fehlt | – |
| `wohn_fertighaus_fassade_*` | 1 | 49 | – | 0.25 | fehlt | – |
| `wohnhaus_gaube_*` | 1 | 02 | – | 0.33 | fehlt | – |
| `wohnhaus_veranda_holz_*` | 1 | 02 | – | 0.25 | fehlt | – |
| `wohnmobil_vorzelt_*` | 1 | 40 | – | 0 | fehlt | – |
| `wohnwagen_deichsel_1x1` | 1 | 14 | – | 0 | fehlt | – |
| `wrack_stapel_2x3` | 1 | 22 | – | 0 | fehlt | – |
| `wurstregal_wand_2x1` | 1 | 32 | – | 0.33 | fehlt | – |
| `wäscheleine_pfosten_1x1` | 1 | 02 | – | 0.33 | fehlt | – |
| `zaehler_ausstellung_*` | 1 | 57 | – | 0 | fehlt | – |
| `zeitungsstaender_1x1` | 1 | 10 | – | 0 | fehlt | – |
| `zelle_tuer_gitter_1x2` | 1 | 50 | – | 0.25 | fehlt | – |
| `zelt_*` | 1 | 20 | – | 0 | fehlt | – |
| `zelt_sammelstelle_*` | 1 | 18 | – | 0 | fehlt | – |
| `ziegel_brauerei_vollblock_*` | 1 | 34 | – | 0.25 | fehlt | – |
| `ziegelhaus_alt_*` | 1 | 49 | – | 0 | fehlt | – |
| `zwinger_*` | 1 | 41 | – | 0 | fehlt | – |
