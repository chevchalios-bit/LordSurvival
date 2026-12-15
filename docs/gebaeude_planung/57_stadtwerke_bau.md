
# Bau-Blatt 57 – Stadtwerke Rabenmark (SWR) Kundenzentrum

Plan: `docs/poi_plaene/57_stadtwerke_rabenmark.md` · `Shop`+`Warehouse` [Offen: Kind] · einmalig · Wasserwerk = Blatt 76 · Regeln: Vollblock (Lord 15.12.), Lampe je Raum, Schild nach Lore, eigene Blöcke vor Fab (Möbel: Fab, lokal), Zustände/Varianten nach FEHLLISTE_MASTER §7, nichts erfinden.

## 1. Lore
**[Lore bb_83]** Strom · Trinkwasser · Fernwärme, Störungsdienst 05341/4400 (Störung Wasser 4401), „Energie aus der Region“, Emblem Blitz & Tropfen.

## 2. Aufbau
Kundenzentrum 14×10 (Schalter, Beratung, Zähler-Ausstellung), Betriebsgebäude 14×8 mit Toren 4×3 (Störungsdienst-Fahrzeuge), Lager (Rohre, Zähler, Kabel). Variationen: L / zwei Baukörper mit Hof / Flachbau mit Werkhof. Lampen je Raum.

## 3. Schilder
Emblem Blitz & Tropfen SW-01, Störungsdienst-Aushang 05341/4400, Hausnummer.

## 4. Eigene Blöcke
Zähler-Ausstellung (Zählerkasten-Familie), Kabeltrommel (HW-02), Rohrstapel, Tore, Rinnen.

## 5. Fehlliste
| Nr | Block | Prio |
|---|---|---|
| SW-01 | `ls_block_emblem_stadtwerke_blitz_tropfen_2x2`, `_stoerung_aushang_1x1` | **A** |
| SW-02 | `ls_block_zaehler_ausstellung_*` (Strom, Wasser, Wärme), `_rohr_stapel_*`, `_kabel_trommel_stapel_*`, `_schalter_beratung_*` | B |
| SW-03 | Ruinen | B |

## 6. Maßprüfung Ausstattung
Ausstattung und Stellflächen nach `MASSPRUEFUNG.md` geprüft (Lord 15.12. 12:03). Pro Raum Maßmarker (Fahrzeug, Hebebühne, Regal, Bett, Bänke …) und Rangierfläche einplanen; Räume < 2,5 m Kantenlänge zusammenlegen. Offene Punkte hier als [Offen] eintragen.

## 7. Varianten und Verfall
Mind. 3 Layout-Varianten nach den Achsen in `VERFALLSSTUFEN.md` (hier konkrete Varianten eintragen, [Offen] solange nicht geplant). Je Layout Verfallsstufen **V0 intakt, V1 leicht, V2 mittel, V3 stark verfallen, V4 halb eingestürzt in Stufen 25/50/75 %** (+ zerstört/völlig zerstört nach Master) mit den Bruch-, Dach-, Decken-, Schutt- und Überwuchsblöcken aus `VERFALLSSTUFEN.md`; Besonderheiten dieses Gebäudes (z. B. Kran, Silo, Becken, Turm, Glasfront) in Abschnitt 5 als Block-Zeilen ergänzen. Fenster/Türen sind eigene Blöcke.
