# QS_CHECK Animierte Tore/Türen (Spiel-Thread, 15.12., Stand: ENTWURF, nicht endgeprüft)
- Master v19 Kap. 01b (Dauerhaftigkeit): Zustand wird wie jede Tür über InteractStates gespeichert, Laden springt mit InteractWorld.Snap in die Stellung.
- Anbindung: InteractWorld.CreateAnimated(Modell) für POI-Deko "dm:<id>" mit Clip "open" (PoiBlocks); Main: Prompt "E: <Tor> öffnen/schließen", Interact ignoriert laufendes Tor, Blocking prüft Modellmaße (kein Schließen auf dem Spieler).
- Regel Block-Bauer: Rahmen "<id>-col", Blatt "blatt" mit "blatt-col" (vom Clip bewegt), Clips open/close, Ruhelage = zu.
- Test AnimTorTest (synthetisches Rolltor 4x3): Clip läuft, Blatt+Kollision wandern, Laden springt, Modell ohne Clip null. Lauf 19.12. auf main f8346c5b + Branch: grün (Modell ohne Clip null; Meta; zu 1,50 m; läuft; offen 4,40 m, Kollision 4,40 m; wieder zu; Laden offen/zu). Volle Suite 354 grün, 1 rot = Blutmond-Pulk (Rauschen). Der Test geht über InteractWorld.SetState→Apply (Clip, Kollision), ohne Verdrahtung dort wäre „offen 4,40“ nicht erreichbar.
- Spielnachweis (Liste W): offen, braucht mergbaren Block-Bauer-Stand (a904e453 hat Konflikt mit main) + Rauchtest mit echtem Rolltor in einem POI.
- Offen: Kurbel (crank_turn), Strom, Ton, Beschädigung.
