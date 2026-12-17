# Blockbedarf gesamt (Planer → Block-Bauer) – Stand 15.12.

Quelle: alle 78 Bau-Blätter + Haustypen-Tafel 49b, `FEHLLISTE_FAMILIEN.md`, `FEHLLISTE_MASTER.md`, `ABGLEICH_KATALOG_15-12.md`, Lord-Regeln bis 12:03 (Maßprüfung). Sortiert nach **Bau-Häufigkeit** (Zahl der Bau-Blätter, die den Bedarf nennen). Pflichten für ALLE Blöcke: Vollblock, Zustände heil/verwittert/beschädigt/zerstört (+umgekippt/verbrannt/überwuchert je Art), ≥3 Geometrie-Varianten, eigene Blöcke vor Fab (Möbel/Fahrzeuge: Fab, nur lokal), Lampen leuchten, Schilder mit austauschbarer Textur, Strom-Metadaten nach `docs/STROM_FALLEN_GESCHUETZE.md` §8. [Plan] = Planer-Vorschlag, [Lore] = Lore-Vorgabe.

## Teil A – Alt-Bedarf aus den Bau-Blättern (nachgezählt, 535 verschiedene `ls_block_*`-IDs)

| Rang | Gruppe | Blätter | IDs | Häufigste IDs (Blätter) |
|---|---|---|---|---|
| 1 | Schilder, Emblem, Pylon, Wegweiser, Aushang, Banner, Fahnenmast | 75 | 125 | `aufsteller_kreide_1x1` (2); `schild_oeffnungszeiten_tuer_1x1` (2); `schild_hofladen_sb_2x1` (1); `schild_hofname_torbogen_3x1` (1); `preisschild_kreide_holz_1x1` (1) |
| 2 | Regale, Lager, Theken, Schalter, Kassen | 31 | 56 | `hofladen_regal_holz_1x1` (1); `baeckerei_theke_glas_gerade_1x1` (1); `baeckerei_vitrine_kuchen_1x1` (1); `waage_kasse_1x1` (1); `schlauch_regal_2x2` (1) |
| 3 | Dach, Gaube, Erker, Vordach, Fassadengliederung, Schornstein | 30 | 55 | `erker_fenster_3x1` (3); `vordach_stahl_*` (3); `gaube_*` (2); `fassade_fachwerk_*` (2); `fachwerk_*` (2) |
| 4 | Silo, Tank, Rohr, Becken, Brunnen, Industrie, Kran | 28 | 37 | `halle_wand_vollblock_*` (2); `tankstelle_zapfsaeule_1x2` (1); `brunnen_hof_2x2` (1); `silo_klein_trichter_2x2` (1); `teigknetmaschine_1x1` (1) |
| 5 | Tore, Türen, Schranken, Poller, Zäune | 27 | 37 | `poller_*` (2); `schranke_einfahrt_*` (2); `kuehlraum_tuer_2x2` (2); `hofzaun_*` (1); `koppel_zaun_*` (1) |
| 6 | Bad, Sport, Gastro, Küche, Hygiene | 18 | 24 | `backofen_etagen_2x1` (1); `cafe_tisch_rund_1x1` (1); `funktisch_leitstelle_2x1` (1); `feldbett_1x2` (1); `kh_bett_1x2` (1) |
| 7 | Hof/Land: Stall, Heu, Scheune, Koppel, Garten | 5 | 16 | `stall_box_holz_2x2` (1); `heuballen_1x1` (1); `heuaufzug_luke_1x1` (1); `scheune_balken_binder_1x1` (1); `holzstapel_2x1` (1) |
| – | Sonstige/Einzelstücke | 67 | 185 | gebäudespezifisch, siehe jeweiliges Blatt |

Ruinen-/Zustandszeilen kommen in 76 von 78 Blättern vor (Familie 16 in `FEHLLISTE_FAMILIEN.md`).

Die Reihenfolge der gemeinsamen Familien (Schild, Wandsets, Dach, Hallen, Lampen, Anbau, Tür/Fenster, Regal, Theke, …) bleibt wie in `FEHLLISTE_FAMILIEN.md`; hier nur die neu gezählte Häufigkeit.

**Feste Regel (Lord 15.12. 20:06): Fenster und Türen sind eigene Blöcke, nie Wandblöcke mit Öffnung.** Wände werden ohne Fenster-/Türform angefordert (nur Wand, Ecke, Sockel, Giebel, Aussparung); Fenster (Rahmen, Glas, Läden, Sprossen, Stile, Zustände) und Türen (Blatt, Rahmen, Zustände offen/zu/kaputt) stehen als eigene Familien, ebenso Tore. Keine Wandform „fenster“ mehr anfordern.

**Einbaulagen (Lord 16.12. 06:03–06:05):** Fenster, Türen, Tore, Luken, Zäune, Geländer und Ähnliches gibt es je in drei Lagen im Block: mittig, vorne bündig, hinten bündig (ID-Teil `_mitte` / `_vorn` / `_hinten`). Die Bau-Blätter wählen die Lage je Fassade (außen bündig vorne, innen hinten bündig, Zaun mittig oder an der Grenze), der Block-Bauer baut alle drei.

