
# Bau-Blatt 73 – Standortdepot & Übungsplatz Rabenforst

Plan: `docs/poi_plaene/73_standortdepot_rabenforst.md` · `MilitaryBase` · einmalig · **Vollblock** · Sperrgebiet · teilt Depot-Familie (Blatt 08, DP-*) und Bunker (54) · Regeln: Vollblock (Lord 15.12.), Lampe je Raum, Schild nach Lore, eigene Blöcke vor Fab (Möbel: Fab, lokal), Zustände/Varianten nach FEHLLISTE_MASTER §7, nichts erfinden.

## 1. Lore
**[Lore bb_78]** Sperrgebiet/militärischer Kontrollbereich, Zutritt verboten, Schießbetrieb möglich, Wache 05341/8100, Oliv/Sand, Emblem Eichenzweige-Schild mit Rabe (kein Bundeswehr-Emblem). Passt zu Stahl-Bunkertüren und Zivilschutz-Kontrollpunkten. Schild `sperr_kontrollpunkt_zivilschutz` existiert in `_schilder\`.

## 2. Aufbau
Tor 1 mit Schranke, Wachhaus 5×4, Kontrollpunkt, Zaun mit Sicherheitsstreifen, 2 Unterkünfte 24×10 (2 Gesch.), Fahrzeughalle 20×12 (Tore 5×4), Werkstatt 12×8, Verwaltung, Munitions-/Lagerbunker (BunkerTop 12×10, Stahltür 2×2), Schießbahn (Kugelfang-Wall 4 hoch), Appellplatz. Rabenforst = Lichtung eben, Wald außen (S18). Variationen: kompakt im Waldkern / Schießbahn parallel zur Zufahrt / U-Form um Appellplatz.

## 3. Schilder
Emblem Eichenzweige/Rabe DE-01, Sperrgebiet-Tafeln DE-02 (aus `_schilder`), Kontrollpunkt-Schild, Wache-Tel., Schießbetrieb-Warnung DE-03.

## 4. Eigene Blöcke
Depot-Familie (DP-*), Bunkertür (KS-02), Schranke (KS-03), Stacheldraht (AS-06), Sandsack (AS-04), Kugelfang-Wall, Unterkunftsfassade Vollblock oliv, Fahnenmast, Appellplatz-Markierung.

## 5. Fehlliste
| Nr | Block | Prio |
|---|---|---|
| DE-01 | `ls_block_emblem_depot_eiche_rabe_2x2`, `_sperrgebiet_tafel_*`, `_schiessbetrieb_warn_*` | **A** |
| DE-02 | Wachhaus/Schranke/Bunker aus Blättern 08/54 wiederverwenden; `ls_block_kugelfang_wall_*`, `_schiessbahn_markierung_*`, `_zielscheibe_*` (3 Zustände) | A |
| DE-03 | `ls_block_unterkunft_wand_vollblock_oliv_*`, `_stube_bett_doppelstock_*` (Fab), `_spind_militaer_*`, `_appellplatz_decal_*` | A |
| DE-04 | Ruinen | B |

## 6. Maßprüfung Ausstattung
Ausstattung und Stellflächen nach `MASSPRUEFUNG.md` geprüft (Lord 15.12. 12:03). Pro Raum Maßmarker (Fahrzeug, Hebebühne, Regal, Bett, Bänke …) und Rangierfläche einplanen; Räume < 2,5 m Kantenlänge zusammenlegen. Offene Punkte hier als [Offen] eintragen.

## 7. Varianten und Verfall
Mind. 3 Layout-Varianten nach den Achsen in `VERFALLSSTUFEN.md` (hier konkrete Varianten eintragen, [Offen] solange nicht geplant). Je Layout Verfallsstufen **V0 intakt, V1 leicht, V2 mittel, V3 stark verfallen, V4 halb eingestürzt in Stufen 25/50/75 %** (+ zerstört/völlig zerstört nach Master) mit den Bruch-, Dach-, Decken-, Schutt- und Überwuchsblöcken aus `VERFALLSSTUFEN.md`; Besonderheiten dieses Gebäudes (z. B. Kran, Silo, Becken, Turm, Glasfront) in Abschnitt 5 als Block-Zeilen ergänzen. Fenster/Türen sind eigene Blöcke.
