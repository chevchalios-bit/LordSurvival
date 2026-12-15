
# Bau-Blatt 59 – Rabenpost – Postamt Kaltenbach und Briefkästen

Plan: `docs/poi_plaene/59_rabenpost_postamt_kaltenbach.md` · `Shop` [Offen: Kind Post] · Postamt einmalig, Briefkasten **wiederholbar (5)** als Deko-Block · Regeln: Vollblock (Lord 15.12.), Lampe je Raum, Schild nach Lore, eigene Blöcke vor Fab (Möbel: Fab, lokal), Zustände/Varianten nach FEHLLISTE_MASTER §7, nichts erfinden.

## 1. Lore
**[Lore bb_70]** Rabenpost: Postamt Kaltenbach, Bahnhofstraße 2, 05341/2020, Briefe · Pakete · Wertsendungen, 18 Briefkästen im Landkreis, Postgelb/Anthrazit, Emblem Rabe mit Posthorn.

## 2. Aufbau
Postamt 12×9: Schalterhalle (Theke Reihe 1,00), Paketraum, Sortierraum, Schließfachwand, Posthof mit Ladebuchten. Variationen: Amtsgebäude mit Vordach / Eckpostamt / Altbau Ziegel. Briefkästen: Standsäule, Wand, Doppelkasten mit Schild, am Holzpfosten, an Bushaltestelle (Postgelb). Lampen je Raum, Lampenschirm Halle.

## 3. Schilder
Emblem Rabe mit Posthorn PA-01, „Rabenpost“-Fassadenschrift, Leerungsschild am Briefkasten PA-02, Öffnungszeiten, Hausnummer „2“.

## 4. Eigene Blöcke
Schließfach-Wand (Reihe), Paketregal, Sortierregal, Briefkasten-Familie 5×, Laderampe, Rinnen, Vordach.

## 5. Fehlliste
| Nr | Block | Prio |
|---|---|---|
| PA-01 | `ls_block_emblem_rabenpost_posthorn_2x2`, `_schild_post_fassade_4x1`, `_leerungsschild_1x1` | **A** |
| PA-02 | `ls_block_briefkasten_post_standsaeule_1x1`, `_wand_1x1`, `_doppel_1x1`, `_holzpfosten_1x1`, `_haltestelle_1x1` (je 4 Zustände: heil/verbeult/verrostet/umgestürzt) | **A** |
| PA-03 | `ls_block_schliessfach_wand_*`, `_paketregal_*`, `_sortierregal_*`, `_paketwaage_*`, `_posthof_rampe_*` | A |
| PA-04 | Ruinen | B |

## 6. Maßprüfung Ausstattung
Ausstattung und Stellflächen nach `MASSPRUEFUNG.md` geprüft (Lord 15.12. 12:03). Pro Raum Maßmarker (Fahrzeug, Hebebühne, Regal, Bett, Bänke …) und Rangierfläche einplanen; Räume < 2,5 m Kantenlänge zusammenlegen. Offene Punkte hier als [Offen] eintragen.

## 7. Varianten und Verfall
Mind. 3 Layout-Varianten nach den Achsen in `VERFALLSSTUFEN.md` (hier konkrete Varianten eintragen, [Offen] solange nicht geplant). Je Layout Verfallsstufen **V0 intakt, V1 leicht, V2 mittel, V3 stark verfallen, V4 halb eingestürzt in Stufen 25/50/75 %** (+ zerstört/völlig zerstört nach Master) mit den Bruch-, Dach-, Decken-, Schutt- und Überwuchsblöcken aus `VERFALLSSTUFEN.md`; Besonderheiten dieses Gebäudes (z. B. Kran, Silo, Becken, Turm, Glasfront) in Abschnitt 5 als Block-Zeilen ergänzen. Fenster/Türen sind eigene Blöcke.
