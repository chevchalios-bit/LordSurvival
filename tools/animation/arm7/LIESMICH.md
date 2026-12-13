# arm7 – 7DtD-Ego-Arme 1:1 (ROT, nur privat)

Probe für Lord (9.12.): Vanilla-7DtD-Armnetz FP_ARM_M mit den 7DtD-Ego-Clips, Kamera am 7DtD-CameraNode.

- `bau7.py <aus.glb> <Clip>...` – liest maleArmsHD-Skelett (`arm7_skel.json`: Knochen, Eltern, Bindeposen), baseRigFP-Prefab und Clips aus `/mnt/user-data/uploads/7dtd_ego/` (Unity-YAML, über `anim/7dtd/unity.py`), überträgt Weltdrehung+Position je Knochen (IndexN+1 ← IndexN), rechnet in den Godot-Kameraraum (Welt_gltf = R180y·S·inv(Cam)·W·S, IBM = S·Bindpose·S) und schreibt ein glb mit Skin und Animationen. Knoten `Waffe7R/L` = Stielrahmen aus der 7DtD-Faust (y Stiel zum Kopf, -z Fingerrichtung, Ursprung Faustmitte).
- `probe7.gd/.tscn` – Godot-Prüfszene (nach `res://_probe7/`), Env `P7_CLIPS="FP_Club_Hold:0.0;FP_Club_Fire:0.3"`, `P7_FOV`, `P7_OUT`; Ich-Sicht + seitlich.
- `vergl.py`, `frames.py` – Vergleich Ruhelagen und Knochenrahmen beider Rigs.

Befund: Die Clips gehören zum baseRigFP (mit _sup_-Hilfsknochen); FP_ARM_M/maleArmsHD ist ein Altnetz. Beide Rigs haben gleiche lokale Achsen.

## v2.1-Arme mit 7DtD-Griffen + Ansicht R1 (9.12., ROT, privat)
Weg (alles flüchtig in /home/user/anim, Befehle in v21_sieben.sh / v21_bilder.sh):
1. `kam_v.py`: 7DtD-Gelenke + Fäuste (FaustR = 7DtD-Hand × fester Griff aus Bild 0, FaustL relativ zur rechten geglättet) im Godot-Kameraraum, mit BEID und ANSICHT (ELO −8,5, EHIB −3,5 für Liste D) und festem Kamerapunkt-Versatz VZ = (0, −0,039, +0,161): v2.1-Schulter auf 7DtD-Schulterlage. RMAX 0,58 = Reichweitenzug nur im Hammerschlag (max 0,13 m).
2. `fz_rel.py`: geschlossene v2.1-Faust R4b (/tmp/fz_<waffe>.glb) als Fingerdrehung relativ zur Hand.
3. `sieben.py` (Env FZ_REL/FZ_WAFFE/FZ_MI/FHALT/SWIVEL/ROLL_L7/RL_K/WMAX_*): v2.1-Faust (Stiel MI/AX) wird je Bild auf die 7DtD-Faust gelegt (Waffe = 7DtD-Bahn 1:1), rechter Ellbogen schwenkt bis Handgelenk ≤ 25/30/48°, linke Faust rollt um den Stiel (≤ 48°, Ruhe ≤ 25°), Startrolle aus dem Ruheclip.
4. `exp.py` → glb, `probe21.gd` (wt_waffe res://_probe7) rendert Ich-Sicht/Seite, P21_VM = Arme-Versatz (0, +0,039, −0,161), P21_PITCH für Blick nach unten. Griff je Waffe in v21_griff_*.json (Knochenraum hand_r: mitte, achse = Spalte 1 (+Fingerrichtung ⊥ Stiel), finger = Spalte 2 = STIELACHSE).
5. `tafel21.py`: Tafel Ansicht R1 | v2.1 Ich | v2.1 Seite.

### Runde 2 (9.12. ~10:20Z)
- Keule: SWIVEL_NUR=SledgeHammer (Keule ohne Ellbogenschwenk, Handgelenk-Grenze kippt den Stiel, Ober-QS-Vorgabe Liste D-Zielbild).
- `hand_glatt.py`: Delle im v2.1-Handnetz (heller Hautzacken in der Handfläche) glätten. exp.py ruft sie standardmäßig auf (GLATT=1). MUSS auch auf spieler_arme.glb (Waffen W1) angewendet werden.
- `tafel_ruhe21.py`: Ruhe-Tafel mit 35/45-%-Linien neben Lords Zielbild.
