# POIs aus Blöcken (Board M2-27 Schritt 3–4, Master v18 01d, 04d, 09)

Stand 7.12.2026 (Runde 3), POI-Designer. Erste Version: **Hütte, Wohnhaus (eingeschossig), Tankstelle**, je in drei Zuständen. Nur Welten ab Generator `ls-gen-3.0`; ältere Spielstände behalten ihre Bauteil-Häuser.

## Aufbau

- `World/PoiPlan.cs` (Teil von `WorldGen`): legt alle Gebäude (außer Stadtblöcken) ins 1-m-Raster (ganze Meter, Grundriss-Ecken auf x,5, Boden ganzzahlig), setzt Tür und Fenster auf Wandzellen, Trennwände auf Zellmitten, Tankstellen (Raststätte, 80 % der Kleinstädte, 25 % der Dörfer) und den Zustand je Gebäude (`Building.State`, Startwerte in `RollState`, Feinregeln je Biom/Lage übernimmt der Welt-Designer in W3).
- `World/PoiBlocks.cs`: `Design()` entwirft das Gebäude als Zellen aus dem gemeinsamen Blockkatalog (keine Szene, testbar), `Build()` schreibt sie als `PieceKind.Shaped` mit `Block >= 0` in die Orts-Structure. Dort laufen Abschnitts-Kollision (16 m), Zerstörungsstufen und Krater wie bei Spielerbauten.
- Raster: Außenwände sind Viertelwände `q_r8_r8_m2` (0,25 m, 0,375–0,625) auf der Zellmitte, Ecken `wv_em_4`, Anschlüsse `wv_t_4` (gleiche Stärke, keine Fuge), Fundament volle Betonblöcke bis ins Gelände, Boden = Oberkante Fundament. Geschoss 3 Zellen. Tür 1 × 2 Zellen mit Außentreppe (`trf_2_4`/`trf_2_0`, 0,25 m Stufen) bis zum Gelände, Fenster 1 × 1 m über 1,0 m Brüstung als Sprossenfenster `sf_k_m` mit Glasscheibe (`Mat.Glass`, zerbrechlich).
- Dach: Satteldach wie Schaubild Haus (BlockShowcase): Dachplatten `dp_0_8_2` an Traufe und Ortgang, im Dachraum Schrägen, Dachüberstand `dpu_2` vor der Traufe (0,9 m ab Wand), Zwickel `dpz_2` unter jedem Zellübergang (glatte Untersicht), Ortgang 0,375 m. Giebel aus Viertelwänden, Giebelwand `r_0_8_vm`, Spitze `gwf_4_m`. Innen schließt ein Deckenstreifen (`q_r8_r4_r2`, nur zur Hausmitte) zwischen Wand und Decke. Schornstein aus Ziegel über dem First mit Abdeckplatte. Dach vorerst Holz (Blech auf Schrägen überbelichtet, Dachziegel-Material folgt). Tankstelle: Flachdach mit Attika, Vorplatz aus Beton, Vordach aus Blech auf Stahlstützen (4 m licht), Zapfinseln mit Zapfsäulen.
- Decke: Material nach Spannweite (Holz, sonst Beton, Stahlbeton, Stahl), gleiche Regel wie beim Spieler.

## Gestaltungsregeln (Lord 7.12.: „mehr wie 7 Days, keine viereckigen Schuhkartons“)

Jede Vorlage braucht einen gegliederten Baukörper. Vorbild sind die Häuser aus 7 Days to Die, eigene Umsetzung, nichts kopiert.

- Grundriss nie nur ein Kasten: Veranda, Anbau, Vordach, Erker oder L-/T-Form. Diese Teile werden vom Bauplatz abgezogen (`PoiPlan.Articulate`), Abstände zu Nachbarn und Straßen bleiben.
- Dachüberstand an Traufe und Ortgang, Schornstein, Fenster mit Rahmen und Glas, Tür mit Stufe vor dem Sockel.
- Stand Runde 3: Wohnhaus mit Holzveranda (2 Zellen, Pfosten, Geländer, Pultdach) in rund 75 % der Fälle, Anbau mit Pultdach an einem Giebel (Schuppen mit eigener Tür und Werkstattkiste, wo der Grundriss lang genug ist), Schornstein immer; Hütte mit kleinem Vordach (1 Zelle) und Schornstein zur Hälfte.
- Nächste Stufen: L- und T-Grundrisse mit verschnittenen Dächern, Walmdach, Gauben, Erker, Garage, Zaun und Gartenmauer, Fensterläden, Gesims und Sockelleiste, Obergeschoss.

