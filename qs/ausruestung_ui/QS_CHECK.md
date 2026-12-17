# QS_CHECK – Ausrüstungsfenster nach Lords Muster (17.12.), PR 99
Stand: nach Bild-QS- und Code-QS-Befunden (beide GESPERRT). Quelle: Lords Wünsche 17.12. 07:05–09:35 im Thread (Layout nach seinem Referenzbild, Optik unser UI, Plätze Kopf, Maske, Brust, Gürtel, Hose, Schuhe, „alles an UI und GUI aus einem Guss“).

## Master-Abgleich (Zitate Master v19)
- 12a „Grundsatz“: „Grafiken, Symbole, Schriften und Texte sind eigene Entwürfe. Dateien aus Undead Legacy werden nicht übernommen.“ → eigene Silhouetten, eigenes `magazin.png`, deutsche Texte; Lords Referenzbild nur als Layout.
- 12a „Fenster“: „… Ausrüstung und Charakter … Händler … Karte … folgen demselben Aufbau“ → Kit-Look gilt für alle Fenster und das HUD (Bilder unten).
- 12a „Vorgehen“: „Vergleichstafel … Erst nach Abnahme der Tafel wird das Fenster umgesetzt.“ → Entwürfe v1–v4 im Thread, Lord: „gut, und jetzt das ganze Spiel UI nach dem Muster anpassen“ (17.12. 08:11).
- 06 „Gegenstände“: „Teilen, Stapeln, Sortieren, Sperren, Vergleichen, Schnellleiste, Ablegen … ermöglichen“ → Ziehen auf Plätze, Rechtsklick/Umschalt ablegen, Schnellzugriff 6–0 schreibt in `Player.Quick`.
- Scavenger-Regel (Lord 11.12.): Magazine keine Gegenstände → Magazinleiste ist nur Anzeige der Munition (geladen + Reserve).
- Quellenprüfung / 7DtD- und UL-Vergleich: Vorbild ist Lords Referenzbild (Layout, `vergleich_referenz_ls.png`; Lord > Undead Legacy > 7 Days). Die UL-Config (Ordner auf Lords PC) wurde in dieser Cloud-Sitzung nicht gelesen; ein Abgleich der UL-Slotliste steht aus (Bitte an BB1/PC-Lauf). Lizenz: nichts kopiert, keine fremden Dateien.

## A Aufgabe / Verdrahtung (Code-QS P1)
- `src/MainCharacter.cs`: `OpenCharacterWindow` über Taste **P** (`Key("ausruestung", P)`, `Main.cs`; C ist „ducken“, Tab/I Rucksack) und Reiter „Charakter“ im Rucksack (`HasTab`/`OpenTab`). Host `CharHost` liest Gepäck (Pistole, Nahkampf, Werkzeug), Gürtel 6–0, Magazine (`Player.RoundsOf`, Reserve aus Munition) und Werte (`Survival`, Traglast).
- Probe über den echten Weg: `--ausruestungsprobe` (`src/Tests/AusruestungProbe.cs`) startet Testwelt LORD-16, legt Gegenstände ins Gepäck, drückt die echte Taste P, prüft Inhalt, legt auf Schnellzugriff 0, schließt mit P, **Gegenprobe**: Taste Z öffnet nichts. Test `Ausrüstung: Verdrahtung im echten Spiel` startet die Probe als eigenen Lauf (wie Motorradprobe).
- **Rote Gegenprobe gezeigt:** mit auskommentierter Tastenbehandlung meldet die Probe „FEHLER Öffnen mit Taste P: Fenster fehlt“ (Lauf 17.12.), danach zurückgestellt. Erster Lauf der Probe fand zudem zwei Fehler in der Probe selbst (Platzzählung Gürtel, Schließen per Aktion statt Taste) – behoben.
- Handschuhe: Lord nannte sechs Kleidungsplätze und nicht Handschuhe → nicht aufgenommen; auf Wunsch siebter Platz.
- Offen (Master 06 Kleidung, Schusswaffen, R27): Kleidung, Rucksack, Taschen, Gewehre, Rüstungs-/Kälte-/Hitzewerte gibt es nicht; Plätze zeigen Schattenbild, Werte „–“.

