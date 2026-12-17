# QS Optiklauf 17.12. (Master v19 Kap. 13d / 04d)

**Kurz:** 367 Tests, 352 grün, 15 rot. Stärkste Funde: helle Linie über Beton/Stahlbeton, Glas-Randschmutz auf ganzer Scheibe, hängende Hallenleuchte in allen Zuständen gleich, Werkbank kein Container, Beton-Sockel 27-fach schwerer.

Stand: lokaler Lauf-Branch `lauf/buendel-1712` (nie gepusht) = `8314e62e1` + BB2 `63bf48b6c` + BB3 `d5ab93f9d` + BB1-Vormerkungen (704 Teile neu, 3977 geändert). Die Muster Fenster/Wandset nur temporär im Lauf-Stand, nicht im Index.
Bilder aus dem echten Fenster (Vulkan/Forward+, **Debug**-Editorbinär) mit `spiel_vorschau` und einer lokalen Aufbauklasse. Vergleichsszene: eigene Klinker-/Betonwand auf Wiese, **nicht** das Musterhaus.
Tafeln: `docs/qs/bilder_lauf_1712/bb1|bb2|bb3/`.

## A / G: Import, Build, Tests
- Import headless, einfädig: Exit 0, 29 min, Spitze 1,84 GB RAM, I: danach 38 GB frei.
- `dotnet build` Debug: 0 Fehler, 27 Warnungen.
- Ladefehler: Import 7830 ERROR-Zeilen (überwiegend "Unrecognized UID"/"Can't find file uid://" und 483x `f.is_null()`), Testlauf 9874 UID-Meldungen. Godot fällt auf den Textpfad zurück; in den Renderläufen keine Ausnahmen.
- **Volle Suite:** von meiner Wache nach 2400 s beendet (der JPEG-Metadatentest allein dauerte 999 s), also ohne Summenzeile: 338 Ergebnisse, **326 bestanden, 12 rot**. Die nicht mehr erreichten Gruppen liefen einzeln nach (unten).
- Nachlauf `NeueBloeckeTest, ContainerBloeckeTest, GeneratorMatsTest, EndgrafikTest`: 55 bestanden, **3 rot**. Zusammen ohne Doppelte **367 Tests: 352 bestanden, 15 rot** (Nacht 349/365).

| Roter Test (Voll-Lauf) | Ursache, soweit belegt |
|---|---|
| PNG-Chunks | `cICP/eXIf/oFFs` in neuen Texturen unter `neue_bloecke` (Meldung des Tests) |
| JPEG-Metadaten | `APP2 (ICC)` in eingebetteten Bildern neuer GLB (Meldung des Tests) |
| WandBruch 3x | `Math.Clamp` mit Untergrenze 4,005 über Obergrenze 4; Kandidaten `WandBruch.cs:245/281`, Zeile nicht belegt. Kein Kulturfehler (Komma ist nur die deutsche Ausgabe) |
| POI-Editor 2x | `docs/poi_plaene` und `scenes/poi_editor.tscn` fehlen in diesem Stand |
| POIs aus Blöcken, Alte Welten | Höhen-Hash ls-gen-2.5/3.0 (und 1.9/2.0-Probe) weicht ab; Ursache nicht untersucht |
| Motorrad, Quad | Probe meldet fehlendes "Aufsteigen (E über Eingabe)"; nicht untersucht |
| Nahkampf | Axt/Machete laut Test aus dem Bild; nicht untersucht |


| Roter Test (Nachlauf) | Ursache, soweit belegt |
|---|---|
| Neue Blöcke: Maße | 325 Befunde (Nacht 3665); Beispiele: zerstörte Geländer messen deutlich kleiner als der Index |
| Neue Blöcke: Lampen | `hallenleuchte_emaille` (Zustände) und `kaefigleuchte` ohne Marker `ls_light` |
| Container-Blöcke | `werkbank_rostig` (4 Zustände) nicht als Container angemeldet |

Die zwölf aus dem Voll-Lauf waren laut `QS_LAUF_1612.md` schon in der Nacht rot (gleiche Gruppen). Ob sie auf `main` rot sind, ist nicht geprüft.

