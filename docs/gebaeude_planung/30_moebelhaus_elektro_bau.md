
# Bau-Blatt 30 – Möbelhaus Waldheim und Fokus Elektromarkt (Lindenau)

Plan: `docs/poi_plaene/30_moebel_waldheim_fokus_elektro.md` · `Warehouse` + `Shop` · einmalig · **Vollblock**. Möbel dort ausnahmslos **Fab-Modelle, lokal** (Lord 09:30) mit LOD-Pflicht, Möbelraster; Gebäude selbst Vollblock. Regeln wie üblich, Zustände (§7).

## 1. Lore
**[Lore 2.5, bb_12/bb_13]** Möbelhaus Waldheim: 4.000 m² Ausstellung, Lieferung & Montage, Lindenau B47 (Gerüst monopol). Fokus Elektromarkt: TV, Waschmaschinen, Tiefpreis-Garantie, Gewerbegebiet Lindenau (Gerüst v_doppelt).

## 2. Aufbau
**Waldheim:** Großbau 60×36 (Planer: Raster-Näherung der 4.000 m²: 2 Geschosse × 36×55), Foyer 8×6, Wohnzimmer-/Schlafzimmer-/Küchen-/Kinder-/Büro-Inseln, Rolltreppe, Kasse/Beratung, Lager mit Rampen 3×3, Auslieferungshof. Ausprägungen: Langbau Eingang mittig; gestaffelte Baukörper; zwei Hallen mit Glasverbinder.
**Fokus:** Markt 36×22 (Regalgänge, TV-Wand, Waschmaschinen-Reihen, Kasse, Kundendienst), Lager 12×10 mit Rampen. Ausprägungen: quer; längs mit Vorbau; Eckmarkt.
Lampen: Hallenreihen + je Ausstellungsinsel Steh-/Pendelleuchten (Verkaufsware, Birne sichtbar), Technikräume.

## 3. Schilder
bb_12/bb_13 Tafeln; Pylon WH-01 „Möbel Waldheim“; Fassadenbuchstaben „FOKUS“ EM-01; Preisschilder, Abteilungsschilder hängend (= BM-02), „Tiefpreis-Garantie“-Banner EM-02, Lieferservice-Schild.

## 4. Eigene Blöcke
Hallen-Set (BM-03..05), Glasverbinder-Set, Rolltreppe (RC-05), Ausstellungs-Sockel/Podeste, Kassen (BM-09), Rampen, Rinnen, Klima, Außenleuchten, Pylon.

## 5. Fehlliste
| Nr | Block | Prio |
|---|---|---|
| MW-01 | `ls_block_pylon_moebel_*` (= BM-01 teilen), `_banner_tiefpreis_3x1`, `_buchstaben_fokus_*` | A |
| MW-02 | `ls_block_ausstellung_podest_2x2`, `_raumtrenner_wand_*` (Ausstellungsinsel-Wand 3 Typen), `_ausstellung_teppich_*` | A |
| MW-03 | `ls_block_glasverbinder_*` (Glasfassade 5 licht, Dach, Tür) | B |
| MW-04 | `ls_block_tv_wand_3x2` (Bildschirmfläche, 3 Zustände aus/Rauschen/zerbrochen), `_waschmaschinen_reihe_*`, `_kuehlschrank_reihe_*`, `_regalgang_elektro_*` (3 Füllgrade) | **A** |
| MW-05 | `ls_block_kundendienst_theke_*`, `_lieferwagen_rampe_*`, `_montage_werkbank_*` | B |
| MW-06 | Ruine: Dach/Geschossdecke eingestürzt, Rolltreppe verschüttet | A |
Fab-Möbel: Wohnzimmer, Schlafzimmer, Küche, Kinder, Büro, Garten in je 3 Stilen (Liste an Asset-Verteiler).

## 6. Maßprüfung Ausstattung
Ausstattung und Stellflächen nach `MASSPRUEFUNG.md` geprüft (Lord 15.12. 12:03). Pro Raum Maßmarker (Fahrzeug, Hebebühne, Regal, Bett, Bänke …) und Rangierfläche einplanen; Räume < 2,5 m Kantenlänge zusammenlegen. Offene Punkte hier als [Offen] eintragen.

## 7. Varianten und Verfall
Mind. 3 Layout-Varianten nach den Achsen in `VERFALLSSTUFEN.md` (hier konkrete Varianten eintragen, [Offen] solange nicht geplant). Je Layout Verfallsstufen **V0 intakt, V1 leicht, V2 mittel, V3 stark verfallen, V4 halb eingestürzt in Stufen 25/50/75 %** (+ zerstört/völlig zerstört nach Master) mit den Bruch-, Dach-, Decken-, Schutt- und Überwuchsblöcken aus `VERFALLSSTUFEN.md`; Besonderheiten dieses Gebäudes (z. B. Kran, Silo, Becken, Turm, Glasfront) in Abschnitt 5 als Block-Zeilen ergänzen. Fenster/Türen sind eigene Blöcke.
