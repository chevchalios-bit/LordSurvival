# Testbericht M2-0.42.0-cp

Datum: 2026-12-17 22:30 · Rechner: 13th Gen Intel(R) Core(TM) i5-13600KF · 20 Threads · Modus: ohne Grafik

| Ergebnis | Prüfung | Messwert |
|---|---|---|
| bestanden | Klang: Regenstufen gleichleistungs überblendet | Leistung Regen 0,2–0,85: 0,86–1,00 (Ziel 0,7–1,3), trocken 0,00 |
| bestanden | Klang: innen Außenwetter −18 dB, Dachregen an | Außenregen innen -18,0 dB, Blechdach innen 0,71, außen 0,00 |
| bestanden | Klang: Donner nach Entfernung und Laufzeit d/343 | 500 m nah, 2 km mittel, 5 km fern (innen −6 dB), innen nah → gedämpft; 1715 m → 5,00 s |
| bestanden | Klang: Schrittschlüssel nach Tempo | schritt_kies_schleichen -8 dB, schritt_kies_gehen, schritt_kies_rennen +3 dB |
| bestanden | Klang: Varianten ohne Wiederholung, fehlender Schlüssel still | 400 Ziehungen: 0 direkte Wiederholungen, 4/4 Varianten genutzt, fehlender Schlüssel still |
| bestanden | Klang: Blitzhelligkeit nach Entfernung | 300 m 1,00, 2 km 0,79, 9 km 0,25 |
| bestanden | Klang: Atmo je Biom, Tag/Nacht, Regen, drinnen | Tag Vögel, Nacht Insekten, Brand ohne Leben, Regen Vögel 0,15, Keller innen Außen -17,6 dB |
| bestanden | Klang: Grundgerüst Zombie/Treffer/Tür je ≥8 Varianten | 10 Schlüssel je ≥8 Dateien |
| bestanden | Klang: Ereignisschlüssel ohne Belegung | 10.000 × Zombie/Tür/Schuss-Schlüssel + Pick: 0 B |
| bestanden | Klang Fahrzeug: Motorrad Gänge, Drehzahl, Überblendung | Hochfahren: 4× geschaltet bis Gang 5, Drehzahl 1657–6963, zurück 0; Abbremsen 4× runter, Pendeln 0; Überblendleistung 1,000–1,000 |
| bestanden | Klang Fahrzeug: Anlassen, leerer Tank, Stottern, Aus | Anlassen True, läuft nach 1,9 s im Leerlauf True, Tank leer → Stottern 1× und still True, Absteigen → Aus True, leer aufsteigen orgelt nur True, Fahrrad ohne Motor True |
| bestanden | Klang Fahrzeug: Fahrrad Kette, Freilauf, Bremse | treten→Kette True, rollen→Freilauf True, Tonhöhe folgt Tempo True, bremsen→Quietschen True, langsam still True, Stand still True, ohne Fahrer still True |
| bestanden | Klang Fahrzeug: Reifen nach Untergrund, 0 B je Takt | Asphalt True, Kies True, Erde True, Schlamm bei nass True, lauter bei Tempo True, in der Luft still True; 20.000 Takte: 0 B |
| bestanden | Klang Waffen: Hall je Umgebung, Hülsenfläche und -art | Raumbus je Umgebung True, 6 Hallbusse angelegt True, Pegel Keller>Raum>draußen True, Hülsenfläche True, -art True, Schlüssel True |
| bestanden | Klang Fahrzeug/Hülsen: Dateien je ≥8 Varianten, Schleifen | 8 Einzelklänge × 8 + 15 Hülsenarten × 8 + 12 Schleifen vorhanden |
| bestanden | Klang Verdrahtung: Schuss löst Trocken, Hall und Hülse aus (echter Hub) | vorher trocken 0/Hall 0/wartend 0; nach dem Schuss trocken 1, Hall 1, Hülse wartet 1 |
| bestanden | Klang Verdrahtung: Motorrad und Quad geben Gas → Motorschicht, Fahrzeug trägt Klangknoten | Motorrad: Knoten True, LastInput.Gas 1,0, Drehzahl 6493, Schichtsumme 1,18; Quad: Knoten True, LastInput.Gas 1,0, Drehzahl 5000, Schichtsumme 1,40;  |
| bestanden | Musterhaus Zaun: Ecken geschlossen, keine offenen Enden, Fuß ≤ 2 cm (echtes Gelände) | 9 Bauplätze in 3 Seeds, 684 Felder, Fußspalt max 0 cm, Eckspalt max 0 cm, offene Enden 0 |
| bestanden | Musterhaus §12: Kamin/Anbauten verdecken keine Fenster/Türen (Zelle davor + Ladenzone frei) | 9 Häuser frei |
| bestanden | Musterhaus: Grundstück eben (Lord 10.12., Höhenunterschied ≤ 2 cm) | max 0,0 cm |
| bestanden | Musterhaus Statik: alle Innenwände überstehen Settle (keine Lücke durch Spannweite) | 657 Innenwandzellen in 9 Häusern, weggefallen 0 |
| bestanden | Musterhaus Dachrinnen geschlossen (Rinnenenden, 4 Fallrohre bis unten, S-Anschluss) | 9 von 9 Häusern vollständig, Auslauf max 40 cm über Gelände |
| bestanden | Musterhaus Haustechnik an der Wand (Spalt ≤ 1 cm, Zählerkasten Unterkante ≥ 1,5 m) | 18 Geräte in 9 Häusern, Wandspalt max 0,5 cm, Zählerkasten Unterkante min 1,50 m über Gelände |
| bestanden | Musterhaus Brennzelle 1 × 1 × 1 m frei (S-Feuerstelle) | 9 von 9 frei |
| bestanden | Musterhaus: Haustürseite zur Straße, Einfahrt (volle Breite) und Haustürweg bis auf die Straße (S-Straße, Vorschau-Bauplatz) | Vorschau-Bauplatz H8/Weiler Birkenhausen: Einfahrt vor dem Zaun 19,1 m, Haustürweg vor dem Tor 14,2 m. Hinweis (Auflage Welteinbau mit LotAccess, Stadtplaner ae1fe3fd): 9 von 9 Bauplätzen mit Anschluss |
| bestanden | Deko-Kollision nach Form (Lord 6.12., Ober-QS Musterhaus außen A1) | Fass Achteck True, Kleinkram ohne Kollision True, gedrehtes Teil True |
| bestanden | glb:<name>[:grad[:zustand]] – Lesen, Zustand, Kippung | 10 Schreibweisen, auto/intakt/beschaedigt/zerstoert, Kippung wächst |
| bestanden | BuildingKind-Werte festgeschrieben (neue Arten nur hinten angehängt) | House 0 … Shelter 21, Inn 22, BankBranch 23, ChurchYard 24, Clinic 25, Factory 26 … Harbor 64 |
| bestanden | Assets: Pfade ≤ 150 Zeichen (auch entpackte glb-Texturen) | 170726 Pfade, längster 148 (res://assets/neue_bloecke/ls_block_vordach_wellblech_ende_1x1_rechts_beschaedigt_ls_wellbl) |
| FEHLER | Neue Blöcke: Index gelesen, IDs eindeutig und nicht im Hauptindex, Maße 0,02 bis 12 m, Pfad unter assets/neue_bloecke | Maße ls_block_steckdose_1fach | Maße ls_block_steckdose_1fach_mitte | Maße ls_block_steckdose_1fach_hinten | Maße ls_block_steckdose_1fach_vorn | Maße ls_block_steckdose_1fach_verwittert |
| bestanden | Neue Blöcke: fehlende GLB wird still ignoriert (PlaceId/IstVorhanden), vorhandene lassen sich platzieren | ok |
| FEHLER | Neue Blöcke (Teilmenge im Projekt): Modell lädt, hat Netz und -col-Kollision, Maße stimmen mit dem Index (±0,15 m), Ursprung unten (y ≥ −0,05) | ls_block_gelaender_stahl_blech_verzinkt_ende_1x1_hinten_zerstoert: Maß (1.02, 0.9949865, 0.25353223) statt (1.02, 0.995, 1) | ls_block_gelaender_stahl_blech_verzinkt_ende_1x1_mitte_zerstoert: Maß (1.02, 0.9879482, 0.29998398) statt (1.02, 0.988, 1) | ls_block_gelaender_stahl_blech_verzinkt_ende_1x1_vorn_zerstoert: Maß (1.02, 0.9892078, 0.29276422) statt (1.02, 0.989, 1) | ls_block_gelaender_stahl_blech_verzinkt_gerade_1x1_hinten_zerstoert: Maß (1.01, 0.9829812, 0.32557178) statt (1.01, 0.983, 1) | ls_block_gelaender_stahl_blech_verzinkt_gerade_1x1_mitte_zerstoert: Maß (1.01, 0.99366266, 0.26367804) statt (1.01, 0.994, 1) | ls_block_gelaender_stahl_blech_verzinkt_gerade_1x1_vorn_zerstoert: Maß (1.01, 0.99445564, 0.25771016) statt (1.01, 0.994, 1) (385 Befunde) |
| bestanden | Neue Blöcke: Lage _vorn/_mitte bleibt beim Platzieren erhalten (Verschiebung in der GLB-Wurzel, mit Drehung) | 6 Paare geprüft |
| bestanden | Fensterglas: Scheiben eines Fensterblocks bekommen den Glas-Shader, Rahmen nicht | 2 Scheibenflächen mit Glas-Shader, 0 falsche |
| bestanden | Fensterglas: Schmutzmaske liegt einmal über der Scheibe (uv_feld aus den Meter-UVs des Modells) | 1 Scheibenflächen, uv_feld passt |
| bestanden | Dünne Wandsets: Material ls_wandduenn_* bekommt den Welt-Shader (Holz/Wellblech, Zustand) | 2 Materialien getauscht |
| FEHLER | Neue Blöcke: Lampen haben Leucht-Marker ls_light und braucht_strom, Stahl-/Schwertore braucht_strom (Lord 15.12., Master S21) | kein ls_light ls_block_hallenleuchte_emaille_1x1_verwittert | kein ls_light ls_block_hallenleuchte_emaille_1x1_zerbrochen | kein ls_light ls_block_hallenleuchte_emaille_1x1_zerstoert | kein ls_light ls_block_kaefigleuchte_haengend_2x1 | kein ls_light ls_block_kaefigleuchte_haengend_2x1_verwittert | kein ls_light ls_block_kaefigleuchte_haengend_2x1_zerbrochen |
| bestanden | Neue Blöcke: Tore mit Fallback Handkurbel haben ls_crank_mount + Kurbeldaten, Kurbelmodelle haben ls_crank_pivot/grip/hold und Clip crank_turn (Lord 15.12.) | 268 Tore mit Handkurbel, 4 Kurbelmodelle |
| bestanden | Neue Blöcke: Rolltore haben die Clips „open“ und „close“ (AnimationPlayer), Blatt bewegt sich zwischen Anfang und Ende | 2 Rolltore mit open/close |
| bestanden | Neue Blöcke: „dm:<id>“ steht im POI-Katalog (mit Maßen), der Prüfer nimmt es als Deko an | 6944 Teile im Katalog, Probe dm:bb_block_beton_anker gültig |
| bestanden | Wandset-Stein: Grenzstein links/rechts gleicher Weltpunkt und gleiche Atlaszelle (gerade, gedreht 90 Grad, jede Lage) | 144 Grenzsteinpaare, 0 ungleich |
| bestanden | Wandset-Stein: gleiche Bloecke an verschiedenen Orten ergeben verschiedene Muster, Dunkelanteil 4 bis 11 % | 40 von 40 Mustern verschieden, an derselben Stelle gleich in 2 von 5, Dunkelanteil 6,3 % |
| bestanden | Wandset-Stein: GLB-Atlasmaterial wird im Spiel gegen den Welt-Shader getauscht (Gegenprobe LS_STEIN_ALT=1: kein Tausch) | 7 Flaechen getauscht, Gegenprobe 0 |
| bestanden | Fenster Holz/PVC im 1-m-Raster (P25): 1x1 und 2x1 in 6 Zustaenden, alle Groessen (1x1 bis 4x3) je Einbaulage; Block genau w x h Zellen (Sohlbank aussen hoechstens 5 cm vor), Innenfutter-Slot vorhanden (ausser hinten buendig), Blatt mit Animation open nur bei heil und nicht fest | 546/546  |
| bestanden | Schaufenster im 1-m-Raster (P26): 2x2, 3x2, 3x3, 4x3, 5x3 genau w x h Zellen, je <= 11 Materialien, Innenfutter-Slot; Einbaulagen vorn nahe +Z, hinten nahe -Z | 30/30  |
| bestanden | Sturzblock 1 bis 5 breit: genau w x 1 x 1 m, Slot ls_laibung, neben Klinker belegt ihn der Lader | 5/5  |
| bestanden | Sturz-Laibung: neben Klinker bzw. Stahlbeton bekommt der Slot ls_laibung das Atlas-Shadermaterial des Nachbarn (Ziegelverband / Schalung), Wandart-Aufruf gleich, Gegenprobe LS_STEIN_ALT=1: nichts getauscht, ohne Nachbar bleibt Putz | klinker: 3 Flaechen belegt (Nachbar), 3 (Wandart); Klinker-Fahnen ohne Marker keine: True, mit Marker: True; stahlbeton: 3 Flaechen belegt (Nachbar), 3 (Wandart); Gegenprobe 0 |
| bestanden | Klinker-Rueckseite: Atlasmaterial hat den Innenputz-Scan (Gegenprobe LS_PUTZ_ALT=1: ohne) | 7/7 Atlasflaechen mit Innenputz-Scan |
| bestanden | Beton-Merkmale: beide Welt-Shader übersetzen mit beton_merkmale (Gegenprobe: Shader mit Fehler liefert keine Uniforms) | Uniforms Sichtbeton 4, Wandset-Stein 36, Gegenprobe 0 |
| bestanden | Beton-Sockel: platzierter Block bekommt die Geländehöhe an seinem Standort, nicht am Ursprung | 1 Netze, sockel_y 10 (erwartet 10) |
| bestanden | Generator-Baustoffe nicht im Formenmenü | Spieler-Baustoffe Holz, Blech, Beton, Ziegel, Putz, Stahl, Stahlbeton; verboten darin: keine |
| bestanden | Generator-Baustoffe ohne Herstellungsrezept | 163 Rezepte geprüft, mit Tapete/Vertäfelung/Stülpschalung/Schindel: keine |

**49 bestanden, 3 fehlgeschlagen** · Laufzeit 160,4 s

Hinweis: Diese Tests laufen ohne Fenster. Sie belegen Generator, Logik, Speicherstände und CPU-Zeit der Zombie-Simulation, nicht die Bildzeiten bei 1440p.