## Noten je Familie (nur nach Spielbild)
Schulnote 1-6 (1 sehr gut) und 1-10 (10 sehr gut).

### BB1
| Familie | Note | 1-10 | Befund |
|---|---|---|---|
| Fenster-Muster (PVC weiß/braun/anthrazit, Holz, Gardine) | 2- | 7 | Deutlich mehr Charakter und Farben, bei 20/50 m nicht mehr grellweiß. Braun/Anthrazit und Gardine mit Aufkleber gut. Nah: Spinnweben in den Ecken lesen sich wie weiße Risse, Fensterbank stark gefleckt. 50 m: geht im Klinker fast auf. |
| Alter Glas-Shader, Randschmutz | 4 | 4 | **Ja, liegt auf der ganzen Scheibe:** bei "verschmutzt" senkrechte Streifen und Schleier über die volle Fläche (sieht nach gestreckten Randpixeln aus). |
| Schmutzfahnen auf Klinker | 3 | 6 | Im Muster sichtbar, aber dezent; ALT hat keine. |
| Wandset Holz (Muster) | 4 | 4 | Nah wirkt die Maserung quer gestreckt; heil wiederholt sich je 1 m (Nagelreihen), verwittert hat je Block die gleichen Rechtecklöcher, zerstört die gleichen Streben. 3x10 aus 20 m: braun mit Brettern, Sockelreihe wie ein grauer Zackenstreifen. |
| Wandset Wellblech (Muster) | 3- | 5 | Heil ruhig und gut; Rost und Löcher wiederholen sich je Block, bei zerstört heller Spalt zwischen den Reihen. |
| Beton (neuer Shader, neue Modelle) | 4- | 4 | **Hauptfehler: helle waagerechte Linie in rund 1 m Höhe über die ganze Wand** (liest sich wie ein Kreidestrich; nah, 5 m, Bruch). Sonst Ausbrüche klar besser als ALT (keine frei schwebenden Eisen mehr); Risse wirken gezeichnet. |
| Stahlbeton | 4 | 4 | Schalfugen und unregelmäßige Anker mit Rostfahnen besser als ALT, aber dieselbe helle Linie. Bewehrung bei zerstört gitterartig und je Block gleich. |
| Blende Stahl | 3- | 5 | Jetzt Oberfläche mit Streifen, weiter eine flache Platte; verwittert kaum anders. |
| Dachrinne | 3 | 5 | Kaum Unterschied zum Nachtstand (bei halbem Dreiecksaufwand); Schäden auf Abstand unsichtbar, "rund groß" wirkt wie ein halbes Fass. |
| Glasvordach | 2- | 7 | Glas durchsichtig, kräftige Konsolen: klar besser als die weiße Wanne der Nacht und besser als das ursprüngliche `glasstahl` (dünne Stäbe). |

Prüfpunkte Beton (`QS_PRIO_A.md`): Fugen und Anker sichtbar (ja), Sockel auf 2 m erhöhtem Gelände nur am Wandfuß (richtig, ALT wie NEU), 20/50 m ALT und NEU fast gleich, Flimmern **nicht geprüft** (Standbilder), Bruch siehe oben.

### BB2
| Familie | Note | 1-10 | Befund |
|---|---|---|---|
| Rolltor 4x3 | 3 | 5 | Feine Lamellen und Kasten gut, zerstört/halboffen gut; sehr dunkel, Rost als wiederholte runde Flecken, aus 20 m dunkles Rechteck (ALT gemusterter). |
| Rolltorkasten | 3+ | 6 | Zerstört 5x1 hat jetzt ein klares Loch; 4x1 über 4x3 ohne offenen Spalt, dunkles Band darunter bleibt. |
| Stahltür Lager | 4 | 4 | In der Öffnung fast schwarzblau, orange Rost auch bei heil; heller Schwellenstein steht noch vor; zerstört nur gekipptes Blatt. |
| Schrottzaun | 2- | 7 | Guter Charakter; 2-m-Raster wiederholt sich identisch. |
| Bunkertüren/-tore | 3- | 5 | Sicherheitstür und 3x3 mit Warnstreifen gut; Doppeltür-Nieten flache schwarze Punkte, Tor 3x2 sehr dunkel. |
| Panzerschott | 3- | 5 | Zerstört jetzt verbogen mit Spalt; Nieten nah weiter flache schwarze Scheiben. |

