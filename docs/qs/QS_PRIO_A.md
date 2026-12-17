# QS Prio A – Fensterfamilie heil: MUSTER, Runde 2 (17.12., Master v19 Kap. 04d/13d)

Stand: nur Muster, **nicht ausgerollt**, keine Note (Noten erst nach Spielbild).
Bild: `bilder_prio_a/fenster_muster.jpg` (Blender Cycles mit nachgestellten Spiel-Materialien, **kein Spielbild**).
Muster-GLBs: `bilder_prio_a/fenster_muster_glb/` (16 Stück, außerhalb von `game/`, das Spiel lädt sie nicht).
Generator: `tools/blockbau/p46_fenster_muster.py <ordner>`, Bild: `p46_fenster_muster_tafel.py <ziel.jpg> <arbeitsordner>`.

## Muster
| ID | Inhalt | Lagen |
|---|---|---|
| ls_block_fenster_pvc_einfluegel_1x1 | gebraucht, vergilbt-weiß (bestehende ID) | ohne, _mitte, _vorn, _hinten |
| ls_block_fenster_pvc_einfluegel_1x1_v2 | dazu Gardinenrest und Aufkleber (**neue ID**) | alle vier |
| ls_block_fenster_holz_sprossen_1x1 | gebraucht, Holz (bestehende ID) | alle vier |
| ..._braun, ..._anthrazit (PVC einflügelig und Holz Sprossen) | Farbvarianten (**neue IDs**) | nur ohne Suffix |

Neue IDs stehen nicht im Index.

## Holz gegen PVC
| | PVC | Holz |
|---|---|---|
| Fläche | glatte Kammerprofile, weiche Vergrauung | Maserung durch den Lack (Farbe und Relief), abgeplatzter Lack |
| Kanten | schräge Glasleiste und Fase | Rundstab am Blendrahmen und Flügel, Wetterschenkel unten |
| Am Glas | graue Dichtung | Kittfase (bei braun/anthrazit mitgestrichen) |

Unverändert aus p22/p25: Maße, Flügel, Öffnungsclips, Griff innen, Drehkipp-Lager, Innenfensterbank, Innenfutter, Laibungs-Slot, Sprossen, Sohlbankform.
Dazu in allen Mustern: Schmutz in den unteren Ecken, Spinnwebe oben (auch Lage _vorn, dort fast flach auf der Rahmenecke, in der Zelle).

## Leistung (P), je 1x1-Fenster, Stufe 0
| | Dreiecke | Flächen |
|---|---|---|
| alt, eingecheckt (PVC einflügelig / Holz Sprossen) | 816 / 860 | 14 / 14 |
| neu PVC / PVC v2 / Holz | 696 / 1194 / 856 | 15 / 17 / 17 |

Dazu je Fenster 2 Decals (Ausblendung ab 30 m). FPS nicht gemessen.

## 20 m vor Klinker (Helligkeit 0–255, aus der Vorschau)
| | Fensterzelle Mittel | helle Teile (P90) | Klinker Mittel / P90 |
|---|---|---|---|
| alt | 77 | 127 | 81 / 90 |
| neu vergilbt-weiß | 54 | 100 | 81 / 90 |
| braun | 41 | 70 | 82 / 91 |
| anthrazit | 40 | 69 | 82 / 91 |

Braun und anthrazit sind nirgends heller als die Wand. Beim Standard liegen die Rahmen (P90) weiter etwas über den hellen Steinen, die Zelle im Mittel darunter. Klinker ist nachgestellt; im Spiel **offen**.

## Prüfung
- `vorab_pruefung.py` auf den Muster-Ordner: 0 Fehler, 32 Hinweise (schwenkraum_m fehlt wie bisher, Überstand bis 0,05 m durch die Sohlbank, nur Zustand heil).
- `dotnet build -c Debug` in `game/`: 0 Fehler.
- Codezeile `WandsetStein.cs` (Fahnen auf Klinker bei Marker `ls_fahnen`): Test "Sturz-Laibung" in `NeueBloeckeTest` um Gegenprobe ergänzt, headless grün (ohne Marker keine Fahnen, mit Marker zwei).
- **Die ganze Klasse `NeueBloeckeTest` ist nicht durchgelaufen**: nach 580 s abgebrochen, noch bei einem früheren Test, der alle Blöcke lädt. Dabei viele Ladefehler (u. a. `bb3/tex/pbr_lack_nor.jpg` und `_orm.jpg` fehlen). Für den gezielten Lauf war vorübergehend ein Namensfilter im Test, danach entfernt. Volle Suite nicht gelaufen.
- Nicht geprüft: ob Godot den Leerknoten `ls_fahnen` aus den Muster-GLBs so importiert (Muster liegen nicht in `game/`).

