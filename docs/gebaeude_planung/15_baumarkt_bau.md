
# Bau-Blatt 15 – Hammer & Nagel Baumarkt (Ausfahrt Kaltenbach-Süd)

Plan: `docs/poi_plaene/15_hammer_und_nagel_baumarkt.md` · `Warehouse` + `Shop` · einmalig · **Vollblock** · Regeln: Lampe je Raum, Schild, großzügig, Zustände. Master S19, S23, Hallen 4–6 licht.

## 1. Lore
**[Lore 2.1, bb_09]** Hammer & Nagel Baumarkt, Ausfahrt Kaltenbach-Süd: Baustoffe · Garten · Farben, Drive-in-Baustoffhalle, Mo–Sa 7–20 Uhr, „Größter Baumarkt der Rabenmark“.

## 2. Gebäude (Vollblock)
Verkaufshalle 30×18 (6 licht, Oberlichtband), Drive-in-Halle 24×12 durchfahrbar (5 licht, Tore 5×4 + Rolltor 7×4), Gartenbereich überdacht 14×10, Büro 10×8 zweigeschossig, Lager/Anlieferung 16×8. Stahlstützen/Binder als Vollblock-Set; Statik: Spannweite ≤12 m ohne Stütze.
| Raum | Inhalt | Lampen |
|---|---|---|
| Markt | Kassen (Windfang Doppeltür 2×2), Regalreihen 1×2×2, Farbmisch-Ecke, Werkzeugwand, Elektro-/Sanitärgang, Zuschnitt-Tresen | Hallenleuchtenreihen |
| Drive-in | Palettenreihen, Betonstahl-Gestell, Kranbahn, Waage | Hallenleuchten Stahl |
| Garten | Pflanzenreihen, Erdsäcke, Möbelausstellung | Pendel |
| Büro/Teeküche/WC | Schreibtische, Aktenschränke | je Raum 1+ |
Ausprägungen: Markt links + Drive-in rechts; L-Form mit Garten im Winkel; Hallenzeile (zwei parallele Bauten).
Außen: Parkplatz 3–4 Reihen (Geländetextur), Stapelplatz hinten, Pylon „Hammer & Nagel“, Zaun/Tor Lagerhof, Einkaufswagen-Boxen, Zufahrt B47.

## 3. Schilder und Billboards
bb_09 Tafel, Pylon BM-01 (Vollblock-Schriftblöcke, 8 m), Fassadenschrift „BAUMARKT“ (Buchstabenblöcke), Gangschilder (Abteilungsschilder hängend) BM-02, Öffnungszeiten, Drive-in-Wegweiser, Parkplatzschilder, Hausnummer.

## 4. Eigene Blöcke (Pflicht-Einsatz)
Rolltore ✓/Sektionaltor, Stahlstütze/-binder-Set, Oberlichtband, Rinnen/Fallrohre (Hallenmaß), Lüftungshauben ✓, Klima ✓, Solar Flachdach ✓, Blitzableiter, Anlieferrampe + Rampe-Stoßdämpfer, Kranbahn-Träger + Laufkatze, Ablaufrinne ✓, Poller, Einkaufswagen-Box, Regal-Familie Industrie.

## 5. Fehlliste
| Nr | Block | Prio |
|---|---|---|
| BM-01 | `ls_block_pylon_baumarkt_*` (Fuß, Schaft, Tafel 4×2, Buchstaben) | **A** |
| BM-02 | `ls_block_schild_abteilung_haengend_2x1` (Textur austauschbar), `_gangnummer_1x1` | A |
| BM-03 | `ls_block_halle_wand_vollblock_*` (Putz/Blech/Beton-Sockel), Ecke, Tor-Rahmen 5×4, 7×4, Oberlichtband, Attika | **A** |
| BM-04 | `ls_block_stahlstuetze_*`, `_stahlbinder_6m_*`, `_pfette_*` (3 Varianten, Rost/ lackiert) | **A** |
| BM-05 | `ls_block_sektionaltor_5x4`, `_rolltor_7x4` (Clips open/close) | A |
| BM-06 | `ls_block_regal_industrie_2x1x2` (Gestell, 3 Füllgrade: voll/halb/leer), `_palettenregal_*`, `_kantholz_stapel_*`, `_ziegel_palette_*`, `_zement_palette_*`, `_betonstahl_gestell_*` | **A** |
| BM-07 | `ls_block_farbmisch_station_1x1`, `_farbeimer_regal_*`, `_werkzeugwand_2x1`, `_zuschnitt_tresen_2x1` | B |
| BM-08 | `ls_block_kranbahn_traeger_*`, `_laufkatze_1x1`, `_kranhaken_1x1` | B |
| BM-09 | `ls_block_kasse_markt_gerade_1x1`, `_ende`, `_foerderband_1x1`, `_windfang_2x2` | A |
| BM-10 | `ls_block_garten_ueberdachung_blech_*`, `_pflanzenreihe_*`, `_erdsack_stapel_1x1`, `_gartenmoebel_ausstellung_*` | B |
| BM-11 | `ls_block_einkaufswagen_box_1x2`, `_einkaufswagen_1x1` (+umgekippt), `_poller_1x1`, `_rampe_anlieferung_*` | B |
| BM-12 | `ls_block_leuchte_hallenreihe_*` (Teil P3) | A |
| BM-13 | Ruinen: Dacheinbruch Halle, Stapel umgestürzt, Glasfront kaputt, Stahlgerippe | A |
Möbel (Büro): Fab, lokal.

## 6. Maßprüfung Ausstattung
Ausstattung und Stellflächen nach `MASSPRUEFUNG.md` geprüft (Lord 15.12. 12:03). Pro Raum Maßmarker (Fahrzeug, Hebebühne, Regal, Bett, Bänke …) und Rangierfläche einplanen; Räume < 2,5 m Kantenlänge zusammenlegen. Offene Punkte hier als [Offen] eintragen.

## 7. Varianten und Verfall
Mind. 3 Layout-Varianten nach den Achsen in `VERFALLSSTUFEN.md` (hier konkrete Varianten eintragen, [Offen] solange nicht geplant). Je Layout Verfallsstufen **V0 intakt, V1 leicht, V2 mittel, V3 stark verfallen, V4 halb eingestürzt in Stufen 25/50/75 %** (+ zerstört/völlig zerstört nach Master) mit den Bruch-, Dach-, Decken-, Schutt- und Überwuchsblöcken aus `VERFALLSSTUFEN.md`; Besonderheiten dieses Gebäudes (z. B. Kran, Silo, Becken, Turm, Glasfront) in Abschnitt 5 als Block-Zeilen ergänzen. Fenster/Türen sind eigene Blöcke.
