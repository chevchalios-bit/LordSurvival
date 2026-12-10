# Maßstab von Spieler und Welt (verbindlich)

Lord, 06.12.2026: Die Größe von Spieler und Zombies orientiert sich an 7 Days to Die. Welt, Gebäude, Werkbänke, Türen, Schränke, Sitze, Autos, Lampen und alles andere skaliert stimmig zur Spielergröße. Masterdokument v18, Kapitel 04f.

Zuständig: Rolle **Maßstab-Wächter** (prüft jede neue Abgabe auf ihren Maßstab, meldet an die Ober-QS). Diese Tabelle ist die Messlatte. Abweichungen sind Befunde P0 bis P2 nach 13d.

## 1. Grundsätze

1. **Ein Block ist 1 m.** Alles Gebaute (Spielerbauten, POIs, Bunker, Ruinen) liegt im 1-m-Raster wie im Vorbild. Feinere Formen teilen den Block in Achtel (12,5 cm).
2. **Die Spielfigur ist der Bezug.** Kapsel 1,80 m hoch, Augenhöhe 1,66 m. Alles, was der Spieler benutzt, hat die Maße, die ein 1,80 m großer Mensch erwartet.
3. **Modelle sind 1 : 1 in Metern.** Kein Modell wird im Spiel ungleichmäßig gestreckt. Passt ein Modell nicht, wird ein anderes gewählt oder sauber nachgebaut. Gleichmäßiges Skalieren ist nur bis ±10 % erlaubt und wird in der Abgabe genannt.
4. **Mechanik wie im Vorbild:** Tür 1 × 2 Blöcke, Werkbank 2 × 1 Felder Grundfläche, geduckt durch einen 1-Block-Spalt, Zombies 0,9- bis 1,2-mal so groß wie der Spieler. Formen, Modelle und Namen bleiben eigen.
5. **Echtmaß-Faktor:** Der Faktor wird aus drei unabhängigen Maßen bestimmt (Gesamtlänge, Höhe oder Lauf, ein Normteil wie Patrone, Magazin oder Visier) und gilt für die ganze Waffe bzw. das ganze Modell. Danach müssen alle Pflichtmaße innerhalb ±5 % liegen. Fällt eine einzelne Baugruppe trotzdem heraus, wird sie als Mod-Teil benannt und nicht für sich nachskaliert. Nur nach der Gesamtlänge skalieren ist unzulässig (Ober-QS 7.12.).
6. **Toleranz:** Richtwerte gelten ±5 %, Spannen sind Grenzen. Außerhalb davon: P1, wenn man es beim Spielen merkt (Durchgang, Sitzen, Greifen, Proportion neben dem Spieler), sonst P2.

## 2. Vorbild-Werte (nur gelesen)

Quelle: Lords Installation `D:\Steam\steamapps\common\7 Days To Die\Data\Config` (blocks.xml, entityclasses.xml), nur lesend, keine Dateien übernommen. Aus der XML stammen Blockmaße (`MultiBlockDim` = Breite, Höhe, Tiefe in Blöcken) und Zombie-Größenfaktoren (`SizeScale`). Absolute Körpergrößen stehen dort nicht. Die Werte mit „Spielverhalten“ sind beobachtetes Verhalten im Vorbild und werden am PC gegengeprüft, sobald Lord 7 Days startet.

| Gegenstand | Vorbild | Quelle |
|---|---|---|
| Block | 1 m | Spielverhalten, Raster |
| Spieler | etwa 1,8 m, passt aufrecht durch 2 Blöcke, geduckt durch 1 Block | Spielverhalten |
| Zombies | Größenfaktor 0,90 (Arlene) bis 1,20 (Chuck), meist 0,95 bis 1,08 | entityclasses.xml `SizeScale` |
| Einzeltür (Haus, Innen, Metall, Tresor) | 1 × 2 × 1 Blöcke | blocks.xml |
| Doppeltür, Schiebetür | 2 × 2 × 1 | blocks.xml |
| Garagentor | 3 × 3, 4 × 3, 5 × 3; Rolltor bis 7 × 4 | blocks.xml |
| Weitere Öffnungen | Luke (Holz, Eisen, Kanaldeckel) 1 × 1; Kellertür doppelt 2 × 2 liegend; Zauntor doppelt 5 × 3; Großes Holztor 5 × 5; Containertür 3 × 3; Rolltor 3 × 3, 5 × 4, 7 × 4 | blocks.xml (gezählt 8.12.) |
| Werkbank, Schmiede | 2 × 2 × 1 | blocks.xml |
| Chemiestation | 3 × 2 × 1 | blocks.xml |
| Lagerfeuer, Kiste, Holzkiste | 1 × 1 × 1 | blocks.xml |
| Kühlschrank, Spind, Waffenschrank, Aktenschrank hoch | 1 × 2 × 1 | blocks.xml |
| Sofa klein / groß | 2 × 1 × 1 / 3 × 1 × 1 | blocks.xml |
| Parkbank | 2 × 1 × 1 | blocks.xml |
| Bett, Etagenbett | 1 × 1 × 2, Doppelbett 2 × 1 × 2 | blocks.xml |
| Schreibtisch, Esstisch | 2 × 1 × 1 | blocks.xml |
| Polizeiauto | 2 × 2 × 5 | blocks.xml |
| Schrottauto gepresst | 5 × 1 × 2 | blocks.xml |
| Straßenlaterne klassisch | 1 × 5 × 1 | blocks.xml |
| Neonröhre / Deckenlampe | 1 × 1 × 2 / 2 × 1 × 2 | blocks.xml |
| Bäume | Eiche 7 bis 20, Kiefer 12 bis über 20 Blöcke | blocks.xml |
| Bus | 3 × 3 × 9 | blocks.xml |

