# QS_CHECK – Strom, Fallen, Geschütztürme (Game Designer, 15.12.2026)

Branch `claude/project-thread-c37n3u`, Stand siehe Abgabe-Nachricht. Design: `docs/STROM_FALLEN_GESCHUETZE.md`. Nachtrag-Entwurf: `docs/nachtraege/MASTER_v19_NACHTRAG_STROM_15-12.md`.

## A – Auftrag
Lord 15.12. 10:04–10:07 (Koordinator-Weitergabe): Stromsystem wie UL (Generatoren, Batterien, Solar, Leitungen, Schalter, Verbraucher) für alles; Lampen nur mit Strom; Stahl-/Schwertüren und -tore nur mit Strom (Kurbel als Notbetrieb); elektrische Fallen und Geschütztürme mit allen 7-Days-Eigenschaften (Munitionsinventar, Strom, Einstellungen, Kamera-Vorschau). Erst Design, Nachtrag-Entwurf, dann Code mit Tests. **Dieser Schritt = Regelkern, Daten, Speichern, Tests.** Noch nicht: Einbau in Welt/Blöcke, Fenster (UI), Rezepte/Gegenstände, Modelle (Design Abschnitt 11).

## G – Code und Tests
- Neu: `game/src/Power/` (PowerData, PowerGrid, Defense = TurretSystem/TrapSystem/AmmoSlots/TargetSet/IDefenseSink, DoorPower, TurretCameraPreview, PowerWorld, StromTest), `game/data/strom.json` (eingebettet über `data/*.json`).
- Geändert: `SaveData.Power` (ein Feld, alte Stände laden leer), TestRunner bindet `StromTest` ein.
- `LS_TEST=StromTest`: 15/15 bestanden (R-P1 … R-P12 + Leistung). Gegenprobe Belegung: 16-B-Ballast in `PowerWorld.Update` → Test rot (144.000 B / 3600 Bilder).
- Volle Suite: siehe Abschnitt „Suite“ unten.
- Hash/Seeds: keine Änderung an WorldGen; bitgleich (SeedDeterminism in der Suite).
- Kein `.uid`, kein `tests/results` eingecheckt.

## M – Maßstab
Leitungslänge 14 m (Blockraster 1 m), Klingenrotor 1,4 m Radius (Welle-11-Modell 2,8 m Durchmesser), Turmhöhe Mündung 0,8 m (Welle 11 Pitch-Pivot 0,82 m), Zaunbreite 0,5 m. Keine Modelländerung.

## P – Leistung (vorher/nachher)
| | vorher | nachher |
|---|---|---|
| Posten „Fallen und Geschütze“ (docs/LEISTUNG.md 0,40 ms) | nicht vorhanden („noch ohne Stoppuhr“) | Mittel **0,047 ms** je Bild, längstes 1,3 ms (Cloud, Debug, Ausreißer), 100 Zombies, 12 Türme, 40 Fallen, 300 Knoten, 60 s |
| Belegung je Bild | – | **0 B** in 3600 Bildern |
| Kamera-Vorschau | – | 0 Kosten bei geschlossenem Fenster (SubViewport existiert nur offen) |
Release-Messung L8 auf Lords PC steht aus (Leistungsprüfer), da noch kein Einbau in die Spielszene.

## V – Vorbild (UL / 7 Days)
Werte aus UL 2.7 Config (gelesen 15.12. auf Lords PC, nur lesen): Generatoren 1–7 (PowerOutput/FuelMax/FuelRate), Solar 5, Wind 4, Batterien 3 (Output/Capacity/ChargeRate), Gatling (alle Kampfwerte), Klingenfalle 2/3, Elektrozaun 2/3, Stachelplatte, Flammenfalle, Lichter 5 W, Stromtüren 5 W, Rezepte (Werkbank/Ballistik). 7-Days-Werte (Wiki): MP-Turm 30 m/22 Schaden/3×300, Schrot-Turm 15 m/9 Schaden/3×150, Zielwahl Selbst/Verbündete/Fremde/Gegner, Kamera-Vorschau, Zaun 6/s × 4 s, 1,5 s Immunität, aus unter 50 HP, 14 m. Windkurve aus Lords Mod (Lord > UL). Annahmen offen gelistet (Design Abschnitt 10).

