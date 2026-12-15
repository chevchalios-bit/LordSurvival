
# Bau-Blatt 16 – Krähenau Army & Outdoor Surplus (L312, Ortsausgang Krähenau)

Plan: `docs/poi_plaene/16_kraehenau_army_surplus.md` · `Shop` + Lager · einmalig · **Vollblock** · Regeln wie üblich, Zustände (FEHLLISTE_MASTER §7).

## 1. Lore
**[Lore 5.5, bb_31]** Krähenau Army & Outdoor Surplus, L312, Ortsausgang Krähenau: Einsatzstiefel, Feldjacken, Rucksäcke, Zelte, Werkzeug, Original-BW, An- und Verkauf; Restbestände aus dem Depot (Plan 08). Gerüst beschädigt.

## 2. Gebäude (Vollblock)
Laden 12×9 (4 licht, Satteldach/Pultdach), Lagerhalle Wellblech 14×8 (4–5 licht), 2 Container 6×2,5 (Containertür 3×3), Außenlager unter Plane 10×6. Ausprägungen: Laden vorn + Halle hinten; Laden + Containerlager seitlich; Halle als Hauptbau + Verkaufsanbau.
| Raum | Inhalt | Lampe |
|---|---|---|
| Verkauf | Kleiderstangen, Stiefelwand, Rucksackregale, Zeltmuster, Werkzeugwand, Theke/Kasse | 3 |
| Ankauf | Ankauf-Theke, Waage, Tisch | 1 |
| Umkleide | Kabine, Spiegel | 1 |
| Büro | Schreibtisch 2×1, Aktenschrank | 1 |
| Lager | Metallregale 1×2×2, Feldbetten, Kisten, Paletten | Hallenleuchten 2 |
| Container | Regale | 1 je Container |
Außen: Schotterplatz, Zaun mit Stacheldraht-Lücke, Sandsäcke, Tarnnetz, Lkw-Wrack nur mit Modell (Asset-Verteiler).

## 3. Schilder und Billboards
bb_31 Tafel (Gerüst beschädigt), Fassadenschild „Krähenau Army & Outdoor Surplus“ (verwittert) AS-01, Aushang „Ankauf & Verkauf“, Schild „L312“ (Straßenschild), Preisschilder-Kreide, Hausnummer.

## 4. Eigene Blöcke (Pflicht-Einsatz)
Container-Block-Set (Tür 3×3, Dach, Rost), Wellblech-Wand/Dach, Sandsack-Mauer, Tarnnetz (Hängeblock), Stacheldraht-Aufsatz Zaun, Rinnen/Fallrohre, Außenleuchte Flutlicht, Klima.

## 5. Fehlliste
| Nr | Block | Prio |
|---|---|---|
| AS-01 | `ls_block_schild_fassade_armysurplus_4x1` (Textur austauschbar, 3 Verwitterungsgrade) | **A** |
| AS-02 | `ls_block_container_6x2_5` (Wand, Tür Clips open/close, Dach, 4 Farben via Material, Zustände: heil/verrostet/aufgebrochen/verbeult), `_container_stapel_*` | **A** |
| AS-03 | `ls_block_wellblech_halle_wand_vollblock_*`, `_dach_pult_*`, `_dach_tonne_*`, Rolltor 4×3 | A |
| AS-04 | `ls_block_sandsack_mauer_1x1`, `_ecke`, `_bunkerloch_1x1` (3 Zustände) | A |
| AS-05 | `ls_block_tarnnetz_haengend_3x3` (3 Varianten, zerrissen) | B |
| AS-06 | `ls_block_stacheldraht_aufsatz_*` (Zaun-Aufsatz), `_lueckenzaun_*` | B |
| AS-07 | `ls_block_kleiderstange_jacken_2x1` (3 Füllgrade), `_stiefelwand_2x1`, `_rucksackregal_2x1`, `_zeltmuster_deko_2x2`, `_feldbett_1x2` (auch umgekippt) | B |
| AS-08 | `ls_block_ankauf_theke_1x1`, `_waage_ankauf_1x1`, `_umkleide_kabine_1x1` | B |
| AS-09 | `ls_block_flutlicht_mast_*`, `_flutlicht_wand_*` (P3) | A |
| AS-10 | `ls_block_plane_stuetze_*`, `_plane_zerrissen_*` (Außenlager) | B |
| AS-11 | Ruinen: Plane zerrissen, Lagerdach eingestürzt, Container aufgebrochen | A |
Möbel: Fab, lokal.

## 6. Maßprüfung Ausstattung
Ausstattung und Stellflächen nach `MASSPRUEFUNG.md` geprüft (Lord 15.12. 12:03). Pro Raum Maßmarker (Fahrzeug, Hebebühne, Regal, Bett, Bänke …) und Rangierfläche einplanen; Räume < 2,5 m Kantenlänge zusammenlegen. Offene Punkte hier als [Offen] eintragen.

## 7. Varianten und Verfall
Mind. 3 Layout-Varianten nach den Achsen in `VERFALLSSTUFEN.md` (hier konkrete Varianten eintragen, [Offen] solange nicht geplant). Je Layout Verfallsstufen **V0 intakt, V1 leicht, V2 mittel, V3 stark verfallen, V4 halb eingestürzt in Stufen 25/50/75 %** (+ zerstört/völlig zerstört nach Master) mit den Bruch-, Dach-, Decken-, Schutt- und Überwuchsblöcken aus `VERFALLSSTUFEN.md`; Besonderheiten dieses Gebäudes (z. B. Kran, Silo, Becken, Turm, Glasfront) in Abschnitt 5 als Block-Zeilen ergänzen. Fenster/Türen sind eigene Blöcke.
