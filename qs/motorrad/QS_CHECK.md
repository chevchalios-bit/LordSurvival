# Motorrad (Enduro, fahrbar) – QS_CHECK

Branch `claude/fahrrad` (gleicher Fahrzeug-Code wie das Fahrrad). Auftrag Lord 15.12. 10:47 „Mach doch schonmal am Motorrad weiter“.

## Was
- Modell: Fab-Gratis „Post Apocalyptic Motorcycle – Rigged Off Road Enduro Bike“ (Lords Fab-Bibliothek, PC `_quellen\texturen\fab_gratis\…`),
  umgebaut mit `tools/fahrzeuge/motorrad_bau.py` → `game/assets/fahrzeuge/motorrad/motorrad.glb` (22.555 Dreiecke, 2K-Texturen Dirty-Satz, 4,6 MB):
  Rumpf in lose Teile getrennt, alles vor der Lenkachse (Gabel, Lenker, Scheinwerfer, Spiegel, Hebel) an den Knoten `Lenkung` gehängt
  (Lenkkopf 22°), Maßstab 0,81 auf reale Enduro-Maße (Radstand 1,48 m, Rad Ø 0,71 m), Knotennamen wie Fahrrad.
- Schrift/Logos geprüft (Basisfarb-Atlas vergrößert): Schädel-Graffito auf dem Tank und Reifenschriftzug „Retrostyle“ entfernt
  (`tools/fahrzeuge/logo_weg.py`, Niederfrequenz-Füllung + Hochpass-Detail). Tachos ohne Schrift. Normalkarte Unreal→OpenGL (Grün gedreht).
- `VehicleDef.Motorrad`: 120 kg, Tempo 9 / Vollgas 14 m/s (7 Days), Bremsen 8 m/s², Schräglage bis 42°, Lärm 25/40 m, Stauraum 6, Tank 12 L,
  3,5 L/100 km, Pflichtteile Rahmen, Motor, Batterie, Reifen, Bremsen, Lenker, Tank. Kraft kommt aus dem Tank (keine Ausdauer), ohne Benzin nur rollen/schieben.
- Benzin: Gegenstand „benzin“ (1 L); tankt automatisch beim Aufsteigen aus dem Gepäck; beim Aufheben volle Liter zurück ins Gepäck; Tankstand gespeichert.
- Gegenstände/Rezepte: Motorrad (Werkbank: Rahmen, Lenker, 2 Räder, Motor, Batterie, 5 Schrott, 60 min), Teile an Schmiede/Werkbank,
  Benzin an der Chemiestation (Übergang bis Ölschiefer). Beute unverändert (Seeds bit-gleich).
- Fahrzeugprobe allgemein: `-- --motorradprobe` (→ `tests/results/motorrad/`).

## Master v19 je Funktion
| Funktion | Kapitel | Zitat |
|---|---|---|
| Motorrad: schnell, wendig, wenig Stauraum, Balance | 11h | „Motorrad: schnell und wendig, wenig Stauraum, verlangt Balance.“ |
| Unterschied zu Fahrrad bei Anfahrt/Kurve/Bremsen | 11a | „Fahrrad, Motorrad, Pkw und schwere Transporter müssen sich bereits bei Anfahrt, Kurvenfahrt und Bremsen spürbar unterscheiden.“ |
| Schräglage | 11a | „Zweiräder benötigen Schräglage und Balance.“ |
| Pflichtteile, Tank mit Treibstoff | 11i | „Motor, Batterie, Getriebe, Zündung mit Schlüssel oder Kurzschluss, Reifen, Bremsen, Lenkung, Tank mit Treibstoff und Kühler.“ |
| Verbrauch, Geräusch, Speichern | 11 | „… Steuerung, Kamera, Geräusch, Verbrauch, Zustand, Stauraum …“ |
| Passform je Teil | 11h | „Ein Teil passt nur in Fahrzeuge seiner Passform.“ |
| Abweichung | Vorspann/13f | Fahrzeuge vor Welt/Gebäuden – Lord hat es am 15.12. ausdrücklich beauftragt (Lord > Master). |

## Bewusst noch offen (nächste Schritte)
- Zündung mit Schlüssel/Kurzschluss, Kleinteile, Öl/Kühlmittel (11i) – mit dem Fahrzeugmenü.
- Getriebe/Kühler als Teile (Enduro luftgekühlt, Getriebe im Motorblock: zusammengefasst).
- Motorklang (Sound-Designer), Scheinwerfer, Federung sichtbar (Schwinge ist eigener Knoten), Untergrund-Haftung (Physik-Plan).
- Clean-Texturen für dynamischen Schmutz (Clean ↔ Dirty überblenden) mit TA.

## Prüfungen (Cloud, headless)
- Tests: MotorradFahrwerte (0→20 km/h 1,5 s gegen Fahrrad 4,6 s, Reise 32, Vollgas 50 km/h, Bremsweg aus 30 km/h 4,4 m gegen 5,4 m, Schräglage 20°),
  MotorradBenzinUndTeile (3,50 L/100 km, Tanken nur bis voll, ohne Batterie gesperrt, Rezept, Speichern), MotorradModell (Knoten, Radstand 1,479, Radius 0,354, Lenkkopf 22°).