## Gefunden (betrifft alle heutigen Fenster)
Das Scheibenbild hatte planare UVs in Metern (v negativ), der Glas-Shader liest mit `repeat_disable`. Im Spiel wird deshalb nur der geklemmte Rand gelesen. Aus Code und UV-Rechnung abgeleitet, nicht im Spiel nachgemessen. Im Muster sind die UVs je Scheibe 0..1; beim Ausrollen mitnehmen.

## Offen / Schwächen
- Nichts im Spiel angesehen: Import, Glas über Gardine, Masken in der Ferne (Spinnwebe und Gardinenlöcher werden durch Mipmaps vermutlich dünner oder dichter), Öffnen mit Gardine, Decals.
- Im Bild: Lochmuster der Gardine sehr regelmäßig, die Lücke wirkt wie ausgeschnitten; abgeplatzter Lack liest sich nah eher wie Flecken/Dellen; Maserung an den Profilen wirkt teils wie Rillen; Eckschmutz aus 5 m kaum zu sehen; Rollschicht beim Holzfenster fast unverändert.
- Spinnwebe bei Lage _vorn nur per Maßprüfung, nicht im Bild.
- Kein Echtfoto, kein 7-Days-Vergleich.
- Beim Ausrollen: neue IDs in den Index, Farben mit allen Lagen, übrige Größen und Zustände, Flächenzahl (14–17) im Blick behalten.

## Runde 2 (17.12., Master v19 Kap. 04d/13d) – Stand ersetzt „Offen und Schwächen“ oben

Weiter nur Muster, nicht ausgerollt, keine Note. Bild ersetzt: `bilder_prio_a/wandset_muster.jpg` (mit Zeile „ALT -> NEU“: alte Wandsets aus welle34 als Charaktervorlage).

| Punkt | Jetzt |
|---|---|
| Holz orange, wellig | gedecktes Dunkelbraun nach dem alten Set, gerade Faser |
| Wiederholung alle 1 m | `voll` heil zusätzlich `_v2`–`_v4` (Stöße, Maserung, Rot, Rost anders), an der Blockgrenze gleich; übrige Formen nutzen je eine andere Texturvariante |
| Eckbrett | eigene ruhige Textur |
| Blech heil/verwittert | heil blaugrau mit wenig Rost, verwittert stumpf mit großen Rostfeldern |
| Flickblech | olivgrün mit Rostrand, Kante, dunklem Falzrand, 8 Schrauben |
| zerstört, Riegel | Riegel nur dort, wo Blech daran hängt; ein Stück liegt am Boden |
| Sockel | Concrete031 (CC0) mit Poren, Ankerlöchern, Spritzschmutz, Moos (ersetzt Concrete034) |
| Giebel | `giebel_rechts` als eigene Geometrie |

30 GLBs (vorher 22), 208–3956 Dreiecke, je Block 1 Material und 6 Seiten-Slots. `vorab_pruefung.py`: 0 Fehler, 22 Hinweise (alle „nur Zustand heil“).

### uv_pruefung „Dichte schwankt“ (26 von 30): Ursache
1. Der Prüfer vergleicht UV-Einheiten je Meter, nicht Texel. Im nicht quadratischen Atlas ist 1 m in v = 1024/H. Beleg `wellblech_voll_1x1`: Atlas 1024x1248, v = 0,820 UV/m = 1023 Texel/m, u = 1,000 = 1024 Texel/m.
2. Bei Holz zählt er in v nur exakt senkrechte Kanten. Die Bretter sind schräg gestellt, übrig bleiben die einfarbigen Teile der Unterkonstruktion (`holz_voll_1x1`: Median 154 Texel/m, ohne Bedeutung für die Schärfe).

Gegenprobe im Generator (Texel je Meter über die Flächen-Jacobi-Matrix, texturierte Front-/Rückflächen): Holz Median 1024 (u) / 1029 (v), Wellblech 1024 / 1023; 96–97 % der Fläche innerhalb ±10 %. Die restlichen 3–4 % sind nicht einzeln untersucht. Begründet, nicht „behoben“: der Prüfer selbst ist unverändert.

### Weiter offen
- Nichts in Godot geprüft (Import, Mipmaps im Atlas, Kollision, Fernwirkung). Kein Echtfoto, kein 7-Days-Vergleich.
- Holz bleibt in der Nahsicht streifig und gleichmäßig, kaum Astlöcher; Nagelreihen sehr regelmäßig.
- Die Varianten sehen sich aus der Ferne sehr ähnlich; rote Reste liegen in Sockel- und Eckreihe weiter als Band.
- Rost der verwitterten Bleche ist kräftig orange und körnig; die Rostfelder wiederholen sich beim Stapeln (nur `voll` heil hat Varianten).
- Zerstört: aufgebogene Blechzungen wirken als dunkle Dreiecke, teils wie lose.
- Zustände nur am Vollstück; Lagen `_mitte`/`_hinten` fehlen. Beim Ausrollen Texturen gemeinsam ablegen (GLBs zusammen 17 MB).

