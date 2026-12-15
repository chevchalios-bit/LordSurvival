# Bau-Blatt 06 – Rudis Werkstatt (Typ freie Kfz-/Schrauberwerkstatt)

Plan: `docs/poi_plaene/06_rudis_werkstatt.md` · `BuildingKind.Workshop` · wiederholbar, 5 Variationen (Master v19 S19 c) · ab `ls-gen-3.1` · Bauweise **Vollblock** (Lord 15.12., Master S23 a).
Zitat S19 c: „Jede wiederholbare Art braucht mindestens 3–5 deutlich unterscheidbare Bau-Variationen (anderer Grundriss …; andere Dachform; anderes Fassadenmaterial; Anbau und Eingangslage; Innenaufteilung).“
Zitat S23 a: „… komplett aus vollen 1×1×1-m-Blöcken gebaut, ohne dünne ¼-m-Wand-Flicken …“

## 1. Lore und Marke
- **[Lore, 8.1]** Rudis Werkstatt, Birkenheim, Am Sportplatz 5, 05341-7145. Freie Kfz- & Schrauberwerkstatt von Rudi: Reparatur, TÜV-Vorbereitung, Schweißarbeiten, Oldtimer & Landtechnik. Liegt bewusst abseits vom Autohaus Böhmer. Motto „Wenn’s klappert, komm zu Rudi!“. Im Spiel: Hebebühne, Werkzeug, Ersatzteile (Loot), Fahrzeugreparatur-Ort.
- **Lore-Ort (Name nur hier):** Birkenheim. Weitere Exemplare heißen generisch im Lore-Stil (z. B. „Kfz-Meisterbetrieb Weber“, „Schrauberei am Bahndamm“, „Landtechnik Ruppert“), nie „Rudi“ [Plan].
- **Billboard bb_45** „Schrauberstube der Rabenmark“, Gerüst **holz**: Das Holz-Gerüst mit Tafel (Gerüstblöcke `bb_block_holz_stuetze/riegel/strebe` + `bb_block_tafel_holz_*` ✓ im Katalog) steht **an der Straße vor dem Lot** (Lore-Ort) oder als handgemaltes Fassadenschild am Büro. Bei generischen Exemplaren: gleiches Holz-Gerüst, Tafel ohne Logo-Text „Rudi“ (nur Motto-Stil „Reparatur · Schweißen · TÜV“) [Plan].
- Lore-Nachbarn für Streugut [Plan, an Lore 2.7/8.1 angelehnt, nichts erfunden]: Kartons/Aufkleber „Kolben & Co.“ (Ersatzteile, Kaltenbach, bb_01) im Teilelager; TÜV-Plakat im Büro. Konkurrenz Autohaus Böhmer (bb_33) taucht **nicht** auf – bewusst abseits (Lore).
- Zeitgeist: 90er/2000er-Provinz, verblasst, gedeckt, nichts leuchtet (S19 a) → Anstrichpalette gedeckt (Rost, Oliv, Stumpfblau, Beigeputz).

## 2. Bauweise und Maße (Vollblock, 1 Block = 1 m)
Alle Maße außen, Wand = 1 Vollblock. Innenmaß = außen − 2.
**Abweichung vom Plan (begründet, S19 f):** Plan nennt Halle 10×8. Mit Vollblock-Wänden bleibt innen 8×6. Das reicht nicht für Hebebühne (Katalog 3×2, echt ca. 4 m breit, S23 c) + Fahrzeug (ca. 5 m lang) + Gehweg ≥ 0,8 m. **Empfehlung Halle 12×9 außen (innen 10×7)**, Lot-Obergrenze 15×14 bleibt eingehalten. Der Bauer darf auf 11×9 bis 13×10 variieren. [Plan, Prüfung durch Bauer: Torachse und Fahrzeugstellfläche im Grundrissbild nachweisen]

