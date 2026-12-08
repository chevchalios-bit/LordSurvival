# QS-Vollprüfung: Gesamtstand gegen Masterdokument v18

**Rolle:** Controller/QS · **Geprüfter Stand:** main `8aeea89` (Spiel M2-0.35.0-cp) · **Datum:** 06.12.2026 · **Auftrag:** Lord, vollständige Prüfung Kapitel für Kapitel
**Grundlage:** `docs/LordSurvival_Master_v18.txt` (1.571 Zeilen; Zeilenangaben beziehen sich darauf). Code unter `game/src`, Shader, `docs/`.
**Methode:** Code gelesen, nicht gespielt und nicht gebaut. Der Beta-Test (Cloud) und die Messung am PC sind eigene Prüfungen. Verlauf der Einzelbefunde: `docs/QS_PRUEFBERICHT.md`.

**Prioritäten (13d):** P0 Datenverlust, Absturz, nicht baubar · P1 nächster spielbarer Meilenstein, also nach 13f (Z. 1325): Welt, Gebäude und Zombies spielbar, dazu Blockwelt 01d/04d, Trefferreaktionen 10f, Oberfläche 12a · P2 spätere Kapitel und Feinschliff.

**Ergebnis kurz:** Kein P0. 12 P1-Befunde, die Hälfte davon im laufenden Umbau bereits auf dem Board (Blockwelt, Trefferreaktion, UI-01). Neu und noch ohne Board-Eintrag sind vor allem: Schnellleiste mit 10 Plätzen, Hauptmenü mit Optionen, Kartenfenster, Gamepad, Behälterfenster und Lagerkisten, Technical Artist in der Abnahme.

---

## Kapitelweise

