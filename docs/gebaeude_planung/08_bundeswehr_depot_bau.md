# Bau-Blatt 08 – Bundeswehr-Depot Krähenau (verlassen, Sperrgebiet)

Plan: `docs/poi_plaene/08_bundeswehr_depot_kraehenau.md` · `MilitaryBase` (+ `BunkerTop`) · **einmalig**, 3 Ausprägungen · Großbau, Vollblock für Werkstatt/Lager/Fahrzeughalle (Gewerbe/Nutzbauten, Lord 15.12.), Verwaltung/Mannschaft nach Bauer 3 · Lampe je Raum, Schilder, eigene Blöcke.

## Lore und Schilder
**[Lore 5.5, bb_32, 7, 2.9]** Militär-Hotspot Krähenau, Sperrgebiet L312 (Schild „L312 Krähenau 14 km · Depot (gesperrt)“, bb_32 „Sperrgebiet L312 Richtung Depot Krähenau“, Bürgertelefon 05341-1100, Radio Rabenmark 94,7), Polizei-Tafel „Sperrgebiet Krähenau – Betreten verboten“ (Layout Dunkelblau/Silbergrau, Plan 50); Surplus-Laden bezieht Restbestände (Plan 16). Nicht Lore: Inhalt, Untergrund, Gründe – nichts erfinden.
Schilder: bb_32-Gerüst (Zivilschutz & Bundeswehr) an der L312; Sperrgebiet-Schilder am Zaun alle ~10 m DP-01; Torschild „Depot“ + Wachhaus-Schild DP-02; Gebäudenummern-Tafeln DP-03; Warnschilder (Fotografieren verboten, Schusswaffengebrauch) DP-04 [Plan, ohne Lore-Erfindung]; Evakuierungs-Zettel „Sammelpunkt Sportplatz Lindenau → Bahnhof Kaltenbach“ (Lore 2.9) als Streugut.

## Raumprogramm und Lampen
Wachhaus 5×4 (1–2 Lampen + Torlampe), Verwaltung/Mannschaft 24×10 (je Büro/Stube/Küche/Speisesaal/Funkraum/Krankenstube 1–2, Flure alle 4 m), Lagerhallen 2× 22×12 (6–8 Hallenleuchten je), Fahrzeughalle 18×12 (6), Werkstatt/Tankstelle 10×8 (3), Wachturm (Scheinwerfer), Zaunbeleuchtung (Masten alle 15 m, **aus**/defekt), Generatorschuppen. BunkerTop optional (Bunkerstufe nur durch Welt-Designer).

## Eigene Blöcke (Pflicht-Einsatz)
Rolltor 5×4 ✓/3×3 ✓, Bunkertüren ✓ (`bunker_tueren` 4), Bunkertor ✓, Schranke komplett ✓ + Kontrollpunkt-Schlagbaum ✓ + Sperre ✓, Zäune Industrie-Stacheldraht 2 m ✓ (Ecke/Ende/Gerade), Zauntor Maschendraht ✓, NATO-Draht-Rolle ✓, Sandsack/Elektrozaun (Welle 8/11 ✓), Panzer-Schießscharte ✓, Funkmast ✓, Sirene-Mast ✓, Gitterrost/Steg ✓, Stahltreppe ✓ + Käfigleiter ✓, Rohre ✓, Trafo ✓, Klima/Lüftung ✓, Laderampe ✓, Container-Tür ✓, Baustromverteiler ✓, Kanaldeckel ✓, Fallen-Blöcke Welle 11 (nur Verteidigungs-POIs, nicht Depot).

