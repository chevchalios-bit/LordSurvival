
# Bau-Blatt 39 – Freibad Birkenheim und Hotel Waldblick & Tagungszentrum

Plan: `docs/poi_plaene/39_freibad_und_hotel_birkenheim.md` · einmalig; BuildingKinds Bad/Hotel [Offen: POI-Designer]. Regeln: alle Gebäude Vollblock (Lord 15.12.), Lampe je Raum, Schild nach Lore, eigene Blöcke vor Fab (Möbel: Fab, lokal), Zustände/Varianten nach FEHLLISTE_MASTER §7, nichts erfinden ([Lore]/[Plan]/[Offen]). Hotel nie nahe 62 Waldhotel (S15).

## 1. Lore
**[Lore 2.8, 7, 8, bb_39]** Freibad Birkenheim (Sommer 3,50 €); Hotel Waldblick & Tagungszentrum, Am Waldrand 1, 05341-6400, Restaurant, Konferenzräume, „Urlaub in der Rabenmark“, braunes Hinweisschild.

## 2. Aufbau
**Freibad:** Becken 25×12 (leer/halb, Wasser nur Textur), Kinderbecken, Umkleide 12×6, Kasse 4×4, Sprungturm 3 m, Kiosk 5×4, Liegewiese, Zaun. **Hotel:** Hotelbau 22×12, 3 Geschosse (EG Lobby/Restaurant/Küche, OG Zimmer 4×5 mit Bad + Flur, Treppenhaus, Aufzug), Tagungsflügel 12×8 mit Saal, Terrasse zum Wald, Parkplatz. Lampen: Zimmer (Decke + Nachttisch), Flure, Lobby Kronleuchter, Becken-Flutlicht.

## 3. Schilder
bb_39 Tafel, Hotelschild WB-01 „Hotel Waldblick“, braunes Wegweiserschild, Zimmernummern WB-02, Fluchtweg-Schilder, Freibad-Eingang FB-01 „Freibad Birkenheim · Sommer 3,50 €“, Beckenregeln-Tafel, Kiosk-Schild.

## 4. Eigene Blöcke
Beckenrand/Beckenwand, Sprungturm, Leiter, Rutsche, Umkleidekabine, Spinde, Zimmertür mit Nummer (Clips), Hotelbett-Set (Fab), Rezeptionstheke, Aufzug, Terrassenset, Rinnen, Balkone.

## 5. Fehlliste
| Nr | Block | Prio |
|---|---|---|
| FB-01 | `ls_block_schild_freibad_eingang_*`, `_beckenregeln_tafel_*`, `_kiosk_schild_*`, `_hotel_schild_2x1`, `_zimmernummer_1x1` | **A** |
| FB-02 | `ls_block_becken_rand_*`, `_becken_wand_*`, `_becken_boden_*` (leer/Brackwasser/Algen), `_leiter_becken_*`, `_sprungturm_3m_*`, `_sprungbrett_*`, `_rutsche_*` | **A** |
| FB-03 | `ls_block_umkleide_kabine_*`, `_spind_reihe_*`, `_kasse_bad_*`, `_drehkreuz_*`, `_liegestuhl_*`, `_rettungsstuhl_*` | A |
| FB-04 | `ls_block_hotel_zimmertuer_1x2` (Clip, 3 Nummern per Textur), `_rezeption_theke_*`, `_aufzug_hotel_2x2`, `_kronleuchter_*`, `_gepaeckwagen_*` | A |
| FB-05 | `ls_block_tagungssaal_buehne_*`, `_stuhlreihe_*`, `_beamer_wand_*`, `_terrasse_wald_*` | B |
| FB-06 | Ruinen | A |

## 6. Maßprüfung Ausstattung
Ausstattung und Stellflächen nach `MASSPRUEFUNG.md` geprüft (Lord 15.12. 12:03). Pro Raum Maßmarker (Fahrzeug, Hebebühne, Regal, Bett, Bänke …) und Rangierfläche einplanen; Räume < 2,5 m Kantenlänge zusammenlegen. Offene Punkte hier als [Offen] eintragen.

## 7. Varianten und Verfall
Mind. 3 Layout-Varianten nach den Achsen in `VERFALLSSTUFEN.md` (hier konkrete Varianten eintragen, [Offen] solange nicht geplant). Je Layout Verfallsstufen **V0 intakt, V1 leicht, V2 mittel, V3 stark verfallen, V4 halb eingestürzt in Stufen 25/50/75 %** (+ zerstört/völlig zerstört nach Master) mit den Bruch-, Dach-, Decken-, Schutt- und Überwuchsblöcken aus `VERFALLSSTUFEN.md`; Besonderheiten dieses Gebäudes (z. B. Kran, Silo, Becken, Turm, Glasfront) in Abschnitt 5 als Block-Zeilen ergänzen. Fenster/Türen sind eigene Blöcke.
