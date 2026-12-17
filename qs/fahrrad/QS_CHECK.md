# Fahrrad (fahrbar, animiert) – QS_CHECK

Branch `claude/fahrrad` (Basis main eb7183a). Auftrag Lord 15.12. 08:44: Fahrrad wie in 7 Days (nicht Minibike), animiert und voll funktionsfähig.
Fahrzeug-Code so gebaut, dass das Motorrad (Enduro aus der Fab-Bibliothek) denselben Code nutzt.

## Was
- `game/src/Vehicles/`: `VehicleDef` (Werte je Klasse), `TwoWheelSim` (Zweirad-Fahrmodell), `Vehicle` (CharacterBody3D, bewegt Modellknoten nach Namen),
  `RiderArms` (Spielerarme per ArmRig an den Lenkergriffen), `Main.Fahrzeuge.cs` (E auf/ab, E halten = aufheben, aus Gürtel aufstellen, Speichern,
  Fundrad am Start), `Main.Fahrradprobe.cs` (`-- --fahrradprobe`).
- Gegenstände/Rezepte: Fahrrad (Werkbank: Rahmen, Lenker, 2 Räder, Kette, 2 Schrott, 30 s), Teile an der Schmiede. Beute absichtlich nicht geändert (Seeds bit-gleich).
- Modell: eigenes Stadtrad als Übergang (`tools/fahrzeuge/fahrrad_bau.py` → `game/assets/fahrzeuge/fahrrad/fahrrad.glb`, 22.500 Dreiecke, Godot-LODs,
  ab 120 m ausgeblendet, Abnutzung als Eckfarbe). Fab-Rad „Vintage Roadster Bicycle“ folgt nach Lords Epic-Anmeldung (gleiche Knotennamen).
- Dynamischer Schmutz/Nässe (Lord 15.12. 10:00): Werte im Fahrzeug, aufbauend nach Untergrund/Tempo, Regen wäscht ab, gespeichert. Anzeige im Shader
  ist noch offen (Abstimmung mit TA-Nässe Endgrafik Stufe 6).

## Master v19 je Funktion
| Funktion | Kapitel | Zitat |
|---|---|---|
| Fahrrad mit Einsteigen, Sitzen, Steuerung, Kamera, Geräusch, Zustand, Speichern | 11 | „Fahrrad, motorisierte Bodenfahrzeuge und Flugverkehr mit Einsteigen, Sitzen, Steuerung, Kamera, Geräusch, Verbrauch, Zustand, Stauraum, Markern und Besitz abbilden. Begleiter und tragbare Fahrzeuge separat persistieren.“ |
| Fahrwerte je Fahrzeug (Masse, Radstand, Lenkeinschlag, Bremsen) | 11a | „Jedes Fahrzeug erhält eigene Masse, Schwerpunktlage, Radstand, Antrieb, Lenkeinschlag und Bremsleistung.“ |
| Probe Beschleunigung/Wendekreis/Bremsweg, fester Zeitschritt | 11a Probe | „Beschleunigung, Wendekreis, Bremsweg, Steigung und Slalom … protokollieren … Physik mit festem Zeitschritt bei unterschiedlichen Bildraten prüfen.“ |
| Klasse Fahrrad: leise, ohne Treibstoff | 11h | „Fahrrad: leise, ohne Treibstoff, wenig Stauraum.“ |
| Pflichtteile Rahmen, Kette, Reifen, Bremsen, Lenker | 11i | „Beim Fahrrad entfallen die Motorteile. Dort zählen Rahmen, Kette, Reifen, Bremsen und Lenker.“ |
| Fundfahrzeug am Start | 11h | „Fahrzeuge stehen in der Welt als Wrack, als unvollständiger Fund oder selten fahrbereit.“ |
| Abweichung | Vorspann/13f | „Fahrzeuge erst danach“ – Lord hat das Fahrrad am 15.12. ausdrücklich jetzt beauftragt (Lord > Master); Ober-QS bitte im Master nachtragen. |

