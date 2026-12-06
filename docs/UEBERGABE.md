# UEBERGABE

**Datum:** 06.12.2026 · **Version:** M2-0.26.1 (Rucksackfenster mit Reiter Herstellen, Bauen mit Statik, Herstellung mit Lagerfeuer und Werkbank, Wissen, Schatzkarten, Herausforderungen, Tagebuch, Verkaufsautomaten, Händleraufträge und Händlerruf, Himmel mit Wolken und Sternen, Morgennebel, Gras, Händler mit Tauschmarken, Bäume mit Ästen und Wind, Gebäudematerialien mit Verwitterung und Nässe, Umfallen beim Tod, Mäntel und Arbeitsanzüge, eigenes Zombiemodell mit Gang im Shader, Schläfer im Obergeschoss, Wegweiser an Kreuzungen, Autobahn auf Brücken über die anderen Straßen, Obergeschosse mit Treppe, Straßenverschleiß, Straßenausstattung, Brücken über die Autobahn, Ortsaufbau mit Bezirken, Straßennetz mit Autobahn, Hauskeller, Bunkerstufen 4 und 5, Bunker, Zerstörung, Aufträge Stufe 1–6 in 8 Arten, Zombies in Häusern, Schläfer, Innenräume mit Zimmerarten und Möbeln; ohne Fenster getestet) · **Engine:** Godot 4.7.2 .NET, C# / .NET 8

## Stand

