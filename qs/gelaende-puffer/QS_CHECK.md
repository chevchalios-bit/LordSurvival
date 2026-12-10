# QS_CHECK Gelände-Puffer (gc1-P1 des Leistungsprüfers, 9.12.)

Branch claude/gelaende-puffer, Kopf 87e891c7 (+ dieser QS_CHECK), Basis main c1047851. Master v18 10e (Welt-Streaming) und 13d (Leistung).

## A Auftrag
P1 des Leistungsprüfers (9.12. 07:10, Ober-QS): Die Hintergrund-Jobs von TerrainManager.BuildJob legten etwa 2,3 von 3,1 KB je Bild an. Das löste Gen1-Pausen bis 19,6 ms in der Stadt aus.
Ziel: Puffer wiederverwenden, unter 1 KB je Auftrag nach dem Aufwärmen, Hintergrundbelegung unter 0,3 KB je Bild.

## Änderung (nur TerrainManager.cs, neuer Test)
- Bauaufträge samt Puffern kommen aus einem Pool, der nur im Hauptfaden benutzt wird (RentJob/ReturnJob).
  - Die Puffer sind einmal auf Stufe 0 ausgelegt (Punkte, Normalen, Farben, Indizes, Kollisionsflächen).
  - Die Baumlisten werden geleert statt neu angelegt.
- Statt `Task.Run(() => …)` reicht ThreadPool.UnsafeQueueUserWorkItem den Auftrag selbst weiter (IThreadPoolWorkItem). Dadurch entfallen Task, Closure und Delegat.
- `List<int>` plus `ToArray()` sind durch einen festen Indexpuffer ersetzt. Die Schürzen werden über EdgeVert(side, t, n) gebaut statt über vier Func-Lambdas mit Closure.
- Godot bekommt Spans: `Variant.CreateFrom(Span)` für das Mesh und `SetFaces(ReadOnlySpan)` für die Kollision. Godot kopiert ohnehin in eigene Packed-Arrays.
- Auch die verworfenen Aufträge (Abschnitt entladen, Fehler) gehen in den Pool zurück.

## Test
TerrainJobPool:
- Nach dem Aufwärmen belegt jeder Auftrag höchstens 24 B. Das ist die Rng-Instanz.
- Die Prüfsumme ist über 5 Fälle gleich, Pool gegen frische Puffer, Stufen 0/1/2, mit und ohne Kollision und Bäume.
- Derselbe Abschnitt nach einem Stufenwechsel ergibt dieselbe Summe.

## G Gleichheit alt/neu (Geometrie)
Ein einmaliger Vergleich (Testhilfe temporär auf main c1047851 eingesetzt, nicht committet) ergibt bei 7 Abschnitten byte-gleiche Prüfsummen.
- Erfasst sind Punkte, Normalen, Farben, Indizes, Kollisionsflächen und Baumlagen.
- Ein Abschnitt hat Schachtlöcher (6906 Indizes).

| Abschnitt/Stufe | Prüfsumme alt = neu | Belegung alt | Belegung neu |
|---|---|---|---|
| 0,0 / 0 (Aufwärmen) | 96837BBE20D60C8B | 179 160 B | 150 680 B (Pool angelegt) |
| 1,0 / 0 | 0F029F97090D4AC1 | 178 584 B | 24 B |
| 2,1 / 2 | DFBB0980380D9BFD | 3 848 B | 0 B |
| 0,3 / 1 | 057E06742B75AE7B | 9 984 B | 24 B |
| −1,−1 / 0 | B9D5ABB66FED6DA3 | 108 256 B | 24 B |
| 5,−4 / 0 | EA88847DFBCEEB32 | 180 568 B | 24 B |
| −6,2 / 1 | CFAEE1F677C7C396 | 10 256 B | 24 B |

Rauchtest: Motorfehler 0, „alles ok“.

## M Maßstab
Keine Maßänderung. Abschnitt 64 m, Schürzentiefe und Detailstufen sind unverändert (die Geometrie ist byte-gleich, siehe G).

## P Leistung
Cloud, `--messlauf dorf --sekunden 30`, headless, gleiche Maschine, 4345 Bilder:

| | vorher c1047851 | nachher 87e891c7 |
|---|---|---|
| Belegung je Bild, alle Fäden | 3,9 KB | 0,9 KB |
| davon Hintergrund (alle − Hauptfaden) | 2,9 KB | ≈ 0,0 KB |
| Hauptfaden | 1,0 KB | 0,9 KB |
| Belegung je Bild p99 | 131,4 KB | 8,0 KB |
| verwaltet am Ende | 239 MB | 136 MB |
| Prüfregel R (Cloud, nur Hinweis) | 1 Bild > 13,99 ms, Max 32,96 ms | 0 Bilder > 13,99 ms, Max 13,79 ms |

- Die Gen0/1/2-Zähler (35/33/25 gegen 34/32/24) prägt in 30 s die Weltgenerierung beim Start. Für die Gen1-Frage zählt die laufende Belegung, und die ist im Hintergrund weg.
- Speicher: 7 Aufträge im Pool von je etwa 150 KB, zusammen etwa 1 MB dauerhaft.
- PC-Lauf: keiner eigens. Nach dem Merge prüft der 3-Uhr-Nachtlauf (Release) die gc1-Spitzen in der Stadt, wie Lord 9.12. 06:24 festgelegt hat.

## Vorher/Nachher-Bilder
Projektablage lordsurvival/bilder/gelaende-puffer/, vorher_nachher_{gebirge,luftbild,fluss,see}.jpg (--bilder --nur-landschaft, lavapipe).
Die Pixelunterschiede stammen von Wolkenzug, Wellen, Graswind und dem Nachladezeitpunkt ferner Häuser. Das Gelände ist gleich, belegt durch die byte-gleiche Geometrie unter G.

## Master-Abgleich
- 10e: Aufbau weiter in Hintergrundfäden, Vorladen und Upload-Budget unverändert.
- 13d: 0 B je Bild im Takt, Hintergrund jetzt ebenfalls fast ohne Belegung.
- Keine Abweichung vom Master. Keine neuen Assets, keine .uid-Dateien.
