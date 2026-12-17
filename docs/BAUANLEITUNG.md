# Bauanleitung POIs aus Blöcken (für alle Bau-Threads)

> **Vorlage ab 10.12.:** Lord hat das Musterhaus abgenommen. Bausteine, Fallen und Abgabeform stehen in MUSTERHAUS_VORLAGE.md (gilt zusätzlich, bei Widerspruch gilt das Musterhaus).

Leitung: Häuser-Thread „Häuser und POIs aus Baublöcken bauen“ (PR #18, Branch claude/project-thread-g9tovz). Grundlage ist der Code von #18 auf main. Ausführlich steht alles in docs/POI.md.

## 1. Grundregeln (Lord)
- Alles besteht aus herstellbaren Katalogblöcken (`Blocks.Find("schlüssel")`). Es gibt keine fertigen Modelle. Möbel und Requisiten werden aus Teilen gebaut.
- Vorbild ist 7 Days, nur realistischer. Nichts wird nachgebaut. Referenzen (nur projektintern): lordsurvival/referenz/optik_7days/, optik_ziel/ (Z1–Z33) und Lords Gebäudebilder vom 8.12. „Muss nicht exakt so aussehen, aber nach diesen Vorbildern.“
- Keine Schuhkartons: gegliederter Grundriss, Anbauten, Vordach oder Veranda, Dachüberstand, Schornstein, Fenster mit Rahmen und Glas. Das ist Master 01d.
- Jede Art hat 3 Zustände. Intakt heißt fluchtartig verlassen: umgekippte Möbel, Kleidung, Papiere, Taschen, offene Schränke. Zerstört heißt Wandlöcher, eingebrochene Dach- und Deckenstücke und Schutt. Ruine heißt Mauerreste. Nach dem Zustand läuft `Settle`, damit nichts schwebt. Gut erhaltene Gebäude verlieren dabei 0 Zellen.

## 2. Raster und Maße (MASSSTAB 3.2, Master 04f)
- Das Raster ist 1 m. Ein Geschoss hat 3 Zellen. Außenwände sind `q_r8_r8_m2` (¼ m, auf der Zellmitte), Ecken `wv_em_4`, T-Stöße `wv_t_4`.
- Öffnungen bestehen nur aus ganzen Blöcken:

  | Öffnung | Größe |
  |---|---|
  | Tür | 1 × 2 |
  | Doppeltür | 2 × 2 |
  | Fenster | 1 × 1, Brüstung 1,0 m, Sturz 2,0 m, `sf_k_m` und Glas |
  | Luke | 1 × 1 |
  | Tor | 3 × 3 bis 5 × 3 |

  Teilblock-Stürze gibt es nicht.
- Vordächer und Veranden haben am Rand mindestens 2,20 m lichte Höhe. Geländer sind 0,95–1,0 m hoch (`gl_5_8_m`).
- Treppen: Außenstufen `trf_2_4`/`trf_2_0`, Stufenhöhe 0,25 m. Vor jeder Tür, deren Sockel höher als 0,35 m ist, steht eine Treppe.

## 3. Sockel und Gelände (Nachtrag H)
- Es gibt keine Grundplatte. Der Sockel schließt bündig mit der Fassade ab (`TrimPlinth`). Das Gelände läuft bis an den Sockel, wofür `PadBuildings` sorgt (Fußboden −0,3 m).
- Ebene Flächen werden nur gezielt angelegt: Zufahrt, Hof, Parkplatz oder Vorplatz der Tankstelle. Vor Toren liegt eine flache Rampe, kein Plattenrand.

## 4. Wem gehört was (keine Überschneidung)
| Datei | Besitzer |
|---|---|
| `game/src/World/Poi/<Art>.cs` (eine Datei je Gebäudeart, `static void Design(WorldGen w, Building b, PoiBlocks.Plan p, Rng r)`) | der jeweilige Bau-Thread |
| `game/src/Tests/Poi<Art>Test.cs` | der jeweilige Bau-Thread |
| `PoiBlocks.cs` (gemeinsame Bausteine: Wände, Dach, Sockel, Treppen, Zustände, Build), `PoiFurniture.cs`, `PoiPlan.cs` | Häuser-Thread. Wer einen neuen gemeinsamen Baustein braucht, meldet ihn an, ich baue ihn ein. |
| `WorldGen.cs`, `BuildingKind`, wo und wie oft eine Art vorkommt | Welt-Designer. Neue Art vorher anmelden. |
| Anordnung im Ort, Zäune, Hecken, Zufahrten | Stadtplaner |
| Neue Katalogformen | Block-Designer |
| Materialien und Licht | TA |
| `Main.cs` und Merge | Spiel-Thread |

- Registrieren: eine Zeile in `PoiBlocks.Handles` und eine in der Verteilung (`switch` nach Art). Diese beiden Zeilen trage ich ein, nicht ihr.
- Generatorversion: ls-gen-3.0 ist eingefroren (Ober-QS 8.12.). Neue Arten kommen gesammelt in ls-gen-3.1, mit Test „alte Welten bit-gleich“ für 3.0. Die Versionsnummer vergebe ich.

## 5. Pflicht-Prüfpunkte je Abgabe
1. Eigener Test: Katalogschlüssel vorhanden, keine Durchsicht (Außenhülle geschlossen bis auf Öffnungen), Öffnungen aus ganzen Blöcken, Statik intakt mit 0 verlorenen Zellen, Fluchtspuren bei Intakt, jede Art ist gegliedert (kein Quader).
2. Ganze Testreihe grün, Kapitel im Commit (Master v18 …).
3. Bilder aus der TA-Vorschau (`LordSurvival.World.PoiVorschau`, `LS_POI=Art:Zustand[:Seed]`):
   - je Art 3 Seeds und 3 Zustände;
   - Nahbilder bis 8 m je Fassade;
   - Innenbilder aus der Türlaibung;
   - in jedem Bild die Maßstabsfigur 1,80 m;
   - eine Übersicht im Gelände (zeigt, dass es keine Grundplatte gibt).
4. QS_CHECK.md im Bildordner mit:
   - Liste M (Maße);
   - Liste P (Draw Calls und Dreiecke, aus der Vorschau-Ausgabe);
   - Abarbeitung der Befunde;
   - Abschnitt „Master-Abgleich“ (01d, 04d, 04f, Nachträge).
5. Meldeweg: Bild-QS, Bau/Welt-QS, Maßstab-Wächter und Code-QS. Die Endfreigabe gibt die Ober-QS. Keine Bilder direkt an Lord.
6. Token sparen: rendert nur die nötigen Bildsätze. Ein Bildsatz dauert etwa 10 min.

## 6. Arbeitsteilung (Koordinator, 8.12.)
1. Bauernhof, Scheune, Schuppen
2. Laden, Werkstatt, Raststätte
3. Großbauten: Polizei, Gefängnis, Krankenhaus, Schule, Militär, Bunker (Hochhäuser erst viel später). Gemeinsame Bausteine für mehrere Geschosse, Treppenhäuser und Flachdächer stimmt dieser Thread zuerst mit mir ab.
Häuser-Thread: Wohnhaus, Hütte, Tankstelle, Obergeschoss und Gauben, Leitung.

## 7. Haustechnik an und auf Gebäuden (Lord 9.12. 10:49, gilt für alle POIs)
Jedes Gebäude bekommt Haustechnik wie im 7-Days-Vorbild, sinnvoll verteilt und je Haus anders (Auswahl, Anzahl und Lage aus dem Zufallsstrom des Hauses, ab ls-gen-3.1):
- **Dachrinnen und Fallrohre** an jeder Traufe, die Fallrohre an Hausecken bis zum Boden. Sie enden auf Bodenhöhe (≤ 2 cm, Nachtrag S) oder in einer Regentonne. Dabei gilt die Lückenregel S-Anschluss: Rinne geht in Fallrohr über, keine offenen Enden.
- **Klimaanlagen**: Außengeräte am Boden auf Konsole oder an der Wand unter einem Fenster (Wohnhaus 0–2, Gewerbe 1–4, Großbau auf dem Flachdach in Gruppen). Kondensatleitung zum Boden.
- **Blitzableiter** auf First oder Flachdach, Ableitung an der Fassade bis zum Boden (vor allem Großbauten, Scheunen, Kirchen).
- **Solarpanele** auf Süddachflächen bzw. auf Flachdächern aufgeständert, nicht auf jedem Haus (etwa jedes 4.), dazu teils beschädigt oder verschoben.
- **Kleine Windräder** auf Höfen und Einzelhäusern im Außenbereich auf eigenem Mast mit Fundament, nicht in dichten Orten.
- Dazu passend: Satellitenschüsseln, Antennen, Lüftungshauben, Schornsteinaufsätze, Außenleuchten, Hausnummern, Stromzähler- und Gasanschlusskästen, Außenwasserhahn.
Regeln: Alles steht fest an Wand, Dach oder Boden, nichts schwebt. Maße nach MASSSTAB (Figur 1,80 m). Kollision nach Form (Teile unter 30 cm ohne Kollision). Zustände: zerstört bzw. völlig zerstört mit abgerissener Rinne, schiefem Panel oder umgestürztem Windrad. Die Modelle sucht und liefert der Asset-Verteiler. Bis sie da sind, wird nichts nachgebaut. Das Musterhaus bekommt die Teile als Erstes.

## 8. Grundriss passt zum Haus (Lord 9.12. 14:28, feste Regel, Ober-QS Liste S-Stellung/Grundriss)
„Die Räume sollten sich ans Haus anpassen oder anders herum, sodass es immer Sinn ergibt.“
- Jedes Geschoss hat einen Grundriss, den es in einem echten Haus dieser Art und Größe so gibt. Passt kein sinnvoller Grundriss hinein, wird das Haus größer oder die Treppe wird verlegt, die Räume werden nicht verbogen.
- Ein Wohnhaus ab etwa 8 × 10 m mit Obergeschoss hat oben mindestens zwei Schlafzimmer (Eltern, Kind), ein Bad und einen Flur. Ein großer Einraum im Obergeschoss ist P1.
- Jeder Wohnraum ist über Flur oder Diele erreichbar. Kein Schlafzimmer und kein Bad ist ein Durchgangszimmer. Die Küche liegt beim Ess- oder Wohnbereich, das Bad über oder neben Wasserräumen.
- Mindestgrößen (Richtwert, P2 bei Abweichung): Schlafzimmer ≥ 3 × 3 m, Kinderzimmer ≥ 2,5 × 3 m, Bad ≥ 2 × 2,5 m, Flur ≥ 1 m breit (am Treppenaustritt ≥ 1 m frei).
- Fenster: jedes Wohn- oder Schlafzimmer hat mindestens ein Fenster. Kein Fenster sitzt auf einer Innenwandlinie.
- Jede Tür öffnet in einen Raum, der zu ihr passt, und ist von beiden Seiten frei erreichbar. Die Möbel werden danach gestellt (§ S-Stellung).
- Vorbild ist das Musterhaus. OG: vorn rechts Flur mit Treppe, Querflur zum Bad (vorn links) und zum Elternschlafzimmer (hinten links), Kinderzimmer hinten rechts. Jedes Zimmer hat eine eigene Tür.
- Pflicht in jeder Abgabe: Grundrissbild je Geschoss von oben (Schnitt) mit Raumnamen und Türen im QS_CHECK.

## 9. Möbel im Blockraster (Lord 9.12. 14:30, feste Regel)
Möbel folgen dem 7-Days-Blockraster (Tabelle docs/MOEBEL_RASTER.md): Doppelbett 2×2 Blöcke wie im Original (Lord 14:43), Stuhl 1×1, Tisch 1×1 oder 1×3 (je nach Tisch), ebenso Badewanne, Schränke, Sessel, Theken – alles nach Vorbild. Jedes Möbel belegt ganze Blockzellen und steht in ihnen; QS_CHECK enthält eine Tabelle Möbel → Zellen (B×T in Blöcken). Modelle, die nicht ins Raster passen, werden skaliert oder ersetzt (Asset-Verteiler/Maßstab).

## 10. 7-Days-Auswertung als Richtwert (Lord 9.12. 16:14)
lordsurvival/poi/referenz_7days/AUSWERTUNG_7DAYS_POIS.md (67 POIs): Raumgrößen, Möbelanteil an Wänden, Deko je Raum, Ladenaufbau usw. sind Richtwerte – „gerne etwas mehr oder weniger“. Entscheidend ist, dass Gestaltung und Aufbau sich stark ans Vorbild halten. Nichts kopieren.

## 11. Geschosshöhe (Lord 9.12. 16:16, Nachtrag S13, MASSSTAB 3.6)
- Regelfall: Geschoss = 4 Blöcke (3 Blöcke lichte Höhe + 1 Block Decke für Balken, Lampen, Leitungen). Darf je Haus variieren (4–5) und muss zum Stil passen (Altbau/Villa höher, schlichtes Siedlungshaus niedriger). Gilt genauso für Läden, Höfe, Großbauten – jeweils nach Art und Stil des Vorbilds, Decke im Blockraster.
- P1: Wohnraum < 3 Blöcke licht, Treppe passt nicht zur Geschosshöhe, unstimmige Geschosse im selben Haus, Höhe passt nicht zum Stil.
- Treppe: gerader Lauf 1:1 über so viele Zellen wie Geschosshöhe, oder U-Lauf mit Podest (Musterhaus: 2 + 2, Podest auf 2 m), oder Wendel. Treppenloch über Laufzellen „lichte Höhe − 1“ bis letzte (≥ 2,0 m Kopfhöhe über jeder Stufe). Brüstung 0,9–1,0 an allen offenen Lochseiten. Antritt und Austritt nie gegen eine Wand.

## 12. Anbauten verdecken keine Öffnungen (Lord 10.12. 07:45, feste Regel)
Kamine, Schornsteine, Anbauten, Holzstapel, Haustechnik und alles andere außen am Haus dürfen Fenster, Türen, Läden oder sonstige Öffnungen weder überlagern noch verdecken. Mindestens 1 Block Abstand seitlich zur Öffnung (Ladenzone frei), vor der Öffnung auf deren Höhe nichts. Gilt für jedes Geschoss und jede Seite. QS: Rückansicht/Seitenansichten aller Fassaden mit Kamin/Anbau in jeder Abgabe; Verstoß = P1. Geplant: automatische Prüfung (Zelle vor und neben jeder Außenöffnung frei von Wand/Ecke/Props).
Bekannter Fall: Musterhaus Rückgiebel (Schornstein x3–4 neben Fenster x2 EG/OG, Ziegelwange x5 neben Gartentür x6). Korrektur zurückgestellt (Token-Stopp 10.12.): Öffnungen auf x1/x7 schieben.

## 13. Variantenmuster für Zustandsblöcke (Koordinator 17.12., Master v19 Kap. 13d)
Sieht ein Zustandsblock (z. B. beschädigter Putz) in langen Wänden gleich aus, bekommt er **4 GLB-Varianten `_a` bis `_d`** mit anderem Ausbruchmuster, alle unter **einer ID**.
- Index-Eintrag (neue_bloecke.json / zugaenge_*.json): optionales Feld `"varianten": [Pfad, ...]`, Namensschema `<id>_a.glb` bis `<id>_d.glb`. `pfad` bleibt Pflichtfeld (Hauptdatei, inhaltlich Variante a). Ohne Feld ändert sich nichts.
- Lader: `DekoModelle.PlaceId/Place` wählt beim Platzieren die Variante per Welt-Hash der Zellposition (`WandsetStein.VariantenIndex`, gleiche Hash-Methode wie die Klinker-Steinwahl). Kein Zufall, kein Zustand, nichts je Bild. Cache nach Pfad. Fehlen die Varianten-GLB im Projekt, bleibt der Hauptpfad.
- Generator: `tools/blockbau/varianten.py` (Regeln: Art → Zustände; neue Familie = ein Eintrag in `REGELN`), `p18_wandsets.py` schreibt `_a` bis `_d` (Seed `_a` = Hauptdatei, `_b`–`_d` eigene Seeds). `python varianten.py` erzeugt `zugaenge_varianten.json`; `neue_bloecke_index.py --nur-zugaenge` mischt das Feld ein, ohne andere Felder zu überschreiben.
- Prüfung: `vorab_pruefung.py` kennt das Feld (Schema und Namen = Fehler, fehlende GLB = nur Hinweis); Test `tools/blockbau/test_varianten.py` und in `NeueBloeckeTest` (Wahl ≥ 15 % je Variante auf 32×32 Zellen).