**M2 Bunker & Zerstörung (M2-0.3.0, nur in der Entwicklungskopie, noch nicht auf I:\):**
- Häuser bestehen aus zerstörbaren Bauteilen (Wandabschnitte, Stürze, Brüstungen, Decke, Dach). Schläge mit Vorschlaghammer (70), Spitzhacke (30), Rohr (12), Faust (5). Ohne Träger stürzen Sturz, Decke und Dach ein, Trümmer bleiben liegen. Stadtblöcke sind Stahlbeton (erst mit Sprengstoff, M3).
- Türen in allen begehbaren Häusern: E öffnet/schließt, einschlagbar.
- Bunker Stufe 1–3 je Welt (LORD-16: 12/12/4): Teppichluke, Kellerregal, lose Bretter, Brunnen; Leiter im Schacht (W hoch, beim Blick nach unten runter, Leertaste loslassen). Hinweise: Teppich/Schleifspuren, Lüftungsrohr, Notiz im nächsten Ort. Stufe 3: Sicherung finden → Stromverteiler → Licht → Sicherheitstür zur Krankenstation.
- Graben mit Schaufel/Spitzhacke (Schlag auf den Boden), bis 6 m; über einer Bunkerdecke öffnet sich das Gelände.
- Bunkerbewohner: Stufe 1 0–1, Stufe 2 1–3, Stufe 3 6–10 Zombies, erzeugt beim ersten Annähern (90 m), finden über Türen zum Spieler, die Sicherheitstür hält sie auf.
- Stollenmund am Hang: Betonblock mit Stahltür, dahinter Schacht mit Leiter.
- Aufträge (Kapitel 09, eigene Inhalte): Aushang (Holztafel mit Zetteln) in Dörfern, Weilern und Kleinstädten, je bis zu 3 Aufträge von Überlebenden aus der Gegend. Arten: Schutzraum aufspüren (Suche), Anlage räumen, Zurückgelassenes bergen (Gut 2,5 kg, geht beim Tod in den Rucksack), Licht in der Tiefe (Strom in Stufe 3). Ein Auftrag gleichzeitig; Ziel oben links mit Richtung und Entfernung; zurück am Aushang Belohnung aus 3 wählen; Aufgeben zählt als gescheitert. Alles gespeichert. Generator jetzt ls-gen-1.2 (ältere M2-Weltänderungen werden verworfen).
- M2-0.4.0: Aufträge auch an Gebäuden aller Art mit Stufe 1–6 (Weiler eher leicht, Kleinstadt eher schwer, Stadtkern = 6). Räumen: Befallene erscheinen beim Annähern (3 bis 26, ab Stufe 3 zäher). Bergen im Haus (ab Stufe 3 bewacht). Lieferung (z. B. 8 Holz). Belohnungen je Stufe, drei zur Wahl. Aushang rollbar.
- M2-0.5.0: Neue Auftragsarten: Stellung halten (Wellen aus allen Richtungen, Zeit nur im Umkreis 25 m), Gegend erkunden (2–3 Orte), Gerät reparieren (Pumpe/Aggregat/Funk, Teile mitbringen), Eilaufträge mit Zeitlimit (Restzeit in der Zielzeile, Fehlschlag bei Ablauf), Kombi "Hinter der Sicherheitstür" (Stufe 6). Fortschritt, Wegpunkte und Wellentakt werden gespeichert. Fahrzeuge M3-01..06 im Board (Klassen, modular, Schaden optisch/technisch, Teilesystem mit Kleinteilen).
- M2-0.6.0: Zombies betreten Häuser über Fenster (Durchsteigen 1,8 s) und Türen (offen sofort, geschlossen einschlagen, Tür hat 150 LP), verfolgen drinnen und wieder hinaus. Drinnen ist man nicht mehr sicher: Tür zu hält nur auf, Fenster sind Schwachstellen. Generator ls-gen-1.3 (neue Welten je Seed; alte Spielstände passen nicht mehr).
- M2-0.6.1: Schläfer in Häusern (halbes Gehör, keine Sicht, wachen bei Nähe, Lärm oder Treffer auf).
- M2-0.7.0: Trennwände mit Durchgängen in Wohnhaus, Bauernhaus, Werkstatt, Feuerwache, Raststätte (2–3 Räume); Zombies gehen Raum für Raum.
- M2-0.7.1: Zimmerarten (Wohnen, Küche, Schlafen, Lager, Werkstatt, Laden, Halle, Gastraum), Möbel an den Wänden, je Raum eine Kiste mit passender Beute (Tabellen kueche, schlafzimmer, lager). Zombies laufen um Möbel herum. Offen: Obergeschoss/Treppe, Keller (M2-20b).
- M2-0.8.0: Bunkerstufe 4 Forschungsanlage (2 je Welt, 2 Ebenen, Labore, Archive, Sperrlabor hinter Sicherheitstür) und Stufe 5 Tiefenkomplex (1 je Welt, Sektor A, Sektor B tiefer, Sektor A Tiefe; Geheimräume hinter frisch vermauerten Ziegeln mit Hinweis, einschlagbar; Einstieg oft über ein unscheinbares abgelegenes Haus). Ebenen über innere Leiterschächte mit Geländer. Neue Beute: Forschungsunterlagen, Laborbesteck. Aufträge an diesen Anlagen sind Stufe 6. Generator ls-gen-1.4 (alte Spielstände passen nicht mehr).
- M2-0.8.1: Hauskeller unter vielen Wohn- und Bauernhäusern: Holzluke im Boden, Leiter, ein Raum 6–12 m, Regal und Kiste mit Vorräten, manchmal Zombies. Offen: Obergeschoss mit Treppe.
- M2-0.9.0: Neues Straßennetz mit Rangordnung: Autobahn mit Anschlussstellen, Bundesstraßen, Umgehungsstraßen, Land- und Kreisstraßen, Feldwege, Pfade; geländeabhängige Wegsuche, Kreuzungen höhengleich, Steigungsgrenzen. Generator ls-gen-1.5. Qualitätsregel QS-01: Prüfung über 5 Seeds bei jeder Version. 
- M2-0.26.1 (Lord): Handherstellung im Rucksack: Taste Tab oder I öffnet den Rucksack (Inhalt mit Masse, Benutzen, Brunnenwasser trinken, Bausätze aufstellen, Forschungsunterlagen lesen) mit Reiter Herstellen. Taste H entfällt.
- M2-0.26.0: Bauen (Taste B): Blöcke, Böden und Wände aus Holz oder Blech im 1-m-Raster mit Vorschau; Statik mit Kragarm-Grenze und Einsturz; Rückbau X, Reparatur G. Bretter und Nägel aus der Herstellung. Tests 35/35.
- M2-0.25.0: Herstellung (Taste H): Handarbeit läuft nebenbei, Bausätze für Lagerfeuer und Werkbank aufstellen (E benutzt, Abbauen gibt den Bausatz zurück). 18 Rezepte, Warteschlange, Abbrechen mit Rückgabe, Ausgabefächer. Wissen: Schmieden durch Übung, Arznei/Elektrik durch Forschungsunterlagen. Neue Waffen Holzkeule und Machete, Eintopf (Schnellleiste 1 bevorzugt). Lord 6.12.: Spielinhalte vor Grafik, Gewässer-Anfang auf Branch wip-gewaesser. Tests 34/34.
- M2-0.24.0: Schatzkarten (seltene Beute): Versteck unter einem Steinhaufen 250–900 m entfernt, Hinweiszeile im HUD, ausgraben mit Schaufel/Spitzhacke. 13 Herausforderungen mit Markenlohn. Tagebuch mit Taste J. Tests 33/33.
- M2-0.23.0: Verkaufsautomaten an Hauswänden in Städten, Dörfern mit Laden und an der Raststätte: Getränke, Vorräte, Erste Hilfe; rund um die Uhr, teurer als beim Händler, werden nie aufgefüllt; mit schwerem Werkzeug laut aufbrechbar. Tests 32/32. Bild automat.
- M2-0.22.0: Händler vermitteln je 3 eigene, schwerere Aufträge (Knopf „Aufträge“ im Handelsdialog), Abgabe beim Händler, doppelte Marken. Händlerruf aus Aufträgen und Umsatz: bessere Preise, mehr Ware, Stufe-5/6-Aufträge erst ab Ruf „bekannt“. Alte Spielstände von M2-0.20/0.21 bleiben gültig (Aufträge nur angehängt). Tests 31/31.
- M2-0.21.0: Eigener Himmel: ziehende Wolken je nach Wetter, Sonne mit Hof, Sterne und Mond in der Nacht. Morgennebel nach feuchten Nächten liegt in Senken und Tälern. Gras um den Spieler mit Wind, nie auf Straßen oder in Häusern, im Wald lichter. Tests 30/30. Bilder wiese, wiese_nah, himmel_wolken, abend, nacht, morgennebel (`-- --bilder --nur-himmel` nur diese). Grasdichte und Volumennebel am PC messen.
- M2-0.20.0: Händler: Handelsposten in jeder Kleinstadt, am Rand der Ruinenstadt und an der Raststätte. Währung Tauschmarken (in Häusern, Läden, Bunkern und als Auftragsbelohnung). Geöffnet 7–19 Uhr, nachts geschlossen. Um den Posten 22 m Schutzgebiet ohne Zombies. Bestand wechselt alle 3 Tage, Ankauf pro Tag begrenzt. Generator ls-gen-1.9 (neue Welten je Seed; alte Spielstände passen nicht mehr). Autobahn-Suche robuster, Leitplanken versperren keine Rampen mehr. Tests 29/29, Gegenprobe 13 Seeds. Bild handel.
- M2-0.19.0: Neue Bäume in der Nähe: Fichten mit hängenden Astetagen, Laubbäume mit Gabelung, Ästen und Laubbüscheln, alle wiegen im Wind. Bilder wald/wald_nah.
- M2-0.18.0: Gebäude bekommen eigene Materialien: Ziegel, Bretter, Dachziegel mit Moos, Beton, Regenspuren, Algen, je Haus etwas andere Farbe; bei Regen werden Wände und Dächer dunkler und glänzen. Fehler behoben: bei Regen stand fast der ganze Boden unter Wasser. Bilder dorf/hauswand/dorf_regen/stadt.
- M2-0.17.0: Getötete Zombies fallen um und bleiben 2,5 Minuten liegen. Neue Kleidung: Jacke, Mantel, Kittel, Arbeitsanzug. Bilder zombie_kleidung/zombie_gefallen.
- M2-0.16.0: Zombies sind jetzt eigene Menschenfiguren statt Klötzen: Glieder, Gesicht, Kleidung in Varianten, Hinken, schlaffe Arme; Gehen, Jagen, Ausholen und Zusammensacken entstehen im Shader. Ferne Detailstufe ab 45 m. Bilder zombies/zombie_nah/zombie_seite (`-- --bilder --nur-zombies` nur diese). Am PC noch zu messen.
- M2-0.15.1: Schläfer liegen auch im Obergeschoss.
- M2-0.15.0: Wegweiser an Kreuzungen außerorts: gelbe Tafeln mit Pfeil, Ortsname und Entfernung, Autobahn in Blau; je ankommender Richtung eine Tafel. Ansichtsbilder wegweiser/wegweiser_nah.
- M2-0.14.0: Die Autobahn führt an jeder Kreuzung auf Damm und Brücke über die anderen Straßen, diese gehen unten durch (Durchfahrt ≥ 5 m, Pfeiler neben der Straße). Wohnhäuser teils zweigeschossig mit Holztreppe; Zombies steigen Treppen. Generator ls-gen-1.8 (alte Spielstände passen nicht mehr). Tests 27/27, Gegenprobe 13 Seeds.
- M2-0.13.0: Straßenverschleiß (M2-25): Zustand je 25-m-Abschnitt, Zerfall über Spielzeit, Witterung und Horden, sichtbar als Risse, Schlaglöcher und Bewuchs, gespeichert. Leitplanken und Mittelwand folgen der Steigung, weiche Straßenkanten. Generator ls-gen-1.7. Neu: Ansichtsbilder ohne PC mit `-- --bilder` (unter Linux mit xvfb-run und --rendering-driver opengl3), Ablage tests/results/bilder.
- M2-0.12.0: Straßenausstattung: Leitplanken, Mittelwand, Trümmersperren mit Wracks an den Autobahnenden, Orts- und Ausfahrtschilder mit Beschriftung. Generator ls-gen-1.6: Mindestradius je Straßenklasse (keine Haarnadeln auf der Autobahn), rechtwinklige Querung der Autobahn, Umgehungen nie parallel zur Autobahn, Plattenenden bündig. Gegenprobe mit 13 Seeds.
- M2-0.11.0: Brücken an allen Kreuzungen befestigter Straßen mit der Autobahn (Fahrbahn 6,8 m über der Autobahn, Pfeiler, Widerlager, Geländer, auch schräg; begehbar, im Rauchtest geprüft). Straßen werden je Pixel nur vom nächsten Abschnitt geprägt (saubere Kreuzungen).
- M2-0.10.0: Ortsaufbau mit Bezirken: Ortsstraßenraster in Kleinstadt und Stadt, Zentrum, Wohngebiete mit Gärten, Industriegebiet mit Lagerhallen (neue Gebäudeart), Straßendörfer mit Seitenstraßen, Höfe mit Scheune am Rand. Autobahn gestreckter trassiert. Jeder Testlauf schreibt eine Übersichtskarte tests/results/karte_LORD-16.png.
- PC-Stand über GitHub (privates Repo chevchalios-bit/lordsurvival): auf dem PC `git pull`, bauen, testen, Exe exportieren (builds\LordSurvival.exe, Start über Spielen.bat / Desktop-Verknüpfung).
- Alles wird gespeichert. Tests ohne Fenster 28/28, Rauchtest M2 vollständig (inkl. Aufträge und Laden).
- Offen: Lüftungsgeräusch, Begehung und Messung am PC, Aufträge Teil 2 (Kombination, Grabung, Händler).

