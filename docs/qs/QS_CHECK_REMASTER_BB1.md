# QS_CHECK Remaster BB1: Original-Abgleich (Master v19 Kap. 04d)

Stand 16.12.2026. **Nur Software-Vorschau (eigener Z-Puffer-Renderer), kein Godot, kein Blender, kein Spielbild. Keine Note.**
Licht, Glanz, Normalkarten und Mipmaps sind damit nicht beurteilt. Die Rundungen wirken in der Vorschau facettiert, weil je Dreieck flach schattiert wird.
Zeichen: [x] wie Original bzw. vorhanden, [~] bewusst oder leicht anders, [ ] offen. Farben = Mittel der Albedo-Textur (R,G,B), "std" = Helligkeitsstreuung.
Tafeln (einspaltig, 1080 px, alt|neu mit gleicher Kamera): `docs/qs/bilder_remaster_bb1/tafel_dachrinne.jpg`, `tafel_attika.jpg`, `tafel_pfeiler_blende.jpg`.

## Dachrinnen und Fallrohre (27 IDs x 4 Zustände)
Form und Silhouette
- [x] Halbrund, Kasten, Rund gross/klein, Ecken auf Gehrung, Ablaufstutzen, Fallrohr-Knie, Auslauf, Bodeneinlauf: Masse je ID wie vorgemerkt (masse_m unverändert)
- [~] Halbrund hat zusätzlich einen hinteren Wasserfalz, Kasten eine Versteifungssicke (feine Linie)
- [~] Fallrohre haben unten zusätzliche Wulstringe, die das Original nicht hat
Details
- [x] Rinnenhalter mit Wandlasche und Schraube, Rohrschelle mit Wandplatte, Revisionsdeckel, Muffen
- [~] Laub in der Rinne schon im Zustand heil (einzelne Blätter), im Original nicht
Farbe
- [x] Zink: alt (138,151,147) std 5,3 -> neu (138,151,146) std 4,9 (vorher (150,156,160), neutralgrau); Rauheit 0,47 und Metall 0,76 wie alt
- [x] Halter anthrazit: alt (31,31,34) -> neu (33,31,33) (vorher (47,51,54))
- [~] Zink-Wolken etwas anders verteilt als im Original, feine Laufstreifen dazu
Gebrauchsspuren
- [x] braune Läufer im Anthrazitblech wie alt (an den schmalen Haltern kaum sichtbar)
- [x] ab verwittert Schlamm, Laub, feiner Rost; beschädigt Dellen; zerstört Durchhang und Loch (alt hat keine Zustände)
Kollision
- [x] Netz der Schale statt Quader (grob: 8 Segmente, ohne Wulst, Halter und Schellen), Knoten `-colonly`, höchstens 352 Dreiecke je Block
- [x] Behoben: die Knoten hiessen `-col`, Godot hätte das Kollisionsnetz sichtbar gelassen
- [ ] Kollision im Spiel nicht geprüft; Löcher im Zustand zerstört sind in der Kollision der Rinnen geschlossen

## Attika (6 IDs x 4 Zustände)
- [x] Silhouette: Putzaufkantung, gekantetes Abdeckblech mit Tropfkante, Gehrungen, Dachbahn mit Anpressleiste und Schrauben
- [x] Putz/Ortbeton: alt (138,135,128) std 7,0 -> neu (139,134,128) std 8,6, wolkig; Naht am Blockrand entfernt (Wolkentextur jetzt kachelbar)
- [x] Blech: alt (65,72,76) std 4,1 -> neu (65,72,77) std 3,7, wolkig (vorher (74,80,83), glatt)
- [x] Zinkleiste: alt (142,145,151), Rauheit 0,87 -> neu (141,145,151), 0,80 (vorher dunkler und spiegelnd)
- [~] Stossfalz als breiteres Stossblech mit zwei Fugen, an anderer Stelle als die dünne Naht im Original; Ecknähte kräftiger
- [~] Endstücke: Blechkappe geschlossen, im Original offenes Profil vor der Putzstirn
- [~] Feine Kratzer im Blech (neu, im Original keine)

## Eckpfeiler Ziegel
- [x] Silhouette: Sockel, 10 Ziegelschichten, Gesimsplatte mit vier Muttern, Stahlleiste hinten
- [x] Sockel eckiger und in Lagen (3 Lagen am Sockel, schräge Stossfugen, einzelne quer geteilte Steine) statt rundlicher Steine
- [x] Sockelfarbe: alt (98,84,65) std 17,3 -> neu (98,83,65) std 17,8
- [~] Sockel regelmässiger, weicher und weniger körnig als der Bruchstein im Original
- [x] Klinkerfarbe: alt (83,43,31) std 18,1 -> neu (83,41,30) std 18,9, Fuge braunrot-dunkel, einzelne helle Steine
- [~] Ziegel jetzt einzeln mit Fuge (plastisch); Fleckenbild kontrastreicher und gesprenkelter, weniger längliche Risse als im Original
- [~] Gesims: Abplatzer vorhanden, die feinen Laufstreifen des Originals sind im Zustand heil schwächer
- [~] Bruch im Zustand zerstört: Mörtelkern wirkt kantig und gezackt
## Vordach-Blende (1x1, 2x1, 3x1, Ecke links/rechts)
- [x] Silhouette: gekantetes Blech mit oberer und unterer Abkantung, gleiche Masse
- [x] Anthrazit: alt (62,65,72) -> neu (65,70,76); Schrauben verzinkt wie alt
- [~] Neu dazu: Deckfalz je Meter, Eckschrauben, Kratzer, Rost an den Kanten. Das Original ist eine glatte, einfarbige Platte; neu wirkt deutlich unruhiger
- [ ] Hinweis Vorabprüfung: `..._ecke_1x1_links_beschaedigt` steht 0,028 m über

