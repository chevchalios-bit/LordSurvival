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
| Fallen und Geschütze (Modelle, Animation; Mündungsfeuer/Funken unter VFX) | 0,3 |
| Sondergegner (Leistungsprüfer 7.12.) | 0,2 |
| Gebäudezerstörung (Bruchnetze, Schadensshader) | 0,3 |
| Ragdolls | 0,1 |
| Reserve | 0,2 |

Summe 6,4 ms von 6,99. Die drei Posten vom 7.12. 08:15 (Sondergegner, Zerstörung, Ragdolls) kamen aus der Planung
L8 des Leistungsprüfers dazu; sie zehren die Reserve von 0,4 auf 0,2 ms auf. Gegenfinanziert wird das **ohne
Qualitätsverlust** aus diesen Posten, in dieser Reihenfolge:

| Maßnahme | erwartet | Stand |
| --- | ---: | --- |
| Straßenteil im Geländeshader nur dort rechnen, wo Straße liegt (3 Abtastungen und ~40 ALU je Bodenpixel weniger) | 0,05–0,15 ms | **gebaut** 7.12., Messung offen |
| Schadensshader: Nachbarproben des Ausbruchfelds nur am Kantenfenster (je 5 Rauschwerte + 9 Zellhashes) | 0,05–0,1 ms | **gebaut** 7.12., Messung offen |
| Gras: Fernstufe früher und Horste als Büschel statt Einzelhalme (Vegetation 1,2 → 1,0) | 0,15–0,2 ms | geplant |
| Punktlichter mit Schatten auf die 4 nächsten begrenzen, Rest im Schatten-Atlas mit kleineren Kacheln | 0,2–0,5 ms (nur L8) | geplant, nach der Einzelschaltermessung |
| Volumennebel und SSR in halber Auflösung mit Aufwerten | 0,1–0,2 ms | geplant |


Maßstab ab 7.12. (Lord 07:07, Leistungsprüfer): jede neue Optikstufe gegen Strecke **L8 Hordennacht** (docs/LEISTUNG.md:
Blutmond, ≥ 100 nahe aktive Zombies, Zerstörung, Fallen, Geschütze, Licht, Nebel, Wetter, Gore, VFX, Ragdolls) planen,
nicht gegen die Wildnis. Gemessen p99 ≤ 6,94 ms, 1-%-Low ≥ 144 FPS, längstes Bild. PC-Messungen in ExclusiveFullscreen mit
VSync aus (Vollbild ist sonst auf den 143-Hz-Takt begrenzt). Stand 0.41: GPU Ø 4,87 / p99 5,45 ms → ≈ 1,5 ms Luft.

## PC-Messung Einzeleffekte (7.12., Leistungsprüfer, Blutmond 180 s, 82d031a)

Grafik Hoch: GPU Ø 4,61 ms. Ohne SSIL −0,25, ohne Volumennebel −0,02, ohne Bodenscans −0,48 ms.
Endgrafik-Last (16 Punktlichter mit Würfelschatten): GPU Ø 24,5 ms. Ohne Punktschatten −17,5 ms, ohne Punktlichter −17,9 ms,
ohne SSR −0,26, ohne SSIL −0,62, ohne Nebel −0,06 ms. **Fast die ganze Last sind die Würfelschatten.**
Regel daraus: höchstens 4 Punktlichter mit Schatten (die nächsten), der Rest ohne Schatten. Im Messschalter umgesetzt
(LS_GRAFIK=max,-schattenbegrenzung schaltet wieder alle 16 ein). Größte Posten im Normalfall für die L8-Einsparung:
Bodenscans 0,48 ms, SSIL 0,25 ms.

## PC-Messung SDFGI und AgX (6.12. ~23 Uhr, RTX 4080, 2560×1440, Stand b4aafe3)

| Ansicht | GPU Standard | + SDFGI | + AgX | beide |
|---|---|---|---|---|
| Mittel aus 8 Ansichten (Dorf, Stadt, Wald, Handel …) | 2,24 ms | 2,58 ms | 2,26 ms | 2,59 ms |

