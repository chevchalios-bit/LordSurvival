# Testbericht M2-0.42.0-cp

Datum: 2026-12-12 12:37 · Rechner: 13th Gen Intel(R) Core(TM) i5-13600KF · 20 Threads · Modus: ohne Grafik

| Ergebnis | Prüfung | Messwert |
|---|---|---|
| FEHLER | POIs aus Blöcken (Hütte, Wohnhaus, Tankstelle, 3 Zustände) | ls-gen-2.5 Höhen-Hash 28A3D1D9257B409A statt 02F5917BF13C9C20; ls-gen-3.0 verändert: Hash 80132D62BE0642D5 statt 37ED131BE1B3426A |
| FEHLER | Gewerbe aus Blöcken (Laden: Dorfladen, Bäckerei, Apotheke; Werkstatt; Raststätte; Supermarkt; 3 Zustände, ≥ 3 Varianten) | LORD-16/Lindendorf/GasStation#17 Intakt: S16 kein Bodenbelag; LORD-16/Lindendorf/GasStation#17 Intakt: spiegel_blind schwebt (1,15 m); LORD-16/Lindendorf/GasStation#17 Zerstoert: S16 kein Bodenbelag; LORD-16/Lindendorf/GasStation#17 Zerstoert: spiegel_blind schwebt (1,15 m); LORD-16/Lindendorf/GasStation#17 Ruine: S17 keine Lampe; LORD-16/Lindendorf/GasStation#17 Ruine: S16 kein Bodenbelag; LORD-16/Raststätte Wolfsdorf/GasStation#0 Intakt: S16 kein Bodenbelag; LORD-16/Raststätte Wolfsdorf/GasStation#0 Zerstoert: S16 kein Bodenbelag; LORD-16/Raststätte Wolfsdorf/GasStation#0 Ruine: S16 kein Bodenbelag; LORD-16/Raststätte Kaltenbrunn/GasStation#0 Intakt: S16 kein Bodenbelag; LORD-16/Raststätte Kaltenbrunn/GasStation#0 Zerstoert: S16 kein Bodenbelag; LORD-16/Raststätte Kaltenbrunn/GasStation#0 Ruine: S16 kein Bodenbelag; E5/Wolfsfeld/GasStation#19 Intakt: S16 kein Bodenbelag; E5/Wolfsfeld/GasStation#19 Intakt: spiegel_blind schwebt (1,15 m); E5/Wolfsfeld/GasStation#19 Zerstoert: S16 kein Bodenbelag; E5/Wolfsfeld/GasStation#19 Zerstoert: spiegel_blind schwebt (1,15 m) · 147 Gebäude, gut erhalten 71 (Fluchtspuren 71), max. 4725 Zellen; Varianten: Apotheke: 12; Baeckerei: 7; Dorfladen: 4; Workshop: 20; RestStop: 6; Supermarket: 8; GasStation: 4 |
| bestanden | Tankstelle: Ausstattung (Preisstele, Vordachblende, Poller, Vorbau), 3 Zustände, nichts schwebt | 45 Tankstellen in 6 Seeds, 15 gut erhalten mit Stele, Vorbau-Arten 6–7, Teile: Abzieher, Anfahrschutz, Antenne, Brett vernagelt, Bretter, Dose, Eimer, Eisschild, Eistruhe, Entlüftung, Fass, Feuerlöscher, Gaskäfig, Gesims, Holzstapel, Kanister, Kanisterstapel, Kasse, Kiste, Kleidung, Koffer, Lampe, Lüfter, Lüfterhaube, Lüftersockel, Luftstation, Mauer, Muellsack, Muelltonne, Muelltonne umgekippt, Müllcontainer, Mülleimer, Palette, Papier, Poller, Preisstele, Pylone, Regal umgekippt, Reifen, Reifenstapel, Schild, Stuhl, Tasche, Vordachblende, Ware, Zeitungsständer |
| bestanden | Klang: Regenstufen gleichleistungs überblendet | Leistung Regen 0,2–0,85: 0,86–1,00 (Ziel 0,7–1,3), trocken 0,00 |
| bestanden | Klang: innen Außenwetter −18 dB, Dachregen an | Außenregen innen -18,0 dB, Blechdach innen 0,71, außen 0,00 |
| bestanden | Klang: Donner nach Entfernung und Laufzeit d/343 | 500 m nah, 2 km mittel, 5 km fern (innen −6 dB), innen nah → gedämpft; 1715 m → 5,00 s |
| bestanden | Klang: Schrittschlüssel nach Tempo | schritt_kies_schleichen -8 dB, schritt_kies_gehen, schritt_kies_rennen +3 dB |
| bestanden | Klang: Varianten ohne Wiederholung, fehlender Schlüssel still | 400 Ziehungen: 0 direkte Wiederholungen, 4/4 Varianten genutzt, fehlender Schlüssel still |
| bestanden | Klang: Blitzhelligkeit nach Entfernung | 300 m 1,00, 2 km 0,79, 9 km 0,25 |
| bestanden | Klang: Atmo je Biom, Tag/Nacht, Regen, drinnen | Tag Vögel, Nacht Insekten, Brand ohne Leben, Regen Vögel 0,15, Keller innen Außen -17,6 dB |
| bestanden | Klang: Grundgerüst Zombie/Treffer/Tür je ≥8 Varianten | 10 Schlüssel je ≥8 Dateien |
| bestanden | Klang: Ereignisschlüssel ohne Belegung | 10.000 × Zombie/Tür/Schuss-Schlüssel + Pick: 0 B |
| bestanden | Musterhaus Zaun: Ecken geschlossen, keine offenen Enden, Fuß ≤ 2 cm (echtes Gelände) | 9 Bauplätze in 3 Seeds, 684 Felder, Fußspalt max 0 cm, Eckspalt max 0 cm, offene Enden 0 |
| bestanden | Musterhaus §12: Kamin/Anbauten verdecken keine Fenster/Türen (Zelle davor + Ladenzone frei) | 9 Häuser frei |
| bestanden | Musterhaus: Grundstück eben (Lord 10.12., Höhenunterschied ≤ 2 cm) | max 0,0 cm |
| bestanden | Musterhaus Statik: alle Innenwände überstehen Settle (keine Lücke durch Spannweite) | 657 Innenwandzellen in 9 Häusern, weggefallen 0 |
| bestanden | Musterhaus Dachrinnen geschlossen (Rinnenenden, 4 Fallrohre bis unten, S-Anschluss) | 9 von 9 Häusern vollständig, Auslauf max 40 cm über Gelände |
| bestanden | Musterhaus Haustechnik an der Wand (Spalt ≤ 1 cm, Zählerkasten Unterkante ≥ 1,5 m) | 18 Geräte in 9 Häusern, Wandspalt max 0,5 cm, Zählerkasten Unterkante min 1,50 m über Gelände |
| bestanden | Musterhaus Brennzelle 1 × 1 × 1 m frei (S-Feuerstelle) | 9 von 9 frei |
| bestanden | Musterhaus: Haustürseite zur Straße, Einfahrt (volle Breite) und Haustürweg bis auf die Straße (S-Straße, Vorschau-Bauplatz) | Vorschau-Bauplatz H8/Weiler Birkenhausen: Einfahrt vor dem Zaun 19,1 m, Haustürweg vor dem Tor 14,2 m. Hinweis (Auflage Welteinbau mit LotAccess, Stadtplaner ae1fe3fd): 9 von 9 Bauplätzen mit Anschluss |
| bestanden | Deko-Kollision nach Form (Lord 6.12., Ober-QS Musterhaus außen A1) | Fass Achteck True, Kleinkram ohne Kollision True, gedrehtes Teil True |
| bestanden | Assets: Pfade ≤ 150 Zeichen (auch entpackte glb-Texturen) | 5369 Pfade, längster 133 (res://assets/fab_ts/terminal_T_SM_SU_Checkout_CardTerminalStand_clean_Metallic-T_SM_SU_Che) |
| bestanden | Generator-Baustoffe nicht im Formenmenü | Spieler-Baustoffe Holz, Blech, Beton, Ziegel, Putz, Stahl, Stahlbeton; verboten darin: keine |
| bestanden | Generator-Baustoffe ohne Herstellungsrezept | 146 Rezepte geprüft, mit Tapete/Vertäfelung/Stülpschalung/Schindel: keine |

**22 bestanden, 2 fehlgeschlagen** · Laufzeit 200,8 s

Hinweis: Diese Tests laufen ohne Fenster. Sie belegen Generator, Logik, Speicherstände und CPU-Zeit der Zombie-Simulation, nicht die Bildzeiten bei 1440p.
