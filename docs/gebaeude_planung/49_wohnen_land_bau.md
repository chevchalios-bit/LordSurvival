# Bau-Blatt 49 – Generische Gebäude: Wohnhäuser, Scheunen, Schuppen, Ställe, Hütten

Plan: `docs/poi_plaene/49_generische_gebaeude_wohnen_land.md` (Variationen dort) · Häuser sind **privat**: kein Schild/Billboard, nur Hausnummer (Lord 15.12.: Schilder für Nicht-Privatgebäude). Bauweise: Wohnhaus/Hütten nach Musterhaus-Körper (Dünnwand wie bisher, **Vollblock nur Werkstätten/Gewerbe**); Scheune/Stall/Schuppen als Nutzbauten nach Bauer 1 **Vollblock auch für Scheunen/Nutzbauten (Lord 15.12. 08:07 „Alles ja“)**. Regeln: **Lampe je Wohnraum**, eigene Blöcke aktiv, großzügig.

## 1. Lampenpflicht
Wohnhaus: Diele, Küche, Wohnzimmer, jedes Schlaf-/Kinderzimmer, Bad, Flur je 1 Lampe (Hänge-/Steh-/Tischlampe, Wandlampe im Bad). Hütte: Ein-/Zweiraum je 1 (Petroleum-/Laterne-Look, nichts leuchtet grell). Scheune 1–2 Laternen, Stall 2 Stallleuchten, Schuppen 1 Lampe/Laterne, Garage 1 Deckenleuchte. Außen: Haustürlampe.

## 2. Eigene Blöcke (Pflicht-Einsatz je Typ)
| Typ | Pflicht-Einsatz eigener Blöcke |
|---|---|
| Wohnhaus | Dachrinnen + Fallrohre (alle Traufen) + Regentonne, Holz-Haustür/Balkontür/Dachfenster/Kellertür ✓ (animiert), Fensterläden ✓, Rollladen ✓, Klima 0–2 ✓, Solar (jedes 4. Haus), Zählerkasten/Gaskasten, Sat-Schüssel/Antenne (Modelle), Briefkasten ✓, Zaun-Sets ✓ (Holz/Metall/Maschendraht) + Zauntor, Garagentor sektional ✓ (V5), Kamin mit Feuerzelle, Blitzableiter nein |
| Scheune | Scheunentor 5×3/4×3 ✓, Dachluke, Heuluke, Leiter, Fachwerk-Elemente, Rinnen, Blitzableiter (Pflicht) |
| Schuppen | Tür 1×2, Fenster 1×1, Wellblech-Vordach (P1), Rinne + Tonne |
| Stall | Stalltür 1×2 ✓, Boxen (BH-07), Tor 3×3 ✓, Heuluke, Tränke |
| Hütte | Holzläden, Kamin, Veranda (BH-13), Holzstapel, Dachluke, Hochsitz-Kanzel ✓ (Jagdhütte V2) |

