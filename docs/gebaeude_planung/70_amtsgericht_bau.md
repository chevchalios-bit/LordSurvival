
# Bau-Blatt 70 – Amtsgericht Kaltenbach (klassizistisch)

Plan: `docs/poi_plaene/70_amtsgericht_kaltenbach.md` · `CityBlock` [Offen: Kind Amt] · einmalig · **Vollblock** · teilt Säulenportal-Familie mit 27 · Regeln: Vollblock (Lord 15.12.), Lampe je Raum, Schild nach Lore, eigene Blöcke vor Fab (Möbel: Fab, lokal), Zustände/Varianten nach FEHLLISTE_MASTER §7, nichts erfinden.

## 1. Lore
**[Lore bb_73]** Klassizistisches Gerichtsgebäude, Rechtsantragstelle, 05341/7100, Tafel „Justiz & Sicherheit“ geteilt mit JVA (69). Lage [Offen], Vorschlag nahe Landratsamt (27) und Polizei (50), S15-Abstand zur Kanzlei Richter (26).

## 2. Aufbau
Gebäude 28×16, 3 Gesch., Mittelrisalit mit Säulenportal (4 Säulen, Abstand 3), Freitreppe, Dreiecksgiebel, Walmdach; Foyer 10×8 mit Wachtisch, Rechtsantragstelle (Schalter Reihe 1,00), Geschäftsstellen, Sitzungssaal 12×10 mit Richterbank/Zuschauerreihen/Zeugenstand, Putz/Sandstein-Optik, Wappenfeld (kein echtes Wappen). Variationen: Portikus mittig + Seitenflügel / Eckpalais mit Turmerker / Langbau mit Treppenhausturm. Lampen je Raum, Foyer Kronleuchter.

## 3. Schilder
Schild „Amtsgericht Kaltenbach“ AG-01, Tafel „Justiz & Sicherheit“ (geteilt mit 69) AG-02, Wappenfeld AG-03, Sitzungs-/Raumschilder, Hausnummer.

## 4. Eigene Blöcke
Säulenportal-Set (LA-03), Sandstein-Vollblock, Freitreppe, Dreiecksgiebel, Gerichtssaal-Set, Waage-Relief, Rinnen.

## 5. Fehlliste
| Nr | Block | Prio |
|---|---|---|
| AG-01 | `ls_block_schild_amtsgericht_*`, `_tafel_justiz_sicherheit_2x1`, `_wappenfeld_2x2`, `_raumschild_*` | **A** |
| AG-02 | Säulenportal/Freitreppe aus Blatt 27 (LA-03) wiederverwenden; `ls_block_sandstein_vollblock_*` (Gesims, Sockel, Rundbogen, Rustika) | A |
| AG-03 | `ls_block_richterbank_3x1`, `_zeugenstand_*`, `_zuschauerbank_reihe_*`, `_anklagebank_*`, `_gerichts_wappen_wand_*` | A |
| AG-04 | `ls_block_waage_justitia_relief_2x2`, `_aktenwagen_*`, `_akten_regal_hoch_*` | B |
| AG-05 | Ruinen | B |

## 6. Maßprüfung Ausstattung
Ausstattung und Stellflächen nach `MASSPRUEFUNG.md` geprüft (Lord 15.12. 12:03). Pro Raum Maßmarker (Fahrzeug, Hebebühne, Regal, Bett, Bänke …) und Rangierfläche einplanen; Räume < 2,5 m Kantenlänge zusammenlegen. Offene Punkte hier als [Offen] eintragen.

## 7. Varianten und Verfall
Mind. 3 Layout-Varianten nach den Achsen in `VERFALLSSTUFEN.md` (hier konkrete Varianten eintragen, [Offen] solange nicht geplant). Je Layout Verfallsstufen **V0 intakt, V1 leicht, V2 mittel, V3 stark verfallen, V4 halb eingestürzt in Stufen 25/50/75 %** (+ zerstört/völlig zerstört nach Master) mit den Bruch-, Dach-, Decken-, Schutt- und Überwuchsblöcken aus `VERFALLSSTUFEN.md`; Besonderheiten dieses Gebäudes (z. B. Kran, Silo, Becken, Turm, Glasfront) in Abschnitt 5 als Block-Zeilen ergänzen. Fenster/Türen sind eigene Blöcke.
