# Testbericht M2-0.42.0-cp

Datum: 2026-12-15 22:18 · Rechner: Intel(R) Xeon(R) Processor @ 2.30GHz · 4 Threads · Modus: ohne Grafik

| Ergebnis | Prüfung | Messwert |
|---|---|---|
| bestanden | VFX Gore-Kanal packen | 12 Bereiche, Maske bis 4095, Blut in Hundertsteln; Abweichungen 0 |
| bestanden | VFX Trefferzonen und Abtrennen | Zonen ok, Gore reduziert trennt nichts ab True, Klinge trennt Arm True, Bauch aufgerissen: stumpf 296/2000, Schrot 1888/2000 |
| bestanden | VFX Ringpuffer-Obergrenzen | 10.000 Effekte bei 250/s: höchstens 96 gleichzeitig (Grenze 96), verdrängt 9904, nach Ablauf 0 aktiv |
| bestanden | VFX Pools unter Dauerfeuer | 5.000 Treffer: Knoten 1170 → 1170 (gleich), aktiv 96/96 Ausstöße, 256/256 Decals, 64/64 Lachen, 28.6 µs je Treffer ohne Grafik, 0 B je Treffer |
| bestanden | VFX Einstellungen vfx.json | Werte werden begrenzt (MaxBursts 256, Gore 2), Kommentare erlaubt, kaputte Datei → Startwerte |
| bestanden | VFX Gore V3 Abtrennen und Platzhalter | Klinge→2, Gore1→-1, schwach→-1, Explosion unten→9, Platzhalter aus, Teile 48 |
| bestanden | VFX Blut trocknet (matte Glanzkarten) | 17 matte Karten |
| bestanden | VFX Wandbruch je Material und Energie | Größe klein→groß 1.16→2.51, Ziegel rötlich, Beton grau, Stahlbeton/Blech Funken, 2.000 Brüche ohne neue Knoten, gedrosselt 1754, 13 B je Bruch |
| bestanden | Klang: Regenstufen gleichleistungs überblendet | Leistung Regen 0,2–0,85: 0.86–1.00 (Ziel 0,7–1,3), trocken 0.00 |
| bestanden | Klang: innen Außenwetter −18 dB, Dachregen an | Außenregen innen -18.0 dB, Blechdach innen 0.71, außen 0.00 |
| bestanden | Klang: Donner nach Entfernung und Laufzeit d/343 | 500 m nah, 2 km mittel, 5 km fern (innen −6 dB), innen nah → gedämpft; 1715 m → 5.00 s |
| bestanden | Klang: Schrittschlüssel nach Tempo | schritt_kies_schleichen -8 dB, schritt_kies_gehen, schritt_kies_rennen +3 dB |
| bestanden | Klang: Varianten ohne Wiederholung, fehlender Schlüssel still | 400 Ziehungen: 0 direkte Wiederholungen, 4/4 Varianten genutzt, fehlender Schlüssel still |
| bestanden | Klang: Blitzhelligkeit nach Entfernung | 300 m 1.00, 2 km 0.79, 9 km 0.25 |
| bestanden | Klang: Atmo je Biom, Tag/Nacht, Regen, drinnen | Tag Vögel, Nacht Insekten, Brand ohne Leben, Regen Vögel 0.15, Keller innen Außen -17.6 dB |
| bestanden | Klang: Grundgerüst Zombie/Treffer/Tür je ≥8 Varianten | 10 Schlüssel je ≥8 Dateien |
| bestanden | Klang: Ereignisschlüssel ohne Belegung | 10.000 × Zombie/Tür/Schuss-Schlüssel + Pick: 0 B |
| bestanden | Klang Fahrzeug: Motorrad Gänge, Drehzahl, Überblendung | Hochfahren: 4× geschaltet bis Gang 5, Drehzahl 1657–6963, zurück 0; Abbremsen 4× runter, Pendeln 0; Überblendleistung 1.000–1.000 |
| bestanden | Klang Fahrzeug: Anlassen, leerer Tank, Stottern, Aus | Anlassen True, läuft nach 1.9 s im Leerlauf True, Tank leer → Stottern 1× und still True, Absteigen → Aus True, leer aufsteigen orgelt nur True, Fahrrad ohne Motor True |
| bestanden | Klang Fahrzeug: Fahrrad Kette, Freilauf, Bremse | treten→Kette True, rollen→Freilauf True, Tonhöhe folgt Tempo True, bremsen→Quietschen True, langsam still True, Stand still True, ohne Fahrer still True |
| bestanden | Klang Fahrzeug: Reifen nach Untergrund, 0 B je Takt | Asphalt True, Kies True, Erde True, Schlamm bei nass True, lauter bei Tempo True, in der Luft still True; 20.000 Takte: 0 B |
| bestanden | Klang Waffen: Hall je Umgebung, Hülsenfläche und -art | Raumbus je Umgebung True, 6 Hallbusse angelegt True, Pegel Keller>Raum>draußen True, Hülsenfläche True, -art True, Schlüssel True |
| bestanden | Klang Fahrzeug/Hülsen: Dateien je ≥8 Varianten, Schleifen | 8 Einzelklänge × 8 + 15 Hülsenarten × 8 + 12 Schleifen vorhanden |
| bestanden | Klang Verdrahtung: Schuss löst Trocken, Hall und Hülse aus (echter Hub) | vorher trocken 0/Hall 0/wartend 0; nach dem Schuss trocken 1, Hall 1, Hülse wartet 1 |
| bestanden | Klang Verdrahtung: Motorrad und Quad geben Gas → Motorschicht, Fahrzeug trägt Klangknoten | Motorrad: Knoten True, LastInput.Gas 1.0, Drehzahl 6493, Schichtsumme 1.18; Quad: Knoten True, LastInput.Gas 1.0, Drehzahl 5000, Schichtsumme 1.40;  |
| bestanden | Musterhaus Zaun: Ecken geschlossen, keine offenen Enden, Fuß ≤ 2 cm (echtes Gelände) | 9 Bauplätze in 3 Seeds, 684 Felder, Fußspalt max 0 cm, Eckspalt max 0 cm, offene Enden 0 |
| bestanden | Musterhaus §12: Kamin/Anbauten verdecken keine Fenster/Türen (Zelle davor + Ladenzone frei) | 9 Häuser frei |
| bestanden | Musterhaus: Grundstück eben (Lord 10.12., Höhenunterschied ≤ 2 cm) | max 0.0 cm |
| bestanden | Musterhaus Statik: alle Innenwände überstehen Settle (keine Lücke durch Spannweite) | 657 Innenwandzellen in 9 Häusern, weggefallen 0 |
| bestanden | Musterhaus Dachrinnen geschlossen (Rinnenenden, 4 Fallrohre bis unten, S-Anschluss) | 9 von 9 Häusern vollständig, Auslauf max 40 cm über Gelände |
| bestanden | Musterhaus Haustechnik an der Wand (Spalt ≤ 1 cm, Zählerkasten Unterkante ≥ 1,5 m) | 18 Geräte in 9 Häusern, Wandspalt max 0.5 cm, Zählerkasten Unterkante min 1.50 m über Gelände |
| bestanden | Musterhaus Brennzelle 1 × 1 × 1 m frei (S-Feuerstelle) | 9 von 9 frei |
| bestanden | Musterhaus: Haustürseite zur Straße, Einfahrt (volle Breite) und Haustürweg bis auf die Straße (S-Straße, Vorschau-Bauplatz) | Vorschau-Bauplatz H8/Weiler Birkenhausen: Einfahrt vor dem Zaun 19.1 m, Haustürweg vor dem Tor 14.2 m. Hinweis (Auflage Welteinbau mit LotAccess, Stadtplaner ae1fe3fd): 9 von 9 Bauplätzen mit Anschluss |
| bestanden | Deko-Kollision nach Form (Lord 6.12., Ober-QS Musterhaus außen A1) | Fass Achteck True, Kleinkram ohne Kollision True, gedrehtes Teil True |
| bestanden | glb:<name>[:grad[:zustand]] – Lesen, Zustand, Kippung | 10 Schreibweisen, auto/intakt/beschaedigt/zerstoert, Kippung wächst |
| bestanden | BuildingKind-Werte festgeschrieben (neue Arten nur hinten angehängt) | House 0 … Shelter 21, Inn 22, BankBranch 23, ChurchYard 24, Clinic 25, Factory 26 … Harbor 64 |
| bestanden | Assets: Pfade ≤ 150 Zeichen (auch entpackte glb-Texturen) | 5350 Pfade, längster 83 (res://assets/deko/bilderrahmen_gefallen_v02_bilderrahmen_gefallen_v02_basecolor.png) |
| bestanden | Generator-Baustoffe nicht im Formenmenü | Spieler-Baustoffe Holz, Blech, Beton, Ziegel, Putz, Stahl, Stahlbeton; verboten darin: keine |
| bestanden | Generator-Baustoffe ohne Herstellungsrezept | 163 Rezepte geprüft, mit Tapete/Vertäfelung/Stülpschalung/Schindel: keine |

**39 bestanden, 0 fehlgeschlagen** · Laufzeit 16.7 s

Hinweis: Diese Tests laufen ohne Fenster. Sie belegen Generator, Logik, Speicherstände und CPU-Zeit der Zombie-Simulation, nicht die Bildzeiten bei 1440p.
