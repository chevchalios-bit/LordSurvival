# Zielliste Tankstelle + Werkstatt (Block-Bauer), Stand 15.12.2026 18:55
Auftrag Lord 15.12. 18:52: alle Blöcke für Tankstelle (Plan 01 Landtank, S23) und Werkstatt (Plan 06 Rudis Werkstatt) bis Do 17.12. auf 9/10, je Familie 4–5 Varianten, ≥3 Zustände, danach Musterhaus-Test (Mega-Prompt v1.3).
Quellen: `docs/gebaeude_planung/FEHLLISTE_01_landtank.md`, `FEHLLISTE_06_rudis_werkstatt.md`, `FEHLLISTE_FAMILIEN.md`. Ist-Note: „9“ nur wo ich selbst geprüft habe, sonst „im Katalog, Note offen“ (nicht neu bewertet) oder „fehlt“.
Quellenprüfung je Familie: erst vorhandene Quellen (Fab-Bibliothek `_quellen\texturen\fab_gratis`, `_realistische_props`, BlenderKit top100, ambientCG/Poly Haven, 7-Days-Daten), Eigenbau nur wo nichts passt.

| Familie | Fehlliste | Prio | Ist-Stand im Katalog | Ist-Note | Plan / Quelle |
|---|---|---|---|---|---|
| Wand-Vollblock-Set (Putz, Klinker, Beton, Fliese, Holz, Wellblech) | TKx-22, WSx | A | Klinker/Beton/Fliese/Putz grau+ocker registriert (Zustände ×4, Formen ×5); Holz, Wellblech zurückgezogen | Klinker, Beton, Fliese, Putz 9; Holz, Wellblech 8,5 | Holz/Wellblech auf 9, Klinker auf Bricks097/060/113A |
| Vordach (Stahl, Wellblech, Holz, Träger, Stütze) | TK-02, WS-01/02, TKx-03/04 | A | 36 `vordach`-Teile (Einbauleuchte, Glas …) | Note offen | Prüfen, Lücken (Wellblech gerade/ecke/ende, Stahlstütze, Träger) bauen |
| Vordach-Einbauleuchte, Hallenleuchte, Wandleuchte | TK-03, WS-10/11, TK-12 | A | Einbauleuchte ✓, Hallenleuchte hängend ✓, Wandleuchten teils | Leuchten 8 (Nacharbeitliste) | auf 9 bringen (Zustände flackernd/zerbrochen) |
| Preismast / Preisstele / Dachschild | TK-01, TK-16, TK-17 | A | `preisschild_staender` ✓, Mast fehlt | fehlt / offen | Eigenbau + Textur austauschbar |
| Zapfsäule (Diesel/Super/Propan, Ablage), Insel, Prellbock | TKx-01/02, TK-06 | A | `tankstelle_zapfsaeule_1x2`, `zapfsaeule_verwittert`; `poller_pbr` | Note offen | Quelle prüfen: BlenderKit „Vintage Gas Pump“ (royalty_free) und Fab; 4 Typen × Zustände |
| Gasflaschenkäfig / Rack | TK-05, TKx-15 | A | `gasflasche_1x1`, `_hoch` | Note offen | Käfig neu, Flaschen vorhanden |
| Kassentheke (gerade/ecke/ende/klappe) | TKx-06 | A | Theken 522 Teile (Bäckerei, Apotheke, Bank, Metzger, Kasse, Annahme) | 8 (Nacharbeit) | Stil „kasse“ auf 9 (Fotodetails) |
| Ladenregale, Kühlregal, Eistruhe, Automaten | TK-11, TKx-07/08/09 | A/B | 7 Regale, 6 Kühlteile, 4 Automaten | Note offen | Quellenprüfung Fab/Sketchfab-Regale (CC BY), dann Varianten |
| Rolltor 4×3, Rolltorkasten, Zarge | WS-03/04 | A | nur 3×3 und 5×4 | fehlt (4×3) | animiert open/close |
| Schrott-/Wellblechzaun, Oberlicht, Abschlussprofil | WS-05/06/07, TK-09 | A/B | Zaun/Attika teils | Note offen | bauen |
| Stahlregal Lager | WS-12 | A | `kfz_reifenregal`, `laborregal` | Note offen | Umwandlung Fab `steel_f…` prüfen |
| Werkzeugwand, Schweißtisch, Werkbank, Werkzeugwagen, Ölfass, Kanister, Reifen | WS-08/09, WM-01/02/05/06/04 | A/B | Werkbänke ×3, `reifen_alt`, `kanister_gruen`, Fässer ×31 | Note offen | Roh-Quellen aus `_realistische_props` umwandeln |
| Hebebühne | – | A | `werkstatt_hebebuehne_3x2` ✓ | Note offen | prüfen, Varianten |
| Bodenfamilie (Asphalt, Pflaster, Bordstein, Gully, Ölfleck, Abfluss) | TKx-14/19/20, WD-01/03 | A | gebaut (35 Blöcke), nicht registriert | 8 | Kornrelief, Ölfleck-Decals, dann 9 |
| Schilder (Fassade, Hof, Hinweis, Rauchverbot) | TK-16/17, WS-15/16, TKx-16 | A/B | `schild_fassade_ausleger_2x1_blau` u. a. (26) | Note offen | Schildfamilie (Planer-Nr. 1) fertigstellen |
| WC-Raum (Tür, Waschtisch, Trockner, Kabine) | TKx-10 | B | `wc_waschbecken_stahl` | Note offen | ergänzen |
| Waschanlage Portal, Waschhalle | TK-04, TKx-12 | B | fehlt | fehlt | nur V1, später |
| Strom/Gleis/Türme | – | nur bei Bedarf | Strom lokal (Fab-Konvertierung), Gleis lokal | 8 | zurückgestellt |

Nächste Schritte: (1) Wandsets Holz/Wellblech/Klinker auf 9, (2) Vordach-Lücken und Preismast, (3) Zapfsäulen-Quellenprüfung (BlenderKit Gas Pump), (4) Rolltor 4×3, (5) Boden auf 9, (6) Noten der vorhandenen Teile prüfen und eintragen. Täglicher Stand an den Koordinator.