Geschoss: 4 Blöcke (3 licht + 1 Decke) im Büro-/Lagerteil; **Halle 4 licht + 1 Decke** (Gewerbe/Hallen 4 licht erlaubt, MASSSTAB 3.2). Tore 5×4 (Rolltor ✓), Tür 1×2, Fenster 1×1 (Brüstung 1,0 / Sturz 2,0).

## 3. Raumprogramm (Grundvariante V1) mit Lampenpflicht
| Raum | Maß innen | Inhalt (Zellen nach `MOEBEL_RASTER`) | Lampe (Lord 15.12.) |
|---|---|---|---|
| Werkhalle | 10×7 | Hebebühne 3×2 (Zweisäulen, Torachse davor), Werkbank 2×2×1 ×2 (Station, 2,1,1 laut Raster), Werkzeugwagen 1×1, Schweißtisch 2×1, Reifenregal 2×2, Ölfässer 1×1 ×2–3, Metallregal 1×2 (H 2) ×2, Prüfgrube 2×1 (nur V2/V4), Kompressor 1×1 | 3–4 Hallenleuchten (Hängeleuchte Käfig/Wanne) über Bühne, Werkbänken, Tor; 1 Arbeitsleuchte an Werkbank |
| Büro/Annahme | 2×2 bis 4×4 (innen) | Schreibtisch 2×1, Aktenschrank 1×1 (H 2), Bürostuhl 1×1, Kaffeemaschine auf Regal/Theke, Spind 1×1, TÜV-/Kalender-Plakate (Decals, Wand) | 1 Deckenleuchte (Hängeleuchte) + 1 Tischlampe |
| Teilelager | 2×2 bis 4×4 | Metallregale 1×2 ×3–4, Kisten/Kartons, Auspuff-/Teile-Stapel, Reifen | 1 Deckenleuchte |
| Personal-WC | 2×2 | WC 1×1, Waschbecken 1×1; genau 1 Tür (S23 c); Fliese Wand/Boden (`BMat.FlieseWand/FlieseBoden` ✓ S23 f) | 1 Wandleuchte |
| Vorhof | ≥6 tief | Geländetextur Kies/Beton (S7), Altreifen-Stapel, Teilestapel, Schrottzaun, Außenleuchte am Tor | 1–2 Außenleuchten (Tor, Büro-Tür) |
Alle Leuchten **intakt** leuchten nur gedeckt/schwach (Lore: nichts leuchtet grell); im Zustand Zerstört fallen ca. 50 % aus (Leuchten hängen schief/zerbrochen), Völlig zerstört 0 (Basis: Master 01d, Plan 06 Abs. 3).

