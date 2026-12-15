# 01 – Landtank 24h (Krähenau)

**Häufigkeit:** Wiederholbar (mehrfach pro Welt, mind. 4–5 Bau-Variationen) · Regel: Master v19 S19, S15

**BuildingKind:** `GasStation` (`Tankstelle.cs`, 3 Formen vorhanden) · **Lot [Plan]:** 34×26 m, eben, weiche Böschung · **Generator:** ab ls-gen-3.1 · **Bauer:** Gewerbe (Bauer 2)

## 1. Lore [belegt]
- Landtank 24h, Ausfahrt Krähenau an der L312, „freie Dorftankstelle, 24 h“ (2.7, 5.4). Auch in anderen Dörfern („Krähenau (L312) / Dörfer“).
- Diesel 1,64 €, Super E10 1,71 €, Propan 0,89 €, Waschanlage, Shop, Gasflaschen (5.4). Tafel bb_26, Gerüst v_doppelt, „Freie Tankstelle der Rabenmark“.
- Krähenau: abgelegenes Dorf am Wald, Sperrgebiet-Gerüchte, Typische Orte: Forsthaus, Landtank, Bundeswehr-Depot (verlassen), Funkmast (1). Survival-Graffiti „NICHT NACH KRÄHENAU“, Polizei-Tafel „Sperrgebiet Krähenau“ (2.9).

## 2. Planung [abgeleitet]
**Baukörper (örtlich: x = Breite, z = Tiefe, Front/Tür +z zur Straße):**
| Teil | Maß (Blöcke) | Höhe | Dach |
|---|---|---|---|
| Shop | 9×7 | 4 licht + 1 Decke | Flachdach mit Attika, Gesims |
| Lager/Büro (Anbau hinten links) | 5×3 | 3 licht (kleiner Raum zulässig) | Pultdach |
| Waschhalle (Anbau rechts) | 5×9, Durchfahrt | 4 licht | Flachdach, Tore 4×3 vorn und hinten |
| Vordach über Zapfinseln | 14×8 | 4 m lichte Höhe am Rand ≥2,20 | Blech auf Stahlstützen (`POI.md`) |
| Gasflaschen-Käfig | 3×2 | 2 | Gitterzaun, abschließbar (Gitter/Zaunformen) |
| WC (Außentür) | 2×3 | im Shop-Körper | Tür 1×2 an Seitenwand |

**Shop-Grundriss (9×7, Innenmaß ca. 8×6):** Verkaufsraum 8×4 vorn (Kasse + Laufband nahe Eingang, 2–3 freie Regalreihen, Wandregale, Getränkekühlung an einer Wand, Kaffee-/Snackecke), Lager/Büro 5×3 hinten (Schreibtisch, Aktenschrank), Gang zum Waschhallen-Technikraum. Haupttür 1×2 mittig +z mit Außenstufe. Schaufenster als Band aus 4 Fenstern 1×1 (Brüstung 1,0, Sturz 2,0) links/rechts der Tür, 2 Fenster Rückseite.

**Möbel → Zellen (B×T in Blöcken, MOEBEL_RASTER):**
| Möbel | Zellen | Anzahl |
|---|---|---|
| Kasse/Laufband (Theke) | 1×1 je Modul, Reihe 3 Module (Breite genau 1,00 je Modul) | 1 Reihe |
| Ladenregal frei stehend | 1×2 (T), H 2 | 3 |
| Wandregal | 2×1, H 2 | 4 |
| Getränkekühlschrank | 1×1, H 3 | 2 |
| Softdrink-/Snackautomat | 1×1, H 2 | 1 |
| Kaffeemaschine auf Theke | 1×1 | 1 |
| Schreibtisch / Aktenschrank | 2×1 / 1×1, H 2 | 1 / 1 |

