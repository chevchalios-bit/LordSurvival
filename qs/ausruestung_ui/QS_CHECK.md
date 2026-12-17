# QS_CHECK – Ausrüstungsfenster nach Lords Muster (17.12.), Master 12a UI
Quelle: Lords Wunsch 17.12. 07:05–07:11 (Layout nach Referenzbild, Optik unser UI, Plätze Kopf, Maske, Brust, Gürtel, Hose, Schuhe).

- **A Aufgabe:** `CharacterWindow` (Taste C) neu: Haupt-/Zweitwaffe 1/2, 6 Kleidungsplätze, Waffen 3–5, Schnellzugriff 6–0, Magazinanzeige, Rucksack + Taschen, Wertebalken. Kit: Slot mit Lichtfleck, Eckmarke, Ghost-Symbol für leere Plätze; Fensterkopf mit türkisem Strich (wirkt in allen Fenstern).
- **G Gültigkeit:** Build 0 Fehler; 56 UI-Vorschaubilder gerendert (Cloud, lavapipe), Kiste/HUD/Ausrüstung geprüft. `AusruestungTest` (3 Prüfungen) im TestRunner.
- **M Master:** 12a UI (neues Fenster = Vergleichstafel vorab, abgenommen von Lord im Thread 17.12.); Scavenger-Regel 11.12.: Magazine keine Gegenstände, nur Anzeige.
- **P Leistung:** reines UI aus Containern, Slot zeichnet in `_Draw` (ein Textur-Aufruf mehr je belegtem Fach, Glow-Textur einmal gebaut, 0 B je Bild im Spiel). Messung im Release-Build am PC steht aus (Cloud-Sparmodus).
- **V Vorher/Nachher + Vergleich:** `vergleich_referenz_ls.png` (Lords Referenz links, unser Fenster rechts), `nachher_ausruestung.png`. Vorher-Bild des alten Fensters nicht erzeugt (Fenster war nirgends verdrahtet).
- **Master-Abgleich / offen:** Kleidung, Rucksack, Taschen, Gewehre, Rüstungs-/Kälte-/Hitzewerte gibt es im Spiel noch nicht (Master 06, R27): Plätze bleiben leer, Werte zeigen „–“. Verdrahtung des Hosts in Main.cs macht der Spiel-Thread. Handschuhe fehlen bewusst (Lord nannte sie nicht).

## Nachtrag 17.12. (Lord: „alles an UI und GUI, aus einem Guss“)
- HUD: Wertebalken gerade mit Teilstrichen statt Schräge, Glasflächen mit türkisem Streifen links, Kompassband mit türkischer Unterkante. Alle anderen Fenster (Händler, Karte, Menü, Tod, Einstellungen, Kiste, Aufträge, Tagebuch) nutzen dasselbe Kit und zeigen den neuen Look; Übersicht `ui_gesamt_17-12.png` (6 von 56 Vorschaubildern).
- P: nur `DrawLine`/`DrawRect` in vorhandenem `_Draw`, 0 B je Bild.