## Master-Abgleich (Liste Z, wörtliche Zitate Master v19)
| Funktion | Kapitel | Zitat |
|---|---|---|
| PowerGrid (Netz, Schalter, Relais, Zeit, Sensor, Batterie, Solar) | 11 „Netz“ | „Erzeuger, Solarversorgung, Batterien, Verbraucher, Leitungen, Schalter, Relais, Zeitsteuerung, Signale, Beleuchtung, Türen und elektrische Basisobjekte als verbundenes Netz speichern. Leistung, Ladezustand und Schaltzustand getrennt anzeigen.“ |
| Speichern/Laden mit laufender Zeitschaltung (R-P12) | 11 „Probe“ | „Stromversorgung bei laufender Zeitschaltung unterbrechen. … den Host neu starten. Sitz, Inventar und Energie vergleichen.“ |
| TrapSystem, TurretSystem | 10g | „Holz- und Eisenstacheln, Stacheldraht, Klingenfalle, Elektrozaun, Pfeilfalle, Flammenfalle, Selbstschussanlagen (Schrot, Automatik) und Minen. Sie nutzen sich ab, brauchen Strom bzw. Munition, und Gegner können sie angreifen.“ |
| Leistungstest | 10g „Leistungsziel“ | „CPU-Budget dort mit eigenen Posten für Zerstörung (0,5 ms) und Fallen/Geschütze (0,4 ms).“ |
| Elektrische Stationen als Verbraucher | 08 | „Jede Station hat eigene Rezepte, Eingänge, Brennstoff oder Energie und Arbeitszeiten.“ |
| UL-Werte | Nachtrag K | Undead Legacy als allgemeines Vorbild der Spielmechanik |
| DoorPower | (neu, Nachtrag-Entwurf c) | Lord 15.12.: „Bestimmte Türen/Tore nur mit Strom – alle aus Stahl oder sehr dick/schwer“ |
| Lampen | (neu, Nachtrag-Entwurf b) | Lord 15.12.: „Lampen brauchen Strom, sonst aus.“ |

## Bilder
Keine: dieser Schritt hat keine sichtbare Änderung im Spiel (Regelkern ohne Einbau). Vorher/Nachher-Spielbilder und 7-Days-Vergleich kommen mit dem Einbau-PR (Turmfenster, Kamera-Vorschau, Fallen in der Basis).

## Suite
Frischer Import + volle Suite in der Cloud (Godot 4.7.2 mono, headless), 15.12. 12:07–12:27 UTC: **290 bestanden, 0 fehlgeschlagen** (davon 15 neu aus StromTest).

- Seed: `| bestanden | Gleicher Seed ergibt gleiche Welt | Höhen-Hash 72883BF3E4901A59, 33 Orte, Erzeugung 4564 ms |`
- Leistung im Suitenlauf: `| bestanden | Leistung L8-Posten Fallen/Geschütze: 100 Zombies, 12 Türme, 40 Fallen, 300 Knoten – Zeit je Bild und 0 B Belegung | Mittel 0.045 ms, längstes 0.666 ms je Bild (inkl. Zielbefüllung), Belegung 0 B in 3600 Bildern (0 Bilder mit Belegung, erstes -1); 5118 Schuss, 467 Fallentreffer, 300 Knoten |`
- Rauchtest (`--smoke`) nicht nötig: keine Welt-/POI-Änderung.

## Nachtrag 15.12. (Lord 13:47): Fallen wie Blöcke
- Lord: „Fallen sollten genauso angegriffen werden wie Blöcke, keine extra Behandlung“ / „So wie es das masterdokument vorgibt“.
- Master 10g: „Zombies beschädigen Blöcke … nach Material“, Wegsuche nach Haltbarkeit, „Gegner meiden bekannte Fallen nicht vollständig“.
- Umsetzung: `IBlockHp` in Defense.cs; Fallen/Türme halten nur einen Block-Index, keine eigenen HP; `TrapSystem.Damage()` entfernt; Abnutzung geht auf Block-HP; `PowerWorld.Blocks` gemeinsam für Fallen und Türme, `LocalBlockHp` im Spielstand (`State.LocalHp`).
- Neuer Test: „Block-HP 0 → Falle und Turm aus, gemeinsame IBlockHp“. `LS_TEST=StromTest`: 15/15 bestanden, Leistung Mittel 0,046 ms, 0 B. Nur Power-Dateien geändert, übrige Suite unberührt (letzter Volllauf 290/290 auf 0a27b3fb).

