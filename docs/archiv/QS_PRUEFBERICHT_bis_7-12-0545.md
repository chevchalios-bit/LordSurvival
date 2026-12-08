# QS-Prüfbericht: Abgleich mit Masterdokument v17

**Rolle:** Controller/QS (Kapitel 13e, Z. 1061) · **Geprüfter Stand:** main `5b14b49` = M2-0.26.0 · **Datum:** 06.12.2026 · **Nachprüfung:** `da6a5e0` = M2-0.27.0
**Grundlage:** `LordSurvival_Master_v17.txt` (Zeilenangaben beziehen sich auf diese Datei), Code unter `game/src`, `docs/BOARD.md`, `docs/UEBERGABE.md`, `docs/MEILENSTEINE.md`, `docs/STUDIO.md`.
**Methode:** Code gelesen und gegen den Dokumenttext gehalten. Nicht gespielt, nicht gebaut (keine Grafik in der Prüfumgebung). Jede Aussage nennt die Code-Stelle.

Prioritäten nach 13d (Z. 1027): **P0** Datenverlust, Absturz, nicht baubar · **P1** nächster spielbarer Meilenstein · **P2** Erweiterung, Feinschliff.
Vorbild-Regel (Z. 47): Mechanik darf sich an 7 Days to Die / Undead Legacy orientieren, Inhalte (Namen, Texte, Rezepte, Modelle) bleiben eigen.

---

## A. Abweichungen im bereits Gebauten (korrigieren)

| Nr | Prio | Kapitel / Zeile | Soll laut v17 | Ist im Code | Korrektur |
|---|---|---|---|---|---|
| QS-A1 | P1 | 08 Grundspiel, Z. 369 | Handarbeit, Lagerfeuer, **Schmiede mit internem Materialbestand**, Werkbank, **Chemie**, **Betonverarbeitung** mit eigenen Eingaben und Arbeitszeiten | `Crafting.cs:8` kennt nur `Hand, Lagerfeuer, Werkbank`. Schmiedearbeit (Blech aus Schrott + Holzkohle, Spitzhacke, Vorschlaghammer) läuft an der Werkbank, Wissen „Schmieden“ wird an der Werkbank geübt (`Crafting.cs:51–62`, `Main.cs:2232`) | Stationen Schmiede (Materialbestand: Schrott/Erz einschmelzen, daraus Teile ziehen), Chemiestation, Betonmischer ergänzen; Metallrezepte an die Schmiede verlegen |
| QS-A2 | P1 | 06 Gegenstände, Z. 329; 12 Oberfläche, Z. 917; 08 Auftrag, Z. 365 | Inventarfenster mit Teilen, Stapeln, Sortieren, Sperren, Vergleichen, Schnellleiste, Ablegen, Containertransfer; Herstellung als Fenster mit Filter nach Name, Kategorie, Verfügbarkeit (wie Vorbild: Handherstellung im Inventar/Charakterfenster) | Es gibt **kein Inventarfenster**. Handherstellung über eigene Taste H (`Main.cs:788`). Schnellleiste fest verdrahtet: 1 = Essen, 2 = Wasser, 3 = Verband, 4 = Schiene (`Player.cs:377–401`). Rezeptliste ohne Filter (`Main.cs:2295–2298`) | Inventarfenster (Tab/I) mit Raster, Masse, Behältertransfer; Handherstellung als Reiter darin; frei belegbare Schnellleiste; Rezeptfilter |
| QS-A3 | P1 | 04 Bearbeiten, Z. 215 | Geformte Baublöcke mit Varianten, Kopieren von Form und Drehung, **Materialstufen**, Beschädigung, Reparatur, Rückbau (wie Vorbild: Bauteil/Rahmen erst herstellen, dann setzen, dann mit Material aufwerten) | Bauteile werden beim Setzen direkt aus Brett + Nägel bzw. Blech bezahlt (`BaseBuilder.cs:55–61`). Kein herstellbares Bauteil im Inventar, keine Aufwertung Holz → Stein/Beton → Stahl, keine Varianten/Farbe | Bauteile als Gegenstände herstellen (Hand/Werkbank), mit Bauteil in der Hand setzen, mit Werkzeug und Material eine Stufe aufwerten |
| QS-A4 | P1 | 04 Statik, Z. 219; 02a Geometrie, Z. 179 | Masse, Tragfähigkeit, Bodenanbindung aus Material und Nachbarschaft; **nach Änderungen betroffene Verbindungen neu bewerten** | `Grounded` wird nur einmal beim Setzen bestimmt (`BaseBuilder.cs:20, 132`) und nie neu geprüft. Gräbt man das Gelände darunter weg oder zerstört das tragende Hausteil, bleibt der Eigenbau stehen. Statik rechnet nur Spannweite (Holz 3 / Blech 5), keine Masse oder Last | Bodenkontakt bei jeder Grabung und jedem zerstörten Weltbauteil im Umkreis neu prüfen; Last nach Masse, nicht nur nach Abstand |
| QS-A5 | P1 | 02 Zustände, Z. 157; 02 Versorgung, Z. 153 | Infektion als zeitabhängiger Zustand mit Behandlung; unterschiedliche Wasserquellen | `EffectType` (`Survival.cs:6`) hat **keine Infektion**. Antibiotika werden hergestellt, verkauft und als Belohnung vergeben, haben aber **keine Wirkung**. Brunnenwasser („Durst +30, Ruhrgefahr“, `Inventory.cs:17`) **lässt sich nicht trinken**, Ruhr wird nirgends ausgelöst | Infektion durch Biss (wie Vorbild: steigt langsam, Antibiotika stoppen); Brunnenwasser trinkbar mit Ruhrchance |
| QS-A6 | P1 | 05 Versorgung, Z. 319 | Feuerstelle mit Zubehör, **Brennzeit** und Ausgabefächern | Holz ist bei jedem Lagerfeuer-Rezept eine Zutat (`Crafting.cs:46–48`), kein Brennstofffach, keine Brennzeit, kein Zubehör (Topf, Rost) | Brennstofffach mit Brennzeit; Kochtopf/Rost als Zubehör, das Rezepte freischaltet |
| QS-A7 | P1 | 06 Gegenstände, Z. 329; 08 Erhaltung, Z. 377 | Gegenstände mit Instanz, **Qualität und Zustand**; Zustand und Qualitätsrang getrennt | Inventar speichert nur Menge je Art (`Inventory.cs:45`). Werkzeuge und Waffen verschleißen nicht, keine Qualität, keine Wartung | Werkzeug/Waffe als Instanz mit Zustand 0–100 und Qualität 1–6, Verschleiß bei Benutzung, Reparatur |
| QS-A8 | P2 | 09a Schwierigkeitsstufen, Z. 413–415 | Stufe ergibt sich aus Gebäudeart, Ortsgröße und Lage | Eilauftrag erhöht die Stufe um 1 (`Quests.cs:453`), Suche senkt sie um 1 (`Quests.cs:384`) | Stufe nur nach 09a; Eile als Zeitlimit, nicht als Stufe ausweisen (oder Regel ins Dokument aufnehmen lassen) |
| QS-A9 | P2 | 09a Gegner je Stufe, Z. 419 | Wächter am Zielgebäude ab Stufe 1 (3, 5, 8 …) | Bergen in Gebäuden erst ab Stufe 3 bewacht (`Quests.cs:440`) | Wächter auch in Stufe 1–2 |
| QS-A10 | P2 | 02 Tod, Z. 161; 04 Basis, Z. 223 | Bettplatz als Wiedereinstieg | Wiedereinstieg nur „am Hof“ (`Hud.cs:316`), kein Bett im Eigenbau | Bettplatz bauen und als Wiedereinstieg setzen |

## B. Dokumente und Ablauf (13a, 13d, 13e)

| Nr | Prio | Zeile | Befund | Korrektur |
|---|---|---|---|---|
| QS-B1 | P1 | 13e Dokumente, Z. 1093 | Das verbindliche **Master v17 liegt nicht im Repo**, `docs/` enthält nur v16 | `LordSurvival_Master_v17.txt/.docx` nach `docs/` übernehmen |
| QS-B2 | P1 | 13a Übergabe, Z. 965 | `UEBERGABE.md` widerspricht sich: Kopf sagt M2-0.26.0, Abschnitt „Stand“ sagt „M2-0.3.0, nur in der Entwicklungskopie“, Tests 28/28 statt 35/35, „Nächster konkreter Schritt“ stammt noch aus M1 | Stand, Testergebnis, offene Fehler und nächsten Schritt auf M2-0.26.0 bringen |
| QS-B3 | P1 | 13e Grundsatz, Z. 1049; 13d Board, Z. 1023 | Board nennt nur „Verantwortlich“, **nicht die abnehmenden Rollen**. Keine Aufgabe ist „freigegeben“, Rollenabnahmen werden nicht dokumentiert | Spalte „Abnahme durch“ ergänzen (nach Z. 1089), Abnahmen je Rolle eintragen |
| QS-B4 | P2 | 13d Versionen, Z. 1039; STUDIO.md | Ungeprüfte Stände sollen als technischer Checkpoint `-cp` gekennzeichnet sein; alle M2-0.x tragen kein `-cp`, obwohl nicht am PC gespielt | Kennung `-cp` verwenden, bis Lord am PC abnimmt |
| QS-B5 | P2 | 13f, Z. 1111 | Inhalte aus M4/M5/M6 laufen unter M2-Versionsnummern, `MEILENSTEINE.md` zeigt bei M2 noch „M2-0.3.0“ | Meilensteintabelle nachziehen |
| QS-B6 | P2 | Vorspann, Z. 13; 13 Speichern, Z. 939 | Spielprofil (Grundspiel/UL) wird beim Anlegen der Welt nicht gespeichert; neue Generatorversionen machen alte Spielstände unbrauchbar (UEBERGABE M2-0.14.0), Migration fehlt | Entscheidung Lord: ein Profil (eigenes, UL-nah) festschreiben; Spielstand-Migration vorsehen |


## Nachprüfung M2-0.27.0 (`da6a5e0`, 06.12.2026)

Im Code bestätigt erledigt: **A1** (Schmiede mit Bestand, Chemie, Betonmischer), **A2** (Rucksackfenster Tab/I mit Reiter Herstellen seit 0.26.1, freie Schnellleiste, Rezeptfilter), **A3** (Bauteile werden an Werkbank/Schmiede/Betonmischer hergestellt, Aufwerten), **A4** (Halt nach Graben/Zerstörung neu geprüft, Masse und Last), **A5** (Infektion, Antibiotika, Ruhr über Brunnenwasser), **A6** (Brennstoff mit Brennzeit, Kochtopf als Zubehör). Offen: A7–A10, B1–B6.

| Nr | Prio | Kapitel / Zeile | Befund | Korrektur |
|---|---|---|---|---|
| QS-A11 | P1 | 07 Probe, Z. 359 („Jeden Fortschritt bis zu einer erreichbaren Startquelle zurückverfolgen“); 14 Datenabgleich, Z. 1125 („Kreise ohne Einstieg“) | Stein gibt es nur beim Graben **mit Spitzhacke** (`Main.cs` Grabertrag), nicht in Beute, Handel oder von Hand. Lagerfeuer braucht 3 Stein, Schmiede 8 Stein. Die Spitzhacke selbst entsteht nur an der Schmiede. Ein neuer Spieler (Start: Rohr, 2 Konserven, 2 Wasser, Verband) kann so weder Lagerfeuer noch Schmiede bauen, bis er zufällig eine Spitzhacke findet (Scheune 3 %, Werkstatt 5 %). Außerdem verbraucht der Werkbank-Bausatz das einzige Startrohr, also die Startwaffe | Steine von Hand sammeln (Oberfläche, Bachbett, Feldrand) oder Stein auch beim Graben mit Schaufel/Hand; Werkbank ohne Rohr oder Rohr auch aus Beute; Test, der jedes Rezept bis zu einer Startquelle zurückverfolgt |

## C. Noch nicht umgesetzt (laut Reihenfolge 13f später, nur zur Nachverfolgung)

