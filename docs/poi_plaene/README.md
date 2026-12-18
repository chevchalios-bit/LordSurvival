# POI-Pläne Rabenmark (LordSurvival)

Stand 13.12.2026 (Lore Phase 3 und 4, bb_56–bb_85, 85 Werbetafeln; Leitregel 7-Days-Blockraster). Aufträge: Lord („Speichern, und mehr Gebäude planen“; „Die Lore muss an das Master gebunden werden …“; „Dann weitere planen“; „Dass wir alles von den Billboards abdecken“). Reine Planungsdokumente, **kein Code, keine Spielstände**. Einzige Änderungen außerhalb von `poi_plaene\`: Master-`.txt` um S19 ergänzt und `docs\nachtraege\MASTER_v19_NACHTRAG_12-12_LORE_GEBAEUDE.md` angelegt (`.docx` am 13.12.2026 ebenfalls um S19 ergänzt). S19 und Nachtrag sind auf 70 Werbetafeln (bb_01–bb_70) aktualisiert.

**Verbindliche Regel: Master v19 S19** (Rabenmark-Lore verbindlich; einmalige Wahrzeichen vs. wiederholbare Gebäude mit 3–5 Variationen, in den Plänen 4–5). Fundstellen: `docs\LordSurvival_Master_v19.txt` (Abschnitt „## S19 …“ am Ende) und `docs\nachtraege\MASTER_v19_NACHTRAG_12-12_LORE_GEBAEUDE.md`.

## Kennzeichnung
- **[Lore]** = belegt in `_billboards\LORE_FIRMEN_MARKEN.md` (Stand 12.12.2026, Kapitelnummer in Klammern).
- **[Plan]** = abgeleitete Bauplanung nach den Bauvorgaben. Maße, Räume und Details sind Vorschläge, keine Lore.
- **[Offen]** = braucht Entscheidung von Lord / POI-Designer / Welt-Designer.
- Es wurde keine Lore erfunden. Wo die Lore schweigt (z. B. Innenräume), steht [Plan].

## Quellen
| Quelle | Pfad |
|---|---|
| Master v19 | `docs\LordSurvival_Master_v19.txt` (01 Welt, 01a Dörfer, 01c Bunkerstufen, 01d POI-Arten und Zustände, 04d Blockbaukasten, 09 Gebäude/Aufträge, Nachträge S1–S18) |
| Bauanleitung | `docs\BAUANLEITUNG.md` (`1–`12) |
| Maßstab | `docs\MASSSTAB.md` (3.2 Raster/Öffnungen, 3.3 Möbel) |
| Möbelraster | `docs\MOEBEL_RASTER.md` |
| POI-Technik | `docs\POI.md`, `docs\BLOCKFORMEN.md`, `docs\BLOCKWELT.md` |
| Rollen/Stand | `docs\wissen\poi-*.md`, `musterhaus*.md`, `stadtplanung*.md`, `docs\STAND_10-12.md`, `STAND_11-12.md` |
| 7-Days-Richtwerte | `_projektablage\poi\referenz_7days\AUSWERTUNG_7DAYS_POIS.md` |
| Lore | `_billboards\LORE_FIRMEN_MARKEN.md` (bb_01–bb_70) |
| Lore Phase 4 (bb_71–bb_85) | `_billboards\LORE_FIRMEN_MARKEN.md` (am 13.12.2026 nachgetragen) |
| Nicht auf dem PC gefunden | `POI_PLAN.md`, `GEGEN_STERIL.md` (S1–S18), `POI_LISTE_7DAYS.md`, `MUSTERHAUS_VORLAGE.md` (laut Doku in Claude-Projektdateien) |

## Gemeinsame Bauregeln (gelten für alle Pläne, nicht in jeder Datei wiederholt)
1. **Nur herstellbare Katalogblöcke**, keine Hausmodelle. Vorbild 7 Days, nichts kopieren (Rangfolge Lord > Undead Legacy > 7 Days).
2. **Raster 1 m**, Außenwände `q_r8_r8_m2` (¼ m auf Zellmitte), Ecken `wv_em_4`, T-Stöße `wv_t_4`. Sockel bündig, keine Grundplatte.
3. **Geschoss 4 Blöcke** (3 licht + 1 Decke), je Stil 4–5. Gewerbe/Hallen: 4 licht, Hallen 4–6 licht (MASSSTAB 3.2). Treppe: Steigung = Geschosshöhe (gerade 1:1, U-Lauf 2+2 mit Podest oder Wendel), Treppenloch mit ≥2,0 m Kopfhöhe, Brüstung 0,9–1,0 m.
4. **Öffnungen nur aus ganzen Blöcken:** Tür 1×2, Doppeltür 2×2, Fenster 1×1 (Brüstung 1,0 / Sturz 2,0, `sf_k_m` + Glas), Luke 1×1, Garagen-/Werkstatttor 3×3 bis 5×3, Rolltor bis 7×4, Feuerwehrhalle 4×4–5×4, Scheunentor 4×3/5×3.
5. **Kein Schuhkarton:** gegliederter Grundriss (L/T/versetzt), Vordach/Veranda, Anbauten, Dachüberstand, Gesims, Schornstein/Aufbauten, Fenster mit Rahmen.
6. **Möbel im 7-Days-Blockraster** (MOEBEL_RASTER): Doppelbett 2×2, Stuhl 1×1, Esstisch 2×1, Küchen-/Reihenmöbel genau 1,00 breit, Kühlschrank/hoher Schrank 1×2 hoch, Ladenregal 2×2×1, Werkbank 2×2×1. Wandmöbel ≤5 cm an der Wand, Laufwege ≥0,8 m, Kamin mit freier 1×1×1-Feuerzelle.
7. **Grundriss passt zum Haus** (`8): jeder Wohnraum über Flur erreichbar, keine Durchgangs-Schlafzimmer/-Bäder, Fenster in jedem Wohn-/Schlafraum, Mindestgrößen Schlaf 3×3, Kind 2,5×3, Bad 2×2,5, Flur ≥1 m.
8. **Kamine/Anbauten/Haustechnik verdecken nie Öffnungen** (≥1 Block seitlicher Abstand, `12 / S14).
9. **Haustechnik `7:** Rinnen und Fallrohre (Fallrohr endet ≤2 cm über Boden oder in Regentonne), Klima (Wohnhaus 0–2, Gewerbe 1–4, Großbau auf Flachdach in Gruppen), Blitzableiter (Großbauten, Scheunen, Kirchen), Solar (etwa jedes 4. Haus, teils beschädigt), kleine Windräder nur im Außenbereich, Sat/Antenne/Lüftung/Außenleuchten/Hausnummer/Zähler-/Gaskasten. **Nur freigegebene Modelle, bis dahin nichts nachbauen.**
10. **Drei Zustände je Art** (POI.md, Master 01d): *Intakt (fluchtartig verlassen):* alles steht, Scheiben ganz, Koffer/Taschen, umgekippter Stuhl, offene Schränke. *Zerstört:* ca. 70 % Scheiben kaputt, 2–4 Wandlöcher, 1–3 Dacheinbrüche, Schutt, 30 % Möbel fehlen, Tür zur Hälfte fehlt. *Völlig zerstört:* Grundmauern 0–3 Zellen, kein Dach/Decke, 70 % Möbel fehlen, keine Tür, Kisten bleiben. Zustand reproduzierbar aus Seed und Ort, `Settle` danach (nichts schwebt).
11. **Mindestens 3 Varianten aus verschiedenen Seeds** je Art (01d-Nachtrag), keine Variante ein Quader. Gleiche Gebäude nie nah beieinander (S15).
12. **Ebenes Grundstück mit weicher Böschung** (S18, Lord 10.12.): Grundstück ≤2 cm eben, Böschung ohne Kante/Stufe, Stützmauer erst ab ca. 1,5 m. Straßen/Zufahrten/Parkplätze nur Geländetextur/Decal oder Blöcke (S7). Haupteingang, Einfahrt, Parkplatz zur Straße (S4).
13. **Nicht steril** (GEGEN_STERIL S1–S18): Umfeldring, Zaun mit Lücken, Zuweg, vernagelte Fenster, Wandschaden, Anstrichpalette, Streugut/Müll, Bewuchs; innen Raumart, ≥2 Wandbeläge, Dielen+Teppich, Lampe je Raum, Verfall. Je Raum ≥4 Deko-Teile, Wohnbereich 15+ (7-Days-Auswertung, Richtwert).
14. **Nur ab Generator `ls-gen-3.1`** (3.0 bleibt bit-gleich). Neue `BuildingKind`-Werte nur anhängen und nur der POI-Designer vergibt sie. Registrierung: je eine Zeile in `PoiBlocks.Handles`/`Arten.cs`. Pro Art eigene Datei `game\src\World\Poi\<Art>.cs` + Test `Poi<Art>Test.cs`.
15. **Pro Abgabe:** `QS_CHECK.md` mit Listen A, G, M (Maßstabsfigur 1,80 m), P (Leistung), V (Bauweise wie Vorbild), Master-Abgleich, Grundrissbild je Geschoss, Tabelle Möbel → Zellen, 7-Days-Vergleich, Zielbild-Abgleich.
16. **Leistung:** 144-FPS-Ziel, Möbelmodelle als MultiMesh mit LOD (Großbauten hatten 73 DC / 654k Dreiecke nahe, Leistungsprüfer: nicht frei bis TA-LOD) – deshalb bei großen Innenräumen Liste P früh planen.

17. **Einmalig vs. Wiederholbar (Master S19):** Einmalig = Wahrzeichen, max. 1× pro Welt, Name nur am Lore-Ort, Bauform aus ≥3 Ausprägungen (je Welt eine). Wiederholbar = mehrfach pro Welt, 4–5 deutlich unterscheidbare Bau-Variationen, nie identisch in direkter Nachbarschaft (S15), weitere Exemplare mit generischen Namen im Lore-Stil. Jede Plan-Datei trägt die Zeile `**Häufigkeit:** …` direkt unter dem Titel.

18. **7-Days-Blockraster als Richtschnur (Lord 13.12.2026, Master S19 f):** Lord: „Du solltest beim planen das 7 Days Block Raster beachten … nicht exakt einhalten, aber immer mit bedenken beim planen.“ Das 7-Days-Blockraster (Block = 1 m; Geschoss, Öffnungen, Möbel und Stellflächen in Blockzellen, vgl. Regeln 2–4 und 6) ist bei jeder Planung **immer mitzubedenken**, aber **nicht starr/exakt einzuhalten**: Es ist Richtschnur, keine feste Vorgabe. Begründete Abweichungen sind zulässig, wenn Maßstab, Stil oder Grundriss es verlangen.

19. **Stand (aktualisiert 13.12.2026, Phase 4; Master S19 g):** 78 Pläne (`01`–`78`) unter `docs\poi_plaene\`; alle 85 Billboards (`bb_01`–`bb_85`) und alle gebäudefähigen Lore-Einträge abgedeckt. **Es gibt keine Spiel-Art mehr ohne Lore-Anker:** `School` (Datei 67, bb_71) und `Prison` (Datei 69, bb_73) sind durch Phase 4 belegt. Phase-4-Lore liegt bislang nur als Box-Datei vor (Übernahme in `LORE_FIRMEN_MARKEN.md` [Offen]).

## Index (Betriebe, Häufigkeit, Pflicht-Variationen)

**01–18 (je eine Datei, ein Hauptgebäude):**

| Nr | Gebäude | Ort (Lore) | BuildingKind | Lot | Häufigkeit | Datei |
|---|---|---|---|---|---|---|
| 01 | Landtank 24h | Krähenau, L312 | GasStation | 34×26 | Wiederholbar (Variationen: 5) | 01_landtank_24h.md |
| 02 | Birkenhof (Fam. Brandt) | Birkenheim, Feldweg 2 | Farmhouse, Barn, Shed, Stable | Hof 44×34 | Wiederholbar (Variationen: 5) | 02_birkenhof.md |
| 03 | Bäckerei & Café Müller | Kaltenbach, Kirchgasse 3 (+Filiale Birkenheim) | Shop | 9×13 | Wiederholbar (Variationen: 5) | 03_baeckerei_mueller.md |
| 04 | Freiwillige Feuerwehr, Gerätehaus | Lindenau (Löschzüge Kaltenbach, Birkenheim, Aschendorf) | FireStation | 18×16 + 10 m | Wiederholbar (Variationen: 5) | 04_feuerwehr_lindenau.md |
| 05 | Kirche St. Jakob + Gemeindehaus | Kaltenbach, Kirchplatz 1 | Church | ca. 40×34 | Einmalig (Ausprägungen: 3) | 05_kirche_st_jakob.md |
| 06 | Rudis Werkstatt (Typ freie Werkstatt) | Birkenheim, Am Sportplatz 5 | Workshop | 12×12 + Vorhof | Wiederholbar (Variationen: 5) | 06_rudis_werkstatt.md |
| 07 | Kreiskrankenhaus Kaltenbach | B47, Ausfahrt Kaltenbach-Nord | Hospital | 42×28 | Einmalig (Ausprägungen: 3) | 07_kreiskrankenhaus_kaltenbach.md |
| 08 | Bundeswehr-Depot Krähenau | L312 hinter Krähenau | MilitaryBase (+BunkerTop) | 72×56 | Einmalig (Ausprägungen: 3) | 08_bundeswehr_depot_kraehenau.md |
| 09 | Zapfhaus Rasthof B47 | B47 Lindenau–Aschendorf | RestStop (+GasStation) | 60×40 | Einmalig (Ausprägungen: 3) | 09_zapfhaus_rasthof_b47.md |
| 10 | Frisch & Nah (Typ Nahversorger/Supermarkt) | Birkenheim, Hauptstraße 4 | Supermarket | 40×34 | Wiederholbar (Variationen: 5) | 10_frisch_und_nah_birkenheim.md |
| 11 | Waffen & Jagd Falk | Kaltenbach, Jägerstraße 8 | Shop | 11×14 | Einmalig (Ausprägungen: 3) | 11_waffen_jagd_falk.md |
| 12 | Autohaus Böhmer | B47, Kaltenbach-Süd | Shop + Workshop | 56×40 | Einmalig (Ausprägungen: 3) | 12_autohaus_boehmer.md |
| 13 | Landgasthof Zum Goldenen Hirsch | Lindenau, Dorfplatz 1 | Shop (Gastro) | 24×26 | Einmalig (Ausprägungen: 3) | 13_landgasthof_goldener_hirsch.md |
| 14 | Günters Mobilheimpark (Mobilheim-Typen A–E wiederholbar) | bei Birkenheim | Hut + Shelter | 52×38 | Einmalig (Ausprägungen: 3) | 14_guenters_mobilheimpark.md |
| 15 | Hammer & Nagel Baumarkt | B47, Kaltenbach-Süd | Warehouse (+Shop) | 60×44 | Einmalig (Ausprägungen: 3) | 15_hammer_und_nagel_baumarkt.md |
| 16 | Krähenau Army & Outdoor Surplus | L312, Krähenau | Shop | 30×24 | Einmalig (Ausprägungen: 3) | 16_kraehenau_army_surplus.md |
| 17 | Schröder Baustoffe & Stahlhandel | Aschendorf, Industriestraße 12 | Warehouse | 50×38 | Einmalig (Ausprägungen: 3) | 17_schroeder_baustoffe_aschendorf.md |
| 18 | Bahnhof Kaltenbach | Kaltenbach | neue Art (Vorschlag Station) | 46×22 | Einmalig (Ausprägungen: 3) | 18_bahnhof_kaltenbach.md |

**19–66 (Mehrbetriebs-Dateien; ein Abschnitt je Betrieb; 50–66 = Lore Phase 3, bb_56–bb_70):**

| Nr | Betrieb | Ort | Häufigkeit | Pflicht-Variationen | Datei |
|---|---|---|---|---|---|
| 19 | Rabenmark Center | Abfahrt Lindenau, B47 | Einmalig | 3 | 19_rabenmark_center.md |
| 20 | Autohof Krämer | B47 | Einmalig | 3 | 20_autohof_kraemer.md |
| 21 | Autohaus Seidel | Lindenau | Einmalig | 3 | 21_autohaus_seidel.md |
| 22 | Kolben & Co. | Kaltenbach | Einmalig | 3 | 22_kfz_betriebe.md |
| 22 | Reifen Bauer | Aschendorf | Einmalig | 3 | 22_kfz_betriebe.md |
| 22 | Abschleppdienst Krause | Kaltenbach, 05341-1919 | Einmalig | 3 | 22_kfz_betriebe.md |
| 22 | Benzinhof | Aschendorf | Einmalig | 3 | 22_kfz_betriebe.md |
| 23 | Apotheke (Typ) | Kaltenbach, Marktplatz 9 (Linden-Apotheke) und Lindenau (Löwen-Apotheke) | Wiederholbar | 5 | 23_apotheken.md |
| 24 | Zahnarztpraxis Dr. Weber | Lindenau, Lindenstraße 14 · 05341-3305 | Einmalig | 3 | 24_praxen_zahnarzt_tierarzt.md |
| 24 | Tierarzt Dr. Falkner | Birkenheim | Einmalig | 3 | 24_praxen_zahnarzt_tierarzt.md |
| 25 | Bankfiliale (Typ; Volksbank Rabenmark eG, Kreissparkasse Kaltenbach) | Kaltenbach (Marktplatz) und Lindenau | Wiederholbar | 5 | 25_banken.md |
| 26 | Kanzlei Richter & Partner | Kaltenbach, Rathausstraße 2 · 05341-1010 | Einmalig | 3 | 26_buero_dienstleister_kaltenbach.md |
| 26 | Anker Versicherung | Generalagentur Rabenmark (Agentur Albrecht) – Kaltenbach, Bahnhofstraße 11 · 05341-1450 | Einmalig | 3 | 26_buero_dienstleister_kaltenbach.md |
| 26 | Hahn Immobilien Rabenmark | Kaltenbach, Rathausstraße 6 · 05341-2210 | Einmalig | 3 | 26_buero_dienstleister_kaltenbach.md |
| 26 | Kaltenbach Projektbau GmbH | Kaltenbach | Einmalig | 3 | 26_buero_dienstleister_kaltenbach.md |
| 26 | Büro Lindner + Haas (Architekten) | Lindenau | Einmalig | 3 | 26_buero_dienstleister_kaltenbach.md |
| 27 | Landratsamt Kaltenbach | Kaltenbach, Rathausstraße | Einmalig | 3 | 27_landratsamt_kaltenbach.md |
| 28 | Halle 1 (leer) | Gewerbegebiet Lindenau | Einmalig | 3 | 28_gewerbegebiet_lindenau_hallen.md |
| 28 | Lursch's 3D Druck | Halle 2, Gewerbegebiet Lindenau · 05341-8833 | Einmalig | 3 | 28_gewerbegebiet_lindenau_hallen.md |
| 28 | Vogt Logistik | Halle 3, Gewerbegebiet Lindenau · 05341-8800 | Einmalig | 3 | 28_gewerbegebiet_lindenau_hallen.md |
| 28 | Fakedoors | Türen & Fenster – Halle 4, Gewerbegebiet Lindenau · 05341-9052 | Einmalig | 3 | 28_gewerbegebiet_lindenau_hallen.md |
| 28 | Fliesen-Center Roth | Halle 5, Gewerbegebiet Lindenau | Einmalig | 3 | 28_gewerbegebiet_lindenau_hallen.md |
| 28 | Sport & Fitness Kraftwerk | Halle 6, Gewerbegebiet Lindenau · 05341-8247 | Einmalig | 3 | 28_gewerbegebiet_lindenau_hallen.md |
| 29 | Bergmann Bau & Werkzeug | Gewerbegebiet Lindenau | Einmalig | 3 | 29_baubedarf_kleinbetriebe.md |
| 29 | Farben Kessler | Kaltenbach, Bahnhofstraße | Einmalig | 3 | 29_baubedarf_kleinbetriebe.md |
| 29 | Persis Jackson Bad & Co. | Lindenau, an der B47 · 05341-5560 | Einmalig | 3 | 29_baubedarf_kleinbetriebe.md |
| 30 | Möbelhaus Waldheim | Lindenau, an der B47 | Einmalig | 3 | 30_moebel_waldheim_fokus_elektro.md |
| 30 | Fokus Elektromarkt | Gewerbegebiet Lindenau | Einmalig | 3 | 30_moebel_waldheim_fokus_elektro.md |
| 31 | Pizzeria da Marco | Marktplatz 7, Kaltenbach · 05341-4420 | Einmalig | 3 | 31_marktplatz_kaltenbach.md |
| 31 | Buchhandlung am Markt | Marktplatz 5, Kaltenbach | Einmalig | 3 | 31_marktplatz_kaltenbach.md |
| 31 | Modehaus Engel | Fußgängerzone, Kaltenbach | Einmalig | 3 | 31_marktplatz_kaltenbach.md |
| 31 | Tonis Bar | Marktstraße 12, Kaltenbach · 05341-2790 | Einmalig | 3 | 31_marktplatz_kaltenbach.md |
| 31 | Kino Lichtspiele Kaltenbach (Phase 4: Raben-Lichtspiele & Stadthalle) | Kaltenbach | Einmalig | 3 | 31_marktplatz_kaltenbach.md |
| 31 | Kaltenbacher Tageblatt (Verlag; Phase 4: Rabenmärker Tageblatt, Druckhausstraße 6, Abo 05341 / 2600) | Kaltenbach | Einmalig | 3 | 31_marktplatz_kaltenbach.md |
| 32 | Landmetzgerei & Partyservice Huber | Hauptgeschäft Metzgergasse 2, Kaltenbach; Filiale Birkenheim · 05341-3880 | Wiederholbar | 5 | 32_metzgerei_huber.md |
| 33 | Burger-Grill „Route 47“ | an der B47 | Wiederholbar | 5 | 33_gastro_unterwegs_und_molkerei.md |
| 33 | Imbiss Anatolia | Aschendorf | Einmalig | 3 | 33_gastro_unterwegs_und_molkerei.md |
| 33 | Birkenhof-Molkerei | Birkenheim | Einmalig | 3 | 33_gastro_unterwegs_und_molkerei.md |
| 34 | Privatbrauerei Kaltenbach (Kaltenbacher Pils) | Kaltenbach | Einmalig | 3 | 34_brauerei_kaltenbach_getraenkemarkt.md |
| 34 | Getränkemarkt Durstlöscher | Aschendorf | Wiederholbar | 5 | 34_brauerei_kaltenbach_getraenkemarkt.md |
| 35 | Keller Landmaschinen & Agrarhandel | Aschendorf, an der K8 · 05341-5180 | Einmalig | 3 | 35_landhandel_und_brennstoffe.md |
| 35 | Agrarhandel Grünfeld | Birkenheim | Einmalig | 3 | 35_landhandel_und_brennstoffe.md |
| 35 | Raiffeisen-Markt Krähenau | Krähenau | Wiederholbar | 5 | 35_landhandel_und_brennstoffe.md |
| 35 | Fuchs Brennstoffe & Propan | Birkenheim, Am Bahndamm 3 · 05341-5050 | Einmalig | 3 | 35_landhandel_und_brennstoffe.md |
| 36 | Preisfuchs Discount | Kaltenbach-Süd | Wiederholbar | 5 | 36_handel_kaltenbach_lindenau.md |
| 36 | Gartencenter & Baumschule Grünberg | Lindenau, an der B47 | Einmalig | 3 | 36_handel_kaltenbach_lindenau.md |
| 37 | Fahrschule Wendt | Lindenau | Einmalig | 3 | 37_vereine_lindenau.md |
| 37 | Schützenverein Lindenau 1888 | Lindenau | Einmalig | 3 | 37_vereine_lindenau.md |
| 37 | Sportplatz Lindenau | Lindenau | Einmalig | 3 | 37_vereine_lindenau.md |
| 38 | Ferienland Birkental | Birkenheim | Einmalig | 3 | 38_ferienland_birkental.md |
| 39 | Freibad Birkenheim | Birkenheim | Einmalig | 3 | 39_freibad_und_hotel_birkenheim.md |
| 39 | Hotel Waldblick & Tagungszentrum | Birkenheim, Am Waldrand 1 · 05341-6400 | Einmalig | 3 | 39_freibad_und_hotel_birkenheim.md |
| 40 | Camping Krähenwald | Krähenau | Einmalig | 3 | 40_camping_kraehenwald.md |
| 41 | Forsthaus Krähenau | Krähenau | Wiederholbar | 5 | 41_kraehenau_ortskern.md |
| 41 | Funkmast Krähenau | Krähenau | Einmalig | 3 | 41_kraehenau_ortskern.md |
| 41 | Waffen & Jagd Wolfsberg | Krähenau | Einmalig | 3 | 41_kraehenau_ortskern.md |
| 41 | Holzhof Tann | Krähenau | Einmalig | 3 | 41_kraehenau_ortskern.md |
| 41 | Baustelle Straßenbau Brenner (B47-Ausbau) | Krähenau | Wiederholbar | 5 | 41_kraehenau_ortskern.md |
| 42 | Gewerbepark Aschendorf GmbH & Co. KG (Gewerbepark B47) | Ausfahrt Aschendorf-Ost, B47 | Einmalig | 3 | 42_gewerbepark_aschendorf.md |
| 42 | Kranz Hoch- & Tiefbau | Gewerbegebiet Aschendorf · 05341-7700 | Einmalig | 3 | 42_gewerbepark_aschendorf.md |
| 42 | Metallbau Stahlmann | Gewerbepark Aschendorf | Einmalig | 3 | 42_gewerbepark_aschendorf.md |
| 42 | Womsch & Klatsch (Abbruch) | Gewerbegebiet Aschendorf · 05341 / 88420 | Einmalig | 3 | 42_gewerbepark_aschendorf.md |
| 43 | Elektro- & Heizungsbau Stark | Aschendorf, Industriestraße 4 · 05341-7310 | Einmalig | 3 | 43_handwerk_aschendorf_kaltenbach.md |
| 43 | Nielson vom Dach | Aschendorf, Zimmererweg 3 · 05341-6290 | Einmalig | 3 | 43_handwerk_aschendorf_kaltenbach.md |
| 43 | Elektro Gruber | Kaltenbach, Bahnhofstraße 24 · 05341-4177 | Einmalig | 3 | 43_handwerk_aschendorf_kaltenbach.md |
| 44 | Bauernhof Äpfelbach | An der K8 bei Birkenheim · 05341-5340 | Wiederholbar | 5 | 44_bauernhof_aepfelbach.md |
| 45 | Aschendorfer Kalkwerk (Steinbruch) | Aschendorf, Steinbruch | Einmalig | 3 | 45_kalkwerk_aschendorf.md |
| 46 | NordChem Kaltenbach | Industriegebiet, Kaltenbach | Einmalig | 3 | 46_nordchem_kaltenbach.md |
| 47 | Wohnpark Sonnenhang | Kaltenbach-Nord | Einmalig | 3 | 47_wohnpark_sonnenhang.md |
| 48 | GaLaBau Click & Clack | Gewerbegebiet Lindenau · 05341 / 77160 (Nummer frei ergänzt) | Einmalig | 3 | 48_galabau_click_clack_geruestbau_falk.md |
| 48 | Gerüstbau Falk | Birkenheim | Wiederholbar | 5 | 48_galabau_click_clack_geruestbau_falk.md |
| 49 | Wohnhäuser (Typ) | alle Orte | Wiederholbar | 5 | 49_generische_gebaeude_wohnen_land.md |
| 49 | Scheunen (Typ) | Höfe, Dörfer | Wiederholbar | 5 | 49_generische_gebaeude_wohnen_land.md |
| 49 | Schuppen (Typ) | überall | Wiederholbar | 5 | 49_generische_gebaeude_wohnen_land.md |
| 49 | Ställe (Typ) | Höfe | Wiederholbar | 5 | 49_generische_gebaeude_wohnen_land.md |
| 49 | Hütten (Typ) | Wald, Berge | Wiederholbar | 5 | 49_generische_gebaeude_wohnen_land.md |
| 50 | Polizeiinspektion Rabenmark | Hauptwache – Kaltenbach | Einmalig | 3 | 50_polizeiinspektion_rabenmark.md |
| 50 | Polizeiinspektion Rabenmark | Außenposten – Lindenau | Einmalig | 3 | 50_polizeiinspektion_rabenmark.md |
| 51 | Kreisfeuerwehr Rabenmark | Hauptwache – Kaltenbach | Einmalig | 3 | 51_kreisfeuerwehr_hauptwache_kaltenbach.md |
| 52 | Rabenmärker Rettungsbund (RRB) | Rettungswache (Typ) – Kaltenbach und Birkenheim | Wiederholbar | 5 | 52_rettungsdienst_und_heli_pad.md |
| 52 | Heli-Pad Rabenmark-Klinikum | Kaltenbach an der B47 | Einmalig | 3 | 52_rettungsdienst_und_heli_pad.md |
| 53 | Technischer Hilfsdienst Rabenmark (THR) | Ortsverband – Aschendorf | Einmalig | 3 | 53_thr_aschendorf.md |
| 54 | Notfall-Sammelpunkt B47 (Typ) | an der B47 | Wiederholbar | 5 | 54_krisenstab_sammelpunkte_bunker.md |
| 54 | Zivilschutz-Bunker (Typ) | Rabenmark (Standorte nicht benannt) | Wiederholbar | 4 | 54_krisenstab_sammelpunkte_bunker.md |
| 55 | Ordnungsamt Landkreis Rabenmark | Kaltenbach | Einmalig | 3 | 55_oeffentliche_dienste_kaltenbach_kreis.md |
| 55 | Rabenmark-Verkehrsbetriebe (RVB) | Busbahnhof – Kaltenbach | Einmalig | 3 | 55_oeffentliche_dienste_kaltenbach_kreis.md |
| 55 | Kreisbauhof & Straßenmeisterei | B47 bei Lindenau | Einmalig | 3 | 55_oeffentliche_dienste_kaltenbach_kreis.md |
| 55 | Abfallwirtschaft Rabenmark (AWR) | Wertstoffhof (Typ) – Wertstoffhof Aschendorf | Wiederholbar | 5 | 55_oeffentliche_dienste_kaltenbach_kreis.md |
| 55 | Kreisforstamt Rabenmark | Revierdienststelle (Typ) – Revier Birkenheim/Krähenau | Wiederholbar | 5 | 55_oeffentliche_dienste_kaltenbach_kreis.md |
| 56 | Rabenmark-Bahn | Hauptbahnhof Kaltenbach (Ergänzung zu Datei 18) – Kaltenbach | Einmalig | 3 | 56_rabenmark_bahn_rmb.md |
| 56 | RMB-Güterschuppen und Verladerampe | Kaltenbach | Einmalig | 3 | 56_rabenmark_bahn_rmb.md |
| 56 | RMB-Haltepunkt (Typ; Lindenau, Aschendorf) | Linie RB 47: Lindenau, Aschendorf | Wiederholbar | 5 | 56_rabenmark_bahn_rmb.md |
| 57 | Stadtwerke Rabenmark (SWR) | Kundenzentrum – Kaltenbach | Einmalig | 3 | 57_stadtwerke_rabenmark.md |
| 58 | Energieverbund Rabenmark | Kraftwerk Süd – südlich Kaltenbach, Umspannwerk an der B47 | Einmalig | 3 | 58_kraftwerk_sued_umspannwerk.md |
| 59 | Rabenpost | Postamt Kaltenbach – Bahnhofstraße 2, Kaltenbach · 05341 / 2020 | Einmalig | 3 | 59_rabenpost_postamt_kaltenbach.md |
| 59 | Rabenpost-Briefkasten (Typ, 18 im Landkreis) | Landkreis Rabenmark | Wiederholbar | 5 | 59_rabenpost_postamt_kaltenbach.md |
| 60 | Kreisbank Rabenmark | Hauptstelle – Marktplatz 1, Kaltenbach | Einmalig | 3 | 60_kreisbank_rabenmark.md |
| 60 | Kreisbank Rabenmark | Filiale (Typ) – Lindenau und Birkenheim | Wiederholbar | 5 | 60_kreisbank_rabenmark.md |
| 61 | Büro- & Gewerbepark Rabenmark-Nord | Rabenmark-Nord, direkt an der B47 · Vermietung 05341 / 62080 | Einmalig | 3 | 61_buero_gewerbepark_nord.md |
| 62 | Waldhotel & Gasthof „Zur Alten Eiche“ | Birkenheim am Forst · 05341 / 3140 | Einmalig | 3 | 62_waldhotel_zur_alten_eiche.md |
| 63 | Rabenmark-Therme & Freizeitpark Lindenau | Am Lindenpark 3, Lindenau · 05341 / 8800 | Einmalig | 3 | 63_rabenmark_therme_lindenau.md |
| 64 | Naturcamping Rabenbach-Aue | Krähenau an der B47 · 05341 / 9120 | Einmalig | 3 | 64_naturcamping_rabenbach_aue.md |
| 65 | Kaltenbacher Basalt- & Schotterwerk | Steinbruchweg, Kaltenbach · 05341 / 77410 | Einmalig | 3 | 65_basalt_schotterwerk_kaltenbach.md |
| 66 | Bergbaugesellschaft Rabenmark | Schachtanlage „Glückauf Aschendorf“ – Aschendorf · 05341 / 1924 | Einmalig | 3 | 66_schachtanlage_glueckauf_aschendorf.md |
| 67 | Gesamtschule & Berufskolleg Kaltenbach | Schulstraße 8, Kaltenbach (Schulzentrum) | Einmalig | 3 | 67_gesamtschule_berufskolleg_kaltenbach.md |
| 68 | Kita Rabennest (Kindertagesstätte & Familienzentrum) | Birkenweg 4, Kaltenbach | Einmalig | 3 | 68_kita_rabennest_kaltenbach.md |
| 69 | JVA Rabenmark-Nord | Rabenmark-Nord (Sperrzone, Wachturm & Mauer) | Einmalig | 3 | 69_jva_rabenmark_nord.md |
| 70 | Amtsgericht Kaltenbach | Kaltenbach | Einmalig | 3 | 70_amtsgericht_kaltenbach.md |
| 71 | Radio Rabenmark 94,7 | Funkhaus & Regionalstudio mit Sendemast – Kaltenbach | Einmalig | 3 | 71_radio_rabenmark_funkhaus.md |
| 72 | Rabenmark-TV (RMTV) | Sendestudio – Kaltenbach | Einmalig | 3 | 72_rabenmark_tv_sendestudio.md |
| 73 | Standortdepot & Übungsplatz Rabenforst | Rabenforst (Wald bei Aschendorf), Tor 1 | Einmalig | 3 | 73_standortdepot_rabenforst.md |
| 74 | Stadion am Rabenbach (TSV Rabenmark 1924 e. V.) | Kaltenbach | Einmalig | 3 | 74_tsv_rabenmark_stadion_kreishalle.md |
| 74 | Kreishalle Kaltenbach (TSV Rabenmark 1924) | Kaltenbach | Einmalig | 3 | 74_tsv_rabenmark_stadion_kreishalle.md |
| 75 | Verkehrslandeplatz Rabenmark | Aschendorfer Feld | Einmalig | 3 | 75_verkehrslandeplatz_rabenmark.md |
| 76 | Wasser- & Klärwerk Rabenbach (SWR) | Rabenbach | Einmalig | 3 | 76_wasser_klaerwerk_rabenbach.md |
| 77 | Landhandel Rabenmark & Getreidesilo | Krähenau an der B47 | Einmalig | 3 | 77_landhandel_getreidesilo_kraehenau.md |
| 78 | Autohaus Rabenmark | Industriestraße 12, Kaltenbach · 05341 / 6700 | Einmalig | 3 | 78_autohaus_rabenmark_kfz_pruefstelle.md |
| 78 | KFZ-Prüfstelle Kaltenbach | Industriestraße 12, Kaltenbach | Einmalig | 3 | 78_autohaus_rabenmark_kfz_pruefstelle.md |

Zählung: 01–18 = 18 Dateien (12 Einmalig, 6 Wiederholbar; 14 = Wahrzeichen mit wiederholbaren Mobilheim-Typen; 01–04, 06, 10 wiederholbar, 05, 07–09, 11–18 einmalig); 19–49 = 31 Dateien mit 76 Betrieben/Typen (60 Einmalig, 16 Wiederholbar); **50–66 (Phase 3) = 17 Dateien mit 28 Betrieben/Typen (20 Einmalig, 8 Wiederholbar)**; **67–78 (Phase 4) = 12 Dateien mit 14 Betrieben (14 Einmalig, 0 Wiederholbar)**. Gesamt **78 Plan-Dateien + README**.

Lot-Größen aus Stadtplanung/POI-Doku: Laden 8–12×10–14, Werkstatt 10–15×10–14 + ≥6 m Vorhof, Supermarkt 25–40×20–30, Feuerwache 16–20×14–18 + 10 m Ausfahrt, Krankenhaus 30–45×20–30, Militär 50–80×40–60, BunkerTop 8–16×8–14, Hof 44×34. Alle anderen Lots sind [Plan]-Vorschläge.

**Einordnungs-Regel [Plan]:** Benannte Einzelbetriebe der Lore = Einmalig. Typen, die die Lore selbst mehrfach/als Kette nennt (Apotheken, Banken, Bäckerei mit Filiale, Metzgerei mit Filiale, Landtank/„Weitere aus dem Spiel“-Tankstellen, Höfe, Feuerwehr-Löschzüge, Nahversorger) und generische Typen (Wohnhäuser, Scheunen, Schuppen, Ställe, Hütten, Forsthaus, Baustellen) = Wiederholbar. Einzelne Einordnungen sind [Offen] und von Lord änderbar (siehe unten).

## Abdeckungsmatrix

### A) Billboards bb_01–bb_85 (85 von 85 zugeordnet)
| Tafel | Motiv | Plan-Datei (Nr) |
|---|---|---|
| bb_01 | Kolben & Co. | 22 |
| bb_02 | Autohof Krämer | 20 |
| bb_03 | Kaltenbacher Pils / Privatbrauerei | 34 |
| bb_04 | Bergmann Bau & Werkzeug | 29 |
| bb_05 | Ferienland-Plakat + Graffiti „DIE TOTEN LEBEN!“ | 38 |
| bb_06 | Bauschild Wohnpark Sonnenhang (+Projektbau, Lindner + Haas) | 47, 26 |
| bb_07 | Kranz Hoch- & Tiefbau | 42 |
| bb_08 | Gewerbepark B47 | 42 |
| bb_09 | Hammer & Nagel Baumarkt | 15 |
| bb_10 | Schröder Baustoffe | 17 |
| bb_11 | Frisch & Nah | 10 |
| bb_12 | Möbelhaus Waldheim | 30 |
| bb_13 | Fokus Elektromarkt | 30 |
| bb_14 | Landgasthof Zum Goldenen Hirsch | 13 |
| bb_15 | Bäckerei & Café Müller | 03 |
| bb_16 | Pizzeria da Marco | 31 |
| bb_17 | Kanzlei Richter & Partner | 26 |
| bb_18 | Vogt Logistik | 28 |
| bb_19 | Birkenhof Hofladen | 02 |
| bb_20 | Keller Landmaschinen | 35 |
| bb_21 | Buchhandlung am Markt | 31 |
| bb_22 | Kaltenbacher Tageblatt | 31 |
| bb_23 | Linden-Apotheke am Markt | 23 |
| bb_24 | Kreiskrankenhaus Kaltenbach | 07 |
| bb_25 | Zahnarztpraxis Dr. Weber | 24 |
| bb_26 | Landtank 24h | 01 |
| bb_27 | Zapfhaus Rasthof B47 | 09 |
| bb_28 | Kirchengemeinde St. Jakob | 05 |
| bb_29 | Freiwillige Feuerwehr | 04 |
| bb_30 | Waffen & Jagd Falk | 11 |
| bb_31 | Krähenau Army & Outdoor Surplus | 16 |
| bb_32 | Zivilschutz & Bundeswehr – Bekanntmachung | Kein eigenes Gebäude (Werbetafel/Deko); verweist auf 18 (Sammelstelle Bahnhof) und 08 (Depot) |
| bb_33 | Autohaus Böhmer | 12 |
| bb_34 | Volksbank Rabenmark eG | 25 |
| bb_35 | Anker Versicherung | 26 |
| bb_36 | Hahn Immobilien | 26 |
| bb_37 | Elektro- & Heizungsbau Stark | 43 |
| bb_38 | Fuchs Brennstoffe & Propan | 35 |
| bb_39 | Hotel Waldblick | 39 |
| bb_40 | Sport & Fitness Kraftwerk | 28 |
| bb_41 | Gartencenter Grünberg | 36 |
| bb_42 | Landmetzgerei Huber | 32 |
| bb_43 | Tourismusplakat + Graffiti „STADT GESPERRT – KEINE HILFE!“ (Tourismusverband) | Kein eigenes Gebäude (Werbetafel/Deko) |
| bb_44 | Rabenmark Center + Graffiti „NICHT BEI NACHT!“ | 19 |
| bb_45 | Rudis Werkstatt | 06 |
| bb_46 | Günters Mobilheimpark | 14 |
| bb_47 | Tonis Bar | 31 |
| bb_48 | Lursch's 3D Druck | 28 |
| bb_49 | Nielson vom Dach | 43 |
| bb_50 | Persis Jackson Bad & Co. | 29 |
| bb_51 | Elektro Gruber | 43 |
| bb_52 | Fakedoors – Türen & Fenster | 28 |
| bb_53 | Bauernhof Äpfelbach | 44 |
| bb_54 | Womsch & Klatsch | 42 |
| bb_55 | GaLaBau Click & Clack | 48 |
| bb_56 | Polizeiinspektion Rabenmark | 50 |
| bb_57 | Kreisfeuerwehr Rabenmark (vgl. bb_29) | 51, 04 |
| bb_58 | Rabenmark-Klinikum Kaltenbach (vgl. bb_24) + Rabenmärker Rettungsbund (RRB) | 07, 52 |
| bb_59 | THR Aschendorf + Kreis-Krisenstab (vgl. bb_32) | 53, 54, 27 |
| bb_60 | Rabenmark-Bahn (RMB) | 56, 18 |
| bb_61 | Kreisbank Rabenmark | 60, 25 |
| bb_62 | Büro- & Gewerbepark Rabenmark-Nord | 61 |
| bb_63 | Waldhotel & Gasthof „Zur Alten Eiche“ | 62 |
| bb_64 | Rabenmark-Therme & Freizeitpark Lindenau | 63 |
| bb_65 | Naturcamping Rabenbach-Aue | 64 |
| bb_66 | Kaltenbacher Basalt- & Schotterwerk | 65 |
| bb_67 | Schachtanlage „Glückauf Aschendorf“ | 66 |
| bb_68 | Stadtwerke Rabenmark (SWR) | 57 |
| bb_69 | Energieverbund Rabenmark – Kraftwerk Süd | 58 |
| bb_70 | Rabenpost | 59 |
| bb_71 | Gesamtschule & Berufskolleg Kaltenbach | 67 |
| bb_72 | Kita Rabennest Kaltenbach | 68 |
| bb_73 | JVA Rabenmark-Nord + Amtsgericht Kaltenbach (geteilte Tafel „Justiz & Sicherheit“) | 69, 70 |
| bb_74 | Radio Rabenmark 94,7 – Funkhaus & Sendemast | 71 |
| bb_75 | Rabenmark-TV (RMTV) – Sendestudio | 72 |
| bb_76 | Rabenmärker Tageblatt (Druckhausstraße 6) | 31 |
| bb_77 | Kreishaus & Bürgeramt (Kreisplatz 1) | 27, 55 |
| bb_78 | Standortdepot & Übungsplatz Rabenforst | 73, 08 |
| bb_79 | St.-Jakobus-Kirche & Stadtfriedhof | 05 |
| bb_80 | Raben-Lichtspiele & Stadthalle | 31 |
| bb_81 | TSV Rabenmark 1924 – Stadion am Rabenbach & Kreishalle | 74 |
| bb_82 | Verkehrslandeplatz Rabenmark | 75 |
| bb_83 | Wasser- & Klärwerk Rabenbach (SWR) | 76, 57 |
| bb_84 | Landhandel Rabenmark & Getreidesilo Krähenau | 77, 35 |
| bb_85 | Autohaus Rabenmark & KFZ-Prüfstelle Kaltenbach | 78 |

Zwei Tafeln (bb_32, bb_43) sind reine Behörden-/Plakat-Tafeln ohne eigenes Gebäude; alle anderen 83 sind einem Plan zugeordnet (bb_56–bb_70 aus Phase 3, bb_71–bb_85 aus Phase 4 komplett). bb_05 und bb_44 sind Graffiti-Plakate, die auf Ferienland (38) bzw. Rabenmark Center (19) verweisen. bb_73 trägt zwei Einrichtungen (JVA, Amtsgericht), bb_58/bb_59 je zwei Organisationen (Phase 3). Die 16 Einrichtungen der Phase 4 (15 Tafeln) sind: 12 neue Pläne (67–78, 14 Betriebe) und Nachträge in 05, 27 (+55) und 31 (Tageblatt, Lichtspiele).

### B) Lore-Einträge ohne eigene Billboard-Tafel
| Lore-Eintrag | Plan-Datei |
|---|---|
| Farben Kessler (Kaltenbach, Bahnhofstraße) | 29 |
| Holzhof Tann (Krähenau) | 41 |
| Fliesen-Center Roth (Halle 5) | 28 |
| Straßenbau Brenner (Krähenau, Baustelle B47) | 41 |
| Gerüstbau Falk (Birkenheim) | 48 |
| Wohnpark Sonnenhang (Neubaugebiet Kaltenbach-Nord) | 47 |
| Aschendorfer Kalkwerk / Steinbruch | 45 |
| Metallbau Stahlmann | 42 |
| Agrarhandel Grünfeld | 35 |
| NordChem Kaltenbach | 46 |
| Kreissparkasse Kaltenbach / Kreissparkasse Rabenmark | 25 |
| Versicherungsbüro Albrecht | 26 (Anker Versicherung) |
| Fahrschule Wendt | 37 |
| Preisfuchs Discount | 36 |
| Modehaus Engel | 31 |
| Getränkemarkt Durstlöscher | 34 |
| Raiffeisen-Markt Krähenau | 35 |
| Burger-Grill „Route 47“ | 33 |
| Imbiss Anatolia | 33 |
| Birkenhof-Molkerei | 33 |
| Benzinhof (Aschendorf) | 22 |
| Autohaus Seidel | 21 |
| Reifen Bauer | 22 |
| Abschleppdienst Krause | 22 |
| Weitere Tankstellen („Tankstelle Nord“, „Kraftstoff & Shop“, „Roadhouse Tank“, „Tankhof Süd“, „Freie Tankstelle“, „Tank & Rast“, „Straßentank“, „Tankstelle am Feld“) | 01 (Wiederholbar, 5 Variationen); Namen als generische Namen |
| Zapfhaus Tankstelle Kaltenbach-Süd | 09 |
| Löwen-Apotheke (Lindenau) | 23 |
| Tierarzt Dr. Falkner | 24 |
| Fitnessstudio IronHall → ersetzt durch Kraftwerk | 28 |
| Ferienland Birkental | 38 |
| Freibad Birkenheim | 39 |
| Kino Lichtspiele Kaltenbach | 31 |
| Waffen & Jagd Wolfsberg (Krähenau) | 41 |
| Camping Krähenwald | 40 |
| Radio Rabenmark 94,7 (Funkhaus & Sendemast Kaltenbach) | 71 (bb_74) |
| Schützenverein Lindenau 1888 | 37 |
| Forsthaus Krähenau | 41 |
| Funkmast Krähenau | 41 |
| Landratsamt/Rathaus Kaltenbach | 27 |
| Sportplatz Lindenau (Sammelstelle, später Bahnhof) | 37 |
| Halle 1 Gewerbegebiet Lindenau (Lore: nicht belegt) | 28 |
| Tafeln „Landkreis Rabenmark“, „Gesundheitsamt“, „Bundeswehr/Katastrophenschutz“, „Polizei Sperrgebiet Krähenau“, Survival-Graffiti | Kein eigenes Gebäude (Werbetafel/Deko) |
| Wegweiser, Orts-, Straßenschilder (Kap. 7) | Kein eigenes Gebäude (Schilder/Deko) |
| Rathaus-/Bahnhof-/Kirche-Aushänge | in 27, 18, 05 als Deko |
| Ordnungsamt Landkreis Rabenmark (Phase 4: im Kreishaus & Bürgeramt) | 27, 55 |
| Rabenmark-Verkehrsbetriebe (RVB) – Busbahnhof Kaltenbach | 55 |
| Kreisbauhof & Straßenmeisterei (B47 bei Lindenau) | 55 |
| Abfallwirtschaft Rabenmark (AWR) – Wertstoffhof Aschendorf | 55 |
| Kreisforstamt Rabenmark (Revier Birkenheim/Krähenau) | 55 (und 41) |
| Polizeiinspektion Außenposten Lindenau | 50 |
| FF Krähenau / Birkenheim / Aschendorf / Lindenau (Kreisfeuerwehr) | 04 (Hauptwache 51) |
| Rettungswachen Kaltenbach & Birkenheim (RRB) | 52 |
| Notfall-Sammelpunkte B47 und Zivilschutz-Bunker (Krisenstab) | 54 |
| Güterschuppen und Haltepunkte der RMB | 56 |
| Briefkästen der Rabenpost (18 im Landkreis) | 59 (Deko-Typ) |
| Umspannwerk B47 / Hochspannungstrassen | 58 |
| Heli-Pad Rabenmark-Klinikum | 52 (Zusatz zu 07) |

Alle übrigen Lore-Betriebe mit Tafel stehen in A). Ohne eigenes Gebäude bleiben nur Tafeln/Schilder/Deko und der Tourismusverband (Plakat). Radio Rabenmark 94,7 hat durch Phase 4 ein Funkhaus (71).

## Offene Entscheidungen [Offen]
(Aufgelöst durch Master S19: Lore bindend; Einmalig vs. Wiederholbar.)
1. **„15 Gebäudearten aus POI_PLAN“** (AGENTS.md): `POI_PLAN.md` fehlt auf dem PC. Kirche, Feuerwache, Krankenhaus, Militär sind in der Doku Stufe P4 bzw. Großbauten (Bauer 3 pausiert seit 10.12.).
2. **Konflikt S18 (ebenes Grundstück, Lord 10.12.) vs. Großbau-Notiz „Gefängnis/Militär nicht eingeebnet“:** S18 gilt, solange Lord nichts anderes sagt.
3. **Pause:** Gebäude-Bauer 1–3 ruhen; Priorität ist die Grundgerüst-Abnahme (STAND_10-12/11-12). Diese Pläne sind Vorrat für die Wiederaufnahme.
4. **Einordnung Einmalig/Wiederholbar** der Dateien 19–49 ist ein Vorschlag [Plan] nach der Regel oben; Lord kann einzelne Betriebe umstufen (z. B. Burger-Grill, Getränkemarkt, Forsthaus).
5. **Neue BuildingKind-Arten nötig** (nur POI-Designer, nur anhängen): Station (18), Bank/Büro (25, 26, 37), Hotel (39), Freizeitpark (38), Kino (31), Campingplatz (40), Steinbruch/Kalkwerk (45), Amt (27). Bis dahin die in den Dateien genannten Ersatz-Arten.
6. **Lore-Lücken: keine mehr bei den Spiel-Arten** (vgl. Regel 19): `School` (67) und `Prison` (69) haben durch Phase 4 Lore-Anker, `Police` durch Phase 3 (50). **Offene Lore-Details (keine fehlenden Pläne):** Halle 1 Lindenau unbelegt, Kino/Verlag/Büros teils ohne Adresse, Tourismusverband (`bb_43`) und Kreisgrenzen-Willkommensschilder nur Schilder/Plakate. Phase-4-Lore ist nur als Box-Datei vorhanden und nicht in `LORE_FIRMEN_MARKEN.md` eingetragen.
7. **Phase-3-Widersprüche/Unklarheiten:** Rabenmark-Klinikum (bb_58) vs. Kreiskrankenhaus (bb_24): ein Haus oder zwei? Hauptwache Kaltenbach (bb_57) vs. Gerätehaus Lindenau (Kap. 5.5); Naturcamping „Krähenau an der B47“ vs. Krähenau/L312; **Telefon-Doppelnummern:** 05341-4747 (Autohaus Böhmer und RMB-Auskunft), 05341-8800 (Vogt Logistik und Therme), neu 05341 / 1924 (Schachtanlage Glückauf und TSV Rabenmark 1924); **aufgelöst durch Phase 4:** 05341-2400 (Tageblatt-Abo und Klinikum), denn das Tageblatt hat jetzt 05341 / 2600; Kreisbank „Marktplatz 1“ neben Kreissparkasse am Marktplatz. Entscheidung Lord.
8. **Neue BuildingKind-Arten Phase 3 und 4:** Rettungswache, Kraftwerk, Bergwerk, Bad/Freizeit (63), Hotel (62), Postamt/Amt (59, 55, 70), Station (56), Funkhaus/Studio (71, 72), Flugplatz (75), Wasserwerk (76), Sportanlage (74), Kita (68). `School` und `Prison` existieren bereits im Enum. Neue Blöcke „Welle 7“ (JVA, Schule, Radio, Kontrollpunkt, Silo, Wasserwerk): Katalog auf dem PC nicht gefunden [Offen]. Nur POI-Designer.
9. **Phase-4-Unstimmigkeiten [Offen]:** St. Jakob: „Kirchgasse 2“/Pfarrbüro 2800 (bb_79) vs. „Kirchplatz 1“/1250 (bb_28); Tageblatt: „Rabenmärker Tageblatt, seit 1948, Druckhausstraße 6, Abo 2600“ vs. „Kaltenbacher Tageblatt, seit 1949, Abo 2400“; Kreishaus „Kreisplatz 1“ (bb_77) vs. Landratsamt Rathausstraße; Landhandel/Silo „Krähenau an der B47“ vs. Krähenau/L312, und Verhältnis zum Raiffeisen-Markt Krähenau; Standortdepot Rabenforst (bb_78) vs. Bundeswehr-Depot Krähenau; Autohaus Rabenmark „Industriestraße 12, Kaltenbach“ vs. Schröder Baustoffe „Industriestraße 12, Aschendorf“; Funkmast Krähenau vs. Sendemast Kaltenbach; Kino Lichtspiele vs. Raben-Lichtspiele; „Rabenbach“ (Stadion, Wasserwerk, Naturcamping) ohne Geografie. Sensibel: Kita-Inhalt/Kinder-Gegner nur nach Lord (Datei 68).



