# Lauf 00:30: Kiosk-Schiebefenster und Attika/Eckpfeiler (Stand 17.12. ca. 16:55, Block-Bauer 1, Master v19 Kap. 04d/13d)

Vorbereitung, keine Note, nichts davon ist in Godot gelaufen. Stand der GLB: Kiosk `de0003b63` (16.12. 19:12),
Attika/Eckpfeiler `3d7268e66` (16.12. 21:05). Das war der Stand der Originalbilder.
**Seit 17.12. abends neu erzeugt** (gleiche Dateinamen, IDs und Maße): Kiosk (Zahlteller, Verwitterung) und Attika (Kantblech,
Stoß, Läufer). Der 00:30-Lauf zeigt also neue GLB; vor dem Lauf `--import` (steht im Aufruf). Die Spalte "Stand" unten
beschreibt die alten Originalbilder, nicht die neuen Dateien.

## 1. Originalbilder und Unterlagen
- Spielbilder: `docs/qs/bilder_lauf_1612/bb1/kiosk.jpg`, `docs/qs/bilder_lauf_1612/bb1/attika_pfeiler.jpg`
- Blender (alt neben neu): `docs/qs/bilder_remaster_bb1/pruefstelle_attika_pfeiler.jpg`, `tafel_attika.jpg`, `nah_attika.jpg`, `nah_pfeiler_blende.jpg`
- Merkmallisten: `QS_CHECK_REMASTER_BB1.md`, `QS_CHECK_REMASTER_BB1_nacharbeit.md`; Bewertung `QS_LAUF_1612.md` (beide 2-).
- Kiosk hat keine eigene Merkmalliste; die Punkte unten stammen aus dem Kopf von `tools/blockbau/p40_kiosk_fenster.py`.

## 2. Abgleich
"erfüllt" heißt: im GLB bzw. im Spielbild vom 16./17.12. zu sehen. "offen" heißt: nicht oder nur schwach erreicht.

### Kiosk-Schiebefenster 2x1
| Punkt | Stand |
|---|---|
| Alu-Rahmen dunkel, zwei Flügel, Griffleiste | erfüllt (Spielbild) |
| Sprechgitter im festen Flügel | erfüllt, aus 6 m nur klein lesbar |
| Edelstahl-Zahlteller mit Mulde | offen: im Originalbild nicht als Theke lesbar (bei Lage mitte endet er 26 cm hinter der Fassade). Nahbild im Lauf prüfen |
| Laufschienen, Dichtungen | erst im Spiel prüfbar (Nahbild) |
| Öffnen/Schließen (Clips open/close) | erst im Spiel prüfbar; Zusatzaufträge `*_offen`, Bedienung mit E zusätzlich von Hand |
| 3 Lagen | GLB vorhanden; im Bild nur `mitte`, `vorn`/`hinten` offen |
| heil gegen verwittert | offen: Unterschied im Spielbild schwach (Scheibe etwas trüber) |
| beschädigt: Sprünge | erfüllt (Spielbild, beide Scheiben) |
| zerstört | offen: Scherben und ein schiefer Flügel, sonst wie heil (QS: "nur Glas weg") |
| Kein sichtbares Kollisionsnetz (`-col`) | erfüllt im Bild: `DekoModelle.KollisionsnetzeAusblenden` blendet es aus |
| Kollision, Theke, FPS | erst im Spiel prüfbar |

### Attika (6 Formen x 4 Zustände)
| Punkt | Stand |
|---|---|
| Silhouette: Aufkantung, Abdeckblech mit Tropfkante, Gehrung, Ende, Ecke | erfüllt; Blech wirkt im Spielbild dick und weich (Polster) - offen |
| Putz-, Blech-, Zinkfarbe wie alt | erfüllt (gemessen, QS_CHECK) |
| Schmutzläufer, Algen, Zinkpatina, Stehfalz, Haftbügel | erfüllt: Läufer und Algen im Spielbild; Haftbügel und Falzfuge erst nah prüfbar |
| beschädigt: Blech eingedrückt, Putzausbruch | erfüllt (Spielbild) |
| zerstört: dünnes Blech geknickt, Schutt in der Grundfläche | teils: Bruch klar lesbar; ob das Blech dünn wirkt, erst nah prüfbar |
| Endstücke (geschlossene Kappe statt offenem Profil), Stoßfalz | offen als Abweichung zum Original |
| Reihe aus gerade + Ecke + Ende ohne Lücke | erst im Spiel prüfbar (die Originalbilder zeigen nur Einzelblöcke) |
| innenecke, gerade_b, ende_rechts | nicht in den Originalbildern, offen |

