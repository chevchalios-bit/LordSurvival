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

## Nachprüfung 17.12. abends (Lord 17:31 „Dann Check das mal alles noch“)
| Befund | Ursache (Beleg) | Korrektur |
|---|---|---|
| Motorrad-Füße in der Luft | Fab-Modell hat keine Fahrer-Rasten (Geometrie-Scan: nichts seitlich unter y 0,48 m); 7 Days hat keine Rasten-Zahlen (vehicles.xml, Prefab VMotorcycleP: nur Griff-IK) | eigene Fußrasten (fussrasten_bau.py, VehicleDef.Anbau), Sohle 5 cm über Raste (Raste stach bei 2 cm durch den Stiefel) |
| Motorrad linker Arm „hochgezogen“ | Blickwinkel: hinteres Bild steht 0,6 m rechts versetzt | neues Bild gerade von hinten: Arme symmetrisch |
| Fahrrad rechter Fuß unten 5 cm weg | Bein zu kurz bei Pedal unten; Pedal stach durch den Schuh (Ballen 2 cm über Pedalmitte) | Fußspitze darf nach unten drehen, Ballen 4 cm über Pedal, Becken 6 cm über Sattel (VehicleDef.Becken); Messung über ganze Umdrehung max 2,4 cm |
| Körper und Arme in Kurven 9–13 cm auseinander (neue Probe-Zeile „Körper in Fahrt/Kurve“) | Körper neigt mit dem Modell, Kamera/Arme blieben senkrecht (bei 28° Schräglage Auge 0,8 m neben dem Kopf) | Auge und Arm-Rahmen folgen der gezeichneten Modelllage (Vehicle.ModellBasisBild); jetzt max 1,8/1,9 cm |
| Markenschrift „HALBURY“ + Wappen am Fahrradrahmen | Fab-Textur | fahrrad_schrift_weg.py, Fahrrad neu gebaut |
| Abweichung 7 Days | Lenkwinkel Fahrrad 32° statt 28°, Lenktempo 140/120 statt 130; Absteigen ohne „oben“ | übernommen (ROT nur Zahlen) |
Nicht gebaut, nur gemeldet (fehlt gegenüber 7-Days-Fahrrad): Klingel/Hupe, Springen (hopForce), Federungs-Rumpelklang, Licht-Mod, nutzbarer Stauraum (Wert vorhanden, kein Fenster). Schräglage bleibt Fahrphysik (7 Days tiltAngleMax 20 ist nur Optik).
Proben Cloud: Fahrrad, Motorrad, Quad, Geländewagen „alles bestanden“. Volle Suite 337/337 grün (17.12. abends, frischer Import). Bild: /mnt/project-files/fahrzeuge/bilder/nachpruefung_0431_cloud.jpg Ehrliche Note weiter 7 bis zum PC-Ego-Bild (Schräglage mit geneigtem Kopf noch nie im Fensterbild gesehen).

## Zubehör wie 7-Days-Fahrrad (Lord 17.12. 18:18–18:19 „Ja unbedingt“, „Eine Klingel“, „Und Licht“, „Stauraum nach undeadlegacy, wegen Gewicht“)
Master v19 Kap. 11 (Z. 783): „Fahrrad, motorisierte Bodenfahrzeuge … mit Einsteigen, Sitzen, Steuerung, Kamera, Geräusch, Verbrauch, Zustand, Stauraum …“; Z. 1003: „Fahrrad: leise, ohne Treibstoff, wenig Stauraum. Motorrad: … wenig Stauraum“.

