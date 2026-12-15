# Bau-Blatt 03 – Bäckerei & Café Müller (Typ Bäckerei)

Plan: `docs/poi_plaene/03_baeckerei_mueller.md` (Varianten V1–V5 dort verbindlich, hier nur Ergänzungen) · `BuildingKind.Shop` · wiederholbar (S19 c) · Vollblock (Lord 15.12.; Gewerbe) · Regeln dieser Reihe: Lampe je Raum, eigene Blöcke aktiv, Schild/Billboard, großzügig (siehe README).

## 1. Lore
**[Lore 2.6]** Bäckerei & Café Müller, Kirchgasse 3, Kaltenbach, Filiale Birkenheim, seit 1928, Kaffee to go ab 6 Uhr. **bb_15**, Gerüst **holz**, „Filiale Birkenheim · Rabenmark“. Lore-Orte: Kaltenbach (Stammhaus, V1/V2/V4) und Birkenheim (Filiale, V3). Weitere Exemplare: generische Namen im Lore-Stil („Bäckerei Hoffmann“, „Backstube am Markt“ [Plan]), nie „Müller“ außerhalb der beiden Lore-Orte. Jahreszahl „seit 1928“ nur am Lore-Ort.

## 2. Raumprogramm, Lampen, Besonderheiten je Variante
Raummaße Plan 03 Abs. 2. Vollblock: Innenmaß = außen − 2, daher Stadthaus V1 außen 10×14 statt 9×13 [Abweichung, S19 f].
| Raum | Lampe | Eigener Spezialblock/Detail |
|---|---|---|
| Verkauf | 2 Deckenleuchten + Vitrinenlicht | Verkaufstheke Reihe 1,00 mit Glasaufsatz, Brotregal-Wand, Kaffeemaschine |
| Café | 1 Pendelleuchte je Tischgruppe | Tischchen, Stühle, Zeitungshalter |
| Backstube | 2 Deckenleuchten | Etagenbackofen/Wandofen 1×1 mit Abzug, Teigknetmaschine, Teigtisch, Gärschrank |
| Lager/Kühl | 1 Leuchte | Kühlraumtür, Mehlregal |
| WC | 1 Wandleuchte | Fliesen |
| OG Wohnung (V1/V2/V4) | je Zimmer 1 Leuchte (Wohnzimmer, Küche, 2 Schlafzimmer, Bad, Flur) | Doppelbett 2×2, Küchenzeile, Bad |
Variationen unterscheiden sich zusätzlich in: Lage Theke (links/rechts/quer), Backstube vorn sichtbar (V3 Backshop) oder hinten (V1/V2), Café innen (V1) oder Terrasse (V4), kein Café (V5).

## 3. Schilder und Billboards (Lord 15.12.)
| Schild | Ort | Block |
|---|---|---|
| bb_15 Holz-Gerüst „Filiale Birkenheim · Rabenmark“ (Lore-Ort), generisches Holzschild bei Nebenexemplaren | Gehsteig vor dem Haus oder am Giebel | `bb_block_holz_*` + Tafelteile ✓ |
| Auslegerschild „Bäckerei“ (Brezel/Ähre-Symbol) | an der Fassade seitlich, nicht vor Fenstern (S14) | BK-01 |
| Kreideaufsteller „Kaffee to go ab 6 Uhr“ [Lore], Tagesangebot | vor der Tür | BK-02 |
| „seit 1928“ Schriftblock im Giebel (Lore-Ort) | Giebel | Schriftblöcke ✓ |
| Hausnummer „3“ (Kirchgasse 3) | Tür | Deko ✓ |

## 4. Eigene Blöcke (Pflicht-Einsatz)
Dachrinnen + Fallrohre (alle Traufen, Regentonne hinten), Markise 3×1 ✓ + Markise Ecke/Ende (W14, fehlt), Laden-Schaufenster 2×2 ✓, Laden-Doppeltür 2×2 ✓, Rollladen 1×1/2×1 ✓ (Schaufenster nachts, Zustand zerstört: halb herabgelassen), Klima-Außengerät hinten ✓, Lüftung ✓ (Backstubenabzug), Kellerfenster ✓, Fensterläden Holz ✓ (V5), Hoftor ✓, Holz-/Maschendrahtzaun ✓, Müllcontainer ✓, Briefkasten/Paketstation ✓ (V3 Filiale), Ablaufrinne ✓ (Hof), Gerüst + Tafel bb_15 ✓, Kamin-/Schornstein-Block mit 1×1 Feuerzelle (Basis), Vordach glas/wellblech (V4/V3, W14 fehlt).

