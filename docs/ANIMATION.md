# Animationsstandard LordSurvival

Plan und Begründung: https://claude.ai/artifact/HfZTsuknwbeoJ82hqyXr6M (von Lord am 6.12.2026 freigegeben). Zuständig: Animations-Regie.

## Regeln in Kürze
- **Skelett LS-Mensch:** Manny/UE4-Knochennamen wie `spieler.glb` (pelvis, spine_01–03, neck_01, head, clavicle, upperarm, lowerarm, hand, 15 Fingerknochen je Hand, thigh, calf, foot, ball). 1 Einheit = 1 m.
- **Umwandlung** fremder Clips in Blender (`tools/animation/`): Zuordnung je Quelle, Hände über den anatomischen Handrahmen (Handgelenk + Knöchel), Arme per Zwei-Knochen-IK mit Ellbogenrichtung aus der Quelle, Finger über die Richtung jedes Glieds im Handrahmen. Keine gerechneten Fingerwinkel.
- **Bildrate:** Körper 30 fps, Ego-Arme und Waffen 60 fps, Zombie-VAT nah 30 / fern 15 fps.
- **Namen:** `<figur>_<handlung>[_<variante>]`, z. B. `ego_makarov_nachladen_leer`.
- **Ablage:** `game/assets/animation/<figur>/<datei>.glb` + `<datei>_clips.json` (fps, Schleife, Ereignisse in Sekunden, Quelle, Lizenz). Quellen unverändert unter Projektdateien `assets/animation_quellen/<urheber>_<paket>/`.
- **Ereignisse** (Magazin raus/rein, Verschluss, Schuss, Fußschritt) steuern Klang und Effekte, keine festen Zeiten im Code.
- **Abnahme:** Bildtafel je Clip (Ego-Kamera, beide Hände außen, von unten, Seite), Prüfliste: Finger umschließen ohne Schweben/Durchdringen, natürliche Gelenkwinkel, Daumen, Handgelenk-Unterarm-Linie, Proportionen zur Ego-Kamera, keine T/A-Pose, Füße ohne Rutschen. Danach QS.
- **Budget:** Skelett-Animation gesamt ≤ 0,4 ms CPU; echte Skelette nur Spieler, Händler, 32 nächste Zombies.

## Clips und Stand
| Datei | Clips | Quelle / Lizenz | Stand |
|---|---|---|---|
| `game/assets/animation/ego/ego_makarov.glb` | grundpose, halten, schuss, nachladen_schnell, nachladen_leer, gehen (60 fps) | ccransh „makarov-pm-fps-animations“ (Sketchfab), CC BY 4.0 | in Prüfung (Lord, QS) |

## Werkzeug
Blender als Python-Modul (`pip install bpy`, Python 3.13):
```
python tools/animation/ego_retarget.py -- <quelle.glb> <spieler.glb> arbeit.blend ego_makarov
python tools/animation/vorschau.py -- arbeit.blend bilder/ "ego_makarov_halten:10;ego_makarov_schuss:3"
python tools/animation/export_ego.py -- arbeit.blend ego_makarov.glb <quelle>/info.json skelett
```
`ego_retarget.py` ist zurzeit auf das ccransh-Rig (Hand_R, Bone_R.004–.022, Head_Cam) eingestellt; weitere Quellen bekommen eine eigene Zuordnungstabelle.

## Bekannte Grenzen (ego_makarov)
- Beim Nachladen greift die Vorlage hinter die Kamera (Arme ohne Körper). Die linke Hand wird hier zur Gürteltasche vorn links umgeleitet; die Handhaltung in dieser Phase stammt noch aus der Vorlage.
- Waffenteile (Verschluss, Magazin, Hahn, Abzug) liegen nicht im glb, sondern laufen in der Quelle mit gleicher Zeitbasis; der Einbau setzt das Magazin an den Marker `Hand_L_Magazin`.
- Kamerawackeln der Vorlage ist nicht übernommen, das macht WeaponRig.
