# Bau-Blatt 05 – Kirche St. Jakob + Gemeindehaus (Kaltenbach)

Plan: `docs/poi_plaene/05_kirche_st_jakob.md` + Nachtrag Phase 4 (Plan 79: Friedhof) · `Church` · **einmalig**, 3 Ausprägungen · öffentliches Gebäude (Vollblock-Hinweis: Regel gilt für Werkstätten/Gewerbe/Nutzbauten; Kirche bleibt Block-Bauweise des Bauers 3 [Offen: Lord]) · Lampe je Raum, Schilder, eigene Blöcke.

## Lore und Schilder
**[Lore 5.2, bb_28 / Phase 4 bb_79]** Kirche St. Jakob, Kirchplatz 1 (Phase 4: St.-Jakobus-Kirche & Stadtfriedhof, Kirchgasse 2, Kulturdenkmal seit 1612, Pfarrbüro 05341-1250 bzw. 2800), Gottesdienst So 10 Uhr, offene Kirche täglich 9–17 Uhr, Gemeindefest; Kirchturm = Aussichtspunkt, Gemeindehaus = Notunterkunft; Gerüst bb_28 **holz**; Violett/Steingrau, Emblem Turm mit Jakobsmuschel. **[Entschieden, Lord 15.12. 09:32 „Jeweils verschieden“]** Es gibt **zwei Kirchen**: (A) **Kirche St. Jakob**, Kirchplatz 1, Pfarrbüro 05341-1250, bb_28 (Holz-Gerüst), Gemeindehaus = Notunterkunft, Kirchturm = Aussichtspunkt; (B) **St.-Jakobus-Kirche & Stadtfriedhof**, Kirchgasse 2, Pfarrbüro 05341/2800, Kulturdenkmal seit 1612, Violett/Steingrau, Jakobsmuschel-Emblem, bb_79, mit Friedhof 30×24, Friedhofsverwaltung, Leichenhalle/Kapelle. Beide **einmalig**, je 3 Ausprägungen, **nie nahe beieinander** (S15; Kirchgasse liegt in Kaltenbach neben dem Marktplatz, Kirchplatz 1 nach Lore ebenfalls Kaltenbach → Stadtplaner: verschiedene Viertel). Die Fehlliste gilt für beide; KI-12 (Friedhof) und KI-05 (Jakobsmuschel) gehören nur zu (B), Feldbetten/Notunterkunft (KI-11) nur zu (A). Bauformen müssen sich sichtbar unterscheiden (A: Turm vorn/seitlich oder Dachreiter, Stil schlicht; B: Denkmalkirche mit Spitzhelm und Maßwerk, Friedhof).
Schilder: bb_28 Holz-Gerüst am Kirchplatz; Gottesdienstzeiten-Aushang KI-01; braunes Hinweisschild „Kirche St. Jakob“ (Lore 7) KI-02; Friedhofstor-Schild KI-03; Pfarrbüro-Schild KI-04; Jakobsmuschel-Emblem Turm (Schriftblock/Relief) KI-05.

## Raumprogramm und Lampen
Kirchenschiff 10×20 (6–7 licht), Chor/Apsis 7×6, Turm 5×5 (18–20 m), Sakristei 4×5, Gemeindehaus 10×8 (Saal 8×6, Teeküche, Pfarrbüro, WC), Friedhof 30×24 (Verwaltung 8×6, Kapelle 10×6).
Lampen: Kirchenschiff 6–8 Kronleuchter/Hängeleuchten + Kerzenständer, Chor 2, Sakristei 1, Turmetagen je 1 Laterne, Gemeindehaus je Raum 1, Friedhofsverwaltung/Kapelle je 1, Außenlaternen am Portal und Friedhofstor. Nichts grell (Kerzenlicht-Anmutung).

## Eigene Blöcke (Pflicht-Einsatz)
Doppeltür 2×2 ✓ (Portal), Spitzbogen-Raster `remaster_spitzbogen_raster` ✓, welle10/13 Kirchen-Blöcke ✓ (laut Katalog „welle13_kirche“, Einzelblöcke nicht gelesen – Bauer prüft), Bunker-/Sicherheitstüren nein, Dachrinnen/Fallrohre, Blitzableiter (Turm), Friedhofsmauer/Zaun ✓ (Holz/Metall/Industrie), Hoftor/Friedhofstor ✓, Außenleuchten, Gerüst bb_28 ✓, Kanaldeckel ✓.

