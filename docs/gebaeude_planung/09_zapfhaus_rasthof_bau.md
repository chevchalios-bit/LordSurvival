# Bau-Blatt 09 – Zapfhaus Rasthof B47 (+ Zapfhaus Tankstelle Kaltenbach-Süd)

Plan: `docs/poi_plaene/09_zapfhaus_rasthof_b47.md` · `RestStop` + benachbarte `GasStation` · **einmalig** (Wahrzeichen, max. 1× je Welt; Master S19 b) · 3 Ausprägungen aus Seed · Vollblock (Gewerbe) · Regeln: Lampe je Raum, eigene Blöcke, Schilder, großzügig.
Zitat S23 e: „Zapfhaus Rasthof B47 ist ein einmaliges Wahrzeichen.“ Kiosk (Flachdach) = ZAPFHAUS (bereits in `_tankstelle` v17).

## 1. Lore
**[Lore 5.4, bb_27]** Zapfhaus = kleine Regionalkette: Tankstelle Kaltenbach-Süd und Rasthof B47 zwischen Lindenau und Aschendorf; warme Küche, Brötchen, Kaffee 1,50 €, Lkw-Stellplätze, Duschen, Truckerlounge, rund um die Uhr. **bb_27** Gerüst **v_doppelt**, „B47 Rabenmark“. Wegweiser „Zapfhaus Rasthof B47 · 2 km“ (Lore 7). Kein Hotel (Lore nennt keine Zimmer). Burger-Grill „Route 47“ = eigener Betrieb (Plan 33).

## 2. Raumprogramm und Lampen
| Raum | Maß (innen, Vollblock) | Inhalt | Lampe |
|---|---|---|---|
| Restaurant | 14×7 | Sitznischen (Bank 1×2 + Tisch 2×1) ×6, Tische/Stühle, Theke Reihe 1,00 mit Hockern, Kaffeemaschine, Brötchenvitrine, Kasse, Jukebox/Radio (Deko) | 6 Deckenleuchten, Nischenlampen, Diner-Leuchtschrift (aus) |
| Shop | 6×7 | Regale, Kühlung, Kasse, Fahrer-Bedarf | 3 |
| Großküche | 8×4 | Gasherd/Wandofen 1×1, Kühlung 1×2 H 2, Spüle, Arbeitstisch 2×1, Abzug | 3 Hygieneleuchten |
| Truckerlounge | 6×5 | Sessel/Couch 1×1/3×1, TV 1×1, Spinde, Tischkicker | 3, Stehlampe |
| Duschtrakt | 8×3 | Kabinen 2×2 mit Bank, Spinde 1×2, Waschbecken-Reihe | je Kabine 1 + Flur |
| Gäste-WC (Außenzugang) | 2×3 je | WC, Waschbecken, Fliese | 1 je |
| Küche/Lager hinten | 8×4 | Regale, Kühlraum | 2 |
| Personal-WC/Büro | | | je 1 |
| Vordach 12×3 | Blech auf Stützen | Außenleuchten (P3-Typ) | ≥6 |
Ausprägungen: A Diner (Blech, lang, Lounge am Ende) · B Winkelbau (Lounge im Winkel) · C doppelter Duschtrakt (Bau, Lounge hinten). Innenaufteilung wechselt (Kasse, Küche, Sanitär-Lage).

## 3. Schilder und Billboards
bb_27 auf `geruest_v_doppelt` (an der B47-Zufahrt, ggf. zweite Tafel an der Gegenspur); Wegweiser „Zapfhaus Rasthof B47 · 2 km“ an der B47 (ZP-01); Pylon mit Schriftzug „Zapfhaus“ (nicht leuchtend, TK-01-Basis); Dachbuchstaben (Schriftblöcke ✓); Lkw-Parkplatz-Schilder, Duschen-/WC-Schilder, Öffnungszeiten „24 h“.

## 4. Eigene Blöcke (Pflicht-Einsatz)
Zapfsäule 1×2 ✓ (nur Nachbar-Tankstelle), Laden-Doppeltür ✓, Schiebetür ✓, Schaufenster ✓, Markise ✓, Rollladen ✓, Sicherheits-Rollladen ✓, Laderampe ✓, Rolltor ✓ (Küche/Lager), Stahltür ✓, Klima 2–4 ✓, Lüftung ✓ (Küchenhaube), Solar ✓, Müllcontainer ✓, Leitplanke ✓ + Straßenlaterne ✓ (B47), Ablaufrinne ✓, Leitplanken-Ende ✓, Bushaltestelle nein, Gerüst v_doppelt + Tafelteile ✓, Zaun/Lärmschutz (Zaun industrie ✓), Fliese ✓, Funkmast-Segment ✓ (Antenne), Wegweiser-Gerüst (Monopol ✓).

