# QS Optiklauf 18.12. (Master v19 Kap. 13d / 04d)

**Kurz:** 370 Tests, 353 gruen, 17 rot. Zwei kleine Fehler auf dem Lauf-Branch belegt und behoben (WandBruch-Clamp, Test Duenne Wandsets): danach **357 gruen, 13 rot**. 0 Shaderfehler im Bildlauf (Vulkan, Forward+). Bilder: 58 Tafeln.

Stand: lokaler Lauf-Branch `lauf/buendel-1812` (nie gepusht) = `b0f1b5860` (BB2 `0c77324bd`, BB3 `2159c06fc`, `vorab_pruefung.py`/`vorab_ausnahmen.json` von `169urd` `742949fdf`) + BB1-Vormerkungen (Index `--nur-zugaenge --lauf-ersetzen`: 54 neu, 663 geaendert; p64 Steckdosen, Klinker-Formen). Bilder: echte Godot-Renders (Debug-Editorbinaer, Vulkan), Buehne `Lauf0030Buehne`, Vergleichsszene: eigene Klinker-/Betonwand auf Wiese, **nicht** das Musterhaus. Tafeln: `docs/qs/bilder_lauf_1812/bb1|bb2|bb3/`.

## A / G: Import, Build, Tests
- Import (inkrementell, einfaedig): Exit 0, 251 s, Spitze 1,89 GB RAM. Zweiter Import nach den ALT-Staenden: 16 s. I: danach 52 GB frei.
- `dotnet build` Debug: 0 Fehler, 27 Warnungen.
- **Volle Suite** (`-- --test`, Wache, 1508 s, kein Zeitabbruch, Spitze 6,25 GB): **370 Tests, 353 bestanden, 17 rot**. Alles in einem Lauf, kein Nachlauf noetig.
- Shaderfehler `wandset_stein`/`wandduenn`: weder im Testlauf noch in den 3 nicht-headless Bildlaeufen (BB1 150 Bilder, BB2 73, BB3 26, Kiosk/Attika 14). Einziger Shaderfehler im Testlog ist absichtlich (`bm_gibt_es_nicht`). Ladefehler: nur UID-Warnungen ("invalid UID ... using text path"), keine Ausnahmen, keine nicht ladbaren Bloecke in der Buehne.

| Roter Test | Ursache, soweit belegt |
|---|---|
| WandBruch 3x (Schlaege kumulativ, Einschuss, Schutt) | **Behoben (Lauf-Branch):** `WandBruch.cs:281` `Math.Clamp(c.C.Y, bmin.Y, bmax.Y)` mit `bmin.Y` 4,005 > `bmax.Y` 4 (leere Lagenzelle ueber der Wandhoehe, Lagenmass 1/12 m). Untergrenze jetzt `Min(bmin,bmax)`. Einzellauf WandBruchTest: 38/38 gruen. |
| Duenne Wandsets: Material ls_wandduenn_* | **Behoben:** Test-Artefakt. Der Zwischenspeicher `WandsetStein.Duenn` geht nach Albedo-RID; der Test gab beiden Materialien dieselbe Textur. Test legt je Material eine eigene an (`NeueBloeckeTest.cs`), Lauf NeueBloeckeTest: der Test ist gruen. Im Spiel kollidieren nur Materialien mit gleichem Bild. |
| Neue Bloecke: Index/Masse 0,02 bis 12 m | `ls_block_steckdose_*` (p64): Tiefe 0,0100/0,0133 m liegt unter der Testuntergrenze 0,02 m (Index: masse_m z = 0,01). Kein Datenfehler, Regel oder Mass entscheiden (Koordinator). |
| Neue Bloecke: Modell/Masse | 385 Befunde, Beispiele: zerstoerte Gelaender (`gelaender_stahl_blech_verzinkt_*_zerstoert`) messen 0,25-0,33 m tief statt 1 m im Index (Index nicht an die zerstoerte Form angepasst). Wie 17.12. (damals 325). |
| Neue Bloecke: Lampen ls_light | `hallenleuchte_emaille_1x1` (verwittert/zerbrochen/zerstoert) und `kaefigleuchte_haengend_2x1` (alle 4): die GLB enthalten den Knoten `ls_light` (am GLB-JSON nachgesehen), der Test findet ihn in der instanzierten Szene nicht. Ursache nicht belegt; gleiche Gruppe wie 17.12. |
| PNG-Chunks, JPEG-Metadaten | `cICP/eXIf/oFFs` in neuen PNG (z. B. `ls_block_boombox_1x1_*`), APP2 (ICC) in eingebetteten Bildern neuer GLB (z. B. `ls_block_abbruchhammer_1x1.glb`). Meldung des Tests. |
| POI-Editor 2x | `docs/poi_plaene` leer (0 Plaene), `scenes/poi_editor.tscn` fehlt in diesem Stand. |
| POIs aus Bloecken, Alte Welten | Hoehen-Hash ls-gen-2.5/3.0 weicht ab (2.5: 28A3D1D9257B409A statt 02F5917BF13C9C20; 3.0: 80132D62BE0642D5 statt 37ED131BE1B3426A). Ursache nicht untersucht, gleich wie 17.12. |
| Blutmond: 600 Jaeger im Pulk | Rechenzeit-Grenzen im Test (3 Varianten, Max 1,8 bis 4,8 ms, Ueberlappungen 96 bis 186). Nicht untersucht. |
| Motorrad, Quad (Aufsteigen) | Nur notiert (Auftrag): "fehlt: Aufsteigen (E ueber Eingabe)". Nicht angefasst. |
| Nahkampf | Axt/Machete "aus dem Bild" laut Test (7DtD-Ausnahme). Nicht untersucht. |

