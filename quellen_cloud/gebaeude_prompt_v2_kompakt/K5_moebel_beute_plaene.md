# Nachschlage-Kapitel `K5_moebel_beute_plaene.md` (unverändert aus v1.5; Original-Zeilennummern in Klammern)


<!-- v1.5 Zeilen 1146-1178 -->
### 6.2 📸 Möbel-Katalog `m:` (13.12.2026: 42, automatisch erzeugt)
| Möbel (`m:<name>`) | | | |
|---|---|---|---|
| `badewanne` | `bank_holz` | `beistelltisch` | `bett_doppel` |
| `couchtisch_1` | `esstisch` | `fernseher_roehre` | `haengeleuchte` |
| `hocker` | `k_oberschrank` | `k_schubladen` | `k_spuele` |
| `k_unterschrank` | `kinderbett` | `kiste_holz_abgenutzt` | `kiste_holz_intakt` |
| `klima_wand` | `klima_wand_rost` | `kommode_1` | `kuehlschrank_alt` |
| `nachttisch_3s` | `ofen_alt_1` | `regal_1` | `regal_2` |
| `regal_3` | `sat_schuessel` | `schrank_gross` | `schreibtisch_1` |
| `schreibtisch_2` | `sessel_alt` | `sofa_stoff` | `spiegel_blind` |
| `stehlampe_holz` | `stuhl_holz_alt` | `stuhl_holz_weiss` | `tellerregal` |
| `tisch_2` | `tischlampe_buero` | `waschbecken` | `waschtisch` |
| `wc` | `zaehlerkasten` |

**📸 Rasterbelegung (B × T Zellen nach MOEBEL_RASTER-Vorbild; H in Zellen nur wo > 1):**
| Möbel | Zellen | Vorbild-Art | Hinweis |
|---|---|---|---|
| `bett_doppel` | 2 × 2 | Doppelbett | Kopfteil an Wand, beidseitig 1 Zelle frei **[OFFEN: 2×2 vs. 2×3]** |
| `kinderbett` | 1 × 2 | Einzelbett | Kinderzimmer |
| `badewanne` | 1 × 2 | Badewanne | Längsseite an Wand |
| `esstisch`, `schreibtisch_1`, `schreibtisch_2` | 2 × 1 | Esstisch/Bürotisch | Stühle 1 × 1 davor |
| `tisch_2` | lt. Modell | Tisch | Breite im Live-Katalog prüfen |
| `sofa_stoff` | 2 bzw. 3 × 1 | Sofa klein/groß | nach Modellbreite |
| `kuehlschrank_alt` | 1 × 1, H 2 | Kühlschrank | Küchenreihe |
| `schrank_gross` | 1 × 1, H 2–3 | Hoher Schrank | 📸 P1: Höhe 2,27 m – unter 3 m Raumhöhe ok, Deckenzelle beachten |
| `regal_1`–`regal_3` | Reihe 1,00 / 2,00 | Bücher-/Ladenregal | 📸 P1: Breite nicht rasterkonform – sparsam, an Wandende |
| `k_unterschrank`, `k_schubladen`, `k_spuele`, `k_oberschrank` | 1 × 1 (Reihe) | Küchenreihe | 📸 P1: Breite 0,80 statt 1,00 – Reihe mit Abschluss (Kühlschrank/Ofen) kaschieren |
| `waschbecken` | 1 × 1 | Waschbecken | 📸 P1: Modell 1,22 m breit – neben Wand/Ecke, nicht zwischen zwei Möbel |
| übrige (Stühle, Hocker, Sessel, Bank, Nachttisch, Kommode, Lampen, WC, Waschtisch, Ofen, Fernseher, Spiegel, Klima, Zähler, Sat-Schüssel, Kisten) | 1 × 1 | jeweilige Art | Wandmöbel an Wand |
- 📸 **Gesperrt/nicht verwenden** (13.12.2026): `kamin_1`, `bett_einzel`, `nachttisch`, `tischlampe` (nicht im Katalog bzw. gesperrt) → stattdessen `nachttisch_3s`, `tischlampe_buero`, `kinderbett`, für Kamin Katalogformen `schornstein`/`kamin_k` + `ofen_alt_1`.
- Außen-Möbel: `sat_schuessel` (Dach/Fassade), `klima_wand`/`klima_wand_rost` (Außenwand Gewerbe), `zaehlerkasten` (Flur/Keller/Außenwand), `bank_holz` (Veranda, Garten, Haltestelle).


