# Deko Probe 4 – Lieferung 4: Varianten

Stand 09.12.2026. Ziel (Lord 9.12.): nicht in jedem Haus dieselben Bilder, Bücher, Pflanzen, Teppiche. Varianten über Material/Textur derselben Geometrie, je Variante eigene glb-id `<teil>_vNN`. Bau: `_quellen/deko/_werkzeug/eigenbau4.py` (setzt auf eigenbau3 auf), Texturen `eigen_texturen4.py` + Etiketten. Kein Godot-Render, nur Blender-Kontrollbild `kontrolle_4.jpg`. Zeitlimit 07:45 – was fehlt, steht unten.

## Varianten

- **Bilderrahmen:** 11 Varianten (klein 3, mittel 3, groß 3, gefallen 2). 8 neue eigene Motive `bild_4..11` (Landschaften Herbst/Winter/Ufer/Abend, 2 Stillleben), verblichen, vergilbt, Stockflecken, bei der Hälfte Glas gesprungen. Rahmen dunkel (Nussbaum) / schwarz / hell getönt (als „gold“ angelegt, wirkt im Bild nur wie helles Holz – Gold-Abblätterung fehlt noch).
- **Bücher:** 10 Varianten (liegend 4, offen 3, Stapel 3), Einbandfarben von 5 auf 11 erweitert, je Variante andere Mischung.
- **Teppiche:** 7 Varianten mit 3 neuen eigenen Mustern (geometrisch 70er, Flickenteppich, Orient blau): groß 2, klein 2, **Läufer 0,7 × 2,5 m neu** 3.
- **Topfpflanzen:** vertrocknete Geranie, Kaktus (neue Geometrie, Tontopf), aufhebbar raycastonly.
- **Etiketten:** Bierflasche 3, Wodkaflasche 3 (eigene Etiketten ohne Marken/Text), Dose 6 Farben.

Kollision, Dreieckslimits und Lizenzfelder wie Lieferung 3 (Varianten erben die Einstellungen ihres Grundteils).

## Messtabelle

Ergebnis: 11 bestanden, 0 nicht bestanden, 24 nur Raycast, 7 ohne Kollision.

