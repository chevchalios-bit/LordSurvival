
# Bau-Blatt 67 – Gesamtschule & Berufskolleg Kaltenbach (Schulzentrum)

Plan: `docs/poi_plaene/67_gesamtschule_berufskolleg_kaltenbach.md` · `School` · einmalig · **Vollblock** · Aula 6 licht (begründet) · Regeln: Vollblock (Lord 15.12.), Lampe je Raum, Schild nach Lore, eigene Blöcke vor Fab (Möbel: Fab, lokal), Zustände/Varianten nach FEHLLISTE_MASTER §7, nichts erfinden.

## 1. Lore
**[Lore]** Schulstraße 8, Kaltenbach, Klassen 5–13, Abitur & Ausbildung, Ganztag & Mensa, Anmeldung ab Februar im Sekretariat, 05341/3300, Träger Landkreis, Dunkelblau/Ocker, Emblem aufgeschlagenes Buch mit Doktorhut & Eichenblatt.

## 2. Aufbau
Hauptgebäude 44×14, 3 Gesch., Flure 3 breit, Klassen 8×7 (Tischreihen 2×1, Pult, Tafelwand), Treppenhäuser U-Lauf 2+2, Fachräume (Chemie/Physik mit Labortischen 2×1, Kunst, Musik), Bibliothek 12×8, Berufstrakt 24×12 mit Toren 3×3, Mensa 16×12 + Küche 8×6, Aula/Turnhalle 28×16 (6 licht), Hausmeisterhaus 9×8, Schulhof mit Zaun. Variationen: 70er Zeilenbau / 90er Winkel mit Glasfoyer / Pavillon-Campus. Lampen je Raum, Flure, Turnhalle Hallenleuchten.

## 3. Schilder
Schulschild „Gesamtschule & Berufskolleg Kaltenbach“ SC-01 (Dunkelblau/Ocker), Emblem Buch/Doktorhut SC-02, Anmelde-Aushang (Lore-Wortlaut), Raumnummern SC-03, Fluchtplan, Pausenhof-Regeln.

## 4. Eigene Blöcke
Schulfassade-Vollblock, Flurtür-Set (Clips), Treppenhaus-Set (HT-A07), Spinde, Tafel-Wand, Labor-Set, Turnhallen-Set (Boden, Linien, Tore, Wandstangen), Fahrradständer (BF-09), Schulhof-Zaun.

## 5. Fehlliste
| Nr | Block | Prio |
|---|---|---|
| SC-S01 | `ls_block_schild_schule_*`, `_emblem_buch_doktorhut_2x2`, `_raumnummer_1x1`, `_anmelde_aushang_*`, `_fluchtplan_*` | **A** |
| SC-S02 | `ls_block_tafel_wand_3x2` (Kreide, Whiteboard, zerbrochen), `_klassenzimmer_tischreihe_2x1`, `_lehrerpult_*`, `_spind_reihe_flur_*`, `_garderobe_*` | **A** |
| SC-S03 | `ls_block_labortisch_2x1`, `_abzug_*`, `_physik_regal_*`, `_kunstraum_staffelei_*`, `_musik_klavier_*` | B |
| SC-S04 | `ls_block_turnhalle_boden_*`, `_wandstange_*`, `_basketballkorb_*`, `_turnmatte_*`, `_handballtor_*`, `_buehne_aula_*` | A |
| SC-S05 | `ls_block_mensa_ausgabe_theke_*` (Reihe 1,00), `_mensa_tisch_bank_*`, `_tablett_*` | B |
| SC-S06 | `ls_block_werkstatt_hobelbank_*`, `_drehbank_*`, `_schweisstisch_*` (Berufskolleg; GP-05 teilen) | B |
| SC-S07 | Ruinen | A |

## 6. Maßprüfung Ausstattung
Ausstattung und Stellflächen nach `MASSPRUEFUNG.md` geprüft (Lord 15.12. 12:03). Pro Raum Maßmarker (Fahrzeug, Hebebühne, Regal, Bett, Bänke …) und Rangierfläche einplanen; Räume < 2,5 m Kantenlänge zusammenlegen. Offene Punkte hier als [Offen] eintragen.

## 7. Varianten und Verfall
Mind. 3 Layout-Varianten nach den Achsen in `VERFALLSSTUFEN.md` (hier konkrete Varianten eintragen, [Offen] solange nicht geplant). Je Layout Verfallsstufen **V0 intakt, V1 leicht, V2 mittel, V3 stark verfallen, V4 halb eingestürzt in Stufen 25/50/75 %** (+ zerstört/völlig zerstört nach Master) mit den Bruch-, Dach-, Decken-, Schutt- und Überwuchsblöcken aus `VERFALLSSTUFEN.md`; Besonderheiten dieses Gebäudes (z. B. Kran, Silo, Becken, Turm, Glasfront) in Abschnitt 5 als Block-Zeilen ergänzen. Fenster/Türen sind eigene Blöcke.
