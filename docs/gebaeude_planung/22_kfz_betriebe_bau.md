# Bau-Blatt 22 – Kfz-Betriebe (Kolben & Co., Reifen Bauer, Abschleppdienst Krause, Benzinhof)

Plan: `docs/poi_plaene/22_kfz_betriebe.md` · je Betrieb **einmalig**, je 3 Ausprägungen · Vollblock (Gewerbe) · Regeln: Lampe je Raum, eigene Blöcke, Schild/Billboard, großzügig. Gemeinsame Basis mit Werkstatt (Blatt 06) und Tankstelle (Blatt 01): dort stehende Fehllisten WS-/WSx-/TK-/TKx-Blöcke gelten mit.

## Lore und Schilder
- **Kolben & Co.**, Kaltenbach [Lore 2.3, bb_01 „Ihr Kfz-Meister in der Rabenmark“]: Motoren, Ersatzteile, Werkstattbedarf. Gerüst laut Lore-Tabelle prüfen. Kolben-Emblem [Plan] als Reliefschild KZ-01. Konkurrenz: Rudi (Plan 06), Böhmer (Plan 12). Teile-Kartons „Kolben & Co.“ erscheinen auch in Rudis Teilelager.
- **Reifen Bauer**, Aschendorf [Lore 2.7]: Reifenwechsel & Einlagerung. Schild RB-01 (Reifenmotiv, Gummi-schwarz/gelb verblasst).
- **Abschleppdienst Krause**, Kaltenbach, 05341-1919, **24 h** [Lore 2.7]: Schild „24 h“ + Telefonnummer-Tafel KR-01, Krause-Schild am Tor.
- **Benzinhof**, Aschendorf [Lore 2.7]: Tankstelle + Waschstraße, **keine Preise** (Lore nennt keine). Bauform = Landtank V1 (Waschhalle), Marke Benzinhof (S23 e: Kiosk mit Werkstattbox). Pylon ohne Zahlen (TK-01).

## Raumprogramm und Lampen
| Betrieb | Räume | Lampen |
|---|---|---|
| Kolben & Co. | Halle 12×9 (Tor 4×3, Bühne, Motorenregal, Werkbank 2×2, Ölfässer), Teilehandel 8×7 (Theke, Regalreihen Motoren/Teile/Werkstattbedarf), Lager 6×6, Büro 4×4 | Halle 4, Laden 4, Lager 2, Büro 2 |
| Reifen Bauer | Halle 10×8 (2 Hebestellplätze, Tor 4×3), Reifenlager (Stapel 1×1, Regale 1×2×2), Annahme 4×4 | Halle 4, Lager 2, Annahme 2 |
| Abschleppdienst | Halle 10×8 (Tor 5×3), Büro 4×4 mit Funk/Telefon, Unterstand 8×5, Stellfläche Abschleppwagen | Halle 3, Büro 2, Unterstand 2 (Nachtbetrieb) |
| Benzinhof | wie Blatt 01 V1, Shop 9×7, Waschstraße 6×14, Vordach 2 Inseln, Technikraum | siehe Blatt 01 |

## Eigene Blöcke (Pflicht-Einsatz)
Rolltor 3×3/5×4 ✓, Schiebetor Werkstatt ✓, Sektional-/Schwingtor ✓, Stahltür ✓, Hebebühne 3×2 ✓, Prüfgrube ✓, Reifenregal ✓ (Reifen Bauer: viele), Werkbank-Rollschrank ✓, Ablaufrinne ✓, Hoftor + Hof-Metallzaun ✓, Klima ✓, Lüftung ✓, Oberlicht-Klappe ✓, Solar ✓, Müllcontainer ✓, Rinnen/Fallrohre, Leitplanke ✓, Gerüst bb_01 ✓, Schranke komplett 4×1 ✓ (Krause-Hof), Lorenbahn nein, Zapfsäule ✓ (Benzinhof).

