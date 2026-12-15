# Bau-Blatt 23 – Apotheke (Typ; Linden-Apotheke Kaltenbach, Löwen-Apotheke Lindenau)

Plan: `docs/poi_plaene/23_apotheken.md` (Varianten 1–5 dort) · `Shop` (Apothekenvariante, Beutetabelle `apotheke` ✓) · wiederholbar · Vollblock (Gewerbe) · Regeln: Lampe je Raum, eigene Blöcke aktiv, Schild/Billboard, großzügig.

## 1. Lore
**[Lore 2.8, 5.3, bb_23]** Linden-Apotheke am Markt, Kaltenbach, Marktplatz 9, Notdienst 05341-3600 (Beratung, Hausapotheke, Blutdruckmessung, 24h-Notdienst), Gerüst **holz**. Löwen-Apotheke „Gesund bleiben.“ in Lindenau. Weitere Exemplare generische Namen („Apotheke am Bach“, „Rathaus-Apotheke“ [Plan]); Notdienstnummer nur am Lore-Ort.

## 2. Raumprogramm und Lampen (Haus 9×9 außen 11×11 bei Vollblock; V3 Flachbau 10×7 → 12×9)
| Raum | Maß | Inhalt | Lampe |
|---|---|---|---|
| Offizin (Verkauf) | 6×6 | Handverkaufstisch/Theke Reihe 1,00 (3–4 Module), Schubladen-/Regalwände (Wandmodule), Kühlschrank 1×2, Beratungsecke, Waage, Blutdruckmessplatz, Kosmetikregal | 3 Deckenleuchten, Leuchtkasten-Grün-Kreuz außen |
| Rezeptur | 4×3 | Arbeitstisch, Waagen, Rezepturschrank, Spüle, Kühlschrank | 2 |
| Lager | 3×3 | Regale, Kisten, Schwerlastregal | 1 |
| Notdienstklappe/Vorraum | 1×2 | Klappe mit Gegensprechanlage | Außenlampe |
| Büro/Pause (OG) | 4×4 | Schreibtisch, Spind, Kaffeemaschine | 1 + Tischlampe |
| WC | 2×2 | Fliese | 1 |
| Wohnung/Archiv OG (V1/V2/V5) | je Raum | Wohnräume nach `8` | je Raum 1 Lampe |

## 3. Schilder und Billboards
bb_23 Holz-Gerüst (Lore-Ort) bzw. generisch; Leuchtkasten „Apotheke“ mit rotem **A**/Rautenzeichen als Ausleger AP-01; Notdienst-Schild am Fenster/Klappe AP-02; Öffnungszeiten-Tafel AP-03; Hausnummer „9“ am Lore-Ort.

## 4. Eigene Blöcke (Pflicht-Einsatz)
Schaufenster 2×2 ✓, Laden-Doppeltür 2×2 ✓, Scherengitter ✓/Sicherheits-Rollladen ✓ (nachts), Rollladen ✓, Markise ✓, Vordach glas/wellblech (W14), Dachrinnen + Fallrohre, Gaube/Dachfenster ✓, Fensterläden ✓ (V4), Klima ✓, Lüftung ✓, Geldautomat nein, Müllcontainer ✓, Kellertür ✓, Hintertür Stahl ✓, Fliese ✓ (WC), Gerüst bb_23 ✓.

## 5. Fehlliste (Block-Bauer) – A/B
| Nr | Block | Maß | Hinweis |
|---|---|---|---|
| AP-01 | `ls_block_leuchtschild_apotheke_ausleger_1x1` (Ausleger rechtwinklig, Kreuz-/Rauten-Symbol, Textur austauschbar) | 1×1×0,3 | **A** |
| AP-02 | `ls_block_notdienst_klappe_1x1` (Fensterklappe mit Klingel, animiert) | 1×1 | **A** (Plan nennt Notdienstklappe) |
| AP-03 | `ls_block_schild_oeffnungszeiten_tuer_1x1` (= TKx-16) | | A |
| AP-04 | `ls_block_apotheke_schubladenwand_2x2` (Standard-Apothekerschrank mit 30 Schubladen, offen/halb/zu), `_ecke`, `_ende` | 1,00-Raster Reihe | **A** |
| AP-05 | `ls_block_apotheke_hv_tisch_gerade_1x1`, `_ecke`, `_ende`, `_klappe`, `_glasaufsatz`, `_kasse` | 1,00 Reihe | A |
| AP-06 | `ls_block_apotheke_regal_freiwahl_2x1`, `_sichtwahl_2x2`, `_drehstaender_1x1` | | B |
| AP-07 | `ls_block_apotheke_kuehlschrank_medizin_1x2`, `_tresor_btm_1x1` (Betäubungsmittel) | Raster 1,2,1 | B |
| AP-08 | `ls_block_rezeptur_arbeitstisch_2x1`, `_abzug_labor_1x1`, `_waage_1x1`, `_moerser_deko` | | B |
| AP-09 | `ls_block_blutdruck_messplatz_1x1`, `_sitzbank_wartend_2x1`, `_beratungstisch_2x1` | | C |
| AP-10 | `ls_block_apotheke_aussen_schaufenster_deko_2x2` (Schaukasten mit Pharmazie-Deko, verblasst) | | B |
| AP-11 | `ls_block_erker_fenster_3x1`, `ls_block_fassade_fachwerk_*` (V4), `ls_block_gesims_*` (K2), `ls_block_gaube_*` | | B (Gaube/Erker aus BK-11 teilen) |
| AP-12 | `ls_block_haus_eckabschraegung_*` (V2: schräge Ecke 45°, Wandblöcke + Tür 1×2 diagonal) | | **A** (V2 Eckeingang) |
| AP-13 | Vollblock-Set Putz/Ziegel/Holz/Fachwerk (gemeinsames Set) | | A |
| AP-14 | Ruine-Varianten: umgestürzte Schubladenwand, zerbrochener Leuchtkasten, aufgebrochene Notdienstklappe | | A |
| AP-15 | Streugut: Tablettenschachteln, Rezepte, Verbandskasten (Deko-Set Medizin) | | C |

## 6. Zustände
Plan 23. Zusätzlich: Intakt — Notdienst-Licht aus (nichts leuchtet), Rezepte auf Tresen; Zerstört — Schubladenwand gekippt, Glas; Völlig zerstört — Schildrest (Leuchtkasten am Boden).

## 6. Maßprüfung Ausstattung
Ausstattung und Stellflächen nach `MASSPRUEFUNG.md` geprüft (Lord 15.12. 12:03). Pro Raum Maßmarker (Fahrzeug, Hebebühne, Regal, Bett, Bänke …) und Rangierfläche einplanen; Räume < 2,5 m Kantenlänge zusammenlegen. Offene Punkte hier als [Offen] eintragen.

## 7. Varianten und Verfall
Mind. 3 Layout-Varianten nach den Achsen in `VERFALLSSTUFEN.md` (hier konkrete Varianten eintragen, [Offen] solange nicht geplant). Je Layout Verfallsstufen **V0 intakt, V1 leicht, V2 mittel, V3 stark verfallen, V4 halb eingestürzt in Stufen 25/50/75 %** (+ zerstört/völlig zerstört nach Master) mit den Bruch-, Dach-, Decken-, Schutt- und Überwuchsblöcken aus `VERFALLSSTUFEN.md`; Besonderheiten dieses Gebäudes (z. B. Kran, Silo, Becken, Turm, Glasfront) in Abschnitt 5 als Block-Zeilen ergänzen. Fenster/Türen sind eigene Blöcke.
