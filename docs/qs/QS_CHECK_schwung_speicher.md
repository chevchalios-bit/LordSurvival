# QS_CHECK – Schwung-Speicher (Branch claude/project-thread-febiyd)

**Master-Abgleich (Liste Z):** Kap. 10e/13d „Leistung“: „0 B Speicherbelegung je Bild im Spieltakt“ (CLAUDE.md, Technik/Leistung). Kein Master-Text zur Haltung geändert; 7DtD-1:1-Haltung (S19) unberührt.

## G (Code/Tests)
- Ursache Belegung: `Player.Attack` und `SwingHit` nutzten `GetTree().CreateTimer(..).Timeout += Lambda` (SceneTreeTimer + Closure + Callable je Schwung/Treffer); `Inventory.Best` nutzte LINQ (OrderByDescending) je Schwung/Treffer.
- Fix: Felder `_hitDef/_hitT/_rollT` + `NahkampfZeitgeber(dt)` in `_PhysicsProcess` (läuft auch bei Frozen/Tot-Rückkehr vorher); `Best` als Schleife (gleiche Reihenfolge: Q, dann Cond, erstes bei Gleichstand).
- Neuer Test `Waffen: Nahkampf-Schwung über Player ohne Belegung je Bild`: Rohr/Axt, mit/ohne Treffer, 90 Bilder über den echten Spielweg. Vorher max 240 B (Fehlschlag) / 960 B (Treffer), danach 0 B in allen Bildern. Gegenprobe am alten Stand rot. Ego7Test misst zusätzlich Bild 1–6 nach `Swing()` (≤64 B).
- Volle Suite Cloud (Linux, headless): alle bestanden, 0 FEHLER.

## P Leistung (vorher/nachher)
Schwungstart/Treffer Hauptfaden: vorher bis 960 B/Bild, nachher 0 B/Bild (Debug-Build ohne Grafik). PC-Release-Messung (9–21 KB aus der Ober-QS) steht aus, beim Leistungsprüfer anzumelden.

## Test „Axt im Bild“ (offen, nicht behoben)
In der Cloud (Einzellauf `LS_TEST=Waffen` und volle Suite) **grün**: Ausnahmen nur @0.85 (Axt, Hammer), Machete @0.75, Ruhe Axt/Hammer – wie die Liste `Ego7AusDemBild`. Die rote Meldung der Ober-QS (0,75–0,85 außerhalb) lässt sich hier nicht nachstellen. Die Ausnahmeliste wurde **nicht** erweitert. Nächster Schritt: Messtext des roten PC-Laufs (Zeile „AUS DEM BILD (Handgelenk …, Faust …, Clip nicht 1:1)“) nachreichen; Verdacht: `einsZuEins` (Armgruppe Wippen ≥2 cm/2°) oder Grenzwert 1,15 knapp, plattformabhängig.

## M/V/A
Keine Optik-, Maßstab- oder Gebäudeänderung.

## Nachtrag 18.12.: Axt im Bild am PC rot – Ursache gefunden
PC-Messzeile (QS_LAUF_1812b, Windows): AUS DEM BILD bei Machete @0,75, Axt @0,85, Hammer @0,85 – ohne „Clip nicht 1:1“, also 1:1-Nachweis erfüllt. Die Ausnahmeliste `Ego7AusDemBild` (Schlüssel „…@0.75“) griff nicht, weil der Schlüssel mit `{ph:0.00}` kulturabhängig formatiert wurde: unter Windows de-DE entsteht „0,75“. Fix: InvariantCulture an beiden Stellen. Die Liste wurde **nicht erweitert**; sie enthält unverändert nur die von Lord (S19, 10.12. 15:34) benannten 7DtD-Fälle, am PC gemessen Handgelenk 1,28–1,38 (= Original-Nachweis). Cloud (en/invariant) war immer grün, am PC ist Bestätigung im nächsten Lauf nötig. Die Probe „Ausrüstung Taste P“ ist nicht Waffen-Code (Auswertung der Zeilen „fehlt“ trotz ok) – Eigentümer prüfen.
