# Bau-Blatt 10 – Frisch & Nah (Typ Supermarkt/Nahversorger)

Plan: `docs/poi_plaene/10_frisch_und_nah_birkenheim.md` (V1–V5 dort) · `BuildingKind.Supermarket` · wiederholbar · Vollblock (Gewerbe, Lord 15.12.) · Leistung Liste P (MultiMesh+LOD für Regale).

## 1. Lore
**[Lore 2.5, bb_11]** Frisch & Nah, Hauptstraße 4, Birkenheim, Supermarkt seit 1985, Mo–Sa 7–21 Uhr. „Frisch aus der Rabenmark“. Gerüst **v_doppelt**. Name nur am Lore-Ort; weitere Märkte generisch („Nahkauf“, „Dorfmarkt“, „Markt am Eck“ [Plan, nicht Lore]). Rabenmark Center (Plan 19) und Getränkemarkt (Plan 34) sind eigene Gebäude.

## 2. Raumprogramm und Lampen (Vollblock, Halle 5 licht, innen = außen − 2)
Halle V1 außen 29×18 (innen 27×16 wie Plan 10) [Abweichung begründet: Plan meint Innenmaß].
| Raum | Maß innen | Inhalt | Lampe |
|---|---|---|---|
| Verkaufshalle | 27×16 | 3 Kassen (Reihe 1,00), Einkaufswagen, doppelseitige Ladenregale (1×2×2), Wandregale 2×2×1, Kühl-/Tiefkühltruhen, Getränkekühlung 1×1 H 3, Obst-/Gemüsekisten, Pfandautomat, Zeitungsständer, Backwaren-Ecke | 18–24 Deckenleuchten in Reihen (Leuchtstoffbänder), ca. 30 % ausgefallen im Zustand Intakt (flackernd), Kassenlampen |
| Windfang | 6×3 | Doppeltür 2×2, Automatiktür, Wagenstellplatz, Pfandautomat | 2 |
| Lager/Anlieferung | 27×4 | Paletten, Hubwagen, Kisten, Rolltor, Laderampe | 6 Hallenleuchten |
| Kühlraum | 4×4 | Kühlraumtür, Regale | 1 |
| Büro | 4×4 | Schreibtisch, Aktenschrank, Wandsafe, Monitor | 1 + Tischlampe |
| Personal: Umkleide, Teeküche, WC | 3×3 je | Spinde, Küchenzeile, WC | je 1 |
| Büro-OG (V5 Wohnung/Büro) | variabel | Wohnung: je Raum 1 Lampe | je 1 |
| Pfandraum/Getränkelager | 6×4 | Kästen-Stapel, Pfandautomat | 2 |
Innenaufteilung je Variation (Plan): Kassenzone links/rechts, Regalreihen längs/quer, Kühlwand-Lage; V4 Dorfladen ohne Backwaren-Ecke.

## 3. Schilder und Billboards
bb_11 auf Gerüst v_doppelt an der Hauptstraße (Lore-Ort), sonst generisches v_doppelt/standard; Pylon SM-01 (Parkplatz); Fassaden-Schriftzug „Frisch & Nah“ (Schriftblöcke ✓ + Fassadenschild WS-15); Öffnungszeiten-Schild an der Tür „Mo–Sa 7–21 Uhr“ [Lore]; Wagenbox-Hinweis, Parkplatz-Schilder, Anlieferung-Schild, Pfand-Plakate; Hausnummer „4“.

## 4. Eigene Blöcke (Pflicht-Einsatz)
Doppeltür Laden 2×2 ✓, Schiebetür automatisch 2×2 ✓, Schaufenster 2×2 ✓ (Bänder), Rollladen/Sicherheits-Rollladen ✓, Scherengitter ✓, Markise 3×1 ✓, Supermarkt-Kühlregal 2×2 ✓ (mehrere), Laderampe Überladebrücke 2×1 ✓, Rolltor 3×3/5×4 ✓, Stahltür ✓, Paketstation ✓, Müllcontainer groß ✓, Kanaldeckel ✓, Klima ✓ (2–4) + Lüftung ✓, Solar ✓, Oberlicht-Klappe ✓, Wartungsklappe ✓, Rinnen/Fallrohre, Ablaufrinne ✓ (Parkplatzrand, Anlieferung), Gitterrost, Zaun + Zauntor ✓, Leitplanke ✓ (Parkplatz), Straßenlaterne Peitsche ✓, Bushaltestelle ✓ (V1 Hauptstraße), Parkschein-Automat ✓, Geldautomat Wand ✓ (V3/V5), Gerüst v_doppelt ✓, Fliese ✓ (WC).

