# Animierte Blöcke, Bestandsaufnahme 15.12.2026 (Block-Bauer, nur gelesen/gezählt)
Methode: alle GLB in `game/assets`, `_neue_bloecke` (PC-Originale) und `E:\…\_arbeit` auf glTF-`animations` gelesen; Anbindung per Suche im Code (`game/src`) und Branch `claude/project-thread-c37n3u` (Strom/Fallen-Spezifikation). Noten sind ehrliche Schätzungen; **animierte Blöcke wurden nie visuell/Spieltest-bewertet**, daher keine Note über 8.

**Zahlen:** 116 GLB mit Animation insgesamt, davon 6 Ego-Arm-Clips und 3 Waffen/Sofa (keine Blöcke) → **107 animierte Blöcke** in ca. 60 Familien. Im Spielprojekt (`game/assets/neue_bloecke`) liegen davon nur **9** (4 Rolltore, 4 Tore mit `crank_turn`, 1 Kühlraum-Tür); die übrigen ~98 liegen nur als PC-Original in `_neue_bloecke` (Welle 11/12 Lore, Türen/Tore/Läden, Schienen/Bahnübergang usw.).
**Spieltest/Anbindung:** Es gibt in diesem Branch **keinen Spielcode, der open/close abspielt**. Getestet ist nur: `NeueBloeckeTest` prüft bei Rolltoren 4×3 und 7×4 (open/close vorhanden, Länge ≥ 0,5 s) und bei Handkurbel-Toren `ls_crank_mount` + Clip `crank_turn`. Das ist ein Test der Dateien, kein Test der Spielmechanik.

| Familie | Blöcke (animiert) | Clips | glTF getestet | Im Spiel angebunden | Note | Was fehlt |
|---|---|---|---|---|---|---|
| Rolltore (4×3, 7×4, …) | 4 | open, close | ja (NeueBloeckeTest) | nein (nur Platzierung) | 8 | Spiel-Logik, Hand-/Strom-Antrieb, Ton, Zustände |
| Tore Handkurbel (`ls_crank_*`) | 4 | crank_turn | ja (Test) | nein | 8 | Verknüpfung Kurbel→Tor, Interaktion |
| Kühlraumtür | 1 | open | nein | nein | 7 | close-Clip, Test |
| Zauntore/Hoftor/Scheunentor/Schiebetor/Garagentor/Bunkertor | ca. 16 | open, close | nein | nein | 8 (PC-Original) | Registrierung, Test, Spielanbindung |
| Türen (Haus, Innen, Stahl, Sicherheits-, Tresor-, Zellen-, Balkon-, Keller-) | ca. 20 | open, close | nein | nein | 8 | wie oben; Stahl/Strom-Variante fehlt |
| Fenster/Läden/Rollläden/Jalousie/Markisen/Scherengitter/Klappläden | ca. 20 | open, close | nein | nein | 8 | wie oben |
| Falltüren/Klappen/Luken (Bodenluke, Wartungs-, Lüftungsklappe) | ca. 6 | open, close | nein | nein | 8 | Theken-Klappe (`…_klappe`) hat keinen Clip, fehlt |
| Schranke, Bahnübergang, Gleis-Signal, Zugbrücke | ca. 12 | open, close | nein | nein | 8 | Schranke-Strom, Ton |
| Geschütztürme (Welle 11: SMG, Schrot) | 2 | nur open, close | nein | nein | **6** | **kein Yaw/Pitch-Aufbau (`Base_Static`/`Turret_Yaw`/`Turret_Pitch`), kein `ls_muzzle`, kein `ls_camera`, kein spin**; Gatling-Turm fehlt komplett |
| Fallen (Klingenfalle 3×1, Pfeilfalle) | 2 | Klinge: open, close, **spin**; Pfeil: open, close | nein | nein | 7 | Clips `aus/ein/ausgeloest` laut Spec, Treffer-/Strom-Logik |
| Schießscharte Panzer | 1 | open, close | nein | nein | 7 | – |
| Statische Sperren: Spikes Holz/Metall/Stahl, Sprengmine, Natodraht, Stacheldraht, Elektrozaun-Pfosten | 7 | keine nötig (Lord 15.12.: müssen sich nicht bewegen) | – | – | 8 (statisch) | **keine Lücke.** Nur Zustände heil/beschädigt/zerstört; Mine: Explosion als Spieleffekt, kein Clip; Elektrozaun: Anschluss `ls_power_port` |
| Fallen mit Bewegung (Flammenwerfer, Stachelplatte, Druckplatte, Stolperdraht) | 0 | – | – | nein | – | fehlen, kommen nach Tankstelle/Werkstatt |
| Windräder | 4 Größen (lokal, E:) | **keine** | – | nein | – | Rotor spin fehlt (Rotor liegt als eigener Teil im Fab-Modell, Animation noch nicht gebaut) |
| Generatoren an/aus | 7 Stufen (lokal) | **keine** | – | nein | – | Clips an/aus, Vibration, Rauch |
| Solar/Verteiler/Batterien | lokal | keine | – | nein | – | Batterien fehlen (Eigenbau) |
| Riesenrad (`rad_drehen`) | 0 | – | – | nein | – | nicht gebaut (Segment-Bausatz geplant) |
| Zapfsäule | 0 animiert | – | – | nein | – | Schlauch/Zähler/Licht optional |
| Leuchten (flackern, `ls_light`) | 0 mit Clip | – | – | nein | – | Flackern läuft per Spielcode über `ls_light`, kein Clip nötig; Anbindung ungeprüft |
| Sofa (Möbel-Muster, Fab) | 1 | Fab-Take | nein | nein | – | Fab-Animation, nicht verwendet |

