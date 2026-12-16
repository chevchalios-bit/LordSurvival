# Skill ls-blockfamilie-bauen (Lord 16.12. 18:38 „Ja, Speicher die Skills und lass sie die Bauer direkt nutzen“)

Für Block-Bauer 1–3: neue Blockfamilie bauen. Rechnen ist billig (60 Blöcke ≈ 30 s), teuer sind Runden mit Note 8. Befund: `docs/qs/BLOCKBAU_BESCHLEUNIGEN.md`.

1. **Vorher lesen**: Master-Kapitel (grep in `docs/REGISTER.md`), Fehlliste des Planers, Lord-Regeln (gebaeude-regeln-16-12, regeln-lord-bau-details). Quellen prüfen (7 Days, Lords Assets, CC0/Poly Haven), 2–3 Echtfotos als Referenz.
2. **Muster zuerst**: EINE Variante, EINE Größe, alle 3 Lagen (`_mitte/_vorn/_hinten`), alle Zustände (heil, verwittert, beschädigt, zerstört). Nur das Muster benoten und nachbessern bis 9. Nicht 300 Blöcke vor der 9 erzeugen.
3. **9er-Checkliste** (Pflicht, streng benoten, eigene Note eher 1,5 tiefer ansetzen):
   - Echtfoto neben dem Block, gleicher Blickwinkel; Nahbild + 400-%-Ausschnitt + 5/20/50 m.
   - Blockraster: Öffnungen/Teile = ganze Zellen, nichts ragt über die Zelle, zerstört bleibt in der Zelle.
   - Jeder texturierte Slot: Albedo + Normal(GL) + ORM; UVs gleiche Texeldichte, nahtlos am Raster; Lack ohne Flecken (Albedo ±1,2 %).
   - Fenster/Türen/Tore/Luken/Zäune: eigene Blöcke, 3 Lagen, Drehpunkt wandert mit, Schwenk bleibt in der Zelle.
   - Animiert: `<id>-col`, `blatt`/`blatt-col`, Clips open/close, Ruhelage zu; zerstört statisch. Erst fertig, wenn im Spiel bewegt.
   - Funktion (Lord 16.12. 18:47): alles, was Crafting-Station oder Behälter sein könnte, gleich als solches bauen: `station` {art aus StationKind, stufe}, `container` {slots, beute} mit Knoten `tuer_`/`klappe_`/`schublade_` und Clips open/close; Strom-Geräte `braucht_strom`, `verbrauch_w` > 0, `strom_fallback` (keiner/handkurbel/gas/feuer/von_hand) und an/aus-Zustand. Lampen sichtbar/leuchtend, Funktionsknoten (anzeige_n, hub_n …).
   - **Charakter UND Realismus** (Lord 16.12. 20:08, gilt für neue Blöcke und Remaster): stimmige, charaktervolle Texturen und Farbwirkung mit Geschichte (Gebrauchsspuren, Marken-/Lore-Farben, eigene Handschrift wie die alten Blöcke), nicht nur fotorealistisch-neutral. Tafel: Charakter eigene Zeile in der Note; neutral-graues Ergebnis = keine 9.
   - 4–5 Geometrie-Varianten je Familie, alle Formteile (gerade, Ecke außen/innen, Ende).
4. **Spielprüfung**: Funktion (open/close, Lage, Kollision, Lader) möglichst selbst mit Godot headless in der Cloud (Weg Beta-Tester: Godot 4.7.2 mono von GitHub-Release, dotnet-sdk-8.0 per apt, xvfb). Optik mit echter GPU gebündelt am PC über BB1.
5. **Ausrollen**: Größen/Farben/Varianten aus dem fertigen Muster per Unteragent (Sonnet/Haiku); Noten bleiben beim Opus-Thread.
6. **Baukasten**: neue Familien mit `tools/blockbau/familie.py` + `verfall.py` bauen (Vorlage `p32_tuer_stahl_baukasten.py`), nicht mehr eigene Schleifen/Clips/Zerstört-Logik.
7. **Vorabprüfung vor jeder Lieferung**: `python tools/blockbau/vorab_pruefung.py <ordner>` (+ `uv_pruefung.py`, `spalt_pruefung.py`, `pruef_schwenk.py` bei Schwenkteilen). Liefern nur bei 0 Befunden oder begründeter Ausnahme im QS_CHECK.
8. **Liefern**: GLBs + `zugaenge_<bb>.json` auf dem eigenen Branch, nie `neue_bloecke.json` direkt. Danach `ls-fertig-pruefen`.

Regeländerung von Lord: an einer Stelle im gemeinsamen Code ändern und alle Familien neu rechnen, nicht jede Familie von Hand; Regel sofort in die Rollendatei.
