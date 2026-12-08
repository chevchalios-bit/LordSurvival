# Blutmond: Hordenzombies und Ruhemodus (Vorschlag Master-Kapitel 10g)

Grundlage ist die Vorgabe von Lord vom 7.12.: Wie in 7 Days to Die kommen zur Blutmond-Horde nur dafür vorgesehene Hordenzombies, keine regulären. Die regulären ruhen in dieser Nacht. Mehr als 100 Hordenzombies sind erlaubt, wenn sie ins Budget passen.

## So regelt es das Vorbild

Die Angaben stammen aus Wikis und Moddingseiten von 7 Days to Die. Wo dort nichts steht, ist das vermerkt.

- **Eigene Gruppen.** Der Spawner `BloodMoonHorde` in gamestages.xml ist eine Leiter aus Stufen (`gamestage stage="N"`). Es gilt die höchste Stufe, die nicht über der Gruppenstufe liegt. Jede Stufe hat Wellen (`spawn`) mit `group`, `num`, `maxAlive`, `duration` und `interval`:
  - `group` sind eigene Hordengruppen (feralHordeStageGS…), nicht die Biom-Spawngruppen.
  - `num` ist die Gesamtzahl der Welle. 999 bedeutet „bis zum Morgen“.
  - `maxAlive` gilt gleichzeitig je Spieler.
  - `duration` gibt die Dauer in Spielstunden an.
  - `interval` ist die Pause in Sekunden.
  - Frühe Wellen greifen auf die Gruppen tieferer Stufen zurück.
- **Wellenende.** Eine Welle endet, wenn alles erzeugt und erledigt ist oder wenn ihre Dauer abläuft. Danach folgt die Pause. Ist die letzte Welle erledigt, kommt nichts mehr. Um 4 Uhr verhalten sich die übrigen Hordenzombies wieder normal.
- **Grenzen.** Es gilt der kleinste von drei Werten:
  - Welt-Obergrenze `MaxSpawnedZombies` (64)
  - je Spieler `BloodMoonEnemyCount` (8)
  - Wellen-`maxAlive` × Spieler
- **Gruppenstufe.** Sie wird beim Beginn festgelegt. Spielerstufe = (Level + überlebte Tage) × 1,2. Für eine Gruppe werden die Spieler absteigend sortiert und gewichtet: der höchste mit 1, der zweite mit 0,5, der dritte mit 0,25 und so weiter.
- **Ort.** Hordenzombies erscheinen etwa 30–50 m um den Spieler, gemessen von seiner Position, nicht auf vom Spieler gesetzten Blöcken. Sie kennen immer seine Position.
- **Reguläre Zombies.** Im Vorbild laufen sie weiter. Sie zählen gegen die Welt-Obergrenze und verschwinden nach und nach. Ob Wanderhorden in Blutmondnächten ausgesetzt werden, ist in den Quellen widersprüchlich. Schläfer in POIs sind dort nicht beschrieben.
- **Unsere Abweichung (Lord):** Reguläre Zombies ruhen, statt nur mitgezählt zu werden. Das spart Rechenzeit und hält die Nacht frei von Ortszombies.

## Regeln in LordSurvival

1. **Nur Hordenzombies.** Neue Gegner in der Nacht stammen aus den Hordengruppen `horde_schlurfer`, `horde_laeufer`, `horde_wild` und `horde_verseucht`. Jede Gruppe hat einen eigenen Tempo-, Zähigkeits- und Sprinteranteil. Sobald es Modelle gibt, bekommt jede Gruppe ihre eigenen Hordenmodelle (Asset-Thread).
2. **Abschalten (Lord 8.12.).** Mit Nachtbeginn werden alle regulären Zombies abgeschaltet: Ortszombies, Schläfer, Mitglieder von Wanderhorden und Bunkerbewohner, auch die, die erst während der Nacht entstehen.
   - Abgeschaltete werden weder simuliert noch gezeichnet und werfen keine Schatten.
   - Sie sind nicht treffbar, hören keine Geräusche und stehen niemandem im Weg.
   - Das gilt ohne Ausnahme, auch für Zombies, die bei Nachtbeginn jagen (Master 10g Nachtrag I).
   - Ihr Zustand bleibt im Speicher und im Spielstand erhalten (ZombieRec.Rs). Um 4 Uhr kommen alle unverändert zurück.
