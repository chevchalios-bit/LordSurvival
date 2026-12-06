# Blockformen (Board M2-27b, Master v18 04d)

Lord 6.12.2026: Baublöcke in allen möglichen Formen, mindestens so viele wie das Vorbild 7 Days to Die, lieber mehr. Mechanik wie im Vorbild, Formen, Namen und Optik sind eigene Entwürfe. Aus dem Vorbild wurde nur gezählt (Lords `shapes.xml`, nur lesend), keine Namen und keine Geometrie übernommen.

## Stand 6.12.2026

**2.335 Formen** in 12 Kategorien (Vorbild: 2.247 Formen). Formen, die nur gedreht, gekippt oder gespiegelt einer anderen gleichen, zählen nicht: Der Katalog verwirft sie beim Aufbau (1.949 verworfen), der Test prüft alle Paare. Zusätzlich prüft SameOutlineTest die Außenform unabhängig von der Zerlegung in Teile (Belegung 48³ über alle 48 Lagen); 44 solche Doppel sind entfernt, ihre Schlüssel bleiben reserviert.

### Zähltabelle

| Kategorie (eigen) | Ist | Vorbild (Kategorie in shapes.xml) | Ziel | Bemerkung |
|---|---:|---|---:|---|
| Würfel | 384 | Square 197, Basic 42 | 400 | Teilblöcke und Klötze im Achtelraster, Achtelkombinationen, Fasen |
| Platten und Wände | 93 | (in Square) | 150 | Wandecken, T-Stöße, Kreuzungen, Wand mit Boden/Decke, Diagonalwände, Teilplatten |
| Rampen und Keile | 399 | Wedge 465 | 480 | Rampen in Achtelneigungen, Steilrampen, Absatzrampen, Grat- und Kehlecken, Spitzen, Keile |
| Dach | 313 | (in Wedge) | 300 | Dachplatten in Achtelneigungen, Firste, Giebelwände, Traufen, Dachüberstand mit Stirnbrett und Zwickel für glatte Untersicht, Gauben, Dachfenster |
| Rund | 222 | Round 253 | 300 | Rund- und Halbsäulen, Viertelrund, Kehlen, Bögen (Rund-, Segment-, Spitzbogen), Kuppeln, Rohre |
| Säulen und Träger | 122 | Poles 90 | 130 | Stahlprofile, Knoten, Streben, Säulen mit Fuß/Kopf, Vieleck-Säulen, Pilaster |
| Treppen und Stege | 97 | Stairs 75, Catwalks 87 | 170 | gerade, flach, hohl, Wangen-, Eck-, Wendeltreppen, Leitern, Laufstege, Podeste |
| Zierleisten | 178 | Trim 415 | 420 | Sockel-, Stuhl-, Deckenleisten, Paneele, Fliesensockel an Wänden und frei, Gesimse, Außensockel mit Außenecke |
| Fenster und Türen | 154 | Windows 303 | 310 | Öffnungen mittig/seitlich, Rahmenteile für große Öffnungen, Brüstungen, Stürze, Oberlichter, Sprossen, Rundfenster, Luken |
| Zäune und Gitter | 83 | (in Trim/Catwalks) | 100 | Latten-, Bretter-, Jäger-, Koppelzäune, Palisaden, Geländer, Gitter |
| Bau | 207 | Construction 59, Letters 44, Design 10 | 220 | Gerüst, Balkenlagen, Ständerwände, Dachstuhl, Bewehrung, Schrift (51 Zeichen), Straße, Schutz, Lager |
| Ruinen | 83 | Destruction 101 | 110 | Mauerreste, abgebrochene Platten, Blöcke, Treppen, Dächer, Säulenreste, Schutt |
| Deko | – | Deco 236 | – | bei uns eigene Möbel und freie Deko (04d), keine Blockformen |
| **Summe** | **2.335** | **2.247** | **2.900** | |

Das Vorbild zählt manche Formen in zwei Kategorien, deshalb ergeben dessen Spalten zusammen mehr als 2.247.
Noch unter dem Vorbild je Kategorie: Rampen, Rund, Treppen und Stege, Zierleisten, Fenster, Ruinen. Das sind die nächsten Familien.