## 4. Fünf Variationen (verbindlich unterscheidbar)
| Var | Baukörper/Grundriss | Dach | Fassade/Material | Eingang/Tor | Innenaufteilung (anders je Var!) | Vorhof-Charakter |
|---|---|---|---|---|---|---|
| **V1 Straßenhalle** | Halle 12×9 quer, Büro 4×4 links angebaut, Lager 4×4 hinten (L-Form) | flaches Satteldach + Oberlicht-Band | Putz (Beige) + Wellblech-Giebel | Rolltor 5×4 mittig, Büro-Tür zur Straße | Bühne mittig, Werkbänke links, Lager hinten | Kies, Reifenstapel, Holz-Gerüst bb_45 |
| **V2 Ziegelhalle** | Halle längs 9×13, Teilelager hinten, Büro im Winkel (T-Form) | Satteldach | Ziegel + Klinkersockel | Tor seitlich (Werkstatt-Schiebetor 3×3 ✓), Büro im Winkel | **Prüfgrube** statt Bühne + 1 Bühne, Lager durchgehend | Betonplatte, Ölflecken, Regentonne |
| **V3 Scheunenumbau** | Holzhalle 11×10 (Scheunentor 5×3), Büro im Anbau rückseitig | Satteldach, Holzschalung | Holz (Stülpschalung) + Blech-Flicken | Scheunentor zur Zufahrt, Büro rückseitig | Landtechnik (Traktor-Stellplatz), Heuboden-Galerie als Teilelager (2. Ebene) | Feldweg, Traktor-Wrack (nur mit Modell), Schrottzaun |
| **V4 Hinterhof** | Wohnhaus 8×8 vorn (2 Geschosse, Büro im EG, Wohnung OG) + Garagenhalle 8×10 hinten, Durchgang | Pultdach hinten, Satteldach vorn | Putz vorn, Wellblech hinten | Einfahrt durch Hofdurchgang (Tor 3×3), Haus-Tür zur Straße | Wohnung OG (Schlafzimmer, Küche, Bad, je 1 Lampe!), Halle klein mit Grube | Hinterhof eng, Wäscheleine, Oldtimer |
| **V5 Carport-Werkstatt** | Winkelbau: überdachter Arbeitsplatz (Stahlstützen, 8×5) + Halle 8×7 + Bürocontainer 3×4 | Wellblech-Pultdächer | Wellblech + Stahl | zwei Tore 4×3, Büro im Container-Look zur Straße | Offener Arbeitsplatz, Container-Büro, Teile im Seecontainer | Schotter, Container, Zaun mit Hoftor |
Pflicht je Variante: andere Kassen-/Büroposition, andere Hebebühnenlage, ≥2 verschiedene Wandbeläge innen (Putz, Blech, Fliese im WC, Tapete im Büro), Dielen/Beton + Teppich im Büro.
Nach S15: nie zwei gleiche nebeneinander; Abstand im Generator (Plan: Kleinbetrieb; Autohaus Böhmer nie direkt daneben).

## 5. Benötigte Blöcke, Modelle, Deko (Abgleich mit Katalog)
Ausführlich mit Status: `FEHLLISTE_06_rudis_werkstatt.md`. Kurzfassung:
- **Vorhanden (Katalog ✓):** Rolltor 3×3 / 5×4, Werkstatt-Schiebetor 3×3, Sektional-/Schwingtor 3×2, Industrie-Stahltür 1×2, Sicherheits-Rollladen 2×2, Hebebühne 3×2 (Zweisäulen), Prüfgrube 2×1, Reifenregal 2×2, Werkbank-Rollschrank 2×2, Ablaufrinne (gerade/Ecke/T), Hof-Metallzaun 2 m + Hoftor 3×2, Oberlicht-Klappe 2×1, Klima-Außengerät 1×1, Solarpanel 2×1, Lüftung (gerade/Bogen/Ende), Holz-Gerüst + Tafelteile bb_45, Fliesen WC.
- **Roh/Modell (Asset-Verteiler):** Werkbank rostig, Werkzeugwagen (`tool_cart`), Generator, Rostfass, Kanister, Schraubstock (`bench_vice_01`), Bohrständer (`old_drill_press`), alter Reifen (`old_tyre`), Stahlregal (`steel_frame_shelves`), Schreibtisch/Bürostuhl/Aktenschrank/Spind, WC/Waschtisch, Hänge-/Tischlampe (`_3c_tmp`), Kaffeemaschine/Espresso.
- **Fehlt (Block-Bauer, Details in Fehlliste):** Vordach Wellblech/Stahl (Gerade/Ecke/Ende), Rolltor 4×3 + Rolltor-Kasten/Zarge, Schrott-/Wellblechzaun, Lichtband-Oberlicht (Fest), Werkzeugwand 2×1, Schweißtisch, Hallenleuchte, Fassaden-Abschlussprofil Blech, Ölfleck-Decals, Brandschutz-/Kleinteile.
- **Fahrzeuge:** Hebebühne mit Auto, Traktor, Oldtimer **nur mit Modell** (Plan 06 Abs. 6, keine Platzhalter). Kandidaten roh: ZIS-42/Doomsday-Pickup/PAZ; Traktor fehlt → Asset-Suche.

