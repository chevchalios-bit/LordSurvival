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

## Beton / Stahlbeton: Muster-Merkmale im Spiel-Shader (17.12., Master v19 Kap. 04d/13d)

Statt gebackener Bilder stecken die Merkmale in den Welt-Shadern (`beton_sicht.gdshader`, `wandset_stein.gdshader`, gemeinsam `beton_merkmale.gdshaderinc`). Scans, Grundton und Helligkeit unveraendert. **Noch ohne Spielbild, keine Note.**

- Schaltafeln 2,5 x 1,25 m, je Reihe um 0 / 0,625 / 1,25 / 1,875 m versetzt, Fuge 8 mm (ueber die Pixelgroesse gefiltert, ab 20 m zurueckgenommen). Beim Stahlbeton zusaetzlich zur Brettschalung.
- Anker: Beton 2 bis 4 Spalten je Tafel in zwei Reihen, leicht aus der Flucht, Schmutzfahne (jede dritte leicht rostig). Stahlbeton 2 bis 3 je Tafel, Hoehe und Randabstand je Tafel anders, Rosthof und Rostfahne an etwa 3 von 4.
- Ungleiche Schmutzfahnen unter den waagrechten Tafelfugen.
- Spritzwassersockel: Hoehenmaske mit drei Rauschgroessen (Kante etwa 12 bis 45 cm) und Spritzern, Hoehe ueber `sockel_y` (Gelaende am Blockstandort). Behoben: `DekoModelle.PlaceId` setzte `sockel_y` bisher mit der Gelaendehoehe am Ursprung.
- Kosten: keine zusaetzlichen Texturproben, keine Belegung je Bild; nur Rechnen im Pixel-Shader (grob 10 bis 20 Hash/Rausch-Aufrufe, Sockel nur unter 0,75 m). GPU-Zeit nicht gemessen.
- Geprueft: `dotnet build` 0 Fehler, beide Shader uebersetzen headless (Dummy-Renderer, kein Forward+-Lauf), Sockelhoehe-Test gruen.

### Pruefpunkte Tagesoptiklauf (Beton und Stahlbeton, 5 m lange und mindestens 3 m hohe Wand mit Fenster auf Gelaende)
1. 2 m und 5 m: Tafelfugen lesbar, Versatz sichtbar, kein Doppelstrich mit den Brettfugen (Stahlbeton).
2. Anker nicht regelmaessig; Rostfahnen deutlich, aber nicht orange; keine hart abgeschnittenen Fahnen.
3. Sockel: kein gerades Band, Spritzer nicht gekoernt; auf erhoehtem Gelaende (y > 0) am Wandfuss und nicht an der ganzen Wand.
4. 20 m und 50 m, Kamera langsam bewegen: Fugen, Anker, Fahnen flimmern nicht.
5. Vorher/Nachher gleiche Kamera: Ton wie vorher. Fensterlaibung passt zur Wand.
6. Leistung: GPU-Zeit mit bildschirmfuellender Betonwand vorher/nachher.

### Offen (Geometrie aus dem Muster)
Kantenfasen, Abplatzer, Ankertrichter als Geometrie und Bewehrung bei Bruch brauchen neue Netze, also Tausch der alten GLBs bzw. neue IDs im Index. Nicht gemacht. Die von Spielern gebauten Voxel-Waende (`block.gdshader`) sind nicht angefasst.

## Runde 3 Fenster und duenne Wandsets: Nachbesserung (17.12., Master v19 Kap. 04d/13d)

Weiter nur Muster, **nicht ausgerollt**, keine Note, kein Spielbild. Beide Vorschaubilder ersetzt (Blender Cycles). Charakter und Grundfarben unveraendert.

### Fenster (p46)
| Punkt | Jetzt |
|---|---|
| Gardine mit gleichmaessigem Lochmuster | verzogene Faeden, Maschenweite je Stelle anders, teils verfilzt; Laufmaschen, Mottenloecher, ein schraeger Riss |
| Riss wie ausgeschnitten | Risskanten fransen in einzelne, haengende Faeden verschiedener Laenge aus |
| Lackschaeden als Flecken/Dellen | Abplatzer laengs der Faser mit harter gezackter Kante, aufstehendem Lackrand, Schatten oben, Lichtkante unten, darunter graues gemasertes Holz |

Lackbild jetzt 1024 px (1 px = 1 mm, vorher 512), gleiche Geometrie, Dreiecke wie vorher (660 bis 1194). Bild oben: Zeilen "Runde 2 / Runde 3" (dafuer 3. Argument der Tafel: alte p46-Datei). `vorab_pruefung.py`: 0 Fehler, 32 Hinweise wie vorher.

### Duenne Wandsets (p47)
| Punkt | Jetzt |
|---|---|
| Nagelreihen regelmaessig | je Brett eigene Lage und Hoehe, teils zwei Naegel, verschiedene Groesse; Rostfahnen wandern mit. Randnaegel in allen Varianten gleich |
| Varianten aus der Ferne gleich | Holz: `_v2` zwei helle Ersatzbretter, `_v3` drei dunkle feuchte Bretter, `_v4` zwei silbergraue. Blech: `_v2` Flickblech, `_v3` Rostfeld, `_v4` Rostlaeufer. Alles endet vor der Blockgrenze |
| Lagen fehlten | `_vorn`, `_mitte`, `_hinten` fuer alle neun Formen (heil, nur Grundvariante) |

Wandebene wie bei den Fenstern (p25, Rahmenebene):
| Lage | Wand 4 cm in z |
|---|---|
| ohne Suffix | 0,460 bis 0,500 (buendig, wie bisher) |
| `_vorn` | 0,380 bis 0,420 |
| `_mitte` | -0,020 bis 0,020 |
| `_hinten` | -0,440 bis -0,400 |

Ecke: beide Waende wandern mit und werden an der neuen Ecke abgeschnitten; bei `_hinten` bleibt nur ein Winkel von 8 bis 10 cm.

- 84 GLBs (vorher 30), Texturen jetzt geteilt in `wandset_muster_glb/tex/` (57 Bilder), zusammen 19 MB.
- `vorab_pruefung.py`: 0 Fehler, 22 Hinweise (nur Zustand heil). `spalt_pruefung.py`: 36 von 84 mit "Spalt/Loch": duenne Waende reichen nicht bis zur Zellenrueckseite, dazu zerstoerte Stuecke; nicht je Fall nachgesehen. `uv_pruefung.py` nicht erneut gelaufen.

### Offen / Schwaechen
- Nichts in Godot geprueft (Import, Masken in der Ferne: feine Gardinenfaeden werden durch Mipmaps vermutlich duenner). Kein Echtfoto, kein 7-Days-Vergleich.
- Gardinenfransen wirken stellenweise wellig; Abplatzer am Holzfenster rundlich.
- Ersatzbretter und Blechschaeden fallen bei vielen Bloecken nebeneinander als wiederkehrende Motive auf (nur 4 Varianten).
- Lagen nicht fuer `_v2` bis `_v4` und die Zustaende; neue IDs nicht im Index.

## Beton / Stahlbeton: Muster-Geometrie in den Spielmodellen (17.12., Master v19 Kap. 04d/13d)

11 vorhandene GLBs in `game/assets/neue_bloecke/` ersetzt (gleiche IDs, Pfade, Masse, Kollision, `.import`). Eigene Wandsets aus p21 (getrackt). Generator `tools/blockbau/p49_beton_geometrie.py` (liest immer den Stand b0a4575e2; nach einem neuen p21-Lauf dort BASIS anpassen). Vorschau `bilder_prio_a/beton_geometrie.jpg` (Blender, Einheitsfarben, **kein Spielbild**, keine Note).

| Familie | Zustaende | Geometrie |
|---|---|---|
| beton_voll | verwittert, beschaedigt | 2 flache Poren; 3 Ausbrueche bis ca. 5,5 cm mit Zuschlagkorn |
| beton_sockel | heil, verwittert, beschaedigt | Arbeitsfugen-Fase 9 mm oben, Kantenabplatzer unten, Schaeden wie voll |
| beton_ende | verwittert, beschaedigt | Poren bzw. Ausbrueche unter der Blechabdeckung |
| stahlbeton_sockel v1-v4 | heil | Fase oben, Abplatzer unten (je Variante anders gesetzt) |

- Shader: Materialnamen `ls_beton_*` und `*.seite_pz/bruch/py`, UV-Ausschnitt und UV2 = (0, -2) bleiben. Neu `ls_bruch_beton` / `ls_bruch_korn*` mit den vorhandenen CC0-Karten `materials/beton/concrete_wall_007` (Verweis, keine neue Datei).
- Freie Bewehrung nur noch als Kreuz im groessten Ausbruch von `beschaedigt` (vorher Staebe ueber den ganzen Block). Abweichung vom Muster: dort ist Beton unbewehrt.
- Bewusst nicht: Ankertrichter (Anker zeichnet der Shader in Weltkoordinaten, Trichter laegen daneben); `voll_v4`-Fuge (zufaellig gewaehlte Variante gaebe verstreute Fugen).
- Unveraendert: `voll` heil (glatt wie im Muster), `ecke`/`krone` (Abplatzer aus p29), `zerstoert` (hat schon Durchbruch), Stahlbeton `voll/ende/giebel/halb/viertel`. Stahlbeton hat keine beschaedigten Zustaende im Index.

### Leistung (P): Dreiecke je Block, sichtbares Netz
| Block | vorher | nachher |
|---|---|---|
| beton_voll verwittert / beschaedigt | 168 / 852 | 474 / 3179 |
| beton_sockel heil / verwittert / beschaedigt | 36 / 168 / 780 | 1063 / 1612 / 3733 |
| beton_ende verwittert / beschaedigt | 232 / 940 | 612 / 3755 |
| stahlbeton_sockel v1 / v2 / v3 / v4 | 352 je | 1331 / 1258 / 1312 / 1292 |

Deutlich mehr als vorher (Sockelreihe heil: Faktor 4 bis 30), Grenze 8000 eingehalten; Godot erzeugt LOD beim Import. FPS und Speicher nicht gemessen.

### Pruefung und offen
- `vorab_pruefung.py` ALT und NEU: je 0 Fehler, 26 Hinweise. Frontflaeche je Block lueckenlos (projiziert 1,0 m2).
- `spalt_pruefung.py` / `uv_pruefung.py` nicht gelaufen: sie brechen bei GLBs mit ausgelagerten Bildern ab (auch auf dem alten Stand).
- Nichts in Godot geprueft (Import, Aussehen des Bruchmaterials unter Spiellicht, Tests). Kein Echtfoto, kein 7-Days-Vergleich.
- Ausbruchraender im Raster 1/64 m stellenweise treppig.

## Nachbesserung 1: Lack-Abplatzer Holzfenster kantig (17.12., Master v19 Kap. 04d/13d)

`p46_fenster_muster.py`, `abplatzer()`: statt gezackter Ellipsen kantige Schollen laengs der Faser (gerade Laengsseiten, schraeg gebrochene oder gesplitterte Enden, teils versetzt aneinander). Geometrie und Dreiecke unveraendert, nur das Lackbild der 6 Holzfenster-Muster. Bild `bilder_prio_a/fenster_muster.jpg` oben "vorher / jetzt" (Blender, **kein Spielbild**). `vorab_pruefung.py`: 0 Fehler, 32 Hinweise wie vorher. Auf 5 m ist der Unterschied kaum zu sehen; Abdeckung am sichtbaren senkrechten Rahmenholz jetzt geringer als vorher (zufaellige Lage). Nicht in Godot geprueft.

## Nachbesserung 2: Duenne Wandsets, Wiederholung gebrochen (17.12., Master v19 Kap. 04d/13d)

Das Spiel waehlt keine Varianten selbst (jede `_vN` ist eine eigene ID, die gesetzt wird; die Muster stehen noch nicht im Index). Deshalb keine neue Auswahl, sondern neue Aufteilung:

| IDs `..._voll_1x1` | Inhalt | gedacht fuer |
|---|---|---|
| ohne Suffix, `_v2`, `_v3`, `_v4` | ruhig: nur Maserung, Nagellage, Brettstoesse bzw. Blechstruktur | die Flaeche |
| `_v5` / `_v6` / `_v7` / `_v8` (Holz) | Ersatzbretter / dunkle / graue Bretter / Rest vom roten Anstrich | vereinzelt (Richtwert hoechstens 1 von 10) |
| `_v5` / `_v6` / `_v7` (Wellblech) | Flickblech / Rostfeld / Rostlaeufer | vereinzelt |

