# QS_CHECK Quad + Vierrad-Physik (15.12.2026)

Auftrag: Lord 15.12. 12:17 „Alles was läuft, gerne auf Vollgas“, Plan Fahrzeugphysik (https://claude.ai/artifact/4qCdsbyXHvNBhLhztR313Z) Schritt 3: Rad-Physik-Kern für 4 Räder, dann Quad.

## Master-Abgleich
- Kap. 11a „Jedes Fahrzeug erhält eigene Masse, Schwerpunktlage, Radstand, Antrieb, Lenkeinschlag und Bremsleistung.“ → VehicleDef.Quad (280 kg, Schwerpunkt 0,45 m, Radstand 1,445 m, Spur 0,75 m, 15 kW, Hinterradantrieb, Lenkung 32°, Bremse 7,5 m/s²); VierradPhysik: Feder/Dämpfer je Rad, Schräglauf-Reifen, Reibungskreis, Leistungsgrenze, Ackermann.
- Kap. 11a „Passagiere und Ladung beeinflussen Gesamtmasse und Schwerpunkt“ → Fahrer +80 kg (Schwerpunkthöhe noch fest, folgt mit Ladung).
- Kap. 11h (Klassen spürbar verschieden) → Quad schwerer, mehr Stauraum (12), kippt nicht wie ein Zweirad, Kippgrenze 0,83 g; Lenkhilfe begrenzt auf 0,5 g.
- Kap. 11i (Teile) → Pflichtteile wie Motorrad; Rezept Werkbank (Quadrahmen, Lenker, 4 Quadräder, Motor, Batterie, Schrott), Teile an der Schmiede.

## A (Abnahme) – Quadprobe Cloud (headless, Jolt): alles bestanden, siehe quadprobe_cloud.md
Federung in Ruhe Summe ≈ Gewicht, 4/4 Räder; Anfahren 1,8 s auf 90 % von 43 km/h; Vollgas 60 km/h; Kurve 36 m Radius bei 41 km/h, Neigung 10°; Blicklenkung 9°; Bremsen 42→0 km/h in 1,7 s / 8,8 m; rückwärts 2,6 m/s; ohne Benzin keine Antriebskraft; Sitz 0 cm; Hände 0 cm (auch freier Blick); Absteigen; Speichern/Laden; Aufheben mit Benzinrückgabe.

## G (Gegenprüfung / Funde unterwegs)
- Kippen bei 0,7 g Kurvenfahrt → Lenkhilfe 0,5 g + Reifenkraft 30 % über Aufstandspunkt, Schwerpunkt 0,45.
- Herabrollen ohne Eingabe am Hang → Motorbremse + Feststellautomatik unter 1,5 m/s.
- Jolt stieß Figur und Fahrgestell beim Absteigen auseinander (Zustand −760) → Kollisionsausnahme erst 0,5 s nach dem Absteigen lösen.
- Umgekippt: E richtet auf (−2 % Zustand), Hinweis „E: Quad aufrichten“.

## M (Modell)
Sketchfab „Quad Bike 3d“ (CC BY 4.0, docs/LIZENZEN.md), tools/fahrzeuge/quad_bau.py: Maßstab 0,0105 (Reifen Ø 0,59 m, Länge 2,15 m), Knoten Rad_VL/VR/HL/HR, Lenkung, Griff_L/R, Sitz; 14,9k Dreiecke, nur Basisfarbe (matt 0,72). JPEG ohne ICC.

## P Leistung
4 RayCast3D je Takt (ForceRaycastUpdate, keine Wörterbücher), 0 B Belegung je Takt im Vierrad-Takt; geparkt schläft der Körper (Jolt-Sleep, Takt kehrt sofort zurück). PC-Messung offen (Leistungsprüfer).

## V (Vorher/Nachher)
Vorher kein Vierrad. Nachher Quad fahrbar. Spielbild auf Lords PC offen (Release-Probe `-- --quadprobe` mit Fenster).

## Tests
VierradPhysikKern, QuadWerteUndModell, FahrzeugVerdrahtung (jetzt Motorrad + Quad als Unterprozess).

## Offen
Schlamm/Spurrillen und Einsinken (Plan Schritt 5), Untergrund-Haftung aus Geländetextur (Untergrund-Funktion noch nicht an Main angebunden, Standard 0,3), Fahrer-Pose sichtbar für andere, Klang (Sound-Designer).

## Suite 15.12. 13:15
Volle Suite 276/276 bestanden (frischer Import), inkl. Verdrahtung Motorrad + Quad.


## Ehrliche Bewertung (Lord-Regel 15.12. 12:09: Mindestmaß 9–10 von 10)

**8/10** – Vierrad-Physik mit Jolt (Federn, Reifen, Reibungskreis, Allrad, Kippen/Aufrichten), Hände 0 cm, Probe bestanden. Fehlt für 9: Bildprüfung auf Lords PC, Klang, Schmutz-Shader; Schlamm/Spurrillen folgen (in Arbeit).
Abgabe gilt deshalb als Zwischenstand, nicht als 9–10-Abgabe.


## Spielnachweis (Prüfliste W, Lord 15.12. 19:24)
Weg: Test `FahrzeugVerdrahtung` startet das echte Spiel mit `-- --quadprobe` (u. a. Federung, Kurve, Bremsen, Arme, Schlamm, Eingraben). Gegenprobe: PC-Release-Lauf mit Fenster, Ego-Bilder 02/05/05b/07 (Nachtlauf b84fda3).
