
# Bau-Blatt 56 – Rabenmark-Bahn (RMB): Hauptbahnhof, Güterschuppen, Haltepunkte

Plan: `docs/poi_plaene/56_rabenmark_bahn_rmb.md` · Ergänzung zu Blatt 18; Haltepunkt **wiederholbar (3)** · `Station` [Offen: POI-Designer] · Regeln: Vollblock (Lord 15.12.), Lampe je Raum, Schild nach Lore, eigene Blöcke vor Fab (Möbel: Fab, lokal), Zustände/Varianten nach FEHLLISTE_MASTER §7, nichts erfinden.

## 1. Lore
**[Lore bb_60, bb_66]** „Im Stundentakt durchs Tal“, Linie RB 47 Kaltenbach – Lindenau – Aschendorf, Auskunft 05341/4747 (gleich Autohaus Böhmer [Offen]), Anthrazit/Weinrot/Creme, Emblem Flügelrad über gekreuzten Schienen (kein DB). Gleisschotter vom Basaltwerk (65).

## 2. Aufbau
Hauptbahnhof = Blatt 18 mit Farbwelt/Emblem/Fahrplan RB 47. Güterschuppen 20×8 mit Laderampe (1 hoch), Gleisanschluss, Kran Deko, Schotterhaufen (längs / Kopframpe / Güterhalle mit Kranbahn). Haltepunkt: Bahnsteig 3×14, Wartehäuschen 4×3 (Holz/Ziegel/Inseldach), Fahrplankasten, Automat, Fußgängerüberweg, Bank/Papierkorb. Lampen Bahnsteig + Häuschen.

## 3. Schilder
Emblem Flügelrad RM-01, Haltepunkt-Schild „Lindenau“/„Aschendorf“ RM-02 (Austausch), Fahrplanaushang RB 47, „Im Stundentakt durchs Tal“-Plakat, Auskunft-Nummer.

## 4. Eigene Blöcke
Bahnsteig-/Dach-Set (BF-03/04), Gleis-Familie (BF-05), Wartehäuschen Holz/Ziegel, Kranbahn (BM-08), Verladerampe, Schotter (KW-03).

## 5. Fehlliste
| Nr | Block | Prio |
|---|---|---|
| RM-01 | `ls_block_emblem_rmb_fluegelrad_2x2`, `_haltepunkt_schild_1x1` (Textur Ort), `_plakat_stundentakt_*`, `_fahrplan_rb47_*` | **A** |
| RM-02 | `ls_block_wartehaeuschen_holz_*`, `_ziegel_*`, `_inseldach_*` (3 Zustände) | A |
| RM-03 | `ls_block_verladerampe_*`, `_gueterschuppen_wand_*`, `_gleis_*` (BF-05), `_bahnuebergang_*`, `_fussgaengerueberweg_gleis_*` | A |
| RM-04 | Ruinen | B |

## 6. Maßprüfung Ausstattung
Ausstattung und Stellflächen nach `MASSPRUEFUNG.md` geprüft (Lord 15.12. 12:03). Pro Raum Maßmarker (Fahrzeug, Hebebühne, Regal, Bett, Bänke …) und Rangierfläche einplanen; Räume < 2,5 m Kantenlänge zusammenlegen. Offene Punkte hier als [Offen] eintragen.

## 7. Varianten und Verfall
Mind. 3 Layout-Varianten nach den Achsen in `VERFALLSSTUFEN.md` (hier konkrete Varianten eintragen, [Offen] solange nicht geplant). Je Layout Verfallsstufen **V0 intakt, V1 leicht, V2 mittel, V3 stark verfallen, V4 halb eingestürzt in Stufen 25/50/75 %** (+ zerstört/völlig zerstört nach Master) mit den Bruch-, Dach-, Decken-, Schutt- und Überwuchsblöcken aus `VERFALLSSTUFEN.md`; Besonderheiten dieses Gebäudes (z. B. Kran, Silo, Becken, Turm, Glasfront) in Abschnitt 5 als Block-Zeilen ergänzen. Fenster/Türen sind eigene Blöcke.
