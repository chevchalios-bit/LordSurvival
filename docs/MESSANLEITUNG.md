# Messanleitung (Kapitel 10d)

Referenz: i5-13600KF, RTX 4080, 32 GB, 2560 × 1440, Grafik „Hoch“. Spiel möglichst **ohne Editor** starten. Vor jeder Messung F3 öffnen und warten, bis „Warteschlange 0“ steht. Dann F4 (60 s).

| Nr | Szene | Wie |
|---|---|---|
| 1 | Pflichttest 600 Zombies | Menü → Pflichttest. Der erste Messlauf startet automatisch nach 5 s. Danach ein zweites Mal F4 im Stand mit Blick auf die Innenstadt. |
| 2 | Sprint durch die Innenstadt mit Horde | während Messlauf durch die Straßen sprinten (Streaming- und Upload-Spitzen) |
| 3 | Hügel über Waldtal, Mittag, klar | in die Ferne blicken (Gelände- und Baum-Draw-Calls) |
| 4 | Nacht in der Stadt mit Lampe | F7 bis Nacht, F Lampe an |
| 5 | A/B Hoch gegen Mittel | Szene 3 mit beiden Stufen. Kaum Unterschied → CPU/Draw Calls; großer Unterschied → GPU |
| 6 | Regen mit Nebel | warten oder Wetter abwarten; Volumetrik prüfen |

Für jede Szene bitte notieren: Ergebnis aus der Meldung (p99, 1-%-Low, Max, „erreicht/unterschritten“), F3-Werte für Draw Calls, Logik ms, Physik ms. Datei `%APPDATA%\Godot\app_userdata\LordSurvival\logs\messlaeufe.txt` enthält alles gesammelt.