**Pflichttest 5.12.2026 21:22** (RTX 4080, i5-13600KF, 2560×1440, Hoch, 1.571 Zombies aktiv, 703 sichtbar): Ø 257 FPS, p99 5,30 ms, p99,9 8,79 ms, 1-%-Low 134 FPS, langsamste Sekunde 193 FPS, Max 56,5 ms, 17 Bilder über 8,33 ms → „p99 erreicht, Ausreißer vorhanden“. **Vorläufig:** 7 Days to Die lief parallel. Vollbildtests erst wieder, wenn Lord Bescheid gibt. Ursachen der Ausreißer: 8 ohne Zuordnung (Rendern), 5 GC Gen2, 2 Gelände-Upload. Gegenmaßnahme danach: Speicherbereinigung im Spiel auf SustainedLowLatency, Messung ohne Allokationen je Bild.
Meilenstein 1 „Verlassenes Tal“ ist programmiert, kompiliert und ohne Fenster getestet. **Nicht** am Bildschirm gespielt oder gemessen (in der Entwicklungsumgebung gibt es keine Grafikkarte). Grafische Abnahme und 120-FPS-Nachweis sind offen.

Umgesetzt:
- Welt 3 × 3 km aus Seed: Höhenfeld, Gebirgsrand als Grenze, Ruinenstadt mit Kern, 2 Kleinstädte, 4–7 Dörfer (7–30 Gebäude, Kirche/Laden/Werkstatt/Feuerwehr), Weiler (2–6), Höfe, Jagdhütten, Waldhäuser, Raststätten, Straßennetz und überwucherte Pfade, zusammenhängende Wälder. Generatorprotokoll in `logs/generator_<seed>.txt`.
- Begehbare Häuser mit Tür, Fensteröffnungen, Satteldach/Flachdach mit Brüstung, Kisten mit Beute, Kletterhilfen (Holzstapel → Anbau → Dach).
- Spielfigur: Gehen, Sprinten, Ducken, Springen, Kantengriff und Hochziehen bis 2,35 m, Überwinden bis 1,15 m im Sprint, Rutschen, Abrollen, Fallschaden mit Verstauchung/Bruch, Traglast nach Masse.
- Versorgung: Gesundheit, Ausdauer (aktuell/maximal getrennt), Nahrung, Wasser, Blutung, Verstauchung, Bruch, Erschöpfung, Ruhr – jeweils mit Quelle, Restzeit, Behandlung.
- Zombies: Ortsdichte je 250 × 250 m nach 10a, Wanderhorden nach 10b (6–24 h, 55/30/12/3 %), Ankündigung über Geräusche, Wahrnehmung über Geräusch und Sicht, Nah-/Mittel-/Fernsimulation, ein Draw Call für alle Zombies.
- Tag/Nacht, Wetter (klar, bewölkt, Regen, Nebel, Gewitter mit Warnung), volumetrischer Nebel, Nässe auf dem Boden.
- Leistungsanzeige (F3) und 60-s-Messlauf (F4) mit CSV; Pflichttest-Knopf „600 Zombies“.
- Autosave alle 5 min, 10 Generationen, Prüfsumme, atomares Schreiben, Rückgriff auf älteren Stand, Abschlussstand beim Beenden. Jede neue Welt bekommt einen eigenen Ordner.

