# Blockwelt – Entwurf (Board M2-27)

Grundlage: Lord 6.12.2026 07:55–08:01 und Master v17 Kapitel 04 (Voxel, Baustatik), 04a („Das Voxelraster dient der Zerstörbarkeit“), 04b (Licht reagiert auf entfernte Wände), 09 (POI-Aufbau), 10/10e (Wege, Zombies schlagen Blöcke ein, 600-Zombie-Budget), 01/13 (gleicher Seed = gleiche Welt, Migration, Änderungen bleiben erhalten).

## Ziel

Häuser und alle POI der Welt bestehen aus denselben Blöcken, die der Spieler herstellt und setzt. Kein Gebäude ist ein fertiges 3D-Modell. Aufbau und Spielgefühl orientieren sich stark am Vorbild, Grundrisse, Namen und Optik sind eigene.

## Raster und Formen

- Raster 1 m, Geschosshöhe 3 Blöcke. Gelände bleibt ein eigenes, natürlich geformtes Höhenfeld (04a), nur Bauten liegen im Raster.
- Formen je Block (Drehung in 90°-Schritten, Spiegeln): Würfel, Platte (Boden/Decke, ¼ m), Wand (¼ m an einer Zellkante), Halbblock, Treppe, Schräge (Dach 45° und 22,5°), Dachfirst, Fensterrahmen, Türrahmen, Balken, Säule, Geländer.
- Formenkatalog (M2-27b, 6.12.): 2.322 eigene Formen in 12 Kategorien, 48 Lagen, Formbausätze je Material, siehe `docs/BLOCKFORMEN.md`.
- Materialstufen: Holz, Ziegel, Putzmauerwerk, Beton, Stahlbeton, Stahl, Blech. Je Stufe: Lebenspunkte, Masse, Tragfähigkeit, Werkzeugklasse und Ausbeute (siehe `World/Harvest.cs`).
- Farbe/Texturseite je Block (Tapete, Fliese, Putzfarbe) als Variante, nicht als eigener Blocktyp.

## Kollision nach Form

- Jede Form hat eine eigene, wiederverwendete Kollisionsform (Würfel = Kasten, Platte/Wand = flacher Kasten, Treppe = Stufenprofil, Schräge = Keil). Möbel und Stationen: konvexe Hülle aus ihrem Modell.
- Leistung: keine Einzelkörper je Block. Kollision und Netz werden je Abschnitt (16 × 16 m) zusammengefasst und nach Änderungen im Hintergrund neu gebaut. Trefferprüfung über Treffpunkt und Flächennormale in die Rasterzelle.

## Statik

Dieselbe Rechnung wie bei Spielerbauten (`BaseBuilder`: Masse, Tragfähigkeit, Bodenanbindung, seitliche Weitergabe). Nach jeder Änderung werden nur die betroffenen Verbindungen neu bewertet. Einsturz erzeugt Trümmerblöcke, die wieder Werkstoff geben.

## Gebäude und Zustände

- Jede Gebäudeart (Wohnhaus, Bauernhof, Scheune, Werkstatt, Feuerwache, Raststätte, Supermarkt, Tankstelle, Büro, Schule, Kirche, Hochhausblock …) ist eine Vorlage aus Blöcken mit Zugängen, alternativen Wegen, Schläfergruppen, Endraum und Beute (09).
- Je Vorlage drei Zustände, reproduzierbar aus Seed und Ort:
  - **intakt, fluchtartig verlassen:** Möbel stehen, Türen offen, Koffer, umgekippte Stühle, Essen auf dem Tisch, offene Schränke;
  - **zerstört:** fehlende Wandstücke, eingebrochene Decken, Trümmer, Brandspuren;
  - **völlig zerstört:** Ruine, nur Grundmauern und Schutt.
- Bestehende Aufträge, Bunker, Keller, Treppen und Schläfer laufen weiter (Test je Art).

## Deko

Bilder, Lampen, Pflanzen, Flaschen und andere Kleinteile liegen nicht im Raster. Sie haften frei an Flächen (auch auf Werkbank, Ofen, Regal) und haben keine oder nur eine einfache Kollision.

## Generator und Speichern

Neue Generatorversion `ls-gen-3.0` mit Migration: alte Stände behalten ihre Bauteil-Häuser. Blockänderungen werden je Abschnitt gespeichert. Zombie-Wege werden nach Blockänderungen lokal neu bewertet.

## Reihenfolge

1. Blockkatalog mit Formen, Herstellung, Abbau (Teil 1 erledigt: M2-0.32.0-cp Abbau/Bäume)
2. Kollision nach Form, Abschnitts-Netze
3. Wohnhäuser aus Blöcken, gleiche Statik
4. Zustände je Gebäudeart, neue POI
5. Freie Deko