## Prüfungen (Cloud)
- Neue Tests grün: FahrradFahrmodell (Anfahren 90 % nach 4,3 s, Reise 21 km/h, Sprint 30 km/h nur mit Ausdauer, Bremsweg 2,8 m, Freilauf, Rad rollt ohne Schlupf,
  Kurve Radius 8 m bei Reisetempo mit 24° Neigung, Blicklenkung, Hang 10 % → 16 km/h, rückwärts 1,2 m/s, **0 B je Takt**), FahrradTeileUndRezept, FahrradSpeichernUndModell.
- Fahrradprobe im echten Spiel (headless, Welt LORD-16): alles bestanden – Aufstellen, Aufsteigen, Anfahren, Sprint (Ausdauer 100→32), Kurve 27° Neigung,
  Blicklenkung 1° Rest, Bremsen 28 km/h in 1,4 s / 5,6 m, Rückwärts, Freilauf, Hände 0,0 cm am Griff (Handgelenk 2°), Absteigen, Speichern/Laden, Aufheben.
- Volle Suite: siehe Nachtrag unten.

## A / G / M / P / V
- A (Abnahme): Lords Abnahme fehlt; „erledigt“ erst mit Bild/Video aus dem Release-Spiel auf Lords PC (Fahrradprobe mit Fenster schreibt Bilder nach tests/results/fahrrad/).
- G (Grafik): eigenes Übergangsmodell; Vorher/Nachher entfällt (neu). 7-Days-Vergleich: Vorbild Fahrrad (Tempo 6/8,5, 10 Plätze, ohne Benzin, E auf/ab, E halten aufheben).
- M (Maßstab): 28-Zoll-Rad (Ø 0,70 m), Radstand 1,10 m, Sattel 0,99 m, Lenker 1,02 m, Spieler 1,80 m, Augen auf dem Rad 1,64 m.
- P (Leistung): Fahrmodell 0 B je Takt; 1 CharacterBody3D, 1 Quader, 7 Knoten je Takt; Arme nur beim Fahren (1 Skelett). Messung im Release-PC-Lauf offen (beim Leistungsprüfer anzumelden).
- V (Vorbild): Rangfolge Lord > UL > 7 Days. UL-Rezept des Fahrrads nicht gefunden → 7-Days-Aufbau (Räder, Rahmen, Lenker, Kleinteile) übernommen, eigene Zahlen.

## Offen
- Fab-Fahrrad nach Lords Anmeldung, in die gleichen Knoten zerlegen.
- Stauraum 10 Plätze (Kap. 11h „wenig Stauraum“) noch nicht angebunden.
- Ganzer Fahrerkörper/Beine in Außenansicht: es gibt noch keinen sichtbaren Spielerkörper (A3); in der Ich-Sicht sieht man Arme am Lenker.
- Schmutz-/Nässe-Anzeige im Shader (TA, gleicher Wetterwert wie Endgrafik Stufe 6). Untergrund/Regen in Main noch nicht verbunden (Standard 0,5/0).
- Zombie-Zusammenstoß mit dem Rad, Beute für Fahrradteile (braucht neue Generator-/Beuteversion).
- Motorrad: Enduro (fab_gratis, SK_RSG_Bike.fbx) hat getrennte Räder/Lenker/Schwinge → nächster Schritt auf demselben Code.

## Nachtrag 15.12. – volle Suite
- Volle Suite headless (Cloud, frischer Stand 5b53692): **268/268 bestanden, 0 Fehler**, EXIT 0 (inkl. 3 neue Fahrrad-Tests, Hash-Tests alter Seeds unverändert).
- Hände nach Griff-Korrektur: 0,0 cm Abstand, Handgelenk 2° (Fahrprobe).
- Offen für Endfreigabe: Spielbilder/Video aus Release auf Lords PC (`-- --fahrradprobe` mit Fenster), PC-Lauf beim Leistungsprüfer angemeldet.

