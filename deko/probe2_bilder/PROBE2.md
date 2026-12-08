# Probe 2 – Deko/Müll: Eigenbau + Nacharbeit Probe 1

Stand 08.12.2026. Privatprojekt, nur Gratis-Quellen (Poly Haven / ambientCG CC0, Fab Standard). Nichts im Repo geändert.

## Was drin ist
- **Probe 1 (21 Teile)** neu durchgerechnet mit der neuen Kollisionsregel (Werkzeug `umwandeln.py` v3, Jobs `probe2_p1_jobs.json`).
- **Eigenbau (81 Teile)**, eigene Geometrie in Blender (`eigenbau.py` Punkte 1–10, `eigenbau2.py` Nachträge 11–22), Texturen aus vorhandenen CC0-/Fab-Scans plus eigene Texturen (`eigen_texturen.py`: Laub-Atlas aus ambientCG LeafSet, Zeitungsdruck, Etiketten ohne Marke, Schablonenziffern ohne Hoheitszeichen). Quelldateien `_quellen/deko/eigenbau/<kurz>.blend`, Ergebnis `_quellen/deko/umgewandelt/{klein,mittel,gross}/<kurz>.glb/.json/_tex`.
- Gleiches Ausgabeformat wie Probe 1: Objekte `<kurz>_lod0`, `<kurz>_lod1`, `<kurz>[_n]-convcolonly`, `<kurz>-raycastonly`; Texturen basecolor/orm/normal (klein 1K, mittel/groß 2K); Texturlisten `texturen_{klein,mittel,gross}.json` (Reihenfolge = Layer-Index).
- Sonderflächen: Glas als eigenes Material `glas` (klar #b8c2bf, grün #4a6b3a, braun #5a3a1e, opak für Fake-Glas-Shader); Feuertonne mit eigener Fläche `glut` (#2a211c) für die spätere VFX. Laubhaufen direkt gebaut (Hügel + Blattkarten aus Atlas, Alpha-Scissor, zweiseitig), Kollision nur vom Hügel.

## Kollisionsregel (Bau-QS, angewendet)
- Teile < 30 cm: keine physische Kollision; aufhebbar/durchsuchbar (Flaschen, Dosen, Tüten, Kleidung, Koffer, Kanister …) → eine konvexe Hülle `<kurz>-raycastonly` (≤ 64 Flächen). Werkzeugkiste und Munitionskiste laut Auftrag nur Raycast-Form.
- Übrige Teile: 95-%-Wert ≤ 2 cm UND Höchstwert ≤ 5 cm (Abstand der von außen sichtbaren Original-Oberfläche zur Hülle, Strahlen aus 26 Richtungen), Anbauteile < 3 cm ohne Kollision (Henkel, Bügel, Griffe, Nägel, Zweige, Blattkarten).
- Abstellflächen ≤ 1 cm: gemessen bei Teilen, auf die man etwas stellt (Kisten, Fass, Karton, Koffer, Kanister, Paletten, Sandsackwall). Bei offenen Behältern (Eimer, Tonne, Schubkarre, Kabeltrommel, Feuertonne) Deckel-Hülle über dem nicht nutzbaren Hohlraum; offene Lagerbehälter (Lattenkiste offen, Karton offen, Schublade, Gewehrkiste offen) bleiben offen.
- Hüllen: 1–12, gewählt aus k-Means und Scheiben entlang Hoch-/Hauptachsen, Hüllpunkte aus LOD0 plus sichtbaren Originalpunkten; bei Abstellteilen zusätzlich Variante mit Deckelebene.

## Messtabelle A – Teile aus Probe 1 (Fremdquellen, nachgearbeitet) (20 bestanden, 0 nicht bestanden, 0 nur Raycast, 1 ohne Kollision)
| Teil | Klasse | B×H×T m | LOD0 Δ | LOD1 Δ | Hüllen | p95 cm | max cm | Abstellfl. cm | Ergebnis | Grund / Hinweis |
|---|---|---|---|---|---|---|---|---|---|---|
| kanister_metall | mittel | 0.35×0.46×0.17 | 1939 | 774 | 3 | 1.1 | 4.3 | 0.4 | bestanden | – |
| eimer_holz | mittel | 0.37×0.55×0.34 | 1940 | 776 | 2 | 1.9 | 2.6 | – | bestanden | ohne Kollision: Henkel |
| fass_stahl_alt | mittel | 0.59×0.88×0.59 | 244 | 158 | 1 | 1.4 | 3.1 | 0.0 | bestanden | – |
| reifen_alt | mittel | 0.60×0.60×0.17 | 1940 | 776 | 7 | 1.9 | 4.0 | 0.0 | bestanden | – |
| felge_rost | mittel | 0.41×0.41×0.15 | 1940 | 1260 | 8 | 2.0 | 2.5 | – | bestanden | – |
| muelltonne_rost | mittel | 0.65×0.91×0.55 | 1940 | 775 | 6 | 1.2 | 4.0 | – | bestanden | ohne Kollision: Griffe |
| muellsack | mittel | 0.53×0.57×0.46 | 1940 | 776 | 3 | 1.9 | 4.2 | – | bestanden | – |
| karton | mittel | 0.39×0.34×0.52 | 1940 | 776 | 3 | 1.7 | 2.5 | 0.8 | bestanden | – |
| holzkiste_alt | gross | 1.24×0.82×0.84 | 552 | 468 | 5 | 2.0 | 4.1 | 0.0 | bestanden (Entscheidung QS: p95 = 2,00 cm) | – |
| koffer | mittel | 0.69×0.57×0.24 | 1939 | 775 | 1 | 0.7 | 2.5 | 0.1 | bestanden | – |
| gummistiefel | mittel | 0.09×0.37×0.27 | 1940 | 776 | 2 | 1.5 | 4.3 | 0.0 | bestanden | – |
| flasche_gruen | mittel | 0.08×0.32×0.08 | 1938 | 775 | 1 | 0.7 | 2.4 | – | bestanden | – |
| flasche_klar | mittel | 0.08×0.31×0.08 | 1940 | 775 | 1 | 0.9 | 1.0 | – | bestanden | – |
| ast_trocken | gross | 0.32×0.34×1.30 | 5933 | 2373 | 6 | 1.6 | 2.1 | – | bestanden | ohne Kollision: Zweige unter 3 cm |
| stein_klein | klein | 0.07×0.03×0.14 | 484 | 192 | 0 | – | – | – | keine (< 30 cm) | – |
| ziegelschutt | gross | 1.73×0.09×1.60 | 5740 | 2295 | 2 | 1.6 | 2.8 | – | bestanden | – |
| blech_rost | mittel | 0.79×0.25×0.32 | 1940 | 904 | 1 | 1.7 | 3.9 | – | bestanden | – |
| rohr_kunststoff | mittel | 0.92×0.11×0.13 | 1940 | 776 | 1 | 1.4 | 4.7 | 0.8 | bestanden | – |
| kabeltrommel | mittel | 0.65×0.28×0.65 | 624 | 404 | 7 | 1.8 | 3.1 | – | bestanden | – |
| farbeimer | mittel | 0.41×0.36×0.44 | 1732 | 1125 | 1 | 1.8 | 3.1 | – | bestanden | ohne Kollision: Bügel |
| schubkarre | gross | 1.85×0.84×0.76 | 3960 | 1584 | 22 | 1.8 | 4.2 | – | bestanden | ohne Kollision: Schrauben/Nieten < 6 cm |

## Messtabelle B – Eigenbau-Teile Probe 2 (Punkte 1–22) (52 bestanden, 0 nicht bestanden, 13 nur Raycast, 16 ohne Kollision, 0 fehlen)
| Teil | Klasse | B×H×T m | LOD0 Δ | LOD1 Δ | Hüllen | p95 cm | max cm | Abstellfl. cm | Ergebnis | Grund / Hinweis |
|---|---|---|---|---|---|---|---|---|---|---|
| scherbe_klar_1 | klein | 0.07×0.02×0.08 | 256 | – | 0 | – | – | – | keine (< 30 cm) | ganzes Teil Glas: gebackenes Material 'glas' (Fläche dunkel, Bruchkante heller, Staub unten) für Fake-Glas-Shader |
| scherbe_klar_2 | klein | 0.14×0.04×0.10 | 176 | – | 0 | – | – | – | keine (< 30 cm) | ganzes Teil Glas: gebackenes Material 'glas' (Fläche dunkel, Bruchkante heller, Staub unten) für Fake-Glas-Shader |
| scherbe_gruen_1 | klein | 0.05×0.02×0.09 | 216 | – | 0 | – | – | – | keine (< 30 cm) | ganzes Teil Glas: gebackenes Material 'glas' (Fläche dunkel, Bruchkante heller, Staub unten) für Fake-Glas-Shader |
| scherbe_braun_1 | klein | 0.04×0.02×0.08 | 136 | – | 0 | – | – | – | keine (< 30 cm) | ganzes Teil Glas: gebackenes Material 'glas' (Fläche dunkel, Bruchkante heller, Staub unten) für Fake-Glas-Shader |
| scherbenhaufen_fenster | mittel | 0.64×0.06×0.53 | 464 | 184 | 1 | 1.9 | 2.3 | – | bestanden | – |
| scherbenhaufen_flasche | mittel | 0.32×0.08×0.33 | 1432 | 572 | 2 | 1.3 | 1.8 | – | bestanden | – |
| bierflasche_stehend | klein | 0.07×0.26×0.07 | 485 | 193 | 1 | – | – | – | raycastonly (aufhebbar) | Glasfläche eigenes Material 'glas' (#3d2814, roughness 0.08, opak) für Fake-Glas-Shader |
| bierflasche_liegend | klein | 0.26×0.07×0.09 | 484 | 192 | 1 | – | – | – | raycastonly (aufhebbar) | Glasfläche eigenes Material 'glas' (#3d2814, roughness 0.08, opak) für Fake-Glas-Shader |
| bierflasche_zerbrochen | mittel | 0.37×0.14×0.34 | 1940 | 775 | 2 | 1.3 | 3.0 | – | bestanden | – |
| wodkaflasche_stehend | klein | 0.07×0.27×0.07 | 484 | 192 | 1 | – | – | – | raycastonly (aufhebbar) | Glasfläche eigenes Material 'glas' (#8f9893, roughness 0.08, opak) für Fake-Glas-Shader |
| wodkaflasche_liegend | klein | 0.14×0.07×0.27 | 485 | 194 | 1 | – | – | – | raycastonly (aufhebbar) | Glasfläche eigenes Material 'glas' (#8f9893, roughness 0.08, opak) für Fake-Glas-Shader |
| wodkaflasche_zerbrochen | klein | 0.20×0.15×0.17 | 484 | 193 | 0 | – | – | – | keine (< 30 cm) | Glasfläche eigenes Material 'glas' (#8f9893, roughness 0.08, opak) für Fake-Glas-Shader |
| dose_heil | klein | 0.07×0.12×0.07 | 484 | 192 | 1 | – | – | – | raycastonly (aufhebbar) | – |
| dose_eingedrueckt | klein | 0.08×0.07×0.12 | 484 | 192 | 1 | – | – | – | raycastonly (aufhebbar) | – |
| dose_platt | klein | 0.08×0.02×0.07 | 484 | 193 | 1 | – | – | – | raycastonly (aufhebbar) | – |
| tuete_zerknuellt | klein | 0.26×0.13×0.18 | 484 | 192 | 1 | – | – | – | raycastonly (aufhebbar) | – |
| tuete_halbvoll | mittel | 0.35×0.33×0.20 | 1940 | 776 | 1 | 0.7 | 1.2 | – | bestanden | – |
| tuete_zerrissen | mittel | 0.50×0.02×0.40 | 1940 | 776 | 1 | 0.8 | 1.0 | – | bestanden | – |
| muellsack_prall | mittel | 0.54×0.65×0.47 | 1939 | 775 | 3 | 1.5 | 5.0 | – | bestanden | – |
| muellsack_eingesunken | mittel | 0.59×0.43×0.47 | 1940 | 776 | 2 | 2.0 | 3.9 | – | bestanden | – |
| zeitungsstapel | mittel | 0.34×0.12×0.44 | 1938 | 774 | 1 | 1.6 | 4.5 | – | bestanden | – |
| zeitung_offen | mittel | 0.60×0.03×0.42 | 1938 | 774 | 1 | 0.5 | 0.8 | – | bestanden | – |
| karton_platt | mittel | 1.00×0.06×0.60 | 1940 | 776 | 1 | 2.0 | 2.5 | – | bestanden | – |
| ziegel_halb | klein | 0.14×0.07×0.14 | 484 | 192 | 0 | – | – | – | keine (< 30 cm) | – |
| ziegel_ecke | klein | 0.15×0.07×0.11 | 484 | 192 | 0 | – | – | – | keine (< 30 cm) | – |
| ziegel_dreiviertel | klein | 0.18×0.07×0.20 | 485 | 193 | 0 | – | – | – | keine (< 30 cm) | – |
| ziegel_splitter | klein | 0.10×0.07×0.10 | 484 | 192 | 0 | – | – | – | keine (< 30 cm) | – |
| ziegel_moertel | klein | 0.15×0.07×0.15 | 484 | 192 | 0 | – | – | – | keine (< 30 cm) | – |
| ziegel_ganz_bestossen | klein | 0.25×0.07×0.13 | 484 | 192 | 0 | – | – | – | keine (< 30 cm) | – |
| ziegelhaufen_klein | mittel | 0.67×0.43×0.59 | 1939 | 775 | 9 | 1.8 | 3.5 | – | bestanden | – |
| ziegelhaufen_gross | mittel | 1.07×0.45×0.90 | 1940 | 775 | 11 | 1.4 | 5.0 | – | bestanden | – |
| europalette | gross | 1.20×0.16×0.81 | 5820 | 2328 | 4 | 1.9 | 4.7 | 0.8 | bestanden | – |
| palettenstapel | gross | 1.26×0.45×0.84 | 5820 | 2328 | 11 | 1.9 | 4.7 | 0.9 | bestanden | – |
| laub_30 | mittel | 0.42×0.22×0.40 | 390 | 156 | 1 | 0.5 | 1.1 | – | bestanden | ohne Kollision: Blattkarten |
| laub_80 | mittel | 0.99×0.33×0.85 | 1158 | 463 | 1 | 1.6 | 2.9 | – | bestanden | ohne Kollision: Blattkarten |
| laub_150 | gross | 1.71×0.48×1.45 | 2990 | 1196 | 3 | 1.9 | 3.7 | – | bestanden | ohne Kollision: Blattkarten |
| kegel_stehend | mittel | 0.32×0.50×0.32 | 1940 | 776 | 4 | 1.6 | 3.2 | – | bestanden | – |
| kegel_liegend | mittel | 0.45×0.31×0.52 | 1940 | 776 | 4 | 1.6 | 3.3 | – | bestanden | – |
| jacke | gross | 1.42×0.08×0.78 | 5820 | 2328 | 2 | 1.5 | 2.5 | – | bestanden | – |
| hose | mittel | 0.51×0.04×1.02 | 1940 | 776 | 1 | 1.3 | 2.1 | – | bestanden | – |
| schuh | klein | 0.20×0.11×0.22 | 484 | 192 | 1 | – | – | – | raycastonly (aufhebbar) | – |
| muetze | klein | 0.21×0.09×0.20 | 484 | 192 | 1 | – | – | – | raycastonly (aufhebbar) | – |
| fass_rotweiss | mittel | 0.61×0.88×0.61 | 1940 | 776 | 1 | 1.5 | 1.9 | 0.7 | bestanden | – |
| fass_rotweiss_liegend | mittel | 1.02×0.61×1.05 | 1940 | 776 | 1 | 1.5 | 1.8 | – | bestanden | – |
| fass_gruengrau | mittel | 0.62×0.88×0.61 | 1940 | 776 | 1 | 1.5 | 1.9 | 0.7 | bestanden | – |
| feuertonne | mittel | 0.61×0.87×0.61 | 1940 | 775 | 2 | 1.6 | 2.9 | – | bestanden | – |
| werkzeugkiste_zu | mittel | 0.54×0.26×0.34 | 380 | 246 | 1 | – | – | – | raycastonly (aufhebbar) | aufhebbar: nur raycastonly-Form (Auftrag) |
| werkzeugkiste_offen | mittel | 0.51×0.30×0.33 | 528 | 342 | 1 | – | – | – | raycastonly (aufhebbar) | aufhebbar: nur raycastonly-Form (Auftrag) |
| lattenkiste_zu | mittel | 0.60×0.29×0.40 | 1940 | 776 | 1 | 0.3 | 3.5 | 0.1 | bestanden | – |
| lattenkiste_offen | mittel | 0.60×0.28×0.40 | 1940 | 776 | 1 | 1.5 | 3.8 | – | bestanden | – |
| karton_offen | mittel | 0.68×0.51×0.42 | 1314 | 524 | 2 | 0.8 | 1.3 | – | bestanden | – |
| karton_eingedrueckt | mittel | 0.50×0.30×0.41 | 1944 | 776 | 1 | 2.0 | 4.5 | – | bestanden | – |
| reifen_liegend | mittel | 0.60×0.17×0.60 | 1940 | 776 | 3 | 0.9 | 1.5 | – | bestanden | – |
| reifen_angelehnt | mittel | 0.60×0.59×0.29 | 1940 | 776 | 8 | 1.8 | 3.8 | – | bestanden | – |
| reifenstapel_2 | mittel | 0.65×0.33×0.65 | 1940 | 776 | 5 | 1.3 | 2.4 | – | bestanden | – |
| reifenstapel_3 | mittel | 0.67×0.49×0.63 | 1938 | 774 | 6 | 1.9 | 3.8 | – | bestanden | – |
| reifenstapel_4 | mittel | 0.66×0.65×0.68 | 1940 | 776 | 8 | 1.8 | 3.8 | – | bestanden | – |
| bretter_lose | gross | 3.11×0.15×1.26 | 5820 | 2328 | 3 | 1.8 | 2.4 | – | bestanden | ohne Kollision: Naegel |
| bretter_gekreuzt | gross | 2.59×0.17×2.59 | 5820 | 2328 | 4 | 1.2 | 2.1 | – | bestanden | ohne Kollision: Naegel |
| wellblech_tafel | gross | 0.75×0.23×1.90 | 5820 | 2328 | 4 | 2.0 | 2.5 | – | bestanden | – |
| wellblech_stapel | gross | 1.27×0.19×1.66 | 5820 | 2328 | 6 | 1.7 | 3.5 | – | bestanden | – |
| wellblech_angelehnt | gross | 0.75×1.72×0.58 | 5672 | 2268 | 1 | 1.9 | 2.2 | – | bestanden | – |
| putz_1 | klein | 0.05×0.02×0.04 | 256 | – | 0 | – | – | – | keine (< 30 cm) | – |
| putz_2 | klein | 0.14×0.03×0.14 | 480 | – | 0 | – | – | – | keine (< 30 cm) | – |
| putz_3 | klein | 0.07×0.02×0.14 | 256 | – | 0 | – | – | – | keine (< 30 cm) | – |
| putz_4 | klein | 0.24×0.03×0.22 | 484 | – | 0 | – | – | – | keine (< 30 cm) | – |
| putz_5 | klein | 0.05×0.03×0.07 | 216 | – | 0 | – | – | – | keine (< 30 cm) | – |
| schutt_klein | mittel | 0.58×0.23×0.90 | 1939 | 775 | 6 | 1.7 | 3.2 | – | bestanden | – |
| schutt_gross | gross | 1.45×0.38×1.25 | 5819 | 2326 | 8 | 1.9 | 4.9 | – | bestanden | – |
| schutt_ecke | mittel | 0.74×0.32×0.74 | 1939 | 775 | 7 | 1.8 | 4.8 | – | bestanden | – |
| schublade_umgedreht | mittel | 0.61×0.16×0.60 | 1940 | 776 | 2 | 2.0 | 2.9 | – | bestanden | – |
| schublade_papier | mittel | 0.62×0.24×0.62 | 1940 | 776 | 4 | 1.8 | 3.2 | – | bestanden | – |
| stuhl_teile | mittel | 0.76×0.45×0.55 | 1939 | 775 | 11 | 2.0 | 3.3 | – | bestanden | – |
| sandsack | mittel | 0.60×0.14×0.35 | 1940 | 776 | 1 | 0.2 | 0.4 | – | bestanden | – |
| sandsack_geplatzt | mittel | 0.88×0.08×0.44 | 1940 | 776 | 1 | 1.6 | 3.7 | – | bestanden | – |
| sandsackwall | gross | 1.29×0.32×0.38 | 5820 | 2328 | 12 | 2.0 | 4.2 | 0.9 | bestanden | – |
| sandsackwall_ecke | gross | 1.85×0.32×1.55 | 5820 | 2328 | 12 | 0.2 | 0.4 | 0.4 | bestanden | – |
| munikiste_metall | mittel | 0.34×0.20×0.24 | 648 | 420 | 1 | – | – | – | raycastonly (aufhebbar) | aufhebbar: nur raycastonly-Form (Auftrag) |
| gewehrkiste | mittel | 1.10×0.22×0.40 | 1940 | 776 | 2 | 1.7 | 4.0 | 0.6 | bestanden | – |
| gewehrkiste_offen | mittel | 1.10×0.34×0.56 | 1940 | 776 | 5 | 1.9 | 4.7 | – | bestanden | – |
| kistenpalette | gross | 1.20×0.56×0.80 | 5820 | 2328 | 12 | 1.7 | 4.7 | 0.1 | bestanden | – |

## Nacharbeit nach Schritt 6 (alle Grenzfälle jetzt bestanden)
- **schubkarre**: eigenes Kollisionsmodell je Bauteil (Mulde mit Deckel über dem Hohlraum, Holme als Kapselstücke, Rad, Beine; Schrauben/Nieten < 6 cm ohne Kollision). Bauteile entlang ihrer Punkte geteilt, bis die Regel hält, danach Nachbarstücke wieder zusammengelegt: **22 Hüllen, p95 1,8 cm, max 4,2 cm** (vorher 2,5 / 6,0 cm).
- **holzkiste_alt**: p95 2,00 cm – laut Entscheidung bestanden, unverändert.
- **fass_stahl_alt**: Abstellfläche gegen die tatsächliche Auflage (oberste 5 mm = Falz-Rand) gemessen: **0,0 cm** (vorher 1,2 cm gegen den tieferen Deckel).
- **lattenkiste_zu**: Auflage = höchste Deckelbretter: **Abstellfläche 0,1 cm**, p95 0,3 / max 3,5 cm.
- **sandsackwall_ecke**: Hüllen je Sack (12): **p95 0,2 cm, max 0,4 cm, Abstellfläche 0,4 cm**.
- **dose_heil** (und eingedrückt/platt): als echte 0,33-l-Getränkedose neu gebaut – Ø 66 mm, eingezogener Hals auf Ø 54 mm, Bördelrand, versenkter Deckel mit Aufreißlasche, Niet und Öffnungsrille, Bodendom; Lack zweifarbig ausgeblichen, Hals/Rand/Boden blankes Alu (metallisch, glänzend).
- Optisch weiter schwächer (bitte im Spielbild prüfen): **schuh**, **hose**.

## Nacharbeit 2b nach Sichtung der Spielbilder
Nach Sichtung der Spielbilder (Schritt 7). Kontrolle per Blender-Bild je Teil (`render_probe2/`), keine neuen Godot-Renders.
- **Kleidung auf Maß (1,80-m-Person):** Stoff wächst in der Simulation nicht mehr (vorher +20 %), Schnitt verkleinert, danach Maßkontrolle im Bauskript. **jacke** liegend 0,78 m Rumpf × 1,42 m Ärmelspannweite (vorher 1,79 m lang), **hose** 1,00 m lang × 0,57 m breit (vorher 1,26 m breit), **schuh** 0,28 m lang, **muetze** Ø 0,21 m (beide waren schon im Maß, unverändert).
- **stuhl_teile:** Die weißen Flächen kamen von einem weißen Hilfswürfel („Cube“) im Fab-glb, der mitgebacken wurde. Jetzt wird nur der Stuhl selbst übernommen (Material/UV von stuhl_holz_alt unverändert). Ein Bein und die Lehne sind zackig durchgebrochen, die Bruchfläche ist schmal helles, frisches Holz.
- **wellblech_tafel/_stapel/_angelehnt:** neues Material. Verzinkt gedeckt grau bis dunkelgrau, Albedo im Mittel 0,27–0,27 (sRGB, Ziel ≤ 0,45). Rost braun-orange in Bahnen längs der Wellen, stärker an den Blechenden, Fahnen von den Nagellochreihen 30 cm nach unten, kein Punktmuster. **blech_rost** (Megascans) ist schon dunkel (Albedo-Mittel 0,21) und blieb unverändert.
- **fass_rotweiss / _liegend:** zwei Bänder in gedecktem Ziegelrot (Ziel #8a2a1e) auf verblichenem Weiß (Ziel #c9c2b3). Rost nur an den Sicken und am Boden, kaum Abplatzer auf den Flächen, die Rostfahnen sind abgeschwächt. Mittelwerte aus dem Bake: Rot #8b3826, Weiß #b9ae9f (mit Schmutz).
- **Z4 gedeckte Palette:** Das blaue Fass ist **fass_stahl_alt** (Fab-Stahlfass). Es ist jetzt verblasst und entsättigt, mit Schmutz im unteren Viertel. **kegel_stehend/_liegend**: Orange verblichen, Streifen grauer, Schmutz unten stärker. **muellsack**, **muellsack_prall**, **muellsack_eingesunken**: Roughness mindestens 0,50 (vorher 0,21–0,42).
- **kistenpalette, gewehrkiste, gewehrkiste_offen:** Jedes Brett zeigt genau eine Planke der Holztextur, mit Maserung längs und zufälligem Versatz je Brett. Damit gibt es kein Raster und keine sichtbare Wiederholung mehr. Bei den Griffleisten der Gewehrkiste fehlte das Material (weiß), das ist behoben.
- **Werkzeug:** `umwandeln.py` hat einen neuen Job-Schalter `verwittern` (entsättigen, abdunkeln, verblassen, Schmutz unten, Roughness-Untergrenze vor dem Bake).

## Nacharbeit 2c (Glas, Dose, Stein, Ziegel, Hose, Laub, Mütze)
Nach den Cloud-Spielbildern von fadd701 (Schritt 8). Kontrolle per Blender-Bild je Teil, keine Godot-Renders auf dem PC.
- **Glasscherben** (scherbe_*, scherbenhaufen_*): Das Glas ist jetzt dunkel, grün #2f4426, braun #3d2814, klar #8f9893. Die Scherben sind 4 mm dick, die Bruchkante ist ein eigener, hellerer Rand, unten liegt Staub und Erde. Sie liegen verkantet (Einzelscherben 9–20°). In den Haufen liegen weniger, dafür größere Scherben (2,5–11 cm, vorher 1,2–11 cm bei mehr als doppelter Anzahl). Das ganze Teil wird gebacken; das Material heißt weiter `glas` (für den späteren Fake-Glas-Shader). **Flaschen** (bier*, wodka*, flasche_gruen/klar) behalten die flache Glasfläche `glas`, jetzt in denselben gedeckten Farben.
- **dose_heil / _eingedrueckt / _platt:** Deckel, Lasche, Bördelrand und Boden sind Alu (metallic 1, roughness 0,35, leicht verschmutzt). Der Lack ist gedeckt, zweifarbig und ausgeblichen: Rot, Grün, Blau, nicht mehr Rosa.
- **stein_klein** (Poly Haven): Er ist jetzt grau-braun entsättigt, Roughness ≥ 0,85, also nicht mehr kunststoffglatt. Die Roughness-Karte der Quelle kam beim Bake als konstant 0,5 an, das war die Glätte. Die Normal-Map hat Detail (Streuung 0,13).
- **ziegel_* / ziegelhaufen_*:** neues Ziegelmaterial. Poren kommen aus der Scan-Normal-Map und einem feinen Bump. Jeder Stein hat einen eigenen Farbton zwischen rot-braun und orange, dazu Brandflecken und Staub. Bruchflächen sind ein eigenes Material, heller und rauer. Die Mörtelreste bleiben grau-weiß.
- **hose:** Sie ist neu gebaut als ein zusammenhängendes Stück (Bund und zwei Beine, verschmolzen) und flach liegend. Stoffdicke etwa 4 cm sichtbar, Querfalten an Knie und Knöchel, das linke Bein ist am Knie zurückgeschlagen. Jeansblau verblichen mit Schmutz. Maße 1,02 m lang × 0,51 m breit.
- **laub_30 / _80 / _150:** Der Blatt-Atlas ist gedeckter: weniger Sättigung, Ocker und Braun statt Gelb. Ein Drittel der Blätter sind dunkle Feuchtblätter; sie liegen bevorzugt im unteren Teil des Haufens. Der Boden darunter ist dunkler.
- **muetze:** gedecktes Marine-Grau statt Blau.
- **Fehler in der Pipeline behoben (Ursache für den schwarzen Dosendeckel):** Der Farb-Bake (Cycles, Diffuse-Farbe) lieferte für metallische Flächen Schwarz. Jetzt wird Metallic für den Farb-Bake auf 0 gesetzt und erst danach als eigene Karte gebacken. Die Dosen sind neu gebacken, dazu die Probe-1-Teile mit Metallflächen (muelltonne_rost, schubkarre, farbeimer, koffer, fass_stahl_alt). Ihre Metallflächen sind jetzt hell statt schwarz; die Kollisionswerte sind unverändert bestanden.

## Bilder
- Vergleichsbögen `probe2_p1_vergleich_*.jpg` und `probe2_eigen_vergleich_*.jpg`: Hochpoly | LOD0 | LOD1 | Kollision (grün, bzw. Raycast-Form) aus 1,5 m | Hochpoly/LOD0/LOD1 aus 8 m, roter 1,80-m-Balken bei mittel/groß.
- Gruppenbilder (Eevee, HDRI + tiefe Abendsonne von hinten, 1,80-m-Figur): `probe2_gruppe_strassenrand.jpg` (alle neuen und Probe-1-Teile auf 4×4 m Asphalt/Erde), `probe2_strassenrand_z40.jpg`, `probe2_innenraum_z44.jpg`, `probe2_sperre_z47.jpg`.
- **Spielbilder** (`spielbilder/`, Godot `spiel_vorschau.tscn`, Vulkan Forward+, 2560×1440 gerendert, als JPG 1600×900): je Szene Standardkameras (nah/mittel/fern/gegenlicht/seite) bzw. im Raum (`--raum beton`) raum_tuer/raum_ecke/raum_wand, dazu Ich-Sicht auf 1,66 m aus ca. 4 m; jeweils `--zeit 10.5` und Abendlicht `--zeit 18.5`; 1,80-m-Figur als Kapsel in jeder Szene. Szenen: strassenrand, strassenrand_z40, sperre_z47, innenraum_z44 (nur lokal im Worktree `_deko_vorschau`, nicht eingecheckt).
- Blender-Gruppenbilder sind Eevee-Vorschauen; maßgeblich sind die Spielbilder.
