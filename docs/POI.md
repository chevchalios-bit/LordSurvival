# POIs aus Blöcken (Board M2-27 Schritt 3–4, Master v18 01d, 04d, 09)

Stand 6.12.2026, POI-Designer. Erste Version: **Hütte, Wohnhaus (eingeschossig), Tankstelle**, je in drei Zuständen. Nur Welten ab Generator `ls-gen-3.0`; ältere Spielstände behalten ihre Bauteil-Häuser.

## Aufbau

- `World/PoiPlan.cs` (Teil von `WorldGen`): legt alle Gebäude (außer Stadtblöcken) ins 1-m-Raster (ganze Meter, Grundriss-Ecken auf x,5, Boden ganzzahlig), setzt Tür und Fenster auf Wandzellen, Trennwände auf Zellmitten, Tankstellen (Raststätte, 80 % der Kleinstädte, 25 % der Dörfer) und den Zustand je Gebäude (`Building.State`, Startwerte in `RollState`, Feinregeln je Biom/Lage übernimmt der Welt-Designer in W3).
- `World/PoiBlocks.cs`: `Design()` entwirft das Gebäude als Zellen aus dem gemeinsamen Blockkatalog (keine Szene, testbar), `Build()` schreibt sie als `PieceKind.Shaped` mit `Block >= 0` in die Orts-Structure. Dort laufen Abschnitts-Kollision (16 m), Zerstörungsstufen und Krater wie bei Spielerbauten.
- Raster: Außenwände sind Wandblöcke (0,2 m) auf der Zellmitte, Ecken volle Blöcke, Fundament volle Betonblöcke bis ins Gelände, Boden = Oberkante Fundament. Geschoss 3 Zellen. Tür 1 × 2 Zellen, Fenster 1 × 1,5 m über einer Fensterbank (Halbblock, innen und außen 0,4 m tief, Abstellfläche für M2-30).
- Dach: Satteldach aus Schrägen mit Dachfirst, Traufe 0,5 m, Giebel aus Wandblöcken plus Giebelwänden `gw_0_8_w` und Giebelspitzen `gwf_4_w` (Formenkatalog M2-27b). Tankstelle: Flachdach mit Attika, Vorplatz aus Beton, Vordach aus Blech auf Stahlstützen (4 m licht), Zapfinseln mit Zapfsäulen.
- Decke: Material nach Spannweite (Holz, sonst Beton, Stahlbeton, Stahl), gleiche Regel wie beim Spieler.

## Statik

Dieselbe Regel wie `BaseBuilder.Solve`: vom Boden senkrecht ohne Verlust, seitlich +1 je Zelle bis zur Spannweite des Materials, Dachformen tragen schräg von der Zelle darunter (Sparren-Regel, PR #15). Was nach dem Zustandsfilter keinen Halt hat, entfällt schon beim Erzeugen. Jedes Teil bekommt seine Träger (`Piece.Supports`, kreisfrei); fällt ein Träger, stürzt nach `Structure.Kill` alles darüber ein.

## Zustände (Master v18 01d)

| Zustand | Umsetzung |
|---|---|
| Gut erhalten, fluchtartig verlassen | alles steht; Koffer und Taschen hinter der Tür, ein umgekippter Stuhl |
| Zerstört | 2–4 Wandlöcher, 1–3 eingebrochene Dachstellen (teils mit Decke), Schutt, 30 % der Möbel fehlen, Tür fehlt zur Hälfte |
| Völlig zerstört | Grundmauern 0–3 Zellen hoch, kein Dach und keine Decke, viel Schutt, 70 % der Möbel fehlen, keine Tür; Kisten bleiben |

Zustand gleich bei gleichem Seed, daher passt die Speicherung zerstörter Teile je (Ort, Teilnummer).

## Vorschau

Spiel-Vorschau-Szene des TA mit `--klasse LordSurvival.World.PoiVorschau`, Auswahl über `LS_POI=Art:Zustand[:Seed]`, Innenansicht mit `LS_POI_INNEN=1` (Punkt hinter der Tür am Ursprung, Blick nach −z).

## Offen (nächste Stufen)

- P2: Wohnhaus groß mit Obergeschoss und Treppe aus Blöcken, Keller, Bauernhaus, Scheune, Schuppen. Bis dahin sind Blockhäuser eingeschossig.
- Möbel sind noch die Kästen des Generators (Platzhalter); echte Möbel mit Kollision nach Form, Sitzmöbel (#12), Kisten (#13), Deko auf Abstellflächen (M2-30).
- Türen in gut erhaltenen Häusern offen stehen lassen (braucht Speicherung des Türzustands ab Werk).
- Leistung: verdeckte Flächen zwischen Nachbarblöcken weglassen (PERF), Messung Innenstadt.
