# QS_CHECK Weltrand-Strahlung (Lord 9.12. 10:15: Weltrand wie 7 Days)

Branch claude/weltrand-strahlung, Kopf 471a2c21 (+ dieser QS_CHECK), Basis main fd2d8543. Master v18 01 (Welt) / 02 (Überleben), Liste V (Bauweise wie Vorbild).

## A Auftrag
Lord hat entschieden: Strahlungszone am Rand, die Schaden macht und zurückdrängt, dahinter eine Fernkulisse. Die Kulisse und den flachen Auslauf liefert der Welt-Thread mit ls-gen-3.2 (PR #74). Die Spielwirkung kommt hierher.

## Änderung (Player.cs)
- RadLevel(d): 0 ab 128 m Abstand zum Weltrand, quadratisch ansteigend bis 1 an der harten Grenze. Die harte Grenze liegt 40 m vor dem Rand, KeepInWorld bleibt unverändert.
- RadiationStep(dt) läuft im normalen Bewegungsschritt vor KeepInWorld:
  - Schaden RadDpsMax 20/s × Stufe über Survival.Damage. Die Schutzzeit nach dem Wiedereinstieg gilt weiter.
  - Schub zur Weltmitte bis 3 m/s × √Stufe.
  - Alle 6 s erscheint die Meldung „Strahlung! Hier endet das Land, kehr um.“
- Neue Eigenschaft Player.Radiation (0..1) für eine spätere Anzeige oder einen Klang (UI/Sound, nach dem Grundgerüst).

## G Test und Spielablauf
- EdgeRadiationTest: Stufe bei 100 m 0,10, bei 60 m 0,60, bei 40 m 1,00. An der Grenze stirbt man nach 5,0 s, bei 100 m nach 49 s, innen nie.
- Rauchtest: alles ok, Motorfehler 0.

## M Maßstab
Die Zone ist 128 m breit, wie vom Welt-Thread vorgeschlagen. Der Schub von 3 m/s liegt unter der Gehgeschwindigkeit, man kann also hineinlaufen und spürt den Gegendruck.

## P Leistung
- Je Bild ein Max/Abs/Clamp, ohne Strahlung kein weiterer Aufruf. 0 B Belegung.
- Die Meldung kommt nur alle 6 s, ein String-Literal ohne Formatierung.

## Master-Abgleich
- Die Weltgrenze war bisher nur ein Festsetzen (KeepInWorld). Die Strahlungszone kommt nach Lords Entscheidung 9.12. 10:15 neu hinzu und gehört als Nachtrag in den Master (Ober-QS).
- Offen nach dem Grundgerüst: Strahlungsanzeige im HUD, Geigerzähler-Klang.
