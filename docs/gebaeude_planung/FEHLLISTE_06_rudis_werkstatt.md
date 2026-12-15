# Fehlliste Rudis Werkstatt (Plan 06) – für den Block-Bauer

Vorgabe Qualität: Stufe `_neue_bloecke` (Remaster, PBR 2K, `-col`, QS_CHECK je Paket, Anti-Low-Poly S23 b). Origin unten mittig, Front +Z, 1 Block = 1 m. Animierte Blöcke: Clips `open`/`close`, Taste E. Jeder Block braucht Zustände **intakt** und **beschädigt** (Schutt-/Trümmer-Variante für Zerstört/Ruine), IDs `ls_block_…`. Vorbild 7 Days nur als Referenz (nichts 1:1).
Prio A = Gebäude-Bauer kann ohne nicht starten. B = vor Abnahme nötig. C = Aufwertung.

## Blöcke (Block-Bauer)
| Nr | ID-Vorschlag | Maß (B×H×T) | Material/Optik | Zustände | Brauchen Variationen | Prio |
|---|---|---|---|---|---|---|
| WS-01 | `ls_block_vordach_wellblech_gerade_3x1`, `_ecke_1x1`, `_ende_1x1` | 3×0,3 Kragdach, Neigung ≥3 % zur Rinne | verzinktes/rostiges Wellblech auf Stahlpfetten, Rinnenansatz am Ende | intakt, verbeult/Loch, abgerutscht (schräg) | V5 (Carport, Hauptdach), V3 (Anbau), Tankstelle ähnlich | **A** (steht schon in SET_LUECKEN W14 #8/9, hier um Gerade/Ecke/Ende ergänzt) |
| WS-02 | `ls_block_vordach_stahl_stuetze_1x3` + Pfosten-Kopf | 1×3 (Stützenhöhe 3 licht) | Stahlprofil IPE/Rohr, Fußplatte, Rost | intakt, schief, abgeknickt | V5 Carport (Stahlstützen), Hallen-Vordach | **A** |
| WS-03 | `ls_block_rolltor_4x3` | 4×3 | Stahllamellen, Laufschienen, grau/oliv, Rost unten, **animiert** | intakt, verbogen halb offen, ausgerissen | V2/V5 (Tore 4×3), Plan 06 Abs. 2 | **A** (Katalog hat nur 3×3 und 5×4) |
| WS-04 | `ls_block_rolltor_kasten_3x1`, `_4x1`, `_5x1` + Zarge `ls_block_tor_zarge_*` | Breite wie Tor | Blechkasten über Sturz, Führungsschienen als Zarge | intakt, verbeult | alle Rolltore (W23, Prio B der SET-Analyse) | B |
| WS-05 | `ls_block_zaun_wellblech_gerade_2x2`, `_ecke_`, `_ende_` (Schrottzaun) | 2 m, H 2 | zusammengeflicktes Wellblech, Paletten, Stahlpfosten, Lücken-Variante | intakt, Lücke, umgekippt | Plan 06 „Schrott-Zaun“ (V1–V5, mind. 2 Varianten je Seed) | **A** |
| WS-06 | `ls_block_oberlicht_lichtband_2x1` (Fest, nicht klappbar) | 2×0,3×1 liegend, aneinanderreihbar | Wellplatten transluzent PC, Stahlrahmen, schmutzig | intakt, Loch/Scheibe fehlt | V1/V2 Satteldach „Oberlicht-Band“; Klappe `dach_oberlicht_klappe_2x1` ✓ nur 1× nötig | B |
| WS-07 | `ls_block_fassade_abschlussprofil_blech_1x3` (W14 #12) | 1×3 | Blech-Kantprofil für Flachdach/Fassadenabschluss | intakt, abgerissen | Halle, Büro, Tankstelle | B |
| WS-08 | `ls_block_werkzeugwand_2x2` | 2×2×0,1 (an Wand) | Lochblech, Hakenleiste, Silhouetten-Werkzeug (Schraubenschlüssel, Hammer, Zangen), PBR | intakt, halb leer, heruntergerissen | Halle (alle Var.) | B (`Tool_Storage_Board` Fab Maßstab falsch → neu bauen) |
| WS-09 | `ls_block_schweisstisch_2x1` | 2×1×0,9 | Stahlrost-Tisch, Spannklötze, Masseklemme, Schweißschutz-Platte | intakt, verbrannt/umgekippt | Halle | B |
| WS-10 | `ls_block_hallenleuchte_haengend_1x1` | Länge 1,2 an Kette, Käfig/Wanne | Leuchtstoffwanne alt, Käfig, leuchtet gedeckt (Emission ≤ niedrig, S19 a) | intakt, flackernd, abgehängt/zerbrochen | Lampenpflicht Halle (3–4 je Halle) | **A** (Lord 15.12. Lampe je Raum) |
| WS-11 | `ls_block_wandleuchte_aussen_1x1` (Bulkhead/Käfig) | 1×1 | Käfig-Wandleuchte, Aluminium | intakt, zerbrochen | Außenleuchten Tor/Büro (Fab-Bulkhead roh, Prüfung durch Verteiler) | B |
| WS-12 | `ls_block_stahlregal_lager_1x2` (Reihenmöbel 1,00 breit) | 1×2×0,6 (H 2) | Lochregal Stahl, Fachböden, Teile-Kartons optional | intakt, umgekippt, leer | Teilelager (Raster: Ladenregal 1×2×2 hoch) | **A** (`steel_frame_shelves` CC0 roh vorhanden → Umwandlung genügt, wenn 1,00 breit) |
| WS-13 | `ls_block_container_buerowand_*` (Modul) | 3×1×… | Bürocontainer-Wandmodul (Blech, nur Wand/Aussparung; Fenster und Tür als eigene Blöcke eingesetzt, Lord 15.12. 20:06) (V5) | intakt, verbeult | V5 „Büro im Container-Look“; Alternative: Basisblöcke BMat.Blech mit Fensterblock → Bauer darf selbst bauen, dann entfällt WS-13 | C |
| WS-14 | `ls_block_seecontainer_6x2` (Lager V5/Hof) | 6×2,6×2,4 | Frachtcontainer, Rost, Doppeltür animiert | intakt, offen, umgekippt | V5, Hof | C |

## Modelle / Props (Asset-Verteiler, nicht Block-Bauer; hier nur zur Übersicht)
Status laut `assets/KATALOG.md` und `_realistische_props`: **Roh** = vorhanden, umwandeln; **fehlt** = Asset-Suche.
| Nr | Teil | Maß (Raster) | Status | Prio |
|---|---|---|---|---|
| WM-01 | Werkbank (rostig) | 2×1×2 (Station 2,2,1) | Roh `werkbank_rostig` (`_realistische_props`) | A |
| WM-02 | Werkzeugwagen | 1×1×1 | Roh `tool_cart` | A |
| WM-03 | Schraubstock/Amboss (Deko) | auf Werkbank | Roh `bench_vice_01`, `old_drill_press` | B |
| WM-04 | Reifen/Reifenstapel | 1×1 (H 1–2) | Roh `old_tyre`, `rusted_wheel_rim_01/02`; Fab-Reifenhaufen zu groß (24 m) | B |
| WM-05 | Ölfass (rund) | 1×1 | Roh `rostfass`, `dm:fass_rotweiss` ✓ (S23 b: runde Fässer, keine eckigen) | A |
| WM-06 | Benzin-/Ölkanister | Klein | Roh `metal_jerrycan_green` | B |
| WM-07 | Kompressor | 1×1 | Fab 13 m Maßstab falsch / 1 Mio. Poly → Umwandlung mit Skala + LOD nötig | B |
| WM-08 | Notstromgenerator | 1×1 | Roh `portable_generator` | C |
| WM-09 | Büro: Schreibtisch, Aktenschrank, Bürostuhl, Spind | 2×1 / 1×2 / 1×1 | `_3c_tmp/schreibtisch_1/2` (QS_CHECK vorhanden, Stand: Katalog nennt sie); Aktenschrank/Spind Fab roh | A |
| WM-10 | WC, Waschtisch | 1×1 | `_3c_tmp/waschtisch`, `wc` ENDFREIGABE (KATALOG 9.12.) | A |
| WM-11 | Hänge-/Tischlampe (Büro, WC) | 1×1 | `_3c_tmp/haengeleuchte`, `tischlampe_buero` | A |
| WM-12 | Kaffeemaschine/Espresso | 1×1 auf Möbel | Fab-Espresso roh (9.12.) | C |
| WM-13 | Fahrzeug auf Bühne (Pkw/Kombi), Oldtimer | echte Maße | Roh: `Doomsday_Pickup_Truck`, `ZIS_42`, `PAZ_652`; Limousine/Kombi/Oldtimer **fehlt** | A (V1/V2/V4 ohne Auto = leere Bühne zulässig, Plan 06 Abs. 6) |
| WM-14 | Traktor (Landtechnik, V3) | echte Maße | **fehlt**, Scan-Traktor ausgeschlossen (KATALOG 8.12.) | B |
| WM-15 | Schrott: Autotür, Motorblock, Auspuff, Felgen | Streugut | teils Fab Wasteland (Lizenz „nur Unreal“, Ober-QS entscheidet) → Eigenbau als Deko-Set | B |
| WM-16 | Feuerlöscher, Erste-Hilfe-Kasten, Overall am Haken | Klein | **fehlt** (Deko-Sets) | C |

## Decals/Texturen (TA/VFX)
| Nr | Teil | Status | Prio |
|---|---|---|---|
| WD-01 | Ölfleck-Decals (frisch/alt/Spritzer) für Betonplatte | **fehlt** (Plan 06 Abs. 3 nennt Ölflecken) | A |
| WD-02 | TÜV-Plakat, Kalender, „Wenn’s klappert, komm zu Rudi!“-Schild (Holztafel, handgemalt) | **fehlt** (Schildtafel aus bb_45-Gerüst: `bb_block_tafel_holz_*` ✓, Motiv bb_45 ✓) | B |
| WD-03 | Betonplatte Werkstattboden: rauer als „zu glatt“ (S23 i offen) | offen laut S23 i | A |
| WD-04 | Innenputz glatter für Büro (S23 i) | offen | B |

## Kurzurteil
Prio A, die den Start des Bauers blockieren: WS-01, WS-02, WS-03, WS-05, WS-10, WS-12 (Umwandlung), WD-01, WD-03; Modelle WM-01/02/05/09/10/11 Freigabe prüfen. Rest B/C dürfen als „später nachgerüstet“ im Bau-Blatt vermerkt bleiben (keine Platzhalter bauen).

## Nachtrag Schilder (Lord 15.12.: jedes Nicht-Privatgebäude braucht ein Schild)
| Nr | ID-Vorschlag | Maß | Beschreibung | Zustände | Prio |
|---|---|---|---|---|---|
| WS-15 | `ls_block_schild_fassade_ausleger_2x1` und `_wand_3x1` (Textur austauschbar je Gebäude) | 2×0,6 / 3×0,8 | Blech/Holz-Firmenschild, Rahmen mit Schrauben, Rost, matt (S19 a) | intakt, schief (eine Kette), abgerissen | **A** |
| WS-16 | `ls_block_schild_hof_1x1` (Hofschild/Öffnungszeiten/Verbot/Parken, 6 Varianten per Textur) | 0,6×0,8 am Pfosten | Stahlpfosten + Emailleschild verblasst | intakt, verbogen, umgekippt | B |

## Erweiterung großzügig (Lord 15.12.: „nicht an Blöcken geizen“)
Alle Einträge Prio B, wenn nicht anders vermerkt. Jeder Block mit Varianten sauber/verwittert/beschädigt (Material-Varianten per Textur, wo möglich, spart Geometrie).
| Nr | Block | Maß | Zweck / Variationen |
|---|---|---|---|
| WSx-01 | `ls_block_hebebuehne_zweisaeulen_3x2` Zusatzvarianten: unten, halb hoch, ganz oben | 3×2 (✓ Basis, Stellungen fehlen) | Fahrzeug auf Bühne in 3 Höhen; animiert E |
| WSx-02 | `ls_block_hebebuehne_scherenbuehne_3x2` (Unterflur/Schere) | 3×2×0,3 | V2/V4, Plan nennt Bühne oder Grube |
| WSx-03 | `ls_block_wagenheber_rollwagenheber_1x1` + Unterstellbock | 1×1 | Streugut/Boden |
| WSx-04 | `ls_block_motorkran_werkstattkran_1x2` (Motorheber) | 1×2×2 | Halle, Oldtimer-Motor |
| WSx-05 | `ls_block_reifenmontiermaschine_1x1`, `ls_block_wuchtmaschine_1x1` | 1×1 | Reifenservice (Plan Teilelager) |
| WSx-06 | `ls_block_werkbank_holz_alt_2x1`, `_stahl_2x1`, `_ecke_2x2` | 2×1 | 3 Werkbank-Typen, V3 Holz, V5 Stahl |
| WSx-07 | `ls_block_werkzeugschrank_rollbar_1x1`, `ls_block_werkzeugwagen_offen_1x1` | 1×1 | Schubladen offen/zu |
| WSx-08 | `ls_block_teileregal_schubladen_1x2`, `ls_block_teileregal_offen_2x2`, `ls_block_regal_ecke_1x1` | Raster | Teilelager: Schrauben, Filter, Zündkerzen (Lore Kolben & Co. Karton) |
| WSx-09 | `ls_block_batterie_lader_1x1`, `ls_block_oelwechsel_auffangwanne_1x1`, `ls_block_oelfass_pumpe_1x1` | 1×1 | Betrieb |
| WSx-10 | `ls_block_schlauchtrommel_druckluft_1x1`, `ls_block_kompressor_stehend_1x1` (Modell siehe WM-07) | 1×1 | Druckluft |
| WSx-11 | `ls_block_absauganlage_auspuff_rohr_1x1` (Deckenschiene, Schlauch) | 1×1 | Abgas-Absaugung über Bühne |
| WSx-12 | `ls_block_abwasser_oelabscheider_deckel_1x1` | 1×1 | Boden |
| WSx-13 | `ls_block_halle_stahlbinder_1x1`, `ls_block_halle_kranbahn_1x6` + Laufkatze | 1×… | Hallenträger sichtbar V1/V3; Kranbahn V2 |
| WSx-14 | `ls_block_tor_nebentuer_in_tor_1x2` (Schlupftür im Rolltor) | 1×2 | Tor-Variante |
| WSx-15 | `ls_block_scheunentor_5x3` Holz-Variante mit Beschlag/Zarge | 5×3 | V3 (Basis ✓ Öffnung, Optik/Anim prüfen) |
| WSx-16 | `ls_block_garagentor_holz_flueg_el_4x3` (Flügeltor) | 4×3 | V4 Hinterhof, V2 |
| WSx-17 | `ls_block_fenster_werkstatt_stahlsprossen_2x1`, `ls_block_fenster_glasbaustein_1x1`, `ls_block_fenster_oberlicht_halle_3x1` | 2×1 / 1×1 | Hallenfenster Stahlsprossen, Glasbaustein V2 |
| WSx-18 | `ls_block_dachluke_aufstieg_1x1` + `ls_block_leiter_dach_1x4` + Kaefigleiter ✓ | 1×1 | Dachluke (Plan 06 Abs. 5 Zugang) |
| WSx-19 | `ls_block_schornstein_stahlrohr_1x3`, `ls_block_dachentlueftung_firsthaube_2x1` | | Ofen/Abgas, V2 Ziegelhalle |
| WSx-20 | `ls_block_regentonne_1x1`, `ls_block_fallrohr_auslauf_regentonne` | 1×1 | Fallrohr-Abschluss |
| WSx-21 | `ls_block_stromkasten_zaehler_1x1`, `ls_block_sicherungskasten_innen_1x1`, `ls_block_verteiler_baustrom_1x2` ✓ | | Haustechnik |
| WSx-22 | `ls_block_heizung_gasstrahler_1x1`, `ls_block_heizkoerper_alt_1x1`, `ls_block_kuehlwasser_verteiler` | | Beheizung |
| WSx-23 | `ls_block_umkleide_spind_1x2` (verbeult), `ls_block_bank_umkleide_2x1` | Raster 1,2,1 | Personalraum |
| WSx-24 | `ls_block_kaffeeecke_theke_2x1`, `ls_block_waschbecken_werkstatt_1x1` (Handwaschbecken mit Seifenspender) | 1×1 | Büro/Halle |
| WSx-25 | `ls_block_tuev_plakette_tafel_1x1`, `ls_block_regal_zeitschriften_1x1` | | Annahme/Büro |
| WSx-26 | `ls_block_theke_annahme_gerade_2x1`, `_ecke_1x1`, `_ende_1x1` | 1,00 breit Reihe | Annahmetresen |
| WSx-27 | `ls_block_oldtimer_stellplatz_markierung` (Bodenblock Decal Linien) | Decal | Boden |
| WSx-28 | `ls_block_wellblech_wand_vollblock_1x3`, `_ecke`, `_ende`, `_t` (Vollblock-Wandset Wellblech) | 1×3 | V3/V5 Fassade in Vollblock; passend zu `q_r8` Außenwand-Familie |
| WSx-29 | `ls_block_fassade_ziegel_vollblock_*` Verblend-Varianten sauber/rußig/ausgeblüht (BMat-Varianten statt Geometrie) | | V2 |
| WSx-30 | `ls_block_sockel_beton_*`, `ls_block_klinker_sockel_*` (S23 f Klinkersockel) | | alle |
| WSx-31 | `ls_block_rampe_halleneinfahrt_3x1` (Anfahrkeil, Bordstein abgesenkt) | 3×0,2×1 | Tor-Zufahrt |
| WSx-32 | `ls_block_bordstein_absenkung_1x1`, `ls_block_gehweg_platte_1x1` (Vorhof-Details) | Boden | nur wenn Textur nicht reicht (S7: Straßen bleiben Textur) |
| WSx-33 | `ls_block_hoftor_schiebe_4x2` (Schiebetor Zaun), `ls_block_zaun_pfosten_beton_1x2` | | V5 Hoftor |
| WSx-34 | `ls_block_paletten_stapel_1x1`, `_2x1`, `ls_block_schrott_haufen_2x1` (Blech, Stoßfänger, Felgen) als echte PBR-Blöcke | | Hof-Streugut V1–V5 |
| WSx-35 | `ls_block_altreifen_stapel_1x1` Varianten (2/4/6 Reifen, umgekippt) | 1×1 | Hof |
| WSx-36 | `ls_block_ruinen_*`: Ruine-/Zerstört-Varianten der obigen (eingestürzter Binder, abgerissener Kran, verbogene Bühne) | | Zustände Zerstört/Völlig zerstört |
Hinweis: WSx-28/29/30 sind Vollblock-Pflicht (S23 a) und nehmen den Platz der verworfenen ¼-m-Wände ein.
