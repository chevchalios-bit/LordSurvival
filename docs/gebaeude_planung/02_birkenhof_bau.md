# Bau-Blatt 02 – Birkenhof (Typ Hofladen & Bauernhof)

Plan: `docs/poi_plaene/02_birkenhof.md` (V1–V5 dort) · `Farmhouse`+`Barn`+`Shed`+`Stable` (Bauer 1, ländlich) · wiederholbar · Vollblock für Hofladen und Gewerbeteile; Wohnhaus nach Musterhaus-Körper [Offen: Lord 15.12. nennt nur Werkstatt/Gewerbe für Vollblock; Hofladen = Gewerbe → Vollblock, Wohnhaus bleibt Musterhaus-Bauweise].

## 1. Lore
**[Lore 5.1, bb_19]** Birkenhof – Hofladen & Bauernhof (Fam. Brandt), Birkenheim, Feldweg 2; Eier, Kartoffeln, Hofmilch, Hausmacher Wurst, Selbstbedienung rund um die Uhr, seit 1903; liefert an Birkenhof-Molkerei; **bb_19**, Gerüst **holz**, „Birkenheim (Rabenmark)“. Bauernhof Äpfelbach (Plan 44, bb_53) separat. Konkurrenz Agrarhandel Grünfeld. Weitere Höfe: generische Namen („Hof Lindner“, „Landhof am Bach“ [Plan]). Preise/Texte des Hofladens nur aus Lore.

## 2. Lampen je Raum (Lord 15.12.)
Wohnhaus: Diele, Wohnküche, Stube, Bad, Flur OG, Elternzimmer, Kinderzimmer, Bad OG je 1 Lampe (Hängeleuchte/Stehlampe/Tischlampe). Hofladen: 1 Deckenleuchte + Kühlbox-Licht. Scheune: 2 Laternen/Hallenleuchten. Stall: 2 Stallleuchten (Käfig). Schuppen: 1. Außen: Hof-Laterne am Haus, Tor-Lampe.
Innenaufteilung wechselt je V1–V5: Wohnküche vorn/hinten, Treppenlage, Ofen/Herd-Position, Stubenöffnung, Hofladen im Nebengebäude/Stall-Giebel/Schuppen.

## 3. Schilder und Billboards
bb_19 Holz-Gerüst „Birkenheim (Rabenmark)“ am Feldweg (Lore-Ort); Hofladen-Schild „Selbstbedienung rund um die Uhr“ [Lore] BH-01; „1903“ im Giebel (Lore-Ort) ✓ Schriftblock; Hofnamen-Schild am Tor BH-02; Preis-/Warenschilder (Eier, Kartoffeln, Milch, Wurst: ohne Preise) BH-03; Wegweiser „Hofladen →“ BH-04; Hausnummer „2“.

## 4. Eigene Blöcke (Pflicht-Einsatz)
Scheunentor 4×3/5×3 ✓ (Flügel), Stalltür 1×2 ✓, Hoftor 3×1/4×1 ✓ + Hoftor Doppel 3×2 ✓, Zaunset Holz 1 m gerade/Ecke/Ende ✓, Maschendraht + Zauntor ✓, Fensterladen Holz ✓, Vernagelte Fenster ✓, Holz-Haustür ✓, Balkontür ✓ (Veranda), Kellerfenster/-tür ✓, Dachfenster ✓, Dachrinnen + Fallrohre + Regentonne (Fallrohr-Auslauf), Blitzableiter (Scheune), Solar ✓ (Süddach teils), Klima 0–2 ✓, Windrad mit Mast (Modell roh 19,6 m – falsche Skala; Außenbereich), Käfigleiter ✓/Leiter Heuboden, Müllcontainer nicht, Milchkannen-Rampe (fehlt), Ablaufrinne ✓ (Stallgang), Gitterrost ✓, Briefkasten ✓, Gerüst holz bb_19 ✓, Kamin mit Feuerzelle (Basis).

