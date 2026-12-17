# QS_CHECK Geländewagen (erstes Auto, 15.12.2026)

Auftrag: Lord 15.12. (über Koordinator 13:09) „mit dem ersten Auto weiter (Niva oder UAZ)“, Vollgas bis 15 Uhr; Lord 13:10 „Interior nachbauen erstmal egal“ → Innenraum des Modells übernommen, nichts nachgebaut.

## Master-Abgleich
- Kap. 11a „Jedes Fahrzeug erhält eigene Masse, Schwerpunktlage, Radstand, Antrieb, Lenkeinschlag und Bremsleistung.“ → 1150 kg, Schwerpunkt 0,62 m, Radstand 2,15 m, Spur 1,37 m, 59 kW, 9 kN Zugkraft (Untersetzung), permanenter Allrad, 35° Lenkung, Bremse 8 m/s²; gleiche VierradPhysik wie Quad.
- Kap. 11h Geländewagen (geländegängig, mittlerer Stauraum) → Stauraum 40, Tank 42 L, 10 L/100 km, Lärm 35/55 m.
- Kap. 11i Teile → Pflichtteile wie Quad; Rezept Werkbank: Fahrgestell 4×4, Autozubehör, 4 Autoräder, Automotor, Batterie (Vorbild 7 Days 4×4).

## A – Geländewagenprobe Cloud (headless): alles bestanden (probe_cloud.md)
Federung in Ruhe ≈ Gewicht, 4/4 Räder; 90 % von 54 km/h in 2,2 s; Vollgas 69 km/h (Soll 90, Steigung/Strecke); Kurve 48 m bei 51 km/h, Neigung 6°; Blicklenkung 10°; Bremsen 51→0 km/h in 1,7 s / 11,5 m; rückwärts 3,2 m/s; ohne Benzin keine Kraft; Sitz 0 cm; Hände 2,9 cm am Lenkradkranz (auch freier Blick); Aussteigen; Speichern/Laden; Aufheben.

## G – Funde
- Hände 8,5 cm vom Kranz (Augen zu nah am Lenkrad) → Augenpunkt an die Lehne (0,30 m hinter Sitzmitte).
- Blicklenkung zu träge (21°) → Lenkhilfe je Fahrzeug: 60 % der Kippgrenze (Quad weiter 0,5 g, Geländewagen 0,66 g).

## M – Modell
Sketchfab „Lada Niva“ (Greg McKechnie, CC BY 4.0, docs/LIZENZEN.md). tools/fahrzeuge/gelaendewagen_bau.py (Maßstab 0,0107, Knoten Rad_*, Lenkrad mit Achse = Lenksäule, Griff_L/R am Kranz, Sitz), 74,5k Dreiecke, Karosserie/Innenraum 2K, Unterboden/Zubehör/Glas 1K, 8,7 MB.
Lord-Regel Schrift/Logos: Kühleremblem und Kennzeichen entfernt, Reifenflanken-Schrift (Basisfarbe + Normalkarte, tools/fahrzeuge/reifen_schrift_weg.py, Normalen mitgedreht, Nahtabweichung < 3) und „4x4 Offroad“ auf den Fußmatten (matten_logo_weg.py) übermalt; Markenname aus allen Datei-/Knotennamen (Test prüft).

## P – Leistung
Wie Quad: 4 Strahlen je Takt, 0 B je Takt, Jolt-Sleep geparkt. 74,5k Dreiecke: LOD offen (Godot-Import-LODs aktiv), PC-Messung beim Leistungsprüfer.

## V – Vorher/Nachher
Vorher kein Auto. Spielbilder: Cloud-Lauf mit Fenster (Lavapipe) unter tests/results/gelaendewagen/, PC-Bild offen.

## Tests
GelaendewagenWerteUndModell (Maße, Fahrer links, ohne Marke), FahrzeugVerdrahtung jetzt Motorrad + Quad + Geländewagen.

## Offen
Türen öffnen, Beifahrer, Scheinwerfer (Strom), Schlamm/Spurrillen (Plan Schritt 5), Untergrund-Haftung aus Geländetextur.


## Ehrliche Bewertung (Lord-Regel 15.12. 12:09: Mindestmaß 9–10 von 10)

**7/10** – Fährt mit Allrad, Federung, Bremsen und Lenkrad, Marke vollständig entfernt, Probe bestanden. Fehlt für 9: Türen öffnen, Scheinwerfer (Strom), Schaden, Klang, Bildprüfung auf Lords PC; Hände 2,9 cm am Lenkrad (Ziel ≤ 1 cm); Innenraum unverändert aus dem Modell (Lord: erstmal egal).
Abgabe gilt deshalb als Zwischenstand, nicht als 9–10-Abgabe.


## Spielnachweis (Prüfliste W, Lord 15.12. 19:24)
Weg: Test `FahrzeugVerdrahtung` startet das echte Spiel mit `-- --gelaendewagenprobe` (u. a. Federung, Kurve, Bremsen, Hände am Lenkrad, Schlamm, Eingraben). Gegenprobe: PC-Release-Lauf mit Fenster, Ego-Bilder (Nachtlauf b84fda3).