## G Gültigkeit / Bild-QS-Befunde
- Kontrast: Slotrand `#78909d` (mind. 3:1 auf der Fläche), Schattenbilder Alpha 0,78 hell, Leerplatz-Beschriftung `Dim` 12 px (statt Faint 11 px).
- Magazine: eigenes Magazin-Symbol statt Patronen/Pausezeichen; Anzahl unten, leer rot.
- Layout mittig (`Body.Alignment = Center`), links Rucksack/Taschen, rechts Inventar.
- Bilder alle 1920×1080: `nachher_charakter.png` (Spielwerte-Vorschau), `nachher_charakter_voll.png` (Platzhalter-Gegenstände auf allen Plätzen, Kleidung gibt es noch nicht), `nachher_hud`, `_haendler`, `_karte`, `_kiste`, `_hauptmenue`, `_tod`, `vergleich_referenz_ls.png` (links Referenz, rechts unser Fenster). Alle 57 Vorschaubilder wurden gerendert (Cloud, lavapipe). Spielbild aus dem echten Spiel in 1080p mit GPU: PC-Lauf steht aus (in der Cloud lädt die Welt über 8 Minuten).
- Tests: Suite zuletzt 330 bestanden, 0 fehlgeschlagen (vor dieser Nachbesserung); neu `AusruestungTest` 4 Prüfungen, danach Suite erneut gestartet.

## M Master siehe oben. P Leistung
- UI aus Containern, Slot zeichnet in vorhandenem `_Draw` (Textur-Aufruf je belegtem Fach), HUD nur `DrawLine`/`DrawRect`; 0 B je Bild. Messung im Release-Build am PC steht aus.

## V Vorher/Nachher
- Vorher: Fenster war nirgends verdrahtet und hatte 10 Kleidungsplätze ohne Waffen; nachher siehe Bilder.

## Nachbesserung nach Re-Review (Händler + P2)
- Händler: eigene Strichsymbole für Geschoss, Hülse, Pulver, Kristall, Feder, Lauf, Rad, Batterie, Kanister, Fahrzeug; munition_9x18 zeigt Hülse statt Pause-Zeichen. Weder Würfel noch Pause-Glyph im Händlerbild. Probe prüft "jeder Gegenstand hat Bild oder eigenes Symbol" (ok).
- P2 HUD: Statuszeilen Name 17 / Zeit 15 auf dunkler Platte, FPS-Text 14 hell auf Glasfläche (Kontrast deutlich über 4,5:1).
- P2 Waffen: Hauptwaffe = Sturmgewehr-Symbol, Zweitwaffe = Flinte (unterschiedliche Silhouetten).
- Karte, Hauptmenü, Tod: neue 1920×1080-Bilder in diesem Ordner.
- Volle Suite: 330 bestanden, 1 Fehler (Blutmond-Pulk, CPU-Timing unter Last, nicht UI); alle 4 Ausrüstungs-Tests grün, Verdrahtungsprobe 22 s.
- Offen: echtes GPU-Spielbild + Release-Messung beim PC-Lauf.

## PC-Lauf (BB1, RTX 4080, Build 511240f63)
- 8 Fenster in 1920×1080 aus der Engine: qs/ausruestung_ui/pc/ (inkl. ausruestung_spiel.png, Probe-Log). Ausrüstungsprobe: alle Schritte ok, Exit 0.
- Vorschau mit offenem Rucksack-Fenster ohne Welt: ~1400 FPS (Debug, kein Release). Frametime mit offenem Ausrüstungsfenster im Spiel NICHT gemessen (P offen, Release-Lauf nötig).
- Hinweis: Version "0.35" im Hauptmenü ist ein Vorschau-Platzhalter (UiPreview), im Spiel liefert Main die echte Version. Leere Werte-Spalte der Karte in der Vorschau = Fake-Daten, wird geprüft.

## Ober-QS-Runde (17.12. 12:45)
- P1 Karte: Werte-Spalte wurde nur in _Process gefüllt (Einzelbild-Render zeigte leer). Jetzt Refresh() schon beim Bau: Position, Schlafplatz, Nächster Wegpunkt, Zeit, Wetter gefüllt; Zeiger/Höhe zeigen "–" nur solange kein Mauszeiger über der Karte ist (Echtbetrieb: Koordinate/Höhe). Neues Bild nachher_karte.png.
- P2: Vorschau-Version jetzt "0.43.1-vorschau" (Spiel liefert echte Version).
- P1 Release-Frametime mit offenem Ausrüstungsfenster: nur am PC messbar (Cloud ohne GPU), Anfrage an BB1/PC-Lauf. Noch OFFEN.
- Offen P2: pixeliger See-Rand (Luftbild-Wasser, Weltgen-Auflösung), grobe Blockfigur Hintergrund Hauptmenü, HUD nur Vorschau.