## 3. Fehlliste (Block-Bauer, großzügig; privat = ohne Schilder)
| Nr | Block | Hinweis |
|---|---|---|
| WH-01 | `ls_block_hausnummer_1x1` (6 Ziffern/Varianten, Emaille/Holz) | **A** (jedes Haus) |
| WH-02 | `ls_block_briefkasten_haus_1x1` (Pfosten/Wand, Zeitung, verbeult) | A |
| WH-03 | `ls_block_haustuer_vordach_klein_2x1`, `_windfang_holz_3x2`, `_eingangsstufen_2x1` | A |
| WH-04 | `ls_block_erker_fenster_3x1`, `_gaube_*` (Giebel, Schlepp, Flach), `_dachfenster_velux` (= BK-11) | A |
| WH-05 | `ls_block_schornstein_ziegel_1x3`, `_verkleidet_blech_1x2`, `_kappe`, `_dunstrohr_1x1` | A |
| WH-06 | `ls_block_garage_tor_sektional_3x2` ✓, `_garage_seitentuer_1x2`, `_carport_holz_3x5` + Dach-Module (Wellblech P1) | B |
| WH-07 | `ls_block_terrasse_holz_*` (Plattform, Geländer, Stufen, Pergola), `_balkon_*` (OG, Konsole, Geländer; ✓ Balkontür) | B |
| WH-08 | `ls_block_garten_hochbeet_2x1`, `_gewaechshaus_3x2` (Glas, verwittert), `_komposter_1x1`, `_wäscheleine_pfosten`, `_gartenzwerg_deko`, `_schaukel_2x2`, `_sandkasten_2x2`, `_trampolin_3x3` | B (Umfeld nicht steril) |
| WH-09 | `ls_block_pool_klein_3x5` (Folien-/Betonbecken, verschmutzt), `_poolleiter` | C |
| WH-10 | `ls_block_wohn_fertighaus_fassade_*` (90er: Klinker-Riemchen, Alu-Fenster, Rollladenkasten) | B |
| WH-11 | `ls_block_reihenhaus_trennwand_1x4` + `_gartenzaun_trenn_*` (V3 Reihenhaus) | A |
| WH-12 | `ls_block_ziegelhaus_alt_*`: Ziegel-Fassade rußig/ausgeblüht, Anbau-Übergang (Pultdach an Satteldach), Sockel-Rampe | B |
| SC-01 | Scheune: `ls_block_scheune_binder_*`, `_heuballen_*`, `_heuluke_1x1`, `_flaschenzug_1x1`, `_tenne_boden_*`, `_scheunentor_4x3_holz` (animiert), `_krueppelwalm_dach_*` | A |
| SC-02 | Fachwerkscheune: `ls_block_fachwerk_*` (= BK-12) mit Lehmgefach-Variante, Steinscheune: `_bruchstein_*` (Vollblock, Ecken/T/Ende) | A |
| SC-03 | Feldscheune offen: `ls_block_pfosten_dach_offen_*`, Remise: `_holztor_remise_3x2` | B |
| SH-01 | Schuppen: `ls_block_schuppen_holz_*`, `_wellblech_hutte_*` (Wand/Dach/Tür), Garage-Schuppen: Blechtor 3×2 klappbar | B |
| SH-02 | Werkzeug-Deko: `ls_block_werkzeugbank_klein_1x1`, `_regal_hoelzer_1x1`, `_rasenmaeher_1x1`, `_schubkarre_1x1`, `_gartengeraete_wand_1x1` | B |
| ST-01 | Stall: `ls_block_stallbox_*` (= BH-07: Kuh, Pferd mit Hochboden, Schwein niedrig, Schaf offen), `_huehnerhaus_2x2` + `_auslauf_zaun_*`, `_futterraufe_1x1`, `_stallgasse_boden` | A |
| HT-01 | Hütte: `ls_block_blockhuette_stamm_*` (Rundstamm-Wand Ecke/T/Ende mit Fugenlehm), `_dach_schindel_steil_*`, `_veranda_*`, `_kamin_stein_1x2`, `_hochsitz_leiter_*`, `_angelsteg_2x4`, `_holzplatz_hackklotz_1x1`, `_raeucherhaken` | **A** |
| HT-02 | Waldarbeiter-Unterstand: `ls_block_unterstand_pfosten_dach_*`, `_holzpolter_2x1`, `_kettensaege_deko`, `_sagebock_2x1` | B |
| RUI-01 | Ruine-Varianten je Typ: eingestürzter First, verfallener Kamin, schiefe Veranda, Dachloch | A |

## 6. Maßprüfung Ausstattung
Ausstattung und Stellflächen nach `MASSPRUEFUNG.md` geprüft (Lord 15.12. 12:03). Pro Raum Maßmarker (Fahrzeug, Hebebühne, Regal, Bett, Bänke …) und Rangierfläche einplanen; Räume < 2,5 m Kantenlänge zusammenlegen. Offene Punkte hier als [Offen] eintragen.

## 7. Varianten und Verfall
Mind. 3 Layout-Varianten nach den Achsen in `VERFALLSSTUFEN.md` (hier konkrete Varianten eintragen, [Offen] solange nicht geplant). Je Layout Verfallsstufen **V0 intakt, V1 leicht, V2 mittel, V3 stark verfallen, V4 halb eingestürzt in Stufen 25/50/75 %** (+ zerstört/völlig zerstört nach Master) mit den Bruch-, Dach-, Decken-, Schutt- und Überwuchsblöcken aus `VERFALLSSTUFEN.md`; Besonderheiten dieses Gebäudes (z. B. Kran, Silo, Becken, Turm, Glasfront) in Abschnitt 5 als Block-Zeilen ergänzen. Fenster/Türen sind eigene Blöcke.