### 330 Index-Eintraege ohne GLB im Worktree
Jetzt **322** (6944 Eintraege). `git check-ignore`: **keiner** ist per `.gitignore` erklaert, keiner ist in HEAD oder `origin/main` getrackt, in keiner Ref je vorhanden. Erklaerung nur durch den Hinweis in `.gitignore` Z. 46: nur die fuer Gebaeude gebrauchte Teilmenge liegt im Spielprojekt, der Rest in `I:\LordSurvival\_neue_bloecke\`. Dort liegen **296 von 322** (z. B. `ls_block_ampel_mast_1x3.glb` unter `welle9_stadt_strasse_laden/glb`, `bb_block_*` unter `remaster_r9_werbetafeln`); die Eintraege zeigen also auf Dateien, die nur nach dem Kopieren in `game/assets/neue_bloecke` laden. **26 fehlen ueberall**: alle `*_umgekippt` (Fass, Kanister, Regal, Sackkarre, Werkzeugkasten, ...; BB3, `Poly Haven CC0, Zustaende Block-Bauer 3`) und 5 `bb3/laden`; vermutlich noch nicht erzeugt/uebernommen, nicht weiter geprueft. Die 26 Namen: `python` ueber `fehlende_glb.json` (Scratchpad) bzw. Index minus Dateiliste.

## Noten je Familie (nur nach Spielbild)
Schulnote 1-6 (1 sehr gut) / 1-10 (10 sehr gut). "nicht angesehen" = Tafel liegt vor, ich habe sie in diesem Lauf nicht geprueft, keine Note.

### BB1
| Familie | Note | 1-10 | Befund (Bild) |
|---|---|---|---|
| Beton / Stahlbeton (beton_1/2, stahlbeton_*) | 3 | 6 | ALT/NEU praktisch gleich, Fugenbild und Ankerloecher ok, auf 20 m ruhig, keine helle Linie in 1 m gesehen. Gelaende-/Bruchtafeln nicht angesehen. |
| Glasvordach (bekannt 20 cm tiefer) | 3- | 5 | ALT und MUSTER fast nicht zu unterscheiden, Zugstangen nur seitlich zu erkennen; zerstoert klar verschieden (haengendes Feld). Glas wirkt dunkel. |
| Duenne Wandset Holz | 3 | 6 | Brettstoesse und Variation gut, Schaeden (Loecher) lesen sich; 50 m flach, Wiederholung bei 10x3 auf 5 m leicht sichtbar, Zerstoert: Loecher mit Staender sauber. Wellblech nicht angesehen. |
| Fenster PVC/Holz | 2- | 7 | Neu gegenueber Alt deutlich lebendiger (Gardine, Aufkleber, Lackschaeden Holz, Farben braun/anthrazit). Glas klar. Zustandstafeln (gesprungen) nicht angesehen. |
| Klinker-Halbbloecke / Viertel | 2 | 8 | Behebt den Schwebefehler: Abdeckung nur ueber der eigenen Haelfte, ueber Oeffnung sauberer Abschluss. (ALT-Bild ohne Texturen weiss, weil die kopierten ALT-GLB ihre Bilder nicht mitbringen; nur die Form zaehlt.) |
| Innenputz mit Fab-Steckdose/Schalter | 4 | 3 | Rueckseite sehr dunkel blaugrau (liegt im Schatten, Putz wirkt wie Metall), Dosen aus 2 m winzig; beschaedigt: Ausbrueche als treppenfoermige Klinkerflaechen (blockig, keine runden Putzabplatzer). Steckdosen nah nur sehr klein/weiss, ohne Sicht auf Details. |
| Kiosk-Schiebefenster | 2- | 7 | Rahmen, zwei Fluegel, Sprechgitter, offen (Clip open) funktioniert; Zahlteller nur als kleine Mulde in der Sohlbank (nicht als Theke). Verwittert/beschaedigt nur schwach unterscheidbar, zerstoert = Glasscherben, sonst gleich. |
| Attika (gerade/Ecke/Ende) | 2 | 8 | Vier Zustaende klar, Blech mit Falz, zerstoert Bruch mit Bewehrung. |
| Eckpfeiler Ziegel | 2 | 8 | Sockel, Gesims, Mutter; zerstoert Ausbruch im Verband. |
| Markise / Wellblech-Vordach | - | - | Markise nur von der Seite gerendert (Kamera ungeeignet): nicht beurteilbar. Zerstoert ragt beim MUSTER weiterhin ueber die Zellkante nach vorne (Fallstab). Wellblech-Vordach nicht angesehen. |
| Sockel, Rinne/Fallrohr, Blende, Stuerze, Treppe, Lueftungsgitter, Fenster 2x1/2x2, Zustaende Glas | nicht angesehen | | Tafeln liegen vor (`bb1/`). |

### BB2
| Familie | Note | 1-10 | Befund |
|---|---|---|---|
| Sperren (Beton, Trapez, Findlinge, Hoecker) heil/zerstoert | 2 | 8 | Alle neun Formen gut lesbar; zerstoert Bruch und Bewehrung (Hoecker); Findlinge einfach aber ok. |
| Garagentor Schwingtor | 2 | 8 | Kipp-Mechanik offen/halb offen funktioniert, Rost je Zustand steigend, 10 m sauber. Zerstoert (Rost) wirkt stark. |
| Garagentor Sektional + Glas (alu/milch/schwarz) | 2 | 8 | Nur alu angesehen: offen rollt die Tafel unter die Decke, halb offen lesbar, beschaedigt Sprungsterne, zerstoert Sektion aus der Schiene. Glas klar. Milch/schwarz nicht angesehen. |
| Maschendraht, Eisentor, Schrottzaun, Tueren | nicht angesehen | | Tafeln liegen vor (`bb2/`). Tor offen/zu per Clip. |

### BB3
| Familie | Note | 1-10 | Befund |
|---|---|---|---|
| Werkbank rostig | 3- | 5 | Neu gegenueber der weissen ALT-Textur klar besser; aber heil / verwittert / beschaedigt kaum zu unterscheiden (Blatt dunkelrot, Beine dunkel), nur zerstoert durchgebogen. |
| Wuchtmaschine rot | 2 | 8 | Bedienfeld, Teller mit Gewichten, Haube; zerstoert Haube am Boden, rostig. |
| Montiermaschine grau | 2 | 8 | Rost steigt je Stufe, zerstoert Teile am Boden. |
| Haengeleuchte, Leitkegel | nicht angesehen | | Tafeln liegen vor (`bb3/`). |

## P: Leistung
- **Bytes je Bild (5 B) und Drawcalls des Fenstermusters: nicht gemessen.** Es gibt keinen Release-Export dieses Worktrees (die `builds/LordSurvival.exe` gehoeren zum Hauptstand, ohne diese Assets); ein Release-Export ist fuer den Lauf nicht gebaut worden. Messungen im Debug-Editorbinaer gelten nach Prueftregel nicht.

## V / Master-Abgleich
Kap. 04d/13d: Zustaende heil/verwittert/beschaedigt/zerstoert gesehen bei Attika, Eckpfeiler, Kiosk, Garagentoren, Sperren, Werkbank, Wuchtmaschine, Montiermaschine, Duenne Wand Holz. Offen: 7-Days-Vergleich, Echtfoto, Release-Leistung, nicht angesehene Tafeln (oben).

## Aenderungen am Code (nur Lauf-Branch, NICHT gepusht)
`game/src/World/WandBruch.cs` (1 Zeile), `game/src/Tests/NeueBloeckeTest.cs` (Textur je Material). Bei Bedarf als Patch an die Eigner (WandBruch-Thread / Block-Bauer 1).

## Nahkampf (wörtliche Zeilen aus dem vollen Testlauf, test2.log Zeilen 328 und 333)

```
| FEHLER | Waffen: Nahkampf Leistung je Bild und Axt im Bild | AUSNAHME 7DtD 1:1 (Faust am/unter dem Rand wie im Original, Lord 10.12. 15:34 (S19)): axt FP_Axe_Hold@ruhe, vorschlaghammer FP_SledgeHammer_Hold@ruhe; 7DtD-Weg, Sichtfeld 65, alle 7DtD-Waffen Ruhe+Durchziehen machete FP_Machete_Fire@0,75 AUS DEM BILD (Handgelenk 1,28, Faust 1,06 des halben Bildwinkels); axt FP_Axe_Fire@0,85 AUS DEM BILD (Handgelenk 1,29, Faust 1,09 des halben Bildwinkels); vorschlaghammer FP_SledgeHammer_Fire@0,85 AUS DEM BILD (Handgelenk 1,38, Faust 1,07 des halben Bildwinkels); ; Axt Ausholen Griff (-0.10871591, -0.3456229, -0.3551975) (IM BILD), Durchziehen (Anteil halber Bildwinkel, Grenze 0,85) 0,75: rechte Faust 0,86, Stiel 0,76 unter der Mitte; 0,80: rechte Faust 1,08, Stiel 0,94 unter der Mitte; 0,85: rechte Faust 1,27, Stiel 1,08 unter der Mitte AUS DEM BILD; , Treffen Blatt 23,9° neben dem Fadenkreuz; faust Ruhe 41 µs/0 B, Schwung 43 µs/0 B; rohr Ruhe 19 µs/0 B, Schwung 19 µs/0 B; axt Ruhe 17 µs/0 B, Schwung 20 µs/0 B; machete Ruhe 22 µs/0 B, Schwung 26 µs/0 B; max 43 µs/Bild, 0 B/Bild (Debug-Build ohne Grafik) |
| bestanden | Waffen: 7DtD-Ego 1:1 (Clip unverändert, Waffe am 7DtD-Anker, Dauer = Clip) | keule: FP_Club_Hold/FP_Club_Fire 0,967 s, Anker 83–83 mm, erstes Schlagbild 0,0 mm (Ruhe 0,0), 0 B/Bild, Rig erster Wechsel 1,01 ms, erster Schlag 0,04 ms; rohr: FP_Club_Hold/FP_Club_Fire 0,967 s, Anker 83–83 mm, erstes Schlagbild 0,1 mm (Ruhe 0,1), 0 B/Bild, Rig erster Wechsel 0,97 ms, erster Schlag 0,04 ms; machete: FP_Machete_Hold/FP_Machete_Fire 1,000 s, Anker 81–81 mm, erstes Schlagbild 0,1 mm (Ruhe 0,1), 0 B/Bild, Rig erster Wechsel 1,03 ms, erster Schlag 0,04 ms; axt: FP_Axe_Hold/FP_Axe_Fire 1,000 s, Anker 73–73 mm, erstes Schlagbild 0,0 mm (Ruhe 0,0), 0 B/Bild, Rig erster Wechsel 0,88 ms, erster Schlag 0,04 ms; vorschlaghammer: FP_SledgeHammer_Hold/FP_SledgeHammer_Fire 1,333 s, Anker 86–86 mm, erstes Schlagbild 0,0 mm (Ruhe 0,0), 0 B/Bild, Rig erster Wechsel 0,98 ms, erster Schlag 0,04 ms;  |
```