## Nachtrag 2 (Ober-QS-Auflage zu 8b2d09d8): Adapter auf den echten Blockschaden
- `BaseBuilder.AddDevice` (Falle/Turm = Bauteil mit Zelle, Hindernis, Structure-Teil; `BuildRec.Device`, nur geschrieben wenn gesetzt → alte Stände unverändert), `BaseBuilder.RecMaxHp`, `PowerData.DeviceHp`.
- `Power/BuildBlockHp.cs`: IBlockHp über BaseBuilder; Get = Hp des Bauteils, Damage = `Structure.Damage` (Weg aus Main/BuildHits). Keine Faktoren, keine Sonderlogik.
- Test R-P13 „Fallen und Türme sind Blöcke im Bausystem“: gleicher Treffer 37 → Stahlblock −37, Klingenfalle −37, Turm −37; echte ZombieSim (Blutmond) vor Ring aus 16 Fallenblöcken: 91 Schläge, Schaden 728 = HP-Verlust 728, Falle liest dieselbe HP; HP 0 → Bauteil weg, Hindernis aus, Falle aus; Speichern.
- Gegenproben: (a) Faktor 0,5 im Adapter → R-P13 FEHLER; (b) Geräteblock unzerstörbar (Sonderpfad) → R-P13 FEHLER (HP-Verlust 0 statt 728). Beide zurückgenommen.
- Nebenbei behoben: in R-P11 stand die Weiterlauf-Schleife nach dem Blockschaden im Kommentar (toter Code), jetzt eigene Zeile.
- `LS_TEST=StromTest`: 16/16 bestanden, Leistung Mittel 0,074 ms (Cloud), 0 B.
- Volle Suite 15.12. 13:26–13:47 UTC: Tests: 291 bestanden, 0 fehlgeschlagen. Bericht: /home/user/lordsurvival/tests/results, SeedDeterminism 72883BF3E4901A59 unverändert.

## Quellenprüfung (Dauerregel Lord 15.12. 18:16)
- Regeln/Werte: Undead Legacy 2.7 Config (blocks.xml, items.xml, recipes.xml) und Lords Mods (Turret_Kit, Generator_Kit, WindStrom_Kit, Batterien_Kit) übernommen statt eigener Werte.
- Modelle: vorhandene Blöcke Welle 11 (I:\LordSurvival\_neue_bloecke\welle11_verteidigung_fallen\glb: Klingenfalle, Elektrozaun-Pfosten, Pfeilfalle, Mine, SMG-/Schrot-Turm) und Welle 8 (Dach-Solarpanel) in strom.json „modell“ angebunden; keine eigenen Modelle gebaut. Fehlende (Gatling, Flammenfalle, Stachelplatte, Generatoren, Batterien, Solar/Wind, Schalter/Sensoren) an Block-Bauer, Lord erlaubt sehr gute Gratis-Assets (Fab lokal, BlenderKit).
- Code: kein vorhandenes Stromsystem im Repo; Blockschaden nutzt vorhandenes BaseBuilder/Structure.Damage statt eigener Logik.

## Einbau ins Spiel (Ober-QS 15.12. 18:18 „Einbau-PR darf starten“)
**Master-Abgleich:** v19 S22 (Strom wie UL, für alles; Fallen/Geschütze mit Strom und Munition), 10g „Fallen und Geschütze … Sie nutzen sich ab, brauchen Strom bzw. Munition, und Gegner können sie angreifen“, Kap. 04 (Bauen, Blockraster).
- `Power/PowerGame.cs` (IDefenseSink im Spiel): Ziele aus ZombieSim im 96-m-Umkreis (7 Days: nur geladene Chunks) + Spieler als „Selbst“; Treffer → `ZombieSim.Damage` (Tod über normalen OnDied-Weg: Kills, XP, Beutel) + `ZombieSim.Hit` (Trefferreaktion mit Wundart: Kugel/Schrot/Klinge/Stumpf/Explosion); Schock → schwere stumpfe Reaktion; Brand 5/s (Annahme); Blockschaden (Fehlschuss/Mine) über `Structure.Damage` eigener Bauten im Radius; Sichtlinie über `StaticGrid.SegmentBlocked` (neu, Strahl-Kasten-Test, ohne Zuteilung).
- Geräte sind Blöcke (`BaseBuilder.AddDevice`): Fallen, Geschütze, Generatoren, Solar, Wind, Batterien. Erzeugerblock zerstört/abgebaut → vom Netz. Abbauen gibt Gerät (ab halbem Zustand) und Munition zurück.
- `IDefenseSink.Hit` hat jetzt Quelle (fromX/Z) und Wundart; Zombie wendet sich der Anlage zu.
- Spielstand: `SaveData.Power` (wie bisher); beim Laden binden sich Geräte über ihre Zelle neu an den Block (Spielstand hält nur lebende Bauteile → Indizes verschieben sich). Fehlender Block = Anlage kaputt.
- Main: `_power.Tick` im Physiktakt nach den Bauten-Treffern; Rucksack: „Aufstellen: <Gerät>“, Fenster „Strom und Verteidigung in der Nähe“ (Ein/Aus, Benzin, Munition einlegen, Einrasten, an nächste Quelle anschließen, Abbauen). Vorläufig, bis UL-Fenster (UI-Thread) und Kabelwerkzeug kommen.
- Gegenstände: Geräte und fehlende Munition (9×19, Schrot, 5,56, Bolzen, Benzin) per `PowerData.RegisterItems` angemeldet (nur wenn noch nicht vorhanden). Rezepte/Beute nach UL folgen im Items-PR.

