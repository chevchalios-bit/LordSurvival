
# Bau-Blatt 19 – Rabenmark Center (Einkaufszentrum, Abfahrt Lindenau, B47)

Plan: `docs/poi_plaene/19_rabenmark_center.md` · `CityBlock` (Lot 70×50, Art mit Welt-Designer [Offen]) · einmalig · **Vollblock** · Regeln: Lampe je Raum, Schild, großzügig, Zustände (FEHLLISTE_MASTER §7). Liste P Leistung: viele Möbel/LOD; Läden als Modul-Zellen wiederverwenden.

## 1. Lore
**[Lore 8, bb_44]** Einkaufszentrum aus den 90ern, über 30 Geschäfte, 800 Parkplätze; Graffiti „NICHT BEI NACHT!“ + Pfeil zum Wald; Gerüst beschädigt; Wegweiser „Abfahrt Lindenau (Gewerbegebiet, Rabenmark Center)“. **Geschäftsnamen nicht festgelegt, nicht erfinden** (Raumtypen und Typschilder „Bekleidung“, „Schuhe“, „Optiker“ …).

## 2. Aufbau (Vollblock)
Hauptgalerie 48×16, 2 Geschosse à 5 licht, Galerie mit Brüstung 0,95, Oberlichtband; 2 Ankerflügel 18×22 (Markt/Elektro als Raumtypen); Eingangshalle 12×10 mit Doppeltüren 2×2; Mall 3–4 breit; 30+ Ladenzellen 6×8 (Rollgitter 3×3 + Schaufensterband); Rolltreppen als U-Lauf 2+2; WC-Anlage, Info-Insel, Brunnen/Bepflanzung; Flachdach/Attika, Anlieferhof hinten, Parkdeck-Rampe optional. Ausprägungen: Galerie längs; U-Bau mit Innenhof; Winkelbau mit Kopfbau.
| Raum | Lampe |
|---|---|
| Mall | Deckenleuchten-Raster, Oberlicht, Pendel an Brunnen |
| Ladenzelle (30) | 1–2 je Zelle (Typen: Mode, Schuhe, Drogerie, Optiker, Imbiss, Handy, Spielwaren, Bücher, Friseur, Reisebüro …) |
| Ankerflügel | Hallenleuchten |
| WC, Technik, Anlieferung | 1 je Raum |
Außen: 800 Plätze (Geländetextur), Pylon, Lichtmasten, Einkaufswagen-Boxen, Anlieferrampen.

## 3. Schilder und Billboards
bb_44 Tafel (Gerüst beschädigt), Pylon RC-01 „Rabenmark Center“, Graffiti-Block „NICHT BEI NACHT!“ + Pfeil (Lore-Wortlaut) RC-02, Wegweiser Abfahrt Lindenau, Mall-Verzeichnis-Tafel, hängende Typschilder je Laden (Textur austauschbar), Notausgang/Treppen, Parkplatzbereiche.

## 4. Eigene Blöcke (Pflicht-Einsatz)
Rollgitter 3×3 (Clips), Schaufensterband, Brüstung/Geländer Galerie, Rolltreppen-Set, Oberlichtband, Rinnen (Flachdach-Speier), Klima-/Lüftungsgruppen, Blitzableiter, Brunnen, Pflanzkübel, Bänke, Müllsäulen, Info-Insel, Laternenfamilie, Poller, Parkscheinautomat.

## 5. Fehlliste
| Nr | Block | Prio |
|---|---|---|
| RC-01 | `ls_block_pylon_center_*` + Schild-Buchstaben (= BM-01 teilen) | **A** |
| RC-02 | `ls_block_graffiti_nicht_bei_nacht_3x1`, `_pfeil_wald_2x1` (Decal/Block, 3 Zustände) | **A** |
| RC-03 | `ls_block_rollgitter_3x3` (Clips open/close, Zustände offen/halb/verbogen/aufgebrochen), `_rollgitter_kasten_3x1` | **A** |
| RC-04 | `ls_block_mall_wand_vollblock_*` (Putz hell, Fliesenband, Sockel, Ladenpfeiler), Boden `_mall_fliese_*` (3 Muster), Deckenelemente (Paneele, Oberlicht, Rasterdecke) | **A** |
| RC-05 | `ls_block_rolltreppe_u_2x*` (Lauf, Balustrade, Zustände: still/blockiert/eingestürzt), `_treppe_mall_*`, `_aufzug_glas_2x2` | A |
| RC-06 | `ls_block_galerie_bruestung_glas_*`, `_gelaender_edelstahl_*` (Brüstung 0,95) | A |
| RC-07 | `ls_block_schaufensterband_*` (je Ladenzelle 3 Varianten), `_schild_typ_haengend_2x1` | A |
| RC-08 | `ls_block_brunnen_mall_3x3`, `_pflanzkuebel_*`, `_bank_mall_2x1`, `_info_insel_2x2`, `_muellsaeule_1x1` | B |
| RC-09 | `ls_block_verzeichnis_tafel_2x2`, `_notausgang_schild_1x1` | B |
| RC-10 | Laden-Deko-Sets je Typ ≥10 (Kleiderständer, Schuhregal, Drogerieregal, Optikervitrine, Imbisstheke, Handyvitrine, Spielzeugregal, Bücherregal, Friseurstühle, Reisebüro-Tresen) in 3 Füllgraden | B |
| RC-11 | Parkplatz: `_einkaufswagen_box_*`, `_laterne_mast_8m_*`, `_parkscheinautomat_*`, `_poller_*`, Decal Parkmarkierung/Öl/Risse | B |
| RC-12 | Ruine: Oberlicht eingestürzt, Galerie durchbrochen, Rollgitter verbogen, Skelett | A |
Möbel (Büro/Imbiss): Fab, lokal.

## 6. Maßprüfung Ausstattung
Ausstattung und Stellflächen nach `MASSPRUEFUNG.md` geprüft (Lord 15.12. 12:03). Pro Raum Maßmarker (Fahrzeug, Hebebühne, Regal, Bett, Bänke …) und Rangierfläche einplanen; Räume < 2,5 m Kantenlänge zusammenlegen. Offene Punkte hier als [Offen] eintragen.

## 7. Varianten und Verfall
Mind. 3 Layout-Varianten nach den Achsen in `VERFALLSSTUFEN.md` (hier konkrete Varianten eintragen, [Offen] solange nicht geplant). Je Layout Verfallsstufen **V0 intakt, V1 leicht, V2 mittel, V3 stark verfallen, V4 halb eingestürzt in Stufen 25/50/75 %** (+ zerstört/völlig zerstört nach Master) mit den Bruch-, Dach-, Decken-, Schutt- und Überwuchsblöcken aus `VERFALLSSTUFEN.md`; Besonderheiten dieses Gebäudes (z. B. Kran, Silo, Becken, Turm, Glasfront) in Abschnitt 5 als Block-Zeilen ergänzen. Fenster/Türen sind eigene Blöcke.