**Außen:** 2 Zapfinseln (je 2 Zapfsäulen, Median der 7-Days-Tankstellen 2–3), Preismast mit den drei Lore-Preisen, Hausnummer, Außenleuchten unter dem Vordach, Luftdruck-/Wasserhahn (nur freigegebene Modelle). Vorplatz/Einfahrt als Geländetextur (Beton/Asphalt-Decal), kein 3D-Plattenrand. Tür/Einfahrt zur Straße (S4).

**Haustechnik `7:** Klima 1–2 am Shop (Gewerbe 1–4), Solar auf Flachdach (nur bei etwa jedem 4. Haus), Gasanschlusskasten und Stromzähler an der Wand, Sat-Schüssel, Dachrinnen/Fallrohre am Pultdach des Anbaus. Keine Anbauten vor Fenstern/Türen (`12).

## 3. Zustände
- **Intakt:** Preismast lesbar, Zapfpistolen eingehängt, Koffer/Taschen am Eingang, 1 umgekippter Stuhl, Regale halb leer, Kasse offen.
- **Zerstört:** Vordach teilweise eingebrochen (1 Feld), 70 % Scheiben kaputt, 2–4 Wandlöcher, Zapfsäulen umgestürzt, Graffiti „NICHT NACH KRÄHENAU“ [Lore 2.9] an der Seitenwand.
- **Völlig zerstört:** Sockel/Fundament 0–3 Zellen, Stahlstützen stumpf, Vordach am Boden, Schutt, Käfiggitter verbogen.

## 4. Varianten (Wiederholbar: 5 Bau-Variationen, ab ls-gen-3.1)
| Var | Grundriss/Baukörper | Dach | Fassade | Anbau/Eingang |
|---|---|---|---|---|
| V1 | Shop 9×7 links, Vordach quer vor dem Shop | Flachdach mit Attika | Putz, Blechkante | Waschhalle 5×9 rechts, Tür mittig |
| V2 | Shop mittig, Vordach parallel zur Straße, L-förmiges Lager hinten | Flachdach + Pultdach Lager | Ziegelsockel + Putz | Eingang seitlich neben Insel |
| V3 (Dorfform) | kleiner Shop 7×6, 1 Insel mit 2 Säulen | Satteldach, Holzvordach | Holzverschalung | Gasflaschen-Käfig an der Wand, ohne Waschanlage |
| V4 (Eckgrundstück) | L-förmiger Shop im Winkel, zwei Zufahrten, Vordach frei | Pultdach (ländlich) | Holz + Wellblech | Eingang an der Ecke (Schrägtür 1×2 mit Vordach) |
| V5 (Werkstatt-Tankstelle) | Shop 8×6 + Werkstatt/Reifenanbau 6×6, Tor 3×3 | Wellblech-Pultdach | Wellblech-Fassade | Vordach auf Holzpfosten, Eingang zur Rückseite des Vordachs |
Bau-Pflicht: je Variante andere Innenaufteilung (Kassenposition, Lage von Lager/Büro/WC), Zapfinseln 1–3, Preismast-Typ wechselt. Namen der Lore stehen nur am Lore-Ort; weitere Exemplare tragen generische Namen im Lore-Stil. Pflicht nach S15: nie identisch in direkter Nachbarschaft, Mindestabstand im Generator.

## 5. Gameplay [Plan]
Versorgungsort an der Straße: Propan/Gasflaschen, Konserven, Getränke (nur Dekor-/Beutethemen aus der Lore; eine Tankstellen-Beutetabelle ist in der Doku noch **nicht** belegt → Game Designer, vorhanden sind nur apotheke/baeckerei/supermarkt/autowerkstatt). Zombie-Art `reisender/kellner` (aus Bauer-2-Notiz). Leichte Stufe, Außenposten am Weg Richtung Depot (Lore: Krähenau ↔ Depot).

## 6. Regel-Check / Offen
Fahrzeug-Wracks am Vorplatz erst mit Modellen (keine Platzhalter). Propan-Zapfstelle ist kein belegter Spielmechanik-Punkt, nur Lore-Preis.