| Funktion | Taste | Umsetzung | Quelle der Zahlen |
|---|---|---|---|
| Klingel (Fahrrad) / Hupe (Motorrad) | X (neue Aktion „hupe“, im Menü belegbar) | eigener Klang (8 Varianten), Lärm an die Zombie-Simulation, 0,25 s Sperre | Reichweite Lärm 15 m / 50 m **geschätzt** (sounds.xml nicht gelesen) |
| Licht | F (beim Fahren Fahrzeuglicht, sonst Handlampe) | Scheinwerferkegel (Schatten an), Rücklicht rot, eigene Lampenmodelle; Motorrad-Licht lenkt mit | 7 Days Prefab-Licht: Reichweite 35 m, Kegel 52°, ROT nur Zahlen |
| Springen | Leertaste in Fahrt (ab 1,5 m/s), im Stand weiter Handbremse | Sprungtempo = hopForce, Pause ≥ 0,35 s | 7 Days hopForce Fahrrad „4, .05“ → 83 cm, Motorrad „1, .8“ → 6 cm, ROT |
| Federung | – | Klapperklang bei Landung und Geländestufe | eigener Klang |
| Gepäck | Tab beim Fahren | Behälterfenster, Plätze = Stauraum (Fahrrad 10, Motorrad 6); Gewicht: Antrieb × (Masse+80)/(Masse+80+Last), über der Traglast Höchsttempo bis −50 %, Sprint-Ausdauer +50 % bei voller Last; Aufheben nur leer; wird gespeichert | Undead-Legacy-Prinzip „Masse statt Plätze“; Traglast 25 kg / 40 kg **geschätzt**, UL-Zahlen folgen, wenn Lord den Mods-Ordner am PC freigibt |

Quellenprüfung: 7 Days vehicles.xml (hopForce, Hupe/Licht/Stauraum vorhanden) + Prefab-Licht aus vehicles.bundle (nur Zahlen, ROT in LIZENZEN). Undead-Legacy-Konfig nicht gelesen (Zugriff von Lord abgelehnt, „erst später“) → geschätzt, markiert. Klänge eigene Synthese (tools/sound/fahrzeuge_zubehoer_synth.py), Lampenmodelle eigen (tools/fahrzeuge/lampen_bau.py).

### PC-Lauf 80026dc (Leistungsprüfer 17.12. 18:26–18:40) – selbst streng geprüft: DURCHGEFALLEN (Note 4)
- Fahrrad/Motorrad Ich-Sicht beim Aufsteigen und Anfahren: kein Lenker, keine Hände, kein Körper im Bild. Ursache (Messung im Spiel): Griffe lagen 47–82° unter der Blickmitte, Bildrand bei 40°; die Cloud-Fahrerbilder hatten flaches Gelände, im Spiel nickt das Rad am Hang 8° nach vorn.
- Außenbilder: Figur ohne Kopf und mit Armstümpfen (Probe blendete die Fahrer-Arme aus, Kopf war für die Ich-Sicht eingeklappt).
- Motorrad 07: Fahrt gegen Baum (Zustand 95 %).
Korrektur: VehicleDef.BlickAufsteigen je Fahrzeug (Fahrrad 40°, Motorrad 30°, Quad 26°, Geländewagen 28°) relativ zur Nicklage des Rads; Fahrrad-Auge 10 cm zurück (AugeVor 0,10), Blickgrenze Fahrrad 50° (Halsansatz bleibt außer Sicht, Fahrerbild −45° sauber). Neue Pflicht-Zeile „Lenker beim Aufsteigen im Bild“ (beide Griffe im 16:9-Bild) in allen 4 Proben. Außenbilder zeigen jetzt Kopf und Arme. Gepäckmessung auf ebener Strecke, leer gegen beladen.

### Spielnachweis
Cloud-Proben (echtes Spiel, headless): Fahrrad, Motorrad, Quad, Geländewagen „alles bestanden“, u. a. Klingel 15 m / Hupe 50 m an die Zombies, Licht 35 m/52°, Sprung 83 cm / 6 cm mit Federklang, Gepäck Fahrrad 38 kg → 11 statt 20 km/h, Motorrad 60 kg → 16 statt 31 km/h, Griffe beim Aufsteigen im Bild. Test FahrzeugZubehoer + FahrzeugVerdrahtung grün.
Suite: 332/338 im vollen Lauf; die 6 roten einzeln nachgeprüft und grün (4× Verdrahtung: während des Laufs umgebaut; Fernkulisse Bauzeit 412 ms unter Parallel-Last; Blutmond-Pulk Zeittest).
Bild: /mnt/project-files/fahrzeuge/bilder/zubehoer_0431_cloud.jpg (Cloud, ohne Welt). PC-Ego-Bild mit Licht/Gepäck steht aus.

### Ehrliche Note: 7/10
Offen: PC-Fensterbild mit neuem Blick fehlt; Licht nachts nie im Fensterbild gesehen; UL-Traglast und Lärmradien geschätzt; Hupe/Klingel synthetisch (kein Fremdklang).

