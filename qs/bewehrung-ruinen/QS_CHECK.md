# QS_CHECK Bewehrung an Ruinenformen (Ober-QS 9.12. P1, Altfehler auf main)

Branch claude/bewehrung-ruinen, Kopf e986895a (+ dieser QS_CHECK), Basis main 0a296260. Master v18 M2-27d / B41-4 (Bewehrung im Ausbruch).

## A Befund
Code-QS und Block-Designer fanden bei ru_w_b_1 und ru_w_d_7 Bewehrungsstäbe, die 2–24 mm aus der Form ragen (6–24 Eckpunkte). RebarTest prüfte nur jede 7. Form, deshalb fiel es nicht auf.

## Ursache und Änderung (Fracture.Rebar)
- Ursache: Vor dem Setzen eines Stabs wurden nur seine beiden Enden und die Mitte geprüft. Bei Ruinenformen mit Einschnitten läuft ein gerader Stab zwischen diesen Punkten durch eine Lücke. Bei den abgebogenen Enden wurde nur der Endpunkt geprüft.
- Neu ist SegInside(a, c). Es prüft entlang der Stabachse alle 5 mm die Achse (Abstand > 7 mm) und die vier Kanten des Querschnitts (Abstand > 1 mm), auf denen die Eckpunkte des Netzes liegen. Hauptstab und beide Biegeenden werden nur gesetzt, wenn der ganze Stab in der Form liegt.

## G Test
RebarTest prüft jetzt alle 50 Ruinenformen (ru_*, die Krater zulassen) in je 4 Drehungen, Stufe 3–4, 3 Saaten. Die Stichprobe bleibt zusätzlich, insgesamt 4848 Netze.
- vorher (main): FEHLER, 171 Eckpunkte außerhalb, betroffen ru_w_m_2, ru_w_b_1, ru_w_b_3, ru_w_d_7
- nachher: 0 Eckpunkte außerhalb, 62 552 Stabstücke (vorher 63 388, es fallen also nur wenige Stäbe weg)
- Bewehrung im Ausbruch (Würfel) unverändert bestanden: 48/48 mit Stäben, 0 frei in der Luft
- Rauchtest: alles ok, Motorfehler 0

## M Maßstab
Keine Maßänderung (Stab Ø 14 mm, Überdeckung 5 cm, Raster 20 cm).

## P Leistung
- Der Bau läuft im Hintergrund-Task (Structure.StartRebuild), es gibt keine Belegung je Bild.
- FractureBudgetTest Stahlbeton, Bauzeit je Netz, vorher → nachher: S2 59 → 59 ms, S3 65 → 73 ms, S4 68 → 65 ms. Das liegt im Rauschen der Cloud, die Dreiecke sind gleich (S3 max 6984 → 7000).
- Auf Wunsch des Leistungsprüfers S3 als Median aus 3 Läufen: vorher 64 ms (62/64/84), nachher 65 ms (60/65/70). Das sind +1,6 %, also unter 10 %. Eine Bounds-Vorprüfung ist deshalb nicht nötig.

## Master-Abgleich
M2-27d / B41-4: Stäbe nur im Ausbruch, im Beton verankert, nie außerhalb der Form. Keine Abweichung, keine Assets, keine .uid.
