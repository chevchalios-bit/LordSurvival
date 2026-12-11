# QS_CHECK – Makarov im Inventar (Master 12a, UI)
- **A (Auftrag):** Lord 11.12.: Makarov steht als „Werkzeug“, Symbol ist weißer Platzhalter. Beides beheben.
- **G (Grund):** `UiItems.Group` kannte nur keule/machete/rohr als Waffe → alles andere Haltbare = Werkzeug. Es gibt kein `assets/ui/items/makarov_pm.png`, daher Strichsymbol-Ersatz. Andere Schusswaffen: es gibt nur die Makarov als haltbaren Gegenstand, kein weiterer Fehler.
- **M (Maßnahme):** Makarov → Gruppe „Waffe“; Bildstudio rendert das echte Waffenmodell (`makarov_pm.glb`, langes Magazin ausgeblendet) nach `assets/ui/items/makarov_pm.png`. Test in GameDesignTest.
- **P (Leistung):** vorher/nachher unverändert, ein 256-px-PNG, einmal geladen (Cache `ItemPic`), 0 B je Bild.
- **V (Vergleich):** Vorher `vorher_lord.jpg` (Lords Screenshot), Nachher `nachher_icon.png` (Cloud-Render, lavapipe). 7 Days/UL zeigen Waffen ebenfalls als gerendertes Modell.
- **Master-Abgleich:** Kap. 12a (gerenderte Gegenstandsbilder). Kein Spielbild aus dem Release auf Lords PC – bitte dort ansehen (Aktualisieren.bat, dann `--import` legt die .import an).
- Volle Suite nicht gelaufen (nur GameDesignTest-Gruppe, grün).
