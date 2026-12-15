# WandBruch – Übergabestand (Block-Bauer, 15.12.2026 21:05)

Master v19 Kap. 04d. Auf Lords Anweisung (22:01) geht der Laufzeit-Wandbruch an einen eigenen Thread. Der Block-Bauer baut dafür keinen weiteren Spielcode.

## Was schon im Zweig liegt (Prototyp, getestet)
- `game/src/World/WandBruch.cs`: Einzelstein-Ziegelwand (Läufer, Fuge 1 cm, zwei Wangen), deterministisch je Seed.
  - Bruchkörper aus Ellipsoiden mit Rauschen entscheidet, welche Steine fehlen; 32 % der Randsteine brechen schräg (30–70 % der Länge), 28 % stehen verdreht vor, Treppenrisse 2–5 mm, Mörtel nur am stehenden Stein.
  - `Einschlag(punkt, richtung, energie, art, seed)` mit `Explosion | Schlag | Projektil`, kumulativ. `Bauen(nurSchaden, fern)` liefert Mesh (MeshBuilder), Kollision (Quader je Reihe, folgt der Lochkontur) und Schutt-Liste (`SchuttStueck`, für Jolt-Starrkörper und späteres Einfrieren).
  - Schuttregeln (Lord 21:59): ohne Durchbruch nur Schlagseite, nach Durchbruch auch Gegenseite, Explosion beide Seiten.
  - `Raycast`, `DurchschussFlaeche` für die Durchschuss-Prüfung.
- `game/assets/material_defs/ziegel.json`: gemeinsame Materialdefinition (Steinmaß, Fuge, Farben, Bruchwerte, Durchschuss-Feld, Kollisionsauflösung). Holz, Blech, Beton, Stahlbeton folgen.
- `game/src/Tests/WandBruchTest.cs` (7 Tests, grün): Determinismus, heile Wand, Explosion, kumulative Schläge, Einschuss, Zeit (25 ms voll, 48 500 Dreiecke; Fern 936), Schutt-Seiten.

## Offen für den neuen Thread
- Anbindung an `Fracture.cs` und `Structures.StartRebuild` (statt eigenem Mesh), Zweig `loch:<material>:<b>x<h>:<seed>` in `PoiBlocks.cs` (neben `dm:`/`glb:`, `dm:` nicht anfassen).
- Einzelsteine nur im Schaden plus 0,5 m Rand, Rest normale Blöcke mit gleicher Fugenlage; LOD ab ~25 m (Fern-Modus vorhanden).
- Holz-, Blech-, Beton-, Stahlbeton-Module (Rebar aus Fracture.cs), Materialdateien dazu.
- Jolt-Schutt kurz fallen lassen, einfrieren, im Spielstand speichern; Obergrenze aktiver Körper.
- Dreiecke senken (48 500 bei 2 m Radius sind zu viel): Steine am Rand vereinfachen, innen gruppieren.
- Debug-Auslöser „sprengen/schlag“, Vorschau-Szene, Spielbild-Serie, QS_CHECK.
- Das Blender-Skript `tools/blockbau/bruchwand_hybrid_blender.py` bleibt nur Optikvorlage.
