---
name: Wetter nach Atmo-Mod (W4/W5)
description: Welt-Designer: Wetterplan nach Lords 7DtD-Atmo-Mod, Quelle, Umrechnung, Aufteilung
---
- Lord 8.12. 08:06: Wetter sehr stark am Atmo-Mod aus seinem 7DtD orientieren. Bau erst nach Grundgerüst, bisher nur Plan.
- Plan: Projektdateien lordsurvival/welt/W4_wetter/WETTERPLAN_ATMO.md (gewichtete Wetterlisten je Biom, Dauer 7–18 Spielstunden, Varianten alt/windig/ruhig, negativer Nebel bei Regen/bedeckt).
- Quelle (nur lesen): D:\Steam\steamapps\common\7 Days To Die\Mods\Atmo (5.4.3) plus Lords Zusätze. Volle Auswertung auf Lords PC: I:\7 Days Mods\Claude outputs\atmo_wetter_auswertung.md. Gelesen per Remote Control aus I:\7 Days Mods (Ordnerfreigabe für D:\ kam bei Lord nicht an).
- Biomzuordnung: Buchenwald/Aue/Bergwald = Kiefernwald, Brand = verbrannter Wald, Tagebau = Wüste, Hochgebirge = Schnee, Ödland = Ödland.
- Umrechnung: Wind 0–100 → 0–20 m/s (Wind.Global), Niederschlag sichtbar ab 30, Nebel-Sicht ~3000/600/150 m bei 0/25/70.
- Aufteilung: ich Daten + WeatherAt(x,z) (Biomgewichte weich gemischt); TA Optik (Werte am 8.12. übergeben); Spiel-Thread Spielwirkung; Sound-Designer Klänge.
- TA 8.12.: Zielbilder Z20–Z23 (referenz/optik_ziel/ zielbild_07–10: Herbstlaub, Schneespuren, Flussnebel morgens, Gewitter). WeatherAt muss auch Talnebel 0–1 und Blitzzeitpunkt liefern (im Plan nachgetragen).
- TA 8.12.: Z28–Z29 Hochwasser + Schlammwege → FloodLevelAt(x,z) (Wasser- und Rückstandshöhe) und Nässe je Ort liefern (W5, im Plan nachgetragen).
