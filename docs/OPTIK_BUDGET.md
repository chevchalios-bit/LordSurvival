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
| Waffe in Ich-Perspektive (mit Anbauteilen) | bis 60k (6.12., QS B22) | keine nötig | – |
| Waffe in der Welt (liegend, bei Figuren, Auslage) | wie Ich-Modell | Pflicht: LOD1 ≈ 50 %, LOD2 ≈ 15 % (Import-LOD oder eigene Stufen) | etwa 40 m |
| Möbel, Deko, Kleinteile | nach Vorlage (Megascans) | Import-LOD (meshes/generate_lods) | Möbel 90 m (Piece.Detail) |
| Bäume | nach Vorlage | LOD + Fernbild (Impostor) ab etwa 150 m | Gelände-LOD |
| Zombies | nach Vorlage | VAT mit Fernstufe (ZombieRenderer) | – |

## Zeichenaufrufe

Ziel: höchstens 1500 Zeichenaufrufe je Bild in der dichtesten Ansicht (Stadt, Wald, Horde). Messhilfe: `assets/materials/renderstats.tscn` mit `-- --bilder`, Ergebnis in `tests/results/bilder/renderstats.md`.
Stand 6.12. nach PR #11: Dorf 412, Hauswand 378, Stadtstraße 857, Wald 1242, Wiese 1508.