<!-- v1.5 Zeilen 1207-1241 -->
### 6.5 📸 Beute: Tabellen & Kistenarten (13.12.2026, automatisch erzeugt)
**Beutetabellen (`kisten[].tabelle`, 29):** `_standard` · `apotheke` · `autowerkstatt` · `baeckerei` · `bunker_archiv` · `bunker_geheim` · `bunker_kranken` · `bunker_labor` · `bunker_lager` · `bunker_sicherung` · `bunker_technik` · `bunker_vorrat` · `feuerwehr` · `haus` · `keller` · `krankenhaus` · `krankenhaus_apotheke` · `kueche` · `laden` · `lager` · `polizei` · `scheune` · `schlafzimmer` · `schule` · `schule_labor` · `supermarkt` · `waffenschrank` · `werkstatt` · `zombie_beutel`

**Kistenarten in beute.json (22, Stand 13.12.2026 08:46):**

| Kistenart | Name | UL-Vorbild | Inhalt (Beutegruppe/Häufigkeit) |
|---|---|---|---|
| `kuechenschrank` | Küchenschrank | cupboard | vorrat_haeufig/oft, getraenke/selten, vorrat_selten/sehr_selten, kochzubehoer/selten, munition/sehr_selten |
| `kuehlschrank` | Kühlschrank | fridge | vorrat_haeufig/oft, vorrat_mittel/selten, vorrat_selten/sehr_selten |
| `arzneischrank` | Arzneischrank | medicineCabinet | arznei_haeufig/sicher, arznei_mittel/selten, arznei_selten/sehr_selten |
| `werkzeugkiste` | Werkzeugkiste | toolBox | werkstoff/oft, werkzeug_basis/eher_selten, muell_2/selten, waffenteile/sehr_selten, munitionsteile/sehr_selten, werkzeug_schwer/sehr_selten |
| `muell` | Mülltonne | garbage/trash (Junk01–03) | muell_1/sicher, muell_2/selten, muell_3/sehr_selten |
| `kleiderschrank` | Kleiderschrank | wardrobe/dresser | textil/oft, wertsachen/selten, arznei_haeufig/selten, munition/sehr_selten, munitionsteile/sehr_selten, waffen/1 |
| `nachttisch` | Nachttisch | endTable | wertsachen/eher_selten, arznei_haeufig/selten, getraenke/selten, munition/sehr_selten, waffenteile/3, arznei_selten/4 |
| `regal` | Regal | shelves/cardboardBox | werkstoff/oft, vorrat_haeufig/selten, getraenke/sehr_selten, werkzeug_basis/sehr_selten, muell_2/sehr_selten |
| `vorratsregal` | Vorratsregal | storeShelf/pantry | vorrat_mittel/sicher, getraenke/eher_selten, vorrat_selten/selten |
| `ladenregal` | Ladenregal | storeShelfFood | vorrat_mittel/sicher, vorrat_haeufig/eher_oft, arznei_haeufig/selten, munition/sehr_selten |
| `kasse` | Kasse | cashRegister (1–5) | wertsachen/sicher, wertsachen/eher_selten |
| `scheunenkiste` | Scheunenkiste | woodenCrate/hayBale | werkstoff_bau/oft, werkzeug_basis/selten, chemie_roh/selten, vorrat_haeufig/selten |
| `technik` | Technikschrank | electricBox/toolBox | technik/sicher, werkstoff/selten, werkzeug_schwer/selten, munition/selten, waffenteile/selten, munitionsteile/selten, muell_2/selten |
| `laborschrank` | Laborschrank | labCabinet | labor/sicher, arznei_mittel/eher_selten, chemie_roh/selten, munitionsteile/sehr_selten |
| `aktenschrank` | Aktenschrank | filingCabinet | papier/sicher, technik/selten, muell_3/selten |
| `kleiner_tresor` | Kleiner Tresor | smallSafes (Q+1) | wertsachen_viel/oft, waffen/selten, munition_viel/eher_oft, papier/eher_selten |
| `waffentresor` | Waffentresor | gunSafe (Q+1) | waffen/sicher, waffenteile/oft, waffenteile/mittel, munition_viel/oft, munitionsteile/eher_selten |
| `polizeiwagen` | Polizeiwagen | policeCar | munition/eher_selten, waffenteile/eher_selten, arznei_haeufig/eher_oft, waffen/selten, munitionsteile/selten |
| `zombie_beutel` | Beutel | zPackReg (Fallchance 10 %, Boss 40 %) | munition/sicher, vorrat_haeufig/eher_oft, getraenke/eher_oft, muell_1/eher_oft, arznei_haeufig/mittel, waffenteile/selten, werkzeug_basis/selten, wertsachen/selten, muell_3/sehr_selten |
| `apothekenregal` | Apothekenregal | pharmacyShelf/medicineCabinet | arznei_haeufig/sicher, arznei_mittel/eher_oft, arznei_selten/selten, labor/sehr_selten |
| `feuerwehrspind` | Feuerwehrspind | fireStationLocker/toolBox | werkzeug_basis/eher_oft, arznei_haeufig/oft, textil/mittel, werkzeug_schwer/selten, arznei_mittel/selten |
| `schreibtisch` | Schreibtisch | desk/filingCabinet | papier/eher_oft, muell_1/mittel, wertsachen/selten, muell_3/sehr_selten |