## 5. Fehlliste (Block-Bauer) – Prio A markiert, sonst B
| Nr | Block | Maß | Zweck/Variationen |
|---|---|---|---|
| SM-01 | `ls_block_pylon_supermarkt_1x8` + Schriftkasten (Textur austauschbar) | 1×8 | **A** Parkplatz-Pylon |
| SM-02 | `ls_block_regal_laden_doppelseitig_2x2` mit 6 Füllungen (Konserven, Getränke, Snack, Haushalt, Backwaren, leer) + `_ecke`, `_ende`, `_kopf` (Aktionskopf) | 2×2×1,0 | **A** (Sketchfab-Regale roh, CC BY; Katalog nur Kühlregal) |
| SM-03 | `ls_block_regal_wand_2x1` (Wand) in 4 Füllungen | 2×1 | A |
| SM-04 | `ls_block_kassenzone_theke_gerade_1x1`, `_laufband`, `_kasse_modul`, `_ende`, `_bon_scanner`, `_kassen_trennbuegel` | 1,00 Reihe | **A** |
| SM-05 | `ls_block_einkaufswagen_1x1`, `_stapel_1x2`, `_umgekippt`, `ls_block_wagenbox_unterstand_3x1` | | A (Deko/Außen) |
| SM-06 | `ls_block_tiefkuehltruhe_2x1`, `ls_block_kuehlvitrine_wand_2x1`, `ls_block_getraenkekuehlung_glas_1x2` | | A |
| SM-07 | `ls_block_obstkiste_gemuese_1x1`, `_auslage_schraeg_2x1`, `_waage_1x1` | | B |
| SM-08 | `ls_block_pfandautomat_1x1`, `ls_block_getraenkekisten_stapel_1x1` (Pfandraum), `ls_block_pfandflaschen_container` | | B |
| SM-09 | `ls_block_zeitungsstaender_1x1`, `ls_block_aktionspalette_1x1`, `ls_block_deckenhaenger_schild_1x1` (Warenbereich) | | B |
| SM-10 | `ls_block_decke_leuchtband_2x1`, `_leuchtband_ecke`, `ls_block_deckenraster_abgehaengt_2x2` (eingestürzt/tropfend) | | **A** Beleuchtung (Lampenpflicht), Zustand Zerstört |
| SM-11 | `ls_block_automatiktuer_windfang_2x2` + `_rahmen` (Schiebetür mit Rahmen und Sensor; ✓ nur Tür) | | A |
| SM-12 | `ls_block_lager_palette_stapel_1x1` (Paletten + Kisten, 3 Höhen), `_hubwagen_1x2`, `_regal_lager_hoch_2x1x3` | | A |
| SM-13 | `ls_block_kuehlraum_tuer_2x2` (Isoliertür), `ls_block_kuehlraum_wand_*` (Isopaneel Vollblock) | | B |
| SM-14 | `ls_block_ladenfassade_vollblock_*` (Putz, Klinker, Blech; Ecken/T/Enden/Pfeiler `fassade_eckpfeiler_ziegel_1x3` W14), Attika/Abschlussprofil ✓ (WS-07) | | **A** |
| SM-15 | `ls_block_arkade_pfeiler_1x4`, `_bogen_3x4` (V5 Arkade), `ls_block_vordach_stahl_*` (P1) | | A (V5) |
| SM-16 | `ls_block_schaufenster_plakat_*` (Angebote, verblasst) als Textur-Set | Decals | B |
| SM-17 | `ls_block_parkplatz_markierung_*` Decals, `ls_block_poller_*` (TK-06), `ls_block_wagen_rueckgabe_1x1` | | B |
| SM-18 | `ls_block_anlieferung_rampe_beton_3x1`, `_prellbock_1x1`, `_tor_ueberdachung_3x1` | | B |
| SM-19 | `ls_block_wandsafe_1x1`, `ls_block_buerotuer_glas_1x2`, `ls_block_umkleide_spind_1x2` (WSx-23) | | B |
| SM-20 | `ls_block_schild_oeffnungszeiten_tuer_1x1` (Mo–Sa 7–21 Uhr), `ls_block_schild_parken_*` (P6-Typ) | | A |
| SM-21 | Ruine-Varianten: Dacheinbruch Halle (Deckenplatten + Stahlbinder), umgekippte Regalreihen, verbogene Schiebetür, Wandloch Anlieferung | | A |
| SM-22 | Streugut: Taschen, Einkaufskörbe, Obst-Matsch Decal, verstreute Dosen (Deko-Set Müll, `deko-muell-sets`) | | C |

## 6. Maßprüfung Ausstattung
Ausstattung und Stellflächen nach `MASSPRUEFUNG.md` geprüft (Lord 15.12. 12:03). Pro Raum Maßmarker (Fahrzeug, Hebebühne, Regal, Bett, Bänke …) und Rangierfläche einplanen; Räume < 2,5 m Kantenlänge zusammenlegen. Offene Punkte hier als [Offen] eintragen.

## 7. Varianten und Verfall
Mind. 3 Layout-Varianten nach den Achsen in `VERFALLSSTUFEN.md` (hier konkrete Varianten eintragen, [Offen] solange nicht geplant). Je Layout Verfallsstufen **V0 intakt, V1 leicht, V2 mittel, V3 stark verfallen, V4 halb eingestürzt in Stufen 25/50/75 %** (+ zerstört/völlig zerstört nach Master) mit den Bruch-, Dach-, Decken-, Schutt- und Überwuchsblöcken aus `VERFALLSSTUFEN.md`; Besonderheiten dieses Gebäudes (z. B. Kran, Silo, Becken, Turm, Glasfront) in Abschnitt 5 als Block-Zeilen ergänzen. Fenster/Türen sind eigene Blöcke.
