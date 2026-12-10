# Vorschaubilder wie im Spiel (für alle Rollen)

Lords Regel (6.12., 17:57): Vorschaubilder müssen immer so aussehen, wie es wirklich im Spiel aussehen würde.
Deshalb rendern alle Rollen (VFX, Asset, Animation, Waffen, Welt, Spiel, UI-Bildstudio ausgenommen) ihre Vorschauen mit **einer** Szene:

`game/assets/materials/spiel_vorschau.tscn` (Code: `game/src/Render/SpielVorschau.cs`, Zuständig: Technical Artist)

## Was die Szene vom Spiel übernimmt

- **Licht, Himmel, Nebel, Post:** `EnvController` wie in `Main` (Himmel-Shader, Sonne mit 4 Schattenstufen, Volumennebel, SSAO, Glow, ACES-Tonemapping, Farbanpassung), Tageszeit und Wetter fest.
- **Bildqualität:** Stufe „Hoch“ wie `Main.ApplyQuality(0)`: Auflösungsskala 1, FXAA, Schattenatlas 4096. Forward+ (Vulkan).
- **Kamera:** Spielerkamera, 80° Sichtfeld, Augenhöhe 1,66 m.
- **Boden:** Spielgelände-Material (`Art.Terrain`) mit Gras aus `GrassField` (Grasshader des Spiels), wahlweise Betonplatte oder kein Boden.
- **Materialien:** Was ihr ladet, wird mit seinen echten Materialien gezeigt (Albedo, Normal, ORM). Blockbaustoffe nutzen `Art.BlockMaterial` wie im Spiel.

## Aufruf (Cloud)

```
VK_ICD_FILENAMES=/opt/lavapipe/lvp_icd.json xvfb-run -a -s "-screen 0 1600x900x24" \
  godot --rendering-driver vulkan --path game res://assets/materials/spiel_vorschau.tscn -- \
  --inhalt res://assets/waffen/makarov_pm/makarov_pm_boden.glb --name makarov_boden
```

Vorher einmal `godot --headless --path game --import` (neue Modelle/Texturen) und `dotnet build` in `game/`.
Nur mit `--rendering-driver opengl3` gerendert sieht es NICHT wie im Spiel aus (kein Volumennebel, keine Decals, anderes SSAO). Nicht verwenden.
Dauer in der Cloud (lavapipe): etwa 1 Minute für drei Bilder.

Ergebnis in `tests/results/bilder/vorschau/<name>/`:
`<name>_nah.png`, `<name>_mittel.png`, `<name>_fern.png`, `<name>_gegenlicht.png`, `<name>_seite.png`, `<name>_tafel.png` (alle nebeneinander) und `<name>_info.txt` (Einstellungen, Abstände).
Ablage für die QS wie gewohnt in den Projektdateien unter `lordsurvival/bilder/<Rolle oder Version>/`.

## Schalter (nach `--`)

| Schalter | Bedeutung | Standard |
| --- | --- | --- |
| `--inhalt res://…` | Szene oder Modell (.tscn, .glb, .gltf), mehrfach möglich | – |
| `--klasse Namensraum.Typ` | C#-Knoten, der seinen Inhalt selbst baut (z. B. VFX-Demo), mehrfach möglich | – |
| `--bloecke ziegel` | Wand aus echten Spielblöcken (holz, blech, beton, ziegel, putz, stahl, stahlbeton) | – |
| `--wand 4x3`, `--stufe 0..4` | Wandgröße in Blöcken, Schadensstufe | 4x3, 0 |
| `--figur 1.5,1` | Maßstabsfigur 1,80 m an Position x,z (mehrfach möglich) | – |
| `--graukarte 2,1` | 18-%-Grauwürfel 0,3 m auf Grauplatte an x,z: neutrales Schattenverhältnis (Ober-QS-Lichtregel: Platte im Schatten / Platte in der Sonne ≥ 35 %) | – |
| `--stufen` | Wand 5×2, Spalte 0–4 = Schadensstufe 0–4 (alle Stufen in einem Bild) | – |
| `--name` | Dateiname und Ordner | vorschau |
| `--zeit 10.5` | Uhrzeit (Spielstunden) | 10.5 |
| `--wetter` | klar, bewoelkt, regen, nebel, gewitter | klar |
| `--boden` | gelaende, beton, keiner | gelaende |
| `--gras_frei 2` | Radius ohne Gras um den Ursprung (Bodenobjekte sichtbar) | 0 |
| `--nah`, `--mittel`, `--fern` | Kameraabstand in m | aus der Objektgröße |
| `--blick 0` | Blickrichtung in Grad (0 = Kamera auf −z) | Sonnenseite +35° |
| `--kamera name:px,py,pz:zx,zy,zz` | eigene Kamera (Position, Ziel), mehrfach, z. B. Ich-Sicht | – |
| `--nur-eigene` | nur die eigenen Kameras | – |
| `--ohne-gegenlicht` | ohne Pflichtansichten Gegenlicht/Seite | – |
| `--raum beton` | Innenraum aus Spielblöcken, gilt als drinnen | – |
| `--biom buchenwald` | Boden nach Biom (wie WorldGen.BiomeMaps) | wiese |
| `--biom2 wiese` | Biomgrenze bei x = 0: links `--biom`, rechts `--biom2` (Übergang ±`--biom_breite` m, Standard 12) | – |
| `--fov 80` | Sichtfeld | 80 |
| `--aufloesung 2560x1440` | Bildgröße (Ziel 1440p, dauert länger) | 1600x900 |
| `--aus <ordner>` | Ausgabeordner | tests/results/bilder/vorschau/<name> |

## Feste Kameras

- **nah:** Das Objekt füllt etwa drei Viertel der Bildhöhe, leicht von oben.
- **mittel:** Augenhöhe, 2,5-facher Nahabstand, mindestens 6 m.
- **fern:** Augenhöhe, 6-facher Nahabstand, mindestens 25 m (zeigt LOD und Fernwirkung).
- **gegenlicht:** Rückseite mit der Sonne hinter dem Objekt, leicht von unten (QS-Pflicht „Durchsicht und Löcher“: kein Himmel durch Körper, Stoff oder Wand).
- **seite:** 90° zur Nahansicht.

Gegenlicht und Seite kommen immer mit (abschalten nur mit `--ohne-gegenlicht`, z. B. für reine Bodenbilder).

Alle Kameras stehen auf der Sonnenseite. Für Schattenseiten oder Ich-Sicht `--blick` bzw. `--kamera` nutzen.
Waffen in der Ich-Sicht: Waffe als `--inhalt` am Ursprung, eigene Kamera, z. B. `--kamera ich_ruhe:0,0.05,-0.45:0,0,0.5 --fov 80`.

## Grenzen

Zombies (VAT-Animation), Gelände nach Biom und Wasser kommen mit den laufenden Optik-Stufen dazu; bis dahin zeigt die Szene das jetzige Spielgelände.
Wer etwas braucht, das hier fehlt (eigene Lichtquelle, Innenraum, Nacht mit Taschenlampe), meldet es dem Technical Artist, statt eine eigene Szene mit anderem Licht zu bauen.