**Regeln (zeitlos):** Tabelle passend zur Raumfunktion (nie `waffenschrank` im Kinderzimmer). Neue Tabellen aus dem Live-Katalog nutzen, sobald sie zur Funktion passen; entfernte nie. Unbekannte Tabelle → `--poi-pruefen` meldet sie. `zombie_beutel` ist für Gegner, nicht für Kisten im Gebäude.
- **Tabelle ≠ Kistenart (v1.2, P2):** `kisten[].tabelle` nimmt **nur** Namen aus `beute.json → tabellen` (`haus`, `kueche`, `werkstatt`, `autowerkstatt`, `keller` …); Kistenarten (`technik`, `werkzeugkiste`, `kuehlschrank`, `kleiner_tresor` …) sind nur die gewichteten **Inhalte** einer Tabelle und als `tabelle` ein Prüferfehler.
- **Kisten spawnen ihr Modell selbst (v1.2, P2):** jeder `kisten[]`-Eintrag erzeugt per `AddCrate` ein **eigenes Kistenmodell**. Setze **kein** `m:kiste_holz_intakt`/`m:kiste_holz_abgenutzt` an dieselbe Stelle (< 0,6 m) – doppeltes Modell/Clipping (Prüfpunkt A16). Behälter-Möbel (Kühlschrank, Küchenschublade, Kommode) mit `kisten[]` an gleicher Stelle sind erlaubt, ob sich Möbel- und Kistenmodell überlappen, ist **[OFFEN]** → Schnittvorschau.
- **Keine Qualitätsstufe pro Kiste (v1.2, P9/P14):** das Format kennt keine Kisten-Qualität; Prefab-Kisten haben immer `LootState.Normal` (nicht „gut erhalten“, **[OFFEN]** Lords Entscheid, §9). Qualität entsteht durch **Tabellenwahl**, `tier_kurven` und – nur bei den Kistenarten `kleiner_tresor`/`waffentresor` – `qualitaet_plus`. „Eine Stufe höher“ = **hochwertigere Tabelle** (Staffel z. B. `werkstatt` < `autowerkstatt`; Tresor-Tabellen `schlafzimmer` (selten), `bunker_lager`, `bunker_geheim`, `waffenschrank` nur mit Lore).


