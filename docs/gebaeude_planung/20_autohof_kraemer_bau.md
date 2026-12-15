
# Bau-Blatt 20 – Autohof Krämer (B47)

Plan: `docs/poi_plaene/20_autohof_kraemer.md` · `RestStop` + `GasStation` (wie 09) · einmalig · **Vollblock** · nie direkt neben Zapfhaus (09). Regeln wie üblich, Zustände (§7).

## 1. Lore
**[Lore 2.7, bb_02]** „Nur 2 km“, Diesel, Dusche, Restaurant; Wegweiser „Autohof Krämer · 2 km“; Survival-Graffiti „ÜBERLEBENDE → AUTOHOF KRÄMER“ (Lore sagt nicht, ob besetzt). Gerüst monopol.

## 2. Aufbau (Vollblock)
Restaurant + Shop 20×11 (4+1), Duschtrakt 9×5 (Kabinen 2×2, Spinde 1×2), Küche/Lager 10×6, Vordach 14×3, Dieselinsel unter Blechvordach (4 m licht), Lkw-Stellplätze als Geländetextur. Ausprägungen: Langbau parallel B47; Winkelbau mit Duschtrakt im Winkel; durchgehendes Vordach über Eingang + Insel.
| Raum | Inhalt | Lampe |
|---|---|---|
| Gastraum | Sitznischen, Theke + Hocker, Kasse, Kühlung | 4 |
| Küche | Gastro-Küche, Lüftung | 2 |
| Shop | Regale, Kühlregal | 2 |
| Duschtrakt | Kabinen, Spinde, WC | 1 je Kabine |
| Lager | | 1 |
Survival-Zustand: Barrikaden (Zaun, Fässer, Paletten), Zeltreste, Schlafplätze, Graffiti an der Zufahrt.

## 3. Schilder und Billboards
bb_02 Tafel, Pylon AK-01 „Autohof Krämer“ (Dieselpreisanzeige), Wegweiser „· 2 km“, Graffiti „ÜBERLEBENDE → AUTOHOF KRÄMER“ AK-02, Duschen-/WC-Schilder, Lkw-Einfahrt-Schilder, Hausnummer.

## 4. Eigene Blöcke (Pflicht-Einsatz)
Tank-/Dieselsäule (Tankstellen-Set P4 ✓), Blechvordach Stahlstützen (P1), Pylon-Mast, Lüftungshauben Küche, Klima, Solar teils, Rinnen/Fallrohre, Ablaufrinne/Ölabscheider-Deckel, Barrikaden-Set, Außenleuchten/Masten, Lkw-Poller.

## 5. Fehlliste (nutzt P1/P3/P4/P5/P9)
| Nr | Block | Prio |
|---|---|---|
| AK-01 | `ls_block_pylon_autohof_*` mit Preistafel-Segment (Textur austauschbar) | **A** |
| AK-02 | `ls_block_graffiti_ueberlebende_autohof_*` (Block/Decal, 3 Zustände) | A |
| AK-03 | `ls_block_dieselsaeule_lkw_*` (höherer Schlauch), `_zapfpistole_lkw_1x1`, `_adblue_saeule_1x1` | A |
| AK-04 | `ls_block_duschkabine_2x2` (Tür Clip), `_spind_reihe_1x2`, `_sanitaer_trennwand_*`, `_waschbecken_reihe_*` | A |
| AK-05 | `ls_block_gastro_theke_hocker_*`, `_sitznische_*`, `_gastro_kueche_edelstahl_*`, `_abzugshaube_2x1` (Reihe 1,00) | A |
| AK-06 | `ls_block_barrikade_*` (Zaunsegmente, Fass-Stapel, Paletten-Wand, Autoreifen, Schrottwand, jeweils intakt/durchbrochen) | **A** |
| AK-07 | `ls_block_zelt_*`, `_matratze_*`, `_schlafsack_*`, `_feuerstelle_*` (Survival-Deko) | B |
| AK-08 | `ls_block_lkw_stellplatz_decal_*`, `_wegweiser_*`, `_schranke_*` | B |
| AK-09 | Ruine: Vordach eingestürzt, Barrikade durchbrochen, Dach teils offen | A |
Möbel: Fab, lokal.

## 6. Maßprüfung Ausstattung
Ausstattung und Stellflächen nach `MASSPRUEFUNG.md` geprüft (Lord 15.12. 12:03). Pro Raum Maßmarker (Fahrzeug, Hebebühne, Regal, Bett, Bänke …) und Rangierfläche einplanen; Räume < 2,5 m Kantenlänge zusammenlegen. Offene Punkte hier als [Offen] eintragen.

## 7. Varianten und Verfall
Mind. 3 Layout-Varianten nach den Achsen in `VERFALLSSTUFEN.md` (hier konkrete Varianten eintragen, [Offen] solange nicht geplant). Je Layout Verfallsstufen **V0 intakt, V1 leicht, V2 mittel, V3 stark verfallen, V4 halb eingestürzt in Stufen 25/50/75 %** (+ zerstört/völlig zerstört nach Master) mit den Bruch-, Dach-, Decken-, Schutt- und Überwuchsblöcken aus `VERFALLSSTUFEN.md`; Besonderheiten dieses Gebäudes (z. B. Kran, Silo, Becken, Turm, Glasfront) in Abschnitt 5 als Block-Zeilen ergänzen. Fenster/Türen sind eigene Blöcke.