## Nachtrag 15.12. 11:10 – Fab-Modell „Vintage Roadster Bicycle“
- Lord bei Epic angemeldet; Rad (gratis, Fab Standard License, EmberAssets) in Lords Bibliothek, Quelle auf PC `_quellen\texturen\fab_gratis\Vintage_Roadster_Bicycle\`.
- Umbau `tools/fahrzeuge/fahrrad_fab_bau.py` → `game/assets/fahrzeuge/fahrrad/fahrrad.glb` (91.156 Dreiecke, 2K, 4,4 MB; Formschlüssel nicht exportiert).
  Teile waren schon getrennt (Lenkung, Räder, Kurbel, Pedale, Ständer); Lenkkopf 23,5°, Radstand 1,135 m, Rad Ø 0,71 m; Ständer in Ruhelage ausgeklappt
  (Klappwinkel −63,8° als `VehicleDef.StaenderKlapp`). Eigenes Modell bleibt als Skript (`fahrrad_bau.py`) zum Zurückfallen.
- Schrift: Rahmenaufkleber „Halbury“ = vom Autor erfundene Marke (laut Beschreibung), keine echte Marke → belassen. Rad ist neuwertig/sauber:
  Abnutzung kommt mit dem Schmutz-Shader (TA), bis dahin P2.
- Fahrradprobe mit neuem Modell: alles bestanden (Hände 0,0 cm, Handgelenk 3°, Aufheben beschädigt abgelehnt, repariert aufgehoben). Log `qs/fahrrad/fahrradprobe_cloud.md`.
- Dreiecke 4× eigenes Modell: Godot-LODs + Ausblenden ab 120 m; Release-Messung im PC-Lauf.

## Nachtrag 15.12. 11:55 – Code-QS-Sperre (b7d6a34) behoben
- P1 Hinweiszeile: `VehiclePrompt` baut den Text nur neu, wenn sich eine angezeigte ganze Zahl ändert (km/h, Zustand %, Tank 0,1 L, Halten %); sonst gleiche Zeichenkette → 0 B je Bild.
- P1 Verdrahtungstest: neuer Suite-Test `FahrzeugVerdrahtung` startet die Motorradprobe als eigenen headless-Lauf (62 s) über den echten Pfad:
  Gürtel → `Player.Use` → `OnPlace`, E über Eingabeereignis → `BeginSearch` → `VehicleBegin`, Halten über `VehicleFrame` im `_Process`,
  `Player.Riding` → `RideStep` (Sitz 0,0 cm vom Sattelpunkt), Arme, Absteigen per E, Speichern/Laden, Aufheben durch E-Halten.
  Gegenprobe: `if (VehicleBegin()) return;` auskommentiert → Test ROT („FEHLER Aufsteigen über E“), wiederhergestellt → grün.
- Fund dabei (P1, behoben): mit Blick nach unten lagen die Hände 20 cm neben den Griffen (Arme hingen an der Kamera-Neigung).
  Jetzt folgen Schultern dem Fahrzeug, der Kopf schaut frei: Hände 0,0 cm auch bei Blick 57° seitlich / 34° unten (neue Probenzeile).
- P2 NaN: Tempo-Abgleich mit `GetRealVelocity` nur bei endlichen Werten.
- P2 GetSlideCollision je Bild: Messung im PC-Release-Lauf (angemeldet).


## Ehrliche Bewertung (Lord-Regel 15.12. 12:09: Mindestmaß 9–10 von 10)

**8/10** – Fahrmodell, Teile-Animation (Räder, Kurbel, Pedale, Lenker, Ständer), Hände 0,0 cm am Griff, Rezepte und Speichern stehen. Fehlt für 9: Bildprüfung im Release-Spiel auf Lords PC (Nachtlauf 16.12.), dynamischer Schmutz nur als Werte (Shader mit TA offen), Untergrund wirkt bei Zweirädern noch nicht auf die Haftung.
Abgabe gilt deshalb als Zwischenstand, nicht als 9–10-Abgabe.


## Spielnachweis (Prüfliste W, Lord 15.12. 19:24)
Weg: Test `FahrzeugVerdrahtung` (seit Stand Spielnachweis) startet das echte Spiel mit `-- --fahrradprobe` und verlangt Gürtel-Aufstellen, Blick, Aufsteigen per E über die Eingabe, Sitz, Kurve, Bremsen, Arme am Griff, Absteigen, Speichern/Laden, Aufheben. Gegenprobe: dieselbe Probe am PC im Release-Build mit Fenster (Ego-Bilder 02/05/07, Leistungsprüfer, Nachtlauf b84fda3). Hände gelten erst mit diesem PC-Bild als nachgewiesen.
