# Bau-Blatt 04 – Freiwillige Feuerwehr, Gerätehaus (Typ Feuerwehr)

Plan: `docs/poi_plaene/04_feuerwehr_lindenau.md` (V1–V5 dort) · `BuildingKind.FireStation` · wiederholbar (S19 c; Hauptwache Kaltenbach = Plan 51, einmalig) · Großbau, Vollblock (Gewerbe/öffentlich). Hinweis Leistung (Plan 04 Abs. 6): Möbelmodelle MultiMesh+LOD, Liste P früh.

## 1. Lore
**[Lore 5.5, bb_29, bb_57]** Freiwillige Feuerwehr Landkreis Rabenmark, Gerätehaus Lindenau (V1, Lore-Ort). Übungsabend **donnerstags 19 Uhr**, Jugendfeuerwehr, „Retten · Löschen · Bergen · Schützen“, Notruf 112, Funk „Florian Rabenmark“, „Freiwillige Feuerwehr – Mach mit!“, Kennzeichen RBM-FW, Emblem Helm vor Flammen mit gekreuzten Äxten. Gerüst bb_29 **standard**. Weitere Wachen: Kaltenbach, Birkenheim, Aschendorf, Krähenau (V2–V5 [Plan]); Name „Freiwillige Feuerwehr <Ort>“ (Lore-konform).

## 2. Raumprogramm und Lampen (Vollblock; Halle 4 licht +1, besser 5 licht für Tor 4×4/5×4)
| Raum | Maß innen (Richtwert) | Inhalt | Lampe |
|---|---|---|---|
| Fahrzeughalle | 12×14 | 2 Stellplätze (je 4×7 inkl. Gang), Schlauchregale, Spinde, Werkbank 2×2×1, Atemschutz-Wand, Fässer, Absauganlage Abgas | 6 Hallenleuchten, Notlicht über Toren |
| Umkleide | 6×4 | Spinde 1×2 (Reihe 1,00), Bank, Stiefelregal | 2 |
| Atemschutzwerkstatt | 4×4 | Werkbank, Prüfgerät, Regal 2×2×1 | 1–2 |
| Werkzeuglager | 4×4 | Regale | 1 |
| Teeküche | 3×3 | Küchenzeile 1,00-Module, Kühlschrank | 1 |
| WC/Dusche | 3×3 | WC, Waschtisch, Duschzelle (Fliese) | 1 je Raum |
| Schulungsraum (OG) | 8×6 | Tische 2×1 in Reihen, Stühle, Tafel „Übungsabend Donnerstag 19 Uhr“ | 3 |
| Jugendraum (OG) | 5×5 | Sofa, Tisch, Kicker (Deko), Plakat | 2 |
| Büro (OG) | 4×4 | Schreibtisch 2×1, Aktenschrank, Funktisch | 1 + Tischlampe |
| Treppenhaus | 2+2 U-Lauf mit Podest | Brüstung | 1 je Etage |
| Schlauchturm | 3×3 innen 1×1 Rest | Schlauchaufzug, Leiter | 1 |
Variationen: Lage Spinde (vor/hinter Halle), Turmposition (Ecke/Mitte/Hof), Anzahl Tore (1–2), Schulung im OG oder Anbau (V4), Altbau mit Trockenturm (V5).

## 3. Schilder und Billboards
bb_29 Gerüst standard an der Straße (Lore-Ort) / generisch; Giebel-Emblem (Helm/Flammen/Äxte) FW-01; Fassadenschild „Freiwillige Feuerwehr <Ort>“ FW-02; Torkennzeichnung „Einfahrt freihalten“ FW-03; Hausnummer; Aushangkasten (Übungsabend) FW-04; Hydrantenschild FW-05.

## 4. Eigene Blöcke (Pflicht-Einsatz)
Rolltor 3×3/5×4 ✓ (Halle, je Variante 1–2), Hallentor Feuerwehr 3×3/4×4/5×4 (SET-Analyse listet „Hallentor Feuerwehr 3×3“ – Klärung ob ✓), Stahltür 1×2 ✓, Bunker-/Sicherheitstüren nicht, Rollladen ✓, Schiebetür nicht, Klima in Gruppen (Flachdach) ✓, Lüftungshaube ✓, Solarpanel ✓ (Teil), Blitzableiter (Basis/Block-Designer), Antennen/Sat (Fab roh), Funkmast-Segment ✓ (Antennenmast V2), Ablaufrinne ✓ (Torvorzone), Hof-Metallzaun + Hoftor ✓, Fahnenmast (fehlt), Käfigleiter ✓ (Schlauchturm), Gitterrost-Steg ✓, Stahltreppe Industrie ✓ + Geländer ✓ (Schlauchturm), Wartungsklappe ✓, Dachrinnen + Fallrohre, Sirene-Mast ✓ (`sirene_mast_1x2`), Kanaldeckel ✓, Müllcontainer ✓, Gerüst bb_29 ✓.

