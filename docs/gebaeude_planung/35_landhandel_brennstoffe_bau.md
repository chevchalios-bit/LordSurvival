
# Bau-Blatt 35 – Landhandel und Brennstoffe (Keller Landmaschinen, Agrarhandel Grünfeld, Raiffeisen-Markt, Fuchs Brennstoffe)

Plan: `docs/poi_plaene/35_landhandel_und_brennstoffe.md` (+ 77 Landhandel & Getreidesilo Krähenau) · Raiffeisen **wiederholbar (5)**, übrige einmalig. Regeln: alle Gebäude Vollblock (Lord 15.12.), Lampe je Raum, Schild nach Lore, eigene Blöcke vor Fab (Möbel: Fab, lokal), Zustände/Varianten nach FEHLLISTE_MASTER §7, nichts erfinden ([Lore]/[Plan]/[Offen]). **[Offen]** Raiffeisen-Markt Krähenau = Ladenteil des Landhandel-Silos (77), Vorschlag: ein Standort.

## 1. Lore
**[Lore 2.3, 2.5, 5.1, 8, bb_20, bb_38]** Keller Landmaschinen & Agrarhandel (Aschendorf K8, 05341-5180); Agrarhandel Grünfeld (Birkenheim); Raiffeisen-Markt Krähenau (Tierfutter, Garten, Gas); Fuchs Brennstoffe & Propan (Am Bahndamm 3, 05341-5050, Heizöl, Pellets, Gasflaschen).

## 2. Aufbau
| Betrieb | Haus | Inhalt |
|---|---|---|
| Keller | Verkaufshalle 20×12, Werkstatt 14×10 (Tor 5×4), Ersatzteillager 10×8, Freifläche Traktoren (Modelle nach Freigabe), Büro | Hallen U um Hof / Reihe an K8 / Winkel |
| Grünfeld | Lagerhalle 16×12, Verkauf 8×6, Düngersilo 4×4 | quer / mit Silo / Winkelhof |
| Raiffeisen | Halle 14×10 Futtersäcke, Gaskäfig außen, Gartenbedarf | 5 Variationen (quer, Gaskäfig, Giebelhaus, Winkel, Silo) |
| Fuchs | Büro-Lager 12×8, Pelletsilo 4×4, Tanklager 3×3 (Behälter), Gasflaschenkäfig, Tankwagenstellplatz | Hof / Winkel / Reihe am Gleis |
Lampen: Hallenleuchten, je Büro/Verkauf.

## 3. Schilder
bb_20, bb_38 Tafeln; Firmenschilder KE-01 (Keller), GF-01 (Grünfeld), RM-01 (Raiffeisen mit Ähre), FB-01 „Fuchs Brennstoffe & Propan“ (Fuchskopf); Gefahrstoff-Schilder (Propan, Heizöl) KE-02; Preisschilder Gas.

## 4. Eigene Blöcke
Hallen-Set (BM-03..05), Silo-Set, Gaskäfig (Gitter + Tor), Tankbehälter, Pelletsilo, Futtersack-Regal, Landtechnik-Werkstatt (Grube, Kran), Rinnen, Blitzableiter.

## 5. Fehlliste
| Nr | Block | Prio |
|---|---|---|
| KE-01 | `ls_block_schild_landhandel_*` (Keller/Grünfeld/Raiffeisen/Fuchs, Austauschtextur), `_gefahrstoff_propan_1x1`, `_heizoel_1x1` | **A** |
| KE-02 | `ls_block_silo_getreide_4x4_hoch` (Wand, Kopf, Auslauf, Leiter, 3 Zustände), `_duenger_silo_*`, `_pelletsilo_*`, `_futtermittel_silo_*` | **A** |
| KE-03 | `ls_block_gaskaefig_3x2` (Tor Clip), `_gasflaschen_stapel_*` (voll/leer), `_propan_tank_liegend_3x1` | **A** |
| KE-04 | `ls_block_tankbehaelter_3x3_*` (stehend/liegend), `_auffangwanne_*`, `_zapfstelle_heizoel_*`, `_tankwagen_stellplatz_decal` | A |
| KE-05 | `ls_block_futtersack_stapel_*`, `_saatgut_regal_2x1`, `_duenger_palette_*`, `_gartenbedarf_regal_*` | B |
| KE-06 | `ls_block_landtechnik_grube_2x4`, `_werkstattkran_*`, `_traktorreifen_stapel_*`, `_ersatzteil_regal_*` | B |
| KE-07 | Ruinen: Silo gekippt, Hallendach offen | A |

## 6. Maßprüfung Ausstattung
Ausstattung und Stellflächen nach `MASSPRUEFUNG.md` geprüft (Lord 15.12. 12:03). Pro Raum Maßmarker (Fahrzeug, Hebebühne, Regal, Bett, Bänke …) und Rangierfläche einplanen; Räume < 2,5 m Kantenlänge zusammenlegen. Offene Punkte hier als [Offen] eintragen.

## 7. Varianten und Verfall
Mind. 3 Layout-Varianten nach den Achsen in `VERFALLSSTUFEN.md` (hier konkrete Varianten eintragen, [Offen] solange nicht geplant). Je Layout Verfallsstufen **V0 intakt, V1 leicht, V2 mittel, V3 stark verfallen, V4 halb eingestürzt in Stufen 25/50/75 %** (+ zerstört/völlig zerstört nach Master) mit den Bruch-, Dach-, Decken-, Schutt- und Überwuchsblöcken aus `VERFALLSSTUFEN.md`; Besonderheiten dieses Gebäudes (z. B. Kran, Silo, Becken, Turm, Glasfront) in Abschnitt 5 als Block-Zeilen ergänzen. Fenster/Türen sind eigene Blöcke.
