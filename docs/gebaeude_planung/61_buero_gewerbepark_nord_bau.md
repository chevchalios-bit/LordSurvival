
# Bau-Blatt 61 – Büro- & Gewerbepark Rabenmark-Nord

Plan: `docs/poi_plaene/61_buero_gewerbepark_nord.md` · `Warehouse`+`Shop` · einmalig · nicht neben JVA (69), nicht identisch mit Gewerbepark Aschendorf (42) · Regeln: Vollblock (Lord 15.12.), Lampe je Raum, Schild nach Lore, eigene Blöcke vor Fab (Möbel: Fab, lokal), Zustände/Varianten nach FEHLLISTE_MASTER §7, nichts erfinden.

## 1. Lore
**[Lore bb_62]** Büro-, Praxis- & Lagerflächen ab 450 € / Monat, Vermietung 05341/62080, Rabenmark-Nord, direkt an der B47.

## 2. Aufbau
Bürohaus 30×12 (3 Gesch., Flachdach), Praxisriegel 24×10, Lagerhalle 24×14, Parkplatz, Pylon mit Tafel „ab 450 € / Monat“. Variationen: Reihe am Parkplatz / L mit Innenhof / gestaffelte Riegel. Lampen je Raum, Flure, Hallenreihen.

## 3. Schilder
Pylon mit Mietflächen-Tafel (Lore-Wortlaut) BN-01 (= GP-01 Austausch), Firmenschilder-Wand im Foyer BN-02, Vermietungs-Banner, Hausnummern.

## 4. Eigene Blöcke
Hallen-Set, Bürofassade Vollblock, Flachdach-Attika, Foyer-Set, Briefkastenanlage, Rinnen.

## 5. Fehlliste
| Nr | Block | Prio |
|---|---|---|
| BN-N01 | `ls_block_firmenschilder_wand_*` (6 Tafeln, Austausch), `_vermietungs_banner_*` (Lore-Wortlaut) | **A** |
| BN-N02 | `ls_block_buero_fassade_vollblock_*` (Glas/Putz 90er, Fensterband), `_attika_*`, `_foyer_*` | A |
| BN-N03 | Ruinen | B |

Hallen/Pylon/Büro aus Blättern 28, 42 wiederverwenden.

## 6. Maßprüfung Ausstattung
Ausstattung und Stellflächen nach `MASSPRUEFUNG.md` geprüft (Lord 15.12. 12:03). Pro Raum Maßmarker (Fahrzeug, Hebebühne, Regal, Bett, Bänke …) und Rangierfläche einplanen; Räume < 2,5 m Kantenlänge zusammenlegen. Offene Punkte hier als [Offen] eintragen.

## 7. Varianten und Verfall
Mind. 3 Layout-Varianten nach den Achsen in `VERFALLSSTUFEN.md` (hier konkrete Varianten eintragen, [Offen] solange nicht geplant). Je Layout Verfallsstufen **V0 intakt, V1 leicht, V2 mittel, V3 stark verfallen, V4 halb eingestürzt in Stufen 25/50/75 %** (+ zerstört/völlig zerstört nach Master) mit den Bruch-, Dach-, Decken-, Schutt- und Überwuchsblöcken aus `VERFALLSSTUFEN.md`; Besonderheiten dieses Gebäudes (z. B. Kran, Silo, Becken, Turm, Glasfront) in Abschnitt 5 als Block-Zeilen ergänzen. Fenster/Türen sind eigene Blöcke.
