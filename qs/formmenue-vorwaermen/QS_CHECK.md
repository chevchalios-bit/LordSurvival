# QS_CHECK Formenmenü vorwärmen (Leistungsprüfer 9.12.: Regex im Spielpfad)

Branch claude/formmenue-vorwaermen, Kopf 5f7784ed (+ dieser QS_CHECK), Basis Kistenfenster-Pool ca22e888. Master v18 10e/13d, Prüfregel R.

## A Auftrag
Der Leistungsprüfer bat 9.12., jeden Regex im Spielpfad zu ersetzen oder vorzuwärmen. Nach dem Kistenfenster (ContainerData.IsMetal ohne Regex) bleibt nur ShapeMenu: der Deg-Ausdruck in BuildLabels und der Aufbau aller Formbeschriftungen.

## Änderung
- `ShapeMenu.WarmLabels()` baut die Beschriftungen im Ladeablauf (PrebuildWindows) statt beim ersten Öffnen des Formenmenüs. Die Methode gibt die Dauer in ms zurück.
- Neu ist `LabelsReady`.
- Die Rauchtest-Infozeile nennt die Dauer.
- Test ShapeMenuWarmTest: erster Aufruf 44,7 ms (Cloud), danach 0,0 ms, uneindeutige Beschriftungen 0.

## G Spielablauf
Rauchtest alles ok, Motorfehler 0. Kistenfenster erstes Öffnen 6,57 ms, wieder 0,77 ms; Rucksack 0,38/0,25 ms.

## M Maßstab
Keine Maßänderung.

## P Leistung
- Erstes Öffnen des Formenmenüs: vorher +44,7 ms Beschriftungsaufbau im Bild (Cloud, über 13,99 ms, also R-P1), nachher 0 ms.
- Der Aufbau liegt jetzt im Ladebildschirm. Das Laden wird dadurch einmalig um etwa 45 ms länger (Cloud, 44,7 ms laut ShapeMenuWarmTest), bei einer Weltgenerierung von rund 5 s also unter 1 %. Im Rauchtest steht in der Infozeile 0,0 ms, weil das Formenmenü dort schon vorher aufgebaut war. 0 B je Bild im Takt, unverändert.
- PC-Bestätigung im 3-Uhr-Release-Nachtlauf.

## Master-Abgleich
10e/13d, Prüfregel R (keine Nachladeruckler). Keine Abweichung, keine Assets, keine .uid.
