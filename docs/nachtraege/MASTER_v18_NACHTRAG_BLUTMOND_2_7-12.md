# Nachtrag Master v18 – 10g Blutmond, Änderung 2 (Lord 7.12.: nur Hordenzombies, reguläre ruhen, mehr als 100 erlaubt)

Ersetzt bzw. ergänzt die genannten Unterabschnitte von 10g (Nachtrag vom 7.12., ddd28e3f). Grundlage: docs/BLUTMOND.md (PR #31, Gegner-KI) mit Vorbild-Recherche. Ober-QS, 7.12.2026.

**Änderungsliste (Zeile 10g ergänzen):** … In der Blutmondnacht kommen nur Hordenzombies, reguläre Zombies ruhen. Mehr als 100 gleichzeitige Hordenzombies sind erlaubt, die Obergrenze legt die Messung fest (Lord 7.12.2026).

**10g „Stärke und Wellen“ (ersetzt):** Eine Stufenleiter wie im Vorbild bestimmt die Nacht. Es gilt die höchste Sprosse, die nicht über der Gruppenstufe liegt. Jede Sprosse hat Wellen mit Hordengruppe, Gesamtzahl, gleichzeitig je Spieler, Dauer und Pause. Startwerte: unter Stufe 10 zwei Wellen, unter 40 drei, ab 40 vier. Die Wellengröße steigt von 1,5× auf 3× der Gleichzeitig-Zahl. Gleichzeitig je Spieler sind es 8 bei Stufe 1 plus 0,95 je Stufe. Ab Stufe 60 läuft die letzte Welle bis zum Morgen. Pausen dauern 30 bzw. 20 s, eine Welle höchstens 2 Spielstunden, die letzte bis zu 6. Es gilt das Kleinere aus Wellen-Gleichzeitig × Spieler und der Welt-Obergrenze. Die Welt-Obergrenze hat den Startwert 150. Endgültig legt sie die Messung L8 fest, nach oben offen, solange 144 FPS gehalten werden. Gruppenstufe: 1 + Tag + Kills/40 + Aufträge/2, beim Beginn festgelegt. Im Koop gewichtet nach Rang (1 / 0,5 / 0,25 …) und mit der Spielerzahl gespeichert. Alle Werte stehen in data/blutmond.json.

**10g „Zusammensetzung“ (ergänzt):** Neue Gegner der Nacht stammen nur aus eigenen Hordengruppen (Startgruppen: Schlurfer, Läufer, Wilde, Verseuchte, jeweils mit eigenem Tempo, eigener Zähigkeit und eigenem Sprinteranteil). Sobald es Modelle gibt, bekommt jede Gruppe eigene Hordenmodelle. Sondergegner, Hunde und Geier kommen als weitere Gruppen hinzu (BOARD BM-03).

**10g neuer Unterabschnitt „Ruhemodus“ (Abweichung vom Vorbild auf Lords Wunsch):** Mit Nachtbeginn ruhen alle regulären Zombies: Ortszombies, Schläfer, Mitglieder von Wanderhorden und Bunkerbewohner, auch solche, die in der Nacht entstehen. Ruhende werden nicht berechnet und bewegen sich nicht. Wer zu Beginn schon jagt und näher als 25 m ist, bleibt wach. Ein Treffer oder ein Spieler näher als 3 m weckt einen Ruhenden. In der Nacht entsteht nichts Reguläres: keine neue Ortsbevölkerung, keine Wiederbesiedlung, keine neue Wanderhorde. Eine fällige Wanderhorde kommt frühestens nach 4 Uhr. Um 4 Uhr übernehmen die Ruhenden wieder ihren alten Zustand, und die übrigen Hordenzombies werden zu normalen Zombies.

**10g „Spawnregeln“ (Zahl ersetzt):** Die Obergrenze ist nicht mehr „64, einstellbar bis mindestens 128“, sondern der Startwert 150, festgelegt durch L8. Natürliche Zombies zählen nicht mit, weil sie ruhen.

**10g „Leistungsziel“ (ergänzt):** L8 misst zusätzlich mit N = 120, 250, 400 und 600 Hordenzombies. Die Leiter wird bis zur höchsten gemessenen Zahl angehoben, die 144 FPS hält. Die KI allein trägt mit Ruhemodus etwa 400 (Cloud-Messung PR #31), die Grenze setzt die GPU.

**Probe (ergänzt):** In einer Stadt mit vielen Ortszombies: Mit Nachtbeginn steht die Ortsbevölkerung still, und es entstehen keine neuen regulären Gegner. Ein Treffer oder Nähe unter 3 m weckt. Um 4 Uhr laufen alle weiter, ohne Sprung und ohne doppelte Figuren. Laden während der Nacht erhält ruhende und wache Zustände.

## Änderung 3 (Lord 8.12., Ober-QS 08:30): vereinfachte Horden-KI
Hordenzombies kennen die Position des Spielers ohne Wahrnehmung (Geräusch, Sicht entfallen). Ab 12 m Abstand planen sie nur jeden zweiten Takt neu und laufen dazwischen zum gemerkten Ziel. Nah am Spieler, in Häusern und auf Treppen gilt immer die volle KI. Pflicht: Das Verhalten bleibt sichtbar gleich (Ankunft, Angriffe, kein Eindringen in Hindernisse > 15 cm, Test BloodSimpleBehaviour), und der Leistungsgewinn wird belegt (PR #34: −27 % KI-Zeit, 0 B je Takt).
