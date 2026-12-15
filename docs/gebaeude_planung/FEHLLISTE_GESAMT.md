# Fehlliste gesamt (Werkstatt + Tankstelle), nach Block-Bauer-Paketen

Reihenfolge: A zuerst. Paketzuschnitt vorgeschlagen, damit jedes Paket in einem QS_CHECK abgenommen werden kann.

| Paket | Inhalt | Prio | Quelle |
|---|---|---|---|
| P1 Vordächer & Stützen | Vordach Wellblech (gerade/Ecke/Ende), Vordach Stahl (gerade/Ecke/Ende/Blende), Stahlstütze 1×3, Fassaden-Abschlussprofil Blech | A | WS-01, WS-02, TK-02, TK-09/WS-07 |
| P2 Tore | Rolltor 4×3, Rolltor-Kasten/Zarge, (Rolltor 7×4 aus SET-Analyse) | A/B | WS-03, WS-04 |
| P3 Leuchten | Hallenleuchte hängend, Wandleuchte außen, Vordach-Einbauleuchte | A | WS-10/11, TK-03, TK-12 |
| P4 Tankstellen-Ausstattung | Preismast, Preisstele, Gasflaschenkäfig, Poller, Prellbock, Domschacht, Luftsäule, Waschportal | A/B | TK-01/04–08 |
| P5 Werkstatt-Ausstattung | Werkzeugwand, Schweißtisch, Stahlregal, Schrott-/Wellblechzaun, Lichtband, Bürocontainer, Seecontainer | A–C | WS-05/06/08/09/12–14 |
| P6 Schilder | Fassaden-/Auslegerschild, Hofschild, Tankstellen-Dachschild, Hinweisschilder (Texturen je Gebäude austauschbar) | A/B | WS-15/16, TK-16/17 |
| Modelle (Asset-Verteiler) | siehe WM-xx, TK-11, TK-15 | A–C | – |
| Decals/Texturen (TA) | Ölflecken, Werkstattboden rau, Innenputz glatter | A/B | WD-01–04 |

Hinweis an Block-Bauer: Alle IDs Vorschläge; bitte mit Katalogschlüsseln abgleichen (`PoiKatalog`/`LORDSURVIVAL_BLOCK_MASTERKATALOG.json`) und nach Fertigstellung im **Spielkatalog anmelden** (bisher keiner der 196+ `ls_block` im Spielkatalog, SET_LUECKEN S1).

## Erweiterung großzügig (Lord 15.12.)
Zusätzlich zu P1–P6: **P7 Werkstatt-Spezial** (WSx-01–36), **P8 Tankstellen-Spezial** (TKx-01–25). Vorschlag Reihenfolge: P1–P3, P6 → P4/P5 → P7/P8. Block-Bauer darf zusammenlegen (z. B. Textur-Varianten statt eigener Geometrie), nicht streichen; Streichung nur mit Begründung im QS_CHECK.

## Weitere Gebäude (15.12., Vollgas)
| Plan | Bau-Blatt (mit Fehlliste am Ende) | Pakete |
|---|---|---|
| 03 Bäckerei | `03_baeckerei_bau.md` | BK-01–17 (P9) |
| 04 Feuerwehr | `04_feuerwehr_bau.md` | FW-01–22 (P10) |
| 10 Frisch & Nah | `10_frisch_und_nah_bau.md` | SM-01–22 (P11) |
| 02 Birkenhof | `02_birkenhof_bau.md` | BH-01–22 (P12) |
Überschneidungen: Schilder (WS-15/16, TK-16/17, BK-01, FW-02, BH-01/02) = **eine Schild-Familie mit austauschbarer Textur**; Vollblock-Wandsets (WSx-28–30, TKx-22, FW-21, SM-14, BH-22) = **ein gemeinsames Vollblock-Set**; Leuchten (P3, SM-10) einmal bauen; Vordächer P1 einmal.