<!-- v1.5 Zeilen 1255-1341 -->
### 6.8 📸 Bebauungspläne & Lore-Bindung (13.12.2026: 78 Pläne in `docs/poi_plaene/`)
Jeder Plan beschreibt Ort, Familie/Firma, Räume, Werbetafeln. **Vor jedem Bau den zugehörigen Plan lesen** (Live: `poi_katalog.json → plaene` + `_billboards/LORE_FIRMEN_MARKEN.md`). Im Prefab `planDatei` = Dateiname, `werbetafeln` = IDs aus dem Plan, `einmalig` laut Plan (S19: Wahrzeichen einmalig mit ≥ 3 Ausprägungen, Wiederholbare 4–5 Variationen). Neue Pläne sofort nutzen.
| Nr. | Titel | Datei | Werbetafeln |
|---|---|---|---|
| 01 | 01 – Landtank 24h (Krähenau) | `01_landtank_24h.md` | `bb_26` |
| 02 | 02 – Birkenhof (Hofladen & Bauernhof, Familie Brandt) | `02_birkenhof.md` | `bb_19`, `bb_53` |
| 03 | 03 – Bäckerei & Café Müller (Kaltenbach, Kirchgasse 3; Filiale Birkenheim) | `03_baeckerei_mueller.md` | `bb_15` |
| 04 | 04 – Freiwillige Feuerwehr, Gerätehaus Lindenau | `04_feuerwehr_lindenau.md` | `bb_29`, `bb_57` |
| 05 | 05 – Kirche St. Jakob + Gemeindehaus (Kaltenbach) | `05_kirche_st_jakob.md` | `bb_28`, `bb_71`, `bb_79`, `bb_85` |
| 06 | 06 – Rudis Werkstatt (Birkenheim, Am Sportplatz 5) | `06_rudis_werkstatt.md` | `bb_45` |
| 07 | 07 – Kreiskrankenhaus Kaltenbach | `07_kreiskrankenhaus_kaltenbach.md` | `bb_24`, `bb_58`, `bb_71`, `bb_76`, `bb_85` |
| 08 | 08 – Bundeswehr-Depot Krähenau (verlassen, Sperrgebiet) | `08_bundeswehr_depot_kraehenau.md` | `bb_32`, `bb_56`, `bb_71`, `bb_78`, `bb_85` |
| 09 | 09 – Zapfhaus Rasthof B47 (+ Zapfhaus Tankstelle Kaltenbach-Süd) | `09_zapfhaus_rasthof_b47.md` | `bb_27` |
| 10 | 10 – Frisch & Nah (Supermarkt Birkenheim) | `10_frisch_und_nah_birkenheim.md` | `bb_11` |
| 11 | 11 – Waffen & Jagd Falk – Büchsenmacher (Kaltenbach, Jägerstraße 8) | `11_waffen_jagd_falk.md` | `bb_30` |
| 12 | 12 – Autohaus Böhmer – Rabenmark (Kaltenbach-Süd) | `12_autohaus_boehmer.md` | `bb_33`, `bb_71`, `bb_85` |
| 13 | 13 – Landgasthof „Zum Goldenen Hirsch“ (Lindenau, Dorfplatz 1) | `13_landgasthof_goldener_hirsch.md` | `bb_14` |
| 14 | 14 – Günters Mobilheimpark (Am Waldrand bei Birkenheim) | `14_guenters_mobilheimpark.md` | `bb_46` |
| 15 | 15 – Hammer & Nagel Baumarkt (Ausfahrt Kaltenbach-Süd) | `15_hammer_und_nagel_baumarkt.md` | `bb_09` |
| 16 | 16 – Krähenau Army & Outdoor Surplus (L312, Ortsausgang Krähenau) | `16_kraehenau_army_surplus.md` | `bb_31` |
| 17 | 17 – Schröder Baustoffe & Stahlhandel (Aschendorf, Industriestraße 12) | `17_schroeder_baustoffe_aschendorf.md` | `bb_10`, `bb_71`, `bb_85` |
| 18 | 18 – Bahnhof Kaltenbach (Regionalbahn RB 47 – eingestellt) | `18_bahnhof_kaltenbach.md` | `bb_32`, `bb_60`, `bb_70` |
| 19 | 19 – Rabenmark Center (Einkaufszentrum, Abfahrt Lindenau) | `19_rabenmark_center.md` | `bb_44` |
| 20 | 20 – Autohof Krämer (B47) | `20_autohof_kraemer.md` | `bb_02` |
| 21 | 21 – Autohaus Seidel (Lindenau) | `21_autohaus_seidel.md` | `bb_71`, `bb_85` |
| 22 | 22 – Kfz-Betriebe (Kolben & Co., Reifen Bauer, Abschleppdienst Krause, Benzinhof) | `22_kfz_betriebe.md` | `bb_01` |
| 23 | 23 – Apotheken (Linden-Apotheke am Markt, Löwen-Apotheke Lindenau) | `23_apotheken.md` | `bb_23` |
| 24 | 24 – Praxen (Zahnarztpraxis Dr. Weber, Tierarzt Dr. Falkner) | `24_praxen_zahnarzt_tierarzt.md` | `bb_25` |
| 25 | 25 – Bankfilialen (Volksbank Rabenmark eG, Kreissparkasse Kaltenbach) | `25_banken.md` | `bb_34`, `bb_61` |
| 26 | 26 – Büros und Dienstleister (Kanzlei, Versicherung, Immobilien, Projektbau, Architekten) | `26_buero_dienstleister_kaltenbach.md` | `bb_06`, `bb_08`, `bb_17`, `bb_35`, `bb_36`, `bb_43` |
| 27 | 27 – Landratsamt Kaltenbach (Rathausstraße) | `27_landratsamt_kaltenbach.md` | `bb_32`, `bb_56`, `bb_59`, `bb_71`, `bb_77`, `bb_85` |
| 28 | 28 – Gewerbegebiet Lindenau – Hallen 1–6 (Lursch's 3D Druck, Vogt Logistik, Fakedoors, Fliesen-Center Roth, Sport & Fitness Kraftwerk) | `28_gewerbegebiet_lindenau_hallen.md` | `bb_18`, `bb_40`, `bb_48`, `bb_52` |
| 29 | 29 – Baubedarf & Sanitär Lindenau/Kaltenbach (Bergmann Bau & Werkzeug, Farben Kessler, Persis Jackson Bad & Co.) | `29_baubedarf_kleinbetriebe.md` | `bb_04`, `bb_50` |
| 30 | 30 – Möbelhaus Waldheim und Fokus Elektromarkt (Lindenau) | `30_moebel_waldheim_fokus_elektro.md` | `bb_12`, `bb_13` |
| 31 | 31 – Marktplatz Kaltenbach (Pizzeria da Marco, Buchhandlung am Markt, Modehaus Engel, Tonis Bar, Kino Lichtspiele, Tageblatt-Verlag) | `31_marktplatz_kaltenbach.md` | `bb_16`, `bb_21`, `bb_22`, `bb_47`, `bb_71`, `bb_76`, `bb_80`, `bb_85` |
| 32 | 32 – Landmetzgerei & Partyservice Huber (Kaltenbach, Filiale Birkenheim) | `32_metzgerei_huber.md` | `bb_42` |
| 33 | 33 – Gastro unterwegs und Molkerei (Burger-Grill „Route 47“, Imbiss Anatolia, Birkenhof-Molkerei) | `33_gastro_unterwegs_und_molkerei.md` | – |
| 34 | 34 – Privatbrauerei Kaltenbach und Getränkemarkt Durstlöscher | `34_brauerei_kaltenbach_getraenkemarkt.md` | `bb_03` |
| 35 | 35 – Landhandel und Brennstoffe (Keller Landmaschinen, Agrarhandel Grünfeld, Raiffeisen-Markt Krähenau, Fuchs Brennstoffe & Propan) | `35_landhandel_und_brennstoffe.md` | `bb_20`, `bb_38`, `bb_71`, `bb_84`, `bb_85` |
| 36 | 36 – Handel Kaltenbach/Lindenau (Preisfuchs Discount, Gartencenter & Baumschule Grünberg) | `36_handel_kaltenbach_lindenau.md` | `bb_41` |
| 37 | 37 – Lindenau: Fahrschule Wendt, Schützenverein Lindenau 1888, Sportplatz | `37_vereine_lindenau.md` | `bb_71`, `bb_85` |
| 38 | 38 – Ferienland Birkental (Freizeitpark, Birkenheim) | `38_ferienland_birkental.md` | `bb_05`, `bb_64` |
| 39 | 39 – Birkenheim: Freibad und Hotel Waldblick & Tagungszentrum | `39_freibad_und_hotel_birkenheim.md` | `bb_39`, `bb_63` |
| 40 | 40 – Camping Krähenwald (Krähenau) | `40_camping_kraehenwald.md` | `bb_65` |
| 41 | 41 – Krähenau: Forsthaus, Funkmast, Waffen & Jagd Wolfsberg, Holzhof Tann, Baustelle B47-Ausbau | `41_kraehenau_ortskern.md` | `bb_56`, `bb_57`, `bb_71`, `bb_74`, `bb_84`, `bb_85` |
| 42 | 42 – Gewerbepark Aschendorf (Gewerbepark GmbH & Co. KG, Kranz Hoch- & Tiefbau, Metallbau Stahlmann, Womsch & Klatsch) | `42_gewerbepark_aschendorf.md` | `bb_07`, `bb_08`, `bb_54`, `bb_62` |
| 43 | 43 – Handwerk: Elektro- & Heizungsbau Stark, Nielson vom Dach, Elektro Gruber | `43_handwerk_aschendorf_kaltenbach.md` | `bb_37`, `bb_49`, `bb_51` |
| 44 | 44 – Bauernhof Äpfelbach (K8 bei Birkenheim) | `44_bauernhof_aepfelbach.md` | `bb_53` |
| 45 | 45 – Aschendorfer Kalkwerk und Steinbruch | `45_kalkwerk_aschendorf.md` | `bb_66`, `bb_67` |
| 46 | 46 – NordChem Kaltenbach (Chemiewerk, abgesperrt) | `46_nordchem_kaltenbach.md` | – |
| 47 | 47 – Wohnpark Sonnenhang (Neubaugebiet Kaltenbach-Nord, halbfertig) | `47_wohnpark_sonnenhang.md` | `bb_06` |
| 48 | 48 – GaLaBau Click & Clack und Gerüstbau Falk | `48_galabau_click_clack_geruestbau_falk.md` | `bb_55` |
| 49 | 49 – Generische wiederholbare Gebäude: Wohnhäuser, Scheunen, Schuppen, Ställe, Hütten | `49_generische_gebaeude_wohnen_land.md` | – |
| 50 | 50 – Polizeiinspektion Rabenmark (Hauptwache Kaltenbach, Außenposten Lindenau) | `50_polizeiinspektion_rabenmark.md` | `bb_56`, `bb_70`, `bb_71`, `bb_73`, `bb_85` |
| 51 | 51 – Kreisfeuerwehr Rabenmark – Hauptwache Kaltenbach | `51_kreisfeuerwehr_hauptwache_kaltenbach.md` | `bb_29`, `bb_56`, `bb_57`, `bb_70` |
| 52 | 52 – Rabenmärker Rettungsbund (RRB) und Heli-Pad am Rabenmark-Klinikum | `52_rettungsdienst_und_heli_pad.md` | `bb_24`, `bb_56`, `bb_58`, `bb_70` |
| 53 | 53 – Technischer Hilfsdienst Rabenmark (THR), Ortsverband Aschendorf | `53_thr_aschendorf.md` | `bb_56`, `bb_59`, `bb_70` |
| 54 | 54 – Kreis-Krisenstab Rabenmark: Sammelpunkte an der B47 und Zivilschutz-Bunker | `54_krisenstab_sammelpunkte_bunker.md` | `bb_32`, `bb_56`, `bb_59`, `bb_70`, `bb_71`, `bb_78`, `bb_85` |
| 55 | 55 – Öffentliche Dienste: Ordnungsamt, Busbahnhof (RVB), Kreisbauhof, Wertstoffhof (AWR), Kreisforstamt | `55_oeffentliche_dienste_kaltenbach_kreis.md` | `bb_56`, `bb_70`, `bb_71`, `bb_77`, `bb_85` |
| 56 | 56 – Rabenmark-Bahn (RMB): Hauptbahnhof, Güterverkehr, Haltepunkte | `56_rabenmark_bahn_rmb.md` | `bb_56`, `bb_60`, `bb_66`, `bb_70` |
| 57 | 57 – Stadtwerke Rabenmark (SWR): Kundenzentrum Kaltenbach | `57_stadtwerke_rabenmark.md` | `bb_56`, `bb_68`, `bb_70`, `bb_71`, `bb_83`, `bb_85` |
| 58 | 58 – Energieverbund Rabenmark – Kraftwerk Süd und Umspannwerk B47 | `58_kraftwerk_sued_umspannwerk.md` | `bb_56`, `bb_69`, `bb_70` |
| 59 | 59 – Rabenpost: Postamt Kaltenbach und Briefkästen | `59_rabenpost_postamt_kaltenbach.md` | `bb_56`, `bb_70` |
| 60 | 60 – Kreisbank Rabenmark (Hauptstelle und Filialen) | `60_kreisbank_rabenmark.md` | `bb_34`, `bb_56`, `bb_61`, `bb_70` |
| 61 | 61 – Büro- & Gewerbepark Rabenmark-Nord | `61_buero_gewerbepark_nord.md` | `bb_08`, `bb_56`, `bb_62`, `bb_70`, `bb_71`, `bb_73`, `bb_85` |
| 62 | 62 – Waldhotel & Gasthof „Zur Alten Eiche“ (Birkenheim) | `62_waldhotel_zur_alten_eiche.md` | `bb_56`, `bb_63`, `bb_70` |
| 63 | 63 – Rabenmark-Therme & Freizeitpark Lindenau | `63_rabenmark_therme_lindenau.md` | `bb_56`, `bb_64`, `bb_70` |
| 64 | 64 – Naturcamping Rabenbach-Aue (Krähenau) | `64_naturcamping_rabenbach_aue.md` | `bb_56`, `bb_65`, `bb_70` |
| 65 | 65 – Kaltenbacher Basalt- & Schotterwerk | `65_basalt_schotterwerk_kaltenbach.md` | `bb_56`, `bb_66`, `bb_70` |
| 66 | 66 – Schachtanlage „Glückauf Aschendorf“ (Bergbaugesellschaft Rabenmark) | `66_schachtanlage_glueckauf_aschendorf.md` | `bb_56`, `bb_67`, `bb_70` |
| 67 | 67 – Gesamtschule & Berufskolleg Kaltenbach (Schulzentrum) | `67_gesamtschule_berufskolleg_kaltenbach.md` | `bb_71`, `bb_85` |
| 68 | 68 – Kita Rabennest Kaltenbach | `68_kita_rabennest_kaltenbach.md` | `bb_71`, `bb_72`, `bb_85` |
| 69 | 69 – JVA Rabenmark-Nord (Justizvollzugsanstalt) | `69_jva_rabenmark_nord.md` | `bb_62`, `bb_71`, `bb_73`, `bb_85` |
| 70 | 70 – Amtsgericht Kaltenbach (klassizistisch) | `70_amtsgericht_kaltenbach.md` | `bb_71`, `bb_73`, `bb_85` |
| 71 | 71 – Radio Rabenmark 94,7 – Funkhaus & Sendemast | `71_radio_rabenmark_funkhaus.md` | `bb_32`, `bb_71`, `bb_74`, `bb_85` |
| 72 | 72 – Rabenmark-TV (RMTV) – Sendestudio Kaltenbach | `72_rabenmark_tv_sendestudio.md` | `bb_71`, `bb_75`, `bb_85` |
| 73 | 73 – Standortdepot & Übungsplatz Rabenforst (bei Aschendorf) | `73_standortdepot_rabenforst.md` | `bb_71`, `bb_78`, `bb_85` |
| 74 | 74 – TSV Rabenmark 1924 e. V.: Stadion am Rabenbach und Kreishalle Kaltenbach | `74_tsv_rabenmark_stadion_kreishalle.md` | `bb_67`, `bb_71`, `bb_80`, `bb_81`, `bb_85` |
| 75 | 75 – Verkehrslandeplatz Rabenmark (Aschendorfer Feld) | `75_verkehrslandeplatz_rabenmark.md` | `bb_71`, `bb_82`, `bb_85` |
| 76 | 76 – Wasser- & Klärwerk Rabenbach (Stadtwerke Rabenmark) | `76_wasser_klaerwerk_rabenbach.md` | `bb_68`, `bb_71`, `bb_83`, `bb_85` |
| 77 | 77 – Landhandel Rabenmark & Getreidesilo Krähenau | `77_landhandel_getreidesilo_kraehenau.md` | `bb_71`, `bb_84`, `bb_85` |
| 78 | 78 – Autohaus Rabenmark & KFZ-Prüfstelle Kaltenbach (Industriestraße 12) | `78_autohaus_rabenmark_kfz_pruefstelle.md` | `bb_71`, `bb_85` |

**Häufigkeit (S19, zeitlos):** Einmalige Wahrzeichen (Kirche, Amt, Kino, Feuerwehr-Hauptwache, Bunker) je Welt 1×, aber ≥ 3 Ausprägungen über `zustaende`; wiederholbare Typen (Wohnhaus, Laden, Tankstelle, Scheune) 4–5 Variationen (Grundriss, Fassadenfarbe, Einrichtung, Zustand).

---