## Fehlliste (zusätzlich zu WS/WSx/TK/TKx)
| Nr | Block | Hinweis |
|---|---|---|
| KZ-01 | `ls_block_emblem_kolben_relief_2x2` (Kolbenpaar/Zylinder, Reliefschild) + `_schild_ausleger_teile_2x1` | **A** |
| KZ-02 | `ls_block_motorenregal_2x2` (Motoren auf Paletten, 3 Füllungen), `_motor_auf_staender_1x1`, `_getriebe_stapel_1x1` | **A** (Kolben & Co.) |
| KZ-03 | `ls_block_teile_theke_gerade_1x1`, `_ecke`, `_ende`, `_katalog_pult_1x1`, `_teile_schubladenschrank_1x2` | A (Reihe 1,00) |
| KZ-04 | `ls_block_teileregal_hoch_2x1x3` (Gabelstapler-Regal), `_kleinteile_regal_1x2` | B |
| RB-01 | `ls_block_schild_reifen_bauer_2x1` (Textur) | **A** |
| RB-02 | `ls_block_reifenstapel_1x1` (4 Höhen), `_reifenwand_2x2`, `_reifen_rack_wand_3x2`, `_felgen_stapel_1x1`, `_reifen_rutsche_1x1` | **A** |
| RB-03 | `ls_block_reifen_montiermaschine_1x1`, `_wuchtmaschine_1x1` (= WSx-05), `_reifen_pruefbecken_1x1`, `_wagenheber_2x1` | A |
| RB-04 | `ls_block_reifenlager_container_6x2` (= WS-14), `_ueberdachung_wellblech_*` (P1) | B |
| KR-01 | `ls_block_schild_abschleppdienst_24h_2x1` + `_telefon_tafel_1x1` | **A** |
| KR-02 | `ls_block_abschlepp_stellflaeche_markierung`, `_winde_wand_1x1`, `_ketten_haken_wand_1x1`, `_schluesselkasten_wand_1x1`, `_funkgeraet_tisch_1x1`, `_notrufliste_aushang_1x1` | B |
| KR-03 | Abschleppwagen/Schrottplatz-Wracks (Modell fehlt; `ZIS_42`/Pickup roh), `ls_block_wrack_stapel_2x3` (Platzhalterfrei: nur aus echten Modellen) | B |
| KR-04 | `ls_block_schrottplatz_zaun_hoch_*` (Wellblech 3 m, = WS-05 hoch), `_presse_kfz_2x3` (V3 Gehöft) | B |
| BZ-01…n | Siehe TK-01–17 und TKx-01–25 (Benzinhof nutzt Landtank-V1-Satz) | |
| KB-01 | Ruine-Varianten Kolben/Reifen/Krause: eingestürzte Halle, umgestürzte Reifenstapel (Stapel-Physik), verbogene Schranke | A |

## 6. Maßprüfung Ausstattung
Ausstattung und Stellflächen nach `MASSPRUEFUNG.md` geprüft (Lord 15.12. 12:03). Pro Raum Maßmarker (Fahrzeug, Hebebühne, Regal, Bett, Bänke …) und Rangierfläche einplanen; Räume < 2,5 m Kantenlänge zusammenlegen. Offene Punkte hier als [Offen] eintragen.

## 7. Varianten und Verfall
Mind. 3 Layout-Varianten nach den Achsen in `VERFALLSSTUFEN.md` (hier konkrete Varianten eintragen, [Offen] solange nicht geplant). Je Layout Verfallsstufen **V0 intakt, V1 leicht, V2 mittel, V3 stark verfallen, V4 halb eingestürzt in Stufen 25/50/75 %** (+ zerstört/völlig zerstört nach Master) mit den Bruch-, Dach-, Decken-, Schutt- und Überwuchsblöcken aus `VERFALLSSTUFEN.md`; Besonderheiten dieses Gebäudes (z. B. Kran, Silo, Becken, Turm, Glasfront) in Abschnitt 5 als Block-Zeilen ergänzen. Fenster/Türen sind eigene Blöcke.
