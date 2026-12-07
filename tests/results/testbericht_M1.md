# Testbericht M2-0.41.0-cp

Datum: 2026-12-07 05:15 · Rechner: Intel(R) Xeon(R) Processor @ 2.30GHz · 4 Threads · Modus: ohne Grafik

| Ergebnis | Prüfung | Messwert |
|---|---|---|
| bestanden | Ortsaufbau (01a): Bezirke Zentrum/Wohnen/Industrie, Gebäude an Straßen, Türen zur Straße, keine Überlappung | Ruinenstadt Grüntal: Z89 W327 I27; Eichendorf: Z11 W38 I5; Krähenbrunn: Z10 W31 I4; Ruinenstadt Hohenfurt: Z72 W271 I24; Brandtal: Z6 W41 I4; Fichtenberg: Z12 W44 I4 … (15 Städte) |
| bestanden | Stadtbild (ls-gen-3.1): Markt, Grundstücke, Zäune mit Tor, Garagen nicht überall, Tankstelle an der Durchgangsstraße | 20 Seeds: 59 Städte (Markt 59, Supermarkt 29, Parkplätze 29, Kirche am Markt 50/50), Dörfer mit Dorfplatz 97/111, Wohngrundstücke 8605 (Garage 24 %, an der Straße 94 %), Tankstelle an Durchgangsstraße 28/32, Zaunzellen 654665, Überlappung 0, auf Fahrbahn 0, Gebäude außerhalb 0, Zaun im Haus 0, Zaun auf Fahrbahn 0, Tür ohne Tor 0 |
| FEHLER | Alte Welten bleiben gleich: ls-gen-3.0 (Straßen, Gebäude, Gelände) unverändert durch das Stadtbild 3.1 | 3.0: E9EC79D48C3CFE92 (Soll E4D38ADFA8CE175F), Grundstücke 0, Zaunzellen 0 |
| bestanden | Straßenverschleiß (M2-25): Zeit, Witterung, Klasse, Nutzung, Speichern | 1502 Abschnitte, Asphaltpunkte zugeordnet 5348/5348, Ø Zustand 0,38 → 30 Tage klar 0,425, Regen 0,480; Horde 200 × 17 s: +0,0034 |
| bestanden | Klang: Regenstufen gleichleistungs überblendet | Leistung Regen 0,2–0,85: 0.86–1.00 (Ziel 0,7–1,3), trocken 0.00 |
| bestanden | Klang: innen Außenwetter −18 dB, Dachregen an | Außenregen innen -18.0 dB, Blechdach innen 0.71, außen 0.00 |
| bestanden | Klang: Donner nach Entfernung und Laufzeit d/343 | 500 m nah, 2 km mittel, 5 km fern (innen −6 dB), innen nah → gedämpft; 1715 m → 5.00 s |
| bestanden | Klang: Schrittschlüssel nach Tempo | schritt_kies_schleichen -8 dB, schritt_kies_gehen, schritt_kies_rennen +3 dB |
| bestanden | Klang: Varianten ohne Wiederholung, fehlender Schlüssel still | 400 Ziehungen: 0 direkte Wiederholungen, 4/4 Varianten genutzt, fehlender Schlüssel still |
| bestanden | Klang: Blitzhelligkeit nach Entfernung | 300 m 1.00, 2 km 0.79, 9 km 0.25 |
| bestanden | Klang: Atmo je Biom, Tag/Nacht, Regen, drinnen | Tag Vögel, Nacht Insekten, Brand ohne Leben, Regen Vögel 0.15, Keller innen Außen -17.6 dB |

**10 bestanden, 1 fehlgeschlagen** · Laufzeit 143.8 s

Hinweis: Diese Tests laufen ohne Fenster. Sie belegen Generator, Logik, Speicherstände und CPU-Zeit der Zombie-Simulation, nicht die Bildzeiten bei 1440p.
