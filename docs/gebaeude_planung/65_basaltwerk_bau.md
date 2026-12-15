
# Bau-Blatt 65 – Kaltenbacher Basalt- & Schotterwerk

Plan: `docs/poi_plaene/65_basalt_schotterwerk_kaltenbach.md` · `Warehouse`+`Shed` [Offen: Steinbruch] · einmalig · nie neben Kalkwerk (45), S15 · Terrain-Bruchwand mit Welt-Designer [Offen] · Regeln: Vollblock (Lord 15.12.), Lampe je Raum, Schild nach Lore, eigene Blöcke vor Fab (Möbel: Fab, lokal), Zustände/Varianten nach FEHLLISTE_MASTER §7, nichts erfinden.

## 1. Lore
**[Lore bb_66]** Steinbruchweg Kaltenbach, 05341/77410, Bruchstein, Gleisschotter (liefert an die RMB), Sand & Kies, Direktabholung & Kipper-Lieferung.

## 2. Aufbau
Bruchwand mit Stufen, Brecher-Anlage 14×10, Silos/Haufen (Schotter, Sand, Kies), Verladerampe für Kipper, Büro 8×6, Waage, Gleisanschluss zur RMB [Plan]. Variationen: Werk unten / Rand mit Rampen / Schotterhalden. Lampen: Büro, Flutlicht.

## 3. Schilder
Werksschild Basalt BW-01, Warnschilder (KW-01), Kipper-Einfahrt, Waage.

## 4. Eigene Blöcke
Förderband/Brecher (KW-02), Schotterhaufen (KW-03), Silo (KE-02), Waage (SB-03), Kipper-Rampe, Gleisanschluss (BF-05).

## 5. Fehlliste
| Nr | Block | Prio |
|---|---|---|
| BW-01 | `ls_block_schild_basaltwerk_*`, `_kipper_einfahrt_*` | A |
| BW-02 | `ls_block_basalt_haufen_*` (Basalt dunkel, Sand, Kies), `_basalt_saeulen_*`, `_kipper_verladerampe_*` | A |
| BW-03 | Rest aus Blatt 45 (KW-*) | A |

## 6. Maßprüfung Ausstattung
Ausstattung und Stellflächen nach `MASSPRUEFUNG.md` geprüft (Lord 15.12. 12:03). Pro Raum Maßmarker (Fahrzeug, Hebebühne, Regal, Bett, Bänke …) und Rangierfläche einplanen; Räume < 2,5 m Kantenlänge zusammenlegen. Offene Punkte hier als [Offen] eintragen.

## 7. Varianten und Verfall
Mind. 3 Layout-Varianten nach den Achsen in `VERFALLSSTUFEN.md` (hier konkrete Varianten eintragen, [Offen] solange nicht geplant). Je Layout Verfallsstufen **V0 intakt, V1 leicht, V2 mittel, V3 stark verfallen, V4 halb eingestürzt in Stufen 25/50/75 %** (+ zerstört/völlig zerstört nach Master) mit den Bruch-, Dach-, Decken-, Schutt- und Überwuchsblöcken aus `VERFALLSSTUFEN.md`; Besonderheiten dieses Gebäudes (z. B. Kran, Silo, Becken, Turm, Glasfront) in Abschnitt 5 als Block-Zeilen ergänzen. Fenster/Türen sind eigene Blöcke.
