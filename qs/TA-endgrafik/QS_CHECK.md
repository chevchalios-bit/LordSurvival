# QS_CHECK Endgrafik Stufe 2/3 (TA, 11.12.2026)

Branch `claude/project-thread-e1ykng`, Basis main 5cdc01e. Lord 11.12. 20:37 Berlin „Ja“ zum Plan (Licht/Farbe → Himmel/Nebel → Boden → Überwucherung → Gebäude/Nässe → Nachbearbeitung), 20:53 „Gib mal Gas bei der Grafik“ bis 23 Uhr.
Commits Stufe 2/3: f8fe9a3, Nachjustierung, 2058239 (Abendhorizont). Stufe 4 Boden (52fe43d, b33016b) auf Wunsch der Ober-QS per Revert (ef99c58, 670bfa0) aus diesem Branch genommen, kein Verlaufsumschreiben; gesichert als Patches in `lordsurvival/ta_vorrat/endgrafik_stufe4_boden/`, kommt als eigener Branch.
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
| Schrift/Logos | 04a; CLAUDE.md (eigene Inhalte) | Keine Schrift, keine Logos, keine fremden Bilder im Spiel; nur Shader/Code. Zielbilder nur als Pfad genannt. |

## A Aussehen (Cloud-Vorschau, Software-Grafik)
- Abend 18:54 Gegenlicht: Sonne nicht mehr ausgebrannt, warmer Dunsthof, Schleierwolken sichtbar, Gras olivgrün statt knallgrün. Noch nicht so golden wie zielbild_01: Rest kommt mit Stufe 5 (Bäume/Silhouetten im Gegenlicht) und dem PC-Bild.
- Morgen 06:48: auf der flachen Vorschau-Wiese kaum Schwaden sichtbar (Schwaden sitzen vor allem in Senken unter dem Standort). Beleg im Spiel mit Tal folgt im PC-Lauf.
- Ehrlich: Software-Grafik in der Cloud zeigt Farbe und Licht ungefähr, nicht 1:1. „Erledigt“ erst mit Release-Bild vom PC.

## G Tests
- Neu `EndgrafikTest` (4 Prüfungen, LS_TEST=EndgrafikTest): Kelvin/Sonnenfarbe, LUT (Grau neutral 0,000, Gras-Sättigung sinkt, R/G steigt, Schatten kühl, Lichter warm, Graurampe monoton, Texelmitten), Menü-Stufen inkl. alter Einstellungsdatei, Schwadendichte (Stufe aus = 0). 4/4 grün.
- Volle Suite: noch nicht gelaufen (Code-QS bitte nach frischem Import, erwartet 259 + 4).

## M Maßstab
Keine Maße, keine Modelle, keine Kollision geändert (nur Licht, Himmel, Nebel, Nachbearbeitung). FogVolume ohne Kollision.

## P Leistung (Schätzung, Beleg Liste P offen → Tageslauf)
| Teil | Schalter | erwartet GPU |
|---|---|---|
| AgX statt ACES | LS_AUS=agx | +0,02 ms (gemessen 6.12.) |
| Farb-LUT 32³ RGB8 (96 KB VRAM) | LS_AUS=farblut | ≈ 0,01 ms (1 Abfrage im Tonemap-Durchgang) |
| Schleierwolken/Abendhof im Himmelsshader | LS_AUS=wolkenschicht | ≈ 0,02–0,05 ms (nur Himmelspixel, 4 fbm-Oktaven; Radiance 2) |
| Nebelschwaden FogVolume 240×60×240 m, 64×32×64-Rauschtextur (≈ 130 KB) | LS_AUS=schwaden | ≈ 0,05–0,15 ms (1 bzw. 2 Abfragen je Nebelzelle) |
- 0 B je Bild: EndgrafikAnwenden vergleicht nur drei int; Schwaden-Parameter über vorab angelegte StringName.
- Bitte im Tageslauf: Stadt 120 s main gegen Branch-Spitze je 2×, dazu je 1 Lauf mit LS_AUS=schwaden, wolkenschicht, farblut.

## V Vorher/Nachher
Vorher = gleicher Stand mit allen vier Schaltern aus (LS_AUS=agx,farblut,wolkenschicht,schwaden bzw. Menü neutral/einfach/aus); NUR dann gleich main (entspricht exakt dem alten Bild, im Code geprüft: alle neuen Zweige hängen an diesen Schaltern; Pixel-Diff gegen main macht die Bild-QS).
7-Days-Vergleich: zielbild_01 Dorf am Abend und optik_7days R1–R8 (projektintern), Bildtafel nennt nur Pfade.

## Offen / nächste Stufe
Stufe 5 Überwucherung (Bäume aus Megascans-Rotbuche auf Lords PC, Unterholz, Birken, Efeu, Gras aus Rissen) mit LOD/Impostoren; Ist-Bilder Release-PC (=dorf,=abend,=wald) im nächsten Tageslauf angemeldet.

## Stufe 4 Boden (getrennt, nicht Teil dieser Abgabe)
Patches: `lordsurvival/ta_vorrat/endgrafik_stufe4_boden/`. Vorschlag: 4a = nur Shader-Änderung R2 (Scan als Detail auf Makrofarbe; behebt die Bänder auch mit den heutigen 8 Lagen, keine neuen Texturen), 4b = 16 Lagen (boden_normal.webp 10,8 → 46,8 MB, VRAM, Ladezeit = Liste-P-Fragen). Bilder S10 (Originale): `bilder/TA-endgrafik/einzeln/r2_boden_*` (hoch vorher/nachher, nah, fern).
