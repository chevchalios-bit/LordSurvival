# Einhänder-Schwungclips (gerechnet), einhand.py

Erzeugt ego_schwung_quer (Rohr/Keule) und ego_schwung_schraeg (Machete) neu, Animations-Regie 8.12. Handrücken und Knöchel zeigen im ganzen Clip zur Kamera, in Ruhe steht der Stiel aufrecht. vm_versatz und vm_kurve sind eingerechnet und im Spiel auf 0 zu setzen, ebenso clip_unterarm und clip_kipp.

```
EASE=s,a,l,d,s KEGEL=25 CLIP=ego_schwung_quer LAGEN="0:0.20,-0.17,-0.40:-0.15,0.95,-0.25:auto;8:0.42,-0.02,-0.10:~0.55,0.6,0.58:auto;11:0.36,-0.12,-0.28:~-0.1,0.95,0.1:auto;14:0.07,-0.18,-0.42:-0.75,0.3,-0.6:auto;20:-0.10,-0.21,-0.40:-0.9,0.05,-0.1:auto;42:0.20,-0.17,-0.40:-0.15,0.95,-0.25:auto" \
  python einhand.py -- ego_nahkampf_schwung.glb ego_nahkampf_schwung.json q.blend q.json
(export_schwung_glb.py -- q.blend q.glb, dann mit q.glb/q.json:)
EASE=s,a,l,d,s KEGEL=25 CLIP=ego_schwung_schraeg LAGEN="0:0.20,-0.17,-0.40:-0.15,0.95,-0.25:auto;8:0.44,0.08,0.0:~0.3,0.9,0.3:auto;11:0.38,0.0,-0.22:~0.1,0.95,-0.2:auto:-0.5,-0.6,-0.6;14:0.06,-0.16,-0.42:~-0.45,0.45,-0.77:auto:-0.6,-0.6,-0.5;20:-0.08,-0.20,-0.40:~-0.8,-0.3,-0.4:auto:-0.5,-0.5,-0.7;40:0.20,-0.17,-0.40:-0.15,0.95,-0.25:auto" \
  python einhand.py -- q.glb q.json aus.blend aus.json
python export_schwung_glb.py -- aus.blend ego_nahkampf_schwung.glb
```

Aufbau einer LAGE: bild:griff(Godot):achse:normale
- Achse mit `~`: Die Achse wird im Kegel KEGEL° gesucht.
- normale `auto`: Die Handrolle wird so gesucht, dass der Ellbogen aus der Handrichtung erreichbar ist und die Handfläche von der Kamera weg zeigt (HKMAX −0,3).
- `auto:x,y,z`: wie `auto`, mit bevorzugter Richtung der Handflächennormale (Schneide vorn).

Weitere Einstellungen:
- EASE gilt je Abschnitt: s weich, a beschleunigt, l linear, d bremst.
- Griffrahmen = griffe.json stiel (MI/AX).