- Die bisherigen `_v2`..`_v4`-IDs bedeuten damit etwas anderes (Merkmale sind nach `_v5`.. gewandert).
- Roter Anstrichrest aus Grundform, Ecke und Sockel entfernt (lief dort in jedem Meter mit).
- Heil: weniger Silbergrau, an der Blockgrenze fast keins; Wellblech weichere Helligkeitsflecken und auch oben/unten an die Grundform angeglichen (vorher Stufe zwischen den Reihen).
- Bild `bilder_prio_a/wandset_muster.jpg`: je Art 8 x 3 m nur ruhig und mit 2 von 24 seltenen (Blender, **kein Spielbild**).
- 91 GLBs (vorher 84), 72 Texturen; nicht mehr verwendete eigene Texturen entfernt. `vorab_pruefung.py`: 0 Fehler, 29 Hinweise (nur "Zustaende unvollstaendig", +7 durch die neuen Dateien).
- Offen: Nagelspalten und Brettraster bleiben bei grossen Flaechen als gleichmaessiges Muster erkennbar; Zustaende verwittert bis zerstoert nur in der Grundform.

## Nachbesserung 3: Beton-Ausbruchraender ohne Treppen (17.12., Master v19 Kap. 04d/13d)

`p49_beton_geometrie.py`: Rasterpunkte am Ausbruch werden (hoechstens eine halbe Zelle) auf die Randlinie der Maske gezogen, die Zellendiagonale laeuft laengs des Randes; am Rand liegt die Flaeche noch ungebrochen, der Ausbruch faellt dahinter ab. Zuschlagkoerner nur noch sicher innerhalb des Randes. Gleiche 11 IDs/Dateien, Masse, Kollision, Materialnamen, UV-Abbildung; Quelle weiter b0a4575e2. Bild `bilder_prio_a/beton_geometrie.jpg` (oben Stand c9682a28c, unten jetzt; Blender, **kein Spielbild**).

### Leistung (P): Dreiecke je Block, sichtbares Netz
| Block | c9682a28c | jetzt |
|---|---|---|
| beton_voll verwittert / beschaedigt | 474 / 3179 | 432 / 2788 |
| beton_sockel heil / verwittert / beschaedigt | 1063 / 1612 / 3733 | 989 / 1345 / 3210 |
| beton_ende verwittert / beschaedigt | 612 / 3755 | 466 / 3174 |
| stahlbeton_sockel v1 / v2 / v3 / v4 | 1331 / 1258 / 1312 / 1292 | 1229 / 1171 / 1212 / 1180 |

- `vorab_pruefung.py` auf die 11 Dateien: 0 Fehler, 26 Hinweise wie vorher. (Der ganze Ordner `game/assets/neue_bloecke` meldet Fehler aus anderen, hier nicht angefassten Familien.) Frontflaeche ohne umgeklappte Dreiecke (Pruefung im Generator).
- Offen: Umrisse wirken jetzt teils etwas rundlicher als vorher (weniger koernig). Nichts in Godot geprueft, `spalt_`/`uv_pruefung.py` nicht gelaufen.

## Fehlerbehebung: helle Linie in 1 m Hoehe auf Beton/Stahlbeton (17.12., Master v19 Kap. 04d/13d)

**Ursache (an den GLB-Daten nachgemessen):** die p49-Arbeitsfugen-Fase an der Oberkante aller Sockel (y 0,990 bis 1,000, z 0,491 bis 0,500, Normale (0 / 0,64 / 0,77)). Sie steht nach oben, faengt mehr Himmels- und Sonnenlicht als die Wand, und weil an.y >= 0,5 ist, ueberspringen beide Shader dort auch Verwitterung und Flecken. Vor p49 (b0a4575e2) gab es die Flaeche nicht. Die Schaltafel-Fuge bei 1,25 m ist die dunkle Linie darueber, nicht die helle.

**Aenderung:** Fase in `p49_beton_geometrie.py` entfernt, Generator bricht jetzt ab, wenn ein Sockel oben wieder eine nach oben geneigte Flaeche hat. 7 Sockel-GLBs neu (3 Beton, 4 Stahlbeton); die 4 anderen p49-Dateien bleiben byte-gleich. Dreiecke Sockel: Beton 989/1345/3210 -> 923/1256/3172, Stahlbeton 1229/1171/1212/1180 -> 1161/1103/1144/1112. `vorab_pruefung.py`: keine Meldung zu diesen Dateien.

**Pruefpunkte Tageslauf (nach `--import`):**
1. Beton und Stahlbeton, 1,4 m und 5 m: in 1 m Hoehe keine helle Linie, auch beim Bruch (beschaedigt).
2. Dunkle Tafelfuge bei 1,25 m bleibt; kein Spalt oder Absatz zwischen Sockel- und Vollblock.
3. Nebenbefund, nicht geaendert: `beton_sicht.gdshader` setzt BINORMAL nach unten. Sitzt damit das Scan-Relief und die 5-mm-Fase an der Fuge richtig herum (Licht von oben: Unterkante der Fuge hell)?

## Fehlerbehebung: Glas-Randschmutz auf der ganzen Scheibe (17.12., Master v19 Kap. 04d/13d)

**Ursache (an den GLB-Daten nachgerechnet):** die Scheiben haben planare UVs in Metern (PVC einfluegelig: u -0,401..0,401, v -0,901..-0,144), v ist in 555 von 614 Glasflaechen ueberall negativ. `fensterglas.gdshader` rechnete damit wie mit 0..1: `min(UV, 1-UV)` negativ -> Randschmutz (+0,25) auf 100 % der Flaeche; mit `repeat_disable` wurde nur die oberste Zeile der Maske gelesen (senkrechte Streifen), links der Mitte nur ein Eckpunkt.

**Aenderung:** `WandsetStein.GlasFeld` liest je Scheibe das UV-Rechteck aus dem Netz (einmal beim Laden, gecacht), der Shader rechnet es als `uv_feld` auf 0..1 um. GLBs unveraendert. Voller Randschmutz jetzt auf 4 % (nur der Rand). `dotnet build -c Debug`: 0 Fehler. Neuer Test "Fensterglas: Schmutzmaske liegt einmal ueber der Scheibe" in `NeueBloeckeTest`, **nicht gelaufen** (kein Godot-Start).

**Pruefpunkte Tageslauf:**
1. Test `NeueBloeckeTest` "Fensterglas ..." (beide) gruen.
2. PVC und Holz, heil und verschmutzt, 1,5 m und 5 m: Mitte klar, Schmutz an Rand und Ecken, Laufspuren nur einzeln; keine vollflaechigen Streifen.
3. Gesprungen/zerbrochen: Scherben mit stimmigem Schmutz. Schiebefenster 2x1: die zwei Fluegel teilen sich ein Rechteck, an der Mittelsprosse fehlt der Randschmutz.
4. Die Scheiben werden deutlich klarer als bisher; aus 20 m pruefen, ob sie noch als Glas lesbar sind. Glasvordach (UV schon 0..1) unveraendert.

## Lauf-Stand: Ersatz-Zugaenge einmischen (17.12., Master v19 Kap. 13d)

`python tools/neue_bloecke_index.py --nur-zugaenge` laesst vorhandene Eintraege stehen, wenn der Zugang sie ersetzen will (`ersetzt_bestand`, `remaster_von_alt` oder ERSETZEN aus `p30_anmelden.py`), und meldet sie als zurueckgehalten. Neue IDs und uebrige Aenderungen kommen wie bisher dazu.

Erst `--lauf-ersetzen` ersetzt sie (alter Pfad in `pfad_alt`). **Nur fuer den lokalen Test-Branch, bis Lord ueber die Tafel entschieden hat: nicht pushen, `neue_bloecke.json` nicht einchecken.** Auf `main` bricht der Schalter ab.

BB3-Lauf (`hallenleuchte_emaille_*`, `kaefigleuchte_*` und die uebrigen Ersatz-IDs), im Lauf-Worktree:

```
git switch -c lokal/bb3-lauf
git merge origin/claude/project-thread-8cqjvh      # Konflikte (Stand 17.12.): zugaenge_bb3.json, vorab_ausnahmen.json, vorab_pruefung.py
python tools/neue_bloecke_index.py --nur-zugaenge --lauf-ersetzen
```

- Danach `--import` und Build.
- Nicht nur `zugaenge_bb3.json` aus dem BB3-Zweig auschecken: das nimmt hiesige Aenderungen an der Liste zurueck.
- `kaefigleuchte_industrie_1x1` (heil, `_zerbrochen`) behaelt den Pfad; dort tauscht BB3 den Dateiinhalt, `pfad_alt` gibt es nicht. Die alte GLB steht nur in der Git-Historie.
- Steht ein Eintrag schon mit neuem Pfad im Index, bleibt er auch ohne Schalter so. Zurueck: `git checkout -- game/assets/neue_bloecke/neue_bloecke.json`.

## Nächster Tageslauf: Konflikte beim BB3-Merge
- `zugaenge_bb3.json`: Stand von BB3 (theirs) nehmen.
- `vorab_pruefung.py` und `vorab_ausnahmen.json`: Stand von `origin/claude/project-thread-169urd` (b1781ee5 oder neuer) nehmen, nicht von Hand mischen.

## QS-Lauf 17.12. Nacharbeit 3: Beton-/Stahlbeton-Sockel leichter (Master v19 Kap. 04d/13d)

`p49_beton_geometrie.py`: Sockel heil und verwittert bestehen nicht mehr aus einem Hoehenfeld, sondern aus gezeichneten Vielecken (3 Kantenabplatzer unten, 2 Poren bei verwittert). Stahlbeton-Kern: die 12 gestapelten, innen unsichtbaren Reihenkaesten durch die Aussenflaechen ersetzt (UV-Abbildung nachgerechnet gleich). Keine Normalmap noetig, keine neuen Texturen. Die Fase oben ist nicht zurueck (Assert im Generator).

| Sockel | vorher (p49 alt) | jetzt | vor p49 |
|---|---|---|---|
| beton heil | 923 | 110 | 36 |
| beton verwittert | 1256 | 270 (davon 132 Risse) | 168 |
| beton beschaedigt | 3172 | 3172 (unveraendert) | 780 |
| stahlbeton v1-v4 heil | 1103 bis 1161 | 110 | 352 |

Offen: verwittert (270) und beschaedigt (3172) liegen ueber 200. Zeichenaufrufe unveraendert (gleiche Materialien). Nur Blender-Vorschau, **kein Spielbild**.

**Pruefpunkte Tageslauf:** 1,4 m und 5 m: Abplatzer unten lesbar, nicht als Zaehne; keine Loecher an Sockelkante und Seitenflaechen (Stahlbeton auch von der Seite und von hinten); in 1 m Hoehe keine helle Linie.

## QS-Lauf 17.12. Nacharbeit 4: Duenne Wandsets Holz/Wellblech, Weltwahl im Shader (Master v19 Kap. 04d/13d)

Weiter nur Muster (Index unveraendert). **Kein Spielbild, keine Note**, Shader noch nie von Godot uebersetzt (nur `dotnet build`: 0 Fehler).

- Neu `game/assets/materials/wandduenn.gdshader`, Zuordnung in `WandsetStein.Anwenden` ueber den Materialnamen `ls_wandduenn_*`. Teilklasse ueber den AO-Wert der ORM-Textur (Brett 0,9 / Blech 0,8 / Sockel 0,7).
- Holz: je Brett nach Welt eigener Maserungsausschnitt, Spiegelung, Ton; Brettstoesse auf Staendern (0,5-m-Raster) zufaellig; Naegel mit Rostfahne und Luecken (verwittert/beschaedigt/zerstoert) im Shader. Maserung in `p47` weiter und ruhiger, laengs, ohne gemalte Nagelfahnen.
- Wellblech: Rost, Blechbahnen (0,76 m) und Loecher nach Welt. Tafel geometrisch immer voll: kein Spalt mehr zwischen den Reihen.
- Sockel: Betonbild richtig abgebildet (vorher auf 12 cm gestaucht = Zackenstreifen), gedeckter, ohne Ankerlochraster, Schmutz nach Welt.
- Dreiecke: Holz voll heil 1176 -> 216, zerstoert 524; Wellblech voll heil 1644, zerstoert 1884. Flaechen/Zeichenaufrufe je Block unveraendert (6 Seiten-Slots). Keine neuen Texturen im Spiel.
- Test "Duenne Wandsets: Material ..." in `NeueBloeckeTest` ergaenzt, **nicht gelaufen**.
- Selbstkontrolle nur mit numpy-Nachbau der Shader-Logik (Frontansicht ohne Licht).

**Pruefpunkte Tageslauf:**
1. Shader uebersetzt unter Forward+, kein Fehler im Log; Test gruen.
2. Muster 3x10, 5 m und 20 m: keine Wiederholung je Meter, Maserung laengs, Sockel ruhig; Kamera bewegen: Naegel, Stossfugen und Lochraender flimmern nicht.
3. Zerstoert: Oeffnung deckt sich etwa mit der Kollision (Mitte offen: Holz ab 2. Brett, Blech Loch um 0,6 m Hoehe, Kollision ist dort groesser als das Blechloch: durchgehbar trotz Blech? pruefen), Loecher auch im Schatten, Rueckseite deckungsgleich.
4. Lagen `_vorn/_mitte/_hinten` und Ecke (Seitenwand): Muster laeuft wie auf der Front.
5. GPU-Zeit mit bildschirmfuellender Wand (discard und Rauschen im Pixel-Shader) vorher/nachher.

