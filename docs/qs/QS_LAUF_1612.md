# QS – Bündellauf 16./17.12. (Master v19 Kap. 13d)

Stand: 17.12., ca. 02:00. Gemessen auf dem lokalen, nie gepushten Branch `lauf/buendel-1612` (Katalog d930fc31f + BB2 428802908 + BB3 64e75bd0d + BB1-Vormerkungen im Index). Bilder: echte Godot-Renderbilder (Forward+, Spiel-Licht, `spiel_vorschau`), Tafeln in `docs/qs/bilder_lauf_1612/{bb1,bb2,bb3}/`. Stücke stehen frei auf der Wiese (nicht in POIs), außer wo eine Wand genannt ist.

## Ergebnis in Kürze
- Import: durchgelaufen (ca. 40 min, einfädig). dotnet build: 0 Fehler, 27 Warnungen.
- Volle Tests: **349 / 365 bestanden, 16 rot** (ohne Grafik).
- Rauchtest, FPS-Messung und 7-Days-Vergleich: **nicht gemacht**.

## Ladefehler
- Import: 1461 × `Condition "f.is_null()" is true` (`get_multiple_md5` / `_reimport_file`) und sehr viele `Unrecognized UID`-Meldungen beim ersten Neuimport.
- Laufzeit: 3573 × `invalid UID` (z. B. `bb2/hoftor_schiebe/*`), Godot lädt dann über den Pfad. In den Bildern keine fehlende Textur gesehen. Die UIDs in den `.import`-Dateien sollten einmal sauber neu erzeugt und eingecheckt werden.
- Herd `bb3/tex/b8e46bb6e01d8897.jpg`: **kein GLB verweist mehr darauf**, die Datei gibt es nicht; übrig ist nur eine verwaiste, ungetrackte `.import`. Herd (bb3) lädt und sieht richtig aus.
- Werkbank rostig: Die **alte Wurzel-GLB rendert weiter weiß**. `werkbank_ros_t2` (Albedo) wird auch nach Neuimport nicht ausgepackt (nur t0, t1), obwohl das Bild im GLB ein gültiges JPEG ist. Die neue `bb3/werkbank`-Fassung (im Index) ist in Ordnung.

## Rote Tests (16)
Durch die neuen Lieferungen (am Messwert erkennbar):
1. Neue Blöcke Maße/Kollision: **3665 Befunde**, zuerst Bahnschranke 2 m (Modell 2,77 × 2,48 × 0,6, Index 3 × 3 × 1). Rest nicht einzeln ausgewertet.
2. Lampen ohne `ls_light`: `hallenleuchte_emaille_1x1` (verwittert, zerbrochen, zerstört), `kaefigleuchte_haengend_2x1`.
3. Container-Test bricht ab: BB2 hat bei 32 Gasflaschen-Einträgen `"container": false` statt eines Objekts (oder Feld weglassen). Dadurch ist der Rest der Container-Prüfung ungeprüft.
4. PNG mit unerlaubten Chunks (cICP/eXIf/oFFs), u. a. Boombox, Elektroherd, Generator, Straßenlampen, Zellentür.
5. JPEG/GLB mit Fremd-Metadaten (ICC), u. a. Abbruchhammer, Aktenschrank, Ampel, Getränkeautomat.

Übrige, Zuordnung nicht geprüft: Blutmond 600 Jäger (KI-Spitzen); Motorrad und Quad („Aufsteigen über E“); ls-gen-2.5/3.0 Höhen-Hash (POI aus Blöcken); Alte Welten 1.9/2.0; Nahkampf Axt/Machete aus dem Bild; POI-Editor (2 ×); WandBruch (3 ×, `'4,005' cannot be greater than 4`, sieht nach Komma/Kultur aus).

## Befunde je Familie
Note 1–6 (1 sehr gut), nur Optik aus den Bildern.

### BB1
| Familie | Note | Befund |
|---|---|---|
| Fenster vor Klinker (5/20/50 m) | 2 | Sitzen sauber in der Öffnung, Fensterbank gut, bis 50 m lesbar. Aus 50 m ohne Ausschnitt kaum unterscheidbar. Rahmen nicht grell. |
| Kiosk-Schiebefenster | 2− | 4 Zustände lesbar. „Zerstört“ nur Glas weg. Öffnen/Schließen im Spiel nicht geprüft. |
| Dachrinne / Fallrohr | 3 | Fallrohre und Knie gut. Rinnen: Schäden aus Normaldistanz kaum erkennbar; „rund groß“ wirkt wie ein halbes Fass. Alpha-Auflagen (ls_spur_*), Sortierung, Schatten, FPS nicht gezielt geprüft. |
| Attika / Eckpfeiler | 2− | Gute Zustandsreihe, Bruch klar. |
| Stahlblende | 4 | Flache dunkelblaue Platte ohne Struktur; neu fast wie alt (neu: Stöße sichtbar). „Zerstört“ sind schwarze Splitter, die frei in der Luft stehen. |
| Vordach Wellblech P1 / Stahlstütze | 3 | Rostfahnen ein Gewinn; Profil sehr spitz (Zickzack). Stütze neu von alt kaum zu unterscheiden. Trümmer/Zerstört hängen teils frei. |
| Vordach Glas / Markise | 3 | Markise gut (Schäden klar). Glasvordach neu **ohne die Zugstangen** des alten, wirkt wie eine Wanne; Frontkante gesprenkelt; „Glas“ sieht wie weiße Platte aus. |

