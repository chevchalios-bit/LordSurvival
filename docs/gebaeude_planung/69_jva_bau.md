
# Bau-Blatt 69 – JVA Rabenmark-Nord

Plan: `docs/poi_plaene/69_jva_rabenmark_nord.md` · `Prison` · einmalig · **Vollblock** · Hochrisiko-POI · Abstand zu 61 (S15) · Regeln: Vollblock (Lord 15.12.), Lampe je Raum, Schild nach Lore, eigene Blöcke vor Fab (Möbel: Fab, lokal), Zustände/Varianten nach FEHLLISTE_MASTER §7, nichts erfinden.

## 1. Lore
**[Lore bb_73]** Justizvollzug, Besuchszeiten nur mit Anmeldung, 05341/7300, Bordeaux/Grau, Emblem Waage der Justitia vor Gittertor mit Rabe; Tafel „Justiz & Sicherheit“ geteilt mit Amtsgericht (70). [Offen] Lage zu Gewerbepark Nord; S18 gilt (Mauer/Böschung nach Lord).

## 2. Aufbau
Mauer 5–6 hoch (Blockmauer mit Zinnenkante), 4 Eckwachtürme 4×4 (3 Gesch.), Pforte/Schleuse 14×8 mit Doppeltor 5×4 + Fahrzeugschleuse, Verwaltung 20×12, 2 Hafthäuser 36×14 (3 Gesch., Zellen 3×4 mit Pritsche, WC-Nische, Gittertür 1×2, Gänge mit Gittern, Aufsichtsstation), Freistunde-Hof 24×24, Werkstatt/Küche/Wäscherei 24×12, Krankenstation. Variationen: Rechteck + T-Häuser / parallele Häuser + Zentralbau / Hang mit Stützmauer. Lampen: Zellen, Gänge, Hof-Flutlicht, Wachtürme Suchscheinwerfer.

## 3. Schilder
Emblem Waage/Gittertor/Rabe JV-01, Schild „JVA Rabenmark-Nord“, Sperrzonen-Schilder JV-02, Besuchszeiten-Aushang, Zellenblock-Nummern.

## 4. Eigene Blöcke
Zellen-Set (PO-02), Gittertüren, Mauer-Vollblock mit Zinnen, Wachturm-Set, Stacheldraht/NATO-Draht, Doppeltor/Schleuse (Clips), Suchscheinwerfer, Flutlichtmast (VE-02), Fenstervergitterung.

## 5. Fehlliste
| Nr | Block | Prio |
|---|---|---|
| JV-01 | `ls_block_emblem_justitia_gittertor_rabe_2x2`, `_schild_jva_*`, `_sperrzone_schild_*`, `_besuchszeiten_*` | **A** |
| JV-02 | `ls_block_jva_mauer_*` (Gerade, Ecke, Tor, Zinnen; 4 Zustände, auch durchbrochen), `_wachturm_4x4_*` (Aufbau 3 Gesch.), `_suchscheinwerfer_*` | **A** |
| JV-03 | `ls_block_schleuse_doppeltor_5x4` (Clip), `_fahrzeugschleuse_*`, `_pforte_*`, `_natodraht_*` | A |
| JV-04 | `ls_block_hafthaus_wand_vollblock_*`, `_zellentuer_gitter_*` (PO-02), `_gang_gitter_*`, `_aufsicht_station_*`, `_zellenfenster_gitter_*` | **A** |
| JV-05 | `ls_block_freistunde_hof_*`, `_wäscherei_maschine_*`, `_kuechen_grossgeraet_*`, `_krankenstation_*` | B |
| JV-06 | Ruinen: Mauer durchbrochen, Turm eingestürzt | A |

## 6. Maßprüfung Ausstattung
Ausstattung und Stellflächen nach `MASSPRUEFUNG.md` geprüft (Lord 15.12. 12:03). Pro Raum Maßmarker (Fahrzeug, Hebebühne, Regal, Bett, Bänke …) und Rangierfläche einplanen; Räume < 2,5 m Kantenlänge zusammenlegen. Offene Punkte hier als [Offen] eintragen.

## 7. Varianten und Verfall
Mind. 3 Layout-Varianten nach den Achsen in `VERFALLSSTUFEN.md` (hier konkrete Varianten eintragen, [Offen] solange nicht geplant). Je Layout Verfallsstufen **V0 intakt, V1 leicht, V2 mittel, V3 stark verfallen, V4 halb eingestürzt in Stufen 25/50/75 %** (+ zerstört/völlig zerstört nach Master) mit den Bruch-, Dach-, Decken-, Schutt- und Überwuchsblöcken aus `VERFALLSSTUFEN.md`; Besonderheiten dieses Gebäudes (z. B. Kran, Silo, Becken, Turm, Glasfront) in Abschnitt 5 als Block-Zeilen ergänzen. Fenster/Türen sind eigene Blöcke.