Die vollständige Liste (Kennung, Schlüssel, Name, Kategorie, Gruppe, Formbausätze, Dreiecke, Kollisionsteile, Schaden) entsteht mit
`LS_FORMLISTE=formliste.csv LS_TEST=BlockFormsTest godot --headless --path game -- --test`.

## Bauen

- **Formenmenü** (V oder mittlere Maustaste): Kategorien des Katalogs, Suche über Name und Gruppe, Rechtsklick merkt eine Form. Ab 16 Formen zeigt das Raster nur das gewählte Material (Feinschliff beim UI-Thread).
- **Lage:** R dreht um die Hochachse, **H kippt** (Oberseite nach unten oder zur Seite), **N spiegelt**. 24 Lagen, gespiegelt 48. Gespeichert als `rot` (Bit 0–1 Drehung, 2–4 Oberseite, 5 Spiegeln); alte Stände mit 0–3 bleiben gleich.
- **Herstellung wie im Vorbild:** Je Material gibt es einen **Formbausatz** (Werkbank, Schmiede, Betonmischer wie der Block des Materials, gleicher Einsatz, ergibt 4 Sätze). Ein Satz ist ¼ Würfel: eine Form kostet 1 bis 4 Sätze nach ihrem Volumen. Die Form wird erst beim Setzen gewählt. Rückbau gibt die Sätze zurück. Die ersten 14 Formen behalten ihre eigenen Bauteile (`bau_<mat>_<form>`), lassen sich aber auch mit Sätzen setzen.
- **Spielstand:** Jeder gesetzte Block speichert zusätzlich den Formschlüssel. Neue Familien können Kennungen verschieben, der Schlüssel findet die Form trotzdem.

## Technik

- `World/BlockPoly.cs`: konvexer Körper aus einem Kasten, mit Halbräumen beschnitten. Daraus kommen Netz (Flächen nach außen), Kollision (Kasten oder konvexe Hülle je Teil, gleiche Punkte wie das Sichtnetz, Abweichung 0) und Ebenen für das Kraterfeld.
- `World/Blocks.cs`: Katalog, Lagen, Netz, Kollision, Dublettenprüfung (lageunabhängiger Kurzwert, bei Gleichstand volle Signatur über 48 Lagen).
- `World/BlockFamilies.cs`: alle Formfamilien. Neue Familien nur hinten anhängen, Schlüssel nie umbenennen.
- Hohle und runde Formen bestehen aus mehreren konvexen Teilen (z. B. Bogen = senkrechte Streifen über der Bogenlinie, Kehle = Fächer, Rohr = Ringsegmente).
- **Zerstörung:** Krater (04d, `Fracture`) für Formen ab 10 cm Stärke und 0,12 m³; dünnere Teile und Kleinteile (Drähte, Stäbe, Leisten, Zierteile; 1.237 Formen) zeigen den Schaden nur über die Schadensfarbe im Blockshader. Für dünne Formen wird das Gitter des Distanzfelds feiner.
- **Leistung:** Ø 35 Dreiecke je Form, höchstens 444 (Kugel). Netze und Kollision laufen weiter je 16-m-Abschnitt zusammengefasst (M2-27c).
- **Vorschau:** `--klasse LordSurvival.World.BlockShowcase` in der Spiel-Vorschau-Szene des TA (`docs/VORSCHAU.md`), Auswahl über `LS_FORMEN`, `LS_MAT`, `LS_STUFE`, `LS_KOLLISION=1`, `LS_WAND=4x3`.

## Später

- Copycat-Formblöcke (Lord 6.12. 18:07, Board M2-27e): Formblock übernimmt Material und Oberfläche eines anderen Blocks.
- Fehlende Familien je Kategorie (siehe Tabelle), Rohrbögen und -abzweige, Kleinbuchstaben.
- Oberflächen je Seite (Tapete, Fliese, Putzfarbe) und weitere Materialien (verstärktes Holz, Bruchstein, Lehm, Glas).