| Kap. | Thema | Stand | Befund |
|---|---|---|---|
| 01 | Welt, Zeit, Erkundung | weitgehend | Seed, Generatorversion, Wasser, Straßen, Orte gespeichert ✓. **Fehlt:** Biome (Z. 93), Kartennebel, Wegpunkte, Gruppenmarker (Z. 93) → V7, V17 |
| 01a | Dörfer und Wohnplätze | ✓ | Dörfer, Weiler, Einzellagen, Abstände, Tests über Seeds |
| 01b/01c | Bunker | ✓ | Stufen 1–5, Zugänge, Hinweise, Strom, Dichtheitstest. Lüftungsgeräusch fehlt (kein Klang, V21) |
| 01d | POI-Arten in drei Zuständen | in Arbeit | Nur Merkmal „Ruine“. Drei Zustände je Art fehlen (Board M2-27) → V1 |
| 02 | Überleben | weitgehend | Versorgung, Zustände inkl. Infektion/Ruhr, Schwimmen/Atemluft, Tod mit Rucksack, Schlafsack ✓. Leiter ✓ (A22). Spielermodell „bei Gelegenheit“ (Z. 205) offen, P2 |
| 02a | Parkour | Grundlagen | Kantengriff, Überwinden, Rutschen, Abrollen ✓. Wandlauf/Wandsprung/Hangeln offen, P2 |
| 03 | Wetter und Biome | Teil | Wetter, Gewitterwarnung, Nebel, Nässe ✓. Biome, Biomgefahr, Stürme mit Schutzsuche fehlen → V17 |
| 04 | Bauen, Statik | ✓ | Blöcke, Vorschau, Statik mit Masse/Last, Neubewertung, Aufwerten, Rückbau, Reparatur. **Fehlt:** Pipette/Farbe/Texturseiten (A14), Basis-Elemente (Türen, Luken, Leitern, Lagerkisten, Schlösser, Codes) im Eigenbau (Z. 285) → V9 |
| 04a/04b | Bildgestaltung, Licht | ruht (13f) | Grafik M6 ruht laut 13f bis Assets gewählt. Grafische Abnahme offen |
| 04c | Zielrichtung, Assets | ✓ | LIZENZEN.md ✓. Asset-Pipeline `_quellen` liegt am PC außerhalb des Repos ✓ |
| 04d | Blockbaukasten | in Arbeit | 12 Formen × 7 Materialien, Kollision je Abschnitt ✓. **Fehlt:** Weltgebäude aus Blöcken (V1), Spiegeln, Oberflächen, Zählung gegen das Datenregister (A16), freie Deko (Z. 399) → V3, Möbel/Stationen mit formgenauer Hülle (Z. 391) → V4 |
| 05 | Rohstoffe | Teil | Bäume fällen, Abbau mit Werkzeugklasse ✓. Stamm fällt nicht (A18). **Fehlt:** Erze/Bergbau, Anbau (Z. 423), Jagd → V18 |
| 06 | Inventar, Beute | Teil | Masse/Tragfähigkeit, Qualität/Zustand ✓. **Fehlt:** Behälterfenster, Transfer, Ablegen, Teilen, Sortieren (Z. 437). Beute landet beim Durchsuchen automatisch komplett im Gepäck (`Main.cs` UpdateSearch). Keine Wiederauffüllung (Z. 445) → V9, V22 |
| 07 | Fortschritt | gering | Nur 3 Wissenseinträge. Erfahrung, Level, Fertigkeiten, Forschung fehlen (Z. 455–459) → V19 |
| 08 | Herstellung | ✓ | 6 Stationen, Warteschlange, Brennstoff, Handherstellung im Rucksack, Filter |
| 09/09a/09b | Aufträge, Handel | ✓ | 8 Auftragsarten, Stufen 1–6, Händler, Ruf, Automaten, Schatzkarten. Gebietsrücksetzung (Z. 507) fehlt, P2 |
| 10 | Gegner | Teil | Wahrnehmung, Wege über Brücken (A24 Grundfall) ✓, Blutmond ✓. **Fehlt:** Tiere, besondere Gegnertypen (Z. 575), Trefferzonen, Rüstung, Fernkampf (Z. 587) → V11 |
| 10a/10b/10c | Dichte, Horden, Massen | ✓ | Zahlen geprüft. Einstellbarkeit nur für Blutmond (Z. 661) → V23. Horde kündigt sich per Text an, nicht per Klang (Z. 639) → V21 |
| 10d/10e | Leistung 143 FPS | ✓ Code | Budget 6,99 ms zentral, Kamera interpoliert. **Offen:** A25 Zombies ohne Interpolation. Messung am PC offen. Optionen „später“ |
| 10f | Treffer, Ragdoll, Gore | fehlt | Board M1-16c geplant → V10 |
| 11–11j | Elektrik, Fahrzeuge | nach Plan nicht begonnen | M3 nach PC-Abnahme (13f) ✓. Stromnetz (Z. 779) fehlt → V20 |
| 12 | Bedienung, Audio | gering | **Kein Klang** (Z. 1095), keine Untertitel, keine Optionen, kein Gamepad → V6, V8, V21 |
| 12a | Oberfläche wie UL | fehlt | Vergleichstafeln abgenommen (Z. 1117), Umsetzung UI-01 offen. Schnellleiste hat 6 statt 10 Plätze, kein Mausrad (Z. 1119); kein Hauptmenü mit Hintergrundbild und Optionen (Z. 1123), nur ein Pausenmenü; kein Kartenfenster (Z. 1127) → V5, V6, V7 |
| 13/13b | Speichern | ✓ | Autosave 5 min, 10 Generationen, Migration v2. Regeln für Chunk-Reset und Loot-Respawn (Z. 1143) fehlen → V22. Mehrspieler M7 |
| 13a/13d/13e/13f | Ablauf, Rollen | Teil | STUDIO.md mit allen Rollen ✓. **Board:** Technical Artist steht bei keiner Aufgabe in „Abnahme durch“, obwohl er jede optische Änderung abnimmt (Z. 1281) → V15 |
| 14 | Freigabe | später | – |

## Befundliste