**Offen:** Loecher sind nur Shader (Treffer/Kollision unveraendert); gesplitterte Holzenden und aufgebogene Blechzungen gibt es nicht mehr; Flickblech-Variante weiter fest gebacken.

## QS-Lauf 17.12. Nacharbeit 5: Fenster-Muster (Master v19 Kap. 04d/13d)

`p46_fenster_muster.py`, 16 Muster-GLBs neu. Nur Blender-Vorschau, **kein Spielbild, keine Note**.
- Spinnweben dunkelgrau, duennere Faeden mit Alpha-Koernung, 20 statt 26 cm.
- Sohlbank: weniger und schwaechere Wasserflecken, Laufspuren und Spritzer; Schmutzsaum schmaler.
- Je Fenster zwei Atlanten (deckend, Maske) statt vieler Einzelmaterialien: Flaechen 14-17 -> 5-7 (PVC 6, Holz 7, je inkl. Glas und Laibungs-Slots). Die 0,74-Daempfung der Profile steckt jetzt im Bild. Beidseitige Teile als doppelte Dreiecke (Gardinenvariante 1194 -> 1676).
- Preis: Texturflaeche je Fenster hoeher als vorher (ausgerollte Kacheln; vorher 2,3-3,6 Mio. Texel, jetzt 2,7-4,6 Mio. Texel; Atlas auf 72 % Dichte).
- Schmutzfahnen-Decals unveraendert: sie teilen schon eine Textur.
- **5 B Speicher je Bild: Ursache nicht belegt, nichts geaendert.** Im Fensterpfad (`DekoModelle`, `WandsetStein`) gibt es keinen Code je Bild.

**Pruefpunkte Tageslauf:** Zeichenaufrufe derselben Szene gegen 190 (alt) und 435 (vorher); Profile/Holz gleich hell wie vorher (nicht doppelt gedaempft); keine Farbsaeume an Atlasraendern aus 5/20/50 m; Spinnweben noch erkennbar, nicht weiss; Speicher je Bild erneut messen, einmal mit und einmal ohne Fenster in derselben Szene.

## QS-Lauf 17.12. Nacharbeit 6: Dachrinnen, Stahlblende (Master v19 Kap. 04d/13d)

Geaendert: `p41_dachrinne.py`, `p43_pfeiler_blende.py`. Nur Textur- und Geometriekontrolle ohne Godot/Blender (Godot lief, PBR-Vorschau gesperrt). **Kein Spielbild, keine Note.** vorab_pruefung: Rinnen 108 GLB, Pfeiler/Blende 24 GLB, je 0 Fehler.
- **Rund gross, Proportion:** Aussenmasse (1 x 1 m, 0,5 m tief) stammen vom alten Modell und bleiben. Gegen die Fass-Wirkung zwei Traegerbaender mit Spreize, Randwulst 14 statt 7 mm, eigene Flaechentextur (Ablauffahnen, Sohlenschmutz). Kleiner Durchmesser waere eine Masszahl-Aenderung: Entscheidung Lord.
- **Schaeden 5 m:** Dellen ab beschaedigt tiefer und breiter (alle Rinnen), ab verwittert grosse dunkle, weissliche und rostbraune Flecken.
- **Stahlblende:** Kantfalz oben und unten (10 mm vorstehend), Deckfalz heller; ab verwittert ausgeblichene Felder, Rostsaum, laengere Rostfahnen. Pfeiler unveraendert (bytegleich).
- Dreiecke: Rund gross heil 3924 -> 4564, zerstoert 7512 -> 7976; Flaechen 2 -> 5 (heil), 5 -> 8 (zerstoert). Blende 3x1 heil 1376 -> 1472, zerstoert 15950 -> 20532 (Profil hat mehr Kanten). Halbrund unveraendert.
- Neue Rinnentexturen brauchen noch den Godot-Import (`.import` danach einchecken).

**Pruefpunkte Tageslauf:** Rund gross aus 2/5 m: liest als Rinne? Baender ohne Flimmern, unten kein Z-Kampf mit dem Untergrund (5 mm Ueberstand); heil neben verwittert aus 5 m unterscheidbar (Rinne und Blende); Flecken nicht zu blockig oder zu bunt; Blendenfalz aus 5 m sichtbar, Stoss bei 2x1/3x1 und Ecken sauber; Dellen ohne Durchstossen von Laub/Haltern; Zeichenaufrufe Rinne rund messen.

## QS-Lauf 17.12. Nacharbeit 7: Beton-Sockel beschaedigt leichter (Master v19 Kap. 04d/13d)

`p49_beton_geometrie.py`: auch `beton_sockel` beschaedigt ist jetzt gezeichnet statt Hoehenfeld. Die drei Ausbrueche sind Vielecke mit 16 Ecken entlang derselben Maske wie vorher (gleiche Lage und Umrissform, groeber), dahinter ein Sohlenring und eine Mitte; 4 Zuschlagkoerner je Ausbruch, Bewehrungskreuz mit 4 statt 6 Kanten. Keine Normalmap, keine neuen Texturen, keine Fase oben (Assert bleibt). Dreiecke 3172 -> 572; nur diese eine GLB geaendert.
`vorab_pruefung.py` (8 Sockel-GLBs): 0 Fehler, 13 Hinweise. Vorschau nur mit eigenem Software-Raster (Frontansicht), **kein Spielbild, keine Note**.
Offen: Sohlen wirken facettierter und glatter als vorher (weniger koernig). `beton_voll` und `beton_ende` beschaedigt sind unveraendert schwer (2788 / 3174).

**Pruefpunkte Tageslauf:** 1,4 m und 5 m: Ausbrueche lesen sich als Bruch, nicht als Stern/Kristall; Sockel neben `voll` beschaedigt passt im Stil; am Absatz in 25 cm Hoehe (quer durch den unteren Ausbruch) keine Luecke oder helle Kante.

## QS-Lauf 17.12. Nacharbeit 8: Grosse Rundrinne als Industrierinne (Master v19 Kap. 04d/13d)

`p41_dachrinne.py`, nur `dachrinne_rund_bestand_gross` (4 Zustaende); klein und alle anderen Rinnen unveraendert. Gleiche IDs, Aussenmasse, Kollision.
- Vorderwulst 30 mm Radius statt 14 mm.
- Zwei Halter je Block bei 0,25 und 0,75 m (damit auch ueber die Blockgrenze alle 0,5 m), 40 statt 70 mm breit, Haken ueber die Wulst, Spreize, je 3 Sechskantkoepfe.
- Stossnaht in der Mitte als Loetwulst innen und aussen.
- Heil jetzt mit Sediment und mehr Laub.
- Aussenhaut mit eigener Textur: breite helle und dunkle Patina-Laeufer von beiden Oberkanten.
- Dreiecke heil/verwittert/beschaedigt/zerstoert: 4564/4886/6106/7976 -> 5252/5230/6450/8388. Flaechen (Zeichenaufrufe) heil 5 -> 7, verwittert 6 -> 7, beschaedigt und zerstoert 8 -> 9.
`vorab_pruefung.py` (Rinnenordner, 108 GLB): 0 Fehler, 1 Hinweis. Kontrolle nur mit Software-Raster ohne Texturen und Blick auf die Albedo, **kein Spielbild, keine Note**. Neue Texturen brauchen den Godot-Import (`.import` danach einchecken).

**Pruefpunkte Tageslauf:** aus 2 und 5 m: liest als Industrierinne, nicht als halbes Fass; Wulst deutlich, Halter und Koepfe sichtbar, ohne Flimmern am Haken; 3 Bloecke nebeneinander: Halterabstand gleichmaessig, Loetnaht nicht wie ein weiterer Halter; Laeufer breit und nicht wie Striche; Sediment nicht zackig; Zeichenaufrufe messen.

## QS-Lauf 17.12. Nacharbeit 9: 5 B Speicher je Bild bei den Fenster-Mustern (Master v19 Kap. 13d)

**Ursache nicht belegt, kein Code geaendert.**
- Entstehung des Werts (`SpielVorschau.Messen`): `(GC.GetTotalAllocatedBytes(false) am Ende - bei Bild 400) / Anzahl Bilder`, gerundet auf ganze B. Gezaehlt werden alle Threads; `false` ist die ungenaue Zaehlung, die in Stuecken je Allokationskontext (einige KB) springt.
- Bei 6 s und 2,67 ms sind das rund 2250 Bilder; 5 B je Bild entsprechen rund 11 KB **in der ganzen Messung**. Das kann ein einmaliger Vorgang sein, ebenso gut waeren es 5 B je Bild: aus einer Zahl nicht unterscheidbar.
- Codepfade: die Messschleife selbst belegt nichts (Zeitfeld vorab angelegt). Fenster haben keinen Code je Bild (`WandsetStein` und `DekoModelle` ohne `_Process`; Decals zeichnet die Engine). Je Bild laeuft in der Vorschau `EnvController.Tick`, in allen Szenen gleich.

**Messen im Tageslauf** (gleiche Szene und Kamera, Release):
1. Mit Fenstern 6 s und 60 s. Faellt der Wert bei 60 s auf 0 bis 1 B, ist es ein einmaliger Betrag; bleibt er bei etwa 5 B, ist es eine Belegung je Bild.
2. Dieselbe Szene ohne Fenster, ebenfalls 60 s.
3. Nur falls es bleibt: in `Messen` zusaetzlich `GC.GetAllocatedBytesForCurrentThread()` ausgeben (Haupt-Thread gegen uebrige Threads) und mit `GetTotalAllocatedBytes(true)` zaehlen.

## QS-Lauf 17.12. Nacharbeit 10: Beton beschaedigt leichter, Ausbrueche weich schattiert (Master v19 Kap. 04d/13d)

`p49_beton_geometrie.py`: `beton_voll` und `beton_ende` beschaedigt sind jetzt wie der Sockel gezeichnet statt Hoehenfeld (ebene Wandflaeche mit Loechern). Jeder Ausbruch: Rand mit 20 Ecken (gleiche Maske wie vorher, Spitzen gekappt, Rand leicht gebrochen), Schulter, Sohlenring, Mitte. Weiche Normalen innerhalb der Ausbrueche, am Rand halb zur Wandnormalen (Bevel-Normale); Wandflaechen bleiben hart und plan. Sockel beschaedigt ebenso, samt Kantenabplatzern unten. Keine Normalmap und keine neuen Texturen noetig. Keine Fase oben (Assert bleibt). Nur diese drei GLBs geaendert.

| Block beschaedigt | vorher | jetzt |
|---|---|---|
| beton_voll | 2788 | 762 |
| beton_ende | 3174 | 794 |
| beton_sockel | 572 | 746 |

`vorab_pruefung.py` (die geaenderten GLBs): 0 Fehler. Bild `bilder_prio_a/beton_geometrie.jpg` (Blender, Einheitsfarben, **kein Spielbild, keine Note**).
Offen: Bruchgrund glatter als vorher (Korn nur noch ueber die Normalmap des Scans und 4 Zuschlagkoerner je Ausbruch), kleine Nebensplitter am Ausbruch fehlen jetzt. `ecke`/`krone` beschaedigt (1163 bis 2021, aus p21/p29) sind nicht angefasst.

**Pruefpunkte Tageslauf:** 1,4 m und 5 m, `voll`, `ende`, `sockel` beschaedigt: Schaden aus 5 m lesbar, liest sich als Bruch (nicht als glatte Mulde oder Stern); Rand ohne dunklen Saum oder Schattierungsflecken auf der Wandflaeche; keine helle Linie in 1 m Hoehe; Risse und Bewehrung schweben nicht.

## Vorbereitung Varianten BB1 Prio A (17.12., Master v19 Kap. 04d/13d) – nur Plan, nichts gebaut

Erst ausfuehren, wenn das jeweilige Muster nach **Spielbild** eine Note hat. Ziel je Familie: 4 bis 5 Varianten und 3 Zustaende. Kein Index-Eintrag vorher.

### Fenster (`p46_fenster_muster.py`, `bauen(material, stil, variante, lage, farbe)`)
| variante | Inhalt | Stand |
|---|---|---|
| 1 | gebraucht | Muster |
| 2 | Gardinenrest und Aufkleber | Muster (nur PVC) |
| 3 | Rollo innen halb herunter, schief | neu |
| 4 | Sichtfolie bzw. Zeitung innen an einem Teil der Scheibe | neu |
| 5 | Fliegengitterrest, eingerissen | neu |
- Je `material` pvc/holz, Farben weiss/braun/anthrazit, alle vier Lagen (`mitte`, `vorn`, `hinten`, `alt`); Farbvarianten brauchen noch die drei Lagen neben `alt`.
- Zustaende: die vorhandenen (verschmutzt, gesprungen, zerbrochen, zugenagelt, ausgerissen) auf das neue Muster uebertragen; Parameter `zust` fehlt in `bauen` noch.
- Vorher klaeren: Flaechen je Block (6 bis 7) und Texturflaeche je zusaetzlicher Variante; Varianten sollen die zwei Atlanten von Variante 1 teilen.

