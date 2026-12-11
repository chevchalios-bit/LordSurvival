# QS_CHECK Endgrafik Stufe 2–4 (TA, 11.12.2026)

Branch `claude/project-thread-e1ykng`, Basis main 5cdc01e. Lord 11.12. 20:37 Berlin „Ja“ zum Plan (Licht/Farbe → Himmel/Nebel → Boden → Überwucherung → Gebäude/Nässe → Nachbearbeitung), 20:53 „Gib mal Gas bei der Grafik“ bis 23 Uhr.
Commits: f8fe9a3 (Stufe 2/3), 52fe43d (Stufe 4 Boden, aus ta_vorrat), danach Nachjustierung Stufe 2/3.
Bilder (projektintern, Cloud-Software-Grafik, KEIN Release-Beleg): `lordsurvival/bilder/TA-endgrafik/` (Tafel + Einzelbilder vorher/nachher).

## Z Master-Abgleich je Funktion (Master v19)
| Funktion | Kapitel | Zitat |
|---|---|---|
| AgX-Tonkurve + Farb-LUT (gedeckt, Grün → Gelbgrün, Schatten kühl, Lichter warm) | 04a Kamera und Farbe; Nachtrag M Z2/Z4 | „Natürliche Kontraste und zurückhaltende Farbabstimmung.“ · Z4 „Gedeckte, natürliche Palette … Filmische Tonkurve (AgX), keine knalligen Grüntöne im Gras“ |
| Sonnenfarbe nach Kelvin (3300 K tief → 5600 K hoch) | 04b Tageslicht; Nachtrag M Z1 | „Sonnenstand, Himmelslicht, Wolkendecke und Tageszeit bestimmen Helligkeit, Lichtfarbe und Schattenrichtung gemeinsam.“ · Z1 „warm (etwa 3200–3800 K)“ |
| Kühle Schatten (mehr Himmelslicht, weniger warmer Abprall bei tiefer Sonne) | Nachtrag M Z2 | „Schatten weich, kühl (blau-violett), nie schwarz … (Lichtregel ≥ 35 % bleibt)“ |
| Geschichtete Wolken, warmer Abendhof, Wolken unten orange | 04b Tageslicht; Nachtrag M Z3 | Z3 „Himmel mit großen, geschichteten Wolken, unten orange angestrahlt, oben grau … Kein klarer blauer Himmel als Standard für Abend.“ |
| Nebelschwaden (FogVolume, Rauschdichte, Tal dichter, nah frei) | 04b Wetter; 04a Kamera und Farbe | „Nebel bildet unregelmäßige Schwaden mit räumlicher Tiefe … Keine gleichförmige graue Sichtwand.“ · „Die Spielansicht bleibt bei Bewegung klar.“ |
| Jede Stufe einzeln im Menü | Nachtrag L (Lord 8.12.) | „Alles einstellbar“ (Effekte einzeln in Stufen) |
| Boden Hex-Tiling, weiche Erdflecken, 16 Bodenlagen | 04a Materialien; Nachtrag S10 | „Sichtbare Texturwiederholungen vermeiden.“ · S10 „Bodentexturen dürfen sich nicht sichtbar wiederholen … Übergänge sehr sauber … keine harten Linien.“ |
| Nur Gratis-Assets (8 CC0-Bodenscans) | 04c Asset-Quellen; CLAUDE.md | „Jede Quelle steht mit Lizenz in LIZENZEN.md.“ → docs/LIZENZEN.md „Bodenlagen 8–15“ |

## A Aussehen (Cloud-Vorschau, Software-Grafik)
- Abend 18:54 Gegenlicht: Sonne nicht mehr ausgebrannt, warmer Dunsthof, Schleierwolken sichtbar, Gras olivgrün statt knallgrün. Noch nicht so golden wie zielbild_01: Rest kommt mit Stufe 5 (Bäume/Silhouetten im Gegenlicht) und dem PC-Bild.
- Morgen 06:48: auf der flachen Vorschau-Wiese kaum Schwaden sichtbar (Schwaden sitzen vor allem in Senken unter dem Standort). Beleg im Spiel mit Tal folgt im PC-Lauf.
- Boden: Schrägbild aus 16 m Höhe und Nahbild vorher/nachher (S10-Pflichtbilder), siehe Tafel. EHRLICH: in der Vorschau-Wiese kaum Unterschied; im Höhenbild bleiben vorher wie nachher waagerechte helle/dunkle Bänder (≈ 2–3 m Abstand) sichtbar → nach S10 ein P1-Kandidat, Ursache (Gelände oder Grasreihen) prüfe ich in Runde 2. Stufe 4 bitte noch nicht endfreigeben, nur Stufe 2/3.
- Ehrlich: Software-Grafik in der Cloud zeigt Farbe und Licht ungefähr, nicht 1:1. „Erledigt“ erst mit Release-Bild vom PC.