Biome mit eigenen Ressourcen und Gefahren (01, Z. 61), Karte mit Kartennebel, Kompass, Wegpunkte (01), Schwimmen und Atemluft (02, Z. 149), Tiere und Jagd (10, 05), Blutmond (10, Z. 471, als Nächstes geplant), Anbau (05), Erze und Bergbau (05, Z. 311), Erfahrung, Level, Fertigkeiten und Forschung (07, Z. 347–351), Elektrik (11), Klang (12), Einstellungsmenü und Tastenbelegung (12, Z. 917–921), Mehrspieler (13), Fahrzeuge (11–11j, bewusst zurückgestellt).

## D. Übereinstimmend geprüft (Stichproben)

- Wanderhorden 10b: Intervall 6–24 h, Klassen 55/30/12/3 % mit 40–79/80–149/150–249/250–400 (`HordeDirector.cs:49–53`) ✓
- Ortsdichte 10a: Wildnis 5–15, Dorf 25–50, Kleinstadt 60–100, Wohnviertel 120–180, Innenstadt 200–300 je 250 × 250 m (`Population.cs:20–27`) ✓
- Aufträge 09a: Stufennamen, Gebäudestufen inkl. Kleinstadt +1, Großstadt 4, Stadtkern 6, Ruine +1, Bunkerstufen 2/3/5/6, Wächter 3/5/8/12/18/26, Zähigkeit 1/1/1,2/1,4/1,7/2 (`Quests.cs:53–58, 124–139`) ✓; ein aktiver Auftrag je Spieler (`Main.cs:2098`) ✓
- Autosave 13b: 5 min, 10 Generationen (`Main.cs:1222`, `SaveSystem.cs:108`) ✓
- Herstellung 08: Warteschlange, Abbruch mit einmaliger Rückgabe, volle Ausgabe hält an, fehlende Zutaten/Wissen einzeln erklärt (`Crafting.cs`) ✓

## Nachprüfung M2-0.27.1-cp (`4c762de`, 06.12.2026)

Im Code bestätigt erledigt: **A11** (Stein/Lehm von Hand und mit Schaufel, Werkbank-Bausatz ohne Rohr, Test „Fortschritt“), **B1** (v17 in `docs/`), **B2** (Übergabe aktuell), **B3** (Board-Spalte „Abnahme durch“), **B4** (Kennung `-cp`), **B5** (Meilensteine), **B6** (Profil UL gespeichert, Speicherformat 2 mit Migration). Offen: **A7** (Zustand/Qualität/Verschleiß), **A8–A10**. Vor dem Blutmond Kap. 10, Z. 471 beachten.

## Nachprüfung M2-0.28.0-cp (`905e84f`, 06.12.2026)

Im Code bestätigt erledigt: **A7** (Einzelstücke mit Qualität 1–6, Zustand, Verschleiß, Wartung), **A8** (Stufe nur nach 09a), **A9** (Wächter ab Stufe 1), **A10** (Schlafsack als Wiedereinstieg). Damit sind A1–A11 und B1–B6 umgesetzt.

| Nr | Prio | Kapitel / Zeile | Befund | Korrektur |
|---|---|---|---|---|
| QS-A12 | P1 | 06 Gegenstände, Z. 329 („Typ, Instanz, … Qualität, Zustand … erhalten“); 02 Tod, Z. 161 | Vom Bau-Thread selbst gemeldet: Der Rucksack an der Todesstelle speichert nur Mengen, Werkzeuge kommen mit Standardqualität „einfach“ zurück. Qualität und Zustand gehen beim Tod verloren | Einzelstücke (Qualität, Zustand) im Rucksack mitspeichern; Test Tod → Aufnehmen → gleiche Stücke |

## Nachprüfung M2-0.29.0-cp (`763d6ec`, 06.12.2026)

Im Code bestätigt: **A12** (Rucksack speichert Einzelstücke), **Blutmond** nach Kap. 10, Z. 471 (`Actors/BloodMoon.cs`: Intervall 7 und Zufallsfenster ±1 getrennt, Warnung 18 Uhr, Nacht 22–4 Uhr aus der Weltuhr, Gruppenstufe beim Beginn, Budget, Höchstzahl, Wellen, Ersatzspawns ohne Doppelzählung, `DoneDay` gegen Doppelstart, eigener Zeitplan neben 10b).

| Nr | Prio | Kapitel / Zeile | Befund | Korrektur |
|---|---|---|---|---|
| QS-B7 | P1 | Priorität, Z. 51; 13f, Z. 1111 und 1115 | Als Nächstes sind Fahrzeuge (M3) geplant. Laut v17 beginnt M3 erst, wenn Welt, Gebäude und Zombies **spielbar abgenommen** sind, also am Referenz-PC gespielt und nach 10d gemessen. Seit M2-0.3.0 ist kein Stand auf dem PC gespielt oder gemessen worden | Entscheidung des Auftraggebers: erst Begehung/Messung am PC oder Fahrzeuge jetzt; im zweiten Fall Abweichung in der nächsten Fassung des Masterdokuments festhalten |
| QS-C1 | P2 | 10c Einstellungen, Z. 541 | Blutmond-Intervall, Fenster, Budget und Höchstzahl sind feste Konstanten | in Welteinstellungen einstellbar machen |
| QS-C2 | P2 | 10 Blutmond, Z. 471 | Blutmondgegner folgen nicht in Bunker (vom Bau-Thread selbst gemeldet); Koop-Gruppenstufe erst mit M7 | auf dem Board führen |

## Nachprüfung M2-0.29.1-cp (`22537f3`, 06.12.2026)

Bestätigt: **B7** umgesetzt (Lord 06.12.: erst am PC spielen und messen, M3 geparkt auf `wip-fahrzeuge`), **C1** (Blutmondwerte einstellbar). `MESSANLEITUNG.md` deckt die Teststrecke nach 10d ab (Szenen, 3 × 10 min, Kaltstart getrennt, Fahrt als ungetestet).

| Nr | Prio | Zeile | Befund | Korrektur |
|---|---|---|---|---|
| QS-B8 | P2 | 10d Freigabe, Z. 571 | Anleitung wertet eine Szene nur als „erreicht“, wenn auch das längste Einzelbild ≤ 8,33 ms ist. v17 trennt: „erreicht“ nach Ziel p99 ≤ 8,33 ms; das längste Bild entscheidet nur, ob ein **echtes Minimum** bestätigt wird | Beide Angaben getrennt ausweisen: erreicht/unterschritten (p99) und echtes Minimum ja/nein (Max) |

## Nachprüfung M2-0.30.0-cp Gewässer (`a63199a`, 06.12.2026)

Bestätigt gegen die vorab gemeldeten Vorgaben: Wasser im Generator mit Versionsstand und Migration (Z. 57), Abstand zu Bunkern/Kellern/Stollen mit Test über 5 Seeds (Z. 143), Schwimmen mit Atemluft, Gepäck und Ausdauer (`Player.cs` SwimStep, Z. 149), Wasserquellen mit Ruhrgefahr (Z. 153), Abkochen (Z. 319), Wasser nur in Mulden und nicht auf Straßen (Z. 657), Horde umgeht Teiche (10b), Bilder vorhanden, grafische Abnahme offen bis PC (Z. 1035). Keine Fahrzeugarbeit auf main (Lords Entscheidung vom 06.12.).

| Nr | Prio | Zeile | Befund | Korrektur |
|---|---|---|---|---|
| QS-B9 | P2 | — | Board M2-26 und Commit nennen „Kapitel 16“, das es in v17 nicht gibt (gemeint: 11b, Z. 657) | Kapitelangabe berichtigen |
| QS-B10 | P2 | Vorbilder, Z. 47 | Für den Testbetrieb kommen fremde Grundmodelle (MakeHuman CC0, Mixamo) und später gekaufte Modelle (Lords Entscheidung vom 06.12.). v17 verlangt eigene Modelle; fremde Spieldateien sind nicht betroffen | Lords Entscheidung in die nächste Fassung des Masterdokuments aufnehmen und eine Lizenzliste in `docs/` führen |

## Hinweis Beta-Test (M2-0.29.1-cp), geprüft am Code von `a63199a`

| Nr | Prio | Kapitel / Zeile | Befund | Korrektur |
|---|---|---|---|---|
| QS-A13 | P1 | 05 Gewinnung, Z. 311 („Holz, Stein, Lehm, Erze, Brennstoffe und Schrott nach Material, Werkzeugklasse, Fertigkeit und Abbaustufe auszahlen“) | Vom Beta-Test gemeldet, im Code bestätigt: Bäume lassen sich nicht fällen, und zerstörte Hausteile, Möbel oder Wracks geben keinen Werkstoff. Holz und Schrott kommen nur aus Beute, vom Händler und einmalig unter losen Brettern. Nur Stein und Lehm entstehen beim Graben | Bäume fällen (Axt besser als Machete, Faust kaum), Baumstumpf bleibt, Holz nach Baumgröße; zerschlagene Bauteile, Möbel und Wracks geben Holz, Schrott, Stein nach Material; Ertrag nach Werkzeug und Qualität; gespeichert |

## Nachprüfung M2-0.31.0-cp (`4074ebd`, 06.12.2026)

Bestätigt: **B9** (Kapitelangabe 11b), **B10** (`docs/LIZENZEN.md`), Test-Zombies nach 04a/10e (8 Varianten, zwei Detailstufen, ein MultiMesh je Variante und Stufe, Tempo an die Bewegung gekoppelt, Vorschaubilder in `lordsurvival/bilder/M2-0.31.0-cp/`). Abnahme Grafiker/Performance bleibt bis zum PC-Test offen.

### Vorgaben für M2-27 Blockwelt (vor Beginn geprüft)

| Nr | Prio | Zeile | Hinweis |
|---|---|---|---|
| QS-B11 | P2 | 13d Priorisierung, Z. 1027 | M2-27 ist als P0 eingetragen. P0 heißt laut v17 Datenverlust, Absturz oder nicht baubarer Stand. Eine große Erweiterung ist P1 (nächster spielbarer Meilenstein). Ist es Lords ausdrücklicher Wunsch, das so zu vermerken |
| QS-B12 | P1 | 13e Abnahme, Z. 1089 | Neue Gebäudearten brauchen die Abnahme von Designer, Grafiker, **Performance** und Beta. In M2-27 fehlen Performance und Grafiker in „Abnahme durch“ |
| QS-B13 | P2 | Board M2-11 | M2-11 („Voxel nur bei Bedarf, Entscheidung Lord“) ist durch Lords Entscheidung zu M2-27 überholt und sollte darin aufgehen |
| Vorgabe | – | 04, Z. 215–227 | Terrain und geformte Blöcke unterscheiden; Kopieren von Form/Drehung, Vorschau, Varianten, Farbe, Texturseiten, Materialstufen. Statik aus Masse, Tragfähigkeit, Nachbarschaft. Probe: belastete Plattform über einer **Chunkgrenze**, Stütze entfernen, Region neu laden |
| Vorgabe | – | 04a, Z. 237; 04b, Z. 259 | Raster nur für die Zerstörbarkeit: Gelände, Böschungen, Straßenränder bleiben natürlich, Bruchflächen zeigen Innenmaterial; Licht reagiert auf entfernte Wände |
| Vorgabe | – | 09, Z. 387 | POI mit Schwierigkeit, Zugängen, alternativen Wegen, Auslösern, Schlafgruppen, Endbereich und Beute; alle bestehenden Aufträge, Bunker, Keller, Treppen müssen in der Blockwelt erhalten bleiben |
| Vorgabe | – | 10, Z. 463; 10e, Z. 583 | Wege nach Blockänderungen lokal neu bewerten; Zombies schlagen Blöcke ein; Leistung bei 600 Zombies trotz Blockänderungen (Messung) |
| Vorgabe | – | 01 Probe, Z. 69; 13, Z. 939 | Gleicher Seed = gleiche Welt; neue Generatorversion mit Migration oder sauberer Ablehnung alter Stände; Blockänderungen gespeichert und nach Neustart gleich |

## Nachprüfung M2-0.32.0-cp (`aab9f82`, 06.12.2026)

Bestätigt: **A13** (`World/Harvest.cs`: Bäume fällen mit Werkzeugklasse, Axt neu, Holz nach Baumgröße, Stumpf gespeichert; Bauteile, Möbel, Trümmer geben Werkstoff nach Material, Werkzeugklasse und Qualität), **B11** (M2-27 P1), **B12** (Abnahme Designer, Grafiker, Performance, Beta), **B13** (M2-11 überholt). Entwurf `docs/BLOCKWELT.md` übernimmt die Vorgaben. Offen nach Liste C: Fertigkeit beim Ertrag (07), Erze und Bergbau, Wracks (mit M3).