**Container-Regel (Lord 16.12. 11:36):** Alles, was ein Behälter ist, also Schränke, Kisten, Kommoden, Theken, Regale, Spinde, Truhen, Tresore, Waffenständer, Schubladenmöbel, ist ein **Container zum Lagern bzw. für Loot** (Slots, Füllgrade sichtbar, Tür/Schublade animiert). In allen Funktion-Spalten und Bau-Blättern so führen; Spiellogik (Container, Loot-Tabellen) beim Spiel-Thread/Game Designer.

## Teil B – NEU seit FEHLLISTE_FAMILIEN (Lord 11:43–12:03, Mega-Prompt Q2/Q5)

| Prio | Familie | Formteile / Maße [Plan] | Zustände / Varianten | Gebäude |
|---|---|---|---|---|
| A | **Gliederung/Silhouette**: Erker (Kasten, Eck, rund) 1–2 m Tiefe, 2–4 m breit, 1–3 Geschosse; Zwerchhaus/Zwerchgiebel; Gauben (Sattel, Walm, Schlepp, rund) 1,5/2/3 m; Krüppelwalm; Mansard; Walm-/Pyramidendach 3 Spannweiten; Pult; Sheddach mit Glasband; Spitzhelm/Pyramide für Türme 4×4 bis 6×6; First-/Grat-/Kehlkappen; Attika; Gesims, Gurtband, Lisene, Sockel | Dachneigung ≥ 45° Regel, je Form 3 Spannweiten (6/8/12 m) | heil/Moos/beschädigt/Loch/eingestürzt, ≥ 3 Ziegel-/Blechfarben | alle 78, bes. 04, 05, 07, 10, 49/49b |
| A | **Dachaufbauten**: Schornstein (Ziegel, Stahl) 1×1 bis 1×4 hoch, Lüfter, Sat, Antenne, Oberlicht, Technikbox 3×3, Klima, Dachluke, Blitzableiter | Höhe 1–6 m | rostig/verschmutzt | alle Gewerbe, Krankenhaus, Supermarkt |
| A | **Regenrinne/Fallrohr** (Halbtiefe, Ende, Ecke, Stutzen, Knie, an Wandfläche) | Länge 1/2/4 m | rostig/abgerissen | alle mit Dach |
| A | **Vordach/Tankdach/Portal**: Flachdach-Vordach auf Stützen 3–8 m tief, 4–20 m lang, 3–5,5 m hoch; Eingangsvorbau Glas 6×3; Tankdach mit Zapfinsel-Raster | Spannweiten 4/8/12/20 m | heil/verwittert/eingestürzt/schief | 01, 04, 06, 07, 09, 10, 12, 15, 20 |
| A | **Boden-Familie** (Lord 12:01): Asphalt (Fahrbahn, Hof, Parkplatz; Risse, Flicken, Schlaglöcher, Öl), Kies/Schotter (Spurrillen, Pfützen, Bewuchs), Pflaster/Kopfstein, Betonplatten, Bordstein, Gully, Rampe, Kantenübergang zum Gelände | Flächen-Stempel 1×1 bis 8×8 (Geländetextur/Maske, kein Block, wo Welt es zulässt) | heil/rissig/überwuchert/kaputt | alle (v. a. Gewerbe, Ämter, Höfe) |
| A | **Straßenmarkierung**: Mittellinie, Randlinie, Haltelinie, Pfeile, Parkbuchten 2,5×5, Behinderten-Platz, Zebrastreifen, Fahrgasse | als Decals | verblasst/überfahren | alle mit Parkplatz/Straße |
| A | **Grundstücks-Pflanzen** (Lord 12:02): Laubbaum (3 Höhen 5–9 m), Birke, Nadelbaum (Fichte/Kiefer), Obstbaum, Trauerweide, toter Baum/Stumpf/umgekippt; Hecke (gerade, Ecke, Tor-Lücke, verwildert); Strauch, Brombeere, Blumen-/Gemüsebeet, Gras-/Unkrauttuft-Decals, Efeu/Wildwuchs an Wand, Dachmoos | Hecke 1/2/4 m, Baumkronen als LOD-fähige Props | gesund/verdorrt/überwuchert/gefällt | alle |
| A | **Grundstücks-Deko**: Zaun (Latten, Maschendraht, Metall, Bauzaun) inkl. Ecken/Tore/Pforte, Briefkasten, Mülltonne, Container, Kisten, Fässer, Paletten, Altreifen, Holzstapel, Bank, Laterne, Fahrrad, Wäscheleine, Spielgerät, Sandkasten, Autowrack (Fab) | je 3 Varianten | umgekippt/verrostet | alle |
| A | **Maßprüfung-Ausstattung** (Lord 12:03, `MASSPRUEFUNG.md`): Hebebühne 2-Säulen 2,8×5,2 (oben/unten), Werkbank, Reifenregal, Montiergerät, Kompressor, Ölfass-Rack; Zapfinsel 1,2×4,5 mit Zapfsäulen (Diesel/Super/E10), Preismast; Waschhallen-Portal; Supermarkt-Regal 1×8–10 (Trocken, Kühl, Tiefkühl), Kassenband, Einkaufswagenbox; Krankenbett 1×2,2, OP-Leuchte, Behandlungsliege; Kirchenbank 0,9×2,6 (Reihen); Feuerwehr: LF-/Lkw-Garagenstellplatz, Schlauchturm-Innenrost, Spind | Maße fix (Raster) | heil/verwittert/zerstört | 01, 04, 06, 07, 09, 10, 12, 20, 21, 22, 78 |
| A | **Verfallsstufen** (Lord 20:09, `VERFALLSSTUFEN.md`): Halb-/Viertel-/Dreiviertelblöcke, Wandstümpfe 1–3 m, Zahnkanten, Giebel-/Schornsteinreste, Dach mit Loch/Sparren/eingestürzt, Deckendurchbruch, Treppe abgebrochen, Schutthaufen 1×1/2×2/3×3 (Ziegel, Putz, Holz, Beton), Glassplitter, Wildwuchs/Baum durch Dach, Moos | je Wand-/Dach-/Deckenfamilie ≥ 3 Bruchformen | leicht/mittel/stark (V1–V3), halb eingestürzt V4 (25/50/75 %) + zerstört | alle 78 |
| B (später, nach Tankstelle/Werkstatt) | **P24 Militär-/Einsatz-Einrichtung** (Lord 16.12.): Etagenbett, Feldbett, Spind, Bürotisch, Klapptisch, Kartentisch, Lagetafel, Funk-/Kommandopult, Werkbänke Wartung/Reinigung/Reparatur, Teile-/Werkzeugschränke, Munitionskisten/-schränke, Waffenregale/-schränke/-tresor, Helm-/Rucksackregale, Container, Leuchten Decke/Wand/Flutlicht, Karten, Warnschilder; je Zivil-Variante (Polizei, Feuerwehr, Rettung, THW) | Details und Funktionsspalte (animiert/Container/Werkbank/Anzeige-Container) FEHLLISTE_MASTER §10; Spiellogik beim Spiel-Thread/Game Designer | Zustände + V1–V4, ≥ 3 Varianten | 08, 50–54, 69, 73 |
| B | **Zufahrts-/Hofelemente**: Schranke, Schiebetor 6–8 m, Drehkreuz, Waage, Verladerampe 1–1,5 m hoch, Tiefgaragenrampe | | | 08, 15, 17, 19, 28, 35, 42, 46, 65, 69 |
| B | **Wahrzeichen-Aufbauten** (einmalig): Riesenrad 18 m, Kühlturm 24 m, Sendemast 30–40 m, Förderturm 22 m, Silo 20–25 m, Hangartor 12×5, Heli-Pad Ø 12 | Segment-Bausatz, <10 000 Dreiecke je | heil/rostig/Ruine | 38, 45, 46, 58, 66, 71, 72, 75, 77 |