- Motorradprobe (Welt LORD-16): alles bestanden – Aufstellen, Tanken beim Aufsteigen (6→10 L), Anfahren 2,0 s, Vollgas 50 km/h ohne Ausdauer,
  Kurve 21°, Blicklenkung, Bremsen 34 km/h in 1,2 s/5,6 m, Tank leer → steht, Hände 0,0 cm am Griff, Absteigen, Speichern/Laden, Aufheben mit Benzin zurück.

## A / G / M / P / V
- A: Lords Abnahme fehlt; Bilder aus dem Release-Spiel auf Lords PC (`-- --motorradprobe` mit Fenster) beim Leistungsprüfer angemeldet.
- G: Fab-Modell (Dirty-Satz), Logos entfernt; Vorher/Nachher entfällt (neu); 7-Days-Vergleich: Motorrad (Tempo 9/14, Benzin, kleiner Stauraum, E auf/ab).
- M: Radstand 1,48 m, Rad Ø 0,71 m, Lenker 1,35 m, Augen 1,62 m, Spieler 1,80 m.
- P: 22.555 Dreiecke, Godot-LODs, ab 120 m ausgeblendet; Fahrmodell 0 B je Takt (gleicher Code wie Fahrrad); Release-Messung offen.
- V: Lord > UL > 7 Days; UL-Motorradrezept nicht gefunden → 7-Days-Aufbau, eigene Zahlen. Gewicht als Gegenstand 40 kg (wie Vorbild tragbar, echt ~120 kg).

## Volle Suite 15.12.
- Volle Suite headless: 270/271, einziger Fehler „JPEG ohne Fremd-Metadaten“ (Blender schreibt ICC-APP2 in Basisfarb-JPEGs der Fahrzeug-glb).
  Behoben mit `tools/fahrzeuge/glb_jpeg_strip.py` (ohne Neukodierung, jetzt fest in beiden Bauskripten), Extrakte neu importiert;
  der Fehlertest (Waffen/Assets-Gruppe) und die Modelltests danach grün. Hash-Tests alter Seeds unverändert.

## Nachtrag 15.12. 12:20 – Tank-Aufkleber (Lord: „beide bitte als jeweils eigenen Aufkleber erstellen, den man herstellen und ins Motorrad einbauen kann“)
- Master v19 Kap. 11i (Teile/Ausbau am Fahrzeug): Aufkleber ist ein herstellbares Anbauteil; Werkbank (Stoff + Holzkohle, Rabenmark + Schrott).
- Gegenstände `aufkleber_rabe`, `aufkleber_rabenmark`; Benutzen aus dem Gürtel beim Blick auf das Motorrad klebt auf, alter wird abgekratzt; Fahrrad lehnt ab; beim Einpacken reißt er ab (Meldung).
- Technik: Oberflächen-Override der Tank-Basisfarbe, Material je (Original, Aufkleber) geteilt, keine Kopie je Fahrzeug. Gespeichert in VehicleState.Aufkleber.
- Texturen game/assets/fahrzeuge/motorrad/aufkleber/ (2K, ohne ICC), Erzeugung tools/fahrzeuge/tank_aufkleber.py (+ tank_motive_basis.py).
- Test MotorradAufkleber bestanden; Gruppen Motorrad/Fahrrad/Fahrzeug/Waffen/Seating 47/47; Motorradprobe Cloud: „Aufkleber anbringen: ok“, „Aufkleber nach Laden: ok“, sonst unverändert alles ok.
- Leistung: keine Laufzeitkosten außer einer zusätzlichen 2K-Textur je benutztem Aufkleber (≈ 2,7 MB VRAM komprimiert).
- Offen: Spielbild auf Lords PC (Release).


## Ehrliche Bewertung (Lord-Regel 15.12. 12:09: Mindestmaß 9–10 von 10)

**8/10** – Fahrmodell, Benzin/Tanken, Teile-Animation, Logos entfernt, zwei herstellbare Tank-Aufkleber. Fehlt für 9: Bildprüfung im Release-Spiel auf Lords PC, Motorklang (Sound-Thread), Schmutz-Shader, Untergrund bei Zweirädern.
Abgabe gilt deshalb als Zwischenstand, nicht als 9–10-Abgabe.


## Spielnachweis (Prüfliste W, Lord 15.12. 19:24)
Weg: Test `FahrzeugVerdrahtung` startet das echte Spiel mit `-- --motorradprobe` (Gürtel, E auf/ab/halten, Fahren, Kurve, Bremsen, Arme am Griff, Benzin, Speichern, Aufheben). Gegenprobe: PC-Release-Lauf mit Fenster, Ego-Bilder (Nachtlauf b84fda3). Hände und Lenkerbild erst damit nachgewiesen.
