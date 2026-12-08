# QS_CHECK Kistenfenster ohne Neuaufbau (Leistungsprüfer P1, 8.12.)

Branch claude/fenster-pool, Master 10e (Prüfregel R: kein Bild > 13,99 ms), 13d.

## A Auftrag
P1 vom Leistungsprüfer (Nachtlauf 8.12. 17:10): Kiste öffnen kostet 20–63 ms, weil das Kistenfenster bei jedem Öffnen mit rund 200 Knoten neu gebaut wird.

## G Code und Ablauf
- UiWindow: HideKeep/Reopen/OnReopen/AttachHidden. Ein verstecktes Fenster nimmt keine Eingaben und spielt beim Schließen keinen Klang.
- ContainerWindow: Rebind(ContainerData) bindet eine andere Kiste, ApplyButtons, Fill bei Reopen.
- InfoPanel: Abschnitte werden gepuffert (Kopf, Aktionen, Werte, Text, Fuß). Nur Stepper und Kosten bleiben dynamisch.
- MainUi: _boxWin wird wiederverwendet. PrebuildWindows() baut es vor dem ersten Spielbild versteckt auf.
- Test: Rauchtest-Zeile „Kistenfenster“ misst das erste Öffnen und zweimal Wiederöffnen (Zeit und Knotenzuwachs). Die Zeile sagt FEHLER bei ≥ 200 neuen Knoten je Öffnen (Knoten sind in der Cloud stabil, ms nur Richtwert; die ms-Grenze prüft der Leistungsprüfer am PC im Release-Nachtlauf).
- Rauchtest auf f6526819 + Branch: „Motorfehler: 0“, „alles ok“, exit 0.

## M Maßstab
Nicht betroffen (keine Welt- oder Modellgrößen).

## P Leistung (Cloud, Rauchtest)
| | vorher | nachher |
|---|---|---|
| erstes Öffnen | ~40 ms, +200 Knoten | 16,5 ms, +55 Knoten |
| Wiederöffnen | ~40 ms, +200 Knoten | 5,0–5,6 ms, +16/−3 Knoten |
| Belegung je Bild im Spiel | unverändert | unverändert |
Offen (P2, nicht in diesem Stand): Rucksack-/Herstellfenster baut noch neu auf (35,8 ms, +269 Knoten). Gleiches Muster folgt als eigener Stand.

## Master-Abgleich
10e Prüfregel R und 13d Leistung: erfüllt für das Kistenfenster. Keine Abweichung vom Master.