### BB2
| Familie | Note | Befund |
|---|---|---|
| Rolltor 4×3 | 3 | Zerstört und halboffen sehr gut. Rost als sich wiederholende Flecken/Streifen, insgesamt sehr dunkel. |
| Rolltor + Kasten | 4 | **Lücke 0,40 m** zwischen Tor (Oberkante 3,0 m) und Kasten (Netz beginnt bei 0,40 m in der Zelle), alt wie neu. In POIs/Musterhaus nicht geprüft. |
| Rolltorkasten alt/neu 5 m, 20 m | 4 | Neu **nicht heller** (mittlere Helligkeit 51 zu 50). Rostwolken wirken wie Tarnmuster. 5×1 „zerstört“ hat **keinen sichtbaren Schaden**. |
| Bunkerluke | 2 | Gut in heil und verwittert. Offen/zu nicht geprüft. |
| Stahltür Lager | 4 | Große orange Rostflecken schon im Zustand heil; „zerstört“ nur schräges Blatt; heller Sandstein-Schwellenblock ragt vor (auch in der Wandöffnung). |
| Stahltür Industrie | 4 | Zerstört = kreisrunde Löcher, wirkt künstlich. |
| Panzerschott | 3− | Silhouette gut. **Nieten sind flache schwarze Scheiben, lesen sich als Löcher.** „Zerstört“ sieht wie nur geöffnet aus. |
| Sicherheitstür / Bunkertür / Bunkertor | 3 | Stimmig und dunkel; Zerstört meist nur verzogener Flügel. |
| Wellblechzaun Schrott | 2− | Guter Charakter, Schmutzsaum sichtbar; Modul wiederholt sich alle 2 m identisch. |
| Hoftor 3×2 | 2 | Gut, auch zerstört. |

### BB3
| Familie | Note | Befund |
|---|---|---|
| Werkbank rostig (bb3) | 3− | Textur richtig, aber nur ein dünner Tisch (kein Schraubstock, keine Ablage); alte Wurzeldatei weiß. |
| Reifenregal | 2 | Offene Felgen lesbar. Kein Altmodell gleicher ID, daher kein alt/neu. Zustände sehr ähnlich. |
| Montiermaschine Rot | 2 | Gut. |
| Wuchtmaschine (+ Rot) | 2− | Gut. Station „auswuchten“ im Spiel nicht geprüft. |
| Ölfass-Regal | 2 | Gut. Öffnen (werkstatt_oel, 8 Slots) nur als Indexeintrag gesehen, nicht im Spiel bedient. |
| Elektroherd | 2 | Neu klar besser als alt (beschriftete Knöpfe). Test „open/close, Ruhelage zu“ grün (78 Container, gemeinsam); passgenaues Schließen nicht im Bild geprüft. |
| Hallenleuchte Emaille | 5 | **Heil ist ein anderes, glattweißes Modell** (alte Wurzeldatei) als verwittert/zerbrochen (Industrieleuchte mit Kette). |
| Hallenleuchte hängend | 4 | Heil, verwittert, beschädigt praktisch gleich. |

## Dreiecke / Flächen (≈ Draw Calls je Instanz), Stufe 0
Format Dreiecke/Flächen: heil → verwittert, beschädigt, zerstört. Ohne Kollisionsnetz. LOD wird beim Import erzeugt (`meshes/generate_lods=true`), Stufen nicht einzeln gemessen.

| Teil | heil | verw. | besch. | zerst. |
|---|---|---|---|---|
| Dachrinne halbrund voll | 11328/12 | 9170/12 | 9490/12 | 9190/12 |
| Dachrinne Kasten gerade | 11844/7 | 9686/7 | 10006/7 | 10272/7 |
| Fallrohr Knie vollwand | 15626/3 | 15626/3 | 8926/3 | 8674/3 |
| Attika gerade | 1800/7 | 1800/7 | 12680/8 | 14388/9 |
| Eckpfeiler Ziegel | 6766/5 | 8158/7 | 14394/8 | 13672/10 |
| Stahlblende 3×1 | 1332/5 | 1332/5 | 14416/5 | 14844/4 |
| Markise 2×1 | 2384/5 | 2390/9 | 3229/8 | 1536/6 |
| Rolltor 4×3 mitte | 4608/18 | 14560/22 | – | 10932/15 |
| Panzerschott 2×2 | 11772/11 | – | – | 14252/6 |
| Bunkertor 3×3 | 45624/13 | – | – | 62392/8 |
| Reifenregal 2×2 | 41406/24 | 41406/24 | 41352/24 | 41292/24 |
| Wuchtmaschine | 13400/17 | 13400/17 | 13258/17 | 12978/17 |
| Ölfass-Regal 2×2 | 11922/18 | 11922/18 | 11288/18 | 9514/18 |
| Elektroherd | 8984/4 | 8984/4 | 8309/4 | 6763/2 |

Auffällig: Dachrinnen/Fallrohre 9–16k Dreiecke je 1-m-Teil (an einem Haus viele davon); Reifenregal 41k und 24 Flächen; Bunkertor 3×3 bis 62k; Rolltor verwittert dreimal so viele Dreiecke wie heil.

## Offen
- Nicht gerendert: Bahnschranken, Holz-Doppeltore, Drahtzaun, Zapfsäule zerstört, Bunkerluke offen. Gebäude-Prompt v2 bewusst ausgelassen.
- Nicht gemacht: Index-Maße der Fallrohre neu, Funktionsprüfungen im laufenden Spiel, Dachrinnen-Alpha/FPS, Rauchtest, 7-Days-Vergleich, A/G/M/P-Checkliste.
- Im Arbeitsbaum `_bloecke_katalog` liegen ca. 5500 neue ungetrackte Importausgaben (ausgepackte Texturen und `.import` zu GLBs dieses Zweigs). Nichts gelöscht. **Kein `git add -A`** (Texturen dürfen nicht eingecheckt werden).
