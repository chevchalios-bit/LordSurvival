# QS_CHECK VFX Wandbruch (Stand 15.12., Zwischenstand, nicht zur Freigabe)
- A (Aufgabe): Staub/Splitter je Material, nach Energie, Richtung beachtet. Code fertig, **keine Bilder**.
- G (Grundregeln): nur Burst-Pools, keine Fremdassets, Deutsch.
- M (Master): v19 Kap. 04d „Bruchflächen zeigen das Innenmaterial“ (Loch/Material), Kap. 04e VFX 0,3 ms CPU / 0,8 ms GPU, Zitat zu prüfen vom Ober-QS.
- P (Leistung): nicht gemessen. Konstruktion: 0 neue Knoten je Bruch, höchstens 3 Ausstöße + 1 Licht, Drossel 4 kleine je 0,5 s, Distanz-Cull 70 m. Test VfxTest „Wandbruch“ misst B je Bruch (Godot-Lauf fehlt in der Cloud).
- V (Vorher/Nachher): offen, braucht Spielbilder (WandBruchSchau, LS_WB_MAT/LS_WB_ART).
- Build: `dotnet build` grün.
