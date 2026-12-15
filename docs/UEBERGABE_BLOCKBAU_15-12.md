
## Planer: Verfallsstufen je Gebäude (Lord 15.12. 22:10)
Der Planer muss jedes Gebäude in mehreren Verfallsstufen erzeugen können, auch halb zerfallen (Teile intakt, Teile Ruine):
- Stufen je Block: heil, leicht (verwittert), mittel (beschaedigt), stark (zerstoert); Einzelblock-Zustand = Suffix im Namen.
- Gemischt je Gebäude: Zerfall wandert von einer Seite/vom Dach her; Übergang Wand heil → Halb-/Viertelblöcke → Loch → Schutt (Blöcke halb_*, viertel_*, bruch, schutt).
- Je Gebäudeart mehrere Varianten (V0–V4) mal Verfallsstufe: Gesamtstufe 0–3 plus Zufalls-Seed für Teilzerfall.
- Gleiche Material-Definition (game/assets/material_defs/<material>.json), damit Übergänge nahtlos sind.