### Duenne Wandsets (`p47_wandset_duenn_muster.py`, `bau(art, form, zust, var, lage)`)
- Varianten sind vorhanden: ruhig 1 bis 4, seltene Merkmale Holz 5 bis 8, Wellblech 5 bis 7. Zustaende nur `var` 1.
- Ausrollen: `verwittert/beschaedigt/zerstoert` fuer `var` 2 bis 4 (Maserung, Rost, Loecher kommen nach Welt aus `wandduenn.gdshader`, also zuerst pruefen, ob eigene Zustands-GLBs je Variante ueberhaupt sichtbar anders sind). Lagen `vorn/mitte/hinten` nur fuer `var` 1; weitere Lagen erst bei Bedarf der POIs.

### Beton / Stahlbeton (`p49_beton_geometrie.py`, `PLAN` mit `(art, form, zust, var)`)
- Heil und verwittert: Vielfalt kommt aus dem Welt-Shader, keine neuen GLBs.
- Beschaedigt: `var` 2 bis 4 fuer `beton_voll` (andere Lage der Ausbrueche ueber `M.schadensliste(..., var)`), je rund 760 Dreiecke. Noetig dafuer: `baue()` liest die Quelle heute unter dem Namen der Variante aus BASIS; fuer neue `_vN` die Grundvariante als Quelle nehmen. `netz_beschaedigt` nimmt `var` schon.
- Neue IDs `ls_block_wandset_beton_voll_v2..v4_1x1_beschaedigt` brauchen auch heil und verwittert unter derselben ID (Kopie der Grundform) und Zufallswahl bzw. Setzen durch die POI-Bauer.
- Stahlbeton hat keine beschaedigten Zustaende; erst entscheiden, ob sie gebraucht werden.

## BlenderKit-Auswahl (17.12., Block-Bauer 1, Master v19 Kap. 04d/13d)

Quelle `F:\blenderkit\top100` (nur gelesen; `.blend` mit `--factory-startup -Y`). Liste: 61 cc_zero, 69 royalty_free, 1 cc_zero mit Abbruch. Eine Zuteilungsliste `blenderkit_zuteilung_17-12.md` wurde nicht gefunden, Auswahl selbst. Bild `bilder_prio_a/blenderkit_auswahl.jpg` (Blender-Vorschau, **kein Spielbild**).

| cc_zero-Datei | Taugt für | Einschränkung |
|---|---|---|
| Concrete fragments (PBRPX, 2 Stück) | Bruchgrund Beton: Zuschlag, Normal + Höhe 2K | UV in Inseln, nur Ausschnitte aus einer Insel nutzbar |
| Scan Concrete Damaged Master (Free poly) | Beton-/Estrichstücke | zerstückelter Atlas |
| Broken brick / Fired brick (PBRPX) | Trümmerstücke | stark bemoost, Einzelsteine |
| Grafitti Wall, Abandoned Room (Nik Kottmann) | höchstens Decals | Schriftzüge, nur ein Bild ohne Normalmap |
| Scan Broken brick wall, Broken yellow wall, Abandoned corners (Free poly) | kaum | zerstückelte Atlanten |
| PBRPX Broken Wall | **geweißter Innenputz** mit Rissen und Abplatzern (großer Streifen im Albedo), Normal + Rauheit 2K | rund 1,5 x 0,4 m sauber (Korrektur: erst fälschlich dem Scan "Concrete Damaged Master" zugeordnet) |

`Stone and brick Old scanned Wall` und `Air vent from old house` sind royalty_free: nicht ins Repo, auch nicht gebacken.

## Beton-Ecken und Krone beschädigt leicht, Splitter-Bruchgrund (17.12., Master v19 Kap. 04d/13d)

Neu `p50_beton_kanten.py` (gleiche 5 IDs, Maße, Kollision, Materialnamen; Quelle Stand 9bc5ece30): gezeichnete Flächen, gebrochene Kante, Ausbrüche je Variante anders (Ecke auch auf der Seitenfläche), Bewehrungskreuz nur im größten Ausbruch.

| Block beschädigt | vorher | jetzt |
|---|---|---|
| beton_ecke v1 / v2 / v3 / v4 | 1790 / 1163 / 1779 / 1536 | 638 / 628 / 590 / 614 |
| beton_krone | 2021 | 756 |

Bruchgrund: Albedo und Normalmap aus dem cc0-Scan "Concrete fragments" (`p50_bruchkarte.py`), 2,6 Kacheln je Meter. Gilt auch für die 11 p49-Blöcke (Material `ls_bruch_beton`, dort sonst unverändert; Ton neutraler). Bild `bilder_prio_a/beton_kanten.jpg` (Blender, **kein Spielbild**, keine Note).
`vorab_pruefung.py` (16 geänderte GLBs): 0 Fehler, 41 Hinweise (Texturquelle, Texeldichte Mauergrund 181, Zustände im Teilordner).

Offen: Die zwei neuen JPG brauchen den Godot-Import; danach die `.import` mit Mipmaps und VRAM-Kompression einchecken. Nichts in Godot geprüft. Die Bruchstellen an der Ecke wirken aus der Vorschau eher gleichförmig. `stahlbeton_ecke`/`krone` haben keinen beschädigten Zustand (heil 902 bis 3738 Dreiecke, nicht angefasst).

## Klinker-Rückseite als echter Innenputz (17.12., Master v19 Kap. 04d/13d)

Putz aus dem cc0-Scan "Broken Wall" (PBRPX, `p51_innenputz.py`, 1024 x 512, 1,48 x 0,71 m, Albedo/Normal/Rauheit). Keine GLB geändert: `wandset_stein.gdshader` nutzt ihn für alle Rückseiten und das Fensterfutter am Klinker-Atlas (`WandsetStein.Innenputz`), in Weltkoordinaten, zweite gespiegelte Probe gegen die Wiederholung. Schmutzkante, Wasserflecken und Abrieb bleiben.
Elektrik-Spuren (`ip_spur` = 0,3): je 3 m und Geschoss teils ein Dosenloch 30 cm über `sockel_y`, Schlitz mit Flickmörtel bis 2,45 m, teils offenes Kabel. Abschaltbar: `ip_spur` 0; ganz alt: `LS_PUTZ_ALT=1`.
Bild `bilder_prio_a/innenputz.jpg` (Shaderlogik in numpy nachgerechnet und in Blender gerendert, ALT ebenfalls Nachbau; **kein Spielbild**, keine Note).
Geprüft: `dotnet build -c Debug` 0 Fehler. **Nicht geprüft:** Shader noch nie von Godot übersetzt, neuer Test in `NeueBloeckeTest` nicht gelaufen. Ohne Godot-Import der drei JPG bleibt der alte Putz; `.import` (Mipmaps, VRAM) danach einchecken.
Offen: Abplatzer wiederholen sich bei großen Flächen noch erkennbar; Dosen können vor Fenstern/Türen liegen (Schlitz endet an der Öffnung, ohne Bezug zu ihr); bei Geschossen nicht auf `sockel_y` + 4 m die Dosenhöhe falsch; GPU-Zeit nicht gemessen.

## Beton-Bruchkanten: vier Profile (17.12., Master v19 Kap. 04d/13d)

Je Ausbruch per Saat (crc32 aus Block und Nummer) eines von vier Profilen: zackig, schraege Abrisskante, zwei Lappen, lange Bruchgeraden; dazu je Profil andere Schultertiefe. Kantenprofil der Ecken/Krone (`p50`) und der Sockel-Abplatzer (`p49`) ebenso vierfach. Gleiche IDs, Dateien, Masse, Kollision; 14 GLB neu. Dreiecke beschaedigt 578 bis 794 (<= 800); voll/ende/sockel wie vorher. Bild `bilder_prio_a/beton_bruchprofile.jpg` (Blender, **kein Spielbild**, keine Note). `vorab_pruefung.py` auf die geaenderten GLBs: 0 Fehler, 29 Hinweise. Offen: Unterschied ist aus 3 m eher fein; nichts in Godot geprueft.

## Innenputz: Abplatzer gestreut, Dose nur an glatter Wand (17.12., Master v19 Kap. 04d/13d)

- Kachelreihen: vom Scan wird nur noch der schadensfreie Teil als Grundputz benutzt (3 Proben mit Zufallsversatz je Dreieckszelle). Abplatzer rechnet der Shader selbst, je Weltposition: wenige grosse (bis 28 cm, teils bis zum Ziegel), mehr kleine (1 bis 5 cm).
- Dose und Schlitz sind **Standard aus** (`instance uniform dose_y`). `WandsetStein.Elektrik` setzt sie nur, wenn die Wandsaeule und beide Nachbarsaeulen in Hoehe 0..2 glatte Wandbloecke sind. Damit nie in oder neben Fenster, Tuer oder Sturz; leere Zellen und Wandenden zaehlen wie Oeffnungen. Einzeln platzierte Bloecke bekommen keine Dose.
- Schlitz mit schiefen, unterschiedlich breiten Raendern, offenen und zugespachtelten Abschnitten; Dose mit Kunststoffrand, Einsatz bzw. Tragsteg mit Aderenden.
- Bild `bilder_prio_a/innenputz.jpg` (Shaderlogik in numpy nachgerechnet, in Blender gerendert, **kein Spielbild**).
- Geprueft: `dotnet build -c Debug` 0 Fehler. **Nicht geprueft:** Shader nie von Godot uebersetzt, neuer Test "Innenputz-Dosen" nicht gelaufen. GPU-Zeit nicht gemessen (bis 18 Gitterzellen je Pixel auf Rueckseiten).

## Sturz-Bloecke: MUSTER (17.12., Master v19 Kap. 04d/13d)

Nur Muster, **nicht im Spielindex, nicht ausgerollt**, keine Note. Generator `tools/blockbau/p52_sturz_muster.py` (+ `_tafel.py`), GLBs `bilder_prio_a/sturz_muster_glb/`, Bild `bilder_prio_a/sturz_muster.jpg` (Blender, **kein Spielbild**).

| ID (je heil, _verwittert, _beschaedigt als 1x1; 2x1 nur heil) | Inhalt |
|---|---|
| ls_block_sturz_klinker_1x1 / _2x1 | Grenadierschicht (12 Steine je m, 0,25 m hoch) auf Stahlwinkel mit Rost; beschaedigt: Winkel haengt durch, Steine verrutscht, einer gebrochen |
| ls_block_sturz_beton_1x1 / _2x1 | Fertigteilsturz: Poren, Moertelfugen, Rostpunkte mit Fahnen; beschaedigt: Ausbrueche unten, ein Stab |
| ls_block_sturz_stahlbeton_1x1 / _2x1 | Schalungsscan, Spannstellen mit Rostfahnen, Tropfnut; beschaedigt: Bewehrung und Buegel frei |

- Mass wie p25/p46: Block w x 1 x 1 m, sitzt direkt ueber dem Fensterblock; oberhalb der 0,25 m liegt der Laibungs-Slot (Nachbar-Wandmaterial), innen Innenputz. Die vorhandenen `ls_block_sturz_<w>x1` bleiben.
- Texturen: ambientCG Bricks097, Poly Haven concrete_wall_006 / concrete_layers_02 (alle CC0, schon im Projekt), Alterung selbst gerechnet.
- Dreiecke 170 bis 654; Materialien 3 bis 5 je Block. `vorab_pruefung.py`: 0 Fehler, 6 Hinweise (Zustaende).
- Offen: Rostfahnen bleiben auf dem Sturz selbst, nichts laeuft in die Fensterzelle darunter (dafuer waere ein Decal wie `ls_fahnen` noetig). Klinkersteine wirken noch plattenartig. Auflager ueber die Oeffnung hinaus gibt es nicht. Nichts in Godot geprueft.

## Formvorlagen Treppe und Lueftungsgitter: Vorschlag (17.12., Master v19 Kap. 04d/13d) – nichts gebaut

Aus `F:\blenderkit\top100` (nur gelesen, `--factory-startup --disable-autoexec`, Lizenz laut `_liste_lizenz.csv`). Bild `bilder_prio_a/treppe_vorlage.jpg` (Blender-Vorschau, **kein Spielbild**).

| Vorlage | Lizenz | Masse | Nutzung |
|---|---|---|---|
| Stairs (Photoscanned), Nik Kottmann | cc_zero | 1,29 x 4,24 x 2,53 m, Steigung etwa 17/28 | Formvorlage; 62.735 Flaechen, als Block viel zu schwer, Graffiti nicht uebernehmen |
| Air vent from old house 3D Scanned | **royalty_free** | 0,90 x 0,87 x 0,06 m | **nicht ins Repo** (weder Netz noch Textur noch Bild), nur die Idee "Ziergitter" |

Ein cc_zero-Lueftungsgitter gibt es in der Liste nicht.

