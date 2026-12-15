
# Bau-Blatt 54 – Kreis-Krisenstab: Notfall-Sammelpunkt B47 und Zivilschutz-Bunker

Plan: `docs/poi_plaene/54_krisenstab_sammelpunkte_bunker.md` · Sammelpunkt **wiederholbar (5)**, Bunker **wiederholbar (4)** · `BunkerTop` · Innen nach Master 01c (POI-Designer) · Regeln: Vollblock (Lord 15.12.), Lampe je Raum, Schild nach Lore, eigene Blöcke vor Fab (Möbel: Fab, lokal), Zustände/Varianten nach FEHLLISTE_MASTER §7, nichts erfinden.

## 1. Lore
**[Lore bb_59, bb_32, bb_78]** Kreis-Krisenstab: Zivilschutz, Bunker, Sammelpunkte an der B47 („im Ernstfall dort melden!“); Standortdepot Rabenforst passt zu Stahl-Bunkertüren und Kontrollpunkten.

## 2. Aufbau
**Sammelpunkt:** Unterstand/Halle 14×8, Meldetisch, Feldbetten (Reihe 1,00), Absperrband, Zelte, Sanitätsecke; Variationen: Lagerhalle / Zeltlager Parkplatz+Meldecontainer / Raststätte-Nebenhalle / Dorfgemeinschaftshaus / Sportplatz-Umkleide. **Bunker:** oberirdischer Eingang 8–16×8–14, Stahltür 2×2, Lüftungshaube, Treppe nach unten; Betonkubus / Hangbunker / unter Schuppen / unter Hofgebäude. Lampen je Raum (Notlicht rot).

## 3. Schilder
Schild „im Ernstfall dort melden!“ KS-01, „Zivilschutz“-Schilder KS-02, Sammelpunkt-Tafel, Meldetisch-Aushang, Pfeile.

## 4. Eigene Blöcke
Stahltür 2×2 (Clip), Betonwand-Vollblock, Lüftungshaube, Notlicht (Leuchtenfamilie), Zelt-Set (BF-08), Meldecontainer (AS-02), Kontrollpunkt-Schranke.

## 5. Fehlliste
| Nr | Block | Prio |
|---|---|---|
| KS-01 | `ls_block_schild_sammelpunkt_*` (Lore-Wortlaut), `_schild_zivilschutz_*`, `_bunker_hinweis_*` | **A** |
| KS-02 | `ls_block_bunkertuer_stahl_2x2` (Clip, 3 Zustände), `_bunker_beton_*` (Wand, Ecke, Treppe, Kubus), `_lueftungshaube_beton_*`, `_notlicht_*` | **A** |
| KS-03 | `ls_block_kontrollpunkt_schranke_*`, `_wachhaeuschen_*`, `_sperrgitter_*` | A |
| KS-04 | Zelte/Feldbetten (BF-08), `_meldetisch_*` | B |
| KS-05 | Ruinen | B |

## 6. Maßprüfung Ausstattung
Ausstattung und Stellflächen nach `MASSPRUEFUNG.md` geprüft (Lord 15.12. 12:03). Pro Raum Maßmarker (Fahrzeug, Hebebühne, Regal, Bett, Bänke …) und Rangierfläche einplanen; Räume < 2,5 m Kantenlänge zusammenlegen. Offene Punkte hier als [Offen] eintragen.

## 7. Varianten und Verfall
Mind. 3 Layout-Varianten nach den Achsen in `VERFALLSSTUFEN.md` (hier konkrete Varianten eintragen, [Offen] solange nicht geplant). Je Layout Verfallsstufen **V0 intakt, V1 leicht, V2 mittel, V3 stark verfallen, V4 halb eingestürzt in Stufen 25/50/75 %** (+ zerstört/völlig zerstört nach Master) mit den Bruch-, Dach-, Decken-, Schutt- und Überwuchsblöcken aus `VERFALLSSTUFEN.md`; Besonderheiten dieses Gebäudes (z. B. Kran, Silo, Becken, Turm, Glasfront) in Abschnitt 5 als Block-Zeilen ergänzen. Fenster/Türen sind eigene Blöcke.