## Letzte erfolgreiche Sicherung
Quellstand als Git-Commit in der Entwicklungsumgebung und als Dateien in `I:\LordSurvival`. Die 15-Minuten-Sicherung auf deinem PC wird mit `tools\sicherung_einrichten.ps1` aktiviert (noch nicht eingerichtet).

## Tests
`tests/results/testbericht_M1.md`: **15 bestanden, 0 fehlgeschlagen** (Seeds, Siedlungen über 5 Seeds, 10.000 Horden, Horde 350, Dichte je Zone, Kachelrückkehr, 4 Speicherprüfungen, Bildzeit-Auswertung, Zombie-CPU 1.500 aktiv: p99 0,26 ms je Takt). Rauchtest ohne Fenster: Welt, 600 Physikbilder mit Laufen/Sprinten/Springen, Speichern, Laden – ohne Fehler.

## Rollen-Prüfungen
- Controller/QS: 20 Befunde. Behoben: Rucksackverlust beim Tod (P0), mehrere Rucksäcke, Horden-Stau nach drei Zügen, Rückgriff-Hinweis, Weltordner/Überschreiben, Ruckeln (Physik jetzt 120 Hz), Angriffe durch Wände, Dächer unerreichbar, Weltgrenze/Fallrettung, Wiedereinstieg, Schürzen, Tod/Menü, Generatorversion, gleichzeitiges Speichern, Wetterwarnung im Stand, Kirchturm vor Tür, UI-Skalierung, Log-Dateiname.
- Performance-Agent: 12 Vorschläge. Umgesetzt: Himmel inkrementell, Schattenfilter gesenkt, Zombie-Puffer nach Bedarf, enge Zombie-Hülle, Innenraum-Prüfung gedrosselt, Chunk-Anforderung gedrosselt, Upload-Zeitbudget 1 ms, Sichtweite 1.100 m, Bäume bis 480 m, Lampe ohne Schattenkosten, Volumetrik 64/48.

