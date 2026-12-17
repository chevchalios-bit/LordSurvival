# QS_CHECK Rinden-Shader ohne Alpha-Pfad (TA, 17.12.2026)

Branch `claude/rinde-shader`, Basis main 908e02d, ein Commit. Eigener kleiner Kopf auf Wunsch der Ober-QS (aus dem Fichten-Branch herausgelöst).

## Befund (P1-Kandidat)
Die Rinde der Scan-Birken lief mit `baum_scan.gdshader`. Dieser Shader schreibt im Laub-Zweig `ALPHA`, `ALPHA_SCISSOR_THRESHOLD` und
`ALPHA_ANTIALIASING_EDGE`. Dadurch läuft das ganze Material, auch die Rinde, auf der Alpha-Kante. Im Rinden-Zweig bleiben die Werte undefiniert,
und der Stamm wird teils durchsichtig: Der Horizont scheint durch (Tafel unten, Birke 01 vorn).

## Änderung
- Neu `game/shaders/baum_rinde.gdshader`: Wind und Farbe wie baum_scan, keine einzige ALPHA-Ausgabe.
- `TreeModels.ScanMat`: Rinde → baum_rinde, Laub bleibt baum_scan. `LS_AUS=rindeshader` = alter Stand (Gegenprobe im Release).

## Z Master-Abgleich
04a Optik-Ziele (realistische Bäume), 13 GPU: ein eigener Opak-Shader ist eher billiger (kein Alpha-Kanten-Pfad, Depth-Prepass normal).

## Quellenprüfung
Kein Fremdteil nötig, reiner Shaderfehler.

## G Tests
BaumScanTest neu „Stufe 5: Rinde mit eigenem Shader ohne ALPHA-Ausgabe … Laub mit Alpha-Kante“: bestanden („Rinde res://shaders/baum_rinde.gdshader, Laub baum_scan“), 38/38.
Gegenprobe (TreeModels auf main zurück): ROT („birke_01: Rinde res://shaders/baum_scan.gdshader; …“). Volle Suite bitte Code-QS.

## A/V Bilder
`bilder/TA-rinde-shader/birke_vorher_nachher.jpg`, gleiche Kamera, Cloud-Vorschau (Vulkan): vorher Stamm durchsichtig, nachher deckend.
Sichtbare Folge: Birke 01/03 (Rinde 1) wirkt unten jetzt so dunkel-rissig, wie der Scan wirklich ist (vorher hell durch den Himmel dahinter).
Fichten-PC-Bild 17.12. (Branch endgrafik-fichte, enthält den Fix): Birken deckend.

## Spielnachweis (Prüfliste W)
Offen: Release-Bild am PC, gleiche Kamera, `LS_BILD==wald` einmal normal, einmal mit `LS_AUS=rindeshader`.

## P
Erwartung neutral bis leicht besser (Rinde ohne Alpha-Kante). Beleg im nächsten Lauf (Wald 120 s gegen main).
