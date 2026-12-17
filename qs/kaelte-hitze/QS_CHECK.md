# QS_CHECK Kälte/Hitze (Kern-Mechanik Punkt 1)
Branch claude/project-thread-a99njm. Master v19 Kap. 02 (Überleben), Roadmap R27/GD-03 vorgezogen als Schalter.

- **A (Auftrag):** Lückenliste Punkt 1 „Kälte/Hitze/Wetterbelastung“. Erledigt: Kerntemperatur, Körpernässe, Stufen Kälte/Hitze 1–3, Wirkung auf Ausdauer, Gesundheit, Hunger/Durst, Speicherstand.
- **G (Quellen):** UL führt `ulmTempCore` (Hitze Stufe 1 bei 4 < Wert < 8, `buffStatusCheck01`); die Zahlen stehen in UndeadLegacy.dll und sind aus XML nicht lesbar (docs: WERTE_7DTD_SPIELER.md, Abschnitt Temperatur). **Alle Zahlen sind Annahmen** (Außentemperatur 5–20 °C mit Tagesgang, Wetter −2…−5, Komfort 10–30 °C gefühlt, Stufen 36/35/33 und 38/39/40,5 °C, Kleidung bis +14 °C). Nichts kopiert.
- **M (Master):** Kap. 02 Überleben, Zustände mit Behandlung; Einstellung zum Zurückdrehen: `temperatur` (Standard **aus**) und `temperatur_staerke` 25–300 %. Aus = Verhalten wie vorher (Test).
- **P (Leistung):** `TickClimate` je Physiktakt, nur Gleitkomma-Rechnung, Struct ohne Belegung, 0 B erwartet. **Nicht gemessen** (nur Cloud, PC-Messung beim Leistungsprüfer anzumelden).
- **V (Nachweis):** Test Regel G6 grün (Cloud, Godot 4.7.2 headless): Schalter aus ändert nichts; Regennacht ohne Schutz Stufe 3 nach 34 Spielminuten; drinnen, am Feuer, mit Kleidung bleibt 37 °C; Nässe steigt/trocknet; klarer Tag ohne Wirkung; Hitze im heißen Biom, Stärke 50 % milder. Einstellungsliste-Test grün (40 Einstellungen, 21 eingebaut). Kein Spielnachweis am PC.
- **Offen:** Feuer-Anbindung (`NearFire` wird noch nicht aus Feuerzellen gefüllt), Kleidungssystem (`Insulation` = 0), Biom-Offset (0), HUD-Anzeige, Hash-Test der Welt nicht betroffen (keine Weltgenerierung geändert).