## Vordach und Markise (übernommen aus p44, nicht erneut geprüft)
Alte GLBs ohne UVs erscheinen im Vergleich einfarbig; Textur-Merkmale aus den eingebetteten Texturen gemessen.

Vordach Wellblech 3x1
- [x] Silhouette: 146 mm Gefälle, vordere U-Rinne mit Wulst, Wandprofil anthrazit, Dichtung
- [x] drei Wandplatten mit zwei Schrauben, Nietköpfe am Wandprofil, Träger vorn
- [x] matt verzinkt (118,121,120) mit Zinkblume und dunklen Flecken; Rost ab verwittert
- [x] echte Wellen (13 je m), seitliche Randleisten
- [~] Blechschrauben auf den Wellen (neu)

Vordach Glas 3x1 und Ecke 1x1
- [x] drei Scheiben, dunkle Klemmleisten, Wandplatten, Rinne (gerade verzinkt, Ecke dunkler Stahl mit Überstand +-0,55 und Endkappen)
- [x] Acryl (192,193,193), Deckkraft 0,38, Materialname glas_vordach*
- [~] alt lag unter dem Glas je Feld eine geschlossene dunkle Alu-Platte (von unten schwarz); neu durchsichtig mit Sparren an den Feldgrenzen
- [~] Ecke: Dachfläche jetzt mit demselben Gefälle wie die gerade (alt flach gestuft); Rinne offener (U statt Kasten)
- [ ] die kurzen Stummel "strebe" (3 cm, unter der Dachfläche, unsichtbar) entfallen

Markise gerade 2x1
- [x] grauer Kasten (68,70,71) mit dunkler Wandschiene, zwei dunkle Halterfelder bei x +-0,8, Wandwinkel
- [x] Streifen 0,25 m: graubeige, dunkelrot, oliv, braun (Farben aus der alten Textur), Gewebe
- [x] Fallstab vorn; Gelenkarme (im alten Skript vorgesehen, im alten GLB nur als Klötzchen sichtbar)

Markise Ecke / Ende 1x1
- [x] Ecke: Wandprofil, Wandwinkel, Arm zur Ecke; Ende: Konsolkasten, grauer Frontbalken unten
- [~] alte Treppenstufen-Stoffbahn (einfarbig braun) ist jetzt eine glatte Streifenbahn wie bei der geraden, sonst kein Anschluss
- [~] Stoffwalze ergänzt, damit der Stoff nicht in der Luft beginnt
- [ ] alte open/close-Clips (nur Stoff 1,2 m nach oben) nicht übernommen
- [ ] Lochränder im Stoff leicht treppig

## Leistung (Zustand heil, Summe aller IDs; alt -> neu)
| Familie | IDs | Dreiecke sichtbar | Dreiecke Kollision | GLB-Grösse |
|---|---|---|---|---|
| Dachrinnen/Fallrohre | 27 | 14 512 -> 46 582 (3,2-fach) | 34 776 -> 4 240 | 331,0 -> 2,75 MB |
| Attika | 6 | 7 648 -> 3 714 | 596 -> 192 | 211,1 -> 0,68 MB |
| Eckpfeiler + Blende | 6 | 2 844 -> 10 520 (3,7-fach) | 964 -> 120 | 65,0 -> 1,15 MB |

Alle vier Zustände zusammen neu: Dachrinnen/Fallrohre 13,9 MB, Attika 4,5 MB, Eckpfeiler/Blende 5,9 MB.
**Keine FPS-Messung erfolgt**, weder Draw Calls noch Speicher im Spiel. Die Regeln aus Kap. 10d/13d sind damit nicht nachgewiesen.

## Master-Abgleich (v19 Kap. 04d)
- [x] gleiche IDs und Masse, je 4 Zustände, PBR (Albedo, Normal, ORM), Texturen aus CC0 bzw. eigen
- [x] Vorabprüfung: Dachrinnen 108 GLB 0 Fehler, Attika 24 GLB 0 Fehler, Eckpfeiler/Blende 24 GLB 0 Fehler (1 Hinweis, s. o.)
- [ ] Vorher/Nachher-Spielbilder, 7-Days-Vergleich, Godot-Import und Test: offen. Blöcke bleiben vorgemerkt bis zum Spieltest
- [ ] Ausserhalb dieses Auftrags aufgefallen: die 12 Kiosk-GLBs haben am statischen Netz Knoten `-col` (vermutlich sichtbares Kollisionsnetz). Ursache: `familie.py` setzt `LS_COLNAME` standardmässig auf `-col`
