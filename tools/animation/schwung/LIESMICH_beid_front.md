# Beidhänder-Schwung frontal (Animations-Regie 8.12.)

Bau des Clips ego_schwung_beidhaendig (gerechnet, gekennzeichnet):
```
POLMODUS=hand DREHPUNKT=0.17,-0.22,0.08 TH_AUS=115 TH_DURCH=-20 TH_START=-5 B_DURCH=44 \
python beid_front.py -- ego_nahkampf_schwung.glb ego_nahkampf_schwung.json aus.blend aus.json
python export_schwung_glb.py -- aus.blend ego_nahkampf_schwung.glb    # alle drei Clips, 60 fps
python cmp_clip.py -- alt.glb neu.glb                                 # quer/schräg müssen 0,0° bleiben
```
Weitere Einstellungen: GR (Griff rechts beim Treffer, Godot-Kameraraum), KOPF (Abstand Kopf–Griff), PRON/PRONL, GL, KNICK, B_AUS/B_RUECK, TWIST_ANTEIL.
FALLE: Blender importiert glTF mit 24 fps → vor dem Import scene.render.fps = 60 setzen.
Vorschau im Spiel: axt_fest.sh (WaffenVorschau --phase-fest, neutraler Viewmodel-Versatz).