**Test R-P14** (StromTest): Generator, SMG-Turm, Klingenfalle mit `PlaceAny` gesetzt, doppelt belegte Zelle abgewiesen, Anschluss an nächste Quelle; echte ZombieSim: Turm tötet Zombie (100→−10, 15 Schuss), Klinge trifft (100→−6); Speichern/Laden über JSON (eigene Objekte wie Spielstand) identisch, Geräte an ihre Blöcke gebunden; Generatorblock zerstört → Netz aus; **0 B in 600 Bildern bei 60 Schuss** auf neue Ziele. Ballast-Gegenprobe (16 B in Hit) → R-P14 FEHLER 240 B, zurückgenommen.

**Suite/Rauchtest (15.12. 18:28–18:50 UTC, 512b89bb):** 292/292 bestanden, SeedDeterminism 72883BF3E4901A59 unverändert; Rauchtest „Motorfehler: 0“, „alles ok“, Laden/Tod/Wiedereinstieg ok.
**Leistung:** Einbau-Takt mit leerer Welt: `Any` = false → sofort zurück (0 Kosten ohne Anlagen). Mit Anlagen: Zielbefüllung 6000 Plätze linear (Posten im L8-Test enthalten, Mittel 0,045 ms). PC-Messung Hordennacht mit Anlagen offen (Leistungsprüfer).
**Offen (nächste Schritte):** Modelle aus Welle 11 statt Platzhalterwürfel (Block-Bauer liefert Fehlende), UL-Fenster, Kabelwerkzeug, Kamera-Vorschau im Fenster, Rezepte/Beute UL, Lampen/Türen der POIs an Netze (Lords Ja zu POI-Netzen offen).

## Spielnachweis (Prüfliste W, Lord 15.12. 19:24)
- **Weg:** Rauchtest-Schritt h9 „RAUCHTEST Strom (W)“ in Main (`-- --smoke`): Spieler an freier Stelle → Rucksack öffnen (`OpenInventory`) → Knopf „Aufstellen: Benzingenerator“ wirklich gedrückt (`Hud.Press`, emittiert `Pressed` wie ein Klick) → 2,4 m weiter Knopf „Aufstellen: SMG-Geschützturm“ → Fenster „Strom und Verteidigung“ (`OpenPower`): Knöpfe „Benzin nachfüllen“, „einschalten“, „Munition einlegen“, (eingerastet ist Standard wie im 7-Days-Turm), „an nächste Stromquelle anschließen“ → Zombie 10 m vor dem Turm → echte Physikbilder (Main._PhysicsProcess → `_power.Tick`). Danach über das Fenster wieder abgebaut.
- **Ergebnis (Cloud, 15.12. ~19:40 UTC):** `Aufstellen Generator/Turm True/True, Fenster … True/True/True/True/True, Strom True, Turm schießt 120→119, Zombie getroffen True (HP 100→78)`; Rauchtest „Motorfehler: 0“, „alles ok“.
- **Gegenprobe:** `_power.Tick` in Main auskommentiert → `Strom False, Turm schießt 120→120, Zombie getroffen False … FEHLER` (Rauchtest rot). Zurückgenommen.
- Falle/Generator im Spiel: Klinge trifft echten Zombie und Generatorblock-Zerstörung → Netz aus in R-P14 (Regelkern mit echter ZombieSim/BaseBuilder, nicht über Main). Release-Bild auf Lords PC offen.
