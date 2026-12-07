# Spielbild der Nahkampfgriffe mit dem echten ArmRig

Nur Vorschau, nicht im Spiel: `GriffSpielbild.cs.txt` braucht `LordSurvival.Weapons` (Waffen-Branch) und die TA-Szene
(`spiel_vorschau.tscn`). Zum Rendern in einen Arbeitsbaum aus Waffen-Branch + TA-Branch als `game/src/Render/GriffSpielbild.cs`
kopieren, `ego_nahkampf.glb` nach `game/assets/animation/ego/`, in `game/data/griffe.json` unter "clips" die Einträge
`stiel` und `faust` aus `ego_nahkampf_griffe.json` (mit "datei") eintragen, dann `spielbild.sh <waffe> <ruhe|phase> <name> --kamera …`.
Das Log enthält `HANDGELENK r/l <Grad>` (Winkel Unterarm–Hand gegen die Ruhelage).
