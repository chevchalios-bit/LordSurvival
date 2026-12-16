
## Planer: Verfallsstufen je Gebäude (Lord 15.12. 22:10)
Der Planer muss jedes Gebäude in mehreren Verfallsstufen erzeugen können, auch halb zerfallen (Teile intakt, Teile Ruine):
- Stufen je Block: heil, leicht (verwittert), mittel (beschaedigt), stark (zerstoert); Einzelblock-Zustand = Suffix im Namen.
- Gemischt je Gebäude: Zerfall wandert von einer Seite/vom Dach her; Übergang Wand heil → Halb-/Viertelblöcke → Loch → Schutt (Blöcke halb_*, viertel_*, bruch, schutt).
- Je Gebäudeart mehrere Varianten (V0–V4) mal Verfallsstufe: Gesamtstufe 0–3 plus Zufalls-Seed für Teilzerfall.
- Gleiche Material-Definition (game/assets/material_defs/<material>.json), damit Übergänge nahtlos sind.

## Stand 16.12. 01:50 – Klinker heil freigegeben (Note 9, Koordinator)
- Klinker-Wandset heil: 267 GLB (Formen inkl. neue `stirn`, Varianten _v2.._v4, Zustände verwittert/beschädigt/zerstört), Atlas 1 Material, ≤ 7 Surfaces, Steinwahl im Shader nach Weltposition (`game/assets/materials/wandset_stein.gdshader`, `WandsetStein.cs`, UV2 = Stein k+2, Lage). Commit 6c05dd17, Tests NeueBloecke/Musterhaus 41 grün.
- Offen: Rückseite (Hintermauerwerk grau, gekachelt) vor jeder Innenansicht; Discord-Tafel „Klinker (9/10)" liegt bereit unter tests/results/bilder/discord/bloecke (530–533), Senden wurde vom Auto-Modus-Klassifizierer gesperrt → Lord muss freigeben.
- Nächste: Stahlbeton/Beton nach gleichem Ablauf (Shader-Wahl nach Weltposition für Fleckenmuster, Schalungsbild, Ankerlöcher), dann Fenster, Tankstelle, Holz, Blech.
