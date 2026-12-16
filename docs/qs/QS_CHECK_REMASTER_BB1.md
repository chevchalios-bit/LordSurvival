# QS_CHECK Remaster BB1: Original-Abgleich (Master v19 Kap. 04d)

Stand 16.12.2026. **Nur Software-Vorschau (eigener Z-Puffer-Renderer), kein Godot, kein Blender, kein Spielbild. Keine Note.**
Licht, Glanz, Normalkarten und Mipmaps sind damit nicht beurteilt. Die Rundungen wirken in der Vorschau facettiert, weil je Dreieck flach schattiert wird.
Zeichen: [x] wie Original bzw. vorhanden, [~] bewusst oder leicht anders, [ ] offen. Farben = Mittel der Albedo-Textur (R,G,B), "std" = Helligkeitsstreuung.
Tafeln (einspaltig, 1080 px, alt|neu mit gleicher Kamera): `docs/qs/bilder_remaster_bb1/tafel_dachrinne.jpg`, `tafel_attika.jpg`, `tafel_pfeiler_blende.jpg`.

## Dachrinnen und Fallrohre (27 IDs x 4 Zustände)
Form und Silhouette
- [x] Halbrund, Kasten, Rund gross/klein, Ecken auf Gehrung, Ablaufstutzen, Fallrohr-Knie, Auslauf, Bodeneinlauf: Masse wie vorgemerkt (masse_m um höchstens 3 mm nachgeführt, weil Rundprofile jetzt echte Kreise sind)
- [~] Halbrund hat zusätzlich einen hinteren Wasserfalz, Kasten eine Versteifungssicke (feine Linie)
- [~] Fallrohre haben unten zusätzliche Wulstringe bzw. eine Steckmuffe, Rinnen einen Stossfalz, die das Original nicht hat
- [x] Nachbesserung "sieht nach Low Poly aus": Ursache Segmentzahl (Rohr 14, Wulst 8/5/4, Drehkörper 14, Bögen 6 Schritte, Halbrund 16) und Normalen-Knick an der Ringnaht (einseitige Ableitung in netz()), nicht glbbau. Jetzt Vollumfang 32 (Halbrund 24, Gross/Klein 48), Bögen 12 Schritte, Normalen über die Naht geschlossen, harte Kanten erst ab 50 Grad, Kastenkanten mit 6 mm Biegeradius
- [x] Wasserläufer/Patina am Ablaufstutzen; Blätter stechen nicht mehr durch den Rinnenboden
- Nahbild (Vorschau, kein Spielbild): `docs/qs/bilder_remaster_bb1/nah_dachrinne.jpg`, Blender Cycles mit vollem PBR und HDRI (`E:\LordSurvival\_arbeit\pbr_vorschau.py`)
- [~] Keine Alpha-Blend-Geometrie: Patina, Schmutzkante, Wolken in Albedo/Normal/ORM eigener Flächentexturen (`ls_zink_aussen/innen/wulst/rohr/kasten`, je Zustand) eingebacken, Halterrost deckend; Sediment als deckender Körper mit Höhe; Laub als MASK-Karten; Stossdellen 4-5,5 mm
- [~] Gebrauchsspuren heil als weiche Alpha-Auflagen (BLEND, `ls_spur_*`): Patina-Läufer, Schmutzkante an der Wulst, Sediment, Kantenrost; dazu Moospolster, Lötwulst am Knie, zwei flache Stossdellen am Rohr, Schelle mit breiter Wandplatte und Rost. Transparenz-Sortierung und Kosten im Spiel ungeprüft
Details
- [x] Rinnenhalter mit Wandlasche und Schraube, Rohrschelle mit Wandplatte, Revisionsdeckel, Muffen
- [~] Laub in der Rinne schon im Zustand heil (einzelne Blätter), im Original nicht
Farbe
- Texturquelle Original: Herkunft der Zinktextur nicht belegt (kein Erzeugerskript, keine Lizenzangabe), wie Fab behandelt, keine Pixel im Repo. Ersatz ambientCG Metal027 (CC0), an Kennzahlen angeglichen; textur_quelle="fab-angeglichen:Metal027 ..."
- [x] Zinkblumen als eigene prozedurale Voronoi-Lage (Zelle 2,4 mm, Streuung am Original orientiert, auch in der Rauheit) über Metal027; Halter mit Rostflecken, Abrieb, Niet-/Schraubenköpfen und Fase; Stossfalz ohne Glanzkante mit feiner Schattenfuge
- [x] Halter anthrazit: alt (31,31,34) -> neu (33,31,33) (vorher (47,51,54))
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

Nachbesserung Dachrinnen/Fallrohre, alle 108 GLB (vorher -> nachher): 197 200 -> 1024232 Dreiecke, GLB 13,9 -> 29,20 MB plus 5,53 MB gemeinsame Texturen, grösste GLB 0,21 -> 0,56 MB; nur heil: 46 582 -> 303004 Dreiecke, 8,31 MB GLB. LOD-Stufen erzeugt erst der Godot-Import (ungeprüft).

Alle vier Zustände zusammen neu: Dachrinnen/Fallrohre siehe oben, Attika 4,5 MB, Eckpfeiler/Blende 5,9 MB.
**Keine FPS-Messung erfolgt**, weder Draw Calls noch Speicher im Spiel. Die Regeln aus Kap. 10d/13d sind damit nicht nachgewiesen.

