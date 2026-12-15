
# Bau-Blatt 29 – Baubedarf & Sanitär (Bergmann Bau & Werkzeug, Farben Kessler, Persis Jackson Bad & Co.)

Plan: `docs/poi_plaene/29_baubedarf_kleinbetriebe.md` · `Shop` (+`Warehouse`) · je einmalig · **Vollblock** · Regeln wie üblich, Zustände (§7). Teilt Baumarkt-Familie (15) und Fliesen-/Fitness-Sets (28).

## 1. Lore
**[Lore 2.1, 8.1]** Bergmann Bau & Werkzeug, Lindenau, bb_04, „Alles für Haus, Hof & Werkstatt“, Mo–Sa 8–20, Werkzeugverleih. Farben Kessler, Kaltenbach Bahnhofstraße, „Kessler macht's bunt“, Farbmischservice. Persis Jackson Bad & Co., Lindenau B47, 05341-5560, bb_50, „Traumbäder für die Rabenmark“, Logo Dreizack über Wellen im antiken Rund.

## 2. Aufbau
| Betrieb | Haus | Räume |
|---|---|---|
| Bergmann | Markthalle 24×16 + Verleih 8×6 + überdachtes Freilager, Lot 44×34 | Kasse, Gartenabteilung klein, Verleih-Theke; Ausprägungen: quer / längs + Verleih links / L-Halle |
| Kessler | Ladenhaus 9×8, Lager 4×4 | Farbregale 1×2 mit Eimern, Mischmaschine 1×1, Theke, Fächer im Schaufenster; Satteldach / Eck / Flachbau |
| Persis Jackson | Ausstellung 16×12 + Lager 8×8, Lot 30×22 | Musterbäder 4×4 (je Bad Wanne/Dusche/WC/Waschtisch/Spiegel), Beratung, Dreizack-Logo an Fassade |
Lampen: Hallenreihen, je Raum, Musterbäder Spiegelleuchte.

## 3. Schilder
bb_04, bb_50 Tafeln; Fassadenschrift „Bergmann“ BB-01; „Kessler macht's bunt“ + Farbkleckse-Schild BB-02; Dreizack-Logo BB-03; Öffnungszeiten, Verleih-Schild, Hausnummern.

## 4. Eigene Blöcke
Hallen-Set (BM-03..05), Schaufenster, Rolltor, Regalfamilie (BM-06), Rinnen, Lüftung, Sanitär-Familie (WC ✓, Waschtisch ✓, Wanne, Dusche, Armaturen), Farbeimer-Regale.

## 5. Fehlliste
| Nr | Block | Prio |
|---|---|---|
| BB-01 | `ls_block_schild_bergmann_3x1`, `_verleih_2x1`, `_kessler_3x1` (Austauschtextur) | A |
| BB-02 | `ls_block_farbeimer_regal_2x1` (3 Füllgrade, Farbkleckse), `_farbmisch_maschine_1x1`, `_farbfaecher_schaufenster_2x1`, `_pinsel_walzen_regal_1x1` | A |
| BB-03 | `ls_block_logo_dreizack_welle_2x2`, `_schild_bad_3x1` | A |
| BB-04 | Sanitär-Set: `_badewanne_*` (3 Stile), `_dusche_kabine_*`, `_waschtisch_*` (3), `_toilette_*` (✓ + 2), `_armatur_wand_1x1`, `_badspiegel_*`, `_ausstellungs_bad_wand_*` | **A** |
| BB-05 | `ls_block_werkzeug_verleih_theke_*`, `_verleih_regal_1x2`, `_geraeteparkplatz_*` (Rüttler, Mischer: Deko) | B |
| BB-06 | `ls_block_freilager_ueberdachung_*`, `_zementmischer_1x1`, `_schubkarre_1x1`, `_leiterwand_1x2` | B |
| BB-07 | Ruine je Betrieb | A |
Möbel: Fab, lokal.

## 6. Maßprüfung Ausstattung
Ausstattung und Stellflächen nach `MASSPRUEFUNG.md` geprüft (Lord 15.12. 12:03). Pro Raum Maßmarker (Fahrzeug, Hebebühne, Regal, Bett, Bänke …) und Rangierfläche einplanen; Räume < 2,5 m Kantenlänge zusammenlegen. Offene Punkte hier als [Offen] eintragen.

## 7. Varianten und Verfall
Mind. 3 Layout-Varianten nach den Achsen in `VERFALLSSTUFEN.md` (hier konkrete Varianten eintragen, [Offen] solange nicht geplant). Je Layout Verfallsstufen **V0 intakt, V1 leicht, V2 mittel, V3 stark verfallen, V4 halb eingestürzt in Stufen 25/50/75 %** (+ zerstört/völlig zerstört nach Master) mit den Bruch-, Dach-, Decken-, Schutt- und Überwuchsblöcken aus `VERFALLSSTUFEN.md`; Besonderheiten dieses Gebäudes (z. B. Kran, Silo, Becken, Turm, Glasfront) in Abschnitt 5 als Block-Zeilen ergänzen. Fenster/Türen sind eigene Blöcke.
