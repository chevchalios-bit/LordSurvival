# Bau-Blatt 25 – Bankfiliale (Typ; Volksbank Rabenmark eG, Kreissparkasse Kaltenbach)

Plan: `docs/poi_plaene/25_banken.md` (V1–V5 dort; Kreisbank Rabenmark = Plan 60) · `BuildingKind.BankBranch` (neu, POI-Designer 15.12., Branch g9tovz a2d9e86c) · wiederholbar · Vollblock (Gewerbe) · Regeln: Lampe je Raum, eigene Blöcke, Schild/Billboard, großzügig.

## 1. Lore
**[Lore 2.4, 5.6, bb_34]** Volksbank Rabenmark eG, Filialen Kaltenbach & Lindenau, 05341-2000; Kreissparkasse Kaltenbach am Marktplatz „Ihr Geld bleibt hier.“; „Geldautomaten in der ganzen Rabenmark“. **bb_34** Volksbank (Gerüst laut Lore-Tabelle prüfen [Offen]). Namen nur an den Lore-Orten, sonst generisch („Raiffeisenbank“ nicht, wegen realer Marke; „Bank für Handwerk & Landwirtschaft“ [Plan]).

## 2. Raumprogramm und Lampen (Vollblock: Schalterhalle innen 7×6)
| Raum | Inhalt | Lampe |
|---|---|---|
| Schalterhalle | Schalter-Theke Reihe 1,00 (4–5 Module, Panzerglas), Wartebank, Beratungstische 2×1, Geldautomat-Nische innen, Kontoauszugsdrucker, Werbeständer | 4 Deckenleuchten, Schalterlampen |
| SB-Vorraum (V2/V4) | 2 Automaten, Kamera, Tür mit Kartenleser | 1–2 |
| Tresorraum | Tresortür 1×2 (Katalog `tresortuer` ✓), Schließfächer, Tresor 1×1 | 1 (Notlicht) |
| Büros EG/OG | Schreibtische, Aktenschränke | je 1 + Tischlampe |
| Personal-WC, Teeküche | | je 1 |
| Archiv OG | Rollregale | 1 |
| Treppe | Brüstung | 1 |

## 3. Schilder und Billboards
bb_34 Volksbank-Tafel auf Gerüst (Lore-Ort); Fassaden-Schriftzug + Emblem als Reliefschild BN-01; Geldautomaten-Schild; Öffnungszeiten-Tafel; Hausnummer; Pylon (V2 Moderne Filiale) BN-02; Zeit-/Temperatur-Anzeige (defekt) BN-03.

## 4. Eigene Blöcke (Pflicht-Einsatz)
Geldautomat Wand 1×2 ✓ (innen+außen), Panzerglas-Schalter 2×1 ✓ (`schalter_panzerglas_2x1`), Bürgerschalter 2×2 ✓, Tresor-Schließfach ✓, Tresortür ✓, Schiebetür automatisch ✓, Sicherheits-Rollladen ✓, Scherengitter ✓, Stahltür ✓, Fenster vergittert (Basis Gitter), Klima ✓ (1–2), Blitzableiter (opt.), Dachrinnen + Fallrohre, Parkschein-Automat ✓, Bushaltestelle ✓ (Marktlage), Straßenlaterne ✓, Gerüst bb_34 ✓, Fliese ✓.

## 5. Fehlliste (Block-Bauer)
| Nr | Block | Maß | Hinweis |
|---|---|---|---|
| BN-01 | `ls_block_schild_bank_relief_3x1` (Reliefschild mit Emblem, Textur austauschbar) | | **A** |
| BN-02 | `ls_block_pylon_bank_1x6` | | B |
| BN-03 | `ls_block_uhr_temperatur_saeule_1x4` (defekt) | | C |
| BN-04 | `ls_block_schalter_theke_panzerglas_gerade_1x1`, `_ecke`, `_ende`, `_durchreiche`, `_gegensprech` (Reihenmöbel) | 1,00 | **A** (Katalog hat nur 2×1-Modul) |
| BN-05 | `ls_block_bank_sb_automat_1x2` (Einzahl-/Auszahl-/Kontoauszug), `_kamera_decke_1x1`, `_kartenleser_tuer` | Raster 1,2,1 | A |
| BN-06 | `ls_block_tresor_schliessfachwand_2x2`, `_tresor_gross_1x1`, `_tresortuer_rahmen_2x2` | | B |
| BN-07 | `ls_block_beratungstisch_bank_2x1`, `_wartebank_2x1`, `_praesent_staender_1x1` | | B |
| BN-08 | `ls_block_bankfassade_naturstein_*` (Sockel, Gesims, Pilaster; Vollblock-Set Ziegel/Putz/Stein) | | **A** |
| BN-09 | `ls_block_portal_saeulen_eingang_*` (Säulen, Architrav, Giebel, V1 Stadtbank), `_erker_eckbank_*` (V3) | | A |
| BN-10 | `ls_block_glasfassade_pfosten_riegel_*` (V2 Glas, Ecke/Ende/Tür) | | A |
| BN-11 | `ls_block_fenster_gitter_stahl_1x1`, `_2x1` | | A |
| BN-12 | `ls_block_walmdach_*` ✓ Basis, Gaube/Dachfenster | | – |
| BN-13 | `ls_block_panzerschrank_archiv_rollregal_2x1` | | C |
| BN-14 | Ruine: aufgebrochene Tresortür, zerbrochene Panzerglas-Schalter, Betonrest Tresor | | A |
| BN-15 | Streugut: Akten, Geldbündel-Deko nicht (Lore: nur Papier/Akten), Taschen | | C |

## 6. Zustände
Plan 25. Lampen: Intakt gedeckt, Notlicht Tresorraum aus.

## 6. Maßprüfung Ausstattung
Ausstattung und Stellflächen nach `MASSPRUEFUNG.md` geprüft (Lord 15.12. 12:03). Pro Raum Maßmarker (Fahrzeug, Hebebühne, Regal, Bett, Bänke …) und Rangierfläche einplanen; Räume < 2,5 m Kantenlänge zusammenlegen. Offene Punkte hier als [Offen] eintragen.

## 7. Varianten und Verfall
Mind. 3 Layout-Varianten nach den Achsen in `VERFALLSSTUFEN.md` (hier konkrete Varianten eintragen, [Offen] solange nicht geplant). Je Layout Verfallsstufen **V0 intakt, V1 leicht, V2 mittel, V3 stark verfallen, V4 halb eingestürzt in Stufen 25/50/75 %** (+ zerstört/völlig zerstört nach Master) mit den Bruch-, Dach-, Decken-, Schutt- und Überwuchsblöcken aus `VERFALLSSTUFEN.md`; Besonderheiten dieses Gebäudes (z. B. Kran, Silo, Becken, Turm, Glasfront) in Abschnitt 5 als Block-Zeilen ergänzen. Fenster/Türen sind eigene Blöcke.