## Fehlliste
| Nr | Block | Hinweis |
|---|---|---|
| DP-01 | `ls_block_schild_sperrgebiet_zaun_2x1` (Emaille/Stahl, 3 Texte, Textur austauschbar) | **A** |
| DP-02 | `ls_block_schild_depot_tor_3x1`, `_wachhaus_schild_1x1` | A |
| DP-03 | `ls_block_gebaeude_nummer_tafel_1x1` | B |
| DP-04 | `ls_block_warnschild_militaer_1x1` (6 Motive) | B |
| DP-05 | `ls_block_wachturm_holz_3x3x9` (Plattform, Dach, Scheinwerfer, Leiter), `_beton_variante`; Scheinwerfer `ls_block_scheinwerfer_mast_1x1` | **A** |
| DP-06 | `ls_block_funkmast_gitter_segment_2x2x4` (✓ `funkmast_segment_1x2` klein), `_abspannseil`, `_antenne_schalen` | B |
| DP-07 | `ls_block_kaserne_stube_doppelstockbett_1x2`, `_spind_militaer_1x2`, `_feldbett_1x2` (= KI-11), `_waffenkammer_gitter_*`, `_waffenschrank_1x2` (✓ Raster `cntGunSafe`) | A |
| DP-08 | `ls_block_lager_palettenregal_hoch_2x1x4`, `_mil_kiste_1x1` (5 Formen, Fab roh Militärkisten → Eigenbau), `_container_20ft_6x2` (= WS-14), `_fass_olive_1x1`, `_kanister_mil_1x1`, `_zeltplane_haufen_2x2`, `_munitionskiste_stapel` | **A** |
| DP-09 | `ls_block_funkraum_tisch_2x1`, `_funkgeraet_rack_1x2`, `_lagekarte_wand_2x1` | B |
| DP-10 | `ls_block_krankenstube_liege_1x2`, `_schrank_med_1x1` | C |
| DP-11 | `ls_block_betonzaun_sockel_*` (Fertigteil-Mauer 2 m, Ecke/Ende/Tor), `_stacheldraht_aufsatz_*` ✓ Industrie, `_panzersperre_2x2` (Meshingun-Fab: Eigenbau-Wunsch), `_betonbarriere_2x1`, `_schlagbaum_wachhaus_*` | **A** |
| DP-12 | Vollblock-Set Mil.: Beton, Betonstahl, Flachdach-Hallen, Tonnendach, Fassade Putz verblasst oliv (BMat-Varianten) | A |
| DP-13 | `ls_block_hallentor_5x4_schiebe_mil` (Tonnendach-Halle Schiebetor), `_garage_unterstand_*` | B |
| DP-14 | `ls_block_tank_boden_2x2` (Erdtank mit Zapfsäule intern), `_generator_schuppen_2x2` | B |
| DP-15 | Fahrzeuge: Mil-Lkw ✓ roh (Sketchfab CC BY `militaer_lkw`, Wrack), Kübel/Pritsche – nur mit Modell | B (Modell) |
| DP-16 | Ruine: durchbrochener Zaun, eingestürzte Halle (Tonnendach-Bögen), schiefer Wachturm, umgestürzter Mast | A |
| DP-17 | BunkerTop (optional): `ls_block_bunker_zugang_schuppen_*`, `_lueftungsschacht_1x2`, Tür Stufe 3/4 ✓ | C (nur bei Zuteilung) |

## 6. Maßprüfung Ausstattung
Ausstattung und Stellflächen nach `MASSPRUEFUNG.md` geprüft (Lord 15.12. 12:03). Pro Raum Maßmarker (Fahrzeug, Hebebühne, Regal, Bett, Bänke …) und Rangierfläche einplanen; Räume < 2,5 m Kantenlänge zusammenlegen. Offene Punkte hier als [Offen] eintragen.

## 7. Varianten und Verfall
Mind. 3 Layout-Varianten nach den Achsen in `VERFALLSSTUFEN.md` (hier konkrete Varianten eintragen, [Offen] solange nicht geplant). Je Layout Verfallsstufen **V0 intakt, V1 leicht, V2 mittel, V3 stark verfallen, V4 halb eingestürzt in Stufen 25/50/75 %** (+ zerstört/völlig zerstört nach Master) mit den Bruch-, Dach-, Decken-, Schutt- und Überwuchsblöcken aus `VERFALLSSTUFEN.md`; Besonderheiten dieses Gebäudes (z. B. Kran, Silo, Becken, Turm, Glasfront) in Abschnitt 5 als Block-Zeilen ergänzen. Fenster/Türen sind eigene Blöcke.