## 3. Verbindliche Maßtabelle LordSurvival

### 3.1 Figuren

| Maß | Soll | Ist (Stand 06.12., Quelle) | Urteil |
|---|---|---|---|
| Spieler Kapsel stehend | 1,80 m, Radius 0,32 | 1,80 / 0,32 (Player.cs:14) | ok |
| Augenhöhe stehend | 1,66 m ±2 cm (Kamera und Augenpunkt der Figur, Entscheidung Ober-QS 6.12.) | Kamera 1,66 (Player.cs:62), Figur v2 1,676 | ok |
| Spieler geduckt | **≤ 0,95 m**, passt durch 1-Block-Spalt | 1,15 m (Player.cs:14) | **P1 M-01** |
| Spielermodell | **1,80 m ±1 cm** (Master 04f, Entscheidung Ober-QS 6.12.) | v2: 1,80, Fußsohle auf 0 (assets/spieler/v2) | ok, M-14 erledigt |
| Händler | 1,65 bis 1,85 m | 1,72 bis 1,73 | ok |
| Zombie aufrecht | 0,90 bis 1,20 × Spieler = **1,62 bis 2,16 m**, Standard 1,70 bis 1,90 | Männer 1,69 bis 1,82, Frauen **1,45 bis 1,59** (assets/zombies) | **P2 M-02** Frauen zu klein |
| Zombie gebeugte Ruhehaltung | ≥ 0,80 × aufrecht | 1,38 bis 1,67, Mindestwert 1,40 (ZombieVat.cs:21) | ok |
| Kriecher, Kinder | eigene Klasse, nur bewusst | keine | – |

### 3.2 Raster, Geschoss, Türen, Fenster

