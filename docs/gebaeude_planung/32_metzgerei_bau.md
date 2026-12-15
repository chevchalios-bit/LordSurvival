# Bau-Blatt 32 – Landmetzgerei & Partyservice Huber (Typ Metzgerei)

Plan: `docs/poi_plaene/32_metzgerei_huber.md` (Varianten 1–5 dort) · `Shop` · wiederholbar · Vollblock (Gewerbe) · Regeln wie oben (Lampe je Raum, eigene Blöcke, Schild, großzügig).

## 1. Lore
**[Lore 2.6, bb_42]** Landmetzgerei & Partyservice Huber, Hauptgeschäft Metzgergasse 2, Kaltenbach, Filiale Birkenheim, 05341-3880; frisches Fleisch aus der Rabenmark, hausgemachte Wurst (Konserven-Loot), Hausschlachtung. Name nur an den beiden Lore-Orten; sonst „Metzgerei <Familienname>“ [Plan].

## 2. Raumprogramm und Lampen
| Raum | Maß | Inhalt | Lampe |
|---|---|---|---|
| Verkauf | 6×6 | Theke Reihe 1,00 mit Kühlvitrine, Wurstregal, Waage, Kasse, Plakate | 3 |
| Wurstküche/Schlachtraum | 6×6 | Edelstahltische, Fleischwolf, Wurstfüller, Räucherkammer-Tür, Haken-Schiene (Deko), Spüle, Fliese Wand/Boden | 3 Hygieneleuchten |
| Kühlraum | 3×3 | Kühlraumtür, Haken, Regal | 1 |
| Partyservice-Lager | 4×4 | Chafing-Behälter, Biertische-Stapel, Warmhaltewagen | 1 |
| Büro | 3×3 | Schreibtisch, Aktenschrank | 1 + Tischlampe |
| Personal-WC | 2×2 | | 1 |
Variationen: Hofschlachtung/Hoftor (V2), Schlachtraum im Anbau (V4), Parkplatz + Flachbau (V3), Vorbau Fachwerk (V5).

## 3. Schilder und Billboards
bb_42 Tafel (Lore-Ort), Ausleger „Metzgerei“ (Ochsenkopf/Schwein-Symbol) MZ-01, Preis-/Angebotstafel (Kreide) MZ-02, Lieferwagen-Hinweis „Partyservice“ (Schild), Hausnummer „2“ am Lore-Ort.

## 4. Eigene Blöcke (Pflicht-Einsatz)
Schaufenster 2×2 ✓, Laden-Doppeltür ✓, Markise ✓, Rollladen ✓, Hoftor ✓ + Zaun ✓ (V2), Kühlraumtür (Isoliertür SM-13), Lüftung ✓ (Räucherabzug), Klima ✓, Rinnen/Fallrohre, Ablaufrinne ✓ (Schlachtraum Boden, Hof), Fliese ✓, Müllcontainer ✓, Kellertür ✓, Gerüst bb_42 ✓.

## 5. Fehlliste (Block-Bauer)
| Nr | Block | Hinweis |
|---|---|---|
| MZ-01 | `ls_block_schild_ausleger_metzgerei_1x1` (Tiermotiv) | **A** |
| MZ-02 | `ls_block_aufsteller_kreide_1x1` (= BK-02) | A |
| MZ-03 | `ls_block_metzger_theke_vitrine_gerade_1x1`, `_ecke`, `_ende`, `_klappe`, `_kuehlaufsatz` | **A** Reihe 1,00 |
| MZ-04 | `ls_block_wurstregal_wand_2x1`, `_haken_schiene_wand_2x1`, `_wurstbaum_staender_1x1` | A |
| MZ-05 | `ls_block_schlachtraum_arbeitstisch_edelstahl_2x1`, `_hackblock_1x1`, `_fleischwolf_1x1`, `_wurstfueller_1x1`, `_knochensaege_1x1`, `_aufhaengeschiene_deckenschiene_1x6` | A |
| MZ-06 | `ls_block_raeucherkammer_tuer_1x2`, `_raeucherofen_2x2` | B |
| MZ-07 | `ls_block_kuehlraum_tuer_2x2` + `_wand_*` (= SM-13), `_fleischhaken_wand_1x1` | A |
| MZ-08 | `ls_block_fliese_wand_vollblock_*` (Vollblock-Fliesenset Wand weiß/Boden, Ecken/Ende; `BMat.FlieseWand` ✓ Material, Blockformen prüfen) | A |
| MZ-09 | `ls_block_partyservice_kisten_stapel_1x1`, `_chafing_1x1`, `_bierzelt_garnitur_3x2`, `_warmhaltewagen_1x2` | B |
| MZ-10 | `ls_block_hof_schlachtplatz_2x2` (V2: Hofschlachtung, Fliese/Rinne) | B |
| MZ-11 | `ls_block_metzger_waage_1x1`, `_kasse_alt_1x1`, `_schneidemaschine_1x1` | B |
| MZ-12 | `ls_block_vorbau_fachwerk_*` (V5, = AP-11/BK-12 teilen) | B |
| MZ-13 | Ruine: umgekippte Vitrine, eingestürzte Kühlraumdecke, Hakenschiene gerissen | A |
| MZ-14 | Deko: Wurstketten, Würste Kisten, Schürze, Messerblock (Deko-Set) | C |

## 6. Maßprüfung Ausstattung
Ausstattung und Stellflächen nach `MASSPRUEFUNG.md` geprüft (Lord 15.12. 12:03). Pro Raum Maßmarker (Fahrzeug, Hebebühne, Regal, Bett, Bänke …) und Rangierfläche einplanen; Räume < 2,5 m Kantenlänge zusammenlegen. Offene Punkte hier als [Offen] eintragen.

## 7. Varianten und Verfall
Mind. 3 Layout-Varianten nach den Achsen in `VERFALLSSTUFEN.md` (hier konkrete Varianten eintragen, [Offen] solange nicht geplant). Je Layout Verfallsstufen **V0 intakt, V1 leicht, V2 mittel, V3 stark verfallen, V4 halb eingestürzt in Stufen 25/50/75 %** (+ zerstört/völlig zerstört nach Master) mit den Bruch-, Dach-, Decken-, Schutt- und Überwuchsblöcken aus `VERFALLSSTUFEN.md`; Besonderheiten dieses Gebäudes (z. B. Kran, Silo, Becken, Turm, Glasfront) in Abschnitt 5 als Block-Zeilen ergänzen. Fenster/Türen sind eigene Blöcke.