## Fazit
- Animierte Familien sind **fast alle nur als Datei vorhanden**: kein Spielcode spielt open/close ab, nur Dateitests für 8 Blöcke. Die 98 Original-Blöcke liegen außerhalb des Spielprojekts.
- **Größte Lücke:** Geschütze (kein Yaw/Pitch, keine Mündung/Kamera), Windräder (kein Spin), Generatoren (kein an/aus), Fallen mit Strom, Elektrozaun.
- **Vorschlag Reihenfolge:** (1) Spiel-Anbindung Tore/Türen durch Gebäude-Bauer/Spielcode klären (Verteiler), (2) Geschütz-Neubau nach Spezifikation Abschnitt 8 (Gatling, SMG, Schrot mit Yaw/Pitch, `ls_muzzle`, `ls_camera`), (3) Windrad spin + Generator an/aus, (4) Fallen-Clips aus/ein/ausgeloest, (5) Zustandsvarianten. Zuerst nur, was Tankstelle/Werkstatt braucht (Rolltor 4×3, Hallentor, Türen) – das ist schon vorhanden.

## Dateiprüfung der Clips (15.12. 19:20)
Alle 103 animierten Blöcke (ls_block/bb_block) auf Dauer, Kanäle und Keyframes in der glTF-Datei geprüft: **100 in Ordnung**, **3 auffällig**: `ls_block_markise_ecke_1x1`, `ls_block_markise_ende_1x1`, `ls_block_markise_gerade_2x1` (open/close haben Dauer 0 s und nur 1 Kanal, also keine sichtbare Bewegung). Maßnahme: Markisen-Clips neu bauen (Teil der Vordach/Markise-Nacharbeit). Weiterhin nicht geprüft: Abspielen in Godot, Kollision während der Bewegung, Spielanbindung.

## Spielnachweis (Prüfliste W, Lord 15.12. 19:24) – im Spiel nachgewiesen?
Ehrlich: **Funktion im laufenden Spiel ist für keine animierte Familie nachgewiesen.** Was belegt ist, steht in `NeueBloeckeTest` (Godot-Test, Lauf 15.12.: 28 bestanden): 
| Familie | im Spiel nachgewiesen | wie / was fehlt |
|---|---|---|
| Rolltore 4×3, 7×4 | **teilweise** | Test platziert per `DekoModelle.PlaceId` und prüft AnimationPlayer + Clips open/close (Länge ≥ 0,5 s). **Offen:** Tor öffnet im Spiel (Code, der den Clip abspielt) fehlt |
| Kurbel-Tore (`ls_crank_*`) | **teilweise** | Test: `ls_crank_mount`, Kurbeldaten, Clip `crank_turn`. **Offen:** Kurbel bedienen → Tor öffnet |
| Tore/Rolltore mit Stromverbrauch | **teilweise** | Test: `braucht_strom` im Index gesetzt. **Offen:** Stromnetz-Anbindung |
| Leuchten (27 im Projekt) | **teilweise** | Test: jede Lampe hat Marker `ls_light`, `braucht_strom` und `licht.reichweite_m` (27 von 27 Marker vorhanden). **Offen:** sichtbares Leuchten im Spiel nicht per Bild/Messlauf nachgewiesen |
| Türen, Fenster, Läden, Markisen, Schranken, Geschütze, Fallen (PC-Originale, ca. 98) | **nein** | liegen nicht im Spielprojekt; Anbindungs-Code fehlt |
| Windrad, Generator, Strom-Familie | **nein** | lokal, nicht registriert, keine Clips |
Alle „offen“-Punkte sind Anbindungs-Code (Spielcode), nicht Blockbau → an Koordinator gemeldet.
