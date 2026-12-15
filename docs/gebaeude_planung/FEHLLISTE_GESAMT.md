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

## Batch 2 (15.12.)
23 Apotheke `23_apotheke_bau.md` (AP-01–15, P13) · 25 Bankfiliale `25_bankfiliale_bau.md` (BN-01–15, P14) · 32 Metzgerei `32_metzgerei_bau.md` (MZ-01–14, P15).
Gemeinsame Familien (einmal bauen): Reihen-Theken-Modul (BK-03, AP-05, BN-04, MZ-03, TKx-06, SM-04, WSx-26), Ausleger-/Fassadenschild (WS-15 Basis), Isoliertür/Kühlraum (SM-13), Fassaden-Erker/Gaube (BK-11/AP-11), Fachwerk-Fassade (BK-12), Fliesen-Vollblock-Set (MZ-08), Kreide-Aufsteller (BK-02).

## Batch 3 (15.12.)
09 Zapfhaus Rasthof `09_zapfhaus_rasthof_bau.md` (ZP-01–15, P16, einmalig) · 13 Landgasthof Goldener Hirsch `13_landgasthof_bau.md` (GH-01–18, P17, einmalig).
Neue Familien: Wegweiser-Straße (ZP-01), Diner-/Chrom-Theke (ZP-02), Duschkabine/Spind (ZP-05, = FW-08/WSx-23), Veranda/Fachwerk/Erker-Familie (BH-13, BK-11/12, GH-13/14, AP-11), Hirsch-/Wirtshausschild (GH-01, Ausleger-Schildfamilie), Lichtketten-/Hängeleuchten (GH-08, P3).
Entschieden (Lord 15.12.): eigene BuildingKind für Gasthof und Bank, Vergabe durch POI-Designer.

## Batch 4 (15.12.)
22 Kfz-Betriebe `22_kfz_betriebe_bau.md` (KZ/RB/KR, P18) · 49 Wohnen/Land `49_wohnen_land_bau.md` (WH/SC/SH/ST/HT/RUI, P19).
Entschieden (Lord 15.12.): Vollblock für Scheunen/Nutzbauten ja; Wohnhäuser bleiben Musterhaus-Bauweise.

## Fab-Ersatz (Lord 15.12. 08:41: eigene Blöcke vor Fab-Assets)
Fremdmodelle, die in den Bau-Blättern als Übergang genannt sind, sollen durch eigene Blöcke (Remaster-Stufe, PBR) ersetzt werden, sobald der Block-Bauer Kapazität hat. Reihenfolge nach Häufigkeit im Spiel:
| Fremdquelle (Bau-Blatt) | Eigenbau-Ersatz | Prio |
|---|---|---|
| Sketchfab-Regale Supermarkt/Tankstelle (SM-02, TKx-07, TK-11) | `ls_block_regal_laden_*`-Familie mit Füllungen (SM-02/03) | **A** |
| Fab/Poly Haven Werkbank, Werkzeugwagen, Schraubstock, Kompressor (WM-01–07) | WSx-06/07/10, Werkzeugwagen-Block, Kompressor-Block | A |
| Fab Fässer/Kanister/Reifen (WM-04–06) | Eigene runde Fass-/Kanister-/Reifenblöcke (WSx-35, RB-02) | A |
| Büromöbel `_3c_tmp`, Fab Spind/Aktenschrank (WM-09) | schon eigene Modelle (Asset-Thread), Spind/Aktenschrank als Block (FW-08, WSx-23) | B |
| Fab Klimageräte, Gasflaschen, Zählerkasten (Haustechnik) | `klima_aussengeraet_1x1` ✓ eigen; Gasflaschen-Rack TKx-15, Zählerkasten WSx-21 | B |
| Fab Hausnummer/Wandleuchten (WS-11, WH-01) | WH-01, WS-11/TKx-17 (eigen) | A |
| Fahrzeuge (Fab roh: Fire_Truck, ZIS, PAZ, Semi) | bleiben Modelle (keine Blöcke), Lizenz/Qualität durch Verteiler | – |
Mega-Prompt v1.3: Bauer und Prüfer prüfen „eigener Block verwendet, wo vorhanden?“; Fremdmodell nur mit Begründung im QS_CHECK.
Präzisierung Lord 15.12.: Fab/Fremd nur, wo ein eigener Block in AAA-Qualität und Detail nicht machbar ist (Begründung im QS_CHECK).

## Batch 5 (15.12.)
12 Autohaus Böhmer `12_autohaus_boehmer_bau.md` (AB, P20) · 05 Kirche `05_kirche_bau.md` (KI, P21) · 07 Krankenhaus `07_krankenhaus_bau.md` (KH, P22) · 08 Bundeswehr-Depot `08_bundeswehr_depot_bau.md` (DP, P23).
Neue Familien: Pylon (SM-01/AB-01), Pfosten-Riegel-Glasfassade, Wegweiser-/Warn-/Sperrschilder (Textur-Familie), Krankenbett/Infusion (Eigenbau-Wunsch statt Sketchfab), Mil-Kisten/Container (Eigenbau statt Fab), Grabstein-Set, Kirchenbau-Set (Spitzbogen, Dach Schiefer, Turm), Wachturm.
Entschieden (Lord 15.12. 09:32 „Jeweils verschieden“): zwei Kirchen (St. Jakob Kirchplatz 1; St.-Jakobus & Stadtfriedhof Kirchgasse 2) und zwei Krankenhäuser (Kreiskrankenhaus; Rabenmark-Klinikum), je einmalig, nie nahe beieinander. Folge: je ein zusätzliches Schilderset (KI-01–05, KH-01–04 doppelt mit eigenem Namen/Emblem) und eigene Bauformen. Vollblock für Kirche/Krankenhaus: Planer-Annahme nein (nur Gewerbe/Nutzbauten), offen bis Lord widerspricht.