| Maß | Soll | Ist | Urteil |
|---|---|---|---|
| Block | 1,00 m | 1,00 (Blocks.cs) | ok |
| Geschoss Wohnhaus (Lord 9.12. 15:16, Nachtrag S13, Option B) | Regelfall **4 Blöcke von Geschoss zu Geschoss** = **3 Blöcke lichte Höhe** (Fußboden bis Deckenunterseite 3,00 m) + **1 Block Decke** (Zwischendecke/Balkenlage, darin Platz für Lampen und Leitungen). Darf je Haus variieren und passt zum **Stil des Hauses** (Lord 9.12. 15:16): **4–5 Blöcke** wie im Vorbild (3 + 2, 44 von 51 Wohnhäusern, poi/referenz_7days), Altbau/Villa höher, schlichtes Haus niedriger. **P1 nur bei:** Wohnraum unter 3 Blöcken lichter Höhe; Treppe passt nicht zur Geschosshöhe; Geschosse innerhalb eines Hauses unstimmig; Höhe passt nicht zum Stil (Bildvergleich mit Vorbild) | Musterhaus/POI bisher 3 Zellen + 0,25-m-Decke (OG-Boden EG + 3,25) | **P1 M-48** Umbau auf 4 |
| Geschoss Gewerbe, Hof, Großbauten, Halle (Lord 9.12. 15:16, „das selbe für die anderen Gebäudearten“) | Gleiche Regel wie Wohnhaus: lichte Höhe + Decke im Blockraster, **nach Art und Stil, angelehnt ans Vorbild** (poi/referenz_7days: Läden/Tankstellen/Großbauten oft 4 Blöcke licht, Hallen/Werkstätten 4–5). Richtwerte: Laden/Werkstatt 4 licht (Raststätte/kleiner Laden 3 zulässig), Supermarkt/Halle 4–6 licht; mehrgeschossig + 1–2 Blöcke Decke. P1 wie Wohnhaus (Raum unter 3 licht, Treppe ≠ Geschosshöhe, unstimmige Geschosse, Höhe passt nicht zur Art/zum Stil) | POI-Bauer 2 r1 (0scr4k-Zweig, 8.12.): Laden 4, Werkstatt 4 (Tor 3 + Sturz), Supermarkt 5, Raststätte 3 | ok (eingeschossig); mehrgeschossig M-48 |
| Einzeltür | Öffnung 1 × 2 Blöcke, **lichte Breite ≥ 0,80 m, lichte Höhe ≥ 1,875 m** (Spieler 1,80 + Luft) | POI v1: 1 × 2 Zellen ok; Türrahmen-Form „tuer“ hat in jedem Feld einen Sturz bei 0,88 m (Blocks.cs, Formliste Nr. 10); Starthaus stapelt 3 davon (Main.cs:389) | **P1 M-04** |
| Türöffnung ½ Block | 0,50 m lichte Breite < Spielerdurchmesser 0,64 m | Formen to_4_* (PR #15) | **P2 M-05** als „nicht begehbar“ kennzeichnen |
| Doppeltür, Tor | 2 × 2, Garagentor 3 × 3 bis 5 × 3 | – | – |
| Öffnungen allgemein (Lord 8.12. 07:05) | **Jede Öffnung in ganzen Blöcken wie im Vorbild:** Tür 1 × 2, Doppeltür 2 × 2, Fenster 1 × 1 (Brüstung 1, Sturz 2), Luke 1 × 1, Garagentor 3 × 3 bis 5 × 3, Rolltor 3 × 3 bis 7 × 4. Kein Teilblock-Sturz, keine halben Öffnungen als Durchgang (to_4 nur Deko, M-05). Lichte Maße ergeben sich aus dem Block (Tür 1,00 × 2,00). | POI R4: Tür/Fenster ok | – |
| Garagentor Pkw (Wohnhaus) | **3 × 3 Blöcke wie Vorbild** (Lord 8.12. ersetzt Ober-QS 7.12. „2,20–2,50 mit Sturz“). Werkstatt, Lkw-Halle 4 × 3 bis 5 × 3; Feuerwache-Fahrzeughalle 4 × 4 bis 5 × 4 (Löschfahrzeug ≈ 2,55 × 3,3 m, Vorbild Rolltor 5 × 4), Hallenhöhe licht ≥ 4 Blöcke; Polizei-Garage 3 × 3 | POI 23ed53b: 3 × 3 | ok |
| Fenster Wohnhaus | Brüstung 0,9 bis 1,0 m, Sturz 2,0 bis 2,1 m | POI v1: Brüstung 0,5 m, Öffnung 0,5 bis 2,0 m; alter Generator 1,0 / 2,1 ok | **P2 M-06** (Brüstung niedrig, Parkour-Absicht mit Lord klären) |
| Innenwand | 0,1 bis 0,2 m | Wand-Form 0,2 m | ok |
| Treppe | 1 Block hoch auf 1 Block Länge wie Vorbild (Blocktreppen 7 Days), 3 bis 6 Stufen je Block; Stufenzahl/-höhe nach Vorbild. Schrittmaß 2 Steigungen + 1 Auftritt 59–65 cm nur **Richtwert** (Ober-QS-Zusatz zu Nachtrag R, 8.12. 20:29: Vorbild-Raster geht vor) – Abweichung P2, kein Umbau bestehender Formen | 3 Stufen je Block (33/33 = 100 cm), POI-Außentreppe trf_2 25/50 | ok (Richtwert P2 M-45) |
| Geschosstreppe (Nachtrag S13) | **Steigung = Geschosshöhe** des Hauses (Regelfall 4 Blöcke) auf ebenso viele Blöcke Lauflänge (Blocktreppe 1:1 wie Vorbild) oder gewendelt/mit Podest; Treppenloch in der 1-Block-Decke so lang, dass über jeder Stufe ≥ 2,0 m lichte Kopfhöhe bleiben (Spieler 1,80 + Sprung); Brüstung am Treppenloch 0,9–1,0 auf allen offenen Seiten | Musterhaus/POI: Treppe über 3,25 | **P1 M-48** |
| Treppenfuß (Lord 8.12. 20:26, Nachtrag R) | Treppe reicht bis auf den Boden: Spalt unterste Stufe ↔ Boden/Gelände ≤ 2 cm; letzte Steigung ≤ Stufenhöhe der Treppe (bei 3 Stufen je Block ≤ 0,34 m); nie freier Abstand unter der ersten Stufe; Treppe steht nicht ab: angelehnt an Wand/Veranda/Sockel, Wange, Unterbau oder Pfosten bis zum Boden, keine offene schwebende Unterseite, keine lange freistehende Treppe weit vor der Fassade (Höhen am Hang über Podest/Sockel/gemauerte Stufen ausgleichen; Lord 20:27) | – (ab jetzt bei jeder Abgabe gemessen, auch Außentreppen am Sockel und am Hang) | Pflicht |
| Geländer, Brüstung | 0,90 bis 1,10 m | Geländer 0,95 | ok |
| Traufkante, Dachüberstand über Wegen und Türen | ≥ 2,20 m über Gelände bzw. Weg (Ober-QS 6.12. 23:22) | Schaubild-Haus F3 3,09 m | ok |
| Deckenplatte | 0,125 bis 0,25 m | 0,20 | ok |

### 3.3 Stationen, Möbel, Behälter

| Maß | Soll | Ist | Urteil |
|---|---|---|---|
| Arbeitshöhe Werkbank, Theke, Küchenzeile | **0,85 bis 0,95 m** | Code-Werkbank 0,90 ok; Fab-Werkbänke 0,85 / 0,89 | ok (M-07 erledigt) |
| **Möbel-/Stationsraster** (Lord 9.12. 13:30, Nachtrag S11) | Jede Art belegt die Zellen der Vorbild-Art (blocks.xml MultiBlockDim), Breite nach Raster (Reihenmöbel genau n,00 m), Tiefe und Höhe realistisch innerhalb der Zellen, Lage und Kollision auf dem Blockraster. Tabelle und Neuprüfung: **docs/MOEBEL_RASTER.md** | Neuprüfung 9.12.: Küche 0,80, Regale 1,07–1,13, waschbecken 1,22, schrank_gross H 2,27 | **P1 M-47** |
| Werkbank Grundfläche | passt in 2 × 1 Felder | 1,8 × 0,8 (Main.cs Werkbank) ok; Fab 1,52 × 0,89 ok | ok |
| Feuerstelle in Kamin/Herd (Lord 9.12. 06:06/06:06: „Feuer 1x1 Block, wie in der Vorlage“; Nachtrag S) | Feuer = 1 Block (Vorbild campfire ohne MultiBlockDim). Kamin mit Feuer = **freie Rasterzelle 1,0 × 1,0 × 1,0 m** im Blockraster: Öffnung licht ≥ 1,0 b × 1,0 h, Tiefe ≥ 1,0, Boden der Zelle = Fußboden (Herdplatte bündig), Kollision des Kamins hohl (nur Rahmen), Feuer setzbar per Blick auf die Zelle. Sichtbares Feuermodell bleibt in der Zelle (Ø ≤ 0,95 m, Flammen ≤ 1,0 m). Bauform: Herd-/Kaminrahmen um die Zelle (z. B. 3 b × 2 h Blöcke Ziegel/Stein, Sims auf 1,1–1,3 m über der Öffnung), Rauchabzug darüber. Offene Kamine ohne freie 1×1×1-Zelle (z. B. kamin_1 0,50 × 0,56 × 0,40) werden **nicht eingesetzt, auch nicht als Deko**, bis der Brennraum umgebaut ist (Ober-QS 9.12.); geschlossene Öfen mit Tür (ofen_alt): keine Feuerstelle, nur Glut als Effekt (Ober-QS 9.12. 05:08Z) | Lagerfeuer im Code: Steinkranz Ø ≈ 1,36 m (Main.cs Lagerfeuer, Radius 0,55 + 0,13) ragt aus der Zelle | **P1 M-46** Feuermodell in 1×1-Zelle; Kamine nach Regel neu |
| Amboss als Station (Schmiede) | Ambossbahn **0,75 bis 0,80 m** (Knöchelhöhe bei 1,80 m), sonst nur Deko (Ober-QS 7.12.) | Fab amboss_1 0,70, amboss_3 0,66 | **M-25** (Klotz erhöhen) |
| Schmiede | passt in 2 × 1 bis 2 × 2 | 1,4 × 1,0 × 1,0 | ok |
| Chemiestation | passt in 2 × 1 bis 3 × 1 | 1,4 × 0,9 × 0,7 | ok |
| Lagerfeuer | passt in 1 × 1 | 0,9 × 0,9 | ok |
| Kisten, Lagerkiste | passt in 1 × 1 × 1 | Lagerkiste 1 Feld (PR #13) | ok |
| Schrank, Spind, Kühlschrank | 1 bis 2 Felder breit, **1,8 bis 2,0 m hoch**, 0,5 bis 0,7 tief | 1,0–1,4 × 0,5–0,6 × 1,9–2,0 (WorldGen.cs Möbel) | ok |
| Tisch | 0,72 bis 0,78 m hoch | 0,75 | ok |
| Sitzhöhe Stuhl, Bank | 0,42 bis 0,48 m | Stuhl 0,46, Bank 0,45 (Seating.cs) | ok |
| Sitzhöhe Sessel, Sofa | 0,38 bis 0,45 m | 0,42 | ok |
| Sitztiefe | Stuhl ≥ 0,38, Bank mit Lehne ≥ 0,35, Bank ohne Lehne 0,25 bis 0,35, **Sofa 0,80 bis 1,00 m Gesamttiefe** | Fab sofa_holz **0,55** tief, bank_holz **0,29** tief | **P2 M-08** |
| Augenhöhe sitzend | 1,15 bis 1,25 m | Sitz + 0,74 = 1,16 bis 1,20 | ok |
| Sofa Breite | 2 bis 3 Felder | 2,0 (Generator), Fab 1,78 | ok |
| Bett | 2,0 × 0,9 bis 2,0 × 1,8, Liegefläche 0,45 bis 0,60 hoch | 2,0 × 1,4 × 0,55 | ok |
| Kamin (Station) | Feuerraum-Unterkante 0,0 bis 0,5 m, Breite 1 bis 2 Felder, Tiefe ≤ 1 Feld | Fab kamin_1 1,38 × 1,15 × 0,82 ok; kamin_2 1,78 × 3,86 × **2,65 tief** | **P2 M-09** prüfen, ob Sockel/Schornstein mitgemessen |
| Herd, Ofen | 0,85 bis 0,95 m hoch | Fab Gasherd 0,90, Öfen 0,83 | ok |
| Amboss | Arbeitsfläche mit Block 0,7 bis 0,9 m | Fab amboss_1 0,70; amboss_2 0,26 (Tischamboss); amboss_4 0,13 breit | Hinweis: amboss_2 nur mit Klotz |

### 3.4 Straße, Fahrzeuge, Licht, Natur

| Maß | Soll | Ist | Urteil |
|---|---|---|---|
| Pkw / Limousine | 4,2 bis 5,0 lang, 1,7 bis 1,9 breit, 1,4 bis 1,5 hoch | Wrack 4,4 lang (RoadProps.cs) | ok |
| Geländewagen | 4,5 bis 5,2 × 1,8 bis 2,0 × 1,8 bis 2,0 | Fab 5,00 × 1,93 × 1,93 | ok |
| Lkw | ≤ 2,55 m breit ohne Spiegel, ≤ 3,0 mit Spiegel, ≤ 4,0 hoch | Fab ZIS 2,29 ok; **Schwerlaster 3,64 breit** | **P1 M-10** |
| Motorrad | 2,0 bis 2,3 lang, 0,7 bis 0,9 breit (Lenker) | Fab 2,20 × 1,00 | ok (Spiegel) |
| Bushaltestelle | Dach 2,4 bis 2,8 m, mit Schild bis 3,5 | Fab 3,27 bis 3,49; Nr. 5: 6,67 × 4,33 × 4,62 | **P2 M-11** Nr. 5 prüfen |
| Straßenlaterne | 4 bis 10 m | Fab 4,4 bis 8,0 | ok |
| Wandlampe | Montagehöhe 1,8 bis 2,2 m | – | – |
| Tischlampe | 0,3 bis 0,6 m | – | – |
| Bäume | Laubbaum 8 bis 25 m, Fichte 12 bis 35 m, Stammfuß 0,3 bis 0,8 m | Fichte 12,6 m × Maßstab, Stamm 0,48 (TreeModels.cs) | ok, Spanne im Generator nachweisen |
| Felsen | frei | – | – |

### 3.5 Ich-Perspektive, Waffen, Hände

| Maß | Soll | Ist | Urteil |
|---|---|---|---|
| Waffen-Grundmodell | Maßstabs- und Gegenlichtbild: Waffe füllt mindestens 0,6 der Bildbreite (neue Abgaben ab 7.12., Ober-QS). 1 : 1 zur echten Waffe, ±5 % (außerhalb P1); Echtmaß-Faktor aus mindestens drei Maßen (Gesamtlänge, Gehäusehöhe mit Magazin, Lauf), Variante benennen. Drei-Maß-Regel je Baugruppe: Lauf, Gehäuse mit Magazin und Schaft getrennt prüfen; weicht nur eine Baugruppe ab (z. B. Mod-Schaft), wird sie als eigenes Teil benannt und nicht das ganze Modell skaliert (Ober-QS 6.12., Fall SCAR) | 30 Waffen gemessen (Branch 9bleiu, ohne Anbauteile): Glock 21 0,21, Glock 17 0,20, M1911 0,22, MP9 0,40, MP5 0,62, P90 0,50, MG42 1,22, SVD 1,23, Kar98k 1,11, Mosin 1,31 m | ok |
| Anbauteile | 1 : 1, sitzen am Waffenpunkt | nur einzeln prüfbar | Bild je Teil (Bild-QS) |
| Arme Spielerfigur (Ich- und Außenansicht gleich) | Gelenkmitte Schulter–Handgelenk 0,54 bis 0,60 m (Oberarm 0,29 bis 0,33, Unterarm 0,24 bis 0,27), Hand 0,18 bis 0,205 m (Ober-QS: 0,203 bei 1,80 m zulässig); Ego-Arme nie allein strecken; Hand am Netz messen (Handgelenk bis Mittelfingerspitze), nicht am geschätzten Knochenende des Blender-Imports; Fingerglieder Grund:Mittel:End ≈ 1 : 0,6 : 0,45 | v1: Oberarm 0,252, gesamt 0,514; **v2: Oberarm 0,320, Unterarm 0,267, Hand 0,203** (assets/spieler/v2); **v2.1** gleiche Maße, Fingerglieder 46/28,5/20,6 mm, einzige Spielerfigur | ok, M-13 erledigt |
| Abstand Auge–Griff | Pistole 0,40 bis 0,55 m, Gewehr im Anschlag 0,25 bis 0,35 m bis Wange | – | bei Abgabe messen |
| Sichtfeld | 80° Standard (70 bis 100° wählbar); ein einziges Viewmodel-Sichtfeld für alle Ego-Waffen: **55° senkrecht** (WeaponRig vm_fov, Animations-Regie und Waffen-Thread vereinbart, A1 Runde 3), Waffe darf nicht verkleinert werden | 80° (Player.cs:62) | ok |

## 4. Prüfablauf

1. Jede Abgabe mit Modell, Möbel, Station, Fahrzeug, Lampe, Block, POI, Figur, Waffe oder Ego-Animation bekommt im QS_CHECK.md die Zeile **„Maßstab: gemessen nach docs/MASSSTAB.md“** mit den Maßen B × H × T in Metern.
2. Vorschaubild mit **Maßstabsfigur**: die 1,80-m-Spielerfigur oder ein 1-m-Block steht daneben (Vorschau-Szene des TA).
3. Der Maßstab-Wächter misst nach (Hüllquader aus dem GLB, Werte im Code), vergleicht mit dieser Tabelle und meldet FREI oder GESPERRT an die Ober-QS.
4. Befunde gehen an den liefernden Thread, die Kennung lautet M-nn.

## 5. Befundliste

| Nr. | P | Befund | An |
|---|---|---|---|
| M-01 | P1 | Geduckt 1,15 m: Spieler passt nicht durch einen 1-Block-Spalt, im Vorbild schon. Soll ≤ 0,95 m, Augenhöhe geduckt etwa 0,80 m. | Spiel-Thread |
| M-02 | P2 | Frauen-Zombies aufrecht 1,45 bis 1,59 m, also 0,81 bis 0,88 × Spieler. Vorbild-Untergrenze 0,90. Soll ≥ 1,62 m. | Spiel-Thread (zombies.json), Animation |
| M-03 | P1 (nur noch übrige Gebäudearten; Hütte/Wohnhaus/Tankstelle aus Blöcken, poi-v1-r2) | Alter Hausgenerator: Geschoss 3,10 m, Tür 1,30 × 2,25, Wand 0,30, nicht im 1-m-Raster. Entfällt, sobald POIs aus Blöcken (PR #18) die alten Häuser ersetzen. | POI-Designer, Spiel-Thread |
| M-04 | P1 | Form „tuer“ (Türrahmen) hat in jedem Feld einen Sturz bei 0,88 m. Gestapelt (Starthaus, Main.cs:389) bleibt nur 0,88 m Durchgang. Soll: Türrahmen unten ohne Sturz, oben mit Sturz, lichte Höhe ≥ 1,875 m. | Block-Designer, Spiel-Thread |
| M-05 | P2 | Türöffnungen ½ Block (to_4_*) sind 0,50 m breit und damit nicht begehbar. Im Formenmenü so kennzeichnen. | Block-Designer |
| M-06 | erledigt | POI-Fenster Brüstung 1,0 / Sturz 2,0 (poi-v1-r2). | POI-Designer |
| M-07 | erledigt | Fab-Werkbänke jetzt 0,85 / 0,89 (×1,10 / ×1,08). | Asset-Verteiler |
| M-08 | P2 | Fab-Sofa 0,55 m tief, Fab-Bank 0,29 m tief: zu flach zum Sitzen. | Asset-Verteiler, Sitzmöbel |
| M-09 | erledigt (Einschränkung) | Fab-Kamin 2: 1,78 × 3,86 × 2,65, höher als ein 3-m-Geschoss → nur Deko im Freien oder in Hallen, im Katalog vermerkt (Ober-QS 6.12. 22:59). | Asset-Verteiler |
| M-10 | P1 | Fab-Schwerlaster 3,64 m breit, Lkw höchstens 2,55 m plus Spiegel. | Asset-Verteiler |
| M-11 | P2 | Fab-Bushaltestelle 5 mit 6,67 × 4,33 × 4,62 m prüfen. | Asset-Verteiler, Welt |
| M-12 | P2 | Zombies TF7, TF8, TF10: Hüllquader im GLB nicht messbar (Skin). Größe im Spiel nachweisen. | Asset-Verteiler |
| M-13 | P1 | Spielerfigur: Oberarm 0,252 m statt 0,29 bis 0,33 (Gelenkmitten), Arm gesamt 0,514 statt ≥ 0,54. Korrektur am Skelett der Spielerfigur für Ich- und Außenansicht gleich (Entscheidung Ober-QS 6.12.), nicht nur Ego-Arme strecken. | Animations-Regie, Asset |
| M-14 | P1 | Spielerfigur 1,765 m statt 1,80 ±0,01 (Master 04f). | Animations-Regie |
| M-15 | P2 | Händler v3: Oberarm 0,272 m, Soll bei 1,76 m etwa 0,28 bis 0,32. | Animations-Regie, Asset |
| M-16 | erledigt | Fab-Kiste jetzt 1,00 × 0,66 × 0,67 (1 Feld), Maßstabsbilder nachgeliefert. | Kisten-Thread |
| M-17 | erledigt / P2 | SCAR-H (7,62, 20er-Magazin): Lauf 0,41 bei Faktor 1,0 (Soll 0,406), Gehäuse+Lauf frei. Gesamt 0,822 nur durch Schaft → Teil „kurzer Schaft (Mod)“. P2 offen: Standardschaft in Echtlänge (eingeschoben ≈0,89 gesamt) nachliefern. Entscheidung Ober-QS 6.12. 22:56 | Waffen-Umwandlung |
| M-18 | erledigt (23:02, yMin 0,000) | Händler v3: yMin −0,03, Füße 3 cm im Boden → Fußsohle auf 0 (Liste D). | Asset |
| M-19 | erledigt | AR181: Drei-Maß-Tabelle nachgetragen (Lauf 0,25 vs 0,26), Schaft „Designschaft (Mod)“. | Waffen-Umwandlung |
| M-20 | erledigt (F3 86b98cc: Traufe 3,09) | Schaubild-Haus: Traufkante vor der Tür war ≈2,0 m (Überstand 1,0 m bei 1:1). Soll ≥2,2 m: Überstand kürzen oder Traufe höher. | Block-Designer, POI-Designer |
| M-21 | P2 | Winchester 1867/1873: 1038 mm, Variante offen (Karabiner 20″ ≈990, Büchse 24″ ≈1090; 1250 = Musket 30″). Lauf ersatzweise Mündungsmarker bis Gehäusefront messen, Variante danach festlegen. | Waffen-Umwandlung |
| M-22 | P2 | M4 Block II 11,5″ frei (Lauf 0,295/0,292, gesamt 0,651 ≈−4 %): Soll für Höhe mit Magazin (Magazinart) und Schaft fehlt; Höhe 0,216 gegen erwartet 0,23–0,24 – über −5 % = P1. | Waffen-Umwandlung |
| M-23 | erledigt (62273f7) / P2 | MP9/MP9N: Gehäuse 0,282 (eingeklappt 0,319 ≈ +5 %), Lauf ≈0,14 außen geschätzt; Abweichung nur im ausgezogenen Schaft 0,401 statt 0,523 → „Mod-Schaft (kurz)“, P2 Standardschaft. | Waffen-Umwandlung |
| M-24 | erledigt (yrgltu 62273f7) | M1911: Grundgehäuse 0,216 = Government, Höhe 0,146 (+4,3 %); Lauf mit Kompensator-Ansatz, Nachtvisier und Griffschalen als Mod-Teile benannt, nicht skaliert. | Waffen-Umwandlung |
| M-25 | frei mit Auflage (Ober-QS 00:31) | Fab-Ambosse: Bahn amboss_1 0,70, amboss_3 0,66; Soll als Station 0,75–0,80 (Knöchelhöhe bei 1,80) → Klotz höher. amboss_2 (0,26, ohne Klotz) nur Deko/Beute. | Asset |
| M-26 | gesperrt | Fab backofen_gross_rostig etwa doppelt zu groß (Ofenfenster 0,72 m, Faktor ≈×0,6): zurückgestellt, nicht verwenden. | Asset |
| M-27 | erledigt (grundgeruest-b41 63e93bbd: Werkbank 2 × 1 Felder, Raster 90°, StationFootprintTest) | Fab-Werkbänke (1,67 × 0,98 bzw. 1,12 × 0,81) belegen 2 Felder: beim Setzen beide Felder reservieren (Vorbild Werkbank 2×2×1 bzw. 2×1). | Spiel-Thread, Code |
| M-28 | erledigt / P2 | 870 Express ×0,892, M1897 ×0,881, 870 Magpul ×0,892 (gleicher Vorderteil wie Express, Abzug–Mündung +2,4 %, gesamt −4,6 %; SGA-Schaft kurz = Mod-Teil). P2 Laufmündung außen, Quelle M1897. Patronen = Requisit. | Waffen-Helfer |
| M-29 | erledigt / P2 | UMP45: Gehäuse+Lauf 437 mm gegen eingeklappt 450 (−2,9 %); Abweichung nur im Schaft → „Mod-Schaft kurz“, nicht skaliert; P2 Standardschaft. | Waffen-Helfer |
| M-30 | P2 | PPSh-41 (×0,9045 → 843) und Winchester 1867 (×0,9538 → 990, vorläufig Karabiner) nur nach Gesamtlänge skaliert: zwei weitere Maße nachweisen (Lauf, Trommel-Ø bzw. Patrone .44 Henry ≈35 mm). | Waffen-Helfer |
| M-31 | erledigt / P2 | M4 Modular als Kurzlauf-AR geführt (Upper 0,182, Lauf vor Upper 0,185, Magazin 0,140); P2 Benennung eher 8,5″ als 7,5″ (Laufverlängerung ≈25 mm im Upper). | Waffen-Umwandlung |
| M-32 | erledigt | FAL (Gesamt −0,6 %, Höhe 0,220, Lauf-Näherung nicht bewertet), MP5A5 „Schaft (Mod-Stellung)“. | Waffen-Umwandlung |
| M-33 | erledigt / P2 | Mossberg 590 18,5″ ×0,9212: Abzug–Mündung 0,660/0,651 (+1,4 %), gesamt +3,5 %; Schaft_Standard = „Mod-Schaft (lang, LOP ≈14,9″)“ (+7,4 %), P2 Echtschaft. | Waffen-Umwandlung |
| M-34 | erledigt (poi-v1-r3, Stand 7c8b59c: Figur an der Tür in der Fassadenebene) | POI-Fassadenbilder poi-v1-r2: Maßstabsfigur steht vor dem Sockel statt in der Fassadenebene (wirkt ≈15 % zu groß); Maße selbst ok. | POI-Designer |
| M-35 | erledigt (0adab28: Rand 2,23 m, Test je Vordachzelle ≥2,20) | POI Runde 3 (g9tovz e954e9db): Veranda-Pultdach lichte Höhe am Rand 2,00 m über dem Zugang zur Haustür (Richtwert Traufkante über Wegen/Türen ≥2,20 m, 3.2). Vorschlag: Platten außen ab 2,25 m (z. B. Plate(2,5)/(5,8) statt (0,4)/(4,8)). Anbau-Traufe 3,0 m, Geländer 0,95 m, Fenster 1,0/2,0 m ok. | POI-Designer |
| M-36 | erledigt (7c8b59c1: immer 6 lang, Tor zur Front, 5,75 m Fahrlänge, Test) | POI-Garage (g9tovz 87935f2d/0adab28, PoiBlocks.Wing): Fahrtrichtung zu kurz für ein Auto. Tor in der Außenwand: 4 Zellen tief ≈3,25 m licht; Tor in der Hausfront mit Länge 5: ≈4,25 m licht. Soll: Einfahrtslänge ≥6 Zellen (≈5,25 m licht, Pkw 4,5–5 m, Vorbild Polizeiauto 5 Blöcke), Breite ≥3 m licht. Tor 3×2 m ok, Traufe 3,0 ok. | POI-Designer |
| M-37 | erledigt (g9tovz 07132a16: Laibung volle Wandteile, Öffnung 1,00 m, mit Türblatt 0,91 m, Test) | POI v1 r3 (7c8b59c): Haustür, Anbautür lichte Breite 0,75 m zwischen ¼-Wänden (QS_CHECK Liste M). Soll ≥0,80 m (3.2). Vorschlag: Laibung je Seite ≤0,10 m oder Tür-Laibungsteil statt ¼-Wand an der Öffnung. | POI-Designer |
| M-38 | erledigt (07132a16: Tor 3 × 2,50 m, Sturz, Test) | POI-Garagentor 3 × 2,0 m; Tabelle 3.2 nennt Garagentor 3 × 3 bis 5 × 3 (Vorbild). Bei Freigabe M-36 übersehen. Soll (Ober-QS 7.12.): Pkw-Garagentor licht ≥2,20 m hoch, ≥2,50 m breit. | POI-Designer, Ober-QS |
| M-39 | erledigt (g9tovz 23ed53b: Tor 3 × 3 ohne Sturz, Test) | Garagentor (g9tovz 07132a16): 3 × 2,50 m mit Sturz q_r8_r4_m2. Lord 8.12.: Öffnungen in ganzen Blöcken wie 7 Days → Tor 3 × 3 Blöcke ohne Sturz (Garagenwand mindestens 3 hoch, Traufe dann über 3,0). | POI-Designer |
| M-40 | P2 (teilweise: PR #33 0dc09e07 Tür 1×2, Doppeltür 2×2, Luke, Glas, Garagentor 3×3 Maße ok; fehlen 4×3, 5×3, Rolltore, Kellertür, Zauntor, großes Tor, Bilder mit Figur) | Türen/Tore als Blöcke fehlen (Block-Designer 8.12.): Katalog hat nur Teilöffnungen (tuer, to_*, fo_*) = Deko; Schaubild-Haus F3 Tür 2 × to_7_8_r. Soll: mehrzellige Tür-/Torblöcke in allen Vorbildgrößen (M2-27h), Blatt füllt Block (Fuge ≤ 2 cm), offen ≥ 0,80 × 1,875 licht, Klinke 1,00–1,05, Glasblock 1 × 1. | Block-Designer |
| M-41 | erledigt (r4d, 8.12.: Rampe nur ≤ 0,20 m, sonst gemauerte Stufen, Zufahrt angeschüttet) | POI-Garage (g9tovz 0750e80d): Einfahrtsrampe bis 0,5 m auf 1 m (≈27°). Zu Fuß ok; für Fahrzeuge ≤ 0,25 m je Zelle (Rampe über 2 Zellen), sobald Fahrzeuge kommen. | POI-Designer |
| M-42 | P2 | Chemiestation Grundfläche 2 × 1 Felder (Craft.Footprint, 63e93bbd); Vorbild 3 × 2 × 1 → 3 × 1 Felder. | Spiel-Thread |
| M-43 | erledigt (Code b2389d64, 8.12.: Tore 4 × 4 / 5 × 4, Halle 2 Geschosse = 6 m, Sturz Stahlbeton; Bild mit Figur folgt in Runde 2) | Feuerwache (06j43o 2c69193): Fahrzeughallentore 3 × 3; Löschfahrzeug ≈ 2,55 breit × 3,3 hoch passt nicht. Soll 4 × 4 bis 5 × 4 (Rolltor-Vorbild 5 × 4), Halle licht ≥ 4 Blöcke. Polizeiwache 3 × 3 ok. | POI-Bauer 3 |
| M-44 | erledigt (gs9sol bbfee27a: Clear() prüft Gelände/Fahrbahn, alle 3 Leiter, Test) | Strommasten/Freileitungen (gs9sol d8ef0a5b, Stadtbild 3.1): Mast 7,8 m ok, Leiter 7,55 m mit Durchhang ≤ 0,70 m ok. Hausanschluss 6,7 m → 3,6 m mit Durchhang 0,35 m hat in der Mitte ≈ 4,8 m und kann die Straße kreuzen; die Prüfung Clear() misst nur Häuser, nicht Gelände/Fahrbahn. Soll: über Fahrbahn ≥ 5,0 m (Lkw 4 m + Rand), sonst ≥ 3,5 m über Gelände, im Test geprüft. | Stadtplaner |
| M-45 | P2 (Richtwert, kein Umbau) | Treppen-Schrittmaß 59–65 cm (Ober-QS-Zusatz Nachtrag R): bestehende Treppen 100 cm nach Vorbild-Raster – zulässig. Neue Formen dürfen passende Varianten anbieten (z. B. tr_5 20/20 = 60 cm, Geschosstreppe 3×5 mit 17 Stufen); P1 bleiben nur Lords Punkte (bis auf den Boden ≤ 2 cm, nicht abstehend, Unterbau bis zum Boden). | Block-Designer (optional) |
| M-46 | P1 | Feuerstelle (Lord 9.12.): (a) Lagerfeuer-Modell Steinkranz Ø ≈ 1,36 m > 1 Block → in die Zelle (Ø ≤ 0,95); (b) Musterhaus: kamin_1 (Öffnung 0,50 × 0,56 × 0,40) kann kein 1×1-Feuer aufnehmen → nicht einsetzen (auch nicht als Deko), durch Herdkamin mit freier 1×1×1-Zelle ersetzen; Ersatz-Ziegelkamin (Musterhaus.cs Prop 1,6 × 1,2 × 0,6 + Stahlplatte 4 cm) hat gar keine Öffnung. | Spiel-Thread (a), POI-Designer/Asset (b) |
| M-47 | P1 | Möbelraster (MOEBEL_RASTER.md): k_unterschrank/k_schubladen/k_spuele/k_oberschrank B 0,80 → 1,00, k_eckschrank/k_oberschrank_ecke 0,80 × 0,80 → 1,00 × 1,00, regal_1/2/3 B 1,07–1,13 → 1,00 (regal_1 alternativ 2,00), waschbecken B 1,22 → ≤ 1,02 oder 2,00, schrank_gross H 2,27 → ≤ 2,02. Doppelbett: Vorbild 2×2 (bed02 2,1,2), Lord nannte 2×3, Klärung über Ober-QS. | Asset-Verteiler, Inneneinrichter |
| M-48 | P1 | Geschoss 4 Blöcke, je Haus 4–5 zulässig (Lord 9.12. 15:16, Nachtrag S13): Musterhaus, POI-Wohnhäuser und alle mehrgeschossigen POIs von 3 Zellen + 0,25-m-Decke (Geschoss 3,25) auf mindestens die 4-Block-Regel (3 licht + ≥ 1 Decke, nach Stil bis 5) umbauen; Geschosstreppen auf die Geschosshöhe (4–5 Blöcke), Treppenloch ≥ 2,0 m Kopfhöhe; Treppenformen 4-Block-Lauf (Block-Designer). | POI-Designer, POI-Bauer 1–3, Block-Designer |

## 6. Werkzeug

`tools/masstab/glbteile.py` (Datei über stdin): Hüllquader je Netzteil für die Baugruppenregel. `tools/masstab/glbbox.py <datei.glb ...>`: Hüllquader eines GLB in Metern (B, H, T), mit Knotentransformation. Anbauteile von Waffen lassen sich mit `--grund` ausblenden.
