
# Bau-Blatt 77 – Landhandel Rabenmark & Getreidesilo Krähenau

Plan: `docs/poi_plaene/77_landhandel_getreidesilo_kraehenau.md` · `Warehouse` · einmalig · **Vollblock** · Silo Höhe 20–25 [Abweichung begründet] · Laden-Teil = Raiffeisen (35) · Regeln: Vollblock (Lord 15.12.), Lampe je Raum, Schild nach Lore, eigene Blöcke vor Fab (Möbel: Fab, lokal), Zustände/Varianten nach FEHLLISTE_MASTER §7, nichts erfinden.

## 1. Lore
**[Lore bb_84]** Krähenau an der B47, 05341/9300, Getreideannahme (Erntezeit täglich), Saatgut, Futtermittel lose & im Sack, Dünger, Pflanzenschutz, Braun/Weizengold, Emblem Weizenähren mit Silo & Rabe. [Offen] ein Betrieb mit Raiffeisen-Markt (35)?

## 2. Aufbau
Silogruppe 4–6 Zellen (Ø 4, Höhe 20–25), Annahmehalle 16×10 mit Auffangschacht und Fahrzeugwaage 18×3, Lagerhalle 20×12, Düngerhalle 16×10, Büro; Variationen: hinter der Annahmehalle / im Winkel mit Lagerhalle / am Bahndamm mit Verladung. Lampen: Hallen, Büro, Silo-Warnleuchte.

## 3. Schilder
Emblem Ähren/Silo/Rabe LH-01, Schild „Landhandel Rabenmark“ LH-02, Annahme-Schild „Erntezeit täglich“, Waage-Hinweis.

## 4. Eigene Blöcke
Silo-Set (KE-02), Fahrzeugwaage (SB-03), Auffangschacht, Förderschnecke, Elevator-Turm, Hallen-Set, Gleisverladung.

## 5. Fehlliste
| Nr | Block | Prio |
|---|---|---|
| LH-01 | `ls_block_emblem_landhandel_aehren_silo_rabe_2x2`, `_schild_landhandel_*`, `_annahme_schild_*` | **A** |
| LH-02 | `ls_block_silo_getreide_*` aus KE-02 (Höhe 20–25: mehrere Segmente), `_foerderschnecke_*`, `_elevator_turm_*`, `_auffangschacht_*`, `_getreide_haufen_*` | **A** |
| LH-03 | Hallen (BM-03/04), Waage (SB-03) | A |
| LH-04 | Ruinen: Silo geplatzt/gekippt | A |

## 6. Maßprüfung Ausstattung
Ausstattung und Stellflächen nach `MASSPRUEFUNG.md` geprüft (Lord 15.12. 12:03). Pro Raum Maßmarker (Fahrzeug, Hebebühne, Regal, Bett, Bänke …) und Rangierfläche einplanen; Räume < 2,5 m Kantenlänge zusammenlegen. Offene Punkte hier als [Offen] eintragen.

## 7. Varianten und Verfall
Mind. 3 Layout-Varianten nach den Achsen in `VERFALLSSTUFEN.md` (hier konkrete Varianten eintragen, [Offen] solange nicht geplant). Je Layout Verfallsstufen **V0 intakt, V1 leicht, V2 mittel, V3 stark verfallen, V4 halb eingestürzt in Stufen 25/50/75 %** (+ zerstört/völlig zerstört nach Master) mit den Bruch-, Dach-, Decken-, Schutt- und Überwuchsblöcken aus `VERFALLSSTUFEN.md`; Besonderheiten dieses Gebäudes (z. B. Kran, Silo, Becken, Turm, Glasfront) in Abschnitt 5 als Block-Zeilen ergänzen. Fenster/Türen sind eigene Blöcke.
