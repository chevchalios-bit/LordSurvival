# QS_CHECK – claude/poi-schweben-fix (Master v19 Kap. POI-Zustände/Statik, Live-Test 13.12. Fund 1)

**Änderung:** `PoiBlocks.EntferneOhneHalt(Plan)` (aus `Bauernhaus.OhneHalt` verallgemeinert, Bauernhaus ruft es nur noch auf). Nach `Settle` entfallen Deko, Requisiten, Streugut, Türblätter, Kisten und Schläfer ohne Tragzelle unter dem Fußpunkt. Eingehängt in `PoiVorschauDatei` (Prefab-Vorschau Ruine/Zerstört). Zellen und Weltgenerierung unverändert.

- **A (Ablauf):** Branch von `claude/project-thread-yt8v8e`, nicht nach main.
- **G (Gültigkeit):** Neuer Test „POI-Prefab: Ruine/Zerstört – … schweben nicht“: Säule mit Lücke; Deko/Schläfer/Kiste/Requisit über der abgefallenen Zelle entfallen, Deko auf tragender Zelle bleibt. Bestanden.
- **M (Maßstab/Master):** keine Maßänderung; Block 1 m, Fußpunkt = Zelle unter `foot.Y - 0.05` wie im Bauernhaus.
- **P (Leistung):** nur Einmalrechnung beim Planbau (ein Settle auf Kopie, linear in Zellen). Kein Eingriff in Bildschleife, 0 B je Bild. Vorher/Nachher: unverändert.
- **V (Verhalten alte Welten):** Hash-Konstanten unberührt; Bauernhaus-Pfad inhaltlich identisch (gleiche Logik verschoben).
- **Master-Abgleich:** Zustände heil/zerstört/völlig zerstört, „nichts schwebt“ (Bauernhaus-Regel) jetzt für Prefab-POIs.
- **Grenzen:** Spielbilder Vorher/Nachher der Rudis-Werkstatt-Ruine nicht gerendert (braucht GPU-Lauf). Plan-Dateien/poi_editor.tscn fehlten auf dem Branch (nur lokal, ungetrackt), deshalb waren 2 POI-Editor-Tests ohne sie rot.
