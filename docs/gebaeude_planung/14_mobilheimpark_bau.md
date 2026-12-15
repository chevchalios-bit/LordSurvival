
# Bau-Blatt 14 – Günters Mobilheimpark (Am Waldrand bei Birkenheim)

Plan: `docs/poi_plaene/14_guenters_mobilheimpark.md` · `Hut` + `Shelter` als Weiler-Gruppe · einmalig, Mobilheim-Typen wiederholbar (5 Typen) · **Vollblock** (Lord 15.12.: alle Gebäude) · Regeln: Lampe je Raum, Schild, großzügig, Zustände (FEHLLISTE_MASTER §7). Master S19, S15 (nie zwei gleiche nebeneinander), S18, S23.

## 1. Lore
**[Lore bb_46, 8.1]** Günters Mobilheimpark, Am Waldrand bei Birkenheim, 05341-9920: Dauerstellplätze, Ferien-Mobilheime, Strom & Wasser; Betreiber Günter; „Ruhig wohnen im Grünen“; heute verlassen (Loot: Konserven, Werkzeug). Gerüst holz.

## 2. Gebäude (Vollblock, 3 licht bei Mobilheim, 4 bei Rezeption)
| Gebäude | Maß | Dach | Besonderheit |
|---|---|---|---|
| A klein | 4×9 | Pult/Tonne Blech | Einzelkabine |
| B Vorbau | 4×11 + Terrasse 3×4 | flaches Satteldach | Holzterrasse + Geländer |
| C Doppelmodul | 6×11 | Satteldach | Veranda, 2 Schlafkabinen |
| D Carport | 4×10 + Carport 3×6 | Tonne, Holzpfosten | Eingang über Carport |
| E Ferien | 4×10 + Vorzelt (Blech) | Pult | Eingang am Giebelende |
| Rezeption Günter | 6×5 | Satteldach, Vordach | Karte Stellplätze, Schlüsselbrett |
| Waschhaus | 5×8 | Pult | Duschen/WC-Kabinen, Waschbecken-Reihe |
| Schuppen/Verteiler | 3×3 | Pult | Zählerschrank |
Innen Typ A: Küchenzeile 4×3 (Reihe 1,00), Sofa 2×1, Esstisch 2×1, Schlafkabine 4×3 (Doppelbett 2×2), Bad 2×3. **Lampe:** je Raum eine (Wohnraum Deckenlampe, Kabine Wandlampe, Bad Spiegelleuchte). Außen: Anschlusskasten, Briefkasten, Hecke, Wäscheleine, Grill, Gartenstühle, Gasflasche, Regentonne.
Parkanordnung per Seed: Reihe am Waldweg / Hufeisen um Rasen / zwei Reihen mit Mittelweg.

## 3. Schilder und Billboards
bb_46 Tafel am Eingang (Gerüst holz), Wegweiser „Rezeption“ MH-01, Stellplatznummern 1–10 (Pfahlschild) MH-02, Schild „Ruhig wohnen im Grünen“ (verblasst), Regelschild „Ruhezeiten“, Hausnummern an Mobilheimen.

## 4. Eigene Blöcke (Pflicht-Einsatz)
Rinnen/Fallrohre + Regentonne, Terrassen-/Veranda-Geländer, Vorzelt-Block, Carport-Pfosten, Blech-Dachprofile (Tonne/Pult), Anschlusskasten Strom/Wasser, Lampenfamilie Außen (Pfosten-, Wand-, Hauslaterne), Zaun/Hecke-Blöcke ✓, Kiesweg-Decal, Moos/Bewuchs-Decals.

## 5. Fehlliste
| Nr | Block | Prio |
|---|---|---|
| MH-01 | `ls_block_schild_wegweiser_rezeption_1x1`, `_stellplatznummer_pfahl_1x1` (1–10 per Textur) | A |
| MH-02 | `ls_block_mobilheim_wand_blech_vollblock_*` (Wand, Ecke, Fenster, Tür, Dachrand), Farben per Material | **A** |
| MH-03 | `ls_block_mobilheim_dach_tonne_blech_*`, `_pult_*`, `_flachsatteldach_*` (je 3 Varianten) | **A** |
| MH-04 | `ls_block_terrasse_holz_3x4`, `_gelaender_holz_*`, `_veranda_stuetze_*`, `_treppe_aussen_holz_*` | A |
| MH-05 | `ls_block_vorzelt_blech_*`, `_carport_pfosten_*`, `_carport_dach_3x6` | A |
| MH-06 | `ls_block_waschhaus_kabine_*`, `_waschbecken_reihe_1x1`, `_dusche_kabine_1x1`, `_wc_kabine_1x1` | B |
| MH-07 | `ls_block_anschlusskasten_strom_wasser_1x1`, `_zaehlerschrank_1x1`, `_wasserhahn_saeule_1x1` | A |
| MH-08 | `ls_block_wohnwagen_deichsel_1x1`, `_gasflasche_kaefig_1x1`, `_grill_1x1`, `_gartenstuhl_set_1x1`, `_waescheleine_*` (Deko) | C |
| MH-09 | `ls_block_rezeption_theke_klein_*`, `_schluesselbrett_1x1`, `_karte_stellplaetze_wand_2x1` | B |
| MH-10 | `ls_block_decal_kiesweg_*`, `_moos_dach_*`, `_flechten_wand_*` | B |
| MH-11 | Ruinen: Dacheinbruch Blech, Wandlöcher, umgestürztes Mobilheim (Zustände MH-02/03), Fundamentstreifen | A |
Möbel: Fab, lokal.

## 6. Maßprüfung Ausstattung
Ausstattung und Stellflächen nach `MASSPRUEFUNG.md` geprüft (Lord 15.12. 12:03). Pro Raum Maßmarker (Fahrzeug, Hebebühne, Regal, Bett, Bänke …) und Rangierfläche einplanen; Räume < 2,5 m Kantenlänge zusammenlegen. Offene Punkte hier als [Offen] eintragen.

## 7. Varianten und Verfall
Mind. 3 Layout-Varianten nach den Achsen in `VERFALLSSTUFEN.md` (hier konkrete Varianten eintragen, [Offen] solange nicht geplant). Je Layout Verfallsstufen **V0 intakt, V1 leicht, V2 mittel, V3 stark verfallen, V4 halb eingestürzt in Stufen 25/50/75 %** (+ zerstört/völlig zerstört nach Master) mit den Bruch-, Dach-, Decken-, Schutt- und Überwuchsblöcken aus `VERFALLSSTUFEN.md`; Besonderheiten dieses Gebäudes (z. B. Kran, Silo, Becken, Turm, Glasfront) in Abschnitt 5 als Block-Zeilen ergänzen. Fenster/Türen sind eigene Blöcke.
