# QS_CHECK – Fahrer-Arme (Ego-Arme mit Haut) + echte Lenkung, alle 4 Fahrzeuge (15.12.)

## Auftrag
- Lord 15.12. 13:46/13:49: „Die Hände sollten schon richtig an Lenkrad sitzen und sich realistisch mit bewegen“ – „Das gilt für alle Fahrzeuge“
- Lord 15.12. 14:19 (PC-Bilder Quad/Motorrad): Hände greifen nicht, Arme kantige Blöcke ohne Finger, Unterarme riesig.
- Lord 15.12. 14:20: „auch lenkt keins der fahrzeuge wirkjlich“

## Master-Abgleich
- Kap. 11: „Fahrrad, motorisierte Bodenfahrzeuge und Flugverkehr mit Einsteigen, Sitzen, Steuerung, Kamera, … abbilden.“ → Sitzen/Steuerung: Fäuste am Griff, Lenker/Lenkrad dreht sichtbar, Kurvenradius nach Tempo.
- Kap. 11a: „Jedes Fahrzeug erhält eigene Masse, Schwerpunktlage, Radstand, … Lenkeinschlag“ → Einschlag je Fahrzeug, bei Tempo durch Haftung/Schräglage bzw. Kippgrenze begrenzt.

## Quellenprüfung (Dauerregel Lord 15.12. 18:16)
- Zuerst übersehen, dann auf Lords Hinweis 19:15 nachgeholt: 7 Days hat für jedes Fahrzeug die Handlage am Lenker (vehicles.xml IKHand*Position/Rotation am Lenker-Transform). Übernommen für Fahrrad (vehicleBicycle), Motorrad (vehicleMotorcycle) und Quad (vehicleMinibike, flacher Lenker) → VehicleDef.Hand7L/R, ROT in docs/LIZENZEN.md. Arme = Ego-Arme aus 7 Days (ego_7d_1zu1_v21, schon im Spiel). Auto: 7-Days-4x4-Werte vorhanden, Lenkrad-Hände bleiben vorerst bei der freien Griffsuche (PC-Bild gut).

## A – Funktion
- RiderArms neu: dieselben Ego-Arme wie zu Fuß (ego_7d_1zu1_v21.glb: Haut, Ärmel, Finger). Fäuste aus FP_Bat_Hold Bild 0 (beide Hände geschlossen), Faustrahmen Waffe7R/L auf den Griff.
- Zwei-Knochen-IK je Arm: 14 Rollwinkel um den Griff × Stielrichtung beidseitig × 5 Ellbogen-Schwenks (±40°), Unterarm-Pronation bis ±85°, gewählt wird das geradeste Handgelenk; Schulter schiebt bis 10 cm vor, wenn der Arm sonst nicht reicht (Faust-Rest wird praktisch verboten).
- Schultergelenke auf Körperbreite ±17 cm (Sichtmodell-Paket hat ±8 cm), Zweirad/Quad 18 cm unter, 12 cm vor dem Auge (nach vorn gebeugt); Auto aufrecht.
- Lenker: Oberkörper dreht 50 % des Einschlags mit (verbessert inneres Handgelenk 67° → 52°).
- Lenkung: Zweirad-Einschlag = min(LenkMax, atan(a_quer·Radstand/v²)) mit a_quer = g·tan(Schräglage) – statt fester Kürzung; Geländewagen-Lenkrad 15:1 (Volleinschlag ≈ 1,5 Umdrehungen, Hände drehen bis 90° mit, dann Schiebe-Ziehe); Quad-Lenker 1:1.
- Prüfgrenze verschärft: beide Fäuste < 1,5 cm (vorher nur rechte < 3 cm).

## G – Messwerte (Cloud, headless, Proben)
| Fahrzeug | Fäuste Stand | Handgelenk Stand re/li | Volleinschlag Fäuste | Handgelenk Volleinschlag | Kurve (Taste voll) |
|---|---|---|---|---|---|
| Fahrrad | 0,0 / 0,0 cm | 12° / 6° | 0,0 / 0,0 cm | 19° / 9° | Radius 13,6 m bei 29 km/h (vorher ~35 m) |
| Motorrad | 0,0 / 0,0 cm | 7° / 26° | 0,0 / 0,0 cm | 13° / 52° | Radius 16,3 m bei 41 km/h, Schräglage 42° |
| Quad | 0,0 / 0,0 cm | 3° / 18° | 0,0 / 0,0 cm | 17° / 48° | Radius 37,5 m bei 41 km/h (Kipp-Lenkhilfe) |
| Geländewagen | 0,0 / 0,0 cm | 12° / 7° | 0,0 / 0,0 cm (Lenkrad −326°) | 23° / 16° | Radius 49 m bei 51 km/h |
Alle 4 Proben „alles bestanden“.

## M – Maßstab
Armlänge 0,55 m, Schulter–Griff 0,51–0,53 m (Zweirad/Quad), 0,40–0,48 m (Auto).

## P – Leistung
Je Bild 2 × 280 IK-Versuche (reine Vektorrechnung, keine Belegung), 6 Knochen gesetzt. Prüfzeile/Info wird nur auf Abruf formatiert. PC-Messung steht aus.

## V – Vorher/Nachher
Vorher: Lords PC-Bilder 14:19 (Quad/Motorrad, Blockarme, Hände schweben). Nachher: PC-Lauf beim Leistungsprüfer angefordert (Ego-Bilder 05_kurve_links_ego, 07_lenker_eingeschlagen_ego).

## Stand 9ae2e3c (abends)
Handlage aus 7 Days, Lenkerrohr dreht mit (Modellfehler behoben), Ärmel, Oberkörper dreht mit (+0,6 × Einschlag), Prüfung mit tools/fahrerbild (Cloud-Bilder). Handgelenke geradeaus 7–21°, Volleinschlag ≤ 62°, Fäuste 0,0 cm.

## Ehrliche Note
**7/10** bis die Ego-Bilder vom PC geprüft sind – Messwerte gut, aber Optik (Daumenlage, Ärmel am Rand, Ellbogen) nur im Bild beurteilbar. Inneres Handgelenk bei Volleinschlag im Stand am Motorrad 52° (sichtbar geknickt) – Rest-Risiko.


## Spielnachweis (Prüfliste W, Lord 15.12. 19:24)
Weg: alle vier Proben im echten Spiel über `FahrzeugVerdrahtung` (Pflichtzeile „Arme: rechte Hand … ok“ = beide Fäuste < 1,5 cm, Handgelenk < 45°/65°). Gegenprobe: Ego-Bilder aus dem PC-Release-Lauf (Nachtlauf b84fda3), selbst angesehen; Messwert allein zählt nicht (Lord 14:19).
