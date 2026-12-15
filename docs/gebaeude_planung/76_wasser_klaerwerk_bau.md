
# Bau-Blatt 76 – Wasser- & Klärwerk Rabenbach (Stadtwerke Rabenmark)

Plan: `docs/poi_plaene/76_wasser_klaerwerk_rabenbach.md` · [Offen: Kind Wasserwerk] · einmalig · **Vollblock** · Becken in ganzen Blöcken, Brüstung 1,0 · Regeln: Vollblock (Lord 15.12.), Lampe je Raum, Schild nach Lore, eigene Blöcke vor Fab (Möbel: Fab, lokal), Zustände/Varianten nach FEHLLISTE_MASTER §7, nichts erfinden.

## 1. Lore
**[Lore bb_83, bb_68]** Trinkwasseraufbereitung & Abwasserreinigung, Besichtigung nach Termin, 05341/4400 (= Stadtwerke), Störung 05341/4401, Petrol/Stahlblau, Emblem Wassertropfen im Zahnrad über Wellen. Wirkung im Spiel [Offen].

## 2. Aufbau
Betriebsgebäude 24×14 (Leitwarte, Labor, Technik, Besucherraum), Absetzbecken 30×10 (offen, Brüstung 1), Rundbecken (Näherung aus Blöcken, Ø ≈ 14), Faulturm 8×8 hoch, Filterhalle 16×10, Chlor-/Chemieraum 6×5, Pumpenhaus, Stege 2 breit, Hochbehälter/Wasserturm am Hang. Variationen: am Bach parallel / kompakt mit Faulturm / mit Wasserturm. Lampen: Leitwarte, Hallen, Stegbeleuchtung.

## 3. Schilder
Emblem Tropfen im Zahnrad WK-01, Schild „Wasser- & Klärwerk Rabenbach“ WK-02, Warnschilder Chlor/Gefahrstoff (nur Symbole), Besucher-Hinweis „Besichtigung nach Termin“, Störungsnummer.

## 4. Eigene Blöcke
Beckenwand-Vollblock, Rundbecken-Segmente, Steg-Set, Geländer 1,0, Faulturm-Zylinder (EV-02 teilen), Rohrleitung (NC-02), Pumpen, Schieber, Rechen, Wasserturm.

## 5. Fehlliste
| Nr | Block | Prio |
|---|---|---|
| WK-01 | `ls_block_emblem_wasserwerk_2x2`, `_schild_klaerwerk_*`, `_warn_chlor_*`, `_besichtigung_hinweis_*` | **A** |
| WK-02 | `ls_block_becken_wand_rechteck_*`, `_becken_rund_segment_*` (Ø 14, 6 Segmente), `_becken_wasser_*` (klar/trüb/Algen/leer), `_ueberlauf_*` | **A** |
| WK-03 | `ls_block_faulturm_zylinder_*` (3 Zustände), `_wasserturm_*`, `_hochbehaelter_*`, `_filterbecken_*` | A |
| WK-04 | `ls_block_steg_gitterrost_*`, `_pumpe_gross_*`, `_schieber_*`, `_rechen_*`, `_chlor_tank_*` | B |
| WK-05 | Ruinen | B |

## 6. Maßprüfung Ausstattung
Ausstattung und Stellflächen nach `MASSPRUEFUNG.md` geprüft (Lord 15.12. 12:03). Pro Raum Maßmarker (Fahrzeug, Hebebühne, Regal, Bett, Bänke …) und Rangierfläche einplanen; Räume < 2,5 m Kantenlänge zusammenlegen. Offene Punkte hier als [Offen] eintragen.

## 7. Varianten und Verfall
Mind. 3 Layout-Varianten nach den Achsen in `VERFALLSSTUFEN.md` (hier konkrete Varianten eintragen, [Offen] solange nicht geplant). Je Layout Verfallsstufen **V0 intakt, V1 leicht, V2 mittel, V3 stark verfallen, V4 halb eingestürzt in Stufen 25/50/75 %** (+ zerstört/völlig zerstört nach Master) mit den Bruch-, Dach-, Decken-, Schutt- und Überwuchsblöcken aus `VERFALLSSTUFEN.md`; Besonderheiten dieses Gebäudes (z. B. Kran, Silo, Becken, Turm, Glasfront) in Abschnitt 5 als Block-Zeilen ergänzen. Fenster/Türen sind eigene Blöcke.
