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

## Runde 2 (Ober-QS 17.12. 10:49: Bildsicht FREI 8/10, P2 Birke 01 Stamm fast schwarzbraun)
- Befund: Rinde 1 (Birke 01/03) ist schon im Fab-Scan oliv-braun. Albedo-Median sRGB Scan 106/98/74 (linear 0,15/0,13/0,07), Rinde 2 133/126/113 (linear 0,23/0,20/0,16).
  Im Spiel wirkte das neben der weißen Birke 02 schwarzbraun (Ober-QS-Median 68/69/59).
- Änderung: baum_rinde.gdshader Uniforms `rinde_saett` / `rinde_hell` (Standard 1 = unverändert). Rinde 1 bekommt Sättigung 0,6 und Helligkeit 1,72 (linear; R2: 0,45/1,75 war laut Bild-QS etwas zu kühl),
  damit ihr Median auf dem von Rinde 2 liegt. `LS_AUS=birkenton` = Scan unverändert (Gegenprobe).
- Test neu „Rinde 1 … angeglichen (Median linear ±12 %), Rinde 2 unverändert“: bestanden (Rinde 1 roh 0,130/0,109/0,060 → Spiel 0,209/0,192/0,153, Rinde 2 0,220/0,191/0,147), BaumScanTest 39/39.
  Gegenprobe `LS_AUS=birkenton`: ROT (Sättigung/Helligkeit 0).
- Bild: `bilder/TA-rinde-shader/birke01_angleich.jpg`, gleiche Kamera, Cloud-Vorschau. Stamm-Median Birke 01 im Bild 85/86/73 → 110/113/109 (Birke 02 daneben 94/95/85).
- Fichtenrinde-Tafel: `bilder/TA-endgrafik/stufe5c_fichte/fichte_rinde_tafel.jpg` (Branch endgrafik-fichte, nutzt denselben Shader).
- Offen weiter: PC-Release-Bild `LS_BILD==wald` normal vs. `LS_AUS=rindeshader` (beim Leistungsprüfer angemeldet).
- R2b (Bild-QS 9/10, P2 kühler Stich): Sättigung 0,6, Helligkeit 1,72 → Spiel-Median linear 0,209/0,189/0,138 (B/R 0,66, Rinde 2 0,67), Test grün.

## Spielnachweis Nachtlauf 18.12. (Leistungsprüfer)
- Liste P: Wald 120 s 4758207 gegen main af0713ca GPU +0,033 ms, VRAM gleich, 0 echte Bilder >13,99 ms → **P FREI**.
- Bild: `wald_nah` stand in LORD-16 auf freier Wiese (kein Baum) → neues Spielbild **`birke_nah`**: Laubbaum-Stelle aus `TerrainManager.BaumOrte`
  (aus dem Waldboden-Branch übernommen, gleiche Orte wie PlaceTrees; TerrainJobPool „gleiches Gelände wie frisch“ grün), Kamera 4 m vor dem Stamm, 11:30 Uhr.
  Logzeile „BILD Birke nah: Stamm x,z, Kamera x,z“. Cloud-Probelauf (Standard-Saat): Stamm −740/−1373 gefunden.
  Nachweis am PC: LS_BILD="=birke_nah" normal und mit LS_AUS=rindeshader.
- BaumScanTest 39/39.
