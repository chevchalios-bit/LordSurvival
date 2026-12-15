
# Bau-Blatt 36 – Preisfuchs Discount und Gartencenter Grünberg

Plan: `docs/poi_plaene/36_handel_kaltenbach_lindenau.md` · Preisfuchs `Supermarket` **wiederholbar (5)**, Gartencenter einmalig. Regeln: alle Gebäude Vollblock (Lord 15.12.), Lampe je Raum, Schild nach Lore, eigene Blöcke vor Fab (Möbel: Fab, lokal), Zustände/Varianten nach FEHLLISTE_MASTER §7, nichts erfinden ([Lore]/[Plan]/[Offen]). Teilt Supermarkt-Familie (Blatt 10).

## 1. Lore
**[Lore 2.5, 8, bb_41]** Preisfuchs Discount, Kaltenbach-Süd, „Billiger geht's nicht“; Gartencenter & Baumschule Grünberg, Lindenau B47, „Alles für den Garten in der Rabenmark“ (Saatgut, Werkzeug als Loot).

## 2. Aufbau
**Preisfuchs:** Flachbau 24×14, karge Regale, Palettenware, Kasse am Eingang, Pfandautomat, Anlieferung hinten; Variationen quer / Winkel mit Parkplatz / Dorf / Eck / Vordach. **Grünberg:** Halle 20×10, Gewächshaus 16×8 (Glasdach-Schiff), Pflanztische, Baumschulfeld (Textur), Erdsilo, Büro; Halle + Gewächshaus parallel / Gewächshaus im Winkel / Halle mit Außenverkauf. Lampen: Verkaufshalle Reihen, Gewächshaus Hängelampen.

## 3. Schilder
Preisfuchs-Pylon mit Fuchskopf PF-01, „Billiger geht's nicht“-Banner PF-02, Preisschild-Optik (Gelb/Rot-Schilder), Gartencenter-Schild GC-01, Pflanzschilder.

## 4. Eigene Blöcke
Supermarkt-Set (SM-*), Gewächshaus (Glas/Alu, 3 Zustände), Pflanztisch, Erdsilo, Rinnen, Einkaufswagen-Box.

## 5. Fehlliste
| Nr | Block | Prio |
|---|---|---|
| PF-01 | `ls_block_pylon_discount_*`, `_banner_billiger_3x1`, `_preisschild_gelb_*` | **A** |
| PF-02 | `ls_block_palettenware_regal_*` (karg), `_pfandautomat_1x1`, `_kasse_discount_*` | A |
| GC-01 | `ls_block_gewaechshaus_glas_*` (Wand, Dach, Tür; intakt/zerbrochen/überwuchert), `_pflanztisch_2x1`, `_topf_regal_*`, `_erdsack_stapel_*`, `_erdsilo_*` | **A** |
| GC-02 | `ls_block_baumschule_feld_decal_*`, `_jungbaum_reihe_*` (Deko), `_giesskanne_*`, `_schlauchtrommel_*` | B |
| GC-03 | Ruinen | A |

## 6. Maßprüfung Ausstattung
Ausstattung und Stellflächen nach `MASSPRUEFUNG.md` geprüft (Lord 15.12. 12:03). Pro Raum Maßmarker (Fahrzeug, Hebebühne, Regal, Bett, Bänke …) und Rangierfläche einplanen; Räume < 2,5 m Kantenlänge zusammenlegen. Offene Punkte hier als [Offen] eintragen.

## 7. Varianten und Verfall
Mind. 3 Layout-Varianten nach den Achsen in `VERFALLSSTUFEN.md` (hier konkrete Varianten eintragen, [Offen] solange nicht geplant). Je Layout Verfallsstufen **V0 intakt, V1 leicht, V2 mittel, V3 stark verfallen, V4 halb eingestürzt in Stufen 25/50/75 %** (+ zerstört/völlig zerstört nach Master) mit den Bruch-, Dach-, Decken-, Schutt- und Überwuchsblöcken aus `VERFALLSSTUFEN.md`; Besonderheiten dieses Gebäudes (z. B. Kran, Silo, Becken, Turm, Glasfront) in Abschnitt 5 als Block-Zeilen ergänzen. Fenster/Türen sind eigene Blöcke.
