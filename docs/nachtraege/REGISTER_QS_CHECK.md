# QS_CHECK – Stichwortregister (tools/register.py, docs/REGISTER.md)

Lord 16.12. 15:42 „Ja“ (Alternative zu graphify, das abgelehnt wurde: Konfig-Änderungen, Daten nach außen, nicht deterministisch).

- **A (Aufgabe):** deterministisches Register ohne KI, Fundstellen `Datei:Zeile` aus Überschriften, Master-Kapiteln, Fett-/GROSS-Begriffen, Listenköpfen und C#-Typnamen.
- **G (Grundregeln):** nur Lesen, kein Netz, keine Hooks, keine Installation, kein Eingriff in `~/.claude`. `archiv/`, `results/` und Master v18 ausgenommen. `_geheim\` wird nicht gelesen (nur docs, poi, qs, game/src).
- **M (Master-Abgleich):** kein Spielkapitel betroffen (reines Werkzeug); Rahmen Master 13c (Entwicklungsteam, Testwerkzeuge). Regeln werden nicht umformuliert, nur verlinkt.
- **P (Leistung):** kein Spielcode berührt; Spiel vorher/nachher unverändert. Lauf des Skripts ca. 0,3 s.
- **V (Verifikation):** `python3 -m unittest discover -s tests/tools -p "test_register.py"` → 6/6 grün (Überschrift+Zeile, Listenkopf/Fett/GROSS, Master-Kapitel, C#-Typen, Archiv ignoriert, deterministisch, `--check`, echtes Repo aktuell). Godot-Suite nicht berührt.
- **Messung (Stichproben, Tokens ≈ Bytes/4):** Register-Treffer + 25 Zeilen Ausschnitt gegenüber ganzer Datei: Wandstärke 122 vs 295, Einbaulage 201 vs 295, Kamine 1149 vs 36006 (Master), Containers 398 vs 6349, Geschosshöhe 432 vs 2661. Summe 2302 vs 45606 (5 Fragen). Das ist eine Obergrenze der Ersparnis, weil Agenten oft nicht die ganze Datei lesen.
- **Grenzen:** Stichwort-Treffer nur aus Überschriften, Fett/GROSS, Listenköpfen („Begriff: …“) und Typnamen; reine Fließtext-Begriffe fehlen. Dann normal mit grep im Quelltext suchen. Register nach Doku-Änderung neu erzeugen (`--check` meldet Veraltung). Größe ca. 290 KB (nur per grep lesen, nie ganz).
