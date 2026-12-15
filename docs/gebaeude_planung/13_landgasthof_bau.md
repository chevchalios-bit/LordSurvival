# Bau-Blatt 13 – Landgasthof „Zum Goldenen Hirsch“

Plan: `docs/poi_plaene/13_landgasthof_goldener_hirsch.md` · BuildingKind `Inn` (neu, POI-Designer 15.12., Branch g9tovz a2d9e86c) · **einmalig** · 3 Ausprägungen · Gewerbe (Vollblock), Gästezimmer-/Wohnteile nach Musterhaus-Regeln · Regeln: Lampe je Raum, eigene Blöcke, Schilder, großzügig.

## 1. Lore
**[Lore 2.6, bb_14]** Landgasthof Zum Goldenen Hirsch, Dorfplatz 1, Lindenau, 05341-3131; gutbürgerliche Küche, Biergarten, Gästezimmer; „Küche aus der Rabenmark“; Gerüst v_doppelt/holz. Kaltenbacher Pils = Leitmarke (bb_03, Brauerei Plan 34): **Pils-Werbung/Zapfhahn ist lore-konform**. Name nur Lindenau Dorfplatz 1. Hirsch-Emblem aus dem Namen abgeleitet [Plan].

## 2. Raumprogramm und Lampen
| Raum | Maß | Inhalt | Lampe |
|---|---|---|---|
| Gaststube | 8×7 | Tische 1×1/2×1, Stühle, Stammtisch, Theke 4 Module mit Hockern, Zapfanlage (`gasthof_tresen_zapfanlage_3x2` ✓), Kachelofen/Kamin (1×1 Feuerzelle) | Kronleuchter/Pendel, Wandlampen |
| Nebenzimmer | 5×5 | Tisch, Eckbank | 1–2 |
| Saal | 10×8, 5 licht | Stuhlreihen, Bühne 4×2, Theke | 4 Hängeleuchten |
| Küche | 5×5 | Herd 1×1, Spüle, Kühlschrank 1×2 H 2, Arbeitstisch 2×1 | 2 |
| Vorrat/Gäste-WC/Windfang/Flur | | | je 1 |
| Gästezimmer OG ×4 | 4×4 | Doppelbett 2×2, Nachttisch, Schrank 1×2, Stuhl, Waschbecken | je Zimmer 1 Leuchte + Nachttischlampe |
| Etagenbad/WC | 3×3 | Wanne/Dusche, WC | 1 |
| Wirtswohnung | 2 Zimmer + Bad | | je Raum 1 |
| Dachboden | | Truhen | 1 Laterne |
| Biergarten | 14×10 | Kies, Bierbank 2×1, Picknicktisch 3×3, Schirme | Lichterkette (Block), 2 Laternen |
Ausprägungen: Haupthaus längs + Saal hinten · L-Form mit Biergarten im Winkel · Eckhaus am Platz mit Erker.

## 3. Schilder und Billboards
bb_14 Gerüst v_doppelt/holz (Straße Dorfplatz); **Wirtshaus-Ausleger mit goldenem Hirsch** GH-01; Speisekarten-Aushang an der Tür GH-02; Zimmer-frei-Schild GH-03; Bierwerbung „Kaltenbacher Pils · Echt aus der Rabenmark“ (bb_03-Emblem, Emaille) GH-04; Hausnummer „1“; Biergarten-Schild.

## 4. Eigene Blöcke (Pflicht-Einsatz)
Gasthof-Tresen mit Zapfanlage ✓, Brauerei-Fasslager ✓ + Sudkessel ✓ (Deko im Keller/Hof), Balkontür ✓, Fensterladen Holz ✓ + Fensterbänke, Markise ✓, Holzhaustür ✓, Innentür Holz ✓, Scheunentor nein, Hoftor ✓, Holzzaun ✓, Kellertür ✓, Dachfenster ✓, Gaube/Erker (BK-11), Fachwerk (BK-12), Schornstein, Rinnen/Fallrohre/Regentonne, Klima 0–1, Müllcontainer ✓, Briefkasten ✓, Gerüst ✓.

