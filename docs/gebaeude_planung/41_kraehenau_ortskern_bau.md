
# Bau-Blatt 41 – Krähenau: Forsthaus, Funkmast, Waffen & Jagd Wolfsberg, Holzhof Tann, Baustelle B47-Ausbau

Plan: `docs/poi_plaene/41_kraehenau_ortskern.md` · Forsthaus und Baustelle **wiederholbar (5)**, Funkmast/Wolfsberg/Holzhof einmalig. Regeln: Vollblock (Lord 15.12.), Lampe je Raum, Schild nach Lore, eigene Blöcke vor Fab (Möbel: Fab, lokal), Zustände/Varianten nach FEHLLISTE_MASTER §7, nichts erfinden.

## 1. Lore
**[Lore 1, 2.1, 2.8, 5.5]** Krähenau: Forsthaus, Funkmast, Waffen & Jagd Wolfsberg (kleinerer Zweitladen, Loot-Hotspot), Holzhof Tann (Brennholz, Bauholz, Sägewerk), Baustelle Straßenbau Brenner (B47-Ausbau). Sperrgebiet-Gerüchte um Krähenau.

## 2. Aufbau
| Betrieb | Haus | Inhalt / Variationen |
|---|---|---|
| Forsthaus | 10×8 Holz/Putz, steiles Satteldach, Lot 16×14 | Holzlager, Zwinger, Geweihe, Hochsitz; Blockhaus / Putzhaus+Anbau / mit Stall / Jagdhütte+Veranda / Forstamt-Kleinbau |
| Funkmast | Stahlgitter-Mast (hoch), Betriebsraum 5×4, Zaun, Notstrom | Mast mit Raum / auf Kuppe / mit Container |
| Wolfsberg | Laden 10×8, Werkstattecke 3×3, Lager | Ladenhaus / mit Stall-Anbau / Waldhaus; kleiner als Falk (11) |
| Holzhof Tann | Sägewerkhalle 14×8, Holzstapel, Büro 4×4, Schuppen | Halle+Stapelplatz / U-Hof / am Bach |
| Baustelle Brenner | Bauwagen, Container, Absperrung, Baumaschinen (Modelle nach Freigabe), Schotterhaufen | 5 Variationen |
Lampen je Raum, Funkmast-Warnleuchte.

## 3. Schilder
Forsthaus-Schild (Waldamt) FK-01, Wolfsberg-Ausleger (Wolfskopf) FK-02, Holzhof-Schild FK-03, Baustellenschild/Umleitung Brenner FK-04, Funkmast-Warnschild, Hochsitz-Schild.

## 4. Eigene Blöcke
Blockhaus-Set (HT-01), Hochsitz, Zwinger, Stahlgitter-Mast-Set (Segment, Plattform, Leiter, Antenne), Sägegatter, Holzstapel-Familie, Bauwagen, Absperrbaken, Rinnen.

## 5. Fehlliste
| Nr | Block | Prio |
|---|---|---|
| FK-01 | `ls_block_schild_forsthaus_*`, `_ausleger_wolfskopf_1x1`, `_holzhof_schild_3x1`, `_baustelle_umleitung_*`, `_warnschild_funkmast_1x1` | **A** |
| FK-02 | `ls_block_gittermast_segment_*` (4×4×4, 3 Zustände), `_mast_plattform_*`, `_antenne_*`, `_mast_leiter_*`, `_betriebsraum_wand_*`, `_notstrom_aggregat_*` | **A** |
| FK-03 | `ls_block_saegegatter_*`, `_sägewerk_foerderband_*`, `_stammstapel_*`, `_schnittholz_stapel_*` (3 Füllgrade), `_hackschnitzel_haufen_*` | A |
| FK-04 | `ls_block_zwinger_*`, `_geweih_wand_*`, `_hochsitz_*`, `_futterstelle_wild_*` | B |
| FK-05 | Baustelle: `_bauwagen_*`, `_absperrbake_*`, `_kegel_*`, `_schotter_haufen_*`, `_asphalt_fraese_*`, `_baustellenampel_*` | A |
| FK-06 | Wolfsberg Innen: Vitrine/Regal (WJ-04/05), Werkbank (WJ-07) teilen | B |
| FK-07 | Ruinen | A |

## 6. Maßprüfung Ausstattung
Ausstattung und Stellflächen nach `MASSPRUEFUNG.md` geprüft (Lord 15.12. 12:03). Pro Raum Maßmarker (Fahrzeug, Hebebühne, Regal, Bett, Bänke …) und Rangierfläche einplanen; Räume < 2,5 m Kantenlänge zusammenlegen. Offene Punkte hier als [Offen] eintragen.

## 7. Varianten und Verfall
Mind. 3 Layout-Varianten nach den Achsen in `VERFALLSSTUFEN.md` (hier konkrete Varianten eintragen, [Offen] solange nicht geplant). Je Layout Verfallsstufen **V0 intakt, V1 leicht, V2 mittel, V3 stark verfallen, V4 halb eingestürzt in Stufen 25/50/75 %** (+ zerstört/völlig zerstört nach Master) mit den Bruch-, Dach-, Decken-, Schutt- und Überwuchsblöcken aus `VERFALLSSTUFEN.md`; Besonderheiten dieses Gebäudes (z. B. Kran, Silo, Becken, Turm, Glasfront) in Abschnitt 5 als Block-Zeilen ergänzen. Fenster/Türen sind eigene Blöcke.
