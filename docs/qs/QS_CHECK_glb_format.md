# QS_CHECK glb:<name>[:grad[:zustand]] (15.12.)
- Master-Kapitel: kein eigenes Kapitel für das ls-poi-Deko-Set. Bezug S21 POI-Prefab-Format (Master v19), Zitat: „POI-Prefab-Format“ – Erweiterung um ein Deko-Set; Vorbild 7DtD: Prefab-XML mit festen Blocknamen, hier benannte GLB-Blöcke. UL: kein Vorbild.
- A: Lesen `glb:<name>[:grad[:zustand]]`, Zustände auto/intakt/beschaedigt/zerstoert/fehlt; auto folgt PoiState.
- M: Modell am Ursprung unten mittig, Front +Z, Maße aus dem GLB, Drehung in Grad.
- P: 0 B je Bild (nur Aufbau beim Erzeugen); keine Großdateien. Modelle ohne VisibilityRange/Kollision (P2, folgt mit Blockfamilien).
- Schrift/Logos: keine. Hash: ls-gen-3.0 unberührt (Test grün).
- Änderung: PoiGlb.cs (neu), PoiBlocks.Build (ein Zweig), Test in MusterhausTest (grün). Editor-/Validator-Teile bleiben auf claude/poi-glb-format (Editor-Branch yt8v8e, dort 4 rote Tests: fehlende lokale Pläne/Szene, nicht von dieser Änderung).