**Vorschlag 1 – Familie `ls_block_treppe_massiv_<beton|stahlbeton|stein>`:** Massivtreppe mit seitlicher Wange und schraeger Unterseite (das Merkmal der Vorlage), 1 m breit, im Block-Raster.
- Formen: Lauf 1:1 (4 Stufen 25/25, Haus innen, Regel "gerader Lauf 1:1"), Lauf 1:2 (2 Stufen 25/50 wie `trf_2`, aussen), Antritt, Austritt, Podest, Wange links/rechts.
- 4 bis 5 Varianten (Kantenbruch, Laub und Schmutz in den Ecken, Feuchte mit Moos, Handlaufrest, abgetretene Kanten), 3 Zustaende. Richtwert hoechstens 500 Dreiecke je Block.
- Vorher klaeren: Kollision als Rampe oder Stufen, und Abgrenzung zu `trf_2_*` und `ls_block_stahltreppe_industrie`.

**Vorschlag 2 – Familie `ls_block_lueftungsgitter_wand`:** flacher Einsatz (rund 4 cm) buendig in der Wandflaeche, Gitter 0,5 x 0,5 m, Lage unten oder oben in der Zelle, Laibung im Nachbar-Wandmaterial.
- Varianten (eigene Geometrie): Guss-Ziergitter, Lamellen, Lochblech, rundes Gitter, Gitter mit fehlender Klappe. 3 Zustaende (Rostfahne darunter, verbogen, herausgebrochen).
- Kein Ersatz fuer `lueftung_*` (Kanaele) und `luke_gitterrost` (Boden).

## Sturz Klinker, Runde 2: echte Einzelsteine und Auflager (17.12., Master v19 Kap. 04d/13d)

Weiter nur Muster, **nicht im Spielindex**, keine Note. Bild `bilder_prio_a/sturz_klinker.jpg` (Blender, Klinkerwand aus den Spielmodellen ohne Welt-Shader, **kein Spielbild**).
- 13 Grenadiere je Meter als Einzelsteine: Fuge 10 mm breit, 12 mm tief, Fase 5 mm, unebene Front, abgestossene Ecken. Farbe aus `steinpool_cc0.json` (Pool der Wand, ohne die dunklen), 6 bis 24 % dunkler.
- Ausblühungen nur noch als wenige schmale Läufer unter den Stossfugen (ab verwittert), keine runden Flecken mehr.
- Stahlwinkel nur als 6 mm Vorderkante mit 25 mm Schenkel; Untersicht zeigt die Unterseiten der Steine und der zweiten Steinreihe.
- Auflager 15,4 cm (2 Steine): da das Fenster die ganze Zelle füllt, liegt es in **eigenen Nachbarblöcken** `ls_block_sturz_klinker_auflager_links|rechts|beide_1x1` (je 3 Zustände). Sie ersetzen den Wandblock neben dem Sturz; der Rest ist Laibungs-Slot (Nachbar-Wandmaterial). So bleibt alles in der Zelle. Die POI-Bauer bzw. der Generator müssten sie setzen.
- Beschädigt: ein Stein schräg weggebrochen mit hellem Scherben, zwei verrutscht, Winkel hängt 9 mm durch.
- Dreiecke: 1x1 1622 (vorher 654), 2x1 3194, Auflager 310 bis 600. `vorab_pruefung.py`: 0 Fehler, 9 Hinweise (Zustände).
- Offen: Die Ausblühungen sind in der Vorschau sehr zurückhaltend; Dreieckszahl vor dem Ausrollen prüfen (LOD); alte, nicht mehr benutzte Texturen liegen noch in `sturz_muster_glb/tex` (nicht gelöscht). Nichts in Godot geprüft.

## Innenputz: Dose ohne Aderenden, kleine Abplatzer (17.12., Master v19 Kap. 04d/13d)

Lord zum Nahbild: unklar, was im Loch steckt. Die Aderenden-Striche und die leere Dose sind entfernt; jede Dose zeigt jetzt denselben schlichten Einsatz (Kunststoffrand, Tragring, grauer Einsatz, zwei Schlitzschrauben, zwei Stiftlöcher). Der gerade Einschnitt links im Putzhof (Naht der Winkelberechnung) ist behoben. Kleine Abplatzer: mehr und kleiner (Zelle 40 -> 27 cm, Radius 1 bis 5,5 cm -> 0,6 bis 3 cm).
Bild `bilder_prio_a/innenputz.jpg` (numpy-Nachbau und Blender, unten sehr nah nur Farbe; **kein Spielbild**, keine Note). Shader nie von Godot übersetzt; C# unverändert.

## Beton-/Stahlbetonsturz, Runde 2: heller Bruch mit Kies und Bewehrung (17.12., Master v19 Kap. 04d/13d)

Weiter nur Muster, **nicht im Spielindex**, keine Note. Bild `bilder_prio_a/sturz_beton.jpg` (Blender, **kein Spielbild**).
- Abplatzer: statt dunkler Klumpen eine kurze Abrisslippe und ein nach vorn gewandter, heller Bruchgrund (eigene Textur mit Kieskörnern und Poren) plus kleine vorstehende Körner.
- Stahlbeton beschädigt: zwei gerippte, durchgehend rostige Stäbe und Bügel im grossen, ein Stab im zweiten Ausbruch. Beton-Fertigteil: ein dünner rostiger Draht.
- Untersicht heller und ruhiger (weniger Fleckenmuster). Regenläufer unverändert.
- Dreiecke: Beton 205 bis 642, Stahlbeton 210 bis 1138 (vorher 170 bis 532). `vorab_pruefung.py`: 0 Fehler.
- Offen: Die Untersicht wirkt in der Vorschau weiter dunkel und fleckig; Ausbrüche aus 5 m nur beim beschädigten Zustand deutlich. Nichts in Godot geprüft.

## Dünne Wandsets Holz/Wellblech: Fußabschluss am Sockelblock (17.12., Master v19 Kap. 04d/13d)

Weiter nur Muster, **nicht im Spielindex**, keine Note. Bild `bilder_prio_a/wandset_sockel.jpg` (alt neben neu, Blender ohne Spiel-Shader, **kein Spielbild**).
- Holz: dunkler Schwellbalken mit Tropfleiste über dem Betonsockel, Bretter beginnen darüber.
- Wellblech: Fussblech mit vorstehender Tropfkante.
- Sockel und Abschluss: feuchter Rand, Erdspritzer und Kruste am Fuss (in der Textur, eigene Rechnung).
- Geändert sind nur die Sockel-GLBs; Ende und Giebel rechts teilen den Atlas und wurden mitgeschrieben (gleiche Geometrie). `vorab_pruefung.py`: 0 Fehler, 30 Hinweise (vorher 29, neu: eine Texeldichte 197).
- Offen: Der Abschluss sitzt am Sockelblock; `voll` direkt auf dem Boden (ohne Sockelblock) hat weiter keine Schwelle. Spritzer reichen nicht auf Bretter/Blech darüber. Nichts in Godot geprüft.

## Massivtreppe Beton: MUSTER (17.12., Master v19 Kap. 04d/13d)

Nur Muster, **nicht im Spielindex, nicht ausgerollt**, keine Note. Generator `tools/blockbau/p53_treppe_muster.py` (+ `_tafel.py`), GLBs `bilder_prio_a/treppe_muster_glb/`, Bild `bilder_prio_a/treppe_muster.jpg` (Blender, **kein Spielbild**).
- Mass: 1 Block hoch auf 1 Block Länge (MASSSTAB), **5 Stufen 20/20** je Block (Regel 3 bis 6; Schrittmass 60 cm).
- Formen: `ls_block_treppe_massiv_beton_1x1` (schräge Untersicht wie die cc_zero-Vorlage, nur Form), `_sockel` (bis zum Boden massiv, für den untersten Block), `_kante` (mit Rutschkante). Je heil, verwittert, beschädigt.
- Gebraucht: Kantenfase in der Gehspur grösser, blanke Kante, Schmutz in den Ecken; verwittert: Moos, Splitt, Risse; beschädigt: ausgebrochene Stufenkanten mit hellem Bruch und rostigem Stab.
- Kollision: 5 Stufenkästen. Texturen: Poly Haven concrete_wall_006 (CC0), Rest selbst gerechnet.
- Dreiecke: heil 771 (Rutschkante 1191), beschädigt 2295 bis 2715. Richtwert 500 aus dem Vorschlag nicht erreicht. `vorab_pruefung.py`: 0 Fehler, 3 Hinweise (Zustände).
- Offen: An jedem Blockstoss der freien Untersicht bleibt eine kleine Stufe (20 cm flach, damit nichts aus der Zelle ragt). Keine Wange, kein Geländer. Ob der unterste Block immer die Sockelform bekommt, müsste der Generator regeln. Abgrenzung zu `trf_2_*` offen. Nichts in Godot geprüft.

## Vorbereitung Varianten: Sturz und Massivtreppe (17.12.) – nur Plan, nichts gebaut

Erst nach Spielbild-Note des Musters; je Familie 4 bis 5 Varianten und 3 Zustände.
- **Sturz Klinker:** v2 überbrannte Steine in der Mitte, v3 Fugen ausgewaschen, v4 ein ersetzter heller Stein, v5 Moos auf der Oberkante. Parameter: Saat in `klinker_atlas`/`stein` um `var` erweitern. Auflagerblöcke je Variante nicht nötig.
- **Sturz Beton/Stahlbeton:** v2 Kantenabbruch an anderer Stelle, v3 Anfahrschaden unten, v4 alter Anstrichrest, v5 Flickmörtel (`ausbrueche`/`beton_bild` mit `var`).
- **Treppe:** v2 andere Bruchlagen, v3 Laub in den Ecken, v4 Feuchte mit Moos, v5 Reste eines Farbstreifens auf der Kante. Vorher klären: Material Stahlbeton/Stein und Dreieckszahl.

## Klinkersturz ohne Auflagerblöcke (17.12., Master v19 Kap. 04d/13d)

Entscheidung des Koordinators: keine Zusatz- oder Nachbarblöcke fürs Auflager. Die neun `..._auflager_links|rechts|beide_1x1`-GLBs und ihre sieben nur dort benutzten Texturen sind entfernt (erzeugte Dateien, in der Git-Historie bis fcf38ae40 vorhanden). Der Sturz bleibt im Zellraster; die Stirnseiten sind jetzt geschlossen (Mörtel bis zur Hintermauerung, Deckel am Stahlwinkel). Ersetzt die Auflager-Punkte unter "Sturz Klinker, Runde 2". Bild `bilder_prio_a/sturz_klinker.jpg` (Blender, **kein Spielbild**, keine Note). 1x1 1630 Dreiecke. `vorab_pruefung.py` (Sturz-Ordner): 0 Fehler, 6 Hinweise.

## Beton-/Stahlbetonsturz: Untersicht ohne Fleckenbild (17.12., Master v19 Kap. 04d/13d)

`p52_sturz_muster.py`: die Untersicht nimmt denselben Scan wie die Front, Scanflecken um ein Viertel beruhigt, Helligkeit an die Front angeglichen, nur noch leichter Staub und ein schmaler, schwacher Tropfrand; Rost/Salz und Relief zurückgenommen. Die ORM-AO war und bleibt 1 (die frühere Abdunkelung steckte im Albedo). Bild `bilder_prio_a/sturz_beton.jpg` ALT/NEU (Blender, **kein Spielbild**, Untersichten im Bild gleich stark aufgehellt), keine Note. Die Untersicht bleibt durch die Beleuchtung dunkler als die Front. 8 GLBs, 16 neue Texturen; die alten, nicht mehr benutzten Texturen liegen noch in `sturz_muster_glb/tex` (nicht gelöscht). `vorab_pruefung.py`: 0 Fehler, 6 Hinweise.

## Massivtreppe: höchstens 1200 Dreiecke, Variante massiv (17.12., Master v19 Kap. 04d/13d)

Weiter nur Muster, **nicht im Spielindex**, keine Note. `p53_treppe_muster.py`; Bild `bilder_prio_a/treppe_muster.jpg` ALT/NEU (Blender, **kein Spielbild**).
- Dreiecke je Block: heil 771/1191 (Rutschkante) und beschädigt 2295 bis 2715 -> 272 bis 480. Der Generator bricht über 1200 ab.
- Weg: Spalten nur noch in der Stufe mit Ausbruch; Splitt, Bruchkorn, kleine Abplatzer (unter 3 cm Tiefe), Riffel und Schrauben der Rutschkante in Albedo/Normalmap gebacken (selbst gerechnet, Scan concrete_wall_006 CC0); ein Bewehrungsstab statt Netz; keine Bodenfläche bei sockel/massiv. Grosse Ausbrüche bleiben flache Geometrie, damit die Kante im Umriss bricht.
- Neu `ls_block_treppe_massiv_beton_massiv_1x1` (3 Zustände): Vollkörper bis Boden, Wangenseiten und Rücken mit Schalungsbild (Bretter im Stufenmass, Grate, Tafelstoss, Ankerlöcher mit Rostfahnen).
- Stufenraster unverändert: 1 Block hoch auf 1 Block Länge, 5 Stufen 20/20 (MASSSTAB: 3 bis 6).
- `vorab_pruefung.py`: 0 Fehler, 4 Hinweise (Zustände). Nichts in Godot geprüft.
- Offen: die grossen Ausbrüche lesen sich in der Vorschau noch flach; das Schalungsbild wirkt unten körnig; `massiv` und `sockel` unterscheiden sich nur in Seiten und Rücken (ob beide gebraucht werden, ist offen). Alte, nicht mehr benutzte Texturen liegen noch in `treppe_muster_glb/tex`.

