# QS_CHECK 0.43.1 – Fahrrad/Motorrad: Erde, Arme, Waffe, Hände, Zittern, Körper (17.12.)

Auftrag Lord 17.12. 15:20–15:23 (Beta 0.43, Screenshots): „das fahrrad steckt in der erde, ich hab beim fahren mehr arme als ein mensch hat,
ich sollte dann nicht mehr das rohr halten können und die hände sind nicht fest am lenkrad und ich sehe keinen körper mit beinen“,
„hände … nicht wirklich am griff und sie zittern“, „das selbe fürs motorrad“, „von 7 days daten ableiten“.

## Master-Abgleich
Kap. 11 (Fahrzeuge): „fahrbar, animiert, Spielerfigur drauf“ (Lord 15.12. 08:44 „müssen animiert und voll funktionsfähig sein“). Kap. 11h Geräusch unverändert.

## Quellenprüfung (Dauerregel Lord 15.12. 18:16)
7 Days vehicles.xml gelesen: vehicleBicycle IKFootL/R (Fuß am Pedal), IKHandL/R (schon in 0.43 genutzt), seat0 pose; Motorrad: Sitz/Pose nur als Animationsnummer (keine Zahlen) → Rasten am eigenen Modell gemessen. Spielerfigur v2.1 (vorhanden, CC0) statt Neubau.

## Ursachen (belegt) und Korrektur
| Befund | Ursache (Beleg) | Korrektur |
|---|---|---|
| Steckt in der Erde | Kollisionsquader-Unterkante 0,30 m lag auf dem Gelände; Probe-Messung Radnabe−Radius: −13 bis −30 cm | Trennstrahl je Rad + Modell folgt Geländehöhe unter beiden Rädern (Strahl je Rad); jetzt −1,0…+0,0 cm |
| Mehr Arme / Rohr in der Hand | main 0.43 setzte nur `Rig.Visible=false`, WeaponRig setzt Visible jedes Bild neu | Stand claude/fahrrad (Rig.Versteckt) zusammengeführt; Probe „Waffe beim Fahren weggesteckt: ok“ |
| Zittern / nicht am Griff | Main._Process läuft vor Player._Process: Arme mit Kamera des Vorbilds gerechnet, danach Kamera verschoben. Messung ohne Korrektur: Mittel 5,0 cm, max 9,5 cm | Kamera vor dem Greifen setzen; Handlage mit Bildinterpolation. Jetzt max 0,01–0,02 cm über ~2 750 Bilder |
| Kein Körper | gab es nicht | RiderBody: Figur v2.1 auf dem Sattel, Oberkörper neigt bis Schulter–Griff = Reichweite (Fahrrad 0,58 m → 43°, Motorrad 0,47 m → 12°), Beine Zwei-Knochen-IK auf Pedale/Rasten, Unterarme eingeklappt (sichtbare Arme = Fahrer-Arme, setzen an den Schultern der Figur an), Kopf in Ich-Sicht eingeklappt, dreht beim Lenken mit |
| Blick beim Aufsteigen zur Seite (PC-Bild 16.12.) | Blick blieb, wie er war | Blick auf Fahrtrichtung, −12° |

## Spielnachweis (Prüfliste W)
Weg: FahrzeugVerdrahtung startet die vier Proben im echten Spiel; Pflichtzeilen neu: Waffe weggesteckt, Blick beim Aufsteigen, Hände am Griff (jedes Bild), Bodenkontakt abgestellt/Fahrt, Körper (Zweirad). Cloud: alle 4 Proben „alles bestanden“.
Gegenprobe: PC-Release-Lauf mit Fenster (Ego-Bilder) nach dem BB1-Lauf ab 00:30 – erst damit gilt die Optik als nachgewiesen.

## Bilder
Cloud-Vorschau ohne Welt: /mnt/project-files/fahrzeuge/bilder/fahrerkoerper_0431_cloud.jpg

## Ehrliche Note: 7/10
Offen: Motorrad von hinten wirkt der linke Arm angehoben (hohe, breite Griffe); Fahrrad bei vollem Einschlag Handgelenk bis 35°; rechter Fuß unten 5 cm vom Pedal (Bein gestreckt); Figur ohne Tret-Animation am Hüftgelenk außer IK; Ich-Sicht nach unten auf 75° begrenzt (Halsansatz). Echtes Spielbild vom PC fehlt noch.

## Suite 17.12. abends
Volle Suite 334/337; rot: 2 Asset-Tests (PNG-Chunks cICP/eXIf/oFFs in der neuen Spielerfigur, mit tools/fahrzeuge/glb_jpeg_strip.py entfernt) und Waffen 7DtD-Ego Rig-Zeit 5,2 ms (Cloud-Rauschen). Nachlauf der Waffen-Gruppe (61 Tests, enthält alle drei): 61/61 grün.