## Teil C – Lore: Firmenschilder, Wahrzeichen, Lore-Farben

**Einmalige Wahrzeichen** (im Kopf des Blatts als „einmalig“ markiert, max. 1× je Welt, Master S19 b): 05 Kirche St. Jakob + Gemeindehaus (Kaltenbach); 07 Kreiskrankenhaus / Rabenmark-Klinikum Kaltenbach; 08 Bundeswehr-Depot Krähenau (verlassen, Sperrgebiet); 09 Zapfhaus Rasthof B47 (+ Zapfhaus Tankstelle Kaltenbach-Süd); 12 Autohaus Böhmer (Kaltenbach-Süd, B47); 13 Landgasthof „Zum Goldenen Hirsch“; 22 Kfz-Betriebe (Kolben & Co., Reifen Bauer, Abschleppdienst Krause, Benzinhof). Alle übrigen sind wiederholbar bzw. Varianten.

**Firmenschilder je Blatt** (Textur austauschbar, Schriftblöcke; Lore-Namen unverändert aus dem Plan; vollständig im Abschnitt 3 des jeweiligen Blatts):

| Nr | Gebäude | Schilder / Billboards |
|---|---|---|
| 01 | Landtank 24h (freie Dorftankstelle) |  |
| 02 | Birkenhof (Typ Hofladen & Bauernhof) | bb_19 Holz-Gerüst „Birkenheim (Rabenmark)“ am Feldweg (Lore-Ort); Hofladen-Schild „Selbstbedienung rund um die Uhr“ [Lore] BH-01; „1903“ im Giebel (Lore-Ort) ✓ Schriftblo |
| 03 | Bäckerei & Café Müller (Typ Bäckerei) | / Schild / Ort / Block / /---/---/---/ / bb_15 Holz-Gerüst „Filiale Birkenheim · Rabenmark“ (Lore-Ort), generisches Holzschild bei Nebenexemplaren / Gehsteig vor dem Haus |
| 04 | Freiwillige Feuerwehr, Gerätehaus (Typ Feuerwehr) | bb_29 Gerüst standard an der Straße (Lore-Ort) / generisch; Giebel-Emblem (Helm/Flammen/Äxte) FW-01; Fassadenschild „Freiwillige Feuerwehr <Ort>“ FW-02; Torkennzeichnung  |
| 05 | Kirche St. Jakob + Gemeindehaus (Kaltenbach) |  |
| 06 | Rudis Werkstatt (Typ freie Kfz-/Schrauberwerkstatt) |  |
| 07 | Kreiskrankenhaus / Rabenmark-Klinikum Kaltenbach |  |
| 08 | Bundeswehr-Depot Krähenau (verlassen, Sperrgebiet) |  |
| 09 | Zapfhaus Rasthof B47 (+ Zapfhaus Tankstelle Kaltenbach-Süd) | bb_27 auf `geruest_v_doppelt` (an der B47-Zufahrt, ggf. zweite Tafel an der Gegenspur); Wegweiser „Zapfhaus Rasthof B47 · 2 km“ an der B47 (ZP-01); Pylon mit Schriftzug „ |
| 10 | Frisch & Nah (Typ Supermarkt/Nahversorger) | bb_11 auf Gerüst v_doppelt an der Hauptstraße (Lore-Ort), sonst generisches v_doppelt/standard; Pylon SM-01 (Parkplatz); Fassaden-Schriftzug „Frisch & Nah“ (Schriftblöcke |
| 11 | Waffen & Jagd Falk, Büchsenmacher (Kaltenbach, Jägerstraße 8) | bb_30 Tafel (Lore-Ort), Ausleger „Büchsenmacher“ (Hirschkopf/Fadenkreuz) WJ-01, Giebelornament Jagdmotiv (Vollblock-Relief) WJ-02, Aushang „Verkauf nur mit WBK“ WJ-03, Ha |
| 12 | Autohaus Böhmer (Kaltenbach-Süd, B47) |  |
| 13 | Landgasthof „Zum Goldenen Hirsch“ | bb_14 Gerüst v_doppelt/holz (Straße Dorfplatz); **Wirtshaus-Ausleger mit goldenem Hirsch** GH-01; Speisekarten-Aushang an der Tür GH-02; Zimmer-frei-Schild GH-03; Bierwer |
| 14 | Günters Mobilheimpark (Am Waldrand bei Birkenheim) | bb_46 Tafel am Eingang (Gerüst holz), Wegweiser „Rezeption“ MH-01, Stellplatznummern 1–10 (Pfahlschild) MH-02, Schild „Ruhig wohnen im Grünen“ (verblasst), Regelschild „R |
| 15 | Hammer & Nagel Baumarkt (Ausfahrt Kaltenbach-Süd) | bb_09 Tafel, Pylon BM-01 (Vollblock-Schriftblöcke, 8 m), Fassadenschrift „BAUMARKT“ (Buchstabenblöcke), Gangschilder (Abteilungsschilder hängend) BM-02, Öffnungszeiten, D |
| 16 | Krähenau Army & Outdoor Surplus (L312, Ortsausgang Krähenau) | bb_31 Tafel (Gerüst beschädigt), Fassadenschild „Krähenau Army & Outdoor Surplus“ (verwittert) AS-01, Aushang „Ankauf & Verkauf“, Schild „L312“ (Straßenschild), Preisschi |
| 17 | Schröder Baustoffe & Stahlhandel (Aschendorf, Industriestraße 12) | bb_10 Tafel „Seit 1951 in der Rabenmark“, Einfahrt-Schild SB-01, Firmenschild Büro, Torschilder „Einfahrt freihalten“, Gefahrenschilder (Kran), Hausnummer „12“. |
| 18 | Bahnhof Kaltenbach (RB 47 eingestellt, Notfall-Sammelstelle) | bb_32 + bb_60 Tafeln, Bahnhofsschild „KALTENBACH“ (Emaille) BF-01, Gleisnummern, Bahnsteigschild, Uhr, Wegweiser „Notfall-Sammelstelle Bahnhof Kaltenbach →“ (Lore), Fahrp |
| 19 | Rabenmark Center (Einkaufszentrum, Abfahrt Lindenau, B47) | bb_44 Tafel (Gerüst beschädigt), Pylon RC-01 „Rabenmark Center“, Graffiti-Block „NICHT BEI NACHT!“ + Pfeil (Lore-Wortlaut) RC-02, Wegweiser Abfahrt Lindenau, Mall-Verzeic |
| 20 | Autohof Krämer (B47) | bb_02 Tafel, Pylon AK-01 „Autohof Krämer“ (Dieselpreisanzeige), Wegweiser „· 2 km“, Graffiti „ÜBERLEBENDE → AUTOHOF KRÄMER“ AK-02, Duschen-/WC-Schilder, Lkw-Einfahrt-Schi |
| 21 | Autohaus Seidel (Lindenau) | Banner/Fensterfolie „0 % Finanzierung“ SE-01, Preisschilder-Ständer SE-02 (Windschutzscheiben-Zettel), Fassadenschrift „Autohaus Seidel“ (Name aus Lore), Wimpelkette. |
| 22 | Kfz-Betriebe (Kolben & Co., Reifen Bauer, Abschleppdienst Krause, Benzinhof) |  |
| 23 | Apotheke (Typ; Linden-Apotheke Kaltenbach, Löwen-Apotheke Lindenau) | bb_23 Holz-Gerüst (Lore-Ort) bzw. generisch; Leuchtkasten „Apotheke“ mit rotem **A**/Rautenzeichen als Ausleger AP-01; Notdienst-Schild am Fenster/Klappe AP-02; Öffnungsz |
| 24 | Praxen: Zahnarzt Dr. Weber (Lindenau) und Tierarzt Dr. Falkner (Birkenheim) | bb_25 Tafel Zahnarzt, Praxisschild Messing PX-01 (Name austauschbar), Tierarzt-Schild PX-02 (Hundkopf/Tatze), Sprechzeiten-Aushang, Barrierefrei-Symbol, Hausnummer „14“. |
| 25 | Bankfiliale (Typ; Volksbank Rabenmark eG, Kreissparkasse Kaltenbach) | bb_34 Volksbank-Tafel auf Gerüst (Lore-Ort); Fassaden-Schriftzug + Emblem als Reliefschild BN-01; Geldautomaten-Schild; Öffnungszeiten-Tafel; Hausnummer; Pylon (V2 Modern |
| 26 | Büros und Dienstleister (Kanzlei, Versicherung, Immobilien, Projektbau, Architekten) | Messing-Kanzleischild BU-01 (Austausch-Textur), Anker-Emblem BU-02, übermaltes Fensterschild „Sicher ist sicher“ BU-03, Aushang-Rahmen Immobilien BU-04, Baustellenschild/ |
| 27 | Landratsamt / Kreishaus Kaltenbach (Rathausstraße / Kreisplatz 1) | Amtsschild „Landratsamt“ LA-01 + „Kreishaus & Bürgeramt“ LA-02 (Marineblau/Gold), Wappen LA-03, Öffnungszeiten „Mo–Fr 8–12 Uhr“, Plakat „Aufschwung Rabenmark 2030“ (bb),  |
| 28 | Gewerbegebiet Lindenau, Hallen 1–6 | Hallenschilder „Halle 1–6“ GG-01, Firmenschilder (Austauschtextur) 2–6: Lurch-Logo GG-02, Vogt-LKW-Schild, Fakedoors-Banner „Echte Türen. Echte Fenster.“ GG-03, Roth-Flie |
| 29 | Baubedarf & Sanitär (Bergmann Bau & Werkzeug, Farben Kessler, Persis Jackson Bad & Co.) | bb_04, bb_50 Tafeln; Fassadenschrift „Bergmann“ BB-01; „Kessler macht's bunt“ + Farbkleckse-Schild BB-02; Dreizack-Logo BB-03; Öffnungszeiten, Verleih-Schild, Hausnummern |
| 30 | Möbelhaus Waldheim und Fokus Elektromarkt (Lindenau) | bb_12/bb_13 Tafeln; Pylon WH-01 „Möbel Waldheim“; Fassadenbuchstaben „FOKUS“ EM-01; Preisschilder, Abteilungsschilder hängend (= BM-02), „Tiefpreis-Garantie“-Banner EM-02 |
| 31 | Marktplatz Kaltenbach (Pizzeria, Buchhandlung, Modehaus, Tonis Bar, Kino/Stadthalle, Tageblatt/Druckhaus) | Pizzeria: Ausleger „Pizzeria da Marco“ + Leuchtschild MP-01, Speisetafel (Kreide, 7,90 €); Buchhandlung: Ausleger Buch MP-02, „Seit 1972“; Modehaus: Fassadenschrift MP-03 |
| 32 | Landmetzgerei & Partyservice Huber (Typ Metzgerei) | bb_42 Tafel (Lore-Ort), Ausleger „Metzgerei“ (Ochsenkopf/Schwein-Symbol) MZ-01, Preis-/Angebotstafel (Kreide) MZ-02, Lieferwagen-Hinweis „Partyservice“ (Schild), Hausnumm |
| 33 | Gastro unterwegs und Molkerei (Burger-Grill „Route 47“, Imbiss Anatolia, Birkenhof-Molkerei) | Pylon GR-01 „Route 47“ (Autobahn-/Highway-Optik), Drive-in-Menütafel GR-02, Preistafel „Döner 5,50 €“ GR-03, Molkerei-Schild + Milchkanne-Emblem GR-04, Hofverkaufs-Aushan |
| 34 | Privatbrauerei Kaltenbach und Getränkemarkt Durstlöscher | bb_03 Tafel, Fassadenschrift „Kaltenbacher Pils“ BR-01 (Ziegel-Emaille), Bierwerbe-Schild, Brauerei-Emblem, Pfandautomat-Schild, Getränkemarkt-Pylon BR-02, Hausnummern. |
| 35 | Landhandel und Brennstoffe (Keller Landmaschinen, Agrarhandel Grünfeld, Raiffeisen-Markt, Fuchs Brennstoffe) | bb_20, bb_38 Tafeln; Firmenschilder KE-01 (Keller), GF-01 (Grünfeld), RM-01 (Raiffeisen mit Ähre), FB-01 „Fuchs Brennstoffe & Propan“ (Fuchskopf); Gefahrstoff-Schilder (P |
| 36 | Preisfuchs Discount und Gartencenter Grünberg | Preisfuchs-Pylon mit Fuchskopf PF-01, „Billiger geht's nicht“-Banner PF-02, Preisschild-Optik (Gelb/Rot-Schilder), Gartencenter-Schild GC-01, Pflanzschilder. |
| 37 | Lindenau: Fahrschule Wendt, Schützenverein 1888, Sportplatz | Fahrschulschild (L-Schild-Emblem) FS-01, Vereinsschild „Schützenverein Lindenau 1888“ SV-01, Sportplatz-Eingangsschild SP-01, Notfall-Sammelstelle-Tafel (Lore bb, verwitt |
| 38 | Ferienland Birkental (verlassener Freizeitpark, Birkenheim) | Wegweiser braun touristisch FL-01, Eingangsschild „Ferienland Birkental“ (Buchstabenblöcke, verwittert) FL-02, Graffiti „DIE TOTEN LEBEN!“ FL-03, Plakat bb_05, Preistafel |
| 39 | Freibad Birkenheim und Hotel Waldblick & Tagungszentrum | bb_39 Tafel, Hotelschild WB-01 „Hotel Waldblick“, braunes Wegweiserschild, Zimmernummern WB-02, Fluchtweg-Schilder, Freibad-Eingang FB-01 „Freibad Birkenheim · Sommer 3,5 |
| 40 | Camping Krähenwald (Krähenau) | Braunes Hinweisschild „Camping Krähenwald“ CK-01, Platzregeln-Tafel CK-02, Stellplatznummern (= MH-01), Kiosk-Schild, Angelverbot-/Angelschein-Schild. |
| 41 | Krähenau: Forsthaus, Funkmast, Waffen & Jagd Wolfsberg, Holzhof Tann, Baustelle B47-Ausbau | Forsthaus-Schild (Waldamt) FK-01, Wolfsberg-Ausleger (Wolfskopf) FK-02, Holzhof-Schild FK-03, Baustellenschild/Umleitung Brenner FK-04, Funkmast-Warnschild, Hochsitz-Schi |
| 42 | Gewerbepark Aschendorf (Park GmbH & Co. KG, Kranz, Stahlmann, Womsch & Klatsch) | Pylon Gewerbepark (Mietflächen) GP-01 (Austauschtafel „zu vermieten“), Kranz-Schild GP-02, Stahlmann-Schild, Womsch-Emblem Abrissbirne+Zahnrad GP-03, Bauzaun-Banner, Haus |
| 43 | Handwerk: Elektro- & Heizungsbau Stark, Nielson vom Dach, Elektro Gruber | bb_37/49/51 Tafeln; Stark-Blitz-Schild HW-01, Nielson-Dachhaus-Schild HW-02, Gruber-Blitz-Ausleger HW-03, Notdienst-Aushang, Hausnummern 4/3/24. |
| 44 | Bauernhof Äpfelbach (K8 bei Birkenheim) | bb_53 Tafel, Hofladen-Schild „Frisch vom Baum“ AB-01, Apfel-Emblem, Preis-Kreidetafel, Wegweiser „Hofladen“ (K8), Hausnummer. |
| 45 | Aschendorfer Kalkwerk (Steinbruch) | Werksschild „Aschendorfer Kalkwerk“ KW-01, Warnschilder Sprengung/Steinschlag, Einfahrt-Waage, Werksverkehr. |
| 46 | NordChem Kaltenbach (Chemiewerk, abgesperrt) | „NordChem“ Werksschild NC-01, Gefahrstoff-Raute-Set NC-02 (Lore-neutral, nur Symbole), „Abgesperrt“-Schilder, Absperrband. |
| 47 | Wohnpark Sonnenhang (Kaltenbach-Nord, halbfertig) | Großes Baustellenschild bb_06 (Projekt, Bauherr, Architekt, Förderung) SO-01, Vertriebs-Schild Hahn SO-02 („zu verkaufen“), Straßen-/Hausnummern, Bauzaun-Banner. |
| 48 | GaLaBau Click & Clack und Gerüstbau Falk | Click-&-Clack-Emblem (Spaten, Schere, Eiche) GB-01, Torschild, Falk-Schild mit rot-weißer Plane GB-02, Hausnummern. |
| 49 | Generische Gebäude: Wohnhäuser, Scheunen, Schuppen, Ställe, Hütten |  |
| 50 | Polizeiinspektion Rabenmark (Hauptwache Kaltenbach, Außenposten Lindenau) | Wachenschild mit Silberstern PO-01 (Austausch, kein Originalwappen), „Notruf 110“-Tafel, Aushang Sperrgebiet Krähenau, Hausnummer, Parkverbot-Schilder. |
| 51 | Kreisfeuerwehr Rabenmark – Hauptwache Kaltenbach | Emblem Helm/Flammen/Äxte FW-01, „Notruf 112“-Tafel, Aufschrift „Freiwillige Feuerwehr – Mach mit!“ FW-02, Hausnummer, Hydrantenschild. |
| 52 | Rettungsbund (RRB) und Heli-Pad am Rabenmark-Klinikum | Emblem Lebensstern RB-01, „Notaufnahme“-Wegweiser, „Landeplatz“-Schild, Wache-Schild Blaugrün, Hausnummer. |
| 53 | Technischer Hilfsdienst Rabenmark (THR) Ortsverband Aschendorf | Emblem Zahnrad/Deich/Welle TH-01 (Blau/Ockergelb), Schild „THR Aschendorf“, Hausnummer. |
| 54 | Kreis-Krisenstab: Notfall-Sammelpunkt B47 und Zivilschutz-Bunker | Schild „im Ernstfall dort melden!“ KS-01, „Zivilschutz“-Schilder KS-02, Sammelpunkt-Tafel, Meldetisch-Aushang, Pfeile. |
| 55 | Öffentliche Dienste: Ordnungsamt, Busbahnhof (RVB), Kreisbauhof, Wertstoffhof (AWR), Kreisforstamt | Amtsschilder OD-01, RVB-Haltestellenschild + Linienschild OD-02, Streusalz/Bauhof-Schild, Wertstoffhof-Tafel (Öffnungszeiten, Sortier-Piktogramme) OD-03, Verkehrszeichen- |
| 56 | Rabenmark-Bahn (RMB): Hauptbahnhof, Güterschuppen, Haltepunkte | Emblem Flügelrad RM-01, Haltepunkt-Schild „Lindenau“/„Aschendorf“ RM-02 (Austausch), Fahrplanaushang RB 47, „Im Stundentakt durchs Tal“-Plakat, Auskunft-Nummer. |
| 57 | Stadtwerke Rabenmark (SWR) Kundenzentrum | Emblem Blitz & Tropfen SW-01, Störungsdienst-Aushang 05341/4400, Hausnummer. |
| 58 | Energieverbund Rabenmark – Kraftwerk Süd und Umspannwerk B47 | Werksschild Energieverbund EV-01, Hochspannungswarnschild EV-02, Zutritt-verboten, Anlagenplan. |
| 59 | Rabenpost – Postamt Kaltenbach und Briefkästen | Emblem Rabe mit Posthorn PA-01, „Rabenpost“-Fassadenschrift, Leerungsschild am Briefkasten PA-02, Öffnungszeiten, Hausnummer „2“. |
| 60 | Kreisbank Rabenmark – Hauptstelle und Filialen | Emblem Tanne über Rabe KB-01, Fassadenschrift „Kreisbank Rabenmark“ (Tannengrün/Gold) KB-02, Geldautomat-Schild, Öffnungszeiten, Hausnummer. |
| 61 | Büro- & Gewerbepark Rabenmark-Nord | Pylon mit Mietflächen-Tafel (Lore-Wortlaut) BN-01 (= GP-01 Austausch), Firmenschilder-Wand im Foyer BN-02, Vermietungs-Banner, Hausnummern. |
| 62 | Waldhotel & Gasthof „Zur Alten Eiche“ (Birkenheim) | Emblem Eichenblatt WE-01, Wirtshausausleger WE-02 (GH-01), Biergarten-Schild, Zimmer-Schild, Hausnummer. |
| 63 | Rabenmark-Therme & Freizeitpark Lindenau | Schild „Therme“ + „Familienkarte 14 €“ + „täglich 9–21 Uhr“ (Lore) TH-01, Kassen-Preistafel, Rutschen-Regeln, Wegweiser Lindenpark. |
| 64 | Naturcamping Rabenbach-Aue (Krähenau) | Schild „Naturcamping Rabenbach-Aue“ NA-01, Platzregeln (CK-01 teilen), Feuerstellen-Schild. |
| 65 | Kaltenbacher Basalt- & Schotterwerk | Werksschild Basalt BW-01, Warnschilder (KW-01), Kipper-Einfahrt, Waage. |
| 66 | Schachtanlage „Glückauf Aschendorf“ (Bergbaugesellschaft Rabenmark) | Emblem Förderturm/Schlägel/Eisen GL-01, Wegweiser „Führungen Sa & So“ GL-02, „Glückauf“-Schild, Zechenschild. |
| 67 | Gesamtschule & Berufskolleg Kaltenbach (Schulzentrum) | Schulschild „Gesamtschule & Berufskolleg Kaltenbach“ SC-01 (Dunkelblau/Ocker), Emblem Buch/Doktorhut SC-02, Anmelde-Aushang (Lore-Wortlaut), Raumnummern SC-03, Fluchtplan |
| 68 | Kita Rabennest Kaltenbach | Emblem Rabennest KT-01, Schild „Kita Rabennest“ KT-02 (Petrol), Hort-/Krippe-Schilder, Hausnummer 4. |
| 69 | JVA Rabenmark-Nord | Emblem Waage/Gittertor/Rabe JV-01, Schild „JVA Rabenmark-Nord“, Sperrzonen-Schilder JV-02, Besuchszeiten-Aushang, Zellenblock-Nummern. |
| 70 | Amtsgericht Kaltenbach (klassizistisch) | Schild „Amtsgericht Kaltenbach“ AG-01, Tafel „Justiz & Sicherheit“ (geteilt mit 69) AG-02, Wappenfeld AG-03, Sitzungs-/Raumschilder, Hausnummer. |
| 71 | Radio Rabenmark 94,7 – Funkhaus & Sendemast | Emblem Mast/Schallwellen/Rabe RA-01, Senderschild „Radio Rabenmark 94,7“ RA-02, „ON AIR“-Leuchtschild RA-03, Frequenzanzeige, Hausnummer. |
| 72 | Rabenmark-TV (RMTV) – Sendestudio Kaltenbach | Emblem Fernseher/Rabe TV-01, Schild „Rabenmark-TV“, „Rabenmark aktuell – 18:30“ TV-02, „Aufnahme läuft“-Leuchte. |
| 73 | Standortdepot & Übungsplatz Rabenforst | Emblem Eichenzweige/Rabe DE-01, Sperrgebiet-Tafeln DE-02 (aus `_schilder`), Kontrollpunkt-Schild, Wache-Tel., Schießbetrieb-Warnung DE-03. |
| 74 | TSV Rabenmark 1924: Stadion am Rabenbach und Kreishalle Kaltenbach | Emblem Rabe/Fußball/Lorbeer TS-01, „Stadion am Rabenbach“ TS-02, Spielplan-Tafel (Sonntag 14 Uhr) TS-03, Kreishalle-Schild, Kassenpreise. |
| 75 | Verkehrslandeplatz Rabenmark (Aschendorfer Feld) | Emblem Flugzeug/Rabe/Windsack VL-01, Schild „Verkehrslandeplatz Rabenmark“ VL-02, Pistenkennzeichen 08/26 VL-03 (Decal), Flugbetrieb-Aushang (Sa & So), Funkfrequenz-Tafel |
| 76 | Wasser- & Klärwerk Rabenbach (Stadtwerke Rabenmark) | Emblem Tropfen im Zahnrad WK-01, Schild „Wasser- & Klärwerk Rabenbach“ WK-02, Warnschilder Chlor/Gefahrstoff (nur Symbole), Besucher-Hinweis „Besichtigung nach Termin“, S |
| 77 | Landhandel Rabenmark & Getreidesilo Krähenau | Emblem Ähren/Silo/Rabe LH-01, Schild „Landhandel Rabenmark“ LH-02, Annahme-Schild „Erntezeit täglich“, Waage-Hinweis. |
| 78 | Autohaus Rabenmark & KFZ-Prüfstelle Kaltenbach (Industriestraße 12) | Emblem Lenkrad/Schlüssel/Flügel AR-01, Fassadenschrift „Autohaus Rabenmark“ AR-02, Prüfstelle-Schild „KFZ-Prüfstelle“ AR-03, Plaketten-Hinweis, Hausnummer. |

**Lore-Farben:** Die Blätter nennen keine festen Firmenfarben, Farbe/Logo je Schild kommt aus dem Billboard-Katalog (`_billboards`, 85 Stück, PC). Planer-Bitte an den Block-Bauer: Schilder-Blöcke mit austauschbarer Hauptfarbe und Logo-Textur bauen (Lore-Farbe als Materialparameter), damit ein Block mehrere Marken trägt. **Entschieden (Lord 15.12. 20:43):** Markenfarben dürfen Planer und Block-Bauer selbst wählen (je Firma eine stimmige Hauptfarbe, Logo-Textur austauschbar). Einzige Vorgabe: **Lursch's 3D Druck (bb_48, Gewerbegebiet Lindenau, Blatt 28) bekommt Grün.**

## Teil D – Vorschlag Bau-Reihenfolge nach Häufigkeit
1. Schildfamilie + Pylon/Wegweiser (43 Blätter) und Dach-/Gliederungsfamilie (Teil B Zeile 1–3, alle Blätter).
2. Boden-Familie, Straßenmarkierung, Pflanzen und Deko (Teil B, alle Grundstücke, Lord-Wunsch 12:01/12:02).
3. Vollblock-Wandsets, Tür-/Fenster-Stile, Lampen (alle).
4. Hallen-Set, Vordach/Tankdach, Maßprüfung-Ausstattung (Werkstatt/Tankstelle/Supermarkt zuerst, danach Autohäuser).
5. Regale/Theken/Schalter (15 Blätter), Zufahrtselemente.
6. Spezialfamilien (Silo/Tank/Rohr, Gittermast, Gleis, Rohbau, Sport/Bad) und Wahrzeichen-Aufbauten.
7. Ruinen-Zustände je Familie laufend mitbauen, Häfen zuletzt.

**Abgleich:** Zahlen in Teil A sind Zählung der in den Blättern genannten IDs, nicht der vorhandenen Blöcke; den Ist-Abgleich (vorhanden/teilweise/fehlt) macht der Planer neu, sobald der Block-Bauer seine Ist-Zahlen meldet.

## Zusatz 16.12.: Strom-Geräte (siehe FEHLLISTE_MASTER §12)
Herd, Mikrowelle, Toaster, Kühlschrank, Kaffeemaschine u. ä. als Familie „Strom-Gerät“ (Container + Crafting-Station, Knoten `strom_in`, an/aus-Zustand). Bedarf in allen Wohnhaus-Blättern und Gastro/Kantine.

## Zusatz 17.12.: Steckdosen und Lichtschalter (siehe FEHLLISTE_MASTER §13)
Fertige Assets (Fab/BlenderKit/CC0), keine Texturmalerei. Je Raum ≥1 Schalter neben der Tür (1,05 m, Schlossseite), Steckdosen nach Nutzung. In allen Bau-Blättern bei Raumausstattung vorsehen.