## Nachprüfung M2-0.33.0-cp (`b0cc3c3`, 06.12.2026)

Bestätigt: Blockkatalog mit 10 Formen und 4 Materialien, herstellbar an den passenden Stationen (08), Kollision nach Form, Drehung, Vorschau, Statik mit Spannweite und Masse je Material, Aufwerten (04 Z. 215–219). Bilder in `lordsurvival/bilder/M2-0.33.0/`.

| Nr | Prio | Zeile | Befund | Korrektur |
|---|---|---|---|---|
| QS-A14 | P2 | 04 Bearbeiten, Z. 215 | Es fehlen noch: **Form und Drehung eines Blocks übernehmen** (Pipette), **Farbe** und **Texturseiten** (je Seite eigene Oberfläche). Varianten und Materialstufen sind vorhanden | mit M2-27b nachziehen |

---

# Umstellung auf Masterdokument v18 (gilt ab 06.12.2026, ersetzt v17)

Ab hier beziehen sich Zeilenangaben auf `LordSurvival_Master_v18.txt`. Abgleich der Stellen „neu/geändert in v18“ mit main `b0cc3c3` (M2-0.33.0-cp).

| Nr | Prio | Kapitel / Zeile (v18) | Befund | Korrektur |
|---|---|---|---|---|
| QS-B14 | P1 | 13e Dokumente, Z. 1249 | v18 liegt nicht im Repo (`docs/` hat v16 und v17) | v18 (.txt und .docx) nach `docs/` übernehmen, README/STUDIO auf v18 verweisen |
| QS-B15 | P1 | 13e UI-Designer, Z. 1221; Abnahme, Z. 1245 | Rolle UI-Designer fehlt in `STUDIO.md` und auf dem Board. Änderungen an der Oberfläche brauchen die Abnahme von UI-Designer und Beta. Der Beta-Test läuft jetzt in der Cloud, der PC dient nur der Messung | STUDIO.md und Board ergänzen, offene Oberflächenaufgaben mit „UI-Designer + Beta“ führen |
| QS-A15 | P1 | 12a, Z. 1061–1073 | Rucksackfenster, Stationsfenster, Händler, Aushang und Tagebuch sind ohne Vergleichstafel zum Vorbild Undead Legacy entstanden. v18 verlangt je Fenster zuerst eine Vergleichstafel und erst nach deren Abnahme die Umsetzung | Für jedes bestehende Fenster eine Tafel nachholen (Rucksack zuerst), dann angleichen; keine neuen Fenster ohne abgenommene Tafel |
| QS-A16 | P1 | 04d Vielfalt, Z. 365 | Es gibt 10 Formen in 4 Materialien. Es fehlen Dachfirst, Türrahmen, Spiegeln sowie die Materialstufen Putzmauerwerk, Stahlbeton und Stahl und die Oberflächenvarianten Tapete, Fliese und Putzfarbe. Ziel ist mindestens die Vielfalt des Vorbilds | im Board M2-27b führen; Zählung Formen × Material × Oberfläche gegen das Datenregister ausgeben |
| QS-A17 | P1 | 04d Leistung, Z. 381 | Eigene Bauteile erhalten je Teil eine eigene Kollisionsform (`Structures.AddLive` → `AttachShape`). Die Zusammenfassung je Abschnitt ist auf dem Board noch offen | vor den Häusern aus Blöcken umsetzen, Messung in der Innenstadt |
| QS-A18 | P2 | 05 Gewinnung, Z. 391 | Ein gefällter Baum verschwindet nur (`TerrainManager.Fell`). v18 verlangt, dass der Stamm in Schlagrichtung fällt und je nach Baum weitere Stoffe als Ertrag gibt; bisher gibt es nur Holz | Fallen des Stamms in Schlagrichtung, Zusatzertrag je Baumart (eigene Stoffe) |
| Hinweis | – | 01d, Z. 165; 10f, Z. 689 | POI-Arten in drei Zuständen und Trefferreaktionen mit Ragdoll sind geplant (M2-27, M1-16c). Prüfpunkte: Zustände reproduzierbar aus Seed, Aufträge, Bunker und Keller in jedem Zustand nutzbar; Ragdoll mit Startwert 32, Unterschied zwischen Kopf, Rumpf und Bein | – |

Bestätigt nach v18: Handherstellung nur im Rucksack ohne eigene Taste (08, Z. 453), Bauteile an getrennten Stationen, Bäume fällen und Abbau gibt Material (Grundfunktion), Kompass im HUD, Reihenfolge laut 13f (Blockwelt als Nächstes, M3 erst nach PC-Abnahme).

**Nachtrag v18 (neu erzeugt, main `7a5fdda`):** 10f umfasst jetzt Gore und Blut (Z. 689–725), 13e die Rolle VFX Artist (Z. 1223) und die Abnahme „Effekte: VFX, Performance, Beta“. Zeilenangaben oben auf die neue Datei berichtigt. **B14 erledigt** (v18 in `docs/`). **B15 teilweise**: STUDIO.md ergänzt, auf dem Board fehlen UI-Designer und VFX Artist noch in „Abnahme durch“ (z. B. M1-16c Trefferreaktion → VFX, Performance, Beta).

## Leistungsziel 143 FPS (v18, main `01a1124`)

Lord hat das Ziel auf 143 echte FPS bei 1440p angehoben (Bildbudget ≈ 6,99 ms, v18 Z. 25). Prüfung des Codes:

| Nr | Prio | Kapitel / Zeile (v18) | Befund | Korrektur |
|---|---|---|---|---|
| QS-A19 | P1 | 10e Welt und Netzwerk, Z. 683 („Eingabe und Kamera unabhängig vom festen Simulationstakt aktualisieren“); 13 Windows, Z. 1103 | Physik läuft mit 120 Takten/s (`project.godot`), die Spielfigur samt Kamera bewegt sich nur in `_PhysicsProcess` (`Player.cs:119`), ohne Interpolation. Bei 143 Bildern/s zeigen manche Bilder keine Bewegung, das Bild ruckelt trotz hoher FPS | Physik-Interpolation einschalten (`physics/common/physics_interpolation`) oder die Kamera im Bildtakt nachführen; alternativ Takt ≥ 144. Probe nach 11a Z. 789: gleiche Bewegung bei 60, 120 und 143 FPS vergleichen |
| QS-A20 | P1 | 10d, Z. 25 | Code und Tests rechnen noch mit 8,33 ms: `Main.cs:1896` („Ziel 8,33 ms“), `FrameStats.cs:11/30`, `TestRunner.cs:340` (Simulationsanteil). Laut Bau-Thread offen | Budget zentral als 6,99 ms führen, Anzeige, Messlauf, Pflichttest und Test-Grenzen anpassen |

## Beta-Test M2-0.33.0-cp (Hinweise, Zuordnung zu v18)

Vom Beta-Thread an den Bau-Thread gemeldet, hier dem Dokument zugeordnet (Protokolle: `lordsurvival/betatest/M2-0.33.0-cp/`):

| Nr | Prio | Kapitel / Zeile (v18) | Befund |
|---|---|---|---|
| QS-A21 | P1 | 04b, Z. 305 („Geschlossene Decken und Wände verhindern sichtbares Durchleuchten“); 04c Bunkermotiv, Z. 339 | Löcher in 92 von 94 Bunkern mit Blick ins Freie, schon seit 0.32.0. Die Tests über 5 Seeds (QS-01) haben das nicht erkannt: Bunker-Test um eine Dichtheitsprüfung (Strahlen aus jedem Raum) erweitern |
| QS-A22 | P1 | 02a Bewegungen/Steuerung, Z. 229 | Leiter: oben kommt man nicht hinunter, unten führt W wieder hinauf statt von der Leiter. Rauchtest nutzt offenbar eine andere Eingabe als der Spieler: Leiter-Probe mit normaler Eingabe in den Rauchtest |
| QS-A23 | P2 | 12, Z. 1059 („deutsche Texte skalierbar“) | Hilfezeile unten rechts ragt über den Bildrand |
| Hinweis | P1 | 04a Figuren | T-Pose der Zombies auf Lords PC, in der Cloud nicht nachstellbar. Da der PC laut v18 der Messung dient, muss das vor der Messung geklärt sein (Import der Animationstexturen am PC prüfen, z. B. Format/Kompression der VAT) |
| QS-A24 | P1 | 10 Wahrnehmung, Z. 555 | Zombies folgen auf Brücken dem Gelände darunter statt der Fahrbahn und stehen 7 m unter dem Spieler (Beta B-5, Lords eigener Fund). Zombie-Höhe muss begehbare Flächen (Brücken, Dämme, Obergeschosse) berücksichtigen; Test: Zombie folgt dem Spieler über jede Brücke einer Welt |

## Nachprüfung M2-0.34.0-cp (`36f1962`, Stand main `b7e918c`)

Bestätigt: **A17** (Kollision geformter Blöcke je 16-m-Abschnitt als ein Netz, M2-27c), **A21** (Bunkerwände geschlossen, neuer Test `BunkerSealed`), **A15** als Board-Aufgabe UI-01 angelegt (Vergleichstafeln vor Umsetzung), **B15** (UI-Designer/VFX in der Abnahme). **A16 teilweise**: 12 Formen × 7 Materialien (neu Türrahmen, Dachfirst, Putz, Stahl, Stahlbeton); offen Spiegeln, Oberflächen (Tapete, Fliese, Putzfarbe) und die Zählung gegen das Datenregister.
Weiter offen: **A19** (Physik 120 Hz ohne Interpolation), **A20** (8,33 ms in `Main.cs:1924`, `FrameStats.cs`, `TestRunner.cs:341`), **A22** (Leiter), **A23**, **A24** (Zombies unter Brücken), A14, A18, C2.

## Nachprüfung M2-0.35.0-cp (`f2cf5ed`)

Bestätigt: **A19** (Physik-Interpolation an, Kamera im Bildtakt aus der interpolierten Lage), **A20** (`FrameStats.TargetFps = 143`, `BudgetMs` zentral, HUD/Messlauf/Simulationsgrenze abgeleitet), **A22** (Leiter), **A23** (Hilfezeile), **A24** Grundfall (Zombies auf Brückenfahrbahn, Test `BridgeZombies`; offen: alle Brücken einer Welt, Obergeschoss, Blockbauten). A16-Rest auf Board M2-27b.

| Nr | Prio | Kapitel / Zeile (v18) | Befund | Korrektur |
|---|---|---|---|---|
| QS-A25 | P1 | 10e, Z. 683; 04a Figuren (Bewegung „auch in großen Gruppen überzeugen“) | Die Zombie-Simulation rechnet im Physiktakt (120/s, `Main.cs:1327`), der Renderer übernimmt in `_Process` die Lage ohne Zwischenwert (`ZombieRenderer.Refresh`, `_sim.X/Z`). Die Kamera ist jetzt interpoliert, die Zombies nicht: bei 143 Bildern/s springen nahe, laufende Zombies sichtbar (jedes 6. Bild ohne Fortschritt) | Vorherige Lage je Zombie speichern und im Renderer mit `Engine.GetPhysicsInterpolationFraction()` mischen (nahe Stufe genügt); dasselbe für Händler und andere selbst bewegte Figuren prüfen |

## Nachprüfung 63a5c90 (M2-0.36.0-cp, 6.12. 12:15 UTC)

