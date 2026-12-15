# Fehlliste Landtank 24h (Plan 01) – für den Block-Bauer

Qualität und Konventionen wie `FEHLLISTE_06_rudis_werkstatt.md`. Vollblock (S23 a), Anti-Low-Poly (S23 b), jede Lampe Lord 15.12.

| Nr | ID-Vorschlag | Maß (B×H×T) | Material/Optik | Zustände | Gebraucht von | Prio |
|---|---|---|---|---|---|---|
| TK-01 | `ls_block_preismast_1x5` und `ls_block_preisstele_1x3` (Typen wechseln je Variante) | 1×5 / 1×3 | Stahlmast, Preistafel-Kasten mit austauschbarer Textur (3 Lore-Zeilen Diesel/Super E10/Propan), Aluprofil, kein Neon-Bunt | intakt, Tafel zerbrochen, umgekippt | alle V1–V5, Textur je Variante | **A** |
| TK-02 | `ls_block_vordach_stahl_gerade_3x1`, `_ecke_1x1`, `_ende_1x1` (+ `ls_block_vordach_blende_3x1`) | 3×0,3 | Stahlblech-Kragdach, Leuchtenaussparung, Regenrinne am Ende | intakt, eingebrochen (1 Feld), am Boden | Zapfinsel-Vordach (14×8 aus Modulen), Eingang | **A** (W14 #3–5 der Katalogliste, Prio A) |
| TK-03 | `ls_block_vordach_einbauleuchte_1x1` | 1×0,1 | Einbauleuchte Vordachuntersicht, gedeckt | intakt, flackernd, fehlt | Vordach ≥6 Stück | **A** (Lampenpflicht Lord 15.12.) |
| TK-04 | `ls_block_waschanlage_portal_5x4` + Bürstenrolle | 5×4×1 | Portalwaschanlage (Durchfahrt 4×3), Bürsten, Rohre, verwittert | intakt, defekt/Bürste fehlt | V1 Waschhalle | B (nur V1) |
| TK-05 | `ls_block_gasflaschenkaefig_3x2` | 3×2×2 | Gitterkäfig mit Vorhängeschloss, Propanflaschen-Rack (echte PBR-Flaschen; S23 b: alter Kasten-Käfig entfernt) | intakt, verbogen/leer | V3, V1, V4 | **A** |
| TK-06 | `ls_block_poller_stahl_1x1`, `ls_block_prellbock_zapfinsel_2x1` | 0,2×1 Poller, Beton-Prellbock | Stahlrohr rot/weiß verblasst, Betonsockel | intakt, abgeknickt | Insel, Shop-Ecke | B |
| TK-07 | `ls_block_domschacht_deckel_1x1` (Bodenblock/Decal) | 1×0,02×1 | Tankdeckel-Kanaldeckel, Zahlen | intakt, offen | Vorplatz | C |
| TK-08 | `ls_block_luftdruck_saeule_1x1` | 1×1,6×1 | Luftdruck-/Wassersäule | intakt, defekt | Vorplatz | C |
| TK-09 | `ls_block_fassade_abschlussprofil_blech_1x3` (W14 #12) | 1×3 | Blechattika-Kante | intakt, abgerissen | V1/V2 Flachdach | B (gleich WS-07) |
| TK-10 | `ls_block_stahltuer_lager_1x2` mit Außenstufe | 1×2 | Stahltür (✓ `stahltuer_industrie_1x2`) – nur Stufe/Schwelle prüfen | – | Lager-Außentür | prüfen |
| TK-11 | Kassentheke, Getränkeregal voll, Snackregal voll, Kühltruhe (Eis) als **echte PBR-Modelle** | Raster 1×1 / 2×2 | `fab:regal_drinks` (S23 b), Sketchfab `regal_chips`/`regal_getraenke`/`gondel` (CC BY, Urheber in LIZENZEN.md), `CashRegister_01` (CC0); Eistruhe fehlt | intakt, umgekippt, leer | Shop | **A** (Modelle, Asset-Verteiler) |
| TK-12 | Hängeleuchte Shop, Lager, WC-Wandleuchte | 1×1 | wie WM-11 / WS-10 | | alle Räume | **A** |
| TK-13 | Zeitungsständer, Zigarettenautomat, Kassenbon-Plakate, Angebots-Aufsteller | Deko | **fehlt** (Deko-Sets) | | Shop | C |
| TK-14 | Hof-/Zaun: Hof-Metallzaun 2 m + Hoftor ✓; Maschendraht ✓; Holzzaun V3 ✓ | – | vorhanden | | Einfriedung | – |
| TK-15 | Wrackmodelle Vorplatz (Kleinbus, Limousine, Traktor) | echte Maße | Roh: `PAZ_652`, `ZIS_42`, `Doomsday_Pickup`; Limousine/Kombi fehlt | | Vorplatz | B |

## Kurzurteil
Start des Bauers blockiert durch TK-01, TK-02, TK-03, TK-05, TK-11 (Modell-Freigaben), TK-12. Rest B/C. Überschneidung mit Werkstatt: WS-01 (Wellblech-Vordach), WS-07 = TK-09, WS-10/TK-12 (Hallenleuchte) – einmal bauen, doppelt nutzen.

## Nachtrag Schilder (Lord 15.12.)
| Nr | ID-Vorschlag | Maß | Beschreibung | Zustände | Prio |
|---|---|---|---|---|---|
| TK-16 | `ls_block_schild_tankstelle_dach_3x1` (Vordachblende mit Schriftzug, Textur austauschbar) | 3×0,8×0,2 | Blechblende, Name + „24 h“, Rost/Verblassung | intakt, Buchstaben fehlen, abgerissen | **A** |
| TK-17 | `ls_block_schild_hinweis_1x1` (Rauchen verboten, Motor aus, Ein-/Ausfahrt, Hausnummer; 6 Texturvarianten) | 0,5×0,7 | Stahl/Emaille am Pfosten | intakt, verbogen | B |

## Erweiterung großzügig (Lord 15.12.: „nicht an Blöcken geizen“)
Prio B, wenn nicht anders vermerkt; Varianten sauber/verwittert/beschädigt.
| Nr | Block | Maß | Zweck / Variationen |
|---|---|---|---|
| TKx-01 | `ls_block_zapfsaeule_diesel_1x2`, `_super_1x2`, `_propan_1x2`, `_mit_ablage` (4 Typen), plus Schlauch/Holster-Varianten | 1×2 | Insel-Vielfalt (Basis `zapfsaeule_1x2` ✓ ist 1 Typ) |
| TKx-02 | `ls_block_zapfinsel_sockel_2x1`, `_ecke`, `_ende` (Betoninsel mit Prellbock/Rand) | 2×0,2×1 | Inseln als Block, S7-konform nur Randblöcke |
| TKx-03 | `ls_block_vordach_stahl_traeger_*` (Hauptträger, Querträger), `ls_block_vordach_stuetze_rund_1x4` | 1×4 | Vordach tragend aus Modulen (14×8 aus 3×1) |
| TKx-04 | `ls_block_vordach_holz_gerade_3x1`, `_ecke`, `_ende` + `ls_block_holzpfosten_vordach_1x4` | 3×… | V3/V5 Holzvordach (Plan: Holzpfosten) |
| TKx-05 | `ls_block_vordach_blende_leuchtkasten_3x1` (Leuchtkasten leer/zerbrochen, emissiv gedeckt) | 3×0,6 | Lampe, Marke |
| TKx-06 | `ls_block_tankstelle_kasse_theke_gerade_1x1`, `_ecke`, `_ende`, `_klappe` + Rauchwaren-Aufsatz | 1,00 breit Reihe | 3er-Kassenreihe (Plan) |
| TKx-07 | `ls_block_regal_getraenke_2x2`, `_snack_2x2`, `_konserven_2x2`, `_auto_zubehoer_2x2`, `_wand_2x1` (voll/halb/leer/umgekippt) | 2×2, H 2 | Ladenregale (Sketchfab CC BY roh vorhanden; Katalog nur Kühlregal) |
| TKx-08 | `ls_block_kuehltheke_wand_getraenke_2x2`, `ls_block_eistruhe_2x1`, `ls_block_tiefkuehl_1x2` | | Kühlung (Eistruhe wurde als Kasten entfernt → Neumodell) |
| TKx-09 | `ls_block_automat_getraenke_1x2`, `ls_block_automat_snack_1x2`, `ls_block_automat_kaffee_1x1`, `ls_block_zigaretten_automat_1x2` | 1×1/1×2 | Automaten (Raster Vending 1,2,1) |
| TKx-10 | `ls_block_wc_tuer_beschildert_1x2`, `ls_block_wc_spiegel_waschtisch_1x1`, `ls_block_wc_trockner_1x1`, `ls_block_wc_kabine_1x2` | | WC-Raum |
| TKx-11 | `ls_block_aussenwaschplatz_hochdruck_1x2`, `ls_block_staubsauger_muenz_1x1`, `ls_block_wasser_luft_saeule_1x1` | | Außenservice (Wasser, Luft, Staubsauger) |
| TKx-12 | `ls_block_waschhalle_bürsten_seite_1x4`, `ls_block_waschhalle_trockner_gebläse_2x4`, `ls_block_waschhalle_sprühbalken_1x4`, `ls_block_waschhalle_schiene_boden_4x1`, Technikraum-Pumpe/Tank | | V1 Waschhalle komplett |
| TKx-13 | `ls_block_tank_unterirdisch_domschacht_*` (3 Varianten, Deckel offen/zu), `ls_block_entlueftungsrohr_tank_1x4` (Entlüftungsmast) | 1×4 | typisches Tankstellen-Detail |
| TKx-14 | `ls_block_ablaufrinne_*` ✓ + `ls_block_oelabscheider_schacht_1x1` + `ls_block_gully_gitter_1x1` | | Bodenentwässerung |
| TKx-15 | `ls_block_propan_tank_stehend_1x2`, `ls_block_gasflaschen_rack_2x1` (Tausch, abschließbar), `ls_block_gasflaschen_automat_1x2` | | Gasflaschenverkauf (Lore) |
| TKx-16 | `ls_block_schild_oeffnungszeiten_tuer_1x1` (24 h), `ls_block_hinweis_rauchverbot_1x1`, `ls_block_notaus_saeule_1x1` + Feuerlöscher-Station 1×1 | | Sicherheit |
| TKx-17 | `ls_block_laterne_vordach_1x1`, `ls_block_flutlicht_mast_1x6`, `ls_block_strassenlaterne_peitsche_1x4` ✓ | | Beleuchtung außen (gedeckt) |
| TKx-18 | `ls_block_mulleimer_zapfinsel_1x1`, `ls_block_scheibenwaescher_eimer_1x1`, `ls_block_sandbox_streu_1x1` | | Deko |
| TKx-19 | `ls_block_parkplatz_markierung` Decals (Fischgräten, Behinderten, Pfeile) | Decal | Vorplatz (Textur, kein Block, S7) |
| TKx-20 | `ls_block_fahrzeug_wasch_stellplatz_markierung`, `ls_block_anfahrt_bordstein_1x1` | | Zufahrt |
| TKx-21 | `ls_block_lieferanten_tuer_stahl_1x2`, `ls_block_laderampe_klein_2x1` ✓ | | Lager/Anlieferung |
| TKx-22 | Wand-Vollblock-Set Putz/Ziegel/Holz/Wellblech (Ecken, T, Enden, Fenster-/Türblöcke), Sockel Klinker | | Vollblock-Pflicht wie WSx-28–30 |
| TKx-23 | `ls_block_dachlüfter_haube_1x1`, `ls_block_dach_attika_*` (✓ `dach_attika_k1`), `ls_block_schornstein_klein_1x2` | | Dach |
| TKx-24 | `ls_block_kiosk_schiebefenster_2x1` (Nachtverkauf-Fenster) | 2×1 | V4/V3 24-h-Luke |
| TKx-25 | `ls_block_tankstelle_ruine_*`: Vordach eingebrochen, Zapfsäule umgestürzt/aufgeplatzt, Waschportal verbogen, Preismast geknickt | | Zerstört/Völlig zerstört |
