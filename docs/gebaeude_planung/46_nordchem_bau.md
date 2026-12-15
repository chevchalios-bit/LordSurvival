
# Bau-Blatt 46 – NordChem Kaltenbach (Chemiewerk, abgesperrt)

Plan: `docs/poi_plaene/46_nordchem_kaltenbach.md` · `Warehouse+MilitaryBase` (abgesperrt) [Offen], Lot 90×60 · einmalig. Warn-/Sperr-Texte [Plan]. Regeln: Vollblock (Lord 15.12.), Lampe je Raum, Schild nach Lore, eigene Blöcke vor Fab (Möbel: Fab, lokal), Zustände/Varianten nach FEHLLISTE_MASTER §7, nichts erfinden.

## 1. Lore
**[Lore 2.3, 5.6]** Chemiewerk Kaltenbach, seit dem Ausbruch abgesperrt (Loot-Hotspot).

## 2. Aufbau
Werkzaun mit Toren, Schleuse/Absperrung, Verwaltungsbau 14×10, Produktionshalle 24×14, Tanklager (Behälter 4×4), Rohrbrücken, Warnschilder, Absperrband. Variationen: Tanklager hinten; U um Hof; Rohrbrückengruppe. Lampen: Flutlicht, Hallen, Warnleuchten (rot).

## 3. Schilder
„NordChem“ Werksschild NC-01, Gefahrstoff-Raute-Set NC-02 (Lore-neutral, nur Symbole), „Abgesperrt“-Schilder, Absperrband.

## 4. Eigene Blöcke
Rohrleitungs-Set (gerade, Bogen, Ventil, Flansch, Brücke), Tankbehälter (KE-04), Schleuse, Dekontaminations-Dusche, Gitterzaun hoch, Stacheldraht (AS-06), Hallen-Set (BM), Kühlturm optional.

## 5. Fehlliste
| Nr | Block | Prio |
|---|---|---|
| NC-01 | `ls_block_schild_nordchem_*`, `_gefahrstoff_set_*` (nur Raute/Symbole), `_absperrung_schild_*` | **A** |
| NC-02 | `ls_block_rohr_*` (gerade, Bogen, T, Ventil, Flansch, Rohrbruecke_*; 3 Zustände rostig/leckt/gebrochen), `_kessel_*`, `_reaktor_*` | **A** |
| NC-03 | `ls_block_tank_zylinder_4x4_*` (stehend, Kugel, liegend), `_auffangwanne_*`, `_fass_gefahr_*` | A |
| NC-04 | `ls_block_schleuse_*`, `_dekon_dusche_*`, `_schutzanzug_deko_*`, `_gitterzaun_hoch_*` | B |
| NC-05 | Ruinen / Leckage-Decals | A |

## 6. Maßprüfung Ausstattung
Ausstattung und Stellflächen nach `MASSPRUEFUNG.md` geprüft (Lord 15.12. 12:03). Pro Raum Maßmarker (Fahrzeug, Hebebühne, Regal, Bett, Bänke …) und Rangierfläche einplanen; Räume < 2,5 m Kantenlänge zusammenlegen. Offene Punkte hier als [Offen] eintragen.

## 7. Varianten und Verfall
Mind. 3 Layout-Varianten nach den Achsen in `VERFALLSSTUFEN.md` (hier konkrete Varianten eintragen, [Offen] solange nicht geplant). Je Layout Verfallsstufen **V0 intakt, V1 leicht, V2 mittel, V3 stark verfallen, V4 halb eingestürzt in Stufen 25/50/75 %** (+ zerstört/völlig zerstört nach Master) mit den Bruch-, Dach-, Decken-, Schutt- und Überwuchsblöcken aus `VERFALLSSTUFEN.md`; Besonderheiten dieses Gebäudes (z. B. Kran, Silo, Becken, Turm, Glasfront) in Abschnitt 5 als Block-Zeilen ergänzen. Fenster/Türen sind eigene Blöcke.
