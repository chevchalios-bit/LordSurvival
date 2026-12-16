# Testpaket Block-Bauer 2 (16.12.) – nur für den gebündelten Spieltest, NICHT im Index
15 GLB (Rolltor p30, Wellblechzaun p31), alle Poly-Haven-CC0, erzeugt in der Cloud mit tools/blockbau/p30_rolltor.py und p31_zaun_wellblech.py.

## Bitte prüfen (Spielbild gleiche Kamera, Liste W)
1. Rolltor `ls_block_rolltor_industrie_4x3_mitte`: Clip `open` → Endleiste + `blatt-col` fahren nach oben (Verschieben), Panzer `panzer` wickelt sich per Skalierung y in den Kasten (ohne Kollision); `close` zurück. Ruhelage zu. Spieler kann im offenen Zustand durchgehen (lichte Höhe 2,63 m, Breite 3,85 m).
2. Lagen `_mitte/_vorn/_hinten` in einer Wand aus Ziegel/Beton: Schienen sitzen an den Laibungen, keine Lücke, Panzer bündig vorne bzw. hinten. Bei `_hinten` liegt der Wickel vor dem Panzer (sonst nicht in der Zelle).
3. `_zerstoert` statisch, ohne Clip, unterer Teil begehbar.
4. Zaun `ls_block_zaun_wellblech_flicken_*`: Reihe gerade_2x2 + Ecke + um 90° gedrehtes gerade_2x2 + Ende: Ecken geschlossen (Spalt ≤ 2 cm), nichts schwebt; Lagen vorn/hinten an der Grundstücksgrenze.
5. Material im Spiel = Blender-Vorschau (kein Überschreiben durch den Lader, keine weißen Kollisionsnetze).
Ergebnis bitte an Block-Bauer 2 (Thread „Türen, Tore und Zäune als Blöcke bauen“).

## Runde 2 (nach Spieltest 1, 16.12.)
- Rolltor: Kollision "blatt" fährt jetzt um die volle Panzerhöhe → lichte Höhe offen = 2,63 m. Bitte zusätzlich prüfen: Clip `close` (Tor schließt wieder, Kollision unten), Spielfigur geht durch das offene Tor und wird vom geschlossenen gestoppt.
- Zaun: Randbleche laufen 12 mm über die Blockkante und stehen senkrecht (keine Drehung am Rand) → Stoß gerade/Ecke ohne Schlitz. Bitte Ecke mitte und vorn erneut aus der Nähe.

## Nachtrag Runde 2b: Texturen als gemeinsame Dateien (extern/)
- `extern/glb/` (3 GLB) verweisen per `uri` auf `extern/tex/*.jpg` statt eingebetteter Bilder (glbbau `LS_TEXDIR`).
- Ziel: jedes Bild nur einmal im Repo und im VRAM (geteilte Ressource), volle Familie ~200 MB statt ~450 MB.
- Prüfen: Import ohne Fehler, Materialien wie die eingebetteten Gegenstücke (kein Weiß), Texturen in beiden Rolltoren dieselbe Ressource.

## Nachtrag Runde 2c: Stahltür 1×2 (tueren/)
- ls_block_tuer_stahl_lager_1x2_<mitte|vorn|hinten> + _mitte_zerstoert. Knoten "blatt" dreht um das Band (x=-0,45), Clip open/close 1,1 s; vorn schlägt nach außen auf, mitte/hinten nach innen.
- Prüfen: E öffnet/schließt, Blatt schlägt nicht in die Nachbarwand, Durchgang 0,90 × 1,95 frei, zerstört statisch ohne Clip.