**Nachtrag Blechton:** Wellblech in allen Zuständen und Varianten auf den dunklen Grundton des alten Sets gebracht (heil dunkles Blaugrau, verwittert+ fast schwarzgrau), Rost gedeckter. Bild ersetzt. Neu ist es weiterhin etwas heller als das alte, damit Welle und Rost lesbar bleiben.

## Beton / Stahlbeton Wandblöcke: Muster (17.12., Master v19 Kap. 04d/13d)

Nur Muster, **nicht ausgerollt**, keine Note. Index und Spielcode unverändert. Generator `tools/blockbau/p48_beton_muster.py` (+ `_tafel.py`), GLBs `bilder_prio_a/beton_muster_glb/` (34 Stück, Texturen geteilt in `tex/`), Bild `bilder_prio_a/beton_muster.jpg`.

### Merkmale alt (Spielbild v35) und neu
| Alt | Neu |
|---|---|
| Beton: Sichtbeton concrete_wall_006, warmes Hellgrau | gleicher Scan, Ton in gleicher Kamera ALT 154/151/150, NEU 154/151/150 |
| Stahlbeton: Brettschalung concrete_layers_02, dunkler und neutraler | gleicher Scan, auf das Verhältnis aus v35 gesetzt: ALT 145/144/144, NEU 144/144/143 |
| Ankerlöcher gemalt bzw. selten | Trichter als Geometrie (Beton 0 bis 2 je Block, Stahlbeton 2) mit Rost und Rostfahnen |
| Fuge nur im Shader | Fugenfase 9 mm als Arbeitsfuge über Sockel, Sockel-Ecke und `voll_v4` |
| Spritzwasser im Shader | eigene Sockelreihe mit Spritzschmutz, Moos, Salzrand; Sockel-Ecke = `ecke_v2` |
| Laibung glatt | `fenster`: Öffnung 0,72 x 0,68 m, Fase, Sohlbank mit Gefälle, Schmutzfahnen innerhalb der Zelle |
| Schäden aus Quadern | Ausbrüche mit Zuschlagkorn; Beton unbewehrt, Stahlbeton mit Bewehrungsnetz, im Durchbruch verbogene Stäbe |

Gegen die 1-m-Wiederholung: Varianten `voll` v1 bis v4 (verwittert v1 bis v3), am Blockrand gleich, innen anderer Scan-Ausschnitt, eigene Tonwolken und Spuren.

### Prüfung
- `vorab_pruefung.py`: 0 Fehler, 16 Hinweise (Zustände nicht an jeder Form, Texturquellen-Protokoll).
- `spalt_pruefung.py`: 34 geprüft, 0 mit Spalt > 1 mm. PBR 34 vollständig.
- `uv_pruefung.py`: 8 von 34 mit „Dichte schwankt“. Vermutete Ursache (Bild von vorn projiziert, über Ausbruchränder und Bruchflächen gestreckt), nicht je Fall nachgemessen.
- 1096 bis 6326 Dreiecke je Block, 1024 Texel/m auf der Sichtfläche, Alterung selbst gerechnet (keine weiteren Quellen).

### Offen / Schwächen
- Nichts in Godot geprüft (Import, Kollision, Fernwirkung, Ladezeit, Speicher). Kein Echtfoto, kein 7-Days-Vergleich. ALT in der Tafel ist ein Nachbau in Blender; das echte Spielbild steht nur daneben.
- **Vor dem Ausrollen zu klären:** Das Spiel zeichnet Beton und Stahlbeton heute mit Weltkoordinaten-Shadern. Die Muster tragen gebackene Bilder mit eigenen Materialnamen. Ausrollen heißt entweder diese Bilder statt Shader (Fensterblock-Laibung muss dann angepasst werden) oder die Merkmale in den Shader.
- Gebackene Bilder kosten je Variante eigenen Texturspeicher (29 MB für 34 GLBs); der Shader braucht das nicht. Leistung nicht gemessen.
- Fugenfase hängt an der Form; die Welt muss reihenweise wählen. Die großen Schaltafeln 2,5 x 1,25 m des alten Betons gibt es im Muster nicht.
- Im Bild: Ausbruchränder stellenweise treppig; Bruchwände im Durchbruch wirken knittrig; Ankerraster beim Stahlbeton sehr regelmäßig; Regenläufer und Algenflecken ähneln sich von Block zu Block; Sockelrand läuft als gleichmäßiges Band.
- `ende`, `krone`, Giebel, Halb- und Viertelstücke fehlen; Zustände nicht an allen Formen.
- `beton_voll_v2..v4` und die `fenster`-Blöcke sind neue IDs; die übrigen Namen gibt es schon.