## Dünne Wandsets, Sockelblock: Spritzzone und Fuss deutlicher (17.12., Master v19 Kap. 04d/13d)

Weiter nur Muster, **nicht im Spielindex**, keine Note. `p47_wandset_duenn_muster.py`; Bild `bilder_prio_a/wandset_sockel.jpg` ALT/NEU (Blender ohne Spiel-Shader, **kein Spielbild**).
- Sockelbeton und Schwelle (0 bis 29 cm): nach unten deutlich dunkler, nasse Flecken, heller Trockenrand; am Boden eine dunkle Schmutzkante mit Krümeln (nur Textur).
- Holz: eigene Geometrie als vergraute, unten aufgequollene Brettkante (bis etwa 34 cm) mit Hirnholzrissen und Grün.
- Wellblech: Rostfuss auf der Welle (bis etwa 34 cm), oben in Zink auslaufend, kleine Durchrostungen.
- Beide Teile tragen die Sockel-Klasse (AO 0,7), damit `wandduenn.gdshader` ihr Bild nimmt und nicht durch das Weltmuster ersetzt. In Godot nicht geprüft.
- Ende und Giebel rechts teilen den Atlas und wurden mitgeschrieben (Geometrie gleich). `vorab_pruefung.py`: 0 Fehler, 31 Hinweise (vorher 30, die zusätzliche nicht einzeln geprüft).
- Offen: die Brettkante liest sich noch als aufgesetzter Streifen; `voll` direkt auf dem Boden hat weiter keinen Fussabschluss. Alte, nicht mehr benutzte Texturen liegen noch in `wandset_muster_glb/tex`.

## Jobliste Variantenausrollung Prio A (17.12., Master v19 Kap. 04d/13d) – nur vorbereitet, NICHT ausgerollt, nicht im Index

Mengen je Familie und Summe (GLB): `JOBLISTE_PRIO_A.md` (17.12.).

Gilt statt der beiden "Vorbereitung Varianten"-Pläne weiter oben (diese bleiben als Detail zu den Parametern). Start je Job erst, wenn das Muster nach **Spielbild** eine Note hat. Ziel je Familie: 4 bis 5 Varianten, 3 Zustände, alle nötigen Lagen. Liefern über eigene Zugangsliste, nie direkt in `neue_bloecke.json`.

| Job | Familie (Generator) | Zu bauen | Varianten | Zustände / Lagen | Vorher klären |
|---|---|---|---|---|---|
| V1 | Fenster PVC und Holz Sprossen 1x1 (`p46`) | v3 Rollo, v4 Folie/Zeitung, v5 Gitterrest; Holz zusätzlich v2 | 5 | vorhandene Fenster-Zustände (Parameter `zust` fehlt noch); Lagen mitte/vorn/hinten/bündig, auch für braun und anthrazit | Flächen und Texturfläche je Variante, gemeinsame Atlanten |
| V2 | Dünne Wandsets Holz/Wellblech (`p47`) | Zustände und Lagen für die vorhandenen Varianten; Sockel-Varianten v2 bis v4 (Brettkante/Rostfuss anders) | vorhanden (4 ruhig, 3 bis 4 selten) | verwittert/beschädigt/zerstört für v2 bis v4; Lagen nur v1 | ob eigene Zustands-GLBs je Variante im Spiel überhaupt anders aussehen (Weltshader) |
| V3 | Beton/Stahlbeton (`p49`, `p50`) | `beton_voll` beschädigt v2 bis v4; dazu heil/verwittert unter derselben ID | 4 | 3; keine Lagen | Zufallswahl oder Setzen durch den POI-Bau; ob Stahlbeton beschädigt gebraucht wird |
| V4 | Sturz Klinker 1x1/2x1 (`p52`) | v2 überbrannte Steine, v3 ausgewaschene Fugen, v4 Ersatzstein, v5 Moos | 5 | 3 (2x1 heute nur heil) | Dreiecke 1630 (1x1) und LOD; keine Auflagerblöcke |
| V5 | Sturz Beton und Stahlbeton 1x1/2x1 (`p52`) | v2 Abbruch an anderer Stelle, v3 Anfahrschaden, v4 Anstrichrest, v5 Flickmörtel | je 5 | 3 (2x1 heute nur heil) | Lagen passend zum Fenster nötig? |
| V6 | Massivtreppe Beton: lauf, sockel, kante, massiv (`p53`) | v2 andere Bruchlagen, v3 Laub, v4 Feuchte/Moos, v5 Farbstreifen | 5 | 3 | ob `sockel` neben `massiv` bleibt; Stahlbeton/Stein; Abgrenzung zu `trf_2_*`; Austritt/Podest fehlen noch |

Gemeinsam je Job: Saat bzw. `var` in Name und Zufall aufnehmen (Grundvariante bleibt byte-gleich), Texturen im Familienordner `tex/` teilen, `vorab_pruefung.py` 0 Fehler, Vorschau ALT/NEU, danach Godot-Import und Spielbild.

## Nachbesserung Holz-/Blechfuss und Treppenausbrueche (17.12., Master v19 Kap. 04d/13d)

Nur Muster, **nicht ausgerollt**, keine Note, kein Spielbild (Blender-Vorschauen).

| Punkt | Jetzt | Bild |
|---|---|---|
| Holz: Striche über der Brettkante | entfernt; unterste Kante 3–5 cm vergraut und dunkler in ungleich langen Faserstücken, unten ausgefranst; Blech-Tropfleiste beim Holz weg | `bilder_prio_a/wandset_sockel.jpg` |
| Blech: gerader orangener Rostfuß | Umriss 2–15 cm als Geometrie, Läufer in den Wellentälern, einzelne Flecken; Farbe und Flecken aus `rusty_metal_02` (CC0) mit `rost_ton` 0,6 | ebenda |
| Treppe: große Ausbrüche flach | je Ausbruch eigenes Bild mit heller Matrix, Kies, Mulde in der Normalmap und Schlagschatten; Mitte 0,85 statt 0,62 tief; 446–480 Dreiecke | `bilder_prio_a/treppe_bruch.jpg` |

`vorab_pruefung.py`: 0 Fehler (Wandsets 31, Treppe siehe Lauf). Im Spiel nicht geprüft: Der Wandset-Shader färbt Brett und Blech nach Weltposition, der Fuß behält die Bildfarben; wie das zusammenpasst, ist offen. `treppe_muster.jpg` zeigt noch den Stand davor. Die früheren Bruch- und Atlas-Texturen liegen noch unbenutzt in `tex/`.

## Wand-Lueftungsgitter 1x1: MUSTER (17.12., Master v19 Kap. 04d/13d)

Nur Muster, **nicht im Spielindex, nicht ausgerollt**, keine Note. Generator `tools/blockbau/p54_gitter_muster.py` (+ `_tafel.py`), GLBs `bilder_prio_a/gitter_muster_glb/`, Bild `bilder_prio_a/gitter_muster.jpg` (Blender, **kein Spielbild**).
Eigene Geometrie; die royalty_free-Vorlage aus BlenderKit wurde dafuer weder geoeffnet noch nachmodelliert. Texturen: ambientCG Metal009/Metal063/Metal064/Plaster001, Poly Haven rusty_metal_02 (CC0, lokal vorhanden), nichts neu geladen.

- IDs `ls_block_lueftungsgitter_wand_<alu|verzinkt|lackiert>_1x1[_vorn|_mitte|_hinten][_verwittert|_beschaedigt|_zerstoert]` (neu; `ls_block_lueftungsklappe_wand_1x1` bleibt).
- Aufbau: Rahmen mit Wulst und 8 Kreuzschlitzschrauben, 12 Lamellen (etwa 50 Grad, Tropfnase, ueberlappen: kein gerader Durchblick), Zarge 7 cm, Vogelschutzdraht, Innenfutter wie beim Fensterblock. Rahmen fuellt die Zelle.
- Lagen (Vorderkante): ohne Suffix 0,50, _vorn 0,42, _mitte 0,02, _hinten -0,40 (wie duenne Wandsets). Lagen nur fuer heil.
- Zustaende: verwittert (Staub, Laeufer, Rost bzw. Weissoxid, Halme und Laub), beschaedigt (eine Lamelle aus dem Sitz, haengt durch; Delle, eine Schraube fehlt), zerstoert (Rahmenecke eingeschlagen, Draht gerissen, Lamellen haengen bzw. liegen in der Zelle; Kollision nur Rahmen).
- 21 GLB, 2 Materialien je Block (Gitter-Atlas, Innenputz). Dreiecke heil 1180, verwittert 1404, beschaedigt etwa 2500, zerstoert etwa 4900. `vorab_pruefung.py`: 0 Fehler, 0 Hinweise.
- Offen: nichts in Godot geprueft (Import, Mipmaps der duennen Draehte, Kollision). Kein Echtfoto, kein 7-Days-Vergleich. Keine Rostfahne in die Zelle darunter (waere ein Decal). Hinter duennen Wandsets staende das Innenfutter als Kasten in den Raum (gleiche Regel wie beim Fenster). Verbogene und haengende Lamellen sind von nahem facettiert.

## Fenster-Muster 2x1 und 2x2 (17.12., Master v19 Kap. 04d/13d)

Nur Muster aus `p46` (Aufruf `p46_fenster_muster.py <ordner> gross`), **nicht im Spielindex, nicht ausgerollt**, keine Note. PVC zweiflügelig und Holz zweiflügelig mit Sprossen, heil, weiss; 2x1 in vier Lagen, 2x2 in drei Lagen (wie heute ohne bündige Lage). Sohlbank, Laibungs-Slot, Innenfutter und Charakter wie beim 1x1; neu nur eine Deckleiste mit stehender Maserung auf dem Setzholz. Die 1x1-Muster bleiben byte-gleich. Bild `bilder_prio_a/fenster_gross_muster.jpg` (Blender, **kein Spielbild**), GLBs in `bilder_prio_a/fenster_muster_glb/`.
- 1106 bis 1388 Dreiecke, 8 bis 10 Flächen (Zeichenaufrufe) je Block. `vorab_pruefung.py`: 0 Fehler, 19 Hinweise (schwenkraum_m, nur heil).
- Offen: nichts in Godot geprüft (auch nicht, wo die Schmutzfahnen-Decals bei 2 m Breite sitzen). 2x2 hat wie der Bestand keinen Kämpfer, die Flügel sind 1,85 m hoch. Spinnwebe und Eckschmutz sind gleich gross wie beim 1x1 und fallen auf der grossen Fläche wenig auf.

## Stahlbeton verwittert / beschädigt mit sichtbarer Bewehrung: MUSTER (17.12., Master v19 Kap. 04d/13d)

Nur Muster, **nicht im Spielindex, nicht ausgerollt**, keine Note. Generator `tools/blockbau/p56_stahlbeton_bruch_muster.py` (+ `p56_tafel.py`), GLBs `bilder_prio_a/stahlbeton_muster_glb/`, Bild `bilder_prio_a/stahlbeton_bruch.jpg` (Blender, **kein Spielbild**).
- Ausgang ist der Spielblock `ls_block_wandset_stahlbeton_voll_1x1` (Masse, Kollision, Shader-Materialnamen); Bruchgrund, Stabrost und Risse sind Verweise auf vorhandene Texturen, neu ist nur eine kleine Rostfahne.
- Verwittert: schmale Abplatzung längs eines rostenden Stabs und eine kleine zweite. Beschädigt: grosser Ausbruch mit Matte aus gerippten Stäben, ein Stab gerissen und herausgebogen, zweiter kleiner Ausbruch, Körner, Haarrisse.
- 308 -> 1396 / 3655 Dreiecke, 9 Flächen je Block. `vorab_pruefung.py`: 0 Fehler, 4 Hinweise.
- Offen: nichts in Godot geprüft (insbesondere ob der Stahlbeton-Shader die neuen Flächen mit UV2 wie erwartet zeichnet). Die Flächenalterung fehlt in der Vorschau, die heile Wand sieht darum zu sauber aus. Bruchwände wirken gestreift und facettiert. Keine Rückseiten- oder Kantenschäden, kein `zerstoert`.
- Nachbesserung Rostfahnen: mehrere Läufer 22 bis 35 cm, braun (nicht orange), Kern deckend, Tropfennasen; Oberkante folgt spaltenweise dem Bruchrand. Der Ausbruch bei `verwittert` sitzt dafür 7 cm höher. Bild `bilder_prio_a/stahlbeton_rost.jpg` ALT/NEU (Blender, kein Spielbild); `stahlbeton_bruch.jpg` zeigt noch den Stand davor. Offen: Die Läufer sind unter sich ähnlich (eine Textur).

## Dachrinnen-System: Fallrohr-Bogen, Rohrschelle, Standrohr: MUSTER (17.12., Master v19 Kap. 04d/13d)