- **AgX** (Tonemapping) kostet nichts Messbares (+0,02 ms). Einführung entscheidet die Bildabstimmung (Stufe Post).
- **SDFGI** kostet +0,34 ms GPU (passt ins Budget GI/AO/SSR 0,7), aber **+3,5 bis 5 ms CPU** (3,5–4,6 → 7,5–9,5 ms) und
  +440 MB VRAM. Das CPU-Budget von 6,99 ms je Bild sprengt das allein. Dazu war der Testraum mit SDFGI fast schwarz
  (Mittel 15 von 255 statt 111), weil SDFGI das Fülllicht ersetzt und in wenigen Bildern nicht einschwingt.
  **Entscheidung: SDFGI bleibt aus** (Schalter LS_SDFGI=1 nur zum Messen). Mehrfachlicht weiter über SSIL + Fülllicht;
  später prüfen: VoxelGI/LightmapGI für Innenräume von POIs, SDFGI nur als Ultra-Option mit eigenem Fülllicht-Abgleich.
- Einmalige Stockungen beim Aufnehmen (Laden/Shader-Kompilieren, 100–1100 ms) betreffen den Shader-Vorwärmer (Spiel-Thread).

## Dreiecke je Asset (LOD0 = Nahstufe)

| Asset-Art | LOD0 | Weitere Stufen | Sichtweite |
| --- | --- | --- | --- |
| Waffe in Ich-Perspektive (gleichzeitig montierte Teile; Farbvarianten zählen einmal) | bis 100k (6.12. 16:45, vorher 60k; Glock 21 ≈ 85k) | keine nötig | – |
| davon: unsichtbare Innenteile | dürfen entfallen (kein Qualitätsverlust) | – | – |

Begründung Ich-Waffe: Es ist immer genau ein Netz direkt vor der Kamera, ohne Instanzen. 100k Dreiecke kosten auf der RTX 4080 deutlich unter 0,05 ms (Vertex-Durchsatz im Milliardenbereich je Sekunde), Schatten wirft die Ich-Waffe nur auf den Spieler. Gekürzt wird nach Lords Regel nicht.
Ausnahme MP9N (6.12.): ca. 141k Dreiecke im montierten Zustand, über der 100k-Grenze. Zugelassen, weil die Mehrkosten auf der RTX 4080 unter 0,01 ms liegen und Kürzen nach Lords Regel nur ohne Qualitätsverlust erlaubt ist; Innenteile, die nie sichtbar sind, dürfen trotzdem entfallen.
| Waffe in der Welt (liegend, bei Figuren, Auslage) | wie Ich-Modell | Pflicht: LOD1 ≈ 50 %, LOD2 ≈ 15 % (Import-LOD oder eigene Stufen) | etwa 40 m |
| Möbel, Deko, Kleinteile | nach Vorlage (Megascans) | Import-LOD (meshes/generate_lods) | Möbel 90 m (Piece.Detail) |
| Bäume | nach Vorlage | LOD + Fernbild (Impostor) ab etwa 150 m | Gelände-LOD |
| Zombies | nach Vorlage | VAT mit Fernstufe (ZombieRenderer) | – |

## Zeichenaufrufe

Ziel: höchstens 1500 Zeichenaufrufe je Bild in der dichtesten Ansicht (Stadt, Wald, Horde). Messhilfe: `assets/materials/renderstats.tscn` mit `-- --bilder`, Ergebnis in `tests/results/bilder/renderstats.md`.
Stand 6.12. nach PR #11: Dorf 412, Hauswand 378, Stadtstraße 857, Wald 1242, Wiese 1508.

### Verdeckungs-Culling: Messung am Referenz-PC (6.12. abends, RTX 4080, Treiber 621.24)

Kamerafahrt `occlusion_fahrt.tscn`, 24 Lagen, an und aus im selben Lauf: Bilder pixelgleich (kein Aufploppen), Zeichenaufrufe −10 % (bis −26 %), Objekte −24 %, Dreiecke −15 %.
Zeit: GPU 0,50 → 0,45 ms (−0,06 ms), CPU 0,25 → 0,45 ms (+0,2 ms). Netto kein Gewinn, auf der CPU ein Verlust. **Entscheidung: Culling bleibt aus** (Projekteinstellung, `LS_OCC=1` zum Nachmessen).
Neu messen, sobald dichte Städte mit Innenräumen und Horden stehen; dort kann sich das Verhältnis drehen.
Die Messhilfe `renderstats.tscn` ordnete Werte beim Fund der Bilddatei zu und lag dadurch um eine Ansicht daneben. Seit diesem Stand: Zuordnung über die Schreibzeit des Bildes, Zeiten als Median über 30 Bilder, letztes Bild beim Beenden erfasst.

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
