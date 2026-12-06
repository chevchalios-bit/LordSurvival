# Optik-Budgets (Technical Artist)

Verbindlich nach Master v18: 143 echte FPS bei 1440p mit 600 Zombies auf dem Referenz-PC (RTX 4080), also etwa 6,99 ms je Bild, ohne Upscaling und Frame Generation.
Lords Vorgabe vom 6.12. 15:28 gilt für alle Assets: Polygone werden nur ohne sichtbaren Qualitätsverlust reduziert und nur als allerletztes Mittel. Vorher kommen LODs, Culling, Instancing und Sichtweiten.
Die QS prüft gegen diese Tabelle. Änderungen nur durch den Technical Artist, mit Datum.

## GPU-Zeit je Bereich (ms, Referenz-PC, 1440p)

| Bereich | Budget |
| --- | ---: |
| Gelände und Blöcke | 1,2 |
| Vegetation (Bäume, Gras, Büsche) | 1,2 |
| Zombies (600) | 0,7 |
| Schatten | 0,9 |
| GI, AO, SSR | 0,7 |
| Himmel, Nebel, Wetter | 0,5 |
| VFX (Blut, Partikel, Decals) | 0,8 |
| Nachbearbeitung | 0,3 |
| Reserve | 0,7 |

## Dreiecke je Asset (LOD0 = Nahstufe)

| Asset-Art | LOD0 | Weitere Stufen | Sichtweite |
| --- | --- | --- | --- |
| Waffe in Ich-Perspektive (gleichzeitig montierte Teile; Farbvarianten zählen einmal) | bis 100k (6.12. 16:45, vorher 60k; Glock 21 ≈ 85k) | keine nötig | – |
| davon: unsichtbare Innenteile | dürfen entfallen (kein Qualitätsverlust) | – | – |

Begründung Ich-Waffe: Es ist immer genau ein Netz direkt vor der Kamera, ohne Instanzen. 100k Dreiecke kosten auf der RTX 4080 deutlich unter 0,05 ms (Vertex-Durchsatz im Milliardenbereich je Sekunde), Schatten wirft die Ich-Waffe nur auf den Spieler. Gekürzt wird nach Lords Regel nicht.
| Waffe in der Welt (liegend, bei Figuren, Auslage) | wie Ich-Modell | Pflicht: LOD1 ≈ 50 %, LOD2 ≈ 15 % (Import-LOD oder eigene Stufen) | etwa 40 m |
| Möbel, Deko, Kleinteile | nach Vorlage (Megascans) | Import-LOD (meshes/generate_lods) | Möbel 90 m (Piece.Detail) |
| Bäume | nach Vorlage | LOD + Fernbild (Impostor) ab etwa 150 m | Gelände-LOD |
| Zombies | nach Vorlage | VAT mit Fernstufe (ZombieRenderer) | – |

## Zeichenaufrufe

Ziel: höchstens 1500 Zeichenaufrufe je Bild in der dichtesten Ansicht (Stadt, Wald, Horde). Messhilfe: `assets/materials/renderstats.tscn` mit `-- --bilder`, Ergebnis in `tests/results/bilder/renderstats.md`.
Stand 6.12. nach PR #11: Dorf 412, Hauswand 378, Stadtstraße 857, Wald 1242, Wiese 1508.

## Farbvorgabe Zombies und Figuren (6.12., einheitliche Optik, Referenz Buchenwald-Look)

Realistisch und gedämpft, keine Fantasiefarben, nichts leuchtet. Werte in sRGB, Sättigung (HSV) höchstens wie angegeben.

| Bereich | Bereich der Farben | Sättigung max. | Hinweise |
| --- | --- | --- | --- |
| Haut | blass graubeige bis fahl gelblich-grau (#b9ab9a … #8c8273), dunkle Haut entsprechend entsättigt (#6e5a4c … #4a3c33) | 25 % | Totenflecken grauviolett nur in Mulden und unten (#6b5a66, max. 20 % Fläche); kein Minzgrün, kein Blaugrau |
| Adern/Verfärbung | grauviolett bis olivgrau (#5d5560, #5f5d4a) | 20 % | dünn, nur als Detail |
| Wunden frisch | tiefrot bis rotbraun (#6e1a12 … #4a0f0a), feucht (Rauheit 0,2–0,35) | 75 % | keine Orange- oder Türkistöne, keine Emission |
| Wunden alt/verkrustet | schwarzbraun (#2a1510 … #3b1f16), matt | 50 % | |
| Haare | natürlich: schwarz, dunkel- bis mittelbraun, dunkelblond, grau (#1c1714 … #8a7a63, grau #8d8a84) | 35 % | verfilzt und schmutzig, kein Rosa, Blau, Grün |
| Kleidung | Bestand bleibt, durch Schmutz und Blut eintrüben (Multiplikator 0,75–0,9) | 45 % | |
