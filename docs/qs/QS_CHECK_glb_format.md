# QS_CHECK glb:<name>[:grad[:zustand]] (15.12.)
- Master-Kapitel: kein eigenes Kapitel für das ls-poi-Deko-Set. Bezug S21 POI-Prefab-Format (Master v19), Zitat: „POI-Prefab-Format“ – Erweiterung um ein Deko-Set; Vorbild 7DtD: Prefab-XML mit festen Blocknamen, hier benannte GLB-Blöcke. UL: kein Vorbild.
- A: Lesen `glb:<name>[:grad[:zustand]]`, Zustände auto/intakt/beschaedigt/zerstoert/fehlt; auto folgt PoiState.
- M: Modell am Ursprung unten mittig, Front +Z, Maße aus dem GLB, Drehung in Grad.
- P: 0 B je Bild (nur Aufbau beim Erzeugen); Modell je Name einmal geladen (Cache); VisibilityRange 90 m + Übergang 8 m; Kollision steckt im Modell (Möbel-GLB), Blöcke ohne Kollision folgen mit der Blockfamilie. Keine Großdateien.
- Schrift/Logos: keine. Hash: ls-gen-3.0 unberührt (Test grün).
- Änderung: PoiGlb.cs (neu), PoiBlocks.Build (ein Zweig), Test in MusterhausTest (grün). Editor-/Validator-Teile bleiben auf claude/poi-glb-format (Editor-Branch yt8v8e, dort 4 rote Tests: fehlende lokale Pläne/Szene, nicht von dieser Änderung).
- Test: Build mit Test-Deko `glb:kommode_1:90` → genau 1 Kind unter st.Root (Lage, Drehung 90°), `zerstoert` → Kippung+Absenkung, `fehlt` → keins, VisibilityRange gesetzt. Gegenprobe (Zweig entfernt) rot, verifiziert.
- Bewertung (ehrlich): 9/10 (Editor/Validator-Teil und Block-Kollision noch offen, bewusst zurückgestellt).
