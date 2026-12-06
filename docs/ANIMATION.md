# Animationsstandard LordSurvival

Plan und Begründung: https://claude.ai/artifact/HfZTsuknwbeoJ82hqyXr6M (von Lord am 6.12.2026 freigegeben). Zuständig: Animations-Regie.

## Regeln in Kürze
- **Skelett LS-Mensch:** Manny/UE4-Knochennamen wie `spieler.glb` (pelvis, spine_01–03, neck_01, head, clavicle, upperarm, lowerarm, hand, 15 Fingerknochen je Hand, thigh, calf, foot, ball). 1 Einheit = 1 m.
- **Umwandlung** fremder Clips in Blender (`tools/animation/`): Zuordnung je Quelle, Hände über den anatomischen Handrahmen (Handgelenk + Knöchel), Arme per Zwei-Knochen-IK mit Ellbogenrichtung aus der Quelle, Finger über die Richtung jedes Glieds im Handrahmen. Keine gerechneten Fingerwinkel.
- **Bildrate:** Körper 30 fps, Ego-Arme und Waffen 60 fps, Zombie-VAT nah 30 / fern 15 fps.
- **Namen:** `<figur>_<handlung>[_<variante>]`, z. B. `ego_makarov_nachladen_leer`.
- **Ablage:** `game/assets/animation/<figur>/<datei>.glb` + `<datei>_clips.json` (fps, Schleife, Ereignisse in Sekunden, Quelle, Lizenz). Quellen unverändert unter Projektdateien `assets/animation_quellen/<urheber>_<paket>/`.
- **Ereignisse** (Magazin raus/rein, Verschluss, Schuss, Fußschritt) steuern Klang und Effekte, keine festen Zeiten im Code.
- **Schusswaffen:** Zeigefinger immer am Abzug (nur zum Sichern gestreckt am Rahmen), kein Finger in der Waffe, Handgelenk nicht geknickt (Lord, 6.12.).
- **Abnahme:** Bilder nur aus der Spiel-Vorschau des TA (`game/assets/materials/spiel_vorschau.tscn`, docs/VORSCHAU.md), dazu `QS_CHECK.md` nach Projektdateien `lordsurvival/qs/QS_PRUEFLISTEN.md` (A, B, D). Bildtafel je Clip (Ich-Sicht, beide Hände außen, von unten, von oben, Seite mit Kopf), Prüfliste: Finger umschließen ohne Schweben/Durchdringen, natürliche Gelenkwinkel, Daumen, Handgelenk-Unterarm-Linie, Proportionen zur Ego-Kamera, keine T/A-Pose, Füße ohne Rutschen. Danach QS.
- **Budget:** Skelett-Animation gesamt ≤ 0,4 ms CPU; echte Skelette nur Spieler, Händler, 32 nächste Zombies.

## Clips und Stand
| Datei | Clips | Quelle / Lizenz | Stand |
|---|---|---|---|
| `game/assets/animation/ego/ego_makarov.glb` | grundpose, halten, schuss, nachladen_schnell, nachladen_leer, gehen (60 fps) | ccransh „makarov-pm-fps-animations“ (Sketchfab), CC BY 4.0 | in Prüfung (QS); Messwerte in `tests` siehe unten |

## Werkzeug
Blender als Python-Modul (`pip install bpy`, Python 3.13):
```
python tools/animation/ego_retarget.py -- <quelle.glb> <spieler.glb> arbeit.blend ego_makarov
python tools/animation/vorschau.py -- arbeit.blend bilder/ "ego_makarov_halten:10;ego_makarov_schuss:3"
python tools/animation/export_ego.py -- arbeit.blend ego_makarov.glb <quelle>/info.json skelett
```
Danach Feinarbeit am echten Hautnetz und Prüfung:
```
python tools/animation/nachkorrektur.py -- arbeit.blend arbeit_k.blend     # Finger aus der Waffe, Stützhand umgreift, Ellbogen-Schwenk
python tools/animation/griff_test.py -- arbeit_k.blend griff_test.json     # je Bild: Zeigefinger–Abzug < 5 mm, Haut höchstens 2 mm in der Waffe, Handgelenk
python tools/animation/vorschau_glb.py -- arbeit_k.blend vg/ "<clip:bild,bild;...>"   # Posen-glb je Phase (+ *_kopf.glb für Außenansichten)
sh tools/animation/godot_vorschau.sh vg/ game/ vg/bilder                   # Spielbilder mit der Vorschau-Szene des TA (Vulkan, lavapipe)
python3 tools/animation/tafel_godot.py vg/bilder griff_test.json phasen.txt tafeln/
```
Innen-Test: 7 Strahlen, Mehrheit 4 (offene Teilnetze der Waffe zählen sonst falsch). `ego_retarget.py` ist zurzeit auf das ccransh-Rig (Hand_R, Bone_R.004–.022, Head_Cam) eingestellt; weitere Quellen bekommen eine eigene Zuordnungstabelle.

## Bekannte Grenzen (ego_makarov)
- Beim Nachladen greift die Vorlage hinter die Kamera (Arme ohne Körper). Die linke Hand wird hier zur Gürteltasche vorn links umgeleitet; die Handhaltung in dieser Phase stammt noch aus der Vorlage.
- Waffenteile (Verschluss, Magazin, Hahn, Abzug) liegen nicht im glb, sondern laufen in der Quelle mit gleicher Zeitbasis; der Einbau setzt das Magazin an den Marker `Hand_L_Magazin`.
- Kamerawackeln der Vorlage ist nicht übernommen, das macht WeaponRig.
- Rechtes Handgelenk bleibt gerade (höchstens 12°), indem die ganze Waffe samt Händen je Bild leicht verschoben wird: `waffen_versatz_godot_je_bild` in `ego_makarov_clips.json` (Kameraraum Godot, Meter).
- Linkes Handgelenk beim Nachladen bis 56° (Handballen drückt das Magazin ein, Hand am Verschluss); Ellbogen-Schwenk bringt dort nichts, Bewertung durch QS.
