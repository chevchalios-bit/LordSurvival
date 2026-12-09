# QS_CHECK M2-29b – Kamin „Feuer 1×1 Block“ (Folge-PR zu #12)

Auftrag: Lord 9.12. 05:06 „Feuer 1x1 Block, wie in der Vorlage“. Ober-QS-Regel 1–5 (freigegeben 9.12.), Maßstab M-46.
Bilder (Cloud, Forward+/lavapipe, Spiel-Vorschau-Szene, Runde 2 9.12.): Projektdateien `lordsurvival/bilder/M2-29b_kamin_1x1/<fall>/` – [Betatest – ungeprüft], nur über Ober-QS.
Fälle: fertig_tag_kalt, fertig_tag_brennt (mit 1,80-m-Figur), fertig_abend_brennt (20:18 Uhr), bloecke_tag_kalt, bloecke_tag_brennt (Figur), bloecke_abend_brennt, fertig_kollision, bloecke_kollision.
Je Fall: nah, mittel, fern, **gegenlicht** (Rückseite, Sonne dahinter, leicht von unten), **seite**, dazu eigene Kameras front, scheite, **unter** (Untersicht in den Rauchabzug). Runde 1 liegt in `runde1/`.
Bloecke-Fälle mit `rauchfang` aus #69 (51b891c1), lokal eingemischt; #68 selbst braucht #69 nicht (Test prüft beide Fälle).

## Liste M (Maße B × H × T)
| Teil | B × H × T |
|---|---|
| Fertiger Kamin (Mauerwerk) | 2,00 × 2,00 × 1,30 m, mit Herdplatte 2,00 × 2,00 × 1,80 m; Sims 2,16 × 0,07 × 0,85 m auf 1,45–1,52 m |
| Öffnung / Feuerraum | 1,10 × 1,10 × 1,00 m, Herd bündig (0,00 m) |
| Feuerzelle (Blockkamin) | 1,00 × 1,00 × 1,00 m frei, Rauchfang darüber 1 Zelle, Schornstein je 1 m, Abdeckplatte 0,20 m |
| Feuer (Rost + Scheite, Kollision) | 0,95 × 0,53 × 0,70 m (×1,9, Maßstab Ø ≤ 0,95), mittig in der Zelle |
| Scheite | Ø 0,19 m, Länge 0,81 m |

## Liste A (7-Days-Vergleich)
| Punkt | 7 Days (Vorbild) | LordSurvival |
|---|---|---|
| Feuer | Lagerfeuer ist ein 1×1-Block (Station, Brennstoff, Kochen) – https://7daystodie.fandom.com/wiki/Campfire | Kamin-Feuer = 1×1-Station, gleiche Rezepte/Brennstoffe wie das Lagerfeuer |
| Kamine in Häusern | gemauerter Zierkamin, etwa 2–3 Blöcke breit, Öffnung 1 Block, Holzsims, Schornstein durchs Dach; dekorativ | fertiger Kamin 2 × 2 m, Öffnung 1,1 m, Eichensims, Schornsteinzug; hier zusätzlich echte Feuerstelle |
| Selbstbau | Spieler mauern Kamine aus Blöcken um ein Lagerfeuer | Feuerzelle + beliebige Blöcke + Rauchfang/Schornstein, Bausatz rastet ein |
| Brennraum | dunkel, verrußt | Schamotte mit Rußverlauf, Rückwand Median 26–29 bei Tag (Ziel 18–30) |

## Bild-QS Runde 1 → Runde 2
- P1 Scheite hellgrau: Restlicht der Scheite war Emission ×1 (Median 66). Jetzt ×0,4 (Median 34), Holzkohle mit Rissen und Glutrissen (Bild scheite).
- P1 keine Flamme: FireHook ist jetzt VfxFire.Attach von main (Flammen, Funken, Flammenlicht, Schornsteinrauch). Glutlicht sitzt vor den Scheiten, nicht mehr darin (wirkte wie Lampe). Zustand kalt als eigener Fall.
- P2 Ruß: Rußverlauf ab 0,2 m bis 0,22 (oben), Decke 0,3. Rückwand-Ruß des fertigen Kamins lag im Z-Kampf mit dem Ziegel (−0,51 → −0,49), jetzt sichtbar.
- Hohlraumregel (Ober-QS P1): Feuerzelle mit Feuer bringt Glut (brennt) und Restlicht (kalt, folgt dem Umgebungslicht, nachts fast aus). Leere Zelle unter `rauchfang` ohne Feuer bleibt dunkel (Bauform ohne Licht).


