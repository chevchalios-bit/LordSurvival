# Deko Probe 3 – Lieferung 3: Holz, Trittplatten, Bretter, Innen-Kleindeko

Stand 08.12.2026. 26 Eigenbauten (`_quellen/deko/_werkzeug/eigenbau3.py`) + emaillierter Topf (Poly Haven `pot_enamel_01`, CC0, ohne Marken; leicht verwittert). Alle Teile gebacken (Cycles → BaseColor/ORM/Normal), LOD0/LOD1, Kollision nach Form. Bilder: nur Blender-Kontrollbilder (`kontrolle_3.jpg`, lod0, 1,5 m bzw. 8 m bei großen Teilen); kein Godot-Render.

Regel Kollision: Teile < 30 cm keine bzw. nur `raycastonly` wenn aufhebbar; sonst 95-%-Wert ≤ 2 cm, Höchstwert ≤ 5 cm, Abstellfläche ≤ 1 cm.

## Messtabelle Lieferung 3

Ergebnis: 14 bestanden, 0 nicht bestanden, 11 nur Raycast, 2 ohne Kollision.

| Teil | Klasse | B×H×T m | LOD0 Δ | LOD1 Δ | Hüllen | p95 cm | max cm | Abstellfl. cm | Ergebnis | Lizenz | Hinweis |
|---|---|---|---|---|---|---|---|---|---|---|---|
| brennholzstapel_1m | mittel | 0.97×1.12×0.44 | 1940 | 776 | trimesh, 998 Δ | 0.5 | 1.3 | 0.8 | bestanden | Fab Standard | – |
| brennholzstapel_2m | gross | 1.96×1.15×0.43 | 5820 | 2328 | trimesh, 2300 Δ | 0.4 | 1.3 | 0.5 | bestanden | Fab Standard | – |
| hackklotz | mittel | 0.43×0.42×0.42 | 568 | 368 | 3 | 0.2 | 3.3 | 0.5 | bestanden | Fab Standard | – |
| trittplatte_beton_40 | mittel | 0.48×0.05×0.47 | 1826 | 729 | 1 | 0.9 | 1.4 | 0.2 | bestanden | Fab Standard | – |
| trittplatte_beton_60 | mittel | 0.69×0.04×0.47 | 1804 | 721 | 1 | 0.8 | 1.4 | 0.1 | bestanden | Fab Standard | – |
| trittplatte_stein | mittel | 0.57×0.03×0.44 | 648 | 420 | 1 | 0.5 | 0.9 | 0.3 | bestanden | CC0 | – |
| bretter_angelehnt | gross | 0.76×2.46×0.39 | 5820 | 2328 | 7 | 1.9 | 2.4 | – | bestanden | Fab Standard | – |
| bretter_vernagelt_06 | mittel | 0.89×0.97×0.03 | 1938 | 774 | 1 | 0.4 | 1.2 | – | bestanden | Fab Standard | ohne Kollision: Naegel |
| bretter_vernagelt_09 | gross | 1.21×1.49×0.03 | 5820 | 2328 | 1 | 0.5 | 1.2 | – | bestanden | Fab Standard | ohne Kollision: Naegel |
| bretter_vernagelt_12 | gross | 1.50×1.35×0.03 | 5820 | 2328 | 1 | 0.6 | 1.2 | – | bestanden | Fab Standard | ohne Kollision: Naegel |
| laterne | klein | 0.17×0.29×0.16 | 484 | 192 | 1 | – | – | – | nur raycastonly (aufhebbar) | Fab Standard | aufhebbar: nur raycastonly-Form (Auftrag) |
| bilderrahmen_klein | klein | 0.23×0.27×0.02 | 446 | – | 1 | – | – | – | nur raycastonly (aufhebbar) | Fab Standard | – |
| bilderrahmen_mittel | mittel | 0.47×0.56×0.03 | 446 | 288 | 1 | 1.0 | 1.0 | – | bestanden | Fab Standard | – |
| bilderrahmen_gross | mittel | 0.69×0.87×0.03 | 446 | 288 | 1 | 1.1 | 1.1 | – | bestanden | Fab Standard | – |
| bilderrahmen_gefallen | mittel | 0.56×0.04×0.61 | 446 | 288 | 1 | 1.0 | 1.0 | – | bestanden | Fab Standard | – |
| topfpflanze_trocken | mittel | 0.46×0.42×0.35 | 1852 | 739 | 1 | – | – | – | nur raycastonly (aufhebbar) | Fab Standard | aufhebbar: nur raycastonly-Form (Auftrag) |
| topfpflanze_verwildert | mittel | 0.75×0.35×0.90 | 1939 | 775 | 1 | – | – | – | nur raycastonly (aufhebbar) | Fab Standard | aufhebbar: nur raycastonly-Form (Auftrag) |
| teppich_gross | gross | 2.00×0.06×3.00 | 5820 | 2328 | 0 | – | – | – | keine Kollision | CC0 | flach (1 cm): keine Kollision (Auftrag) |
| teppich_klein | gross | 1.00×0.05×1.50 | 2512 | 1004 | 0 | – | – | – | keine Kollision | CC0 | flach (1 cm): keine Kollision (Auftrag) |
| buch_liegend | klein | 0.26×0.03×0.23 | 336 | – | 1 | – | – | – | nur raycastonly (aufhebbar) | CC0 | – |
| buecherstapel | klein | 0.20×0.07×0.24 | 484 | 192 | 1 | – | – | – | nur raycastonly (aufhebbar) | CC0 | – |
| buch_offen | mittel | 0.37×0.02×0.36 | 470 | 304 | 1 | 0.4 | 0.9 | – | bestanden | CC0 | – |
| teller | klein | 0.24×0.02×0.24 | 484 | 192 | 1 | – | – | – | nur raycastonly (aufhebbar) | CC0 | – |
| teller_zerbrochen | klein | 0.29×0.04×0.27 | 484 | 193 | 1 | – | – | – | nur raycastonly (aufhebbar) | CC0 | – |
| tasse | klein | 0.12×0.09×0.08 | 484 | 192 | 1 | – | – | – | nur raycastonly (aufhebbar) | CC0 | – |
| einmachglas | klein | 0.09×0.14×0.09 | 484 | 192 | 1 | – | – | – | nur raycastonly (aufhebbar) | Fab Standard | Glasfläche eigenes Material 'glas' (#8f9893, roughness 0.08, opak) für Fake-Glas-Shader |
| topf_emailliert | klein | 0.26×0.18×0.18 | 484 | 192 | 1 | – | – | – | nur raycastonly (aufhebbar) | CC0 | – |

## Nachtrag B (Bau-QS R57): Interaktionsform Mülltonne und Holzeimer

Beide neu gebacken mit zusätzlicher Form `<id>-raycastonly` (1 konvexe Hülle, ≤ 64 Flächen, Öffnung oben über die Hülle zu – nur für Raycast/Aufheben, nicht für Physik). Kollisionshüllen unverändert offen nach oben (Hohlraum).

| Teil | Klasse | B×H×T m | LOD0 Δ | LOD1 Δ | Hüllen | p95 cm | max cm | Abstellfl. cm | Ergebnis | Lizenz | Hinweis |
|---|---|---|---|---|---|---|---|---|---|---|---|
| eimer_holz | mittel | 0.37×0.55×0.34 | 1940 | 776 | 2 + 1 Raycast | 2.0 | 2.6 | – | bestanden | CC0 | zusätzlich Interaktionsform eimer_holz-raycastonly (1 konvexe Hülle, Öffnung oben frei); Kollision unverändert; ohne Kollision: Henkel |
| muelltonne_rost | mittel | 0.65×0.91×0.55 | 1940 | 775 | 6 + 1 Raycast | 1.2 | 4.0 | – | bestanden | CC0 | zusätzlich Interaktionsform muelltonne_rost-raycastonly (1 konvexe Hülle, Öffnung oben frei); Kollision unverändert; ohne Kollision: Griffe |

## Nachtrag A (Ober-QS): Lizenzen

Alle Teil-JSONs (Probe 1–3, 129 Teile) tragen jetzt `lizenz_art`, `lizenz_rot`, `lizenz_beleg`. Übersicht: `deko/LIZENZEN_DEKO.md`. Eigenbauten wurden per Bildliste jeder `.blend` geprüft: wer eine Megascans-Textur nutzt, erbt Fab Standard. Rot sind nur die 3 Teile aus **Construction_VOL2** (farbeimer, kabeltrommel, schubkarre): im Paket liegt keine Lizenzdatei und es ist nur im Unreal-Format vorhanden → `ungeklaert`, vorsorglich rot. Bitte Lord: Fab-Listung prüfen (Standard, jede Engine?), dann kann rot entfallen.

## Nacharbeit während der Lieferung

- **Hackklotz neu gebaut:** erster Stand war 12-eckig, Deckel ohne Hirnholz, Kerbe kaum sichtbar. Jetzt 40 Segmente, Deckel/Boden Hirnholz (dunkler, vergraut), V-Kerbe 7,5 cm breit / 6 cm tief mit Spaltholzflächen, bestoßene Kante.
- **Brennholzstapel (3b, Entscheidung QS: Option a):** Statt 34/76 konvexer Hüllen je eine statische Trimesh-Form `<id>-colonly` aus dem reduzierten Sichtnetz (1 m: 998 Δ, 2 m: 2.300 Δ), beidseitig gemessen (Oberfläche → Form und Form → Oberfläche), Oberseite als Abstellfläche. Versuche mit ≤ 300 Δ (Voxel-Hülle, Gitterkasten auf Scheite projiziert, Sichtnetz reduziert) lagen bei p95 3,9–12 cm, weil eine Haut die Fugen zwischen den runden Scheiten nicht abbildet.
- **Topfpflanzen:** die Kollision griff über die Blätter (bis 0,9 m Breite). Weil aufhebbar und der Topf allein < 30 cm ist: nur `raycastonly`.
- Teppiche: `ohne_kollision` (1 cm flach), Klasse „gross“ nur wegen 3 m Länge.
- Laterne: Glas = Material `glas` (#7d8480), Docht = Material `glut` (#3a2a1a), nur raycastonly. Einmachglas: Material `glas` (#8f9893).
- Bilderrahmen: Riss liegt im Bild selbst (keine eigene Glasfläche, damit das Bild sichtbar bleibt). Klein nur raycastonly, mittel/groß/gefallen 1 Hülle.
- Im Kollisionsbild sichtbare „Strahlen“ sind Artefakte des Drahtgitter-Renders; Hüllengrenzen per GLB geprüft, alle innerhalb des Teils.
