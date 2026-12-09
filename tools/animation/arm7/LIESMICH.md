# arm7 – 7DtD-Ego-Arme 1:1 (ROT, nur privat)

Probe für Lord (9.12.): Vanilla-7DtD-Armnetz FP_ARM_M mit den 7DtD-Ego-Clips, Kamera am 7DtD-CameraNode.

- `bau7.py <aus.glb> <Clip>...` – liest maleArmsHD-Skelett (`arm7_skel.json`: Knochen, Eltern, Bindeposen), baseRigFP-Prefab und Clips aus `/mnt/user-data/uploads/7dtd_ego/` (Unity-YAML, über `anim/7dtd/unity.py`), überträgt Weltdrehung+Position je Knochen (IndexN+1 ← IndexN), rechnet in den Godot-Kameraraum (Welt_gltf = R180y·S·inv(Cam)·W·S, IBM = S·Bindpose·S) und schreibt ein glb mit Skin und Animationen. Knoten `Waffe7R/L` = Stielrahmen aus der 7DtD-Faust (y Stiel zum Kopf, -z Fingerrichtung, Ursprung Faustmitte).
- `probe7.gd/.tscn` – Godot-Prüfszene (nach `res://_probe7/`), Env `P7_CLIPS="FP_Club_Hold:0.0;FP_Club_Fire:0.3"`, `P7_FOV`, `P7_OUT`; Ich-Sicht + seitlich.
- `vergl.py`, `frames.py` – Vergleich Ruhelagen und Knochenrahmen beider Rigs.

Befund: Die Clips gehören zum baseRigFP (mit _sup_-Hilfsknochen); FP_ARM_M/maleArmsHD ist ein Altnetz. Beide Rigs haben gleiche lokale Achsen.