Nur Muster, **nicht im Spielindex, nicht ausgerollt**, keine Note. Generator `tools/blockbau/p57_fallrohr_system_muster.py` (+ `p57_texturen_verweisen.py`, `p57_tafel.py`), GLBs `bilder_prio_a/rinne_muster_glb/`, Bild `bilder_prio_a/rinne_system.jpg` (Blender, **kein Spielbild**). Zink, Rohrmass und Anschlusslagen aus `p41`; 46 gleiche Texturen werden aus dem Spielordner verwiesen.
| ID (ls_block_..._1x1, je 4 Zustände) | Inhalt | Dreiecke heil bis zerstört |
|---|---|---|
| fallrohr_bogen_versatz_vollwand | Etagenbogen: unten x 0,35, oben x -0,05 | 10606 bis 7762 |
| fallrohr_bogen_seitlich_vollwand | 90-Grad-Bogen zur rechten Zellenseite | 4682 bis 2616 |
| fallrohr_schelle_vollwand | zweiteilige Schelle mit Laschen, Stockschraube, Rosette | 6526 bis 4158 |
| fallrohr_standrohr_vollwand | Guss-Standrohr mit Reinigungsdeckel, Übergangskappe, Betonkragen, Kies | 6578 bis 5598 |
- `vorab_pruefung.py`: 0 Fehler, 0 Hinweise.
- Offen: nur Vollwand-Lage (Dünnwand und Vorderzelle fehlen). Der Versatzbogen liegt mit 10606 Dreiecken über dem Richtwert 8000. Der Versatzbogen oben (x -0,05) und der seitliche Austritt haben noch keinen Gegenblock (gerades Rohr an dieser Lage, waagrechtes Rohr). Kragen und Kies sind klein und hell; Standrohr aus der Ferne fast einfarbig. Nichts in Godot geprüft.

## Dünne Wandsets Holz / Wellblech: Halb- und Giebelformen: MUSTER (17.12., Master v19 Kap. 04d/13d)

Nur Muster, **nicht im Spielindex, nicht ausgerollt**, keine Note. Generator `tools/blockbau/p58_wandset_formen_muster.py` (+ `p58_tafel.py`), GLBs `bilder_prio_a/wandset_formen_glb/` (eigener Texturordner; `p47` und seine Muster unverändert), Bild `bilder_prio_a/wandset_formen.jpg` (Blender ohne Spiel-Shader, **kein Spielbild**).
- Neu je Holz und Wellblech: `halb_oben`, `halb_links`, `halb_rechts`, `giebel_oben_links` (y >= x+0,5), `giebel_oben_rechts` (y >= 0,5-x); heil, bündig. Mit `halb_unten`, `giebel_unten_links`, `giebel_unten_rechts` aus `p47` sind oben/unten/links/rechts vollständig. Giebel heißen nach der Ecke mit dem rechten Winkel (bisher `giebel_links` = jetzt `giebel_unten_links`, `giebel_rechts` = `giebel_unten_rechts`; Muster per `git mv` umbenannt, Spielblöcke unberührt).
- Paare zum vollen Block: halb oben+unten, halb links+rechts, `giebel_unten_links`+`giebel_oben_rechts`, `giebel_unten_rechts`+`giebel_oben_links`. Nur `unten_*` trägt die Ortgangleiste, `oben_*` keine; `oben_*` nimmt die Texturvariante des Gegenstücks.
- 168 bis 1252 Dreiecke. `vorab_pruefung.py`: 0 Fehler, 11 Hinweise (10 nur heil, 1 Texeldichte 158 auf einer Stirnseite).
- Offen: Ein einzeln gesetzter `oben_*`-Giebel hat an der Schräge keine Leiste (nur Schnittfläche). Keine Zustände, keine Lagen. Ob `wandduenn.gdshader` die Zuschnitte richtig zeichnet, ist nicht geprüft.

## Fenster 2x1 und 2x2: verwittert und beschädigt: MUSTER (17.12., Master v19 Kap. 04d/13d)

Nur Muster, **nicht im Spielindex, nicht ausgerollt**, keine Note. `p46_fenster_muster.py <ordner> zustand`; 28 GLBs in `bilder_prio_a/fenster_muster_glb/` (Texturen in `tex/`), Bild `bilder_prio_a/fenster_zustaende.jpg` (Blender, **kein Spielbild**). PVC und Holz mit Sprossen, alle Lagen wie bei heil; die heil-Muster bleiben byte-gleich.
- `_verwittert`: Profile vergraut mit Algen, Läufern und Stockflecken (Holz: zusätzliche Lackschollen), blindes Glas, hoher Dreck in den Glasecken, Spinnweben in beiden Ecken, Außenbank angelaufen (nur PVC; beim Holz ist sie das Wandmaterial).
- `_beschaedigt`: wie verwittert, dazu Sprünge in jeder Scheibe (bei 2x2 je zwei Einschläge), Außenbank rechts 5 cm hochgehebelt, Fensterbrett innen links abgesackt. Alles innerhalb der Zellenbreite; Überstand nach außen wie bei heil (Sohlbank 5 cm).
- 1162 bis 4096 Dreiecke. `vorab_pruefung.py` (Fenster-Ordner): 0 Fehler, 106 Hinweise (58 schwenkraum_m, 36 Sohlbank-Überstand, 11 Zustände, 1 Texturquellen-Protokoll).
- Offen: nichts in Godot geprüft. Die Spielzustände heißen bisher `verschmutzt` / `gesprungen`; ob diese Namen statt `verwittert` / `beschaedigt` gelten sollen, ist vor dem Ausrollen zu entscheiden. Die Flügel bleiben auch beschädigt beweglich (das Spiel-`gesprungen` ist heute starr). Die Sprünge wirken hell und gezeichnet. Das Fensterbrett innen ist in der Vorschau nicht zu sehen.

## Fensterfarben per Materialtausch: TEST (17.12., Master v19 Kap. 04d/13d)

Nur Test, **nicht im Spielindex, nicht ausgerollt**, am Lader nichts geändert. `tools/blockbau/p59_fenster_farbtausch_test.py`; GLBs `bilder_prio_a/fenster_farbtausch_glb/` (PVC einflügelig 1x1: weiß, braun, anthrazit), Bild `bilder_prio_a/fenster_farbtausch.jpg` (Blender, **kein Spielbild**, Dämpfung 0,74 nachgestellt). Getauscht sieht dort praktisch gleich aus wie bisher gebacken.

Weg: Profil als eigenes Material außerhalb des Atlas (liegend und stehend zusammen), Farbe = `baseColorFactor` im glTF. Alle drei GLBs verweisen auf dieselben 15 Texturen; je Farbe wird nur der JSON-Teil geändert, nichts neu gebacken.

Spiel-Lader (nur im Code gelesen, nicht in Godot gelaufen):
- **Farbe je GLB** sollte ohne Änderung gehen: `WandsetStein.PvcProfil` dupliziert das Material und multipliziert dessen `AlbedoColor` mit 0,74, der Faktor bleibt also erhalten. **Bedingung:** je Farbe ein eigener Materialname (`ls_pvcprofil_..._braun`), denn der Zwischenspeicher `_profil` geht nach Namen; sonst gewinnt die zuerst geladene Farbe.
- **Ein echter Tausch beim Setzen** (eine GLB, Farbe per ID) geht heute **nicht**: `DekoModelle` liest aus `neue_bloecke.json` nur `pfad` und `masse_m`, `Anwenden` kennt keine Farbe. Nötig wären ein Feld `farbe` je ID, die Weitergabe in `Place`/`PlaceId` und eine Funktion, die das Profilmaterial mit `AlbedoColor` dupliziert (Zwischenspeicher nach Name und Farbe). Nur nach Rücksprache.

Grenzen: Der Faktor kann nur abdunkeln (Grundtextur = hellste Farbe) und färbt Schmutz im Profil mit. Beim Holzfenster ist auch der Kitt farbig und müsste ebenso aus dem Atlas. Das eigene Material kostet je Knoten eine Fläche mehr (hier 6 auf 8); dafür 83 statt 369 KB je GLB, die Texturen (etwa 0,3 MB) liegen einmal in `tex/`.

## Nachbesserung Glasspruenge beschaedigt (17.12., Master v19 Kap. 04d/13d)
Muster, **nicht ausgerollt**, keine Note. Bild `bilder_prio_a/fenster_spruenge.jpg` (Blender-Vorschau, **kein Spielbild**); ersetzt die Spruenge in `fenster_zustaende.jpg`.
- Je Scheibe ein Einschlag mit Splitterstern (55 bis 75 Bruchstuecke mit gekippten Normalen), duenne Radialrisse (3 auf 1,2 mm) als Baender mit Normal-Versatz, wenige Querbrueche.
- Ein Material `ls_glasriss`: dunkel, glatt, halb durchsichtig (Alpha 0,55), nicht im Atlas. Statt heller Linien: im Durchblick kaum, im Gegenlicht und im Spiegelglanz sichtbar.
- Nur die 14 `_beschaedigt`-Muster neu; heil und verwittert bleiben byte-gleich. `p22` (`_gesprungen`) unveraendert.
- Pruefung: `vorab_pruefung.py` auf `fenster_muster_glb/` 0 Fehler, 106 Hinweise.
- Offen: im Spiel ungeprueft (Sortierung der durchsichtigen Flaeche ueber dem Glas-Shader, Sichtbarkeit ab 5 m).

## Glasvordach: Zugstangen von oben (17.12., Master v19 Kap. 04d/13d)

Muster, **nicht ausgerollt**, nicht im Index, keine Note. Generator `tools/blockbau/p60_glasvordach_muster.py`, GLBs `bilder_prio_a/glasvordach_muster_glb/` (8), Bild `bilder_prio_a/glasvordach_zugstangen.jpg` (**Blender-Vorschau, kein Spielbild**).

Merkmale gegen das Original (`remaster_w14_vordach_gefaelle`, Ecke `welle14`):
- Gleich: ID, Breite 3 m / 1 m, Ausladung, 146 mm Gefälle, drei Scheiben mit Klemmleisten, Wandprofil, Wandplatten, Traufschiene.
- Neu: zwei Zugstangen schräg zur Wand, Wandanker mit zwei Schrauben oben und einer unten, Gabelkopf mit Bolzen an beiden Enden, offenes Spannschloss mit Kontermuttern. Die Streben von unten (p44) entfallen.
- **Abweichung:** Das ganze Dach sitzt 20 cm tiefer in der Zelle, damit die Abhängung darüber Platz hat (Winkel rund 25°, alles unter y = 1,0).
- Weder das Original noch p44 hatten eine Abhängung von oben (nachgesehen: welle14 nur 3 cm lange Stummel unter dem Glas); sie ist nach Auftrag neu entworfen.
- Zustände: verwittert Rost an den Stangen; beschädigt rechtes Spannschloss gerissen; zerstört linke Stange trägt das abgeklappte Feld, rechts Rest am Anker.
- Offen: Zugstangen ohne eigene Kollision; Traufe und Traufschiene wie p44; nichts in Godot geprüft.
- Leistung: rund 2,9k Dreiecke (p44 rund 1,9k). `vorab_pruefung.py` 0 Fehler. p44 bekam nur den Schalter `STUETZEN` (24 p44-GLB danach byte-gleich).

### Glasvordach v2 (18.12., Master v19 Kap. 04d/13d)

Muster neu, **nicht ausgerollt**, kein Spielbild, keine Note. Bild `bilder_prio_a/glasvordach_v2.jpg` (Blender-Vorschau). Generator weiter `p60_glasvordach_muster.py` (v2 ueberschreibt v1).
- Dach wieder auf **Originalhoehe** (v1 hatte alles 20 cm tiefer). Zugstangen liegen flach (rund 8 Grad) ueber dem Glas, von der Zuglasche auf der Vorderflaeche des Wandprofils zum Pfosten auf dem Vorderholm; Stangenstaerke 0,72 x v1.
- AABB y max: Original (bb1 p44, mit Streben) 1,060 / v1 0,997 / **v2 1,015** (Ueberhang 0,015 m, Ziel <= 0,02; Wandprofil oberhalb 1,0 auf ein Viertel gestaucht). y min: Original 0,34 (Streben), v1 0,58, v2 0,78 (heil; beschaedigt 0,66, zerstoert 0,36). x +-1,5 (beschaedigt rechts 1,505), z 0..0,784.
- Glas heller: Deckkraft 0,14 (+0,05 je Stufe) statt 0,20, Albedo klar hell (208,212,212), Schmutz nur in der Maske. Schmutzrand: Band an der Traufe, Seitenholme, Staub an der Wandschiene, dunkle Blattabdruecke. Laub: einzelne Blaetter als flache Geometrie auf dem Glas (heil 5, verwittert 16, beschaedigt 20; zerstoert keine), gehaeuft an der Traufe, nicht auf der Bruchstelle.
- Offen: im Spiel nichts geprueft (Glas-Shader, Sortierung der Blaetter); Blender-Vorschau erzwingt Glasalpha 0,3.

