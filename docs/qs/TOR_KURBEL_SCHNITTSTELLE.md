# Schnittstelle Handkurbel für Tore (Block-Bauer ↔ Animations-Thread)

Stand 15.12.2026. Auftrag Lord 15.12. 10:17 („Handkurbel mit entsprechenden Animationen für die Tore“), Abstimmung mit dem Animations-Thread (Koordinator-Notiz 10:18). Stromregel: Master v19 S21 Nachtrag. Gilt für alle Tore, deren Index-Eintrag `strom_fallback: "handkurbel"` trägt.

## 1. Standard (verbindlich)
- Kurbelwelle horizontal aus der Wand, Richtung **+Z** (Wandseite des Spielers).
- Mittelpunkt der Kurbel **1,10 m über Boden**, Griffkreis-Radius **0,25 m**.
- Griff = Zylinder **parallel zur Welle**, 0,12 m lang, 3 cm dick, Knoten `ls_crank_grip`.
- Drehrichtung **im Uhrzeigersinn (von +Z auf die Wand gesehen) = Tor auf**. Gegen den Uhrzeigersinn = zu.
- Beide Hände: der Griff wird als **ein** Greifpunkt am Kurbelkreis angeboten (Hände wechseln sich ab); die zweite Hand nutzt den festen Haltepunkt `ls_crank_hold` neben der Welle.
- Keine Kraftsimulation: **Torposition = Kurbel-Umdrehungen / `umdrehungen_gesamt`** (0 = zu, 1 = ganz offen), der Torclip `open`/`close` wird proportional abgespielt.

## 2. Kurbelmodell (Eigenbau, 4 Blöcke)
`ls_block_tor_handkurbel_klein_1x1`, `…_klein_verbogen_1x1`, `…_gross_1x1`, `…_gross_verbogen_1x1` (klein für Rolltore bis 4x3, Sektional-, Schiebe-, kleine Hallentore; groß mit Zahnrad und Rippen für große und schwere Tore). `verbogen` = Arm geknickt, Kasten verschoben (Schadenszustand; Kurbeln weiter möglich).

Knoten im GLB (Wurzel = Blockname, Ursprung am Boden unter der Welle):
| Knoten | Art | Zweck |
|---|---|---|
| `ls_crank_pivot` | Node3D bei (0, 1,10, Wellenende), Kind-Mesh = Arm + Griff | **Hier den Kurbelwinkel setzen**: Rotation um die **lokale Z-Achse**. Spieler-Code liefert den Winkel; negativ um +Z = Uhrzeigersinn |
| `ls_crank_grip` | Empty, Kind von `ls_crank_pivot`, Position am Griff (Radius 0,25) | Greifpunkt der Hand(Ego-IK), dreht mit |
| `ls_crank_hold` | Empty, fest am Wandkasten, links der Welle | Haltepunkt zweite Hand |
| Clip `crank_turn` | AnimationPlayer, Rotationskanal von `ls_crank_pivot` | 360° im Uhrzeigersinn in **1,0 s** (9 Keys, linear; im Code auf Loop setzen und mit `speed_scale = 1 / kurbel_sekunden_pro_umdrehung` abspielen) |
Extras an der Wurzel: `art=tor_handkurbel, wellen_achse=+Z, mittelpunkt_hoehe_m=1.1, griff_radius_m=0.25, drehrichtung_auf=uhrzeigersinn, clip=crank_turn, braucht_strom=false`. Extras an `ls_crank_grip`: `griff_radius_m, griff_laenge_m, griff_dicke_m`.

## 3. Tor-Seite
Jedes betroffene Tor-GLB hat einen Empty **`ls_crank_mount`** (neben dem Tor rechts, 1,10 m hoch, z an der Wandseite) mit Extras:
`umdrehungen_gesamt`, `kurbel_sekunden_pro_umdrehung`, `drehrichtung_auf="uhrzeigersinn"`, `wellen_achse="+Z"`, `mittelpunkt_hoehe_m=1.10`, `griff_radius_m=0.25`, `modell` (Block-ID des Kurbelmodells), `drehachse=[0,0,1]`.
Das Kurbelmodell wird bei **(mount.x, Bodenhöhe des Tors, mount.z)** gesetzt (sein Wellenmittelpunkt liegt dann auf mount.y = 1,10 m). Die Position ist ein Vorschlag aus der Torkontur; der Hausbau darf sie je Wand verschieben, solange Welle +Z, 1,10 m und 0,25 m bleiben.
Dieselben Daten stehen im Index `game/assets/neue_bloecke/neue_bloecke.json` unter `teile.<id>.kurbel` und im Masterkatalog (`kurbel`).

## 4. Umdrehungen und Dauer je Tor (Index = Wahrheit)
Größer/schwerer = mehr Umdrehungen und langsamer: `kurbel_sekunden_pro_umdrehung = 1,3 + 0,04 × Umdrehungen`.
| Tor | Umdr. | s/Umdr. | Modell |
|---|---|---|---|
| Rolltor 3x3 / 4x3 (auch halboffen) | 6 / 8 | 1,54 / 1,62 | klein |
| Rolltor 5x4 / 7x4 | 12 / 16 | 1,78 / 1,94 | groß |
| Garagentor Sektional 3x2 | 6 | 1,54 | klein |
| Feuerwehr-Hallentor 3x3 | 10 | 1,70 | klein |
| Schiebetor Werkstatt 3x3 | 10 | 1,70 | klein |
| Hallentor Feuerwehr 4x4 / 5x4 | 14 / 18 | 1,86 / 2,02 | groß |
| Hangar-Schiebetor | 20 | 2,10 | groß |
| Bunkertor 3x2 / 3x3 | 22 / 26 | 2,18 / 2,34 | groß |
| Zugbrücke (Base) | 30 | 2,50 | groß |
Ohne Handkurbel (`strom_fallback: "nein"`): Rolltor-Kästen, Schiebetür automatisch, Schranken, Kühlraumtür, Verklemmt-/Ausgerissen-Zustände.

## 5. Ablauf im Spiel (Vorschlag)
1. Spieler steht vor dem Tor ohne Strom, drückt Benutzen am Kurbelgriff (`ls_crank_grip`-Position).
2. Spieler-Animation: beidhändig kurbeln; Handziel = `ls_crank_grip` (rotierend), zweite Hand = `ls_crank_hold` oder Wechselgriff.
3. Je Kurbelwinkel Δφ im Uhrzeigersinn: `fortschritt += Δφ / (2π · umdrehungen_gesamt)`; Torclip auf `fortschritt` setzen (Position, nicht Zeit).
4. Gegenrichtung senkt das Tor (Rolltore ggf. mit Sperrklinke, nicht Teil dieser Daten).
5. Mit Strom: Tor fährt wie gehabt automatisch.

## 6. QS
Test `NeueBloeckeTest`: jedes Tor mit Fallback `handkurbel` hat `ls_crank_mount` und gültige Kurbeldaten; alle vier Kurbelmodelle haben `ls_crank_pivot`, `ls_crank_grip`, `ls_crank_hold` und den Clip `crank_turn` (1 s). Bilder: `docs/qs/bilder_kurbel/` (Kurbel in 4 Phasen, Tor 0/50/100 %).
