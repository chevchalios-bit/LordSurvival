
# Bau-Blatt 18 – Bahnhof Kaltenbach (RB 47 eingestellt, Notfall-Sammelstelle)

Plan: `docs/poi_plaene/18_bahnhof_kaltenbach.md` (+ 56 Rabenmark-Bahn, 55 Busbahnhof) · neue Art `Station` **[Offen: POI-Designer]** · einmalig · **Vollblock** · Regeln wie üblich, Zustände (FEHLLISTE_MASTER §7). Zielbild Z24 (Bahnhof Ortsrand an Strecke).

## 1. Lore
**[Lore bb_32, bb_60]** Bahnhof Kaltenbach, Bahnhofstraße; Regionalbahn RB 47 (eingestellt); Notfall-Sammelstelle (vom Sportplatz Lindenau hierher verlegt); Rabenmark-Bahn RMB „Im Stundentakt durchs Tal“, Anthrazit/Weinrot/Creme, Auskunft 05341/4747. **Nicht belegt:** Gleisaufbau, Lokschuppen, Fahrzeuge → als [Plan] markieren.

## 2. Gebäude (Vollblock)
Empfangsgebäude 16×9 (Ziegel/Putz, EG 4 licht, OG Dienstwohnung, Satteldach mit Gauben, Schornstein mit Feuerzelle), Bahnsteigdach 30×5 (Stahlstützen, Blech), Bahnsteige 40×4, Güterschuppen 12×6 (Tor 3×3), Steg/Unterführung 6×3 [Plan], Fahrradunterstand 8×3. Ausprägungen: Streckenseite links; spiegelverkehrt; Haltepunkt ohne Empfangsgebäude.
| Raum | Inhalt | Lampe |
|---|---|---|
| Schalterhalle | Schaltertheke 1,00, Fahrkartenautomat 1×2, Fahrplanwand, Uhr | 3 |
| Wartesaal | Bänke 2×1, Wartebänke-Raster | 2 |
| Gepäckraum | Regale, Gepäckwagen | 1 |
| Dienstraum, WC, Kiosk | | 1 je |
| OG Dienstwohnung | Flur, Schlafzimmer, Küche, Bad, Wohnzimmer | je Raum 1 |
| Güterschuppen | Rampe, Kisten | 1 |
Sammelstelle-Zustand: Zelte/Pavillons, Feldbetten, Wasserkanister, Gepäckberge, Absperrband, Plakate, Graffiti „KEINE HILFE KOMMT“ [Lore 2.9].
Gleise: **[Offen]** Geländetextur/Decal oder Blöcke; Planer-Vorschlag: Gleisbett als Blockfamilie (Schotter, Schwelle, Schiene, Weiche) für Lords Entscheid, da Zielbild Z24.

## 3. Schilder und Billboards
bb_32 + bb_60 Tafeln, Bahnhofsschild „KALTENBACH“ (Emaille) BF-01, Gleisnummern, Bahnsteigschild, Uhr, Wegweiser „Notfall-Sammelstelle Bahnhof Kaltenbach →“ (Lore), Fahrplankasten, Hausnummer.

## 4. Eigene Blöcke (Pflicht-Einsatz)
Rinnen/Fallrohre, Bahnsteigdach-Set, Bahnhofsuhr, Laternenfamilie (Bahnsteig, Vorplatz), Sitzbänke Bahnsteig, Fahrradständer, Poller, Schranke, Absperrband, Zelt-Blöcke, Haltestellenschild.

## 5. Fehlliste
| Nr | Block | Prio |
|---|---|---|
| BF-01 | `ls_block_schild_bahnhof_emaille_2x1` (Textur Ort), `_gleisnummer_1x1`, `_bahnsteig_hinweis_1x1`, `_wegweiser_sammelstelle_1x1`, `_fahrplankasten_1x1` | **A** |
| BF-02 | `ls_block_bahnhofsuhr_pendel_1x1`, `_wand_1x1` | A |
| BF-03 | `ls_block_bahnsteigdach_stuetze_*`, `_dach_blech_*`, `_dachrinne_*` (je 3 Varianten) | **A** |
| BF-04 | `ls_block_bahnsteig_kante_*`, `_belag_*`, `_blindenleitstreifen_*`, `_treppe_*` | A |
| BF-05 | Gleis-Familie `ls_block_gleis_schotter_*`, `_schiene_gerade_*`, `_schwelle_*`, `_weiche_*`, `_prellbock_1x1`, `_signal_*`, `_schranke_*` (nach Lords Entscheid) | B |
| BF-06 | `ls_block_empfangsgebaeude_wand_vollblock_*` (Ziegel/Putz), Sockel, Gesims, Rundbogenfenster 2×3, Gaube, Schornstein | **A** |
| BF-07 | `ls_block_schalter_theke_*`, `_fahrkartenautomat_1x2`, `_gepaeckwagen_1x2`, `_wartebank_2x1` | A |
| BF-08 | `ls_block_zelt_sammelstelle_*`, `_pavillon_*`, `_absperrband_*`, `_feldbett_1x2`, `_kanister_*`, `_gepaeckberg_*` | B |
| BF-09 | `ls_block_fahrradstaender_*`, `_unterstand_*`, `_haltestellenschild_*` | B |
| BF-10 | `ls_block_decal_graffiti_bahnhof_*` | B |
| BF-11 | Ruine: Bahnsteigdach teils eingestürzt, Wandlöcher, Zelte zerrissen | A |
**Offen für POI-Designer:** BuildingKind `Station`. Möbel: Fab, lokal.

## 6. Maßprüfung Ausstattung
Ausstattung und Stellflächen nach `MASSPRUEFUNG.md` geprüft (Lord 15.12. 12:03). Pro Raum Maßmarker (Fahrzeug, Hebebühne, Regal, Bett, Bänke …) und Rangierfläche einplanen; Räume < 2,5 m Kantenlänge zusammenlegen. Offene Punkte hier als [Offen] eintragen.

## 7. Varianten und Verfall
Mind. 3 Layout-Varianten nach den Achsen in `VERFALLSSTUFEN.md` (hier konkrete Varianten eintragen, [Offen] solange nicht geplant). Je Layout Verfallsstufen **V0 intakt, V1 leicht, V2 mittel, V3 stark verfallen, V4 halb eingestürzt in Stufen 25/50/75 %** (+ zerstört/völlig zerstört nach Master) mit den Bruch-, Dach-, Decken-, Schutt- und Überwuchsblöcken aus `VERFALLSSTUFEN.md`; Besonderheiten dieses Gebäudes (z. B. Kran, Silo, Becken, Turm, Glasfront) in Abschnitt 5 als Block-Zeilen ergänzen. Fenster/Türen sind eigene Blöcke.