## Abend 17.12. (19:00–21:50): Geländewagen-Körper, Hände 10/10-Runde, Quad/Lada-Zubehör – für Beta 0.43.1 (Lord: bis 18.12. 12:00)

Aufträge Lord: „Dann mache das“ (Lada innen, Hände am Lenkrad, 19:50), „Noch keine 10“ (20:23), „Fahrrad falscher Handwinkel“, „Motor Hand etwas zurück“,
„Die Hand im selben Winkel wie die Griffe“ (20:48), „Geht's noch auf 9 und am Motorrad auch“ (21:01), „Beim lada … nicht durch das Mittelteil“, „etwas nach oben“ (21:14),
„Licht am Quad und Auto? Hupe?“, „Und auch Traglast“ (21:16), „Beim Quad … zu weit außen“ (21:26).

### Master-Abgleich
Kap. 11: „fahrbar, animiert, Spielerfigur drauf“; Kap. 11h: Quad „mehr Stauraum (Gepäckträger)“, Geländewagen „mittlerer Stauraum“ → Traglast 100/400 kg (geschätzt).

### Quellenprüfung
7 Days vehicles.xml: Hand7L/R (schon da), Licht 35 m/52° (ROT, Zahlen); 7 Days hat für 4×4 kein hopForce → Vierräder springen nicht.
Undead Legacy: Ordner nicht freigegeben (Lord „erst später“) → Traglasten geschätzt, markiert. Lampenlagen, Griffrichtung am eigenen glb gemessen (trimesh, Hauptachse der Griffpunkte).

### Ursachen und Korrekturen (belegt mit Fahrerbild-Nahbildern)
- Rechte Fahrradhand verdreht: Ruhebild der Ego-Arme (Schläger) rechts ~68° anders verdreht, Unterarm-Drehgrenze 85° zu eng → 130° (8e72481).
- Faust quer zum Griff: Fahrrad-Griffe 35° nach hinten gebogen, Marker-X quer → VehicleDef.GriffRichtung + GriffAchsAnteil 1 (eca4924); Griff ragte zwischen den Fingern durch → Faust 1 cm vor, ganz außen (0a95152).
- Rechtes Fahrrad-Handgelenk 28° → 21°: Ellbogenschwenk ±60° (b75af7b); Motorrad Faust ¾ auf Griffachse (ganz → Volleinschlag 66° > 65°).
- Quad: Bremshebel durch die Finger → Faust 2 cm höher/1 cm zurück; „zu weit außen“ → 3,5 cm innen (79ec645, 64df646).
- Lada: Finger im Lenkrad-Mittelteil → Hände 15° höher am Kranz (VehicleDef.LenkradHandHoeher).
- Quad/Lada: zwei Scheinwerfer/Rücklichter, Hupe (Lada eigene Zweiklanghupe) mit Lärm, Gepäck: Fahrgestell-Masse = Leer + Fahrer + Ladung, Überladung senkt Höchsttempo (79ec645).
- BB1-Lauf: FahrzeugVerdrahtung rot – Probe übersprang Zubehör bei Vierrädern, Pflichtzeilen verlangt (Sattel seit 9ab1077) → Probe prüft jetzt alle (b11defe).

### Spielnachweis
Cloud-Proben (echtes Spiel, headless) alle 4 bestanden, u. a. Quad „Gepäck … mit 150 kg 21 statt 41 km/h, Tempofaktor 0,50 ok“, Lada „Hupe 1× auto_hupe, Lärm 70 m ok“, Hände je Bild ≤0,02 cm.
Fahrzeug-Testgruppe 51/51 grün. PC-Lauf 0431c (Leistungsprüfer) bestellt – Ego-Bilder werden selbst streng geprüft, Note erst danach.
Tafeln: fahrzeuge/bilder/haende_0431_v5_cloud.jpg, haende_fahrrad_0431_v4_cloud.jpg, haende_quad_lada_0431_v2_cloud.jpg, haende_quad_0431_v3_cloud.jpg.

### Offen
Licht bei Nacht noch nie im Bild gesehen; Fahrrad-Kurven-Ego zeigte im PC-Lauf 0431b den eigenen Kopf-Ausschnitt; Motorrad-Bremsprobe nur aus 3 km/h; Render-Ruckler 59–205 ms im Fensterlauf.

### Ehrliche Note (Cloud): 8,5/10 – endgültig erst mit PC-Bildern.
