# QS_CHECK Animierte Tore/Türen (Spiel-Thread, 15.12., Stand: ENTWURF, nicht endgeprüft)
- Master v19 Kap. 01b (Dauerhaftigkeit): Zustand wird wie jede Tür über InteractStates gespeichert, Laden springt mit InteractWorld.Snap in die Stellung.
- Anbindung: InteractWorld.CreateAnimated(Modell) für POI-Deko "dm:<id>" mit Clip "open" (PoiBlocks); Main: Prompt "E: <Tor> öffnen/schließen", Interact ignoriert laufendes Tor, Blocking prüft Modellmaße (kein Schließen auf dem Spieler).
- Regel Block-Bauer: Rahmen "<id>-col", Blatt "blatt" mit "blatt-col" (vom Clip bewegt), Clips open/close, Ruhelage = zu.
- Test AnimTorTest (synthetisches Rolltor 4x3): Clip läuft, Blatt+Kollision wandern, Laden springt, Modell ohne Clip null. NOCH NICHT gelaufen (Stopp durch Lord 19:36).
- Spielnachweis (Liste W): offen, braucht mergbaren Block-Bauer-Stand (a904e453 hat Konflikt mit main) + Rauchtest mit echtem Rolltor in einem POI.
- Offen: Kurbel (crank_turn), Strom, Ton, Beschädigung.
