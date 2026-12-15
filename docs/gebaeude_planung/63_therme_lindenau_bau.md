
# Bau-Blatt 63 – Rabenmark-Therme & Freizeitpark Lindenau

Plan: `docs/poi_plaene/63_rabenmark_therme_lindenau.md` · Bad [Offen: Kind] · einmalig · nicht Ferienland (38) · Regeln: Vollblock (Lord 15.12.), Lampe je Raum, Schild nach Lore, eigene Blöcke vor Fab (Möbel: Fab, lokal), Zustände/Varianten nach FEHLLISTE_MASTER §7, nichts erfinden.

## 1. Lore
**[Lore bb_64]** Am Lindenpark 3, Lindenau, 05341/8800 (gleich Vogt Logistik [Offen]), Hallenbad, Sauna, Rutschen, Kegelbahn, Familienkarte 14 €, täglich 9–21 Uhr.

## 2. Aufbau
Badhalle 36×24 (Becken, Rutschenturm, Glasfront), Sauna 10×8, Kegelbahn 16×6, Kasse/Foyer 10×8, Parkplatz, Lindenpark-Freifläche. Variationen: Rutschenturm vorn / L mit Kegelbahn / seitlicher Eingang. Lampen: Hallenreihen, Becken-Unterwasser (aus), Sauna Wandlicht.

## 3. Schilder
Schild „Therme“ + „Familienkarte 14 €“ + „täglich 9–21 Uhr“ (Lore) TH-01, Kassen-Preistafel, Rutschen-Regeln, Wegweiser Lindenpark.

## 4. Eigene Blöcke
Beckenset (FB-02), Rutsche-Segmente, Rutschenturm, Sauna-Set (GG-08), Kegelbahn-Set, Glasfront-Vollblock, Spind-Reihe, Rinnen.

## 5. Fehlliste
| Nr | Block | Prio |
|---|---|---|
| TH-02 | `ls_block_schild_therme_*`, `_familienkarte_tafel_*`, `_rutschenregeln_*` | **A** |
| TH-03 | `ls_block_rutsche_segment_*` (gerade, Kurve, Röhre, Einstieg, Auslauf; 3 Zustände), `_rutschenturm_*` | **A** |
| TH-04 | `ls_block_kegelbahn_bahn_1x6`, `_kegel_pins_*`, `_kugelruecklauf_*`, `_kegel_anzeige_*` | A |
| TH-05 | `ls_block_therme_glasfront_*`, `_hallenbad_decke_*`, `_beckenrand_fliese_*` (FB-02 teilen) | A |
| TH-06 | Ruinen | B |

## 6. Maßprüfung Ausstattung
Ausstattung und Stellflächen nach `MASSPRUEFUNG.md` geprüft (Lord 15.12. 12:03). Pro Raum Maßmarker (Fahrzeug, Hebebühne, Regal, Bett, Bänke …) und Rangierfläche einplanen; Räume < 2,5 m Kantenlänge zusammenlegen. Offene Punkte hier als [Offen] eintragen.

## 7. Varianten und Verfall
Mind. 3 Layout-Varianten nach den Achsen in `VERFALLSSTUFEN.md` (hier konkrete Varianten eintragen, [Offen] solange nicht geplant). Je Layout Verfallsstufen **V0 intakt, V1 leicht, V2 mittel, V3 stark verfallen, V4 halb eingestürzt in Stufen 25/50/75 %** (+ zerstört/völlig zerstört nach Master) mit den Bruch-, Dach-, Decken-, Schutt- und Überwuchsblöcken aus `VERFALLSSTUFEN.md`; Besonderheiten dieses Gebäudes (z. B. Kran, Silo, Becken, Turm, Glasfront) in Abschnitt 5 als Block-Zeilen ergänzen. Fenster/Türen sind eigene Blöcke.