## 5. Fehlliste (Block-Bauer), großzügig – Prio B, wenn nicht A
| Nr | Block | Maß | Variationen/Zweck |
|---|---|---|---|
| BK-01 | `ls_block_schild_ausleger_baeckerei_1x1` (Brezel, Ähre, Kaffeetasse; austauschbar) | 1×0,6 | **A** (Lord: Schild je Nicht-Privatgebäude) |
| BK-02 | `ls_block_aufsteller_kreide_1x1` (Tafel auf Beinen) | 0,6×1 | A |
| BK-03 | `ls_block_baeckerei_theke_glas_gerade_1x1`, `_ecke`, `_ende`, `_klappe` | 1,00 Reihe | sauber/leer/zerbrochen |
| BK-04 | `ls_block_baeckerei_vitrine_kuchen_1x1`, `_brot_regal_wand_2x1`, `_broetchenkorb_regal_1x1` | Raster | 3 Füllzustände, Gebäck als PBR-Props |
| BK-05 | `ls_block_backofen_etagen_2x1`, `_holzofen_wand_1x1` (Feuerzelle 1×1×1 an Abzug), `_abzug_haube_1x1` | | V1/V2 Etagenofen, V5 Holzofen |
| BK-06 | `ls_block_teigknetmaschine_1x1`, `_teigtisch_edelstahl_2x1`, `_gaerschrank_1x2`, `_backblech_regal_rollbar_1x2`, `_mehlsilo_1x2` (V5) | | Backstube |
| BK-07 | `ls_block_kaffeemaschine_gross_1x1`, `_kaffeemuehle`, `_tassen_regal_1x1` | | Café |
| BK-08 | `ls_block_cafe_tisch_rund_1x1`, `_tisch_2x1`, `_stuhl_bistro_1x1`, `_bank_wand_2x1`, `_sonnenschirm_3x3`, `_terrassen_geländer_1x1` | | V4 Terrasse |
| BK-09 | `ls_block_markise_ecke_1x1`, `_ende_1x1`, `_laden_3x1_ende` (W14) | | alle Frontvarianten |
| BK-10 | `ls_block_vordach_glas_gerade_3x1`, `_ecke` (W14) | | V4 Café-Vorbau |
| BK-11 | `ls_block_erker_fenster_3x1` (Ziegel/Putz), `ls_block_gaube_*` (Satteldach, Schlepp), `ls_block_dachfenster_velux_1x1` | | V1/V2 Erker, Gauben |
| BK-12 | `ls_block_fassade_fachwerk_*` (V2 Altstadt, Holz/Putz, Ecke/T/Ende), `ls_block_gesims_haus_*` (K2) | | Altstadtfassade Kirchgasse |
| BK-13 | `ls_block_hofbacke_ofen_aussen_2x2` (V5), `ls_block_brotschieber_wand_1x1` | | V5 Hofbackstube |
| BK-14 | `ls_block_lieferanten_klappe_1x1`, `ls_block_mehlsack_stapel_1x1`, `ls_block_brotkiste_stapel_1x1` | | Lager/Hof |
| BK-15 | `ls_block_brotkorb_wand_1x1`, `ls_block_waage_kasse_1x1`, `ls_block_kuchenkarte_wand_1x1`, Uhr, Kalender | Deko | Verkauf (Deko-Set) |
| BK-16 | Ruine-/Zerstört-Varianten: eingestürzte Backstubendecke, verrußter Ofen, zerbrochene Vitrine | | Zustände |
| BK-17 | `ls_block_dachluke_aufstieg_1x1`, Schornstein-Block Ziegel 1×3 (frei von Fenstern) | | Dach |

## 6. Zustände
Plan 03 Abs. 3 gilt; zusätzlich: Intakt – Backbleche mit Brötchen-Deko, Kaffeetassen, Mehlstaub-Decals; Zerstört – Deckeneinbruch Backstube, Ruß; Völlig zerstört – Ofen- und Schornsteinruine. Alle Leuchten gedeckt (S19 a).

## 7. Offen
Hoftor/Parkplatz klein bei V3; OG-Grundriss nach `8` (V1 außen 10×14 statt 9×13). Backofen-Block 1×1 mit 1×1 Feuerzelle abstimmen (Kamin-Regel).

## 6. Maßprüfung Ausstattung
Ausstattung und Stellflächen nach `MASSPRUEFUNG.md` geprüft (Lord 15.12. 12:03). Pro Raum Maßmarker (Fahrzeug, Hebebühne, Regal, Bett, Bänke …) und Rangierfläche einplanen; Räume < 2,5 m Kantenlänge zusammenlegen. Offene Punkte hier als [Offen] eintragen.

## 7. Varianten und Verfall
Mind. 3 Layout-Varianten nach den Achsen in `VERFALLSSTUFEN.md` (hier konkrete Varianten eintragen, [Offen] solange nicht geplant). Je Layout Verfallsstufen **V0 intakt, V1 leicht, V2 mittel, V3 stark verfallen, V4 halb eingestürzt in Stufen 25/50/75 %** (+ zerstört/völlig zerstört nach Master) mit den Bruch-, Dach-, Decken-, Schutt- und Überwuchsblöcken aus `VERFALLSSTUFEN.md`; Besonderheiten dieses Gebäudes (z. B. Kran, Silo, Becken, Turm, Glasfront) in Abschnitt 5 als Block-Zeilen ergänzen. Fenster/Türen sind eigene Blöcke.
