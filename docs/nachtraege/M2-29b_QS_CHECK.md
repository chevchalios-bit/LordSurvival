# QS_CHECK M2-29b – Kamin „Feuer 1×1 Block“ (Folge-PR zu #12)

Auftrag: Lord 9.12. 05:06 „Feuer 1x1 Block, wie in der Vorlage“. Ober-QS-Regel 1–5 (freigegeben 9.12.), Maßstab M-46.
Bilder (Cloud, Forward+/lavapipe, Spiel-Vorschau-Szene): Projektdateien `lordsurvival/bilder/M2-29b_kamin_1x1/` – [Betatest – ungeprüft], nur über Ober-QS.

## Liste P (Prüfpunkte)
| Nr | Regel | Umsetzung | Nachweis |
|---|---|---|---|
| P1 | Feuerplatz = freie Zelle ≥ 1,00 × 1,00 × 1,00 m, keine Kollision darin, Herd bündig | `Fireplace.FireCells`: freie Rasterzelle unter Rauchfang/Schornstein; im Einsatz liegt nur die Feuerkollision (Rost + Scheite, 0,90 × 0,50 × 0,67 m) ganz in der Zelle | FireplaceTest „Feuerzelle“, „Feuer-Kollision in der Zelle“; Bild bloecke_kollision |
| P2 | Blockkamin mit Rauchfang, BShape 12/13 unverändert | Mantel aus beliebigen Blöcken (Rückwand, Wangen), darüber `rauchfang` (Blocks.Find, sobald im #15-Katalog) oder direkt Schornstein (Zelle mit genau einer offenen Seite) | Test „Bauen“, „Bauplan“ (mit und ohne Rauchfang) |
| P3 | Fertiger Kamin 2,0 × 2,0 × 1,4 m, Öffnung 1,1 × 1,1 × 1,0 m | `PrefabParts` neu, Pivot = Boden der Feuerzelle; Breite Mauer 2,00 (Sims 2,16), Höhe 2,00, Tiefe 1,30 + Herdplatte 0,50 | Test „Maße“ (2,16 × 2,00, Öffnung 1,10 × 1,10); Bild fertig_brennt mit 1,80-m-Figur |
| P4 | Kamine ohne 1-m-Feuerraum sind kein Feuerplatz | Kaminöffnung (BShape 12) = Zierkamin, Bausatz rastet dort nicht mehr ein; kamin_1 (Fab) bleibt gesperrt bis AS-Umbau | Test „Zier-Kaminöffnung als Feuerplatz“ |
| P5 | Bausatz 1×1 mit Bild und Kollision | Feuer (Rost, Scheite, Glut) ×1,8 auf Blockgröße, rastet in Zellmitte ein (Blick aus der Öffnung); ohne Feuerzelle wird der fertige Kamin am Raster ausgerichtet (Zellmitte, 90°) | Test „Einrasten“, „Raster ohne Feuerzelle“; Bilder |
| P6 | Kollision nach Form | fertiger Kamin: je tragendes Teil genau eine gleich große Box, in der Feuerzelle nur der Rost; keine Würfelhülle | Test „Kollision fertiger Kamin“; Bild fertig_kollision |
| P7 | Zug/Wärme mit Test | Draft zählt Schornsteine über Rauchfang, Deckel verschließt; Wärme unverändert (voll ≤ 2,5 m, 0 ab 7 m, Lagerfeuer 1,5/5 m) | Test „Zug“, „Wärme“ |

## Rauchtest
`LS_TEST=FireplaceTest,SeatingTest,BlockFormsTest,BlockCatalogTest,CraftTest,BuildTest` → 6 bestanden, 0 fehlgeschlagen (c43a3c79).
Kaminzeile: „Feuerzelle 1 m frei, Rauchfang fehlt im Katalog; Schornstein 2 m zieht, mit Deckel nicht; Bausatz rastet ein; fertiger Kamin 2.16×2.00 m, Öffnung 1.10×1.10 m“.

## S-Feuerstelle (Stellregel)
- Feuer steht immer in genau einer Rasterzelle, Boden = Zellboden, Öffnung zum Raum.
- Fertiger Kamin an der Hauswand: Rückwand ragt 0,3 m in die Wandzelle (bündig, verdeckt), Herdplatte 0,5 m in den Raum.
- Geschlossene Öfen (später) bekommen nur Glut, keinen offenen Feuerplatz.

## Offen
- `rauchfang` vom Block-Designer (#15) – Code nutzt ihn automatisch, Test prüft beide Fälle.
- VFX-Feuer: FireHook-Punkt jetzt Rostmitte ×1,8; Schornsteinaustritt fertig = (0; 2,0; −0,5).
- Restliche P2 aus #12 (Feuerbock, Bogen/Sturz) unverändert.
