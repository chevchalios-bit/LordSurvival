# Fehlliste Landtank 24h (Plan 01) – für den Block-Bauer

Qualität und Konventionen wie `FEHLLISTE_06_rudis_werkstatt.md`. Vollblock (S23 a), Anti-Low-Poly (S23 b), jede Lampe Lord 15.12.

| Nr | ID-Vorschlag | Maß (B×H×T) | Material/Optik | Zustände | Gebraucht von | Prio |
|---|---|---|---|---|---|---|
| TK-01 | `ls_block_preismast_1x5` und `ls_block_preisstele_1x3` (Typen wechseln je Variante) | 1×5 / 1×3 | Stahlmast, Preistafel-Kasten mit austauschbarer Textur (3 Lore-Zeilen Diesel/Super E10/Propan), Aluprofil, kein Neon-Bunt | intakt, Tafel zerbrochen, umgekippt | alle V1–V5, Textur je Variante | **A** |
| TK-02 | `ls_block_vordach_stahl_gerade_3x1`, `_ecke_1x1`, `_ende_1x1` (+ `ls_block_vordach_blende_3x1`) | 3×0,3 | Stahlblech-Kragdach, Leuchtenaussparung, Regenrinne am Ende | intakt, eingebrochen (1 Feld), am Boden | Zapfinsel-Vordach (14×8 aus Modulen), Eingang | **A** (W14 #3–5 der Katalogliste, Prio A) |
| TK-03 | `ls_block_vordach_einbauleuchte_1x1` | 1×0,1 | Einbauleuchte Vordachuntersicht, gedeckt | intakt, flackernd, fehlt | Vordach ≥6 Stück | **A** (Lampenpflicht Lord 15.12.) |
| TK-04 | `ls_block_waschanlage_portal_5x4` + Bürstenrolle | 5×4×1 | Portalwaschanlage (Durchfahrt 4×3), Bürsten, Rohre, verwittert | intakt, defekt/Bürste fehlt | V1 Waschhalle | B (nur V1) |
| TK-05 | `ls_block_gasflaschenkaefig_3x2` | 3×2×2 | Gitterkäfig mit Vorhängeschloss, Propanflaschen-Rack (echte PBR-Flaschen; S23 b: alter Kasten-Käfig entfernt) | intakt, verbogen/leer | V3, V1, V4 | **A** |
| TK-06 | `ls_block_poller_stahl_1x1`, `ls_block_prellbock_zapfinsel_2x1` | 0,2×1 Poller, Beton-Prellbock | Stahlrohr rot/weiß verblasst, Betonsockel | intakt, abgeknickt | Insel, Shop-Ecke | B |
| TK-07 | `ls_block_domschacht_deckel_1x1` (Bodenblock/Decal) | 1×0,02×1 | Tankdeckel-Kanaldeckel, Zahlen | intakt, offen | Vorplatz | C |
| TK-08 | `ls_block_luftdruck_saeule_1x1` | 1×1,6×1 | Luftdruck-/Wassersäule | intakt, defekt | Vorplatz | C |
| TK-09 | `ls_block_fassade_abschlussprofil_blech_1x3` (W14 #12) | 1×3 | Blechattika-Kante | intakt, abgerissen | V1/V2 Flachdach | B (gleich WS-07) |
| TK-10 | `ls_block_stahltuer_lager_1x2` mit Außenstufe | 1×2 | Stahltür (✓ `stahltuer_industrie_1x2`) – nur Stufe/Schwelle prüfen | – | Lager-Außentür | prüfen |
| TK-11 | Kassentheke, Getränkeregal voll, Snackregal voll, Kühltruhe (Eis) als **echte PBR-Modelle** | Raster 1×1 / 2×2 | `fab:regal_drinks` (S23 b), Sketchfab `regal_chips`/`regal_getraenke`/`gondel` (CC BY, Urheber in LIZENZEN.md), `CashRegister_01` (CC0); Eistruhe fehlt | intakt, umgekippt, leer | Shop | **A** (Modelle, Asset-Verteiler) |
| TK-12 | Hängeleuchte Shop, Lager, WC-Wandleuchte | 1×1 | wie WM-11 / WS-10 | | alle Räume | **A** |
| TK-13 | Zeitungsständer, Zigarettenautomat, Kassenbon-Plakate, Angebots-Aufsteller | Deko | **fehlt** (Deko-Sets) | | Shop | C |
| TK-14 | Hof-/Zaun: Hof-Metallzaun 2 m + Hoftor ✓; Maschendraht ✓; Holzzaun V3 ✓ | – | vorhanden | | Einfriedung | – |
| TK-15 | Wrackmodelle Vorplatz (Kleinbus, Limousine, Traktor) | echte Maße | Roh: `PAZ_652`, `ZIS_42`, `Doomsday_Pickup`; Limousine/Kombi fehlt | | Vorplatz | B |

## Kurzurteil
Start des Bauers blockiert durch TK-01, TK-02, TK-03, TK-05, TK-11 (Modell-Freigaben), TK-12. Rest B/C. Überschneidung mit Werkstatt: WS-01 (Wellblech-Vordach), WS-07 = TK-09, WS-10/TK-12 (Hallenleuchte) – einmal bauen, doppelt nutzen.

## Nachtrag Schilder (Lord 15.12.)
| Nr | ID-Vorschlag | Maß | Beschreibung | Zustände | Prio |
|---|---|---|---|---|---|
| TK-16 | `ls_block_schild_tankstelle_dach_3x1` (Vordachblende mit Schriftzug, Textur austauschbar) | 3×0,8×0,2 | Blechblende, Name + „24 h“, Rost/Verblassung | intakt, Buchstaben fehlen, abgerissen | **A** |
| TK-17 | `ls_block_schild_hinweis_1x1` (Rauchen verboten, Motor aus, Ein-/Ausfahrt, Hausnummer; 6 Texturvarianten) | 0,5×0,7 | Stahl/Emaille am Pfosten | intakt, verbogen | B |