## 6. Zustände (Plan 06 Abs. 3, Master 01d)
- **Intakt (fluchtartig verlassen):** Auto/Traktor auf Bühne (nur mit Modell), Werkzeug am Wandbrett, Overall am Haken, Koffer im Büro, Kaffeemaschine halb voll, 1 umgekippter Stuhl, offene Schubladen.
- **Zerstört:** ca. 70 % Scheiben kaputt, Tor verbogen/halb offen, 1–3 Dacheinbrüche (über der Bühne), Regale umgekippt, 2–4 Wandlöcher, Ölflecken (Decal), 30 % Möbel fehlen. `Settle` danach: nichts schwebt (bekannter Engine-Befund: OG-Deko in Ruine schwebt → Code-Auftrag, nicht Bauer-Mangel).
- **Völlig zerstört:** Betonplatte (Geländetextur), Torpfosten, Grundmauern 0–3 Zellen, Schutt, Fässer, keine Tür.

## 7. Nicht steril (GEGEN_STERIL) – Mindestpaket
Umfeldring (Altreifen, Teile, Kanister), Zaun mit Lücken, Zuweg, vernagelte Fenster (V2/V4), Wandschaden, Anstrichpalette, Streugut (Öl, Lappen, Kartons), Bewuchs (Gras durch Betonplatte), Innen ≥4 Deko-Teile je Raum. Kamine/Haustechnik nie vor Fenster/Tür (S14): Klima 1–2, Rinnen/Fallrohre, Gaskasten, Zählerkasten, Blitzableiter nein (Kleinbetrieb).

## 8. Offen / Entscheidungen
1. [Offen, Lord] Vollblock für Werkstatt gilt seit 15.12. (erledigt). Lampe je Raum gilt (erledigt).
2. [Offen, Bauer] Halle 12×9 statt 10×8 (Begründung Abschnitt 2) – Plan-Datei 06 bei Annahme nachführen.
3. [Offen] Traktor-/Oldtimer-Modell (Asset-Suche), Hebebühne mit Fahrzeug.
4. Namen: bb_45-Tafel „Rudi“ nur am Lore-Ort.
5. Master-Abgleich laut Mega-Prompt-Lückenliste: Plan-Datei vor Tier/Dramaturgie lesen; Bildpflicht (Grundrisse je Geschoss, Spielbilder vorher/nachher, 7-Days-Vergleich mit Werkstatt-POIs aus `poi/referenz_7days/AUSWERTUNG_7DAYS_POIS.md` – nicht vom Planer ausgewertet).

## 9. Eigene Blöcke (Pflicht-Einsatz, Lord 15.12.)
Gilt zusätzlich zu den Basisblöcken (Dachrinne Basis-Code, siehe Block-Designer-Plan). Richtwert je Gebäude:
| Eigener Block | Wo | Richtwert |
|---|---|---|
| Dachrinnen (gerade/Ecke/Ende) + Fallrohr (gerade/Knie/Auslauf) | Traufe Halle, Büro, Anbau; Fallrohr endet ≤2 cm über Boden oder in Regentonne | rund um alle Traufen, ≥2 Fallrohre je Baukörper |
| Ablaufrinne (gerade/Ecke/T) `ablaufrinne_*` | Hallentor-Vorzone, Hof | 6–12 m |
| Animierte Tore/Türen: Rolltor, Schiebetor, Sektionaltor, Stahltür | Halle, Lager | je Variante 1–2 Tore + 2 Türen |
| Sicherheits-Rollladen 2×2 | Büro-/Lagerfenster | 1–2 |
| Vordach Wellblech/Stahl (neu, WS-01/02) | V5 Hauptdach, V3 Anbau, Bürotür | je Variante ≥1 |
| Lüftung gerade/Bogen/Ende, Dach-Oberlicht-Klappe, Lichtband | Dach/Halle | 1–3 Lüfter, Oberlicht |
| Klima-Außengerät, Solarpanel (jedes 4. Haus), Zähler-/Gaskasten | Außenwand/Dach | Klima 1–2 |
| Hof-Metallzaun 2 m, Hoftor 3×2, Maschendraht-Zauntor | Grundstücksrand | umlaufend mit Lücken |
| Gerüst + Tafelteile (bb_45 Holz) | Straße vor dem Lot | 1 |
| Kanaldeckel, Müllcontainer, Wartungsklappe, Gitterrost-Steg (Grubenabdeckung) | Hof/Halle | je 1–2 |
| Fliese Wand/Boden (WC) | WC | 1 Raum |

