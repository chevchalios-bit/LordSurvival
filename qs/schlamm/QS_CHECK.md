# QS_CHECK – Schlamm, Spurrillen, Festfahren + Hände am Lenker/Lenkrad (15.12.)

## Auftrag
- Lord 15.12. 10:49 (PFLICHT): „Es sollte ja auch später so sein, das sich das Terrain ändern beim durchfahren, ala snowrunner, das man sich auch vllt mit einem Fahrzeug festfahren kann“
- Lord 15.12. 13:46/13:49: „Die Hände sollten schon richtig an Lenkrad sitzen und sich realistisch mit bewegen“ – „Das gilt für alle Fahrzeuge“

## Master-Abgleich
- Kap. 11b: „Gewöhnliche Waldwege bleiben bei Regen mit angepasster Geschwindigkeit befahrbar. Festfahren soll vor allem in erkennbar tiefen Senken mit ungeeigneten Reifen oder hoher Last drohen.“ → normales Gas dosiert unter der Haftgrenze (fährt langsam durch), Vollgas (Umschalt) dreht durch und gräbt; Unterboden setzt ab 85 % der Bodenfreiheit auf.
- Kap. 11 (Sitzen, Steuerung, Kamera): Hände per IK auf den Griffmarkern, Oberkörper am Sitz.

## Quellenprüfung (Dauerregel Lord 15.12. 18:16)
- 7 Days hat keine verformbaren Spuren/kein Festfahren (Gelände nur Blöcke) → keine Vorlage. Geprüft wurden außerdem Godot-Addons (Terrain3D, siehe jolt-terrain3d-effekseer) und Decal-Weg (Godot aktualisiert geänderte Decal-Texturen nicht, Forum-Beleg) → eigene SpurKarte + globale Shader-Textur. Vorbild der Wirkung: SnowRunner (Lord 10:49).
- Nachtrag Code-QS 15.12.: Kachel-Vorrat (48 × 64 KB vorab, weiteste wird wiederverwendet), Test „4 km ohne Speicherbelegung“ = 0 B.

## A – Funktion
- SpurKarte: 12,5-cm-Zellen, 32-m-Kacheln nur wo gefahren wird, Tiefe in mm (Byte), nur vertiefen. Einsinken nach Radlast/Reifenbreite/Weichheit (Gelände-Masken Straße/Erde)/Nässe (Wetter), Schlupf gräbt.
- Wirkung je Rad: Rad sinkt um die Tiefe, Rollwiderstand t·(0,8+0,8·n), Haftung max(0,35; 1−t·(1+1,5·n)), Schlamm-Zähigkeit 0,04·v·Last.
- SpurBild: Abziehbild je Kachel (nasse Erde, Normalen aus Gefälle), höchstens 2 Kacheln je Bild neu.
- Hände: Auto – Hände drehen bis 90° mit dem Lenkrad, darüber gleitet der Kranz (Schiebe-Ziehe-Lenken); Hand rollt um Griff/Kranz zum geradesten Handgelenk (9 Rollwinkel); Schultern hängen am Sitz (nicht an der Kamera, sonst rutschen die Hände bei Fahrt); im Auto nickt/rollt der Oberkörper mit dem Aufbau, Augenhöhe entlang der Fahrzeug-Hochachse. Geländewagen: Sitz 18 cm nach vorn, Oberkörper aufrecht.

## G – Messwerte (Cloud, headless, Proben)
| Probe | Hände Stand | Hände Volleinschlag | Schlamm (trocken → Schlamm, max. weich+nass) | Eingraben (Vollgas) |
|---|---|---|---|---|
| Geländewagen | 0,0 cm, Handgelenk ≤ 21° | 0,0 cm (Lenkrad 87°), ≤ 15° | 52 → 41 km/h, Spur 13,5 cm | 14,7 → 39,2 cm |
| Quad | 0,0 cm, 9° | 0,0 cm, innen 62° | 43 → 15 km/h, Spur 2,9 cm | 2,2 → 4,3 cm |
| Motorrad | 0,0 cm, 16° | 0,0 cm, innen 59° | – (Zweirad: Untergrund noch nicht) | – |
| Fahrrad | 0,0 cm, 4° | 0,0 cm, innen 29° | – | – |
Grenze inneres Handgelenk am Lenker bei Volleinschlag 65° (natürliche Streckung bis ~70°), am Lenkrad 45°.

## M – Maßstab
Schulter–Griff Auto 0,47–0,50 m bei 0,59 m Armlänge (Ellbogen leicht gebeugt).

## P – Leistung
Spurkarte: 64 KB je 32-m-Kachel, nur befahrene Kacheln; je Rad und Takt 1 Lesezugriff + höchstens ~9 Zellen schreiben, keine Belegung im Takt (Kachel nur beim ersten Befahren). Hände: 18 Zwei-Knochen-Lösungen je Bild nur beim Fahren. PC-Messung steht aus (Leistungsprüfer).

## V – Offen / ehrlich
- Bildprüfung im Release-Spiel auf Lords PC fehlt noch (Cloud-Fensterlauf zu langsam). Note: 8/10 bis PC-Bilder vorliegen.
- Spurkarte wird noch nicht gespeichert; Zweiräder sinken noch nicht ein.


## Spielnachweis (Prüfliste W, Lord 15.12. 19:24)
Weg: Physik im Spiel über `FahrzeugVerdrahtung` (Quad- und Geländewagenprobe im echten Spiel, Pflichtzeilen „Schlamm:“ und „Eingraben:“); Sichtbarkeit: SpurBild füllt die globale Shader-Textur `spur_tex`, Geländeshader zeichnet die Rillen (QuadTest prüft Fenster = Karte). Gegenprobe: Bild 05b_schlamm_ego aus dem PC-Release-Lauf (Nachtlauf b84fda3) – erst damit ist die Spur im Terrain-Shader nachgewiesen.