### Eckpfeiler Ziegel
| Punkt | Stand |
|---|---|
| Silhouette: Bruchsteinsockel, 10 Schichten, Gesimsplatte mit 4 Muttern | erfüllt (Spielbild) |
| Sockel eckig, eigenes Fugenbild, Moos nur in Fugen | erfüllt; dunkler und gleichmäßiger als das Original - offen |
| Klinkerfarbe wie alt | erfüllt (gemessen); Ruß wirkt im Spielbild fleckig - offen |
| zerstört: Ausbruch im Verband, innerhalb 0,38 m | erfüllt; Gesimsrest liegt flach und glatt auf dem Stumpf - offen |
| Stahlband hinten | erst im Spiel prüfbar (von vorn nicht zu sehen) |
| Kollision, Anschluss an Wand, FPS | erst im Spiel prüfbar |

Für alle: 7-Days-Vergleich und Fotovergleich offen.

## 3. Kameras
Die Bühne vom 16.12. ist nicht mehr vorhanden. FOV 38, Azimut (15 Kiosk, 35 Reihen) und Aufbau kommen aus der alten
Auftragsliste bzw. aus den Originalbildern zurückgerechnet: Kiosk passt auf etwa 1 px, die Reihen auf etwa 10 px
(Breite 1600). Alle Werte stehen fertig in `lauf_0030/jobs_0030.json`.

| Auftrag | Kamera (name:pos:ziel, FOV) |
|---|---|
| Attika gerade, 4 Zustände | `k:3.083,1.645,4.403:0,0.301,-0`, FOV 38 |
| Attika Außenecke | `k:2.33,1.383,3.392:-0.152,0.301,-0.152`, FOV 38 |
| Attika Ende links | `k:2.534,1.34,3.404:0.15,0.301,-0`, FOV 38 |
| Eckpfeiler | `k:2.612,1.687,3.732:-0.001,0.548,0`, FOV 38 |
| Kiosk, 4 Zustände (bb1_034..037) | `k:2.097,2.271,5.96:0.5,1.5,0.001`, FOV 38 |
| Zusatz Kiosk nah | `k:1.018,1.6,1.933:0.5,1.45,0.001`, FOV 60 |

Zeit 10.5, Wetter klar (Vorgaben von spiel_vorschau), Auflösung 1600x900, `--nur-eigene --gras_frei 4`.
Zusatzaufträge (nicht in den Originalen): `bb1_034_teller`, `bb1_035_teller` (Zahlteller, FOV 45), `*_offen` (Clip open bei 1,0 s), `*_nah` (2 m, FOV 60).

## 4. Aufruf
Voraussetzung: kein Blender offen (`tasklist`), mindestens 20 GB frei, Lauf-Branch mit den BB1-Vormerkungen.
`--inhalt` setzt alles in den Ursprung, deshalb die Bühnenklasse. Sie bleibt lokal und kommt nicht nach main.

```powershell
$W = "I:\LordSurvival\_bloecke_katalog"
$G = "I:\LordSurvival\tools\godot\Godot_v4.7.2-stable_mono_win64\Godot_v4.7.2-stable_mono_win64_console.exe"
Copy-Item "$W\docs\qs\lauf_0030\Lauf0030Buehne.cs.txt" "$W\game\src\Tools\Lauf0030Buehne.cs"
Set-Location "$W\game"
dotnet build
& $G --headless --path . --import
$env:LS_JOBS = "$W\docs\qs\lauf_0030\jobs_0030.json"
$env:LS_ZIEL = "$env:TEMP\ls_lauf0030"; New-Item -ItemType Directory -Force $env:LS_ZIEL | Out-Null
$env:LS_MESS = ""
& $G --rendering-driver vulkan --path . res://assets/materials/spiel_vorschau.tscn -- --klasse LordSurvival.Tools.Lauf0030Buehne --name lauf0030 --aus $env:LS_ZIEL --nur-eigene --gras_frei 4
```

Ein einzelnes Bild ohne Bühne (nur ein Block im Ursprung, Beispiel Eckpfeiler heil; Kamera auf den Ursprung bezogen):

```powershell
& $G --rendering-driver vulkan --path . res://assets/materials/spiel_vorschau.tscn -- --inhalt res://assets/neue_bloecke/bb1/pfeiler_blende/ls_block_eckpfeiler_ziegel_1x1.glb --kamera nah:1.3,1.7,1.9:0,0.55,0 --fov 38 --nur-eigene --gras_frei 4 --aus $env:TEMP\ls_lauf0030
```

Danach je Zeile der Tabellen ansehen und neben die Originalbilder legen. Die Bühne ist nicht kompiliert worden;
scheitert der Build, zuerst dort nachsehen. Die Note vergibt die Prüfstelle.

