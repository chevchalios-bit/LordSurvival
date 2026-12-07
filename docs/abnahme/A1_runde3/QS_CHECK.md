# QS_CHECK – A1 Makarov-Ego-Hände, Runde 3 (Animations-Regie, 7.12.2026)

Abgabe: `game/assets/animation/ego/ego_makarov.glb` + `ego_makarov_clips.json`, Branch claude/project-thread-lb6ok1, Commit 7abdbb6 (PR #10).
Figur: **Spielerfigur v2.1** (Fingergelenke anatomisch, Maßstab-Wächter frei, Ober-QS: einzige Figur).
Zur Abnahme: **halten, schuss, gehen** (und grundpose). **nachladen_schnell / nachladen_leer: gesperrt, Runde 4** (siehe D).
Bilder: `tafel_<clip>.jpg`, Einzelbilder 1600×900 in `einzelbilder/`, Referenzfoto `referenz_griff_pistole.jpg` + `vergleich_referenz.jpg`. Messung je Bild: `griff_test.json`, `handgelenk.json`.

## Was gegenüber Runde 2 geändert ist
- Waffe auf Echtmaß: ccransh-Makarov war 1,21-fach zu groß, Vorlage samt Händen × 0,825.
- Ich-Sicht mit Waffen-FOV 55° senkrecht (Spielkamera 80° senkrecht ist für Viewmodels zu weit; WeaponRig vm_fov = 55, mit Waffen-Thread vereinbart).
- „Strickmuster“ auf der Handfläche war Schattenakne: Ego-Arme und Waffe werfen keinen Schatten (wie im Spiel).
- Schusshand saß zu tief am Griff, der Daumen lief quer durch die Griffschale. Neu: Schusshand höher (Hautfalte zwischen Daumen und Zeigefinger am Griffrücken unter dem Hahn), Daumen vorn links am Rahmen unter dem Schlitten, Zeigefinger am Abzug.
- Daumen-vorn-Griff: Stützhand liegt mit dem Handballen an der freien linken Griffschale, Finger umgreifen die Schusshand, linker Daumen vorn unter dem rechten.
- Linkes Handgelenk gedreht (um die Handflächenmitte, Arm per IK).
- Hautriss am Unterarm (v2.1-Nahtgewichte) gefunden und behoben; inzwischen auch in der Figur selbst behoben.

## A. Vorschau
- [x] Spiel-Vorschau des TA (spiel_vorschau.tscn, Stand 121453c), Vulkan/lavapipe, 1600×900.
- [x] Ich-Sicht aller Phasen (Waffen-FOV 55°, ohne Kopf, ohne Schattenwurf wie im Spiel).
- [x] Außenansichten mit Kopf: rechte Hand, linke Hand, unten, oben, Profil je Clip (eine Phase je Clip).
- [x] Pflichtansichten Gegenlicht und Seite: Halten Bild 59 und Schuss Bild 9 (`*_gl`-Ordner).
- [x] Referenzfoto als Bild neben der Tafel (gemeinfrei, USMC/Cpl. Kenny Gomez, Wikimedia Commons, Quelle in referenz_QUELLE.txt).
- [x] Keine Beschriftung im Bild, keine Fremdlogos, keine Mannequin-/Manny-Netze (Arme = Spielerfigur, Quell-Arme ausgeblendet).
- [–] Waffe der Vorschau ist die ccransh-Waffe (nur Ausrichtung, untexturiert, Magazin steht 2–3 cm vor). Im Spiel: makarov_pm des Zulieferers mit bündigem Magazin.

## B. Modelle und Assets
- [x] Herkunft ccransh „makarov-pm-fps-animations“, CC BY 4.0 (LIZENZEN.md, info.json).
- [x] Abgabe = Animation (glb nur Skelett). Arme aus Spielerfigur v2.1.

## D. Animationen (Messwerte aus griff_test.py / handgelenk_teilung.py, Hautnetz je Bild, 7-Strahlen-Innentest)
| Clip | Bilder | Durchdringung max | Bilder > 0,5 mm | Zeigefinger–Abzug (Haut) max | Handgelenk links Seitneigung max | rechts max |
|---|---|---|---|---|---|---|
| halten | 119 | 0 | 0 | 0,5 mm | 9,4° | 15,9° |
| schuss | 19 | 0 | 0 | 0,8 mm | 11,0° | 25,6° (Rückstoß, Bild 4) |
| gehen | 59 | 0 | 0 | 0,5 mm | 10,7° | 16,5° |
| nachladen_schnell | 134 | 0,6 mm | 7 (Stützhand am Magazin) | 1,0 mm | **32,4°** | 27,5° |
| nachladen_leer | 179 | 0,6 mm | 6 | 1,0 mm | **32,5°** | 29,2° |

- [x] halten/schuss/gehen: nichts durchdringt (Grenze 0,5 mm), Finger dicht, Zeigefinger am Abzug.
- [x] Daumen vorn: rechter Daumen links am Rahmen unter dem Schlitten, linker Daumen darunter.
- [x] Beugung/Streckung links ≤ 28° (halten/schuss/gehen).
- [–] Schuss Bild 4: rechte Seitneigung 25,6° für ein Bild im Rückstoß (Grenze Halten 25°). Bitte bewerten.
- [ ] **Nachladen gesperrt (Runde 4):** linkes Handgelenk 32° (Grenze 30°) beim Magazineinsetzen, 6–7 Bilder mit 0,5–0,6 mm (linker Handballen am Magazin). Lösung Runde 4: Waffe je Bild leicht drehen (`waffen_drehung_godot_je_bild`, Format mit Waffen-Thread vereinbart) statt das Handgelenk zu knicken.
- [x] Keine T-/A-Pose, Haut aus Spielerfigur v2.1.
- [–] Linker Zeigefinger (Stützhand) liegt gestreckt vorn unter dem Abzugsbügel (tafel_halten, Spalte „linke Hand“), die übrigen Finger umgreifen die Schusshand. Das ist eine gängige Haltung, wirkt aber ungewohnt. Bitte bewerten; auf Wunsch rolle ich ihn in Runde 4 ein.
- [–] Hauttextur: Die Zickzack-Tonkante am Handgelenk (Bild-QS P1 an v2.1, 00:36) ist in diesen Bildern noch sichtbar. Die Figur bekommt gerade die Überblendung; danach rendere ich A1 ohne Änderung an der Animation neu.

## G. Code und Version
- [x] Werkzeuge im Repo `tools/animation/` (hand_r_frei.py, stuetzgriff.py, handgelenk_l.py, handgelenk_teilung.py, naht_gewichte.py, …), Reihenfolge in docs/ANIMATION.md.
- [x] Begleitdatei nennt Figur, Vorlagenskalierung 0,825, Waffen-FOV 55° und den Stand je Clip.

## M. Maßstab (docs/MASSSTAB.md) – gemessen
| Maß | Soll | Ist |
|---|---|---|
| Spielerfigur v2.1 Höhe | 1,75–1,82 m | 1,80 m (Maßstab-Wächter) |
| Oberarm / Unterarm | 0,29–0,33 / 0,24–0,27 m | 0,320 / 0,267 m |
| Hand (Netz) | 0,18–0,20 m | 0,203 m (freigegeben) |
| Auge–Griff Pistole | 0,40–0,55 m | 0,51 m |
| Waffen-FOV | eigenes FOV erlaubt | 55° senkrecht |
| Vorschauwaffe Schlittenlänge | makarov_pm 156 mm | 189,5 × 0,825 = 156 mm (Vorlagenfaktor) |
- Maßstabsfigur: Die Pflichtansichten Gegenlicht und Seite zeigen die ganze 1,80-m-Spielerfigur mit der Waffe. Waffe und Arme sind nicht verkleinert.
