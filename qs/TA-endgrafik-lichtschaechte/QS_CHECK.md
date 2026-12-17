# QS_CHECK Endgrafik Lichtschächte (TA, 15.12.2026)

Branch `claude/endgrafik-lichtschaechte`, Basis main ed82c23, ein Commit. Anlass: Lord 15.12. „godrays und physikal lightning“ (Fab-Lichtpakete KATSU God Rays / Pterosoft Illuminate sind nur Unreal → Godot-Weg über den vorhandenen Volumennebel).

## Z Master-Abgleich
| Funktion | Kapitel | Zitat |
|---|---|---|
| Sonne streut bei tiefem Stand und klarem Himmel stärker in den Volumennebel (Strahlen durch Baum-/Hausschatten) | 04a „Optik-Ziele R1–R8“, R2 | „Volumenstrahlen bei tiefer Sonne.“ |
| Mittags, bei Bedeckung und nachts neutral (keine Fernsicht-Trübung) | 04a R2 | „Dunst in der Ferne, Hügel und Hochhäuser heller und blauer“ (Fernsicht bleibt) |
| Abschaltbar, kein eigener Pass | 13 GPU | „Schatten, Partikel, Reflexionen und volumetrischen Nebel nach gemessener GPU-Zeit skalieren.“ |
| Schrift/Logos | – | keine |

## Quellenprüfung (Lord-Regel 15.12. 18:16)
Geprüft: Fab-Datenbank (KATSU God Rays, Pterosoft Illuminate = nur Unreal-Blueprints/Materialien, nicht übertragbar), HDRI-Starterpaket (nur Himmelsbilder, keine Strahlen), BlenderKit (Offline-Renderszenen, nichts für Echtzeit), 7-Days-Daten in I:\7 Days Mods (XML-Konfiguration, keine Lichttechnik übertragbar). Grund für den Eigenbau: Godot hat den Volumennebel schon an, zwei Zahlen reichen; jede fremde Lösung wäre ein zusätzlicher Pass mit Kosten.

## Änderung
- `Endgrafik.Lichtschacht(sunLow, day, cloud)` → (Volumenenergie der Sonne 1…4, Zusatzdichte 0…0,006), weicher Übergang (smoothstep).
- `EnvController`: setzt `Sun.LightVolumetricFogEnergy` und addiert die Dichte; `LS_AUS=lichtschaechte` = alter Stand.

## Spielnachweis (Prüfliste W, Lord 15.12. 19:24)
- Befund R1 (PC 15.12., 2e6d425): wald_innen_morgen an/aus nur hellerer Dunst um die Sonne, keine Strahlen (Wirkung 3/10). Ursache: flacher Entfernungs-/Höhennebel wirft keine Schatten und überdeckt die Strahlen im Volumennebel.
- R2 (c7609e8): bei tiefer klarer Sonne flacher Nebel × 0,3, die Menge in den Volumennebel verlegt (Schatten von Stämmen/Kronen schneiden Strahlen), Anisotropie 0,6 → 0,85, Sonnen-Volumenenergie bis 6. EndgrafikTest 8/8: „tief 6.00/0.0080/flach 0.30/aniso 0.85 … verdrahtet True“.
- Bildmodus schreibt „BILD Lichtschacht: Sonne Volumenenergie …, Volumendichte …, flacher Nebel …, Anisotropie …“ (Gegenprobe LS_AUS=lichtschaechte → 1,00 / 0,60).
- Offen: Release-Spielbild am PC (Nachtlauf) =wald_innen_morgen an/aus. Ohne sichtbare Strahlen keine Abgabe; die Wirkung ist NICHT belegt, bis das Bild sie zeigt.

## G Tests
`EndgrafikTest` neu: „Lichtschächte nur bei tiefer klarer Sonne, mittags/bedeckt/nachts neutral, verdrahtet“ (Werte + Quell-Prüfung der Verdrahtung): bestanden – „mittag 1.00/0.0000, bedeckt 1.00, nacht 1.00, tief 4.00/0.0060, halb 1.85, verdrahtet True“. EndgrafikTest 8/8 (R2 17.12.). Volle Suite bitte Code-QS.

## A/V Bilder (Cloud-Software-Grafik, kein Release-Beleg)
Noch offen: Waldbild bei Morgensonne lief in der Cloud (lavapipe) zweimal ins 25-min-Limit. Lord entscheidet, ob Vorher/Nachher auf seinem PC läuft. Ohne Bild keine Selbstnote; Abgabe an Bild-QS erst mit Bild.

## M
Keine Maße, Modelle, Kollision.

## P (Schätzung)
Kein neuer Pass: Volumennebel läuft schon jedes Bild (Froxel-Gitter fest), nur zwei Zahlen ändern sich → ≈ 0,00–0,02 ms GPU. Beleg im Tageslauf: Wald/Stadt bei Sonnenaufgang je 2× main gegen Branch, dazu LS_AUS=lichtschaechte.