3. **In der Nacht entsteht nichts Reguläres.** Es gibt keine neue Ortsbevölkerung, keine Wiederbesiedlung und keine neue Wanderhorde. Eine fällige Wanderhorde kommt frühestens nach 4 Uhr.
4. **Stufenleiter** mit 17 Sprossen (Stufe 1–200), anpassbar in `blutmond.json` (Felder `Groups` und `Stages`). Gleichzeitige Gegner je Spieler: 8 bei Stufe 1, dann +0,95 je Stufe, höchstens 150.
   - Unter Stufe 10: 2 Wellen. Unter Stufe 40: 3 Wellen. Ab Stufe 40: 4 Wellen.
   - Die Wellengröße steigt von 1,5× auf 3× der Gleichzeitig-Zahl.
   - Ab Stufe 60 läuft die letzte Welle bis zum Morgen.
   - Die Pause nach einer Welle dauert 30 bzw. 20 s. Eine Welle dauert höchstens 2 Spielstunden, die letzte bis zu 6.
5. **Grenzen.** Gleichzeitig gilt das Kleinste aus:
   - Wellen-`MaxAlive` je Spieler × Spieler,
   - der Spieleinstellung **„Hordenzombies je Spieler“** (Optionen → Spiel, wie „Blood Moon Enemy Count“, Stufen 4/6/8/12/16/24/32/48/64/96/128/150, Standard 150 = keine zusätzliche Grenze, die Stufenleiter gilt wie im Master; Lord 8.12., Nachtrag L) × Spieler,
   - der Welt-Obergrenze `AliveMax` (Startwert 150). Den endgültigen Wert legt die Messung L8 fest.
6. **Gruppenstufe** wie bisher: 1 + Tag + Kills/40 + Aufträge/2. Im Koop gilt die Gewichtung wie im Vorbild (`PartyLevel`). Sie wird beim Beginn festgelegt und mit der Spielerzahl gespeichert.
7. **Ort, Ersatz und Ende** wie bisher:
   - Hordenzombies erscheinen 38–60 m um den Spieler, nicht in Hindernissen.
   - Wer weiter als 140 m abgehängt ist, wird ersetzt. Das zählt nicht gegen die Welle.
   - Um 4 Uhr werden die Hordenzombies zu normalen Zombies.

## Leistung (Cloud, ohne Grafik, Test „Blutmond 10g Leistung“)

Die Messung läuft in einer Stadt mit 1.500 Ortszombies im Umkreis von 60–900 m und N jagenden Hordenzombies 38–60 m um den Spieler.

| N Horde | vorher (Ortszombies laufen) Ø / p99 ms | mit Ruhemodus Ø / p99 ms |
|---|---|---|
| 100 | 0,50 / (Aufwärmspitze) | 0,28 / 0,41 |
| 150 | 0,71 / 0,98 | 0,41 / 0,65 |
| 200 | 0,88 / 1,14 | 0,47 / 0,72 |
| 300 | 1,01 / 1,29 | 0,68 / 1,01 |
| 400 | 1,26 / 1,85 | 0,83 / 1,26 |

- Das KI-Budget L8 (Ø 1,2 ms, p99 1,8 ms) trägt mit Ruhemodus etwa 400 gleichzeitige Hordenzombies.
- Die Obergrenze kommt zuerst aus der GPU (Leistungsprüfer, Planbudget Hordennacht).
- Vorschlag: `AliveMax` 150 als Startwert. Nach der PC-Messung (N = 120/250/400/600) wird die Leiter bis zur gemessenen Grenze angehoben.

Quellen:
- [7d2dmodding: gamestages.xml](https://7d2dmodding.wiki.gg/wiki/Gamestages.xml)
- [7daystodie.wiki.gg: Blood Moon Horde](https://7daystodie.wiki.gg/wiki/Blood_Moon_Horde)
- [7dtdcentral: Blood Moon Guide](https://7dtdcentral.com/guides/blood-moon-guide/)
- [wiki.7d2d.net: Balancing the Blood Moon](https://wiki.7d2d.net/guides/balancing-the-blood-moon.html)
- [Forum 7daystodie: Spawnradius Hordennacht](https://community.7daystodie.com/threads/whats-the-range-of-zombie-spawns-during-a-horde-night.23696/)
