
# Bau-Blatt 45 – Aschendorfer Kalkwerk (Steinbruch)

Plan: `docs/poi_plaene/45_kalkwerk_aschendorf.md` · `Warehouse+Shed` [Offen: Art Steinbruch], Lot 90×60 · einmalig; nie neben Basaltwerk (65), S15. Bruchwand: Terrain nach Welt-Designer [Offen]. Regeln: Vollblock (Lord 15.12.), Lampe je Raum, Schild nach Lore, eigene Blöcke vor Fab (Möbel: Fab, lokal), Zustände/Varianten nach FEHLLISTE_MASTER §7, nichts erfinden.

## 1. Lore
**[Lore 1, 2.3]** Kalk und Schotter, Werksverkehr, Steinbruch von Aschendorf.

## 2. Aufbau
Brecheranlage 14×10 (Struktur: Trichter, Förderbänder, Brecher), Silo 6×6, Waage 6×3, Verwaltung 8×6, Werkstatt 10×8, Lkw-Rampe; Bruchwand in Stufen. Variationen: Werk unten; Werk oben; Silogruppe. Lampen je Raum, Flutlicht, Warnleuchten.

## 3. Schilder
Werksschild „Aschendorfer Kalkwerk“ KW-01, Warnschilder Sprengung/Steinschlag, Einfahrt-Waage, Werksverkehr.

## 4. Eigene Blöcke
Förderband-Set, Brecher, Trichter, Silo (KE-02), Fahrzeugwaage (SB-03), Schotterhaufen-Familie, Stahlgerüst/Treppen, Rinnen, Absperrzaun.

## 5. Fehlliste
| Nr | Block | Prio |
|---|---|---|
| KW-01 | `ls_block_schild_kalkwerk_*`, `_warn_sprengung_*`, `_warn_steinschlag_*` | A |
| KW-02 | `ls_block_foerderband_*` (gerade, Steigung, Kopf, Stütze; laufend aus/verrostet), `_brecher_*`, `_trichter_*`, `_sieb_*` | **A** |
| KW-03 | `ls_block_schotter_haufen_*` (3 Körnungen, Kalk weiß), `_kalkstein_block_*`, `_bruchwand_decal_*` | A |
| KW-04 | `ls_block_stahlgeruest_*`, `_treppe_stahl_aussen_*`, `_laufsteg_*` | B |
| KW-05 | Ruinen | A |

## 6. Maßprüfung Ausstattung
Ausstattung und Stellflächen nach `MASSPRUEFUNG.md` geprüft (Lord 15.12. 12:03). Pro Raum Maßmarker (Fahrzeug, Hebebühne, Regal, Bett, Bänke …) und Rangierfläche einplanen; Räume < 2,5 m Kantenlänge zusammenlegen. Offene Punkte hier als [Offen] eintragen.

## 7. Varianten und Verfall
Mind. 3 Layout-Varianten nach den Achsen in `VERFALLSSTUFEN.md` (hier konkrete Varianten eintragen, [Offen] solange nicht geplant). Je Layout Verfallsstufen **V0 intakt, V1 leicht, V2 mittel, V3 stark verfallen, V4 halb eingestürzt in Stufen 25/50/75 %** (+ zerstört/völlig zerstört nach Master) mit den Bruch-, Dach-, Decken-, Schutt- und Überwuchsblöcken aus `VERFALLSSTUFEN.md`; Besonderheiten dieses Gebäudes (z. B. Kran, Silo, Becken, Turm, Glasfront) in Abschnitt 5 als Block-Zeilen ergänzen. Fenster/Türen sind eigene Blöcke.