| Nr | Prio | Zeile (v18) | Befund | Board |
|---|---|---|---|---|
| V1 | P1 | 01d Z. 177–197; 04d Z. 381–413 | Weltgebäude bestehen noch aus Box-Bauteilen, nicht aus dem Blockbaukasten. Drei Zustände je POI-Art fehlen | M2-27 (in Arbeit) |
| V3 | P1 | 04d Z. 399 | Freie Deko (Lampe auf Werkbank) fehlt | M2-27 |
| V4 | P1 | 04d Z. 391 | Möbel und Stationen ohne formgenaue Hülle (unter Tisch kriechen) | M2-27 |
| V5 | P1 | 12a Z. 1119 | Schnellleiste hat 6 statt 10 Plätze, Taste 0 und Mausrad fehlen | **neu** |
| V6 | P1 | 12a Z. 1123; 12 Z. 1095 | Kein Hauptmenü mit Hintergrundbild, Laden, Koop, Optionen (Grafik, Anzeige, Ton, Steuerung, Spiel), Mitwirkende. Einstellungen werden nicht gespeichert | **neu** (UI-01 ergänzen) |
| V7 | P1 | 12a Z. 1127; 01 Z. 93 | Kein Kartenfenster mit Luftbild, Kartenwissen, Wegpunkten, Markern | **neu** |
| V8 | P1 | 12a Abnahme Z. 1131 | Keine Gamepad-Belegung, Fenster nicht per Controller bedienbar | **neu** |
| V9 | P1 | 06 Z. 437; 04 Z. 285 | Kein Behälterfenster: Beute geht komplett ins Gepäck, kein Zurücklegen, Ablegen, Teilen, Sortieren. Keine eigenen Lagerkisten, Türen, Luken, Leitern, Schlösser im Eigenbau | **neu** (mit UI-01 Rucksack) |
| V10 | P1 | 10f Z. 733–773 | Trefferreaktion, Ragdoll, Gore, Trefferzonen fehlen | M1-16c |
| V15 | P1 | 13e Z. 1281, Abnahme Z. 1303 | Technical Artist fehlt in „Abnahme durch“ bei optischen Aufgaben (M2-27, M1-16b, M6-*) | **neu** |
| A25 | P1 | 10e Z. 711; 04a | Zombies werden nicht interpoliert (Ruckeln bei 143 FPS) | gemeldet |
| A16 | P1 | 04d Z. 389 | Spiegeln, Oberflächen, Zählung gegen das Datenregister | M2-27b |
| V11 | P2 | 10 Z. 587 | Rüstung, Fernkampf, besondere Gegnertypen, Tiere | – |
| V17 | P2 | 01/03 Z. 93, 255 ff. | Biome, Biomgefahr, Stürme | – |
| V18 | P2 | 05 Z. 417–423 | Erze, Bergbau, Anbau, Jagd | – |
| V19 | P2 | 07 Z. 455–459 | Erfahrung, Level, Fertigkeiten, Forschung (Fenster laut 12a nötig) | – |
| V20 | P2 | 11 Z. 779 | Stromnetz | – |
| V21 | P2 | 12 Z. 1095; 10b Z. 639 | Kein Klang. Horden kündigen sich nur per Text an, Lüftungsgeräusch als Bunkerhinweis fehlt | M1-17 |
| V22 | P2 | 06 Z. 445; 13 Z. 1143 | Keine Wiederauffüllung von Beute, keine Regeln für Chunk-Reset | – |
| V23 | P2 | 10c Z. 661 | Ortsdichte, Hordengrößen, Wahrscheinlichkeiten nicht einstellbar | – |
| A14, A18, C2 | P2 | 04, 05, 10 | Pipette/Farbe/Texturseiten; Stamm fällt nicht; Blutmond-Gegner folgen nicht in Bunker | gemeldet |
| – | P2 | 09 Z. 507 | Gebietsrücksetzung bei Aufträgen fehlt | – |

## Empfehlung zur Reihenfolge

Innerhalb von 13f zuerst die P1-Punkte, die jede Begehung betreffen: A25 (Ruckeln), V5/V9 (Schnellleiste, Behälter) mit UI-01, dann V1/V3/V4 im Blockwelt-Umbau, V6–V8 mit UI-01, V10 parallel. Die P2-Punkte bleiben auf der Liste und werden vor jedem zugehörigen Feature erneut gegen das Dokument geprüft.
