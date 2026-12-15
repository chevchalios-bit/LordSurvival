
# Bau-Blatt 11 – Waffen & Jagd Falk, Büchsenmacher (Kaltenbach, Jägerstraße 8)

Plan: `docs/poi_plaene/11_waffen_jagd_falk.md` · `Shop` · einmalig · **Vollblock** (Lord 15.12. 09:30: immer Vollblock) · Regeln: Lampe je Raum, eigene Blöcke vor Fab (Möbel: Fab bevorzugt, lokal), Schild, großzügig, Zustands-Varianten (FEHLLISTE_MASTER §7). Master S19 (einmalig, 3 Ausprägungen), S23 a–d.

## 1. Lore
**[Lore 2.x, bb_30]** Waffen & Jagd Falk – Büchsenmacher, Jägerstraße 8, Kaltenbach, 05341-6620: Jagdwaffen, Zieloptik, Munition, Forst-/Outdoor-Ausrüstung, Werkstatt und Schießkino, Verkauf nur mit WBK. Zweitladen Wolfsberg (Krähenau) bleibt Backlog. **Keine Waffenmodelle** in der Plan-Datei; Vitrinen/Schränke nur als Hüllen.

## 2. Vollblock-Aufbau und Räume
Verkaufshaus 11×9 innen (Vollblock-Wandset Putz/Holzfassade, Satteldach Überstand, Gaube); Schießkino 5×12 fensterlos (Vertäfelung innen, Schallschutz-Paneele), Werkstatt 5×5, Hoflager 5×4. Abweichung von Lot 11×14: Anbauten verlängern Lot auf ~16×24 (Planer-Vorschlag, POI-Designer prüft).
| Raum | Maß | Inhalt | Lampe |
|---|---|---|---|
| Verkauf | 8×6 | Vitrinen-Reihe 1,00, Wandgestell Jagdwaffen-Hüllen, Optik-Vitrine, Munitionstresen, Outdoor-Regale, Kasse | 3 |
| Werkstatt | 5×5 | Werkbank 2×2 mit Schraubstock, Reinigungsplatz, Tresor, Teileregale | 2 |
| Schießkino | 5×12 | 3 Stände, Leinwand, Absperrung, Hülsenkorb | 3 Bahnleuchten |
| Büro (OG) | 4×4 | Schreibtisch 2×1, Aktenschrank 1×2, Wandsafe | 1 + Tischlampe |
| Lager (OG) | 4×4 | Regale, Kartons | 1 |
| WC | 2×2 | | 1 |
| Hoflager | 5×4 | Kisten, Holz | 1 |
Ausprägungen: Giebel zur Straße + Schießkino links (A); Walmdach + Schießkino rechts (B); Eckhaus Jägerstraße mit zwei Fronten (C).

## 3. Schilder und Billboards
bb_30 Tafel (Lore-Ort), Ausleger „Büchsenmacher“ (Hirschkopf/Fadenkreuz) WJ-01, Giebelornament Jagdmotiv (Vollblock-Relief) WJ-02, Aushang „Verkauf nur mit WBK“ WJ-03, Hausnummer „8“, Öffnungszeiten, Hinweis Hoftür.

## 4. Eigene Blöcke (Pflicht-Einsatz)
Schaufenster 2×2 ✓ + Gitter vor EG-Fenstern, Laden-Doppeltür ✓, Hoftür ✓, Rolltor Hof (klein), Rinnen/Fallrohre, Klima ✓, Sat ✓, Außenleuchten (P3), Briefkasten ✓, Gesims-Profil, Kamin (Rückseite, Feuerzelle 1×1, verdeckt nie Fenster).

## 5. Fehlliste (Block-Bauer) – alle Blöcke mit Zuständen heil/verwittert/beschädigt/zerstört, ≥3 Varianten bei häufigen
| Nr | Block | Prio |
|---|---|---|
| WJ-01 | `ls_block_schild_ausleger_jagd_1x1` (+ Textur austauschbar) | **A** |
| WJ-02 | `ls_block_relief_giebel_jagdmotiv_2x1` (Hirsch, Eichenlaub) | B |
| WJ-03 | `ls_block_aushang_wbk_1x1`, `_oeffnungszeiten_1x1` | A |
| WJ-04 | `ls_block_vitrine_glas_gerade_1x1`, `_ecke`, `_ende`, `_aufsatz_optik` (Reihe 1,00) | **A** |
| WJ-05 | `ls_block_waffenschrank_huelle_1x2`, `_wandgestell_jagd_2x1` (nur Hülle, keine Waffe) | A |
| WJ-06 | `ls_block_schiesskino_stand_1x1`, `_trennwand_1x2`, `_leinwand_3x2`, `_absperrung_1x1`, `_huelsenkorb_1x1`, `_schalldaemm_paneel_1x1` | A |
| WJ-07 | `ls_block_werkbank_buechsenmacher_2x2`, `_schraubstock_1x1`, `_reinigungsplatz_1x1`, `_tresor_1x1`, `_teileregale_1x2` | A |
| WJ-08 | `ls_block_gitter_fenster_1x1` (EG) | B |
| WJ-09 | `ls_block_kleiderstange_outdoor_2x1`, `_stiefelwand_2x1`, `_rucksackregal_2x1` (Deko/Blöcke, Teil Gewerbe-Set) | B |
| WJ-10 | `ls_block_wand_vertaefelung_vollblock_*` (Schießkino innen, Holz dunkel) | A |
| WJ-11 | Ruine: Vitrinen zerstört, Tresor aufgebrochen, Dacheinbruch Hoflager (Zustände von WJ-04..07) | A |
| WJ-12 | Deko-Set: Geweihe, Trophäen, Jagdhörner, Fotos, WBK-Formulare | C |
Möbel (Schreibtisch, Aktenschrank, Regale): Fab, lokal (Möbelraster).

## 6. Maßprüfung Ausstattung
Ausstattung und Stellflächen nach `MASSPRUEFUNG.md` geprüft (Lord 15.12. 12:03). Pro Raum Maßmarker (Fahrzeug, Hebebühne, Regal, Bett, Bänke …) und Rangierfläche einplanen; Räume < 2,5 m Kantenlänge zusammenlegen. Offene Punkte hier als [Offen] eintragen.

## 7. Varianten und Verfall
Mind. 3 Layout-Varianten nach den Achsen in `VERFALLSSTUFEN.md` (hier konkrete Varianten eintragen, [Offen] solange nicht geplant). Je Layout Verfallsstufen **V0 intakt, V1 leicht, V2 mittel, V3 stark verfallen, V4 halb eingestürzt in Stufen 25/50/75 %** (+ zerstört/völlig zerstört nach Master) mit den Bruch-, Dach-, Decken-, Schutt- und Überwuchsblöcken aus `VERFALLSSTUFEN.md`; Besonderheiten dieses Gebäudes (z. B. Kran, Silo, Becken, Turm, Glasfront) in Abschnitt 5 als Block-Zeilen ergänzen. Fenster/Türen sind eigene Blöcke.
