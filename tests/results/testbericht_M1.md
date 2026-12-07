# Testbericht M2-0.41.0-cp

Datum: 2026-12-07 05:01 · Rechner: Intel(R) Xeon(R) Processor @ 2.30GHz · 4 Threads · Modus: ohne Grafik

| Ergebnis | Prüfung | Messwert |
|---|---|---|
| bestanden | Alte Welten bleiben gleich: ls-gen-3.0 (Straßen, Gebäude, Gelände) unverändert durch das Stadtbild 3.1 | 3.0: E4D38ADFA8CE175F (Soll E4D38ADFA8CE175F), Grundstücke 0, Zaunzellen 0 |
| bestanden | Klang: Regenstufen gleichleistungs überblendet | Leistung Regen 0,2–0,85: 0.86–1.00 (Ziel 0,7–1,3), trocken 0.00 |
| bestanden | Klang: innen Außenwetter −18 dB, Dachregen an | Außenregen innen -18.0 dB, Blechdach innen 0.71, außen 0.00 |
| bestanden | Klang: Donner nach Entfernung und Laufzeit d/343 | 500 m nah, 2 km mittel, 5 km fern (innen −6 dB), innen nah → gedämpft; 1715 m → 5.00 s |
| bestanden | Klang: Schrittschlüssel nach Tempo | schritt_kies_schleichen -8 dB, schritt_kies_gehen, schritt_kies_rennen +3 dB |
| bestanden | Klang: Varianten ohne Wiederholung, fehlender Schlüssel still | 400 Ziehungen: 0 direkte Wiederholungen, 4/4 Varianten genutzt, fehlender Schlüssel still |
| bestanden | Klang: Blitzhelligkeit nach Entfernung | 300 m 1.00, 2 km 0.79, 9 km 0.25 |
| bestanden | Klang: Atmo je Biom, Tag/Nacht, Regen, drinnen | Tag Vögel, Nacht Insekten, Brand ohne Leben, Regen Vögel 0.15, Keller innen Außen -17.6 dB |

**8 bestanden, 0 fehlgeschlagen** · Laufzeit 3.3 s

Hinweis: Diese Tests laufen ohne Fenster. Sie belegen Generator, Logik, Speicherstände und CPU-Zeit der Zombie-Simulation, nicht die Bildzeiten bei 1440p.