## 5. Fehlliste (Block-Bauer) – A: Hof startet nicht ohne; sonst B
| Nr | Block | Maß | Zweck |
|---|---|---|---|
| BH-01 | `ls_block_schild_hofladen_sb_2x1` (Holzschild, Textur austauschbar) | | **A** |
| BH-02 | `ls_block_schild_hofname_torbogen_3x1`, `_tafel_pfosten_1x1` | | **A** |
| BH-03 | `ls_block_preisschild_kreide_holz_1x1` (Eier/Kartoffeln/Milch/Wurst) | | B |
| BH-04 | `ls_block_wegweiser_holz_1x2` (Pfeil Hofladen) | | B |
| BH-05 | `ls_block_hofladen_regal_holz_1x1`, `_eierstiege_1x1`, `_kartoffelkiste_1x1`, `_milchkuehlschrank_1x2`, `_wurstvitrine_1x1`, `_kasse_vertrauenskasse_1x1` (Geldkassette) | Raster 1,00 | **A** Hofladen SB |
| BH-06 | `ls_block_milchkannen_rampe_2x1`, `_milchkannen_1x1` (3 Varianten), `_milchtank_edelstahl_1x2` | | B (Stall) |
| BH-07 | `ls_block_stall_box_holz_2x2`, `_box_ecke`, `_futterkrippe_2x1`, `_traenke_1x1`, `_stalltuer_halb_1x2` (Halbtür), `_anbindering_1x1`, `_gitter_box_1x2` | | **A** Stall |
| BH-08 | `ls_block_heuballen_1x1`, `_quader_2x1`, `_haufen_2x2`, `ls_block_heuaufzug_luke_1x1`, `_flaschenzug_dach_1x1` | | A Scheune |
| BH-09 | `ls_block_scheune_balken_binder_1x1`, `_dach_holzbinder_*` (Fachwerk-Binder sichtbar), `_scheunentor_5x3_flügel` Optik prüfen | | B |
| BH-10 | `ls_block_holzstapel_2x1` (Brennholz), `_hackklotz_1x1`, `_axt_im_klotz` | | B |
| BH-11 | `ls_block_brunnen_hof_2x2` (Ziegelring + Winde + Dach), `_pumpe_handschwengel_1x1`, `_wassertrog_2x1` | | B |
| BH-12 | `ls_block_misthaufen_2x2`, `_jauchegrube_deckel_2x2` | | C |
| BH-13 | `ls_block_wohnhaus_veranda_holz_*` (Pfosten, Geländer, Dach; Ecke/Ende), `_vordach_holz_3x1` | | A (Veranda ganze Front) |
| BH-14 | `ls_block_wohnhaus_gaube_*`, `_schornstein_ziegel_1x3`, `_dachfenster` (K1/K3 Dach) | | B |
| BH-15 | `ls_block_windrad_klein_mast_1x8` (Maßstab ≤ 8 m, Rotor animiert), `_fundament` | | B (Plan: Windrad) |
| BH-16 | `ls_block_hofzaun_*` Holzlattenzaun mit Lücken-Varianten, `ls_block_koppel_zaun_*`, `ls_block_weidetor_1x2` | | A |
| BH-17 | `ls_block_wasserwanne_regentonne_1x1`, `_fallrohr_auslauf` | | A |
| BH-18 | Maschinen: `ls_block_pflug_alt_2x1`, `_egge`, `_heuwender_2x2`, `_anhaenger_wrack_2x3`, Traktor (**Modell fehlt**), `_leiterwagen_holz_2x3` | | B (Streugut/Hof) |
| BH-19 | `ls_block_getreidespeicher_klein_2x2` / `ls_block_silo_klein_trichter_2x2` ✓ (silo_trichter) | | C |
| BH-20 | `ls_block_obstbaum_stuetze_*`, Bank vorm Haus, `ls_block_wäscheleine_pfosten_1x1` | | C |
| BH-21 | Ruine-Varianten: eingestürzte Scheune (Dach + Binder), Tor aus Angeln, Hofladen umgestürzt, Kaminruine | | A |
| BH-22 | Vollblock-Sets Hofladen/Stall: Holz-Stülpschalung, Putz, Ziegelsockel (Ecken/T/Ende, Fenster-/Türblöcke) | | A |

## 6. Maßprüfung Ausstattung
Ausstattung und Stellflächen nach `MASSPRUEFUNG.md` geprüft (Lord 15.12. 12:03). Pro Raum Maßmarker (Fahrzeug, Hebebühne, Regal, Bett, Bänke …) und Rangierfläche einplanen; Räume < 2,5 m Kantenlänge zusammenlegen. Offene Punkte hier als [Offen] eintragen.

## 7. Varianten und Verfall
Mind. 3 Layout-Varianten nach den Achsen in `VERFALLSSTUFEN.md` (hier konkrete Varianten eintragen, [Offen] solange nicht geplant). Je Layout Verfallsstufen **V0 intakt, V1 leicht, V2 mittel, V3 stark verfallen, V4 halb eingestürzt in Stufen 25/50/75 %** (+ zerstört/völlig zerstört nach Master) mit den Bruch-, Dach-, Decken-, Schutt- und Überwuchsblöcken aus `VERFALLSSTUFEN.md`; Besonderheiten dieses Gebäudes (z. B. Kran, Silo, Becken, Turm, Glasfront) in Abschnitt 5 als Block-Zeilen ergänzen. Fenster/Türen sind eigene Blöcke.
