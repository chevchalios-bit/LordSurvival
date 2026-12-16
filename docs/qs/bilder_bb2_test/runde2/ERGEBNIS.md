# Spieltest Block-Bauer 2, Runde 2 (Commit 9a0519f4), 16.12.
| Punkt | Ergebnis |
|---|---|
| Zaun-Stoss gerade/Ecke, mitte und vorn | OK: Strahlprobe alle 2,5 mm in 4 Hoehen, 0 cm Luecke (Front und Seite) |
| Rolltor offen begehen | OK: Figur (Kapsel 0,6 x 1,8) kommt durch; Kollision "blatt" offen ab 2,63 m |
| Rolltor close + begehen | OK: Kollision 0..2,63 m, Figur wird gestoppt |
| extern/-Texturen | OK: Import ohne Fehler; heil/beschaedigt nutzen 8 Albedo als dieselbe Ressource; kein weisses Material |
| Tuer mitte/vorn/hinten | OK: Clips open/close 1,1 s; offen frei 0,87 x 1,94 m (Soll 0,90 x 1,95); zu gesperrt |
| Tuer Schwenk | FEHLER (klein): Blatt reicht beim Schwenk bis x -0,54, also 4 cm ueber die Blockkante in den Nachbarblock (mitte/hinten in der Wand) |
| Tuer zerstoert | OK: statisch ohne Clip, frei 0,62 x 1,95 m |
| E-Taste | NICHT geprueft: das Spiel hat fuer diese Bloecke noch keine Bedienung; geprueft wurden die Clips per Skript |
Gemeinsame Texturen auch fuer die Wandsets: ja, sinnvoll (weniger Repo und VRAM); Umbau der Wandset-GLB spaeter in einem eigenen Schritt.