## Liste P (Prüfpunkte)
| Nr | Regel | Umsetzung | Nachweis |
|---|---|---|---|
| P1 | Feuerplatz = freie Zelle ≥ 1,00 × 1,00 × 1,00 m, keine Kollision darin, Herd bündig | `Fireplace.FireCells`: freie Rasterzelle unter Rauchfang/Schornstein; im Einsatz liegt nur die Feuerkollision (Rost + Scheite, 0,90 × 0,50 × 0,67 m) ganz in der Zelle | FireplaceTest „Feuerzelle“, „Feuer-Kollision in der Zelle“; Bild bloecke_kollision |
| P2 | Blockkamin mit Rauchfang, BShape 12/13 unverändert | Mantel aus beliebigen Blöcken (Rückwand, Wangen), darüber `rauchfang` (Blocks.Find, sobald im #15-Katalog) oder direkt Schornstein (Zelle mit genau einer offenen Seite) | Test „Bauen“, „Bauplan“ (mit und ohne Rauchfang) |
| P3 | Fertiger Kamin 2,0 × 2,0 × 1,4 m, Öffnung 1,1 × 1,1 × 1,0 m | `PrefabParts` neu, Pivot = Boden der Feuerzelle; Breite Mauer 2,00 (Sims 2,16), Höhe 2,00, Tiefe 1,30 + Herdplatte 0,50 | Test „Maße“ (2,16 × 2,00, Öffnung 1,10 × 1,10); Bild fertig_brennt mit 1,80-m-Figur |
| P4 | Kamine ohne 1-m-Feuerraum sind kein Feuerplatz | Kaminöffnung (BShape 12) = Zierkamin, Bausatz rastet dort nicht mehr ein; kamin_1 (Fab) bleibt gesperrt bis AS-Umbau | Test „Zier-Kaminöffnung als Feuerplatz“ |
| P4b | Bau/Welt-QS P2 zu #69 | BlockPlan mit Herdstein unter der Feuerzelle und Abdeckplatte auf dem Schornsteinkopf | Test „Bauplan“ |
| P5 | Bausatz 1×1 mit Bild und Kollision | Feuer (Rost, Scheite, Glut) ×1,8 auf Blockgröße, rastet in Zellmitte ein (Blick aus der Öffnung); ohne Feuerzelle wird der fertige Kamin am Raster ausgerichtet (Zellmitte, 90°) | Test „Einrasten“, „Raster ohne Feuerzelle“; Bilder |
| P6 | Kollision nach Form | fertiger Kamin: je tragendes Teil genau eine gleich große Box, in der Feuerzelle nur der Rost; keine Würfelhülle | Test „Kollision fertiger Kamin“; Bild fertig_kollision |
| P7 | Zug/Wärme mit Test | Draft zählt Schornsteine über Rauchfang, Deckelblock verschließt, Abdeckplatte (Platte) nicht; Wärme unverändert (voll ≤ 2,5 m, 0 ab 7 m, Lagerfeuer 1,5/5 m) | Test „Zug“, „Wärme“ |

## Rauchtest und Tests (nach main 9c8a4a70)
- Ganze Testreihe nach dem main-Merge: 216/217, Fehler war SeatingTest (main stellt Sofas jetzt frei in den Raum) → Seating.SeatOn behoben, Test misst jetzt 0,6 m frei vor dem Sitz.
- Danach `LS_TEST=FireplaceTest,SeatingTest,CraftTest,BuildTest,BlockFormsTest,BlockCatalogTest` → 15/15. FireplaceTest auch mit `rauchfang` (#69) grün.
- Rauchtest `--smoke` (OpenGL, xvfb): Ende 0, alle 10 Prüfzeilen True (Leitern 3/3, Klettern 1,00/0,35 m, Kantenprüfung 0 B, Ducken, Bunker).
Kaminzeile: „Feuerzelle 1 m frei, Rauchfang fehlt im Katalog; Schornstein 2 m zieht, mit Deckel nicht; Bausatz rastet ein; fertiger Kamin 2.16×2.00 m, Öffnung 1.10×1.10 m“.

## S-Feuerstelle (Stellregel)
- Feuer steht immer in genau einer Rasterzelle, Boden = Zellboden, Öffnung zum Raum.
- Fertiger Kamin an der Hauswand: Rückwand ragt 0,3 m in die Wandzelle (bündig, verdeckt), Herdplatte 0,5 m in den Raum.
- Geschlossene Öfen (später) bekommen nur Glut, keinen offenen Feuerplatz.

## Offen
- `rauchfang` vom Block-Designer (#15) – Code nutzt ihn automatisch, Test prüft beide Fälle.
- VFX-Feuer: FireHook-Punkt jetzt Rostmitte ×1,8; Schornsteinaustritt fertig = (0; 2,0; −0,5).
- Restliche P2 aus #12 (Feuerbock, Bogen/Sturz) unverändert.

## Bild-QS Runde 3 (9.12., Kopf siehe PR)
Bilder: `lordsurvival/bilder/M2-29b_kamin_1x1/r3_<fall>/`, alle Kameras ≤ 3 m: nah (1,6 m), seite (1,5 m), oben (steil auf die Flamme, 1,6 m), scheite (0,9 m); fertig_brennt zusätzlich „wand“ (fertiger Kamin bündig an der Hauswand, S-Stellung 0 cm) mit 1,80-m-Figur. Runde 2 liegt in `runde2/`.
- P1 Wabenmuster: Holzkohle-Risse jetzt unterbrochen und ungleich breit (kachelbares Rauschen), keine Schollen-Platten mehr; Textur kachelt auf den vergrößerten Scheiten in echter Größe (UV × 2 / 1,9).
- P2 Ruß: Brennraum auch unten verrußt (0,6 statt 1,0), nach oben 0,1, Decke 0,15; Rückwand kalt bei Tag Median 23 (Ziel 18–30), Scheite 33.
- Maßstab P2: Feuer ×1,9 → Rost 0,95 m.

## Liste P (Leistung, fertiger Kamin ohne VFX-Feuer)
47 Zeichenaufrufe, 3.482 Dreiecke (FireplaceTest misst und meldet). Blockkamin-Einsatz: nur Rost, Scheite, Glut und Ruß-Flächen (≤ 35 Aufrufe). VFX-Feuer laut VfxFire: 4 Flammenkarten, 14 Funken, 64 Rauchpartikel, 2 Lichter ohne Schatten.

## Bild-QS Runde 4 (9.12.)
Bilder: `lordsurvival/bilder/M2-29b_kamin_1x1/r4_<fall>/` (fertig/bloecke × kalt/brennt; nah 1,6 m, seite 1,5 m, oben, scheite 0,9 m). Runde 3 in `runde3/`.
- P1 Rückwand: gemessen im Spielbild `r4_fertig_kalt_nah.jpg`, Ausschnitt x 740–960, y 250–370 (1600 × 900, nur Rückwand): Median 21; Blockkamin `r4_bloecke_kalt_nah.jpg` gleicher Ausschnitt: 20. Restlicht 0,024 je Umgebung.
- P1 kalte Scheite: eigenes Material „Rinde“ (braune Borke mit Längsfurchen, verkohlte Flecken und verkohlte Enden); brennend wechseln sie auf Holzkohle mit Glutrissen (Fireplace.Burning über GlutLicht).
- P1 Maßstabsfigur steht jetzt seitlich vor dem Kamin (x −1,6 m), verdeckt keine Laibung.
