# 7dtd_1zu1 – Ego-Nahkampf 7 Days to Die 1:1 (Zwischenstand mit 7DtD-Armnetz)

**Herkunft ROT: Vanilla 7 Days to Die (The Fun Pimps), nur privat, vor Weitergabe ersetzen.**
Stand 10.12.2026, gebaut mit tools/animation/arm7/bau7_paket.py (Branch claude/project-thread-lb6ok1) aus 7dtd_ego (common.bundle-Auszug 8.12.).

## Datei
`ego_7d_1zu1_fparm.glb` (7,6 MB): Netz FP_ARM_M (rot, Hautfarbe ohne Textur), 34 Clips, 60 Bilder/s (aus 30 Bilder/s Hermite-Kurven abgetastet).

## Was 1:1 ist
- Jeder Knochen bekommt die Weltlage aus dem baseRigFP-Clip (Drehung UND Position), auch alle Fingerglieder. Keine IK, keine eigene Faust, keine Ansicht R1, keine Handgelenk-Grenzen, keine Beidhand-Korrektur.
- Knochennamen = FP_ARM_M (maleArmsHD). Finger-Zuordnung: Index/Middle/Ring/Pinky 1←0, 2←1, 4←2, 5←3, 6←4 (3 = Hilfsknochen folgt 2), Daumen 1–4 gleich, Arm/ForeArmRoll1–4/Hand gleich.
- Wurzel `Arme7` = 7DtD-Kamerapunkt (CameraNode). Alles liegt im Kameraraum (Godot: −Z vorn, +Y oben). Im Spiel: `Arme7` als Kind der Kamera mit Einheitstransform, sonst nichts.
- Sichtfeld: 7DtD-Standard 65° (Unity fieldOfView = senkrecht, in Godot keep_height Fov 65). Nicht aus FPPlayerController gelesen, das Bündel liegt nicht mehr in der Cloud.

## Anhängepunkte (Knoten)
- `RightWeapon7` / `LeftWeapon7` (Kind von RightHand/LeftHand): der echte 7DtD-Waffenknochen aus baseRigFP, animiert. In 7DtD hängt das Item-Prefab hier dran, mit seinem eigenen Versatz aus items.bundle. Dieser Versatz liegt nur auf Lords PC (items.bundle, 542 MB) und ist noch NICHT gelesen. Ohne ihn sitzt eine Waffe an RightWeapon7 schief (Probe 9.12.: RightWeapon-Z ist nicht die Stielachse).
- `Waffe7R` / `Waffe7L`: Stielrahmen aus der 7DtD-Faust (Zylinder durch die Fingergelenke, Y = Stiel Richtung Daumen, Ursprung Faustmitte). Damit sind die Prüfbilder gemacht. Versatz entlang Y: Axt −0,14, Hammer −0,12, sonst 0.
- `Gunjoint`/`Propjoint` aus FP_ARM_M sind Altknochen (Ruhelage, nicht animiert, Maßstab passt nicht) – nicht verwenden.

## Clips (Name, Dauer s)
- FP_Axe_Fire 1.0
- FP_Axe_FireHeavy 2.333
- FP_Axe_Hold 2.0
- FP_Axe_Holster 0.2
- FP_Axe_Unholster 0.667
- FP_Bat_Fire 0.967
- FP_Bat_FireHeavy 1.467
- FP_Bat_Hold 2.0
- FP_Bat_Holster 0.2
- FP_Bat_Unholster 0.4
- FP_Club_Fire 0.967
- FP_Club_FireHeavy 1.467
- FP_Club_Hold 2.3
- FP_Club_Holster 0.2
- FP_Club_Unholster 0.333
- FP_Machete_Butcher 1.5
- FP_Machete_Fire 1.0
- FP_Machete_Hold 2.0
- FP_Machete_Holster 0.067
- FP_Machete_Unholster 0.3
- FP_PipeBaton_Fire 1.567
- FP_PipeBaton_FireHeavy 1.6
- FP_PipeBaton_Hold 2.0
- FP_PipeBaton_Holster 0.267
- FP_PipeBaton_Unholster 0.4
- FP_SledgeHammer_Fire 1.333
- FP_SledgeHammer_FireHeavy 1.667
- FP_SledgeHammer_Hold 1.0
- FP_SledgeHammer_Holster 0.2
- FP_SledgeHammer_Unholster 0.467
- FP_Unarmed_Fire 0.833
- FP_Unarmed_Hold 0.333
- FP_Wrench_Fire 0.967
- FP_Wrench_Hold 2.0

Hold = Ruhe (Schleife), Fire = Schlag, FireHeavy = schwer, Unholster = ziehen, Holster = wegstecken. Machete ohne FireHeavy (nur Butcher).
Axt und Hammer sind im 7DtD-Original EINHÄNDIG geführt (linke Hand nicht am Stiel), so wie die Clips es zeigen.

## Offen
- Eigene Armhaut (v2.1) auf dieses Skelett gebunden, Hand an 7DtD-Handform/Fingerlängen angepasst (nächster Schritt, Regie).
- Item-Versatz aus items.bundle (PC, über Leistungsprüfer).