| Teil | Klasse | B×H×T m | LOD0 Δ | LOD1 Δ | Hüllen | p95 cm | max cm | Abstellfl. cm | Ergebnis | Lizenz | Hinweis |
|---|---|---|---|---|---|---|---|---|---|---|---|
| bilderrahmen_gefallen_v01 | mittel | 0.44×0.06×0.53 | 446 | 288 | 1 | 1.0 | 1.0 | – | bestanden | Fab Standard | Motiv eigene prozedurale Textur (eigen_texturen4.py), kein Fremdbild |
| bilderrahmen_gefallen_v02 | mittel | 0.41×0.05×0.51 | 446 | 288 | 1 | 1.0 | 1.0 | – | bestanden | Fab Standard | Motiv eigene prozedurale Textur (eigen_texturen4.py), kein Fremdbild |
| bilderrahmen_gross_v01 | mittel | 0.71×0.88×0.03 | 446 | 288 | 1 | 1.1 | 1.1 | – | bestanden | Fab Standard | Motiv eigene prozedurale Textur (eigen_texturen4.py), kein Fremdbild |
| bilderrahmen_gross_v02 | mittel | 0.71×0.88×0.03 | 446 | 288 | 1 | 1.1 | 1.1 | – | bestanden | Fab Standard | Motiv eigene prozedurale Textur (eigen_texturen4.py), kein Fremdbild |
| bilderrahmen_gross_v03 | mittel | 0.67×0.85×0.03 | 446 | 288 | 1 | 1.1 | 1.1 | – | bestanden | Fab Standard | Motiv eigene prozedurale Textur (eigen_texturen4.py), kein Fremdbild |
| bilderrahmen_klein_v01 | klein | 0.23×0.28×0.02 | 446 | – | 1 | – | – | – | nur raycastonly (aufhebbar) | Fab Standard | Motiv eigene prozedurale Textur (eigen_texturen4.py), kein Fremdbild |
| bilderrahmen_klein_v02 | klein | 0.23×0.28×0.02 | 446 | – | 1 | – | – | – | nur raycastonly (aufhebbar) | Fab Standard | Motiv eigene prozedurale Textur (eigen_texturen4.py), kein Fremdbild |
| bilderrahmen_klein_v03 | klein | 0.23×0.27×0.02 | 446 | – | 1 | – | – | – | nur raycastonly (aufhebbar) | Fab Standard | Motiv eigene prozedurale Textur (eigen_texturen4.py), kein Fremdbild |
| bilderrahmen_mittel_v01 | mittel | 0.47×0.55×0.03 | 446 | 288 | 1 | 1.0 | 1.0 | – | bestanden | Fab Standard | Motiv eigene prozedurale Textur (eigen_texturen4.py), kein Fremdbild |
| bilderrahmen_mittel_v02 | mittel | 0.44×0.53×0.03 | 446 | 288 | 1 | 1.0 | 1.0 | – | bestanden | Fab Standard | Motiv eigene prozedurale Textur (eigen_texturen4.py), kein Fremdbild |
| bilderrahmen_mittel_v03 | mittel | 0.48×0.56×0.03 | 446 | 288 | 1 | 1.0 | 1.0 | – | bestanden | Fab Standard | Motiv eigene prozedurale Textur (eigen_texturen4.py), kein Fremdbild |
| buch_liegend_v01 | klein | 0.26×0.03×0.22 | 336 | – | 1 | – | – | – | nur raycastonly (aufhebbar) | CC0 | – |
| buch_liegend_v02 | klein | 0.18×0.03×0.24 | 336 | – | 1 | – | – | – | nur raycastonly (aufhebbar) | CC0 | – |
| buch_liegend_v03 | klein | 0.20×0.03×0.25 | 336 | – | 1 | – | – | – | nur raycastonly (aufhebbar) | CC0 | – |
| buch_liegend_v04 | klein | 0.27×0.03×0.25 | 336 | – | 1 | – | – | – | nur raycastonly (aufhebbar) | CC0 | – |
| buch_offen_v01 | mittel | 0.34×0.02×0.37 | 470 | 304 | 1 | 0.4 | 0.9 | – | bestanden | CC0 | – |
| buch_offen_v02 | mittel | 0.25×0.02×0.32 | 470 | 304 | 1 | 0.4 | 1.0 | – | bestanden | CC0 | – |
| buch_offen_v03 | mittel | 0.29×0.02×0.35 | 470 | 304 | 1 | 0.4 | 1.0 | – | bestanden | CC0 | – |
| buecherstapel_v01 | klein | 0.20×0.14×0.25 | 484 | 192 | 1 | – | – | – | nur raycastonly (aufhebbar) | CC0 | – |
| buecherstapel_v02 | klein | 0.21×0.12×0.27 | 484 | 192 | 1 | – | – | – | nur raycastonly (aufhebbar) | CC0 | – |
| buecherstapel_v03 | klein | 0.20×0.12×0.26 | 484 | 192 | 1 | – | – | – | nur raycastonly (aufhebbar) | CC0 | – |
| teppich_gross_v01 | gross | 2.00×0.06×3.00 | 5820 | 2328 | 0 | – | – | – | keine Kollision | CC0 | flach (1 cm): keine Kollision (Auftrag) |
| teppich_gross_v02 | gross | 2.00×0.06×3.00 | 5820 | 2328 | 0 | – | – | – | keine Kollision | CC0 | flach (1 cm): keine Kollision (Auftrag) |
| teppich_klein_v01 | gross | 1.00×0.05×1.50 | 2512 | 1004 | 0 | – | – | – | keine Kollision | CC0 | flach (1 cm): keine Kollision (Auftrag) |
| teppich_klein_v02 | gross | 1.00×0.05×1.50 | 2512 | 1004 | 0 | – | – | – | keine Kollision | CC0 | flach (1 cm): keine Kollision (Auftrag) |
| teppich_laeufer_v01 | gross | 0.70×0.06×2.50 | 2306 | 922 | 0 | – | – | – | keine Kollision | CC0 | flach (1 cm): keine Kollision (Auftrag) |
| teppich_laeufer_v02 | gross | 0.70×0.06×2.50 | 2306 | 922 | 0 | – | – | – | keine Kollision | CC0 | flach (1 cm): keine Kollision (Auftrag) |
| teppich_laeufer_v03 | gross | 0.70×0.06×2.50 | 2306 | 922 | 0 | – | – | – | keine Kollision | CC0 | flach (1 cm): keine Kollision (Auftrag) |
| topfpflanze_geranie | mittel | 0.35×0.42×0.29 | 1940 | 775 | 1 | – | – | – | nur raycastonly (aufhebbar) | Fab Standard | aufhebbar: nur raycastonly-Form (Auftrag) |
| topfpflanze_kaktus | mittel | 0.24×0.50×0.24 | 872 | 348 | 1 | – | – | – | nur raycastonly (aufhebbar) | Fab Standard | aufhebbar: nur raycastonly-Form (Auftrag) |
| bierflasche_stehend_v01 | klein | 0.07×0.26×0.07 | 485 | 193 | 1 | – | – | – | nur raycastonly (aufhebbar) | Fab Standard | Glasfläche eigenes Material 'glas' (#3d2814, roughness 0.08, opak) für Fake-Glas-Shader |
| bierflasche_stehend_v02 | klein | 0.07×0.26×0.07 | 485 | 193 | 1 | – | – | – | nur raycastonly (aufhebbar) | Fab Standard | Glasfläche eigenes Material 'glas' (#3d2814, roughness 0.08, opak) für Fake-Glas-Shader |
| bierflasche_stehend_v03 | klein | 0.07×0.26×0.07 | 485 | 194 | 1 | – | – | – | nur raycastonly (aufhebbar) | Fab Standard | Glasfläche eigenes Material 'glas' (#3d2814, roughness 0.08, opak) für Fake-Glas-Shader |
| wodkaflasche_stehend_v01 | klein | 0.07×0.27×0.07 | 484 | 193 | 1 | – | – | – | nur raycastonly (aufhebbar) | Fab Standard | Glasfläche eigenes Material 'glas' (#8f9893, roughness 0.08, opak) für Fake-Glas-Shader |
| wodkaflasche_stehend_v02 | klein | 0.07×0.27×0.07 | 485 | 194 | 1 | – | – | – | nur raycastonly (aufhebbar) | Fab Standard | Glasfläche eigenes Material 'glas' (#8f9893, roughness 0.08, opak) für Fake-Glas-Shader |
| wodkaflasche_stehend_v03 | klein | 0.07×0.27×0.07 | 484 | 192 | 1 | – | – | – | nur raycastonly (aufhebbar) | Fab Standard | Glasfläche eigenes Material 'glas' (#8f9893, roughness 0.08, opak) für Fake-Glas-Shader |
| dose_heil_v01 | klein | 0.07×0.12×0.07 | 484 | 192 | 1 | – | – | – | nur raycastonly (aufhebbar) | CC0 | – |
| dose_heil_v02 | klein | 0.07×0.12×0.07 | 484 | 192 | 1 | – | – | – | nur raycastonly (aufhebbar) | CC0 | – |
| dose_heil_v03 | klein | 0.07×0.12×0.07 | 484 | 192 | 1 | – | – | – | nur raycastonly (aufhebbar) | CC0 | – |
| dose_heil_v04 | klein | 0.07×0.12×0.07 | 484 | 192 | 1 | – | – | – | nur raycastonly (aufhebbar) | CC0 | – |
| dose_heil_v05 | klein | 0.07×0.12×0.07 | 484 | 192 | 1 | – | – | – | nur raycastonly (aufhebbar) | CC0 | – |
| dose_heil_v06 | klein | 0.07×0.12×0.07 | 484 | 192 | 1 | – | – | – | nur raycastonly (aufhebbar) | CC0 | – |

## Nicht gemacht / Abweichungen

- **Gemälde von Wikimedia Commons:** nicht geladen. Herunterladen aus dem Netz braucht Lords ausdrückliches Okay. Stattdessen eigene prozedurale Motive. Mit Okay kann ich 16 gemeinfreie Gemälde (PD, Quelle-URL in json) nachreichen.
- Bucheinbände: einfarbig gealtert, noch ohne Prägezeilen/Titel und ohne eigene Einbandtextur (24 Einbände nicht erreicht: 11 Farben).
- Teppich-Muster: 4 statt 12 (1 alt + 3 neu).
- Töpfe Emaille/Plastik und weitere Pflanzenarten: entfallen (Auftrag geändert: Pflanzen kommen vom Asset-Thread); Geranie/Kaktus nur im Tontopf.
- Geschirr-Dekore: Auftrag zurückgezogen; Blender-Dateien `teller_v01..03`, `tasse_v01..03` liegen gebaut, aber nicht gebacken.
- Rahmen weiß gestrichen und echtes Gold (abgeblättert) fehlen.