## 5. Fehlliste (Block-Bauer)
| Nr | Block | Hinweis |
|---|---|---|
| GH-01 | `ls_block_wirtshausschild_ausleger_hirsch_2x2` (Schmiedeeisen, Hirsch-Relief, Textur/Modell), `_klein_ohne_emblem` | **A** |
| GH-02 | `ls_block_speisekarte_aushang_kasten_1x1`, `_tafel_kreide_1x1` | A |
| GH-03 | `ls_block_schild_zimmer_frei_1x1`, `_haengeschild_pils_1x1` (Emaille) | A |
| GH-04 | `ls_block_emaille_schild_bier_1x1` (3 Motive) | B |
| GH-05 | `ls_block_gasthof_theke_holz_gerade_1x1`, `_ecke`, `_ende`, `_klappe`, `_zapfhahn_saeule_1x1` | A |
| GH-06 | `ls_block_stammtisch_rund_1x1`, `_stammtisch_schild_1x1`, `_eckbank_2x2`, `_bierbank_2x1`, `_wirtshaus_stuhl_1x1`, `_hocker_1x1` | A |
| GH-07 | `ls_block_kachelofen_2x2` (Feuerzelle 1×1), `_kamin_wirtshaus_2x1`, `_ofenbank_1x1` | A |
| GH-08 | `ls_block_kronleuchter_holz_2x2`, `_haengelampe_gaststube_1x1`, `_wandlampe_fachwerk_1x1`, `_lichterkette_biergarten_3x1` | **A** (Lampenpflicht) |
| GH-09 | `ls_block_saal_buehne_4x2` (+ Vorhang `_buehnenvorhang_4x3`, `_podest_stufe`), `_saal_galerie_geländer_*` | B |
| GH-10 | `ls_block_garderobe_haken_2x1`, `_schirmstaender_1x1`, `_gaestebuch_pult_1x1`, `_rezeption_klein_2x1` | B |
| GH-11 | Zimmer: `ls_block_bett_gasthof_2x2`, `_waschtisch_zimmer_1x1`, `_wandschrank_1x2`, `_zimmertuer_nummer_1x2` (Nummernschild) | A (Möbel-Modelle, Asset-Verteiler) |
| GH-12 | `ls_block_biergarten_bank_tisch_2x1` (Garnitur), `_sonnenschirm_3x3`, `_laterne_pfosten_1x3`, `_kastanie_stamm_deko`, `_zapfhahn_fass_1x1`, `_bierfass_stapel_1x1` | A |
| GH-13 | `ls_block_veranda_holz_*` (Pfosten, Geländer, Dach, Ecke, Ende) = BH-13 teilen | A |
| GH-14 | `ls_block_fachwerk_*` (Gasthaus-Fassade), `_erker_*`, `_gaube_*`, `_vordach_holz_*` | A (= BK-11/12, TKx-04) |
| GH-15 | `ls_block_blumenkasten_fenster_1x1` (verwelkt/Pflanze), `_wandbrunnen_dorfplatz_2x2`, `_dorflinde_stuetzring` | C |
| GH-16 | `ls_block_brunnen_dorfplatz_3x3` (Zielbild Z32, = BH-11-Variante) | B |
| GH-17 | `ls_block_kegelbahn_1x8` (Deko Keller, optional), `ls_block_bierkeller_tuer_2x2` + Fasslager ✓ | C |
| GH-18 | Ruine: eingestürzter Saal, zerbrochener Hirsch-Ausleger, Kaminruine, Biergarten-Zaun nieder | A |

## 6. Maßprüfung Ausstattung
Ausstattung und Stellflächen nach `MASSPRUEFUNG.md` geprüft (Lord 15.12. 12:03). Pro Raum Maßmarker (Fahrzeug, Hebebühne, Regal, Bett, Bänke …) und Rangierfläche einplanen; Räume < 2,5 m Kantenlänge zusammenlegen. Offene Punkte hier als [Offen] eintragen.

## 7. Varianten und Verfall
Mind. 3 Layout-Varianten nach den Achsen in `VERFALLSSTUFEN.md` (hier konkrete Varianten eintragen, [Offen] solange nicht geplant). Je Layout Verfallsstufen **V0 intakt, V1 leicht, V2 mittel, V3 stark verfallen, V4 halb eingestürzt in Stufen 25/50/75 %** (+ zerstört/völlig zerstört nach Master) mit den Bruch-, Dach-, Decken-, Schutt- und Überwuchsblöcken aus `VERFALLSSTUFEN.md`; Besonderheiten dieses Gebäudes (z. B. Kran, Silo, Becken, Turm, Glasfront) in Abschnitt 5 als Block-Zeilen ergänzen. Fenster/Türen sind eigene Blöcke.
