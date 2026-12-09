# Musterhaus-Möbel (Asset-Thread, 8.12.)
Ursprung unten mittig, Vorderseite +Z, Meter 1:1, Kollision als Kindknoten `<name>-colonly` (Trimesh nach Form, Godot-Import macht StaticBody).
Ausnahmen: haengeleuchte = Ursprung am Deckenpunkt (Oberkante Haken, hängt 0,466 m nach unten); tischlampe = `-convcolonly` (konvexe Hülle, 0,20 m < 30 cm → nur Interaktionsform, nach C-Deko (a) keine physische Kollision nötig).
| Datei | B × H × T m | Dreiecke | Kollision Dr. | Abw. max / 95 % cm | Stellfläche oben max cm |
|---|---|---|---|---|---|
| kommode_1 | 0,861 × 1,031 × 0,453 | 7.044 | 700 | 1,41 / 0,40 | 0,82 |
| couchtisch_1 | 0,912 × 0,256 × 0,547 | 4.926 | 400 | 1,68 / 0,39 | 0,87 |
| schrank_gross | 1,703 × 2,275 × 0,587 | 7.014 | 1000 | 2,48 / 0,62 | 1,13 (95 %: 0,90) |
| stehlampe_holz | 0,574 × 1,637 × 0,566 | 7.402 | 849 | 1,72 / 0,67 | – |
| haengeleuchte | 0,136 × 0,466 × 0,243 | 21.572 | 399 | 1,22 / 0,24 | – |
| tischlampe | 0,115 × 0,204 × 0,164 | 3.298 | 490 (konvex) | 7,08 / 3,76 | – |
| tischlampe_buero | 0,487 × 0,565 × 0,182 | 8.568 | 980 | 1,93 / 0,62 | 0,82 |
| stuhl_holz_alt | 0,410 × 0,895 × 0,397 | 3.274 | 399 | – | – |
| stuhl_holz_weiss | 0,443 × 0,849 × 0,510 | 6.164 | 400 | – | – |
| tellerregal | 0,784 × 0,512 × 0,125 | 2.502 | 399 | 0,65 / 0,11 | Wandregal |
QS-Stand: siehe lordsurvival/bilder/moebel-3c/<name>/QS_CHECK.md.
Lizenz aller Teile: Quixel Megascans über Fab (Fab Standard License), Zeile in docs/LIZENZEN.md.
