# QS_CHECK Animierte Tore/Türen (Spiel-Thread, 15.12., Stand: ENTWURF, nicht endgeprüft)
- Master v19 Kap. 01b (Dauerhaftigkeit): Zustand wird wie jede Tür über InteractStates gespeichert, Laden springt mit InteractWorld.Snap in die Stellung.
- Anbindung: InteractWorld.CreateAnimated(Modell) für POI-Deko "dm:<id>" mit Clip "open" (PoiBlocks); Main: Prompt "E: <Tor> öffnen/schließen", Interact ignoriert laufendes Tor, Blocking prüft Modellmaße (kein Schließen auf dem Spieler).
- Regel Block-Bauer: Rahmen "<id>-col", Blatt "blatt" mit "blatt-col" (vom Clip bewegt), Clips open/close, Ruhelage = zu.
- Test AnimTorTest (synthetisches Rolltor 4x3): Clip läuft, Blatt+Kollision wandern, Laden springt, Modell ohne Clip null. Lauf 19.12. auf main f8346c5b + Branch: grün (Modell ohne Clip null; Meta; zu 1,50 m; läuft; offen 4,40 m, Kollision 4,40 m; wieder zu; Laden offen/zu). Volle Suite 354 grün, 1 rot = Blutmond-Pulk (Rauschen). Der Test geht über InteractWorld.SetState→Apply (Clip, Kollision), ohne Verdrahtung dort wäre „offen 4,40“ nicht erreichbar.
- Spielnachweis (Liste W): offen, braucht mergbaren Block-Bauer-Stand (a904e453 hat Konflikt mit main) + Rauchtest mit echtem Rolltor in einem POI.
- Offen: Kurbel (crank_turn), Strom, Ton, Beschädigung.

## Nachtrag 19.12. Spielnachweis mit echtem Modell
- assets/test_tore/rolltor_alu_3x3_mitte.glb (290 KB, Block-Bauer bb2/rolltor, unverändert aus claude/bloecke-katalog-anmeldung) als Testmodell: echte PackedScene mit AnimationPlayer (open/close 2,4 s), Blatt mit Kollision.
- Test „Animierte Tore: echtes Rolltor-GLB“: Meta „interact“ auf der Blatt-Kollision, zu Y 2,63, Clip läuft, offen Y 5,26, wieder zu 2,63, Laden springt offen. Gegenprobe: Apply-Zweig für Anim entfernt → beide Tor-Tests rot (läuft False, offen Y 2,63).
- Weiter offen: E-Taste/Interact-Weg in Main nicht per Test (private), Kurbel crank_turn, „braucht Strom“ (S22), POI-Platzierung dm: mit Block-Bauer-Index (Branch noch nicht mergbar).

## Nachtrag 19.12. (2) Strom, Kurbel, Master-Zitate (Liste Z, Master v20)
- Master v20 Z.1889 (Stromsystem, c) Türen und Tore): „Stahl- und Schwertüren/-tore brauchen Strom (5 W, UL ULM_PoweredDoor). Ohne Strom: Handkurbel, wo der Block `strom_fallback: handkurbel` trägt (Rolltore, Hallen-, Schiebe-, Bunkertore, Zugbrücke …“ → InteractWorld.ReadPowerExtras (Extras braucht_strom/strom_fallback/kurbel) + Bedienen (DoorPower.Resolve: Hand/Motor/Kurbel/Gesperrt).
- Master v20 Z.2302 (S22): „… funktionieren nur mit Strom … lassen sich ohne Strom nicht öf[fnen]“ → Nur-Strom-Tor ohne Strom: Hinweis „braucht Strom“, Zustand bleibt zu.
- Kurbel nach docs/qs/TOR_KURBEL_SCHNITTSTELLE.md §5: Fortschritt = Umdrehungen/umdrehungen_gesamt (DoorPower.Crank), Clip folgt der Position; Zeit je Umdrehung aus Extras. E startet/hält an, Richtung nach Stellung.
- Test „Stromregel (S22)“ (echtes Rolltor, 15 Umdrehungen à 1,2 s): Modus aus Extras, Nur-Strom gesperrt, Kurbel startet, nach 10 s Fortschritt 0,56 und Blatt halb, nach 20 s offen, zurückgekurbelt zu, mit Strom fährt der Motor. Gegenprobe: ReadPowerExtras entfernt → Test rot (Modus, gesperrt, Kurbel, halb, offen, Motor alle False).
- Marker „braucht Strom“ (S22): kommt aus dem Index des Block-Bauers (Extras im GLB, vorhanden: braucht_strom true, strom_fallback handkurbel).
- Leistung P: Tick läuft nur über die kurbelnden Tore (leere Liste = 0 B). Bedienen/E nur je Tastendruck.
- NICHT per Test belegt (ehrlich): die eine Zeile in Main.Interact/Prompt/Update, die Bedienen/Tick aufruft (nur Build, Rauchtest mit Tor folgt mit dem mergbaren Block-Bauer-Branch); kein Stromnetz im Spiel angeschlossen (InteractWorld.HasPower = null → „kein Strom“; PowerWorld-Einbau ist eigener PR); Kurbel-Zwischenstand wird nicht gespeichert (Spielstand kennt nur zu/offen); Kurbel-Animation der Hände und Kurbelmodell setzen = später.

## Nachtrag 19.12. (Ober-QS-Sperre 7,5/10, Liste W)
- Torprobe im echten Spiel (`--torprobe`, game/src/Tests/TorProbe.cs, Wrapper-Test "Animierte Tore: Verdrahtung im echten Spiel"): echte Welt, echtes Block-Bauer-Rolltor über `PoiBlocks.PlaceDm` (derselbe Weg wie der POI-Bau), Anblicken per Strahl, Taste E über die Eingabeaktion "interagieren", Handkurbel (Fortschritt nur über Main-Bildtakt), Strom → Clip open, Laden (`ApplyInteractStates`), Gegenprobe ungebundene Taste. Master v20 Z.1889/Z.2302 (S21/S22).
- Rote Gegenproben (je einzeln entfernt, Probe rot): `_iw.Tick(dt)` in Main → "Kurbel steht"; `CreateAnimated` in PlaceDm → "POI-Weg legt kein bedienbares Tor an"; Snap beim Laden → "Laden: Tor nicht offen / nicht zu".
- P2 Regel R: Anzeigetexte je Zustand einmal gebaut (Interactable.PromptCache), Probe prüft ReferenceEquals zweier Aufrufe.
- Doku-Zeilen: Diff gegen main enthält nur game/ und qs/animierte-tueren (Doku längst auf main).
- Offen/ehrlich: Index-Teil `dm:` aus claude/bloecke-katalog-anmeldung noch nicht auf main (Probe trägt das Teil über DekoModelle.RegisterTest ein); Nur-Strom-Tore bleiben bis zum Strom-PR gesperrt (Beta-Hinweis); Kurbel-Zwischenstand wird nicht gespeichert.