## 10. Schilder und Billboards (Lord 15.12.)
| Schild | Ort | Motiv/Text | Block |
|---|---|---|---|
| Billboard bb_45 „Schrauberstube der Rabenmark“ auf Holz-Gerüst | an der Straße, ≥2 m vor Hofzaun, Blick zur Fahrbahn | Motiv bb_45 [Lore]; generische Exemplare: Tafel ohne „Rudi“, Stil „Reparatur · Schweißen · TÜV“ [Plan] | `bb_block_holz_*` + `bb_block_tafel_holz_*` ✓ |
| Fassadenschild (Wand-/Auslegerschild) | über Büro-Tür oder am Giebel, nicht vor Fenstern (S14) | Name + Telefon 05341-7145 nur am Lore-Ort; Motto „Wenn’s klappert, komm zu Rudi!“ [Lore] | WS-15 (fehlt) |
| Hofschild/Öffnungszeiten an Tor oder Zaun | am Hoftor | „Geöffnet/Geschlossen“, Preise nicht erfinden | WS-16 (fehlt) |
| Hausnummer | Büro-Wand | „5“ (Am Sportplatz 5) am Lore-Ort | Deko `Hausnummer` (Fab roh) |
| Verbotsschild, Parkplatz-Schild (Kunden) | Hof | generisch | WS-16 |
Alle Schilder verwittert, verblasst (S19 a, nichts leuchtet), in Zerstört schief/abgerissen, Völlig zerstört nur Pfosten.

## 6. Maßprüfung Ausstattung
Ausstattung und Stellflächen nach `MASSPRUEFUNG.md` geprüft (Lord 15.12. 12:03). Pro Raum Maßmarker (Fahrzeug, Hebebühne, Regal, Bett, Bänke …) und Rangierfläche einplanen; Räume < 2,5 m Kantenlänge zusammenlegen. Offene Punkte hier als [Offen] eintragen.

**Korrektur 15.12. 12:10 (Lord):** Hebebühne passte nicht in den 9×2-m-Streifen. Werkhalle jetzt 10×11 m mit zwei Hebebühnen (je 2,8×5,2 m plus Auto) im hinteren Teil, davor ≥ 3,8 m Rangierfläche hinter dem Rolltor 4×3, Reifenregal an der Rückwand, Werkbank an der Ostwand; Büro 5×8 mit Obergeschoss, Vordach 10×3. Siehe bilder_v3/06.png.

## 7. Varianten und Verfall
Mind. 3 Layout-Varianten nach den Achsen in `VERFALLSSTUFEN.md` (hier konkrete Varianten eintragen, [Offen] solange nicht geplant). Je Layout Verfallsstufen **V0 intakt, V1 leicht, V2 mittel, V3 stark verfallen, V4 halb eingestürzt in Stufen 25/50/75 %** (+ zerstört/völlig zerstört nach Master) mit den Bruch-, Dach-, Decken-, Schutt- und Überwuchsblöcken aus `VERFALLSSTUFEN.md`; Besonderheiten dieses Gebäudes (z. B. Kran, Silo, Becken, Turm, Glasfront) in Abschnitt 5 als Block-Zeilen ergänzen. Fenster/Türen sind eigene Blöcke.
