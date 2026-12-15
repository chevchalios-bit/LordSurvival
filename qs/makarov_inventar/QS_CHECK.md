# QS_CHECK – Makarov im Inventar (Master 12a, UI)
- **A (Auftrag):** Lord 11.12.: Makarov steht als „Werkzeug“, Symbol ist weißer Platzhalter. Beides beheben.
- **G (Grund):** `UiItems.Group` kannte nur keule/machete/rohr als Waffe → alles andere Haltbare = Werkzeug. Es gibt kein `assets/ui/items/makarov_pm.png`, daher Strichsymbol-Ersatz. Andere Schusswaffen: es gibt nur die Makarov als haltbaren Gegenstand, kein weiterer Fehler.
- **M (Maßnahme):** Makarov → Gruppe „Waffe“; Bildstudio rendert das echte Waffenmodell (`makarov_pm.glb`, langes Magazin ausgeblendet) nach `assets/ui/items/makarov_pm.png`. Test in GameDesignTest.
- **P (Leistung):** vorher/nachher unverändert, ein 256-px-PNG, einmal geladen (Cache `ItemPic`), 0 B je Bild.
- **V (Vergleich):** Vorher `vorher_lord.jpg` (Lords Screenshot), Nachher `nachher_icon.png` (Cloud-Render, lavapipe). 7 Days/UL zeigen Waffen ebenfalls als gerendertes Modell.
- **Master-Abgleich:** Kap. 12a (gerenderte Gegenstandsbilder). Kein Spielbild aus dem Release auf Lords PC – bitte dort ansehen (Aktualisieren.bat, dann `--import` legt die .import an).
- Volle Suite nach frischem Import: 260/260 grün (Code-QS bestätigt). LIZENZEN.md: ROT-Zeile für Makarov-Modell und Symbol ergänzt.
- **Schrift/Logos:** keine eigenen; Aufkleber am Magazin stammt aus der Modelltextur (Lords Makarov-Kit), nicht verändert.
- **Maße:** Symbol 256×256 px RGBA, Pistole füllt ~90 % der Höhe; Modell unverändert in Originalgröße.
- **Bild-QS (19:15):** FREI mit 3 P2 (Kontrast dunkel auf dunkel, Magazin steht vor, QS_CHECK-Zeilen). Kontrast/Magazin/Seitenansicht später.

## Master-Treue (v19, Liste Z)
- **Gruppe Waffe (Makarov):** Kapitel 12a, Zeile 1109: „Die gesamte Oberfläche orientiert sich sehr stark an Undead Legacy: Aufbau, Anordnung der Fenster, Bedienlogik, Informationsdichte und Farbcodierung der Qualitätsstufen.“ Vorbild Undead Legacy: Inventarfilter Waffen/Werkzeug getrennt, Schusswaffen unter Waffen. Ein eigenes Kapitel nur für die Gruppenzuordnung gibt es nicht (kein Kapitel, Vorbild UL).
- **Item-Bild:** Kapitel 12a, Zeile 1109: „Grafiken, Symbole, Schriften und Texte sind eigene Entwürfe. Dateien aus Undead Legacy werden nicht übernommen.“ Das Bild ist ein eigener Render, abgeleitet vom Mod-Modell (Lords Makarov_Kit, ROT in LIZENZEN.md), nichts aus UL kopiert. Das Bildstudio folgt der 12a-Vorgabe „gerenderte Gegenstände“ aus docs/LIZENZEN.md; ein wörtliches Kapitel dazu gibt es nicht (kein Kapitel, Vorbild UL/7DtD gerenderte Item-Icons).

## Nachbesserung 12.12. (Lord: „Icons sollten so sein, wie die Vorlage es verlangt“)
- Bild-QS-P2 umgesetzt: Seitenansicht schräg liegend wie axt/machete/hammer, hell statt dunkel auf dunkel, Magazin bündig (Zusatzmagazin „Magazin_Lang“ wirklich ausgeblendet, vorher blieb es sichtbar). Neu: v2 (entfernt).
- Vorlage = 12a/UL: gerenderte Gegenstandsbilder im gleichen Stil wie die übrigen Waffensymbole. Falls Lord eine andere Vorlage meint (Vorlage.png im Projektordner zeigt ein Haus), bitte nennen.

## Vergleichstafel UL/Lords Mod (12.12. 06:15)
- Vorbild: Lords Mod-Icon `I:\7 Days Mods\Makarov_Kit\Vorschau\4_icon_gunHandgunT1MakarovPM.png` (UL/7DtD-Waffensymbol, nur intern als Referenz, nichts übernommen). Tafel liegt nur in den Projektdateien (makarov_inventar/vergleichstafel_ul_vs_neu.png), nicht im Repo (Fremdmaterial ROT, nie an Discord).
- Vorbild-Merkmale: reine Seitenansicht (Lauf nach rechts, waagerecht, keine Kippung), Waffe füllt das Bild, dunkle Oberfläche, transparenter Hintergrund, kein Rahmen im Bild.
- Umsetzung v3 (`nachher_icon_v3.png`, ersetzt v2): Kamera für Schusswaffen auf reine Seitenansicht (ItemStudio.Frame), keine Modellkippung, Magazin bündig. Der Rahmen des Inventarfelds kommt aus der UI, nicht aus dem Bild.