Bestätigt: **A25** (Zombies im Bildtakt: `ZombieRenderer` mischt mit `Engine.GetPhysicsInterpolationFraction()` über `ZombieSim.Lerped`), **V5** teilweise (Schnellleiste 10 Plätze, `Player.QuickSlots = 10`; Mausrad-Wechsel kommt mit UI-PR #3). VFX V1 passt zu 10f Startwerten (Decals 256, Pools 64, Gore-Stufe 0–2 in `VfxSettings`).

| Nr | Prio | Kapitel / Zeile (v18) | Befund | Korrektur |
|---|---|---|---|---|
| QS-V10 | P1 (offen) | 10f, Z. 733–773 | Gore-Daten (Trefferzone, Wundart) vorhanden, aber sichtbarer Gliedmaßenverlust und Folgen (einhändig, kriechen), Wunden im Zombieshader (Einhängepunkt 6) und Ragdoll fehlen noch | Mit Board M1-16c umsetzen |
| QS-V6 | P1 (offen) | 12a Z. 1123; 10f | Gore-Stufe ist nur im Code einstellbar, nicht im Optionsmenü | Mit Hauptmenü/Optionen (UI-PR #3) anbinden |
| QS-P3a | P2 | 04c Z. 379 | UI-PR #3 bringt Schrift Barlow (SIL OFL) und 67 Symbole; in `docs/LIZENZEN.md` noch nicht eingetragen | Beim Einbau eintragen |
| QS-P3b | P1 | 06 (Gürtel/Rucksack); 12a Z. 1119 | UI-PR #3 speichert die Reihenfolge der Plätze noch nicht | Platzbelegung im Spielstand sichern |
| QS-P3c | P1 | 12a Z. 1131 (V8) | UI-PR #3 nur Maus/Tastatur; Gamepad-Bedienung fehlt | Fokusführung für Gamepad vorsehen |

## Nachprüfung 5240c3f (M2-0.37.0-cp Neue Oberfläche, 6.12. 13:15 UTC)

Bestätigt: **V6** Gore-Stufe im Einstellungsfenster und an `VfxSettings` angebunden (`MainUi.cs:114`), Einstellungen gespeichert; **Gürtelbelegung** im Spielstand (`SaveData.Quick`, alte Stände auf 10 aufgefüllt); **V7** Karte (M) mit Luftbild und Wegpunkten im Spielstand. Erstmals mit Bildprüfung (`bilder/M2-0.37.0-cp`).

| Nr | Prio | Kapitel / Zeile (v18) | Befund | Korrektur |
|---|---|---|---|---|
| QS-V5 | P1 (offen) | 12a Z. 1119 | Mausrad wechselt den aktiven Gürtelplatz nicht; es gibt keinen aktiven Platz (Tasten 1–0 verbrauchen direkt) | Aktiven Platz mit Mausrad und Markierung im Gürtel |
| QS-A26 | P2 | 04c Z. 379; QS-B10 | Schriften Barlow (SIL OFL, `game/assets/ui/fonts/`) und die UI-Symbole (`game/assets/ui/icons/`) fehlen in `docs/LIZENZEN.md` | Zeilen ergänzen (Quelle, Lizenz, Nennung) |
| QS-A27 | P2 | 12a (lesbare Anzeige) | Kompass: Markennamen am rechten Rand laufen über die Leiste hinaus und überlagern sich („Händler 1,5 km“ doppelt, `ui_hud.png`) | Marken am Rand abschneiden oder stapeln |
| QS-A28 | P2 | 12a | Rucksackfenster: Meldungen der Spielanzeige scheinen durch das mittlere Feld durch (`ui_rucksack.png`, Bereich „Ergibt“) | Fensterhintergrund deckend oder Meldungen bei offenem Fenster ausblenden |
| QS-A29 | P2 | 12a, 08 | Über 40 Rezepte zeigen dasselbe Würfelsymbol (Bauteile an Werkbank/Schmiede/Mischer) und sind im Raster nicht zu unterscheiden | Eigene Symbole je Form/Material oder Material-Kennfarbe |
| QS-A30 | P2 | 06 (Traglast) | Neues Spiel startet bereits überladen (33,8 / 32 kg) | Startausrüstung oder Traglast anpassen |

## Nachtrag v18 (main 4e847d1, 6.12. 13:25 UTC)

| Nr | Prio | Kapitel / Zeile (v18) | Befund | Korrektur |
|---|---|---|---|---|
| QS-B16 | P1 | 04d Z. 397–399 Zerstörungsstufen | Vier sichtbare Schadensstufen je Block/Bauteil (ab 75/50/25/10 %), materialgerechte Risse/Ausbrüche, Brocken und Staub beim Stufenwechsel, Reparatur setzt zurück: nicht im Board, im Code nicht vorhanden | Board-Eintrag (Programmierer + Technical Artist + VFX), Zustandsanteil je Block an Shader/Netz geben |
| QS-B17 | P2 | 10e Z. 727–729 | „Optimierungen ohne Qualitätsverlust“ verlangt Beleg je Optimierung mit Vergleichsbildern und Messstrecke 10d | Als Abnahmeregel ins Board/STUDIO (Performance-Abnahme) |
| — | Info | 10e Z. 739–741 | Raytracing/Pathtracing nur später als Zusatz, 143 FPS ohne RT Pflicht | Nichts zu tun; QS achtet darauf, dass kein RT-Zwang entsteht |

## Nachtrag v18 Weltplan (main f4c1708, 6.12. 13:45 UTC)

| Nr | Prio | Kapitel / Zeile (v18) | Befund | Korrektur |
|---|---|---|---|---|
| QS-B18 | P1 | 01e Z. 231 Abnahme; 13e Z. 1343 | Stimmigkeitsprüfung verlangt ≥ 20 Seeds mit Weltbericht je Regel; heute prüfen die Tests 5 Seeds (`TestRunner.cs:138`) bzw. 3 (`:1884`), Gegenprobe 13 Seeds nur von Hand, kein Weltbericht | Automatische Prüfung über 20 Seeds mit Bericht (je Regel: Fluss steigt nie, See mit Abfluss, Schnee nur in der Höhe, Übergänge 150–400 m, keine Orte auf Graten/in Hochwassersenken, Straßen meiden Steilhänge) |
| QS-B19 | P1 | 01e, 03a; 13f | Umsetzungsstufen W1–W6 (Biome, Erosion, Flüsse, Biomgefahren/Stürme ab W5) fehlen im Board; je Stufe Übersichtskarte über 6 Seeds + Spielbilder, Abnahme Welt-Designer + Controller + Beta | Board-Einträge W1–W6 mit Abnahme nach 13e Z. 1373 |
| QS-B20 | P1 | 01e Z. 231 letzter Satz | Neue Generatorversion lässt gespeicherte Welten unverändert (heute über `WorldConfig.Generator/AtLeast`) | Für W1–W6 weiterführen; Test „alter Stand bleibt gleich“ je neuer Generatorversion |

## Nachprüfung 0f9139d (M2-0.38.0-cp, 6.12. 14:20 UTC) mit Bildprüfung

Bestätigt: **B16** Zerstörungsstufen (Board M2-27d, `Structure.DamageStage`, Brocken/Staub über `VfxSystem.Break`, Test DamageStageTest), **A26** Barlow in LIZENZEN.md (Gegenstandsbilder jetzt eigenes Werk aus dem Bildstudio), Megascans-Blockmaterialien in LIZENZEN.md, **A27** Kompass, **A28** HUD unter Fenstern aus, PR #5 (T2-1 bis T2-4) gemergt.

| Nr | Prio | Kapitel / Zeile (v18) | Befund | Korrektur |
|---|---|---|---|---|
| QS-V5 | P1 (offen) | 12a Z. 1119 | Mausrad/aktiver Gürtelplatz weiter nicht vorhanden | wie gemeldet |
| QS-A31 | P1 | 04d Z. 397–401 (Zerstörungsstufen, nahtlose Texturen) | `bilder/M2-0.38.0-cp/bloecke_schaden_nah.png`: Auf beschädigten Blöcken (ausgebrochene Kanten) ist die Textur stark verzerrt, die Bretter sind dort viel breiter als an heilen Blöcken, und es erscheinen große lila/rosa Flecken. Wirkt nicht wie Risse/Abplatzer passend zum Material | Projektion auf verformten Netzen in Weltkoordinaten wie bei heilen Blöcken; Fleckenfarbe der Schadensmaske je Material prüfen (Holz: helles Holz/Splitter, keine Lilatöne) |
| QS-A32 | P1 | 10f (Blut glaubwürdig), 04b | `bilder/VFX-V3/09_gore_stumpf_nah.png`: Rechter Zombie mit Blut wirkt wie roter Lack (ganzer Kopf glänzend dunkelrot), an der Schnittstelle einfarbig rote, flache Flächen ohne Schattierung | Blut matter (Rauheit), Deckung abgestuft statt ganzflächig, Wundkappe mit Textur/Schattierung |
| QS-A33 | P2 | 13e Abnahme mit Bildern | Gore-Vorschau zeigt Zombies in Grundpose (A-Pose) | Vorschau in Lauf-/Angriffshaltung rendern |

## Nachprüfung 3a4b1ca (M2-0.39.0-cp, 6.12. 14:35 UTC)

Bestätigt: **V5** aktiver Gürtelplatz mit Mausrad, Anzeige im HUD (`Player.ActiveSlot`, `Main.cs:1324`), **A26** vollständig (UI-Symbole in LIZENZEN.md). **A30** zurückgenommen (Überladung nur in der Bildvorschau mit Testgegenständen). A29 läuft mit den Gegenstandsbildern, A31 beim Technical Artist.

| Nr | Prio | Kapitel / Zeile (v18) | Befund | Korrektur |
|---|---|---|---|---|
| QS-A34 | P2 | 12a Z. 1185 („werden mit den Tasten 1 bis 9 und 0 gewählt“) | Taste 1–0 wählt den Platz **und** verbraucht sofort (`Main.cs:1322`); im Vorbild wählt die Taste nur, Benutzen über Maustaste | Taste nur wählen, Benutzen mit rechter Maustaste (schon vorhanden) |

## Nachtrag v18 04e Physik-Erweiterungen (main 3331a34, 6.12. 14:45 UTC)

v18 Z. 473–501: Freigegeben (MIT) Active Ragdoll, SpringBoneSimulator3D, Bone Cloth, VoronoiShatter (ShatterKit optional), Bounded Buoyancy, Shift Advanced Vehicle Physics (erst mit M3, M3 bleibt bis PC-Abnahme gesperrt); Swell nur beobachten. Gemeinsamer Windwert für Regen, Schnee, Rauch, Vegetation, Stoff, Haare.

**QS-Tor (04e „Herkunft und Lizenz“):** Vor jeder Übernahme ins Repo muss in `docs/LIZENZEN.md` stehen: Name, Quelle (Repo-URL), Version bzw. Commit, Lizenz mit Lizenztext im Addon-Ordner. Die QS gibt den Eintrag frei; dazu Messung nach 10d mit derselben Messstrecke. Stand jetzt: keine der Erweiterungen im Repo (`game/addons/` leer), kein Befund.

## Prüfung PR #7 Welt W1/W2 (6.12. 15:10 UTC), Bilder lordsurvival/welt/W1, W2

B18 (20 Seeds, Messwert je Regel) und B20 (ls-gen-1.9/2.0 bit-gleich) nachgewiesen; B19 offen bis Board-Eintrag. Bildbefunde gegen 01e (Z. 203–231):

| Nr | Prio | Befund | Korrektur |
|---|---|---|---|
| QS-W1 | P1 | `land_K9_luftbild.png`: Schneefläche reicht bis auf Talhöhe (neben See), obwohl Bericht „stimmig“ | Regel am sichtbaren Schnee (Shader) messen, nicht nur an der Biomkarte |
| QS-W2 | P1 | `land_K9_fluss.png`: Fluss als flache Wasserstufen mit harten Kanten (Treppe) | Wasserfläche durchgehend mit Gefälle, Stromschnellen |
| QS-W3 | P1 | `biome_6_seeds.png`: Gebirgszüge als aufgesetzte Stempel mit dunklem Rand, ohne Vorberge/Erosionstäler; Bäche entspringen meist am Kartenrand statt im Gebirge (Q13 kein Abfluss vom Gebirge); Sonderbiome als runde Flecken | Erosion/Vorland, Quellen im Gebirge nach 01e „Reihenfolge der Entstehung“ |
| QS-W4 | P2 | Keilförmige Artefakte an Kartenrändern/Ecken | beheben |
| QS-W5 | P2 | Berg glatt ohne Fels/Grate; Umland sandgelb statt Buchenwald | Fels an Steilhängen, Startbiom erkennbar |

## Stundenprüfung 6.12. 15:20 UTC (main 3331a34, offene PRs #3, #4, #6, #7, #8)

| Nr | Prio | Kapitel / Zeile (v18) | Befund | Korrektur |
|---|---|---|---|---|
| QS-B21 | P1 | Vorspann Z. 81, 85; LIZENZEN.md | PR #6 übernimmt nach Lords Auftrag (6.12. 14:23) Waffen aus Lords 7DtD-Mods (Malorian/Rainier aus FO4-/Cyberpunk-Mods, Animationsvorlagen aus Izayo bzw. 7DtD-Grundspiel, rot markiert). v18 Z. 81/85 und LIZENZEN.md („Kein Inhalt aus 7 Days to Die … oder anderen Spielen“) widersprechen | Ausnahme in Master (Koordinator) und LIZENZEN.md festhalten; Liste aller roten Dateien |
| QS-B22 | P2 | 04c Dreiecksbudget | Malorian 32k, Rainier 38k Dreiecke über Budget | Entscheidung Technical Artist vor Merge |
| QS-B23 | P2 | Lizenz CC BY | Makarov-Nennung nur in LIZENZEN.md | Im Spiel unter Mitwirkende |
| QS-A35 | P1 | 02 Spielermodell, 04a | PR #8 Bilder `waffen-W1`: Hände umgreifen Griffe nicht, Finger schweben/durchdringen, Daumen steif | Griffpose je Gegenstand (IK/Fingerkurven), Durchdringungsprüfung |

**15:25 UTC:** QS-B21 erledigt: Master v18 Z. 27/83/87 (main 3573b7f) mit Ausnahme für Lords Mod-Waffen; PR #6 fa310fc mit LIZENZEN-Ausnahme, `docs/LIZENZ_ROT.txt` (331 rote Dateien) und `tools/waffen/rot_pruefen.sh`. B22 (Dreiecke) wartet auf Technical Artist, B23 (CC-BY-Nennung im Spiel) beim Bau-Thread.

## 6.12. 15:40 UTC: Torprüfung (Lord: „öfter und gewissenhafter“, „nichts durchgehen lassen“)

Ab jetzt Prüfung alle 20 min; kein Bild/Asset/Animation/PR an Lord oder main ohne QS-Freigabe. Zweite QS für Bilder/Animationen („Bilder und Animationen streng prüfen“) meldet an die Haupt-QS.

| PR | Stand | Gründe |
|---|---|---|
| #8 Waffengefühl (Griffe) | GESPERRT | P0 Stiel läuft durch Handgelenk/Unterarm (07_griffe_qs_runde2); P1 Finger umschließen nicht/Lücken, Daumen fehlt, Handgelenk 40–90° geknickt, Machete-Griff zu dünn, Axt rechts ohne Griff, Faust als Kralle, Restdreieck am Armende |
| #10 Animation A1 Makarov | GESPERRT | P1 linke Hand „Daumen hoch“ (025, schnell_060), flach gespreizt (110), Verschlussgriff widersprüchlich (150), Griff durchdringt linken Zeigefinger, Viewmodel winzig |
| #7 Welt W1/W2 | GESPERRT | QS-W1–W3 |
| #6 Waffen-Assets | wartet | B22 Dreiecksbudget (TA) |
| #4 VFX V2 | wartet | P2 Kappen, Kopf, Lachenfarbe |

## 20-min-Prüfung 6.12. 16:00 UTC (main 93fdd72)

| Gegenstand | Stand | Gründe |
|---|---|---|
| v18 93fdd72 (Block-Limit, Sitzmöbel, Kamine, Krater) | gemeldet | P1 B24 M2-28/29 fehlen im Board; P1 B25 M2-27d ohne Krater |
| Bild M2-0.40.0-cp `bloecke_schaden_nah.png` | GESPERRT | P0/P1 Krater-Netz: abstehende Einzeldreiecke, umgeklappte Flächen, schwarze Spalten, verschmierte Textur |
| PR #11 T9 Culling | GESPERRT | P1 kein Beleg nach 10e/10d (nur Zeichenaufrufe), stadt 791→857; P2 unverdrahtetes Wasser |
| PR #11 A31 | GESPERRT | Risse/Splitter/Facetten (s. 15:53) |
| PR #6 Waffen | Lizenz ok, Budget frei (TA: Ego ≤60k) | offen: MP9-Anbauteil-Nahaufnahmen, B&T-Logo rot markieren, Makarov-Nennung im Spiel |

## 20-min-Prüfung 16:20

main unverändert seit 9264685, keine neuen PR-Commits. Neue Bilder geprüft (voll + Nahaufnahme):

- **Waffen-Vorschau (PR #6, 16:16) – GESPERRT**
  - Makarov: P1 Magazin steht ca. 4 cm aus dem Griff, P1 Hahn fehlt / Marker „Hahn" falsch, P2 Lichtkeil.
  - Rainier AK: P1 Hand_L am Kolben, P1 unbenannter Marker vor der Mündung, P1 Bilder zu klein/zu dunkel, Teile unsichtbar.
  - Malorian: optisch ok; Rot-Liste um „Arasaka" und MAGRAIL ergänzen.
- **Welt W2b – PR #7 weiter GESPERRT**
  - W1 Schnee verbessert.
  - Offen: P1 W3 Gebirge als Stempel, P1 Bäche vom Kartenrand, P1 W2 Nahaufnahme fehlt.
  - P2: Ödland-Kleckse, Seen auf Grat, W4 Randstreifen.

### Nachträge 16:22

- **TA A31 Runde 2 – GESPERRT**
  - Holz-Shader ok.
  - P1 Stufe 3/4 wirken als Klumpen mit Facetten, ohne Ausbrüche.
  - P1 Blech/Stahl bröselt wie Fels.
  - P1 Schattenseiten fast schwarz (Bild-QS: P1).
  - P1 Ziegel ohne ausgebrochene Steine.
  - P1 Stahlbeton-Mittelfuge wiederholt sich je Block (Z.397).
  - P2 Rost durch Schaden, keine Bewehrung.
- **VFX PR #4 – noch nicht frei**
  - Rosa Lache und Blut am Kopf ok.
  - P1 Wundkappen sind ein flacher Dreiecksfächer ohne Gewebeschichten.
  - P2 Wandblut als Stempel-Wolken mit Umrisslinie.
  - P2 Anzug ganz rot eingefärbt.

### 16:38 – M2-0.40.0-cp (main d17904a)

Auf Lords Wunsch ohne QS-Freigabe veröffentlicht. Darin sind nicht freigegebene Teile:

- PR #7 Welt (QS-W3, Bachquellen)
- A31-Shader
- VFX-Blut
- Culling standardmäßig AN, entgegen der T9-Bedingung „AUS bis 10d-Messung am PC“

Ergebnis:

- B24 ok.
- Block-Limit ok.
- B25 Netz geschlossen ok (FractureMeshTest).
- Kraterbild GESPERRT, P1:
  - wirkt wie Wachs, ohne Bruchkanten
  - Holzbrücke mit hängender Zunge
  - gestreckte Textur und falsches Innenmaterial
  - Tarnflecken auf heilen Flächen
  - Bogenrisse
  - Schattenseiten schwarz
- Board-Text „QS-Sperre behoben“ ist falsch.

T9: Optik-Beleg ok (Pixelvergleich: nur Wolken und Gras weichen ab), Freigabe nur mit Standard AUS.

Neu P1: konzentrische Bögen auf der Ziegelfassade (TA-T9 handel.png).

### 16:40–16:58 Nachträge

**Waffenvorschau PR #6 (3bdac6a)**
- Frei, nur die Grundwaffe: Makarov (mit P2 Langmagazin 8 Schuss), Malorian, MP9, Rainier.
- Gesperrt:
  - M1911: Marker Schiene_Unten schwebt, grüne Hilfsflächen.
  - Glock: P2 offen; das Budget ist mit dem neuen TA-Rahmen von 100k ok.
  - Revolver: Teilebild unleserlich.
  - Alle Anbauteile, bis es je Teil ein Einzelbild gibt.

**Lizenzen**
- animation_quellen ok.
- Katana verworfen (Herkunft).
- xidepunk: Manny-Netz darf nie ins Spiel.
- Fab-Gratis gesperrt bis Vorschau.
- UE4-Mannequin dauerhaft gesperrt.

**Zombies und Händler**
- Zombies TF7/8/10 gesperrt (Farben, Glühen, Clip-Bilder). TA-Palette in docs/OPTIK_BUDGET.md.
- Händler v3 gesperrt: Hände wie Plastik, Haut sticht durch die Hose.

**VFX PR #4**
- Körperblut, Wandblut und Antrocknen ok.
- Platzhalterteile aus.
- Stumpf wirkt weiter flach wie ein Aufkleber, gesperrt bis Kappennetz mit Ringen.

**TA PR #11**
- Culling AUS ok, Moiré behoben.
- Neu P1:
  - Fassade wirkt in der Ferne wie Holzbretter.
  - Ziegelwand spiegelsymmetrisch.
  - Holzwand mit Blocknaht.
- Stufe 4 offen bis 0.41.

## 18:40–18:50 Nachträge
- Prüfliste H Audio neu. Audio-Runde 2 (Fab-Standard): Lizenz ok, Inhalt gesperrt bis Messung und Hörprobe.
- UI-Icon Lagerkiste: 1e79374 gesperrt (Deckelfugen, Strich-Stempel), a7c8929 FREI (Platzhalter).
- PR #13 9127eb5: P2-1..3 ok. NEU P1: Schattenseite der Lagerkiste schwarz (4 % statt ≥35 %), Merge erst danach. P2: Deckelkerben, Querstange, Scheunenkiste als Rauschwürfel.
- 20-min-Prüfung 18:47: main unverändert b8d8b73. MG42 GESPERRT (P1 Korn/Kimme, Ego-Textur, Schalldämpfer, Laufmantel-Farbe; P2 Kolben). Malorian/Rainier: Anbaubilder ohne QS_CHECK, ungeprüft.

## 19:00–19:12 Nachträge
- Bild-QS sperrt MG42 jetzt ebenfalls. Schalldämpfer als „qs_gesperrt“ markiert, Material- und Ego-Textur-Regel liegt beim TA.
- TA-pc-funde-040 (32fbc52): Blaustich innen, Streifen und Holz-Scan FREI. P2 Beton wie Filz. Lords Ansicht folgt nach Übernahme.
- Fab-Gruppe 2: Ambosse 1–3, Öfen, Gasherd und Werkbänke optisch ok, Endfreigabe nach Rückseiten. Backofen, Amboss 4, Generator und Retro-Geräte gesperrt.
- PR #13 b217fee: Freigabe zurückgenommen (Bild-QS: Material Holz/Eisen P1). Schattenseite 35 % gilt jetzt als Licht-Aufgabe des TA.
- Klang 2: Gewitter, Oberfläche und Schritte technisch frei, Höreindruck offen. Horror-Atmo gesperrt (Schleifen nicht nahtlos).
- 20-min-Prüfung 19:10: main unverändert b8d8b73. Neue Waffenbilder (fn509, glock21, hkp30l, mp9, pt9m, starmodelb, benellim2) und TF-Zombie-Neubau noch ohne QS_CHECK, also ungeprüft.

## 19:15–19:35 Ober-QS
- Lord 19:13: Es gibt jetzt eine Ober-QS mit Fach-QS (Bild, Bau/Welt, Code). Abschnitt 0 der Prüflisten regelt Rollen, Befundform und gemeinsame Maßstäbe.
- Lord 19:33: Neuer Pflichtpunkt „Durchsicht und Löcher“, und kein Bild geht mehr direkt an Lord. Beides wurde an alle Lieferanten geschickt.
- ENDFREIGABE PR #13 f1c87e9 (Kisten V9).
- Gesperrt:
  - PR #12 (Kamin-Optik; Teilung erlaubt)
  - PR #14 (Faust)
  - MG42 e27ee8a (Visierhöhe, Chrom, Gehäuse blaustichig)
  - VFX-Kappen (Durchsicht)
  - Händler v3b
  - Buchenwald-Boden und übrige Böden
  - Bodenschatten (TA)
- Frei: Wetterklänge (technisch).
- 20-min-Prüfung 19:35: main unverändert b8d8b73. Sechs neue Waffen: Lizenzeinträge fehlen auf GitHub (P1), die Bilder prüft die Bild-QS.

## 19:35–19:58 Ober-QS
- Lizenz für die 6 Pistolen und den Benelli ok (9bleiu 9db253a).
- TA-Licht v2 6479f17 FREI: Wand 52 %, Kiste 40 %, Bodenschatten 36 %. Die 35-%-Regel gilt wieder ohne Ausnahme. Gegenlicht- und Seitenbild sind jetzt Pflicht (Durchsicht).
- Gesperrt:
  - Formenmenü PR #3 e38bd59 (Symbole, Zählung)
  - PR #7 W2e (Messerwand, dunkles Rechteck)
  - Spielbild von PR #14 (Handgelenk 88–93°). Die Griffe selbst sind frei.
- 0.41: Plan beim Spiel-Thread. #13 frei, #12 raus, #3 und #11 bedingt. Endfreigabe nach Code-, Bau/Welt- und Bild-QS.
- 20-min-Prüfung 19:58: main unverändert b8d8b73.
- PR #16 Klang (d07e2a2/a79c0cc): Audiodateien und Lizenzen FREI (Ober-QS), der Code liegt bei der Code-QS.
- Verteilt: poi-v1 an Bau/Welt und Bild, PR #10 cad0373 an Bild, PR #15 G-Teil an Code.

## 19:58–20:20 Ober-QS
- Blockformen: Der SameOutlineTest der Bau/Welt-QS hat 44 Außenform-Dubletten gefunden und entfernt. Neue Zahl 2.320 gegen 2.247 im Vorbild.
- Formenmenü F5 (ae35f8e, Katalog d942753): Bild- und Bau/Welt-QS geben es FREI. Endfreigabe gibt es nur zusammen mit PR #15, der noch ungeprüft ist.
- PR #12 R3: Bau-Teil FREI, Sitzen ist hinter dem Schalter aus. Optik GESPERRT, weil der Feuerraum 0/0/0 ohne Schamottfugen zeigt.
- MG42 81ab7c9 GESPERRT: Himmelsspiegel B/G 1,36, Stahl fast schwarz, Gegenlichtbild zu klein.
- VFX-Kappen R3 754f145 GESPERRT: keine Durchsicht mehr, aber flache Scheiben ohne Relief.
- Code-QS: 0.41 (0ff31c3) gesperrt, weil das Kapitel fehlt und kein Test für „Ausrüsten“ existiert. Code von #12 und #13 frei.
- 20-min-Prüfung 20:19: main unverändert b8d8b73. 0.41-Bilder an Bau/Welt und Bild verteilt.

## 20:20–20:42 Ober-QS
- 0.41 (0ff31c3) GESPERRT:
  - Teilsatz Bau/Welt: Blech, Holz glatt, Ziegel wie Knetmasse.
  - Code: Kapitel fehlt, kein Test für „Ausrüsten“.
  - Bild-QS: Bilder fehlen.
- Beta 0.40/0.41, kein P0. P1:
  - Durchsicht in 56 von 96 Bunkern, in einem fehlt der Boden.
  - Ferne Orte schweben.
  - Gürtel wählt keine Keule.
  - Sprint über 1 m geht nicht.
  - Leiter Bunker 13.
  - PC: Zombie-Arme steif.
  - Alles sind Bedingungen für 0.41, Lord ist informiert.
- PR #15 GESPERRT (Konflikte mit 0.41, Kraternetze 30k Dreiecke ohne Beleg).
- PR #16 GESPERRT (Dictionary je Frame, Tests fehlen).
- Kamin R4: Optik bis auf einen Punkt frei, P1 kalte Scheite 0/0/2.
- 20-min-Prüfung 20:41: main unverändert b8d8b73.

### 20:46 Ober-QS – Code-QS Lauf 4
- ENDFREIGABE Ober-QS: PR #16 Klang c5a2ad0 (Code-QS frei 75/75, Audio/Lizenzen vorher frei).
- PR #15 57618ef: Code frei; Bild-/Bau-QS + QS_CHECK offen → weiter gesperrt (Kratermessung Beleg).
- PR #8 a639ec7: gesperrt (Konflikt 0.41, doppelte „Waffe in der Hand“; Bild R3: nur Rohr frei).
- 0.41: weiter gesperrt (Kapitel, Test Ausrüsten/Gürtel, 1-m-Hindernis, Bild/Bau-Befunde).

### 20:55 Ober-QS
- [H Audio] UI-Klänge v2 (assets/sounds/oberflaeche, 984 OGG): TECHNIK FREI. Nachgemessen: TP max −1,4 dBTP (alle 984), 48 kHz mono Vorbis, 0 doppelte Dateien, Hörproben ≤60 s. Bedingung: Kenney CC0 + Sonniss GDC 2026 in LIZENZEN.md im Einbau-PR. Höreindruck: Hörprobe an Lord.
- [G Code] 0.41 a717b55: Code-QS GESPERRT (TryLedge unverändert → 1-m-Hindernis offen, P1 GC je Physiktakt in TryLedge 52,9 ms, Durchsicht 56/96). EquipTest + Kapitel ok.

### 21:05 Ober-QS
- [H Audio] PR #16 d00431a (UI-Klänge v2 eingebaut): ENDFREIGABE bleibt. 984 OGG byte-gleich mit geprüfter Abgabe (md5), LIZENZEN.md Kenney CC0 + Sonniss Teil 1 vollständig, AudioHub.UiKlang/--ohne-ui-klang trivial. Lord-Höreindruck vorläufig ok (21:00), endgültig im Spiel.
- Kamin R5 PR #12 + Kaminfeuer VFX 669bf94: GESPERRT (Bild-QS: Holzkohle-Waben, Billboard-Kante, Kaminfront 2/0/0).

### 21:10 Ober-QS
- Prüfliste M Maßstab neu (Maßstab-Wächter, Lord 20:56), Rolle in Abschnitt 0.
- PR #19 428a801 (MASSSTAB.md, Master v18 Nachtrag 04c/04d/04f/06/12/13c–e): ENDFREIGABE Ober-QS. Inhalt deckt Lords Vorgaben des Tages, nichts gegen v18. P2: „Ziel über 2.400 Formen“ ist eine Zahl ohne Lord-Entscheidung (Lord: mindestens Vorbild 2.247, lieber mehr) → als Richtwert kennzeichnen.

### 21:27 Ober-QS
- main unverändert b8d8b73. 0.41 5f5f263 (Ducken 0,95 m, Überwinden, Merge PR #19) → Code-QS + Maßstab. PR #15 9ca0e69/0396203 (Tür ohne Sturz, Maßstabsfigur) → Maßstab; Bild-QS be86d27 GESPERRT (Ziegelschaden Farbflecken, Krater Wachs).
- [H Audio] Horror-Atmo v2: Technik frei, P2 Naht corridor/hum, LIZENZ gesperrt (Verkäufer/Link fehlt). atmo/ Altbestand frei.
- Kaminfeuer VFX R2 ee3fad9 Bild frei, Kamin PR #12 gesperrt → keine Endfreigabe.
- PR #3 605e45f (UI-Klänge eingebaut) → Code-QS.

### 21:31 Ober-QS
- Widerspruch Handgelenk (Liste D 30° vs Bild-QS 50° Zweihand-Schwung) entschieden: Ruhe ≤25°, Einhand ≤30°, Zweihand-Schwung ≤50° nur mit Fotobeleg.
- PR #8 Nahkampf R4 afb15d6 GESPERRT (Bild-QS; Rohr-Rückschritt: Rohr-Freigabe R3 aufgehoben). M fehlt.
- Horror-Atmo v2 Lizenz: Fab „Horror Ambient Sound Effects Pack_01“, danes_dysfunction, Fab Standard → FREI (P2 Bestätigung in Lords Bibliothek). Technik frei → Einbau mit LIZENZEN-Zeile erlaubt.
- PR #16 334f9df (AudioHub.Strike) neu → Code-QS; Endfreigabe galt d00431a.
- PR #15 be86d27: Bau/Welt korrigiert Ziegel-OK → P1 (strengere Sicht).

### 21:36 Ober-QS
- Regeln: B/G ≤1,20 für himmelwärts zeigende Metallflächen; gewollte Öffnungen wie beim Vorbild (Kühllöcher) keine Durchsicht, wenn Wandstärke, beidseitig geschlossen, Foto.
- MG42 9f412eb/1829ec2 → Bild-QS (Stahl, Öffnungen) + Maßstab (1,220×0,228×0,243).
- Kamin R6 0654b64: Bild-QS GESPERRT (Holzkohle-Kachelmuster, Glut Tigerstreifen, Stirnseiten rot), Maßstab FREI.

### 21:50 Ober-QS
- Kamin PR #12 f2c3261: ENDFREIGABE Ober-QS Optik (Bild R7 frei, Maßstab frei, Bau frei). Merge-Bedingungen: Code-QS f2c3261, nur zusammen mit/nach VFX-Kaminfeuer (keine brennende Feuerstelle ohne Flamme). P2 eigene Sicht: Feuerraum-Fliesenbild sauber, Feuerbock wie Couchtisch, Blockkamin ohne Sturz, weißer Feuerraumboden, Dreieckszeichen auf Ziegel. Discord: kalte Tafeln fertig + Blöcke.
- Atmo je Biom v1: Technik + Lizenz frei, P2 Naht wind_gebirge/stadt_wind_blech; Hörprobe an Lord.
- PR #17 W2f GESPERRT (Bild-QS P1, Bau/Welt zieht FREI zurück). VFX-Kappen R5 gesperrt. MG42: Bild/Maße frei, fehlt Maßstabsfigur + Vorbildfoto.
- 0.41 jetzt 6011edc (Stufe im Gehen, Rauchtest geduckt, Fracture Halt von unten) → Code-QS.

### 22:11 Ober-QS
- main unverändert b8d8b73. 0.41 6011edc bei Code-QS.
- MG42 Grundwaffe: ENDFREIGABE Bilder (Discord, ROT markiert). PR #6: keine Waffe im Spiel, enthält 0.41 → Merge nur nach/mit 0.41.
- PR #12 Kamin Code gesperrt (Konflikte) → Entscheidung: #15 zuerst, #12 umgestellt (726fdb9).
- PR #19 Endfreigabe jetzt 722ea30 (nur MASSSTAB.md-Nachträge).
- Spielerfigur P1 (Arme/Größe) → Animations-Regie: 1,80 m ±1 cm, Oberarm 0,32, Unterarm 0,271; ein Viewmodel-FOV 55°.
- W1 R5 Bild GESPERRT (Ego-Hand offen), Maßstab frei. Händler v3e GESPERRT (Haar-Alpha). Fab-Möbel: Bild 5/7 frei, M unvollständig, Sofa-Tiefe → keine Endfreigabe.
- M249 → Bild-QS + Maßstab (Lizenz ROT ok).

### 22:32 Ober-QS
- main unverändert b8d8b73; 0.41 6011edc (Code-QS offen).
- ENDFREIGABE Bilder: M249, RS2M60 (Discord, ROT). SCAR GESPERRT (P1 Maß −14 %, P1 Visier). Liste M: Drei-Maß-Regel.
- fab_kisten GESPERRT (Bild: Holz ohne Maserung; Bau/Welt: Trimesh-Kollision, M widersprüchlich, Zustände). Lizenz adrbn/Fab, Art bestätigen (P2).
- Spielerfigur v2: Arme frei, P1 Füße 3 cm unter Boden.
- PR #19 Endfreigabe a3dbae1 (nur MASSSTAB.md).
- Neu in Arbeit: VFX-Kappen R6b acef0c8, W1 b81acb1, Fab-Sitznamen 5af9777 → Fach-QS prüfen nach QS_CHECK.

### 22:53 Ober-QS
- main unverändert b8d8b73; 0.41 6011edc: Gehen-Stufe als bekannter P1 nach 0.42 erlaubt, „Zustände nach Laden“ P1 Pflicht.
- PR #15 c68da8b: Bild/Bau/Maßstab frei, Endfreigabe nach Code-QS-Bestätigung; Merge nach/mit 0.41. Ziegelkette (Ofen/Betonmischer/Werkbank) als eigener PR entschieden.
- PR #17: P1 Hash-Änderung → ls-gen-2.6.
- Spielerfigur v2: Maßstab frei, Bild gesperrt (Pose, Shirt, Haut).
- TA Ziegel NF 12/m + Schaden-Shader in Arbeit (TA-zerstoerung-041).
- Liste M: Maßstabsbild FOV ≤50°.
- In Arbeit/neu ohne Meldung: W1 3e73396, A1 R3 0ecca15, Kisten e218a06 (bank_holz nur Deko).

### 23:01 Ober-QS
- ENDFREIGABE PR #15 c68da8b (Merge mit/nach 0.41), PR #16 497b8e1 (vor 0.41 möglich). SCAR-H Bilder Endfreigabe (Faktor 1,0, kurzer Mod-Schaft P2).
- Händler v3 P1 M-18 Füße −3 cm. fab_kisten Maßstab frei (Bild/Bau weiter gesperrt). Schaubild Haus vorab gesperrt.

### 23:15 Ober-QS
- main 2e3f64e = Merge PR #16 497b8e1 (Endfreigabe), geprüft: nur PR #16-Inhalt.
- ENDFREIGABE PR #3 4b598be (enthält 0.41 + #15 → Merge mit/nach 0.41). PR #14 Code frei, Bild auf Spielerfigur v2 neu nötig. PR #18 Code gesperrt (Konflikte).
- VFX-Kappen R7 gesperrt; QS_CHECK-Häkchen widerlegt → nächste Abgabe nur mit belegten Häkchen.
- Schaubild Haus F2 gesperrt (Ortgang-Treppe, Giebelfuge, Sockelecke, Tür schwarz). Überstand 0,5 m entschieden.
- Waffen: SCAR-H Bilder Endfreigabe; M4 Kornstift selbst (a911bee); AR181 neu → Bild/Maßstab.

## 6.12. 23:25 – Endfreigabe Fab-Gruppe 3a, Traufe
- ENDFREIGABE Ober-QS fab_moebel (Fab-Standardlizenz, Megascans): sofa_holz (als Truhenbank/Kanapee), stuhl_holz_alt, stuhl_holz_weiss, bank_holz (Wandbank, nur Deko), kamin_1, kamin_2 (nur Deko im Freien/in Hallen, 3,86 m). Bild-QS 22:15/22:19 frei, Maßstab frei. P2: kamin_1 Sägezahn-Kerben Rückwandkante, kamin_2 Feuerraum. sofa_polster bleibt zurückgestellt.
- Schaubild Haus F2 (662111d): Maßstab frei, Bild weiter gesperrt (F3 abwarten). P2 M-20 angenommen: Traufkante über Wegen und Türen ≥2,2 m als Richtwert in MASSSTAB.md (passt zur Entscheidung 0,5 m Überstand mit Stirnbrett).
- SCAR M-17 bis auf P2 Standardschaft erledigt. AR181 P2 M-19 offen.
- PR #19 46b2149 (MASSSTAB.md 3.2 Traufe ≥2,20 m, glbbox.py yMin in mm): Endfreigabe bleibt gültig.
- 23:32 ENDFREIGABE Bilder Schaubild Haus F3 (86b98cc, bilder/M2-27b_blockformen/schaubild_haus): Bild-QS, Bau/Welt, Maßstab frei. P2: Stirnbrett-Stoß Traufe/Ortgang versetzt, Glas flach, Schornstein-Verwahrung, Kapselfigur. Code-Stand #15 86b98cc (13 neue Formen, 2.335) wartet auf Code-QS; bis dahin Merge nur c68da8b.
- 23:36 ENDFREIGABE fab_kisten v2 (5 Zustände, Megascans Wood Planks, Fab-Standard): Bild-QS, Bau/Welt, Maßstab frei; P2 Deckel-Treppenschatten offen (TA), Nahbilder zu fern, Bruchbretter gerade, Boden weiß; Platzierungsregel LIESMICH gilt für POI. Schaubild Haus F3 Bilder endfrei (23:32). W2g PR #17 gesperrt (C3-Gipfel Nadelkegel).
- 23:48 ENDFREIGABE PR #15 86b98cc (Code-QS 86/86, 2.335 Formen, 0 Dubletten/Löcher, Spielstände über Formschlüssel; Bilder F3 frei). Merge mit oder nach 0.41. Reihenfolge Generator: #17 (ls-gen-2.6) vor #18 (ls-gen-3.0 auf 2.6), wie zwischen Welt- und POI-Designer vereinbart; #18 braucht noch QS_CHECK + Bilder, #17 gesperrt (C3-Gipfel, TA-Optik).
- 00:00 ENDFREIGABE Grundwaffe M4 Block II (55829fb, Lizenz GELB privat, Kornstift eigenes Werk): Bild-QS + Maßstab frei; P2 M-22 Soll Gehäuse/Schaft + Magazinart, Schaft wie Rohplastik, Stahl marmoriert. Anbauteile nicht freigegeben (Einzelprüfung fehlt). AR181 M-19 erledigt. MP9 Seite/Gegenlicht ok, Ich-Bilder ungeprüft bis Neurender; P2 Gravur in Rot-Liste.
- 00:01 ENDFREIGABE PR #3 81a0782 (Code-QS 86/86, Formbilder Bild-QS frei), Merge mit oder nach 0.41 und #15.
- 00:03 Entscheidung Schatten auf dunklem Naturboden: Fläche ≥30 % nur mit Graukarten-Nachweis ≥35 % im selben Licht (Liste A). TA-zerstoerung-041 GESPERRT (Bau/Welt + Bild-QS: Ziegel-Tapete/weiße Linien, Blech-Kringel ohne Dellen, Holz St.4 Streifen, Bewehrung aufgemalt, Kissenkanten je Block, Beton-Treppenränder; Geometrie Fracture beim Spiel). Boden-Scans 8 Biome + Beton innen Bildsicht frei, warten auf Bau/Welt.
- 00:05 ENDFREIGABE Bilder TA-beton-innen (Bild-QS + Bau frei; P2 Decke ohne Schalung, Estrich = Wandbeton). TA-Boden-Scans GESPERRT (Bau/Welt strenger: P1 Biomübergänge fehlen, Aue ziegelrot, Hochgebirge Strandsand; P2 gleiche Klumpen-Decals).
- 00:06 ENDFREIGABE Händler v3j (MetaHuman + Survivor Outfit Fab-Standard; Bild-QS + Maßstab frei, M-18 erledigt). P2: M-15 Oberarm 0,272, Schattenrauschen Halsgrube (TA), kleiner Finger beim Reden (Animation).
- 00:14 ENDFREIGABE Grundwaffe Glock 21 (f83a560, ROT nur privat): Bild + Maßstab frei. M1911: Bild frei, Maßstab frei unter Auflage P1 M-24 (Lauf mit Kompensator-Ansatz, Nachtvisier, Griffschalen als Mod-Teile im QS_CHECK/Katalog) → Endfreigabe nach Benennung. MP9/MP9N Maßstab frei (Mod-Schaft kurz, P2 Standardschaft); Ich-Bilder warten auf Neurender. P2: kimme_korn_nah echte Nahkamera, Gegenlicht seitlich.
- 00:16 ENDFREIGABE Grundwaffe M1911 (62273f7, ROT nur privat): M-24 im QS_CHECK benannt (Lauf mit Kompensator-Ansatz, Nachtvisier, Griffschalen als Mod). Katalog-Eintrag (Verteiler) nachziehen: Glock, M1911, M4 Block II QS ok, Mod-Teile benennen.
- 00:30 ENDFREIGABE fab_stationen_kueche Gruppe 2 (Megascans, Fab-Standard): werkbank_metall_abgenutzt, werkbank_metall_rostig, ofen_alt_1, ofen_alt_2, amboss_1, amboss_3 (Bild, Bau, Maßstab frei). Schatten amboss_1: Lieferant 33 % (grob, mit Bodenschatten) vs Bild-QS 40 % (Objektmaske) → Objektmaske gilt. Auflage P2 M-25: Ambosse als Schmiede-Station nur mit Klotz +0,08–0,12 m, sonst Deko. P2 ofen_alt_2 Kollision 5.000 → ≤1.000. amboss_2 gesperrt (Schatten 22 %), backofen_gross M-26 zurückgestellt.
- 00:31 Entscheidung Ambosshöhe: strengere Sicht (Maßstab 0,75–0,80 als Station, Klotz +0,08–0,12 m; Deko so ok) gegen Bau/Welt. Werkbänke reservieren 2 Felder (P2 Code/Spiel). Nicht mehr versendet: Ober-QS-Nachrichtenlimit erreicht (frei ab 7.12. 21:46 Berlin oder wenn Lord schreibt).
- 00:29 Code-QS Lauf 13: 0.41 adb3c84 gesperrt (Überwinden ohne Höhe). Konflikte gegen 0.41: #8, #12, #10 (.gitignore). Konfliktfrei #4, #6, #11, #13, #14, #19.
- 00:33 ofen_alt_2 neue Kollision 982 Dreiecke/1,71 cm von Bau/Welt abgenommen → Endfreigabe Gruppe 2 bleibt gültig (Bestätigung an Verteiler wegen Nachrichtenlimit nicht versendbar). MP9N 561b6e3 neu gerendert, wartet auf Bild-QS.
- 00:34 W2h PR #17 de47c776: Bau/Welt frei (C3 ok). Endfreigabe offen bis Bild-QS (P1 Berg wie Gips/überstrahlt, TA) und Code-QS für de47c776.
- 00:37 Lieferung 12 Waffen 9bleiu 4b456d6: Lizenz ok (alle ROT, LIZENZEN.md + LIZENZ_ROT.txt je Waffe; Mosin/Winchester Herkunft ungeklärt → vor Weitergabe ersetzen). Maßstab frei für 10 (22:45), M-21 Winchester-Variante offen. Bildprüfung durch Bild-QS ausstehend (Ordner-Runde, Weiterleitung wegen Limit nicht möglich). Referenzfoto [–] (Proxy) = P2, Bild-QS vergleicht mit eigenen Referenzen.
- 00:38 ENDFREIGABE Grundwaffen (9bleiu 4b456d6, ROT nur privat): benellim2, g17gen5, fn509, hkp30l, steyrhahn, starmodelb, pt9m, kar98k, mosin, winchester1873 (P2 M-21 Variante, Perle kaum sichtbar), fg42. GESPERRT winchester1867 (P1 fremdes Spielwappen auf Gehäuse nicht rot markiert, P1 Unterhebel hängt offen). P2 Visiertexte pt9m/w1873 vertauscht. Discord-Meldung NICHT möglich (Nachrichtenlimit) – nachholen, sobald frei. Offene Discord-Nachmeldungen: diese 11 Waffen, fab_stationen Gruppe 2 bereits gemeldet.
- 00:49 fg42: Endfreigabe von 00:38 ZURÜCKGENOMMEN bis neues Gegenlichtbild (Bild-QS P1 winzig). winchester1867 weiter gesperrt (+P1 Auge hinter Kolbenkappe). Glock/M1911 P2 Nahbild + Gegenlicht seitlich erledigt; Glock Schlittenrückseite B/G 1,32 im Gegenlicht = P2 (≤1,35). W2h Form frei, Gips-Optik P1 TA offen → #17 weiter nicht endfrei.
- 00:56 0.41 340cad6: Code-QS frei (83/83, Klettern +0,88/+0,41/+0,35, Spielstand 16/16). Bekannte P1 B41-1/B41-2 in BOARD+UEBERGABE ok. ENDFREIGABE 0.41 UNTER AUFLAGE: Zerstörungs-Geometrie (Horn-Brocken St.4, frei auskragender Ziegel, Bewehrung ohne Tiefe; Bild/Bau gesperrt) als bekannte P1 B41-4 in BOARD + UEBERGABE und M2-27d Status „Optik QS-gesperrt“ (nicht „in Prüfung“). P2 PERF-03 Kraternetz 29,8 ms nachziehen. #4 35428ad und #13 19ef475 Code frei (VFX-Bild R10 gesperrt, #13 P1 Lagerkiste-Schatten prüfen).
- 01:12 revolver357 GESPERRT (Bild-QS P1 Korn fehlt in kimme_korn_nah, QS_CHECK falsch → nächste Abgabe nur mit Belegbild je Haken). Lizenz-Entscheidung: Sketchfab ohne Urheber = wie Glock „ROT, Urheber unbekannt, vor Weitergabe ersetzen“; B1 nur ok, wenn so in LIZENZEN.md + LIZENZ_ROT.txt. (Nicht versendbar wegen Limit.)
- 01:26 Code frei: #11 3c6fed0 (Culling false), #17 55c8fa29 (Hashes 1.9/2.0/2.5 unverändert, neu 2.6). Entscheidung Reihenfolge GrassField: #17 vor #11, #11 übernimmt Biom-Dichte/Schneegrenze und setzt ForestShade darauf. Bildseitig beide noch nicht endfrei (#11 A31/Fassaden, #17 Gips-Optik TA).
- 01:37 main cfcee17 = 0.41 (340cad6 + b287029 Board/UEBERGABE mit B41-4, M2-27d „QS-gesperrt“, PERF-03) + MASSSTAB/Master-Nachtrag aus PR #19 (endfrei). Auflage erfüllt, Merge ok. #6 c084bc5 Code frei.
- 01:37 Endfreigaben ZURÜCKGENOMMEN: kar98k (Kornschutz leer im echten kimme_korn_nah), starmodelb (Kimme leer). Revolver357 Bild frei, Endfreigabe nach Maßstab. winchester1867 weiter gesperrt (Anschlagbild). Entscheidung Spielwappen W1867: wie B&T/Colt als ROT vermerkt in Textur zulässig (nur privat, vor Weitergabe ersetzen). Entscheidung Gegenlicht-Ausschnitt: Umwandler stellt den Kameraabstand je Waffe so, dass die Waffe ≥0,6 der Bildbreite füllt; fehlt in der TA-Szene der Parameter, liefert TA ihn. Spieler v2.1: Naht frei, P1 Zickzack-Tonkante Handgelenk.
- 01:44 ENDFREIGABE Bilder VFX-Kappen R11 (Shader 280e810; Bild-QS frei, Maßstab AAB 1,81 frei). PR #4 Merge erst nach Code-QS auf neuem Kopf (frei war 35428ad). P2 Asset steife Hemdlappen Hals; P1 Hemdzipfel im Basis-Zombie beim Asset. Discord-Meldung offen (Limit).
- 01:52 PR #15 auf main (e0f200f). PR #20 Ziegelkette: GESPERRT P1 – Ziegel werden am Lagerfeuer gebrannt, entschieden war Ofen = Schmiede (Brennen braucht hohe Temperatur; Vorbild: Lehm in der Schmiede). Mörtel Betonmischer, Block Werkbank 6+1 ok. Schaubild Haus F3 war schon 23:32 endfrei + Discord.
- 01:53 ENTSCHEIDUNG Ziegelkette (Frage Bau/Welt): Ziegel brennt die SCHMIEDE/Esse (vorhandene Station mit Materialbestand, Master 08 Z.653). Keine neue Station „Brennofen“ ohne Lords Entscheidung (Master-Änderung). ofen_alt_1/2 bleiben Deko/Wärme. PR #20 frei nach Umstellung + Test (Ziegel nur an Schmiede, nicht Lagerfeuer/Hand).
- 02:01 Bild-QS: fal, m4modular, svd frei; p90 frei mit P2; mp5a5 GESPERRT (Korn aus Diopter-Mitte); starmodelb Korn ok, seite.png fehlt. Endfreigabe fal/m4modular/svd/p90 nach Maßstab + Lizenz (ROT). V9b Beutekisten gesperrt (Bild + Bau). Gegenlicht-Entscheidung (01:37) erreicht Bild-QS nicht (Limit).
- 02:02 PR #20 72c450e: Ziegel an der Schmiede (3 Lehm + 1 Holzkohle → 3 Ziegel, 45 min), Test schließt Lagerfeuer aus – entspricht Entscheidung. Endfreigabe nach Code-QS + Bau/Welt.
- 02:04 A1 R3 (PR #10 7abdbb6, v2.1) abgegeben: halten/schuss/gehen zur Freigabe, Nachladen gesperrt R4. Entscheidung Rückstoßbild 25,6°: zulässig (Regel Liste D: Rückstoß ≤2 Bilder bis 30°). Offen Bild-QS + P1 Tonkante v2.1 (Neurender).
- 02:05 A1 R3 GESPERRT (Bild-QS: P1 Stützhand flach/offen mit Himmel, P1 Ich-Sicht Waffe winzig hochkant ohne Visierlinie, P1 Tonkante v2.1). QS_CHECK-Haken „Daumen-vorn-Griff ok“ widerlegt → Regel: nächste A1-Abgabe nur mit Belegbild je Haken, sonst ungeprüft zurück.
- 02:07 main e0f200f geprüft: nur 0.41 (cfcee17) + PR #15 86b98cc + PR #3 81a0782, alles endfrei. Code frei: #11 5007b20 (mit #17, GrassField gelöst), #6 960e4ab. Bild-seitig #11/#17 weiter nicht endfrei.
- 02:23 kar98k Visier frei → Endfreigabe (00:38) wieder gültig. mp5a5 Visier frei, Endfreigabe nach Maßstab/Lizenz. Gegenlicht-Regel 0,6 gilt für neue Abgaben; bereits endfreigegebene Waffen behalten Freigabe, Gegenlichtbilder werden nachgeliefert (P2). Speicher wieder voll seit ~02:08, Abgaben kommen nicht an – Lord-Entscheidung zur Löschung offen.
- 02:25 ENDFREIGABE PR #4 VFX auf 280e810 (Code 89/89, Bilder R11 frei). PR #20 72c450e GESPERRT (Code-QS P1: alter Ziegel-Auftrag an alter Station läuft nach Laden weiter, Migration nur <2 → Format 3 oder Stationsprüfung mit Erstattung + Test; P2 Erstattung mit Zutaten des alten Rezepts).
- 02:35 ENDFREIGABE Spielerfigur v2.1 (assets/spieler/v2_1; Maßstab 1,80/yMin 0 frei, Bild-QS ohne P1; P2 Hautzipfel Kleinfinger bei ±85°). v2.1 ist einzige Spielerfigur. Discord-Meldung offen (Limit).
- 02:46 starmodelb Bild frei → Endfreigabe (00:38) wieder gültig, Gegenlicht nach 0,6-Regel nachliefern (P2 für bereits freigegebene). mossberg590 Bild frei, neu → Endfreigabe erst mit 0,6-Gegenlicht + Maßstab. winchester1867 weiter gesperrt (Anschlag).
- 02:48 ENDFREIGABE PR #20 Ziegelkette e9f3eb2 (Bau frei, Code 87/87, Spielstand Format 3 mit Erstattung + MigrationTest). Hinweis: Formatversion jetzt 3, spätere PRs setzen darauf auf. Ebenfalls endfrei zum Merge: PR #4 280e810.
- 02:57 0.41 Stufe-4-Nahbilder: Kissenkanten FREI. M2-27d Optik bleibt QS-gesperrt (Board-Status deckt das). Neu für 0.42 aufnehmen als B41-5 (Bild-QS P1): Beton s4 Tarnflecken mit Treppenrand/verschmierte Bruchtextur/Facetten, Holz s4 Textur senkrecht gezogen + Facetten, Blech/Stahl Lochränder als Rastertreppe (aufgedruckt statt gebogen). Weitergabe an Spiel/TA offen (Limit).
- 02:58 Bau/Welt 0.41-Nachtrag gesperrt (Bunker-45-Bilder mit Todesbildschirm, keine Liste M, Nahbilder aus 3–4 m, Material). Bunker dicht ist per Strahltest (603 Räume) belegt; Bildbeleg ohne Todesbildschirm für 0.42 nachliefern. Bau/Welt hat Spiel-Thread informiert.
- 03:08 Gegenlicht ad9c09e (0,67–0,71 Bildbreite) frei für 15 Waffen → fg42 Endfreigabe wieder gültig; Gegenlicht-P2 der übrigen freigegebenen erledigt. aa12, s686, remington870/870magpul: nur Gegenlicht, Rest + QS_CHECK fehlen. V9b intakt/abgenutzt Bild frei, offen/zerstört fehlen. TA-zerstoerung-042: Shader-P1 erledigt, P1 Holz-Schmalseiten gestreckt, Neurender auf main gefordert.
- 03:29 Nahkampf R4 PR #14 759bedb GESPERRT (Bild-QS: P1 Faust Daumen längs + Tunnel, P1 Stiel-Ego Fingerspitzen facettiert). Tonkante weg.
- 03:48 main ae0e864 geprüft: nur PR #4 280e810 + PR #20 e9f3eb2, beide endfrei. Code frei: #11 49ecf44, #6 4391001. #13 9997ceb vorläufig gesperrt (frischer Checkout: Kisten-Texturen per .gitignore ausgeschlossen → NullReference CrateModels.Get, Absturz beim Bunkerbau = P1 falls Gegenprobe rot).
- 03:51 PR #13 047c23a Endfreigabe-Antrag: noch NICHT frei. Fehlt: Bild-QS „zerstört“, Code-QS auf 047c23a (P1 frischer Checkout: Kisten-Texturen .gitignore → NullReference/Absturz Bunkerbau muss mit frischem Import grün sein). Bau frei, Bild intakt/abgenutzt/offen frei.
- 03:52 PR #13: Bild-QS alle 4 Zustände frei (P2 lose Bretter ohne Bruchkante). Endfreigabe wartet nur noch auf Code-QS-Gegenprobe frischer Import (Texturen *.jpg/png im Kisten-Ordner per .gitignore, sollen bei godot --import entstehen).
- 04:01 ENDFREIGABE PR #13 V9b Kisten auf 047c23a (Code-QS 9997ceb 113/113 mit frischem Import; 9997ceb..047c23a nur Bildmodus in Main.cs, selbst geprüft; Bild alle 4 Zustände frei, Bau frei). P2 für 0.42: CrateModels.Get bei fehlender Textur Ersatzmodell statt NullReference (veralteter Import-Cache).
- 04:02 PR #13 neuer Kopf 4cfc382 (Ersatzkasten-Fallback + Bildmodus): bis Code-QS-Testlauf gilt Endfreigabe nur für 047c23a.
- 04:34 main e71bbc2 geprüft: nur PR #13 047c23a (endfrei). ENDFREIGABE Nachtrag #13 4cfc382 (Fallback Ersatzkasten, Code 113/113) zum Nachmergen. .gitignore-Konflikte #11/#17: beide Blöcke behalten.
- 05:00 main 7c847d0 = #13-Nachtrag 4cfc382 (endfrei), geprüft. Bild-QS: bunker40 frei (P2 Schlitz/Beton).
- 05:10 Lizenz CMU Mocap 79_01 (PR #14 9a65932) ok: frei, Danksagung in LIZENZEN.md eingetragen (bei Spiel-Credits nennen). Schwung R1 Bild bei Bild-QS.
- 05:16 PR #21 Atmo-Nähte (7e18a29) selbst gemessen: drone_corridor 2,8/p95 4,9, stadt_wind_blech 0,1/1,6, wind_gebirge 0,3/2,7 frei; drone_hum 1,8 > p95 1,7 → P1 GESPERRT (Pumpen im Takt). Lautheit −24,9…−27,1 LUFS, Spitzen ≤ −8,6 dBFS. POI v1 R2: Sockel 0,45 ohne Stufe vor Tür hochgestuft auf P1 (Schritthöhe 0,35).
- 05:18 ENDFREIGABE PR #21 49cacfc (nur 4 OGG; drone_hum Naht 0,4 dB < p95 1,7, −24,9 LUFS, Peak −14,5). Nur Audiodateien, kein Code → Merge durch Spiel-Thread.
- 05:25 ENDFREIGABE Grundwaffen Paket 3 (9bleiu, ROT nur privat): hkump45 (Mod-Schaft kurz), remington870 (×0,892), aa12, hksmg2 (Prototyp, Mod-Maß), hkump378 (fiktiv), hkmp7, m1897 (×0,881), s686. Bild-QS + Maßstab frei. 870 Magpul gesperrt (M-28), ppsh41 ohne QS_CHECK.
- 05:29 main mit PR #21 49cacfc (endfrei) geprüft. 870 Magpul: Maßstab frei nach Faktor 0,892 → Endfreigabe nach neuem Maßstabsbild mit Faktor. ppsh41 Maßstab frei (P2 M-30), Bild-QS offen.
- 05:30 ENDFREIGABE ppsh41 (ROT, Bild + Maßstab frei, P2 M-30 Trommelquelle). Entscheidung m1897 Nickel: bleibt ≈124 – Stahlregel 90 gilt für brünierten Stahl, Nickel ist eigenes Material (hell, echt). Auflage: im QS_CHECK als „vernickelt“ führen.
