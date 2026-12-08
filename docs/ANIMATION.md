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
- **Endphase-Abnahme (Lord, 8.12.):** Die jetzigen Griffe und Clips an Waffen und Werkzeugen (Makarov, Nahkampf) gelten nur für das Grundgerüst. Vor der finalen Fassung müssen Animationen und Griffhaltungen an allen Waffen und Werkzeugen „viel viel viel besser und genauer“ werden. Dann wird mit strengerem Maßstab neu abgenommen: Handstellung (Handgelenk-Unterarm-Linie, Griffwinkel), Fingerlage (jedes Glied anliegend, keine Lücke/Durchdringung, Daumen), Griffpunkte (Marker Hand_R/Hand_L je Waffe exakt) und Clip-Qualität (Bahn, Timing, Ereignisse, keine Sprünge zwischen Bildern). Erst nach Lords Startsignal, das Grundgerüst hat Vorrang.
- **Zielbild Schusswaffen-Griff (Lord, 8.12.):** die Makarov-Tafeln aus A1 Runde 2 (Clips 1:1 aus der ccransh-Quelle, Stützhand aus der Quelle) plus Lords KI-Referenzbilder (`lordsurvival/referenz/optik_ziel/`, zielbild_01–21). Ablage: Projektdateien `lordsurvival/bilder/animation-A1/zielbild_lord_8-12/`. Die gerechnete Stützhand aus Runde 4 ist kein Zielbild.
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
Ab A1 Runde 3 (Figur v2, Maßstab nach docs/MASSSTAB.md) gilt diese Reihenfolge:
```
SKAL=0.825 GIER=8 python tools/animation/ego_retarget.py -- <quelle.glb> <spieler.glb> m.blend ego_makarov 0.137,0.085,-0.06
LAGE=0.015,0.046,0.01,0,-30 python tools/animation/stuetzgriff.py -- m.blend m_s.blend    # Daumen-vorn-Griff, Stützhand umgreift
python tools/animation/handgelenk_l.py -- m_s.blend m_h.blend          # linkes Handgelenk: Seitneigung ≤25° (Nachladen ≤30°), Beugung ≤60°
python tools/animation/nachkorrektur.py -- m_h.blend m_k.blend
python tools/animation/griff_test.py -- m_k.blend griff_test.json       # Durchdringung < 0,5 mm, Zeigefinger-Haut ≤ 1,5 mm am Abzug
python tools/animation/handgelenk_teilung.py -- m_k.blend hg.json       # Streckung/Beugung und Seitneigung je Bild
```
- **SKAL 0,825:** Die ccransh-Makarov ist 1,21-fach zu groß (Schlitten 189,5 statt 156 mm); die Quelle wird samt Händen auf Echtmaß gebracht.
- **Waffen-FOV 55° senkrecht:** Die Spielkamera hat 80° senkrecht (Godot KeepHeight), darin wäre die Waffe winzig. Ego-Arme und Waffe werden mit eigenem Viewmodel-FOV gezeigt (WeaponRig vm_fov = 55). Auge–Griff ≈ 0,41 m.
- **Kein Schattenwurf** für Ego-Arme und Waffe (`ohne_schatten.gd`), sonst Schattenakne („Strickmuster“) auf der Handfläche.
- **Spielerfigur v2:** `figur_masse.py` (1,80 m, Sohle auf 0, Oberarm 0,32, Unterarm 0,267, Auge 1,676).

Feinarbeit am echten Hautnetz und Prüfung (ältere Reihenfolge):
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

## A3 Spielerkörper (Stand 7.12., Plan)

Lord 7.12. 06:58: Waffen vorerst ohne Priorität (A1 geparkt, Board ANI-A1). Jetzt kommen Zombies, Spieler und Nahkampf dran.

Ausgangslage: Figur v2.1 (`lordsurvival/assets/spieler/v2_1/spieler.glb`, 1,80 m) mit 31 Quaternius-Clips (CC0, 30 fps). Im Spiel gibt es noch keinen sichtbaren Spielerkörper.

Messung (Werkzeug `tools/animation/fusstempo.py`): Standfuß im Bodenkontakt, 8 Unterbilder je Bild, Ausgleichsgerade über das Kontaktfenster (Schwelle 1–3 cm über Tiefstpunkt). FALLE: Blender importiert glTF mit 24 Bildern/s (Szenen-Standard). Das Werkzeug rechnet mit der Szenen-Bildrate, eine feste 30 macht alle Tempi 25 % zu hoch (so geschehen in der ersten Fassung dieser Tabelle, 7.12.).

| Clip (v2.1) | entspricht UAL | Tempo der Vorlage | Bodenkontakt | Spieltempo | Abspielfaktor |
|---|---|---|---|---|---|
| gehen | Walk_Loop | 1,1–1,2 m/s | 25 % | – | – |
| laufen | Jog_Fwd_Loop | ≈6,0 m/s (Kontaktmoment) | 9–15 % | gehen 4,4 m/s | ≈0,75–1,0, per Tafel festlegen |
| sprinten | Sprint_Loop | ≈8,5–9 m/s | 4–14 % | Sprint 7,2 m/s | ≈0,8 |
| ducken_gehen | Crouch_Fwd_Loop | 0,7–0,9 m/s | 35–50 % | Ducken (Game Design) | 1,3 m/s → 1,6 rutscht; ≤1,0 m/s → ≤1,3 ✓ |

Folgerung:
- Die Quaternius-Bibliothek (UAL 1+2 Standard, CC0, `animation_quellen/quaternius_ual/`) bringt keine neuen Fortbewegungsclips: `laufen` ist schon Jog_Fwd_Loop, `sprinten` Sprint_Loop. Seitwärts/rückwärts fehlen in der Gratisfassung.
- Jog und Sprint haben kaum Bodenkontakt. Ihr Tempo hängt davon ab, ob man den Kontaktmoment (≈6 m/s) oder die natürliche Schrittfrequenz anpeilt. Festlegung über die Tafel und im Spiel (Ich-Sicht nach unten).
- Ducktempo: Game Design hatte 1,3 m/s auf Basis der falschen ersten Zahl gesetzt, Korrektur ist gemeldet.
- Seitwärts/rückwärts: aus den Vorwärtsclips ableiten (Rumpf entgegendrehen, Beine 90°/180° gedreht, Rückwärts = Clip rückwärts abgespielt mit Fuß-IK) oder Gratisquelle (Mixamo braucht ein Adobe-Konto, nur mit Lords Okay).

Reihenfolge:
1. Fortbewegung abnehmen: Tafel je Clip (8 Phasen, vorn/seitlich) und Fußrutschen ≤5 % beim Spieltempo; fehlende Richtungen (seitwärts, rückwärts) aus Gratisquellen.
2. Ich-Körper: Kopf aus, Schatten an. Oberkörper ab `spine_02` folgt der Ego-Pose, Beine dem Bewegungsclip. Blick nach unten zeigt Beine und Füße ohne Loch im Hals oder Kragen (Durchsicht-Prüfung).
3. Sitzen (Stuhl/Sessel/Sofa/Bank/Hocker) nach `World/Seating.cs`.
4. Übergabe an den Spiel-Thread: Clipnamen, Tempo-Tabelle, Überblendzeiten.
