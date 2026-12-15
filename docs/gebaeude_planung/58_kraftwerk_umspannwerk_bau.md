
# Bau-Blatt 58 – Energieverbund Rabenmark – Kraftwerk Süd und Umspannwerk B47

Plan: `docs/poi_plaene/58_kraftwerk_sued_umspannwerk.md` · Großanlage einmalig · Maschinenhalle 36×22 (8 licht), 2 Kühltürme [Offen: Höhe] · Regeln: Vollblock (Lord 15.12.), Lampe je Raum, Schild nach Lore, eigene Blöcke vor Fab (Möbel: Fab, lokal), Zustände/Varianten nach FEHLLISTE_MASTER §7, nichts erfinden.

## 1. Lore
**[Lore]** Energieverbund Rabenmark, Kraftwerk Süd (Grundlast), „Sichere Stromversorgung für Industrie & Gemeinden“, Kühltürme, Hochspannungstrassen, Stahlgrau/Warnorange, Umspannwerk B47. Stromnetz im Spiel = Game-Designer-Entscheid [Offen].

## 2. Aufbau
Maschinenhalle 36×22, Kesselhaus, Schaltanlage 14×10, 2 Kühltürme (Zylinder, Planer-Vorschlag 24 m, Machbarkeit durch Block-Bauer), Umspannwerk-Freiluftfeld mit Trafo-Reihen, Portal-Masten und Gittermasten, Mastreihen zur B47, Zaun mit Warnschildern. Variationen: Kühltürme parallel / U-Anlage / Kompaktanlage. Lampen: Halle, Schaltanlage, Zaunflutlicht.

## 3. Schilder
Werksschild Energieverbund EV-01, Hochspannungswarnschild EV-02, Zutritt-verboten, Anlagenplan.

## 4. Eigene Blöcke
Kühlturm-Set (Mantel-Segment, Boden, Dampf-Deko), Trafo (Groß/Klein), Portal-Mast, Isolator-Reihe, Schaltschrank-Reihe, Turbine/Generator (Deko, 3 Zustände), Rohrleitung (NC-02), Gittermast (FK-02), Zaun + Stacheldraht, Hallen-Set.

## 5. Fehlliste
| Nr | Block | Prio |
|---|---|---|
| EV-01 | `ls_block_schild_energieverbund_*`, `_warnung_hochspannung_*`, `_anlagenplan_tafel_*` | **A** |
| EV-02 | `ls_block_kuehlturm_segment_*` (Hyperbel, 6 Radien-Stufen, 3 Zustände Riss/Teileinsturz), `_kuehlturm_basis_*`, `_dampf_deko_*` | **A** |
| EV-03 | `ls_block_trafo_gross_*`, `_trafo_klein_*`, `_portal_mast_*`, `_isolator_reihe_*`, `_umspann_zaun_*`, `_schaltanlage_wand_*` | **A** |
| EV-04 | `ls_block_turbine_deko_*`, `_generator_deko_*`, `_kessel_*` (NC-02), `_leitstand_pult_*` | B |
| EV-05 | `ls_block_hochspannung_mast_*` (Gitter, Linie, Abspannung) mit Welt-Strommasten abgleichen | A |
| EV-06 | Ruinen | B |

## 6. Maßprüfung Ausstattung
Ausstattung und Stellflächen nach `MASSPRUEFUNG.md` geprüft (Lord 15.12. 12:03). Pro Raum Maßmarker (Fahrzeug, Hebebühne, Regal, Bett, Bänke …) und Rangierfläche einplanen; Räume < 2,5 m Kantenlänge zusammenlegen. Offene Punkte hier als [Offen] eintragen.

## 7. Varianten und Verfall
Mind. 3 Layout-Varianten nach den Achsen in `VERFALLSSTUFEN.md` (hier konkrete Varianten eintragen, [Offen] solange nicht geplant). Je Layout Verfallsstufen **V0 intakt, V1 leicht, V2 mittel, V3 stark verfallen, V4 halb eingestürzt in Stufen 25/50/75 %** (+ zerstört/völlig zerstört nach Master) mit den Bruch-, Dach-, Decken-, Schutt- und Überwuchsblöcken aus `VERFALLSSTUFEN.md`; Besonderheiten dieses Gebäudes (z. B. Kran, Silo, Becken, Turm, Glasfront) in Abschnitt 5 als Block-Zeilen ergänzen. Fenster/Türen sind eigene Blöcke.