## Nachtrag 10.12. ~15:20: eigene Armhaut
`ego_7d_1zu1_v21.glb` (gleiche 34 Clips, gleiche Knoten): v2.1-Armnetz (spieler_arme.glb mit hand_glatt, Albedo/Normal/ORM) auf das 7DtD-Skelett gesetzt.
- Netz knochenweise in die 7DtD-Bindlage verformt: Knochenlängen (Ober-/Unterarm, Mittelhand, jedes Fingerglied, Daumen) = 7DtD, Handbreite = 7DtD.
- Gewichte vom 7DtD-Netz übernommen, getrennt je Körperteil (Finger bluten nicht in Nachbarfinger), inkl. ForeArmRoll1–4/Wrist-/Elbow-Deformer.
- Werkzeug tools/animation/arm7/haut7.py (+ HAUT= für bau7_paket.py). Tangenten erzeugt Godot beim Import.
Prüfbilder: bilder/animation-nahkampf/7dtd_1zu1_paket/tafel_v21_ich.jpg, tafel_v21_seite.jpg.

## Nachtrag 10.12. ~15:35: Item-Versatz aus items.bundle (Lord-Freigabe 15:11)
Quelle: items.bundle (SHA256 0A68F527…8D7A), Prefabs clubWoodPrefab, bat_Prefab, machetePrefab, fireaxe_ironPrefab, ironSledgehammerPrefab, pipeBatonPrefab, wrenchPrefab.
- Ergebnis: Alle Prefab-Wurzeln und LOD-Knoten haben Position 0, Drehung 0, Maßstab 1. Der Versatz zu RightWeapon ist also die IDENTITÄT. Der Griffpunkt ist der Ursprung des Waffenmodells.
- Einbau: Waffenmodell als Kind von RightWeapon7 mit Einheitstransform. Die Spiegelung Unity→glTF steckt schon im Knoten RightWeapon7.
- Bezugsmodelle (ROT, nur zum Ausrichten, nicht ins Spiel): waffen7/w7_<Waffe>.glb, Ecken bereits im RightWeapon7-Rahmen.
- Rahmen je Waffe (glTF, Meter; Y = Stielachse, Ursprung = Griff):
  - Club: Y -0.049..0.560 m, X -0.066..0.061, Z -0.064..0.064, breitester Teil (Kopf/Klinge) bei Y 0.33
  - Bat: Y -0.121..0.686 m, X -0.029..0.029, Z -0.029..0.029, breitester Teil (Kopf/Klinge) bei Y 0.50
  - Machete: Y -0.073..0.418 m, X -0.009..0.009, Z -0.034..0.077, breitester Teil (Kopf/Klinge) bei Y -0.01
  - Axe: Y -0.649..0.379 m, X -0.028..0.024, Z -0.168..0.156, breitester Teil (Kopf/Klinge) bei Y 0.30
  - SledgeHammer: Y -0.613..0.443 m, X -0.051..0.051, Z -0.147..0.147, breitester Teil (Kopf/Klinge) bei Y 0.36
  - PipeBaton: Y -0.128..0.094 m, X -0.033..0.037, Z -0.149..0.461, breitester Teil (Kopf/Klinge) bei Y -0.10
  - Wrench: Y -0.100..0.545 m, X -0.030..0.032, Z -0.058..0.100, breitester Teil (Kopf/Klinge) bei Y 0.50
- Achtung PipeBaton: Die Längsachse liegt auf +Z, nicht auf Y (Tonfa-Griff quer).
- Damit eigene Modelle passen: Ursprung auf den Griffpunkt des Bezugsmodells legen und die Achsen gleich ausrichten. Danach ist kein Faust-Stielrahmen (Waffe7R) mehr nötig.
Prüfbilder: bilder/animation-nahkampf/7dtd_1zu1_paket/tafel_w7_ich.jpg, tafel_w7_seite.jpg.

## Nachtrag 12.12.2026: Spitzhacke (S19, ROT)
- 5 Clips FP_Pickaxe_Hold 3.333 / _Fire 1.367 / _HeavyFire 1.667 / _Unholster 0.333 / _Holster 0.233 (s), beidhändig (linke Faust am Stiel, Waffe7L 6 mm neben der RightWeapon7-Achse, 0,445 m darunter; ego7.versatz −0,15), AssetRipper 2.0.0 aus der Archivkopie `_projektablage/archiv_2026-12-08/7dtd_kopie/.../common.bundle` (nicht aus dem Spielordner), Auszug `_quellen/7dtd_ego/clips/`.
- Gebaut mit `bau7_paket.py` (Windows-Pfade, LS_7DTD_EGO); nur die Animationen per `clips_einfuegen.py` in dieses Paket übernommen (Knoten nach Namen), Armhaut und die 34 bisherigen Clips unverändert. Gegenprobe FP_Axe_Hold neu gebaut = Paket (184 Spuren, Abweichung 0,0).
- FP_PickaxeIron_* (ebenfalls exportiert) NICHT eingebaut: dort liegt die linke Hand 0,42 m neben dem Stiel (LinkeHandStielTest: Ruhe 421 mm, Schlag-Median 551 mm).