## G Tests
- Neu `EndgrafikTest` (4 Prüfungen, LS_TEST=EndgrafikTest): Kelvin/Sonnenfarbe, LUT (Grau neutral 0,000, Gras-Sättigung sinkt, R/G steigt, Schatten kühl, Lichter warm, Graurampe monoton, Texelmitten), Menü-Stufen inkl. alter Einstellungsdatei, Schwadendichte (Stufe aus = 0). 4/4 grün.
- Volle Suite: noch nicht gelaufen (Code-QS bitte nach frischem Import, erwartet 259 + 4).

## M Maßstab
Keine Maße geändert.

## P Leistung (Schätzung, Beleg Liste P offen → Tageslauf)
| Teil | Schalter | erwartet GPU |
|---|---|---|
| AgX statt ACES | LS_AUS=agx | +0,02 ms (gemessen 6.12.) |
| Farb-LUT 32³ RGB8 (96 KB VRAM) | LS_AUS=farblut | ≈ 0,01 ms (1 Abfrage im Tonemap-Durchgang) |
| Schleierwolken/Abendhof im Himmelsshader | LS_AUS=wolkenschicht | ≈ 0,02–0,05 ms (nur Himmelspixel, 4 fbm-Oktaven; Radiance 2) |
| Nebelschwaden FogVolume 240×60×240 m, 64×32×64-Rauschtextur (≈ 130 KB) | LS_AUS=schwaden | ≈ 0,05–0,15 ms (1 bzw. 2 Abfragen je Nebelzelle) |
| Boden Hex-Tiling + 16 Lagen | – (Teil Bodenscans) | Vorgänger-Patch: Messung offen; VRAM Bodenstapel 8 → 16 Lagen (+≈ 16 MB BPTC) |
- 0 B je Bild: EndgrafikAnwenden vergleicht nur drei int; Schwaden-Parameter über vorab angelegte StringName.
- Bitte im Tageslauf: Stadt 120 s main gegen Branch-Spitze je 2×, dazu je 1 Lauf mit LS_AUS=schwaden, wolkenschicht, farblut.

## V Vorher/Nachher
Vorher = gleicher Stand mit LS_AUS=agx,wolkenschicht,schwaden (entspricht exakt dem alten Bild, im Code geprüft: alle neuen Zweige hängen an diesen Schaltern). Boden vorher = Stand vor 52fe43d.
7-Days-Vergleich: zielbild_01 Dorf am Abend und optik_7days R1–R8 (projektintern), Bildtafel nennt nur Pfade.

## Offen / nächste Stufe
Stufe 5 Überwucherung (Bäume aus Megascans-Rotbuche auf Lords PC, Unterholz, Birken, Efeu, Gras aus Rissen) mit LOD/Impostoren; Ist-Bilder Release-PC (=dorf,=abend,=wald) im nächsten Tageslauf angemeldet.

## Nachtrag 22:50 Berlin: Ursache Bodenstreifen eingegrenzt
Höhenbild mit LS_AUS=scans (links) gegen Spitze (rechts): `lordsurvival/bilder/TA-endgrafik/r1_streifen_ohne_scans_links.jpg`. Ohne Bodenscans keine Bänder und deutlich mehr Abwechslung (Erdflecken, Grasinseln); mit Scans wird der Boden gleichförmig hell und zeigt die Bänder. Die Bänder kommen also aus dem Scan-Zweig des Geländeshaders (nicht vom Gras, das endet bei 42 m). Runde 2: Scan-Zweig so mischen, dass die Makro-Variation erhalten bleibt, und die Bänder (Hex-Tiling/Mip) beseitigen.

## Runde 2 Boden (22:35 Berlin)
Änderung im Scan-Zweig (terrain.gdshader): Scan wirkt als Detail auf der Makrofarbe (Scan / Lagenmittel × Grundfarbe), 40 % Scan-Eigenton bleiben, Detail flacht 20–90 m ab. Vorher ersetzte der Scan die Grundfarbe ganz.
Bild: `lordsurvival/bilder/TA-endgrafik/r2_boden_links_vorher_rechts_nachher.jpg` (oben Höhe 16 m, unten Nahbild). Bänder aus der Höhe weg, trockene Flecken und Grasinseln wieder da, nah unverändert scharf. Kein SHADER ERROR.
P: +2 Abfragen (oberste Mip, je Lage gleich, im Cache) je Bodenpixel mit Scans, ≈ +0,02–0,04 ms geschätzt; im Tageslauf mit LS_AUS=scans gegenprüfen. Stufe 4 damit zur Prüfung frei.