## Fehlliste
| Nr | Block | Hinweis |
|---|---|---|
| KI-01 | `ls_block_aushang_kasten_kirche_1x1` (Holz/Glas, Gottesdienstzeiten Textur) | **A** (= FW-04 Typ) |
| KI-02 | `ls_block_schild_touristisch_braun_1x2` (Wegweiser) | A |
| KI-03 | `ls_block_schild_friedhof_tor_2x1` (Schmiedeeisen) | A |
| KI-04 | `ls_block_schild_pfarrbuero_1x1` | B |
| KI-05 | `ls_block_emblem_jakobsmuschel_relief_2x2` | A |
| KI-06 | Kirchenbau: `ls_block_kirche_spitzbogenfenster_1x3` (Maßwerk, Buntglas-Textur), `_rosette_3x3`, `_portal_spitzbogen_3x4` (Gewände), `_strebepfeiler_1x4`, `_gesims_kirche_*`, `_blendbogen_*` | **A** (Katalog Kirche nur teilweise) |
| KI-07 | Dach: `ls_block_kirchendach_schiefer_*` (Satteldach 45°, First, Ortgang, Kehle), `_turmhelm_spitz_5x5x8` (Segment-Block), `_zeltdach_turm`, `_dachreiter_2x2` | A |
| KI-08 | Turm: `ls_block_turm_glockenstuhl_3x3`, `_schallluke_1x2`, `_glocke_1x2` (animiert, läutet nur Zustand intakt?), `_turmuhr_2x2` (Zifferblatt, stehengeblieben), `_wendeltreppe_3x3` (Katalog Basis prüfen), `_plattform_bruestung_*` | A |
| KI-09 | Innen: `ls_block_kirchenbank_3x1` (Reihe, Fensterseite/Gang), `_altar_2x1`, `_taufstein_1x1`, `_kanzel_1x2`, `_orgel_prospekt_3x2`, `_empore_*`, `_kerzenstaender_1x1` (3 Höhen), `_opferstock_1x1`, `_beichtstuhl_1x2`, `_gesangbuchregal_1x1`, `_ewiges_licht_1x1` | **A** |
| KI-10 | `ls_block_gewoelbe_rippe_*` (Kreuzrippen, Schlussstein; Ecke/Gerade/T) | B |
| KI-11 | Gemeindehaus: `ls_block_feldbett_1x2` (Notunterkunft), `_decken_stapel_1x1`, `_wasserkanister_stapel_1x1`, `_klapptisch_2x1`, `_kleiderspende_haufen_2x1` | A |
| KI-12 | Friedhof: `ls_block_grabstein_*` (6 Formen: Kreuz, Stele, Liegestein, Engel, Kindergrab, Urnenwand), `_grabeinfassung_2x1`, `_grablicht_1x1`, `_gießkannen_station_1x1`, `_friedhofsmauer_*` (Stein, Ecke/Ende/Tor), `_wegkreuz_1x3`, `_leichenhalle_tuer_1x2`, `_aussegnungshalle_*` | **A** |
| KI-13 | Kirchplatz: `ls_block_kopfsteinpflaster_rand_*` (Randeinfassung), `_brunnen_platz` (= GH-16), `_bank_stein_2x1`, `_linde_baumscheibe` | B |
| KI-14 | Notunterkunft-Variante: Zustand „Gemeindehaus als Notunterkunft“ Streugut-Set | B |
| KI-15 | Ruine: Kirchenruine mit Friedhof (Z33): Mauerreste Spitzbogen, Turmstumpf, eingestürzter Dachstuhl (Holzbinder), Glasscherben-Decals | **A** |

## 6. Maßprüfung Ausstattung
Ausstattung und Stellflächen nach `MASSPRUEFUNG.md` geprüft (Lord 15.12. 12:03). Pro Raum Maßmarker (Fahrzeug, Hebebühne, Regal, Bett, Bänke …) und Rangierfläche einplanen; Räume < 2,5 m Kantenlänge zusammenlegen. Offene Punkte hier als [Offen] eintragen.

## 7. Varianten und Verfall
Mind. 3 Layout-Varianten nach den Achsen in `VERFALLSSTUFEN.md` (hier konkrete Varianten eintragen, [Offen] solange nicht geplant). Je Layout Verfallsstufen **V0 intakt, V1 leicht, V2 mittel, V3 stark verfallen, V4 halb eingestürzt in Stufen 25/50/75 %** (+ zerstört/völlig zerstört nach Master) mit den Bruch-, Dach-, Decken-, Schutt- und Überwuchsblöcken aus `VERFALLSSTUFEN.md`; Besonderheiten dieses Gebäudes (z. B. Kran, Silo, Becken, Turm, Glasfront) in Abschnitt 5 als Block-Zeilen ergänzen. Fenster/Türen sind eigene Blöcke.