## Offene Fehler / Grenzen von M1
- Zombies betreten keine Häuser; im Haus ist man vor Angriffen sicher (Vereinfachung bis Voxel/Türen in M2).
- Wahrnehmung ohne Sichtlinie im Gelände (nur Gebäude schirmen ab).
- Zombies und Bäume sind Platzhalter aus Grundkörpern, keine Animation. Realismus nach 04a–04c offen.
- Ferne Zombies über 650 m werden nicht gezeichnet.
- Gelände-Chunks noch nicht zusammengefasst (Draw-Call-Risiko, Board M1-15), Kollision über ConcavePolygonShape.
- Kein Klang. Keine Bunker, keine Voxel-Zerstörung, keine Fahrzeuge, kein Handwerk, kein Mehrspieler.

## Nächster konkreter Schritt
1. Lord: Godot 4.7.2 .NET + .NET 8 SDK installieren, Projekt öffnen, bauen, starten (README.md).
2. Lord: Pflichttest starten und die 6 Messszenen aus `docs/MESSANLEITUNG.md` mit F4 messen; `messlaeufe.txt` zurückgeben.
3. Direktor: nach den Messwerten M1-15 (Chunk-Zusammenfassung) oder GPU-Maßnahmen priorisieren, dann M2 Bunker & Zerstörung beginnen.
