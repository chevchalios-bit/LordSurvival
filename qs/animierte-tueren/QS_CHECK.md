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
