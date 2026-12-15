
# Bau-Blatt 17 – Schröder Baustoffe & Stahlhandel (Aschendorf, Industriestraße 12)

Plan: `docs/poi_plaene/17_schroeder_baustoffe_aschendorf.md` · `Warehouse` + Büro · einmalig · **Vollblock** · Regeln wie üblich, Zustände (FEHLLISTE_MASTER §7).

## 1. Lore
**[Lore 2.1, bb_10]** Schröder Baustoffe & Stahlhandel, Industriestraße 12, Aschendorf, 05341-6060: Zement, Ziegel, Holz, Betonstahl, Lieferung mit Kran-Lkw, seit 1951. **[Offen]** „Autohaus Rabenmark, Industriestraße 12, Kaltenbach“ (bb_85) teilt Straße/Nummer in anderem Ort; nicht verwechseln.

## 2. Gebäude (Vollblock)
Lagerhalle 28×14 (5 licht, Stahlbinder), offene Stahlhalle 24×10 (Stützen, Pultdach Blech), Büro/Verkauf 10×8 zweigeschossig, Stapelplatz 30×16, Kranbahn 24 m (6 hoch). Tore 5×4 (2), Rolltor 5×3. Ausprägungen: Halle quer + Büro an Ecke; Halle längs + Stahlhalle Anbau; Hof U-förmig.
| Raum | Inhalt | Lampe |
|---|---|---|
| Halle | Kantholz-Stapel, Zementpaletten, Ziegelpaletten, Waage, Hubwagen | Hallenleuchten |
| Stahlhalle | Betonstahl-Gestelle | Hallenleuchten |
| Büro EG | Verkaufstheke 1,00, Musterwand, Schreibtische, WC, Kaffee | 3 |
| Büro OG | Verwaltung, Besprechung | 2 |
Außen: Schiebetor, Zaun, Fahrzeugwaage, Wellblechschuppen, Schotter/Asphalt, Kran-Lkw nur mit Modell.

## 3. Schilder und Billboards
bb_10 Tafel „Seit 1951 in der Rabenmark“, Einfahrt-Schild SB-01, Firmenschild Büro, Torschilder „Einfahrt freihalten“, Gefahrenschilder (Kran), Hausnummer „12“.

## 4. Eigene Blöcke (Pflicht-Einsatz)
Stahlstützen/Binder, Kranbahn + Laufkatze + Haken, Fahrzeugwaage (Plattform + Anzeige), Schiebetor, Hallentore (Clips), Rinnen/Fallrohre Hallenmaß, Blitzableiter, Außenleuchten/Flutlicht, Lüftungshauben, Wellblechprofile.

## 5. Fehlliste (teilt viel mit Baumarkt BM-03..08, Block-Bauer baut einmal)
| Nr | Block | Prio |
|---|---|---|
| SB-01 | `ls_block_schild_einfahrt_firma_2x1`, `_gefahr_kran_1x1`, `_tor_einfahrt_freihalten_1x1` | A |
| SB-02 | Stapel-Familie: `_kantholz_stapel_*`, `_brettstapel_*`, `_ziegel_palette_*`, `_zementsack_palette_*`, `_betonstahl_buendel_*`, `_stahltraeger_stapel_*`, `_rohre_stapel_*` je 3 Füllgrade und umgestürzt | **A** |
| SB-03 | `ls_block_fahrzeugwaage_plattform_*`, `_waage_anzeige_haeuschen_1x1` | B |
| SB-04 | `ls_block_schiebetor_6x2_5` (Clip), `_zaun_stahl_hoch_*` | A |
| SB-05 | `ls_block_kranbahn_*` (= BM-08) + Portalkran-Stütze `_portalkran_*` | A |
| SB-06 | `ls_block_halle_wand_vollblock_*`, Binder/Pfette (= BM-03/04) | A |
| SB-07 | `ls_block_hubwagen_1x1`, `_stapler_deko_2x1` (Modell via Asset-Verteiler), `_rollwagen_1x1` | B |
| SB-08 | `ls_block_musterwand_baustoffe_2x2` (Ziegel/Platten), `_verkaufstheke_*` | B |
| SB-09 | Ruine: Dach eingebrochen, Stapel umgestürzt, Kranträger verbogen, Stahlgerippe | A |
Möbel: Fab, lokal.

## 6. Maßprüfung Ausstattung
Ausstattung und Stellflächen nach `MASSPRUEFUNG.md` geprüft (Lord 15.12. 12:03). Pro Raum Maßmarker (Fahrzeug, Hebebühne, Regal, Bett, Bänke …) und Rangierfläche einplanen; Räume < 2,5 m Kantenlänge zusammenlegen. Offene Punkte hier als [Offen] eintragen.

## 7. Varianten und Verfall
Mind. 3 Layout-Varianten nach den Achsen in `VERFALLSSTUFEN.md` (hier konkrete Varianten eintragen, [Offen] solange nicht geplant). Je Layout Verfallsstufen **V0 intakt, V1 leicht, V2 mittel, V3 stark verfallen, V4 halb eingestürzt in Stufen 25/50/75 %** (+ zerstört/völlig zerstört nach Master) mit den Bruch-, Dach-, Decken-, Schutt- und Überwuchsblöcken aus `VERFALLSSTUFEN.md`; Besonderheiten dieses Gebäudes (z. B. Kran, Silo, Becken, Turm, Glasfront) in Abschnitt 5 als Block-Zeilen ergänzen. Fenster/Türen sind eigene Blöcke.
