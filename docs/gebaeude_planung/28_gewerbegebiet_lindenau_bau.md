
# Bau-Blatt 28 – Gewerbegebiet Lindenau, Hallen 1–6

Plan: `docs/poi_plaene/28_gewerbegebiet_lindenau_hallen.md` · `Warehouse` (+ `Shop`) · je Halle einmalig, Halle 1 leer · **Vollblock** · Grundtyp Stahlhalle 20×12, 5 licht. Regeln wie üblich, Zustände (§7). **Halle-Familie wird einmal gebaut und für alle sechs wiederverwendet** (Hallenwand-Set, Tore, Binder = BM-03/04/05).

## 1. Lore
**[Lore]** Gewerbegebiet Lindenau, Hallen 1–6: Halle 1 Belegung nicht belegt [Offen, nicht erfinden]; 2 Lursch's 3D Druck (bb_48, 05341-8833, Logo Lurch im Rund, 3D-Drucker für Kleinteile); 3 Vogt Logistik (bb_18, 05341-8800, Spedition, Lkw-Fahrer CE); 4 Fakedoors Türen & Fenster (bb_52, 05341-9052, „Echte Türen. Echte Fenster.“, „Türen, die wirklich aufgehen“); 5 Fliesen-Center Roth (800 m² Ausstellung); 6 Sport & Fitness Kraftwerk (bb_40, 05341-8247, 24/7, Kurse, Sauna).

## 2. Aufbau (je Halle)
| Halle | Maß | Inhalt | Lampen |
|---|---|---|---|
| 1 leer | 20×12, Lot 20×14 | Rolltor 5×3, Büro-Container, Regalreste, Schild „Halle 1“ | Hallenleuchten |
| 2 Lursch | 20×12 | Empfang/CAD 6×6 (Rechnerplätze), Druckerraum 6–8 Drucker auf Tisch 2×1, Materiallager (Filament), Rolltor 4×3; Ausprägungen: Empfang links; offen mit Galerie; Winkelhalle | je Raum + Druckerlicht |
| 3 Vogt | 24×14, Lot 28×18 | 4 Rolltore 4×3, Laderampe 1 hoch, Regalreihen + Paletten, Büro 6×4 auf Galerie, Lkw-Stellfläche | Hallenreihen |
| 4 Fakedoors | 20×12 | Ausstellung Türen im Raster 1×2/2×2, Montagewerkstatt, Fensterglas-Regal, Büro 4×4 | je Raum |
| 5 Roth | ~28×28 (2 Schiffe) | Musterwände Fliesenfelder, Lager, Kasse, Beratung; Oberlichtband | Hallenleuchten + Spots |
| 6 Kraftwerk | 20×14 | Gerätebereich, Kursraum 8×6, Sauna 4×4 (Holz), Umkleide/Duschen, Empfang, Schlüsselkartenleser | je Raum, Sauna Wandlicht |
Ausprägungen je Halle 3 (Plan).

## 3. Schilder
Hallenschilder „Halle 1–6“ GG-01, Firmenschilder (Austauschtextur) 2–6: Lurch-Logo GG-02, Vogt-LKW-Schild, Fakedoors-Banner „Echte Türen. Echte Fenster.“ GG-03, Roth-Fliesenschild, Kraftwerk-Neonschrift (aus, verwittert) GG-04, Gewerbegebiet-Pylon (alle sechs Namen) GG-05, Hausnummern, Wegweiser Lindenau.

## 4. Eigene Blöcke
Hallenwand/Binder/Tore (BM-03..05), Oberlichtband, Rampenkante, Rinnen/Fallrohre, Lüftung/Klima, Blitzableiter, Außenleuchten, Poller, Schlüsselkartenleser, Saunaofen, Saunabank, Duschkabine (AK-04).

## 5. Fehlliste
| Nr | Block | Prio |
|---|---|---|
| GG-01 | `ls_block_schild_halle_nummer_1x1` (1–6 per Textur), `_gewerbegebiet_pylon_*` | **A** |
| GG-02 | `ls_block_logo_lurch_rund_2x2` (3 Zustände), `_schild_3ddruck_3x1` | A |
| GG-03 | `ls_block_banner_fakedoors_3x1`, `_tuer_ausstellung_1x2` (Rahmen, Zargen, 6 Tür-Muster, Clips), `_fenster_ausstellung_*`, `_glas_regal_2x1`, `_zarge_stapel_1x1` | A |
| GG-04 | `ls_block_neonschrift_kraftwerk_4x1` (aus, verwittert), `_schluesselkartenleser_1x1` | B |
| GG-05 | 3D-Druck-Set: `_drucker_gross_1x1`, `_drucker_klein_1x1`, `_filament_regal_1x2`, `_cad_arbeitsplatz_2x1`, `_prototypen_regal_1x2` | A |
| GG-06 | Logistik-Set: `_rampe_laderampe_*`, `_tor_dock_4x3`, `_dockleveller_1x1`, `_palettenregal_*` (= BM-06), `_lkw_rampe_stoppblock_1x1` | A |
| GG-07 | Fliesen-Set: `_fliesen_musterwand_2x2` (12 Muster per Textur), `_fliesenstapel_*`, `_beratungstisch_*` (= MZ-08 Fliesen-Vollblock) | A |
| GG-08 | Fitness-Set: `_hantelbank_1x2`, `_kurzhantel_regal_1x1`, `_laufband_1x2`, `_crosstrainer_1x2`, `_multistation_2x2`, `_kursraum_spiegel_wand_*`, `_matten_stapel_*`, `_sauna_ofen_1x1`, `_sauna_bank_holz_*`, `_sauna_wand_holz_vollblock_*`, `_spind_reihe_*` (Fab-Geräte als Alternative) | A |
| GG-09 | Ruine je Halle: Dach offen, Wandlöcher, Stahlgerippe | A |
Möbel: Fab, lokal.

## 6. Maßprüfung Ausstattung
Ausstattung und Stellflächen nach `MASSPRUEFUNG.md` geprüft (Lord 15.12. 12:03). Pro Raum Maßmarker (Fahrzeug, Hebebühne, Regal, Bett, Bänke …) und Rangierfläche einplanen; Räume < 2,5 m Kantenlänge zusammenlegen. Offene Punkte hier als [Offen] eintragen.

## 7. Varianten und Verfall
Mind. 3 Layout-Varianten nach den Achsen in `VERFALLSSTUFEN.md` (hier konkrete Varianten eintragen, [Offen] solange nicht geplant). Je Layout Verfallsstufen **V0 intakt, V1 leicht, V2 mittel, V3 stark verfallen, V4 halb eingestürzt in Stufen 25/50/75 %** (+ zerstört/völlig zerstört nach Master) mit den Bruch-, Dach-, Decken-, Schutt- und Überwuchsblöcken aus `VERFALLSSTUFEN.md`; Besonderheiten dieses Gebäudes (z. B. Kran, Silo, Becken, Turm, Glasfront) in Abschnitt 5 als Block-Zeilen ergänzen. Fenster/Türen sind eigene Blöcke.
