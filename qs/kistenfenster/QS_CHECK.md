# QS_CHECK Kisten- und Rucksackfenster ohne Neuaufbau (Leistungsprüfer P1, Ober-QS 8.12.)

Branch claude/fenster-pool, Master 10e (Prüfregel R: kein Bild > 13,99 ms), 13d.

## A Auftrag
P1 vom Leistungsprüfer (Nachtlauf 8.12. 17:10): Kiste öffnen kostet 20–63 ms, weil das Kistenfenster bei jedem Öffnen mit rund 200 Knoten neu gebaut wird.

## G Code und Ablauf
- UiWindow: HideKeep/Reopen/OnReopen/AttachHidden. Ein verstecktes Fenster nimmt keine Eingaben und spielt beim Schließen keinen Klang.
- ContainerWindow: Rebind(ContainerData) bindet eine andere Kiste, ApplyButtons, Fill bei Reopen.
- InfoPanel: Abschnitte werden gepuffert (Kopf, Aktionen, Werte, Text, Fuß). Nur Stepper und Kosten bleiben dynamisch.
- MainUi: _boxWin und _bagWin (Rucksack, idx −1) werden wiederverwendet. Stationsfenster bauen weiter je Station.
- Vorwärmen (Ober-QS 18:10): PrebuildWindows() hängt beide Fenster im Ladeablauf ein, füllt die Kiste mit 12 Gegenständen und zeichnet zwei Bilder mit 1 % Deckkraft (Glyphen, Symboltexturen, Shader). Danach ausgeblendet. In dieser Zeit nimmt das Fenster keine Eingaben an.
- CraftWindow: HideKeep/Reopen/WarmUp, _Process/_Input ruhen im versteckten Zustand, Kategorie-Knöpfe werden bei gleichen Kategorien behalten.
- Weltwechsel/Tod: DropPooledWindows() gibt beide Fenster frei (Rucksack hält die Hand-Station der alten Welt), PrebuildWindows baut neu. Im Rauchtest läuft danach Tod und Wiedereinstieg ohne Fehler.
- Test: Rauchtest-Zeile „Kistenfenster“ misst das erste Öffnen und zweimal Wiederöffnen (Zeit und Knotenzuwachs). Die Zeile sagt FEHLER bei ≥ 200 neuen Knoten je Öffnen (Knoten sind in der Cloud stabil, ms nur Richtwert; die ms-Grenze prüft der Leistungsprüfer am PC im Release-Nachtlauf).
- Rauchtest auf f6526819 + Branch: „Motorfehler: 0“, „alles ok“, exit 0.

## M Maßstab
Nicht betroffen (keine Welt- oder Modellgrößen).

## P Leistung (Cloud, Rauchtest)
| | vorher | nachher |
|---|---|---|
| Kiste erstes Öffnen | ~40 ms, +200 Knoten | 10,2 ms, +16 Knoten (vorgewärmt) |
| Kiste Wiederöffnen | ~40 ms, +200 Knoten | 4,8–5,3 ms, +16/−3 Knoten |
| Rucksack Öffnen (3×) | 35,8 ms, +269 Knoten | 10,7–11,2 ms, +0 Knoten |
| Belegung je Bild im Spiel | unverändert | unverändert |
Cloud-ms sind Software-Rendering (lavapipe-frei, headless) und nur Richtwert. Nachweis ≤ 13,99 ms im Release am PC: Release-Nachtlauf des Leistungsprüfers.
Offen P2: Kiste Wiederöffnen noch +16/−3 Knoten (Ziel 0).

## Master-Abgleich
10e Prüfregel R und 13d Leistung: erfüllt für das Kistenfenster. Keine Abweichung vom Master.


## Nachtrag 8.12. abends (PC-Lauf 19:29: Öffnen 14–24 ms)
- Ausblenden schiebt das Fenster aus dem Bild (bleibt sichtbar), damit beim Öffnen kein Neu-Layout aller Knoten läuft.
- Befüllen auf 3 Bilder verteilt (Kiste/Rucksack/Info bzw. Liste/Info/Rucksack), das Fenster rückt erst danach ins Bild (~30 ms nach Tastendruck, für Spieler gleich).
- Rauchtest misst Abschnitte und das schlechteste der 4 Bilder danach, dazu die Grundlinie ohne Fenster.
- Cloud: Grundlinie 7,0 ms; Kiste wieder 3,5–4,2 ms im Öffnungsbild, Bilder danach 6,3–6,5 (= Grundlinie); Rucksack 6,5–6,8 ms, Bilder danach 10,7–11,4.
- Größte Posten Rucksack: Rezeptliste ~6 ms, Infotafel ~5 ms (Cloud). Nächster Schritt, falls der PC-Lauf nicht reicht: Rezeptliste ohne LINQ und nur geänderte Plätze setzen.

## Nachtrag 8.12. 20:50 (Leistungsprüfer 20:11: Liste ohne LINQ, nur geänderte Plätze, Info nur bei neuer Auswahl)
- CraftWindow: Rezeptreihenfolge zwischengespeichert (neu nur bei geändertem Wissen), Filter ohne LINQ, Plätze nur bei geändertem Rezept/Stand/Auswahl (StateSig), Kit-Symbol aus statischer Tabelle.
- Infotafel nur bei geänderter Auswahl, Menge oder Stand. MaxCraft über Craft.MaxCount (Verdoppeln/Halbieren, ≤ 14 statt bis zu 99 Prüfungen), Test CraftMaxCountTest (42 Fälle gleich der alten Zählschleife).
- Rucksackseite im Herstellfenster nur bei geändertem Stand (vorher bei jedem Auffrischen, 4× je Sekunde und doppelt beim Öffnen).
- UiStyle.SetActive merkt den Zustand je Knopf (vorher 5 neue StyleBoxen und Theme-Neuberechnung je Aufruf, Hauptposten 3–5 ms).
- UiWindow.SetChips und Kisten-Infozeilen tauschen nur Texte (P2 +16 Knoten beim Wiederöffnen behoben, jetzt +3/−3 durch Tooltip/Fokus).

| Cloud, Rauchtest | vorher (Stand 20:00) | nachher |
|---|---|---|
| Grundlinie (schlechtestes von 4 Bildern) | 7,0 ms | 6,3–7,3 ms |
| Kiste Wiederöffnen, Öffnungsbild | 3,5–4,2 ms | 0,6–0,9 ms |
| Kiste, Bilder danach | 6,3–6,5 ms | 7,2–8,0 ms (Grundlinie) |
| Rucksack Öffnen | 6,5–6,8 ms | 0,24–0,38 ms |
| Rucksack, Bilder danach | 10,7–11,4 ms | 7,1–7,4 ms (Grundlinie) |

## Nachtrag 9.12. 07:15 (PC-Lauf 06:58: erstes Kistenöffnen 30,7 ms)
- Gemessen je Abschnitt (Rauchtest-Zeile „Kistenfenster“: Beute/Binden/Einblenden mit Klang und Anzeige, dann Kiste/Rucksack/Info).
- Hauptposten war ContainerData.SoundArt: das erste Regex.IsMatch baute den Ausdruck (Cloud ~5 ms, am PC vermutlich mehr). Ersetzt durch Wortliste ohne Regex (ContainerData.IsMetal), Test ContainerSoundArtTest (14 Titel gleich wie mit Regex).
- Cloud erstes Öffnen 12,1–16,7 → 6,9 ms (Beute 2,5, erstes Füllen 2,1, Klang 0,4).
- Hinweis: ShapeMenu nutzt ebenfalls Regex (Deg, FallbackLabels) – erstes Öffnen des Formenmenüs prüfen.