## Master-Abgleich (v19 Kap. 04d)
- [x] gleiche IDs und Masse, je 4 Zustände, PBR (Albedo, Normal, ORM), Texturen aus CC0 bzw. eigen
- [x] Vorabprüfung: Dachrinnen 108 GLB 0 Fehler, Attika 24 GLB 0 Fehler, Eckpfeiler/Blende 24 GLB 0 Fehler (1 Hinweis, s. o.)
- [ ] Vorher/Nachher-Spielbilder, 7-Days-Vergleich, Godot-Import und Test: offen. Blöcke bleiben vorgemerkt bis zum Spieltest
- [ ] Ausserhalb dieses Auftrags aufgefallen: die 12 Kiosk-GLBs haben am statischen Netz Knoten `-col` (vermutlich sichtbares Kollisionsnetz). Ursache: `familie.py` setzt `LS_COLNAME` standardmässig auf `-col`

## Wellblech-Vordach (P1) und Stahlstützen (p45_vordach_stuetzen.py)
92 GLB in `game/assets/neue_bloecke/bb1/vordach_p1/`, vorgemerkt in `vorgemerkt_bb1_vordach_p1.json`. Alte IDs mit je heil/verwittert/beschaedigt/zerstoert; `_truemmer`, `_schief`, `_abgeknickt` neu gebaut. `gerade_3x1` (p44) und die Stahl-Blende sind nicht angefasst.

Texturquelle Original: selbst erzeugt (Wellblech `wbmat.wb_mat`, Stahl und Dichtung `cc0mat.flach`, einfarbig). Genau diese wiederverwendet, keine Fab-/Megascans-Daten, nichts aus alten GLBs.

Merkmalliste (alt -> neu, gleiche Kamera, `bilder_remaster_bb1/tafel_vordach_p1.jpg`, Cycles-PBR-Vorschau, kein Spielbild):
- [x] Wellblech 13 Wellen/m, 4 % Gefälle, 1 m tief, Wand bei z=0; Grundfarbe aus derselben Textur, grün/blaugrau/rost wie alt
- [x] Wandwinkel stahlgrau (120,124,130) mit schwarzer Dichtung (28,28,30) und Schrauben
- [x] Schraubenreihen im alten Raster 0,19 m auf den Wellenbergen
- [x] Seitenrinne, Stirnblech (Ende), Seitenwand (Innenecke), Fallrohr mit dunklen Schellen (Aussenecke)
- [x] Stützen: Rohr/rund/IPE, Fussplatte (62,66,72), vier Bolzen, Rippen, Kopfplatte, Gabel, Konsole; Rost-Stütze (118,78,52)
- [~] neu: C-Pfetten, U-Sparren, Wandkonsolen mit Diagonalstrebe, Tropfkante, Kantenverschleiss, Schweissraupen
- [x] Konsolen: Wandplatte mit Knotenblech und Untergurt, Unterkante y 0,755, Bauhöhe 0,23 m wie im Original
- [~] Rinne jetzt U-Profil mit Wulst wie p44; Blech endet in der Rinne statt darüber
- [~] Rohrstütze mit runden Ecken (glatte Normalen), Rundteile an Stützen 32 Segmente; kleine Schrauben bleiben Sechskant
- [x] Zustände: Rost gewachsen: Fahne von jeder Schraube ins Wellental hangabwärts, unterbrochen an Tropfkante und Überlappstoß, dazu Stützenfuß; Farbvariante rost = stärkste Stufe davon statt der alten runden Flecken, in die Texturen eingebacken (keine Flecken, keine Alpha-Blend-Geometrie); Heil leicht gebraucht
- [x] `_abgeknickt`: Knick bei 2,16 m um 60 Grad in der Zellendiagonale als gestauchtes Profil (Querschnitt oval eingedrückt, Falte innen, weicher Bogen); bleibt in der Zelle (Original knickt bei 1,55 m stärker und ragt hinaus)
- [x] `_truemmer`: Tafeln so groß wie im Original (ca. 1,0 x 0,92 m), in der Grundfläche, Rost an Kanten und Schraublöchern
- [ ] Helligkeit passt nicht zum 3x1 aus p44 (dort dunkleres Zink und anthrazit): P1-Originaltextur hatte Vorrang
- [x] Leistung: höchstens 8000 Dreiecke je Block (4x1 verwittert); Vorabprüfung 0 Fehler; `extras.textur_quelle` = selbst erzeugt, kein Fab/Megascans
- [ ] Tiefe 1,0 m gegen 0,78 m beim 3x1 (stand schon so im Original)

Prüfung: `vorab_pruefung` 92 GLB, 0 Fehler, 11 Hinweise (alte Zustands-IDs ohne eigene vier Zustände, ein Überstand 0,049 m an der schrägen Konsole). Neue Ausnahmen: `stahlstuetze_rohr_gabel_1x3_verwittert/_beschaedigt` (Höhe 3,128 m wie das Original). Grösste GLB 399 788 Byte, zusammen 16,6 MB. Godot-Import, Spielbilder, 7-Days-Vergleich und FPS-Messung: offen.
Leistung (21 gleichnamige IDs ohne Zustands-Zusatz, alt -> neu): sichtbare Dreiecke 47 660 -> 57 500, Kollisionsdreiecke 1 980 -> 528, GLB 5,06 -> 2,98 MB.