### Beton/Stahlbeton v2 und Holzwand v2 (18.12., Master v19 Kap. 04d/13d)

Muster nacharbeitet, **nicht ausgerollt**, kein Spielbild, keine Note. Bilder `bilder_prio_a/beton_charakter_v2.jpg` und `holz_wiederholung_v2.jpg` (Blender-Vorschau, Wand 5 x 3 m, Vorher = Muster vom 17.12. / Nachher, je aus 5 m und 20 m). Generatoren `p48_beton_muster.py` (Schalter `LS_BETON_ALT=1` = alter Stand) und `p47_wandset_duenn_muster.py`.
- Beton/Stahlbeton: Regenlaeufer unter der Oberkante (dunkle Bahn mit hellem Kalksaum, 4 bis 7 je Block) und unter jedem Ausbruch; Fleckung aus dem CC0-Scan (Poly Haven, anderer Ausschnitt tiefpassgefiltert als Tonflecken); mehr Ankerloecher (Beton _v2 2, _v3 2, _v4 1 statt 0/1/0, echte 3-cm-Trichter); Kantenabplatzer jetzt auch an Vollbloecken; Spritzwassersockel (Nasszone, Moos, Salz) auch an allen Ecken. Spritzwasser an Vollbloecken wurde verworfen (Streifen mitten in der Wand).
- Holz: Brettwahl je Variante versetzt (Brettfolge je Block anders, voll _v1 bis _v4 und _v5 bis _v8 verschieden); Vergrauung nur am Wandfuss (Sockelform Reihen ueber dem Steinsockel, halb_unten, viertel_ul, Fussvariante voll _v4), stufig stark/mild, damit in hohen Waenden kein Streifen je Block entsteht.
- Offen: Wirkung auf 20 m bei Holz klein; Atlas/Materialzahl Holz gestiegen (neue Brett-Materialien lasur_g1/g2); nichts in Godot geprueft; Welt-Shader der Wandsets nicht gegen die neuen Namen getestet.

## Markise: Stoff, Gelenkarme, Zustände (17.12., Master v19 Kap. 04d/13d)

Muster, **nicht ausgerollt**, nicht im Index, keine Note. Generator `tools/blockbau/p61_markise_muster.py`, GLBs `bilder_prio_a/markise_muster_glb/` (12: gerade 2x1, Ecke, Ende; je 4 Zustände), Bild `bilder_prio_a/markise_alt_neu.jpg` (**Blender-Vorschau, kein Spielbild**).

Merkmale gegen das Original (`remaster_w14_markise_stoff`, Ecke/Ende `welle14`):
- Gleich: IDs, Breite (2,04 / 1 m), Ausladung, grauer Kasten mit dunkler Wandschiene und zwei Halterfeldern, Fallstab vorn, Streifen 0,25 m in den alten Farben (graubeige, dunkelrot, oliv, braun), Streifen laufen über Blockgrenzen weiter.
- Stoff: eigene UVs über die ganze Bahn (512 Pixel je Meter), Gewebe aus ambientCG CC0 Carpet016 (im Projekt liegt kein CC0-Markisenstoff), ungleiche Fäden, Ausbleichen nach außen, Wasserränder, Schmutz vorn, Nähte und Saum mit Stichen; verwittert dazu Moos und Stockflecken.
- Falten: als Geometrie (Durchhang je Bahn, Zugfalten zu den Armen, Wellen an der Walze und am Saum) und in der Normal-Map.
- Gelenkarme: Schulterlager, zwei Flachprofile, Ellbogen mit Bolzen zur Mitte ausgestellt, Federzug. Glatter Lack am Kasten statt der gekörnten p44-Fläche. Ecke/Ende: Original hatte eine Treppenstufen-Bahn, hier glatte Bahn wie bei der geraden.
- Zustände: beschädigt mit Rissen (Maske, stehengebliebene Fäden, hängender Zipfel), rechte Seite sackt ab; zerstört mit Fetzen an der Walze, Reststück am schräg hängenden Fallstab, rechter Unterarm lose. Alles zwischen y 0 und dem Original-Umriss.
- Offen: nichts in Godot geprüft (Alpha-Maske, Mipmaps der Fäden und Fransen); Stoff aus der Ferne ruhig, Wasserränder nur nah gut lesbar; keine Animation (wie p44).
- Leistung: heil 2,7k bis 5,6k Dreiecke (p44 1,1k bis 2,4k). Je Block und Zustand eine eigene Stoffbahn, zusammen rund 6 MB. `vorab_pruefung.py` 0 Fehler.

## Vordach Wellblech 3x1: CC0-Scan, Rost an Kanten und Schrauben (17.12., Master v19 Kap. 04d/13d)

Muster, **nicht ausgerollt**, nicht im Index, keine Note. Generator `tools/blockbau/p62_vordach_wellblech_muster.py`, GLBs `bilder_prio_a/wellblechdach_muster_glb/` (4 Zustände), Bild `bilder_prio_a/wellblechdach_alt_neu.jpg` (**Blender-Vorschau, kein Spielbild**).

Merkmale gegen das Original (`remaster_w14_vordach_gefaelle`):
- Gleich: ID, Maße, 146 mm Gefälle, 13 Wellen je m, hellgrau matt verzinkt, U-Rinne mit Wulst, Wandprofil anthrazit, drei Wandplatten.
- Blech: eigene Bahn über das ganze Dach (512 Pixel je Meter) aus Poly Haven CC0 `corrugated_iron_02`, Wellenteilung und Phase auf die Geometrie gebracht; verwittert zusätzlich `worn_corrugated_iron`. Die gefleckte Zinkblume von p44 ist weg.
- Rost (`rusty_corrugated_iron`) an Traufe, Wandkante, Enden, zwei Überlappungsstößen und um die Schrauben mit Abläufern; Staub in den Wellentälern.
- Zustände: beschädigt mit durchgerosteten Löchern (Maske) und verbogener Ecke; zerstört mit abgeklapptem Feld und einer abgerissenen, geknickten Tafel. Alles in der Zelle.
- Offen: Rost ab verwittert kräftig (Geschmack); Rinne bleibt recht glatt; die Stöße sind nur Textur, keine zweite Blechkante; nichts in Godot geprüft.
- Leistung: rund 5,9k Dreiecke (wie p44). `vorab_pruefung.py` 0 Fehler.

### Markise zerstoert v2 (18.12., Master v19 Kap. 04d/13d)

Muster nacharbeitet, **nicht ausgerollt**, kein Spielbild, keine Note. Bild `bilder_prio_a/markise_zerstoert_v2.jpg` (Blender, Kamera schraeg von vorn und von der Seite, unten Vorher). Generator `p61_markise_muster.py`.
- Befund v1: Fallstab war nur am linken Ende gehalten, das rechte Ende hing frei bei y 0,055; Laub lag am Zellenboden in der Luft.
- v2: Fallstab hoeher (rechtes Ende y 0,20) und rechts an einem Stoffband von der Walze gehalten (links Arm, rechts Band; gerade, Ecke, Ende); Laub am Zellenboden entfernt; zerbrochener rechter Arm haengt am Wandhalter. Alles in der Zelle: AABB gerade x +-1,02, y 0,17..0,98, z -0,03..0,608 (v1 y min 0,003); Ecke/Ende x +-0,5, z max 0,608.
- Offen: Band und Lappen ohne Kollision; nichts in Godot geprueft. Heil, verwittert, beschaedigt unveraendert.

### Kiosk-Schiebefenster v2 (18.12., Master v19 Kap. 04d/13d)

Muster nacharbeitet, Lage `mitte`, **nicht ausgerollt**, nicht im Index, kein Spielbild, keine Note. GLB `bilder_prio_a/kiosk_muster_glb/` (4 Zustaende), Bild `bilder_prio_a/kiosk_v2.jpg` (Blender; Kamera wie Lauf 00:30: Azimut 15 Grad, FOV 38, Ziel 0,5/1,5; Zahlteller-Naheinstellung wie bb1_034_teller; unten Vorher aus `bb1/kiosk`). Generator `p40_kiosk_fenster.py`.
- Zahlteller: statt Mulde eine **kleine eigene Theke**: erhabener Edelstahlsockel (3,8 cm), blanker Rand 8 mm, Gummimatte mit 8 Querrillen, Muenzen. Passt in die Zelle (Sockel hinter der Theken-Vorderkante).
- Zustaende: verwittert Rostfahnen auf der Theke, vergilbte Dichtung, Schmutz (wie bisher); beschaedigt Sockelecke rechts abgebrochen (gezackte Bruchkante), Scherben auf der Theke, Schiebefluegel 2,4 Grad schief aus der Schiene; zerstoert rechtes Thekenblech weggerissen und nach unten gebogen, vom Sockel nur Stumpf mit aufgebogenem Rand, Scherben auf der Theke, Fluegel 6 Grad schief und abgesackt (Oberkante auf y 0,998 begrenzt).
- Offen: Fluegelkollision/Clip open-close mit der Schieflage nicht geprueft; nichts in Godot gelaufen; Lagen vorn/hinten nicht neu erzeugt.

## Klinker: Halb-, Viertel- und Kronenformen nach oben/unten/links/rechts (17.12., Master v19 Kap. 04d/13d)

Muster, **nicht ausgerollt**, Index und Spielmodelle unverändert, keine Note. Generator `tools/blockbau/p63_klinker_formen_muster.py`, GLBs `bilder_prio_a/klinker_formen_muster_glb/` (32: 16 Formen, heil und verwittert), Bild `bilder_prio_a/klinker_formen_alt_neu.jpg` (**Blender-Vorschau, kein Spielbild**).

Befund an den heutigen Spielmodellen `halb_*` und `viertel_*`: Alle tragen die Mauerabdeckung in voller Blockbreite, sie schwebt über der leeren Hälfte; die Schnittflächen sind nur Textur ohne Verband.

Merkmale neu gegen das Original:
- Gleich: IDs und Maße der acht Formen, Vorderseite mit denselben Steinfarben, Format und Fugen, Rückseite, Materialnamen (Steinwahl-Shader bleibt anwendbar).
- Senkrechte Schnittkante: gemauerte Stirn im Verband aus Köpfen und Läufern, gegenläufig zur Vorderseite; links ist das Spiegelbild von rechts.
- Waagrechte Schnittkante (oben und unten): Steinreihen, die vordere Reihe fluchtet mit der Frontlage.
- Abdeckung nur noch bei `krone_halb_*` und `krone_viertel_*` (**neue IDs**, je oben/unten/links/rechts), nur über der eigenen Hälfte, Überstand am freien Ende in der Zelle.
- `halb_unten` ohne Abdeckung: als Brüstung dann `krone_halb_unten` setzen. **Das ändert das Aussehen vorhandener Bauten, falls die alte ID dafür benutzt wird; vor dem Ausrollen prüfen.**
- Offen: nur heil und verwittert (beschädigt, zerstört, Varianten v2 bis v4 fehlen); Giebel und `krone_ecke` unverändert; an Schnittflächen, die ein Nachbarblock verdeckt, werden die Steine trotzdem gezeichnet; nichts in Godot geprüft (Steinwahl-Shader auf den Stirn- und Lagersteinen).
- Leistung: höchstens rund 2,2k Dreiecke (heutige `voll_1x1` 3,1k, `halb_links` alt 2,2k, neu 2,2k; `halb_unten` alt 1,6k, neu 1,1k). `vorab_pruefung.py` 0 Fehler, `spalt_pruefung.py` (mit eingebetteten Texturen) 0 Spalten.

## Innenputz: gemalte Elektrik entfernt, Abplatzer mit Tiefe (17.12., Master v19 Kap. 04d/13d)

Lords Urteil: gemalte Dose und Putzspur je Note 2. Beides ist aus Shader, `WandsetStein` und Test vollstaendig entfernt (ersetzt die Abschnitte oben zu Dose/Schlitz). Steckdosen und Schalter kommen als eigene Bauteile.
- Wand = Scan-Grundputz, gestreute Abplatzer, Schmutz/Feuchte. Grosse Abplatzer 16 mm tief mit Mauerwerk und Fugen (Parallaxe, Putzflanke, Kantennormale), kleine 4 mm bis auf den Putzgrund. Gemalte Farbraender durch Relief ersetzt.
- Bild `bilder_prio_a/innenputz.jpg` (Blender, Shaderlogik in numpy nachgerechnet, **kein Spielbild**). `dotnet build -c Debug` 0 Fehler. **Nicht geprueft:** Shader nie von Godot uebersetzt, Tests nicht gelaufen, GPU-Zeit (bis zu 9 Gitterzellen zusaetzlich je Pixel im Ausbruch).

## Steckdosen und Schalter: Familie bei BB1 (17.12., Master v19 Kap. 04d/13d)

An BB3: die Familie liegt bei BB1, bitte keine eigene bauen. Fab, nur lokal. IDs, Masse und Einbau: `PLANER_STECKDOSEN.md`; Generator `tools/blockbau/p64_steckdosen_lokal.py`. Nicht in Godot geprueft.
