# Rock-Crawler (Rohrrahmen-Buggy) – Blender-Skript

Eigenes Design nach Lords Fotos vom 16.12.: ein Rohrrahmen-Buggy mit Alu-Haut, 42-Zoll-Reifen und Beadlock-Felgen. Es gibt keine Marken, keine Logos und keine Schrift.
Alles kommt aus dem Skript: Geometrie, Texturen (Albedo, Normal, ORM, kachelbar per numpy erzeugt), Varianten, LODs, Kollision und GLB.
Das Skript lädt nichts herunter und braucht keine Fremd-Assets.

## Aufruf

```
blender -b -P rock_crawler.py -- --aus I:\LordSurvival\_temp\rock_crawler --render
python rock_crawler.py --aus ./aus --varianten heil,wrack --set reifen_d=1.12 --set federweg=0.40
```

| Option | Bedeutung |
|---|---|
| `--aus <ordner>` | Zielordner |
| `--varianten heil,verwittert,beschaedigt,wrack` | Standard: alle vier |
| `--set name=wert` | Parameter überschreiben (mehrfach) |
| `--render` | Vorschaubilder (Cycles); `--proben 32`, `--hdri <datei.hdr>`, `--ansichten schraeg_vorn,seite,schraeg_hinten,nah_vorderrad` |
| `--textur 1024` | Texturgröße |
| `--nur_blend` | nur .blend, kein GLB |

Wichtige Parameter (alle in `P` oben im Skript): `radstand` 3,00 m, `spur` 1,95 m, `reifen_d` 1,067 m (42"), `reifen_b` 0,37 m, `felge_zoll` 17, `profil_teilung`, `profil_tiefe`, `federweg` 0,34 m, `ausfeder_anteil`, `dachhoehe`, `guertellinie`, `kabine_halb`, Rohrdurchmesser, `biegeradius`, `portalachse` (0/1), `hinterachslenkung` (0/1), `lenkeinschlag`, `karosserie` (alu/weiss), `sitzbezug` (braun/gruen/schwarz), `sitze` (2/4), `masse_leer`.

## Ergebnis je Variante

- `rock_crawler_<variante>.glb`: LOD0 mit 4 konvexen Kollisionshüllen (`-convcolonly`)
- `_lod1.glb` (ohne Nieten und Schweißnähte, rund 45 %), `_lod2.glb` (rund 6 %)
- `rock_crawler_<variante>.blend`
- `rock_crawler_daten.json`: Radpositionen, Radius, Lenkachsen, Federbeinpunkte mit Ruhe-, Block- und Ausfederlänge, Lenkerpunkte, Federrate und Dämpfung (Empfehlung), Masse, Schwerpunkt, Sitze, Lichter, Handpunkte am Lenkrad.

## Varianten

| Variante | Inhalt |
|---|---|
| heil | sauber, keine Eckfarben |
| verwittert | Staub, Schlamm unten (COLOR_0), Kratzer und erster Flugrost |
| beschaedigt | Beulen, Stoßfänger verbogen, ein Scheinwerferglas fehlt, Reifen HL halb platt, Tür hängt |
| wrack | viel Rost und Oxidation, Löcher im Blech, Dach eingedrückt, Haube und Tür rechts fehlen, Tür links offen, Reifen VR platt, Fahrzeug liegt schief, Moos oben, Lichtleiste kaputt |

## Knoten (für den Fahrzeug-Code)

- `Rad_VL/VR/HL/HR`: Ursprung = Radmitte, lokale X-Achse = Drehachse
- `Lenkung_VL/VR` (bei Hinterachslenkung auch `_HL/HR`): Ursprung auf der Lenkachse, lokale Z-Achse = Lenkachse (in Godot Y)
- `Achse_V/H`: Ursprung Achsmitte. Für die Verschränkung um die lokale Y-Achse drehen (Godot −Z), Hub entlang Z (Godot Y)
- `Feder_<rad>_Koerper` (hängt am Fahrgestell, Ursprung oberes Auge), `Feder_<rad>_Kolben` und `Feder_<rad>_Spirale` (hängen an der Achse): Kolben und Körper zielen aufeinander, die Spirale wird entlang ihrer lokalen Z-Achse auf den Abstand skaliert
- `Lenker_<V|H>_<U|O><L|R>`: Ursprung im Rahmenauge, zielt aufs Achsauge (Punkte in der JSON-Datei)
- `Antriebswelle_V/H`: Ursprung am Verteilergetriebe, zielt auf den Achsflansch
- `Lenkrad` (lokale Z-Achse = Säule), `Hand_Lenkrad_L/R`, `Tuer_L/R` (Scharnier vorn, lokale Z-Achse), `Haube`, `Dach`
- Marker: `Sitz_Fahrer`, `Sitz_Beifahrer`, `Kamera_Fahrer`, `Licht_*`
- Leuchtmittel liegen im eigenen Objekt `Lichter_Leuchtmittel` (Emission), damit sie sich schalten lassen.

Koordinaten in Blender: +Y vorn, +Z oben. In Godot: vorn −Z, oben +Y.

## Prüfung

`python3 rock_crawler_pruefung.py <ordner>` prüft Pflichtknoten, Raddrehpunkte gegen die JSON-Datei (≤ 5 mm), vollständige PBR-Texturen und JPEG-Metadaten.