## Statik

Dieselbe Regel wie `BaseBuilder.Solve`: vom Boden senkrecht ohne Verlust, seitlich +1 je Zelle bis zur Spannweite des Materials, Dachformen tragen schräg von der Zelle darunter (Sparren-Regel, PR #15). Was nach dem Zustandsfilter keinen Halt hat, entfällt schon beim Erzeugen. Jedes Teil bekommt seine Träger (`Piece.Supports`, kreisfrei); fällt ein Träger, stürzt nach `Structure.Kill` alles darüber ein.

## Zustände (Master v18 01d)

| Zustand | Umsetzung |
|---|---|
| Gut erhalten, fluchtartig verlassen | alles steht, Scheiben ganz; Koffer und Reisetaschen (aus Teilen) hinter der Tür, ein umgekippter Stuhl |
| Zerstört | 70 % der Scheiben zerbrochen, 2–4 Wandlöcher, 1–3 eingebrochene Dachstellen (teils mit Decke), Schutt, 30 % der Möbel fehlen, Tür fehlt zur Hälfte |
| Völlig zerstört | Grundmauern 0–3 Zellen hoch, kein Dach und keine Decke, viel Schutt, 70 % der Möbel fehlen, keine Tür; Kisten bleiben |

Zustand gleich bei gleichem Seed, daher passt die Speicherung zerstörter Teile je (Ort, Teilnummer).

## Vorschau

Spiel-Vorschau-Szene des TA mit `--klasse LordSurvival.World.PoiVorschau`, Auswahl über `LS_POI=Art:Zustand[:Seed]`, Innenansicht mit `LS_POI_INNEN=1` (Punkt hinter der Tür am Ursprung, Blick nach −z), Fassaden mit `LS_POI_MITTE=1`. Sockel 0,45 m über der Vorschau-Ebene (`PoiBlocks.PreviewPlinth`, Außentreppe passt dazu). Maßstabsfigur 1,80 m an jeder Fassade und dreimal innen.

## Offen (nächste Stufen)

- P2: Wohnhaus groß mit Obergeschoss und Treppe aus Blöcken, Keller, Bauernhaus, Scheune, Schuppen. Bis dahin sind Blockhäuser eingeschossig.
- Möbel sind aus Teilen (Sofa mit Kissen, Zapfsäule mit Anzeige und Zapfpistolen), noch keine Fab-Modelle; echte Möbel mit Kollision nach Form, Sitzmöbel (#12), Kisten (#13), Deko auf Abstellflächen (M2-30).
- Türen in gut erhaltenen Häusern offen stehen lassen (braucht Speicherung des Türzustands ab Werk).
- Leistung: verdeckte Flächen zwischen Nachbarblöcken weglassen (PERF), Messung Innenstadt.

## Sockel und Gelände (Lord 8.12.)
- Keine umlaufende „Grundplatte“: Der Sockel schließt bündig mit der Fassade ab (Fundamentblöcke unter Außenwänden auf 0,625 m gekürzt, `q_r8_r8_r5`, Ecken `q_r8_r5_r5` in Lage 16|yaw), Sockel aus Ziegel.
- Gelände (ls-gen-3.0, `WorldGen.PadBuildings`): Abtrag und Aufschüttung auf 0,3 m unter Fußboden bis eine Geländezelle um das Grundstück, außen Böschung 1:2. Gras reicht bis an den Sockel; am Hang zeigt sich der Sockel höher.
- Referenzen: Lords Gebäudebilder aus 7 Days (7.12. und 8.12., nur projektintern). „Muss nicht exakt so aussehen, aber nach diesen Vorbildern, das gilt für alle Gebäude.“ Nichts nachbauen.
- Später: Bruchstein-Unterbau mit Pfeilern unter Veranden am Hang, befestigte Zufahrt vor der Garage, Wege zur Tür (mit Stadtplaner).

## Bau-Threads
Bauanleitung für alle Bau-Threads (Raster, Sockel, Öffnungen, Zustände, Prüfpunkte, Dateibesitz): Projektdateien lordsurvival/poi/BAUANLEITUNG.md. Neue Arten in eigener Datei game/src/World/Poi/<Art>.cs, gesammelt in ls-gen-3.1.
