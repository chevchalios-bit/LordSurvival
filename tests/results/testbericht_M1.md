# Testbericht M2-0.40.0-cp

Datum: 2026-12-06 19:02 · Rechner: Intel(R) Xeon(R) Processor @ 2.30GHz · 4 Threads · Modus: ohne Grafik

| Ergebnis | Prüfung | Messwert |
|---|---|---|
| bestanden | Herstellung: Rezepte, Buchung, Fortschritt, Abbruch, Ausgabe, Schmiedebestand, Lagerfeuer mit Brennstoff und Kochtopf, Wissen, Bauteile an Stationen | 138 Rezepte an 6 Stationen |
| bestanden | Bauen: Bauteile aus Stationen, Halt und Kragarm (Holz 3, Blech 5), Einsturz, Traglast, Halt nach Graben, Hindernis, Rückbau, Reparatur, Aufwerten, Speichern | Plattform 5 Felder, Einsturz 7 Teile, Überlast 6 Teile, nach Graben 3 |
| bestanden | Blockkatalog: 14 Formen × 7 Materialien, 4 Drehungen, Kollision nach Form, Rezepte an Stationen, Setzen, Speichern, Rückbau | 98 Bauteilrezepte, 120 Kollisionsteile geprüft |
| bestanden | Blockvielfalt: 2320 Formen (Vorbild 2.247), geschlossen, 48 Lagen, Kollision je Teil, keine Dubletten, Formbausätze, Spielstand über Schlüssel | Würfel 384, Platten und Wände 93, Rampen und Keile 399, Rund 222, Säulen und Träger 122, Treppen und Stege 97, Dach 301, Zierleisten 177, Fenster und Türen 153, Zäune und Gitter 83, Bau 206, Ruinen 83; 6119 Teile, Ø 34 Dreiecke je Form, höchstens 444 (Kugel); verworfene Dubletten 1949; Aufbau 0 ms |
| bestanden | Durchsicht und Löcher: 2320 Formen × 3 Lagen, je 3 Achsen × 7×7 Strahlen, Fugen zum Nachbarwürfel | 1071840 Strahlen, Löcher 0, Ein-/Austritte ungleich (offenes Netz) 0, Fugenlöcher 0 |
| bestanden | Zerstörungsstufen dünner Formen: 1253 Formen ohne Krater brechen stückweise ab (Stufen 1–4, alle 48 Lagen) | 60144 Netze, offen 0, nach innen 0, außerhalb 0, ohne Verlust 0, leer 0, ohne Bruchfläche 0 |
| bestanden | Gleiche Außenform (Belegung 48³ über 48 Lagen, unabhängig von der Teilung): keine Dubletten | 2320 Formen, 0 Dubletten |
| bestanden | Krater-Netz geschlossen und sauber | 1260 Netze (104 Formen (alle ersten, jede 13. weitere mit Kratern; 1253 dünne oder kleine Formen nur Schadensfarbe) + Kasten × 4 Stufen × 3), offene Kanten 0, mehrfach genutzte Kanten 0, umgeklappt 0, außerhalb der Hülle 0, Bruchdreiecke 678400, Ø 4830 / max 30960 Dreiecke, 26.0 ms je Netz |
| bestanden | Zerstörungsstufen je Block: 75/50/25/10 %, Farbe und Alpha je Stufe, Wechsel gemeldet | 5 Zustände, 4 Wechsel |
| bestanden | Spielprofil und Speicher-Migration v1 → v2 | 3 Änderungen, Profil UL, Vanilla gesperrt |

**10 bestanden, 0 fehlgeschlagen** · Laufzeit 167.4 s

Hinweis: Diese Tests laufen ohne Fenster. Sie belegen Generator, Logik, Speicherstände und CPU-Zeit der Zombie-Simulation, nicht die Bildzeiten bei 1440p.