### BB3
| Familie | Note | 1-10 | Befund |
|---|---|---|---|
| Werkbank rostig | 3- | 5 | Alle 4 Zustände texturiert (ALT weiß ohne Textur), aber nur ein dünner Tisch, Zustände kaum unterscheidbar. |
| Wuchtmaschine Rot | 2 | 8 | Gut, Zustände lesbar. |
| Montiermaschine | 2- | 7 | Gut; heil/verwittert/beschädigt sehr ähnlich. |
| Ölfass-Regal | 3+ | 6 | Gut erkennbar, flaches grelles Blau, verwittert gleich heil, Löcher wie ausgestanzt. Im Index Container (8 Plätze, `werkstatt_oel`); **Öffnen im Spiel nicht betätigt**. |
| Elektroherd | 2- | 7 | Textur geladen (2048, im Log), heil gut; Zustände nur Randrost. |
| Hallenleuchte hängend | 5 | 3 | Alle 4 Zustände identisch. |
| Hallenleuchte Emaille | 3- | 5 | Jetzt ein Modell über alle Zustände (Nacht: heil war ein anderes), Zustände unterscheiden sich wenig. |

## P: Leistung
Dreiecke Stufe 0 (aus den GLB gezählt):

| Teil | vorher | neu |
|---|---|---|
| Dachrinne halbrund voll 1x1 | 11328 (Nacht) | 4808 |
| Dachrinne halbrund verwittert | 9170 | 4322 |
| Dachrinne rund groß | 11548 | 3924 |
| Blende Stahl 3x1 | 1332 | 1376 |
| Glasvordach 3x1 | 1364 | 1846 |
| Beton Sockel 1x1 | 36 | **989** |
| Beton beschädigt 1x1 | 852 | **2788** |
| Stahlbeton Sockel 1x1 | 352 | **1229** |
| Fenster PVC / Holz (Muster) | 816 / 860 | 696 / 856 (v2 1194) |

Beton-Sockel ist rund 27-mal so schwer wie vorher und kommt in jeder Wand oft vor. Schwere Einzelteile: Bunkertor 3x3 45624, Panzerschott 18996, Wuchtmaschine 17944, Rolltor verwittert 14560.

Frametime: **Debug**-Editorbinär (kein Release, nur Vergleich alt/neu), 2560x1440 exklusiv, VSync aus, 6 s je Szene auf leerer Wiese. Keine Aussage zur Hordennacht.

| Szene | Mittel ms alt / neu | p99 ms alt / neu | Zeichenaufrufe alt / neu |
|---|---|---|---|
| Beton-Wand 6x3 | 2,61 / 2,61 | 3,00 / 3,00 | 64 / 68 |
| Stahlbeton-Wand 6x3 | 3,83 / 3,69 | 4,08 / 3,97 | 188 / 149 |
| Klinkerwand mit Fenstern (alt / Muster) | 2,64 / 2,67 | 3,02 / 2,98 | 190 / **435** |
| 40 Dachrinnen (Nacht / neu) | 2,27 / 2,26 | 3,04 / 2,63 | 102 / 90 |

Kein Bild über 13,99 ms. Die Fenster-Muster brauchen gut doppelt so viele Zeichenaufrufe (mehr Flächen und Decals) und zeigten 5 B Speicher je Bild (sonst 0).

## V / M: Vorher-Nachher und Master
- ALT/NEU steht auf den Tafeln, wo es ein Alt gibt. ALT-Beton mit den alten Shadern (`5c4ec3469~1`) gerendert.
- Master v19 Kap. 04d (Bruch, Materialien) und 13d (Leistung).

## Nicht gemacht
FPS im Release, 7-Days-Vergleich, Rauchtest `--smoke`, Flimmern in Bewegung, Musterhaus als Szene, Container öffnen, Funktionsproben (Türen/Tore bewegen), Vergleich der roten Tests mit `main`.