## 5. Fehlliste (Block-Bauer) – Prio B, wenn nicht A
| Nr | Block | Maß | Hinweis |
|---|---|---|---|
| FW-01 | `ls_block_emblem_feuerwehr_giebel_2x2` (Helm/Flammen/Äxte, Reliefschild) | 2×2×0,2 | **A** |
| FW-02 | `ls_block_schild_fassade_wache_3x1` (Textur austauschbar) | | **A** (= WS-15 Typ, ggf. gleiche Basis) |
| FW-03 | `ls_block_schild_ausfahrt_freihalten_1x1`, `_blinklicht_aussen_1x1` (Ausfahrtampel) | | B |
| FW-04 | `ls_block_aushangkasten_1x1` (Holz/Glas, Dienstplan-Textur) | | A |
| FW-05 | `ls_block_hydrant_schild_1x1`, `ls_block_hydrant_unter_1x1`, `_ober_1x2` | | B (Prop nur freigegeben, `fire_hydrant` roh) |
| FW-06 | `ls_block_hallentor_feuerwehr_4x4` und `_5x4` (Sektional/Rollen, Glasband, animiert) + `_zarge` | | **A** (nur 3×3 laut SET-Analyse) |
| FW-07 | `ls_block_schlauchturm_segment_3x3x4` (Ziegel/Beton), `_haube_3x3`, `_schlauchaufzug_innen_1x3`, `_leiter_innen` | | **A** (Plan nennt Turm ca. 12 hoch) |
| FW-08 | `ls_block_feuerwehr_spind_reihe_1x2` (Reihe 1,00) + `_bank_umkleide_2x1`, `_stiefel_regal_1x1` | | A |
| FW-09 | `ls_block_atemschutz_wandschrank_2x1`, `_pruefgeraet_werkbank_2x1`, `_flaschen_rack_2x1` | | B |
| FW-10 | `ls_block_schlauch_regal_2x2`, `_schlauchtrommel_wand_1x1`, `_schlauchrolle_boden_1x1` (gerollt/ausgelegt) | | A |
| FW-11 | `ls_block_feuerwehr_werkzeug_wand_2x2` (Äxte, Halligan, Leitern-Haken), `_leiter_dach_ausziehbar_1x6`, `_leiter_wand_halter_1x4` | | B |
| FW-12 | `ls_block_funktisch_leitstelle_2x1`, `_funkgeraet_1x1`, `_alarm_leuchte_1x1`, `_alarmglocke_wand_1x1` | | B |
| FW-13 | `ls_block_absauganlage_abgas_schiene_1x6` (Deckenschiene mit Schlauch) | | B |
| FW-14 | `ls_block_fahnenmast_1x6` + Fahne (zerfetzt), `ls_block_vordach_stahl_*` ✓ aus P1 | | B |
| FW-15 | `ls_block_uebungswand_kletter_3x3`, `_uebungs_gerüst_turm_2x2x6` (Hof), `_wasserbecken_loesch_2x2` | | B (Übungsfläche, Jugendfeuerwehr) |
| FW-16 | `ls_block_schulung_tafel_gross_2x1`, `_beamer_decke_1x1`, `_stuhl_reihe_1x1`, `_tisch_schule_2x1` | | B |
| FW-17 | `ls_block_jugendraum_kicker_1x2`, `_sofa_alt_2x1`, `_plakat_jugendfeuerwehr_1x1` | | C |
| FW-18 | Fahrzeug: Löschfahrzeug (ca. 2,55×3,3? **laut Plan; echt 2,55 breit × ~7 lang**), Mannschaftswagen, Drehleiter-Wrack | echte Maße (Plan nennt 2,55×3,3 m, Löschfahrzeug real ca. 2,5 m breit × 7–8 m lang → Plan-Wert prüfen) | Modelle: Roh `Fire_Truck` ✓ (KATALOG 8.12.); Plan 04: keine Platzhalter → Stellfläche markiert; B |
| FW-19 | Ruine-/Zerstört-Varianten: eingestürzte Halle, verklemmtes Tor, Turmstumpf | | Zustände, A |
| FW-20 | `ls_block_stellplatz_markierung_halle` (Gelb-Schwarz-Streifen, Boden Decal) | Decal | B |
| FW-21 | `ls_block_fassade_klinker_*` (Vollblock, Ziegelrot, Ecken/T/Ende), `_putz_*`, `_sockel_*` | | **A** (Vollblock-Pflicht) |
| FW-22 | `ls_block_dach_flach_attika_*` (✓ `dach_attika_k1`), `ls_block_oberlicht_lichtband_2x1` (WS-06) | | Halle Flachdach |

## 6. Maßprüfung Ausstattung
Ausstattung und Stellflächen nach `MASSPRUEFUNG.md` geprüft (Lord 15.12. 12:03). Pro Raum Maßmarker (Fahrzeug, Hebebühne, Regal, Bett, Bänke …) und Rangierfläche einplanen; Räume < 2,5 m Kantenlänge zusammenlegen. Offene Punkte hier als [Offen] eintragen.

## 7. Varianten und Verfall
Mind. 3 Layout-Varianten nach den Achsen in `VERFALLSSTUFEN.md` (hier konkrete Varianten eintragen, [Offen] solange nicht geplant). Je Layout Verfallsstufen **V0 intakt, V1 leicht, V2 mittel, V3 stark verfallen, V4 halb eingestürzt in Stufen 25/50/75 %** (+ zerstört/völlig zerstört nach Master) mit den Bruch-, Dach-, Decken-, Schutt- und Überwuchsblöcken aus `VERFALLSSTUFEN.md`; Besonderheiten dieses Gebäudes (z. B. Kran, Silo, Becken, Turm, Glasfront) in Abschnitt 5 als Block-Zeilen ergänzen. Fenster/Türen sind eigene Blöcke.
