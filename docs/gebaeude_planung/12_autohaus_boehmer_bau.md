# Bau-Blatt 12 – Autohaus Böhmer (Kaltenbach-Süd, B47)

Plan: `docs/poi_plaene/12_autohaus_boehmer.md` · `Shop` (Showroom) + `Workshop` + Lager · **einmalig**, 3 Ausprägungen · Vollblock (Gewerbe) · Regeln: Lampe je Raum, eigene Blöcke vor Fab (nur AAA-Ausnahme), Schild/Billboard, großzügig. Werkstattteil = Blatt 06/WS/WSx-Familie.

## Lore und Schilder
**[Lore 8, bb_33]** Autohaus Böhmer – Rabenmark, B47 Kaltenbach-Süd, 05341-4747; Leitmarke; seit 1968; Inhaber Karl Böhmer; Hauptsponsor FC Rabenmark; „Ihr Autohaus in der Rabenmark“; Gerüst **monopol**. Nicht neben Autohaus Seidel (21), Autohaus Rabenmark (78) oder Rudi (06) (S15).
Schilder: bb_33 auf `geruest_monopol`/`bb_block_stahl_monopol` (+Kreuz) an der B47 (hoch, 8–10 m); Pylon „Autohaus Böhmer · seit 1968“ AB-01; Fassadenschriftzug (Dachbuchstaben ZP-08-Typ); Sponsoren-Banner „FC Rabenmark“ (Schildtext, nur Banner, nichts erweitern) AB-02; Flaggenmasten AB-03; Probefahrt-/Service-Schilder.

## Raumprogramm und Lampen (Vollblock, Showroom 5 licht)
| Raum | Maß innen | Inhalt | Lampe |
|---|---|---|---|
| Showroom | 22×12 | 4 Podeste 3×6 (**Fahrzeug nur mit Modell**), Beratungstische 2×1 + Stühle, Empfangstheke Reihe 1,00, Prospektständer, Kaffeeecke, Kundentoilette, Büro | Glasfront; 10–14 Strahler/Deckenleuchten, Pylon, Tischlampen |
| Verwaltung OG | 22×4 | Büros, Besprechungsraum, Finanzierung | je Raum 1–2 |
| Werkstatthalle | 18×12 | 3 Bühnen-/Grubenplätze, Werkbänke, Tore 5×3 ×3 (+Rolltor), Reifenlager, Öl, Kompressor, Teileausgabe | 8–10 Hallenleuchten |
| Ersatzteillager | 10×8 | Regalreihen 1×2×2, Batterien, Reifen, Büro | 4–6 |
| Waschhalle klein | 4×7 | Portalwäsche, Tore 4×3 | 2 |
Ausprägungen: parallel zur B47 · L-Form · Eckgrundstück mit zwei Glasfronten.

## Eigene Blöcke (Pflicht-Einsatz)
Rolltor 3×3/5×4 ✓, Werkstatt-Schiebetor ✓, Sektional-/Schwingtor ✓, Schiebetür automatisch ✓, Laden-Schaufenster ✓, Sicherheits-Rollladen ✓, Hebebühne ✓, Prüfgrube ✓, Reifenregal ✓, Werkbank-Rollschrank ✓, Ablaufrinne ✓, Klima-Gruppen ✓, Lüftung ✓, Solar ✓, Oberlicht-Klappe ✓, Laderampe ✓, Leitplanke ✓, Straßenlaterne ✓, Parkschein nein, Zaun/Hoftor ✓, Gerüst monopol ✓, Fliese ✓ (WC), Vordach P1, Rinnen/Fallrohre.

## Fehlliste (zusätzlich zu WS/WSx/TK/TKx/KZ/SM)
| Nr | Block | Hinweis |
|---|---|---|
| AB-01 | `ls_block_pylon_autohaus_1x10` (Stahl, Schriftkasten, Textur austauschbar) | **A** |
| AB-02 | `ls_block_banner_sponsor_3x1` (Zaun-/Fassadenbanner, verblasst) | A |
| AB-03 | `ls_block_flaggenmast_1x8` + Flagge (zerfetzt) (= FW-14) | A |
| AB-04 | `ls_block_glasfassade_showroom_*` (Pfosten-Riegel 3×4, Ecke, Tür, Ende, Sockel; Glas intakt/gesprungen/zerbrochen) | **A** (Hauptmerkmal) |
| AB-05 | `ls_block_showroom_podest_3x6` (rund/eckig, Beleuchtung), `_drehteller_4x4` | A |
| AB-06 | `ls_block_showroom_beratungstisch_2x1`, `_empfang_theke_gerade_1x1`/`_ecke`/`_ende`, `_schluesselbrett_wand_2x1`, `_prospektstaender_1x1` | A |
| AB-07 | `ls_block_showroom_decke_spot_*`, `_leuchtband` (SM-10 teilen) | A |
| AB-08 | `ls_block_werkstatt_bruecke_tor_5x3_rolltor` (✓ 5×4: prüfen, ob 5×3 nötig) | B |
| AB-09 | `ls_block_waschportal_pkw_4x4` (= TK-04 Variante) | B |
| AB-10 | `ls_block_teile_ausgabe_theke_2x1`, `_batterien_regal_1x2`, `_oel_regal_2x1`, `_pneumatik_wand` | B |
| AB-11 | `ls_block_vorfuehrplatz_*`: Absperrkette, Poller, Bodenmarkierung Decals, `_preisschild_auto_1x1` (Windschutzscheibe-Aufsteller, Textur austauschbar) | B |
| AB-12 | `ls_block_autohaus_vordach_stahl_6x2` (P1 Variante breit) | A |
| AB-13 | Fahrzeuge: **Showroom-/Gebrauchtwagen-Modelle fehlen** (Limousine, Kombi, Kleinwagen, Pickup ✓ roh) → Fab/Fremd nur mit Begründung AAA-Eigenbau nicht machbar | A (Modell) |
| AB-14 | Ruine: Glasfront zerbrochen (Scherben-Decal + Rahmenreste), eingestürzte Werkstattdecke, umgestürzter Pylon | A |

## 6. Maßprüfung Ausstattung
Ausstattung und Stellflächen nach `MASSPRUEFUNG.md` geprüft (Lord 15.12. 12:03). Pro Raum Maßmarker (Fahrzeug, Hebebühne, Regal, Bett, Bänke …) und Rangierfläche einplanen; Räume < 2,5 m Kantenlänge zusammenlegen. Offene Punkte hier als [Offen] eintragen.

## 7. Varianten und Verfall
Mind. 3 Layout-Varianten nach den Achsen in `VERFALLSSTUFEN.md` (hier konkrete Varianten eintragen, [Offen] solange nicht geplant). Je Layout Verfallsstufen **V0 intakt, V1 leicht, V2 mittel, V3 stark verfallen, V4 halb eingestürzt in Stufen 25/50/75 %** (+ zerstört/völlig zerstört nach Master) mit den Bruch-, Dach-, Decken-, Schutt- und Überwuchsblöcken aus `VERFALLSSTUFEN.md`; Besonderheiten dieses Gebäudes (z. B. Kran, Silo, Becken, Turm, Glasfront) in Abschnitt 5 als Block-Zeilen ergänzen. Fenster/Türen sind eigene Blöcke.
