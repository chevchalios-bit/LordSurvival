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

## Nachbesserung Code-QS/Ober-QS (11:06Z)
- P1 Spielweg-Test: Player.RadiationEffect ist die Rechnung des Spielwegs (Schaden, Schub, Tod, Schutzzeit), EdgeRadiationTest prüft sie. Neuer Rauchtestschritt SmokeEdge mit der echten Figur 70 m vor dem Ostrand: in 2 s Schaden 8,2, Schub 2,02 m zur Mitte, 1 Meldung. Danach steht eine Wand 0,9 m zur Mitte hin, die Figur bleibt 0,47 m davor („Wand hält True“). Schlägt ein Punkt fehl, schreibt die Zeile FEHLER und der Rauchtest wird rot.
- P1 Schub durch Wände: Der Schub läuft jetzt über MoveAndCollide mit Kollision statt über das direkte Setzen von GlobalPosition.
- P1 Schub im Tod: RadiationEffect gibt bei Tod (auch im selben Schritt) keinen Schub. Der Totpfad ruft RadiationStep ohnehin nicht auf.
- P2 alle Weltversionen: steht im Änderungsprotokoll (game/data/aenderungen.md, Nächste Version).

## G Test und Spielablauf
- EdgeRadiationTest: Stufe bei 100 m 0,10, bei 60 m 0,60, bei 40 m 1,00. An der Grenze stirbt man nach 5,0 s, bei 100 m nach 49 s, innen nie.
- Rauchtest: alles ok, Motorfehler 0.

## M Maßstab
Die Zone ist 128 m breit, wie vom Welt-Thread vorgeschlagen. Der Schub von 3 m/s liegt unter der Gehgeschwindigkeit, man kann also hineinlaufen und spürt den Gegendruck.

## P Leistung
- Je Bild ein Max/Abs/Clamp, ohne Strahlung kein weiterer Aufruf. 0 B Belegung.
- Die Meldung kommt nur alle 6 s, ein String-Literal ohne Formatierung.

## V Bauweise wie Vorbild (7 Days)
- 7 Days: Am Weltrand liegt eine Strahlungszone, die Schaden macht. Wer weitergeht, stirbt. Dahinter gibt es eine harte Grenze und sichtbare Ferne. Einen Schub gibt es dort nicht.
- Bei uns:
  - Die Strahlungszone mit ansteigendem Schaden ist gleich aufgebaut.
  - Die harte Grenze bleibt KeepInWorld.
  - Die Fernkulisse kommt vom Welt-Thread (ls-gen-3.2).
- Abweichung: Der Schub zur Mitte bis 3 m/s kommt zusätzlich hinzu, nach Lords Plan (plan_weltrand, „Klingt gut“, 10:15Z, Nachtrag S9).
- Umsetzung: technisch als Spielerwirkung je Bild wie im Vorbild (Strahlungsbiom/Buff). Es gibt keine Wand und keinen Kollisionskörper.

## Master-Abgleich
- Die Weltgrenze war bisher nur ein Festsetzen (KeepInWorld). Die Strahlungszone kommt nach Lords Entscheidung 9.12. 10:15 neu hinzu und steht als Nachtrag S9 im Master.
- Offen nach dem Grundgerüst: Strahlungsanzeige im HUD, Geigerzähler-Klang.