## 5. Fehlliste (Block-Bauer)
| Nr | Block | Hinweis |
|---|---|---|
| ZP-01 | `ls_block_wegweiser_gross_b47_2x3` (Straßen-Wegweiser, blau/weiß verblasst, Textur austauschbar) + `_pfosten` | **A** |
| ZP-02 | `ls_block_diner_theke_chrom_*` (Gerade/Ecke/Ende, Hockerreihe), `_hocker_drehbar_1x1`, `_sitznische_bank_1x2` | **A** (Diner-Stil Z52) |
| ZP-03 | `ls_block_diner_fassade_blech_*` (Wellblech-/Riffelblech-Vollblock, Ecken, Fensterband) | A |
| ZP-04 | `ls_block_grossküche_herd_1x1`, `_arbeitstisch_edelstahl_2x1`, `_abzug_haube_2x1`, `_fritteuse_1x1`, `_spuelstation_2x1` | A |
| ZP-05 | `ls_block_duschkabine_2x2` (Fliese, Vorhang/Tür), `_spind_reihe_1x2`, `_bank_dusche_1x1`, `_waschrinne_reihe` | A |
| ZP-06 | `ls_block_truckerlounge_sofa_3x1`, `_sessel_1x1`, `_tv_wand_1x1`, `_kicker_1x2`, `_getraenkeautomat_1x2` | B |
| ZP-07 | `ls_block_lkw_stellplatz_markierung` (Decal-Set), `ls_block_poller_*` (TK-06), `ls_block_schranke_einfahrt_*` ✓ | B |
| ZP-08 | `ls_block_vordach_stahl_*` (P1), `ls_block_vordach_blende_leuchtkasten_3x1` (TKx-05), `ls_block_dachbuchstaben_Z_A_P_F_H_U_S` (Einzelbuchstaben, metallisch, Sockel) | A |
| ZP-09 | `ls_block_laerm_wall_zaun_*` (Lärmschutzwand Holz/Beton, Ecke/Ende) | B |
| ZP-10 | `ls_block_tankdeckel_*` (= TKx-13), `ls_block_adblue_saeule_1x2`, `ls_block_dieselzapf_lkw_hoch_1x2` (Lkw-Zapfsäule) | B |
| ZP-11 | `ls_block_wasch_stand_lkw_hochdruck_2x2` | C |
| ZP-12 | `ls_block_wc_aussen_tuer_beschildert_1x2` (= TKx-10), `_buerokratie_schild` | A |
| ZP-13 | `ls_block_jukebox_1x1`, `ls_block_flipper_1x2` (Deko-Modelle) | C |
| ZP-14 | Ruine: Lounge-Dach eingestürzt, Pylon umgestürzt, Küche ausgebrannt (Ruß-Decal), Vordach am Boden | A |
| ZP-15 | Fahrzeuge: Sattelzug ✓ roh (`Semi_Truck_Gameready`), Pkw-Wracks (nur mit Modell), Lkw-Anhänger | B |

## 6. Maßprüfung Ausstattung
Ausstattung und Stellflächen nach `MASSPRUEFUNG.md` geprüft (Lord 15.12. 12:03). Pro Raum Maßmarker (Fahrzeug, Hebebühne, Regal, Bett, Bänke …) und Rangierfläche einplanen; Räume < 2,5 m Kantenlänge zusammenlegen. Offene Punkte hier als [Offen] eintragen.

## 7. Varianten und Verfall
Mind. 3 Layout-Varianten nach den Achsen in `VERFALLSSTUFEN.md` (hier konkrete Varianten eintragen, [Offen] solange nicht geplant). Je Layout Verfallsstufen **V0 intakt, V1 leicht, V2 mittel, V3 stark verfallen, V4 halb eingestürzt in Stufen 25/50/75 %** (+ zerstört/völlig zerstört nach Master) mit den Bruch-, Dach-, Decken-, Schutt- und Überwuchsblöcken aus `VERFALLSSTUFEN.md`; Besonderheiten dieses Gebäudes (z. B. Kran, Silo, Becken, Turm, Glasfront) in Abschnitt 5 als Block-Zeilen ergänzen. Fenster/Türen sind eigene Blöcke.
