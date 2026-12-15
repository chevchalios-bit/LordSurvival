
# Bau-Blatt 34 – Privatbrauerei Kaltenbach und Getränkemarkt Durstlöscher

Plan: `docs/poi_plaene/34_brauerei_kaltenbach_getraenkemarkt.md` · Brauerei einmalig (`Warehouse+Shop`), Getränkemarkt **wiederholbar (5 Variationen)**. Regeln: alle Gebäude Vollblock (Lord 15.12.), Lampe je Raum, Schild nach Lore, eigene Blöcke vor Fab (Möbel: Fab, lokal), Zustände/Varianten nach FEHLLISTE_MASTER §7, nichts erfinden ([Lore]/[Plan]/[Offen]).

## 1. Lore
**[Lore 2.6, 2.5, bb_03]** Privatbrauerei Kaltenbach (Kaltenbacher Pils), seit 1874, „Echt aus der Rabenmark.“, Leitmarke; Getränkemarkt Durstlöscher, Aschendorf, „Kaltenbacher Pils im Kasten“ (Wiederholung [Plan]).

## 2. Aufbau
**Brauerei** 26×14 Ziegel (1874-Stil), Sudhaus mit Kupferkesseln 2×2, Gärkeller, Abfüllung, Ausschank-Stube 8×6, Hof mit Fass-/Kistenstapeln, Schornstein 4×4 hoch; Backsteinbau mit Schornstein / Winkel mit Hof / Ausschank-Anbau. Lampen: Sudhaus Pendel, Stube Wandlampen, Keller. **Getränkemarkt** Halle 16×10, Kistenregale, Pfandrücknahme, Kasse, Rampe; Variationen: quer, Vordach, Anbau am Markt, Dorfhandel, Eckmarkt.

## 3. Schilder
bb_03 Tafel, Fassadenschrift „Kaltenbacher Pils“ BR-01 (Ziegel-Emaille), Bierwerbe-Schild, Brauerei-Emblem, Pfandautomat-Schild, Getränkemarkt-Pylon BR-02, Hausnummern.

## 4. Eigene Blöcke
Ziegel-Vollblock-Set mit Rundbogen/Gesims/Sockel, Schornstein-Set (4×4), Kupferkessel, Fassrampe, Rinnen, Kistenregal-Familie, Lastenaufzug.

## 5. Fehlliste
| Nr | Block | Prio |
|---|---|---|
| BR-01 | `ls_block_schild_emaille_bier_2x1`, `_brauerei_fassadenschrift_4x1`, `_pylon_getraenkemarkt_*` | **A** |
| BR-02 | `ls_block_sudkessel_kupfer_2x2` (intakt/oxidiert/beschädigt), `_gaerbottich_*`, `_abfuellanlage_*`, `_fass_stapel_*`, `_bierkasten_stapel_*` (3 Füllgrade) | **A** |
| BR-03 | `ls_block_ziegel_brauerei_vollblock_*` (Rundbogen, Gesims, Sockel, Giebel), `_schornstein_ziegel_4x4_hoch` | A |
| BR-04 | `ls_block_pfand_automat_1x1`, `_kistenregal_hoch_*`, `_lastenaufzug_2x2` | B |
| BR-05 | `ls_block_ausschank_theke_*` (Fass-Zapf, Reihe 1,00), `_stammtisch_*` | B |
| BR-06 | Ruinen: Schornstein gestürzt, Sudhaus offen | A |

## 6. Maßprüfung Ausstattung
Ausstattung und Stellflächen nach `MASSPRUEFUNG.md` geprüft (Lord 15.12. 12:03). Pro Raum Maßmarker (Fahrzeug, Hebebühne, Regal, Bett, Bänke …) und Rangierfläche einplanen; Räume < 2,5 m Kantenlänge zusammenlegen. Offene Punkte hier als [Offen] eintragen.

## 7. Varianten und Verfall
Mind. 3 Layout-Varianten nach den Achsen in `VERFALLSSTUFEN.md` (hier konkrete Varianten eintragen, [Offen] solange nicht geplant). Je Layout Verfallsstufen **V0 intakt, V1 leicht, V2 mittel, V3 stark verfallen, V4 halb eingestürzt in Stufen 25/50/75 %** (+ zerstört/völlig zerstört nach Master) mit den Bruch-, Dach-, Decken-, Schutt- und Überwuchsblöcken aus `VERFALLSSTUFEN.md`; Besonderheiten dieses Gebäudes (z. B. Kran, Silo, Becken, Turm, Glasfront) in Abschnitt 5 als Block-Zeilen ergänzen. Fenster/Türen sind eigene Blöcke.
